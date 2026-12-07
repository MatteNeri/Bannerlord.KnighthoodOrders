using System;
using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Services;
using HarmonyLib;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.Library;

namespace Bannerlord.KnighthoodOrders.Patches
{
    /// <summary>
    /// Prefix read-only su MapEventParty.CommitXpGain per leggere la Combat XP nativa
    /// delle truppe CKO (party giocatore, clan, pattuglie e guarnigioni) prima del reset roster.
    /// </summary>
    [HarmonyPatch(typeof(MapEventParty), "CommitXpGain")]
    public static class CustomOrderCombatXpPatch
    {
        public static void Prefix(MapEventParty __instance)
        {
            try
            {
                var behavior = KnighthoodOrderCampaignBehavior.Current;
                if (behavior == null || !behavior.HasCustomOrder || behavior.CustomOrder == null) return;

                CustomOrderTrainingService.RecordCombatXpFromCommit(behavior.CustomOrder, __instance, behavior.Chapters);
            }
            catch (Exception ex)
            {
                Debug.Print($"[BKO] Error in CustomOrderCombatXpPatch.Prefix: {ex}");
            }
        }
    }
}
