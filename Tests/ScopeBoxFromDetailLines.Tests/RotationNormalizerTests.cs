using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Geometry;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;
using Xunit;

namespace ScopeBoxFromDetailLines.Tests
{
    public class RotationNormalizerTests
    {
        [Theory]
        [InlineData(0, 0)]
        [InlineData(45, 45)]
        [InlineData(90, 90)]      // the inclusive end of (−90, 90]
        [InlineData(91, -89)]
        [InlineData(179, -1)]
        [InlineData(180, 0)]
        [InlineData(-45, -45)]
        [InlineData(-90, 90)]     // −90 folds to +90: the same box, stated once
        [InlineData(270, 90)]
        [InlineData(-271, 89)]
        public void Normalize_folds_into_minus90_to_90(double input, double expected)
        {
            double actual = RotationNormalizer.Normalize(TestShapes.Deg(input));
            Assert.Equal(TestShapes.Deg(expected), actual, 9);
        }

        [Fact]
        public void ShouldSwapAxes_only_when_the_long_side_runs_along_Y()
        {
            Assert.False(RotationNormalizer.ShouldSwapAxes(TestShapes.Template("wide", 50, 30)));
            Assert.True(RotationNormalizer.ShouldSwapAxes(TestShapes.Template("tall", 30, 50)));
            Assert.False(RotationNormalizer.ShouldSwapAxes(TestShapes.Template("square", 40, 40)));
        }

        [Fact]
        public void RotationFor_turns_a_wide_template_to_the_target_angle()
        {
            var target = new TargetFrame(Pt2.Zero, TestShapes.Deg(30), 40, 25);
            double rotation = RotationNormalizer.RotationFor(target, TestShapes.Template("wide", 50, 30));

            Assert.Equal(TestShapes.Deg(30), rotation, 9);
        }

        [Fact]
        public void RotationFor_adds_90_degrees_for_a_tall_template()
        {
            var target = new TargetFrame(Pt2.Zero, 0, 40, 25);
            double rotation = RotationNormalizer.RotationFor(target, TestShapes.Template("tall", 30, 50));

            Assert.Equal(TestShapes.Deg(90), rotation, 9);
        }

        [Fact]
        public void RotationFor_accounts_for_a_template_that_is_itself_rotated()
        {
            var target = new TargetFrame(Pt2.Zero, TestShapes.Deg(40), 40, 25);
            ScopeBoxTemplate template = TestShapes.Template("wide", 50, 30, TestShapes.Deg(15));

            Assert.Equal(TestShapes.Deg(25), RotationNormalizer.RotationFor(target, template), 9);
        }

        [Fact]
        public void RotationFor_is_zero_when_either_side_is_missing()
        {
            Assert.Equal(0.0, RotationNormalizer.RotationFor(null, TestShapes.Template("w", 50, 30)));
            Assert.Equal(0.0, RotationNormalizer.RotationFor(new TargetFrame(Pt2.Zero, 1, 2, 3), null));
        }
    }
}
