// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:GraphicManagerOnDrawPreviewTest.cs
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
using System.Runtime.InteropServices;
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Configuration.Graphic;
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.OpenGL;
using Alis.Core.Graphic.OpenGL.Delegates;
using Alis.Core.Graphic.OpenGL.Enums;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Graphic
{
    /// <summary>
    ///     Tests for GraphicManager.OnDraw preview branch execution.
    /// </summary>
    public class GraphicManagerOnDrawPreviewTest : IDisposable
    {
        /// <summary>
        ///     The fake clear color delegate reference.
        /// </summary>
        private static readonly ClearColor FakeClearColorDelegate = FakeClearColor;

        /// <summary>
        ///     The fake clear delegate reference.
        /// </summary>
        private static readonly Clear FakeClearDelegate = FakeClear;

        /// <summary>
        ///     Fake glClearColor.
        /// </summary>
        private static void FakeClearColor(float r, float g, float b, float a)
        {
        }

        /// <summary>
        ///     Fake glClear.
        /// </summary>
        private static void FakeClear(ClearBufferMasks mask)
        {
        }

        /// <summary>
        ///     Resolves fake GL function pointers.
        /// </summary>
        private static IntPtr FakeProcAddress(string name)
        {
            switch (name)
            {
                case "glClearColor": return Marshal.GetFunctionPointerForDelegate(FakeClearColorDelegate);
                case "glClear": return Marshal.GetFunctionPointerForDelegate(FakeClearDelegate);
                default: return IntPtr.Zero;
            }
        }

        /// <summary>
        ///     Resets static GL state.
        /// </summary>
        public void Dispose()
        {
            Gl.Initialize(null);
        }

        /// <summary>
        ///     Tests that OnDraw executes preview path without throwing when preview mode is enabled.
        /// </summary>
        [Fact]
        public void OnDraw_PreviewMode_ExecutesPreviewPath()
        {
            Gl.Initialize(FakeProcAddress);
            Setting setting = new Setting
            {
                Graphic = new GraphicSetting { PreviewMode = true }
            };
            Context context = new Context(setting);
            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene();
            context.SceneManager.AddScene(scene);
            context.SceneManager.CurrentWorld = scene;
            GraphicManager manager = new GraphicManager(context);

            Exception ex = Record.Exception(() => manager.OnDraw());

            Assert.Null(ex);
        }
    }
}
