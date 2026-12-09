using Autodesk.Revit.UI;
using Revit26_Plugin_Revised.Resources.Icons;
using Revit26_Plugin_Revised.Shared.Services;

namespace Revit26_Plugin_Revised.Menu.Ribbon
{
    /// <summary>Builds the QA panel on the Model tab.</summary>
    public static class QARibbon
    {
        private const string Icons = "Revit26_Plugin_Revised.Resources.Icons.QA.";

        /// <summary>Creates the QA panel with the Model Change Tracker button.</summary>
        public static void Build(UIControlledApplication app, string tabName, string assemblyPath)
        {
            RibbonPanel panel = app.CreateRibbonPanel(tabName, "QA");

            var modelChangeTracker = new PushButtonData(
                "Btn_ModelChangeTracker_V001",
                "Model Change\nTracker",
                assemblyPath,
                "Revit26_Plugin_Revised.ModelChangeTracker.V001.Commands.ModelChangeTrackerCommand")
            {
                Image = ImageUtils.Load(Icons + "ModelChangeTracker_16.png"),
                LargeImage = ImageUtils.Load(Icons + "ModelChangeTracker_32.png"),
                ToolTip = ToolCatalog.ModelChangeTracker.Tip(
                    "Take a baseline snapshot of a workshared model after shop drawing submission, " +
                    "then compare the current model against it to detect moved, edited, deleted or " +
                    "added elements. Shows who changed each element and lets you accept or reject changes.")
            };
            panel.AddItem(modelChangeTracker);
        }
    }
}
