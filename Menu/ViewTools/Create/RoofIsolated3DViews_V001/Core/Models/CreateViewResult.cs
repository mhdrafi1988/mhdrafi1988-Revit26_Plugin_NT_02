using System;
using System.Collections.Generic;

namespace Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Models
{
    /// <summary>Outcome of one handler run.</summary>
    public sealed class CreateViewResult
    {
        /// <summary>Number of views successfully created.</summary>
        public int Created { get; set; }

        /// <summary>Number of roofs skipped (deleted, unreadable).</summary>
        public int Skipped { get; set; }

        /// <summary>Number of roofs that failed mid-creation.</summary>
        public int Failed { get; set; }

        /// <summary>Wall-clock duration.</summary>
        public TimeSpan Duration { get; set; }

        /// <summary>Per-roof outcomes, in the same order as the request.</summary>
        public List<RoofOutcome> Outcomes { get; } = new();

        /// <summary>Id of the last successfully created view, or -1.</summary>
        public long LastViewId { get; set; } = -1;
    }

    /// <summary>What happened to one roof.</summary>
    public sealed class RoofOutcome
    {
        public long ElementId { get; init; }
        public bool Success { get; set; }
        public string ViewName { get; set; } = string.Empty;
        public long ViewId { get; set; } = -1;
        public string Error { get; set; } = string.Empty;
    }
}
