using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.SaveSystem;

namespace Bannerlord.KnighthoodOrders.Core.Data
{
    public static class CustomOrderConstants
    {
        public const string OrderId = "bko_custom_player_order";
        public const string SquireTroopId = "bko_cko_squire";
        public const string KnightTroopId = "bko_cko_knight";
        public const string PreceptorTroopId = "bko_cko_preceptor";
        public const int FoundingGoldCost = 15000;
    }

    public enum CustomOrderTroopRole
    {
        Squire = 0,
        Knight = 1
    }

    public sealed class CustomOrderTroopProfile
    {
        [SaveableField(1)]
        public string Name = string.Empty;

        [SaveableField(2)]
        public bool IsFemale;

        [SaveableField(3)]
        public int Level = 16;

        [SaveableField(4)]
        public Dictionary<string, int> Skills = new(StringComparer.OrdinalIgnoreCase);

        [SaveableField(5)]
        public Dictionary<int, string> EquipmentSlots = new();

        [SaveableField(6)]
        public int PoolXp;

        [SaveableField(7)]
        public int CombatXpRemainder;
    }

    public sealed class CustomOrderCatalogEntry
    {
        [SaveableField(1)]
        public string ItemId = string.Empty;

        [SaveableField(2)]
        public ItemObject? ItemRef;

        [SaveableField(3)]
        public int QualityTier;

        [SaveableField(4)]
        public CampaignTime UnlockedAt = CampaignTime.Zero;
    }

    public sealed class CustomOrderPendingReequip
    {
        [SaveableField(1)]
        public CustomOrderTroopRole Role = CustomOrderTroopRole.Squire;

        [SaveableField(2)]
        public int EquipmentSlotIndex;

        [SaveableField(3)]
        public string TargetItemId = string.Empty;

        [SaveableField(4)]
        public CampaignTime CompletionTime = CampaignTime.Zero;

        [SaveableField(5)]
        public int GoldPaid;
    }

    public sealed class CustomOrderTrainingSession
    {
        [SaveableField(1)]
        public Hero? InstructorHero;

        [SaveableField(2)]
        public CustomOrderTroopRole TargetRole = CustomOrderTroopRole.Knight;

        [SaveableField(3)]
        public string FocusSkillId = string.Empty;

        [SaveableField(4)]
        public CampaignTime StartedAt = CampaignTime.Zero;

        [SaveableField(5)]
        public CampaignTime NextCycleTime = CampaignTime.Zero;

        [SaveableField(6)]
        public bool IsHiredPreceptor;
    }

    public sealed class CustomOrderData
    {
        [SaveableField(1)]
        public string OrderName = string.Empty;

        [SaveableField(2)]
        public string CultureId = "empire";

        [SaveableField(3)]
        public string BannerCode = string.Empty;

        [SaveableField(4)]
        public string HomeSettlementId = string.Empty;

        [SaveableField(5)]
        public CustomOrderTroopProfile SquireProfile = new();

        [SaveableField(6)]
        public CustomOrderTroopProfile KnightProfile = new();

        [SaveableField(7)]
        public Dictionary<string, CustomOrderCatalogEntry> Catalog = new(StringComparer.OrdinalIgnoreCase);

        [SaveableField(8)]
        public List<CustomOrderPendingReequip> PendingReequips = new();

        [SaveableField(9)]
        public int DoctrineXp;

        [SaveableField(10)]
        public CustomOrderTrainingSession? ActiveTraining;

        [SaveableField(11)]
        public Dictionary<int, int> IngotStock = new();

        [SaveableField(12)]
        public CampaignTime FoundedAt = CampaignTime.Zero;
    }
}
