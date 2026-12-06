using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Bannerlord.KnighthoodOrders.Core.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    /// <summary>
    /// Validates XML banner codes against the active game's banner catalog and
    /// provides independent native Banner copies for order-owned objects.
    /// </summary>
    public static class OrderBannerService
    {
        private const int ValuesPerBannerData = 10;
        private const int MinimumBannerDataCount = 2;
        private const int MaximumBannerDataCount = Banner.MaxIconCount + 1;
        private const int MaximumBannerValue = 8000;
        private const int MaximumRotation = 359;

        private static readonly Dictionary<string, Banner> ValidatedTemplates =
            new Dictionary<string, Banner>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> ReportedInvalidOrders =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> ReportedMissingOrders =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static void ResetSessionCache()
        {
            ValidatedTemplates.Clear();
            ReportedInvalidOrders.Clear();
            ReportedMissingOrders.Clear();
        }

        public static void InvalidateOrder(string orderId)
        {
            if (string.IsNullOrWhiteSpace(orderId)) return;
            ValidatedTemplates.Remove(orderId);
            ReportedInvalidOrders.Remove(orderId);
            ReportedMissingOrders.Remove(orderId);
        }

        public static bool ValidateCodeStructure(string code, out string reason)
        {
            return TryParseStructure(code, out _, out reason);
        }

        public static bool TryCreateBannerCopy(KnighthoodOrder order, out Banner? banner, out string reason)
        {
            banner = null;
            if (!TryGetValidatedTemplate(order, out Banner? template, out reason))
                return false;

            banner = new Banner(template!);
            reason = "valid";
            return true;
        }

        /// <summary>
        /// Returns the validated read-only banner template and primary/secondary livery colors
        /// for mission visuals without allocating a new Banner per spawned agent.
        /// </summary>
        public static bool TryGetBattleVisualIdentity(
            KnighthoodOrder order,
            out uint primaryColor,
            out uint secondaryColor,
            out Banner? banner,
            out string reason)
        {
            primaryColor = 0;
            secondaryColor = 0;
            banner = null;
            if (!TryGetValidatedTemplate(order, out Banner? template, out reason))
                return false;

            BannerData background = template!.BannerDataList[0];
            BannerData firstIcon = template!.BannerDataList[1];
            primaryColor = BannerManager.GetColor(background.ColorId);
            secondaryColor = BannerManager.GetColor(firstIcon.ColorId);
            banner = template;
            reason = "valid";
            return true;
        }

        private static bool TryGetValidatedTemplate(KnighthoodOrder order, out Banner? template, out string reason)
        {
            template = null;
            if (order == null || string.IsNullOrWhiteSpace(order.BannerCode))
            {
                reason = "banner_not_configured";
                if (order != null) ReportMissing(order.Id);
                return false;
            }

            if (!ValidatedTemplates.TryGetValue(order.Id, out template))
            {
                if (!TryParseStructure(order.BannerCode, out int[] values, out reason))
                {
                    ReportInvalid(order.Id, reason);
                    return false;
                }

                BannerManager? manager = BannerManager.Instance;
                if (manager == null)
                {
                    reason = "banner_catalog_not_initialized";
                    return false;
                }

                if (!ValidateCatalog(manager, values, out reason))
                {
                    ReportInvalid(order.Id, reason);
                    return false;
                }

                try
                {
                    template = new Banner(order.BannerCode);
                    if (template.GetBannerDataListCount() < MinimumBannerDataCount)
                    {
                        reason = "native_banner_parser_returned_incomplete_data";
                        ReportInvalid(order.Id, reason);
                        return false;
                    }
                    ValidatedTemplates[order.Id] = template;
                    CampaignDiagnosticsLogger.Log("order_banner_config_validated", new
                    {
                        order_id = order.Id,
                        data_count = template.GetBannerDataListCount()
                    });
                }
                catch (Exception ex)
                {
                    reason = "native_banner_creation_failed: " + ex.GetType().Name;
                    ReportInvalid(order.Id, reason);
                    return false;
                }
            }

            reason = "valid";
            return true;
        }

        public static bool ApplyToOrganization(KnighthoodOrder order, Clan clan, string source)
        {
            if (order == null || clan == null) return false;
            if (string.IsNullOrWhiteSpace(order.BannerCode))
            {
                ReportMissing(order.Id);
                return false;
            }
            if (!TryCreateBannerCopy(order, out Banner? banner, out string reason))
            {
                CampaignDiagnosticsLogger.Log("order_banner_application_skipped", new { order_id = order.Id, clan_id = clan.StringId, source, reason });
                return false;
            }

            BannerData background = banner!.BannerDataList[0];
            BannerData firstIcon = banner!.BannerDataList[1];
            uint primaryColor = BannerManager.GetColor(background.ColorId);
            uint secondaryColor = BannerManager.GetColor(firstIcon.ColorId);
            clan.Color = primaryColor;
            clan.Color2 = secondaryColor;
            clan.Banner = banner;
            CampaignDiagnosticsLogger.Log("order_banner_applied", new
            {
                order_id = order.Id,
                clan_id = clan.StringId,
                source,
                banner_code = order.BannerCode
            });
            return true;
        }

        public static bool ApplyToParty(KnighthoodOrder order, MobileParty party, string source)
        {
            if (order == null || party == null) return false;
            if (string.IsNullOrWhiteSpace(order.BannerCode))
            {
                ReportMissing(order.Id);
                return false;
            }
            if (!TryCreateBannerCopy(order, out Banner? banner, out string reason))
            {
                CampaignDiagnosticsLogger.Log("order_banner_application_skipped", new { order_id = order.Id, party_id = party.StringId, source, reason });
                return false;
            }

            party.Party.SetCustomBanner(banner!);
            CampaignDiagnosticsLogger.Log("order_banner_applied", new
            {
                order_id = order.Id,
                party_id = party.StringId,
                source,
                banner_code = order.BannerCode
            });
            return true;
        }

        private static bool TryParseStructure(string code, out int[] values, out string reason)
        {
            values = Array.Empty<int>();
            if (string.IsNullOrWhiteSpace(code))
            {
                reason = "banner_code_empty";
                return false;
            }

            string[] tokens = code.Split('.');
            if (tokens.Length % ValuesPerBannerData != 0)
            {
                reason = "banner_code_has_incomplete_data_group";
                return false;
            }

            int dataCount = tokens.Length / ValuesPerBannerData;
            if (dataCount < MinimumBannerDataCount || dataCount > MaximumBannerDataCount)
            {
                reason = "banner_code_data_count_out_of_range";
                return false;
            }

            values = new int[tokens.Length];
            for (int i = 0; i < tokens.Length; i++)
            {
                if (!int.TryParse(tokens[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out values[i]))
                {
                    reason = "banner_code_contains_non_integer_value";
                    values = Array.Empty<int>();
                    return false;
                }
            }

            for (int i = 0; i < dataCount; i++)
            {
                int offset = i * ValuesPerBannerData;
                if (values[offset + 3] <= 0 || values[offset + 3] > MaximumBannerValue ||
                    values[offset + 4] <= 0 || values[offset + 4] > MaximumBannerValue)
                {
                    reason = "banner_code_size_out_of_range";
                    values = Array.Empty<int>();
                    return false;
                }

                if ((values[offset + 7] != 0 && values[offset + 7] != 1) ||
                    (values[offset + 8] != 0 && values[offset + 8] != 1))
                {
                    reason = "banner_code_boolean_flag_out_of_range";
                    values = Array.Empty<int>();
                    return false;
                }

                if (values[offset + 9] < 0 || values[offset + 9] > MaximumRotation)
                {
                    reason = "banner_code_rotation_out_of_range";
                    values = Array.Empty<int>();
                    return false;
                }
            }

            reason = "valid_structure";
            return true;
        }

        private static bool ValidateCatalog(BannerManager manager, int[] values, out string reason)
        {
            int backgroundId = values[0];
            bool backgroundExists = manager.BannerIconGroups.Any(group => group.IsPattern && group.AllBackgrounds.ContainsKey(backgroundId));
            if (!backgroundExists)
            {
                reason = "banner_background_not_in_active_catalog";
                return false;
            }

            for (int i = 0; i < values.Length / ValuesPerBannerData; i++)
            {
                int offset = i * ValuesPerBannerData;
                if (!manager.ReadOnlyColorPalette.ContainsKey(values[offset + 1]) ||
                    !manager.ReadOnlyColorPalette.ContainsKey(values[offset + 2]))
                {
                    reason = "banner_color_not_in_active_catalog";
                    return false;
                }

                if (i == 0) continue;
                int iconId = values[offset];
                bool iconAvailable = manager.BannerIconGroups.Any(group => !group.IsPattern && group.AvailableIcons.ContainsKey(iconId));
                if (!iconAvailable)
                {
                    bool reservedIcon = manager.BannerIconGroups.Any(group => !group.IsPattern && group.AllIcons.ContainsKey(iconId));
                    reason = reservedIcon ? "banner_icon_is_reserved" : "banner_icon_not_in_active_catalog";
                    return false;
                }
            }

            reason = "valid_catalog_references";
            return true;
        }

        private static void ReportInvalid(string orderId, string reason)
        {
            if (!ReportedInvalidOrders.Add(orderId)) return;
            CampaignDiagnosticsLogger.Log("order_banner_config_invalid", new { order_id = orderId, reason });
        }

        private static void ReportMissing(string orderId)
        {
            if (!ReportedMissingOrders.Add(orderId)) return;
            CampaignDiagnosticsLogger.Log("order_banner_config_missing", new { order_id = orderId });
        }
    }
}
