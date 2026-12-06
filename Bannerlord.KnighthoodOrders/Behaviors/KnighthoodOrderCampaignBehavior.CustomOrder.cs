using System;
using System.Collections.Generic;
using System.Linq;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;
using TaleWorlds.ScreenSystem;

namespace Bannerlord.KnighthoodOrders.Behaviors
{
    public partial class KnighthoodOrderCampaignBehavior
    {
        private CustomOrderData? _customOrder;

        public bool HasCustomOrder => _customOrder != null;
        public CustomOrderData? CustomOrder => _customOrder;

        public bool IsPlayerCustomOrder(string? orderId)
        {
            return _customOrder != null &&
                   !string.IsNullOrWhiteSpace(orderId) &&
                   string.Equals(orderId, CustomOrderConstants.OrderId, StringComparison.OrdinalIgnoreCase);
        }

        public bool IsPlayerCustomOrder(KnighthoodOrder? order)
        {
            return order != null && order.IsCustomPlayerOrder;
        }

        public bool HasOrderServiceAccess(KnighthoodOrder? order)
        {
            if (order == null) return false;
            return IsPlayerCustomOrder(order) || IsMember(order.Id);
        }

        public int CountCustomOrderChapters()
        {
            return _chapters.Values.Count(c =>
                c != null && string.Equals(c.OrderId, CustomOrderConstants.OrderId, StringComparison.OrdinalIgnoreCase));
        }

        public bool CanFoundCustomOrderInSettlement(Settlement? settlement, out string failureReason)
        {
            failureReason = string.Empty;
            if (_customOrder != null)
            {
                failureReason = BkoText.S("bko_cko_fail_already_founded", "You have already founded your personal knighthood order.");
                return false;
            }
            if (settlement == null || (!settlement.IsTown && !settlement.IsCastle))
            {
                failureReason = BkoText.S("bko_cko_fail_settlement", "Must be in a town or castle.");
                return false;
            }
            if (settlement.OwnerClan != Clan.PlayerClan)
            {
                failureReason = BkoText.S("bko_cko_fail_not_owner", "You must own this settlement.");
                return false;
            }
            if (HasChapterOrBuilding(settlement))
            {
                failureReason = BkoText.S("bko_cko_fail_has_chapter", "This settlement already hosts a chapter.");
                return false;
            }
            int gold = Hero.MainHero?.Gold ?? 0;
            if (gold < CustomOrderConstants.FoundingGoldCost)
            {
                failureReason = BkoText.S("bko_cko_fail_gold", "{COST} gold required.", ("COST", CustomOrderConstants.FoundingGoldCost));
                return false;
            }
            return true;
        }

        public void PromptAndFoundCustomOrder(Settlement settlement)
        {
            if (!CanFoundCustomOrderInSettlement(settlement, out string reason))
            {
                InformationManager.DisplayMessage(new InformationMessage($"[Knighthood Orders] {reason}", Color.FromUint(0xFFFF5555)));
                return;
            }

            string defaultName = BkoText.S("bko_cko_default_order_name", "Order of {CLAN_NAME}",
                ("CLAN_NAME", Clan.PlayerClan?.Name?.ToString() ?? "the Vanguard"));

            InformationManager.ShowTextInquiry(new TextInquiryData(
                BkoText.S("bko_cko_name_prompt_title", "Found Personal Knighthood Order"),
                BkoText.S("bko_cko_name_prompt_desc", "Choose the name of your clan's personal knighthood order:"),
                true,
                true,
                BkoText.S("bko_cko_continue", "Continue"),
                BkoText.S("bko_cancel", "Cancel"),
                orderName =>
                {
                    if (string.IsNullOrWhiteSpace(orderName)) return;
                    PromptCultureAndFoundCustomOrder(settlement, orderName.Trim());
                },
                null,
                false,
                text => text != null && text.Trim().Length >= 3
                    ? new Tuple<bool, string>(true, string.Empty)
                    : new Tuple<bool, string>(false, BkoText.S("bko_cko_name_too_short", "Name must be at least 3 characters.")),
                defaultInputText: defaultName));
        }

        private void PromptCultureAndFoundCustomOrder(Settlement settlement, string orderName)
        {
            var cultureIds = new[] { "empire", "vlandia", "sturgia", "battania", "khuzait", "aserai" };
            var elements = new List<InquiryElement>();
            foreach (string cid in cultureIds)
            {
                CultureObject? culture = MBObjectManager.Instance?.GetObject<CultureObject>(cid);
                if (culture == null) continue;
                elements.Add(new InquiryElement(cid, culture.Name.ToString(), null, true, string.Empty));
            }

            if (elements.Count == 0)
            {
                FoundCustomOrder(settlement, orderName, "empire");
                ReturnToSettlementMenu();
                return;
            }

            MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
                BkoText.S("bko_cko_culture_prompt_title", "Order Martial Tradition"),
                BkoText.S("bko_cko_culture_prompt_desc", "Select the starting cultural tradition and starter gear for {ORDER_NAME}:", ("ORDER_NAME", orderName)),
                elements,
                true,
                1,
                1,
                BkoText.S("bko_cko_found_confirm", "Found Order"),
                BkoText.S("bko_cancel", "Cancel"),
                selected =>
                {
                    if (selected == null || selected.Count == 0) return;
                    string chosenCulture = selected[0].Identifier as string ?? "empire";
                    if (FoundCustomOrder(settlement, orderName, chosenCulture))
                    {
                        ReturnToSettlementMenu();
                    }
                },
                null));
        }

        public bool FoundCustomOrder(Settlement settlement, string orderName, string cultureId)
        {
            if (!CanFoundCustomOrderInSettlement(settlement, out string reason))
            {
                InformationManager.DisplayMessage(new InformationMessage($"[Knighthood Orders] {reason}", Color.FromUint(0xFFFF5555)));
                return false;
            }

            string defaultBanner = Clan.PlayerClan?.Banner?.Serialize() ?? string.Empty;
            _customOrder = CustomOrderRuntimeService.CreateInitialOrder(orderName, cultureId, defaultBanner, settlement);
            CustomOrderRuntimeService.ApplyOrReset(_customOrder);

            KnighthoodOrder? order = KnighthoodOrderManager.Instance.GetOrderById(CustomOrderConstants.OrderId);
            if (order == null)
            {
                _customOrder = null;
                CustomOrderRuntimeService.ApplyOrReset(null);
                return false;
            }

            GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, CustomOrderConstants.FoundingGoldCost);
            if (!FoundChapter(settlement, order, isStartingChapter: false, bypassChapterCardLimit: true))
            {
                GiveGoldAction.ApplyBetweenCharacters(null, Hero.MainHero, CustomOrderConstants.FoundingGoldCost);
                _customOrder = null;
                CustomOrderRuntimeService.ApplyOrReset(null);
                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S("bko_cko_found_chapter_failed", "[Knighthood Orders] Could not establish the initial chapterhouse in {SETTLEMENT_NAME}.",
                        ("SETTLEMENT_NAME", settlement.Name)),
                    Color.FromUint(0xFFFF5555)));
                return false;
            }

            CampaignDiagnosticsLogger.Log("custom_order_founded", new
            {
                order_name = _customOrder.OrderName,
                culture_id = _customOrder.CultureId,
                settlement_id = settlement.StringId
            });

            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S("bko_cko_founded_msg", "[Knighthood Orders] You founded your personal order '{ORDER_NAME}' in {SETTLEMENT_NAME}!",
                    ("ORDER_NAME", _customOrder.OrderName), ("SETTLEMENT_NAME", settlement.Name)),
                Color.FromUint(0xFF33CC33)));

            return true;
        }

        public void OpenCustomOrderBannerEditor(Action? onClosed = null)
        {
            if (_customOrder == null) return;
            CharacterObject? previewChar = MBObjectManager.Instance?.GetObject<CharacterObject>(CustomOrderConstants.KnightTroopId)
                                           ?? CharacterObject.PlayerCharacter;
            if (previewChar == null) return;

            string currentCode = !string.IsNullOrWhiteSpace(_customOrder.BannerCode)
                ? _customOrder.BannerCode
                : (Clan.PlayerClan?.Banner?.Serialize() ?? string.Empty);

            var bannerCopy = string.IsNullOrWhiteSpace(currentCode) ? Banner.CreateRandomBanner() : new Banner(currentCode);
            ScreenManager.PushScreen(new CustomOrderBannerScreen(previewChar, bannerCopy, newBannerCode =>
            {
                if (_customOrder == null || string.IsNullOrWhiteSpace(newBannerCode)) return;
                _customOrder.BannerCode = newBannerCode;
                CustomOrderRuntimeService.ApplyOrReset(_customOrder);

                var order = KnighthoodOrderManager.Instance.GetOrderById(CustomOrderConstants.OrderId);
                if (order != null)
                {
                    foreach (var kvp in _chapters)
                    {
                        if (!string.Equals(kvp.Value.OrderId, CustomOrderConstants.OrderId, StringComparison.OrdinalIgnoreCase)) continue;
                        if (string.IsNullOrEmpty(kvp.Value.ActivePatrolPartyId)) continue;
                        var patrol = Campaign.Current?.CampaignObjectManager?.Find<TaleWorlds.CampaignSystem.Party.MobileParty>(kvp.Value.ActivePatrolPartyId);
                        if (patrol != null && patrol.IsActive)
                        {
                            OrderBannerService.ApplyToParty(order, patrol, "cko_banner_edited");
                            patrol.Party?.SetVisualAsDirty();
                        }
                    }
                }

                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S("bko_cko_banner_updated", "[Knighthood Orders] Updated banner and livery for {ORDER_NAME}.",
                        ("ORDER_NAME", _customOrder.OrderName)),
                    Color.FromUint(0xFF33CC33)));
            }, onClosed));
        }

        private void DisbandCustomOrderChapterPatrol(SettlementChapterData? data)
        {
            if (data == null || string.IsNullOrEmpty(data.ActivePatrolPartyId)) return;
            var patrol = Campaign.Current?.CampaignObjectManager?.Find<TaleWorlds.CampaignSystem.Party.MobileParty>(data.ActivePatrolPartyId);
            if (patrol != null && patrol.IsActive)
            {
                DestroyPartyAction.Apply(null, patrol);
            }
            data.ActivePatrolPartyId = null;
            data.PatrolState = ChapterPatrolState.Inactive;
        }

        private bool HandleCustomOrderSettlementLost(Settlement settlement, SettlementChapterData data, KnighthoodOrder order)
        {
            if (!order.IsCustomPlayerOrder) return false;

            DisbandCustomOrderChapterPatrol(data);
            RetireChapterPreceptor(data.PreceptorHero);

            _chapters.Remove(settlement.StringId);
            if (CountCustomOrderChapters() == 0 && _customOrder?.ActiveTraining != null)
            {
                CustomOrderTrainingService.StopTrainingSession(_customOrder, _chapters, returnCompanionToPlayer: true, out _);
            }
            KnighthoodBuildingManager.Instance.RemoveChapterBuildingFromSettlement(settlement);

            InformationManager.DisplayMessage(new InformationMessage(
                BkoText.S("bko_cko_chapter_lost_msg", "[Knighthood Orders] The chapter of {ORDER_NAME} in {SETTLEMENT_NAME} was closed when the holding fell. Your order's traditions and catalog remain preserved.",
                    ("ORDER_NAME", order.Name), ("SETTLEMENT_NAME", settlement.Name)),
                Color.FromUint(0xFFFF8844)));

            return true;
        }
    }
}
