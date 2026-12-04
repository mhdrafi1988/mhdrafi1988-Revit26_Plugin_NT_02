using Revit26_Plugin_Revised.SectionRoofDetailLines.V002.Core.Grid;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V002.Core.Models;
using Xunit;

namespace SectionRoofDetailLinesV002.Tests
{
    /// <summary>
    /// The settings file: an older one still loads, a hand-edited one cannot stop the tool opening,
    /// and every new option defaults to what V001 did.
    /// </summary>
    public class SettingsTests
    {
        [Fact]
        public void A_fresh_instance_reads_as_version_zero_so_the_command_can_tell_there_is_no_file()
        {
            Assert.Equal(0, new SectionRoofLinesSettings().Version);
        }

        [Fact]
        public void Normalize_raises_the_version_to_three()
        {
            Assert.Equal(3, new SectionRoofLinesSettings().Normalize().Version);
        }

        [Fact]
        public void A_version_one_file_carries_both_faces_into_the_wall_face_choice()
        {
            var settings = new SectionRoofLinesSettings { Version = 1, WallLineOnBothFaces = true };

            settings.Normalize();

            Assert.Equal(WallFaceChoice.BothFaces, settings.WallFace);
            Assert.Equal(3, settings.Version);
        }

        [Fact]
        public void A_version_two_file_opens_the_way_V001_did()
        {
            // What V001 wrote: no source, no grid state. The defaults have to be V001's behaviour.
            var settings = new SectionRoofLinesSettings
            {
                Version = 2,
                RoofLineStyleName = "Thin Lines",
                AdjacencyToleranceMm = 25.0,
                WallFace = WallFaceChoice.NearerRoof
            };

            settings.Normalize();

            Assert.Equal(3, settings.Version);
            Assert.Equal(SectionSourceKind.ActiveSheet, settings.SectionSource);
            Assert.True(settings.Grid.IncludePlacedSections);
            Assert.Equal(GridColumns.Sheet, settings.Grid.GroupBy);

            // and the choices the user had made are untouched
            Assert.Equal("Thin Lines", settings.RoofLineStyleName);
            Assert.Equal(25.0, settings.AdjacencyToleranceMm);
        }

        [Fact]
        public void Normalize_replaces_a_null_grid_state()
        {
            var settings = new SectionRoofLinesSettings { Grid = null };

            settings.Normalize();

            Assert.NotNull(settings.Grid);
            Assert.NotNull(settings.Grid.TickFilters);
        }

        [Fact]
        public void Normalize_brings_a_source_the_file_should_not_hold_back_to_this_sheet()
        {
            // ActiveViewOnly is a fallback the collector falls into, never a choice to reopen on.
            var onlyView = new SectionRoofLinesSettings { SectionSource = SectionSourceKind.ActiveViewOnly };
            Assert.Equal(SectionSourceKind.ActiveSheet, onlyView.Normalize().SectionSource);

            var nonsense = new SectionRoofLinesSettings { SectionSource = (SectionSourceKind)99 };
            Assert.Equal(SectionSourceKind.ActiveSheet, nonsense.Normalize().SectionSource);
        }

        [Fact]
        public void A_source_the_user_chose_is_kept()
        {
            var settings = new SectionRoofLinesSettings { SectionSource = SectionSourceKind.AllInModel };

            Assert.Equal(SectionSourceKind.AllInModel, settings.Normalize().SectionSource);
        }

        [Fact]
        public void The_placed_sections_choice_survives_a_reload()
        {
            var settings = new SectionRoofLinesSettings
            {
                Version = 3,
                SectionSource = SectionSourceKind.AllInModel,
                Grid = new GridState { IncludePlacedSections = false }
            };

            Assert.False(settings.Normalize().Grid.IncludePlacedSections);
        }

        [Theory]
        [InlineData(0.0, 0.1)]
        [InlineData(-5.0, 0.1)]
        [InlineData(5000.0, 1000.0)]
        [InlineData(double.NaN, 50.0)]
        [InlineData(double.PositiveInfinity, 50.0)]
        public void Normalize_brings_the_tolerance_back_into_range(double given, double expected)
        {
            var settings = new SectionRoofLinesSettings { AdjacencyToleranceMm = given };

            Assert.Equal(expected, settings.Normalize().AdjacencyToleranceMm);
        }

        [Fact]
        public void Drawing_nothing_at_all_falls_back_to_the_roof_profile()
        {
            var settings = new SectionRoofLinesSettings { DrawRoofProfile = false, DrawWallLines = false };

            Assert.True(settings.Normalize().DrawRoofProfile);
        }

        [Fact]
        public void The_roof_profile_with_no_side_chosen_comes_back_as_the_whole_profile()
        {
            var settings = new SectionRoofLinesSettings
            {
                DrawRoofProfile = true,
                RoofTop = false, RoofBottom = false, RoofLeft = false, RoofRight = false
            };

            settings.Normalize();

            Assert.Equal(4, settings.RoofSides().Count);
        }

        [Fact]
        public void RoofSides_holds_only_the_sides_ticked()
        {
            var settings = new SectionRoofLinesSettings
            {
                RoofTop = true, RoofBottom = false, RoofLeft = true, RoofRight = false
            };

            Assert.Equal(new[] { ProfileSide.Top, ProfileSide.Left }, settings.RoofSides());
        }

        [Fact]
        public void The_legacy_both_faces_flag_mirrors_the_wall_face_choice()
        {
            var both = new SectionRoofLinesSettings { Version = 3, WallFace = WallFaceChoice.BothFaces };
            Assert.True(both.Normalize().WallLineOnBothFaces);

            var nearer = new SectionRoofLinesSettings { Version = 3, WallFace = WallFaceChoice.NearerRoof };
            Assert.False(nearer.Normalize().WallLineOnBothFaces);
        }
    }
}
