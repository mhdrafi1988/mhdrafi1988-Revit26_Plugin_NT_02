using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Revit26_Plugin_Revised.ModelChangeTracker.V001.Core;
using MctChangeType = Revit26_Plugin_Revised.ModelChangeTracker.V001.Core.ChangeType;

namespace Revit26_Plugin_Revised.ModelChangeTracker.V001
{
    public partial class ViewModel_ModelChangeTracker
    {
        /// <summary>Category breakdown items populated after a compare run.</summary>
        public ObservableCollection<CategoryChartItem> CategoryChartItems { get; } = new();

        [ObservableProperty] private bool _hasCategoryChart;

        /// <summary>
        /// Rebuilds the category breakdown chart from the current results.
        /// Called at the end of RunCompare.
        /// </summary>
        internal void BuildCategoryChart()
        {
            CategoryChartItems.Clear();

            if (Results.Count == 0)
            {
                HasCategoryChart = false;
                return;
            }

            var groups = Results
                .GroupBy(r => r.Category ?? "(none)")
                .Select(g => new CategoryChartItem
                {
                    Category = g.Key,
                    ModifiedCount = g.Count(r => r.ChangeType == MctChangeType.Modified),
                    AddedCount = g.Count(r => r.ChangeType == MctChangeType.Added),
                    DeletedCount = g.Count(r => r.ChangeType == MctChangeType.Deleted),
                    TotalCount = g.Count()
                })
                .OrderByDescending(c => c.TotalCount);

            int maxTotal = 0;
            foreach (var item in groups)
            {
                CategoryChartItems.Add(item);
                if (item.TotalCount > maxTotal) maxTotal = item.TotalCount;
            }

            foreach (var item in CategoryChartItems)
                item.BarWidthPercent = maxTotal > 0 ? (100.0 * item.TotalCount / maxTotal) : 0;

            HasCategoryChart = CategoryChartItems.Count > 0;
        }
    }

    /// <summary>
    /// One row in the category breakdown chart.
    /// </summary>
    public sealed partial class CategoryChartItem : ObservableObject
    {
        /// <summary>Category name.</summary>
        public string Category { get; set; }

        /// <summary>Number of modified changes in this category.</summary>
        public int ModifiedCount { get; set; }

        /// <summary>Number of added changes in this category.</summary>
        public int AddedCount { get; set; }

        /// <summary>Number of deleted changes in this category.</summary>
        public int DeletedCount { get; set; }

        /// <summary>Total changes in this category.</summary>
        public int TotalCount { get; set; }

        /// <summary>Width as a percentage of the widest bar (0-100).</summary>
        [ObservableProperty] private double _barWidthPercent;
    }
}
