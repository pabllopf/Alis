// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:TextInputTests.cs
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
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Hub.Sections;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>
    ///     Verifies text input widgets accept typed characters, backspace and clicks against a
    ///     real ImGui context.
    /// </summary>
    public class TextInputTests
    {
        /// <summary>
        /// Renders the field window using the specified render
        /// </summary>
        /// <param name="render">The render</param>
        private static void RenderFieldWindow(Action render)
        {
            ImGui.SetNextWindowPos(new Vector2F(0, 0));
            ImGui.SetNextWindowSize(new Vector2F(400, 200));
            ImGui.Begin("TextInputTestWindow");
            render();
            ImGui.End();
        }

        /// <summary>
        /// Clicks the focus field using the specified session
        /// </summary>
        /// <param name="session">The session</param>
        /// <param name="io">The io</param>
        /// <param name="renderField">The render field</param>
        private static void ClickFocusField(NativeImGuiSession session, ImGuiIoPtr io, Action renderField)
        {
            Vector2F center = default;
            session.RenderWindow(() => RenderFieldWindow(() =>
            {
                renderField();
                Vector2F min = ImGui.GetItemRectMin();
                Vector2F max = ImGui.GetItemRectMax();
                center = new Vector2F((min.X + max.X) * 0.5f, (min.Y + max.Y) * 0.5f);
            }));

            io.AddMousePosEvent(center.X, center.Y);
            io.AddMouseButtonEvent(0, true);
            session.RenderWindow(() => RenderFieldWindow(renderField));
            io.AddMouseButtonEvent(0, false);
            session.RenderWindow(() => RenderFieldWindow(renderField));
        }

        /// <summary>
        /// Uis the text buffer input text accepts characters and backspace
        /// </summary>
        [NativeImGuiFact]
        public void UiTextBuffer_InputText_AcceptsCharactersAndBackspace()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            using UiTextBuffer buffer = new UiTextBuffer(64);

            ClickFocusField(session, io, () => buffer.InputText("##Field", 64));

            io.AddInputCharactersUtf8("Hello");
            session.RenderWindow(() => RenderFieldWindow(() => buffer.InputText("##Field", 64)));
            Assert.Equal("Hello", buffer.Text);

            io.AddKeyEvent(ImGuiKey.Backspace, true);
            session.RenderWindow(() => RenderFieldWindow(() => buffer.InputText("##Field", 64)));
            io.AddKeyEvent(ImGuiKey.Backspace, false);
            session.RenderWindow(() => RenderFieldWindow(() => buffer.InputText("##Field", 64)));
            Assert.Equal("Hell", buffer.Text);
        }

        /// <summary>
        /// Uis the text buffer input text click focus accepts typing
        /// </summary>
        [NativeImGuiFact]
        public void UiTextBuffer_InputText_ClickFocus_AcceptsTyping()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            using UiTextBuffer buffer = new UiTextBuffer(64);

            ClickFocusField(session, io, () => buffer.InputText("##ClickField", 64));

            io.AddInputCharactersUtf8("abc");
            session.RenderWindow(() => RenderFieldWindow(() => buffer.InputText("##ClickField", 64)));
            Assert.Equal("abc", buffer.Text);
        }

        /// <summary>
        /// Ims the gui input text ref string persists typed characters
        /// </summary>
        [NativeImGuiFact]
        public void ImGui_InputTextRefString_PersistsTypedCharacters()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            string value = string.Empty;

            ClickFocusField(session, io, () => ImGui.InputText("##RefField", ref value, 64));

            io.AddInputCharactersUtf8("Alis");
            session.RenderWindow(() => RenderFieldWindow(() => ImGui.InputText("##RefField", ref value, 64)));
            Assert.Equal("Alis", value);
        }

        /// <summary>
        /// Ims the gui input text byte array persists typed characters
        /// </summary>
        [NativeImGuiFact]
        public void ImGui_InputTextByteArray_PersistsTypedCharacters()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            byte[] buffer = new byte[64];

            ClickFocusField(session, io, () => ImGui.InputText("##ByteField", buffer, (uint)buffer.Length));

            io.AddInputCharactersUtf8("Utf8");
            session.RenderWindow(() => RenderFieldWindow(() => ImGui.InputText("##ByteField", buffer, (uint)buffer.Length)));
            Assert.Equal("Utf8", Encoding.UTF8.GetString(buffer).TrimEnd('\0'));
        }

        /// <summary>
        /// Ims the gui input text multiline ref string persists typed characters
        /// </summary>
        [NativeImGuiFact]
        public void ImGui_InputTextMultilineRefString_PersistsTypedCharacters()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            string value = "line";

            ClickFocusField(session, io, () => ImGui.InputTextMultiline("##MultiField", ref value, 64, new Vector2F(200, 50)));

            io.AddInputCharactersUtf8("!");
            session.RenderWindow(() => RenderFieldWindow(() => ImGui.InputTextMultiline("##MultiField", ref value, 64, new Vector2F(200, 50))));
            Assert.Equal("line!", value);
        }
        /// <summary>
        /// Ims the gui input text with hint ref string persists typed characters
        /// </summary>
        [NativeImGuiFact]
        public void ImGui_InputTextWithHintRefString_PersistsTypedCharacters()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            string value = string.Empty;

            ClickFocusField(session, io, () => ImGui.InputTextWithHint("##HintField", "hint", ref value, 64));

            io.AddInputCharactersUtf8("Hinted");
            session.RenderWindow(() => RenderFieldWindow(() => ImGui.InputTextWithHint("##HintField", "hint", ref value, 64)));
            Assert.Equal("Hinted", value);
        }

        /// <summary>
        /// Ims the gui io add input characters utf 8 empty or null is no op
        /// </summary>
        [NativeImGuiFact]
        public void ImGuiIo_AddInputCharactersUtf8_EmptyOrNull_IsNoOp()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            io.AddInputCharactersUtf8(string.Empty);
            io.AddInputCharactersUtf8(null);
            session.RenderWindow(() => RenderFieldWindow(() => { }));
        }

        /// <summary>
        /// Projectses the section search field syncs search query into buffer
        /// </summary>
        [NativeImGuiFact]
        public void ProjectsSection_SearchField_SyncsSearchQueryIntoBuffer()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            ProjectsSection section = new ProjectsSection(spaceWork);
            section.searchQuery = "abc";

            session.RenderWindow(() =>
            {
                ImGui.Begin("ProjectsTest");
                section.OnRender(1f);
                ImGui.End();
            });

            FieldInfo searchField = typeof(ProjectsSection).GetField("_searchBuffer", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(searchField);
            UiTextBuffer searchBuffer = (UiTextBuffer) searchField.GetValue(section);
            Assert.Equal("abc", searchBuffer.Text);

            session.RenderWindow(() =>
            {
                ImGui.Begin("ProjectsTest");
                section.OnRender(1f);
                ImGui.End();
            });
            Assert.Equal("abc", searchBuffer.Text);

            section.searchQuery = "xyz";
            session.RenderWindow(() =>
            {
                ImGui.Begin("ProjectsTest");
                section.OnRender(1f);
                ImGui.End();
            });
            Assert.Equal("xyz", searchBuffer.Text);
        }

        /// <summary>
        /// Learns the section documentation search persists query buffer
        /// </summary>
        [NativeImGuiFact]
        public void LearnSection_DocumentationSearch_PersistsQueryBuffer()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            LearnSection section = new LearnSection(spaceWork);
            FieldInfo searchField = typeof(LearnSection).GetField("_documentationSearchBuffer", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(searchField);
            UiTextBuffer searchBuffer = (UiTextBuffer) searchField.GetValue(section);
            searchBuffer.Write("docs");
            MethodInfo display = typeof(LearnSection).GetMethod("DisplayDocumentation", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(display);

            session.RenderWindow(() =>
            {
                ImGui.Begin("LearnTest");
                display.Invoke(section, null);
                ImGui.End();
            });
            session.RenderWindow(() =>
            {
                ImGui.Begin("LearnTest");
                display.Invoke(section, null);
                ImGui.End();
            });

            Assert.Equal("docs", searchBuffer.Text);
        }

        /// <summary>
        /// Sets the engine platform using the specified engine
        /// </summary>
        /// <param name="engine">The engine</param>
        /// <param name="platform">The platform</param>
        private static void SetEnginePlatform(Engine engine, INativePlatform platform)
        {
            FieldInfo field = typeof(Engine).GetField("platform", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            field.SetValue(engine, platform);
        }

        /// <summary>
        /// Engines the process key with imgui sends current keys and modifiers
        /// </summary>
        [NativeImGuiFact]
        public void Engine_ProcessKeyWithImgui_SendsCurrentKeysAndModifiers()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            Engine engine = new Engine();
            engine._spaceWork.io = io;
            StubPlatform platform = new StubPlatform
            {
                Modifiers = KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Alt
            };
            platform.PressedKeys.Add(ConsoleKey.LeftWindows);
            platform.PressedKeys.Add(ConsoleKey.Divide);
            SetEnginePlatform(engine, platform);

            engine.ProcessKeyWithImgui();
            session.BeginFrame();

            Assert.True(ImGui.IsKeyDown(ImGuiKey.LeftShift));
            Assert.True(ImGui.IsKeyDown(ImGuiKey.LeftCtrl));
            Assert.True(ImGui.IsKeyDown(ImGuiKey.LeftAlt));
            Assert.True(ImGui.IsKeyDown(ImGuiKey.LeftSuper));
            Assert.True(ImGui.IsKeyDown(ImGuiKey.KeypadDivide));
            Assert.False(ImGui.IsKeyDown(ImGuiKey.KeypadDecimal));
            session.RenderFrame();
        }

        /// <summary>
        /// Engines the process key with imgui without modifier source leaves modifiers released
        /// </summary>
        [NativeImGuiFact]
        public void Engine_ProcessKeyWithImgui_WithoutModifierSource_LeavesModifiersReleased()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            Engine engine = new Engine();
            engine._spaceWork.io = io;
            PlainPlatform platform = new PlainPlatform();
            platform.PressedKeys.Add(ConsoleKey.A);
            SetEnginePlatform(engine, platform);

            engine.ProcessKeyWithImgui();
            session.BeginFrame();

            Assert.False(ImGui.IsKeyDown(ImGuiKey.LeftShift));
            Assert.False(ImGui.IsKeyDown(ImGuiKey.LeftCtrl));
            Assert.False(ImGui.IsKeyDown(ImGuiKey.LeftAlt));
            Assert.True(ImGui.IsKeyDown(ImGuiKey.A));
            session.RenderFrame();
        }

        /// <summary>
        /// Engines the process pending input sends characters to focused field
        /// </summary>
        [NativeImGuiFact]
        public void Engine_ProcessPendingInput_SendsCharactersToFocusedField()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            Engine engine = new Engine();
            engine._spaceWork.io = io;
            StubPlatform platform = new StubPlatform();
            SetEnginePlatform(engine, platform);
            using UiTextBuffer buffer = new UiTextBuffer(64);

            ClickFocusField(session, io, () => buffer.InputText("##EngineField", 64));

            platform.NextInputCharacters = "Hello";
            engine.ProcessPendingInput();
            session.RenderWindow(() => RenderFieldWindow(() => buffer.InputText("##EngineField", 64)));
            Assert.Equal("Hello", buffer.Text);

            engine.ProcessPendingInput();
            session.RenderWindow(() => RenderFieldWindow(() => buffer.InputText("##EngineField", 64)));
            Assert.Equal("Hello", buffer.Text);
        }

        /// <summary>
        /// The plain platform class
        /// </summary>
        /// <seealso cref="INativePlatform"/>
        private class PlainPlatform : INativePlatform
        {
            /// <summary>
            /// Gets the value of the pressed keys
            /// </summary>
            public HashSet<ConsoleKey> PressedKeys { get; } = new HashSet<ConsoleKey>();

            /// <summary>
            /// Initializes the width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            /// <param name="title">The title</param>
            /// <returns>The bool</returns>
            public bool Initialize(int width, int height, string title) => true;
            /// <summary>
            /// Initializes the width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            /// <param name="title">The title</param>
            /// <param name="iconPath">The icon path</param>
            /// <returns>The bool</returns>
            public bool Initialize(int width, int height, string title, string iconPath) => true;
            /// <summary>
            /// Shows the window
            /// </summary>
            public void ShowWindow() { }
            /// <summary>
            /// Hides the window
            /// </summary>
            public void HideWindow() { }
            /// <summary>
            /// Sets the title using the specified title
            /// </summary>
            /// <param name="title">The title</param>
            public void SetTitle(string title) { }
            /// <summary>
            /// Sets the size using the specified width
            /// </summary>
            /// <param name="width">The width</param>
            /// <param name="height">The height</param>
            public void SetSize(int width, int height) { }
            /// <summary>
            /// Makes the context current
            /// </summary>
            public void MakeContextCurrent() { }
            /// <summary>
            /// Swaps the buffers
            /// </summary>
            public void SwapBuffers() { }
            /// <summary>
            /// Ises the window visible
            /// </summary>
            /// <returns>The bool</returns>
            public bool IsWindowVisible() => true;
            /// <summary>
            /// Polls the events
            /// </summary>
            /// <returns>The bool</returns>
            public bool PollEvents() => true;
            /// <summary>
            /// Cleanups this instance
            /// </summary>
            public void Cleanup() { }
            /// <summary>
            /// Gets the window width
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowWidth() => 800;
            /// <summary>
            /// Gets the window height
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowHeight() => 600;
            /// <summary>
            /// Gets the proc address using the specified proc name
            /// </summary>
            /// <param name="procName">The proc name</param>
            /// <returns>The int ptr</returns>
            public IntPtr GetProcAddress(string procName) => IntPtr.Zero;
            /// <summary>
            /// Tries the get last key pressed using the specified key
            /// </summary>
            /// <param name="key">The key</param>
            /// <returns>The bool</returns>
            public bool TryGetLastKeyPressed(out ConsoleKey key)
            {
                key = default;
                return false;
            }

            /// <summary>
            /// Ises the key down using the specified console key
            /// </summary>
            /// <param name="consoleKey">The console key</param>
            /// <returns>The bool</returns>
            public bool IsKeyDown(ConsoleKey consoleKey) => PressedKeys.Contains(consoleKey);
            /// <summary>
            /// Sets the window icon using the specified icon path
            /// </summary>
            /// <param name="iconPath">The icon path</param>
            public void SetWindowIcon(string iconPath) { }
            /// <summary>
            /// Gets the mouse state using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            /// <param name="buttons">The buttons</param>
            public void GetMouseState(out int x, out int y, out bool[] buttons)
            {
                x = 0;
                y = 0;
                buttons = new bool[5];
            }

            /// <summary>
            /// Gets the mouse wheel
            /// </summary>
            /// <returns>The float</returns>
            public float GetMouseWheel() => 0f;
            /// <summary>
            /// Tries the get last input characters using the specified chars
            /// </summary>
            /// <param name="chars">The chars</param>
            /// <returns>The bool</returns>
            public virtual bool TryGetLastInputCharacters(out string chars)
            {
                chars = string.Empty;
                return false;
            }

            /// <summary>
            /// Gets the window position x
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowPositionX() => 0;
            /// <summary>
            /// Gets the window position y
            /// </summary>
            /// <returns>The int</returns>
            public int GetWindowPositionY() => 0;
            /// <summary>
            /// Gets the window metrics using the specified win x
            /// </summary>
            /// <param name="winX">The win</param>
            /// <param name="winY">The win</param>
            /// <param name="winW">The win</param>
            /// <param name="winH">The win</param>
            /// <param name="fbW">The fb</param>
            /// <param name="fbH">The fb</param>
            public void GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH)
            {
                winX = 0;
                winY = 0;
                winW = 800;
                winH = 600;
                fbW = 800;
                fbH = 600;
            }

            /// <summary>
            /// Gets the mouse position in view using the specified x
            /// </summary>
            /// <param name="x">The </param>
            /// <param name="y">The </param>
            public void GetMousePositionInView(out float x, out float y)
            {
                x = 0;
                y = 0;
            }
        }

        /// <summary>
        /// The stub platform class
        /// </summary>
        /// <seealso cref="PlainPlatform"/>
        /// <seealso cref="IModifierKeySource"/>
        private class StubPlatform : PlainPlatform, IModifierKeySource
        {
            /// <summary>
            /// Gets or sets the value of the modifiers
            /// </summary>
            public KeyModifiers Modifiers { get; set; }
            /// <summary>
            /// Gets or sets the value of the next input characters
            /// </summary>
            public string NextInputCharacters { get; set; }
            /// <summary>
            /// Gets the modifiers
            /// </summary>
            /// <returns>The key modifiers</returns>
            public KeyModifiers GetModifiers() => Modifiers;

            /// <summary>
            /// Tries the get last input characters using the specified chars
            /// </summary>
            /// <param name="chars">The chars</param>
            /// <returns>The bool</returns>
            public override bool TryGetLastInputCharacters(out string chars)
            {
                if (NextInputCharacters != null)
                {
                    chars = NextInputCharacters;
                    NextInputCharacters = null;
                    return true;
                }

                chars = string.Empty;
                return false;
            }
        }

        /// <summary>
        /// The transition platform class
        /// </summary>
        /// <seealso cref="StubPlatform"/>
        /// <seealso cref="IKeyTransitionSource"/>
        /// <seealso cref="IMouseButtonTransitionSource"/>
        private sealed class TransitionPlatform : StubPlatform, IKeyTransitionSource, IMouseButtonTransitionSource
        {
            /// <summary>
            /// The console key
            /// </summary>
            private readonly Queue<KeyValuePair<ConsoleKey, bool>> _keys = new Queue<KeyValuePair<ConsoleKey, bool>>();
            /// <summary>
            /// The key value pair
            /// </summary>
            private readonly Queue<KeyValuePair<int, bool>> _buttons = new Queue<KeyValuePair<int, bool>>();

            /// <summary>
            /// Enqueues the key using the specified key
            /// </summary>
            /// <param name="key">The key</param>
            /// <param name="down">The down</param>
            public void EnqueueKey(ConsoleKey key, bool down) => _keys.Enqueue(new KeyValuePair<ConsoleKey, bool>(key, down));
            /// <summary>
            /// Enqueues the button using the specified button
            /// </summary>
            /// <param name="button">The button</param>
            /// <param name="down">The down</param>
            public void EnqueueButton(int button, bool down) => _buttons.Enqueue(new KeyValuePair<int, bool>(button, down));
            /// <summary>
            /// Gets the value of the pending keys
            /// </summary>
            public int PendingKeys => _keys.Count;
            /// <summary>
            /// Gets the value of the pending buttons
            /// </summary>
            public int PendingButtons => _buttons.Count;

            /// <summary>
            /// Tries the dequeue key transition using the specified key
            /// </summary>
            /// <param name="key">The key</param>
            /// <param name="down">The down</param>
            /// <returns>The bool</returns>
            public bool TryDequeueKeyTransition(out ConsoleKey key, out bool down)
            {
                if (_keys.Count > 0)
                {
                    KeyValuePair<ConsoleKey, bool> transition = _keys.Dequeue();
                    key = transition.Key;
                    down = transition.Value;
                    return true;
                }

                key = default;
                down = false;
                return false;
            }

            /// <summary>
            /// Tries the dequeue mouse button transition using the specified button
            /// </summary>
            /// <param name="button">The button</param>
            /// <param name="down">The down</param>
            /// <returns>The bool</returns>
            public bool TryDequeueMouseButtonTransition(out int button, out bool down)
            {
                if (_buttons.Count > 0)
                {
                    KeyValuePair<int, bool> transition = _buttons.Dequeue();
                    button = transition.Key;
                    down = transition.Value;
                    return true;
                }

                button = -1;
                down = false;
                return false;
            }
        }

        /// <summary>
        /// Engines the process key transitions deletes and releases focused text
        /// </summary>
        [NativeImGuiFact]
        public void Engine_ProcessKeyTransitions_DeletesAndReleasesFocusedText()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            Engine engine = new Engine();
            engine._spaceWork.io = io;
            TransitionPlatform platform = new TransitionPlatform();
            SetEnginePlatform(engine, platform);
            using UiTextBuffer buffer = new UiTextBuffer(64);
            Action render = () => buffer.InputText("##TransitionField", 64);
            buffer.Write("abc");
            ClickFocusField(session, io, render);

            platform.EnqueueKey(ConsoleKey.Backspace, true);
            platform.EnqueueKey(ConsoleKey.Backspace, false);
            engine.ProcessKeyWithImgui();
            Assert.Equal(0, platform.PendingKeys);
            session.RenderWindow(() => RenderFieldWindow(render));
            session.RenderWindow(() => RenderFieldWindow(render));
            Assert.Equal("ab", buffer.Text);
        }

        /// <summary>
        /// Engines the update mouse buttons dequeues transitions between frames
        /// </summary>
        [NativeImGuiFact]
        public void Engine_UpdateMouseButtons_DequeuesTransitionsBetweenFrames()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            Engine engine = new Engine();
            engine._spaceWork.io = io;
            TransitionPlatform platform = new TransitionPlatform();
            SetEnginePlatform(engine, platform);

            platform.EnqueueButton(0, true);
            platform.EnqueueButton(0, false);
            engine.UpdateMousePosAndButtons();
            Assert.Equal(0, platform.PendingButtons);
            session.RenderWindow(() => { });
            session.RenderWindow(() => { });
            Assert.False(ImGui.IsMouseDown(ImGuiMouseButton.Left));
        }
    }
}
