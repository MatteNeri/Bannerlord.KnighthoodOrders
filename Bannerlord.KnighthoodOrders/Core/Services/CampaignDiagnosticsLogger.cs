using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Bannerlord.KnighthoodOrders.Settings;
using Newtonsoft.Json;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace Bannerlord.KnighthoodOrders.Core.Services
{
    /// <summary>
    /// Writes opt-in campaign diagnostics to a per-session JSONL file.
    /// Logging failures are intentionally isolated from campaign processing.
    /// </summary>
    public static class CampaignDiagnosticsLogger
    {
        private const long MaxFileSizeBytes = 5 * 1024 * 1024;
        private static readonly object Sync = new object();
        private static StreamWriter? _writer;
        private static string? _sessionId;
        private static string? _outputPath;
        private static string? _outputDirectory;
        private static int _rotationIndex;
        private static bool _enabled;
        private static bool _writeFailureReported;
        private static bool _activationMessageShown;

        public static string OutputPath => _outputPath ?? "(attiva il debug per creare il file)";

        public static void Configure(bool enabled)
        {
            lock (Sync)
            {
                if (_enabled == enabled)
                {
                    if (enabled) ShowActivationMessageLocked();
                    return;
                }

                _enabled = enabled;
                if (!enabled)
                {
                    WriteEventLocked("session_ended", new { reason = "debug_disabled" });
                    CloseWriterLocked();
                    _outputPath = null;
                    return;
                }

                _sessionId = Guid.NewGuid().ToString("N");
                _outputDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Mount and Blade II Bannerlord",
                    "Logs",
                    "KnighthoodOrders");
                _rotationIndex = 0;
                _writeFailureReported = false;
                _activationMessageShown = false;
                OpenWriterLocked();

                if (_writer != null)
                {
                    var settings = KnighthoodOrderSettings.Instance;
                    WriteEventLocked("session_started", new
                    {
                        session_id = _sessionId,
                        mod_version = typeof(SubModule).GetTypeInfo().Assembly.GetName().Version?.ToString() ?? "unknown",
                        game_version = GetGameVersion(),
                        debug_enabled = true,
                        settings = settings == null ? null : new
                        {
                            settings.EnableChapterPatrols,
                            settings.EnableRoamingOrders,
                            settings.InterOrderHostility,
                            settings.FoundingGoldCostMultiplier,
                            settings.FoundingInfluenceCostMultiplier,
                            settings.SettlementBonusMultiplier,
                            settings.SettlementDrainMultiplier
                        }
                    });
                    ShowActivationMessageLocked();
                }
            }
        }

        public static void Log(string eventName, object details)
        {
            lock (Sync)
            {
                if (!_enabled) return;
                WriteEventLocked(eventName, details);
            }
        }

        public static void Close()
        {
            lock (Sync)
            {
                if (_enabled) WriteEventLocked("session_ended", new { reason = "campaign_ended" });
                CloseWriterLocked();
                _enabled = false;
            }
        }

        private static string GetGameVersion()
        {
            try
            {
                return ApplicationVersion.FromParametersFile().ToString();
            }
            catch
            {
                return "unknown";
            }
        }

        private static void ShowActivationMessageLocked()
        {
            if (_activationMessageShown || string.IsNullOrEmpty(_outputPath) || Campaign.Current == null) return;
            InformationManager.DisplayMessage(new InformationMessage(
                $"[Knighthood Orders] Log diagnostico attivo: {_outputPath}"));
            _activationMessageShown = true;
        }

        private static void OpenWriterLocked()
        {
            try
            {
                Directory.CreateDirectory(_outputDirectory!);
                string suffix = _rotationIndex == 0 ? string.Empty : $"-{_rotationIndex:D3}";
                string fileName = $"chapter-diagnostics-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{_sessionId}{suffix}.jsonl";
                _outputPath = Path.Combine(_outputDirectory!, fileName);
                _writer = new StreamWriter(new FileStream(_outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                _writer = null;
                _outputPath = null;
                ReportWriteFailureLocked(ex);
            }
        }

        private static void WriteEventLocked(string eventName, object details)
        {
            if (_writer == null) return;

            try
            {
                if (_writer.BaseStream.Length >= MaxFileSizeBytes)
                {
                    CloseWriterLocked();
                    _rotationIndex++;
                    OpenWriterLocked();
                    if (_writer == null) return;
                }

                string campaignTime;
                if (Campaign.Current == null)
                {
                    campaignTime = "unavailable";
                }
                else
                {
                    try
                    {
                        campaignTime = CampaignTime.Now.ToString();
                    }
                    catch
                    {
                        campaignTime = "unavailable";
                    }
                }

                var record = new Dictionary<string, object?>
                {
                    ["schema_version"] = 1,
                    ["utc"] = DateTime.UtcNow.ToString("o"),
                    ["campaign_time"] = campaignTime,
                    ["session_id"] = _sessionId,
                    ["event"] = eventName,
                    ["details"] = details
                };
                _writer.WriteLine(JsonConvert.SerializeObject(record));
                _writer.Flush();
            }
            catch (Exception ex)
            {
                CloseWriterLocked();
                ReportWriteFailureLocked(ex);
            }
        }

        private static void CloseWriterLocked()
        {
            try
            {
                _writer?.Flush();
                _writer?.Dispose();
            }
            catch (Exception ex)
            {
                ReportWriteFailureLocked(ex);
            }
            finally
            {
                _writer = null;
            }
        }

        private static void ReportWriteFailureLocked(Exception exception)
        {
            if (_writeFailureReported) return;
            _writeFailureReported = true;
            Debug.Print($"[BKO] Impossibile scrivere il log diagnostico: {exception.Message}");
        }
    }
}
