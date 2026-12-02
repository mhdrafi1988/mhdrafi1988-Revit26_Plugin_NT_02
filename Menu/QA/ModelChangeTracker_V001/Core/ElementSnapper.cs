using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Autodesk.Revit.DB;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.Core
{
    /// <summary>
    /// Captures a full snapshot record for one Revit element.
    /// </summary>
    public static class ElementSnapper
    {
        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            WriteIndented = false
        };

        /// <summary>
        /// Reads all relevant data from <paramref name="element"/> and returns a
        /// <see cref="SnapshotRecord"/>, or null if the element is excluded.
        /// </summary>
        public static SnapshotRecord Snap(Element element, IReadOnlySet<string> ignoreParams)
        {
            if (element == null)
                return null;

            ElementClass cls = ElementClassifier.Classify(element);
            if (cls == ElementClass.Excluded)
                return null;

            string hash = HashComputer.ComputeHash(element, ignoreParams);
            string dataJson = BuildDataJson(element, ignoreParams);

            string category = element.Category?.Name ?? "(none)";
            string typeName = GetTypeName(element);
            int typeId = (int)element.GetTypeId().Value;
            int? viewId = element.OwnerViewId != ElementId.InvalidElementId
                ? (int?)element.OwnerViewId.Value
                : null;

            return new SnapshotRecord(
                uniqueId: element.UniqueId,
                elementId: (int)element.Id.Value,
                category: category,
                elementClass: ElementClassifier.ClassLabel(cls),
                typeName: typeName,
                typeId: typeId,
                viewId: viewId,
                sheetNumber: null,
                viewName: GetViewName(element),
                hash: hash,
                dataJson: dataJson);
        }

        private static string BuildDataJson(Element element, IReadOnlySet<string> ignoreParams)
        {
            var data = new Dictionary<string, object>();

            data["_location"] = SerializeLocation(element);
            data["_typeName"] = GetTypeName(element);
            data["_typeId"] = (int)element.GetTypeId().Value;

            BoundingBoxXYZ bb = element.get_BoundingBox(null);
            if (bb != null)
            {
                data["_bbMin"] = FormatXyz(bb.Min);
                data["_bbMax"] = FormatXyz(bb.Max);
            }

            try
            {
                var (volume, faceCount, solidCount) = HashComputer.GetGeometrySummary(element);
                if (solidCount > 0)
                {
                    data["_volume"] = volume.ToString("F6", CultureInfo.InvariantCulture);
                    data["_faceCount"] = faceCount;
                    data["_solidCount"] = solidCount;
                }
            }
            catch { /* geometry not available for this element */ }

            foreach (Parameter param in element.Parameters)
            {
                if (param.Definition == null)
                    continue;

                string name = param.Definition.Name;
                if (string.IsNullOrEmpty(name))
                    continue;

                if (ignoreParams != null && ignoreParams.Contains(name))
                    continue;

                if (param.StorageType == StorageType.None)
                    continue;

                string value = HashComputer.ReadParamValue(param);
                data[name] = value;
            }

            AddAnnotationData(data, element);
            AddSheetData(data, element);

            return JsonSerializer.Serialize(data, JsonOpts);
        }

        private static void AddAnnotationData(Dictionary<string, object> data, Element element)
        {
            if (element is IndependentTag tag)
            {
                data["_tagHeadPosition"] = FormatXyz(tag.TagHeadPosition);
                data["_tagRotation"] = tag.RotationAngle.ToString("F3", CultureInfo.InvariantCulture);
            }
            else if (element is TextNote tn)
            {
                data["_textCoord"] = FormatXyz(tn.Coord);
                data["_textWidth"] = tn.Width.ToString("F3", CultureInfo.InvariantCulture);
            }
            else if (element is Dimension dim)
            {
                if (dim.Origin != null)
                    data["_dimOrigin"] = FormatXyz(dim.Origin);

                try
                {
                    XYZ textPos = dim.TextPosition;
                    if (textPos != null)
                        data["_dimTextPosition"] = FormatXyz(textPos);
                }
                catch { /* TextPosition can throw on certain dimension types */ }

                DimensionSegmentArray segments = dim.Segments;
                if (segments != null && segments.Size > 0)
                {
                    var segValues = new List<string>();
                    foreach (DimensionSegment seg in segments)
                    {
                        double? val = seg.Value;
                        segValues.Add(val.HasValue
                            ? val.Value.ToString("F3", CultureInfo.InvariantCulture)
                            : "null");
                    }
                    data["_dimSegments"] = segValues;
                }
                else if (dim.Value.HasValue)
                {
                    data["_dimValue"] = dim.Value.Value.ToString("F3", CultureInfo.InvariantCulture);
                }
            }
        }

        private static void AddSheetData(Dictionary<string, object> data, Element element)
        {
            if (element is ViewSheet sheet)
            {
                data["_sheetNumber"] = sheet.SheetNumber;
                data["_sheetName"] = sheet.Name;

                var revIds = sheet.GetAllRevisionIds();
                if (revIds != null && revIds.Count > 0)
                {
                    var list = new List<long>();
                    foreach (ElementId id in revIds)
                        list.Add(id.Value);
                    data["_revisionIds"] = list;
                }
            }
            else if (element is RevisionCloud cloud)
            {
                data["_cloudRevisionId"] = cloud.RevisionId.Value;
            }
        }

        private static string SerializeLocation(Element element)
        {
            Location loc = element.Location;
            if (loc is LocationPoint lp)
                return "Point:" + FormatXyz(lp.Point);
            if (loc is LocationCurve lc)
            {
                Curve c = lc.Curve;
                return "Curve:" + FormatXyz(c.GetEndPoint(0)) + "→" + FormatXyz(c.GetEndPoint(1));
            }
            return "None";
        }

        private static string FormatXyz(XYZ pt)
        {
            if (pt == null) return "null";
            return string.Format(CultureInfo.InvariantCulture, "({0:F3},{1:F3},{2:F3})", pt.X, pt.Y, pt.Z);
        }

        private static string GetTypeName(Element element)
        {
            ElementId typeId = element.GetTypeId();
            if (typeId == ElementId.InvalidElementId)
                return string.Empty;

            Element typeElem = element.Document.GetElement(typeId);
            return typeElem?.Name ?? string.Empty;
        }

        private static string GetViewName(Element element)
        {
            if (element.OwnerViewId == ElementId.InvalidElementId)
                return null;

            Element view = element.Document.GetElement(element.OwnerViewId);
            return view?.Name;
        }
    }
}
