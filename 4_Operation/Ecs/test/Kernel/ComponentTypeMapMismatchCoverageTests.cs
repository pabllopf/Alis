// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ComponentTypeMapMismatchCoverageTests.cs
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

using Alis.Core.Ecs.Kernel;
using Alis.Core.Ecs.Updating;
using Alis.Core.Ecs.Updating.Runners;
using Xunit;

namespace Alis.Core.Ecs.Test.Kernel
{
    /// <summary>
    ///     Covers component initialization when the generated type map contains a mismatched runner factory.
    /// </summary>
    public class ComponentTypeMapMismatchCoverageTests
    {
        /// <summary>
        ///     Component under test.
        /// </summary>
        private struct MismatchComponent
        {
            /// <summary>
            ///     Gets or sets a sample value.
            /// </summary>
            public int Value { get; set; }
        }

        /// <summary>
        ///     Unrelated component used to create a mismatched factory type.
        /// </summary>
        private struct OtherComponent
        {
        }

        /// <summary>
        ///     Verifies a mismatched generated factory falls back to a default runner while storage still works.
        /// </summary>
        [Fact]
        public void Component_WhenGeneratedFactoryTypeDoesNotMatch_FallsBackAndStoresComponent()
        {
            Component.ResetForTests();
            try
            {
                GenerationServices.RegisterType(typeof(MismatchComponent),
                    new NoneUpdateRunnerFactory<OtherComponent>());

                ComponentId id = Component<MismatchComponent>.Id;
                var storage = Component<MismatchComponent>.CreateInstance(2);
                MismatchComponent value = new MismatchComponent { Value = 7 };
                ComponentHandle handle = Component<MismatchComponent>.StoreComponent(in value);
                try
                {
                    Assert.NotEqual(default(ComponentId), id);
                    Assert.NotNull(storage);
                    Assert.Equal(id, handle.ComponentId);
                    Assert.Equal(7, handle.Retrieve<MismatchComponent>().Value);
                }
                finally
                {
                    handle.Dispose();
                }
            }
            finally
            {
                Component.ResetForTests();
            }
        }
    }
}
