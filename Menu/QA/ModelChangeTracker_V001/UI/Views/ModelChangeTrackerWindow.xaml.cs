using System.ComponentModel;
using System.Windows;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.UI.Views
{
    /// <summary>Code-behind for ModelChangeTrackerWindow.xaml.</summary>
    public partial class ModelChangeTrackerWindow : Window
    {
        private readonly ViewModel_ModelChangeTracker _vm;

        public ModelChangeTrackerWindow(ViewModel_ModelChangeTracker vm)
        {
            InitializeComponent();
            _vm = vm;
            DataContext = vm;
            vm.OwnerWindow = this;
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            // Per CLAUDE.md robustness rule #6: do NOT unsubscribe Revit events here.
            // Dispose sets a flag; the ExternalEvent handler unsubscribes on its next call.
            _vm.Dispose();
        }
    }
}
