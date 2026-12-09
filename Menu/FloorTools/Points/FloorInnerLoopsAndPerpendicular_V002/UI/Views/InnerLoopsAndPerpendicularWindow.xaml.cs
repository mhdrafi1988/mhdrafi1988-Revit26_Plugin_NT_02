// =======================================================
// File: InnerLoopsAndPerpendicularWindow.xaml.cs
// Location: UI/Views/
// V002: unchanged from V001 — the redesign is in the XAML. The handlers
// the new layout still uses are CloseButton_Click (the window is modeless,
// so IsCancel="True" alone would not close it), the two log copy handlers
// and the per-group Select All / Select None handlers.
// =======================================================

using Revit26_Plugin_Revised.FloorInnerLoopsAndPerpendicular.V002.UI.ViewModels;
using System.Windows;
using System.Windows.Controls;
using Revit26_Plugin_Revised.Shared.Services;

namespace Revit26_Plugin_Revised.FloorInnerLoopsAndPerpendicular.V002.UI.Views
{
    public partial class InnerLoopsAndPerpendicularWindow : Window
    {
        public InnerLoopsAndPerpendicularWindow()
        {
            InitializeComponent();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

        private void SelectGroupButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && DataContext is InnerLoopsAndPerpendicularViewModel vm)
                vm.SelectGroupLoops(btn.Tag?.ToString());
        }

        private void ClearGroupButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && DataContext is InnerLoopsAndPerpendicularViewModel vm)
                vm.ClearGroupLoops(btn.Tag?.ToString());
        }

        private void CopyAllLog_Click(object sender, System.Windows.RoutedEventArgs e) => LogClipboardService.CopyAll(LogList.Items);

        private void CopySelectedLog_Click(object sender, System.Windows.RoutedEventArgs e) => LogClipboardService.CopySelected(LogList.SelectedItems);
    }
}
