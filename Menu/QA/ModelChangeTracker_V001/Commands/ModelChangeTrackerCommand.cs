using System;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Revit26_Plugin_Revised.ModelChangeTracker.V001.UI.Views;
using Revit26_Plugin_Revised.Shared.Services;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001
{
    /// <summary>Ribbon command that opens the Model Change Tracker window.</summary>
    [Transaction(TransactionMode.Manual)]
    public class ModelChangeTrackerCommand : IExternalCommand
    {
        private static ModelChangeTrackerWindow _window;

        /// <inheritdoc/>
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            return ToolGuard.RunCommand(GetType(), commandData, ref message, elements, Body);
        }

        private static Result Body(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIApplication uiApp = commandData.Application;
            UIDocument uiDoc = uiApp.ActiveUIDocument;
            if (uiDoc == null)
            {
                new TaskDialog(ToolCatalog.ModelChangeTracker.Name)
                {
                    MainIcon = TaskDialogIcon.TaskDialogIconWarning,
                    MainInstruction = "No document is open.",
                    MainContent = "Open a workshared model before running Model Change Tracker."
                }.Show();
                return Result.Cancelled;
            }

            Document doc = uiDoc.Document;
            if (!doc.IsWorkshared)
            {
                new TaskDialog(ToolCatalog.ModelChangeTracker.Name)
                {
                    MainIcon = TaskDialogIcon.TaskDialogIconWarning,
                    MainInstruction = "This model is not workshared.",
                    MainContent = "Model Change Tracker requires a workshared model so it can track who changed each element."
                }.Show();
                return Result.Cancelled;
            }

            if (_window != null && _window.IsLoaded)
            {
                _window.Activate();
                return Result.Succeeded;
            }

            var vm = new ViewModel_ModelChangeTracker(uiApp);
            _window = new ModelChangeTrackerWindow(vm);
            _window.Show();
            return Result.Succeeded;
        }
    }
}
