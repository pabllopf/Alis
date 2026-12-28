// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GraphicsBackendCatalogGeneratorTest.cs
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

using System;
using Alis.Core.Graphic.Backends;
using Alis.Core.Graphic.Generator;
using Xunit;

namespace Alis.Core.Graphic.Test.Generator
{
    /// <summary>
    ///     Verifies the graphics catalog generated at compile time.
    /// </summary>
    public class GraphicsBackendCatalogGeneratorTest
    {
        /// <summary>
        ///     Tests that the generated catalog exposes backend kinds.
        /// </summary>
        [Fact]
        public void GraphicsBackendCatalog_ShouldExposeBackendKinds()
        {
            Assert.Contains("OpenGl", GraphicsBackendCatalog.BackendKindNames);
            Assert.Contains("Software", GraphicsBackendCatalog.BackendKindNames);
            int openGlIndex = Array.IndexOf(GraphicsBackendCatalog.BackendKindNames, "OpenGl");
            Assert.True(openGlIndex >= 0);
            Assert.Equal((int)GraphicsBackendKind.OpenGl, GraphicsBackendCatalog.BackendKindValues[openGlIndex]);
        }

        /// <summary>
        ///     Tests that the generated catalog discovers backend implementations.
        /// </summary>
        [Fact]
        public void GraphicsBackendCatalog_ShouldDiscoverBackendImplementations()
        {
            Assert.Contains(GraphicsBackendCatalog.BackendTypeNames, name => name.EndsWith("CatalogTestBackend", StringComparison.Ordinal));
        }
    }

    /// <summary>
    ///     Minimal graphics backend used to verify catalog generation.
    /// </summary>
    internal sealed class CatalogTestBackend : IGraphicsBackend
    {
        /// <summary>
        ///     Gets the backend identifier.
        /// </summary>
        public string Id => "catalog-test";

        /// <summary>
        ///     Gets the backend display name.
        /// </summary>
        public string DisplayName => "Catalog Test";

        /// <summary>
        ///     Gets the backend kind.
        /// </summary>
        public GraphicsBackendKind Kind => GraphicsBackendKind.Software;

        /// <summary>
        ///     Gets the backend description.
        /// </summary>
        public string Description => "Test backend";

        /// <summary>
        ///     Gets a value indicating whether the backend is available.
        /// </summary>
        public bool IsAvailable => true;

        /// <summary>
        ///     Gets the backend status message.
        /// </summary>
        public string StatusMessage => "Available";

        /// <summary>
        ///     Gets the backend priority.
        /// </summary>
        public int Priority => 0;

        /// <summary>
        ///     Creates a backend session.
        /// </summary>
        /// <returns>Always null for the test backend.</returns>
        public IGraphicsSession CreateSession() => null;
    }
}
