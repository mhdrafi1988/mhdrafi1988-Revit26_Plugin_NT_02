using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V003.Core.Services
{
    /// <summary>
    /// Places two 100 x 100 mm filled region hatches side by side at the centre of the
    /// crop box, using the user-selected <see cref="FilledRegionType"/>, with collision avoidance.
    /// </summary>
    public sealed class FilledRegionWriter
    {
        private const double MmToFeet = 1.0 / 304.8;
        private const double SizeMm = 100.0;
        private const double GapMm = 5.0;
        private const double NudgeStepMm = 8.0;
        private const int MaxNudges = 20;

        /// <summary>
        /// Creates two filled regions of the named type, side by side at the section's centre.
        /// Returns the number created (0 or 2).
        /// </summary>
        public int Write(Document doc, View view, SectionFrame frame,
            string filledRegionTypeName, Action<string> onWarning)
        {
            if (doc == null || view == null || frame == null) return 0;
            if (string.IsNullOrWhiteSpace(filledRegionTypeName)) return 0;

            FilledRegionType regionType = new FilteredElementCollector(doc)
                .OfClass(typeof(FilledRegionType))
                .Cast<FilledRegionType>()
                .FirstOrDefault(t => t.Name == filledRegionTypeName);

            if (regionType == null)
            {
                onWarning?.Invoke(
                    $"FilledRegionType '{filledRegionTypeName}' not found in the project — hatches skipped.");
                return 0;
            }

            double size = SizeMm * MmToFeet;
            double gap = GapMm * MmToFeet;
            double nudgeStep = NudgeStepMm * MmToFeet;

            // Centre of the crop box in box coordinates.
            double cx = (frame.BoxMin.X + frame.BoxMax.X) / 2.0;
            double cy = (frame.BoxMin.Y + frame.BoxMax.Y) / 2.0;

            // Two rectangles side by side, centred on (cx, cy).
            double totalWidth = size * 2 + gap;
            double leftX = cx - totalWidth / 2.0;
            double rightX = cx + totalWidth / 2.0;
            double midX = cx - gap / 2.0;
            double midX2 = cx + gap / 2.0;
            double botY = cy - size / 2.0;
            double topY = cy + size / 2.0;

            var rects = new[]
            {
                new { MinX = leftX, MaxX = midX, MinY = botY, MaxY = topY },
                new { MinX = midX2, MaxX = rightX, MinY = botY, MaxY = topY }
            };

            int created = 0;
            XYZ nudgeDir = frame.Up.Normalize();

            foreach (var rect in rects)
            {
                XYZ bl = frame.ToModel(new XYZ(rect.MinX, rect.MinY, 0));
                XYZ br = frame.ToModel(new XYZ(rect.MaxX, rect.MinY, 0));
                XYZ tr = frame.ToModel(new XYZ(rect.MaxX, rect.MaxY, 0));
                XYZ tl = frame.ToModel(new XYZ(rect.MinX, rect.MaxY, 0));

                Outline targetBox = new Outline(
                    new XYZ(
                        Math.Min(bl.X, Math.Min(br.X, Math.Min(tr.X, tl.X))),
                        Math.Min(bl.Y, Math.Min(br.Y, Math.Min(tr.Y, tl.Y))),
                        Math.Min(bl.Z, Math.Min(br.Z, Math.Min(tr.Z, tl.Z)))),
                    new XYZ(
                        Math.Max(bl.X, Math.Max(br.X, Math.Max(tr.X, tl.X))),
                        Math.Max(bl.Y, Math.Max(br.Y, Math.Max(tr.Y, tl.Y))),
                        Math.Max(bl.Z, Math.Max(br.Z, Math.Max(tr.Z, tl.Z)))));

                XYZ offset = AnnotationNudger.FindClearPosition(
                    doc, view, targetBox, nudgeDir, nudgeStep, MaxNudges);

                CurveLoop loop = new CurveLoop();
                XYZ oBl = bl + offset;
                XYZ oBr = br + offset;
                XYZ oTr = tr + offset;
                XYZ oTl = tl + offset;
                loop.Append(Line.CreateBound(oBl, oBr));
                loop.Append(Line.CreateBound(oBr, oTr));
                loop.Append(Line.CreateBound(oTr, oTl));
                loop.Append(Line.CreateBound(oTl, oBl));

                try
                {
                    FilledRegion.Create(doc, regionType.Id, view.Id,
                        new List<CurveLoop> { loop });
                    created++;
                }
                catch (Exception ex)
                {
                    onWarning?.Invoke($"Filled region failed: {ex.Message}");
                }
            }

            return created;
        }

        /// <summary>
        /// All <see cref="FilledRegionType"/> names in the document, sorted alphabetically.
        /// </summary>
        public static List<string> FindFilledRegionTypeNames(Document doc)
        {
            if (doc == null) return new List<string>();
            return new FilteredElementCollector(doc)
                .OfClass(typeof(FilledRegionType))
                .Cast<FilledRegionType>()
                .Select(t => t.Name)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
