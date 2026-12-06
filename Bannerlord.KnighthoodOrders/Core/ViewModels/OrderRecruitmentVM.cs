using System;
using System.Collections.Generic;
using System.Linq;
using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Services;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Recruitment;
using TaleWorlds.CampaignSystem.ViewModelCollection.Input;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Generic;
using TaleWorlds.Core.ViewModelCollection.ImageIdentifiers;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Core.ViewModels
{
    public class OrderRecruitOwnerVM : ViewModel
    {
        private readonly CharacterImageIdentifierVM? _imageIdentifier;
        private readonly string _nameText;
        private readonly int _relationToPlayer;
        private readonly Hero? _preceptorHero;

        [DataSourceProperty]
        public CharacterImageIdentifierVM? ImageIdentifier => _imageIdentifier;

        [DataSourceProperty]
        public string NameText => _nameText;

        [DataSourceProperty]
        public int RelationToPlayer => _relationToPlayer;

        public OrderRecruitOwnerVM(Hero? preceptor, KnighthoodOrder order, int relation)
        {
            _preceptorHero = preceptor;
            _relationToPlayer = relation;
            if (preceptor != null)
            {
                _nameText = preceptor.Name.ToString();
                _imageIdentifier = new CharacterImageIdentifierVM(CampaignUIHelper.GetCharacterCode(preceptor.CharacterObject));
            }
            else
            {
                _nameText = BkoText.S("bko_ui_order_chapter_owner", "{ORDER_NAME} Chapter", ("ORDER_NAME", order.Name));
                var template = MBObjectManager.Instance?.GetObject<CharacterObject>(order.PreceptorId);
                if (template != null)
                    _imageIdentifier = new CharacterImageIdentifierVM(CampaignUIHelper.GetCharacterCode(template));
            }
        }

        public void ExecuteOpenEncyclopedia()
        {
            if (_preceptorHero != null)
            {
                Campaign.Current.EncyclopediaManager.GoToLink(_preceptorHero.EncyclopediaLink);
            }
        }

        public void ExecuteFocus() { }
        public void ExecuteUnfocus() { }
        public void ExecuteBeginHint() { }
        public void ExecuteEndHint() { }
    }

    public class OrderRecruitTroopSlotVM : ViewModel
    {
        private readonly OrderRecruitmentVM _parentVM;
        private readonly Action<OrderRecruitTroopSlotVM> _onRecruit;
        private readonly Action<OrderRecruitTroopSlotVM> _onRemoveFromCart;

        public CharacterObject? Character { get; private set; }
        public int Index { get; }
        public bool IsKnight { get; }

        private bool _canBeRecruited;
        private bool _isInCart;
        private bool _isTroopEmpty;
        private bool _playerHasEnoughRelation;
        private bool _isHiglightEnabled;
        private int _cost;
        private int _wage;
        private string _level = "";
        private string _nameText = "";
        private CharacterImageIdentifierVM? _imageIdentifier;
        private StringItemWithHintVM? _tierIconData;
        private StringItemWithHintVM? _typeIconData;

        [DataSourceProperty]
        public bool CanBeRecruited
        {
            get => _canBeRecruited;
            set
            {
                if (_canBeRecruited != value)
                {
                    _canBeRecruited = value;
                    OnPropertyChangedWithValue(value, nameof(CanBeRecruited));
                }
            }
        }

        [DataSourceProperty]
        public bool IsInCart
        {
            get => _isInCart;
            set
            {
                if (_isInCart != value)
                {
                    _isInCart = value;
                    OnPropertyChangedWithValue(value, nameof(IsInCart));
                }
            }
        }

        [DataSourceProperty]
        public bool IsTroopEmpty
        {
            get => _isTroopEmpty;
            set
            {
                if (_isTroopEmpty != value)
                {
                    _isTroopEmpty = value;
                    OnPropertyChangedWithValue(value, nameof(IsTroopEmpty));
                }
            }
        }

        [DataSourceProperty]
        public bool PlayerHasEnoughRelation
        {
            get => _playerHasEnoughRelation;
            set
            {
                if (_playerHasEnoughRelation != value)
                {
                    _playerHasEnoughRelation = value;
                    OnPropertyChangedWithValue(value, nameof(PlayerHasEnoughRelation));
                }
            }
        }

        [DataSourceProperty]
        public bool IsHiglightEnabled
        {
            get => _isHiglightEnabled;
            set
            {
                if (_isHiglightEnabled != value)
                {
                    _isHiglightEnabled = value;
                    OnPropertyChangedWithValue(value, nameof(IsHiglightEnabled));
                }
            }
        }

        [DataSourceProperty]
        public int Cost
        {
            get => _cost;
            set
            {
                if (_cost != value)
                {
                    _cost = value;
                    OnPropertyChangedWithValue(value, nameof(Cost));
                }
            }
        }

        [DataSourceProperty]
        public int Wage
        {
            get => _wage;
            set
            {
                if (_wage != value)
                {
                    _wage = value;
                    OnPropertyChangedWithValue(value, nameof(Wage));
                }
            }
        }

        [DataSourceProperty]
        public string Level
        {
            get => _level;
            set
            {
                if (_level != value)
                {
                    _level = value;
                    OnPropertyChangedWithValue(value, nameof(Level));
                }
            }
        }

        [DataSourceProperty]
        public string NameText
        {
            get => _nameText;
            set
            {
                if (_nameText != value)
                {
                    _nameText = value;
                    OnPropertyChangedWithValue(value, nameof(NameText));
                }
            }
        }

        [DataSourceProperty]
        public CharacterImageIdentifierVM? ImageIdentifier
        {
            get => _imageIdentifier;
            set
            {
                if (_imageIdentifier != value)
                {
                    _imageIdentifier = value;
                    OnPropertyChangedWithValue(value, nameof(ImageIdentifier));
                }
            }
        }

        [DataSourceProperty]
        public StringItemWithHintVM? TierIconData
        {
            get => _tierIconData;
            set
            {
                if (_tierIconData != value)
                {
                    _tierIconData = value;
                    OnPropertyChangedWithValue(value, nameof(TierIconData));
                }
            }
        }

        [DataSourceProperty]
        public StringItemWithHintVM? TypeIconData
        {
            get => _typeIconData;
            set
            {
                if (_typeIconData != value)
                {
                    _typeIconData = value;
                    OnPropertyChangedWithValue(value, nameof(TypeIconData));
                }
            }
        }

        public OrderRecruitTroopSlotVM(
            OrderRecruitmentVM parentVM,
            CharacterObject? character,
            int index,
            bool isKnight,
            Action<OrderRecruitTroopSlotVM> onRecruit,
            Action<OrderRecruitTroopSlotVM> onRemoveFromCart)
        {
            _parentVM = parentVM;
            Index = index;
            IsKnight = isKnight;
            _onRecruit = onRecruit;
            _onRemoveFromCart = onRemoveFromCart;

            SetCharacter(character);
        }

        public void SetCharacter(CharacterObject? character)
        {
            Character = character;
            if (character != null)
            {
                _isTroopEmpty = false;
                _nameText = character.Name.ToString();
                GameTexts.SetVariable("LEVEL", character.Level);
                _level = GameTexts.FindText("str_level_with_value").ToString();
                _wage = character.TroopWage;
                int playerRank = _parentVM?.PlayerRank ?? 0;
                var troopDef = _parentVM?.Order?.Troops?.FirstOrDefault(t => t.Id == character.StringId);
                if (troopDef != null)
                {
                    _cost = playerRank >= 4 ? troopDef.RecruitGoldCostRank4 : troopDef.RecruitGoldCost;
                }
                else
                {
                    int baseCost = Campaign.Current?.Models.PartyWageModel.GetTroopRecruitmentCost(character, Hero.MainHero).RoundedResultNumber ?? 1000;
                    _cost = playerRank >= 4 ? (int)(baseCost * 0.85f) : baseCost;
                }
                _imageIdentifier = new CharacterImageIdentifierVM(CampaignUIHelper.GetCharacterCode(character));
                _tierIconData = CampaignUIHelper.GetCharacterTierData(character);
                _typeIconData = CampaignUIHelper.GetCharacterTypeData(character);
            }
            else
            {
                _isTroopEmpty = true;
                _nameText = string.Empty;
                _level = string.Empty;
                _wage = 0;
                _cost = 0;
                _imageIdentifier = null;
                _tierIconData = null;
                _typeIconData = null;
            }
        }

        public void ExecuteRecruit()
        {
            if (CanBeRecruited)
            {
                _onRecruit(this);
            }
            else if (IsInCart)
            {
                _onRemoveFromCart(this);
            }
        }

        public void ExecuteRemoveFromCart()
        {
            if (IsInCart)
            {
                _onRemoveFromCart(this);
            }
        }

        public void ExecuteOpenEncyclopedia()
        {
            if (Character != null)
            {
                Campaign.Current?.EncyclopediaManager.GoToLink(Character.EncyclopediaLink);
            }
        }

        public void ExecuteFocus() { }
        public void ExecuteUnfocus() { }

        public void ExecuteBeginHint()
        {
            if (Character != null)
            {
                if (PlayerHasEnoughRelation && CanBeRecruited)
                {
                    InformationManager.ShowTooltip(typeof(CharacterObject), Character);
                    return;
                }

                var list = new List<TooltipProperty>();
                list.Add(new TooltipProperty("", Character.Name.ToString(), 1));
                list.Add(new TooltipProperty("", "", -1));
                GameTexts.SetVariable("LEVEL", Character.Level);
                list.Add(new TooltipProperty("", GameTexts.FindText("str_level_with_value").ToString(), 0));

                if (!PlayerHasEnoughRelation)
                {
                    int reqRank = _parentVM.GetEffectiveRequiredRank(this);
                    list.Add(new TooltipProperty("", BkoText.S("bko_ui_recruit_requires_rank", "Requires Order Rank {REQ_RANK}", ("REQ_RANK", reqRank)), 0));
                }
                else if (!CanBeRecruited && !IsInCart)
                {
                    int daysLeft = _parentVM.GetDaysUntilQuotaReset();
                    string unitType = IsKnight
                        ? BkoText.S("bko_ui_unit_knight", "Knight")
                        : BkoText.S("bko_ui_unit_squire", "Squire");
                    list.Add(new TooltipProperty("", BkoText.S(
                        "bko_ui_recruit_quota_exhausted",
                        "Seasonal {UNIT_TYPE} quota exhausted (renews in {DAYS_LEFT} days)",
                        ("UNIT_TYPE", unitType),
                        ("DAYS_LEFT", daysLeft)), 0));
                }

                InformationManager.ShowTooltip(typeof(List<TooltipProperty>), list);
            }
            else
            {
                if (!PlayerHasEnoughRelation)
                {
                    int reqRank = KnighthoodOrderCampaignBehavior.GetRequiredRankForSlot(Index);
                    MBInformationManager.ShowHint(BkoText.S("bko_ui_recruit_requires_rank_slot", "Requires Order Rank {REQ_RANK} to unlock slot", ("REQ_RANK", reqRank)));
                }
                else
                {
                    int daysLeft = _parentVM.GetDaysUntilQuotaReset();
                    MBInformationManager.ShowHint(BkoText.S("bko_ui_recruit_slot_empty", "Empty slot. New volunteers arrive daily or at seasonal renewal ({DAYS_LEFT} days).", ("DAYS_LEFT", daysLeft)));
                }
            }
        }

        public void ExecuteEndHint()
        {
            MBInformationManager.HideInformations();
        }
    }

    public class OrderRecruitOwnerRowVM : ViewModel
    {
        [DataSourceProperty]
        public OrderRecruitOwnerVM Owner { get; }

        [DataSourceProperty]
        public MBBindingList<OrderRecruitTroopSlotVM> Troops { get; } = new();

        public OrderRecruitOwnerRowVM(OrderRecruitOwnerVM owner)
        {
            Owner = owner;
        }
    }

    public class OrderRecruitmentVM : ViewModel
    {
        private readonly KnighthoodOrderCampaignBehavior _behavior;
        private readonly Settlement _settlement;
        private readonly KnighthoodOrder _order;
        private readonly SettlementChapterData _chapterData;
        private readonly Action _onClose;

        public KnighthoodOrder Order => _order;
        public int PlayerRank => _behavior?.GetPlayerProgressionRank(_order.Id) ?? 0;

        private MBBindingList<OrderRecruitOwnerRowVM> _volunteerList = new();
        private MBBindingList<OrderRecruitTroopSlotVM> _troopsInCart = new();

        private string _titleText = string.Empty;
        private string _doneText = "Done";
        private string _cancelText = "Cancel";
        private string _resetAllText = "Reset";
        private string _recruitAllText = "Recruit All";
        private string _partyWageText = "";
        private string _partySpeedText = "";
        private string _partyCapacityText = "";
        private string _totalCostText = "0";
        private int _totalWealth;
        private int _partyWage;
        private int _partyCapacity;
        private int _currentPartySize;
        private bool _isDoneEnabled;
        private bool _isPartyCapacityWarningEnabled;
        private bool _canRecruitAll;
        private bool _isQuitting;

        private HintViewModel _doneHint = new();
        private HintViewModel _resetHint = new();
        private HintViewModel _partyWageHint = new();
        private HintViewModel _partyCapacityHint = new();
        private BasicTooltipViewModel _partySpeedHint = new();
        private HintViewModel _totalWealthHint = new();
        private HintViewModel _totalCostHint = new();
        private BasicTooltipViewModel _recruitAllHint = new();

        private InputKeyItemVM? _cancelInputKey;
        private InputKeyItemVM? _doneInputKey;
        private InputKeyItemVM? _resetInputKey;
        private InputKeyItemVM? _recruitAllInputKey;

        [DataSourceProperty]
        public MBBindingList<OrderRecruitOwnerRowVM> VolunteerList => _volunteerList;

        [DataSourceProperty]
        public MBBindingList<OrderRecruitTroopSlotVM> TroopsInCart => _troopsInCart;

        [DataSourceProperty]
        public string TitleText
        {
            get => _titleText;
            set
            {
                if (_titleText != value)
                {
                    _titleText = value;
                    OnPropertyChangedWithValue(value, nameof(TitleText));
                }
            }
        }

        [DataSourceProperty]
        public string DoneText
        {
            get => _doneText;
            set { if (_doneText != value) { _doneText = value; OnPropertyChangedWithValue(value, nameof(DoneText)); } }
        }

        [DataSourceProperty]
        public string CancelText
        {
            get => _cancelText;
            set { if (_cancelText != value) { _cancelText = value; OnPropertyChangedWithValue(value, nameof(CancelText)); } }
        }

        [DataSourceProperty]
        public string ResetAllText
        {
            get => _resetAllText;
            set { if (_resetAllText != value) { _resetAllText = value; OnPropertyChangedWithValue(value, nameof(ResetAllText)); } }
        }

        [DataSourceProperty]
        public string RecruitAllText
        {
            get => _recruitAllText;
            set { if (_recruitAllText != value) { _recruitAllText = value; OnPropertyChangedWithValue(value, nameof(RecruitAllText)); } }
        }

        [DataSourceProperty]
        public string PartyWageText
        {
            get => _partyWageText;
            set { if (_partyWageText != value) { _partyWageText = value; OnPropertyChangedWithValue(value, nameof(PartyWageText)); } }
        }

        [DataSourceProperty]
        public string PartySpeedText
        {
            get => _partySpeedText;
            set { if (_partySpeedText != value) { _partySpeedText = value; OnPropertyChangedWithValue(value, nameof(PartySpeedText)); } }
        }

        [DataSourceProperty]
        public string PartyCapacityText
        {
            get => _partyCapacityText;
            set { if (_partyCapacityText != value) { _partyCapacityText = value; OnPropertyChangedWithValue(value, nameof(PartyCapacityText)); } }
        }

        [DataSourceProperty]
        public string TotalCostText
        {
            get => _totalCostText;
            set { if (_totalCostText != value) { _totalCostText = value; OnPropertyChangedWithValue(value, nameof(TotalCostText)); } }
        }

        [DataSourceProperty]
        public int TotalWealth
        {
            get => _totalWealth;
            set { if (_totalWealth != value) { _totalWealth = value; OnPropertyChangedWithValue(value, nameof(TotalWealth)); } }
        }

        [DataSourceProperty]
        public bool IsDoneEnabled
        {
            get => _isDoneEnabled;
            set { if (_isDoneEnabled != value) { _isDoneEnabled = value; OnPropertyChangedWithValue(value, nameof(IsDoneEnabled)); } }
        }

        [DataSourceProperty]
        public bool IsPartyCapacityWarningEnabled
        {
            get => _isPartyCapacityWarningEnabled;
            set { if (_isPartyCapacityWarningEnabled != value) { _isPartyCapacityWarningEnabled = value; OnPropertyChangedWithValue(value, nameof(IsPartyCapacityWarningEnabled)); } }
        }

        [DataSourceProperty]
        public bool CanRecruitAll
        {
            get => _canRecruitAll;
            set { if (_canRecruitAll != value) { _canRecruitAll = value; OnPropertyChangedWithValue(value, nameof(CanRecruitAll)); } }
        }

        [DataSourceProperty]
        public HintViewModel DoneHint
        {
            get => _doneHint;
            set { if (_doneHint != value) { _doneHint = value; OnPropertyChangedWithValue(value, nameof(DoneHint)); } }
        }

        [DataSourceProperty]
        public HintViewModel ResetHint
        {
            get => _resetHint;
            set { if (_resetHint != value) { _resetHint = value; OnPropertyChangedWithValue(value, nameof(ResetHint)); } }
        }

        [DataSourceProperty]
        public HintViewModel PartyWageHint
        {
            get => _partyWageHint;
            set { if (_partyWageHint != value) { _partyWageHint = value; OnPropertyChangedWithValue(value, nameof(PartyWageHint)); } }
        }

        [DataSourceProperty]
        public HintViewModel PartyCapacityHint
        {
            get => _partyCapacityHint;
            set { if (_partyCapacityHint != value) { _partyCapacityHint = value; OnPropertyChangedWithValue(value, nameof(PartyCapacityHint)); } }
        }

        [DataSourceProperty]
        public BasicTooltipViewModel PartySpeedHint
        {
            get => _partySpeedHint;
            set { if (_partySpeedHint != value) { _partySpeedHint = value; OnPropertyChangedWithValue(value, nameof(PartySpeedHint)); } }
        }

        [DataSourceProperty]
        public HintViewModel TotalWealthHint
        {
            get => _totalWealthHint;
            set { if (_totalWealthHint != value) { _totalWealthHint = value; OnPropertyChangedWithValue(value, nameof(TotalWealthHint)); } }
        }

        [DataSourceProperty]
        public HintViewModel TotalCostHint
        {
            get => _totalCostHint;
            set { if (_totalCostHint != value) { _totalCostHint = value; OnPropertyChangedWithValue(value, nameof(TotalCostHint)); } }
        }

        [DataSourceProperty]
        public BasicTooltipViewModel RecruitAllHint
        {
            get => _recruitAllHint;
            set { if (_recruitAllHint != value) { _recruitAllHint = value; OnPropertyChangedWithValue(value, nameof(RecruitAllHint)); } }
        }

        [DataSourceProperty]
        public InputKeyItemVM? CancelInputKey
        {
            get => _cancelInputKey;
            set { if (_cancelInputKey != value) { _cancelInputKey = value; OnPropertyChangedWithValue(value, nameof(CancelInputKey)); } }
        }

        [DataSourceProperty]
        public InputKeyItemVM? DoneInputKey
        {
            get => _doneInputKey;
            set { if (_doneInputKey != value) { _doneInputKey = value; OnPropertyChangedWithValue(value, nameof(DoneInputKey)); } }
        }

        [DataSourceProperty]
        public InputKeyItemVM? ResetInputKey
        {
            get => _resetInputKey;
            set { if (_resetInputKey != value) { _resetInputKey = value; OnPropertyChangedWithValue(value, nameof(ResetInputKey)); } }
        }

        [DataSourceProperty]
        public InputKeyItemVM? RecruitAllInputKey
        {
            get => _recruitAllInputKey;
            set { if (_recruitAllInputKey != value) { _recruitAllInputKey = value; OnPropertyChangedWithValue(value, nameof(RecruitAllInputKey)); } }
        }

        public int GetDaysUntilQuotaReset() => _behavior.GetDaysUntilQuotaReset(_order.Id);

        public OrderRecruitmentVM(KnighthoodOrderCampaignBehavior behavior, Settlement settlement, Action onClose)
        {
            _behavior = behavior;
            _settlement = settlement;
            _onClose = onClose;
            _order = behavior.GetChapterOrder(settlement) ?? throw new InvalidOperationException("No chapter order found for settlement.");
            _chapterData = behavior.GetChapterData(settlement) ?? throw new InvalidOperationException("No chapter data found for settlement.");

            TitleText = BkoText.S("bko_ui_recruit_title", "{ORDER_NAME} — {SETTLEMENT_NAME} Recruitment", ("ORDER_NAME", _order.Name), ("SETTLEMENT_NAME", _settlement.Name));

            CancelInputKey = InputKeyItemVM.CreateFromHotKey(HotKeyManager.GetCategory("GenericPanelGameKeyCategory").GetHotKey("Exit"), true);
            DoneInputKey = InputKeyItemVM.CreateFromHotKey(HotKeyManager.GetCategory("GenericPanelGameKeyCategory").GetHotKey("Confirm"), true);
            ResetInputKey = InputKeyItemVM.CreateFromHotKey(HotKeyManager.GetCategory("GenericPanelGameKeyCategory").GetHotKey("Reset"), true);
            RecruitAllInputKey = InputKeyItemVM.CreateFromHotKey(HotKeyManager.GetCategory("GenericPanelGameKeyCategory").GetHotKey("TakeAll"), true);

            RefreshValues();
            BuildSlots();
            RefreshPartyProperties();
        }

        public override void RefreshValues()
        {
            base.RefreshValues();
            TitleText = BkoText.S("bko_ui_recruit_title", "{ORDER_NAME} — {SETTLEMENT_NAME} Recruitment", ("ORDER_NAME", _order.Name), ("SETTLEMENT_NAME", _settlement.Name));
            DoneText = GameTexts.FindText("str_done").ToString();
            CancelText = GameTexts.FindText("str_party_cancel").ToString();
            ResetAllText = GameTexts.FindText("str_reset_all").ToString();
            RecruitAllText = GameTexts.FindText("str_recruit_all").ToString();
            PartyWageHint = new HintViewModel(GameTexts.FindText("str_weekly_wage"));
            TotalWealthHint = new HintViewModel(GameTexts.FindText("str_wealth"));
            TotalCostHint = new HintViewModel(GameTexts.FindText("str_total_cost"));
            PartyCapacityHint = new HintViewModel();
            ResetHint = new HintViewModel(GameTexts.FindText("str_reset"));
            DoneHint = new HintViewModel();
        }

        private void BuildSlots()
        {
            _volunteerList.Clear();
            _troopsInCart.Clear();

            Hero? preceptor = _behavior.GetOrCreatePreceptor(_settlement, _order);
            int relation = _behavior.GetOrderRelation(_order);
            var ownerVM = new OrderRecruitOwnerVM(preceptor, _order, relation);
            var rowVM = new OrderRecruitOwnerRowVM(ownerVM);

            if (_chapterData.VolunteerTroopIds == null || _chapterData.VolunteerTroopIds.Count < 6)
            {
                _chapterData.VolunteerTroopIds = new List<string>(new string[6] { "", "", "", "", "", "" });
            }

            int playerRank = _behavior.GetPlayerProgressionRank(_order.Id);
            bool isMember = _behavior.HasOrderServiceAccess(_order);

            string knightId = (_order.Troops.Count > 1) ? _order.Troops[1].Id : "steel_lily_knight";

            for (int i = 0; i < 6; i++)
            {
                string troopId = _chapterData.VolunteerTroopIds[i];
                bool isKnight = string.Equals(troopId, knightId, StringComparison.OrdinalIgnoreCase);

                CharacterObject? troopChar = !string.IsNullOrEmpty(troopId)
                    ? MBObjectManager.Instance?.GetObject<CharacterObject>(troopId)
                    : null;

                var slotVM = new OrderRecruitTroopSlotVM(this, troopChar, i, isKnight, OnRecruit, OnRemoveFromCart);
                rowVM.Troops.Add(slotVM);
            }

            _volunteerList.Add(rowVM);
            UpdateSlotStates();
        }

        internal int GetEffectiveRequiredRank(OrderRecruitTroopSlotVM slot)
        {
            int reqRank = KnighthoodOrderCampaignBehavior.GetRequiredRankForSlot(slot.Index);
            if (slot.Character != null)
            {
                var troopDef = _order?.Troops?.FirstOrDefault(t => string.Equals(t.Id, slot.Character.StringId, StringComparison.OrdinalIgnoreCase));
                int troopMinRank = troopDef?.RecruitMinRank ?? (slot.IsKnight ? 3 : 2);
                if (reqRank < troopMinRank)
                {
                    reqRank = troopMinRank;
                }
            }
            else if (slot.IsKnight && reqRank < 3)
            {
                reqRank = 3;
            }
            return reqRank;
        }

        private void UpdateSlotStates()
        {
            if (_volunteerList.Count == 0) return;
            var troops = _volunteerList[0].Troops;

            int playerRank = _behavior.GetPlayerProgressionRank(_order.Id);
            bool isMember = _behavior.HasOrderServiceAccess(_order);

            int remainingBulwarks = _behavior.GetRemainingBulwarksQuota(_order.Id);
            int remainingKnights = _behavior.GetRemainingKnightsQuota(_order.Id);

            // Sottraiamo le unità già messe nel carrello dalla quota residua della sessione
            int knightsInCart = _troopsInCart.Count(t => t.IsKnight);
            int bulwarksInCart = _troopsInCart.Count(t => !t.IsKnight);

            int effectiveKnightsLeft = Math.Max(0, remainingKnights - knightsInCart);
            int effectiveBulwarksLeft = Math.Max(0, remainingBulwarks - bulwarksInCart);

            foreach (var slot in troops)
            {
                if (slot.IsInCart)
                {
                    slot.IsTroopEmpty = true;
                    slot.CanBeRecruited = false;
                    continue;
                }

                int reqRank = GetEffectiveRequiredRank(slot);
                slot.PlayerHasEnoughRelation = isMember && playerRank >= reqRank;

                if (!slot.PlayerHasEnoughRelation)
                {
                    slot.CanBeRecruited = false;
                }
                else if (slot.Character == null)
                {
                    slot.IsTroopEmpty = true;
                    slot.CanBeRecruited = false;
                }
                else
                {
                    slot.IsTroopEmpty = false;
                    bool hasQuota = slot.IsKnight ? (effectiveKnightsLeft > 0) : (effectiveBulwarksLeft > 0);
                    slot.CanBeRecruited = hasQuota;
                }
            }

            CanRecruitAll = troops.Any(t => t.CanBeRecruited);
        }

        private void OnRecruit(OrderRecruitTroopSlotVM slot)
        {
            if (!slot.CanBeRecruited || slot.Character == null) return;

            slot.IsInCart = true;
            slot.CanBeRecruited = false;
            slot.IsTroopEmpty = true;

            _troopsInCart.Add(slot);

            UpdateSlotStates();
            RefreshPartyProperties();
        }

        private void OnRemoveFromCart(OrderRecruitTroopSlotVM slot)
        {
            if (!_troopsInCart.Contains(slot)) return;

            _troopsInCart.Remove(slot);
            slot.IsInCart = false;
            slot.IsTroopEmpty = false;

            UpdateSlotStates();
            RefreshPartyProperties();
        }

        private void RefreshPartyProperties()
        {
            TotalWealth = Hero.MainHero?.Gold ?? 0;
            int cartCost = _troopsInCart.Sum(t => t.Cost);
            TotalCostText = cartCost.ToString();

            _partyWage = MobileParty.MainParty?.TotalWage ?? 0;
            int cartWage = _troopsInCart.Sum(t => t.Wage);
            PartyWageText = cartWage > 0 ? CampaignUIHelper.GetValueChangeText(_partyWage, cartWage) : _partyWage.ToString();

            int partyLimit = PartyBase.MainParty?.PartySizeLimit ?? 0;
            _currentPartySize = (PartyBase.MainParty?.NumberOfAllMembers ?? 0) + _troopsInCart.Count;
            _partyCapacity = partyLimit;
            IsPartyCapacityWarningEnabled = _currentPartySize > partyLimit;

            GameTexts.SetVariable("LEFT", _currentPartySize.ToString());
            GameTexts.SetVariable("RIGHT", partyLimit.ToString());
            PartyCapacityText = GameTexts.FindText("str_LEFT_over_RIGHT").ToString();
            PartyCapacityHint.HintText = new TextObject("{=!}" + (PartyBase.MainParty != null ? PartyBase.MainParty.PartySizeLimitExplainer.GetExplanations() : ""));

            PartySpeedText = MobileParty.MainParty?.Speed.ToString("0.0") ?? "0.0";
            PartySpeedHint = new BasicTooltipViewModel(() => CampaignUIHelper.GetPartySpeedTooltip(considerArmySpeed: false));

            IsDoneEnabled = _troopsInCart.Count > 0 && cartCost <= TotalWealth;
            DoneHint.HintText = cartCost > TotalWealth
                ? GameTexts.FindText("str_warning_you_dont_have_enough_money")
                : BkoText.T("bko_ui_recruit_confirm", "Confirm recruitment");
        }

        public void ExecuteRecruitAll()
        {
            if (_volunteerList.Count == 0) return;
            var troops = _volunteerList[0].Troops.ToList();
            foreach (var t in troops)
            {
                if (t.CanBeRecruited)
                {
                    OnRecruit(t);
                }
            }
        }

        public void ExecuteReset()
        {
            for (int i = _troopsInCart.Count - 1; i >= 0; i--)
            {
                OnRemoveFromCart(_troopsInCart[i]);
            }
        }

        public void ExecuteDone()
        {
            if (_troopsInCart.Count == 0)
            {
                Deactivate();
                return;
            }

            int totalCost = _troopsInCart.Sum(t => t.Cost);
            if (totalCost > (Hero.MainHero?.Gold ?? 0)) return;

            if (_currentPartySize > _partyCapacity)
            {
                string text = GameTexts.FindText("str_party_over_limit_troops").ToString();
                InformationManager.ShowInquiry(new InquiryData(
                    new TextObject("{=uJro3Bua}Over Limit").ToString(),
                    text,
                    isAffirmativeOptionShown: true,
                    isNegativeOptionShown: true,
                    GameTexts.FindText("str_yes").ToString(),
                    GameTexts.FindText("str_no").ToString(),
                    CommitRecruitment,
                    null));
                return;
            }

            CommitRecruitment();
        }

        private void CommitRecruitment()
        {
            int totalCost = _troopsInCart.Sum(t => t.Cost);
            if (totalCost > (Hero.MainHero?.Gold ?? 0)) return;

            var party = MobileParty.MainParty;
            if (party == null) return;

            foreach (var slot in _troopsInCart)
            {
                if (slot.Character != null)
                {
                    party.MemberRoster.AddToCounts(slot.Character, 1);
                    CampaignEventDispatcher.Instance?.OnUnitRecruited(slot.Character, 1);

                    // Svuota lo slot del capitolo
                    if (_chapterData.VolunteerTroopIds != null && slot.Index >= 0 && slot.Index < _chapterData.VolunteerTroopIds.Count)
                    {
                        _chapterData.VolunteerTroopIds[slot.Index] = string.Empty;
                    }

                    // Consuma la quota stagionale dell'ordine
                    _behavior.ConsumeRequisitionQuota(_order.Id, slot.IsKnight, 1);
                }
            }

            if (totalCost > 0 && Hero.MainHero != null)
            {
                GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, totalCost, true);
                MBTextManager.SetTextVariable("GOLD_AMOUNT", totalCost);
                InformationManager.DisplayMessage(new InformationMessage(
                    GameTexts.FindText("str_gold_removed_with_icon").ToString(),
                    "event:/ui/notification/coins_negative"));
            }

            Deactivate();
        }

        public void ExecuteForceQuit()
        {
            if (_isQuitting) return;
            _isQuitting = true;

            if (_troopsInCart.Count > 0)
            {
                InformationManager.ShowInquiry(new InquiryData(
                    GameTexts.FindText("str_quit").ToString(),
                    GameTexts.FindText("str_quit_question").ToString(),
                    isAffirmativeOptionShown: true,
                    isNegativeOptionShown: true,
                    GameTexts.FindText("str_yes").ToString(),
                    GameTexts.FindText("str_no").ToString(),
                    () =>
                    {
                        ExecuteReset();
                        _isQuitting = false;
                        Deactivate();
                    },
                    () =>
                    {
                        _isQuitting = false;
                    }), pauseGameActiveState: true);
            }
            else
            {
                Deactivate();
            }
        }

        public void Deactivate()
        {
            ExecuteReset();
            _onClose?.Invoke();
        }

        public override void OnFinalize()
        {
            base.OnFinalize();
            CancelInputKey?.OnFinalize();
            DoneInputKey?.OnFinalize();
            ResetInputKey?.OnFinalize();
            RecruitAllInputKey?.OnFinalize();
        }
    }
}
