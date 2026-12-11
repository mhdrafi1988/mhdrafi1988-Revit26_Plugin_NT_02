using System;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Threading;
using Revit26_Plugin_Revised.RoofIsolated3DViews.V001.UI.ViewModels;

namespace Revit26_Plugin_Revised.RoofIsolated3DViews.V001.UI.Views
{
    /// <summary>Modeless window. Never auto-closes; Esc / Close button close it.</summary>
    public partial class RoofIsolated3DViewsWindow : Window
    {
        private readonly ViewModel_RoofIsolated3DViews _vm;

        public RoofIsolated3DViewsWindow(ViewModel_RoofIsolated3DViews vm)
        {
            InitializeComponent();

            _vm = vm;
            DataContext = vm;

            ((INotifyCollectionChanged)vm.Log).CollectionChanged += OnLogChanged;

            Closing += (_, _) => _vm.OnWindowClosing();
            Closed += (_, _) => ((INotifyCollectionChanged)_vm.Log).CollectionChanged -= OnLogChanged;
        }

        private void OnLogChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action != NotifyCollectionChangedAction.Add || LogList.Items.Count == 0) return;

            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (LogList.Items.Count > 0)
                    LogList.ScrollIntoView(LogList.Items[LogList.Items.Count - 1]);
            }), DispatcherPriority.Background);
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
