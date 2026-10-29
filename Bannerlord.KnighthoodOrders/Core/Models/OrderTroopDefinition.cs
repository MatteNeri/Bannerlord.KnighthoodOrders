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

        public TroopTreeType BaseTree { get; set; } = TroopTreeType.Regular;
        public TroopFormationType BaseFormation { get; set; } = TroopFormationType.Infantry;
        public CultureSourceType CultureSource { get; set; } = CultureSourceType.ClanOrOrder;

        public int ConversionGoldCost { get; set; } = 500;
        public int ConversionInfluenceCost { get; set; } = 3;
        public int TrainingDays { get; set; } = 3;

        // Dedicated chapter purchases; never inferred from conversion costs.
        public int RecruitPackageSize { get; set; } = 2;
        public int RecruitMinRank { get; set; } = 2;
        public int RecruitMinChapterTier { get; set; } = 1;
        public int RecruitFavorCost { get; set; } = 25;
        public int RecruitGoldCost { get; set; } = 1000;
        public int RecruitGoldCostRank4 { get; set; } = 850;

        // Fallback statico opzionale nel caso un autore mod voglia forzare un ID specifico anziché la risoluzione dinamica
        public string? FallbackBaseTroopId { get; set; }

        public override string ToString()
        {
            return $"Troop[{Id}, Role={Role}, Tier={Tier}, MinChapterTier={MinChapterTier}]";
        }
    }
}
