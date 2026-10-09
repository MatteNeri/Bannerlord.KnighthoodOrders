namespace Bannerlord.KnighthoodOrders.Core.Models
{
    public class ChapterTierRequirement
    {
        public int Level { get; set; } = 1;
        public int GoldCost { get; set; } = 25000;
        public int InfluenceCost { get; set; } = 80;
        public int UpgradeDays { get; set; } = 5;

        public ChapterTierRequirement() { }

        public ChapterTierRequirement(int level, int goldCost, int influenceCost, int upgradeDays)
        {
            Level = level;
            GoldCost = goldCost;
            InfluenceCost = influenceCost;
            UpgradeDays = upgradeDays;
        }
    }
}
