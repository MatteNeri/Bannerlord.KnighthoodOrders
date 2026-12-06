using System;
using System.Collections.Generic;
using SandBox.GauntletUI.BannerEditor;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ScreenSystem;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    /// <summary>
    /// Hosts Bannerlord's native BannerEditorView for the player's Custom Knighthood Order
    /// without mutating Clan.PlayerClan.Banner.
    /// </summary>
    public sealed class CustomOrderBannerScreen : ScreenBase
    {
        private readonly BannerEditorView _bannerEditorView;
        private readonly Action<string> _onBannerSaved;
        private readonly Action? _onClosed;
        private bool _closing;

        public CustomOrderBannerScreen(BasicCharacterObject previewCharacter, Banner editableBanner, Action<string> onBannerSaved, Action? onClosed = null)
        {
            _onBannerSaved = onBannerSaved;
            _onClosed = onClosed;
            LoadingWindow.EnableGlobalLoadingWindow();
            _bannerEditorView = new BannerEditorView(
                previewCharacter,
                editableBanner,
                OnDone,
                new TextObject("{=WiNRdfsm}Done"),
                OnCancel,
                new TextObject("{=3CpNUnVl}Cancel"));
            _bannerEditorView.DataSource?.SetClanRelatedRules(canChangeBackgroundColor: true);
        }

        private void OnDone()
        {
            if (_closing) return;
            _closing = true;
            string serialized = _bannerEditorView.DataSource?.BannerVM?.Banner?.Serialize() ?? string.Empty;
            ScreenManager.PopScreen();
            if (!string.IsNullOrWhiteSpace(serialized))
            {
                _onBannerSaved?.Invoke(serialized);
            }
            _onClosed?.Invoke();
        }

        private void OnCancel()
        {
            if (_closing) return;
            _closing = true;
            ScreenManager.PopScreen();
            _onClosed?.Invoke();
        }

        protected override void OnInitialize()
        {
            base.OnInitialize();
            Game.Current?.GameStateManager.RegisterActiveStateDisableRequest(this);
            InformationManager.HideAllMessages();
        }

        protected override void OnActivate()
        {
            base.OnActivate();
            if (!HasLayer(_bannerEditorView.GauntletLayer)) AddLayer(_bannerEditorView.GauntletLayer);
            if (!HasLayer(_bannerEditorView.SceneLayer)) AddLayer(_bannerEditorView.SceneLayer);
        }

        protected override void OnDeactivate()
        {
            _bannerEditorView.OnDeactivate();
            base.OnDeactivate();
        }

        protected override void OnFrameTick(float dt)
        {
            base.OnFrameTick(dt);
            _bannerEditorView.OnTick(dt);
        }

        protected override void OnFinalize()
        {
            _bannerEditorView.OnFinalize();
            if (LoadingWindow.IsLoadingWindowActive)
            {
                LoadingWindow.DisableGlobalLoadingWindow();
            }
            Game.Current?.GameStateManager.UnregisterActiveStateDisableRequest(this);
            base.OnFinalize();
        }
    }
}
