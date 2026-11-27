#if DEBUG
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Bannerlord.KnighthoodOrders.Core.Services;
using HarmonyLib;
using Newtonsoft.Json;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;

namespace Bannerlord.KnighthoodOrders.Patches
{
    /// <summary>
    /// TEMPORARY DEBUG-ONLY GUARD for a verified vanilla Bannerlord v1.5.7 bug in
    /// <c>BattleWreckageCampaignBehavior.CanAiPartyTargetWreckage(MobileParty)</c>:
    /// vanilla checks <c>if (actualClan == null || actualClan.IsBanditFaction)</c> and then passes
    /// <c>mobileParty.ActualClan</c> (null) into <c>FactionHelper.IsLooterFaction</c>, which throws
    /// a <see cref="NullReferenceException"/>.
    /// Compiled strictly behind <c>#if DEBUG</c> so multi-year simulation soak tests can complete;
    /// never included in Release builds.
    /// </summary>
    [HarmonyPatch(typeof(BattleWreckageCampaignBehavior), "CanAiPartyTargetWreckage", new[] { typeof(MobileParty) })]
    internal static class DebugBattleWreckageNullClanGuardPatch
    {
        private const int MaxLoggedParties = 64;
        private static readonly HashSet<string> LoggedPartyKeys = new HashSet<string>(StringComparer.Ordinal);

        public static bool Prefix(MobileParty mobileParty, ref bool __result)
        {
            if (mobileParty == null)
            {
                LogGuardedNullPartyOnce();
                __result = false;
                return false;
            }

            bool isBandit = mobileParty.IsBandit;
            Clan? actualClan = mobileParty.ActualClan;
            bool missingClanOrCulture = actualClan == null || actualClan.Culture == null;

            if (!mobileParty.IsActive)
            {
                if (isBandit && missingClanOrCulture)
                {
                    LogGuardedPartyOnce(mobileParty, actualClan, "inactive_bandit_null_clan");
                }
                __result = false;
                return false;
            }

            if (isBandit && missingClanOrCulture)
            {
                LogGuardedPartyOnce(mobileParty, actualClan, "active_bandit_null_clan");
                __result = false;
                return false;
            }

            return true;
        }

        private static void LogGuardedNullPartyOnce()
        {
            try
            {
                if (LoggedPartyKeys.Count >= MaxLoggedParties || !LoggedPartyKeys.Add("<null>")) return;
                Debug.Print("[BKO][DEBUG-GUARD] Prevented vanilla BattleWreckage NRE for null MobileParty.");
                AppendGuardLogFile(new
                {
                    utc = DateTime.UtcNow.ToString("O"),
                    reason = "null_party",
                    campaign_day = Campaign.Current != null ? Math.Round(CampaignTime.Now.ToDays, 2) : -1d
                });
            }
            catch
            {
                // Diagnostic logging must never disrupt the guard.
            }
        }

        private static void LogGuardedPartyOnce(MobileParty party, Clan? actualClan, string reason)
        {
            try
            {
                string key = string.IsNullOrEmpty(party.StringId)
                    ? $"{reason}:{party.PartyComponent?.GetType().Name ?? "null"}:{party.Id}"
                    : $"{reason}:{party.StringId}";

                if (LoggedPartyKeys.Count >= MaxLoggedParties || !LoggedPartyKeys.Add(key))
                {
                    return;
                }

                string componentType = party.PartyComponent?.GetType().FullName ?? "null";
                string clanId = actualClan?.StringId ?? "null";
                string mapFactionId = party.MapFaction?.StringId ?? "null";
                bool wouldCrashVanilla =
                    party.IsBandit &&
                    !party.IsBanditBossParty &&
                    party.CurrentSettlement == null &&
                    !party.IsCurrentlyUsedByAQuest &&
                    party.MapEvent == null &&
                    !party.IsCurrentlyAtSea &&
                    (actualClan == null || actualClan.Culture == null);

                Debug.Print(
                    $"[BKO][DEBUG-GUARD] ({reason}) wouldCrashVanilla={wouldCrashVanilla} party='{party.StringId}' " +
                    $"active={party.IsActive} sea={party.IsCurrentlyAtSea} settlement='{party.CurrentSettlement?.StringId ?? "null"}' " +
                    $"quest={party.IsCurrentlyUsedByAQuest} mapEvent={party.MapEvent != null} " +
                    $"component='{componentType}' actualClan='{clanId}' mapFaction='{mapFactionId}'.");

                string partyName = string.Empty;
                try
                {
                    if (party.MapFaction != null) partyName = party.Name?.ToString() ?? string.Empty;
                }
                catch
                {
                    partyName = string.Empty;
                }

                var payload = new
                {
                    utc = DateTime.UtcNow.ToString("O"),
                    reason,
                    would_crash_vanilla = wouldCrashVanilla,
                    campaign_day = Campaign.Current != null ? Math.Round(CampaignTime.Now.ToDays, 2) : -1d,
                    party_id = party.StringId,
                    party_name = partyName,
                    is_active = party.IsActive,
                    is_at_sea = party.IsCurrentlyAtSea,
                    is_bandit = party.IsBandit,
                    is_boss = party.IsBanditBossParty,
                    is_used_by_quest = party.IsCurrentlyUsedByAQuest,
                    has_map_event = party.MapEvent != null,
                    current_settlement = party.CurrentSettlement?.StringId ?? "null",
                    component_type = componentType,
                    actual_clan_id = clanId,
                    actual_clan_has_culture = actualClan?.Culture != null,
                    map_faction_id = mapFactionId
                };

                CampaignDiagnosticsLogger.Log("debug_vanilla_wreckage_nre_guard", payload);
                AppendGuardLogFile(payload);
            }
            catch
            {
                // Diagnostic logging must never disrupt the guard.
            }
        }

        private static void AppendGuardLogFile(object payload)
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Mount and Blade II Bannerlord",
                "Logs",
                "KnighthoodOrders");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "debug-wreckage-guard.jsonl");
            string line = JsonConvert.SerializeObject(payload) + Environment.NewLine;
            File.AppendAllText(path, line, new UTF8Encoding(false));
        }
    }
}
#endif
