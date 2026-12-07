using System;
using System.Collections.Generic;
using System.Linq;
using Bannerlord.KnighthoodOrders.Core.Data;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    /// <summary>
    /// Progressione delle truppe CKO: Doctrine XP (curva esponenziale non limitata), XP da battaglia,
    /// sessioni di addestramento con compagno distaccato o Precettore assoldato.
    /// Ogni +20 punti abilità totali = +1 Livello; +5 Livelli = +1 Tier truppa.
    /// </summary>
    public static class CustomOrderTrainingService
    {
        public static readonly string[] TrainableSkillIds =
        {
            "OneHanded", "TwoHanded", "Polearm", "Bow", "Crossbow", "Throwing", "Riding", "Athletics"
        };

        public const int SkillStep = 5;
        public const int SkillPointsPerLevel = 20;
        public const int TrainingCycleDays = 5;
        public const int SquireBaseLevel = 16;
        public const int SquireBaseSkillSum = 530;
        public const int KnightBaseLevel = 21;
        public const int KnightBaseSkillSum = 760;
        public const int SquirePreceptorSkillCap = 160;
        public const int KnightPreceptorSkillCap = 200;

        private static readonly Color InfoColor = Color.FromUint(0xFF88CCFF);
        private static readonly Color SuccessColor = Color.FromUint(0xFF33CC33);
        private static readonly Color WarningColor = Color.FromUint(0xFFFF8844);

        // ── Skill helpers ─────────────────────────────────────────────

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

        private static int ComputeLevelFromSkills(CustomOrderTroopProfile profile, CustomOrderTroopRole role)
        {
            int baseLevel = role == CustomOrderTroopRole.Knight ? KnightBaseLevel : SquireBaseLevel;
            int baseSum = role == CustomOrderTroopRole.Knight ? KnightBaseSkillSum : SquireBaseSkillSum;
            return baseLevel + Math.Max(0, GetTotalTrainableSkills(profile) - baseSum) / SkillPointsPerLevel;
        }

        public static int RecalculateTroopLevel(CustomOrderTroopProfile profile, CustomOrderTroopRole role)
        {
            if (profile == null) return 0;
            int computed = ComputeLevelFromSkills(profile, role);
            // Non retrocede mai salvataggi M2 con livelli superiori.
            profile.Level = Math.Max(profile.Level, computed);
            return profile.Level;
        }

        public static int GetSkillPointsUntilNextLevel(CustomOrderTroopProfile profile, CustomOrderTroopRole role)
        {
            if (profile == null) return 0;
            int baseLevel = role == CustomOrderTroopRole.Knight ? KnightBaseLevel : SquireBaseLevel;
            int baseSum = role == CustomOrderTroopRole.Knight ? KnightBaseSkillSum : SquireBaseSkillSum;
            int targetLevel = profile.Level + 1;
            int requiredSum = baseSum + Math.Max(0, targetLevel - baseLevel) * SkillPointsPerLevel;
            return Math.Max(0, requiredSum - GetTotalTrainableSkills(profile));
        }

        private static CustomOrderTroopProfile GetProfile(CustomOrderData data, CustomOrderTroopRole role)
            => role == CustomOrderTroopRole.Knight ? data.KnightProfile : data.SquireProfile;

        private static void ApplySkillGain(CustomOrderData data, CustomOrderTroopRole role, string skillId, int gain)
        {
            var profile = GetProfile(data, role);
            profile.Skills[skillId] = GetSkillValue(profile, skillId) + gain;
            RecalculateTroopLevel(profile, role);
            CustomOrderRuntimeService.ApplyOrReset(data);
        }

        // ── Doctrine XP ───────────────────────────────────────────────

        public static int GetDoctrineXpCostForNextStep(CustomOrderTroopProfile profile, CustomOrderTroopRole role, string skillId)
        {
            int currentSkill = GetSkillValue(profile, skillId);
            double stepsAbove60 = Math.Max(0.0, (currentSkill - 60) / 5.0);
            double roleMult = role == CustomOrderTroopRole.Knight ? 1.25 : 1.0;
            double raw = 40.0 * Math.Pow(1.13, stepsAbove60) * roleMult;
            return Math.Max(40, (int)Math.Min(1_000_000.0, Math.Round(raw)));
        }

        public static bool TryTrainSkillWithDoctrineXp(CustomOrderData? data, CustomOrderTroopRole role, string skillId, out string feedback)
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
            int cost = GetDoctrineXpCostForNextStep(profile, role, normalized);
            if (data.DoctrineXp < cost)
            {
                feedback = BkoText.S("bko_cko_training_not_enough_xp", "Not enough Doctrine XP: {COST} required ({CURR} available).",
                    ("COST", cost), ("CURR", data.DoctrineXp));
                return false;
            }

            int oldLevel = profile.Level;
            int oldTier = CustomOrderRuntimeService.GetTroopTierForLevel(oldLevel);
            int oldSkill = GetSkillValue(profile, normalized);

            data.DoctrineXp -= cost;
            ApplySkillGain(data, role, normalized, SkillStep);

            int newLevel = profile.Level;
            int newTier = CustomOrderRuntimeService.GetTroopTierForLevel(newLevel);
            int newSkill = GetSkillValue(profile, normalized);
            SkillObject? skillObj = ResolveSkillObject(normalized);
            string skillName = skillObj?.Name?.ToString() ?? normalized;

            feedback = BkoText.S("bko_cko_training_xp_spent", "{TROOP}: {SKILL} {OLD} → {NEW} (−{COST} Doctrine XP).",
                ("TROOP", profile.Name), ("SKILL", skillName), ("OLD", oldSkill), ("NEW", newSkill), ("COST", cost));

            if (newTier > oldTier)
            {
                feedback += " " + BkoText.S("bko_cko_training_tier_up", "Promoted to Tier {TIER} (Lv {LV})!", ("TIER", newTier), ("LV", newLevel));
            }
            else if (newLevel > oldLevel)
            {
                feedback += " " + BkoText.S("bko_cko_training_level_up", "Reached Lv {LV}.", ("LV", newLevel));
            }

            // Riconcilia subito l'eventuale sessione istruttore attiva se questa skill ha raggiunto il limite/maestria.
            var active = data.ActiveTraining;
            if (active != null && active.TargetRole == role &&
                string.Equals(active.FocusSkillId, normalized, StringComparison.OrdinalIgnoreCase))
            {
                if (!active.IsHiredPreceptor && active.InstructorHero != null && skillObj != null &&
                    newSkill >= active.InstructorHero.GetSkillValue(skillObj))
                {
                    Hero instructor = active.InstructorHero;
                    StopTrainingSession(data, null, returnCompanionToPlayer: true, out _);
                    feedback += " " + BkoText.S("bko_cko_training_completed_mastery", "{TROOP} has learned all {HERO} can teach in {SKILL}.",
                        ("TROOP", profile.Name), ("HERO", instructor.Name), ("SKILL", skillName));
                }
                else if (active.IsHiredPreceptor && newSkill >= GetPreceptorSkillCap(role))
                {
                    int cap = GetPreceptorSkillCap(role);
                    StopTrainingSession(data, null, returnCompanionToPlayer: false, out _);
                    feedback += " " + BkoText.S("bko_cko_training_preceptor_cap", "The hired Preceptor cannot train {SKILL} beyond {CAP}.",
                        ("SKILL", skillName), ("CAP", cap));
                }
            }

            CampaignDiagnosticsLogger.Log("cko_doctrine_xp_spent", new
            {
                role = role.ToString(),
                skill = normalized,
                cost,
                old_skill = oldSkill,
                new_skill = GetSkillValue(profile, normalized),
                old_level = oldLevel,
                new_level = newLevel,
                xp_left = data.DoctrineXp
            });
            return true;
        }

        // ── Battle Doctrine XP ────────────────────────────────────────

        private static HashSet<string> GetCkoPatrolPartyIds(IReadOnlyDictionary<string, SettlementChapterData> chapters)
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (chapters == null) return ids;
            foreach (var ch in chapters.Values)
            {
                if (ch == null || string.IsNullOrEmpty(ch.ActivePatrolPartyId)) continue;
                if (!string.Equals(ch.OrderId, CustomOrderConstants.OrderId, StringComparison.OrdinalIgnoreCase)) continue;
                ids.Add(ch.ActivePatrolPartyId!);
            }
            return ids;
        }

        private static bool IsPlayerClanParty(PartyBase? party, HashSet<string> ckoPatrolIds)
        {
            if (party == null || Clan.PlayerClan == null) return false;
            if (party == PartyBase.MainParty) return true;
            MobileParty? mobile = party.MobileParty;
            if (mobile != null)
            {
                if (ckoPatrolIds.Contains(mobile.StringId)) return true;
                if (mobile.ActualClan == Clan.PlayerClan) return true;
            }
            if (party.Settlement != null && party.Settlement.OwnerClan == Clan.PlayerClan) return true;
            return party.Owner?.Clan == Clan.PlayerClan;
        }

        public static int AwardDoctrineXpFromBattle(CustomOrderData? data, MapEvent? mapEvent, IReadOnlyDictionary<string, SettlementChapterData> chapters)
        {
            if (data == null || mapEvent == null || !mapEvent.HasWinner) return 0;

            CharacterObject? squire = MBObjectManager.Instance?.GetObject<CharacterObject>(CustomOrderConstants.SquireTroopId);
            CharacterObject? knight = MBObjectManager.Instance?.GetObject<CharacterObject>(CustomOrderConstants.KnightTroopId);
            if (squire == null && knight == null) return 0;

            HashSet<string> patrolIds = GetCkoPatrolPartyIds(chapters);
            MapEventSide? playerSide = null;
            int ckoTroops = 0;

            foreach (MapEventSide? side in new[] { mapEvent.AttackerSide, mapEvent.DefenderSide })
            {
                if (side == null) continue;
                int sideCount = 0;
                bool sideHasPlayerClan = false;
                foreach (MapEventParty mp in side.Parties)
                {
                    if (mp?.Party == null || !IsPlayerClanParty(mp.Party, patrolIds)) continue;
                    sideHasPlayerClan = true;
                    // I feriti restano in MemberRoster; solo i morti finiscono in DiedInBattle.
                    if (squire != null)
                        sideCount += (mp.Party.MemberRoster?.GetTroopCount(squire) ?? 0) + (mp.DiedInBattle?.GetTroopCount(squire) ?? 0);
                    if (knight != null)
                        sideCount += (mp.Party.MemberRoster?.GetTroopCount(knight) ?? 0) + (mp.DiedInBattle?.GetTroopCount(knight) ?? 0);
                }

                if (sideHasPlayerClan && sideCount > ckoTroops)
                {
                    playerSide = side;
                    ckoTroops = sideCount;
                }
            }

            if (playerSide == null || ckoTroops <= 0) return 0;

            int enemyCasualties = playerSide.OtherSide?.TroopCasualties ?? 0;
            if (enemyCasualties <= 0) return 0;

            bool won = mapEvent.WinningSide == playerSide.MissionSide;
            double baseXp = 8.0 + Math.Min(60.0, ckoTroops * 2.0) + Math.Min(80.0, enemyCasualties * 0.5);
            int gained = Math.Max(5, Math.Min(150, (int)Math.Round(baseXp * (won ? 1.25 : 0.5))));
            data.DoctrineXp += gained;

            if (mapEvent.IsPlayerMapEvent || gained >= 15)
            {
                InformationManager.DisplayMessage(new InformationMessage(
                    BkoText.S("bko_cko_doctrine_xp_gained", "{ORDER} gained {XP} Doctrine XP from battle (total {TOTAL}).",
                        ("ORDER", data.OrderName), ("XP", gained), ("TOTAL", data.DoctrineXp)),
                    InfoColor));
            }

            CampaignDiagnosticsLogger.Log("cko_doctrine_xp_gained", new
            {
                event_type = mapEvent.EventType.ToString(),
                cko_troops = ckoTroops,
                enemy_casualties = enemyCasualties,
                won,
                gained,
                total = data.DoctrineXp
            });
            return gained;
        }

        // ── Training sessions ─────────────────────────────────────────

        private static bool IsActiveCkoChapter(SettlementChapterData? ch)
            => ch != null && ch.ChapterTier >= 1 &&
               string.Equals(ch.OrderId, CustomOrderConstants.OrderId, StringComparison.OrdinalIgnoreCase);

        public static Settlement? ResolveActiveCkoChapterSettlement(CustomOrderData? data, IReadOnlyDictionary<string, SettlementChapterData> chapters)
        {
            if (chapters == null) return null;

            if (data != null && !string.IsNullOrEmpty(data.HomeSettlementId) &&
                chapters.TryGetValue(data.HomeSettlementId, out var home) && IsActiveCkoChapter(home))
            {
                Settlement? homeSettlement = Settlement.Find(data.HomeSettlementId);
                if (homeSettlement != null) return homeSettlement;
            }

            foreach (var kv in chapters)
            {
                if (!IsActiveCkoChapter(kv.Value)) continue;
                Settlement? s = Settlement.Find(kv.Key);
                if (s != null) return s;
            }
            return null;
        }

        public static bool CanAssignCompanionAsInstructor(Hero? hero, CustomOrderData? data, CustomOrderTroopRole role, string skillId, out string reason)
        {
            reason = string.Empty;
            if (data == null)
            {
                reason = BkoText.S("bko_cko_no_custom_order", "No custom order founded.");
                return false;
            }

            if (hero == null || !hero.IsAlive || !hero.IsActive || hero.Clan != Clan.PlayerClan || hero == Hero.MainHero ||
                hero.IsChild || hero.IsPrisoner || hero.IsPartyLeader || hero.GovernorOf != null)
            {
                reason = BkoText.S("bko_cko_training_hero_unavailable", "This companion is not available to train troops.");
                return false;
            }

            if (hero.PartyBelongedTo != null && hero.PartyBelongedTo != MobileParty.MainParty)
            {
                reason = BkoText.S("bko_cko_training_hero_unavailable", "This companion is not available to train troops.");
                return false;
            }

            if (Campaign.Current?.IssueManager?.IssueSolvingCompanionList?.Contains(hero) == true ||
                Campaign.Current?.GetCampaignBehavior<IAlleyCampaignBehavior>()?.IsHeroAlleyLeaderOfAnyPlayerAlley(hero) == true)
            {
                reason = BkoText.S("bko_cko_training_hero_busy", "This companion is busy with another assignment.");
                return false;
            }

            string? normalized = NormalizeTrainableSkillId(skillId);
            SkillObject? skillObj = normalized != null ? ResolveSkillObject(normalized) : null;
            if (normalized == null || skillObj == null)
            {
                reason = BkoText.S("bko_cko_training_unknown_skill", "Unknown or non-trainable skill: {SKILL}.", ("SKILL", skillId ?? string.Empty));
                return false;
            }

            int troopSkill = GetSkillValue(GetProfile(data, role), normalized);
            int heroSkill = hero.GetSkillValue(skillObj);
            if (heroSkill <= troopSkill)
            {
                reason = BkoText.S("bko_cko_training_hero_too_weak", "{HERO} must exceed the troop's {SKILL} ({HERO_SKILL} vs {TROOP_SKILL}).",
                    ("HERO", hero.Name), ("SKILL", skillObj.Name), ("HERO_SKILL", heroSkill), ("TROOP_SKILL", troopSkill));
                return false;
            }

            return true;
        }

        public static List<Hero> GetEligibleInstructorCompanions(CustomOrderData data, CustomOrderTroopRole role, string skillId)
        {
            var result = new List<Hero>();
            if (data == null || Clan.PlayerClan == null) return result;
            foreach (Hero hero in Clan.PlayerClan.Heroes)
            {
                if (hero == Hero.MainHero) continue;
                if (CanAssignCompanionAsInstructor(hero, data, role, skillId, out _)) result.Add(hero);
            }
            return result;
        }

        public static int CalculatePreceptorCycleCost(CustomOrderTroopProfile profile, CustomOrderTroopRole role, string skillId)
        {
            int currentSkill = GetSkillValue(profile, skillId);
            double stepsAbove60 = Math.Max(0.0, (currentSkill - 60) / 10.0);
            double roleMult = role == CustomOrderTroopRole.Knight ? 1.35 : 1.0;
            return Math.Max(1000, (int)Math.Round(1500.0 * Math.Pow(1.18, stepsAbove60) * roleMult));
        }

        public static int GetPreceptorSkillCap(CustomOrderTroopRole role)
            => role == CustomOrderTroopRole.Knight ? KnightPreceptorSkillCap : SquirePreceptorSkillCap;

        public static bool StartCompanionTrainingSession(
            CustomOrderData? data,
            IReadOnlyDictionary<string, SettlementChapterData> chapters,
            Hero companion,
            CustomOrderTroopRole role,
            string skillId,
            out string feedback)
        {
            if (data == null)
            {
                feedback = BkoText.S("bko_cko_no_custom_order", "No custom order founded.");
                return false;
            }

            Settlement? chapterSettlement = ResolveActiveCkoChapterSettlement(data, chapters);
            if (chapterSettlement == null)
            {
                feedback = BkoText.S("bko_cko_training_no_chapter", "Training requires an active chapter of your order.");
                return false;
            }

            string? normalized = NormalizeTrainableSkillId(skillId);
            if (normalized == null)
            {
                feedback = BkoText.S("bko_cko_training_unknown_skill", "Unknown or non-trainable skill: {SKILL}.", ("SKILL", skillId ?? string.Empty));
                return false;
            }

            if (!CanAssignCompanionAsInstructor(companion, data, role, normalized, out string reason))
            {
                feedback = reason;
                return false;
            }

            if (data.ActiveTraining != null)
            {
                bool sameInstructor = !data.ActiveTraining.IsHiredPreceptor && data.ActiveTraining.InstructorHero == companion;
                StopTrainingSession(data, chapters, returnCompanionToPlayer: !sameInstructor, out _);
            }

            TeleportHeroAction.ApplyImmediateTeleportToSettlement(companion, chapterSettlement);

            data.ActiveTraining = new CustomOrderTrainingSession
            {
                InstructorHero = companion,
                TargetRole = role,
                FocusSkillId = normalized,
                StartedAt = CampaignTime.Now,
                NextCycleTime = CampaignTime.DaysFromNow(TrainingCycleDays),
                IsHiredPreceptor = false
            };

            var profile = GetProfile(data, role);
            feedback = BkoText.S("bko_cko_training_started_companion", "{HERO} is now training {TROOP} in {SKILL} at {SETTLEMENT}.",
                ("HERO", companion.Name), ("TROOP", profile.Name), ("SKILL", ResolveSkillObject(normalized)?.Name?.ToString() ?? normalized),
                ("SETTLEMENT", chapterSettlement.Name));

            CampaignDiagnosticsLogger.Log("cko_training_started", new
            {
                mode = "companion",
                hero = companion.StringId,
                role = role.ToString(),
                skill = normalized,
                settlement = chapterSettlement.StringId
            });
            return true;
        }

        public static bool StartHiredPreceptorTrainingSession(
            CustomOrderData? data,
            IReadOnlyDictionary<string, SettlementChapterData> chapters,
            CustomOrderTroopRole role,
            string skillId,
            out string feedback)
        {
            if (data == null)
            {
                feedback = BkoText.S("bko_cko_no_custom_order", "No custom order founded.");
                return false;
            }

            if (ResolveActiveCkoChapterSettlement(data, chapters) == null)
            {
                feedback = BkoText.S("bko_cko_training_no_chapter", "Training requires an active chapter of your order.");
                return false;
            }

            string? normalized = NormalizeTrainableSkillId(skillId);
            if (normalized == null)
            {
                feedback = BkoText.S("bko_cko_training_unknown_skill", "Unknown or non-trainable skill: {SKILL}.", ("SKILL", skillId ?? string.Empty));
                return false;
            }

            var profile = GetProfile(data, role);
            int currentSkill = GetSkillValue(profile, normalized);
            int cap = GetPreceptorSkillCap(role);
            if (currentSkill >= cap)
            {
                feedback = BkoText.S("bko_cko_training_preceptor_cap", "The hired Preceptor cannot train {SKILL} beyond {CAP}.",
                    ("SKILL", ResolveSkillObject(normalized)?.Name?.ToString() ?? normalized), ("CAP", cap));
                return false;
            }

            int cost = CalculatePreceptorCycleCost(profile, role, normalized);
            if ((Hero.MainHero?.Gold ?? 0) < cost)
            {
                feedback = BkoText.S("bko_cko_training_preceptor_no_gold", "Not enough gold to pay the Preceptor ({COST}g).", ("COST", cost));
                return false;
            }

            if (data.ActiveTraining != null)
            {
                StopTrainingSession(data, chapters, returnCompanionToPlayer: true, out _);
            }

            GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, cost);

            data.ActiveTraining = new CustomOrderTrainingSession
            {
                InstructorHero = null,
                TargetRole = role,
                FocusSkillId = normalized,
                StartedAt = CampaignTime.Now,
                NextCycleTime = CampaignTime.DaysFromNow(TrainingCycleDays),
                IsHiredPreceptor = true
            };

            feedback = BkoText.S("bko_cko_training_started_preceptor", "A hired Preceptor is training {TROOP} in {SKILL} ({COST}g every {DAYS} days, cap {CAP}).",
                ("TROOP", profile.Name), ("SKILL", ResolveSkillObject(normalized)?.Name?.ToString() ?? normalized),
                ("COST", cost), ("DAYS", TrainingCycleDays), ("CAP", cap));

            CampaignDiagnosticsLogger.Log("cko_training_started", new
            {
                mode = "preceptor",
                role = role.ToString(),
                skill = normalized,
                cost
            });
            return true;
        }

        public static bool StopTrainingSession(
            CustomOrderData? data,
            IReadOnlyDictionary<string, SettlementChapterData>? chapters,
            bool returnCompanionToPlayer,
            out string feedback)
        {
            feedback = string.Empty;
            if (data?.ActiveTraining == null)
            {
                feedback = BkoText.S("bko_cko_training_none", "No active training session.");
                return false;
            }

            CustomOrderTrainingSession session = data.ActiveTraining;
            data.ActiveTraining = null;

            if (returnCompanionToPlayer && !session.IsHiredPreceptor && session.InstructorHero != null)
            {
                TryReturnInstructorToPlayerParty(session.InstructorHero);
            }

            feedback = BkoText.S("bko_cko_training_stopped", "Training session ended.");
            CampaignDiagnosticsLogger.Log("cko_training_stopped", new
            {
                mode = session.IsHiredPreceptor ? "preceptor" : "companion",
                hero = session.InstructorHero?.StringId ?? string.Empty,
                role = session.TargetRole.ToString(),
                skill = session.FocusSkillId
            });
            return true;
        }

        private static void TryReturnInstructorToPlayerParty(Hero hero)
        {
            if (hero == null || !hero.IsAlive || hero.Clan != Clan.PlayerClan || hero.PartyBelongedTo != null ||
                hero.GovernorOf != null || hero.IsPrisoner || MobileParty.MainParty == null)
            {
                return;
            }

            if (Settlement.CurrentSettlement != null && Settlement.CurrentSettlement == hero.CurrentSettlement)
            {
                TeleportHeroAction.ApplyImmediateTeleportToParty(hero, MobileParty.MainParty);
            }
            else
            {
                TeleportHeroAction.ApplyDelayedTeleportToParty(hero, MobileParty.MainParty);
            }
        }

        private static void Notify(string text, Color color)
        {
            InformationManager.DisplayMessage(new InformationMessage(text, color));
        }

        public static void ProcessDailyTraining(CustomOrderData? data, IReadOnlyDictionary<string, SettlementChapterData> chapters)
        {
            if (data?.ActiveTraining == null) return;
            CustomOrderTrainingSession session = data.ActiveTraining;

            Settlement? activeChapter = ResolveActiveCkoChapterSettlement(data, chapters);
            if (activeChapter == null)
            {
                StopTrainingSession(data, chapters, returnCompanionToPlayer: true, out _);
                Notify(BkoText.S("bko_cko_training_stopped_no_chapter", "Training stopped: your order no longer holds an active chapter."), WarningColor);
                return;
            }

            Hero? instructor = session.InstructorHero;
            if (!session.IsHiredPreceptor)
            {
                if (instructor == null || !instructor.IsAlive || !instructor.IsActive || instructor.Clan != Clan.PlayerClan ||
                    instructor.IsPrisoner || instructor.GovernorOf != null || instructor.PartyBelongedTo != null || instructor.IsPartyLeader ||
                    Campaign.Current?.IssueManager?.IssueSolvingCompanionList?.Contains(instructor) == true ||
                    Campaign.Current?.GetCampaignBehavior<IAlleyCampaignBehavior>()?.IsHeroAlleyLeaderOfAnyPlayerAlley(instructor) == true)
                {
                    data.ActiveTraining = null;
                    Notify(BkoText.S("bko_cko_training_interrupted", "Training interrupted: the instructor is no longer available."), WarningColor);
                    CampaignDiagnosticsLogger.Log("cko_training_interrupted", new { hero = instructor?.StringId ?? string.Empty });
                    return;
                }

                if (instructor.CurrentSettlement == null ||
                    !chapters.TryGetValue(instructor.CurrentSettlement.StringId, out var instructorChapter) ||
                    !IsActiveCkoChapter(instructorChapter))
                {
                    TeleportHeroAction.ApplyImmediateTeleportToSettlement(instructor, activeChapter);
                }
            }

            if (!session.NextCycleTime.IsPast) return;

            string skillId = NormalizeTrainableSkillId(session.FocusSkillId) ?? string.Empty;
            SkillObject? skillObj = ResolveSkillObject(skillId);
            if (skillObj == null)
            {
                StopTrainingSession(data, chapters, returnCompanionToPlayer: true, out _);
                return;
            }

            var profile = GetProfile(data, session.TargetRole);
            int currentSkill = GetSkillValue(profile, skillId);
            string skillName = skillObj.Name?.ToString() ?? skillId;

            if (!session.IsHiredPreceptor)
            {
                int instructorSkill = instructor!.GetSkillValue(skillObj);
                int gap = instructorSkill - currentSkill;
                if (gap <= 0)
                {
                    StopTrainingSession(data, chapters, returnCompanionToPlayer: true, out _);
                    Notify(BkoText.S("bko_cko_training_completed_mastery", "{TROOP} has learned all {HERO} can teach in {SKILL}.",
                        ("TROOP", profile.Name), ("HERO", instructor.Name), ("SKILL", skillName)), SuccessColor);
                    return;
                }

                int gain = Math.Min(gap, MBMath.ClampInt((gap + 14) / 15, 2, 6));
                ApplySkillGain(data, session.TargetRole, skillId, gain);
                int newSkill = GetSkillValue(profile, skillId);

                if (newSkill >= instructorSkill)
                {
                    StopTrainingSession(data, chapters, returnCompanionToPlayer: true, out _);
                    Notify(BkoText.S("bko_cko_training_completed_mastery", "{TROOP} has learned all {HERO} can teach in {SKILL}.",
                        ("TROOP", profile.Name), ("HERO", instructor.Name), ("SKILL", skillName)), SuccessColor);
                    return;
                }

                session.NextCycleTime = CampaignTime.DaysFromNow(TrainingCycleDays);
                Notify(BkoText.S("bko_cko_training_cycle", "{TROOP}: {SKILL} {OLD} → {NEW} (Lv {LV}).",
                    ("TROOP", profile.Name), ("SKILL", skillName), ("OLD", currentSkill), ("NEW", newSkill), ("LV", profile.Level)), InfoColor);
                return;
            }

            int cap = GetPreceptorSkillCap(session.TargetRole);
            int capGap = cap - currentSkill;
            if (capGap <= 0)
            {
                StopTrainingSession(data, chapters, returnCompanionToPlayer: false, out _);
                Notify(BkoText.S("bko_cko_training_preceptor_cap", "The hired Preceptor cannot train {SKILL} beyond {CAP}.",
                    ("SKILL", skillName), ("CAP", cap)), WarningColor);
                return;
            }

            int preceptorGain = Math.Min(capGap, SkillStep);
            ApplySkillGain(data, session.TargetRole, skillId, preceptorGain);
            int afterSkill = GetSkillValue(profile, skillId);
            Notify(BkoText.S("bko_cko_training_cycle", "{TROOP}: {SKILL} {OLD} → {NEW} (Lv {LV}).",
                ("TROOP", profile.Name), ("SKILL", skillName), ("OLD", currentSkill), ("NEW", afterSkill), ("LV", profile.Level)), InfoColor);

            if (afterSkill >= cap)
            {
                StopTrainingSession(data, chapters, returnCompanionToPlayer: false, out _);
                Notify(BkoText.S("bko_cko_training_preceptor_cap", "The hired Preceptor cannot train {SKILL} beyond {CAP}.",
                    ("SKILL", skillName), ("CAP", cap)), WarningColor);
                return;
            }

            int nextCost = CalculatePreceptorCycleCost(profile, session.TargetRole, skillId);
            if (Hero.MainHero == null || Hero.MainHero.Gold < nextCost)
            {
                StopTrainingSession(data, chapters, returnCompanionToPlayer: false, out _);
                Notify(BkoText.S("bko_cko_training_preceptor_no_gold", "Not enough gold to pay the Preceptor ({COST}g).", ("COST", nextCost)), WarningColor);
                return;
            }

            GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, null, nextCost);
            session.NextCycleTime = CampaignTime.DaysFromNow(TrainingCycleDays);
        }

        public static void HandleHeroUnavailable(CustomOrderData? data, Hero? hero)
        {
            if (hero == null || data?.ActiveTraining == null) return;
            if (data.ActiveTraining.IsHiredPreceptor || data.ActiveTraining.InstructorHero != hero) return;

            data.ActiveTraining = null;
            Notify(BkoText.S("bko_cko_training_interrupted", "Training interrupted: the instructor is no longer available."), WarningColor);
            CampaignDiagnosticsLogger.Log("cko_training_interrupted", new { hero = hero.StringId });
        }

        public static string DescribeActiveTraining(CustomOrderData? data)
        {
            var s = data?.ActiveTraining;
            if (s == null) return "none";
            string instructor = s.IsHiredPreceptor ? "preceptor" : (s.InstructorHero?.StringId ?? "?");
            return $"{s.TargetRole}|{s.FocusSkillId}|{s.IsHiredPreceptor}|{instructor}|{s.NextCycleTime.RemainingDaysFromNow:F2}";
        }
    }
}
