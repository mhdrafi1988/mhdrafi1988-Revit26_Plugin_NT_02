using System.Collections.Generic;

namespace Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Models
{
    /// <summary>Payload sent to the handler — no Revit types.</summary>
    public sealed class CreateViewRequest
    {
        /// <summary>Roofs to create views for (only included ones).</summary>
        public IReadOnlyList<RoofRow> Roofs { get; init; } = new List<RoofRow>();

        /// <summary>Section box margin on all faces (mm).</summary>
        public double MarginMm { get; init; }

        /// <summary>Align section box to the longest roof edge.</summary>
        public bool AlignToLongestEdge { get; init; }

        /// <summary>View name pattern with tokens.</summary>
        public string NamePattern { get; init; } = string.Empty;

        /// <summary>3D ViewFamilyType id.</summary>
        public long ViewTypeId { get; init; }

        /// <summary>3D view template id, or -1 for none.</summary>
        public long TemplateId { get; init; } = -1;

        /// <summary>Detail level (0 = Coarse, 1 = Medium, 2 = Fine).</summary>
        public int DetailLevel { get; init; } = 2;

        /// <summary>Visual style (0 = Shading, 1 = HiddenLine, 2 = ConsistentColors, 3 = Realistic).</summary>
        public int VisualStyle { get; init; }

        /// <summary>Open the last created view after the run.</summary>
        public bool OpenLastView { get; init; } = true;
    }
}
