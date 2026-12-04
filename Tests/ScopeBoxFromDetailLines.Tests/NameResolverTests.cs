using System.Collections.Generic;
using Revit26_Plugin_Revised.ScopeBoxFromDetailLines.V001.Core.Services;
using Xunit;

namespace ScopeBoxFromDetailLines.Tests
{
    public class NameResolverTests
    {
        private static List<string> Taken(params string[] names) => new List<string>(names);

        [Fact]
        public void The_sequence_token_is_padded()
        {
            Assert.Equal("SB-01", NameResolver.Resolve("SB-{n}", 1, 2, "L01", "Plan", Taken()));
            Assert.Equal("SB-007", NameResolver.Resolve("SB-{n}", 7, 3, "L01", "Plan", Taken()));
            Assert.Equal("SB-123", NameResolver.Resolve("SB-{n}", 123, 2, "L01", "Plan", Taken()));
        }

        [Fact]
        public void Level_and_view_tokens_are_filled_in()
        {
            Assert.Equal("L01-Ground Floor Plan-02",
                NameResolver.Resolve("{level}-{view}-{n}", 2, 2, "L01", "Ground Floor Plan", Taken()));
        }

        [Fact]
        public void A_name_already_taken_gets_the_lowest_free_suffix()
        {
            Assert.Equal("SB-01-2", NameResolver.Resolve("SB-{n}", 1, 2, "", "", Taken("SB-01")));
            Assert.Equal("SB-01-3", NameResolver.Resolve("SB-{n}", 1, 2, "", "", Taken("SB-01", "SB-01-2")));
        }

        [Fact]
        public void Uniqueness_ignores_case_as_Revit_does()
        {
            Assert.Equal("SB-01-2", NameResolver.Resolve("SB-{n}", 1, 2, "", "", Taken("sb-01")));
        }

        [Fact]
        public void An_empty_pattern_falls_back_rather_than_producing_a_blank_name()
        {
            Assert.Equal("Scope Box", NameResolver.Resolve("", 1, 2, "", "", Taken()));
            Assert.Equal("Scope Box", NameResolver.Resolve("   ", 1, 2, "", "", Taken()));
            Assert.Equal("Scope Box", NameResolver.Resolve("{level}", 1, 2, "", "", Taken()));
        }

        [Fact]
        public void A_pattern_without_tokens_is_still_made_unique_per_row()
        {
            var taken = Taken();
            string first = NameResolver.Resolve("Area", 1, 2, "", "", taken);
            taken.Add(first);
            string second = NameResolver.Resolve("Area", 2, 2, "", "", taken);

            Assert.Equal("Area", first);
            Assert.Equal("Area-2", second);
        }

        [Fact]
        public void MakeUnique_leaves_a_free_name_alone_and_tolerates_no_list()
        {
            Assert.Equal("SB-09", NameResolver.MakeUnique("SB-09", Taken("SB-01")));
            Assert.Equal("SB-09", NameResolver.MakeUnique("SB-09", null));
        }
    }
}
