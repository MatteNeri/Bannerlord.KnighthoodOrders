using TaleWorlds.Localization;

namespace Bannerlord.KnighthoodOrders.Core.Models
{
    public class OrderArmoryItem
    {
        public string ItemId { get; set; } = string.Empty;
        public OrderRank MinRank { get; set; } = OrderRank.KnightBrother;
        public int FavorCost { get; set; } = 25;
        public int GoldCost { get; set; } = 5000;
        public string Category { get; set; } = string.Empty;

        public OrderArmoryItem() { }

        public OrderArmoryItem(string itemId, OrderRank minRank, int favorCost, int goldCost, string category = "")
        {
            ItemId = itemId;
            MinRank = minRank;
            FavorCost = favorCost;
            GoldCost = goldCost;
            Category = category;
        }

        public override string ToString()
        {
            return $"OrderArmoryItem[{ItemId}, MinRank={MinRank}, Favor={FavorCost}, Gold={GoldCost}]";
        }
    }
}
