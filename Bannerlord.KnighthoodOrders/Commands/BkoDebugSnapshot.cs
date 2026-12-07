#if DEBUG
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Quests;
using Newtonsoft.Json;

namespace Bannerlord.KnighthoodOrders.Commands
{
    internal sealed class BkoDebugSnapshot
    {
        public string SchemaTag { get; set; } = "bko-snapshot-v2";
        public string CapturedAtUtc { get; set; } = string.Empty;
        public double CampaignElapsedDays { get; set; }
        public string ActivePlayerOrderId { get; set; } = string.Empty;
        public int PlayerProgressionSchemaVersion { get; set; }
        public bool HasInitializedStartingChapters { get; set; }
        public List<string> BannedOrderIds { get; set; } = new();
        public Dictionary<string, int> OrderRankPoints { get; set; } = new();
        public Dictionary<string, int> CelebratedRanks { get; set; } = new();
        public Dictionary<string, List<int>> CompletedMemberDutyTypesByOrder { get; set; } = new();
        public Dictionary<string, int> RequisitionQuotaKnights { get; set; } = new();
        public Dictionary<string, int> RequisitionQuotaBulwarks { get; set; } = new();
        public Dictionary<string, double> SeasonQuotaResetDays { get; set; } = new();
        public Dictionary<string, double> NextRoamingSpawnDays { get; set; } = new();
        public Dictionary<string, double> BoardRefreshDaysByOrder { get; set; } = new();
        public Dictionary<string, double> QuestTypeCooldownDays { get; set; } = new();
        public Dictionary<string, string> GrandmasterHeroIds { get; set; } = new();
        public Dictionary<string, string> OrganizationClanIds { get; set; } = new();
        public Dictionary<string, List<string>> RoamingPartiesByOrder { get; set; } = new();
        public Dictionary<string, string> OrderBattleContexts { get; set; } = new();
        public Dictionary<string, string> PendingErrantPartyOrders { get; set; } = new();
        public Dictionary<string, ChapterSnapshotEntry> Chapters { get; set; } = new();
        public Dictionary<string, QuestSnapshotEntry> ActiveOrderQuests { get; set; } = new();
        public Dictionary<string, QuestSnapshotEntry> QuestBoardOffers { get; set; } = new();
        public bool HasCustomOrder { get; set; }
        public string CustomOrderName { get; set; } = string.Empty;
        public string CustomOrderCultureId { get; set; } = string.Empty;
        public string CustomOrderBannerCode { get; set; } = string.Empty;
        public int CustomOrderCatalogCount { get; set; }
        public int CustomOrderPendingCount { get; set; }
        public Dictionary<int, string> CustomOrderSquireSlots { get; set; } = new();
        public Dictionary<int, string> CustomOrderKnightSlots { get; set; } = new();
        public int CustomOrderSquirePoolXp { get; set; }
        public int CustomOrderKnightPoolXp { get; set; }
        public int CustomOrderSquireXpRemainder { get; set; }
        public int CustomOrderKnightXpRemainder { get; set; }
        public int CustomOrderSquireLevel { get; set; }
        public int CustomOrderKnightLevel { get; set; }
        public Dictionary<string, int> CustomOrderSquireSkills { get; set; } = new();
        public Dictionary<string, int> CustomOrderKnightSkills { get; set; } = new();
        public Dictionary<int, int> CustomOrderIngotStock { get; set; } = new();
        public Dictionary<string, int> CustomOrderForgedQualities { get; set; } = new();
    }

    internal sealed class ChapterSnapshotEntry
    {
        public string OrderId { get; set; } = string.Empty;
        public int ChapterTier { get; set; }
        public double FoundingDateDays { get; set; }
        public string? PreceptorHeroId { get; set; }
        public string? ActivePatrolPartyId { get; set; }
        public double NextPatrolSpawnDays { get; set; }
        public bool IsAwaitingPlayerDecision { get; set; }
        public int LastPassiveGarrisonReplenishmentDay { get; set; }
        public int PatrolState { get; set; }
        public double NextPatrolChapterVisitDays { get; set; }
        public float PatrolBulwarkReplacementProgress { get; set; }
        public float PatrolKnightReplacementProgress { get; set; }
        public int LastPatrolLogisticsDay { get; set; }
        public string? RespondingToPartyId { get; set; }
        public List<string> VolunteerTroopIds { get; set; } = new();
    }

    internal sealed class QuestSnapshotEntry
    {
        public int QuestType { get; set; }
        public int State { get; set; }
        public string OrderId { get; set; } = string.Empty;
        public string SettlementId { get; set; } = string.Empty;
        public string? TargetPartyId { get; set; }
        public string? TargetSettlementId { get; set; }
        public string? TargetHideoutId { get; set; }
        public int TargetItemCount { get; set; }
        public int RewardFavor { get; set; }
        public int RewardGold { get; set; }
        public int RequiredRank { get; set; }
        public int RewardRankPoints { get; set; }
        public double ExpirationDays { get; set; }

        public static QuestSnapshotEntry From(OrderQuestData data) => new()
        {
            QuestType = (int)data.QuestType,
            State = (int)data.State,
            OrderId = data.OrderId ?? string.Empty,
            SettlementId = data.SettlementId ?? string.Empty,
            TargetPartyId = data.TargetPartyId,
            TargetSettlementId = data.TargetSettlementId,
            TargetHideoutId = data.TargetHideoutId,
            TargetItemCount = data.TargetItemCount,
            RewardFavor = data.RewardFavor,
            RewardGold = data.RewardGold,
            RequiredRank = data.RequiredRank,
            RewardRankPoints = data.RewardRankPoints,
            ExpirationDays = Math.Round(data.ExpirationTime.ToDays, 4)
        };

        public static QuestSnapshotEntry From(KnighthoodOrderQuest quest) => new()
        {
            QuestType = (int)quest.QuestType,
            State = (int)(quest.IsObjectiveCompleted ? OrderQuestState.ReadyToComplete : OrderQuestState.InProgress),
            OrderId = quest.OrderId ?? string.Empty,
            SettlementId = quest.ChapterSettlement?.StringId ?? string.Empty,
            TargetPartyId = quest.TargetParty?.StringId,
            TargetSettlementId = quest.TargetSettlement?.StringId,
            TargetHideoutId = quest.TargetHideout?.StringId,
            TargetItemCount = quest.TargetItemCount,
            RewardFavor = quest.RewardFavor,
            RewardGold = quest.RewardGold,
            RequiredRank = quest.RequiredRank,
            RewardRankPoints = quest.RewardRankPoints,
            ExpirationDays = Math.Round(quest.QuestDueTime.ToDays, 4)
        };
    }

    internal static class BkoDebugSnapshotStore
    {
        internal static string GetDirectory() => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Mount and Blade II Bannerlord",
            "Logs",
            "KnighthoodOrders");

        internal static string GetSnapshotPath(string tag)
        {
            string safeTag = string.IsNullOrWhiteSpace(tag) ? "default" : tag.Trim();
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                safeTag = safeTag.Replace(c, '_');
            }
            return Path.Combine(GetDirectory(), $"snapshot-{safeTag}.json");
        }

        internal static string Save(string tag, BkoDebugSnapshot snapshot)
        {
            Directory.CreateDirectory(GetDirectory());
            string path = GetSnapshotPath(tag);
            string json = JsonConvert.SerializeObject(snapshot, Formatting.Indented);
            File.WriteAllText(path, json, new UTF8Encoding(false));
            return path;
        }

        internal static BkoDebugSnapshot? Load(string tag, out string path)
        {
            path = GetSnapshotPath(tag);
            if (!File.Exists(path)) return null;
            string json = File.ReadAllText(path, new UTF8Encoding(false));
            return JsonConvert.DeserializeObject<BkoDebugSnapshot>(json);
        }

        internal static List<string> Diff(BkoDebugSnapshot expected, BkoDebugSnapshot actual)
        {
            var diffs = new List<string>();

            CompareValue(diffs, "ActivePlayerOrderId", expected.ActivePlayerOrderId, actual.ActivePlayerOrderId);
            CompareValue(diffs, "PlayerProgressionSchemaVersion", expected.PlayerProgressionSchemaVersion, actual.PlayerProgressionSchemaVersion);
            CompareValue(diffs, "HasInitializedStartingChapters", expected.HasInitializedStartingChapters, actual.HasInitializedStartingChapters);
            CompareValue(diffs, "CampaignElapsedDays", Math.Round(expected.CampaignElapsedDays, 3), Math.Round(actual.CampaignElapsedDays, 3));

            CompareList(diffs, "BannedOrderIds", expected.BannedOrderIds, actual.BannedOrderIds);
            CompareDict(diffs, "OrderRankPoints", expected.OrderRankPoints, actual.OrderRankPoints);
            CompareDict(diffs, "CelebratedRanks", expected.CelebratedRanks, actual.CelebratedRanks);
            CompareIntListDict(diffs, "CompletedMemberDutyTypesByOrder", expected.CompletedMemberDutyTypesByOrder, actual.CompletedMemberDutyTypesByOrder);
            CompareDict(diffs, "RequisitionQuotaKnights", expected.RequisitionQuotaKnights, actual.RequisitionQuotaKnights);
            CompareDict(diffs, "RequisitionQuotaBulwarks", expected.RequisitionQuotaBulwarks, actual.RequisitionQuotaBulwarks);
            CompareDoubleDict(diffs, "SeasonQuotaResetDays", expected.SeasonQuotaResetDays, actual.SeasonQuotaResetDays);
            CompareDoubleDict(diffs, "NextRoamingSpawnDays", expected.NextRoamingSpawnDays, actual.NextRoamingSpawnDays);
            CompareDoubleDict(diffs, "BoardRefreshDaysByOrder", expected.BoardRefreshDaysByOrder, actual.BoardRefreshDaysByOrder);
            CompareDoubleDict(diffs, "QuestTypeCooldownDays", expected.QuestTypeCooldownDays, actual.QuestTypeCooldownDays);
            CompareDict(diffs, "GrandmasterHeroIds", expected.GrandmasterHeroIds, actual.GrandmasterHeroIds);
            CompareDict(diffs, "OrganizationClanIds", expected.OrganizationClanIds, actual.OrganizationClanIds);
            CompareStringListDict(diffs, "RoamingPartiesByOrder", expected.RoamingPartiesByOrder, actual.RoamingPartiesByOrder);
            CompareDict(diffs, "OrderBattleContexts", expected.OrderBattleContexts, actual.OrderBattleContexts);
            CompareDict(diffs, "PendingErrantPartyOrders", expected.PendingErrantPartyOrders, actual.PendingErrantPartyOrders);
            CompareJsonDict(diffs, "Chapters", expected.Chapters, actual.Chapters);
            CompareJsonDict(diffs, "ActiveOrderQuests", expected.ActiveOrderQuests, actual.ActiveOrderQuests);
            CompareJsonDict(diffs, "QuestBoardOffers", expected.QuestBoardOffers, actual.QuestBoardOffers);
            CompareValue(diffs, "HasCustomOrder", expected.HasCustomOrder, actual.HasCustomOrder);
            CompareValue(diffs, "CustomOrderName", expected.CustomOrderName, actual.CustomOrderName);
            CompareValue(diffs, "CustomOrderCultureId", expected.CustomOrderCultureId, actual.CustomOrderCultureId);
            CompareValue(diffs, "CustomOrderBannerCode", expected.CustomOrderBannerCode, actual.CustomOrderBannerCode);
            CompareValue(diffs, "CustomOrderCatalogCount", expected.CustomOrderCatalogCount, actual.CustomOrderCatalogCount);
            CompareValue(diffs, "CustomOrderPendingCount", expected.CustomOrderPendingCount, actual.CustomOrderPendingCount);
            CompareJsonDict(diffs, "CustomOrderSquireSlots",
                expected.CustomOrderSquireSlots.ToDictionary(k => k.Key.ToString(), v => v.Value),
                actual.CustomOrderSquireSlots.ToDictionary(k => k.Key.ToString(), v => v.Value));
            CompareJsonDict(diffs, "CustomOrderKnightSlots",
                expected.CustomOrderKnightSlots.ToDictionary(k => k.Key.ToString(), v => v.Value),
                actual.CustomOrderKnightSlots.ToDictionary(k => k.Key.ToString(), v => v.Value));
            CompareValue(diffs, "CustomOrderSquirePoolXp", expected.CustomOrderSquirePoolXp, actual.CustomOrderSquirePoolXp);
            CompareValue(diffs, "CustomOrderKnightPoolXp", expected.CustomOrderKnightPoolXp, actual.CustomOrderKnightPoolXp);
            CompareValue(diffs, "CustomOrderSquireXpRemainder", expected.CustomOrderSquireXpRemainder, actual.CustomOrderSquireXpRemainder);
            CompareValue(diffs, "CustomOrderKnightXpRemainder", expected.CustomOrderKnightXpRemainder, actual.CustomOrderKnightXpRemainder);
            CompareValue(diffs, "CustomOrderSquireLevel", expected.CustomOrderSquireLevel, actual.CustomOrderSquireLevel);
            CompareValue(diffs, "CustomOrderKnightLevel", expected.CustomOrderKnightLevel, actual.CustomOrderKnightLevel);
            CompareJsonDict(diffs, "CustomOrderSquireSkills", expected.CustomOrderSquireSkills, actual.CustomOrderSquireSkills);
            CompareJsonDict(diffs, "CustomOrderKnightSkills", expected.CustomOrderKnightSkills, actual.CustomOrderKnightSkills);
            CompareJsonDict(diffs, "CustomOrderIngotStock",
                expected.CustomOrderIngotStock.ToDictionary(k => k.Key.ToString(), v => v.Value),
                actual.CustomOrderIngotStock.ToDictionary(k => k.Key.ToString(), v => v.Value));
            CompareJsonDict(diffs, "CustomOrderForgedQualities", expected.CustomOrderForgedQualities, actual.CustomOrderForgedQualities);

            return diffs;
        }

        private static void CompareValue<T>(List<string> diffs, string name, T expected, T actual)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                diffs.Add($"{name}: expected '{expected}' != actual '{actual}'");
            }
        }

        private static void CompareList(List<string> diffs, string name, List<string> expected, List<string> actual)
        {
            var e = expected.OrderBy(x => x, StringComparer.Ordinal).ToList();
            var a = actual.OrderBy(x => x, StringComparer.Ordinal).ToList();
            if (!e.SequenceEqual(a, StringComparer.Ordinal))
            {
                diffs.Add($"{name}: expected [{string.Join(", ", e)}] != actual [{string.Join(", ", a)}]");
            }
        }

        private static void CompareDict<TVal>(List<string> diffs, string name, Dictionary<string, TVal> expected, Dictionary<string, TVal> actual)
        {
            foreach (string key in expected.Keys.Union(actual.Keys).OrderBy(k => k, StringComparer.Ordinal))
            {
                bool hasE = expected.TryGetValue(key, out var eVal);
                bool hasA = actual.TryGetValue(key, out var aVal);
                if (!hasE || !hasA)
                {
                    diffs.Add($"{name}[{key}]: {(hasE ? "missing in actual" : "unexpected in actual")}");
                }
                else if (!EqualityComparer<TVal>.Default.Equals(eVal!, aVal!))
                {
                    diffs.Add($"{name}[{key}]: expected '{eVal}' != actual '{aVal}'");
                }
            }
        }

        private static void CompareDoubleDict(List<string> diffs, string name, Dictionary<string, double> expected, Dictionary<string, double> actual)
        {
            foreach (string key in expected.Keys.Union(actual.Keys).OrderBy(k => k, StringComparer.Ordinal))
            {
                bool hasE = expected.TryGetValue(key, out double eVal);
                bool hasA = actual.TryGetValue(key, out double aVal);
                if (!hasE || !hasA)
                {
                    diffs.Add($"{name}[{key}]: {(hasE ? "missing in actual" : "unexpected in actual")}");
                }
                else if (Math.Abs(eVal - aVal) > 0.002)
                {
                    diffs.Add($"{name}[{key}]: expected '{eVal:F4}' != actual '{aVal:F4}'");
                }
            }
        }

        private static void CompareIntListDict(List<string> diffs, string name, Dictionary<string, List<int>> expected, Dictionary<string, List<int>> actual)
        {
            foreach (string key in expected.Keys.Union(actual.Keys).OrderBy(k => k, StringComparer.Ordinal))
            {
                bool hasE = expected.TryGetValue(key, out var eVal);
                bool hasA = actual.TryGetValue(key, out var aVal);
                if (!hasE || !hasA)
                {
                    diffs.Add($"{name}[{key}]: {(hasE ? "missing in actual" : "unexpected in actual")}");
                    continue;
                }
                var eSorted = (eVal ?? new List<int>()).OrderBy(x => x).ToList();
                var aSorted = (aVal ?? new List<int>()).OrderBy(x => x).ToList();
                if (!eSorted.SequenceEqual(aSorted))
                {
                    diffs.Add($"{name}[{key}]: expected [{string.Join(", ", eSorted)}] != actual [{string.Join(", ", aSorted)}]");
                }
            }
        }

        private static void CompareStringListDict(List<string> diffs, string name, Dictionary<string, List<string>> expected, Dictionary<string, List<string>> actual)
        {
            foreach (string key in expected.Keys.Union(actual.Keys).OrderBy(k => k, StringComparer.Ordinal))
            {
                bool hasE = expected.TryGetValue(key, out var eVal);
                bool hasA = actual.TryGetValue(key, out var aVal);
                if (!hasE || !hasA)
                {
                    diffs.Add($"{name}[{key}]: {(hasE ? "missing in actual" : "unexpected in actual")}");
                    continue;
                }
                var eSorted = (eVal ?? new List<string>()).OrderBy(x => x, StringComparer.Ordinal).ToList();
                var aSorted = (aVal ?? new List<string>()).OrderBy(x => x, StringComparer.Ordinal).ToList();
                if (!eSorted.SequenceEqual(aSorted, StringComparer.Ordinal))
                {
                    diffs.Add($"{name}[{key}]: expected [{string.Join(", ", eSorted)}] != actual [{string.Join(", ", aSorted)}]");
                }
            }
        }

        private static void CompareJsonDict<TVal>(List<string> diffs, string name, Dictionary<string, TVal> expected, Dictionary<string, TVal> actual)
        {
            foreach (string key in expected.Keys.Union(actual.Keys).OrderBy(k => k, StringComparer.Ordinal))
            {
                bool hasE = expected.TryGetValue(key, out var eVal);
                bool hasA = actual.TryGetValue(key, out var aVal);
                if (!hasE || !hasA)
                {
                    diffs.Add($"{name}[{key}]: {(hasE ? "missing in actual" : "unexpected in actual")}");
                    continue;
                }
                string eJson = JsonConvert.SerializeObject(eVal);
                string aJson = JsonConvert.SerializeObject(aVal);
                if (!string.Equals(eJson, aJson, StringComparison.Ordinal))
                {
                    diffs.Add($"{name}[{key}]: mismatch ({eJson} != {aJson})");
                }
            }
        }
    }
}
#endif
