using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Bannerlord.KnighthoodOrders.Core.Data;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    /// <summary>
    /// Progressione delle truppe CKO basata su Pool XP nativo da battaglia (party, clan, pattuglie CKO e guarnigioni),
    /// specializzazione libera con respec (-/+ con rimborso 80% e vincolo Item.Difficulty)
    /// e promozione esplicita di Tier subordinata a una soglia minima di abilità.
    /// </summary>
    public static class CustomOrderTrainingService
    {
        public static readonly string[] TrainableSkillIds =
        {
            "OneHanded", "TwoHanded", "Polearm", "Bow", "Crossbow", "Throwing", "Riding", "Athletics"
        };

        public const int SkillStep = 5;
        public const int SquireBaseSkill = 40;
        public const int KnightBaseSkill = 60;
        public const int MaxTrainableSkill = 300;
        public const int SquireBaseLevel = 16;
        public const int KnightBaseLevel = 21;
        public const int SquireMaxTier = 6;
        public const int KnightMaxTier = 7;
        public const double RespecRefundRate = 0.80;
        public const double CombatXpPerPoolXp = 25.0;

        private static readonly Color InfoColor = Color.FromUint(0xFF88CCFF);
        private static ConditionalWeakTable<MapEvent, StrongBox<int>> PendingBattlePoolXp = new();

        public static void ResetTransientState()
        {
            PendingBattlePoolXp = new ConditionalWeakTable<MapEvent, StrongBox<int>>();
        }

        // ── Skill helpers ─────────────────────────────────────────────

        public static int GetBaseSkillFloor(CustomOrderTroopRole role)
            => role == CustomOrderTroopRole.Knight ? KnightBaseSkill : SquireBaseSkill;

        public static int GetMaxTroopTier(CustomOrderTroopRole role)
            => role == CustomOrderTroopRole.Knight ? KnightMaxTier : SquireMaxTier;

        public static string? NormalizeTrainableSkillId(string? query)
        {
            if (string.IsNullOrWhiteSpace(query)) return null;
            string q = query!.Trim();

            switch (q.ToLowerInvariant())
            {
                case "1h": return "OneHanded";
                case "2h": return "TwoHanded";
                case "pole": return "Polearm";
                case "xbow": return "Crossbow";
                case "throw": return "Throwing";
            }

            string? exact = TrainableSkillIds.FirstOrDefault(id => string.Equals(id, q, StringComparison.OrdinalIgnoreCase));
            if (exact != null) return exact;

            return q.Length >= 2
                ? TrainableSkillIds.FirstOrDefault(id => id.StartsWith(q, StringComparison.OrdinalIgnoreCase))
                : null;
        }

        public static SkillObject? ResolveSkillObject(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return null;
            return TaleWorlds.CampaignSystem.Extensions.Skills.All
                .FirstOrDefault(s => string.Equals(s.StringId, skillId, StringComparison.OrdinalIgnoreCase));
        }

        public static int GetSkillValue(CustomOrderTroopProfile profile, string skillId)
        {
            if (profile?.Skills == null || string.IsNullOrEmpty(skillId)) return 0;
            return profile.Skills.TryGetValue(skillId, out int v) ? v : 0;
        }

        public static int GetTotalTrainableSkills(CustomOrderTroopProfile profile)
        {
            int sum = 0;
            foreach (string id in TrainableSkillIds) sum += GetSkillValue(profile, id);
            return sum;
        }

        public static int GetMaxTrainableSkill(CustomOrderTroopProfile profile)
        {
            int max = 0;
            foreach (string id in TrainableSkillIds)
            {
                int val = GetSkillValue(profile, id);
                if (val > max) max = val;
            }
            return max;
        }

        private static CustomOrderTroopProfile GetProfile(CustomOrderData data, CustomOrderTroopRole role)
            => role == CustomOrderTroopRole.Knight ? data.KnightProfile : data.SquireProfile;

        // ── Pool XP & Respec (- / +) ───────────────────────────────────

        public static int GetXpCostForStep(CustomOrderTroopRole role, int fromSkillValue)
        {
            double stepsAbove60 = Math.Max(0.0, (fromSkillValue - 60) / 5.0);
            double roleMult = role == CustomOrderTroopRole.Knight ? 1.25 : 1.0;
            double raw = 40.0 * Math.Pow(1.13, stepsAbove60) * roleMult;
            return Math.Max(40, (int)Math.Min(1_000_000.0, Math.Round(raw)));
        }

        public static int GetXpCostForNextStep(CustomOrderTroopProfile profile, CustomOrderTroopRole role, string skillId)
            => GetXpCostForStep(role, GetSkillValue(profile, skillId));

        public static int GetRespecRefundForPreviousStep(CustomOrderTroopProfile profile, CustomOrderTroopRole role, string skillId)
        {
            int curr = GetSkillValue(profile, skillId);
            int floor = GetBaseSkillFloor(role);
            if (curr - SkillStep < floor) return 0;
            int prevCost = GetXpCostForStep(role, curr - SkillStep);
            return Math.Max(1, (int)Math.Round(prevCost * RespecRefundRate));
        }

        public static bool CanDecreaseSkill(
            CustomOrderData? data,
            CustomOrderTroopRole role,
            string skillId,
            IEnumerable<ItemObject>? extraStagedItems,
            out int refundXp,
            out string reason)
        {
            refundXp = 0;
            reason = string.Empty;
            if (data == null)
            {
                reason = BkoText.S("bko_cko_no_custom_order", "No custom order founded.");
                return false;
            }

            string? normalized = NormalizeTrainableSkillId(skillId);
            if (normalized == null)
            {
                reason = BkoText.S("bko_cko_training_unknown_skill", "Unknown or non-trainable skill: {SKILL}.", ("SKILL", skillId ?? string.Empty));
                return false;
            }

            var profile = GetProfile(data, role);
            int curr = GetSkillValue(profile, normalized);
            int target = curr - SkillStep;
            int floor = GetBaseSkillFloor(role);
            if (target < floor)
            {
                reason = BkoText.S("bko_cko_respec_at_floor", "Cannot lower below starting baseline ({FLOOR}).", ("FLOOR", floor));
                return false;
            }

            // Controlla i vincoli hard Item.Difficulty su equipaggiati, in coda e in bozza carrello (es. Archi, Balestre, Cavalli).
            var checkItems = new List<ItemObject>();
            foreach (string id in profile.EquipmentSlots.Values)
            {
                if (string.IsNullOrWhiteSpace(id)) continue;
                var item = CustomOrderRuntimeService.ResolveCatalogItem(data, id);
                if (item != null) checkItems.Add(item);
            }
            foreach (var p in data.PendingReequips)
            {
                if (p == null || p.Role != role || string.IsNullOrWhiteSpace(p.TargetItemId)) continue;
                var item = CustomOrderRuntimeService.ResolveCatalogItem(data, p.TargetItemId);
                if (item != null) checkItems.Add(item);
            }
            if (extraStagedItems != null)
            {
                foreach (var item in extraStagedItems)
                {
                    if (item != null) checkItems.Add(item);
                }
            }

            foreach (ItemObject item in checkItems)
            {
                if (item.RelevantSkill == null || item.Difficulty <= 0) continue;
                if (!string.Equals(item.RelevantSkill.StringId, normalized, StringComparison.OrdinalIgnoreCase)) continue;
                if (item.Difficulty > target)
                {
                    reason = BkoText.S("bko_cko_respec_blocked_by_item", "Locked by equipped/queued item '{ITEM}' (requires {REQ}).",
                        ("ITEM", item.Name), ("REQ", item.Difficulty));
                    return false;
                }
            }

            refundXp = GetRespecRefundForPreviousStep(profile, role, normalized);
            return true;
        }

        public static bool TryIncreaseSkill(CustomOrderData? data, CustomOrderTroopRole role, string skillId, out string feedback)
        {
            if (data == null)
            {
                feedback = BkoText.S("bko_cko_no_custom_order", "No custom order founded.");
                return false;
            }

            string? normalized = NormalizeTrainableSkillId(skillId);
            if (normalized == null)
            {
                feedback = BkoText.S("bko_cko_training_unknown_skill", "Unknown or non-trainable skill: {SKILL}.", ("SKILL", skillId ?? string.Empty));
                return false;
            }

            var profile = GetProfile(data, role);
            int oldSkill = GetSkillValue(profile, normalized);
            if (oldSkill >= MaxTrainableSkill)
            {
                feedback = BkoText.S("bko_cko_training_skill_max", "Skill already at maximum ({MAX}).", ("MAX", MaxTrainableSkill));
                return false;
            }

            int cost = GetXpCostForNextStep(profile, role, normalized);
            if (data.DoctrineXp < cost)
            {
                feedback = BkoText.S("bko_cko_training_not_enough_xp", "Not enough Pool XP: {COST} required ({CURR} available).",
                    ("COST", cost), ("CURR", data.DoctrineXp));
                return false;
            }

            int newSkill = Math.Min(MaxTrainableSkill, oldSkill + SkillStep);
            data.DoctrineXp -= cost;
            profile.Skills[normalized] = newSkill;
            CustomOrderRuntimeService.ApplyOrReset(data);

            string skillName = ResolveSkillObject(normalized)?.Name?.ToString() ?? normalized;
            feedback = BkoText.S("bko_cko_training_xp_spent", "{TROOP}: {SKILL} {OLD} → {NEW} (−{COST} Pool XP).",
                ("TROOP", profile.Name), ("SKILL", skillName), ("OLD", oldSkill), ("NEW", newSkill), ("COST", cost));

            CampaignDiagnosticsLogger.Log("cko_pool_xp_spent", new
            {
                role = role.ToString(),
                skill = normalized,
                cost,
                old_skill = oldSkill,
                new_skill = newSkill,
                xp_left = data.DoctrineXp
            });
            return true;
        }

        public static bool TryDecreaseSkill(
            CustomOrderData? data,
            CustomOrderTroopRole role,
            string skillId,
            IEnumerable<ItemObject>? extraStagedItems,
            out string feedback)
        {
            if (!CanDecreaseSkill(data, role, skillId, extraStagedItems, out int refundXp, out string reason) || data == null)
            {
                feedback = reason;
                return false;
            }

            string normalized = NormalizeTrainableSkillId(skillId)!;
            var profile = GetProfile(data, role);
            int oldSkill = GetSkillValue(profile, normalized);
            int newSkill = oldSkill - SkillStep;

            profile.Skills[normalized] = newSkill;
            data.DoctrineXp += refundXp;
            CustomOrderRuntimeService.ApplyOrReset(data);

            string skillName = ResolveSkillObject(normalized)?.Name?.ToString() ?? normalized;
            feedback = BkoText.S("bko_cko_respec_refunded", "{TROOP}: {SKILL} {OLD} → {NEW} (+{REFUND} Pool XP refunded).",
                ("TROOP", profile.Name), ("SKILL", skillName), ("OLD", oldSkill), ("NEW", newSkill), ("REFUND", refundXp));

            CampaignDiagnosticsLogger.Log("cko_skill_respec", new
            {
                role = role.ToString(),
                skill = normalized,
                refund = refundXp,
                old_skill = oldSkill,
                new_skill = newSkill,
                xp_total = data.DoctrineXp
            });
            return true;
        }

        // ── Tier Promotion ────────────────────────────────────────────

        public static int GetRequiredMaxSkillForNextTier(int targetTier)
            => 50 + Math.Max(0, targetTier - 3) * 30;

        public static int GetPromoteTierXpCost(int targetTier)
        {
            double raw = 400.0 * Math.Pow(1.9, Math.Max(0, targetTier - 4));
            double clamped = Math.Min(1_000_000.0, raw);
            return Math.Max(100, (int)(Math.Round(clamped / 5.0) * 5));
        }

        public static bool CanPromoteTroopTier(
            CustomOrderData? data,
            CustomOrderTroopRole role,
            out int targetTier,
            out int targetLevel,
            out int reqMaxSkill,
            out int currentMaxSkill,
            out int xpCost,
            out string reason)
        {
            targetTier = 0;
            targetLevel = 0;
            reqMaxSkill = 0;
            currentMaxSkill = 0;
            xpCost = 0;
            reason = string.Empty;

            if (data == null)
            {
                reason = BkoText.S("bko_cko_no_custom_order", "No custom order founded.");
                return false;
            }

            var profile = GetProfile(data, role);
            int currentTier = CustomOrderRuntimeService.GetTroopTierForLevel(profile.Level);
            int maxTier = GetMaxTroopTier(role);
            currentMaxSkill = GetMaxTrainableSkill(profile);
            if (currentTier >= maxTier)
            {
                targetTier = currentTier;
                targetLevel = profile.Level;
                reason = BkoText.S("bko_cko_promote_at_max", "Already at maximum troop tier (T{MAX_T}).", ("MAX_T", maxTier));
                return false;
            }

            targetTier = currentTier + 1;
            targetLevel = Math.Max(profile.Level + 5, 5 + targetTier * 5 - 4);
            reqMaxSkill = GetRequiredMaxSkillForNextTier(targetTier);
            xpCost = GetPromoteTierXpCost(targetTier);

            if (currentMaxSkill < reqMaxSkill)
            {
                reason = BkoText.S("bko_cko_promote_requires_skill", "Requires at least 1 skill at {REQ} (current max: {CURR}).",
                    ("REQ", reqMaxSkill), ("CURR", currentMaxSkill));
                return false;
            }

            if (data.DoctrineXp < xpCost)
            {
                reason = BkoText.S("bko_cko_promote_not_enough_xp", "Requires {COST} Pool XP ({CURR} available).",
                    ("COST", xpCost), ("CURR", data.DoctrineXp));
                return false;
            }

            return true;
        }

        public static bool TryPromoteTroopTier(CustomOrderData? data, CustomOrderTroopRole role, out string feedback)
        {
            if (!CanPromoteTroopTier(data, role, out int targetTier, out int targetLevel, out _, out _, out int xpCost, out string reason) || data == null)
            {
                feedback = reason;
                return false;
            }

            var profile = GetProfile(data, role);
            int oldLevel = profile.Level;
            data.DoctrineXp -= xpCost;
            profile.Level = targetLevel;
            CustomOrderRuntimeService.ApplyOrReset(data);

            feedback = BkoText.S("bko_cko_promote_success", "{TROOP} promoted to Tier {TIER} (Lv {LV}, −{COST} Pool XP)!",
                ("TROOP", profile.Name), ("TIER", targetTier), ("LV", targetLevel), ("COST", xpCost));

            CampaignDiagnosticsLogger.Log("cko_troop_tier_promoted", new
            {
                role = role.ToString(),
                old_level = oldLevel,
                new_level = targetLevel,
                new_tier = targetTier,
                cost = xpCost,
                xp_left = data.DoctrineXp
            });
            return true;
        }

        // ── Native Combat XP -> Pool XP ───────────────────────────────

        private static bool IsEligibleCkoXpParty(PartyBase? party, IReadOnlyDictionary<string, SettlementChapterData> chapters)
        {
            if (party == null || Clan.PlayerClan == null) return false;
            if (party == PartyBase.MainParty) return true;

            MobileParty? mobile = party.MobileParty;
            if (mobile != null)
            {
                if (mobile.ActualClan == Clan.PlayerClan) return true;
                if (chapters != null)
                {
                    foreach (var ch in chapters.Values)
                    {
                        if (ch != null &&
                            string.Equals(ch.OrderId, CustomOrderConstants.OrderId, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(ch.ActivePatrolPartyId, mobile.StringId, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }
            }

            if (party.Settlement != null && party.Settlement.OwnerClan == Clan.PlayerClan) return true;
            return party.Owner?.Clan == Clan.PlayerClan;
        }

        public static void RecordCombatXpFromCommit(
            CustomOrderData? data,
            MapEventParty? mapEventParty,
            IReadOnlyDictionary<string, SettlementChapterData> chapters)
        {
            if (data == null || mapEventParty?.Party == null || Campaign.Current == null) return;
            // Allineato ai guard nativi di MapEventParty.CommitXpGain: evita NRE su _roster == null,
            // party non-mobile (che non azzerano _roster XP) e chiamate a PartyTrainingModel senza MapEvent.
            if (mapEventParty.Party.MobileParty == null || mapEventParty.Troops == null || mapEventParty.Party.MapEvent == null) return;
            if (!IsEligibleCkoXpParty(mapEventParty.Party, chapters)) return;

            CharacterObject? squire = MBObjectManager.Instance?.GetObject<CharacterObject>(CustomOrderConstants.SquireTroopId);
            CharacterObject? knight = MBObjectManager.Instance?.GetObject<CharacterObject>(CustomOrderConstants.KnightTroopId);
            if (squire == null && knight == null) return;

            int combatXpSum = 0;
            foreach (FlattenedTroopRosterElement element in mapEventParty.Troops)
            {
                if (element.IsKilled || element.XpGained <= 0) continue;
                CharacterObject troop = element.Troop;
                if (troop != squire && troop != knight) continue;

                int xp = TaleWorlds.Library.MathF.Round(
                    Campaign.Current.Models.PartyTrainingModel.CalculateXpGainFromBattles(element, mapEventParty.Party).ResultNumber);
                if (xp > 0) combatXpSum += xp;
            }

            if (combatXpSum <= 0) return;

            int poolGain = Math.Max(1, (int)Math.Round(combatXpSum / CombatXpPerPoolXp));
            data.DoctrineXp += poolGain;

            MapEvent mapEvent = mapEventParty.Party.MapEvent;
            StrongBox<int> acc = PendingBattlePoolXp.GetOrCreateValue(mapEvent);
            acc.Value += poolGain;
        }

        public static void FlushBattlePoolXpSummary(CustomOrderData? data, MapEvent? mapEvent)
        {
            if (data == null || mapEvent == null) return;
            if (!PendingBattlePoolXp.TryGetValue(mapEvent, out StrongBox<int>? acc)) return;
            PendingBattlePoolXp.Remove(mapEvent);
            int gained = acc.Value;
            if (gained <= 0) return;

            if (mapEvent.IsPlayerMapEvent || gained >= 5)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S("bko_cko_pool_xp_gained", "{ORDER} gained {XP} Pool XP from battle (total {TOTAL}).",
                        ("ORDER", data.OrderName), ("XP", gained), ("TOTAL", data.DoctrineXp)),
                    InfoColor));
            }

            CampaignDiagnosticsLogger.Log("cko_pool_xp_gained", new
            {
                event_type = mapEvent.EventType.ToString(),
                is_player_event = mapEvent.IsPlayerMapEvent,
                gained,
                total = data.DoctrineXp
            });
        }

        // ── One-shot migration for legacy M3.1 companion sessions ──────

        public static void MigrateLegacyActiveTraining(CustomOrderData? data)
        {
            if (data?.ActiveTraining == null) return;
            var session = data.ActiveTraining;
            data.ActiveTraining = null;

            Hero? hero = session.InstructorHero;
            if (!session.IsHiredPreceptor && hero != null && hero.IsAlive && hero.Clan == Clan.PlayerClan &&
                hero.PartyBelongedTo == null && hero.GovernorOf == null && !hero.IsPrisoner && MobileParty.MainParty != null)
            {
                TeleportHeroAction.ApplyDelayedTeleportToParty(hero, MobileParty.MainParty);
            }
        }
    }
}
