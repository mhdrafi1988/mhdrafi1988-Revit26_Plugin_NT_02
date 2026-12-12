using Revit26_Plugin_Revised.RoofSSLNote.V001.UI.ViewModels;
using System.Windows;

namespace Revit26_Plugin_Revised.RoofSSLNote.V001.UI.Views
{
    /// <summary>Roof SSL Note window.</summary>
    public partial class RoofSSLNoteWindow : Window
    {
        /// <summary>Creates the window with the given view model as its DataContext.</summary>
        public RoofSSLNoteWindow(ViewModel_RoofSSLNote viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }

        private void OnClose(object sender, RoutedEventArgs e) => Close();
    }
}
