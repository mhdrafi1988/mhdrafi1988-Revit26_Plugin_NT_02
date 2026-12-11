using System.Collections.Generic;

namespace Revit26_Plugin_Revised.RoofEdgeAroundSections.V007
{
    /// <summary>
    /// A group of planned sections whose 2D (plan-view) bounding boxes overlap.
    /// Shown to the user so they can pick which one(s) to keep before creation.
    /// </summary>
    public class IntersectionGroup
    {
        public int GroupIndex { get; set; }
        public List<PlannedSection> Members { get; } = new();
    }
}
