using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.SheetAutoRearrange.V032.Core.Models;
using System.Collections.Generic;
using System.Linq;

namespace Revit26_Plugin_Revised.SheetAutoRearrange.V032.Core.Services
{
    /// <summary>
    /// Reads all Viewport elements placed on a given sheet and builds the
    /// ViewOnSheetItem rows the grid binds to. Read-only — no transaction
    /// required, safe to call from the ViewModel constructor / on load.
    /// </summary>
    public class ViewportCollectorService
    {
        private const double FeetToMm = 304.8;

        /// <summary>
        /// Collects every viewport on <paramref name="sheet"/> and returns one
        /// ViewOnSheetItem per viewport, in no particular order (grid handles sort).
        /// </summary>
        public List<ViewOnSheetItem> CollectViewsOnSheet(Document doc, ViewSheet sheet)
        {
            var items = new List<ViewOnSheetItem>();

            var viewportIds = sheet.GetAllViewports();
            foreach (var vpId in viewportIds)
            {
                if (doc.GetElement(vpId) is not Viewport viewport)
                    continue;

                var view = doc.GetElement(viewport.ViewId) as View;
                if (view == null)
                    continue;

                var box = viewport.GetBoxOutline();
                double widthMm = (box.MaximumPoint.X - box.MinimumPoint.X) * FeetToMm;
                double heightMm = (box.MaximumPoint.Y - box.MinimumPoint.Y) * FeetToMm;
                XYZ center = (box.MaximumPoint + box.MinimumPoint) * 0.5;

                var item = new ViewOnSheetItem(
                    viewportId: vpId,
                    viewId: view.Id,
                    viewName: view.Name,
                    viewType: view.ViewType,
                    viewTypeName: view.ViewType.ToString(),
                    scaleDisplay: FormatScale(view),
                    widthMm: widthMm,
                    heightMm: heightMm,
                    currentCenter: center);
                // V032: the title's outline and line length too, for the view-title options.
                ViewTitleService.Measure(viewport, item);

                // V032.2: crop region bounds projected to sheet space, and detail number.
                MeasureCropRegion(viewport, view, box, item);
                item.DetailNumber = viewport.get_Parameter(BuiltInParameter.VIEWPORT_DETAIL_NUMBER)?.AsString();

                items.Add(item);
            }

            return items;
        }

        /// <summary>
        /// V032.2: reads the view's crop box and projects it onto the sheet, relative to
        /// the viewport box's lower-left corner. Works even when the crop region is not visible.
        /// </summary>
        private static void MeasureCropRegion(Viewport viewport, View view, Outline vpBox, ViewOnSheetItem item)
        {
            try
            {
                var cropBox = view.CropBox;
                if (cropBox == null || cropBox.Max.X <= cropBox.Min.X || cropBox.Max.Y <= cropBox.Min.Y)
                    return;

                // Crop box is in view coordinates. The viewport centre maps to the crop box centre,
                // and the scale converts view units to sheet units.
                int scale = 1;
                try { scale = view.Scale; if (scale <= 0) scale = 1; } catch { }
                double s = 1.0 / scale;

                double cropCX = (cropBox.Min.X + cropBox.Max.X) * 0.5;
                double cropCY = (cropBox.Min.Y + cropBox.Max.Y) * 0.5;
                double cropW = (cropBox.Max.X - cropBox.Min.X) * s;
                double cropH = (cropBox.Max.Y - cropBox.Min.Y) * s;

                // Viewport box centre on sheet
                double vpCX = (vpBox.MinimumPoint.X + vpBox.MaximumPoint.X) * 0.5;
                double vpCY = (vpBox.MinimumPoint.Y + vpBox.MaximumPoint.Y) * 0.5;
                double vpMinX = vpBox.MinimumPoint.X;
                double vpMinY = vpBox.MinimumPoint.Y;

                // Crop region centre on sheet = viewport centre (the viewport is centred on the crop)
                double cropSheetMinX = vpCX - cropW / 2.0 - vpMinX;
                double cropSheetMinY = vpCY - cropH / 2.0 - vpMinY;
                double cropSheetMaxX = vpCX + cropW / 2.0 - vpMinX;
                double cropSheetMaxY = vpCY + cropH / 2.0 - vpMinY;

                item.SetCropRegion(cropSheetMinX, cropSheetMinY, cropSheetMaxX, cropSheetMaxY);
            }
            catch
            {
                // Some view types (schedules, legends) don't support CropBox.
            }
        }

        /// <summary>
        /// "1:N" for views with a Scale property; "—" for schedules, legends,
        /// and any other view type where Scale doesn't apply.
        /// ASSUMPTION: uses View.Scale (int) directly per Rafi's confirmation —
        /// no shared formatting helper existed to port from.
        /// </summary>
        private string FormatScale(View view)
        {
            if (view.ViewType == ViewType.Schedule || view.ViewType == ViewType.Legend)
                return "—";

            try
            {
                int scale = view.Scale;
                return scale > 0 ? $"1:{scale}" : "—";
            }
            catch
            {
                // View.Scale throws for a handful of view types that don't support it.
                return "—";
            }
        }
    }
}
