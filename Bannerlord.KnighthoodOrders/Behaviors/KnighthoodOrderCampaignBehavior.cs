using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Models;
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
        private readonly Dictionary<string, OrderQuestData> _pendingQuestOffers = new();
        private Dictionary<string, CampaignTime> _boardRefreshTimeByOrder = new();
        private Dictionary<string, CampaignTime> _questTypeCooldowns = new();
        private Dictionary<string, CampaignTime> _lastChapterTournamentRewardTime = new();
        private Dictionary<string, OrderQuestData> _questBoardOffers = new();
        private int _selectedBoardSlot = 0;
        private int _selectedActiveQuestIndex = 0;
        private bool _hasInitializedStartingChapters = false;
        private bool _unsupportedLegacyOrganizationSave;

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
                _playerProgressionSchemaVersion = 1;
            }
            else if (!dataStore.IsLoading)
            {
                _playerProgressionSchemaVersion = 1;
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

            dataStore.SyncData("_celebratedRanks", ref _celebratedRanks);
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

            foreach (var kvp in _chapters)
            {
                if (kvp.Value.TrainingQueue == null)
                {
                    kvp.Value.TrainingQueue = new List<OrderTrainingBatch>();
                }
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

            if (!IsOrderEligibleForChapter(order, settlement)) failures.Add("This order cannot found a chapter in this settlement.");
            if (settlement.OwnerClan != Clan.PlayerClan) failures.Add("Your clan must own this settlement.");
            if (HasChapterOrBuilding(settlement)) failures.Add("This settlement already has a chapter or chapterhouse project.");
            if (!HasChapterCardCapacity(Clan.PlayerClan))
            {
                int current = CountChapterSitesOwnedBy(Clan.PlayerClan);
                int limit = GetChapterCardLimitForClan(Clan.PlayerClan);
                failures.Add($"Your clan has reached its chapter charter limit ({current}/{limit}).");
            }
            if (Clan.PlayerClan.Tier < order.Requirements.MinClanTier)
                failures.Add($"Clan Tier {order.Requirements.MinClanTier}+ required.");
            if (settlement.IsTown && settlement.Town!.Security < order.Requirements.MinSettlementSecurity)
                failures.Add($"Security {order.Requirements.MinSettlementSecurity:0}+ required.");

            int currentRelation = GetOrderRelation(order);
            int requiredRelation = order.Requirements.MinRelation;
            if (currentRelation < requiredRelation)
                failures.Add($"Relation {currentRelation}/{requiredRelation} with the order required.");
            if (Hero.MainHero == null || Hero.MainHero.Gold < requiredGold)
                failures.Add($"{requiredGold} Gold required.");
            if (Clan.PlayerClan.Influence < requiredInfluence)
                failures.Add($"{requiredInfluence} Influence required.");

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
            return GetProgressionRankForPoints(GetOrderRankPoints(orderId));
        }

        private int GetProgressionRankForPoints(int points)
        {
            var definitions = KnighthoodOrderManager.Instance.Progression;
            if (definitions.Count != 10) return 0;
            int rank = 1;
            foreach (var definition in definitions.Values.OrderBy(value => value.Rank))
            {
                if (points < definition.RankPointsRequired) break;
                rank = definition.Rank;
            }
            return rank;
        }

        public int GetOrderFavorCap(string orderId)
        {
            int rank = GetPlayerProgressionRank(orderId);
            return KnighthoodOrderManager.Instance.Progression.TryGetValue(rank, out var definition)
                ? definition.FavorCap
                : 0;
        }

        public void AddRankPoints(string orderId, int amount)
        {
            if (!IsMember(orderId) || amount <= 0) return;
            int currentPoints = GetOrderRankPoints(orderId);
            int newPoints = (int)Math.Min(int.MaxValue, (long)currentPoints + amount);
            int currentRank = GetProgressionRankForPoints(currentPoints);
            int newRank = GetProgressionRankForPoints(newPoints);
            if (newRank > currentRank)
            {
                // Settle an already-due payment against the old rank before promotion.
                ProcessWeeklyOrderFavorPayment(orderId, currentRank);
            }
            _orderRankPoints[orderId] = newPoints;
        }

        public FavorAwardResult AwardFavor(string orderId, int requested)
        {
            if (!IsMember(orderId) || requested <= 0) return new FavorAwardResult(requested, 0, Math.Max(0, requested));
            int cap = GetOrderFavorCap(orderId);
            int before = Math.Min(cap, GetOrderFavor(orderId));
            int after = Math.Min(cap, before + requested);
            _orderFavor[orderId] = after;
            int awarded = after - before;
            return new FavorAwardResult(requested, awarded, requested - awarded);
        }

        public bool TrySpendFavor(string orderId, int amount)
        {
            if (!IsMember(orderId) || amount < 0) return false;
            int current = GetOrderFavor(orderId);
            if (current < amount) return false;
            _orderFavor[orderId] = current - amount;
            return true;
        }

        public bool TryJoinOrder(KnighthoodOrder order, out string reason)
        {
            reason = string.Empty;
            if (order == null) { reason = "Order is unavailable."; return false; }
            if (KnighthoodOrderManager.Instance.Progression.Count != 10)
            { reason = "Order progression configuration is unavailable."; return false; }
            if (!string.IsNullOrEmpty(_activePlayerOrderId)) { reason = "You already belong to an order."; return false; }
            if (Clan.PlayerClan == null || Clan.PlayerClan.Tier < order.MembershipRequirements.MinClanTier)
            { reason = $"Clan Tier {order.MembershipRequirements.MinClanTier}+ required."; return false; }
            int relation = GetOrderRelation(order);
            if (relation < order.MembershipRequirements.MinRelation)
            { reason = $"Relation {relation}/{order.MembershipRequirements.MinRelation} with the order required."; return false; }

            _activePlayerOrderId = order.Id;
            _orderRankPoints[order.Id] = 0;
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
            reason = "Joined.";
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

        public void SetPlayerRank(string orderId, OrderRank rank)
        {
            if (string.IsNullOrWhiteSpace(orderId)) return;
            int targetProgressionRank = rank switch
            {
                OrderRank.Outsider => 0,
                OrderRank.LayBrother => 2,
                OrderRank.KnightBrother => 4,
                OrderRank.Commander => 8,
                OrderRank.Grandmaster => 10,
                _ => 0
            };
            if (targetProgressionRank == 0)
            {
                if (IsMember(orderId)) _activePlayerOrderId = string.Empty;
                _orderRankPoints[orderId] = 0;
                return;
            }

            _activePlayerOrderId = orderId;
            var progression = KnighthoodOrderManager.Instance.Progression;
            _orderRankPoints[orderId] = progression.TryGetValue(targetProgressionRank, out var definition)
                ? definition.RankPointsRequired
                : 0;
            _orderFavor[orderId] = Math.Min(GetOrderFavor(orderId), GetOrderFavorCap(orderId));
        }

        public void ResetCelebratedRank(string orderId)
        {
            if (_celebratedRanks.ContainsKey(orderId))
            {
                _celebratedRanks[orderId] = 0;
            }
        }

        public void ResetTitheCooldowns(string orderId)
        {
            _nextHorseTitheTime[orderId] = CampaignTime.Zero;
            _nextPrisonerTitheTime[orderId] = CampaignTime.Zero;
            _orderRequisitionQuotaKnights[orderId] = 0;
            _orderRequisitionQuotaBulwarks[orderId] = 0;
            _seasonQuotaResetTime[orderId] = CampaignTime.Zero;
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
                if (fullName.ToString() == victim.Name.ToString())
                {
                    fullName = new TextObject("{=bko_grandmaster_successor_name}{FIRST_NAME} the Successor");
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

        public string TestGrandmasterDeath(KnighthoodOrder order, string mode)
        {
            Hero? grandmaster = GetRegisteredGrandmaster(order);
            Clan? organization = GetOrderOrganizationClan(order);
            if (Campaign.Current == null) return "FAIL: no active campaign";
            if (mode != "old_age" && mode != "remove") return "FAIL: mode must be old_age or remove";
            if (grandmaster == null || organization == null || grandmaster.Clan != organization || organization.Leader != grandmaster)
                return "FAIL: the exact Order does not have a registered organization Grandmaster";
            if (grandmaster == Hero.MainHero || organization.IsEliminated ||
                _grandmasterSuccessionsInProgress.Contains(order.Id))
                return "FAIL: target is protected or succession is already in progress";

            var detail = mode == "old_age"
                ? KillCharacterAction.KillCharacterActionDetail.DiedOfOldAge
                : KillCharacterAction.KillCharacterActionDetail.Lost;
            if (mode == "old_age" && !grandmaster.CanDie(detail))
                return "NO_ACTION: old-age death is disabled for this campaign";

            if (mode == "remove") KillCharacterAction.ApplyByRemove(grandmaster, showNotification: false, isForced: true);
            else KillCharacterAction.ApplyByOldAge(grandmaster, showNotification: false);

            Hero? successor = GetRegisteredGrandmaster(order);
            bool passed = !grandmaster.IsAlive && successor != null && successor != grandmaster &&
                successor.IsAlive && organization.Leader == successor && !organization.IsEliminated;
            return passed
                ? $"PASS: {grandmaster.Name} was replaced by {successor!.Name} in {organization.StringId}."
                : "FAIL: the death action did not complete a valid Grandmaster succession. Check the diagnostics log.";
        }

        public string GetOrganizationInfo(KnighthoodOrder order)
        {
            Clan? clan = GetOrderOrganizationClan(order);
            Hero? grandmaster = GetRegisteredGrandmaster(order);
            var sb = new StringBuilder();
            sb.AppendLine($"Organization: {order.Id} ({order.Name})");
            sb.AppendLine($"Clan: {(clan == null ? "<not registered>" : $"{clan.Name} [{clan.StringId}]")}");
            sb.AppendLine($"Grandmaster: {(grandmaster == null ? "<not registered>" : $"{grandmaster.Name} [{grandmaster.StringId}]")}");
            if (clan != null)
            {
                sb.AppendLine($"Clan leader: {clan.Leader?.Name.ToString() ?? "<none>"}");
                sb.AppendLine($"Kingdom: {clan.Kingdom?.Name.ToString() ?? "<independent>"}; rebel={clan.IsRebelClan}; bandit={clan.IsBanditFaction}; outlaw={clan.IsOutlaw}");
            }
            sb.AppendLine($"Player relation: {(grandmaster != null && Hero.MainHero != null ? CharacterRelationManager.GetHeroRelation(Hero.MainHero, grandmaster).ToString() : "unavailable")}");

            if (_roamingPartiesByOrder.TryGetValue(order.Id, out List<string>? partyIds))
            {
                foreach (string partyId in partyIds)
                {
                    MobileParty? party = Campaign.Current?.CampaignObjectManager.Find<MobileParty>(partyId);
                    sb.AppendLine($"Errant: {party?.Name.ToString() ?? partyId}; active={party?.IsActive.ToString() ?? "unknown"}; clan={party?.ActualClan?.StringId ?? "<none>"}; owner={party?.Owner?.StringId ?? "<none>"}; leader={party?.LeaderHero?.Name.ToString() ?? "<none>"}; roster={party?.MemberRoster.TotalManCount.ToString() ?? "unknown"}; home={party?.HomeSettlement?.Name.ToString() ?? "<none>"}; current={party?.CurrentSettlement?.Name.ToString() ?? "map"}; target={party?.TargetSettlement?.Name.ToString() ?? "<none>"}; position={party?.GetPosition2D.ToString() ?? "unknown"}");
                }
            }

            return sb.ToString().TrimEnd();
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

            Settlement? culturalSettlement = Settlement.All.FirstOrDefault(s => s.IsTown && s.Culture?.StringId == order.CultureId)
                                          ?? Settlement.All.FirstOrDefault(s => s.IsCastle && s.Culture?.StringId == order.CultureId);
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
                "order_steel_lily" => "Grandmaster Geoffroi de Valmont",
                "order_ebon_falcon" => "Grandmaster Roland the Ironwing",
                "order_iron_rose" => "Grandmistress Eleanor of the Thorn",
                "order_verdant_oak" => "Grandmaster Kaelen Oakshield",
                "order_silver_wolf" => "Grandmaster Torvald Frostfang",
                "order_solar_eagle" => "Grandmaster Julianos Aetios",
                "order_gilded_lance" => "Grandmaster Cassian the Invictus",
                "order_desert_scorpion" => "Grandmaster Tariq al-Dahab",
                "order_dune_wind" => "Grandmaster Malik al-Rih",
                "order_steppe_drake" => "Grandmaster Bayan the Dragon",
                "order_crimson_horde" => "Grandmaster Temur the Unbroken",
                "order_sea_drake" => "Grandmaster Harald Sea-Reaver",
                "order_storm_raven" => "Grandmaster Bjorn Iron-Crow",
                _ => $"Grandmaster of the {order.Name}"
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
            Hero? grandmaster = GetRegisteredGrandmaster(order);
            return order != null && grandmaster != null && grandmaster.IsAlive && GetOrderRelation(order) >= 0;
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
                $"[Knighthood Orders] You confirmed the Charter of {order.Name} in {settlement.Name}! Gained +15 Relation.",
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

            AddOrderFavor(order.Id, -40);
            ChangeOrderRelation(order, -30);
            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] You expelled the Chapter of {order.Name} from {settlement.Name}{(seizeGold ? " and seized 10,000 denars from their treasury" : "")}. (-40 Favor, -30 Relation)",
                Color.FromUint(0xFFFF5555)));

            return true;
        }

        public bool SimulateSiegeFall(Settlement settlement, SiegeAftermathAction.SiegeAftermath aftermath, Clan capturerClan)
        {
            var data = GetChapterData(settlement);
            var order = GetChapterOrder(settlement);
            if (data == null || order == null) return false;

            if (capturerClan == Clan.PlayerClan)
            {
                data.IsAwaitingPlayerDecision = true;
            }

            MobileParty? attackerParty = capturerClan?.Leader?.PartyBelongedTo ?? MobileParty.MainParty;
            OnSiegeAftermathApplied(attackerParty, settlement, aftermath, settlement.OwnerClan ?? Clan.PlayerClan, new Dictionary<MobileParty, float>());
            return true;
        }

        public MobileParty? ForceSpawnChapterPatrol(Settlement settlement, KnighthoodOrder order)
        {
            if (settlement == null || order == null) return null;
            var data = GetChapterData(settlement);
            if (data == null)
            {
                data = new SettlementChapterData(order.Id, 3);
                _chapters[settlement.StringId] = data;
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
            int rewardFavor = questType switch
            {
                OrderQuestType.PurgeOutlawHost => 25,
                OrderQuestType.DeliverMessage => 15,
                OrderQuestType.ClearHideout => 30,
                OrderQuestType.ArmoryDelivery => 25,
                OrderQuestType.TournamentChampion => 30,
                OrderQuestType.RivalTrialOfHonor => 40,
                OrderQuestType.HuntOathbreaker => 35,
                _ => 25
            };
            int rewardGold = questType switch
            {
                OrderQuestType.PurgeOutlawHost => 2000,
                OrderQuestType.DeliverMessage => 1200,
                OrderQuestType.ClearHideout => 2500,
                OrderQuestType.ArmoryDelivery => 1800,
                OrderQuestType.TournamentChampion => 2500,
                OrderQuestType.RivalTrialOfHonor => 3500,
                OrderQuestType.HuntOathbreaker => 3000,
                _ => 2000
            };
            string title = questType switch
            {
                OrderQuestType.PurgeOutlawHost => "Purge the Deserter Host",
                OrderQuestType.DeliverMessage => "Deliver Urgent Dispatch",
                OrderQuestType.ClearHideout => "Clear Infested Lair",
                OrderQuestType.ArmoryDelivery => "Replenish the Chapter Armory",
                OrderQuestType.TournamentChampion => "Tournament Champion",
                OrderQuestType.RivalTrialOfHonor => "Chivalric Trial of Honor",
                OrderQuestType.HuntOathbreaker => "Hunt the Oathbreaker Host",
                _ => "Chivalric Oath"
            };
            string desc = questType switch
            {
                OrderQuestType.PurgeOutlawHost => $"Track down and destroy the deserter host near {settlement.Name}.",
                OrderQuestType.DeliverMessage => $"Deliver an urgent dispatch from {settlement.Name}.",
                OrderQuestType.ClearHideout => $"Cleanse a nearby bandit hideout threatening {settlement.Name}.",
                OrderQuestType.ArmoryDelivery => $"Procure and deliver 6 Tier 3+ arms and armor pieces for {order.Name}.",
                OrderQuestType.TournamentChampion => $"Win a grand tournament to honor {order.Name}.",
                OrderQuestType.RivalTrialOfHonor => $"Defeat the rival vanguard host near {settlement.Name} on the field of honor.",
                OrderQuestType.HuntOathbreaker => $"Hunt down the renegade oathbreakers near {settlement.Name}.",
                _ => "Serve the Order."
            };

            Settlement? targetSettlement = null;
            Settlement? targetHideout = null;
            int targetItemCount = 0;
            OrderRank requiredRank = OrderRank.Outsider;

            if (questType == OrderQuestType.DeliverMessage || questType == OrderQuestType.TournamentChampion)
            {
                targetSettlement = Town.AllTowns.FirstOrDefault(t => t.Settlement != settlement)?.Settlement ?? settlement;
                if (questType == OrderQuestType.TournamentChampion) requiredRank = OrderRank.KnightBrother;
            }
            else if (questType == OrderQuestType.ClearHideout)
            {
                targetHideout = Settlement.All.FirstOrDefault(s => s.IsHideout);
                requiredRank = OrderRank.LayBrother;
            }
            else if (questType == OrderQuestType.ArmoryDelivery)
            {
                targetItemCount = 6;
                requiredRank = OrderRank.LayBrother;
            }
            else if (questType == OrderQuestType.RivalTrialOfHonor || questType == OrderQuestType.HuntOathbreaker)
            {
                requiredRank = OrderRank.KnightBrother;
            }

            var quest = new KnighthoodOrderQuest(
                questId,
                questGiver,
                CampaignTime.DaysFromNow(14f),
                rewardGold,
                order.Id,
                settlement,
                questType,
                rewardFavor,
                title,
                desc,
                targetSettlement: targetSettlement,
                targetHideout: targetHideout,
                targetItemCount: targetItemCount,
                requiredRank: requiredRank
            );

            quest.StartQuest();
            return quest;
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
                        $"[Knighthood Orders] Chivalric orders have established chapters across the capitals of Calradia.",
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
                        $"[Knighthood Orders] The Chapterhouse of {order.Name} in {settlement.Name} has completed construction (Tier 1)! The Chapter is now officially active.",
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
                    InformationManager.DisplayMessage(new InformationMessage(
                        $"[Knighthood Orders] The Chapterhouse of {order.Name} in {settlement.Name} has been upgraded to Tier {newTier}.",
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
                data.IsAwaitingPlayerDecision = true;

                InformationManager.DisplayMessage(new InformationMessage(
                    $"[Knighthood Orders] {settlement.Name} has been captured! The Preceptor of {order.Name} requests an urgent audience in the keep to decide the Chapter's fate.",
                    Color.FromUint(0xFFFFCC00)));
            }
            else
            {
                if (oldOwner != null && oldOwner.Clan == Clan.PlayerClan)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        $"[Knighthood Orders] {settlement.Name} has fallen to the enemy! Your patronized Chapter of {order.Name} is now under enemy rule.",
                        Color.FromUint(0xFFFF5555)));
                }

                // Se la fazione conquistatrice IA non tollera il capitolo per cultura diversa, 25% di espulsione
                if (newOwner?.Culture != null && settlement.Culture != null && newOwner.Culture != settlement.Culture)
                {
                    if (MBRandom.RandomFloat < 0.25f)
                    {
                        RemoveChapter(settlement);
                        InformationManager.DisplayMessage(new InformationMessage(
                            $"[Knighthood Orders] The conqueror of {settlement.Name} has expelled the Chapter of {order.Name} from the realm.",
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
                            $"[Knighthood Orders] The Chapterhouse of {order.Name} in {settlement.Name} was utterly destroyed during the devastation! The surviving knights ride into exile.",
                            Color.FromUint(0xFFFF4444)));

                        if (isPlayerAttacker)
                        {
                            AddOrderFavor(order.Id, -50);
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
                            $"[Knighthood Orders] The Chapterhouse of {order.Name} in {settlement.Name} was heavily damaged and sacked! Downgraded to Tier {data.ChapterTier}.",
                            Color.FromUint(0xFFFF8844)));

                        if (isPlayerAttacker)
                        {
                            AddOrderFavor(order.Id, -25);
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
                            $"[Knighthood Orders] The Chapterhouse of {order.Name} in {settlement.Name} was looted during the sack! Downgraded to Tier 2.",
                            Color.FromUint(0xFFFFAA44)));

                        if (isPlayerAttacker)
                        {
                            AddOrderFavor(order.Id, -15);
                            ChangeOrderRelation(order, -12);
                        }
                    }
                    else
                    {
                        InformationManager.DisplayMessage(new InformationMessage(
                            $"[Knighthood Orders] The Chapterhouse armory of {order.Name} in {settlement.Name} was plundered during the sack.",
                            Color.FromUint(0xFFFFAA44)));

                        if (isPlayerAttacker)
                        {
                            AddOrderFavor(order.Id, -10);
                            ChangeOrderRelation(order, -8);
                        }
                    }
                    break;
                }

                case SiegeAftermathAction.SiegeAftermath.ShowMercy:
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        $"[Knighthood Orders] The conquerors showed mercy. The Chapterhouse of {order.Name} in {settlement.Name} was spared from destruction.",
                        Color.FromUint(0xFF33CC33)));

                    if (isPlayerAttacker)
                    {
                        ChangeOrderRelation(order, 10);
                    }
                    break;
                }
            }
        }

        private void OnMapEventStarted(MapEvent mapEvent, PartyBase attackerParty, PartyBase defenderParty)
        {
            if (mapEvent == null || string.IsNullOrEmpty(mapEvent.StringId)) return;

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
            _orderBattleContexts[mapEvent.StringId] = string.Join("\u001f",
                attackerOrder.Id, defenderOrder.Id, attackerPartyId, defenderPartyId);
            CampaignDiagnosticsLogger.Log("order_battle_origin", new
            {
                battle_id = mapEvent.StringId,
                attacker_order_id = attackerOrder.Id,
                defender_order_id = defenderOrder.Id,
                attacker_party_id = attackerPartyId,
                defender_party_id = defenderPartyId,
                eligible = true
            });
        }

        private void OnPlayerBattleEnd(MapEvent mapEvent)
        {
            if (mapEvent == null || Hero.MainHero == null || string.IsNullOrEmpty(mapEvent.StringId)) return;
            if (!_orderBattleContexts.TryGetValue(mapEvent.StringId, out string? context)) return;

            // Consume before changing relations so repeated callbacks cannot duplicate rewards.
            _orderBattleContexts.Remove(mapEvent.StringId);
            string[] fields = context.Split('\u001f');
            if (fields.Length != 4 ||
                (mapEvent.PlayerSide != BattleSideEnum.Attacker && mapEvent.PlayerSide != BattleSideEnum.Defender))
            {
                CampaignDiagnosticsLogger.Log("order_battle_relation_skipped", new
                {
                    battle_id = mapEvent.StringId,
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
                    battle_id = mapEvent.StringId,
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
                    battle_id = mapEvent.StringId,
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
                battle_id = mapEvent.StringId,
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
                $"[Knighthood Orders] Your intervention aided {helpedOrder.Name} (+3 relation) and opposed {opposedOrder.Name} (-3 relation).",
                Color.FromUint(0xFFFFD700)));
        }

        private void OnMapEventEnded(MapEvent mapEvent)
        {
            if (mapEvent == null || string.IsNullOrEmpty(mapEvent.StringId)) return;
            _orderBattleContexts.Remove(mapEvent.StringId);
        }

        public bool CanPlayerChooseOrderBattleSide(MapEvent mapEvent, BattleSideEnum side)
        {
            if (mapEvent == null || mapEvent.IsFinalized ||
                (side != BattleSideEnum.Attacker && side != BattleSideEnum.Defender) ||
                !_orderBattleContexts.TryGetValue(mapEvent.StringId, out string? context))
            {
                return false;
            }

            string[] fields = context.Split('\u001f');
            if (fields.Length != 4) return false;

            MapEventParty? originAttacker = mapEvent.AttackerSide.Parties.FirstOrDefault(party =>
                party.Party?.MobileParty?.StringId == fields[2]);
            MapEventParty? originDefender = mapEvent.DefenderSide.Parties.FirstOrDefault(party =>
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
                mapEvent.AttackerSide.Parties.Any(party => !party.Party.IsActive || party.Party.MapFaction != attackerFaction) ||
                mapEvent.DefenderSide.Parties.Any(party => !party.Party.IsActive || party.Party.MapFaction != defenderFaction))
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
                    $"[Knighthood Orders] The Chapter of {order.Name} distributes emergency provisions and inspires defenders on the walls!",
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

        public OrderRank GetPlayerOrderRank(string orderId)
        {
            int rank = GetPlayerProgressionRank(orderId);
            if (rank == 0) return OrderRank.Outsider;
            if (rank <= 3) return OrderRank.LayBrother;
            if (rank <= 7) return OrderRank.KnightBrother;
            // Player rank 10 is not the order's institutional Grandmaster.
            return OrderRank.Commander;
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

        public static int GetMinFavorForRank(OrderRank rank)
        {
            return rank switch
            {
                OrderRank.Outsider => 0,
                OrderRank.LayBrother => 50,
                OrderRank.KnightBrother => 150,
                OrderRank.Commander => 300,
                OrderRank.Grandmaster => 500,
                _ => 0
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

        public int GetMaxActiveQuestsForRank(OrderRank rank)
        {
            return rank switch
            {
                OrderRank.Outsider => 1,
                OrderRank.LayBrother => 1,
                OrderRank.KnightBrother => 2,
                OrderRank.Commander => 3,
                OrderRank.Grandmaster => 3,
                _ => 1
            };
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

        public OrderQuestData? GetBoardOffer(string orderId, int slotIndex)
        {
            string key = $"{orderId}_{slotIndex}";
            return _questBoardOffers.TryGetValue(key, out var offer) ? offer : null;
        }

        public List<OrderQuestData> GetOrCreateChapterQuestBoard(KnighthoodOrder order, Settlement settlement)
        {
            bool needRefresh = false;
            if (!_boardRefreshTimeByOrder.TryGetValue(order.Id, out var refreshTime) || refreshTime.IsPast)
            {
                needRefresh = true;
            }

            for (int i = 0; i < 3; i++)
            {
                string slotKey = $"{order.Id}_{i}";
                if (!_questBoardOffers.TryGetValue(slotKey, out var offer) || offer == null || offer.IsExpired)
                {
                    needRefresh = true;
                    break;
                }
            }

            if (needRefresh)
            {
                RefreshChapterQuestBoard(order, settlement);
            }

            var result = new List<OrderQuestData>();
            for (int i = 0; i < 3; i++)
            {
                string slotKey = $"{order.Id}_{i}";
                if (_questBoardOffers.TryGetValue(slotKey, out var offer) && offer != null)
                {
                    result.Add(offer);
                }
            }
            return result;
        }

        public void RefreshChapterQuestBoard(KnighthoodOrder order, Settlement settlement)
        {
            var allTypes = new List<OrderQuestType>
            {
                OrderQuestType.PurgeOutlawHost,
                OrderQuestType.DeliverMessage,
                OrderQuestType.ClearHideout,
                OrderQuestType.ArmoryDelivery,
                OrderQuestType.TournamentChampion,
                OrderQuestType.RivalTrialOfHonor,
                OrderQuestType.HuntOathbreaker
            };

            var availableTypes = allTypes.Where(t => !IsQuestTypeOnCooldown(order.Id, t)).ToList();
            if (availableTypes.Count < 3)
            {
                foreach (var t in allTypes)
                {
                    if (!availableTypes.Contains(t)) availableTypes.Add(t);
                    if (availableTypes.Count >= 3) break;
                }
            }

            var shuffled = availableTypes.OrderBy(_ => MBRandom.RandomFloat).ToList();
            for (int i = 0; i < 3; i++)
            {
                var type = shuffled[i % shuffled.Count];
                var offer = CreateQuestDataForType(type, order, settlement);
                _questBoardOffers[$"{order.Id}_{i}"] = offer;
            }

            _boardRefreshTimeByOrder[order.Id] = CampaignTime.DaysFromNow(7f);
        }

        public void GenerateReplacementQuestSlot(KnighthoodOrder order, Settlement settlement, int slotIndex)
        {
            var allTypes = new List<OrderQuestType>
            {
                OrderQuestType.PurgeOutlawHost,
                OrderQuestType.DeliverMessage,
                OrderQuestType.ClearHideout,
                OrderQuestType.ArmoryDelivery,
                OrderQuestType.TournamentChampion,
                OrderQuestType.RivalTrialOfHonor,
                OrderQuestType.HuntOathbreaker
            };

            var currentTypes = new HashSet<OrderQuestType>();
            for (int i = 0; i < 3; i++)
            {
                if (i != slotIndex && _questBoardOffers.TryGetValue($"{order.Id}_{i}", out var existing) && existing != null)
                {
                    currentTypes.Add(existing.QuestType);
                }
            }

            var pool = allTypes.Where(t => !currentTypes.Contains(t) && !IsQuestTypeOnCooldown(order.Id, t)).ToList();
            if (pool.Count == 0)
            {
                pool = allTypes.Where(t => !currentTypes.Contains(t)).ToList();
            }
            if (pool.Count == 0)
            {
                pool = allTypes;
            }

            var selectedType = pool[MBRandom.RandomInt(pool.Count)];
            var newOffer = CreateQuestDataForType(selectedType, order, settlement);
            _questBoardOffers[$"{order.Id}_{slotIndex}"] = newOffer;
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
                        rewardFavor: 25,
                        rewardGold: 2000,
                        title: "Purge the Deserter Host",
                        description: $"A violent company of deserters is plundering supplies and terrorizing peasants near {settlement.Name}. Track them down and destroy them.",
                        requiredRank: OrderRank.Outsider,
                        rewardRankPoints: 40
                    );

                case OrderQuestType.DeliverMessage:
                    var targetTown = Town.AllTowns
                        .Where(t => t.Settlement != settlement && t.Settlement.GetPosition2D.Distance(settlement.GetPosition2D) > 100f)
                        .Select(t => t.Settlement)
                        .OrderBy(_ => MBRandom.RandomFloat)
                        .FirstOrDefault()
                        ?? Town.AllTowns.FirstOrDefault(t => t.Settlement != settlement)?.Settlement
                        ?? settlement;

                    return new OrderQuestData(
                        OrderQuestType.DeliverMessage,
                        order.Id,
                        settlement.StringId,
                        CampaignTime.DaysFromNow(14f),
                        rewardFavor: 8,
                        rewardGold: 1200,
                        title: $"Deliver Urgent Dispatch to {targetTown.Name}",
                        description: $"The Preceptor requires an urgent message delivered to our brethren and contacts in {targetTown.Name}. Ride swiftly to ensure safe passage.",
                        requiredRank: OrderRank.Outsider,
                        targetSettlementId: targetTown.StringId,
                        rewardRankPoints: 15
                    );

                case OrderQuestType.ClearHideout:
                    var hideoutSettlement = Settlement.All
                        .Where(s => s.IsHideout && s.Hideout != null && s.Hideout.IsInfested)
                        .OrderBy(s => s.GetPosition2D.DistanceSquared(settlement.GetPosition2D))
                        .FirstOrDefault()
                        ?? Settlement.All.Where(s => s.IsHideout).OrderBy(s => s.GetPosition2D.DistanceSquared(settlement.GetPosition2D)).FirstOrDefault();
                    string hideoutName = hideoutSettlement?.Name?.ToString() ?? "Nearby Hideout";

                    return new OrderQuestData(
                        OrderQuestType.ClearHideout,
                        order.Id,
                        settlement.StringId,
                        CampaignTime.DaysFromNow(14f),
                        rewardFavor: 25,
                        rewardGold: 2500,
                        title: $"Clear Infested Lair at {hideoutName}",
                        description: $"Bandits harboring near {settlement.Name} strike at order convoys from their hidden lair at {hideoutName}. Infiltrate and cleanse the hideout.",
                        requiredRank: OrderRank.LayBrother,
                        targetHideoutId: hideoutSettlement?.StringId,
                        rewardRankPoints: 40
                    );

                case OrderQuestType.ArmoryDelivery:
                    return new OrderQuestData(
                        OrderQuestType.ArmoryDelivery,
                        order.Id,
                        settlement.StringId,
                        CampaignTime.DaysFromNow(14f),
                        rewardFavor: 8,
                        rewardGold: 1800,
                        title: "Replenish the Chapter Armory",
                        description: $"The chapter armory is depleted after recent campaigns. Procure and deliver 6 weapons or armor pieces of Tier 3 or higher to the Preceptor.",
                        requiredRank: OrderRank.LayBrother,
                        targetItemCount: 6,
                        rewardRankPoints: 15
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
                        rewardFavor: 15,
                        rewardGold: 2500,
                        title: $"Tournament Champion of {tournamentTown.Name}",
                        description: $"Travel to {tournamentTown.Name}, enter the grand tournament, and claim victory to glorify the martial prestige of {order.Name} across Calradia.",
                        requiredRank: OrderRank.KnightBrother,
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
                    string rivalName = rivalOrder?.Name?.ToString() ?? "Rival Order";

                    return new OrderQuestData(
                        OrderQuestType.RivalTrialOfHonor,
                        order.Id,
                        settlement.StringId,
                        CampaignTime.DaysFromNow(14f),
                        rewardFavor: 25,
                        rewardGold: 3500,
                        title: $"Trial of Honor: {rivalName}",
                        description: $"A vanguard company of our rivals, the {rivalName}, is staging an armed foray near {settlement.Name}. Defeat them on the field of honor.",
                        requiredRank: OrderRank.KnightBrother,
                        rewardRankPoints: 40
                    );

                case OrderQuestType.HuntOathbreaker:
                default:
                    return new OrderQuestData(
                        OrderQuestType.HuntOathbreaker,
                        order.Id,
                        settlement.StringId,
                        CampaignTime.DaysFromNow(14f),
                        rewardFavor: 35,
                        rewardGold: 3000,
                        title: "Hunt the Oathbreaker Host",
                        description: $"A disgraced company of renegades wearing {order.Name} insignia has broken their vows near {settlement.Name}. Hunt them down and cleanse the order's honor.",
                        requiredRank: OrderRank.KnightBrother,
                        rewardRankPoints: 40
                    );
            }
        }

        public bool AcceptBoardQuest(KnighthoodOrder order, Settlement settlement, int slotIndex)
        {
            if (order == null || settlement == null || slotIndex < 0 || slotIndex >= 3 ||
                !CanAccessChapterServices(order) || GetChapterOrder(settlement)?.Id != order.Id)
            {
                return false;
            }

            var offer = GetBoardOffer(order.Id, slotIndex);
            if (offer == null || offer.IsExpired || offer.OrderId != order.Id ||
                offer.SettlementId != settlement.StringId || IsQuestTypeOnCooldown(order.Id, offer.QuestType))
            {
                return false;
            }

            if (offer.RewardRankPoints <= 0)
            {
                // Refresh persisted offers created before quest rank rewards were added.
                GenerateReplacementQuestSlot(order, settlement, slotIndex);
                return false;
            }

            if ((offer.QuestType == OrderQuestType.DeliverMessage || offer.QuestType == OrderQuestType.TournamentChampion) &&
                (string.IsNullOrEmpty(offer.TargetSettlementId) || Settlement.Find(offer.TargetSettlementId) == null))
            {
                return false;
            }

            if (offer.QuestType == OrderQuestType.ClearHideout &&
                (string.IsNullOrEmpty(offer.TargetHideoutId) || Settlement.Find(offer.TargetHideoutId)?.IsHideout != true))
            {
                return false;
            }

            var playerRank = GetPlayerOrderRank(order.Id);
            if (playerRank < offer.RequiredRank)
            {
                return false;
            }

            int maxActive = GetMaxActiveQuestsForRank(playerRank);
            var activeQuests = GetActiveOrderQuests(order.Id);
            if (activeQuests.Count >= maxActive)
            {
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

            GenerateReplacementQuestSlot(order, settlement, slotIndex);

            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] Accepted Quest: '{quest.Title}' from {order.Name}!",
                Color.FromUint(0xFF33CC33)));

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

            // Recruit on the campaign week's first day, at most once per chapter and campaign day.
            int currentCampaignDay = (int)CampaignTime.Now.ToDays;
            if (CampaignTime.Now.GetDayOfWeek == 0 && data.LastPassiveGarrisonReplenishmentDay != currentCampaignDay)
            {
                ProcessPassiveGarrisonReplenishment(settlement, data, order);
                data.LastPassiveGarrisonReplenishmentDay = currentCampaignDay;
            }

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
                    $"[Knighthood Orders] The Chapter of {order.Name} in {settlement.Name} has completed recruitment of new garrison defenders.",
                    Color.FromUint(0xFF33CC33)));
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
            AddOrderArmorySubmenu(starter);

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
                    if (HasChapterOrBuilding(settlement))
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

                    int currentCards = CountChapterSitesOwnedBy(Clan.PlayerClan);
                    int cardLimit = GetChapterCardLimitForClan(Clan.PlayerClan);
                    if (!HasChapterCardCapacity(Clan.PlayerClan))
                    {
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject($"Your clan has reached its chapter charter limit ({currentCards}/{cardLimit}).");
                        return true;
                    }

                    args.IsEnabled = true;
                    args.Tooltip = new TextObject($"Grant an order charter. Your clan currently has {currentCards}/{cardLimit} chapter sites.");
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
                "{=bko_chapter_building_progress}Knighthood Order: Chapterhouse under construction ({BKO_PROGRESS}%)",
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
                                args.Tooltip = new TextObject($"The Chapterhouse is under construction ({progress}%). Manage masons in Settlement Management.");
                            }
                            else
                            {
                                string ownerName = settlement.OwnerClan?.Name?.ToString() ?? "the ruling clan";
                                args.Tooltip = new TextObject($"The Chapterhouse is under construction ({progress}%) by order of {ownerName}.");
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
                    string orderName = order?.Name.ToString() ?? "Order";
                    int tier = data.ChapterTier;

                    if (data.IsAwaitingPlayerDecision)
                    {
                        MBTextManager.SetTextVariable("BKO_ORDER_MENU_TEXT", $"Knighthood Order: Chapterhouse of {orderName} [Audience Requested!]");
                    }
                    else if (isPlayerOwned)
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

                        if (!IsOrderEligibleForChapter(capturedOrder, settlement))
                        {
                            return false;
                        }

                        var failures = GetPlayerCharterRequirementFailures(settlement, capturedOrder, out int reqGold, out int reqInf);

                        MBTextManager.SetTextVariable("ORDER_NAME", capturedOrder.Name);
                        MBTextManager.SetTextVariable("COST_GOLD", reqGold);
                        MBTextManager.SetTextVariable("COST_INF", reqInf);

                        if (failures.Count > 0)
                        {
                            args.IsEnabled = false;
                            args.Tooltip = new TextObject($"Missing requirements:\n- {string.Join("\n- ", failures)}");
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
                                $"[Knighthood Orders] Charter not granted: {string.Join("; ", failures)}"));
                            return;
                        }

                        if (!GrantCharter(settlement, capturedOrder, goldCost: reqGold, influenceCost: reqInf))
                        {
                            InformationManager.DisplayMessage(new InformationMessage(
                                "[Knighthood Orders] Charter not granted. The settlement or clan no longer meets the requirements."));
                            return;
                        }

                        ChangeOrderRelation(capturedOrder, 5);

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

                        string bulwarkId = (order.Troops.Count > 0) ? order.Troops[0].Id : "steel_lily_bulwark";
                        string knightId = (order.Troops.Count > 1) ? order.Troops[1].Id : "steel_lily_knight";

                        int knightsInGarrison = GetOrderTroopCountInGarrison(settlement, knightId);
                        int bulwarksInGarrison = GetOrderTroopCountInGarrison(settlement, bulwarkId);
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

                        if (data.IsAwaitingPlayerDecision)
                        {
                            sb.AppendLine();
                            sb.AppendLine("[!] The Preceptor urgently requests an audience to determine the Chapter's feudal standing under your rule.");
                        }

                        MBTextManager.SetTextVariable("BKO_CHAPTERHOUSE_INFO", sb.ToString());
                    }
                },
                GameMenu.MenuOverlayType.SettlementWithCharacters
            );

            // Opzione 1: Chiedi udienza al Precettore (Dialogo 3D Diretto)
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
                        MBTextManager.SetTextVariable("BKO_PRECEPTOR_AUDIENCE_TEXT", "Request an audience with the Preceptor [Decide Chapter's Fate!]");
                    }
                    else
                    {
                        MBTextManager.SetTextVariable("BKO_PRECEPTOR_AUDIENCE_TEXT", "Request an audience with the Preceptor");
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
                            var playerData = new ConversationCharacterData(CharacterObject.PlayerCharacter, PartyBase.MainParty);
                            var preceptorData = new ConversationCharacterData(preceptor.CharacterObject, null, noHorse: true, noWeapon: false, spawnAfterFight: false, isCivilianEquipmentRequiredForLeader: false);
                            CampaignMapConversation.OpenConversation(playerData, preceptorData);
                        }
                    }
                }
            );

            // Opzione 2: Dona Cavalli da Guerra alle Scuderie (+6 Favore)
            starter.AddGameMenuOption(
                "bko_chapterhouse_menu",
                "bko_chapterhouse_tithe_horses",
                "{=bko_tithe_horses_menu}Tithe Warhorses to the Stables (+6 Favor)",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Trade;
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (settlement == null || order == null || !CanAccessChapterServices(order) || !IsMember(order.Id)) return false;

                    if (GetOrderFavor(order.Id) >= GetOrderFavorCap(order.Id))
                    {
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject("Your Order Favor reserve is full. Spend Favor or advance in rank before making another tithe.");
                        return true;
                    }

                    if (!CanTitheHorses(order.Id, out int daysLeft))
                    {
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject($"The Chapter stables are currently full. New stalls will be prepared in {daysLeft} days.");
                        return true;
                    }

                    var roster = MobileParty.MainParty?.ItemRoster;
                    int count = 0;
                    if (roster != null)
                    {
                        for (int i = 0; i < roster.Count; i++)
                        {
                            var el = roster.GetElementCopyAtIndex(i);
                            var item = el.EquipmentElement.Item;
                            if (item != null && (item.ItemCategory == DefaultItemCategories.WarHorse || item.ItemCategory == DefaultItemCategories.NobleHorse))
                            {
                                count += el.Amount;
                            }
                        }
                    }

                    if (count < 3)
                    {
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject($"You need at least 3 War Horses or Noble Horses in your party (Currently: {count}/3).");
                        return true;
                    }

                    args.IsEnabled = true;
                    args.Tooltip = new TextObject($"Tithe 3 warhorses to the stables of {order.Name}. (Grants +6 Favor - 7-day cooldown)");
                    return true;
                },
                args =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null || !CanAccessChapterServices(order) || !IsMember(order.Id) ||
                        GetOrderFavor(order.Id) >= GetOrderFavorCap(order.Id) || !CanTitheHorses(order.Id, out _)) return;

                    var roster = MobileParty.MainParty?.ItemRoster;
                    if (roster == null) return;

                    int availableHorses = 0;
                    for (int i = 0; i < roster.Count; i++)
                    {
                        var element = roster.GetElementCopyAtIndex(i);
                        var item = element.EquipmentElement.Item;
                        if (item != null && (item.ItemCategory == DefaultItemCategories.WarHorse || item.ItemCategory == DefaultItemCategories.NobleHorse))
                        {
                            availableHorses += element.Amount;
                        }
                    }
                    if (availableHorses < 3) return;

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

                    int awardedFavor = AwardFavor(order.Id, 6).Awarded;
                    _nextHorseTitheTime[order.Id] = CampaignTime.DaysFromNow(7f);
                    MBInformationManager.AddQuickInformation(new TextObject($"You tithed 3 warhorses to the stables of {order.Name}! (+{awardedFavor} Favor)"));
                    GameMenu.SwitchToMenu("bko_chapterhouse_menu");
                }
            );

            // Opzione 3: Consegna Fuorilegge Prigionieri alle Segrete (+4 Favore)
            starter.AddGameMenuOption(
                "bko_chapterhouse_menu",
                "bko_chapterhouse_redeem_prisoners",
                "{=bko_redeem_prisoners_menu}Turn over Captive Outlaws to Order Justice (+4 Favor)",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.DonatePrisoners;
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (settlement == null || order == null || !CanAccessChapterServices(order) || !IsMember(order.Id)) return false;

                    if (GetOrderFavor(order.Id) >= GetOrderFavorCap(order.Id))
                    {
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject("Your Order Favor reserve is full. Spend Favor or advance in rank before making another tithe.");
                        return true;
                    }

                    if (!CanTithePrisoners(order.Id, out int daysLeft))
                    {
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject($"The Chapter dungeons are currently full. Guards will take more captives in {daysLeft} days.");
                        return true;
                    }

                    var roster = MobileParty.MainParty?.PrisonRoster;
                    int count = 0;
                    if (roster != null)
                    {
                        for (int i = 0; i < roster.Count; i++)
                        {
                            var el = roster.GetElementCopyAtIndex(i);
                            if (!el.Character.IsHero)
                            {
                                count += el.Number;
                            }
                        }
                    }

                    if (count < 5)
                    {
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject($"You need at least 5 captive outlaws in your party (Currently: {count}/5).");
                        return true;
                    }

                    args.IsEnabled = true;
                    args.Tooltip = new TextObject($"Turn over 5 captive outlaws to the inquisitors and quarries of {order.Name}. (Grants +4 Favor - 7-day cooldown)");
                    return true;
                },
                args =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null || !CanAccessChapterServices(order) || !IsMember(order.Id) ||
                        GetOrderFavor(order.Id) >= GetOrderFavorCap(order.Id) || !CanTithePrisoners(order.Id, out _)) return;

                    var roster = MobileParty.MainParty?.PrisonRoster;
                    if (roster == null) return;

                    int availableOutlaws = 0;
                    for (int i = 0; i < roster.Count; i++)
                    {
                        var element = roster.GetElementCopyAtIndex(i);
                        if (!element.Character.IsHero) availableOutlaws += element.Number;
                    }
                    if (availableOutlaws < 5) return;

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

                    int awardedFavor = AwardFavor(order.Id, 4).Awarded;
                    _nextPrisonerTitheTime[order.Id] = CampaignTime.DaysFromNow(7f);
                    MBInformationManager.AddQuickInformation(new TextObject($"You delivered 5 captive outlaws to the justice of {order.Name}! (+{awardedFavor} Favor)"));
                    GameMenu.SwitchToMenu("bko_chapterhouse_menu");
                }
            );

            // Opzione 4: Armeria dell'Ordine (Accesso a partire da Knight Brother)
            starter.AddGameMenuOption(
                "bko_chapterhouse_menu",
                "bko_chapterhouse_armory",
                "{=bko_armory_entry}Order Armory & Sacred Reliquaries",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (settlement == null || order == null || !CanAccessChapterServices(order)) return false;

                    var rank = GetPlayerOrderRank(order.Id);
                    if (rank < OrderRank.LayBrother)
                    {
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject("Requires standing of Lay Brother (50+ Favor) with the Order.");
                        return true;
                    }

                    args.IsEnabled = true;
                    args.Tooltip = new TextObject($"Inspect ceremonial arms, armor, and barding maintained by {order.Name}.");
                    return true;
                },
                args =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (!CanAccessChapterServices(order)) return;
                    GameMenu.SwitchToMenu("bko_armory_menu");
                }
            );

            // Opzione 5: Registri del Capitolo & Logistica di Addestramento
            starter.AddGameMenuOption(
                "bko_chapterhouse_menu",
                "bko_chapterhouse_manage",
                "{=bko_manage_hq}Chapter Headquarters & Logistics",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Manage;
                    return CanAccessChapterServices(GetChapterOrder(Settlement.CurrentSettlement));
                },
                args =>
                {
                    if (!CanAccessChapterServices(GetChapterOrder(Settlement.CurrentSettlement))) return;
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
                    float securityBonus = tier switch { 1 => 0.5f, 2 => 1f, _ => 1.5f };
                    sb.AppendLine($"Security Bonus: +{securityBonus:0.0}/day (applied via Settlement Building)");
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

        private void AddOrderArmorySubmenu(CampaignGameStarter starter)
        {
            starter.AddGameMenu(
                "bko_armory_menu",
                "{=bko_armory_menu_desc}{BKO_ARMORY_INFO_TEXT}",
                args =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order != null)
                    {
                        int favor = GetOrderFavor(order.Id);
                        var rank = GetPlayerOrderRank(order.Id);
                        string rankTitle = GetRankTitle(rank);

                        var sb = new StringBuilder();
                        sb.AppendLine($"You stand within the fortified armory of {order.Name}.");
                        sb.AppendLine("Master armorsmiths and fletchers labor under sacred vows to forge and preserve the wargear of the Chapter.");
                        sb.AppendLine();
                        sb.AppendLine($"Your Standing: {favor} Favor (Rank: {rankTitle})");
                        sb.AppendLine($"Your Treasury: {Hero.MainHero.Gold:N0} Gold");
                        sb.AppendLine();
                        sb.AppendLine("Select wargear to commission or redeem from the armory.");

                        MBTextManager.SetTextVariable("BKO_ARMORY_INFO_TEXT", sb.ToString());
                    }
                },
                GameMenu.MenuOverlayType.SettlementWithCharacters
            );

            // Popola dinamicamente gli oggetti configurati nell'XML per ciascun Ordine
            foreach (var order in KnighthoodOrderManager.Instance.Orders)
            {
                if (order.ArmoryItems == null || order.ArmoryItems.Count == 0) continue;

                var capturedOrder = order;
                foreach (var armoryItem in order.ArmoryItems)
                {
                    var capturedItem = armoryItem;
                    string optionId = $"bko_armory_item_{order.Id}_{armoryItem.ItemId}";

                    starter.AddGameMenuOption(
                        "bko_armory_menu",
                        optionId,
                        "{=!}{BKO_ARMORY_ITEM_TITLE}",
                        args =>
                        {
                            var settlement = Settlement.CurrentSettlement;
                            var currentOrder = GetChapterOrder(settlement);
                            if (currentOrder == null || currentOrder.Id != capturedOrder.Id || !CanAccessChapterServices(currentOrder))
                            {
                                return false;
                            }

                            ItemObject? item = MBObjectManager.Instance?.GetObject<ItemObject>(capturedItem.ItemId);
                            if (item == null)
                            {
                                return false;
                            }

                            string itemTitle = $"Commission {item.Name} ({capturedItem.FavorCost} Favor, {capturedItem.GoldCost:N0} Gold)";
                            MBTextManager.SetTextVariable("BKO_ARMORY_ITEM_TITLE", itemTitle);

                            var playerRank = GetPlayerOrderRank(capturedOrder.Id);
                            int playerFavor = GetOrderFavor(capturedOrder.Id);
                            int playerGold = Hero.MainHero.Gold;

                            if (playerRank < capturedItem.MinRank)
                            {
                                args.IsEnabled = false;
                                args.Tooltip = new TextObject($"Requires rank of {GetRankTitle(capturedItem.MinRank)} ({GetMinFavorForRank(capturedItem.MinRank)}+ Favor).");
                                return true;
                            }

                            if (playerFavor < capturedItem.FavorCost || playerGold < capturedItem.GoldCost)
                            {
                                args.IsEnabled = false;
                                var missing = new List<string>();
                                if (playerFavor < capturedItem.FavorCost) missing.Add($"{capturedItem.FavorCost - playerFavor} Favor");
                                if (playerGold < capturedItem.GoldCost) missing.Add($"{capturedItem.GoldCost - playerGold:N0} Gold");
                                args.Tooltip = new TextObject($"Missing: {string.Join(", ", missing)}");
                                return true;
                            }

                            args.IsEnabled = true;
                            args.Tooltip = new TextObject($"Acquire {item.Name} from the Chapter reliquaries. Costs {capturedItem.FavorCost} Favor and {capturedItem.GoldCost:N0} Gold.");
                            return true;
                        },
                        args =>
                        {
                            var currentOrder = GetChapterOrder(Settlement.CurrentSettlement);
                            if (currentOrder == null || currentOrder.Id != capturedOrder.Id || !CanAccessChapterServices(currentOrder)) return;
                            ItemObject? item = MBObjectManager.Instance?.GetObject<ItemObject>(capturedItem.ItemId);
                            if (item == null) return;

                            AddOrderFavor(capturedOrder.Id, -capturedItem.FavorCost);
                            if (capturedItem.GoldCost > 0)
                            {
                                GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, capturedItem.GoldCost, true);
                            }

                            MobileParty.MainParty.ItemRoster.AddToCounts(item, 1);
                            MBInformationManager.AddQuickInformation(new TextObject($"You acquired {item.Name} from the armory of {capturedOrder.Name}!"));
                            GameMenu.SwitchToMenu("bko_armory_menu");
                        }
                    );
                }
            }

            // Opzione di ritorno alla Sala Capitolare
            starter.AddGameMenuOption(
                "bko_armory_menu",
                "bko_armory_leave",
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
            // Dialogo Feudale del Conquistatore (Priorità 135 per decidere il destino del capitolo conquistato)
            starter.AddDialogLine(
                "bko_preceptor_feudal_decision_start",
                "start",
                "bko_preceptor_feudal_decision_player",
                "{=bko_preceptor_feudal_decision_text}My Lord {PLAYER_NAME}, your banners now fly above {SETTLEMENT_NAME}. By the ancient charter of our ancestors, the Chapter of {ORDER_NAME} has guarded these walls. As our new feudal overlord, do you affirm our charter, or do you demand our departure?",
                conversation_preceptor_feudal_decision_on_condition,
                null,
                135
            );

            starter.AddPlayerLine(
                "bko_preceptor_feudal_confirm",
                "bko_preceptor_feudal_decision_player",
                "bko_preceptor_feudal_confirm_resp",
                "{=bko_preceptor_feudal_confirm_text}I solemnly affirm your charter. May the Order continue to defend these walls under my protection.",
                null,
                conversation_preceptor_decision_confirm_on_consequence
            );

            starter.AddDialogLine(
                "bko_preceptor_feudal_confirm_resp",
                "bko_preceptor_feudal_confirm_resp",
                "bko_preceptor_options",
                "{=bko_preceptor_feudal_confirm_resp_text}May the Heavens bless your reign, my Lord. The Chapter is yours, and our steel shall defend your realm!",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_preceptor_feudal_expel",
                "bko_preceptor_feudal_decision_player",
                "close_window",
                "{=bko_preceptor_feudal_expel_text}I have no need for your Order here. Surrender your treasury and leave this fief immediately!",
                null,
                conversation_preceptor_decision_expel_on_consequence
            );

            starter.AddPlayerLine(
                "bko_preceptor_feudal_delay",
                "bko_preceptor_feudal_decision_player",
                "close_window",
                "{=bko_preceptor_feudal_delay_text}I need time to consider this matter. We will speak again later.",
                null,
                null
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
                "bko_preceptor_options",
                "{=bko_player_investiture_accept}I accept this sacred honor and swear my blade to {ORDER_NAME}. May our banner never fall.",
                null,
                conversation_preceptor_investiture_on_consequence
            );

            // Inizio conversazione con il Precettore (Saluto standard)
            starter.AddDialogLine(
                "bko_preceptor_start",
                "start",
                "bko_preceptor_options",
                "{=bko_preceptor_hello}Greetings, {PLAYER_TITLE}. The Order of the {ORDER_NAME} honors your presence. (Standing: {BKO_FAVOR_TEXT} - Rank: {ORDER_RANK} - Progress: {ORDER_PROGRESS_TEXT} - {BKO_WEEKLY_FAVOR_TEXT} - Relation with Grandmaster {GRANDMASTER_NAME}: {ORDER_RELATION}). How may the Chapter serve you this day?",
                conversation_preceptor_start_on_condition,
                null,
                110
            );

            starter.AddPlayerLine(
                "bko_preceptor_join_order",
                "bko_preceptor_options",
                "bko_preceptor_options",
                "{=bko_join_order}I wish to swear myself to this Order (Clan Tier {BKO_JOIN_TIER}+ and Relation {BKO_JOIN_RELATION}+ required).",
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null || IsMember(order.Id) || !string.IsNullOrEmpty(_activePlayerOrderId)) return false;
                    MBTextManager.SetTextVariable("BKO_JOIN_TIER", order.MembershipRequirements.MinClanTier.ToString());
                    MBTextManager.SetTextVariable("BKO_JOIN_RELATION", order.MembershipRequirements.MinRelation.ToString());
                    return Clan.PlayerClan != null &&
                           Clan.PlayerClan.Tier >= order.MembershipRequirements.MinClanTier &&
                           GetOrderRelation(order) >= order.MembershipRequirements.MinRelation;
                },
                () =>
                {
                    var order = GetChapterOrder(Settlement.CurrentSettlement);
                    if (order == null) return;
                    if (TryJoinOrder(order, out string reason))
                    {
                        InformationManager.DisplayMessage(new InformationMessage(
                            $"[Knighthood Orders] You have joined {order.Name} as a member of Rank 1.",
                            Color.FromUint(0xFF33CC33)));
                        UpdatePreceptorDialogVariables(order);
                    }
                    else
                    {
                        InformationManager.DisplayMessage(new InformationMessage(
                            $"[Knighthood Orders] Membership denied: {reason}",
                            Color.FromUint(0xFFFF6666)));
                    }
                }
            );

            starter.AddPlayerLine(
                "bko_preceptor_relation_status",
                "bko_preceptor_options",
                "bko_preceptor_relation_status_response",
                "{=bko_relation_status}Why are some Chapter services unavailable to me?",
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
                "{=bko_relation_status_response}The Order's trust in you is below neutral. Chapter services are suspended until your relation with our Grandmaster reaches 0. Our chapter, garrison, and patrol continue their duties.",
                null,
                null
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
                () => CanAccessChapterServices(GetChapterOrder(Settlement.CurrentSettlement)),
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order != null) UpdatePreceptorDialogVariables(order);
                }
            );

            // Gli esterni non hanno accesso alle requisizioni del capitolo.
            starter.AddDialogLine(
                "bko_preceptor_troops_outsider",
                "bko_preceptor_troops_menu",
                "bko_preceptor_troops_outsider_resp",
                "{=bko_dialog_troops_outsider}You are not yet sworn to our brotherhood, {PLAYER_TITLE}. You hold the standing of an Outsider ({BKO_FAVOR_TEXT}). Swear yourself to the Order and serve the Chapter before requisitioning troops.",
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

            // Menu requisizioni per i membri; rango, tier, risorse e contenuto sono validati sulle singole opzioni.
            starter.AddDialogLine(
                "bko_preceptor_troops_menu_allowed",
                "bko_preceptor_troops_menu",
                "bko_preceptor_troops_choices",
                "{=bko_dialog_troops_resp}The Chapter is sworn to defend your realm, {PLAYER_TITLE}. As a {ORDER_RANK}, our armories and rosters answer to your standing.",
                null,
                null,
                100
            );

            // Requisizione 1 cavaliere: rango 4, capitolo tier 2, costi attuali preservati.
            starter.AddPlayerLine(
                "bko_req_knights",
                "bko_preceptor_troops_choices",
                "bko_preceptor_troops_success_knights",
                "{=bko_req_knights_txt}Requisition 1x Order Knight ({REQ_KNIGHT_COST_TEXT})",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    return TryGetChapterRequisition(order, settlement, true, out _, out _, out _, out _, out _);
                },
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (!TryGetChapterRequisition(order, settlement, true,
                            out var knight, out int quantity, out int favorCost, out int goldCost, out string reason) ||
                        order == null || knight == null)
                    {
                        ShowRequisitionFailure(reason);
                        return;
                    }

                    if (!TrySpendFavor(order.Id, favorCost))
                    {
                        ShowRequisitionFailure("You no longer have enough Favor for this requisition.");
                        return;
                    }
                    GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, goldCost, true);
                    MobileParty.MainParty.MemberRoster.AddToCounts(knight, quantity);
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

            // Requisizione 2 baluardi: rango 2, capitolo tier 1, costi attuali preservati.
            starter.AddPlayerLine(
                "bko_req_bulwarks",
                "bko_preceptor_troops_choices",
                "bko_preceptor_troops_success_bulwarks",
                "{=bko_req_bulwarks_txt}Requisition 2x Order Bulwarks ({REQ_BULWARK_COST_TEXT})",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    return TryGetChapterRequisition(order, settlement, false, out _, out _, out _, out _, out _);
                },
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (!TryGetChapterRequisition(order, settlement, false,
                            out var bulwark, out int quantity, out int favorCost, out int goldCost, out string reason) ||
                        order == null || bulwark == null)
                    {
                        ShowRequisitionFailure(reason);
                        return;
                    }

                    if (!TrySpendFavor(order.Id, favorCost))
                    {
                        ShowRequisitionFailure("You no longer have enough Favor for this requisition.");
                        return;
                    }
                    GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, goldCost, true);
                    MobileParty.MainParty.MemberRoster.AddToCounts(bulwark, quantity);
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
                () => CanAccessChapterServices(GetChapterOrder(Settlement.CurrentSettlement)),
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order != null) UpdatePreceptorDialogVariables(order);
                }
            );

            // Ramo 3a: Quest pronta per essere completata (Priorità 120)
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
                    var quest = GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.IsObjectiveCompleted);
                    if (quest != null)
                    {
                        MBTextManager.SetTextVariable("BKO_QUEST_TITLE", quest.Title);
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
                        var quest = GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.IsObjectiveCompleted);
                        if (quest != null)
                        {
                            quest.CompleteOrderQuestSuccess();
                            UpdatePreceptorDialogVariables(order);
                        }
                    }
                }
            );

            starter.AddDialogLine(
                "bko_quest_reward_response",
                "bko_quest_reward_response",
                "bko_preceptor_quest_evaluate",
                "{=bko_quest_reward_resp}The Chapter honors your chivalry, {PLAYER_TITLE}! Take this purse of {BKO_QUEST_REWARD_GOLD} gold and the rewards earned for this oath. May your blade stay sharp!",
                null,
                null
            );

            // Ramo 3b: Hub di Gestione Quest & Bacheca del Capitolo (Priorità 100)
            starter.AddDialogLine(
                "bko_preceptor_quest_hub",
                "bko_preceptor_quest_evaluate",
                "bko_preceptor_quest_hub_options",
                "{=bko_preceptor_quest_hub_text}Our Chapter requires champions of honor and valour, {PLAYER_TITLE}. You currently bear {ACTIVE_COUNT}/{MAX_ACTIVE} active oaths with {ORDER_NAME}. How may you serve the Order today?",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    if (GetActiveOrderQuests(order.Id).Any(q => q.IsObjectiveCompleted)) return false;

                    var activeQuests = GetActiveOrderQuests(order.Id);
                    var rank = GetPlayerOrderRank(order.Id);
                    int maxActive = GetMaxActiveQuestsForRank(rank);

                    MBTextManager.SetTextVariable("ACTIVE_COUNT", activeQuests.Count.ToString());
                    MBTextManager.SetTextVariable("MAX_ACTIVE", maxActive.ToString());
                    MBTextManager.SetTextVariable("ORDER_RANK", GetRankTitle(rank));
                    MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
                    MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? "my Lady" : "my Lord");

                    var armoryQuest = activeQuests.FirstOrDefault(q => q.QuestType == OrderQuestType.ArmoryDelivery && !q.IsObjectiveCompleted);
                    if (armoryQuest != null)
                    {
                        MBTextManager.SetTextVariable("ARMORY_CURRENT_COUNT", armoryQuest.GetCurrentArmoryItemCount().ToString());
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
                "{=bko_hub_deliver_armory_txt}I have brought weapons and armor to replenish the Chapter Armory ({ARMORY_CURRENT_COUNT}/6 Tier 3+ items ready).",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var armoryQuest = GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.QuestType == OrderQuestType.ArmoryDelivery && !q.IsObjectiveCompleted);
                    return armoryQuest != null;
                },
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order != null)
                    {
                        var armoryQuest = GetActiveOrderQuests(order.Id).FirstOrDefault(q => q.QuestType == OrderQuestType.ArmoryDelivery && !q.IsObjectiveCompleted);
                        if (armoryQuest != null)
                        {
                            armoryQuest.TryDeliverArmoryItems();
                        }
                    }
                }
            );

            starter.AddDialogLine(
                "bko_preceptor_armory_success",
                "bko_preceptor_armory_resp",
                "bko_preceptor_quest_evaluate",
                "{=bko_armory_success}Superb craftsmanship! These arms shall reinforce our armory. Let us finalize your service and reward.",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    return GetActiveOrderQuests(order.Id).Any(q => q.QuestType == OrderQuestType.ArmoryDelivery && q.IsObjectiveCompleted);
                },
                null,
                110
            );

            starter.AddDialogLine(
                "bko_preceptor_armory_insufficient",
                "bko_preceptor_armory_resp",
                "bko_preceptor_quest_evaluate",
                "{=bko_armory_insufficient}You do not yet have 6 weapons or armor pieces of Tier 3 or higher in your baggage. Return when you have gathered the required arms.",
                null,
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
                "{=bko_hub_review_active_txt}I wish to review my active sworn oaths ({ACTIVE_COUNT} active).",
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
                "bko_preceptor_options",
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
                "{=bko_board_greeting}Here are the chivalric trials currently awaiting a champion at our Chapter:",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;

                    var offers = GetOrCreateChapterQuestBoard(order, settlement);
                    for (int i = 0; i < 3; i++)
                    {
                        if (i < offers.Count)
                        {
                            var offer = offers[i];
                            string rankTag = $"[{GetRankTitle(offer.RequiredRank)}]";
                            MBTextManager.SetTextVariable($"BKO_SLOT_{i}_LABEL", $"{i + 1}. {offer.Title} {rankTag} (+{offer.RewardFavor} Favor, {offer.RewardGold} Gold)");
                        }
                        else
                        {
                            MBTextManager.SetTextVariable($"BKO_SLOT_{i}_LABEL", $"{i + 1}. [No duties available]");
                        }
                    }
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
                    return order != null && GetBoardOffer(order.Id, 0) != null;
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
                    return order != null && GetBoardOffer(order.Id, 1) != null;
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
                    return order != null && GetBoardOffer(order.Id, 2) != null;
                },
                () => { _selectedBoardSlot = 2; }
            );

            // Ritorno dalla Bacheca
            starter.AddPlayerLine(
                "bko_board_back",
                "bko_preceptor_board_choices",
                "bko_preceptor_quest_evaluate",
                "{=bko_board_back}Return to previous duties.",
                null,
                null
            );

            // Ispezione Dettagliata Slot Selezionato
            starter.AddDialogLine(
                "bko_preceptor_inspect_details",
                "bko_preceptor_inspect_slot",
                "bko_preceptor_inspect_choices",
                "{=bko_inspect_text}Trial: {BKO_INSPECT_TITLE}\nRequired Rank: {BKO_INSPECT_RANK}\nDuty: {BKO_INSPECT_DESC}\nReward: +{BKO_INSPECT_FAVOR} Favor, {BKO_INSPECT_GOLD} Gold (14 days limit).",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var offer = GetBoardOffer(order.Id, _selectedBoardSlot);
                    if (offer == null) return false;

                    MBTextManager.SetTextVariable("BKO_INSPECT_TITLE", offer.Title);
                    MBTextManager.SetTextVariable("BKO_INSPECT_DESC", offer.Description);
                    MBTextManager.SetTextVariable("BKO_INSPECT_RANK", GetRankTitle(offer.RequiredRank));
                    MBTextManager.SetTextVariable("BKO_INSPECT_FAVOR", offer.RewardFavor.ToString());
                    MBTextManager.SetTextVariable("BKO_INSPECT_GOLD", offer.RewardGold.ToString());
                    return true;
                },
                null
            );

            // Scelta 1: Accetta Quest (se rango sufficiente e sotto il limite di quest attive)
            starter.AddPlayerLine(
                "bko_inspect_accept",
                "bko_preceptor_inspect_choices",
                "bko_preceptor_accepted_resp",
                "{=bko_inspect_accept_txt}I swear on my honor to undertake this quest!",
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
                    return activeQuests.Count < maxActive;
                },
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order != null)
                    {
                        AcceptBoardQuest(order, settlement, _selectedBoardSlot);
                        UpdatePreceptorDialogVariables(order);
                    }
                }
            );

            // Scelta 2: Rango Insufficiente (Informativo)
            starter.AddPlayerLine(
                "bko_inspect_rank_locked",
                "bko_preceptor_inspect_choices",
                "bko_preceptor_rank_locked_resp",
                "{=bko_inspect_rank_locked_txt}I am not yet high enough in standing to undertake this trial. [Requires: {BKO_INSPECT_RANK}]",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var offer = GetBoardOffer(order.Id, _selectedBoardSlot);
                    if (offer == null) return false;

                    var playerRank = GetPlayerOrderRank(order.Id);
                    return playerRank < offer.RequiredRank;
                },
                null
            );

            // Scelta 3: Limite Quest Raggiunto (Informativo)
            starter.AddPlayerLine(
                "bko_inspect_limit_reached",
                "bko_preceptor_inspect_choices",
                "bko_preceptor_limit_resp",
                "{=bko_inspect_limit_txt}My hands are full with my existing oaths. [Limit reached: {ACTIVE_COUNT}/{MAX_ACTIVE}]",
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

            // Scelta 4: Torna alla Bacheca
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
                "bko_preceptor_options",
                "{=bko_inspect_accepted}May victory walk in your stride, {PLAYER_TITLE}! Ride forth and return when the realm knows of your triumph.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_rank_locked_resp",
                "bko_preceptor_rank_locked_resp",
                "bko_preceptor_board_menu",
                "{=bko_inspect_locked_resp}This solemn trial requires the standing of a {BKO_INSPECT_RANK}. Prove your chivalry in lesser duties before undertaking this oath.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_limit_resp",
                "bko_preceptor_limit_resp",
                "bko_preceptor_board_menu",
                "{=bko_inspect_limit_resp}You already bear {ACTIVE_COUNT} active sworn duties ({MAX_ACTIVE} maximum for a {ORDER_RANK}). Fulfill your existing oaths before taking on another.",
                null,
                null
            );

            // ==========================================
            // Menu Revisione Quest Attive
            // ==========================================
            starter.AddDialogLine(
                "bko_preceptor_active_list_greeting",
                "bko_preceptor_active_list",
                "bko_preceptor_active_choices",
                "{=bko_active_list_greeting}You currently bear {ACTIVE_COUNT} sworn duties for our Chapter. Which oath do you wish to review?",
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
                            MBTextManager.SetTextVariable($"BKO_ACTIVE_{i}_LABEL", $"{q.Title} ({days} days left)");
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
                "bko_preceptor_quest_evaluate",
                "{=bko_active_back}Return to previous duties.",
                null,
                null
            );

            // Ispezione Singola Quest Attiva
            starter.AddDialogLine(
                "bko_preceptor_inspect_active_text",
                "bko_preceptor_inspect_active",
                "bko_preceptor_active_inspect_choices",
                "{=bko_active_inspect_text}You are currently bound by oath to '{BKO_ACTIVE_TITLE}'. Objective: {BKO_ACTIVE_DESC} ({BKO_ACTIVE_DAYS} days remaining). What is your report?",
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
                "bko_active_continue",
                "bko_preceptor_active_inspect_choices",
                "bko_preceptor_options",
                "{=bko_quest_continue_txt}I remain committed to this holy duty, Preceptor. It shall be finished.",
                null,
                null
            );

            starter.AddPlayerLine(
                "bko_active_abandon",
                "bko_preceptor_active_inspect_choices",
                "bko_quest_abandon_resp",
                "{=bko_quest_abandon_txt}I cannot fulfill this quest. I must ask to be released from my oath. [Penalty: -10 Favor, -3 Relation]",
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
                            quest.CompleteQuestWithCancel();
                            UpdatePreceptorDialogVariables(order);
                        }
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

            starter.AddPlayerLine(
                "bko_active_back_to_list",
                "bko_preceptor_active_inspect_choices",
                "bko_preceptor_active_list",
                "{=bko_active_back_to_list}Let me review other oaths.",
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
                "{=bko_dialog_tasks_resp}Our order honors deeds of chivalry and martial glory:\n- Undertake chivalric quests for the Chapter (+30 to +50 Favor, Gold rewards)\n- Clear bandit hideouts threatening our lands (+25 Favor)\n- Triumph in tournaments held in our city (+20 Favor)\n- Tithe warhorses to our stables (+6 Favor for 3 mounts, once weekly)\n- Turn over captive outlaws to our dungeons (+4 Favor for 5 captives, once weekly)\nDeliveries of horses and outlaws are handled directly through Chapterhouse Logistics & Stables in the courtyard. As your standing grows from Outsider to Knight Brother and Commander, you may requisition battle brothers to fight under your banner.",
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
                "{=bko_knight_guard_speech}Honor to you, {PLAYER_TITLE}. {ORDER_NAME} stands ever vigilant over this hall.",
                () =>
                {
                    if (CampaignMission.Current?.Location == null) return false;
                    var character = CharacterObject.OneToOneConversationCharacter;
                    if (character == null) return false;

                    var settlement = Settlement.CurrentSettlement;
                    var order = settlement != null ? GetChapterOrder(settlement) : null;
                    if (order != null && order.Troops.Any(t => t.Id == character.StringId))
                    {
                        MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? "my Lady" : "my Lord");
                        MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
                        return true;
                    }
                    if (character.StringId == "steel_lily_knight")
                    {
                        MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? "my Lady" : "my Lord");
                        MBTextManager.SetTextVariable("ORDER_NAME", new TextObject("The Knighthood Order"));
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
                "{=bko_patrol_req_bulwarks_txt}Detach 2x {ORDER_BULWARK_NAME} (Costs 15 Favor)",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (!IsChapterPatrol(party, out _, out _, out var order) || order == null || party == null || !CanAccessChapterServices(order)) return false;
                    int favor = GetOrderFavor(order.Id);
                    if (favor < 15) return false;
                    if (MobileParty.MainParty.MemberRoster.TotalManCount + 2 > MobileParty.MainParty.Party.PartySizeLimit) return false;

                    CharacterObject? bulwark = null;
                    if (order.Troops.Count > 0) bulwark = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[0].Id);
                    if (bulwark == null) bulwark = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_bulwark");

                    return bulwark != null && party.MemberRoster.GetTroopCount(bulwark) >= 2;
                },
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (IsChapterPatrol(party, out _, out _, out var order) && order != null && party != null && CanAccessChapterServices(order))
                    {
                        AddOrderFavor(order.Id, -15);
                        CharacterObject? bulwark = null;
                        if (order.Troops.Count > 0) bulwark = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[0].Id);
                        if (bulwark == null) bulwark = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_bulwark");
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
                "{=bko_patrol_req_bulwarks_resp}Two stalwart bulwarks have joined your company. They shall hold the line!",
                null,
                null
            );

            // 2B: Requisizione 1 Cavaliere (25 Favore)
            starter.AddPlayerLine(
                "bko_patrol_req_knights",
                "bko_patrol_req_choices",
                "bko_patrol_req_knights_done",
                "{=bko_patrol_req_knights_txt}Detach 1x {ORDER_KNIGHT_NAME} (Costs 25 Favor)",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (!IsChapterPatrol(party, out _, out _, out var order) || order == null || party == null || !CanAccessChapterServices(order)) return false;
                    int favor = GetOrderFavor(order.Id);
                    if (favor < 25) return false;
                    if (MobileParty.MainParty.MemberRoster.TotalManCount + 1 > MobileParty.MainParty.Party.PartySizeLimit) return false;

                    CharacterObject? knight = null;
                    if (order.Troops.Count > 1) knight = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[1].Id);
                    if (knight == null) knight = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");

                    return knight != null && party.MemberRoster.GetTroopCount(knight) >= 1;
                },
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (IsChapterPatrol(party, out _, out _, out var order) && order != null && party != null && CanAccessChapterServices(order))
                    {
                        AddOrderFavor(order.Id, -25);
                        CharacterObject? knight = null;
                        if (order.Troops.Count > 1) knight = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[1].Id);
                        if (knight == null) knight = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");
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
                "{=bko_patrol_req_knights_resp}A noble knight rides now under your command. May his lance pierce all enemies of the realm!",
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

            // Opzione 3A: Ordine Tattico di Scorta (Richiede Knight Commander+ e non sta già scortando)
            starter.AddPlayerLine(
                "bko_patrol_order_escort",
                "bko_patrol_options",
                "bko_patrol_order_escort_resp",
                "{=bko_patrol_order_escort_txt}Form on my vanguard and escort my company. Ride with us! (Knight Commander+)",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (!IsChapterPatrol(party, out _, out _, out var order) || order == null || party == null) return false;
                    var rank = GetPlayerOrderRank(order.Id);
                    return rank >= OrderRank.Commander && party.TargetParty != MobileParty.MainParty;
                },
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (party != null)
                    {
                        party.SetMoveEscortParty(MobileParty.MainParty, MobileParty.NavigationType.Default, false);
                    }
                }
            );

            starter.AddDialogLine(
                "bko_patrol_order_escort_resp",
                "bko_patrol_order_escort_resp",
                "bko_patrol_options",
                "{=bko_patrol_order_escort_done}Under your command, Commander! We form on your rear and ride at your flank. Lead the way!",
                null,
                null
            );

            // Opzione 3B: Ordine Tattico di Ripresa Pattugliamento (Richiede Knight Commander+ e sta attualmente scortando)
            starter.AddPlayerLine(
                "bko_patrol_order_resume",
                "bko_patrol_options",
                "bko_patrol_order_resume_resp",
                "{=bko_patrol_order_resume_txt}Disengage from escort and resume your patrol around {SETTLEMENT_NAME}.",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (!IsChapterPatrol(party, out _, out _, out var order) || order == null || party == null) return false;
                    var rank = GetPlayerOrderRank(order.Id);
                    return rank >= OrderRank.Commander && party.TargetParty == MobileParty.MainParty;
                },
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (party != null && IsChapterPatrol(party, out var settlement, out _, out _) && settlement != null)
                    {
                        party.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);
                    }
                }
            );

            starter.AddDialogLine(
                "bko_patrol_order_resume_resp",
                "bko_patrol_order_resume_resp",
                "bko_patrol_options",
                "{=bko_patrol_order_resume_done}Understood, Commander. We return to our watch over {SETTLEMENT_NAME} and its trade roads.",
                null,
                null
            );

            // Opzione 3C: Spiegazione autorizzazione ordini tattici (Se il rango è inferiore a Knight Commander)
            starter.AddPlayerLine(
                "bko_patrol_order_locked",
                "bko_patrol_options",
                "bko_patrol_order_locked_resp",
                "{=bko_patrol_order_locked_txt}I wish to issue tactical orders to your patrol.",
                () =>
                {
                    var party = MobileParty.ConversationParty;
                    if (!IsChapterPatrol(party, out _, out _, out var order) || order == null) return false;
                    var rank = GetPlayerOrderRank(order.Id);
                    return rank < OrderRank.Commander;
                },
                null
            );

            starter.AddDialogLine(
                "bko_patrol_order_locked_resp",
                "bko_patrol_order_locked_resp",
                "bko_patrol_options",
                "{=bko_patrol_order_locked_ans}With respect, {PLAYER_TITLE}, our detachment operates under Chapter authority. Only a Knight Commander of the Order (300+ Favor) holds the rank to direct our deployment across the map.",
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
                "{=bko_roaming_greet}Halt, traveler! We ride as errant brothers of the {ORDER_NAME}, scouring Calradia in search of martial glory and righteous trials. (Standing: {BKO_FAVOR_TEXT} - Grandmaster {GRANDMASTER_NAME}: {ORDER_RELATION}). What brings you across our path?",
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
                "bko_roaming_leave",
                "bko_roaming_options",
                "close_window",
                "{=bko_roaming_leave_q}May your lances strike true. Farewell, errant knights.",
                null,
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

                if (rank > OrderRank.Outsider && (int)rank > celebrated)
                {
                    UpdatePreceptorDialogVariables(order);
                    string heroName = Hero.MainHero.Name.ToString();
                    string speech = rank switch
                    {
                        OrderRank.LayBrother =>
                            $"Greetings, {heroName}. Your devotion and deeds in the name of {order.Name} have earned the respect of the Chapter. Before the sacred altar, we officially recognize you as a sworn Lay Brother of our Order! Walk with faith, honor, and discipline.",
                        OrderRank.KnightBrother =>
                            $"Kneel, {heroName}! By your steel and unyielding courage, you have proven worthy of our ancient lineage. Rise now as an anointed Knight Brother of {order.Name}! Our Chapter armory opens its reliquaries to you, and sworn knights shall answer your call.",
                        OrderRank.Commander =>
                            $"Hail, {heroName}! The Chapter looks to your strategic prowess and leadership. We invest you with the command authority of Knight Commander of {order.Name}! Our armed vanguard patrols across Calradia shall now answer directly to your tactical orders.",
                        OrderRank.Grandmaster =>
                            $"Bow your heads in reverence! By the will of the heavens and the unanimous acclaim of all Chapters, we crown you Grandmaster of {order.Name}! Calradia itself shall tremble before the righteous wrath of our Order under your supreme leadership!",
                        _ => $"We honor your elevated standing within {order.Name}."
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
            _celebratedRanks[order.Id] = (int)rank;

            float renownGain = rank switch
            {
                OrderRank.LayBrother => 5f,
                OrderRank.KnightBrother => 15f,
                OrderRank.Commander => 30f,
                OrderRank.Grandmaster => 60f,
                _ => 5f
            };

            GainRenownAction.Apply(Hero.MainHero, renownGain, false);
            MobileParty.MainParty.RecentEventsMorale += 5f;

            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] You have been invested as {GetRankTitle(rank)} of {order.Name}! (+{renownGain:F0} Renown, +5 Morale)",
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
            int favor = GetOrderFavor(order.Id);
            var rank = GetPlayerOrderRank(order.Id);
            var gm = GetOrCreateGrandmaster(order);
            int progressionRank = GetPlayerProgressionRank(order.Id);
            MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? "my Lady" : "my Lord");
            MBTextManager.SetTextVariable("BKO_FAVOR_TEXT", IsMember(order.Id)
                ? $"{favor}/{GetOrderFavorCap(order.Id)} Favor"
                : $"{favor} Favor (Outsider)");
            MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
            MBTextManager.SetTextVariable("ORDER_RANK", GetRankTitle(rank));
            MBTextManager.SetTextVariable("ORDER_PROGRESS_TEXT", GetOrderProgressText(order.Id, progressionRank));
            MBTextManager.SetTextVariable("BKO_WEEKLY_FAVOR_TEXT", GetWeeklyFavorStatusText(order.Id, progressionRank));
            MBTextManager.SetTextVariable("GRANDMASTER_NAME", gm?.Name ?? new TextObject(order.GrandmasterName));
            MBTextManager.SetTextVariable("ORDER_RELATION", GetOrderRelation(order).ToString());

            int knightGold = progressionRank >= 4 ? 1275 : 1500;
            string knightDiscount = progressionRank >= 4 ? " [15% Brotherhood Discount]" : "";
            MBTextManager.SetTextVariable("REQ_KNIGHT_COST_TEXT", $"Costs 35 Favor, {knightGold:N0} Gold{knightDiscount} - Requires Rank 4 & Chapter Tier 2");

            int bulwarkGold = progressionRank >= 4 ? 850 : 1000;
            string bulwarkDiscount = progressionRank >= 4 ? " [15% Brotherhood Discount]" : "";
            MBTextManager.SetTextVariable("REQ_BULWARK_COST_TEXT", $"Costs 25 Favor, {bulwarkGold:N0} Gold{bulwarkDiscount} - Requires Rank 2 & Chapter Tier 1");
        }

        private bool TryGetChapterRequisition(
            KnighthoodOrder? order,
            Settlement? settlement,
            bool isKnight,
            out CharacterObject? troop,
            out int quantity,
            out int favorCost,
            out int goldCost,
            out string reason)
        {
            troop = null;
            quantity = isKnight ? 1 : 2;
            favorCost = isKnight ? 35 : 25;
            goldCost = 0;
            reason = "The requisition is no longer available.";

            if (order == null || settlement == null || GetChapterOrder(settlement)?.Id != order.Id ||
                !CanAccessChapterServices(order))
            {
                reason = "Chapter services are currently unavailable.";
                return false;
            }

            int requiredRank = isKnight ? 4 : 2;
            int requiredChapterTier = isKnight ? 2 : 1;
            var chapter = GetChapterData(settlement);
            if (chapter == null || chapter.ChapterTier < requiredChapterTier)
            {
                reason = $"This requisition requires a Chapter Tier {requiredChapterTier} or higher.";
                return false;
            }

            int rank = GetPlayerProgressionRank(order.Id);
            if (rank < requiredRank)
            {
                reason = $"This requisition requires Order Rank {requiredRank}.";
                return false;
            }

            int troopIndex = isKnight ? 1 : 0;
            if (order.Troops.Count > troopIndex)
            {
                troop = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[troopIndex].Id);
            }
            if (troop == null)
            {
                reason = "The Order has no valid troop configured for this requisition.";
                return false;
            }

            // Keep the established chapter requisition prices here; XML troop costs currently
            // belong to separate recruitment/conversion flows and are not this transaction's source.
            goldCost = isKnight ? (rank >= 4 ? 1275 : 1500) : (rank >= 4 ? 850 : 1000);
            if (GetOrderFavor(order.Id) < favorCost || Hero.MainHero.Gold < goldCost)
            {
                reason = $"This requisition costs {favorCost} Favor and {goldCost:N0} Gold.";
                return false;
            }

            return true;
        }

        private static void ShowRequisitionFailure(string reason)
        {
            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] {reason}", Color.FromUint(0xFFFF6666)));
        }

        private string GetOrderProgressText(string orderId, int rank)
        {
            if (rank < 1) return "Not sworn";

            int points = GetOrderRankPoints(orderId);
            var progression = KnighthoodOrderManager.Instance.Progression;
            if (rank >= 10 || !progression.TryGetValue(rank + 1, out var nextRank))
            {
                return $"Rank {rank}/10 — {points} points (maximum)";
            }

            return $"Rank {rank}/10 — {points}/{nextRank.RankPointsRequired} points";
        }

        private string GetWeeklyFavorStatusText(string orderId, int rank)
        {
            if (rank < 1) return "No weekly assignment (not sworn)";

            var progression = KnighthoodOrderManager.Instance.Progression;
            if (!progression.TryGetValue(rank, out var definition) || definition.WeeklyFavor <= 0)
            {
                return "No weekly Favor assignment";
            }

            var order = KnighthoodOrderManager.Instance.GetOrderById(orderId);
            Hero? grandmaster = GetRegisteredGrandmaster(order);
            if (grandmaster == null || !grandmaster.IsAlive)
            {
                return "Weekly assignment suspended (Grandmaster unavailable)";
            }

            if (CharacterRelationManager.GetHeroRelation(Hero.MainHero, grandmaster) < 0)
            {
                return $"Weekly assignment +{definition.WeeklyFavor} Favor suspended (relation below 0)";
            }

            int days = GetDaysUntilOrderFavorPayment(orderId);
            return $"Weekly assignment +{definition.WeeklyFavor} Favor (next in {days} day{(days == 1 ? "" : "s")})";
        }

        private bool conversation_order_patrol_start_on_condition()
        {
            if (MobileParty.ConversationParty == null) return false;
            if (!IsChapterPatrol(MobileParty.ConversationParty, out var settlement, out var data, out var order) || settlement == null || order == null)
            {
                return false;
            }

            int favor = GetOrderFavor(order.Id);
            var rank = GetPlayerOrderRank(order.Id);
            CharacterObject? bulwark = (order.Troops.Count > 0) ? MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[0].Id) : MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_bulwark");
            CharacterObject? knight = (order.Troops.Count > 1) ? MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[1].Id) : MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");

            MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? "my Lady" : "my Lord");
            MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
            MBTextManager.SetTextVariable("SETTLEMENT_NAME", settlement.Name);
            MBTextManager.SetTextVariable("BKO_FAVOR_TEXT", $"{favor} Favor");
            MBTextManager.SetTextVariable("ORDER_RANK", GetRankTitle(rank));
            MBTextManager.SetTextVariable("ORDER_BULWARK_NAME", bulwark?.Name ?? new TextObject("Bulwark"));
            MBTextManager.SetTextVariable("ORDER_KNIGHT_NAME", knight?.Name ?? new TextObject("Knight"));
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
            var gm = GetOrCreateGrandmaster(order);
            MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? "my Lady" : "my Lord");
            MBTextManager.SetTextVariable("ORDER_NAME", order.Name);
            MBTextManager.SetTextVariable("BKO_FAVOR_TEXT", $"{favor} Favor");
            MBTextManager.SetTextVariable("GRANDMASTER_NAME", gm?.Name ?? new TextObject(order.GrandmasterName));
            MBTextManager.SetTextVariable("ORDER_RELATION", GetOrderRelation(order).ToString());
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
                    $"[Knighthood Orders] A vanguard patrol of {order.Name} has ridden forth to protect {settlement.Name}!",
                    Color.FromUint(0xFF33CC33)));
            }
        }

        private void OnDailyTick()
        {
            CancelOrderQuestsForNegativeRelations();
            ProcessWeeklyOrderFavorPayments();
            ProcessActiveQuestExpirations();

            if (KnighthoodOrderSettings.Instance?.EnableRoamingOrders != true) return;

            foreach (var order in KnighthoodOrderManager.Instance.Orders)
            {
                CheckAndSpawnRoamingParty(order);
            }
        }

        private void ProcessWeeklyOrderFavorPayments()
        {
            if (string.IsNullOrEmpty(_activePlayerOrderId) || !IsMember(_activePlayerOrderId)) return;
            ProcessWeeklyOrderFavorPayment(_activePlayerOrderId, GetPlayerProgressionRank(_activePlayerOrderId));
        }

        private void ProcessWeeklyOrderFavorPayment(string orderId, int paymentRank)
        {
            if (string.IsNullOrEmpty(orderId) || !IsMember(orderId) || paymentRank < 1) return;

            if (!_nextOrderFavorPaymentTime.TryGetValue(orderId, out CampaignTime nextPayment) ||
                nextPayment == CampaignTime.Zero)
            {
                _nextOrderFavorPaymentTime[orderId] = CampaignTime.DaysFromNow(7f);
                return;
            }

            if (!nextPayment.IsPast) return;

            // Advance from the current day. Missed/capped weeks never accumulate as a hidden balance.
            _nextOrderFavorPaymentTime[orderId] = CampaignTime.DaysFromNow(7f);

            var order = KnighthoodOrderManager.Instance.GetOrderById(orderId);
            Hero? grandmaster = GetRegisteredGrandmaster(order);
            int relation = grandmaster != null && grandmaster.IsAlive
                ? CharacterRelationManager.GetHeroRelation(Hero.MainHero, grandmaster)
                : int.MinValue;
            string? suspensionReason = order == null
                ? "order_unavailable"
                : grandmaster == null || !grandmaster.IsAlive
                    ? "grandmaster_unavailable"
                    : relation < 0
                        ? "negative_relation"
                        : null;
            if (suspensionReason != null)
            {
                CampaignDiagnosticsLogger.Log("passive_favor_skipped", new
                {
                    order_id = orderId,
                    rank = paymentRank,
                    reason = suspensionReason,
                    relation = relation == int.MinValue ? (int?)null : relation,
                    favor = GetOrderFavor(orderId),
                    favor_cap = GetOrderFavorCap(orderId)
                });
                return;
            }

            var progression = KnighthoodOrderManager.Instance.Progression;
            if (!progression.TryGetValue(paymentRank, out var rankDefinition) || rankDefinition.WeeklyFavor <= 0)
            {
                return;
            }

            FavorAwardResult award = AwardFavor(orderId, rankDefinition.WeeklyFavor);
            CampaignDiagnosticsLogger.Log(award.Awarded > 0 ? "passive_favor_paid" : "passive_favor_skipped", new
            {
                order_id = orderId,
                rank = paymentRank,
                requested = award.Requested,
                awarded = award.Awarded,
                overflow = award.Overflow,
                favor = GetOrderFavor(orderId),
                favor_cap = GetOrderFavorCap(orderId),
                reason = award.Awarded > 0 ? "paid" : "favor_cap_reached"
            });
            if (award.Awarded > 0)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    $"[Knighthood Orders] Your weekly assignment from {order!.Name} grants +{award.Awarded} Favor.",
                    Color.FromUint(0xFF33CC33)));
            }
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

        private void CheckAndSpawnRoamingParty(KnighthoodOrder order)
        {
            if (!_roamingPartiesByOrder.TryGetValue(order.Id, out var partyIds))
            {
                partyIds = new List<string>();
                _roamingPartiesByOrder[order.Id] = partyIds;
            }

            // Pulisce ID di pattuglie distrutte o inattive
            for (int i = partyIds.Count - 1; i >= 0; i--)
            {
                var party = Campaign.Current.CampaignObjectManager.Find<MobileParty>(partyIds[i]);
                if (party == null || !party.IsActive || party.MemberRoster.TotalManCount == 0)
                {
                    partyIds.RemoveAt(i);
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

            // Chapter-capable orders do not receive fresh roaming companies; only surviving errants remain.
            if (!order.IsLandless && order.CanFoundChapter) return;

            int maxRoaming = 2;

            if (partyIds.Count >= maxRoaming)
            {
                return;
            }

            if (_nextRoamingSpawnTime.TryGetValue(order.Id, out CampaignTime cooldown) && !cooldown.IsPast && cooldown != CampaignTime.Zero)
            {
                return;
            }

            SpawnRoamingOrderParty(order);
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

                if ((data?.PatrolState == ChapterPatrolState.Returning || data?.PatrolState == ChapterPatrolState.Recovering) &&
                    !settlement.IsUnderSiege && mobileParty.CurrentSettlement == null && mobileParty.MapEvent == null)
                {
                    SendChapterPatrolToSettlement(mobileParty, settlement);
                }
                else if (data?.PatrolState == ChapterPatrolState.OnPatrol && mobileParty.CurrentSettlement == null &&
                         mobileParty.MapEvent == null && mobileParty.TargetSettlement == null && mobileParty.TargetParty == null)
                {
                    mobileParty.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);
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

                if (patrolData?.PatrolState == ChapterPatrolState.Recovering && mobileParty.CurrentSettlement == settlement)
                {
                    return;
                }

                if ((patrolData?.PatrolState == ChapterPatrolState.Returning || patrolData?.PatrolState == ChapterPatrolState.Recovering) &&
                    !settlement.IsUnderSiege)
                {
                    AiHelper.GetBestNavigationTypeAndAdjustedDistanceOfSettlementForMobileParty(mobileParty, settlement, false, out var returnNav, out _, out var returnFromPort);
                    if (returnNav != MobileParty.NavigationType.None)
                    {
                        AIBehaviorData returnData = new AIBehaviorData(settlement, AiBehavior.GoToSettlement, returnNav, false, returnFromPort, false);
                        p.AddBehaviorScore((returnData, 20f));
                    }
                    return;
                }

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
                        AIBehaviorData intervention = new AIBehaviorData(
                            interventionTarget, AiBehavior.EngageParty, interventionNavigation, false, false, false);
                        p.AddBehaviorScore((intervention, 7f));
                    }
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
                patrolParty.DefaultBehavior == AiBehavior.EscortParty || patrolParty.MapEvent != null)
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
                            $"[Knighthood Orders] The patrol of {order?.Name} defending {settlement.Name} has fallen in battle! A new patrol will muster in {interval} days.",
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

        #endregion
    }
}
