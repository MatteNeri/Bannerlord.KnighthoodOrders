using System;
using System.Collections.Generic;
using System.Linq;
using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Models;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Inventory;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    public sealed class OrderArmoryMarketData : IMarketData
    {
        private readonly Dictionary<string, OrderArmoryItem> _offers = new(StringComparer.OrdinalIgnoreCase);
        private readonly int _playerRank;
        private readonly bool _isCustomPlayerOrder;

        public OrderArmoryMarketData(KnighthoodOrder order, int playerRank)
        {
            _playerRank = playerRank;
            _isCustomPlayerOrder = order.IsCustomPlayerOrder;
            if (order.ArmoryItems != null)
            {
                foreach (var armItem in order.ArmoryItems)
                {
                    _offers[armItem.ItemId] = armItem;
                }
            }
        }

        private int CalculatePurchasePrice(ItemObject item, OrderArmoryItem offer, ItemModifier? modifier)
        {
            float price;
            if (offer.GoldCost > 0)
            {
                price = offer.GoldCost;
            }
            else
            {
                float baseValue = Game.Current?.BasicModels?.ItemValueModel?.CalculateValue(item) ?? item.Value;
                if (modifier != null)
                {
                    baseValue *= modifier.PriceMultiplier;
                }

                if (_isCustomPlayerOrder)
                {
                    // Prevent infinite buy-low/sell-high arbitrage on CKO unlocked catalog items.
                    price = baseValue * 1.05f;
                }
                else
                {
                    float tierMultiplier = offer.MinRank switch
                    {
                        <= 2 => 0.50f,
                        3 => 0.85f,
                        _ => 1.00f
                    };

                    price = baseValue * tierMultiplier;
                }
            }

            if (!_isCustomPlayerOrder && _playerRank >= 4)
            {
                price *= 0.85f;
            }

            return Math.Max(1, (int)Math.Round(price));
        }

        public int GetPrice(ItemObject item, MobileParty tradingParty, bool isSelling, PartyBase merchantParty)
        {
            return GetPrice(new EquipmentElement(item), tradingParty, isSelling, merchantParty);
        }

        public int GetPrice(EquipmentElement itemRosterElement, MobileParty tradingParty, bool isSelling, PartyBase merchantParty)
        {
            ItemObject? item = itemRosterElement.Item;
            if (item != null && _offers.TryGetValue(item.StringId, out var offer))
            {
                int buyPrice = CalculatePurchasePrice(item, offer, itemRosterElement.ItemModifier);
                return isSelling ? Math.Max(1, (int)(buyPrice * 0.5f)) : buyPrice;
            }
            return 0;
        }
    }

    public sealed class OrderArmoryInventoryListener : InventoryListener
    {
        private readonly KnighthoodOrder _order;
        private readonly Settlement _settlement;
        private int _gold = 250000;

        public OrderArmoryInventoryListener(KnighthoodOrder order, Settlement settlement)
        {
            _order = order;
            _settlement = settlement;
        }

        public override int GetGold() => _gold;

        public override TextObject GetTraderName()
        {
            var text = new TextObject("{=bko_armory_trader_name}{ORDER_NAME} Armory");
            text.SetTextVariable("ORDER_NAME", _order.Name);
            return text;
        }

        public override void SetGold(int gold) => _gold = gold;

        public override PartyBase GetOppositeParty() => _settlement?.Party ?? PartyBase.MainParty;

        public override void OnTransaction() { }
    }

    public static class OrderArmoryInventoryManager
    {
        public static void OpenArmory(KnighthoodOrderCampaignBehavior behavior, Settlement settlement, KnighthoodOrder order)
        {
            if (settlement == null || order == null) return;

            // 1. Verifica appartenenza all'ordine (o ordine personale CKO)
            if (!behavior.HasOrderServiceAccess(order))
            {
                var msg = new TextObject("{=bko_armory_not_member}The chapter armory is reserved for members of {ORDER_NAME}. Swear your oath to gain access.");
                msg.SetTextVariable("ORDER_NAME", order.Name);
                MBInformationManager.AddQuickInformation(msg);
                return;
            }

            // 2. Verifica stato relazioni e servizi
            if (behavior.GetOrderRelation(order) < 0 || !behavior.CanAccessChapterServices(order))
            {
                var msg = new TextObject("{=bko_armory_services_suspended}Chapter services are suspended while your relation with the order is negative.");
                MBInformationManager.AddQuickInformation(msg);
                return;
            }

            // 3. Filtro oggetti sbloccati per Rango
            int playerRank = behavior.GetPlayerProgressionRank(order.Id);
            var armoryRoster = new ItemRoster();
            int unlockedCount = 0;

            if (order.ArmoryItems != null)
            {
                foreach (var armItem in order.ArmoryItems)
                {
                    if (armItem.MinRank <= playerRank)
                    {
                        var itemObj = MBObjectManager.Instance.GetObject<ItemObject>(armItem.ItemId);
                        if (itemObj != null)
                        {
                            armoryRoster.AddToCounts(itemObj, 1);
                            unlockedCount++;
                        }
                    }
                }
            }

            if (unlockedCount == 0)
            {
                int minRankNeeded = order.ArmoryItems != null && order.ArmoryItems.Count > 0
                    ? order.ArmoryItems.Min(a => a.MinRank)
                    : 2;
                var msg = new TextObject("{=bko_armory_rank_too_low}Your rank is too low. Reach Rank {MIN_RANK} to purchase chapter arms.");
                msg.SetTextVariable("MIN_RANK", minRankNeeded);
                MBInformationManager.AddQuickInformation(msg);
                return;
            }

            // 4. Apertura diretta dell'InventoryState nativo di Bannerlord in modalità Trade
            // Usiamo un ItemRoster vuoto per il lato destro così il giocatore non vede il proprio inventario esistente e non può vendere merci.
            var playerCartRoster = new ItemRoster();
            var inventoryState = Game.Current.GameStateManager.CreateState<InventoryState>();
            inventoryState.InventoryMode = InventoryScreenHelper.InventoryMode.Trade;
            var inventoryLogic = new InventoryLogic(settlement.Party ?? PartyBase.MainParty);

            var rosterTitle = new TextObject("{=bko_armory_roster_title}{ORDER_NAME} Armory");
            rosterTitle.SetTextVariable("ORDER_NAME", order.Name);

            inventoryLogic.Initialize(
                armoryRoster,
                playerCartRoster,
                PartyBase.MainParty.MemberRoster,
                isTrading: true,
                isSpecialActionsPermitted: true,
                CharacterObject.PlayerCharacter,
                InventoryScreenHelper.InventoryCategoryType.None,
                new OrderArmoryMarketData(order, playerRank),
                useBasePrices: false,
                inventoryState.InventoryMode,
                rosterTitle
            );

            inventoryLogic.SetInventoryListener(new OrderArmoryInventoryListener(order, settlement));
            inventoryState.InventoryLogic = inventoryLogic;
            inventoryState.DoneLogicExtrasDelegate = () =>
            {
                // Trasferisce gli oggetti presenti nel carrello nell'inventario reale del party (inclusi eventuali vecchi equipaggiamenti sostituiti)
                foreach (var element in playerCartRoster)
                {
                    if (element.Amount > 0 && element.EquipmentElement.Item != null)
                    {
                        PartyBase.MainParty.ItemRoster.AddToCounts(element.EquipmentElement, element.Amount);
                    }
                }
                Debug.Print($"[BKO] Armeria del capitolo completata per {order.Name}. Oggetti ritirati/trasferiti: {playerCartRoster.Count}.");
            };

            Game.Current.GameStateManager.PushState(inventoryState);
        }
    }
}
