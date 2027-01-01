// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SceneManagerWhitespaceCoverageTests.cs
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

using Alis.Core.Ecs.Systems.Manager.Scene;
using Alis.Core.Ecs.Systems.Scope;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Scene
{
    /// <summary>
    ///     The scene manager whitespace coverage tests class
    /// </summary>
    public class SceneManagerWhitespaceCoverageTests
    {
        /// <summary>
        ///     Tests that whitespace scene names are ignored when loading and finding scenes.
        /// </summary>
        [Fact]
        public void LoadAndFindScene_WithWhitespace_ReturnsWithoutMatching()
        {
            Context context = new Context();
            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene { Name = "Main" };
            SceneManager manager = new SceneManager(context);
            manager.AddScene(scene);
            manager.CurrentWorld = scene;

            manager.LoadScene("   ");

            Assert.Same(scene, manager.CurrentWorld);
            Assert.Null(manager.FindScene("   "));
        }
    }
}
