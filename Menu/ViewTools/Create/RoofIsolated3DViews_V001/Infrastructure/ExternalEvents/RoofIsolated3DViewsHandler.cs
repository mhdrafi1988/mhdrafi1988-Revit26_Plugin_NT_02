using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Models;
using Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Services;
using Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Infrastructure.Revit;
using Revit26_Plugin_Revised.Shared.Services;
using Revit26_Plugin_Revised.Utilities;

namespace Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Infrastructure.ExternalEvents
{
    /// <summary>
    /// Runs on Revit's API thread. Creates one 3D view per roof inside a TransactionGroup
    /// with individual Transactions per roof so a failure on one doesn't roll back the rest.
    /// </summary>
    public sealed class RoofIsolated3DViewsHandler : IExternalEventHandler
    {
        private const double MmPerFoot = 304.8;

        /// <summary>Set by the event manager just before Event.Raise().</summary>
        public static CreateViewRequest? PendingRequest { get; set; }

        /// <summary>Raised after the handler completes; the ViewModel subscribes.</summary>
        public Action<CreateViewResult>? OnCompleted { get; set; }

        /// <summary>Raised per roof for progress; the ViewModel subscribes.</summary>
        public Action<int, int, string>? OnProgress { get; set; }

        public string GetName() => "RoofIsolated3DViewsHandler";

        public void Execute(UIApplication app) =>
            ToolGuard.RunHandler(GetType(), app, ExecuteCore);

        private void ExecuteCore(UIApplication app)
        {
            CreateViewRequest? request = PendingRequest;
            PendingRequest = null;
            if (request == null) return;

            var result = new CreateViewResult();
            var sw = Stopwatch.StartNew();
            using ToolCancellation cancel = ToolCancellation.BeginFor(ToolCatalog.RoofIsolated3DViews, app);

            try
            {
                Document doc = app.ActiveUIDocument?.Document
                    ?? throw new InvalidOperationException("No active document.");

                if (doc.IsReadOnly) throw new InvalidOperationException("The document is read-only.");
                if (doc.IsFamilyDocument) throw new InvalidOperationException("This tool works in projects, not families.");

                RunCreate(doc, app.ActiveUIDocument, request, result);
            }
            catch (OperationCanceledException)
            {
                OnProgress?.Invoke(0, 0, "Cancelled by user.");
                throw;
            }
            catch (Exception ex)
            {
                Logger.Error("RoofIsolated3DViewsHandler", ex);
                TaskDialog.Show(ToolCatalog.RoofIsolated3DViews.Name,
                    $"The operation failed.\n\n{ex.Message}");
            }
            finally
            {
                sw.Stop();
                result.Duration = sw.Elapsed;
                OnCompleted?.Invoke(result);
            }
        }

        private void RunCreate(Document doc, UIDocument uidoc, CreateViewRequest request, CreateViewResult result)
        {
            double marginFeet = request.MarginMm / MmPerFoot;
            var existingNames = RoofBoundsReader.ExistingViewNames(doc);
            int total = request.Roofs.Count;

            using var txGroup = new TransactionGroup(doc, "Roof Isolated 3D Views");
            txGroup.Start();

            for (int i = 0; i < total; i++)
            {
                ToolCancellation.CheckCurrent();
                RoofRow roof = request.Roofs[i];
                var outcome = new RoofOutcome { ElementId = roof.ElementId };
                result.Outcomes.Add(outcome);

                OnProgress?.Invoke(i + 1, total, $"Creating view for roof {roof.ElementId}...");

                try
                {
                    CreateOneView(doc, uidoc, request, roof, marginFeet, existingNames, outcome);
                    if (outcome.Success)
                    {
                        result.Created++;
                        result.LastViewId = outcome.ViewId;
                        existingNames.Add(outcome.ViewName);
                    }
                    else
                    {
                        result.Skipped++;
                    }
                }
                catch (Exception ex)
                {
                    outcome.Success = false;
                    outcome.Error = ex.Message;
                    result.Failed++;
                }
            }

            txGroup.Assimilate();

            if (request.OpenLastView && result.LastViewId >= 0)
            {
                try
                {
                    View3D? lastView = doc.GetElement(new ElementId(result.LastViewId)) as View3D;
                    if (lastView != null)
                    {
                        uidoc.ActiveView = lastView;
                        UIView? uiView = uidoc.GetOpenUIViews().FirstOrDefault(v => v.ViewId == lastView.Id);
                        uiView?.ZoomToFit();
                    }
                }
                catch { }
            }
        }

        private static void CreateOneView(
            Document doc,
            UIDocument uidoc,
            CreateViewRequest request,
            RoofRow roof,
            double marginFeet,
            HashSet<string> existingNames,
            RoofOutcome outcome)
        {
            Element el = doc.GetElement(new ElementId(roof.ElementId));
            if (el is not RoofBase roofEl)
            {
                outcome.Error = "Element no longer exists or is not a roof.";
                return;
            }

            BoundingBoxXYZ? bb = roofEl.get_BoundingBox(null);
            if (bb == null)
            {
                outcome.Error = "Roof has no geometry (bounding box is null).";
                return;
            }

            // Determine section box alignment.
            Transform boxTransform = Transform.Identity;
            XYZ bbMin, bbMax;

            if (request.AlignToLongestEdge)
            {
                var pts = RoofBoundsReader.GetSketchPoints(doc, roof.ElementId);
                RoofEdgeAnalyzer.EdgeResult? edge = RoofEdgeAnalyzer.Analyze(pts);

                if (edge != null)
                {
                    double cos = edge.Direction.X;
                    double sin = edge.Direction.Y;

                    boxTransform.BasisX = new XYZ(cos, sin, 0);
                    boxTransform.BasisY = new XYZ(-sin, cos, 0);
                    boxTransform.BasisZ = XYZ.BasisZ;

                    // Compute bounding box in the rotated frame.
                    ComputeRotatedBounds(roofEl, boxTransform, out bbMin, out bbMax);
                }
                else
                {
                    bbMin = bb.Min;
                    bbMax = bb.Max;
                }
            }
            else
            {
                bbMin = bb.Min;
                bbMax = bb.Max;
            }

            // Apply margin.
            XYZ min = new XYZ(bbMin.X - marginFeet, bbMin.Y - marginFeet, bbMin.Z - marginFeet);
            XYZ max = new XYZ(bbMax.X + marginFeet, bbMax.Y + marginFeet, bbMax.Z + marginFeet);
            XYZ center = (bb.Min + bb.Max) / 2;
            boxTransform.Origin = center;

            // Recompute min/max relative to origin.
            XYZ relMin = new XYZ(min.X - center.X, min.Y - center.Y, min.Z - center.Z);
            XYZ relMax = new XYZ(max.X - center.X, max.Y - center.Y, max.Z - center.Z);

            if (request.AlignToLongestEdge)
            {
                // Transform min/max into the rotated frame relative to origin.
                ComputeRotatedBoundsFromBox(bb.Min, bb.Max, center, boxTransform, marginFeet, out relMin, out relMax);
            }

            using var tx = new Transaction(doc, $"Create 3D View - {roof.ElementId}");
            tx.Start();

            ElementId typeId = ResolveViewType(doc, request.ViewTypeId);
            View3D view = View3D.CreateIsometric(doc, typeId);

            // Name.
            string name = ViewNameBuilder.Build(
                request.NamePattern,
                roof.RoofTypeName,
                roof.RoofFamilyName,
                roof.LevelName,
                roof.ElementId,
                roof.Index,
                DateTime.Now);
            view.Name = ViewNameBuilder.MakeUnique(name, existingNames);

            // Template, or detail level and visual style.
            ApplyLook(doc, view, request);

            // Section box.
            view.IsSectionBoxActive = true;
            view.SetSectionBox(new BoundingBoxXYZ
            {
                Transform = boxTransform,
                Min = relMin,
                Max = relMax,
            });

            tx.Commit();

            outcome.Success = true;
            outcome.ViewName = view.Name;
            outcome.ViewId = view.Id.Value;
        }

        private static void ComputeRotatedBounds(
            Element el, Transform rotatedFrame, out XYZ min, out XYZ max)
        {
            // Get all geometry points and project into the rotated frame.
            Options opts = new() { ComputeReferences = false, DetailLevel = ViewDetailLevel.Coarse };
            GeometryElement geom = el.get_Geometry(opts);

            double xMin = double.MaxValue, yMin = double.MaxValue, zMin = double.MaxValue;
            double xMax = double.MinValue, yMax = double.MinValue, zMax = double.MinValue;
            bool found = false;

            if (geom != null)
            {
                foreach (GeometryObject obj in geom)
                {
                    if (obj is Solid solid && solid.Volume > 0)
                    {
                        foreach (Edge edge in solid.Edges)
                        {
                            foreach (XYZ pt in edge.Tessellate())
                            {
                                ProjectPoint(pt, rotatedFrame, ref xMin, ref yMin, ref zMin, ref xMax, ref yMax, ref zMax);
                                found = true;
                            }
                        }
                    }
                }
            }

            if (!found)
            {
                BoundingBoxXYZ? bb = el.get_BoundingBox(null);
                if (bb != null)
                {
                    for (int ix = 0; ix <= 1; ix++)
                    for (int iy = 0; iy <= 1; iy++)
                    for (int iz = 0; iz <= 1; iz++)
                    {
                        XYZ corner = new XYZ(
                            ix == 0 ? bb.Min.X : bb.Max.X,
                            iy == 0 ? bb.Min.Y : bb.Max.Y,
                            iz == 0 ? bb.Min.Z : bb.Max.Z);
                        ProjectPoint(corner, rotatedFrame, ref xMin, ref yMin, ref zMin, ref xMax, ref yMax, ref zMax);
                        found = true;
                    }
                }
            }

            min = found ? new XYZ(xMin, yMin, zMin) : XYZ.Zero;
            max = found ? new XYZ(xMax, yMax, zMax) : XYZ.Zero;
        }

        private static void ComputeRotatedBoundsFromBox(
            XYZ bbMin, XYZ bbMax, XYZ origin, Transform frame, double margin,
            out XYZ relMin, out XYZ relMax)
        {
            double xMin = double.MaxValue, yMin = double.MaxValue, zMin = double.MaxValue;
            double xMax = double.MinValue, yMax = double.MinValue, zMax = double.MinValue;

            for (int ix = 0; ix <= 1; ix++)
            for (int iy = 0; iy <= 1; iy++)
            for (int iz = 0; iz <= 1; iz++)
            {
                XYZ corner = new XYZ(
                    ix == 0 ? bbMin.X : bbMax.X,
                    iy == 0 ? bbMin.Y : bbMax.Y,
                    iz == 0 ? bbMin.Z : bbMax.Z) - origin;

                double lx = frame.BasisX.DotProduct(corner);
                double ly = frame.BasisY.DotProduct(corner);
                double lz = frame.BasisZ.DotProduct(corner);

                if (lx < xMin) xMin = lx; if (lx > xMax) xMax = lx;
                if (ly < yMin) yMin = ly; if (ly > yMax) yMax = ly;
                if (lz < zMin) zMin = lz; if (lz > zMax) zMax = lz;
            }

            relMin = new XYZ(xMin - margin, yMin - margin, zMin - margin);
            relMax = new XYZ(xMax + margin, yMax + margin, zMax + margin);
        }

        private static void ProjectPoint(XYZ pt, Transform frame,
            ref double xMin, ref double yMin, ref double zMin,
            ref double xMax, ref double yMax, ref double zMax)
        {
            double lx = frame.BasisX.DotProduct(pt);
            double ly = frame.BasisY.DotProduct(pt);
            double lz = pt.Z;
            if (lx < xMin) xMin = lx; if (lx > xMax) xMax = lx;
            if (ly < yMin) yMin = ly; if (ly > yMax) yMax = ly;
            if (lz < zMin) zMin = lz; if (lz > zMax) zMax = lz;
        }

        private static ElementId ResolveViewType(Document doc, long id)
        {
            if (id >= 0 && doc.GetElement(new ElementId(id)) is ViewFamilyType t && t.ViewFamily == ViewFamily.ThreeDimensional)
                return t.Id;
            ViewFamilyType? first = new FilteredElementCollector(doc).OfClass(typeof(ViewFamilyType)).Cast<ViewFamilyType>()
                .FirstOrDefault(v => v.ViewFamily == ViewFamily.ThreeDimensional);
            return first?.Id ?? throw new InvalidOperationException("The model has no 3D view type.");
        }

        private static void ApplyLook(Document doc, View3D view, CreateViewRequest request)
        {
            if (request.TemplateId >= 0)
            {
                if (doc.GetElement(new ElementId(request.TemplateId)) is View3D template && template.IsTemplate)
                {
                    view.ViewTemplateId = template.Id;
                    return;
                }
            }

            try
            {
                view.DetailLevel = request.DetailLevel switch
                {
                    0 => ViewDetailLevel.Coarse,
                    1 => ViewDetailLevel.Medium,
                    _ => ViewDetailLevel.Fine,
                };
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException) { }

            try
            {
                view.DisplayStyle = request.VisualStyle switch
                {
                    1 => DisplayStyle.HLR,
                    2 => DisplayStyle.FlatColors,
                    3 => DisplayStyle.Realistic,
                    _ => DisplayStyle.Shading,
                };
            }
            catch (Autodesk.Revit.Exceptions.ApplicationException) { }
        }
    }
}
