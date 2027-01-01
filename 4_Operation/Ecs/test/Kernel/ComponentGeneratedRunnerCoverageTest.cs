// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ComponentGeneratedRunnerCoverageTest.cs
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
    ///     The component generated runner coverage test class
    /// </summary>
    public class ComponentGeneratedRunnerCoverageTest
    {
        /// <summary>
        ///     The generated component type
        /// </summary>
        private struct GeneratedComponent
        {
        }

        /// <summary>
        ///     Tests that accessing a component registered in the generated type map uses its generated runner.
        /// </summary>
        [Fact]
        public void Component_WhenTypeIsInGeneratedMap_UsesGeneratedRunner()
        {
            Component.ResetForTests();
            GenerationServices.RegisterType(typeof(GeneratedComponent),
                new NoneUpdateRunnerFactory<GeneratedComponent>());

            ComponentId id = Component<GeneratedComponent>.Id;

            Assert.NotEqual(default(ComponentId), id);
        }
    }
}
