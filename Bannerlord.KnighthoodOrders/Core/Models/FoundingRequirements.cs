using System;

namespace Bannerlord.KnighthoodOrders.Core.Models
{
    public class FoundingRequirements
    {
        public int MinClanTier { get; set; } = 3;
        public float MinSettlementSecurity { get; set; } = 40f;
        public string[] AllowedSettlementTypes { get; set; } = new[] { "Town", "Castle" };
        public int GoldCost { get; set; } = 40000;
        public int InfluenceCost { get; set; } = 150;
        public int MinRelation { get; set; } = 15;

        public bool IsSettlementTypeAllowed(string settlementType)
        {
            if (AllowedSettlementTypes == null || AllowedSettlementTypes.Length == 0)
                return true;

            foreach (var type in AllowedSettlementTypes)
            {
                if (string.Equals(type.Trim(), settlementType, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }
}
