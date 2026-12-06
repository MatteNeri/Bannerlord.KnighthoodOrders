using System;
using System.Collections.Generic;
using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.ViewModels;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    public sealed class CustomOrderArmoryScreen : ScreenBase
    {
        private readonly KnighthoodOrderCampaignBehavior _behavior;
        private readonly Dictionary<(CustomOrderTroopRole Role, EquipmentIndex Slot), CustomOrderStagedChange>? _preservedCart;
        private GauntletLayer? _layer;
        private GauntletMovieIdentifier? _movie;
        private CustomOrderArmoryVM? _vm;
        private bool _closing;
        private bool _initializationFailed;

        private CustomOrderArmoryScreen(
            KnighthoodOrderCampaignBehavior behavior,
            Dictionary<(CustomOrderTroopRole Role, EquipmentIndex Slot), CustomOrderStagedChange>? preservedCart)
        {
            _behavior = behavior;
            _preservedCart = preservedCart;
        }

        public static void Open(
            KnighthoodOrderCampaignBehavior behavior,
            Dictionary<(CustomOrderTroopRole Role, EquipmentIndex Slot), CustomOrderStagedChange>? preservedCart = null)
        {
            if (behavior == null || !behavior.HasCustomOrder || behavior.CustomOrder == null) return;
            if (ScreenManager.TopScreen is CustomOrderArmoryScreen) return;
            ScreenManager.PushScreen(new CustomOrderArmoryScreen(behavior, preservedCart));
        }

        protected override void OnInitialize()
        {
            base.OnInitialize();
            try
            {
                if (_behavior.CustomOrder == null)
                {
                    _initializationFailed = true;
                    return;
                }

                Game.Current?.GameStateManager.RegisterActiveStateDisableRequest(this);
                _vm = new CustomOrderArmoryVM(_behavior, _behavior.CustomOrder, Close, _preservedCart);
                _layer = new GauntletLayer("BkoCustomOrderArmory", 206, false);
                _layer.IsFocusLayer = true;
                AddLayer(_layer);
                _layer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.All);
                _layer.Input.RegisterHotKeyCategory(HotKeyManager.GetCategory("GenericPanelGameKeyCategory"));
                _movie = _layer.LoadMovie("BkoCustomOrderArmory", _vm);
                if (_movie == null) throw new InvalidOperationException("Could not load BkoCustomOrderArmory prefab.");
                ScreenManager.TrySetFocus(_layer);
            }
            catch (Exception ex)
            {
                Debug.Print($"[BKO] Failed to initialize CustomOrderArmoryScreen: {ex}");
                _initializationFailed = true;
            }
        }

        protected override void OnActivate()
        {
            base.OnActivate();
            if (_layer != null)
            {
                _layer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.All);
                ScreenManager.TrySetFocus(_layer);
            }
        }

        private void Close()
        {
            if (_closing || ScreenManager.TopScreen != this) return;
            _closing = true;
            ScreenManager.PopScreen();
        }

        protected override void OnFrameTick(float dt)
        {
            base.OnFrameTick(dt);
            if (_initializationFailed || Campaign.Current == null)
            {
                Close();
                return;
            }
            if (_layer?.Input.IsHotKeyReleased("Exit") == true)
            {
                if (_layer.IsFocusedOnInput())
                {
                    _layer.UIContext?.EventManager?.ClearFocus();
                    return;
                }
                _vm?.ExecuteDone();
            }
        }

        protected override void OnFinalize()
        {
            MBInformationManager.HideInformations();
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
                _vm?.OnFinalize();
            }
            finally
            {
                _vm = null;
                _movie = null;
                _layer = null;
                Game.Current?.GameStateManager.UnregisterActiveStateDisableRequest(this);
                base.OnFinalize();
            }
        }
    }
}
