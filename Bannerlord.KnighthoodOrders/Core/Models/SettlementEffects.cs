namespace Bannerlord.KnighthoodOrders.Core.Models
{
    public class SettlementEffects
    {
        public int GarrisonXpBonus { get; set; } = 25;
        public float FoodDrain { get; set; } = 2.0f;
        public float TaxPenaltyPercentage { get; set; } = 0.10f;
    }
}
