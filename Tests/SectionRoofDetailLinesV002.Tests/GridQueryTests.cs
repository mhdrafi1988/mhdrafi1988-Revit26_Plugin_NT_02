using Revit26_Plugin_Revised.SectionRoofDetailLines.V002.Core.Grid;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace SectionRoofDetailLinesV002.Tests
{
    /// <summary>
    /// The sections grid engine: the placed-sections listing switch, the column filters, the search,
    /// the natural sort and the counts the line under the grid reads.
    /// </summary>
    public class GridQueryTests
    {
        /// <summary>Four sections: two on A-101, one on A-102, one on no sheet.</summary>
        private static List<SectionRow> Sample() => new()
        {
            new SectionRow
            {
                ViewKey = 1, ViewName = "Section 1", SheetNumber = "A-101", SheetName = "Roof Details",
                IsOnSheet = true, DetailNumber = "2", ViewTypeName = "Section", Scale = 50
            },
            new SectionRow
            {
                ViewKey = 2, ViewName = "Section 10", SheetNumber = "A-101", SheetName = "Roof Details",
                IsOnSheet = true, DetailNumber = "10", ViewTypeName = "Detail", Scale = 20
            },
            new SectionRow
            {
                ViewKey = 3, ViewName = "Parapet A", SheetNumber = "A-102", SheetName = "Parapets",
                IsOnSheet = true, DetailNumber = "1", ViewTypeName = "Section", Scale = 10,
                CropInactive = true
            },
            new SectionRow
            {
                ViewKey = 4, ViewName = "Gutter detail", ViewTypeName = "Section", Scale = 5,
                LockReason = "owned by another user"
            }
        };

        private static long[] Keys(IEnumerable<SectionRow> rows) => rows.Select(r => r.ViewKey).ToArray();

        // ── The placed-sections listing switch ────────────────────────────────

        [Fact]
        public void IncludePlacedSections_ticked_lists_placed_and_unplaced()
        {
            var state = new GridState { IncludePlacedSections = true };

            IReadOnlyList<SectionRow> shown = GridQuery.Apply(Sample(), state);

            Assert.Equal(4, shown.Count);
        }

        [Fact]
        public void IncludePlacedSections_unticked_lists_only_sections_on_no_sheet()
        {
            var state = new GridState { IncludePlacedSections = false };

            IReadOnlyList<SectionRow> shown = GridQuery.Apply(Sample(), state);

            Assert.Equal(new long[] { 4 }, Keys(shown));
        }

        [Fact]
        public void Count_separates_placed_hidden_from_filtered_out()
        {
            var state = new GridState { IncludePlacedSections = false, Search = "nothing matches this" };

            ListingCount counted = GridQuery.Count(Sample(), state);

            Assert.Equal(0, counted.Listed);
            Assert.Equal(3, counted.PlacedHidden);   // the three on a sheet
            Assert.Equal(1, counted.FilteredOut);    // the unplaced one, which the search then dropped
        }

        [Fact]
        public void Unticked_switch_plus_a_sheet_filter_yields_nothing_not_placed_rows()
        {
            // The switch is applied before the column filters, so a sheet filter cannot bring a
            // placed section back into a list that is meant to hold only unplaced ones.
            var state = new GridState { IncludePlacedSections = false };
            state.Contains[GridColumns.Sheet] = "A-101";

            Assert.Empty(GridQuery.Apply(Sample(), state));
        }

        [Fact]
        public void DistinctValues_offers_only_values_the_switch_lists()
        {
            var state = new GridState { IncludePlacedSections = false };

            IReadOnlyList<string> values = GridQuery.DistinctValues(Sample(), state, GridColumns.OnSheet);

            Assert.Equal(new[] { "No" }, values);
        }

        // ── Column filters and the search ─────────────────────────────────────

        [Fact]
        public void Contains_filter_matches_part_of_a_value_ignoring_case()
        {
            var state = new GridState();
            state.Contains[GridColumns.Section] = "gutter";

            Assert.Equal(new long[] { 4 }, Keys(GridQuery.Apply(Sample(), state)));
        }

        [Fact]
        public void Tick_filter_keeps_only_the_values_ticked()
        {
            var state = new GridState();
            state.TickFilters[GridColumns.Type] = new HashSet<string> { "Detail" };

            Assert.Equal(new long[] { 2 }, Keys(GridQuery.Apply(Sample(), state)));
        }

        [Fact]
        public void Scale_range_keeps_the_scales_inside_it()
        {
            var state = new GridState { ScaleMin = 10, ScaleMax = 50 };

            Assert.Equal(new long[] { 1, 2, 3 }, Keys(GridQuery.Apply(Sample(), state)).OrderBy(k => k).ToArray());
        }

        [Fact]
        public void Search_looks_across_every_column()
        {
            var state = new GridState { Search = "Parapets" }; // the sheet name, not the view name

            Assert.Equal(new long[] { 3 }, Keys(GridQuery.Apply(Sample(), state)));
        }

        [Fact]
        public void ActiveFilterCount_counts_the_switch_the_filters_and_the_search()
        {
            var state = new GridState { IncludePlacedSections = false, Search = "x", ScaleMin = 10 };
            state.Contains[GridColumns.Section] = "a";
            state.TickFilters[GridColumns.Type] = new HashSet<string> { "Section" };

            Assert.Equal(5, GridQuery.ActiveFilterCount(state));
        }

        [Fact]
        public void ActiveFilterCount_ignores_an_empty_filter()
        {
            var state = new GridState();
            state.Contains[GridColumns.Section] = "   ";
            state.TickFilters[GridColumns.Type] = new HashSet<string>();

            Assert.Equal(0, GridQuery.ActiveFilterCount(state));
        }

        // ── Sorting ───────────────────────────────────────────────────────────

        [Fact]
        public void Default_order_is_sheet_then_detail_number_then_name()
        {
            // A-101 before A-102, unplaced last; and inside A-101 detail 2 before detail 10,
            // because the detail number is read as a number, not as text.
            Assert.Equal(new long[] { 1, 2, 3, 4 }, Keys(GridQuery.Apply(Sample(), new GridState())));
        }

        [Fact]
        public void Natural_sort_reads_digit_runs_as_numbers()
        {
            var rows = new List<SectionRow>
            {
                new() { ViewKey = 1, ViewName = "Section 10" },
                new() { ViewKey = 2, ViewName = "Section 2" },
                new() { ViewKey = 3, ViewName = "Section 1" }
            };
            var state = new GridState { Sort = new List<SortKey> { new() { Column = GridColumns.Section } } };

            Assert.Equal(new long[] { 3, 2, 1 }, Keys(GridQuery.Apply(rows, state)));
        }

        [Fact]
        public void Descending_sort_turns_the_column_round()
        {
            var state = new GridState
            {
                Sort = new List<SortKey> { new() { Column = GridColumns.Scale, Descending = true } }
            };

            Assert.Equal(new long[] { 1, 2, 3, 4 }, Keys(GridQuery.Apply(Sample(), state)));
        }

        [Fact]
        public void Second_sort_column_breaks_the_first_ones_ties()
        {
            var state = new GridState
            {
                Sort = new List<SortKey>
                {
                    new() { Column = GridColumns.Type },
                    new() { Column = GridColumns.Scale, Descending = true }
                }
            };

            // Detail first (2), then the three Sections by falling scale: 50, 10, 5.
            Assert.Equal(new long[] { 2, 1, 3, 4 }, Keys(GridQuery.Apply(Sample(), state)));
        }

        [Fact]
        public void A_section_on_no_sheet_sorts_last_by_sheet()
        {
            var state = new GridState { Sort = new List<SortKey> { new() { Column = GridColumns.Sheet } } };

            Assert.Equal(4, GridQuery.Apply(Sample(), state).Last().ViewKey);
        }

        // ── Values, groups and scale text ─────────────────────────────────────

        [Fact]
        public void An_empty_value_reads_as_the_no_value_placeholder()
        {
            Assert.Equal(GridQuery.NoValue, GridQuery.Value(new SectionRow(), GridColumns.Sheet));
        }

        [Fact]
        public void GroupKey_names_the_unplaced_group()
        {
            SectionRow unplaced = Sample().Single(r => r.ViewKey == 4);

            Assert.Equal("Not on a sheet", GridQuery.GroupKey(unplaced, GridColumns.Sheet));
            Assert.Equal("Not on a sheet", GridQuery.GroupKey(unplaced, GridColumns.OnSheet));
            Assert.Null(GridQuery.GroupKey(unplaced, GridColumns.GroupNone));
        }

        [Theory]
        [InlineData("50", 50)]
        [InlineData("1 : 50", 50)]
        [InlineData("1:50", 50)]
        [InlineData("", 0)]
        [InlineData("not a scale", 0)]
        public void ParseScale_reads_what_a_user_is_likely_to_type(string text, int expected)
        {
            Assert.Equal(expected, GridQuery.ParseScale(text));
        }

        [Fact]
        public void Apply_survives_a_null_row_a_null_state_and_a_null_list()
        {
            Assert.Empty(GridQuery.Apply(null, new GridState()));
            Assert.Equal(4, GridQuery.Apply(Sample(), null).Count);

            var withNull = Sample();
            withNull.Add(null);
            Assert.Equal(4, GridQuery.Apply(withNull, new GridState()).Count);
        }
    }
}
