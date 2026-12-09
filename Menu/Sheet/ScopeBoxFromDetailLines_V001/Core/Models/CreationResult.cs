using System.Collections.Generic;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models
{
    /// <summary>What a Create run did, per row and in total.</summary>
    public sealed class CreationResult
    {
        /// <summary>Names of the scope boxes created.</summary>
        public List<string> Created { get; } = new List<string>();

        /// <summary>Rows that failed, each as "name: reason".</summary>
        public List<string> Failed { get; } = new List<string>();

        /// <summary>Rows that were skipped before any transaction, each as "name: reason".</summary>
        public List<string> Skipped { get; } = new List<string>();

        /// <summary>Ids of the scope boxes created, as plain numbers.</summary>
        public List<long> CreatedIds { get; } = new List<long>();

        /// <summary>Set when the run itself could not start.</summary>
        public string Error { get; set; } = string.Empty;

        /// <summary>True when at least one box was created and the run did not abort.</summary>
        public bool AnyCreated => Created.Count > 0 && string.IsNullOrEmpty(Error);

        /// <summary>One-line summary for the status strip.</summary>
        public string Summary =>
            !string.IsNullOrEmpty(Error)
                ? Error
                : $"{Created.Count} created, {Failed.Count} failed, {Skipped.Count} skipped.";
    }
}
