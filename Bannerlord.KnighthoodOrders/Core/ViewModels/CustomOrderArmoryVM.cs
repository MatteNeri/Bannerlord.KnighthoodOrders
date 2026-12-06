using System;
using System.Collections.Generic;
using System.Linq;
using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection;
using TaleWorlds.Core.ViewModelCollection.ImageIdentifiers;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Core.ViewModels
{
    public sealed class CustomOrderSlotVM : ViewModel
    {
        private readonly Action<CustomOrderSlotVM> _onSelect;
        private readonly Action<CustomOrderSlotVM> _onClear;

        public EquipmentIndex SlotIndex { get; }

        private string _slotLabel = string.Empty;
        private string _itemName = string.Empty;
        private string _pendingText = string.Empty;
        private bool _isSelected;
        private bool _hasItem;
        private bool _hasPending;
        private ItemImageIdentifierVM? _itemImage;

        [DataSourceProperty]
        public string SlotLabel { get => _slotLabel; set { if (_slotLabel != value) { _slotLabel = value; OnPropertyChangedWithValue(value, nameof(SlotLabel)); } } }

        [DataSourceProperty]
        public string ItemName { get => _itemName; set { if (_itemName != value) { _itemName = value; OnPropertyChangedWithValue(value, nameof(ItemName)); } } }

        [DataSourceProperty]
        public string PendingText { get => _pendingText; set { if (_pendingText != value) { _pendingText = value; OnPropertyChangedWithValue(value, nameof(PendingText)); } } }

        [DataSourceProperty]
        public bool IsSelected { get => _isSelected; set { if (_isSelected != value) { _isSelected = value; OnPropertyChangedWithValue(value, nameof(IsSelected)); } } }

        [DataSourceProperty]
        public bool HasItem { get => _hasItem; set { if (_hasItem != value) { _hasItem = value; OnPropertyChangedWithValue(value, nameof(HasItem)); } } }

        [DataSourceProperty]
        public bool HasPending { get => _hasPending; set { if (_hasPending != value) { _hasPending = value; OnPropertyChangedWithValue(value, nameof(HasPending)); } } }

        [DataSourceProperty]
        public ItemImageIdentifierVM? ItemImage { get => _itemImage; set { if (_itemImage != value) { _itemImage = value; OnPropertyChangedWithValue(value, nameof(ItemImage)); } } }

        public CustomOrderSlotVM(EquipmentIndex slotIndex, string label, ItemObject? item, string bannerCode, string pendingText, bool isSelected,
            Action<CustomOrderSlotVM> onSelect, Action<CustomOrderSlotVM> onClear)
        {
            SlotIndex = slotIndex;
            _onSelect = onSelect;
            _onClear = onClear;
            _slotLabel = label;
            _isSelected = isSelected;
            _hasItem = item != null;
            _itemName = item?.Name?.ToString() ?? BkoText.S("bko_cko_slot_empty", "Empty");
            _hasPending = !string.IsNullOrWhiteSpace(pendingText);
            _pendingText = pendingText;
            _itemImage = item != null ? new ItemImageIdentifierVM(item, bannerCode) : new ItemImageIdentifierVM(null);
        }

        public void ExecuteSelect() => _onSelect?.Invoke(this);
        public void ExecuteClear() => _onClear?.Invoke(this);
    }

    public sealed class CustomOrderCatalogItemVM : ViewModel
    {
        private readonly Action<CustomOrderCatalogItemVM> _onEquip;
        public ItemObject Item { get; }

        private string _nameText = string.Empty;
        private string _metaText = string.Empty;
        private string _costText = string.Empty;
        private string _liveryBadgeText = string.Empty;
        private bool _canEquip;
        private bool _isCurrentlyEquipped;
        private ItemImageIdentifierVM? _itemImage;

        [DataSourceProperty]
        public string NameText { get => _nameText; set { if (_nameText != value) { _nameText = value; OnPropertyChangedWithValue(value, nameof(NameText)); } } }

        [DataSourceProperty]
        public string MetaText { get => _metaText; set { if (_metaText != value) { _metaText = value; OnPropertyChangedWithValue(value, nameof(MetaText)); } } }

        [DataSourceProperty]
        public string CostText { get => _costText; set { if (_costText != value) { _costText = value; OnPropertyChangedWithValue(value, nameof(CostText)); } } }

        [DataSourceProperty]
        public string LiveryBadgeText { get => _liveryBadgeText; set { if (_liveryBadgeText != value) { _liveryBadgeText = value; OnPropertyChangedWithValue(value, nameof(LiveryBadgeText)); } } }

        [DataSourceProperty]
        public bool CanEquip { get => _canEquip; set { if (_canEquip != value) { _canEquip = value; OnPropertyChangedWithValue(value, nameof(CanEquip)); } } }

        [DataSourceProperty]
        public bool IsCurrentlyEquipped { get => _isCurrentlyEquipped; set { if (_isCurrentlyEquipped != value) { _isCurrentlyEquipped = value; OnPropertyChangedWithValue(value, nameof(IsCurrentlyEquipped)); } } }

        [DataSourceProperty]
        public ItemImageIdentifierVM? ItemImage { get => _itemImage; set { if (_itemImage != value) { _itemImage = value; OnPropertyChangedWithValue(value, nameof(ItemImage)); } } }

        public CustomOrderCatalogItemVM(ItemObject item, string bannerCode, CustomOrderCatalogEntry entry, bool canEquip, bool isEquipped,
            string warningOrBlock, int goldCost, int days, Action<CustomOrderCatalogItemVM> onEquip)
        {
            Item = item;
            _onEquip = onEquip;
            _canEquip = canEquip;
            _isCurrentlyEquipped = isEquipped;
            _itemImage = new ItemImageIdentifierVM(item, bannerCode);

            string qualityPrefix = entry.QualityTier switch
            {
                1 => "[Fine] ",
                2 => "[Masterwork] ",
                _ => string.Empty
            };
            _nameText = qualityPrefix + (item.Name?.ToString() ?? item.StringId);

            int itemTier = (int)item.Tier + 1;
            string cultureStr = item.Culture?.Name?.ToString() ?? "-";
            string craftedTag = item.IsCraftedByPlayer ? " · Crafted" : string.Empty;
            _metaText = string.IsNullOrEmpty(warningOrBlock)
                ? $"T{itemTier} · {cultureStr}{craftedTag}"
                : $"T{itemTier} · {warningOrBlock}";

            _liveryBadgeText = CustomOrderCatalogService.SupportsOrderLivery(item) ? "Livery" : string.Empty;
            _costText = isEquipped
                ? BkoText.S("bko_cko_equipped_badge", "Equipped")
                : $"{goldCost}g · {days}d";
        }

        public void ExecuteEquip() => _onEquip?.Invoke(this);
    }

    public sealed class CustomOrderDeliverItemVM : ViewModel
    {
        private readonly Action<CustomOrderDeliverItemVM> _onDeliver;
        public EquipmentElement Element { get; }

        private string _nameText = string.Empty;
        private string _metaText = string.Empty;
        private string _unlockButtonText = string.Empty;
        private ItemImageIdentifierVM? _itemImage;

        [DataSourceProperty]
        public string NameText { get => _nameText; set { if (_nameText != value) { _nameText = value; OnPropertyChangedWithValue(value, nameof(NameText)); } } }

        [DataSourceProperty]
        public string MetaText { get => _metaText; set { if (_metaText != value) { _metaText = value; OnPropertyChangedWithValue(value, nameof(MetaText)); } } }

        [DataSourceProperty]
        public string UnlockButtonText { get => _unlockButtonText; set { if (_unlockButtonText != value) { _unlockButtonText = value; OnPropertyChangedWithValue(value, nameof(UnlockButtonText)); } } }

        [DataSourceProperty]
        public ItemImageIdentifierVM? ItemImage { get => _itemImage; set { if (_itemImage != value) { _itemImage = value; OnPropertyChangedWithValue(value, nameof(ItemImage)); } } }

        public CustomOrderDeliverItemVM(EquipmentElement element, string bannerCode, int count, Action<CustomOrderDeliverItemVM> onDeliver)
        {
            Element = element;
            _onDeliver = onDeliver;
            _nameText = element.Item?.Name?.ToString() ?? "";
            int tier = (int)(element.Item?.Tier ?? ItemObject.ItemTiers.Tier1) + 1;
            string crafted = element.Item?.IsCraftedByPlayer == true ? " · Crafted" : string.Empty;
            _metaText = $"T{tier} · x{count}{crafted}";
            _unlockButtonText = BkoText.S("bko_cko_btn_unlock", "Unlock");
            _itemImage = element.Item != null ? new ItemImageIdentifierVM(element.Item, bannerCode) : new ItemImageIdentifierVM(null);
        }

        public void ExecuteDeliver() => _onDeliver?.Invoke(this);
    }

    public sealed class CustomOrderArmoryVM : ViewModel
    {
        private static readonly EquipmentIndex[] EditableSlots =
        {
            EquipmentIndex.WeaponItemBeginSlot,
            EquipmentIndex.Weapon1,
            EquipmentIndex.Weapon2,
            EquipmentIndex.Weapon3,
            EquipmentIndex.Head,
            EquipmentIndex.Cape,
            EquipmentIndex.Body,
            EquipmentIndex.Gloves,
            EquipmentIndex.Leg,
            EquipmentIndex.ArmorItemEndSlot,
            EquipmentIndex.HorseHarness
        };

        private readonly KnighthoodOrderCampaignBehavior _behavior;
        private readonly CustomOrderData _data;
        private readonly Action _onClose;

        private CustomOrderTroopRole _selectedRole = CustomOrderTroopRole.Knight;
        private EquipmentIndex _selectedSlot = EquipmentIndex.Body;
        private bool _isDeliverMode;
        private bool _liveryOnlyFilter;
        private string _searchQuery = string.Empty;

        private CharacterViewModel _troopPreview = new(CharacterViewModel.StanceTypes.None);
        private MBBindingList<CustomOrderSlotVM> _slots = new();
        private MBBindingList<CustomOrderCatalogItemVM> _catalogItems = new();
        private MBBindingList<CustomOrderDeliverItemVM> _deliverItems = new();

        private string _titleText = string.Empty;
        private string _troopNameText = string.Empty;
        private string _squireTabText = string.Empty;
        private string _knightTabText = string.Empty;
        private string _formationText = string.Empty;
        private string _armorSummaryText = string.Empty;
        private string _weightText = string.Empty;
        private string _pendingSummaryText = string.Empty;
        private string _statusMessage = string.Empty;
        private string _modeButtonText = string.Empty;
        private string _liveryFilterText = string.Empty;
        private string _renameTroopText = string.Empty;
        private string _editBannerText = string.Empty;
        private string _doneText = string.Empty;
        private string _searchPlaceholderText = string.Empty;
        private string _emptyListText = string.Empty;
        private bool _isKnightSelected = true;
        private bool _isListEmpty;

        [DataSourceProperty]
        public CharacterViewModel TroopPreview { get => _troopPreview; set { if (_troopPreview != value) { _troopPreview = value; OnPropertyChangedWithValue(value, nameof(TroopPreview)); } } }

        [DataSourceProperty]
        public MBBindingList<CustomOrderSlotVM> Slots { get => _slots; set { if (_slots != value) { _slots = value; OnPropertyChangedWithValue(value, nameof(Slots)); } } }

        [DataSourceProperty]
        public MBBindingList<CustomOrderCatalogItemVM> CatalogItems { get => _catalogItems; set { if (_catalogItems != value) { _catalogItems = value; OnPropertyChangedWithValue(value, nameof(CatalogItems)); } } }

        [DataSourceProperty]
        public MBBindingList<CustomOrderDeliverItemVM> DeliverItems { get => _deliverItems; set { if (_deliverItems != value) { _deliverItems = value; OnPropertyChangedWithValue(value, nameof(DeliverItems)); } } }

        [DataSourceProperty]
        public string TitleText { get => _titleText; set { if (_titleText != value) { _titleText = value; OnPropertyChangedWithValue(value, nameof(TitleText)); } } }

        [DataSourceProperty]
        public string TroopNameText { get => _troopNameText; set { if (_troopNameText != value) { _troopNameText = value; OnPropertyChangedWithValue(value, nameof(TroopNameText)); } } }

        [DataSourceProperty]
        public string SquireTabText { get => _squireTabText; set { if (_squireTabText != value) { _squireTabText = value; OnPropertyChangedWithValue(value, nameof(SquireTabText)); } } }

        [DataSourceProperty]
        public string KnightTabText { get => _knightTabText; set { if (_knightTabText != value) { _knightTabText = value; OnPropertyChangedWithValue(value, nameof(KnightTabText)); } } }

        [DataSourceProperty]
        public string FormationText { get => _formationText; set { if (_formationText != value) { _formationText = value; OnPropertyChangedWithValue(value, nameof(FormationText)); } } }

        [DataSourceProperty]
        public string ArmorSummaryText { get => _armorSummaryText; set { if (_armorSummaryText != value) { _armorSummaryText = value; OnPropertyChangedWithValue(value, nameof(ArmorSummaryText)); } } }

        [DataSourceProperty]
        public string WeightText { get => _weightText; set { if (_weightText != value) { _weightText = value; OnPropertyChangedWithValue(value, nameof(WeightText)); } } }

        [DataSourceProperty]
        public string PendingSummaryText { get => _pendingSummaryText; set { if (_pendingSummaryText != value) { _pendingSummaryText = value; OnPropertyChangedWithValue(value, nameof(PendingSummaryText)); } } }

        [DataSourceProperty]
        public string StatusMessage { get => _statusMessage; set { if (_statusMessage != value) { _statusMessage = value; OnPropertyChangedWithValue(value, nameof(StatusMessage)); } } }

        [DataSourceProperty]
        public string ModeButtonText { get => _modeButtonText; set { if (_modeButtonText != value) { _modeButtonText = value; OnPropertyChangedWithValue(value, nameof(ModeButtonText)); } } }

        [DataSourceProperty]
        public string LiveryFilterText { get => _liveryFilterText; set { if (_liveryFilterText != value) { _liveryFilterText = value; OnPropertyChangedWithValue(value, nameof(LiveryFilterText)); } } }

        [DataSourceProperty]
        public bool IsLiveryOnlyFilter { get => _liveryOnlyFilter; set { if (_liveryOnlyFilter != value) { _liveryOnlyFilter = value; OnPropertyChangedWithValue(value, nameof(IsLiveryOnlyFilter)); } } }

        [DataSourceProperty]
        public string RenameTroopText { get => _renameTroopText; set { if (_renameTroopText != value) { _renameTroopText = value; OnPropertyChangedWithValue(value, nameof(RenameTroopText)); } } }

        [DataSourceProperty]
        public string EditBannerText { get => _editBannerText; set { if (_editBannerText != value) { _editBannerText = value; OnPropertyChangedWithValue(value, nameof(EditBannerText)); } } }

        [DataSourceProperty]
        public string DoneText { get => _doneText; set { if (_doneText != value) { _doneText = value; OnPropertyChangedWithValue(value, nameof(DoneText)); } } }

        [DataSourceProperty]
        public string SearchPlaceholderText { get => _searchPlaceholderText; set { if (_searchPlaceholderText != value) { _searchPlaceholderText = value; OnPropertyChangedWithValue(value, nameof(SearchPlaceholderText)); } } }

        [DataSourceProperty]
        public string EmptyListText { get => _emptyListText; set { if (_emptyListText != value) { _emptyListText = value; OnPropertyChangedWithValue(value, nameof(EmptyListText)); } } }

        [DataSourceProperty]
        public bool IsListEmpty { get => _isListEmpty; set { if (_isListEmpty != value) { _isListEmpty = value; OnPropertyChangedWithValue(value, nameof(IsListEmpty)); } } }

        [DataSourceProperty]
        public bool IsKnightSelected
        {
            get => _isKnightSelected;
            set
            {
                if (_isKnightSelected != value)
                {
                    _isKnightSelected = value;
                    OnPropertyChangedWithValue(value, nameof(IsKnightSelected));
                    OnPropertyChanged(nameof(IsSquireSelected));
                }
            }
        }

        [DataSourceProperty]
        public bool IsSquireSelected => !_isKnightSelected;

        [DataSourceProperty]
        public bool IsDeliverMode { get => _isDeliverMode; set { if (_isDeliverMode != value) { _isDeliverMode = value; OnPropertyChangedWithValue(value, nameof(IsDeliverMode)); OnPropertyChanged(nameof(IsCatalogMode)); } } }

        [DataSourceProperty]
        public bool IsCatalogMode => !_isDeliverMode;

        [DataSourceProperty]
        public string SearchQuery
        {
            get => _searchQuery;
            set
            {
                if (_searchQuery != value)
                {
                    _searchQuery = value ?? string.Empty;
                    OnPropertyChangedWithValue(_searchQuery, nameof(SearchQuery));
                    RefreshItemLists();
                }
            }
        }

        public CustomOrderArmoryVM(KnighthoodOrderCampaignBehavior behavior, CustomOrderData data, Action onClose)
        {
            _behavior = behavior;
            _data = data;
            _onClose = onClose;
            RefreshAll();
        }

        public void RefreshAll()
        {
            TitleText = BkoText.S("bko_cko_armory_title", "{ORDER_NAME} — Armory & Doctrine", ("ORDER_NAME", _data.OrderName));
            SquireTabText = _data.SquireProfile.Name;
            KnightTabText = _data.KnightProfile.Name;
            IsKnightSelected = _selectedRole == CustomOrderTroopRole.Knight;
            OnPropertyChanged(nameof(IsSquireSelected));

            RenameTroopText = BkoText.S("bko_cko_btn_rename_troop", "Rename Troop");
            EditBannerText = BkoText.S("bko_cko_btn_edit_banner", "Edit Banner");
            DoneText = BkoText.S("bko_cko_btn_done", "Done");
            SearchPlaceholderText = BkoText.S("bko_cko_search_placeholder", "Search items...");

            var profile = _selectedRole == CustomOrderTroopRole.Knight ? _data.KnightProfile : _data.SquireProfile;
            TroopNameText = $"{profile.Name} (Lv {profile.Level})";

            ModeButtonText = _isDeliverMode
                ? BkoText.S("bko_cko_btn_show_catalog", "Back to Unlocked Catalog")
                : BkoText.S("bko_cko_btn_deliver_proto", "Deliver Prototypes from Inventory");
            LiveryFilterText = _liveryOnlyFilter
                ? BkoText.S("bko_cko_filter_livery_on", "Livery Only: ON")
                : BkoText.S("bko_cko_filter_livery_off", "Livery Only: OFF");

            RefreshPreview();
            RefreshSlots();
            RefreshItemLists();
            RefreshPendingSummary();
        }

        private void RefreshPreview()
        {
            string troopId = _selectedRole == CustomOrderTroopRole.Knight
                ? CustomOrderConstants.KnightTroopId
                : CustomOrderConstants.SquireTroopId;
            CharacterObject? troop = MBObjectManager.Instance?.GetObject<CharacterObject>(troopId);
            if (troop == null) return;

            _troopPreview?.OnFinalize();
            var preview = new CharacterViewModel(CharacterViewModel.StanceTypes.None);
            preview.FillFrom(troop, -1, _data.BannerCode);

            var order = KnighthoodOrderManager.Instance.GetOrderById(CustomOrderConstants.OrderId);
            if (order != null && OrderBannerService.TryGetBattleVisualIdentity(order, out uint c1, out uint c2, out _, out _))
            {
                preview.ArmorColor1 = c1;
                preview.ArmorColor2 = c2;
            }
            TroopPreview = preview;

            Equipment? eq = troop.FirstBattleEquipment;
            if (eq != null)
            {
                FormationText = BkoText.S("bko_cko_formation_stat", "Formation: {FORMATION}", ("FORMATION", troop.DefaultFormationClass.ToString()));
                ArmorSummaryText = BkoText.S("bko_cko_armor_stat", "Armor H/B/A/L: {H}/{B}/{A}/{L}",
                    ("H", (int)eq.GetHeadArmorSum()),
                    ("B", (int)eq.GetHumanBodyArmorSum()),
                    ("A", (int)eq.GetArmArmorSum()),
                    ("L", (int)eq.GetLegArmorSum()));
                float totalW = eq.GetTotalWeightOfArmor(true) + eq.GetTotalWeightOfWeapons();
                WeightText = BkoText.S("bko_cko_weight_stat", "Weight: {W} · Catalog: {C} items",
                    ("W", $"{totalW:0.0}"), ("C", _data.Catalog.Count));
            }
        }

        private static void FinalizeAndClear<T>(MBBindingList<T> list) where T : ViewModel
        {
            foreach (var vm in list) vm?.OnFinalize();
            list.Clear();
        }

        public override void OnFinalize()
        {
            _troopPreview?.OnFinalize();
            FinalizeAndClear(Slots);
            FinalizeAndClear(CatalogItems);
            FinalizeAndClear(DeliverItems);
            base.OnFinalize();
        }

        private void RefreshSlots()
        {
            FinalizeAndClear(Slots);
            var profile = _selectedRole == CustomOrderTroopRole.Knight ? _data.KnightProfile : _data.SquireProfile;

            foreach (var slot in EditableSlots)
            {
                ItemObject? item = null;
                if (profile.EquipmentSlots.TryGetValue((int)slot, out string? itemId) && !string.IsNullOrWhiteSpace(itemId))
                {
                    item = CustomOrderRuntimeService.ResolveCatalogItem(_data, itemId);
                }

                var pending = _data.PendingReequips.FirstOrDefault(p => p.Role == _selectedRole && p.EquipmentSlotIndex == (int)slot);
                string pendingStr = string.Empty;
                if (pending != null)
                {
                    var pItem = CustomOrderRuntimeService.ResolveCatalogItem(_data, pending.TargetItemId);
                    int remDays = Math.Max(1, (int)Math.Ceiling(pending.CompletionTime.RemainingDaysFromNow));
                    pendingStr = $"-> {pItem?.Name?.ToString() ?? pending.TargetItemId} ({remDays}d)";
                }

                Slots.Add(new CustomOrderSlotVM(slot, GetSlotDisplayName(slot), item, _data.BannerCode, pendingStr, slot == _selectedSlot, OnSlotSelected, OnSlotCleared));
            }
        }

        private void RefreshItemLists()
        {
            FinalizeAndClear(CatalogItems);
            FinalizeAndClear(DeliverItems);

            string query = _searchQuery.Trim();
            int maxChapterTier = CustomOrderCatalogService.GetMaxChapterTier(_behavior.Chapters);
            var profile = _selectedRole == CustomOrderTroopRole.Knight ? _data.KnightProfile : _data.SquireProfile;

            if (_isDeliverMode)
            {
                ItemRoster? roster = PartyBase.MainParty?.ItemRoster;
                if (roster != null)
                {
                    for (int i = 0; i < roster.Count; i++)
                    {
                        var elem = roster.GetElementCopyAtIndex(i);
                        if (elem.Amount <= 0 || elem.EquipmentElement.Item == null) continue;
                        if (!CustomOrderCatalogService.CanDeliverAsPrototype(elem.EquipmentElement, _data, out _)) continue;
                        if (_liveryOnlyFilter && !CustomOrderCatalogService.SupportsOrderLivery(elem.EquipmentElement.Item)) continue;

                        string name = elem.EquipmentElement.Item.Name?.ToString() ?? string.Empty;
                        if (!string.IsNullOrEmpty(query) && name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;

                        DeliverItems.Add(new CustomOrderDeliverItemVM(elem.EquipmentElement, _data.BannerCode, elem.Amount, OnDeliverItem));
                    }
                }
                IsListEmpty = DeliverItems.Count == 0;
                EmptyListText = IsListEmpty
                    ? BkoText.S("bko_cko_empty_deliver", "No eligible prototypes in party inventory.")
                    : string.Empty;
                return;
            }

            profile.EquipmentSlots.TryGetValue((int)_selectedSlot, out string? equippedId);

            foreach (var entry in _data.Catalog.Values.OrderByDescending(e => (int)(CustomOrderRuntimeService.ResolveCatalogItem(_data, e.ItemId)?.Tier ?? 0)))
            {
                var item = CustomOrderRuntimeService.ResolveCatalogItem(_data, entry.ItemId);
                if (item == null) continue;
                if (!CustomOrderCatalogService.IsItemCompatibleWithSlot(item, _selectedSlot)) continue;
                if (_liveryOnlyFilter && !CustomOrderCatalogService.SupportsOrderLivery(item)) continue;

                string itemName = item.Name?.ToString() ?? string.Empty;
                if (!string.IsNullOrEmpty(query) && itemName.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;

                bool canEquip = CustomOrderCatalogService.CanEquipInSlot(item, _selectedSlot, maxChapterTier, profile, out string msg, out bool hardBlock);
                bool isEquipped = string.Equals(equippedId, item.StringId, StringComparison.OrdinalIgnoreCase);
                int cost = CustomOrderCatalogService.CalculateReequipGoldCost(item, _selectedRole);
                int days = CustomOrderCatalogService.CalculateReequipDays(item, _selectedRole);

                CatalogItems.Add(new CustomOrderCatalogItemVM(item, _data.BannerCode, entry, canEquip && !hardBlock && !isEquipped, isEquipped, msg, cost, days, OnEquipCatalogItem));
            }

            IsListEmpty = CatalogItems.Count == 0;
            EmptyListText = IsListEmpty
                ? BkoText.S("bko_cko_empty_catalog", "No unlocked items match this slot and filter.")
                : string.Empty;
        }

        private void RefreshPendingSummary()
        {
            if (_data.PendingReequips.Count == 0)
            {
                PendingSummaryText = BkoText.S("bko_cko_no_pending", "No active re-equipment commissions. Chapter Tier max item tier: T{MAX_T}.",
                    ("MAX_T", Math.Min(6, CustomOrderCatalogService.GetMaxAllowedItemTierForChapter(CustomOrderCatalogService.GetMaxChapterTier(_behavior.Chapters)))));
                return;
            }

            var lines = new List<string>();
            foreach (var p in _data.PendingReequips)
            {
                var pItem = CustomOrderRuntimeService.ResolveCatalogItem(_data, p.TargetItemId);
                int remDays = Math.Max(1, (int)Math.Ceiling(p.CompletionTime.RemainingDaysFromNow));
                string roleName = p.Role == CustomOrderTroopRole.Knight ? _data.KnightProfile.Name : _data.SquireProfile.Name;
                lines.Add($"• {roleName}: {pItem?.Name?.ToString() ?? p.TargetItemId} ({remDays}d)");
            }
            PendingSummaryText = string.Join("\n", lines);
        }

        private void OnSlotSelected(CustomOrderSlotVM slotVm)
        {
            _selectedSlot = slotVm.SlotIndex;
            RefreshSlots();
            RefreshItemLists();
        }

        private void OnSlotCleared(CustomOrderSlotVM slotVm)
        {
            CustomOrderCatalogService.ClearSlotImmediate(_data, _selectedRole, slotVm.SlotIndex);
            StatusMessage = BkoText.S("bko_cko_slot_cleared", "Cleared {SLOT}.", ("SLOT", slotVm.SlotLabel));
            RefreshAll();
        }

        private void OnEquipCatalogItem(CustomOrderCatalogItemVM itemVm)
        {
            int maxChapterTier = CustomOrderCatalogService.GetMaxChapterTier(_behavior.Chapters);
            if (CustomOrderCatalogService.QueueReequipItem(_data, _selectedRole, _selectedSlot, itemVm.Item, maxChapterTier, out string feedback))
            {
                StatusMessage = feedback;
                RefreshSlots();
                RefreshItemLists();
                RefreshPendingSummary();
            }
            else
            {
                StatusMessage = feedback;
            }
        }

        private void OnDeliverItem(CustomOrderDeliverItemVM deliverVm)
        {
            var roster = PartyBase.MainParty?.ItemRoster;
            if (roster == null) return;
            if (CustomOrderCatalogService.DeliverPrototype(_data, roster, deliverVm.Element, out string feedback))
            {
                StatusMessage = feedback;
                RefreshAll();
            }
            else
            {
                StatusMessage = feedback;
            }
        }

        public void ExecuteSelectSquire()
        {
            _selectedRole = CustomOrderTroopRole.Squire;
            RefreshAll();
        }

        public void ExecuteSelectKnight()
        {
            _selectedRole = CustomOrderTroopRole.Knight;
            RefreshAll();
        }

        public void ExecuteToggleDeliverMode()
        {
            IsDeliverMode = !_isDeliverMode;
            RefreshAll();
        }

        public void ExecuteToggleLiveryFilter()
        {
            IsLiveryOnlyFilter = !_liveryOnlyFilter;
            RefreshAll();
        }

        public void ExecuteRenameTroop()
        {
            var profile = _selectedRole == CustomOrderTroopRole.Knight ? _data.KnightProfile : _data.SquireProfile;
            InformationManager.ShowTextInquiry(new TextInquiryData(
                BkoText.S("bko_cko_rename_troop_title", "Rename Order Troop"),
                BkoText.S("bko_cko_rename_troop_desc", "Enter new name for {CURR}:", ("CURR", profile.Name)),
                true,
                true,
                BkoText.S("bko_cko_continue", "Confirm"),
                BkoText.S("bko_cancel", "Cancel"),
                newName =>
                {
                    if (string.IsNullOrWhiteSpace(newName)) return;
                    profile.Name = newName.Trim();
                    CustomOrderRuntimeService.ApplyOrReset(_data);
                    RefreshAll();
                },
                null,
                false,
                t => t != null && t.Trim().Length >= 3
                    ? new Tuple<bool, string>(true, string.Empty)
                    : new Tuple<bool, string>(false, BkoText.S("bko_cko_name_too_short", "Name must be at least 3 characters.")),
                defaultInputText: profile.Name));
        }

        public void ExecuteOpenBannerEditor()
        {
            _onClose?.Invoke();
            _behavior.OpenCustomOrderBannerEditor(() => CustomOrderArmoryScreen.Open(_behavior));
        }

        public void ExecuteDone()
        {
            _onClose?.Invoke();
        }

        private static string GetSlotDisplayName(EquipmentIndex slot) => slot switch
        {
            EquipmentIndex.WeaponItemBeginSlot => BkoText.S("bko_slot_w0", "Weapon 1"),
            EquipmentIndex.Weapon1 => BkoText.S("bko_slot_w1", "Weapon 2"),
            EquipmentIndex.Weapon2 => BkoText.S("bko_slot_w2", "Weapon 3"),
            EquipmentIndex.Weapon3 => BkoText.S("bko_slot_w3", "Weapon 4"),
            EquipmentIndex.Head => BkoText.S("bko_slot_head", "Head"),
            EquipmentIndex.Cape => BkoText.S("bko_slot_cape", "Shoulder"),
            EquipmentIndex.Body => BkoText.S("bko_slot_body", "Body"),
            EquipmentIndex.Gloves => BkoText.S("bko_slot_gloves", "Hands"),
            EquipmentIndex.Leg => BkoText.S("bko_slot_leg", "Legs"),
            EquipmentIndex.ArmorItemEndSlot => BkoText.S("bko_slot_horse", "Mount"),
            EquipmentIndex.HorseHarness => BkoText.S("bko_slot_harness", "Harness"),
            _ => slot.ToString()
        };
    }
}
