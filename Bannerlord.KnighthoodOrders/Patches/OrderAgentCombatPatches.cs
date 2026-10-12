using System;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace Bannerlord.KnighthoodOrders.Patches
{
    /// <summary>
    /// Attiva i tratti marziali e le abilità speciali uniche per i Cavalieri degli Ordini (Pendor-tier).
    /// Permette ai balestrieri a cavallo dell'Ordine (es. Rosa di Ferro) di ricaricare balestre pesanti e da guerra
    /// in sella, e ai maestri d'arme a due mani (es. Quercia Rigogliosa) di deviare i dardi nemici.
    /// </summary>
    [HarmonyPatch(typeof(CharacterObject), "GetPerkValue", new Type[] { typeof(PerkObject) })]
    public static class CharacterGetPerkValuePatch
    {
        public static void Postfix(CharacterObject __instance, PerkObject perk, ref bool __result)
        {
            if (__result || __instance == null || __instance.IsHero) return;

            string id = __instance.StringId;
            if (string.IsNullOrEmpty(id)) return;

            // 1. Rosa di Ferro: Balestrieri a cavallo leggendari (ricarica balestre pesanti a cavallo)
            if (perk == DefaultPerks.Crossbow.MountedCrossbowman && (id.Contains("iron_rose") || id.Contains("crossbow_knight")))
            {
                __result = true;
                return;
            }

            // 2. Quercia Rigogliosa: Campioni con spadone a due mani (deviazione frecce con spadone)
            if (perk == DefaultPerks.TwoHanded.ProjectileDeflection && (id.Contains("verdant_oak_knight") || id.Contains("verdant_oak_preceptor")))
            {
                __result = true;
                return;
            }

            // 3. Orda Cremisi & Scorpione del Deserto: Arcieri a cavallo nobili (uso di qualsiasi arco nobile a cavallo)
            if (perk == DefaultPerks.Bow.HorseMaster && (id.Contains("crimson_horde") || id.Contains("desert_scorpion")))
            {
                __result = true;
                return;
            }
        }
    }

    /// <summary>
    /// Overload a 4 parametri di GetPerkValue utilizzato durante l'inizializzazione del combattimento in battaglia.
    /// </summary>
    [HarmonyPatch(typeof(CharacterObject), "GetPerkValue", new Type[] { typeof(PerkObject), typeof(BattleEnvironment), typeof(bool), typeof(float) }, new ArgumentType[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out })]
    public static class CharacterGetPerkValueWithEnvPatch
    {
        public static void Postfix(CharacterObject __instance, PerkObject perk, ref bool __result)
        {
            if (__result || __instance == null || __instance.IsHero) return;

            string id = __instance.StringId;
            if (string.IsNullOrEmpty(id)) return;

            if (perk == DefaultPerks.Crossbow.MountedCrossbowman && (id.Contains("iron_rose") || id.Contains("crossbow_knight")))
            {
                __result = true;
                return;
            }

            if (perk == DefaultPerks.TwoHanded.ProjectileDeflection && (id.Contains("verdant_oak_knight") || id.Contains("verdant_oak_preceptor")))
            {
                __result = true;
                return;
            }

            if (perk == DefaultPerks.Bow.HorseMaster && (id.Contains("crimson_horde") || id.Contains("desert_scorpion")))
            {
                __result = true;
                return;
            }
        }
    }

    /// <summary>
    /// Postfix universale sull'inizializzazione dell'Agente in missione per garantire direttamente l'assegnazione
    /// dei flag AgentFlag nativi (CanReloadAllXBowsMounted, CanDeflectArrowsWith2HSword, CanUseAllBowsMounted).
    /// </summary>
    [HarmonyPatch]
    public static class OrderAgentCombatPatches
    {
        [HarmonyTargetMethod]
        public static MethodBase? TargetMethod()
        {
            // Cerca prima l'override SandboxAgentStatCalculateModel (modalità campagna), altrimenti il modello base
            var target = AccessTools.Method("SandBox.GameComponents.SandboxAgentStatCalculateModel:InitializeAgentStats");
            if (target != null) return target;

            return AccessTools.Method(typeof(AgentStatCalculateModel), "InitializeAgentStats");
        }

        public static void Postfix(Agent agent)
        {
            if (agent == null || agent.Character == null) return;

            string id = agent.Character.StringId;
            if (string.IsNullOrEmpty(id)) return;

            // Cavalieri della Rosa di Ferro: Balestrieri a cavallo con balestra pesante da assedio caricabile in sella
            if (id.Contains("iron_rose") || id.Contains("crossbow_knight"))
            {
                agent.SetAgentFlags(agent.GetAgentFlags() | AgentFlag.CanReloadAllXBowsMounted);
            }

            // Cavalieri della Quercia Rigogliosa: Campioni con spadone a due mani deviano i tiri nemici
            if (id.Contains("verdant_oak_knight") || id.Contains("verdant_oak_preceptor"))
            {
                agent.SetAgentFlags(agent.GetAgentFlags() | AgentFlag.CanDeflectArrowsWith2HSword);
            }

            // Arcieri d'élite a cavallo
            if (id.Contains("crimson_horde") || id.Contains("desert_scorpion"))
            {
                agent.SetAgentFlags(agent.GetAgentFlags() | AgentFlag.CanUseAllBowsMounted);
            }
        }
    }
}
