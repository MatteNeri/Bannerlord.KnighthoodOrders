namespace Bannerlord.KnighthoodOrders.Core.Models
{
    public class PatrolSettings
    {
        public bool Enabled { get; set; } = true;
        public string PartyTemplate { get; set; } = string.Empty;
        public int SpawnIntervalDays { get; set; } = 7;
        public int MaxSimultaneousPatrols { get; set; } = 1;
    }
}
