using System.Collections.Generic;
using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core.ViewModelCollection.Information;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    public sealed class OrderUiStateProvider
    {
        private static OrderUiStateProvider? _instance;
        public static OrderUiStateProvider Instance => _instance ??= new OrderUiStateProvider();

        private OrderUiStateProvider() { }

        public OrderUiOverview ResolveCurrentPlayerOrderOverview()
        {
            var overview = new OrderUiOverview();
            var behavior = Campaign.Current?.GetCampaignBehavior<KnighthoodOrderCampaignBehavior>();
            if (behavior == null) return overview;

            string? activeOrderId = behavior.ActivePlayerOrderId;
            if (string.IsNullOrEmpty(activeOrderId)) return overview;

            var order = KnighthoodOrderManager.Instance.GetOrderById(activeOrderId);
            if (order == null) return overview;

            overview.HasActiveOrder = true;
            overview.OrderId = order.Id;
            overview.OrderName = order.Name.ToString();
            overview.OrderDescription = order.Description.ToString();
            overview.IsMember = behavior.IsMember(order.Id);
            overview.ProgressionRank = behavior.GetPlayerProgressionRank(order.Id);
            overview.Rank = behavior.GetPlayerOrderRank(order.Id);
            overview.RankTitle = behavior.GetRankTitle(overview.Rank);
            overview.OrderRelation = behavior.GetOrderRelation(order);

            var gm = behavior.GetRegisteredGrandmaster(order);
            overview.GrandmasterName = gm?.Name?.ToString() ?? order.GrandmasterName;

            var progression = KnighthoodOrderManager.Instance.Progression;
            if (progression.TryGetValue(overview.ProgressionRank, out var def))
            {
                overview.NextRankPointsThreshold = def.RankPointsRequired;
            }
            overview.CurrentRankPoints = behavior.GetOrderRankPoints(order.Id);

            return overview;
        }

        public PreceptorConversationUiOverview ResolvePreceptorConversationOverview(Hero? conversationHero)
        {
            var overview = new PreceptorConversationUiOverview();
            if (conversationHero == null) return overview;

            var behavior = Campaign.Current?.GetCampaignBehavior<KnighthoodOrderCampaignBehavior>();
            if (behavior == null) return overview;

            var settlement = conversationHero.CurrentSettlement ?? Settlement.CurrentSettlement;
            var order = behavior.GetChapterOrder(settlement);
            if (order == null) return overview;

            bool isPreceptor = string.Equals(conversationHero.CharacterObject?.StringId, order.PreceptorId, System.StringComparison.OrdinalIgnoreCase);
            if (!isPreceptor) return overview;

            overview.IsPreceptor = true;
            overview.Order = order;
            overview.OrderId = order.Id;
            overview.OrderName = order.Name.ToString();
            overview.Settlement = settlement;
            overview.IsPlayerOrder = string.Equals(behavior.ActivePlayerOrderId, order.Id, System.StringComparison.OrdinalIgnoreCase);
            overview.IsMember = behavior.IsMember(order.Id);

            var gm = behavior.GetRegisteredGrandmaster(order);
            overview.GrandmasterName = gm?.Name?.ToString() ?? order.GrandmasterName;
            overview.OrderRelation = behavior.GetOrderRelation(order);

            if (overview.IsPlayerOrder && overview.IsMember)
            {
                overview.ProgressionRank = behavior.GetPlayerProgressionRank(order.Id);
                overview.Rank = behavior.GetPlayerOrderRank(order.Id);
                overview.RankTitle = behavior.GetRankTitle(overview.Rank);
            }

            return overview;
        }

        public List<TooltipProperty> BuildPreceptorRelationTooltip(PreceptorConversationUiOverview overview)
        {
            var list = new List<TooltipProperty>();
            list.Add(new TooltipProperty($"Order Relation — {overview.OrderName}", string.Empty, 0, false, TooltipProperty.TooltipPropertyFlags.Title));
            list.Add(new TooltipProperty("Value", $"{overview.OrderRelation:+0;-0;0}", 0));
            list.Add(new TooltipProperty(string.Empty, string.Empty, 0));
            list.Add(new TooltipProperty($"Institutional standing shared by {overview.OrderName}, represented by {overview.GrandmasterName}.", string.Empty, 0));
            return list;
        }
    }

    public class OrderUiOverview
    {
        public bool HasActiveOrder { get; set; }
        public string OrderId { get; set; } = string.Empty;
        public string OrderName { get; set; } = string.Empty;
        public string OrderDescription { get; set; } = string.Empty;
        public bool IsMember { get; set; }
        public int ProgressionRank { get; set; }
        public int Rank { get; set; }
        public string RankTitle { get; set; } = string.Empty;
        public int CurrentRankPoints { get; set; }
        public int NextRankPointsThreshold { get; set; }
        public int OrderRelation { get; set; }
        public string GrandmasterName { get; set; } = string.Empty;
    }

    public class PreceptorConversationUiOverview
    {
        public bool IsPreceptor { get; set; }
        public KnighthoodOrder? Order { get; set; }
        public string OrderId { get; set; } = string.Empty;
        public string OrderName { get; set; } = string.Empty;
        public Settlement? Settlement { get; set; }
        public bool IsPlayerOrder { get; set; }
        public bool IsMember { get; set; }
        public int ProgressionRank { get; set; }
        public int Rank { get; set; }
        public string RankTitle { get; set; } = string.Empty;
        public int OrderRelation { get; set; }
        public string GrandmasterName { get; set; } = string.Empty;
    }
}
