using System.Collections.Generic;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Engine;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;
using Xunit;

namespace ScopeBoxFromDetailLines.Tests
{
    public class PlacementEnginePlanTests
    {
        private static PlanOptions Options(ScopeBoxTemplate template = null) => new PlanOptions
        {
            LoopToleranceFeet = 0.02,
            NamePattern = "SB-{n}",
            SequencePadding = 2,
            ExistingNames = new List<string>()
        };

        [Fact]
        public void A_closed_loop_plans_one_box_covering_it()
        {
            PlanResult plan = ScopeBoxPlacementEngine.Plan(
                TestShapes.Rectangle(40, 25), TestShapes.Template("wide", 50, 30), Options());

            Assert.True(plan.Success);
            PlannedScopeBox row = Assert.Single(plan.Rows);
            Assert.Equal(TargetKind.Loop, row.Kind);
            Assert.Equal(4, row.SourceElementIds.Length);
            Assert.Equal("SB-01", row.ProposedName);
            Assert.True(row.CanCreate);
            Assert.True(row.IsChecked);
            Assert.NotNull(plan.OrderedLoop);
        }

        [Fact]
        public void One_box_per_line_overrides_the_loop()
        {
            PlanOptions options = Options();
            options.OneBoxPerLine = true;

            PlanResult plan = ScopeBoxPlacementEngine.Plan(
                TestShapes.Rectangle(40, 25), TestShapes.Template("wide", 50, 30), options);

            Assert.Equal(4, plan.Rows.Count);
            Assert.All(plan.Rows, r => Assert.Equal(TargetKind.Line, r.Kind));
            Assert.Equal(new[] { "SB-01", "SB-02", "SB-03", "SB-04" },
                plan.Rows.ConvertAll(r => r.ProposedName).ToArray());
        }

        [Fact]
        public void An_open_pick_falls_back_to_one_box_per_line_and_says_so()
        {
            List<CurveSegment> open = TestShapes.Rectangle(40, 25);
            open[3] = TestShapes.Seg(4, 0, 25, 0, 5);     // leaves a 5 ft gap

            PlanResult plan = ScopeBoxPlacementEngine.Plan(
                open, TestShapes.Template("wide", 50, 30), Options());

            Assert.Equal(4, plan.Rows.Count);
            Assert.All(plan.Rows, r => Assert.Equal(TargetKind.Line, r.Kind));
            Assert.Contains(plan.Messages, m => m.Contains("open by") && m.Contains("one box per line"));
            Assert.Null(plan.OrderedLoop);
        }

        [Fact]
        public void A_single_line_plans_one_box_on_it()
        {
            var one = new List<CurveSegment> { TestShapes.Seg(9, 0, 0, 40, 0) };

            PlannedScopeBox row = Assert.Single(
                ScopeBoxPlacementEngine.Plan(one, TestShapes.Template("wide", 50, 30), Options()).Rows);

            Assert.Equal(TargetKind.Line, row.Kind);
            Assert.Equal(Units.ToMm(40), row.LengthMm, 6);
        }

        [Fact]
        public void A_target_the_template_does_not_cover_is_blocked_by_default()
        {
            PlanResult plan = ScopeBoxPlacementEngine.Plan(
                TestShapes.Rectangle(40, 25), TestShapes.Template("small", 20, 15), Options());

            PlannedScopeBox row = Assert.Single(plan.Rows);
            Assert.False(row.CanCreate);
            Assert.False(row.IsChecked);
            Assert.Contains("short by", row.Blocker);
            Assert.Contains("Place anyway", row.Blocker);
        }

        [Fact]
        public void Place_anyway_unblocks_it_but_keeps_the_shortfall_visible()
        {
            PlanOptions options = Options();
            options.AllowUndersize = true;

            PlannedScopeBox row = Assert.Single(ScopeBoxPlacementEngine.Plan(
                TestShapes.Rectangle(40, 25), TestShapes.Template("small", 20, 15), options).Rows);

            Assert.True(row.CanCreate);
            Assert.False(row.Fit.Fits);
            Assert.Contains("short by", row.Status);
        }

        [Fact]
        public void Without_a_template_the_rows_are_planned_but_blocked()
        {
            PlannedScopeBox row = Assert.Single(
                ScopeBoxPlacementEngine.Plan(TestShapes.Rectangle(40, 25), null, Options()).Rows);

            Assert.False(row.CanCreate);
            Assert.Equal("No template scope box chosen.", row.Blocker);
            Assert.Equal(TargetKind.Loop, row.Kind);
        }

        [Fact]
        public void A_line_shorter_than_the_tolerance_is_blocked()
        {
            var tiny = new List<CurveSegment> { TestShapes.Seg(1, 0, 0, 0.001, 0) };

            PlannedScopeBox row = Assert.Single(
                ScopeBoxPlacementEngine.Plan(tiny, TestShapes.Template("wide", 50, 30), Options()).Rows);

            Assert.False(row.CanCreate);
            Assert.Contains("shorter than the loop tolerance", row.Blocker);
        }

        [Fact]
        public void Names_avoid_the_ones_already_in_the_model()
        {
            PlanOptions options = Options();
            options.OneBoxPerLine = true;
            options.ExistingNames = new List<string> { "SB-01", "SB-02" };

            PlanResult plan = ScopeBoxPlacementEngine.Plan(
                TestShapes.Rectangle(40, 25), TestShapes.Template("wide", 50, 30), options);

            Assert.Equal(new[] { "SB-01-2", "SB-02-2", "SB-03", "SB-04" },
                plan.Rows.ConvertAll(r => r.ProposedName).ToArray());
        }

        [Fact]
        public void A_rotated_loop_produces_a_rotated_box()
        {
            PlanResult plan = ScopeBoxPlacementEngine.Plan(
                TestShapes.RotatedRectangle(40, 25, TestShapes.Deg(30)),
                TestShapes.Template("wide", 50, 30), Options());

            PlannedScopeBox row = Assert.Single(plan.Rows);
            Assert.Equal(30.0, row.AngleDegrees, 6);
            Assert.Equal(30.0, row.RotationDegrees, 6);
        }

        [Fact]
        public void An_empty_pick_is_an_error_not_an_empty_plan()
        {
            PlanResult plan = ScopeBoxPlacementEngine.Plan(
                new List<CurveSegment>(), TestShapes.Template("wide", 50, 30), Options());

            Assert.False(plan.Success);
            Assert.Equal("No detail lines picked.", plan.Error);
            Assert.Empty(plan.Rows);
        }
    }
}
