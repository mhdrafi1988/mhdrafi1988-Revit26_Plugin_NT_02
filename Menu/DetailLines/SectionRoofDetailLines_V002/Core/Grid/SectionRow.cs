using System.Globalization;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V002.Core.Grid
{
    /// <summary>What a section row's state is, which decides the colour of its status chip.</summary>
    public enum SectionRowStatus
    {
        /// <summary>Nothing to report: the section can be drawn in.</summary>
        Ready,

        /// <summary>The last run drew in this section.</summary>
        Done,

        /// <summary>Worth knowing before the run — the crop box is off, or no roof is cut here.</summary>
        Note,

        /// <summary>Cannot be drawn in: owned by someone else, changed in central, or no crop box.</summary>
        Blocked
    }

    /// <summary>
    /// One section as the grid sees it. Plain data with no Revit types, so the whole grid — filtering,
    /// sorting, grouping, the status rules — runs and unit-tests without Revit.
    /// <para>
    /// The element counts and the run results are nullable on purpose: <c>null</c> means "not read
    /// yet", which the grid shows as an em dash, and is what makes the two-phase read possible. A
    /// count of 0 means the section really was read and really has none.
    /// </para>
    /// </summary>
    public sealed class SectionRow
    {
        /// <summary>Element id value of the section view. The row's identity.</summary>
        public long ViewKey { get; set; }

        /// <summary>The section view's name.</summary>
        public string ViewName { get; set; }

        /// <summary>Sheet number the section is placed on; empty when it is on no sheet.</summary>
        public string SheetNumber { get; set; }

        /// <summary>Sheet name the section is placed on; empty when it is on no sheet.</summary>
        public string SheetName { get; set; }

        /// <summary>True when a viewport places this section on a sheet.</summary>
        public bool IsOnSheet { get; set; }

        /// <summary>Viewport detail number; empty when the section is on no sheet.</summary>
        public string DetailNumber { get; set; }

        /// <summary>"Section" or "Detail".</summary>
        public string ViewTypeName { get; set; }

        /// <summary>View scale denominator; 0 when Revit would not report it.</summary>
        public int Scale { get; set; }

        /// <summary>True when the view's crop box is switched off.</summary>
        public bool CropInactive { get; set; }

        /// <summary>Why lines cannot be added to this view, or null when they can.</summary>
        public string LockReason { get; set; }

        /// <summary>Roofs this section cuts; null until the elements have been read.</summary>
        public int? RoofCount { get; set; }

        /// <summary>Walls this section cuts; null until the elements have been read.</summary>
        public int? WallCount { get; set; }

        /// <summary>Structural elements (linked walls, columns, framing) this section cuts; null until read.</summary>
        public int? StructuralCount { get; set; }

        /// <summary>Elements this section shows; null until the elements have been read.</summary>
        public int? ElementCount { get; set; }

        /// <summary>Detail lines the last run created here; null before any run.</summary>
        public int? LinesDrawn { get; set; }

        /// <summary>Roofs the last run traced here; null before any run.</summary>
        public int? RoofsCut { get; set; }

        /// <summary>Walls the last run drew a line on here; null before any run.</summary>
        public int? WallsCut { get; set; }

        /// <summary>Structural elements the last run traced here; null before any run.</summary>
        public int? StructuralCut { get; set; }

        /// <summary>Elements the last run could not use here; null before any run.</summary>
        public int? Skipped { get; set; }

        /// <summary>Lines the last run left alone because the view already had them; null before any run.</summary>
        public int? SkippedExisting { get; set; }

        /// <summary>True when lines can be added to this view.</summary>
        public bool CanDraw => string.IsNullOrEmpty(LockReason);

        /// <summary>True once the elements this section shows have been read.</summary>
        public bool ElementsRead => ElementCount.HasValue;

        /// <summary>True once a run has reported on this section.</summary>
        public bool HasResult => LinesDrawn.HasValue;

        /// <summary>"A-101 — Roof Details", or empty when the section is on no sheet.</summary>
        public string SheetLabel
        {
            get
            {
                if (!IsOnSheet) return string.Empty;
                if (string.IsNullOrWhiteSpace(SheetName)) return SheetNumber ?? string.Empty;
                return string.IsNullOrWhiteSpace(SheetNumber) ? SheetName : SheetNumber + " — " + SheetName;
            }
        }

        /// <summary>The sheet label, or "Not on a sheet" — what the Sheet group header shows.</summary>
        public string SheetGroupLabel => IsOnSheet ? SheetLabel : "Not on a sheet";

        /// <summary>"1 : 50", or "unknown" when Revit would not report the scale.</summary>
        public string ScaleText => Scale > 0
            ? "1 : " + Scale.ToString(CultureInfo.InvariantCulture)
            : "unknown";

        /// <summary>"Active" or "Off".</summary>
        public string CropText => CropInactive ? "Off" : "Active";

        /// <summary>"Yes" or "No".</summary>
        public string OnSheetText => IsOnSheet ? "Yes" : "No";

        /// <summary>"2 roof(s), 3 wall(s)", or an em dash while the elements have not been read.</summary>
        public string ElementsText => ElementsRead
            ? $"{RoofCount ?? 0} roof(s), {WallCount ?? 0} wall(s), {StructuralCount ?? 0} structural"
            : "—";

        /// <summary>What the last run did here, or empty before any run.</summary>
        public string ResultText
        {
            get
            {
                if (!HasResult) return string.Empty;
                string text = $"{LinesDrawn} line(s) · {RoofsCut ?? 0} roof(s), {WallsCut ?? 0} wall(s), {StructuralCut ?? 0} structural";
                if ((SkippedExisting ?? 0) > 0) text += $" · {SkippedExisting} already there";
                if ((Skipped ?? 0) > 0) text += $" · {Skipped} skipped";
                return text;
            }
        }

        /// <summary>
        /// The row's state. Blocked wins over everything, then a finished run, then a warning worth
        /// seeing before the run.
        /// </summary>
        public SectionRowStatus Status
        {
            get
            {
                if (!CanDraw) return SectionRowStatus.Blocked;
                if (HasResult) return SectionRowStatus.Done;
                if (CropInactive) return SectionRowStatus.Note;
                if (ElementsRead && (RoofCount ?? 0) == 0) return SectionRowStatus.Note;
                return SectionRowStatus.Ready;
            }
        }

        /// <summary>Short status text for the chip in the grid.</summary>
        public string StatusText => Status switch
        {
            SectionRowStatus.Blocked => "Blocked",
            SectionRowStatus.Done => (LinesDrawn ?? 0) > 0 ? "Drawn" : "Nothing to draw",
            SectionRowStatus.Note => CropInactive ? "Crop off" : "No roof cut",
            _ => ElementsRead ? "Ready" : "Not read yet"
        };

        /// <summary>The whole story behind <see cref="StatusText"/>, shown as the chip's tooltip.</summary>
        public string StatusDetail => Status switch
        {
            SectionRowStatus.Blocked => $"Cannot draw here — {LockReason}.",
            SectionRowStatus.Done => (LinesDrawn ?? 0) > 0
                ? $"The last run drew {LinesDrawn} line(s) in this section."
                : "The last run found nothing to draw in this section.",
            SectionRowStatus.Note when CropInactive =>
                "The crop box is switched off. The run uses the crop box as its extent, so the view may "
                + "show more than the lines cover.",
            SectionRowStatus.Note =>
                "No roof is cut by this section, so there is no profile to trace here.",
            _ => ElementsRead
                ? "Ready to draw in."
                : "Tick this section to read what it cuts."
        };
    }
}
