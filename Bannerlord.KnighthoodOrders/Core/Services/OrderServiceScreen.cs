using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.ViewModels;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    public sealed class OrderServiceScreen : ScreenBase
    {
        private static KnighthoodOrderCampaignBehavior? _pendingBehavior;
        private static Settlement? _pendingSettlement;
        private static bool _pendingRecruitment;
        public static void RequestOpen(KnighthoodOrderCampaignBehavior behavior, bool recruitment)
        { _pendingBehavior = behavior; _pendingSettlement = Settlement.CurrentSettlement; _pendingRecruitment = recruitment; }
        public static void TickPending()
        {
            if (_pendingBehavior == null) return;
            if (Campaign.Current == null || Settlement.CurrentSettlement != _pendingSettlement)
            { ClearPending(); return; }
            if (Campaign.Current.ConversationManager.IsConversationInProgress) return;
            var behavior = _pendingBehavior;
            bool recruitment = _pendingRecruitment;
            ClearPending();
            Open(behavior, recruitment);
        }
        public static void ClearPending() { _pendingBehavior = null; _pendingSettlement = null; }
        private readonly KnighthoodOrderCampaignBehavior _behavior;
        private readonly Settlement _settlement;
        private readonly bool _recruitment;
        private GauntletLayer? _layer;
        private GauntletMovieIdentifier? _movie;
        private OrderRecruitmentVM? _recruitmentVM;
        private bool _closing;
        private bool _initializationFailed;

        public OrderServiceScreen(KnighthoodOrderCampaignBehavior behavior, Settlement settlement, bool recruitment)
        { _behavior = behavior; _settlement = settlement; _recruitment = recruitment; }

        public static void Open(KnighthoodOrderCampaignBehavior behavior, bool recruitment)
        {
            var settlement = Settlement.CurrentSettlement;
            if (settlement == null) return;
            var order = behavior.GetChapterOrder(settlement);
            if (order == null) return;

            if (!recruitment)
            {
                OrderArmoryInventoryManager.OpenArmory(behavior, settlement, order);
                return;
            }

            if (ScreenManager.TopScreen is OrderServiceScreen) return;
            ScreenManager.PushScreen(new OrderServiceScreen(behavior, settlement, recruitment));
        }

        protected override void OnInitialize()
        {
            base.OnInitialize();
            try
            {
                Game.Current.GameStateManager.RegisterActiveStateDisableRequest(this);
                _recruitmentVM = new OrderRecruitmentVM(_behavior, _settlement, Close);
                _layer = new GauntletLayer("MapRecruit", 206, false);
                _layer.IsFocusLayer = true;
                AddLayer(_layer);
                _layer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.All);
                _layer.Input.RegisterHotKeyCategory(HotKeyManager.GetCategory("GenericPanelGameKeyCategory"));
                _layer.Input.RegisterHotKeyCategory(HotKeyManager.GetCategory("GenericCampaignPanelsGameKeyCategory"));
                _movie = _layer.LoadMovie("RecruitmentPopup", _recruitmentVM);
                if (_movie == null) throw new System.InvalidOperationException("The RecruitmentPopup prefab was not loaded.");
                ScreenManager.TrySetFocus(_layer);
            }
            catch (System.Exception ex)
            {
                Debug.Print($"[BKO] Could not initialize Order recruitment screen: {ex}");
                _closing = false;
                _initializationFailed = true;
            }
        }

        private void Close() { if (_closing || ScreenManager.TopScreen != this) return; _closing = true; ScreenManager.PopScreen(); }

        protected override void OnFrameTick(float dt)
        {
            base.OnFrameTick(dt);
            if (_initializationFailed || Campaign.Current == null) { Close(); return; }
            if (_layer?.Input.IsHotKeyReleased("Exit") == true) _recruitmentVM?.ExecuteForceQuit();
            if (_layer?.Input.IsHotKeyReleased("Confirm") == true) _recruitmentVM?.ExecuteDone();
            if (_layer?.Input.IsHotKeyReleased("Reset") == true) _recruitmentVM?.ExecuteReset();
            if (_layer?.Input.IsHotKeyReleased("TakeAll") == true) _recruitmentVM?.ExecuteRecruitAll();
        }

        protected override void OnFinalize()
        {
            try
            {
                if (_layer != null)
                {
                    if (_movie != null) _layer.ReleaseMovie(_movie);
                    _layer.InputRestrictions.ResetInputRestrictions();
                    _layer.IsFocusLayer = false;
                    ScreenManager.TryLoseFocus(_layer);
                    RemoveLayer(_layer);
                }
                _recruitmentVM?.OnFinalize();
            }
            finally
            {
                _recruitmentVM = null; _movie = null; _layer = null;
                Game.Current?.GameStateManager.UnregisterActiveStateDisableRequest(this);
                base.OnFinalize();
            }
        }
    }
}
