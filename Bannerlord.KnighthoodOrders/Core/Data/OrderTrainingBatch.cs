using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.SaveSystem;

namespace Bannerlord.KnighthoodOrders.Core.Data
{
    public class OrderTrainingBatch
    {
        [SaveableProperty(1)]
        public string TargetTroopId { get; set; } = string.Empty;

        [SaveableProperty(2)]
        public string SourceTroopId { get; set; } = string.Empty;

        [SaveableProperty(3)]
        public int Count { get; set; }

        [SaveableProperty(4)]
        public CampaignTime CompletionTime { get; set; }

        public OrderTrainingBatch()
        {
            CompletionTime = CampaignTime.Now;
        }

        public OrderTrainingBatch(string targetTroopId, string sourceTroopId, int count, CampaignTime completionTime)
        {
            TargetTroopId = targetTroopId;
            SourceTroopId = sourceTroopId;
            Count = count;
            CompletionTime = completionTime;
        }

        public int RemainingDays
        {
            get
            {
                float remainingDays = CompletionTime.RemainingDaysFromNow;
                return remainingDays > 0f ? (int)Math.Ceiling(remainingDays) : 0;
            }
        }

        public bool IsCompleted => CampaignTime.Now >= CompletionTime;
    }
}
