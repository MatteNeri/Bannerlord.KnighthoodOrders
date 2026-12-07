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
        #region Game Menus & Chapterhouse Ingestion

        private void OnSessionLaunched(CampaignGameStarter starter)
        {
            OrderBannerService.ResetSessionCache();
            CustomOrderTrainingService.ResetTransientState();
            CustomOrderTrainingService.MigrateLegacyActiveTraining(_customOrder);
            CustomOrderRuntimeService.ApplyOrReset(_customOrder);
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
            SanitizeAllChapterPreceptors();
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
                    bool canFoundOrReestablishCko = !HasCustomOrder || CountCustomOrderChapters() == 0;
                    if (!HasChapterCardCapacity(Clan.PlayerClan) && !canFoundOrReestablishCko)
                    {
                        args.IsEnabled = false;
                        args.Tooltip = BkoText.T("bko_charter_fail_limit_reached", "Your clan has reached its chapter charter limit ({CURRENT}/{LIMIT}).", ("CURRENT", currentCards), ("LIMIT", cardLimit));
                        return true;
                    }

                    args.IsEnabled = true;
                    args.Tooltip = !HasCustomOrder
                        ? BkoText.T("bko_menu_grant_charter_or_cko_tooltip", "Grant a chapter charter to an existing order or found your personal Knighthood Order.")
                        : BkoText.T("bko_menu_grant_charter_tooltip", "Grant a chapter charter. Your clan holds {CURRENT}/{LIMIT} chapter sites.", ("CURRENT", currentCards), ("LIMIT", cardLimit));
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
                    ApplySettlementMenuBackground(args);
                    args.MenuTitle = new TextObject("{=bko_found_title}Grant a chapter charter");
                }
            );

            starter.AddGameMenuOption(
                "bko_establish_chapter_menu",
                "bko_found_custom_order",
                "{=bko_found_custom_order_opt}Found Personal Knighthood Order ({COST_GOLD} gold)",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null || HasCustomOrder) return false;

                    MBTextManager.SetTextVariable("COST_GOLD", CustomOrderConstants.FoundingGoldCost);
                    if (!CanFoundCustomOrderInSettlement(settlement, out string reason))
                    {
                        args.IsEnabled = false;
                        args.Tooltip = new TextObject("{=!}" + reason);
                    }
                    else
                    {
                        args.IsEnabled = true;
                        args.Tooltip = BkoText.T("bko_found_custom_order_tooltip",
                            "Establish your clan's own customizable knighthood order in this holding. Requires no clan tier or rank prerequisites.");
                    }
                    return true;
                },
                args =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null) return;
                    PromptAndFoundCustomOrder(settlement);
                }
            );

            starter.AddGameMenuOption(
                "bko_establish_chapter_menu",
                "bko_found_custom_order_chapter",
                "{=bko_found_custom_chapter_opt}Establish chapter for {BKO_CKO_OPT_NAME} ({COST_GOLD} gold, {COST_INF} influence)",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    var settlement = Settlement.CurrentSettlement;
                    if (settlement == null || _customOrder == null) return false;
                    var ckoOrder = KnighthoodOrderManager.Instance.GetOrderById(CustomOrderConstants.OrderId);
                    if (ckoOrder == null || !IsOrderEligibleForChapter(ckoOrder, settlement)) return false;

                    bool bypassLimit = CountCustomOrderChapters() == 0;
                    var failures = GetPlayerCharterRequirementFailures(settlement, ckoOrder, out int reqGold, out int reqInf, bypassChapterCardLimit: bypassLimit);
                    MBTextManager.SetTextVariable("BKO_CKO_OPT_NAME", _customOrder.OrderName);
                    MBTextManager.SetTextVariable("COST_GOLD", reqGold);
                    MBTextManager.SetTextVariable("COST_INF", reqInf);
                    if (failures.Count > 0)
                    {
                        args.IsEnabled = false;
                        args.Tooltip = BkoText.T("bko_menu_missing_requirements", "Missing requirements:\n- {FAILURES}", ("FAILURES", string.Join("\n- ", failures)));
                    }
                    else
                    {
                        args.IsEnabled = true;
                        args.Tooltip = ckoOrder.Description;
                    }
                    return true;
                },
                args =>
                {
                    var settlement = Settlement.CurrentSettlement;
                    var ckoOrder = KnighthoodOrderManager.Instance.GetOrderById(CustomOrderConstants.OrderId);
                    if (settlement == null || ckoOrder == null) return;
                    bool bypassLimit = CountCustomOrderChapters() == 0;
                    var failures = GetPlayerCharterRequirementFailures(settlement, ckoOrder, out int reqGold, out int reqInf, bypassChapterCardLimit: bypassLimit);
                    if (failures.Count > 0) return;
                    if (GrantCharter(settlement, ckoOrder, goldCost: reqGold, influenceCost: reqInf, bypassChapterCardLimit: bypassLimit))
                    {
                        if (bypassLimit && _customOrder != null)
                        {
                            _customOrder.HomeSettlementId = settlement.StringId;
                        }
                        InformationManager.DisplayMessage(new InformationMessage(
                            BkoText.S("bko_msg_charter_granted_success", "[Knighthood Orders] You granted a charter to {ORDER_NAME} in {SETTLEMENT_NAME}. The foundation project is active in settlement management.", ("ORDER_NAME", ckoOrder.Name), ("SETTLEMENT_NAME", settlement.Name)),
                            Color.FromUint(0xFF33CC33)));
                        ReturnToSettlementMenu();
                    }
                }
            );

            foreach (var order in KnighthoodOrderManager.Instance.Orders)
            {
                if (order.IsCustomPlayerOrder) continue;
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
                    ApplySettlementMenuBackground(args, settlement);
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
                        if (order.IsCustomPlayerOrder)
                        {
                            sb.AppendLine(BkoText.S("bko_menu_ch_cko_line", "Personal Clan Order · You are Grandmaster Founder"));
                        }
                        else if (isMember)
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
                    if (order == null || order.IsCustomPlayerOrder || !IsMember(order.Id)) return false;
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
                        if (settlement == null || order == null || order.IsCustomPlayerOrder || !CanAccessChapterServices(order)) return false;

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
                    if (settlement == null || order == null || order.IsCustomPlayerOrder || !CanAccessChapterServices(order)) return false;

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
                    args =>
                    {
                        args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                        var ord = GetChapterOrder(Settlement.CurrentSettlement);
                        if (ord == null) return false;
                        // I CKO usano la schermata dedicata 'Order Armory & Doctrine', mai la vecchia armeria storica.
                        if (!recruit && ord.IsCustomPlayerOrder) return false;
                        return true;
                    },
                    args => OrderServiceScreen.Open(this, recruit));
            }

            starter.AddGameMenuOption(
                "bko_chapterhouse_menu",
                "bko_chapterhouse_cko_armory",
                "{=bko_cko_armory_menu_opt}Order Armory & Doctrine",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    var ord = GetChapterOrder(Settlement.CurrentSettlement);
                    return ord != null && ord.IsCustomPlayerOrder;
                },
                args =>
                {
                    CustomOrderArmoryScreen.Open(this);
                }
            );

            starter.AddGameMenuOption(
                "bko_chapterhouse_menu",
                "bko_chapterhouse_cko_banner",
                "{=bko_cko_customize_banner_opt}Customize Order Banner & Livery",
                args =>
                {
                    args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
                    var ord = GetChapterOrder(Settlement.CurrentSettlement);
                    return ord != null && ord.IsCustomPlayerOrder;
                },
                args =>
                {
                    OpenCustomOrderBannerEditor();
                }
            );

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
                    ApplySettlementMenuBackground(args, settlement);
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
                    ApplySettlementMenuBackground(args, settlement);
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
                args => ApplySettlementMenuBackground(args),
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

        private static void ApplySettlementMenuBackground(MenuCallbackArgs args, Settlement? settlement = null)
        {
            var target = settlement ?? Settlement.CurrentSettlement;
            string? meshName = target?.SettlementComponent?.WaitMeshName;
            if (!string.IsNullOrEmpty(meshName))
            {
                args.MenuContext?.SetBackgroundMeshName(meshName);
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
