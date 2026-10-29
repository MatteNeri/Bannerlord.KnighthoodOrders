using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.SaveSystem;

namespace Bannerlord.KnighthoodOrders.Core.Data
{
    public enum ChapterPatrolState
    {
        Inactive = 0,
        OnPatrol = 1,
        Responding = 2,
        Returning = 3,
        Recovering = 4,
        AwaitingReformation = 5
    }

    public class SettlementChapterData
    {
        [SaveableProperty(1)]
        public string OrderId { get; set; } = string.Empty;

        [SaveableProperty(2)]
        public int ChapterTier { get; set; } = 1;

        [SaveableProperty(3)]
        public CampaignTime FoundingDate { get; set; }

        [SaveableProperty(4)]
        public List<OrderTrainingBatch> TrainingQueue { get; set; } = new();

        [SaveableProperty(5)]
        public Hero? PreceptorHero { get; set; }

        [SaveableProperty(6)]
        public string? ActivePatrolPartyId { get; set; }

        [SaveableProperty(7)]
        public CampaignTime NextPatrolSpawnTime { get; set; }

        [SaveableProperty(8)]
        public bool IsAwaitingPlayerDecision { get; set; } = false;

        [SaveableProperty(9)]
        public int LastPassiveGarrisonReplenishmentDay { get; set; } = -1;

        [SaveableProperty(10)]
        public ChapterPatrolState PatrolState { get; set; } = ChapterPatrolState.Inactive;

        [SaveableProperty(11)]
        public CampaignTime NextPatrolChapterVisitTime { get; set; }

        [SaveableProperty(12)]
        public float PatrolBulwarkReplacementProgress { get; set; }

        [SaveableProperty(13)]
        public float PatrolKnightReplacementProgress { get; set; }

        [SaveableProperty(14)]
        public int LastPatrolLogisticsDay { get; set; } = -1;

        [SaveableProperty(15)]
        public string? RespondingToPartyId { get; set; }

        [SaveableProperty(16)]
        public List<string> VolunteerTroopIds { get; set; } = new();

        public SettlementChapterData()
        {
            FoundingDate = CampaignTime.Now;
            NextPatrolSpawnTime = CampaignTime.Now;
            TrainingQueue = new List<OrderTrainingBatch>();
            VolunteerTroopIds = new List<string>(new string[6] { "", "", "", "", "", "" });
        }

        public SettlementChapterData(string orderId, int chapterTier)
        {
            OrderId = orderId;
            ChapterTier = chapterTier;
            FoundingDate = CampaignTime.Now;
            NextPatrolSpawnTime = CampaignTime.Now;
            TrainingQueue = new List<OrderTrainingBatch>();
            VolunteerTroopIds = new List<string>(new string[6] { "", "", "", "", "", "" });
        }
    }
}
