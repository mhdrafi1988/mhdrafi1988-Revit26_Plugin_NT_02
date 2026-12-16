using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Revit26_Plugin_Revised.RoofSSLNote.V001.Infrastructure;
using Revit26_Plugin_Revised.RoofSSLNote.V001.UI.ViewModels;
using Revit26_Plugin_Revised.RoofSSLNote.V001.UI.Views;
using Revit26_Plugin_Revised.Shared.Services;
using System.Linq;

namespace Revit26_Plugin_Revised.RoofSSLNote.V001.Commands
{
    /// <summary>
    /// Opens the Roof SSL Note window: analyses selected roofs, shows their SSL and
    /// the floor below, and places text notes in the active plan view.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class RoofSSLNoteCommand : IExternalCommand
    {
        private static RoofSSLNoteWindow _window;

        /// <inheritdoc/>
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
            => ToolGuard.RunCommand(GetType(), commandData, ref message, elements, ExecuteUnguarded);

        private Result ExecuteUnguarded(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc?.Document;

            if (doc == null)
            {
                TaskDialog.Show(ToolCatalog.RoofSSLNote.Title, "Open a project first.");
                return Result.Cancelled;
            }
            if (doc.IsFamilyDocument)
            {
                TaskDialog.Show(ToolCatalog.RoofSSLNote.Title,
                    "Roof SSL Note works on project documents, not families.");
                return Result.Cancelled;
            }
            if (doc.ActiveView is not ViewPlan)
            {
                TaskDialog.Show(ToolCatalog.RoofSSLNote.Title,
                    "Switch to a plan view before running Roof SSL Note.");
                return Result.Cancelled;
            }

            var selectedRoofs = uidoc.Selection.GetElementIds()
                .Where(id => doc.GetElement(id) is Autodesk.Revit.DB.Architecture.RoofBase)
                .ToList();

            if (selectedRoofs.Count == 0)
            {
                TaskDialog.Show(ToolCatalog.RoofSSLNote.Title,
                    "Select one or more roofs first.");
                return Result.Cancelled;
            }

            if (_window != null && _window.IsVisible)
            {
                _window.Activate();
                return Result.Succeeded;
            }

            var handler = new RoofSSLNoteHandler();
            var externalEvent = ExternalEvent.Create(handler);
            var viewModel = new ViewModel_RoofSSLNote(uidoc, handler, externalEvent);

            _window = new RoofSSLNoteWindow(viewModel);
            _window.Closed += (_, _) => { _window = null; externalEvent.Dispose(); };
            _window.Show();

            return Result.Succeeded;
        }
    }
}
