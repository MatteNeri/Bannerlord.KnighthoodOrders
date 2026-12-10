using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Services;
using Bannerlord.KnighthoodOrders.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Commands
{
    public static class KnighthoodOrderCheats
    {
        private const string GroupName = "bko";

        #region Helper Resolution Methods

        internal static bool CheckCampaign(out string error)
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

        internal static KnighthoodOrder? ResolveOrder(string? query)
        {
            var orders = KnighthoodOrderManager.Instance.Orders;
            if (orders == null || orders.Count == 0) return null;

            if (string.IsNullOrWhiteSpace(query))
            {
                var behavior = KnighthoodOrderCampaignBehavior.Current;
                if (behavior != null && !string.IsNullOrWhiteSpace(behavior.ActivePlayerOrderId))
                {
                    var activeOrder = KnighthoodOrderManager.Instance.GetOrderById(behavior.ActivePlayerOrderId);
                    if (activeOrder != null) return activeOrder;
                }

                var currentSettlement = Settlement.CurrentSettlement ?? Hero.MainHero.CurrentSettlement;
                if (currentSettlement != null)
                {
                    var chapterOrder = behavior?.GetChapterOrder(currentSettlement);
                    if (chapterOrder != null) return chapterOrder;
                }

                return orders.FirstOrDefault();
            }

            var match = KnighthoodOrderManager.Instance.GetOrderById(query!);
            if (match != null) return match;

            return orders.FirstOrDefault(o =>
                o.Id.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                o.Name.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        internal static Settlement? ResolveSettlement(string? query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return Settlement.CurrentSettlement
                    ?? Hero.MainHero.CurrentSettlement
                    ?? Hero.MainHero.HomeSettlement
                    ?? Clan.PlayerClan?.Settlements?.FirstOrDefault()
                    ?? Town.AllTowns.FirstOrDefault()?.Settlement;
            }

            var direct = Settlement.Find(query);
            if (direct != null) return direct;

            var byName = Settlement.All.FirstOrDefault(s =>
                s.StringId.Equals(query, StringComparison.OrdinalIgnoreCase) ||
                s.Name.ToString().Equals(query, StringComparison.OrdinalIgnoreCase));
            if (byName != null) return byName;

            return Settlement.All.FirstOrDefault(s =>
                s.StringId.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                s.Name.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static void AddItemWithQuality(ItemObject item, ItemQuality quality)
        {
            ItemModifier? modifier = null;
            if (quality != ItemQuality.Common && item.ItemComponent?.ItemModifierGroup != null)
            {
                var modifiers = item.ItemComponent.ItemModifierGroup.GetModifiersBasedOnQuality(quality);
                if (modifiers != null && modifiers.Count > 0)
                {
                    modifier = modifiers[0];
                }
            }
            MobileParty.MainParty.ItemRoster.AddToCounts(new EquipmentElement(item, modifier), 1);
        }

        #endregion

        #region Console Commands

        [CommandLineFunctionality.CommandLineArgumentFunction("help", GroupName)]
        public static string Help(List<string> strings)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== Knighthood Orders (BKO) Console Commands ===");
            sb.AppendLine("bko.list_orders                                  - List all registered orders and player status");
            sb.AppendLine("bko.list_chapters                                - List all chapters across Calradia");
            sb.AppendLine("bko.info [order_id]                              - Show rank, rank points, quotas, and quests");
            sb.AppendLine("bko.validate_equipment [order_id]                - Validate loaded items, ammo, and troop rosters");
            sb.AppendLine("bko.debug <on|off|status>                        - Toggle or inspect JSONL diagnostics logging");
            sb.AppendLine("bko.add_rank_points [order_id] <amount|next>     - Add rank points (or fill to next trial cap)");
            sb.AppendLine("bko.set_rank <order_id> <0..5|rank_name>         - Set rank: outsider, novice, laybrother, knightbrother, commander, highpaladin");
            sb.AppendLine("bko.add_relation <order_id> <amount>             - Add or subtract relation with order's Grandmaster");
            sb.AppendLine("bko.set_relation <order_id> <amount>             - Set exact relation with order's Grandmaster");
            sb.AppendLine("bko.reset_cooldowns [order_id]                   - Reset seasonal recruitment quotas and quest cooldowns");
            sb.AppendLine("bko.found_chapter <order_id> [settlement]        - Instantly establish a Tier 1 chapter");
            sb.AppendLine("bko.grant_charter <order_id> [settlement]        - Grant charter and begin Tier 0 construction project");
            sb.AppendLine("bko.upgrade_chapter [settlement]                 - Upgrade chapter by 1 tier (up to Tier 3)");
            sb.AppendLine("bko.remove_chapter [settlement]                  - Remove chapter and building from settlement");
            sb.AppendLine("bko.spawn_patrol <order_id> [settlement]         - Force spawn patrol for an existing chapter");
            sb.AppendLine("bko.spawn_roaming <order_id>                     - Force spawn errant company near player");
            sb.AppendLine("bko.ai_evaluate                                  - Trigger immediate AI chapter evaluation pass");
            sb.AppendLine("bko.start_quest <order_id> [type]                - Start quest: deserters, message, hideout, armory, tournament, rival, oathbreaker, village, warhorse, commander, paladin");
            sb.AppendLine("bko.complete_quest [order_id]                    - Complete active quest and grant rewards");
            sb.AppendLine("bko.give_armory_item <order_id> <item_id|all|relics> - Add armory item(s) or investiture relics");
            sb.AppendLine("bko.give_troops <order_id> <knights|squires> [count] - Add order troops to player party");
#if DEBUG
            sb.AppendLine("--- Debug Test Harness (#if DEBUG only) ---");
            sb.AppendLine("bko.test_smoke                                   - Non-destructive smoke checks (orders, tiers, relic +1 attr)");
            sb.AppendLine("bko.test_logic confirm                           - Mutating logic suite (save-use-and-discard only)");
            sb.AppendLine("bko.snapshot <save|verify> [tag]                 - Capture or diff full SyncData state across Save/Load");
            sb.AppendLine("bko.stage <list|outsider|r1_r2|r2_ready|r3_arena|r4_trial|r5_trial|feudal|siege|rivals> [order_id]");
            sb.AppendLine("bko.audit_sim [tag]                              - Audit chapter tiers, garrisons, and AI lord BKO recruitment (saves .md/.json)");
            sb.AppendLine("bko.sim_watch <start|status|stop> [2y|168] [21] [12] - Timed multi-year observer with periodic samples and final .md report");
#endif
            return sb.ToString();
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
                string memberTag = behavior.IsMember(o.Id) ? " [MEMBER]" : string.Empty;
                sb.AppendLine($"- [{o.Id}] {o.Name} | Culture: {o.CultureId} | GM: {gm?.Name} (Rel: {rel}) | Type: {type} | Armory: {armoryCount} items | Player: Rank {progressionRank} ({behavior.GetRankTitle(rank)}){memberTag}");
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
            int nextCap = behavior.GetNextRankPointsCap(order.Id);
            int knightsQuota = behavior.GetRemainingKnightsQuota(order.Id);
            int bulwarksQuota = behavior.GetRemainingBulwarksQuota(order.Id);
            int resetDays = behavior.GetDaysUntilQuotaReset(order.Id);

            var gm = behavior.GetRegisteredGrandmaster(order);
            int relation = behavior.GetOrderRelation(order);
            int reqRel = order.MembershipRequirements?.MinRelation ?? 10;

            var sb = new StringBuilder();
            sb.AppendLine($"=== Order Info: {order.Name} [{order.Id}] ===");
            sb.AppendLine($"Culture: {order.CultureId} | Landless: {order.IsLandless}");
            sb.AppendLine($"Grand Master: {gm?.Name?.ToString() ?? order.GrandmasterName} | Relation: {relation} (Join req: {reqRel})");
            sb.AppendLine($"Rank: {behavior.GetRankTitle(rank)} (Rank {progressionRank}/5) | Rank Points: {rankPoints}/{nextCap}");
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

        [CommandLineFunctionality.CommandLineArgumentFunction("add_rank_points", GroupName)]
        public static string AddRankPoints(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            if (strings.Count < 1 || strings.Count > 2)
                return "Usage: bko.add_rank_points [order_id] <amount|next>";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            KnighthoodOrder? order;
            string valueStr;

            if (strings.Count == 1)
            {
                if (string.IsNullOrWhiteSpace(behavior.ActivePlayerOrderId))
                    return "Player is not a member of any order. Join an order first or pass <order_id> after joining.";
                order = KnighthoodOrderManager.Instance.GetOrderById(behavior.ActivePlayerOrderId);
                valueStr = strings[0];
            }
            else
            {
                order = ResolveOrder(strings[0]);
                valueStr = strings[1];
            }

            if (order == null) return "Order not found. Use 'bko.list_orders' to view valid order IDs.";
            if (!behavior.IsMember(order.Id))
                return $"Player is not a member of {order.Name}. Swear your oath first (or use 'bko.set_rank {order.Id} 1').";

            int rank = behavior.GetPlayerProgressionRank(order.Id);
            int beforePoints = behavior.GetOrderRankPoints(order.Id);
            int nextCap = behavior.GetNextRankPointsCap(order.Id);

            if (rank >= 5)
                return $"{order.Name}: player is already at maximum rank (Rank 5, {beforePoints} points).";

            int amount;
            if (valueStr.Equals("next", StringComparison.OrdinalIgnoreCase))
            {
                amount = Math.Max(0, nextCap - beforePoints);
                if (amount == 0)
                    return $"{order.Name}: already at trial threshold ({beforePoints}/{nextCap} points) for Rank {rank} -> {rank + 1}. Speak with a Preceptor/Grandmaster.";
            }
            else if (!int.TryParse(valueStr, out amount) || amount <= 0)
            {
                return "Invalid amount. Specify a positive integer or 'next'.";
            }

            behavior.AddRankPoints(order.Id, amount);
            int afterPoints = behavior.GetOrderRankPoints(order.Id);
            string trialStatus = afterPoints >= nextCap
                ? $"Trial ready for Rank {rank} -> {rank + 1}!"
                : $"{nextCap - afterPoints} points remaining for next trial.";

            return $"Success: {order.Name} rank points {beforePoints} -> {afterPoints}/{nextCap} (Rank {rank}/5). {trialStatus}";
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
            if (strings.Count < 2) return "Usage: bko.set_rank <order_id> <0..5|outsider|novice|laybrother|knightbrother|commander|highpaladin>";

            var order = ResolveOrder(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found.";

            int targetRank = -1;
            string rankStr = strings[1].ToLowerInvariant();
            if (int.TryParse(rankStr, out int parsedRank))
            {
                if (parsedRank >= 0 && parsedRank <= 5)
                {
                    targetRank = parsedRank;
                }
            }
            else if (rankStr == "outsider") targetRank = 0;
            else if (rankStr == "novice" || rankStr == "initiate") targetRank = 1;
            else if (rankStr == "laybrother" || rankStr == "lay" || rankStr == "retainer") targetRank = 2;
            else if (rankStr == "knightbrother" || rankStr == "knight") targetRank = 3;
            else if (rankStr == "commander" || rankStr == "knightcommander") targetRank = 4;
            else if (rankStr == "highpaladin" || rankStr == "paladin" || rankStr == "grandmaster") targetRank = 5;

            if (targetRank < 0)
                return "Invalid rank. Specify 0..5 or title (outsider, novice, laybrother, knightbrother, commander, highpaladin).";

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            behavior.SetPlayerRank(order.Id, targetRank);
            return $"Success: Set rank of {order.Name} to Rank {targetRank} ({behavior.GetRankTitle(targetRank)}, {behavior.GetOrderRankPoints(order.Id)} points).";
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
            if (!string.Equals(behavior.GetChapterOrder(settlement)?.Id, order.Id, StringComparison.OrdinalIgnoreCase))
                return $"{settlement.Name} does not host a chapter of {order.Name}. Found one first with 'bko.found_chapter {order.Id} {settlement.StringId}'.";

            var party = behavior.ForceSpawnChapterPatrol(settlement, order);
            return party != null ? $"Success: Spawned patrol '{party.Name}' for {order.Name} near {settlement.Name}." : "Failed to spawn patrol party.";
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
            if (strings.Count < 1) return "Usage: bko.start_quest <order_id> [deserters|message|hideout|armory|tournament|rival|oathbreaker|village|warhorse|commander|paladin]";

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
                else if (tStr.StartsWith("comm") || tStr == "10") type = OrderQuestType.CommanderTrial;
                else if (tStr.StartsWith("palad") || tStr.StartsWith("high") || tStr == "11") type = OrderQuestType.HighPaladinTrial;
                else return $"Unknown quest type '{strings[1]}'. Valid types: deserters, message, hideout, armory, tournament, rival, oathbreaker, village, warhorse, commander, paladin.";
            }

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            var settlement = Settlement.CurrentSettlement
                ?? Hero.MainHero.CurrentSettlement
                ?? behavior.Chapters
                    .Where(c => string.Equals(c.Value.OrderId, order.Id, StringComparison.OrdinalIgnoreCase) && c.Value.ChapterTier >= 1)
                    .Select(c => Settlement.Find(c.Key))
                    .FirstOrDefault(s => s != null)
                ?? Town.AllTowns.FirstOrDefault()?.Settlement;
            if (settlement == null) return "No valid settlement found.";

            var quest = behavior.ForceStartQuest(order, settlement, type);
            return quest != null
                ? $"Success: Started quest '{quest.Title}' for {order.Name} (Type: {type}, Rank Points: {quest.RewardRankPoints})."
                : $"Failed to start quest '{type}' for {order.Name} at {settlement.Name}.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("complete_quest", GroupName)]
        public static string CompleteQuest(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;

            string? query = strings.Count > 0 ? strings[0] : null;
            var order = ResolveOrder(query);
            if (order == null) return "Specify an order_id or join an order first.";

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
                    behavior.ResetOrderCooldowns(o.Id);
                }
                return "Success: Reset seasonal recruitment quotas and quest cooldowns for ALL orders.";
            }

            var order = ResolveOrder(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found.";

            behavior.ResetOrderCooldowns(order.Id);
            return $"Success: Reset seasonal recruitment quotas and quest cooldowns for {order.Name}.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("give_armory_item", GroupName)]
        public static string GiveArmoryItem(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            if (strings.Count < 2) return "Usage: bko.give_armory_item <order_id> <item_id|all|relics>";

            var order = ResolveOrder(strings[0]);
            if (order == null) return $"Order '{strings[0]}' not found.";

            if (strings[1].Equals("relics", StringComparison.OrdinalIgnoreCase))
            {
                if (order.InvestitureRewards == null || order.InvestitureRewards.Count == 0)
                    return $"{order.Name} has no investiture relics configured.";

                int granted = 0;
                foreach (var reward in order.InvestitureRewards.Values)
                {
                    var mainItem = MBObjectManager.Instance?.GetObject<ItemObject>(reward.ItemId);
                    if (mainItem != null)
                    {
                        AddItemWithQuality(mainItem, reward.Quality);
                        granted++;
                    }
                    if (!string.IsNullOrEmpty(reward.SecondaryItemId))
                    {
                        var secItem = MBObjectManager.Instance?.GetObject<ItemObject>(reward.SecondaryItemId);
                        if (secItem != null)
                        {
                            AddItemWithQuality(secItem, reward.Quality);
                            granted++;
                        }
                    }
                }
                return $"Success: Added {granted} investiture relic item(s) from {order.Name} to player party inventory.";
            }

            if (order.ArmoryItems == null || order.ArmoryItems.Count == 0)
                return $"{order.Name} has no armory items configured.";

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
            if (targetArmItem == null)
                return $"Armory item '{strings[1]}' not found in {order.Name}. Valid items: {string.Join(", ", order.ArmoryItems.Select(i => i.ItemId))}";

            var item = MBObjectManager.Instance?.GetObject<ItemObject>(targetArmItem.ItemId);
            if (item == null) return $"ItemObject '{targetArmItem.ItemId}' not found in game database.";

            MobileParty.MainParty.ItemRoster.AddToCounts(item, 1);
            return $"Success: Added 1x {item.Name} to player inventory.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("give_troops", GroupName)]
        public static string GiveTroops(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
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

        [CommandLineFunctionality.CommandLineArgumentFunction("cko_status", GroupName)]
        public static string CkoStatus(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (!behavior.HasCustomOrder || behavior.CustomOrder == null)
                return $"Custom Knighthood Order: not founded yet. Historical membership: '{(string.IsNullOrEmpty(behavior.ActivePlayerOrderId) ? "none" : behavior.ActivePlayerOrderId)}'.";

            var cko = behavior.CustomOrder;
            var squireObj = MBObjectManager.Instance?.GetObject<CharacterObject>(Core.Data.CustomOrderConstants.SquireTroopId);
            var knightObj = MBObjectManager.Instance?.GetObject<CharacterObject>(Core.Data.CustomOrderConstants.KnightTroopId);
            int maxChTier = CustomOrderCatalogService.GetMaxChapterTier(behavior.Chapters);

            CustomOrderTrainingService.CanPromoteTroopTier(cko, Core.Data.CustomOrderTroopRole.Squire, out int sqNextT, out _, out int sqReqPt, out int sqSpentPt, out int sqPromoXp, out _);
            CustomOrderTrainingService.CanPromoteTroopTier(cko, Core.Data.CustomOrderTroopRole.Knight, out int knNextT, out _, out int knReqPt, out int knSpentPt, out int knPromoXp, out _);
            int sqCurrT = CustomOrderRuntimeService.GetTroopTierForLevel(cko.SquireProfile.Level);
            int knCurrT = CustomOrderRuntimeService.GetTroopTierForLevel(cko.KnightProfile.Level);
            int sqCap = CustomOrderTrainingService.GetSkillCapForProfile(cko.SquireProfile, Core.Data.CustomOrderTroopRole.Squire);
            int knCap = CustomOrderTrainingService.GetSkillCapForProfile(cko.KnightProfile, Core.Data.CustomOrderTroopRole.Knight);
            int sqBudget = CustomOrderTrainingService.GetSpentPointsBudgetForProfile(cko.SquireProfile, Core.Data.CustomOrderTroopRole.Squire);
            int knBudget = CustomOrderTrainingService.GetSpentPointsBudgetForProfile(cko.KnightProfile, Core.Data.CustomOrderTroopRole.Knight);
            string sqNextStr = sqCurrT >= CustomOrderTrainingService.SquireMaxTier
                ? "MAX"
                : $"T{sqNextT} (Pts {sqSpentPt}/{sqReqPt}, {sqPromoXp} XP)";
            string knNextStr = knCurrT >= CustomOrderTrainingService.KnightMaxTier
                ? "MAX"
                : $"T{knNextT} (Pts {knSpentPt}/{knReqPt}, {knPromoXp} XP)";

            var sb = new StringBuilder();
            sb.AppendLine($"CKO '{cko.OrderName}' | Culture={cko.CultureId} | Home={cko.HomeSettlementId}");
            sb.AppendLine($"  Chapters={behavior.CountCustomOrderChapters()} (MaxTier={maxChTier}, MaxItemTier=T{Math.Min(6, CustomOrderCatalogService.GetMaxAllowedItemTierForChapter(maxChTier))}) | Catalog={cko.Catalog.Count} | Pending={cko.PendingReequips.Count}");
            sb.AppendLine($"  Squire: {cko.SquireProfile.Name} (Lv{cko.SquireProfile.Level}, T{squireObj?.Tier}, {squireObj?.DefaultFormationClass}) | TroopTier=T{sqCurrT} (Cap {sqCap}, Pts {sqSpentPt}/{sqBudget}) | PoolXP={cko.SquireProfile.PoolXp} (rem {cko.SquireProfile.CombatXpRemainder}/{CustomOrderTrainingService.CombatXpPerPoolXp}) | MaxGear=T{Math.Min(6, CustomOrderCatalogService.GetEffectiveMaxItemTier(maxChTier, cko.SquireProfile))} | NextTier={sqNextStr}");
            sb.AppendLine($"  Knight: {cko.KnightProfile.Name} (Lv{cko.KnightProfile.Level}, T{knightObj?.Tier}, {knightObj?.DefaultFormationClass}) | TroopTier=T{knCurrT} (Cap {knCap}, Pts {knSpentPt}/{knBudget}) | PoolXP={cko.KnightProfile.PoolXp} (rem {cko.KnightProfile.CombatXpRemainder}/{CustomOrderTrainingService.CombatXpPerPoolXp}) | MaxGear=T{Math.Min(6, CustomOrderCatalogService.GetEffectiveMaxItemTier(maxChTier, cko.KnightProfile))} | NextTier={knNextStr}");
            sb.AppendLine($"  Squire skills: {string.Join(", ", CustomOrderTrainingService.TrainableSkillIds.Select(id => $"{id}={CustomOrderTrainingService.GetSkillValue(cko.SquireProfile, id)}"))}");
            sb.AppendLine($"  Knight skills: {string.Join(", ", CustomOrderTrainingService.TrainableSkillIds.Select(id => $"{id}={CustomOrderTrainingService.GetSkillValue(cko.KnightProfile, id)}"))}");
            string ingotsSummary = string.Join(", ", Enumerable.Range(CustomOrderForgeService.MinUsableIngotTier, CustomOrderForgeService.MaxUsableIngotTier - CustomOrderForgeService.MinUsableIngotTier + 1).Select(t => $"T{t}={CustomOrderForgeService.GetIngotStock(cko, t)}"));
            int forgedCount = cko.Catalog.Values.Count(e => e != null && e.QualityTier > 0);
            sb.AppendLine($"  Forge: ForgedItems={forgedCount} | Ingots=[{ingotsSummary}]");
            sb.AppendLine($"  Historical Membership (M2): '{(string.IsNullOrEmpty(behavior.ActivePlayerOrderId) ? "none" : behavior.ActivePlayerOrderId)}'");
            return sb.ToString().TrimEnd();
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("cko_found", GroupName)]
        public static string CkoFound(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (behavior.HasCustomOrder)
                return $"CKO already founded: '{behavior.CustomOrder?.OrderName}'.";

            string culture = strings.Count > 0 ? strings[0].ToLowerInvariant() : "vlandia";
            string orderName = strings.Count > 1 ? string.Join(" ", strings.Skip(1)) : "Order of the Iron Gryphon";

            Settlement? target = Settlement.CurrentSettlement;
            if (target == null || (!target.IsTown && !target.IsCastle) || target.OwnerClan != Clan.PlayerClan)
            {
                target = Settlement.All.FirstOrDefault(s => (s.IsTown || s.IsCastle) && s.OwnerClan == Clan.PlayerClan && !behavior.HasChapter(s));
            }
            if (target == null)
                return "No eligible player-owned town or castle without a chapter found. Claim a fief first or run 'bko.stage cko'.";

            if (Hero.MainHero.Gold < Core.Data.CustomOrderConstants.FoundingGoldCost)
                Hero.MainHero.ChangeHeroGold(Core.Data.CustomOrderConstants.FoundingGoldCost - Hero.MainHero.Gold);

            return behavior.FoundCustomOrder(target, orderName, culture)
                ? $"Success: Founded CKO '{orderName}' ({culture}) in {target.Name}."
                : $"Failed to found CKO in {target.Name}.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("cko_open", GroupName)]
        public static string CkoOpen(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (!behavior.HasCustomOrder)
                return "CKO not founded yet. Run 'bko.stage cko' or 'bko.cko_found <culture>' first.";

            CustomOrderArmoryScreen.Open(behavior);
            return "Opened CKO Armory & Training screen.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("cko_banner", GroupName)]
        public static string CkoBanner(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (!behavior.HasCustomOrder)
                return "CKO not founded yet. Run 'bko.stage cko' or 'bko.cko_found <culture>' first.";

            behavior.OpenCustomOrderBannerEditor();
            return "Opened CKO Banner Editor.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("cko_give_test_gear", GroupName)]
        public static string CkoGiveTestGear(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            var roster = MobileParty.MainParty?.ItemRoster;
            if (roster == null) return "Main party inventory unavailable.";

            string[] testIds =
            {
                "vlandia_sword_4_t4",
                "vlandia_lance_3_t5",
                "battania_noble_armor",
                "western_crowned_plated_helmet",
                "heavy_heater_shield",
                "western_riders_kite_shield",
                "steppe_heavy_bow",
                "steppe_arrows",
                "empire_horse",
                "bko_steel_lily_helmet"
            };

            var added = new List<string>();
            foreach (string id in testIds)
            {
                var item = MBObjectManager.Instance?.GetObject<ItemObject>(id);
                if (item != null && item.IsReady)
                {
                    roster.AddToCounts(item, 1);
                    added.Add($"{id}(T{(int)item.Tier + 1})");
                }
            }
            return $"Added {added.Count} test prototype item(s) to party inventory: {string.Join(", ", added)}";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("cko_complete_pending", GroupName)]
        public static string CkoCompletePending(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (!behavior.HasCustomOrder || behavior.CustomOrder == null)
                return "CKO not founded yet.";

            int count = behavior.CustomOrder.PendingReequips.Count;
            if (count == 0) return "No pending re-equipment commissions.";

            foreach (var p in behavior.CustomOrder.PendingReequips)
            {
                p.CompletionTime = CampaignTime.Now - CampaignTime.Hours(1);
            }
            CustomOrderCatalogService.ProcessDailyPendingReequips(behavior.CustomOrder);
            return $"Completed {count} pending CKO re-equipment commission(s) and refreshed troop profiles.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("cko_spawn_troops", GroupName)]
        public static string CkoSpawnTroops(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (!behavior.HasCustomOrder)
                return "CKO not founded yet.";

            int squires = strings.Count > 0 && int.TryParse(strings[0], out int s) ? Math.Max(0, s) : 10;
            int knights = strings.Count > 1 && int.TryParse(strings[1], out int k) ? Math.Max(0, k) : 10;

            var squireObj = MBObjectManager.Instance?.GetObject<CharacterObject>(Core.Data.CustomOrderConstants.SquireTroopId);
            var knightObj = MBObjectManager.Instance?.GetObject<CharacterObject>(Core.Data.CustomOrderConstants.KnightTroopId);
            if (squireObj != null && squires > 0) MobileParty.MainParty.MemberRoster.AddToCounts(squireObj, squires);
            if (knightObj != null && knights > 0) MobileParty.MainParty.MemberRoster.AddToCounts(knightObj, knights);

            return $"Added {squires}x {squireObj?.Name} and {knights}x {knightObj?.Name} to player party.";
        }

        private static bool TryParseCkoRole(string? raw, out Core.Data.CustomOrderTroopRole role)
        {
            role = Core.Data.CustomOrderTroopRole.Squire;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            string r = raw!.Trim().ToLowerInvariant();
            if (r.StartsWith("s")) { role = Core.Data.CustomOrderTroopRole.Squire; return true; }
            if (r.StartsWith("k")) { role = Core.Data.CustomOrderTroopRole.Knight; return true; }
            return false;
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("cko_add_xp", GroupName)]
        public static string CkoAddXp(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (!behavior.HasCustomOrder || behavior.CustomOrder == null) return "CKO not founded yet.";

            int amount = strings.Count > 0 && int.TryParse(strings[0], out int a) ? a : 500;
            string target = strings.Count > 1 ? strings[1].Trim().ToLowerInvariant() : "both";
            var cko = behavior.CustomOrder;

            if (target.StartsWith("s"))
            {
                cko.SquireProfile.PoolXp = Math.Max(0, cko.SquireProfile.PoolXp + amount);
                return $"Squire Pool XP: {cko.SquireProfile.PoolXp} ({(amount >= 0 ? "+" : "")}{amount}).";
            }
            if (target.StartsWith("k"))
            {
                cko.KnightProfile.PoolXp = Math.Max(0, cko.KnightProfile.PoolXp + amount);
                return $"Knight Pool XP: {cko.KnightProfile.PoolXp} ({(amount >= 0 ? "+" : "")}{amount}).";
            }

            cko.SquireProfile.PoolXp = Math.Max(0, cko.SquireProfile.PoolXp + amount);
            cko.KnightProfile.PoolXp = Math.Max(0, cko.KnightProfile.PoolXp + amount);
            return $"CKO Pool XP ({(amount >= 0 ? "+" : "")}{amount} each) -> Squire={cko.SquireProfile.PoolXp}, Knight={cko.KnightProfile.PoolXp}.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("cko_train", GroupName)]
        public static string CkoTrain(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (!behavior.HasCustomOrder || behavior.CustomOrder == null) return "CKO not founded yet.";
            if (strings.Count < 2 || !TryParseCkoRole(strings[0], out var role))
                return "Usage: bko.cko_train <squire|knight> <skill> [steps]";

            int steps = strings.Count > 2 && int.TryParse(strings[2], out int st) ? Math.Max(1, st) : 1;
            var lines = new List<string>();
            for (int i = 0; i < steps; i++)
            {
                bool ok = CustomOrderTrainingService.TryIncreaseSkill(behavior.CustomOrder, role, strings[1], out string fb);
                lines.Add(fb);
                if (!ok) break;
            }
            return string.Join("\n", lines) + $"\n{role} Pool XP left: {CustomOrderTrainingService.GetPoolXp(behavior.CustomOrder, role)}";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("cko_respec", GroupName)]
        public static string CkoRespec(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (!behavior.HasCustomOrder || behavior.CustomOrder == null) return "CKO not founded yet.";
            if (strings.Count < 2 || !TryParseCkoRole(strings[0], out var role))
                return "Usage: bko.cko_respec <squire|knight> <skill> [steps]";

            int steps = strings.Count > 2 && int.TryParse(strings[2], out int st) ? Math.Max(1, st) : 1;
            var lines = new List<string>();
            for (int i = 0; i < steps; i++)
            {
                bool ok = CustomOrderTrainingService.TryDecreaseSkill(behavior.CustomOrder, role, strings[1], null, out string fb);
                lines.Add(fb);
                if (!ok) break;
            }
            return string.Join("\n", lines) + $"\n{role} Pool XP total: {CustomOrderTrainingService.GetPoolXp(behavior.CustomOrder, role)}";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("cko_promote", GroupName)]
        public static string CkoPromote(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (!behavior.HasCustomOrder || behavior.CustomOrder == null) return "CKO not founded yet.";
            if (strings.Count < 1 || !TryParseCkoRole(strings[0], out var role))
                return "Usage: bko.cko_promote <squire|knight>";

            bool ok = CustomOrderTrainingService.TryPromoteTroopTier(behavior.CustomOrder, role, out string fb);
            return (ok ? "Success: " : "Failed: ") + fb;
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("cko_give_ingots", GroupName)]
        public static string CkoGiveIngots(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            var roster = MobileParty.MainParty?.ItemRoster;
            if (roster == null) return "Main party inventory unavailable.";

            int qty = strings.Count > 0 && int.TryParse(strings[0], out int q) ? Math.Max(1, q) : 20;
            for (int t = CustomOrderForgeService.MinUsableIngotTier; t <= CustomOrderForgeService.MaxUsableIngotTier; t++)
            {
                var ingot = CustomOrderForgeService.GetIngotItem(t);
                if (ingot != null) roster.AddToCounts(ingot, qty);
            }
            return $"Added {qty}x each of IronIngot2..6 to player party inventory.";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("cko_deposit_ingots", GroupName)]
        public static string CkoDepositIngots(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (!behavior.HasCustomOrder || behavior.CustomOrder == null) return "CKO not founded yet.";

            CustomOrderForgeService.DepositAllIngotsFromParty(behavior.CustomOrder, MobileParty.MainParty?.ItemRoster, out string fb);
            return fb;
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("cko_forge", GroupName)]
        public static string CkoForge(List<string> strings)
        {
            if (!CheckCampaign(out string err)) return err;
            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            if (!behavior.HasCustomOrder || behavior.CustomOrder == null) return "CKO not founded yet.";
            if (strings.Count < 1) return "Usage: bko.cko_forge <item_id>";

            var item = MBObjectManager.Instance?.GetObject<ItemObject>(strings[0]);
            if (item == null) return $"Item '{strings[0]}' not found.";

            int activeMaxChTier = CustomOrderCatalogService.GetActiveMaxChapterTier(behavior.Chapters);
            bool ok = CustomOrderForgeService.TryUpgradeItemQuality(behavior.CustomOrder, item, activeMaxChTier, out string fb);
            return (ok ? "Success: " : "Failed: ") + fb;
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("cko_inspect_mission", GroupName)]
        public static string CkoInspectMission(List<string> strings)
        {
            Mission? mission = Mission.Current;
            if (mission == null) return "No active 3D mission. Run this command during a battle.";

            var ckoAgents = mission.Agents
                .Where(a => a != null && a.IsHuman && a.Character != null &&
                            (string.Equals(a.Character.StringId, Core.Data.CustomOrderConstants.SquireTroopId, StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(a.Character.StringId, Core.Data.CustomOrderConstants.KnightTroopId, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            if (ckoAgents.Count == 0)
                return "No CKO Squire/Knight agents currently spawned in this mission.";

            var sb = new StringBuilder();
            sb.AppendLine($"CKO Mission Inspection ({ckoAgents.Count} agent(s) spawned):");

            foreach (var group in ckoAgents.GroupBy(a => a.Character.StringId, StringComparer.OrdinalIgnoreCase))
            {
                Agent sample = group.FirstOrDefault(a => a.IsActive()) ?? group.First();
                var ch = sample.Character;
                sb.AppendLine($"--- {ch.Name} [{ch.StringId}] x{group.Count()} (Lv {ch.Level}, HP {sample.Health:0}/{sample.HealthLimit:0}) ---");

                var skillParts = new List<string>();
                foreach (string skId in CustomOrderTrainingService.TrainableSkillIds)
                {
                    var skObj = CustomOrderTrainingService.ResolveSkillObject(skId);
                    if (skObj != null) skillParts.Add($"{skId}={ch.GetSkillValue(skObj)}");
                }
                sb.AppendLine($"  Skills: {string.Join(", ", skillParts)}");

                sb.AppendLine("  Weapons (MissionEquipment):");
                for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumAllWeaponSlots; slot++)
                {
                    MissionWeapon w = sample.Equipment[slot];
                    if (w.IsEmpty || w.Item == null) continue;
                    string modStr = w.ItemModifier != null
                        ? $"{w.ItemModifier.StringId} ({w.ItemModifier.ItemQuality})"
                        : "Common";
                    sb.AppendLine($"    [{slot}] {w.Item.Name} ({w.Item.StringId}) | Mod={modStr} | Banner={(w.Banner != null ? "Yes" : "No")}");
                }

                sb.AppendLine("  Armor & Mount (SpawnEquipment):");
                Equipment? spawnEq = sample.SpawnEquipment;
                if (spawnEq != null)
                {
                    EquipmentIndex[] armorSlots =
                    {
                        EquipmentIndex.Head, EquipmentIndex.Cape, EquipmentIndex.Body,
                        EquipmentIndex.Gloves, EquipmentIndex.Leg,
                        EquipmentIndex.ArmorItemEndSlot, EquipmentIndex.HorseHarness
                    };
                    foreach (var slot in armorSlots)
                    {
                        EquipmentElement el = spawnEq[slot];
                        if (el.IsEmpty || el.Item == null) continue;
                        string modStr = el.ItemModifier != null
                            ? $"{el.ItemModifier.StringId} ({el.ItemModifier.ItemQuality})"
                            : "Common";
                        string statStr = el.Item.HasArmorComponent
                            ? $" | Armor H/B/A/L={el.GetModifiedHeadArmor()}/{el.GetModifiedBodyArmor()}/{el.GetModifiedArmArmor()}/{el.GetModifiedLegArmor()}"
                            : string.Empty;
                        sb.AppendLine($"    [{slot}] {el.Item.Name} ({el.Item.StringId}) | Mod={modStr}{statStr}");
                    }
                }
            }

            return sb.ToString().TrimEnd();
        }

        #endregion
    }
}
