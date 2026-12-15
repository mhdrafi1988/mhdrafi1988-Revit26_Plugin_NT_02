using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Commands;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Grid;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Models;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Services;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Infrastructure;
using Revit26_Plugin_Revised.Shared.Models;
using Revit26_Plugin_Revised.Shared.Services;
using Revit26_Plugin_Revised.Shared.ViewModels;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Data;
using System.Windows.Threading;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V004.UI.ViewModels
{
    /// <summary>
    /// Drives the Section Roof Detail Lines window: the sections on the sheet, the elements they
    /// show, and the run that draws the lines.
    /// <para>
    /// The window is modeless, so every call into Revit is queued on
    /// <see cref="SectionRoofLinesHandler"/> and runs in Revit's API context; nothing here
    /// touches a document on the WPF thread. The run itself lives in
    /// <c>ViewModel_SectionRoofDetailLines.Run.cs</c>.
    /// </para>
    /// </summary>
    public partial class ViewModel_SectionRoofDetailLines : ToolViewModelBase
    {
        private readonly UIApplication _uiApp;
        private readonly SectionRoofLinesHandler _handler = new();
        private readonly ExternalEvent _event;
        private readonly CascadeGate _gate = new();
        private readonly ModelReader _reader = new();
        private readonly string _documentTitle;

        private SectionRoofLinesSettings _settings;
        private ModelSnapshot _snapshot = new();

        // Waits for the ticks to settle before reading what the newly ticked sections show, so
        // ticking several rows in a row queues one read rather than one per click.
        private DispatcherTimer _readDebounce;

        // Held up while a whole-tree change is in flight, so the header cards are worked out once
        // at the end rather than once per type.
        private bool _cardsHeld;

        /// <summary>
        /// Creates the view model for <paramref name="uiApp"/> and shows
        /// <paramref name="snapshot"/>, the model as the command read it. The external event is
        /// created here — in Revit's API context, where the command still is — never lazily
        /// during a run.
        /// </summary>
        public ViewModel_SectionRoofDetailLines(
            UIApplication uiApp, ModelSnapshot snapshot, SectionRoofLinesSettings settings)
        {
            _uiApp = uiApp ?? throw new ArgumentNullException(nameof(uiApp));
            _settings = (settings ?? new SectionRoofLinesSettings()).Normalize();
            _event = ExternalEvent.Create(_handler);
            _documentTitle = uiApp.ActiveUIDocument?.Document?.Title ?? string.Empty;
            RoofLineStyleView = new ListCollectionView(LineStyleOptions);
            WallLineStyleView = new ListCollectionView(LineStyleOptions);
            SectionsView = new ListCollectionView(Sections);
            State = _settings.Grid;

            _drawRoofProfile = _settings.DrawRoofProfile;
            _roofTop = _settings.RoofTop;
            _roofBottom = _settings.RoofBottom;
            _roofLeft = _settings.RoofLeft;
            _roofRight = _settings.RoofRight;
            _wallFace = _settings.WallFace;
            _drawWallLines = _settings.DrawWallLines;
            _adjacencyToleranceMm = _settings.AdjacencyToleranceMm;
            _skipExistingLines = _settings.SkipExistingLines;
            _showAllCategories = _settings.ShowAllCategories;
            _drawStructuralLines = _settings.DrawStructuralLines;
            _structuralTop = _settings.StructuralTop;
            _structuralLeft = _settings.StructuralLeft;
            _structuralRight = _settings.StructuralRight;
            _structuralMode = _settings.StructuralMode;
            _placeTextNote1 = _settings.PlaceTextNote1;
            _textNote1 = _settings.TextNote1 ?? string.Empty;
            _textNote1Position = _settings.TextNote1Position;
            _textNote1Mode = _settings.TextNote1Mode;
            _textNote1GapMm = _settings.TextNote1GapMm;
            _placeTextNote2 = _settings.PlaceTextNote2;
            _textNote2 = _settings.TextNote2 ?? string.Empty;
            _textNote2Position = _settings.TextNote2Position;
            _textNote2Mode = _settings.TextNote2Mode;
            _textNote2GapMm = _settings.TextNote2GapMm;
            _placeTextNote3 = _settings.PlaceTextNote3;
            _textNote3 = _settings.TextNote3 ?? string.Empty;
            _textNote3Position = _settings.TextNote3Position;
            _textNote3Mode = _settings.TextNote3Mode;
            _textNote3GapMm = _settings.TextNote3GapMm;
            _textNoteOutsideOffsetMm = _settings.TextNoteOutsideOffsetMm;
            _textNoteLeaderStyleName = _settings.TextNoteLeaderStyleName ?? string.Empty;
            _placeFilledRegion1 = _settings.PlaceFilledRegion1;
            _filledRegionTypeName1 = _settings.FilledRegionTypeName1 ?? string.Empty;
            _filledRegion1PlaceCentreText = _settings.FilledRegion1PlaceCentreText;
            _filledRegion1CentreText = _settings.FilledRegion1CentreText ?? string.Empty;
            _filledRegion1Mode = _settings.FilledRegion1Mode;
            _filledRegion1GapMm = _settings.FilledRegion1GapMm;
            _filledRegion1WidthMm = _settings.FilledRegion1WidthMm;
            _filledRegion1HeightMm = _settings.FilledRegion1HeightMm;
            _placeFilledRegion2 = _settings.PlaceFilledRegion2;
            _filledRegionTypeName2 = _settings.FilledRegionTypeName2 ?? string.Empty;
            _filledRegion2PlaceCentreText = _settings.FilledRegion2PlaceCentreText;
            _filledRegion2CentreText = _settings.FilledRegion2CentreText ?? string.Empty;
            _filledRegion2Mode = _settings.FilledRegion2Mode;
            _filledRegion2GapMm = _settings.FilledRegion2GapMm;
            _filledRegion2WidthMm = _settings.FilledRegion2WidthMm;
            _filledRegion2HeightMm = _settings.FilledRegion2HeightMm;
            _placeFilledRegion3 = _settings.PlaceFilledRegion3;
            _filledRegionTypeName3 = _settings.FilledRegionTypeName3 ?? string.Empty;
            _filledRegion3PlaceCentreText = _settings.FilledRegion3PlaceCentreText;
            _filledRegion3CentreText = _settings.FilledRegion3CentreText ?? string.Empty;
            _filledRegion3Mode = _settings.FilledRegion3Mode;
            _filledRegion3GapMm = _settings.FilledRegion3GapMm;
            _filledRegion3WidthMm = _settings.FilledRegion3WidthMm;
            _filledRegion3HeightMm = _settings.FilledRegion3HeightMm;
            _sectionSource = (snapshot ?? new ModelSnapshot()).SectionSource;

            Apply(snapshot ?? new ModelSnapshot(), resetTicks: true);
        }

        /// <summary>The host model and each link, holding the categories and types they show.</summary>
        public ObservableCollection<SourceNode> Sources { get; } = new();

        /// <summary>The project's detail line styles, for the two pickers; the first is the view's default.</summary>
        public ObservableCollection<LineStyleOption> LineStyleOptions { get; } = new();

        /// <summary>
        /// The roof picker's own view of <see cref="LineStyleOptions"/>. Each picker has its own,
        /// because typing in one filters its list and must not filter the other's.
        /// </summary>
        public ListCollectionView RoofLineStyleView { get; }

        /// <summary>The wall picker's own view of <see cref="LineStyleOptions"/>.</summary>
        public ListCollectionView WallLineStyleView { get; }

        /// <summary>
        /// The roof picker's choice. A <c>null</c> from the picker — WPF sends one while the chosen
        /// style is filtered out of the list — is ignored, so typing never loses the choice.
        /// </summary>
        public LineStyleOption RoofLineStylePick
        {
            get => FindOption(RoofLineStyleName);
            set { if (value != null) RoofLineStyleName = value.Name; }
        }

        /// <summary>The wall picker's choice; ignores <c>null</c> as <see cref="RoofLineStylePick"/> does.</summary>
        public LineStyleOption WallLineStylePick
        {
            get => FindOption(WallLineStyleName);
            set { if (value != null) WallLineStyleName = value.Name; }
        }

        /// <summary>
        /// Where the grid lists sections from. Changing it re-reads the model, so it is the one
        /// control on the window that goes back to Revit by itself.
        /// </summary>
        [ObservableProperty]
        private SectionSourceKind _sectionSource = SectionSourceKind.ActiveSheet;

        /// <summary>The sources the user can pick between, in the order the window lists them.</summary>
        public IReadOnlyList<SectionSourceKind> SectionSourceOptions { get; } = new[]
        {
            SectionSourceKind.ActiveSheet,
            SectionSourceKind.AllInModel,
            SectionSourceKind.CurrentSelection
        };

        /// <summary>Sheet number and name the sections came from, or a note that there is no sheet.</summary>
        [ObservableProperty]
        private string _sheetLabel = string.Empty;

        /// <summary>One line on where the sections came from and how many the run covers.</summary>
        [ObservableProperty]
        private string _sectionSourceNote = string.Empty;

        /// <summary>Filters the element list by category, family or type name.</summary>
        [ObservableProperty]
        private string _searchText = string.Empty;

        /// <summary>Show every category, not only roofs and walls.</summary>
        [ObservableProperty]
        private bool _showAllCategories = true;

        /// <summary>Line style for the roof cut profile; empty = the view's default.</summary>
        [ObservableProperty]
        private string _roofLineStyleName = string.Empty;

        /// <summary>Line style for the wall lines; empty = the view's default.</summary>
        [ObservableProperty]
        private string _wallLineStyleName = string.Empty;

        /// <summary>Trace the cut profile of every ticked roof.</summary>
        [ObservableProperty]
        private bool _drawRoofProfile = true;

        /// <summary>Draw the roof edges that face up — its top surface.</summary>
        [ObservableProperty]
        private bool _roofTop = true;

        /// <summary>Draw the roof edges that face down — the underside, and the soffit over any
        /// opening the section passes through.</summary>
        [ObservableProperty]
        private bool _roofBottom = true;

        /// <summary>Draw the roof edges that face left across the view.</summary>
        [ObservableProperty]
        private bool _roofLeft = true;

        /// <summary>Draw the roof edges that face right across the view.</summary>
        [ObservableProperty]
        private bool _roofRight = true;

        /// <summary>Draw a vertical line on ticked walls that stand next to a ticked roof.</summary>
        [ObservableProperty]
        private bool _drawWallLines = true;

        /// <summary>How close a wall must come to a roof to count as adjacent, in millimetres.</summary>
        [ObservableProperty]
        private double _adjacencyToleranceMm = 50.0;

        /// <summary>Which face of an adjacent wall gets a line.</summary>
        [ObservableProperty]
        private WallFaceChoice _wallFace = WallFaceChoice.NearerRoof;

        /// <summary>The sides of a roof's profile currently ticked, for the hint under them.</summary>
        public string RoofSidesNote
        {
            get
            {
                var sides = new List<string>();
                if (RoofTop) sides.Add("top");
                if (RoofBottom) sides.Add("bottom");
                if (RoofLeft) sides.Add("left");
                if (RoofRight) sides.Add("right");
                if (sides.Count == 4) return "The whole cut profile.";
                if (sides.Count == 0) return "No side chosen — the whole profile is drawn instead.";
                return "Only the " + string.Join(", ", sides) + " edge(s) of each roof's cut.";
            }
        }

        // ── V003: Structural lines ────────────────────────────────────────

        /// <summary>Draw the cut profile of ticked structural columns and framing.</summary>
        [ObservableProperty]
        private bool _drawStructuralLines;

        /// <summary>Draw the top edges of structural elements' cut profiles.</summary>
        [ObservableProperty]
        private bool _structuralTop = true;

        /// <summary>Draw the left edges of structural elements' cut profiles.</summary>
        [ObservableProperty]
        private bool _structuralLeft = true;

        /// <summary>Draw the right edges of structural elements' cut profiles.</summary>
        [ObservableProperty]
        private bool _structuralRight = true;

        /// <summary>How structural lines relate to roofs.</summary>
        [ObservableProperty]
        private StructuralLineMode _structuralMode = StructuralLineMode.Independent;

        /// <summary>The structural sides currently ticked, for the hint.</summary>
        public string StructuralSidesNote
        {
            get
            {
                var sides = new List<string>();
                if (StructuralTop) sides.Add("top");
                if (StructuralLeft) sides.Add("left");
                if (StructuralRight) sides.Add("right");
                if (sides.Count == 3) return "Top, left and right edges.";
                if (sides.Count == 0) return "No side chosen — all three are drawn instead.";
                return "Only the " + string.Join(", ", sides) + " edge(s).";
            }
        }

        // ── V004: Individual text notes ──────────────────────────────────

        /// <summary>Place text note 1.</summary>
        [ObservableProperty]
        private bool _placeTextNote1;

        /// <summary>First free-form text note.</summary>
        [ObservableProperty]
        private string _textNote1 = string.Empty;

        /// <summary>Position of text note 1.</summary>
        [ObservableProperty]
        private TextNotePosition _textNote1Position = TextNotePosition.TopLeft;

        /// <summary>Place text note 2.</summary>
        [ObservableProperty]
        private bool _placeTextNote2;

        /// <summary>Second free-form text note.</summary>
        [ObservableProperty]
        private string _textNote2 = string.Empty;

        /// <summary>Position of text note 2.</summary>
        [ObservableProperty]
        private TextNotePosition _textNote2Position = TextNotePosition.TopCentre;

        /// <summary>Place text note 3.</summary>
        [ObservableProperty]
        private bool _placeTextNote3;

        /// <summary>Third free-form text note.</summary>
        [ObservableProperty]
        private string _textNote3 = string.Empty;

        /// <summary>Position of text note 3.</summary>
        [ObservableProperty]
        private TextNotePosition _textNote3Position = TextNotePosition.TopRight;

        /// <summary>The 9 positions a text note can be placed at.</summary>
        public IReadOnlyList<TextNotePosition> TextNotePositionOptions { get; } = (TextNotePosition[])System.Enum.GetValues(typeof(TextNotePosition));

        /// <summary>Placement mode options for text notes.</summary>
        public IReadOnlyList<TextNotePlacementMode> TextNoteModeOptions { get; } = (TextNotePlacementMode[])System.Enum.GetValues(typeof(TextNotePlacementMode));

        /// <summary>Placement mode for text note 1.</summary>
        [ObservableProperty]
        private TextNotePlacementMode _textNote1Mode = TextNotePlacementMode.Position;

        /// <summary>Centre-to-centre gap (mm) for text note 1 distributed mode.</summary>
        [ObservableProperty]
        private double _textNote1GapMm = 200.0;

        /// <summary>Placement mode for text note 2.</summary>
        [ObservableProperty]
        private TextNotePlacementMode _textNote2Mode = TextNotePlacementMode.Position;

        /// <summary>Centre-to-centre gap (mm) for text note 2 distributed mode.</summary>
        [ObservableProperty]
        private double _textNote2GapMm = 200.0;

        /// <summary>Placement mode for text note 3.</summary>
        [ObservableProperty]
        private TextNotePlacementMode _textNote3Mode = TextNotePlacementMode.Position;

        /// <summary>Centre-to-centre gap (mm) for text note 3 distributed mode.</summary>
        [ObservableProperty]
        private double _textNote3GapMm = 200.0;

        /// <summary>Horizontal offset (mm) from crop box right edge for Outside mode.</summary>
        [ObservableProperty]
        private double _textNoteOutsideOffsetMm = 50.0;

        /// <summary>Leader line style name for Outside mode.</summary>
        [ObservableProperty]
        private string _textNoteLeaderStyleName = string.Empty;

        /// <summary>Available line style names for leader lines (Outside mode).</summary>
        public ObservableCollection<string> LeaderLineStyleOptions { get; } = new();

        /// <summary>Available TextNoteType names in the project.</summary>
        public ObservableCollection<string> TextNoteTypeOptions { get; } = new();

        /// <summary>Selected TextNoteType name.</summary>
        [ObservableProperty]
        private string _textNoteTypeName = string.Empty;

        /// <summary>Recently used TextNoteType names (tracked in settings).</summary>
        [ObservableProperty]
        private string _recentTextNoteTypeName = string.Empty;

        // ── V004: Individual filled regions ──────────────────────────────

        /// <summary>Place filled region 1.</summary>
        [ObservableProperty]
        private bool _placeFilledRegion1;

        /// <summary>Hatch type for filled region 1.</summary>
        [ObservableProperty]
        private string _filledRegionTypeName1 = string.Empty;

        /// <summary>Place filled region 2.</summary>
        [ObservableProperty]
        private bool _placeFilledRegion2;

        /// <summary>Hatch type for filled region 2.</summary>
        [ObservableProperty]
        private string _filledRegionTypeName2 = string.Empty;

        /// <summary>Place filled region 3.</summary>
        [ObservableProperty]
        private bool _placeFilledRegion3;

        /// <summary>Hatch type for filled region 3.</summary>
        [ObservableProperty]
        private string _filledRegionTypeName3 = string.Empty;

        /// <summary>Available FilledRegionType names in the project.</summary>
        public ObservableCollection<string> FilledRegionTypeOptions { get; } = new();

        /// <summary>Placement mode options for filled regions.</summary>
        public IReadOnlyList<FilledRegionPlacementMode> FilledRegionModeOptions { get; } = (FilledRegionPlacementMode[])System.Enum.GetValues(typeof(FilledRegionPlacementMode));

        /// <summary>Place a text note at the centre of filled region 1.</summary>
        [ObservableProperty]
        private bool _filledRegion1PlaceCentreText;

        /// <summary>Text placed at the centre of filled region 1.</summary>
        [ObservableProperty]
        private string _filledRegion1CentreText = string.Empty;

        /// <summary>Placement mode for filled region 1.</summary>
        [ObservableProperty]
        private FilledRegionPlacementMode _filledRegion1Mode = FilledRegionPlacementMode.Position;

        /// <summary>Centre-to-centre gap (mm) for filled region 1 distributed mode.</summary>
        [ObservableProperty]
        private double _filledRegion1GapMm = 200.0;

        /// <summary>Tile width (mm) for filled region 1 distributed mode.</summary>
        [ObservableProperty]
        private double _filledRegion1WidthMm = 100.0;

        /// <summary>Tile height (mm) for filled region 1 distributed mode.</summary>
        [ObservableProperty]
        private double _filledRegion1HeightMm = 100.0;

        /// <summary>Place a text note at the centre of filled region 2.</summary>
        [ObservableProperty]
        private bool _filledRegion2PlaceCentreText;

        /// <summary>Text placed at the centre of filled region 2.</summary>
        [ObservableProperty]
        private string _filledRegion2CentreText = string.Empty;

        /// <summary>Placement mode for filled region 2.</summary>
        [ObservableProperty]
        private FilledRegionPlacementMode _filledRegion2Mode = FilledRegionPlacementMode.Position;

        /// <summary>Centre-to-centre gap (mm) for filled region 2 distributed mode.</summary>
        [ObservableProperty]
        private double _filledRegion2GapMm = 200.0;

        /// <summary>Tile width (mm) for filled region 2 distributed mode.</summary>
        [ObservableProperty]
        private double _filledRegion2WidthMm = 100.0;

        /// <summary>Tile height (mm) for filled region 2 distributed mode.</summary>
        [ObservableProperty]
        private double _filledRegion2HeightMm = 100.0;

        /// <summary>Place a text note at the centre of filled region 3.</summary>
        [ObservableProperty]
        private bool _filledRegion3PlaceCentreText;

        /// <summary>Text placed at the centre of filled region 3.</summary>
        [ObservableProperty]
        private string _filledRegion3CentreText = string.Empty;

        /// <summary>Placement mode for filled region 3.</summary>
        [ObservableProperty]
        private FilledRegionPlacementMode _filledRegion3Mode = FilledRegionPlacementMode.Position;

        /// <summary>Centre-to-centre gap (mm) for filled region 3 distributed mode.</summary>
        [ObservableProperty]
        private double _filledRegion3GapMm = 200.0;

        /// <summary>Tile width (mm) for filled region 3 distributed mode.</summary>
        [ObservableProperty]
        private double _filledRegion3WidthMm = 100.0;

        /// <summary>Tile height (mm) for filled region 3 distributed mode.</summary>
        [ObservableProperty]
        private double _filledRegion3HeightMm = 100.0;

        // ──────────────────────────────────────────────────────────────────

        /// <summary>Leave out a line the view already has, so a second run does not duplicate it.</summary>
        [ObservableProperty]
        private bool _skipExistingLines = true;

        /// <summary>Sections ticked, over sections on offer.</summary>
        [ObservableProperty]
        private string _tickedSectionsText = "0 / 0";

        /// <summary>Roof types ticked.</summary>
        [ObservableProperty]
        private int _roofTypesTicked;

        /// <summary>Wall types ticked.</summary>
        [ObservableProperty]
        private int _wallTypesTicked;

        /// <summary>Structural types ticked.</summary>
        [ObservableProperty]
        private int _structuralTypesTicked;

        /// <summary>Lines the last run created, as text — "—" before the first run.</summary>
        [ObservableProperty]
        private string _linesCreatedText = "—";

        /// <summary>How many elements the sections read show in total.</summary>
        [ObservableProperty]
        private string _elementCountText = "0";

        /// <summary>True while Revit is working on a queued request; the shell greys the window.</summary>
        public bool IsBusy => IsRunning;

        /// <summary>The largest number of sections one run covers when none are ticked by hand.</summary>
        public static int MaxSectionsPerRun => SectionRoofLinesSettings.MaxSectionsPerRun;

        // ── Element list ──────────────────────────────────────────────────────

        /// <summary>
        /// Lists the sections again from the current source, and — on the active sheet — reads what
        /// they show at the same time.
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanQueue))]
        private void Refresh()
        {
            SectionSourceKind source = SectionSource;
            Queue(ReadingStatus(source), app =>
            {
                Document doc = app.ActiveUIDocument?.Document;
                UIDocument uiDoc = app.ActiveUIDocument;
                View active = uiDoc?.ActiveView;
                if (!CheckDocument(doc)) return;

                // The active sheet holds few enough sections to read whole; any other source would
                // mean a collector per section across the model, so its contents wait for a tick.
                ModelSnapshot snapshot = source == SectionSourceKind.ActiveSheet
                    ? _reader.Read(doc, uiDoc, active, source)
                    : _reader.ReadSections(doc, uiDoc, active, source);

                Apply(snapshot, resetTicks: true);
                AddLog(LogLevel.Info, snapshot.Elements.Count > 0
                    ? $"Listed {snapshot.Sections.Count} section(s) and read {snapshot.Elements.Count} element row(s)."
                    : $"Listed {snapshot.Sections.Count} section(s). Tick the ones you want and their contents are read.");
            });
        }

        /// <summary>
        /// Reads what the ticked sections show — phase two of the read. Runs by itself a moment
        /// after the ticks settle, and on demand from the window's Read elements button.
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanReadElements))]
        private void ReadElements()
        {
            List<SectionRow> wanted = TickedRows().Where(r => !r.ElementsRead).ToList();
            if (wanted.Count == 0)
            {
                AddLog(LogLevel.Info, TickedRows().Count == 0
                    ? "Tick the sections you want read."
                    : "Every ticked section has already been read.");
                return;
            }

            var keys = wanted.Select(r => r.ViewKey).ToList();
            Queue($"Reading what {keys.Count} section(s) show…", app =>
            {
                Document doc = app.ActiveUIDocument?.Document;
                if (!CheckDocument(doc)) return;

                List<SectionTarget> targets = TargetsFor(keys);
                var notes = new List<LogEntry>();
                List<VisibleElementRow> rows = _reader.ReadElements(doc, targets, notes);

                MergeElements(keys, rows);
                foreach (LogEntry note in notes) AddLog(note.Level, note.Message);
                AddLog(LogLevel.Success,
                    $"Read {targets.Count} section(s): {rows.Count} element row(s).");
            });
        }

        /// <summary>True when a ticked section still has its contents to read and Revit is free.</summary>
        private bool CanReadElements() => CanQueue() && TickedRows().Any(r => !r.ElementsRead);

        /// <summary>Ticks every roof and wall type that the filters show.</summary>
        [RelayCommand]
        private void TickRoofsAndWalls()
        {
            SetAllTypes(true);
            AddLog(LogLevel.Info, $"Ticked {RoofTypesTicked} roof type(s) and {WallTypesTicked} wall type(s).");
        }

        /// <summary>Unticks every type.</summary>
        [RelayCommand]
        private void UntickAllTypes() => SetAllTypes(false);

        /// <summary>
        /// Writes every element the sections read show to the activity log — one line per element,
        /// with its section, source, category, family, type and id — so the list can be copied out.
        /// </summary>
        [RelayCommand]
        private void ListElementsToLog()
        {
            if (_snapshot.Elements.Count == 0)
            {
                AddLog(LogLevel.Warning, "Nothing to list — no element was found in the sections read.");
                return;
            }

            AddLog(LogLevel.Info, $"Elements visible in the sections read — {_snapshot.Elements.Count} row(s):");
            foreach (VisibleElementRow row in _snapshot.Elements
                         .OrderBy(r => r.ViewName, StringComparer.OrdinalIgnoreCase)
                         .ThenBy(r => r.SourceLabel, StringComparer.OrdinalIgnoreCase)
                         .ThenBy(r => r.CategoryName, StringComparer.OrdinalIgnoreCase)
                         .ThenBy(r => r.TypeName, StringComparer.OrdinalIgnoreCase))
            {
                AddLog(LogLevel.Debug,
                    $"{row.ViewName} | {row.SourceLabel} | {row.CategoryName} | {row.FamilyName} : {row.TypeName} "
                    + $"| id {row.Key.ElementId} | {RoleText(row.Role)}");
            }
            AddLog(LogLevel.Info, "End of list. Copy All puts it on the clipboard.");
        }

        private static string RoleText(ElementRole role) => role switch
        {
            ElementRole.Roof => "roof — cut profile traced when ticked",
            ElementRole.Wall => "wall — line drawn when ticked and next to a roof",
            ElementRole.StructuralColumn => "structural column — cut profile traced when ticked",
            ElementRole.StructuralFraming => "structural framing — cut profile traced when ticked",
            _ => "listed only"
        };

        // ── Reacting to the pickers ───────────────────────────────────────────

        partial void OnSearchTextChanged(string value) => ApplyFilters();

        partial void OnRoofLineStyleNameChanged(string value) => OnPropertyChanged(nameof(RoofLineStylePick));

        partial void OnWallLineStyleNameChanged(string value) => OnPropertyChanged(nameof(WallLineStylePick));

        partial void OnShowAllCategoriesChanged(bool value) => ApplyFilters();

        partial void OnDrawRoofProfileChanged(bool value) => GuardAtLeastOnePart(roofChanged: true);

        partial void OnRoofTopChanged(bool value) => GuardAtLeastOneSide(nameof(RoofTop));

        partial void OnRoofBottomChanged(bool value) => GuardAtLeastOneSide(nameof(RoofBottom));

        partial void OnRoofLeftChanged(bool value) => GuardAtLeastOneSide(nameof(RoofLeft));

        partial void OnRoofRightChanged(bool value) => GuardAtLeastOneSide(nameof(RoofRight));

        // Unticking the last side would make the roof part draw nothing and say nothing, so the
        // side just unticked comes back on — the same rule Normalize() applies to a settings file.
        private void GuardAtLeastOneSide(string justChanged)
        {
            if (RoofTop || RoofBottom || RoofLeft || RoofRight)
            {
                OnPropertyChanged(nameof(RoofSidesNote));
                return;
            }

            switch (justChanged)
            {
                case nameof(RoofTop): RoofTop = true; break;
                case nameof(RoofBottom): RoofBottom = true; break;
                case nameof(RoofLeft): RoofLeft = true; break;
                default: RoofRight = true; break;
            }
        }

        partial void OnDrawWallLinesChanged(bool value) => GuardAtLeastOnePart(roofChanged: false);

        partial void OnStructuralTopChanged(bool value) => GuardAtLeastOneStructuralSide(nameof(StructuralTop));

        partial void OnStructuralLeftChanged(bool value) => GuardAtLeastOneStructuralSide(nameof(StructuralLeft));

        partial void OnStructuralRightChanged(bool value) => GuardAtLeastOneStructuralSide(nameof(StructuralRight));

        private void GuardAtLeastOneStructuralSide(string justChanged)
        {
            if (StructuralTop || StructuralLeft || StructuralRight)
            {
                OnPropertyChanged(nameof(StructuralSidesNote));
                return;
            }
            switch (justChanged)
            {
                case nameof(StructuralTop): StructuralTop = true; break;
                case nameof(StructuralLeft): StructuralLeft = true; break;
                default: StructuralRight = true; break;
            }
        }

        // Turning both parts off would make Create do nothing, so the other one comes back on.
        private void GuardAtLeastOnePart(bool roofChanged)
        {
            if (DrawRoofProfile || DrawWallLines) return;
            if (roofChanged) DrawWallLines = true;
            else DrawRoofProfile = true;
        }

        // ── Snapshot → view ───────────────────────────────────────────────────

        private void Apply(ModelSnapshot snapshot, bool resetTicks)
        {
            _snapshot = snapshot;
            SetSourceSilently(snapshot.SectionSource);
            LoadRows(snapshot.Sections, resetTicks);

            LineStyleOptions.Clear();
            LineStyleOptions.Add(new LineStyleOption(string.Empty)); // the view's default style
            foreach (string name in snapshot.LineStyleNames) LineStyleOptions.Add(new LineStyleOption(name));

            RoofLineStyleName = HasOption(_settings.RoofLineStyleName) ? _settings.RoofLineStyleName : string.Empty;
            WallLineStyleName = HasOption(_settings.WallLineStyleName) ? _settings.WallLineStyleName : string.Empty;
            OnPropertyChanged(nameof(RoofLineStylePick));
            OnPropertyChanged(nameof(WallLineStylePick));

            FilledRegionTypeOptions.Clear();
            foreach (string name in RecentFirst(snapshot.FilledRegionTypeNames, _settings.RecentFilledRegionTypeNames))
                FilledRegionTypeOptions.Add(name);
            string fallback = FilledRegionTypeOptions.Count > 0 ? FilledRegionTypeOptions[0] : string.Empty;
            if (!string.IsNullOrEmpty(FilledRegionTypeName1) && !FilledRegionTypeOptions.Contains(FilledRegionTypeName1))
                FilledRegionTypeName1 = fallback;
            if (!string.IsNullOrEmpty(FilledRegionTypeName2) && !FilledRegionTypeOptions.Contains(FilledRegionTypeName2))
                FilledRegionTypeName2 = fallback;
            if (!string.IsNullOrEmpty(FilledRegionTypeName3) && !FilledRegionTypeOptions.Contains(FilledRegionTypeName3))
                FilledRegionTypeName3 = fallback;

            TextNoteTypeOptions.Clear();
            foreach (string name in RecentFirst(snapshot.TextNoteTypeNames, _settings.RecentTextNoteTypeNames))
                TextNoteTypeOptions.Add(name);
            if (!string.IsNullOrEmpty(TextNoteTypeName) && !TextNoteTypeOptions.Contains(TextNoteTypeName))
                TextNoteTypeName = TextNoteTypeOptions.Count > 0 ? TextNoteTypeOptions[0] : string.Empty;

            LeaderLineStyleOptions.Clear();
            LeaderLineStyleOptions.Add(string.Empty);
            foreach (string name in snapshot.LineStyleNames) LeaderLineStyleOptions.Add(name);

            BuildTree(snapshot);

            SheetLabel = snapshot.SectionSource == SectionSourceKind.ActiveSheet
                         && !string.IsNullOrEmpty(snapshot.SheetLabel)
                ? snapshot.SheetLabel
                : "not on a sheet";

            SectionSourceNote = SourceNote(snapshot);

            ElementCountText = snapshot.Elements.Count.ToString();

            foreach (LogEntry note in snapshot.Notes) AddLog(note.Level, note.Message);
            ApplyFilters();
            RefreshCards();
        }

        /// <summary>The line under the source selector: where the sections came from, and what next.</summary>
        private string SourceNote(ModelSnapshot snapshot)
        {
            int drawable = snapshot.Sections.Count(s => s.CanDraw);

            return snapshot.SectionSource switch
            {
                SectionSourceKind.ActiveSheet =>
                    $"Every section on this sheet is ticked ({drawable}).",
                SectionSourceKind.AllInModel =>
                    $"{snapshot.Sections.Count} section(s) in this model, on a sheet or not. What each one shows is "
                    + "read once you tick it.",
                SectionSourceKind.CurrentSelection =>
                    $"{snapshot.Sections.Count} section(s) from the Project Browser selection. Select sections — or "
                    + "the sheets holding them — and press Refresh to change it.",
                _ =>
                    "The active section is on no sheet, so this is that one view. Switch the source to reach others."
            };
        }

        /// <summary>
        /// Sets <see cref="SectionSource"/> without the change handler re-reading the model — for
        /// when the reader has just told us which source it actually used.
        /// </summary>
        private void SetSourceSilently(SectionSourceKind source)
        {
#pragma warning disable MVVMTK0034 // deliberate: the field is set so the generated handler does not run
            if (_sectionSource == source) return;
            _sectionSource = source;
#pragma warning restore MVVMTK0034
            OnPropertyChanged(nameof(SectionSource));
            OnPropertyChanged(nameof(CanChoosePlacedSections));
            OnPropertyChanged(nameof(PlacedSectionsHint));
        }

        // Picking a source re-reads the model, because which sections exist is the thing it changes.
        partial void OnSectionSourceChanged(SectionSourceKind value)
        {
            OnPropertyChanged(nameof(CanChoosePlacedSections));
            OnPropertyChanged(nameof(PlacedSectionsHint));
            if (_snapshot.SectionSource == value) return;
            RefreshCommand.Execute(null);
        }

        /// <summary>The snapshot's targets for <paramref name="keys"/>, in the snapshot's order.</summary>
        private List<SectionTarget> TargetsFor(IEnumerable<long> keys)
        {
            var wanted = new HashSet<long>(keys);
            return _snapshot.Sections.Where(t => wanted.Contains(t.ViewKey)).ToList();
        }

        /// <summary>
        /// Folds a phase-two read into the snapshot: the element rows of the sections just read
        /// replace any the window held for them, and the grid and the element tree are rebuilt from
        /// the whole set.
        /// </summary>
        private void MergeElements(IEnumerable<long> keys, List<VisibleElementRow> rows)
        {
            var read = new HashSet<long>(keys);
            _snapshot.Elements.RemoveAll(r => read.Contains(r.ViewKey));
            _snapshot.Elements.AddRange(rows);

            RefreshRowsFromTargets();
            BuildTree(_snapshot);
            ElementCountText = _snapshot.Elements.Count.ToString();
            ApplyFilters();
            RefreshCards();
        }

        /// <summary>The status line while a source is being listed.</summary>
        private static string ReadingStatus(SectionSourceKind source) => source switch
        {
            SectionSourceKind.AllInModel => "Listing every section in the model…",
            SectionSourceKind.CurrentSelection => "Listing the selected sections…",
            _ => "Reading the sheet's sections…"
        };

        private void BuildTree(ModelSnapshot snapshot)
        {
            Sources.Clear();

            // The tree is built with the cascade held off: each node's tick is set as the node is
            // created, and a parent that is still half-built has nothing useful to read back.
            // Every node's state is settled once, at the end, by RefreshFromChildren.
            _gate.Suppressed = true;
            try
            {
                BuildTreeNodes(snapshot);
            }
            finally
            {
                _gate.Suppressed = false;
            }

            foreach (SourceNode source in Sources)
            {
                foreach (CategoryNode category in source.Categories)
                {
                    category.PropertyChanged += OnNodeTickChanged;
                    foreach (TypeNode type in category.Types) type.PropertyChanged += OnNodeTickChanged;
                    category.RefreshFromChildren();
                }
                source.PropertyChanged += OnNodeTickChanged;
                source.RefreshCounts();
            }
        }

        // A tick anywhere in the tree changes what the header cards and Create's CanExecute read.
        private void OnNodeTickChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(TypeNode.IsChecked)) RefreshCards();
        }

        /// <summary>Runs <paramref name="change"/> with the header cards held, then works them out once.</summary>
        private void Batched(System.Action change)
        {
            _cardsHeld = true;
            try { change(); }
            finally { _cardsHeld = false; }
            RefreshCards();
        }

        private void BuildTreeNodes(ModelSnapshot snapshot)
        {

            // One node per source, then per category, then per type, with the instances each type
            // has across every section read. Roofs and walls come first: they are what can be
            // ticked, and the rest of the list is there to be read.
            foreach (var sourceGroup in snapshot.Elements
                         .GroupBy(r => new { r.Key.LinkInstanceId, r.SourceLabel, r.Source })
                         .OrderBy(g => g.Key.Source == ElementSourceKind.Host ? 0 : 1)
                         .ThenBy(g => g.Key.SourceLabel, StringComparer.OrdinalIgnoreCase))
            {
                var sourceNode = new SourceNode(_gate)
                {
                    LinkInstanceId = sourceGroup.Key.LinkInstanceId,
                    Label = sourceGroup.Key.SourceLabel,
                    Source = sourceGroup.Key.Source
                };

                foreach (var categoryGroup in sourceGroup
                             .GroupBy(r => r.CategoryName)
                             .OrderBy(g => RoleOrder(g.First().Role))
                             .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
                {
                    ElementRole role = categoryGroup.First().Role;
                    var categoryNode = new CategoryNode(_gate, sourceNode)
                    {
                        CategoryName = categoryGroup.Key,
                        Role = role,
                        IsExpanded = role != ElementRole.Listed
                    };

                    foreach (var typeGroup in categoryGroup
                                 .GroupBy(r => r.Type)
                                 .OrderBy(g => g.First().FamilyName, StringComparer.OrdinalIgnoreCase)
                                 .ThenBy(g => g.First().TypeName, StringComparer.OrdinalIgnoreCase))
                    {
                        VisibleElementRow first = typeGroup.First();
                        categoryNode.Types.Add(new TypeNode(_gate, categoryNode)
                        {
                            Key = typeGroup.Key,
                            Label = $"{first.FamilyName} : {first.TypeName}",
                            Role = role,
                            InstanceCount = typeGroup.Select(r => r.Key).Distinct().Count(),
                            SectionCount = typeGroup.Select(r => r.ViewKey).Distinct().Count(),
                            // Roofs and walls start ticked, so a first run needs no setting up.
                            IsChecked = role != ElementRole.Listed
                        });
                    }

                    if (categoryNode.Types.Count > 0) sourceNode.Categories.Add(categoryNode);
                }

                if (sourceNode.Categories.Count > 0) Sources.Add(sourceNode);
            }
        }

        private static int RoleOrder(ElementRole role) => role switch
        {
            ElementRole.Roof => 0,
            ElementRole.Wall => 1,
            ElementRole.StructuralColumn => 2,
            ElementRole.StructuralFraming => 3,
            _ => 4
        };

        private void SetAllTypes(bool state) => Batched(() => SetAllTypesCore(state));

        private void SetAllTypesCore(bool state)
        {
            _gate.Suppressed = true;
            try
            {
                foreach (SourceNode source in Sources)
                    foreach (CategoryNode category in source.Categories)
                        foreach (TypeNode type in category.Types)
                            if (type.IsSelectable && type.IsVisible) type.IsChecked = state;
            }
            finally
            {
                _gate.Suppressed = false;
            }

            foreach (SourceNode source in Sources)
            {
                foreach (CategoryNode category in source.Categories) category.RefreshFromChildren();
                source.RefreshCounts();
            }
        }

        /// <summary>
        /// Returns <paramref name="all"/> reordered so that names in <paramref name="recent"/>
        /// come first (in their recent order), followed by the rest in their original order.
        /// </summary>
        private static IEnumerable<string> RecentFirst(IEnumerable<string> all, List<string> recent)
        {
            if (recent == null || recent.Count == 0) return all;
            var allList = all.ToList();
            var allSet = new HashSet<string>(allList, StringComparer.OrdinalIgnoreCase);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var result = new List<string>(allList.Count);
            foreach (string r in recent)
            {
                if (!string.IsNullOrEmpty(r) && allSet.Contains(r) && seen.Add(r))
                    result.Add(r);
            }
            foreach (string name in allList)
            {
                if (seen.Add(name)) result.Add(name);
            }
            return result;
        }

        /// <summary>
        /// Prepends the type names used in this run to the recent lists in settings (capped at 10).
        /// </summary>
        private void RecordRecentTypes()
        {
            PrependRecent(_settings.RecentTextNoteTypeNames, TextNoteTypeName);
            PrependRecent(_settings.RecentFilledRegionTypeNames, FilledRegionTypeName1);
            PrependRecent(_settings.RecentFilledRegionTypeNames, FilledRegionTypeName2);
            PrependRecent(_settings.RecentFilledRegionTypeNames, FilledRegionTypeName3);
        }

        private static void PrependRecent(List<string> recent, string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            recent.RemoveAll(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
            recent.Insert(0, name);
            if (recent.Count > 10) recent.RemoveRange(10, recent.Count - 10);
        }

        private bool HasOption(string name) => LineStyleOptions.Any(o => o.Name == (name ?? string.Empty));

        private LineStyleOption FindOption(string name)
            => LineStyleOptions.FirstOrDefault(o => o.Name == (name ?? string.Empty)) ?? LineStyleOptions.FirstOrDefault();

        private void ApplyFilters()
        {
            string needle = (SearchText ?? string.Empty).Trim();
            bool hasNeedle = needle.Length > 0;

            foreach (SourceNode source in Sources)
            {
                foreach (CategoryNode category in source.Categories)
                {
                    bool categoryAllowed = ShowAllCategories || category.Role != ElementRole.Listed;

                    foreach (TypeNode type in category.Types)
                    {
                        bool matches = !hasNeedle
                            || category.CategoryName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0
                            || type.Label.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0
                            || source.Label.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
                        type.IsVisible = categoryAllowed && matches;
                    }

                    category.IsVisible = category.Types.Any(t => t.IsVisible);
                }

                source.IsVisible = source.Categories.Any(c => c.IsVisible);
            }
        }

        /// <summary>Updates the header cards from the current ticks.</summary>
        public void RefreshCards()
        {
            if (_cardsHeld) return;

            TickedSectionsText = $"{_ticked.Count} / {_allRows.Count}";

            var types = Sources
                .SelectMany(s => s.Categories)
                .SelectMany(c => c.Types)
                .Where(t => t.IsChecked)
                .ToList();
            RoofTypesTicked = types.Count(t => t.Role == ElementRole.Roof);
            WallTypesTicked = types.Count(t => t.Role == ElementRole.Wall);
            StructuralTypesTicked = types.Count(t =>
                t.Role == ElementRole.StructuralColumn || t.Role == ElementRole.StructuralFraming);

            CreateCommand.NotifyCanExecuteChanged();
            RefreshCommand.NotifyCanExecuteChanged();
            ReadElementsCommand.NotifyCanExecuteChanged();
        }

        // ── Revit plumbing ────────────────────────────────────────────────────

        /// <summary>True while no request is in flight, so a second one cannot be queued.</summary>
        private bool CanQueue() => !IsRunning;

        /// <summary>Re-checks every command that depends on a run being in flight.</summary>
        private void NotifyCommands()
        {
            CreateCommand.NotifyCanExecuteChanged();
            RefreshCommand.NotifyCanExecuteChanged();
            ReadElementsCommand.NotifyCanExecuteChanged();
        }

        /// <summary>
        /// A tick changed: read what the newly ticked sections show, once the user has stopped
        /// clicking. The wait is what keeps ticking ten rows from queueing ten reads; the read
        /// itself still goes through Revit's API context like everything else.
        /// </summary>
        private void OnTicksChanged()
        {
            NotifyCommands();
            if (_readDebounce == null)
            {
                _readDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
                _readDebounce.Tick += (_, _) =>
                {
                    _readDebounce.Stop();
                    if (CanReadElements()) ReadElementsCommand.Execute(null);
                };
            }

            _readDebounce.Stop();
            _readDebounce.Start();
        }

        /// <summary>
        /// Queues <paramref name="work"/> for Revit's API context and shows
        /// <paramref name="status"/> while it runs. Returns false when a request is already in
        /// flight.
        /// </summary>
        private bool Queue(string status, Action<UIApplication> work)
        {
            if (IsRunning) return false;

            IsRunning = true;
            OnPropertyChanged(nameof(IsBusy));
            SummaryText = status;
            NotifyCommands();

            _handler.Queue(app =>
            {
                try
                {
                    work(app);
                }
                finally
                {
                    IsRunning = false;
                    OnPropertyChanged(nameof(IsBusy));
                    SummaryText = string.Empty;
                    NotifyCommands();
                }
            });
            _event.Raise();
            return true;
        }

        /// <summary>
        /// False, with a line in the log, when the document in front of the user is no longer the
        /// one the window opened on — ids read from the old one would name the wrong elements.
        /// </summary>
        private bool CheckDocument(Document doc)
        {
            if (doc == null)
            {
                AddLog(LogLevel.Error, "No project is open. Open the sheet again and reopen the tool.");
                return false;
            }
            if (!string.Equals(doc.Title, _documentTitle, StringComparison.Ordinal))
            {
                AddLog(LogLevel.Error,
                    $"The active project is now '{doc.Title}', not '{_documentTitle}'. Close this window and run the tool again there.");
                return false;
            }
            if (doc.IsReadOnly)
            {
                AddLog(LogLevel.Error, "The project is read-only — nothing can be created.");
                return false;
            }
            return true;
        }

        /// <summary>Writes the window's choices to %AppData% — called as the window closes.</summary>
        public void SaveSettings()
        {
            _settings.RoofLineStyleName = RoofLineStyleName ?? string.Empty;
            _settings.WallLineStyleName = WallLineStyleName ?? string.Empty;
            _settings.DrawRoofProfile = DrawRoofProfile;
            _settings.DrawWallLines = DrawWallLines;
            _settings.AdjacencyToleranceMm = AdjacencyToleranceMm;
            _settings.RoofTop = RoofTop;
            _settings.RoofBottom = RoofBottom;
            _settings.RoofLeft = RoofLeft;
            _settings.RoofRight = RoofRight;
            _settings.WallFace = WallFace;
            _settings.SkipExistingLines = SkipExistingLines;
            _settings.ShowAllCategories = ShowAllCategories;
            _settings.DrawStructuralLines = DrawStructuralLines;
            _settings.StructuralTop = StructuralTop;
            _settings.StructuralLeft = StructuralLeft;
            _settings.StructuralRight = StructuralRight;
            _settings.StructuralMode = StructuralMode;
            _settings.PlaceTextNote1 = PlaceTextNote1;
            _settings.TextNote1 = TextNote1 ?? string.Empty;
            _settings.TextNote1Position = TextNote1Position;
            _settings.TextNote1Mode = TextNote1Mode;
            _settings.TextNote1GapMm = TextNote1GapMm;
            _settings.PlaceTextNote2 = PlaceTextNote2;
            _settings.TextNote2 = TextNote2 ?? string.Empty;
            _settings.TextNote2Position = TextNote2Position;
            _settings.TextNote2Mode = TextNote2Mode;
            _settings.TextNote2GapMm = TextNote2GapMm;
            _settings.PlaceTextNote3 = PlaceTextNote3;
            _settings.TextNote3 = TextNote3 ?? string.Empty;
            _settings.TextNote3Position = TextNote3Position;
            _settings.TextNote3Mode = TextNote3Mode;
            _settings.TextNote3GapMm = TextNote3GapMm;
            _settings.TextNoteOutsideOffsetMm = TextNoteOutsideOffsetMm;
            _settings.TextNoteLeaderStyleName = TextNoteLeaderStyleName ?? string.Empty;
            _settings.TextNoteTypeName = TextNoteTypeName ?? string.Empty;
            _settings.PlaceFilledRegion1 = PlaceFilledRegion1;
            _settings.FilledRegionTypeName1 = FilledRegionTypeName1 ?? string.Empty;
            _settings.FilledRegion1PlaceCentreText = FilledRegion1PlaceCentreText;
            _settings.FilledRegion1CentreText = FilledRegion1CentreText ?? string.Empty;
            _settings.FilledRegion1Mode = FilledRegion1Mode;
            _settings.FilledRegion1GapMm = FilledRegion1GapMm;
            _settings.FilledRegion1WidthMm = FilledRegion1WidthMm;
            _settings.FilledRegion1HeightMm = FilledRegion1HeightMm;
            _settings.PlaceFilledRegion2 = PlaceFilledRegion2;
            _settings.FilledRegionTypeName2 = FilledRegionTypeName2 ?? string.Empty;
            _settings.FilledRegion2PlaceCentreText = FilledRegion2PlaceCentreText;
            _settings.FilledRegion2CentreText = FilledRegion2CentreText ?? string.Empty;
            _settings.FilledRegion2Mode = FilledRegion2Mode;
            _settings.FilledRegion2GapMm = FilledRegion2GapMm;
            _settings.FilledRegion2WidthMm = FilledRegion2WidthMm;
            _settings.FilledRegion2HeightMm = FilledRegion2HeightMm;
            _settings.PlaceFilledRegion3 = PlaceFilledRegion3;
            _settings.FilledRegionTypeName3 = FilledRegionTypeName3 ?? string.Empty;
            _settings.FilledRegion3PlaceCentreText = FilledRegion3PlaceCentreText;
            _settings.FilledRegion3CentreText = FilledRegion3CentreText ?? string.Empty;
            _settings.FilledRegion3Mode = FilledRegion3Mode;
            _settings.FilledRegion3GapMm = FilledRegion3GapMm;
            _settings.FilledRegion3WidthMm = FilledRegion3WidthMm;
            _settings.FilledRegion3HeightMm = FilledRegion3HeightMm;

            // ActiveViewOnly is a fallback the collector falls into, not a source to reopen on, so
            // the sheet is saved in its place.
            _settings.SectionSource = SectionSource == SectionSourceKind.ActiveViewOnly
                ? SectionSourceKind.ActiveSheet
                : SectionSource;
            _settings.Grid = State;

            SettingsService<SectionRoofLinesSettings>.Save(
                SectionRoofDetailLinesCommand.SettingsFolder,
                SectionRoofDetailLinesCommand.SettingsFileName,
                _settings.Normalize());
        }
    }
}
