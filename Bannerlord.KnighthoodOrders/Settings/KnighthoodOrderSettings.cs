using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using Bannerlord.KnighthoodOrders.Core.Services;

namespace Bannerlord.KnighthoodOrders.Settings
{
    public class KnighthoodOrderSettings : AttributeGlobalSettings<KnighthoodOrderSettings>
    {
        public override string Id => "Bannerlord.KnighthoodOrders";
        public override string DisplayName => "Knighthood Orders";
        public override string FolderName => "KnighthoodOrders";
        public override string FormatType => "json2";

        // Gruppo 1: Chapters & Fiefs
        [SettingPropertyFloatingInteger("{=mcm_found_gold_name}Founding Gold Cost Multiplier", 0.1f, 3.0f, "#0.0x", Order = 1, RequireRestart = false, HintText = "{=mcm_found_gold_hint}Multiplier for gold required to found or upgrade a chapter.")]
        [SettingPropertyGroup("{=mcm_group_chapters}Chapters & Fiefs")]
        public float FoundingGoldCostMultiplier { get; set; } = 1.0f;

        [SettingPropertyFloatingInteger("{=mcm_found_inf_name}Founding Influence Cost Multiplier", 0.0f, 3.0f, "#0.0x", Order = 2, RequireRestart = false, HintText = "{=mcm_found_inf_hint}Multiplier for influence required to found or upgrade a chapter.")]
        [SettingPropertyGroup("{=mcm_group_chapters}Chapters & Fiefs")]
        public float FoundingInfluenceCostMultiplier { get; set; } = 1.0f;

        [SettingPropertyInteger("{=mcm_t1_squire_wk}Tier 1 Squires Recruited per Week", 0, 20, Order = 1, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_garrison}Chapter Garrison Recruitment")]
        public int Tier1BulwarksPerWeek { get; set; } = 2;

        [SettingPropertyInteger("{=mcm_t2_squire_wk}Tier 2 Squires Recruited per Week", 0, 20, Order = 2, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_garrison}Chapter Garrison Recruitment")]
        public int Tier2BulwarksPerWeek { get; set; } = 2;

        [SettingPropertyInteger("{=mcm_t3_squire_wk}Tier 3 Squires Recruited per Week", 0, 20, Order = 3, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_garrison}Chapter Garrison Recruitment")]
        public int Tier3BulwarksPerWeek { get; set; } = 3;

        [SettingPropertyInteger("{=mcm_t1_squire_cap}Tier 1 Squire Garrison Cap", 0, 200, Order = 4, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_garrison}Chapter Garrison Recruitment")]
        public int Tier1BulwarkGarrisonCap { get; set; } = 15;

        [SettingPropertyInteger("{=mcm_t2_squire_cap}Tier 2 Squire Garrison Cap", 0, 200, Order = 5, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_garrison}Chapter Garrison Recruitment")]
        public int Tier2BulwarkGarrisonCap { get; set; } = 22;

        [SettingPropertyInteger("{=mcm_t3_squire_cap}Tier 3 Squire Garrison Cap", 0, 200, Order = 6, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_garrison}Chapter Garrison Recruitment")]
        public int Tier3BulwarkGarrisonCap { get; set; } = 30;

        [SettingPropertyInteger("{=mcm_t2_knight_wk}Tier 2 Knights Recruited per Week", 0, 20, Order = 7, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_garrison}Chapter Garrison Recruitment")]
        public int Tier2KnightsPerWeek { get; set; } = 1;

        [SettingPropertyInteger("{=mcm_t3_knight_wk}Tier 3 Knights Recruited per Week", 0, 20, Order = 8, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_garrison}Chapter Garrison Recruitment")]
        public int Tier3KnightsPerWeek { get; set; } = 2;

        [SettingPropertyInteger("{=mcm_t2_knight_cap}Tier 2 Knight Garrison Cap", 0, 200, Order = 9, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_garrison}Chapter Garrison Recruitment")]
        public int Tier2KnightGarrisonCap { get; set; } = 15;

        [SettingPropertyInteger("{=mcm_t3_knight_cap}Tier 3 Knight Garrison Cap", 0, 200, Order = 10, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_garrison}Chapter Garrison Recruitment")]
        public int Tier3KnightGarrisonCap { get; set; } = 20;

        [SettingPropertyInteger("{=mcm_patrol_squires}Patrol Squires", 0, 200, Order = 1, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_patrol_log}Chapter Patrol Logistics")]
        public int PatrolBulwarkCount { get; set; } = 30;

        [SettingPropertyInteger("{=mcm_patrol_knights}Patrol Knights", 0, 200, Order = 2, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_patrol_log}Chapter Patrol Logistics")]
        public int PatrolKnightCount { get; set; } = 15;

        [SettingPropertyInteger("{=mcm_patrol_ret_pct}Patrol Return Strength Threshold (%)", 1, 100, Order = 3, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_patrol_log}Chapter Patrol Logistics")]
        public int PatrolReturnStrengthPercent { get; set; } = 60;

        [SettingPropertyInteger("{=mcm_patrol_res_pct}Patrol Resume Strength Threshold (%)", 1, 100, Order = 4, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_patrol_log}Chapter Patrol Logistics")]
        public int PatrolResumeStrengthPercent { get; set; } = 80;

        [SettingPropertyInteger("{=mcm_patrol_rep_pct}Patrol Replacements per Day (% of nominal strength)", 0, 100, Order = 5, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_patrol_log}Chapter Patrol Logistics")]
        public int PatrolReplacementsPercentPerDay { get; set; } = 5;

        [SettingPropertyInteger("{=mcm_patrol_ref_days}Days before Reforming a Destroyed Patrol", 0, 365, Order = 6, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_patrol_log}Chapter Patrol Logistics")]
        public int PatrolReformationCooldownDays { get; set; } = 21;

        [SettingPropertyInteger("{=mcm_patrol_vis_days}Days between Routine Chapter Visits", 1, 60, Order = 7, RequireRestart = false)]
        [SettingPropertyGroup("{=mcm_group_patrol_log}Chapter Patrol Logistics")]
        public int PatrolChapterVisitIntervalDays { get; set; } = 7;

        // Gruppo 3: Campaign Map
        [SettingPropertyBool("{=mcm_patrols_name}Enable Chapter Patrols", Order = 1, RequireRestart = false, HintText = "{=mcm_patrols_hint}Allow Tier 3 chapters to spawn armed patrols around the fief.")]
        [SettingPropertyGroup("{=mcm_group_map}Campaign Map")]
        public bool EnableChapterPatrols { get; set; } = true;

        [SettingPropertyBool("{=mcm_roaming_name}Enable Roaming Orders", Order = 2, RequireRestart = false, HintText = "{=mcm_roaming_hint}Allow knighthood orders to deploy errant companies roaming Calradia.")]
        [SettingPropertyGroup("{=mcm_group_map}Campaign Map")]
        public bool EnableRoamingOrders { get; set; } = true;

        [SettingPropertyBool("{=mcm_rivalry_name}Inter-Order Hostility", Order = 3, RequireRestart = false, HintText = "{=mcm_rivalry_hint}Rival order parties will engage each other in combat when encountering on the map.")]
        [SettingPropertyGroup("{=mcm_group_map}Campaign Map")]
        public bool InterOrderHostility { get; set; } = true;

        // Gruppo 4: AI Chapters & Patron Lords
        [SettingPropertyInteger("{=mcm_ai_density_cap_name}AI Chapter Density Cap (%)", 0, 100, Order = 1, RequireRestart = false, HintText = "{=mcm_ai_density_cap_hint}Maximum percentage of towns and castles per kingdom that AI clans may occupy with chapters (0% disables new AI chapters).")]
        [SettingPropertyGroup("{=mcm_group_ai_patrons}AI Chapters & Patron Lords")]
        public int AiChapterDensityCapPercent { get; set; } = 25;

        [SettingPropertyBool("{=mcm_ai_upgrades_name}Enable AI Chapter Upgrades", Order = 2, RequireRestart = false, HintText = "{=mcm_ai_upgrades_hint}Allow AI settlements with stable chapters to queue and prioritize upgrades up to Tier 3.")]
        [SettingPropertyGroup("{=mcm_group_ai_patrons}AI Chapters & Patron Lords")]
        public bool EnableAiChapterUpgrades { get; set; } = true;

        [SettingPropertyBool("{=mcm_patron_recruit_name}Enable Patron Lord Recruitment", Order = 3, RequireRestart = false, HintText = "{=mcm_patron_recruit_hint}Allow AI lords of a chapter's owning clan to draw order troops from the chapter garrison.")]
        [SettingPropertyGroup("{=mcm_group_ai_patrons}AI Chapters & Patron Lords")]
        public bool EnablePatronLordRecruitment { get; set; } = true;

        [SettingPropertyInteger("{=mcm_patron_cap_name}Patron Clan Leader Order Cap (%)", 0, 30, Order = 4, RequireRestart = false, HintText = "{=mcm_patron_cap_hint}Maximum share of party size in order troops for patron clan leaders (other clan lords scale to 60% of this value).")]
        [SettingPropertyGroup("{=mcm_group_ai_patrons}AI Chapters & Patron Lords")]
        public int PatronClanLeaderOrderCapPercent { get; set; } = 10;

        [SettingPropertyInteger("{=mcm_garrison_reserve_name}Chapter Garrison Reserve (%)", 0, 100, Order = 5, RequireRestart = false, HintText = "{=mcm_garrison_reserve_hint}Percentage of the chapter garrison cap always kept on the walls and protected from AI lord recruitment.")]
        [SettingPropertyGroup("{=mcm_group_ai_patrons}AI Chapters & Patron Lords")]
        public int ChapterGarrisonReservePercent { get; set; } = 40;

        [SettingPropertyBool("{=mcm_debug_logging_name}Campaign and Order Diagnostics Logging", Order = 1, RequireRestart = false, HintText = "{=mcm_debug_logging_hint}Writes campaign, chapter, and order diagnostics to a JSONL file in your local application data folder.")]
        [SettingPropertyGroup("{=mcm_group_diagnostics}Diagnostics")]
        public bool EnableDebugLogging
        {
            get => _enableDebugLogging;
            set
            {
                _enableDebugLogging = value;
                CampaignDiagnosticsLogger.Configure(value);
            }
        }

        [SettingPropertyText("{=mcm_debug_log_path}Diagnostic Log Path", Order = 2, RequireRestart = false, HintText = "{=mcm_debug_log_path_hint}The path is populated while diagnostic logging is active.")]
        [SettingPropertyGroup("{=mcm_group_diagnostics}Diagnostics")]
        public string DiagnosticLogPath
        {
            get => CampaignDiagnosticsLogger.OutputPath;
            set { }
        }

        private bool _enableDebugLogging;
    }
}
