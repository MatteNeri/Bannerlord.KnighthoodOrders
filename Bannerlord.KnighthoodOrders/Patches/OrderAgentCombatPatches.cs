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
    /// Mantiene la capacità BKO circoscritta di ricaricare la balestra di Iron Rose in sella.
    /// </summary>
    [HarmonyPatch(typeof(CharacterObject), "GetPerkValue", new Type[] { typeof(PerkObject) })]
    public static class CharacterGetPerkValuePatch
    {
        public static void Postfix(CharacterObject __instance, PerkObject perk, ref bool __result)
        {
            try
            {
                if (__result || __instance == null || __instance.IsHero) return;

                string id = __instance.StringId;
                if (string.IsNullOrEmpty(id)) return;

                // 1. Rosa di Ferro: Balestrieri a cavallo leggendari (ricarica balestre pesanti a cavallo)
                if (perk == DefaultPerks.Crossbow.MountedCrossbowman && (id == "iron_rose_knight" || id == "iron_rose_preceptor"))
                {
                    __result = true;
                    return;
                }
            }
            catch { }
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
            try
            {
                if (__result || __instance == null || __instance.IsHero) return;

                string id = __instance.StringId;
                if (string.IsNullOrEmpty(id)) return;

                if (perk == DefaultPerks.Crossbow.MountedCrossbowman && (id == "iron_rose_knight" || id == "iron_rose_preceptor"))
                {
                    __result = true;
                    return;
                }
            }
            catch { }
        }
    }

    /// <summary>
    /// Postfix universale sull'inizializzazione dell'Agente in missione per garantire direttamente l'assegnazione
    /// del flag AgentFlag nativo necessario alla ricarica della balestra di Iron Rose.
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
            try
            {
                if (agent == null || agent.Character == null) return;

                string id = agent.Character.StringId;
                if (string.IsNullOrEmpty(id)) return;

                // Cavalieri della Rosa di Ferro: Balestrieri a cavallo con balestra pesante da assedio caricabile in sella
                if (id == "iron_rose_knight" || id == "iron_rose_preceptor")
                {
                    agent.SetAgentFlags(agent.GetAgentFlags() | AgentFlag.CanReloadAllXBowsMounted);
                }
            }
            catch { }
        }
    }
}
