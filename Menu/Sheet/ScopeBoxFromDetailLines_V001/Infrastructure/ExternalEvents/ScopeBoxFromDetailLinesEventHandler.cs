using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Infrastructure.Revit;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Infrastructure.SelectionFilters;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.UI.ViewModels;
using Revit26_Plugin_Revised.Shared.Models;
using Revit26_Plugin_Revised.Shared.Services;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Infrastructure.ExternalEvents
{
    /// <summary>
    /// The one handler for every Revit-side action this window needs: reading the model's scope
    /// boxes, picking detail lines, and creating. Per the suite convention a tool has one
    /// handler/event pair and switches on the pending request.
    /// </summary>
    public class ScopeBoxFromDetailLinesEventHandler : IExternalEventHandler
    {
        private readonly ViewModel_ScopeBoxFromDetailLines _vm;

        /// <summary>Which action to run on the next raise; set by the ViewModel before raising.</summary>
        public ScopeBoxRequest PendingRequest { get; set; } = ScopeBoxRequest.None;

        /// <summary>Creates the handler for <paramref name="vm"/>.</summary>
        public ScopeBoxFromDetailLinesEventHandler(ViewModel_ScopeBoxFromDetailLines vm) => _vm = vm;

        /// <inheritdoc/>
        public void Execute(UIApplication app) => ToolGuard.RunHandler(GetType(), app, ExecuteCore);

        /// <inheritdoc/>
        public string GetName() => "Scope Box From Detail Lines";

        private void ExecuteCore(UIApplication app)
        {
            UIDocument uiDoc = app?.ActiveUIDocument;
            Document doc = uiDoc?.Document;

            try
            {
                if (doc == null)
                {
                    _vm.Log(LogLevel.Error, "No active document — request abandoned.");
                    return;
                }

                using ToolCancellation cancel = PendingRequest == ScopeBoxRequest.Create
                    ? ToolCancellation.BeginFor(ToolCatalog.ScopeBoxFromDetailLines, app)
                    : null;

                switch (PendingRequest)
                {
                    case ScopeBoxRequest.RefreshTemplates:
                        RunRefreshTemplates(doc);
                        break;
                    case ScopeBoxRequest.PickLines:
                        RunPickLines(uiDoc, doc);
                        break;
                    case ScopeBoxRequest.Create:
                        RunCreate(doc, cancel);
                        break;
                    case ScopeBoxRequest.LaunchRevitScopeBox:
                        RunLaunchRevitScopeBox(app);
                        break;
                }
            }
            catch (OperationCanceledException)
            {
                // Each row commits on its own, so what was created before the cancel stands; the
                // row in flight rolled back with its transaction as the exception unwound.
                _vm.Log(LogLevel.Warning, "Cancelled by user.");
                throw;   // ToolGuard treats this as a cancel: no error dialog, no error log
            }
            catch (Exception ex)
            {
                _vm.Log(LogLevel.Error, $"Unhandled error: {ex.Message}");
            }
            finally
            {
                PendingRequest = ScopeBoxRequest.None;
                _vm.IsBusy = false;
            }
        }

        // ── Templates ────────────────────────────────────────────────────────

        private void RunRefreshTemplates(Document doc)
        {
            List<ScopeBoxTemplate> templates = TemplateScanner.Scan(doc, out List<string> warnings);
            foreach (string warning in warnings)
                _vm.Log(LogLevel.Warning, warning);

            _vm.SetTemplates(templates, TemplateScanner.ExistingNames(doc));

            if (templates.Count == 0)
                _vm.Log(LogLevel.Warning,
                    "No scope box in this model. The Revit API cannot create or size one, so this tool " +
                    "copies an existing box: draw one at the size you need (View ▸ Scope Box), then Refresh.");
            else
                _vm.Log(LogLevel.Info, $"Found {templates.Count} scope box(es) to copy from.");
        }

        // ── Picking ──────────────────────────────────────────────────────────

        private void RunPickLines(UIDocument uiDoc, Document doc)
        {
            if (!(doc.ActiveView is ViewPlan plan))
            {
                _vm.Log(LogLevel.Error,
                    $"The active view \"{doc.ActiveView?.Name}\" is not a plan view. Detail lines are " +
                    "view-specific, and only in a plan do their X and Y match the model's, so pick them there.");
                return;
            }

            IList<Reference> picked;
            try
            {
                picked = uiDoc.Selection.PickObjects(
                    ObjectType.Element,
                    new DetailCurveSelectionFilter(),
                    "Select the detail line(s) setting out the area, then click Finish");
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                _vm.Log(LogLevel.Info, "Selection cancelled.");
                return;
            }

            List<CurveSegment> segments = CurveCollector.Collect(doc, picked, out List<string> skipped);
            foreach (string reason in skipped)
                _vm.Log(LogLevel.Warning, reason);

            if (segments.Count == 0)
            {
                _vm.Log(LogLevel.Warning, "Nothing usable was picked.");
                _vm.SetPicked(new List<CurveSegment>(), plan.Name, plan.GenLevel?.Name ?? string.Empty);
                return;
            }

            _vm.Log(LogLevel.Success, $"Picked {segments.Count} detail line(s).");
            _vm.SetPicked(segments, plan.Name, plan.GenLevel?.Name ?? string.Empty);
        }

        // ── Creating ─────────────────────────────────────────────────────────

        private void RunCreate(Document doc, ToolCancellation cancel)
        {
            if (doc.IsReadOnly)
            {
                _vm.ApplyCreationResult(new CreationResult { Error = "The document is read-only." });
                return;
            }

            if (_vm.Mode == PlacementMode.CropActiveView)
            {
                RunCrop(doc);
                return;
            }

            List<PlannedScopeBox> rows = _vm.CheckedCreatableRows();
            var result = new CreationResult();

            foreach (PlannedScopeBox row in _vm.Rows)
                if (row.IsChecked && !row.CanCreate)
                    result.Skipped.Add($"{row.ProposedName}: {row.Blocker}");

            if (rows.Count == 0)
            {
                result.Error = "No row is ticked and ready to create.";
                _vm.ApplyCreationResult(result);
                return;
            }

            using var group = new TransactionGroup(doc, "Scope Box From Detail Lines");
            group.Start();

            int done = 0;
            foreach (PlannedScopeBox row in rows)
            {
                cancel?.Check();
                cancel?.Report(done, rows.Count, $"Placing {row.ProposedName}…");

                using var transaction = new Transaction(doc, $"Place Scope Box {row.ProposedName}");
                transaction.Start();

                ElementId created = ScopeBoxPlacer.Place(doc, row, out string error, out string note);

                if (created == ElementId.InvalidElementId || !string.IsNullOrEmpty(error))
                {
                    transaction.RollBack();
                    result.Failed.Add($"{row.ProposedName}: {error}");
                    _vm.Log(LogLevel.Error, $"{row.ProposedName}: {error}");
                }
                else
                {
                    transaction.Commit();
                    result.Created.Add(row.ProposedName);
                    result.CreatedIds.Add(created.Value);
                    _vm.Log(LogLevel.Success,
                        $"{row.ProposedName}: placed at {row.AngleDegrees:F1}° from {row.Template.Name} " +
                        $"({row.Fit?.Display}).");

                    if (!string.IsNullOrEmpty(note))
                        _vm.Log(LogLevel.Info, $"{row.ProposedName}: {note}");
                }

                done++;
            }

            group.Assimilate();
            _vm.ApplyCreationResult(result);
        }

        private void RunCrop(Document doc)
        {
            var result = new CreationResult();

            if (_vm.OrderedLoop == null || _vm.OrderedLoop.Count < 3)
            {
                result.Error = "Crop mode needs a closed loop of detail lines. Pick the loop first.";
                _vm.ApplyCreationResult(result);
                return;
            }

            using var transaction = new Transaction(doc, "Crop View To Detail Line Loop");
            transaction.Start();

            if (ViewCropApplier.Apply(doc.ActiveView, _vm.OrderedLoop, out string error))
            {
                transaction.Commit();
                result.Created.Add($"Crop of \"{doc.ActiveView.Name}\"");
                _vm.Log(LogLevel.Success, $"Cropped \"{doc.ActiveView.Name}\" to the picked loop.");
            }
            else
            {
                transaction.RollBack();
                result.Failed.Add(error);
                _vm.Log(LogLevel.Error, error);
            }

            _vm.ApplyCreationResult(result);
        }

        // ── Revit's own command ──────────────────────────────────────────────

        private void RunLaunchRevitScopeBox(UIApplication app)
        {
            try
            {
                RevitCommandId id = RevitCommandId.LookupPostableCommandId(PostableCommand.ScopeBox);
                if (id == null)
                {
                    _vm.Log(LogLevel.Warning, "Revit's Scope Box command is not available here.");
                    return;
                }

                app.PostCommand(id);
                _vm.Log(LogLevel.Info,
                    "Revit's Scope Box command is queued: draw the box at the size you need, then press Refresh.");
            }
            catch (Exception ex)
            {
                _vm.Log(LogLevel.Warning, $"Revit's Scope Box command could not be started: {ex.Message}");
            }
        }
    }
}
