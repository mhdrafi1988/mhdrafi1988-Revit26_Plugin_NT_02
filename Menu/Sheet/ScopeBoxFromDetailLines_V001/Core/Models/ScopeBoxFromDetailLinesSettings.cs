namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models
{
    /// <summary>
    /// Settings saved to
    /// %AppData%\Revit26_Plugin_Revised\ScopeBoxFromDetailLines\settings.json.
    /// <see cref="SettingsVersion"/> is written from the first release so a later version can read
    /// an old file and migrate it rather than discarding it.
    /// </summary>
    public sealed class ScopeBoxFromDetailLinesSettings
    {
        /// <summary>Schema version of this file. 1 is the first release.</summary>
        public int SettingsVersion { get; set; } = 1;

        /// <summary>Name of the template scope box last used; matched by name, not by id, so it survives a model reload.</summary>
        public string TemplateName { get; set; } = string.Empty;

        /// <summary>Name pattern, with the tokens <c>{n}</c>, <c>{level}</c> and <c>{view}</c>.</summary>
        public string NamePattern { get; set; } = "SB-{n}";

        /// <summary>Endpoint tolerance for closing a loop, in millimetres.</summary>
        public double LoopToleranceMm { get; set; } = 5.0;

        /// <summary>Last mode used: place scope boxes, or crop the active view.</summary>
        public PlacementMode Mode { get; set; } = PlacementMode.PlaceScopeBoxes;

        /// <summary>When true, each picked line becomes its own box even if the lines form a loop.</summary>
        public bool OneBoxPerLine { get; set; }

        /// <summary>When true, a target the template does not cover is still placed.</summary>
        public bool AllowUndersize { get; set; }
    }
}
