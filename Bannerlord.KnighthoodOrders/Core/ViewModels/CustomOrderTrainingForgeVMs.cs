using System;
using System.Collections.Generic;
using Bannerlord.KnighthoodOrders.Core.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.ImageIdentifiers;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;

namespace Bannerlord.KnighthoodOrders.Core.ViewModels
{
    public sealed class CustomOrderSkillRowVM : ViewModel
    {
        private readonly Action<CustomOrderSkillRowVM> _onTrainXp;
        private readonly Action<CustomOrderSkillRowVM> _onSelectFocus;
        private readonly Func<List<TooltipProperty>>? _tooltipBuilder;

        public string SkillId { get; }

        private string _skillName = string.Empty;
        private string _valueText = string.Empty;
        private string _xpCostText = string.Empty;
        private string _focusButtonText = string.Empty;
        private bool _canTrainXp;
        private bool _isFocusSelected;

        [DataSourceProperty]
        public string SkillName { get => _skillName; set { if (_skillName != value) { _skillName = value; OnPropertyChangedWithValue(value, nameof(SkillName)); } } }

        [DataSourceProperty]
        public string ValueText { get => _valueText; set { if (_valueText != value) { _valueText = value; OnPropertyChangedWithValue(value, nameof(ValueText)); } } }

        [DataSourceProperty]
        public string XpCostText { get => _xpCostText; set { if (_xpCostText != value) { _xpCostText = value; OnPropertyChangedWithValue(value, nameof(XpCostText)); } } }

        [DataSourceProperty]
        public string FocusButtonText { get => _focusButtonText; set { if (_focusButtonText != value) { _focusButtonText = value; OnPropertyChangedWithValue(value, nameof(FocusButtonText)); } } }

        [DataSourceProperty]
        public bool CanTrainXp { get => _canTrainXp; set { if (_canTrainXp != value) { _canTrainXp = value; OnPropertyChangedWithValue(value, nameof(CanTrainXp)); } } }

        [DataSourceProperty]
        public bool IsFocusSelected { get => _isFocusSelected; set { if (_isFocusSelected != value) { _isFocusSelected = value; OnPropertyChangedWithValue(value, nameof(IsFocusSelected)); } } }

        public CustomOrderSkillRowVM(
            string skillId,
            string skillName,
            int skillValue,
            int xpCost,
            bool canTrainXp,
            bool isFocusSelected,
            Action<CustomOrderSkillRowVM> onTrainXp,
            Action<CustomOrderSkillRowVM> onSelectFocus,
            Func<List<TooltipProperty>>? tooltipBuilder = null)
        {
            SkillId = skillId;
            _skillName = skillName;
            _valueText = skillValue.ToString();
            _xpCostText = BkoText.S("bko_cko_btn_train_xp", "+{STEP} ({COST} XP)", ("STEP", CustomOrderTrainingService.SkillStep), ("COST", xpCost));
            _focusButtonText = BkoText.S("bko_cko_btn_focus", "Focus");
            _canTrainXp = canTrainXp;
            _isFocusSelected = isFocusSelected;
            _onTrainXp = onTrainXp;
            _onSelectFocus = onSelectFocus;
            _tooltipBuilder = tooltipBuilder;
        }

        public void ExecuteTrainXp() => _onTrainXp?.Invoke(this);
        public void ExecuteSelectFocus() => _onSelectFocus?.Invoke(this);

        public void ExecuteBeginHint()
        {
            if (_tooltipBuilder == null) return;
            var props = _tooltipBuilder();
            if (props.Count > 0) InformationManager.ShowTooltip(typeof(List<TooltipProperty>), props);
        }

        public void ExecuteEndHint() => MBInformationManager.HideInformations();
    }

    public sealed class CustomOrderInstructorRowVM : ViewModel
    {
        private readonly Action<CustomOrderInstructorRowVM> _onAssign;
        public Hero Hero { get; }

        private string _heroName = string.Empty;
        private string _skillCompareText = string.Empty;
        private string _assignText = string.Empty;

        [DataSourceProperty]
        public string HeroName { get => _heroName; set { if (_heroName != value) { _heroName = value; OnPropertyChangedWithValue(value, nameof(HeroName)); } } }

        [DataSourceProperty]
        public string SkillCompareText { get => _skillCompareText; set { if (_skillCompareText != value) { _skillCompareText = value; OnPropertyChangedWithValue(value, nameof(SkillCompareText)); } } }

        [DataSourceProperty]
        public string AssignText { get => _assignText; set { if (_assignText != value) { _assignText = value; OnPropertyChangedWithValue(value, nameof(AssignText)); } } }

        public CustomOrderInstructorRowVM(
            Hero hero,
            string skillName,
            int heroSkill,
            int troopSkill,
            Action<CustomOrderInstructorRowVM> onAssign)
        {
            Hero = hero;
            _heroName = hero.Name?.ToString() ?? hero.StringId;
            int gap = heroSkill - troopSkill;
            int perCycle = Math.Min(gap, MBMath.ClampInt((gap + 14) / 15, 2, 6));
            _skillCompareText = BkoText.S("bko_cko_instructor_meta", "{SKILL} {HERO_VAL} vs {TROOP_VAL} · +{GAIN}/{DAYS}d",
                ("SKILL", skillName), ("HERO_VAL", heroSkill), ("TROOP_VAL", troopSkill),
                ("GAIN", perCycle), ("DAYS", CustomOrderTrainingService.TrainingCycleDays));
            _assignText = BkoText.S("bko_cko_btn_assign_instructor", "Assign");
            _onAssign = onAssign;
        }

        public void ExecuteAssign() => _onAssign?.Invoke(this);
    }

    public sealed class CustomOrderIngotRowVM : ViewModel
    {
        private readonly Action<CustomOrderIngotRowVM> _onDeposit;
        public int IngotTier { get; }

        private string _nameText = string.Empty;
        private string _countsText = string.Empty;
        private string _depositText = string.Empty;
        private bool _canDeposit;
        private ItemImageIdentifierVM? _itemImage;

        [DataSourceProperty]
        public string NameText { get => _nameText; set { if (_nameText != value) { _nameText = value; OnPropertyChangedWithValue(value, nameof(NameText)); } } }

        [DataSourceProperty]
        public string CountsText { get => _countsText; set { if (_countsText != value) { _countsText = value; OnPropertyChangedWithValue(value, nameof(CountsText)); } } }

        [DataSourceProperty]
        public string DepositText { get => _depositText; set { if (_depositText != value) { _depositText = value; OnPropertyChangedWithValue(value, nameof(DepositText)); } } }

        [DataSourceProperty]
        public bool CanDeposit { get => _canDeposit; set { if (_canDeposit != value) { _canDeposit = value; OnPropertyChangedWithValue(value, nameof(CanDeposit)); } } }

        [DataSourceProperty]
        public ItemImageIdentifierVM? ItemImage { get => _itemImage; set { if (_itemImage != value) { _itemImage = value; OnPropertyChangedWithValue(value, nameof(ItemImage)); } } }

        public CustomOrderIngotRowVM(
            int ingotTier,
            ItemObject? ingotItem,
            int stockCount,
            int partyCount,
            Action<CustomOrderIngotRowVM> onDeposit)
        {
            IngotTier = ingotTier;
            _onDeposit = onDeposit;
            _nameText = ingotItem?.Name?.ToString() ?? $"T{ingotTier}";
            _countsText = BkoText.S("bko_cko_ingot_counts", "Stock: {STOCK} · Inv: {INV}", ("STOCK", stockCount), ("INV", partyCount));
            _canDeposit = partyCount > 0;
            _depositText = partyCount > 0 ? $"+{partyCount}" : "0";
            _itemImage = ingotItem != null ? new ItemImageIdentifierVM(ingotItem) : new ItemImageIdentifierVM(null);
        }

        public void ExecuteDepositOneTier() => _onDeposit?.Invoke(this);
    }

    public sealed class CustomOrderForgeRowVM : ViewModel
    {
        private readonly Action<CustomOrderForgeRowVM> _onUpgrade;
        private readonly Func<List<TooltipProperty>>? _tooltipBuilder;
        public ItemObject Item { get; }

        private string _nameText = string.Empty;
        private string _qualityProgressText = string.Empty;
        private string _costText = string.Empty;
        private string _actionText = string.Empty;
        private bool _canUpgrade;
        private bool _isMaxQuality;
        private ItemImageIdentifierVM? _itemImage;

        [DataSourceProperty]
        public string NameText { get => _nameText; set { if (_nameText != value) { _nameText = value; OnPropertyChangedWithValue(value, nameof(NameText)); } } }

        [DataSourceProperty]
        public string QualityProgressText { get => _qualityProgressText; set { if (_qualityProgressText != value) { _qualityProgressText = value; OnPropertyChangedWithValue(value, nameof(QualityProgressText)); } } }

        [DataSourceProperty]
        public string CostText { get => _costText; set { if (_costText != value) { _costText = value; OnPropertyChangedWithValue(value, nameof(CostText)); } } }

        [DataSourceProperty]
        public string ActionText { get => _actionText; set { if (_actionText != value) { _actionText = value; OnPropertyChangedWithValue(value, nameof(ActionText)); } } }

        [DataSourceProperty]
        public bool CanUpgrade { get => _canUpgrade; set { if (_canUpgrade != value) { _canUpgrade = value; OnPropertyChangedWithValue(value, nameof(CanUpgrade)); } } }

        [DataSourceProperty]
        public bool IsMaxQuality { get => _isMaxQuality; set { if (_isMaxQuality != value) { _isMaxQuality = value; OnPropertyChangedWithValue(value, nameof(IsMaxQuality)); } } }

        [DataSourceProperty]
        public ItemImageIdentifierVM? ItemImage { get => _itemImage; set { if (_itemImage != value) { _itemImage = value; OnPropertyChangedWithValue(value, nameof(ItemImage)); } } }

        public CustomOrderForgeRowVM(
            ItemObject item,
            string bannerCode,
            string displayName,
            string qualityProgressText,
            string costText,
            bool canUpgrade,
            bool isMaxQuality,
            Action<CustomOrderForgeRowVM> onUpgrade,
            Func<List<TooltipProperty>>? tooltipBuilder)
        {
            Item = item;
            _onUpgrade = onUpgrade;
            _tooltipBuilder = tooltipBuilder;
            _nameText = displayName;
            _qualityProgressText = qualityProgressText;
            _costText = costText;
            _canUpgrade = canUpgrade;
            _isMaxQuality = isMaxQuality;
            _actionText = isMaxQuality
                ? BkoText.S("bko_cko_btn_forge_max", "MAX")
                : BkoText.S("bko_cko_btn_forge", "Forge");
            _itemImage = new ItemImageIdentifierVM(item, bannerCode);
        }

        public void ExecuteUpgrade() => _onUpgrade?.Invoke(this);

        public void ExecuteBeginHint()
        {
            if (_tooltipBuilder == null) return;
            var props = _tooltipBuilder();
            if (props.Count > 0) InformationManager.ShowTooltip(typeof(List<TooltipProperty>), props);
        }

        public void ExecuteEndHint() => MBInformationManager.HideInformations();
    }
}
