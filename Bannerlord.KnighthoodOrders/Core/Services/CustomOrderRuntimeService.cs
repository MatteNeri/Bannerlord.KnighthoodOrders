using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    public static class CustomOrderRuntimeService
    {
        private sealed class TroopXmlBaseline
        {
            public string Name = string.Empty;
            public string CultureId = "empire";
            public bool IsFemale;
            public int Level;
            public bool HiddenInEncyclopedia;
            public FormationClass DefaultFormationClass;
            public bool IsMounted;
            public bool IsRanged;
            public Dictionary<string, int> Skills = new(StringComparer.OrdinalIgnoreCase);
            public Equipment BattleEquipment = new(Equipment.EquipmentType.Battle);
        }

        private static readonly Dictionary<string, TroopXmlBaseline> _baselines = new(StringComparer.OrdinalIgnoreCase);
        private static bool _baselineCaptured;

        private static readonly FieldInfo? _basicNameField =
            typeof(BasicCharacterObject).GetField("_basicName", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly PropertyInfo? _defaultFormationClassProp =
            typeof(BasicCharacterObject).GetProperty("DefaultFormationClass", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        private static readonly FieldInfo? _isMountedField =
            typeof(BasicCharacterObject).GetField("_isMounted", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo? _isRangedField =
            typeof(BasicCharacterObject).GetField("_isRanged", BindingFlags.Instance | BindingFlags.NonPublic);

        public static void CaptureXmlBaselineOnce()
        {
            if (_baselineCaptured) return;
            foreach (string troopId in new[]
                     {
                         CustomOrderConstants.SquireTroopId,
                         CustomOrderConstants.KnightTroopId,
                         CustomOrderConstants.PreceptorTroopId
                     })
            {
                var troop = MBObjectManager.Instance?.GetObject<CharacterObject>(troopId);
                if (troop == null) continue;

                var baseline = new TroopXmlBaseline
                {
                    Name = troop.Name?.ToString() ?? troopId,
                    CultureId = troop.Culture?.StringId ?? "empire",
                    IsFemale = troop.IsFemale,
                    Level = troop.Level,
                    HiddenInEncyclopedia = troop.HiddenInEncyclopedia,
                    DefaultFormationClass = troop.DefaultFormationClass,
                    IsMounted = troop.IsMounted,
                    IsRanged = troop.IsRanged,
                    BattleEquipment = troop.FirstBattleEquipment != null
                        ? troop.FirstBattleEquipment.Clone()
                        : new Equipment(Equipment.EquipmentType.Battle)
                };

                foreach (SkillObject skill in TaleWorlds.CampaignSystem.Extensions.Skills.All)
                {
                    baseline.Skills[skill.StringId] = troop.GetSkillValue(skill);
                }

                _baselines[troopId] = baseline;
            }

            _baselineCaptured = _baselines.Count > 0;
        }

        public static CustomOrderData CreateInitialOrder(string orderName, string cultureId, string bannerCode, Settlement homeSettlement)
        {
            string normalizedCulture = string.IsNullOrWhiteSpace(cultureId) ? "empire" : cultureId.Trim().ToLowerInvariant();
            string cleanName = string.IsNullOrWhiteSpace(orderName) ? "Custom Order" : orderName.Trim();

            var data = new CustomOrderData
            {
                OrderName = cleanName,
                CultureId = normalizedCulture,
                BannerCode = bannerCode ?? string.Empty,
                HomeSettlementId = homeSettlement?.StringId ?? string.Empty,
                FoundedAt = CampaignTime.Now,
                SquireProfile = CreateStarterSquireProfile(cleanName, normalizedCulture),
                KnightProfile = CreateStarterKnightProfile(cleanName, normalizedCulture)
            };

            RegisterProfileItemsInCatalog(data, data.SquireProfile);
            RegisterProfileItemsInCatalog(data, data.KnightProfile);
            return data;
        }

        public static int GetTroopTierForLevel(int level) => Math.Max(1, (int)Math.Ceiling((level - 5f) / 5f));

        public static int CalculateRecruitGoldCost(CustomOrderTroopProfile? profile, CustomOrderTroopRole role)
        {
            int tier = GetTroopTierForLevel(profile?.Level ?? (role == CustomOrderTroopRole.Knight ? 21 : 16));
            int baseCost = role == CustomOrderTroopRole.Knight ? 500 : 250;
            int stepPerTier = role == CustomOrderTroopRole.Knight ? 140 : 80;
            int tiersAboveStart = Math.Max(0, tier - (role == CustomOrderTroopRole.Knight ? 4 : 3));
            return baseCost + tiersAboveStart * stepPerTier;
        }

        private static CustomOrderTroopProfile CreateStarterSquireProfile(string orderName, string cultureId)
        {
            var profile = new CustomOrderTroopProfile
            {
                Name = $"{orderName} Squire",
                IsFemale = false,
                Level = 16,
                Skills = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                {
                    ["OneHanded"] = 80,
                    ["TwoHanded"] = 60,
                    ["Polearm"] = 70,
                    ["Bow"] = 60,
                    ["Crossbow"] = 60,
                    ["Throwing"] = 60,
                    ["Riding"] = 60,
                    ["Athletics"] = 80
                },
                EquipmentSlots = GetStarterSquireEquipment(cultureId)
            };
            return profile;
        }

        private static CustomOrderTroopProfile CreateStarterKnightProfile(string orderName, string cultureId)
        {
            var profile = new CustomOrderTroopProfile
            {
                Name = $"{orderName} Knight",
                IsFemale = false,
                Level = 21,
                Skills = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                {
                    ["OneHanded"] = 110,
                    ["TwoHanded"] = 90,
                    ["Polearm"] = 110,
                    ["Bow"] = 80,
                    ["Crossbow"] = 80,
                    ["Throwing"] = 80,
                    ["Riding"] = 110,
                    ["Athletics"] = 100
                },
                EquipmentSlots = GetStarterKnightEquipment(cultureId)
            };
            return profile;
        }

        private static Dictionary<int, string> GetStarterSquireEquipment(string cultureId)
        {
            // Every starter piece is calibrated <= Tier 4 so it can always be unequipped and re-equipped at Chapter Tier 1.
            return cultureId switch
            {
                "vlandia" => new Dictionary<int, string>
                {
                    [(int)EquipmentIndex.WeaponItemBeginSlot] = "vlandia_sword_1_t2",
                    [(int)EquipmentIndex.Weapon1] = "western_kite_shield",
                    [(int)EquipmentIndex.Body] = "gambeson_b",
                    [(int)EquipmentIndex.Leg] = "mail_cavalier_boots",
                    [(int)EquipmentIndex.Head] = "nasal_helmet_over_cloth_headwrap",
                    [(int)EquipmentIndex.Gloves] = "leather_gloves"
                },
                "sturgia" => new Dictionary<int, string>
                {
                    [(int)EquipmentIndex.WeaponItemBeginSlot] = "sturgia_sword_1_t2",
                    [(int)EquipmentIndex.Weapon1] = "viking_round_shield",
                    [(int)EquipmentIndex.Body] = "northern_leather_tabard",
                    [(int)EquipmentIndex.Leg] = "sturgia_boots_b",
                    [(int)EquipmentIndex.Head] = "nasalhelm_over_leather",
                    [(int)EquipmentIndex.Gloves] = "leather_gloves"
                },
                "battania" => new Dictionary<int, string>
                {
                    [(int)EquipmentIndex.WeaponItemBeginSlot] = "battania_sword_1_t2",
                    [(int)EquipmentIndex.Weapon1] = "battania_large_shield_a",
                    [(int)EquipmentIndex.Body] = "battanian_chainmail_armor_b",
                    [(int)EquipmentIndex.Leg] = "highland_boots",
                    [(int)EquipmentIndex.Head] = "roughscale_helmet",
                    [(int)EquipmentIndex.Gloves] = "highland_gloves"
                },
                "khuzait" => new Dictionary<int, string>
                {
                    [(int)EquipmentIndex.WeaponItemBeginSlot] = "khuzait_sword_1_t2",
                    [(int)EquipmentIndex.Weapon1] = "steppe_heavy_bow",
                    [(int)EquipmentIndex.Weapon2] = "steppe_arrows",
                    [(int)EquipmentIndex.Body] = "khuzait_lamellar_strapped",
                    [(int)EquipmentIndex.Leg] = "eastern_leather_boots",
                    [(int)EquipmentIndex.Head] = "plumed_fur_lined_helmet",
                    [(int)EquipmentIndex.Gloves] = "steppe_leather_vambraces"
                },
                "aserai" => new Dictionary<int, string>
                {
                    [(int)EquipmentIndex.WeaponItemBeginSlot] = "aserai_sword_1_t2",
                    [(int)EquipmentIndex.Weapon1] = "desert_round_shield",
                    [(int)EquipmentIndex.Body] = "desert_padded_cloth",
                    [(int)EquipmentIndex.Leg] = "wrapped_shoes",
                    [(int)EquipmentIndex.Head] = "closed_desert_helmet",
                    [(int)EquipmentIndex.Gloves] = "guarded_padded_vambrace"
                },
                _ => new Dictionary<int, string>
                {
                    [(int)EquipmentIndex.WeaponItemBeginSlot] = "empire_sword_1_t2",
                    [(int)EquipmentIndex.Weapon1] = "old_kite_shield",
                    [(int)EquipmentIndex.Body] = "basic_imperial_leather_armor",
                    [(int)EquipmentIndex.Leg] = "strapped_leather_boots",
                    [(int)EquipmentIndex.Head] = "roundkettle_over_laced_cloth",
                    [(int)EquipmentIndex.Gloves] = "padded_mitten"
                }
            };
        }

        private static Dictionary<int, string> GetStarterKnightEquipment(string cultureId)
        {
            // Every starter piece is calibrated <= Tier 4 so removing and re-equipping it never hits Chapter Tier 1 caps.
            return cultureId switch
            {
                "vlandia" => new Dictionary<int, string>
                {
                    [(int)EquipmentIndex.WeaponItemBeginSlot] = "vlandia_lance_1_t3",
                    [(int)EquipmentIndex.Weapon1] = "vlandia_sword_2_t3",
                    [(int)EquipmentIndex.Weapon2] = "heavy_heater_shield",
                    [(int)EquipmentIndex.ArmorItemEndSlot] = "vlandia_horse",
                    [(int)EquipmentIndex.HorseHarness] = "light_harness",
                    [(int)EquipmentIndex.Body] = "banded_leather_over_mail",
                    [(int)EquipmentIndex.Leg] = "mail_chausses",
                    [(int)EquipmentIndex.Head] = "kettle_helmet_with_leather",
                    [(int)EquipmentIndex.Gloves] = "mail_mitten"
                },
                "sturgia" => new Dictionary<int, string>
                {
                    [(int)EquipmentIndex.WeaponItemBeginSlot] = "northern_spear_2_t3",
                    [(int)EquipmentIndex.Weapon1] = "sturgia_sword_2_t3",
                    [(int)EquipmentIndex.Weapon2] = "northern_horsemans_shield",
                    [(int)EquipmentIndex.ArmorItemEndSlot] = "sturgia_horse",
                    [(int)EquipmentIndex.HorseHarness] = "northern_noble_harness",
                    [(int)EquipmentIndex.Body] = "nordic_lamellar_armor",
                    [(int)EquipmentIndex.Leg] = "northern_plated_boots",
                    [(int)EquipmentIndex.Head] = "nasalhelm_over_mail",
                    [(int)EquipmentIndex.Gloves] = "northern_plated_gloves"
                },
                "battania" => new Dictionary<int, string>
                {
                    [(int)EquipmentIndex.WeaponItemBeginSlot] = "highland_spear_3_t3",
                    [(int)EquipmentIndex.Weapon1] = "battania_sword_2_t3",
                    [(int)EquipmentIndex.Weapon2] = "battania_large_shield_a",
                    [(int)EquipmentIndex.ArmorItemEndSlot] = "battania_horse",
                    [(int)EquipmentIndex.HorseHarness] = "battania_horse_harness",
                    [(int)EquipmentIndex.Body] = "ranger_mail",
                    [(int)EquipmentIndex.Leg] = "battania_warlord_boots",
                    [(int)EquipmentIndex.Head] = "battania_earmuff_helmet_b",
                    [(int)EquipmentIndex.Gloves] = "battania_noble_bracers"
                },
                "khuzait" => new Dictionary<int, string>
                {
                    [(int)EquipmentIndex.WeaponItemBeginSlot] = "khuzait_lance_1_t3",
                    [(int)EquipmentIndex.Weapon1] = "khuzait_sword_2_t3",
                    [(int)EquipmentIndex.Weapon2] = "steppe_heavy_bow",
                    [(int)EquipmentIndex.Weapon3] = "steppe_arrows",
                    [(int)EquipmentIndex.ArmorItemEndSlot] = "khuzait_horse",
                    [(int)EquipmentIndex.HorseHarness] = "steppe_half_barding",
                    [(int)EquipmentIndex.Body] = "leather_lamellar_armor",
                    [(int)EquipmentIndex.Leg] = "reinforced_suede_boots",
                    [(int)EquipmentIndex.Head] = "steppe_helmet",
                    [(int)EquipmentIndex.Gloves] = "khuzait_heavy_armor_bracer"
                },
                "aserai" => new Dictionary<int, string>
                {
                    [(int)EquipmentIndex.WeaponItemBeginSlot] = "southern_spear_3_t3",
                    [(int)EquipmentIndex.Weapon1] = "aserai_sword_3_t3",
                    [(int)EquipmentIndex.Weapon2] = "desert_round_shield",
                    [(int)EquipmentIndex.ArmorItemEndSlot] = "aserai_horse",
                    [(int)EquipmentIndex.HorseHarness] = "desert_cloth_harness",
                    [(int)EquipmentIndex.Body] = "southern_lamellar_armor",
                    [(int)EquipmentIndex.Leg] = "wrapped_shoes",
                    [(int)EquipmentIndex.Head] = "pointed_skullcap_over_mail",
                    [(int)EquipmentIndex.Gloves] = "mail_mitten_e"
                },
                _ => new Dictionary<int, string>
                {
                    [(int)EquipmentIndex.WeaponItemBeginSlot] = "empire_sword_2_t3",
                    [(int)EquipmentIndex.Weapon1] = "empire_lance_1_t3",
                    [(int)EquipmentIndex.Weapon2] = "western_riders_kite_shield",
                    [(int)EquipmentIndex.ArmorItemEndSlot] = "empire_horse",
                    [(int)EquipmentIndex.HorseHarness] = "stripped_leather_harness",
                    [(int)EquipmentIndex.Body] = "imperial_lamellar_over_leather",
                    [(int)EquipmentIndex.Leg] = "decorated_imperial_boots",
                    [(int)EquipmentIndex.Head] = "ironlame_feathered_spangenhelm",
                    [(int)EquipmentIndex.Gloves] = "decorated_imperial_gauntlets"
                }
            };
        }

        private static void RegisterProfileItemsInCatalog(CustomOrderData data, CustomOrderTroopProfile profile)
        {
            foreach (string itemId in profile.EquipmentSlots.Values)
            {
                if (string.IsNullOrWhiteSpace(itemId)) continue;
                var item = MBObjectManager.Instance?.GetObject<ItemObject>(itemId);
                if (item == null || item == DefaultItems.Trash || !item.IsReady) continue;
                if (!data.Catalog.ContainsKey(item.StringId))
                {
                    data.Catalog[item.StringId] = new CustomOrderCatalogEntry
                    {
                        ItemId = item.StringId,
                        ItemRef = item,
                        QualityTier = 0,
                        UnlockedAt = CampaignTime.Now
                    };
                }
            }
        }

        public static void ApplyOrReset(CustomOrderData? data)
        {
            CaptureXmlBaselineOnce();
            OrderBannerService.InvalidateOrder(CustomOrderConstants.OrderId);

            if (data == null)
            {
                RestoreBaselines();
                KnighthoodOrderManager.Instance.UnregisterRuntimeOrder(CustomOrderConstants.OrderId);
                return;
            }

            var order = BuildRuntimeOrder(data);
            KnighthoodOrderManager.Instance.RegisterRuntimeOrder(order);

            var squire = MBObjectManager.Instance?.GetObject<CharacterObject>(CustomOrderConstants.SquireTroopId);
            var knight = MBObjectManager.Instance?.GetObject<CharacterObject>(CustomOrderConstants.KnightTroopId);
            var preceptor = MBObjectManager.Instance?.GetObject<CharacterObject>(CustomOrderConstants.PreceptorTroopId);

            if (squire != null) ApplyTroopProfile(squire, data.SquireProfile, data, isPreceptor: false);
            if (knight != null) ApplyTroopProfile(knight, data.KnightProfile, data, isPreceptor: false);
            if (preceptor != null) ApplyTroopProfile(preceptor, data.KnightProfile, data, isPreceptor: true);
        }

        public static KnighthoodOrder BuildRuntimeOrder(CustomOrderData data)
        {
            var order = new KnighthoodOrder
            {
                Id = CustomOrderConstants.OrderId,
                CultureId = data.CultureId,
                BannerCode = data.BannerCode,
                Name = new TextObject("{=!}" + data.OrderName),
                Description = BkoText.T("bko_cko_order_desc", "A personal knighthood order founded and equipped by {CLAN_NAME}.",
                    ("CLAN_NAME", Clan.PlayerClan?.Name?.ToString() ?? "the ruling clan")),
                CanFoundChapter = true,
                IsLandless = false,
                IsCustomPlayerOrder = true,
                PreceptorId = CustomOrderConstants.PreceptorTroopId,
                GrandmasterName = Hero.MainHero?.Name?.ToString() ?? string.Empty,
                GrandmasterSettlementId = data.HomeSettlementId,
                Requirements = new FoundingRequirements
                {
                    MinClanTier = 1,
                    MinRelation = 0,
                    MinSettlementSecurity = 0f,
                    GoldCost = CustomOrderConstants.FoundingGoldCost,
                    InfluenceCost = 0
                },
                MembershipRequirements = new MembershipRequirements
                {
                    MinClanTier = 1,
                    MinRelation = 0
                },
                Effects = new SettlementEffects
                {
                    GarrisonXpBonus = 25,
                    FoodDrain = 1.5f,
                    TaxPenaltyPercentage = 0.02f
                },
                Patrol = new PatrolSettings
                {
                    Enabled = true,
                    SpawnIntervalDays = 7
                },
                Troops = new List<OrderTroopDefinition>
                {
                    new OrderTroopDefinition
                    {
                        Id = CustomOrderConstants.SquireTroopId,
                        Role = "Bulwark",
                        Tier = GetTroopTierForLevel(data.SquireProfile.Level),
                        MinChapterTier = 1,
                        Name = new TextObject("{=!}" + data.SquireProfile.Name),
                        RecruitPackageSize = 2,
                        RecruitMinRank = 2,
                        RecruitMinChapterTier = 1,
                        RecruitGoldCost = CalculateRecruitGoldCost(data.SquireProfile, CustomOrderTroopRole.Squire),
                        RecruitGoldCostRank4 = (int)(CalculateRecruitGoldCost(data.SquireProfile, CustomOrderTroopRole.Squire) * 0.85f)
                    },
                    new OrderTroopDefinition
                    {
                        Id = CustomOrderConstants.KnightTroopId,
                        Role = "Knight",
                        Tier = GetTroopTierForLevel(data.KnightProfile.Level),
                        MinChapterTier = 2,
                        Name = new TextObject("{=!}" + data.KnightProfile.Name),
                        RecruitPackageSize = 1,
                        RecruitMinRank = 3,
                        RecruitMinChapterTier = 2,
                        RecruitGoldCost = CalculateRecruitGoldCost(data.KnightProfile, CustomOrderTroopRole.Knight),
                        RecruitGoldCostRank4 = (int)(CalculateRecruitGoldCost(data.KnightProfile, CustomOrderTroopRole.Knight) * 0.85f)
                    }
                }
            };

            return order;
        }

        public static void ApplyTroopProfile(CharacterObject troop, CustomOrderTroopProfile profile, CustomOrderData data, bool isPreceptor)
        {
            if (troop == null || profile == null) return;

            CultureObject? culture = MBObjectManager.Instance?.GetObject<CultureObject>(data.CultureId);
            if (culture != null)
            {
                ((BasicCharacterObject)troop).Culture = culture;
            }

            ((BasicCharacterObject)troop).IsFemale = profile.IsFemale;
            ((BasicCharacterObject)troop).Level = isPreceptor ? Math.Max(26, profile.Level + 4) : Math.Max(11, profile.Level);
            troop.HiddenInEncyclopedia = isPreceptor;

            string displayName = isPreceptor ? $"{data.OrderName} Preceptor" : profile.Name;
            if (!string.IsNullOrWhiteSpace(displayName))
            {
                _basicNameField?.SetValue(troop, new TextObject("{=!}" + displayName));
            }

            var skillsProp = troop.GetDefaultCharacterSkills()?.Skills;
            if (skillsProp != null)
            {
                foreach (SkillObject skill in TaleWorlds.CampaignSystem.Extensions.Skills.All)
                {
                    if (profile.Skills.TryGetValue(skill.StringId, out int val))
                    {
                        skillsProp.SetPropertyValue(skill, isPreceptor ? val + 25 : val);
                    }
                    else if (isPreceptor && (skill == DefaultSkills.Tactics || skill == DefaultSkills.Leadership))
                    {
                        skillsProp.SetPropertyValue(skill, 180);
                    }
                }
            }

            Equipment? battleEq = troop.FirstBattleEquipment;
            if (battleEq != null)
            {
                var invalidSlots = new List<int>();
                for (int i = 0; i < (int)EquipmentIndex.NumEquipmentSetSlots; i++)
                {
                    EquipmentIndex slot = (EquipmentIndex)i;
                    if (profile.EquipmentSlots.TryGetValue(i, out string? itemId) && !string.IsNullOrWhiteSpace(itemId))
                    {
                        ItemObject? item = ResolveCatalogItem(data, itemId);
                        if (item != null)
                        {
                            battleEq[slot] = CustomOrderForgeService.CreateModifiedEquipmentElement(data, item);
                        }
                        else
                        {
                            battleEq[slot] = default;
                            if (!isPreceptor) invalidSlots.Add(i);
                        }
                    }
                    else
                    {
                        battleEq[slot] = default;
                    }
                }
                foreach (int badSlot in invalidSlots)
                {
                    profile.EquipmentSlots.Remove(badSlot);
                }
                UpdateTroopFormationFromEquipment(troop, battleEq);
            }
        }

        public static ItemObject? ResolveCatalogItem(CustomOrderData data, string itemId)
        {
            ItemObject? item = MBObjectManager.Instance?.GetObject<ItemObject>(itemId);
            if ((item == null || item == DefaultItems.Trash || !item.IsReady) &&
                data.Catalog.TryGetValue(itemId, out var entry) &&
                entry.ItemRef != null && entry.ItemRef != DefaultItems.Trash && entry.ItemRef.IsReady)
            {
                item = entry.ItemRef;
            }
            if (item == null || item == DefaultItems.Trash || !item.IsReady) return null;
            return item;
        }

        private static void UpdateTroopFormationFromEquipment(CharacterObject troop, Equipment equipment)
        {
            bool hasMount = !equipment[EquipmentIndex.ArmorItemEndSlot].IsEmpty &&
                            (equipment[EquipmentIndex.ArmorItemEndSlot].Item?.HasHorseComponent ?? false);
            bool hasRanged = false;
            for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumAllWeaponSlots; slot++)
            {
                var item = equipment[slot].Item;
                if (item != null && (item.ItemType == ItemObject.ItemTypeEnum.Bow ||
                                     item.ItemType == ItemObject.ItemTypeEnum.Crossbow ||
                                     item.ItemType == ItemObject.ItemTypeEnum.Sling))
                {
                    hasRanged = true;
                    break;
                }
            }

            FormationClass fc = hasMount
                ? (hasRanged ? FormationClass.HorseArcher : FormationClass.Cavalry)
                : (hasRanged ? FormationClass.Ranged : FormationClass.Infantry);

            troop.DefaultFormationGroup = (int)fc;
            _defaultFormationClassProp?.SetValue(troop, fc);
            _isMountedField?.SetValue(troop, hasMount);
            _isRangedField?.SetValue(troop, hasRanged);
        }

        private static void RestoreBaselines()
        {
            foreach (var kvp in _baselines)
            {
                var troop = MBObjectManager.Instance?.GetObject<CharacterObject>(kvp.Key);
                if (troop == null) continue;
                TroopXmlBaseline b = kvp.Value;

                CultureObject? culture = MBObjectManager.Instance?.GetObject<CultureObject>(b.CultureId);
                if (culture != null) ((BasicCharacterObject)troop).Culture = culture;
                ((BasicCharacterObject)troop).IsFemale = b.IsFemale;
                ((BasicCharacterObject)troop).Level = b.Level;
                troop.HiddenInEncyclopedia = b.HiddenInEncyclopedia;
                _basicNameField?.SetValue(troop, new TextObject("{=!}" + b.Name));
                troop.DefaultFormationGroup = (int)b.DefaultFormationClass;
                _defaultFormationClassProp?.SetValue(troop, b.DefaultFormationClass);
                _isMountedField?.SetValue(troop, b.IsMounted);
                _isRangedField?.SetValue(troop, b.IsRanged);

                var skillsProp = troop.GetDefaultCharacterSkills()?.Skills;
                if (skillsProp != null)
                {
                    foreach (SkillObject skill in TaleWorlds.CampaignSystem.Extensions.Skills.All)
                    {
                        if (b.Skills.TryGetValue(skill.StringId, out int val))
                            skillsProp.SetPropertyValue(skill, val);
                    }
                }

                if (troop.FirstBattleEquipment != null && b.BattleEquipment != null)
                {
                    troop.FirstBattleEquipment.FillFrom(b.BattleEquipment);
                }
            }
        }
    }
}
