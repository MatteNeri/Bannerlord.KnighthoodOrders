using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace Bannerlord.KnighthoodOrders.Behaviors
{
    /// <summary>
    /// Custom errant company whose institutional owner follows the current
    /// leader of its Order clan without placing that Hero in the party roster.
    /// </summary>
    public sealed class ErrantOrderPartyComponent : CustomPartyComponent
    {
        // SaveSystem constructs saveable components without their campaign factory.
        public ErrantOrderPartyComponent()
            : base(null!, new TextObject(string.Empty), null!, string.Empty, string.Empty,
                0f, false, null!)
        {
        }

        private ErrantOrderPartyComponent(
            Settlement homeSettlement,
            TextObject name,
            string partyMountStringId,
            string partyHarnessStringId,
            float customPartyBaseSpeed,
            bool avoidHostileActions,
            InitializationArgs? initializationArgs)
            : base(homeSettlement, name, null!, partyMountStringId, partyHarnessStringId,
                customPartyBaseSpeed, avoidHostileActions, initializationArgs!)
        {
        }

        public override Hero PartyOwner => MobileParty.ActualClan?.Leader!;

        public static MobileParty CreateWithTroopRoster(
            CampaignVec2 position,
            float spawnRadius,
            Settlement homeSettlement,
            TextObject name,
            Clan clan,
            TroopRoster troopRoster,
            TroopRoster prisonerRoster,
            string partyMountStringId,
            string partyHarnessStringId,
            float customPartyBaseSpeed,
            bool avoidHostileActions = false)
        {
            var args = new InitializationArgs(position, spawnRadius, clan, troopRoster, prisonerRoster);
            var component = new ErrantOrderPartyComponent(homeSettlement, name, partyMountStringId,
                partyHarnessStringId, customPartyBaseSpeed, avoidHostileActions, args);
            return MobileParty.CreateParty("bko_errant_order_party", component);
        }

        public static void ConvertExistingParty(
            MobileParty party,
            Settlement homeSettlement,
            TextObject name,
            string partyMountStringId,
            string partyHarnessStringId,
            float customPartyBaseSpeed)
        {
            var component = new ErrantOrderPartyComponent(homeSettlement, name, partyMountStringId,
                partyHarnessStringId, customPartyBaseSpeed, avoidHostileActions: false, initializationArgs: null);
            party.SetPartyComponent(component);
        }
    }
}
