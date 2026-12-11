using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Core.Grid;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V004.UI.ViewModels;
using Revit26_Plugin_Revised.Shared.Services;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V004.UI.Views
{
    /// <summary>
    /// Section Roof Detail Lines window. Modeless: everything it shows is bound, and the code here
    /// does only what binding cannot — the sections grid's header sort and filter clicks, its
    /// column chooser and remembered column layout — plus keeping a request that is still running
    /// in Revit from calling back into a closed window, and saving the choices on the way out.
    /// </summary>
    public partial class SectionRoofDetailLinesWindow : Window
    {
        private readonly ViewModel_SectionRoofDetailLines _viewModel;

        /// <summary>Each sortable column against the header text it was built with, so the sort
        /// arrow and the filter marker can be put on and taken off without losing the words.</summary>
        private readonly Dictionary<DataGridColumn, string> _headers = new();

        /// <summary>Creates the window for <paramref name="viewModel"/>.</summary>
        public SectionRoofDetailLinesWindow(ViewModel_SectionRoofDetailLines viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            DataContext = _viewModel;
            Title = ToolCatalog.SectionRoofDetailLinesV004.Title;
            _viewModel.OwnerWindow = this;

            foreach (DataGridColumn column in SectionsGrid.Columns.Where(c => !string.IsNullOrEmpty(c.SortMemberPath)))
                _headers[column] = column.Header as string ?? column.SortMemberPath;

            _viewModel.SortChanged += OnSortChanged;
            _viewModel.RowsRebuilt += OnRowsRebuilt;
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;

            PreviewKeyDown += OnPreviewKeyDown;
            Loaded += (_, _) =>
            {
                ApplyColumnLayout();
                UpdateHeaders();
            };
            Closing += OnClosing;
            Closed += (_, _) =>
            {
                _viewModel.SortChanged -= OnSortChanged;
                _viewModel.RowsRebuilt -= OnRowsRebuilt;
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            };
        }

        /// <summary>
        /// A request still running in Revit would call back into a closed window, so the window
        /// waits for it. Nothing is unsubscribed here: no Revit event is subscribed from the WPF
        /// thread in this tool, which is what would need an API context to undo.
        /// </summary>
        private void OnClosing(object sender, CancelEventArgs e)
        {
            if (_viewModel.IsBusy)
            {
                e.Cancel = true;
                MessageBox.Show(this,
                    "Revit is still working on the last request. Close the window when it has finished.",
                    ToolCatalog.SectionRoofDetailLinesV004.Name, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            SaveColumnLayout();
            _viewModel.SaveSettings();
        }

        // ── The sections grid ─────────────────────────────────────────────────

        /// <summary>Keeps the header markers in step with the view model's filters and pop-up.</summary>
        private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ViewModel_SectionRoofDetailLines.FilteredColumns)) UpdateHeaders();
            else if (e.PropertyName == nameof(ViewModel_SectionRoofDetailLines.ActiveFilter)
                     && _viewModel.ActiveFilter == null)
                FilterPopup.IsOpen = false;
        }

        private void OnSortChanged(object sender, EventArgs e) => UpdateHeaders();

        // A rebuild replaces every row, so a filter that went on or came off with it has to be
        // marked again — and the filter markers live on the headers, which the rebuild leaves alone.
        private void OnRowsRebuilt(object sender, EventArgs e) => UpdateHeaders();

        /// <summary>The sort arrow on each header, and a dot on every column that has a filter on.</summary>
        private void UpdateHeaders()
        {
            IReadOnlyCollection<string> filtered = _viewModel.FilteredColumns;
            foreach (KeyValuePair<DataGridColumn, string> pair in _headers)
            {
                string name = pair.Key.SortMemberPath;
                int direction = _viewModel.SortDirection(name);
                pair.Key.SortDirection = direction == 0
                    ? null
                    : direction < 0 ? ListSortDirection.Descending : ListSortDirection.Ascending;
                pair.Key.Header = filtered.Contains(name) ? pair.Value + " ●" : pair.Value;
            }
        }

        /// <summary>
        /// A header click sorts through the view model, never through the DataGrid: the rows are
        /// filtered, sorted and grouped in one pass there, so letting the grid sort as well would
        /// put the two out of step. Shift+click adds the column to the sort already in force.
        /// </summary>
        private void SectionsGrid_Sorting(object sender, DataGridSortingEventArgs e)
        {
            e.Handled = true;
            bool additive = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
            _viewModel.SortBy(e.Column.SortMemberPath, additive);
        }

        /// <summary>The arrow in a header: opens that column's filter pop-up under it.</summary>
        private void FilterButton_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true; // a click on the button is not a click on the header, so it cannot sort
            DependencyObject current = sender as DependencyObject;
            while (current != null && current is not DataGridColumnHeader) current = VisualTreeHelper.GetParent(current);
            if (current is not DataGridColumnHeader header || header.Column == null) return;

            _viewModel.OpenFilter(header.Column.SortMemberPath);
            FilterPopup.PlacementTarget = header;
            FilterPopup.IsOpen = true;
        }

        /// <summary>Clicking away closes the pop-up without applying anything.</summary>
        private void FilterPopup_Closed(object sender, EventArgs e)
        {
            if (_viewModel.ActiveFilter != null) _viewModel.ActiveFilter = null;
        }

        /// <summary>Column chooser: a tick per column. Status cannot be hidden, so it is left out.</summary>
        private void ColumnsButton_Click(object sender, RoutedEventArgs e)
        {
            var menu = new ContextMenu { PlacementTarget = (UIElement)sender, Placement = PlacementMode.Bottom };
            foreach (KeyValuePair<DataGridColumn, string> pair in _headers)
            {
                DataGridColumn column = pair.Key;
                if (column.SortMemberPath == GridColumns.Status) continue;

                var item = new MenuItem
                {
                    Header = pair.Value,
                    IsCheckable = true,
                    StaysOpenOnClick = true,
                    IsChecked = column.Visibility == Visibility.Visible
                };
                item.Click += (_, _) => column.Visibility = item.IsChecked ? Visibility.Visible : Visibility.Collapsed;
                menu.Items.Add(item);
            }
            menu.IsOpen = true;
        }

        /// <summary>Puts the columns back the way the window was last left.</summary>
        private void ApplyColumnLayout()
        {
            GridState state = _viewModel.State;
            foreach (KeyValuePair<DataGridColumn, string> pair in _headers)
            {
                string name = pair.Key.SortMemberPath;
                if (state.HiddenColumns.Contains(name) && name != GridColumns.Status)
                    pair.Key.Visibility = Visibility.Collapsed;

                // The Section column is the one that takes the space left over, so its remembered
                // width is ignored; a width outside what a column can usefully be is ignored too.
                if (name != GridColumns.Section
                    && state.ColumnWidths.TryGetValue(name, out double width)
                    && width >= 30 && width <= 800)
                    pair.Key.Width = new DataGridLength(width);
            }

            int index = 1; // the tick column stays first
            foreach (string name in state.ColumnOrder)
            {
                DataGridColumn column = _headers.Keys.FirstOrDefault(c => c.SortMemberPath == name);
                if (column != null && index < SectionsGrid.Columns.Count) column.DisplayIndex = index++;
            }
        }

        /// <summary>Takes the column layout off the grid, for <c>SaveSettings</c> to write.</summary>
        private void SaveColumnLayout()
        {
            GridState state = _viewModel.State;
            state.HiddenColumns = _headers.Keys
                .Where(c => c.Visibility != Visibility.Visible)
                .Select(c => c.SortMemberPath).ToList();
            state.ColumnOrder = _headers.Keys
                .OrderBy(c => c.DisplayIndex)
                .Select(c => c.SortMemberPath).ToList();
            state.ColumnWidths = _headers.Keys
                .ToDictionary(c => c.SortMemberPath, c => c.ActualWidth);
        }

        /// <summary>Esc closes the window; Enter in a number box commits what was typed.</summary>
        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close();
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && Keyboard.FocusedElement is TextBox box)
            {
                box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            }
        }

        private void CopySelectedLogs_Click(object sender, RoutedEventArgs e)
            => LogClipboardService.CopySelected(LogListBox.SelectedItems);

        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
    }
}
