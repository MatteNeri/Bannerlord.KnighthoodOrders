namespace Bannerlord.KnighthoodOrders.Core.Models
{
    public class OrderProgressionDefinition
    {
        public int Rank { get; set; }
        public int RankPointsRequired { get; set; }
        public int FavorCap { get; set; }
        public int WeeklyFavor { get; set; }
    }

    public readonly struct FavorAwardResult
    {
        public int Requested { get; }
        public int Awarded { get; }
        public int Overflow { get; }

        public FavorAwardResult(int requested, int awarded, int overflow)
        {
            Requested = requested;
            Awarded = awarded;
            Overflow = overflow;
        }
    }
}
