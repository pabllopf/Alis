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
using System.Text;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Math.Vector;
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

            io.AddInputCharactersUtf8("Hola");
            session.RenderWindow(() => RenderFieldWindow(() => buffer.InputText("##Field", 64)));
            Assert.Equal("Hola", buffer.Text);

            io.AddKeyEvent(ImGuiKey.Backspace, true);
            session.RenderWindow(() => RenderFieldWindow(() => buffer.InputText("##Field", 64)));
            io.AddKeyEvent(ImGuiKey.Backspace, false);
            session.RenderWindow(() => RenderFieldWindow(() => buffer.InputText("##Field", 64)));
            Assert.Equal("Hol", buffer.Text);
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
    }
}
