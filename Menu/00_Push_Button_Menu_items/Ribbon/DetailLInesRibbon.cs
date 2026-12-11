using Autodesk.Revit.UI;
using Revit26_Plugin_Revised.Resources.Icons;
using Revit26_Plugin_Revised.Shared.Services;
using System.Collections.Generic;

namespace Revit26_Plugin_Revised.Menu.Ribbon
{
    /// <summary>
    /// Builds the Detail Lines panel: From Links, Closed Loop and Line Dims stacked in one column,
    /// then Line Manager as a large dropdown (V002, then V001) beside the stack (a stack holds at most three items),
    /// then Section Lines as a large button of its own.
    /// Replaces the one-button Detail Line Create, Detail Line Process and Dimensions panels
    /// (plugin 2.4.0) so Revit has room to show every button name.
    /// </summary>
    public static class DetailLInesRibbon
    {
        /// <summary>Creates the Detail Lines panel on <paramref name="tabName"/>.</summary>
        public static void Build(UIControlledApplication app, string tabName, string assemblyPath)
        {
            RibbonPanel panel = app.CreateRibbonPanel(tabName, "Detail Lines");

            // Coexisting versions share one pulldown: highest version number first,
            // every older version below it in descending order. Each tool lists only
            // its latest two versions.
            var linesVA009 = new PushButtonData("Btn_ DeatailLInes VA009", "From Links VA009", assemblyPath, "Revit26_Plugin_Revised.LinkedDetailLineGenerator.VA009.Commands.OpenLinkedDetailLineGeneratorCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.Linematch32_16.png"),
                ToolTip = RibbonLayoutHelper.VersionTip("Detail Lines From Links", "VA009",
                    "Draws detail lines in the active view from elements you choose in linked models.")
            };
            var linesVA010 = new PushButtonData("Btn_ DeatailLInes VA010", "From Links VA010", assemblyPath, "Revit26_Plugin_Revised.LinkedDetailLineGenerator.VA010.Commands.OpenLinkedDetailLineGeneratorCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.Linematch32_16.png"),
                ToolTip = RibbonLayoutHelper.VersionTip("Detail Lines From Links", "VA010",
                    "VA009 + ToolViewModelBase (Options 1/2/3): base log/shell, 3-way partial split, TreeVisibilityFilter service.")
            };
            var linesPulldownData = RibbonLayoutHelper.CreatePulldownButtonData("Pulldown_DetailLinesFromLinks", "From Links", linesVA010);

            var closedLoopV002 = new PushButtonData("Btn_DetailLineClosedLoop_V002", "Closed Loop V002", assemblyPath, "Revit26_Plugin_Revised.DetailLineClosedLoop.V002.Commands.DetailLineClosedLoopCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.ClosedLoop_16.png"),
                ToolTip = RibbonLayoutHelper.VersionTip("Detail Line Closed Loop", "V002",
                    "UI Standard layout: two-column middle with a full-height Created Lines grid, footer log, Run → Close.")
            };
            var closedLoopV003 = new PushButtonData("Btn_DetailLineClosedLoop_V003", "Closed Loop V003", assemblyPath, "Revit26_Plugin_Revised.DetailLineClosedLoop.V003.Commands.DetailLineClosedLoopCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.ClosedLoop_16.png"),
                ToolTip = RibbonLayoutHelper.VersionTip("Detail Line Closed Loop", "V003",
                    "Trim, merge and close a detail-line boundary.")
            };
            var closedLoopPulldownData = RibbonLayoutHelper.CreatePulldownButtonData("Pulldown_DetailLineClosedLoop", "Closed Loop", closedLoopV003);

            var lineDimsPulldownData = DimensionsRibbon.CreateDetailLineDimPulldown(assemblyPath, out var lineDimsVersions);

            var items = RibbonLayoutHelper.AddStackedButtons(panel, new List<RibbonItemData> { linesPulldownData, closedLoopPulldownData, lineDimsPulldownData });
            RibbonLayoutHelper.WirePulldownButton(items, "Pulldown_DetailLinesFromLinks", linesVA010, linesVA009);
            RibbonLayoutHelper.WirePulldownButton(items, "Pulldown_DetailLineClosedLoop", closedLoopV003, closedLoopV002);
            RibbonLayoutHelper.WirePulldownButton(items, DimensionsRibbon.DetailLineDimPulldownName, lineDimsVersions);

            // Line Manager lists V002 first (it supplies the dropdown's icon), then V001.
            var lineManagerV002 = new PushButtonData("Btn_DetailLineManager_V002", "Line Manager", assemblyPath, "Revit26_Plugin_Revised.DetailLineManager.V002.Commands.DetailLineManagerCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.CreateDetailLines_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.CreateDetailLines_32.png"),
                ToolTip = ToolCatalog.DetailLineManagerV002.Tip(
                    "Everything in V001, plus a Rename styles tab: find/replace (regex), prefix, suffix and case for line styles, "
                    + "with a preview that flags duplicate and invalid names before anything changes.")
            };
            var lineManagerV001 = new PushButtonData("Btn_DetailLineManager_V001", "Line Manager (classic)", assemblyPath, "Revit26_Plugin_Revised.DetailLineManager.V001.Commands.DetailLineManagerCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.CreateDetailLines_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.CreateDetailLines_32.png"),
                ToolTip = ToolCatalog.DetailLineManager.Tip(
                    "Find detail lines by scope, style, view, weight and length. Delete duplicates, short lines and unused line styles, "
                    + "and delete or join overlapping lines; attached dimensions and tags are shown before you confirm. "
                    + "Assign styles or change line weights (style, per-view override).")
            };
            PulldownButtonData lineManagerPulldown = RibbonLayoutHelper.CreatePulldownButtonData("Pulldown_DetailLineManager", "Line Manager", lineManagerV002);
            lineManagerPulldown.LargeImage = lineManagerV002.LargeImage;
            var lineManagerItem = panel.AddItem(lineManagerPulldown);
            RibbonLayoutHelper.WirePulldownButton(new List<RibbonItem> { lineManagerItem }, "Pulldown_DetailLineManager",
                lineManagerV002, lineManagerV001);

            // Section Lines: the only tool on this panel that draws in a section rather than a plan,
            // so it does not belong in any of the stacked dropdowns. V004 on top (highest version),
            // V003 second, V002 third, V001 fourth.
            var sectionLinesV004 = new PushButtonData("Btn_SectionRoofDetailLines_V004", "Section Lines", assemblyPath, "Revit26_Plugin_Revised.SectionRoofDetailLines.V004.Commands.SectionRoofDetailLinesCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.SectionRoofDetailLines_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.SectionRoofDetailLines_32.png"),
                ToolTip = ToolCatalog.SectionRoofDetailLinesV004.Tip(
                    "Everything in V003, plus individual enable/position per text note (9 positions), "
                    + "3 filled regions each with its own hatch type, and all sheet sections ticked by default.")
            };
            var sectionLinesV003 = new PushButtonData("Btn_SectionRoofDetailLines_V003", "Section Lines (V003)", assemblyPath, "Revit26_Plugin_Revised.SectionRoofDetailLines.V003.Commands.SectionRoofDetailLinesCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.SectionRoofDetailLines_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.SectionRoofDetailLines_32.png"),
                ToolTip = ToolCatalog.SectionRoofDetailLinesV003.Tip(
                    "Everything in V002, plus structural column and framing profile tracing with per-side control (top/left/right), "
                    + "Independent or Adjacent-to-roof mode, 3 free-form text note annotations, and 2 filled region hatches with "
                    + "collision avoidance — all from both the host model and linked files.")
            };
            var sectionLinesV002 = new PushButtonData("Btn_SectionRoofDetailLines_V002", "Section Lines (V002)", assemblyPath, "Revit26_Plugin_Revised.SectionRoofDetailLines.V002.Commands.SectionRoofDetailLinesCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.SectionRoofDetailLines_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.SectionRoofDetailLines_32.png"),
                ToolTip = ToolCatalog.SectionRoofDetailLinesV002.Tip(
                    "Everything in V001, and the sections no longer have to be on a sheet: list them from the active sheet, "
                    + "from the whole model, or from what is selected in the project browser, with a tick box for whether sections "
                    + "already placed on a sheet are listed at all. A sortable, filterable, groupable grid shows each section's sheet, "
                    + "detail number, scale, crop, status and what the last run did to it.")
            };
            var sectionLinesV001 = new PushButtonData("Btn_SectionRoofDetailLines_V001", "Section Lines (classic)", assemblyPath, "Revit26_Plugin_Revised.SectionRoofDetailLines.V001.Commands.SectionRoofDetailLinesCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.SectionRoofDetailLines_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.DetailLiner.SectionRoofDetailLines_32.png"),
                ToolTip = ToolCatalog.SectionRoofDetailLines.Tip(
                    "Open a sheet: lists every element its sections show, from the host model and from each loaded link, "
                    + "then traces the cut profile of the roofs you tick and draws a line on the walls beside them, in the sections themselves. "
                    + "Up to 10 sections in one run, one Undo step.")
            };
            PulldownButtonData sectionLinesPulldown = RibbonLayoutHelper.CreatePulldownButtonData(
                "Pulldown_SectionRoofDetailLines", "Section Lines", sectionLinesV004);
            sectionLinesPulldown.LargeImage = sectionLinesV004.LargeImage;
            var sectionLinesItem = panel.AddItem(sectionLinesPulldown);
            RibbonLayoutHelper.WirePulldownButton(new List<RibbonItem> { sectionLinesItem }, "Pulldown_SectionRoofDetailLines",
                sectionLinesV004, sectionLinesV003, sectionLinesV002, sectionLinesV001);
        }
    }
}
