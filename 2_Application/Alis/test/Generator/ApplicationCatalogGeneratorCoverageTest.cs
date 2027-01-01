// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ApplicationCatalogGeneratorCoverageTest.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using Alis.Core.Aspect.Fluent;
using Alis.Core.Ecs.Systems;
using Alis.Generator;
using Xunit;

namespace Alis.Test.Generator
{
    /// <summary>
    ///     Coverage tests for the generated application catalog behavior.
    /// </summary>
    public class ApplicationCatalogGeneratorCoverageTest
    {
        /// <summary>
        ///     Verifies that both catalog arrays are initialized.
        /// </summary>
        [Fact]
        public void ApplicationCatalog_ShouldExposeInitializedArrays()
        {
            Assert.NotNull(ApplicationCatalog.BuilderTypeNames);
            Assert.NotNull(ApplicationCatalog.GameTypeNames);
        }

        /// <summary>
        ///     Verifies that builder and game lists are sorted ordinally.
        /// </summary>
        [Fact]
        public void ApplicationCatalog_ShouldSortDiscoveredTypeNames()
        {
            AssertSorted(ApplicationCatalog.BuilderTypeNames);
            AssertSorted(ApplicationCatalog.GameTypeNames);
        }

        /// <summary>
        ///     Verifies that struct builders are discovered.
        /// </summary>
        [Fact]
        public void ApplicationCatalog_ShouldDiscoverStructBuilder()
        {
            Assert.Contains("Alis.Test.Generator.CatalogTestStructBuilder", ApplicationCatalog.BuilderTypeNames);
        }

        /// <summary>
        ///     Verifies that types implementing both interfaces appear in both lists.
        /// </summary>
        [Fact]
        public void ApplicationCatalog_ShouldDiscoverDualImplementationInBothLists()
        {
            Assert.Contains("Alis.Test.Generator.CatalogDualType", ApplicationCatalog.BuilderTypeNames);
            Assert.Contains("Alis.Test.Generator.CatalogDualType", ApplicationCatalog.GameTypeNames);
        }

        /// <summary>
        ///     Verifies that nested game implementations are discovered.
        /// </summary>
        [Fact]
        public void ApplicationCatalog_ShouldDiscoverNestedGame()
        {
            Assert.Contains("Alis.Test.Generator.CatalogNestedHost.CatalogNestedGame", ApplicationCatalog.GameTypeNames);
        }

        /// <summary>
        ///     Verifies that abstract types are not included in the catalog.
        /// </summary>
        [Fact]
        public void ApplicationCatalog_ShouldExcludeAbstractTypes()
        {
            Assert.DoesNotContain("Alis.Test.Generator.CatalogAbstractGame", ApplicationCatalog.GameTypeNames);
            Assert.DoesNotContain("Alis.Test.Generator.CatalogAbstractBuilder", ApplicationCatalog.BuilderTypeNames);
        }

        /// <summary>
        ///     Verifies that unrelated types are not included in the catalog.
        /// </summary>
        [Fact]
        public void ApplicationCatalog_ShouldExcludeUnrelatedTypes()
        {
            Assert.DoesNotContain("Alis.Test.Generator.CatalogUnrelatedType", ApplicationCatalog.BuilderTypeNames);
            Assert.DoesNotContain("Alis.Test.Generator.CatalogUnrelatedType", ApplicationCatalog.GameTypeNames);
        }

        /// <summary>
        ///     Asserts that the supplied array is sorted ordinally.
        /// </summary>
        /// <param name="values">The array to inspect.</param>
        private static void AssertSorted(string[] values)
        {
            for (int i = 1; i < values.Length; i++)
            {
                Assert.True(string.CompareOrdinal(values[i - 1], values[i]) <= 0);
            }
        }
    }

    /// <summary>
    ///     Struct builder fixture used to verify catalog discovery.
    /// </summary>
    internal readonly struct CatalogTestStructBuilder : IBuild<int>
    {
        /// <summary>
        ///     Builds a value.
        /// </summary>
        /// <returns>The built value.</returns>
        public int Build() => 1;
    }

    /// <summary>
    ///     Dual implementation fixture used to verify catalog discovery.
    /// </summary>
    internal sealed class CatalogDualType : IBuild<string>, IGame
    {
        /// <summary>
        ///     Builds a value.
        /// </summary>
        /// <returns>The built value.</returns>
        public string Build() => string.Empty;

        /// <summary>
        ///     Runs the game.
        /// </summary>
        public void Run()
        {
        }

        /// <summary>
        ///     Exits the game.
        /// </summary>
        public void Exit()
        {
        }
    }

    /// <summary>
    ///     Abstract game fixture used to verify abstract types are skipped.
    /// </summary>
    internal abstract class CatalogAbstractGame : IGame
    {
        /// <summary>
        ///     Runs the game.
        /// </summary>
        public abstract void Run();

        /// <summary>
        ///     Exits the game.
        /// </summary>
        public abstract void Exit();
    }

    /// <summary>
    ///     Abstract builder fixture used to verify abstract types are skipped.
    /// </summary>
    internal abstract class CatalogAbstractBuilder : IBuild<int>
    {
        /// <summary>
        ///     Builds a value.
        /// </summary>
        /// <returns>The built value.</returns>
        public abstract int Build();
    }

    /// <summary>
    ///     Host fixture for a nested game implementation.
    /// </summary>
    internal static class CatalogNestedHost
    {
        /// <summary>
        ///     Nested game fixture used to verify nested discovery.
        /// </summary>
        internal sealed class CatalogNestedGame : IGame
        {
            /// <summary>
            ///     Runs the game.
            /// </summary>
            public void Run()
            {
            }

            /// <summary>
            ///     Exits the game.
            /// </summary>
            public void Exit()
            {
            }
        }
    }

    /// <summary>
    ///     Unrelated fixture used to verify catalog filtering.
    /// </summary>
    internal sealed class CatalogUnrelatedType
    {
    }
}
