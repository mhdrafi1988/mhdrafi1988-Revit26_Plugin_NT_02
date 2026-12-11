using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Grid
{
    /// <summary>How many sections a listing shows, and how many it leaves out.</summary>
    /// <param name="Listed">Rows the grid shows.</param>
    /// <param name="PlacedHidden">
    /// Rows left out only because they are on a sheet and the placed-sections switch is off.
    /// </param>
    /// <param name="FilteredOut">Rows left out by the column filters or the search.</param>
    public readonly record struct ListingCount(int Listed, int PlacedHidden, int FilteredOut);

    /// <summary>
    /// Filters, sorts and groups the sections grid. No Revit types, so every rule here runs and
    /// unit-tests without Revit.
    /// </summary>
    public static class GridQuery
    {
        /// <summary>Text shown for an empty value in tick-list filters.</summary>
        public const string NoValue = "(none)";

        /// <summary>
        /// Text of <paramref name="row"/> in column <paramref name="column"/>, as the filters and the
        /// natural sort see it; <see cref="NoValue"/> when it is empty.
        /// </summary>
        public static string Value(SectionRow row, string column)
        {
            if (row == null) return NoValue;

            string text = column switch
            {
                GridColumns.Sheet => row.SheetLabel,
                GridColumns.Detail => row.DetailNumber,
                GridColumns.Section => row.ViewName,
                GridColumns.Type => row.ViewTypeName,
                GridColumns.Scale => row.ScaleText,
                GridColumns.Crop => row.CropText,
                GridColumns.OnSheet => row.OnSheetText,
                GridColumns.Elements => row.ElementsText,
                GridColumns.Status => row.StatusText,
                GridColumns.Result => row.ResultText,
                _ => null
            };
            return string.IsNullOrEmpty(text) ? NoValue : text;
        }

        /// <summary>
        /// The rows the grid shows: those that pass the placed-sections switch, then every column
        /// filter and the search, in sort order.
        /// </summary>
        public static IReadOnlyList<SectionRow> Apply(IEnumerable<SectionRow> rows, GridState st)
        {
            if (rows == null) return new List<SectionRow>();
            st ??= new GridState();

            IEnumerable<SectionRow> query = rows.Where(r => r != null && Lists(r, st) && Passes(r, st));

            IOrderedEnumerable<SectionRow> ordered = null;
            foreach (SortKey key in st.Sort ?? new List<SortKey>())
            {
                if (key == null || string.IsNullOrWhiteSpace(key.Column)) continue;
                IComparer<SectionRow> comparer = Comparer(key.Column);
                ordered = ordered == null
                    ? (key.Descending ? query.OrderByDescending(r => r, comparer) : query.OrderBy(r => r, comparer))
                    : (key.Descending ? ordered.ThenByDescending(r => r, comparer) : ordered.ThenBy(r => r, comparer));
            }

            // Default order, and the tie-break under any explicit sort: sheet, then detail number,
            // then name — which is the order the sheet itself reads in.
            ordered = ordered == null
                ? query.OrderBy(r => r, Comparer(GridColumns.Sheet))
                       .ThenBy(r => r, Comparer(GridColumns.Detail))
                       .ThenBy(r => r, Comparer(GridColumns.Section))
                : ordered.ThenBy(r => r, Comparer(GridColumns.Sheet))
                         .ThenBy(r => r, Comparer(GridColumns.Detail))
                         .ThenBy(r => r, Comparer(GridColumns.Section));

            return ordered.ToList();
        }

        /// <summary>
        /// How many sections are listed, how many are hidden only because they are on a sheet, and
        /// how many the column filters left out — what the count line under the grid reads from.
        /// </summary>
        public static ListingCount Count(IEnumerable<SectionRow> rows, GridState st)
        {
            if (rows == null) return new ListingCount(0, 0, 0);
            st ??= new GridState();

            int listed = 0, placedHidden = 0, filteredOut = 0;
            foreach (SectionRow row in rows)
            {
                if (row == null) continue;
                if (!Lists(row, st)) { placedHidden++; continue; }
                if (!Passes(row, st)) { filteredOut++; continue; }
                listed++;
            }
            return new ListingCount(listed, placedHidden, filteredOut);
        }

        /// <summary>
        /// The group header a row belongs under for <paramref name="groupBy"/>; null when nothing is
        /// grouped, which is what tells the view model to add no group description.
        /// </summary>
        public static string GroupKey(SectionRow row, string groupBy)
        {
            if (row == null || string.IsNullOrWhiteSpace(groupBy) || groupBy == GridColumns.GroupNone) return null;
            return groupBy switch
            {
                GridColumns.Sheet => row.SheetGroupLabel,
                GridColumns.Status => row.StatusText,
                GridColumns.OnSheet => row.IsOnSheet ? "On a sheet" : "Not on a sheet",
                _ => null
            };
        }

        /// <summary>
        /// The distinct values of <paramref name="column"/>, for a tick-list filter pop-up. Built from
        /// the rows the placed-sections switch lists, so the pop-up never offers a value that cannot
        /// appear.
        /// </summary>
        public static IReadOnlyList<string> DistinctValues(IEnumerable<SectionRow> rows, GridState st, string column)
            => (rows ?? Enumerable.Empty<SectionRow>())
                .Where(r => r != null && Lists(r, st ?? new GridState()))
                .Select(r => Value(r, column))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(v => v, Comparer<string>.Create(Natural))
                .ToList();

        /// <summary>
        /// How many filters are on: each column filter, the scale range and the search. The
        /// placed-sections switch is counted too when it is hiding something, since it is the one
        /// that can make a section vanish from the list entirely.
        /// </summary>
        public static int ActiveFilterCount(GridState st)
        {
            if (st == null) return 0;
            int count = 0;
            if (!st.IncludePlacedSections) count++;
            if (st.TickFilters != null) count += st.TickFilters.Count(f => f.Value != null && f.Value.Count > 0);
            if (st.Contains != null) count += st.Contains.Count(f => !string.IsNullOrWhiteSpace(f.Value));
            if (st.ScaleMin.HasValue || st.ScaleMax.HasValue) count++;
            if (!string.IsNullOrWhiteSpace(st.Search)) count++;
            return count;
        }

        /// <summary>
        /// The placed-sections switch, applied before every other filter: a section on a sheet is
        /// listed if and only if <see cref="GridState.IncludePlacedSections"/> is true.
        /// </summary>
        private static bool Lists(SectionRow row, GridState st) => st.IncludePlacedSections || !row.IsOnSheet;

        private static bool Passes(SectionRow r, GridState st)
        {
            if (st.TickFilters != null)
            {
                foreach (KeyValuePair<string, HashSet<string>> filter in st.TickFilters)
                {
                    if (filter.Value != null && filter.Value.Count > 0
                        && !filter.Value.Contains(Value(r, filter.Key)))
                        return false;
                }
            }

            if (st.Contains != null)
            {
                foreach (KeyValuePair<string, string> filter in st.Contains)
                {
                    if (!string.IsNullOrWhiteSpace(filter.Value)
                        && Value(r, filter.Key).IndexOf(filter.Value.Trim(), StringComparison.OrdinalIgnoreCase) < 0)
                        return false;
                }
            }

            // A view whose scale Revit will not report (0) is outside any range the user set, rather
            // than inside every one of them.
            if (st.ScaleMin.HasValue && (r.Scale <= 0 || r.Scale < st.ScaleMin.Value)) return false;
            if (st.ScaleMax.HasValue && (r.Scale <= 0 || r.Scale > st.ScaleMax.Value)) return false;

            if (!string.IsNullOrWhiteSpace(st.Search))
            {
                string needle = st.Search.Trim();
                bool hit = new[]
                {
                    r.ViewName, r.DetailNumber, r.SheetNumber, r.SheetName, r.ViewTypeName,
                    r.ScaleText, r.StatusText, r.StatusDetail, r.ResultText, r.LockReason
                }.Any(t => !string.IsNullOrEmpty(t) && t.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0);
                if (!hit) return false;
            }

            return true;
        }

        private static IComparer<SectionRow> Comparer(string column) => column switch
        {
            // A section on no sheet sorts after every placed one, whichever way the column is sorted
            // by name, so the "Not on a sheet" block stays together.
            GridColumns.Sheet => Comparer<SectionRow>.Create((a, b) =>
            {
                int byPlaced = (a.IsOnSheet ? 0 : 1).CompareTo(b.IsOnSheet ? 0 : 1);
                return byPlaced != 0 ? byPlaced : Natural(a.SheetLabel, b.SheetLabel);
            }),
            GridColumns.Scale => Comparer<SectionRow>.Create((a, b) =>
            {
                // An unknown scale (0) sorts last rather than first.
                int ia = a.Scale > 0 ? a.Scale : int.MaxValue;
                int ib = b.Scale > 0 ? b.Scale : int.MaxValue;
                return ia.CompareTo(ib);
            }),
            GridColumns.Status => Comparer<SectionRow>.Create((a, b) => a.Status.CompareTo(b.Status)),
            GridColumns.OnSheet => Comparer<SectionRow>.Create((a, b) =>
                (a.IsOnSheet ? 0 : 1).CompareTo(b.IsOnSheet ? 0 : 1)),
            GridColumns.Elements => Comparer<SectionRow>.Create((a, b) =>
            {
                int byRoof = Nullable.Compare(a.RoofCount, b.RoofCount);
                return byRoof != 0 ? byRoof : Nullable.Compare(a.WallCount, b.WallCount);
            }),
            GridColumns.Result => Comparer<SectionRow>.Create((a, b) =>
                Nullable.Compare(a.LinesDrawn, b.LinesDrawn)),
            _ => Comparer<SectionRow>.Create((a, b) => Natural(Value(a, column), Value(b, column)))
        };

        /// <summary>Text compare that reads digit runs as numbers, so "2" comes before "10".</summary>
        private static int Natural(string a, string b)
        {
            a ??= string.Empty;
            b ??= string.Empty;
            int i = 0, j = 0;
            while (i < a.Length && j < b.Length)
            {
                if (char.IsDigit(a[i]) && char.IsDigit(b[j]))
                {
                    int si = i, sj = j;
                    while (i < a.Length && char.IsDigit(a[i])) i++;
                    while (j < b.Length && char.IsDigit(b[j])) j++;
                    string na = a.Substring(si, i - si).TrimStart('0');
                    string nb = b.Substring(sj, j - sj).TrimStart('0');
                    if (na.Length != nb.Length) return na.Length.CompareTo(nb.Length);
                    int byDigits = string.CompareOrdinal(na, nb);
                    if (byDigits != 0) return byDigits;
                }
                else
                {
                    int byChar = char.ToUpperInvariant(a[i]).CompareTo(char.ToUpperInvariant(b[j]));
                    if (byChar != 0) return byChar;
                    i++;
                    j++;
                }
            }
            return (a.Length - i).CompareTo(b.Length - j);
        }

        /// <summary>Scale text as a filter range reads it, e.g. "1 : 50" or "50" → 50; 0 when unusable.</summary>
        public static int ParseScale(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            string digits = new string(text.Where(char.IsDigit).ToArray());
            if (digits.Length == 0) return 0;

            // "1 : 50" carries a leading 1 that is not part of the denominator.
            int colon = text.IndexOf(':');
            if (colon >= 0)
            {
                string after = new string(text.Substring(colon + 1).Where(char.IsDigit).ToArray());
                if (after.Length > 0) digits = after;
            }

            return int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : 0;
        }
    }
}
