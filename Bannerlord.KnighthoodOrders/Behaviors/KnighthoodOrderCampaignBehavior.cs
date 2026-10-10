using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Services;
using Bannerlord.KnighthoodOrders.Settings;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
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
    public class KnighthoodOrderCampaignBehavior : CampaignBehaviorBase
    {
        private Dictionary<string, SettlementChapterData> _chapters = new();
        private Dictionary<string, int> _orderFavor = new();
        private Dictionary<string, string> _roamingOrderParties = new();
        private Dictionary<string, CampaignTime> _nextRoamingSpawnTime = new();
        private Dictionary<string, OrderQuestData> _activeOrderQuests = new();
        private Dictionary<string, int> _orderRequisitionQuotaKnights = new();
        private Dictionary<string, int> _orderRequisitionQuotaBulwarks = new();
        private Dictionary<string, CampaignTime> _seasonQuotaResetTime = new();
        private Dictionary<string, CampaignTime> _nextHorseTitheTime = new();
        private Dictionary<string, CampaignTime> _nextPrisonerTitheTime = new();
        private readonly Dictionary<string, OrderQuestData> _pendingQuestOffers = new();

        public static KnighthoodOrderCampaignBehavior? Current { get; private set; }

        public KnighthoodOrderCampaignBehavior()
        {
            Current = this;
        }

        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
            CampaignEvents.DailyTickSettlementEvent.AddNonSerializedListener(this, OnDailyTickSettlement);
            CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, OnDailyTick);
            CampaignEvents.SettlementEntered.AddNonSerializedListener(this, OnSettlementEntered);
            CampaignEvents.LocationCharactersAreReadyToSpawnEvent.AddNonSerializedListener(this, LocationCharactersAreReadyToSpawn);
            CampaignEvents.TournamentFinished.AddNonSerializedListener(this, OnTournamentFinished);
            CampaignEvents.OnHideoutDeactivatedEvent.AddNonSerializedListener(this, OnHideoutDeactivated);
            CampaignEvents.HourlyTickPartyEvent.AddNonSerializedListener(this, OnHourlyTickParty);
            CampaignEvents.AiHourlyTickEvent.AddNonSerializedListener(this, OnAiHourlyTick);
            CampaignEvents.MobilePartyDestroyed.AddNonSerializedListener(this, OnMobilePartyDestroyed);
            CampaignEvents.OnBuildingLevelChangedEvent.AddNonSerializedListener(this, OnBuildingLevelChanged);
        }

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("_chapters", ref _chapters);
            if (_chapters == null)
            {
                _chapters = new Dictionary<string, SettlementChapterData>();
            }

            dataStore.SyncData("_orderFavor", ref _orderFavor);
            if (_orderFavor == null)
            {
                _orderFavor = new Dictionary<string, int>();
            }

            dataStore.SyncData("_roamingOrderParties", ref _roamingOrderParties);
            if (_roamingOrderParties == null)
            {
                _roamingOrderParties = new Dictionary<string, string>();
            }

            dataStore.SyncData("_nextRoamingSpawnTime", ref _nextRoamingSpawnTime);
            if (_nextRoamingSpawnTime == null)
            {
                _nextRoamingSpawnTime = new Dictionary<string, CampaignTime>();
            }

            dataStore.SyncData("_activeOrderQuests", ref _activeOrderQuests);
            if (_activeOrderQuests == null)
            {
                _activeOrderQuests = new Dictionary<string, OrderQuestData>();
            }

            dataStore.SyncData("_orderRequisitionQuotaKnights", ref _orderRequisitionQuotaKnights);
            if (_orderRequisitionQuotaKnights == null)
            {
                _orderRequisitionQuotaKnights = new Dictionary<string, int>();
            }

            dataStore.SyncData("_orderRequisitionQuotaBulwarks", ref _orderRequisitionQuotaBulwarks);
            if (_orderRequisitionQuotaBulwarks == null)
            {
                _orderRequisitionQuotaBulwarks = new Dictionary<string, int>();
            }

            dataStore.SyncData("_seasonQuotaResetTime", ref _seasonQuotaResetTime);
            if (_seasonQuotaResetTime == null)
            {
                _seasonQuotaResetTime = new Dictionary<string, CampaignTime>();
            }

            dataStore.SyncData("_nextHorseTitheTime", ref _nextHorseTitheTime);
            if (_nextHorseTitheTime == null)
            {
                _nextHorseTitheTime = new Dictionary<string, CampaignTime>();
            }

            dataStore.SyncData("_nextPrisonerTitheTime", ref _nextPrisonerTitheTime);
            if (_nextPrisonerTitheTime == null)
            {
                _nextPrisonerTitheTime = new Dictionary<string, CampaignTime>();
            }

            foreach (var kvp in _chapters)
            {
                if (kvp.Value.TrainingQueue == null)
                {
                    kvp.Value.TrainingQueue = new List<OrderTrainingBatch>();
                }
            }
        }

        #region Public Chapter Query & Management API

        public SettlementChapterData? GetChapterData(Settlement? settlement)
        {
            if (settlement == null) return null;
            return _chapters.TryGetValue(settlement.StringId, out var data) ? data : null;
        }

        public KnighthoodOrder? GetChapterOrder(Settlement? settlement)
        {
            var data = GetChapterData(settlement);
            if (data == null || string.IsNullOrEmpty(data.OrderId)) return null;
            return KnighthoodOrderManager.Instance.GetOrderById(data.OrderId);
        }

        public bool HasChapter(Settlement? settlement)
        {
            return GetChapterData(settlement) != null;
        }

        public int GetOrderFavor(string orderId)
        {
            if (string.IsNullOrEmpty(orderId)) return 0;
            return _orderFavor.TryGetValue(orderId, out int favor) ? favor : 0;
        }

        public void AddOrderFavor(string orderId, int amount)
        {
            if (string.IsNullOrEmpty(orderId)) return;
            int current = GetOrderFavor(orderId);
            int newFavor = Math.Max(0, current + amount);
            _orderFavor[orderId] = newFavor;

            if (amount > 0)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    $"[Knighthood Orders] Gained +{amount} Favor with {orderId} (Total: {newFavor})",
                    Color.FromUint(0xFF33CC33)));
            }
        }

        public void FoundChapter(Settlement settlement, KnighthoodOrder order)
        {
            if (settlement == null || order == null) return;

            var data = new SettlementChapterData(order.Id, 1);
            _chapters[settlement.StringId] = data;

            // Inizializza il Precettore dell'Ordine nel feudo
            GetOrCreatePreceptor(settlement, order);

            // Assegna un primo contingente di 35 punti Favore dell'Ordine al giocatore
            AddOrderFavor(order.Id, 35);

            // Assicura l'edificio a livello 1 in Town.Buildings
            KnighthoodBuildingManager.Instance.AddChapterBuildingToSettlement(settlement, order, 1);

            Debug.Print($"[BKO] Fondato Capitolo di '{order.Id}' a '{settlement.Name}' (Tier 1).");
            InformationManager.DisplayMessage(new InformationMessage(
                $"Chapter of {order.Name} has been established in {settlement.Name}! Gained 35 Order Favor.",
                Color.FromUint(0xFF33CC33)));
        }

        public void GrantCharter(Settlement settlement, KnighthoodOrder order)
        {
            if (settlement == null || order == null || settlement.Town == null) return;

            var data = new SettlementChapterData(order.Id, 0);
            _chapters[settlement.StringId] = data;

            var building = KnighthoodBuildingManager.Instance.AddChapterBuildingToSettlement(settlement, order, 0);
            if (building != null && !settlement.Town.BuildingsInProgress.Contains(building))
            {
                settlement.Town.BuildingsInProgress.Enqueue(building);
            }

            Debug.Print($"[BKO] Concessa carta dell'ordine '{order.Id}' a '{settlement.Name}' (Cantiere Edile Livello 0 avviato).");
        }

        public bool UpgradeChapter(Settlement settlement)
        {
            var data = GetChapterData(settlement);
            if (data == null || data.ChapterTier >= 3) return false;

            var order = GetChapterOrder(settlement);
            if (order == null) return false;

            int nextTier = data.ChapterTier + 1;
            data.ChapterTier = nextTier;

            var bld = KnighthoodBuildingManager.Instance.GetChapterBuilding(settlement);
            if (bld != null && bld.CurrentLevel < nextTier)
            {
                bld.CurrentLevel = nextTier;
            }

            // Premia con +25 Favore per il potenziamento se del giocatore
            if (settlement.OwnerClan == Clan.PlayerClan)
            {
                AddOrderFavor(order.Id, 25);
            }

            Debug.Print($"[BKO] Capitolo di '{order.Id}' a '{settlement.Name}' potenziato a Tier {nextTier}.");
            InformationManager.DisplayMessage(new InformationMessage(
                $"The Chapter of {order.Name} in {settlement.Name} has been upgraded to Tier {nextTier}!",
                Color.FromUint(0xFF33CC33)));

            if (nextTier >= 3)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    $"[Knighthood Orders] The Chapter of {order.Name} has reached Tier 3! An armed vanguard patrol will now protect {settlement.Name} and its lands.",
                    Color.FromUint(0xFF33CC33)));
            }
            return true;
        }

        private void OnBuildingLevelChanged(Town town, Building building, int levelChange)
        {
            if (town?.Settlement == null || building?.BuildingType == null) return;

            var order = KnighthoodBuildingManager.Instance.GetOrderForBuilding(building);
            if (order == null) return;

            var settlement = town.Settlement;
            var data = GetChapterData(settlement);
            if (data == null) return;

            int oldTier = data.ChapterTier;
            int newTier = building.CurrentLevel;
            data.ChapterTier = newTier;

            if (oldTier == 0 && newTier >= 1)
            {
                // Inaugurazione ufficiale del capitolo!
                GetOrCreatePreceptor(settlement, order);

                if (settlement.OwnerClan == Clan.PlayerClan)
                {
                    AddOrderFavor(order.Id, 35);
                    InformationManager.DisplayMessage(new InformationMessage(
                        $"[Knighthood Orders] The Chapterhouse of {order.Name} in {settlement.Name} has completed construction (Tier 1)! The Chapter is now officially active. Gained +35 Order Favor.",
                        Color.FromUint(0xFF33CC33)));
                }
                else
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        $"[Knighthood Orders] The Chapterhouse of {order.Name} in {settlement.Name} has finished construction under the patronage of {settlement.OwnerClan?.Name}.",
                        Color.FromUint(0xFFE0E0E0)));
                }
            }
            else if (newTier > oldTier)
            {
                if (settlement.OwnerClan == Clan.PlayerClan)
                {
                    AddOrderFavor(order.Id, 20);
                    InformationManager.DisplayMessage(new InformationMessage(
                        $"[Knighthood Orders] The Chapterhouse of {order.Name} in {settlement.Name} has been upgraded to Tier {newTier}! Gained +20 Order Favor.",
                        Color.FromUint(0xFF33CC33)));
                }

                if (newTier >= 3)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        $"[Knighthood Orders] The Chapter of {order.Name} in {settlement.Name} has reached Tier 3! An armed vanguard patrol will now protect {settlement.Name} and its lands.",
                        Color.FromUint(0xFF33CC33)));
                }
            }
        }

        public Hero? GetOrCreatePreceptor(Settlement settlement, KnighthoodOrder order)
        {
            var data = GetChapterData(settlement);
            if (data == null) return null;

            if (data.PreceptorHero != null && data.PreceptorHero.IsAlive)
            {
                if (data.PreceptorHero.CurrentSettlement != settlement)
                {
                    EnterSettlementAction.ApplyForCharacterOnly(data.PreceptorHero, settlement);
                }
                return data.PreceptorHero;
            }

            string preceptorTemplateId = !string.IsNullOrEmpty(order.PreceptorId) ? order.PreceptorId : "steel_lily_preceptor";
            CharacterObject? template = MBObjectManager.Instance?.GetObject<CharacterObject>(preceptorTemplateId);
            if (template == null)
            {
                template = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");
            }

            if (template == null) return null;

            try
            {
                Clan? orderClan = settlement.OwnerClan ?? Clan.PlayerClan;
                Hero preceptor = HeroCreator.CreateSpecialHero(template, settlement, orderClan, null, 42);
                preceptor.SetName(template.Name, template.Name);
                preceptor.ChangeState(Hero.CharacterStates.Active);
                EnterSettlementAction.ApplyForCharacterOnly(preceptor, settlement);

                data.PreceptorHero = preceptor;
                Debug.Print($"[BKO] Creato Precettore '{preceptor.Name}' per il capitolo di '{order.Id}' a '{settlement.Name}'.");
                return preceptor;
            }
            catch (Exception ex)
            {
                Debug.Print($"[BKO] Errore nella creazione del Precettore: {ex.Message}");
                return null;
            }
        }

        public static int GetMaxKnightsForTier(int tier)
        {
            return tier switch
            {
                1 => 10,
                2 => 15,
                3 => 20,
                _ => 20
            };
        }

        public static int GetMaxBulwarksForTier(int tier)
        {
            return tier switch
            {
                1 => 15,
                2 => 22,
                3 => 30,
                _ => 30
            };
        }

        public static int GetOrderTroopCountInGarrison(Settlement settlement, string troopId)
        {
            if (settlement?.Town?.GarrisonParty?.MemberRoster == null) return 0;
            CharacterObject? troop = MBObjectManager.Instance?.GetObject<CharacterObject>(troopId);
            return troop != null ? settlement.Town.GarrisonParty.MemberRoster.GetTroopCount(troop) : 0;
        }

        #endregion

        #region Order Ranks, Quotas & Tithes Cooldowns

        public OrderRank GetPlayerOrderRank(string orderId)
        {
            int favor = GetOrderFavor(orderId);
            if (favor < 50) return OrderRank.Outsider;
            if (favor < 150) return OrderRank.LayBrother;
            if (favor < 300) return OrderRank.KnightBrother;
            if (favor < 500) return OrderRank.Commander;
            return OrderRank.Grandmaster;
        }

        public string GetRankTitle(OrderRank rank)
        {
            return rank switch
            {
                OrderRank.Outsider => "Outsider",
                OrderRank.LayBrother => "Lay Brother",
                OrderRank.KnightBrother => "Knight Brother",
                OrderRank.Commander => "Knight Commander",
                OrderRank.Grandmaster => "Grandmaster",
                _ => "Outsider"
            };
        }

        public void CheckAndResetSeasonalQuota(string orderId)
        {
            if (!_seasonQuotaResetTime.TryGetValue(orderId, out var resetTime) || resetTime.IsPast || resetTime == CampaignTime.Zero)
            {
                _orderRequisitionQuotaKnights[orderId] = 0;
                _orderRequisitionQuotaBulwarks[orderId] = 0;
                _seasonQuotaResetTime[orderId] = CampaignTime.DaysFromNow(21f);
            }
        }

        public int GetRemainingKnightsQuota(string orderId)
        {
            CheckAndResetSeasonalQuota(orderId);
            var rank = GetPlayerOrderRank(orderId);
            int max = rank switch
            {
                OrderRank.KnightBrother => 2,
                OrderRank.Commander => 4,
                OrderRank.Grandmaster => 8,
                _ => 0
            };
            int used = _orderRequisitionQuotaKnights.TryGetValue(orderId, out int val) ? val : 0;
            return Math.Max(0, max - used);
        }

        public int GetRemainingBulwarksQuota(string orderId)
        {
            CheckAndResetSeasonalQuota(orderId);
            var rank = GetPlayerOrderRank(orderId);
            int max = rank switch
            {
                OrderRank.LayBrother => 3,
                OrderRank.KnightBrother => 6,
                OrderRank.Commander => 12,
                OrderRank.Grandmaster => 20,
                _ => 0
            };
            int used = _orderRequisitionQuotaBulwarks.TryGetValue(orderId, out int val) ? val : 0;
            return Math.Max(0, max - used);
        }

        public void ConsumeRequisitionQuota(string orderId, bool isKnight, int count)
        {
            CheckAndResetSeasonalQuota(orderId);
            if (isKnight)
            {
                int current = _orderRequisitionQuotaKnights.TryGetValue(orderId, out int val) ? val : 0;
                _orderRequisitionQuotaKnights[orderId] = current + count;
            }
            else
            {
                int current = _orderRequisitionQuotaBulwarks.TryGetValue(orderId, out int val) ? val : 0;
                _orderRequisitionQuotaBulwarks[orderId] = current + count;
            }
        }

        public int GetDaysUntilQuotaReset(string orderId)
        {
            CheckAndResetSeasonalQuota(orderId);
            if (_seasonQuotaResetTime.TryGetValue(orderId, out var resetTime))
            {
                return Math.Max(1, (int)resetTime.RemainingDaysFromNow);
            }
            return 21;
        }

        public bool CanTitheHorses(string orderId, out int daysLeft)
        {
            daysLeft = 0;
            if (_nextHorseTitheTime.TryGetValue(orderId, out var nextTime) && !nextTime.IsPast && nextTime != CampaignTime.Zero)
            {
                daysLeft = Math.Max(1, (int)nextTime.RemainingDaysFromNow);
                return false;
            }
            return true;
        }

        public bool CanTithePrisoners(string orderId, out int daysLeft)
        {
            daysLeft = 0;
            if (_nextPrisonerTitheTime.TryGetValue(orderId, out var nextTime) && !nextTime.IsPast && nextTime != CampaignTime.Zero)
            {
                daysLeft = Math.Max(1, (int)nextTime.RemainingDaysFromNow);
                return false;
            }
            return true;
        }

        #endregion

        #region Knighthood Quests System

        public OrderQuestData? GetActiveOrderQuest(string orderId)
        {
            return _activeOrderQuests.TryGetValue(orderId, out var quest) ? quest : null;
        }

        public OrderQuestData GetOrCreatePendingQuestOffer(KnighthoodOrder order, Settlement settlement)
        {
            if (_pendingQuestOffers.TryGetValue(order.Id, out var pending) && !pending.IsExpired)
            {
                return pending;
            }

            KnighthoodOrder? rivalOrder = null;
            if (order.RivalOrderIds != null && order.RivalOrderIds.Count > 0)
            {
                foreach (var rId in order.RivalOrderIds)
                {
                    var r = KnighthoodOrderManager.Instance.GetOrderById(rId);
                    if (r != null) { rivalOrder = r; break; }
                }
            }
            if (rivalOrder == null)
            {
                rivalOrder = KnighthoodOrderManager.Instance.Orders.FirstOrDefault(o => o.Id != order.Id);
            }

            int roll = MBRandom.RandomInt(100);
            OrderQuestData quest;
            if (roll < 40 || rivalOrder == null)
            {
                quest = new OrderQuestData(
                    OrderQuestType.PurgeOutlawHost,
                    order.Id,
                    settlement.StringId,
                    CampaignTime.DaysFromNow(14f),
                    rewardFavor: 25,
                    rewardGold: 2000,
                    title: "Purge the Deserter Host",
                    description: $"A violent company of deserters is plundering supplies and terrorizing peasants near {settlement.Name}. Track them down and destroy them."
                );
            }
            else if (roll < 75 && rivalOrder != null)
            {
                quest = new OrderQuestData(
                    OrderQuestType.RivalTrialOfHonor,
                    order.Id,
                    settlement.StringId,
                    CampaignTime.DaysFromNow(14f),
                    rewardFavor: 35,
                    rewardGold: 3000,
                    title: $"Trial of Honor: {rivalOrder.Name}",
                    description: $"A vanguard company of our rivals, the {rivalOrder.Name}, is staging an armed foray near {settlement.Name}. Defeat them on the field of honor."
                );
            }
            else
            {
                quest = new OrderQuestData(
                    OrderQuestType.TournamentChampion,
                    order.Id,
                    settlement.StringId,
                    CampaignTime.DaysFromNow(14f),
                    rewardFavor: 20,
                    rewardGold: 1500,
                    title: "Champion of the Joust",
                    description: $"Enter a tournament in any city and emerge as champion, glorifying the name of {order.Name} across Calradia."
                );
            }

            _pendingQuestOffers[order.Id] = quest;
            return quest;
        }

        public void AcceptPendingQuest(KnighthoodOrder order, Settlement settlement)
        {
            if (!_pendingQuestOffers.TryGetValue(order.Id, out var quest)) return;

            if (quest.QuestType == OrderQuestType.PurgeOutlawHost)
            {
                SpawnOutlawQuestParty(quest, order, settlement);
            }
            else if (quest.QuestType == OrderQuestType.RivalTrialOfHonor)
            {
                SpawnRivalQuestParty(quest, order, settlement);
            }

            quest.State = OrderQuestState.InProgress;
            _activeOrderQuests[order.Id] = quest;
            _pendingQuestOffers.Remove(order.Id);

            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] Accepted Quest: '{quest.Title}' from {order.Name}!",
                Color.FromUint(0xFF33CC33)));
        }

        private void SpawnOutlawQuestParty(OrderQuestData quest, KnighthoodOrder order, Settlement settlement)
        {
            TextObject partyName = new TextObject("{=bko_outlaw_quest_name}Renegade Deserters Host");

            TroopRoster troopRoster = TroopRoster.CreateDummyTroopRoster();
            TroopRoster prisonerRoster = TroopRoster.CreateDummyTroopRoster();

            CharacterObject? deserterLeader = MBObjectManager.Instance?.GetObject<CharacterObject>("vlandian_champion")
                ?? MBObjectManager.Instance?.GetObject<CharacterObject>("imperial_menavliaton")
                ?? CharacterObject.All.FirstOrDefault(c => c.IsSoldier && c.Tier == 4);

            CharacterObject? bandit1 = MBObjectManager.Instance?.GetObject<CharacterObject>("mountain_bandits_raider")
                ?? MBObjectManager.Instance?.GetObject<CharacterObject>("looter");

            CharacterObject? bandit2 = MBObjectManager.Instance?.GetObject<CharacterObject>("looter");

            if (deserterLeader != null) troopRoster.AddToCounts(deserterLeader, 6);
            if (bandit1 != null) troopRoster.AddToCounts(bandit1, 14);
            if (bandit2 != null) troopRoster.AddToCounts(bandit2, 10);

            Clan? banditClan = Clan.BanditFactions.FirstOrDefault(c => c.StringId == "mountain_bandits")
                ?? Clan.BanditFactions.FirstOrDefault(c => c.StringId == "looters")
                ?? Clan.BanditFactions.FirstOrDefault();

            if (banditClan == null) return;

            Hero? owner = banditClan.Leader ?? settlement.OwnerClan?.Leader ?? Hero.MainHero;

            MobileParty outlawParty = CustomPartyComponent.CreateCustomPartyWithTroopRoster(
                settlement.GatePosition,
                4.0f,
                settlement,
                partyName,
                banditClan,
                troopRoster,
                prisonerRoster,
                owner,
                partyMountStringId: "t3_vlandia_horse",
                partyHarnessStringId: "chain_barding",
                customPartyBaseSpeed: 4.2f,
                avoidHostileActions: false
            );

            Hideout? hideout = SettlementHelper.FindNearestHideoutToSettlement(settlement, MobileParty.NavigationType.Default, null)
                ?? Settlement.All.FirstOrDefault(s => s.IsHideout)?.Hideout;

            if (hideout != null)
            {
                BanditPartyComponent.ConvertPartyToBanditParty(outlawParty, banditClan, hideout, false);
                outlawParty.ActualClan = banditClan;
            }
            else
            {
                var nonBanditClan = Clan.All.FirstOrDefault(c => c.IsMinorFaction) ?? settlement.MapFaction as Clan ?? Clan.PlayerClan;
                BanditPartyComponent.ConvertPartyToBanditParty(outlawParty, nonBanditClan, null, false);
                outlawParty.ActualClan = nonBanditClan;
            }

            outlawParty.Party.SetCustomName(partyName);
            outlawParty.Aggressiveness = 1.0f;
            outlawParty.SetPartyUsedByQuest(true);

            ItemObject? grain = DefaultItems.Grain;
            if (grain != null) outlawParty.ItemRoster.AddToCounts(grain, 30);

            outlawParty.Party.SetVisualAsDirty();
            outlawParty.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);

            quest.TargetPartyId = outlawParty.StringId;
            Debug.Print($"[BKO] Quest '{quest.Title}' avviata: creata masnada di disertori '{outlawParty.StringId}' attorno a '{settlement.Name}'.");
        }

        private void SpawnRivalQuestParty(OrderQuestData quest, KnighthoodOrder order, Settlement settlement)
        {
            KnighthoodOrder? rivalOrder = null;
            if (order.RivalOrderIds != null && order.RivalOrderIds.Count > 0)
            {
                foreach (var rId in order.RivalOrderIds)
                {
                    var r = KnighthoodOrderManager.Instance.GetOrderById(rId);
                    if (r != null) { rivalOrder = r; break; }
                }
            }
            if (rivalOrder == null)
            {
                rivalOrder = KnighthoodOrderManager.Instance.Orders.FirstOrDefault(o => o.Id != order.Id);
            }

            string rivalName = rivalOrder?.Name.ToString() ?? "Rival Order";
            TextObject partyName = new TextObject("{=bko_rival_quest_party}{RIVAL_NAME} Challenger Host");
            partyName.SetTextVariable("RIVAL_NAME", rivalName);

            TroopRoster troopRoster = TroopRoster.CreateDummyTroopRoster();
            TroopRoster prisonerRoster = TroopRoster.CreateDummyTroopRoster();

            CharacterObject? knightTroop = null;
            CharacterObject? bulwarkTroop = null;
            if (rivalOrder != null && rivalOrder.Troops.Count > 0)
            {
                bulwarkTroop = MBObjectManager.Instance?.GetObject<CharacterObject>(rivalOrder.Troops[0].Id);
                if (rivalOrder.Troops.Count > 1)
                {
                    knightTroop = MBObjectManager.Instance?.GetObject<CharacterObject>(rivalOrder.Troops[1].Id);
                }
            }

            if (bulwarkTroop == null)
            {
                bulwarkTroop = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_bulwark");
            }
            if (knightTroop == null)
            {
                knightTroop = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");
            }

            if (bulwarkTroop != null) troopRoster.AddToCounts(bulwarkTroop, 12);
            if (knightTroop != null) troopRoster.AddToCounts(knightTroop, 6);

            Clan? outlawClan = Clan.BanditFactions.FirstOrDefault(c => c.StringId == "deserters")
                ?? Clan.BanditFactions.FirstOrDefault(c => c.StringId == "mountain_bandits")
                ?? Clan.BanditFactions.FirstOrDefault();

            if (outlawClan == null) return;

            Hero? owner = outlawClan.Leader ?? settlement.OwnerClan?.Leader ?? Hero.MainHero;

            MobileParty rivalParty = CustomPartyComponent.CreateCustomPartyWithTroopRoster(
                settlement.GatePosition,
                4.0f,
                settlement,
                partyName,
                outlawClan,
                troopRoster,
                prisonerRoster,
                owner,
                partyMountStringId: "t3_vlandia_horse",
                partyHarnessStringId: "chain_barding",
                customPartyBaseSpeed: 4.4f,
                avoidHostileActions: false
            );

            Hideout? rivalHideout = SettlementHelper.FindNearestHideoutToSettlement(settlement, MobileParty.NavigationType.Default, null)
                ?? Settlement.All.FirstOrDefault(s => s.IsHideout)?.Hideout;

            if (rivalHideout != null)
            {
                BanditPartyComponent.ConvertPartyToBanditParty(rivalParty, outlawClan, rivalHideout, false);
                rivalParty.ActualClan = outlawClan;
            }
            else
            {
                var nonBanditClan = Clan.All.FirstOrDefault(c => c.IsMinorFaction) ?? settlement.MapFaction as Clan ?? Clan.PlayerClan;
                BanditPartyComponent.ConvertPartyToBanditParty(rivalParty, nonBanditClan, null, false);
                rivalParty.ActualClan = nonBanditClan;
            }

            rivalParty.Party.SetCustomName(partyName);
            rivalParty.Aggressiveness = 1.0f;
            rivalParty.SetPartyUsedByQuest(true);

            ItemObject? grain = DefaultItems.Grain;
            if (grain != null) rivalParty.ItemRoster.AddToCounts(grain, 30);

            rivalParty.Party.SetVisualAsDirty();
            rivalParty.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);

            quest.TargetPartyId = rivalParty.StringId;
            Debug.Print($"[BKO] Quest '{quest.Title}' avviata: creata armata rivale '{rivalParty.StringId}' attorno a '{settlement.Name}'.");
        }

        public void CompleteActiveQuest(string orderId)
        {
            if (!_activeOrderQuests.TryGetValue(orderId, out var quest)) return;

            AddOrderFavor(orderId, quest.RewardFavor);
            GiveGoldAction.ApplyBetweenCharacters(null, Hero.MainHero, quest.RewardGold, true);

            var order = KnighthoodOrderManager.Instance.GetOrderById(orderId);
            string orderName = order?.Name.ToString() ?? "the Order";
            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] Quest Complete: '{quest.Title}'! Gained +{quest.RewardFavor} Favor with {orderName} and {quest.RewardGold} Gold.",
                Color.FromUint(0xFF33CC33)));

            _activeOrderQuests.Remove(orderId);
        }

        public void AbandonActiveQuest(string orderId)
        {
            if (!_activeOrderQuests.TryGetValue(orderId, out var quest)) return;

            if (!string.IsNullOrEmpty(quest.TargetPartyId))
            {
                MobileParty? party = Campaign.Current.CampaignObjectManager.Find<MobileParty>(quest.TargetPartyId);
                if (party != null && party.IsActive)
                {
                    DestroyPartyAction.Apply(null, party);
                }
            }

            _activeOrderQuests.Remove(orderId);
            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] You have abandoned the quest '{quest.Title}'.",
                Color.FromUint(0xFFFF5555)));
        }

        private void ProcessActiveQuestExpirations()
        {
            if (_activeOrderQuests == null || _activeOrderQuests.Count == 0) return;

            foreach (var kvp in _activeOrderQuests.ToList())
            {
                var quest = kvp.Value;
                if (quest.State == OrderQuestState.InProgress && quest.IsExpired)
                {
                    quest.State = OrderQuestState.Failed;
                    if (!string.IsNullOrEmpty(quest.TargetPartyId))
                    {
                        MobileParty? party = Campaign.Current.CampaignObjectManager.Find<MobileParty>(quest.TargetPartyId);
                        if (party != null && party.IsActive)
                        {
                            DestroyPartyAction.Apply(null, party);
                        }
                    }

                    var order = KnighthoodOrderManager.Instance.GetOrderById(quest.OrderId);
                    string orderName = order?.Name.ToString() ?? "Order";
                    InformationManager.DisplayMessage(new InformationMessage(
                        $"[Knighthood Orders] Quest Failed: The time limit for '{quest.Title}' ({orderName}) has expired.",
                        Color.FromUint(0xFFFF5555)));

                    _activeOrderQuests.Remove(kvp.Key);
                }
            }
        }

        #endregion

        #region Settlement & Daily Processing (Training Queue & Passive Garrison Replenishment)

        private void OnSettlementEntered(MobileParty mobileParty, Settlement settlement, Hero hero)
        {
            if (mobileParty == MobileParty.MainParty && HasChapter(settlement))
            {
                var order = GetChapterOrder(settlement);
                if (order != null)
                {
                    GetOrCreatePreceptor(settlement, order);
                }
            }
        }

        private void OnDailyTickSettlement(Settlement settlement)
        {
            if (settlement == null || (!settlement.IsTown && !settlement.IsCastle)) return;

            // 0. Valutazione decisionale periodica dei Lord IA per fondare capitoli
            ProcessAiChapterEvaluation(settlement);

            var data = GetChapterData(settlement);
            if (data == null || data.ChapterTier < 1) return;

            var order = KnighthoodOrderManager.Instance.GetOrderById(data.OrderId);
            if (order == null) return;
            string orderName = order.Name.ToString();

            // 1. Processamento Coda di Addestramento Manuale (Donazioni)
            if (data.TrainingQueue != null && data.TrainingQueue.Count > 0)
            {
                var completedBatches = new List<OrderTrainingBatch>();
                foreach (var batch in data.TrainingQueue)
                {
                    if (batch.IsCompleted)
                    {
                        completedBatches.Add(batch);
                    }
                }

                if (completedBatches.Count > 0)
                {
                    if (settlement.Town.GarrisonParty == null)
                    {
                        settlement.AddGarrisonParty();
                    }

                    foreach (var batch in completedBatches)
                    {
                        data.TrainingQueue.Remove(batch);

                        CharacterObject? targetTroop = MBObjectManager.Instance?.GetObject<CharacterObject>(batch.TargetTroopId);
                        if (targetTroop == null && !string.IsNullOrEmpty(batch.SourceTroopId))
                        {
                            targetTroop = MBObjectManager.Instance?.GetObject<CharacterObject>(batch.SourceTroopId);
                        }

                        if (settlement.Town.GarrisonParty != null && targetTroop != null)
                        {
                            settlement.Town.GarrisonParty.MemberRoster.AddToCounts(targetTroop, batch.Count);
                        }

                        string troopName = targetTroop?.Name.ToString() ?? batch.TargetTroopId;
                        InformationManager.DisplayMessage(new InformationMessage(
                            $"[Knighthood Orders] {batch.Count}x {troopName} have completed training in {orderName} and joined the garrison of {settlement.Name}!",
                            Color.FromUint(0xFF33CC33)));
                    }
                }
            }

            // 2. Generazione Passiva della Commenda Feudale con Tetti alla Pendor (Ogni 7 giorni)
            // Se la guarnigione è sotto i massimali (10/15 -> 15/22 -> 20/30), il capitolo addestra truppe autonome
            if (CampaignTime.Now.GetDayOfWeek == 0)
            {
                ProcessPassiveGarrisonReplenishment(settlement, data, order);
            }

            // 3. Effetti Passivi sul Feudo (Security, Loyalty, Prosperity, Food, Garrison XP):
            // Gestiti NATIVAMENTE dal BuildingType (BuildingEffectEnum) dell'edificio
            // e spiegati nei tooltip di gioco di Bannerlord!

            // 4. Pattuglie dell'Ordine su Mappa (Sbloccate al Tier 3)
            if (data.ChapterTier >= 3 && order.Patrol != null && order.Patrol.Enabled && KnighthoodOrderSettings.Instance?.EnableChapterPatrols == true)
            {
                CheckAndSpawnChapterPatrol(settlement, data, order);
            }
        }

        private void ProcessAiChapterEvaluation(Settlement settlement)
        {
            if (settlement == null || (!settlement.IsTown && !settlement.IsCastle)) return;
            if (settlement.OwnerClan == null || settlement.OwnerClan == Clan.PlayerClan) return;
            if (settlement.Town == null) return;

            var leader = settlement.OwnerClan.Leader;
            if (leader == null || !leader.IsAlive) return;

            // Throttle: controllo una volta a settimana per ciascun feudo in base al giorno della settimana
            if (Math.Abs(settlement.StringId.GetHashCode()) % 7 != (int)CampaignTime.Now.GetDayOfWeek) return;

            // Non deve avere già un capitolo o cantiere
            if (HasChapter(settlement) || KnighthoodBuildingManager.Instance.HasChapterBuilding(settlement)) return;

            // Requisiti di grado clan e sicurezza
            if (settlement.OwnerClan.Tier < 3) return;
            if (settlement.Town.Security < 45f) return;

            // Massimo 1 capitolo per clan IA in tutto il mondo
            foreach (var chapter in _chapters.Values)
            {
                if (chapter.PreceptorHero?.Clan == settlement.OwnerClan) return;
            }

            // Ordini idonei per la cultura dell'insediamento
            string cultureId = settlement.Culture?.StringId ?? settlement.OwnerClan.Culture?.StringId ?? "";
            var eligibleOrders = KnighthoodOrderManager.Instance.GetOrdersByCulture(cultureId)
                .Where(o => o.CanFoundChapter && !o.IsLandless && o.Requirements.IsSettlementTypeAllowed(settlement.IsTown ? "Town" : "Castle"))
                .ToList();

            if (eligibleOrders.Count == 0) return;

            // Tratti di personalità del leader: lord d'onore o valore
            int honor = leader.GetTraitLevel(DefaultTraits.Honor);
            int valor = leader.GetTraitLevel(DefaultTraits.Valor);
            if (honor < 0 && valor < 0) return;

            var selectedOrder = eligibleOrders[MBRandom.RandomInt(eligibleOrders.Count)];

            var settings = KnighthoodOrderSettings.Instance;
            float goldMult = settings?.FoundingGoldCostMultiplier ?? 1.0f;
            float infMult = settings?.FoundingInfluenceCostMultiplier ?? 1.0f;
            int reqGold = (int)(selectedOrder.Requirements.GoldCost * goldMult);
            int reqInf = (int)(selectedOrder.Requirements.InfluenceCost * infMult);

            if (leader.Gold < reqGold + 60000 || settlement.OwnerClan.Influence < reqInf + 50) return;

            // Probabilità casuale del 15% per distribuire le fondazioni nel tempo
            if (MBRandom.RandomFloat > 0.15f) return;

            leader.Gold -= reqGold;
            ChangeClanInfluenceAction.Apply(settlement.OwnerClan, -reqInf);

            GrantCharter(settlement, selectedOrder);

            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] News: {leader.Name} of {settlement.OwnerClan.Name} has granted a formal charter to the {selectedOrder.Name} in {settlement.Name}!",
                Color.FromUint(0xFFE0C060)));
        }

        private void LocationCharactersAreReadyToSpawn(Dictionary<string, int> unusedUsablePointCount)
        {
            var settlement = Settlement.CurrentSettlement;
            if (settlement == null || !HasChapter(settlement)) return;

            var order = GetChapterOrder(settlement);
            var data = GetChapterData(settlement);
            if (order == null || data == null) return;

            Location? lordshall = LocationComplex.Current?.GetLocationWithId("lordshall");
            if (lordshall == null || CampaignMission.Current?.Location != lordshall) return;

            // 1. Spawna il Precettore nella scena 3D se non è già presente
            var preceptor = GetOrCreatePreceptor(settlement, order);
            if (preceptor != null && !lordshall.ContainsCharacter(preceptor))
            {
                Monster monster = FaceGen.GetMonsterWithSuffix(preceptor.CharacterObject.Race, "_settlement");
                AgentData agentData = new AgentData(new SimpleAgentOrigin(preceptor.CharacterObject))
                    .Monster(monster)
                    .NoHorses(true);

                string actionSet = ActionSetCode.GenerateActionSetNameWithSuffix(agentData.AgentMonster, preceptor.IsFemale, "_lord");
                LocationCharacter preceptorLocChar = new LocationCharacter(
                    agentData,
                    SandBoxManager.Instance.AgentBehaviorManager.AddWandererBehaviors,
                    "sp_notable",
                    fixedLocation: true,
                    LocationCharacter.CharacterRelations.Neutral,
                    actionSet,
                    useCivilianEquipment: false
                );
                lordshall.AddCharacter(preceptorLocChar);
            }

            // 2. Spawna 2 Cavalieri dell'Ordine come guardie cerimoniali
            CharacterObject? knightObj = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");
            if (knightObj != null)
            {
                int existingKnights = lordshall.GetCharacterList().Count(c => c.Character?.StringId == "steel_lily_knight");
                int toSpawn = Math.Max(0, 2 - existingKnights);
                for (int i = 0; i < toSpawn; i++)
                {
                    Monster guardMonster = FaceGen.GetMonsterWithSuffix(knightObj.Race, "_settlement");
                    AgentData guardData = new AgentData(new SimpleAgentOrigin(knightObj))
                        .Monster(guardMonster)
                        .NoHorses(true);

                    string guardActionSet = ActionSetCode.GenerateActionSetNameWithSuffix(guardData.AgentMonster, knightObj.IsFemale, "_guard");
                    LocationCharacter guardLocChar = new LocationCharacter(
                        guardData,
                        SandBoxManager.Instance.AgentBehaviorManager.AddFixedGuardBehaviors,
                        "spawnpoint_guard",
                        fixedLocation: true,
                        LocationCharacter.CharacterRelations.Neutral,
                        guardActionSet,
                        useCivilianEquipment: false
                    );
                    lordshall.AddCharacter(guardLocChar);
                }
            }
        }

        private void OnTournamentFinished(CharacterObject winner, MBReadOnlyList<CharacterObject> participants, Town town, ItemObject prize)
        {
            if (winner != CharacterObject.PlayerCharacter || town?.Settlement == null) return;

            if (HasChapter(town.Settlement))
            {
                var order = GetChapterOrder(town.Settlement);
                if (order != null)
                {
                    AddOrderFavor(order.Id, 20);
                    InformationManager.DisplayMessage(new InformationMessage(
                        $"[Knighthood Orders] The Chapter of {order.Name} celebrates your tournament victory in {town.Settlement.Name}! Gained 20 Order Favor.",
                        Color.FromUint(0xFF33CC33)));
                }
            }

            if (_activeOrderQuests != null && _activeOrderQuests.Count > 0)
            {
                foreach (var kvp in _activeOrderQuests)
                {
                    var quest = kvp.Value;
                    if (quest.QuestType == OrderQuestType.TournamentChampion && quest.State == OrderQuestState.InProgress)
                    {
                        quest.State = OrderQuestState.ReadyToComplete;
                        var order = KnighthoodOrderManager.Instance.GetOrderById(quest.OrderId);
                        var settlement = Settlement.Find(quest.SettlementId);
                        string orderName = order?.Name.ToString() ?? "the Order";
                        string settlementName = settlement?.Name.ToString() ?? "the Chapterhouse";
                        InformationManager.DisplayMessage(new InformationMessage(
                            $"[Knighthood Orders] Tournament Victory! You triumphed in the lists at {town.Settlement.Name}. Return to the Preceptor of {orderName} in {settlementName} to report your victory.",
                            Color.FromUint(0xFF33CC33)));
                    }
                }
            }
        }

        private void OnHideoutDeactivated(Settlement hideout)
        {
            if (hideout == null) return;
            foreach (var settlement in Settlement.All)
            {
                if (settlement.OwnerClan == Clan.PlayerClan && HasChapter(settlement))
                {
                    float dist = settlement.GetPosition2D.Distance(hideout.GetPosition2D);
                    if (dist < 150f)
                    {
                        var order = GetChapterOrder(settlement);
                        if (order != null)
                        {
                            AddOrderFavor(order.Id, 25);
                            InformationManager.DisplayMessage(new InformationMessage(
                                $"[Knighthood Orders] By clearing the hideout near {settlement.Name}, you brought peace to the lands of {order.Name}! Gained 25 Favor.",
                                Color.FromUint(0xFF33CC33)));
                            break;
                        }
                    }
                }
            }
        }

        private void ProcessPassiveGarrisonReplenishment(Settlement settlement, SettlementChapterData data, KnighthoodOrder? order)
        {
            if (order == null || settlement.Town == null) return;

            if (settlement.Town.GarrisonParty == null)
            {
                settlement.AddGarrisonParty();
            }

            if (settlement.Town.GarrisonParty == null) return;

            int maxKnights = GetMaxKnightsForTier(data.ChapterTier);
            int maxBulwarks = GetMaxBulwarksForTier(data.ChapterTier);

            int currentKnights = GetOrderTroopCountInGarrison(settlement, "steel_lily_knight");
            int currentBulwarks = GetOrderTroopCountInGarrison(settlement, "steel_lily_bulwark");

            bool addedAny = false;

            // I Baluardi sono prodotti fin dal Tier 1 (+2 a settimana fino al cap)
            if (currentBulwarks < maxBulwarks)
            {
                CharacterObject? bulwarkObj = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_bulwark");
                if (bulwarkObj != null)
                {
                    int toAdd = Math.Min(2, maxBulwarks - currentBulwarks);
                    settlement.Town.GarrisonParty.MemberRoster.AddToCounts(bulwarkObj, toAdd);
                    addedAny = true;
                }
            }

            // I Cavalieri nobili sono sbloccati al Tier 2 (+1 a settimana fino al cap)
            if (data.ChapterTier >= 2 && currentKnights < maxKnights)
            {
                CharacterObject? knightObj = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");
                if (knightObj != null)
                {
                    settlement.Town.GarrisonParty.MemberRoster.AddToCounts(knightObj, 1);
                    addedAny = true;
                }
            }

            if (addedAny && settlement.OwnerClan == Clan.PlayerClan)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    $"[Knighthood Orders] The Chapter of {order.Name} in {settlement.Name} has completed recruitment of new garrison defenders.",
                    Color.FromUint(0xFF33CC33)));
            }
        }

        #endregion

        #region Game Menus & Chapterhouse Ingestion

        private void OnSessionLaunched(CampaignGameStarter starter)
        {
            KnighthoodBuildingManager.Instance.SyncExistingChapters(_chapters);

            AddSettlementMenuOptions(starter, "town");
            AddSettlementMenuOptions(starter, "castle");

            AddEstablishChapterSubmenu(starter);
            AddChapterhouseSubmenu(starter);
            AddManageChapterSubmenu(starter);

            AddDialogs(starter);
        }

        private void AddSettlementMenuOptions(CampaignGameStarter starter, string menuId)
        {
            // Opzione 1: Concedere la Carta dell'Ordine (se il feudo appartiene al giocatore e non ha capitolo o cantiere)
            starter.AddGameMenuOption(
                menuId,
                $"{menuId}_bko_establish_chapter",
                "{=bko_establish_chapter}Knighthood Order: Grant Order Charter",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null || settlement.Town == null) return false;

                    // Se ha già un capitolo attivo o cantiere registrato, non mostrare la concessione iniziale della carta
                    if (HasChapter(settlement))
                    {
                        return false;
                    }

                    // Se il feudo non appartiene al clan del giocatore, mostra disabilitato con spiegazione
                    if (settlement.OwnerClan != Clan.PlayerClan)
                    {
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject("{=bko_not_owner_charter}Only the ruling clan owning this settlement may grant a Knighthood Order charter.");
                        return true;
                    }

                    args.IsEnabled = true;
                    args.Tooltip = new TextObject("{=bko_grant_charter_tip}Grant an imperial charter to establish an Order Chapterhouse in this settlement.");
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("bko_establish_chapter_menu");
                },
                false,
                4
            );

            // Opzione 1b: Cantiere della Sala Capitolare in corso (Livello 0)
            starter.AddGameMenuOption(
                menuId,
                $"{menuId}_bko_chapter_building_progress",
                "{=bko_chapter_building_progress}Knighthood Order: Chapterhouse under construction",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null || settlement.Town == null)
                    {
                        return false;
                    }
                    var data = GetChapterData(settlement);
                    if (data != null && data.ChapterTier == 0)
                    {
                        args.IsEnabled = false;
                        var bld = KnighthoodBuildingManager.Instance.GetChapterBuilding(settlement);
                        int progress = bld != null ? (int)BuildingHelper.GetProgressOfBuilding(bld, settlement.Town) : 0;
                        if (settlement.OwnerClan == Clan.PlayerClan)
                        {
                            args.Tooltip = new TextObject($"The Chapterhouse is under construction ({progress}%). Manage masons in Settlement Management.");
                        }
                        else
                        {
                            string ownerName = settlement.OwnerClan?.Name?.ToString() ?? "the ruling clan";
                            args.Tooltip = new TextObject($"The Chapterhouse is under construction ({progress}%) by order of {ownerName}.");
                        }
                        return true;
                    }
                    return false;
                },
                args => { },
                false,
                4
            );

            // Opzione 2: Entrare nella Sala Capitolare dell'Ordine (Chapterhouse)
            // Visibile se il Capitolo è attivo (Tier >= 1), sia in feudi del giocatore che feudi IA (se non in guerra)
            starter.AddGameMenuOption(
                menuId,
                $"{menuId}_bko_chapterhouse",
                "{=bko_chapterhouse_entry}{BKO_ORDER_MENU_TEXT}",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null || settlement.Town == null || !HasChapter(settlement))
                    {
                        return false;
                    }

                    var data = GetChapterData(settlement);
                    if (data == null || data.ChapterTier < 1)
                    {
                        return false;
                    }

                    bool isPlayerOwned = settlement.OwnerClan == Clan.PlayerClan;
                    bool isAtWar = FactionManager.IsAtWarAgainstFaction(Clan.PlayerClan.MapFaction, settlement.MapFaction);
                    if (!isPlayerOwned && isAtWar)
                    {
                        return false;
                    }

                    var order = GetChapterOrder(settlement);
                    string orderName = order?.Name.ToString() ?? "Order";
                    int tier = data.ChapterTier;

                    if (isPlayerOwned)
                    {
                        MBTextManager.SetTextVariable("BKO_ORDER_MENU_TEXT", $"Knighthood Order: Chapterhouse of {orderName} (Tier {tier})");
                    }
                    else
                    {
                        MBTextManager.SetTextVariable("BKO_ORDER_MENU_TEXT", $"Knighthood Order: Visit Chapterhouse of {orderName} (Tier {tier})");
                    }
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("bko_chapterhouse_menu");
                },
                false,
                4
            );
        }

        private void AddEstablishChapterSubmenu(CampaignGameStarter starter)
        {
            starter.AddGameMenu(
                "bko_establish_chapter_menu",
                "{=bko_found_menu_desc}Your stronghold stands ready. You may grant land and an official charter to establish a Chapter of a prestigious Knighthood Order here.",
                args =>
                {
                    args.MenuTitle = new TextObject("{=bko_found_title}Grant Knighthood Order Charter");
                }
            );

            foreach (var order in KnighthoodOrderManager.Instance.Orders)
            {
                if (!order.CanFoundChapter || order.IsLandless) continue;

                string optionId = $"bko_found_order_{order.Id}";
                var capturedOrder = order;

                starter.AddGameMenuOption(
                    "bko_establish_chapter_menu",
                    optionId,
                    "{=bko_found_option}Grant Charter to {ORDER_NAME} ({COST_GOLD} Gold, {COST_INF} Influence)",
                    args =>
                    {
                        args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                        var settlement = Settlement.CurrentSettlement;
                        if (settlement == null) return false;

                        string settlementType = settlement.IsTown ? "Town" : "Castle";
                        if (!capturedOrder.Requirements.IsSettlementTypeAllowed(settlementType))
                        {
                            return false;
                        }

                        var settings = KnighthoodOrderSettings.Instance;
                        float goldMult = settings?.FoundingGoldCostMultiplier ?? 1.0f;
                        float infMult = settings?.FoundingInfluenceCostMultiplier ?? 1.0f;

                        int reqGold = (int)(capturedOrder.Requirements.GoldCost * goldMult);
                        int reqInf = (int)(capturedOrder.Requirements.InfluenceCost * infMult);

                        MBTextManager.SetTextVariable("ORDER_NAME", capturedOrder.Name);
                        MBTextManager.SetTextVariable("COST_GOLD", reqGold);
                        MBTextManager.SetTextVariable("COST_INF", reqInf);

                        bool clanTierOk = Clan.PlayerClan.Tier >= capturedOrder.Requirements.MinClanTier;
                        bool securityOk = settlement.IsTown ? settlement.Town.Security >= capturedOrder.Requirements.MinSettlementSecurity : true;
                        bool goldOk = Hero.MainHero.Gold >= reqGold;
                        bool infOk = Clan.PlayerClan.Influence >= reqInf;

                        if (!clanTierOk || !securityOk || !goldOk || !infOk)
                        {
                            args.IsEnabled = false;
                            var missing = new List<string>();
                            if (!clanTierOk) missing.Add($"Clan Tier {capturedOrder.Requirements.MinClanTier}+");
                            if (!securityOk) missing.Add($"Security {capturedOrder.Requirements.MinSettlementSecurity:0}+");
                            if (!goldOk) missing.Add($"{reqGold} Gold");
                            if (!infOk) missing.Add($"{reqInf} Influence");

                            args.Tooltip = new TextObject($"Missing: {string.Join(", ", missing)}");
                        }
                        else
                        {
                            args.IsEnabled = true;
                            args.Tooltip = capturedOrder.Description;
                        }

                        return true;
                    },
                    args =>
                    {
                        var settlement = Settlement.CurrentSettlement;
                        if (settlement == null) return;

                        var settings = KnighthoodOrderSettings.Instance;
                        float goldMult = settings?.FoundingGoldCostMultiplier ?? 1.0f;
                        float infMult = settings?.FoundingInfluenceCostMultiplier ?? 1.0f;

                        int reqGold = (int)(capturedOrder.Requirements.GoldCost * goldMult);
                        int reqInf = (int)(capturedOrder.Requirements.InfluenceCost * infMult);

                        if (reqGold > 0) GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, reqGold, true);
                        if (reqInf > 0) ChangeClanInfluenceAction.Apply(Clan.PlayerClan, -reqInf);

                        GrantCharter(settlement, capturedOrder);

                        InformationManager.DisplayMessage(new InformationMessage(
                            $"[Knighthood Orders] A royal charter for {capturedOrder.Name} has been granted in {settlement.Name}! The foundation project is now underway in Settlement Management.",
                            Color.FromUint(0xFF33CC33)));

                        ReturnToSettlementMenu();
                    }
                );
            }

            starter.AddGameMenuOption(
                "bko_establish_chapter_menu",
                "bko_found_leave",
                "{=bko_leave_button}Return to settlement",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Leave;
                    return true;
                },
                args =>
                {
                    ReturnToSettlementMenu();
                },
                true
            );
        }

        private void AddChapterhouseSubmenu(CampaignGameStarter starter)
        {
            starter.AddGameMenu(
                "bko_chapterhouse_menu",
                "{=bko_chapterhouse_desc}{BKO_CHAPTERHOUSE_INFO}",
                args =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    var data = GetChapterData(settlement);

                    if (order != null && settlement != null && data != null)
                    {
                        var preceptor = GetOrCreatePreceptor(settlement, order);
                        string preceptorName = preceptor?.Name?.ToString() ?? "Sir Geoffroi";
                        int favor = GetOrderFavor(order.Id);
                        int tier = data.ChapterTier;

                        args.MenuTitle = new TextObject($"Chapterhouse: {order.Name}");

                        int knightsInGarrison = GetOrderTroopCountInGarrison(settlement, "steel_lily_knight");
                        int bulwarksInGarrison = GetOrderTroopCountInGarrison(settlement, "steel_lily_bulwark");
                        int maxKnights = GetMaxKnightsForTier(tier);
                        int maxBulwarks = GetMaxBulwarksForTier(tier);

                        var sb = new StringBuilder();
                        sb.AppendLine($"You stand within the grand Chapterhouse of {order.Name}.");
                        sb.AppendLine($"Honored tapestries and battle banners line the hall, while knights in full plate stand guard.");
                        sb.AppendLine();
                        sb.AppendLine($"Chapter Master: {preceptorName}");
                        sb.AppendLine($"Chapter Rank: Tier {tier}");
                        sb.AppendLine($"Order Standing: {favor} Favor");
                        sb.AppendLine($"Order Garrison Presence: {knightsInGarrison}/{maxKnights} Knights, {bulwarksInGarrison}/{maxBulwarks} Bulwarks");

                        MBTextManager.SetTextVariable("BKO_CHAPTERHOUSE_INFO", sb.ToString());
                    }
                },
                GameMenu.MenuOverlayType.SettlementWithCharacters
            );

            // Opzione 1: Chiedi udienza al Precettore (Dialogo 3D Diretto)
            starter.AddGameMenuOption(
                "bko_chapterhouse_menu",
                "bko_chapterhouse_speak_preceptor",
                "{=bko_speak_preceptor}Request an audience with the Preceptor",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Conversation;
                    return true;
                },
                args =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (settlement != null && order != null)
                    {
                        var preceptor = GetOrCreatePreceptor(settlement, order);
                        if (preceptor != null)
                        {
                            var playerData = new ConversationCharacterData(CharacterObject.PlayerCharacter, PartyBase.MainParty);
                            var preceptorData = new ConversationCharacterData(preceptor.CharacterObject, null, noHorse: true, noWeapon: false, spawnAfterFight: false, isCivilianEquipmentRequiredForLeader: false);
                            CampaignMapConversation.OpenConversation(playerData, preceptorData);
                        }
                    }
                }
            );

            // Opzione 2: Registri del Capitolo & Logistica di Addestramento
            starter.AddGameMenuOption(
                "bko_chapterhouse_menu",
                "bko_chapterhouse_manage",
                "{=bko_manage_hq}Chapter Headquarters & Logistics",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("bko_manage_chapter_menu");
                }
            );

            // Opzione 3: Ritorno al feudo
            starter.AddGameMenuOption(
                "bko_chapterhouse_menu",
                "bko_chapterhouse_leave",
                "{=bko_leave_button}Return to settlement",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Leave;
                    return true;
                },
                args =>
                {
                    ReturnToSettlementMenu();
                },
                true
            );
        }

        private void AddManageChapterSubmenu(CampaignGameStarter starter)
        {
            starter.AddGameMenu(
                "bko_manage_chapter_menu",
                "{=bko_manage_menu_desc}{BKO_CHAPTER_INFO_TEXT}",
                args =>
                {
                    args.MenuTitle = new TextObject("{=bko_manage_title}Chapter Headquarters & Logistics");
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    var data = GetChapterData(settlement);

                    string orderName = order?.Name.ToString() ?? "Order";
                    int tier = data?.ChapterTier ?? 1;

                    var sb = new StringBuilder();
                    sb.AppendLine($"{orderName} Chapter (Tier {tier})");
                    sb.AppendLine();
                    sb.AppendLine($"Founded: {data?.FoundingDate.ToString()}");
                    sb.AppendLine($"Security Bonus: +{order?.Effects.SecurityBonus:0.0}/day (applied via Settlement Building)");
                    sb.AppendLine($"Loyalty Bonus: +{order?.Effects.LoyaltyBonus:0.0}/day (applied via Settlement Building)");
                    sb.AppendLine($"Prosperity Bonus: +{order?.Effects.ProsperityBonus:0.0}/day (applied via Settlement Building)");
                    sb.AppendLine($"Garrison Training: +{order?.Effects.GarrisonXpBonus} XP/day (applied via Settlement Building)");
                    sb.AppendLine($"Food Drain: -{order?.Effects.FoodDrain:0.0}/day (applied via Settlement Building)");
                    sb.AppendLine($"Tax Privilege Malus: {order?.Effects.TaxPenaltyPercentage * 100:0}% (applied via Settlement Building)");
                    sb.AppendLine();
                    sb.AppendLine($"Defensive Commenda (Garrison Caps): Up to {GetMaxKnightsForTier(tier)} Knights, {GetMaxBulwarksForTier(tier)} Bulwarks");

                    MBTextManager.SetTextVariable("BKO_CHAPTER_INFO_TEXT", sb.ToString());
                }
            );

            // Opzione: Indicazioni Upgrade del Capitolo (ora gestito tramite Gestione Insediamento)
            starter.AddGameMenuOption(
                "bko_manage_chapter_menu",
                "bko_upgrade_chapter",
                "{=bko_upgrade_option}{BKO_UPGRADE_TEXT}",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    var settlement = Settlement.CurrentSettlement;
                    var data = GetChapterData(settlement);
                    var order = GetChapterOrder(settlement);

                    if (data == null || order == null) return false;

                    if (data.ChapterTier >= 3)
                    {
                        MBTextManager.SetTextVariable("BKO_UPGRADE_TEXT", "{=bko_max_tier}Chapter is at Maximum Level (Tier 3 - Grand Chapter)");
                    }
                    else
                    {
                        int nextTier = data.ChapterTier + 1;
                        MBTextManager.SetTextVariable("BKO_UPGRADE_TEXT", $"Commission Tier {nextTier} Expansion in Settlement Management");
                    }

                    args.IsEnabled = false;
                    args.Tooltip = new TextObject("Upgrades expand defensive garrison caps, unlock elite knights, and dispatch patrols. Add the project to the construction queue in Settlement Management.");
                    return true;
                },
                args => { }
            );

            // Opzione di ritorno alla Sala Capitolare
            starter.AddGameMenuOption(
                "bko_manage_chapter_menu",
                "bko_manage_leave",
                "{=bko_leave_button}Return to Chapterhouse",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Leave;
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("bko_chapterhouse_menu");
                },
                true
            );
        }

        private static void ReturnToSettlementMenu()
        {
            var settlement = Settlement.CurrentSettlement;
            if (settlement != null)
            {
                GameMenu.SwitchToMenu(settlement.IsTown ? "town" : "castle");
            }
        }

        #endregion

        #region Preceptor Dialogue System

        private void AddDialogs(CampaignGameStarter starter)
        {
            // Inizio conversazione con il Precettore
            starter.AddDialogLine(
                "bko_preceptor_start",
                "start",
                "bko_preceptor_options",
                "{=bko_preceptor_hello}Greetings, {PLAYER_TITLE}. The Order of the {ORDER_NAME} honors your presence in our Chapterhouse. (Standing: {BKO_FAVOR_TEXT} - Rank: {ORDER_RANK}). How may the Chapter serve you this day?",
                conversation_preceptor_start_on_condition,
                null,
                110
            );

            // Opzione 1: Dottrina & Storia
            starter.AddPlayerLine(
                "bko_preceptor_ask_doctrine",
                "bko_preceptor_options",
                "bko_preceptor_doctrine_resp",
                "{=bko_dialog_lore}Tell me of the sacred doctrine and duties of {ORDER_NAME}.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_doctrine_resp",
                "bko_preceptor_doctrine_resp",
                "bko_preceptor_options",
                "{=bko_dialog_lore_resp}We are Calradia's unbreakable anvil. Born from ancient chivalric oaths, our knights charge with couched lances to shatter tyrants, while our bulwarks stand firm as iron siegewalls. We answer only to honor, faith, and valorous lords who champion our cause.",
                null,
                null
            );

            // Opzione 2: Requisizione Truppe con Favore e Rango
            starter.AddPlayerLine(
                "bko_preceptor_ask_troops",
                "bko_preceptor_options",
                "bko_preceptor_troops_menu",
                "{=bko_dialog_troops}I require champions of the Order to ride with my army.",
                null,
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order != null) UpdatePreceptorDialogVariables(order);
                }
            );

            // Se il giocatore è un Outsider (< 50 Favore): Requisizioni bloccate
            starter.AddDialogLine(
                "bko_preceptor_troops_outsider",
                "bko_preceptor_troops_menu",
                "bko_preceptor_troops_outsider_resp",
                "{=bko_dialog_troops_outsider}You are not yet sworn to our brotherhood, {PLAYER_TITLE}. You hold the standing of an Outsider ({BKO_FAVOR_TEXT}). Prove your worth through chivalric deeds or quests to reach the rank of Lay Brother (50+ Favor) before demanding troops.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    return order != null && GetPlayerOrderRank(order.Id) == OrderRank.Outsider;
                },
                null,
                110
            );

            starter.AddPlayerLine(
                "bko_troops_outsider_back",
                "bko_preceptor_troops_outsider_resp",
                "bko_preceptor_options",
                "{=bko_troops_outsider_back}I understand, Preceptor. I shall prove my worth.",
                null,
                null
            );

            // Se il giocatore è almeno Lay Brother (>= 50 Favore): Menu quote stagionali
            starter.AddDialogLine(
                "bko_preceptor_troops_menu_allowed",
                "bko_preceptor_troops_menu",
                "bko_preceptor_troops_choices",
                "{=bko_dialog_troops_resp}The Chapter is sworn to defend your realm, {PLAYER_TITLE}. As a {ORDER_RANK}, our armories and rosters answer to your standing. (Season Quotas Remaining: {KNIGHTS_QUOTA_TEXT} Knights, {BULWARKS_QUOTA_TEXT} Bulwarks - Reset in {QUOTA_RESET_DAYS} days).",
                null,
                null,
                100
            );

            // Requisizione 1 Cavaliere (30 Favore, 1200 Oro, Rank Knight Brother+, Tier 2+)
            starter.AddPlayerLine(
                "bko_req_knights",
                "bko_preceptor_troops_choices",
                "bko_preceptor_troops_success_knights",
                "{=bko_req_knights_txt}Requisition 1x Order Knight (Costs 35 Favor, 1,500 Gold - Requires Knight Brother & Chapter Tier 2) [{KNIGHTS_QUOTA_TEXT} remaining this season]",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var data = GetChapterData(settlement);
                    if (data == null || data.ChapterTier < 2) return false;

                    var rank = GetPlayerOrderRank(order.Id);
                    if (rank < OrderRank.KnightBrother) return false;

                    if (GetRemainingKnightsQuota(order.Id) < 1) return false;

                    int favor = GetOrderFavor(order.Id);
                    return favor >= 35 && Hero.MainHero.Gold >= 1500;
                },
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return;

                    AddOrderFavor(order.Id, -35);
                    GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, 1500, true);
                    ConsumeRequisitionQuota(order.Id, true, 1);

                    CharacterObject? knight = null;
                    if (order.Troops.Count > 1) knight = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[1].Id);
                    if (knight == null) knight = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");

                    if (knight != null)
                    {
                        MobileParty.MainParty.MemberRoster.AddToCounts(knight, 1);
                    }
                    UpdatePreceptorDialogVariables(order);
                }
            );

            starter.AddDialogLine(
                "bko_preceptor_troops_success_knights",
                "bko_preceptor_troops_success_knights",
                "bko_preceptor_options",
                "{=bko_req_knights_done}A sworn knight of the Order has taken the oath to ride at your side! May their lance break every enemy in your path.",
                null,
                null
            );

            // Requisizione 2 Baluardi (25 Favore, 1000 Oro, Rank Lay Brother+)
            starter.AddPlayerLine(
                "bko_req_bulwarks",
                "bko_preceptor_troops_choices",
                "bko_preceptor_troops_success_bulwarks",
                "{=bko_req_bulwarks_txt}Requisition 2x Order Bulwarks (Costs 25 Favor, 1,000 Gold - Requires Lay Brother) [{BULWARKS_QUOTA_TEXT} remaining this season]",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;

                    var rank = GetPlayerOrderRank(order.Id);
                    if (rank < OrderRank.LayBrother) return false;

                    if (GetRemainingBulwarksQuota(order.Id) < 2) return false;

                    int favor = GetOrderFavor(order.Id);
                    return favor >= 25 && Hero.MainHero.Gold >= 1000;
                },
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return;

                    AddOrderFavor(order.Id, -25);
                    GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, 1000, true);
                    ConsumeRequisitionQuota(order.Id, false, 2);

                    CharacterObject? bulwark = null;
                    if (order.Troops.Count > 0) bulwark = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[0].Id);
                    if (bulwark == null) bulwark = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_bulwark");

                    if (bulwark != null)
                    {
                        MobileParty.MainParty.MemberRoster.AddToCounts(bulwark, 2);
                    }
                    UpdatePreceptorDialogVariables(order);
                }
            );

            starter.AddDialogLine(
                "bko_preceptor_troops_success_bulwarks",
                "bko_preceptor_troops_success_bulwarks",
                "bko_preceptor_options",
                "{=bko_req_bulwarks_done}Two stalwart Bulwarks have joined your company. Their paveses and pikes shall not waver!",
                null,
                null
            );

            // Ritorno indietro dalle scelte truppe
            starter.AddPlayerLine(
                "bko_req_back",
                "bko_preceptor_troops_choices",
                "bko_preceptor_options",
                "{=bko_dialog_back}Let us discuss other matters.",
                null,
                null
            );

            // Opzione 3: Quest Cavalleresche
            starter.AddPlayerLine(
                "bko_preceptor_ask_quest",
                "bko_preceptor_options",
                "bko_preceptor_quest_evaluate",
                "{=bko_dialog_quest}I seek a chivalric quest to serve {ORDER_NAME}.",
                null,
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order != null) UpdatePreceptorDialogVariables(order);
                }
            );

            // Ramo 3a: Quest pronta per essere completata
            starter.AddDialogLine(
                "bko_quest_ready_complete",
                "bko_preceptor_quest_evaluate",
                "bko_quest_ready_player_choice",
                "{=bko_quest_ready_greet}By the heavens, {PLAYER_TITLE}! Word of your triumph in '{BKO_QUEST_TITLE}' precedes you. Caledonian songs shall be sung of this feat! How went the trial?",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    if (_activeOrderQuests.TryGetValue(order.Id, out var quest) && quest.State == OrderQuestState.ReadyToComplete)
                    {
                        MBTextManager.SetTextVariable("BKO_QUEST_TITLE", quest.Title);
                        MBTextManager.SetTextVariable("BKO_QUEST_REWARD_FAVOR", quest.RewardFavor.ToString());
                        MBTextManager.SetTextVariable("BKO_QUEST_REWARD_GOLD", quest.RewardGold.ToString());
                        return true;
                    }
                    return false;
                },
                null,
                120
            );

            starter.AddPlayerLine(
                "bko_quest_claim_reward",
                "bko_quest_ready_player_choice",
                "bko_quest_reward_response",
                "{=bko_quest_claim_txt}I humbly report the trial accomplished in the name of {ORDER_NAME}!",
                null,
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order != null)
                    {
                        CompleteActiveQuest(order.Id);
                        UpdatePreceptorDialogVariables(order);
                    }
                }
            );

            starter.AddDialogLine(
                "bko_quest_reward_response",
                "bko_quest_reward_response",
                "bko_preceptor_options",
                "{=bko_quest_reward_resp}The Chapter honors your chivalry, {PLAYER_TITLE}! Take this purse of {BKO_QUEST_REWARD_GOLD} gold and {BKO_QUEST_REWARD_FAVOR} Favor with our Order. May your blade stay sharp!",
                null,
                null
            );

            // Ramo 3b: Quest attiva ancora in corso
            starter.AddDialogLine(
                "bko_quest_still_in_progress",
                "bko_preceptor_quest_evaluate",
                "bko_quest_progress_player_choice",
                "{=bko_quest_progress_txt}You are currently bound by oath to '{BKO_QUEST_TITLE}'. Objective: {BKO_QUEST_DESC} ({BKO_QUEST_DAYS_LEFT} days remaining). What is your report?",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    if (_activeOrderQuests.TryGetValue(order.Id, out var quest) && quest.State == OrderQuestState.InProgress)
                    {
                        MBTextManager.SetTextVariable("BKO_QUEST_TITLE", quest.Title);
                        MBTextManager.SetTextVariable("BKO_QUEST_DESC", quest.Description);
                        int days = Math.Max(1, (int)quest.ExpirationTime.RemainingDaysFromNow);
                        MBTextManager.SetTextVariable("BKO_QUEST_DAYS_LEFT", days.ToString());
                        return true;
                    }
                    return false;
                },
                null,
                110
            );

            starter.AddPlayerLine(
                "bko_quest_continue",
                "bko_quest_progress_player_choice",
                "bko_preceptor_options",
                "{=bko_quest_continue_txt}I remain committed to this holy duty, Preceptor. It shall be finished.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_quest_abandon",
                "bko_quest_progress_player_choice",
                "bko_quest_abandon_resp",
                "{=bko_quest_abandon_txt}I cannot fulfill this quest. I must ask to be released from my oath.",
                null,
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order != null)
                    {
                        AbandonActiveQuest(order.Id);
                        UpdatePreceptorDialogVariables(order);
                    }
                }
            );

            starter.AddDialogLine(
                "bko_quest_abandon_resp",
                "bko_quest_abandon_resp",
                "bko_preceptor_options",
                "{=bko_quest_abandoned_txt}It is regrettable that our cause went unheeded, {PLAYER_TITLE}. We shall seek other champions for this duty.",
                null,
                null
            );

            // Ramo 3c: Offerta nuova quest
            starter.AddDialogLine(
                "bko_quest_offer_line",
                "bko_preceptor_quest_evaluate",
                "bko_quest_offer_player_choice",
                "{=bko_quest_offer_txt}Indeed, {PLAYER_TITLE}. The Chapter requires a stalwart champion. {BKO_QUEST_OFFER_DESC} Will you swear to undertake this quest? (Reward: {BKO_QUEST_OFFER_FAVOR} Favor, {BKO_QUEST_OFFER_GOLD} Gold - 14 days limit)",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var pending = GetOrCreatePendingQuestOffer(order, settlement);
                    MBTextManager.SetTextVariable("BKO_QUEST_OFFER_DESC", pending.Description);
                    MBTextManager.SetTextVariable("BKO_QUEST_OFFER_FAVOR", pending.RewardFavor.ToString());
                    MBTextManager.SetTextVariable("BKO_QUEST_OFFER_GOLD", pending.RewardGold.ToString());
                    return true;
                },
                null,
                100
            );

            starter.AddPlayerLine(
                "bko_quest_accept",
                "bko_quest_offer_player_choice",
                "bko_quest_accepted_resp",
                "{=bko_quest_accept_txt}I swear on my honor to complete this quest in the name of {ORDER_NAME}!",
                null,
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order != null)
                    {
                        AcceptPendingQuest(order, settlement);
                        UpdatePreceptorDialogVariables(order);
                    }
                }
            );

            starter.AddDialogLine(
                "bko_quest_accepted_resp",
                "bko_quest_accepted_resp",
                "bko_preceptor_options",
                "{=bko_quest_accepted_txt}May victory walk in your stride, {PLAYER_TITLE}! Ride forth and return when the realm knows of your triumph.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_quest_decline",
                "bko_quest_offer_player_choice",
                "bko_quest_declined_resp",
                "{=bko_quest_decline_txt}I cannot undertake this burden at this time.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_quest_declined_resp",
                "bko_quest_declined_resp",
                "bko_preceptor_options",
                "{=bko_quest_declined_txt}As you wish, {PLAYER_TITLE}. The Chapter awaits when you are ready to serve.",
                null,
                null
            );

            // Opzione 4: Compiti Generali & Tithes (Cooldown 7 giorni)
            starter.AddPlayerLine(
                "bko_preceptor_ask_tasks",
                "bko_preceptor_options",
                "bko_preceptor_tasks_resp",
                "{=bko_dialog_tasks}What deeds grant standing and favor with {ORDER_NAME}?",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_tasks_resp",
                "bko_preceptor_tasks_resp",
                "bko_preceptor_options",
                "{=bko_dialog_tasks_resp}Our order honors deeds of chivalry and martial glory:\n- Undertake chivalric quests for the Chapter (+30 to +50 Favor, Gold rewards)\n- Clear bandit hideouts threatening our lands (+25 Favor)\n- Triumph in tournaments held in our city (+20 Favor)\n- Tithe warhorses to our stables (+6 Favor for 3 mounts, once weekly)\n- Turn over captive outlaws to our justice (+4 Favor for 5 captives, once weekly)\nAs your standing grows from Outsider to Knight Brother and Commander, you may requisition battle brothers to fight under your banner.",
                null,
                null
            );

            // Donazione Cavalli da Guerra (+6 Favore per 3 cavalli, Cooldown 7 giorni)
            starter.AddPlayerLine(
                "bko_tithe_horses",
                "bko_preceptor_options",
                "bko_tithe_horses_success",
                "{=bko_tithe_horses_txt}I wish to tithe 3 warhorses to the Order's stables. (Grants +6 Favor - 7-day cooldown)",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    if (!CanTitheHorses(order.Id, out _)) return false;

                    var roster = MobileParty.MainParty?.ItemRoster;
                    if (roster == null) return false;
                    int count = 0;
                    for (int i = 0; i < roster.Count; i++)
                    {
                        var el = roster.GetElementCopyAtIndex(i);
                        var item = el.EquipmentElement.Item;
                        if (item != null && (item.ItemCategory == DefaultItemCategories.WarHorse || item.ItemCategory == DefaultItemCategories.NobleHorse))
                        {
                            count += el.Amount;
                        }
                    }
                    return count >= 3;
                },
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return;

                    var roster = MobileParty.MainParty?.ItemRoster;
                    if (roster == null) return;

                    int remaining = 3;
                    for (int i = 0; i < roster.Count && remaining > 0; i++)
                    {
                        var el = roster.GetElementCopyAtIndex(i);
                        var item = el.EquipmentElement.Item;
                        if (item != null && (item.ItemCategory == DefaultItemCategories.WarHorse || item.ItemCategory == DefaultItemCategories.NobleHorse))
                        {
                            int toTake = Math.Min(remaining, el.Amount);
                            roster.AddToCounts(el.EquipmentElement, -toTake);
                            remaining -= toTake;
                        }
                    }

                    AddOrderFavor(order.Id, 6);
                    _nextHorseTitheTime[order.Id] = CampaignTime.DaysFromNow(7f);
                    UpdatePreceptorDialogVariables(order);
                }
            );

            starter.AddDialogLine(
                "bko_tithe_horses_success",
                "bko_tithe_horses_success",
                "bko_preceptor_options",
                "{=bko_tithe_horses_resp}The Chapter gratefully accepts these noble warhorses! Our knights shall ride them into glory. (+6 Favor)",
                null,
                null
            );

            // Feedback se stalle piene (Cooldown Cavalli attivo)
            starter.AddPlayerLine(
                "bko_tithe_horses_cd",
                "bko_preceptor_options",
                "bko_tithe_horses_cd_resp",
                "{=bko_tithe_horses_cd_txt}I brought warhorses, but the Chapter stables appear full. (Stables ready in {HORSE_COOLDOWN_DAYS} days)",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    if (CanTitheHorses(order.Id, out int daysLeft)) return false;

                    var roster = MobileParty.MainParty?.ItemRoster;
                    if (roster == null) return false;
                    int count = 0;
                    for (int i = 0; i < roster.Count; i++)
                    {
                        var el = roster.GetElementCopyAtIndex(i);
                        var item = el.EquipmentElement.Item;
                        if (item != null && (item.ItemCategory == DefaultItemCategories.WarHorse || item.ItemCategory == DefaultItemCategories.NobleHorse))
                        {
                            count += el.Amount;
                        }
                    }
                    if (count >= 3)
                    {
                        MBTextManager.SetTextVariable("HORSE_COOLDOWN_DAYS", daysLeft.ToString());
                        return true;
                    }
                    return false;
                },
                null
            );

            starter.AddDialogLine(
                "bko_tithe_horses_cd_resp",
                "bko_tithe_horses_cd_resp",
                "bko_preceptor_options",
                "{=bko_tithe_horses_cd_ans}Our grooms are currently training the newly tithed mounts, {PLAYER_TITLE}. Return in a few days when more stalls have been prepared.",
                null,
                null
            );

            // Consegna Prigionieri Fuorilegge (+4 Favore per 5 prigionieri, Cooldown 7 giorni)
            starter.AddPlayerLine(
                "bko_redeem_prisoners",
                "bko_preceptor_options",
                "bko_redeem_prisoners_success",
                "{=bko_redeem_prisoners_txt}I turn over 5 captive outlaws to the Order's justice. (Grants +4 Favor - 7-day cooldown)",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    if (!CanTithePrisoners(order.Id, out _)) return false;

                    var roster = MobileParty.MainParty?.PrisonRoster;
                    if (roster == null) return false;
                    int count = 0;
                    for (int i = 0; i < roster.Count; i++)
                    {
                        var el = roster.GetElementCopyAtIndex(i);
                        if (!el.Character.IsHero)
                        {
                            count += el.Number;
                        }
                    }
                    return count >= 5;
                },
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return;

                    var roster = MobileParty.MainParty?.PrisonRoster;
                    if (roster == null) return;

                    int remaining = 5;
                    for (int i = 0; i < roster.Count && remaining > 0; i++)
                    {
                        var el = roster.GetElementCopyAtIndex(i);
                        if (!el.Character.IsHero)
                        {
                            int toTake = Math.Min(remaining, el.Number);
                            roster.AddToCounts(el.Character, -toTake);
                            remaining -= toTake;
                        }
                    }

                    AddOrderFavor(order.Id, 4);
                    _nextPrisonerTitheTime[order.Id] = CampaignTime.DaysFromNow(7f);
                    UpdatePreceptorDialogVariables(order);
                }
            );

            starter.AddDialogLine(
                "bko_redeem_prisoners_success",
                "bko_redeem_prisoners_success",
                "bko_preceptor_options",
                "{=bko_redeem_prisoners_resp}The Chapter shall see justice served to these malefactors. You have done the realm a noble service, {PLAYER_TITLE}. (+4 Favor)",
                null,
                null
            );

            // Feedback se prigioni piene (Cooldown Prigionieri attivo)
            starter.AddPlayerLine(
                "bko_redeem_prisoners_cd",
                "bko_preceptor_options",
                "bko_redeem_prisoners_cd_resp",
                "{=bko_redeem_prisoners_cd_txt}I have captives to deliver, but the chapterhouse dungeons are full. (Dungeons ready in {PRISONER_COOLDOWN_DAYS} days)",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    if (CanTithePrisoners(order.Id, out int daysLeft)) return false;

                    var roster = MobileParty.MainParty?.PrisonRoster;
                    if (roster == null) return false;
                    int count = 0;
                    for (int i = 0; i < roster.Count; i++)
                    {
                        var el = roster.GetElementCopyAtIndex(i);
                        if (!el.Character.IsHero)
                        {
                            count += el.Number;
                        }
                    }
                    if (count >= 5)
                    {
                        MBTextManager.SetTextVariable("PRISONER_COOLDOWN_DAYS", daysLeft.ToString());
                        return true;
                    }
                    return false;
                },
                null
            );

            starter.AddDialogLine(
                "bko_redeem_prisoners_cd_resp",
                "bko_redeem_prisoners_cd_resp",
                "bko_preceptor_options",
                "{=bko_redeem_prisoners_cd_ans}Our holding cells and quarries are currently occupied, {PLAYER_TITLE}. Return in a few days once the inquisitors and magistrates have dispensed justice.",
                null,
                null
            );

            // Opzione 5: Congedo
            starter.AddPlayerLine(
                "bko_preceptor_leave",
                "bko_preceptor_options",
                "close_window",
                "{=bko_dialog_leave}May honor guide your blade. Farewell, Preceptor.",
                null,
                null
            );

            // Saluto cerimoniale delle Guardie dell'Ordine nella Sala Capitolare 3D
            starter.AddDialogLine(
                "bko_knight_guard_start",
                "start",
                "close_window",
                "{=bko_knight_guard_speech}Honor to you, {PLAYER_TITLE}. The Order of the Steel Lily stands ever vigilant over this hall.",
                () =>
                {
                    if (CampaignMission.Current?.Location == null) return false;
                    var character = CharacterObject.OneToOneConversationCharacter;
                    if (character != null && character.StringId == "steel_lily_knight")
                    {
                        MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? "my Lady" : "my Lord");
                        return true;
                    }
                    return false;
                },
                null,
                105
            );

            // ==========================================
            // Dialogo Pattuglia del Capitolo su Mappa
            // ==========================================
            starter.AddDialogLine(
                "bko_patrol_start",
                "start",
                "bko_patrol_options",
                "{=bko_patrol_greet}Halt! Who goes... Ah, Hail, {PLAYER_TITLE}! We ride under the proud banners of {ORDER_NAME}, patrolling the territory of {SETTLEMENT_NAME}. (Standing: {BKO_FAVOR_TEXT}). What are your orders?",
                conversation_order_patrol_start_on_condition,
                null,
                120
            );

            // Opzione 1: Rapporto Minacce & Covi
            starter.AddPlayerLine(
                "bko_patrol_threats",
                "bko_patrol_options",
                "bko_patrol_threats_response",
                "{=bko_patrol_threats_q}Report on our borders. Have you spotted enemy forces or outlaw hideouts?",
                null,
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (IsChapterPatrol(party, out var settlement, out _, out var order) && settlement != null)
                    {
                        bool hideoutNear = IsThereHideoutNearSettlement(settlement);
                        if (hideoutNear)
                        {
                            MBTextManager.SetTextVariable("BKO_PATROL_REPORT_TEXT", "Bandit hideouts threaten the vicinity! Brigands ambush travelers along our trade routes. We strive to drive them back, but raiding their hideout would root them out for good.");
                        }
                        else
                        {
                            string title = Hero.MainHero.IsFemale ? "my Lady" : "my Lord";
                            MBTextManager.SetTextVariable("BKO_PATROL_REPORT_TEXT", $"The frontiers of {settlement.Name} and its villages remain secure. No bandits or enemy hosts dare challenge our lances, {title}!");
                        }
                    }
                }
            );

            starter.AddDialogLine(
                "bko_patrol_threats_response",
                "bko_patrol_threats_response",
                "bko_patrol_options",
                "{=bko_patrol_threats_ans}{BKO_PATROL_REPORT_TEXT}",
                null,
                null
            );

            // Opzione 2: Requisizione Truppe sul Campo
            starter.AddPlayerLine(
                "bko_patrol_requisition",
                "bko_patrol_options",
                "bko_patrol_req_menu",
                "{=bko_patrol_req_q}I require reinforcements in my vanguard. Detach soldiers to ride with my army.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_patrol_req_menu",
                "bko_patrol_req_menu",
                "bko_patrol_req_choices",
                "{=bko_patrol_req_ans}We are sworn to your banner, {PLAYER_TITLE}. If you have earned sufficient favor with the Order, we can detach battle brothers to join your ranks.",
                null,
                null
            );

            // 2A: Requisizione 2 Baluardi (15 Favore)
            starter.AddPlayerLine(
                "bko_patrol_req_bulwarks",
                "bko_patrol_req_choices",
                "bko_patrol_req_bulwarks_done",
                "{=bko_patrol_req_bulwarks_txt}Detach 2x Steel Lily Bulwarks (Costs 15 Favor)",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (!IsChapterPatrol(party, out var settlement, out _, out var order) || order == null || party == null) return false;
                    int favor = GetOrderFavor(order.Id);
                    if (favor < 15) return false;
                    if (MobileParty.MainParty.MemberRoster.TotalManCount + 2 > MobileParty.MainParty.Party.PartySizeLimit) return false;

                    CharacterObject? bulwark = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_bulwark");
                    return bulwark != null && party.MemberRoster.GetTroopCount(bulwark) >= 2;
                },
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (IsChapterPatrol(party, out _, out _, out var order) && order != null && party != null)
                    {
                        AddOrderFavor(order.Id, -15);
                        CharacterObject? bulwark = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_bulwark");
                        if (bulwark != null)
                        {
                            party.MemberRoster.AddToCounts(bulwark, -2);
                            MobileParty.MainParty.MemberRoster.AddToCounts(bulwark, 2);
                        }
                    }
                }
            );

            starter.AddDialogLine(
                "bko_patrol_req_bulwarks_done",
                "bko_patrol_req_bulwarks_done",
                "bko_patrol_options",
                "{=bko_patrol_req_bulwarks_resp}Two stalwart Bulwarks have joined your company. They shall hold the line!",
                null,
                null
            );

            // 2B: Requisizione 1 Cavaliere (25 Favore)
            starter.AddPlayerLine(
                "bko_patrol_req_knights",
                "bko_patrol_req_choices",
                "bko_patrol_req_knights_done",
                "{=bko_patrol_req_knights_txt}Detach 1x Steel Lily Knight (Costs 25 Favor)",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (!IsChapterPatrol(party, out var settlement, out _, out var order) || order == null || party == null) return false;
                    int favor = GetOrderFavor(order.Id);
                    if (favor < 25) return false;
                    if (MobileParty.MainParty.MemberRoster.TotalManCount + 1 > MobileParty.MainParty.Party.PartySizeLimit) return false;

                    CharacterObject? knight = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");
                    return knight != null && party.MemberRoster.GetTroopCount(knight) >= 1;
                },
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (IsChapterPatrol(party, out _, out _, out var order) && order != null && party != null)
                    {
                        AddOrderFavor(order.Id, -25);
                        CharacterObject? knight = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");
                        if (knight != null)
                        {
                            party.MemberRoster.AddToCounts(knight, -1);
                            MobileParty.MainParty.MemberRoster.AddToCounts(knight, 1);
                        }
                    }
                }
            );

            starter.AddDialogLine(
                "bko_patrol_req_knights_done",
                "bko_patrol_req_knights_done",
                "bko_patrol_options",
                "{=bko_patrol_req_knights_resp}A noble Knight rides now under your command. May his lance pierce all enemies of the realm!",
                null,
                null
            );

            // 2C: Annulla
            starter.AddPlayerLine(
                "bko_patrol_req_back",
                "bko_patrol_req_choices",
                "bko_patrol_options",
                "{=bko_patrol_req_back_txt}Hold your formation as you are.",
                null,
                null
            );

            // Opzione 3: Congedo
            starter.AddPlayerLine(
                "bko_patrol_leave",
                "bko_patrol_options",
                "close_window",
                "{=bko_patrol_leave_q}Ride forth and keep our roads secure. Honor to the Order.",
                null,
                null
            );

            // ==========================================
            // Dialogo Ordini Erranti (Roaming / Landless)
            // ==========================================
            starter.AddDialogLine(
                "bko_roaming_start",
                "start",
                "bko_roaming_options",
                "{=bko_roaming_greet}Halt, traveler! We ride as errant brothers of the {ORDER_NAME}, scouring Calradia in search of martial glory and righteous trials. (Standing: {BKO_FAVOR_TEXT}). What brings you across our path?",
                conversation_roaming_order_start_on_condition,
                null,
                115
            );

            starter.AddPlayerLine(
                "bko_roaming_ask_quest",
                "bko_roaming_options",
                "bko_roaming_quest_resp",
                "{=bko_roaming_quest_q}Tell me of your wandering brotherhood.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_roaming_quest_resp",
                "bko_roaming_quest_resp",
                "bko_roaming_options",
                "{=bko_roaming_quest_ans}We hold allegiance to no worldly kings. We roam the wilderness to crush lawless villains, vanquish dishonorable rivals, and uphold ancient martial vows.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_roaming_donate",
                "bko_roaming_options",
                "bko_roaming_donate_resp",
                "{=bko_roaming_donate_q}I wish to support your chivalric crusade with gold. (Donate 1,000 Gold for +10 Favor)",
                () => Hero.MainHero.Gold >= 1000,
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (IsRoamingOrderParty(party, out var order) && order != null)
                    {
                        GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, 1000, true);
                        AddOrderFavor(order.Id, 10);
                        MBTextManager.SetTextVariable("BKO_FAVOR_TEXT", $"{GetOrderFavor(order.Id)} Favor");
                    }
                }
            );

            starter.AddDialogLine(
                "bko_roaming_donate_resp",
                "bko_roaming_donate_resp",
                "bko_roaming_options",
                "{=bko_roaming_donate_ans}The Order gratefully accepts your gift, {PLAYER_TITLE}! May fortune favor your blade.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_roaming_leave",
                "bko_roaming_options",
                "close_window",
                "{=bko_roaming_leave_q}May your lances strike true. Farewell, errant knights.",
                null,
                null
            );
        }

        private bool conversation_preceptor_start_on_condition()
        {
            var character = CharacterObject.OneToOneConversationCharacter;
            if (character == null) return false;

            var settlement = Settlement.CurrentSettlement;
            if (settlement == null) return false;

            var data = GetChapterData(settlement);
            if (data == null) return false;

            if (character.StringId == "steel_lily_preceptor" || (data.PreceptorHero != null && character == data.PreceptorHero.CharacterObject))
            {
                var order = GetChapterOrder(settlement);
                if (order != null)
                {
                    UpdatePreceptorDialogVariables(order);
                }
                return true;
            }

            return false;
        }

        private void UpdatePreceptorDialogVariables(KnighthoodOrder order)
        {
            int favor = GetOrderFavor(order.Id);
            var rank = GetPlayerOrderRank(order.Id);
            MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? "my Lady" : "my Lord");
            MBTextManager.SetTextVariable("BKO_FAVOR_TEXT", $"{favor} Favor");
            MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
            MBTextManager.SetTextVariable("ORDER_RANK", GetRankTitle(rank));
            MBTextManager.SetTextVariable("KNIGHTS_QUOTA_TEXT", GetRemainingKnightsQuota(order.Id).ToString());
            MBTextManager.SetTextVariable("BULWARKS_QUOTA_TEXT", GetRemainingBulwarksQuota(order.Id).ToString());
            MBTextManager.SetTextVariable("QUOTA_RESET_DAYS", GetDaysUntilQuotaReset(order.Id).ToString());
        }

        private bool conversation_order_patrol_start_on_condition()
        {
            if (MobileParty.ConversationParty == null) return false;
            if (!IsChapterPatrol(MobileParty.ConversationParty, out var settlement, out var data, out var order) || settlement == null || order == null)
            {
                return false;
            }

            int favor = GetOrderFavor(order.Id);
            MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? "my Lady" : "my Lord");
            MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
            MBTextManager.SetTextVariable("SETTLEMENT_NAME", settlement.Name);
            MBTextManager.SetTextVariable("BKO_FAVOR_TEXT", $"{favor} Favor");
            return true;
        }

        private bool conversation_roaming_order_start_on_condition()
        {
            if (MobileParty.ConversationParty == null) return false;
            if (!IsRoamingOrderParty(MobileParty.ConversationParty, out var order) || order == null)
            {
                return false;
            }

            int favor = GetOrderFavor(order.Id);
            MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? "my Lady" : "my Lord");
            MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
            MBTextManager.SetTextVariable("BKO_FAVOR_TEXT", $"{favor} Favor");
            return true;
        }

        #endregion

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

            foreach (var kvp in _roamingOrderParties)
            {
                if (kvp.Value == party.StringId)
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

            if (patrolParty != null && patrolParty.IsActive && patrolParty.MemberRoster.TotalManCount > 0)
            {
                // La pattuglia è attiva ed operativa. Rifornimento periodico di grano
                if (patrolParty.ItemRoster.TotalFood < 10)
                {
                    ItemObject? grain = DefaultItems.Grain;
                    if (grain != null)
                    {
                        patrolParty.ItemRoster.AddToCounts(grain, 30);
                    }
                }
                return;
            }

            // Se la pattuglia è distrutta o inesistente, verifica il cooldown
            if (data.NextPatrolSpawnTime.IsPast || data.NextPatrolSpawnTime == CampaignTime.Zero)
            {
                SpawnChapterPatrol(settlement, data, order);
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

            if (bulwarkObj != null) troopRoster.AddToCounts(bulwarkObj, 14);
            if (knightObj != null) troopRoster.AddToCounts(knightObj, 7);

            MobileParty patrolParty = CustomPartyComponent.CreateCustomPartyWithTroopRoster(
                settlement.GatePosition,
                1.5f,
                settlement,
                partyName,
                clan,
                troopRoster,
                prisonerRoster,
                owner,
                partyMountStringId: "t3_vlandia_horse",
                partyHarnessStringId: "chain_barding",
                customPartyBaseSpeed: 4.8f,
                avoidHostileActions: false
            );

            patrolParty.ActualClan = clan;
            patrolParty.Aggressiveness = 1.0f;
            patrolParty.ShouldJoinPlayerBattles = true;

            ItemObject? grain = DefaultItems.Grain;
            if (grain != null)
            {
                patrolParty.ItemRoster.AddToCounts(grain, 40);
            }

            patrolParty.Party.SetVisualAsDirty();
            patrolParty.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);

            data.ActivePatrolPartyId = patrolParty.StringId;
            data.NextPatrolSpawnTime = CampaignTime.DaysFromNow(order.Patrol.SpawnIntervalDays > 0 ? order.Patrol.SpawnIntervalDays : 7);

            if (settlement.OwnerClan == Clan.PlayerClan)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    $"[Knighthood Orders] A vanguard patrol of {order.Name} has ridden forth to protect {settlement.Name}!",
                    Color.FromUint(0xFF33CC33)));
            }
        }

        private void OnDailyTick()
        {
            ProcessActiveQuestExpirations();

            if (KnighthoodOrderSettings.Instance?.EnableRoamingOrders != true) return;

            foreach (var order in KnighthoodOrderManager.Instance.Orders)
            {
                if (!order.IsLandless) continue;
                CheckAndSpawnRoamingParty(order);
            }
        }

        private void CheckAndSpawnRoamingParty(KnighthoodOrder order)
        {
            if (_roamingOrderParties.TryGetValue(order.Id, out string? partyId) && !string.IsNullOrEmpty(partyId))
            {
                MobileParty? party = Campaign.Current.CampaignObjectManager.Find<MobileParty>(partyId);
                if (party != null && party.IsActive && party.MemberRoster.TotalManCount > 0)
                {
                    if (party.ItemRoster.TotalFood < 10)
                    {
                        ItemObject? grain = DefaultItems.Grain;
                        if (grain != null) party.ItemRoster.AddToCounts(grain, 30);
                    }
                    return;
                }
            }

            if (_nextRoamingSpawnTime.TryGetValue(order.Id, out CampaignTime cooldown) && !cooldown.IsPast && cooldown != CampaignTime.Zero)
            {
                return;
            }

            SpawnRoamingOrderParty(order);
        }

        private void SpawnRoamingOrderParty(KnighthoodOrder order)
        {
            Settlement? homeTown = Settlement.All.FirstOrDefault(s => s.IsTown && s.Culture?.StringId == order.CultureId)
                                 ?? Settlement.All.FirstOrDefault(s => s.IsTown);
            if (homeTown == null) return;

            Clan clan = homeTown.OwnerClan ?? Clan.PlayerClan;
            Hero owner = clan.Leader ?? Hero.MainHero;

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

            MobileParty roamingParty = CustomPartyComponent.CreateCustomPartyWithTroopRoster(
                homeTown.GatePosition,
                2.0f,
                homeTown,
                partyName,
                clan,
                troopRoster,
                prisonerRoster,
                owner,
                partyMountStringId: "t3_vlandia_horse",
                partyHarnessStringId: "chain_barding",
                customPartyBaseSpeed: 4.6f,
                avoidHostileActions: false
            );

            roamingParty.ActualClan = clan;
            roamingParty.Aggressiveness = 1.0f;
            roamingParty.Party.SetVisualAsDirty();

            ItemObject? grain = DefaultItems.Grain;
            if (grain != null)
            {
                roamingParty.ItemRoster.AddToCounts(grain, 40);
            }

            PickNextRoamingDestination(roamingParty, order);

            _roamingOrderParties[order.Id] = roamingParty.StringId;
            _nextRoamingSpawnTime[order.Id] = CampaignTime.DaysFromNow(order.Patrol.SpawnIntervalDays > 0 ? order.Patrol.SpawnIntervalDays : 7);
        }

        private void PickNextRoamingDestination(MobileParty mobileParty, KnighthoodOrder order)
        {
            var possibleSettlements = Settlement.All
                .Where(s => (s.IsTown || s.IsCastle) && !s.IsUnderSiege && s.Culture?.StringId == order.CultureId)
                .ToList();

            if (possibleSettlements.Count == 0)
            {
                possibleSettlements = Settlement.All
                    .Where(s => (s.IsTown || s.IsCastle) && !s.IsUnderSiege)
                    .ToList();
            }

            if (possibleSettlements.Count > 0)
            {
                Settlement dest = possibleSettlements[MBRandom.RandomInt(possibleSettlements.Count)];
                mobileParty.SetMovePatrolAroundSettlement(dest, MobileParty.NavigationType.Default, false);
            }
        }

        private void OnHourlyTickParty(MobileParty mobileParty)
        {
            if (mobileParty == null || !mobileParty.IsActive) return;

            if (IsChapterPatrol(mobileParty, out var settlement, out _, out _))
            {
                if (mobileParty.CurrentSettlement == null && mobileParty.MapEvent == null && mobileParty.TargetSettlement == null && mobileParty.TargetParty == null)
                {
                    mobileParty.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);
                }
            }
            else if (IsRoamingOrderParty(mobileParty, out var roamingOrder) && roamingOrder != null)
            {
                if (mobileParty.CurrentSettlement == null && mobileParty.MapEvent == null && mobileParty.TargetSettlement == null && mobileParty.TargetParty == null)
                {
                    PickNextRoamingDestination(mobileParty, roamingOrder);
                }
            }
        }

        private void OnAiHourlyTick(MobileParty mobileParty, PartyThinkParams p)
        {
            if (mobileParty == null || !mobileParty.IsActive) return;

            // 1. Pattuglie dei Capitoli
            if (IsChapterPatrol(mobileParty, out var settlement, out _, out var order) && settlement != null && order != null)
            {
                if (mobileParty.MapEvent != null || mobileParty.CurrentSettlement?.SiegeEvent != null) return;

                AiHelper.GetBestNavigationTypeAndAdjustedDistanceOfSettlementForMobileParty(mobileParty, settlement, false, out var bestNav, out var _, out var isFromPort);
                if (bestNav != MobileParty.NavigationType.None)
                {
                    AIBehaviorData aiData = new AIBehaviorData(settlement, AiBehavior.PatrolAroundPoint, bestNav, false, isFromPort, false);
                    p.AddBehaviorScore((aiData, 3.0f));
                }

                if (settlement.BoundVillages != null)
                {
                    foreach (Village village in settlement.BoundVillages)
                    {
                        if (village.Settlement == null) continue;
                        AiHelper.GetBestNavigationTypeAndAdjustedDistanceOfSettlementForMobileParty(mobileParty, village.Settlement, false, out var vNav, out var _, out var vFromPort);
                        if (vNav != MobileParty.NavigationType.None)
                        {
                            float villageScore = village.Settlement.IsUnderRaid ? 5.0f : 2.0f;
                            AIBehaviorData vData = new AIBehaviorData(village.Settlement, AiBehavior.PatrolAroundPoint, vNav, false, vFromPort, false);
                            p.AddBehaviorScore((vData, villageScore));
                        }
                    }
                }

                // Rivalità tra ordini
                if (KnighthoodOrderSettings.Instance?.InterOrderHostility == true && order.RivalOrderIds != null && order.RivalOrderIds.Count > 0)
                {
                    CheckAndEngageRivalParties(mobileParty, order, p);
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
                if (rivalParty != null && rivalParty.IsActive && rivalParty.MapEvent == null)
                {
                    AIBehaviorData engageData = new AIBehaviorData(rivalParty, AiBehavior.EngageParty, MobileParty.NavigationType.Default, false, false, false);
                    p.AddBehaviorScore((engageData, 6.0f));
                    break;
                }
            }
        }

        private MobileParty? GetActiveRivalPartyNearby(MobileParty currentParty, string rivalOrderId, float maxDistance)
        {
            foreach (var kvp in _chapters)
            {
                if (kvp.Value.OrderId == rivalOrderId && !string.IsNullOrEmpty(kvp.Value.ActivePatrolPartyId))
                {
                    var other = Campaign.Current.CampaignObjectManager.Find<MobileParty>(kvp.Value.ActivePatrolPartyId);
                    if (other != null && other != currentParty && other.IsActive)
                    {
                        if (currentParty.GetPosition2D.Distance(other.GetPosition2D) <= maxDistance)
                        {
                            return other;
                        }
                    }
                }
            }

            if (_roamingOrderParties.TryGetValue(rivalOrderId, out string? roamingId) && !string.IsNullOrEmpty(roamingId))
            {
                var other = Campaign.Current.CampaignObjectManager.Find<MobileParty>(roamingId);
                if (other != null && other != currentParty && other.IsActive)
                {
                    if (currentParty.GetPosition2D.Distance(other.GetPosition2D) <= maxDistance)
                    {
                        return other;
                    }
                }
            }

            return null;
        }

        private void OnMobilePartyDestroyed(MobileParty mobileParty, PartyBase destroyerParty)
        {
            if (mobileParty == null) return;

            if (_activeOrderQuests != null && _activeOrderQuests.Count > 0)
            {
                var questKvp = _activeOrderQuests.FirstOrDefault(kvp => kvp.Value.TargetPartyId == mobileParty.StringId);
                if (!string.IsNullOrEmpty(questKvp.Key) && questKvp.Value != null && questKvp.Value.State == OrderQuestState.InProgress)
                {
                    var quest = questKvp.Value;
                    if (destroyerParty == PartyBase.MainParty || destroyerParty?.LeaderHero == Hero.MainHero)
                    {
                        quest.State = OrderQuestState.ReadyToComplete;
                        var order = KnighthoodOrderManager.Instance.GetOrderById(quest.OrderId);
                        var settlement = Settlement.Find(quest.SettlementId);
                        string orderName = order?.Name.ToString() ?? "the Order";
                        string settlementName = settlement?.Name.ToString() ?? "the Chapterhouse";
                        InformationManager.DisplayMessage(new InformationMessage(
                            $"[Knighthood Orders] Quest Objective Complete! Return to the Preceptor of {orderName} in {settlementName} to receive your reward.",
                            Color.FromUint(0xFF33CC33)));
                    }
                    else
                    {
                        quest.State = OrderQuestState.Failed;
                        var order = KnighthoodOrderManager.Instance.GetOrderById(quest.OrderId);
                        string orderName = order?.Name.ToString() ?? "Order";
                        InformationManager.DisplayMessage(new InformationMessage(
                            $"[Knighthood Orders] Quest Failed: The target host for '{quest.Title}' ({orderName}) was destroyed by another party.",
                            Color.FromUint(0xFFFF5555)));
                        _activeOrderQuests.Remove(questKvp.Key);
                    }
                }
            }

            foreach (var kvp in _chapters)
            {
                if (kvp.Value.ActivePatrolPartyId == mobileParty.StringId)
                {
                    kvp.Value.ActivePatrolPartyId = null;
                    var settlement = Settlement.Find(kvp.Key);
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    int interval = order?.Patrol.SpawnIntervalDays ?? 7;
                    kvp.Value.NextPatrolSpawnTime = CampaignTime.DaysFromNow(interval);

                    if (settlement != null && settlement.OwnerClan == Clan.PlayerClan)
                    {
                        InformationManager.DisplayMessage(new InformationMessage(
                            $"[Knighthood Orders] The patrol of {order?.Name} defending {settlement.Name} has fallen in battle! A new patrol will muster in {interval} days.",
                            Color.FromUint(0xFFFF5555)));
                    }
                    break;
                }
            }

            foreach (var kvp in _roamingOrderParties.ToList())
            {
                if (kvp.Value == mobileParty.StringId)
                {
                    _roamingOrderParties[kvp.Key] = string.Empty;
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
