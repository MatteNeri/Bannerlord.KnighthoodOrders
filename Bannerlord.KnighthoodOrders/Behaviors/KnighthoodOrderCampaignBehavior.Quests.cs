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
        #region Knighthood Quests System

        public KnighthoodOrderQuest? GetActiveOrderQuest(string orderId)
        {
            if (string.IsNullOrEmpty(orderId)) return null;
            return Campaign.Current?.QuestManager?.Quests?
                .OfType<KnighthoodOrderQuest>()
                .FirstOrDefault(q => q.OrderId == orderId && q.IsOngoing);
        }

        public List<KnighthoodOrderQuest> GetActiveOrderQuests(string orderId)
        {
            if (string.IsNullOrEmpty(orderId)) return new List<KnighthoodOrderQuest>();
            return Campaign.Current?.QuestManager?.Quests?
                .OfType<KnighthoodOrderQuest>()
                .Where(q => q.OrderId == orderId && q.IsOngoing)
                .ToList() ?? new List<KnighthoodOrderQuest>();
        }

        public int GetMaxActiveQuestsForRank(int rank)
        {
            if (rank <= 2) return 1;
            if (rank <= 4) return 2;
            return 3;
        }

        public bool IsQuestTypeOnCooldown(string orderId, OrderQuestType type)
        {
            string key = $"{orderId}_{type}";
            if (_questTypeCooldowns.TryGetValue(key, out var cdTime) && !cdTime.IsPast)
            {
                return true;
            }
            return false;
        }

        public float GetQuestTypeCooldownDaysRemaining(string orderId, OrderQuestType type)
        {
            string key = $"{orderId}_{type}";
            if (_questTypeCooldowns.TryGetValue(key, out var cdTime) && !cdTime.IsPast)
            {
                return Math.Max(0f, cdTime.RemainingDaysFromNow);
            }
            return 0f;
        }

        public void SetQuestTypeCooldown(string orderId, OrderQuestType type, float days)
        {
            string key = $"{orderId}_{type}";
            _questTypeCooldowns[key] = CampaignTime.DaysFromNow(days);
        }

        public void InvalidateChapterQuestBoard(string orderId)
        {
            if (string.IsNullOrWhiteSpace(orderId)) return;
            _boardRefreshTimeByOrder.Remove(orderId);
            for (int i = 0; i < 3; i++)
            {
                _questBoardOffers.Remove($"{orderId}_{i}");
            }
        }

        private static bool IsQuestTypeAllowedForMembership(OrderQuestType type, bool isMember)
        {
            switch (type)
            {
                case OrderQuestType.DeliverMessage:
                case OrderQuestType.ArmoryDelivery:
                case OrderQuestType.WarhorseDelivery:
                    return !isMember;
                case OrderQuestType.ClearHideout:
                case OrderQuestType.TournamentChampion:
                case OrderQuestType.HuntOathbreaker:
                case OrderQuestType.RivalTrialOfHonor:
                    return isMember;
                default:
                    return true;
            }
        }

        public OrderQuestData? GetBoardOffer(string orderId, int slotIndex)
        {
            string key = $"{orderId}_{slotIndex}";
            if (_questBoardOffers.TryGetValue(key, out var offer) && offer != null)
            {
                if (IsMember(orderId) && offer.RewardRankPoints <= 0)
                {
                    offer.RewardRankPoints = GetDefaultRankPointsForType(offer.QuestType);
                }
                return offer;
            }
            return null;
        }

        public List<OrderQuestData> GetOrCreateChapterQuestBoard(KnighthoodOrder order, Settlement settlement)
        {
            bool isMember = IsMember(order.Id);
            bool needRefresh = false;
            if (!_boardRefreshTimeByOrder.TryGetValue(order.Id, out var refreshTime) || refreshTime.IsPast)
            {
                needRefresh = true;
            }
            else
            {
                bool anySlotConfigured = false;
                for (int i = 0; i < 3; i++)
                {
                    if (_questBoardOffers.TryGetValue($"{order.Id}_{i}", out var existingOffer) && existingOffer != null)
                    {
                        anySlotConfigured = true;
                        if (!IsQuestTypeAllowedForMembership(existingOffer.QuestType, isMember))
                        {
                            needRefresh = true;
                            break;
                        }
                    }
                }
                if (!anySlotConfigured)
                {
                    needRefresh = true;
                }
            }

            if (needRefresh)
            {
                RefreshChapterQuestBoard(order, settlement);
            }
            else
            {
                for (int i = 0; i < 3; i++)
                {
                    string slotKey = $"{order.Id}_{i}";
                    if (_questBoardOffers.TryGetValue(slotKey, out var offer) && (offer == null || offer.IsExpired))
                    {
                        _questBoardOffers.Remove(slotKey);
                    }
                }
            }

            var result = new List<OrderQuestData>();
            for (int i = 0; i < 3; i++)
            {
                string slotKey = $"{order.Id}_{i}";
                if (_questBoardOffers.TryGetValue(slotKey, out var offer) && offer != null && !offer.IsExpired)
                {
                    if (isMember && offer.RewardRankPoints <= 0)
                    {
                        offer.RewardRankPoints = GetDefaultRankPointsForType(offer.QuestType);
                    }
                    result.Add(offer);
                }
            }
            return result;
        }

        public static int GetRequiredRankForQuestType(OrderQuestType type)
        {
            switch (type)
            {
                case OrderQuestType.PurgeOutlawHost:
                case OrderQuestType.DeliverMessage:
                case OrderQuestType.VillageRelief:
                case OrderQuestType.ArmoryDelivery:
                case OrderQuestType.WarhorseDelivery:
                    return 0;
                case OrderQuestType.ClearHideout:
                    return 1;
                case OrderQuestType.TournamentChampion:
                case OrderQuestType.HuntOathbreaker:
                    return 2;
                case OrderQuestType.RivalTrialOfHonor:
                case OrderQuestType.CommanderTrial:
                    return 3;
                case OrderQuestType.HighPaladinTrial:
                    return 4;
                default:
                    return 0;
            }
        }

        public static int GetDefaultRankPointsForType(OrderQuestType type)
        {
            switch (type)
            {
                case OrderQuestType.PurgeOutlawHost:
                case OrderQuestType.ClearHideout:
                case OrderQuestType.VillageRelief:
                    return 20;
                case OrderQuestType.TournamentChampion:
                    return 25;
                case OrderQuestType.HuntOathbreaker:
                    return 30;
                case OrderQuestType.RivalTrialOfHonor:
                    return 35;
                case OrderQuestType.DeliverMessage:
                case OrderQuestType.ArmoryDelivery:
                case OrderQuestType.WarhorseDelivery:
                default:
                    return 0;
            }
        }

        private string GetFormattedRequiredRank(int requiredRank, bool isMember)
        {
            if (requiredRank <= 0)
            {
                return isMember
                    ? BkoText.S("{=bko_rank_req_open}All Ranks")
                    : GetRankTitle(0);
            }
            return GetRankTitle(requiredRank);
        }

        public void RefreshChapterQuestBoard(KnighthoodOrder order, Settlement settlement)
        {
            bool isMember = IsMember(order.Id);
            int playerRank = isMember ? GetPlayerOrderRank(order.Id) : 0;

            List<OrderQuestType> availableCandidateTypes;
            if (!isMember)
            {
                availableCandidateTypes = new List<OrderQuestType>
                {
                    OrderQuestType.DeliverMessage,
                    OrderQuestType.ArmoryDelivery,
                    OrderQuestType.WarhorseDelivery,
                    OrderQuestType.VillageRelief,
                    OrderQuestType.PurgeOutlawHost
                };
            }
            else
            {
                availableCandidateTypes = new List<OrderQuestType>
                {
                    OrderQuestType.PurgeOutlawHost,
                    OrderQuestType.ClearHideout,
                    OrderQuestType.VillageRelief
                };

                if (playerRank >= 2)
                {
                    availableCandidateTypes.Add(OrderQuestType.TournamentChampion);
                    availableCandidateTypes.Add(OrderQuestType.HuntOathbreaker);
                }

                if (playerRank >= 3 && order.RivalOrderIds != null && order.RivalOrderIds.Count > 0)
                {
                    availableCandidateTypes.Add(OrderQuestType.RivalTrialOfHonor);
                }
            }

            var activeQuests = GetActiveOrderQuests(order.Id);
            var activeTypes = activeQuests.Select(q => q.QuestType).ToHashSet();

            var availableTypes = availableCandidateTypes
                .Where(t => !IsQuestTypeOnCooldown(order.Id, t) && !activeTypes.Contains(t))
                .OrderBy(_ => MBRandom.RandomFloat)
                .ToList();

            for (int i = 0; i < 3; i++)
            {
                string slotKey = $"{order.Id}_{i}";
                if (i < availableTypes.Count)
                {
                    var offer = CreateQuestDataForType(availableTypes[i], order, settlement);
                    if (!isMember)
                    {
                        offer.RewardRankPoints = 0;
                        offer.RequiredRank = 0;
                    }
                    else
                    {
                        offer.RewardRankPoints = GetDefaultRankPointsForType(availableTypes[i]);
                    }
                    _questBoardOffers[slotKey] = offer;
                }
                else
                {
                    _questBoardOffers.Remove(slotKey);
                }
            }

            _boardRefreshTimeByOrder[order.Id] = CampaignTime.DaysFromNow(7f);
        }

        [Obsolete("Slots remain empty upon acceptance until the 7-day board refresh.")]
        public void GenerateReplacementQuestSlot(KnighthoodOrder order, Settlement settlement, int slotIndex)
        {
            _questBoardOffers.Remove($"{order.Id}_{slotIndex}");
        }

        private OrderQuestData CreateQuestDataForType(OrderQuestType type, KnighthoodOrder order, Settlement settlement)
        {
            switch (type)
            {
                case OrderQuestType.PurgeOutlawHost:
                    return new OrderQuestData(
                        OrderQuestType.PurgeOutlawHost,
                        order.Id,
                        settlement.StringId,
                        CampaignTime.DaysFromNow(14f),
                        rewardFavor: 0,
                        rewardGold: 2000,
                        title: BkoText.S("bko_quest_title_purge_outlaws", "Local Outlaws"),
                        description: BkoText.S(
                            "bko_quest_desc_purge_outlaws",
                            "A bandit company operates near {SETTLEMENT_NAME}. Search within about {LOCAL_HOURS} hours of travel from the Chapter; pursuits are limited to {OUTER_HOURS} hours at reference speed. Eliminate the band within 14 days. Survivors remain after battle, without replacements.",
                            ("SETTLEMENT_NAME", settlement.Name),
                            ("LOCAL_HOURS", $"{OutlawQuestConfiguration.Instance.LocalHours:0.#}"),
                            ("OUTER_HOURS", $"{OutlawQuestConfiguration.Instance.OuterHours:0.#}")),
                        requiredRank: 0,
                        rewardRankPoints: 20
                    );

                case OrderQuestType.DeliverMessage:
                    var targetTown = ResolveMessageDeliveryTargetTown(order, settlement);

                    return new OrderQuestData(
                        OrderQuestType.DeliverMessage,
                        order.Id,
                        settlement.StringId,
                        CampaignTime.DaysFromNow(14f),
                        rewardFavor: 0,
                        rewardGold: 1200,
                        title: BkoText.S("bko_quest_title_deliver_message", "Dispatch to {TARGET_TOWN}", ("TARGET_TOWN", targetTown.Name)),
                        description: BkoText.S(
                            "bko_quest_desc_deliver_message",
                            "Deliver the Preceptor's sealed dispatch to the brethren in {TARGET_TOWN} before the deadline.",
                            ("TARGET_TOWN", targetTown.Name)),
                        requiredRank: 0,
                        targetSettlementId: targetTown.StringId,
                        rewardRankPoints: 0
                    );

                case OrderQuestType.ClearHideout:
                    var hideoutSettlement = Settlement.All
                        .Where(s => s.IsHideout && s.Hideout != null && s.Hideout.IsInfested)
                        .OrderBy(s => s.GetPosition2D.DistanceSquared(settlement.GetPosition2D))
                        .FirstOrDefault()
                        ?? Settlement.All.Where(s => s.IsHideout).OrderBy(s => s.GetPosition2D.DistanceSquared(settlement.GetPosition2D)).FirstOrDefault();
                    string hideoutName = hideoutSettlement?.Name?.ToString() ?? BkoText.S("bko_generic_nearby_hideout", "Nearby Hideout");

                    return new OrderQuestData(
                        OrderQuestType.ClearHideout,
                        order.Id,
                        settlement.StringId,
                        CampaignTime.DaysFromNow(14f),
                        rewardFavor: 0,
                        rewardGold: 2500,
                        title: BkoText.S("bko_quest_title_clear_hideout", "Bandit Hideout: {HIDEOUT_NAME}", ("HIDEOUT_NAME", hideoutName)),
                        description: BkoText.S(
                            "bko_quest_desc_clear_hideout",
                            "A band of raiders near {SETTLEMENT_NAME} operates from {HIDEOUT_NAME}. Its location has been marked on the map; attack the hideout and clear the bandits.",
                            ("SETTLEMENT_NAME", settlement.Name),
                            ("HIDEOUT_NAME", hideoutName)),
                        requiredRank: 1,
                        targetHideoutId: hideoutSettlement?.StringId,
                        rewardRankPoints: 20
                    );

                case OrderQuestType.ArmoryDelivery:
                    return new OrderQuestData(
                        OrderQuestType.ArmoryDelivery,
                        order.Id,
                        settlement.StringId,
                        CampaignTime.DaysFromNow(14f),
                        rewardFavor: 0,
                        rewardGold: 1800,
                        title: BkoText.S("bko_quest_title_armory_delivery", "Supplies for the Armory"),
                        description: BkoText.S("bko_quest_desc_armory_delivery", "The chapter armory requires supplies. Deliver 6 weapons or armor pieces of Tier 3 or higher to the Preceptor."),
                        requiredRank: 0,
                        targetItemCount: 6,
                        rewardRankPoints: 0
                    );

                case OrderQuestType.VillageRelief:
                    var villageSettlement = settlement.BoundVillages?
                        .Where(v => !v.Settlement.IsRaided)
                        .OrderBy(v => v.Hearth)
                        .FirstOrDefault()?.Settlement
                        ?? settlement.BoundVillages?.FirstOrDefault()?.Settlement
                        ?? settlement;

                    return new OrderQuestData(
                        OrderQuestType.VillageRelief,
                        order.Id,
                        settlement.StringId,
                        CampaignTime.DaysFromNow(12f),
                        rewardFavor: 0,
                        rewardGold: 2200,
                        title: BkoText.S("bko_quest_title_village_relief", "Relief for {VILLAGE_NAME}", ("VILLAGE_NAME", villageSettlement.Name)),
                        description: BkoText.S(
                            "bko_quest_desc_village_relief",
                            "The village of {VILLAGE_NAME} is threatened by raiders and shortages. Travel to the village and provide aid: by arms, supplies, or by stationing two squires.",
                            ("VILLAGE_NAME", villageSettlement.Name)),
                        requiredRank: 0,
                        targetSettlementId: villageSettlement.StringId,
                        rewardRankPoints: 20
                    );

                case OrderQuestType.WarhorseDelivery:
                    return new OrderQuestData(
                        OrderQuestType.WarhorseDelivery,
                        order.Id,
                        settlement.StringId,
                        CampaignTime.DaysFromNow(15f),
                        rewardFavor: 0,
                        rewardGold: 3500,
                        title: BkoText.S("bko_quest_title_warhorse_delivery", "Mounts for the Chapter"),
                        description: BkoText.S("bko_quest_desc_warhorse_delivery", "The chapter stables require war mounts. Deliver 3 war mounts to the Preceptor."),
                        requiredRank: 0,
                        targetItemCount: KnighthoodOrderQuest.DefaultWarhorseRequiredCount,
                        rewardRankPoints: 0
                    );

                case OrderQuestType.TournamentChampion:
                    var tournamentTown = Town.AllTowns
                        .FirstOrDefault(t => t.Settlement != settlement && Campaign.Current.TournamentManager.GetTournamentGame(t) != null)?.Settlement
                        ?? Town.AllTowns.Where(t => t.Settlement != settlement && t.Settlement.GetPosition2D.Distance(settlement.GetPosition2D) > 100f).OrderBy(_ => MBRandom.RandomFloat).FirstOrDefault()?.Settlement
                        ?? Town.AllTowns.FirstOrDefault(t => t.Settlement != settlement)?.Settlement
                        ?? settlement;

                    return new OrderQuestData(
                        OrderQuestType.TournamentChampion,
                        order.Id,
                        settlement.StringId,
                        CampaignTime.DaysFromNow(14f),
                        rewardFavor: 0,
                        rewardGold: 2500,
                        title: BkoText.S("bko_quest_title_tournament_champion", "Tournament in {TOWN_NAME}", ("TOWN_NAME", tournamentTown.Name)),
                        description: BkoText.S(
                            "bko_quest_desc_tournament_champion",
                            "Travel to {TOWN_NAME}, enter the local tournament, and win it on behalf of {ORDER_NAME}.",
                            ("TOWN_NAME", tournamentTown.Name),
                            ("ORDER_NAME", order.Name)),
                        requiredRank: 2,
                        targetSettlementId: tournamentTown.StringId,
                        rewardRankPoints: 25
                    );

                case OrderQuestType.RivalTrialOfHonor:
                    KnighthoodOrder? rivalOrder = null;
                    if (order.RivalOrderIds != null && order.RivalOrderIds.Count > 0)
                    {
                        foreach (var rId in order.RivalOrderIds)
                        {
                            var r = KnighthoodOrderManager.Instance.GetOrderById(rId);
                            if (r != null) { rivalOrder = r; break; }
                        }
                    }
                    rivalOrder ??= KnighthoodOrderManager.Instance.Orders.FirstOrDefault(o => o.Id != order.Id);
                    string rivalName = rivalOrder?.Name?.ToString() ?? BkoText.S("bko_generic_rival_order", "Rival Order");

                    return new OrderQuestData(
                        OrderQuestType.RivalTrialOfHonor,
                        order.Id,
                        settlement.StringId,
                        CampaignTime.DaysFromNow(14f),
                        rewardFavor: 0,
                        rewardGold: 3500,
                        title: BkoText.S("bko_quest_title_rival_trial", "Clash with {RIVAL_NAME}", ("RIVAL_NAME", rivalName)),
                        description: BkoText.S(
                            "bko_quest_desc_rival_trial",
                            "A company of the rival order ({RIVAL_NAME}) has been sighted near {SETTLEMENT_NAME}. Intercept and defeat them in battle.",
                            ("RIVAL_NAME", rivalName),
                            ("SETTLEMENT_NAME", settlement.Name)),
                        requiredRank: 3,
                        rewardRankPoints: 35
                    );

                case OrderQuestType.HuntOathbreaker:
                default:
                    return new OrderQuestData(
                        OrderQuestType.HuntOathbreaker,
                        order.Id,
                        settlement.StringId,
                        CampaignTime.DaysFromNow(14f),
                        rewardFavor: 0,
                        rewardGold: 3000,
                        title: BkoText.S("bko_quest_title_hunt_oathbreaker", "Renegade Company"),
                        description: BkoText.S(
                            "bko_quest_desc_hunt_oathbreaker",
                            "A rebel company bearing {ORDER_NAME} insignia operates near {SETTLEMENT_NAME}. Track and eliminate them in the field.",
                            ("ORDER_NAME", order.Name),
                            ("SETTLEMENT_NAME", settlement.Name)),
                        requiredRank: 2,
                        rewardRankPoints: 30
                    );
            }
        }

        private Settlement ResolveMessageDeliveryTargetTown(KnighthoodOrder order, Settlement settlement)
        {
            const float minDistance = 35f;
            const float maxDistance = 150f;
            const float chapterMaxDistance = 180f;

            var settlementPos = settlement.GetPosition2D;

            // 1. Cerca prima se ci sono altre città che ospitano un capitolo dello stesso ordine nel raggio ragionevole (35-180)
            var chapterTowns = Town.AllTowns
                .Where(t => t.Settlement != settlement &&
                            GetChapterData(t.Settlement) != null &&
                            GetChapterData(t.Settlement)?.OrderId == order.Id)
                .Select(t => new { t.Settlement, Distance = t.Settlement.GetPosition2D.Distance(settlementPos) })
                .Where(x => x.Distance >= minDistance && x.Distance <= chapterMaxDistance)
                .OrderBy(_ => MBRandom.RandomFloat)
                .Select(x => x.Settlement)
                .ToList();

            if (chapterTowns.Count > 0)
            {
                return chapterTowns[0];
            }

            // 2. Città nel raggio ideale (35 - 150)
            var nearbyTowns = Town.AllTowns
                .Where(t => t.Settlement != settlement)
                .Select(t => new { t.Settlement, Distance = t.Settlement.GetPosition2D.Distance(settlementPos) })
                .Where(x => x.Distance >= minDistance && x.Distance <= maxDistance)
                .ToList();

            if (nearbyTowns.Count > 0)
            {
                // Preferisci città della stessa cultura se presenti tra quelle vicine
                var sameCulture = nearbyTowns.Where(x => x.Settlement.Culture == settlement.Culture).ToList();
                var pool = sameCulture.Count > 0 ? sameCulture : nearbyTowns;
                return pool.OrderBy(_ => MBRandom.RandomFloat).First().Settlement;
            }

            // 3. Fallback: se nessuna città rientra tra 35 e 150, prendi la città più vicina con distanza >= 35
            var closestOutside = Town.AllTowns
                .Where(t => t.Settlement != settlement)
                .Select(t => new { t.Settlement, Distance = t.Settlement.GetPosition2D.Distance(settlementPos) })
                .Where(x => x.Distance >= minDistance)
                .OrderBy(x => x.Distance)
                .Select(x => x.Settlement)
                .FirstOrDefault();

            if (closestOutside != null)
            {
                return closestOutside;
            }

            // 4. Ultimo fallback: qualsiasi altra città
            return Town.AllTowns.FirstOrDefault(t => t.Settlement != settlement)?.Settlement ?? settlement;
        }

        public bool AcceptBoardQuest(KnighthoodOrder order, Settlement settlement, int slotIndex)
        {
            return AcceptBoardQuest(order, settlement, slotIndex, out _);
        }

        public bool AcceptBoardQuest(KnighthoodOrder order, Settlement settlement, int slotIndex, out string failureReason)
        {
            failureReason = string.Empty;

            if (order == null || settlement == null || slotIndex < 0 || slotIndex >= 3)
            {
                failureReason = "Invalid order, settlement or slot index.";
                CampaignDiagnosticsLogger.Log("quest_accept_failed", new { reason = failureReason, slot = slotIndex });
                return false;
            }

            if (!CanAccessChapterServices(order))
            {
                failureReason = "Chapter services unavailable or relation too low.";
                CampaignDiagnosticsLogger.Log("quest_accept_failed", new { reason = failureReason, order = order.Id });
                return false;
            }

            if (GetChapterOrder(settlement)?.Id != order.Id)
            {
                failureReason = $"Settlement {settlement.Name} does not host a chapter of {order.Name}.";
                CampaignDiagnosticsLogger.Log("quest_accept_failed", new { reason = failureReason, settlement = settlement.StringId, order = order.Id });
                return false;
            }

            var offer = GetBoardOffer(order.Id, slotIndex);
            if (offer == null)
            {
                failureReason = "No assignment offer exists in this slot.";
                CampaignDiagnosticsLogger.Log("quest_accept_failed", new { reason = failureReason, order = order.Id, slot = slotIndex });
                return false;
            }

            if (offer.IsExpired)
            {
                failureReason = "This assignment offer has expired.";
                CampaignDiagnosticsLogger.Log("quest_accept_failed", new { reason = failureReason, order = order.Id, slot = slotIndex });
                _questBoardOffers.Remove($"{order.Id}_{slotIndex}");
                return false;
            }

            if (offer.OrderId != order.Id)
            {
                failureReason = "Offer order ID mismatch.";
                CampaignDiagnosticsLogger.Log("quest_accept_failed", new { reason = failureReason, order = order.Id, offerOrder = offer.OrderId });
                return false;
            }

            // Sync settlement ID if needed (offers are shared across chapters of the same order)
            if (string.IsNullOrEmpty(offer.SettlementId) || offer.SettlementId != settlement.StringId)
            {
                offer.SettlementId = settlement.StringId;
            }

            if (!IsQuestTypeAllowedForMembership(offer.QuestType, IsMember(order.Id)))
            {
                failureReason = "This assignment is no longer suited to your standing in the Order.";
                CampaignDiagnosticsLogger.Log("quest_accept_failed", new { reason = failureReason, order = order.Id, questType = offer.QuestType.ToString(), isMember = IsMember(order.Id) });
                InvalidateChapterQuestBoard(order.Id);
                return false;
            }

            if (IsQuestTypeOnCooldown(order.Id, offer.QuestType))
            {
                failureReason = $"Assignment type {offer.QuestType} is currently on cooldown ({GetQuestTypeCooldownDaysRemaining(order.Id, offer.QuestType):0.#} days remaining).";
                CampaignDiagnosticsLogger.Log("quest_accept_failed", new { reason = failureReason, order = order.Id, questType = offer.QuestType.ToString() });
                return false;
            }

            // Self-heal rank points and required rank if deserialized from older save
            if (!IsMember(order.Id))
            {
                offer.RewardRankPoints = 0;
                if (offer.QuestType == OrderQuestType.ArmoryDelivery ||
                    offer.QuestType == OrderQuestType.WarhorseDelivery ||
                    offer.QuestType == OrderQuestType.DeliverMessage ||
                    offer.QuestType == OrderQuestType.VillageRelief ||
                    offer.QuestType == OrderQuestType.PurgeOutlawHost)
                {
                    offer.RequiredRank = 0;
                }
            }
            else if (offer.RewardRankPoints <= 0)
            {
                offer.RewardRankPoints = GetDefaultRankPointsForType(offer.QuestType);
            }

            var playerRank = GetPlayerOrderRank(order.Id);
            if (playerRank < offer.RequiredRank)
            {
                failureReason = $"Required rank {offer.RequiredRank} exceeds player rank {playerRank}.";
                CampaignDiagnosticsLogger.Log("quest_accept_failed", new { reason = failureReason, playerRank, requiredRank = offer.RequiredRank });
                return false;
            }

            int maxActive = GetMaxActiveQuestsForRank(playerRank);
            var activeQuests = GetActiveOrderQuests(order.Id);
            if (activeQuests.Count >= maxActive)
            {
                failureReason = $"Active tasks limit reached ({activeQuests.Count}/{maxActive}).";
                CampaignDiagnosticsLogger.Log("quest_accept_failed", new { reason = failureReason, active = activeQuests.Count, maxActive });
                return false;
            }

            // Self-heal quest targets if missing or invalid
            if (offer.QuestType == OrderQuestType.DeliverMessage &&
                (string.IsNullOrEmpty(offer.TargetSettlementId) || offer.TargetSettlementId == settlement.StringId || Settlement.Find(offer.TargetSettlementId) == null))
            {
                var targetTown = ResolveMessageDeliveryTargetTown(order, settlement);
                if (targetTown != null)
                {
                    offer.TargetSettlementId = targetTown.StringId;
                    offer.Title = BkoText.S("bko_quest_title_deliver_message", "Dispatch to {TARGET_TOWN}", ("TARGET_TOWN", targetTown.Name));
                }
                else
                {
                    failureReason = "Could not resolve a valid target settlement for message delivery.";
                    CampaignDiagnosticsLogger.Log("quest_accept_failed", new { reason = failureReason });
                    return false;
                }
            }
            else if (offer.QuestType == OrderQuestType.VillageRelief &&
                (string.IsNullOrEmpty(offer.TargetSettlementId) || Settlement.Find(offer.TargetSettlementId) == null))
            {
                var villageSettlement = settlement.BoundVillages?.Where(v => !v.Settlement.IsRaided).OrderBy(v => v.Hearth).FirstOrDefault()?.Settlement
                    ?? settlement.BoundVillages?.FirstOrDefault()?.Settlement
                    ?? settlement;
                offer.TargetSettlementId = villageSettlement?.StringId;
            }
            else if (offer.QuestType == OrderQuestType.ClearHideout &&
                (string.IsNullOrEmpty(offer.TargetHideoutId) || Settlement.Find(offer.TargetHideoutId)?.IsHideout != true))
            {
                var hideoutSettlement = Settlement.All
                    .Where(s => s.IsHideout && s.Hideout != null && s.Hideout.IsInfested)
                    .OrderBy(s => s.GetPosition2D.DistanceSquared(settlement.GetPosition2D))
                    .FirstOrDefault()
                    ?? Settlement.All.Where(s => s.IsHideout).OrderBy(s => s.GetPosition2D.DistanceSquared(settlement.GetPosition2D)).FirstOrDefault();
                if (hideoutSettlement != null)
                {
                    offer.TargetHideoutId = hideoutSettlement.StringId;
                }
                else
                {
                    failureReason = "No bandit hideouts currently available in the region.";
                    CampaignDiagnosticsLogger.Log("quest_accept_failed", new { reason = failureReason });
                    return false;
                }
            }
            else if (offer.QuestType == OrderQuestType.TournamentChampion &&
                (string.IsNullOrEmpty(offer.TargetSettlementId) || Settlement.Find(offer.TargetSettlementId) == null))
            {
                var tournamentTown = Town.AllTowns
                    .FirstOrDefault(t => t.Settlement != settlement && Campaign.Current.TournamentManager.GetTournamentGame(t) != null)?.Settlement
                    ?? Town.AllTowns.FirstOrDefault(t => t.Settlement != settlement)?.Settlement
                    ?? settlement;
                offer.TargetSettlementId = tournamentTown?.StringId;
            }

            if (offer.QuestType == OrderQuestType.PurgeOutlawHost &&
                !OutlawQuestConfiguration.Instance.TryResolve(settlement, out _, out _, out string poolReason))
            {
                failureReason = poolReason;
                ShowRequisitionFailure(poolReason);
                CampaignDiagnosticsLogger.Log("outlaw_unavailable", new { culture = settlement.Culture?.StringId, reason = poolReason });
                return false;
            }

            var preceptor = GetOrCreatePreceptor(settlement, order);
            Hero questGiver = preceptor ?? settlement.OwnerClan?.Leader ?? Hero.MainHero;

            string questId = $"bko_quest_{order.Id}_{CampaignTime.Now.ToMilliseconds}_{slotIndex}";
            CampaignTime duration = CampaignTime.DaysFromNow(14f);

            Settlement? targetSettlement = !string.IsNullOrEmpty(offer.TargetSettlementId) ? Settlement.Find(offer.TargetSettlementId) : null;
            Settlement? targetHideout = !string.IsNullOrEmpty(offer.TargetHideoutId) ? Settlement.Find(offer.TargetHideoutId) : null;

            var quest = new KnighthoodOrderQuest(
                questId,
                questGiver,
                duration,
                offer.RewardGold,
                order.Id,
                settlement,
                offer.QuestType,
                offer.RewardFavor,
                offer.Title,
                offer.Description,
                targetSettlement: targetSettlement,
                targetHideout: targetHideout,
                targetItemCount: offer.TargetItemCount,
                requiredRank: offer.RequiredRank,
                wasMemberAtAcceptance: IsMember(order.Id),
                rewardRankPoints: offer.RewardRankPoints
            );

            quest.StartQuest();
            if (!quest.IsOngoing)
            {
                failureReason = "Quest could not be started or was cancelled during initialization.";
                CampaignDiagnosticsLogger.Log("quest_accept_failed", new { reason = failureReason, questId });
                return false;
            }

            _questBoardOffers.Remove($"{order.Id}_{slotIndex}");

            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S("bko_msg_quest_accepted", "[Knighthood Orders] Accepted quest: '{QUEST_TITLE}' ({ORDER_NAME}).", ("QUEST_TITLE", quest.Title), ("ORDER_NAME", order.Name)),
                Color.FromUint(0xFF33CC33)));

            CampaignDiagnosticsLogger.Log("quest_accepted", new { order = order.Id, questId, type = offer.QuestType.ToString(), slot = slotIndex });
            return true;
        }

        public OrderQuestData GetOrCreatePendingQuestOffer(KnighthoodOrder order, Settlement settlement)
        {
            var board = GetOrCreateChapterQuestBoard(order, settlement);
            return board.Count > 0 ? board[0] : CreateQuestDataForType(OrderQuestType.PurgeOutlawHost, order, settlement);
        }

        public void AcceptPendingQuest(KnighthoodOrder order, Settlement settlement)
        {
            AcceptBoardQuest(order, settlement, 0);
        }

        public void CompleteActiveQuest(string orderId)
        {
            var quest = GetActiveOrderQuest(orderId);
            quest?.CompleteOrderQuestSuccess();
        }

        public bool CompleteOrderQuestTurnIn(KnighthoodOrderQuest quest, out string rewardSummary)
        {
            rewardSummary = string.Empty;
            if (quest == null || !quest.IsOngoing || !quest.IsObjectiveCompleted) return false;

            var order = KnighthoodOrderManager.Instance.GetOrderById(quest.OrderId);
            bool success = quest.CompleteOrderQuestSuccess(out int gold, out int favor, out int rankPoints, out int relation);
            if (!success) return false;

            if (quest.WasMemberAtAcceptance)
            {
                rewardSummary = BkoText.S("bko_quest_turnin_summary_member", "Take this purse of {GOLD} gold and +{RANK_POINTS} rank points for your service.", ("GOLD", $"{gold:N0}"), ("RANK_POINTS", rankPoints));
            }
            else
            {
                rewardSummary = BkoText.S("bko_quest_turnin_summary_outsider", "Take this purse of {GOLD} gold. Your service has earned the gratitude of our brotherhood (+{RELATION} relation with our Grandmaster).", ("GOLD", $"{gold:N0}"), ("RELATION", relation));
            }

            if (order != null)
            {
                UpdatePreceptorDialogVariables(order);
            }
            return true;
        }

        public bool CompleteOrderQuestTurnInById(string orderId, string questId, out string rewardSummary)
        {
            rewardSummary = string.Empty;
            var quest = GetActiveOrderQuests(orderId).FirstOrDefault(q => q.StringId == questId && q.IsObjectiveCompleted);
            if (quest == null) return false;
            return CompleteOrderQuestTurnIn(quest, out rewardSummary);
        }

        public void AbandonActiveQuest(string orderId)
        {
            var quest = GetActiveOrderQuest(orderId);
            if (quest != null)
            {
                quest.CompleteQuestWithCancel();
            }
        }

        private void ProcessActiveQuestExpirations()
        {
            // QuestBase manages expiration and timeouts natively via QuestDueTime
        }

        #endregion
    }
}
