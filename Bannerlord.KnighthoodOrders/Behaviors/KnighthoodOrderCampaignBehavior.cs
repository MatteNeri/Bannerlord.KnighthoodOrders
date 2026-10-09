using System;
using System.Collections.Generic;
using System.Text;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Services;
using Bannerlord.KnighthoodOrders.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Behaviors
{
    public class KnighthoodOrderCampaignBehavior : CampaignBehaviorBase
    {
        private Dictionary<string, SettlementChapterData> _chapters = new();

        public static KnighthoodOrderCampaignBehavior? Current { get; private set; }

        public KnighthoodOrderCampaignBehavior()
        {
            Current = this;
        }

        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
            CampaignEvents.DailyTickSettlementEvent.AddNonSerializedListener(this, OnDailyTickSettlement);
        }

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("_chapters", ref _chapters);
            if (_chapters == null)
            {
                _chapters = new Dictionary<string, SettlementChapterData>();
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

        public void FoundChapter(Settlement settlement, KnighthoodOrder order)
        {
            if (settlement == null || order == null) return;

            var data = new SettlementChapterData(order.Id, 1);
            _chapters[settlement.StringId] = data;

            Debug.Print($"[BKO] Fondato Capitolo di '{order.Id}' a '{settlement.Name}' (Tier 1).");
            InformationManager.DisplayMessage(new InformationMessage(
                $"Chapter of {order.Name} has been established in {settlement.Name}!",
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

            Debug.Print($"[BKO] Capitolo di '{order.Id}' a '{settlement.Name}' potenziato a Tier {nextTier}.");
            InformationManager.DisplayMessage(new InformationMessage(
                $"The Chapter of {order.Name} in {settlement.Name} has been upgraded to Tier {nextTier}!",
                Color.FromUint(0xFF33CC33)));
            return true;
        }

        #endregion

        #region Daily Tick Processing (Milestone 5: Training Queue)

        private void OnDailyTickSettlement(Settlement settlement)
        {
            if (settlement == null || (!settlement.IsTown && !settlement.IsCastle)) return;

            var data = GetChapterData(settlement);
            if (data == null || data.TrainingQueue == null || data.TrainingQueue.Count == 0) return;

            var completedBatches = new List<OrderTrainingBatch>();
            foreach (var batch in data.TrainingQueue)
            {
                if (batch.IsCompleted)
                {
                    completedBatches.Add(batch);
                }
            }

            if (completedBatches.Count == 0) return;

            // Assicura l'esistenza del gruppo guarnigione nel feudo
            if (settlement.Town.GarrisonParty == null)
            {
                settlement.AddGarrisonParty();
            }

            var order = KnighthoodOrderManager.Instance.GetOrderById(data.OrderId);
            string orderName = order?.Name.ToString() ?? "Knighthood Order";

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

                Debug.Print($"[BKO] {batch.Count}x {troopName} completati e aggiunti alla guarnigione di {settlement.Name}.");
            }
        }

        #endregion

        #region Game Menu Ingestion

        private void OnSessionLaunched(CampaignGameStarter starter)
        {
            AddSettlementMenuOptions(starter, "town");
            AddSettlementMenuOptions(starter, "castle");

            AddEstablishChapterSubmenu(starter);
            AddManageChapterSubmenu(starter);
            AddDonateTroopsSubmenu(starter);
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
                4 // Indice dopo le opzioni principali
            );

            // Opzione 2: Gestire capitolo esistente (se il feudo ha già un capitolo)
            starter.AddGameMenuOption(
                menuId,
                $"{menuId}_bko_manage_chapter",
                "{=bko_manage_chapter}{BKO_ORDER_MENU_TEXT}",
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

                    MBTextManager.SetTextVariable("BKO_ORDER_MENU_TEXT", $"Knighthood Order: {orderName} (Tier {tier})");
                    return true;
                },
                args =>
                {
                    GameMenu.SwitchToMenu("bko_manage_chapter_menu");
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
                        GameMenu.SwitchToMenu("bko_manage_chapter_menu");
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

        private void AddManageChapterSubmenu(CampaignGameStarter starter)
        {
            starter.AddGameMenu(
                "bko_manage_chapter_menu",
                "{=bko_manage_menu_desc}{BKO_CHAPTER_INFO_TEXT}",
                args =>
                {
                    args.MenuTitle = new TextObject("{=bko_manage_title}Knighthood Order Chapter");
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
                        args.Tooltip = new TextObject($"Upgrading will expand the chapter's capacity and allow elite recruitment.");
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

            // Opzione di ritorno al feudo
            starter.AddGameMenuOption(
                "bko_manage_chapter_menu",
                "bko_manage_leave",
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

            // Generazione dinamica delle opzioni per ciascun Ordine e Truppa definita
            foreach (var order in KnighthoodOrderManager.Instance.Orders)
            {
                if (!order.CanFoundChapter || order.IsLandless) continue;

                var capturedOrder = order;

                foreach (var troopDef in order.Troops)
                {
                    var capturedTroopDef = troopDef;

                    // Opzione 1: Addestra 1 recluta
                    AddTroopDonationOption(starter, capturedOrder, capturedTroopDef, 1);

                    // Opzione 2: Addestra 5 reclute
                    AddTroopDonationOption(starter, capturedOrder, capturedTroopDef, 5);

                    // Opzione 3: Addestra tutte le reclute disponibili
                    AddTroopDonationOption(starter, capturedOrder, capturedTroopDef, -1);
                }
            }

            // Opzione di ritorno alla gestione capitolo
            starter.AddGameMenuOption(
                "bko_donate_troops_menu",
                "bko_donate_leave",
                "{=bko_return_chapter}Return to Chapter Management",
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

                    // 1. Verifica requisito di Chapter Tier
                    if (data.ChapterTier < troopDef.MinChapterTier)
                    {
                        if (amountType != 1) return false;

                        string roleName = !string.IsNullOrEmpty(troopDef.Role) ? troopDef.Role : troopDef.Id;
                        MBTextManager.SetTextVariable(textVarKey, $"Train {roleName} (Locked - Requires Chapter Tier {troopDef.MinChapterTier})");
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject($"This elite unit requires Chapter Tier {troopDef.MinChapterTier}. Your current Chapter is Tier {data.ChapterTier}.");
                        return true;
                    }

                    // 2. Risolvi le truppe base idonee presenti nel party del giocatore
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

                    // 3. Determina la quantità effettiva da addestrare
                    int countToTrain = 0;
                    if (amountType == 1)
                    {
                        countToTrain = 1;
                    }
                    else if (amountType == 5)
                    {
                        if (totalAvailable < 5) return false;
                        countToTrain = 5;
                    }
                    else if (amountType == -1) // All
                    {
                        if (totalAvailable <= 1 || totalAvailable == 5) return false;
                        countToTrain = totalAvailable;
                    }

                    // 4. Calcolo costi con moltiplicatori MCM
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

                    // Detrazione risorse
                    if (totalGoldCost > 0) GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, totalGoldCost, true);
                    if (totalInfCost > 0) ChangeClanInfluenceAction.Apply(Clan.PlayerClan, -totalInfCost);

                    // Consumo truppe dal party del giocatore e inserimento nella coda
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
                Debug.Print($"[BKO] Donati {toTake}x {troop.Name} per l'addestramento in '{targetTroopId}'.");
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
    }
}
