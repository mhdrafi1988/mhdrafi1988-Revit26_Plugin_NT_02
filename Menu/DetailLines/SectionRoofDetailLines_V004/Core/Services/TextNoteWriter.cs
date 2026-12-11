using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Services
{
    /// <summary>
    /// Entry for a single text note slot: its text, whether it is enabled, and its position.
    /// </summary>
    public readonly struct TextNoteSlot
    {
        public string Text { get; }
        public bool Enabled { get; }
        public TextNotePosition Position { get; }

        public TextNoteSlot(string text, bool enabled, TextNotePosition position)
        {
            Text = text;
            Enabled = enabled;
            Position = position;
        }
    }

    /// <summary>
    /// Places up to three user-supplied text notes in a section view,
    /// each at a user-chosen position relative to the crop box.
    /// </summary>
    public sealed class TextNoteWriter
    {
        private const double MmToFeet = 1.0 / 304.8;
        private const double InsetMm = 10.0;
        private const double NudgeStepMm = 8.0;
        private const int MaxNudges = 20;
        private const double BoxPadMm = 15.0;

        /// <summary>
        /// Creates text notes for each enabled, non-empty slot.
        /// Returns the number of text notes created.
        /// </summary>
        public int Write(Document doc, View view, SectionFrame frame,
            TextNoteSlot[] slots, Action<string> onWarning)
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

            double inset = InsetMm * MmToFeet;
            double nudgeStep = NudgeStepMm * MmToFeet;
            double boxPad = BoxPadMm * MmToFeet;

            int created = 0;
            foreach (var slot in slots)
            {
                if (!slot.Enabled || string.IsNullOrWhiteSpace(slot.Text))
                    continue;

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
                    created++;
                }
                catch (Exception ex)
                {
                    onWarning?.Invoke($"Text note '{slot.Text}' failed: {ex.Message}");
                }
            }

            return created;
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
    }
}
