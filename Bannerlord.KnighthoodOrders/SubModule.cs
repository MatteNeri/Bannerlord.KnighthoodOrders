using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Services;
using Bannerlord.KnighthoodOrders.Settings;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Bannerlord.KnighthoodOrders
{
    public class SubModule : MBSubModuleBase
    {
        private bool _harmonyPatched;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
        }

        protected override void OnSubModuleUnloaded()
        {
            base.OnSubModuleUnloaded();
            CampaignDiagnosticsLogger.Close();
            TroopResolverService.Instance.ClearCache();
            OrderServiceScreen.ClearPending();
        }

        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);
            OrderServiceScreen.TickPending();
        }

        public override void OnGameEnd(Game game)
        {
            OrderServiceScreen.ClearPending();
            base.OnGameEnd(game);
        }

        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();

            if (!_harmonyPatched)
            {
                _harmonyPatched = true;
                try
                {
                    // Defer patching until engine animations/action sets are initialized;
                    // patching Agent in OnSubModuleLoad triggers Agent's .cctor -> ActionIndexCache
                    // prematurely and freezes static ActionIndexCache entries to -1.
                    var harmony = new HarmonyLib.Harmony("com.bannerlord.knighthoodorders");
                    harmony.PatchAll();
                    foreach (var method in HarmonyLib.Harmony.GetAllPatchedMethods())
                    {
                        var patches = HarmonyLib.Harmony.GetPatchInfo(method);
                        if (patches?.Owners.Contains(harmony.Id) == true)
                            Debug.Print($"[BKO] Harmony registered: {method.DeclaringType?.FullName}.{method.Name}");
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.Print($"[BKO] Errore durante Harmony.PatchAll(): {ex}");
                }
            }

            // Auto-discovery e caricamento di tutti gli ordini XML da tutti i moduli attivi
            KnighthoodOrderManager.Instance.LoadAllOrders();
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            base.OnGameStart(game, gameStarterObject);

            if (gameStarterObject is CampaignGameStarter campaignStarter)
            {
                CampaignDiagnosticsLogger.Configure(KnighthoodOrderSettings.Instance?.EnableDebugLogging == true);
                campaignStarter.AddBehavior(new KnighthoodOrderCampaignBehavior());
            }
        }

        public override void OnGameInitializationFinished(Game game)
        {
            base.OnGameInitializationFinished(game);

            if (game.GameType is Campaign)
            {
                TroopResolverService.Instance.ClearCache();

                foreach (var order in KnighthoodOrderManager.Instance.Orders)
                {
                    var equipmentFailures = OrderEquipmentDiagnostics.ValidateOrder(order);
                    foreach (string failure in equipmentFailures)
                        Debug.Print($"[BKO] Equipment validation [{order.Id}]: {failure}");

                    foreach (var troopDef in order.Troops)
                    {
                        var eligible = TroopResolverService.Instance.ResolveEligibleBaseTroops(order, troopDef, null);
                        Debug.Print($"[BKO] Risolte {eligible.Count} truppe base per '{order.Id}' / '{troopDef.Id}':");
                        foreach (var t in eligible)
                        {
                            Debug.Print($"[BKO]    -> {t.StringId} ({t.Name}, Tier {t.Tier})");
                        }
                    }
                }
            }
        }
    }
}
