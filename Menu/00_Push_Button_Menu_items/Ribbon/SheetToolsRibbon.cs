using Autodesk.Revit.UI;
using Revit26_Plugin_Revised.Resources.Icons;
using Revit26_Plugin_Revised.Shared.Services;
using System.Collections.Generic;

namespace Revit26_Plugin_Revised.Menu.Ribbon
{
    public static class SheetToolsRibbon
    {
        public static void Build(UIControlledApplication app, string tabName, string assemblyPath)
        {
            RibbonPanel createPanel = app.CreateRibbonPanel(tabName, "Sheet Create");

            // Coexisting versions of each tool share one pulldown button; the
            // highest version number stays first, every older version below it.
            // Each tool lists only its latest two versions.
            var scopeBoxV005 = new PushButtonData("Btn_PlanFromScopeBox.V005", "Scope Box V005", assemblyPath, "Revit26_Plugin_Revised.PlanFromScopeBox.V005.Commands.PlanFromScopeBoxCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.PlanFromScopeBox_V004_16.png"),
                ToolTip = RibbonLayoutHelper.VersionTip("Plan From Scope Box", "V005", "UI Standard layout: fixed header and metrics, footer log with Copy All / Copy Selected, Create → Close.")
            };
            var scopeBoxV006 = new PushButtonData("Btn_PlanFromScopeBox.V006", "Scope Box V006", assemblyPath, "Revit26_Plugin_Revised.PlanFromScopeBox.V006.Commands.PlanFromScopeBoxCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.PlanFromScopeBox_V004_16.png"),
                ToolTip = RibbonLayoutHelper.VersionTip("Plan From Scope Box", "V006", "Creates plan views from scope boxes, places them on sheets and groups them.")
            };
            var scopeBoxPulldownData = RibbonLayoutHelper.CreatePulldownButtonData("Pulldown_PlanFromScopeBox", "Scope Box", scopeBoxV006);

            var sheetPlacerV223 = new PushButtonData("Btn_SmartViewToSheetPlacer.V223", "Sheet Placer V223", assemblyPath, "Revit26_Plugin_Revised.SmartViewToSheetPlacer.V223.SmartViewToSheetPlacerCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SmartViewToSheetPlacer_V222_16.png"),
                ToolTip = RibbonLayoutHelper.VersionTip("Smart View To Sheet Placer", "V223", "UI Standard layout: fixed footer with the Activity Log (Copy All / Copy Selected), Export Logs and Close.")
            };
            var sheetPlacerV224 = new PushButtonData("Btn_SmartViewToSheetPlacer.V224", "Sheet Placer V224", assemblyPath, "Revit26_Plugin_Revised.SmartViewToSheetPlacer.V224.SmartViewToSheetPlacerCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SmartViewToSheetPlacer_V222_16.png"),
                ToolTip = RibbonLayoutHelper.VersionTip("Smart View To Sheet Placer", "V224", "Places views on sheets in guided stages.")
            };
            var sheetPlacerPulldownData = RibbonLayoutHelper.CreatePulldownButtonData("Pulldown_SmartViewToSheetPlacer", "Sheet Placer", sheetPlacerV224);

            // Automated Section Placer: standalone tool (not a SmartViewToSheetPlacer
            // version) — detects section views visible on the active Plan View and
            // runs them through the same packing/placement pipeline.
            var autoSectionPlacerV002 = new PushButtonData("Btn_AutomatedSectionPlacer_V002", "Auto Section Placer V002", assemblyPath, "Revit26_Plugin_Revised.AutomatedSectionPlacer.V002.AutomatedSectionPlacerCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.AutomatedSectionPlacer_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.AutomatedSectionPlacer_32.png"),
                ToolTip = RibbonLayoutHelper.VersionTip("Automated Section Placer", "V002", "UI Standard layout: fixed footer with the Activity Log (Copy All / Copy Selected), Export Logs and Close.")
            };
            var autoSectionPlacerV003 = new PushButtonData("Btn_AutomatedSectionPlacer_V003", "Auto Section Placer V003", assemblyPath, "Revit26_Plugin_Revised.AutomatedSectionPlacer.V003.AutomatedSectionPlacerCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.AutomatedSectionPlacer_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.AutomatedSectionPlacer_32.png"),
                ToolTip = RibbonLayoutHelper.VersionTip("Automated Section Placer", "V003", "Places section views on sheets automatically, packed to fit.")
            };
            var autoSectionPlacerPulldownData = RibbonLayoutHelper.CreatePulldownButtonData("Pulldown_AutomatedSectionPlacer", "Section Placer", autoSectionPlacerV003);

            // Sections To Sheet: separate tool — takes the sections shown in (or selected in) the
            // active view off their old sheets and lays them out on a new sheet.
            var sectionsToSheetV001 = new PushButtonData("Btn_SectionsToSheet_V001", "Sections To Sheet", assemblyPath, "Revit26_Plugin_Revised.SectionsToSheet.V001.Commands.SectionsToSheetCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SectionsToSheet_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SectionsToSheet_32.png"),
                ToolTip = ToolCatalog.SectionsToSheet.Tip(
                    "Lists the section markers shown in the active view (or the selected ones, or picked ones), takes them off " +
                    "the sheet they are on, and lays them out on a new sheet, or on an existing one (in its free space, or " +
                    "re-arranging every view on it): columns that line up, or justified rows, " +
                    "in plan order, bottom-aligned so titles line up. Live preview before anything changes; one Undo step.")
            };

            // Sheet Views Combine: lists the views of the active sheet and a second sheet in one
            // grid and moves the ticked ones onto one target sheet with the packing layout.
            var sheetViewsCombineV001 = new PushButtonData("Btn_SheetViewsCombine.V001", "Combine Sheets", assemblyPath, "Revit26_Plugin_Revised.SheetViewsCombine.V001.Commands.SheetViewsCombineCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SheetViewsCombine_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SheetViewsCombine_32.png"),
                ToolTip = ToolCatalog.SheetViewsCombine.Tip(
                    "Lists the views on the active sheet and a second sheet in one grid, grouped by sheet and view type. " +
                    "Tick the views to combine, pick the target (either sheet, another sheet or a new one), preview the packed " +
                    "layout, then move them in one Undo step. Legends are copied to the same spot.")
            };

            // Sheet Text Replace: finds and replaces text in the text notes of a sheet, in the views
            // the user ticks (and in notes placed on the sheet itself), or of a single view. Started
            // from a plain view, it asks whether to work on that view alone.
            var sheetTextReplaceV001 = new PushButtonData("Btn_SheetTextReplace.V001", "Text Replace", assemblyPath, "Revit26_Plugin_Revised.SheetTextReplace.V001.Commands.SheetTextReplaceCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SheetTextReplace_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SheetTextReplace_32.png"),
                ToolTip = ToolCatalog.SheetTextReplace.Tip(
                    "Find and replace text notes on a sheet — in the views you tick and in notes placed on the sheet " +
                    "itself — or in a single view. Started from a view that is not a sheet, it asks whether to work on " +
                    "that view alone; you can also pick any sheet or view in the window.")
            };

            // Sheet Align & Distribute: tidies the open sheet in place. Unlike Rearrange (which
            // re-packs) and Arrange Views (which re-orders by detail number), every view keeps the
            // row and column it is already in — the only movement is the millimetres needed to line
            // up, and a view that would travel further than the move limit is reported, not moved.
            var alignDistributeV001 = new PushButtonData("Btn_SheetAlignDistribute.V001", "Align && Distribute", assemblyPath, "Revit26_Plugin_Revised.SheetAlignDistribute.V001.Commands.SheetAlignDistributeCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SheetAlignDistribute_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SheetAlignDistribute_32.png"),
                ToolTip = ToolCatalog.SheetAlignDistribute.Tip(
                    "Lines the views already on the open sheet up on the rows and columns they are in, without re-ordering them: " +
                    "each row gets one shared edge and each column one shared edge. Margins and gaps are read off the sheet as it " +
                    "stands, so the layout keeps its own look, and each view can carry its own extra clearance. " +
                    "Suggests four ready-made layouts detected from the sheet: click one to preview it, then Apply. " +
                    "Views that would go over the move limit or cross the margins are your call on Apply. " +
                    "Live preview; one Undo step.")
            };

            // Rearrange and Arrange Views follow in the same panel (the one-column Sheet Place
            // panel was merged in, plugin 2.4.0, so Revit has room to show every button name).
            var rearrangeV028 = new PushButtonData("Btn_SheetAutoRearrange.V028", "Rearrange V028", assemblyPath, "Revit26_Plugin_Revised.SheetAutoRearrange.V028.Commands.SheetAutoRearrangeCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SheetAutoRearrange_V026_16.png"),
                ToolTip = RibbonLayoutHelper.VersionTip("Sheet Auto Rearrange", "V028", "Reselect, remove and repack the views on the active sheet.")
            };
            var rearrangeV029 = new PushButtonData("Btn_SheetAutoRearrange.V029", "Rearrange V029", assemblyPath, "Revit26_Plugin_Revised.SheetAutoRearrange.V029.Commands.SheetAutoRearrangeCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SheetAutoRearrange_V026_16.png"),
                ToolTip = ToolCatalog.SheetAutoRearrangeV029.Tip("V028 plus Align & Distribute: line views up on shared row / column lines and spread them across the usable area.")
            };
            var rearrangeV030 = new PushButtonData("Btn_SheetAutoRearrange.V030", "Rearrange V030", assemblyPath, "Revit26_Plugin_Revised.SheetAutoRearrange.V030.Commands.SheetAutoRearrangeCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SheetAutoRearrange_V026_16.png"),
                ToolTip = ToolCatalog.SheetAutoRearrangeV030.Tip("Redesigned window: large live sheet preview, quick layouts, and settings in three tabs.")
            };
            var rearrangeV031 = new PushButtonData("Btn_SheetAutoRearrange.V031", "Rearrange V031", assemblyPath, "Revit26_Plugin_Revised.SheetAutoRearrange.V031.Commands.SheetAutoRearrangeCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SheetAutoRearrange_V026_16.png"),
                ToolTip = ToolCatalog.SheetAutoRearrangeV031.Tip("V030 plus an Order tab: drag groups and views into order, keep your order or best fit, place groups in a new row, beside, in a side strip or a corner, and save presets.")
            };
            var rearrangeV032 = new PushButtonData("Btn_SheetAutoRearrange.V032", "Rearrange V032", assemblyPath, "Revit26_Plugin_Revised.SheetAutoRearrange.V032.Commands.SheetAutoRearrangeCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SheetAutoRearrange_V026_16.png"),
                ToolTip = ToolCatalog.SheetAutoRearrangeV032.Tip("V031 plus a Titles tab: pack views with their titles, one title position under every view, title lines as wide as their views, and titles lined up per row.")
            };
            var rearrangePulldownData = RibbonLayoutHelper.CreatePulldownButtonData("Pulldown_SheetAutoRearrange", "Rearrange", rearrangeV032);

            // Sheet View Arrange: separate tool (not a Rearrange version) — keeps the views'
            // sizes, orders them by detail number and lays them out as a reading table.
            var viewArrangeV001 = new PushButtonData("Btn_SheetViewArrange.V001", "Arrange Views", assemblyPath, "Revit26_Plugin_Revised.SheetViewArrange.V001.Commands.SheetViewArrangeCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SheetViewArrange_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.SheetViewArrange_32.png"),
                ToolTip = ToolCatalog.SheetViewArrange.Tip(
                    "Orders the views already on the active sheet by detail number and lays them out like a reading table: " +
                    "left to right, rows top to bottom, evenly spread and bottom-aligned so titles line up.")
            };

            // Scope Box From Detail Lines (plugin 8.6.0): sets out a scope box from the detail line
            // already drawn for it. Lives in the slide-out beside the other after-the-fact tools.
            var scopeBoxFromLinesV001 = new PushButtonData("Btn_ScopeBoxFromDetailLines_V001", "Scope Box From Lines", assemblyPath, "Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Commands.ScopeBoxFromDetailLinesCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.ScopeBoxFromDetailLines_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.ScopeBoxFromDetailLines_32.png"),
                ToolTip = ToolCatalog.ScopeBoxFromDetailLines.Tip(
                    "Pick the detail line that sets out a plan area and get a scope box on it: centred on the line, turned to its angle, named from a pattern. "
                    + "A closed loop of lines gives one box covering the loop. "
                    + "Revit's API cannot create or resize a scope box, so the new box is a copy of a template box in the model and carries its width and height — "
                    + "the Fit column says whether that covers what you picked. "
                    + "Crop mode instead crops the active view to the loop exactly, at any size or shape. "
                    + "Nothing is created until Create; one Undo step per box.")
            };

            // Slide-out (plugin 6.13.0): Rearrange and Arrange Views come after creating and placing views.
            var sheetCreateItems = RibbonLayoutHelper.AddStackedButtonsWithSlideOut(createPanel,
                new List<RibbonItemData> { scopeBoxPulldownData, sheetPlacerPulldownData, autoSectionPlacerPulldownData, sectionsToSheetV001, sheetViewsCombineV001 },
                new List<RibbonItemData> { rearrangePulldownData, viewArrangeV001, scopeBoxFromLinesV001 });
            RibbonLayoutHelper.WirePulldownButton(sheetCreateItems, "Pulldown_PlanFromScopeBox", scopeBoxV006, scopeBoxV005);
            RibbonLayoutHelper.WirePulldownButton(sheetCreateItems, "Pulldown_SmartViewToSheetPlacer", sheetPlacerV224, sheetPlacerV223);
            RibbonLayoutHelper.WirePulldownButton(sheetCreateItems, "Pulldown_AutomatedSectionPlacer", autoSectionPlacerV003, autoSectionPlacerV002);
            RibbonLayoutHelper.WirePulldownButton(sheetCreateItems, "Pulldown_SheetAutoRearrange", rearrangeV032, rearrangeV031, rearrangeV030, rearrangeV029, rearrangeV028);

            // Sheet Edit panel (plugin 6.22.0): tools that change what is already on a sheet.
            // A lone item is added as a full-size button with its 32 px icon.
            RibbonPanel editPanel = app.CreateRibbonPanel(tabName, "Sheet Edit");
            // One call each, on purpose. AddStackedButtons given both at once would stack them as
            // two small buttons: that would shrink Text Replace, a full-size button since 6.22.0,
            // and neither would ever show its 32 px icon. A lone item is added as a full-size button.
            RibbonLayoutHelper.AddStackedButtons(editPanel, new List<RibbonItemData> { sheetTextReplaceV001 });
            RibbonLayoutHelper.AddStackedButtons(editPanel, new List<RibbonItemData> { alignDistributeV001 });

        }

        /// <summary>Creates the Waterproofing panel on <paramref name="tabName"/>.</summary>
        public static void BuildWaterproofingPanel(UIControlledApplication app, string tabName, string assemblyPath)
        {
            var wetAreaWaterproofingV002 = new PushButtonData("Btn_WetAreaWaterproofing_V002", "Wet Area Waterproofing V002", assemblyPath, "Revit26_Plugin_Revised.WetAreaWaterproofing.V002.Commands.WetAreaWaterproofingCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.WetAreaWaterproofing_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.WetAreaWaterproofing_32.png"),
                ToolTip = ToolCatalog.WetAreaWaterproofingV002.Tip(
                    "Six steps with a Review table of every roof, plan and section before anything is created. Drafting-view search: type a view name, title on sheet, sheet number, sheet name or bubble number " +
                    "(A-501/3 = sheet A-501, bubble 3) in \"Points to\" and pick from the list, or open \"Assign drafting views…\" " +
                    "to assign every target from one searchable table. Each target can be a Ref. Section, Callout, Section or Ref. Callout.")
            };

            var wetAreaWaterproofingV003 = new PushButtonData("Btn_WetAreaWaterproofing_V003", "Wet Area Waterproofing V003", assemblyPath, "Revit26_Plugin_Revised.WetAreaWaterproofing.V003.Commands.WetAreaWaterproofingCommand")
            {
                Image = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.WetAreaWaterproofing_16.png"),
                LargeImage = ImageUtils.Load("Revit26_Plugin_Revised.Resources.Icons.SheetTools.WetAreaWaterproofing_32.png"),
                ToolTip = ToolCatalog.WetAreaWaterproofingV003.Tip(
                    "Four steps: Find rooms, Roof, Mapping, Review & run. In Mapping you choose which categories to load (Doors, Walls, " +
                    "Plumbing Fixtures, Pipe Accessories or any other you search for) from the host and the links you tick, then map " +
                    "category → type → where to cut → Section, Callout, Ref. Section or Ref. Callout, and the view it points to. " +
                    "Your choices are remembered.")
            };

            // Waterproofing panel (plugin 7.11.0): Wet Area Waterproofing, as a full-size button.
            // Plugin 7.30.0: a large pulldown holding V002 (highest version first, its icon on the button) and V001.
            // Plugin 8.0.0: the pulldown holds V003 and V002 (highest first); V001 is off the ribbon (its code is kept).
            RibbonPanel waterproofingPanel = app.CreateRibbonPanel(tabName, "Waterproofing");
            PulldownButtonData wetAreaPulldown = RibbonLayoutHelper.CreatePulldownButtonData("Pulldown_WetAreaWaterproofing", "Wet Area\nWaterproofing", wetAreaWaterproofingV003);
            wetAreaPulldown.LargeImage = wetAreaWaterproofingV003.LargeImage;
            var wetAreaItem = waterproofingPanel.AddItem(wetAreaPulldown);
            RibbonLayoutHelper.WirePulldownButton(new List<RibbonItem> { wetAreaItem }, "Pulldown_WetAreaWaterproofing",
                wetAreaWaterproofingV003, wetAreaWaterproofingV002);
        }
    }
}
