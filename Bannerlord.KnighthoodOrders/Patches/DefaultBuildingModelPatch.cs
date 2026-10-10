using System;
using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Services;
using HarmonyLib;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Buildings;

namespace Bannerlord.KnighthoodOrders.Patches
{
    /// <summary>
    /// Controls whether a Knighthood Order Chapterhouse building can be added to a town.
    /// By default, vanilla DefaultBuildingModel.CanAddBuildingTypeToTown returns true for all unknown BuildingTypes,
    /// which causes TaleWorlds to automatically populate every fortification in Calradia with chapter buildings at game start!
    /// This patch ensures a chapterhouse can ONLY exist in a town if an Order charter or active chapter has been established.
    /// </summary>
    [HarmonyPatch(typeof(DefaultBuildingModel), "CanAddBuildingTypeToTown")]
    public static class DefaultBuildingModelPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(BuildingType buildingType, Town town, ref bool __result)
        {
            if (buildingType?.StringId != null && buildingType.StringId.StartsWith(KnighthoodBuildingManager.BuildingIdPrefix, StringComparison.OrdinalIgnoreCase))
            {
                string? orderId = KnighthoodBuildingManager.Instance.GetOrderIdFromBuildingId(buildingType.StringId);
                if (town?.Settlement != null && orderId != null)
                {
                    var behavior = KnighthoodOrderCampaignBehavior.Current;
                    if (behavior != null)
                    {
                        var data = behavior.GetChapterData(town.Settlement);
                        if (data != null && string.Equals(data.OrderId, orderId, StringComparison.OrdinalIgnoreCase))
                        {
                            __result = true;
                            return false; // Skip original
                        }
                    }
                }

                // If not chartered or not for this settlement, it CANNOT be added
                __result = false;
                return false; // Skip original
            }

            return true; // Proceed with original logic for vanilla buildings
        }
    }
}
