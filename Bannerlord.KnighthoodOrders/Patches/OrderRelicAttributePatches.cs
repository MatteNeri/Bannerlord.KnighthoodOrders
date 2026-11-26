using System;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Services;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Patches
{
    internal static class OrderRelicAttributeHelper
    {
        internal static string ResolveAttributeDisplayName(string attrId)
        {
            if (string.IsNullOrWhiteSpace(attrId)) return string.Empty;
            var attr = MBObjectManager.Instance?.GetObject<CharacterAttribute>(attrId.ToLowerInvariant());
            return attr?.Name?.ToString() ?? attrId;
        }
    }
    public sealed class OrderRelicAttributePropertyOwner : IReadOnlyPropertyOwner<CharacterAttribute>
    {
        private readonly IReadOnlyPropertyOwner<CharacterAttribute> _inner;
        private readonly string _boostedAttributeId;

        public OrderRelicAttributePropertyOwner(IReadOnlyPropertyOwner<CharacterAttribute> inner, string boostedAttributeId)
        {
            _inner = inner;
            _boostedAttributeId = boostedAttributeId;
        }

        public int GetPropertyValue(CharacterAttribute attribute)
        {
            int baseVal = _inner?.GetPropertyValue(attribute) ?? 0;
            if (attribute != null && string.Equals(attribute.StringId, _boostedAttributeId, StringComparison.OrdinalIgnoreCase))
            {
                return baseVal + 1;
            }
            return baseVal;
        }

        public bool HasProperty(CharacterAttribute attribute)
        {
            if (attribute != null && string.Equals(attribute.StringId, _boostedAttributeId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return attribute != null && (_inner?.HasProperty(attribute) ?? false);
        }
    }

    [HarmonyPatch(typeof(Hero), nameof(Hero.GetAttributeValue))]
    public static class HeroGetAttributeValuePatch
    {
        public static void Postfix(Hero __instance, CharacterAttribute charAttribute, ref int __result)
        {
            if (__instance == null || charAttribute == null) return;
            var headItem = __instance.BattleEquipment?[EquipmentIndex.Head].Item;
            if (headItem == null) return;
            if (KnighthoodOrderManager.Instance.RelicHelmetAttributeByItemId.TryGetValue(headItem.StringId, out var attrId))
            {
                if (string.Equals(charAttribute.StringId, attrId, StringComparison.OrdinalIgnoreCase))
                {
                    __result += 1;
                }
            }
        }
    }

    [HarmonyPatch(typeof(Hero), "get_CharacterAttributes")]
    public static class HeroCharacterAttributesPatch
    {
        public static void Postfix(Hero __instance, ref IReadOnlyPropertyOwner<CharacterAttribute> __result)
        {
            if (__instance == null || __result == null) return;
            if (__result is OrderRelicAttributePropertyOwner) return;
            var headItem = __instance.BattleEquipment?[EquipmentIndex.Head].Item;
            if (headItem == null) return;
            if (KnighthoodOrderManager.Instance.RelicHelmetAttributeByItemId.TryGetValue(headItem.StringId, out var attrId))
            {
                __result = new OrderRelicAttributePropertyOwner(__result, attrId);
            }
        }
    }

    [HarmonyPatch(typeof(ItemMenuVM), "RefreshItemTooltips")]
    public static class ItemMenuVMRefreshItemTooltipsPatch
    {
        public static void Postfix(ItemMenuVM __instance, ItemVM item)
        {
            try
            {
                if (__instance == null || item == null) return;
                var itemObj = item.ItemRosterElement.EquipmentElement.Item;
                if (itemObj == null) return;
                if (KnighthoodOrderManager.Instance.RelicHelmetAttributeByItemId.TryGetValue(itemObj.StringId, out var attrId))
                {
                    string attrName = OrderRelicAttributeHelper.ResolveAttributeDisplayName(attrId);
                    string label = BkoText.S("bko_relic_bonus_tooltip_label", "Relic Blessing");
                    string val = $"+1 {attrName}";
                    __instance.TargetItemProperties.Add(new ItemMenuTooltipPropertyVM(label, val, 0, false, null));
                }
            }
            catch (Exception ex)
            {
                TaleWorlds.Library.Debug.Print($"[BKO] Errore in ItemMenuVMRefreshItemTooltipsPatch: {ex}");
            }
        }
    }

    [HarmonyPatch(typeof(TooltipRefresherCollection), nameof(TooltipRefresherCollection.RefreshItemTooltip))]
    public static class TooltipRefresherCollectionRefreshItemTooltipPatch
    {
        public static void Postfix(PropertyBasedTooltipVM propertyBasedTooltipVM, object[] args)
        {
            try
            {
                if (propertyBasedTooltipVM == null || args == null || args.Length == 0) return;
                EquipmentElement? eqElem = args[0] as EquipmentElement?;
                if (!eqElem.HasValue || eqElem.Value.Item == null) return;
                var item = eqElem.Value.Item;
                if (KnighthoodOrderManager.Instance.RelicHelmetAttributeByItemId.TryGetValue(item.StringId, out var attrId))
                {
                    string attrName = OrderRelicAttributeHelper.ResolveAttributeDisplayName(attrId);
                    string label = BkoText.S("bko_relic_bonus_tooltip_label", "Relic Blessing");
                    string val = $"+1 {attrName}";
                    propertyBasedTooltipVM.AddProperty(label, val);
                }
            }
            catch (Exception ex)
            {
                TaleWorlds.Library.Debug.Print($"[BKO] Errore in TooltipRefresherCollectionRefreshItemTooltipPatch: {ex}");
            }
        }
    }
}
