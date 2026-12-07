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
        #region Chapter Lifecycle, Battles & Feudal Decisions

        public bool RemoveChapter(Settlement settlement)
        {
            if (settlement == null) return false;
            var data = GetChapterData(settlement);
            var order = data != null ? KnighthoodOrderManager.Instance.GetOrderById(data.OrderId) : null;
            if (data != null)
            {
                if (order != null)
                    TransformChapterPatrolToErrant(settlement, data, order);
                RetireChapterPreceptor(data.PreceptorHero);
            }

            bool removedData = _chapters.Remove(settlement.StringId);
            bool removedBld = KnighthoodBuildingManager.Instance.RemoveChapterBuildingFromSettlement(settlement);
            return removedData || removedBld;
        }

        public bool ConfirmChapterCharter(Settlement settlement)
        {
            var data = GetChapterData(settlement);
            var order = GetChapterOrder(settlement);
            if (data == null || order == null) return false;

            data.IsAwaitingPlayerDecision = false;
            ChangeOrderRelation(order, 15);
            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S("bko_msg_charter_confirmed", "[Knighthood Orders] You confirmed the charter of {ORDER_NAME} in {SETTLEMENT_NAME} (+15 relation).", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name)),
                Color.FromUint(0xFF33CC33)));
            return true;
        }

        public bool ExpelChapter(Settlement settlement, bool seizeGold = true)
        {
            var data = GetChapterData(settlement);
            var order = GetChapterOrder(settlement);
            if (settlement == null || order == null) return false;

            if (data != null)
            {
                data.IsAwaitingPlayerDecision = false;
            }

            RemoveChapter(settlement);

            if (seizeGold)
            {
                GiveGoldAction.ApplyBetweenCharacters(null, Hero.MainHero, 10000);
            }

            ChangeOrderRelation(order, -30);
            InformationManager.DisplayMessage(new InformationMessage(
                seizeGold
                    ? BkoText.S("bko_msg_chapter_expelled_seized", "[Knighthood Orders] You expelled the chapter of {ORDER_NAME} from {SETTLEMENT_NAME} and seized 10,000 denars from their treasury (-30 relation).", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name))
                    : BkoText.S("bko_msg_chapter_expelled", "[Knighthood Orders] You expelled the chapter of {ORDER_NAME} from {SETTLEMENT_NAME} (-30 relation).", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name)),
                Color.FromUint(0xFFFF5555)));

            return true;
        }

        public MobileParty? ForceSpawnChapterPatrol(Settlement settlement, KnighthoodOrder order)
        {
            if (settlement == null || order == null) return null;
            var data = GetChapterData(settlement);
            if (data == null || !string.Equals(data.OrderId, order.Id, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            SpawnChapterPatrol(settlement, data, order);
            if (!string.IsNullOrEmpty(data.ActivePatrolPartyId))
            {
                return Campaign.Current.CampaignObjectManager.Find<MobileParty>(data.ActivePatrolPartyId);
            }
            return null;
        }

        public MobileParty? ForceSpawnRoamingParty(KnighthoodOrder order)
        {
            if (order == null) return null;
            return SpawnRoamingOrderParty(order, nearPlayer: true);
        }

        public void StartArenaKnightTrial(Settlement settlement, KnighthoodOrder order)
        {
            if (settlement == null || order == null) return;

            var squireTroop = order.Troops.Count > 0 ? MBObjectManager.Instance.GetObject<CharacterObject>(order.Troops[0].Id) : null;
            var knightTroop = order.Troops.Count > 1 ? MBObjectManager.Instance.GetObject<CharacterObject>(order.Troops[1].Id) : null;

            var opponents = new List<CharacterObject>();
            if (squireTroop != null) opponents.Add(squireTroop);
            if (knightTroop != null)
            {
                opponents.Add(knightTroop);
                opponents.Add(knightTroop);
            }

            if (opponents.Count < 3)
            {
                CharacterObject basic = CharacterObject.PlayerCharacter;
                while (opponents.Count < 3) opponents.Add(basic);
            }

            Location? location = settlement.LocationComplex?.GetLocationWithId("arena");
            string scene = location?.GetSceneName(1) ?? location?.GetSceneName(0) ?? "arena_empire_a";

            Action<bool> onTrialCompleted = (won) =>
            {
                if (won)
                {
                    CompleteInvestiturePromotion(order, 3, showPopup: true);
                    InformationManager.DisplayMessage(new InformationMessage(
                        BkoText.S("bko_arena_trial_promoted", "[Knighthood Orders] Trial of Arms passed with honor! You have been invested as Knight Brother ({ORDER_NAME}).",
                            ("ORDER_NAME", order.Name)),
                        Color.FromUint(0xFF33CC33)));
                }
                else
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        BkoText.S("bko_arena_trial_failed", "[Knighthood Orders] You were defeated in the Trial of Arms. The Order expects you to hone your skill before trying again."),
                        Color.FromUint(0xFFFF3333)));
                }
            };

            MissionState.OpenNew("ArenaDuelMission", SandBoxMissions.CreateSandBoxMissionInitializerRecord(scene, "", false, DecalAtlasGroup.Town), (Mission mission) =>
            {
                var behaviors = new List<MissionBehavior>
                {
                    new MissionOptionsComponent(),
                    new Bannerlord.KnighthoodOrders.Missions.OrderArenaTrialMissionController(order, opponents, onTrialCompleted),
                    new MissionFacialAnimationHandler(),
                    new MissionAgentPanicHandler(),
                    new AgentHumanAILogic(),
                    new ArenaAgentStateDeciderLogic(),
                    new VisualTrackerMissionBehavior(),
                    new CampaignMissionComponent(),
                    new EquipmentControllerLeaveLogic(),
                    new MissionAgentHandler()
                };
                if (location != null)
                {
                    behaviors.Add(new MissionLocationLogic(location));
                }
                return behaviors.ToArray();
            }, true, true);
        }

        public void StartCommanderTrialQuest(Settlement settlement, KnighthoodOrder order)
        {
            if (settlement == null || order == null) return;
            ForceStartQuest(order, settlement, OrderQuestType.CommanderTrial);
        }

        public void StartHighPaladinTrialQuest(Settlement settlement, KnighthoodOrder order)
        {
            if (settlement == null || order == null) return;
            ForceStartQuest(order, settlement, OrderQuestType.HighPaladinTrial);
        }

        public KnighthoodOrderQuest? ForceStartQuest(KnighthoodOrder order, Settlement settlement, OrderQuestType questType)
        {
            if (order == null || settlement == null) return null;

            var existing = GetActiveOrderQuest(order.Id);
            if (existing != null)
            {
                existing.CompleteQuestWithFail();
            }

            var preceptor = GetOrCreatePreceptor(settlement, order);
            Hero questGiver = preceptor ?? settlement.OwnerClan?.Leader ?? Hero.MainHero;
            string questId = $"bko_quest_{order.Id}_{CampaignTime.Now.ToMilliseconds}";

            bool isMember = IsMember(order.Id);
            int rewardGold;
            string title;
            string desc;
            Settlement? targetSettlement = null;
            Settlement? targetHideout = null;
            int targetItemCount = 0;
            int requiredRank;
            int rewardRankPoints;
            bool wasMemberAtAcceptance;

            if (questType == OrderQuestType.CommanderTrial)
            {
                rewardGold = 3000;
                title = BkoText.S("bko_quest_title_commander_trial", "Trial of Command");
                desc = BkoText.S(
                    "bko_quest_desc_commander_trial",
                    "Track down and defeat the hostile veteran incursion company threatening the Chapter's lands, then report back to the Preceptor.");
                requiredRank = 3;
                rewardRankPoints = 0;
                wasMemberAtAcceptance = true;
            }
            else if (questType == OrderQuestType.HighPaladinTrial)
            {
                rewardGold = 5000;
                title = BkoText.S("bko_quest_title_high_paladin_trial", "The Consecrated Host");
                desc = BkoText.S(
                    "bko_quest_desc_high_paladin_trial",
                    "Defeat the Rival Grand Champion's Host in open battle, then return to claim the mantle of High Paladin.");
                requiredRank = 4;
                rewardRankPoints = 0;
                wasMemberAtAcceptance = true;
            }
            else
            {
                var offer = CreateQuestDataForType(questType, order, settlement);
                rewardGold = offer.RewardGold;
                title = offer.Title;
                desc = offer.Description;
                targetSettlement = !string.IsNullOrEmpty(offer.TargetSettlementId) ? Settlement.Find(offer.TargetSettlementId) : null;
                targetHideout = !string.IsNullOrEmpty(offer.TargetHideoutId) ? Settlement.Find(offer.TargetHideoutId) : null;
                targetItemCount = offer.TargetItemCount;
                requiredRank = isMember ? offer.RequiredRank : 0;
                rewardRankPoints = isMember ? GetDefaultRankPointsForType(questType) : 0;
                wasMemberAtAcceptance = isMember;
            }

            var quest = new KnighthoodOrderQuest(
                questId,
                questGiver,
                CampaignTime.DaysFromNow(14f),
                rewardGold,
                order.Id,
                settlement,
                questType,
                rewardFavor: 0,
                title,
                desc,
                targetSettlement: targetSettlement,
                targetHideout: targetHideout,
                targetItemCount: targetItemCount,
                requiredRank: requiredRank,
                wasMemberAtAcceptance: wasMemberAtAcceptance,
                rewardRankPoints: rewardRankPoints
            );

            quest.StartQuest();
            return quest.IsOngoing ? quest : null;
        }

        public bool ForceCompleteActiveQuest(string orderId)
        {
            var quest = GetActiveOrderQuest(orderId);
            if (quest != null)
            {
                quest.CompleteOrderQuestSuccess();
                return true;
            }
            return false;
        }

        public void TriggerAiEvaluationPass()
        {
            foreach (var settlement in Settlement.All)
            {
                if (settlement.IsTown || settlement.IsCastle)
                {
                    ProcessAiChapterEvaluation(settlement);
                }
            }
        }

        public bool FoundChapter(Settlement settlement, KnighthoodOrder order, bool isStartingChapter = false, bool bypassChapterCardLimit = false)
        {
            if (!IsOrderEligibleForChapter(order, settlement) || HasChapterOrBuilding(settlement)) return false;
            if (!isStartingChapter && !bypassChapterCardLimit && !CanGrantChapterCard(settlement.OwnerClan, settlement)) return false;

            var building = KnighthoodBuildingManager.Instance.AddChapterBuildingToSettlement(settlement, order, 1);
            if (building == null) return false;

            var data = new SettlementChapterData(order.Id, 1);
            _chapters[settlement.StringId] = data;
            if (order.IsCustomPlayerOrder && _customOrder != null)
            {
                _customOrder.HomeSettlementId = settlement.StringId;
                CustomOrderRuntimeService.ApplyOrReset(_customOrder);
            }

            // Inizializza il Precettore dell'Ordine nel feudo
            GetOrCreatePreceptor(settlement, order);

            // Popolamento iniziale dei volontari del capitolo
            ProcessChapterRecruitmentVolunteers(settlement, data, order, isInitialMuster: true);

            Debug.Print($"[BKO] Fondato Capitolo di '{order.Id}' a '{settlement.Name}' (Tier 1).");
            return true;
        }

        public bool GrantCharter(
            Settlement settlement,
            KnighthoodOrder order,
            bool prioritizeConstruction = false,
            int goldCost = 0,
            int influenceCost = 0,
            bool bypassChapterCardLimit = false)
        {
            Clan? ownerClan = settlement.OwnerClan;
            int ownedSitesBefore = CountChapterSitesOwnedBy(ownerClan);
            int cardLimit = GetChapterCardLimitForClan(ownerClan);
            string ownerClanId = ownerClan?.StringId ?? string.Empty;
            string? rejectionReason = null;
            if (!IsOrderEligibleForChapter(order, settlement)) rejectionReason = "order_or_settlement_not_eligible";
            else if (ownerClan == null) rejectionReason = "settlement_has_no_owning_clan";
            else if (HasChapterOrBuilding(settlement)) rejectionReason = "settlement_already_has_chapter";
            else if (!bypassChapterCardLimit && ownedSitesBefore >= cardLimit) rejectionReason = "chapter_card_limit_reached";

            Hero? goldPayer = ownerClan == Clan.PlayerClan ? Hero.MainHero : ownerClan?.Leader;
            goldCost = Math.Max(0, goldCost);
            influenceCost = Math.Max(0, influenceCost);
            if (rejectionReason == null && (goldPayer == null || goldPayer.Gold < goldCost)) rejectionReason = "insufficient_gold";
            if (rejectionReason == null && (ownerClan == null || ownerClan.Influence < influenceCost)) rejectionReason = "insufficient_influence";

            if (rejectionReason != null)
            {
                CampaignDiagnosticsLogger.Log("chapter_card_rejected", new
                {
                    settlement_id = settlement.StringId,
                    order_id = order.Id,
                    owner_clan_id = ownerClanId,
                    owned_chapter_sites = ownedSitesBefore,
                    card_limit = cardLimit,
                    gold_cost = goldCost,
                    influence_cost = influenceCost,
                    reason = rejectionReason
                });
                return false;
            }

            var building = KnighthoodBuildingManager.Instance.AddChapterBuildingToSettlement(settlement, order, 0);
            if (building == null || building.CurrentLevel != 0)
            {
                CampaignDiagnosticsLogger.Log("chapter_card_rejected", new
                {
                    settlement_id = settlement.StringId,
                    order_id = order.Id,
                    owner_clan_id = ownerClanId,
                    owned_chapter_sites = ownedSitesBefore,
                    card_limit = cardLimit,
                    gold_cost = goldCost,
                    influence_cost = influenceCost,
                    reason = "building_creation_failed"
                });
                return false;
            }

            var data = new SettlementChapterData(order.Id, 0);
            var constructionQueue = settlement.Town!.BuildingsInProgress;
            if (constructionQueue == null)
            {
                KnighthoodBuildingManager.Instance.RemoveChapterBuildingFromSettlement(settlement);
                CampaignDiagnosticsLogger.Log("chapter_card_rejected", new
                {
                    settlement_id = settlement.StringId,
                    order_id = order.Id,
                    owner_clan_id = ownerClanId,
                    owned_chapter_sites = ownedSitesBefore,
                    card_limit = cardLimit,
                    gold_cost = goldCost,
                    influence_cost = influenceCost,
                    reason = "construction_queue_unavailable"
                });
                return false;
            }

            if (!constructionQueue.Contains(building)) constructionQueue.Enqueue(building);
            bool constructionPriorityApplied = !prioritizeConstruction ||
                                               KnighthoodBuildingManager.Instance.PrioritizeChapterBuilding(settlement, building);
            if (!constructionPriorityApplied)
            {
                KnighthoodBuildingManager.Instance.RemoveChapterBuildingFromSettlement(settlement);
                CampaignDiagnosticsLogger.Log("chapter_card_rejected", new
                {
                    settlement_id = settlement.StringId,
                    order_id = order.Id,
                    owner_clan_id = ownerClanId,
                    owned_chapter_sites = ownedSitesBefore,
                    card_limit = cardLimit,
                    gold_cost = goldCost,
                    influence_cost = influenceCost,
                    reason = "construction_queue_prioritization_failed"
                });
                return false;
            }
            _chapters[settlement.StringId] = data;
            if (order.IsCustomPlayerOrder && _customOrder != null)
            {
                _customOrder.HomeSettlementId = settlement.StringId;
                CustomOrderRuntimeService.ApplyOrReset(_customOrder);
            }

            if (goldCost > 0)
            {
                if (ownerClan == Clan.PlayerClan)
                    GiveGoldAction.ApplyBetweenCharacters(goldPayer, null, goldCost, true);
                else
                    goldPayer!.Gold -= goldCost;
            }
            if (influenceCost > 0) ChangeClanInfluenceAction.Apply(ownerClan!, -influenceCost);

            Debug.Print($"[BKO] Concessa carta dell'ordine '{order.Id}' a '{settlement.Name}' (Cantiere Edile Livello 0 avviato).");
            CampaignDiagnosticsLogger.Log("chapter_card_granted", new
            {
                settlement_id = settlement.StringId,
                order_id = order.Id,
                owner_clan_id = ownerClanId,
                owned_chapter_sites_before = ownedSitesBefore,
                owned_chapter_sites_after = CountChapterSitesOwnedBy(ownerClan),
                card_limit = cardLimit,
                gold_cost = goldCost,
                influence_cost = influenceCost,
                construction_prioritized = constructionPriorityApplied
            });
            return true;
        }

        #region Starting Kingdom Chapters Initialization

        /// <summary>
        /// Trova dinamicamente la capitale o il feudo principale di un regno.
        /// Adatto sia alla campagna standard sia al Sandbox 1.5.x con distribuzioni personalizzate.
        /// </summary>
        public Settlement? FindKingdomCapital(Kingdom kingdom)
        {
            if (kingdom == null) return null;

            // 1. Città posseduta direttamente dal Clan regnante del regno (con la massima prosperità)
            Settlement? capital = kingdom.RulingClan?.Settlements?
                .Where(s => s.IsTown && s.MapFaction == kingdom)
                .OrderByDescending(s => s.Town != null ? s.Town.Prosperity : 0f)
                .FirstOrDefault();

            if (capital != null) return capital;

            // 2. Feudo nativo registrato del regno (InitialHomeSettlement) se è una città appartenente alla fazione
            if (kingdom.InitialHomeSettlement != null && kingdom.InitialHomeSettlement.IsTown && kingdom.InitialHomeSettlement.MapFaction == kingdom)
            {
                return kingdom.InitialHomeSettlement;
            }

            // 3. Qualsiasi altra città del regno, ordinata per prosperità
            capital = kingdom.Settlements?
                .Where(s => s.IsTown)
                .OrderByDescending(s => s.Town != null ? s.Town.Prosperity : 0f)
                .FirstOrDefault();

            if (capital != null) return capital;

            // 4. Se il regno non possiede città (es. solo castelli), prendi il castello più prospero del clan regnante o del regno
            capital = kingdom.RulingClan?.Settlements?
                .Where(s => s.IsCastle && s.MapFaction == kingdom)
                .OrderByDescending(s => s.Town != null ? s.Town.Prosperity : 0f)
                .FirstOrDefault()
                ?? kingdom.Settlements?
                .Where(s => s.IsCastle)
                .OrderByDescending(s => s.Town != null ? s.Town.Prosperity : 0f)
                .FirstOrDefault();

            return capital;
        }

        /// <summary>
        /// Fonda dinamicamente un capitolo di livello 1 per ogni regno attivo nella rispettiva capitale,
        /// associando uno degli ordini della cultura del sovrano in modo bilanciato.
        /// Totalmente dinamico per supportare Sandbox 1.5.x e mod con regni custom.
        /// </summary>
        public void InitializeStartingKingdomChapters(bool force = false)
        {
            if (Kingdom.All == null) return;

            var assignedOrderCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            int GetOrderUsage(string id) => assignedOrderCounts.TryGetValue(id, out int c) ? c : 0;

            // Conteggia capitoli già presenti per distribuire equamente ordini della stessa cultura
            foreach (var chapter in _chapters.Values)
            {
                if (!string.IsNullOrEmpty(chapter.OrderId))
                {
                    assignedOrderCounts[chapter.OrderId] = GetOrderUsage(chapter.OrderId) + 1;
                }
            }

            int foundedCount = 0;

            foreach (var kingdom in Kingdom.All)
            {
                if (kingdom == null || kingdom.IsEliminated) continue;

                // Se non è forzato, e il regno possiede già un capitolo in qualsiasi suo insediamento, salta
                if (!force && kingdom.Settlements.Any(HasChapterOrBuilding))
                {
                    continue;
                }

                // 1. Individua la capitale del regno
                var capital = FindKingdomCapital(kingdom);
                if (capital == null)
                {
                    Debug.Print($"[BKO] Impossibile determinare la capitale per il regno '{kingdom.Name}'.");
                    continue;
                }

                // Se la capitale ha già un capitolo, cerca un altro insediamento libero del regno
                if (HasChapterOrBuilding(capital))
                {
                    capital = kingdom.Settlements.FirstOrDefault(s => (s.IsTown || s.IsCastle) && !HasChapterOrBuilding(s));
                    if (capital == null) continue;
                }

                // 2. Determina la cultura del sovrano
                string cultureId = kingdom.Leader?.Culture?.StringId
                                ?? kingdom.RulingClan?.Culture?.StringId
                                ?? kingdom.Culture?.StringId
                                ?? "";

                if (string.IsNullOrEmpty(cultureId)) continue;

                // 3. Trova gli ordini validi per la cultura del sovrano e il tipo di insediamento
                var eligibleOrders = KnighthoodOrderManager.Instance.GetOrdersByCulture(cultureId)
                    .Where(o => !o.IsCustomPlayerOrder && IsOrderEligibleForChapter(o, capital))
                    .ToList();

                // Fallback nel caso la cultura non abbia ordini dedicati
                if (eligibleOrders.Count == 0)
                {
                    eligibleOrders = KnighthoodOrderManager.Instance.Orders
                        .Where(o => !o.IsCustomPlayerOrder && IsOrderEligibleForChapter(o, capital))
                        .ToList();
                }

                if (eligibleOrders.Count == 0)
                {
                    Debug.Print($"[BKO] Nessun ordine disponibile per fondare un capitolo a '{capital.Name}' ({kingdom.Name}).");
                    continue;
                }

                // 4. Selezione bilanciata: ordini meno utilizzati tra quelli idonei
                int minUsage = eligibleOrders.Min(o => GetOrderUsage(o.Id));
                var candidateOrders = eligibleOrders.Where(o => GetOrderUsage(o.Id) == minUsage).ToList();

                var selectedOrder = candidateOrders[MBRandom.RandomInt(candidateOrders.Count)];

                // 5. Fondazione del capitolo iniziale (Tier 1)
                if (!FoundChapter(capital, selectedOrder, isStartingChapter: true)) continue;
                assignedOrderCounts[selectedOrder.Id] = GetOrderUsage(selectedOrder.Id) + 1;
                foundedCount++;

                Debug.Print($"[BKO] Capitolo iniziale fondato con successo: '{selectedOrder.Name}' a '{capital.Name}' per il regno '{kingdom.Name}' (Cultura sovrano: {cultureId}).");
            }

            if (foundedCount > 0)
            {
                Debug.Print($"[BKO] Inizializzazione completata: fondati {foundedCount} capitoli iniziali per i regni attivi.");
                if (Hero.MainHero != null)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        BkoText.S("bko_msg_starting_chapters_established", "[Knighthood Orders] Chivalric orders have established chapters across the capitals of Calradia."),
                        Color.FromUint(0xFFE0E0E0)));
                }
            }
        }

        #endregion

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

            Debug.Print($"[BKO] Capitolo di '{order.Id}' a '{settlement.Name}' potenziato a Tier {nextTier}.");
            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S("bko_msg_chapter_upgraded", "[Knighthood Orders] The Chapterhouse of {ORDER_NAME} in {SETTLEMENT_NAME} has been upgraded to Tier {TIER}.", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name), ("TIER", nextTier)),
                Color.FromUint(0xFF33CC33)));

            if (nextTier >= 3)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S("bko_msg_chapter_tier3_patrol", "[Knighthood Orders] The chapter of {ORDER_NAME} has reached Tier 3: a patrol will protect {SETTLEMENT_NAME} and its lands.", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name)),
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
            if (oldTier >= 3 && newTier < 3)
                TransformChapterPatrolToErrant(settlement, data, order);

            if (oldTier == 0 && newTier >= 1)
            {
                CampaignDiagnosticsLogger.Log("construction_completed", new
                {
                    settlement_id = settlement.StringId,
                    order_id = order.Id,
                    chapter_tier = newTier,
                    building_id = building.BuildingType.StringId,
                    remaining_progress = building.BuildingProgress
                });

                // Inaugurazione ufficiale del capitolo!
                GetOrCreatePreceptor(settlement, order);

                if (settlement.OwnerClan == Clan.PlayerClan)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        BkoText.S("bko_msg_construction_done_player", "[Knighthood Orders] The chapterhouse of {ORDER_NAME} in {SETTLEMENT_NAME} has completed construction (Tier 1): the chapter is active.", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name)),
                        Color.FromUint(0xFF33CC33)));
                }
                else
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        BkoText.S("bko_msg_construction_done_ai", "[Knighthood Orders] The Chapterhouse of {ORDER_NAME} in {SETTLEMENT_NAME} has finished construction under the patronage of {CLAN_NAME}.", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name), ("CLAN_NAME", settlement.OwnerClan?.Name)),
                        Color.FromUint(0xFFE0E0E0)));
                }
            }
            else if (newTier > oldTier)
            {
                if (settlement.OwnerClan == Clan.PlayerClan)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        BkoText.S("bko_msg_chapter_upgraded", "[Knighthood Orders] The Chapterhouse of {ORDER_NAME} in {SETTLEMENT_NAME} has been upgraded to Tier {TIER}.", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name), ("TIER", newTier)),
                        Color.FromUint(0xFF33CC33)));
                }

                if (newTier >= 3)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        BkoText.S("bko_msg_chapter_tier3_patrol", "[Knighthood Orders] The chapter of {ORDER_NAME} has reached Tier 3: a patrol will protect {SETTLEMENT_NAME} and its lands.", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name)),
                        Color.FromUint(0xFF33CC33)));
                }
            }
        }

        private void OnSettlementOwnerChanged(Settlement settlement, bool openToClaim, Hero newOwner, Hero oldOwner, Hero capturerHero, ChangeOwnerOfSettlementAction.ChangeOwnerOfSettlementDetail detail)
        {
            if (settlement == null) return;
            var data = GetChapterData(settlement);
            if (data == null) return;

            var order = GetChapterOrder(settlement);
            if (order == null) return;

            bool newOwnerIsPlayer = (newOwner != null && newOwner.Clan == Clan.PlayerClan) ||
                                    (capturerHero != null && capturerHero.Clan == Clan.PlayerClan) ||
                                    settlement.OwnerClan == Clan.PlayerClan;

            if (order.IsCustomPlayerOrder && !newOwnerIsPlayer)
            {
                HandleCustomOrderSettlementLost(settlement, data, order);
                return;
            }

            if (data.ChapterTier >= 3)
            {
                MobileParty? chapterPatrol = !string.IsNullOrEmpty(data.ActivePatrolPartyId)
                    ? Campaign.Current.CampaignObjectManager.Find<MobileParty>(data.ActivePatrolPartyId)
                    : null;
                if (chapterPatrol != null && chapterPatrol.IsActive && settlement.OwnerClan != null)
                {
                    if (chapterPatrol.MapEvent == null)
                    {
                        TransferChapterPatrolToOwner(chapterPatrol, settlement, order);
                    }
                }
            }
            else
            {
                TransformChapterPatrolToErrant(settlement, data, order);
            }

            if (newOwnerIsPlayer)
            {
                if (data.ChapterTier >= 1)
                {
                    data.IsAwaitingPlayerDecision = true;

                    InformationManager.DisplayMessage(new InformationMessage(
                        BkoText.S("bko_msg_settlement_captured_player", "[Knighthood Orders] {SETTLEMENT_NAME} has been captured: the Preceptor of {ORDER_NAME} requests an audience to decide the chapter's fate.", ("SETTLEMENT_NAME", settlement.Name), ("ORDER_NAME", order.Name)),
                        Color.FromUint(0xFFFFCC00)));
                }
                else
                {
                    data.IsAwaitingPlayerDecision = false;
                }
            }
            else
            {
                if (oldOwner != null && oldOwner.Clan == Clan.PlayerClan)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        BkoText.S("bko_msg_settlement_fallen_enemy", "[Knighthood Orders] {SETTLEMENT_NAME} has fallen to the enemy: the chapter of {ORDER_NAME} is now under hostile control.", ("SETTLEMENT_NAME", settlement.Name), ("ORDER_NAME", order.Name)),
                        Color.FromUint(0xFFFF5555)));
                }

                // Se la fazione conquistatrice IA non tollera il capitolo per cultura diversa, 25% di espulsione
                if (newOwner?.Culture != null && settlement.Culture != null && newOwner.Culture != settlement.Culture)
                {
                    if (MBRandom.RandomFloat < 0.25f)
                    {
                        RemoveChapter(settlement);
                        InformationManager.DisplayMessage(new InformationMessage(
                            BkoText.S("bko_msg_conqueror_expelled_chapter", "[Knighthood Orders] The conqueror of {SETTLEMENT_NAME} has expelled the Chapter of {ORDER_NAME} from the realm.", ("SETTLEMENT_NAME", settlement.Name), ("ORDER_NAME", order.Name)),
                            Color.FromUint(0xFFE08030)));
                    }
                }
            }
        }

        private void OnSiegeAftermathApplied(MobileParty attackerParty, Settlement settlement, SiegeAftermathAction.SiegeAftermath aftermathType, Clan previousSettlementOwner, Dictionary<MobileParty, float> partyContributions)
        {
            if (settlement == null) return;
            var data = GetChapterData(settlement);
            if (data == null) return;

            var order = GetChapterOrder(settlement);
            if (order == null) return;

            var building = KnighthoodBuildingManager.Instance.GetChapterBuilding(settlement);
            bool isPlayerAttacker = (attackerParty?.ActualClan == Clan.PlayerClan) || (Hero.MainHero?.CurrentSettlement == settlement && settlement.OwnerClan == Clan.PlayerClan);

            switch (aftermathType)
            {
                case SiegeAftermathAction.SiegeAftermath.Devastate:
                {
                    if (data.ChapterTier <= 1)
                    {
                        RemoveChapter(settlement);

                        InformationManager.DisplayMessage(new InformationMessage(
                            BkoText.S("bko_msg_siege_devastate_destroyed", "[Knighthood Orders] The chapterhouse of {ORDER_NAME} in {SETTLEMENT_NAME} was destroyed during the devastation: the survivors have ridden into exile.", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name)),
                            Color.FromUint(0xFFFF4444)));

                        if (isPlayerAttacker)
                        {
                            ChangeOrderRelation(order, -35);
                        }
                    }
                    else
                    {
                        data.ChapterTier--;
                        if (building != null) building.CurrentLevel = data.ChapterTier;
                        if (data.ChapterTier < 3)
                            TransformChapterPatrolToErrant(settlement, data, order);

                        InformationManager.DisplayMessage(new InformationMessage(
                            BkoText.S("bko_msg_siege_devastate_downgraded", "[Knighthood Orders] The chapterhouse of {ORDER_NAME} in {SETTLEMENT_NAME} was badly damaged during the devastation: downgraded to Tier {TIER}.", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name), ("TIER", data.ChapterTier)),
                            Color.FromUint(0xFFFF8844)));

                        if (isPlayerAttacker)
                        {
                            ChangeOrderRelation(order, -20);
                        }
                    }
                    break;
                }

                case SiegeAftermathAction.SiegeAftermath.Pillage:
                {
                    if (data.ChapterTier >= 3)
                    {
                        data.ChapterTier = 2;
                        if (building != null) building.CurrentLevel = 2;
                        TransformChapterPatrolToErrant(settlement, data, order);

                        InformationManager.DisplayMessage(new InformationMessage(
                            BkoText.S("bko_msg_siege_pillage_downgraded", "[Knighthood Orders] The chapterhouse of {ORDER_NAME} in {SETTLEMENT_NAME} was plundered during the sack: downgraded to Tier 2.", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name)),
                            Color.FromUint(0xFFFFAA44)));

                        if (isPlayerAttacker)
                        {
                            ChangeOrderRelation(order, -12);
                        }
                    }
                    else
                    {
                        InformationManager.DisplayMessage(new InformationMessage(
                            BkoText.S("bko_msg_siege_pillage_armory", "[Knighthood Orders] The Chapterhouse armory of {ORDER_NAME} in {SETTLEMENT_NAME} was plundered during the sack.", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name)),
                            Color.FromUint(0xFFFFAA44)));

                        if (isPlayerAttacker)
                        {
                            ChangeOrderRelation(order, -8);
                        }
                    }
                    break;
                }

                case SiegeAftermathAction.SiegeAftermath.ShowMercy:
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        BkoText.S("bko_msg_siege_mercy_spared", "[Knighthood Orders] The conquerors spared the chapterhouse of {ORDER_NAME} in {SETTLEMENT_NAME}.", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name)),
                        Color.FromUint(0xFF33CC33)));

                    if (isPlayerAttacker)
                    {
                        ChangeOrderRelation(order, 10);
                    }
                    break;
                }
            }
        }

        private static string GetOrderBattleKey(MapEvent? mapEvent, PartyBase? attackerOverride = null, PartyBase? defenderOverride = null)
        {
            if (mapEvent == null) return string.Empty;
            if (!string.IsNullOrEmpty(mapEvent.StringId)) return mapEvent.StringId;

            PartyBase? attacker = attackerOverride ?? mapEvent.AttackerSide?.LeaderParty;
            PartyBase? defender = defenderOverride ?? mapEvent.DefenderSide?.LeaderParty;
            string attackerId = attacker?.MobileParty?.StringId ?? attacker?.Id ?? string.Empty;
            string defenderId = defender?.MobileParty?.StringId ?? defender?.Id ?? string.Empty;
            if (string.IsNullOrEmpty(attackerId) || string.IsNullOrEmpty(defenderId)) return string.Empty;
            return $"{attackerId}|{defenderId}";
        }

        private void OnMapEventStarted(MapEvent mapEvent, PartyBase attackerParty, PartyBase defenderParty)
        {
            string battleKey = GetOrderBattleKey(mapEvent, attackerParty, defenderParty);
            if (mapEvent == null || string.IsNullOrEmpty(battleKey)) return;

            MobileParty? attacker = attackerParty?.MobileParty;
            MobileParty? defender = defenderParty?.MobileParty;
            if (!IsRoamingOrderParty(attacker, out var attackerOrder) || attackerOrder == null ||
                !IsRoamingOrderParty(defender, out var defenderOrder) || defenderOrder == null ||
                attackerOrder.Id == defenderOrder.Id || !AreOrdersRivals(attackerOrder, defenderOrder))
            {
                return;
            }

            string attackerPartyId = attacker?.StringId ?? string.Empty;
            string defenderPartyId = defender?.StringId ?? string.Empty;
            _orderBattleContexts[battleKey] = string.Join("\u001f",
                attackerOrder.Id, defenderOrder.Id, attackerPartyId, defenderPartyId);
            CampaignDiagnosticsLogger.Log("order_battle_origin", new
            {
                battle_id = battleKey,
                attacker_order_id = attackerOrder.Id,
                defender_order_id = defenderOrder.Id,
                attacker_party_id = attackerPartyId,
                defender_party_id = defenderPartyId,
                eligible = true
            });
        }

        private void OnPlayerBattleEnd(MapEvent mapEvent)
        {
            if (mapEvent == null || Hero.MainHero == null) return;
            string battleKey = GetOrderBattleKey(mapEvent);
            if (!string.IsNullOrEmpty(battleKey) && _orderBattleContexts.TryGetValue(battleKey, out string? context))
            {
                // Consume before changing relations so repeated callbacks cannot duplicate rewards.
                _orderBattleContexts.Remove(battleKey);
                string[] fields = context.Split('\u001f');
                if (fields.Length != 4 ||
                    (mapEvent.PlayerSide != BattleSideEnum.Attacker && mapEvent.PlayerSide != BattleSideEnum.Defender))
                {
                    CampaignDiagnosticsLogger.Log("order_battle_relation_skipped", new
                    {
                        battle_id = battleKey,
                        reason = "invalid_player_battle_side"
                    });
                    return;
                }

                var playerSideParties = mapEvent.PartiesOnSide(mapEvent.PlayerSide);
                if (playerSideParties == null ||
                    !playerSideParties.Any(party => party.Party?.MobileParty == MobileParty.MainParty))
                {
                    CampaignDiagnosticsLogger.Log("order_battle_relation_skipped", new
                    {
                        battle_id = battleKey,
                        reason = "player_not_present_on_battle_side"
                    });
                    return;
                }

                KnighthoodOrder? attackerOrder = KnighthoodOrderManager.Instance.GetOrderById(fields[0]);
                KnighthoodOrder? defenderOrder = KnighthoodOrderManager.Instance.GetOrderById(fields[1]);
                if (attackerOrder == null || defenderOrder == null || !AreOrdersRivals(attackerOrder, defenderOrder))
                {
                    CampaignDiagnosticsLogger.Log("order_battle_relation_skipped", new
                    {
                        battle_id = battleKey,
                        attacker_order_id = fields[0],
                        defender_order_id = fields[1],
                        reason = "origin_order_unavailable_or_no_longer_rival"
                    });
                    return;
                }

                KnighthoodOrder helpedOrder = mapEvent.PlayerSide == BattleSideEnum.Attacker ? attackerOrder : defenderOrder;
                KnighthoodOrder opposedOrder = mapEvent.PlayerSide == BattleSideEnum.Attacker ? defenderOrder : attackerOrder;
                ChangeOrderRelation(helpedOrder, 3, false);
                ChangeOrderRelation(opposedOrder, -3, false);
                CampaignDiagnosticsLogger.Log("order_battle_relation_applied", new
                {
                    battle_id = battleKey,
                    attacker_order_id = attackerOrder.Id,
                    defender_order_id = defenderOrder.Id,
                    attacker_party_id = fields[2],
                    defender_party_id = fields[3],
                    player_side = mapEvent.PlayerSide.ToString(),
                    helped_order_id = helpedOrder.Id,
                    helped_delta = 3,
                    opposed_order_id = opposedOrder.Id,
                    opposed_delta = -3
                });
                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S("bko_msg_battle_intervention", "[Knighthood Orders] Your intervention aided {HELPED_ORDER} (+3 relation) and opposed {OPPOSED_ORDER} (-3 relation).", ("HELPED_ORDER", helpedOrder.Name), ("OPPOSED_ORDER", opposedOrder.Name)),
                    Color.FromUint(0xFFFFD700)));
                return;
            }

            CheckAndApplyAlliedOrderBattleVictory(mapEvent);
        }

        private void CheckAndApplyAlliedOrderBattleVictory(MapEvent mapEvent)
        {
            if (mapEvent == null || Hero.MainHero == null) return;
            if (mapEvent.BattleState != BattleState.AttackerVictory && mapEvent.BattleState != BattleState.DefenderVictory) return;
            if (mapEvent.WinningSide != mapEvent.PlayerSide) return;

            var playerSide = mapEvent.PlayerSide;
            if (playerSide != BattleSideEnum.Attacker && playerSide != BattleSideEnum.Defender) return;

            PartyBase? alliedLeaderParty = mapEvent.GetLeaderParty(playerSide);
            if (alliedLeaderParty == null || alliedLeaderParty == PartyBase.MainParty) return;

            MobileParty? leaderMobile = alliedLeaderParty.MobileParty;
            if (leaderMobile == null) return;

            KnighthoodOrder? order = null;
            if (IsRoamingOrderParty(leaderMobile, out var roamingOrder))
            {
                order = roamingOrder;
            }
            else if (IsChapterPatrol(leaderMobile, out _, out _, out var patrolOrder))
            {
                order = patrolOrder;
            }

            if (order == null) return;

            var playerSideParties = mapEvent.PartiesOnSide(playerSide);
            var playerParty = playerSideParties?.FirstOrDefault(p => p.Party == PartyBase.MainParty);
            if (playerParty == null || playerParty.ContributionToBattle <= 0) return;

            ChangeOrderRelation(order, 2);

            CampaignDiagnosticsLogger.Log("order_battle_allied_victory", new
            {
                battle_id = GetOrderBattleKey(mapEvent),
                order_id = order.Id,
                allied_party_id = leaderMobile.StringId,
                player_contribution = playerParty.ContributionToBattle,
                relation_delta = 2
            });

            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S("bko_msg_battle_helped_order", "[Knighthood Orders] Aiding the warriors of {ORDER_NAME} in battle has earned you their gratitude (+2 relation).", ("ORDER_NAME", order.Name)),
                Color.FromUint(0xFFFFD700)));
        }

        private void OnMapEventEnded(MapEvent mapEvent)
        {
            // Prima dell'early-exit: le battaglie normali non hanno un battleKey di rivalità.
            CustomOrderTrainingService.FlushBattlePoolXpSummary(_customOrder, mapEvent);

            string battleKey = GetOrderBattleKey(mapEvent);
            if (string.IsNullOrEmpty(battleKey)) return;
            _orderBattleContexts.Remove(battleKey);
        }

        public bool CanPlayerChooseOrderBattleSide(MapEvent mapEvent, BattleSideEnum side)
        {
            if (mapEvent == null || mapEvent.IsFinalized ||
                (side != BattleSideEnum.Attacker && side != BattleSideEnum.Defender))
            {
                return false;
            }

            string battleKey = GetOrderBattleKey(mapEvent);
            if (string.IsNullOrEmpty(battleKey)) return false;

            if (!_orderBattleContexts.TryGetValue(battleKey, out string? context))
            {
                // Fallback for ongoing rival errant clashes (e.g., started before reload or key migration).
                MobileParty? atkLeader = mapEvent.AttackerSide?.LeaderParty?.MobileParty;
                MobileParty? defLeader = mapEvent.DefenderSide?.LeaderParty?.MobileParty;
                if (!IsRoamingOrderParty(atkLeader, out var atkOrder) || atkOrder == null ||
                    !IsRoamingOrderParty(defLeader, out var defOrder) || defOrder == null ||
                    atkOrder.Id == defOrder.Id || !AreOrdersRivals(atkOrder, defOrder))
                {
                    return false;
                }

                context = string.Join("\u001f", atkOrder.Id, defOrder.Id, atkLeader!.StringId, defLeader!.StringId);
                _orderBattleContexts[battleKey] = context;
            }

            string[] fields = context.Split('\u001f');
            if (fields.Length != 4) return false;

            MapEventSide? attackerSide = mapEvent.AttackerSide;
            MapEventSide? defenderSide = mapEvent.DefenderSide;
            if (attackerSide == null || defenderSide == null) return false;

            MapEventParty? originAttacker = attackerSide.Parties.FirstOrDefault(party =>
                party.Party?.MobileParty?.StringId == fields[2]);
            MapEventParty? originDefender = defenderSide.Parties.FirstOrDefault(party =>
                party.Party?.MobileParty?.StringId == fields[3]);
            if (originAttacker?.Party == null || originDefender?.Party == null ||
                !originAttacker.Party.IsActive || !originDefender.Party.IsActive)
            {
                return false;
            }

            // Preserve Bannerlord's inactive-party guard and avoid bypassing diplomatic checks
            // in mixed encounters that include lords or unrelated factions.
            IFaction attackerFaction = originAttacker.Party.MapFaction;
            IFaction defenderFaction = originDefender.Party.MapFaction;
            if (attackerFaction == null || defenderFaction == null || attackerFaction == defenderFaction ||
                attackerSide.Parties.Any(party => !party.Party.IsActive || party.Party.MapFaction != attackerFaction) ||
                defenderSide.Parties.Any(party => !party.Party.IsActive || party.Party.MapFaction != defenderFaction))
            {
                return false;
            }

            KnighthoodOrder? attackerOrder = KnighthoodOrderManager.Instance.GetOrderById(fields[0]);
            KnighthoodOrder? defenderOrder = KnighthoodOrderManager.Instance.GetOrderById(fields[1]);
            return attackerOrder != null && defenderOrder != null && AreOrdersRivals(attackerOrder, defenderOrder);
        }

        private void ProcessSiegeDefenseBuffs(Settlement settlement, SettlementChapterData data, KnighthoodOrder order)
        {
            if (settlement?.Town == null || data == null || order == null) return;
            if (!settlement.IsUnderSiege) return;

            // Rifornimento viveri di emergenza dalla commenda
            if (settlement.Town.FoodStocks < 25f)
            {
                settlement.Town.FoodStocks += 5f;
            }

            // Mantenimento morale della guarnigione
            if (settlement.Town.GarrisonParty != null && settlement.Town.GarrisonParty.Morale < 80f)
            {
                settlement.Town.GarrisonParty.RecentEventsMorale += 2f;
            }

            if (settlement == Settlement.CurrentSettlement && Hero.MainHero?.CurrentSettlement == settlement)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S("bko_msg_siege_defense_buff", "[Knighthood Orders] The chapter of {ORDER_NAME} distributes emergency rations to the defenders on the walls.", ("ORDER_NAME", order.Name)),
                    Color.FromUint(0xFF33CC33)));
            }
        }

        public (string mountId, string harnessId) GetOrderMountAndHarness(KnighthoodOrder order)
        {
            if (order == null) return ("t3_vlandia_horse", "chain_barding");
            return order.CultureId switch
            {
                "Culture.battania" or "battania" => ("t3_battania_horse", "battania_horse_harness_halfscaled"),
                "Culture.sturgia" or "sturgia" => ("t3_sturgia_horse", "chain_horse_harness"),
                "Culture.nord" or "nord" => ("t3_sturgia_horse", "chain_horse_harness"),
                "Culture.empire" or "empire" => ("t3_empire_horse", "imperial_scale_barding"),
                "Culture.aserai" or "aserai" => ("t3_aserai_horse", "desert_cloth_harness"),
                "Culture.khuzait" or "khuzait" => ("t3_khuzait_horse", "steppe_half_barding"),
                _ => ("t3_vlandia_horse", "chain_barding")
            };
        }

        public MobileParty? SpawnExiledKnightsCompany(Settlement settlement, KnighthoodOrder order)
        {
            if (settlement == null || order == null) return null;
            return TransformChapterPatrolToErrant(settlement, GetChapterData(settlement), order);
        }

        private MobileParty? TransformChapterPatrolToErrant(Settlement settlement, SettlementChapterData? data, KnighthoodOrder order)
        {
            if (data == null || string.IsNullOrEmpty(data.ActivePatrolPartyId)) return null;
            if (order.IsCustomPlayerOrder)
            {
                DisbandCustomOrderChapterPatrol(data);
                return null;
            }

            MobileParty? patrolParty = Campaign.Current.CampaignObjectManager.Find<MobileParty>(data.ActivePatrolPartyId);
            if (patrolParty == null || !patrolParty.IsActive || patrolParty.MemberRoster.TotalManCount <= 0)
            {
                data.ActivePatrolPartyId = null;
                data.PatrolState = ChapterPatrolState.Inactive;
                return null;
            }

            data.ActivePatrolPartyId = null;
            data.PatrolState = ChapterPatrolState.Inactive;
            data.RespondingToPartyId = null;
            data.NextPatrolChapterVisitTime = CampaignTime.Zero;
            data.NextPatrolSpawnTime = CampaignTime.Zero;
            data.PatrolBulwarkReplacementProgress = 0f;
            data.PatrolKnightReplacementProgress = 0f;

            if (patrolParty.MapEvent != null)
            {
                _pendingErrantPartyOrders[patrolParty.StringId] = order.Id;
                CampaignDiagnosticsLogger.Log("patrol_errant_transformation_deferred", new
                {
                    settlement = settlement.StringId,
                    order = order.Id,
                    party = patrolParty.StringId
                });
                return patrolParty;
            }

            CompleteErrantTransformation(patrolParty, settlement, order);
            return patrolParty;
        }

        private void CompleteErrantTransformation(MobileParty party, Settlement settlement, KnighthoodOrder order)
        {
            if (!_roamingPartiesByOrder.TryGetValue(order.Id, out var errantPartyIds))
            {
                errantPartyIds = new List<string>();
                _roamingPartiesByOrder[order.Id] = errantPartyIds;
            }
            if (!EnsureErrantFaction(party, settlement, order)) return;
            if (!(party.PartyComponent is ErrantOrderPartyComponent))
            {
                var (mountId, harnessId) = GetOrderMountAndHarness(order);
                ErrantOrderPartyComponent.ConvertExistingParty(
                    party,
                    party.HomeSettlement ?? settlement,
                    party.Name,
                    mountId,
                    harnessId,
                    customPartyBaseSpeed: 4.6f);
            }
            TextObject errantName = new TextObject("{=bko_roaming_name}{ORDER_NAME} Errant Company");
            errantName.SetTextVariable("ORDER_NAME", order.Name);
            party.Party.SetCustomName(errantName);
            OrderBannerService.ApplyToParty(order, party, "transformation");
            if (!errantPartyIds.Contains(party.StringId)) errantPartyIds.Add(party.StringId);

            party.Aggressiveness = 0.8f;
            party.ShouldJoinPlayerBattles = false;
            party.Party.SetVisualAsDirty();
            PickNextRoamingDestination(party, order);
            _pendingErrantPartyOrders.Remove(party.StringId);

            CampaignDiagnosticsLogger.Log("patrol_transformed_to_errant", new
            {
                settlement = settlement.StringId,
                order = order.Id,
                party = party.StringId,
                men = party.MemberRoster.TotalManCount,
                wounded = party.MemberRoster.TotalWounded
            });
        }

        private void ProcessPendingErrantTransformation(MobileParty party)
        {
            if (party == null || !party.IsActive || party.MapEvent != null ||
                !_pendingErrantPartyOrders.TryGetValue(party.StringId, out string? orderId)) return;

            var order = KnighthoodOrderManager.Instance.GetOrderById(orderId);
            Settlement? settlement = party.HomeSettlement ?? party.CurrentSettlement ?? party.TargetSettlement;
            if (order == null || settlement == null) return;

            CompleteErrantTransformation(party, settlement, order);
        }

        private static void TransferChapterPatrolToOwner(MobileParty party, Settlement settlement, KnighthoodOrder order)
        {
            if (settlement.OwnerClan == null || party.ActualClan == settlement.OwnerClan) return;
            party.ActualClan = settlement.OwnerClan;
            party.Party.SetVisualAsDirty();
            CampaignDiagnosticsLogger.Log("patrol_transferred_with_chapter", new
            {
                settlement = settlement.StringId,
                order = order.Id,
                party = party.StringId,
                new_owner_clan = settlement.OwnerClan.StringId
            });
        }

        private bool EnsureErrantFaction(MobileParty party, Settlement settlement, KnighthoodOrder order)
        {
            Clan? errantClan = EnsureOrderOrganization(order);
            if (errantClan == null || errantClan.Leader == null || !errantClan.Leader.IsAlive)
            {
                CampaignDiagnosticsLogger.Log("errant_affiliation_failed", new
                {
                    order = order.Id,
                    party = party.StringId,
                    settlement = settlement.StringId,
                    reason = "order_organization_unavailable"
                });
                return false;
            }

            Clan? previousClan = party.ActualClan;
            Hero? previousOwner = party.Owner;
            party.ActualClan = errantClan;
            if (previousClan != errantClan) party.Party.SetVisualAsDirty();
            EnsureErrantDiplomacy(order, errantClan);
            if (previousClan != errantClan)
            {
                CampaignDiagnosticsLogger.Log("errant_affiliation_changed", new
                {
                    order = order.Id,
                    party = party.StringId,
                    clan_before = previousClan?.StringId,
                    clan_after = errantClan.StringId,
                    owner_before = previousOwner?.StringId,
                    owner_after = party.Owner?.StringId,
                    leader_hero = party.LeaderHero?.StringId,
                    roster_total = party.MemberRoster.TotalManCount
                });
            }
            return true;
        }

        private void EnsureErrantDiplomacy(KnighthoodOrder order, Clan errantClan)
        {
            foreach (Clan banditClan in Clan.All)
            {
                if (!banditClan.IsBanditFaction || banditClan.Kingdom != null || banditClan == errantClan) continue;
                if (!errantClan.IsAtWarWith(banditClan))
                    DeclareWarAction.ApplyByDefault(errantClan, banditClan);
                CampaignDiagnosticsLogger.Log("organization_stance_checked", new
                {
                    order = order.Id,
                    faction = banditClan.StringId,
                    at_war = errantClan.IsAtWarWith(banditClan),
                    expected = "hostile",
                    reason = "bandit_or_deserter_faction"
                });
            }

            if (KnighthoodOrderSettings.Instance?.InterOrderHostility == true)
            {
                foreach (KnighthoodOrder rivalOrder in KnighthoodOrderManager.Instance.Orders)
                {
                    if (rivalOrder.Id == order.Id || !AreOrdersRivals(order, rivalOrder)) continue;
                    Clan? rivalClan = GetOrderOrganizationClan(rivalOrder);
                    if (rivalClan == null || rivalClan == errantClan) continue;
                    if (!errantClan.IsAtWarWith(rivalClan))
                        DeclareWarAction.ApplyByDefault(errantClan, rivalClan);
                    CampaignDiagnosticsLogger.Log("organization_stance_checked", new
                    {
                        order = order.Id,
                        rival_order = rivalOrder.Id,
                        faction = rivalClan.StringId,
                        at_war = errantClan.IsAtWarWith(rivalClan),
                        expected = "hostile",
                        reason = "configured_order_rivalry"
                    });
                }
            }
        }

        private static bool AreOrdersRivals(KnighthoodOrder order, KnighthoodOrder otherOrder)
        {
            return order.RivalOrderIds.Contains(otherOrder.Id) || otherOrder.RivalOrderIds.Contains(order.Id);
        }

        private void EnsureAllRoamingPartiesAreErrants()
        {
            foreach (var orderParties in _roamingPartiesByOrder.ToList())
            {
                var order = KnighthoodOrderManager.Instance.GetOrderById(orderParties.Key);
                if (order == null) continue;

                foreach (string partyId in orderParties.Value.ToList())
                {
                    MobileParty? party = Campaign.Current.CampaignObjectManager.Find<MobileParty>(partyId);
                    Settlement? home = party?.HomeSettlement ?? party?.CurrentSettlement;
                    if (party == null || !party.IsActive || home == null) continue;
                    EnsureErrantFaction(party, home, order);
                }
            }
        }

        private void ReapplyRegisteredOrderBanners()
        {
            foreach (KnighthoodOrder order in KnighthoodOrderManager.Instance.Orders)
            {
                if (string.IsNullOrWhiteSpace(order.BannerCode)) continue;

                Clan? organization = GetOrderOrganizationClan(order);
                if (organization != null)
                    OrderBannerService.ApplyToOrganization(order, organization, "session_load");

                if (_roamingPartiesByOrder.TryGetValue(order.Id, out List<string>? errantPartyIds))
                {
                    foreach (string partyId in errantPartyIds)
                    {
                        MobileParty? party = Campaign.Current?.CampaignObjectManager.Find<MobileParty>(partyId);
                        if (party != null && party.IsActive)
                            OrderBannerService.ApplyToParty(order, party, "session_load");
                    }
                }

                foreach (var chapter in _chapters)
                {
                    if (chapter.Value == null || string.IsNullOrEmpty(chapter.Value.ActivePatrolPartyId)) continue;
                    Settlement? settlement = Settlement.Find(chapter.Key);
                    if (settlement == null || GetChapterOrder(settlement)?.Id != order.Id) continue;

                    MobileParty? party = Campaign.Current?.CampaignObjectManager.Find<MobileParty>(chapter.Value.ActivePatrolPartyId);
                    if (party != null && party.IsActive)
                        OrderBannerService.ApplyToParty(order, party, "session_load");
                }
            }
        }

        public Hero? GetOrCreatePreceptor(Settlement settlement, KnighthoodOrder order)
        {
            var data = GetChapterData(settlement);
            if (data == null) return null;

            if (data.PreceptorHero != null && data.PreceptorHero.IsAlive)
            {
                SanitizePreceptorHero(data.PreceptorHero, settlement);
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
                // Keep chapter Preceptors clanless (like vanilla Occupation.Special heroes such as Istiana/Arzagos).
                // Assigning settlement.OwnerClan adds the Preceptor to Clan.AliveLords/Clan.Heroes (including Clan.PlayerClan).
                Hero preceptor = HeroCreator.CreateSpecialHero(template, settlement, null, null, 42);
                preceptor.SetName(template.Name, template.Name);
                SyncPreceptorCivilianEquipment(preceptor);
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

        private void SanitizeAllChapterPreceptors()
        {
            int sanitizedActive = 0;
            int retiredOrphans = 0;

            var knownPreceptors = new HashSet<Hero>();
            foreach (var kvp in _chapters)
            {
                Hero? preceptor = kvp.Value?.PreceptorHero;
                if (preceptor == null || !preceptor.IsAlive) continue;

                knownPreceptors.Add(preceptor);
                Settlement? settlement = Settlement.Find(kvp.Key);
                if (SanitizePreceptorHero(preceptor, settlement))
                {
                    sanitizedActive++;
                }
            }

            // Also clean up orphaned Preceptors left attached to player/AI clans in older saves (v1.0.0)
            // after a chapter was expelled, lost, or destroyed before RetireChapterPreceptor existed.
            var knownGrandmasters = new HashSet<Hero>();
            foreach (Hero gm in _orderGrandmasters.Values)
            {
                if (gm != null) knownGrandmasters.Add(gm);
            }

            var orgClans = new HashSet<Clan>();
            foreach (Clan orgClan in _orderOrganizationClans.Values)
            {
                if (orgClan == null) continue;
                orgClans.Add(orgClan);
                if (orgClan.Leader != null) knownGrandmasters.Add(orgClan.Leader);
            }

            foreach (Clan clan in Clan.All)
            {
                if (clan?.StringId != null && clan.StringId.StartsWith("bko_order_org_", StringComparison.OrdinalIgnoreCase))
                {
                    orgClans.Add(clan);
                    if (clan.Leader != null) knownGrandmasters.Add(clan.Leader);
                }
            }

            var preceptorTemplateIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "steel_lily_preceptor",
                CustomOrderConstants.PreceptorTroopId
            };
            foreach (KnighthoodOrder order in KnighthoodOrderManager.Instance.Orders)
            {
                if (!string.IsNullOrEmpty(order.PreceptorId))
                {
                    preceptorTemplateIds.Add(order.PreceptorId);
                }
            }

            foreach (Hero hero in Hero.AllAliveHeroes.ToList())
            {
                if (hero == null || !hero.IsAlive || !hero.IsSpecial) continue;
                if (knownPreceptors.Contains(hero) || knownGrandmasters.Contains(hero)) continue;
                if (hero.Clan != null && (orgClans.Contains(hero.Clan) || hero.Clan.Leader == hero)) continue;

                string? templateId = hero.Template?.StringId;
                if (string.IsNullOrEmpty(templateId) || !preceptorTemplateIds.Contains(templateId!)) continue;

                if (hero.Clan != null || hero.CompanionOf != null || hero.GovernorOf != null || hero.PartyBelongedTo != null)
                {
                    RetireChapterPreceptor(hero);
                    retiredOrphans++;
                }
            }

            if (sanitizedActive > 0 || retiredOrphans > 0)
            {
                CampaignDiagnosticsLogger.Log("preceptors_sanitized", new
                {
                    sanitized_active = sanitizedActive,
                    retired_orphans = retiredOrphans
                });
                Debug.Print($"[BKO] Sanitizzati precettori all'avvio: {sanitizedActive} attivi sganciati dal clan, {retiredOrphans} orfani ritirati.");
            }
        }

        private bool SanitizePreceptorHero(Hero preceptor, Settlement? settlement)
        {
            if (preceptor == null || !preceptor.IsAlive) return false;

            bool modified = false;
            if (preceptor.GovernorOf != null)
            {
                ChangeGovernorAction.RemoveGovernorOf(preceptor);
                modified = true;
            }

            if (preceptor.PartyBelongedTo != null)
            {
                MobileParty party = preceptor.PartyBelongedTo;
                if (party.LeaderHero == preceptor)
                {
                    DestroyPartyAction.Apply(null, party);
                }
                else if (party.MemberRoster.Contains(preceptor.CharacterObject))
                {
                    party.MemberRoster.RemoveTroop(preceptor.CharacterObject);
                }
                modified = true;
            }

            if (preceptor.IsPrisoner)
            {
                EndCaptivityAction.ApplyByEscape(preceptor);
                modified = true;
            }

            if (preceptor.CompanionOf != null)
            {
                preceptor.CompanionOf = null;
                modified = true;
            }

            if (preceptor.Clan != null)
            {
                preceptor.Clan = null;
                modified = true;
            }

            if (preceptor.HeroState != Hero.CharacterStates.Active)
            {
                preceptor.ChangeState(Hero.CharacterStates.Active);
                modified = true;
            }

            if (settlement != null && preceptor.CurrentSettlement != settlement)
            {
                EnterSettlementAction.ApplyForCharacterOnly(preceptor, settlement);
                modified = true;
            }

            SyncPreceptorCivilianEquipment(preceptor);
            return modified;
        }

        private void RetireChapterPreceptor(Hero? preceptor)
        {
            if (preceptor == null || !preceptor.IsAlive) return;

            if (preceptor.GovernorOf != null)
            {
                ChangeGovernorAction.RemoveGovernorOf(preceptor);
            }

            if (preceptor.PartyBelongedTo != null)
            {
                MobileParty party = preceptor.PartyBelongedTo;
                if (party.LeaderHero == preceptor)
                {
                    DestroyPartyAction.Apply(null, party);
                }
                else if (party.MemberRoster.Contains(preceptor.CharacterObject))
                {
                    party.MemberRoster.RemoveTroop(preceptor.CharacterObject);
                }
            }

            if (preceptor.CompanionOf != null)
            {
                preceptor.CompanionOf = null;
            }

            if (preceptor.Clan != null)
            {
                preceptor.Clan = null;
            }

            if (!IsActiveQuestGiver(preceptor))
            {
                DisableHeroAction.Apply(preceptor);
            }
        }

        private static bool IsActiveQuestGiver(Hero hero)
        {
            var quests = Campaign.Current?.QuestManager?.Quests;
            if (quests == null) return false;
            return quests.Any(q => q != null && q.IsOngoing && q.QuestGiver == hero);
        }

        private static void SyncPreceptorCivilianEquipment(Hero preceptor)
        {
            if (preceptor == null || !preceptor.IsAlive) return;
            Equipment? battle = preceptor.BattleEquipment;
            Equipment? civilian = preceptor.CivilianEquipment;
            if (battle == null || civilian == null) return;
            if (Campaign.Current != null && (battle == Campaign.Current.DeadBattleEquipment || civilian == Campaign.Current.DeadCivilianEquipment))
                return;

            // Mirror order armor slots into CivilianEquipment so the Preceptor wears order regalia
            // in the Keep overlay and Lord's Hall (where vanilla spawns clanless Special heroes with civilian gear).
            for (int i = (int)EquipmentIndex.WeaponItemBeginSlot; i < (int)EquipmentIndex.NumAllWeaponSlots; i++)
            {
                civilian[i] = default;
            }
            for (int i = (int)EquipmentIndex.NumAllWeaponSlots; i < (int)EquipmentIndex.ArmorItemEndSlot; i++)
            {
                civilian[i] = battle[i];
            }
            civilian[EquipmentIndex.ArmorItemEndSlot] = default;
            civilian[EquipmentIndex.HorseHarness] = default;
        }

        public static int GetMaxKnightsForTier(int tier)
        {
            var settings = KnighthoodOrderSettings.Instance;
            return tier switch
            {
                1 => 0,
                2 => settings?.Tier2KnightGarrisonCap ?? 15,
                _ => settings?.Tier3KnightGarrisonCap ?? 20
            };
        }

        public static int GetMaxBulwarksForTier(int tier)
        {
            var settings = KnighthoodOrderSettings.Instance;
            return tier switch
            {
                1 => settings?.Tier1BulwarkGarrisonCap ?? 15,
                2 => settings?.Tier2BulwarkGarrisonCap ?? 22,
                _ => settings?.Tier3BulwarkGarrisonCap ?? 30
            };
        }

        private static int GetBulwarksPerWeekForTier(int tier)
        {
            var settings = KnighthoodOrderSettings.Instance;
            return tier switch
            {
                1 => settings?.Tier1BulwarksPerWeek ?? 3,
                2 => settings?.Tier2BulwarksPerWeek ?? 4,
                _ => settings?.Tier3BulwarksPerWeek ?? 5
            };
        }

        private static int GetKnightsPerWeekForTier(int tier)
        {
            var settings = KnighthoodOrderSettings.Instance;
            return tier switch
            {
                1 => 0,
                2 => settings?.Tier2KnightsPerWeek ?? 2,
                _ => settings?.Tier3KnightsPerWeek ?? 3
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

        public int GetPlayerOrderRank(string orderId)
        {
            return GetPlayerProgressionRank(orderId);
        }

        public string GetRankTitle(int rank)
        {
            return rank switch
            {
                0 => BkoText.S("bko_rank_0", "Outsider"),
                1 => BkoText.S("bko_rank_1", "Novice"),
                2 => BkoText.S("bko_rank_2", "Lay Brother"),
                3 => BkoText.S("bko_rank_3", "Knight Brother"),
                4 => BkoText.S("bko_rank_4", "Knight Commander"),
                5 => BkoText.S("bko_rank_5", "High Paladin"),
                _ => BkoText.S("bko_rank_0", "Outsider")
            };
        }

        public static int GetRequiredRankForSlot(int slotIndex)
        {
            return slotIndex switch
            {
                0 => 2,
                1 => 2,
                2 => 2,
                3 => 3,
                4 => 4,
                5 => 5,
                _ => 2
            };
        }

        public static int GetMaxKnightsQuota(int rank)
        {
            if (rank < 3) return 0;
            if (rank == 3) return 2;
            if (rank == 4) return 5;
            return 8;
        }

        public static int GetMaxBulwarksQuota(int rank)
        {
            if (rank < 2) return 0;
            if (rank == 2) return 4;
            if (rank == 3) return 8;
            if (rank == 4) return 12;
            return 16;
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
            int rank = GetPlayerProgressionRank(orderId);
            int max = GetMaxKnightsQuota(rank);
            int used = _orderRequisitionQuotaKnights.TryGetValue(orderId, out int val) ? val : 0;
            return Math.Max(0, max - used);
        }

        public int GetRemainingBulwarksQuota(string orderId)
        {
            CheckAndResetSeasonalQuota(orderId);
            int rank = GetPlayerProgressionRank(orderId);
            int max = GetMaxBulwarksQuota(rank);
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

        #endregion

        #region Settlement & Daily Processing (Training Queue & Passive Garrison Replenishment)

        private void OnSettlementEntered(MobileParty mobileParty, Settlement settlement, Hero hero)
        {
            if (mobileParty == null || settlement == null) return;

            if (mobileParty == MobileParty.MainParty && HasChapter(settlement))
            {
                var order = GetChapterOrder(settlement);
                if (order != null)
                {
                    GetOrCreatePreceptor(settlement, order);
                }
                return;
            }

            TryRecruitOrderTroopsForPatronLord(mobileParty, settlement);
        }

        private void OnDailyTickSettlement(Settlement settlement)
        {
            if (settlement == null || (!settlement.IsTown && !settlement.IsCastle)) return;

            CampaignDiagnosticsLogger.Configure(KnighthoodOrderSettings.Instance?.EnableDebugLogging == true);

            // 0. Valutazione decisionale periodica dei Lord IA per fondare capitoli
            ProcessAiChapterEvaluation(settlement);

            var data = GetChapterData(settlement);
            if (data == null) return;

            // Se il capitolo è in cantiere (Tier 0), processa l'avanzamento dei lavori giornaliero
            if (data.ChapterTier == 0)
            {
                ProcessChapterUnderConstruction(settlement, data);
                return;
            }

            if (data.ChapterTier < 1) return;

            var order = KnighthoodOrderManager.Instance.GetOrderById(data.OrderId);
            if (order == null) return;

            // Replenish every 7 real campaign days regardless of GameAccelerationMode (Fast Mode uses 3-day calendar weeks).
            int currentCampaignDay = (int)Math.Floor(CampaignTime.Now.ToDays);
            bool isWeeklyReplenishmentDue = data.LastPassiveGarrisonReplenishmentDay < 0
                ? currentCampaignDay % 7 == 0
                : (currentCampaignDay - data.LastPassiveGarrisonReplenishmentDay) >= 7;
            if (isWeeklyReplenishmentDue)
            {
                ProcessPassiveGarrisonReplenishment(settlement, data, order);
                data.LastPassiveGarrisonReplenishmentDay = currentCampaignDay;
            }

            // 2b. Reclutamento Volontari del Capitolo (fill giornaliero 25% per gli slot vuoti)
            ProcessChapterRecruitmentVolunteers(settlement, data, order);

            // 3. Effetti Passivi sul Feudo (Security, Food, Garrison XP):
            // Gestiti NATIVAMENTE dal BuildingType (BuildingEffectEnum) dell'edificio
            // e spiegati nei tooltip di gioco di Bannerlord!

            // 4. Pattuglie dell'Ordine su Mappa (Sbloccate al Tier 3)
            if (data.ChapterTier >= 3 && order.Patrol != null && order.Patrol.Enabled && KnighthoodOrderSettings.Instance?.EnableChapterPatrols == true)
            {
                CheckAndSpawnChapterPatrol(settlement, data, order);
            }

            // 5. Difesa d'Assedio Attiva: razioni di emergenza e morale della guarnigione
            if (settlement.IsUnderSiege)
            {
                ProcessSiegeDefenseBuffs(settlement, data, order);
            }
        }

        private void ProcessChapterUnderConstruction(Settlement settlement, SettlementChapterData data)
        {
            if (settlement?.Town == null || data == null || data.ChapterTier > 0) return;

            var order = KnighthoodOrderManager.Instance.GetOrderById(data.OrderId);
            if (order == null) return;

            var bld = KnighthoodBuildingManager.Instance.GetChapterBuilding(settlement);
            if (bld == null)
            {
                bld = KnighthoodBuildingManager.Instance.AddChapterBuildingToSettlement(settlement, order, 0);
            }

            if (bld == null) return;

            // Se l'edificio ha già raggiunto livello 1 o superiore (già completato o retroattivo)
            if (bld.CurrentLevel >= 1)
            {
                data.ChapterTier = bld.CurrentLevel;
                GetOrCreatePreceptor(settlement, order);
                return;
            }

            // Assicura che il progetto nativo sia ancora presente in coda senza modificarne priorità o progressi.
            bool wasInQueue = settlement.Town.BuildingsInProgress != null && settlement.Town.BuildingsInProgress.Contains(bld);
            if (settlement.Town.BuildingsInProgress != null && !wasInQueue)
            {
                settlement.Town.BuildingsInProgress.Enqueue(bld);
            }

            int queuePosition = 0;
            var buildingsInProgress = settlement.Town.BuildingsInProgress;
            bool isInQueue = buildingsInProgress != null && buildingsInProgress.Contains(bld);
            if (isInQueue && buildingsInProgress != null)
            {
                foreach (var queuedBuilding in buildingsInProgress)
                {
                    if (queuedBuilding == bld) break;
                    queuePosition++;
                }
            }

            string constructionReason = settlement.IsUnderSiege
                ? "under_siege"
                : !isInQueue
                    ? "not_in_queue"
                    : queuePosition > 0
                        ? "waiting_in_queue"
                        : settlement.Town.Construction <= 0f
                            ? "native_production_zero"
                            : "native_progress_available";
            float targetCost = bld.GetConstructionCost();
            if (targetCost <= 0) targetCost = 600f;

            CampaignDiagnosticsLogger.Log("construction_daily", new
            {
                settlement_id = settlement.StringId,
                order_id = order.Id,
                chapter_tier = data.ChapterTier,
                building_id = bld.BuildingType.StringId,
                queue_position = queuePosition,
                reason = constructionReason,
                loyalty = settlement.Town.Loyalty,
                low_loyalty_production_cap = settlement.Town.Loyalty <= 25f,
                under_siege = settlement.IsUnderSiege,
                native_production = settlement.Town.Construction,
                progress_before = bld.BuildingProgress,
                mod_added_progress = 0f,
                native_progress_if_selected = bld.BuildingProgress + settlement.Town.Construction,
                construction_cost = targetCost,
                building_was_queued = isInQueue,
                building_was_reinserted = !wasInQueue
            });
        }

        private void ProcessAiChapterEvaluation(Settlement settlement)
        {
            if (settlement == null || (!settlement.IsTown && !settlement.IsCastle)) return;
            if (settlement.OwnerClan == null || settlement.OwnerClan == Clan.PlayerClan) return;
            if (settlement.Town == null) return;

            var leader = settlement.OwnerClan.Leader;
            if (leader == null || !leader.IsAlive) return;

            // Throttle: evaluate each fief once every 7 real campaign days (independent of Fast Mode 3-day calendar weeks).
            int currentRealDayBucket = (int)(Math.Floor(CampaignTime.Now.ToDays) % 7);
            int settlementDayBucket = (int)((uint)settlement.StringId.GetHashCode() % 7);
            if (settlementDayBucket != currentRealDayBucket) return;

            var existingChapter = GetChapterData(settlement);
            if (existingChapter != null)
            {
                if (existingChapter.ChapterTier == 1 || existingChapter.ChapterTier == 2)
                {
                    TryEvaluateAiChapterUpgrade(settlement, existingChapter, leader);
                }
                return;
            }

            TryEvaluateAiChapterFounding(settlement, leader);
        }

        private void TryEvaluateAiChapterUpgrade(Settlement settlement, SettlementChapterData data, Hero leader)
        {
            if (KnighthoodOrderSettings.Instance?.EnableAiChapterUpgrades != true) return;
            if (settlement.Town == null || settlement.IsUnderSiege) return;

            Clan ownerClan = settlement.OwnerClan!;
            var bld = KnighthoodBuildingManager.Instance.GetChapterBuilding(settlement);
            if (bld == null || bld.CurrentLevel != data.ChapterTier || bld.CurrentLevel >= 3) return;

            var queue = settlement.Town.BuildingsInProgress;
            if (queue == null || queue.Contains(bld)) return;

            int targetTier = data.ChapterTier + 1;
            float upgradeChance;
            if (targetTier == 2)
            {
                if (settlement.Town.Loyalty < 50f || settlement.Town.Security < 55f ||
                    settlement.Town.Construction < 15f || leader.Gold < 100000)
                {
                    return;
                }
                upgradeChance = 0.12f;
            }
            else if (targetTier == 3)
            {
                bool isMajorClan = ownerClan.Tier >= 5 || ownerClan == ownerClan.Kingdom?.RulingClan;
                if (!isMajorClan || settlement.Town.Loyalty < 55f || settlement.Town.Security < 65f ||
                    settlement.Town.Construction < 20f || leader.Gold < 150000)
                {
                    return;
                }
                upgradeChance = 0.08f;
            }
            else
            {
                return;
            }

            if (MBRandom.RandomFloat > upgradeChance) return;

            queue.Enqueue(bld);
            if (!KnighthoodBuildingManager.Instance.PrioritizeChapterBuilding(settlement, bld)) return;

            CampaignDiagnosticsLogger.Log("ai_chapter_upgrade_queued", new
            {
                settlement_id = settlement.StringId,
                order_id = data.OrderId,
                owner_clan_id = ownerClan.StringId,
                from_tier = data.ChapterTier,
                target_tier = targetTier,
                loyalty = settlement.Town.Loyalty,
                security = settlement.Town.Security,
                construction = settlement.Town.Construction,
                leader_gold = leader.Gold
            });
        }

        private void TryEvaluateAiChapterFounding(Settlement settlement, Hero leader)
        {
            if (settlement.Town == null || settlement.IsUnderSiege) return;

            Clan ownerClan = settlement.OwnerClan!;
            var settings = KnighthoodOrderSettings.Instance;
            int densityCapPercent = MBMath.ClampInt(settings?.AiChapterDensityCapPercent ?? 25, 0, 100);
            if (densityCapPercent <= 0) return;

            if (!IsKingdomUnderAiChapterDensityCap(ownerClan.Kingdom, ownerClan, densityCapPercent)) return;

            // Player e IA condividono lo stesso limite per clan, basato sulle sedi attualmente possedute.
            if (!CanGrantChapterCard(ownerClan, settlement) || ownerClan.Tier < 4) return;
            if (CountChapterSitesOwnedBy(ownerClan) >= GetChapterCardLimitForClan(ownerClan)) return;
            if (HasClanChapterNeedingDepthFirst(ownerClan)) return;

            if (settlement.Town.Security < 60f || settlement.Town.Loyalty < 50f || settlement.Town.Construction < 12f) return;

            // Ordini idonei per la cultura dell'insediamento
            string cultureId = settlement.Culture?.StringId ?? ownerClan.Culture?.StringId ?? "";
            var eligibleOrders = KnighthoodOrderManager.Instance.GetOrdersByCulture(cultureId)
                .Where(o => !o.IsCustomPlayerOrder &&
                            IsOrderEligibleForChapter(o, settlement) &&
                            ownerClan.Tier >= o.Requirements.MinClanTier &&
                            settlement.Town.Security >= Math.Max(60f, o.Requirements.MinSettlementSecurity))
                .ToList();

            if (eligibleOrders.Count == 0) return;

            // Tratti di personalità del leader: lord d'onore o valore
            int honor = leader.GetTraitLevel(DefaultTraits.Honor);
            int valor = leader.GetTraitLevel(DefaultTraits.Valor);
            if (honor < 0 && valor < 0) return;

            var selectedOrder = eligibleOrders[MBRandom.RandomInt(eligibleOrders.Count)];

            float goldMult = settings?.FoundingGoldCostMultiplier ?? 1.0f;
            float infMult = settings?.FoundingInfluenceCostMultiplier ?? 1.0f;
            int reqGold = (int)(selectedOrder.Requirements.GoldCost * goldMult);
            int reqInf = (int)(selectedOrder.Requirements.InfluenceCost * infMult);

            if (leader.Gold < reqGold + 80000 || ownerClan.Influence < reqInf + 80) return;

            float foundingChance = settlement.IsTown ? 0.06f : 0.02f;
            if (MBRandom.RandomFloat > foundingChance) return;

            if (!GrantCharter(settlement, selectedOrder, prioritizeConstruction: true, goldCost: reqGold, influenceCost: reqInf)) return;

            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S("bko_msg_ai_charter_granted", "[Knighthood Orders] {LEADER_NAME} of clan {CLAN_NAME} has granted a charter to {ORDER_NAME} in {SETTLEMENT_NAME}.", ("LEADER_NAME", leader.Name), ("CLAN_NAME", ownerClan.Name), ("ORDER_NAME", selectedOrder.Name), ("SETTLEMENT_NAME", settlement.Name)),
                Color.FromUint(0xFFE0C060)));
        }

        private bool IsKingdomUnderAiChapterDensityCap(Kingdom? kingdom, Clan ownerClan, int densityCapPercent)
        {
            if (kingdom == null)
            {
                return CountChapterSitesOwnedBy(ownerClan) < 1;
            }

            int fortifications = 0;
            int chapterSites = 0;
            foreach (Settlement s in kingdom.Settlements)
            {
                if (!s.IsTown && !s.IsCastle) continue;
                fortifications++;
                if (HasChapterOrBuilding(s)) chapterSites++;
            }

            if (fortifications == 0) return false;
            int maxAllowed = Math.Max(2, (int)Math.Ceiling(fortifications * (densityCapPercent / 100.0)));
            return chapterSites < maxAllowed;
        }

        private bool HasClanChapterNeedingDepthFirst(Clan clan)
        {
            bool canReachTier3 = clan.Tier >= 5 || clan == clan.Kingdom?.RulingClan;
            foreach (Settlement s in clan.Settlements)
            {
                if ((!s.IsTown && !s.IsCastle) || s.Town == null) continue;
                var chapter = GetChapterData(s);
                var bld = KnighthoodBuildingManager.Instance.GetChapterBuilding(s);
                if (chapter == null && bld == null) continue;

                int tier = chapter?.ChapterTier ?? bld?.CurrentLevel ?? 0;
                if (tier <= 0) return true;

                // Prioritize upgrading viable existing chapters before opening a new one,
                // while avoiding a permanent deadlock on low-production castles or Tier 4 clans capped at T2.
                if (s.Town.Construction >= 12f && (tier < 2 || (tier < 3 && canReachTier3)))
                {
                    return true;
                }
            }
            return false;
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
            string guardKnightId = (order.Troops.Count > 1) ? order.Troops[1].Id : "steel_lily_knight";
            CharacterObject? knightObj = MBObjectManager.Instance?.GetObject<CharacterObject>(guardKnightId);
            if (knightObj != null)
            {
                int existingKnights = lordshall.GetCharacterList().Count(c => c.Character?.StringId == guardKnightId);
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

        private void TryRecruitOrderTroopsForPatronLord(MobileParty? mobileParty, Settlement? settlement)
        {
            var settings = KnighthoodOrderSettings.Instance;
            if (settings?.EnablePatronLordRecruitment != true) return;
            if (mobileParty == null || settlement == null || !mobileParty.IsActive || !mobileParty.IsLordParty) return;
            if (mobileParty.IsMainParty || mobileParty.IsDisbanding || mobileParty.MapEvent != null || mobileParty.Party.IsStarving) return;
            if (mobileParty.LeaderHero == null || !mobileParty.LeaderHero.IsAlive) return;
            if (mobileParty.ActualClan == null || mobileParty.ActualClan == Clan.PlayerClan) return;
            if (settlement.OwnerClan != mobileParty.ActualClan || settlement.IsUnderSiege || settlement.Town?.GarrisonParty == null) return;

            var data = GetChapterData(settlement);
            if (data == null || data.ChapterTier < 1) return;

            var order = KnighthoodOrderManager.Instance.GetOrderById(data.OrderId);
            if (order == null) return;

            int leaderPct = MBMath.ClampInt(settings.PatronClanLeaderOrderCapPercent, 0, 30);
            if (leaderPct <= 0) return;

            bool isClanLeader = mobileParty.LeaderHero == mobileParty.ActualClan.Leader;
            float effectivePct = isClanLeader ? leaderPct : leaderPct * 0.6f;
            int partySizeLimit = mobileParty.Party.PartySizeLimit;
            if (mobileParty.MemberRoster.TotalManCount >= partySizeLimit) return;

            int rawTarget = (int)Math.Round(partySizeLimit * effectivePct / 100f);
            int minCap = leaderPct >= 5 ? (isClanLeader ? 4 : 3) : 1;
            int maxCap = Math.Max(minCap, (int)Math.Ceiling(leaderPct * (isClanLeader ? 1.8f : 1.0f)));
            int totalOrderCap = MBMath.ClampInt(rawTarget, minCap, maxCap);
            int knightCap = data.ChapterTier >= 2 ? Math.Max(1, totalOrderCap / 3) : 0;

            CountBkoTroopsInRoster(mobileParty.MemberRoster, out int currentPartySquires, out int currentPartyKnights);
            int currentPartyTotalBko = currentPartySquires + currentPartyKnights;
            int totalNeeded = totalOrderCap - currentPartyTotalBko;
            if (totalNeeded <= 0) return;

            TroopRoster garrisonRoster = settlement.Town.GarrisonParty.MemberRoster;
            int recruitmentTier = Math.Min(data.ChapterTier, 3);
            float reserveRatio = MBMath.ClampInt(settings.ChapterGarrisonReservePercent, 0, 100) / 100f;
            int minKnightsReserve = (int)Math.Ceiling(GetMaxKnightsForTier(recruitmentTier) * reserveRatio);
            int minBulwarksReserve = (int)Math.Ceiling(GetMaxBulwarksForTier(recruitmentTier) * reserveRatio);

            int transferredKnights = 0;
            if (knightCap > currentPartyKnights && data.ChapterTier >= 2 && order.Troops.Count > 1)
            {
                CharacterObject? knightTroop = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[1].Id);
                if (knightTroop != null)
                {
                    int maxKnightsWanted = Math.Min(totalNeeded, knightCap - currentPartyKnights);
                    transferredKnights = TransferHealthyOrderTroopsFromGarrison(
                        mobileParty, garrisonRoster, knightTroop, maxKnightsWanted, minKnightsReserve);
                    totalNeeded -= transferredKnights;
                }
            }

            int transferredSquires = 0;
            if (totalNeeded > 0 && order.Troops.Count > 0)
            {
                CharacterObject? bulwarkTroop = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[0].Id);
                if (bulwarkTroop != null)
                {
                    transferredSquires = TransferHealthyOrderTroopsFromGarrison(
                        mobileParty, garrisonRoster, bulwarkTroop, totalNeeded, minBulwarksReserve);
                }
            }

            if (transferredKnights + transferredSquires > 0)
            {
                CampaignDiagnosticsLogger.Log("patron_lord_recruited_from_chapter", new
                {
                    settlement_id = settlement.StringId,
                    order_id = order.Id,
                    chapter_tier = data.ChapterTier,
                    clan_id = mobileParty.ActualClan.StringId,
                    leader_id = mobileParty.LeaderHero.StringId,
                    is_clan_leader = isClanLeader,
                    transferred_squires = transferredSquires,
                    transferred_knights = transferredKnights,
                    party_total_men = mobileParty.MemberRoster.TotalManCount,
                    party_size_limit = partySizeLimit,
                    total_order_cap = totalOrderCap
                });
            }
        }

        private static int TransferHealthyOrderTroopsFromGarrison(
            MobileParty lordParty,
            TroopRoster garrisonRoster,
            CharacterObject troop,
            int maxToTransfer,
            int minGarrisonReserve)
        {
            if (maxToTransfer <= 0) return 0;

            int garrisonIdx = garrisonRoster.FindIndexOfTroop(troop);
            if (garrisonIdx < 0) return 0;

            int totalInGarrison = garrisonRoster.GetElementNumber(garrisonIdx);
            int woundedInGarrison = garrisonRoster.GetElementWoundedNumber(garrisonIdx);
            int healthyInGarrison = Math.Max(0, totalInGarrison - woundedInGarrison);
            int availableAboveReserve = Math.Max(0, totalInGarrison - minGarrisonReserve);
            int freeSlots = Math.Max(0, lordParty.Party.PartySizeLimit - lordParty.MemberRoster.TotalManCount);

            int wagePerTroop = Math.Max(1, Campaign.Current.Models.PartyWageModel.GetCharacterWage(troop));
            int affordableByWage = Math.Max(0, lordParty.GetAvailableWageBudget() / wagePerTroop);

            int toTransfer = Math.Min(
                Math.Min(maxToTransfer, Math.Min(healthyInGarrison, availableAboveReserve)),
                Math.Min(freeSlots, affordableByWage));
            if (toTransfer <= 0) return 0;

            garrisonRoster.AddToCounts(troop, -toTransfer);
            lordParty.MemberRoster.AddToCounts(troop, toTransfer);
            return toTransfer;
        }

        private static void CountBkoTroopsInRoster(TroopRoster roster, out int squireCount, out int knightCount)
        {
            squireCount = 0;
            knightCount = 0;
            for (int i = 0; i < roster.Count; i++)
            {
                TroopRosterElement elem = roster.GetElementCopyAtIndex(i);
                if (elem.Character == null || elem.Number <= 0 || elem.Character.IsHero) continue;
                string troopId = elem.Character.StringId;
                foreach (var order in KnighthoodOrderManager.Instance.Orders)
                {
                    if (order.Troops.Count > 0 && string.Equals(order.Troops[0].Id, troopId, StringComparison.OrdinalIgnoreCase))
                    {
                        squireCount += elem.Number;
                        break;
                    }
                    if (order.Troops.Count > 1 && string.Equals(order.Troops[1].Id, troopId, StringComparison.OrdinalIgnoreCase))
                    {
                        knightCount += elem.Number;
                        break;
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

            int recruitmentTier = Math.Min(data.ChapterTier, 3);
            int maxKnights = GetMaxKnightsForTier(recruitmentTier);
            int maxBulwarks = GetMaxBulwarksForTier(recruitmentTier);

            string bulwarkId = (order.Troops.Count > 0) ? order.Troops[0].Id : "steel_lily_bulwark";
            string knightId = (order.Troops.Count > 1) ? order.Troops[1].Id : "steel_lily_knight";

            int currentKnights = GetOrderTroopCountInGarrison(settlement, knightId);
            int currentBulwarks = GetOrderTroopCountInGarrison(settlement, bulwarkId);

            TroopRoster garrisonRoster = settlement.Town.GarrisonParty.MemberRoster;
            bool addedAny = false;

            CharacterObject? bulwarkObj = MBObjectManager.Instance?.GetObject<CharacterObject>(bulwarkId);
            int bulwarksPerWeek = GetBulwarksPerWeekForTier(recruitmentTier);
            if (bulwarkObj != null && bulwarksPerWeek > 0 && currentBulwarks < maxBulwarks)
            {
                int toAdd = Math.Min(bulwarksPerWeek, maxBulwarks - currentBulwarks);
                garrisonRoster.AddToCounts(bulwarkObj, toAdd, insertAtFront: true);
                addedAny = true;
            }

            CharacterObject? knightObj = MBObjectManager.Instance?.GetObject<CharacterObject>(knightId);
            int knightsPerWeek = GetKnightsPerWeekForTier(recruitmentTier);
            if (knightObj != null && knightsPerWeek > 0 && currentKnights < maxKnights)
            {
                int toAdd = Math.Min(knightsPerWeek, maxKnights - currentKnights);
                garrisonRoster.AddToCounts(knightObj, toAdd, insertAtFront: true);
                addedAny = true;
            }

            // Keep chapter Knights and Squires at the front of the garrison roster (after any heroes).
            // Vanilla DefaultPartyDesertionModel.SelectTroopsForDesertion evicts troops from the tail
            // (Count - 1 down to 0) when a garrison exceeds its wage or size cap; leaving Order troops
            // appended at the tail caused T7 Knights to be dismissed before low-tier filler troops.
            PromoteOrderTroopsToFront(garrisonRoster, knightObj, bulwarkObj);

            if (addedAny && settlement.OwnerClan == Clan.PlayerClan)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S("bko_msg_garrison_replenished", "[Knighthood Orders] The chapter of {ORDER_NAME} in {SETTLEMENT_NAME} has trained new garrison defenders.", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name)),
                    Color.FromUint(0xFF33CC33)));
            }
        }

        private static void PromoteOrderTroopsToFront(TroopRoster roster, CharacterObject? knightObj, CharacterObject? bulwarkObj)
        {
            if (roster == null || roster.Count <= 1) return;

            int targetIndex = Math.Max(0, roster.TotalHeroes);

            if (knightObj != null && targetIndex < roster.Count)
            {
                int knightIdx = roster.FindIndexOfTroop(knightObj);
                if (knightIdx >= 0)
                {
                    if (knightIdx > targetIndex)
                    {
                        roster.ShiftTroopToIndex(knightIdx, targetIndex);
                    }
                    targetIndex++;
                }
            }

            if (bulwarkObj != null && targetIndex < roster.Count)
            {
                int bulwarkIdx = roster.FindIndexOfTroop(bulwarkObj);
                if (bulwarkIdx > targetIndex)
                {
                    roster.ShiftTroopToIndex(bulwarkIdx, targetIndex);
                }
            }
        }

        private void ProcessChapterRecruitmentVolunteers(Settlement settlement, SettlementChapterData data, KnighthoodOrder order, bool isInitialMuster = false)
        {
            if (data == null || order == null) return;
            if (data.VolunteerTroopIds == null || data.VolunteerTroopIds.Count < 6)
            {
                data.VolunteerTroopIds = new List<string>(new string[6] { "", "", "", "", "", "" });
            }

            string bulwarkId = (order.Troops.Count > 0) ? order.Troops[0].Id : "steel_lily_bulwark";
            string knightId = (order.Troops.Count > 1) ? order.Troops[1].Id : "steel_lily_knight";

            for (int i = 0; i < 6; i++)
            {
                if (string.IsNullOrEmpty(data.VolunteerTroopIds[i]))
                {
                    // 25% probabilità di spawn giornaliero per slot vuoto (oppure muster iniziale)
                    if (isInitialMuster || MBRandom.RandomFloat < 0.25f)
                    {
                        // Popolamento autonomo del capitolo indipendente dal giocatore: 70% Squire / 30% Knight
                        data.VolunteerTroopIds[i] = (MBRandom.RandomFloat < 0.70f) ? bulwarkId : knightId;
                    }
                }
            }
        }

        #endregion
    }
}
