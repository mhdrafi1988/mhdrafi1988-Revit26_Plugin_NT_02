using Revit26_Plugin_Revised.SheetTextReplace.V001.Core.Models;
using Revit26_Plugin_Revised.SheetTextReplace.V001.UI.ViewModels;
using Revit26_Plugin_Revised.Shared.Services;
using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Revit26_Plugin_Revised.SheetTextReplace.V001.UI.Views
{
    /// <summary>
    /// Sheet Text Replace window. Opens the scope, views and columns pop-ups, picks a sheet or a single
    /// view from the search list, and drives the parts of the preview grid that a binding cannot reach:
    /// the visibility of the optional columns, the three-step sort on a column heading, the grid's
    /// multi-row selection, its keyboard shortcuts and the compact row height. Everything else is bound.
    /// </summary>
    public partial class SheetTextReplaceWindow : Window
    {
        private readonly SheetTextReplaceViewModel _viewModel;

        /// <summary>Creates the window for <paramref name="viewModel"/>.</summary>
        public SheetTextReplaceWindow(SheetTextReplaceViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            DataContext = _viewModel;
            Title = ToolCatalog.SheetTextReplace.Title;

            PreviewKeyDown += OnPreviewKeyDown;
            _viewModel.LogEntries.CollectionChanged += (_, _) => ScrollLogToEnd();
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            Loaded += (_, _) => ApplyGridSetup();
            Closed += (_, _) =>
            {
                _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
                _viewModel.Dispose();
            };
        }

        /// <summary>Esc closes the open pop-up, or the window when none is open.</summary>
        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape) return;
            if (ScopePopup.IsOpen) ScopePopup.IsOpen = false;
            else if (ViewsPopup.IsOpen) ViewsPopup.IsOpen = false;
            else if (RecentPopup.IsOpen) RecentPopup.IsOpen = false;
            else if (ColumnsPopup.IsOpen) ColumnsPopup.IsOpen = false;
            else Close();
            e.Handled = true;
        }

        // ── Scope picker (sheet or single view) ─────────────────────────────

        private void ScopeButton_Click(object sender, RoutedEventArgs e) => ScopePopup.IsOpen = true;

        private void ScopePopup_Opened(object sender, EventArgs e)
        {
            _viewModel.ScopeSearchText = string.Empty;
            ScopeList.SelectedItem = _viewModel.CurrentScope;
            if (ScopeList.SelectedItem != null) ScopeList.ScrollIntoView(ScopeList.SelectedItem);
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => ScopeSearchBox.Focus()));
        }

        /// <summary>Enter picks the first match; Down moves into the list.</summary>
        private void ScopeSearchBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                Pick(_viewModel.ScopesView.Cast<ScopeItem>().FirstOrDefault());
                e.Handled = true;
            }
            else if (e.Key == Key.Down && ScopeList.Items.Count > 0)
            {
                ScopeList.SelectedIndex = 0;
                (ScopeList.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem)?.Focus();
                e.Handled = true;
            }
        }

        private void ScopeList_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject)?.DataContext is ScopeItem scope)
                Pick(scope);
        }

        private void ScopeList_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && ScopeList.SelectedItem is ScopeItem scope)
            {
                Pick(scope);
                e.Handled = true;
            }
        }

        private void Pick(ScopeItem scope)
        {
            if (scope == null) return;
            ScopePopup.IsOpen = false;
            _viewModel.PickScope(scope);
        }

        // ── Views pop-up ────────────────────────────────────────────────────

        private void ViewsButton_Click(object sender, RoutedEventArgs e)
        {
            ViewsPopup.IsOpen = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => ViewFilterBox.Focus()));
        }

        // ── Recent searches pop-up ──────────────────────────────────────────

        private void RecentButton_Click(object sender, RoutedEventArgs e)
        {
            RecentPopup.IsOpen = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => RecentList.Focus()));
        }

        private void RecentList_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject)?.DataContext is SavedSearch search)
                UseRecent(search);
        }

        private void RecentList_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && RecentList.SelectedItem is SavedSearch search)
            {
                UseRecent(search);
                e.Handled = true;
            }
        }

        private void RecentClear_Click(object sender, RoutedEventArgs e) => RecentPopup.IsOpen = false;

        private void UseRecent(SavedSearch search)
        {
            RecentPopup.IsOpen = false;
            _viewModel.UseRecent(search);
        }

        // ── Preview grid ────────────────────────────────────────────────────

        /// <summary>Double-click on a row (not on its tick box) shows the note in Revit.</summary>
        private void PreviewGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var source = e.OriginalSource as DependencyObject;
            if (FindAncestor<ToggleButton>(source) != null) return;
            if (FindAncestor<DataGridRow>(source)?.DataContext is PreviewRowViewModel row)
                _viewModel.ShowNoteCommand.Execute(row);
        }

        /// <summary>
        /// Puts the saved grid set-up on screen: the optional columns, the compact row height and the
        /// sorted column's arrow. A <c>DataGridColumn</c> is not in the visual tree, so its
        /// <c>Visibility</c> cannot be bound to the view model and is set from here instead.
        /// </summary>
        private void ApplyGridSetup()
        {
            MatchesColumn.Visibility = _viewModel.ShowMatchesColumn ? Visibility.Visible : Visibility.Collapsed;
            SizeColumn.Visibility = _viewModel.ShowSizeColumn ? Visibility.Visible : Visibility.Collapsed;
            IdColumn.Visibility = _viewModel.ShowIdColumn ? Visibility.Visible : Visibility.Collapsed;
            ApplyRowHeight();
            ShowSortArrow(_viewModel.SortColumn, _viewModel.SortDescending);
        }

        private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(SheetTextReplaceViewModel.ShowMatchesColumn):
                    MatchesColumn.Visibility = _viewModel.ShowMatchesColumn ? Visibility.Visible : Visibility.Collapsed;
                    break;
                case nameof(SheetTextReplaceViewModel.ShowSizeColumn):
                    SizeColumn.Visibility = _viewModel.ShowSizeColumn ? Visibility.Visible : Visibility.Collapsed;
                    break;
                case nameof(SheetTextReplaceViewModel.ShowIdColumn):
                    IdColumn.Visibility = _viewModel.ShowIdColumn ? Visibility.Visible : Visibility.Collapsed;
                    break;
                case nameof(SheetTextReplaceViewModel.CompactRows):
                    ApplyRowHeight();
                    break;
                case nameof(SheetTextReplaceViewModel.SortColumn):
                    ShowSortArrow(_viewModel.SortColumn, _viewModel.SortDescending);
                    break;
            }
        }

        /// <summary>
        /// Compact: every row one line high. Otherwise the row grows to fit the note, which the shared
        /// DataGrid style's fixed row height would otherwise clip.
        /// </summary>
        private void ApplyRowHeight()
            => PreviewGrid.RowHeight = _viewModel.CompactRows ? 26 : double.NaN;

        private void ShowSortArrow(string member, bool descending)
        {
            foreach (var column in PreviewGrid.Columns)
                column.SortDirection = column.SortMemberPath == member && !string.IsNullOrEmpty(member)
                    ? descending ? ListSortDirection.Descending : ListSortDirection.Ascending
                    : null;
        }

        /// <summary>
        /// A column heading sorts in three steps: A→Z, Z→A, then back to the order the notes were read.
        /// The view model does the sorting so it can be saved for next time.
        /// </summary>
        private void PreviewGrid_Sorting(object sender, DataGridSortingEventArgs e)
        {
            e.Handled = true;
            string member = e.Column?.SortMemberPath;
            if (string.IsNullOrEmpty(member)) return;

            ListSortDirection? next = e.Column.SortDirection switch
            {
                ListSortDirection.Ascending => ListSortDirection.Descending,
                ListSortDirection.Descending => null,
                _ => ListSortDirection.Ascending
            };

            bool descending = next == ListSortDirection.Descending;
            _viewModel.ApplySort(next == null ? null : member, descending);
            _viewModel.RememberSort(next == null ? null : member, descending);
            ShowSortArrow(next == null ? null : member, descending);
        }

        /// <summary>Hands the picked rows to the view model, for the bulk tick and copy commands.</summary>
        private void PreviewGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _viewModel.SelectedGridRows = PreviewGrid.SelectedItems;
            _viewModel.NotifySelectionChanged();
        }

        /// <summary>Space ticks the picked rows, Enter shows one in Revit, Ctrl+C copies them as a table.</summary>
        private void PreviewGrid_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Let the tick box in the cell keep the space bar for itself.
            if (FindAncestor<ToggleButton>(e.OriginalSource as DependencyObject) != null) return;

            if (e.Key == Key.Space)
            {
                var rows = PreviewGrid.SelectedItems.OfType<PreviewRowViewModel>().ToList();
                if (rows.Count == 0) return;
                if (rows.All(r => r.IsIncluded)) _viewModel.UntickSelectedCommand.Execute(null);
                else _viewModel.TickSelectedCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                if (PreviewGrid.SelectedItem is PreviewRowViewModel row)
                    _viewModel.ShowNoteCommand.Execute(row);
                e.Handled = true;
            }
            else if (e.Key == Key.C && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                _viewModel.CopySelectedRowsCommand.Execute(null);
                e.Handled = true;
            }
        }

        // ── Columns pop-up ──────────────────────────────────────────────────

        private void ColumnsButton_Click(object sender, RoutedEventArgs e) => ColumnsPopup.IsOpen = true;

        private void ColumnsReset_Click(object sender, RoutedEventArgs e) => ColumnsPopup.IsOpen = false;

        // ── Log ─────────────────────────────────────────────────────────────

        private void ScrollLogToEnd()
        {
            if (LogListBox.Items.Count > 0)
                LogListBox.ScrollIntoView(LogListBox.Items[LogListBox.Items.Count - 1]);
        }

        private void CopySelectedLogs_Click(object sender, RoutedEventArgs e)
            => LogClipboardService.CopySelected(LogListBox.SelectedItems);

        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

        private static T FindAncestor<T>(DependencyObject node) where T : DependencyObject
        {
            while (node != null)
            {
                if (node is T match) return match;
                node = node is Visual || node is System.Windows.Media.Media3D.Visual3D
                    ? VisualTreeHelper.GetParent(node)
                    : LogicalTreeHelper.GetParent(node);
            }
            return null;
        }
    }
}
