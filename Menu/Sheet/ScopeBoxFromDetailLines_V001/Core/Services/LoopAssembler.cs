using System;
using System.Collections.Generic;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Services
{
    /// <summary>
    /// Chains picked detail lines end to end to see whether they close. Endpoints within the
    /// tolerance are treated as the same point; anything that does not chain is reported rather
    /// than bridged, so an open boundary never silently becomes a box.
    /// </summary>
    public static class LoopAssembler
    {
        /// <summary>
        /// Orders <paramref name="segments"/> into a single closed chain. Returns false with
        /// <paramref name="error"/> set when the lines branch, break into more than one chain, or
        /// leave a gap larger than <paramref name="toleranceFeet"/>.
        /// </summary>
        public static bool TryOrderClosed(IReadOnlyList<CurveSegment> segments, double toleranceFeet,
            out List<CurveSegment> ordered, out string error)
        {
            ordered = new List<CurveSegment>();
            error = string.Empty;

            if (segments == null || segments.Count < 3)
            {
                error = "A closed loop needs at least three lines.";
                return false;
            }

            var remaining = new List<CurveSegment>(segments);
            CurveSegment first = remaining[0];
            remaining.RemoveAt(0);
            ordered.Add(first);

            Pt2 start = first.Start;
            Pt2 head = first.End;

            while (remaining.Count > 0)
            {
                int bestIndex = -1;
                bool bestReversed = false;
                double bestDistance = double.MaxValue;

                for (int i = 0; i < remaining.Count; i++)
                {
                    double dStart = remaining[i].Start.DistanceTo(head);
                    if (dStart <= toleranceFeet && dStart < bestDistance)
                    {
                        bestDistance = dStart;
                        bestIndex = i;
                        bestReversed = false;
                    }

                    double dEnd = remaining[i].End.DistanceTo(head);
                    if (dEnd <= toleranceFeet && dEnd < bestDistance)
                    {
                        bestDistance = dEnd;
                        bestIndex = i;
                        bestReversed = true;
                    }
                }

                if (bestIndex < 0)
                {
                    error = $"The picked lines do not form one chain: {remaining.Count} line(s) do not " +
                            "join the others within the tolerance.";
                    return false;
                }

                CurveSegment next = remaining[bestIndex];
                remaining.RemoveAt(bestIndex);
                if (bestReversed) next = next.Reversed();

                ordered.Add(next);
                head = next.End;
            }

            double closingGap = head.DistanceTo(start);
            if (closingGap > toleranceFeet)
            {
                error = $"The chain is open by {Units.ToMm(closingGap):F1} mm — more than the " +
                        $"{Units.ToMm(toleranceFeet):F1} mm tolerance.";
                return false;
            }

            return true;
        }
    }
}
