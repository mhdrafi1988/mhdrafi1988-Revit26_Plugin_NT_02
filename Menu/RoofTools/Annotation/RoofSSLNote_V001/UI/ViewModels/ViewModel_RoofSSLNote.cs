using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit26_Plugin_Revised.RoofSSLNote.V001.Core.Models;
using Revit26_Plugin_Revised.RoofSSLNote.V001.Core.Services;
using Revit26_Plugin_Revised.RoofSSLNote.V001.Infrastructure;
using Revit26_Plugin_Revised.Shared.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Data;
using System.Windows.Threading;

namespace Revit26_Plugin_Revised.RoofSSLNote.V001.UI.ViewModels
{
    /// <summary>A text note type available in the document.</summary>
    public sealed record TextTypeItem(ElementId Id, string Name);

    /// <summary>
    /// View model for the Roof SSL Note window: analyses selected roofs, shows a data grid,
    /// and places text notes through an external event.
    /// </summary>
    public partial class ViewModel_RoofSSLNote : ObservableObject
    {
        private readonly UIDocument _uidoc;
        private readonly Document _doc;
        private readonly RoofSSLNoteHandler _handler;
        private readonly ExternalEvent _externalEvent;
        private readonly Dispatcher _dispatcher;
        private readonly ICollection<ElementId> _selectedIds;

        /// <summary>Creates the view model and loads available text note types.</summary>
        public ViewModel_RoofSSLNote(UIDocument uidoc, RoofSSLNoteHandler handler, ExternalEvent externalEvent)
        {
            _uidoc = uidoc;
            _doc = uidoc.Document;
            _handler = handler;
            _externalEvent = externalEvent;
            _dispatcher = Dispatcher.CurrentDispatcher;
            _selectedIds = uidoc.Selection.GetElementIds();

            RowsView = CollectionViewSource.GetDefaultView(Rows);
            RowsView.Filter = FilterRow;

            LoadNoteTypes();
        }

        // ── Data grid ────────────────────────────────────────────────────────

        /// <summary>Rows in the data grid.</summary>
        public ObservableCollection<RoofRow> Rows { get; } = new();

        /// <summary>Filtered/sorted view of <see cref="Rows"/>.</summary>
        public ICollectionView RowsView { get; }

        [ObservableProperty]
        private string _searchText = string.Empty;

        partial void OnSearchTextChanged(string value) => RowsView.Refresh();

        private bool FilterRow(object obj)
        {
            if (obj is not RoofRow row) return false;
            if (string.IsNullOrWhiteSpace(SearchText)) return true;
            string q = SearchText.Trim();
            return row.RoofType.Contains(q, StringComparison.OrdinalIgnoreCase)
                || row.RoofIdDisplay.Contains(q, StringComparison.OrdinalIgnoreCase)
                || row.FloorType.Contains(q, StringComparison.OrdinalIgnoreCase);
        }

        // ── Select all ──────────────────────────────────────────────────────

        [ObservableProperty]
        private bool _selectAll = true;

        partial void OnSelectAllChanged(bool value)
        {
            foreach (var row in Rows)
                row.IsSelected = value;
        }

        // ── Note types ──────────────────────────────────────────────────────

        /// <summary>Available TextNoteType elements in the document.</summary>
        public ObservableCollection<TextTypeItem> NoteTypes { get; } = new();

        [ObservableProperty]
        private TextTypeItem _selectedNoteType;

        private void LoadNoteTypes()
        {
            var types = new FilteredElementCollector(_doc)
                .OfClass(typeof(TextNoteType))
                .Cast<TextNoteType>()
                .OrderBy(t => t.Name)
                .Select(t => new TextTypeItem(t.Id, t.Name))
                .ToList();

            foreach (var t in types)
                NoteTypes.Add(t);

            SelectedNoteType = NoteTypes.FirstOrDefault();
        }

        // ── TOS / FFL ───────────────────────────────────────────────────────

        [ObservableProperty]
        private bool _showTos;

        [ObservableProperty]
        private string _tosValue = string.Empty;

        [ObservableProperty]
        private bool _showFfl;

        [ObservableProperty]
        private string _fflValue = string.Empty;

        // ── Placement ───────────────────────────────────────────────────────

        [ObservableProperty]
        private PlacementPosition _defaultPlacement = PlacementPosition.Centre;

        partial void OnDefaultPlacementChanged(PlacementPosition value)
        {
            foreach (var row in Rows)
                row.Placement = value;
        }

        [ObservableProperty]
        private bool _useInsideOutside;

        [ObservableProperty]
        private double _areaThresholdSqm = 50.0;

        // ── Status ──────────────────────────────────────────────────────────

        [ObservableProperty]
        private string _summaryText = "Select roofs and click Analyse.";

        [ObservableProperty]
        private bool _isRunning;

        // ── Commands ────────────────────────────────────────────────────────

        /// <summary>Analyses the selected roofs and populates the grid.</summary>
        [RelayCommand]
        private void AnalyzeRoofs()
        {
            if (_selectedIds == null || _selectedIds.Count == 0)
            {
                SummaryText = "No roofs selected.";
                return;
            }

            IsRunning = true;
            SummaryText = "Analysing roofs…";

            _handler.Queue(app =>
            {
                try
                {
                    Document doc = app.ActiveUIDocument.Document;
                    var rows = RoofAnalyzer.Analyze(doc, _selectedIds);

                    _dispatcher.Invoke(() =>
                    {
                        Rows.Clear();
                        foreach (var r in rows)
                        {
                            r.Placement = DefaultPlacement;
                            Rows.Add(r);
                        }
                        IsRunning = false;
                        SummaryText = $"Found {Rows.Count} roof(s). {Rows.Count(r => r.FloorId != ElementId.InvalidElementId)} with floor below.";
                    });
                }
                catch (Exception ex)
                {
                    _dispatcher.Invoke(() =>
                    {
                        IsRunning = false;
                        SummaryText = $"Error: {ex.Message}";
                    });
                }
            });
            _externalEvent.Raise();
        }

        /// <summary>Places text notes on the ticked roofs.</summary>
        [RelayCommand]
        private void PlaceNotes()
        {
            var selected = Rows.Where(r => r.IsSelected).ToList();
            if (selected.Count == 0)
            {
                SummaryText = "No rows selected.";
                return;
            }
            if (SelectedNoteType == null)
            {
                SummaryText = "No text note type selected.";
                return;
            }

            IsRunning = true;
            SummaryText = $"Placing {selected.Count} note(s)…";

            _handler.Queue(app =>
            {
                try
                {
                    Document doc = app.ActiveUIDocument.Document;
                    View view = doc.ActiveView;
                    int placed = 0;

                    using (var tg = new TransactionGroup(doc, "Place Roof SSL Notes"))
                    {
                        tg.Start();
                        using (var t = new Transaction(doc, "Place Text Notes"))
                        {
                            t.Start();
                            foreach (var row in selected)
                            {
                                if (doc.GetElement(row.RoofId) is not RoofBase roof) continue;

                                string text = TextNotePlacer.BuildNoteText(
                                    row.SslMm, ShowTos, TosValue, ShowFfl, FflValue);

                                var note = TextNotePlacer.Place(
                                    doc, view, roof, SelectedNoteType.Id,
                                    text, row.Placement, AreaThresholdSqm, UseInsideOutside, row.AreaSqm);

                                if (note != null) placed++;
                            }
                            t.Commit();
                        }
                        tg.Assimilate();
                    }

                    int p = placed;
                    _dispatcher.Invoke(() =>
                    {
                        IsRunning = false;
                        SummaryText = $"Placed {p} note(s) on {selected.Count} roof(s).";
                    });
                }
                catch (Exception ex)
                {
                    _dispatcher.Invoke(() =>
                    {
                        IsRunning = false;
                        SummaryText = $"Error: {ex.Message}";
                    });
                }
            });
            _externalEvent.Raise();
        }

        /// <summary>Copies the data grid contents to the clipboard as tab-separated text.</summary>
        [RelayCommand]
        private void CopyTable()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Roof ID\tRoof Type\tArea (m²)\tSSL (mm)\tFloor ID\tFloor Type\tFloor Top (mm)\tDifference (mm)");
            foreach (var row in Rows)
            {
                sb.AppendLine($"{row.RoofIdDisplay}\t{row.RoofType}\t{row.AreaDisplay}\t{row.SslDisplay}\t{row.FloorIdDisplay}\t{row.FloorType}\t{row.FloorTopDisplay}\t{row.DifferenceDisplay}");
            }
            Clipboard.SetText(sb.ToString());
            SummaryText = $"Copied {Rows.Count} row(s) to clipboard.";
        }
    }
}
