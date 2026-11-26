using TaleWorlds.Localization;

namespace Bannerlord.KnighthoodOrders.Core.Models
{
    public class OrderTroopDefinition
    {
        public string Id { get; set; } = string.Empty;
        public string Role { get; set; } = "Knight";
        public int Tier { get; set; } = 7;
        public int MinChapterTier { get; set; } = 1;
        public TextObject Name { get; set; } = new TextObject("");

        public int RecruitPackageSize { get; set; } = 2;
        public int RecruitMinRank { get; set; } = 2;
        public int RecruitMinChapterTier { get; set; } = 1;
        public int RecruitGoldCost { get; set; } = 1000;
        public int RecruitGoldCostRank4 { get; set; } = 850;

        public override string ToString()
        {
            return $"Troop[{Id}, Role={Role}, Tier={Tier}, MinChapterTier={MinChapterTier}]";
        }
    }
}
