namespace Bannerlord.KnighthoodOrders.Core.Models
{
    public class OrderArmoryItem
    {
        public string ItemId { get; set; } = string.Empty;
        public int MinRank { get; set; } = 1;
        /// <summary>0 = dynamic pricing via native ItemValueModel; &gt; 0 = optional XML override.</summary>
        public int GoldCost { get; set; } = 0;
        public string Category { get; set; } = string.Empty;

        public OrderArmoryItem() { }

        public OrderArmoryItem(string itemId, int minRank, int goldCost = 0, string category = "")
        {
            ItemId = itemId;
            MinRank = minRank;
            GoldCost = goldCost;
            Category = category;
        }

        public override string ToString()
        {
            return $"OrderArmoryItem[{ItemId}, MinRank={MinRank}, Gold={GoldCost}]";
        }
    }
}
