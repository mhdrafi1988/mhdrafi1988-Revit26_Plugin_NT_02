using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Models;
using Revit26_Plugin_Revised.Shared.Models;
using Revit26_Plugin_Revised.Shared.Services;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Services
{
    /// <summary>
    /// Reads everything the window shows — the sections on offer, what each one cuts or shows, and
    /// the project's line styles — into one <see cref="ModelSnapshot"/>. Read-only: no transaction
    /// is opened, so it is safe to call whenever Revit gives an API context.
    /// <para>
    /// The read is in two phases, because reading a section's contents costs a Revit collector for
    /// the host plus a bounding-box test per element per loaded link. V001 paid that for every
    /// section it offered, which is fine for one sheet's half-dozen and would hang the window on a
    /// model with hundreds. <see cref="ReadSections"/> lists the sections and nothing else;
    /// <see cref="ReadElements"/> then fills in the contents of the sections that are actually
    /// ticked. <see cref="Read"/> does both at once, which is what
    /// <see cref="SectionSourceKind.ActiveSheet"/> still uses.
    /// </para>
    /// </summary>
    public sealed class ModelReader
    {
        private readonly VisibleElementCollector _visible = new();

        /// <summary>
        /// Phase 1: the sections <paramref name="source"/> offers, with no element read at all, so
        /// the window opens at the same speed whatever the model holds. Element counts are left
        /// null, meaning "not read yet".
        /// </summary>
        public ModelSnapshot ReadSections(
            Document doc, UIDocument uiDoc, View activeView, SectionSourceKind source)
        {
            if (doc == null) throw new ArgumentNullException(nameof(doc));

            var snapshot = new ModelSnapshot();
            snapshot.Sections = SheetSectionCollector.CollectFor(
                doc, uiDoc, activeView, source, out SectionSourceKind actual, out string sheetLabel);
            snapshot.SectionSource = actual;
            snapshot.SheetLabel = sheetLabel;
            snapshot.LineStyleNames = SectionDetailLineWriter.GetLineStyleNames(doc);
            snapshot.FilledRegionTypeNames = FilledRegionWriter.FindFilledRegionTypeNames(doc);
            snapshot.TextNoteTypeNames = TextNoteWriter.FindTextNoteTypeNames(doc);

            // A view with no crop box cannot be drawn in, and that is cheap to find out, so it is
            // settled in phase 1 rather than leaving the row to look ready until it is ticked.
            foreach (SectionTarget target in snapshot.Sections)
            {
                if (doc.GetElement(new ElementId(target.ViewKey)) is not ViewSection view) continue;
                if (SectionFrame.Create(view) == null)
                    target.LockReason ??= "Revit gives no crop box for this view";
            }

            if (snapshot.Sections.Count == 0)
                snapshot.Notes.Add(new LogEntry(LogLevel.Warning, NothingFound(actual)));

            return snapshot;
        }

        /// <summary>
        /// Phase 2: reads what each section in <paramref name="targets"/> shows, filling its counts
        /// and returning the element rows. Honours the tool's cancellation, so a long read can be
        /// stopped from the window's Cancel button.
        /// </summary>
        /// <param name="doc">The document the sections live in.</param>
        /// <param name="targets">The sections to read — normally the ticked ones.</param>
        /// <param name="notes">Collects a note per link that is loaded but could not be read.</param>
        /// <returns>One row per element per section read.</returns>
        public List<VisibleElementRow> ReadElements(
            Document doc, IEnumerable<SectionTarget> targets, List<LogEntry> notes)
        {
            if (doc == null) throw new ArgumentNullException(nameof(doc));

            var rows = new List<VisibleElementRow>();
            if (targets == null) return rows;

            foreach (SectionTarget target in targets)
            {
                if (target == null) continue;
                ToolCancellation.CheckCurrent();

                if (doc.GetElement(new ElementId(target.ViewKey)) is not ViewSection view) continue;

                SectionFrame frame = SectionFrame.Create(view);
                if (frame == null)
                {
                    target.LockReason ??= "Revit gives no crop box for this view";
                    continue;
                }

                List<VisibleElementRow> read = _visible.Collect(doc, frame, notes ?? new List<LogEntry>());
                rows.AddRange(read);

                target.ElementCount = read.Count;
                target.RoofCount = Count(read, ElementRole.Roof);
                target.WallCount = Count(read, ElementRole.Wall);
            }

            return rows;
        }

        /// <summary>
        /// Both phases in one call: lists the sections and reads every one of them. This is what
        /// <see cref="SectionSourceKind.ActiveSheet"/> uses, where a sheet holds few enough sections
        /// that reading them all up front is what the user wants — it keeps V001's behaviour, counts
        /// and element tree filled in the moment the window opens.
        /// </summary>
        public ModelSnapshot Read(
            Document doc, UIDocument uiDoc, View activeView, SectionSourceKind source)
        {
            ModelSnapshot snapshot = ReadSections(doc, uiDoc, activeView, source);
            snapshot.Elements.AddRange(ReadElements(doc, snapshot.Sections, snapshot.Notes));
            return snapshot;
        }

        /// <summary>Why a source came back with nothing, in the words that say what to do next.</summary>
        private static string NothingFound(SectionSourceKind source) => source switch
        {
            SectionSourceKind.AllInModel =>
                "This model has no section or detail views to draw in. Create a section first.",
            SectionSourceKind.CurrentSelection =>
                "Nothing in the current selection is a section or detail view. Select the sections — or the "
                + "sheets holding them — in the Project Browser, then press Refresh.",
            SectionSourceKind.ActiveViewOnly =>
                "The active view is not a section, and it is on no sheet. Switch the source to "
                + "\"All sections in model\", or open a sheet.",
            _ =>
                "No section views were found on this sheet. Put the sections on the sheet first, or switch "
                + "the source to \"All sections in model\"."
        };

        private static int Count(List<VisibleElementRow> rows, ElementRole role)
            => rows.Count(row => row.Role == role);
    }
}
