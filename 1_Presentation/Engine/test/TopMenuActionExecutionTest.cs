// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:TopMenuActionExecutionTest.cs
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
using Alis.App.Engine.Menus;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Verifies the exception paths and known-action forwarding of
    ///     <see cref="TopMenuAction.ExecuteMenuAction" />.
    /// </summary>
    public class TopMenuActionExecutionTest
    {
        /// <summary>
        ///     Preferences opens the Settings tool window without throwing even without a space work.
        /// </summary>
        [Fact]
        public void ExecuteMenuAction_WhenActionIsPreferences_DoesNotThrow()
        {
            Exception exception = Record.Exception(() => TopMenuAction.ExecuteMenuAction("Preferences"));

            Assert.Null(exception);
        }

        /// <summary>
        ///     Quit Alis requests the host loop to exit cleanly.
        /// </summary>
        [Fact]
        public void ExecuteMenuAction_WhenActionIsQuitAlis_RequestsExit()
        {
            Alis.App.Engine.Core.SpaceWork spaceWork = new Alis.App.Engine.Core.SpaceWork();
            TopMenuAction.SetSpaceWork(spaceWork);
            try
            {
                TopMenuAction.ExecuteMenuAction("Quit Alis");

                Assert.True(spaceWork.QuitRequested);
                Assert.False(spaceWork.IsRunning);
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
            }
        }

        /// <summary>
        ///     Tests that execute menu action when action is new scene throws not supported exception
        /// </summary>
        [Fact]
        public void ExecuteMenuAction_WhenActionIsNewScene_WithEditor_CreatesNewScene()
        {
            Alis.App.Engine.Core.SpaceWork spaceWork = new Alis.App.Engine.Core.SpaceWork();
            TopMenuAction.SetSpaceWork(spaceWork);

            try
            {
                TopMenuAction.ExecuteMenuAction("New Scene");

                Assert.Equal("New Scene", spaceWork.Editor.Scene.Name);
                Assert.Empty(spaceWork.Editor.Scene.Objects);
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
            }
        }
    }
}
