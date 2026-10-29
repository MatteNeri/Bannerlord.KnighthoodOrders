using System;
using System.Collections.Generic;
using Bannerlord.KnighthoodOrders.Behaviors;
using Bannerlord.KnighthoodOrders.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Localization;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    /// <summary>
    /// Fornisce snapshot di sola lettura per le interfacce utente (MapBar, conversazioni, sala capitolare).
    /// Rispetta il vincolo di non chiamare metodi GetOrCreate* che genererebbero capitoli o eroi fittizi.
    /// </summary>
    public class OrderUiStateProvider
    {
        private static OrderUiStateProvider? _instance;
        public static OrderUiStateProvider Instance => _instance ??= new OrderUiStateProvider();

        public KnighthoodOrderCampaignBehavior? GetBehavior()
        {
            return Campaign.Current?.GetCampaignBehavior<KnighthoodOrderCampaignBehavior>();
        }

        public string? GetActivePlayerOrderId()
        {
            var behavior = GetBehavior();
            if (behavior == null) return null;
            string? activeId = behavior.ActivePlayerOrderId;
            return string.IsNullOrEmpty(activeId) ? null : activeId;
        }

        public bool HasActiveMembership()
        {
            return !string.IsNullOrEmpty(GetActivePlayerOrderId());
        }

        public OrderUiOverview GetPlayerOrderOverview()
        {
            var overview = new OrderUiOverview();
            var behavior = GetBehavior();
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
            overview.Favor = behavior.GetOrderFavor(order.Id);
            overview.FavorCap = behavior.GetOrderFavorCap(order.Id);
            overview.ProgressionRank = behavior.GetPlayerProgressionRank(order.Id);
            overview.Rank = behavior.GetPlayerOrderRank(order.Id);
            overview.RankTitle = behavior.GetRankTitle(overview.Rank);
            overview.OrderRelation = behavior.GetOrderRelation(order);

            var gm = behavior.GetRegisteredGrandmaster(order);
            overview.GrandmasterName = gm?.Name?.ToString() ?? order.GrandmasterName;

            var progression = KnighthoodOrderManager.Instance.Progression;
            if (progression.TryGetValue(overview.ProgressionRank, out var def))
            {
                overview.WeeklyFavorAssignment = def.WeeklyFavor;
                overview.NextRankPointsThreshold = def.RankPointsRequired;
            }
            overview.CurrentRankPoints = behavior.GetOrderRankPoints(order.Id);

            overview.DaysUntilNextPayment = behavior.GetDaysUntilOrderFavorPayment(order.Id);
            overview.IsPaymentSuspended = behavior.IsOrderFavorPaymentSuspended(order.Id);

            if (overview.IsPaymentSuspended)
            {
                if (gm == null || !gm.IsAlive)
                {
                    overview.PaymentSuspensionReason = "Grandmaster is unavailable";
                }
                else if (CharacterRelationManager.GetHeroRelation(Hero.MainHero, gm) < 0)
                {
                    overview.PaymentSuspensionReason = "Negative relation with Order Grandmaster";
                }
                else
                {
                    overview.PaymentSuspensionReason = "Order duties or chapter suspended";
                }
            }

            return overview;
        }

        public PreceptorConversationUiOverview GetPreceptorConversationOverview(CharacterObject? conversedCharacter)
        {
            var overview = new PreceptorConversationUiOverview();
            if (conversedCharacter == null) return overview;

            var behavior = GetBehavior();
            if (behavior == null) return overview;

            var settlement = Settlement.CurrentSettlement;
            var order = settlement != null ? behavior.GetChapterOrder(settlement) : null;
            var data = settlement != null ? behavior.GetChapterData(settlement) : null;

            bool isPreceptor = false;
            if (order != null && data != null)
            {
                isPreceptor = (data.PreceptorHero != null && conversedCharacter == data.PreceptorHero.CharacterObject)
                    || (!string.IsNullOrEmpty(order.PreceptorId) && conversedCharacter.StringId == order.PreceptorId)
                    || conversedCharacter.StringId == "steel_lily_preceptor";
            }
            else
            {
                // Verifica di fallback se parla con un precettore senza capitolo attivo locale
                foreach (var o in KnighthoodOrderManager.Instance.Orders)
                {
                    if (!string.IsNullOrEmpty(o.PreceptorId) && conversedCharacter.StringId == o.PreceptorId)
                    {
                        order = o;
                        isPreceptor = true;
                        break;
                    }
                }
            }

            if (!isPreceptor || order == null) return overview;

            overview.IsPreceptor = true;
            overview.Order = order;
            overview.OrderId = order.Id;
            overview.OrderName = order.Name.ToString();
            overview.Settlement = settlement;

            string? activePlayerOrderId = behavior.ActivePlayerOrderId;
            overview.IsPlayerOrder = !string.IsNullOrEmpty(activePlayerOrderId) && activePlayerOrderId == order.Id;
            overview.IsMember = behavior.IsMember(order.Id);

            var gm = behavior.GetRegisteredGrandmaster(order);
            overview.GrandmasterName = gm?.Name?.ToString() ?? order.GrandmasterName;
            overview.OrderRelation = behavior.GetOrderRelation(order);

            if (overview.IsPlayerOrder && overview.IsMember)
            {
                overview.Favor = behavior.GetOrderFavor(order.Id);
                overview.FavorCap = behavior.GetOrderFavorCap(order.Id);
                overview.ProgressionRank = behavior.GetPlayerProgressionRank(order.Id);
                overview.Rank = behavior.GetPlayerOrderRank(order.Id);
                overview.RankTitle = behavior.GetRankTitle(overview.Rank);
                overview.DaysUntilNextPayment = behavior.GetDaysUntilOrderFavorPayment(order.Id);
                overview.IsSuspended = behavior.IsOrderFavorPaymentSuspended(order.Id);
                if (overview.IsSuspended)
                {
                    overview.SuspensionReason = "Services restricted due to negative relation or chapter status";
                }
            }

            return overview;
        }

        public List<TooltipProperty> BuildMapBarFavorTooltip(OrderUiOverview overview)
        {
            var list = new List<TooltipProperty>();
            if (!overview.HasActiveOrder) return list;

            list.Add(new TooltipProperty($"Favor — {overview.OrderName}", string.Empty, 0, false, TooltipProperty.TooltipPropertyFlags.Title));
            list.Add(new TooltipProperty($"{overview.Favor} / {overview.FavorCap} available", string.Empty, 0));

            if (overview.IsPaymentSuspended)
            {
                list.Add(new TooltipProperty("Weekly assignment", $"Suspended ({overview.PaymentSuspensionReason})", 0));
            }
            else
            {
                list.Add(new TooltipProperty("Weekly assignment", $"+{overview.WeeklyFavorAssignment}", 0));
                int days = overview.DaysUntilNextPayment;
                list.Add(new TooltipProperty("Next assignment", $"in {days} day{(days == 1 ? "" : "s")}", 0));
            }

            list.Add(new TooltipProperty(string.Empty, string.Empty, 0)); // Spaziatore
            list.Add(new TooltipProperty("Used for Order requisitions and armory purchases.", string.Empty, 0));

            return list;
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
        public int Favor { get; set; }
        public int FavorCap { get; set; }
        public int ProgressionRank { get; set; }
        public int Rank { get; set; }
        public string RankTitle { get; set; } = string.Empty;
        public int CurrentRankPoints { get; set; }
        public int NextRankPointsThreshold { get; set; }
        public int WeeklyFavorAssignment { get; set; }
        public int DaysUntilNextPayment { get; set; }
        public bool IsPaymentSuspended { get; set; }
        public string? PaymentSuspensionReason { get; set; }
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
        public int Favor { get; set; }
        public int FavorCap { get; set; }
        public int ProgressionRank { get; set; }
        public int Rank { get; set; }
        public string RankTitle { get; set; } = string.Empty;
        public int OrderRelation { get; set; }
        public string GrandmasterName { get; set; } = string.Empty;
        public bool IsSuspended { get; set; }
        public string? SuspensionReason { get; set; }
        public int DaysUntilNextPayment { get; set; }
    }
}
