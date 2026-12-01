using System.Collections.Generic;

namespace Revit26_Plugin_Revised.SheetAutoRearrange.V031.Core.Models
{
    /// <summary>
    /// V031 NEW. One group handed to the packer: its views in the user's order and where the group goes.
    /// Built by the view model from the Order tab; see SheetOrderPackingService.Pack.
    /// </summary>
    public sealed class PackGroupSpec
    {
        /// <summary>Name used in log lines (e.g. "Legends").</summary>
        public string Name { get; }

        /// <summary>The group's views, in placement order.</summary>
        public List<ViewOnSheetItem> Items { get; }

        /// <summary>Where the group goes on the sheet.</summary>
        public GroupPlacementRule Rule { get; }

        /// <summary>Creates a group.</summary>
        public PackGroupSpec(string name, List<ViewOnSheetItem> items, GroupPlacementRule rule)
        {
            Name = name;
            Items = items;
            Rule = rule;
        }
    }
}
