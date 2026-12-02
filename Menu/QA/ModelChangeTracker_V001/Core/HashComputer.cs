using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Autodesk.Revit.DB;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.Core
{
    /// <summary>
    /// Computes a SHA-256 hash of an element's key properties for fast mismatch detection.
    /// </summary>
    public static class HashComputer
    {
        private const string Fmt = "F3";

        /// <summary>
        /// Builds a canonical string from the element's geometry, type, and parameters,
        /// then returns its SHA-256 hash as a lowercase hex string.
        /// </summary>
        public static string ComputeHash(Element element, IReadOnlySet<string> ignoreParams)
        {
            var sb = new StringBuilder(1024);

            AppendLocation(sb, element);
            AppendBoundingBox(sb, element);
            AppendTypeId(sb, element);
            AppendGeometry(sb, element);
            AppendParameters(sb, element, ignoreParams);
            AppendAnnotationSpecific(sb, element);
            AppendSheetSpecific(sb, element);

            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        private static void AppendLocation(StringBuilder sb, Element element)
        {
            Location loc = element.Location;
            if (loc is LocationPoint lp)
            {
                AppendXyz(sb, "LP", lp.Point);
                sb.Append("Rot=").Append(lp.Rotation.ToString(Fmt, CultureInfo.InvariantCulture)).Append(';');
            }
            else if (loc is LocationCurve lc)
            {
                Curve c = lc.Curve;
                AppendXyz(sb, "LCS", c.GetEndPoint(0));
                AppendXyz(sb, "LCE", c.GetEndPoint(1));
            }
            else
            {
                sb.Append("NoLocation;");
            }
        }

        private static void AppendBoundingBox(StringBuilder sb, Element element)
        {
            BoundingBoxXYZ bb = element.get_BoundingBox(null);
            if (bb != null)
            {
                AppendXyz(sb, "BBMin", bb.Min);
                AppendXyz(sb, "BBMax", bb.Max);
            }
        }

        private static void AppendTypeId(StringBuilder sb, Element element)
        {
            sb.Append("TypeId=").Append(element.GetTypeId().Value).Append(';');
        }

        private static void AppendGeometry(StringBuilder sb, Element element)
        {
            try
            {
                var (volume, faceCount, solidCount) = GetGeometrySummary(element);
                if (solidCount > 0)
                {
                    sb.Append("GeoVol=").Append(volume.ToString("F6", CultureInfo.InvariantCulture)).Append(';');
                    sb.Append("GeoFaces=").Append(faceCount).Append(';');
                    sb.Append("GeoSolids=").Append(solidCount).Append(';');
                }
                else
                {
                    sb.Append("GeoNone;");
                }
            }
            catch
            {
                sb.Append("GeoErr;");
            }
        }

        /// <summary>
        /// Extracts a geometry summary (total volume, face count, solid count) from an element's solids.
        /// Returns zeroes when the element has no extractable geometry.
        /// </summary>
        public static (double Volume, int FaceCount, int SolidCount) GetGeometrySummary(Element element)
        {
            double totalVolume = 0;
            int totalFaces = 0;
            int solidCount = 0;

            var opts = new Options { ComputeReferences = false, DetailLevel = ViewDetailLevel.Coarse };
            GeometryElement geomElem = element.get_Geometry(opts);
            if (geomElem == null)
                return (0, 0, 0);

            foreach (GeometryObject geomObj in geomElem)
            {
                if (geomObj is Solid solid)
                {
                    AccumulateSolid(solid, ref totalVolume, ref totalFaces, ref solidCount);
                }
                else if (geomObj is GeometryInstance gi)
                {
                    GeometryElement instanceGeom = gi.GetInstanceGeometry();
                    if (instanceGeom == null) continue;
                    foreach (GeometryObject innerObj in instanceGeom)
                    {
                        if (innerObj is Solid innerSolid)
                            AccumulateSolid(innerSolid, ref totalVolume, ref totalFaces, ref solidCount);
                    }
                }
            }

            return (totalVolume, totalFaces, solidCount);
        }

        private static void AccumulateSolid(Solid solid, ref double totalVolume, ref int totalFaces, ref int solidCount)
        {
            if (solid == null || solid.Volume <= 0) return;
            solidCount++;
            totalVolume += solid.Volume;
            totalFaces += solid.Faces.Size;
        }

        private static void AppendParameters(StringBuilder sb, Element element, IReadOnlySet<string> ignoreParams)
        {
            var entries = new List<(string name, string value)>();

            foreach (Parameter param in element.Parameters)
            {
                if (param.IsReadOnly && param.Definition == null)
                    continue;

                string name = param.Definition?.Name;
                if (string.IsNullOrEmpty(name))
                    continue;

                if (ignoreParams != null && ignoreParams.Contains(name))
                    continue;

                if (param.StorageType == StorageType.None)
                    continue;

                string value = ReadParamValue(param);
                entries.Add((name, value));
            }

            entries.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.Ordinal));

            foreach (var (name, value) in entries)
                sb.Append(name).Append('=').Append(value).Append(';');
        }

        private static void AppendAnnotationSpecific(StringBuilder sb, Element element)
        {
            if (element is IndependentTag tag)
            {
                AppendXyz(sb, "TagHead", tag.TagHeadPosition);
                sb.Append("TagRot=").Append(tag.RotationAngle.ToString(Fmt, CultureInfo.InvariantCulture)).Append(';');
            }
            else if (element is TextNote tn)
            {
                AppendXyz(sb, "TxtCoord", tn.Coord);
                sb.Append("TxtW=").Append(tn.Width.ToString(Fmt, CultureInfo.InvariantCulture)).Append(';');
            }
            else if (element is Dimension dim)
            {
                if (dim.Origin != null)
                    AppendXyz(sb, "DimOrigin", dim.Origin);

                try
                {
                    XYZ textPos = dim.TextPosition;
                    if (textPos != null)
                        AppendXyz(sb, "DimTxtPos", textPos);
                }
                catch { /* TextPosition can throw on certain dimension types */ }

                DimensionSegmentArray segments = dim.Segments;
                if (segments != null && segments.Size > 0)
                {
                    int i = 0;
                    foreach (DimensionSegment seg in segments)
                    {
                        double? val = seg.Value;
                        if (val.HasValue)
                            sb.Append("Seg").Append(i).Append('=')
                              .Append(val.Value.ToString(Fmt, CultureInfo.InvariantCulture)).Append(';');
                        i++;
                    }
                }
                else if (dim.Value.HasValue)
                {
                    sb.Append("DimVal=").Append(dim.Value.Value.ToString(Fmt, CultureInfo.InvariantCulture)).Append(';');
                }
            }
        }

        private static void AppendSheetSpecific(StringBuilder sb, Element element)
        {
            if (element is ViewSheet sheet)
            {
                sb.Append("SheetNum=").Append(sheet.SheetNumber).Append(';');
                sb.Append("SheetName=").Append(sheet.Name).Append(';');

                var revIds = sheet.GetAllRevisionIds();
                if (revIds != null && revIds.Count > 0)
                {
                    sb.Append("Revisions=");
                    foreach (ElementId id in revIds)
                        sb.Append(id.Value).Append(',');
                    sb.Append(';');
                }
            }
            else if (element is RevisionCloud cloud)
            {
                sb.Append("CloudRevId=").Append(cloud.RevisionId.Value).Append(';');
            }
        }

        private static void AppendXyz(StringBuilder sb, string prefix, XYZ point)
        {
            if (point == null) return;
            sb.Append(prefix).Append('=')
              .Append(point.X.ToString(Fmt, CultureInfo.InvariantCulture)).Append(',')
              .Append(point.Y.ToString(Fmt, CultureInfo.InvariantCulture)).Append(',')
              .Append(point.Z.ToString(Fmt, CultureInfo.InvariantCulture)).Append(';');
        }

        /// <summary>
        /// Reads a parameter value as a display string.
        /// </summary>
        public static string ReadParamValue(Parameter param)
        {
            if (!param.HasValue)
                return string.Empty;

            string display = param.AsValueString();
            if (!string.IsNullOrEmpty(display))
                return display;

            switch (param.StorageType)
            {
                case StorageType.String:
                    return param.AsString() ?? string.Empty;
                case StorageType.Integer:
                    return param.AsInteger().ToString(CultureInfo.InvariantCulture);
                case StorageType.Double:
                    return param.AsDouble().ToString("G9", CultureInfo.InvariantCulture);
                case StorageType.ElementId:
                    return param.AsElementId().Value.ToString(CultureInfo.InvariantCulture);
                default:
                    return string.Empty;
            }
        }
    }
}
