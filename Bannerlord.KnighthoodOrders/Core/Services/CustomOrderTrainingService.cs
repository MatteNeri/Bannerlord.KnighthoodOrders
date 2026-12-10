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
        public const int MaxTrainableSkill = 400;
        public const int SquireBaseLevel = 16;
        public const int KnightBaseLevel = 21;
        public const int SquireMaxTier = 7;
        public const int KnightMaxTier = 8;
        public const double QuadraticXpCoeff = 0.60;
        public const double RespecRefundRate = 0.80;
        public const int CombatXpPerPoolXp = 25;

        private sealed class BattlePoolXpSummary
        {
            public int SquirePoolXp;
            public int KnightPoolXp;
        }

        private static readonly Color InfoColor = Color.FromUint(0xFF88CCFF);
        private static ConditionalWeakTable<MapEvent, BattlePoolXpSummary> PendingBattlePoolXp = new();

        public static void ResetTransientState()
        {
            PendingBattlePoolXp = new ConditionalWeakTable<MapEvent, BattlePoolXpSummary>();
        }

        public static int GetPoolXp(CustomOrderData? data, CustomOrderTroopRole role)
            => data == null ? 0 : GetProfile(data, role).PoolXp;

        // ── Skill helpers ─────────────────────────────────────────────

        public static int GetBaseSkillFloor(CustomOrderTroopRole role)
            => role == CustomOrderTroopRole.Knight ? KnightBaseSkill : SquireBaseSkill;

        public static int GetMaxTroopTier(CustomOrderTroopRole role)
            => role == CustomOrderTroopRole.Knight ? KnightMaxTier : SquireMaxTier;

        public static int GetSkillCapForTier(int tier)
        {
            return tier switch
            {
                <= 3 => 100,
                4 => 150,
                5 => 200,
                6 => 260,
                7 => 320,
                _ => MaxTrainableSkill
            };
        }

        public static int GetSpentPointsBudgetForTier(int tier)
        {
            return tier switch
            {
                <= 3 => 120,
                4 => 240,
                5 => 390,
                6 => 570,
                7 => 750,
                _ => 1020
            };
        }

        public static int GetSkillCapForProfile(CustomOrderTroopProfile? profile, CustomOrderTroopRole role)
        {
            int tier = CustomOrderRuntimeService.GetTroopTierForLevel(profile?.Level ?? (role == CustomOrderTroopRole.Knight ? KnightBaseLevel : SquireBaseLevel));
            int maxRoleTier = GetMaxTroopTier(role);
            int clampedTier = Math.Min(tier, maxRoleTier);
            return Math.Min(MaxTrainableSkill, GetSkillCapForTier(clampedTier));
        }

        public static int GetSpentPointsBudgetForProfile(CustomOrderTroopProfile? profile, CustomOrderTroopRole role)
        {
            int tier = CustomOrderRuntimeService.GetTroopTierForLevel(profile?.Level ?? (role == CustomOrderTroopRole.Knight ? KnightBaseLevel : SquireBaseLevel));
            int maxRoleTier = GetMaxTroopTier(role);
            return GetSpentPointsBudgetForTier(Math.Min(tier, maxRoleTier));
        }

        public static int GetMaxPossibleSkillForRole(CustomOrderTroopRole role)
            => GetSkillCapForTier(GetMaxTroopTier(role));

        public static int GetMaxPossibleBudgetForRole(CustomOrderTroopRole role)
            => GetSpentPointsBudgetForTier(GetMaxTroopTier(role));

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

        public static int GetSpentSkillPoints(CustomOrderTroopProfile profile, CustomOrderTroopRole role)
        {
            int floor = GetBaseSkillFloor(role);
            int spent = 0;
            foreach (string id in TrainableSkillIds)
            {
                spent += Math.Max(0, GetSkillValue(profile, id) - floor);
            }
            return spent;
        }

        private static CustomOrderTroopProfile GetProfile(CustomOrderData data, CustomOrderTroopRole role)
            => role == CustomOrderTroopRole.Knight ? data.KnightProfile : data.SquireProfile;

        // ── Pool XP & Respec (- / +) ───────────────────────────────────

        /// <summary>
        /// Costo di uno step (+5) in base ai punti totali già spesi sulla truppa (Modello 1).
        /// Ogni +5 costa uguale su tutte le 8 abilità, azzerando il padding economico su skill inutili.
        /// Calibrato su n_eff = spentPoints / 15 (equivalente alla curva k = 0.60 su 3 abilità).
        /// </summary>
        public static int GetXpCostForSpentPoints(CustomOrderTroopRole role, int spentPoints)
        {
            double nEff = Math.Max(0.0, spentPoints / 15.0);
            double roleMult = role == CustomOrderTroopRole.Knight ? 1.25 : 1.0;
            double raw = (40.0 + 4.0 * nEff + QuadraticXpCoeff * nEff * nEff) * roleMult;
            double clamped = Math.Min(1_000_000.0, raw);
            return Math.Max(40, (int)(Math.Round(clamped / 5.0) * 5.0));
        }

        public static int GetXpCostForNextStep(CustomOrderTroopProfile profile, CustomOrderTroopRole role, string skillId)
            => GetXpCostForSpentPoints(role, GetSpentSkillPoints(profile, role));

        public static int GetRespecRefundForPreviousStep(CustomOrderTroopProfile profile, CustomOrderTroopRole role, string skillId)
        {
            int curr = GetSkillValue(profile, skillId);
            int floor = GetBaseSkillFloor(role);
            if (curr - SkillStep < floor) return 0;
            int spent = GetSpentSkillPoints(profile, role);
            int prevSpent = Math.Max(0, spent - SkillStep);
            int prevCost = GetXpCostForSpentPoints(role, prevSpent);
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
            int tierSkillCap = GetSkillCapForProfile(profile, role);
            int maxRoleSkill = GetMaxPossibleSkillForRole(role);
            int spentPoints = GetSpentSkillPoints(profile, role);
            int tierBudget = GetSpentPointsBudgetForProfile(profile, role);
            int maxRoleBudget = GetMaxPossibleBudgetForRole(role);
            int currTier = CustomOrderRuntimeService.GetTroopTierForLevel(profile.Level);

            if (spentPoints + SkillStep > tierBudget)
            {
                if (tierBudget >= maxRoleBudget)
                {
                    feedback = BkoText.S("bko_cko_training_budget_max", "Maximum skill point budget reached ({MAX}/{MAX}).", ("MAX", maxRoleBudget));
                }
                else
                {
                    int nextBudget = GetSpentPointsBudgetForTier(currTier + 1);
                    feedback = BkoText.S("bko_cko_training_budget_tier_cap", "Tier {TIER} point budget full ({CURR}/{CAP}). Promote troop tier to unlock {NEXT_CAP}.",
                        ("TIER", currTier), ("CURR", spentPoints), ("CAP", tierBudget), ("NEXT_CAP", nextBudget));
                }
                return false;
            }

            if (oldSkill >= tierSkillCap)
            {
                if (tierSkillCap >= maxRoleSkill)
                {
                    feedback = BkoText.S("bko_cko_training_skill_max", "Skill already at maximum ({MAX}).", ("MAX", maxRoleSkill));
                }
                else
                {
                    int nextCap = GetSkillCapForTier(currTier + 1);
                    feedback = BkoText.S("bko_cko_training_skill_tier_cap", "Tier {TIER} skill cap reached ({CAP}). Promote troop tier to unlock up to {NEXT_CAP}.",
                        ("TIER", currTier), ("CAP", tierSkillCap), ("NEXT_CAP", nextCap));
                }
                return false;
            }

            int cost = GetXpCostForNextStep(profile, role, normalized);
            if (profile.PoolXp < cost)
            {
                feedback = BkoText.S("bko_cko_training_not_enough_xp", "Not enough Pool XP: {COST} required ({CURR} available).",
                    ("COST", cost), ("CURR", profile.PoolXp));
                return false;
            }

            int newSkill = Math.Min(tierSkillCap, oldSkill + SkillStep);
            profile.PoolXp -= cost;
            profile.Skills[normalized] = newSkill;
            CustomOrderRuntimeService.ApplyOrReset(data);

            string skillName = ResolveSkillObject(normalized)?.Name?.ToString() ?? normalized;
            feedback = BkoText.S("bko_cko_training_xp_spent", "{TROOP}: {SKILL} {OLD} → {NEW} (-{COST} Pool XP).",
                ("TROOP", profile.Name), ("SKILL", skillName), ("OLD", oldSkill), ("NEW", newSkill), ("COST", cost));

            CampaignDiagnosticsLogger.Log("cko_pool_xp_spent", new
            {
                role = role.ToString(),
                skill = normalized,
                cost,
                old_skill = oldSkill,
                new_skill = newSkill,
                xp_left = profile.PoolXp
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
            profile.PoolXp += refundXp;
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
                xp_total = profile.PoolXp
            });
            return true;
        }

        // ── Tier Promotion (Tier Point Budget + Squire < Knight hierarchy) ──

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
            out int reqSpentPoints,
            out int currentSpentPoints,
            out int xpCost,
            out string reason)
        {
            targetTier = 0;
            targetLevel = 0;
            reqSpentPoints = 0;
            currentSpentPoints = 0;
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
            currentSpentPoints = GetSpentSkillPoints(profile, role);
            if (currentTier >= maxTier)
            {
                targetTier = currentTier;
                targetLevel = profile.Level;
                reqSpentPoints = GetSpentPointsBudgetForTier(currentTier);
                reason = BkoText.S("bko_cko_promote_at_max", "Already at maximum troop tier (T{MAX_T}).", ("MAX_T", maxTier));
                return false;
            }

            targetTier = currentTier + 1;
            targetLevel = Math.Max(profile.Level + 5, 5 + targetTier * 5 - 4);
            reqSpentPoints = GetSpentPointsBudgetForTier(currentTier);
            xpCost = GetPromoteTierXpCost(targetTier);

            if (role == CustomOrderTroopRole.Squire)
            {
                int knightTier = CustomOrderRuntimeService.GetTroopTierForLevel(data.KnightProfile.Level);
                if (targetTier >= knightTier)
                {
                    int reqKnightTier = targetTier + 1;
                    reason = BkoText.S("bko_cko_promote_requires_knight_tier",
                        "Requires {KNIGHT} at Tier {REQ_KT} first (currently T{CURR_KT}).",
                        ("KNIGHT", data.KnightProfile.Name), ("REQ_KT", reqKnightTier), ("CURR_KT", knightTier));
                    return false;
                }
            }

            if (currentSpentPoints < reqSpentPoints)
            {
                reason = BkoText.S("bko_cko_promote_requires_budget", "Spend {REQ} skill points first ({CURR}/{REQ}).",
                    ("REQ", reqSpentPoints), ("CURR", currentSpentPoints));
                return false;
            }

            if (profile.PoolXp < xpCost)
            {
                reason = BkoText.S("bko_cko_promote_not_enough_xp", "Requires {COST} Pool XP ({CURR} available).",
                    ("COST", xpCost), ("CURR", profile.PoolXp));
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
            profile.PoolXp -= xpCost;
            profile.Level = targetLevel;
            CustomOrderRuntimeService.ApplyOrReset(data);

            feedback = BkoText.S("bko_cko_promote_success", "{TROOP} promoted to Tier {TIER} (Lv {LV}, -{COST} Pool XP)!",
                ("TROOP", profile.Name), ("TIER", targetTier), ("LV", targetLevel), ("COST", xpCost));

            CampaignDiagnosticsLogger.Log("cko_troop_tier_promoted", new
            {
                role = role.ToString(),
                old_level = oldLevel,
                new_level = targetLevel,
                new_tier = targetTier,
                cost = xpCost,
                xp_left = profile.PoolXp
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

        public static int AddCombatXpToProfile(CustomOrderTroopProfile? profile, int combatXp)
        {
            if (profile == null || combatXp <= 0) return 0;
            int total = profile.CombatXpRemainder + combatXp;
            int poolGain = total / CombatXpPerPoolXp;
            profile.CombatXpRemainder = total % CombatXpPerPoolXp;
            if (poolGain > 0) profile.PoolXp += poolGain;
            return poolGain;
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

            int squireCombatXp = 0;
            int knightCombatXp = 0;
            foreach (FlattenedTroopRosterElement element in mapEventParty.Troops)
            {
                if (element.IsKilled || element.XpGained <= 0) continue;
                CharacterObject troop = element.Troop;
                bool isSquire = troop == squire;
                bool isKnight = !isSquire && troop == knight;
                if (!isSquire && !isKnight) continue;

                int xp = TaleWorlds.Library.MathF.Round(
                    Campaign.Current.Models.PartyTrainingModel.CalculateXpGainFromBattles(element, mapEventParty.Party).ResultNumber);
                if (xp <= 0) continue;

                if (isSquire) squireCombatXp += xp;
                else knightCombatXp += xp;
            }

            if (squireCombatXp <= 0 && knightCombatXp <= 0) return;

            int squirePoolGain = AddCombatXpToProfile(data.SquireProfile, squireCombatXp);
            int knightPoolGain = AddCombatXpToProfile(data.KnightProfile, knightCombatXp);
            if (squirePoolGain <= 0 && knightPoolGain <= 0) return;

            MapEvent mapEvent = mapEventParty.Party.MapEvent;
            BattlePoolXpSummary summary = PendingBattlePoolXp.GetOrCreateValue(mapEvent);
            summary.SquirePoolXp += squirePoolGain;
            summary.KnightPoolXp += knightPoolGain;
        }

        public static void FlushBattlePoolXpSummary(CustomOrderData? data, MapEvent? mapEvent)
        {
            if (data == null || mapEvent == null) return;
            if (!PendingBattlePoolXp.TryGetValue(mapEvent, out BattlePoolXpSummary? summary)) return;
            PendingBattlePoolXp.Remove(mapEvent);

            int sqGained = summary.SquirePoolXp;
            int knGained = summary.KnightPoolXp;
            int totalGained = sqGained + knGained;
            if (totalGained <= 0) return;

            if (mapEvent.IsPlayerMapEvent || totalGained >= 5)
            {
                string msg;
                if (sqGained > 0 && knGained > 0)
                {
                    msg = BkoText.S("bko_cko_pool_xp_gained_both",
                        "{ORDER} gained Pool XP: {SQUIRE} +{SQ_XP} (total {SQ_TOTAL}), {KNIGHT} +{KN_XP} (total {KN_TOTAL}).",
                        ("ORDER", data.OrderName),
                        ("SQUIRE", data.SquireProfile.Name),
                        ("SQ_XP", sqGained),
                        ("SQ_TOTAL", data.SquireProfile.PoolXp),
                        ("KNIGHT", data.KnightProfile.Name),
                        ("KN_XP", knGained),
                        ("KN_TOTAL", data.KnightProfile.PoolXp));
                }
                else if (sqGained > 0)
                {
                    msg = BkoText.S("bko_cko_pool_xp_gained_role",
                        "{TROOP} gained +{XP} Pool XP from battle (total {TOTAL}).",
                        ("TROOP", data.SquireProfile.Name),
                        ("XP", sqGained),
                        ("TOTAL", data.SquireProfile.PoolXp));
                }
                else
                {
                    msg = BkoText.S("bko_cko_pool_xp_gained_role",
                        "{TROOP} gained +{XP} Pool XP from battle (total {TOTAL}).",
                        ("TROOP", data.KnightProfile.Name),
                        ("XP", knGained),
                        ("TOTAL", data.KnightProfile.PoolXp));
                }

                InformationManager.DisplayMessage(new InformationMessage(msg, InfoColor));
            }

            CampaignDiagnosticsLogger.Log("cko_pool_xp_gained", new
            {
                event_type = mapEvent.EventType.ToString(),
                is_player_event = mapEvent.IsPlayerMapEvent,
                squire_gained = sqGained,
                knight_gained = knGained,
                squire_total = data.SquireProfile.PoolXp,
                knight_total = data.KnightProfile.PoolXp
            });
        }

        // ── One-shot migration for legacy M3.1 sessions & shared XP ───

        public static void MigrateLegacyActiveTraining(CustomOrderData? data)
        {
            if (data == null) return;

            if (data.DoctrineXp > 0)
            {
                int sqShare = data.DoctrineXp / 2;
                int knShare = data.DoctrineXp - sqShare;
                data.SquireProfile.PoolXp += sqShare;
                data.KnightProfile.PoolXp += knShare;
                data.DoctrineXp = 0;
            }

            if (data.ActiveTraining == null) return;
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
