using System;
using System.IO;
using System.Text.Json;
using Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Models;

namespace Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Services
{
    /// <summary>
    /// Load/save of %AppData%\Revit26_Plugin_Revised\RoofIsolated3DViews\settings.json.
    /// Never throws — falls back to defaults and reports a warning string.
    /// </summary>
    public static class SettingsService
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        public static string SettingsPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Revit26_Plugin_Revised", Defaults.ToolName, "settings.json");

        public static RoofIsolated3DViewsSettings Load(out string? warning)
        {
            warning = null;
            try
            {
                if (!File.Exists(SettingsPath))
                    return new RoofIsolated3DViewsSettings();

                var s = JsonSerializer.Deserialize<RoofIsolated3DViewsSettings>(File.ReadAllText(SettingsPath))
                        ?? new RoofIsolated3DViewsSettings();

                if (!IsValid(s.MarginMm)) s.MarginMm = Defaults.DefaultMarginMm;
                return s;
            }
            catch (Exception ex)
            {
                warning = $"Settings could not be loaded, defaults used: {ex.Message}";
                return new RoofIsolated3DViewsSettings();
            }
        }

        public static bool Save(RoofIsolated3DViewsSettings settings, out string? warning)
        {
            warning = null;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
                File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, JsonOptions));
                return true;
            }
            catch (Exception ex)
            {
                warning = $"Settings could not be saved: {ex.Message}";
                return false;
            }
        }

        private static bool IsValid(double v) => !double.IsNaN(v) && !double.IsInfinity(v) && v >= 0;
    }
}
