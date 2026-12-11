using System.Collections.Generic;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V003.Core.Grid
{
    /// <summary>One sort column of the sections grid.</summary>
    public sealed class SortKey
    {
        /// <summary>For the settings file.</summary>
        public SortKey() { }

        /// <summary>Sort by <paramref name="column"/>, descending when <paramref name="descending"/>.</summary>
        public SortKey(string column, bool descending)
        {
            Column = column;
            Descending = descending;
        }

        /// <summary>Column name as <see cref="GridColumns"/> spells it.</summary>
        public string Column { get; set; }

        /// <summary>Largest, or last alphabetically, first.</summary>
        public bool Descending { get; set; }
    }

    /// <summary>
    /// The sections grid's column names. These are the strings the XAML puts in each column's
    /// <c>SortMemberPath</c>, so a column header and the state that filters it cannot drift apart.
    /// </summary>
    public static class GridColumns
    {
        /// <summary>Sheet number and name.</summary>
        public const string Sheet = "Sheet";

        /// <summary>Viewport detail number.</summary>
        public const string Detail = "Detail";

        /// <summary>Section view name.</summary>
        public const string Section = "Section";

        /// <summary>Section or Detail.</summary>
        public const string Type = "Type";

        /// <summary>View scale.</summary>
        public const string Scale = "Scale";

        /// <summary>Crop box active or off.</summary>
        public const string Crop = "Crop";

        /// <summary>Whether the section is placed on a sheet.</summary>
        public const string OnSheet = "OnSheet";

        /// <summary>Roofs and walls the section cuts.</summary>
        public const string Elements = "Elements";

        /// <summary>Row state.</summary>
        public const string Status = "Status";

        /// <summary>What the last run did here.</summary>
        public const string Result = "Result";

        /// <summary>No grouping.</summary>
        public const string GroupNone = "None";

        /// <summary>Every column, left to right in the default order.</summary>
        public static IReadOnlyList<string> All { get; } = new[]
        {
            Sheet, Detail, Section, Type, Scale, Crop, OnSheet, Elements, Status, Result
        };

        /// <summary>The columns the grid can group by.</summary>
        public static IReadOnlyList<string> Groupable { get; } = new[] { GroupNone, Sheet, Status, OnSheet };
    }

    /// <summary>
    /// Everything the sections grid remembers: which sections are listed at all, the column filters,
    /// the sort, the grouping and the column layout. Saved with the tool's settings, so the grid
    /// comes back the way it was left.
    /// </summary>
    public sealed class GridState
    {
        /// <summary>
        /// Whether sections already placed on a sheet are listed. A placed section appears in the
        /// grid if and only if this is true; with it false the grid lists only sections that are on
        /// no sheet, which is the quick way to find the ones a sheet-driven run could never reach.
        /// <para>
        /// True by default, so "All sections in model" means all of them. It has no effect in
        /// <c>ActiveSheet</c> mode, where every section is on the sheet by definition.
        /// </para>
        /// </summary>
        public bool IncludePlacedSections { get; set; } = true;

        /// <summary>Tick-list filters by column (Type, Crop, OnSheet, Status): the values to show.</summary>
        public Dictionary<string, HashSet<string>> TickFilters { get; set; } = new();

        /// <summary>"Contains" filters by column (Sheet, Detail, Section).</summary>
        public Dictionary<string, string> Contains { get; set; } = new();

        /// <summary>Smallest scale denominator to show; null = no limit.</summary>
        public int? ScaleMin { get; set; }

        /// <summary>Largest scale denominator to show; null = no limit.</summary>
        public int? ScaleMax { get; set; }

        /// <summary>Text looked for in every text column.</summary>
        public string Search { get; set; } = string.Empty;

        /// <summary>Sort columns, most important first; empty = sheet, then detail number.</summary>
        public List<SortKey> Sort { get; set; } = new();

        /// <summary>One of <see cref="GridColumns.Groupable"/>.</summary>
        public string GroupBy { get; set; } = GridColumns.Sheet;

        /// <summary>Columns the user has hidden.</summary>
        public List<string> HiddenColumns { get; set; } = new();

        /// <summary>Column order, left to right; empty = the default order.</summary>
        public List<string> ColumnOrder { get; set; } = new();

        /// <summary>Column widths in pixels, by column name.</summary>
        public Dictionary<string, double> ColumnWidths { get; set; } = new();

        /// <summary>
        /// Removes every column filter and the search text. The placed-sections switch, the sort,
        /// the grouping and the column layout stay — they are a layout choice, not a filter.
        /// </summary>
        public void Clear()
        {
            TickFilters.Clear();
            Contains.Clear();
            ScaleMin = ScaleMax = null;
            Search = string.Empty;
        }

        /// <summary>
        /// Replaces nulls and out-of-range values left by an older or hand-edited settings file, so a
        /// bad file never stops the tool from opening. Returns this.
        /// </summary>
        public GridState Normalize()
        {
            TickFilters ??= new Dictionary<string, HashSet<string>>();
            Contains ??= new Dictionary<string, string>();
            ColumnWidths ??= new Dictionary<string, double>();
            Search ??= string.Empty;

            Sort ??= new List<SortKey>();
            Sort.RemoveAll(k => k == null || string.IsNullOrWhiteSpace(k.Column));

            HiddenColumns ??= new List<string>();
            HiddenColumns.RemoveAll(c => string.IsNullOrWhiteSpace(c));

            ColumnOrder ??= new List<string>();
            ColumnOrder.RemoveAll(c => string.IsNullOrWhiteSpace(c));

            // A hidden tick column would leave the grid unusable, and the Status column carries the
            // reason a row is blocked, so neither can be hidden away.
            HiddenColumns.Remove(GridColumns.Status);

            if (string.IsNullOrWhiteSpace(GroupBy)) GroupBy = GridColumns.Sheet;

            if (ScaleMin.HasValue && ScaleMin.Value < 1) ScaleMin = null;
            if (ScaleMax.HasValue && ScaleMax.Value < 1) ScaleMax = null;
            if (ScaleMin.HasValue && ScaleMax.HasValue && ScaleMin.Value > ScaleMax.Value)
            {
                (ScaleMin, ScaleMax) = (ScaleMax, ScaleMin);
            }

            return this;
        }
    }
}
