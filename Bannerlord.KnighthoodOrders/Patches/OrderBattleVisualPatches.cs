using System;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Services;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Bannerlord.KnighthoodOrders.Patches
{
    /// <summary>
    /// Applies order livery colors and shield heraldry to non-hero order troops at mission spawn
    /// while preserving the clan/army banner on allied overhead labels and formation standards.
    /// </summary>
    [HarmonyPatch]
    public static class OrderBattleVisualPatches
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Mission), nameof(Mission.SpawnAgent),
            new[] { typeof(AgentBuildData), typeof(bool), typeof(Equipment), typeof(ItemObject) })]
        public static void SpawnAgentPrefix(AgentBuildData? agentBuildData)
        {
            try
            {
                BasicCharacterObject? character = agentBuildData?.AgentCharacter;
                if (character == null || character.IsHero) return;

                KnighthoodOrder? order = KnighthoodOrderManager.Instance.GetOrderByTroopId(character.StringId);
                if (order == null) return;

                // Evita che GetRandomEquipmentElements sovrascriva con modifier casuali i pezzi forgiati CKO.
                if (order.IsCustomPlayerOrder && !agentBuildData!.AgentCivilianEquipment &&
                    agentBuildData.AgentOverridenSpawnEquipment == null && character.FirstBattleEquipment != null)
                {
                    agentBuildData.FixedEquipment(true);
                }

                if (!OrderBannerService.TryGetBattleVisualIdentity(order, out uint primaryColor, out uint secondaryColor, out _, out _))
                    return;

                // Only override clothing colors so AgentBanner remains intact for MissionAgentLabelView.
                agentBuildData!.ClothingColor1(primaryColor);
                agentBuildData.ClothingColor2(secondaryColor);
            }
            catch (Exception ex)
            {
                Debug.Print($"[BKO] Error in OrderBattleVisualPatches.SpawnAgentPrefix: {ex}");
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Agent), nameof(Agent.InitializeMissionEquipment),
            new[] { typeof(MissionEquipment), typeof(Banner) })]
        public static void InitializeMissionEquipmentPostfix(Agent __instance)
        {
            try
            {
                BasicCharacterObject? character = __instance?.Character;
                if (character == null || character.IsHero || __instance!.Equipment == null) return;

                KnighthoodOrder? order = KnighthoodOrderManager.Instance.GetOrderByTroopId(character.StringId);
                if (order == null) return;

                if (!OrderBannerService.TryGetBattleVisualIdentity(order, out _, out _, out Banner? orderBanner, out _) || orderBanner == null)
                    return;

                // Keep ExtraWeaponSlot (formation banner) untouched; only re-banner regular tableau weapons/shields.
                for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.ExtraWeaponSlot; slot++)
                {
                    MissionWeapon weapon = __instance.Equipment[slot];
                    if (weapon.IsEmpty || weapon.Item == null || !weapon.Item.IsUsingTableau) continue;

                    __instance.Equipment[slot] = new MissionWeapon(weapon.Item, weapon.ItemModifier, orderBanner, weapon.Amount);
                }
            }
            catch (Exception ex)
            {
                Debug.Print($"[BKO] Error in OrderBattleVisualPatches.InitializeMissionEquipmentPostfix: {ex}");
            }
        }
    }
}
