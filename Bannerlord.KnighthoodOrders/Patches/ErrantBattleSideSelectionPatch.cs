using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using Bannerlord.KnighthoodOrders.Behaviors;

namespace Bannerlord.KnighthoodOrders.Patches
{
    /// <summary>
    /// Allows only the player party to choose either side in a recorded clash between rival errant orders.
    /// All other parties and map events keep Bannerlord's diplomatic join rules.
    /// </summary>
    [HarmonyPatch(typeof(MapEvent), nameof(MapEvent.CanPartyJoinBattle))]
    public static class ErrantBattleSideSelectionPatch
    {
        public static bool Prefix(MapEvent __instance, PartyBase party, BattleSideEnum side, ref bool __result)
        {
            try
            {
                if (party?.MobileParty != MobileParty.MainParty) return true;

                KnighthoodOrderCampaignBehavior? behavior = KnighthoodOrderCampaignBehavior.Current;
                if (behavior == null || !behavior.CanPlayerChooseOrderBattleSide(__instance, side)) return true;

                __result = true;
                return false;
            }
            catch (System.Exception ex)
            {
                TaleWorlds.Library.Debug.Print($"[BKO] Errore in ErrantBattleSideSelectionPatch: {ex}");
                return true;
            }
        }
    }
}
