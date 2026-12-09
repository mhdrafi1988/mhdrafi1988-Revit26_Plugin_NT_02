using System.Collections.Generic;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Services;
using Xunit;

namespace ScopeBoxFromDetailLines.Tests
{
    public class TemplateFitTests
    {
        private static TargetFrame Target(double along, double across) =>
            new TargetFrame(Pt2.Zero, 0, along, across);

        [Fact]
        public void A_template_that_covers_reports_the_spare_room_per_side()
        {
            FitResult fit = TemplateFit.Evaluate(Target(40, 25), TestShapes.Template("wide", 50, 30));

            Assert.True(fit.Fits);
            Assert.Equal(Units.ToMm(5.0), fit.MarginAlongMm, 6);    // (50 − 40) / 2
            Assert.Equal(Units.ToMm(2.5), fit.MarginAcrossMm, 6);   // (30 − 25) / 2
            Assert.Contains("fits", fit.Display);
        }

        [Fact]
        public void An_exact_template_fits_with_no_spare_room()
        {
            FitResult fit = TemplateFit.Evaluate(Target(40, 25), TestShapes.Template("exact", 40, 25));

            Assert.True(fit.Fits);
            Assert.Equal(0.0, fit.MarginAlongMm, 6);
            Assert.Equal(0.0, fit.MarginAcrossMm, 6);
        }

        [Fact]
        public void A_template_short_on_one_axis_does_not_fit_and_says_by_how_much()
        {
            FitResult fit = TemplateFit.Evaluate(Target(40, 25), TestShapes.Template("short", 38, 30));

            Assert.False(fit.Fits);
            Assert.Equal(Units.ToMm(2.0), fit.ShortAlongMm, 6);
            Assert.Contains("short by", fit.Display);
        }

        [Fact]
        public void A_tall_template_is_turned_before_it_is_measured()
        {
            // 30 × 50 covers a 40 × 25 target only once its long side is turned along the target.
            FitResult fit = TemplateFit.Evaluate(Target(40, 25), TestShapes.Template("tall", 30, 50));

            Assert.True(fit.AxesSwapped);
            Assert.True(fit.Fits);
        }

        [Fact]
        public void The_smallest_covering_template_is_recommended()
        {
            var templates = new List<ScopeBoxTemplate>
            {
                TestShapes.Template("too small", 30, 20),
                TestShapes.Template("just right", 42, 26),
                TestShapes.Template("roomy", 80, 60)
            };

            ScopeBoxTemplate best = TemplateFit.RecommendSmallestCovering(templates, Target(40, 25));

            Assert.NotNull(best);
            Assert.Equal("just right", best.Name);
        }

        [Fact]
        public void Nothing_is_recommended_when_no_template_covers()
        {
            var templates = new List<ScopeBoxTemplate> { TestShapes.Template("too small", 10, 10) };

            Assert.Null(TemplateFit.RecommendSmallestCovering(templates, Target(40, 25)));
            Assert.Equal(Units.ToMm(10.0), TemplateFit.LargestCoverableAlongMm(templates), 6);
        }

        [Fact]
        public void A_missing_target_or_template_gives_no_fit()
        {
            Assert.Null(TemplateFit.Evaluate(null, TestShapes.Template("w", 50, 30)));
            Assert.Null(TemplateFit.Evaluate(Target(40, 25), null));
            Assert.Equal(0.0, TemplateFit.LargestCoverableAlongMm(null));
        }
    }
}
