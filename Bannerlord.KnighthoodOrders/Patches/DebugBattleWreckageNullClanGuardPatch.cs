#if DEBUG
using System;
using System.Collections.Generic;
using Bannerlord.KnighthoodOrders.Core.Services;
using HarmonyLib;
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
            if (mobileParty == null || !mobileParty.IsActive)
            {
                __result = false;
                return false;
            }

            if (mobileParty.IsBandit)
            {
                Clan? actualClan = mobileParty.ActualClan;
                if (actualClan == null || actualClan.Culture == null)
                {
                    LogGuardedPartyOnce(mobileParty, actualClan);
                    __result = false;
                    return false;
                }
            }

            return true;
        }

        private static void LogGuardedPartyOnce(MobileParty party, Clan? actualClan)
        {
            try
            {
                string key = string.IsNullOrEmpty(party.StringId)
                    ? $"{party.PartyComponent?.GetType().Name ?? "null"}:{party.Id}"
                    : party.StringId;

                if (LoggedPartyKeys.Count >= MaxLoggedParties || !LoggedPartyKeys.Add(key))
                {
                    return;
                }

                string componentType = party.PartyComponent?.GetType().FullName ?? "null";
                string clanId = actualClan?.StringId ?? "null";
                string mapFactionId = party.MapFaction?.StringId ?? "null";
                Debug.Print(
                    $"[BKO][DEBUG-GUARD] Prevented vanilla BattleWreckage NRE for party='{party.StringId}' " +
                    $"active={party.IsActive} sea={party.IsCurrentlyAtSea} component='{componentType}' " +
                    $"actualClan='{clanId}' mapFaction='{mapFactionId}'.");

                CampaignDiagnosticsLogger.Log("debug_vanilla_wreckage_nre_guard", new
                {
                    party_id = party.StringId,
                    is_active = party.IsActive,
                    is_at_sea = party.IsCurrentlyAtSea,
                    is_bandit = party.IsBandit,
                    is_boss = party.IsBanditBossParty,
                    component_type = componentType,
                    actual_clan_id = clanId,
                    actual_clan_has_culture = actualClan?.Culture != null,
                    map_faction_id = mapFactionId
                });
            }
            catch
            {
                // Diagnostic logging must never disrupt the guard.
            }
        }
    }
}
#endif
