// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:SceneNameTests.cs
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

using Alis.Builder.Core.Ecs.Entity;
using Alis.Core.Ecs.Systems.Manager.Scene;
using Alis.Core.Ecs.Systems.Scope;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Scene
{
    /// <summary>
    ///     Verifies logical scene names and name-based scene transitions.
    /// </summary>
    public class SceneNameTests
    {
        /// <summary>
        ///     Tests that SceneBuilder.Name stores the name on the built scene.
        /// </summary>
        [Fact]
        public void SceneBuilder_Name_ShouldAssignSceneName()
        {
            Context context = new Context();
            SceneBuilder builder = new SceneBuilder(context);
            Alis.Core.Ecs.Scene scene = builder.Name("MainMenu").Build();
            Assert.Equal("MainMenu", scene.Name);
        }

        /// <summary>
        ///     Tests that LoadScene resolves scene names case-insensitively.
        /// </summary>
        [Fact]
        public void SceneManager_LoadSceneByName_ShouldSwitchToMatchingScene()
        {
            Context context = new Context();
            Alis.Core.Ecs.Scene first = new Alis.Core.Ecs.Scene { Name = "Menu" };
            Alis.Core.Ecs.Scene second = new Alis.Core.Ecs.Scene { Name = "Game" };
            SceneManager manager = new SceneManager(context);
            manager.AddScene(first);
            manager.AddScene(second);
            manager.CurrentWorld = first;

            Assert.Same(second, manager.FindScene("game"));
            manager.LoadScene("GAME");

            Assert.Same(second, manager.CurrentWorld);
        }

        /// <summary>
        ///     Tests that unknown scene names leave the current scene untouched.
        /// </summary>
        [Fact]
        public void SceneManager_LoadSceneByName_UnknownNameKeepsCurrentWorld()
        {
            Context context = new Context();
            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene { Name = "Menu" };
            SceneManager manager = new SceneManager(context);
            manager.AddScene(scene);
            manager.CurrentWorld = scene;

            manager.LoadScene("Missing");

            Assert.Same(scene, manager.CurrentWorld);
        }
    }
}
