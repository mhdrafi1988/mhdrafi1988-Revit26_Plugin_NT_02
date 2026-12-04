using Revit26_Plugin_Revised.SectionRoofDetailLines.V002.Core.Grid;
using Xunit;

namespace SectionRoofDetailLinesV002.Tests
{
    /// <summary>
    /// What a row shows: the em dash that stands for "not read yet", the sheet label of an unplaced
    /// section, and which status wins when more than one could apply.
    /// </summary>
    public class SectionRowTests
    {
        [Fact]
        public void An_unread_section_shows_an_em_dash_and_says_so()
        {
            var row = new SectionRow { ViewKey = 1, ViewName = "Section 1" };

            Assert.False(row.ElementsRead);
            Assert.Equal("—", row.ElementsText);
            Assert.Equal(SectionRowStatus.Ready, row.Status);
            Assert.Equal("Not read yet", row.StatusText);
        }

        [Fact]
        public void A_section_read_and_found_empty_is_not_the_same_as_unread()
        {
            var row = new SectionRow { RoofCount = 0, WallCount = 0, ElementCount = 0 };

            Assert.True(row.ElementsRead);
            Assert.Equal("0 roof(s), 0 wall(s)", row.ElementsText);
            Assert.Equal(SectionRowStatus.Note, row.Status);
            Assert.Equal("No roof cut", row.StatusText);
        }

        [Fact]
        public void A_section_on_no_sheet_has_no_sheet_label_and_its_own_group()
        {
            var row = new SectionRow { ViewName = "Gutter detail" };

            Assert.Equal(string.Empty, row.SheetLabel);
            Assert.Equal("Not on a sheet", row.SheetGroupLabel);
            Assert.Equal("No", row.OnSheetText);
        }

        [Fact]
        public void A_sheet_label_joins_the_number_and_the_name()
        {
            var row = new SectionRow { IsOnSheet = true, SheetNumber = "A-101", SheetName = "Roof Details" };

            Assert.Equal("A-101 — Roof Details", row.SheetLabel);
            Assert.Equal("A-101 — Roof Details", row.SheetGroupLabel);
        }

        [Fact]
        public void A_sheet_with_only_a_number_reads_as_that_number()
        {
            var row = new SectionRow { IsOnSheet = true, SheetNumber = "A-101" };

            Assert.Equal("A-101", row.SheetLabel);
        }

        [Fact]
        public void A_scale_Revit_would_not_report_reads_as_unknown()
        {
            Assert.Equal("unknown", new SectionRow { Scale = 0 }.ScaleText);
            Assert.Equal("1 : 50", new SectionRow { Scale = 50 }.ScaleText);
        }

        [Fact]
        public void Blocked_wins_over_a_finished_run_and_over_a_crop_warning()
        {
            var row = new SectionRow
            {
                LockReason = "owned by another user",
                CropInactive = true,
                LinesDrawn = 12
            };

            Assert.False(row.CanDraw);
            Assert.Equal(SectionRowStatus.Blocked, row.Status);
            Assert.Contains("owned by another user", row.StatusDetail);
        }

        [Fact]
        public void A_finished_run_wins_over_a_crop_warning()
        {
            var row = new SectionRow { CropInactive = true, LinesDrawn = 12, RoofsCut = 2, WallsCut = 3 };

            Assert.Equal(SectionRowStatus.Done, row.Status);
            Assert.Equal("Drawn", row.StatusText);
            Assert.Equal("12 line(s) · 2 roof(s), 3 wall(s)", row.ResultText);
        }

        [Fact]
        public void A_run_that_drew_nothing_says_so_rather_than_claiming_success()
        {
            var row = new SectionRow { LinesDrawn = 0, RoofsCut = 0, WallsCut = 0 };

            Assert.Equal(SectionRowStatus.Done, row.Status);
            Assert.Equal("Nothing to draw", row.StatusText);
        }

        [Fact]
        public void The_result_names_what_was_left_alone_and_what_was_skipped()
        {
            var row = new SectionRow
            {
                LinesDrawn = 4, RoofsCut = 1, WallsCut = 1, SkippedExisting = 2, Skipped = 3
            };

            Assert.Equal("4 line(s) · 1 roof(s), 1 wall(s) · 2 already there · 3 skipped", row.ResultText);
        }

        [Fact]
        public void Before_any_run_the_result_column_is_empty()
        {
            var row = new SectionRow { ElementCount = 5, RoofCount = 1, WallCount = 2 };

            Assert.False(row.HasResult);
            Assert.Equal(string.Empty, row.ResultText);
            Assert.Equal("Ready", row.StatusText);
        }

        [Fact]
        public void A_crop_that_is_off_is_a_warning_not_a_block()
        {
            var row = new SectionRow { CropInactive = true };

            Assert.True(row.CanDraw);
            Assert.Equal(SectionRowStatus.Note, row.Status);
            Assert.Equal("Crop off", row.StatusText);
            Assert.Equal("Off", row.CropText);
        }
    }
}
