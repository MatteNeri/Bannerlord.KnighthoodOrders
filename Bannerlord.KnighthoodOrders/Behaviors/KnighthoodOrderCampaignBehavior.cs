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
    public class KnighthoodOrderCampaignBehavior : CampaignBehaviorBase
    {
        private Dictionary<string, SettlementChapterData> _chapters = new();
        private Dictionary<string, int> _orderFavor = new();
        private string _activePlayerOrderId = string.Empty;
        private Dictionary<string, int> _orderRankPoints = new();
        private Dictionary<string, CampaignTime> _nextOrderFavorPaymentTime = new();
        private int _playerProgressionSchemaVersion;
        private Dictionary<string, Hero> _orderGrandmasters = new();
        private Dictionary<string, Clan> _orderOrganizationClans = new();
        private readonly HashSet<string> _grandmasterSuccessionsInProgress = new();
        private readonly Dictionary<string, PendingGrandmasterSuccession> _pendingGrandmasterSuccessions = new();
        private Dictionary<string, List<string>> _roamingPartiesByOrder = new();
        private Dictionary<string, string> _roamingOrderParties = new();
        private Dictionary<string, string> _orderBattleContexts = new();
        private Dictionary<string, string> _pendingErrantPartyOrders = new();
        private Dictionary<string, CampaignTime> _nextRoamingSpawnTime = new();
        private Dictionary<string, OrderQuestData> _activeOrderQuests = new();
        private Dictionary<string, int> _orderRequisitionQuotaKnights = new();
        private Dictionary<string, int> _orderRequisitionQuotaBulwarks = new();
        private Dictionary<string, CampaignTime> _seasonQuotaResetTime = new();
        private Dictionary<string, CampaignTime> _nextHorseTitheTime = new();
        private Dictionary<string, CampaignTime> _nextPrisonerTitheTime = new();
        private Dictionary<string, int> _celebratedRanks = new();
        private List<string> _bannedOrderIds = new();
        private Dictionary<string, List<int>> _completedMemberDutyTypesByOrder = new();
        private readonly Dictionary<string, OrderQuestData> _pendingQuestOffers = new();
        private Dictionary<string, CampaignTime> _boardRefreshTimeByOrder = new();
        private Dictionary<string, CampaignTime> _questTypeCooldowns = new();
        private Dictionary<string, CampaignTime> _lastChapterTournamentRewardTime = new();
        private Dictionary<string, OrderQuestData> _questBoardOffers = new();
        private int _selectedBoardSlot = 0;
        private int _selectedActiveQuestIndex = 0;
        private string? _selectedQuestForTurnIn;
        private bool _lastQuestAcceptSuccess;
        private string _lastQuestAcceptFailureReason = string.Empty;
        private bool _openQuestBoardOnConversation;
        private KnighthoodOrder? _conversationGrandmasterOrder;
        private int _conversationGrandmasterAtonementCost;
        private bool _hasInitializedStartingChapters = false;
        private bool _unsupportedLegacyOrganizationSave;
        private InquiryData? _pendingInvestitureInquiry;
        private bool _returnToSettlementAfterConversation;

        public static KnighthoodOrderCampaignBehavior? Current { get; private set; }
        public static KnighthoodOrderCampaignBehavior? Instance => Current;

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
            CampaignEvents.HourlyTickPartyEvent.AddNonSerializedListener(this, OnHourlyTickParty);
            CampaignEvents.AiHourlyTickEvent.AddNonSerializedListener(this, OnAiHourlyTick);
            CampaignEvents.MobilePartyDestroyed.AddNonSerializedListener(this, OnMobilePartyDestroyed);
            CampaignEvents.OnBuildingLevelChangedEvent.AddNonSerializedListener(this, OnBuildingLevelChanged);
            CampaignEvents.OnSettlementOwnerChangedEvent.AddNonSerializedListener(this, OnSettlementOwnerChanged);
            CampaignEvents.OnSiegeAftermathAppliedEvent.AddNonSerializedListener(this, OnSiegeAftermathApplied);
            CampaignEvents.MapEventStarted.AddNonSerializedListener(this, OnMapEventStarted);
            CampaignEvents.MapEventEnded.AddNonSerializedListener(this, OnMapEventEnded);
            CampaignEvents.OnPlayerBattleEndEvent.AddNonSerializedListener(this, OnPlayerBattleEnd);
            CampaignEvents.BeforeHeroKilledEvent.AddNonSerializedListener(this, OnBeforeHeroKilled);
            CampaignEvents.HeroKilledEvent.AddNonSerializedListener(this, OnHeroKilled);
            CampaignEvents.HeroRelationChanged.AddNonSerializedListener(this, OnHeroRelationChanged);
            CampaignEvents.ConversationEnded.AddNonSerializedListener(this, OnConversationEnded);
        }

        private void OnConversationEnded(IEnumerable<CharacterObject> characters)
        {
            if (_returnToSettlementAfterConversation)
            {
                _returnToSettlementAfterConversation = false;
                if (Settlement.CurrentSettlement != null)
                {
                    ReturnToSettlementMenu();
                }
            }

            if (_pendingInvestitureInquiry == null) return;
            var inquiry = _pendingInvestitureInquiry;
            _pendingInvestitureInquiry = null;
            InformationManager.ShowInquiry(inquiry, pauseGameActiveState: true);
        }

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("_hasInitializedStartingChapters", ref _hasInitializedStartingChapters);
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

            dataStore.SyncData("_activePlayerOrderId", ref _activePlayerOrderId);
            if (_activePlayerOrderId == null) _activePlayerOrderId = string.Empty;
            dataStore.SyncData("_orderRankPoints", ref _orderRankPoints);
            if (_orderRankPoints == null) _orderRankPoints = new Dictionary<string, int>();
            dataStore.SyncData("_nextOrderFavorPaymentTime", ref _nextOrderFavorPaymentTime);
            if (_nextOrderFavorPaymentTime == null) _nextOrderFavorPaymentTime = new Dictionary<string, CampaignTime>();
            dataStore.SyncData("_playerProgressionSchemaVersion", ref _playerProgressionSchemaVersion);
            if (dataStore.IsLoading && _playerProgressionSchemaVersion < 1)
            {
                // No membership is inferred from historical Favor: it was both currency and rank.
                _activePlayerOrderId = string.Empty;
                _orderRankPoints.Clear();
                _playerProgressionSchemaVersion = 2;
            }
            else if (dataStore.IsLoading && _playerProgressionSchemaVersion < 2)
            {
                // Schema v2 migration: 10 ranks -> 5 ranks
                if (_celebratedRanks != null)
                {
                    var migratedCelebrated = new Dictionary<string, int>();
                    foreach (var kvp in _celebratedRanks)
                    {
                        int newRank = Math.Max(1, Math.Min(5, (kvp.Value + 1) / 2));
                        migratedCelebrated[kvp.Key] = newRank;
                    }
                    _celebratedRanks = migratedCelebrated;
                }
                _playerProgressionSchemaVersion = 2;
            }
            else if (!dataStore.IsLoading)
            {
                _playerProgressionSchemaVersion = 2;
            }

            dataStore.SyncData("_bannedOrderIds", ref _bannedOrderIds);
            if (_bannedOrderIds == null)
            {
                _bannedOrderIds = new List<string>();
            }

            dataStore.SyncData("_completedMemberDutyTypesByOrder", ref _completedMemberDutyTypesByOrder);
            if (_completedMemberDutyTypesByOrder == null)
            {
                _completedMemberDutyTypesByOrder = new Dictionary<string, List<int>>();
            }

            dataStore.SyncData("_roamingOrderParties", ref _roamingOrderParties);
            if (_roamingOrderParties == null)
            {
                _roamingOrderParties = new Dictionary<string, string>();
            }

            dataStore.SyncData("_orderBattleContexts", ref _orderBattleContexts);
            if (_orderBattleContexts == null)
            {
                _orderBattleContexts = new Dictionary<string, string>();
            }

            dataStore.SyncData("_orderGrandmasters", ref _orderGrandmasters);
            if (_orderGrandmasters == null)
            {
                _orderGrandmasters = new Dictionary<string, Hero>();
            }

            bool organizationRegistryWasSaved = dataStore.SyncData("_orderOrganizationClans", ref _orderOrganizationClans);
            if (dataStore.IsLoading && !organizationRegistryWasSaved)
            {
                _unsupportedLegacyOrganizationSave = true;
            }
            if (_orderOrganizationClans == null)
            {
                _orderOrganizationClans = new Dictionary<string, Clan>();
            }

            dataStore.SyncData("_roamingPartiesByOrder", ref _roamingPartiesByOrder);
            if (_roamingPartiesByOrder == null)
            {
                _roamingPartiesByOrder = new Dictionary<string, List<string>>();
            }

            dataStore.SyncData("_pendingErrantPartyOrders", ref _pendingErrantPartyOrders);
            if (_pendingErrantPartyOrders == null)
            {
                _pendingErrantPartyOrders = new Dictionary<string, string>();
            }

            // Migrazione da vecchio _roamingOrderParties
            if (_roamingOrderParties.Count > 0)
            {
                foreach (var kvp in _roamingOrderParties)
                {
                    if (!string.IsNullOrEmpty(kvp.Value))
                    {
                        if (!_roamingPartiesByOrder.ContainsKey(kvp.Key))
                        {
                            _roamingPartiesByOrder[kvp.Key] = new List<string>();
                        }
                        if (!_roamingPartiesByOrder[kvp.Key].Contains(kvp.Value))
                        {
                            _roamingPartiesByOrder[kvp.Key].Add(kvp.Value);
                        }
                    }
                }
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

            dataStore.SyncData("_celebratedRanks", ref _celebratedRanks!);
            if (_celebratedRanks == null)
            {
                _celebratedRanks = new Dictionary<string, int>();
            }

            dataStore.SyncData("_boardRefreshTimeByOrder", ref _boardRefreshTimeByOrder);
            if (_boardRefreshTimeByOrder == null)
            {
                _boardRefreshTimeByOrder = new Dictionary<string, CampaignTime>();
            }

            dataStore.SyncData("_questTypeCooldowns", ref _questTypeCooldowns);
            if (_questTypeCooldowns == null)
            {
                _questTypeCooldowns = new Dictionary<string, CampaignTime>();
            }

            dataStore.SyncData("_lastChapterTournamentRewardTime", ref _lastChapterTournamentRewardTime);
            if (_lastChapterTournamentRewardTime == null)
            {
                _lastChapterTournamentRewardTime = new Dictionary<string, CampaignTime>();
            }

            dataStore.SyncData("_questBoardOffers", ref _questBoardOffers);
            if (_questBoardOffers == null)
            {
                _questBoardOffers = new Dictionary<string, OrderQuestData>();
            }
        }

        #region Public Chapter Query & Management API

        public IReadOnlyDictionary<string, SettlementChapterData> Chapters => _chapters;
        public IReadOnlyDictionary<string, int> OrderFavor => _orderFavor;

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

        private bool HasChapterOrBuilding(Settlement? settlement)
        {
            return settlement != null && (HasChapter(settlement) || KnighthoodBuildingManager.Instance.HasChapterBuilding(settlement));
        }

        private int CountChapterSitesOwnedBy(Clan? clan)
        {
            if (clan == null) return 0;
            return Settlement.All.Count(settlement =>
                settlement.OwnerClan == clan && HasChapterOrBuilding(settlement));
        }

        private static int GetChapterCardLimitForClan(Clan? clan)
        {
            if (clan == null || clan.Tier < 3) return 0;
            if (clan.Tier == 3) return 1;
            if (clan.Tier == 4) return 2;
            return 3;
        }

        private bool HasChapterCardCapacity(Clan? clan)
        {
            return clan != null && CountChapterSitesOwnedBy(clan) < GetChapterCardLimitForClan(clan);
        }

        private bool CanGrantChapterCard(Clan? clan, Settlement? settlement)
        {
            return clan != null && settlement?.OwnerClan == clan &&
                   !HasChapterOrBuilding(settlement) && HasChapterCardCapacity(clan);
        }

        private static bool IsOrderEligibleForChapter(KnighthoodOrder? order, Settlement? settlement)
        {
            return KnighthoodBuildingManager.CanOrderHaveChapterInSettlement(order, settlement);
        }

        private List<string> GetPlayerCharterRequirementFailures(
            Settlement settlement,
            KnighthoodOrder order,
            out int requiredGold,
            out int requiredInfluence)
        {
            var failures = new List<string>();
            var settings = KnighthoodOrderSettings.Instance;
            float goldMultiplier = settings?.FoundingGoldCostMultiplier ?? 1f;
            float influenceMultiplier = settings?.FoundingInfluenceCostMultiplier ?? 1f;
            requiredGold = Math.Max(0, (int)(order.Requirements.GoldCost * goldMultiplier));
            requiredInfluence = Math.Max(0, (int)(order.Requirements.InfluenceCost * influenceMultiplier));

            if (!IsOrderEligibleForChapter(order, settlement)) failures.Add(BkoText.S("bko_charter_fail_ineligible", "This order cannot found a chapter in this settlement."));
            if (settlement.OwnerClan != Clan.PlayerClan) failures.Add(BkoText.S("bko_charter_fail_not_owner", "Your clan must own this settlement."));
            if (HasChapterOrBuilding(settlement)) failures.Add(BkoText.S("bko_charter_fail_already_has_chapter", "This settlement already has a chapter or chapterhouse project."));
            if (!HasChapterCardCapacity(Clan.PlayerClan))
            {
                int current = CountChapterSitesOwnedBy(Clan.PlayerClan);
                int limit = GetChapterCardLimitForClan(Clan.PlayerClan);
                failures.Add(BkoText.S("bko_charter_fail_limit_reached", "Your clan has reached its chapter charter limit ({CURRENT}/{LIMIT}).", ("CURRENT", current), ("LIMIT", limit)));
            }
            if (Clan.PlayerClan.Tier < order.Requirements.MinClanTier)
                failures.Add(BkoText.S("bko_charter_fail_clan_tier", "Clan Tier {MIN_TIER}+ required.", ("MIN_TIER", order.Requirements.MinClanTier)));
            if (settlement.IsTown && settlement.Town!.Security < order.Requirements.MinSettlementSecurity)
                failures.Add(BkoText.S("bko_charter_fail_security", "Security {MIN_SECURITY}+ required.", ("MIN_SECURITY", $"{order.Requirements.MinSettlementSecurity:0}")));

            int currentRelation = GetOrderRelation(order);
            int requiredRelation = order.Requirements.MinRelation;
            if (currentRelation < requiredRelation)
                failures.Add(BkoText.S("bko_charter_fail_relation", "Relation {CURRENT_REL}/{REQ_REL} with the order required.", ("CURRENT_REL", currentRelation), ("REQ_REL", requiredRelation)));
            if (Hero.MainHero == null || Hero.MainHero.Gold < requiredGold)
                failures.Add(BkoText.S("bko_charter_fail_gold", "{REQ_GOLD} Gold required.", ("REQ_GOLD", requiredGold)));
            if (Clan.PlayerClan.Influence < requiredInfluence)
                failures.Add(BkoText.S("bko_charter_fail_influence", "{REQ_INFLUENCE} Influence required.", ("REQ_INFLUENCE", requiredInfluence)));

            return failures;
        }

        public int GetOrderFavor(string orderId)
        {
            if (string.IsNullOrEmpty(orderId)) return 0;
            return _orderFavor.TryGetValue(orderId, out int favor) ? favor : 0;
        }

        public bool IsMember(string orderId)
        {
            return !string.IsNullOrWhiteSpace(orderId) &&
                   string.Equals(_activePlayerOrderId, orderId, StringComparison.OrdinalIgnoreCase);
        }

        public string ActivePlayerOrderId => _activePlayerOrderId;

        public int GetOrderRankPoints(string orderId)
        {
            return !string.IsNullOrWhiteSpace(orderId) && _orderRankPoints.TryGetValue(orderId, out int points)
                ? Math.Max(0, points)
                : 0;
        }

        public int GetPlayerProgressionRank(string orderId)
        {
            if (!IsMember(orderId)) return 0;
            return _celebratedRanks.TryGetValue(orderId, out int val) ? Math.Max(1, Math.Min(5, val)) : 1;
        }

        public int GetNextRankPointsCap(string orderId)
        {
            int currentRank = GetPlayerProgressionRank(orderId);
            if (currentRank <= 0) return 0;
            if (currentRank >= 5)
            {
                return KnighthoodOrderManager.Instance.Progression.TryGetValue(5, out var maxProg) ? maxProg.RankPointsRequired : 520;
            }
            if (KnighthoodOrderManager.Instance.Progression.TryGetValue(currentRank + 1, out var nextProg))
            {
                return nextProg.RankPointsRequired;
            }
            return 520;
        }

        public int GetOrderFavorCap(string orderId)
        {
            return 0;
        }

        public void AddRankPoints(string orderId, int amount)
        {
            if (!IsMember(orderId) || amount <= 0) return;
            int currentPoints = GetOrderRankPoints(orderId);
            int nextCap = GetNextRankPointsCap(orderId);
            int newPoints = Math.Min(nextCap, (int)Math.Min(int.MaxValue, (long)currentPoints + amount));
            _orderRankPoints[orderId] = newPoints;

            if (newPoints >= nextCap && currentPoints < nextCap)
            {
                int currentRank = GetPlayerProgressionRank(orderId);
                if (currentRank < 5)
                {
                    int targetRank = currentRank + 1;
                    var order = KnighthoodOrderManager.Instance.GetOrderById(orderId);
                    string orderName = order?.Name.ToString() ?? orderId;
                    string targetRankTitle = GetRankTitle(targetRank);

                    var infoManager = Campaign.Current?.CampaignInformationManager;
                    if (infoManager != null)
                    {
                        bool alreadyShown = infoManager.InformationDataExists<OrderTrialReadyMapNotification>(
                            n => string.Equals(n.OrderId, orderId, StringComparison.OrdinalIgnoreCase) && n.TargetRank == targetRank);
                        if (!alreadyShown)
                        {
                            var desc = BkoText.T(
                                "bko_map_notif_trial_ready_desc",
                                "You have earned enough honor in {ORDER_NAME} to attempt the investiture trial for {RANK_TITLE}. Speak with a Preceptor at any Chapterhouse.",
                                ("ORDER_NAME", orderName),
                                ("RANK_TITLE", targetRankTitle));
                            infoManager.NewMapNoticeAdded(new OrderTrialReadyMapNotification(orderId, targetRank, desc));
                        }
                    }
                }
            }
        }

        public void SetPlayerInvestedRank(string orderId, int newRank, IReadOnlyList<string>? deliveredItems = null)
        {
            if (string.IsNullOrWhiteSpace(orderId)) return;
            newRank = Math.Max(1, Math.Min(5, newRank));
            _celebratedRanks[orderId] = newRank;
            InvalidateChapterQuestBoard(orderId);

            if (KnighthoodOrderManager.Instance.Progression.TryGetValue(newRank, out var prog))
            {
                if (GetOrderRankPoints(orderId) < prog.RankPointsRequired)
                {
                    _orderRankPoints[orderId] = prog.RankPointsRequired;
                }
            }

            float renownGain = newRank switch
            {
                2 => 10f,
                3 => 25f,
                4 => 50f,
                5 => 100f,
                _ => 5f
            };

            GainRenownAction.Apply(Hero.MainHero, renownGain, false);
            MobileParty.MainParty.RecentEventsMorale += 10f;

            var order = KnighthoodOrderManager.Instance.GetOrderById(orderId);
            string orderName = order?.Name.ToString() ?? orderId;
            string rankTitle = GetRankTitle(newRank);

            var infoManager = Campaign.Current?.CampaignInformationManager;
            if (infoManager != null)
            {
                TextObject desc = deliveredItems != null && deliveredItems.Count > 0
                    ? BkoText.T(
                        "bko_map_notif_rank_promoted_desc_reward",
                        "You have been invested as {RANK_TITLE} of {ORDER_NAME} (+{RENOWN} renown, +10 morale). Added to your inventory: {ITEMS}.",
                        ("RANK_TITLE", rankTitle),
                        ("ORDER_NAME", orderName),
                        ("RENOWN", renownGain.ToString("F0")),
                        ("ITEMS", string.Join(", ", deliveredItems)))
                    : BkoText.T(
                        "bko_map_notif_rank_promoted_desc",
                        "You have been invested as {RANK_TITLE} of {ORDER_NAME} (+{RENOWN} renown, +10 morale).",
                        ("RANK_TITLE", rankTitle),
                        ("ORDER_NAME", orderName),
                        ("RENOWN", renownGain.ToString("F0")));
                infoManager.NewMapNoticeAdded(new OrderRankPromotedMapNotification(orderId, newRank, desc));
            }
        }

        public void RecordCompletedMemberDuty(string orderId, OrderQuestType type)
        {
            if (string.IsNullOrEmpty(orderId)) return;
            if (!_completedMemberDutyTypesByOrder.TryGetValue(orderId, out var list))
            {
                list = new List<int>();
                _completedMemberDutyTypesByOrder[orderId] = list;
            }
            if (!list.Contains((int)type))
            {
                list.Add((int)type);
            }
        }

        public int GetCompletedMemberDutyTypeCount(string orderId)
        {
            if (!string.IsNullOrEmpty(orderId) && _completedMemberDutyTypesByOrder.TryGetValue(orderId, out var list))
            {
                return list.Count;
            }
            return 0;
        }

        public bool IsBannedFromOrder(string orderId)
        {
            return !string.IsNullOrEmpty(orderId) && _bannedOrderIds != null && _bannedOrderIds.Contains(orderId);
        }

        public void LeaveOrderWithPermanentBan(KnighthoodOrder order)
        {
            if (order == null) return;
            if (_bannedOrderIds == null) _bannedOrderIds = new List<string>();
            if (!_bannedOrderIds.Contains(order.Id))
            {
                _bannedOrderIds.Add(order.Id);
            }

            if (IsMember(order.Id))
            {
                _activePlayerOrderId = string.Empty;
            }
            _orderRankPoints[order.Id] = 0;
            _celebratedRanks[order.Id] = 0;
            InvalidateChapterQuestBoard(order.Id);

            var activeQuest = GetActiveOrderQuest(order.Id);
            if (activeQuest != null)
            {
                activeQuest.CompleteQuestWithFail();
            }

            Hero? gm = GetRegisteredGrandmaster(order) ?? GetOrCreateGrandmaster(order);
            if (gm != null)
            {
                ChangeRelationAction.ApplyPlayerRelation(gm, -50);
            }
            if (Clan.PlayerClan != null)
            {
                Clan.PlayerClan.AddRenown(-50);
            }

            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S("bko_msg_order_permanently_banned", "[Knighthood Orders] You have broken the sacred vows of {ORDER_NAME}. You are permanently banished from all chapters of the Order (-50 renown, -50 relation with the Grandmaster).",
                    ("ORDER_NAME", order.Name)),
                Color.FromUint(0xFFFF2222)));
        }

        public int AwardFavor(string orderId, int requested)
        {
            return 0;
        }

        public bool TrySpendFavor(string orderId, int amount)
        {
            return amount <= 0;
        }

        internal void RestoreServiceFavor(string orderId, int balance)
        {
        }

        public bool TryJoinOrder(KnighthoodOrder order, out string reason)
        {
            reason = string.Empty;
            if (order == null) { reason = BkoText.S("bko_join_fail_unavailable", "Order is unavailable."); return false; }
            if (IsBannedFromOrder(order.Id))
            {
                reason = BkoText.S("bko_join_fail_banned", "You have been permanently banished from this order.");
                return false;
            }
            if (KnighthoodOrderManager.Instance.Progression.Count != 5)
            { reason = BkoText.S("bko_join_fail_config", "The order's progression is not configured."); return false; }
            if (!string.IsNullOrEmpty(_activePlayerOrderId)) { reason = BkoText.S("bko_join_fail_already_member", "You already belong to a knighthood order."); return false; }
            if (Clan.PlayerClan == null || Clan.PlayerClan.Tier < order.MembershipRequirements.MinClanTier)
            { reason = BkoText.S("bko_charter_fail_clan_tier", "Clan Tier {MIN_TIER}+ required.", ("MIN_TIER", order.MembershipRequirements.MinClanTier)); return false; }
            int relation = GetOrderRelation(order);
            if (relation < order.MembershipRequirements.MinRelation)
            { reason = BkoText.S("bko_charter_fail_relation", "Relation {CURRENT_REL}/{REQ_REL} with the order required.", ("CURRENT_REL", relation), ("REQ_REL", order.MembershipRequirements.MinRelation)); return false; }

            _activePlayerOrderId = order.Id;
            _orderRankPoints[order.Id] = 0;
            _celebratedRanks[order.Id] = 1;
            InvalidateChapterQuestBoard(order.Id);
            _nextOrderFavorPaymentTime[order.Id] = CampaignTime.DaysFromNow(7f);
            if (!_orderFavor.ContainsKey(order.Id)) _orderFavor[order.Id] = 0;
            _orderFavor[order.Id] = Math.Min(_orderFavor[order.Id], GetOrderFavorCap(order.Id));
            CampaignDiagnosticsLogger.Log("membership_joined", new
            {
                order_id = order.Id,
                hero_id = Hero.MainHero?.StringId,
                clan_tier = Clan.PlayerClan?.Tier,
                relation = relation,
                rank = GetPlayerProgressionRank(order.Id),
                rank_points = GetOrderRankPoints(order.Id),
                favor = GetOrderFavor(order.Id),
                favor_cap = GetOrderFavorCap(order.Id)
            });
            var infoManager = Campaign.Current?.CampaignInformationManager;
            if (infoManager != null)
            {
                string rankTitle = GetRankTitle(1);
                var desc = BkoText.T(
                    "bko_map_notif_joined_desc",
                    "You have sworn your oath to {ORDER_NAME} and joined as {RANK_TITLE}.",
                    ("ORDER_NAME", order.Name),
                    ("RANK_TITLE", rankTitle));
                infoManager.NewMapNoticeAdded(new OrderRankPromotedMapNotification(order.Id, 1, desc));
            }
            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S("bko_msg_order_joined", "[Knighthood Orders] You have joined {ORDER_NAME} as {RANK_TITLE}.",
                    ("ORDER_NAME", order.Name),
                    ("RANK_TITLE", GetRankTitle(1))),
                Color.FromUint(0xFF33CC33)));
            reason = BkoText.S("bko_join_success", "Joined.");
            return true;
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

        public void SetOrderFavor(string orderId, int amount)
        {
            if (string.IsNullOrEmpty(orderId)) return;
            int newFavor = Math.Max(0, amount);
            _orderFavor[orderId] = newFavor;
            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] Favor with {orderId} set to {newFavor}",
                Color.FromUint(0xFF33CC33)));
        }

        public List<string> DeliverInvestitureReward(KnighthoodOrder order, int newRank)
        {
            var deliveredNames = new List<string>();
            if (order == null || !order.InvestitureRewards.TryGetValue(newRank, out var reward)) return deliveredNames;

            var item = MBObjectManager.Instance.GetObject<ItemObject>(reward.ItemId);
            if (item != null)
            {
                ItemModifier? modifier = null;
                if (reward.Quality != ItemQuality.Common && item.ItemComponent?.ItemModifierGroup != null)
                {
                    var modifiers = item.ItemComponent.ItemModifierGroup.GetModifiersBasedOnQuality(reward.Quality);
                    if (modifiers != null && modifiers.Count > 0)
                    {
                        modifier = modifiers[0];
                    }
                }
                var element = new EquipmentElement(item, modifier);
                MobileParty.MainParty?.ItemRoster?.AddToCounts(element, 1);
                string displayName = element.GetModifiedItemName().ToString();
                if (!string.IsNullOrEmpty(reward.AttributeId))
                {
                    string attrName = Patches.OrderRelicAttributeHelper.ResolveAttributeDisplayName(reward.AttributeId);
                    displayName = $"{displayName} (+1 {attrName})";
                }
                deliveredNames.Add(displayName);
                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S("bko_msg_investiture_reward_received", "[Knighthood Orders] You received {ITEM_NAME} as an investiture reward.", ("ITEM_NAME", displayName)),
                    Color.FromUint(0xFF33CC33)));
            }

            if (!string.IsNullOrEmpty(reward.SecondaryItemId))
            {
                var secItem = MBObjectManager.Instance.GetObject<ItemObject>(reward.SecondaryItemId);
                if (secItem != null)
                {
                    ItemModifier? secMod = null;
                    if (reward.Quality != ItemQuality.Common && secItem.ItemComponent?.ItemModifierGroup != null)
                    {
                        var secModifiers = secItem.ItemComponent.ItemModifierGroup.GetModifiersBasedOnQuality(reward.Quality);
                        if (secModifiers != null && secModifiers.Count > 0)
                        {
                            secMod = secModifiers[0];
                        }
                    }
                    var secElement = new EquipmentElement(secItem, secMod);
                    MobileParty.MainParty?.ItemRoster?.AddToCounts(secElement, 1);
                    string secDisplayName = secElement.GetModifiedItemName().ToString();
                    deliveredNames.Add(secDisplayName);
                    InformationManager.DisplayMessage(new InformationMessage(
                        BkoText.S("bko_msg_investiture_reward_received", "[Knighthood Orders] You received {ITEM_NAME} as an investiture reward.", ("ITEM_NAME", secDisplayName)),
                        Color.FromUint(0xFF33CC33)));
                }
            }

            return deliveredNames;
        }

        public void CompleteInvestiturePromotion(KnighthoodOrder order, int newRank, bool showPopup = true)
        {
            if (order == null) return;

            var deliveredItems = DeliverInvestitureReward(order, newRank);
            SetPlayerInvestedRank(order.Id, newRank, deliveredItems);

            if (!showPopup) return;

            string rankTitle = GetRankTitle(newRank);
            float renownGain = newRank switch
            {
                2 => 10f,
                3 => 25f,
                4 => 50f,
                5 => 100f,
                _ => 5f
            };

            string title = BkoText.S(
                "bko_investiture_popup_title",
                "Trial Passed — {RANK_TITLE}",
                ("RANK_TITLE", rankTitle));

            string body = deliveredItems.Count > 0
                ? BkoText.S(
                    "bko_investiture_popup_body_reward",
                    "You have passed the investiture trial and been elevated to {RANK_TITLE} of {ORDER_NAME} (+{RENOWN} renown, +10 morale).\n\nAdded to your inventory:\n• {ITEMS}",
                    ("RANK_TITLE", rankTitle),
                    ("ORDER_NAME", order.Name),
                    ("RENOWN", renownGain.ToString("F0")),
                    ("ITEMS", string.Join("\n• ", deliveredItems)))
                : BkoText.S(
                    "bko_investiture_popup_body",
                    "You have passed the investiture trial and been elevated to {RANK_TITLE} of {ORDER_NAME} (+{RENOWN} renown, +10 morale).",
                    ("RANK_TITLE", rankTitle),
                    ("ORDER_NAME", order.Name),
                    ("RENOWN", renownGain.ToString("F0")));

            var inquiry = new InquiryData(
                title,
                body,
                isAffirmativeOptionShown: true,
                isNegativeOptionShown: false,
                affirmativeText: BkoText.S("bko_close", "Close"),
                negativeText: string.Empty,
                affirmativeAction: null,
                negativeAction: null);

            if (Campaign.Current?.ConversationManager?.IsConversationInProgress == true)
            {
                _pendingInvestitureInquiry = inquiry;
            }
            else
            {
                InformationManager.ShowInquiry(inquiry, pauseGameActiveState: true);
            }
        }

        public void SetPlayerRank(string orderId, int targetProgressionRank)
        {
            if (string.IsNullOrWhiteSpace(orderId)) return;
            if (targetProgressionRank <= 0)
            {
                if (IsMember(orderId)) _activePlayerOrderId = string.Empty;
                _orderRankPoints[orderId] = 0;
                _celebratedRanks[orderId] = 0;
                InvalidateChapterQuestBoard(orderId);
                return;
            }

            _activePlayerOrderId = orderId;
            _celebratedRanks[orderId] = Math.Max(1, Math.Min(5, targetProgressionRank));
            var progression = KnighthoodOrderManager.Instance.Progression;
            _orderRankPoints[orderId] = progression.TryGetValue(targetProgressionRank, out var definition)
                ? definition.RankPointsRequired
                : 0;
            InvalidateChapterQuestBoard(orderId);
        }

        public void ResetOrderCooldowns(string orderId)
        {
            if (string.IsNullOrWhiteSpace(orderId)) return;

            _orderRequisitionQuotaKnights[orderId] = 0;
            _orderRequisitionQuotaBulwarks[orderId] = 0;
            _seasonQuotaResetTime[orderId] = CampaignTime.Zero;

            string prefix = orderId + "_";
            var keysToRemove = _questTypeCooldowns.Keys
                .Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .ToList();
            foreach (string key in keysToRemove)
            {
                _questTypeCooldowns.Remove(key);
            }
        }

        #region Grandmaster & Diplomatic Relation System

        public IReadOnlyDictionary<string, Hero> OrderGrandmasters => _orderGrandmasters;
        public IReadOnlyDictionary<string, Clan> OrderOrganizationClans => _orderOrganizationClans;

        /// <summary>
        /// Reads the currently registered organization without creating campaign objects.
        /// </summary>
        public Clan? GetOrderOrganizationClan(KnighthoodOrder? order)
        {
            if (order == null || string.IsNullOrWhiteSpace(order.Id)) return null;
            return _orderOrganizationClans.TryGetValue(order.Id, out Clan? clan) ? clan : null;
        }

        /// <summary>
        /// Reads the current Grandmaster without triggering the creation fallback.
        /// </summary>
        public Hero? GetRegisteredGrandmaster(KnighthoodOrder? order)
        {
            if (order == null || string.IsNullOrWhiteSpace(order.Id)) return null;
            return _orderGrandmasters.TryGetValue(order.Id, out Hero? hero) ? hero : null;
        }

        private sealed class GrandmasterProfile
        {
            public Dictionary<SkillObject, int> Skills { get; } = new();
            public Dictionary<SkillObject, int> Focus { get; } = new();
            public Dictionary<CharacterAttribute, int> Attributes { get; } = new();
            public Dictionary<TraitObject, int> Traits { get; } = new();
            public List<PerkObject> Perks { get; } = new();
            public int Level { get; set; }
            public int TotalXp { get; set; }
            public int UnspentFocusPoints { get; set; }
            public int UnspentAttributePoints { get; set; }
        }

        private sealed class PendingGrandmasterSuccession
        {
            public KnighthoodOrder Order { get; init; } = null!;
            public Clan Organization { get; init; } = null!;
            public Hero FormerGrandmaster { get; init; } = null!;
            public Hero Successor { get; init; } = null!;
            public GrandmasterProfile Profile { get; init; } = null!;
            public int PlayerRelation { get; init; }
            public string Cause { get; init; } = string.Empty;
        }

        private static GrandmasterProfile CaptureGrandmasterProfile(Hero hero)
        {
            var profile = new GrandmasterProfile
            {
                Level = hero.Level,
                TotalXp = hero.HeroDeveloper.TotalXp,
                UnspentFocusPoints = hero.HeroDeveloper.UnspentFocusPoints,
                UnspentAttributePoints = hero.HeroDeveloper.UnspentAttributePoints
            };
            foreach (SkillObject skill in Skills.All)
            {
                profile.Skills[skill] = hero.GetSkillValue(skill);
                profile.Focus[skill] = hero.HeroDeveloper.GetFocus(skill);
            }
            foreach (CharacterAttribute attribute in Attributes.All)
                profile.Attributes[attribute] = hero.GetAttributeValue(attribute);
            foreach (TraitObject trait in TraitObject.All)
                profile.Traits[trait] = hero.GetTraitLevel(trait);
            foreach (PerkObject perk in PerkObject.All)
            {
                if (hero.GetPerkValue(perk)) profile.Perks.Add(perk);
            }
            return profile;
        }

        private static void RestoreGrandmasterProfile(Hero hero, GrandmasterProfile profile)
        {
            HeroDeveloper developer = hero.HeroDeveloper;
            foreach (KeyValuePair<CharacterAttribute, int> item in profile.Attributes)
            {
                int current = hero.GetAttributeValue(item.Key);
                if (current > item.Value) developer.RemoveAttribute(item.Key, current - item.Value);
                else if (current < item.Value) developer.AddAttribute(item.Key, item.Value - current, checkUnspentPoints: false);
            }
            foreach (KeyValuePair<SkillObject, int> item in profile.Focus)
            {
                int current = developer.GetFocus(item.Key);
                if (current > item.Value) developer.RemoveFocus(item.Key, current - item.Value);
                else if (current < item.Value) developer.AddFocus(item.Key, item.Value - current, checkUnspentFocusPoints: false);
            }
            foreach (KeyValuePair<SkillObject, int> item in profile.Skills)
                developer.SetInitialSkillLevel(item.Key, item.Value);
            foreach (KeyValuePair<TraitObject, int> item in profile.Traits)
                hero.SetTraitLevel(item.Key, item.Value);

            hero.ClearPerks();
            foreach (PerkObject perk in profile.Perks)
                developer.AddPerk(perk);

            hero.Level = profile.Level;
            developer.SetInitialLevel(profile.Level);
            developer.UnspentFocusPoints = profile.UnspentFocusPoints;
            developer.UnspentAttributePoints = profile.UnspentAttributePoints;
        }

        private static bool GrandmasterProfilesMatch(GrandmasterProfile expected, Hero actual)
        {
            if (actual.Level != expected.Level || actual.HeroDeveloper.UnspentFocusPoints != expected.UnspentFocusPoints ||
                actual.HeroDeveloper.UnspentAttributePoints != expected.UnspentAttributePoints)
                return false;
            if (expected.Skills.Any(item => actual.GetSkillValue(item.Key) != item.Value) ||
                expected.Focus.Any(item => actual.HeroDeveloper.GetFocus(item.Key) != item.Value) ||
                expected.Attributes.Any(item => actual.GetAttributeValue(item.Key) != item.Value) ||
                expected.Traits.Any(item => actual.GetTraitLevel(item.Key) != item.Value))
                return false;
            return expected.Perks.All(actual.GetPerkValue) &&
                   PerkObject.All.Where(perk => actual.GetPerkValue(perk)).All(expected.Perks.Contains);
        }

        private static object DescribeGrandmasterProfile(GrandmasterProfile profile)
        {
            return new
            {
                profile.Level,
                profile.TotalXp,
                profile.UnspentFocusPoints,
                profile.UnspentAttributePoints,
                skills = profile.Skills.Select(item => new { id = item.Key.StringId, value = item.Value }),
                focus = profile.Focus.Select(item => new { id = item.Key.StringId, value = item.Value }),
                attributes = profile.Attributes.Select(item => new { id = item.Key.StringId, value = item.Value }),
                traits = profile.Traits.Select(item => new { id = item.Key.StringId, value = item.Value }),
                perks = profile.Perks.Select(perk => perk.StringId)
            };
        }

        private void OnBeforeHeroKilled(Hero victim, Hero killer, KillCharacterAction.KillCharacterActionDetail detail, bool showNotification)
        {
            if (victim == null || victim == Hero.MainHero) return;
            KnighthoodOrder? order = _orderGrandmasters.FirstOrDefault(item => item.Value == victim)
                .Key is string orderId ? KnighthoodOrderManager.Instance.GetOrderById(orderId) : null;
            if (order == null || !_orderOrganizationClans.TryGetValue(order.Id, out Clan? organization) ||
                organization == null || organization.Leader != victim || organization.IsEliminated ||
                _grandmasterSuccessionsInProgress.Contains(order.Id))
                return;

            _grandmasterSuccessionsInProgress.Add(order.Id);
            GrandmasterProfile profile;
            int playerRelation;
            try
            {
                profile = CaptureGrandmasterProfile(victim);
                playerRelation = Hero.MainHero == null ? 0 : CharacterRelationManager.GetHeroRelation(Hero.MainHero, victim);
            }
            catch (Exception ex)
            {
                _grandmasterSuccessionsInProgress.Remove(order.Id);
                CampaignDiagnosticsLogger.Log("grandmaster_succession_failed", new
                {
                    order = order.Id,
                    clan = organization.StringId,
                    victim = victim.StringId,
                    cause = detail.ToString(),
                    phase = "snapshot",
                    error = ex.ToString()
                });
                return;
            }
            CampaignDiagnosticsLogger.Log("grandmaster_succession_started", new
            {
                order = order.Id,
                clan = organization.StringId,
                victim = victim.StringId,
                killer = killer?.StringId,
                cause = detail.ToString(),
                player_relation_before = playerRelation,
                profile = DescribeGrandmasterProfile(profile)
            });

            Hero? successor = null;
            try
            {
                Settlement? home = Settlement.All.FirstOrDefault(s => s.IsTown && s.Culture?.StringId == order.CultureId)
                    ?? Settlement.All.FirstOrDefault(s => s.IsCastle && s.Culture?.StringId == order.CultureId)
                    ?? victim.CurrentSettlement
                    ?? Settlement.All.FirstOrDefault(s => s.IsTown);
                CharacterObject? template = !string.IsNullOrEmpty(order.PreceptorId)
                    ? MBObjectManager.Instance?.GetObject<CharacterObject>(order.PreceptorId)
                    : null;
                template ??= victim.CharacterObject;
                if (home == null || template == null)
                    throw new InvalidOperationException("Successor home settlement or character template is unavailable.");

                successor = HeroCreator.CreateSpecialHero(template, home, organization, null, 48);
                NameGenerator.Current.GenerateHeroNameAndHeroFullName(successor, out TextObject firstName, out TextObject fullName, useDeterministicValues: false);
                fullName = successor.IsFemale
                    ? new TextObject("{=bko_grandmistress_titled_name}Grandmistress {FIRST_NAME}")
                    : new TextObject("{=bko_grandmaster_titled_name}Grandmaster {FIRST_NAME}");
                fullName.SetTextVariable("FIRST_NAME", firstName);
                if (fullName.ToString() == victim.Name.ToString())
                {
                    fullName = new TextObject("{=bko_grandmaster_successor_name}Grandmaster {FIRST_NAME} the Successor");
                    fullName.SetTextVariable("FIRST_NAME", firstName);
                }
                successor.SetName(fullName, firstName);
                successor.ChangeState(Hero.CharacterStates.Active);
                EnterSettlementAction.ApplyForCharacterOnly(successor, home);
                RestoreGrandmasterProfile(successor, profile);
                if (Hero.MainHero != null)
                    CharacterRelationManager.SetHeroRelation(Hero.MainHero, successor, playerRelation);

                organization.SetLeader(successor);
                _orderGrandmasters[order.Id] = successor;
                var pending = new PendingGrandmasterSuccession
                {
                    Order = order,
                    Organization = organization,
                    FormerGrandmaster = victim,
                    Successor = successor,
                    Profile = profile,
                    PlayerRelation = playerRelation,
                    Cause = detail.ToString()
                };
                _pendingGrandmasterSuccessions[order.Id] = pending;
                CampaignEventDispatcher.Instance.OnClanLeaderChanged(victim, successor);
                CampaignDiagnosticsLogger.Log("grandmaster_succession_assigned", new
                {
                    order = order.Id,
                    clan = organization.StringId,
                    victim = victim.StringId,
                    successor = successor.StringId,
                    successor_name = successor.Name.ToString(),
                    player_relation_after = Hero.MainHero == null ? 0 : CharacterRelationManager.GetHeroRelation(Hero.MainHero, successor),
                    profile_matches = GrandmasterProfilesMatch(profile, successor)
                });
            }
            catch (Exception ex)
            {
                if (successor != null && successor.IsAlive && successor.Clan == organization)
                {
                    bool needsLeaderChangeEvent = organization.Leader != successor;
                    if (needsLeaderChangeEvent) organization.SetLeader(successor);
                    _orderGrandmasters[order.Id] = successor;
                    _pendingGrandmasterSuccessions[order.Id] = new PendingGrandmasterSuccession
                    {
                        Order = order,
                        Organization = organization,
                        FormerGrandmaster = victim,
                        Successor = successor,
                        Profile = profile,
                        PlayerRelation = playerRelation,
                        Cause = detail.ToString()
                    };
                    if (needsLeaderChangeEvent)
                        CampaignEventDispatcher.Instance.OnClanLeaderChanged(victim, successor);
                }
                else
                {
                    _grandmasterSuccessionsInProgress.Remove(order.Id);
                }
                CampaignDiagnosticsLogger.Log("grandmaster_succession_failed", new
                {
                    order = order.Id,
                    clan = organization.StringId,
                    victim = victim.StringId,
                    cause = detail.ToString(),
                    phase = "before_hero_killed",
                    error = ex.ToString()
                });
                Debug.Print($"[BKO] Successione fallita per {order.Id}; la morte vanilla prosegue: {ex.Message}");
            }
        }

        private void OnHeroKilled(Hero victim, Hero killer, KillCharacterAction.KillCharacterActionDetail detail, bool showNotification)
        {
            string? orderId = _pendingGrandmasterSuccessions
                .FirstOrDefault(item => item.Value.FormerGrandmaster == victim).Key;
            if (string.IsNullOrEmpty(orderId) || !_pendingGrandmasterSuccessions.TryGetValue(orderId, out PendingGrandmasterSuccession? pending)) return;

            bool relationMatches = Hero.MainHero == null ||
                CharacterRelationManager.GetHeroRelation(Hero.MainHero, pending.Successor) == pending.PlayerRelation;
            bool valid = !victim.IsAlive && pending.Successor.IsAlive && !pending.Organization.IsEliminated &&
                pending.Organization.Leader == pending.Successor && pending.Successor.Clan == pending.Organization &&
                relationMatches && GrandmasterProfilesMatch(pending.Profile, pending.Successor) &&
                pending.Successor.PartyBelongedTo == null &&
                !_roamingPartiesByOrder.Values.SelectMany(ids => ids)
                    .Any(id => Campaign.Current?.CampaignObjectManager.Find<MobileParty>(id)?.MemberRoster.Contains(pending.Successor.CharacterObject) == true);

            CampaignDiagnosticsLogger.Log(valid ? "grandmaster_succession_completed" : "grandmaster_succession_failed", new
            {
                order = orderId,
                clan = pending.Organization.StringId,
                victim = victim.StringId,
                successor = pending.Successor.StringId,
                cause = pending.Cause,
                post_event_cause = detail.ToString(),
                victim_dead = !victim.IsAlive,
                successor_alive = pending.Successor.IsAlive,
                clan_eliminated = pending.Organization.IsEliminated,
                leader_matches = pending.Organization.Leader == pending.Successor,
                relation_before = pending.PlayerRelation,
                relation_after = Hero.MainHero == null ? 0 : CharacterRelationManager.GetHeroRelation(Hero.MainHero, pending.Successor),
                profile_matches = GrandmasterProfilesMatch(pending.Profile, pending.Successor),
                successor_has_party = pending.Successor.PartyBelongedTo != null,
                result = valid ? "PASS" : "FAIL"
            });
            _pendingGrandmasterSuccessions.Remove(orderId);
            _grandmasterSuccessionsInProgress.Remove(orderId);
        }

        public IReadOnlyList<string> ValidateOrderOrganization(KnighthoodOrder order)
        {
            var failures = new List<string>();
            Clan? clan = GetOrderOrganizationClan(order);
            Hero? grandmaster = GetRegisteredGrandmaster(order);

            if (clan == null)
            {
                failures.Add("organization clan is not registered");
            }
            if (grandmaster == null || !grandmaster.IsAlive)
            {
                failures.Add("registered Grandmaster is missing or dead");
            }
            if (clan != null)
            {
                if (clan.Leader == null || clan.Leader != grandmaster)
                    failures.Add("clan leader does not match the registered Grandmaster");
                if (clan.Kingdom != null) failures.Add("organization clan belongs to a kingdom");
                if (clan.IsRebelClan) failures.Add("organization clan is marked as a rebel clan");
                if (clan.IsBanditFaction) failures.Add("organization clan is marked as a bandit faction");
                if (clan.IsOutlaw) failures.Add("organization clan is marked as an outlaw faction");
            }
            if (grandmaster != null && clan != null && grandmaster.Clan != clan)
                failures.Add("registered Grandmaster belongs to another clan");

            if (clan != null)
            {
                foreach (Clan otherClan in Clan.All)
                {
                    if (otherClan != clan && otherClan.Kingdom != null && clan.IsAtWarWith(otherClan))
                        failures.Add($"organization is at war with kingdom clan {otherClan.StringId}");
                    if (otherClan.IsBanditFaction && otherClan != clan && !clan.IsAtWarWith(otherClan))
                        failures.Add($"organization is not hostile to bandit/deserter clan {otherClan.StringId}");
                }

                if (KnighthoodOrderSettings.Instance?.InterOrderHostility == true)
                {
                    foreach (KnighthoodOrder rivalOrder in KnighthoodOrderManager.Instance.Orders)
                    {
                        if (rivalOrder.Id == order.Id || !AreOrdersRivals(order, rivalOrder)) continue;
                        Clan? rivalClan = GetOrderOrganizationClan(rivalOrder);
                        if (rivalClan != null && !clan.IsAtWarWith(rivalClan))
                            failures.Add($"organization is not hostile to rival Order {rivalOrder.Id}");
                    }
                }
            }

            if (_roamingPartiesByOrder.TryGetValue(order.Id, out List<string>? partyIds))
            {
                foreach (string partyId in partyIds)
                {
                    MobileParty? party = Campaign.Current?.CampaignObjectManager.Find<MobileParty>(partyId);
                    if (party == null || !party.IsActive) continue;
                    if (clan != null && party.ActualClan != clan)
                        failures.Add($"errant party {partyId} is not assigned to the order clan");
                    if (grandmaster != null && party.Owner != grandmaster)
                        failures.Add($"errant party {partyId} owner does not resolve to the current Grandmaster");
                    if (!(party.PartyComponent is ErrantOrderPartyComponent))
                        failures.Add($"errant party {partyId} does not use the successor-aware owner component");
                    if (party.LeaderHero != null)
                        failures.Add($"errant party {partyId} has a party leader; expected a leaderless company");
                    if (grandmaster != null && party.MemberRoster.Contains(grandmaster.CharacterObject))
                        failures.Add($"Grandmaster is present in errant party {partyId} roster");
                }
            }

            foreach (var chapter in _chapters)
            {
                if (chapter.Value == null || string.IsNullOrEmpty(chapter.Value.ActivePatrolPartyId)) continue;
                MobileParty? party = Campaign.Current?.CampaignObjectManager.Find<MobileParty>(chapter.Value.ActivePatrolPartyId);
                Settlement? settlement = Settlement.Find(chapter.Key);
                if (party == null || !party.IsActive || settlement == null) continue;
                KnighthoodOrder? patrolOrder = GetChapterOrder(settlement);
                if (patrolOrder?.Id == order.Id && party.ActualClan != settlement.OwnerClan)
                    failures.Add($"territorial patrol {party.StringId} is not assigned to the settlement owner clan");
            }

            return failures;
        }

        public IReadOnlyList<string> ValidateOrderOrganizations(KnighthoodOrder? order = null)
        {
            var failures = new List<string>();
            IEnumerable<KnighthoodOrder> orders = order == null
                ? KnighthoodOrderManager.Instance.Orders
                : new[] { order };

            foreach (KnighthoodOrder currentOrder in orders)
            {
                IReadOnlyList<string> orderFailures = ValidateOrderOrganization(currentOrder);
                if (orderFailures.Count == 0)
                {
                    CampaignDiagnosticsLogger.Log("organization_validated", new { order = currentOrder.Id });
                    continue;
                }

                failures.AddRange(orderFailures.Select(failure => $"{currentOrder.Id}: {failure}"));
                CampaignDiagnosticsLogger.Log("organization_invariant_failed", new
                {
                    order = currentOrder.Id,
                    failures = orderFailures
                });
            }

            return failures;
        }

        public Hero? GetOrCreateGrandmaster(KnighthoodOrder order)
        {
            if (order == null) return null;

            Clan? organization = EnsureOrderOrganization(order);
            if (organization == null)
            {
                return null;
            }

            return organization.Leader;
        }

        private static Settlement? ResolveGrandmasterHomeSettlement(KnighthoodOrder order)
        {
            if (!string.IsNullOrWhiteSpace(order.GrandmasterSettlementId))
            {
                Settlement? configuredSettlement = Settlement.Find(order.GrandmasterSettlementId);
                if (configuredSettlement != null && (configuredSettlement.IsTown || configuredSettlement.IsCastle))
                {
                    return configuredSettlement;
                }

                Settlement? fallbackSettlement = Settlement.All.FirstOrDefault(s => s.IsTown && s.Culture?.StringId == order.CultureId)
                    ?? Settlement.All.FirstOrDefault(s => s.IsCastle && s.Culture?.StringId == order.CultureId);
                CampaignDiagnosticsLogger.Log("grandmaster_seat_fallback", new
                {
                    order = order.Id,
                    configured_settlement = order.GrandmasterSettlementId,
                    fallback_settlement = fallbackSettlement?.StringId
                });
                return fallbackSettlement;
            }

            return Settlement.All.FirstOrDefault(s => s.IsTown && s.Culture?.StringId == order.CultureId)
                ?? Settlement.All.FirstOrDefault(s => s.IsCastle && s.Culture?.StringId == order.CultureId);
        }

        private Clan? EnsureOrderOrganization(KnighthoodOrder order)
        {
            if (order == null || Campaign.Current == null) return null;
            if (_unsupportedLegacyOrganizationSave)
            {
                CampaignDiagnosticsLogger.Log("organization_legacy_save_unsupported", new { order = order.Id });
                return null;
            }

            if (_orderOrganizationClans.TryGetValue(order.Id, out Clan? registeredClan) && registeredClan != null)
            {
                Hero? registeredGrandmaster = registeredClan.Leader;
                if (registeredGrandmaster != null && registeredGrandmaster.IsAlive &&
                    _orderGrandmasters.TryGetValue(order.Id, out Hero? mappedGrandmaster) && mappedGrandmaster == registeredGrandmaster)
                {
                    return registeredClan;
                }

                CampaignDiagnosticsLogger.Log("organization_invariant_failed", new
                {
                    order = order.Id,
                    clan = registeredClan.StringId,
                    issue = "registered_organization_has_no_matching_live_grandmaster"
                });
                return null;
            }

            Settlement? culturalSettlement = ResolveGrandmasterHomeSettlement(order);
            CultureObject? culture = MBObjectManager.Instance?.GetObject<CultureObject>(order.CultureId);
            string templateId = !string.IsNullOrEmpty(order.PreceptorId) ? order.PreceptorId : "steel_lily_preceptor";
            CharacterObject? template = MBObjectManager.Instance?.GetObject<CharacterObject>(templateId);
            if (culturalSettlement == null || culture == null || template == null)
            {
                CampaignDiagnosticsLogger.Log("organization_creation_failed", new
                {
                    order = order.Id,
                    reason = "missing_required_order_culture_settlement_or_grandmaster_template",
                    cultural_settlement = culturalSettlement?.StringId,
                    culture = culture?.StringId,
                    template = template?.StringId,
                    template_id = templateId
                });
                return null;
            }

            Clan? organizationClan = null;
            Hero? grandmaster = null;
            try
            {
                string clanId = $"bko_order_org_{order.Id}";
                organizationClan = Campaign.Current.CampaignObjectManager.Find<Clan>(clanId);
                if (organizationClan != null)
                {
                    CampaignDiagnosticsLogger.Log("organization_creation_failed", new
                    {
                        order = order.Id,
                        clan = clanId,
                        reason = "unregistered_existing_clan_id"
                    });
                    return null;
                }

                organizationClan = Clan.CreateClan(clanId);
                TextObject clanName = new TextObject("{=bko_errant_clan_name}{ORDER_NAME} Errants");
                clanName.SetTextVariable("ORDER_NAME", order.Name);
                organizationClan.ChangeClanName(clanName, clanName);
                organizationClan.Culture = culture;
                Clan? visualSourceClan = culturalSettlement.OwnerClan;
                organizationClan.Color = visualSourceClan?.Color ?? 0xFFB2B2B2;
                organizationClan.Color2 = visualSourceClan?.Color2 ?? 0xFF4A4A4A;
                Banner? banner = visualSourceClan?.ClanOriginalBanner ?? Clan.PlayerClan?.ClanOriginalBanner;
                if (banner != null) organizationClan.Banner = new Banner(banner);
                OrderBannerService.ApplyToOrganization(order, organizationClan, "creation");

                grandmaster = HeroCreator.CreateSpecialHero(template, culturalSettlement, organizationClan, null, 48);

                string gmName = !string.IsNullOrEmpty(order.GrandmasterName) ? order.GrandmasterName : GetDefaultGrandmasterName(order);
                TextObject nameObj = new TextObject(gmName);
                grandmaster.SetName(nameObj, nameObj);
                grandmaster.ChangeState(Hero.CharacterStates.Active);
                EnterSettlementAction.ApplyForCharacterOnly(grandmaster, culturalSettlement);
                organizationClan.SetLeader(grandmaster);
                InitializeStartingRelation(grandmaster, order);

                _orderOrganizationClans[order.Id] = organizationClan;
                _orderGrandmasters[order.Id] = grandmaster;
                CampaignEventDispatcher.Instance.OnClanCreated(organizationClan, isCompanion: false);
                CampaignDiagnosticsLogger.Log("organization_created", new
                {
                    order = order.Id,
                    clan = organizationClan.StringId,
                    grandmaster = grandmaster.StringId,
                    culture = organizationClan.Culture?.StringId,
                    settlement = culturalSettlement.StringId,
                    kingdom = organizationClan.Kingdom?.StringId,
                    is_rebel = organizationClan.IsRebelClan,
                    is_bandit = organizationClan.IsBanditFaction,
                    is_outlaw = organizationClan.IsOutlaw
                });
                Debug.Print($"[BKO] Creata organizzazione '{organizationClan.Name}' con Gran Maestro '{grandmaster.Name}' per '{order.Id}'.");
                return organizationClan;
            }
            catch (Exception ex)
            {
                CampaignDiagnosticsLogger.Log("organization_creation_failed", new
                {
                    order = order.Id,
                    clan = organizationClan?.StringId,
                    grandmaster = grandmaster?.StringId,
                    reason = ex.ToString()
                });
                Debug.Print($"[BKO] Errore critico nella creazione dell'organizzazione per '{order.Id}': {ex.Message}");
                return null;
            }
        }

        public string GetDefaultGrandmasterName(KnighthoodOrder order)
        {
            if (!string.IsNullOrEmpty(order.GrandmasterName))
            {
                return order.GrandmasterName;
            }
            return order.Id switch
            {
                "order_steel_lily" => BkoText.S("bko_gm_steel_lily", "Grandmaster Geoffroi de Valmont"),
                "order_iron_rose" => BkoText.S("bko_gm_iron_rose", "Grandmistress Eleanor of the Thorn"),
                "order_verdant_oak" => BkoText.S("bko_gm_verdant_oak", "Grandmaster Kaelen Oakshield"),
                "order_silver_wolf" => BkoText.S("bko_gm_silver_wolf", "Grandmaster Torvald Frostfang"),
                "order_solar_eagle" => BkoText.S("bko_gm_solar_eagle", "Grandmaster Julianos Aetios"),
                "order_gilded_lance" => BkoText.S("bko_gm_gilded_lance", "Grandmaster Cassian the Invictus"),
                "order_desert_scorpion" => BkoText.S("bko_gm_desert_scorpion", "Grandmaster Tariq al-Dahab"),
                "order_dune_wind" => BkoText.S("bko_gm_dune_wind", "Grandmaster Malik al-Rih"),
                "order_steppe_drake" => BkoText.S("bko_gm_steppe_drake", "Grandmaster Bayan the Dragon"),
                "order_crimson_horde" => BkoText.S("bko_gm_crimson_horde", "Grandmaster Temur the Unbroken"),
                "order_sea_drake" => BkoText.S("bko_gm_sea_drake", "Grandmaster Harald Sea-Reaver"),
                "order_storm_raven" => BkoText.S("bko_gm_storm_raven", "Grandmaster Bjorn Iron-Crow"),
                _ => BkoText.S("bko_gm_generic", "Grandmaster of the {ORDER_NAME}", ("ORDER_NAME", order.Name))
            };
        }

        private void InitializeStartingRelation(Hero grandmaster, KnighthoodOrder order)
        {
            if (grandmaster == null || Hero.MainHero == null) return;

            int startingRel = 0;

            if (Hero.MainHero.Culture?.StringId == order.CultureId)
            {
                startingRel += 10;
            }

            int honor = Hero.MainHero.GetTraitLevel(DefaultTraits.Honor);
            if (honor > 0)
            {
                startingRel += 5;
            }
            else if (honor < 0)
            {
                startingRel -= 10;
            }

            if (startingRel != 0)
            {
                CharacterRelationManager.SetHeroRelation(Hero.MainHero, grandmaster, startingRel);
            }
        }

        public int GetOrderRelation(KnighthoodOrder order)
        {
            if (order == null || Hero.MainHero == null) return 0;
            var gm = GetRegisteredGrandmaster(order);
            if (gm == null) return 0;
            return CharacterRelationManager.GetHeroRelation(Hero.MainHero, gm);
        }

        public bool CanAccessChapterServices(KnighthoodOrder? order)
        {
            if (order == null || IsBannedFromOrder(order.Id)) return false;
            Hero? grandmaster = GetRegisteredGrandmaster(order);
            return grandmaster != null && grandmaster.IsAlive && GetOrderRelation(order) >= 0;
        }

        public void ChangeOrderRelation(KnighthoodOrder order, int amount, bool showNotification = true)
        {
            if (order == null || amount == 0 || Hero.MainHero == null) return;
            var gm = GetOrCreateGrandmaster(order);
            if (gm == null) return;

            ChangeRelationAction.ApplyPlayerRelation(gm, amount, showNotification);
            Debug.Print($"[BKO] Relazione con '{order.Id}' cambiata di {amount} (Totale: {CharacterRelationManager.GetHeroRelation(Hero.MainHero, gm)})");
        }

        public void SetOrderRelation(KnighthoodOrder order, int value)
        {
            if (order == null || Hero.MainHero == null) return;
            var gm = GetOrCreateGrandmaster(order);
            if (gm == null) return;

            int clamped = Math.Max(-100, Math.Min(100, value));
            CharacterRelationManager.SetHeroRelation(Hero.MainHero, gm, clamped);
            if (clamped < 0)
            {
                CancelOrderQuestsForNegativeRelations();
            }
            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] Relation with {gm.Name} set to {clamped}.",
                Color.FromUint(0xFF33CC33)));
        }

        #endregion

        public bool RemoveChapter(Settlement settlement)
        {
            if (settlement == null) return false;
            var data = GetChapterData(settlement);
            var order = data != null ? KnighthoodOrderManager.Instance.GetOrderById(data.OrderId) : null;
            if (data != null && order != null)
                TransformChapterPatrolToErrant(settlement, data, order);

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

        public bool FoundChapter(Settlement settlement, KnighthoodOrder order, bool isStartingChapter = false)
        {
            if (!IsOrderEligibleForChapter(order, settlement) || HasChapterOrBuilding(settlement)) return false;
            if (!isStartingChapter && !CanGrantChapterCard(settlement.OwnerClan, settlement)) return false;

            var building = KnighthoodBuildingManager.Instance.AddChapterBuildingToSettlement(settlement, order, 1);
            if (building == null) return false;

            var data = new SettlementChapterData(order.Id, 1);
            _chapters[settlement.StringId] = data;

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
            int influenceCost = 0)
        {
            Clan? ownerClan = settlement.OwnerClan;
            int ownedSitesBefore = CountChapterSitesOwnedBy(ownerClan);
            int cardLimit = GetChapterCardLimitForClan(ownerClan);
            string ownerClanId = ownerClan?.StringId ?? string.Empty;
            string? rejectionReason = null;
            if (!IsOrderEligibleForChapter(order, settlement)) rejectionReason = "order_or_settlement_not_eligible";
            else if (ownerClan == null) rejectionReason = "settlement_has_no_owning_clan";
            else if (HasChapterOrBuilding(settlement)) rejectionReason = "settlement_already_has_chapter";
            else if (ownedSitesBefore >= cardLimit) rejectionReason = "chapter_card_limit_reached";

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
                    .Where(o => IsOrderEligibleForChapter(o, capital))
                    .ToList();

                // Fallback nel caso la cultura non abbia ordini dedicati
                if (eligibleOrders.Count == 0)
                {
                    eligibleOrders = KnighthoodOrderManager.Instance.Orders
                        .Where(o => IsOrderEligibleForChapter(o, capital))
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

            bool newOwnerIsPlayer = (newOwner != null && newOwner.Clan == Clan.PlayerClan) ||
                                    (capturerHero != null && capturerHero.Clan == Clan.PlayerClan) ||
                                    settlement.OwnerClan == Clan.PlayerClan;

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
                1 => settings?.Tier1BulwarksPerWeek ?? 2,
                2 => settings?.Tier2BulwarksPerWeek ?? 2,
                _ => settings?.Tier3BulwarksPerWeek ?? 3
            };
        }

        private static int GetKnightsPerWeekForTier(int tier)
        {
            var settings = KnighthoodOrderSettings.Instance;
            return tier switch
            {
                1 => 0,
                2 => settings?.Tier2KnightsPerWeek ?? 1,
                _ => settings?.Tier3KnightsPerWeek ?? 2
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

            // Recruit on the campaign week's first day, at most once per chapter and campaign day.
            int currentCampaignDay = (int)CampaignTime.Now.ToDays;
            if (CampaignTime.Now.GetDayOfWeek == 0 && data.LastPassiveGarrisonReplenishmentDay != currentCampaignDay)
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

            // Throttle: controllo una volta a settimana per ciascun feudo in base al giorno della settimana
            if (Math.Abs(settlement.StringId.GetHashCode()) % 7 != (int)CampaignTime.Now.GetDayOfWeek) return;

            Clan ownerClan = settlement.OwnerClan;
            // Player e IA condividono lo stesso limite per clan, basato sulle sedi attualmente possedute.
            if (!CanGrantChapterCard(ownerClan, settlement) || ownerClan.Tier < 3) return;
            if (CountChapterSitesOwnedBy(ownerClan) >= GetChapterCardLimitForClan(ownerClan)) return;
            if (settlement.Town.Security < 45f) return;

            // Ordini idonei per la cultura dell'insediamento
            string cultureId = settlement.Culture?.StringId ?? settlement.OwnerClan.Culture?.StringId ?? "";
            var eligibleOrders = KnighthoodOrderManager.Instance.GetOrdersByCulture(cultureId)
                .Where(o => IsOrderEligibleForChapter(o, settlement) &&
                            ownerClan.Tier >= o.Requirements.MinClanTier &&
                            settlement.Town.Security >= Math.Max(45f, o.Requirements.MinSettlementSecurity))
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

            if (!GrantCharter(settlement, selectedOrder, prioritizeConstruction: true, goldCost: reqGold, influenceCost: reqInf)) return;

            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S("bko_msg_ai_charter_granted", "[Knighthood Orders] {LEADER_NAME} of clan {CLAN_NAME} has granted a charter to {ORDER_NAME} in {SETTLEMENT_NAME}.", ("LEADER_NAME", leader.Name), ("CLAN_NAME", settlement.OwnerClan.Name), ("ORDER_NAME", selectedOrder.Name), ("SETTLEMENT_NAME", settlement.Name)),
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

            bool addedAny = false;

            int bulwarksPerWeek = GetBulwarksPerWeekForTier(recruitmentTier);
            if (bulwarksPerWeek > 0 && currentBulwarks < maxBulwarks)
            {
                CharacterObject? bulwarkObj = MBObjectManager.Instance?.GetObject<CharacterObject>(bulwarkId);
                if (bulwarkObj != null)
                {
                    int toAdd = Math.Min(bulwarksPerWeek, maxBulwarks - currentBulwarks);
                    settlement.Town.GarrisonParty.MemberRoster.AddToCounts(bulwarkObj, toAdd);
                    addedAny = true;
                }
            }

            int knightsPerWeek = GetKnightsPerWeekForTier(recruitmentTier);
            if (knightsPerWeek > 0 && currentKnights < maxKnights)
            {
                CharacterObject? knightObj = MBObjectManager.Instance?.GetObject<CharacterObject>(knightId);
                if (knightObj != null)
                {
                    int toAdd = Math.Min(knightsPerWeek, maxKnights - currentKnights);
                    settlement.Town.GarrisonParty.MemberRoster.AddToCounts(knightObj, toAdd);
                    addedAny = true;
                }
            }

            if (addedAny && settlement.OwnerClan == Clan.PlayerClan)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S("bko_msg_garrison_replenished", "[Knighthood Orders] The chapter of {ORDER_NAME} in {SETTLEMENT_NAME} has trained new garrison defenders.", ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name)),
                    Color.FromUint(0xFF33CC33)));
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

        #region Game Menus & Chapterhouse Ingestion

        private void OnSessionLaunched(CampaignGameStarter starter)
        {
            OrderBannerService.ResetSessionCache();
            if (_unsupportedLegacyOrganizationSave)
            {
                Debug.Print("[BKO] Questa campagna precede il registro delle organizzazioni erranti. È fuori supporto e non verrà migrata; avvia una nuova campagna per usare la nuova struttura.");
            }
            else
            {
                foreach (KnighthoodOrder order in KnighthoodOrderManager.Instance.Orders)
                {
                    EnsureOrderOrganization(order);
                }
                foreach (KnighthoodOrder order in KnighthoodOrderManager.Instance.Orders)
                {
                    Clan? organization = GetOrderOrganizationClan(order);
                    if (organization != null) EnsureErrantDiplomacy(order, organization);
                }
            }

            if (!_hasInitializedStartingChapters)
            {
                InitializeStartingKingdomChapters();
                _hasInitializedStartingChapters = true;
            }

            KnighthoodBuildingManager.Instance.SyncExistingChapters(_chapters);
            if (!_unsupportedLegacyOrganizationSave)
            {
                EnsureAllRoamingPartiesAreErrants();
                ReapplyRegisteredOrderBanners();
                IReadOnlyList<string> organizationFailures = ValidateOrderOrganizations();
                if (organizationFailures.Count > 0)
                    Debug.Print($"[BKO] Validazione organizzazioni all'avvio: {organizationFailures.Count} problema/i. Usa bko.validate_organizations per i dettagli.");
            }

            AddSettlementMenuOptions(starter, "town");
            AddSettlementMenuOptions(starter, "castle");

            AddEstablishChapterSubmenu(starter);
            AddChapterhouseSubmenu(starter);
            AddManageChapterSubmenu(starter);
            AddVillageReliefMenus(starter);

            AddDialogs(starter);
        }

        private void AddSettlementMenuOptions(CampaignGameStarter starter, string menuId)
        {
            // Opzione 1: Concedere la Carta dell'Ordine (se il feudo appartiene al giocatore e non ha capitolo o cantiere)
            starter.AddGameMenuOption(
                menuId,
                $"{menuId}_bko_establish_chapter",
                "{=bko_establish_chapter}Grant a chapter charter",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null || settlement.Town == null) return false;

                    // Se ha già un capitolo attivo o cantiere registrato, non mostrare la concessione iniziale della carta
                    if (HasChapterOrBuilding(settlement))
                    {
                        return false;
                    }

                    // Se il feudo non appartiene al clan del giocatore, mostra disabilitato con spiegazione
                    if (settlement.OwnerClan != Clan.PlayerClan)
                    {
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject("{=bko_not_owner_charter}Only the clan that owns this settlement may grant a chapter charter.");
                        return true;
                    }

                    int currentCards = CountChapterSitesOwnedBy(Clan.PlayerClan);
                    int cardLimit = GetChapterCardLimitForClan(Clan.PlayerClan);
                    if (!HasChapterCardCapacity(Clan.PlayerClan))
                    {
                        args.IsEnabled = false;
                        args.Tooltip = BkoText.T("bko_charter_fail_limit_reached", "Your clan has reached its chapter charter limit ({CURRENT}/{LIMIT}).", ("CURRENT", currentCards), ("LIMIT", cardLimit));
                        return true;
                    }

                    args.IsEnabled = true;
                    args.Tooltip = BkoText.T("bko_menu_grant_charter_tooltip", "Grant a chapter charter. Your clan holds {CURRENT}/{LIMIT} chapter sites.", ("CURRENT", currentCards), ("LIMIT", cardLimit));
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
                "{=bko_chapter_building_progress}Chapterhouse under construction ({BKO_PROGRESS}%)",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null || settlement.Town == null)
                    {
                        return false;
                    }
                    var data = GetChapterData(settlement);
                    if (data != null)
                    {
                        var bld = KnighthoodBuildingManager.Instance.GetChapterBuilding(settlement);
                        if (bld != null && bld.CurrentLevel > data.ChapterTier)
                        {
                            data.ChapterTier = bld.CurrentLevel;
                        }

                        if (data.ChapterTier == 0)
                        {
                            args.IsEnabled = false;
                            int progress = bld != null ? Math.Min(100, Math.Max(0, (int)(BuildingHelper.GetProgressOfBuilding(bld, settlement.Town) * 100f))) : 0;
                            MBTextManager.SetTextVariable("BKO_PROGRESS", progress);

                            if (settlement.OwnerClan == Clan.PlayerClan)
                            {
                                args.Tooltip = BkoText.T("bko_menu_construction_tooltip_player", "The chapterhouse is under construction ({PROGRESS}%). Manage the work queue in settlement management.", ("PROGRESS", progress));
                            }
                            else
                            {
                                string ownerName = settlement.OwnerClan?.Name?.ToString() ?? BkoText.S("bko_generic_the_ruling_clan", "the ruling clan");
                                args.Tooltip = BkoText.T("bko_menu_construction_tooltip_ai", "The Chapterhouse is under construction ({PROGRESS}%) by order of {OWNER_NAME}.", ("PROGRESS", progress), ("OWNER_NAME", ownerName));
                            }
                            return true;
                        }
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
                    string orderName = order?.Name.ToString() ?? BkoText.S("bko_generic_order", "Order");
                    int tier = data.ChapterTier;
                    int readyCount = order != null ? GetActiveOrderQuests(order.Id).Count(q => q.IsObjectiveCompleted) : 0;

                    if (data.IsAwaitingPlayerDecision)
                    {
                        MBTextManager.SetTextVariable("BKO_ORDER_MENU_TEXT", BkoText.S("bko_menu_chapterhouse_audience", "{ORDER_NAME} Chapterhouse [Audience Requested]", ("ORDER_NAME", orderName)));
                    }
                    else if (readyCount > 0)
                    {
                        MBTextManager.SetTextVariable("BKO_ORDER_MENU_TEXT", BkoText.S("bko_menu_chapterhouse_ready", "{ORDER_NAME} Chapterhouse [Task Complete]", ("ORDER_NAME", orderName)));
                    }
                    else if (isPlayerOwned)
                    {
                        MBTextManager.SetTextVariable("BKO_ORDER_MENU_TEXT", BkoText.S("bko_menu_chapterhouse_owned", "{ORDER_NAME} Chapterhouse (Tier {TIER})", ("ORDER_NAME", orderName), ("TIER", tier)));
                    }
                    else
                    {
                        MBTextManager.SetTextVariable("BKO_ORDER_MENU_TEXT", BkoText.S("bko_menu_chapterhouse_visit", "Visit {ORDER_NAME} Chapterhouse (Tier {TIER})", ("ORDER_NAME", orderName), ("TIER", tier)));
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
                "{=bko_found_menu_desc}This holding is ready to host a chapter. You may grant land and an official charter to a knighthood order.",
                args =>
                {
                    args.MenuTitle = new TextObject("{=bko_found_title}Grant a chapter charter");
                }
            );

            foreach (var order in KnighthoodOrderManager.Instance.Orders)
            {
                string optionId = $"bko_found_order_{order.Id}";
                string textVarName = $"BKO_FOUND_OPT_{order.Id}";
                var capturedOrder = order;

                starter.AddGameMenuOption(
                    "bko_establish_chapter_menu",
                    optionId,
                    $"{{=!}}{{{textVarName}}}",
                    args =>
                    {
                        args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                        var settlement = Settlement.CurrentSettlement;
                        if (settlement == null) return false;

                        if (!IsOrderEligibleForChapter(capturedOrder, settlement))
                        {
                            return false;
                        }

                        var failures = GetPlayerCharterRequirementFailures(settlement, capturedOrder, out int reqGold, out int reqInf);

                        MBTextManager.SetTextVariable(
                            textVarName,
                            BkoText.S(
                                "bko_found_option",
                                "Grant the charter to {ORDER_NAME} ({COST_GOLD} gold, {COST_INF} influence)",
                                ("ORDER_NAME", capturedOrder.Name),
                                ("COST_GOLD", reqGold),
                                ("COST_INF", reqInf)));

                        if (failures.Count > 0)
                        {
                            args.IsEnabled = false;
                            args.Tooltip = BkoText.T("bko_menu_missing_requirements", "Missing requirements:\n- {FAILURES}", ("FAILURES", string.Join("\n- ", failures)));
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

                        var failures = GetPlayerCharterRequirementFailures(settlement, capturedOrder, out int reqGold, out int reqInf);
                        if (failures.Count > 0)
                        {
                            InformationManager.DisplayMessage(new InformationMessage(
                                BkoText.S("bko_msg_charter_not_granted_reasons", "[Knighthood Orders] Charter not granted: {FAILURES}", ("FAILURES", string.Join("; ", failures)))));
                            return;
                        }

                        if (!GrantCharter(settlement, capturedOrder, goldCost: reqGold, influenceCost: reqInf))
                        {
                            InformationManager.DisplayMessage(new InformationMessage(
                                BkoText.S("bko_msg_charter_not_granted_generic", "[Knighthood Orders] Charter not granted: the settlement or clan no longer meets the requirements.")));
                            return;
                        }

                        ChangeOrderRelation(capturedOrder, 5);

                        InformationManager.DisplayMessage(new InformationMessage(
                            BkoText.S("bko_msg_charter_granted_success", "[Knighthood Orders] You granted a charter to {ORDER_NAME} in {SETTLEMENT_NAME}. The foundation project is active in settlement management.", ("ORDER_NAME", capturedOrder.Name), ("SETTLEMENT_NAME", settlement.Name)),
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

                    if (order == null || settlement == null || data == null || data.ChapterTier < 1)
                    {
                        ReturnToSettlementMenu();
                        return;
                    }

                    if (order != null && settlement != null && data != null)
                    {
                        var preceptor = GetOrCreatePreceptor(settlement, order);
                        string preceptorName = preceptor?.Name?.ToString() ?? "Sir Geoffroi";
                        int favor = GetOrderFavor(order.Id);
                        int tier = data.ChapterTier;
                        int progressionRank = GetPlayerProgressionRank(order.Id);
                        var rank = GetPlayerOrderRank(order.Id);
                        bool isMember = IsMember(order.Id);
                        var readyQuests = GetActiveOrderQuests(order.Id).Where(q => q.IsObjectiveCompleted).ToList();

                        args.MenuTitle = BkoText.T("bko_menu_chapterhouse_title", "Chapterhouse: {ORDER_NAME}", ("ORDER_NAME", order.Name));

                        string bulwarkId = (order.Troops.Count > 0) ? order.Troops[0].Id : "steel_lily_bulwark";
                        string knightId = (order.Troops.Count > 1) ? order.Troops[1].Id : "steel_lily_knight";

                        int knightsInGarrison = GetOrderTroopCountInGarrison(settlement, knightId);
                        int bulwarksInGarrison = GetOrderTroopCountInGarrison(settlement, bulwarkId);
                        int maxKnights = GetMaxKnightsForTier(tier);
                        int maxBulwarks = GetMaxBulwarksForTier(tier);

                        string romanTier = tier switch
                        {
                            1 => "I",
                            2 => "II",
                            3 => "III",
                            4 => "IV",
                            5 => "V",
                            _ => tier.ToString()
                        };

                        var sb = new StringBuilder();
                        sb.AppendLine(BkoText.S("bko_menu_ch_header", "{ORDER_NAME} — {SETTLEMENT_NAME} Chapter", ("ORDER_NAME", order.Name.ToString().ToUpperInvariant()), ("SETTLEMENT_NAME", settlement.Name)));
                        sb.AppendLine();
                        sb.AppendLine(BkoText.S("bko_menu_ch_sub", "Tier {ROMAN_TIER} · Preceptor: {PRECEPTOR_NAME} · {SQUIRES} squires / {KNIGHTS} knights", ("ROMAN_TIER", romanTier), ("PRECEPTOR_NAME", preceptorName), ("SQUIRES", bulwarksInGarrison), ("KNIGHTS", knightsInGarrison)));

                        sb.AppendLine();
                        if (isMember)
                        {
                            var next = KnighthoodOrderManager.Instance.Progression.Values.FirstOrDefault(d => d.Rank == progressionRank + 1);
                            sb.AppendLine(next == null
                                ? BkoText.S("bko_menu_ch_points_max", "Rank points: {POINTS} · maximum rank reached", ("POINTS", GetOrderRankPoints(order.Id)))
                                : BkoText.S("bko_menu_ch_points_next", "Rank points: {POINTS}/{NEXT_POINTS} toward Rank {NEXT_RANK}", ("POINTS", GetOrderRankPoints(order.Id)), ("NEXT_POINTS", next.RankPointsRequired), ("NEXT_RANK", next.Rank)));
                            sb.AppendLine(BkoText.S("bko_menu_ch_rank_line", "Rank: {RANK_TITLE} ({RANK_NUM})", ("RANK_TITLE", GetRankTitle(rank)), ("RANK_NUM", progressionRank)));
                            int relation = GetOrderRelation(order);
                            string relStr = relation > 0 ? $"+{relation}" : relation.ToString();
                            sb.AppendLine(BkoText.S("bko_menu_ch_relation_line", "Order relation: {RELATION}", ("RELATION", relStr)));

                            if (GetOrderRelation(order) < 0)
                            {
                                sb.AppendLine(BkoText.S("bko_menu_ch_services_suspended", "Order services suspended (negative relation with the Grandmaster)"));
                            }
                        }
                        else
                        {
                            int relation = GetOrderRelation(order);
                            string relStr = relation > 0 ? $"+{relation}" : relation.ToString();
                            sb.AppendLine(BkoText.S("bko_menu_ch_outsider_line", "Not a member · Order relation: {RELATION}", ("RELATION", relStr)));
                        }

                        if (readyQuests.Count > 0)
                        {
                            sb.AppendLine();
                            sb.AppendLine(BkoText.S("bko_menu_ch_ready_quests_alert", "[!] Completed tasks ready to turn in: {COUNT}.", ("COUNT", readyQuests.Count)));
                        }

                        if (data.IsAwaitingPlayerDecision)
                        {
                            sb.AppendLine();
                            sb.AppendLine(BkoText.S("bko_menu_ch_feudal_decision_alert", "[!] The Preceptor requests an audience to decide the chapter's future."));
                        }

                        MBTextManager.SetTextVariable("BKO_CHAPTERHOUSE_INFO", sb.ToString());
                    }
                },
                GameMenu.MenuOverlayType.SettlementWithCharacters
            );

            // Prova d'Investitura Rango 2 -> 3: Giudizio delle Armi
            starter.AddGameMenuOption(
                "bko_chapterhouse_menu",
                "bko_chapterhouse_arena_trial",
                "{=bko_menu_arena_trial}Enter the Arena for the Trial of Arms [Rank 3 Investiture]",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Mission;
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null) return false;
                    var order = GetChapterOrder(settlement);
                    if (order == null || !IsMember(order.Id)) return false;
                    return GetPlayerProgressionRank(order.Id) == 2 && GetOrderRankPoints(order.Id) >= 120;
                },
                args =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (settlement != null && order != null)
                    {
                        StartArenaKnightTrial(settlement, order);
                    }
                }
            );

            // Opzione A: Consegna Incarichi Pronti (fino a 3 slot)
            for (int i = 0; i < 3; i++)
            {
                int slotIndex = i;
                starter.AddGameMenuOption(
                    "bko_chapterhouse_menu",
                    $"bko_chapterhouse_turnin_{slotIndex}",
                    $"{{=bko_turnin_menu_{slotIndex}}}{{BKO_READY_QUEST_{slotIndex}_MENU_TEXT}}",
                    args =>
                    {
                        args.optionLeaveType = GameMenuOption.LeaveType.Conversation;
                        var settlement = Settlement.CurrentSettlement;
                        var order = GetChapterOrder(settlement);
                        if (settlement == null || order == null || !CanAccessChapterServices(order)) return false;

                        var readyQuests = GetActiveOrderQuests(order.Id).Where(q => q.IsObjectiveCompleted).ToList();
                        if (slotIndex >= readyQuests.Count) return false;

                        var targetQuest = readyQuests[slotIndex];
                        MBTextManager.SetTextVariable($"BKO_READY_QUEST_{slotIndex}_MENU_TEXT", BkoText.S("bko_menu_turnin_opt", "Turn in: '{QUEST_TITLE}'", ("QUEST_TITLE", targetQuest.Title)));
                        args.IsEnabled = true;
                        args.Tooltip = BkoText.T("bko_menu_turnin_tooltip", "Report the completion of '{QUEST_TITLE}' to the Preceptor and claim your reward.", ("QUEST_TITLE", targetQuest.Title));
                        return true;
                    },
                    args =>
                    {
                        var settlement = Settlement.CurrentSettlement;
                        var order = GetChapterOrder(settlement);
                        if (settlement == null || order == null || !CanAccessChapterServices(order)) return;

                        var readyQuests = GetActiveOrderQuests(order.Id).Where(q => q.IsObjectiveCompleted).ToList();
                        if (slotIndex >= readyQuests.Count) return;

                        var targetQuest = readyQuests[slotIndex];
                        _selectedQuestForTurnIn = targetQuest.StringId;
                        _openQuestBoardOnConversation = false;

                        var preceptor = GetOrCreatePreceptor(settlement, order);
                        if (preceptor != null)
                        {
                            var playerData = new ConversationCharacterData(CharacterObject.PlayerCharacter, PartyBase.MainParty);
                            var preceptorData = new ConversationCharacterData(preceptor.CharacterObject, null, noHorse: true, noWeapon: false, spawnAfterFight: false, isCivilianEquipmentRequiredForLeader: false);
                            CampaignMapConversation.OpenConversation(playerData, preceptorData);
                        }
                    }
                );
            }

            // Opzione B: Consulta incarichi disponibili (Accesso diretto alla Bacheca del Capitolo)
            starter.AddGameMenuOption(
                "bko_chapterhouse_menu",
                "bko_chapterhouse_quest_board",
                "{=bko_chapterhouse_quest_board_opt}View available tasks ({ACTIVE_QUESTS_COUNT}/{MAX_ACTIVE_QUESTS} active)",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Conversation;
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (settlement == null || order == null || !CanAccessChapterServices(order)) return false;

                    var activeQuests = GetActiveOrderQuests(order.Id);
                    var rank = GetPlayerOrderRank(order.Id);
                    int maxActive = GetMaxActiveQuestsForRank(rank);

                    int readyCount = activeQuests.Count(q => q.IsObjectiveCompleted);
                    string readyTag = BkoText.S("bko_ready_count_tag", "ready");
                    string countStr = readyCount > 0
                        ? $"{activeQuests.Count} ({readyCount} {readyTag})"
                        : activeQuests.Count.ToString();

                    MBTextManager.SetTextVariable("ACTIVE_QUESTS_COUNT", countStr);
                    MBTextManager.SetTextVariable("MAX_ACTIVE_QUESTS", maxActive.ToString());
                    args.IsEnabled = true;
                    args.Tooltip = BkoText.T("bko_menu_quest_board_tooltip", "See the tasks currently offered by {ORDER_NAME}.", ("ORDER_NAME", order.Name));
                    return true;
                },
                args =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (settlement == null || order == null || !CanAccessChapterServices(order)) return;

                    _selectedQuestForTurnIn = null;
                    _openQuestBoardOnConversation = true;

                    var preceptor = GetOrCreatePreceptor(settlement, order);
                    if (preceptor != null)
                    {
                        var playerData = new ConversationCharacterData(CharacterObject.PlayerCharacter, PartyBase.MainParty);
                        var preceptorData = new ConversationCharacterData(preceptor.CharacterObject, null, noHorse: true, noWeapon: false, spawnAfterFight: false, isCivilianEquipmentRequiredForLeader: false);
                        CampaignMapConversation.OpenConversation(playerData, preceptorData);
                    }
                }
            );

            foreach (bool recruitment in new[] { true, false })
            {
                bool recruit = recruitment;
                starter.AddGameMenuOption("bko_chapterhouse_menu",
                    recruit ? "bko_chapterhouse_recruitment" : "bko_chapterhouse_armory",
                    recruit ? "{=bko_recruitment_entry}Recruit Order troops" : "{=bko_armory_entry}Browse the Order armory",
                    args => { args.optionLeaveType = GameMenuOption.LeaveType.Submenu; return GetChapterOrder(Settlement.CurrentSettlement) != null; },
                    args => OrderServiceScreen.Open(this, recruit));
            }

            // Opzione C: Chiedi udienza al Precettore (Dialogo standard)
            starter.AddGameMenuOption(
                "bko_chapterhouse_menu",
                "bko_chapterhouse_speak_preceptor",
                "{=bko_speak_preceptor}{BKO_PRECEPTOR_AUDIENCE_TEXT}",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Conversation;
                    var settlement = Settlement.CurrentSettlement;
                    var data = GetChapterData(settlement);
                    if (data != null && data.IsAwaitingPlayerDecision)
                    {
                        MBTextManager.SetTextVariable("BKO_PRECEPTOR_AUDIENCE_TEXT", BkoText.S("bko_menu_speak_preceptor_fate", "Speak with the Preceptor [Chapter's Fate]"));
                    }
                    else
                    {
                        MBTextManager.SetTextVariable("BKO_PRECEPTOR_AUDIENCE_TEXT", BkoText.S("bko_menu_speak_preceptor_normal", "Speak with the Preceptor"));
                    }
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
                            _selectedQuestForTurnIn = null;
                            _openQuestBoardOnConversation = false;
                            var playerData = new ConversationCharacterData(CharacterObject.PlayerCharacter, PartyBase.MainParty);
                            var preceptorData = new ConversationCharacterData(preceptor.CharacterObject, null, noHorse: true, noWeapon: false, spawnAfterFight: false, isCivilianEquipmentRequiredForLeader: false);
                            CampaignMapConversation.OpenConversation(playerData, preceptorData);
                        }
                    }
                }
            );

            // Opzione E: Registri del Capitolo & Logistica di Addestramento
            starter.AddGameMenuOption(
                "bko_chapterhouse_menu",
                "bko_chapterhouse_manage",
                "{=bko_manage_hq}Chapter information",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return GetChapterOrder(Settlement.CurrentSettlement) != null;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("bko_manage_chapter_menu");
                }
            );

            // Opzione F: Ritorno al feudo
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
                    args.MenuTitle = new TextObject("{=bko_manage_title}Chapter information");
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    var data = GetChapterData(settlement);

                    string orderName = order?.Name.ToString() ?? BkoText.S("bko_generic_order", "Order");
                    int tier = data?.ChapterTier ?? 1;

                    var sb = new StringBuilder();
                    sb.AppendLine(BkoText.S("bko_manage_info_header", "{ORDER_NAME} Chapter (Tier {TIER})", ("ORDER_NAME", orderName), ("TIER", tier)));
                    sb.AppendLine();
                    sb.AppendLine(BkoText.S("bko_manage_info_founded", "Founded: {DATE}", ("DATE", data?.FoundingDate.ToString() ?? "")));
                    float securityBonus = tier switch { 1 => 0.5f, 2 => 1f, _ => 1.5f };
                    float growthMult = tier switch { 1 => 1.0f, 2 => 1.5f, _ => 2.0f };
                    float taxMult = tier switch { 1 => 1.0f, 2 => 1.25f, _ => 1.5f };
                    float garrisonXp = (order?.Effects.GarrisonXpBonus ?? 0) * growthMult;
                    float foodDrain = (order?.Effects.FoodDrain ?? 0f) * growthMult;
                    float taxPenaltyPct = (order?.Effects.TaxPenaltyPercentage ?? 0f) * taxMult * 100f;

                    sb.AppendLine(BkoText.S("bko_manage_info_security", "Security Bonus: +{BONUS}/day", ("BONUS", $"{securityBonus:0.0}")));
                    sb.AppendLine(BkoText.S("bko_manage_info_garrison_xp", "Garrison Training: +{XP} XP/day", ("XP", $"{garrisonXp:0.#}")));
                    sb.AppendLine(BkoText.S("bko_manage_info_food_drain", "Food Drain: -{FOOD}/day", ("FOOD", $"{foodDrain:0.0}")));
                    sb.AppendLine(BkoText.S("bko_manage_info_tax_malus", "Tax reduction (privilege): {TAX}%", ("TAX", $"{taxPenaltyPct:0.#}")));
                    sb.AppendLine();
                    sb.AppendLine(BkoText.S("bko_manage_info_commenda", "Chapter garrison: up to {MAX_KNIGHTS} knights and {MAX_SQUIRES} squires", ("MAX_KNIGHTS", GetMaxKnightsForTier(tier)), ("MAX_SQUIRES", GetMaxBulwarksForTier(tier))));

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
                        MBTextManager.SetTextVariable("BKO_UPGRADE_TEXT", BkoText.S("bko_max_tier", "The chapter is already at maximum tier."));
                    }
                    else
                    {
                        int nextTier = data.ChapterTier + 1;
                        MBTextManager.SetTextVariable("BKO_UPGRADE_TEXT", BkoText.S("bko_upgrade_commission_tier", "Commission the Tier {NEXT_TIER} expansion in settlement management", ("NEXT_TIER", nextTier)));
                    }

                    args.IsEnabled = false;
                    args.Tooltip = BkoText.T("bko_upgrade_tooltip", "Upgrading raises the garrison caps, unlocks knights and enables patrols. Add the project to the construction queue in settlement management.");
                    return true;
                },
                args => { }
            );

            // Opzione di ritorno alla Sala Capitolare
            starter.AddGameMenuOption(
                "bko_manage_chapter_menu",
                "bko_manage_leave",
                "{=bko_leave_chapterhouse_btn}Return to Chapterhouse",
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

        private void AddVillageReliefMenus(CampaignGameStarter starter)
        {
            // Opzione sul menu nativo del villaggio ("village")
            starter.AddGameMenuOption(
                "village",
                "village_bko_relief_inspection",
                "{=bko_village_relief_entry}Village relief (knighthood order)",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null || !settlement.IsVillage) return false;

                    var activeRelief = Campaign.Current.QuestManager.Quests
                        .OfType<KnighthoodOrderQuest>()
                        .FirstOrDefault(q => q.IsOngoing && q.QuestType == OrderQuestType.VillageRelief && q.TargetSettlement == settlement && !q.IsObjectiveCompleted);

                    if (activeRelief == null) return false;

                    var order = KnighthoodOrderManager.Instance.GetOrderById(activeRelief.OrderId);
                    string orderName = order?.Name.ToString() ?? BkoText.S("bko_generic_order", "Order");
                    args.IsEnabled = true;
                    args.Tooltip = BkoText.T("bko_village_relief_entry_tooltip", "Inspect the village and intervene on behalf of {ORDER_NAME}.", ("ORDER_NAME", orderName));
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("bko_village_relief_menu");
                },
                false,
                4
            );

            // Menu principale della quest di soccorso al villaggio
            starter.AddGameMenu(
                "bko_village_relief_menu",
                "{=bko_village_relief_menu_text}{BKO_VILLAGE_RELIEF_TEXT}",
                args =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var activeRelief = Campaign.Current.QuestManager.Quests
                        .OfType<KnighthoodOrderQuest>()
                        .FirstOrDefault(q => q.IsOngoing && q.QuestType == OrderQuestType.VillageRelief && q.TargetSettlement == settlement && !q.IsObjectiveCompleted);

                    string villageName = settlement?.Name.ToString() ?? BkoText.S("bko_generic_the_village", "the village");
                    string orderName = activeRelief != null ? (KnighthoodOrderManager.Instance.GetOrderById(activeRelief.OrderId)?.Name.ToString() ?? BkoText.S("bko_generic_the_order", "the Order")) : BkoText.S("bko_generic_the_order", "the Order");

                    MBTextManager.SetTextVariable("BKO_VILLAGE_RELIEF_TEXT",
                        BkoText.S("bko_village_relief_desc", "The elders of {VILLAGE_NAME} greet you with worried faces: outlaw raids, extortion and damaged granaries have brought the village to its knees. As a champion of {ORDER_NAME}, it falls to you to decide how to intervene.", ("VILLAGE_NAME", villageName), ("ORDER_NAME", orderName)));
                },
                GameMenu.MenuOverlayType.SettlementWithCharacters
            );

            // Opzione 1: Intervento Marziale
            starter.AddGameMenuOption(
                "bko_village_relief_menu",
                "bko_village_relief_martial",
                "{=bko_village_relief_martial_opt}Confront the outlaw host preying on the village fields",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Mission;
                    if (Hero.MainHero.IsWounded)
                    {
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject("{=bko_hero_wounded}You are heavily wounded and cannot lead the assault.");
                        return true;
                    }
                    args.IsEnabled = true;
                    args.Tooltip = new TextObject("{=bko_martial_tooltip}Lead your company against the local outlaws (+2 security to the chapter, +10 hearth).");
                    return true;
                },
                args =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var activeRelief = Campaign.Current.QuestManager.Quests
                        .OfType<KnighthoodOrderQuest>()
                        .FirstOrDefault(q => q.IsOngoing && q.QuestType == OrderQuestType.VillageRelief && q.TargetSettlement == settlement && !q.IsObjectiveCompleted);

                    if (activeRelief != null && settlement != null)
                    {
                        activeRelief.StartVillageReliefMartialEncounter(settlement);
                    }
                }
            );

            // Opzione 2: Sostegno Logistico (15 Cibo, 1000 Oro)
            starter.AddGameMenuOption(
                "bko_village_relief_menu",
                "bko_village_relief_logistics",
                "{=bko_village_relief_logistics_opt}Distribute provisions and funds (15 food, 1,000 gold)",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    var settlement = Settlement.CurrentSettlement;
                    var activeRelief = Campaign.Current.QuestManager.Quests
                        .OfType<KnighthoodOrderQuest>()
                        .FirstOrDefault(q => q.IsOngoing && q.QuestType == OrderQuestType.VillageRelief && q.TargetSettlement == settlement && !q.IsObjectiveCompleted);

                    int food = activeRelief?.GetTotalFoodCount() ?? 0;
                    int gold = Hero.MainHero.Gold;

                    if (gold < 1000 || food < 15)
                    {
                        args.IsEnabled = false;
                        args.Tooltip = BkoText.T("bko_logistics_insufficient_tooltip", "Insufficient supplies: you have {FOOD}/15 food and {GOLD}/1,000 gold.", ("FOOD", food), ("GOLD", $"{gold:N0}"));
                        return true;
                    }

                    args.IsEnabled = true;
                    args.Tooltip = new TextObject("{=bko_logistics_tooltip}Deliver food and coin to restock the granaries (+20 hearth, +2 relation with local notables).");
                    return true;
                },
                args =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var activeRelief = Campaign.Current.QuestManager.Quests
                        .OfType<KnighthoodOrderQuest>()
                        .FirstOrDefault(q => q.IsOngoing && q.QuestType == OrderQuestType.VillageRelief && q.TargetSettlement == settlement && !q.IsObjectiveCompleted);

                    if (activeRelief != null && activeRelief.TryExecuteVillageReliefLogistics())
                    {
                        GameMenu.SwitchToMenu("bko_village_relief_success_menu");
                    }
                }
            );

            // Opzione 3: Distaccamento Scudieri
            starter.AddGameMenuOption(
                "bko_village_relief_menu",
                "bko_village_relief_detach",
                "{=bko_village_relief_detach_opt}Leave 2 order squires to guard the village",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Recruit;
                    var settlement = Settlement.CurrentSettlement;
                    var activeRelief = Campaign.Current.QuestManager.Quests
                        .OfType<KnighthoodOrderQuest>()
                        .FirstOrDefault(q => q.IsOngoing && q.QuestType == OrderQuestType.VillageRelief && q.TargetSettlement == settlement && !q.IsObjectiveCompleted);

                    int healthySquires = activeRelief?.GetHealthySquireCount() ?? 0;
                    if (healthySquires < 2)
                    {
                        args.IsEnabled = false;
                        args.Tooltip = BkoText.T("bko_detach_insufficient_tooltip", "You need 2 healthy order squires in your party ({SQUIRES}/2 available).", ("SQUIRES", healthySquires));
                        return true;
                    }

                    args.IsEnabled = true;
                    args.Tooltip = new TextObject("{=bko_detach_tooltip}Two squires drill the village watch (+5 militia, +1 squire to the chapter garrison).");
                    return true;
                },
                args =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var activeRelief = Campaign.Current.QuestManager.Quests
                        .OfType<KnighthoodOrderQuest>()
                        .FirstOrDefault(q => q.IsOngoing && q.QuestType == OrderQuestType.VillageRelief && q.TargetSettlement == settlement && !q.IsObjectiveCompleted);

                    if (activeRelief != null && activeRelief.TryExecuteVillageReliefDetachment())
                    {
                        GameMenu.SwitchToMenu("bko_village_relief_success_menu");
                    }
                }
            );

            // Opzione 4: Lascia / Ritorna al menu villaggio
            starter.AddGameMenuOption(
                "bko_village_relief_menu",
                "bko_village_relief_leave",
                "{=bko_village_relief_leave_opt}Leave for now",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Leave;
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("village");
                },
                true
            );

            // Menu di successo per soluzioni logistiche/distaccamento
            starter.AddGameMenu(
                "bko_village_relief_success_menu",
                "{=bko_village_relief_success_text}The villagers thank you and the order: the crisis is over and word is already spreading. Report to the chapterhouse to claim your reward.",
                args => { },
                GameMenu.MenuOverlayType.SettlementWithCharacters
            );

            starter.AddGameMenuOption(
                "bko_village_relief_success_menu",
                "bko_village_relief_success_leave",
                "{=bko_village_relief_success_leave_opt}Return to the village...",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Leave;
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("village");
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
            // Dialogo Feudale del Conquistatore (Priorità 135 per decidere il destino del capitolo conquistato)
            starter.AddDialogLine(
                "bko_preceptor_feudal_decision_start",
                "start",
                "bko_preceptor_feudal_decision_player",
                "{=bko_preceptor_feudal_decision_text}My lord {PLAYER_NAME}, your banners now fly over {SETTLEMENT_NAME}. The Chapter of {ORDER_NAME} has guarded these walls by ancient charter. Do you confirm our charter, or do you ask us to leave?",
                conversation_preceptor_feudal_decision_on_condition,
                null,
                135
            );

            starter.AddPlayerLine(
                "bko_preceptor_feudal_confirm",
                "bko_preceptor_feudal_decision_player",
                "bko_preceptor_feudal_confirm_resp",
                "{=bko_preceptor_feudal_confirm_text}I confirm your charter. The order will keep defending these walls under my protection.",
                null,
                conversation_preceptor_decision_confirm_on_consequence
            );

            starter.AddDialogLine(
                "bko_preceptor_feudal_confirm_resp",
                "bko_preceptor_feudal_confirm_resp",
                "bko_preceptor_options",
                "{=bko_preceptor_feudal_confirm_resp_text}You have our gratitude, my lord. The chapter stands with you, and our steel will defend your lands.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_preceptor_feudal_expel",
                "bko_preceptor_feudal_decision_player",
                "close_window",
                "{=bko_preceptor_feudal_expel_text}I have no need of your order here. Hand over your treasury and leave this fief.",
                null,
                conversation_preceptor_decision_expel_on_consequence
            );

            starter.AddPlayerLine(
                "bko_preceptor_feudal_delay",
                "bko_preceptor_feudal_decision_player",
                "close_window",
                "{=bko_preceptor_feudal_delay_text}I need time to decide. We will speak again.",
                null,
                null
            );

            // Dialogo di Consegna Diretta Incarico Completato dal Menu (Priorità 130)
            starter.AddDialogLine(
                "bko_preceptor_turnin_direct_start",
                "start",
                "bko_quest_ready_player_choice",
                "{=bko_quest_ready_greet}Word of your success in '{BKO_QUEST_TITLE}' has reached us before you, {PLAYER_TITLE}. How did it go?",
                () =>
                {
                    if (string.IsNullOrEmpty(_selectedQuestForTurnIn)) return false;
                    var character = CharacterObject.OneToOneConversationCharacter;
                    if (character == null) return false;
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null) return false;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;

                    var data = GetChapterData(settlement);
                    if (data == null) return false;

                    bool isPreceptor = (data.PreceptorHero != null && character == data.PreceptorHero.CharacterObject)
                        || (!string.IsNullOrEmpty(order.PreceptorId) && character.StringId == order.PreceptorId)
                        || character.StringId == "steel_lily_preceptor";
                    if (!isPreceptor) return false;

                    var quest = GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.StringId == _selectedQuestForTurnIn && q.IsObjectiveCompleted);
                    if (quest == null) return false;

                    UpdatePreceptorDialogVariables(order);
                    MBTextManager.SetTextVariable("BKO_QUEST_TITLE", quest.Title);
                    return true;
                },
                null,
                130
            );

            // Dialogo di Investitura di Grado dell'Ordine (Priorità 125 per celebrare l'avanzamento di rango)
            starter.AddDialogLine(
                "bko_preceptor_investiture_start",
                "start",
                "bko_preceptor_investiture_player",
                "{=bko_preceptor_investiture_text}{INVESTITURE_SPEECH}",
                conversation_preceptor_investiture_on_condition,
                null,
                125
            );

            starter.AddPlayerLine(
                "bko_preceptor_investiture_accept",
                "bko_preceptor_investiture_player",
                "bko_preceptor_hub_return",
                "{=bko_player_investiture_accept}I accept the honor and offer my blade to {ORDER_NAME}.",
                null,
                conversation_preceptor_investiture_on_consequence
            );

            // Dialogo di Accesso Diretto alla Bacheca Incarichi dal Menu (Priorità 122)
            starter.AddDialogLine(
                "bko_preceptor_board_direct_start",
                "start",
                "bko_preceptor_board_choices",
                "{=bko_board_greeting_holder}{BKO_BOARD_GREETING}",
                () =>
                {
                    if (!_openQuestBoardOnConversation) return false;
                    _openQuestBoardOnConversation = false;

                    var character = CharacterObject.OneToOneConversationCharacter;
                    if (character == null) return false;
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null) return false;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;

                    var data = GetChapterData(settlement);
                    if (data == null) return false;

                    bool isPreceptor = (data.PreceptorHero != null && character == data.PreceptorHero.CharacterObject)
                        || (!string.IsNullOrEmpty(order.PreceptorId) && character.StringId == order.PreceptorId)
                        || character.StringId == "steel_lily_preceptor";
                    if (!isPreceptor) return false;

                    UpdatePreceptorDialogVariables(order);

                    var offers = GetOrCreateChapterQuestBoard(order, settlement);
                    if (offers.Count == 0)
                    {
                        int daysRemaining = 7;
                        if (_boardRefreshTimeByOrder.TryGetValue(order.Id, out var refreshTime) && !refreshTime.IsPast)
                        {
                            daysRemaining = Math.Max(1, (int)refreshTime.RemainingDaysFromNow);
                        }
                        MBTextManager.SetTextVariable("DAYS", daysRemaining.ToString());
                        MBTextManager.SetTextVariable("BKO_BOARD_GREETING", BkoText.T("{=bko_board_empty}The chapter has no tasks suited to your rank at the moment. Return in {DAYS} days.", ("DAYS", daysRemaining)));
                    }
                    else
                    {
                        MBTextManager.SetTextVariable("BKO_BOARD_GREETING", new TextObject("{=bko_board_greeting}These tasks await a champion of the chapter:"));
                    }

                    for (int i = 0; i < 3; i++)
                    {
                        var offer = GetBoardOffer(order.Id, i);
                        if (offer != null && !offer.IsExpired)
                        {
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
                            string rankTag = $"[{GetFormattedRequiredRank(offer.RequiredRank, IsMember(order.Id))}]";
                            string rewardSummary = IsMember(order.Id)
                                ? BkoText.S("{=bko_board_slot_reward_member}{GOLD} gold, +{POINTS} rank points", ("GOLD", offer.RewardGold.ToString("N0")), ("POINTS", offer.RewardRankPoints))
                                : BkoText.S("{=bko_board_slot_reward_outsider}{GOLD} gold, +{RELATION} relation", ("GOLD", offer.RewardGold.ToString("N0")), ("RELATION", offer.RewardRelation));
                            MBTextManager.SetTextVariable($"BKO_SLOT_{i}_LABEL", $"{offer.Title} {rankTag} ({rewardSummary})");
                        }
                        else
                        {
                            MBTextManager.SetTextVariable($"BKO_SLOT_{i}_LABEL", string.Empty);
                        }
                    }
                    return true;
                },
                null,
                122
            );

            // Rifiuto categorico del Precettore se il giocatore e bandito dall'Ordine
            starter.AddDialogLine(
                "bko_preceptor_banned",
                "start",
                "close_window",
                "{=bko_dialog_banned_preceptor}You have been branded an oathbreaker and cast out of our sacred Order. Leave before our guards put you to the sword!",
                () =>
                {
                    if (Settlement.CurrentSettlement == null) return false;
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null || !IsBannedFromOrder(order.Id)) return false;
                    var character = CharacterObject.OneToOneConversationCharacter;
                    if (character == null) return false;
                    var data = GetChapterData(Settlement.CurrentSettlement);
                    return (data?.PreceptorHero != null && character == data.PreceptorHero.CharacterObject) ||
                           (!string.IsNullOrEmpty(order.PreceptorId) && character.StringId == order.PreceptorId) ||
                           character.StringId == "steel_lily_preceptor";
                },
                null,
                135
            );

            // Inizio conversazione con il Precettore (Saluto standard snello)
            starter.AddDialogLine(
                "bko_preceptor_start",
                "start",
                "bko_preceptor_options",
                "{=bko_preceptor_hello}Greetings, {PLAYER_TITLE}. How may the chapter of {ORDER_NAME} serve you?",
                conversation_preceptor_start_on_condition,
                null,
                110
            );

            starter.AddDialogLine(
                "bko_preceptor_hub_return",
                "bko_preceptor_hub_return",
                "bko_preceptor_options",
                "{=bko_preceptor_hello}Greetings, {PLAYER_TITLE}. How may the chapter of {ORDER_NAME} serve you?",
                null,
                null
            );

            // Investitura Rango 1 -> 2: Prova di Disciplina
            starter.AddPlayerLine(
                "bko_preceptor_trial_1_2",
                "bko_preceptor_options",
                "bko_trial_1_2_check",
                "{=bko_trial_1_2_q}Preceptor, I have served with discipline and request investiture as a Lay Brother.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null || !IsMember(order.Id)) return false;
                    return GetPlayerProgressionRank(order.Id) == 1 && GetOrderRankPoints(order.Id) >= 40;
                },
                null
            );

            starter.AddDialogLine(
                "bko_trial_1_2_success",
                "bko_trial_1_2_check",
                "bko_preceptor_options",
                "{=bko_trial_1_2_success_txt}You have shown rigor and devotion by fulfilling multiple duties for the Chapter. In the name of the Order, I welcome you as a Lay Brother.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    return order != null && GetCompletedMemberDutyTypeCount(order.Id) >= 2;
                },
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order != null)
                    {
                        SetPlayerInvestedRank(order.Id, 2);
                        UpdatePreceptorDialogVariables(order);
                    }
                }
            );

            starter.AddDialogLine(
                "bko_trial_1_2_need_duties",
                "bko_trial_1_2_check",
                "bko_preceptor_options",
                "{=bko_trial_1_2_need_duties_txt}Your honor grows, but the Trial of Discipline requires you to prove your versatility by completing at least 2 different types of chapter tasks (completed: {DUTY_COUNT}/2).",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    int count = order != null ? GetCompletedMemberDutyTypeCount(order.Id) : 0;
                    MBTextManager.SetTextVariable("DUTY_COUNT", count.ToString());
                    return count < 2;
                },
                null
            );

            // Investitura Rango 2 -> 3: Giudizio delle Armi
            starter.AddPlayerLine(
                "bko_preceptor_trial_2_3",
                "bko_preceptor_options",
                "bko_trial_2_3_desc",
                "{=bko_trial_2_3_q}I request the Trial of Arms to be admitted among the Knight Brothers.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null || !IsMember(order.Id)) return false;
                    return GetPlayerProgressionRank(order.Id) == 2 && GetOrderRankPoints(order.Id) >= 120;
                },
                null
            );

            starter.AddDialogLine(
                "bko_trial_2_3_desc",
                "bko_trial_2_3_desc",
                "bko_trial_2_3_choices",
                "{=bko_trial_2_3_desc_txt}The way of the sword permits no hesitation. You will enter the arena on foot with your own gear and defeat three champions in sequence: one squire and two knights of the Order, without respite or healing. Are you ready?",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_trial_2_3_accept",
                "bko_trial_2_3_choices",
                "bko_trial_2_3_accepted_reply",
                "{=bko_trial_2_3_accept_txt}I am ready. Let the Trial of Arms begin.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_trial_2_3_accepted_reply",
                "bko_trial_2_3_accepted_reply",
                "close_window",
                "{=bko_trial_2_3_accepted_reply_txt}Our champions await you in the arena lists. When you are ready, enter the Arena from the Chapterhouse to face the trial.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_trial_2_3_decline",
                "bko_trial_2_3_choices",
                "bko_preceptor_options",
                "{=bko_trial_2_3_decline_txt}Not yet, I need time to prepare.",
                null,
                null
            );

            // Investitura Rango 3 -> 4: Prova di Comando
            starter.AddPlayerLine(
                "bko_preceptor_trial_3_4",
                "bko_preceptor_options",
                "bko_trial_3_4_check",
                "{=bko_trial_3_4_q}I request the Trial of Command to take the rank of Knight Commander.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null || !IsMember(order.Id)) return false;
                    bool alreadyOnTrial = GetActiveOrderQuests(order.Id).Any(q => q.QuestType == OrderQuestType.CommanderTrial);
                    return GetPlayerProgressionRank(order.Id) == 3 && GetOrderRankPoints(order.Id) >= 280 && !alreadyOnTrial;
                },
                null
            );

            starter.AddDialogLine(
                "bko_trial_3_4_busy",
                "bko_trial_3_4_check",
                "bko_preceptor_options",
                "{=bko_trial_active_quest_block}Before facing an Investiture Trial, you must complete your currently active Order task.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    return order != null && GetActiveOrderQuest(order.Id) != null;
                },
                null,
                120
            );

            starter.AddDialogLine(
                "bko_trial_3_4_need_troops",
                "bko_trial_3_4_check",
                "bko_preceptor_options",
                "{=bko_trial_need_troops_txt}To undertake this trial you must lead at least {REQUIRED_TROOPS} brothers of {ORDER_NAME} in your party. You currently have {CURRENT_TROOPS}: you still need {MISSING_TROOPS} more.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null) return false;
                    int current = KnighthoodOrderQuest.CountOrderTroopsInMainParty(order);
                    int required = KnighthoodOrderQuest.CommanderTrialMinOrderTroops;
                    if (current >= required) return false;
                    MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
                    MBTextManager.SetTextVariable("CURRENT_TROOPS", current);
                    MBTextManager.SetTextVariable("REQUIRED_TROOPS", required);
                    MBTextManager.SetTextVariable("MISSING_TROOPS", required - current);
                    return true;
                },
                null,
                110
            );

            starter.AddDialogLine(
                "bko_trial_3_4_desc",
                "bko_trial_3_4_check",
                "bko_trial_3_4_choices",
                "{=bko_trial_3_4_desc_txt}A Knight Commander must prove their worth in the open field. You have gathered a company worthy of the Order: confront and defeat the hostile veteran host threatening these lands. Do you accept the command?",
                null,
                null,
                100
            );

            starter.AddPlayerLine(
                "bko_trial_3_4_accept",
                "bko_trial_3_4_choices",
                "close_window",
                "{=bko_trial_3_4_accept_txt}I accept the command. I will lead our brothers to victory.",
                null,
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (settlement != null && order != null)
                    {
                        StartCommanderTrialQuest(settlement, order);
                    }
                }
            );

            starter.AddPlayerLine(
                "bko_trial_3_4_decline",
                "bko_trial_3_4_choices",
                "bko_preceptor_options",
                "{=bko_trial_3_4_decline_txt}I need to reorganize my forces first.",
                null,
                null
            );

            // Investitura Rango 4 -> 5: La Schiera Consacrata (accessibile anche dal Precettore)
            starter.AddPlayerLine(
                "bko_preceptor_trial_4_5",
                "bko_preceptor_options",
                "bko_preceptor_trial_4_5_check",
                "{=bko_preceptor_trial_4_5_q}I ask to lead the Consecrated Host to be proclaimed High Paladin.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null || !IsMember(order.Id)) return false;
                    bool alreadyOnTrial = GetActiveOrderQuests(order.Id).Any(q => q.QuestType == OrderQuestType.HighPaladinTrial);
                    return GetPlayerProgressionRank(order.Id) == 4 && GetOrderRankPoints(order.Id) >= 520 && !alreadyOnTrial;
                },
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_trial_4_5_busy",
                "bko_preceptor_trial_4_5_check",
                "bko_preceptor_options",
                "{=bko_trial_active_quest_block}Before facing an Investiture Trial, you must complete your currently active Order task.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    return order != null && GetActiveOrderQuest(order.Id) != null;
                },
                null,
                120
            );

            starter.AddDialogLine(
                "bko_preceptor_trial_4_5_need_troops",
                "bko_preceptor_trial_4_5_check",
                "bko_preceptor_options",
                "{=bko_trial_need_troops_txt}To undertake this trial you must lead at least {REQUIRED_TROOPS} brothers of {ORDER_NAME} in your party. You currently have {CURRENT_TROOPS}: you still need {MISSING_TROOPS} more.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null) return false;
                    int current = KnighthoodOrderQuest.CountOrderTroopsInMainParty(order);
                    int required = KnighthoodOrderQuest.HighPaladinTrialMinOrderTroops;
                    if (current >= required) return false;
                    MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
                    MBTextManager.SetTextVariable("CURRENT_TROOPS", current);
                    MBTextManager.SetTextVariable("REQUIRED_TROOPS", required);
                    MBTextManager.SetTextVariable("MISSING_TROOPS", required - current);
                    return true;
                },
                null,
                110
            );

            starter.AddDialogLine(
                "bko_preceptor_trial_4_5_desc",
                "bko_preceptor_trial_4_5_check",
                "bko_preceptor_trial_4_5_choices",
                "{=bko_trial_4_5_desc_txt}The mantle of High Paladin demands the supreme trial. Our rival's Grand Champion's Host marches near: you have assembled your Consecrated Host — face and defeat them in open battle. Only in victory shall our sacred relic crown your brow. Do you accept the trial?",
                null,
                null,
                100
            );

            starter.AddPlayerLine(
                "bko_preceptor_trial_4_5_accept",
                "bko_preceptor_trial_4_5_choices",
                "close_window",
                "{=bko_trial_4_5_accept_txt}For the honor of the Order, I will lead the Consecrated Host to victory.",
                null,
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (settlement != null && order != null)
                    {
                        StartHighPaladinTrialQuest(settlement, order);
                    }
                }
            );

            starter.AddPlayerLine(
                "bko_preceptor_trial_4_5_decline",
                "bko_preceptor_trial_4_5_choices",
                "bko_preceptor_options",
                "{=bko_trial_4_5_decline_txt}I must muster more brothers before daring such a feat.",
                null,
                null
            );

            // Uscita Volontaria e Bando Permanente (Precettore)
            starter.AddPlayerLine(
                "bko_preceptor_leave_order",
                "bko_preceptor_options",
                "bko_leave_order_warn",
                "{=bko_leave_order_q}I wish to renounce my vows and leave the Order.",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    return order != null && IsMember(order.Id);
                },
                null
            );

            starter.AddDialogLine(
                "bko_leave_order_warn",
                "bko_leave_order_warn",
                "bko_leave_order_choices",
                "{=bko_leave_order_warn_txt}Knightly vows are sacred. If you abandon the Order, you will be branded an oathbreaker and permanently exiled from all our chapters. You will lose 50 renown and our Grandmaster's regard will be ruined beyond repair. Do you confirm your decision?",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_leave_order_confirm",
                "bko_leave_order_choices",
                "close_window",
                "{=bko_leave_order_confirm_txt}Yes, I renounce my vows and leave the Order forever.",
                null,
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order != null)
                    {
                        LeaveOrderWithPermanentBan(order);
                    }
                }
            );

            starter.AddPlayerLine(
                "bko_leave_order_cancel",
                "bko_leave_order_choices",
                "bko_preceptor_options",
                "{=bko_leave_order_cancel_txt}I spoke rashly. My vows stand firm.",
                null,
                null
            );

            starter.AddPlayerLine("bko_preceptor_join_order", "bko_preceptor_options", "bko_join_explanation",
                "{=bko_join_order}I wish to learn about joining this Order.",
                () => GetChapterOrder(Settlement.CurrentSettlement) != null && string.IsNullOrEmpty(_activePlayerOrderId), null);
            starter.AddDialogLine("bko_join_explanation", "bko_join_explanation", "bko_join_choice",
                "{=bko_join_explanation}You may swear yourself to only one order. You begin at Rank 1: chapter tasks and victories in battle grant rank points to advance through the 5 ranks, unlocking recruitment and the armory. Will you take the oath?", null, null);
            starter.AddPlayerLine("bko_join_oath", "bko_join_choice", "bko_join_response",
                "{=bko_join_oath}I swear to serve the Order and uphold its vows.", null,
                () => {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    string response = BkoText.S("{=bko_join_resp_unavailable}The Chapter is no longer available.");
                    if (order != null) {
                        if (TryJoinOrder(order, out string reason)) {
                            response = BkoText.S("{=bko_join_resp_welcome}Welcome to {ORDER_NAME}: you are now a Rank 1 member. Speak with me about tasks; recruitment and the armory follow your rank.", ("ORDER_NAME", order.Name));
                            UpdatePreceptorDialogVariables(order);
                        } else response = BkoText.S("{=bko_join_resp_rejected}The oath cannot be accepted: {REASON}", ("REASON", reason));
                    }
                    MBTextManager.SetTextVariable("BKO_JOIN_RESPONSE", response);
                });
            starter.AddDialogLine("bko_join_response", "bko_join_response", "bko_preceptor_options", "{=!}{BKO_JOIN_RESPONSE}", null, null);
            starter.AddPlayerLine("bko_join_cancel", "bko_join_choice", "bko_preceptor_hub_return", "{=bko_join_cancel}I need more time before taking the oath.", null, null);

            starter.AddPlayerLine(
                "bko_preceptor_relation_status",
                "bko_preceptor_options",
                "bko_preceptor_relation_status_response",
                "{=bko_relation_status}Why are some chapter services closed to me?",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    return order != null && GetOrderRelation(order) < 0;
                },
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_relation_status_response",
                "bko_preceptor_relation_status_response",
                "bko_preceptor_options",
                "{=bko_relation_status_response}The order's trust has fallen below neutral: services stay suspended until your relation with our Grandmaster returns to at least 0. The chapter, garrison and patrols continue their duties regardless.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_turnin_confirm",
                "start",
                "bko_quest_ready_player_choice",
                "{=bko_quest_ready_greet}Word of your success in '{BKO_QUEST_TITLE}' has reached us before you, {PLAYER_TITLE}. How did it go?",
                () =>
                {
                    var character = CharacterObject.OneToOneConversationCharacter;
                    if (character == null) return false;
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (order == null) return false;

                    var data = GetChapterData(settlement);
                    bool isPreceptor = (data?.PreceptorHero != null && character == data.PreceptorHero.CharacterObject)
                        || (!string.IsNullOrEmpty(order.PreceptorId) && character.StringId == order.PreceptorId)
                        || character.StringId == "steel_lily_preceptor";
                    if (!isPreceptor) return false;

                    var quest = (!string.IsNullOrEmpty(_selectedQuestForTurnIn)
                        ? GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.StringId == _selectedQuestForTurnIn && q.IsObjectiveCompleted)
                        : null) ?? GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.IsObjectiveCompleted);
                    if (quest == null) return false;
                    _selectedQuestForTurnIn = quest.StringId;
                    UpdatePreceptorDialogVariables(order);
                    MBTextManager.SetTextVariable("BKO_QUEST_TITLE", quest.Title);
                    return true;
                },
                null,
                125
            );

            // Opzione Turn-in da bko_preceptor_options
            starter.AddPlayerLine(
                "bko_preceptor_options_turnin",
                "bko_preceptor_options",
                "bko_quest_ready_player_choice",
                "{=bko_preceptor_options_turnin_txt}I have fulfilled my duty: '{BKO_QUEST_TITLE}'.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (order == null) return false;
                    var readyQuest = (!string.IsNullOrEmpty(_selectedQuestForTurnIn)
                        ? GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.StringId == _selectedQuestForTurnIn && q.IsObjectiveCompleted)
                        : null) ?? GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.IsObjectiveCompleted);
                    if (readyQuest == null) return false;
                    _selectedQuestForTurnIn = readyQuest.StringId;
                    MBTextManager.SetTextVariable("BKO_QUEST_TITLE", readyQuest.Title);
                    return true;
                },
                null
            );

            // Accesso all'hub gestione compiti del Capitolo
            starter.AddPlayerLine(
                "bko_preceptor_tasks_hub_entry",
                "bko_preceptor_options",
                "bko_preceptor_quest_evaluate",
                "{=bko_preceptor_tasks_hub_entry_txt}I wish to discuss tasks and duties for the Chapter.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    return settlement != null && GetChapterOrder(settlement) != null;
                },
                null
            );

            // Opzione 1: Dottrina & Storia
            starter.AddPlayerLine(
                "bko_preceptor_ask_doctrine",
                "bko_preceptor_options",
                "bko_preceptor_doctrine_resp",
                "{=bko_dialog_lore}Tell me of the doctrine and duties of {ORDER_NAME}.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_doctrine_resp",
                "bko_preceptor_doctrine_resp",
                "bko_preceptor_options",
                "{=bko_dialog_lore_resp}\"{ORDER_DOCTRINE_DESC}\" This creed guides every knight and squire under our banner.",
                null,
                null
            );

            // Opzione 1B: Residenza del Gran Maestro
            starter.AddPlayerLine(
                "bko_preceptor_ask_grandmaster",
                "bko_preceptor_options",
                "bko_preceptor_grandmaster_resp",
                "{=bko_preceptor_gm_q}Where does {GRANDMASTER_NAME} reside?",
                conversation_preceptor_ask_grandmaster_on_condition,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_grandmaster_resp",
                "bko_preceptor_grandmaster_resp",
                "bko_preceptor_options",
                "{=bko_preceptor_gm_ans}{BKO_PRECEPTOR_GM_LOCATION_TEXT}",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_quest_claim_reward",
                "bko_quest_ready_player_choice",
                "bko_quest_reward_response",
                "{=bko_quest_claim_txt}The task is done, in the name of {ORDER_NAME}.",
                null,
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (order != null)
                    {
                        var quest = (!string.IsNullOrEmpty(_selectedQuestForTurnIn)
                            ? GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.StringId == _selectedQuestForTurnIn && q.IsObjectiveCompleted)
                            : null) ?? GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.IsObjectiveCompleted);

                        if (quest != null && CompleteOrderQuestTurnIn(quest, out string summary))
                        {
                            MBTextManager.SetTextVariable("BKO_QUEST_REWARD_SUMMARY", summary);
                        }
                        else
                        {
                            MBTextManager.SetTextVariable("BKO_QUEST_REWARD_SUMMARY", BkoText.S("{=bko_quest_reward_fallback}The chapter acknowledges your service."));
                        }
                        _selectedQuestForTurnIn = null;
                        UpdatePreceptorDialogVariables(order);
                    }
                }
            );

            starter.AddDialogLine(
                "bko_quest_reward_response",
                "bko_quest_reward_response",
                "close_window",
                "{=bko_quest_reward_resp}The chapter thanks you, {PLAYER_TITLE}. Reward: {BKO_QUEST_REWARD_SUMMARY}",
                null,
                null
            );

            // Hub di Gestione Quest & Bacheca del Capitolo (Priorità 100)
            starter.AddDialogLine(
                "bko_preceptor_quest_hub",
                "bko_preceptor_quest_evaluate",
                "bko_preceptor_quest_hub_options",
                "{=bko_preceptor_quest_hub_text}The chapter needs champions, {PLAYER_TITLE}. You bear {ACTIVE_COUNT}/{MAX_ACTIVE} active tasks for {ORDER_NAME}. How will you serve?",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;

                    var activeQuests = GetActiveOrderQuests(order.Id);
                    var rank = GetPlayerOrderRank(order.Id);
                    int maxActive = GetMaxActiveQuestsForRank(rank);

                    MBTextManager.SetTextVariable("ACTIVE_COUNT", activeQuests.Count.ToString());
                    MBTextManager.SetTextVariable("MAX_ACTIVE", maxActive.ToString());
                    MBTextManager.SetTextVariable("ORDER_RANK", GetRankTitle(rank));
                    MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
                    MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? BkoText.S("{=bko_title_lady}my Lady") : BkoText.S("{=bko_title_lord}my Lord"));

                    var armoryQuest = activeQuests.FirstOrDefault(q => q.QuestType == OrderQuestType.ArmoryDelivery && !q.IsObjectiveCompleted);
                    if (armoryQuest != null)
                    {
                        MBTextManager.SetTextVariable("ARMORY_CURRENT_COUNT", armoryQuest.GetCurrentArmoryItemCount().ToString());
                    }

                    var warhorseQuest = activeQuests.FirstOrDefault(q => q.QuestType == OrderQuestType.WarhorseDelivery);
                    if (warhorseQuest != null)
                    {
                        MBTextManager.SetTextVariable("WARHORSE_CURRENT_COUNT", warhorseQuest.GetCurrentWarhorseCount().ToString());
                        MBTextManager.SetTextVariable("WARHORSE_REQUIRED_COUNT", warhorseQuest.RequiredWarhorseCount.ToString());
                    }

                    return true;
                },
                null,
                100
            );

            // Opzione Hub: Consegna armi per quest Armeria
            starter.AddPlayerLine(
                "bko_hub_deliver_armory",
                "bko_preceptor_quest_hub_options",
                "bko_preceptor_armory_resp",
                "{=bko_hub_deliver_armory_txt}I have brought weapons and armor for the chapter armory ({ARMORY_CURRENT_COUNT}/6 Tier 3+ pieces ready).",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var armoryQuest = GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.QuestType == OrderQuestType.ArmoryDelivery);
                    return armoryQuest != null;
                },
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_armory_success",
                "bko_preceptor_armory_resp",
                "bko_quest_ready_player_choice",
                "{=bko_armory_success}Fine work: they will strengthen our armory. The task is done — here is your reward.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (order == null) return false;
                    var armoryQuest = GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.QuestType == OrderQuestType.ArmoryDelivery && q.IsObjectiveCompleted);
                    if (armoryQuest != null)
                    {
                        _selectedQuestForTurnIn = armoryQuest.StringId;
                        MBTextManager.SetTextVariable("BKO_QUEST_TITLE", armoryQuest.Title);
                        return true;
                    }
                    return false;
                },
                null,
                110
            );

            starter.AddDialogLine(
                "bko_preceptor_armory_insufficient",
                "bko_preceptor_armory_resp",
                "bko_preceptor_quest_evaluate",
                "{=bko_armory_insufficient}You do not yet have 6 weapons or armor pieces of Tier 3+ in your baggage. Return when you do.",
                null,
                null,
                100
            );

            // Opzione Hub: Consegna cavalcature per quest Cavalli da Guerra
            starter.AddPlayerLine(
                "bko_hub_deliver_warhorses",
                "bko_preceptor_quest_hub_options",
                "bko_preceptor_warhorse_resp",
                "{=bko_hub_deliver_warhorses_txt}I have brought war mounts for the chapter stables ({WARHORSE_CURRENT_COUNT}/{WARHORSE_REQUIRED_COUNT} ready).",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var warhorseQuest = GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.QuestType == OrderQuestType.WarhorseDelivery);
                    if (warhorseQuest == null) return false;
                    MBTextManager.SetTextVariable("WARHORSE_CURRENT_COUNT", warhorseQuest.GetCurrentWarhorseCount().ToString());
                    MBTextManager.SetTextVariable("WARHORSE_REQUIRED_COUNT", warhorseQuest.RequiredWarhorseCount.ToString());
                    return true;
                },
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_warhorse_success",
                "bko_preceptor_warhorse_resp",
                "bko_quest_ready_player_choice",
                "{=bko_warhorse_success}Fine animals: they will carry our knights into battle. The task is done — here is your reward.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (order == null) return false;
                    var warhorseQuest = GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.QuestType == OrderQuestType.WarhorseDelivery && q.IsObjectiveCompleted);
                    if (warhorseQuest != null)
                    {
                        _selectedQuestForTurnIn = warhorseQuest.StringId;
                        MBTextManager.SetTextVariable("BKO_QUEST_TITLE", warhorseQuest.Title);
                        return true;
                    }
                    return false;
                },
                null,
                110
            );

            starter.AddDialogLine(
                "bko_preceptor_warhorse_insufficient",
                "bko_preceptor_warhorse_resp",
                "bko_preceptor_quest_evaluate",
                "{=bko_warhorse_insufficient}You do not yet have {WARHORSE_REQUIRED_COUNT} war mounts in your baggage. Return when you have gathered them.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    var warhorseQuest = order != null
                        ? GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.QuestType == OrderQuestType.WarhorseDelivery)
                        : null;
                    int required = warhorseQuest?.RequiredWarhorseCount ?? KnighthoodOrderQuest.DefaultWarhorseRequiredCount;
                    MBTextManager.SetTextVariable("WARHORSE_REQUIRED_COUNT", required.ToString());
                    return true;
                },
                null,
                100
            );

            // Opzione Hub: Ispeziona la bacheca dell'ordine
            starter.AddPlayerLine(
                "bko_hub_board",
                "bko_preceptor_quest_hub_options",
                "bko_preceptor_board_menu",
                "{=bko_hub_board_txt}Let us examine the Chapter's quest board.",
                null,
                null
            );

            // Opzione Hub: Rivedi le quest attive
            starter.AddPlayerLine(
                "bko_hub_review_active",
                "bko_preceptor_quest_hub_options",
                "bko_preceptor_active_list",
                "{=bko_hub_review_active_txt}I wish to review my active tasks ({ACTIVE_COUNT}).",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    return GetActiveOrderQuests(order.Id).Count > 0;
                },
                null
            );

            // Opzione Hub: Torna alle opzioni del precettore
            starter.AddPlayerLine(
                "bko_hub_back",
                "bko_preceptor_quest_hub_options",
                "bko_preceptor_hub_return",
                "{=bko_dialog_back}Let us discuss other matters.",
                null,
                null
            );

            // ==========================================
            // Bacheca delle Missioni del Capitolo (3 Slot)
            // ==========================================
            starter.AddDialogLine(
                "bko_preceptor_board_greeting",
                "bko_preceptor_board_menu",
                "bko_preceptor_board_choices",
                "{=bko_board_greeting_holder}{BKO_BOARD_GREETING}",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;

                    var offers = GetOrCreateChapterQuestBoard(order, settlement);
                    if (offers.Count == 0)
                    {
                        int daysRemaining = 7;
                        if (_boardRefreshTimeByOrder.TryGetValue(order.Id, out var refreshTime) && !refreshTime.IsPast)
                        {
                            daysRemaining = Math.Max(1, (int)refreshTime.RemainingDaysFromNow);
                        }
                        MBTextManager.SetTextVariable("DAYS", daysRemaining.ToString());
                        MBTextManager.SetTextVariable("BKO_BOARD_GREETING", BkoText.T("{=bko_board_empty}The chapter has no tasks suited to your rank at the moment. Return in {DAYS} days.", ("DAYS", daysRemaining)));
                    }
                    else
                    {
                        MBTextManager.SetTextVariable("BKO_BOARD_GREETING", new TextObject("{=bko_board_greeting}These tasks await a champion of the chapter:"));
                    }

                    for (int i = 0; i < 3; i++)
                    {
                        var offer = GetBoardOffer(order.Id, i);
                        if (offer != null && !offer.IsExpired)
                        {
                            string rankTag = $"[{GetFormattedRequiredRank(offer.RequiredRank, IsMember(order.Id))}]";
                            string rewardSummary = IsMember(order.Id)
                                ? BkoText.S("{=bko_board_slot_reward_member}{GOLD} gold, +{POINTS} rank points", ("GOLD", offer.RewardGold.ToString("N0")), ("POINTS", offer.RewardRankPoints))
                                : BkoText.S("{=bko_board_slot_reward_outsider}{GOLD} gold, +{RELATION} relation", ("GOLD", offer.RewardGold.ToString("N0")), ("RELATION", offer.RewardRelation));
                            MBTextManager.SetTextVariable($"BKO_SLOT_{i}_LABEL", $"{offer.Title} {rankTag} ({rewardSummary})");
                        }
                        else
                        {
                            MBTextManager.SetTextVariable($"BKO_SLOT_{i}_LABEL", string.Empty);
                        }
                    }

                    var activeQuests = GetActiveOrderQuests(order.Id);
                    MBTextManager.SetTextVariable("ACTIVE_COUNT", activeQuests.Count.ToString());
                    return true;
                },
                null
            );

            // Slot 0
            starter.AddPlayerLine(
                "bko_board_slot_0",
                "bko_preceptor_board_choices",
                "bko_preceptor_inspect_slot",
                "{BKO_SLOT_0_LABEL}",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var offer = GetBoardOffer(order.Id, 0);
                    return offer != null && !offer.IsExpired;
                },
                () => { _selectedBoardSlot = 0; }
            );

            // Slot 1
            starter.AddPlayerLine(
                "bko_board_slot_1",
                "bko_preceptor_board_choices",
                "bko_preceptor_inspect_slot",
                "{BKO_SLOT_1_LABEL}",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var offer = GetBoardOffer(order.Id, 1);
                    return offer != null && !offer.IsExpired;
                },
                () => { _selectedBoardSlot = 1; }
            );

            // Slot 2
            starter.AddPlayerLine(
                "bko_board_slot_2",
                "bko_preceptor_board_choices",
                "bko_preceptor_inspect_slot",
                "{BKO_SLOT_2_LABEL}",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var offer = GetBoardOffer(order.Id, 2);
                    return offer != null && !offer.IsExpired;
                },
                () => { _selectedBoardSlot = 2; }
            );

            // Rivedi le quest attive
            starter.AddPlayerLine(
                "bko_board_review_active",
                "bko_preceptor_board_choices",
                "bko_preceptor_active_list",
                "{=bko_hub_review_active_txt}I wish to review my active tasks ({ACTIVE_COUNT}).",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    return GetActiveOrderQuests(order.Id).Count > 0;
                },
                null
            );

            // Ritorno dalla Bacheca
            starter.AddPlayerLine(
                "bko_board_back",
                "bko_preceptor_board_choices",
                "close_window",
                "{=bko_board_back}Return to the Chapterhouse.",
                null,
                null
            );

            // Ispezione Dettagliata Slot Selezionato
            starter.AddDialogLine(
                "bko_preceptor_inspect_details",
                "bko_preceptor_inspect_slot",
                "bko_preceptor_inspect_choices",
                "{=bko_inspect_text}Task: {BKO_INSPECT_TITLE}\nRequired rank: {BKO_INSPECT_RANK}\nObjective: {BKO_INSPECT_DESC}\nReward: {BKO_INSPECT_REWARD_DESC} (14-day limit).",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var offer = GetBoardOffer(order.Id, _selectedBoardSlot);
                    if (offer == null) return false;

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

                    MBTextManager.SetTextVariable("BKO_INSPECT_TITLE", offer.Title);
                    MBTextManager.SetTextVariable("BKO_INSPECT_DESC", offer.Description);
                    MBTextManager.SetTextVariable("BKO_INSPECT_RANK", GetFormattedRequiredRank(offer.RequiredRank, IsMember(order.Id)));

                    if (IsMember(order.Id))
                    {
                        MBTextManager.SetTextVariable("BKO_INSPECT_REWARD_DESC", BkoText.S("{=bko_inspect_reward_member}{GOLD} gold, +{POINTS} rank points, +{RELATION} relation", ("GOLD", offer.RewardGold.ToString("N0")), ("POINTS", offer.RewardRankPoints), ("RELATION", offer.RewardRelation)));
                    }
                    else
                    {
                        MBTextManager.SetTextVariable("BKO_INSPECT_REWARD_DESC", BkoText.S("{=bko_inspect_reward_outsider}{GOLD} gold, +{RELATION} relation with {ORDER_NAME} (outsider reward)", ("GOLD", offer.RewardGold.ToString("N0")), ("ORDER_NAME", order.Name), ("RELATION", offer.RewardRelation)));
                    }
                    return true;
                },
                null
            );

            // Scelta 1: Accetta Quest (se sotto il limite di quest attive)
            starter.AddPlayerLine(
                "bko_inspect_accept",
                "bko_preceptor_inspect_choices",
                "bko_preceptor_accepted_resp",
                "{=bko_inspect_accept_txt}I accept the task: it will be done.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var offer = GetBoardOffer(order.Id, _selectedBoardSlot);
                    if (offer == null) return false;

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

                    var playerRank = GetPlayerOrderRank(order.Id);
                    if (playerRank < offer.RequiredRank) return false;

                    int maxActive = GetMaxActiveQuestsForRank(playerRank);
                    var activeQuests = GetActiveOrderQuests(order.Id);
                    return activeQuests.Count < maxActive;
                },
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order != null)
                    {
                        _lastQuestAcceptSuccess = AcceptBoardQuest(order, settlement, _selectedBoardSlot, out _lastQuestAcceptFailureReason);
                        UpdatePreceptorDialogVariables(order);
                        if (!_lastQuestAcceptSuccess)
                        {
                            MBTextManager.SetTextVariable("BKO_ACCEPT_FAIL_REASON", _lastQuestAcceptFailureReason);
                            InformationManager.DisplayMessage(new InformationMessage(
                                BkoText.S("bko_msg_quest_accept_failed", "[Knighthood Orders] Cannot accept quest: {REASON}", ("REASON", _lastQuestAcceptFailureReason)),
                                Color.FromUint(0xFFFF6666)));
                        }
                    }
                    else
                    {
                        _lastQuestAcceptSuccess = false;
                        _lastQuestAcceptFailureReason = "No active chapter.";
                        MBTextManager.SetTextVariable("BKO_ACCEPT_FAIL_REASON", _lastQuestAcceptFailureReason);
                    }
                },
                100,
                (out TextObject explanation) => {
                    explanation = new TextObject("");
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    var offer = order == null ? null : GetBoardOffer(order.Id, _selectedBoardSlot);
                    if (offer != null && order != null && IsQuestTypeOnCooldown(order.Id, offer.QuestType)) {
                        float cd = GetQuestTypeCooldownDaysRemaining(order.Id, offer.QuestType);
                        explanation = BkoText.T("bko_quest_on_cooldown_expl", "This type of task is on cooldown ({DAYS} days left).", ("DAYS", $"{cd:0.#}"));
                        return false;
                    }
                    if (settlement != null && offer?.QuestType == OrderQuestType.PurgeOutlawHost &&
                        !OutlawQuestConfiguration.Instance.TryResolve(settlement, out _, out _, out string reason)) {
                        explanation = new TextObject(reason);
                        return false;
                    }
                    return true;
                }
            );

            // Scelta 2: Limite Quest Raggiunto (Informativo)
            starter.AddPlayerLine(
                "bko_inspect_limit_reached",
                "bko_preceptor_inspect_choices",
                "bko_preceptor_limit_resp",
                "{=bko_inspect_limit_txt}I already have too many active tasks. [Limit: {ACTIVE_COUNT}/{MAX_ACTIVE}]",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var offer = GetBoardOffer(order.Id, _selectedBoardSlot);
                    if (offer == null) return false;

                    var playerRank = GetPlayerOrderRank(order.Id);
                    if (playerRank < offer.RequiredRank) return false;

                    int maxActive = GetMaxActiveQuestsForRank(playerRank);
                    var activeQuests = GetActiveOrderQuests(order.Id);
                    return activeQuests.Count >= maxActive;
                },
                null
            );

            // Scelta 3: Torna alla Bacheca
            starter.AddPlayerLine(
                "bko_inspect_back",
                "bko_preceptor_inspect_choices",
                "bko_preceptor_board_menu",
                "{=bko_inspect_back_txt}Let me examine the other tasks on the board.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_accepted_resp",
                "bko_preceptor_accepted_resp",
                "close_window",
                "{=bko_inspect_accepted}Good. Return to report when the task is done, {PLAYER_TITLE}.",
                () => _lastQuestAcceptSuccess,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_accept_failed_resp",
                "bko_preceptor_accepted_resp",
                "bko_preceptor_board_menu",
                "{=bko_inspect_accept_failed}This task cannot be undertaken at this time: {BKO_ACCEPT_FAIL_REASON}",
                () => !_lastQuestAcceptSuccess,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_limit_resp",
                "bko_preceptor_limit_resp",
                "bko_preceptor_board_menu",
                "{=bko_inspect_limit_resp}You already bear {ACTIVE_COUNT} active tasks (maximum {MAX_ACTIVE} for a {ORDER_RANK}). Complete them before taking another.",
                null,
                null
            );

            // ==========================================
            // Menu Revisione Quest Attive
            // ==========================================
            starter.AddDialogLine(
                "bko_preceptor_active_list",
                "bko_preceptor_active_list",
                "bko_preceptor_active_choices",
                "{=bko_active_list_greeting}You have {ACTIVE_COUNT} active tasks for the chapter. Which do you wish to review?",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var activeQuests = GetActiveOrderQuests(order.Id);
                    MBTextManager.SetTextVariable("ACTIVE_COUNT", activeQuests.Count.ToString());
                    for (int i = 0; i < 3; i++)
                    {
                        if (i < activeQuests.Count)
                        {
                            var q = activeQuests[i];
                            int days = Math.Max(1, (int)q.QuestDueTime.RemainingDaysFromNow);
                            MBTextManager.SetTextVariable($"BKO_ACTIVE_{i}_LABEL", BkoText.S("{=bko_active_slot_label}{TITLE} ({DAYS} days left)", ("TITLE", q.Title), ("DAYS", days)));
                        }
                        else
                        {
                            MBTextManager.SetTextVariable($"BKO_ACTIVE_{i}_LABEL", "");
                        }
                    }
                    return true;
                },
                null
            );

            starter.AddPlayerLine(
                "bko_active_slot_0",
                "bko_preceptor_active_choices",
                "bko_preceptor_inspect_active",
                "{BKO_ACTIVE_0_LABEL}",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    return order != null && GetActiveOrderQuests(order.Id).Count > 0;
                },
                () => { _selectedActiveQuestIndex = 0; }
            );

            starter.AddPlayerLine(
                "bko_active_slot_1",
                "bko_preceptor_active_choices",
                "bko_preceptor_inspect_active",
                "{BKO_ACTIVE_1_LABEL}",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    return order != null && GetActiveOrderQuests(order.Id).Count > 1;
                },
                () => { _selectedActiveQuestIndex = 1; }
            );

            starter.AddPlayerLine(
                "bko_active_slot_2",
                "bko_preceptor_active_choices",
                "bko_preceptor_inspect_active",
                "{BKO_ACTIVE_2_LABEL}",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    return order != null && GetActiveOrderQuests(order.Id).Count > 2;
                },
                () => { _selectedActiveQuestIndex = 2; }
            );

            starter.AddPlayerLine(
                "bko_active_back",
                "bko_preceptor_active_choices",
                "bko_preceptor_board_menu",
                "{=bko_active_back}Return to previous duties.",
                null,
                null
            );

            // Ispezione Singola Quest Attiva
            starter.AddDialogLine(
                "bko_preceptor_inspect_active_text",
                "bko_preceptor_inspect_active",
                "bko_preceptor_active_inspect_choices",
                "{=bko_active_inspect_text}You are bound to '{BKO_ACTIVE_TITLE}'. Objective: {BKO_ACTIVE_DESC} ({BKO_ACTIVE_DAYS} days remaining). What news do you bring?",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var activeQuests = GetActiveOrderQuests(order.Id);
                    if (_selectedActiveQuestIndex < 0 || _selectedActiveQuestIndex >= activeQuests.Count) return false;

                    var quest = activeQuests[_selectedActiveQuestIndex];
                    MBTextManager.SetTextVariable("BKO_ACTIVE_TITLE", quest.Title);
                    MBTextManager.SetTextVariable("BKO_ACTIVE_DESC", quest.CustomDescription);
                    int days = Math.Max(1, (int)quest.QuestDueTime.RemainingDaysFromNow);
                    MBTextManager.SetTextVariable("BKO_ACTIVE_DAYS", days.ToString());
                    return true;
                },
                null
            );

            starter.AddPlayerLine(
                "bko_active_inspect_turnin",
                "bko_preceptor_active_inspect_choices",
                "bko_quest_ready_player_choice",
                "{=bko_active_inspect_turnin_txt}The objective is fulfilled. I hereby report its completion to receive my reward.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (order == null) return false;
                    var activeQuests = GetActiveOrderQuests(order.Id);
                    if (_selectedActiveQuestIndex >= 0 && _selectedActiveQuestIndex < activeQuests.Count)
                    {
                        var quest = activeQuests[_selectedActiveQuestIndex];
                        if (quest.IsObjectiveCompleted)
                        {
                            _selectedQuestForTurnIn = quest.StringId;
                            MBTextManager.SetTextVariable("BKO_QUEST_TITLE", quest.Title);
                            return true;
                        }
                    }
                    return false;
                },
                null
            );

            starter.AddPlayerLine(
                "bko_active_continue",
                "bko_preceptor_active_inspect_choices",
                "close_window",
                "{=bko_quest_continue_txt}The task will be finished, Preceptor.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_active_abandon",
                "bko_preceptor_active_inspect_choices",
                "bko_quest_abandon_resp",
                "{=bko_quest_abandon_txt}I cannot complete this task: I ask to be released from it. [Penalty: -3 relation]",
                null,
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order != null)
                    {
                        var activeQuests = GetActiveOrderQuests(order.Id);
                        if (_selectedActiveQuestIndex >= 0 && _selectedActiveQuestIndex < activeQuests.Count)
                        {
                            var quest = activeQuests[_selectedActiveQuestIndex];
                            ChangeOrderRelation(order, -3);
                            quest.CompleteQuestWithCancel();
                            UpdatePreceptorDialogVariables(order);
                        }
                    }
                }
            );

            starter.AddDialogLine(
                "bko_quest_abandon_resp",
                "bko_quest_abandon_resp",
                "close_window",
                "{=bko_quest_abandoned_txt}A pity. We will find another champion for this task, {PLAYER_TITLE}.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_active_back_to_list",
                "bko_preceptor_active_inspect_choices",
                "bko_preceptor_active_list",
                "{=bko_active_back_to_list}Let me review the other tasks.",
                null,
                null
            );

            // Opzione 4: Compiti Generali & Progressione Ranghi
            starter.AddPlayerLine(
                "bko_preceptor_ask_tasks",
                "bko_preceptor_options",
                "bko_preceptor_tasks_resp",
                "{=bko_dialog_tasks}What deeds grant standing and rank within {ORDER_NAME}?",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_tasks_resp",
                "bko_preceptor_tasks_resp",
                "bko_preceptor_options",
                "{=bko_dialog_tasks_resp}Chapter tasks are the main path: outsiders earn gold and our esteem (+1 to +3 relation), members earn rank points. Tournaments and victories in battle count too. Advancing through the 5 ranks opens the armory and larger recruitment quotas.",
                null,
                null
            );

            // Opzione 5: Congedo
            starter.AddPlayerLine(
                "bko_preceptor_leave",
                "bko_preceptor_options",
                "close_window",
                "{=bko_dialog_leave}Farewell, Preceptor.",
                null,
                null
            );

            // Saluto cerimoniale delle Guardie dell'Ordine nella Sala Capitolare 3D
            starter.AddDialogLine(
                "bko_knight_guard_start",
                "start",
                "close_window",
                "{=bko_knight_guard_speech}Honor to you, {PLAYER_TITLE}. {ORDER_NAME} watches over this hall.",
                () =>
                {
                    if (CampaignMission.Current?.Location == null) return false;
                    var character = CharacterObject.OneToOneConversationCharacter;
                    if (character == null) return false;

                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (order != null && order.Troops.Any(t => t.Id == character.StringId))
                    {
                        MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? BkoText.S("{=bko_title_lady}my Lady") : BkoText.S("{=bko_title_lord}my Lord"));
                        MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
                        return true;
                    }
                    if (character.StringId == "steel_lily_knight")
                    {
                        MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? BkoText.S("{=bko_title_lady}my Lady") : BkoText.S("{=bko_title_lord}my Lord"));
                        MBTextManager.SetTextVariable("ORDER_NAME", new TextObject("{=bko_generic_order_name}The Knighthood Order"));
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
                "{=bko_patrol_greet}Halt! Who goes there... Greetings, {PLAYER_TITLE}. We patrol the lands of {SETTLEMENT_NAME} for {ORDER_NAME}. Do you have orders for us?",
                conversation_order_patrol_start_on_condition,
                null,
                120
            );

            // Opzione 1: Rapporto Minacce & Covi
            starter.AddPlayerLine(
                "bko_patrol_threats",
                "bko_patrol_options",
                "bko_patrol_threats_response",
                "{=bko_patrol_threats_q}Report: have you spotted enemies or outlaw hideouts?",
                null,
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (IsChapterPatrol(party, out var settlement, out _, out var order) && settlement != null)
                    {
                        bool hideoutNear = IsThereHideoutNearSettlement(settlement);
                        if (hideoutNear)
                        {
                            MBTextManager.SetTextVariable("BKO_PATROL_REPORT_TEXT", BkoText.S("{=bko_patrol_report_hideout}There are bandit hideouts nearby: they ambush travelers on the trade roads. We drive them back, but only storming the hideout would root them out."));
                        }
                        else
                        {
                            string title = Hero.MainHero.IsFemale ? BkoText.S("{=bko_title_lady}my Lady") : BkoText.S("{=bko_title_lord}my Lord");
                            MBTextManager.SetTextVariable("BKO_PATROL_REPORT_TEXT", BkoText.S("{=bko_patrol_report_clear}The lands of {SETTLEMENT_NAME} are secure: no bandit dares challenge our lances, {PLAYER_TITLE}.", ("SETTLEMENT_NAME", settlement.Name), ("PLAYER_TITLE", title)));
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

            // Opzione 3A: Ordine Tattico di Scorta (Richiede Knight Commander+, stessa fazione, cap 1 pattuglia)
            starter.AddPlayerLine(
                "bko_patrol_order_escort",
                "bko_patrol_options",
                "bko_patrol_order_escort_check",
                "{=bko_patrol_order_escort_txt}Form up with my company and escort us. (Knight Commander+)",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (!IsChapterPatrol(party, out _, out var patrolData, out var order) || order == null || party == null) return false;
                    var rank = GetPlayerOrderRank(order.Id);
                    return rank >= 4 && !IsPatrolEscortingPlayer(party, patrolData);
                },
                null
            );

            starter.AddDialogLine(
                "bko_patrol_order_escort_wrong_faction",
                "bko_patrol_order_escort_check",
                "bko_patrol_options",
                "{=bko_patrol_order_escort_wrong_faction_ans}With respect, Commander, our chapter answers to {FACTION_NAME}: we cannot march under another banner.",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (!IsChapterPatrol(party, out var settlement, out _, out _) || settlement == null) return false;
                    if (settlement.MapFaction == Hero.MainHero?.MapFaction) return false;
                    MBTextManager.SetTextVariable("FACTION_NAME", settlement.MapFaction?.Name ?? settlement.Name);
                    return true;
                },
                null,
                120
            );

            starter.AddDialogLine(
                "bko_patrol_order_escort_cap",
                "bko_patrol_order_escort_check",
                "bko_patrol_options",
                "{=bko_patrol_order_escort_cap_ans}Commander, the vanguard of {ESCORT_SETTLEMENT} is already riding at your side. Order discipline allows only one chapter patrol to escort you at a time.",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (party == null) return false;
                    if (!TryGetEscortingPatrolSettlement(party, out var otherSettlement) || otherSettlement == null) return false;
                    MBTextManager.SetTextVariable("ESCORT_SETTLEMENT", otherSettlement.Name);
                    return true;
                },
                null,
                110
            );

            starter.AddDialogLine(
                "bko_patrol_order_escort_resp",
                "bko_patrol_order_escort_check",
                "bko_patrol_options",
                "{=bko_patrol_order_escort_done}At your command, Commander. We ride with you.",
                null,
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (party != null)
                    {
                        if (IsChapterPatrol(party, out _, out var patrolData, out _) && patrolData != null)
                        {
                            patrolData.PatrolState = ChapterPatrolState.Escorting;
                            patrolData.RespondingToPartyId = null;
                        }
                        party.SetMoveEscortParty(MobileParty.MainParty, MobileParty.NavigationType.Default, false);
                        party.RecalculateShortTermBehavior();
                    }
                },
                100
            );

            // Opzione 3B: Ordine Tattico di Ripresa Pattugliamento (Richiede Knight Commander+ e sta attualmente scortando)
            starter.AddPlayerLine(
                "bko_patrol_order_resume",
                "bko_patrol_options",
                "bko_patrol_order_resume_resp",
                "{=bko_patrol_order_resume_txt}Break off the escort and resume your patrol around {SETTLEMENT_NAME}.",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (!IsChapterPatrol(party, out _, out var patrolData, out var order) || order == null || party == null) return false;
                    var rank = GetPlayerOrderRank(order.Id);
                    return rank >= 4 && IsPatrolEscortingPlayer(party, patrolData);
                },
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (party != null && IsChapterPatrol(party, out var settlement, out var patrolData, out _) && settlement != null)
                    {
                        if (patrolData != null)
                        {
                            patrolData.PatrolState = ChapterPatrolState.OnPatrol;
                            patrolData.RespondingToPartyId = null;
                        }
                        party.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);
                        party.RecalculateShortTermBehavior();
                    }
                }
            );

            starter.AddDialogLine(
                "bko_patrol_order_resume_resp",
                "bko_patrol_order_resume_resp",
                "bko_patrol_options",
                "{=bko_patrol_order_resume_done}Understood. We return to our watch over {SETTLEMENT_NAME}.",
                null,
                null
            );

            // Opzione 3C: Spiegazione autorizzazione ordini tattici (Se il rango è inferiore a Knight Commander)
            starter.AddPlayerLine(
                "bko_patrol_order_locked",
                "bko_patrol_options",
                "bko_patrol_order_locked_resp",
                "{=bko_patrol_order_locked_txt}I wish to give orders to your patrol.",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (!IsChapterPatrol(party, out _, out _, out var order) || order == null) return false;
                    var rank = GetPlayerOrderRank(order.Id);
                    return rank < 4;
                },
                null
            );

            starter.AddDialogLine(
                "bko_patrol_order_locked_resp",
                "bko_patrol_order_locked_resp",
                "bko_patrol_options",
                "{=bko_patrol_order_locked_ans}With respect, {PLAYER_TITLE}: we answer to the chapter's authority. Only a Knight Commander (Rank 4 or higher) can direct us.",
                null,
                null
            );

            // Opzione 3: Congedo
            starter.AddPlayerLine(
                "bko_patrol_leave",
                "bko_patrol_options",
                "close_window",
                "{=bko_patrol_leave_q}Keep the roads safe. Farewell.",
                null,
                () =>
                {
                    if (PlayerEncounter.Current != null)
                    {
                        PlayerEncounter.LeaveEncounter = true;
                    }
                }
            );

            // ==========================================
            // Dialogo Ordini Erranti (Roaming / Landless)
            // ==========================================
            starter.AddDialogLine(
                "bko_roaming_start",
                "start",
                "bko_roaming_options",
                "{=bko_roaming_greet}Halt, traveler. We are errant brothers of {ORDER_NAME}, seeking trials and glory. ({GRANDMASTER_NAME}: {ORDER_RELATION}). What brings you across our path?",
                conversation_roaming_order_start_on_condition,
                null,
                115
            );

            starter.AddPlayerLine(
                "bko_roaming_ask_quest",
                "bko_roaming_options",
                "bko_roaming_quest_resp",
                "{=bko_roaming_quest_q}Tell me about your errant company.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_roaming_quest_resp",
                "bko_roaming_quest_resp",
                "bko_roaming_options",
                "{=bko_roaming_quest_ans}We swear fealty to no king: we roam the wilds to punish outlaws and uphold our vows.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_roaming_ask_grandmaster",
                "bko_roaming_options",
                "bko_roaming_grandmaster_resp",
                "{=bko_roaming_gm_q}Where can I find {GRANDMASTER_NAME}?",
                conversation_roaming_ask_grandmaster_on_condition,
                null
            );

            starter.AddDialogLine(
                "bko_roaming_grandmaster_resp",
                "bko_roaming_grandmaster_resp",
                "bko_roaming_options",
                "{=bko_roaming_gm_ans}{GRANDMASTER_NAME} resides in {GRANDMASTER_LOCATION}. You must travel there for an audience.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_roaming_leave",
                "bko_roaming_options",
                "close_window",
                "{=bko_roaming_leave_q}Good hunting. Farewell.",
                null,
                () =>
                {
                    if (PlayerEncounter.Current != null)
                    {
                        PlayerEncounter.LeaveEncounter = true;
                    }
                }
            );

            // ==========================================
            // Dialogo Gran Maestro (Lord's Hall / Udienza)
            // ==========================================
            starter.AddDialogLine(
                "bko_grandmaster_start",
                "start",
                "bko_grandmaster_options",
                "{=!}{BKO_GM_GREETING}",
                conversation_grandmaster_start_on_condition,
                null,
                120
            );

            // Opzione di congedo immediato se il giocatore e bandito dall'Ordine
            starter.AddPlayerLine(
                "bko_gm_banned_leave",
                "bko_grandmaster_options",
                "close_window",
                "{=bko_gm_banned_leave_txt}I will leave.",
                () => _conversationGrandmasterOrder != null && IsBannedFromOrder(_conversationGrandmasterOrder.Id),
                null
            );

            // Investitura Rango 4 -> 5: La Schiera Consacrata
            starter.AddPlayerLine(
                "bko_gm_trial_4_5",
                "bko_grandmaster_options",
                "bko_trial_4_5_check",
                "{=bko_trial_4_5_q}Grandmaster, I ask to lead the Consecrated Host to be proclaimed High Paladin.",
                () =>
                {
                    if (_conversationGrandmasterOrder == null || !IsMember(_conversationGrandmasterOrder.Id)) return false;
                    bool alreadyOnTrial = GetActiveOrderQuests(_conversationGrandmasterOrder.Id).Any(q => q.QuestType == OrderQuestType.HighPaladinTrial);
                    return GetPlayerProgressionRank(_conversationGrandmasterOrder.Id) == 4 &&
                           GetOrderRankPoints(_conversationGrandmasterOrder.Id) >= 520 &&
                           !alreadyOnTrial;
                },
                null
            );

            starter.AddDialogLine(
                "bko_gm_trial_4_5_busy",
                "bko_trial_4_5_check",
                "bko_grandmaster_options",
                "{=bko_trial_active_quest_block}Before facing an Investiture Trial, you must complete your currently active Order task.",
                () => _conversationGrandmasterOrder != null && GetActiveOrderQuest(_conversationGrandmasterOrder.Id) != null,
                null,
                120
            );

            starter.AddDialogLine(
                "bko_gm_trial_4_5_need_troops",
                "bko_trial_4_5_check",
                "bko_grandmaster_options",
                "{=bko_trial_need_troops_txt}To undertake this trial you must lead at least {REQUIRED_TROOPS} brothers of {ORDER_NAME} in your party. You currently have {CURRENT_TROOPS}: you still need {MISSING_TROOPS} more.",
                () =>
                {
                    if (_conversationGrandmasterOrder == null) return false;
                    int current = KnighthoodOrderQuest.CountOrderTroopsInMainParty(_conversationGrandmasterOrder);
                    int required = KnighthoodOrderQuest.HighPaladinTrialMinOrderTroops;
                    if (current >= required) return false;
                    MBTextManager.SetTextVariable("ORDER_NAME", _conversationGrandmasterOrder.Name);
                    MBTextManager.SetTextVariable("CURRENT_TROOPS", current);
                    MBTextManager.SetTextVariable("REQUIRED_TROOPS", required);
                    MBTextManager.SetTextVariable("MISSING_TROOPS", required - current);
                    return true;
                },
                null,
                110
            );

            starter.AddDialogLine(
                "bko_trial_4_5_desc",
                "bko_trial_4_5_check",
                "bko_trial_4_5_choices",
                "{=bko_trial_4_5_desc_txt}The mantle of High Paladin demands the supreme trial. Our rival's Grand Champion's Host marches near: you have assembled your Consecrated Host — face and defeat them in open battle. Only in victory shall our sacred relic crown your brow. Do you accept the trial?",
                null,
                null,
                100
            );

            starter.AddPlayerLine(
                "bko_trial_4_5_accept",
                "bko_trial_4_5_choices",
                "close_window",
                "{=bko_trial_4_5_accept_txt}For the honor of the Order, I will lead the Consecrated Host to victory.",
                null,
                () =>
                {
                    if (_conversationGrandmasterOrder != null)
                    {
                        var settlement = Settlement.CurrentSettlement ?? Hero.MainHero?.CurrentSettlement ?? (Settlement.Find(_conversationGrandmasterOrder.GrandmasterSettlementId) ?? Settlement.All.FirstOrDefault(s => s.IsTown));
                        if (settlement != null)
                        {
                            StartHighPaladinTrialQuest(settlement, _conversationGrandmasterOrder);
                        }
                    }
                }
            );

            starter.AddPlayerLine(
                "bko_trial_4_5_decline",
                "bko_trial_4_5_choices",
                "bko_grandmaster_options",
                "{=bko_trial_4_5_decline_txt}I must muster more brothers before daring such a feat.",
                null,
                null
            );

            // Uscita Volontaria e Bando Permanente (Gran Maestro)
            starter.AddPlayerLine(
                "bko_gm_leave_order",
                "bko_grandmaster_options",
                "bko_gm_leave_order_warn",
                "{=bko_leave_order_gm_q}Grandmaster, I intend to lay down my mantle and leave the Order.",
                () => _conversationGrandmasterOrder != null && IsMember(_conversationGrandmasterOrder.Id),
                null
            );

            starter.AddDialogLine(
                "bko_gm_leave_order_warn",
                "bko_gm_leave_order_warn",
                "bko_gm_leave_order_choices",
                "{=bko_leave_order_gm_warn_txt}Whoever breaks the sacred bond with me will never find forgiveness. You will be permanently banished, scorned across Calradia, and stripped of all honor. Is this your irrevocable will?",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_gm_leave_order_confirm",
                "bko_gm_leave_order_choices",
                "close_window",
                "{=bko_leave_order_confirm_txt}Yes, I renounce my vows and leave the Order forever.",
                null,
                () =>
                {
                    if (_conversationGrandmasterOrder != null)
                    {
                        LeaveOrderWithPermanentBan(_conversationGrandmasterOrder);
                    }
                }
            );

            starter.AddPlayerLine(
                "bko_gm_leave_order_cancel",
                "bko_gm_leave_order_choices",
                "bko_grandmaster_options",
                "{=bko_leave_order_cancel_txt}I spoke rashly. My vows stand firm.",
                null,
                null
            );

            // Opzione 1: Riconciliazione Diplomatica (Se relazione negativa)
            starter.AddPlayerLine(
                "bko_gm_reconcile_start",
                "bko_grandmaster_options",
                "bko_gm_reconcile_demand",
                "{=bko_gm_reconcile_q}I am here to make amends for my wrongs against {ORDER_NAME}.",
                () => conversation_gm_reconcile_on_condition() && !IsBannedFromOrder(_conversationGrandmasterOrder?.Id ?? ""),
                null
            );

            starter.AddDialogLine(
                "bko_gm_reconcile_demand",
                "bko_gm_reconcile_demand",
                "bko_gm_reconcile_choices",
                "{=bko_gm_reconcile_demand_txt}The order's honor is not bought cheaply, {PLAYER_NAME}. To return to neutral standing with our chapters you will pay {ATONEMENT_COST} gold to our treasury. Do you accept?",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_gm_reconcile_accept",
                "bko_gm_reconcile_choices",
                "bko_gm_reconcile_done",
                "{=bko_gm_reconcile_accept_txt}Here is the gold ({ATONEMENT_COST}{GOLD_ICON}). May our past enmities be forgotten.",
                conversation_gm_can_afford_reconcile,
                conversation_gm_pay_reconcile_on_consequence
            );

            starter.AddDialogLine(
                "bko_gm_reconcile_done",
                "bko_gm_reconcile_done",
                "bko_grandmaster_options",
                "{=bko_gm_reconcile_done_txt}The offering is accepted: your standing returns to neutral and the chapters open their doors to you again.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_gm_reconcile_cant_afford",
                "bko_gm_reconcile_choices",
                "close_window",
                "{=bko_gm_reconcile_broke_txt}I do not carry enough gold. [Requires {ATONEMENT_COST} gold]",
                conversation_gm_cannot_afford_reconcile,
                null
            );

            starter.AddPlayerLine(
                "bko_gm_reconcile_decline",
                "bko_gm_reconcile_choices",
                "close_window",
                "{=bko_gm_reconcile_decline_txt}I must think before parting with such a sum.",
                null,
                null
            );

            // Opzione 2: Dottrina e Storia
            starter.AddPlayerLine(
                "bko_gm_ask_doctrine",
                "bko_grandmaster_options",
                "bko_gm_doctrine_resp",
                "{=bko_dialog_lore}Tell me of the doctrine and duties of {ORDER_NAME}.",
                () => _conversationGrandmasterOrder != null && !IsBannedFromOrder(_conversationGrandmasterOrder.Id),
                null
            );

            starter.AddDialogLine(
                "bko_gm_doctrine_resp",
                "bko_gm_doctrine_resp",
                "bko_grandmaster_options",
                "{=bko_gm_doctrine_resp_txt}\"{ORDER_DOCTRINE_DESC}\" As Grandmaster, I see that our brothers uphold these vows across Calradia.",
                null,
                null
            );

            // Opzione 3: Stato dell'Ordine nel regno
            starter.AddPlayerLine(
                "bko_gm_ask_status",
                "bko_grandmaster_options",
                "bko_gm_status_resp",
                "{=bko_gm_ask_status_q}How fares our Order across Calradia?",
                () => _conversationGrandmasterOrder != null && !IsBannedFromOrder(_conversationGrandmasterOrder.Id),
                null
            );

            starter.AddDialogLine(
                "bko_gm_status_resp",
                "bko_gm_status_resp",
                "bko_grandmaster_options",
                "{=bko_gm_status_resp_txt}{ORDER_NAME} maintains {CHAPTER_COUNT} chapters and fields {ERRANT_COUNT} errant companies across the realm.",
                conversation_gm_status_on_condition,
                null
            );

            // Opzione 4: Congedo
            starter.AddPlayerLine(
                "bko_gm_leave",
                "bko_grandmaster_options",
                "close_window",
                "{=bko_gm_leave_q}Thank you for the audience, Grandmaster. Farewell.",
                () => _conversationGrandmasterOrder != null && !IsBannedFromOrder(_conversationGrandmasterOrder.Id),
                null
            );
        }

        private bool conversation_preceptor_feudal_decision_on_condition()
        {
            var character = CharacterObject.OneToOneConversationCharacter;
            if (character == null) return false;

            var settlement = Settlement.CurrentSettlement ?? Hero.MainHero.CurrentSettlement;
            if (settlement == null || settlement.OwnerClan != Clan.PlayerClan) return false;

            var data = GetChapterData(settlement);
            if (data == null || !data.IsAwaitingPlayerDecision) return false;

            var order = GetChapterOrder(settlement);
            if (order == null) return false;

            bool isPreceptor = (data.PreceptorHero != null && character == data.PreceptorHero.CharacterObject)
                || (!string.IsNullOrEmpty(order.PreceptorId) && character.StringId == order.PreceptorId)
                || character.StringId == "steel_lily_preceptor";

            if (isPreceptor)
            {
                UpdatePreceptorDialogVariables(order);
                MBTextManager.SetTextVariable("SETTLEMENT_NAME", settlement.Name);
                MBTextManager.SetTextVariable("PLAYER_NAME", Hero.MainHero.Name);
                return true;
            }

            return false;
        }

        private void conversation_preceptor_decision_confirm_on_consequence()
        {
            var settlement = Settlement.CurrentSettlement ?? Hero.MainHero.CurrentSettlement;
            if (settlement != null)
            {
                ConfirmChapterCharter(settlement);
            }
        }

        private void conversation_preceptor_decision_expel_on_consequence()
        {
            var settlement = Settlement.CurrentSettlement ?? Hero.MainHero.CurrentSettlement;
            if (settlement != null)
            {
                ExpelChapter(settlement, true);
                _returnToSettlementAfterConversation = true;
            }
        }

        private bool conversation_preceptor_investiture_on_condition()
        {
            var character = CharacterObject.OneToOneConversationCharacter;
            if (character == null) return false;

            var settlement = Settlement.CurrentSettlement;
            if (settlement == null) return false;

            var data = GetChapterData(settlement);
            if (data == null) return false;

            var order = GetChapterOrder(settlement);
            if (order == null) return false;

            bool isPreceptor = (data.PreceptorHero != null && character == data.PreceptorHero.CharacterObject)
                || (!string.IsNullOrEmpty(order.PreceptorId) && character.StringId == order.PreceptorId)
                || character.StringId == "steel_lily_preceptor";

            if (isPreceptor)
            {
                var rank = GetPlayerOrderRank(order.Id);
                int celebrated = _celebratedRanks.TryGetValue(order.Id, out int val) ? val : 0;

                if (rank > 0 && rank > celebrated)
                {
                    UpdatePreceptorDialogVariables(order);
                    string heroName = Hero.MainHero.Name.ToString();
                    string speech = rank switch
                    {
                        1 => BkoText.S("{=bko_investiture_speech_1}Greetings, {HERO_NAME}. Your service to {ORDER_NAME} has convinced the chapter: from today you are a Novice of the order. Serve with discipline and honor.", ("HERO_NAME", heroName), ("ORDER_NAME", order.Name)),
                        2 => BkoText.S("{=bko_investiture_speech_2}The chapter recognizes your service, {HERO_NAME}. From today you are a Lay Brother of {ORDER_NAME}.", ("HERO_NAME", heroName), ("ORDER_NAME", order.Name)),
                        3 => BkoText.S("{=bko_investiture_speech_3}Kneel, {HERO_NAME}. You have proven worthy: rise a Knight Brother of {ORDER_NAME}. The chapter armory is open to you, and our knights will answer your call.", ("HERO_NAME", heroName), ("ORDER_NAME", order.Name)),
                        4 => BkoText.S("{=bko_investiture_speech_4}The chapter recognizes your command, {HERO_NAME}. We invest you as Knight Commander of {ORDER_NAME}: our patrols will answer to your orders.", ("HERO_NAME", heroName), ("ORDER_NAME", order.Name)),
                        5 => BkoText.S("{=bko_investiture_speech_5}By acclamation of all chapters, we proclaim you High Paladin of {ORDER_NAME}, {HERO_NAME}. You are the order's foremost martial champion.", ("HERO_NAME", heroName), ("ORDER_NAME", order.Name)),
                        _ => BkoText.S("{=bko_investiture_speech_default}We honor your new rank within {ORDER_NAME}.", ("ORDER_NAME", order.Name))
                    };
                    MBTextManager.SetTextVariable("INVESTITURE_SPEECH", speech);
                    return true;
                }
            }

            return false;
        }

        private void conversation_preceptor_investiture_on_consequence()
        {
            var settlement = Settlement.CurrentSettlement;
            var order = GetChapterOrder(settlement);
            if (order == null) return;

            var rank = GetPlayerOrderRank(order.Id);
            _celebratedRanks[order.Id] = rank;

            float renownGain = rank switch
            {
                >= 1 and < 4 => 5f,
                >= 4 and < 8 => 15f,
                >= 8 and < 10 => 30f,
                10 => 60f,
                _ => 5f
            };

            GainRenownAction.Apply(Hero.MainHero, renownGain, false);
            MobileParty.MainParty.RecentEventsMorale += 5f;

            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S("{=bko_msg_investiture_complete}[Knighthood Orders] You have been invested as {RANK_TITLE} of {ORDER_NAME} (+{RENOWN} renown, +5 morale).",
                    ("RANK_TITLE", GetRankTitle(rank)), ("ORDER_NAME", order.Name), ("RENOWN", renownGain.ToString("F0"))),
                Color.FromUint(0xFFFFD700)));
        }

        private bool conversation_preceptor_start_on_condition()
        {
            var character = CharacterObject.OneToOneConversationCharacter;
            if (character == null) return false;

            var settlement = Settlement.CurrentSettlement;
            if (settlement == null) return false;

            var data = GetChapterData(settlement);
            if (data == null) return false;

            var order = GetChapterOrder(settlement);
            if (order == null) return false;

            bool isPreceptor = (data.PreceptorHero != null && character == data.PreceptorHero.CharacterObject)
                || (!string.IsNullOrEmpty(order.PreceptorId) && character.StringId == order.PreceptorId)
                || character.StringId == "steel_lily_preceptor";

            if (isPreceptor)
            {
                UpdatePreceptorDialogVariables(order);
                return true;
            }

            return false;
        }

        private void UpdatePreceptorDialogVariables(KnighthoodOrder order)
        {
            var rank = GetPlayerOrderRank(order.Id);
            var gm = GetOrCreateGrandmaster(order);
            int progressionRank = GetPlayerProgressionRank(order.Id);
            MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? BkoText.S("{=bko_title_lady}my Lady") : BkoText.S("{=bko_title_lord}my Lord"));
            MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
            MBTextManager.SetTextVariable("ORDER_RANK", GetRankTitle(rank));
            MBTextManager.SetTextVariable("ORDER_PROGRESS_TEXT", GetOrderProgressText(order.Id, progressionRank));
            MBTextManager.SetTextVariable("GRANDMASTER_NAME", gm?.Name ?? new TextObject(order.GrandmasterName));
            MBTextManager.SetTextVariable("ORDER_RELATION", GetOrderRelation(order).ToString());
            MBTextManager.SetTextVariable("ORDER_DOCTRINE_DESC", order.Description);

            var gmName = gm?.Name ?? new TextObject(order.GrandmasterName);
            string statusSummary = IsMember(order.Id)
                ? BkoText.S("{=bko_preceptor_status_member}Rank: {RANK_TITLE} (Rank {RANK_NUM}) · {PROGRESS} · Relation with {GM_NAME}: {REL}",
                    ("RANK_TITLE", GetRankTitle(rank)), ("RANK_NUM", progressionRank), ("PROGRESS", GetOrderProgressText(order.Id, progressionRank)), ("GM_NAME", gmName), ("REL", GetOrderRelation(order)))
                : BkoText.S("{=bko_preceptor_status_outsider}Relation with {GM_NAME}: {REL} (Outsider)",
                    ("GM_NAME", gmName), ("REL", GetOrderRelation(order)));
            MBTextManager.SetTextVariable("BKO_PRECEPTOR_STATUS_SUMMARY", statusSummary);
        }

        private static void ShowRequisitionFailure(string reason)
        {
            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] {reason}", Color.FromUint(0xFFFF6666)));
        }

        private string GetOrderProgressText(string orderId, int rank)
        {
            if (rank < 1) return BkoText.S("{=bko_progress_not_sworn}Not sworn");

            int points = GetOrderRankPoints(orderId);
            var progression = KnighthoodOrderManager.Instance.Progression;
            if (rank >= 5 || !progression.TryGetValue(rank + 1, out var nextRank))
            {
                return BkoText.S("{=bko_progress_max}Rank {RANK}/5 — {POINTS} points (maximum)", ("RANK", rank), ("POINTS", points));
            }

            return BkoText.S("{=bko_progress_points}Rank {RANK}/5 — {POINTS}/{REQ} points", ("RANK", rank), ("POINTS", points), ("REQ", nextRank.RankPointsRequired));
        }

        private string GetWeeklyFavorStatusText(string orderId, int rank)
        {
            return string.Empty;
        }

        private bool conversation_order_patrol_start_on_condition()
        {
            if (MobileParty.ConversationParty == null) return false;
            if (!IsChapterPatrol(MobileParty.ConversationParty, out var settlement, out var data, out var order) || settlement == null || order == null)
            {
                return false;
            }

            var rank = GetPlayerOrderRank(order.Id);
            CharacterObject? bulwark = (order.Troops.Count > 0) ? MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[0].Id) : MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_bulwark");
            CharacterObject? knight = (order.Troops.Count > 1) ? MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[1].Id) : MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");

            MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? BkoText.S("{=bko_title_lady}my Lady") : BkoText.S("{=bko_title_lord}my Lord"));
            MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
            MBTextManager.SetTextVariable("SETTLEMENT_NAME", settlement.Name);
            MBTextManager.SetTextVariable("ORDER_RANK", GetRankTitle(rank));
            MBTextManager.SetTextVariable("ORDER_BULWARK_NAME", bulwark?.Name ?? new TextObject("{=bko_default_squire_name}Squire"));
            MBTextManager.SetTextVariable("ORDER_KNIGHT_NAME", knight?.Name ?? new TextObject("{=bko_default_knight_name}Knight"));
            return true;
        }

        private bool conversation_roaming_order_start_on_condition()
        {
            if (MobileParty.ConversationParty == null) return false;
            if (!IsRoamingOrderParty(MobileParty.ConversationParty, out var order) || order == null)
            {
                return false;
            }

            var gm = GetOrCreateGrandmaster(order);
            MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? BkoText.S("{=bko_title_lady}my Lady") : BkoText.S("{=bko_title_lord}my Lord"));
            MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
            MBTextManager.SetTextVariable("GRANDMASTER_NAME", gm?.Name ?? new TextObject(order.GrandmasterName));
            MBTextManager.SetTextVariable("ORDER_RELATION", GetOrderRelation(order).ToString());
            return true;
        }

        private bool conversation_roaming_ask_grandmaster_on_condition()
        {
            var party = MobileParty.ConversationParty;
            if (!IsRoamingOrderParty(party, out var order) || order == null) return false;

            var gm = GetOrCreateGrandmaster(order);
            if (gm == null) return false;

            Settlement? residence = gm.CurrentSettlement ?? gm.HomeSettlement
                ?? Settlement.All.FirstOrDefault(s => s.IsTown && s.Culture?.StringId == order.CultureId)
                ?? Settlement.All.FirstOrDefault(s => s.IsCastle && s.Culture?.StringId == order.CultureId);
            if (residence == null) return false;

            MBTextManager.SetTextVariable("GRANDMASTER_NAME", gm.Name);
            MBTextManager.SetTextVariable("GRANDMASTER_LOCATION", residence.Name);
            return true;
        }

        private bool conversation_preceptor_ask_grandmaster_on_condition()
        {
            var settlement = Settlement.CurrentSettlement ?? Hero.MainHero?.CurrentSettlement;
            var order = settlement != null ? GetChapterOrder(settlement) : null;
            if (order == null) return false;

            var gm = GetOrCreateGrandmaster(order);
            if (gm == null) return false;

            Settlement? residence = gm.CurrentSettlement ?? gm.HomeSettlement
                ?? Settlement.All.FirstOrDefault(s => s.IsTown && s.Culture?.StringId == order.CultureId)
                ?? Settlement.All.FirstOrDefault(s => s.IsCastle && s.Culture?.StringId == order.CultureId);
            if (residence == null) return false;

            MBTextManager.SetTextVariable("GRANDMASTER_NAME", gm.Name);
            MBTextManager.SetTextVariable("GRANDMASTER_LOCATION", residence.Name);

            if (settlement != null && residence == settlement)
            {
                MBTextManager.SetTextVariable("BKO_PRECEPTOR_GM_LOCATION_TEXT",
                    BkoText.S("bko_preceptor_gm_here", "{GRANDMASTER_NAME} is here, in {GRANDMASTER_LOCATION}: you may request an audience directly.",
                        ("GRANDMASTER_NAME", gm.Name), ("GRANDMASTER_LOCATION", residence.Name)));
            }
            else
            {
                MBTextManager.SetTextVariable("BKO_PRECEPTOR_GM_LOCATION_TEXT",
                    BkoText.S("bko_preceptor_gm_elsewhere", "{GRANDMASTER_NAME} resides in {GRANDMASTER_LOCATION}: that is where the order is led from.",
                        ("GRANDMASTER_NAME", gm.Name), ("GRANDMASTER_LOCATION", residence.Name)));
            }

            return true;
        }

        #endregion

        #region Grandmaster Dialogue System

        public bool IsGrandmaster(Hero? hero, out KnighthoodOrder? order)
        {
            order = null;
            if (hero == null) return false;

            foreach (var o in KnighthoodOrderManager.Instance.Orders)
            {
                Hero? gm = GetRegisteredGrandmaster(o);
                if (gm != null && gm == hero)
                {
                    order = o;
                    return true;
                }
            }
            return false;
        }

        private bool conversation_grandmaster_start_on_condition()
        {
            var character = CharacterObject.OneToOneConversationCharacter;
            var hero = character?.HeroObject;
            if (hero == null) return false;

            if (!IsGrandmaster(hero, out KnighthoodOrder? order) || order == null) return false;

            _conversationGrandmasterOrder = order;
            int relation = GetOrderRelation(order);
            _conversationGrandmasterAtonementCost = Math.Max(2000, Math.Abs(relation) * 600);

            MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
            MBTextManager.SetTextVariable("GRANDMASTER_NAME", hero.Name);
            MBTextManager.SetTextVariable("ORDER_RELATION", relation.ToString());
            MBTextManager.SetTextVariable("ATONEMENT_COST", _conversationGrandmasterAtonementCost.ToString("N0"));
            MBTextManager.SetTextVariable("PLAYER_NAME", Hero.MainHero?.Name ?? new TextObject("Traveler"));
            MBTextManager.SetTextVariable("ORDER_DOCTRINE_DESC", order.Description);

            bool isMember = IsMember(order.Id);
            int rank = isMember ? GetPlayerProgressionRank(order.Id) : 0;
            MBTextManager.SetTextVariable("RANK_TITLE", GetRankTitle(rank));

            if (IsBannedFromOrder(order.Id))
            {
                MBTextManager.SetTextVariable("BKO_GM_GREETING", BkoText.S(
                    "bko_gm_greet_banned",
                    "You have betrayed your vows and broken your bond with {ORDER_NAME}, oathbreaker. There is neither redemption nor audience for one who casts our mantle into the mud. Begone!",
                    ("ORDER_NAME", order.Name)));
            }
            else if (relation < 0)
            {
                MBTextManager.SetTextVariable("BKO_GM_GREETING", BkoText.S(
                    "bko_gm_greet_negative",
                    "Your name is in disgrace with {ORDER_NAME}, {PLAYER_NAME} (relation: {ORDER_RELATION}). Our chapters will deny you every service until you make amends.",
                    ("ORDER_NAME", order.Name),
                    ("PLAYER_NAME", Hero.MainHero?.Name ?? new TextObject("Traveler")),
                    ("ORDER_RELATION", relation)));
            }
            else if (isMember)
            {
                MBTextManager.SetTextVariable("BKO_GM_GREETING", BkoText.S(
                    "bko_gm_greet_member",
                    "Greetings, {RANK_TITLE} {PLAYER_NAME}. What brings you before {ORDER_NAME}?",
                    ("RANK_TITLE", GetRankTitle(rank)),
                    ("PLAYER_NAME", Hero.MainHero?.Name ?? new TextObject("Traveler")),
                    ("ORDER_NAME", order.Name)));
            }
            else
            {
                MBTextManager.SetTextVariable("BKO_GM_GREETING", BkoText.S(
                    "bko_gm_greet_outsider",
                    "Greetings, traveler. I am {GRANDMASTER_NAME}, at the head of {ORDER_NAME}. What brings you to us?",
                    ("GRANDMASTER_NAME", hero.Name),
                    ("ORDER_NAME", order.Name)));
            }

            return true;
        }

        private bool conversation_gm_reconcile_on_condition()
        {
            if (_conversationGrandmasterOrder == null) return false;
            return GetOrderRelation(_conversationGrandmasterOrder) < 0;
        }

        private bool conversation_gm_can_afford_reconcile()
        {
            return (Hero.MainHero?.Gold ?? 0) >= _conversationGrandmasterAtonementCost;
        }

        private bool conversation_gm_cannot_afford_reconcile()
        {
            return (Hero.MainHero?.Gold ?? 0) < _conversationGrandmasterAtonementCost;
        }

        private void conversation_gm_pay_reconcile_on_consequence()
        {
            if (_conversationGrandmasterOrder == null || Hero.MainHero == null) return;
            if (Hero.MainHero.Gold < _conversationGrandmasterAtonementCost) return;

            GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, _conversationGrandmasterAtonementCost, true);
            SetOrderRelation(_conversationGrandmasterOrder, 0);

            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S("bko_gm_reconcile_msg_success",
                    "[Knighthood Orders] Restitution accepted. Your standing with {ORDER_NAME} has been restored to Neutral (0). Chapter services are resumed.",
                    ("ORDER_NAME", _conversationGrandmasterOrder.Name)),
                Color.FromUint(0xFF33CC33)));

            // Re-update variables for greetings
            int relation = GetOrderRelation(_conversationGrandmasterOrder);
            MBTextManager.SetTextVariable("ORDER_RELATION", relation.ToString());
        }

        private bool conversation_gm_status_on_condition()
        {
            if (_conversationGrandmasterOrder == null) return false;

            int chapterCount = _chapters.Values.Count(c => c.OrderId == _conversationGrandmasterOrder.Id);
            int errantCount = _roamingPartiesByOrder.TryGetValue(_conversationGrandmasterOrder.Id, out var parties)
                ? parties.Count
                : 0;

            MBTextManager.SetTextVariable("CHAPTER_COUNT", chapterCount.ToString());
            MBTextManager.SetTextVariable("ERRANT_COUNT", errantCount.ToString());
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

            foreach (var kvp in _roamingPartiesByOrder)
            {
                if (kvp.Value != null && kvp.Value.Contains(party.StringId))
                {
                    order = KnighthoodOrderManager.Instance.GetOrderById(kvp.Key);
                    return order != null;
                }
            }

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

            if (KnighthoodOrderSettings.Instance?.EnableRoamingOrders != true) return;

            int spawnedToday = 0;
            const int maxRoamingSpawnsPerDay = 2;
            foreach (var order in KnighthoodOrderManager.Instance.Orders)
            {
                if (CheckAndSpawnRoamingParty(order, allowSpawn: spawnedToday < maxRoamingSpawnsPerDay))
                {
                    spawnedToday++;
                }
            }
        }

        private void ProcessWeeklyOrderFavorPayments()
        {
        }

        private void ProcessWeeklyOrderFavorPayment(string orderId, int paymentRank)
        {
        }

        public int GetDaysUntilOrderFavorPayment(string orderId)
        {
            if (!IsMember(orderId)) return 0;
            if (!_nextOrderFavorPaymentTime.TryGetValue(orderId, out CampaignTime nextPayment) ||
                nextPayment == CampaignTime.Zero) return 7;
            return Math.Max(0, (int)Math.Ceiling(nextPayment.ToDays - CampaignTime.Now.ToDays));
        }

        public bool IsOrderFavorPaymentSuspended(string orderId)
        {
            if (!IsMember(orderId)) return false;
            var order = KnighthoodOrderManager.Instance.GetOrderById(orderId);
            Hero? grandmaster = GetRegisteredGrandmaster(order);
            return grandmaster == null || !grandmaster.IsAlive ||
                   CharacterRelationManager.GetHeroRelation(Hero.MainHero, grandmaster) < 0;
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

            _roamingOrderParties[order.Id] = roamingParty.StringId;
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
                    if (_roamingOrderParties.TryGetValue(kvp.Key, out var oldId) && oldId == mobileParty.StringId)
                    {
                        _roamingOrderParties[kvp.Key] = string.Empty;
                    }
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

#if DEBUG
        internal Commands.BkoDebugSnapshot CaptureDebugSnapshot()
        {
            static Dictionary<string, double> ToDayDict(Dictionary<string, CampaignTime> src) =>
                src.ToDictionary(k => k.Key, v => Math.Round(v.Value.ToDays, 4), StringComparer.Ordinal);

            return new Commands.BkoDebugSnapshot
            {
                CapturedAtUtc = DateTime.UtcNow.ToString("O"),
                CampaignElapsedDays = Campaign.Current != null
                    ? CampaignTime.Now.ToDays
                    : 0d,
                ActivePlayerOrderId = _activePlayerOrderId ?? string.Empty,
                PlayerProgressionSchemaVersion = _playerProgressionSchemaVersion,
                HasInitializedStartingChapters = _hasInitializedStartingChapters,
                BannedOrderIds = _bannedOrderIds.ToList(),
                OrderRankPoints = new Dictionary<string, int>(_orderRankPoints, StringComparer.Ordinal),
                OrderFavor = new Dictionary<string, int>(_orderFavor, StringComparer.Ordinal),
                CelebratedRanks = new Dictionary<string, int>(_celebratedRanks, StringComparer.Ordinal),
                CompletedMemberDutyTypesByOrder = _completedMemberDutyTypesByOrder.ToDictionary(
                    k => k.Key, v => v.Value?.ToList() ?? new List<int>(), StringComparer.Ordinal),
                RequisitionQuotaKnights = new Dictionary<string, int>(_orderRequisitionQuotaKnights, StringComparer.Ordinal),
                RequisitionQuotaBulwarks = new Dictionary<string, int>(_orderRequisitionQuotaBulwarks, StringComparer.Ordinal),
                SeasonQuotaResetDays = ToDayDict(_seasonQuotaResetTime),
                NextHorseTitheDays = ToDayDict(_nextHorseTitheTime),
                NextPrisonerTitheDays = ToDayDict(_nextPrisonerTitheTime),
                NextOrderFavorPaymentDays = ToDayDict(_nextOrderFavorPaymentTime),
                NextRoamingSpawnDays = ToDayDict(_nextRoamingSpawnTime),
                BoardRefreshDaysByOrder = ToDayDict(_boardRefreshTimeByOrder),
                QuestTypeCooldownDays = ToDayDict(_questTypeCooldowns),
                LastChapterTournamentRewardDays = ToDayDict(_lastChapterTournamentRewardTime),
                GrandmasterHeroIds = _orderGrandmasters.ToDictionary(
                    k => k.Key, v => v.Value?.StringId ?? string.Empty, StringComparer.Ordinal),
                OrganizationClanIds = _orderOrganizationClans.ToDictionary(
                    k => k.Key, v => v.Value?.StringId ?? string.Empty, StringComparer.Ordinal),
                RoamingPartiesByOrder = _roamingPartiesByOrder.ToDictionary(
                    k => k.Key, v => v.Value?.ToList() ?? new List<string>(), StringComparer.Ordinal),
                RoamingOrderParties = new Dictionary<string, string>(_roamingOrderParties, StringComparer.Ordinal),
                OrderBattleContexts = new Dictionary<string, string>(_orderBattleContexts, StringComparer.Ordinal),
                PendingErrantPartyOrders = new Dictionary<string, string>(_pendingErrantPartyOrders, StringComparer.Ordinal),
                Chapters = _chapters.ToDictionary(
                    k => k.Key,
                    v => new Commands.ChapterSnapshotEntry
                    {
                        OrderId = v.Value.OrderId ?? string.Empty,
                        ChapterTier = v.Value.ChapterTier,
                        FoundingDateDays = Math.Round(v.Value.FoundingDate.ToDays, 4),
                        PreceptorHeroId = v.Value.PreceptorHero?.StringId,
                        ActivePatrolPartyId = v.Value.ActivePatrolPartyId,
                        NextPatrolSpawnDays = Math.Round(v.Value.NextPatrolSpawnTime.ToDays, 4),
                        IsAwaitingPlayerDecision = v.Value.IsAwaitingPlayerDecision,
                        LastPassiveGarrisonReplenishmentDay = v.Value.LastPassiveGarrisonReplenishmentDay,
                        PatrolState = (int)v.Value.PatrolState,
                        NextPatrolChapterVisitDays = Math.Round(v.Value.NextPatrolChapterVisitTime.ToDays, 4),
                        PatrolBulwarkReplacementProgress = v.Value.PatrolBulwarkReplacementProgress,
                        PatrolKnightReplacementProgress = v.Value.PatrolKnightReplacementProgress,
                        LastPatrolLogisticsDay = v.Value.LastPatrolLogisticsDay,
                        RespondingToPartyId = v.Value.RespondingToPartyId,
                        VolunteerTroopIds = v.Value.VolunteerTroopIds?.ToList() ?? new List<string>()
                    },
                    StringComparer.Ordinal),
                ActiveOrderQuests = _activeOrderQuests.ToDictionary(
                    k => k.Key, v => Commands.QuestSnapshotEntry.From(v.Value), StringComparer.Ordinal),
                QuestBoardOffers = _questBoardOffers.ToDictionary(
                    k => k.Key, v => Commands.QuestSnapshotEntry.From(v.Value), StringComparer.Ordinal)
            };
        }

        internal bool DebugHasActiveQuest(string orderId) => GetActiveOrderQuests(orderId).Count > 0;

        internal int DebugCancelAllActiveOrderQuests()
        {
            var ongoing = Campaign.Current?.QuestManager?.Quests?
                .OfType<KnighthoodOrderQuest>()
                .Where(q => q.IsOngoing)
                .ToList() ?? new List<KnighthoodOrderQuest>();
            foreach (var quest in ongoing)
            {
                quest.CompleteQuestWithCancel();
            }
            return ongoing.Count;
        }

        internal bool DebugCanGrantChapterCard(Clan clan, Settlement settlement) =>
            CanGrantChapterCard(clan, settlement);
#endif

        #endregion
    }
}
