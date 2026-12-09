namespace Revit26_Plugin_Revised.ModelChangeTracker.V001.Core
{
    /// <summary>
    /// Data record for one element captured in a snapshot.
    /// </summary>
    public sealed class SnapshotRecord
    {
        /// <summary>Stable element identifier (survives syncs).</summary>
        public string UniqueId { get; }

        /// <summary>Revit ElementId value (for display and navigation).</summary>
        public long ElementId { get; }

        /// <summary>Category display name.</summary>
        public string Category { get; }

        /// <summary>"Model", "Annotation", "Datum" or "Sheet".</summary>
        public string ElementClass { get; }

        /// <summary>Element type name.</summary>
        public string TypeName { get; }

        /// <summary>Type ElementId value.</summary>
        public long TypeId { get; }

        /// <summary>Owner view ElementId, or null for model-wide elements.</summary>
        public long? ViewId { get; }

        /// <summary>Sheet number the element appears on, or null.</summary>
        public string SheetNumber { get; }

        /// <summary>View name the element appears in, or null.</summary>
        public string ViewName { get; }

        /// <summary>SHA-256 hash of key properties for fast mismatch detection.</summary>
        public string Hash { get; }

        /// <summary>Full property blob (JSON) for param-by-param diff.</summary>
        public string DataJson { get; }

        public SnapshotRecord(
            string uniqueId, long elementId, string category, string elementClass,
            string typeName, long typeId, long? viewId, string sheetNumber,
            string viewName, string hash, string dataJson)
        {
            UniqueId = uniqueId;
            ElementId = elementId;
            Category = category;
            ElementClass = elementClass;
            TypeName = typeName;
            TypeId = typeId;
            ViewId = viewId;
            SheetNumber = sheetNumber;
            ViewName = viewName;
            Hash = hash;
            DataJson = dataJson;
        }
    }
}
