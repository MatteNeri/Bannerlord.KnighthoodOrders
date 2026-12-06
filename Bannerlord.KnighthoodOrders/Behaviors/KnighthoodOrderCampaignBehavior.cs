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
    public partial class KnighthoodOrderCampaignBehavior : CampaignBehaviorBase
    {
        private Dictionary<string, SettlementChapterData> _chapters = new();
        private string _activePlayerOrderId = string.Empty;
        private Dictionary<string, int> _orderRankPoints = new();
        private int _playerProgressionSchemaVersion = 2;
        private Dictionary<string, Hero> _orderGrandmasters = new();
        private Dictionary<string, Clan> _orderOrganizationClans = new();
        private readonly HashSet<string> _grandmasterSuccessionsInProgress = new();
        private readonly Dictionary<string, PendingGrandmasterSuccession> _pendingGrandmasterSuccessions = new();
        private Dictionary<string, List<string>> _roamingPartiesByOrder = new();
        private Dictionary<string, string> _orderBattleContexts = new();
        private Dictionary<string, string> _pendingErrantPartyOrders = new();
        private Dictionary<string, CampaignTime> _nextRoamingSpawnTime = new();
        private Dictionary<string, int> _orderRequisitionQuotaKnights = new();
        private Dictionary<string, int> _orderRequisitionQuotaBulwarks = new();
        private Dictionary<string, CampaignTime> _seasonQuotaResetTime = new();
        private Dictionary<string, int> _celebratedRanks = new();
        private List<string> _bannedOrderIds = new();
        private Dictionary<string, List<int>> _completedMemberDutyTypesByOrder = new();
        private readonly Dictionary<string, OrderQuestData> _pendingQuestOffers = new();
        private Dictionary<string, CampaignTime> _boardRefreshTimeByOrder = new();
        private Dictionary<string, CampaignTime> _questTypeCooldowns = new();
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
        private bool _openCustomOrderArmoryAfterConversation;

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
            CampaignEvents.CompanionRemoved.AddNonSerializedListener(this, OnCompanionRemoved);
            CampaignEvents.HeroRelationChanged.AddNonSerializedListener(this, OnHeroRelationChanged);
            CampaignEvents.ConversationEnded.AddNonSerializedListener(this, OnConversationEnded);
        }

        private void OnCompanionRemoved(Hero companion, RemoveCompanionAction.RemoveCompanionDetail detail)
            => CustomOrderTrainingService.HandleHeroUnavailable(_customOrder, companion);

        private void OnConversationEnded(IEnumerable<CharacterObject> characters)
        {
            if (_openCustomOrderArmoryAfterConversation)
            {
                _openCustomOrderArmoryAfterConversation = false;
                CustomOrderArmoryScreen.Open(this);
                return;
            }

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

            dataStore.SyncData("_activePlayerOrderId", ref _activePlayerOrderId);
            if (_activePlayerOrderId == null) _activePlayerOrderId = string.Empty;
            dataStore.SyncData("_orderRankPoints", ref _orderRankPoints);
            if (_orderRankPoints == null) _orderRankPoints = new Dictionary<string, int>();
            dataStore.SyncData("_playerProgressionSchemaVersion", ref _playerProgressionSchemaVersion);
            if (!dataStore.IsLoading || _playerProgressionSchemaVersion < 2)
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

            dataStore.SyncData("_nextRoamingSpawnTime", ref _nextRoamingSpawnTime);
            if (_nextRoamingSpawnTime == null)
            {
                _nextRoamingSpawnTime = new Dictionary<string, CampaignTime>();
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

            dataStore.SyncData("_questBoardOffers", ref _questBoardOffers);
            if (_questBoardOffers == null)
            {
                _questBoardOffers = new Dictionary<string, OrderQuestData>();
            }

            dataStore.SyncData("_customOrder", ref _customOrder);
        }

        #region Public Chapter Query & Management API

        public IReadOnlyDictionary<string, SettlementChapterData> Chapters => _chapters;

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
            if (order != null && order.IsCustomPlayerOrder && settlement?.OwnerClan != Clan.PlayerClan)
                return false;
            return KnighthoodBuildingManager.CanOrderHaveChapterInSettlement(order, settlement);
        }

        private List<string> GetPlayerCharterRequirementFailures(
            Settlement settlement,
            KnighthoodOrder order,
            out int requiredGold,
            out int requiredInfluence,
            bool bypassChapterCardLimit = false)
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
            if (!bypassChapterCardLimit && !HasChapterCardCapacity(Clan.PlayerClan))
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
            if (IsPlayerCustomOrder(orderId)) return 5;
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

        public bool TryJoinOrder(KnighthoodOrder order, out string reason)
        {
            reason = string.Empty;
            if (order == null) { reason = BkoText.S("bko_join_fail_unavailable", "Order is unavailable."); return false; }
            if (order.IsCustomPlayerOrder) { reason = BkoText.S("bko_cko_already_founder", "You are already the founder of your personal order."); return false; }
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
            CampaignDiagnosticsLogger.Log("membership_joined", new
            {
                order_id = order.Id,
                hero_id = Hero.MainHero?.StringId,
                clan_tier = Clan.PlayerClan?.Tier,
                relation = relation,
                rank = GetPlayerProgressionRank(order.Id),
                rank_points = GetOrderRankPoints(order.Id)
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

        #endregion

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
                CelebratedRanks = new Dictionary<string, int>(_celebratedRanks, StringComparer.Ordinal),
                CompletedMemberDutyTypesByOrder = _completedMemberDutyTypesByOrder.ToDictionary(
                    k => k.Key, v => v.Value?.ToList() ?? new List<int>(), StringComparer.Ordinal),
                RequisitionQuotaKnights = new Dictionary<string, int>(_orderRequisitionQuotaKnights, StringComparer.Ordinal),
                RequisitionQuotaBulwarks = new Dictionary<string, int>(_orderRequisitionQuotaBulwarks, StringComparer.Ordinal),
                SeasonQuotaResetDays = ToDayDict(_seasonQuotaResetTime),
                NextRoamingSpawnDays = ToDayDict(_nextRoamingSpawnTime),
                BoardRefreshDaysByOrder = ToDayDict(_boardRefreshTimeByOrder),
                QuestTypeCooldownDays = ToDayDict(_questTypeCooldowns),
                GrandmasterHeroIds = _orderGrandmasters.ToDictionary(
                    k => k.Key, v => v.Value?.StringId ?? string.Empty, StringComparer.Ordinal),
                OrganizationClanIds = _orderOrganizationClans.ToDictionary(
                    k => k.Key, v => v.Value?.StringId ?? string.Empty, StringComparer.Ordinal),
                RoamingPartiesByOrder = _roamingPartiesByOrder.ToDictionary(
                    k => k.Key, v => v.Value?.ToList() ?? new List<string>(), StringComparer.Ordinal),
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
                ActiveOrderQuests = (Campaign.Current?.QuestManager?.Quests?
                    .OfType<KnighthoodOrderQuest>()
                    .Where(q => q.IsOngoing)
                    .ToDictionary(
                        q => q.StringId,
                        q => Commands.QuestSnapshotEntry.From(q),
                        StringComparer.Ordinal)) ?? new Dictionary<string, Commands.QuestSnapshotEntry>(StringComparer.Ordinal),
                QuestBoardOffers = _questBoardOffers.ToDictionary(
                    k => k.Key, v => Commands.QuestSnapshotEntry.From(v.Value), StringComparer.Ordinal),
                HasCustomOrder = _customOrder != null,
                CustomOrderName = _customOrder?.OrderName ?? string.Empty,
                CustomOrderCultureId = _customOrder?.CultureId ?? string.Empty,
                CustomOrderBannerCode = _customOrder?.BannerCode ?? string.Empty,
                CustomOrderCatalogCount = _customOrder?.Catalog.Count ?? 0,
                CustomOrderPendingCount = _customOrder?.PendingReequips.Count ?? 0,
                CustomOrderSquireSlots = _customOrder != null ? new Dictionary<int, string>(_customOrder.SquireProfile.EquipmentSlots) : new Dictionary<int, string>(),
                CustomOrderKnightSlots = _customOrder != null ? new Dictionary<int, string>(_customOrder.KnightProfile.EquipmentSlots) : new Dictionary<int, string>(),
                CustomOrderDoctrineXp = _customOrder?.DoctrineXp ?? 0,
                CustomOrderSquireLevel = _customOrder?.SquireProfile.Level ?? 0,
                CustomOrderKnightLevel = _customOrder?.KnightProfile.Level ?? 0,
                CustomOrderSquireSkills = _customOrder != null ? new Dictionary<string, int>(_customOrder.SquireProfile.Skills, StringComparer.OrdinalIgnoreCase) : new Dictionary<string, int>(),
                CustomOrderKnightSkills = _customOrder != null ? new Dictionary<string, int>(_customOrder.KnightProfile.Skills, StringComparer.OrdinalIgnoreCase) : new Dictionary<string, int>(),
                CustomOrderActiveTrainingSummary = CustomOrderTrainingService.DescribeActiveTraining(_customOrder),
                CustomOrderIngotStock = _customOrder != null ? new Dictionary<int, int>(_customOrder.IngotStock) : new Dictionary<int, int>(),
                CustomOrderForgedQualities = _customOrder != null
                    ? _customOrder.Catalog.Where(kv => kv.Value != null && kv.Value.QualityTier > 0).ToDictionary(kv => kv.Key, kv => kv.Value.QualityTier, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, int>()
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
    }
}
