using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.CalloutCOP.V021.Helpers;

namespace Revit26_Plugin_Revised.CalloutCOP.V021.Services
{
    public static class ReferenceCalloutService
    {
        private const double MmToFeet = 1.0 / 304.8;
        private const double AspectLong = 1.5;
        private const double AspectShort = 1.0 / AspectLong;

        /// <summary>
        /// Creates a single reference callout on parentView pointing at referenceView.
        /// offsetMm shifts the callout center along the view's sheet-space horizontal
        /// axis (negative = left, 0 = center, positive = right), scaled by the parent
        /// view's print scale before conversion to feet.
        /// <paramref name="isHorizontal"/>: true = landscape rectangle, false = portrait.
        /// </summary>
        public static void CreateReferenceCallout(
            Document doc,
            View parentView,
            View referenceView,
            double sizeMm,
            double offsetMm,
            bool isHorizontal = true)
        {
            RevitViewValidator.ValidateParentForReferenceCallout(parentView);
            RevitViewValidator.ValidateReferenceTargetView(referenceView);
            RevitViewValidator.ValidatePlacementContext(doc, parentView, referenceView);

            var section = (ViewSection)parentView;
            var box = section.CropBox;
            var tf = box.Transform;

            var baseCenter = tf.OfPoint((box.Min + box.Max) * 0.5);
            var right = tf.BasisX.Normalize();
            var up = tf.BasisY.Normalize();

            var offsetFeet = (offsetMm * parentView.Scale) * MmToFeet;
            var center = baseCenter + right * offsetFeet;

            var half = (sizeMm * MmToFeet) / 2.0;
            var halfX = isHorizontal ? half * AspectLong : half * AspectShort;
            var halfY = isHorizontal ? half * AspectShort : half * AspectLong;

            var p1 = center - right * halfX - up * halfY;
            var p2 = center + right * halfX + up * halfY;

            ViewSection.CreateReferenceCallout(
                doc,
                section.Id,
                referenceView.Id,
                p1,
                p2);
        }
    }
}
