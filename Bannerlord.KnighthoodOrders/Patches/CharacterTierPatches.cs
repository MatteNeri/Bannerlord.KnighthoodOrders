using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;

namespace Bannerlord.KnighthoodOrders.Patches
{
    /// <summary>
    /// Garantisce compatibilità trasparente e non distruttiva con il gioco vanilla e qualsiasi mod
    /// che introduca truppe di Tier superiore al 6 (Tier 7, Tier 8, ecc.).
    /// Non sovrascrive mai valori più alti impostati da altre mod.
    /// </summary>
    [HarmonyPatch(typeof(DefaultCharacterStatsModel), "get_MaxCharacterTier")]
    public static class MaxCharacterTierPatch
    {
        public static void Postfix(ref int __result)
        {
            // Se il gioco vanilla è fermo al cap 6, alziamo ad almeno 7.
            // Se un'altra mod ha già impostato un tetto superiore (es. 8 o 9), lo preserviamo intatto!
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
            if (character != null && !character.IsHero)
            {
                // Formula matematica nativa di Bannerlord per il calcolo del Tier dal Level:
                // Level 1-5: T0/T1, Level 6: T1, Level 11: T2, Level 16: T3, Level 21: T4,
                // Level 26: T5, Level 31: T6, Level 36: T7, Level 41: T8...
                int naturalTier = (int)Math.Ceiling(((float)character.Level - 5f) / 5f);
                if (naturalTier > __result)
                {
                    __result = naturalTier;
                }
            }
        }
    }
}
