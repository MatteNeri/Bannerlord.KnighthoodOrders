using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.SaveSystem;

namespace Bannerlord.KnighthoodOrders.Core.Models
{
    public class OrderQuestData
    {
        [SaveableProperty(1)]
        public OrderQuestType QuestType { get; set; } = OrderQuestType.None;

        [SaveableProperty(2)]
        public OrderQuestState State { get; set; } = OrderQuestState.NotStarted;

        [SaveableProperty(3)]
        public string OrderId { get; set; } = string.Empty;

        [SaveableProperty(4)]
        public string SettlementId { get; set; } = string.Empty;

        [SaveableProperty(5)]
        public string? TargetPartyId { get; set; }

        [SaveableProperty(6)]
        public string? TargetSettlementId { get; set; }

        [SaveableProperty(7)]
        public CampaignTime ExpirationTime { get; set; }

        [SaveableProperty(8)]
        public int RewardFavor { get; set; } = 0;

        [SaveableProperty(9)]
        public int RewardGold { get; set; } = 2500;

        [SaveableProperty(10)]
        public string Title { get; set; } = string.Empty;

        [SaveableProperty(11)]
        public string Description { get; set; } = string.Empty;

        [SaveableProperty(12)]
        public int RequiredRank { get; set; } = 0;

        [SaveableProperty(13)]
        public int TargetItemCount { get; set; } = 0;

        [SaveableProperty(14)]
        public string? TargetHideoutId { get; set; }

        [SaveableProperty(15)]
        public int RewardRankPoints { get; set; }

        public int RewardRelation => Quests.KnighthoodOrderQuest.GetRelationRewardForQuest(QuestType, RequiredRank);

        public bool IsExpired => ExpirationTime.IsPast && ExpirationTime != CampaignTime.Zero;

        public OrderQuestData()
        {
            ExpirationTime = CampaignTime.Zero;
        }

        public OrderQuestData(
            OrderQuestType questType,
            string orderId,
            string settlementId,
            CampaignTime expirationTime,
            int rewardFavor,
            int rewardGold,
            string title,
            string description,
            int requiredRank = 0,
            string? targetSettlementId = null,
            string? targetHideoutId = null,
            int targetItemCount = 0,
            int rewardRankPoints = 0)
        {
            QuestType = questType;
            State = OrderQuestState.InProgress;
            OrderId = orderId;
            SettlementId = settlementId;
            ExpirationTime = expirationTime;
            RewardFavor = rewardFavor;
            RewardGold = rewardGold;
            Title = title;
            Description = description;
            RequiredRank = requiredRank;
            TargetSettlementId = targetSettlementId;
            TargetHideoutId = targetHideoutId;
            TargetItemCount = targetItemCount;
            RewardRankPoints = Math.Max(0, rewardRankPoints);
        }
    }
}
