using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Services
{
    /// <summary>
    /// Entry for a single text note slot: its text, whether it is enabled, its position, and
    /// the placement mode (Position / Distributed / Outside).
    /// </summary>
    public readonly struct TextNoteSlot
    {
        public string Text { get; }
        public bool Enabled { get; }
        public TextNotePosition Position { get; }
        public TextNotePlacementMode Mode { get; }
        public double GapMm { get; }

        public TextNoteSlot(string text, bool enabled, TextNotePosition position,
            TextNotePlacementMode mode = TextNotePlacementMode.Position, double gapMm = 200.0)
        {
            Text = text;
            Enabled = enabled;
            Position = position;
            Mode = mode;
            GapMm = gapMm;
        }
    }

    /// <summary>
    /// Global settings that apply to all text note slots when placed in Outside mode.
    /// </summary>
    public readonly struct TextNoteOutsideSettings
    {
        /// <summary>Horizontal offset in mm from the crop box right edge.</summary>
        public double OffsetMm { get; }

        /// <summary>Leader line style (resolved). Null = view default.</summary>
        public GraphicsStyle LeaderStyle { get; }

        public TextNoteOutsideSettings(double offsetMm, GraphicsStyle leaderStyle)
        {
            OffsetMm = offsetMm;
            LeaderStyle = leaderStyle;
        }
    }

    /// <summary>
    /// Places up to three user-supplied text notes in a section view. Supports three modes:
    /// <list type="bullet">
    /// <item><term>Position</term><description>At a named position inside the crop box (original behaviour).</description></item>
    /// <item><term>Distributed</term><description>Tiled across the crop box in a grid with a fixed centre-to-centre gap.</description></item>
    /// <item><term>Outside</term><description>To the right of the crop box with a leader line and auto-expanded annotation crop.</description></item>
    /// </list>
    /// </summary>
    public sealed class TextNoteWriter
    {
        private const double MmToFeet = 1.0 / 304.8;
        private const double InsetMm = 10.0;
        private const double NudgeStepMm = 8.0;
        private const int MaxNudges = 20;
        private const double BoxPadMm = 15.0;
        private const double AnnotationCropMarginMm = 20.0;

        /// <summary>
        /// Creates text notes for each enabled, non-empty slot.
        /// Returns the number of text notes created.
        /// </summary>
        public int Write(Document doc, View view, SectionFrame frame,
            TextNoteSlot[] slots, TextNoteOutsideSettings outsideSettings, Action<string> onWarning)
        {
            if (doc == null || view == null || frame == null) return 0;
            if (slots == null || slots.Length == 0) return 0;

            TextNoteType noteType = new FilteredElementCollector(doc)
                .OfClass(typeof(TextNoteType))
                .Cast<TextNoteType>()
                .FirstOrDefault();

            if (noteType == null)
            {
                onWarning?.Invoke("No TextNoteType found in the project — text notes skipped.");
                return 0;
            }

            int created = 0;
            foreach (var slot in slots)
            {
                if (!slot.Enabled || string.IsNullOrWhiteSpace(slot.Text))
                    continue;

                switch (slot.Mode)
                {
                    case TextNotePlacementMode.Distributed:
                        created += WriteDistributed(doc, view, frame, slot, noteType, onWarning);
                        break;

                    case TextNotePlacementMode.Outside:
                        created += WriteOutside(doc, view, frame, slot, noteType, outsideSettings, onWarning);
                        break;

                    default:
                        created += WritePosition(doc, view, frame, slot, noteType, onWarning);
                        break;
                }
            }

            return created;
        }

        /// <summary>Overload for callers that do not pass outside settings (backward compat).</summary>
        public int Write(Document doc, View view, SectionFrame frame,
            TextNoteSlot[] slots, Action<string> onWarning)
            => Write(doc, view, frame, slots, default, onWarning);

        // ── Position mode (original) ────────────────────────────────────────

        private int WritePosition(Document doc, View view, SectionFrame frame,
            TextNoteSlot slot, TextNoteType noteType, Action<string> onWarning)
        {
            double inset = InsetMm * MmToFeet;
            double nudgeStep = NudgeStepMm * MmToFeet;
            double boxPad = BoxPadMm * MmToFeet;

            XYZ boxPt = PositionToBoxPoint(slot.Position, frame, inset);
            XYZ modelPt = frame.ToModel(boxPt);

            Outline targetBox = new Outline(
                modelPt - new XYZ(boxPad, boxPad, boxPad),
                modelPt + new XYZ(boxPad, boxPad, boxPad));

            XYZ nudgeDir = frame.Up.Normalize().Negate();
            XYZ offset = AnnotationNudger.FindClearPosition(
                doc, view, targetBox, nudgeDir, nudgeStep, MaxNudges);

            XYZ finalPos = modelPt + offset;

            try
            {
                TextNote.Create(doc, view.Id, finalPos, slot.Text, noteType.Id);
                return 1;
            }
            catch (Exception ex)
            {
                onWarning?.Invoke($"Text note '{slot.Text}' failed: {ex.Message}");
                return 0;
            }
        }

        // ── Distributed mode (grid) ─────────────────────────────────────────

        private int WriteDistributed(Document doc, View view, SectionFrame frame,
            TextNoteSlot slot, TextNoteType noteType, Action<string> onWarning)
        {
            double inset = InsetMm * MmToFeet;
            double gap = slot.GapMm * MmToFeet;
            if (gap < 1e-6) gap = 200.0 * MmToFeet;

            double boxW = frame.BoxMax.X - frame.BoxMin.X - 2 * inset;
            double boxH = frame.BoxMax.Y - frame.BoxMin.Y - 2 * inset;
            if (boxW <= 0 || boxH <= 0) return 0;

            int cols = Math.Max(1, (int)Math.Floor(boxW / gap) + 1);
            int rows = Math.Max(1, (int)Math.Floor(boxH / gap) + 1);

            double totalW = (cols - 1) * gap;
            double totalH = (rows - 1) * gap;
            double startX = (frame.BoxMin.X + frame.BoxMax.X) / 2.0 - totalW / 2.0;
            double startY = (frame.BoxMin.Y + frame.BoxMax.Y) / 2.0 - totalH / 2.0;

            int created = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    double bx = startX + c * gap;
                    double by = startY + r * gap;
                    XYZ modelPt = frame.ToModel(new XYZ(bx, by, 0));

                    try
                    {
                        TextNote.Create(doc, view.Id, modelPt, slot.Text, noteType.Id);
                        created++;
                    }
                    catch (Exception ex)
                    {
                        onWarning?.Invoke($"Distributed text note failed at col {c + 1}, row {r + 1}: {ex.Message}");
                    }
                }
            }

            return created;
        }

        // ── Outside mode (right side + leader + annotation crop) ────────────

        private int WriteOutside(Document doc, View view, SectionFrame frame,
            TextNoteSlot slot, TextNoteType noteType, TextNoteOutsideSettings settings,
            Action<string> onWarning)
        {
            double inset = InsetMm * MmToFeet;
            double offset = settings.OffsetMm * MmToFeet;
            double margin = AnnotationCropMarginMm * MmToFeet;

            // Y coordinate from the Position enum (top / centre / bottom of the crop box).
            double y = PositionY(slot.Position, frame, inset);
            // X is to the right of the crop box.
            double textX = frame.BoxMax.X + offset;

            XYZ textBoxPt = new XYZ(textX, y, 0);
            XYZ textModelPt = frame.ToModel(textBoxPt);

            // Expand the annotation crop so the text is visible.
            double neededAnnotationRight = textX + margin;
            ExpandAnnotationCrop(view, frame, neededAnnotationRight, onWarning);

            int created = 0;

            try
            {
                TextNote.Create(doc, view.Id, textModelPt, slot.Text, noteType.Id);
                created++;
            }
            catch (Exception ex)
            {
                onWarning?.Invoke($"Outside text note '{slot.Text}' failed: {ex.Message}");
                return 0;
            }

            // Draw a horizontal leader line from the crop box right edge to the text.
            XYZ leaderStart = frame.ToModel(new XYZ(frame.BoxMax.X, y, 0));
            XYZ leaderEnd = textModelPt;

            if (leaderStart.DistanceTo(leaderEnd) > doc.Application.ShortCurveTolerance)
            {
                try
                {
                    Line leaderLine = Line.CreateBound(leaderStart, leaderEnd);
                    DetailCurve leaderCurve = doc.Create.NewDetailCurve(view, leaderLine);
                    if (settings.LeaderStyle != null)
                        leaderCurve.LineStyle = settings.LeaderStyle;
                }
                catch (Exception ex)
                {
                    onWarning?.Invoke($"Leader line for '{slot.Text}' failed: {ex.Message}");
                }
            }

            return created;
        }

        /// <summary>
        /// Expands the view's annotation crop region to the right so that content at
        /// <paramref name="neededBoxX"/> (in crop-box X coordinates) is visible.
        /// </summary>
        private static void ExpandAnnotationCrop(View view, SectionFrame frame,
            double neededBoxX, Action<string> onWarning)
        {
            try
            {
                if (!view.AreAnnotationCategoriesShown) return;

                // Annotation crop is controlled by the crop region shape manager.
                // For a section view, the simplest approach is to adjust the crop box Max.X.
                // However, the annotation crop is separate from the model crop. Revit exposes
                // it through the view's CropRegionShapeManager when annotation crop is active.
                if (!view.get_Parameter(BuiltInParameter.VIEWER_ANNOTATION_CROP_ACTIVE)?.AsInteger().Equals(1) ?? true)
                {
                    // Turn on annotation crop if it is off.
                    Parameter annotCrop = view.get_Parameter(BuiltInParameter.VIEWER_ANNOTATION_CROP_ACTIVE);
                    if (annotCrop != null && !annotCrop.IsReadOnly)
                        annotCrop.Set(1);
                }

                ViewCropRegionShapeManager mgr = view.GetCropRegionShapeManager();
                if (mgr == null) return;

                // Read current annotation crop offset on the right side and expand if needed.
                double currentRight = mgr.RightAnnotationCropOffset;
                double expansionNeeded = (neededBoxX - frame.BoxMax.X);
                if (expansionNeeded > currentRight)
                    mgr.RightAnnotationCropOffset = expansionNeeded;
            }
            catch (Exception ex)
            {
                onWarning?.Invoke($"Could not expand annotation crop: {ex.Message}");
            }
        }

        /// <summary>
        /// Extracts only the Y coordinate from the position enum for Outside mode.
        /// </summary>
        private static double PositionY(TextNotePosition pos, SectionFrame frame, double inset)
        {
            double minY = frame.BoxMin.Y + inset;
            double maxY = frame.BoxMax.Y - inset;
            double midY = (frame.BoxMin.Y + frame.BoxMax.Y) / 2.0;

            return pos switch
            {
                TextNotePosition.TopLeft or TextNotePosition.TopCentre or TextNotePosition.TopRight => maxY,
                TextNotePosition.CentreLeft or TextNotePosition.Centre or TextNotePosition.CentreRight => midY,
                TextNotePosition.BottomLeft or TextNotePosition.BottomCentre or TextNotePosition.BottomRight => minY,
                _ => maxY,
            };
        }

        /// <summary>
        /// Maps a <see cref="TextNotePosition"/> to a point in crop-box coordinates.
        /// </summary>
        private static XYZ PositionToBoxPoint(TextNotePosition pos, SectionFrame frame, double inset)
        {
            double minX = frame.BoxMin.X + inset;
            double maxX = frame.BoxMax.X - inset;
            double midX = (frame.BoxMin.X + frame.BoxMax.X) / 2.0;
            double minY = frame.BoxMin.Y + inset;
            double maxY = frame.BoxMax.Y - inset;
            double midY = (frame.BoxMin.Y + frame.BoxMax.Y) / 2.0;

            return pos switch
            {
                TextNotePosition.TopLeft      => new XYZ(minX, maxY, 0),
                TextNotePosition.TopCentre    => new XYZ(midX, maxY, 0),
                TextNotePosition.TopRight     => new XYZ(maxX, maxY, 0),
                TextNotePosition.CentreLeft   => new XYZ(minX, midY, 0),
                TextNotePosition.Centre       => new XYZ(midX, midY, 0),
                TextNotePosition.CentreRight  => new XYZ(maxX, midY, 0),
                TextNotePosition.BottomLeft   => new XYZ(minX, minY, 0),
                TextNotePosition.BottomCentre => new XYZ(midX, minY, 0),
                TextNotePosition.BottomRight  => new XYZ(maxX, minY, 0),
                _ => new XYZ(minX, maxY, 0),
            };
        }

        /// <summary>
        /// All <see cref="TextNoteType"/> names in the document, sorted alphabetically.
        /// </summary>
        public static List<string> FindTextNoteTypeNames(Document doc)
        {
            if (doc == null) return new List<string>();
            return new FilteredElementCollector(doc)
                .OfClass(typeof(TextNoteType))
                .Cast<TextNoteType>()
                .Select(t => t.Name)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
