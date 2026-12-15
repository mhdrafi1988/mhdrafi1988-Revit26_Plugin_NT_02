using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Services
{
    /// <summary>
    /// Entry for a single filled region slot: whether it is enabled, which type to use, and
    /// the placement mode (Position / Distributed).
    /// </summary>
    public readonly struct FilledRegionSlot
    {
        public bool Enabled { get; }
        public string TypeName { get; }
        public FilledRegionPlacementMode Mode { get; }
        public double GapMm { get; }
        public double WidthMm { get; }
        public double HeightMm { get; }
        public bool PlaceCentreText { get; }
        public string CentreText { get; }

        public FilledRegionSlot(bool enabled, string typeName,
            FilledRegionPlacementMode mode = FilledRegionPlacementMode.Position,
            double gapMm = 200.0, double widthMm = 100.0, double heightMm = 100.0,
            bool placeCentreText = false, string centreText = "")
        {
            Enabled = enabled;
            TypeName = typeName;
            Mode = mode;
            GapMm = gapMm;
            WidthMm = widthMm;
            HeightMm = heightMm;
            PlaceCentreText = placeCentreText;
            CentreText = centreText ?? string.Empty;
        }
    }

    /// <summary>
    /// Places up to three filled region hatches in a section view. Supports two modes:
    /// <list type="bullet">
    /// <item><term>Position</term><description>Side by side at the centre of the crop box (original behaviour).</description></item>
    /// <item><term>Distributed</term><description>Tiled across the crop box in a grid with a fixed centre-to-centre gap and user-specified tile size.</description></item>
    /// </list>
    /// </summary>
    public sealed class FilledRegionWriter
    {
        private const double MmToFeet = 1.0 / 304.8;
        private const double SizeMm = 100.0;
        private const double GapMm = 5.0;
        private const double NudgeStepMm = 8.0;
        private const int MaxNudges = 20;
        private const double InsetMm = 10.0;

        /// <summary>
        /// Creates filled regions for each enabled slot that names a valid type.
        /// Returns the total number of annotations created (filled regions + centre text notes).
        /// </summary>
        public int Write(Document doc, View view, SectionFrame frame,
            FilledRegionSlot[] slots, Action<string> onWarning)
            => Write(doc, view, frame, slots, null, onWarning);

        /// <summary>
        /// Creates filled regions for each enabled slot that names a valid type.
        /// When a slot has <see cref="FilledRegionSlot.PlaceCentreText"/> set and
        /// <paramref name="textNoteTypeId"/> is not null, a text note is placed at
        /// the centre of each filled region. Returns the total number of annotations
        /// created (filled regions + centre text notes).
        /// </summary>
        public int Write(Document doc, View view, SectionFrame frame,
            FilledRegionSlot[] slots, ElementId textNoteTypeId, Action<string> onWarning)
        {
            if (doc == null || view == null || frame == null) return 0;
            if (slots == null || slots.Length == 0) return 0;

            var allTypes = new FilteredElementCollector(doc)
                .OfClass(typeof(FilledRegionType))
                .Cast<FilledRegionType>()
                .ToDictionary(t => t.Name, t => t);

            int created = 0;

            // Collect Position-mode slots for the centred side-by-side layout.
            var positionSlots = new List<(FilledRegionSlot slot, FilledRegionType type)>();

            foreach (var slot in slots)
            {
                if (!slot.Enabled || string.IsNullOrWhiteSpace(slot.TypeName))
                    continue;

                if (!allTypes.TryGetValue(slot.TypeName, out FilledRegionType regionType))
                {
                    onWarning?.Invoke(
                        $"FilledRegionType '{slot.TypeName}' not found in the project — hatch skipped.");
                    continue;
                }

                if (slot.Mode == FilledRegionPlacementMode.Distributed)
                {
                    created += WriteDistributed(doc, view, frame, slot, regionType, textNoteTypeId, onWarning);
                }
                else
                {
                    positionSlots.Add((slot, regionType));
                }
            }

            if (positionSlots.Count > 0)
                created += WritePosition(doc, view, frame, positionSlots, textNoteTypeId, onWarning);

            return created;
        }

        // ── Position mode (original: side by side at centre) ────────────────

        private int WritePosition(Document doc, View view, SectionFrame frame,
            List<(FilledRegionSlot slot, FilledRegionType type)> items,
            ElementId textNoteTypeId, Action<string> onWarning)
        {
            double size = SizeMm * MmToFeet;
            double gap = GapMm * MmToFeet;
            double nudgeStep = NudgeStepMm * MmToFeet;

            double cx = (frame.BoxMin.X + frame.BoxMax.X) / 2.0;
            double cy = (frame.BoxMin.Y + frame.BoxMax.Y) / 2.0;

            int count = items.Count;
            double totalWidth = size * count + gap * (count - 1);
            double startX = cx - totalWidth / 2.0;
            double botY = cy - size / 2.0;
            double topY = cy + size / 2.0;

            int created = 0;
            XYZ nudgeDir = frame.Up.Normalize();

            for (int i = 0; i < items.Count; i++)
            {
                var (slot, regionType) = items[i];

                double left = startX + i * (size + gap);
                double right = left + size;

                int regionCreated = CreateOneRegion(doc, view, frame, regionType,
                    left, right, botY, topY, nudgeDir, nudgeStep, i + 1, onWarning);
                created += regionCreated;

                if (regionCreated > 0 && slot.PlaceCentreText
                    && !string.IsNullOrWhiteSpace(slot.CentreText) && textNoteTypeId != null)
                {
                    double centreTileX = (left + right) / 2.0;
                    double centreTileY = (botY + topY) / 2.0;
                    created += PlaceCentreTextNote(doc, view, frame,
                        centreTileX, centreTileY, slot.CentreText, textNoteTypeId, onWarning);
                }
            }

            return created;
        }

        // ── Distributed mode (grid) ─────────────────────────────────────────

        private int WriteDistributed(Document doc, View view, SectionFrame frame,
            FilledRegionSlot slot, FilledRegionType regionType,
            ElementId textNoteTypeId, Action<string> onWarning)
        {
            double inset = InsetMm * MmToFeet;
            double gap = slot.GapMm * MmToFeet;
            double tileW = slot.WidthMm * MmToFeet;
            double tileH = slot.HeightMm * MmToFeet;
            if (gap < 1e-6) gap = 200.0 * MmToFeet;
            if (tileW < 1e-6) tileW = 100.0 * MmToFeet;
            if (tileH < 1e-6) tileH = 100.0 * MmToFeet;

            double boxW = frame.BoxMax.X - frame.BoxMin.X - 2 * inset;
            double boxH = frame.BoxMax.Y - frame.BoxMin.Y - 2 * inset;
            if (boxW <= 0 || boxH <= 0) return 0;

            int cols = Math.Max(1, (int)Math.Floor(boxW / gap) + 1);
            int rows = Math.Max(1, (int)Math.Floor(boxH / gap) + 1);

            double totalW = (cols - 1) * gap;
            double totalH = (rows - 1) * gap;
            double centreX = (frame.BoxMin.X + frame.BoxMax.X) / 2.0;
            double centreY = (frame.BoxMin.Y + frame.BoxMax.Y) / 2.0;
            double startX = centreX - totalW / 2.0;
            double startY = centreY - totalH / 2.0;

            double halfW = tileW / 2.0;
            double halfH = tileH / 2.0;

            int created = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    double cx = startX + c * gap;
                    double cy = startY + r * gap;

                    double left = cx - halfW;
                    double right = cx + halfW;
                    double bot = cy - halfH;
                    double top = cy + halfH;

                    XYZ bl = frame.ToModel(new XYZ(left, bot, 0));
                    XYZ br = frame.ToModel(new XYZ(right, bot, 0));
                    XYZ tr = frame.ToModel(new XYZ(right, top, 0));
                    XYZ tl = frame.ToModel(new XYZ(left, top, 0));

                    CurveLoop loop = new CurveLoop();
                    loop.Append(Line.CreateBound(bl, br));
                    loop.Append(Line.CreateBound(br, tr));
                    loop.Append(Line.CreateBound(tr, tl));
                    loop.Append(Line.CreateBound(tl, bl));

                    try
                    {
                        FilledRegion.Create(doc, regionType.Id, view.Id,
                            new List<CurveLoop> { loop });
                        created++;

                        if (slot.PlaceCentreText
                            && !string.IsNullOrWhiteSpace(slot.CentreText) && textNoteTypeId != null)
                        {
                            created += PlaceCentreTextNote(doc, view, frame,
                                cx, cy, slot.CentreText, textNoteTypeId, onWarning);
                        }
                    }
                    catch (Exception ex)
                    {
                        onWarning?.Invoke($"Distributed hatch at col {c + 1}, row {r + 1} failed: {ex.Message}");
                    }
                }
            }

            return created;
        }

        // ── Shared helper ───────────────────────────────────────────────────

        private static int CreateOneRegion(Document doc, View view, SectionFrame frame,
            FilledRegionType regionType, double left, double right, double botY, double topY,
            XYZ nudgeDir, double nudgeStep, int index, Action<string> onWarning)
        {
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
                return 1;
            }
            catch (Exception ex)
            {
                onWarning?.Invoke($"Filled region {index} failed: {ex.Message}");
                return 0;
            }
        }

        /// <summary>
        /// Places a text note at the given box-space centre, converted to model space.
        /// Returns 1 on success, 0 on failure.
        /// </summary>
        private static int PlaceCentreTextNote(Document doc, View view, SectionFrame frame,
            double boxX, double boxY, string text, ElementId textNoteTypeId, Action<string> onWarning)
        {
            try
            {
                XYZ modelPt = frame.ToModel(new XYZ(boxX, boxY, 0));
                TextNote.Create(doc, view.Id, modelPt, text, textNoteTypeId);
                return 1;
            }
            catch (Exception ex)
            {
                onWarning?.Invoke($"Centre text note failed: {ex.Message}");
                return 0;
            }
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
