using System;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models
{
    /// <summary>
    /// How a template's size compares with the area the user set out. A template that does not
    /// cover the target is not an error on its own, but it is never a silent success: the row
    /// carries the shortfall and needs "place anyway" before it is created.
    /// </summary>
    public sealed class FitResult
    {
        /// <summary>True when the template covers the target on both axes.</summary>
        public bool Fits => ShortAlongMm <= 0.0 && ShortAcrossMm <= 0.0;

        /// <summary>Shortfall along the target's long axis, in mm; zero or less when it covers.</summary>
        public double ShortAlongMm { get; }

        /// <summary>Shortfall across the target's long axis, in mm; zero or less when it covers.</summary>
        public double ShortAcrossMm { get; }

        /// <summary>Spare room per side along the target's long axis, in mm; negative when short.</summary>
        public double MarginAlongMm { get; }

        /// <summary>Spare room per side across the target's long axis, in mm; negative when short.</summary>
        public double MarginAcrossMm { get; }

        /// <summary>True when the template's long side had to be turned 90° to sit along the target.</summary>
        public bool AxesSwapped { get; }

        /// <summary>Creates a fit result. All values are in millimetres.</summary>
        public FitResult(double shortAlongMm, double shortAcrossMm, double marginAlongMm,
            double marginAcrossMm, bool axesSwapped)
        {
            ShortAlongMm = shortAlongMm;
            ShortAcrossMm = shortAcrossMm;
            MarginAlongMm = marginAlongMm;
            MarginAcrossMm = marginAcrossMm;
            AxesSwapped = axesSwapped;
        }

        /// <summary>One-line summary for the grid: "fits · 1200 / 800 mm spare" or "short by 300 mm".</summary>
        public string Display
        {
            get
            {
                if (Fits)
                    return $"fits · {MarginAlongMm:F0} / {MarginAcrossMm:F0} mm spare";

                double worst = Math.Max(ShortAlongMm, ShortAcrossMm);
                return $"short by {worst:F0} mm";
            }
        }
    }
}
