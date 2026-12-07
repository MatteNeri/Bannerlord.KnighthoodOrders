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
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Core.ViewModels
{
    public sealed class CustomOrderStagedChange
    {
        public CustomOrderTroopRole Role { get; set; }
        public EquipmentIndex Slot { get; set; }
        public ItemObject? TargetItem { get; set; }
        public int GoldCost { get; set; }
        public int Days { get; set; }
        public bool OverwritesPending { get; set; }
    }

    public sealed class CustomOrderSlotVM : ViewModel
    {
        private readonly Action<CustomOrderSlotVM> _onSelect;
        private readonly Action<CustomOrderSlotVM> _onClear;
        private readonly Func<List<TooltipProperty>>? _tooltipBuilder;

        public EquipmentIndex SlotIndex { get; }

        private string _slotLabel = string.Empty;
        private string _itemName = string.Empty;
        private string _pendingText = string.Empty;
        private string _stagedText = string.Empty;
        private bool _isSelected;
        private bool _canClear;
        private bool _hasPending;
        private bool _hasStaged;
        private ItemImageIdentifierVM? _itemImage;

        [DataSourceProperty]
        public string SlotLabel { get => _slotLabel; set { if (_slotLabel != value) { _slotLabel = value; OnPropertyChangedWithValue(value, nameof(SlotLabel)); } } }

        [DataSourceProperty]
        public string ItemName { get => _itemName; set { if (_itemName != value) { _itemName = value; OnPropertyChangedWithValue(value, nameof(ItemName)); } } }

        [DataSourceProperty]
        public string PendingText { get => _pendingText; set { if (_pendingText != value) { _pendingText = value; OnPropertyChangedWithValue(value, nameof(PendingText)); } } }

        [DataSourceProperty]
        public string StagedText { get => _stagedText; set { if (_stagedText != value) { _stagedText = value; OnPropertyChangedWithValue(value, nameof(StagedText)); } } }

        [DataSourceProperty]
        public bool IsSelected { get => _isSelected; set { if (_isSelected != value) { _isSelected = value; OnPropertyChangedWithValue(value, nameof(IsSelected)); } } }

        [DataSourceProperty]
        public bool CanClear { get => _canClear; set { if (_canClear != value) { _canClear = value; OnPropertyChangedWithValue(value, nameof(CanClear)); } } }

        [DataSourceProperty]
        public bool HasPending { get => _hasPending; set { if (_hasPending != value) { _hasPending = value; OnPropertyChangedWithValue(value, nameof(HasPending)); } } }

        [DataSourceProperty]
        public bool HasStaged { get => _hasStaged; set { if (_hasStaged != value) { _hasStaged = value; OnPropertyChangedWithValue(value, nameof(HasStaged)); } } }

        [DataSourceProperty]
        public ItemImageIdentifierVM? ItemImage { get => _itemImage; set { if (_itemImage != value) { _itemImage = value; OnPropertyChangedWithValue(value, nameof(ItemImage)); } } }

        public CustomOrderSlotVM(
            EquipmentIndex slotIndex,
            string label,
            ItemObject? displayItem,
            string bannerCode,
            string pendingText,
            string stagedText,
            bool canClear,
            bool isSelected,
            Action<CustomOrderSlotVM> onSelect,
            Action<CustomOrderSlotVM> onClear,
            Func<List<TooltipProperty>>? tooltipBuilder,
            string? displayItemName = null)
        {
            SlotIndex = slotIndex;
            _onSelect = onSelect;
            _onClear = onClear;
            _tooltipBuilder = tooltipBuilder;
            _slotLabel = label;
            _isSelected = isSelected;
            _canClear = canClear;
            _itemName = !string.IsNullOrWhiteSpace(displayItemName)
                ? displayItemName!
                : (displayItem?.Name?.ToString() ?? BkoText.S("bko_cko_slot_empty", "Empty"));
            _hasStaged = !string.IsNullOrWhiteSpace(stagedText);
            _stagedText = stagedText;
            _hasPending = !_hasStaged && !string.IsNullOrWhiteSpace(pendingText);
            _pendingText = pendingText;
            _itemImage = displayItem != null ? new ItemImageIdentifierVM(displayItem, bannerCode) : new ItemImageIdentifierVM(null);
        }

        public void ExecuteSelect() => _onSelect?.Invoke(this);
        public void ExecuteClear() => _onClear?.Invoke(this);

        public void ExecuteBeginHint()
        {
            if (_tooltipBuilder == null) return;
            var props = _tooltipBuilder();
            if (props.Count > 0)
            {
                InformationManager.ShowTooltip(typeof(List<TooltipProperty>), props);
            }
        }

        public void ExecuteEndHint()
        {
            MBInformationManager.HideInformations();
        }
    }

    public sealed class CustomOrderCatalogItemVM : ViewModel
    {
        private readonly Action<CustomOrderCatalogItemVM> _onEquip;
        private readonly Func<List<TooltipProperty>>? _tooltipBuilder;
        public ItemObject Item { get; }

        private string _nameText = string.Empty;
        private string _metaText = string.Empty;
        private string _costText = string.Empty;
        private bool _canEquip;
        private bool _isCurrentlyEquipped;
        private bool _isStaged;
        private ItemImageIdentifierVM? _itemImage;

        [DataSourceProperty]
        public string NameText { get => _nameText; set { if (_nameText != value) { _nameText = value; OnPropertyChangedWithValue(value, nameof(NameText)); } } }

        [DataSourceProperty]
        public string MetaText { get => _metaText; set { if (_metaText != value) { _metaText = value; OnPropertyChangedWithValue(value, nameof(MetaText)); } } }

        [DataSourceProperty]
        public string CostText { get => _costText; set { if (_costText != value) { _costText = value; OnPropertyChangedWithValue(value, nameof(CostText)); } } }

        [DataSourceProperty]
        public bool CanEquip { get => _canEquip; set { if (_canEquip != value) { _canEquip = value; OnPropertyChangedWithValue(value, nameof(CanEquip)); } } }

        [DataSourceProperty]
        public bool IsCurrentlyEquipped { get => _isCurrentlyEquipped; set { if (_isCurrentlyEquipped != value) { _isCurrentlyEquipped = value; OnPropertyChangedWithValue(value, nameof(IsCurrentlyEquipped)); } } }

        [DataSourceProperty]
        public bool IsStaged { get => _isStaged; set { if (_isStaged != value) { _isStaged = value; OnPropertyChangedWithValue(value, nameof(IsStaged)); } } }

        [DataSourceProperty]
        public ItemImageIdentifierVM? ItemImage { get => _itemImage; set { if (_itemImage != value) { _itemImage = value; OnPropertyChangedWithValue(value, nameof(ItemImage)); } } }

        public CustomOrderCatalogItemVM(
            ItemObject item,
            string bannerCode,
            CustomOrderCatalogEntry? entry,
            bool isCulturalBase,
            bool canEquip,
            bool isEquipped,
            bool isStaged,
            string warningOrBlock,
            int goldCost,
            int days,
            Action<CustomOrderCatalogItemVM> onEquip,
            Func<List<TooltipProperty>>? tooltipBuilder)
        {
            Item = item;
            _onEquip = onEquip;
            _tooltipBuilder = tooltipBuilder;
            _canEquip = canEquip;
            _isCurrentlyEquipped = isEquipped;
            _isStaged = isStaged;
            _itemImage = new ItemImageIdentifierVM(item, bannerCode);

            int qTier = entry?.QualityTier ?? 0;
            string qualityPrefix = qTier > 0
                ? $"[{CustomOrderForgeService.GetQualityLabel(qTier)}] "
                : string.Empty;
            _nameText = qualityPrefix + (item.Name?.ToString() ?? item.StringId);

            int itemTier = (int)item.Tier + 1;
            string cultureStr = item.Culture?.Name?.ToString() ?? "-";
            string craftedTag = item.IsCraftedByPlayer
                ? $" · {BkoText.S("bko_cko_tag_crafted", "Crafted")}"
                : string.Empty;
            string sourceTag = !isCulturalBase && !item.IsCraftedByPlayer
                ? $" · {BkoText.S("bko_cko_tag_prototype", "Prototype")}"
                : string.Empty;
            _metaText = string.IsNullOrEmpty(warningOrBlock)
                ? $"T{itemTier} · {cultureStr}{sourceTag}{craftedTag}"
                : $"T{itemTier} · {warningOrBlock}";

            if (isStaged)
            {
                _costText = BkoText.S("bko_cko_staged_cost_badge", "Staged · {COST}g · {DAYS}d", ("COST", goldCost), ("DAYS", days));
            }
            else if (isEquipped)
            {
                _costText = BkoText.S("bko_cko_equipped_badge", "Equipped");
            }
            else
            {
                _costText = $"{goldCost:N0}g · {days}d";
            }
        }

        public void ExecuteEquip() => _onEquip?.Invoke(this);

        public void ExecuteBeginHint()
        {
            if (_tooltipBuilder == null) return;
            var props = _tooltipBuilder();
            if (props.Count > 0)
            {
                InformationManager.ShowTooltip(typeof(List<TooltipProperty>), props);
            }
        }

        public void ExecuteEndHint()
        {
            MBInformationManager.HideInformations();
        }
    }

    public sealed class CustomOrderDeliverItemVM : ViewModel
    {
        private readonly Action<CustomOrderDeliverItemVM> _onDeliver;
        private readonly Func<List<TooltipProperty>>? _tooltipBuilder;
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

        public CustomOrderDeliverItemVM(
            EquipmentElement element,
            string bannerCode,
            int count,
            Action<CustomOrderDeliverItemVM> onDeliver,
            Func<List<TooltipProperty>>? tooltipBuilder)
        {
            Element = element;
            _onDeliver = onDeliver;
            _tooltipBuilder = tooltipBuilder;
            _nameText = element.Item?.Name?.ToString() ?? string.Empty;
            int tier = (int)(element.Item?.Tier ?? ItemObject.ItemTiers.Tier1) + 1;
            string crafted = element.Item?.IsCraftedByPlayer == true ? " · Crafted" : string.Empty;
            _metaText = $"T{tier} · x{count}{crafted}";
            _unlockButtonText = BkoText.S("bko_cko_btn_unlock", "Unlock");
            _itemImage = element.Item != null ? new ItemImageIdentifierVM(element.Item, bannerCode) : new ItemImageIdentifierVM(null);
        }

        public void ExecuteDeliver() => _onDeliver?.Invoke(this);

        public void ExecuteBeginHint()
        {
            if (_tooltipBuilder == null) return;
            var props = _tooltipBuilder();
            if (props.Count > 0)
            {
                InformationManager.ShowTooltip(typeof(List<TooltipProperty>), props);
            }
        }

        public void ExecuteEndHint()
        {
            MBInformationManager.HideInformations();
        }
    }

    public enum ArmorySortMode
    {
        Tier,
        PrimaryStat,
        Cost,
        Weight,
        Name
    }

    public enum ArmoryWeaponFilter
    {
        All,
        OneHanded,
        TwoHanded,
        Polearm,
        Ranged,
        Thrown,
        Ammo,
        Shield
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

        private enum ArmoryRightTab
        {
            Armory = 0,
            Training = 1,
            Forge = 2
        }

        private readonly KnighthoodOrderCampaignBehavior _behavior;
        private readonly CustomOrderData _data;
        private readonly Action _onClose;
        private readonly Dictionary<(CustomOrderTroopRole Role, EquipmentIndex Slot), CustomOrderStagedChange> _stagedChanges;

        private CustomOrderTroopRole _selectedRole = CustomOrderTroopRole.Knight;
        private EquipmentIndex _selectedSlot = EquipmentIndex.Body;
        private bool _isDeliverMode;
        private string _searchQuery = string.Empty;
        private ArmorySortMode _sortMode = ArmorySortMode.Tier;
        private bool _sortDescending = true;
        private ArmoryWeaponFilter _weaponFilter = ArmoryWeaponFilter.All;
        private int _totalAvailableCatalogCount;

        private ArmoryRightTab _rightTab = ArmoryRightTab.Armory;
        private string _selectedTrainingSkillId = "OneHanded";
        private string _forgeSearchQuery = string.Empty;
        private bool _isForgeEquippedOnly = true;

        private CharacterViewModel _troopPreview = new(CharacterViewModel.StanceTypes.None);
        private MBBindingList<CustomOrderSlotVM> _slots = new();
        private MBBindingList<CustomOrderCatalogItemVM> _catalogItems = new();
        private MBBindingList<CustomOrderDeliverItemVM> _deliverItems = new();
        private MBBindingList<CustomOrderSkillRowVM> _trainingSkills = new();
        private MBBindingList<CustomOrderInstructorRowVM> _eligibleInstructors = new();
        private MBBindingList<CustomOrderIngotRowVM> _ingotRows = new();
        private MBBindingList<CustomOrderForgeRowVM> _forgeItems = new();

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
        private string _renameTroopText = string.Empty;
        private string _editBannerText = string.Empty;
        private string _doneText = string.Empty;
        private string _confirmText = string.Empty;
        private string _resetText = string.Empty;
        private string _cartSummaryText = string.Empty;
        private string _searchPlaceholderText = string.Empty;
        private string _emptyListText = string.Empty;
        private string _sortTierText = string.Empty;
        private string _sortStatText = string.Empty;
        private string _sortCostText = string.Empty;
        private string _sortWeightText = string.Empty;
        private string _sortNameText = string.Empty;
        private string _sortDirectionText = string.Empty;
        private string _filterAllText = string.Empty;
        private string _filter1HText = string.Empty;
        private string _filter2HText = string.Empty;
        private string _filterPolearmText = string.Empty;
        private string _filterRangedText = string.Empty;
        private string _filterThrownText = string.Empty;
        private string _filterAmmoText = string.Empty;
        private string _filterShieldText = string.Empty;
        private bool _isKnightSelected = true;
        private bool _isListEmpty;
        private bool _hasStagedChanges;
        private bool _canConfirmCart;
        private bool _isCartOverBudget;

        private string _armoryTabText = string.Empty;
        private string _trainingTabText = string.Empty;
        private string _forgeTabText = string.Empty;
        private string _doctrineXpText = string.Empty;
        private string _trainingProgressText = string.Empty;
        private bool _hasActiveTraining;
        private string _activeTrainingSummaryText = string.Empty;
        private string _stopTrainingText = string.Empty;
        private string _selectedFocusHeaderText = string.Empty;
        private string _preceptorButtonText = string.Empty;
        private bool _canHirePreceptor;
        private bool _noEligibleCompanions;
        private string _noEligibleCompanionsText = string.Empty;
        private string _forgeSearchPlaceholderText = string.Empty;
        private string _forgeFilterToggleText = string.Empty;
        private string _depositAllIngotsText = string.Empty;
        private bool _canDepositAnyIngot;
        private bool _isForgeListEmpty;
        private string _forgeEmptyText = string.Empty;

        [DataSourceProperty]
        public CharacterViewModel TroopPreview { get => _troopPreview; set { if (_troopPreview != value) { _troopPreview = value; OnPropertyChangedWithValue(value, nameof(TroopPreview)); } } }

        [DataSourceProperty]
        public MBBindingList<CustomOrderSlotVM> Slots { get => _slots; set { if (_slots != value) { _slots = value; OnPropertyChangedWithValue(value, nameof(Slots)); } } }

        [DataSourceProperty]
        public MBBindingList<CustomOrderCatalogItemVM> CatalogItems { get => _catalogItems; set { if (_catalogItems != value) { _catalogItems = value; OnPropertyChangedWithValue(value, nameof(CatalogItems)); } } }

        [DataSourceProperty]
        public MBBindingList<CustomOrderDeliverItemVM> DeliverItems { get => _deliverItems; set { if (_deliverItems != value) { _deliverItems = value; OnPropertyChangedWithValue(value, nameof(DeliverItems)); } } }

        [DataSourceProperty]
        public MBBindingList<CustomOrderSkillRowVM> TrainingSkills { get => _trainingSkills; set { if (_trainingSkills != value) { _trainingSkills = value; OnPropertyChangedWithValue(value, nameof(TrainingSkills)); } } }

        [DataSourceProperty]
        public MBBindingList<CustomOrderInstructorRowVM> EligibleInstructors { get => _eligibleInstructors; set { if (_eligibleInstructors != value) { _eligibleInstructors = value; OnPropertyChangedWithValue(value, nameof(EligibleInstructors)); } } }

        [DataSourceProperty]
        public MBBindingList<CustomOrderIngotRowVM> IngotRows { get => _ingotRows; set { if (_ingotRows != value) { _ingotRows = value; OnPropertyChangedWithValue(value, nameof(IngotRows)); } } }

        [DataSourceProperty]
        public MBBindingList<CustomOrderForgeRowVM> ForgeItems { get => _forgeItems; set { if (_forgeItems != value) { _forgeItems = value; OnPropertyChangedWithValue(value, nameof(ForgeItems)); } } }

        [DataSourceProperty]
        public bool IsArmoryTabSelected => _rightTab == ArmoryRightTab.Armory;

        [DataSourceProperty]
        public bool IsTrainingTabSelected => _rightTab == ArmoryRightTab.Training;

        [DataSourceProperty]
        public bool IsForgeTabSelected => _rightTab == ArmoryRightTab.Forge;

        [DataSourceProperty]
        public string ArmoryTabText { get => _armoryTabText; set { if (_armoryTabText != value) { _armoryTabText = value; OnPropertyChangedWithValue(value, nameof(ArmoryTabText)); } } }

        [DataSourceProperty]
        public string TrainingTabText { get => _trainingTabText; set { if (_trainingTabText != value) { _trainingTabText = value; OnPropertyChangedWithValue(value, nameof(TrainingTabText)); } } }

        [DataSourceProperty]
        public string ForgeTabText { get => _forgeTabText; set { if (_forgeTabText != value) { _forgeTabText = value; OnPropertyChangedWithValue(value, nameof(ForgeTabText)); } } }

        [DataSourceProperty]
        public string DoctrineXpText { get => _doctrineXpText; set { if (_doctrineXpText != value) { _doctrineXpText = value; OnPropertyChangedWithValue(value, nameof(DoctrineXpText)); } } }

        [DataSourceProperty]
        public string TrainingProgressText { get => _trainingProgressText; set { if (_trainingProgressText != value) { _trainingProgressText = value; OnPropertyChangedWithValue(value, nameof(TrainingProgressText)); } } }

        [DataSourceProperty]
        public bool HasActiveTraining { get => _hasActiveTraining; set { if (_hasActiveTraining != value) { _hasActiveTraining = value; OnPropertyChangedWithValue(value, nameof(HasActiveTraining)); OnPropertyChanged(nameof(NoActiveTraining)); } } }

        [DataSourceProperty]
        public bool NoActiveTraining => !_hasActiveTraining;

        [DataSourceProperty]
        public string ActiveTrainingSummaryText { get => _activeTrainingSummaryText; set { if (_activeTrainingSummaryText != value) { _activeTrainingSummaryText = value; OnPropertyChangedWithValue(value, nameof(ActiveTrainingSummaryText)); } } }

        [DataSourceProperty]
        public string StopTrainingText { get => _stopTrainingText; set { if (_stopTrainingText != value) { _stopTrainingText = value; OnPropertyChangedWithValue(value, nameof(StopTrainingText)); } } }

        [DataSourceProperty]
        public string SelectedFocusHeaderText { get => _selectedFocusHeaderText; set { if (_selectedFocusHeaderText != value) { _selectedFocusHeaderText = value; OnPropertyChangedWithValue(value, nameof(SelectedFocusHeaderText)); } } }

        [DataSourceProperty]
        public string PreceptorButtonText { get => _preceptorButtonText; set { if (_preceptorButtonText != value) { _preceptorButtonText = value; OnPropertyChangedWithValue(value, nameof(PreceptorButtonText)); } } }

        [DataSourceProperty]
        public bool CanHirePreceptor { get => _canHirePreceptor; set { if (_canHirePreceptor != value) { _canHirePreceptor = value; OnPropertyChangedWithValue(value, nameof(CanHirePreceptor)); } } }

        [DataSourceProperty]
        public bool NoEligibleCompanions { get => _noEligibleCompanions; set { if (_noEligibleCompanions != value) { _noEligibleCompanions = value; OnPropertyChangedWithValue(value, nameof(NoEligibleCompanions)); } } }

        [DataSourceProperty]
        public string NoEligibleCompanionsText { get => _noEligibleCompanionsText; set { if (_noEligibleCompanionsText != value) { _noEligibleCompanionsText = value; OnPropertyChangedWithValue(value, nameof(NoEligibleCompanionsText)); } } }

        [DataSourceProperty]
        public string ForgeSearchQuery
        {
            get => _forgeSearchQuery;
            set
            {
                if (_forgeSearchQuery != value)
                {
                    _forgeSearchQuery = value ?? string.Empty;
                    OnPropertyChangedWithValue(_forgeSearchQuery, nameof(ForgeSearchQuery));
                    RefreshForgeTab();
                }
            }
        }

        [DataSourceProperty]
        public string ForgeSearchPlaceholderText { get => _forgeSearchPlaceholderText; set { if (_forgeSearchPlaceholderText != value) { _forgeSearchPlaceholderText = value; OnPropertyChangedWithValue(value, nameof(ForgeSearchPlaceholderText)); } } }

        [DataSourceProperty]
        public bool IsForgeEquippedOnly { get => _isForgeEquippedOnly; set { if (_isForgeEquippedOnly != value) { _isForgeEquippedOnly = value; OnPropertyChangedWithValue(value, nameof(IsForgeEquippedOnly)); } } }

        [DataSourceProperty]
        public string ForgeFilterToggleText { get => _forgeFilterToggleText; set { if (_forgeFilterToggleText != value) { _forgeFilterToggleText = value; OnPropertyChangedWithValue(value, nameof(ForgeFilterToggleText)); } } }

        [DataSourceProperty]
        public string DepositAllIngotsText { get => _depositAllIngotsText; set { if (_depositAllIngotsText != value) { _depositAllIngotsText = value; OnPropertyChangedWithValue(value, nameof(DepositAllIngotsText)); } } }

        [DataSourceProperty]
        public bool CanDepositAnyIngot { get => _canDepositAnyIngot; set { if (_canDepositAnyIngot != value) { _canDepositAnyIngot = value; OnPropertyChangedWithValue(value, nameof(CanDepositAnyIngot)); } } }

        [DataSourceProperty]
        public bool IsForgeListEmpty { get => _isForgeListEmpty; set { if (_isForgeListEmpty != value) { _isForgeListEmpty = value; OnPropertyChangedWithValue(value, nameof(IsForgeListEmpty)); } } }

        [DataSourceProperty]
        public string ForgeEmptyText { get => _forgeEmptyText; set { if (_forgeEmptyText != value) { _forgeEmptyText = value; OnPropertyChangedWithValue(value, nameof(ForgeEmptyText)); } } }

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
        public string RenameTroopText { get => _renameTroopText; set { if (_renameTroopText != value) { _renameTroopText = value; OnPropertyChangedWithValue(value, nameof(RenameTroopText)); } } }

        [DataSourceProperty]
        public string EditBannerText { get => _editBannerText; set { if (_editBannerText != value) { _editBannerText = value; OnPropertyChangedWithValue(value, nameof(EditBannerText)); } } }

        [DataSourceProperty]
        public string DoneText { get => _doneText; set { if (_doneText != value) { _doneText = value; OnPropertyChangedWithValue(value, nameof(DoneText)); } } }

        [DataSourceProperty]
        public string ConfirmText { get => _confirmText; set { if (_confirmText != value) { _confirmText = value; OnPropertyChangedWithValue(value, nameof(ConfirmText)); } } }

        [DataSourceProperty]
        public string ResetText { get => _resetText; set { if (_resetText != value) { _resetText = value; OnPropertyChangedWithValue(value, nameof(ResetText)); } } }

        [DataSourceProperty]
        public string CartSummaryText { get => _cartSummaryText; set { if (_cartSummaryText != value) { _cartSummaryText = value; OnPropertyChangedWithValue(value, nameof(CartSummaryText)); } } }

        [DataSourceProperty]
        public bool HasStagedChanges { get => _hasStagedChanges; set { if (_hasStagedChanges != value) { _hasStagedChanges = value; OnPropertyChangedWithValue(value, nameof(HasStagedChanges)); } } }

        [DataSourceProperty]
        public bool CanConfirmCart { get => _canConfirmCart; set { if (_canConfirmCart != value) { _canConfirmCart = value; OnPropertyChangedWithValue(value, nameof(CanConfirmCart)); } } }

        [DataSourceProperty]
        public bool IsCartOverBudget
        {
            get => _isCartOverBudget;
            set
            {
                if (_isCartOverBudget != value)
                {
                    _isCartOverBudget = value;
                    OnPropertyChangedWithValue(value, nameof(IsCartOverBudget));
                    OnPropertyChanged(nameof(IsCartWithinBudget));
                }
            }
        }

        [DataSourceProperty]
        public bool IsCartWithinBudget => !_isCartOverBudget;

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
        public bool IsDeliverMode
        {
            get => _isDeliverMode;
            set
            {
                if (_isDeliverMode != value)
                {
                    _isDeliverMode = value;
                    OnPropertyChangedWithValue(value, nameof(IsDeliverMode));
                    OnPropertyChanged(nameof(IsCatalogMode));
                    OnPropertyChanged(nameof(IsWeaponFilterBarVisible));
                }
            }
        }

        [DataSourceProperty]
        public bool IsCatalogMode => !_isDeliverMode;

        [DataSourceProperty]
        public bool IsWeaponFilterBarVisible => !_isDeliverMode && IsWeaponSlot(_selectedSlot);

        [DataSourceProperty]
        public string SortTierText { get => _sortTierText; set { if (_sortTierText != value) { _sortTierText = value; OnPropertyChangedWithValue(value, nameof(SortTierText)); } } }

        [DataSourceProperty]
        public string SortStatText { get => _sortStatText; set { if (_sortStatText != value) { _sortStatText = value; OnPropertyChangedWithValue(value, nameof(SortStatText)); } } }

        [DataSourceProperty]
        public string SortCostText { get => _sortCostText; set { if (_sortCostText != value) { _sortCostText = value; OnPropertyChangedWithValue(value, nameof(SortCostText)); } } }

        [DataSourceProperty]
        public string SortWeightText { get => _sortWeightText; set { if (_sortWeightText != value) { _sortWeightText = value; OnPropertyChangedWithValue(value, nameof(SortWeightText)); } } }

        [DataSourceProperty]
        public string SortNameText { get => _sortNameText; set { if (_sortNameText != value) { _sortNameText = value; OnPropertyChangedWithValue(value, nameof(SortNameText)); } } }

        [DataSourceProperty]
        public string SortDirectionText { get => _sortDirectionText; set { if (_sortDirectionText != value) { _sortDirectionText = value; OnPropertyChangedWithValue(value, nameof(SortDirectionText)); } } }

        [DataSourceProperty]
        public bool IsSortTier => _sortMode == ArmorySortMode.Tier;

        [DataSourceProperty]
        public bool IsSortStat => _sortMode == ArmorySortMode.PrimaryStat;

        [DataSourceProperty]
        public bool IsSortCost => _sortMode == ArmorySortMode.Cost;

        [DataSourceProperty]
        public bool IsSortWeight => _sortMode == ArmorySortMode.Weight;

        [DataSourceProperty]
        public bool IsSortName => _sortMode == ArmorySortMode.Name;

        [DataSourceProperty]
        public string FilterAllText { get => _filterAllText; set { if (_filterAllText != value) { _filterAllText = value; OnPropertyChangedWithValue(value, nameof(FilterAllText)); } } }

        [DataSourceProperty]
        public string Filter1HText { get => _filter1HText; set { if (_filter1HText != value) { _filter1HText = value; OnPropertyChangedWithValue(value, nameof(Filter1HText)); } } }

        [DataSourceProperty]
        public string Filter2HText { get => _filter2HText; set { if (_filter2HText != value) { _filter2HText = value; OnPropertyChangedWithValue(value, nameof(Filter2HText)); } } }

        [DataSourceProperty]
        public string FilterPolearmText { get => _filterPolearmText; set { if (_filterPolearmText != value) { _filterPolearmText = value; OnPropertyChangedWithValue(value, nameof(FilterPolearmText)); } } }

        [DataSourceProperty]
        public string FilterRangedText { get => _filterRangedText; set { if (_filterRangedText != value) { _filterRangedText = value; OnPropertyChangedWithValue(value, nameof(FilterRangedText)); } } }

        [DataSourceProperty]
        public string FilterThrownText { get => _filterThrownText; set { if (_filterThrownText != value) { _filterThrownText = value; OnPropertyChangedWithValue(value, nameof(FilterThrownText)); } } }

        [DataSourceProperty]
        public string FilterAmmoText { get => _filterAmmoText; set { if (_filterAmmoText != value) { _filterAmmoText = value; OnPropertyChangedWithValue(value, nameof(FilterAmmoText)); } } }

        [DataSourceProperty]
        public string FilterShieldText { get => _filterShieldText; set { if (_filterShieldText != value) { _filterShieldText = value; OnPropertyChangedWithValue(value, nameof(FilterShieldText)); } } }

        [DataSourceProperty]
        public bool IsFilterAll => _weaponFilter == ArmoryWeaponFilter.All;

        [DataSourceProperty]
        public bool IsFilter1H => _weaponFilter == ArmoryWeaponFilter.OneHanded;

        [DataSourceProperty]
        public bool IsFilter2H => _weaponFilter == ArmoryWeaponFilter.TwoHanded;

        [DataSourceProperty]
        public bool IsFilterPolearm => _weaponFilter == ArmoryWeaponFilter.Polearm;

        [DataSourceProperty]
        public bool IsFilterRanged => _weaponFilter == ArmoryWeaponFilter.Ranged;

        [DataSourceProperty]
        public bool IsFilterThrown => _weaponFilter == ArmoryWeaponFilter.Thrown;

        [DataSourceProperty]
        public bool IsFilterAmmo => _weaponFilter == ArmoryWeaponFilter.Ammo;

        [DataSourceProperty]
        public bool IsFilterShield => _weaponFilter == ArmoryWeaponFilter.Shield;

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

        public CustomOrderArmoryVM(
            KnighthoodOrderCampaignBehavior behavior,
            CustomOrderData data,
            Action onClose,
            Dictionary<(CustomOrderTroopRole Role, EquipmentIndex Slot), CustomOrderStagedChange>? preservedCart = null)
        {
            _behavior = behavior;
            _data = data;
            _onClose = onClose;
            _stagedChanges = preservedCart != null
                ? new Dictionary<(CustomOrderTroopRole, EquipmentIndex), CustomOrderStagedChange>(preservedCart)
                : new Dictionary<(CustomOrderTroopRole, EquipmentIndex), CustomOrderStagedChange>();
            RefreshAll();
        }

        public void RefreshAll()
        {
            MBInformationManager.HideInformations();

            TitleText = BkoText.S("bko_cko_armory_title", "{ORDER_NAME} — Armory & Doctrine", ("ORDER_NAME", _data.OrderName));

            int squireDraftCount = _stagedChanges.Keys.Count(k => k.Role == CustomOrderTroopRole.Squire);
            int knightDraftCount = _stagedChanges.Keys.Count(k => k.Role == CustomOrderTroopRole.Knight);
            SquireTabText = squireDraftCount > 0 ? $"{_data.SquireProfile.Name} ({squireDraftCount})" : _data.SquireProfile.Name;
            KnightTabText = knightDraftCount > 0 ? $"{_data.KnightProfile.Name} ({knightDraftCount})" : _data.KnightProfile.Name;

            IsKnightSelected = _selectedRole == CustomOrderTroopRole.Knight;
            OnPropertyChanged(nameof(IsSquireSelected));

            RenameTroopText = BkoText.S("bko_cko_btn_rename_troop", "Rename Troop");
            EditBannerText = BkoText.S("bko_cko_btn_edit_banner", "Edit Banner");
            ResetText = BkoText.S("bko_cko_btn_reset", "Reset");
            SearchPlaceholderText = BkoText.S("bko_cko_search_placeholder", "Search items...");

            var profile = GetProfile(_selectedRole);
            int troopTier = CustomOrderRuntimeService.GetTroopTierForLevel(profile.Level);
            bool roleHasPreview = _stagedChanges.Keys.Any(k => k.Role == _selectedRole);
            TroopNameText = roleHasPreview
                ? BkoText.S("bko_cko_troop_preview_header", "{NAME} (Lv {LV} · T{TIER}) · Preview", ("NAME", profile.Name), ("LV", profile.Level), ("TIER", troopTier))
                : $"{profile.Name} (Lv {profile.Level} · T{troopTier})";

            ModeButtonText = _isDeliverMode
                ? BkoText.S("bko_cko_btn_show_catalog", "Back to Unlocked Catalog")
                : BkoText.S("bko_cko_btn_deliver_proto", "Deliver Prototypes from Inventory");

            ArmoryTabText = BkoText.S("bko_cko_tab_armory", "Armory");
            TrainingTabText = BkoText.S("bko_cko_tab_training", "Training");
            ForgeTabText = BkoText.S("bko_cko_tab_forge", "Forge");

            RefreshSortAndFilterLabels();
            RefreshSlots();
            RefreshItemLists();
            RefreshPreview();
            RefreshPendingSummary();
            RefreshCartBar();
            RefreshTrainingTab();
            RefreshForgeTab();
        }

        private CustomOrderTroopProfile GetProfile(CustomOrderTroopRole role)
            => role == CustomOrderTroopRole.Knight ? _data.KnightProfile : _data.SquireProfile;

        private ItemObject? GetEquippedItem(CustomOrderTroopRole role, EquipmentIndex slot)
        {
            var profile = GetProfile(role);
            if (profile.EquipmentSlots.TryGetValue((int)slot, out string? itemId) && !string.IsNullOrWhiteSpace(itemId))
            {
                return CustomOrderRuntimeService.ResolveCatalogItem(_data, itemId);
            }
            return null;
        }

        private ItemObject? GetEffectiveSlotItem(CustomOrderTroopRole role, EquipmentIndex slot)
        {
            if (_stagedChanges.TryGetValue((role, slot), out var staged))
            {
                return staged.TargetItem;
            }
            return GetEquippedItem(role, slot);
        }

        private Equipment BuildPreviewEquipment(CustomOrderTroopRole role, CharacterObject troop)
        {
            Equipment eq = troop.FirstBattleEquipment != null
                ? troop.FirstBattleEquipment.Clone()
                : new Equipment(Equipment.EquipmentType.Battle);

            foreach (var kvp in _stagedChanges)
            {
                if (kvp.Key.Role != role) continue;
                eq[kvp.Key.Slot] = kvp.Value.TargetItem != null
                    ? CustomOrderForgeService.CreateModifiedEquipmentElement(_data, kvp.Value.TargetItem)
                    : EquipmentElement.Invalid;
            }
            return eq;
        }

        private static FormationClass ComputeFormationFromEquipment(Equipment equipment)
        {
            bool hasMount = !equipment[EquipmentIndex.ArmorItemEndSlot].IsEmpty &&
                            (equipment[EquipmentIndex.ArmorItemEndSlot].Item?.HasHorseComponent ?? false);
            bool hasRanged = false;
            for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumAllWeaponSlots; slot++)
            {
                var item = equipment[slot].Item;
                if (item != null && (item.ItemType == ItemObject.ItemTypeEnum.Bow ||
                                     item.ItemType == ItemObject.ItemTypeEnum.Crossbow ||
                                     item.ItemType == ItemObject.ItemTypeEnum.Sling))
                {
                    hasRanged = true;
                    break;
                }
            }
            return hasMount
                ? (hasRanged ? FormationClass.HorseArcher : FormationClass.Cavalry)
                : (hasRanged ? FormationClass.Ranged : FormationClass.Infantry);
        }

        private void RefreshPreview()
        {
            string troopId = _selectedRole == CustomOrderTroopRole.Knight
                ? CustomOrderConstants.KnightTroopId
                : CustomOrderConstants.SquireTroopId;
            CharacterObject? troop = MBObjectManager.Instance?.GetObject<CharacterObject>(troopId);
            if (troop == null) return;

            Equipment previewEq = BuildPreviewEquipment(_selectedRole, troop);

            _troopPreview?.OnFinalize();
            var preview = new CharacterViewModel(CharacterViewModel.StanceTypes.None);
            preview.FillFrom(troop, -1, _data.BannerCode);
            preview.SetEquipment(previewEq);

            var order = KnighthoodOrderManager.Instance.GetOrderById(CustomOrderConstants.OrderId);
            if (order != null && OrderBannerService.TryGetBattleVisualIdentity(order, out uint c1, out uint c2, out _, out _))
            {
                preview.ArmorColor1 = c1;
                preview.ArmorColor2 = c2;
            }
            TroopPreview = preview;

            FormationClass formation = ComputeFormationFromEquipment(previewEq);
            FormationText = BkoText.S("bko_cko_formation_stat", "Formation: {FORMATION}", ("FORMATION", formation.ToString()));
            ArmorSummaryText = BkoText.S("bko_cko_armor_stat", "Armor H/B/A/L: {H}/{B}/{A}/{L}",
                ("H", (int)previewEq.GetHeadArmorSum()),
                ("B", (int)previewEq.GetHumanBodyArmorSum()),
                ("A", (int)previewEq.GetArmArmorSum()),
                ("L", (int)previewEq.GetLegArmorSum()));
            float totalW = previewEq.GetTotalWeightOfArmor(true) + previewEq.GetTotalWeightOfWeapons();
            int catalogCount = _totalAvailableCatalogCount > 0 ? _totalAvailableCatalogCount : _data.Catalog.Count;
            WeightText = BkoText.S("bko_cko_weight_stat", "Weight: {W} · Catalog: {C} items",
                ("W", $"{totalW:0.0}"), ("C", catalogCount));
        }

        private static void FinalizeAndClear<T>(MBBindingList<T> list) where T : ViewModel
        {
            foreach (var vm in list) vm?.OnFinalize();
            list.Clear();
        }

        public override void OnFinalize()
        {
            MBInformationManager.HideInformations();
            _troopPreview?.OnFinalize();
            FinalizeAndClear(Slots);
            FinalizeAndClear(CatalogItems);
            FinalizeAndClear(DeliverItems);
            FinalizeAndClear(TrainingSkills);
            FinalizeAndClear(EligibleInstructors);
            FinalizeAndClear(IngotRows);
            FinalizeAndClear(ForgeItems);
            base.OnFinalize();
        }

        private void RefreshSlots()
        {
            FinalizeAndClear(Slots);
            var profile = GetProfile(_selectedRole);

            foreach (var slot in EditableSlots)
            {
                ItemObject? equippedItem = GetEquippedItem(_selectedRole, slot);
                var pending = _data.PendingReequips.FirstOrDefault(p => p.Role == _selectedRole && p.EquipmentSlotIndex == (int)slot);
                bool hasStaged = _stagedChanges.TryGetValue((_selectedRole, slot), out var staged);

                ItemObject? displayItem = hasStaged ? staged!.TargetItem : equippedItem;

                string pendingStr = string.Empty;
                if (pending != null)
                {
                    var pItem = CustomOrderRuntimeService.ResolveCatalogItem(_data, pending.TargetItemId);
                    int remDays = Math.Max(1, (int)Math.Ceiling(pending.CompletionTime.RemainingDaysFromNow));
                    pendingStr = $"-> {pItem?.Name?.ToString() ?? pending.TargetItemId} ({remDays}d)";
                }

                string stagedStr = string.Empty;
                if (hasStaged)
                {
                    stagedStr = staged!.TargetItem != null
                        ? BkoText.S("bko_cko_slot_staged_equip", "Staged: {COST}g · {DAYS}d", ("COST", staged.GoldCost), ("DAYS", staged.Days))
                        : BkoText.S("bko_cko_slot_staged_clear", "Staged: Clear slot (0g)");
                }

                bool canClear = hasStaged || equippedItem != null || pending != null;

                EquipmentIndex capturedSlot = slot;
                ItemObject? capturedDisplay = displayItem;
                ItemObject? capturedEquipped = equippedItem;
                CustomOrderStagedChange? capturedStaged = staged;

                Func<List<TooltipProperty>>? tooltipBuilder = capturedDisplay != null
                    ? () => CustomOrderItemTooltipBuilder.BuildItemTooltip(
                        CustomOrderForgeService.CreateModifiedEquipmentElement(_data, capturedDisplay),
                        capturedStaged != null && capturedEquipped != null && capturedEquipped != capturedDisplay
                            ? CustomOrderForgeService.CreateModifiedEquipmentElement(_data, capturedEquipped)
                            : (EquipmentElement?)null,
                        profile,
                        capturedStaged != null && capturedStaged.TargetItem != null ? capturedStaged.GoldCost : (int?)null,
                        capturedStaged != null && capturedStaged.TargetItem != null ? capturedStaged.Days : (int?)null,
                        capturedStaged != null && capturedStaged.OverwritesPending
                            ? BkoText.S("bko_cko_warn_overwrite_pending", "Replaces active paid commission on this slot (no refund).")
                            : null,
                        isBlocked: false,
                        isStaged: capturedStaged != null)
                    : null;

                string? displayItemName = capturedDisplay != null
                    ? FormatItemDisplayName(_data, capturedDisplay)
                    : null;

                Slots.Add(new CustomOrderSlotVM(
                    capturedSlot,
                    GetSlotDisplayName(capturedSlot),
                    capturedDisplay,
                    _data.BannerCode,
                    pendingStr,
                    stagedStr,
                    canClear,
                    capturedSlot == _selectedSlot,
                    OnSlotSelected,
                    OnSlotCleared,
                    tooltipBuilder,
                    displayItemName));
            }
        }

        private void RefreshItemLists()
        {
            MBInformationManager.HideInformations();
            FinalizeAndClear(CatalogItems);
            FinalizeAndClear(DeliverItems);

            string query = _searchQuery.Trim();
            int maxChapterTier = CustomOrderCatalogService.GetMaxChapterTier(_behavior.Chapters);
            var profile = GetProfile(_selectedRole);

            if (_isDeliverMode)
            {
                ItemRoster? roster = PartyBase.MainParty?.ItemRoster;
                if (roster != null)
                {
                    ItemObject? selectedSlotItem = GetEffectiveSlotItem(_selectedRole, _selectedSlot);
                    var rawDeliver = new List<(EquipmentElement Element, int Amount)>();
                    for (int i = 0; i < roster.Count; i++)
                    {
                        var elem = roster.GetElementCopyAtIndex(i);
                        if (elem.Amount <= 0 || elem.EquipmentElement.Item == null) continue;
                        if (!CustomOrderCatalogService.CanDeliverAsPrototype(elem.EquipmentElement, _data, out _)) continue;

                        string name = elem.EquipmentElement.Item.Name?.ToString() ?? string.Empty;
                        if (!string.IsNullOrEmpty(query) && name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;

                        rawDeliver.Add((elem.EquipmentElement, elem.Amount));
                    }

                    foreach (var entry in SortDeliverItems(rawDeliver))
                    {
                        EquipmentElement capturedElem = entry.Element;
                        bool compatibleWithSelectedSlot = CustomOrderCatalogService.IsItemCompatibleWithSlot(capturedElem.Item, _selectedSlot);
                        EquipmentElement? compareTarget = compatibleWithSelectedSlot && selectedSlotItem != null
                            ? CustomOrderForgeService.CreateModifiedEquipmentElement(_data, selectedSlotItem)
                            : (EquipmentElement?)null;

                        Func<List<TooltipProperty>> tooltipBuilder = () => CustomOrderItemTooltipBuilder.BuildItemTooltip(
                            capturedElem,
                            compareTarget,
                            profile,
                            extraNote: BkoText.S("bko_cko_tt_deliver_note", "Consumes 1 copy from party inventory to permanently unlock this item in the order catalog."));

                        DeliverItems.Add(new CustomOrderDeliverItemVM(capturedElem, _data.BannerCode, entry.Amount, OnDeliverItem, tooltipBuilder));
                    }
                }
                IsListEmpty = DeliverItems.Count == 0;
                EmptyListText = IsListEmpty
                    ? BkoText.S("bko_cko_empty_deliver", "No eligible prototypes in party inventory.")
                    : string.Empty;
                return;
            }

            ItemObject? equippedItem = GetEquippedItem(_selectedRole, _selectedSlot);
            bool hasStagedOnSlot = _stagedChanges.TryGetValue((_selectedRole, _selectedSlot), out var stagedOnSlot);
            ItemObject? effectiveSlotItem = hasStagedOnSlot ? stagedOnSlot!.TargetItem : equippedItem;

            var allAvailable = CustomOrderCatalogService.GetAvailableCatalogItems(_data);
            _totalAvailableCatalogCount = allAvailable.Count;

            var matching = new List<(ItemObject Item, CustomOrderCatalogEntry? Entry, bool IsCulturalBase, int Cost)>();
            foreach (var row in allAvailable)
            {
                var item = row.Item;
                if (item == null) continue;
                if (!CustomOrderCatalogService.IsItemCompatibleWithSlot(item, _selectedSlot)) continue;
                if (IsWeaponSlot(_selectedSlot) && !MatchesWeaponFilter(item, _weaponFilter)) continue;

                string itemName = item.Name?.ToString() ?? string.Empty;
                if (!string.IsNullOrEmpty(query) && itemName.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;

                int cost = CustomOrderCatalogService.CalculateReequipGoldCost(item, _selectedRole);
                matching.Add((item, row.Entry, row.IsCulturalBase, cost));
            }

            foreach (var row in SortCatalogItems(matching))
            {
                var item = row.Item;
                bool canEquip = CustomOrderCatalogService.CanEquipInSlot(item, _selectedSlot, maxChapterTier, profile, out string msg, out bool hardBlock);
                bool isEquipped = equippedItem != null && string.Equals(equippedItem.StringId, item.StringId, StringComparison.OrdinalIgnoreCase);
                bool isStaged = hasStagedOnSlot && stagedOnSlot!.TargetItem == item;
                int cost = row.Cost;
                int days = CustomOrderCatalogService.CalculateReequipDays(item, _selectedRole);

                // Allow clicking: any valid unequipped item, the currently staged item (toggle off), or the equipped item if a different change is staged (reverts slot draft)
                bool clickable = canEquip && !hardBlock && (!isEquipped || hasStagedOnSlot);

                ItemObject capturedItem = item;
                bool capturedBlocked = !canEquip || hardBlock;
                bool capturedStaged = isStaged;
                string capturedMsg = msg;
                int capturedCost = cost;
                int capturedDays = days;

                // Compare against the effective item in the selected slot; if hovering the staged item itself, compare against the originally equipped item
                ItemObject? compareItem = capturedStaged ? equippedItem : effectiveSlotItem;
                EquipmentElement? compareEl = compareItem != null && compareItem != capturedItem
                    ? CustomOrderForgeService.CreateModifiedEquipmentElement(_data, compareItem)
                    : (EquipmentElement?)null;

                Func<List<TooltipProperty>> tooltipBuilder = () => CustomOrderItemTooltipBuilder.BuildItemTooltip(
                    CustomOrderForgeService.CreateModifiedEquipmentElement(_data, capturedItem),
                    compareEl,
                    profile,
                    isEquipped && !hasStagedOnSlot ? (int?)null : capturedCost,
                    isEquipped && !hasStagedOnSlot ? (int?)null : capturedDays,
                    capturedMsg,
                    capturedBlocked,
                    capturedStaged);

                CatalogItems.Add(new CustomOrderCatalogItemVM(
                    capturedItem,
                    _data.BannerCode,
                    row.Entry,
                    row.IsCulturalBase,
                    clickable,
                    isEquipped && !hasStagedOnSlot,
                    isStaged,
                    capturedMsg,
                    capturedCost,
                    capturedDays,
                    OnStageCatalogItem,
                    tooltipBuilder));
            }

            IsListEmpty = CatalogItems.Count == 0;
            EmptyListText = IsListEmpty
                ? BkoText.S("bko_cko_empty_catalog", "No unlocked items match this slot and filter.")
                : string.Empty;
        }

        private void RefreshSortAndFilterLabels()
        {
            SortTierText = BkoText.S("bko_cko_sort_tier", "Tier");
            SortCostText = BkoText.S("bko_cko_sort_cost", "Cost");
            SortWeightText = BkoText.S("bko_cko_sort_weight", "Weight");
            SortNameText = BkoText.S("bko_cko_sort_name", "Name");
            SortDirectionText = _sortDescending
                ? BkoText.S("bko_cko_sort_desc", "Desc")
                : BkoText.S("bko_cko_sort_asc", "Asc");

            if (_isDeliverMode)
            {
                SortStatText = BkoText.S("bko_cko_sort_stat", "Stat");
            }
            else if (_selectedSlot == EquipmentIndex.ArmorItemEndSlot)
            {
                SortStatText = BkoText.S("bko_cko_sort_speed", "Speed");
            }
            else if (IsWeaponSlot(_selectedSlot))
            {
                SortStatText = BkoText.S("bko_cko_sort_power", "Power");
            }
            else
            {
                SortStatText = BkoText.S("bko_cko_sort_armor", "Armor");
            }

            FilterAllText = BkoText.S("bko_cko_wf_all", "All");
            Filter1HText = BkoText.S("bko_cko_wf_1h", "1H");
            Filter2HText = BkoText.S("bko_cko_wf_2h", "2H");
            FilterPolearmText = BkoText.S("bko_cko_wf_polearm", "Pole");
            FilterRangedText = BkoText.S("bko_cko_wf_ranged", "Bow");
            FilterThrownText = BkoText.S("bko_cko_wf_thrown", "Throw");
            FilterAmmoText = BkoText.S("bko_cko_wf_ammo", "Ammo");
            FilterShieldText = BkoText.S("bko_cko_wf_shield", "Shield");

            OnPropertyChanged(nameof(IsWeaponFilterBarVisible));
            NotifySortStateChanged();
            NotifyWeaponFilterStateChanged();
        }

        private void NotifySortStateChanged()
        {
            OnPropertyChanged(nameof(IsSortTier));
            OnPropertyChanged(nameof(IsSortStat));
            OnPropertyChanged(nameof(IsSortCost));
            OnPropertyChanged(nameof(IsSortWeight));
            OnPropertyChanged(nameof(IsSortName));
        }

        private void NotifyWeaponFilterStateChanged()
        {
            OnPropertyChanged(nameof(IsFilterAll));
            OnPropertyChanged(nameof(IsFilter1H));
            OnPropertyChanged(nameof(IsFilter2H));
            OnPropertyChanged(nameof(IsFilterPolearm));
            OnPropertyChanged(nameof(IsFilterRanged));
            OnPropertyChanged(nameof(IsFilterThrown));
            OnPropertyChanged(nameof(IsFilterAmmo));
            OnPropertyChanged(nameof(IsFilterShield));
        }

        private static bool IsWeaponSlot(EquipmentIndex slot) => slot is EquipmentIndex.WeaponItemBeginSlot
            or EquipmentIndex.Weapon1
            or EquipmentIndex.Weapon2
            or EquipmentIndex.Weapon3;

        private static bool MatchesWeaponFilter(ItemObject item, ArmoryWeaponFilter filter) => filter switch
        {
            ArmoryWeaponFilter.All => true,
            ArmoryWeaponFilter.OneHanded => item.ItemType == ItemObject.ItemTypeEnum.OneHandedWeapon,
            ArmoryWeaponFilter.TwoHanded => item.ItemType == ItemObject.ItemTypeEnum.TwoHandedWeapon,
            ArmoryWeaponFilter.Polearm => item.ItemType == ItemObject.ItemTypeEnum.Polearm,
            ArmoryWeaponFilter.Ranged => item.ItemType is ItemObject.ItemTypeEnum.Bow or ItemObject.ItemTypeEnum.Crossbow or ItemObject.ItemTypeEnum.Sling,
            ArmoryWeaponFilter.Thrown => item.ItemType == ItemObject.ItemTypeEnum.Thrown,
            ArmoryWeaponFilter.Ammo => item.ItemType is ItemObject.ItemTypeEnum.Arrows or ItemObject.ItemTypeEnum.Bolts or ItemObject.ItemTypeEnum.SlingStones,
            ArmoryWeaponFilter.Shield => item.ItemType == ItemObject.ItemTypeEnum.Shield,
            _ => true
        };

        private static string FormatItemDisplayName(CustomOrderData data, ItemObject item)
        {
            EquipmentElement elem = CustomOrderForgeService.CreateModifiedEquipmentElement(data, item);
            int qTier = CustomOrderForgeService.GetItemQualityTier(data, item.StringId);
            if (item.IsCraftedByPlayer && qTier > 0)
            {
                return $"[{CustomOrderForgeService.GetQualityLabel(qTier)}] {item.Name}";
            }
            return elem.GetModifiedItemName().ToString();
        }

        private static float GetItemPrimaryStat(EquipmentElement elem)
        {
            ItemObject? item = elem.Item;
            if (item == null) return 0f;
            if (item.HasArmorComponent && item.ArmorComponent != null)
            {
                if (item.ItemType == ItemObject.ItemTypeEnum.HorseHarness)
                    return elem.GetModifiedMountBodyArmor();
                return elem.GetModifiedHeadArmor() + elem.GetModifiedBodyArmor() + elem.GetModifiedArmArmor() + elem.GetModifiedLegArmor();
            }
            if (item.HasHorseComponent && item.HorseComponent != null)
            {
                return elem.GetModifiedMountSpeed(in EquipmentElement.Invalid) + elem.GetModifiedMountCharge(in EquipmentElement.Invalid) * 0.01f;
            }
            if (item.WeaponComponent != null && item.PrimaryWeapon != null)
            {
                if (item.ItemType == ItemObject.ItemTypeEnum.Shield) return elem.GetModifiedMaximumHitPointsForUsage(0);
                if (item.ItemType == ItemObject.ItemTypeEnum.Thrown) return elem.GetModifiedMissileDamageForUsage(0);
                if (item.ItemType is ItemObject.ItemTypeEnum.Bow or ItemObject.ItemTypeEnum.Crossbow or ItemObject.ItemTypeEnum.Sling or ItemObject.ItemTypeEnum.Arrows or ItemObject.ItemTypeEnum.Bolts)
                    return elem.GetModifiedThrustDamageForUsage(0);
                return Math.Max(elem.GetModifiedSwingDamageForUsage(0), elem.GetModifiedThrustDamageForUsage(0));
            }
            return 0f;
        }

        private float GetCatalogPrimaryStat(ItemObject item)
            => GetItemPrimaryStat(CustomOrderForgeService.CreateModifiedEquipmentElement(_data, item));

        private IEnumerable<(ItemObject Item, CustomOrderCatalogEntry? Entry, bool IsCulturalBase, int Cost)> SortCatalogItems(
            List<(ItemObject Item, CustomOrderCatalogEntry? Entry, bool IsCulturalBase, int Cost)> items)
        {
            IOrderedEnumerable<(ItemObject Item, CustomOrderCatalogEntry? Entry, bool IsCulturalBase, int Cost)> ordered = _sortMode switch
            {
                ArmorySortMode.PrimaryStat => _sortDescending
                    ? items.OrderByDescending(x => GetCatalogPrimaryStat(x.Item)).ThenByDescending(x => (int)x.Item.Tier)
                    : items.OrderBy(x => GetCatalogPrimaryStat(x.Item)).ThenBy(x => (int)x.Item.Tier),
                ArmorySortMode.Cost => _sortDescending
                    ? items.OrderByDescending(x => x.Cost).ThenByDescending(x => (int)x.Item.Tier)
                    : items.OrderBy(x => x.Cost).ThenBy(x => (int)x.Item.Tier),
                ArmorySortMode.Weight => _sortDescending
                    ? items.OrderByDescending(x => x.Item.Weight).ThenByDescending(x => (int)x.Item.Tier)
                    : items.OrderBy(x => x.Item.Weight).ThenByDescending(x => (int)x.Item.Tier),
                ArmorySortMode.Name => _sortDescending
                    ? items.OrderByDescending(x => x.Item.Name?.ToString() ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                    : items.OrderBy(x => x.Item.Name?.ToString() ?? string.Empty, StringComparer.OrdinalIgnoreCase),
                _ => _sortDescending
                    ? items.OrderByDescending(x => (int)x.Item.Tier).ThenByDescending(x => GetCatalogPrimaryStat(x.Item))
                    : items.OrderBy(x => (int)x.Item.Tier).ThenBy(x => GetCatalogPrimaryStat(x.Item))
            };
            return ordered.ThenBy(x => x.Item.Name?.ToString() ?? string.Empty, StringComparer.OrdinalIgnoreCase);
        }

        private IEnumerable<(EquipmentElement Element, int Amount)> SortDeliverItems(
            List<(EquipmentElement Element, int Amount)> items)
        {
            IOrderedEnumerable<(EquipmentElement Element, int Amount)> ordered = _sortMode switch
            {
                ArmorySortMode.PrimaryStat => _sortDescending
                    ? items.OrderByDescending(x => GetItemPrimaryStat(x.Element)).ThenByDescending(x => (int)x.Element.Item.Tier)
                    : items.OrderBy(x => GetItemPrimaryStat(x.Element)).ThenBy(x => (int)x.Element.Item.Tier),
                ArmorySortMode.Cost => _sortDescending
                    ? items.OrderByDescending(x => x.Element.Item.Value).ThenByDescending(x => (int)x.Element.Item.Tier)
                    : items.OrderBy(x => x.Element.Item.Value).ThenBy(x => (int)x.Element.Item.Tier),
                ArmorySortMode.Weight => _sortDescending
                    ? items.OrderByDescending(x => x.Element.GetEquipmentElementWeight())
                    : items.OrderBy(x => x.Element.GetEquipmentElementWeight()),
                ArmorySortMode.Name => _sortDescending
                    ? items.OrderByDescending(x => x.Element.Item.Name?.ToString() ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                    : items.OrderBy(x => x.Element.Item.Name?.ToString() ?? string.Empty, StringComparer.OrdinalIgnoreCase),
                _ => _sortDescending
                    ? items.OrderByDescending(x => (int)x.Element.Item.Tier).ThenByDescending(x => GetItemPrimaryStat(x.Element))
                    : items.OrderBy(x => (int)x.Element.Item.Tier).ThenBy(x => GetItemPrimaryStat(x.Element))
            };
            return ordered.ThenBy(x => x.Element.Item.Name?.ToString() ?? string.Empty, StringComparer.OrdinalIgnoreCase);
        }

        private void SelectSortMode(ArmorySortMode mode, bool defaultDescending)
        {
            if (_sortMode == mode)
            {
                _sortDescending = !_sortDescending;
            }
            else
            {
                _sortMode = mode;
                _sortDescending = defaultDescending;
            }
            RefreshSortAndFilterLabels();
            RefreshItemLists();
        }

        public void ExecuteSortTier() => SelectSortMode(ArmorySortMode.Tier, defaultDescending: true);
        public void ExecuteSortStat() => SelectSortMode(ArmorySortMode.PrimaryStat, defaultDescending: true);
        public void ExecuteSortCost() => SelectSortMode(ArmorySortMode.Cost, defaultDescending: true);
        public void ExecuteSortWeight() => SelectSortMode(ArmorySortMode.Weight, defaultDescending: false);
        public void ExecuteSortName() => SelectSortMode(ArmorySortMode.Name, defaultDescending: false);

        public void ExecuteToggleSortDirection()
        {
            _sortDescending = !_sortDescending;
            RefreshSortAndFilterLabels();
            RefreshItemLists();
        }

        private void SelectWeaponFilter(ArmoryWeaponFilter filter)
        {
            if (_weaponFilter == filter) return;
            _weaponFilter = filter;
            NotifyWeaponFilterStateChanged();
            RefreshItemLists();
        }

        public void ExecuteFilterAll() => SelectWeaponFilter(ArmoryWeaponFilter.All);
        public void ExecuteFilter1H() => SelectWeaponFilter(ArmoryWeaponFilter.OneHanded);
        public void ExecuteFilter2H() => SelectWeaponFilter(ArmoryWeaponFilter.TwoHanded);
        public void ExecuteFilterPolearm() => SelectWeaponFilter(ArmoryWeaponFilter.Polearm);
        public void ExecuteFilterRanged() => SelectWeaponFilter(ArmoryWeaponFilter.Ranged);
        public void ExecuteFilterThrown() => SelectWeaponFilter(ArmoryWeaponFilter.Thrown);
        public void ExecuteFilterAmmo() => SelectWeaponFilter(ArmoryWeaponFilter.Ammo);
        public void ExecuteFilterShield() => SelectWeaponFilter(ArmoryWeaponFilter.Shield);

        private void RefreshPendingSummary()
        {
            var lines = new List<string>();

            if (_stagedChanges.Count > 0)
            {
                foreach (var staged in _stagedChanges.Values)
                {
                    string roleName = GetProfile(staged.Role).Name;
                    string slotName = GetSlotDisplayName(staged.Slot);
                    string actionStr = staged.TargetItem != null
                        ? $"{staged.TargetItem.Name} ({staged.GoldCost:N0}g · {staged.Days}d)"
                        : BkoText.S("bko_cko_cart_line_clear", "Clear slot (0g)");
                    lines.Add($"[Draft] {roleName} · {slotName}: {actionStr}");
                }
            }

            foreach (var p in _data.PendingReequips)
            {
                var pItem = CustomOrderRuntimeService.ResolveCatalogItem(_data, p.TargetItemId);
                int remDays = Math.Max(1, (int)Math.Ceiling(p.CompletionTime.RemainingDaysFromNow));
                string roleName = GetProfile(p.Role).Name;
                lines.Add($"• {roleName}: {pItem?.Name?.ToString() ?? p.TargetItemId} ({remDays}d)");
            }

            if (lines.Count == 0)
            {
                var profile = GetProfile(_selectedRole);
                int maxChapterTier = CustomOrderCatalogService.GetMaxChapterTier(_behavior.Chapters);
                int chMaxGear = Math.Min(6, CustomOrderCatalogService.GetMaxAllowedItemTierForChapter(maxChapterTier));
                int trMaxGear = Math.Min(6, CustomOrderCatalogService.GetMaxAllowedItemTierForTroop(profile));
                int effMaxGear = Math.Min(chMaxGear, trMaxGear);
                PendingSummaryText = BkoText.S("bko_cko_no_pending_v2",
                    "No active re-equipment commissions. Max gear for {TROOP}: T{MAX_T} (Chapter T{CH_T}, Troop T{TR_T}).",
                    ("TROOP", profile.Name), ("MAX_T", effMaxGear), ("CH_T", chMaxGear), ("TR_T", trMaxGear));
                return;
            }

            PendingSummaryText = string.Join("\n", lines);
        }

        private void RefreshCartBar()
        {
            int count = _stagedChanges.Count;
            int totalGold = _stagedChanges.Values.Sum(s => s.GoldCost);
            int playerGold = Hero.MainHero?.Gold ?? 0;

            HasStagedChanges = count > 0;
            IsCartOverBudget = totalGold > playerGold;
            CanConfirmCart = count > 0 && !IsCartOverBudget;

            if (count == 0)
            {
                CartSummaryText = BkoText.S("bko_cko_cart_recap_empty", "Gold: {GOLD}g · Click items to preview", ("GOLD", $"{playerGold:N0}"));
                ConfirmText = BkoText.S("bko_cko_btn_confirm", "Confirm");
                DoneText = BkoText.S("bko_cko_btn_done", "Done");
            }
            else
            {
                CartSummaryText = BkoText.S("bko_cko_cart_recap_active", "{COUNT} change(s) · Total: {TOTAL}g  |  Gold: {GOLD}g",
                    ("COUNT", count), ("TOTAL", $"{totalGold:N0}"), ("GOLD", $"{playerGold:N0}"));
                ConfirmText = totalGold > 0
                    ? BkoText.S("bko_cko_btn_confirm_cost", "Confirm ({COST}g)", ("COST", $"{totalGold:N0}"))
                    : BkoText.S("bko_cko_btn_confirm", "Confirm");
                DoneText = BkoText.S("bko_cko_btn_cancel", "Cancel");
            }
        }

        private void OnSlotSelected(CustomOrderSlotVM slotVm)
        {
            _selectedSlot = slotVm.SlotIndex;
            RefreshSortAndFilterLabels();
            RefreshSlots();
            RefreshItemLists();
        }

        private void OnSlotCleared(CustomOrderSlotVM slotVm)
        {
            var key = (_selectedRole, slotVm.SlotIndex);
            if (_stagedChanges.Remove(key))
            {
                StatusMessage = BkoText.S("bko_cko_staged_reverted", "Reverted staged change on {SLOT}.", ("SLOT", slotVm.SlotLabel));
                RefreshAll();
                return;
            }

            ItemObject? equipped = GetEquippedItem(_selectedRole, slotVm.SlotIndex);
            bool hasPending = _data.PendingReequips.Any(p => p.Role == _selectedRole && p.EquipmentSlotIndex == (int)slotVm.SlotIndex);
            if (equipped == null && !hasPending) return;

            _stagedChanges[key] = new CustomOrderStagedChange
            {
                Role = _selectedRole,
                Slot = slotVm.SlotIndex,
                TargetItem = null,
                GoldCost = 0,
                Days = 0,
                OverwritesPending = hasPending
            };

            StatusMessage = BkoText.S("bko_cko_staged_clear_msg", "Staged removal for {SLOT} (0g, applied on Confirm).", ("SLOT", slotVm.SlotLabel));
            RefreshAll();
        }

        private void OnStageCatalogItem(CustomOrderCatalogItemVM itemVm)
        {
            var key = (_selectedRole, _selectedSlot);
            ItemObject? equipped = GetEquippedItem(_selectedRole, _selectedSlot);
            bool hasPending = _data.PendingReequips.Any(p => p.Role == _selectedRole && p.EquipmentSlotIndex == (int)_selectedSlot);

            // Clicking the already-staged item toggles it back off
            if (_stagedChanges.TryGetValue(key, out var existing) && existing.TargetItem == itemVm.Item)
            {
                _stagedChanges.Remove(key);
                StatusMessage = BkoText.S("bko_cko_staged_reverted", "Reverted staged change on {SLOT}.", ("SLOT", GetSlotDisplayName(_selectedSlot)));
                RefreshAll();
                return;
            }

            // Clicking the already-equipped item while another draft is staged reverts the slot draft
            if (equipped != null && string.Equals(equipped.StringId, itemVm.Item.StringId, StringComparison.OrdinalIgnoreCase) && !hasPending)
            {
                _stagedChanges.Remove(key);
                StatusMessage = BkoText.S("bko_cko_staged_reverted", "Reverted staged change on {SLOT}.", ("SLOT", GetSlotDisplayName(_selectedSlot)));
                RefreshAll();
                return;
            }

            int maxChapterTier = CustomOrderCatalogService.GetMaxChapterTier(_behavior.Chapters);
            var profile = GetProfile(_selectedRole);
            if (!CustomOrderCatalogService.CanEquipInSlot(itemVm.Item, _selectedSlot, maxChapterTier, profile, out string msg, out bool hardBlock) && hardBlock)
            {
                StatusMessage = msg;
                return;
            }

            int cost = CustomOrderCatalogService.CalculateReequipGoldCost(itemVm.Item, _selectedRole);
            int days = CustomOrderCatalogService.CalculateReequipDays(itemVm.Item, _selectedRole);

            _stagedChanges[key] = new CustomOrderStagedChange
            {
                Role = _selectedRole,
                Slot = _selectedSlot,
                TargetItem = itemVm.Item,
                GoldCost = cost,
                Days = days,
                OverwritesPending = hasPending
            };

            StatusMessage = hasPending
                ? BkoText.S("bko_cko_staged_item_overwrite", "Staged '{ITEM_NAME}' ({COST}g · {DAYS}d). Replaces active commission on Confirm.",
                    ("ITEM_NAME", itemVm.Item.Name), ("COST", $"{cost:N0}"), ("DAYS", days))
                : BkoText.S("bko_cko_staged_item_msg", "Staged '{ITEM_NAME}' ({COST}g · {DAYS}d). Click Confirm to commission.",
                    ("ITEM_NAME", itemVm.Item.Name), ("COST", $"{cost:N0}"), ("DAYS", days));
            RefreshAll();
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

        public void ExecuteConfirmCart()
        {
            if (_stagedChanges.Count == 0) return;

            int maxChapterTier = CustomOrderCatalogService.GetMaxChapterTier(_behavior.Chapters);
            var batch = _stagedChanges.Values
                .Select(s => (s.Role, s.Slot, s.TargetItem))
                .ToList();

            if (CustomOrderCatalogService.CommitReequipBatch(_data, batch, maxChapterTier, out _, out _, out _, out string feedback))
            {
                _stagedChanges.Clear();
                StatusMessage = feedback;
                RefreshAll();
            }
            else
            {
                StatusMessage = feedback;
                RefreshCartBar();
            }
        }

        public void ExecuteResetCart()
        {
            if (_stagedChanges.Count == 0) return;
            _stagedChanges.Clear();
            StatusMessage = BkoText.S("bko_cko_cart_reset_msg", "Reset all staged equipment changes.");
            RefreshAll();
        }

        public void ExecuteBeginCartHint()
        {
            var recapItems = _stagedChanges.Values
                .Select(s => (
                    RoleName: GetProfile(s.Role).Name,
                    SlotLabel: GetSlotDisplayName(s.Slot),
                    ActionLabel: s.TargetItem != null ? (s.TargetItem.Name?.ToString() ?? s.TargetItem.StringId) : BkoText.S("bko_cko_tt_action_clear", "Clear slot"),
                    s.GoldCost,
                    s.Days,
                    s.OverwritesPending))
                .ToList();

            int totalGold = _stagedChanges.Values.Sum(s => s.GoldCost);
            int playerGold = Hero.MainHero?.Gold ?? 0;
            var props = CustomOrderItemTooltipBuilder.BuildCartRecapTooltip(recapItems, totalGold, playerGold);
            if (props.Count > 0)
            {
                InformationManager.ShowTooltip(typeof(List<TooltipProperty>), props);
            }
        }

        public void ExecuteEndCartHint()
        {
            MBInformationManager.HideInformations();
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

        public void ExecuteRenameTroop()
        {
            MBInformationManager.HideInformations();
            var profile = GetProfile(_selectedRole);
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
            MBInformationManager.HideInformations();
            var preservedCart = _stagedChanges.Count > 0
                ? new Dictionary<(CustomOrderTroopRole, EquipmentIndex), CustomOrderStagedChange>(_stagedChanges)
                : null;
            _onClose?.Invoke();
            _behavior.OpenCustomOrderBannerEditor(() => CustomOrderArmoryScreen.Open(_behavior, preservedCart));
        }

        public void ExecuteDone()
        {
            MBInformationManager.HideInformations();
            if (_stagedChanges.Count == 0)
            {
                _onClose?.Invoke();
                return;
            }

            int count = _stagedChanges.Count;
            int totalGold = _stagedChanges.Values.Sum(s => s.GoldCost);
            InformationManager.ShowInquiry(new InquiryData(
                BkoText.S("bko_cko_discard_title", "Discard Staged Changes?"),
                BkoText.S("bko_cko_discard_desc", "You have {COUNT} unconfirmed equipment change(s) ({COST} gold). Closing now will discard them without spending gold.",
                    ("COUNT", count), ("COST", $"{totalGold:N0}")),
                true,
                true,
                BkoText.S("bko_cko_discard_yes", "Discard & Close"),
                BkoText.S("bko_cko_discard_no", "Keep Editing"),
                () =>
                {
                    _stagedChanges.Clear();
                    _onClose?.Invoke();
                },
                null));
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

        // ── Tab Navigation (Armory / Training / Forge) ────────────────

        private void SelectRightTab(ArmoryRightTab tab)
        {
            if (_rightTab == tab) return;
            _rightTab = tab;
            MBInformationManager.HideInformations();
            OnPropertyChanged(nameof(IsArmoryTabSelected));
            OnPropertyChanged(nameof(IsTrainingTabSelected));
            OnPropertyChanged(nameof(IsForgeTabSelected));
            if (tab == ArmoryRightTab.Training) RefreshTrainingTab();
            else if (tab == ArmoryRightTab.Forge) RefreshForgeTab();
            else RefreshItemLists();
        }

        public void ExecuteSelectArmoryTab() => SelectRightTab(ArmoryRightTab.Armory);
        public void ExecuteSelectTrainingTab() => SelectRightTab(ArmoryRightTab.Training);
        public void ExecuteSelectForgeTab() => SelectRightTab(ArmoryRightTab.Forge);

        // ── Training Tab ──────────────────────────────────────────────

        private void RefreshTrainingTab()
        {
            FinalizeAndClear(TrainingSkills);
            FinalizeAndClear(EligibleInstructors);

            var profile = GetProfile(_selectedRole);
            int troopTier = CustomOrderRuntimeService.GetTroopTierForLevel(profile.Level);
            int ptsNext = CustomOrderTrainingService.GetSkillPointsUntilNextLevel(profile, _selectedRole);

            DoctrineXpText = BkoText.S("bko_cko_doctrine_xp_header", "Doctrine XP: {XP}", ("XP", $"{_data.DoctrineXp:N0}"));
            TrainingProgressText = BkoText.S("bko_cko_training_progress_header", "{TROOP} · Lv {LV} (T{TIER}) · +{PTS} pts to next Lv",
                ("TROOP", profile.Name), ("LV", profile.Level), ("TIER", troopTier), ("PTS", ptsNext));

            if (string.IsNullOrEmpty(CustomOrderTrainingService.NormalizeTrainableSkillId(_selectedTrainingSkillId)))
            {
                _selectedTrainingSkillId = CustomOrderTrainingService.TrainableSkillIds[0];
            }

            foreach (string skillId in CustomOrderTrainingService.TrainableSkillIds)
            {
                SkillObject? skillObj = CustomOrderTrainingService.ResolveSkillObject(skillId);
                string skillName = skillObj?.Name?.ToString() ?? skillId;
                int val = CustomOrderTrainingService.GetSkillValue(profile, skillId);
                int xpCost = CustomOrderTrainingService.GetDoctrineXpCostForNextStep(profile, _selectedRole, skillId);
                bool canTrain = _data.DoctrineXp >= xpCost;
                bool isFocus = string.Equals(_selectedTrainingSkillId, skillId, StringComparison.OrdinalIgnoreCase);

                string capturedId = skillId;
                string capturedName = skillName;
                int capturedVal = val;
                int capturedCost = xpCost;

                Func<List<TooltipProperty>> tooltipBuilder = () =>
                {
                    var props = new List<TooltipProperty>
                    {
                        new(string.Empty, $"{profile.Name} — {capturedName}", 0, false, TooltipProperty.TooltipPropertyFlags.Title),
                        new(string.Empty, string.Empty, 0, false, TooltipProperty.TooltipPropertyFlags.DefaultSeperator),
                        new(BkoText.S("bko_cko_tt_skill_current", "Current Skill"), capturedVal.ToString(), 0),
                        new(BkoText.S("bko_cko_tt_skill_step", "Doctrine XP Step"), $"+{CustomOrderTrainingService.SkillStep} ({capturedCost:N0} XP)", 0,
                            _data.DoctrineXp >= capturedCost
                                ? TaleWorlds.CampaignSystem.ViewModelCollection.UIColors.PositiveIndicator
                                : TaleWorlds.CampaignSystem.ViewModelCollection.UIColors.NegativeIndicator),
                        new(BkoText.S("bko_cko_tt_preceptor_cap", "Hired Preceptor Cap"),
                            CustomOrderTrainingService.GetPreceptorSkillCap(_selectedRole).ToString(), 0)
                    };
                    return props;
                };

                TrainingSkills.Add(new CustomOrderSkillRowVM(
                    skillId,
                    skillName,
                    val,
                    xpCost,
                    canTrain,
                    isFocus,
                    OnTrainSkillWithXp,
                    OnSelectTrainingFocus,
                    tooltipBuilder));
            }

            var session = _data.ActiveTraining;
            HasActiveTraining = session != null;
            if (session != null)
            {
                var sessionProfile = GetProfile(session.TargetRole);
                string sSkillName = CustomOrderTrainingService.ResolveSkillObject(session.FocusSkillId)?.Name?.ToString() ?? session.FocusSkillId;
                string instructorName = session.IsHiredPreceptor
                    ? BkoText.S("bko_cko_hired_preceptor_label", "Hired Preceptor")
                    : (session.InstructorHero?.Name?.ToString() ?? "?");
                int remDays = Math.Max(1, (int)Math.Ceiling(session.NextCycleTime.RemainingDaysFromNow));
                ActiveTrainingSummaryText = BkoText.S("bko_cko_active_training_summary",
                    "Active: {INSTRUCTOR} training {TROOP} in {SKILL} (next cycle in {DAYS}d)",
                    ("INSTRUCTOR", instructorName), ("TROOP", sessionProfile.Name), ("SKILL", sSkillName), ("DAYS", remDays));
                StopTrainingText = BkoText.S("bko_cko_btn_stop_training", "Stop Training");
                CanHirePreceptor = false;
                NoEligibleCompanions = false;
                return;
            }

            SkillObject? focusObj = CustomOrderTrainingService.ResolveSkillObject(_selectedTrainingSkillId);
            string focusName = focusObj?.Name?.ToString() ?? _selectedTrainingSkillId;
            int focusVal = CustomOrderTrainingService.GetSkillValue(profile, _selectedTrainingSkillId);
            int cap = CustomOrderTrainingService.GetPreceptorSkillCap(_selectedRole);
            int cycleCost = CustomOrderTrainingService.CalculatePreceptorCycleCost(profile, _selectedRole, _selectedTrainingSkillId);
            bool hasChapter = CustomOrderTrainingService.ResolveActiveCkoChapterSettlement(_data, _behavior.Chapters) != null;

            SelectedFocusHeaderText = BkoText.S("bko_cko_focus_instructor_header", "Instructor for {TROOP} — {SKILL} ({VAL})",
                ("TROOP", profile.Name), ("SKILL", focusName), ("VAL", focusVal));

            if (focusVal >= cap)
            {
                PreceptorButtonText = BkoText.S("bko_cko_btn_preceptor_cap", "Hired Preceptor (Cap {CAP} reached)", ("CAP", cap));
                CanHirePreceptor = false;
            }
            else
            {
                PreceptorButtonText = BkoText.S("bko_cko_btn_hire_preceptor", "Hire Preceptor ({COST}g / {DAYS}d · Cap {CAP})",
                    ("COST", $"{cycleCost:N0}"), ("DAYS", CustomOrderTrainingService.TrainingCycleDays), ("CAP", cap));
                CanHirePreceptor = hasChapter && (Hero.MainHero?.Gold ?? 0) >= cycleCost;
            }

            if (focusObj != null && hasChapter)
            {
                var eligible = CustomOrderTrainingService.GetEligibleInstructorCompanions(_data, _selectedRole, _selectedTrainingSkillId);
                foreach (var hero in eligible.OrderByDescending(h => h.GetSkillValue(focusObj)))
                {
                    EligibleInstructors.Add(new CustomOrderInstructorRowVM(
                        hero,
                        focusName,
                        hero.GetSkillValue(focusObj),
                        focusVal,
                        OnAssignCompanionInstructor));
                }
            }

            NoEligibleCompanions = EligibleInstructors.Count == 0;
            NoEligibleCompanionsText = !hasChapter
                ? BkoText.S("bko_cko_training_no_chapter", "Training requires an active chapter of your order.")
                : BkoText.S("bko_cko_no_eligible_companions", "No available clan companion exceeds {TROOP} in {SKILL}.",
                    ("TROOP", profile.Name), ("SKILL", focusName));
        }

        private void OnTrainSkillWithXp(CustomOrderSkillRowVM row)
        {
            bool ok = CustomOrderTrainingService.TryTrainSkillWithDoctrineXp(_data, _selectedRole, row.SkillId, out string fb);
            StatusMessage = fb;
            if (ok) RefreshAll();
        }

        private void OnSelectTrainingFocus(CustomOrderSkillRowVM row)
        {
            if (string.Equals(_selectedTrainingSkillId, row.SkillId, StringComparison.OrdinalIgnoreCase)) return;
            _selectedTrainingSkillId = row.SkillId;
            RefreshTrainingTab();
        }

        private void OnAssignCompanionInstructor(CustomOrderInstructorRowVM row)
        {
            bool ok = CustomOrderTrainingService.StartCompanionTrainingSession(
                _data, _behavior.Chapters, row.Hero, _selectedRole, _selectedTrainingSkillId, out string fb);
            StatusMessage = fb;
            if (ok) RefreshAll();
        }

        public void ExecuteHirePreceptor()
        {
            bool ok = CustomOrderTrainingService.StartHiredPreceptorTrainingSession(
                _data, _behavior.Chapters, _selectedRole, _selectedTrainingSkillId, out string fb);
            StatusMessage = fb;
            if (ok) RefreshAll();
        }

        public void ExecuteStopTraining()
        {
            bool ok = CustomOrderTrainingService.StopTrainingSession(
                _data, _behavior.Chapters, returnCompanionToPlayer: true, out string fb);
            StatusMessage = fb;
            if (ok) RefreshAll();
        }

        // ── Forge Tab ─────────────────────────────────────────────────

        private void RefreshForgeTab()
        {
            FinalizeAndClear(IngotRows);
            FinalizeAndClear(ForgeItems);

            ItemRoster? roster = PartyBase.MainParty?.ItemRoster;
            int totalPartyIngots = 0;
            for (int tier = CustomOrderForgeService.MinUsableIngotTier; tier <= CustomOrderForgeService.MaxUsableIngotTier; tier++)
            {
                int stock = CustomOrderForgeService.GetIngotStock(_data, tier);
                int owned = CustomOrderForgeService.GetPartyIngotCount(roster, tier);
                totalPartyIngots += owned;
                IngotRows.Add(new CustomOrderIngotRowVM(
                    tier,
                    CustomOrderForgeService.GetIngotItem(tier),
                    stock,
                    owned,
                    OnDepositSingleIngotTier));
            }

            CanDepositAnyIngot = totalPartyIngots > 0;
            DepositAllIngotsText = totalPartyIngots > 0
                ? BkoText.S("bko_cko_btn_deposit_all_ingots", "Deposit All Ingots ({COUNT} in inventory)", ("COUNT", totalPartyIngots))
                : BkoText.S("bko_cko_btn_deposit_none", "Deposit All Ingots (0 in inventory)");

            ForgeSearchPlaceholderText = BkoText.S("bko_cko_search_placeholder", "Search items...");
            ForgeFilterToggleText = _isForgeEquippedOnly
                ? BkoText.S("bko_cko_forge_filter_equipped", "Filter: Equipped Only")
                : BkoText.S("bko_cko_forge_filter_all", "Filter: Full Catalog");

            int activeMaxChapterTier = CustomOrderCatalogService.GetActiveMaxChapterTier(_behavior.Chapters);
            var profile = GetProfile(_selectedRole);
            string query = _forgeSearchQuery.Trim();

            var equippedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string id in _data.SquireProfile.EquipmentSlots.Values.Concat(_data.KnightProfile.EquipmentSlots.Values))
            {
                if (!string.IsNullOrWhiteSpace(id)) equippedIds.Add(id);
            }

            var available = CustomOrderCatalogService.GetAvailableCatalogItems(_data);
            var candidates = new List<(ItemObject Item, int QualityTier, bool IsEquipped, string DisplayName)>();
            foreach (var row in available)
            {
                ItemObject item = row.Item;
                if (item == null || !CustomOrderForgeService.IsItemForgeable(item)) continue;
                bool isEquipped = equippedIds.Contains(item.StringId);
                if (_isForgeEquippedOnly && !isEquipped) continue;

                int qTier = CustomOrderForgeService.GetItemQualityTier(_data, item.StringId);
                string displayName = FormatItemDisplayName(_data, item);
                if (!string.IsNullOrEmpty(query))
                {
                    string baseName = item.Name?.ToString() ?? string.Empty;
                    string qualityLabel = CustomOrderForgeService.GetQualityLabel(qTier);
                    bool match = baseName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 displayName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 qualityLabel.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!match) continue;
                }

                candidates.Add((item, qTier, isEquipped, displayName));
            }

            foreach (var c in candidates
                .OrderByDescending(x => x.IsEquipped)
                .ThenBy(x => x.QualityTier >= CustomOrderForgeService.MaxQualityTier)
                .ThenByDescending(x => (int)x.Item.Tier)
                .ThenBy(x => x.Item.Name?.ToString() ?? string.Empty, StringComparer.OrdinalIgnoreCase))
            {
                ItemObject item = c.Item;
                int currentQ = c.QualityTier;
                bool isMax = currentQ >= CustomOrderForgeService.MaxQualityTier;
                bool canUpgrade = CustomOrderForgeService.CanUpgradeItemQuality(_data, item, activeMaxChapterTier, out ForgeUpgradeCost? cost, out string blockReason);

                string displayName = c.DisplayName;
                string currLabel = CustomOrderForgeService.GetQualityLabel(currentQ);
                string progressText = isMax
                    ? BkoText.S("bko_cko_forge_progress_max", "{QUALITY} (MAX)", ("QUALITY", currLabel))
                    : $"{currLabel} → {CustomOrderForgeService.GetQualityLabel(cost!.TargetQualityTier)}";

                string recipeText = string.Empty;
                string costText;
                if (isMax)
                {
                    costText = BkoText.S("bko_cko_forge_max_meta", "T{TIER} · Maximum Quality", ("TIER", (int)item.Tier + 1));
                }
                else
                {
                    string pName = CustomOrderForgeService.GetIngotItem(cost!.PrimaryIngotTier)?.Name?.ToString() ?? $"T{cost.PrimaryIngotTier}";
                    string sName = CustomOrderForgeService.GetIngotItem(cost.SecondaryIngotTier)?.Name?.ToString() ?? $"T{cost.SecondaryIngotTier}";
                    recipeText = $"{cost.GoldCost:N0}g · {cost.PrimaryIngotCount}x {pName} + {cost.SecondaryIngotCount}x {sName}";
                    costText = canUpgrade || string.IsNullOrEmpty(blockReason)
                        ? recipeText
                        : $"{recipeText} · {blockReason}";
                }

                ItemObject capturedItem = item;
                bool capturedIsMax = isMax;
                bool capturedCanUpgrade = canUpgrade;
                ForgeUpgradeCost? capturedCost = cost;
                string capturedRecipe = recipeText;
                string capturedBlock = blockReason;

                Func<List<TooltipProperty>> tooltipBuilder = () =>
                {
                    EquipmentElement curr = CustomOrderForgeService.CreateModifiedEquipmentElement(_data, capturedItem);
                    if (capturedIsMax || capturedCost == null)
                    {
                        return CustomOrderItemTooltipBuilder.BuildItemTooltip(curr, null, profile);
                    }
                    ItemModifier? nextMod = CustomOrderForgeService.ResolveModifierForQuality(capturedItem, capturedCost.TargetQualityTier);
                    EquipmentElement next = nextMod != null ? new EquipmentElement(capturedItem, nextMod) : curr;
                    return CustomOrderItemTooltipBuilder.BuildItemTooltip(
                        next,
                        curr,
                        profile,
                        commissionGoldCost: null,
                        commissionDays: null,
                        extraNote: capturedCanUpgrade ? null : capturedBlock,
                        isBlocked: !capturedCanUpgrade,
                        isStaged: false,
                        forgeCostText: capturedRecipe);
                };

                ForgeItems.Add(new CustomOrderForgeRowVM(
                    item,
                    _data.BannerCode,
                    displayName,
                    progressText,
                    costText,
                    canUpgrade,
                    isMax,
                    OnForgeUpgradeItem,
                    tooltipBuilder));
            }

            IsForgeListEmpty = ForgeItems.Count == 0;
            ForgeEmptyText = _isForgeEquippedOnly
                ? BkoText.S("bko_cko_forge_empty_equipped", "No forgeable items currently equipped on troops.")
                : BkoText.S("bko_cko_forge_empty_all", "No forgeable items match your search.");
        }

        private void OnDepositSingleIngotTier(CustomOrderIngotRowVM row)
        {
            int moved = CustomOrderForgeService.DepositIngotsFromParty(_data, PartyBase.MainParty?.ItemRoster, row.IngotTier, 0, out string fb);
            StatusMessage = fb;
            if (moved > 0) RefreshForgeTab();
        }

        public void ExecuteDepositAllIngots()
        {
            int moved = CustomOrderForgeService.DepositAllIngotsFromParty(_data, PartyBase.MainParty?.ItemRoster, out string fb);
            StatusMessage = fb;
            if (moved > 0) RefreshForgeTab();
        }

        public void ExecuteToggleForgeEquippedOnly()
        {
            _isForgeEquippedOnly = !_isForgeEquippedOnly;
            RefreshForgeTab();
        }

        private void OnForgeUpgradeItem(CustomOrderForgeRowVM row)
        {
            int activeMaxChTier = CustomOrderCatalogService.GetActiveMaxChapterTier(_behavior.Chapters);
            bool ok = CustomOrderForgeService.TryUpgradeItemQuality(_data, row.Item, activeMaxChTier, out string fb);
            StatusMessage = fb;
            if (ok) RefreshAll();
        }
    }
}
