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
        private OrderRank _requiredRank;

        [SaveableField(13)]
        private bool _wasMemberAtAcceptance;

        [SaveableField(14)]
        private int _rewardRankPoints;

        private bool _isPlayerInvolvedInTargetDefeat;
        private bool _isHandlingPartyDestroyed;
        private bool _isCleaningUp;
        private bool _isAutoCanceledForNegativeRelation;
        private bool _isTerminalTransitionInProgress;

        public string OrderId => _orderId;
        public Settlement ChapterSettlement => _chapterSettlement;
        public OrderQuestType QuestType => _questType;
        public MobileParty? TargetParty => _targetParty;
        public Settlement? TargetSettlement => _targetSettlement;
        public Settlement? TargetHideout => _targetHideout;
        public int TargetItemCount => _targetItemCount;
        public OrderRank RequiredRank => _requiredRank;
        public int RewardFavor => _rewardFavor;
        public int RewardRankPoints => _rewardRankPoints;
        public bool WasMemberAtAcceptance => _wasMemberAtAcceptance;
        public bool IsObjectiveCompleted => _isObjectiveCompleted;
        public string CustomDescription => _customDescription;

        public override TextObject Title => new TextObject(_customTitle);
        public override bool IsRemainingTimeHidden => false;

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
            OrderRank requiredRank = OrderRank.Outsider,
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
        }

        protected override void RegisterEvents()
        {
            CampaignEvents.MobilePartyDestroyed.AddNonSerializedListener(this, OnMobilePartyDestroyed);
            CampaignEvents.OnPlayerBattleEndEvent.AddNonSerializedListener(this, OnPlayerBattleEnd);
            CampaignEvents.TournamentFinished.AddNonSerializedListener(this, OnTournamentFinished);
            CampaignEvents.SettlementEntered.AddNonSerializedListener(this, OnSettlementEntered);
            CampaignEvents.OnHideoutBattleCompletedEvent.AddNonSerializedListener(this, OnHideoutBattleCompleted);
        }

        protected override void OnStartQuest()
        {
            SetDialogs();
            AddLog(new TextObject(_customDescription));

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
                        AddTrackedObject(_targetHideout);
                    }
                }
            }
        }

        private void SpawnOutlawQuestParty(KnighthoodOrder order, Settlement settlement)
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

            _targetParty = outlawParty;
            AddTrackedObject(_targetParty);

            Debug.Print($"[BKO] Quest '{Title}' avviata: creata masnada di disertori '{outlawParty.StringId}' attorno a '{settlement.Name}'.");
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

            _targetParty = rivalParty;
            AddTrackedObject(_targetParty);

            Debug.Print($"[BKO] Quest '{Title}' avviata: creata armata rivale '{rivalParty.StringId}' attorno a '{settlement.Name}'.");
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
                    if (QuestGiver != null)
                    {
                        AddTrackedObject(QuestGiver);
                    }
                    else if (_chapterSettlement != null)
                    {
                        AddTrackedObject(_chapterSettlement);
                    }

                    var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
                    string orderName = order?.Name.ToString() ?? "the Order";
                    string settlementName = _chapterSettlement?.Name.ToString() ?? "the Chapterhouse";

                    AddLog(new TextObject($"You have vanquished the hostile host! Return to the Preceptor of {orderName} at {settlementName} to report your victory and claim your reward."));

                    MBInformationManager.AddQuickInformation(
                        new TextObject($"[Knighthood Orders] Target host defeated! Return to {settlementName} to claim your reward."));
                }
                else
                {
                    var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
                    string orderName = order?.Name.ToString() ?? "the Order";
                    CompleteQuestWithFail(new TextObject($"The target host was destroyed by another party. You were unable to fulfill your oath to {orderName}."));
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
            TextObject partyName = new TextObject("{=bko_oathbreaker_name}{ORDER_NAME} Renegade Host");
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

        private void OnSettlementEntered(MobileParty mobileParty, Settlement settlement, Hero hero)
        {
            if (_questType != OrderQuestType.DeliverMessage || _isObjectiveCompleted) return;
            if (mobileParty != MobileParty.MainParty) return;

            if (_targetSettlement != null && settlement == _targetSettlement)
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
                string orderName = order?.Name.ToString() ?? "the Order";

                AddLog(new TextObject($"You have delivered the sealed dispatch to {settlement.Name}! Return to the Preceptor of {orderName} at {_chapterSettlement?.Name} to report your mission and claim your reward."));

                MBInformationManager.AddQuickInformation(
                    new TextObject($"[Knighthood Orders] Dispatch delivered to {settlement.Name}! Return to {_chapterSettlement?.Name} to claim your reward."));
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
                string orderName = order?.Name.ToString() ?? "the Order";

                AddLog(new TextObject($"You have utterly cleared the bandit lair at {hideout.Name}! Return to the Preceptor of {orderName} at {_chapterSettlement?.Name} to claim your reward."));

                MBInformationManager.AddQuickInformation(
                    new TextObject($"[Knighthood Orders] Bandit hideout cleared! Return to {_chapterSettlement?.Name} to claim your reward."));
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
            var roster = PartyBase.MainParty.ItemRoster;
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

        private void OnTournamentFinished(CharacterObject winner, MBReadOnlyList<CharacterObject> participants, Town town, ItemObject prize)
        {
            if (_questType != OrderQuestType.TournamentChampion || _isObjectiveCompleted) return;
            if (winner != CharacterObject.PlayerCharacter) return;

            // Il torneo deve essere vinto nella specifica città designata dall'Ordine!
            if (_targetSettlement != null && town?.Settlement != _targetSettlement) return;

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
            string orderName = order?.Name.ToString() ?? "the Order";
            string targetTownName = town?.Settlement?.Name.ToString() ?? "the arena";

            AddLog(new TextObject($"You have won the tournament in {targetTownName}! Return to the Preceptor of {orderName} at {_chapterSettlement?.Name} to report your victory and claim your reward."));

            MBInformationManager.AddQuickInformation(
                new TextObject($"[Knighthood Orders] Tournament victory achieved in {targetTownName}! Return to {_chapterSettlement?.Name} to claim your reward."));
        }

        public void CompleteOrderQuestSuccess()
        {
            if (!IsOngoing) return;

            var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
            string orderName = order?.Name.ToString() ?? "the Order";
            var behavior = KnighthoodOrderCampaignBehavior.Current;
            int awardedFavor = 0;
            int awardedRankPoints = 0;
            if (_wasMemberAtAcceptance && behavior != null)
            {
                awardedFavor = behavior.AwardFavor(_orderId, _rewardFavor).Awarded;
                behavior.AddRankPoints(_orderId, _rewardRankPoints);
                awardedRankPoints = _rewardRankPoints;
            }

            if (_wasMemberAtAcceptance)
            {
                AddLog(new TextObject($"You reported your triumph to the Preceptor of {orderName}. You received {RewardGold} gold, {awardedFavor} Favor and {awardedRankPoints} rank points."));
                InformationManager.DisplayMessage(new InformationMessage(
                    $"[Knighthood Orders] Quest completed: +{RewardGold} gold, +{awardedFavor} Favor, +{awardedRankPoints} rank points.",
                    Color.FromUint(0xFF33CC33)));
            }
            else
            {
                AddLog(new TextObject($"You reported your triumph to the Preceptor of {orderName}. You received {RewardGold} gold as an order patron."));
                InformationManager.DisplayMessage(new InformationMessage(
                    $"[Knighthood Orders] Quest completed: +{RewardGold} gold. Your service improved your standing with the Order.",
                    Color.FromUint(0xFF33CC33)));
            }

            if (order != null)
            {
                KnighthoodOrderCampaignBehavior.Current?.ChangeOrderRelation(order, 6);
                // Cooldown di 10 giorni su questa tipologia di quest per questo ordine
                KnighthoodOrderCampaignBehavior.Current?.SetQuestTypeCooldown(_orderId, _questType, 10f);
            }
            GiveGoldAction.ApplyBetweenCharacters(null, Hero.MainHero, RewardGold, true);

            CleanUpTargetParty();
            CompleteQuestWithSuccess();
        }

        public void CancelForNegativeOrderRelation(int relation)
        {
            if (!IsOngoing || relation >= 0 || _isTerminalTransitionInProgress) return;

            _isAutoCanceledForNegativeRelation = true;
            _isTerminalTransitionInProgress = true;
            CompleteQuestWithCancel(new TextObject(
                $"The Order withdrew the assignment because your relation fell to {relation}. The quest was canceled without penalty."));
        }

        protected override void OnTimedOut()
        {
            _isTerminalTransitionInProgress = true;
            var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
            string orderName = order?.Name.ToString() ?? "the Order";
            AddLog(new TextObject($"The time allotted by {orderName} has expired. The assignment was withdrawn without penalty."));
            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] Quest '{Title}' expired and was closed without penalty.",
                Color.FromUint(0xFFFFCC66)));

            CleanUpTargetParty();
        }

        public override void OnCanceled()
        {
            _isTerminalTransitionInProgress = true;
            var order = KnighthoodOrderManager.Instance.GetOrderById(_orderId);
            string orderName = order?.Name.ToString() ?? "the Order";

            if (_isAutoCanceledForNegativeRelation)
            {
                AddLog(new TextObject($"The Order withdrew '{Title}' because your relation fell below zero. The quest was canceled without penalty."));
                InformationManager.DisplayMessage(new InformationMessage(
                    $"[Knighthood Orders] Quest '{Title}' was canceled because your relation with {orderName} fell below zero. No penalty was applied.",
                    Color.FromUint(0xFFFFCC66)));
                CleanUpTargetParty();
                return;
            }

            AddLog(new TextObject($"You asked to be released from your oath to {orderName}. The quest was canceled without penalty."));
            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] You abandoned quest '{Title}'. No penalty was applied.",
                Color.FromUint(0xFFFFCC66)));

            CleanUpTargetParty();
        }

        public override void OnFailed()
        {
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
