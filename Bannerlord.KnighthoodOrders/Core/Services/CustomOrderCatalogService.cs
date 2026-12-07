using System;
using System.Collections.Generic;
using System.Linq;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    public static class CustomOrderCatalogService
    {
        private static HashSet<string>? _historicalOrderExclusiveItemIds;

        private static HashSet<string> GetHistoricalOrderExclusiveItemIds()
        {
            if (_historicalOrderExclusiveItemIds != null) return _historicalOrderExclusiveItemIds;

            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var order in KnighthoodOrderManager.Instance.Orders)
            {
                if (order.IsCustomPlayerOrder) continue;
                foreach (var reward in order.InvestitureRewards.Values)
                {
                    if (!string.IsNullOrWhiteSpace(reward.ItemId)) set.Add(reward.ItemId);
                    if (!string.IsNullOrWhiteSpace(reward.SecondaryItemId)) set.Add(reward.SecondaryItemId);
                }
                foreach (var armoryItem in order.ArmoryItems)
                {
                    if (!string.IsNullOrWhiteSpace(armoryItem.ItemId)) set.Add(armoryItem.ItemId);
                }
            }
            _historicalOrderExclusiveItemIds = set;
            return set;
        }

        public static bool IsEquipmentItemType(ItemObject.ItemTypeEnum type)
        {
            return type is ItemObject.ItemTypeEnum.OneHandedWeapon
                or ItemObject.ItemTypeEnum.TwoHandedWeapon
                or ItemObject.ItemTypeEnum.Polearm
                or ItemObject.ItemTypeEnum.Bow
                or ItemObject.ItemTypeEnum.Crossbow
                or ItemObject.ItemTypeEnum.Thrown
                or ItemObject.ItemTypeEnum.Arrows
                or ItemObject.ItemTypeEnum.Bolts
                or ItemObject.ItemTypeEnum.Shield
                or ItemObject.ItemTypeEnum.HeadArmor
                or ItemObject.ItemTypeEnum.BodyArmor
                or ItemObject.ItemTypeEnum.LegArmor
                or ItemObject.ItemTypeEnum.HandArmor
                or ItemObject.ItemTypeEnum.Cape
                or ItemObject.ItemTypeEnum.Horse
                or ItemObject.ItemTypeEnum.HorseHarness;
        }

        public static bool IsItemCompatibleWithSlot(ItemObject item, EquipmentIndex slot)
        {
            if (item == null) return false;
            return slot switch
            {
                EquipmentIndex.WeaponItemBeginSlot or EquipmentIndex.Weapon1 or EquipmentIndex.Weapon2 or EquipmentIndex.Weapon3
                    => item.ItemType is ItemObject.ItemTypeEnum.OneHandedWeapon
                        or ItemObject.ItemTypeEnum.TwoHandedWeapon
                        or ItemObject.ItemTypeEnum.Polearm
                        or ItemObject.ItemTypeEnum.Bow
                        or ItemObject.ItemTypeEnum.Crossbow
                        or ItemObject.ItemTypeEnum.Thrown
                        or ItemObject.ItemTypeEnum.Arrows
                        or ItemObject.ItemTypeEnum.Bolts
                        or ItemObject.ItemTypeEnum.Shield
                        && !item.ItemFlags.HasAnyFlag(ItemFlags.DropOnWeaponChange | ItemFlags.DropOnAnyAction),
                EquipmentIndex.Head => item.ItemType == ItemObject.ItemTypeEnum.HeadArmor,
                EquipmentIndex.Body => item.ItemType == ItemObject.ItemTypeEnum.BodyArmor,
                EquipmentIndex.Leg => item.ItemType == ItemObject.ItemTypeEnum.LegArmor,
                EquipmentIndex.Gloves => item.ItemType == ItemObject.ItemTypeEnum.HandArmor,
                EquipmentIndex.Cape => item.ItemType == ItemObject.ItemTypeEnum.Cape,
                EquipmentIndex.ArmorItemEndSlot => item.ItemType == ItemObject.ItemTypeEnum.Horse,
                EquipmentIndex.HorseHarness => item.ItemType == ItemObject.ItemTypeEnum.HorseHarness,
                _ => false
            };
        }

        public static bool CanDeliverAsPrototype(EquipmentElement element, CustomOrderData data, out string reason)
        {
            reason = string.Empty;
            ItemObject? item = element.Item;
            if (item == null || item == DefaultItems.Trash || !item.IsReady)
            {
                reason = BkoText.S("bko_cko_proto_invalid", "Item is not valid.");
                return false;
            }
            if (element.IsQuestItem)
            {
                reason = BkoText.S("bko_cko_proto_quest", "Quest items cannot be used as prototypes.");
                return false;
            }
            if (!IsEquipmentItemType(item.ItemType))
            {
                reason = BkoText.S("bko_cko_proto_not_equip", "Only weapons, armor, shields, mounts, and harnesses can be registered.");
                return false;
            }
            if (item.IsCivilian && !item.IsCraftedByPlayer && item.ItemType is ItemObject.ItemTypeEnum.BodyArmor or ItemObject.ItemTypeEnum.HeadArmor or ItemObject.ItemTypeEnum.LegArmor or ItemObject.ItemTypeEnum.HandArmor or ItemObject.ItemTypeEnum.Cape)
            {
                // Allow civilian armor only if it actually has positive armor protection (some OSA civilian/tabard pieces have armor > 0)
                if ((item.ArmorComponent?.BodyArmor ?? 0) <= 0 && (item.ArmorComponent?.HeadArmor ?? 0) <= 0 &&
                    (item.ArmorComponent?.LegArmor ?? 0) <= 0 && (item.ArmorComponent?.ArmArmor ?? 0) <= 0)
                {
                    reason = BkoText.S("bko_cko_proto_civilian", "Civilian garments without armor cannot be registered.");
                    return false;
                }
            }
            if (GetHistoricalOrderExclusiveItemIds().Contains(item.StringId) ||
                item.StringId.StartsWith("bko_", StringComparison.OrdinalIgnoreCase))
            {
                reason = BkoText.S("bko_cko_proto_historical", "Exclusive relics and arms of historical orders cannot be copied.");
                return false;
            }
            if (IsUnlockedInOrderCatalog(item, data))
            {
                reason = BkoText.S("bko_cko_proto_already", "Already unlocked in the order catalog.");
                return false;
            }
            return true;
        }

        public static bool IsBaseCulturalCatalogItem(ItemObject? item, string? cultureId)
        {
            if (item == null || item == DefaultItems.Trash || !item.IsReady) return false;
            if (item.NotMerchandise || item.IsCraftedByPlayer) return false;
            if (!IsEquipmentItemType(item.ItemType)) return false;

            if (GetHistoricalOrderExclusiveItemIds().Contains(item.StringId) ||
                item.StringId.StartsWith("bko_", StringComparison.OrdinalIgnoreCase) ||
                item.StringId.StartsWith("bandit_", StringComparison.OrdinalIgnoreCase) ||
                item.StringId.StartsWith("peasant_", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (item.ItemType == ItemObject.ItemTypeEnum.Horse)
            {
                if (!item.HasHorseComponent || item.HorseComponent == null || !item.HorseComponent.IsMount || !item.IsMountable || item.HorseComponent.IsLiveStock)
                    return false;
                if (item.ItemCategory == DefaultItemCategories.PackAnimal)
                    return false;
            }

            if (item.IsCivilian && item.ItemType is ItemObject.ItemTypeEnum.BodyArmor or ItemObject.ItemTypeEnum.HeadArmor or ItemObject.ItemTypeEnum.LegArmor or ItemObject.ItemTypeEnum.HandArmor or ItemObject.ItemTypeEnum.Cape)
            {
                if ((item.ArmorComponent?.BodyArmor ?? 0) <= 0 && (item.ArmorComponent?.HeadArmor ?? 0) <= 0 &&
                    (item.ArmorComponent?.LegArmor ?? 0) <= 0 && (item.ArmorComponent?.ArmArmor ?? 0) <= 0)
                {
                    return false;
                }
            }

            int tier = (int)item.Tier + 1;
            if (tier > 4) return false;

            bool allowTier1Slot = item.ItemType is ItemObject.ItemTypeEnum.Arrows
                or ItemObject.ItemTypeEnum.Bolts
                or ItemObject.ItemTypeEnum.Horse
                or ItemObject.ItemTypeEnum.HorseHarness
                or ItemObject.ItemTypeEnum.LegArmor
                or ItemObject.ItemTypeEnum.HandArmor;

            if (!allowTier1Slot && tier < 2) return false;

            if (tier == 1 && item.ItemType is ItemObject.ItemTypeEnum.LegArmor or ItemObject.ItemTypeEnum.HandArmor)
            {
                int armorVal = (item.ArmorComponent?.LegArmor ?? 0) + (item.ArmorComponent?.ArmArmor ?? 0);
                if (armorVal < 4) return false;
            }

            string normalizedOrderCulture = string.IsNullOrWhiteSpace(cultureId) ? "empire" : cultureId!.Trim();
            string itemCulture = item.Culture?.StringId ?? string.Empty;
            if (string.Equals(itemCulture, normalizedOrderCulture, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // Include essential generic/neutral items (ammo, basic harnesses, basic gloves/boots, shields) so no culture has empty utility slots
            bool isNeutralOrEmptyCulture = string.IsNullOrEmpty(itemCulture) ||
                                           string.Equals(itemCulture, "neutral_culture", StringComparison.OrdinalIgnoreCase);
            if (!isNeutralOrEmptyCulture) return false;

            return item.ItemType is ItemObject.ItemTypeEnum.Arrows
                or ItemObject.ItemTypeEnum.Bolts
                or ItemObject.ItemTypeEnum.HorseHarness
                or ItemObject.ItemTypeEnum.HandArmor
                or ItemObject.ItemTypeEnum.LegArmor
                || (item.ItemType == ItemObject.ItemTypeEnum.Shield && tier >= 2);
        }

        public static bool IsUnlockedInOrderCatalog(ItemObject? item, CustomOrderData? data)
        {
            if (item == null || data == null) return false;
            if (data.Catalog.ContainsKey(item.StringId)) return true;
            return IsBaseCulturalCatalogItem(item, data.CultureId);
        }

        public static List<(ItemObject Item, CustomOrderCatalogEntry? Entry, bool IsCulturalBase)> GetAvailableCatalogItems(CustomOrderData data)
        {
            var result = new List<(ItemObject Item, CustomOrderCatalogEntry? Entry, bool IsCulturalBase)>();
            if (data == null) return result;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var entry in data.Catalog.Values)
            {
                var item = CustomOrderRuntimeService.ResolveCatalogItem(data, entry.ItemId);
                if (item == null || !seen.Add(item.StringId)) continue;
                bool isBase = IsBaseCulturalCatalogItem(item, data.CultureId);
                result.Add((item, entry, isBase));
            }

            var allItems = MBObjectManager.Instance?.GetObjectTypeList<ItemObject>();
            if (allItems != null)
            {
                for (int i = 0; i < allItems.Count; i++)
                {
                    ItemObject item = allItems[i];
                    if (item == null || seen.Contains(item.StringId)) continue;
                    if (!IsBaseCulturalCatalogItem(item, data.CultureId)) continue;
                    if (seen.Add(item.StringId))
                    {
                        result.Add((item, null, true));
                    }
                }
            }

            return result;
        }

        public static bool DeliverPrototype(CustomOrderData data, ItemRoster partyRoster, EquipmentElement element, out string feedback)
        {
            if (data == null || partyRoster == null)
            {
                feedback = "Invalid state.";
                return false;
            }
            if (!CanDeliverAsPrototype(element, data, out string reason))
            {
                feedback = reason;
                return false;
            }
            if (partyRoster.FindIndexOfElement(element) < 0)
            {
                feedback = BkoText.S("bko_cko_proto_missing_inv", "Item not found in party inventory.");
                return false;
            }

            partyRoster.AddToCounts(element, -1);
            data.Catalog[element.Item.StringId] = new CustomOrderCatalogEntry
            {
                ItemId = element.Item.StringId,
                ItemRef = element.Item,
                QualityTier = 0,
                UnlockedAt = CampaignTime.Now
            };

            CustomOrderRuntimeService.ApplyOrReset(data);

            feedback = BkoText.S("bko_cko_proto_delivered", "Unlocked '{ITEM_NAME}' in {ORDER_NAME}'s armory catalog.",
                ("ITEM_NAME", element.Item.Name), ("ORDER_NAME", data.OrderName));
            return true;
        }

        public static int GetActiveMaxChapterTier(IReadOnlyDictionary<string, SettlementChapterData> chapters)
        {
            if (chapters == null) return 0;
            int max = 0;
            foreach (var ch in chapters.Values)
            {
                if (ch != null &&
                    string.Equals(ch.OrderId, CustomOrderConstants.OrderId, StringComparison.OrdinalIgnoreCase) &&
                    ch.ChapterTier > max)
                {
                    max = ch.ChapterTier;
                }
            }
            return max;
        }

        public static int GetMaxChapterTier(IReadOnlyDictionary<string, SettlementChapterData> chapters)
        {
            return Math.Max(1, GetActiveMaxChapterTier(chapters));
        }

        public static int GetMaxAllowedItemTierForChapter(int maxChapterTier)
        {
            return maxChapterTier switch
            {
                <= 1 => 4,
                2 => 5,
                _ => 99
            };
        }

        public static int GetMaxAllowedItemTierForTroop(CustomOrderTroopProfile? profile)
            => CustomOrderRuntimeService.GetTroopTierForLevel(profile?.Level ?? 16) + 1;

        public static int GetEffectiveMaxItemTier(int maxChapterTier, CustomOrderTroopProfile? profile)
            => Math.Min(GetMaxAllowedItemTierForChapter(maxChapterTier), GetMaxAllowedItemTierForTroop(profile));

        public static bool CanEquipInSlot(
            ItemObject item,
            EquipmentIndex slot,
            int maxChapterTier,
            CustomOrderTroopProfile profile,
            out string message,
            out bool isHardBlock)
        {
            message = string.Empty;
            isHardBlock = false;

            if (!IsItemCompatibleWithSlot(item, slot))
            {
                isHardBlock = true;
                message = BkoText.S("bko_cko_slot_incompatible", "Incompatible with this equipment slot.");
                return false;
            }

            int itemTier = (int)item.Tier + 1; // ItemTiers enum: Tier1=0..Tier6=5
            int maxItemTier = GetMaxAllowedItemTierForChapter(maxChapterTier);
            if (itemTier > maxItemTier)
            {
                isHardBlock = true;
                int reqChapTier = itemTier <= 5 ? 2 : 3;
                message = BkoText.S("bko_cko_requires_chapter_tier", "Requires Chapter Tier {REQ_TIER} to equip Tier {ITEM_TIER} gear.",
                    ("REQ_TIER", reqChapTier), ("ITEM_TIER", itemTier));
                return false;
            }

            int troopTier = CustomOrderRuntimeService.GetTroopTierForLevel(profile.Level);
            int maxTroopItemTier = GetMaxAllowedItemTierForTroop(profile);
            if (itemTier > maxTroopItemTier)
            {
                isHardBlock = true;
                int reqTroopTier = Math.Max(1, itemTier - 1);
                message = BkoText.S("bko_cko_requires_troop_tier",
                    "Requires Troop Tier {REQ_TIER} (currently T{CURR_TIER}) to equip Tier {ITEM_TIER} gear.",
                    ("REQ_TIER", reqTroopTier), ("CURR_TIER", troopTier), ("ITEM_TIER", itemTier));
                return false;
            }

            if (item.RelevantSkill != null && item.Difficulty > 0)
            {
                int troopSkill = profile.Skills.TryGetValue(item.RelevantSkill.StringId, out int s) ? s : 0;
                if (troopSkill < item.Difficulty)
                {
                    isHardBlock = true;
                    message = BkoText.S("bko_cko_requires_skill",
                        "Requires {SKILL} {REQ} (troop has {CURR}).",
                        ("SKILL", item.RelevantSkill.Name), ("REQ", item.Difficulty), ("CURR", troopSkill));
                    return false;
                }
            }

            return true;
        }

        public static int CalculateReequipGoldCost(ItemObject item, CustomOrderTroopRole role)
        {
            if (item == null) return 0;
            int baseVal = Math.Max(100, item.Value);
            float roleMult = role == CustomOrderTroopRole.Knight ? 1.5f : 1.0f;
            float craftedMult = item.IsCraftedByPlayer ? 1.35f : 1.0f;
            int cost = (int)Math.Round(Math.Min(45000f, baseVal * 0.65f * roleMult * craftedMult));
            return Math.Max(150, cost);
        }

        public static int CalculateReequipDays(ItemObject item, CustomOrderTroopRole role)
        {
            if (item == null) return 1;
            int tier = Math.Max(1, (int)item.Tier + 1);
            int days = Math.Max(1, tier / 2 + (role == CustomOrderTroopRole.Knight ? 1 : 0));
            if (item.IsCraftedByPlayer) days += 1;
            return Math.Min(7, days);
        }

        public static bool QueueReequipItem(
            CustomOrderData data,
            CustomOrderTroopRole role,
            EquipmentIndex slot,
            ItemObject item,
            int maxChapterTier,
            out string feedback)
        {
            if (data == null || item == null)
            {
                feedback = "Invalid parameters.";
                return false;
            }

            CustomOrderTroopProfile profile = role == CustomOrderTroopRole.Knight ? data.KnightProfile : data.SquireProfile;
            if (!CanEquipInSlot(item, slot, maxChapterTier, profile, out string msg, out bool hardBlock) && hardBlock)
            {
                feedback = msg;
                return false;
            }

            int cost = CalculateReequipGoldCost(item, role);
            if ((Hero.MainHero?.Gold ?? 0) < cost)
            {
                feedback = BkoText.S("bko_cko_reequip_no_gold", "Not enough gold ({COST} required).", ("COST", cost));
                return false;
            }

            int days = CalculateReequipDays(item, role);
            TaleWorlds.CampaignSystem.Actions.GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, cost);

            data.PendingReequips.RemoveAll(p => p.Role == role && p.EquipmentSlotIndex == (int)slot);
            data.PendingReequips.Add(new CustomOrderPendingReequip
            {
                Role = role,
                EquipmentSlotIndex = (int)slot,
                TargetItemId = item.StringId,
                CompletionTime = CampaignTime.DaysFromNow(days),
                GoldPaid = cost
            });

            feedback = BkoText.S("bko_cko_reequip_queued", "Commissioned '{ITEM_NAME}' for {ROLE} ({DAYS} day(s), {COST} gold).",
                ("ITEM_NAME", item.Name),
                ("ROLE", profile.Name),
                ("DAYS", days),
                ("COST", cost));
            return true;
        }

        public static void ClearSlotImmediate(CustomOrderData data, CustomOrderTroopRole role, EquipmentIndex slot)
        {
            if (data == null) return;
            CustomOrderTroopProfile profile = role == CustomOrderTroopRole.Knight ? data.KnightProfile : data.SquireProfile;
            profile.EquipmentSlots.Remove((int)slot);
            data.PendingReequips.RemoveAll(p => p.Role == role && p.EquipmentSlotIndex == (int)slot);
            CustomOrderRuntimeService.ApplyOrReset(data);
        }

        public static bool CommitReequipBatch(
            CustomOrderData data,
            IReadOnlyList<(CustomOrderTroopRole Role, EquipmentIndex Slot, ItemObject? TargetItem)> changes,
            int maxChapterTier,
            out int totalGoldPaid,
            out int queuedCount,
            out int clearedCount,
            out string feedback)
        {
            totalGoldPaid = 0;
            queuedCount = 0;
            clearedCount = 0;

            if (data == null || changes == null || changes.Count == 0)
            {
                feedback = BkoText.S("bko_cko_cart_empty_commit", "No staged changes to confirm.");
                return false;
            }

            // Atomic validation pass before deducting any gold or mutating order state
            int requiredGold = 0;
            var validated = new List<(CustomOrderTroopRole Role, EquipmentIndex Slot, ItemObject? TargetItem, int Cost, int Days)>(changes.Count);

            foreach (var change in changes)
            {
                CustomOrderTroopProfile profile = change.Role == CustomOrderTroopRole.Knight ? data.KnightProfile : data.SquireProfile;
                if (change.TargetItem == null)
                {
                    validated.Add((change.Role, change.Slot, null, 0, 0));
                    continue;
                }

                if (!CanEquipInSlot(change.TargetItem, change.Slot, maxChapterTier, profile, out string msg, out bool hardBlock) && hardBlock)
                {
                    feedback = $"{change.TargetItem.Name}: {msg}";
                    return false;
                }

                int cost = CalculateReequipGoldCost(change.TargetItem, change.Role);
                int days = CalculateReequipDays(change.TargetItem, change.Role);
                requiredGold += cost;
                validated.Add((change.Role, change.Slot, change.TargetItem, cost, days));
            }

            int playerGold = Hero.MainHero?.Gold ?? 0;
            if (playerGold < requiredGold)
            {
                feedback = BkoText.S("bko_cko_reequip_no_gold", "Not enough gold ({COST} required).", ("COST", requiredGold));
                return false;
            }

            if (requiredGold > 0)
            {
                TaleWorlds.CampaignSystem.Actions.GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, requiredGold);
            }

            foreach (var entry in validated)
            {
                CustomOrderTroopProfile profile = entry.Role == CustomOrderTroopRole.Knight ? data.KnightProfile : data.SquireProfile;
                data.PendingReequips.RemoveAll(p => p.Role == entry.Role && p.EquipmentSlotIndex == (int)entry.Slot);

                if (entry.TargetItem == null)
                {
                    profile.EquipmentSlots.Remove((int)entry.Slot);
                    clearedCount++;
                }
                else
                {
                    data.PendingReequips.Add(new CustomOrderPendingReequip
                    {
                        Role = entry.Role,
                        EquipmentSlotIndex = (int)entry.Slot,
                        TargetItemId = entry.TargetItem.StringId,
                        CompletionTime = CampaignTime.DaysFromNow(entry.Days),
                        GoldPaid = entry.Cost
                    });
                    queuedCount++;
                }
            }

            if (clearedCount > 0)
            {
                CustomOrderRuntimeService.ApplyOrReset(data);
            }

            totalGoldPaid = requiredGold;
            if (queuedCount > 0 && clearedCount > 0)
            {
                feedback = BkoText.S("bko_cko_cart_committed_mixed", "Confirmed {QUEUED} commission(s) and {CLEARED} slot removal(s) ({COST} gold).",
                    ("QUEUED", queuedCount), ("CLEARED", clearedCount), ("COST", requiredGold));
            }
            else if (queuedCount > 0)
            {
                feedback = BkoText.S("bko_cko_cart_committed_queued", "Confirmed {QUEUED} equipment commission(s) ({COST} gold).",
                    ("QUEUED", queuedCount), ("COST", requiredGold));
            }
            else
            {
                feedback = BkoText.S("bko_cko_cart_committed_cleared", "Confirmed {CLEARED} slot removal(s).",
                    ("CLEARED", clearedCount));
            }
            return true;
        }

        public static void ProcessDailyPendingReequips(CustomOrderData? data)
        {
            if (data == null || data.PendingReequips.Count == 0) return;

            var completed = data.PendingReequips.Where(p => p.CompletionTime.IsPast).ToList();
            if (completed.Count == 0) return;

            foreach (var orderItem in completed)
            {
                data.PendingReequips.Remove(orderItem);
                CustomOrderTroopProfile profile = orderItem.Role == CustomOrderTroopRole.Knight
                    ? data.KnightProfile
                    : data.SquireProfile;
                profile.EquipmentSlots[orderItem.EquipmentSlotIndex] = orderItem.TargetItemId;

                ItemObject? resolved = MBObjectManager.Instance?.GetObject<ItemObject>(orderItem.TargetItemId);
                string itemName = resolved?.Name?.ToString() ?? orderItem.TargetItemId;

                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S("bko_cko_reequip_completed", "[Knighthood Orders] {TROOP_NAME} equipped '{ITEM_NAME}'.",
                        ("TROOP_NAME", profile.Name), ("ITEM_NAME", itemName)),
                    Color.FromUint(0xFF33CC33)));
            }

            CustomOrderRuntimeService.ApplyOrReset(data);
        }

        public static bool SupportsOrderLivery(ItemObject? item)
        {
            if (item == null) return false;
            return item.IsUsingTableau || item.ItemFlags.HasAnyFlag(ItemFlags.UseTeamColor);
        }
    }
}
