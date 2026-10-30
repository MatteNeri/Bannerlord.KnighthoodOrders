using TaleWorlds.Core;

namespace Bannerlord.KnighthoodOrders.Core.Models
{
    public sealed class OrderInvestitureReward
    {
        public int Rank { get; set; }
        public string ItemId { get; set; } = string.Empty;
        public string SecondaryItemId { get; set; } = string.Empty;
        public ItemQuality Quality { get; set; } = ItemQuality.Common;
        public string AttributeId { get; set; } = string.Empty;
    }
}
