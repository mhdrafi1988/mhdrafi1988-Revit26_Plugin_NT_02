using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Infrastructure.Revit
{
    /// <summary>
    /// Places one scope box by copying the template and moving it onto the target. The Revit 2026
    /// API has no scope box creation and no way to set X/Y extents, so a copy is the only way to get
    /// one: the copy carries the template's size, which is why the plan reports fit.
    /// Call inside an open transaction — this type opens none, so the caller can roll back one row
    /// without losing the others.
    /// </summary>
    public static class ScopeBoxPlacer
    {
        // Below this the rotation is not worth a separate API call (about 0.006°).
        private const double AngleTolerance = 1e-4;

        /// <summary>
        /// Copies <paramref name="row"/>'s template onto its target and renames it. Returns the new
        /// element id, or <see cref="ElementId.InvalidElementId"/> with <paramref name="error"/> set.
        /// <paramref name="note"/> carries anything worth logging that is not a failure.
        /// </summary>
        public static ElementId Place(Document doc, PlannedScopeBox row, out string error, out string note)
        {
            error = string.Empty;
            note = string.Empty;

            if (doc == null || row == null || row.Template == null || row.Target == null)
            {
                error = "Nothing to place.";
                return ElementId.InvalidElementId;
            }

            var templateId = new ElementId(row.Template.ElementId);
            if (doc.GetElement(templateId) == null)
            {
                error = $"Template scope box (id {row.Template.ElementId}) is no longer in the model.";
                return ElementId.InvalidElementId;
            }

            // One call does the placing: copy with the translation that takes the template's centre
            // to the target's centre. Z is left alone — the box keeps the template's elevation.
            var translation = new XYZ(
                row.Target.Centre.X - row.Template.Centre.X,
                row.Target.Centre.Y - row.Template.Centre.Y,
                0.0);

            ICollection<ElementId> copies;
            try
            {
                copies = ElementTransformUtils.CopyElement(doc, templateId, translation);
            }
            catch (Exception ex)
            {
                error = $"Copying the template failed: {ex.Message}";
                return ElementId.InvalidElementId;
            }

            if (copies == null || copies.Count == 0)
            {
                error = "Copying the template returned no element.";
                return ElementId.InvalidElementId;
            }

            ElementId newId = copies.First();

            if (Math.Abs(row.RotationRadians) > AngleTolerance)
            {
                try
                {
                    Line axis = Line.CreateUnbound(
                        new XYZ(row.Target.Centre.X, row.Target.Centre.Y, 0.0), XYZ.BasisZ);
                    ElementTransformUtils.RotateElement(doc, newId, axis, row.RotationRadians);
                }
                catch (Exception ex)
                {
                    error = $"Placed, but rotating it by {row.RotationDegrees:F1}° failed: {ex.Message}";
                    return newId;
                }
            }

            Element created = doc.GetElement(newId);
            if (created != null && !string.IsNullOrWhiteSpace(row.ProposedName))
            {
                try
                {
                    created.Name = row.ProposedName;
                }
                catch (Exception ex)
                {
                    note = $"Placed as \"{created.Name}\" — the name \"{row.ProposedName}\" was refused ({ex.Message}).";
                }
            }

            if (created != null)
                note = string.Join(" ", new[] { note, DescribeHeightParameter(created) }
                    .Where(s => !string.IsNullOrEmpty(s)));

            return newId;
        }

        /// <summary>
        /// Reports whether the scope box's "Height" parameter (VOLUME_OF_INTEREST_HEIGHT) can be
        /// written. The parameter exists in the API, but whether Revit lets a scope box's vertical
        /// extent be set this way is not documented; logging it on the first run answers the
        /// question from a real model instead of a guess. Nothing is written here.
        /// </summary>
        private static string DescribeHeightParameter(Element scopeBox)
        {
            try
            {
                Parameter height = scopeBox.get_Parameter(BuiltInParameter.VOLUME_OF_INTEREST_HEIGHT);
                if (height == null) return "Height parameter: not present on this element.";

                return height.IsReadOnly
                    ? "Height parameter: present but read-only, so the vertical extent stays the template's."
                    : "Height parameter: writable — the vertical extent could be set by the tool (not done in V001).";
            }
            catch (Exception ex)
            {
                return $"Height parameter: could not be read ({ex.Message}).";
            }
        }
    }
}
