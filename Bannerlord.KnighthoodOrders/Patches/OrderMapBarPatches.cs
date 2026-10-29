using System;
using System.Linq;
using Bannerlord.KnighthoodOrders.Core.Services;
using HarmonyLib;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.CampaignSystem.ViewModelCollection.Map.MapBar;

namespace Bannerlord.KnighthoodOrders.Patches
{
    [HarmonyPatch]
    public static class OrderMapBarPatches
    {
        public const string FavorItemId = "bko_favor";

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapInfoVM), "UpdatePlayerInfo", new Type[] { typeof(bool) })]
        public static void UpdatePlayerInfoPostfix(MapInfoVM __instance, bool updateForced)
        {
            try
            {
                var secondaryItems = __instance.SecondaryInfoItems;
                if (secondaryItems == null) return;

                var existingItem = secondaryItems.FirstOrDefault(i => string.Equals(i.ItemId, FavorItemId, StringComparison.OrdinalIgnoreCase));
                if (existingItem != null)
                {
                    secondaryItems.Remove(existingItem);
                    existingItem.OnFinalize();
                }
            }
            catch (Exception ex)
            {
                TaleWorlds.Library.Debug.Print($"[BKO] Errore in OrderMapBarPatches.UpdatePlayerInfoPostfix: {ex}");
            }
        }
    }
}
