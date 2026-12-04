using Revit26_Plugin_Revised.SectionRoofDetailLines.V002.Core.Grid;
using System.Collections.Generic;
using Xunit;

namespace SectionRoofDetailLinesV002.Tests
{
    /// <summary>
    /// The tick rules: a bulk tick touches only the rows the grid is showing, a locked section is
    /// never ticked, and a row a filter hides keeps its tick so it is still drawn.
    /// </summary>
    public class GridTicksTests
    {
        private static List<SectionRow> Rows(params long[] keys)
        {
            var rows = new List<SectionRow>();
            foreach (long key in keys) rows.Add(new SectionRow { ViewKey = key, ViewName = "S" + key });
            return rows;
        }

        private static SectionRow Locked(long key)
            => new() { ViewKey = key, ViewName = "S" + key, LockReason = "owned by another user" };

        [Fact]
        public void Tick_adds_every_visible_row_and_leaves_hidden_ones_as_they_are()
        {
            var ticked = new HashSet<long> { 9 }; // hidden by a filter, and ticked

            HashSet<long> next = GridTicks.Apply(Rows(1, 2), ticked, TickAction.Tick);

            Assert.Equal(new HashSet<long> { 1, 2, 9 }, next);
        }

        [Fact]
        public void Untick_removes_only_the_visible_rows()
        {
            var ticked = new HashSet<long> { 1, 2, 9 };

            HashSet<long> next = GridTicks.Apply(Rows(1, 2), ticked, TickAction.Untick);

            Assert.Equal(new HashSet<long> { 9 }, next);
        }

        [Fact]
        public void Invert_flips_each_visible_row_on_its_own()
        {
            var ticked = new HashSet<long> { 1, 9 };

            HashSet<long> next = GridTicks.Apply(Rows(1, 2), ticked, TickAction.Invert);

            Assert.Equal(new HashSet<long> { 2, 9 }, next);
        }

        [Fact]
        public void A_locked_section_is_never_ticked_and_an_old_tick_on_it_is_dropped()
        {
            var ticked = new HashSet<long> { 1 };
            var rows = new List<SectionRow> { Locked(1), new() { ViewKey = 2 } };

            Assert.Equal(new HashSet<long> { 2 }, GridTicks.Apply(rows, ticked, TickAction.Tick));
            Assert.Equal(new HashSet<long>(), GridTicks.Apply(rows, ticked, TickAction.Untick));
            Assert.Equal(new HashSet<long> { 2 }, GridTicks.Apply(rows, ticked, TickAction.Invert));
        }

        [Fact]
        public void Apply_does_not_change_the_set_it_was_given()
        {
            var ticked = new HashSet<long> { 1 };

            GridTicks.Apply(Rows(1, 2), ticked, TickAction.Tick);

            Assert.Equal(new HashSet<long> { 1 }, ticked);
        }

        [Theory]
        [InlineData(new long[] { }, false)]           // nothing ticked
        [InlineData(new long[] { 1 }, null)]          // a mix
        [InlineData(new long[] { 1, 2 }, true)]       // all of them
        public void HeaderState_is_the_tri_state_of_the_rows_shown(long[] ticked, bool? expected)
        {
            Assert.Equal(expected, GridTicks.HeaderState(Rows(1, 2), new HashSet<long>(ticked)));
        }

        [Fact]
        public void HeaderState_ignores_a_locked_row_so_a_full_tick_still_reads_as_full()
        {
            var rows = new List<SectionRow> { new() { ViewKey = 1 }, Locked(2) };

            Assert.True(GridTicks.HeaderState(rows, new HashSet<long> { 1 }));
        }

        [Fact]
        public void HeaderState_of_nothing_drawable_is_unticked_not_a_mix()
        {
            Assert.False(GridTicks.HeaderState(new List<SectionRow> { Locked(1) }, new HashSet<long>()));
            Assert.False(GridTicks.HeaderState(new List<SectionRow>(), new HashSet<long>()));
        }

        [Fact]
        public void Initial_ticks_up_to_the_cap_in_the_order_the_grid_lists_them()
        {
            HashSet<long> next = GridTicks.Initial(Rows(1, 2, 3, 4), 2);

            Assert.Equal(new HashSet<long> { 1, 2 }, next);
        }

        [Fact]
        public void Initial_skips_a_locked_section_rather_than_spending_the_cap_on_it()
        {
            var rows = new List<SectionRow> { Locked(1), new() { ViewKey = 2 }, new() { ViewKey = 3 } };

            Assert.Equal(new HashSet<long> { 2, 3 }, GridTicks.Initial(rows, 2));
        }

        [Fact]
        public void Initial_with_no_cap_ticks_nothing()
        {
            Assert.Empty(GridTicks.Initial(Rows(1, 2), 0));
        }
    }
}
