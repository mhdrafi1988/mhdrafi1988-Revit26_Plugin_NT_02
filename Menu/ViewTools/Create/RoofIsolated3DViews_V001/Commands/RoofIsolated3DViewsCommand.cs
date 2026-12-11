using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Interop;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Models;
using Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Services;
using Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Infrastructure.Revit;
using Revit26_Plugin_Revised.RoofIsolated3DViews.V001.UI.ViewModels;
using Revit26_Plugin_Revised.RoofIsolated3DViews.V001.UI.Views;
using Revit26_Plugin_Revised.Shared.Services;
using Revit26_Plugin_Revised.Utilities;

namespace Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Commands
{
    /// <summary>
    /// Entry point: validates selection (one or more RoofBase elements), collects roof info,
    /// then opens the modeless window.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class RoofIsolated3DViewsCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements) =>
            ToolGuard.RunCommand(GetType(), commandData, ref message, elements, ExecuteCore);

        private Result ExecuteCore(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                UIDocument uidoc = commandData.Application.ActiveUIDocument;
                Document doc = uidoc.Document;
                string title = ToolCatalog.RoofIsolated3DViews.Name;

                // Collect selected roofs.
                var rows = new List<RoofRow>();
                int ignored = 0;
                foreach (ElementId id in uidoc.Selection.GetElementIds())
                {
                    if (doc.GetElement(id) is RoofBase roof)
                    {
                        (string typeName, string familyName) = RoofBoundsReader.GetRoofTypeInfo(roof);
                        string levelName = RoofBoundsReader.GetLevelName(doc, roof);
                        var pts = RoofBoundsReader.GetSketchPoints(doc, roof.Id.Value);
                        RoofEdgeAnalyzer.EdgeResult? edge = RoofEdgeAnalyzer.Analyze(pts);

                        rows.Add(new RoofRow
                        {
                            ElementId = roof.Id.Value,
                            UniqueId = roof.UniqueId,
                            RoofTypeName = typeName,
                            RoofFamilyName = familyName,
                            LevelName = levelName,
                            LongestEdgeMm = edge?.LongestEdgeMm ?? 0,
                        });
                    }
                    else
                    {
                        ignored++;
                    }
                }

                if (rows.Count == 0)
                {
                    TaskDialog.Show(title, "Select one or more roofs, then run the tool again.");
                    return Result.Cancelled;
                }

                rows = rows.OrderBy(r => r.ElementId).ToList();
                for (int i = 0; i < rows.Count; i++)
                    rows[i].Index = i + 1;

                // Collect view types and templates for the dropdowns.
                var viewTypes = RoofBoundsReader.ViewTypes(doc);
                var templates = RoofBoundsReader.Templates(doc);

                var vm = new ViewModel_RoofIsolated3DViews(rows, viewTypes, templates, ignored);
                var window = new RoofIsolated3DViewsWindow(vm);
                new WindowInteropHelper(window) { Owner = commandData.Application.MainWindowHandle };
                window.Show();

                return Result.Succeeded;
            }
            catch (OperationCanceledException)
            {
                return Result.Cancelled;
            }
            catch (Exception ex)
            {
                Logger.Error("RoofIsolated3DViewsCommand", ex);
                message = ex.Message;
                TaskDialog.Show(ToolCatalog.RoofIsolated3DViews.Name,
                    $"The tool could not start.\n\n{ex.Message}");
                return Result.Failed;
            }
        }
    }
}
