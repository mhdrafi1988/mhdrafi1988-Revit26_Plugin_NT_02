using System;
using System.Collections.Generic;

namespace Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Services
{
    /// <summary>
    /// Pure-geometry helper: finds the longest boundary edge of a roof sketch outline
    /// and returns the rotation angle (radians) that aligns the section box X axis to it.
    /// </summary>
    public static class RoofEdgeAnalyzer
    {
        /// <summary>A 2D point (plan projection).</summary>
        public readonly record struct Pt2(double X, double Y);

        /// <summary>Result of analysing one roof's sketch edges.</summary>
        public sealed class EdgeResult
        {
            /// <summary>Length of the longest edge in feet.</summary>
            public double LongestEdgeFeet { get; init; }

            /// <summary>Length of the longest edge in mm.</summary>
            public double LongestEdgeMm => LongestEdgeFeet * 304.8;

            /// <summary>Angle in radians from the X axis to the longest edge direction.</summary>
            public double AngleRadians { get; init; }

            /// <summary>Unit direction of the longest edge (plan projection).</summary>
            public Pt2 Direction { get; init; }
        }

        /// <summary>
        /// Finds the longest boundary edge from a list of 2D segment endpoints (plan projection).
        /// Each consecutive pair forms a segment; the list is closed (last -> first).
        /// Returns null when fewer than 2 points are given.
        /// </summary>
        public static EdgeResult? Analyze(IReadOnlyList<Pt2> points)
        {
            if (points == null || points.Count < 2) return null;

            double bestLen = 0;
            Pt2 bestDir = new(1, 0);

            for (int i = 0; i < points.Count; i++)
            {
                Pt2 a = points[i];
                Pt2 b = points[(i + 1) % points.Count];
                double dx = b.X - a.X;
                double dy = b.Y - a.Y;
                double len = Math.Sqrt(dx * dx + dy * dy);
                if (len > bestLen)
                {
                    bestLen = len;
                    bestDir = new Pt2(dx / len, dy / len);
                }
            }

            if (bestLen < 1e-9) return null;

            return new EdgeResult
            {
                LongestEdgeFeet = bestLen,
                AngleRadians = Math.Atan2(bestDir.Y, bestDir.X),
                Direction = bestDir,
            };
        }
    }
}
