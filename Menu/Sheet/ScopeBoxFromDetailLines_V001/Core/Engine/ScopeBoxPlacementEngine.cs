using System;
using System.Collections.Generic;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Geometry;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Services;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Engine
{
    /// <summary>
    /// Works out what would be created, without touching the model. Everything the user sees in the
    /// grid before pressing Create comes from here, so the whole decision is testable without Revit.
    /// </summary>
    public static class ScopeBoxPlacementEngine
    {
        /// <summary>
        /// Plans one scope box per picked line, or one for a closed loop, against
        /// <paramref name="template"/>. A null template still produces rows, each blocked with the
        /// reason, so the user can see the targets before choosing a template.
        /// </summary>
        public static PlanResult Plan(IReadOnlyList<CurveSegment> picked, ScopeBoxTemplate template,
            PlanOptions options)
        {
            var result = new PlanResult();
            if (options == null) options = new PlanOptions();

            if (picked == null || picked.Count == 0)
            {
                result.Error = "No detail lines picked.";
                return result;
            }

            var targets = new List<Tuple<TargetKind, TargetFrame, long[]>>();

            bool tryLoop = !options.OneBoxPerLine && picked.Count >= 3;
            if (tryLoop)
            {
                if (LoopAssembler.TryOrderClosed(picked, options.LoopToleranceFeet,
                        out List<CurveSegment> ordered, out string loopError))
                {
                    result.OrderedLoop = ordered;
                    TargetFrame frame = LoopTarget.FromOrderedLoop(ordered);
                    var ids = new long[ordered.Count];
                    for (int i = 0; i < ordered.Count; i++) ids[i] = ordered[i].ElementId;

                    targets.Add(Tuple.Create(TargetKind.Loop, frame, ids));
                    result.Messages.Add(
                        $"Read {ordered.Count} lines as one closed loop: " +
                        $"{Units.ToMm(frame.ExtentAlong):F0} × {Units.ToMm(frame.ExtentAcross):F0} mm " +
                        $"at {frame.AngleRadians * 180.0 / Math.PI:F1}°.");
                }
                else
                {
                    result.Messages.Add($"{loopError} Planning one box per line instead.");
                }
            }

            if (targets.Count == 0)
            {
                foreach (CurveSegment seg in picked)
                    targets.Add(Tuple.Create(TargetKind.Line, LineTarget.FromLine(seg),
                        new[] { seg.ElementId }));

                if (!tryLoop && picked.Count > 1)
                    result.Messages.Add($"Planning one box per line for {picked.Count} lines.");
            }

            var taken = new List<string>(options.ExistingNames ?? new List<string>());
            int sequence = options.SequenceStart;
            int index = 1;

            foreach (Tuple<TargetKind, TargetFrame, long[]> entry in targets)
            {
                TargetKind kind = entry.Item1;
                TargetFrame frame = entry.Item2;

                var row = new PlannedScopeBox
                {
                    Index = index++,
                    Kind = kind,
                    SourceElementIds = entry.Item3,
                    Target = frame,
                    Template = template
                };

                if (frame == null || frame.ExtentAlong <= options.LoopToleranceFeet)
                {
                    row.Blocker = "The line is shorter than the loop tolerance.";
                    row.IsChecked = false;
                }
                else if (template == null)
                {
                    row.Blocker = "No template scope box chosen.";
                    row.IsChecked = false;
                }
                else
                {
                    row.RotationRadians = RotationNormalizer.RotationFor(frame, template);
                    row.Fit = TemplateFit.Evaluate(frame, template);

                    if (!row.Fit.Fits && !options.AllowUndersize)
                    {
                        row.Blocker = $"{row.Fit.Display} — tick \"Place anyway\" to place it regardless.";
                        row.IsChecked = false;
                    }
                }

                row.ProposedName = NameResolver.Resolve(options.NamePattern, sequence++,
                    options.SequencePadding, options.LevelName, options.ViewName, taken);
                taken.Add(row.ProposedName);

                result.Rows.Add(row);
            }

            return result;
        }
    }
}
