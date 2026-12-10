using System;
using System.Collections.Generic;
using System.Linq;
using Bannerlord.KnighthoodOrders.Core.Data;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    public sealed class ForgeUpgradeCost
    {
        public int TargetQualityTier { get; set; }
        public int RequiredChapterTier { get; set; }
        public int PrimaryIngotTier { get; set; }
        public int PrimaryIngotCount { get; set; }
        public int SecondaryIngotTier { get; set; }
        public int SecondaryIngotCount { get; set; }
        public int GoldCost { get; set; }
    }

    /// <summary>
    /// Gestisce il deposito lingotti (IronIngot1..6) nell'ordine CKO e il miglioramento qualità
    /// (Common -> Fine -> Masterwork -> Legendary) degli oggetti del catalogo tramite ItemModifier nativi.
    /// </summary>
    public static class CustomOrderForgeService
    {
        public const int MaxQualityTier = 3;
        public const int MinUsableIngotTier = 2;
        public const int MaxUsableIngotTier = 6;

        public static ItemObject? GetIngotItem(int ingotTier)
        {
            return ingotTier switch
            {
                1 => DefaultItems.IronIngot1,
                2 => DefaultItems.IronIngot2,
                3 => DefaultItems.IronIngot3,
                4 => DefaultItems.IronIngot4,
                5 => DefaultItems.IronIngot5,
                6 => DefaultItems.IronIngot6,
                _ => null
            };
        }

        public static int GetIngotStock(CustomOrderData? data, int ingotTier)
        {
            if (data?.IngotStock == null) return 0;
            return data.IngotStock.TryGetValue(ingotTier, out int count) ? Math.Max(0, count) : 0;
        }

        public static int GetPartyIngotCount(ItemRoster? roster, int ingotTier)
        {
            if (roster == null) return 0;
            ItemObject? item = GetIngotItem(ingotTier);
            return item != null ? Math.Max(0, roster.GetItemNumber(item)) : 0;
        }

        public static int DepositIngotsFromParty(CustomOrderData? data, ItemRoster? roster, int ingotTier, int maxAmount, out string feedback)
        {
            if (data == null)
            {
                feedback = BkoText.S("bko_cko_no_custom_order", "No custom order founded.");
                return 0;
            }
            if (roster == null)
            {
                feedback = BkoText.S("bko_cko_forge_no_roster", "Party inventory unavailable.");
                return 0;
            }

            ItemObject? ingot = ingotTier >= MinUsableIngotTier && ingotTier <= MaxUsableIngotTier
                ? GetIngotItem(ingotTier)
                : null;
            if (ingot == null)
            {
                feedback = BkoText.S("bko_cko_forge_invalid_ingot", "Invalid ingot tier.");
                return 0;
            }

            int owned = Math.Max(0, roster.GetItemNumber(ingot));
            int toMove = maxAmount > 0 ? Math.Min(owned, maxAmount) : owned;
            if (toMove <= 0)
            {
                feedback = BkoText.S("bko_cko_forge_no_ingots_tier", "No {INGOT} in your party inventory.", ("INGOT", ingot.Name));
                return 0;
            }

            roster.AddToCounts(ingot, -toMove);
            data.IngotStock[ingotTier] = GetIngotStock(data, ingotTier) + toMove;

            feedback = BkoText.S("bko_cko_forge_deposited_one", "Deposited {QTY}x {INGOT} into the order forge (stock: {STOCK}).",
                ("QTY", toMove), ("INGOT", ingot.Name), ("STOCK", data.IngotStock[ingotTier]));
            return toMove;
        }

        public static int WithdrawIngotsToParty(CustomOrderData? data, ItemRoster? roster, int ingotTier, int maxAmount, out string feedback)
        {
            if (data == null)
            {
                feedback = BkoText.S("bko_cko_no_custom_order", "No custom order founded.");
                return 0;
            }
            if (roster == null)
            {
                feedback = BkoText.S("bko_cko_forge_no_roster", "Party inventory unavailable.");
                return 0;
            }

            ItemObject? ingot = ingotTier >= MinUsableIngotTier && ingotTier <= MaxUsableIngotTier
                ? GetIngotItem(ingotTier)
                : null;
            if (ingot == null)
            {
                feedback = BkoText.S("bko_cko_forge_invalid_ingot", "Invalid ingot tier.");
                return 0;
            }

            int stock = GetIngotStock(data, ingotTier);
            int toMove = maxAmount > 0 ? Math.Min(stock, maxAmount) : stock;
            if (toMove <= 0)
            {
                feedback = BkoText.S("bko_cko_forge_no_stock_tier", "No {INGOT} stored in the order forge.", ("INGOT", ingot.Name));
                return 0;
            }

            data.IngotStock[ingotTier] = Math.Max(0, stock - toMove);
            roster.AddToCounts(ingot, toMove);

            feedback = BkoText.S("bko_cko_forge_withdrawn_one", "Withdrew {QTY}x {INGOT} to your party inventory (stock: {STOCK}).",
                ("QTY", toMove), ("INGOT", ingot.Name), ("STOCK", data.IngotStock[ingotTier]));
            return toMove;
        }

        public static int DepositAllIngotsFromParty(CustomOrderData? data, ItemRoster? roster, out string feedback)
        {
            if (data == null)
            {
                feedback = BkoText.S("bko_cko_no_custom_order", "No custom order founded.");
                return 0;
            }
            if (roster == null)
            {
                feedback = BkoText.S("bko_cko_forge_no_roster", "Party inventory unavailable.");
                return 0;
            }

            int total = 0;
            for (int tier = MinUsableIngotTier; tier <= MaxUsableIngotTier; tier++)
            {
                ItemObject? ingot = GetIngotItem(tier);
                if (ingot == null) continue;
                int owned = Math.Max(0, roster.GetItemNumber(ingot));
                if (owned <= 0) continue;

                roster.AddToCounts(ingot, -owned);
                data.IngotStock[tier] = GetIngotStock(data, tier) + owned;
                total += owned;
            }

            if (total <= 0)
            {
                feedback = BkoText.S("bko_cko_forge_no_ingots_any", "No smelting ingots in your party inventory.");
                return 0;
            }

            feedback = BkoText.S("bko_cko_forge_deposited_all", "Deposited {TOTAL} ingot(s) into the order forge.", ("TOTAL", total));
            CampaignDiagnosticsLogger.Log("cko_forge_ingots_deposited", new { total });
            return total;
        }

        public static int GetItemQualityTier(CustomOrderData? data, string? itemId)
        {
            if (data?.Catalog == null || string.IsNullOrEmpty(itemId)) return 0;
            return data.Catalog.TryGetValue(itemId!, out var entry)
                ? MBMath.ClampInt(entry.QualityTier, 0, MaxQualityTier)
                : 0;
        }

        public static ItemModifier? ResolveModifierForQuality(ItemObject? item, int qualityTier)
        {
            if (item == null || qualityTier <= 0) return null;
            ItemModifierGroup? group = item.ItemComponent?.ItemModifierGroup;
            if (group == null) return null;

            ItemQuality targetQuality = qualityTier switch
            {
                1 => ItemQuality.Fine,
                2 => ItemQuality.Masterwork,
                >= 3 => ItemQuality.Legendary,
                _ => ItemQuality.Common
            };

            List<ItemModifier> matches = group.GetModifiersBasedOnQuality(targetQuality);
            if (matches == null || matches.Count == 0) return null;
            return matches.FirstOrDefault(m => m.IsBeneficial()) ?? matches[0];
        }

        public static bool IsItemForgeable(ItemObject? item)
            => ResolveModifierForQuality(item, 1) != null;

        public static EquipmentElement CreateModifiedEquipmentElement(CustomOrderData? data, ItemObject item)
        {
            int qTier = GetItemQualityTier(data, item.StringId);
            ItemModifier? mod = ResolveModifierForQuality(item, qTier);
            return mod != null ? new EquipmentElement(item, mod) : new EquipmentElement(item);
        }

        public static string GetQualityLabel(int qualityTier)
        {
            return qualityTier switch
            {
                1 => BkoText.S("bko_cko_quality_fine", "Fine"),
                2 => BkoText.S("bko_cko_quality_masterwork", "Masterwork"),
                >= 3 => BkoText.S("bko_cko_quality_legendary", "Legendary"),
                _ => BkoText.S("bko_cko_quality_common", "Common")
            };
        }

        public static Color GetQualityBorderColor(int qualityTier)
        {
            return qualityTier switch
            {
                1 => Color.FromUint(0xFF5CA9E6), // Fine: Azzurro
                2 => Color.FromUint(0xFFB072E8), // Masterwork: Viola
                >= 3 => Color.FromUint(0xFFE8B948), // Legendary: Oro
                _ => Color.FromUint(0x00000000)
            };
        }

        public static Color GetQualityBackgroundColor(int qualityTier)
        {
            return qualityTier switch
            {
                1 => Color.FromUint(0x36245888), // Fine: Azzurro traslucido
                2 => Color.FromUint(0x3A58288A), // Masterwork: Viola traslucido
                >= 3 => Color.FromUint(0x40866216), // Legendary: Oro traslucido
                _ => Color.FromUint(0x00000000)
            };
        }

        public static bool IsItemEquippedOnRole(CustomOrderData? data, CustomOrderTroopRole role, string? itemId)
        {
            if (data == null || string.IsNullOrWhiteSpace(itemId)) return false;
            var profile = role == CustomOrderTroopRole.Knight ? data.KnightProfile : data.SquireProfile;
            if (profile?.EquipmentSlots == null) return false;
            foreach (string id in profile.EquipmentSlots.Values)
            {
                if (string.Equals(id, itemId, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        public static bool IsItemEquippedOnAnyRole(CustomOrderData? data, string? itemId)
            => IsItemEquippedOnRole(data, CustomOrderTroopRole.Squire, itemId) ||
               IsItemEquippedOnRole(data, CustomOrderTroopRole.Knight, itemId);

        public static ForgeUpgradeCost? GetNextUpgradeCost(ItemObject? item, int currentQualityTier)
        {
            if (item == null || currentQualityTier >= MaxQualityTier || !IsItemForgeable(item)) return null;

            int itemTier = MBMath.ClampInt((int)item.Tier + 1, 1, 6);
            int targetQuality = Math.Max(1, currentQualityTier + 1);

            return targetQuality switch
            {
                1 => new ForgeUpgradeCost
                {
                    TargetQualityTier = 1,
                    RequiredChapterTier = 1,
                    PrimaryIngotTier = itemTier <= 3 ? 2 : 3,
                    PrimaryIngotCount = Math.Max(2, (itemTier + 1) / 2),
                    SecondaryIngotTier = itemTier <= 3 ? 3 : 4,
                    SecondaryIngotCount = Math.Max(1, itemTier / 2),
                    GoldCost = 800 + itemTier * 400
                },
                2 => new ForgeUpgradeCost
                {
                    TargetQualityTier = 2,
                    RequiredChapterTier = 2,
                    PrimaryIngotTier = 4,
                    PrimaryIngotCount = Math.Max(2, itemTier - 1),
                    SecondaryIngotTier = 5,
                    SecondaryIngotCount = Math.Max(1, (itemTier + 1) / 2),
                    GoldCost = 2500 + itemTier * 900
                },
                _ => new ForgeUpgradeCost
                {
                    TargetQualityTier = 3,
                    RequiredChapterTier = 3,
                    PrimaryIngotTier = 5,
                    PrimaryIngotCount = Math.Max(3, itemTier),
                    SecondaryIngotTier = 6,
                    SecondaryIngotCount = Math.Max(2, (itemTier + 2) / 2),
                    GoldCost = 6000 + itemTier * 2000
                }
            };
        }

        public static bool CanUpgradeItemQuality(
            CustomOrderData? data,
            ItemObject? item,
            int maxChapterTier,
            out ForgeUpgradeCost? cost,
            out string reason)
        {
            cost = null;
            reason = string.Empty;

            if (data == null)
            {
                reason = BkoText.S("bko_cko_no_custom_order", "No custom order founded.");
                return false;
            }
            if (item == null || !item.IsReady)
            {
                reason = BkoText.S("bko_cko_forge_invalid_item", "Invalid item.");
                return false;
            }
            if (!CustomOrderCatalogService.IsUnlockedInOrderCatalog(item, data))
            {
                reason = BkoText.S("bko_cko_forge_not_unlocked", "Unlock this item in the armory catalog before forging it.");
                return false;
            }
            if (!IsItemEquippedOnAnyRole(data, item.StringId))
            {
                reason = BkoText.S("bko_cko_forge_must_be_equipped", "Equip this item on a troop before forging it.");
                return false;
            }
            if (!IsItemForgeable(item))
            {
                reason = BkoText.S("bko_cko_forge_not_forgeable", "This item type cannot be forged.");
                return false;
            }

            int currentQuality = GetItemQualityTier(data, item.StringId);
            if (currentQuality >= MaxQualityTier)
            {
                reason = BkoText.S("bko_cko_forge_already_max", "Already at Legendary quality.");
                return false;
            }

            cost = GetNextUpgradeCost(item, currentQuality);
            if (cost == null)
            {
                reason = BkoText.S("bko_cko_forge_not_forgeable", "This item type cannot be forged.");
                return false;
            }

            if (maxChapterTier < 1)
            {
                reason = BkoText.S("bko_cko_forge_no_chapter", "Forging requires an active chapter of your order.");
                return false;
            }

            if (maxChapterTier < cost.RequiredChapterTier)
            {
                reason = BkoText.S("bko_cko_forge_requires_chapter_tier", "Requires Chapter Tier {REQ_TIER} to forge {QUALITY} quality.",
                    ("REQ_TIER", cost.RequiredChapterTier), ("QUALITY", GetQualityLabel(cost.TargetQualityTier)));
                return false;
            }

            if (ResolveModifierForQuality(item, cost.TargetQualityTier) == null)
            {
                reason = BkoText.S("bko_cko_forge_not_forgeable", "This item type cannot be forged.");
                return false;
            }

            int primaryStock = GetIngotStock(data, cost.PrimaryIngotTier);
            if (primaryStock < cost.PrimaryIngotCount)
            {
                string ingotName = GetIngotItem(cost.PrimaryIngotTier)?.Name?.ToString() ?? $"T{cost.PrimaryIngotTier}";
                reason = BkoText.S("bko_cko_forge_missing_ingots", "Missing ingots: need {REQ}x {INGOT} (stock: {CURR}).",
                    ("REQ", cost.PrimaryIngotCount), ("INGOT", ingotName), ("CURR", primaryStock));
                return false;
            }

            int secondaryStock = GetIngotStock(data, cost.SecondaryIngotTier);
            if (secondaryStock < cost.SecondaryIngotCount)
            {
                string ingotName = GetIngotItem(cost.SecondaryIngotTier)?.Name?.ToString() ?? $"T{cost.SecondaryIngotTier}";
                reason = BkoText.S("bko_cko_forge_missing_ingots", "Missing ingots: need {REQ}x {INGOT} (stock: {CURR}).",
                    ("REQ", cost.SecondaryIngotCount), ("INGOT", ingotName), ("CURR", secondaryStock));
                return false;
            }

            int playerGold = Hero.MainHero?.Gold ?? 0;
            if (playerGold < cost.GoldCost)
            {
                reason = BkoText.S("bko_cko_forge_missing_gold", "Not enough gold ({COST}g required).", ("COST", cost.GoldCost));
                return false;
            }

            return true;
        }

        public static bool TryUpgradeItemQuality(
            CustomOrderData? data,
            ItemObject? item,
            int maxChapterTier,
            out string feedback)
        {
            if (!CanUpgradeItemQuality(data, item, maxChapterTier, out ForgeUpgradeCost? cost, out string reason) || cost == null || data == null || item == null)
            {
                feedback = reason;
                return false;
            }

            GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, cost.GoldCost);
            data.IngotStock[cost.PrimaryIngotTier] = Math.Max(0, GetIngotStock(data, cost.PrimaryIngotTier) - cost.PrimaryIngotCount);
            data.IngotStock[cost.SecondaryIngotTier] = Math.Max(0, GetIngotStock(data, cost.SecondaryIngotTier) - cost.SecondaryIngotCount);

            // Materializza l'entry anche se era un oggetto culturale virtuale T2-T4.
            if (!data.Catalog.TryGetValue(item.StringId, out var entry))
            {
                entry = new CustomOrderCatalogEntry
                {
                    ItemId = item.StringId,
                    ItemRef = item,
                    QualityTier = cost.TargetQualityTier,
                    UnlockedAt = CampaignTime.Now
                };
                data.Catalog[item.StringId] = entry;
            }
            else
            {
                entry.ItemRef ??= item;
                entry.QualityTier = cost.TargetQualityTier;
            }

            CustomOrderRuntimeService.ApplyOrReset(data);

            string qualityLabel = GetQualityLabel(cost.TargetQualityTier);
            feedback = BkoText.S("bko_cko_forge_upgraded", "Forged {ITEM} to {QUALITY} quality (−{GOLD}g).",
                ("ITEM", item.Name), ("QUALITY", qualityLabel), ("GOLD", cost.GoldCost));

            CampaignDiagnosticsLogger.Log("cko_forge_upgraded", new
            {
                item_id = item.StringId,
                quality_tier = cost.TargetQualityTier,
                gold_cost = cost.GoldCost,
                p_ingot = cost.PrimaryIngotTier,
                p_qty = cost.PrimaryIngotCount,
                s_ingot = cost.SecondaryIngotTier,
                s_qty = cost.SecondaryIngotCount
            });
            return true;
        }
    }
}
