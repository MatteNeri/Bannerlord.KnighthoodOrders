using System;
using System.Collections.Generic;
using Bannerlord.KnighthoodOrders.Core.Services;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.ImageIdentifiers;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;

namespace Bannerlord.KnighthoodOrders.Core.ViewModels
{
    public sealed class CustomOrderSkillRowVM : ViewModel
    {
        private readonly Action<CustomOrderSkillRowVM> _onIncrease;
        private readonly Action<CustomOrderSkillRowVM> _onDecrease;
        private readonly Func<List<TooltipProperty>>? _tooltipBuilder;

        public string SkillId { get; }

        private string _skillName = string.Empty;
        private string _valueText = string.Empty;
        private string _plusText = string.Empty;
        private string _minusText = string.Empty;
        private bool _canIncrease;
        private bool _canDecrease;

        [DataSourceProperty]
        public string SkillName { get => _skillName; set { if (_skillName != value) { _skillName = value; OnPropertyChangedWithValue(value, nameof(SkillName)); } } }

        [DataSourceProperty]
        public string ValueText { get => _valueText; set { if (_valueText != value) { _valueText = value; OnPropertyChangedWithValue(value, nameof(ValueText)); } } }

        [DataSourceProperty]
        public string PlusText { get => _plusText; set { if (_plusText != value) { _plusText = value; OnPropertyChangedWithValue(value, nameof(PlusText)); } } }

        [DataSourceProperty]
        public string MinusText { get => _minusText; set { if (_minusText != value) { _minusText = value; OnPropertyChangedWithValue(value, nameof(MinusText)); } } }

        [DataSourceProperty]
        public bool CanIncrease { get => _canIncrease; set { if (_canIncrease != value) { _canIncrease = value; OnPropertyChangedWithValue(value, nameof(CanIncrease)); } } }

        [DataSourceProperty]
        public bool CanDecrease { get => _canDecrease; set { if (_canDecrease != value) { _canDecrease = value; OnPropertyChangedWithValue(value, nameof(CanDecrease)); } } }

        public CustomOrderSkillRowVM(
            string skillId,
            string skillName,
            int skillValue,
            int tierSkillCap,
            int maxRoleSkillCap,
            bool atTierBudgetCap,
            bool atRoleBudgetMax,
            int xpCost,
            int refundXp,
            bool canIncrease,
            bool canDecrease,
            Action<CustomOrderSkillRowVM> onIncrease,
            Action<CustomOrderSkillRowVM> onDecrease,
            Func<List<TooltipProperty>>? tooltipBuilder = null)
        {
            SkillId = skillId;
            _skillName = skillName;
            _valueText = $"{skillValue} / {tierSkillCap}";
            bool atRoleMax = skillValue >= maxRoleSkillCap || atRoleBudgetMax;
            bool atTierCap = skillValue >= tierSkillCap || atTierBudgetCap;
            _plusText = atRoleMax
                ? BkoText.S("bko_cko_btn_max", "MAX")
                : atTierCap
                    ? BkoText.S("bko_cko_btn_cap", "CAP")
                    : BkoText.S("bko_cko_btn_skill_plus", "+{STEP} ({COST})",
                        ("STEP", CustomOrderTrainingService.SkillStep),
                        ("COST", $"{xpCost:N0}"));
            _minusText = refundXp > 0
                ? BkoText.S("bko_cko_btn_skill_minus_refund", "-{STEP} (+{REFUND})",
                    ("STEP", CustomOrderTrainingService.SkillStep),
                    ("REFUND", $"{refundXp:N0}"))
                : $"-{CustomOrderTrainingService.SkillStep}";
            _canIncrease = canIncrease && !atTierCap;
            _canDecrease = canDecrease;
            _onIncrease = onIncrease;
            _onDecrease = onDecrease;
            _tooltipBuilder = tooltipBuilder;
        }

        public void ExecuteIncrease() => _onIncrease?.Invoke(this);
        public void ExecuteDecrease() => _onDecrease?.Invoke(this);

        public void ExecuteBeginHint()
        {
            if (_tooltipBuilder == null) return;
            var props = _tooltipBuilder();
            if (props.Count > 0) InformationManager.ShowTooltip(typeof(List<TooltipProperty>), props);
        }

        public void ExecuteEndHint() => MBInformationManager.HideInformations();
    }

    public sealed class CustomOrderIngotRowVM : ViewModel
    {
        private readonly Action<CustomOrderIngotRowVM> _onDeposit;
        private readonly Action<CustomOrderIngotRowVM> _onWithdraw;
        public int IngotTier { get; }

        private string _nameText = string.Empty;
        private string _countsText = string.Empty;
        private string _depositText = "+1";
        private string _withdrawText = "-1";
        private bool _canDeposit;
        private bool _canWithdraw;
        private ItemImageIdentifierVM? _itemImage;

        [DataSourceProperty]
        public string NameText { get => _nameText; set { if (_nameText != value) { _nameText = value; OnPropertyChangedWithValue(value, nameof(NameText)); } } }

        [DataSourceProperty]
        public string CountsText { get => _countsText; set { if (_countsText != value) { _countsText = value; OnPropertyChangedWithValue(value, nameof(CountsText)); } } }

        [DataSourceProperty]
        public string DepositText { get => _depositText; set { if (_depositText != value) { _depositText = value; OnPropertyChangedWithValue(value, nameof(DepositText)); } } }

        [DataSourceProperty]
        public string WithdrawText { get => _withdrawText; set { if (_withdrawText != value) { _withdrawText = value; OnPropertyChangedWithValue(value, nameof(WithdrawText)); } } }

        [DataSourceProperty]
        public bool CanDeposit { get => _canDeposit; set { if (_canDeposit != value) { _canDeposit = value; OnPropertyChangedWithValue(value, nameof(CanDeposit)); } } }

        [DataSourceProperty]
        public bool CanWithdraw { get => _canWithdraw; set { if (_canWithdraw != value) { _canWithdraw = value; OnPropertyChangedWithValue(value, nameof(CanWithdraw)); } } }

        [DataSourceProperty]
        public ItemImageIdentifierVM? ItemImage { get => _itemImage; set { if (_itemImage != value) { _itemImage = value; OnPropertyChangedWithValue(value, nameof(ItemImage)); } } }

        public CustomOrderIngotRowVM(
            int ingotTier,
            ItemObject? ingotItem,
            int stockCount,
            int partyCount,
            Action<CustomOrderIngotRowVM> onDeposit,
            Action<CustomOrderIngotRowVM> onWithdraw)
        {
            IngotTier = ingotTier;
            _onDeposit = onDeposit;
            _onWithdraw = onWithdraw;
            _nameText = ingotItem?.Name?.ToString() ?? $"T{ingotTier}";
            _countsText = BkoText.S("bko_cko_ingot_counts", "Stock: {STOCK} · Inv: {INV}", ("STOCK", stockCount), ("INV", partyCount));
            _canDeposit = partyCount > 0;
            _canWithdraw = stockCount > 0;
            _depositText = "+1";
            _withdrawText = "-1";
            _itemImage = ingotItem != null ? new ItemImageIdentifierVM(ingotItem) : new ItemImageIdentifierVM(null);
        }

        public void ExecuteDepositOne() => _onDeposit?.Invoke(this);
        public void ExecuteWithdrawOne() => _onWithdraw?.Invoke(this);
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
        private bool _hasQualityHighlight;
        private Color _qualityBorderColor = Color.FromUint(0x00000000);
        private Color _qualityBgColor = Color.FromUint(0x00000000);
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
        public bool HasQualityHighlight { get => _hasQualityHighlight; set { if (_hasQualityHighlight != value) { _hasQualityHighlight = value; OnPropertyChangedWithValue(value, nameof(HasQualityHighlight)); } } }

        [DataSourceProperty]
        public Color QualityBorderColor { get => _qualityBorderColor; set { if (_qualityBorderColor != value) { _qualityBorderColor = value; OnPropertyChangedWithValue(value, nameof(QualityBorderColor)); } } }

        [DataSourceProperty]
        public Color QualityBgColor { get => _qualityBgColor; set { if (_qualityBgColor != value) { _qualityBgColor = value; OnPropertyChangedWithValue(value, nameof(QualityBgColor)); } } }

        [DataSourceProperty]
        public ItemImageIdentifierVM? ItemImage { get => _itemImage; set { if (_itemImage != value) { _itemImage = value; OnPropertyChangedWithValue(value, nameof(ItemImage)); } } }

        public CustomOrderForgeRowVM(
            ItemObject item,
            string bannerCode,
            string displayName,
            int qualityTier,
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
            _hasQualityHighlight = qualityTier > 0;
            _qualityBorderColor = CustomOrderForgeService.GetQualityBorderColor(qualityTier);
            _qualityBgColor = CustomOrderForgeService.GetQualityBackgroundColor(qualityTier);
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
