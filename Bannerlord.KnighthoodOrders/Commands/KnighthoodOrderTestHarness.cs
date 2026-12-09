#if DEBUG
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
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ModuleManager;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Commands
{
    public static class KnighthoodOrderTestHarness
    {
        private const string GroupName = "bko";

        [CommandLineFunctionality.CommandLineArgumentFunction("snapshot", GroupName)]
        public static string Snapshot(List<string> strings)
        {
            if (!KnighthoodOrderCheats.CheckCampaign(out string err)) return err;
            if (strings.Count < 1) return "Usage: bko.snapshot <save|verify> [tag]";

            string action = strings[0].ToLowerInvariant();
            string tag = strings.Count > 1 ? strings[1] : "default";
            var behavior = KnighthoodOrderCampaignBehavior.Current!;

            if (action == "save")
            {
                var snapshot = behavior.CaptureDebugSnapshot();
                string path = BkoDebugSnapshotStore.Save(tag, snapshot);
                CampaignDiagnosticsLogger.Log("debug_snapshot_saved", new { tag, path, chapters = snapshot.Chapters.Count });
                return $"PASS: Snapshot '{tag}' saved ({snapshot.Chapters.Count} chapters, {snapshot.ActiveOrderQuests.Count} quests) -> {path}";
            }

            if (action == "verify")
            {
                var expected = BkoDebugSnapshotStore.Load(tag, out string path);
                if (expected == null) return $"FAIL: Snapshot '{tag}' not found at '{path}'.";

                var actual = behavior.CaptureDebugSnapshot();
                var diffs = BkoDebugSnapshotStore.Diff(expected, actual);
                CampaignDiagnosticsLogger.Log("debug_snapshot_verified", new { tag, path, diff_count = diffs.Count, diffs });

                if (diffs.Count == 0)
                    return $"PASS: Snapshot '{tag}' matches 100% (0 diffs across SyncData state).";

                var sb = new StringBuilder();
                sb.AppendLine($"FAIL: Snapshot '{tag}' has {diffs.Count} diff(s):");
                foreach (string d in diffs.Take(25)) sb.AppendLine($"  - {d}");
                if (diffs.Count > 25) sb.AppendLine($"  ... and {diffs.Count - 25} more.");
                return sb.ToString().TrimEnd();
            }

            return "Usage: bko.snapshot <save|verify> [tag]";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("test_smoke", GroupName)]
        public static string TestSmoke(List<string> strings)
        {
            if (!KnighthoodOrderCheats.CheckCampaign(out string err)) return err;

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            var manager = KnighthoodOrderManager.Instance;
            var checks = new List<string>();
            var failures = new List<string>();

            // 1. Order count & NavalDLC parity
            bool hasNavalDlc = ModuleHelper.GetActiveModules()?.Any(m =>
                string.Equals(m.Id, "NavalDLC", StringComparison.OrdinalIgnoreCase)) == true;
            int expectedOrders = hasNavalDlc ? 14 : 12;
            int actualOrders = manager.Orders.Count;
            if (actualOrders == expectedOrders)
                checks.Add($"orders_count={actualOrders} (NavalDLC={hasNavalDlc})");
            else
                failures.Add($"Expected {expectedOrders} orders (NavalDLC={hasNavalDlc}), found {actualOrders}.");

            bool hasSeaDrake = manager.GetOrderById("order_sea_drake") != null;
            bool hasStormRaven = manager.GetOrderById("order_storm_raven") != null;
            if (hasNavalDlc == (hasSeaDrake && hasStormRaven))
                checks.Add("naval_orders_presence=ok");
            else
                failures.Add($"NavalDLC={hasNavalDlc} mismatch with sea_drake={hasSeaDrake}, storm_raven={hasStormRaven}.");

            // 2. Equipment & Roster diagnostics
            int equipFailures = 0;
            foreach (var order in manager.Orders)
            {
                var orderFails = OrderEquipmentDiagnostics.ValidateOrder(order);
                if (orderFails.Count > 0)
                {
                    equipFailures += orderFails.Count;
                    failures.AddRange(orderFails.Take(3).Select(f => $"[{order.Id}] {f}"));
                }
            }
            if (equipFailures == 0) checks.Add($"equipment_validation=PASS ({manager.Orders.Count} orders)");

            // 3. Troop tiers (Squires=6, Knights=7)
            int tierErrors = 0;
            foreach (var order in manager.Orders)
            {
                if (order.Troops.Count > 0)
                {
                    var squire = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[0].Id);
                    if (squire == null || squire.Tier != 6)
                    {
                        tierErrors++;
                        failures.Add($"[{order.Id}] Squire '{order.Troops[0].Id}' tier is {squire?.Tier.ToString() ?? "null"} (expected 6).");
                    }
                }
                if (order.Troops.Count > 1)
                {
                    var knight = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[1].Id);
                    if (knight == null || knight.Tier != 7)
                    {
                        tierErrors++;
                        failures.Add($"[{order.Id}] Knight '{order.Troops[1].Id}' tier is {knight?.Tier.ToString() ?? "null"} (expected 7).");
                    }
                }
            }
            if (tierErrors == 0) checks.Add("troop_tiers=PASS (Squire=T6, Knight=T7)");

            // 4. Starting chapters per active kingdom
            var activeKingdoms = Kingdom.All.Where(k => !k.IsEliminated).ToList();
            int missingKingdomChapters = 0;
            foreach (var kingdom in activeKingdoms)
            {
                bool hasChapter = behavior.Chapters.Any(kvp =>
                {
                    var s = Settlement.Find(kvp.Key);
                    return s != null && s.MapFaction == kingdom && kvp.Value.ChapterTier >= 1;
                });
                if (!hasChapter)
                {
                    missingKingdomChapters++;
                    failures.Add($"Active kingdom '{kingdom.Name}' has no Tier 1+ chapter.");
                }
            }
            if (missingKingdomChapters == 0) checks.Add($"kingdom_chapters=PASS ({activeKingdoms.Count} kingdoms)");

            // 5. R5 Relic Helmet +1 Attribute patch verification (restoring original helmet)
            VerifyRelicHelmetAttributePatch(checks, failures);

            // 6. Chapter Preceptors must remain clanless (never attached to Clan.PlayerClan or AI clans)
            VerifyChapterPreceptorsClanless(behavior, checks, failures);

            // 7. Order organization clans must be active, Tier 1+, and have an InitialHomeSettlement
            VerifyOrderOrganizationsBaseline(behavior, checks, failures);

            return FormatAndLogSuite("test_smoke", checks, failures);
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("test_logic", GroupName)]
        public static string TestLogic(List<string> strings)
        {
            if (!KnighthoodOrderCheats.CheckCampaign(out string err)) return err;
            if (strings.Count < 1 || !strings[0].Equals("confirm", StringComparison.OrdinalIgnoreCase))
            {
                return "WARNING: 'bko.test_logic' mutates campaign state (quests, relations, settlements, AI). Run 'bko.test_logic confirm' on a disposable test save.";
            }

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            var checks = new List<string>();
            var failures = new List<string>();

            var targetOrder = KnighthoodOrderManager.Instance.GetOrderById("order_steel_lily")
                ?? KnighthoodOrderManager.Instance.Orders.FirstOrDefault();
            if (targetOrder == null)
                return "FAIL: No KnighthoodOrder loaded.";

            var chapterSettlement = FindOrCreateChapterSettlement(behavior, targetOrder);
            if (chapterSettlement == null)
                return "FAIL: Could not resolve a town for logic tests.";

            // Clean any existing quests first so tests are isolated
            behavior.DebugCancelAllActiveOrderQuests();

            // Test 1: Negative relation (-20) auto-cancels active quest
            RunNegativeRelationQuestTest(behavior, targetOrder, chapterSettlement, checks, failures);

            // Test 2: WarhorseDelivery progress tracking with DefaultItemCategories.WarHorse
            RunWarhorseQuestTest(behavior, targetOrder, chapterSettlement, checks, failures);

            // Test 3: Deserters quest spawns active target party
            RunDesertersQuestTest(behavior, targetOrder, chapterSettlement, checks, failures);

            // Test 4: Feudal cycle (GrantCharter T0 -> Upgrade -> Clan Tier 4 card limit -> Remove)
            RunFeudalCycleTest(behavior, targetOrder, checks, failures);

            // Test 5: AI evaluation pass integrity
            int beforeChapters = behavior.Chapters.Count;
            behavior.TriggerAiEvaluationPass();
            behavior.TriggerAiEvaluationPass();
            behavior.TriggerAiEvaluationPass();
            int afterChapters = behavior.Chapters.Count;
            bool invalidChapter = behavior.Chapters.Values.Any(c =>
                string.IsNullOrWhiteSpace(c.OrderId) || KnighthoodOrderManager.Instance.GetOrderById(c.OrderId) == null);
            if (invalidChapter)
                failures.Add("ai_evaluate produced a chapter with invalid OrderId.");
            else
                checks.Add($"ai_evaluate=PASS (chapters {beforeChapters} -> {afterChapters})");

            return FormatAndLogSuite("test_logic", checks, failures);
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("stage", GroupName)]
        public static string Stage(List<string> strings)
        {
            if (!KnighthoodOrderCheats.CheckCampaign(out string err)) return err;
            if (strings.Count < 1 || strings[0].Equals("list", StringComparison.OrdinalIgnoreCase))
            {
                return GetStageListText();
            }

            string stageName = strings[0].ToLowerInvariant();
            string? orderQuery = strings.Count > 1 ? strings[1] : null;
            var behavior = KnighthoodOrderCampaignBehavior.Current!;

            return stageName switch
            {
                "outsider" => SetupStageOutsider(behavior, orderQuery),
                "r1_r2" => SetupStageR1R2(behavior, orderQuery, readyForTrial: false),
                "r2_ready" => SetupStageR1R2(behavior, orderQuery, readyForTrial: true),
                "r3_arena" => SetupStageRankTrial(behavior, orderQuery, targetRank: 2, boostSkills: strings.Any(s => s.Equals("boost", StringComparison.OrdinalIgnoreCase))),
                "r4_trial" => SetupStageRankTrial(behavior, orderQuery, targetRank: 3, boostSkills: false),
                "r5_trial" => SetupStageRankTrial(behavior, orderQuery, targetRank: 4, boostSkills: false),
                "feudal" => SetupStageFeudal(behavior, orderQuery),
                "siege" => SetupStageSiege(behavior, orderQuery),
                "rivals" => SetupStageRivals(behavior),
                _ => $"Unknown stage '{stageName}'.\n{GetStageListText()}"
            };
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("audit_sim", GroupName)]
        public static string AuditSim(List<string> strings)
        {
            if (!KnighthoodOrderCheats.CheckCampaign(out string err)) return err;

            var behavior = KnighthoodOrderCampaignBehavior.Current!;
            string tag = strings.Count > 0 ? strings[0] : string.Empty;
            var snapshot = BkoSimulationAuditService.Capture(behavior);
            var (jsonPath, mdPath) = BkoSimulationAuditService.SaveStandaloneReport(snapshot, tag);

            CampaignDiagnosticsLogger.Log("debug_sim_audit", new
            {
                campaign_days = snapshot.CampaignElapsedDays,
                chapters = snapshot.TotalChapters,
                t0 = snapshot.ChaptersTier0,
                t1 = snapshot.ChaptersTier1,
                t2 = snapshot.ChaptersTier2,
                t3 = snapshot.ChaptersTier3,
                patron_lords_bko = snapshot.PatronLordSquires + snapshot.PatronLordKnights,
                patron_lords_with_bko = snapshot.PatronLordPartiesWithBko,
                patron_lords_total = snapshot.PatronLordPartiesTotal,
                report_md = mdPath
            });

            return $"{BkoSimulationAuditService.FormatConsoleSummary(snapshot)}\n\nSaved report:\n  MD  : {mdPath}\n  JSON: {jsonPath}";
        }

        [CommandLineFunctionality.CommandLineArgumentFunction("sim_watch", GroupName)]
        public static string SimWatch(List<string> strings)
        {
            if (!KnighthoodOrderCheats.CheckCampaign(out string err)) return err;
            var behavior = KnighthoodOrderCampaignBehavior.Current!;

            if (strings.Count == 0 || strings[0].Equals("help", StringComparison.OrdinalIgnoreCase))
            {
                string mode = Campaign.Current?.Options?.AccelerationMode.ToString() ?? "Unknown";
                return "Usage:\n" +
                       "  bko.sim_watch start [duration: e.g. 252 or 3y] [sample_days=21] [speed=12]\n" +
                       "  bko.sim_watch status\n" +
                       "  bko.sim_watch stop\n" +
                       $"Active calendar ({mode}): 1 year = {CampaignTime.DaysInYear} days (4 seasons x {CampaignTime.DaysInSeason} days). Prefer explicit real days (e.g. 252) for cross-mode tests.";
            }

            string action = strings[0].ToLowerInvariant();
            if (action == "status") return BkoSimulationAuditService.GetWatchStatus();
            if (action == "stop") return BkoSimulationAuditService.StopWatch(behavior, reachedTarget: false);
            if (action != "start") return "Unknown action. Use 'start', 'status', or 'stop'.";

            int targetDays = 252;
            if (strings.Count > 1 && !TryParseDurationDays(strings[1], out targetDays))
            {
                return $"Invalid duration '{strings[1]}'. Use integer days (e.g. 252) or years with 'y' suffix (e.g. 2y, 1.5y).";
            }

            int sampleDays = 21;
            if (strings.Count > 2 && (!int.TryParse(strings[2], out sampleDays) || sampleDays <= 0))
            {
                return $"Invalid sample_days '{strings[2]}'. Expected a positive integer.";
            }

            float speed = 12f;
            if (strings.Count > 3 && (!float.TryParse(strings[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out speed) || speed <= 0f))
            {
                return $"Invalid speed '{strings[3]}'. Expected a positive number (1..15).";
            }

            return BkoSimulationAuditService.StartWatch(behavior, targetDays, sampleDays, speed);
        }

        private static bool TryParseDurationDays(string raw, out int days)
        {
            days = 0;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            string trimmed = raw.Trim().ToLowerInvariant();
            if (trimmed.EndsWith("y", StringComparison.Ordinal))
            {
                string numPart = trimmed.Substring(0, trimmed.Length - 1);
                if (double.TryParse(numPart, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double years) && years > 0)
                {
                    days = Math.Max(1, (int)Math.Round(years * CampaignTime.DaysInYear));
                    return true;
                }
                return false;
            }
            if (trimmed.EndsWith("d", StringComparison.Ordinal))
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 1);
            }
            return int.TryParse(trimmed, out days) && days > 0;
        }

        #region Smoke & Logic Helpers

        private static void VerifyRelicHelmetAttributePatch(List<string> checks, List<string> failures)
        {
            var manager = KnighthoodOrderManager.Instance;
            if (manager.RelicHelmetAttributeByItemId.Count == 0)
            {
                failures.Add("No R5 relic helmet registered in RelicHelmetAttributeByItemId.");
                return;
            }

            var hero = Hero.MainHero;
            var equipment = hero.BattleEquipment;
            EquipmentElement originalHead = equipment[EquipmentIndex.Head];
            int verifiedCount = 0;
            try
            {
                foreach (var entry in manager.RelicHelmetAttributeByItemId)
                {
                    var relicItem = MBObjectManager.Instance?.GetObject<ItemObject>(entry.Key);
                    var attr = MBObjectManager.Instance?.GetObject<CharacterAttribute>(entry.Value.ToLowerInvariant());
                    if (relicItem == null || attr == null)
                    {
                        failures.Add($"Could not resolve relic item '{entry.Key}' or attribute '{entry.Value}'.");
                        continue;
                    }

                    equipment[EquipmentIndex.Head] = EquipmentElement.Invalid;
                    int baseGetAttr = hero.GetAttributeValue(attr);
                    int basePropAttr = hero.CharacterAttributes.GetPropertyValue(attr);

                    equipment[EquipmentIndex.Head] = new EquipmentElement(relicItem);
                    int boostedGetAttr = hero.GetAttributeValue(attr);
                    int boostedPropAttr = hero.CharacterAttributes.GetPropertyValue(attr);

                    if (boostedGetAttr != baseGetAttr + 1 || boostedPropAttr != basePropAttr + 1)
                    {
                        failures.Add($"Relic '{relicItem.StringId}' (+1 {attr.StringId}) failed: GetAttributeValue {baseGetAttr}->{boostedGetAttr}, CharacterAttributes {basePropAttr}->{boostedPropAttr}.");
                    }
                    else
                    {
                        verifiedCount++;
                    }
                }
            }
            finally
            {
                equipment[EquipmentIndex.Head] = originalHead;
            }

            if (verifiedCount == manager.RelicHelmetAttributeByItemId.Count)
            {
                checks.Add($"relic_attr_patch=PASS ({verifiedCount}/{manager.RelicHelmetAttributeByItemId.Count} R5 helmets)");
            }
        }

        private static Settlement? FindOrCreateChapterSettlement(KnighthoodOrderCampaignBehavior behavior, KnighthoodOrder order)
        {
            var existing = behavior.Chapters
                .Where(c => string.Equals(c.Value.OrderId, order.Id, StringComparison.OrdinalIgnoreCase) && c.Value.ChapterTier >= 1)
                .Select(c => Settlement.Find(c.Key))
                .FirstOrDefault(s => s != null && s.IsTown);
            if (existing != null) return existing;

            var candidate = Settlement.Find("town_V3") ?? Town.AllTowns.FirstOrDefault(t => !behavior.HasChapter(t.Settlement))?.Settlement;
            if (candidate != null && !behavior.HasChapter(candidate))
            {
                behavior.FoundChapter(candidate, order);
            }
            return candidate;
        }

        private static void RunNegativeRelationQuestTest(
            KnighthoodOrderCampaignBehavior behavior,
            KnighthoodOrder order,
            Settlement settlement,
            List<string> checks,
            List<string> failures)
        {
            int prevRel = behavior.GetOrderRelation(order);
            try
            {
                behavior.SetOrderRelation(order, 15);
                var quest = behavior.ForceStartQuest(order, settlement, OrderQuestType.DeliverMessage);
                if (quest == null)
                {
                    failures.Add("neg_relation_cancel: ForceStartQuest(DeliverMessage) returned null.");
                    return;
                }

                behavior.SetOrderRelation(order, -20);
                if (behavior.DebugHasActiveQuest(order.Id))
                {
                    failures.Add("neg_relation_cancel: Quest remained active after SetOrderRelation(-20).");
                    behavior.DebugCancelAllActiveOrderQuests();
                }
                else
                {
                    checks.Add("neg_relation_cancel=PASS");
                }
            }
            finally
            {
                behavior.SetOrderRelation(order, prevRel);
            }
        }

        private static void RunWarhorseQuestTest(
            KnighthoodOrderCampaignBehavior behavior,
            KnighthoodOrder order,
            Settlement settlement,
            List<string> checks,
            List<string> failures)
        {
            var warhorse = MBObjectManager.Instance?.GetObjectTypeList<ItemObject>()?
                .FirstOrDefault(i => i.HasHorseComponent && i.HorseComponent.IsMount && i.ItemCategory == DefaultItemCategories.WarHorse);
            if (warhorse == null)
            {
                failures.Add("warhorse_quest: No WarHorse item found in MBObjectManager.");
                return;
            }

            try
            {
                var quest = behavior.ForceStartQuest(order, settlement, OrderQuestType.WarhorseDelivery);
                if (quest == null)
                {
                    failures.Add("warhorse_quest: ForceStartQuest(WarhorseDelivery) returned null.");
                    return;
                }

                MobileParty.MainParty.ItemRoster.AddToCounts(warhorse, 3);
                if (!quest.IsObjectiveCompleted)
                {
                    failures.Add($"warhorse_quest: IsObjectiveCompleted=false after adding 3x {warhorse.StringId} (count={quest.GetCurrentWarhorseCount()}).");
                }
                else
                {
                    checks.Add($"warhorse_quest=PASS ({warhorse.StringId})");
                }
            }
            finally
            {
                MobileParty.MainParty.ItemRoster.AddToCounts(warhorse, -3);
                behavior.DebugCancelAllActiveOrderQuests();
            }
        }

        private static void RunDesertersQuestTest(
            KnighthoodOrderCampaignBehavior behavior,
            KnighthoodOrder order,
            Settlement settlement,
            List<string> checks,
            List<string> failures)
        {
            try
            {
                var quest = behavior.ForceStartQuest(order, settlement, OrderQuestType.PurgeOutlawHost);
                if (quest == null)
                {
                    failures.Add("deserters_quest: ForceStartQuest(PurgeOutlawHost) returned null.");
                    return;
                }

                bool hasActiveParty = behavior.CaptureDebugSnapshot().ActiveOrderQuests.Values.Any(q =>
                    q.OrderId == order.Id &&
                    !string.IsNullOrEmpty(q.TargetPartyId) &&
                    Campaign.Current.CampaignObjectManager.Find<MobileParty>(q.TargetPartyId)?.IsActive == true);

                if (hasActiveParty && quest.IsOngoing)
                    checks.Add("deserters_quest=PASS");
                else
                    failures.Add($"deserters_quest: Quest ongoing={quest.IsOngoing}, activeTargetParty={hasActiveParty} after ForceStartQuest.");
            }
            finally
            {
                behavior.DebugCancelAllActiveOrderQuests();
            }
        }

        private static void RunFeudalCycleTest(
            KnighthoodOrderCampaignBehavior behavior,
            KnighthoodOrder order,
            List<string> checks,
            List<string> failures)
        {
            var freeTowns = Town.AllTowns
                .Where(t => !behavior.HasChapter(t.Settlement) && t.Settlement.OwnerClan != Clan.PlayerClan)
                .Select(t => t.Settlement)
                .Take(3)
                .ToList();
            if (freeTowns.Count < 3)
            {
                failures.Add("feudal_cycle: Need at least 3 free towns without chapters.");
                return;
            }

            var originalOwners = freeTowns.ToDictionary(s => s, s => s.OwnerClan);
            int prevRel = behavior.GetOrderRelation(order);
            try
            {
                EnsurePlayerClanTier(4);
                behavior.SetOrderRelation(order, 25);

                foreach (var s in freeTowns)
                {
                    ChangeOwnerOfSettlementAction.ApplyByDefault(Hero.MainHero, s);
                }

                // Clear any existing player chapters on unrelated settlements would be destructive; test directly on freeTowns[0..2]
                if (!behavior.GrantCharter(freeTowns[0], order))
                {
                    checks.Add("feudal_cycle=SKIPPED (player clan already at chapter card cap)");
                    return;
                }

                bool upgraded = behavior.UpgradeChapter(freeTowns[0]) || behavior.FoundChapter(freeTowns[0], order);
                var data = behavior.GetChapterData(freeTowns[0]);
                bool t0Check = data != null && data.OrderId == order.Id;
                Hero? preceptor = data?.PreceptorHero;
                Clan playerClan = Clan.PlayerClan;
                bool preceptorClanless = preceptor == null
                    || (preceptor.Clan == null && !playerClan.Heroes.Contains(preceptor) && !playerClan.AliveLords.Contains(preceptor));

                behavior.GrantCharter(freeTowns[1], order);
                bool thirdBlocked = !behavior.DebugCanGrantChapterCard(playerClan, freeTowns[2]);

                if (t0Check && thirdBlocked && preceptorClanless)
                    checks.Add($"feudal_cycle=PASS (upgraded={upgraded}, 3rd_fief_blocked=true, preceptor_clanless=true)");
                else
                    failures.Add($"feudal_cycle: t0Check={t0Check}, thirdBlocked={thirdBlocked}, preceptorClanless={preceptorClanless}");
            }
            finally
            {
                behavior.RemoveChapter(freeTowns[0]);
                behavior.RemoveChapter(freeTowns[1]);
                foreach (var kvp in originalOwners)
                {
                    if (kvp.Value?.Leader != null)
                        ChangeOwnerOfSettlementAction.ApplyByDefault(kvp.Value.Leader, kvp.Key);
                }
                behavior.SetOrderRelation(order, prevRel);
            }
        }

        private static void VerifyChapterPreceptorsClanless(KnighthoodOrderCampaignBehavior behavior, List<string> checks, List<string> failures)
        {
            int checkedPreceptors = 0;
            int violations = 0;
            foreach (var kvp in behavior.Chapters)
            {
                Hero? preceptor = kvp.Value?.PreceptorHero;
                if (preceptor == null || !preceptor.IsAlive) continue;
                checkedPreceptors++;
                if (preceptor.Clan != null || Clan.PlayerClan?.Heroes.Contains(preceptor) == true || Clan.PlayerClan?.AliveLords.Contains(preceptor) == true)
                {
                    violations++;
                    failures.Add($"Preceptor '{preceptor.Name}' at '{kvp.Key}' belongs to clan '{preceptor.Clan?.StringId ?? "PlayerClan"}'.");
                }
                if (preceptor.GovernorOf != null)
                {
                    violations++;
                    failures.Add($"Preceptor '{preceptor.Name}' at '{kvp.Key}' is assigned as governor of '{preceptor.GovernorOf.Name}'.");
                }
                if (preceptor.PartyBelongedTo != null)
                {
                    violations++;
                    failures.Add($"Preceptor '{preceptor.Name}' at '{kvp.Key}' is inside party '{preceptor.PartyBelongedTo.StringId}'.");
                }
            }
            if (violations == 0)
            {
                checks.Add($"chapter_preceptors_clanless=PASS ({checkedPreceptors} checked)");
            }
        }

        private static void VerifyOrderOrganizationsBaseline(KnighthoodOrderCampaignBehavior behavior, List<string> checks, List<string> failures)
        {
            int checkedOrgs = 0;
            int violations = 0;
            foreach (KnighthoodOrder order in KnighthoodOrderManager.Instance.Orders)
            {
                Clan? clan = behavior.GetOrderOrganizationClan(order);
                checkedOrgs++;
                if (clan == null)
                {
                    violations++;
                    failures.Add($"Order '{order.Id}' has no registered organization clan.");
                    continue;
                }
                if (clan.IsEliminated)
                {
                    violations++;
                    failures.Add($"Order '{order.Id}' organization clan '{clan.StringId}' is eliminated.");
                }
                if (clan.Tier < 1)
                {
                    violations++;
                    failures.Add($"Order '{order.Id}' organization clan '{clan.StringId}' has Tier {clan.Tier} (expected >= 1).");
                }
                if (clan.InitialHomeSettlement == null)
                {
                    violations++;
                    failures.Add($"Order '{order.Id}' organization clan '{clan.StringId}' has no InitialHomeSettlement.");
                }
            }
            if (violations == 0)
            {
                checks.Add($"order_organizations_baseline=PASS ({checkedOrgs} checked, Tier>=1)");
            }
        }

        private static string FormatAndLogSuite(string suite, List<string> checks, List<string> failures)
        {
            bool passed = failures.Count == 0;
            CampaignDiagnosticsLogger.Log($"debug_{suite}", new { passed, checks, failures });

            var sb = new StringBuilder();
            sb.AppendLine(passed ? $"PASS ({suite}): {checks.Count} check(s) ok." : $"FAIL ({suite}): {failures.Count} failure(s), {checks.Count} ok.");
            foreach (string c in checks) sb.AppendLine($"  [OK] {c}");
            foreach (string f in failures) sb.AppendLine($"  [FAIL] {f}");
            return sb.ToString().TrimEnd();
        }

        #endregion

        #region Stage Helpers

        private static string GetStageListText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== BKO Hybrid Test Stages (bko.stage <name> [order_id]) ===");
            sb.AppendLine("  outsider  - Chapter + Pravend teleport + grain/gold for Outsider & GM reconciliation checks");
            sb.AppendLine("  r1_r2     - Clan Tier 2+, 300k gold, rel 15, teleport to chapter for oath");
            sb.AppendLine("  r2_ready  - Fill rank points to R2 threshold (40) for map notification + 0/2 block + R2 armory");
            sb.AppendLine("  r3_arena  - Fill rank points to R3 threshold (120) [add 'boost' for 250 OneHanded/200 Athletics]");
            sb.AppendLine("  r4_trial  - Fill rank points to R4 threshold (280), heal, +12 order troops, clear blocking quests");
            sb.AppendLine("  r5_trial  - Fill rank points to R5 threshold (520), heal, 35+ order troops for Grand Champion + R5 helm");
            sb.AppendLine("  feudal    - Player kingdom, Clan Tier 4, 500k gold, 500 inf, 2 free towns, rel 25 order_solar_eagle");
            sb.AppendLine("  siege     - Enemy T3 chapter + patrol, declare war, +150 knights, teleport to walls for PRE_SIEGE save");
            sb.AppendLine("  rivals    - Enable InterOrderHostility and spawn order_steel_lily vs order_silver_wolf nearby");
            return sb.ToString().TrimEnd();
        }

        private static string SetupStageOutsider(KnighthoodOrderCampaignBehavior behavior, string? orderQuery)
        {
            var order = KnighthoodOrderCheats.ResolveOrder(orderQuery ?? "order_steel_lily")
                ?? KnighthoodOrderManager.Instance.Orders.First();
            var settlement = Settlement.Find(order.GrandmasterSettlementId) ?? FindOrCreateChapterSettlement(behavior, order);
            if (settlement == null) return "FAIL: Could not resolve settlement.";
            if (!behavior.HasChapter(settlement)) behavior.FoundChapter(settlement, order);

            EnsurePlayerGold(10000);
            ItemObject? grain = DefaultItems.Grain;
            if (grain != null) MobileParty.MainParty.ItemRoster.AddToCounts(grain, 20);
            TeleportPlayerToSettlement(settlement);

            return $"STAGE outsider ready at {settlement.Name} ({order.Name}).\n" +
                   "Manual checks:\n" +
                   "  1. Enter Chapterhouse -> verify Armory/Recruitment locked for Outsider, Quest Board cap = 1.\n" +
                   "  2. Test 'village' / 'warhorse' / 'deserters' quests.\n" +
                   $"  3. Run 'bko.set_relation {order.Id} -20' -> verify auto-cancel, then talk to Grandmaster in Keep.";
        }

        private static string SetupStageR1R2(KnighthoodOrderCampaignBehavior behavior, string? orderQuery, bool readyForTrial)
        {
            var order = KnighthoodOrderCheats.ResolveOrder(orderQuery ?? "order_steel_lily")
                ?? KnighthoodOrderManager.Instance.Orders.First();
            var settlement = FindOrCreateChapterSettlement(behavior, order);
            if (settlement == null) return "FAIL: Could not resolve chapter settlement.";

            EnsurePlayerClanTier(2);
            EnsurePlayerGold(300000);
            behavior.SetOrderRelation(order, Math.Max(15, behavior.GetOrderRelation(order)));
            TeleportPlayerToSettlement(settlement);

            if (readyForTrial)
            {
                if (!behavior.IsMember(order.Id)) behavior.SetPlayerRank(order.Id, 1);
                int cap = behavior.GetNextRankPointsCap(order.Id);
                int cur = behavior.GetOrderRankPoints(order.Id);
                if (cap > cur) behavior.AddRankPoints(order.Id, cap - cur);
                return $"STAGE r2_ready at {settlement.Name} ({order.Name}, {behavior.GetOrderRankPoints(order.Id)}/{cap} pts).\n" +
                       "Manual checks:\n" +
                       "  1. Verify map notification 'Investiture Trial Ready' + 'Show Chapterhouse' button.\n" +
                       "  2. Ask Preceptor for promotion -> verify 0/2 duty block -> complete 2 different quest types -> promote to R2.\n" +
                       "  3. Open R2 Armory (verify right side empty, buy item) & Recruitment (Squires unlocked, Knights locked).";
            }

            return $"STAGE r1_r2 at {settlement.Name} ({order.Name}).\n" +
                   "Manual checks: Enter Chapterhouse -> talk to Preceptor -> swear oath (Rank 1) -> check member Quest Board.";
        }

        private static string SetupStageRankTrial(KnighthoodOrderCampaignBehavior behavior, string? orderQuery, int targetRank, bool boostSkills)
        {
            var order = KnighthoodOrderCheats.ResolveOrder(orderQuery)
                ?? KnighthoodOrderManager.Instance.Orders.First();
            if (!behavior.IsMember(order.Id) || behavior.GetPlayerProgressionRank(order.Id) < targetRank)
            {
                behavior.SetPlayerRank(order.Id, targetRank);
            }

            int cap = behavior.GetNextRankPointsCap(order.Id);
            int cur = behavior.GetOrderRankPoints(order.Id);
            if (cap > cur) behavior.AddRankPoints(order.Id, cap - cur);

            behavior.DebugCancelAllActiveOrderQuests();
            HealMainParty();

            var settlement = FindOrCreateChapterSettlement(behavior, order);
            if (settlement != null) TeleportPlayerToSettlement(settlement);

            if (targetRank == 2)
            {
                if (boostSkills)
                {
                    Hero.MainHero.HeroDeveloper.SetInitialSkillLevel(DefaultSkills.OneHanded, 250);
                    Hero.MainHero.HeroDeveloper.SetInitialSkillLevel(DefaultSkills.Athletics, 200);
                }
                return $"STAGE r3_arena ready at {settlement?.Name} ({order.Name}, {behavior.GetOrderRankPoints(order.Id)}/{cap} pts).\n" +
                       "Manual checks: Talk to Preceptor -> Chapterhouse menu 'Enter the Arena for the Trial of Arms' -> win 3 rounds -> verify R3 + Lance relic.";
            }

            if (targetRank == 3)
            {
                EnsureOrderTroops(order, squires: 6, knights: 6);
                return $"STAGE r4_trial ready at {settlement?.Name} ({order.Name}, {behavior.GetOrderRankPoints(order.Id)}/{cap} pts).\n" +
                       "Manual checks: Accept Commander Trial -> fight Hostile Incursion Host manually -> verify order livery, shield heraldry, clan banner intact, and investiture popup + relic on turn-in.";
            }

            EnsureOrderTroops(order, squires: 15, knights: 20);
            return $"STAGE r5_trial ready at {settlement?.Name} ({order.Name}, {behavior.GetOrderRankPoints(order.Id)}/{cap} pts).\n" +
                   "Manual checks: Accept Consecrated Host (Preceptor or Grandmaster) -> defeat Grand Champion's Host -> verify R5 Helmet tooltip 'Relic Blessing: +1 Vigor'.";
        }

        private static string SetupStageFeudal(KnighthoodOrderCampaignBehavior behavior, string? orderQuery)
        {
            var order = KnighthoodOrderCheats.ResolveOrder(orderQuery ?? "order_solar_eagle")
                ?? KnighthoodOrderManager.Instance.Orders.First();

            EnsurePlayerGold(500000);
            EnsurePlayerClanTier(4);
            if (Clan.PlayerClan.Kingdom == null)
            {
                Campaign.Current.KingdomManager.CreateKingdom(
                    Clan.PlayerClan.Name, Clan.PlayerClan.InformalName, Clan.PlayerClan.Culture, Clan.PlayerClan);
            }
            GainKingdomInfluenceAction.ApplyForDefault(Hero.MainHero, 500f);
            behavior.SetOrderRelation(order, Math.Max(25, behavior.GetOrderRelation(order)));

            var towns = new[] { Settlement.Find("town_EW2"), Settlement.Find("town_ES2") }
                .Where(s => s != null && !behavior.HasChapter(s))
                .ToList();
            if (towns.Count < 2)
            {
                towns = Town.AllTowns
                    .Where(t => !behavior.HasChapter(t.Settlement))
                    .Select(t => t.Settlement)
                    .Take(2)
                    .ToList();
            }

            foreach (var s in towns)
            {
                if (s != null && s.OwnerClan != Clan.PlayerClan)
                    ChangeOwnerOfSettlementAction.ApplyByDefault(Hero.MainHero, s);
            }

            if (towns.Count > 0 && towns[0] != null) TeleportPlayerToSettlement(towns[0]);

            return $"STAGE feudal ready. Towns: {string.Join(", ", towns.Where(t => t != null).Select(t => t!.Name))}.\n" +
                   "Manual checks:\n" +
                   $"  1. Enter {towns.FirstOrDefault()?.Name} -> click 'Grant a chapter charter' -> choose {order.Name}.\n" +
                   "  2. Check Manage Town queue (Tier 0), upgrade to T1, enter Keep -> Lord's Hall (Preceptor + 2 knights).\n" +
                   "  3. Upgrade to T3 -> spawn patrol -> test R3 order block vs R4 Escort/Resume Patrol.";
        }

        private static string SetupStageSiege(KnighthoodOrderCampaignBehavior behavior, string? orderQuery)
        {
            var playerKingdom = Clan.PlayerClan.Kingdom;
            if (playerKingdom == null)
            {
                Campaign.Current.KingdomManager.CreateKingdom(
                    Clan.PlayerClan.Name, Clan.PlayerClan.InformalName, Clan.PlayerClan.Culture, Clan.PlayerClan);
                playerKingdom = Clan.PlayerClan.Kingdom;
            }

            var target = behavior.Chapters
                .Select(c => Settlement.Find(c.Key))
                .FirstOrDefault(s => s != null && s.IsTown && s.MapFaction != null && s.MapFaction != Hero.MainHero.MapFaction && s.MapFaction.IsKingdomFaction);

            if (target == null)
            {
                var order = KnighthoodOrderCheats.ResolveOrder(orderQuery ?? "order_steel_lily") ?? KnighthoodOrderManager.Instance.Orders.First();
                target = Town.AllTowns.FirstOrDefault(t => t.Settlement.MapFaction != Hero.MainHero.MapFaction && t.Settlement.MapFaction.IsKingdomFaction)?.Settlement;
                if (target != null && !behavior.HasChapter(target)) behavior.FoundChapter(target, order);
            }

            if (target == null) return "FAIL: No enemy town available for siege stage.";

            while ((behavior.GetChapterData(target)?.ChapterTier ?? 0) < 3)
            {
                behavior.UpgradeChapter(target);
            }

            var chapterOrder = behavior.GetChapterOrder(target);
            if (chapterOrder != null) behavior.ForceSpawnChapterPatrol(target, chapterOrder);

            if (!FactionManager.IsAtWarAgainstFaction(Hero.MainHero.MapFaction, target.MapFaction))
            {
                DeclareWarAction.ApplyByDefault(Hero.MainHero.MapFaction, target.MapFaction);
            }

            var assaultOrder = KnighthoodOrderCheats.ResolveOrder(orderQuery ?? "order_solar_eagle") ?? chapterOrder ?? KnighthoodOrderManager.Instance.Orders.First();
            EnsureOrderTroops(assaultOrder, squires: 0, knights: 150);
            TeleportPlayerToSettlement(target);

            return $"STAGE siege ready at {target.Name} (Chapter: {chapterOrder?.Name}, Tier 3 + patrol).\n" +
                   "Manual checks:\n" +
                   "  1. Besiege town, build camp, SAVE as 'TEST_SAVE2_PRE_SIEGE'.\n" +
                   "  2. Capture town and reload to verify Show Mercy (+10 rel), Pillage (T3->T2 + patrol->Errant), Devastate (downgrade/destroy).";
        }

        private static string SetupStageRivals(KnighthoodOrderCampaignBehavior behavior)
        {
            if (KnighthoodOrderSettings.Instance != null)
            {
                KnighthoodOrderSettings.Instance.InterOrderHostility = true;
            }

            var lily = KnighthoodOrderManager.Instance.GetOrderById("order_steel_lily");
            var wolf = KnighthoodOrderManager.Instance.GetOrderById("order_silver_wolf");
            if (lily == null || wolf == null) return "FAIL: Could not find order_steel_lily or order_silver_wolf.";

            var p1 = behavior.ForceSpawnRoamingParty(lily);
            var p2 = behavior.ForceSpawnRoamingParty(wolf);
            if (p1?.HomeSettlement != null) p1.SetMovePatrolAroundSettlement(p1.HomeSettlement, MobileParty.NavigationType.Default, false);
            if (p2?.HomeSettlement != null) p2.SetMovePatrolAroundSettlement(p2.HomeSettlement, MobileParty.NavigationType.Default, false);
            string patrolTarget = p1?.HomeSettlement?.Name?.ToString() ?? "nearest settlement";
            return $"STAGE rivals ready (InterOrderHostility=ON). Spawned '{p1?.Name}' and '{p2?.Name}' patrolling around {patrolTarget}.\n" +
                   "Manual checks: Talk to one errant company -> let them clash -> click battle -> verify free side selection.";
        }

        private static void TeleportPlayerToSettlement(Settlement settlement)
        {
            MobileParty.MainParty.Position = settlement.GatePosition;
            MobileParty.MainParty.SetMoveModeHold();
            if (GameStateManager.Current?.ActiveState is MapState mapState)
            {
                mapState.Handler?.ResetCamera(resetDistance: true, teleportToMainParty: true);
                mapState.Handler?.TeleportCameraToMainParty();
            }
        }

        private static void EnsurePlayerGold(int minimumGold)
        {
            int missing = minimumGold - Hero.MainHero.Gold;
            if (missing > 0) Hero.MainHero.ChangeHeroGold(missing);
        }

        private static void EnsurePlayerClanTier(int targetTier)
        {
            while (Clan.PlayerClan.Tier < targetTier)
            {
                GainRenownAction.Apply(Hero.MainHero, 150f, doNotNotify: true);
            }
        }

        private static void HealMainParty()
        {
            if (MobileParty.MainParty.MapEvent != null) return;
            for (int i = 0; i < PartyBase.MainParty.MemberRoster.Count; i++)
            {
                TroopRosterElement elem = PartyBase.MainParty.MemberRoster.GetElementCopyAtIndex(i);
                if (elem.Character.IsHero)
                    elem.Character.HeroObject.Heal(elem.Character.HeroObject.MaxHitPoints);
                else
                    MobileParty.MainParty.Party.AddToMemberRosterElementAtIndex(i, 0, -PartyBase.MainParty.MemberRoster.GetElementWoundedNumber(i));
            }
        }

        private static void EnsureOrderTroops(KnighthoodOrder order, int squires, int knights)
        {
            if (squires > 0 && order.Troops.Count > 0)
            {
                var squire = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[0].Id);
                if (squire != null) MobileParty.MainParty.MemberRoster.AddToCounts(squire, squires);
            }
            if (knights > 0 && order.Troops.Count > 1)
            {
                var knight = MBObjectManager.Instance?.GetObject<CharacterObject>(order.Troops[1].Id);
                if (knight != null) MobileParty.MainParty.MemberRoster.AddToCounts(knight, knights);
            }
        }

        #endregion
    }
}
#endif
