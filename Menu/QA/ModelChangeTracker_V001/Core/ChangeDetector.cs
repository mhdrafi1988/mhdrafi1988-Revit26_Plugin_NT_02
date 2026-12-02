using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.Core
{
    /// <summary>
    /// Compares baseline snapshot records against current state using a two-pass strategy:
    /// fast hash comparison first, then param-by-param diff only on mismatches.
    /// </summary>
    public static class ChangeDetector
    {
        /// <summary>
        /// Detects changes between baseline and current element sets.
        /// </summary>
        public static List<ChangeRow> Detect(
            List<SnapshotRecord> baseline,
            List<SnapshotRecord> current,
            HashSet<string> enabledClasses,
            List<(string UniqueId, string Parameter, string CompareHash)> acceptances,
            Action<int, int> progress)
        {
            var results = new List<ChangeRow>();

            var baselineMap = new Dictionary<string, SnapshotRecord>(baseline.Count, StringComparer.Ordinal);
            foreach (var r in baseline)
            {
                if (enabledClasses != null && !enabledClasses.Contains(r.ElementClass))
                    continue;
                baselineMap[r.UniqueId] = r;
            }

            var currentMap = new Dictionary<string, SnapshotRecord>(current.Count, StringComparer.Ordinal);
            foreach (var r in current)
            {
                if (enabledClasses != null && !enabledClasses.Contains(r.ElementClass))
                    continue;
                currentMap[r.UniqueId] = r;
            }

            var acceptanceSet = BuildAcceptanceSet(acceptances);
            int total = baselineMap.Count + currentMap.Count;
            int done = 0;

            // Deleted + Modified
            foreach (var kvp in baselineMap)
            {
                string uid = kvp.Key;
                SnapshotRecord bRec = kvp.Value;

                if (!currentMap.TryGetValue(uid, out SnapshotRecord cRec))
                {
                    var row = new ChangeRow
                    {
                        UniqueId = uid,
                        ElementId = bRec.ElementId,
                        Category = bRec.Category,
                        ElementClass = bRec.ElementClass,
                        ChangeType = ChangeType.Deleted,
                        ParameterName = "(entire element)",
                        OldValue = bRec.TypeName,
                        NewValue = "",
                        SheetNumber = bRec.SheetNumber,
                        ViewName = bRec.ViewName
                    };
                    CheckAcceptance(row, acceptanceSet);
                    results.Add(row);
                }
                else if (!string.Equals(bRec.Hash, cRec.Hash, StringComparison.Ordinal))
                {
                    var diffs = DiffParams(bRec.DataJson, cRec.DataJson);
                    if (diffs.Count == 0)
                    {
                        diffs.Add(("(hash changed)", "", ""));
                    }

                    foreach (var (param, oldVal, newVal) in diffs)
                    {
                        var row = new ChangeRow
                        {
                            UniqueId = uid,
                            ElementId = cRec.ElementId,
                            Category = cRec.Category,
                            ElementClass = cRec.ElementClass,
                            ChangeType = ChangeType.Modified,
                            ParameterName = param,
                            OldValue = oldVal,
                            NewValue = newVal,
                            SheetNumber = cRec.SheetNumber ?? bRec.SheetNumber,
                            ViewName = cRec.ViewName ?? bRec.ViewName
                        };
                        CheckAcceptance(row, acceptanceSet);
                        results.Add(row);
                    }
                }

                done++;
                if (done % 500 == 0) progress?.Invoke(done, total);
            }

            // Added
            foreach (var kvp in currentMap)
            {
                if (baselineMap.ContainsKey(kvp.Key))
                {
                    done++;
                    continue;
                }

                SnapshotRecord cRec = kvp.Value;
                var row = new ChangeRow
                {
                    UniqueId = cRec.UniqueId,
                    ElementId = cRec.ElementId,
                    Category = cRec.Category,
                    ElementClass = cRec.ElementClass,
                    ChangeType = ChangeType.Added,
                    ParameterName = "(new element)",
                    OldValue = "",
                    NewValue = cRec.TypeName,
                    SheetNumber = cRec.SheetNumber,
                    ViewName = cRec.ViewName
                };
                CheckAcceptance(row, acceptanceSet);
                results.Add(row);

                done++;
                if (done % 500 == 0) progress?.Invoke(done, total);
            }

            progress?.Invoke(total, total);
            return results;
        }

        private static List<(string Param, string OldVal, string NewVal)> DiffParams(
            string baselineJson, string currentJson)
        {
            var diffs = new List<(string, string, string)>();

            Dictionary<string, string> bData = DeserializeFlat(baselineJson);
            Dictionary<string, string> cData = DeserializeFlat(currentJson);

            var allKeys = new HashSet<string>(bData.Keys, StringComparer.Ordinal);
            foreach (string k in cData.Keys) allKeys.Add(k);

            foreach (string key in allKeys)
            {
                bData.TryGetValue(key, out string bVal);
                cData.TryGetValue(key, out string cVal);

                bVal ??= "";
                cVal ??= "";

                if (!string.Equals(bVal, cVal, StringComparison.Ordinal))
                    diffs.Add((key, bVal, cVal));
            }

            return diffs;
        }

        private static Dictionary<string, string> DeserializeFlat(string json)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(json)) return result;

            try
            {
                using var doc = JsonDocument.Parse(json);
                foreach (var prop in doc.RootElement.EnumerateObject())
                {
                    string val = prop.Value.ValueKind switch
                    {
                        JsonValueKind.String => prop.Value.GetString() ?? "",
                        JsonValueKind.Number => prop.Value.GetRawText(),
                        JsonValueKind.True => "true",
                        JsonValueKind.False => "false",
                        JsonValueKind.Null => "",
                        _ => prop.Value.GetRawText()
                    };
                    result[prop.Name] = val;
                }
            }
            catch
            {
                // Malformed JSON — treat as empty
            }

            return result;
        }

        private static HashSet<string> BuildAcceptanceSet(
            List<(string UniqueId, string Parameter, string CompareHash)> acceptances)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (acceptances == null) return set;

            foreach (var (uid, param, hash) in acceptances)
                set.Add(AcceptanceKey(uid, param, hash));

            return set;
        }

        private static void CheckAcceptance(ChangeRow row, HashSet<string> acceptanceSet)
        {
            string key = AcceptanceKey(row.UniqueId, row.ParameterName, null);
            if (acceptanceSet.Any(a => a.StartsWith(row.UniqueId + "|" + (row.ParameterName ?? ""), StringComparison.Ordinal)))
                row.AcceptanceStatus = "Accepted";
        }

        private static string AcceptanceKey(string uid, string param, string hash)
        {
            return $"{uid}|{param ?? ""}|{hash ?? ""}";
        }
    }
}
