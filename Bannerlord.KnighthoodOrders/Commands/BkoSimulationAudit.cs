#if DEBUG
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Services;
using Newtonsoft.Json;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Buildings;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Commands
{
    internal sealed class BkoSimulationAuditSnapshot
    {
        public string CapturedAtUtc { get; set; } = string.Empty;
        public string CampaignDate { get; set; } = string.Empty;
        public string AccelerationMode { get; set; } = string.Empty;
        public int CalendarDaysInYear { get; set; }
        public double CampaignElapsedDays { get; set; }
        public double CampaignElapsedYears { get; set; }
        public int WatchElapsedDays { get; set; }

        public int TotalChapters { get; set; }
        public int ChaptersTier0 { get; set; }
        public int ChaptersTier1 { get; set; }
        public int ChaptersTier2 { get; set; }
        public int ChaptersTier3 { get; set; }
        public int TownChapters { get; set; }
        public int CastleChapters { get; set; }
        public int PlayerChapters { get; set; }
        public int AiChapters { get; set; }

        public int TotalChapterGarrisonMen { get; set; }
        public int TotalChapterGarrisonSquires { get; set; }
        public int TotalChapterGarrisonKnights { get; set; }

        public int OtherGarrisonsWithBkoCount { get; set; }
        public int TotalOtherGarrisonSquires { get; set; }
        public int TotalOtherGarrisonKnights { get; set; }

        public int TotalVolunteerSlotsFilled { get; set; }
        public int TotalVolunteerSquires { get; set; }
        public int TotalVolunteerKnights { get; set; }

        public int ActivePatrolCount { get; set; }
        public int TotalPatrolSquires { get; set; }
        public int TotalPatrolKnights { get; set; }

        public int ActiveRoamingCount { get; set; }
        public int TotalRoamingSquires { get; set; }
        public int TotalRoamingKnights { get; set; }

        public int PatronClanCount { get; set; }
        public int PatronLordPartiesTotal { get; set; }
        public int PatronLordPartiesWithBko { get; set; }
        public int PatronLordTotalMen { get; set; }
        public int PatronLordSquires { get; set; }
        public int PatronLordKnights { get; set; }
        public double PatronLordBkoPercent { get; set; }
        public int PatronLordMaxBkoInSingleParty { get; set; }

        public int OtherAiLordPartiesTotal { get; set; }
        public int OtherAiLordPartiesWithBko { get; set; }
        public int OtherAiLordTotalMen { get; set; }
        public int OtherAiLordSquires { get; set; }
        public int OtherAiLordKnights { get; set; }

        public List<ChapterAuditEntry> ChapterDetails { get; set; } = new();
        public List<PatronClanAuditEntry> PatronClanDetails { get; set; } = new();
        public List<LordPartyBkoAuditEntry> LordPartiesWithBko { get; set; } = new();
    }

    internal sealed class ChapterAuditEntry
    {
        public string SettlementId { get; set; } = string.Empty;
        public string SettlementName { get; set; } = string.Empty;
        public bool IsTown { get; set; }
        public string OrderId { get; set; } = string.Empty;
        public string OrderName { get; set; } = string.Empty;
        public string OwnerClanId { get; set; } = string.Empty;
        public string OwnerClanName { get; set; } = string.Empty;
        public string KingdomName { get; set; } = string.Empty;
        public int ChapterTier { get; set; }
        public int BuildingLevel { get; set; }
        public bool BuildingInQueue { get; set; }
        public int QueuePosition { get; set; } = -1;
        public float BuildingProgress { get; set; }
        public float BuildingCost { get; set; }
        public float Loyalty { get; set; }
        public float ConstructionPerDay { get; set; }
        public int GarrisonTotalMen { get; set; }
        public int GarrisonSquires { get; set; }
        public int GarrisonKnights { get; set; }
        public int VolunteerSquires { get; set; }
        public int VolunteerKnights { get; set; }
        public string PatrolState { get; set; } = string.Empty;
        public int PatrolMen { get; set; }
    }

    internal sealed class PatronClanAuditEntry
    {
        public string ClanId { get; set; } = string.Empty;
        public string ClanName { get; set; } = string.Empty;
        public string KingdomName { get; set; } = string.Empty;
        public int ClanTier { get; set; }
        public int ChapterCount { get; set; }
        public int MaxChapterTier { get; set; }
        public int LordPartyCount { get; set; }
        public int LordPartiesWithBko { get; set; }
        public int LordTotalMen { get; set; }
        public int LordSquires { get; set; }
        public int LordKnights { get; set; }
        public int GarrisonSquires { get; set; }
        public int GarrisonKnights { get; set; }
    }

    internal sealed class LordPartyBkoAuditEntry
    {
        public string PartyId { get; set; } = string.Empty;
        public string LeaderName { get; set; } = string.Empty;
        public string ClanName { get; set; } = string.Empty;
        public string KingdomName { get; set; } = string.Empty;
        public bool IsClanLeader { get; set; }
        public bool IsPatronClan { get; set; }
        public int TotalMen { get; set; }
        public int PartySizeLimit { get; set; }
        public int BkoSquires { get; set; }
        public int BkoKnights { get; set; }
        public double BkoPercent { get; set; }
        public List<string> OrdersPresent { get; set; } = new();
    }

    internal static class BkoSimulationAuditService
    {
        private sealed class TroopLookup
        {
            public Dictionary<string, (string OrderId, bool IsKnight)> ByTroopId { get; } =
                new(StringComparer.OrdinalIgnoreCase);

            public static TroopLookup Build()
            {
                var lookup = new TroopLookup();
                foreach (var order in KnighthoodOrderManager.Instance.Orders)
                {
                    if (order.Troops.Count > 0 && !string.IsNullOrWhiteSpace(order.Troops[0].Id))
                        lookup.ByTroopId[order.Troops[0].Id] = (order.Id, false);
                    if (order.Troops.Count > 1 && !string.IsNullOrWhiteSpace(order.Troops[1].Id))
                        lookup.ByTroopId[order.Troops[1].Id] = (order.Id, true);
                }
                return lookup;
            }

            public void CountRoster(TroopRoster? roster, out int squires, out int knights, HashSet<string>? ordersFound = null)
            {
                squires = 0;
                knights = 0;
                if (roster == null) return;

                int count = roster.Count;
                for (int i = 0; i < count; i++)
                {
                    TroopRosterElement elem = roster.GetElementCopyAtIndex(i);
                    if (elem.Character == null || elem.Number <= 0) continue;
                    if (ByTroopId.TryGetValue(elem.Character.StringId, out var info))
                    {
                        if (info.IsKnight) knights += elem.Number;
                        else squires += elem.Number;
                        ordersFound?.Add(info.OrderId);
                    }
                }
            }
        }

        private static bool _watchActive;
        private static int _watchStartCampaignDay;
        private static int _watchLastProcessedDay = -1;
        private static int _watchTargetDays;
        private static int _watchSampleIntervalDays = 21;
        private static float? _savedSpeedUpMultiplier;
        private static string? _watchSessionTag;
        private static string? _watchJsonlPath;
        private static string? _watchReportPath;
        private static readonly List<BkoSimulationAuditSnapshot> _watchHistory = new();

        internal static bool IsWatchActive => _watchActive;

        internal static void Reset()
        {
            RestoreSpeedIfSaved();
            _watchActive = false;
            _watchStartCampaignDay = 0;
            _watchLastProcessedDay = -1;
            _watchTargetDays = 0;
            _watchSampleIntervalDays = 21;
            _watchSessionTag = null;
            _watchJsonlPath = null;
            _watchReportPath = null;
            _watchHistory.Clear();
        }

        internal static BkoSimulationAuditSnapshot Capture(KnighthoodOrderCampaignBehavior behavior, int watchElapsedDays = 0)
        {
            var lookup = TroopLookup.Build();
            double elapsedDays = Campaign.Current?.Models?.CampaignTimeModel != null
                ? Campaign.Current.Models.CampaignTimeModel.CampaignStartTime.ElapsedDaysUntilNow
                : CampaignTime.Now.ToDays;
            int daysInYear = Math.Max(1, CampaignTime.DaysInYear);

            var snapshot = new BkoSimulationAuditSnapshot
            {
                CapturedAtUtc = DateTime.UtcNow.ToString("O"),
                CampaignDate = CampaignTime.Now.ToString(),
                AccelerationMode = Campaign.Current?.Options?.AccelerationMode.ToString() ?? "Unknown",
                CalendarDaysInYear = daysInYear,
                CampaignElapsedDays = Math.Round(elapsedDays, 2),
                CampaignElapsedYears = Math.Round(elapsedDays / daysInYear, 2),
                WatchElapsedDays = watchElapsedDays
            };

            var patronClans = new Dictionary<string, PatronClanAuditEntry>(StringComparer.Ordinal);
            var chapterSettlementIds = new HashSet<string>(StringComparer.Ordinal);

            // 1. Chapters, chapter buildings, chapter garrisons, chapter patrols, volunteer slots
            foreach (var kvp in behavior.Chapters.OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                Settlement? settlement = Settlement.Find(kvp.Key);
                SettlementChapterData? data = kvp.Value;
                if (settlement == null || data == null) continue;

                chapterSettlementIds.Add(settlement.StringId);
                KnighthoodOrder? order = KnighthoodOrderManager.Instance.GetOrderById(data.OrderId);
                Building? building = KnighthoodBuildingManager.Instance.GetChapterBuilding(settlement);

                bool inQueue = false;
                int queuePos = -1;
                if (building != null && settlement.Town?.BuildingsInProgress != null)
                {
                    int idx = 0;
                    foreach (var queued in settlement.Town.BuildingsInProgress)
                    {
                        if (queued == building)
                        {
                            inQueue = true;
                            queuePos = idx;
                            break;
                        }
                        idx++;
                    }
                }

                lookup.CountRoster(settlement.Town?.GarrisonParty?.MemberRoster, out int garSquires, out int garKnights);
                int garTotal = settlement.Town?.GarrisonParty?.MemberRoster?.TotalManCount ?? 0;

                int volSquires = 0;
                int volKnights = 0;
                if (data.VolunteerTroopIds != null)
                {
                    foreach (string troopId in data.VolunteerTroopIds)
                    {
                        if (string.IsNullOrWhiteSpace(troopId)) continue;
                        if (lookup.ByTroopId.TryGetValue(troopId, out var info))
                        {
                            if (info.IsKnight) volKnights++;
                            else volSquires++;
                        }
                    }
                }

                int patrolMen = 0;
                if (!string.IsNullOrEmpty(data.ActivePatrolPartyId))
                {
                    MobileParty? patrol = Campaign.Current?.CampaignObjectManager.Find<MobileParty>(data.ActivePatrolPartyId);
                    if (patrol != null && patrol.IsActive)
                    {
                        snapshot.ActivePatrolCount++;
                        patrolMen = patrol.MemberRoster.TotalManCount;
                        lookup.CountRoster(patrol.MemberRoster, out int pSquires, out int pKnights);
                        snapshot.TotalPatrolSquires += pSquires;
                        snapshot.TotalPatrolKnights += pKnights;
                    }
                }

                snapshot.TotalChapters++;
                switch (data.ChapterTier)
                {
                    case <= 0: snapshot.ChaptersTier0++; break;
                    case 1: snapshot.ChaptersTier1++; break;
                    case 2: snapshot.ChaptersTier2++; break;
                    default: snapshot.ChaptersTier3++; break;
                }
                if (settlement.IsTown) snapshot.TownChapters++;
                else if (settlement.IsCastle) snapshot.CastleChapters++;

                if (settlement.OwnerClan == Clan.PlayerClan) snapshot.PlayerChapters++;
                else snapshot.AiChapters++;

                snapshot.TotalChapterGarrisonMen += garTotal;
                snapshot.TotalChapterGarrisonSquires += garSquires;
                snapshot.TotalChapterGarrisonKnights += garKnights;
                snapshot.TotalVolunteerSlotsFilled += volSquires + volKnights;
                snapshot.TotalVolunteerSquires += volSquires;
                snapshot.TotalVolunteerKnights += volKnights;

                Clan? ownerClan = settlement.OwnerClan;
                snapshot.ChapterDetails.Add(new ChapterAuditEntry
                {
                    SettlementId = settlement.StringId,
                    SettlementName = settlement.Name?.ToString() ?? settlement.StringId,
                    IsTown = settlement.IsTown,
                    OrderId = data.OrderId ?? string.Empty,
                    OrderName = order?.Name?.ToString() ?? data.OrderId ?? string.Empty,
                    OwnerClanId = ownerClan?.StringId ?? string.Empty,
                    OwnerClanName = ownerClan?.Name?.ToString() ?? "None",
                    KingdomName = ownerClan?.Kingdom?.Name?.ToString() ?? "Independent",
                    ChapterTier = data.ChapterTier,
                    BuildingLevel = building?.CurrentLevel ?? -1,
                    BuildingInQueue = inQueue,
                    QueuePosition = queuePos,
                    BuildingProgress = building != null ? (float)Math.Round(building.BuildingProgress, 1) : 0f,
                    BuildingCost = building != null ? building.GetConstructionCost() : 0f,
                    Loyalty = settlement.Town != null ? (float)Math.Round(settlement.Town.Loyalty, 1) : 0f,
                    ConstructionPerDay = settlement.Town != null ? (float)Math.Round(settlement.Town.Construction, 1) : 0f,
                    GarrisonTotalMen = garTotal,
                    GarrisonSquires = garSquires,
                    GarrisonKnights = garKnights,
                    VolunteerSquires = volSquires,
                    VolunteerKnights = volKnights,
                    PatrolState = data.PatrolState.ToString(),
                    PatrolMen = patrolMen
                });

                if (ownerClan != null && ownerClan != Clan.PlayerClan && data.ChapterTier >= 1)
                {
                    if (!patronClans.TryGetValue(ownerClan.StringId, out var clanEntry))
                    {
                        clanEntry = new PatronClanAuditEntry
                        {
                            ClanId = ownerClan.StringId,
                            ClanName = ownerClan.Name?.ToString() ?? ownerClan.StringId,
                            KingdomName = ownerClan.Kingdom?.Name?.ToString() ?? "Independent",
                            ClanTier = ownerClan.Tier
                        };
                        patronClans[ownerClan.StringId] = clanEntry;
                    }
                    clanEntry.ChapterCount++;
                    if (data.ChapterTier > clanEntry.MaxChapterTier) clanEntry.MaxChapterTier = data.ChapterTier;
                    clanEntry.GarrisonSquires += garSquires;
                    clanEntry.GarrisonKnights += garKnights;
                }
            }

            // 2. Non-chapter fortifications: detect BKO troops deposited by LeaveTroopsToGarrison
            foreach (Settlement settlement in Settlement.All)
            {
                if ((!settlement.IsTown && !settlement.IsCastle) || chapterSettlementIds.Contains(settlement.StringId)) continue;
                lookup.CountRoster(settlement.Town?.GarrisonParty?.MemberRoster, out int sCount, out int kCount);
                if (sCount + kCount > 0)
                {
                    snapshot.OtherGarrisonsWithBkoCount++;
                    snapshot.TotalOtherGarrisonSquires += sCount;
                    snapshot.TotalOtherGarrisonKnights += kCount;
                }
            }

            // 3. Active roaming errant parties
            foreach (MobileParty party in MobileParty.All)
            {
                if (party == null || !party.IsActive) continue;
                if (party.PartyComponent is ErrantOrderPartyComponent)
                {
                    snapshot.ActiveRoamingCount++;
                    lookup.CountRoster(party.MemberRoster, out int rSquires, out int rKnights);
                    snapshot.TotalRoamingSquires += rSquires;
                    snapshot.TotalRoamingKnights += rKnights;
                }
            }

            // 4. All AI lord parties (patron clans vs non-patron clans)
            foreach (MobileParty party in MobileParty.AllLordParties)
            {
                if (party == null || !party.IsActive || party.IsMainParty || party.ActualClan == Clan.PlayerClan) continue;

                int totalMen = party.MemberRoster.TotalManCount;
                var ordersPresent = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                lookup.CountRoster(party.MemberRoster, out int bkoSquires, out int bkoKnights, ordersPresent);
                int bkoTotal = bkoSquires + bkoKnights;

                string clanId = party.ActualClan?.StringId ?? string.Empty;
                bool isPatron = !string.IsNullOrEmpty(clanId) && patronClans.TryGetValue(clanId, out var clanEntry);

                if (isPatron)
                {
                    var entry = patronClans[clanId];
                    entry.LordPartyCount++;
                    entry.LordTotalMen += totalMen;
                    entry.LordSquires += bkoSquires;
                    entry.LordKnights += bkoKnights;
                    if (bkoTotal > 0) entry.LordPartiesWithBko++;

                    snapshot.PatronLordPartiesTotal++;
                    snapshot.PatronLordTotalMen += totalMen;
                    snapshot.PatronLordSquires += bkoSquires;
                    snapshot.PatronLordKnights += bkoKnights;
                    if (bkoTotal > 0) snapshot.PatronLordPartiesWithBko++;
                    if (bkoTotal > snapshot.PatronLordMaxBkoInSingleParty) snapshot.PatronLordMaxBkoInSingleParty = bkoTotal;
                }
                else
                {
                    snapshot.OtherAiLordPartiesTotal++;
                    snapshot.OtherAiLordTotalMen += totalMen;
                    snapshot.OtherAiLordSquires += bkoSquires;
                    snapshot.OtherAiLordKnights += bkoKnights;
                    if (bkoTotal > 0) snapshot.OtherAiLordPartiesWithBko++;
                }

                if (bkoTotal > 0)
                {
                    snapshot.LordPartiesWithBko.Add(new LordPartyBkoAuditEntry
                    {
                        PartyId = party.StringId,
                        LeaderName = party.LeaderHero?.Name?.ToString() ?? party.Name?.ToString() ?? party.StringId,
                        ClanName = party.ActualClan?.Name?.ToString() ?? "None",
                        KingdomName = party.ActualClan?.Kingdom?.Name?.ToString() ?? "Independent",
                        IsClanLeader = party.LeaderHero != null && party.LeaderHero == party.ActualClan?.Leader,
                        IsPatronClan = isPatron,
                        TotalMen = totalMen,
                        PartySizeLimit = party.Party.PartySizeLimit,
                        BkoSquires = bkoSquires,
                        BkoKnights = bkoKnights,
                        BkoPercent = totalMen > 0 ? Math.Round(100.0 * bkoTotal / totalMen, 1) : 0.0,
                        OrdersPresent = ordersPresent.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList()
                    });
                }
            }

            snapshot.PatronClanCount = patronClans.Count;
            snapshot.PatronClanDetails = patronClans.Values
                .OrderByDescending(c => c.LordSquires + c.LordKnights)
                .ThenByDescending(c => c.MaxChapterTier)
                .ThenBy(c => c.ClanName, StringComparer.OrdinalIgnoreCase)
                .ToList();
            snapshot.LordPartiesWithBko = snapshot.LordPartiesWithBko
                .OrderByDescending(p => p.BkoSquires + p.BkoKnights)
                .ThenBy(p => p.LeaderName, StringComparer.OrdinalIgnoreCase)
                .ToList();

            int totalPatronBko = snapshot.PatronLordSquires + snapshot.PatronLordKnights;
            snapshot.PatronLordBkoPercent = snapshot.PatronLordTotalMen > 0
                ? Math.Round(100.0 * totalPatronBko / snapshot.PatronLordTotalMen, 2)
                : 0.0;

            return snapshot;
        }

        internal static string StartWatch(KnighthoodOrderCampaignBehavior behavior, int targetDays, int sampleIntervalDays, float speedMultiplier)
        {
            if (_watchActive)
            {
                return $"Watch already active ({GetWatchStatus()}). Run 'bko.sim_watch stop' first.";
            }

            targetDays = Math.Max(1, targetDays);
            sampleIntervalDays = Math.Max(1, Math.Min(targetDays, sampleIntervalDays));
            speedMultiplier = Math.Max(1f, Math.Min(15f, speedMultiplier));

            _watchHistory.Clear();
            _watchStartCampaignDay = (int)Math.Floor(CampaignTime.Now.ToDays);
            _watchLastProcessedDay = _watchStartCampaignDay;
            _watchTargetDays = targetDays;
            _watchSampleIntervalDays = sampleIntervalDays;
            _watchSessionTag = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);

            string dir = BkoDebugSnapshotStore.GetDirectory();
            Directory.CreateDirectory(dir);
            _watchJsonlPath = Path.Combine(dir, $"sim-watch-{_watchSessionTag}.jsonl");
            _watchReportPath = Path.Combine(dir, $"sim-watch-{_watchSessionTag}-report.md");

            var baseline = Capture(behavior, watchElapsedDays: 0);
            AppendWatchSample(baseline);

            if (Campaign.Current != null)
            {
                _savedSpeedUpMultiplier = Campaign.Current.SpeedUpMultiplier;
                Campaign.Current.SpeedUpMultiplier = speedMultiplier;
            }
            _watchActive = true;

            double years = Math.Round((double)targetDays / Math.Max(1, CampaignTime.DaysInYear), 2);
            return $"SIM WATCH STARTED: target={targetDays}d (~{years:0.##}y), sample every {sampleIntervalDays}d, SpeedUpMultiplier={speedMultiplier:0.#}x.\n" +
                   $"Baseline: {FormatOneLineSummary(baseline)}\n" +
                   $"Live JSONL: {_watchJsonlPath}\n" +
                   "Tip: resta in attesa dentro una città ('Attendi qui' + Fast Forward) per far scorrere il tempo senza interruzioni. Al termine la campagna si metterà in pausa e scriverà il report Markdown.";
        }

        internal static string StopWatch(KnighthoodOrderCampaignBehavior behavior, bool reachedTarget = false)
        {
            if (!_watchActive)
            {
                return "No active sim_watch session.";
            }

            int currentDay = (int)Math.Floor(CampaignTime.Now.ToDays);
            int elapsed = Math.Max(0, currentDay - _watchStartCampaignDay);
            if (_watchHistory.Count == 0 || _watchHistory[_watchHistory.Count - 1].WatchElapsedDays != elapsed)
            {
                var finalSample = Capture(behavior, watchElapsedDays: elapsed);
                AppendWatchSample(finalSample);
            }

            string reportPath = _watchReportPath ?? Path.Combine(BkoDebugSnapshotStore.GetDirectory(), $"sim-watch-{DateTime.UtcNow:yyyyMMdd-HHmmss}-report.md");
            string jsonlPath = _watchJsonlPath ?? string.Empty;
            var last = _watchHistory[_watchHistory.Count - 1];
            string markdown = FormatMarkdownReport(last, _watchHistory);
            File.WriteAllText(reportPath, markdown, new UTF8Encoding(false));

            RestoreSpeedIfSaved();
            if (reachedTarget && Campaign.Current != null)
            {
                Campaign.Current.TimeControlMode = CampaignTimeControlMode.Stop;
            }
            _watchActive = false;

            string statusLabel = reachedTarget ? "SIM WATCH COMPLETED" : "SIM WATCH STOPPED";
            return $"{statusLabel} after {elapsed}d ({_watchHistory.Count} samples).\n" +
                   $"Final: {FormatOneLineSummary(last)}\n" +
                   $"Markdown report: {reportPath}\n" +
                   $"JSONL series: {jsonlPath}";
        }

        internal static string GetWatchStatus()
        {
            if (!_watchActive) return "sim_watch is inactive.";
            int currentDay = (int)Math.Floor(CampaignTime.Now.ToDays);
            int elapsed = Math.Max(0, currentDay - _watchStartCampaignDay);
            string latest = _watchHistory.Count > 0 ? FormatOneLineSummary(_watchHistory[_watchHistory.Count - 1]) : "none";
            return $"sim_watch ACTIVE: {elapsed}/{_watchTargetDays}d (interval {_watchSampleIntervalDays}d, {_watchHistory.Count} samples) | latest: {latest} | file: {_watchJsonlPath}";
        }

        internal static void OnDailyTick(KnighthoodOrderCampaignBehavior behavior)
        {
            if (!_watchActive || Campaign.Current == null) return;

            int currentDay = (int)Math.Floor(CampaignTime.Now.ToDays);
            if (currentDay <= _watchLastProcessedDay) return;
            _watchLastProcessedDay = currentDay;

            int elapsed = Math.Max(0, currentDay - _watchStartCampaignDay);
            bool isTargetReached = elapsed >= _watchTargetDays;
            bool isSampleDay = elapsed > 0 && (elapsed % _watchSampleIntervalDays == 0 || isTargetReached);
            if (!isSampleDay) return;

            var sample = Capture(behavior, watchElapsedDays: elapsed);
            AppendWatchSample(sample);

            InformationManager.DisplayMessage(new InformationMessage(
                $"[BKO SIM +{elapsed}d] {FormatOneLineSummary(sample)}",
                Color.FromUint(0xFF66CCFF)));

            if (isTargetReached)
            {
                string summary = StopWatch(behavior, reachedTarget: true);
                InformationManager.DisplayMessage(new InformationMessage(
                    $"[BKO SIM] Target {_watchTargetDays}d reached! Campaign paused. Report: {_watchReportPath}",
                    Color.FromUint(0xFF33FF66)));
                Debug.Print($"[BKO] {summary}");
            }
        }

        internal static (string JsonPath, string MarkdownPath) SaveStandaloneReport(BkoSimulationAuditSnapshot snapshot, string tag)
        {
            string safeTag = SanitizeTag(tag);
            string dir = BkoDebugSnapshotStore.GetDirectory();
            Directory.CreateDirectory(dir);
            string jsonPath = Path.Combine(dir, $"sim-audit-{safeTag}.json");
            string mdPath = Path.Combine(dir, $"sim-audit-{safeTag}.md");

            File.WriteAllText(jsonPath, JsonConvert.SerializeObject(snapshot, Formatting.Indented), new UTF8Encoding(false));
            File.WriteAllText(mdPath, FormatMarkdownReport(snapshot), new UTF8Encoding(false));
            return (jsonPath, mdPath);
        }

        internal static string FormatOneLineSummary(BkoSimulationAuditSnapshot s)
        {
            int garBko = s.TotalChapterGarrisonSquires + s.TotalChapterGarrisonKnights;
            int patronBko = s.PatronLordSquires + s.PatronLordKnights;
            int otherBko = s.OtherAiLordSquires + s.OtherAiLordKnights;
            return $"Day {s.CampaignElapsedDays:0} ({s.CampaignElapsedYears:0.0}y) | " +
                   $"Chapters={s.TotalChapters} (T0:{s.ChaptersTier0} T1:{s.ChaptersTier1} T2:{s.ChaptersTier2} T3:{s.ChaptersTier3}) | " +
                   $"ChapGar BKO={garBko} ({s.TotalChapterGarrisonSquires}S/{s.TotalChapterGarrisonKnights}K) | " +
                   $"PatronLords BKO={patronBko} ({s.PatronLordSquires}S/{s.PatronLordKnights}K in {s.PatronLordPartiesWithBko}/{s.PatronLordPartiesTotal} parties, {s.PatronLordBkoPercent:0.00}%) | " +
                   $"OtherLords BKO={otherBko} ({s.OtherAiLordPartiesWithBko}/{s.OtherAiLordPartiesTotal})";
        }

        internal static string FormatConsoleSummary(BkoSimulationAuditSnapshot s)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"=== BKO Simulation Audit ({s.CampaignDate} | +{s.CampaignElapsedDays:0}d / {s.CampaignElapsedYears:0.00}y | {s.AccelerationMode}, {s.CalendarDaysInYear}d/y) ===");
            sb.AppendLine($"Chapters: {s.TotalChapters} total (Town:{s.TownChapters}, Castle:{s.CastleChapters} | AI:{s.AiChapters}, Player:{s.PlayerChapters})");
            sb.AppendLine($"  Tiers : T0(building)={s.ChaptersTier0}, T1={s.ChaptersTier1}, T2={s.ChaptersTier2}, T3={s.ChaptersTier3}");
            sb.AppendLine($"Chapter Garrisons: {s.TotalChapterGarrisonSquires} Squires + {s.TotalChapterGarrisonKnights} Knights = {s.TotalChapterGarrisonSquires + s.TotalChapterGarrisonKnights} BKO / {s.TotalChapterGarrisonMen} total men");
            sb.AppendLine($"Other Garrisons  : {s.TotalOtherGarrisonSquires} Squires + {s.TotalOtherGarrisonKnights} Knights across {s.OtherGarrisonsWithBkoCount} non-chapter fiefs");
            sb.AppendLine($"Chapter Volunteers: {s.TotalVolunteerSlotsFilled} filled slots ({s.TotalVolunteerSquires}S / {s.TotalVolunteerKnights}K)");
            sb.AppendLine($"Field Order Units : {s.ActivePatrolCount} patrols ({s.TotalPatrolSquires}S/{s.TotalPatrolKnights}K), {s.ActiveRoamingCount} errants ({s.TotalRoamingSquires}S/{s.TotalRoamingKnights}K)");
            sb.AppendLine($"Patron Clan Lords ({s.PatronClanCount} clans, {s.PatronLordPartiesTotal} parties, {s.PatronLordTotalMen} men):");
            sb.AppendLine($"  With BKO troops : {s.PatronLordPartiesWithBko}/{s.PatronLordPartiesTotal} parties");
            sb.AppendLine($"  BKO count       : {s.PatronLordSquires} Squires + {s.PatronLordKnights} Knights = {s.PatronLordSquires + s.PatronLordKnights} ({s.PatronLordBkoPercent:0.00}% of men, max/party={s.PatronLordMaxBkoInSingleParty})");
            sb.AppendLine($"Other AI Lords ({s.OtherAiLordPartiesTotal} parties, {s.OtherAiLordTotalMen} men):");
            sb.AppendLine($"  With BKO troops : {s.OtherAiLordPartiesWithBko}/{s.OtherAiLordPartiesTotal} parties ({s.OtherAiLordSquires}S + {s.OtherAiLordKnights}K)");

            if (s.LordPartiesWithBko.Count > 0)
            {
                sb.AppendLine("Top AI Lord Parties with BKO troops:");
                foreach (var p in s.LordPartiesWithBko.Take(10))
                {
                    string role = p.IsClanLeader ? "Leader" : "Lord";
                    string patronTag = p.IsPatronClan ? "PATRON" : "OTHER";
                    sb.AppendLine($"  - {p.LeaderName} ({p.ClanName}, {role}, {patronTag}): {p.BkoSquires}S + {p.BkoKnights}K / {p.TotalMen} ({p.BkoPercent:0.0}%)");
                }
            }
            return sb.ToString().TrimEnd();
        }

        internal static string FormatMarkdownReport(BkoSimulationAuditSnapshot s, List<BkoSimulationAuditSnapshot>? history = null)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"# BKO Simulation Audit — {s.CampaignDate}");
            sb.AppendLine();
            sb.AppendLine($"- **Mode:** {s.AccelerationMode} ({s.CalendarDaysInYear} days/year)");
            sb.AppendLine($"- **Elapsed:** {s.CampaignElapsedDays:0} real days ({s.CampaignElapsedYears:0.00} calendar years)");
            sb.AppendLine($"- **Chapters:** {s.TotalChapters} (T0={s.ChaptersTier0}, T1={s.ChaptersTier1}, T2={s.ChaptersTier2}, T3={s.ChaptersTier3} | Town={s.TownChapters}, Castle={s.CastleChapters} | AI={s.AiChapters}, Player={s.PlayerChapters})");
            sb.AppendLine($"- **Chapter Garrisons BKO:** {s.TotalChapterGarrisonSquires} Squires + {s.TotalChapterGarrisonKnights} Knights ({s.TotalChapterGarrisonSquires + s.TotalChapterGarrisonKnights} / {s.TotalChapterGarrisonMen} men)");
            sb.AppendLine($"- **Non-Chapter Garrisons BKO (leaked via LeaveTroopsToGarrison):** {s.TotalOtherGarrisonSquires} Squires + {s.TotalOtherGarrisonKnights} Knights across {s.OtherGarrisonsWithBkoCount} settlements");
            sb.AppendLine($"- **Patron Clan AI Lords:** {s.PatronLordPartiesWithBko}/{s.PatronLordPartiesTotal} parties have BKO troops -> **{s.PatronLordSquires} Squires + {s.PatronLordKnights} Knights** / {s.PatronLordTotalMen} men (**{s.PatronLordBkoPercent:0.00}%**, max in one party: {s.PatronLordMaxBkoInSingleParty})");
            sb.AppendLine($"- **Non-Patron AI Lords:** {s.OtherAiLordPartiesWithBko}/{s.OtherAiLordPartiesTotal} parties -> {s.OtherAiLordSquires} Squires + {s.OtherAiLordKnights} Knights / {s.OtherAiLordTotalMen} men");
            sb.AppendLine($"- **Order Map Parties:** {s.ActivePatrolCount} chapter patrols ({s.TotalPatrolSquires}S/{s.TotalPatrolKnights}K), {s.ActiveRoamingCount} errants ({s.TotalRoamingSquires}S/{s.TotalRoamingKnights}K)");
            sb.AppendLine();

            if (history != null && history.Count > 1)
            {
                sb.AppendLine("## Time Series Evolution");
                sb.AppendLine();
                sb.AppendLine("| Watch Day | Campaign Day (Y) | Chapters (T0/T1/T2/T3) | ChapGar BKO (S/K) | OtherGar BKO | Patron Lords BKO (S/K) | Patron Parties w/ BKO | Patron % | Other Lords BKO | Patrols |");
                sb.AppendLine("|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|");
                foreach (var h in history)
                {
                    sb.AppendLine(
                        $"| +{h.WatchElapsedDays} | {h.CampaignElapsedDays:0} ({h.CampaignElapsedYears:0.0}y) | " +
                        $"{h.TotalChapters} ({h.ChaptersTier0}/{h.ChaptersTier1}/{h.ChaptersTier2}/{h.ChaptersTier3}) | " +
                        $"{h.TotalChapterGarrisonSquires + h.TotalChapterGarrisonKnights} ({h.TotalChapterGarrisonSquires}/{h.TotalChapterGarrisonKnights}) | " +
                        $"{h.TotalOtherGarrisonSquires + h.TotalOtherGarrisonKnights} | " +
                        $"{h.PatronLordSquires + h.PatronLordKnights} ({h.PatronLordSquires}/{h.PatronLordKnights}) | " +
                        $"{h.PatronLordPartiesWithBko}/{h.PatronLordPartiesTotal} | " +
                        $"{h.PatronLordBkoPercent:0.00}% | " +
                        $"{h.OtherAiLordSquires + h.OtherAiLordKnights} | " +
                        $"{h.ActivePatrolCount} |");
                }
                sb.AppendLine();
            }

            sb.AppendLine("## Chapters Breakdown");
            sb.AppendLine();
            sb.AppendLine("| Settlement | Type | Kingdom | Clan | Order | Tier (Bld) | Queue | Loyalty | Prod/d | Garrison BKO (S/K) / Tot | Vol (S/K) | Patrol |");
            sb.AppendLine("|---|---|---|---|---|---|---|---:|---:|---:|---:|---|");
            foreach (var c in s.ChapterDetails.OrderByDescending(x => x.ChapterTier).ThenBy(x => x.KingdomName).ThenBy(x => x.SettlementName))
            {
                string queueText = c.BuildingInQueue ? $"#{c.QueuePosition} ({c.BuildingProgress:0}/{c.BuildingCost:0})" : "-";
                string patrolText = c.PatrolMen > 0 ? $"{c.PatrolState} ({c.PatrolMen})" : c.PatrolState;
                sb.AppendLine(
                    $"| {c.SettlementName} | {(c.IsTown ? "Town" : "Castle")} | {c.KingdomName} | {c.OwnerClanName} | {c.OrderName} | " +
                    $"T{c.ChapterTier} (L{c.BuildingLevel}) | {queueText} | {c.Loyalty:0.0} | {c.ConstructionPerDay:0.0} | " +
                    $"{c.GarrisonSquires}/{c.GarrisonKnights} / {c.GarrisonTotalMen} | {c.VolunteerSquires}/{c.VolunteerKnights} | {patrolText} |");
            }
            sb.AppendLine();

            sb.AppendLine("## Patron Clans Summary (AI)");
            sb.AppendLine();
            sb.AppendLine("| Clan | Kingdom | Clan Tier | Chapters (Max T) | Lord Parties (w/ BKO) | Lords BKO (S/K) / Tot Men | Garrisons BKO (S/K) |");
            sb.AppendLine("|---|---|---:|---|---:|---:|---:|");
            foreach (var pc in s.PatronClanDetails)
            {
                sb.AppendLine(
                    $"| {pc.ClanName} | {pc.KingdomName} | {pc.ClanTier} | {pc.ChapterCount} (T{pc.MaxChapterTier}) | " +
                    $"{pc.LordPartyCount} ({pc.LordPartiesWithBko}) | {pc.LordSquires}/{pc.LordKnights} / {pc.LordTotalMen} | " +
                    $"{pc.GarrisonSquires}/{pc.GarrisonKnights} |");
            }
            sb.AppendLine();

            sb.AppendLine("## AI Lord Parties Carrying BKO Troops");
            sb.AppendLine();
            if (s.LordPartiesWithBko.Count == 0)
            {
                sb.AppendLine("_None._");
            }
            else
            {
                sb.AppendLine("| Leader | Clan | Kingdom | Role | Patron? | BKO (S/K) | Total / Limit | BKO % | Orders |");
                sb.AppendLine("|---|---|---|---|---|---:|---:|---:|---|");
                foreach (var p in s.LordPartiesWithBko)
                {
                    sb.AppendLine(
                        $"| {p.LeaderName} | {p.ClanName} | {p.KingdomName} | {(p.IsClanLeader ? "Clan Leader" : "Lord")} | " +
                        $"{(p.IsPatronClan ? "Yes" : "No")} | {p.BkoSquires}/{p.BkoKnights} | {p.TotalMen}/{p.PartySizeLimit} | " +
                        $"{p.BkoPercent:0.0}% | {string.Join(", ", p.OrdersPresent)} |");
                }
            }

            return sb.ToString();
        }

        private static void AppendWatchSample(BkoSimulationAuditSnapshot sample)
        {
            _watchHistory.Add(sample);
            if (!string.IsNullOrEmpty(_watchJsonlPath))
            {
                string line = JsonConvert.SerializeObject(sample) + Environment.NewLine;
                File.AppendAllText(_watchJsonlPath, line, new UTF8Encoding(false));
            }
        }

        private static void RestoreSpeedIfSaved()
        {
            if (_savedSpeedUpMultiplier.HasValue && Campaign.Current != null)
            {
                Campaign.Current.SpeedUpMultiplier = _savedSpeedUpMultiplier.Value;
            }
            _savedSpeedUpMultiplier = null;
        }

        private static string SanitizeTag(string tag)
        {
            string safe = string.IsNullOrWhiteSpace(tag)
                ? DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)
                : tag.Trim();
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                safe = safe.Replace(c, '_');
            }
            return safe;
        }
    }
}
#endif
