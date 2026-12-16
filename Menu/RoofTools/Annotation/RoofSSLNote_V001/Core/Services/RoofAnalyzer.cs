using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Revit26_Plugin_Revised.RoofSSLNote.V001.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit26_Plugin_Revised.RoofSSLNote.V001.Core.Services
{
    /// <summary>Reads selected roofs, computes SSL from survey point, and finds the floor directly underneath each.</summary>
    public static class RoofAnalyzer
    {
        private const double FeetToMm = 304.8;
        private const double SqFtToSqM = 0.09290304;

        /// <summary>
        /// Analyses the selected roofs: computes each roof's SSL (bottom elevation from survey point)
        /// and finds the floor geometrically underneath it.
        /// </summary>
        public static List<RoofRow> Analyze(Document doc, ICollection<ElementId> selectedIds)
        {
            double surveyElevationFt = doc.ActiveProjectLocation
                .GetProjectPosition(XYZ.Zero).Elevation;

            var floors = new FilteredElementCollector(doc)
                .OfClass(typeof(Floor))
                .Cast<Floor>()
                .ToList();

            var results = new List<RoofRow>();

            foreach (ElementId id in selectedIds)
            {
                if (doc.GetElement(id) is not RoofBase roof)
                    continue;

                string roofTypeName = doc.GetElement(roof.GetTypeId())?.Name ?? "Unknown";

                double areaSqFt = roof.get_Parameter(BuiltInParameter.HOST_AREA_COMPUTED)?.AsDouble() ?? 0;
                double areaSqM = Math.Round(areaSqFt * SqFtToSqM, 2);

                double sslFt = GetRoofBottomElevation(roof) + surveyElevationFt;
                double sslMm = Math.Round(sslFt * FeetToMm, 1);

                BoundingBoxXYZ roofBb = roof.get_BoundingBox(null);

                ElementId floorId = ElementId.InvalidElementId;
                string floorType = "—";
                double? floorTopMm = null;
                double? differenceMm = null;

                if (roofBb != null)
                {
                    Floor bestFloor = FindFloorBelow(floors, roofBb);
                    if (bestFloor != null)
                    {
                        floorId = bestFloor.Id;
                        floorType = doc.GetElement(bestFloor.GetTypeId())?.Name ?? "Unknown";
                        double floorTopFt = GetFloorTopElevation(bestFloor) + surveyElevationFt;
                        floorTopMm = Math.Round(floorTopFt * FeetToMm, 1);
                        differenceMm = Math.Round(sslMm - floorTopMm.Value, 1);
                    }
                }

                results.Add(new RoofRow
                {
                    RoofId = roof.Id,
                    RoofType = roofTypeName,
                    AreaSqm = areaSqM,
                    SslMm = sslMm,
                    FloorId = floorId,
                    FloorType = floorType,
                    FloorTopMm = floorTopMm,
                    DifferenceMm = differenceMm
                });
            }

            return results;
        }

        /// <summary>Gets the bottom elevation of a roof in internal units (feet).</summary>
        private static double GetRoofBottomElevation(RoofBase roof)
        {
            Level level = roof.Document.GetElement(roof.LevelId) as Level;
            double levelElev = level?.Elevation ?? 0;
            double offset = roof.get_Parameter(BuiltInParameter.ROOF_LEVEL_OFFSET_PARAM)?.AsDouble() ?? 0;
            return levelElev + offset;
        }

        /// <summary>Gets the top elevation of a floor in internal units (feet).</summary>
        private static double GetFloorTopElevation(Floor floor)
        {
            Level level = floor.Document.GetElement(floor.LevelId) as Level;
            double levelElev = level?.Elevation ?? 0;
            double offset = floor.get_Parameter(BuiltInParameter.FLOOR_HEIGHTABOVELEVEL_PARAM)?.AsDouble() ?? 0;
            return levelElev + offset;
        }

        /// <summary>Finds the floor whose XY bounding box overlaps the roof's the most.</summary>
        private static Floor FindFloorBelow(List<Floor> floors, BoundingBoxXYZ roofBb)
        {
            Floor best = null;
            double bestOverlap = 0;

            foreach (Floor floor in floors)
            {
                BoundingBoxXYZ floorBb = floor.get_BoundingBox(null);
                if (floorBb == null) continue;

                double overlapArea = ComputeXYOverlap(roofBb, floorBb);
                if (overlapArea > bestOverlap)
                {
                    bestOverlap = overlapArea;
                    best = floor;
                }
            }

            return best;
        }

        /// <summary>Computes the XY overlap area between two bounding boxes.</summary>
        private static double ComputeXYOverlap(BoundingBoxXYZ a, BoundingBoxXYZ b)
        {
            double overlapMinX = Math.Max(a.Min.X, b.Min.X);
            double overlapMaxX = Math.Min(a.Max.X, b.Max.X);
            double overlapMinY = Math.Max(a.Min.Y, b.Min.Y);
            double overlapMaxY = Math.Min(a.Max.Y, b.Max.Y);

            double dx = overlapMaxX - overlapMinX;
            double dy = overlapMaxY - overlapMinY;

            if (dx <= 0 || dy <= 0) return 0;
            return dx * dy;
        }
    }
}
