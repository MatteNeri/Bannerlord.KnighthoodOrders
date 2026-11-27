using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Notifications;
using Bannerlord.KnighthoodOrders.Core.Services;
using Bannerlord.KnighthoodOrders.Settings;
using SandBox.View.Map;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace Bannerlord.KnighthoodOrders
{
    public class SubModule : MBSubModuleBase
    {
        private bool _harmonyPatched;
        private bool _mapNotificationsRegistered;
        private bool _pushScreenHooked;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
        }

        protected override void OnSubModuleUnloaded()
        {
            base.OnSubModuleUnloaded();
            UnhookMapScreenNotifications();
            CampaignDiagnosticsLogger.Close();
            OrderServiceScreen.ClearPending();
#if DEBUG
            Commands.BkoSimulationAuditService.Reset();
#endif
        }

        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);
            OrderServiceScreen.TickPending();
        }

        public override void OnGameEnd(Game game)
        {
            UnhookMapScreenNotifications();
            OrderServiceScreen.ClearPending();
#if DEBUG
            Commands.BkoSimulationAuditService.Reset();
#endif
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
                _mapNotificationsRegistered = false;
                if (!_pushScreenHooked)
                {
                    ScreenManager.OnPushScreen += OnScreenManagerPushScreen;
                    _pushScreenHooked = true;
                }
                TryRegisterMapNotifications(ScreenManager.TopScreen);

                foreach (var order in KnighthoodOrderManager.Instance.Orders)
                {
                    var equipmentFailures = OrderEquipmentDiagnostics.ValidateOrder(order);
                    foreach (string failure in equipmentFailures)
                        Debug.Print($"[BKO] Equipment validation [{order.Id}]: {failure}");
                }
            }
        }

        private void OnScreenManagerPushScreen(ScreenBase pushedScreen)
        {
            TryRegisterMapNotifications(pushedScreen);
        }

        private void TryRegisterMapNotifications(ScreenBase? screen)
        {
            if (!_mapNotificationsRegistered && screen is MapScreen mapScreen && mapScreen.MapNotificationView != null)
            {
                mapScreen.MapNotificationView.RegisterMapNotificationType(
                    typeof(OrderTrialReadyMapNotification),
                    typeof(OrderTrialReadyMapNotificationItemVM));
                mapScreen.MapNotificationView.RegisterMapNotificationType(
                    typeof(OrderRankPromotedMapNotification),
                    typeof(OrderRankPromotedMapNotificationItemVM));
                _mapNotificationsRegistered = true;
            }
        }

        private void UnhookMapScreenNotifications()
        {
            if (_pushScreenHooked)
            {
                ScreenManager.OnPushScreen -= OnScreenManagerPushScreen;
                _pushScreenHooked = false;
            }
            _mapNotificationsRegistered = false;
        }
    }
}
