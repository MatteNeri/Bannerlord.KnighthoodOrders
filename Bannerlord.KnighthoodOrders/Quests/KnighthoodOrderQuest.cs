using System;
using System.Collections.Generic;
using System.Linq;
using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Services;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;
using TaleWorlds.SaveSystem;

namespace Bannerlord.KnighthoodOrders.Quests
{
    public class KnighthoodOrderQuest : QuestBase
    {
        [SaveableField(1)]
        private string _orderId;

        [SaveableField(2)]
        private Settlement _chapterSettlement;

        [SaveableField(3)]
        private OrderQuestType _questType;

        [SaveableField(4)]
        private MobileParty? _targetParty;

        [SaveableField(5)]
        private int _rewardFavor;

        [SaveableField(6)]
        private bool _isObjectiveCompleted;

        [SaveableField(7)]
        private string _customTitle;

        [SaveableField(8)]
        private string _customDescription;

        [SaveableField(9)]
        private Settlement? _targetSettlement;

        [SaveableField(10)]
        private Settlement? _targetHideout;

        [SaveableField(11)]
        private int _targetItemCount;

        [SaveableField(12)]
        private int _requiredRank;

        [SaveableField(13)]
        private bool _wasMemberAtAcceptance;

        [SaveableField(14)]
        private int _rewardRankPoints;

        [SaveableField(15)] private bool _usesLocalOutlawController;
        [SaveableField(16)] private float _localRadius;
        [SaveableField(17)] private float _outerRadius;
        [SaveableField(18)] private bool _returningToLocalArea;
        [SaveableField(19)] private bool _highPaladinTrialDisqualified;
        [SaveableField(20)] private JournalLog? _discreteLog;
        [SaveableField(21)] private int _lastTrackedItemCount;
        [SaveableField(22)] private bool _commanderTrialDisqualified;
        [SaveableField(23)] private int _commanderTrialKilledCount;
        [SaveableField(24)] private int _commanderTrialStartCount;
        [SaveableField(25)] private int _commanderTrialDisqualifyCode;

        private bool _isPlayerInvolvedInTargetDefeat;
        private bool _isHandlingPartyDestroyed;
        private bool _isCleaningUp;
        private bool _isAutoCanceledForNegativeRelation;
        private bool _isTerminalTransitionInProgress;
        private bool _reportedNoLocalPath;

        public const int DefaultWarhorseRequiredCount = 3;
        public const int CommanderTrialMinOrderTroops = 10;
        public const int CommanderTrialMaxKilledPercent = 25;
        public const int HighPaladinTrialMinOrderTroops = 25;

        public string OrderId => _orderId;
        public Settlement ChapterSettlement => _chapterSettlement;
        public OrderQuestType QuestType => _questType;
        public MobileParty? TargetParty => _targetParty;
        public Settlement? TargetSettlement => _targetSettlement;
        public Settlement? TargetHideout => _targetHideout;
        public int TargetItemCount => _targetItemCount;
        public int RequiredWarhorseCount => _targetItemCount > 0 ? _targetItemCount : DefaultWarhorseRequiredCount;
        public int RequiredRank => _requiredRank;
        public int RewardFavor => _rewardFavor;
        public int RewardRankPoints => _rewardRankPoints;
        public bool WasMemberAtAcceptance => _wasMemberAtAcceptance;
        public bool IsObjectiveCompleted
        {
            get
            {
                if (_isObjectiveCompleted) return true;
                if (_questType == OrderQuestType.ArmoryDelivery)
                {
                    int required = _targetItemCount > 0 ? _targetItemCount : 6;
                    return GetCurrentArmoryItemCount() >= required;
                }
                if (_questType == OrderQuestType.WarhorseDelivery)
                {
                    return GetCurrentWarhorseCount() >= RequiredWarhorseCount;
                }
                return _isObjectiveCompleted;
            }
        }
        public string CustomDescription => _customDescription;
        public int RewardRelation => GetRelationRewardForQuest(_questType, _requiredRank);

        public static int GetRelationRewardForQuest(OrderQuestType questType, int requiredRank = 0)
        {
            switch (questType)
            {
                case OrderQuestType.DeliverMessage:
                case OrderQuestType.VillageRelief:
                    return 1;

                case OrderQuestType.PurgeOutlawHost:
                case OrderQuestType.ClearHideout:
                case OrderQuestType.ArmoryDelivery:
                case OrderQuestType.WarhorseDelivery:
                    return 2;

                case OrderQuestType.TournamentChampion:
                case OrderQuestType.RivalTrialOfHonor:
                case OrderQuestType.HuntOathbreaker:
                    return 3;

                default:
                    return requiredRank >= 4 ? 3 : (requiredRank >= 1 ? 2 : 1);
            }
        }

        public override TextObject Title => new TextObject(_customTitle);
        public override bool IsRemainingTimeHidden => false;
        public override string SpecialQuestType => "KnighthoodOrder";

        public KnighthoodOrderQuest(
            string questId,
            Hero questGiver,
            CampaignTime duration,
            int rewardGold,
            string orderId,
            Settlement chapterSettlement,
            OrderQuestType questType,
            int rewardFavor,
            string customTitle,
            string customDescription,
            Settlement? targetSettlement = null,
            Settlement? targetHideout = null,
            int targetItemCount = 0,
            int requiredRank = 0,
            bool wasMemberAtAcceptance = false,
            int rewardRankPoints = 0)
            : base(questId, questGiver, duration, rewardGold)
        {
            _orderId = orderId;
            _chapterSettlement = chapterSettlement;
            _questType = questType;
            _rewardFavor = rewardFavor;
            _customTitle = customTitle;
            _customDescription = customDescription;
            _targetSettlement = targetSettlement;
            _targetHideout = targetHideout;
            _targetItemCount = targetItemCount;
            _requiredRank = requiredRank;
            _wasMemberAtAcceptance = wasMemberAtAcceptance;
            _rewardRankPoints = Math.Max(0, rewardRankPoints);
            _isObjectiveCompleted = false;

            SetDialogs();
            InitializeQuestOnCreation();
        }

        protected override void SetDialogs()
        {
            // The dialog options are embedded within the Preceptor's audience dialogue
        }

        protected override void InitializeQuestOnGameLoad()
        {
            SetDialogs();
            if (_usesLocalOutlawController && _targetParty?.IsActive == true) _targetParty.Ai.SetDoNotMakeNewDecisions(true);
            if ((_questType == OrderQuestType.CommanderTrial || _questType == OrderQuestType.HighPaladinTrial) && _targetParty?.IsActive == true)
            {
                _targetParty.Aggressiveness = 0f;
                _targetParty.SetPartyUsedByQuest(true);
                _targetParty.IgnoreByOtherPartiesTill(CampaignTime.Never);
                _targetParty.Ai.SetDoNotMakeNewDecisions(true);
            }
            if (_questType == OrderQuestType.ArmoryDelivery || _questType == OrderQuestType.WarhorseDelivery)
            {
                UpdateItemDeliveryProgress(notify: false);
            }
            else if (_questType == OrderQuestType.ClearHideout && !_isObjectiveCompleted && _targetHideout != null)
            {
                RevealTargetHideout();
            }
        }

        protected override void RegisterEvents()
        {
            CampaignEvents.HourlyTickPartyEvent.AddNonSerializedListener(this, OnLocalOutlawHourlyTick);
            CampaignEvents.MobilePartyDestroyed.AddNonSerializedListener(this, OnMobilePartyDestroyed);
            CampaignEvents.OnPlayerBattleEndEvent.AddNonSerializedListener(this, OnPlayerBattleEnd);
            CampaignEvents.PlayerEliminatedFromTournament.AddNonSerializedListener(this, OnPlayerEliminatedFromTournament);
            CampaignEvents.TournamentFinished.AddNonSerializedListener(this, OnTournamentFinished);
            CampaignEvents.SettlementEntered.AddNonSerializedListener(this, OnSettlementEntered);
            CampaignEvents.OnHideoutBattleCompletedEvent.AddNonSerializedListener(this, OnHideoutBattleCompleted);
            CampaignEvents.PlayerInventoryExchangeEvent.AddNonSerializedListener(this, OnPlayerInventoryExchange);
        }

        protected override void HourlyTick()
        {
            base.HourlyTick();
            if (_questType == OrderQuestType.ArmoryDelivery || _questType == OrderQuestType.WarhorseDelivery)
            {
                UpdateItemDeliveryProgress();
            }
        }

        private void OnPlayerInventoryExchange(List<(ItemRosterElement, int)> purchasedItems, List<(ItemRosterElement, int)> soldItems, bool isTrading)
        {
            if (_questType == OrderQuestType.ArmoryDelivery || _questType == OrderQuestType.WarhorseDelivery)
            {
                UpdateItemDeliveryProgress();
            }
        }

        protected override void OnStartQuest()
        {
            SetDialogs();
            if (_questType == OrderQuestType.ArmoryDelivery)
            {
                int required = _targetItemCount > 0 ? _targetItemCount : 6;
                int current = GetCurrentArmoryItemCount();
                _lastTrackedItemCount = current;
                _discreteLog = AddDiscreteLog(
                    new TextObject(_customDescription),
                    new TextObject("{=bko_quest_task_armory_progress}Collected arms and armor"),
                    Math.Min(current, required),
                    required);
            }
            else if (_questType == OrderQuestType.WarhorseDelivery)
            {
                int required = RequiredWarhorseCount;
                int current = GetCurrentWarhorseCount();
                _lastTrackedItemCount = current;
                _discreteLog = AddDiscreteLog(
                    new TextObject(_customDescription),
                    new TextObject("{=bko_quest_task_warhorse_progress}Procured mounts"),
                    Math.Min(current, required),
                    required);
            }
            else
            {
                AddLog(new TextObject(_customDescription));
            }

            var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
            if (order != null && _chapterSettlement != null)
            {
                if (_questType == OrderQuestType.PurgeOutlawHost)
                {
                    SpawnOutlawQuestParty(order, _chapterSettlement);
                }
                else if (_questType == OrderQuestType.RivalTrialOfHonor)
                {
                    SpawnRivalQuestParty(order, _chapterSettlement);
                }
                else if (_questType == OrderQuestType.HuntOathbreaker)
                {
                    SpawnOathbreakerQuestParty(order, _chapterSettlement);
                }
                else if (_questType == OrderQuestType.TournamentChampion)
                {
                    if (_targetSettlement != null)
                    {
                        AddTrackedObject(_targetSettlement);
                    }
                    else if (_chapterSettlement != null)
                    {
                        AddTrackedObject(_chapterSettlement);
                    }
                }
                else if (_questType == OrderQuestType.DeliverMessage)
                {
                    if (_targetSettlement != null)
                    {
                        AddTrackedObject(_targetSettlement);
                    }
                }
                else if (_questType == OrderQuestType.ClearHideout)
                {
                    if (_targetHideout != null)
                    {
                        RevealTargetHideout();
                    }
                }
                else if (_questType == OrderQuestType.VillageRelief)
                {
                    if (_targetSettlement != null)
                    {
                        AddTrackedObject(_targetSettlement);
                    }
                }
                else if (_questType == OrderQuestType.CommanderTrial)
                {
                    SpawnCommanderTrialIncursion(order, _chapterSettlement);
                }
                else if (_questType == OrderQuestType.HighPaladinTrial)
                {
                    SpawnHighPaladinRivalHost(order, _chapterSettlement);
                }
            }
        }

        private void SpawnOutlawQuestParty(KnighthoodOrder order, Settlement settlement)
        {
            var config = OutlawQuestConfiguration.Instance;
            if (!config.TryResolve(settlement, out var clan, out var pool, out string reason) || clan == null)
            {
                AddLog(new TextObject(reason));
                CompleteQuestWithCancel();
                return;
            }
            try
            {
                var roster = config.Generate(pool, out float target, out float actual);
                _localRadius = config.ReferenceSpeed * config.LocalHours;
                _outerRadius = config.ReferenceSpeed * config.OuterHours;
                _usesLocalOutlawController = true;
                _targetParty = LocalOutlawPartyComponent.Create(settlement, clan, roster, config.ReferenceSpeed);
                _targetParty.SetPartyUsedByQuest(true);
                _targetParty.Aggressiveness = 1;
                _targetParty.ItemRoster.AddToCounts(DefaultItems.Grain, Math.Max(30, roster.TotalManCount * 3));
                _targetParty.Ai.SetDoNotMakeNewDecisions(true);
                _targetParty.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);
                AddTrackedObject(_targetParty);
                AddLog(BkoText.T(
                    "bko_quest_log_outlaw_spawn",
                    "A local outlaw band operates near {SETTLEMENT_NAME}. Search within about {LOCAL_HOURS} hours of travel from the Chapter (reference speed {REF_SPEED}); pursuits are limited to {OUTER_HOURS} hours. Eliminate the band within 14 days and report to any Chapter of {ORDER_NAME}. Survivors remain after battle, without replacements.",
                    ("SETTLEMENT_NAME", settlement.Name),
                    ("LOCAL_HOURS", $"{config.LocalHours:0.#}"),
                    ("REF_SPEED", $"{config.ReferenceSpeed:0.#}"),
                    ("OUTER_HOURS", $"{config.OuterHours:0.#}"),
                    ("ORDER_NAME", order.Name)));
                CampaignDiagnosticsLogger.Log("outlaw_spawn", new { culture = settlement.Culture.StringId, clan = clan.StringId,
                    party = _targetParty.StringId, men = roster.TotalManCount, target_power = target, actual_power = actual,
                    local_distance = _localRadius, outer_distance = _outerRadius });
            }
            catch (Exception ex)
            {
                Debug.Print($"[BKO] Local outlaw generation failed: {ex}");
                AddLog(BkoText.T("bko_quest_log_outlaw_unavailable", "The local outlaw assignment is unavailable: invalid data or force model."));
                CompleteQuestWithCancel();
            }
        }

        private void OnLocalOutlawHourlyTick(MobileParty party)
        {
            if (!_usesLocalOutlawController || party != _targetParty || !IsOngoing || !party.IsActive) return;
            party.Ai.SetDoNotMakeNewDecisions(true);
            if (party.MapEvent != null || party.CurrentSettlement != null) return;
            var distanceModel = Campaign.Current.Models.MapDistanceModel;
            bool InsideArea(MobileParty candidate, float boundary)
            {
                float path = distanceModel.GetDistance(candidate, _chapterSettlement, false, MobileParty.NavigationType.Default, out _);
                return !float.IsNaN(path) && !float.IsInfinity(path) && path >= 0 && path <= boundary;
            }
            float distance = distanceModel.GetDistance(party, _chapterSettlement, false, MobileParty.NavigationType.Default, out _);
            var pursuedParty = party.TargetParty;
            bool hasLocalPursuit = pursuedParty?.IsActive == true && !pursuedParty.IsCurrentlyAtSea &&
                pursuedParty.CurrentSettlement == null && pursuedParty.MapEvent == null && pursuedParty.MapFaction != null &&
                party.MapFaction.IsAtWarWith(pursuedParty.MapFaction) &&
                InsideArea(pursuedParty, _outerRadius);
            if (float.IsNaN(distance) || float.IsInfinity(distance) || distance < 0 || distance > _outerRadius || (distance > _localRadius && !hasLocalPursuit))
            {
                if (!_returningToLocalArea)
                {
                    CampaignDiagnosticsLogger.Log("outlaw_return", new { party = party.StringId, distance, local_distance = _localRadius });
                    _returningToLocalArea = true;
                }
            }
            if (_returningToLocalArea)
            {
                var destination = _chapterSettlement.GatePosition;
                if (!distanceModel.PathExistBetweenPoints(party.Position, destination, MobileParty.NavigationType.Default))
                {
                    destination = CampaignVec2.Invalid;
                    for (int attempt = 0; attempt < 8; attempt++)
                    {
                        var candidate = NavigationHelper.FindReachablePointAroundPosition(_chapterSettlement.GatePosition,
                            MobileParty.NavigationType.Default, _localRadius * .5f);
                        if (candidate.IsValid() && distanceModel.PathExistBetweenPoints(party.Position, candidate, MobileParty.NavigationType.Default) &&
                            distanceModel.GetDistance(_chapterSettlement, candidate, false, MobileParty.NavigationType.Default) <= _localRadius)
                        { destination = candidate; break; }
                    }
                    if (!_reportedNoLocalPath)
                    {
                        _reportedNoLocalPath = true;
                        CampaignDiagnosticsLogger.Log("outlaw_path_unavailable", new { party = party.StringId, alternative_found = destination.IsValid() });
                    }
                }
                if (destination.IsValid()) party.SetMoveGoToPoint(destination, MobileParty.NavigationType.Default);
                else party.SetMoveModeHold();
                if (distance <= _localRadius * .5f) _returningToLocalArea = false;
                return;
            }
            // Own decisions, once per hour; no native hideout visits, reinforcements or teleportation.
            var target = party.TargetParty;
            if (target != null && target.IsActive && !target.IsCurrentlyAtSea && target.CurrentSettlement == null && target.MapEvent == null &&
                target.MapFaction != null && party.MapFaction.IsAtWarWith(target.MapFaction) &&
                InsideArea(target, _outerRadius))
            {
                party.SetMoveEngageParty(target, MobileParty.NavigationType.Default);
                return;
            }
            target = MobileParty.All.Where(p => p != party && p.IsActive && !p.IsCurrentlyAtSea && p.CurrentSettlement == null && p.MapEvent == null &&
                p.MapFaction != null && party.MapFaction.IsAtWarWith(p.MapFaction) &&
                (p.Position.ToVec2() - party.Position.ToVec2()).LengthSquared <= 25 &&
                p.Party.EstimatedStrength <= party.Party.EstimatedStrength &&
                InsideArea(p, _outerRadius))
                .OrderBy(p => (p.Position.ToVec2() - party.Position.ToVec2()).LengthSquared).FirstOrDefault();
            if (target != null) party.SetMoveEngageParty(target, MobileParty.NavigationType.Default);
            else party.SetMovePatrolAroundSettlement(_chapterSettlement, MobileParty.NavigationType.Default, false);
        }

        private void SpawnRivalQuestParty(KnighthoodOrder order, Settlement settlement)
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
            TextObject partyName = new TextObject("{=bko_rival_quest_party}{RIVAL_NAME} Rival Company");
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

            _targetParty = rivalParty;
            AddTrackedObject(_targetParty);

            Debug.Print($"[BKO] Quest '{Title}' avviata: creata armata rivale '{rivalParty.StringId}' attorno a '{settlement.Name}'.");
        }

        public static int CountOrderTroopsInMainParty(KnighthoodOrder? order)
        {
            if (order == null || MobileParty.MainParty?.MemberRoster == null) return 0;
            int total = 0;
            foreach (var troopDef in order.Troops)
            {
                var ch = MBObjectManager.Instance?.GetObject<CharacterObject>(troopDef.Id);
                if (ch == null) continue;
                int idx = MobileParty.MainParty.MemberRoster.FindIndexOfTroop(ch);
                if (idx >= 0)
                {
                    total += MobileParty.MainParty.MemberRoster.GetElementNumber(idx);
                }
            }
            return total;
        }

        private static int CountOrderTroopsInBattleParty(MapEventParty? party, KnighthoodOrder? order)
        {
            if (order == null) return 0;
            if (party == null) return CountOrderTroopsInMainParty(order);

            var orderTroopIds = new HashSet<string>(order.Troops.Select(t => t.Id), StringComparer.OrdinalIgnoreCase);
            int total = 0;
            foreach (var element in party.Troops)
            {
                if (element.Troop != null && orderTroopIds.Contains(element.Troop.StringId))
                {
                    total++;
                }
            }
            return total;
        }

        private static float GetUnitPower(CharacterObject? troop)
        {
            if (troop == null) return 1f;
            float power = Campaign.Current?.Models?.MilitaryPowerModel?.GetDefaultTroopPower(troop) ?? 1f;
            return Math.Max(0.25f, power);
        }

        private static CampaignVec2 FindIsolatedTrialSpawnPoint(Settlement settlement, float desiredRadius)
        {
            var point = NavigationHelper.FindReachablePointAroundPosition(
                settlement.GatePosition,
                MobileParty.NavigationType.Default,
                desiredRadius,
                Math.Max(6f, desiredRadius * 0.5f));
            return point.IsValid() ? point : settlement.GatePosition;
        }

        private static void ConfigureIsolatedTrialParty(MobileParty party, Settlement settlement, TextObject partyName)
        {
            party.Party.SetCustomName(partyName);
            party.Aggressiveness = 0f;
            party.SetPartyUsedByQuest(true);
            party.IgnoreByOtherPartiesTill(CampaignTime.Never);
            party.Ai.SetDoNotMakeNewDecisions(true);
            party.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);
        }

        private static bool IsKnighthoodOrderTroop(CharacterObject ch)
        {
            return ch.StringId.EndsWith("_bulwark", StringComparison.OrdinalIgnoreCase)
                || ch.StringId.EndsWith("_knight", StringComparison.OrdinalIgnoreCase)
                || ch.StringId.EndsWith("_preceptor", StringComparison.OrdinalIgnoreCase)
                || ch.StringId.StartsWith("bko_", StringComparison.OrdinalIgnoreCase);
        }

        private static CharacterObject? PickVeteranTrialTroop(CultureObject? culture, int preferredTier)
        {
            var candidates = CharacterObject.All
                .Where(c => c != null && c.IsSoldier && !c.IsHero && !IsKnighthoodOrderTroop(c) && c.Tier == preferredTier)
                .ToList();

            var cultural = culture != null
                ? candidates.FirstOrDefault(c => c.Culture == culture && c.Occupation == Occupation.Soldier)
                  ?? candidates.FirstOrDefault(c => c.Culture == culture)
                : null;

            return cultural
                ?? candidates.FirstOrDefault(c => c.Occupation == Occupation.Mercenary)
                ?? candidates.FirstOrDefault(c => c.Occupation == Occupation.Soldier)
                ?? candidates.FirstOrDefault();
        }

        private void SpawnCommanderTrialIncursion(KnighthoodOrder order, Settlement settlement)
        {
            Clan? outlawClan = Clan.BanditFactions.FirstOrDefault(c => c.StringId == "deserters")
                ?? Clan.BanditFactions.FirstOrDefault(c => c.StringId == "mountain_bandits")
                ?? Clan.BanditFactions.FirstOrDefault();
            if (outlawClan == null) return;

            TroopRoster troopRoster = TroopRoster.CreateDummyTroopRoster();
            TroopRoster prisonerRoster = TroopRoster.CreateDummyTroopRoster();

            var culture = settlement.Culture ?? outlawClan.Culture;
            CharacterObject? midTroop = PickVeteranTrialTroop(culture, 3) ?? outlawClan.Culture?.BasicTroop;
            CharacterObject? vetTroop = PickVeteranTrialTroop(culture, 4) ?? midTroop;
            CharacterObject? eliteTroop = PickVeteranTrialTroop(culture, 5) ?? vetTroop ?? outlawClan.Culture?.EliteBasicTroop;

            float avgPower = GetUnitPower(midTroop) * 0.45f
                + GetUnitPower(vetTroop) * 0.35f
                + GetUnitPower(eliteTroop) * 0.20f;
            float playerStrength = Math.Max(1f, MobileParty.MainParty?.Party?.EstimatedStrength ?? 40f);
            float targetStrength = playerStrength * 1.15f;
            int totalEnemyCount = MBMath.ClampInt((int)Math.Round(targetStrength / Math.Max(0.5f, avgPower)), 35, 120);

            int eliteCount = Math.Max(6, (int)Math.Round(totalEnemyCount * 0.20f));
            int vetCount = Math.Max(10, (int)Math.Round(totalEnemyCount * 0.35f));
            int midCount = Math.Max(10, totalEnemyCount - eliteCount - vetCount);

            if (midTroop != null && midCount > 0) troopRoster.AddToCounts(midTroop, midCount);
            if (vetTroop != null && vetCount > 0) troopRoster.AddToCounts(vetTroop, vetCount);
            if (eliteTroop != null && eliteCount > 0) troopRoster.AddToCounts(eliteTroop, eliteCount);

            TextObject partyName = new TextObject("{=bko_incursion_party_name}Hostile Incursion Host");
            CampaignVec2 spawnPoint = FindIsolatedTrialSpawnPoint(settlement, 14f);
            MobileParty incursionParty = CustomPartyComponent.CreateCustomPartyWithTroopRoster(
                spawnPoint,
                2.0f,
                settlement,
                partyName,
                outlawClan,
                troopRoster,
                prisonerRoster,
                outlawClan.Leader ?? Hero.MainHero,
                partyMountStringId: "t2_vlandia_horse",
                partyHarnessStringId: "chain_barding",
                customPartyBaseSpeed: 4.0f,
                avoidHostileActions: true
            );

            BanditPartyComponent.ConvertPartyToBanditParty(incursionParty, outlawClan, null, false);
            ConfigureIsolatedTrialParty(incursionParty, settlement, partyName);
            incursionParty.ItemRoster.AddToCounts(DefaultItems.Grain, 40);

            _targetParty = incursionParty;
            AddTrackedObject(_targetParty);
        }

        private void SpawnHighPaladinRivalHost(KnighthoodOrder order, Settlement settlement)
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
            rivalOrder ??= KnighthoodOrderManager.Instance.Orders.FirstOrDefault(o => o.Id != order.Id);

            string rivalName = rivalOrder?.Name.ToString() ?? "Rival Order";
            TextObject partyName = new TextObject("{=bko_high_paladin_host_name}{RIVAL_NAME} Grand Champion's Host");
            partyName.SetTextVariable("RIVAL_NAME", rivalName);

            TroopRoster troopRoster = TroopRoster.CreateDummyTroopRoster();
            TroopRoster prisonerRoster = TroopRoster.CreateDummyTroopRoster();

            CharacterObject? bulwarkTroop = null;
            CharacterObject? knightTroop = null;
            if (rivalOrder != null && rivalOrder.Troops.Count > 0)
            {
                bulwarkTroop = MBObjectManager.Instance?.GetObject<CharacterObject>(rivalOrder.Troops[0].Id);
                if (rivalOrder.Troops.Count > 1)
                    knightTroop = MBObjectManager.Instance?.GetObject<CharacterObject>(rivalOrder.Troops[1].Id);
            }
            bulwarkTroop ??= MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_bulwark");
            knightTroop ??= MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");

            float avgPower = GetUnitPower(bulwarkTroop) * 0.60f + GetUnitPower(knightTroop) * 0.40f;
            float playerStrength = Math.Max(1f, MobileParty.MainParty?.Party?.EstimatedStrength ?? 50f);
            float targetStrength = playerStrength * 1.18f;
            int totalRivalCount = MBMath.ClampInt((int)Math.Round(targetStrength / Math.Max(0.5f, avgPower)), 40, 100);

            int knightCount = Math.Max(16, (int)Math.Round(totalRivalCount * 0.40f));
            int bulwarkCount = Math.Max(24, totalRivalCount - knightCount);

            if (bulwarkTroop != null) troopRoster.AddToCounts(bulwarkTroop, bulwarkCount);
            if (knightTroop != null) troopRoster.AddToCounts(knightTroop, knightCount);

            Clan? hostClan = Clan.All.FirstOrDefault(c => c.IsMinorFaction) ?? Clan.BanditFactions.FirstOrDefault() ?? Clan.PlayerClan;
            CampaignVec2 spawnPoint = FindIsolatedTrialSpawnPoint(settlement, 16f);

            MobileParty championParty = CustomPartyComponent.CreateCustomPartyWithTroopRoster(
                spawnPoint,
                2.0f,
                settlement,
                partyName,
                hostClan,
                troopRoster,
                prisonerRoster,
                hostClan.Leader ?? Hero.MainHero,
                partyMountStringId: "noble_horse_western",
                partyHarnessStringId: "mail_and_plate_barding",
                customPartyBaseSpeed: 4.2f,
                avoidHostileActions: true
            );

            BanditPartyComponent.ConvertPartyToBanditParty(championParty, hostClan, null, false);
            ConfigureIsolatedTrialParty(championParty, settlement, partyName);
            championParty.ItemRoster.AddToCounts(DefaultItems.Grain, 60);

            _targetParty = championParty;
            AddTrackedObject(_targetParty);
        }

        private bool HasDisqualifyingExternalAllies(MapEvent mapEvent)
        {
            var playerSideParties = mapEvent.PartiesOnSide(mapEvent.PlayerSide);
            if (playerSideParties == null) return false;

            foreach (var p in playerSideParties)
            {
                var mp = p.Party?.MobileParty;
                if (mp == null || mp == MobileParty.MainParty) continue;

                bool isSameOrderPatrol = false;
                var behavior = KnighthoodOrderCampaignBehavior.Instance;
                if (behavior != null)
                {
                    if (behavior.IsChapterPatrol(mp, out _, out _, out var patrolOrder) && patrolOrder?.Id == _orderId)
                    {
                        isSameOrderPatrol = true;
                    }
                    else if (behavior.IsRoamingOrderParty(mp, out var roamingOrder) && roamingOrder?.Id == _orderId)
                    {
                        isSameOrderPatrol = true;
                    }
                }
                if (!isSameOrderPatrol)
                {
                    return true;
                }
            }
            return false;
        }

        private void OnPlayerBattleEnd(MapEvent mapEvent)
        {
            if (mapEvent == null || _targetParty == null) return;

            bool playerWon = mapEvent.WinningSide == mapEvent.PlayerSide;
            if (!playerWon) return;

            var enemySide = mapEvent.GetOtherSide(mapEvent.PlayerSide);
            var enemySideParties = mapEvent.PartiesOnSide(enemySide);
            if (enemySideParties != null && enemySideParties.Any(p => p.Party?.MobileParty == _targetParty))
            {
                _isPlayerInvolvedInTargetDefeat = true;
                Debug.Print($"[BKO] OnPlayerBattleEnd: Il giocatore ha partecipato alla vittoria contro il bersaglio '{_targetParty.StringId}'.");

                var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
                var playerEventParty = mapEvent.PartiesOnSide(mapEvent.PlayerSide)?
                    .FirstOrDefault(p => p.Party == PartyBase.MainParty);

                if (_questType == OrderQuestType.CommanderTrial)
                {
                    int orderTroopsCount = CountOrderTroopsInBattleParty(playerEventParty, order);
                    int startHealthy = Math.Max(1, playerEventParty?.HealthyManCountAtStart ?? MobileParty.MainParty?.MemberRoster?.TotalManCount ?? 1);
                    int killed = playerEventParty?.Troops.Count(t => t.IsKilled) ?? 0;

                    _commanderTrialStartCount = startHealthy;
                    _commanderTrialKilledCount = killed;

                    if (orderTroopsCount < CommanderTrialMinOrderTroops)
                    {
                        _commanderTrialDisqualified = true;
                        _commanderTrialDisqualifyCode = 2;
                        InformationManager.DisplayMessage(new InformationMessage(
                            BkoText.S("bko_commander_trial_disqualified_troops",
                                "[Knighthood Orders] Condizione violata: per la Prova di Comando devi schierare almeno {REQ} confratelli dell'Ordine ({COUNT}/{REQ}).",
                                ("COUNT", orderTroopsCount),
                                ("REQ", CommanderTrialMinOrderTroops)),
                            Color.FromUint(0xFFFF3333)));
                    }
                    else if (HasDisqualifyingExternalAllies(mapEvent))
                    {
                        _commanderTrialDisqualified = true;
                        _commanderTrialDisqualifyCode = 3;
                        InformationManager.DisplayMessage(new InformationMessage(
                            BkoText.S("bko_commander_trial_disqualified_allies",
                                "[Knighthood Orders] Condizione violata: la Prova di Comando esige che tu combatta senza alleati esterni!"),
                            Color.FromUint(0xFFFF3333)));
                    }
                    else if ((killed * 100f / startHealthy) > CommanderTrialMaxKilledPercent)
                    {
                        _commanderTrialDisqualified = true;
                        _commanderTrialDisqualifyCode = 1;
                        InformationManager.DisplayMessage(new InformationMessage(
                            BkoText.S("bko_commander_trial_disqualified_casualties",
                                "[Knighthood Orders] Condizione violata: troppi caduti in battaglia ({KILLED}/{START}, limite {MAX_PCT}%).",
                                ("KILLED", killed),
                                ("START", startHealthy),
                                ("MAX_PCT", CommanderTrialMaxKilledPercent)),
                            Color.FromUint(0xFFFF3333)));
                    }
                }
                else if (_questType == OrderQuestType.HighPaladinTrial)
                {
                    int orderTroopsCount = CountOrderTroopsInBattleParty(playerEventParty, order);

                    if (orderTroopsCount < HighPaladinTrialMinOrderTroops)
                    {
                        _highPaladinTrialDisqualified = true;
                        InformationManager.DisplayMessage(new InformationMessage(
                            BkoText.S("bko_high_paladin_disqualified_troops",
                                "[Knighthood Orders] Condizione violata: non hai schierato almeno {REQ} confratelli dell'Ordine ({COUNT}/{REQ}).",
                                ("COUNT", orderTroopsCount),
                                ("REQ", HighPaladinTrialMinOrderTroops)),
                            Color.FromUint(0xFFFF3333)));
                    }

                    if (HasDisqualifyingExternalAllies(mapEvent))
                    {
                        _highPaladinTrialDisqualified = true;
                        InformationManager.DisplayMessage(new InformationMessage(
                            BkoText.S("bko_high_paladin_disqualified_allies",
                                "[Knighthood Orders] Condizione violata: la Schiera Consacrata esige che tu combatta senza l'intervento di lord o armate esterne!"),
                            Color.FromUint(0xFFFF3333)));
                    }
                }
            }
        }

        private void OnMobilePartyDestroyed(MobileParty mobileParty, PartyBase destroyerParty)
        {
            if (_isHandlingPartyDestroyed) return;
            if (_targetParty == null || mobileParty != _targetParty) return;

            _isHandlingPartyDestroyed = true;
            var target = _targetParty;
            _targetParty = null; // Stacca subito il riferimento per prevenire qualsiasi ricorsione di pulizia

            try
            {
                RemoveTrackedObject(target);

                bool isPlayerVictory = _isPlayerInvolvedInTargetDefeat ||
                                       destroyerParty == PartyBase.MainParty ||
                                       destroyerParty?.LeaderHero == Hero.MainHero ||
                                       destroyerParty?.MobileParty?.ActualClan == Clan.PlayerClan;

                if (!isPlayerVictory)
                {
                    var mapEvent = mobileParty.MapEvent ?? MapEvent.PlayerMapEvent ?? PlayerEncounter.Battle;
                    if (mapEvent != null && mapEvent.IsPlayerMapEvent && mapEvent.WinningSide == mapEvent.PlayerSide)
                    {
                        isPlayerVictory = true;
                    }
                }

                if (isPlayerVictory)
                {
                    _isObjectiveCompleted = true;
                    if (_questType == OrderQuestType.VillageRelief)
                    {
                        if (_chapterSettlement?.Town != null)
                        {
                            _chapterSettlement.Town.Security += 2f;
                        }
                        if (_targetSettlement?.Village != null)
                        {
                            _targetSettlement.Village.Hearth += 10f;
                        }
                    }

                    if (QuestGiver != null)
                    {
                        AddTrackedObject(QuestGiver);
                    }
                    else if (_chapterSettlement != null)
                    {
                        AddTrackedObject(_chapterSettlement);
                    }

                    var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
                    string orderName = order?.Name.ToString() ?? BkoText.S("bko_generic_the_order", "the Order");
                    string settlementName = _chapterSettlement?.Name.ToString() ?? BkoText.S("bko_generic_the_chapterhouse", "the Chapterhouse");

                    AddLog(BkoText.T(
                        "bko_quest_log_host_defeated",
                        "The enemy company has been defeated. You may report to any Chapterhouse of {ORDER_NAME}. (Assignment received at {SETTLEMENT_NAME}).",
                        ("ORDER_NAME", orderName),
                        ("SETTLEMENT_NAME", settlementName)));

                    MBInformationManager.AddQuickInformation(
                        BkoText.T(
                            "bko_quest_quick_host_defeated",
                            "[Knighthood Orders] Target company defeated. Report to any Chapterhouse of {ORDER_NAME} to collect your reward.",
                            ("ORDER_NAME", orderName)));
                }
                else
                {
                    var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
                    string orderName = order?.Name.ToString() ?? BkoText.S("bko_generic_the_order", "the Order");
                    CompleteQuestWithFail(BkoText.T(
                        "bko_quest_log_host_destroyed_by_other",
                        "The target company was destroyed by another party: assignment failed for {ORDER_NAME}.",
                        ("ORDER_NAME", orderName)));
                }
            }
            catch (Exception ex)
            {
                Debug.Print($"[BKO] Errore in OnMobilePartyDestroyed quest: {ex.Message}");
            }
            finally
            {
                _isHandlingPartyDestroyed = false;
            }
        }

        private void SpawnOathbreakerQuestParty(KnighthoodOrder order, Settlement settlement)
        {
            TextObject partyName = new TextObject("{=bko_oathbreaker_name}{ORDER_NAME} Renegades");
            partyName.SetTextVariable("ORDER_NAME", order.Name);

            TroopRoster troopRoster = TroopRoster.CreateDummyTroopRoster();
            TroopRoster prisonerRoster = TroopRoster.CreateDummyTroopRoster();

            CharacterObject? bulwarkTroop = null;
            CharacterObject? knightTroop = null;
            if (order.Troops.Count > 0)
                bulwarkTroop = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[0].Id);
            if (order.Troops.Count > 1)
                knightTroop = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[1].Id);

            bulwarkTroop ??= MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_bulwark");
            knightTroop ??= MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");

            if (bulwarkTroop != null) troopRoster.AddToCounts(bulwarkTroop, 8);
            if (knightTroop != null) troopRoster.AddToCounts(knightTroop, 6);

            Clan? outlawClan = Clan.BanditFactions.FirstOrDefault(c => c.StringId == "deserters")
                ?? Clan.BanditFactions.FirstOrDefault(c => c.StringId == "mountain_bandits")
                ?? Clan.BanditFactions.FirstOrDefault();

            if (outlawClan == null) return;

            Hero? owner = outlawClan.Leader ?? settlement.OwnerClan?.Leader ?? Hero.MainHero;
            var (mountId, harnessId) = KnighthoodOrderCampaignBehavior.Current?.GetOrderMountAndHarness(order) ?? ("t3_vlandia_horse", "chain_barding");

            MobileParty rogueParty = CustomPartyComponent.CreateCustomPartyWithTroopRoster(
                settlement.GatePosition,
                4.0f,
                settlement,
                partyName,
                outlawClan,
                troopRoster,
                prisonerRoster,
                owner,
                partyMountStringId: mountId,
                partyHarnessStringId: harnessId,
                customPartyBaseSpeed: 4.3f,
                avoidHostileActions: false
            );

            BanditPartyComponent.ConvertPartyToBanditParty(rogueParty, outlawClan, null, false);
            rogueParty.ActualClan = outlawClan;
            rogueParty.Party.SetCustomName(partyName);
            rogueParty.Aggressiveness = 1.0f;
            rogueParty.SetPartyUsedByQuest(true);

            ItemObject? grain = DefaultItems.Grain;
            if (grain != null) rogueParty.ItemRoster.AddToCounts(grain, 30);

            rogueParty.Party.SetVisualAsDirty();
            rogueParty.SetMovePatrolAroundSettlement(settlement, MobileParty.NavigationType.Default, false);

            _targetParty = rogueParty;
            AddTrackedObject(_targetParty);

            Debug.Print($"[BKO] Quest '{Title}' avviata: creata armata rinnegata '{rogueParty.StringId}' attorno a '{settlement.Name}'.");
        }

        private void RevealTargetHideout()
        {
            if (_targetHideout == null) return;
            _targetHideout.IsVisible = true;
            _targetHideout.Party?.SetVisualAsDirty();
            if (!IsTracked(_targetHideout))
            {
                AddTrackedObject(_targetHideout);
            }
        }

        private void OnSettlementEntered(MobileParty mobileParty, Settlement settlement, Hero hero)
        {
            if (_questType != OrderQuestType.DeliverMessage || _isObjectiveCompleted) return;
            if (mobileParty != MobileParty.MainParty) return;

            if (_targetSettlement != null && settlement == _targetSettlement)
            {
                _isObjectiveCompleted = true;

                var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
                string orderName = order?.Name.ToString() ?? BkoText.S("bko_generic_the_order", "the Order");

                AddLog(BkoText.T(
                    "bko_quest_log_dispatch_delivered",
                    "Dispatch delivered to {SETTLEMENT_NAME}. The assignment for {ORDER_NAME} is complete.",
                    ("SETTLEMENT_NAME", settlement.Name),
                    ("ORDER_NAME", orderName)));

                MBInformationManager.AddQuickInformation(
                    BkoText.T(
                        "bko_quest_quick_dispatch_delivered",
                        "[Knighthood Orders] Dispatch delivered to {SETTLEMENT_NAME}. Assignment complete.",
                        ("SETTLEMENT_NAME", settlement.Name)));

                CompleteOrderQuestSuccess();
            }
        }

        private void OnHideoutBattleCompleted(BattleSideEnum winnerSide, HideoutEventComponent hideoutEventComponent, HideoutEventComponent.HideoutBattleEndState battleEndState)
        {
            if (_questType != OrderQuestType.ClearHideout || _isObjectiveCompleted) return;
            if (hideoutEventComponent?.MapEvent == null) return;
            if (battleEndState != HideoutEventComponent.HideoutBattleEndState.Victory && battleEndState != HideoutEventComponent.HideoutBattleEndState.SendTroops) return;
            if (!hideoutEventComponent.MapEvent.IsPlayerMapEvent || winnerSide != hideoutEventComponent.MapEvent.PlayerSide) return;

            var hideout = hideoutEventComponent.MapEvent.MapEventSettlement;
            if (hideout != null && _targetHideout != null && hideout == _targetHideout)
            {
                _isObjectiveCompleted = true;
                if (QuestGiver != null)
                {
                    AddTrackedObject(QuestGiver);
                }
                else if (_chapterSettlement != null)
                {
                    AddTrackedObject(_chapterSettlement);
                }

                var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
                string orderName = order?.Name.ToString() ?? BkoText.S("bko_generic_the_order", "the Order");
                string originName = _chapterSettlement?.Name.ToString() ?? BkoText.S("bko_generic_the_chapterhouse", "the Chapterhouse");

                AddLog(BkoText.T(
                    "bko_quest_log_hideout_cleared",
                    "Bandit hideout cleared at {HIDEOUT_NAME}. You may report to any Chapterhouse of {ORDER_NAME}. (Assignment received at {ORIGIN_NAME}).",
                    ("HIDEOUT_NAME", hideout.Name),
                    ("ORDER_NAME", orderName),
                    ("ORIGIN_NAME", originName)));

                MBInformationManager.AddQuickInformation(
                    BkoText.T(
                        "bko_quest_quick_hideout_cleared",
                        "[Knighthood Orders] Bandit hideout cleared. Report to any Chapterhouse of {ORDER_NAME} for your reward.",
                        ("ORDER_NAME", orderName)));
            }
        }

        public void UpdateItemDeliveryProgress(bool notify = true)
        {
            if (_questType != OrderQuestType.ArmoryDelivery && _questType != OrderQuestType.WarhorseDelivery) return;

            int required = _questType == OrderQuestType.ArmoryDelivery
                ? (_targetItemCount > 0 ? _targetItemCount : 6)
                : RequiredWarhorseCount;

            int current = _questType == OrderQuestType.ArmoryDelivery
                ? GetCurrentArmoryItemCount()
                : GetCurrentWarhorseCount();

            int clamped = Math.Min(current, required);

            if (_discreteLog == null)
            {
                _discreteLog = JournalEntries.FirstOrDefault(j => j.Type == LogType.Discreate);
                if (_discreteLog == null && IsOngoing)
                {
                    _discreteLog = AddDiscreteLog(
                        new TextObject(_customDescription),
                        new TextObject(_questType == OrderQuestType.ArmoryDelivery
                            ? "{=bko_quest_task_armory_progress}Collected arms and armor"
                            : "{=bko_quest_task_warhorse_progress}Procured mounts"),
                        clamped,
                        required);
                }
            }

            if (_discreteLog != null && _discreteLog.CurrentProgress != clamped)
            {
                UpdateQuestTaskStage(_discreteLog, clamped);
            }

            if (notify && _lastTrackedItemCount != current)
            {
                var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
                string orderName = order?.Name.ToString() ?? BkoText.S("bko_generic_the_order", "the Order");

                if (_lastTrackedItemCount < required && current >= required)
                {
                    MBInformationManager.AddQuickInformation(BkoText.T(
                        _questType == OrderQuestType.ArmoryDelivery ? "bko_quest_quick_armory_ready" : "bko_quest_quick_warhorse_ready",
                        _questType == OrderQuestType.ArmoryDelivery
                            ? "[Knighthood Orders] Armi e armature pronte ({CURRENT}/{REQ})! Riferisci a qualsiasi Capitolo di {ORDER_NAME} per la consegna."
                            : "[Knighthood Orders] Destrieri pronti ({CURRENT}/{REQ})! Riferisci a qualsiasi Capitolo di {ORDER_NAME} per la consegna.",
                        ("CURRENT", current),
                        ("REQ", required),
                        ("ORDER_NAME", orderName)));
                }
                _lastTrackedItemCount = current;
            }
        }

        public int GetCurrentArmoryItemCount()
        {
            if (PartyBase.MainParty?.ItemRoster == null) return 0;
            int count = 0;
            foreach (var element in PartyBase.MainParty.ItemRoster)
            {
                var item = element.EquipmentElement.Item;
                if (item != null && (item.HasWeaponComponent || item.HasArmorComponent) && item.Tier >= ItemObject.ItemTiers.Tier3)
                {
                    count += element.Amount;
                }
            }
            return count;
        }

        public bool TryDeliverArmoryItems()
        {
            int required = _targetItemCount > 0 ? _targetItemCount : 6;
            if (GetCurrentArmoryItemCount() < required) return false;

            int remaining = required;
            var roster = PartyBase.MainParty?.ItemRoster;
            if (roster == null) return false;

            for (int i = roster.Count - 1; i >= 0 && remaining > 0; i--)
            {
                var element = roster[i];
                var item = element.EquipmentElement.Item;
                if (item != null && (item.HasWeaponComponent || item.HasArmorComponent) && item.Tier >= ItemObject.ItemTiers.Tier3)
                {
                    int take = Math.Min(element.Amount, remaining);
                    roster.AddToCounts(element.EquipmentElement, -take);
                    remaining -= take;
                }
            }

            _isObjectiveCompleted = true;
            return true;
        }

        public static bool IsValidWarhorseMount(ItemObject? item)
        {
            return item != null
                && item.HasHorseComponent
                && item.HorseComponent.IsMount
                && item.ItemCategory == DefaultItemCategories.WarHorse;
        }

        public int GetCurrentWarhorseCount()
        {
            if (PartyBase.MainParty?.ItemRoster == null) return 0;
            int count = 0;
            foreach (var element in PartyBase.MainParty.ItemRoster)
            {
                if (element.Amount > 0 && IsValidWarhorseMount(element.EquipmentElement.Item))
                {
                    count += element.Amount;
                }
            }
            return count;
        }

        public bool TryDeliverWarhorses()
        {
            int required = RequiredWarhorseCount;
            if (GetCurrentWarhorseCount() < required) return false;

            int remaining = required;
            var roster = PartyBase.MainParty?.ItemRoster;
            if (roster == null) return false;

            var candidates = new List<(EquipmentElement Element, int Amount, int Value)>();
            for (int i = 0; i < roster.Count; i++)
            {
                var element = roster[i];
                if (element.Amount > 0 && IsValidWarhorseMount(element.EquipmentElement.Item))
                {
                    candidates.Add((element.EquipmentElement, element.Amount, element.EquipmentElement.ItemValue));
                }
            }

            candidates.Sort((a, b) => a.Value.CompareTo(b.Value));

            foreach (var candidate in candidates)
            {
                if (remaining <= 0) break;
                int take = Math.Min(candidate.Amount, remaining);
                roster.AddToCounts(candidate.Element, -take);
                remaining -= take;
            }

            if (_chapterSettlement?.Town?.GarrisonParty != null)
            {
                var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
                if (order != null && order.Troops.Count > 0)
                {
                    var troop = MBObjectManager.Instance.GetObject<CharacterObject>(order.Troops[0].Id);
                    if (troop != null)
                    {
                        _chapterSettlement.Town.GarrisonParty.MemberRoster.AddToCounts(troop, 1);
                    }
                }
            }

            _isObjectiveCompleted = true;
            return true;
        }

        public int GetTotalFoodCount()
        {
            if (PartyBase.MainParty?.ItemRoster == null) return 0;
            int total = 0;
            foreach (var element in PartyBase.MainParty.ItemRoster)
            {
                if (element.EquipmentElement.Item != null && element.EquipmentElement.Item.IsFood)
                {
                    total += element.Amount;
                }
            }
            return total;
        }

        public int GetHealthySquireCount()
        {
            if (PartyBase.MainParty?.MemberRoster == null) return 0;
            var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
            if (order == null || order.Troops.Count == 0) return 0;
            var squireCharacter = MBObjectManager.Instance.GetObject<CharacterObject>(order.Troops[0].Id);
            if (squireCharacter == null) return 0;
            int idx = PartyBase.MainParty.MemberRoster.FindIndexOfTroop(squireCharacter);
            if (idx < 0) return 0;
            return PartyBase.MainParty.MemberRoster.GetElementNumber(idx) - PartyBase.MainParty.MemberRoster.GetElementWoundedNumber(idx);
        }

        public bool TryExecuteVillageReliefLogistics()
        {
            if (Hero.MainHero.Gold < 1000) return false;
            int foodCount = GetTotalFoodCount();
            if (foodCount < 15) return false;

            GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, 1000, true);

            int remainingFood = 15;
            var roster = PartyBase.MainParty.ItemRoster;
            for (int i = roster.Count - 1; i >= 0 && remainingFood > 0; i--)
            {
                var element = roster[i];
                var item = element.EquipmentElement.Item;
                if (item != null && item.IsFood)
                {
                    int take = Math.Min(element.Amount, remainingFood);
                    roster.AddToCounts(element.EquipmentElement, -take);
                    remainingFood -= take;
                }
            }

            if (_targetSettlement?.Village != null)
            {
                _targetSettlement.Village.Hearth += 20f;
            }

            if (_targetSettlement?.Notables != null)
            {
                foreach (var notable in _targetSettlement.Notables)
                {
                    ChangeRelationAction.ApplyPlayerRelation(notable, 2, true, true);
                }
            }

            _isObjectiveCompleted = true;
            if (QuestGiver != null)
            {
                AddTrackedObject(QuestGiver);
            }
            else if (_chapterSettlement != null)
            {
                AddTrackedObject(_chapterSettlement);
            }

            var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
            string orderName = order?.Name.ToString() ?? BkoText.S("bko_generic_the_order", "the Order");
            string originName = _chapterSettlement?.Name.ToString() ?? BkoText.S("bko_generic_the_chapterhouse", "the Chapterhouse");
            string villageName = _targetSettlement?.Name.ToString() ?? BkoText.S("bko_generic_the_village", "the village");

            AddLog(BkoText.T(
                "bko_quest_log_village_logistics",
                "Grain and monetary relief delivered to {VILLAGE_NAME}. You may report to any Chapterhouse of {ORDER_NAME}. (Assignment received at {ORIGIN_NAME}).",
                ("VILLAGE_NAME", villageName),
                ("ORDER_NAME", orderName),
                ("ORIGIN_NAME", originName)));
            MBInformationManager.AddQuickInformation(BkoText.T(
                "bko_quest_quick_village_logistics",
                "[Knighthood Orders] Village relief supplied to {VILLAGE_NAME}. Report to the Chapterhouse for your reward.",
                ("VILLAGE_NAME", villageName)));
            return true;
        }

        public bool TryExecuteVillageReliefDetachment()
        {
            var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
            if (order == null || order.Troops.Count == 0) return false;

            var squireCharacter = MBObjectManager.Instance.GetObject<CharacterObject>(order.Troops[0].Id);
            if (squireCharacter == null) return false;

            if (GetHealthySquireCount() < 2) return false;

            PartyBase.MainParty.MemberRoster.AddToCounts(squireCharacter, -2);

            if (_targetSettlement != null)
            {
                _targetSettlement.Militia += 5f;
            }

            if (_chapterSettlement?.Town?.GarrisonParty != null)
            {
                _chapterSettlement.Town.GarrisonParty.MemberRoster.AddToCounts(squireCharacter, 1);
            }

            _isObjectiveCompleted = true;
            if (QuestGiver != null)
            {
                AddTrackedObject(QuestGiver);
            }
            else if (_chapterSettlement != null)
            {
                AddTrackedObject(_chapterSettlement);
            }

            string orderName = order.Name.ToString();
            string originName = _chapterSettlement?.Name.ToString() ?? BkoText.S("bko_generic_the_chapterhouse", "the Chapterhouse");
            string villageName = _targetSettlement?.Name.ToString() ?? BkoText.S("bko_generic_the_village", "the village");

            AddLog(BkoText.T(
                "bko_quest_log_village_detachment",
                "Two squires of {ORDER_NAME} have been stationed at {VILLAGE_NAME}. You may report to any Chapterhouse of {ORDER_NAME}. (Assignment received at {ORIGIN_NAME}).",
                ("ORDER_NAME", orderName),
                ("VILLAGE_NAME", villageName),
                ("ORIGIN_NAME", originName)));
            MBInformationManager.AddQuickInformation(BkoText.T(
                "bko_quest_quick_village_detachment",
                "[Knighthood Orders] Detachment assigned to {VILLAGE_NAME}. Report to the Chapterhouse for your reward.",
                ("VILLAGE_NAME", villageName)));
            return true;
        }

        public bool StartVillageReliefMartialEncounter(Settlement villageSettlement)
        {
            var config = OutlawQuestConfiguration.Instance;
            Clan? clan;
            CharacterObject[] pool;
            if (!config.TryResolve(villageSettlement, out clan, out pool, out string reason) || clan == null)
            {
                clan = Clan.BanditFactions.FirstOrDefault(c => c.Culture == villageSettlement.Culture) ?? Clan.BanditFactions.FirstOrDefault();
                if (clan == null) return false;
                var banditTroop = clan.Culture?.BanditChief ?? clan.Culture?.BasicTroop ?? CharacterObject.PlayerCharacter;
                pool = new[] { banditTroop, banditTroop, banditTroop };
            }

            try
            {
                var roster = config.Generate(pool, out float target, out float actual);
                _localRadius = config.ReferenceSpeed * config.LocalHours;
                _outerRadius = config.ReferenceSpeed * config.OuterHours;
                _usesLocalOutlawController = true;
                _targetParty = LocalOutlawPartyComponent.Create(villageSettlement, clan, roster, config.ReferenceSpeed);
                _targetParty.SetPartyUsedByQuest(true);
                _targetParty.Aggressiveness = 1f;
                _targetParty.ItemRoster.AddToCounts(DefaultItems.Grain, Math.Max(30, roster.TotalManCount * 3));
                _targetParty.Ai.SetDoNotMakeNewDecisions(true);
                _targetParty.Party.SetVisualAsDirty();
                AddTrackedObject(_targetParty);

                PlayerEncounter.RestartPlayerEncounter(_targetParty.Party, PartyBase.MainParty, forcePlayerOutFromSettlement: true);
                PlayerEncounter.StartBattle();
                GameMenu.ActivateGameMenu("encounter");
                return true;
            }
            catch (Exception ex)
            {
                Debug.Print($"[BKO] Village relief outlaw encounter failed: {ex}");
                return false;
            }
        }

        private void OnPlayerEliminatedFromTournament(int round, Town town)
        {
            if (_questType != OrderQuestType.TournamentChampion || _isObjectiveCompleted || !IsOngoing || _isTerminalTransitionInProgress) return;
            if (_targetSettlement != null && town?.Settlement != _targetSettlement) return;

            FailTournamentQuest(town, eliminated: true);
        }

        private void OnTournamentFinished(CharacterObject winner, MBReadOnlyList<CharacterObject> participants, Town town, ItemObject prize)
        {
            if (_questType != OrderQuestType.TournamentChampion || _isObjectiveCompleted || !IsOngoing || _isTerminalTransitionInProgress) return;

            // Il torneo deve essere disputato nella specifica città designata dall'Ordine.
            if (_targetSettlement != null && town?.Settlement != _targetSettlement) return;

            if (winner != CharacterObject.PlayerCharacter)
            {
                bool playerParticipated = participants != null && participants.Contains(CharacterObject.PlayerCharacter);
                if (_targetSettlement != null || playerParticipated)
                {
                    FailTournamentQuest(town, eliminated: playerParticipated);
                }
                return;
            }

            _isObjectiveCompleted = true;
            if (QuestGiver != null)
            {
                AddTrackedObject(QuestGiver);
            }
            else if (_chapterSettlement != null)
            {
                AddTrackedObject(_chapterSettlement);
            }

            var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
            string orderName = order?.Name.ToString() ?? BkoText.S("bko_generic_the_order", "the Order");
            string targetTownName = town?.Settlement?.Name.ToString() ?? BkoText.S("bko_generic_the_arena", "the arena");
            string originName = _chapterSettlement?.Name.ToString() ?? BkoText.S("bko_generic_the_chapterhouse", "the Chapterhouse");

            AddLog(BkoText.T(
                "bko_quest_log_tournament_won",
                "Tournament victory in {TOWN_NAME}. You may report to any Chapterhouse of {ORDER_NAME}. (Assignment received at {ORIGIN_NAME}).",
                ("TOWN_NAME", targetTownName),
                ("ORDER_NAME", orderName),
                ("ORIGIN_NAME", originName)));

            MBInformationManager.AddQuickInformation(
                BkoText.T(
                    "bko_quest_quick_tournament_won",
                    "[Knighthood Orders] Tournament won in {TOWN_NAME}. Report to any Chapterhouse of {ORDER_NAME} for your reward.",
                    ("TOWN_NAME", targetTownName),
                    ("ORDER_NAME", orderName)));
        }

        private void FailTournamentQuest(Town? town, bool eliminated)
        {
            if (!IsOngoing || _isTerminalTransitionInProgress) return;
            _isTerminalTransitionInProgress = true;

            var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
            string orderName = order?.Name.ToString() ?? BkoText.S("bko_generic_the_order", "the Order");
            string targetTownName = town?.Settlement?.Name.ToString()
                ?? _targetSettlement?.Name.ToString()
                ?? BkoText.S("bko_generic_the_arena", "the arena");

            TextObject failLog = eliminated
                ? BkoText.T(
                    "bko_quest_log_tournament_lost",
                    "You were defeated in the tournament at {TOWN_NAME}. The assignment for {ORDER_NAME} has failed.",
                    ("TOWN_NAME", targetTownName),
                    ("ORDER_NAME", orderName))
                : BkoText.T(
                    "bko_quest_log_tournament_missed",
                    "The tournament at {TOWN_NAME} ended without your victory. The assignment for {ORDER_NAME} has failed.",
                    ("TOWN_NAME", targetTownName),
                    ("ORDER_NAME", orderName));

            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S(
                    "bko_quest_msg_tournament_lost",
                    "[Knighthood Orders] Tournament quest in {TOWN_NAME} failed.",
                    ("TOWN_NAME", targetTownName)),
                Color.FromUint(0xFFFF6666)));

            CompleteQuestWithFail(failLog);
        }

        public bool CompleteOrderQuestSuccess(out int goldAwarded, out int favorAwarded, out int rankPointsAwarded, out int relationAwarded)
        {
            goldAwarded = RewardGold;
            favorAwarded = 0;
            rankPointsAwarded = 0;
            relationAwarded = 0;

            if (!IsOngoing) return false;

            if (_questType == OrderQuestType.ArmoryDelivery)
            {
                if (!TryDeliverArmoryItems()) return false;
            }
            else if (_questType == OrderQuestType.WarhorseDelivery)
            {
                if (!TryDeliverWarhorses()) return false;
            }

            var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
            string orderName = order?.Name.ToString() ?? BkoText.S("bko_generic_the_order", "the Order");
            var behavior = KnighthoodOrderCampaignBehavior.Current;

            if (_questType == OrderQuestType.CommanderTrial)
            {
                if (_commanderTrialDisqualified)
                {
                    string failMsg = _commanderTrialDisqualifyCode switch
                    {
                        1 => BkoText.S("bko_commander_trial_failed_casualties",
                            "[Knighthood Orders] Prova di Comando fallita: troppi uomini sono caduti in battaglia ({KILLED}/{START}, limite {MAX_PCT}%).",
                            ("KILLED", _commanderTrialKilledCount),
                            ("START", Math.Max(1, _commanderTrialStartCount)),
                            ("MAX_PCT", CommanderTrialMaxKilledPercent)),
                        2 => BkoText.S("bko_commander_trial_failed_troops",
                            "[Knighthood Orders] Prova di Comando fallita: non hai schierato almeno {REQ} confratelli dell'Ordine.",
                            ("REQ", CommanderTrialMinOrderTroops)),
                        _ => BkoText.S("bko_commander_trial_failed_allies",
                            "[Knighthood Orders] Prova di Comando fallita: hai combattuto con l'aiuto di alleati esterni.")
                    };
                    InformationManager.DisplayMessage(new InformationMessage(failMsg, Color.FromUint(0xFFFF3333)));
                    CleanUpTargetParty();
                    CompleteQuestWithFail();
                    return false;
                }

                if (behavior != null && order != null)
                {
                    behavior.SetPlayerInvestedRank(order.Id, 4);
                    behavior.DeliverInvestitureReward(order, 4);
                }
            }
            else if (_questType == OrderQuestType.HighPaladinTrial)
            {
                if (_highPaladinTrialDisqualified)
                {
                    InformationManager.DisplayMessage(new InformationMessage(
                        BkoText.S("bko_high_paladin_failed_trial", "[Knighthood Orders] La Schiera Consacrata è stata invalidata: la prova esige almeno 25 cavalieri dell'Ordine e nessun alleato esterno. La prova è fallita."),
                        Color.FromUint(0xFFFF3333)));
                    CleanUpTargetParty();
                    CompleteQuestWithFail();
                    return false;
                }

                if (behavior != null && order != null)
                {
                    behavior.SetPlayerInvestedRank(order.Id, 5);
                    behavior.DeliverInvestitureReward(order, 5);
                }
            }

            if (_wasMemberAtAcceptance && behavior != null)
            {
                behavior.AddRankPoints(_orderId, _rewardRankPoints);
                behavior.RecordCompletedMemberDuty(_orderId, _questType);
                rankPointsAwarded = _rewardRankPoints;
            }

            relationAwarded = RewardRelation;
            if (order != null)
            {
                KnighthoodOrderCampaignBehavior.Current?.ChangeOrderRelation(order, relationAwarded);
                // Cooldown di 10 giorni su questa tipologia di quest per questo ordine
                KnighthoodOrderCampaignBehavior.Current?.SetQuestTypeCooldown(_orderId, _questType, 10f);
            }

            if (_wasMemberAtAcceptance)
            {
                AddLog(BkoText.T(
                    "bko_quest_log_completed_member",
                    "Report delivered to the Preceptor of {ORDER_NAME}: received {GOLD} gold and {RANK_POINTS} rank points.",
                    ("ORDER_NAME", orderName),
                    ("GOLD", $"{RewardGold:N0}"),
                    ("RANK_POINTS", rankPointsAwarded)));
                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S(
                        "bko_quest_msg_completed_member",
                        "[Knighthood Orders] Quest completed: +{GOLD} gold, +{RANK_POINTS} rank points.",
                        ("GOLD", $"{RewardGold:N0}"),
                        ("RANK_POINTS", rankPointsAwarded)),
                    Color.FromUint(0xFF33CC33)));
            }
            else
            {
                AddLog(BkoText.T(
                    "bko_quest_log_completed_outsider",
                    "Report delivered to the Preceptor of {ORDER_NAME}: received {GOLD} gold and +{RELATION} relation.",
                    ("ORDER_NAME", orderName),
                    ("GOLD", $"{RewardGold:N0}"),
                    ("RELATION", relationAwarded)));
                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S(
                        "bko_quest_msg_completed_outsider",
                        "[Knighthood Orders] Quest completed: +{GOLD} gold, +{RELATION} relation with {ORDER_NAME}.",
                        ("GOLD", $"{RewardGold:N0}"),
                        ("RELATION", relationAwarded),
                        ("ORDER_NAME", orderName)),
                    Color.FromUint(0xFF33CC33)));
            }

            GiveGoldAction.ApplyBetweenCharacters(null, Hero.MainHero, RewardGold, true);

            CleanUpTargetParty();
            CompleteQuestWithSuccess();
            return true;
        }

        public void CompleteOrderQuestSuccess()
        {
            CompleteOrderQuestSuccess(out _, out _, out _, out _);
        }

        public void CancelForNegativeOrderRelation(int relation)
        {
            if (!IsOngoing || relation >= 0 || _isTerminalTransitionInProgress) return;

            _isAutoCanceledForNegativeRelation = true;
            _isTerminalTransitionInProgress = true;
            CompleteQuestWithCancel(BkoText.T(
                "bko_quest_log_cancel_negative_relation_val",
                "The Order withdrew the assignment: relation fell to {RELATION}. Quest canceled without penalty.",
                ("RELATION", relation)));
        }

        protected override void OnTimedOut()
        {
            _isTerminalTransitionInProgress = true;
            var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
            string orderName = order?.Name.ToString() ?? BkoText.S("bko_generic_the_order", "the Order");
            KnighthoodOrderCampaignBehavior.Current?.SetQuestTypeCooldown(_orderId, _questType, 10f);
            AddLog(BkoText.T(
                "bko_quest_log_timed_out",
                "The time allotted by {ORDER_NAME} has expired. Assignment withdrawn without penalty.",
                ("ORDER_NAME", orderName)));
            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S(
                    "bko_quest_msg_timed_out",
                    "[Knighthood Orders] Quest '{QUEST_TITLE}' expired without penalty.",
                    ("QUEST_TITLE", Title)),
                Color.FromUint(0xFFFFCC66)));

            CleanUpTargetParty();
        }

        public override void OnCanceled()
        {
            _isTerminalTransitionInProgress = true;
            var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
            string orderName = order?.Name.ToString() ?? BkoText.S("bko_generic_the_order", "the Order");

            if (_isAutoCanceledForNegativeRelation)
            {
                AddLog(BkoText.T(
                    "bko_quest_log_cancel_negative_relation",
                    "The Order withdrew '{QUEST_TITLE}': relation fell below zero. Quest canceled without penalty.",
                    ("QUEST_TITLE", Title)));
                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S(
                        "bko_quest_msg_cancel_negative_relation",
                        "[Knighthood Orders] Quest '{QUEST_TITLE}' canceled: relation with {ORDER_NAME} fell below zero. No penalty.",
                        ("QUEST_TITLE", Title),
                        ("ORDER_NAME", orderName)),
                    Color.FromUint(0xFFFFCC66)));
                CleanUpTargetParty();
                return;
            }

            KnighthoodOrderCampaignBehavior.Current?.SetQuestTypeCooldown(_orderId, _questType, 10f);
            AddLog(BkoText.T(
                "bko_quest_log_abandoned",
                "Release requested from vows to {ORDER_NAME}: quest canceled.",
                ("ORDER_NAME", orderName)));
            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S(
                    "bko_quest_msg_abandoned",
                    "[Knighthood Orders] Abandoned quest: '{QUEST_TITLE}'.",
                    ("QUEST_TITLE", Title)),
                Color.FromUint(0xFFFFCC66)));

            CleanUpTargetParty();
        }

        public override void OnFailed()
        {
            KnighthoodOrderCampaignBehavior.Current?.SetQuestTypeCooldown(_orderId, _questType, 10f);
            CleanUpTargetParty();
        }

        private void CleanUpTargetParty()
        {
            if (_isCleaningUp) return;
            _isCleaningUp = true;
            try
            {
                if (_targetParty != null)
                {
                    var party = _targetParty;
                    _targetParty = null;
                    RemoveTrackedObject(party);

                    if (party.IsActive && !party.IsDisbanding)
                    {
                        DestroyPartyAction.Apply(null, party);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.Print($"[BKO] Errore durante CleanUpTargetParty: {ex.Message}");
            }
            finally
            {
                _isCleaningUp = false;
            }
        }
    }
}
