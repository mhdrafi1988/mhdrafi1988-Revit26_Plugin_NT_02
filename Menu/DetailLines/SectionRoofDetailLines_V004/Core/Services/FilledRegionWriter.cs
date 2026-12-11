using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Services
{
    /// <summary>
    /// Entry for a single filled region slot: whether it is enabled and which type to use.
    /// </summary>
    public readonly struct FilledRegionSlot
    {
        public bool Enabled { get; }
        public string TypeName { get; }

        public FilledRegionSlot(bool enabled, string typeName)
        {
            Enabled = enabled;
            TypeName = typeName;
        }
    }

    /// <summary>
    /// Places up to three 100 x 100 mm filled region hatches side by side at the centre of the
    /// crop box, each with its own <see cref="FilledRegionType"/>, with collision avoidance.
    /// </summary>
    public sealed class FilledRegionWriter
    {
        private const double MmToFeet = 1.0 / 304.8;
        private const double SizeMm = 100.0;
        private const double GapMm = 5.0;
        private const double NudgeStepMm = 8.0;
        private const int MaxNudges = 20;

        /// <summary>
        /// Creates filled regions for each enabled slot that names a valid type.
        /// Returns the number created.
        /// </summary>
        public int Write(Document doc, View view, SectionFrame frame,
            FilledRegionSlot[] slots, Action<string> onWarning)
        {
            if (doc == null || view == null || frame == null) return 0;
            if (slots == null || slots.Length == 0) return 0;

            var enabledSlots = new List<FilledRegionSlot>();
            foreach (var slot in slots)
                if (slot.Enabled && !string.IsNullOrWhiteSpace(slot.TypeName))
                    enabledSlots.Add(slot);
            if (enabledSlots.Count == 0) return 0;

            var allTypes = new FilteredElementCollector(doc)
                .OfClass(typeof(FilledRegionType))
                .Cast<FilledRegionType>()
                .ToDictionary(t => t.Name, t => t);

            double size = SizeMm * MmToFeet;
            double gap = GapMm * MmToFeet;
            double nudgeStep = NudgeStepMm * MmToFeet;

            double cx = (frame.BoxMin.X + frame.BoxMax.X) / 2.0;
            double cy = (frame.BoxMin.Y + frame.BoxMax.Y) / 2.0;

            int count = enabledSlots.Count;
            double totalWidth = size * count + gap * (count - 1);
            double startX = cx - totalWidth / 2.0;
            double botY = cy - size / 2.0;
            double topY = cy + size / 2.0;

            int created = 0;
            XYZ nudgeDir = frame.Up.Normalize();

            for (int i = 0; i < enabledSlots.Count; i++)
            {
                var slot = enabledSlots[i];
                if (!allTypes.TryGetValue(slot.TypeName, out FilledRegionType regionType))
                {
                    onWarning?.Invoke(
                        $"FilledRegionType '{slot.TypeName}' not found in the project — hatch {i + 1} skipped.");
                    continue;
                }

                double left = startX + i * (size + gap);
                double right = left + size;

                XYZ bl = frame.ToModel(new XYZ(left, botY, 0));
                XYZ br = frame.ToModel(new XYZ(right, botY, 0));
                XYZ tr = frame.ToModel(new XYZ(right, topY, 0));
                XYZ tl = frame.ToModel(new XYZ(left, topY, 0));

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
                    onWarning?.Invoke($"Filled region {i + 1} failed: {ex.Message}");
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
