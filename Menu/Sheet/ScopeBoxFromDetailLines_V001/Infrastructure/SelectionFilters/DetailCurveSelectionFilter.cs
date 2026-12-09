using Autodesk.Revit.DB;
using Autodesk.Revit.UI.Selection;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Infrastructure.SelectionFilters
{
    /// <summary>
    /// Restricts PickObjects to Detail Curves — no Model Lines, no other categories. Same shape as
    /// the filter in Detail Line Closed Loop V003, so picking behaves the same across the suite.
    /// </summary>
    public class DetailCurveSelectionFilter : ISelectionFilter
    {
        /// <summary>Allows only detail curves.</summary>
        public bool AllowElement(Element elem) =>
            elem is DetailCurve dc && dc.CurveElementType == CurveElementType.DetailCurve;

        /// <summary>No sub-element picking: the whole curve is the unit of selection.</summary>
        public bool AllowReference(Reference reference, XYZ position) => false;
    }
}
