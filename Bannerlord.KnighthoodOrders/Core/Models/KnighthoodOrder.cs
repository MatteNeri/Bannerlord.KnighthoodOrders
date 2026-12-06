using System.Collections.Generic;
using TaleWorlds.Localization;

namespace Bannerlord.KnighthoodOrders.Core.Models
{
    public class KnighthoodOrder
    {
        public string Id { get; set; } = string.Empty;
        public string CultureId { get; set; } = string.Empty;
        /// <summary>Native Banner code defining this order's visual identity, when configured.</summary>
        public string BannerCode { get; set; } = string.Empty;
        public TextObject Name { get; set; } = new TextObject("");
        public TextObject Description { get; set; } = new TextObject("");

        public bool CanFoundChapter { get; set; } = true;
        public bool IsLandless { get; set; } = false;
        public bool IsCustomPlayerOrder { get; set; } = false;
        public string PreceptorId { get; set; } = string.Empty;
        public string GrandmasterName { get; set; } = string.Empty;
        public string GrandmasterSettlementId { get; set; } = string.Empty;

        public FoundingRequirements Requirements { get; set; } = new FoundingRequirements();
        public MembershipRequirements MembershipRequirements { get; set; } = new MembershipRequirements();
        public SettlementEffects Effects { get; set; } = new SettlementEffects();
        public PatrolSettings Patrol { get; set; } = new PatrolSettings();

        public List<OrderTroopDefinition> Troops { get; set; } = new List<OrderTroopDefinition>();
        public List<string> RivalOrderIds { get; set; } = new List<string>();
        public List<OrderArmoryItem> ArmoryItems { get; set; } = new List<OrderArmoryItem>();
        public Dictionary<int, OrderInvestitureReward> InvestitureRewards { get; set; } = new Dictionary<int, OrderInvestitureReward>();

        public override string ToString()
        {
            return $"KnighthoodOrder[{Id}, Culture={CultureId}, TroopsCount={Troops.Count}]";
        }
    }
}
