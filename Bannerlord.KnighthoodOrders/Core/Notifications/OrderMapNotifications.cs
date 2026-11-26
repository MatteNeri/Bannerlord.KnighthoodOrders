using System;
using System.Linq;
using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Services;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection.Map.MapNotificationTypes;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.SaveSystem;

namespace Bannerlord.KnighthoodOrders.Core.Notifications
{
    public class OrderTrialReadyMapNotification : InformationData
    {
        [SaveableProperty(1)]
        public string OrderId { get; private set; } = string.Empty;

        [SaveableProperty(2)]
        public int TargetRank { get; private set; }

        public override TextObject TitleText =>
            BkoText.T("bko_map_notif_trial_ready_title", "Investiture Trial Ready");

        public override string SoundEventPath => "event:/ui/notification/kingdom_decision";

        public OrderTrialReadyMapNotification() : base(TextObject.GetEmpty())
        {
        }

        public OrderTrialReadyMapNotification(string orderId, int targetRank, TextObject descriptionText)
            : base(descriptionText)
        {
            OrderId = orderId ?? string.Empty;
            TargetRank = targetRank;
        }
    }

    public class OrderRankPromotedMapNotification : InformationData
    {
        [SaveableProperty(1)]
        public string OrderId { get; private set; } = string.Empty;

        [SaveableProperty(2)]
        public int NewRank { get; private set; }

        public override TextObject TitleText =>
            BkoText.T("bko_map_notif_rank_promoted_title", "Order Investiture");

        public override string SoundEventPath => "event:/ui/notification/trait_change";

        public OrderRankPromotedMapNotification() : base(TextObject.GetEmpty())
        {
        }

        public OrderRankPromotedMapNotification(string orderId, int newRank, TextObject descriptionText)
            : base(descriptionText)
        {
            OrderId = orderId ?? string.Empty;
            NewRank = newRank;
        }
    }

    public class OrderTrialReadyMapNotificationItemVM : MapNotificationItemBaseVM
    {
        private readonly OrderTrialReadyMapNotification _data;
        private bool _removed;

        public OrderTrialReadyMapNotificationItemVM(OrderTrialReadyMapNotification data)
            : base(data)
        {
            _data = data;
            NotificationIdentifier = "vote";
            _onInspect = OnInspect;
        }

        private void OnInspect()
        {
            var behavior = KnighthoodOrderCampaignBehavior.Current;
            var order = KnighthoodOrderManager.Instance.GetOrderById(_data.OrderId);
            string orderName = order?.Name.ToString() ?? _data.OrderId;
            string rankTitle = behavior?.GetRankTitle(_data.TargetRank) ?? $"Rank {_data.TargetRank}";

            Settlement? nearestChapter = FindNearestOrderChapter(behavior, order);

            string title = BkoText.S("bko_map_notif_trial_ready_inquiry_title", "Investiture Trial: {RANK_TITLE}",
                ("RANK_TITLE", rankTitle));
            string body = nearestChapter != null
                ? BkoText.S(
                    "bko_map_notif_trial_ready_inquiry_body_chapter",
                    "You have earned enough honor in {ORDER_NAME} to attempt the investiture trial for {RANK_TITLE}. Speak with the Preceptor at any Chapterhouse (nearest: {SETTLEMENT_NAME}).",
                    ("ORDER_NAME", orderName),
                    ("RANK_TITLE", rankTitle),
                    ("SETTLEMENT_NAME", nearestChapter.Name))
                : BkoText.S(
                    "bko_map_notif_trial_ready_inquiry_body",
                    "You have earned enough honor in {ORDER_NAME} to attempt the investiture trial for {RANK_TITLE}. Speak with a Preceptor at any Chapterhouse of the Order.",
                    ("ORDER_NAME", orderName),
                    ("RANK_TITLE", rankTitle));

            if (nearestChapter != null)
            {
                InformationManager.ShowInquiry(new InquiryData(
                    title,
                    body,
                    isAffirmativeOptionShown: true,
                    isNegativeOptionShown: true,
                    affirmativeText: BkoText.S("bko_map_notif_show_chapter", "Show Chapterhouse"),
                    negativeText: BkoText.S("bko_close", "Close"),
                    affirmativeAction: () => FastMoveCameraToPosition?.Invoke(nearestChapter.GatePosition),
                    negativeAction: null));
            }
            else
            {
                InformationManager.ShowInquiry(new InquiryData(
                    title,
                    body,
                    isAffirmativeOptionShown: true,
                    isNegativeOptionShown: false,
                    affirmativeText: BkoText.S("bko_close", "Close"),
                    negativeText: string.Empty,
                    affirmativeAction: null,
                    negativeAction: null));
            }
        }

        private static Settlement? FindNearestOrderChapter(KnighthoodOrderCampaignBehavior? behavior, KnighthoodOrder? order)
        {
            if (behavior == null || order == null) return null;

            var playerPos = MobileParty.MainParty?.GetPosition2D ?? Vec2.Zero;
            var chapterSettlements = behavior.Chapters
                .Where(kv => string.Equals(kv.Value.OrderId, order.Id, StringComparison.OrdinalIgnoreCase) && kv.Value.ChapterTier >= 1)
                .Select(kv => Settlement.Find(kv.Key))
                .Where(s => s != null)
                .Cast<Settlement>()
                .ToList();

            if (chapterSettlements.Count > 0)
            {
                return chapterSettlements
                    .OrderBy(s => s.GetPosition2D.DistanceSquared(playerPos))
                    .FirstOrDefault();
            }

            if (!string.IsNullOrEmpty(order.GrandmasterSettlementId))
            {
                return Settlement.Find(order.GrandmasterSettlementId);
            }

            return null;
        }

        public override void ManualRefreshRelevantStatus()
        {
            base.ManualRefreshRelevantStatus();
            if (_removed) return;

            var behavior = KnighthoodOrderCampaignBehavior.Current;
            if (behavior == null || !behavior.IsMember(_data.OrderId) || behavior.GetPlayerProgressionRank(_data.OrderId) >= _data.TargetRank)
            {
                _removed = true;
                ExecuteRemove();
            }
        }
    }

    public class OrderRankPromotedMapNotificationItemVM : MapNotificationItemBaseVM
    {
        private readonly OrderRankPromotedMapNotification _data;

        public OrderRankPromotedMapNotificationItemVM(OrderRankPromotedMapNotification data)
            : base(data)
        {
            _data = data;
            NotificationIdentifier = "traitgained_honor_2";
            _onInspect = OnInspect;
        }

        private void OnInspect()
        {
            var behavior = KnighthoodOrderCampaignBehavior.Current;
            var order = KnighthoodOrderManager.Instance.GetOrderById(_data.OrderId);
            string orderName = order?.Name.ToString() ?? _data.OrderId;
            string rankTitle = behavior?.GetRankTitle(_data.NewRank) ?? $"Rank {_data.NewRank}";

            string title = BkoText.S("bko_map_notif_rank_promoted_inquiry_title", "Invested as {RANK_TITLE}",
                ("RANK_TITLE", rankTitle));
            string body = _data.DescriptionText?.ToString() ?? BkoText.S(
                "bko_map_notif_rank_promoted_desc",
                "You have been invested as {RANK_TITLE} of {ORDER_NAME}.",
                ("RANK_TITLE", rankTitle),
                ("ORDER_NAME", orderName));

            InformationManager.ShowInquiry(new InquiryData(
                title,
                body,
                isAffirmativeOptionShown: true,
                isNegativeOptionShown: false,
                affirmativeText: BkoText.S("bko_close", "Close"),
                negativeText: string.Empty,
                affirmativeAction: () => ExecuteRemove(),
                negativeAction: null));
        }
    }
}
