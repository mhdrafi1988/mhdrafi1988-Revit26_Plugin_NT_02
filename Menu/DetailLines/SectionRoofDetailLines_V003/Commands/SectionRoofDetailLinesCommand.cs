using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V003.Core.Models;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V003.Core.Services;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V003.UI.ViewModels;
using Revit26_Plugin_Revised.SectionRoofDetailLines.V003.UI.Views;
using Revit26_Plugin_Revised.Shared.Services;
using System.Windows.Interop;

namespace Revit26_Plugin_Revised.SectionRoofDetailLines.V003.Commands
{
    /// <summary>
    /// Opens Section Roof Detail Lines: lists the sections of the active sheet, of the whole model,
    /// or of the project-browser selection, and everything they show from the host model and from
    /// every loaded link, then draws the cut profile of the ticked roofs and a line on the walls
    /// beside them, in the sections themselves.
    /// <para>
    /// Unlike V001 this opens from any project view. A sheet, or a section placed on one, opens on
    /// the active sheet; anywhere else opens on every section in the model, so the tool is never a
    /// dead end.
    /// </para>
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class SectionRoofDetailLinesCommand : IExternalCommand
    {
        /// <summary>Folder under %AppData%\Revit26_Plugin_Revised holding this tool's settings.</summary>
        public const string SettingsFolder = "SectionRoofDetailLines";

        /// <summary>
        /// V003's settings file inside <see cref="SettingsFolder"/>. Its own file, so running V003
        /// never overwrites the choices V002 saved in settings_v002.json.
        /// </summary>
        public const string SettingsFileName = "settings_v003.json";

        /// <summary>Revit entry point — delegates to <see cref="ToolGuard.RunCommand"/>.</summary>
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
            => ToolGuard.RunCommand(GetType(), commandData, ref message, elements, ExecuteUnguarded);

        private Result ExecuteUnguarded(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIApplication uiApp = commandData.Application;
            UIDocument uiDoc = uiApp.ActiveUIDocument;
            Document doc = uiDoc?.Document;
            string title = ToolCatalog.SectionRoofDetailLinesV003.Title;

            if (doc == null)
            {
                TaskDialog.Show(title, "Open a project first.");
                return Result.Cancelled;
            }

            if (doc.IsFamilyDocument)
            {
                TaskDialog.Show(title, "This tool works in a project, not in the Family Editor.");
                return Result.Cancelled;
            }

            if (doc.IsReadOnly)
            {
                TaskDialog.Show(title, "The active project is read-only, so no detail line can be created in it.");
                return Result.Cancelled;
            }

            View activeView = uiDoc.ActiveView;
            string viewProblem = SheetSectionCollector.CheckView(activeView);
            if (viewProblem != null)
            {
                TaskDialog.Show(title, viewProblem);
                return Result.Cancelled;
            }

            SectionRoofLinesSettings settings = LoadSettings();

            // The saved source only applies where it can: asking for the active sheet from a plan
            // view would list nothing, so the view decides in that case.
            SectionSourceKind source = settings.SectionSource == SectionSourceKind.ActiveSheet
                ? SheetSectionCollector.DefaultSource(doc, activeView)
                : settings.SectionSource;

            // Read the model here, while the command still has Revit's API context, so the window
            // opens with its sections already in it. The active sheet reads their contents too —
            // a sheet holds few enough sections for that, and it keeps V001's behaviour. Any other
            // source lists the sections only; the contents follow for the ones that get ticked.
            var reader = new ModelReader();
            ModelSnapshot snapshot = source == SectionSourceKind.ActiveSheet
                ? reader.Read(doc, uiDoc, activeView, source)
                : reader.ReadSections(doc, uiDoc, activeView, source);

            // An empty list is no longer a refusal: the window opens, says why, and lets the source
            // be switched — which is the whole point of being able to reach sections off the sheet.
            var window = new SectionRoofDetailLinesWindow(
                new ViewModel_SectionRoofDetailLines(uiApp, snapshot, settings));

            new WindowInteropHelper(window).Owner = uiApp.MainWindowHandle;
            window.Show(); // modeless — Refresh and Create go through an ExternalEvent
            return Result.Succeeded;
        }

        /// <summary>
        /// V003's settings, or — the first time it runs, when it has no file of its own yet — the
        /// choices V002 saved, so a user moving up to V003 finds their line styles, roof sides, wall
        /// face and tolerance already set. <see cref="SectionRoofLinesSettings.Normalize"/> migrates
        /// the file it reads, whichever one that was.
        /// </summary>
        private static SectionRoofLinesSettings LoadSettings()
        {
            var own = SettingsService<SectionRoofLinesSettings>.Load(SettingsFolder, SettingsFileName);

            // A file V003 has written carries version 4. Anything less means Load fell back to a
            // fresh instance because no V003 file exists, so V002's is worth a look.
            if (own.Version >= 4) return own.Normalize();

            var v002 = SettingsService<SectionRoofLinesSettings>.Load(SettingsFolder, "settings_v002.json");
            if (v002.Version >= 3) return v002.Normalize();

            return SettingsService<SectionRoofLinesSettings>.Load(SettingsFolder).Normalize();
        }
    }
}
