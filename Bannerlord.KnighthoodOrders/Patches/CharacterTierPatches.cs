using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;

namespace Bannerlord.KnighthoodOrders.Patches
{
    [HarmonyPatch(typeof(DefaultCharacterStatsModel), "get_MaxCharacterTier")]
    public static class MaxCharacterTierPatch
    {
        public static void Postfix(ref int __result)
        {
            if (__result < 7)
            {
                __result = 7;
            }
        }
    }

    [HarmonyPatch(typeof(DefaultCharacterStatsModel), "GetTier")]
    public static class GetTierPatch
    {
        public static void Postfix(CharacterObject character, ref int __result)
        {
            if (character != null && !character.IsHero && character.Level >= 36 && __result < 7)
            {
                __result = 7;
            }
        }
    }
}
