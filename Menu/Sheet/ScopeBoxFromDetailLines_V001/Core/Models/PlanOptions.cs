using System.Collections.Generic;

namespace Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Models
{
    /// <summary>
    /// Everything the planning engine needs besides the picked geometry. Nothing here touches Revit,
    /// so a plan can be built and tested without a document.
    /// </summary>
    public sealed class PlanOptions
    {
        /// <summary>Endpoint tolerance used to decide whether the picked lines form a closed loop, in internal feet.</summary>
        public double LoopToleranceFeet { get; set; } = Units.ToFeet(5.0);

        /// <summary>When true, each picked line becomes its own box even if the lines form a loop.</summary>
        public bool OneBoxPerLine { get; set; }

        /// <summary>Name pattern, with the tokens <c>{n}</c>, <c>{level}</c> and <c>{view}</c>.</summary>
        public string NamePattern { get; set; } = "SB-{n}";

        /// <summary>Width <c>{n}</c> is padded to with leading zeros.</summary>
        public int SequencePadding { get; set; } = 2;

        /// <summary>First number <c>{n}</c> takes.</summary>
        public int SequenceStart { get; set; } = 1;

        /// <summary>Level name the <c>{level}</c> token resolves to.</summary>
        public string LevelName { get; set; } = string.Empty;

        /// <summary>View name the <c>{view}</c> token resolves to.</summary>
        public string ViewName { get; set; } = string.Empty;

        /// <summary>Scope box names already in the model, so proposed names stay unique.</summary>
        public IReadOnlyCollection<string> ExistingNames { get; set; } = new List<string>();

        /// <summary>When true, a target the template does not cover is still placed.</summary>
        public bool AllowUndersize { get; set; }
    }
}
