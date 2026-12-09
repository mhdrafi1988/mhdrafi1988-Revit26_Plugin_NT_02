using System.Collections.Generic;

namespace Revit26_Plugin_Revised.SheetTextReplace.V001.Core.Models
{
    /// <summary>
    /// Saved state of Sheet Text Replace, kept between windows and Revit sessions in
    /// %AppData%\Revit26_Plugin_Revised\SheetTextReplace\settings.json.
    /// A file without <see cref="Version"/> (or a missing file) loads as defaults.
    /// </summary>
    public sealed class SheetTextReplaceSettings
    {
        /// <summary>
        /// Format version of the file. 1 = first version (tool 1.3.0); 2 adds <see cref="Grid"/>
        /// (tool 1.5.0). A version-1 file loads with the grid at its defaults.
        /// </summary>
        public int Version { get; set; } = CurrentVersion;

        /// <summary>The format version this build writes.</summary>
        public const int CurrentVersion = 2;

        /// <summary>The search last used (shown again when the window opens).</summary>
        public SavedSearch Last { get; set; }

        /// <summary>Recent searches, newest first, at most <see cref="MaxRecent"/>.</summary>
        public List<SavedSearch> Recent { get; set; } = new();

        /// <summary>How many recent searches are kept.</summary>
        public const int MaxRecent = 10;

        /// <summary>
        /// How the preview grid is set up (grouping, optional columns, row filter, sort). Added in
        /// format version 2; a version-1 file leaves it null and the grid opens at its defaults.
        /// </summary>
        public GridSettings Grid { get; set; }
    }

    /// <summary>
    /// Saved look of the preview grid. Every default is the grid as it was before 1.5.0: no grouping,
    /// no optional columns, no row filter, rows in the order they were read.
    /// </summary>
    public sealed class GridSettings
    {
        /// <summary>Rows grouped under a header per view.</summary>
        public bool GroupByView { get; set; }

        /// <summary>The "Matches" column is shown.</summary>
        public bool ShowMatchesColumn { get; set; }

        /// <summary>The "Size" column (lines and characters) is shown.</summary>
        public bool ShowSizeColumn { get; set; }

        /// <summary>The "Note id" column is shown.</summary>
        public bool ShowIdColumn { get; set; }

        /// <summary>Rows shown at the smaller row height.</summary>
        public bool CompactRows { get; set; }

        /// <summary>Key of the status filter chip ("All", "WillChange", "Excluded", "Skipped").</summary>
        public string StatusFilter { get; set; } = "All";

        /// <summary>Sort member path of the sorted column, or null for the read order.</summary>
        public string SortColumn { get; set; }

        /// <summary>True when <see cref="SortColumn"/> is sorted Z→A.</summary>
        public bool SortDescending { get; set; }
    }

    /// <summary>One search: the Find / Replace / Prefix / Suffix boxes and the four options.</summary>
    public sealed class SavedSearch
    {
        /// <summary>Find box.</summary>
        public string Find { get; set; } = string.Empty;

        /// <summary>Replace with box.</summary>
        public string ReplaceWith { get; set; } = string.Empty;

        /// <summary>Prefix box.</summary>
        public string Prefix { get; set; } = string.Empty;

        /// <summary>Suffix box.</summary>
        public string Suffix { get; set; } = string.Empty;

        /// <summary>Match case.</summary>
        public bool MatchCase { get; set; }

        /// <summary>Whole word.</summary>
        public bool WholeWord { get; set; }

        /// <summary>Regex.</summary>
        public bool UseRegex { get; set; }

        /// <summary>Trim spaces (on by default, as in the window).</summary>
        public bool TrimSpaces { get; set; } = true;

        /// <summary>"MEMBRANE → MEMBRANE TYPE 2 · Match case", shown in the Recent list.</summary>
        public string Label
        {
            get
            {
                var opts = new List<string>();
                if (!string.IsNullOrEmpty(Prefix)) opts.Add("prefix \"" + Prefix + "\"");
                if (!string.IsNullOrEmpty(Suffix)) opts.Add("suffix \"" + Suffix + "\"");
                if (MatchCase) opts.Add("Match case");
                if (WholeWord) opts.Add("Whole word");
                if (UseRegex) opts.Add("Regex");
                string replace = string.IsNullOrEmpty(ReplaceWith) ? "(delete)" : ReplaceWith;
                return $"{Find}  →  {replace}" + (opts.Count > 0 ? "  ·  " + string.Join(", ", opts) : string.Empty);
            }
        }

        /// <summary>True when both searches have the same boxes and options.</summary>
        public bool SameAs(SavedSearch other)
            => other != null && Find == other.Find && ReplaceWith == other.ReplaceWith && Prefix == other.Prefix
               && Suffix == other.Suffix && MatchCase == other.MatchCase && WholeWord == other.WholeWord
               && UseRegex == other.UseRegex && TrimSpaces == other.TrimSpaces;
    }
}
