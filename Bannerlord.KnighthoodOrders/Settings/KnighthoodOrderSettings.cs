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

        // Gruppo 1: Troop Conversion
        [SettingPropertyFloatingInteger("{=mcm_gold_mult_name}Troop Gold Cost Multiplier", 0.1f, 3.0f, "#0.0x", Order = 1, RequireRestart = false, HintText = "{=mcm_gold_mult_hint}Global multiplier applied to troop conversion gold cost.")]
        [SettingPropertyGroup("{=mcm_group_conversion}Troop Conversion")]
        public float TroopGoldCostMultiplier { get; set; } = 1.0f;

        [SettingPropertyFloatingInteger("{=mcm_inf_mult_name}Troop Influence Cost Multiplier", 0.0f, 3.0f, "#0.0x", Order = 2, RequireRestart = false, HintText = "{=mcm_inf_mult_hint}Global multiplier applied to troop conversion influence cost.")]
        [SettingPropertyGroup("{=mcm_group_conversion}Troop Conversion")]
        public float TroopInfluenceCostMultiplier { get; set; } = 1.0f;

        [SettingPropertyFloatingInteger("{=mcm_days_mult_name}Training Days Multiplier", 0.1f, 3.0f, "#0.0x", Order = 3, RequireRestart = false, HintText = "{=mcm_days_mult_hint}Global multiplier applied to the days required to complete training.")]
        [SettingPropertyGroup("{=mcm_group_conversion}Troop Conversion")]
        public float TrainingDaysMultiplier { get; set; } = 1.0f;

        // Gruppo 2: Chapters & Fiefs
        [SettingPropertyFloatingInteger("{=mcm_found_gold_name}Founding Gold Cost Multiplier", 0.1f, 3.0f, "#0.0x", Order = 1, RequireRestart = false, HintText = "{=mcm_found_gold_hint}Multiplier for gold required to found or upgrade a chapter.")]
        [SettingPropertyGroup("{=mcm_group_chapters}Chapters & Fiefs")]
        public float FoundingGoldCostMultiplier { get; set; } = 1.0f;

        [SettingPropertyFloatingInteger("{=mcm_found_inf_name}Founding Influence Cost Multiplier", 0.0f, 3.0f, "#0.0x", Order = 2, RequireRestart = false, HintText = "{=mcm_found_inf_hint}Multiplier for influence required to found or upgrade a chapter.")]
        [SettingPropertyGroup("{=mcm_group_chapters}Chapters & Fiefs")]
        public float FoundingInfluenceCostMultiplier { get; set; } = 1.0f;

        [SettingPropertyFloatingInteger("{=mcm_effects_bonus_name}Settlement Bonus Multiplier", 0.0f, 3.0f, "#0.0x", Order = 3, RequireRestart = false, HintText = "{=mcm_effects_bonus_hint}Multiplier for positive chapter effects on fiefs (security, garrison XP).")]
        [SettingPropertyGroup("{=mcm_group_chapters}Chapters & Fiefs")]
        public float SettlementBonusMultiplier { get; set; } = 1.0f;

        [SettingPropertyFloatingInteger("{=mcm_effects_drain_name}Settlement Resource Drain Multiplier", 0.0f, 3.0f, "#0.0x", Order = 4, RequireRestart = false, HintText = "{=mcm_effects_drain_hint}Multiplier for resource drain on fiefs (food consumption and tax reduction).")]
        [SettingPropertyGroup("{=mcm_group_chapters}Chapters & Fiefs")]
        public float SettlementDrainMultiplier { get; set; } = 1.0f;

        // Gruppo 3: Campaign Map
        [SettingPropertyBool("{=mcm_patrols_name}Enable Chapter Patrols", Order = 1, RequireRestart = false, HintText = "{=mcm_patrols_hint}Allow Tier 3 chapters to spawn armed patrols around the fief.")]
        [SettingPropertyGroup("{=mcm_group_map}Campaign Map")]
        public bool EnableChapterPatrols { get; set; } = true;

        [SettingPropertyBool("{=mcm_roaming_name}Enable Roaming Orders", Order = 2, RequireRestart = false, HintText = "{=mcm_roaming_hint}Allow independent/landless orders to roam Calradia.")]
        [SettingPropertyGroup("{=mcm_group_map}Campaign Map")]
        public bool EnableRoamingOrders { get; set; } = true;

        [SettingPropertyBool("{=mcm_rivalry_name}Inter-Order Hostility", Order = 3, RequireRestart = false, HintText = "{=mcm_rivalry_hint}Rival order parties will engage each other in combat when encountering on the map.")]
        [SettingPropertyGroup("{=mcm_group_map}Campaign Map")]
        public bool InterOrderHostility { get; set; } = true;

        [SettingPropertyBool("{=mcm_debug_logging_name}Chapter Diagnostics Logging", Order = 1, RequireRestart = false, HintText = "Writes chapter construction diagnostics to a JSONL file in your local application data folder.")]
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

        [SettingPropertyText("{=mcm_debug_log_path}Diagnostic Log Path", Order = 2, RequireRestart = false, HintText = "The path is populated while diagnostic logging is active.")]
        [SettingPropertyGroup("{=mcm_group_diagnostics}Diagnostics")]
        public string DiagnosticLogPath
        {
            get => CampaignDiagnosticsLogger.OutputPath;
            set { }
        }

        private bool _enableDebugLogging;
    }
}
