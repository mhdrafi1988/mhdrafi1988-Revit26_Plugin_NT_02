using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V002.Core.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V002.Core.Services
{
    /// <summary>
    /// Works out which section views one run covers: every section placed on the sheet in front of
    /// the user. Read-only.
    /// <para>
    /// The sheet is the active view when a sheet is open, and the sheet the active section sits on
    /// when a section is open. A section that is on no sheet is still offered on its own, so the
    /// tool is usable before the sections reach a sheet.
    /// </para>
    /// </summary>
    public static class SheetSectionCollector
    {
        /// <summary>
        /// Why <paramref name="view"/> cannot start a run, or null when it can.
        /// <para>
        /// V002 opens from any project view: a sheet or a placed section starts on
        /// <see cref="SectionSourceKind.ActiveSheet"/>, and anywhere else starts on
        /// <see cref="SectionSourceKind.AllInModel"/>, so the tool is never a dead end. Only a view
        /// template, which is not a view of the model at all, is refused.
        /// </para>
        /// </summary>
        public static string CheckView(View view)
        {
            if (view == null)
                return "Open a view in the project, then run the tool again.";
            if (view.IsTemplate)
                return "The active view is a view template. Open a sheet, a section, or any project view.";
            return null;
        }

        /// <summary>
        /// Which source the window should open on: the active sheet when a sheet or a placed section
        /// is open, the whole model otherwise.
        /// </summary>
        public static SectionSourceKind DefaultSource(Document doc, View activeView)
        {
            if (doc == null || activeView == null) return SectionSourceKind.AllInModel;
            if (activeView is ViewSheet) return SectionSourceKind.ActiveSheet;
            if (activeView is ViewSection section && IsSectionView(section) && ResolveSheet(doc, section) != null)
                return SectionSourceKind.ActiveSheet;
            return SectionSourceKind.AllInModel;
        }

        /// <summary>
        /// Every section and detail view in <paramref name="doc"/>, whether or not it is on a sheet,
        /// with the sheet and detail number filled in for those that are.
        /// <para>
        /// The viewports are read once into a lookup keyed by view id, so this costs one extra
        /// collector rather than one per section — which matters, because this is the source meant
        /// for a model with hundreds of sections.
        /// </para>
        /// </summary>
        public static List<SectionTarget> CollectAllInModel(Document doc)
        {
            if (doc == null) throw new ArgumentNullException(nameof(doc));

            Dictionary<long, Viewport> byView = ViewportsByView(doc);
            var targets = new List<SectionTarget>();

            foreach (ViewSection view in new FilteredElementCollector(doc)
                         .OfClass(typeof(ViewSection)).Cast<ViewSection>())
            {
                if (!IsSectionView(view)) continue;
                targets.Add(DescribeWithLookup(doc, view, byView));
            }

            return Order(targets);
        }

        /// <summary>
        /// The section and detail views selected in the project browser. A selected
        /// <see cref="ViewSheet"/> stands for its own sections, so selecting a few sheets runs over
        /// all of them; a selection that holds neither gives an empty list.
        /// </summary>
        public static List<SectionTarget> CollectSelection(UIDocument uiDoc)
        {
            if (uiDoc == null) throw new ArgumentNullException(nameof(uiDoc));
            Document doc = uiDoc.Document;
            if (doc == null) return new List<SectionTarget>();

            Dictionary<long, Viewport> byView = ViewportsByView(doc);
            var targets = new List<SectionTarget>();
            var seen = new HashSet<long>();

            foreach (ElementId id in uiDoc.Selection.GetElementIds())
            {
                Element element = doc.GetElement(id);
                if (element == null) continue;

                switch (element)
                {
                    case ViewSection section when IsSectionView(section):
                        if (seen.Add(section.Id.Value))
                            targets.Add(DescribeWithLookup(doc, section, byView));
                        break;

                    case ViewSheet sheet:
                        foreach (ElementId viewportId in sheet.GetAllViewports())
                        {
                            if (doc.GetElement(viewportId) is not Viewport viewport) continue;
                            if (doc.GetElement(viewport.ViewId) is not ViewSection placed) continue;
                            if (!IsSectionView(placed)) continue;
                            if (seen.Add(placed.Id.Value))
                                targets.Add(Describe(doc, placed, viewport, sheet));
                        }
                        break;

                    case Viewport selectedViewport:
                        // A viewport picked on a sheet stands for the view inside it.
                        if (doc.GetElement(selectedViewport.ViewId) is ViewSection inViewport
                            && IsSectionView(inViewport) && seen.Add(inViewport.Id.Value))
                        {
                            targets.Add(Describe(doc, inViewport, selectedViewport,
                                doc.GetElement(selectedViewport.SheetId) as ViewSheet));
                        }
                        break;
                }
            }

            return Order(targets);
        }

        /// <summary>Every viewport in the document, keyed by the id of the view it places.</summary>
        private static Dictionary<long, Viewport> ViewportsByView(Document doc)
        {
            var byView = new Dictionary<long, Viewport>();
            foreach (Viewport viewport in new FilteredElementCollector(doc)
                         .OfClass(typeof(Viewport)).Cast<Viewport>())
            {
                byView[viewport.ViewId.Value] = viewport;
            }
            return byView;
        }

        private static SectionTarget DescribeWithLookup(
            Document doc, ViewSection view, Dictionary<long, Viewport> byView)
        {
            byView.TryGetValue(view.Id.Value, out Viewport viewport);
            ViewSheet sheet = viewport == null ? null : doc.GetElement(viewport.SheetId) as ViewSheet;
            return Describe(doc, view, viewport, sheet);
        }

        /// <summary>
        /// Sheet order: placed sections first by sheet number, then by detail number, then by name;
        /// sections on no sheet last, by name.
        /// </summary>
        private static List<SectionTarget> Order(List<SectionTarget> targets)
            => targets
                .OrderBy(t => t.IsOnSheet ? 0 : 1)
                .ThenBy(t => t.SheetNumber, StringComparer.OrdinalIgnoreCase)
                .ThenBy(t => DetailNumberOrder(t.DetailNumber))
                .ThenBy(t => t.DetailNumber, StringComparer.OrdinalIgnoreCase)
                .ThenBy(t => t.ViewName, StringComparer.OrdinalIgnoreCase)
                .ToList();

        /// <summary>True for the section and detail views this tool draws in.</summary>
        public static bool IsSectionView(View view)
            => view is ViewSection && !view.IsTemplate
               && (view.ViewType == ViewType.Section || view.ViewType == ViewType.Detail);

        /// <summary>
        /// The sections to offer for <paramref name="wanted"/>. The one entry point the reader uses,
        /// so the three sources stay in one place.
        /// <para>
        /// <paramref name="actual"/> can differ from <paramref name="wanted"/>: asking for the
        /// active sheet when the active view is on no sheet falls back to
        /// <see cref="SectionSourceKind.ActiveViewOnly"/>, exactly as V001 did.
        /// </para>
        /// </summary>
        public static List<SectionTarget> CollectFor(
            Document doc, UIDocument uiDoc, View activeView, SectionSourceKind wanted,
            out SectionSourceKind actual, out string sheetLabel)
        {
            if (doc == null) throw new ArgumentNullException(nameof(doc));

            actual = wanted;
            sheetLabel = string.Empty;

            switch (wanted)
            {
                case SectionSourceKind.AllInModel:
                    return CollectAllInModel(doc);

                case SectionSourceKind.CurrentSelection:
                    return uiDoc == null ? new List<SectionTarget>() : CollectSelection(uiDoc);

                default:
                    return Collect(doc, activeView, out actual, out sheetLabel);
            }
        }

        /// <summary>
        /// The sections to offer, in sheet order (by detail number, then by name), with the sheet
        /// they came from. <paramref name="sheetLabel"/> is empty when the sections came from the
        /// active view alone.
        /// </summary>
        public static List<SectionTarget> Collect(
            Document doc, View activeView, out SectionSourceKind source, out string sheetLabel)
        {
            if (doc == null) throw new ArgumentNullException(nameof(doc));

            source = SectionSourceKind.ActiveSheet;
            sheetLabel = string.Empty;

            ViewSheet sheet = ResolveSheet(doc, activeView);
            if (sheet == null)
            {
                // A section that is on no sheet: offer that one view by itself.
                source = SectionSourceKind.ActiveViewOnly;
                if (activeView is ViewSection lone && IsSectionView(lone))
                    return new List<SectionTarget> { Describe(doc, lone, null, null) };
                return new List<SectionTarget>();
            }

            sheetLabel = string.IsNullOrWhiteSpace(sheet.Name)
                ? sheet.SheetNumber
                : $"{sheet.SheetNumber} — {sheet.Name}";

            var targets = new List<SectionTarget>();
            foreach (ElementId viewportId in sheet.GetAllViewports())
            {
                if (doc.GetElement(viewportId) is not Viewport viewport) continue;
                if (doc.GetElement(viewport.ViewId) is not ViewSection section) continue;
                if (!IsSectionView(section)) continue;
                targets.Add(Describe(doc, section, viewport, sheet));
            }

            return targets
                .OrderBy(t => DetailNumberOrder(t.DetailNumber))
                .ThenBy(t => t.DetailNumber, StringComparer.OrdinalIgnoreCase)
                .ThenBy(t => t.ViewName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// The sheet the run belongs to: the active sheet, or the sheet the active section is
        /// placed on. Null when neither applies.
        /// </summary>
        public static ViewSheet ResolveSheet(Document doc, View activeView)
        {
            if (activeView is ViewSheet sheet) return sheet;
            if (activeView is not ViewSection section || !IsSectionView(section)) return null;

            foreach (Viewport viewport in new FilteredElementCollector(doc)
                         .OfClass(typeof(Viewport)).Cast<Viewport>())
            {
                if (viewport.ViewId != section.Id) continue;
                return doc.GetElement(viewport.SheetId) as ViewSheet;
            }
            return null;
        }

        private static SectionTarget Describe(Document doc, ViewSection view, Viewport viewport, ViewSheet sheet)
        {
            var target = new SectionTarget
            {
                ViewKey = view.Id.Value,
                ViewName = view.Name,
                Scale = SafeScale(view),
                DetailNumber = viewport?.get_Parameter(BuiltInParameter.VIEWPORT_DETAIL_NUMBER)?.AsString() ?? string.Empty,
                SheetNumber = sheet?.SheetNumber ?? string.Empty,
                SheetName = sheet?.Name ?? string.Empty,
                IsOnSheet = sheet != null,
                ViewTypeName = view.ViewType == ViewType.Detail ? "Detail" : "Section",
                CropInactive = !SafeCropActive(view),
                LockReason = LockReason(doc, view, sheet)
            };
            return target;
        }

        /// <summary>
        /// Worksharing / ACC: why lines cannot be added to the view — it is owned by someone else,
        /// or changed in central since the last reload — or null when they can. Detail lines are
        /// owned by the view, so the view is what has to be available; the sheet is only reported
        /// when it is the thing that is locked.
        /// </summary>
        private static string LockReason(Document doc, View view, ViewSheet sheet)
        {
            if (!doc.IsWorkshared) return null;
            if (doc.IsReadOnly) return "the model is read-only";

            string reason = Lock(doc, view.Id, "the view");
            if (reason == null && sheet != null)
                reason = Lock(doc, sheet.Id, "sheet " + sheet.SheetNumber);
            return reason;
        }

        private static string Lock(Document doc, ElementId id, string what)
        {
            try
            {
                CheckoutStatus status = WorksharingUtils.GetCheckoutStatus(doc, id, out string owner);
                if (status == CheckoutStatus.OwnedByOtherUser)
                    return $"{what} is owned by {(string.IsNullOrWhiteSpace(owner) ? "another user" : owner)}";
                if (WorksharingUtils.GetModelUpdatesStatus(doc, id) == ModelUpdatesStatus.UpdatedInCentral)
                    return $"{what} changed in central — Reload Latest";
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException)
            {
                // A status Revit will not report is not treated as a lock; the transaction
                // would fail later and is reported then.
            }
            return null;
        }

        private static bool SafeCropActive(View view)
        {
            try { return view.CropBoxActive; }
            catch (Autodesk.Revit.Exceptions.ApplicationException) { return false; }
        }

        private static int SafeScale(View view)
        {
            try { return view.Scale; }
            catch (Autodesk.Revit.Exceptions.ApplicationException) { return 0; }
        }

        // "2" sorts before "10"; anything that is not a plain number sorts after the ones that are.
        private static int DetailNumberOrder(string detailNumber)
            => int.TryParse(detailNumber, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)
                ? n
                : int.MaxValue;
    }
}
