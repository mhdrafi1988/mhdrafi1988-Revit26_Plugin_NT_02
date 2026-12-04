using System;
using System.Collections.Generic;
using System.Globalization;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Services
{
    /// <summary>
    /// Builds scope box names from a pattern. Revit requires scope box names to be unique, so a
    /// name already taken (in the model or earlier in the same run) gets a "-2", "-3" suffix rather
    /// than failing the transaction.
    /// </summary>
    public static class NameResolver
    {
        private const string Fallback = "Scope Box";

        /// <summary>
        /// Resolves <paramref name="pattern"/> for row <paramref name="sequence"/>, then makes it
        /// unique against <paramref name="taken"/>. Tokens: <c>{n}</c> (padded sequence),
        /// <c>{level}</c>, <c>{view}</c>. An empty result falls back to "Scope Box".
        /// </summary>
        public static string Resolve(string pattern, int sequence, int padding, string levelName,
            string viewName, ICollection<string> taken)
        {
            string text = string.IsNullOrWhiteSpace(pattern) ? Fallback : pattern;

            text = text.Replace("{n}", sequence.ToString(CultureInfo.InvariantCulture)
                    .PadLeft(Math.Max(1, padding), '0'))
                .Replace("{level}", levelName ?? string.Empty)
                .Replace("{view}", viewName ?? string.Empty)
                .Trim();

            if (string.IsNullOrWhiteSpace(text)) text = Fallback;

            return MakeUnique(text, taken);
        }

        /// <summary>
        /// <paramref name="name"/> if free, else the same name with the lowest free "-N" suffix.
        /// Comparison ignores case, as Revit's own name check does.
        /// </summary>
        public static string MakeUnique(string name, ICollection<string> taken)
        {
            if (taken == null) return name;

            if (!Contains(taken, name)) return name;

            for (int suffix = 2; suffix < 10000; suffix++)
            {
                string candidate = $"{name}-{suffix.ToString(CultureInfo.InvariantCulture)}";
                if (!Contains(taken, candidate)) return candidate;
            }

            // 10 000 boxes of the same name is not a real model; keep going rather than throw.
            return $"{name}-{Guid.NewGuid().ToString("N").Substring(0, 6)}";
        }

        private static bool Contains(ICollection<string> taken, string name)
        {
            foreach (string existing in taken)
                if (string.Equals(existing, name, StringComparison.OrdinalIgnoreCase))
                    return true;

            return false;
        }
    }
}
