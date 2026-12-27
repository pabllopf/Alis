// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ImmediateModeGameTest.cs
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
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Fluent.Components;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Configuration.Graphic;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Test.Core.Ecs.Components.Ui
{
    /// <summary>
    ///     Verifies the reusable immediate-mode game lifecycle base class.
    /// </summary>
    public partial class ImmediateModeGameTest
    {
        /// <summary>
        ///     Tests startup, input routing, update, delta clamping and viewport transformation.
        /// </summary>
        [Fact]
        public void ImmediateModeGame_ShouldDriveLifecycleAndViewport()
        {
            Setting setting = new Setting
            {
                Graphic = new GraphicSetting { WindowSize = new Vector2F(640f, 480f) }
            };
            Context context = new Context(setting);
            TestImmediateGame game = new TestImmediateGame { Context = context };
            IOnStart start = game;
            IOnUpdate update = game;
            IOnPressKey press = game;
            IOnHoldKey hold = game;
            IOnReleaseKey release = game;

            start.OnStart(default(GameObject));
            Assert.True(game.Started);
            Assert.Equal(0.5f, game.CurrentViewport.Scale, 4);

            press.OnPressKey(new KeyEventInfo(ConsoleKey.Spacebar, DateTime.UtcNow, TimeSpan.Zero));
            hold.OnHoldKey(new KeyEventInfo(ConsoleKey.A, DateTime.UtcNow, TimeSpan.Zero));
            release.OnReleaseKey(new KeyEventInfo(ConsoleKey.A, DateTime.UtcNow, TimeSpan.Zero));
            Assert.Equal(ConsoleKey.Spacebar, game.LastPressed);
            Assert.Equal(ConsoleKey.A, game.LastHeld);
            Assert.Equal(ConsoleKey.A, game.LastReleased);

            context.TimeManager.DeltaTime = 1.0f;
            update.OnUpdate(default(GameObject));
            Assert.Equal(ImmediateModeGame.MaxDeltaTime, game.LastDelta, 4);
            Assert.Single(context.Ui.Rects);
            Assert.Equal(0f, context.Ui.Rects[0].X, 4);
            Assert.Equal(60f, context.Ui.Rects[0].Y, 4);
            Assert.Equal(50f, context.Ui.Rects[0].Width, 4);
            Assert.Equal(25f, context.Ui.Rects[0].Height, 4);
        }

        /// <summary>
        ///     Minimal concrete game used by the lifecycle tests.
        /// </summary>
        private sealed partial class TestImmediateGame : ImmediateModeGame
        {
            /// <summary>Gets whether the start hook ran.</summary>
            public bool Started { get; private set; }

            /// <summary>Gets the last pressed key.</summary>
            public ConsoleKey LastPressed { get; private set; }

            /// <summary>Gets the last held key.</summary>
            public ConsoleKey LastHeld { get; private set; }

            /// <summary>Gets the last released key.</summary>
            public ConsoleKey LastReleased { get; private set; }

            /// <summary>Gets the last update delta.</summary>
            public float LastDelta { get; private set; }

            /// <summary>Gets the latest viewport.</summary>
            public UiViewport CurrentViewport { get; private set; }

            /// <summary>Records startup and the resolved viewport.</summary>
            protected override void OnGameStart()
            {
                Started = true;
                CurrentViewport = Viewport;
            }

            /// <summary>Records the delta time.</summary>
            /// <param name="deltaTime">Frame delta.</param>
            protected override void UpdateGame(float deltaTime) => LastDelta = deltaTime;

            /// <summary>Queues one logical rectangle at the logical origin.</summary>
            /// <param name="ui">UI batch.</param>
            /// <param name="viewport">Current viewport.</param>
            protected override void DrawGame(UiBatch ui, UiViewport viewport)
            {
                CurrentViewport = viewport;
                ui.Rect(0f, 0f, 100f, 50f, Color.White);
            }

            /// <summary>Records a pressed key.</summary>
            /// <param name="key">Pressed key.</param>
            protected override void OnGameKeyPressed(ConsoleKey key) => LastPressed = key;

            /// <summary>Records a held key.</summary>
            /// <param name="key">Held key.</param>
            protected override void OnGameKeyHeld(ConsoleKey key) => LastHeld = key;

            /// <summary>Records a released key.</summary>
            /// <param name="key">Released key.</param>
            protected override void OnGameKeyReleased(ConsoleKey key) => LastReleased = key;
        }
    }
}
