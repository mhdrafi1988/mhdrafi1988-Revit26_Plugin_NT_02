using System.ComponentModel;
using System.Globalization;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models
{
    /// <summary>
    /// One row of the plan: a scope box that will be created when Create is pressed. Nothing in the
    /// model has changed while these exist. <see cref="IsChecked"/> raises change notification so the
    /// grid's per-row checkbox works; the rest is set once by the engine.
    /// </summary>
    public sealed class PlannedScopeBox : INotifyPropertyChanged
    {
        private bool _isChecked = true;

        /// <summary>1-based row number, as shown in the grid.</summary>
        public int Index { get; set; }

        /// <summary>Whether this row was built from one line or from a closed loop.</summary>
        public TargetKind Kind { get; set; }

        /// <summary>Ids of the source detail lines, as plain numbers.</summary>
        public long[] SourceElementIds { get; set; } = new long[0];

        /// <summary>Where and how the box will sit.</summary>
        public TargetFrame Target { get; set; }

        /// <summary>Rotation to apply to the copied template, in radians.</summary>
        public double RotationRadians { get; set; }

        /// <summary>Template this row copies.</summary>
        public ScopeBoxTemplate Template { get; set; }

        /// <summary>How the template's size compares with the target.</summary>
        public FitResult Fit { get; set; }

        /// <summary>Name the new scope box will be given.</summary>
        public string ProposedName { get; set; } = string.Empty;

        /// <summary>Why this row cannot be created, or empty when it can.</summary>
        public string Blocker { get; set; } = string.Empty;

        /// <summary>True when the row is ticked for creation.</summary>
        public bool IsChecked
        {
            get => _isChecked;
            set
            {
                if (_isChecked == value) return;
                _isChecked = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChecked)));
            }
        }

        /// <summary>True when nothing blocks this row from being created.</summary>
        public bool CanCreate => string.IsNullOrEmpty(Blocker);

        /// <summary>Source line ids as a comma-separated list, for the grid.</summary>
        public string SourceDisplay => string.Join(", ", SourceElementIds);

        /// <summary>Length of the target's long axis, in mm.</summary>
        public double LengthMm => Target == null ? 0 : Units.ToMm(Target.ExtentAlong);

        /// <summary>Rotation applied to the template, in degrees.</summary>
        public double RotationDegrees => RotationRadians * 180.0 / System.Math.PI;

        /// <summary>Target angle from model +X, in degrees.</summary>
        public double AngleDegrees => Target == null ? 0 : Target.AngleRadians * 180.0 / System.Math.PI;

        /// <summary>Status text for the grid: the blocker, or the fit summary.</summary>
        public string Status => CanCreate ? (Fit?.Display ?? string.Empty) : Blocker;

        /// <summary>Template name, or an empty string when no template is chosen.</summary>
        public string TemplateName => Template?.Name ?? string.Empty;

        /// <summary>Flat line for the log and for Copy All.</summary>
        public string ToLogLine() => string.Format(CultureInfo.InvariantCulture,
            "{0}: {1} from {2} — {3:F0} mm at {4:F1}° · {5}",
            ProposedName, Kind, SourceDisplay, LengthMm, AngleDegrees, Status);

        /// <inheritdoc/>
        public event PropertyChangedEventHandler PropertyChanged;
    }
}
