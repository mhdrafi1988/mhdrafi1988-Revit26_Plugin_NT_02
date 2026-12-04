using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.UI.ViewModels;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.UI.Views
{
    /// <summary>
    /// Modeless window for Scope Box From Detail Lines. Holds no Revit state of its own: every
    /// model-side action goes through the ViewModel's external event.
    /// </summary>
    public partial class ScopeBoxFromDetailLinesWindow : Window
    {
        /// <summary>Creates the window and wires Escape-to-close and settings persistence.</summary>
        public ScopeBoxFromDetailLinesWindow()
        {
            InitializeComponent();
            PreviewKeyDown += OnPreviewKeyDown;
            Closing += OnClosing;
            DataContextChanged += OnDataContextChanged;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is ViewModel_ScopeBoxFromDetailLines vm)
                vm.OwnerWindow = this;
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) Close();
        }

        // Settings are saved here, not in a Dispose: this window subscribes to no Revit event, so
        // there is nothing to unsubscribe (which could not be done from Closing anyway — removing a
        // Revit event handler needs an API context).
        private void OnClosing(object sender, CancelEventArgs e)
        {
            if (DataContext is ViewModel_ScopeBoxFromDetailLines vm)
                vm.PersistSettings();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

        private void CopySelectedLogsButton_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModel_ScopeBoxFromDetailLines vm)
            {
                vm.SelectedLogItemsForCopy = LogListBox.SelectedItems;
                vm.CopySelectedLogsCommand.Execute(null);
            }
        }
    }
}
