using System;
using System.Collections.Generic;
using System.Text;

namespace Revit26_Plugin_Revised.RoofIsolated3DViews.V001.Core.Services
{
    /// <summary>Builds a valid, unique Revit view name from a token pattern. No Revit API dependency.</summary>
    public static class ViewNameBuilder
    {
        public const string Fallback = "3D-Roof";

        private const string Invalid = "\\:{}[]|;<>?`~";

        /// <summary>
        /// Replaces {RoofType} {RoofFamily} {Level} {Id} {Index} {Date} (case-insensitive)
        /// in <paramref name="pattern"/>, then swaps characters Revit refuses for "-".
        /// </summary>
        public static string Build(
            string pattern,
            string roofType,
            string roofFamily,
            string level,
            long id,
            int index,
            DateTime date)
        {
            string s = string.IsNullOrWhiteSpace(pattern) ? Fallback : pattern;
            s = Replace(s, "{RoofType}", roofType);
            s = Replace(s, "{RoofFamily}", roofFamily);
            s = Replace(s, "{Level}", level);
            s = Replace(s, "{Id}", id.ToString());
            s = Replace(s, "{Index}", index.ToString());
            s = Replace(s, "{Date}", date.ToString("yyyy-MM-dd"));

            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
                sb.Append(Invalid.IndexOf(c) >= 0 || char.IsControl(c) ? '-' : c);

            string name = sb.ToString().Trim();
            return name.Length == 0 ? Fallback : name;
        }

        /// <summary>
        /// Returns <paramref name="name"/>, or "name (2)", "name (3)" ... when a view already has it.
        /// </summary>
        public static string MakeUnique(string name, ICollection<string> existing)
        {
            if (existing == null || !Contains(existing, name)) return name;
            for (int i = 2; ; i++)
            {
                string candidate = $"{name} ({i})";
                if (!Contains(existing, candidate)) return candidate;
            }
        }

        private static bool Contains(ICollection<string> existing, string name)
        {
            foreach (string e in existing)
                if (string.Equals(e, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static string Replace(string s, string token, string value)
            => s.Replace(token, value ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }
}
