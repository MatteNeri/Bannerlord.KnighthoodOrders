using TaleWorlds.MountAndBlade.Source.Missions;
using TaleWorlds.MountAndBlade.Source.Missions.Handlers;
using FaceGen = TaleWorlds.Core.FaceGen;
using TaleWorlds.Engine;
using TaleWorlds.MountAndBlade;
using SandBox;
using SandBox.Missions.MissionLogics;
using SandBox.Missions.MissionLogics.Arena;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Notifications;
using Bannerlord.KnighthoodOrders.Core.Services;
using Bannerlord.KnighthoodOrders.Quests;
using Bannerlord.KnighthoodOrders.Settings;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Map;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Buildings;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Behaviors
{
    public partial class KnighthoodOrderCampaignBehavior
    {
        #region Chapter Patrols & Roaming Orders

        public bool IsChapterPatrol(MobileParty? party, out Settlement? settlement, out SettlementChapterData? data, out KnighthoodOrder? order)
        {
            settlement = null;
            data = null;
            order = null;
            if (party == null || !party.IsActive) return false;

            foreach (var kvp in _chapters)
            {
                if (kvp.Value.ActivePatrolPartyId == party.StringId)
                {
                    settlement = Settlement.Find(kvp.Key);
                    data = kvp.Value;
                    order = settlement != null ? GetChapterOrder(settlement) : null;
                    return settlement != null && order != null;
                }
            }
            return false;
        }

        public bool IsRoamingOrderParty(MobileParty? party, out KnighthoodOrder? order)
        {
            order = null;
            if (party == null || !party.IsActive) return false;

            foreach (var kvp in _roamingPartiesByOrder)
            {
                if (kvp.Value != null && kvp.Value.Contains(party.StringId))
                {
                    order = KnighthoodOrderManager.Instance.GetOrderById(kvp.Key);
                    return order != null;
                }
            }

            return false;
        }

        private void CheckAndSpawnChapterPatrol(Settlement settlement, SettlementChapterData data, KnighthoodOrder order)
        {
            MobileParty? patrolParty = null;
            if (!string.IsNullOrEmpty(data.ActivePatrolPartyId))
            {
                patrolParty = Campaign.Current.CampaignObjectManager.Find<MobileParty>(data.ActivePatrolPartyId);
            }

            if (patrolParty != null && patrolParty.IsActive)
            {
                if (patrolParty.MapEvent == null)
                    TransferChapterPatrolToOwner(patrolParty, settlement, order);
                ProcessChapterPatrolLogistics(settlement, data, order, patrolParty);
                return;
            }

            if (!string.IsNullOrEmpty(data.ActivePatrolPartyId))
            {
                data.ActivePatrolPartyId = null;
                data.PatrolState = ChapterPatrolState.AwaitingReformation;
                if (data.NextPatrolSpawnTime == CampaignTime.Zero || data.NextPatrolSpawnTime.IsPast)
                {
                    data.NextPatrolSpawnTime = CampaignTime.DaysFromNow(KnighthoodOrderSettings.Instance?.PatrolReformationCooldownDays ?? 21);
                }
            }
            else if (data.PatrolState == ChapterPatrolState.Inactive)
            {
                data.PatrolState = ChapterPatrolState.AwaitingReformation;
            }

            if (settlement.IsUnderSiege || data.PatrolState != ChapterPatrolState.AwaitingReformation) return;
            if (data.NextPatrolSpawnTime.IsPast || data.NextPatrolSpawnTime == CampaignTime.Zero)
                SpawnChapterPatrol(settlement, data, order);
        }

        private static bool IsPatrolEscortingPlayer(MobileParty? party, SettlementChapterData? data = null)
        {
            if (data?.PatrolState == ChapterPatrolState.Escorting) return true;
            return party != null &&
                   party.TargetParty == MobileParty.MainParty &&
                   (party.DefaultBehavior == AiBehavior.GoAroundParty || party.DefaultBehavior == AiBehavior.EscortParty);
        }

        private bool TryGetEscortingPatrolSettlement(MobileParty? excludeParty, out Settlement? escortSettlement)
        {
            escortSettlement = null;
            foreach (var kvp in _chapters)
            {
                var chData = kvp.Value;
                if (chData == null || string.IsNullOrEmpty(chData.ActivePatrolPartyId)) continue;
                var patrol = Campaign.Current?.CampaignObjectManager?.Find<MobileParty>(chData.ActivePatrolPartyId);
                if (patrol == null || !patrol.IsActive || patrol == excludeParty) continue;
                if (IsPatrolEscortingPlayer(patrol, chData))
                {
                    escortSettlement = Settlement.Find(kvp.Key);
                    return escortSettlement != null;
                }
            }
            return false;
        }

        private void ProcessChapterPatrolLogistics(Settlement settlement, SettlementChapterData data, KnighthoodOrder order, MobileParty patrolParty)
        {
            int currentCampaignDay = (int)CampaignTime.Now.ToDays;
            if (data.LastPatrolLogisticsDay == currentCampaignDay) return;
            data.LastPatrolLogisticsDay = currentCampaignDay;

            if (data.PatrolState == ChapterPatrolState.Inactive)
            {
                data.PatrolState = ChapterPatrolState.OnPatrol;
                data.NextPatrolChapterVisitTime = CampaignTime.DaysFromNow(KnighthoodOrderSettings.Instance?.PatrolChapterVisitIntervalDays ?? 7);
            }

            // Let an existing patrol operate while its chapter is besieged, but cancel its return route.
            if (settlement.IsUnderSiege)
            {
                if (data.PatrolState == ChapterPatrolState.Returning)
                {
                    data.PatrolState = ChapterPatrolState.OnPatrol;
                    data.RespondingToPartyId = null;
                    if (patrolParty.TargetSettlement == settlement)
                        patrolParty.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);
                }
                return;
            }

            var settings = KnighthoodOrderSettings.Instance;
            int nominalBulwarks = Math.Max(0, settings?.PatrolBulwarkCount ?? 30);
            int nominalKnights = Math.Max(0, settings?.PatrolKnightCount ?? 15);
            int nominalStrength = Math.Max(1, nominalBulwarks + nominalKnights);
            int returnThreshold = settings?.PatrolReturnStrengthPercent ?? 60;
            int resumeThreshold = Math.Max(returnThreshold + 1, settings?.PatrolResumeStrengthPercent ?? 80);
            resumeThreshold = Math.Min(100, resumeThreshold);

            if (IsPatrolEscortingPlayer(patrolParty, data))
            {
                bool criticalShortage = patrolParty.MemberRoster.TotalHealthyCount < nominalStrength * returnThreshold / 100f ||
                                        patrolParty.ItemRoster.TotalFood < 10f;
                if (!criticalShortage) return;

                data.PatrolState = ChapterPatrolState.Returning;
                data.RespondingToPartyId = null;
                SendChapterPatrolToSettlement(patrolParty, settlement);
                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S("bko_msg_patrol_escort_returning",
                        "[Knighthood Orders] The patrol of {ORDER_NAME} ({SETTLEMENT_NAME}) is breaking off its escort to resupply and recover at its chapter.",
                        ("ORDER_NAME", order.Name),
                        ("SETTLEMENT_NAME", settlement.Name)),
                    Color.FromUint(0xFFFFCC00)));
                CampaignDiagnosticsLogger.Log("patrol_escort_broken_for_logistics", new
                {
                    settlement = settlement.StringId,
                    order = order.Id,
                    party = patrolParty.StringId,
                    healthy = patrolParty.MemberRoster.TotalHealthyCount,
                    food = patrolParty.ItemRoster.TotalFood
                });
                return;
            }
            bool isAtChapter = patrolParty.CurrentSettlement == settlement;
            bool visitDue = data.NextPatrolChapterVisitTime == CampaignTime.Zero || data.NextPatrolChapterVisitTime.IsPast;
            bool returnRequired = patrolParty.MemberRoster.TotalHealthyCount < nominalStrength * returnThreshold / 100f ||
                                  patrolParty.PrisonRoster.TotalManCount > 0 ||
                                  patrolParty.ItemRoster.TotalFood < 10f || visitDue;

            if ((data.PatrolState == ChapterPatrolState.OnPatrol || data.PatrolState == ChapterPatrolState.Responding) && returnRequired)
            {
                data.PatrolState = ChapterPatrolState.Returning;
                data.RespondingToPartyId = null;
                CampaignDiagnosticsLogger.Log("patrol_return_started", new
                {
                    settlement = settlement.StringId,
                    order = order.Id,
                    party = patrolParty.StringId,
                    healthy = patrolParty.MemberRoster.TotalHealthyCount,
                    prisoners = patrolParty.PrisonRoster.TotalManCount,
                    food = patrolParty.ItemRoster.TotalFood,
                    visit_due = visitDue
                });
            }

            if (data.PatrolState == ChapterPatrolState.Returning && !isAtChapter)
            {
                SendChapterPatrolToSettlement(patrolParty, settlement);
                return;
            }

            if (!isAtChapter)
            {
                if (data.PatrolState == ChapterPatrolState.Recovering)
                {
                    data.PatrolState = ChapterPatrolState.Returning;
                    SendChapterPatrolToSettlement(patrolParty, settlement);
                }
                return;
            }

            if (data.PatrolState != ChapterPatrolState.Returning && data.PatrolState != ChapterPatrolState.Recovering) return;

            TransferPatrolPrisonersToChapter(patrolParty, settlement);
            ResupplyPatrolAtChapter(patrolParty);
            ReplenishPatrolAtChapter(patrolParty, data, order, settings, nominalBulwarks, nominalKnights);

            if (patrolParty.MemberRoster.TotalHealthyCount >= nominalStrength * resumeThreshold / 100f)
            {
                data.PatrolState = ChapterPatrolState.OnPatrol;
                int visitInterval = Math.Max(1, settings?.PatrolChapterVisitIntervalDays ?? 7);
                data.NextPatrolChapterVisitTime = CampaignTime.DaysFromNow(visitInterval);
                patrolParty.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);
                CampaignDiagnosticsLogger.Log("patrol_resumed", new
                {
                    settlement = settlement.StringId,
                    order = order.Id,
                    party = patrolParty.StringId,
                    healthy = patrolParty.MemberRoster.TotalHealthyCount,
                    visit_interval_days = visitInterval
                });
            }
            else
            {
                data.PatrolState = ChapterPatrolState.Recovering;
                CampaignDiagnosticsLogger.Log("patrol_recovering", new
                {
                    settlement = settlement.StringId,
                    order = order.Id,
                    party = patrolParty.StringId,
                    healthy = patrolParty.MemberRoster.TotalHealthyCount,
                    nominal = nominalStrength
                });
            }
        }

        private void SendChapterPatrolToSettlement(MobileParty patrolParty, Settlement settlement)
        {
            if (settlement.IsUnderSiege) return;

            AiHelper.GetBestNavigationTypeAndAdjustedDistanceOfSettlementForMobileParty(
                patrolParty, settlement, false, out var navigationType, out _, out var isFromPort);
            if (navigationType != MobileParty.NavigationType.None)
                patrolParty.SetMoveGoToSettlement(settlement, navigationType, isFromPort);
        }

        private void TransferPatrolPrisonersToChapter(MobileParty patrolParty, Settlement settlement)
        {
            if (patrolParty.PrisonRoster.TotalManCount <= 0) return;

            foreach (var prisoner in patrolParty.PrisonRoster.GetTroopRoster().ToList())
            {
                for (int i = 0; i < prisoner.Number; i++)
                    TransferPrisonerAction.Apply(prisoner.Character, patrolParty.Party, settlement.Party);
            }
        }

        private static void ResupplyPatrolAtChapter(MobileParty patrolParty)
        {
            ItemObject? grain = DefaultItems.Grain;
            if (grain == null || patrolParty.ItemRoster.TotalFood >= 40f) return;

            int amount = (int)Math.Ceiling(40f - patrolParty.ItemRoster.TotalFood);
            if (amount > 0) patrolParty.ItemRoster.AddToCounts(grain, amount);
        }

        private void ReplenishPatrolAtChapter(MobileParty patrolParty, SettlementChapterData data, KnighthoodOrder order,
            KnighthoodOrderSettings? settings, int nominalBulwarks, int nominalKnights)
        {
            int nominalTotal = nominalBulwarks + nominalKnights;
            int totalRoom = Math.Max(0, nominalTotal - patrolParty.MemberRoster.TotalManCount);
            if (totalRoom == 0) return;

            string bulwarkId = order.Troops.Count > 0 ? order.Troops[0].Id : "steel_lily_bulwark";
            string knightId = order.Troops.Count > 1 ? order.Troops[1].Id : "steel_lily_knight";
            CharacterObject? bulwark = MBObjectManager.Instance?.GetObject<CharacterObject>(bulwarkId);
            CharacterObject? knight = MBObjectManager.Instance?.GetObject<CharacterObject>(knightId);

            int currentBulwarks = bulwark != null ? patrolParty.MemberRoster.GetTroopCount(bulwark) : 0;
            int currentKnights = knight != null ? patrolParty.MemberRoster.GetTroopCount(knight) : 0;
            int missingBulwarks = Math.Max(0, nominalBulwarks - currentBulwarks);
            int missingKnights = Math.Max(0, nominalKnights - currentKnights);
            int dailyPercent = Math.Max(0, settings?.PatrolReplacementsPercentPerDay ?? 5);

            if (missingBulwarks == 0) data.PatrolBulwarkReplacementProgress = 0f;
            else if (bulwark != null && nominalBulwarks > 0)
            {
                data.PatrolBulwarkReplacementProgress += (float)(nominalBulwarks * dailyPercent) / 100f;
                int toAdd = Math.Min(Math.Min((int)Math.Floor(data.PatrolBulwarkReplacementProgress), missingBulwarks), totalRoom);
                if (toAdd > 0)
                {
                    patrolParty.MemberRoster.AddToCounts(bulwark, toAdd);
                    data.PatrolBulwarkReplacementProgress -= toAdd;
                    totalRoom -= toAdd;
                }
            }

            if (missingKnights == 0) data.PatrolKnightReplacementProgress = 0f;
            else if (totalRoom > 0 && knight != null && nominalKnights > 0)
            {
                data.PatrolKnightReplacementProgress += (float)(nominalKnights * dailyPercent) / 100f;
                int toAdd = Math.Min(Math.Min((int)Math.Floor(data.PatrolKnightReplacementProgress), missingKnights), totalRoom);
                if (toAdd > 0)
                {
                    patrolParty.MemberRoster.AddToCounts(knight, toAdd);
                    data.PatrolKnightReplacementProgress -= toAdd;
                }
            }
        }

        private void SpawnChapterPatrol(Settlement settlement, SettlementChapterData data, KnighthoodOrder order)
        {
            Clan clan = settlement.OwnerClan ?? Clan.PlayerClan;
            Hero owner = clan.Leader ?? Hero.MainHero;

            TextObject partyName = new TextObject("{=bko_patrol_name}{ORDER_NAME} Vanguard");
            partyName.SetTextVariable("ORDER_NAME", order.Name);

            TroopRoster troopRoster = TroopRoster.CreateDummyTroopRoster();
            TroopRoster prisonerRoster = TroopRoster.CreateDummyTroopRoster();

            CharacterObject? bulwarkObj = null;
            CharacterObject? knightObj = null;
            if (order.Troops.Count > 0)
            {
                bulwarkObj = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[0].Id);
            }
            if (order.Troops.Count > 1)
            {
                knightObj = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[1].Id);
            }

            int bulwarkCount = Math.Max(0, KnighthoodOrderSettings.Instance?.PatrolBulwarkCount ?? 30);
            int knightCount = Math.Max(0, KnighthoodOrderSettings.Instance?.PatrolKnightCount ?? 15);
            if (bulwarkObj != null && bulwarkCount > 0) troopRoster.AddToCounts(bulwarkObj, bulwarkCount);
            if (knightObj != null && knightCount > 0) troopRoster.AddToCounts(knightObj, knightCount);

            var (mountId, harnessId) = GetOrderMountAndHarness(order);

            MobileParty patrolParty = CustomPartyComponent.CreateCustomPartyWithTroopRoster(
                settlement.GatePosition,
                1.5f,
                settlement,
                partyName,
                clan,
                troopRoster,
                prisonerRoster,
                owner,
                partyMountStringId: mountId,
                partyHarnessStringId: harnessId,
                customPartyBaseSpeed: 4.8f,
                avoidHostileActions: false
            );

            patrolParty.ActualClan = clan;
            patrolParty.Aggressiveness = 1.0f;
            patrolParty.ShouldJoinPlayerBattles = true;
            OrderBannerService.ApplyToParty(order, patrolParty, "patrol_spawn");

            ItemObject? grain = DefaultItems.Grain;
            if (grain != null)
            {
                patrolParty.ItemRoster.AddToCounts(grain, 40);
            }

            patrolParty.Party.SetVisualAsDirty();
            patrolParty.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);

            data.ActivePatrolPartyId = patrolParty.StringId;
            data.PatrolState = ChapterPatrolState.OnPatrol;
            data.RespondingToPartyId = null;
            data.NextPatrolSpawnTime = CampaignTime.Zero;
            data.NextPatrolChapterVisitTime = CampaignTime.DaysFromNow(
                Math.Max(1, KnighthoodOrderSettings.Instance?.PatrolChapterVisitIntervalDays ?? 7));
            data.PatrolBulwarkReplacementProgress = 0f;
            data.PatrolKnightReplacementProgress = 0f;
            CampaignDiagnosticsLogger.Log("patrol_spawned", new
            {
                settlement = settlement.StringId,
                order = order.Id,
                party = patrolParty.StringId,
                bulwarks = bulwarkCount,
                knights = knightCount
            });

            if (settlement.OwnerClan == Clan.PlayerClan)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S("{=bko_msg_patrol_spawned}[Knighthood Orders] A patrol of {ORDER_NAME} has set out to protect {SETTLEMENT_NAME}.",
                        ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name)),
                    Color.FromUint(0xFF33CC33)));
            }
        }

        private void OnDailyTick()
        {
            CancelOrderQuestsForNegativeRelations();
            ProcessActiveQuestExpirations();
            CustomOrderCatalogService.ProcessDailyPendingReequips(_customOrder);
            CustomOrderTrainingService.ProcessDailyTraining(_customOrder, _chapters);
#if DEBUG
            Commands.BkoSimulationAuditService.OnDailyTick(this);
#endif

            if (KnighthoodOrderSettings.Instance?.EnableRoamingOrders != true) return;

            int spawnedToday = 0;
            const int maxRoamingSpawnsPerDay = 2;
            foreach (var order in KnighthoodOrderManager.Instance.Orders)
            {
                if (order.IsCustomPlayerOrder) continue;
                if (CheckAndSpawnRoamingParty(order, allowSpawn: spawnedToday < maxRoamingSpawnsPerDay))
                {
                    spawnedToday++;
                }
            }
        }

        private void OnHeroRelationChanged(
            Hero effectiveHero,
            Hero effectiveHeroGainedRelationWith,
            int relationChange,
            bool showNotification,
            ChangeRelationAction.ChangeRelationDetail detail,
            Hero originalHero,
            Hero originalGainedRelationWith)
        {
            CancelOrderQuestsForNegativeRelations();
        }

        private void CancelOrderQuestsForNegativeRelations()
        {
            foreach (KnighthoodOrder order in KnighthoodOrderManager.Instance.Orders)
            {
                Hero? grandmaster = GetRegisteredGrandmaster(order);
                if (grandmaster == null || CharacterRelationManager.GetHeroRelation(Hero.MainHero, grandmaster) >= 0)
                {
                    continue;
                }

                foreach (KnighthoodOrderQuest quest in GetActiveOrderQuests(order.Id))
                {
                    quest.CancelForNegativeOrderRelation(CharacterRelationManager.GetHeroRelation(Hero.MainHero, grandmaster));
                }
            }
        }

        private bool CheckAndSpawnRoamingParty(KnighthoodOrder order, bool allowSpawn = true)
        {
            if (!_roamingPartiesByOrder.TryGetValue(order.Id, out var partyIds))
            {
                partyIds = new List<string>();
                _roamingPartiesByOrder[order.Id] = partyIds;
            }

            // Pulisce ID di pattuglie distrutte o inattive
            bool removedDestroyed = false;
            for (int i = partyIds.Count - 1; i >= 0; i--)
            {
                var party = Campaign.Current.CampaignObjectManager.Find<MobileParty>(partyIds[i]);
                if (party == null || !party.IsActive || party.MemberRoster.TotalManCount == 0)
                {
                    partyIds.RemoveAt(i);
                    removedDestroyed = true;
                }
            }

            if (removedDestroyed)
            {
                int cooldownDays = order.Patrol.SpawnIntervalDays > 0 ? order.Patrol.SpawnIntervalDays : 7;
                if (!_nextRoamingSpawnTime.TryGetValue(order.Id, out CampaignTime existingCooldown) ||
                    existingCooldown == CampaignTime.Zero || existingCooldown.IsPast)
                {
                    _nextRoamingSpawnTime[order.Id] = CampaignTime.DaysFromNow(cooldownDays);
                }
            }

            // Rifornimento viveri per le pattuglie attive
            foreach (var pid in partyIds)
            {
                var party = Campaign.Current.CampaignObjectManager.Find<MobileParty>(pid);
                if (party != null && party.IsActive && party.ItemRoster.TotalFood < 10)
                {
                    ItemObject? grain = DefaultItems.Grain;
                    if (grain != null) party.ItemRoster.AddToCounts(grain, 30);
                }
            }

            if (!allowSpawn)
            {
                return false;
            }

            int maxRoaming = order.IsLandless ? 2 : 1;

            if (partyIds.Count >= maxRoaming)
            {
                return false;
            }

            if (_nextRoamingSpawnTime.TryGetValue(order.Id, out CampaignTime cooldown) && !cooldown.IsPast && cooldown != CampaignTime.Zero)
            {
                return false;
            }

            return SpawnRoamingOrderParty(order) != null;
        }

        private MobileParty? SpawnRoamingOrderParty(KnighthoodOrder order, bool nearPlayer = false)
        {
            Settlement? spawnTown = null;
            if (nearPlayer)
            {
                MobileParty? playerParty = MobileParty.MainParty;
                if (playerParty == null) return null;

                float bestDistance = float.MaxValue;
                foreach (Settlement candidate in Settlement.All.Where(s => (s.IsTown || s.IsCastle) && !s.IsUnderSiege))
                {
                    AiHelper.GetBestNavigationTypeAndAdjustedDistanceOfSettlementForMobileParty(
                        playerParty, candidate, false, out var navigationType, out float distance, out _);
                    if (navigationType == MobileParty.NavigationType.None || distance >= bestDistance) continue;
                    spawnTown = candidate;
                    bestDistance = distance;
                }
            }
            else
            {
                // Spawn automatico in un insediamento casuale della cultura dell'ordine.
                var culturalSettlements = Settlement.All
                    .Where(s => (s.IsTown || s.IsCastle) && s.Culture?.StringId == order.CultureId && !s.IsUnderSiege)
                    .ToList();
                if (culturalSettlements.Count > 0)
                {
                    spawnTown = culturalSettlements[MBRandom.RandomInt(culturalSettlements.Count)];
                }
                else
                {
                    var fallbackSettlements = Settlement.All
                        .Where(s => (s.IsTown || s.IsCastle) && !s.IsUnderSiege)
                        .ToList();
                    if (fallbackSettlements.Count > 0)
                        spawnTown = fallbackSettlements[MBRandom.RandomInt(fallbackSettlements.Count)];
                }
            }

            if (spawnTown == null) return null;

            Clan? clan = EnsureOrderOrganization(order);
            Hero? owner = clan?.Leader;
            if (clan == null || owner == null || !owner.IsAlive) return null;

            TextObject partyName = new TextObject("{=bko_roaming_name}{ORDER_NAME} Errant Company");
            partyName.SetTextVariable("ORDER_NAME", order.Name);

            TroopRoster troopRoster = TroopRoster.CreateDummyTroopRoster();
            TroopRoster prisonerRoster = TroopRoster.CreateDummyTroopRoster();

            CharacterObject? troop1 = null;
            CharacterObject? troop2 = null;
            if (order.Troops.Count > 0)
            {
                troop1 = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[0].Id);
            }
            if (order.Troops.Count > 1)
            {
                troop2 = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[1].Id);
            }

            if (troop1 != null) troopRoster.AddToCounts(troop1, 12);
            if (troop2 != null) troopRoster.AddToCounts(troop2, 8);

            var (mountId, harnessId) = GetOrderMountAndHarness(order);

            MobileParty roamingParty = ErrantOrderPartyComponent.CreateWithTroopRoster(
                spawnTown.GatePosition,
                2.0f,
                spawnTown,
                partyName,
                clan,
                troopRoster,
                prisonerRoster,
                mountId,
                harnessId,
                customPartyBaseSpeed: 4.6f,
                avoidHostileActions: false
            );

            if (!EnsureErrantFaction(roamingParty, spawnTown, order))
            {
                return null;
            }
            OrderBannerService.ApplyToParty(order, roamingParty, "errant_spawn");
            roamingParty.Aggressiveness = 1.0f;
            roamingParty.ShouldJoinPlayerBattles = false;
            roamingParty.Party.SetVisualAsDirty();

            ItemObject? grain = DefaultItems.Grain;
            if (grain != null)
            {
                roamingParty.ItemRoster.AddToCounts(grain, 40);
            }

            PickNextRoamingDestination(roamingParty, order);

            if (!_roamingPartiesByOrder.TryGetValue(order.Id, out var list))
            {
                list = new List<string>();
                _roamingPartiesByOrder[order.Id] = list;
            }
            list.Add(roamingParty.StringId);
            _nextRoamingSpawnTime[order.Id] = CampaignTime.DaysFromNow(order.Patrol.SpawnIntervalDays > 0 ? order.Patrol.SpawnIntervalDays : 7);

            return roamingParty;
        }

        private void PickNextRoamingDestination(MobileParty mobileParty, KnighthoodOrder order)
        {
            List<Settlement> culturalSettlements = Settlement.All
                .Where(s => (s.IsTown || s.IsCastle) && !s.IsUnderSiege && s.Culture?.StringId == order.CultureId)
                .ToList();

            List<Settlement> allSettlements = Settlement.All
                .Where(s => (s.IsTown || s.IsCastle) && !s.IsUnderSiege)
                .ToList();

            List<(Settlement Settlement, MobileParty.NavigationType Navigation, bool FromPort)> GetReachable(List<Settlement> candidates)
            {
                var reachable = new List<(Settlement, MobileParty.NavigationType, bool)>();
                foreach (Settlement candidate in candidates)
                {
                    AiHelper.GetBestNavigationTypeAndAdjustedDistanceOfSettlementForMobileParty(
                        mobileParty, candidate, false, out var navigation, out _, out var fromPort);
                    if (navigation != MobileParty.NavigationType.None)
                        reachable.Add((candidate, navigation, fromPort));
                }
                return reachable;
            }

            var possibleSettlements = GetReachable(culturalSettlements);
            if (possibleSettlements.Count == 0)
                possibleSettlements = GetReachable(allSettlements);

            if (possibleSettlements.Count > 0)
            {
                var destination = possibleSettlements[MBRandom.RandomInt(possibleSettlements.Count)];
                mobileParty.SetMovePatrolAroundSettlement(destination.Settlement, destination.Navigation, destination.FromPort);
            }
        }

        private void OnHourlyTickParty(MobileParty mobileParty)
        {
            if (mobileParty == null || !mobileParty.IsActive) return;
            ProcessPendingErrantTransformation(mobileParty);

            if (mobileParty.IsLordParty && !mobileParty.IsMainParty && mobileParty.CurrentSettlement != null &&
                mobileParty.ActualClan != null && mobileParty.ActualClan != Clan.PlayerClan)
            {
                TryRecruitOrderTroopsForPatronLord(mobileParty, mobileParty.CurrentSettlement);
            }

            if (IsChapterPatrol(mobileParty, out var settlement, out var data, out _) && settlement != null)
            {
                if (mobileParty.MapEvent == null)
                {
                    var chapterOrder = GetChapterOrder(settlement);
                    if (chapterOrder != null)
                        TransferChapterPatrolToOwner(mobileParty, settlement, chapterOrder);
                }

                bool isEscortingPlayer = IsPatrolEscortingPlayer(mobileParty, data);

                if (isEscortingPlayer && mobileParty.MapEvent == null)
                {
                    if (mobileParty.CurrentSettlement != null && MobileParty.MainParty.CurrentSettlement != mobileParty.CurrentSettlement)
                    {
                        LeaveSettlementAction.ApplyForParty(mobileParty);
                    }
                    if (mobileParty.DefaultBehavior != AiBehavior.EscortParty || mobileParty.TargetParty != MobileParty.MainParty)
                    {
                        mobileParty.SetMoveEscortParty(MobileParty.MainParty, MobileParty.NavigationType.Default, false);
                    }
                }
                else if ((data?.PatrolState == ChapterPatrolState.Returning || data?.PatrolState == ChapterPatrolState.Recovering) &&
                    !isEscortingPlayer && !settlement.IsUnderSiege && mobileParty.CurrentSettlement == null && mobileParty.MapEvent == null)
                {
                    SendChapterPatrolToSettlement(mobileParty, settlement);
                }
                else if (data?.PatrolState == ChapterPatrolState.OnPatrol && !isEscortingPlayer && mobileParty.MapEvent == null)
                {
                    if (mobileParty.CurrentSettlement != null && !settlement.IsUnderSiege)
                    {
                        LeaveSettlementAction.ApplyForParty(mobileParty);
                        mobileParty.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);
                    }
                    else if (mobileParty.CurrentSettlement == null && mobileParty.TargetSettlement == null && mobileParty.TargetParty == null)
                    {
                        mobileParty.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);
                    }
                }
            }
            else if (IsRoamingOrderParty(mobileParty, out var roamingOrder) && roamingOrder != null)
            {
                if (mobileParty.CurrentSettlement == null && mobileParty.MapEvent == null && mobileParty.TargetParty == null)
                {
                    bool targetUnreachable = false;
                    if (mobileParty.TargetSettlement != null)
                    {
                        AiHelper.GetBestNavigationTypeAndAdjustedDistanceOfSettlementForMobileParty(
                            mobileParty, mobileParty.TargetSettlement, false, out var navigation, out _, out _);
                        targetUnreachable = navigation == MobileParty.NavigationType.None;
                    }

                    if (mobileParty.TargetSettlement == null || targetUnreachable)
                        PickNextRoamingDestination(mobileParty, roamingOrder);
                }
            }
        }

        private void OnAiHourlyTick(MobileParty mobileParty, PartyThinkParams p)
        {
            if (mobileParty == null || !mobileParty.IsActive) return;

            // 1. Pattuglie dei Capitoli
            if (IsChapterPatrol(mobileParty, out var settlement, out var patrolData, out var order) && settlement != null && order != null)
            {
                if (mobileParty.MapEvent != null || mobileParty.CurrentSettlement?.SiegeEvent != null) return;

                // MbEvent.AddNonSerializedListener is LIFO: BKO runs BEFORE vanilla AiVisitSettlementBehavior.
                // Setting DoNotChangeBehavior = true prevents AiPartyThinkBehavior from applying vanilla GoToSettlement scores later,
                // while preserving short-term tactical initiative (MobilePartyAi) and letting BKO drive patrol orders directly.
                p.DoNotChangeBehavior = true;

                if (IsPatrolEscortingPlayer(mobileParty, patrolData))
                {
                    if (mobileParty.CurrentSettlement != null && MobileParty.MainParty.CurrentSettlement != mobileParty.CurrentSettlement)
                    {
                        LeaveSettlementAction.ApplyForParty(mobileParty);
                    }
                    if (mobileParty.DefaultBehavior != AiBehavior.EscortParty || mobileParty.TargetParty != MobileParty.MainParty)
                    {
                        mobileParty.SetMoveEscortParty(MobileParty.MainParty, MobileParty.NavigationType.Default, false);
                    }
                    return;
                }

                if (patrolData?.PatrolState == ChapterPatrolState.Recovering && mobileParty.CurrentSettlement == settlement)
                {
                    return;
                }

                if ((patrolData?.PatrolState == ChapterPatrolState.Returning || patrolData?.PatrolState == ChapterPatrolState.Recovering) &&
                    !settlement.IsUnderSiege)
                {
                    if (mobileParty.CurrentSettlement != settlement)
                    {
                        SendChapterPatrolToSettlement(mobileParty, settlement);
                    }
                    return;
                }

                if (mobileParty.CurrentSettlement != null && !settlement.IsUnderSiege)
                {
                    LeaveSettlementAction.ApplyForParty(mobileParty);
                }

                bool canRespond = patrolData != null &&
                                  (patrolData.PatrolState == ChapterPatrolState.OnPatrol || patrolData.PatrolState == ChapterPatrolState.Responding) &&
                                  KnighthoodOrderSettings.Instance?.EnableChapterPatrols == true;
                string interventionReason = string.Empty;
                MobileParty? interventionTarget = canRespond
                    ? FindChapterPatrolInterventionTarget(mobileParty, settlement, out interventionReason)
                    : null;

                if (interventionTarget != null)
                {
                    if (patrolData!.RespondingToPartyId != interventionTarget.StringId)
                    {
                        patrolData.RespondingToPartyId = interventionTarget.StringId;
                        CampaignDiagnosticsLogger.Log("patrol_intervention_selected", new
                        {
                            settlement = settlement.StringId,
                            party = mobileParty.StringId,
                            target = interventionTarget.StringId,
                            reason = interventionReason
                        });
                    }

                    patrolData.PatrolState = ChapterPatrolState.Responding;
                    AiHelper.GetBestNavigationTypeAndDistanceOfMobilePartyForMobileParty(
                        mobileParty, interventionTarget, out var interventionNavigation, out _);
                    if (interventionNavigation != MobileParty.NavigationType.None)
                    {
                        SetPartyAiAction.GetActionForEngagingParty(mobileParty, interventionTarget, interventionNavigation, isFromPort: false);
                    }
                    return;
                }
                else if (patrolData?.PatrolState == ChapterPatrolState.Responding)
                {
                    patrolData.PatrolState = ChapterPatrolState.OnPatrol;
                    patrolData.RespondingToPartyId = null;
                    CampaignDiagnosticsLogger.Log("patrol_intervention_ended", new
                    {
                        settlement = settlement.StringId,
                        party = mobileParty.StringId
                    });
                }

                // Prefer defending a bound village currently under raid; otherwise patrol around the chapter or its bound villages.
                Settlement patrolTarget = settlement;
                if (settlement.BoundVillages != null)
                {
                    var raidedVillage = settlement.BoundVillages
                        .Select(v => v.Settlement)
                        .FirstOrDefault(s => s != null && s.IsUnderRaid);
                    if (raidedVillage != null)
                    {
                        patrolTarget = raidedVillage;
                    }
                    else if (mobileParty.DefaultBehavior == AiBehavior.PatrolAroundPoint &&
                             mobileParty.TargetSettlement != null &&
                             (mobileParty.TargetSettlement == settlement ||
                              settlement.BoundVillages.Any(v => v.Settlement == mobileParty.TargetSettlement)) &&
                             MBRandom.RandomFloat < 0.70f)
                    {
                        patrolTarget = mobileParty.TargetSettlement;
                    }
                    else if (MBRandom.RandomFloat < 0.35f)
                    {
                        var reachableVillages = settlement.BoundVillages
                            .Select(v => v.Settlement)
                            .Where(s => s != null)
                            .ToList();
                        if (reachableVillages.Count > 0)
                        {
                            patrolTarget = reachableVillages[MBRandom.RandomInt(reachableVillages.Count)];
                        }
                    }
                }

                AiHelper.GetBestNavigationTypeAndAdjustedDistanceOfSettlementForMobileParty(mobileParty, patrolTarget, false, out var bestNav, out _, out var isFromPort);
                if (bestNav == MobileParty.NavigationType.None && patrolTarget != settlement)
                {
                    patrolTarget = settlement;
                    AiHelper.GetBestNavigationTypeAndAdjustedDistanceOfSettlementForMobileParty(mobileParty, settlement, false, out bestNav, out _, out isFromPort);
                }
                if (bestNav != MobileParty.NavigationType.None)
                {
                    SetPartyAiAction.GetActionForPatrollingAroundSettlement(mobileParty, patrolTarget, bestNav, isFromPort, isTargetingPort: false);
                }

                return;
            }

            // 2. Ordini Erranti
            if (IsRoamingOrderParty(mobileParty, out var roamingOrder) && roamingOrder != null)
            {
                if (mobileParty.MapEvent != null) return;

                if (KnighthoodOrderSettings.Instance?.InterOrderHostility == true && roamingOrder.RivalOrderIds != null && roamingOrder.RivalOrderIds.Count > 0)
                {
                    CheckAndEngageRivalParties(mobileParty, roamingOrder, p);
                }
            }
        }

        private void CheckAndEngageRivalParties(MobileParty party, KnighthoodOrder order, PartyThinkParams p)
        {
            float spotDistance = 25f;
            foreach (var rivalOrderId in order.RivalOrderIds)
            {
                MobileParty? rivalParty = GetActiveRivalPartyNearby(party, rivalOrderId, spotDistance);
                if (rivalParty != null && rivalParty.IsActive && rivalParty.MapEvent == null &&
                    party.MapFaction != null && rivalParty.MapFaction != null &&
                    party.MapFaction.IsAtWarWith(rivalParty.MapFaction))
                {
                    AIBehaviorData engageData = new AIBehaviorData(rivalParty, AiBehavior.EngageParty, MobileParty.NavigationType.Default, false, false, false);
                    p.AddBehaviorScore((engageData, 6.0f));
                    break;
                }
            }
        }

        private MobileParty? FindChapterPatrolInterventionTarget(MobileParty patrolParty, Settlement homeSettlement, out string reason)
        {
            reason = string.Empty;
            if (patrolParty.Army != null || patrolParty.AttachedTo != null || patrolParty.IsCurrentlyUsedByAQuest ||
                IsPatrolEscortingPlayer(patrolParty) || patrolParty.MapEvent != null)
            {
                return null;
            }

            float checkRadius = Campaign.Current.Models.MobilePartyAIModel.SettlementDefendingNearbyPartyCheckRadius;
            float patrolStrength = patrolParty.Party.GetCustomStrength(
                BattleSideEnum.Attacker, MapEvent.PowerCalculationContext.Estimated);
            MobileParty? bestTarget = null;
            float bestDistance = float.MaxValue;

            if (homeSettlement.BoundVillages != null)
            {
                foreach (Village village in homeSettlement.BoundVillages)
                {
                    Settlement villageSettlement = village.Settlement;
                    if (villageSettlement == null || !villageSettlement.IsUnderRaid) continue;

                    MapEvent? raid = villageSettlement.Party.MapEvent;
                    if (raid != null && raid.IsRaid && !raid.IsFinalized)
                    {
                        MobileParty? attacker = raid.AttackerSide.LeaderParty?.MobileParty;
                        if (attacker != null && IsBanditThreat(patrolParty, attacker) &&
                            IsFavorableToJoinEvent(patrolParty, raid) &&
                            IsWithinChapterPatrolResponseRange(patrolParty, attacker, checkRadius, out float distance) && distance < bestDistance)
                        {
                            bestTarget = attacker;
                            bestDistance = distance;
                            reason = "bound_village_raid_battle";
                        }
                    }
                    else
                    {
                        MobileParty? attacker = villageSettlement.LastAttackerParty;
                        if (attacker != null && IsBanditThreat(patrolParty, attacker) &&
                            patrolStrength > attacker.Party.GetCustomStrength(BattleSideEnum.Defender, MapEvent.PowerCalculationContext.Estimated) &&
                            IsWithinChapterPatrolResponseRange(patrolParty, attacker, checkRadius, out float distance) && distance < bestDistance)
                        {
                            bestTarget = attacker;
                            bestDistance = distance;
                            reason = "bound_village_raid";
                        }
                    }
                }
            }

            LocatableSearchData<MobileParty> nearbyParties = MobileParty.StartFindingLocatablesAroundPosition(
                patrolParty.Position.ToVec2(), checkRadius);
            for (MobileParty? nearby = MobileParty.FindNextLocatable(ref nearbyParties);
                 nearby != null;
                 nearby = MobileParty.FindNextLocatable(ref nearbyParties))
            {
                if (nearby == patrolParty || nearby.MapEvent == null || nearby.MapEvent.IsFinalized ||
                    nearby.MapFaction != patrolParty.MapFaction || !IsFavorableToJoinEvent(patrolParty, nearby.MapEvent))
                {
                    continue;
                }

                MobileParty? attacker = GetBanditOpponentLeader(patrolParty, nearby.MapEvent);
                if (attacker == null || !IsWithinChapterPatrolResponseRange(patrolParty, attacker, checkRadius, out float distance) || distance >= bestDistance)
                    continue;

                bestTarget = attacker;
                bestDistance = distance;
                reason = nearby.MapEvent.IsRaid ? "ally_support_raid" : "ally_support_bandit_battle";
            }

            return bestTarget;
        }

        private static bool IsBanditThreat(MobileParty patrolParty, MobileParty target)
        {
            return target.IsActive && target.IsBandit && target.MapFaction != null &&
                   patrolParty.MapFaction.IsAtWarWith(target.MapFaction);
        }

        private static bool IsWithinChapterPatrolResponseRange(MobileParty patrolParty, MobileParty target, float maximumDistance, out float distance)
        {
            AiHelper.GetBestNavigationTypeAndDistanceOfMobilePartyForMobileParty(
                patrolParty, target, out var navigationType, out distance);
            return navigationType != MobileParty.NavigationType.None && distance <= maximumDistance;
        }

        private static bool IsFavorableToJoinEvent(MobileParty patrolParty, MapEvent mapEvent)
        {
            if (mapEvent.IsFinalized || (!mapEvent.IsRaid && !mapEvent.IsFieldBattle) || patrolParty.MapFaction == null) return false;

            float friendlyStrength = patrolParty.Party.GetCustomStrength(
                BattleSideEnum.Attacker, MapEvent.PowerCalculationContext.PlainBattle);
            float enemyStrength = 0f;
            bool hasBanditEnemy = false;

            foreach (MapEventParty eventParty in mapEvent.AttackerSide.Parties)
            {
                if (eventParty.Party.MapFaction == patrolParty.MapFaction)
                    friendlyStrength += eventParty.Party.GetCustomStrength(BattleSideEnum.Attacker, MapEvent.PowerCalculationContext.PlainBattle);
                else
                {
                    enemyStrength += eventParty.Party.GetCustomStrength(BattleSideEnum.Defender, MapEvent.PowerCalculationContext.PlainBattle);
                    hasBanditEnemy |= eventParty.Party.MobileParty?.IsBandit == true &&
                                       patrolParty.MapFaction.IsAtWarWith(eventParty.Party.MapFaction);
                }
            }

            foreach (MapEventParty eventParty in mapEvent.DefenderSide.Parties)
            {
                if (eventParty.Party.MapFaction == patrolParty.MapFaction)
                    friendlyStrength += eventParty.Party.GetCustomStrength(BattleSideEnum.Defender, MapEvent.PowerCalculationContext.PlainBattle);
                else
                {
                    enemyStrength += eventParty.Party.GetCustomStrength(BattleSideEnum.Attacker, MapEvent.PowerCalculationContext.PlainBattle);
                    hasBanditEnemy |= eventParty.Party.MobileParty?.IsBandit == true &&
                                       patrolParty.MapFaction.IsAtWarWith(eventParty.Party.MapFaction);
                }
            }

            return hasBanditEnemy && friendlyStrength > enemyStrength;
        }

        private static MobileParty? GetBanditOpponentLeader(MobileParty patrolParty, MapEvent mapEvent)
        {
            MapEventSide? friendlySide = mapEvent.AttackerSide.Parties.Any(x => x.Party.MapFaction == patrolParty.MapFaction)
                ? mapEvent.AttackerSide
                : mapEvent.DefenderSide.Parties.Any(x => x.Party.MapFaction == patrolParty.MapFaction)
                    ? mapEvent.DefenderSide
                    : null;
            if (friendlySide == null) return null;

            MapEventSide enemySide = friendlySide.OtherSide;
            if (!enemySide.Parties.Any(x => x.Party.MobileParty?.IsBandit == true)) return null;
            return enemySide.Parties.Select(x => x.Party.MobileParty).FirstOrDefault(x => x?.IsBandit == true);
        }

        private MobileParty? GetActiveRivalPartyNearby(MobileParty currentParty, string rivalOrderId, float maxDistance)
        {
            if (_roamingPartiesByOrder.TryGetValue(rivalOrderId, out var rivalRoamingIds) && rivalRoamingIds != null)
            {
                foreach (var rId in rivalRoamingIds)
                {
                    var other = Campaign.Current.CampaignObjectManager.Find<MobileParty>(rId);
                    if (other != null && other != currentParty && other.IsActive)
                    {
                        if (currentParty.GetPosition2D.Distance(other.GetPosition2D) <= maxDistance)
                        {
                            return other;
                        }
                    }
                }
            }

            return null;
        }

        private void OnMobilePartyDestroyed(MobileParty mobileParty, PartyBase destroyerParty)
        {
            if (mobileParty == null) return;
            _pendingErrantPartyOrders.Remove(mobileParty.StringId);

            foreach (var kvp in _chapters)
            {
                if (kvp.Value.ActivePatrolPartyId == mobileParty.StringId)
                {
                    kvp.Value.ActivePatrolPartyId = null;
                    var settlement = Settlement.Find(kvp.Key);
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    int interval = Math.Max(0, KnighthoodOrderSettings.Instance?.PatrolReformationCooldownDays ?? 21);
                    kvp.Value.PatrolState = ChapterPatrolState.AwaitingReformation;
                    kvp.Value.RespondingToPartyId = null;
                    kvp.Value.NextPatrolSpawnTime = CampaignTime.DaysFromNow(interval);
                    kvp.Value.NextPatrolChapterVisitTime = CampaignTime.Zero;
                    kvp.Value.PatrolBulwarkReplacementProgress = 0f;
                    kvp.Value.PatrolKnightReplacementProgress = 0f;
                    CampaignDiagnosticsLogger.Log("patrol_destroyed", new
                    {
                        settlement = kvp.Key,
                        order = order?.Id,
                        party = mobileParty.StringId,
                        reformation_cooldown_days = interval
                    });

                    if (settlement != null && settlement.OwnerClan == Clan.PlayerClan)
                    {
                        InformationManager.DisplayMessage(new InformationMessage(
                            BkoText.S("{=bko_msg_patrol_destroyed}[Knighthood Orders] The patrol of {ORDER_NAME} defending {SETTLEMENT_NAME} has been destroyed: a new patrol will muster in {DAYS} days.",
                                ("ORDER_NAME", order?.Name ?? new TextObject("")), ("SETTLEMENT_NAME", settlement.Name), ("DAYS", interval)),
                            Color.FromUint(0xFFFF5555)));
                    }
                    break;
                }
            }

            foreach (var kvp in _roamingPartiesByOrder)
            {
                if (kvp.Value != null && kvp.Value.Contains(mobileParty.StringId))
                {
                    kvp.Value.Remove(mobileParty.StringId);
                    var order = KnighthoodOrderManager.Instance.GetOrderById(kvp.Key);
                    int interval = order?.Patrol.SpawnIntervalDays ?? 7;
                    _nextRoamingSpawnTime[kvp.Key] = CampaignTime.DaysFromNow(interval);
                    break;
                }
            }
        }

        private bool IsThereHideoutNearSettlement(Settlement settlement)
        {
            float maxDist = 80f;
            foreach (var s in Settlement.All)
            {
                if (s.IsHideout && s.Hideout != null && s.Hideout.IsInfested)
                {
                    if (settlement.GetPosition2D.Distance(s.GetPosition2D) <= maxDist)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        #endregion
    }
}
