using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.Input;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Grid;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Models;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Run;
using Revit26_Plugin_Revised.Shared.Models;
using System.Collections.Generic;
using System.Linq;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V004.UI.ViewModels
{
    /// <summary>
    /// The run: turning what the window shows into one queued request, and reading the report
    /// back into the list and the log.
    /// </summary>
    public partial class ViewModel_SectionRoofDetailLines
    {
        /// <summary>
        /// Draws the lines in every ticked section, in one Undo step. Refuses, with a line in the
        /// log, when there is nothing ticked to draw from or in.
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanCreate))]
        private void Create()
        {
            List<SectionRow> sections = TickedRows();
            if (sections.Count == 0)
            {
                AddLog(LogLevel.Warning, "Tick at least one section to draw in.");
                return;
            }

            HashSet<TypeKey> roofTypes = TickedTypes(ElementRole.Roof);
            HashSet<TypeKey> wallTypes = TickedTypes(ElementRole.Wall);
            HashSet<TypeKey> structuralTypes = TickedStructuralTypes();

            if (roofTypes.Count == 0 && !(DrawStructuralLines && structuralTypes.Count > 0))
            {
                AddLog(LogLevel.Warning, DrawWallLines
                    ? "Tick at least one roof type. Wall lines are placed where a wall meets a ticked roof, so a roof is needed either way."
                    : "Tick at least one roof type to trace.");
                return;
            }
            if (DrawWallLines && wallTypes.Count == 0)
                AddLog(LogLevel.Info, "No wall type is ticked, so only the roof profiles are drawn.");
            if (DrawStructuralLines && structuralTypes.Count == 0)
                AddLog(LogLevel.Info, "Structural lines are on but no structural type is ticked.");

            if (sections.Count > MaxSectionsPerRun)
                AddLog(LogLevel.Warning,
                    $"{sections.Count} sections are ticked, more than the {MaxSectionsPerRun} one run is meant to cover. "
                    + "The run goes ahead as ticked; it will take longer.");

            var selected = new HashSet<TypeKey>(roofTypes);
            foreach (TypeKey key in wallTypes) selected.Add(key);
            foreach (TypeKey key in structuralTypes) selected.Add(key);

            var request = new RunRequest
            {
                ViewKeys = sections.Select(s => s.ViewKey).ToList(),
                SelectedTypes = selected,
                Settings = CurrentSettings()
            };

            AddLog(LogLevel.Info,
                $"Drawing in {sections.Count} section(s) from {roofTypes.Count} roof type(s)"
                + (DrawWallLines ? $" and {wallTypes.Count} wall type(s)" : string.Empty)
                + (DrawStructuralLines ? $" and {structuralTypes.Count} structural type(s)" : string.Empty)
                + $"; adjacency tolerance {AdjacencyToleranceMm:F0} mm.");
            if (DrawRoofProfile)
                AddLog(LogLevel.Info, "Roof edges: " + RoofSidesNote);
            if (DrawWallLines)
                AddLog(LogLevel.Info, "Wall face: " + WallFaceText(WallFace) + ".");
            if (DrawStructuralLines)
                AddLog(LogLevel.Info, "Structural edges: " + StructuralSidesNote);

            Queue($"Drawing lines in {sections.Count} section(s)…", app =>
            {
                Document doc = app.ActiveUIDocument?.Document;
                if (!CheckDocument(doc)) return;

                RunReport report = new SectionLineRunner().Run(doc, request);
                ReadReport(report, request);
            });
        }

        /// <summary>How a wall-face choice reads in the log.</summary>
        private static string WallFaceText(WallFaceChoice choice) => choice switch
        {
            WallFaceChoice.BothFaces => "every face of the wall's cut",
            WallFaceChoice.LeftOnly => "the leftmost face across the view",
            WallFaceChoice.RightOnly => "the rightmost face across the view",
            _ => "the face nearer the roof"
        };

        /// <summary>True when there is a section ticked and a roof type ticked to draw from.</summary>
        private bool CanCreate()
            => !IsRunning
               && TickedRows().Count > 0
               && (TickedTypes(ElementRole.Roof).Count > 0
                   || (DrawStructuralLines && TickedStructuralTypes().Count > 0));

        private HashSet<TypeKey> TickedTypes(ElementRole role)
            => new(Sources
                .SelectMany(s => s.Categories)
                .SelectMany(c => c.Types)
                .Where(t => t.IsChecked && t.Role == role)
                .Select(t => t.Key));

        private HashSet<TypeKey> TickedStructuralTypes()
            => new(Sources
                .SelectMany(s => s.Categories)
                .SelectMany(c => c.Types)
                .Where(t => t.IsChecked && (t.Role == ElementRole.StructuralColumn || t.Role == ElementRole.StructuralFraming))
                .Select(t => t.Key));

        /// <summary>The window's current choices, as the settings the run reads.</summary>
        private SectionRoofLinesSettings CurrentSettings() => new SectionRoofLinesSettings
        {
            RoofLineStyleName = RoofLineStyleName ?? string.Empty,
            WallLineStyleName = WallLineStyleName ?? string.Empty,
            DrawRoofProfile = DrawRoofProfile,
            RoofTop = RoofTop,
            RoofBottom = RoofBottom,
            RoofLeft = RoofLeft,
            RoofRight = RoofRight,
            DrawWallLines = DrawWallLines,
            AdjacencyToleranceMm = AdjacencyToleranceMm,
            WallFace = WallFace,
            SkipExistingLines = SkipExistingLines,
            ShowAllCategories = ShowAllCategories,
            DrawStructuralLines = DrawStructuralLines,
            StructuralTop = StructuralTop,
            StructuralLeft = StructuralLeft,
            StructuralRight = StructuralRight,
            StructuralMode = StructuralMode,
            PlaceTextNote1 = PlaceTextNote1,
            TextNote1 = TextNote1 ?? string.Empty,
            TextNote1Position = TextNote1Position,
            TextNote1Mode = TextNote1Mode,
            TextNote1GapMm = TextNote1GapMm,
            PlaceTextNote2 = PlaceTextNote2,
            TextNote2 = TextNote2 ?? string.Empty,
            TextNote2Position = TextNote2Position,
            TextNote2Mode = TextNote2Mode,
            TextNote2GapMm = TextNote2GapMm,
            PlaceTextNote3 = PlaceTextNote3,
            TextNote3 = TextNote3 ?? string.Empty,
            TextNote3Position = TextNote3Position,
            TextNote3Mode = TextNote3Mode,
            TextNote3GapMm = TextNote3GapMm,
            TextNoteOutsideOffsetMm = TextNoteOutsideOffsetMm,
            TextNoteLeaderStyleName = TextNoteLeaderStyleName ?? string.Empty,
            TextNoteTypeName = TextNoteTypeName ?? string.Empty,
            PlaceFilledRegion1 = PlaceFilledRegion1,
            FilledRegionTypeName1 = FilledRegionTypeName1 ?? string.Empty,
            FilledRegion1PlaceCentreText = FilledRegion1PlaceCentreText,
            FilledRegion1CentreText = FilledRegion1CentreText ?? string.Empty,
            FilledRegion1Mode = FilledRegion1Mode,
            FilledRegion1GapMm = FilledRegion1GapMm,
            FilledRegion1WidthMm = FilledRegion1WidthMm,
            FilledRegion1HeightMm = FilledRegion1HeightMm,
            PlaceFilledRegion2 = PlaceFilledRegion2,
            FilledRegionTypeName2 = FilledRegionTypeName2 ?? string.Empty,
            FilledRegion2PlaceCentreText = FilledRegion2PlaceCentreText,
            FilledRegion2CentreText = FilledRegion2CentreText ?? string.Empty,
            FilledRegion2Mode = FilledRegion2Mode,
            FilledRegion2GapMm = FilledRegion2GapMm,
            FilledRegion2WidthMm = FilledRegion2WidthMm,
            FilledRegion2HeightMm = FilledRegion2HeightMm,
            PlaceFilledRegion3 = PlaceFilledRegion3,
            FilledRegionTypeName3 = FilledRegionTypeName3 ?? string.Empty,
            FilledRegion3PlaceCentreText = FilledRegion3PlaceCentreText,
            FilledRegion3CentreText = FilledRegion3CentreText ?? string.Empty,
            FilledRegion3Mode = FilledRegion3Mode,
            FilledRegion3GapMm = FilledRegion3GapMm,
            FilledRegion3WidthMm = FilledRegion3WidthMm,
            FilledRegion3HeightMm = FilledRegion3HeightMm
        }.Normalize();

        private void ReadReport(RunReport report, RunRequest request)
        {
            foreach (LogEntry entry in report.Details) AddLog(entry.Level, entry.Message);

            // Per-section results go onto the rows themselves, so the grid's Result column reports
            // each section rather than leaving the figures only in the log.
            var covered = new HashSet<long>(request.ViewKeys);
            foreach (SectionRow row in _allRows)
            {
                if (!covered.Contains(row.ViewKey)) continue;

                row.LinesDrawn = report.LinesByView.TryGetValue(row.ViewKey, out int lines) ? lines : 0;
                if (report.ResultByView.TryGetValue(row.ViewKey, out ViewResult result))
                {
                    row.RoofsCut = result.RoofsCut;
                    row.WallsCut = result.WallsCut;
                    row.SkippedExisting = result.SkippedExisting;
                    row.Skipped = result.Skipped;
                }
            }
            foreach (SectionRowViewModel shown in Sections) shown.Refresh();

            LinesCreatedText = report.LinesCreated.ToString();
            RecordRecentTypes();

            int totalCreated = report.LinesCreated + report.TextNotesCreated + report.FilledRegionsCreated;
            AddLog(totalCreated > 0 ? LogLevel.Success : LogLevel.Warning,
                $"Done — {report.LinesCreated} detail line(s) in {report.SectionsDone} section(s), "
                + $"from {report.RoofsDrawn} roof cut(s) and {report.WallsDrawn} wall(s)"
                + (report.StructuralDrawn > 0 ? $" and {report.StructuralDrawn} structural element(s)" : string.Empty)
                + (report.LinesSkippedExisting > 0 ? $"; {report.LinesSkippedExisting} were already in the views" : string.Empty)
                + (report.ElementsSkipped > 0 ? $"; {report.ElementsSkipped} element(s) had nothing to trace" : string.Empty)
                + (report.TextNotesCreated > 0 ? $"; {report.TextNotesCreated} text note(s)" : string.Empty)
                + (report.FilledRegionsCreated > 0 ? $"; {report.FilledRegionsCreated} filled region(s)" : string.Empty)
                + ". One Ctrl+Z undoes the whole run.");

            SaveSettings();
            RefreshCards();
        }

        /// <summary>Writes "Cancelled by user" and clears the per-section figures.</summary>
        protected override void OnClearLog()
        {
            base.OnClearLog();
            foreach (SectionRow row in _allRows)
            {
                row.LinesDrawn = null;
                row.RoofsCut = null;
                row.WallsCut = null;
                row.SkippedExisting = null;
                row.Skipped = null;
            }
            foreach (SectionRowViewModel shown in Sections) shown.Refresh();
            LinesCreatedText = "—";
        }
    }
}
