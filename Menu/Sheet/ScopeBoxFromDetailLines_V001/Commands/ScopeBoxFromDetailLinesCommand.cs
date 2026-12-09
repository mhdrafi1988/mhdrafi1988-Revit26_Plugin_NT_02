using System;
using System.Windows.Interop;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.UI.ViewModels;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.UI.Views;
using Revit26_Plugin_Revised.Shared.Services;
using Revit26_Plugin_Revised.Utilities;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Commands
{
    /// <summary>
    /// Ribbon entry point for Scope Box From Detail Lines. Opens the modeless window; the window
    /// owns the ViewModel, which creates its ExternalEvent here, inside a valid API context.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public sealed class ScopeBoxFromDetailLinesCommand : IExternalCommand
    {
        /// <inheritdoc/>
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements) =>
            ToolGuard.RunCommand(GetType(), commandData, ref message, elements, ExecuteCore);

        private Result ExecuteCore(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                UIApplication uiApp = commandData.Application;
                Document doc = uiApp.ActiveUIDocument?.Document;

                if (doc == null)
                {
                    TaskDialog.Show(ToolCatalog.ScopeBoxFromDetailLines.Name, "No active Revit document.");
                    return Result.Failed;
                }

                if (doc.IsReadOnly)
                {
                    TaskDialog.Show(ToolCatalog.ScopeBoxFromDetailLines.Name, "The document is read-only.");
                    return Result.Failed;
                }

                var vm = new ViewModel_ScopeBoxFromDetailLines(uiApp);
                var window = new ScopeBoxFromDetailLinesWindow { DataContext = vm };

                new WindowInteropHelper(window).Owner = uiApp.MainWindowHandle;
                window.Show();

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                Logger.Error("ScopeBoxFromDetailLinesCommand", ex);
                message = ex.Message;
                return Result.Failed;
            }
        }
    }
}
