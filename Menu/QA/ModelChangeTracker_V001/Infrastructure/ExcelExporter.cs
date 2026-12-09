using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ClosedXML.Excel;
using Revit26_Plugin_Revised.ModelChangeTracker.V001.Core;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.Infrastructure
{
    /// <summary>
    /// Exports compare results to an Excel workbook with a professional report header,
    /// color-coded change rows, a summary with changes-by-user breakdown, and sign-off fields.
    /// </summary>
    public static class ExcelExporter
    {
        private static readonly XLColor Navy = XLColor.FromHtml("#1E3A5F");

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
            WriteResultsSheet(workbook, results, snapshotMeta);
            WriteSummarySheet(workbook, results, snapshotMeta);

            try
            {
                workbook.SaveAs(filePath);
            }
            catch (IOException)
            {
                string alt = Path.Combine(exportFolder,
                    $"ModelChangeTracker_{safeName}_{DateTime.Now:yyyyMMdd_HHmmss_fff}.xlsx");
                workbook.SaveAs(alt);
                return alt;
            }

            return filePath;
        }

        /// <summary>
        /// Writes the Compare Results sheet with a report header block (rows 1-4),
        /// column headers (row 5), and color-coded data rows starting at row 6.
        /// </summary>
        private static void WriteResultsSheet(XLWorkbook workbook, IReadOnlyList<ChangeRow> results,
            Dictionary<string, string> meta)
        {
            var ws = workbook.Worksheets.Add("Compare Results");

            string[] headers = { "Element Id", "Category", "Class", "Change Type", "Parameter",
                "Old Value", "New Value", "Changed By", "Sheet / View", "Status" };

            int colCount = headers.Length;

            // ── Row 1: report title ──────────────────────────────────────────
            ws.Range(1, 1, 1, colCount).Merge();
            var titleCell = ws.Cell(1, 1);
            titleCell.Value = "MODEL CHANGE TRACKER REPORT";
            titleCell.Style.Font.Bold = true;
            titleCell.Style.Font.FontSize = 14;
            titleCell.Style.Font.FontColor = XLColor.White;
            titleCell.Style.Fill.BackgroundColor = Navy;
            titleCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // ── Row 2: project / date / baseline ─────────────────────────────
            string modelName = meta.TryGetValue("ModelName", out string mn) ? mn : "";
            string baseline = meta.TryGetValue("DisplayName", out string dn) ? dn : "";
            ws.Cell(2, 1).Value = $"Project: {modelName}";
            ws.Cell(2, 1).Style.Font.Bold = true;
            ws.Cell(2, 4).Value = $"Date: {DateTime.Now:yyyy-MM-dd HH:mm}";
            ws.Cell(2, 7).Value = $"Baseline: {baseline}";

            // ── Row 3: scope / element count ─────────────────────────────────
            string scopeMode = meta.TryGetValue("ScopeMode", out string sm) ? sm : "";
            string scopeDetail = meta.TryGetValue("ScopeDetail", out string sd) ? sd : "";
            string elemCount = meta.TryGetValue("ElementCount", out string ec) ? ec : "";
            ws.Cell(3, 1).Value = $"Scope: {scopeMode} — {scopeDetail}";
            ws.Cell(3, 7).Value = $"Total Elements: {elemCount}";

            // ── Row 4: what was compared (A vs B, or baseline vs current model) ──
            if (meta.TryGetValue("CompareTarget", out string compareTarget) && !string.IsNullOrEmpty(compareTarget))
            {
                ws.Range(4, 1, 4, colCount).Merge();
                ws.Cell(4, 1).Value = $"Compared: {compareTarget}";
                ws.Cell(4, 1).Style.Font.Italic = true;
            }

            // ── Row 5: column headers ────────────────────────────────────────
            const int headerRow = 5;
            for (int c = 0; c < colCount; c++)
            {
                var cell = ws.Cell(headerRow, c + 1);
                cell.Value = headers[c];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = Navy;
            }

            // ── Row 6+: data rows ────────────────────────────────────────────
            const int dataStart = 6;
            for (int r = 0; r < results.Count; r++)
            {
                var row = results[r];
                int rowNum = r + dataStart;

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
                    for (int c = 1; c <= colCount; c++)
                        ws.Cell(rowNum, c).Style.Fill.BackgroundColor = bgColor;
                }
            }

            ws.Range(headerRow, 1, headerRow + results.Count, colCount).SetAutoFilter();
            ws.Columns().AdjustToContents(1, Math.Min(results.Count + dataStart, 500));
        }

        /// <summary>
        /// Writes the Summary sheet with project metadata, change statistics,
        /// a changes-by-user breakdown, and sign-off fields.
        /// </summary>
        private static void WriteSummarySheet(XLWorkbook workbook, IReadOnlyList<ChangeRow> results,
            Dictionary<string, string> meta)
        {
            var ws = workbook.Worksheets.Add("Summary");

            // ── Title ────────────────────────────────────────────────────────
            ws.Range(1, 1, 1, 5).Merge();
            var title = ws.Cell(1, 1);
            title.Value = "MODEL CHANGE TRACKER — SUMMARY";
            title.Style.Font.Bold = true;
            title.Style.Font.FontSize = 13;
            title.Style.Font.FontColor = XLColor.White;
            title.Style.Fill.BackgroundColor = Navy;
            title.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // ── Project info ─────────────────────────────────────────────────
            int row = 3;
            var entries = new List<(string Label, string Value)>
            {
                ("Model", meta.TryGetValue("ModelName", out string m) ? m : ""),
                ("Model GUID", meta.TryGetValue("ModelGUID", out string g) ? g : ""),
                ("Snapshot", meta.TryGetValue("DisplayName", out string d) ? d : ""),
                ("Snapshot Date", meta.TryGetValue("SnapshotDate", out string sd) ? sd : ""),
                ("Scope", meta.TryGetValue("ScopeMode", out string sm) ? sm : ""),
                ("Scope Detail", meta.TryGetValue("ScopeDetail", out string det) ? det : ""),
                ("Total Elements", meta.TryGetValue("ElementCount", out string ec) ? ec : "")
            };

            ws.Cell(row, 1).Value = "Field";
            ws.Cell(row, 2).Value = "Value";
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Cell(row, 2).Style.Font.Bold = true;
            row++;

            foreach (var (label, value) in entries)
            {
                ws.Cell(row, 1).Value = label;
                ws.Cell(row, 2).Value = value;
                row++;
            }

            // ── Change statistics ────────────────────────────────────────────
            row++;
            ws.Cell(row, 1).Value = "Change Statistics";
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Cell(row, 1).Style.Font.FontSize = 11;
            row++;

            var stats = new (string Label, string Value)[]
            {
                ("Total Changes", results.Count.ToString()),
                ("Modified", results.Count(r => r.ChangeType == ChangeType.Modified).ToString()),
                ("Added", results.Count(r => r.ChangeType == ChangeType.Added).ToString()),
                ("Deleted", results.Count(r => r.ChangeType == ChangeType.Deleted).ToString()),
                ("Accepted", results.Count(r => r.AcceptanceStatus == "Accepted").ToString()),
                ("Pending", results.Count(r => r.AcceptanceStatus != "Accepted").ToString())
            };

            foreach (var (label, value) in stats)
            {
                ws.Cell(row, 1).Value = label;
                ws.Cell(row, 2).Value = value;
                row++;
            }

            // ── Changes by user ──────────────────────────────────────────────
            row++;
            ws.Cell(row, 1).Value = "Changes by User";
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Cell(row, 1).Style.Font.FontSize = 11;
            row++;

            string[] userHeaders = { "User", "Modified", "Added", "Deleted", "Total" };
            for (int c = 0; c < userHeaders.Length; c++)
            {
                var cell = ws.Cell(row, c + 1);
                cell.Value = userHeaders[c];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = Navy;
            }
            row++;

            var byUser = results
                .GroupBy(r => string.IsNullOrEmpty(r.ChangedBy) ? "(unknown)" : r.ChangedBy)
                .OrderByDescending(grp => grp.Count());

            foreach (var grp in byUser)
            {
                ws.Cell(row, 1).Value = grp.Key;
                ws.Cell(row, 2).Value = grp.Count(r => r.ChangeType == ChangeType.Modified);
                ws.Cell(row, 3).Value = grp.Count(r => r.ChangeType == ChangeType.Added);
                ws.Cell(row, 4).Value = grp.Count(r => r.ChangeType == ChangeType.Deleted);
                ws.Cell(row, 5).Value = grp.Count();
                row++;
            }

            // ── Report generated ─────────────────────────────────────────────
            row++;
            ws.Cell(row, 1).Value = "Report Generated";
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Cell(row, 2).Value = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            // ── Sign-off ─────────────────────────────────────────────────────
            row += 2;
            ws.Cell(row, 1).Value = "Sign-Off";
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Cell(row, 1).Style.Font.FontSize = 11;
            row++;

            ws.Cell(row, 1).Value = "Reviewed By: _______________";
            ws.Cell(row, 3).Value = "Date: _______________";
            row++;

            ws.Cell(row, 1).Value = "Approved By: _______________";
            ws.Cell(row, 3).Value = "Date: _______________";
            row += 2;

            ws.Cell(row, 1).Value = "Notes:";
            ws.Cell(row, 1).Style.Font.Bold = true;
            row++;
            var notesRange = ws.Range(row, 1, row + 2, 5);
            notesRange.Merge();
            notesRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            notesRange.Style.Border.OutsideBorderColor = XLColor.FromHtml("#999999");
            notesRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            notesRange.Style.Alignment.WrapText = true;

            ws.Columns().AdjustToContents();
        }

        /// <summary>
        /// Formats the sheet number and view name for display.
        /// </summary>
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
