using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    public sealed class OutlawQuestConfiguration
    {
        public static OutlawQuestConfiguration Instance { get; } = new();
        private sealed class Pool
        {
            public string Clan = "";
            public string[] Troops = Array.Empty<string>();
        }
        private readonly Dictionary<string, Pool> _pools = new(StringComparer.OrdinalIgnoreCase);
        public float TargetRatio { get; private set; } = .8f;
        public int Minimum { get; private set; } = 15;
        public int Maximum { get; private set; } = 80;
        public float ExpertFraction { get; private set; } = .25f;
        public float LocalHours { get; private set; } = 6;
        public float OuterHours { get; private set; } = 8;
        public float ReferenceSpeed { get; private set; } = 4.2f;
        public void Clear()
        {
            _pools.Clear(); TargetRatio = .8f; Minimum = 15; Maximum = 80;
            ExpertFraction = .25f; LocalHours = 6; OuterHours = 8; ReferenceSpeed = 4.2f;
        }
        public void Load(XmlElement element, bool ownsSettings)
        {
            float ratio = TargetRatio, expert = ExpertFraction, local = LocalHours, outer = OuterHours, speed = ReferenceSpeed;
            int minimum = Minimum, maximum = Maximum;
            if (ownsSettings)
            {
                float Read(string name, float fallback) => !element.HasAttribute(name) ? fallback :
                    float.Parse(element.GetAttribute(name), NumberStyles.Float, CultureInfo.InvariantCulture);
                ratio = Read("target_ratio", .8f); expert = Read("expert_fraction", .25f); local = Read("local_hours", 6); outer = Read("outer_hours", 8); speed = Read("reference_speed", 4.2f);
                float min = Read("min_men", 15), max = Read("max_men", 80);
                if (!(ratio > 0 && ratio <= 10 && expert >= 0 && expert <= 1 && local > 0 && outer >= local && outer <= 168 && speed > 0 && speed <= 100 && min >= 1 && max >= min && max <= 1000 && min == (int)min && max == (int)max))
                    throw new FormatException("Invalid OutlawQuest settings.");
                minimum = (int)min; maximum = (int)max;
            }
            var parsed = new Dictionary<string, Pool>(StringComparer.OrdinalIgnoreCase);
            foreach (XmlElement pool in element.SelectNodes("Pool")!)
            {
                string culture = pool.GetAttribute("culture");
                var troops = new[] { pool.GetAttribute("weak"), pool.GetAttribute("intermediate"), pool.GetAttribute("expert") };
                if (string.IsNullOrWhiteSpace(culture) || string.IsNullOrWhiteSpace(pool.GetAttribute("clan")) || troops.Any(string.IsNullOrWhiteSpace) || troops.Distinct().Count() != 3)
                    throw new FormatException("Invalid OutlawQuest culture pool.");
                parsed[culture] = new Pool { Clan = pool.GetAttribute("clan"), Troops = troops };
            }
            TargetRatio = ratio; ExpertFraction = expert; LocalHours = local; OuterHours = outer; ReferenceSpeed = speed; Minimum = minimum; Maximum = maximum;
            foreach (var pool in parsed) _pools[pool.Key] = pool.Value;
        }

        public bool TryResolve(Settlement settlement, out Clan? clan, out CharacterObject[] troops, out string reason)
        {
            clan = null; troops = Array.Empty<CharacterObject>();
            string culture = settlement.Culture?.StringId ?? "";
            reason = $"No valid local bandit pool for settlement culture '{culture}'.";
            if (!_pools.TryGetValue(culture, out var pool)) return false;
            clan = Clan.BanditFactions.FirstOrDefault(c => c.StringId == pool.Clan);
            if (clan == null) return false;
            var banditCulture = clan.Culture;
            var resolved = pool.Troops.Select(id => MBObjectManager.Instance.GetObject<CharacterObject>(id)).ToArray();
            if (resolved.Any(t => t == null || t.IsHero || t.Occupation != Occupation.Bandit || t.Culture != banditCulture)) return false;
            troops = resolved;
            reason = "";
            return true;
        }

        public TroopRoster Generate(CharacterObject[] pool, out float target, out float actual)
        {
            var model = Campaign.Current.Models.MilitaryPowerModel;
            float Power(CharacterObject t) => model.GetTroopPower(t, BattleSideEnum.Attacker, MapEvent.PowerCalculationContext.Estimated, 0);
            // Number includes wounded; prisoners and noncombatants never enter this projection.
            float playerPower = MobileParty.MainParty.MemberRoster.GetTroopRoster()
                .Where(e => e.Character.IsHero ? !e.Character.HeroObject.IsNoncombatant :
                    e.Character.IsSoldier || e.Character.Occupation is Occupation.Bandit or Occupation.Mercenary or
                        Occupation.CaravanGuard or Occupation.Guard or Occupation.PrisonGuard or Occupation.Gangster)
                .Sum(e => e.Number * Power(e.Character));
            target = playerPower * TargetRatio;
            var powers = pool.Select(Power).ToArray();
            var counts = OutlawRosterPlanner.Solve(target, powers[0], powers[1], powers[2], Minimum, Maximum, ExpertFraction);
            var roster = TroopRoster.CreateDummyTroopRoster();
            actual = 0;
            for (int i = 0; i < 3; i++) { if (counts[i] > 0) roster.AddToCounts(pool[i], counts[i]); actual += counts[i] * powers[i]; }
            return roster;
        }
    }
}
