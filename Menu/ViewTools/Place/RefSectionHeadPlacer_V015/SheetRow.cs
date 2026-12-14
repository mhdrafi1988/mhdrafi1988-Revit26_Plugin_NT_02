using CommunityToolkit.Mvvm.ComponentModel;
using Autodesk.Revit.DB;

namespace Revit26_Plugin_Revised.RefSectionHeadPlacer.V015.Core.Models
{
    /// <summary>Bindable row for the Source Sheets multi-select list.
    /// Each row wraps a ViewSheet; IsSelected drives which drafting views
    /// appear in the Roof Openings per-opening dropdown.</summary>
    public partial class SheetRow : ObservableObject
    {
        [ObservableProperty]
        private bool isSelected;

        public string SheetNumber { get; }
        public string SheetName { get; }
        public ElementId SheetId { get; }
        public ViewSheet RevitSheet { get; }

        public SheetRow(ViewSheet sheet)
        {
            RevitSheet = sheet;
            SheetId = sheet.Id;
            SheetNumber = sheet.SheetNumber;
            SheetName = sheet.Name;
        }

        public override string ToString() => $"{SheetNumber} - {SheetName}";
    }
}
