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

        public SettlementChapterData()
        {
            FoundingDate = CampaignTime.Now;
        }

        public SettlementChapterData(string orderId, int chapterTier)
        {
            OrderId = orderId;
            ChapterTier = chapterTier;
            FoundingDate = CampaignTime.Now;
        }
    }
}
