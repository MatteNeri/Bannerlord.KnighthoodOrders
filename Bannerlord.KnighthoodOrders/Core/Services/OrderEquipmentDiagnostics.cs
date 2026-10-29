using System;
using System.Collections.Generic;
using System.Linq;
using Bannerlord.KnighthoodOrders.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    /// <summary>Read-only checks after native XML loading; never repairs or creates campaign objects.</summary>
    public static class OrderEquipmentDiagnostics
    {
        public static IReadOnlyList<string> ValidateOrder(KnighthoodOrder order)
        {
            var failures = new List<string>();
            var inspected = new HashSet<string>(StringComparer.Ordinal);
            var rosters = new List<object>();

            void InspectItem(ItemObject? item, string id)
            {
                if (!inspected.Add(id)) return;
                if (item == null)
                {
                    failures.Add($"Item '{id}' is missing from the object database.");
                    return;
                }
                if (!item.IsReady || item.ItemType == ItemObject.ItemTypeEnum.Invalid)
                    failures.Add($"Item '{id}' is not ready or has an invalid type (XML loading may have stopped).");

                bool weaponExpected = item.ItemType is ItemObject.ItemTypeEnum.OneHandedWeapon
                    or ItemObject.ItemTypeEnum.TwoHandedWeapon or ItemObject.ItemTypeEnum.Polearm
                    or ItemObject.ItemTypeEnum.Bow or ItemObject.ItemTypeEnum.Crossbow
                    or ItemObject.ItemTypeEnum.Thrown or ItemObject.ItemTypeEnum.Arrows
                    or ItemObject.ItemTypeEnum.Bolts or ItemObject.ItemTypeEnum.Shield;
                if (weaponExpected)
                {
                    WeaponComponentData? weapon = item.WeaponComponent?.Weapons.FirstOrDefault();
                    if (weapon == null)
                        failures.Add($"Item '{id}' has no weapon component/statistics.");
                    else
                    {
                        if (item.ItemType != ItemObject.ItemTypeEnum.Shield &&
                            weapon.ThrustDamage <= 0 && weapon.SwingDamage <= 0)
                            failures.Add($"Item '{id}' has no positive weapon damage.");
                        if (item.ItemType is ItemObject.ItemTypeEnum.Thrown
                            or ItemObject.ItemTypeEnum.Arrows or ItemObject.ItemTypeEnum.Bolts)
                        {
                            if (weapon.MaxDataValue <= 0)
                                failures.Add($"Item '{id}' has no ammunition stack.");
                        }
                    }
                }
                if (item.ItemType is ItemObject.ItemTypeEnum.HeadArmor or ItemObject.ItemTypeEnum.BodyArmor)
                {
                    ArmorComponent? armor = item.ArmorComponent;
                    if (armor == null || (item.ItemType == ItemObject.ItemTypeEnum.HeadArmor
                        ? armor.HeadArmor <= 0 : armor.BodyArmor <= 0))
                        failures.Add($"Item '{id}' has no valid armor component/protection.");
                }
            }

            foreach (OrderArmoryItem offer in order.ArmoryItems)
                InspectItem(MBObjectManager.Instance?.GetObject<ItemObject>(offer.ItemId), offer.ItemId);

            var definitions = new List<OrderTroopDefinition>(order.Troops);
            if (!string.IsNullOrWhiteSpace(order.PreceptorId))
                definitions.Add(new OrderTroopDefinition { Id = order.PreceptorId });
            foreach (OrderTroopDefinition definition in definitions)
            {
                CharacterObject? troop = MBObjectManager.Instance?.GetObject<CharacterObject>(definition.Id);
                if (troop == null || !troop.IsReady)
                {
                    failures.Add($"Troop '{definition.Id}' is missing or not ready.");
                    continue;
                }

                Equipment[] sets = troop.BattleEquipments.ToArray();
                if (sets.Length == 0) failures.Add($"Troop '{definition.Id}' has no battle equipment.");
                for (int setIndex = 0; setIndex < sets.Length; setIndex++)
                {
                    Equipment set = sets[setIndex];
                    var slots = new List<object>();
                    var weapons = new List<WeaponComponentData>();
                    for (int index = 0; index < (int)EquipmentIndex.NumEquipmentSetSlots; index++)
                    {
                        EquipmentIndex slot = (EquipmentIndex)index;
                        ItemObject? item = set[slot].Item;
                        if (item == null) continue;
                        InspectItem(item, item.StringId);
                        WeaponComponentData? weapon = item.WeaponComponent?.Weapons.FirstOrDefault();
                        if (index < (int)EquipmentIndex.NumPrimaryWeaponSlots && weapon != null)
                            weapons.Add(weapon);
                        slots.Add(new
                        {
                            slot = slot.ToString(), item_id = item.StringId, ready = item.IsReady,
                            item_type = item.ItemType.ToString(), weapon_class = weapon?.WeaponClass.ToString(),
                            stack = weapon?.MaxDataValue, thrust_damage = weapon?.ThrustDamage,
                            swing_damage = weapon?.SwingDamage, head_armor = item.ArmorComponent?.HeadArmor,
                            body_armor = item.ArmorComponent?.BodyArmor
                        });
                    }
                    foreach (WeaponComponentData ranged in weapons.Where(w =>
                        w.WeaponClass is WeaponClass.Bow or WeaponClass.Crossbow))
                    {
                        if (!weapons.Any(w => w.WeaponClass == ranged.AmmoClass && w.MaxDataValue > 0))
                            failures.Add($"Troop '{definition.Id}', set {setIndex}: {ranged.WeaponClass} has no usable {ranged.AmmoClass} ammunition.");
                    }
                    rosters.Add(new { troop_id = definition.Id, set_index = setIndex, set_count = sets.Length, slots });
                }
            }

            CampaignDiagnosticsLogger.Log("equipment_validation", new
            {
                order_id = order.Id, item_count = inspected.Count,
                passed = failures.Count == 0, failures, rosters
            });
            return failures;
        }
    }
}
