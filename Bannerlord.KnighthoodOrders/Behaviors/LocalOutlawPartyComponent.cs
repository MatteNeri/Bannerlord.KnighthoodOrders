using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;

namespace Bannerlord.KnighthoodOrders.Behaviors
{
    // Deliberately not a BanditPartyComponent: no native hideout visits/recruitment.
    public sealed class LocalOutlawPartyComponent : CustomPartyComponent
    {
        public LocalOutlawPartyComponent() : base(null!, new TextObject(""), null!, "", "", 4.2f, false, null!) { }
        private LocalOutlawPartyComponent(Settlement home, TextObject name, float speed, InitializationArgs args)
            : base(home, name, null!, "", "", speed, false, args) { }
        public override Hero PartyOwner => MobileParty.ActualClan?.Leader!;
        public static MobileParty Create(Settlement home, Clan clan, TroopRoster roster, float speed)
        {
            var args = new InitializationArgs(home.GatePosition, 2f, clan, roster, TroopRoster.CreateDummyTroopRoster());
            return MobileParty.CreateParty("bko_local_outlaws", new LocalOutlawPartyComponent(home,
                new TextObject("{=bko_outlaw_quest_name}Local Outlaw Band"), speed, args));
        }
    }
}
