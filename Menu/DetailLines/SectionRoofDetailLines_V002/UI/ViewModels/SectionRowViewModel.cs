using CommunityToolkit.Mvvm.ComponentModel;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V002.Core.Grid;
using System;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V002.UI.ViewModels
{
    /// <summary>
    /// One row of the sections grid. Holds the immutable <see cref="SectionRow"/> and exactly one
    /// mutable piece of state — its tick — with every other member a read-only passthrough, so the
    /// rules that decide a row's text, status and colour all live in the Revit-free
    /// <see cref="SectionRow"/> where they can be unit tested.
    /// <para>
    /// The grid rebuilds its rows whenever a filter, the sort or the grouping changes, so a tick
    /// cannot live only here: the view model owns the set of ticked view ids and this row reports
    /// changes back to it through the callback it was built with.
    /// </para>
    /// </summary>
    public sealed partial class SectionRowViewModel : ObservableObject
    {
        private readonly Action<SectionRowViewModel> _tickChanged;

        /// <summary>
        /// Wraps <paramref name="row"/>, starting ticked when <paramref name="isTicked"/>, and calls
        /// <paramref name="tickChanged"/> whenever the user changes the tick.
        /// </summary>
        public SectionRowViewModel(SectionRow row, bool isTicked, Action<SectionRowViewModel> tickChanged)
        {
            Row = row ?? throw new ArgumentNullException(nameof(row));
            _tickChanged = tickChanged;
            _isTicked = isTicked && row.CanDraw;
        }

        /// <summary>The section this row shows. Plain data, never changed here.</summary>
        public SectionRow Row { get; }

        /// <summary>Element id value of the section view — the row's identity.</summary>
        public long ViewKey => Row.ViewKey;

        /// <summary>The section view's name.</summary>
        public string Name => Row.ViewName;

        /// <summary>Sheet number and name, or empty when the section is on no sheet.</summary>
        public string Sheet => Row.SheetLabel;

        /// <summary>Viewport detail number, or an em dash when the section is on no sheet.</summary>
        public string Detail => string.IsNullOrWhiteSpace(Row.DetailNumber) ? "—" : Row.DetailNumber;

        /// <summary>"Section" or "Detail".</summary>
        public string TypeName => Row.ViewTypeName;

        /// <summary>"1 : 50", or "unknown".</summary>
        public string ScaleText => Row.ScaleText;

        /// <summary>"Active" or "Off".</summary>
        public string CropText => Row.CropText;

        /// <summary>"Yes" or "No".</summary>
        public string OnSheetText => Row.OnSheetText;

        /// <summary>Roofs and walls this section cuts, or an em dash while they are unread.</summary>
        public string ElementsText => Row.ElementsText;

        /// <summary>What the last run did here, or empty before any run.</summary>
        public string ResultText => Row.ResultText;

        /// <summary>Short status for the chip.</summary>
        public string StatusText => Row.StatusText;

        /// <summary>The whole story behind the status, for the chip's tooltip.</summary>
        public string StatusDetail => Row.StatusDetail;

        /// <summary>True when lines can be added to this view, which is also when it can be ticked.</summary>
        public bool CanDraw => Row.CanDraw;

        /// <summary>
        /// Which colour the status chip takes: "ok", "info", "warn" or "error". These are the keys
        /// the XAML's chip triggers switch on.
        /// </summary>
        public string StatusKind => Row.Status switch
        {
            SectionRowStatus.Blocked => "error",
            SectionRowStatus.Done => (Row.LinesDrawn ?? 0) > 0 ? "ok" : "info",
            SectionRowStatus.Note => "warn",
            _ => Row.ElementsRead ? "ok" : "info"
        };

        /// <summary>
        /// The group header this row sits under; set by the view model from the current grouping, so
        /// WPF's <c>PropertyGroupDescription</c> has one property to read whatever is grouped.
        /// </summary>
        public string GroupKey { get; set; } = string.Empty;

        /// <summary>Whether this section is in the next run.</summary>
        [ObservableProperty]
        private bool _isTicked;

        // A row that cannot be drawn in can never be ticked: the tick comes straight back off and
        // the change is not reported, so a bulk tick or a stray click cannot put a locked view in
        // the run.
        partial void OnIsTickedChanged(bool value)
        {
            if (value && !CanDraw)
            {
                IsTicked = false;
                return;
            }
            _tickChanged?.Invoke(this);
        }

        /// <summary>
        /// Sets the tick without reporting it, for a bulk change the view model is already going to
        /// settle once at the end — so ticking 300 rows does not recount 300 times.
        /// </summary>
        public void SetTickSilently(bool value)
        {
#pragma warning disable MVVMTK0034 // deliberate: the field is set so the generated handler does not run
            _isTicked = value && CanDraw;
#pragma warning restore MVVMTK0034
            OnPropertyChanged(nameof(IsTicked));
        }

        /// <summary>
        /// Re-raises everything that the element read or a run can change, after the underlying
        /// <see cref="Row"/> has been updated in place.
        /// </summary>
        public void Refresh()
        {
            OnPropertyChanged(nameof(ElementsText));
            OnPropertyChanged(nameof(ResultText));
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(StatusDetail));
            OnPropertyChanged(nameof(StatusKind));
            OnPropertyChanged(nameof(CanDraw));
        }
    }
}
