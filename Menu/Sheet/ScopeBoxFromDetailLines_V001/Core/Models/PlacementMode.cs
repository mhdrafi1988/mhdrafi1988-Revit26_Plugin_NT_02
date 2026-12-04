namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models
{
    /// <summary>What the tool does with the picked detail lines.</summary>
    public enum PlacementMode
    {
        /// <summary>Copy the template scope box onto each target (the default).</summary>
        PlaceScopeBoxes = 0,

        /// <summary>Crop the active view to the picked loop instead; no scope box is created.</summary>
        CropActiveView = 1
    }

    /// <summary>How the picked lines are turned into targets.</summary>
    public enum TargetKind
    {
        /// <summary>One box per picked line, centred on the line and aligned to it.</summary>
        Line = 0,

        /// <summary>One box for a closed loop of lines, covering the loop.</summary>
        Loop = 1
    }
}
