using System.Collections.Generic;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models
{
    /// <summary>What the planning engine worked out from the picked lines. Read-only: no model change.</summary>
    public sealed class PlanResult
    {
        /// <summary>The rows to show in the grid, in order.</summary>
        public List<PlannedScopeBox> Rows { get; } = new List<PlannedScopeBox>();

        /// <summary>Messages for the log — why lines were skipped, how the loop was read.</summary>
        public List<string> Messages { get; } = new List<string>();

        /// <summary>Set when the whole pick could not be planned; the grid stays empty.</summary>
        public string Error { get; set; } = string.Empty;

        /// <summary>True when the pick was planned, whatever the per-row blockers.</summary>
        public bool Success => string.IsNullOrEmpty(Error);

        /// <summary>The ordered loop, when the pick formed one; used by crop mode.</summary>
        public List<CurveSegment> OrderedLoop { get; set; }
    }
}
