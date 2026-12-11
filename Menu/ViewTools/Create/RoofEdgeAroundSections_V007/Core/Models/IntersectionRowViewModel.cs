using CommunityToolkit.Mvvm.ComponentModel;

namespace Revit26_Plugin_Revised.RoofEdgeAroundSections.V007
{
    /// <summary>
    /// One row in the intersection confirmation popup: a planned section that
    /// belongs to an intersection group, with a checkbox to keep or exclude it.
    /// </summary>
    public partial class IntersectionRowViewModel : ObservableObject
    {
        public int GroupIndex { get; }
        public PlannedSection Section { get; }
        public string SectionViewName => Section.SectionViewName ?? "—";
        public string RoofDisplayName => Section.RoofDisplayName;
        public string DirectionText => Section.Direction.ToString();

        [ObservableProperty]
        private bool isKept;

        public IntersectionRowViewModel(int groupIndex, PlannedSection section, bool isKept)
        {
            GroupIndex = groupIndex;
            Section = section;
            this.isKept = isKept;
        }
    }
}
