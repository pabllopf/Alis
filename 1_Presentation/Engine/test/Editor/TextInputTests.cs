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

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Verifies text input widgets accept typed characters, backspace and clicks against a
    ///     real ImGui context.
    /// </summary>
    public class TextInputTests
    {
        private static void RenderFieldWindow(Action render)
        {
            ImGui.SetNextWindowPos(new Vector2F(0, 0));
            ImGui.SetNextWindowSize(new Vector2F(400, 200));
            ImGui.Begin("TextInputTestWindow");
            render();
            ImGui.End();
        }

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

        [NativeImGuiFact]
        public void ImGuiIo_AddInputCharactersUtf8_EmptyOrNull_IsNoOp()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            ImGuiIoPtr io = ImGui.GetIo();
            io.AddInputCharactersUtf8(string.Empty);
            io.AddInputCharactersUtf8(null);
            session.RenderWindow(() => RenderFieldWindow(() => { }));
        }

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

        private static void SetEnginePlatform(Engine engine, INativePlatform platform)
        {
            FieldInfo field = typeof(Engine).GetField("platform", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            field.SetValue(engine, platform);
        }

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

        private class PlainPlatform : INativePlatform
        {
            public HashSet<ConsoleKey> PressedKeys { get; } = new HashSet<ConsoleKey>();

            public bool Initialize(int width, int height, string title) => true;
            public bool Initialize(int width, int height, string title, string iconPath) => true;
            public void ShowWindow() { }
            public void HideWindow() { }
            public void SetTitle(string title) { }
            public void SetSize(int width, int height) { }
            public void MakeContextCurrent() { }
            public void SwapBuffers() { }
            public bool IsWindowVisible() => true;
            public bool PollEvents() => true;
            public void Cleanup() { }
            public int GetWindowWidth() => 800;
            public int GetWindowHeight() => 600;
            public IntPtr GetProcAddress(string procName) => IntPtr.Zero;
            public bool TryGetLastKeyPressed(out ConsoleKey key)
            {
                key = default;
                return false;
            }

            public bool IsKeyDown(ConsoleKey consoleKey) => PressedKeys.Contains(consoleKey);
            public void SetWindowIcon(string iconPath) { }
            public void GetMouseState(out int x, out int y, out bool[] buttons)
            {
                x = 0;
                y = 0;
                buttons = new bool[5];
            }

            public float GetMouseWheel() => 0f;
            public virtual bool TryGetLastInputCharacters(out string chars)
            {
                chars = string.Empty;
                return false;
            }

            public int GetWindowPositionX() => 0;
            public int GetWindowPositionY() => 0;
            public void GetWindowMetrics(out int winX, out int winY, out int winW, out int winH, out int fbW, out int fbH)
            {
                winX = 0;
                winY = 0;
                winW = 800;
                winH = 600;
                fbW = 800;
                fbH = 600;
            }

            public void GetMousePositionInView(out float x, out float y)
            {
                x = 0;
                y = 0;
            }
        }

        private class StubPlatform : PlainPlatform, IModifierKeySource
        {
            public KeyModifiers Modifiers { get; set; }
            public string NextInputCharacters { get; set; }
            public KeyModifiers GetModifiers() => Modifiers;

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

        private sealed class TransitionPlatform : StubPlatform, IKeyTransitionSource, IMouseButtonTransitionSource
        {
            private readonly Queue<KeyValuePair<ConsoleKey, bool>> _keys = new Queue<KeyValuePair<ConsoleKey, bool>>();
            private readonly Queue<KeyValuePair<int, bool>> _buttons = new Queue<KeyValuePair<int, bool>>();

            public void EnqueueKey(ConsoleKey key, bool down) => _keys.Enqueue(new KeyValuePair<ConsoleKey, bool>(key, down));
            public void EnqueueButton(int button, bool down) => _buttons.Enqueue(new KeyValuePair<int, bool>(button, down));
            public int PendingKeys => _keys.Count;
            public int PendingButtons => _buttons.Count;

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
