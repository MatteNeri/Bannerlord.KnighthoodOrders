using TaleWorlds.MountAndBlade.Source.Missions;
using TaleWorlds.MountAndBlade.Source.Missions.Handlers;
using FaceGen = TaleWorlds.Core.FaceGen;
using TaleWorlds.Engine;
using TaleWorlds.MountAndBlade;
using SandBox;
using SandBox.Missions.MissionLogics;
using SandBox.Missions.MissionLogics.Arena;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Bannerlord.KnighthoodOrders.Core.Data;
using Bannerlord.KnighthoodOrders.Core.Models;
using Bannerlord.KnighthoodOrders.Core.Notifications;
using Bannerlord.KnighthoodOrders.Core.Services;
using Bannerlord.KnighthoodOrders.Quests;
using Bannerlord.KnighthoodOrders.Settings;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Map;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Buildings;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Behaviors
{
    public partial class KnighthoodOrderCampaignBehavior
    {
        #region Grandmaster & Diplomatic Relation System

        public IReadOnlyDictionary<string, Hero> OrderGrandmasters => _orderGrandmasters;
        public IReadOnlyDictionary<string, Clan> OrderOrganizationClans => _orderOrganizationClans;

        /// <summary>
        /// Reads the currently registered organization without creating campaign objects.
        /// </summary>
        public Clan? GetOrderOrganizationClan(KnighthoodOrder? order)
        {
            if (order == null || string.IsNullOrWhiteSpace(order.Id)) return null;
            return _orderOrganizationClans.TryGetValue(order.Id, out Clan? clan) ? clan : null;
        }

        /// <summary>
        /// Reads the current Grandmaster without triggering the creation fallback.
        /// </summary>
        public Hero? GetRegisteredGrandmaster(KnighthoodOrder? order)
        {
            if (order == null || string.IsNullOrWhiteSpace(order.Id)) return null;
            return _orderGrandmasters.TryGetValue(order.Id, out Hero? hero) ? hero : null;
        }

        private sealed class GrandmasterProfile
        {
            public Dictionary<SkillObject, int> Skills { get; } = new();
            public Dictionary<SkillObject, int> Focus { get; } = new();
            public Dictionary<CharacterAttribute, int> Attributes { get; } = new();
            public Dictionary<TraitObject, int> Traits { get; } = new();
            public List<PerkObject> Perks { get; } = new();
            public int Level { get; set; }
            public int TotalXp { get; set; }
            public int UnspentFocusPoints { get; set; }
            public int UnspentAttributePoints { get; set; }
        }

        private sealed class PendingGrandmasterSuccession
        {
            public KnighthoodOrder Order { get; init; } = null!;
            public Clan Organization { get; init; } = null!;
            public Hero FormerGrandmaster { get; init; } = null!;
            public Hero Successor { get; init; } = null!;
            public GrandmasterProfile Profile { get; init; } = null!;
            public int PlayerRelation { get; init; }
            public string Cause { get; init; } = string.Empty;
        }

        private static GrandmasterProfile CaptureGrandmasterProfile(Hero hero)
        {
            var profile = new GrandmasterProfile
            {
                Level = hero.Level,
                TotalXp = hero.HeroDeveloper.TotalXp,
                UnspentFocusPoints = hero.HeroDeveloper.UnspentFocusPoints,
                UnspentAttributePoints = hero.HeroDeveloper.UnspentAttributePoints
            };
            foreach (SkillObject skill in Skills.All)
            {
                profile.Skills[skill] = hero.GetSkillValue(skill);
                profile.Focus[skill] = hero.HeroDeveloper.GetFocus(skill);
            }
            foreach (CharacterAttribute attribute in Attributes.All)
                profile.Attributes[attribute] = hero.GetAttributeValue(attribute);
            foreach (TraitObject trait in TraitObject.All)
                profile.Traits[trait] = hero.GetTraitLevel(trait);
            foreach (PerkObject perk in PerkObject.All)
            {
                if (hero.GetPerkValue(perk)) profile.Perks.Add(perk);
            }
            return profile;
        }

        private static void RestoreGrandmasterProfile(Hero hero, GrandmasterProfile profile)
        {
            HeroDeveloper developer = hero.HeroDeveloper;
            foreach (KeyValuePair<CharacterAttribute, int> item in profile.Attributes)
            {
                int current = hero.GetAttributeValue(item.Key);
                if (current > item.Value) developer.RemoveAttribute(item.Key, current - item.Value);
                else if (current < item.Value) developer.AddAttribute(item.Key, item.Value - current, checkUnspentPoints: false);
            }
            foreach (KeyValuePair<SkillObject, int> item in profile.Focus)
            {
                int current = developer.GetFocus(item.Key);
                if (current > item.Value) developer.RemoveFocus(item.Key, current - item.Value);
                else if (current < item.Value) developer.AddFocus(item.Key, item.Value - current, checkUnspentFocusPoints: false);
            }
            foreach (KeyValuePair<SkillObject, int> item in profile.Skills)
                developer.SetInitialSkillLevel(item.Key, item.Value);
            foreach (KeyValuePair<TraitObject, int> item in profile.Traits)
                hero.SetTraitLevel(item.Key, item.Value);

            hero.ClearPerks();
            foreach (PerkObject perk in profile.Perks)
                developer.AddPerk(perk);

            hero.Level = profile.Level;
            developer.SetInitialLevel(profile.Level);
            developer.UnspentFocusPoints = profile.UnspentFocusPoints;
            developer.UnspentAttributePoints = profile.UnspentAttributePoints;
        }

        private static bool GrandmasterProfilesMatch(GrandmasterProfile expected, Hero actual)
        {
            if (actual.Level != expected.Level || actual.HeroDeveloper.UnspentFocusPoints != expected.UnspentFocusPoints ||
                actual.HeroDeveloper.UnspentAttributePoints != expected.UnspentAttributePoints)
                return false;
            if (expected.Skills.Any(item => actual.GetSkillValue(item.Key) != item.Value) ||
                expected.Focus.Any(item => actual.HeroDeveloper.GetFocus(item.Key) != item.Value) ||
                expected.Attributes.Any(item => actual.GetAttributeValue(item.Key) != item.Value) ||
                expected.Traits.Any(item => actual.GetTraitLevel(item.Key) != item.Value))
                return false;
            return expected.Perks.All(actual.GetPerkValue) &&
                   PerkObject.All.Where(perk => actual.GetPerkValue(perk)).All(expected.Perks.Contains);
        }

        private static object DescribeGrandmasterProfile(GrandmasterProfile profile)
        {
            return new
            {
                profile.Level,
                profile.TotalXp,
                profile.UnspentFocusPoints,
                profile.UnspentAttributePoints,
                skills = profile.Skills.Select(item => new { id = item.Key.StringId, value = item.Value }),
                focus = profile.Focus.Select(item => new { id = item.Key.StringId, value = item.Value }),
                attributes = profile.Attributes.Select(item => new { id = item.Key.StringId, value = item.Value }),
                traits = profile.Traits.Select(item => new { id = item.Key.StringId, value = item.Value }),
                perks = profile.Perks.Select(perk => perk.StringId)
            };
        }

        private void OnBeforeHeroKilled(Hero victim, Hero killer, KillCharacterAction.KillCharacterActionDetail detail, bool showNotification)
        {
            if (victim == null || victim == Hero.MainHero) return;
            KnighthoodOrder? order = _orderGrandmasters.FirstOrDefault(item => item.Value == victim)
                .Key is string orderId ? KnighthoodOrderManager.Instance.GetOrderById(orderId) : null;
            if (order == null || !_orderOrganizationClans.TryGetValue(order.Id, out Clan? organization) ||
                organization == null || organization.Leader != victim || organization.IsEliminated ||
                _grandmasterSuccessionsInProgress.Contains(order.Id))
                return;

            _grandmasterSuccessionsInProgress.Add(order.Id);
            GrandmasterProfile profile;
            int playerRelation;
            try
            {
                profile = CaptureGrandmasterProfile(victim);
                playerRelation = Hero.MainHero == null ? 0 : CharacterRelationManager.GetHeroRelation(Hero.MainHero, victim);
            }
            catch (Exception ex)
            {
                _grandmasterSuccessionsInProgress.Remove(order.Id);
                CampaignDiagnosticsLogger.Log("grandmaster_succession_failed", new
                {
                    order = order.Id,
                    clan = organization.StringId,
                    victim = victim.StringId,
                    cause = detail.ToString(),
                    phase = "snapshot",
                    error = ex.ToString()
                });
                return;
            }
            CampaignDiagnosticsLogger.Log("grandmaster_succession_started", new
            {
                order = order.Id,
                clan = organization.StringId,
                victim = victim.StringId,
                killer = killer?.StringId,
                cause = detail.ToString(),
                player_relation_before = playerRelation,
                profile = DescribeGrandmasterProfile(profile)
            });

            Hero? successor = null;
            try
            {
                Settlement? home = Settlement.All.FirstOrDefault(s => s.IsTown && s.Culture?.StringId == order.CultureId)
                    ?? Settlement.All.FirstOrDefault(s => s.IsCastle && s.Culture?.StringId == order.CultureId)
                    ?? victim.CurrentSettlement
                    ?? Settlement.All.FirstOrDefault(s => s.IsTown);
                CharacterObject? template = !string.IsNullOrEmpty(order.PreceptorId)
                    ? MBObjectManager.Instance?.GetObject<CharacterObject>(order.PreceptorId)
                    : null;
                template ??= victim.CharacterObject;
                if (home == null || template == null)
                    throw new InvalidOperationException("Successor home settlement or character template is unavailable.");

                successor = HeroCreator.CreateSpecialHero(template, home, organization, null, 48);
                NameGenerator.Current.GenerateHeroNameAndHeroFullName(successor, out TextObject firstName, out TextObject fullName, useDeterministicValues: false);
                fullName = successor.IsFemale
                    ? new TextObject("{=bko_grandmistress_titled_name}Grandmistress {FIRST_NAME}")
                    : new TextObject("{=bko_grandmaster_titled_name}Grandmaster {FIRST_NAME}");
                fullName.SetTextVariable("FIRST_NAME", firstName);
                if (fullName.ToString() == victim.Name.ToString())
                {
                    fullName = new TextObject("{=bko_grandmaster_successor_name}Grandmaster {FIRST_NAME} the Successor");
                    fullName.SetTextVariable("FIRST_NAME", firstName);
                }
                successor.SetName(fullName, firstName);
                successor.ChangeState(Hero.CharacterStates.Active);
                EnterSettlementAction.ApplyForCharacterOnly(successor, home);
                RestoreGrandmasterProfile(successor, profile);
                if (Hero.MainHero != null)
                    CharacterRelationManager.SetHeroRelation(Hero.MainHero, successor, playerRelation);

                organization.SetLeader(successor);
                _orderGrandmasters[order.Id] = successor;
                var pending = new PendingGrandmasterSuccession
                {
                    Order = order,
                    Organization = organization,
                    FormerGrandmaster = victim,
                    Successor = successor,
                    Profile = profile,
                    PlayerRelation = playerRelation,
                    Cause = detail.ToString()
                };
                _pendingGrandmasterSuccessions[order.Id] = pending;
                CampaignEventDispatcher.Instance.OnClanLeaderChanged(victim, successor);
                CampaignDiagnosticsLogger.Log("grandmaster_succession_assigned", new
                {
                    order = order.Id,
                    clan = organization.StringId,
                    victim = victim.StringId,
                    successor = successor.StringId,
                    successor_name = successor.Name.ToString(),
                    player_relation_after = Hero.MainHero == null ? 0 : CharacterRelationManager.GetHeroRelation(Hero.MainHero, successor),
                    profile_matches = GrandmasterProfilesMatch(profile, successor)
                });
            }
            catch (Exception ex)
            {
                if (successor != null && successor.IsAlive && successor.Clan == organization)
                {
                    bool needsLeaderChangeEvent = organization.Leader != successor;
                    if (needsLeaderChangeEvent) organization.SetLeader(successor);
                    _orderGrandmasters[order.Id] = successor;
                    _pendingGrandmasterSuccessions[order.Id] = new PendingGrandmasterSuccession
                    {
                        Order = order,
                        Organization = organization,
                        FormerGrandmaster = victim,
                        Successor = successor,
                        Profile = profile,
                        PlayerRelation = playerRelation,
                        Cause = detail.ToString()
                    };
                    if (needsLeaderChangeEvent)
                        CampaignEventDispatcher.Instance.OnClanLeaderChanged(victim, successor);
                }
                else
                {
                    _grandmasterSuccessionsInProgress.Remove(order.Id);
                }
                CampaignDiagnosticsLogger.Log("grandmaster_succession_failed", new
                {
                    order = order.Id,
                    clan = organization.StringId,
                    victim = victim.StringId,
                    cause = detail.ToString(),
                    phase = "before_hero_killed",
                    error = ex.ToString()
                });
                Debug.Print($"[BKO] Successione fallita per {order.Id}; la morte vanilla prosegue: {ex.Message}");
            }
        }

        private void OnHeroKilled(Hero victim, Hero killer, KillCharacterAction.KillCharacterActionDetail detail, bool showNotification)
        {
            string? orderId = _pendingGrandmasterSuccessions
                .FirstOrDefault(item => item.Value.FormerGrandmaster == victim).Key;
            if (string.IsNullOrEmpty(orderId) || !_pendingGrandmasterSuccessions.TryGetValue(orderId, out PendingGrandmasterSuccession? pending)) return;

            bool relationMatches = Hero.MainHero == null ||
                CharacterRelationManager.GetHeroRelation(Hero.MainHero, pending.Successor) == pending.PlayerRelation;
            bool valid = !victim.IsAlive && pending.Successor.IsAlive && !pending.Organization.IsEliminated &&
                pending.Organization.Leader == pending.Successor && pending.Successor.Clan == pending.Organization &&
                relationMatches && GrandmasterProfilesMatch(pending.Profile, pending.Successor) &&
                pending.Successor.PartyBelongedTo == null &&
                !_roamingPartiesByOrder.Values.SelectMany(ids => ids)
                    .Any(id => Campaign.Current?.CampaignObjectManager.Find<MobileParty>(id)?.MemberRoster.Contains(pending.Successor.CharacterObject) == true);

            CampaignDiagnosticsLogger.Log(valid ? "grandmaster_succession_completed" : "grandmaster_succession_failed", new
            {
                order = orderId,
                clan = pending.Organization.StringId,
                victim = victim.StringId,
                successor = pending.Successor.StringId,
                cause = pending.Cause,
                post_event_cause = detail.ToString(),
                victim_dead = !victim.IsAlive,
                successor_alive = pending.Successor.IsAlive,
                clan_eliminated = pending.Organization.IsEliminated,
                leader_matches = pending.Organization.Leader == pending.Successor,
                relation_before = pending.PlayerRelation,
                relation_after = Hero.MainHero == null ? 0 : CharacterRelationManager.GetHeroRelation(Hero.MainHero, pending.Successor),
                profile_matches = GrandmasterProfilesMatch(pending.Profile, pending.Successor),
                successor_has_party = pending.Successor.PartyBelongedTo != null,
                result = valid ? "PASS" : "FAIL"
            });
            _pendingGrandmasterSuccessions.Remove(orderId);
            _grandmasterSuccessionsInProgress.Remove(orderId);
        }

        public IReadOnlyList<string> ValidateOrderOrganization(KnighthoodOrder order)
        {
            var failures = new List<string>();
            if (order.IsCustomPlayerOrder)
            {
                if (GetOrderOrganizationClan(order) != null)
                    failures.Add("custom player order unexpectedly has an NPC organization clan");
                if (GetRegisteredGrandmaster(order) != null)
                    failures.Add("custom player order unexpectedly has an NPC Grandmaster");
                foreach (var chapter in _chapters)
                {
                    if (chapter.Value == null) continue;
                    Settlement? settlement = Settlement.Find(chapter.Key);
                    KnighthoodOrder? chapterOrder = settlement != null ? GetChapterOrder(settlement) : null;
                    if (chapterOrder?.Id == order.Id)
                    {
                        ValidateChapterPreceptorInvariants(chapter.Key, chapter.Value.PreceptorHero, failures);
                    }

                    if (string.IsNullOrEmpty(chapter.Value.ActivePatrolPartyId)) continue;
                    MobileParty? party = Campaign.Current?.CampaignObjectManager.Find<MobileParty>(chapter.Value.ActivePatrolPartyId);
                    if (party == null || !party.IsActive || settlement == null) continue;
                    if (chapterOrder?.Id == order.Id && party.ActualClan != settlement.OwnerClan)
                        failures.Add($"territorial patrol {party.StringId} is not assigned to the settlement owner clan");
                }
                return failures;
            }
            Clan? clan = GetOrderOrganizationClan(order);
            Hero? grandmaster = GetRegisteredGrandmaster(order);

            if (clan == null)
            {
                failures.Add("organization clan is not registered");
            }
            if (grandmaster == null || !grandmaster.IsAlive)
            {
                failures.Add("registered Grandmaster is missing or dead");
            }
            if (clan != null)
            {
                if (clan.IsEliminated)
                    failures.Add("organization clan is marked as eliminated");
                if (clan.Tier < 1)
                    failures.Add($"organization clan tier is {clan.Tier}; expected >= 1");
                if (clan.InitialHomeSettlement == null)
                    failures.Add("organization clan has no initial home settlement");
                if (clan.Leader == null || clan.Leader != grandmaster)
                    failures.Add("clan leader does not match the registered Grandmaster");
                if (clan.Kingdom != null) failures.Add("organization clan belongs to a kingdom");
                if (clan.IsRebelClan) failures.Add("organization clan is marked as a rebel clan");
                if (clan.IsBanditFaction) failures.Add("organization clan is marked as a bandit faction");
                if (clan.IsOutlaw) failures.Add("organization clan is marked as an outlaw faction");
            }
            if (grandmaster != null && clan != null && grandmaster.Clan != clan)
                failures.Add("registered Grandmaster belongs to another clan");

            if (clan != null)
            {
                foreach (Clan otherClan in Clan.All)
                {
                    if (otherClan != clan && otherClan.Kingdom != null && clan.IsAtWarWith(otherClan))
                        failures.Add($"organization is at war with kingdom clan {otherClan.StringId}");
                    if (otherClan.IsBanditFaction && otherClan != clan && !clan.IsAtWarWith(otherClan))
                        failures.Add($"organization is not hostile to bandit/deserter clan {otherClan.StringId}");
                }

                if (KnighthoodOrderSettings.Instance?.InterOrderHostility == true)
                {
                    foreach (KnighthoodOrder rivalOrder in KnighthoodOrderManager.Instance.Orders)
                    {
                        if (rivalOrder.Id == order.Id || !AreOrdersRivals(order, rivalOrder)) continue;
                        Clan? rivalClan = GetOrderOrganizationClan(rivalOrder);
                        if (rivalClan != null && !clan.IsAtWarWith(rivalClan))
                            failures.Add($"organization is not hostile to rival Order {rivalOrder.Id}");
                    }
                }
            }

            if (_roamingPartiesByOrder.TryGetValue(order.Id, out List<string>? partyIds))
            {
                foreach (string partyId in partyIds)
                {
                    MobileParty? party = Campaign.Current?.CampaignObjectManager.Find<MobileParty>(partyId);
                    if (party == null || !party.IsActive) continue;
                    if (clan != null && party.ActualClan != clan)
                        failures.Add($"errant party {partyId} is not assigned to the order clan");
                    if (grandmaster != null && party.Owner != grandmaster)
                        failures.Add($"errant party {partyId} owner does not resolve to the current Grandmaster");
                    if (!(party.PartyComponent is ErrantOrderPartyComponent))
                        failures.Add($"errant party {partyId} does not use the successor-aware owner component");
                    if (party.LeaderHero != null)
                        failures.Add($"errant party {partyId} has a party leader; expected a leaderless company");
                    if (grandmaster != null && party.MemberRoster.Contains(grandmaster.CharacterObject))
                        failures.Add($"Grandmaster is present in errant party {partyId} roster");
                }
            }

            foreach (var chapter in _chapters)
            {
                if (chapter.Value == null) continue;
                Settlement? settlement = Settlement.Find(chapter.Key);
                KnighthoodOrder? chapterOrder = settlement != null ? GetChapterOrder(settlement) : null;
                if (chapterOrder?.Id == order.Id)
                {
                    ValidateChapterPreceptorInvariants(chapter.Key, chapter.Value.PreceptorHero, failures);
                }

                if (string.IsNullOrEmpty(chapter.Value.ActivePatrolPartyId)) continue;
                MobileParty? party = Campaign.Current?.CampaignObjectManager.Find<MobileParty>(chapter.Value.ActivePatrolPartyId);
                if (party == null || !party.IsActive || settlement == null) continue;
                if (chapterOrder?.Id == order.Id && party.ActualClan != settlement.OwnerClan)
                    failures.Add($"territorial patrol {party.StringId} is not assigned to the settlement owner clan");
            }

            return failures;
        }

        private static void ValidateChapterPreceptorInvariants(string settlementId, Hero? preceptor, List<string> failures)
        {
            if (preceptor == null || !preceptor.IsAlive) return;
            if (preceptor.Clan != null)
                failures.Add($"chapter preceptor {preceptor.StringId} at {settlementId} unexpectedly belongs to clan {preceptor.Clan.StringId}");
            if (preceptor.GovernorOf != null)
                failures.Add($"chapter preceptor {preceptor.StringId} at {settlementId} is assigned as governor");
            if (preceptor.PartyBelongedTo != null)
                failures.Add($"chapter preceptor {preceptor.StringId} at {settlementId} belongs to party {preceptor.PartyBelongedTo.StringId}");
        }

        public IReadOnlyList<string> ValidateOrderOrganizations(KnighthoodOrder? order = null)
        {
            var failures = new List<string>();
            IEnumerable<KnighthoodOrder> orders = order == null
                ? KnighthoodOrderManager.Instance.Orders
                : new[] { order };

            foreach (KnighthoodOrder currentOrder in orders)
            {
                IReadOnlyList<string> orderFailures = ValidateOrderOrganization(currentOrder);
                if (orderFailures.Count == 0)
                {
                    CampaignDiagnosticsLogger.Log("organization_validated", new { order = currentOrder.Id });
                    continue;
                }

                failures.AddRange(orderFailures.Select(failure => $"{currentOrder.Id}: {failure}"));
                CampaignDiagnosticsLogger.Log("organization_invariant_failed", new
                {
                    order = currentOrder.Id,
                    failures = orderFailures
                });
            }

            return failures;
        }

        public Hero? GetOrCreateGrandmaster(KnighthoodOrder order)
        {
            if (order == null) return null;

            Clan? organization = EnsureOrderOrganization(order);
            if (organization == null)
            {
                return null;
            }

            return organization.Leader;
        }

        private static Settlement? ResolveGrandmasterHomeSettlement(KnighthoodOrder order)
        {
            if (!string.IsNullOrWhiteSpace(order.GrandmasterSettlementId))
            {
                Settlement? configuredSettlement = Settlement.Find(order.GrandmasterSettlementId);
                if (configuredSettlement != null && (configuredSettlement.IsTown || configuredSettlement.IsCastle))
                {
                    return configuredSettlement;
                }

                Settlement? fallbackSettlement = Settlement.All.FirstOrDefault(s => s.IsTown && s.Culture?.StringId == order.CultureId)
                    ?? Settlement.All.FirstOrDefault(s => s.IsCastle && s.Culture?.StringId == order.CultureId);
                CampaignDiagnosticsLogger.Log("grandmaster_seat_fallback", new
                {
                    order = order.Id,
                    configured_settlement = order.GrandmasterSettlementId,
                    fallback_settlement = fallbackSettlement?.StringId
                });
                return fallbackSettlement;
            }

            return Settlement.All.FirstOrDefault(s => s.IsTown && s.Culture?.StringId == order.CultureId)
                ?? Settlement.All.FirstOrDefault(s => s.IsCastle && s.Culture?.StringId == order.CultureId);
        }

        private static void EnsureOrderOrganizationBaseline(KnighthoodOrder order, Clan organizationClan, Settlement? homeSettlement = null)
        {
            if (organizationClan == null || organizationClan.IsEliminated) return;

            if (organizationClan.InitialHomeSettlement == null)
            {
                Settlement? resolvedHome = homeSettlement ?? ResolveGrandmasterHomeSettlement(order);
                if (resolvedHome != null)
                {
                    organizationClan.SetInitialHomeSettlement(resolvedHome);
                }
            }

            if (organizationClan.FactionMidSettlement == null)
            {
                organizationClan.CalculateMidSettlement();
            }

            var clanTierModel = Campaign.Current?.Models?.ClanTierModel;
            int minTargetTier = clanTierModel != null ? Math.Min(1, clanTierModel.MaxClanTier) : 1;
            if (organizationClan.Tier < minTargetTier)
            {
                float requiredRenown = 50f;
                if (clanTierModel != null)
                {
                    int modelRequired = clanTierModel.GetRequiredRenownForTier(minTargetTier);
                    if (modelRequired > 0) requiredRenown = modelRequired;
                }

                float renownDelta = Math.Max(1f, requiredRenown - organizationClan.Renown);
                organizationClan.AddRenown(renownDelta, shouldNotify: false);
            }
        }

        private Clan? EnsureOrderOrganization(KnighthoodOrder order)
        {
            if (order == null || order.IsCustomPlayerOrder || Campaign.Current == null) return null;
            if (_unsupportedLegacyOrganizationSave)
            {
                CampaignDiagnosticsLogger.Log("organization_legacy_save_unsupported", new { order = order.Id });
                return null;
            }

            if (_orderOrganizationClans.TryGetValue(order.Id, out Clan? registeredClan) && registeredClan != null)
            {
                Hero? registeredGrandmaster = registeredClan.Leader;
                if (!registeredClan.IsEliminated &&
                    registeredGrandmaster != null && registeredGrandmaster.IsAlive &&
                    _orderGrandmasters.TryGetValue(order.Id, out Hero? mappedGrandmaster) && mappedGrandmaster == registeredGrandmaster)
                {
                    EnsureOrderOrganizationBaseline(order, registeredClan);
                    return registeredClan;
                }

                CampaignDiagnosticsLogger.Log("organization_invariant_failed", new
                {
                    order = order.Id,
                    clan = registeredClan.StringId,
                    is_eliminated = registeredClan.IsEliminated,
                    issue = registeredClan.IsEliminated
                        ? "registered_organization_is_eliminated"
                        : "registered_organization_has_no_matching_live_grandmaster"
                });
                return null;
            }

            Settlement? culturalSettlement = ResolveGrandmasterHomeSettlement(order);
            CultureObject? culture = MBObjectManager.Instance?.GetObject<CultureObject>(order.CultureId);
            string templateId = !string.IsNullOrEmpty(order.PreceptorId) ? order.PreceptorId : "steel_lily_preceptor";
            CharacterObject? template = MBObjectManager.Instance?.GetObject<CharacterObject>(templateId);
            if (culturalSettlement == null || culture == null || template == null)
            {
                CampaignDiagnosticsLogger.Log("organization_creation_failed", new
                {
                    order = order.Id,
                    reason = "missing_required_order_culture_settlement_or_grandmaster_template",
                    cultural_settlement = culturalSettlement?.StringId,
                    culture = culture?.StringId,
                    template = template?.StringId,
                    template_id = templateId
                });
                return null;
            }

            Clan? organizationClan = null;
            Hero? grandmaster = null;
            try
            {
                string clanId = $"bko_order_org_{order.Id}";
                organizationClan = Campaign.Current.CampaignObjectManager.Find<Clan>(clanId);
                if (organizationClan != null)
                {
                    CampaignDiagnosticsLogger.Log("organization_creation_failed", new
                    {
                        order = order.Id,
                        clan = clanId,
                        reason = "unregistered_existing_clan_id"
                    });
                    return null;
                }

                organizationClan = Clan.CreateClan(clanId);
                TextObject clanName = new TextObject("{=bko_errant_clan_name}{ORDER_NAME} Errants");
                clanName.SetTextVariable("ORDER_NAME", order.Name);
                organizationClan.ChangeClanName(clanName, clanName);
                organizationClan.Culture = culture;
                Clan? visualSourceClan = culturalSettlement.OwnerClan;
                organizationClan.Color = visualSourceClan?.Color ?? 0xFFB2B2B2;
                organizationClan.Color2 = visualSourceClan?.Color2 ?? 0xFF4A4A4A;
                Banner? banner = visualSourceClan?.ClanOriginalBanner ?? Clan.PlayerClan?.ClanOriginalBanner;
                if (banner != null) organizationClan.Banner = new Banner(banner);
                OrderBannerService.ApplyToOrganization(order, organizationClan, "creation");

                grandmaster = HeroCreator.CreateSpecialHero(template, culturalSettlement, organizationClan, null, 48);

                string gmName = !string.IsNullOrEmpty(order.GrandmasterName) ? order.GrandmasterName : GetDefaultGrandmasterName(order);
                TextObject nameObj = new TextObject(gmName);
                grandmaster.SetName(nameObj, nameObj);
                grandmaster.ChangeState(Hero.CharacterStates.Active);
                EnterSettlementAction.ApplyForCharacterOnly(grandmaster, culturalSettlement);
                organizationClan.SetLeader(grandmaster);
                EnsureOrderOrganizationBaseline(order, organizationClan, culturalSettlement);
                InitializeStartingRelation(grandmaster, order);

                _orderOrganizationClans[order.Id] = organizationClan;
                _orderGrandmasters[order.Id] = grandmaster;
                CampaignEventDispatcher.Instance.OnClanCreated(organizationClan, isCompanion: false);
                CampaignDiagnosticsLogger.Log("organization_created", new
                {
                    order = order.Id,
                    clan = organizationClan.StringId,
                    tier = organizationClan.Tier,
                    renown = organizationClan.Renown,
                    grandmaster = grandmaster.StringId,
                    culture = organizationClan.Culture?.StringId,
                    settlement = culturalSettlement.StringId,
                    initial_home = organizationClan.InitialHomeSettlement?.StringId,
                    kingdom = organizationClan.Kingdom?.StringId,
                    is_rebel = organizationClan.IsRebelClan,
                    is_bandit = organizationClan.IsBanditFaction,
                    is_outlaw = organizationClan.IsOutlaw
                });
                Debug.Print($"[BKO] Creata organizzazione '{organizationClan.Name}' con Gran Maestro '{grandmaster.Name}' per '{order.Id}'.");
                return organizationClan;
            }
            catch (Exception ex)
            {
                CampaignDiagnosticsLogger.Log("organization_creation_failed", new
                {
                    order = order.Id,
                    clan = organizationClan?.StringId,
                    grandmaster = grandmaster?.StringId,
                    reason = ex.ToString()
                });
                Debug.Print($"[BKO] Errore critico nella creazione dell'organizzazione per '{order.Id}': {ex.Message}");
                return null;
            }
        }

        public string GetDefaultGrandmasterName(KnighthoodOrder order)
        {
            if (!string.IsNullOrEmpty(order.GrandmasterName))
            {
                return order.GrandmasterName;
            }
            return order.Id switch
            {
                "order_steel_lily" => BkoText.S("bko_gm_steel_lily", "Grandmaster Geoffroi de Valmont"),
                "order_iron_rose" => BkoText.S("bko_gm_iron_rose", "Grandmistress Eleanor of the Thorn"),
                "order_verdant_oak" => BkoText.S("bko_gm_verdant_oak", "Grandmaster Kaelen Oakshield"),
                "order_silver_wolf" => BkoText.S("bko_gm_silver_wolf", "Grandmaster Torvald Frostfang"),
                "order_solar_eagle" => BkoText.S("bko_gm_solar_eagle", "Grandmaster Julianos Aetios"),
                "order_gilded_lance" => BkoText.S("bko_gm_gilded_lance", "Grandmaster Cassian the Invictus"),
                "order_desert_scorpion" => BkoText.S("bko_gm_desert_scorpion", "Grandmaster Tariq al-Dahab"),
                "order_dune_wind" => BkoText.S("bko_gm_dune_wind", "Grandmaster Malik al-Rih"),
                "order_steppe_drake" => BkoText.S("bko_gm_steppe_drake", "Grandmaster Bayan the Dragon"),
                "order_crimson_horde" => BkoText.S("bko_gm_crimson_horde", "Grandmaster Temur the Unbroken"),
                "order_sea_drake" => BkoText.S("bko_gm_sea_drake", "Grandmaster Harald Sea-Reaver"),
                "order_storm_raven" => BkoText.S("bko_gm_storm_raven", "Grandmaster Bjorn Iron-Crow"),
                _ => BkoText.S("bko_gm_generic", "Grandmaster of the {ORDER_NAME}", ("ORDER_NAME", order.Name))
            };
        }

        private void InitializeStartingRelation(Hero grandmaster, KnighthoodOrder order)
        {
            if (grandmaster == null || Hero.MainHero == null) return;

            int startingRel = 0;

            if (Hero.MainHero.Culture?.StringId == order.CultureId)
            {
                startingRel += 10;
            }

            int honor = Hero.MainHero.GetTraitLevel(DefaultTraits.Honor);
            if (honor > 0)
            {
                startingRel += 5;
            }
            else if (honor < 0)
            {
                startingRel -= 10;
            }

            if (startingRel != 0)
            {
                CharacterRelationManager.SetHeroRelation(Hero.MainHero, grandmaster, startingRel);
            }
        }

        public int GetOrderRelation(KnighthoodOrder order)
        {
            if (order == null || Hero.MainHero == null) return 0;
            if (order.IsCustomPlayerOrder) return 100;
            var gm = GetRegisteredGrandmaster(order);
            if (gm == null) return 0;
            return CharacterRelationManager.GetHeroRelation(Hero.MainHero, gm);
        }

        public bool CanAccessChapterServices(KnighthoodOrder? order)
        {
            if (order == null || IsBannedFromOrder(order.Id)) return false;
            if (order.IsCustomPlayerOrder) return true;
            Hero? grandmaster = GetRegisteredGrandmaster(order);
            return grandmaster != null && grandmaster.IsAlive && GetOrderRelation(order) >= 0;
        }

        public void ChangeOrderRelation(KnighthoodOrder order, int amount, bool showNotification = true)
        {
            if (order == null || amount == 0 || Hero.MainHero == null) return;
            var gm = GetOrCreateGrandmaster(order);
            if (gm == null) return;

            ChangeRelationAction.ApplyPlayerRelation(gm, amount, showNotification);
            Debug.Print($"[BKO] Relazione con '{order.Id}' cambiata di {amount} (Totale: {CharacterRelationManager.GetHeroRelation(Hero.MainHero, gm)})");
        }

        public void SetOrderRelation(KnighthoodOrder order, int value)
        {
            if (order == null || Hero.MainHero == null) return;
            var gm = GetOrCreateGrandmaster(order);
            if (gm == null) return;

            int clamped = Math.Max(-100, Math.Min(100, value));
            CharacterRelationManager.SetHeroRelation(Hero.MainHero, gm, clamped);
            if (clamped < 0)
            {
                CancelOrderQuestsForNegativeRelations();
            }
            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] Relation with {gm.Name} set to {clamped}.",
                Color.FromUint(0xFF33CC33)));
        }

        #endregion
    }
}
