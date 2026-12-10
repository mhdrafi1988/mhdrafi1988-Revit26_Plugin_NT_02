using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V003.Core.Services
{
    /// <summary>
    /// Places up to three user-supplied text notes in a section view, stacked vertically
    /// near the top-left corner of the crop box, with collision avoidance.
    /// </summary>
    public sealed class TextNoteWriter
    {
        private const double MmToFeet = 1.0 / 304.8;
        private const double InsetMm = 10.0;
        private const double StackGapMm = 5.0;
        private const double NudgeStepMm = 8.0;
        private const int MaxNudges = 20;
        private const double BoxPadMm = 15.0;

        /// <summary>
        /// Creates text notes for every non-empty string in <paramref name="texts"/>.
        /// Returns the number of text notes created.
        /// </summary>
        public int Write(Document doc, View view, SectionFrame frame,
            string[] texts, Action<string> onWarning)
        {
            if (doc == null || view == null || frame == null) return 0;

            string[] lines = texts?.Where(t => !string.IsNullOrWhiteSpace(t)).ToArray()
                ?? Array.Empty<string>();
            if (lines.Length == 0) return 0;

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
            double gap = StackGapMm * MmToFeet;
            double nudgeStep = NudgeStepMm * MmToFeet;
            double boxPad = BoxPadMm * MmToFeet;

            // Start near the top-left of the crop box, in box coordinates.
            double startX = frame.BoxMin.X + inset;
            double startY = frame.BoxMax.Y - inset;

            int created = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                double y = startY - i * (gap + boxPad);
                XYZ boxPt = new XYZ(startX, y, 0);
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
                    TextNote.Create(doc, view.Id, finalPos, lines[i], noteType.Id);
                    created++;
                }
                catch (Exception ex)
                {
                    onWarning?.Invoke($"Text note '{lines[i]}' failed: {ex.Message}");
                }
            }

            return created;
        }
    }
}
