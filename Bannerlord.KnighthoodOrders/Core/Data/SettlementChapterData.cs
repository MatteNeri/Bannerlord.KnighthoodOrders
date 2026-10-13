using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.SaveSystem;

namespace Bannerlord.KnighthoodOrders.Core.Data
{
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

        public SettlementChapterData()
        {
            FoundingDate = CampaignTime.Now;
            NextPatrolSpawnTime = CampaignTime.Now;
            TrainingQueue = new List<OrderTrainingBatch>();
        }

        public SettlementChapterData(string orderId, int chapterTier)
        {
            OrderId = orderId;
            ChapterTier = chapterTier;
            FoundingDate = CampaignTime.Now;
            NextPatrolSpawnTime = CampaignTime.Now;
            TrainingQueue = new List<OrderTrainingBatch>();
        }
    }
}
