using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClosedXML.Excel;
using Revit26_Plugin_Revised.ModelChangeTracker.V001.Core;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.Infrastructure
{
    /// <summary>
    /// Exports compare results to an Excel workbook with styled headers and color-coded rows.
    /// </summary>
    public static class ExcelExporter
    {
        /// <summary>
        /// Writes the compare results and snapshot summary to an Excel file.
        /// Returns the full path of the saved file.
        /// </summary>
        public static string Export(string exportFolder, IReadOnlyList<ChangeRow> results,
            Dictionary<string, string> snapshotMeta)
        {
            Directory.CreateDirectory(exportFolder);

            string modelName = snapshotMeta.TryGetValue("ModelName", out string mn) ? mn : "Model";
            string safeName = string.Join("_", modelName.Split(Path.GetInvalidFileNameChars()));
            string fileName = $"ModelChangeTracker_{safeName}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
            string filePath = Path.Combine(exportFolder, fileName);

            using var workbook = new XLWorkbook();
            WriteResultsSheet(workbook, results);
            WriteSummarySheet(workbook, results, snapshotMeta);
            workbook.SaveAs(filePath);

            return filePath;
        }

        private static void WriteResultsSheet(XLWorkbook workbook, IReadOnlyList<ChangeRow> results)
        {
            var ws = workbook.Worksheets.Add("Compare Results");

            string[] headers = { "Element Id", "Category", "Class", "Change Type", "Parameter",
                "Old Value", "New Value", "Changed By", "Sheet / View", "Status" };

            for (int c = 0; c < headers.Length; c++)
            {
                var cell = ws.Cell(1, c + 1);
                cell.Value = headers[c];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E3A5F");
            }

            for (int r = 0; r < results.Count; r++)
            {
                var row = results[r];
                int rowNum = r + 2;

                ws.Cell(rowNum, 1).Value = row.ElementId;
                ws.Cell(rowNum, 2).Value = row.Category;
                ws.Cell(rowNum, 3).Value = row.ElementClass;
                ws.Cell(rowNum, 4).Value = row.ChangeType.ToString();
                ws.Cell(rowNum, 5).Value = row.ParameterName ?? "";
                ws.Cell(rowNum, 6).Value = row.OldValue ?? "";
                ws.Cell(rowNum, 7).Value = row.NewValue ?? "";
                ws.Cell(rowNum, 8).Value = row.ChangedBy ?? "";
                ws.Cell(rowNum, 9).Value = FormatSheetView(row);
                ws.Cell(rowNum, 10).Value = row.AcceptanceStatus ?? "Pending";

                var bgColor = row.ChangeType switch
                {
                    ChangeType.Added => XLColor.FromHtml("#E6F4EC"),
                    ChangeType.Modified => XLColor.FromHtml("#FDF1E1"),
                    ChangeType.Deleted => XLColor.FromHtml("#FBE8E7"),
                    _ => XLColor.NoColor
                };

                if (bgColor != XLColor.NoColor)
                {
                    for (int c = 1; c <= headers.Length; c++)
                        ws.Cell(rowNum, c).Style.Fill.BackgroundColor = bgColor;
                }
            }

            ws.RangeUsed()?.SetAutoFilter();
            ws.Columns().AdjustToContents(1, Math.Min(results.Count + 1, 500));
        }

        private static void WriteSummarySheet(XLWorkbook workbook, IReadOnlyList<ChangeRow> results,
            Dictionary<string, string> meta)
        {
            var ws = workbook.Worksheets.Add("Summary");

            var entries = new List<(string Label, string Value)>
            {
                ("Model", meta.TryGetValue("ModelName", out string m) ? m : ""),
                ("Model GUID", meta.TryGetValue("ModelGUID", out string g) ? g : ""),
                ("Snapshot", meta.TryGetValue("DisplayName", out string d) ? d : ""),
                ("Snapshot Date", meta.TryGetValue("SnapshotDate", out string sd) ? sd : ""),
                ("Scope", meta.TryGetValue("ScopeMode", out string sm) ? sm : ""),
                ("Scope Detail", meta.TryGetValue("ScopeDetail", out string det) ? det : ""),
                ("Total Elements", meta.TryGetValue("ElementCount", out string ec) ? ec : ""),
                ("", ""),
                ("Total Changes", results.Count.ToString()),
                ("Modified", results.Count(r => r.ChangeType == ChangeType.Modified).ToString()),
                ("Added", results.Count(r => r.ChangeType == ChangeType.Added).ToString()),
                ("Deleted", results.Count(r => r.ChangeType == ChangeType.Deleted).ToString()),
                ("Accepted", results.Count(r => r.AcceptanceStatus == "Accepted").ToString()),
                ("", ""),
                ("Report Generated", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
            };

            ws.Cell(1, 1).Value = "Field";
            ws.Cell(1, 2).Value = "Value";
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 2).Style.Font.Bold = true;

            for (int i = 0; i < entries.Count; i++)
            {
                ws.Cell(i + 2, 1).Value = entries[i].Label;
                ws.Cell(i + 2, 2).Value = entries[i].Value;
            }

            ws.Columns().AdjustToContents();
        }

        private static string FormatSheetView(ChangeRow row)
        {
            if (!string.IsNullOrEmpty(row.SheetNumber) && !string.IsNullOrEmpty(row.ViewName))
                return $"{row.SheetNumber} / {row.ViewName}";
            if (!string.IsNullOrEmpty(row.SheetNumber))
                return row.SheetNumber;
            return row.ViewName ?? "";
        }
    }
}
