using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Services;
using Bannerlord.KnighthoodOrders.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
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

        public static KnighthoodOrderCampaignBehavior? Current { get; private set; }

        public KnighthoodOrderCampaignBehavior()
        {
            Current = this;
        }

        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
            CampaignEvents.DailyTickSettlementEvent.AddNonSerializedListener(this, OnDailyTickSettlement);
            CampaignEvents.SettlementEntered.AddNonSerializedListener(this, OnSettlementEntered);
            CampaignEvents.LocationCharactersAreReadyToSpawnEvent.AddNonSerializedListener(this, LocationCharactersAreReadyToSpawn);
            CampaignEvents.TournamentFinished.AddNonSerializedListener(this, OnTournamentFinished);
            CampaignEvents.OnHideoutDeactivatedEvent.AddNonSerializedListener(this, OnHideoutDeactivated);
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

            // Assegna un primo contingente di 50 punti Favore dell'Ordine al giocatore
            AddOrderFavor(order.Id, 50);

            Debug.Print($"[BKO] Fondato Capitolo di '{order.Id}' a '{settlement.Name}' (Tier 1).");
            InformationManager.DisplayMessage(new InformationMessage(
                $"Chapter of {order.Name} has been established in {settlement.Name}! Gained 50 Order Favor.",
                Color.FromUint(0xFF33CC33)));
        }

        public bool UpgradeChapter(Settlement settlement)
        {
            var data = GetChapterData(settlement);
            if (data == null || data.ChapterTier >= 3) return false;

            var order = GetChapterOrder(settlement);
            if (order == null) return false;

            int nextTier = data.ChapterTier + 1;
            data.ChapterTier = nextTier;

            // Premia con +25 Favore per il potenziamento
            AddOrderFavor(order.Id, 25);

            Debug.Print($"[BKO] Capitolo di '{order.Id}' a '{settlement.Name}' potenziato a Tier {nextTier}.");
            InformationManager.DisplayMessage(new InformationMessage(
                $"The Chapter of {order.Name} in {settlement.Name} has been upgraded to Tier {nextTier}!",
                Color.FromUint(0xFF33CC33)));
            return true;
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

            var data = GetChapterData(settlement);
            if (data == null) return;

            var order = KnighthoodOrderManager.Instance.GetOrderById(data.OrderId);
            string orderName = order?.Name.ToString() ?? "Knighthood Order";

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

            // 3. Effetti Passivi dell'Ordine sul Feudo (Security, Loyalty, Prosperity, Food, Garrison XP)
            if (settlement.Town != null && order != null)
            {
                ApplySettlementPassiveEffects(settlement.Town, data.ChapterTier, order);
            }
        }

        private void ApplySettlementPassiveEffects(Town town, int chapterTier, KnighthoodOrder order)
        {
            var eff = order.Effects;
            if (eff == null) return;

            float tierScale = chapterTier switch
            {
                1 => 1.0f,
                2 => 1.5f,
                3 => 2.0f,
                _ => 1.0f
            };

            // Security bonus
            if (eff.SecurityBonus > 0f)
            {
                town.Security = Math.Min(100f, town.Security + (eff.SecurityBonus * tierScale));
            }

            // Loyalty bonus
            if (eff.LoyaltyBonus > 0f)
            {
                town.Loyalty = Math.Min(100f, town.Loyalty + (eff.LoyaltyBonus * tierScale));
            }

            // Prosperity bonus
            if (eff.ProsperityBonus > 0f)
            {
                town.Prosperity += eff.ProsperityBonus * tierScale;
            }

            // Food drain
            if (eff.FoodDrain > 0f)
            {
                town.FoodStocks = Math.Max(0f, town.FoodStocks - (eff.FoodDrain * tierScale));
            }

            // Addestramento XP passivo per la guarnigione
            if (eff.GarrisonXpBonus > 0 && town.GarrisonParty?.MemberRoster != null)
            {
                var roster = town.GarrisonParty.MemberRoster;
                int xpAmount = (int)(eff.GarrisonXpBonus * tierScale);
                for (int i = 0; i < roster.Count; i++)
                {
                    var el = roster.GetElementCopyAtIndex(i);
                    if (!el.Character.IsHero && el.Character.UpgradeTargets != null && el.Character.UpgradeTargets.Length > 0)
                    {
                        roster.AddXpToTroopAtIndex(i, xpAmount);
                    }
                }
            }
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
            if (winner == CharacterObject.PlayerCharacter && town?.Settlement != null && HasChapter(town.Settlement))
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
            AddSettlementMenuOptions(starter, "town");
            AddSettlementMenuOptions(starter, "castle");

            AddEstablishChapterSubmenu(starter);
            AddChapterhouseSubmenu(starter);
            AddManageChapterSubmenu(starter);
            AddDonateTroopsSubmenu(starter);

            AddDialogs(starter);
        }

        private void AddSettlementMenuOptions(CampaignGameStarter starter, string menuId)
        {
            // Opzione 1: Fondare un capitolo (se il feudo appartiene al giocatore e non ha capitolo)
            starter.AddGameMenuOption(
                menuId,
                $"{menuId}_bko_establish_chapter",
                "{=bko_establish_chapter}Knighthood Order: Establish a Chapter",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    var settlement = Settlement.CurrentSettlement;
                    return settlement != null && settlement.OwnerClan == Clan.PlayerClan && !HasChapter(settlement);
                },
                args =>
                {
                    GameMenu.SwitchToMenu("bko_establish_chapter_menu");
                },
                false,
                4
            );

            // Opzione 2: Entrare nella Sala Capitolare dell'Ordine (Chapterhouse)
            starter.AddGameMenuOption(
                menuId,
                $"{menuId}_bko_chapterhouse",
                "{=bko_chapterhouse_entry}{BKO_ORDER_MENU_TEXT}",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null || settlement.OwnerClan != Clan.PlayerClan || !HasChapter(settlement))
                    {
                        return false;
                    }

                    var order = GetChapterOrder(settlement);
                    var data = GetChapterData(settlement);
                    string orderName = order?.Name.ToString() ?? "Order";
                    int tier = data?.ChapterTier ?? 1;

                    MBTextManager.SetTextVariable("BKO_ORDER_MENU_TEXT", $"Knighthood Order: Chapterhouse of {orderName} (Tier {tier})");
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
                "{=bko_found_menu_desc}Your stronghold stands ready. You may grant charter and land to establish a Chapter of a prestigious Knighthood Order here.",
                args =>
                {
                    args.MenuTitle = new TextObject("{=bko_found_title}Establish Knighthood Order Chapter");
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
                    "{=bko_found_option}Found {ORDER_NAME} ({COST_GOLD} Gold, {COST_INF} Influence)",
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

                        FoundChapter(settlement, capturedOrder);
                        GameMenu.SwitchToMenu("bko_chapterhouse_menu");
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

            // Opzione 2: Entra nella Sala Capitolare in 3D (Walk in Scene)
            starter.AddGameMenuOption(
                "bko_chapterhouse_menu",
                "bko_chapterhouse_enter_3d",
                "{=bko_enter_3d}Enter the Chapterhouse (Visit in 3D)",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Mission;
                    return LocationComplex.Current != null && LocationComplex.Current.GetLocationWithId("lordshall") != null;
                },
                args =>
                {
                    if (LocationComplex.Current != null && PlayerEncounter.LocationEncounter != null)
                    {
                        Campaign.Current.GameMenuManager.NextLocation = LocationComplex.Current.GetLocationWithId("lordshall");
                        Campaign.Current.GameMenuManager.PreviousLocation = LocationComplex.Current.GetLocationWithId("center");
                        PlayerEncounter.LocationEncounter.CreateAndOpenMissionController(Campaign.Current.GameMenuManager.NextLocation);
                        Campaign.Current.GameMenuManager.NextLocation = null;
                        Campaign.Current.GameMenuManager.PreviousLocation = null;
                    }
                }
            );

            // Opzione 3: Registri del Capitolo & Logistica di Addestramento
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

            // Opzione 4: Ritorno al feudo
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
                    sb.AppendLine($"Security Bonus: +{order?.Effects.SecurityBonus:0.0}/day");
                    sb.AppendLine($"Garrison Training: +{order?.Effects.GarrisonXpBonus} XP/day");
                    sb.AppendLine($"Food Drain: -{order?.Effects.FoodDrain:0.0}/day");
                    sb.AppendLine($"Tax Reduction: {order?.Effects.TaxPenaltyPercentage * 100:0}%");

                    int trainingCount = data?.TrainingQueue?.Count ?? 0;
                    if (trainingCount > 0)
                    {
                        sb.AppendLine();
                        sb.AppendLine($"Active Training Orders: {trainingCount} batch(es) in progress.");
                    }

                    MBTextManager.SetTextVariable("BKO_CHAPTER_INFO_TEXT", sb.ToString());
                }
            );

            // Opzione: Upgrade del Capitolo (Tier 1 -> 2, Tier 2 -> 3)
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
                        args.IsEnabled = false;
                        return true;
                    }

                    int nextTier = data.ChapterTier + 1;
                    if (!order.ChapterTiers.TryGetValue(nextTier, out var tierReq))
                    {
                        tierReq = new ChapterTierRequirement(nextTier, 45000, 150, 10);
                    }

                    var settings = KnighthoodOrderSettings.Instance;
                    float goldMult = settings?.FoundingGoldCostMultiplier ?? 1.0f;
                    float infMult = settings?.FoundingInfluenceCostMultiplier ?? 1.0f;

                    int reqGold = (int)(tierReq.GoldCost * goldMult);
                    int reqInf = (int)(tierReq.InfluenceCost * infMult);

                    MBTextManager.SetTextVariable("BKO_UPGRADE_TEXT", $"Upgrade Chapter to Tier {nextTier} ({reqGold} Gold, {reqInf} Influence)");

                    bool goldOk = Hero.MainHero.Gold >= reqGold;
                    bool infOk = Clan.PlayerClan.Influence >= reqInf;

                    if (!goldOk || !infOk)
                    {
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject($"Missing: {(goldOk ? "" : $"{reqGold} Gold ")}{(infOk ? "" : $"{reqInf} Influence")}");
                    }
                    else
                    {
                        args.IsEnabled = true;
                        args.Tooltip = new TextObject($"Upgrading expands garrison caps and unlocks elite knight recruitment.");
                    }

                    return true;
                },
                args =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var data = GetChapterData(settlement);
                    var order = GetChapterOrder(settlement);

                    if (data != null && order != null && data.ChapterTier < 3)
                    {
                        int nextTier = data.ChapterTier + 1;
                        if (!order.ChapterTiers.TryGetValue(nextTier, out var tierReq))
                        {
                            tierReq = new ChapterTierRequirement(nextTier, 45000, 150, 10);
                        }

                        var settings = KnighthoodOrderSettings.Instance;
                        float goldMult = settings?.FoundingGoldCostMultiplier ?? 1.0f;
                        float infMult = settings?.FoundingInfluenceCostMultiplier ?? 1.0f;

                        int reqGold = (int)(tierReq.GoldCost * goldMult);
                        int reqInf = (int)(tierReq.InfluenceCost * infMult);

                        if (reqGold > 0) GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, reqGold, true);
                        if (reqInf > 0) ChangeClanInfluenceAction.Apply(Clan.PlayerClan, -reqInf);

                        UpgradeChapter(settlement);
                        GameMenu.SwitchToMenu("bko_manage_chapter_menu");
                    }
                }
            );

            // Opzione: Donazione Truppe & Coda Addestramento
            starter.AddGameMenuOption(
                "bko_manage_chapter_menu",
                "bko_open_training_grounds",
                "{=bko_manage_training}Order Recruitment & Training Grounds",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("bko_donate_troops_menu");
                }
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

        private void AddDonateTroopsSubmenu(CampaignGameStarter starter)
        {
            starter.AddGameMenu(
                "bko_donate_troops_menu",
                "{=bko_donate_menu_desc}{BKO_TRAINING_GROUNDS_INFO}",
                args =>
                {
                    args.MenuTitle = new TextObject("{=bko_training_title}Order Training Grounds");
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    var data = GetChapterData(settlement);

                    string orderName = order?.Name.ToString() ?? "Order";
                    int tier = data?.ChapterTier ?? 1;

                    var sb = new StringBuilder();
                    sb.AppendLine($"{orderName} Training Grounds (Chapter Tier {tier})");
                    sb.AppendLine("Assign veteran soldiers from your party to be trained into elite champions of the Order. Upon completion, they will be inducted into the stronghold's garrison.");
                    sb.AppendLine();
                    sb.AppendLine("Active Training Orders in Progress:");

                    if (data == null || data.TrainingQueue == null || data.TrainingQueue.Count == 0)
                    {
                        sb.AppendLine(" - None (No recruits are currently undergoing training)");
                    }
                    else
                    {
                        foreach (var batch in data.TrainingQueue)
                        {
                            CharacterObject? targetTroop = MBObjectManager.Instance?.GetObject<CharacterObject>(batch.TargetTroopId);
                            string troopName = targetTroop?.Name.ToString() ?? batch.TargetTroopId;
                            int daysLeft = batch.RemainingDays;
                            string dayText = daysLeft == 1 ? "1 day remaining" : $"{daysLeft} days remaining";
                            sb.AppendLine($" - {batch.Count}x {troopName} ({dayText})");
                        }
                    }

                    MBTextManager.SetTextVariable("BKO_TRAINING_GROUNDS_INFO", sb.ToString());
                }
            );

            foreach (var order in KnighthoodOrderManager.Instance.Orders)
            {
                if (!order.CanFoundChapter || order.IsLandless) continue;

                var capturedOrder = order;

                foreach (var troopDef in order.Troops)
                {
                    var capturedTroopDef = troopDef;

                    AddTroopDonationOption(starter, capturedOrder, capturedTroopDef, 1);
                    AddTroopDonationOption(starter, capturedOrder, capturedTroopDef, 5);
                    AddTroopDonationOption(starter, capturedOrder, capturedTroopDef, -1);
                }
            }

            starter.AddGameMenuOption(
                "bko_donate_troops_menu",
                "bko_donate_leave",
                "{=bko_return_chapter}Return to Chapter Headquarters",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Leave;
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("bko_manage_chapter_menu");
                },
                true
            );
        }

        private void AddTroopDonationOption(
            CampaignGameStarter starter,
            KnighthoodOrder order,
            OrderTroopDefinition troopDef,
            int amountType)
        {
            string suffix = amountType == -1 ? "all" : amountType.ToString();
            string optionId = $"bko_donate_{order.Id}_{troopDef.Id}_{suffix}";
            string textVarKey = $"BKO_DONATE_TXT_{order.Id}_{troopDef.Id}_{suffix}";

            starter.AddGameMenuOption(
                "bko_donate_troops_menu",
                optionId,
                $"{{{textVarKey}}}",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Recruit;
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null) return false;

                    var chapterOrder = GetChapterOrder(settlement);
                    if (chapterOrder == null || chapterOrder.Id != order.Id) return false;

                    var data = GetChapterData(settlement);
                    if (data == null) return false;

                    if (data.ChapterTier < troopDef.MinChapterTier)
                    {
                        if (amountType != 1) return false;

                        string roleName = !string.IsNullOrEmpty(troopDef.Role) ? troopDef.Role : troopDef.Id;
                        MBTextManager.SetTextVariable(textVarKey, $"Train {roleName} (Locked - Requires Chapter Tier {troopDef.MinChapterTier})");
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject($"This elite unit requires Chapter Tier {troopDef.MinChapterTier}. Your current Chapter is Tier {data.ChapterTier}.");
                        return true;
                    }

                    var eligibleTroops = TroopResolverService.Instance.ResolveEligibleBaseTroops(order, troopDef, settlement);
                    int totalAvailable = GetAvailableTroopsCount(eligibleTroops);

                    if (totalAvailable == 0)
                    {
                        if (amountType != 1) return false;

                        string roleName = !string.IsNullOrEmpty(troopDef.Role) ? troopDef.Role : troopDef.Id;
                        string eligibleNames = GetEligibleTroopNames(eligibleTroops);
                        MBTextManager.SetTextVariable(textVarKey, $"Train {roleName} (No eligible recruits in party)");
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject($"You do not have any eligible recruits in your party.\nEligible recruits: {eligibleNames}");
                        return true;
                    }

                    int countToTrain = 0;
                    if (amountType == 1) countToTrain = 1;
                    else if (amountType == 5)
                    {
                        if (totalAvailable < 5) return false;
                        countToTrain = 5;
                    }
                    else if (amountType == -1)
                    {
                        if (totalAvailable <= 1 || totalAvailable == 5) return false;
                        countToTrain = totalAvailable;
                    }

                    var settings = KnighthoodOrderSettings.Instance;
                    float goldMult = settings?.TroopGoldCostMultiplier ?? 1.0f;
                    float infMult = settings?.TroopInfluenceCostMultiplier ?? 1.0f;
                    float daysMult = settings?.TrainingDaysMultiplier ?? 1.0f;

                    int totalGoldCost = (int)Math.Round(troopDef.ConversionGoldCost * goldMult * countToTrain);
                    int totalInfCost = (int)Math.Round(troopDef.ConversionInfluenceCost * infMult * countToTrain);
                    int trainingDays = Math.Max(1, (int)Math.Round(troopDef.TrainingDays * daysMult));

                    CharacterObject? targetTroopObj = MBObjectManager.Instance?.GetObject<CharacterObject>(troopDef.Id);
                    string targetName = targetTroopObj?.Name.ToString() ?? (!string.IsNullOrEmpty(troopDef.Role) ? troopDef.Role : troopDef.Id);

                    string dayLabel = trainingDays == 1 ? "1 Day" : $"{trainingDays} Days";
                    string text = amountType == -1
                        ? $"Train All ({countToTrain}x) -> {targetName} ({totalGoldCost} Gold, {totalInfCost} Inf, {dayLabel})"
                        : $"Train {countToTrain}x -> {targetName} ({totalGoldCost} Gold, {totalInfCost} Inf, {dayLabel})";

                    MBTextManager.SetTextVariable(textVarKey, text);

                    bool goldOk = Hero.MainHero.Gold >= totalGoldCost;
                    bool infOk = Clan.PlayerClan.Influence >= totalInfCost;

                    if (!goldOk || !infOk)
                    {
                        args.IsEnabled = false;
                        var missing = new List<string>();
                        if (!goldOk) missing.Add($"{totalGoldCost} Gold");
                        if (!infOk) missing.Add($"{totalInfCost} Influence");
                        args.Tooltip = new TextObject($"Missing: {string.Join(", ", missing)}");
                    }
                    else
                    {
                        args.IsEnabled = true;
                        args.Tooltip = new TextObject($"Commission {countToTrain} veteran(s) into {targetName}. Training completes in {dayLabel}.");
                    }

                    return true;
                },
                args =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null) return;

                    var data = GetChapterData(settlement);
                    if (data == null) return;

                    var eligibleTroops = TroopResolverService.Instance.ResolveEligibleBaseTroops(order, troopDef, settlement);
                    int totalAvailable = GetAvailableTroopsCount(eligibleTroops);

                    int countToTrain = 0;
                    if (amountType == 1) countToTrain = 1;
                    else if (amountType == 5) countToTrain = 5;
                    else if (amountType == -1) countToTrain = totalAvailable;

                    if (countToTrain <= 0 || countToTrain > totalAvailable) return;

                    var settings = KnighthoodOrderSettings.Instance;
                    float goldMult = settings?.TroopGoldCostMultiplier ?? 1.0f;
                    float infMult = settings?.TroopInfluenceCostMultiplier ?? 1.0f;
                    float daysMult = settings?.TrainingDaysMultiplier ?? 1.0f;

                    int totalGoldCost = (int)Math.Round(troopDef.ConversionGoldCost * goldMult * countToTrain);
                    int totalInfCost = (int)Math.Round(troopDef.ConversionInfluenceCost * infMult * countToTrain);
                    int trainingDays = Math.Max(1, (int)Math.Round(troopDef.TrainingDays * daysMult));

                    if (totalGoldCost > 0) GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, totalGoldCost, true);
                    if (totalInfCost > 0) ChangeClanInfluenceAction.Apply(Clan.PlayerClan, -totalInfCost);

                    ConsumeAndEnqueueTroops(eligibleTroops, troopDef.Id, countToTrain, trainingDays, data);

                    CharacterObject? targetTroopObj = MBObjectManager.Instance?.GetObject<CharacterObject>(troopDef.Id);
                    string targetName = targetTroopObj?.Name.ToString() ?? troopDef.Role;

                    InformationManager.DisplayMessage(new InformationMessage(
                        $"[Knighthood Orders] Sent {countToTrain}x recruit(s) to train into {targetName} ({trainingDays} days).",
                        Color.FromUint(0xFF33CC33)));

                    GameMenu.SwitchToMenu("bko_donate_troops_menu");
                }
            );
        }

        private static int GetAvailableTroopsCount(List<CharacterObject> eligibleTroops)
        {
            if (eligibleTroops == null || MobileParty.MainParty?.MemberRoster == null) return 0;

            int count = 0;
            var roster = MobileParty.MainParty.MemberRoster;
            foreach (var troop in eligibleTroops)
            {
                count += roster.GetTroopCount(troop);
            }
            return count;
        }

        private static string GetEligibleTroopNames(List<CharacterObject> eligibleTroops)
        {
            if (eligibleTroops == null || eligibleTroops.Count == 0) return "None";

            var names = new List<string>();
            foreach (var t in eligibleTroops)
            {
                names.Add(t.Name.ToString());
            }
            return string.Join(", ", names);
        }

        private static void ConsumeAndEnqueueTroops(
            List<CharacterObject> eligibleTroops,
            string targetTroopId,
            int totalToConsume,
            int trainingDays,
            SettlementChapterData data)
        {
            if (eligibleTroops == null || MobileParty.MainParty?.MemberRoster == null) return;

            int remaining = totalToConsume;
            var roster = MobileParty.MainParty.MemberRoster;
            var completion = CampaignTime.DaysFromNow(trainingDays);

            foreach (var troop in eligibleTroops)
            {
                if (remaining <= 0) break;
                int inParty = roster.GetTroopCount(troop);
                if (inParty <= 0) continue;

                int toTake = Math.Min(inParty, remaining);
                roster.AddToCounts(troop, -toTake);
                remaining -= toTake;

                data.TrainingQueue.Add(new OrderTrainingBatch(targetTroopId, troop.StringId, toTake, completion));
            }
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
                "{=bko_preceptor_hello}Greetings, {PLAYER_TITLE}. The Order of the Steel Lily honors your presence in our Chapterhouse. (Standing: {BKO_FAVOR_TEXT}). How may the Chapter serve you this day?",
                conversation_preceptor_start_on_condition,
                null,
                110
            );

            // Opzione 1: Dottrina & Storia
            starter.AddPlayerLine(
                "bko_preceptor_ask_doctrine",
                "bko_preceptor_options",
                "bko_preceptor_doctrine_resp",
                "{=bko_dialog_lore}Tell me of the sacred doctrine and duties of the Steel Lily.",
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

            // Opzione 2: Requisizione Truppe con Favore
            starter.AddPlayerLine(
                "bko_preceptor_ask_troops",
                "bko_preceptor_options",
                "bko_preceptor_troops_menu",
                "{=bko_dialog_troops}I require champions of the Order to ride with my army.",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_troops_menu",
                "bko_preceptor_troops_menu",
                "bko_preceptor_troops_choices",
                "{=bko_dialog_troops_resp}The Chapter is sworn to defend your realm, {PLAYER_TITLE}. If you have earned sufficient Favor with our Order, we can detach a contingent of sworn brothers to your banner.",
                null,
                null
            );

            // Requisizione 3 Cavalieri (45 Favore, 1500 Oro, Tier 2+)
            starter.AddPlayerLine(
                "bko_req_knights",
                "bko_preceptor_troops_choices",
                "bko_preceptor_troops_success_knights",
                "{=bko_req_knights_txt}Requisition 3x Steel Lily Knights (Costs 45 Favor, 1,500 Gold - Requires Chapter Tier 2)",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;
                    var data = GetChapterData(settlement);
                    if (data == null || data.ChapterTier < 2) return false;

                    int favor = GetOrderFavor(order.Id);
                    return favor >= 45 && Hero.MainHero.Gold >= 1500;
                },
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return;

                    AddOrderFavor(order.Id, -45);
                    GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, 1500, true);
                    CharacterObject? knight = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");
                    if (knight != null)
                    {
                        MobileParty.MainParty.MemberRoster.AddToCounts(knight, 3);
                    }
                }
            );

            starter.AddDialogLine(
                "bko_preceptor_troops_success_knights",
                "bko_preceptor_troops_success_knights",
                "bko_preceptor_options",
                "{=bko_req_knights_done}Three of our finest lances have taken the oath to ride at your command. May their charges break every enemy line in your path!",
                null,
                null
            );

            // Requisizione 5 Baluardi (30 Favore, 1000 Oro)
            starter.AddPlayerLine(
                "bko_req_bulwarks",
                "bko_preceptor_troops_choices",
                "bko_preceptor_troops_success_bulwarks",
                "{=bko_req_bulwarks_txt}Requisition 5x Steel Lily Bulwarks (Costs 30 Favor, 1,000 Gold)",
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return false;

                    int favor = GetOrderFavor(order.Id);
                    return favor >= 30 && Hero.MainHero.Gold >= 1000;
                },
                () =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var order = GetChapterOrder(settlement);
                    if (order == null) return;

                    AddOrderFavor(order.Id, -30);
                    GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, 1000, true);
                    CharacterObject? bulwark = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_bulwark");
                    if (bulwark != null)
                    {
                        MobileParty.MainParty.MemberRoster.AddToCounts(bulwark, 5);
                    }
                }
            );

            starter.AddDialogLine(
                "bko_preceptor_troops_success_bulwarks",
                "bko_preceptor_troops_success_bulwarks",
                "bko_preceptor_options",
                "{=bko_req_bulwarks_done}Five stalwart Bulwarks have joined your company. Their paveses and pikes shall not waver!",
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

            // Opzione 3: Compiti & Prove di Cavalleria
            starter.AddPlayerLine(
                "bko_preceptor_ask_tasks",
                "bko_preceptor_options",
                "bko_preceptor_tasks_resp",
                "{=bko_dialog_tasks}Do you have any chivalric tasks or trials for me to prove my devotion?",
                null,
                null
            );

            starter.AddDialogLine(
                "bko_preceptor_tasks_resp",
                "bko_preceptor_tasks_resp",
                "bko_preceptor_options",
                "{=bko_dialog_tasks_resp}Our order honors deeds of chivalry and martial glory:\n- Clear bandit hideouts threatening our lands (+25 Favor)\n- Triumph in tournaments held in our city (+20 Favor)\n- Tithe warhorses to our stables (+15 Favor for 3 mounts)\n- Turn over captive outlaws to our justice (+10 Favor for 5 captives)\nAs your standing grows, you may requisition sworn battle brothers to fight under your banner.",
                null,
                null
            );

            // Donazione Cavalli da Guerra (+15 Favore per 3 cavalli)
            starter.AddPlayerLine(
                "bko_tithe_horses",
                "bko_preceptor_options",
                "bko_tithe_horses_success",
                "{=bko_tithe_horses_txt}I wish to tithe 3 warhorses to the Order's stables. (Grants +15 Favor)",
                () =>
                {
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

                    AddOrderFavor(order.Id, 15);
                    MBTextManager.SetTextVariable("BKO_FAVOR_TEXT", $"{GetOrderFavor(order.Id)} Favor");
                }
            );

            starter.AddDialogLine(
                "bko_tithe_horses_success",
                "bko_tithe_horses_success",
                "bko_preceptor_options",
                "{=bko_tithe_horses_resp}The Chapter gratefully accepts these noble warhorses! Our knights shall ride them into glory. (+15 Favor)",
                null,
                null
            );

            // Consegna Prigionieri Fuorilegge (+10 Favore per 5 prigionieri)
            starter.AddPlayerLine(
                "bko_redeem_prisoners",
                "bko_preceptor_options",
                "bko_redeem_prisoners_success",
                "{=bko_redeem_prisoners_txt}I turn over 5 captive outlaws to the Order's justice. (Grants +10 Favor)",
                () =>
                {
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

                    AddOrderFavor(order.Id, 10);
                    MBTextManager.SetTextVariable("BKO_FAVOR_TEXT", $"{GetOrderFavor(order.Id)} Favor");
                }
            );

            starter.AddDialogLine(
                "bko_redeem_prisoners_success",
                "bko_redeem_prisoners_success",
                "bko_preceptor_options",
                "{=bko_redeem_prisoners_resp}The Chapter shall see justice served to these malefactors. You have done the realm a noble service, {PLAYER_TITLE}. (+10 Favor)",
                null,
                null
            );

            // Opzione 4: Congedo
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
                int favor = order != null ? GetOrderFavor(order.Id) : 0;
                MBTextManager.SetTextVariable("PLAYER_TITLE", Hero.MainHero.IsFemale ? "my Lady" : "my Lord");
                MBTextManager.SetTextVariable("BKO_FAVOR_TEXT", $"{favor} Favor");
                return true;
            }

            return false;
        }

        #endregion
    }
}
