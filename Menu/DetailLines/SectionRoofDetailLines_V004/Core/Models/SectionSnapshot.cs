using Revit26_Plugin_Revised.Shared.Models;
using System.Collections.Generic;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Models
{
    /// <summary>One section view the run can cover, as read from the model.</summary>
    public sealed class SectionTarget
    {
        /// <summary>Element id of the section view.</summary>
        public long ViewKey { get; set; }

        /// <summary>The view's name.</summary>
        public string ViewName { get; set; } = string.Empty;

        /// <summary>Detail number of its viewport on the sheet, or empty when it is not on one.</summary>
        public string DetailNumber { get; set; } = string.Empty;

        /// <summary>Number of the sheet it is placed on, or empty when it is on none.</summary>
        public string SheetNumber { get; set; } = string.Empty;

        /// <summary>Name of the sheet it is placed on, or empty when it is on none.</summary>
        public string SheetName { get; set; } = string.Empty;

        /// <summary>True when a viewport places this section on a sheet.</summary>
        public bool IsOnSheet { get; set; }

        /// <summary>"Section" or "Detail".</summary>
        public string ViewTypeName { get; set; } = string.Empty;

        /// <summary>The view's scale denominator (0 when Revit cannot give one).</summary>
        public int Scale { get; set; }

        /// <summary>True when the view's crop box is switched off, so more may be visible in it
        /// than the crop box describes.</summary>
        public bool CropInactive { get; set; }

        /// <summary>
        /// Roofs visible in this section, from the host model and every link; null until the
        /// elements have been read. See <see cref="ElementCount"/>.
        /// </summary>
        public int? RoofCount { get; set; }

        /// <summary>Walls visible in this section; null until the elements have been read.</summary>
        public int? WallCount { get; set; }

        /// <summary>
        /// Every element visible in this section, or null when the elements have not been read yet.
        /// <para>
        /// The tool reads a section's contents only for the sections that are ticked, because the
        /// read costs a Revit collector per section plus a bounding-box test per element per loaded
        /// link — affordable for one sheet, not for every section in a large model. Null means "not
        /// read yet" and shows as an em dash; 0 means the section was read and shows nothing.
        /// </para>
        /// </summary>
        public int? ElementCount { get; set; }

        /// <summary>Why nothing can be drawn in this view — it or its sheet is owned by someone
        /// else, or it changed in central — or null when it can be drawn in.</summary>
        public string LockReason { get; set; }

        /// <summary>True when this view can take lines.</summary>
        public bool CanDraw => LockReason == null;

        /// <summary>True once the elements this section shows have been read.</summary>
        public bool ElementsRead => ElementCount.HasValue;

        /// <summary>
        /// This target as the grid sees it. The grid works on Revit-free
        /// <see cref="Grid.SectionRow"/> rows so its filtering, sorting and status rules can be unit
        /// tested; this is the one place the two meet.
        /// </summary>
        public Grid.SectionRow ToRow() => new()
        {
            ViewKey = ViewKey,
            ViewName = ViewName,
            SheetNumber = SheetNumber,
            SheetName = SheetName,
            IsOnSheet = IsOnSheet,
            DetailNumber = DetailNumber,
            ViewTypeName = ViewTypeName,
            Scale = Scale,
            CropInactive = CropInactive,
            LockReason = LockReason,
            RoofCount = RoofCount,
            WallCount = WallCount,
            ElementCount = ElementCount
        };
    }

    /// <summary>One element visible in one section view, for the list and the export.</summary>
    public sealed class VisibleElementRow
    {
        /// <summary>Which element, and which document it is in.</summary>
        public ElementKey Key { get; set; }

        /// <summary>Its type, and the document the type is in.</summary>
        public TypeKey Type { get; set; }

        /// <summary>"Host model", or the link instance's name.</summary>
        public string SourceLabel { get; set; } = string.Empty;

        /// <summary>Where the element comes from.</summary>
        public ElementSourceKind Source { get; set; }

        /// <summary>Its category's name, or "(no category)".</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Its family's name; for system families, its category's name — the way Revit's
        /// own Project Browser groups them.</summary>
        public string FamilyName { get; set; } = string.Empty;

        /// <summary>Its type's name.</summary>
        public string TypeName { get; set; } = string.Empty;

        /// <summary>What the tool can do with it.</summary>
        public ElementRole Role { get; set; }

        /// <summary>Element id of the section view it is visible in.</summary>
        public long ViewKey { get; set; }

        /// <summary>That view's name.</summary>
        public string ViewName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The model as read when the window opened or was last refreshed: the sections on offer and
    /// every element visible in them, with the line styles the project has.
    /// </summary>
    public sealed class ModelSnapshot
    {
        /// <summary>Sections the run can cover, in sheet order.</summary>
        public List<SectionTarget> Sections { get; set; } = new();

        /// <summary>How those sections were chosen.</summary>
        public SectionSourceKind SectionSource { get; set; }

        /// <summary>Number and name of the sheet the sections came from, or empty.</summary>
        public string SheetLabel { get; set; } = string.Empty;

        /// <summary>Every element visible in every section read, one row per element per view.</summary>
        public List<VisibleElementRow> Elements { get; set; } = new();

        /// <summary>Names of the project's detail line styles, for the two style pickers.</summary>
        public List<string> LineStyleNames { get; set; } = new();

        /// <summary>Names of the project's filled region types, for the annotation picker.</summary>
        public List<string> FilledRegionTypeNames { get; set; } = new();

        /// <summary>Names of the project's text note types, for the type picker.</summary>
        public List<string> TextNoteTypeNames { get; set; } = new();

        /// <summary>Links that are loaded but could not be read, with the reason.</summary>
        public List<LogEntry> Notes { get; set; } = new();
    }

    /// <summary>What one run did, for the log and the header cards.</summary>
    public sealed class RunReport
    {
        /// <summary>Sections the run covered.</summary>
        public int SectionsDone { get; set; }

        /// <summary>Roofs whose cut profile was traced.</summary>
        public int RoofsDrawn { get; set; }

        /// <summary>Walls that got a line.</summary>
        public int WallsDrawn { get; set; }

        /// <summary>Structural columns/framing whose cut profile was traced.</summary>
        public int StructuralDrawn { get; set; }

        /// <summary>Text notes created across all sections.</summary>
        public int TextNotesCreated { get; set; }

        /// <summary>Filled regions created across all sections.</summary>
        public int FilledRegionsCreated { get; set; }

        /// <summary>Detail lines created.</summary>
        public int LinesCreated { get; set; }

        /// <summary>Lines left out because the view already had the same line.</summary>
        public int LinesSkippedExisting { get; set; }

        /// <summary>Elements the section did not actually cut, or whose geometry could not be read.</summary>
        public int ElementsSkipped { get; set; }

        /// <summary>Lines per section, keyed by view id, for the per-section status.</summary>
        public Dictionary<long, int> LinesByView { get; } = new();

        /// <summary>
        /// What the run did in each section, keyed by view id, so the grid's Result column can
        /// report per row rather than only per run.
        /// </summary>
        public Dictionary<long, ViewResult> ResultByView { get; } = new();

        /// <summary>Log lines the run produced.</summary>
        public List<LogEntry> Details { get; } = new();
    }

    /// <summary>What one run did in one section view.</summary>
    public sealed class ViewResult
    {
        /// <summary>Detail lines created in this view.</summary>
        public int LinesCreated { get; set; }

        /// <summary>Roofs whose cut profile was traced here.</summary>
        public int RoofsCut { get; set; }

        /// <summary>Walls that got a line here.</summary>
        public int WallsCut { get; set; }

        /// <summary>Structural elements that got lines here.</summary>
        public int StructuralCut { get; set; }

        /// <summary>Text notes created in this view.</summary>
        public int TextNotesCreated { get; set; }

        /// <summary>Filled regions created in this view.</summary>
        public int FilledRegionsCreated { get; set; }

        /// <summary>Lines left out because this view already had the same line.</summary>
        public int SkippedExisting { get; set; }

        /// <summary>Elements in this view that could not be used.</summary>
        public int Skipped { get; set; }
    }
}
