// =======================================================
// File: PlanOutline.cs
// Namespace: Revit26_Plugin_Revised.Shared.Services
// New in plugin 8.11.0. The plan (XY) outline of a slab's top face — its
// outer boundary and every opening — as plain line segments, so the
// question "is this point on the slab?" can be answered with arithmetic
// instead of Face.Project / Face.IsInside.
//
// Why it exists: every slope tool builds a path graph by testing each
// candidate link between two shape points, and each test samples points
// along the link and asks Revit about every sample. On a roof or floor
// with a few hundred shape points that is millions of interop calls and
// the graph alone takes minutes. A sample this outline puts clearly off
// the slab is rejected here, without Revit.
//
// Safety: the outline only ever answers "clearly off the slab", never
// "on it". Within SafeRejectMarginFt of an edge the caller still asks
// Revit, so tessellation error (arcs become chords, slightly inside the
// true edge) and the nearest-point projection used on sloped or curved
// faces never settle a link on their own. The links a run accepts are
// therefore unchanged.
//
// PlanOutline holds no Revit types at all, so it is unit-testable without
// Revit; PlanOutlineReader does the face reading.
// =======================================================

using System;
using System.Collections.Generic;

namespace Revit26_Plugin_Revised.Shared.Services
{
    /// <summary>
    /// A slab top face's outline in plan: the outer ring and one ring per opening, in feet.
    /// Containment uses even-odd ray casting, so a point inside an opening counts as off the slab.
    /// </summary>
    public sealed class PlanOutline
    {
        /// <summary>
        /// How far outside the outline a point must be before <see cref="IsOutsideByMoreThan"/> may reject it
        /// without asking Revit: 25 mm, plus the 1 mm vertical projection tolerance the slope tools use.
        /// </summary>
        public const double SafeRejectMarginMm = 25.0 + 1.0;

        /// <summary><see cref="SafeRejectMarginMm"/> in feet (Revit's internal unit). A foot is 304.8 mm exactly.</summary>
        public const double SafeRejectMarginFt = SafeRejectMarginMm / 304.8;

        private readonly struct Seg
        {
            public readonly double X1, Y1, X2, Y2, MinX, MaxX, MinY, MaxY;
            public Seg(double x1, double y1, double x2, double y2)
            {
                X1 = x1; Y1 = y1; X2 = x2; Y2 = y2;
                MinX = Math.Min(x1, x2); MaxX = Math.Max(x1, x2);
                MinY = Math.Min(y1, y2); MaxY = Math.Max(y1, y2);
            }
        }

        private readonly List<Seg> _segments = new List<Seg>();
        private readonly double _minX, _maxX, _minY, _maxY;

        /// <summary>Number of outline segments; 0 means nothing could be read.</summary>
        public int SegmentCount => _segments.Count;

        /// <summary>True when the outline was read and containment questions can be answered.</summary>
        public bool IsUsable => _segments.Count >= 3;

        /// <summary>Builds the outline from closed rings of plan points (feet). Rings with fewer than three points are ignored.</summary>
        public PlanOutline(IEnumerable<IReadOnlyList<(double X, double Y)>> rings)
        {
            double minX = double.MaxValue, maxX = double.MinValue;
            double minY = double.MaxValue, maxY = double.MinValue;

            if (rings != null)
            {
                foreach (IReadOnlyList<(double X, double Y)> ring in rings)
                {
                    if (ring == null || ring.Count < 3) continue;
                    for (int k = 0; k < ring.Count; k++)
                    {
                        var a = ring[k];
                        var b = ring[(k + 1) % ring.Count];
                        if (Math.Abs(a.X - b.X) < 1e-12 && Math.Abs(a.Y - b.Y) < 1e-12) continue;
                        _segments.Add(new Seg(a.X, a.Y, b.X, b.Y));

                        if (a.X < minX) minX = a.X;
                        if (a.X > maxX) maxX = a.X;
                        if (a.Y < minY) minY = a.Y;
                        if (a.Y > maxY) maxY = a.Y;
                    }
                }
            }

            if (_segments.Count == 0) { _minX = _maxX = _minY = _maxY = 0; return; }
            _minX = minX; _maxX = maxX; _minY = minY; _maxY = maxY;
        }

        /// <summary>True when (x, y) lies inside the outline and outside every opening.</summary>
        public bool Contains(double x, double y)
        {
            if (!IsUsable) return false;
            if (x < _minX || x > _maxX || y < _minY || y > _maxY) return false;

            bool inside = false;
            for (int i = 0; i < _segments.Count; i++)
            {
                Seg s = _segments[i];
                if (s.MinY > y || s.MaxY <= y) continue;   // half-open in Y: each ring crossing counts once
                double t = (y - s.Y1) / (s.Y2 - s.Y1);      // safe: MinY <= y < MaxY means Y1 != Y2
                if (s.X1 + t * (s.X2 - s.X1) > x) inside = !inside;
            }
            return inside;
        }

        /// <summary>
        /// True when (x, y) is off the slab by more than <paramref name="margin"/> feet — outside the outline
        /// (or inside an opening) and further than the margin from every outline segment. False whenever the
        /// outline cannot safely decide, so the caller falls back to the Revit face test. See the header.
        /// </summary>
        public bool IsOutsideByMoreThan(double x, double y, double margin)
        {
            if (!IsUsable) return false;
            if (margin < 0) margin = 0;

            if (x < _minX - margin || x > _maxX + margin || y < _minY - margin || y > _maxY + margin)
                return true;
            if (Contains(x, y)) return false;

            double m2 = margin * margin;
            for (int i = 0; i < _segments.Count; i++)
            {
                Seg s = _segments[i];
                if (s.MinX - margin > x || s.MaxX + margin < x) continue;
                if (s.MinY - margin > y || s.MaxY + margin < y) continue;
                if (DistanceSquaredToSegment(x, y, s) <= m2) return false; // close to an edge: not a safe reject
            }
            return true;
        }

        private static double DistanceSquaredToSegment(double px, double py, Seg s)
        {
            double dx = s.X2 - s.X1, dy = s.Y2 - s.Y1;
            double len2 = dx * dx + dy * dy;
            double t = len2 <= 1e-18 ? 0.0 : ((px - s.X1) * dx + (py - s.Y1) * dy) / len2;
            if (t < 0) t = 0; else if (t > 1) t = 1;
            double cx = s.X1 + t * dx - px, cy = s.Y1 + t * dy - py;
            return cx * cx + cy * cy;
        }
    }
}
