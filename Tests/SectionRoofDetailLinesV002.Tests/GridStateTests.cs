using Revit26_Plugin_Revised.SectionRoofDetailLines.V002.Core.Grid;
using System.Collections.Generic;
using Xunit;

namespace SectionRoofDetailLinesV002.Tests
{
    /// <summary>What the grid remembers between runs, and what it does with a file it cannot trust.</summary>
    public class GridStateTests
    {
        [Fact]
        public void A_fresh_state_lists_placed_sections_and_groups_by_sheet()
        {
            var state = new GridState();

            // The defaults are V001's behaviour: everything the source offered, read sheet by sheet.
            Assert.True(state.IncludePlacedSections);
            Assert.Equal(GridColumns.Sheet, state.GroupBy);
            Assert.Empty(state.HiddenColumns);
            Assert.Equal(0, GridQuery.ActiveFilterCount(state));
        }

        [Fact]
        public void Normalize_replaces_every_null_an_older_file_can_leave()
        {
            var state = new GridState
            {
                TickFilters = null, Contains = null, ColumnWidths = null, Search = null,
                Sort = null, HiddenColumns = null, ColumnOrder = null, GroupBy = "  "
            };

            state.Normalize();

            Assert.NotNull(state.TickFilters);
            Assert.NotNull(state.Contains);
            Assert.NotNull(state.ColumnWidths);
            Assert.NotNull(state.Sort);
            Assert.NotNull(state.HiddenColumns);
            Assert.NotNull(state.ColumnOrder);
            Assert.Equal(string.Empty, state.Search);
            Assert.Equal(GridColumns.Sheet, state.GroupBy);
        }

        [Fact]
        public void Normalize_drops_a_sort_key_that_names_no_column()
        {
            var state = new GridState
            {
                Sort = new List<SortKey> { null, new(), new("Sheet", true) }
            };

            state.Normalize();

            Assert.Single(state.Sort);
            Assert.Equal("Sheet", state.Sort[0].Column);
        }

        [Fact]
        public void Normalize_never_leaves_the_status_column_hidden()
        {
            var state = new GridState
            {
                HiddenColumns = new List<string> { GridColumns.Status, GridColumns.Crop, "  " }
            };

            state.Normalize();

            Assert.Equal(new[] { GridColumns.Crop }, state.HiddenColumns);
        }

        [Fact]
        public void Normalize_turns_an_inverted_scale_range_the_right_way_round()
        {
            var state = new GridState { ScaleMin = 100, ScaleMax = 20 };

            state.Normalize();

            Assert.Equal(20, state.ScaleMin);
            Assert.Equal(100, state.ScaleMax);
        }

        [Fact]
        public void Normalize_drops_a_scale_bound_below_one()
        {
            var state = new GridState { ScaleMin = 0, ScaleMax = -5 };

            state.Normalize();

            Assert.Null(state.ScaleMin);
            Assert.Null(state.ScaleMax);
        }

        [Fact]
        public void Clear_takes_the_filters_off_and_leaves_the_layout_alone()
        {
            var state = new GridState
            {
                IncludePlacedSections = false, Search = "roof", ScaleMin = 10,
                GroupBy = GridColumns.Status,
                HiddenColumns = new List<string> { GridColumns.Crop },
                Sort = new List<SortKey> { new("Detail", false) }
            };
            state.Contains[GridColumns.Section] = "a";
            state.TickFilters[GridColumns.Type] = new HashSet<string> { "Section" };

            state.Clear();

            Assert.Empty(state.Contains);
            Assert.Empty(state.TickFilters);
            Assert.Null(state.ScaleMin);
            Assert.Equal(string.Empty, state.Search);

            // A layout choice is not a filter: these stay, including the listing switch, which the
            // window's Clear filters button resets on its own.
            Assert.False(state.IncludePlacedSections);
            Assert.Equal(GridColumns.Status, state.GroupBy);
            Assert.Equal(new[] { GridColumns.Crop }, state.HiddenColumns);
            Assert.Single(state.Sort);
        }

        [Fact]
        public void Every_groupable_column_is_one_the_grid_knows()
        {
            Assert.Contains(GridColumns.GroupNone, GridColumns.Groupable);
            foreach (string column in GridColumns.Groupable)
            {
                if (column == GridColumns.GroupNone) continue;
                Assert.Contains(column, GridColumns.All);
            }
        }
    }
}
