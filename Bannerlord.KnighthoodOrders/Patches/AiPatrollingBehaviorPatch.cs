using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors.AiBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;

namespace Bannerlord.KnighthoodOrders.Patches
{
    /// <summary>
    /// Fixes a vanilla TaleWorlds bug in AiPatrollingBehavior.AiHourlyTick.
    /// In native code, it dereferences mobileParty.MapFaction.Leader.IsLord without checking if Leader is null.
    /// For bandit clans and custom quest factions that do not have a leader hero, this throws a NullReferenceException.
    /// </summary>
    [HarmonyPatch(typeof(AiPatrollingBehavior), "AiHourlyTick")]
    public static class AiPatrollingBehaviorPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(MobileParty mobileParty, PartyThinkParams p)
        {
            if (mobileParty == null) return false;

            var faction = mobileParty.MapFaction;
            if (faction == null) return false;

            // In native, if the faction is not a minor faction and not a kingdom faction,
            // it checks faction.Leader.IsLord. If faction.Leader is null, this crashes.
            // When Leader is null, the native intent was to return (do not perform lord patrol AI).
            if (!faction.IsMinorFaction && !faction.IsKingdomFaction && faction.Leader == null)
            {
                return false; // Safely skip this party's patrol tick
            }

            return true;
        }
    }
}
