namespace Bannerlord.KnighthoodOrders.Core.Models
{
    public class SettlementEffects
    {
        public float SecurityBonus { get; set; } = 1.5f;
        public float LoyaltyBonus { get; set; } = 0.0f;
        public int GarrisonXpBonus { get; set; } = 25;
        public float FoodDrain { get; set; } = 2.0f;
        public float TaxPenaltyPercentage { get; set; } = 0.10f;
        public float ProsperityBonus { get; set; } = 0.5f;
    }
}
