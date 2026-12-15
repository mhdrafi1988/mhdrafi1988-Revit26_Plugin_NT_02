namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Models
{
    /// <summary>Where a visible element comes from: the host model, or a loaded Revit link.</summary>
    public enum ElementSourceKind
    {
        /// <summary>An element of the document the tool runs in.</summary>
        Host,

        /// <summary>An element of a loaded <see cref="Autodesk.Revit.DB.RevitLinkInstance"/>.</summary>
        Link
    }

    /// <summary>
    /// What a listed element type may be used for. Only roofs and walls draw lines;
    /// every other category is listed so the section's contents can be read and
    /// exported, but cannot be ticked.
    /// </summary>
    public enum ElementRole
    {
        /// <summary>Listed for information only — no lines are drawn from it.</summary>
        Listed,

        /// <summary>Roofs: the whole cut profile is traced.</summary>
        Roof,

        /// <summary>Walls: one vertical line over the wall's visible height, when the wall is
        /// adjacent to a ticked roof's cut profile.</summary>
        Wall,

        /// <summary>Structural columns: cut profile traced by side.</summary>
        StructuralColumn,

        /// <summary>Structural framing: cut profile traced by side.</summary>
        StructuralFraming
    }

    /// <summary>
    /// Which side of a cut profile an edge is on, read from the side the material lies on rather
    /// than from where the edge sits in the profile — so the underside of a roof is the bottom
    /// whether the roof is flat, sloped or stepped, and the head of an opening the section passes
    /// through is a bottom edge too, because that is the face you see from below.
    /// </summary>
    public enum ProfileSide
    {
        /// <summary>The edge faces up: the top surface of the element.</summary>
        Top,

        /// <summary>The edge faces down: the underside, or the soffit over an opening.</summary>
        Bottom,

        /// <summary>The edge faces left across the view.</summary>
        Left,

        /// <summary>The edge faces right across the view.</summary>
        Right
    }

    /// <summary>
    /// Which face of an adjacent wall gets a line. <see cref="NearerRoof"/> is the behaviour the
    /// tool shipped with in 1.0.0 and stays the default.
    /// </summary>
    public enum WallFaceChoice
    {
        /// <summary>Only the face nearer the ticked roof's cut profile.</summary>
        NearerRoof,

        /// <summary>Every face of the wall's cut profile.</summary>
        BothFaces,

        /// <summary>Only the leftmost face across the view.</summary>
        LeftOnly,

        /// <summary>Only the rightmost face across the view.</summary>
        RightOnly
    }

    /// <summary>
    /// Where the sections a run can cover come from. The user picks between the first three in the
    /// window; <see cref="ActiveViewOnly"/> is the fallback the tool falls into by itself.
    /// </summary>
    public enum SectionSourceKind
    {
        /// <summary>
        /// Every section view placed on the active sheet — what V001 did, and still the default
        /// whenever a sheet, or a section placed on one, is open.
        /// </summary>
        ActiveSheet,

        /// <summary>
        /// Every section and detail view in the document, whether or not it is on a sheet. Whether
        /// the placed ones are listed is the grid's own
        /// <see cref="Grid.GridState.IncludePlacedSections"/> switch.
        /// </summary>
        AllInModel,

        /// <summary>
        /// The section and detail views selected in the project browser. A selected sheet stands for
        /// its own sections, so picking a few sheets is a quick multi-sheet run.
        /// </summary>
        CurrentSelection,

        /// <summary>The active section view alone, because it is on no sheet.</summary>
        ActiveViewOnly
    }

    /// <summary>
    /// How structural column/framing lines relate to roofs: independently, or only when
    /// adjacent to a ticked roof's cut profile.
    /// </summary>
    public enum StructuralLineMode
    {
        /// <summary>Draw on any ticked structural element, regardless of roof proximity.</summary>
        Independent,

        /// <summary>Draw only when the structural element is adjacent to a ticked roof.</summary>
        AdjacentToRoof
    }

    /// <summary>How a text note slot is placed: at a named position, tiled, or outside the crop box.</summary>
    public enum TextNotePlacementMode
    {
        /// <summary>Place at a single <see cref="TextNotePosition"/> inside the crop box.</summary>
        Position,

        /// <summary>Tile across the crop box in a grid with a fixed centre-to-centre gap.</summary>
        Distributed,

        /// <summary>Place to the right of the crop box, inside the annotation crop, with a leader
        /// line and auto-expanded annotation crop region.</summary>
        Outside
    }

    /// <summary>How a filled region slot is placed: at the centre, or tiled across the crop box.</summary>
    public enum FilledRegionPlacementMode
    {
        /// <summary>Place side by side at the centre of the crop box (current behaviour).</summary>
        Position,

        /// <summary>Tile across the crop box in a grid with a fixed centre-to-centre gap.</summary>
        Distributed
    }

    /// <summary>
    /// Where a text note is placed inside the section view's crop box.
    /// </summary>
    public enum TextNotePosition
    {
        /// <summary>Top-left corner of the crop box.</summary>
        TopLeft,

        /// <summary>Top edge, horizontally centred.</summary>
        TopCentre,

        /// <summary>Top-right corner of the crop box.</summary>
        TopRight,

        /// <summary>Left edge, vertically centred.</summary>
        CentreLeft,

        /// <summary>Dead centre of the crop box.</summary>
        Centre,

        /// <summary>Right edge, vertically centred.</summary>
        CentreRight,

        /// <summary>Bottom-left corner of the crop box.</summary>
        BottomLeft,

        /// <summary>Bottom edge, horizontally centred.</summary>
        BottomCentre,

        /// <summary>Bottom-right corner of the crop box.</summary>
        BottomRight
    }
}
