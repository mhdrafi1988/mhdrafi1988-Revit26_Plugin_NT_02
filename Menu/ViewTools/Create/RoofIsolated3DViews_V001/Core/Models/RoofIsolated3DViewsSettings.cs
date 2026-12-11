namespace Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Models
{
    /// <summary>Persisted user preferences.</summary>
    public sealed class RoofIsolated3DViewsSettings
    {
        public double MarginMm { get; set; } = Defaults.DefaultMarginMm;
        public bool AlignToLongestEdge { get; set; } = true;
        public string NamePattern { get; set; } = Defaults.DefaultNamePattern;
        public long ViewTypeId { get; set; } = -1;
        public long TemplateId { get; set; } = -1;
        public int DetailLevel { get; set; } = 2;
        public int VisualStyle { get; set; }
        public bool OpenLastView { get; set; } = true;
    }

    /// <summary>Shared constants for the tool.</summary>
    public static class Defaults
    {
        public const string ToolName = "RoofIsolated3DViews";
        public const double DefaultMarginMm = 500;
        public const string DefaultNamePattern = "3D - {RoofType} - {Level} ({Index})";
    }
}
