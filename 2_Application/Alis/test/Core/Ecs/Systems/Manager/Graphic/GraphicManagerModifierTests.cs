//  --------------------------------------------------------------------------
//  File:GraphicManagerModifierTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Fluent.Components;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Components;
using Alis.Core.Ecs.Systems.Configuration;
using Alis.Core.Ecs.Systems.Manager.Graphic;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.Platforms.Osx;
using Xunit;

namespace Alis.Test.Core.Ecs.Systems.Manager.Graphic
{
    /// <summary>Tests keyboard modifier reporting for key events and macOS flag mapping.</summary>
    public class GraphicManagerModifierTests
    {
        /// <summary>KeyEventInfo exposes the modifier flags as convenience booleans.</summary>
        [Fact]
        public void ShouldExposeModifierFlagsWhenConstructedWithModifiers()
        {
            KeyEventInfo info = new KeyEventInfo(ConsoleKey.A, DateTime.UnixEpoch, TimeSpan.Zero, KeyModifiers.Shift | KeyModifiers.Alt);

            Assert.True(info.Shift);
            Assert.False(info.Control);
            Assert.True(info.Alt);
        }

        /// <summary>GraphicManager forwards modifiers to press, hold and release handlers.</summary>
        [Fact]
        public void ShouldForwardModifiersToKeyHandlersWhenComponentListens()
        {
            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene();
            Context context = new Context(new Setting());
            context.SceneManager.AddScene(scene);
            context.SceneManager.CurrentWorld = scene;
            GraphicManager manager = new GraphicManager(context);
            SpyComponent spy = new SpyComponent();
            GameObject go = scene.Create();
            go.Add(new Info { Name = "listener" });
            go.Add(spy);
            DateTime now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            KeyModifiers modifiers = KeyModifiers.Shift | KeyModifiers.Control;

            manager.ProcessKeyEventForComponent(typeof(SpyComponent), go, new HashSet<ConsoleKey> { ConsoleKey.A },
                new HashSet<ConsoleKey> { ConsoleKey.B }, new HashSet<ConsoleKey> { ConsoleKey.C }, now, modifiers);

            Assert.NotNull(spy.Pressed);
            Assert.True(spy.Pressed.Value.Shift);
            Assert.True(spy.Pressed.Value.Control);
            Assert.False(spy.Pressed.Value.Alt);
            Assert.Equal(modifiers, spy.Held.Value.Modifiers);
            Assert.Equal(modifiers, spy.Released.Value.Modifiers);
        }

        /// <summary>ProcessKeyEventComponents forwards the context's current modifiers to listeners.</summary>
        [Fact]
        public void ShouldForwardContextModifiersWhenProcessingComponentEvents()
        {
            Alis.Core.Ecs.Scene scene = new Alis.Core.Ecs.Scene();
            Context context = new Context(new Setting());
            context.SceneManager.AddScene(scene);
            context.SceneManager.CurrentWorld = scene;
            context.Modifiers = KeyModifiers.Alt | KeyModifiers.Shift;
            GraphicManager manager = new GraphicManager(context);
            SpyComponent spy = new SpyComponent();
            GameObject go = scene.Create();
            go.Add(new Info { Name = "alt-listener" });
            go.Add(spy);

            manager.ProcessKeyEventComponents(new HashSet<ConsoleKey> { ConsoleKey.A }, new HashSet<ConsoleKey>(),
                new HashSet<ConsoleKey>(), new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

            Assert.NotNull(spy.Pressed);
            Assert.True(spy.Pressed.Value.Alt);
            Assert.True(spy.Pressed.Value.Shift);
            Assert.False(spy.Pressed.Value.Control);
        }

        /// <summary>macOS modifier flags map to Shift, Control and Alt regardless of unrelated bits.</summary>
        [Fact]
        public void ShouldMapMacModifierFlagsWhenParsingNativeFlags()
        {
            const ulong shift = 1UL << 17;
            const ulong control = 1UL << 18;
            const ulong option = 1UL << 19;
            const ulong command = 1UL << 20;
            const ulong capsLock = 1UL << 16;

            Assert.Equal(KeyModifiers.None, MacNativePlatform.ModifiersFromFlags(capsLock));
            Assert.Equal(KeyModifiers.Shift, MacNativePlatform.ModifiersFromFlags(shift | capsLock));
            Assert.Equal(KeyModifiers.Control | KeyModifiers.Alt, MacNativePlatform.ModifiersFromFlags(control | option));
            Assert.Equal(KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Alt,
                MacNativePlatform.ModifiersFromFlags(shift | control | option));
            Assert.Equal(KeyModifiers.Super, MacNativePlatform.ModifiersFromFlags(command));
        }

        /// <summary>
        /// The spy component class
        /// </summary>
        /// <seealso cref="IOnPressKey"/>
        /// <seealso cref="IOnHoldKey"/>
        /// <seealso cref="IOnReleaseKey"/>
        private sealed class SpyComponent : IOnPressKey, IOnHoldKey, IOnReleaseKey
        {
            /// <summary>
            /// The pressed
            /// </summary>
            public KeyEventInfo? Pressed;
            /// <summary>
            /// The held
            /// </summary>
            public KeyEventInfo? Held;
            /// <summary>
            /// The released
            /// </summary>
            public KeyEventInfo? Released;

            /// <summary>
            /// Ons the press key using the specified key event info
            /// </summary>
            /// <param name="keyEventInfo">The key event info</param>
            public void OnPressKey(KeyEventInfo keyEventInfo) => Pressed = keyEventInfo;
            /// <summary>
            /// Ons the hold key using the specified key event info
            /// </summary>
            /// <param name="keyEventInfo">The key event info</param>
            public void OnHoldKey(KeyEventInfo keyEventInfo) => Held = keyEventInfo;
            /// <summary>
            /// Ons the release key using the specified key event info
            /// </summary>
            /// <param name="keyEventInfo">The key event info</param>
            public void OnReleaseKey(KeyEventInfo keyEventInfo) => Released = keyEventInfo;
        }
    }
}
