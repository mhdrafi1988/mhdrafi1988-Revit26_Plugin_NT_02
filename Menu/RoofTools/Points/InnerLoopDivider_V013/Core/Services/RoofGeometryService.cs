// =======================================================
// File: RoofGeometryService.cs
// Location: Core/Services/
// V013: thin compatibility wrapper. The reading now lives in
// Infrastructure/Revit/RoofLoopReader (read-only, works on sloped and
// shape-edited roofs). Kept so callers written for V011 — e.g.
// CombinedRoofTools — can switch to the V013 namespace without code
// changes. Note: V011 returned outer + inner loops and callers filtered
// on LoopType == "Inner"; V013 returns openings only, so that filter
// still gives the same set.
// =======================================================

using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.InnerLoopDivider.V013.Core.Models;
using Revit26_Plugin_Revised.InnerLoopDivider.V013.Infrastructure.Revit;
using System.Collections.Generic;

namespace Revit26_Plugin_Revised.InnerLoopDivider.V013.Core.Services
{
    public class RoofGeometryService
    {
        /// <summary>Last read's notes (unclosed sketch loops, shape editing off …).</summary>
        public IReadOnlyList<string> LastNotes { get; private set; } = new List<string>();

        /// <summary>Openings of the roof (name kept from V011 — it was never circles only).</summary>
        public List<RoofLoopModel> ExtractCircularLoops(RoofBase roof)
        {
            RoofLoopReadResult read = RoofLoopReader.Read(roof);
            LastNotes = read.Notes;
            return read.InnerLoops;
        }
    }
}
