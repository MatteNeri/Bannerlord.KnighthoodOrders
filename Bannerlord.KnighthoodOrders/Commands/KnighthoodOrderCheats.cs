using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Services;
using Bannerlord.KnighthoodOrders.Quests;
using Bannerlord.KnighthoodOrders.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Commands
{
    public static class KnighthoodOrderCheats
    {
        private const string GroupName = "bko";

        #region Helper Resolution Methods

        private static bool CheckCampaign(out string error)
        {
            if (Campaign.Current == null)
            {
                error = "Error: Campaign is not currently loaded.";
                return false;
            }
            if (KnighthoodOrderCampaignBehavior.Current == null)
            {
                error = "Error: KnighthoodOrderCampaignBehavior is not initialized.";
                return false;
            }
            error = string.Empty;
            return true;
        }

        private static KnighthoodOrder? ResolveOrder(string? query)
        {
            var orders = KnighthoodOrderManager.Instance.Orders;
            if (orders == null || orders.Count == 0) return null;

            if (string.IsNullOrWhiteSpace(query))
            {
                // Fallback: se siamo in un insediamento con capitolo, usa quell'ordine
                var currentSettlement = Settlement.CurrentSettlement ?? Hero.MainHero.CurrentSettlement;
                if (currentSettlement != null)
                {
                    var chapterOrder = KnighthoodOrderCampaignBehavior.Current?.GetChapterOrder(currentSettlement);
                    if (chapterOrder != null) return chapterOrder;
                }
                return orders.FirstOrDefault();
            }

            // 1. Corrispondenza esatta Id
            var match = KnighthoodOrderManager.Instance.GetOrderById(query!);
            if (match != null) return match;

            // 2. Corrispondenza parziale Id o Nome
            return orders.FirstOrDefault(o =>
                o.Id.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                o.Name.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static Settlement? ResolveSettlement(string? query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return Settlement.CurrentSettlement
                    ?? Hero.MainHero.CurrentSettlement
                    ?? Hero.MainHero.HomeSettlement
                    ?? Clan.PlayerClan?.Settlements?.FirstOrDefault()
                    ?? Town.AllTowns.FirstOrDefault()?.Settlement;
            }

            // 1. Corrispondenza esatta Id
            var direct = Settlement.Find(query);
            if (direct != null) return direct;

            // 2. Corrispondenza esatta o parziale StringId / Nome
            var byName = Settlement.All.FirstOrDefault(s =>
                s.StringId.Equals(query, StringComparison.OrdinalIgnoreCase) ||
                s.Name.ToString().Equals(query, StringComparison.OrdinalIgnoreCase));
            if (byName != null) return byName;

            return Settlement.All.FirstOrDefault(s =>
                s.StringId.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                s.Name.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        #endregion

        #region Console Commands

        [CommandLineFunctionality.CommandLineArgumentFunction("help", GroupName)]
        public static string Help(List<string> strings)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== Knighthood Orders (BKO) Developer Console Commands ===");
            sb.AppendLine("bko.list_orders               - List all registered orders and their properties");
            sb.AppendLine("bko.list_chapters             - List all active/constructed chapters across Calradia");
            sb.AppendLine("bko.info [order_id]           - Show player rank, rank points, quotas, and quests");
            sb.AppendLine("bko.organization_info <order_id> - Read organization clan, Grandmaster, parties, flags, and relation");
            sb.AppendLine("bko.validate_organizations [order_id] - Check organization invariants without repairing state");
            sb.AppendLine("bko.validate_equipment [order_id] - Check loaded items/ammunition and log equipment without changing state");
            sb.AppendLine("bko.debug <on|off|status>     - Set or inspect campaign diagnostics logging");
            sb.AppendLine("bko.test_grandmaster_death <order_id> <old_age|remove> - Test succession through the game's real death action (test campaigns only)");
            sb.AppendLine("bko.add_relation <order> <num>- Add or subtract relation with order's Grandmaster (-100 to 100)");
            sb.AppendLine("bko.set_relation <order> <num>- Set exact relation with order's Grandmaster");
            sb.AppendLine("bko.set_rank <order> <rank>   - Set player rank: outsider, laybrother, knightbrother, commander, grandmaster");
            sb.AppendLine("bko.reset_investiture <order> - Reset celebrated rank to re-trigger investiture ceremony");
            sb.AppendLine("bko.found_chapter <order> [settlement] - Instantly establish a Tier 1 Chapter (spawns Preceptor & building)");
            sb.AppendLine("bko.grant_charter <order> [settlement] - Grant charter and begin Tier 0 construction project");
            sb.AppendLine("bko.upgrade_chapter [settlement]       - Upgrade chapter by 1 tier (up to Tier 3)");
            sb.AppendLine("bko.remove_chapter [settlement]        - Remove chapter and building from settlement");
            sb.AppendLine("bko.spawn_patrol <order> [settlement]  - Force spawn chapter vanguard patrol on map");
            sb.AppendLine("bko.spawn_roaming <order>              - Force spawn errant/roaming order company near player");
            sb.AppendLine("bko.start_quest <order> [type]         - Force start quest: deserters, message, hideout, armory, tournament, rival, oathbreaker, village, warhorse");
            sb.AppendLine("bko.complete_quest [order_id]          - Instantly complete active quest and claim reward");
            sb.AppendLine("bko.reset_cooldowns [order_id]         - Reset 21-day troop quotas");
            sb.AppendLine("bko.give_armory_item <order> <item_id|all> - Add sacred armory item(s) to player party");
            sb.AppendLine("bko.give_troops <order> <knights|squires> [count] - Add order troops to player party");
            sb.AppendLine("bko.simulate_siege_fall <devastate|pillage|mercy> [settlement] - Simulate siege aftermath on chapter");
            sb.AppendLine("bko.confirm_charter [settlement]       - Confirm charter of chapter (resolve decision)");
            sb.AppendLine("bko.expel_chapter [settlement]         - Expel chapter, seize 10,000 gold, spawn exiles (-30 Relation)");
            sb.AppendLine("bko.ai_evaluate               - Trigger immediate AI chapter evaluation pass across Calradia");
            sb.AppendLine("bko.init_kingdom_chapters [force] - Establish 1 starting Tier 1 chapter per kingdom capital based on ruler culture");
            return sb.ToString();
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("organization_info", GroupName)]
        public static string OrganizationInfo(List<string> strings)
        {
            if (!CheckCampaign(out string error)) return error;
            if (strings.Count != 1) return "Usage: bko.organization_info <exact_order_id>";

            KnighthoodOrder? order = KnighthoodOrderManager.Instance.GetOrderById(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found. Use its exact order_id.";

            return KnighthoodOrderCampaignBehavior.Current!.GetOrganizationInfo(order);
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("validate_organizations", GroupName)]
        public static string ValidateOrganizations(List<string> strings)
        {
            if (!CheckCampaign(out string error)) return error;
            if (strings.Count > 1) return "Usage: bko.validate_organizations [exact_order_id]";

            KnighthoodOrder? order = null;
            if (strings.Count == 1)
            {
                order = KnighthoodOrderManager.Instance.GetOrderById(strings[0]);
                if (order == null) return $"Order '{strings[0]}' not found. Use its exact order_id.";
            }

            IReadOnlyList<string> failures = KnighthoodOrderCampaignBehavior.Current!.ValidateOrderOrganizations(order);
            if (failures.Count == 0) return "PASS: all registered organizations satisfy the current invariants.";

            var sb = new StringBuilder();
            sb.AppendLine($"FAIL: {failures.Count} organization invariant(s) failed:");
            foreach (string failure in failures) sb.AppendLine($"- {failure}");
            return sb.ToString().TrimEnd();
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("validate_equipment", GroupName)]
        public static string ValidateEquipment(List<string> strings)
        {
            if (!CheckCampaign(out string error)) return error;
            if (strings.Count > 1) return "Usage: bko.validate_equipment [exact_order_id]";

            KnighthoodOrder? selected = strings.Count == 1
                ? KnighthoodOrderManager.Instance.GetOrderById(strings[0]) : null;
            if (strings.Count == 1 && selected == null)
                return $"Order '{strings[0]}' not found. Use its exact order_id.";

            var failures = new List<string>();
            int checkedOrders = 0;
            foreach (KnighthoodOrder order in KnighthoodOrderManager.Instance.Orders)
            {
                if (selected != null && order.Id != selected.Id) continue;
                checkedOrders++;
                failures.AddRange(OrderEquipmentDiagnostics.ValidateOrder(order)
                    .Select(failure => $"[{order.Id}] {failure}"));
            }
            if (checkedOrders == 0) return "No registered orders to inspect.";
            if (failures.Count == 0)
                return $"PASS: checked loaded equipment for {checkedOrders} order(s). Enable bko.debug on before this command to record slots and statistics.";
            return $"FAIL: {failures.Count} equipment issue(s):\n" + string.Join("\n", failures);
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("debug", GroupName)]
        public static string Debug(List<string> strings)
        {
            if (strings.Count != 1) return "Usage: bko.debug <on|off|status>";

            string action = strings[0].Trim().ToLowerInvariant();
            KnighthoodOrderSettings? settings = KnighthoodOrderSettings.Instance;
            if (action == "status")
            {
                return $"Campaign diagnostics: {(settings?.EnableDebugLogging == true ? "ON" : "OFF")}; log: {CampaignDiagnosticsLogger.OutputPath}";
            }
            if (action != "on" && action != "off") return "Usage: bko.debug <on|off|status>";
            if (settings == null) return "Knighthood Order settings are not initialized.";

            settings.EnableDebugLogging = action == "on";
            CampaignDiagnosticsLogger.Log("test_command_completed", new
            {
                command = "debug",
                enabled = settings.EnableDebugLogging,
                path = CampaignDiagnosticsLogger.OutputPath
            });
            return $"Campaign diagnostics {(settings.EnableDebugLogging ? "enabled" : "disabled")}; log: {CampaignDiagnosticsLogger.OutputPath}";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("test_grandmaster_death", GroupName)]
        public static string TestGrandmasterDeath(List<string> strings)
        {
            if (!CheckCampaign(out string error)) return error;
            if (strings.Count != 2)
                return "Usage: bko.test_grandmaster_death <exact_order_id> <old_age|remove>. Test campaigns only; remove forces the game's removal death action.";

            KnighthoodOrder? order = KnighthoodOrderManager.Instance.GetOrderById(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found. Use its exact order_id.";
            string mode = strings[1].Trim().ToLowerInvariant();
            if (mode != "old_age" && mode != "remove") return "Mode must be old_age or remove.";

            CampaignDiagnosticsLogger.Log("test_command_started", new
            {
                command = "test_grandmaster_death",
                order = order.Id,
                mode,
                warning = "mutates campaign by killing the registered BKO Grandmaster"
            });
            string result = KnighthoodOrderCampaignBehavior.Current!.TestGrandmasterDeath(order, mode);
            CampaignDiagnosticsLogger.Log("test_command_completed", new
            {
                command = "test_grandmaster_death",
                order = order.Id,
                mode,
                result
            });
            return result;
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("list_orders", GroupName)]
        public static string ListOrders(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;

            var orders = KnighthoodOrderManager.Instance.Orders;
            if (orders == null || orders.Count == 0) return "No orders found in KnighthoodOrderManager.";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            var sb = new StringBuilder();
            sb.AppendLine($"=== Loaded Knighthood Orders ({orders.Count}) ===");
            foreach (var o in orders)
            {
                int progressionRank = behavior.GetPlayerProgressionRank(o.Id);
                var rank = behavior.GetPlayerOrderRank(o.Id);
                var gm = behavior.GetRegisteredGrandmaster(o);
                int rel = behavior.GetOrderRelation(o);
                string type = o.IsLandless ? "Landless" : "Chapter";
                int armoryCount = o.ArmoryItems?.Count ?? 0;
                sb.AppendLine($"- [{o.Id}] {o.Name} | Culture: {o.CultureId} | GM: {gm?.Name} (Rel: {rel}) | Type: {type} | Armory: {armoryCount} items | Player: Rank {progressionRank} ({behavior.GetRankTitle(rank)})");
            }
            return sb.ToString();
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("list_chapters", GroupName)]
        public static string ListChapters(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (behavior.Chapters.Count == 0) return "No chapters currently established across Calradia.";

            var sb = new StringBuilder();
            sb.AppendLine($"=== Active Chapters in Calradia ({behavior.Chapters.Count}) ===");
            foreach (var kvp in behavior.Chapters)
            {
                var settlement = Settlement.Find(kvp.Key);
                var order = KnighthoodOrderManager.Instance.GetOrderById(kvp.Value.OrderId);
                string settName = settlement?.Name?.ToString() ?? kvp.Key;
                string orderName = order?.Name?.ToString() ?? kvp.Value.OrderId;
                string owner = settlement?.OwnerClan?.Name?.ToString() ?? "Unknown";
                string state = kvp.Value.ChapterTier == 0 ? "Under Construction (Tier 0)" : $"Tier {kvp.Value.ChapterTier}";
                sb.AppendLine($"- {settName}: {orderName} [{state}] (Owner: {owner})");
            }
            return sb.ToString();
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("info", GroupName)]
        public static string OrderInfo(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            string? query = strings.Count > 0 ? strings[0] : null;
            var order = ResolveOrder(query);
            if (order == null) return $"Order '{query}' not found. Use 'bko.list_orders' to view valid order IDs.";

            int progressionRank = behavior.GetPlayerProgressionRank(order.Id);
            var rank = behavior.GetPlayerOrderRank(order.Id);
            int rankPoints = behavior.GetOrderRankPoints(order.Id);
            int knightsQuota = behavior.GetRemainingKnightsQuota(order.Id);
            int bulwarksQuota = behavior.GetRemainingBulwarksQuota(order.Id);
            int resetDays = behavior.GetDaysUntilQuotaReset(order.Id);

            var activeQuest = behavior.GetActiveOrderQuest(order.Id);

            var gm = behavior.GetRegisteredGrandmaster(order);
            int relation = behavior.GetOrderRelation(order);
            int reqRel = order.Requirements?.MinRelation ?? 15;

            var sb = new StringBuilder();
            sb.AppendLine($"=== Order Info: {order.Name} [{order.Id}] ===");
            sb.AppendLine($"Culture: {order.CultureId} | Landless: {order.IsLandless}");
            sb.AppendLine($"Grand Master: {gm?.Name?.ToString() ?? order.GrandmasterName} | Relation: {relation} (Founding req: {reqRel})");
            sb.AppendLine($"Rank: {behavior.GetRankTitle(rank)} (Rank {progressionRank}/10) | Rank Points: {rankPoints}");
            sb.AppendLine($"Seasonal Quotas: {knightsQuota} Knights, {bulwarksQuota} Squires remaining (Reset in {resetDays} days)");
            var activeQuests = behavior.GetActiveOrderQuests(order.Id);
            if (activeQuests.Count > 0)
            {
                sb.AppendLine($"Active Quests ({activeQuests.Count}):");
                foreach (var q in activeQuests)
                {
                    sb.AppendLine($"  - {q.Title} (Type: {q.QuestType}, Done: {q.IsObjectiveCompleted}, Days: {Math.Max(1, (int)q.QuestDueTime.RemainingDaysFromNow)})");
                }
            }
            else
            {
                sb.AppendLine("Active Quests: None");
            }

            var chapters = behavior.Chapters.Where(c => c.Value.OrderId == order.Id).ToList();
            sb.AppendLine($"Chapters ({chapters.Count}): {(chapters.Count > 0 ? string.Join(", ", chapters.Select(c => $"{Settlement.Find(c.Key)?.Name?.ToString() ?? c.Key} (T{c.Value.ChapterTier})")) : "None")}");

            return sb.ToString();
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("add_relation", GroupName)]
        public static string AddRelation(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            if (strings.Count < 2) return "Usage: bko.add_relation <order_id> <amount>";

            var order = ResolveOrder(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found.";

            if (!int.TryParse(strings[1], out int amount)) return "Invalid amount integer.";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            behavior.ChangeOrderRelation(order, amount);
            var gm = behavior.GetOrCreateGrandmaster(order);
            int newRel = behavior.GetOrderRelation(order);
            return $"Success: Changed relation with {order.Name} (Grandmaster {gm?.Name}) by {amount}. Current: {newRel}.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("set_relation", GroupName)]
        public static string SetRelation(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            if (strings.Count < 2) return "Usage: bko.set_relation <order_id> <amount>";

            var order = ResolveOrder(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found.";

            if (!int.TryParse(strings[1], out int amount)) return "Invalid amount integer (-100 to 100).";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            behavior.SetOrderRelation(order, amount);
            var gm = behavior.GetOrCreateGrandmaster(order);
            int newRel = behavior.GetOrderRelation(order);
            return $"Success: Relation with {order.Name} (Grandmaster {gm?.Name}) set to {newRel}.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("set_rank", GroupName)]
        public static string SetRank(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            if (strings.Count < 2) return "Usage: bko.set_rank <order_id> <0..10|outsider|initiate|laybrother|knightbrother|seniorknight|commander|grandmaster>";

            var order = ResolveOrder(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found.";

            int targetRank = -1;
            string rankStr = strings[1].ToLowerInvariant();
            if (int.TryParse(rankStr, out int parsedRank))
            {
                if (parsedRank >= 0 && parsedRank <= 10)
                {
                    targetRank = parsedRank;
                }
            }
            else if (rankStr == "outsider") targetRank = 0;
            else if (rankStr == "initiate" || rankStr == "novice") targetRank = 1;
            else if (rankStr == "laybrother" || rankStr == "lay" || rankStr == "retainer") targetRank = 2;
            else if (rankStr == "knightbrother" || rankStr == "knight") targetRank = 4;
            else if (rankStr == "seniorknight" || rankStr == "senior") targetRank = 6;
            else if (rankStr == "commander") targetRank = 8;
            else if (rankStr == "grandmaster" || rankStr == "gm" || rankStr == "paladin") targetRank = 10;

            if (targetRank < 0)
                return "Invalid rank. Specify 0..10 or title (outsider, initiate, laybrother, knightbrother, seniorknight, commander, grandmaster).";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            behavior.SetPlayerRank(order.Id, targetRank);
            return $"Success: Set rank of {order.Name} to Rank {targetRank} ({behavior.GetRankTitle(targetRank)}).";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("reset_investiture", GroupName)]
        public static string ResetInvestiture(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            if (strings.Count < 1) return "Usage: bko.reset_investiture <order_id>";

            var order = ResolveOrder(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found.";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            behavior.ResetCelebratedRank(order.Id);
            var rank = behavior.GetPlayerOrderRank(order.Id);
            return $"Success: Reset celebrated rank for {order.Name}. Next conversation with Preceptor will trigger solemn investiture ceremony for {rank}!";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("found_chapter", GroupName)]
        public static string FoundChapter(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            if (strings.Count < 1) return "Usage: bko.found_chapter <order_id> [settlement]";

            var order = ResolveOrder(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found.";

            string? settArg = strings.Count > 1 ? strings[1] : null;
            var settlement = ResolveSettlement(settArg);
            if (settlement == null) return "No valid settlement found or specified.";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            return behavior.FoundChapter(settlement, order)
                ? $"Success: Founded Chapter of {order.Name} in {settlement.Name} (Tier 1). Preceptor and building active."
                : $"Could not found Chapter of {order.Name} in {settlement.Name}: the order, settlement, or clan is not eligible, or the chapter limit is reached.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("grant_charter", GroupName)]
        public static string GrantCharter(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            if (strings.Count < 1) return "Usage: bko.grant_charter <order_id> [settlement]";

            var order = ResolveOrder(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found.";

            string? settArg = strings.Count > 1 ? strings[1] : null;
            var settlement = ResolveSettlement(settArg);
            if (settlement == null) return "No valid settlement found or specified.";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            return behavior.GrantCharter(settlement, order)
                ? $"Success: Granted charter for {order.Name} in {settlement.Name}. Construction project (Tier 0) added to Settlement Management queue."
                : $"Could not grant charter for {order.Name} in {settlement.Name}: the order, settlement, or clan is not eligible, or the chapter limit is reached.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("upgrade_chapter", GroupName)]
        public static string UpgradeChapter(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;

            string? settArg = strings.Count > 0 ? strings[0] : null;
            var settlement = ResolveSettlement(settArg);
            if (settlement == null) return "No valid settlement found or specified.";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            var data = behavior.GetChapterData(settlement);
            if (data == null) return $"{settlement.Name} does not currently have a chapter.";

            if (data.ChapterTier >= 3) return $"Chapter in {settlement.Name} is already at maximum Tier (3).";

            bool upgraded = behavior.UpgradeChapter(settlement);
            return upgraded ? $"Success: Upgraded chapter in {settlement.Name} to Tier {data.ChapterTier}." : "Failed to upgrade chapter.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("remove_chapter", GroupName)]
        public static string RemoveChapter(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;

            string? settArg = strings.Count > 0 ? strings[0] : null;
            var settlement = ResolveSettlement(settArg);
            if (settlement == null) return "No valid settlement found or specified.";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            bool removed = behavior.RemoveChapter(settlement);
            return removed ? $"Success: Removed chapter and building from {settlement.Name}." : $"No chapter existed in {settlement.Name}.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("spawn_patrol", GroupName)]
        public static string SpawnPatrol(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            if (strings.Count < 1) return "Usage: bko.spawn_patrol <order_id> [settlement]";

            var order = ResolveOrder(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found.";

            string? settArg = strings.Count > 1 ? strings[1] : null;
            var settlement = ResolveSettlement(settArg);
            if (settlement == null) return "No valid settlement found or specified.";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            var party = behavior.ForceSpawnChapterPatrol(settlement, order);
            return party != null ? $"Success: Spawned vanguard patrol '{party.Name}' for {order.Name} near {settlement.Name}." : "Failed to spawn patrol party.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("spawn_roaming", GroupName)]
        public static string SpawnRoaming(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            if (strings.Count < 1) return "Usage: bko.spawn_roaming <order_id>";

            var order = ResolveOrder(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found.";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            var party = behavior.ForceSpawnRoamingParty(order);
            return party != null
                ? $"Success: Spawned errant company '{party.Name}' for {order.Name} at {party.HomeSettlement?.Name.ToString() ?? "unknown settlement"} (position {party.GetPosition2D}); target: {party.TargetSettlement?.Name.ToString() ?? "none"}."
                : "Failed to spawn roaming party near the player; no reachable settlement may be available.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("start_quest", GroupName)]
        public static string StartQuest(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            if (strings.Count < 1) return "Usage: bko.start_quest <order_id> [deserters|message|hideout|armory|tournament|rival|oathbreaker|village|warhorse]";

            var order = ResolveOrder(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found.";

            OrderQuestType type = OrderQuestType.PurgeOutlawHost;
            if (strings.Count > 1)
            {
                string tStr = strings[1].ToLowerInvariant();
                if (tStr.StartsWith("deserter") || tStr == "1") type = OrderQuestType.PurgeOutlawHost;
                else if (tStr.StartsWith("mess") || tStr == "2") type = OrderQuestType.DeliverMessage;
                else if (tStr.StartsWith("hide") || tStr == "lair" || tStr == "3") type = OrderQuestType.ClearHideout;
                else if (tStr.StartsWith("arm") || tStr == "4") type = OrderQuestType.ArmoryDelivery;
                else if (tStr.StartsWith("tourn") || tStr == "5") type = OrderQuestType.TournamentChampion;
                else if (tStr.StartsWith("rival") || tStr == "6") type = OrderQuestType.RivalTrialOfHonor;
                else if (tStr.StartsWith("oath") || tStr == "renegade" || tStr == "7") type = OrderQuestType.HuntOathbreaker;
                else if (tStr.StartsWith("vill") || tStr == "relief" || tStr == "8") type = OrderQuestType.VillageRelief;
                else if (tStr.StartsWith("horse") || tStr == "warhorse" || tStr == "mount" || tStr == "9") type = OrderQuestType.WarhorseDelivery;
            }

            var settlement = Settlement.CurrentSettlement ?? Hero.MainHero.CurrentSettlement ?? Settlement.All.FirstOrDefault(s => s.IsTown);
            if (settlement == null) return "No valid settlement found.";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            var quest = behavior.ForceStartQuest(order, settlement, type);
            return quest != null ? $"Success: Started quest '{quest.Title}' for {order.Name} (Type: {type})." : "Failed to start quest.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("complete_quest", GroupName)]
        public static string CompleteQuest(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;

            string? query = strings.Count > 0 ? strings[0] : null;
            var order = ResolveOrder(query);
            if (order == null) return "Specify an order_id or ensure a chapter order is nearby.";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            bool completed = behavior.ForceCompleteActiveQuest(order.Id);
            return completed ? $"Success: Completed active quest for {order.Name}! Rewards granted." : $"No active quest found for {order.Name}.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("reset_cooldowns", GroupName)]
        public static string ResetCooldowns(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (strings.Count < 1)
            {
                foreach (var o in KnighthoodOrderManager.Instance.Orders)
                {
                    behavior.ResetTitheCooldowns(o.Id);
                }
                return "Success: Reset tithe cooldowns (horses/prisoners) and requisition quotas for ALL orders.";
            }

            var order = ResolveOrder(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found.";

            behavior.ResetTitheCooldowns(order.Id);
            return $"Success: Reset tithe cooldowns and requisition quotas for {order.Name}.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("give_armory_item", GroupName)]
        public static string GiveArmoryItem(List<string> strings)
        {
            if (strings.Count < 2) return "Usage: bko.give_armory_item <order_id> <item_id|all>";

            var order = ResolveOrder(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found.";

            if (order.ArmoryItems == null || order.ArmoryItems.Count == 0) return $"{order.Name} has no armory items configured.";

            if (strings[1].Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                int added = 0;
                foreach (var armItem in order.ArmoryItems)
                {
                    var itemObj = MBObjectManager.Instance?.GetObject<ItemObject>(armItem.ItemId);
                    if (itemObj != null)
                    {
                        MobileParty.MainParty.ItemRoster.AddToCounts(itemObj, 1);
                        added++;
                    }
                }
                return $"Success: Added {added} armory items from {order.Name} to player party inventory.";
            }

            var targetArmItem = order.ArmoryItems.FirstOrDefault(i => i.ItemId.Equals(strings[1], StringComparison.OrdinalIgnoreCase));
            if (targetArmItem == null) return $"Armory item '{strings[1]}' not found in {order.Name}. Valid items: {string.Join(", ", order.ArmoryItems.Select(i => i.ItemId))}";

            var item = MBObjectManager.Instance?.GetObject<ItemObject>(targetArmItem.ItemId);
            if (item == null) return $"ItemObject '{targetArmItem.ItemId}' not found in game database.";

            MobileParty.MainParty.ItemRoster.AddToCounts(item, 1);
            return $"Success: Added 1x {item.Name} to player inventory.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("give_troops", GroupName)]
        public static string GiveTroops(List<string> strings)
        {
            if (strings.Count < 2) return "Usage: bko.give_troops <order_id> <knights|squires> [count]";

            bool isKnight = strings[1].StartsWith("knight", StringComparison.OrdinalIgnoreCase);
            bool isSquire = strings[1].StartsWith("squire", StringComparison.OrdinalIgnoreCase) ||
                            strings[1].StartsWith("bulwark", StringComparison.OrdinalIgnoreCase);
            if (!isKnight && !isSquire) return "Usage: bko.give_troops <order_id> <knights|squires> [count]";

            var order = ResolveOrder(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found.";

            int count = strings.Count > 2 && int.TryParse(strings[2], out int c) ? Math.Max(1, c) : 5;

            CharacterObject? troop = null;
            if (isKnight)
            {
                if (order.Troops.Count > 1) troop = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[1].Id);
                if (troop == null) troop = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_knight");
            }
            else
            {
                if (order.Troops.Count > 0) troop = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[0].Id);
                if (troop == null) troop = MBObjectManager.Instance?.GetObject<CharacterObject>("steel_lily_bulwark");
            }

            if (troop == null) return "Could not resolve troop object.";

            MobileParty.MainParty.MemberRoster.AddToCounts(troop, count);
            return $"Success: Added {count}x {troop.Name} to player party roster.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("ai_evaluate", GroupName)]
        public static string AiEvaluate(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            int initialCount = behavior.Chapters.Count;
            behavior.TriggerAiEvaluationPass();
            int newCount = behavior.Chapters.Count;
            return $"Success: Executed AI chapter evaluation pass across Calradia. Chapters total: {newCount} (+{newCount - initialCount} newly founded/chartered).";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("simulate_siege_fall", GroupName)]
        public static string SimulateSiegeFall(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            if (strings.Count < 1) return "Usage: bko.simulate_siege_fall <devastate|pillage|mercy> [settlement_id]";

            string aftermathStr = strings[0].ToLowerInvariant();
            SiegeAftermathAction.SiegeAftermath aftermath;
            if (aftermathStr.StartsWith("dev"))
            {
                aftermath = SiegeAftermathAction.SiegeAftermath.Devastate;
            }
            else if (aftermathStr.StartsWith("pil"))
            {
                aftermath = SiegeAftermathAction.SiegeAftermath.Pillage;
            }
            else if (aftermathStr.StartsWith("mer") || aftermathStr.StartsWith("show"))
            {
                aftermath = SiegeAftermathAction.SiegeAftermath.ShowMercy;
            }
            else
            {
                return "Unknown aftermath type. Choose: devastate, pillage, or mercy.";
            }

            string? settQuery = strings.Count > 1 ? strings[1] : null;
            var settlement = ResolveSettlement(settQuery);
            if (settlement == null) return $"Settlement '{settQuery}' not found.";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (!behavior.HasChapter(settlement))
            {
                return $"Settlement '{settlement.Name}' does not have an active chapter to simulate siege fall on.";
            }

            Clan capturerClan = Clan.PlayerClan;
            bool success = behavior.SimulateSiegeFall(settlement, aftermath, capturerClan);
            if (!success) return "Failed to simulate siege fall.";

            return $"Success: Simulated siege fall ({aftermath}) on {settlement.Name} by {capturerClan.Name}. Check game messages or chapterhouse.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("confirm_charter", GroupName)]
        public static string ConfirmCharter(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;

            string? settQuery = strings.Count > 0 ? strings[0] : null;
            var settlement = ResolveSettlement(settQuery);
            if (settlement == null) return $"Settlement '{settQuery}' not found.";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (!behavior.HasChapter(settlement))
            {
                return $"Settlement '{settlement.Name}' does not have an active chapter.";
            }

            bool success = behavior.ConfirmChapterCharter(settlement);
            if (!success) return "Failed to confirm chapter charter.";

            return $"Success: Confirmed the Chapter Charter in {settlement.Name}.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("expel_chapter", GroupName)]
        public static string ExpelChapter(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;

            string? settQuery = strings.Count > 0 ? strings[0] : null;
            var settlement = ResolveSettlement(settQuery);
            if (settlement == null) return $"Settlement '{settQuery}' not found.";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (!behavior.HasChapter(settlement))
            {
                return $"Settlement '{settlement.Name}' does not have an active chapter.";
            }

            bool success = behavior.ExpelChapter(settlement, true);
            if (!success) return "Failed to expel chapter.";

            return $"Success: Expelled the chapter from {settlement.Name}, seized 10,000 denars, and spawned an exiled company.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("init_kingdom_chapters", GroupName)]
        public static string InitKingdomChapters(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;

            bool force = strings.Count > 0 && strings[0].Equals("force", StringComparison.OrdinalIgnoreCase);
            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            int countBefore = behavior.Chapters.Count;
            behavior.InitializeStartingKingdomChapters(force);
            int countAfter = behavior.Chapters.Count;

            return $"Success: Initialized starting kingdom chapters. Chapters before: {countBefore}, chapters after: {countAfter} (+{countAfter - countBefore} founded).";
        }

        #endregion
    }
}
