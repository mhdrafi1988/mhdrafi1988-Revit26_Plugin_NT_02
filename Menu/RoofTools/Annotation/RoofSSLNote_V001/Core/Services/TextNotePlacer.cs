using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.RoofSSLNote.V001.Core.Models;
using System;

namespace Revit26_Plugin_Revised.RoofSSLNote.V001.Core.Services
{
    /// <summary>Computes text note positions and creates TextNote elements on roofs in plan views.</summary>
    public static class TextNotePlacer
    {
        private const double MarginFt = 2.0;

        /// <summary>
        /// Places a text note on a roof in the given view.
        /// </summary>
        public static TextNote Place(
            Document doc, View view, RoofBase roof, ElementId noteTypeId,
            string text, PlacementPosition position, double areaThresholdSqm, bool useInsideOutside, double areaSqm)
        {
            BoundingBoxXYZ bb = roof.get_BoundingBox(view) ?? roof.get_BoundingBox(null);
            if (bb == null) return null;

            bool outside = useInsideOutside && areaSqm < areaThresholdSqm;
            XYZ pos = ComputePosition(bb, position, outside);

            return TextNote.Create(doc, view.Id, pos, text, noteTypeId);
        }

        /// <summary>
        /// Builds the text note content: 1–3 lines depending on TOS/FFL options.
        /// </summary>
        public static string BuildNoteText(double sslMm, bool showTos, string tosValue, bool showFfl, string fflValue)
        {
            string text = $"SSL: {sslMm:N1}";
            if (showTos && !string.IsNullOrWhiteSpace(tosValue))
                text += $"\nTOS: {tosValue}";
            if (showFfl && !string.IsNullOrWhiteSpace(fflValue))
                text += $"\nFFL: {fflValue}";
            return text;
        }

        /// <summary>Computes the position for the text note relative to the roof bounding box.</summary>
        private static XYZ ComputePosition(BoundingBoxXYZ bb, PlacementPosition position, bool outside)
        {
            double minX = bb.Min.X;
            double maxX = bb.Max.X;
            double minY = bb.Min.Y;
            double maxY = bb.Max.Y;
            double z = bb.Min.Z;

            double x, y;

            switch (position)
            {
                case PlacementPosition.TopRight:
                    x = minX + 0.85 * (maxX - minX);
                    y = minY + 0.85 * (maxY - minY);
                    if (outside) { x = maxX + MarginFt; y = maxY + MarginFt; }
                    break;

                case PlacementPosition.BottomLeft:
                    x = minX + 0.15 * (maxX - minX);
                    y = minY + 0.15 * (maxY - minY);
                    if (outside) { x = minX - MarginFt; y = minY - MarginFt; }
                    break;

                case PlacementPosition.BottomRight:
                    x = minX + 0.85 * (maxX - minX);
                    y = minY + 0.15 * (maxY - minY);
                    if (outside) { x = maxX + MarginFt; y = minY - MarginFt; }
                    break;

                default: // Centre: 60% X, 40% Y
                    x = minX + 0.6 * (maxX - minX);
                    y = minY + 0.4 * (maxY - minY);
                    if (outside) { x = maxX + MarginFt; y = minY + 0.4 * (maxY - minY); }
                    break;
            }

            return new XYZ(x, y, z);
        }
    }
}
