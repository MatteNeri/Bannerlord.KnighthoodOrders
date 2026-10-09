using System;
using System.Collections.Generic;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Services;
using Bannerlord.KnighthoodOrders.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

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
        }

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("_chapters", ref _chapters);
            if (_chapters == null)
            {
                _chapters = new Dictionary<string, SettlementChapterData>();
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

        #region Game Menu Ingestion

        private void OnSessionLaunched(CampaignGameStarter starter)
        {
            AddSettlementMenuOptions(starter, "town");
            AddSettlementMenuOptions(starter, "castle");

            AddEstablishChapterSubmenu(starter);
            AddManageChapterSubmenu(starter);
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

            // Genera dinamicamente le opzioni per ciascun ordine disponibile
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

                        // Calcolo costi con moltiplicatori MCM
                        var settings = KnighthoodOrderSettings.Instance;
                        float goldMult = settings?.FoundingGoldCostMultiplier ?? 1.0f;
                        float infMult = settings?.FoundingInfluenceCostMultiplier ?? 1.0f;

                        int reqGold = (int)(capturedOrder.Requirements.GoldCost * goldMult);
                        int reqInf = (int)(capturedOrder.Requirements.InfluenceCost * infMult);

                        MBTextManager.SetTextVariable("ORDER_NAME", capturedOrder.Name);
                        MBTextManager.SetTextVariable("COST_GOLD", reqGold);
                        MBTextManager.SetTextVariable("COST_INF", reqInf);

                        // Verifica requisiti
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

                        // Detrazione risorse
                        if (reqGold > 0) GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, reqGold, true);
                        if (reqInf > 0) ChangeClanInfluenceAction.Apply(Clan.PlayerClan, -reqInf);

                        FoundChapter(settlement, capturedOrder);
                        GameMenu.SwitchToMenu("bko_manage_chapter_menu");
                    }
                );
            }

            // Opzione di ritorno al feudo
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

                    string desc = $"{orderName} Chapter (Tier {tier})\n\n" +
                                  $"Founded: {data?.FoundingDate.ToString()}\n" +
                                  $"Security Bonus: +{order?.Effects.SecurityBonus:0.0}/day\n" +
                                  $"Garrison Training: +{order?.Effects.GarrisonXpBonus} XP/day\n" +
                                  $"Food Drain: -{order?.Effects.FoodDrain:0.0}/day\n" +
                                  $"Tax Reduction: {order?.Effects.TaxPenaltyPercentage * 100:0}%\n";

                    MBTextManager.SetTextVariable("BKO_CHAPTER_INFO_TEXT", desc);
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

            // Opzione: Donazione Truppe (Anteprima per Milestone 5)
            starter.AddGameMenuOption(
                "bko_manage_chapter_menu",
                "bko_donate_troops_preview",
                "{=bko_donate_preview}Convert Troops to Order Champions (Unlocks in Phase 2)",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    args.IsEnabled = false;
                    args.Tooltip = new TextObject("{=bko_donate_hint}Troop conversion and training queue will be implemented in Milestone 5.");
                    return true;
                },
                args => { }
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
