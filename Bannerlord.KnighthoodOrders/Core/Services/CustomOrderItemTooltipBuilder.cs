using System;
using System.Collections.Generic;
using System.Linq;
using Bannerlord.KnighthoodOrders.Core.Data;
using Helpers;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    public static class CustomOrderItemTooltipBuilder
    {
        private static readonly Color CompareHeaderColor = Color.FromUint(0xFFD8B878);
        private static readonly Color FlagPositiveColor = Color.FromUint(0xFF8AC8F0);
        private static readonly Color WarningColor = Color.FromUint(0xFFE8B45A);
        private static readonly Color MutedColor = Color.FromUint(0xFFBEB29D);

        private static readonly HashSet<string> RedundantWeaponClassIcons = new(StringComparer.OrdinalIgnoreCase)
        {
            "WeaponFlagIcons\\bow",
            "WeaponFlagIcons\\crossbow",
            "WeaponFlagIcons\\polearm",
            "WeaponFlagIcons\\one_handed",
            "WeaponFlagIcons\\two_handed",
            "WeaponFlagIcons\\throwing"
        };

        private static readonly HashSet<string> NegativeFlagIcons = new(StringComparer.OrdinalIgnoreCase)
        {
            "WeaponFlagIcons\\cant_use_on_horseback",
            "WeaponFlagIcons\\cant_reload_on_horseback",
            "WeaponFlagIcons\\cant_use_with_shields",
            "WeaponFlagIcons\\not_usable_with_one_hand",
            "WeaponFlagIcons\\not_usable_with_two_hand",
            "GeneralFlagIcons\\male_only",
            "GeneralFlagIcons\\female_only"
        };

        public static List<TooltipProperty> BuildItemTooltip(
            EquipmentElement targetElement,
            EquipmentElement? compareElement,
            CustomOrderTroopProfile? troopProfile,
            int? commissionGoldCost = null,
            int? commissionDays = null,
            string? extraNote = null,
            bool isBlocked = false,
            bool isStaged = false,
            string? forgeCostText = null)
        {
            var props = new List<TooltipProperty>();
            ItemObject? item = targetElement.Item;
            if (item == null) return props;

            ItemObject? compareItem = compareElement.HasValue && !compareElement.Value.IsEmpty
                ? compareElement.Value.Item
                : null;
            if (compareItem == item && compareElement!.Value.ItemModifier == targetElement.ItemModifier)
            {
                compareItem = null;
            }
            EquipmentElement cmpEl = compareItem != null ? compareElement!.Value : EquipmentElement.Invalid;

            props.Add(new TooltipProperty(string.Empty, targetElement.GetModifiedItemName().ToString(), 0, false, TooltipProperty.TooltipPropertyFlags.Title));

            if (compareItem != null)
            {
                props.Add(new TooltipProperty(
                    BkoText.S("bko_cko_tt_comparing_vs", "Comparing vs:"),
                    cmpEl.GetModifiedItemName().ToString(),
                    0,
                    CompareHeaderColor));
            }

            props.Add(new TooltipProperty(string.Empty, string.Empty, 0, false, TooltipProperty.TooltipPropertyFlags.DefaultSeperator));

            // General: Quality (se modificato), Tier, Type/Class, Culture, Weight, Skill requirement
            if (targetElement.ItemModifier != null)
            {
                int qTier = targetElement.ItemModifier.ItemQuality switch
                {
                    ItemQuality.Fine => 1,
                    ItemQuality.Masterwork => 2,
                    ItemQuality.Legendary => 3,
                    _ => 0
                };
                props.Add(new TooltipProperty(
                    BkoText.S("bko_cko_tt_quality", "Quality"),
                    CustomOrderForgeService.GetQualityLabel(qTier),
                    0,
                    UIColors.PositiveIndicator));
            }
            int targetTier = (int)item.Tier + 1;
            int? cmpTier = compareItem != null ? (int)compareItem.Tier + 1 : (int?)null;
            AddIntComparison(props, BkoText.S("bko_cko_tt_tier", "Tier"), targetTier, cmpTier, prefix: "T");

            string typeText = GetItemTypeLabel(item);
            if (!string.IsNullOrEmpty(typeText))
            {
                props.Add(new TooltipProperty(BkoText.S("bko_cko_tt_type", "Type"), typeText, 0));
            }

            if (item.Culture != null)
            {
                props.Add(new TooltipProperty(BkoText.S("bko_cko_tt_culture", "Culture"), item.Culture.Name.ToString(), 0));
            }

            float targetWeight = targetElement.GetEquipmentElementWeight();
            float? cmpWeight = compareItem != null ? cmpEl.GetEquipmentElementWeight() : (float?)null;
            AddFloatComparison(props, BkoText.S("bko_cko_tt_weight", "Weight"), targetWeight, cmpWeight, lowerIsBetter: true);

            if (item.RelevantSkill != null && item.Difficulty > 0)
            {
                string reqLabel = BkoText.S("bko_cko_tt_requires", "Requires");
                if (troopProfile != null)
                {
                    int troopSkill = troopProfile.Skills.TryGetValue(item.RelevantSkill.StringId, out int s) ? s : 0;
                    bool met = troopSkill >= item.Difficulty;
                    string val = $"{item.RelevantSkill.Name} {item.Difficulty} ({troopProfile.Name}: {troopSkill})";
                    props.Add(new TooltipProperty(reqLabel, val, 0, met ? UIColors.PositiveIndicator : UIColors.NegativeIndicator));
                }
                else
                {
                    props.Add(new TooltipProperty(reqLabel, $"{item.RelevantSkill.Name} {item.Difficulty}", 0));
                }
            }

            // Category-specific stats
            if (item.HasArmorComponent)
            {
                AddArmorProperties(props, targetElement, cmpEl, compareItem != null && compareItem.HasArmorComponent);
            }
            else if (item.HasHorseComponent)
            {
                AddHorseProperties(props, targetElement, cmpEl, compareItem != null && compareItem.HasHorseComponent);
            }
            else if (item.WeaponComponent != null && item.Weapons.Count > 0)
            {
                AddWeaponProperties(props, targetElement, cmpEl);
            }

            // Tactical item/weapon/mount flags with native Bannerlord icons
            AddItemFlagProperties(props, item);

            // BKO / Commission / Forge metadata
            bool hasCommission = commissionGoldCost.HasValue || commissionDays.HasValue;
            bool hasForgeCost = !string.IsNullOrWhiteSpace(forgeCostText);
            bool hasOrigin = item.IsCraftedByPlayer;
            bool hasNote = !string.IsNullOrWhiteSpace(extraNote) || isStaged;
            if (hasOrigin || hasCommission || hasForgeCost || hasNote)
            {
                props.Add(new TooltipProperty(string.Empty, string.Empty, 0, false, TooltipProperty.TooltipPropertyFlags.DefaultSeperator));
            }

            if (hasOrigin)
            {
                props.Add(new TooltipProperty(
                    BkoText.S("bko_cko_tt_origin", "Origin"),
                    BkoText.S("bko_cko_tt_crafted", "Player-crafted prototype"),
                    0,
                    MutedColor));
            }

            if (hasForgeCost)
            {
                props.Add(new TooltipProperty(
                    BkoText.S("bko_cko_tt_forge_cost", "Forge Cost"),
                    forgeCostText!,
                    0,
                    UIColors.Gold));
            }

            if (hasCommission)
            {
                string commText = commissionGoldCost.HasValue && commissionDays.HasValue
                    ? $"{commissionGoldCost.Value:N0}g · {commissionDays.Value}d"
                    : commissionGoldCost.HasValue
                        ? $"{commissionGoldCost.Value:N0}g"
                        : $"{commissionDays!.Value}d";
                props.Add(new TooltipProperty(BkoText.S("bko_cko_tt_commission", "Commission"), commText, 0, UIColors.Gold));
            }

            if (isStaged)
            {
                props.Add(new TooltipProperty(
                    BkoText.S("bko_cko_tt_status", "Status"),
                    BkoText.S("bko_cko_tt_staged_in_cart", "Staged in cart (click Confirm to commission)"),
                    0,
                    UIColors.PositiveIndicator));
            }

            if (!string.IsNullOrWhiteSpace(extraNote))
            {
                props.Add(new TooltipProperty(
                    string.Empty,
                    extraNote!,
                    0,
                    isBlocked ? UIColors.NegativeIndicator : WarningColor,
                    false,
                    TooltipProperty.TooltipPropertyFlags.MultiLine));
            }

            return props;
        }

        public static List<TooltipProperty> BuildCartRecapTooltip(
            IReadOnlyList<(string RoleName, string SlotLabel, string ActionLabel, int GoldCost, int Days, bool OverwritesPending)> items,
            int totalGold,
            int playerGold)
        {
            var props = new List<TooltipProperty>();
            props.Add(new TooltipProperty(
                string.Empty,
                BkoText.S("bko_cko_tt_cart_title", "Staged Equipment Changes"),
                0,
                false,
                TooltipProperty.TooltipPropertyFlags.Title));
            props.Add(new TooltipProperty(string.Empty, string.Empty, 0, false, TooltipProperty.TooltipPropertyFlags.DefaultSeperator));

            if (items.Count == 0)
            {
                props.Add(new TooltipProperty(
                    string.Empty,
                    BkoText.S("bko_cko_tt_cart_empty", "Click catalog items or slot clear buttons to stage changes and preview them on the 3D troop."),
                    0,
                    MutedColor,
                    false,
                    TooltipProperty.TooltipPropertyFlags.MultiLine));
                return props;
            }

            foreach (var entry in items)
            {
                string left = $"{entry.RoleName} · {entry.SlotLabel}";
                string costPart = entry.GoldCost > 0 ? $"{entry.GoldCost:N0}g · {entry.Days}d" : BkoText.S("bko_cko_tt_free_immediate", "Free");
                string right = $"{entry.ActionLabel} ({costPart})";
                if (entry.OverwritesPending)
                {
                    props.Add(new TooltipProperty(left, right, 0, WarningColor));
                }
                else
                {
                    props.Add(new TooltipProperty(left, right, 0));
                }
            }

            if (items.Any(i => i.OverwritesPending))
            {
                props.Add(new TooltipProperty(
                    string.Empty,
                    BkoText.S("bko_cko_tt_overwrites_pending", "Note: amber entries replace an active paid commission without refund."),
                    0,
                    WarningColor,
                    false,
                    TooltipProperty.TooltipPropertyFlags.MultiLine));
            }

            props.Add(new TooltipProperty(string.Empty, string.Empty, 0, false, TooltipProperty.TooltipPropertyFlags.DefaultSeperator));

            bool canAfford = playerGold >= totalGold;
            props.Add(new TooltipProperty(
                BkoText.S("bko_cko_tt_total_cost", "Total Cost"),
                $"{totalGold:N0}g",
                0,
                canAfford ? UIColors.Gold : UIColors.NegativeIndicator,
                false,
                TooltipProperty.TooltipPropertyFlags.RundownResult));
            props.Add(new TooltipProperty(
                BkoText.S("bko_cko_tt_your_gold", "Your Gold"),
                $"{playerGold:N0}g",
                0,
                canAfford ? MutedColor : UIColors.NegativeIndicator));

            return props;
        }

        private static void AddArmorProperties(List<TooltipProperty> props, EquipmentElement target, EquipmentElement compare, bool canCompare)
        {
            if (target.Item.ItemType == ItemObject.ItemTypeEnum.HorseHarness)
            {
                int val = target.GetModifiedMountBodyArmor();
                int? cmp = canCompare && compare.Item.ItemType == ItemObject.ItemTypeEnum.HorseHarness
                    ? compare.GetModifiedMountBodyArmor()
                    : (int?)null;
                AddIntComparison(props, BkoText.S("bko_cko_tt_horse_armor", "Mount Armor"), val, cmp);
                return;
            }

            bool sameArmorSlot = canCompare && compare.Item.ItemType == target.Item.ItemType;
            int h = target.GetModifiedHeadArmor();
            int b = target.GetModifiedBodyArmor();
            int a = target.GetModifiedArmArmor();
            int l = target.GetModifiedLegArmor();

            int ch = sameArmorSlot ? compare.GetModifiedHeadArmor() : 0;
            int cb = sameArmorSlot ? compare.GetModifiedBodyArmor() : 0;
            int ca = sameArmorSlot ? compare.GetModifiedArmArmor() : 0;
            int cl = sameArmorSlot ? compare.GetModifiedLegArmor() : 0;

            int zonesShown = 0;
            if (h != 0 || (sameArmorSlot && ch != 0))
            {
                AddIntComparison(props, BkoText.S("bko_cko_tt_head_armor", "Head Armor"), h, sameArmorSlot ? ch : (int?)null);
                zonesShown++;
            }
            if (b != 0 || (sameArmorSlot && cb != 0))
            {
                AddIntComparison(props, BkoText.S("bko_cko_tt_body_armor", "Body Armor"), b, sameArmorSlot ? cb : (int?)null);
                zonesShown++;
            }
            if (a != 0 || (sameArmorSlot && ca != 0))
            {
                AddIntComparison(props, BkoText.S("bko_cko_tt_arm_armor", "Arm Armor"), a, sameArmorSlot ? ca : (int?)null);
                zonesShown++;
            }
            if (l != 0 || (sameArmorSlot && cl != 0))
            {
                AddIntComparison(props, BkoText.S("bko_cko_tt_leg_armor", "Leg Armor"), l, sameArmorSlot ? cl : (int?)null);
                zonesShown++;
            }

            if (zonesShown > 1)
            {
                int total = h + b + a + l;
                int? cmpTotal = sameArmorSlot ? (ch + cb + ca + cl) : (int?)null;
                AddIntComparison(props, BkoText.S("bko_cko_tt_total_armor", "Total Armor"), total, cmpTotal);
            }
        }

        private static void AddHorseProperties(List<TooltipProperty> props, EquipmentElement target, EquipmentElement compare, bool canCompare)
        {
            if (target.Item.ItemCategory != null)
            {
                props.Add(new TooltipProperty(BkoText.S("bko_cko_tt_mount_type", "Mount Type"), target.Item.ItemCategory.GetName().ToString(), 0));
            }
            if (!target.Item.IsMountable) return;

            bool cmpMount = canCompare && compare.Item.IsMountable;
            AddIntComparison(props, BkoText.S("bko_cko_tt_charge", "Charge Damage"),
                target.GetModifiedMountCharge(in EquipmentElement.Invalid),
                cmpMount ? compare.GetModifiedMountCharge(in EquipmentElement.Invalid) : (int?)null);
            AddIntComparison(props, BkoText.S("bko_cko_tt_speed", "Speed"),
                target.GetModifiedMountSpeed(in EquipmentElement.Invalid),
                cmpMount ? compare.GetModifiedMountSpeed(in EquipmentElement.Invalid) : (int?)null);
            AddIntComparison(props, BkoText.S("bko_cko_tt_maneuver", "Maneuver"),
                target.GetModifiedMountManeuver(in EquipmentElement.Invalid),
                cmpMount ? compare.GetModifiedMountManeuver(in EquipmentElement.Invalid) : (int?)null);
            AddIntComparison(props, BkoText.S("bko_cko_tt_hp", "Hit Points"),
                target.GetModifiedMountHitPoints(),
                cmpMount ? compare.GetModifiedMountHitPoints() : (int?)null);
        }

        private static void AddWeaponProperties(List<TooltipProperty> props, EquipmentElement target, EquipmentElement compare)
        {
            const int targetUsage = 0;
            WeaponComponentData w = target.Item.GetWeaponWithUsageIndex(targetUsage);
            if (w == null) return;

            int cmpUsage = FindComparableWeaponUsageIndex(w, compare.Item);
            WeaponComponentData? cw = cmpUsage >= 0 && compare.Item != null ? compare.Item.GetWeaponWithUsageIndex(cmpUsage) : null;

            ItemObject.ItemTypeEnum wType = WeaponComponentData.GetItemTypeFromWeaponClass(w.WeaponClass);

            if (wType is ItemObject.ItemTypeEnum.OneHandedWeapon or ItemObject.ItemTypeEnum.TwoHandedWeapon or ItemObject.ItemTypeEnum.Polearm)
            {
                if (w.SwingDamageType != DamageTypes.Invalid)
                {
                    bool cmpHasSwing = cw != null && cw.SwingDamageType != DamageTypes.Invalid;
                    AddIntComparison(props, BkoText.S("bko_cko_tt_swing_speed", "Swing Speed"),
                        target.GetModifiedSwingSpeedForUsage(targetUsage),
                        cmpHasSwing ? compare.GetModifiedSwingSpeedForUsage(cmpUsage) : (int?)null);
                    AddDamageComparison(props, BkoText.S("bko_cko_tt_swing_dmg", "Swing Damage"),
                        target.GetModifiedSwingDamageForUsage(targetUsage),
                        ItemHelper.GetSwingDamageText(w, target.ItemModifier).ToString(),
                        cmpHasSwing ? compare.GetModifiedSwingDamageForUsage(cmpUsage) : (int?)null);
                }

                if (w.ThrustDamageType != DamageTypes.Invalid)
                {
                    bool cmpHasThrust = cw != null && cw.ThrustDamageType != DamageTypes.Invalid;
                    AddIntComparison(props, BkoText.S("bko_cko_tt_thrust_speed", "Thrust Speed"),
                        target.GetModifiedThrustSpeedForUsage(targetUsage),
                        cmpHasThrust ? compare.GetModifiedThrustSpeedForUsage(cmpUsage) : (int?)null);
                    AddDamageComparison(props, BkoText.S("bko_cko_tt_thrust_dmg", "Thrust Damage"),
                        target.GetModifiedThrustDamageForUsage(targetUsage),
                        ItemHelper.GetThrustDamageText(w, target.ItemModifier).ToString(),
                        cmpHasThrust ? compare.GetModifiedThrustDamageForUsage(cmpUsage) : (int?)null);
                }

                AddIntComparison(props, BkoText.S("bko_cko_tt_length", "Length"), w.WeaponLength, cw?.WeaponLength);
                AddIntComparison(props, BkoText.S("bko_cko_tt_handling", "Handling"),
                    target.GetModifiedHandlingForUsage(targetUsage),
                    cw != null ? compare.GetModifiedHandlingForUsage(cmpUsage) : (int?)null);
            }
            else if (wType == ItemObject.ItemTypeEnum.Shield)
            {
                AddIntComparison(props, BkoText.S("bko_cko_tt_hp", "Hit Points"),
                    target.GetModifiedMaximumHitPointsForUsage(targetUsage),
                    cw != null ? compare.GetModifiedMaximumHitPointsForUsage(cmpUsage) : (int?)null);
                AddIntComparison(props, BkoText.S("bko_cko_tt_speed", "Speed"),
                    target.GetModifiedSwingSpeedForUsage(targetUsage),
                    cw != null ? compare.GetModifiedSwingSpeedForUsage(cmpUsage) : (int?)null);
                AddIntComparison(props, BkoText.S("bko_cko_tt_size", "Size"), w.WeaponLength, cw?.WeaponLength);
                if (w.BodyArmor > 0 || (cw != null && cw.BodyArmor > 0))
                {
                    AddIntComparison(props, BkoText.S("bko_cko_tt_resistance", "Resistance"), w.BodyArmor, cw?.BodyArmor);
                }
            }
            else if (wType is ItemObject.ItemTypeEnum.Bow or ItemObject.ItemTypeEnum.Crossbow or ItemObject.ItemTypeEnum.Sling)
            {
                AddDamageComparison(props, BkoText.S("bko_cko_tt_damage", "Damage"),
                    target.GetModifiedThrustDamageForUsage(targetUsage),
                    ItemHelper.GetThrustDamageText(w, target.ItemModifier).ToString(),
                    cw != null ? compare.GetModifiedThrustDamageForUsage(cmpUsage) : (int?)null);
                AddIntComparison(props, BkoText.S("bko_cko_tt_speed", "Speed"),
                    target.GetModifiedSwingSpeedForUsage(targetUsage),
                    cw != null ? compare.GetModifiedSwingSpeedForUsage(cmpUsage) : (int?)null);
                AddIntComparison(props, BkoText.S("bko_cko_tt_accuracy", "Accuracy"), w.Accuracy, cw?.Accuracy);
                AddIntComparison(props, BkoText.S("bko_cko_tt_missile_speed", "Missile Speed"),
                    target.GetModifiedMissileSpeedForUsage(targetUsage),
                    cw != null ? compare.GetModifiedMissileSpeedForUsage(cmpUsage) : (int?)null);
                if (wType == ItemObject.ItemTypeEnum.Crossbow)
                {
                    AddIntComparison(props, BkoText.S("bko_cko_tt_ammo_limit", "Ammo Limit"), w.MaxDataValue, cw?.MaxDataValue);
                }
            }
            else if (wType == ItemObject.ItemTypeEnum.Thrown)
            {
                AddDamageComparison(props, BkoText.S("bko_cko_tt_damage", "Damage"),
                    target.GetModifiedMissileDamageForUsage(targetUsage),
                    ItemHelper.GetMissileDamageText(w, target.ItemModifier).ToString(),
                    cw != null ? compare.GetModifiedMissileDamageForUsage(cmpUsage) : (int?)null);
                AddIntComparison(props, BkoText.S("bko_cko_tt_missile_speed", "Missile Speed"),
                    target.GetModifiedMissileSpeedForUsage(targetUsage),
                    cw != null ? compare.GetModifiedMissileSpeedForUsage(cmpUsage) : (int?)null);
                AddIntComparison(props, BkoText.S("bko_cko_tt_accuracy", "Accuracy"), w.Accuracy, cw?.Accuracy);
                AddIntComparison(props, BkoText.S("bko_cko_tt_length", "Length"), w.WeaponLength, cw?.WeaponLength);
                AddIntComparison(props, BkoText.S("bko_cko_tt_stack", "Stack Amount"),
                    target.GetModifiedStackCountForUsage(targetUsage),
                    cw != null ? compare.GetModifiedStackCountForUsage(cmpUsage) : (int?)null);
            }
            else if (w.IsAmmo)
            {
                AddDamageComparison(props, BkoText.S("bko_cko_tt_bonus_dmg", "Bonus Damage"),
                    target.GetModifiedThrustDamageForUsage(targetUsage),
                    ItemHelper.GetThrustDamageText(w, target.ItemModifier).ToString(),
                    cw != null ? compare.GetModifiedThrustDamageForUsage(cmpUsage) : (int?)null);
                AddIntComparison(props, BkoText.S("bko_cko_tt_stack", "Stack Amount"),
                    target.GetModifiedStackCountForUsage(targetUsage),
                    cw != null ? compare.GetModifiedStackCountForUsage(cmpUsage) : (int?)null);
            }

            if (target.Item.Weapons.Count > 1)
            {
                var usageNames = new List<string>();
                for (int i = 0; i < target.Item.Weapons.Count; i++)
                {
                    var u = target.Item.Weapons[i];
                    if (u != null && !string.IsNullOrEmpty(u.WeaponDescriptionId))
                    {
                        usageNames.Add(GameTexts.FindText("str_weapon_usage", u.WeaponDescriptionId).ToString());
                    }
                }
                if (usageNames.Count > 0)
                {
                    props.Add(new TooltipProperty(
                        BkoText.S("bko_cko_tt_usages", "Usages"),
                        string.Join(", ", usageNames.Distinct()),
                        0,
                        MutedColor));
                }
            }
        }

        private static bool IsSpecialStanceUsage(WeaponComponentData w)
        {
            string? descId = w.WeaponDescriptionId;
            if (string.IsNullOrEmpty(descId)) return false;
            return descId!.IndexOf("couch", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   descId.IndexOf("bracing", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void AddItemFlagProperties(List<TooltipProperty> props, ItemObject item)
        {
            var entries = new List<(string SpritePath, string Label, Color Color)>();
            var seenEntries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void TryAddFlag(string iconSuffix, string label, Color color)
            {
                if (string.IsNullOrEmpty(iconSuffix) || string.IsNullOrWhiteSpace(label)) return;
                if (!seenEntries.Add($"{iconSuffix}|{label}")) return;
                entries.Add(($"SPGeneral\\{iconSuffix}", label, color));
            }

            if (item.WeaponComponent != null && item.Weapons.Count > 0)
            {
                var validWeapons = new List<(WeaponComponentData Weapon, ItemObject.ItemUsageSetFlags UsageFlags, List<(string Icon, string Label)> Flags)>();
                for (int i = 0; i < item.Weapons.Count; i++)
                {
                    WeaponComponentData? w = item.Weapons[i];
                    if (w == null) continue;

                    ItemObject.ItemUsageSetFlags usageFlags = default;
                    if (!string.IsNullOrEmpty(w.ItemUsage))
                    {
                        try
                        {
                            usageFlags = MBItem.GetItemUsageSetFlags(w.ItemUsage);
                        }
                        catch
                        {
                            usageFlags = default;
                        }
                    }

                    var rawFlags = new List<(string Icon, string Label)>();
                    foreach (var flag in CampaignUIHelper.GetFlagDetailsForWeapon(w, usageFlags))
                    {
                        if (RedundantWeaponClassIcons.Contains(flag.Item1)) continue;
                        rawFlags.Add((flag.Item1, flag.Item2?.ToString() ?? string.Empty));
                    }
                    validWeapons.Add((w, usageFlags, rawFlags));
                }

                // 1. Flag POSITIVI (capacità: Couchable, Braceable, Bonus vs Shield, Dismount, ecc.): UNIONE (OR) su tutti gli usage.
                foreach (var entry in validWeapons)
                {
                    foreach (var (icon, label) in entry.Flags)
                    {
                        if (NegativeFlagIcons.Contains(icon)) continue;
                        TryAddFlag(icon, label, FlagPositiveColor);
                    }
                }

                // 2. Flag NEGATIVI (restrizioni: NotUsableWithOneHand, RequiresNoMount, RequiresNoShield, ecc.):
                //    INTERSEZIONE (AND) solo sugli usage base di combattimento (escludendo posture speciali couch/bracing),
                //    così un uso 2H o Bracing non invalida una lancia 1H o una spada bastarda.
                var baseUsages = validWeapons.Where(v => !IsSpecialStanceUsage(v.Weapon)).ToList();
                if (baseUsages.Count == 0) baseUsages = validWeapons;

                if (baseUsages.Count > 0)
                {
                    var negativeCandidates = baseUsages[0].Flags
                        .Where(f => NegativeFlagIcons.Contains(f.Icon))
                        .ToList();

                    foreach (var (icon, label) in negativeCandidates)
                    {
                        bool appliesToAllBase = baseUsages.All(u =>
                            u.Flags.Any(f => string.Equals(f.Icon, icon, StringComparison.OrdinalIgnoreCase)));
                        if (appliesToAllBase)
                        {
                            TryAddFlag(icon, label, UIColors.NegativeIndicator);
                        }
                    }
                }

                // 3. Indicatore positivo "Usabile a cavallo" per archi/balestre/fionde senza restrizione a cavallo.
                var rangedUsages = baseUsages.Where(v =>
                {
                    ItemObject.ItemTypeEnum wType = WeaponComponentData.GetItemTypeFromWeaponClass(v.Weapon.WeaponClass);
                    return wType is ItemObject.ItemTypeEnum.Bow or ItemObject.ItemTypeEnum.Crossbow or ItemObject.ItemTypeEnum.Sling;
                }).ToList();

                if (rangedUsages.Count > 0)
                {
                    bool allRangedRestrictedOnMount = rangedUsages.All(v =>
                        v.UsageFlags.HasAnyFlag(ItemObject.ItemUsageSetFlags.RequiresNoMount) ||
                        v.Weapon.WeaponFlags.HasAnyFlag(WeaponFlags.CantReloadOnHorseback));
                    if (!allRangedRestrictedOnMount)
                    {
                        TryAddFlag(
                            "MountFlagIcons\\speed_mount",
                            BkoText.S("bko_cko_tt_usable_horseback", "Usable on horseback"),
                            UIColors.PositiveIndicator);
                    }
                }
            }
            else if (item.HasHorseComponent && item.HorseComponent != null && !item.HorseComponent.IsLiveStock)
            {
                if (item.ItemCategory == DefaultItemCategories.PackAnimal)
                {
                    TryAddFlag("MountFlagIcons\\weight_carrying_mount", GameTexts.FindText("str_inventory_flag_carrying_mount").ToString(), MutedColor);
                }
                else
                {
                    TryAddFlag("MountFlagIcons\\speed_mount", GameTexts.FindText("str_inventory_flag_speed_mount").ToString(), FlagPositiveColor);
                }
            }

            if (item.ItemFlags.HasAnyFlag(ItemFlags.NotUsableByFemale))
            {
                TryAddFlag("GeneralFlagIcons\\male_only", GameTexts.FindText("str_inventory_flag_male_only").ToString(), WarningColor);
            }
            if (item.ItemFlags.HasAnyFlag(ItemFlags.NotUsableByMale))
            {
                TryAddFlag("GeneralFlagIcons\\female_only", GameTexts.FindText("str_inventory_flag_female_only").ToString(), WarningColor);
            }

            if (entries.Count == 0) return;

            props.Add(new TooltipProperty(string.Empty, string.Empty, 0, false, TooltipProperty.TooltipPropertyFlags.DefaultSeperator));
            for (int i = 0; i < entries.Count; i++)
            {
                var (spritePath, label, color) = entries[i];
                // Put the icon in the left column (DefinitionLabel) and the text in the right column (ValueLabel)
                // so TooltipPropertyWidget uses the consistent two-column ValueTextBrush font and alignment.
                string iconMarkup = $"<img src=\"{spritePath}\" extend=\"3\">";
                props.Add(new TooltipProperty(iconMarkup, label, 0, color));
            }
        }

        private static int FindComparableWeaponUsageIndex(WeaponComponentData targetWeapon, ItemObject? compareItem)
        {
            if (compareItem == null || compareItem.WeaponComponent == null || compareItem.Weapons.Count == 0)
                return -1;

            if (ItemHelper.IsWeaponComparableWithUsage(compareItem, targetWeapon.WeaponDescriptionId, out int exactIdx))
                return exactIdx;

            WeaponComponentData? cmpPrimary = compareItem.PrimaryWeapon;
            if (cmpPrimary == null) return -1;

            if (targetWeapon.IsMeleeWeapon && cmpPrimary.IsMeleeWeapon) return 0;
            if (targetWeapon.IsShield && cmpPrimary.IsShield) return 0;
            if (targetWeapon.IsAmmo && cmpPrimary.IsAmmo) return 0;
            if (targetWeapon.IsRangedWeapon && cmpPrimary.IsRangedWeapon && targetWeapon.IsConsumable == cmpPrimary.IsConsumable) return 0;

            return -1;
        }

        private static string GetItemTypeLabel(ItemObject item)
        {
            if (item.WeaponComponent != null && item.PrimaryWeapon != null)
            {
                return GameTexts.FindText("str_inventory_weapon", item.PrimaryWeapon.WeaponClass.ToString()).ToString();
            }
            return GameTexts.FindText("str_inventory_type_" + (int)item.Type).ToString();
        }

        private static void AddIntComparison(List<TooltipProperty> props, string label, int targetVal, int? cmpVal, bool lowerIsBetter = false, string prefix = "")
        {
            if (!cmpVal.HasValue)
            {
                props.Add(new TooltipProperty(label, $"{prefix}{targetVal}", 0));
                return;
            }

            int diff = targetVal - cmpVal.Value;
            if (diff == 0)
            {
                props.Add(new TooltipProperty(label, $"{prefix}{targetVal}", 0));
                return;
            }

            bool isBetter = lowerIsBetter ? diff < 0 : diff > 0;
            string sign = diff > 0 ? "+" : string.Empty;
            string valueStr = $"{prefix}{targetVal} ({sign}{diff} vs {prefix}{cmpVal.Value})";
            props.Add(new TooltipProperty(label, valueStr, 0, isBetter ? UIColors.PositiveIndicator : UIColors.NegativeIndicator));
        }

        private static void AddFloatComparison(List<TooltipProperty> props, string label, float targetVal, float? cmpVal, bool lowerIsBetter = false)
        {
            if (!cmpVal.HasValue)
            {
                props.Add(new TooltipProperty(label, $"{targetVal:0.0}", 0));
                return;
            }

            float diff = targetVal - cmpVal.Value;
            if (Math.Abs(diff) < 0.05f)
            {
                props.Add(new TooltipProperty(label, $"{targetVal:0.0}", 0));
                return;
            }

            bool isBetter = lowerIsBetter ? diff < 0f : diff > 0f;
            string sign = diff > 0f ? "+" : string.Empty;
            string valueStr = $"{targetVal:0.0} ({sign}{diff:0.0} vs {cmpVal.Value:0.0})";
            props.Add(new TooltipProperty(label, valueStr, 0, isBetter ? UIColors.PositiveIndicator : UIColors.NegativeIndicator));
        }

        private static void AddDamageComparison(List<TooltipProperty> props, string label, int targetDmg, string formattedTarget, int? cmpDmg)
        {
            if (!cmpDmg.HasValue)
            {
                props.Add(new TooltipProperty(label, formattedTarget, 0));
                return;
            }

            int diff = targetDmg - cmpDmg.Value;
            if (diff == 0)
            {
                props.Add(new TooltipProperty(label, formattedTarget, 0));
                return;
            }

            string sign = diff > 0 ? "+" : string.Empty;
            string valueStr = $"{formattedTarget} ({sign}{diff} vs {cmpDmg.Value})";
            props.Add(new TooltipProperty(label, valueStr, 0, diff > 0 ? UIColors.PositiveIndicator : UIColors.NegativeIndicator));
        }
    }
}
