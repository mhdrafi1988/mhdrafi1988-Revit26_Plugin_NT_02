using System;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Models
{
    /// <summary>
    /// What the window remembers between runs, saved to
    /// %AppData%\Revit26_Plugin_Revised\SectionRoofDetailLines\settings_v004.json — its own file in
    /// the folder V001/V002 use, so versions can be run side by side without overwriting each
    /// other's choices. On first run V003 reads V002's settings_v002.json to seed itself.
    /// <para>
    /// <see cref="Version"/> is written so a later release can read an older file and migrate it;
    /// <see cref="Normalize"/> brings any out-of-range or missing value back to a usable default,
    /// so a hand-edited or older file never stops the tool from opening.
    /// </para>
    /// </summary>
    public sealed class SectionRoofLinesSettings
    {
        /// <summary>Largest number of sections one run covers. The sheet's sections are capped
        /// at this when none are ticked by hand.</summary>
        public const int MaxSectionsPerRun = 10;

        /// <summary>
        /// Schema version of this file. 1 = what tool 1.0.0 wrote; 2 = adds the per-side roof
        /// choices and <see cref="WallFace"/>; 3 = adds <see cref="SectionSource"/> and
        /// <see cref="Grid"/>. An older file is read and migrated by <see cref="Normalize"/>, never
        /// rejected.
        /// <para>
        /// 0 is the default of a fresh instance — which is what the settings service hands back when
        /// there is no file to read. <see cref="Normalize"/> raises it to the current version, so
        /// anything that has been normalized reads as 3 and only an unread instance reads as 0.
        /// That is how the command tells "V002 has no settings yet" from "V002 has settings", and so
        /// whether to seed itself from V001's file.
        /// </para>
        /// </summary>
        public int Version { get; set; }

        /// <summary>
        /// Where the window lists sections from when it opens. <see cref="SectionSourceKind.ActiveSheet"/>
        /// is V001's behaviour and stays the default, so an existing settings file opens the way it
        /// always did. The command overrides it with
        /// <see cref="SectionSourceKind.AllInModel"/> when the active view is on no sheet.
        /// </summary>
        public SectionSourceKind SectionSource { get; set; } = SectionSourceKind.ActiveSheet;

        /// <summary>
        /// What the sections grid remembers: which sections are listed at all, the column filters,
        /// the sort, the grouping and the column layout. Never null after
        /// <see cref="Normalize"/>.
        /// </summary>
        public Grid.GridState Grid { get; set; } = new();

        /// <summary>Line style for the roof cut profile. Empty = the view's default line style.</summary>
        public string RoofLineStyleName { get; set; } = string.Empty;

        /// <summary>Line style for the wall lines. Empty = the view's default line style.</summary>
        public string WallLineStyleName { get; set; } = string.Empty;

        /// <summary>Draw the cut profile of every ticked roof.</summary>
        public bool DrawRoofProfile { get; set; } = true;

        /// <summary>Draw the edges of a roof's cut profile that face up — its top surface.</summary>
        public bool RoofTop { get; set; } = true;

        /// <summary>Draw the edges that face down — the underside, and the soffit over any opening
        /// the section passes through.</summary>
        public bool RoofBottom { get; set; } = true;

        /// <summary>Draw the edges that face left across the view.</summary>
        public bool RoofLeft { get; set; } = true;

        /// <summary>Draw the edges that face right across the view.</summary>
        public bool RoofRight { get; set; } = true;

        /// <summary>Draw a vertical line on walls adjacent to a ticked roof's cut profile.</summary>
        public bool DrawWallLines { get; set; } = true;

        /// <summary>How close a wall's cut profile must come to a roof's cut profile to count as
        /// adjacent, in millimetres.</summary>
        public double AdjacencyToleranceMm { get; set; } = 50.0;

        /// <summary>Which face of an adjacent wall gets a line.</summary>
        public WallFaceChoice WallFace { get; set; } = WallFaceChoice.NearerRoof;

        /// <summary>
        /// Version-1 name for "both faces". Kept so a settings file written by tool 1.0.0 still
        /// reads, and migrated into <see cref="WallFace"/> by <see cref="Normalize"/>; nothing in
        /// the tool reads it after that.
        /// </summary>
        public bool WallLineOnBothFaces { get; set; }

        /// <summary>Leave out a line that matches one already in the view (same style, same ends
        /// within tolerance), so a second run does not stack duplicates.</summary>
        public bool SkipExistingLines { get; set; } = true;

        /// <summary>Show every category in the element list, not only roofs and walls.</summary>
        public bool ShowAllCategories { get; set; } = true;

        // ── V003 fields ──────────────────────────────────────────────────

        /// <summary>Draw the cut profile of ticked structural columns and framing.</summary>
        public bool DrawStructuralLines { get; set; }

        /// <summary>Draw the top edges of structural elements' cut profiles.</summary>
        public bool StructuralTop { get; set; } = true;

        /// <summary>Draw the left edges of structural elements' cut profiles.</summary>
        public bool StructuralLeft { get; set; } = true;

        /// <summary>Draw the right edges of structural elements' cut profiles.</summary>
        public bool StructuralRight { get; set; } = true;

        /// <summary>How structural lines relate to roofs.</summary>
        public StructuralLineMode StructuralMode { get; set; } = StructuralLineMode.Independent;

        // ── V004 fields: individual text notes ────────────────────────────

        /// <summary>Place text note 1.</summary>
        public bool PlaceTextNote1 { get; set; }

        /// <summary>First free-form text note.</summary>
        public string TextNote1 { get; set; } = string.Empty;

        /// <summary>Where text note 1 is placed in the section view.</summary>
        public TextNotePosition TextNote1Position { get; set; } = TextNotePosition.TopLeft;

        /// <summary>How text note 1 is placed: single position or distributed grid.</summary>
        public TextNotePlacementMode TextNote1Mode { get; set; } = TextNotePlacementMode.Position;

        /// <summary>Centre-to-centre gap in mm when text note 1 is distributed.</summary>
        public double TextNote1GapMm { get; set; } = 200.0;

        /// <summary>Place text note 2.</summary>
        public bool PlaceTextNote2 { get; set; }

        /// <summary>Second free-form text note.</summary>
        public string TextNote2 { get; set; } = string.Empty;

        /// <summary>Where text note 2 is placed in the section view.</summary>
        public TextNotePosition TextNote2Position { get; set; } = TextNotePosition.TopCentre;

        /// <summary>How text note 2 is placed: single position or distributed grid.</summary>
        public TextNotePlacementMode TextNote2Mode { get; set; } = TextNotePlacementMode.Position;

        /// <summary>Centre-to-centre gap in mm when text note 2 is distributed.</summary>
        public double TextNote2GapMm { get; set; } = 200.0;

        /// <summary>Place text note 3.</summary>
        public bool PlaceTextNote3 { get; set; }

        /// <summary>Third free-form text note.</summary>
        public string TextNote3 { get; set; } = string.Empty;

        /// <summary>Where text note 3 is placed in the section view.</summary>
        public TextNotePosition TextNote3Position { get; set; } = TextNotePosition.TopRight;

        /// <summary>How text note 3 is placed: single position or distributed grid.</summary>
        public TextNotePlacementMode TextNote3Mode { get; set; } = TextNotePlacementMode.Position;

        /// <summary>Centre-to-centre gap in mm when text note 3 is distributed.</summary>
        public double TextNote3GapMm { get; set; } = 200.0;

        // ── V004 fields: Outside mode (text notes to the right of the crop box) ──

        /// <summary>Selected TextNoteType name from the project. Empty = first available.</summary>
        public string TextNoteTypeName { get; set; } = string.Empty;

        /// <summary>Horizontal offset in mm from the crop box right edge when a text note is placed
        /// Outside. The annotation crop is expanded by this amount plus a margin.</summary>
        public double TextNoteOutsideOffsetMm { get; set; } = 50.0;

        /// <summary>Line style name for the horizontal leader line drawn from the crop box edge to
        /// the text note in Outside mode. Empty = the view's default line style.</summary>
        public string TextNoteLeaderStyleName { get; set; } = string.Empty;

        // ── V004 fields: individual filled regions ───────────────────────

        /// <summary>Place filled region 1.</summary>
        public bool PlaceFilledRegion1 { get; set; }

        /// <summary>Hatch type name for filled region 1.</summary>
        public string FilledRegionTypeName1 { get; set; } = string.Empty;

        /// <summary>Place a text note at the centre of filled region 1.</summary>
        public bool FilledRegion1PlaceCentreText { get; set; }

        /// <summary>Text placed at the centre of filled region 1.</summary>
        public string FilledRegion1CentreText { get; set; } = string.Empty;

        /// <summary>How filled region 1 is placed: single position or distributed grid.</summary>
        public FilledRegionPlacementMode FilledRegion1Mode { get; set; } = FilledRegionPlacementMode.Position;

        /// <summary>Centre-to-centre gap in mm when filled region 1 is distributed.</summary>
        public double FilledRegion1GapMm { get; set; } = 200.0;

        /// <summary>Tile width in mm when filled region 1 is distributed.</summary>
        public double FilledRegion1WidthMm { get; set; } = 100.0;

        /// <summary>Tile height in mm when filled region 1 is distributed.</summary>
        public double FilledRegion1HeightMm { get; set; } = 100.0;

        /// <summary>Place filled region 2.</summary>
        public bool PlaceFilledRegion2 { get; set; }

        /// <summary>Hatch type name for filled region 2.</summary>
        public string FilledRegionTypeName2 { get; set; } = string.Empty;

        /// <summary>Place a text note at the centre of filled region 2.</summary>
        public bool FilledRegion2PlaceCentreText { get; set; }

        /// <summary>Text placed at the centre of filled region 2.</summary>
        public string FilledRegion2CentreText { get; set; } = string.Empty;

        /// <summary>How filled region 2 is placed: single position or distributed grid.</summary>
        public FilledRegionPlacementMode FilledRegion2Mode { get; set; } = FilledRegionPlacementMode.Position;

        /// <summary>Centre-to-centre gap in mm when filled region 2 is distributed.</summary>
        public double FilledRegion2GapMm { get; set; } = 200.0;

        /// <summary>Tile width in mm when filled region 2 is distributed.</summary>
        public double FilledRegion2WidthMm { get; set; } = 100.0;

        /// <summary>Tile height in mm when filled region 2 is distributed.</summary>
        public double FilledRegion2HeightMm { get; set; } = 100.0;

        /// <summary>Place filled region 3.</summary>
        public bool PlaceFilledRegion3 { get; set; }

        /// <summary>Hatch type name for filled region 3.</summary>
        public string FilledRegionTypeName3 { get; set; } = string.Empty;

        /// <summary>Place a text note at the centre of filled region 3.</summary>
        public bool FilledRegion3PlaceCentreText { get; set; }

        /// <summary>Text placed at the centre of filled region 3.</summary>
        public string FilledRegion3CentreText { get; set; } = string.Empty;

        /// <summary>How filled region 3 is placed: single position or distributed grid.</summary>
        public FilledRegionPlacementMode FilledRegion3Mode { get; set; } = FilledRegionPlacementMode.Position;

        /// <summary>Centre-to-centre gap in mm when filled region 3 is distributed.</summary>
        public double FilledRegion3GapMm { get; set; } = 200.0;

        /// <summary>Tile width in mm when filled region 3 is distributed.</summary>
        public double FilledRegion3WidthMm { get; set; } = 100.0;

        /// <summary>Tile height in mm when filled region 3 is distributed.</summary>
        public double FilledRegion3HeightMm { get; set; } = 100.0;

        // ── V004 fields: recent type tracking ────────────────────────────

        /// <summary>Recently used TextNoteType names, most recent first (capped at 10).</summary>
        public System.Collections.Generic.List<string> RecentTextNoteTypeNames { get; set; } = new();

        /// <summary>Recently used FilledRegionType names, most recent first (capped at 10).</summary>
        public System.Collections.Generic.List<string> RecentFilledRegionTypeNames { get; set; } = new();

        // ── V003 compat fields (read during migration, not used at runtime) ──

        /// <summary>V003 single toggle — migrated into individual PlaceTextNote1/2/3.</summary>
        public bool PlaceTextNotes { get; set; }

        /// <summary>V003 single toggle — migrated into individual PlaceFilledRegion1/2/3.</summary>
        public bool PlaceFilledRegions { get; set; }

        /// <summary>V003 single type — migrated into individual FilledRegionTypeName1/2/3.</summary>
        public string FilledRegionTypeName { get; set; } = string.Empty;

        /// <summary>The sides of a structural element's cut profile to draw, as a set.</summary>
        public System.Collections.Generic.HashSet<ProfileSide> StructuralSides()
        {
            var sides = new System.Collections.Generic.HashSet<ProfileSide>();
            if (StructuralTop) sides.Add(ProfileSide.Top);
            if (StructuralLeft) sides.Add(ProfileSide.Left);
            if (StructuralRight) sides.Add(ProfileSide.Right);
            return sides;
        }

        /// <summary>The sides of a roof's cut profile to draw, as a set.</summary>
        public System.Collections.Generic.HashSet<ProfileSide> RoofSides()
        {
            var sides = new System.Collections.Generic.HashSet<ProfileSide>();
            if (RoofTop) sides.Add(ProfileSide.Top);
            if (RoofBottom) sides.Add(ProfileSide.Bottom);
            if (RoofLeft) sides.Add(ProfileSide.Left);
            if (RoofRight) sides.Add(ProfileSide.Right);
            return sides;
        }

        /// <summary>
        /// Returns this instance with every value inside its allowed range — call right after
        /// loading. Never returns null.
        /// </summary>
        public SectionRoofLinesSettings Normalize()
        {
            // A file from tool 1.0.0 (version 1) has no side choices and no WallFace: its "both
            // faces" flag is what carried that decision, so it is read once and carried over.
            // Afterwards the file is version 2 and the flag is ignored. Version 0 is a fresh
            // instance, where the flag is false and this step does nothing.
            if (Version < 2)
            {
                if (WallLineOnBothFaces) WallFace = WallFaceChoice.BothFaces;
                Version = 2;
            }

            // A version-2 file is one V001 wrote: it has no source and no grid state, so the
            // defaults above stand — which are V001's own behaviour, the active sheet with placed
            // sections listed. Nothing to carry over, so the bump is all this step does.
            if (Version < 3) Version = 3;

            if (Version < 4)
            {
                if (DrawStructuralLines && !StructuralTop && !StructuralLeft && !StructuralRight)
                    StructuralTop = StructuralLeft = StructuralRight = true;
                Version = 4;
            }

            if (Version < 5)
            {
                // Migrate V003 single toggles to V004 individual toggles.
                if (PlaceTextNotes)
                {
                    if (!string.IsNullOrWhiteSpace(TextNote1)) PlaceTextNote1 = true;
                    if (!string.IsNullOrWhiteSpace(TextNote2)) PlaceTextNote2 = true;
                    if (!string.IsNullOrWhiteSpace(TextNote3)) PlaceTextNote3 = true;
                }
                if (PlaceFilledRegions)
                {
                    PlaceFilledRegion1 = true;
                    PlaceFilledRegion2 = true;
                }
                if (!string.IsNullOrWhiteSpace(FilledRegionTypeName))
                {
                    if (string.IsNullOrEmpty(FilledRegionTypeName1)) FilledRegionTypeName1 = FilledRegionTypeName;
                    if (string.IsNullOrEmpty(FilledRegionTypeName2)) FilledRegionTypeName2 = FilledRegionTypeName;
                }
                Version = 5;
            }

            // Version 6: distributed placement modes — new fields default to Position / 200 mm /
            // 100×100 mm, so an older file opens the same way it always did. Nothing to migrate.
            if (Version < 6) Version = 6;

            // Version 7: recent type name tracking — empty lists by default, nothing to migrate.
            if (Version < 7) Version = 7;

            if (!System.Enum.IsDefined(typeof(SectionSourceKind), SectionSource))
                SectionSource = SectionSourceKind.ActiveSheet;

            // ActiveViewOnly is a fallback the collector falls into, never a choice to reopen on.
            if (SectionSource == SectionSourceKind.ActiveViewOnly)
                SectionSource = SectionSourceKind.ActiveSheet;

            Grid ??= new Grid.GridState();
            Grid.Normalize();

            RoofLineStyleName ??= string.Empty;
            WallLineStyleName ??= string.Empty;
            if (double.IsNaN(AdjacencyToleranceMm) || double.IsInfinity(AdjacencyToleranceMm))
                AdjacencyToleranceMm = 50.0;
            AdjacencyToleranceMm = Math.Min(1000.0, Math.Max(0.1, AdjacencyToleranceMm));
            if (!DrawRoofProfile && !DrawWallLines) DrawRoofProfile = true;

            // Drawing the roof profile with no side chosen would create nothing and say nothing,
            // so an empty choice comes back as the whole profile — what 1.0.0 drew.
            if (DrawRoofProfile && !RoofTop && !RoofBottom && !RoofLeft && !RoofRight)
                RoofTop = RoofBottom = RoofLeft = RoofRight = true;

            if (!System.Enum.IsDefined(typeof(WallFaceChoice), WallFace))
                WallFace = WallFaceChoice.NearerRoof;

            WallLineOnBothFaces = WallFace == WallFaceChoice.BothFaces;

            if (!System.Enum.IsDefined(typeof(StructuralLineMode), StructuralMode))
                StructuralMode = StructuralLineMode.Independent;
            TextNote1 ??= string.Empty;
            TextNote2 ??= string.Empty;
            TextNote3 ??= string.Empty;
            if (!System.Enum.IsDefined(typeof(TextNotePosition), TextNote1Position))
                TextNote1Position = TextNotePosition.TopLeft;
            if (!System.Enum.IsDefined(typeof(TextNotePosition), TextNote2Position))
                TextNote2Position = TextNotePosition.TopCentre;
            if (!System.Enum.IsDefined(typeof(TextNotePosition), TextNote3Position))
                TextNote3Position = TextNotePosition.TopRight;
            FilledRegionTypeName ??= string.Empty;
            FilledRegionTypeName1 ??= string.Empty;
            FilledRegionTypeName2 ??= string.Empty;
            FilledRegionTypeName3 ??= string.Empty;
            FilledRegion1CentreText ??= string.Empty;
            FilledRegion2CentreText ??= string.Empty;
            FilledRegion3CentreText ??= string.Empty;

            // Clamp distributed-mode fields.
            if (!System.Enum.IsDefined(typeof(TextNotePlacementMode), TextNote1Mode))
                TextNote1Mode = TextNotePlacementMode.Position;
            if (!System.Enum.IsDefined(typeof(TextNotePlacementMode), TextNote2Mode))
                TextNote2Mode = TextNotePlacementMode.Position;
            if (!System.Enum.IsDefined(typeof(TextNotePlacementMode), TextNote3Mode))
                TextNote3Mode = TextNotePlacementMode.Position;
            TextNote1GapMm = ClampGap(TextNote1GapMm);
            TextNote2GapMm = ClampGap(TextNote2GapMm);
            TextNote3GapMm = ClampGap(TextNote3GapMm);
            TextNoteTypeName ??= string.Empty;
            TextNoteLeaderStyleName ??= string.Empty;
            if (double.IsNaN(TextNoteOutsideOffsetMm) || double.IsInfinity(TextNoteOutsideOffsetMm))
                TextNoteOutsideOffsetMm = 50.0;
            TextNoteOutsideOffsetMm = Math.Min(1000.0, Math.Max(5.0, TextNoteOutsideOffsetMm));

            if (!System.Enum.IsDefined(typeof(FilledRegionPlacementMode), FilledRegion1Mode))
                FilledRegion1Mode = FilledRegionPlacementMode.Position;
            if (!System.Enum.IsDefined(typeof(FilledRegionPlacementMode), FilledRegion2Mode))
                FilledRegion2Mode = FilledRegionPlacementMode.Position;
            if (!System.Enum.IsDefined(typeof(FilledRegionPlacementMode), FilledRegion3Mode))
                FilledRegion3Mode = FilledRegionPlacementMode.Position;
            FilledRegion1GapMm = ClampGap(FilledRegion1GapMm);
            FilledRegion2GapMm = ClampGap(FilledRegion2GapMm);
            FilledRegion3GapMm = ClampGap(FilledRegion3GapMm);
            FilledRegion1WidthMm = ClampSize(FilledRegion1WidthMm);
            FilledRegion1HeightMm = ClampSize(FilledRegion1HeightMm);
            FilledRegion2WidthMm = ClampSize(FilledRegion2WidthMm);
            FilledRegion2HeightMm = ClampSize(FilledRegion2HeightMm);
            FilledRegion3WidthMm = ClampSize(FilledRegion3WidthMm);
            FilledRegion3HeightMm = ClampSize(FilledRegion3HeightMm);

            RecentTextNoteTypeNames ??= new();
            if (RecentTextNoteTypeNames.Count > 10)
                RecentTextNoteTypeNames.RemoveRange(10, RecentTextNoteTypeNames.Count - 10);
            RecentFilledRegionTypeNames ??= new();
            if (RecentFilledRegionTypeNames.Count > 10)
                RecentFilledRegionTypeNames.RemoveRange(10, RecentFilledRegionTypeNames.Count - 10);

            return this;
        }

        private static double ClampGap(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return 200.0;
            return Math.Min(5000.0, Math.Max(10.0, v));
        }

        private static double ClampSize(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return 100.0;
            return Math.Min(1000.0, Math.Max(5.0, v));
        }
    }
}
