using System;
using System.Collections.Generic;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Immediate-mode C# source editor with line numbers, syntax highlighting, selection,
    ///     clipboard shortcuts, undo/redo, keyboard navigation, auto-indent and auto-closing pairs.
    /// </summary>
    public sealed class CodeEditorView
    {
        /// <summary>Height of one code line in pixels.</summary>
        public const float LineHeight = 20f;

        /// <summary>Width of the line-number gutter in pixels.</summary>
        public const float GutterWidth = 58f;

        /// <summary>
        /// The token document
        /// </summary>
        private CodeEditorDocument _tokenDocument;
        /// <summary>
        /// The token version
        /// </summary>
        private int _tokenVersion = -1;
        /// <summary>
        /// The code token
        /// </summary>
        private List<CodeToken> _tokens = new List<CodeToken>();
        /// <summary>
        /// The scroll
        /// </summary>
        private float _scrollY;
        /// <summary>
        /// The scroll
        /// </summary>
        private float _scrollX;
        /// <summary>
        /// The dragging selection
        /// </summary>
        private bool _draggingSelection;
        /// <summary>
        /// The focus time
        /// </summary>
        private double _focusTime;

        /// <summary>Gets or sets whether the code editor displays line numbers.</summary>
        public static bool ShowLineNumbers { get; private set; } = true;

        /// <summary>Gets or sets whether the code editor applies syntax highlighting colors.</summary>
        public static bool SyntaxHighlighting { get; private set; } = true;

        /// <summary>Gets or sets whether typed brackets and quotes are auto-closed.</summary>
        public static bool AutoClosingPairs { get; private set; } = true;

        /// <summary>Applies persisted code-editor preferences to the global editor renderer.</summary>
        public static void ApplyPreferences(ScenePreferences preferences)
        {
            if (preferences == null)
            {
                return;
            }

            preferences.Normalize();
            ShowLineNumbers = preferences.ShowLineNumbers;
            SyntaxHighlighting = preferences.SyntaxHighlighting;
            AutoClosingPairs = preferences.AutoClosingPairs;
        }

        /// <summary>Returns the active gutter width, collapsing it when line numbers are hidden.</summary>
        private static float Gutter => ShowLineNumbers ? GutterWidth : 0f;

        /// <summary>Gets whether the editor accepts keyboard input.</summary>
        public bool IsFocused { get; set; } = true;

        /// <summary>Gets whether Ctrl/Cmd+S was pressed during the last draw.</summary>
        public bool SaveRequested { get; private set; }

        /// <summary>Gets whether Ctrl/Cmd+F was pressed during the last draw.</summary>
        public bool FindRequested { get; private set; }

        /// <summary>Gets the vertical scroll offset in pixels.</summary>
        public float ScrollY => _scrollY;

        /// <summary>Gets the horizontal scroll offset in pixels.</summary>
        public float ScrollX => _scrollX;

        /// <summary>Focuses the editor and resets the caret blink timer.</summary>
        public void Focus()
        {
            IsFocused = true;
            if (ImGui.GetCurrentContext() != IntPtr.Zero)
            {
                _focusTime = ImGui.GetTime();
            }
        }

        /// <summary>Moves the caret to a character index and scrolls it into view on the next draw.</summary>
        public void GoToPosition(CodeEditorDocument document, int index)
        {
            if (document == null)
            {
                return;
            }

            document.MoveCursor(index);
            EnsureCursorVisible(document, new Vector2F(800f, 400f), MeasureCharWidth());
        }

        /// <summary>Draws the editor widget and processes keyboard and mouse input.</summary>
        public bool Draw(CodeEditorDocument document, Vector2F size)
        {
            SaveRequested = false;
            FindRequested = false;
            if (document == null)
            {
                return false;
            }

            float width = MathF.Max(80f, size.X);
            float height = MathF.Max(LineHeight * 2f, size.Y);
            bool changed = false;
            float charWidth = MeasureCharWidth();

            ImGui.PushStyleColor(ImGuiCol.ChildBg, EditorTheme.Background);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2F(0f, 0f));
            bool open = ImGui.BeginChild("##CodeEditorArea", new Vector2F(width, height), true,
                ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoMove);
            ImGui.PopStyleVar();
            ImGui.PopStyleColor();
            if (!open)
            {
                ImGui.EndChild();
                return false;
            }

            ImGui.SetCursorPos(new Vector2F(0f, 0f));
            ImGui.InvisibleButton("##CodeEditorCanvas", new Vector2F(width, height));
            Vector2F min = ImGui.GetItemRectMin();
            Vector2F max = ImGui.GetItemRectMax();
            ImDrawListPtr drawList = ImGui.GetWindowDrawList();
            bool hovered = ImGui.IsItemHovered();
            ImGuiIoPtr io = ImGui.GetIo();

            if (hovered && MathF.Abs(io.MouseWheel) > 0.001f)
            {
                _scrollY = MathF.Max(0f, _scrollY - (io.MouseWheel * LineHeight * 3f));
            }

            changed |= HandleMouse(document, min, max, charWidth, height);
            if (IsFocused)
            {
                changed |= HandleKeyboard(document, charWidth, height, io);
            }
            else if (ImGui.IsKeyPressed(ImGuiKey.Escape))
            {
                IsFocused = false;
            }

            int visibleLineCount = Math.Max(1, (int) (height / LineHeight) + 2);
            float maxScroll = Math.Max(0f, ((document.LineCount + 2) * LineHeight) - height);
            _scrollY = Math.Clamp(_scrollY, 0f, maxScroll);
            EnsureCursorVisible(document, new Vector2F(width, height), charWidth);

            int firstLine = Math.Max(0, (int) (MathF.Floor(_scrollY / LineHeight)));
            int lastLine = Math.Min(document.LineCount - 1, firstLine + visibleLineCount);
            List<CodeToken> tokens = GetTokens(document);

            drawList.AddRectFilled(min, max, ImGui.GetColorU32(EditorTheme.Background));
            if (ShowLineNumbers)
            {
                drawList.AddRectFilled(min, new Vector2F(min.X + Gutter, max.Y), ImGui.GetColorU32(EditorTheme.Panel));
            }

            int cursorLine = document.GetLineIndexAt(document.CursorIndex);
            if (cursorLine >= firstLine && cursorLine <= lastLine)
            {
                float activeY = min.Y + (cursorLine * LineHeight) - _scrollY;
                drawList.AddRectFilled(new Vector2F(min.X + Gutter, activeY),
                    new Vector2F(max.X, activeY + LineHeight),
                    ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.PanelAlt, 0.55f)));
            }

            DrawSelection(drawList, document, min, firstLine, lastLine, charWidth);
            if (ShowLineNumbers)
            {
                DrawLineNumbers(drawList, document, min, firstLine, lastLine, cursorLine);
            }

            DrawTokens(drawList, document, tokens, min, max, firstLine, lastLine, charWidth);

            if (IsFocused && cursorLine >= firstLine && cursorLine <= lastLine)
            {
                double elapsed = ImGui.GetTime() - _focusTime;
                bool visible = elapsed <= 0.15 || (elapsed % 1.0) < 0.62;
                if (visible)
                {
                    float cursorTop = min.Y + (cursorLine * LineHeight) - _scrollY + 2f;
                    float cursorX = min.X + Gutter + 6f - _scrollX + (document.GetVisualColumn(document.CursorIndex) * charWidth);
                    if (cursorX >= min.X + Gutter && cursorX <= max.X)
                    {
                        drawList.AddLine(new Vector2F(cursorX, cursorTop), new Vector2F(cursorX, cursorTop + LineHeight - 4f),
                            ImGui.GetColorU32(EditorTheme.TextPrimary), 1.5f);
                    }
                }
            }

            if (ShowLineNumbers)
            {
                drawList.AddLine(new Vector2F(min.X + Gutter, min.Y), new Vector2F(min.X + Gutter, max.Y),
                    ImGui.GetColorU32(EditorTheme.Border), 1f);
            }

            ImGui.EndChild();
            return changed;
        }

        /// <summary>
        /// Handles the mouse using the specified document
        /// </summary>
        /// <param name="document">The document</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="charWidth">The char width</param>
        /// <param name="height">The height</param>
        /// <returns>The changed</returns>
        private bool HandleMouse(CodeEditorDocument document, Vector2F min, Vector2F max, float charWidth, float height)
        {
            bool changed = false;
            Vector2F mouse = ImGui.GetMousePos();
            bool inside = mouse.X >= min.X && mouse.X <= max.X && mouse.Y >= min.Y && mouse.Y <= max.Y;
            if (inside && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            {
                Focus();
                _draggingSelection = true;
                changed |= SetCursorFromMouse(document, mouse, min, charWidth, ImGui.GetIo().KeyShift);
                if (ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
                {
                    document.SelectWordAtCursor();
                    changed = true;
                }
            }
            else if (_draggingSelection && ImGui.IsMouseDown(ImGuiMouseButton.Left))
            {
                changed |= SetCursorFromMouse(document, mouse, min, charWidth, true);
            }
            else if (_draggingSelection && !ImGui.IsMouseDown(ImGuiMouseButton.Left))
            {
                _draggingSelection = false;
            }

            if (inside && ImGui.IsMouseClicked(ImGuiMouseButton.Left) && mouse.X < min.X + Gutter)
            {
                int line = (int) ((mouse.Y - min.Y + _scrollY) / LineHeight);
                document.MoveCursor(document.GetLineStart(Math.Clamp(line, 0, document.LineCount - 1)));
                changed = true;
            }

            return changed;
        }

        /// <summary>
        /// Sets the cursor from mouse using the specified document
        /// </summary>
        /// <param name="document">The document</param>
        /// <param name="mouse">The mouse</param>
        /// <param name="min">The min</param>
        /// <param name="charWidth">The char width</param>
        /// <param name="extendSelection">The extend selection</param>
        /// <returns>The changed</returns>
        private bool SetCursorFromMouse(CodeEditorDocument document, Vector2F mouse, Vector2F min, float charWidth,
            bool extendSelection)
        {
            int line = Math.Clamp((int) ((mouse.Y - min.Y + _scrollY) / LineHeight), 0, document.LineCount - 1);
            float localX = mouse.X - (min.X + Gutter + 6f) + _scrollX;
            int visualColumn = Math.Max(0, (int) MathF.Round(localX / charWidth));
            int index = document.GetIndexFromVisualColumn(line, visualColumn);
            int before = document.CursorIndex;
            document.MoveCursor(index, extendSelection);
            bool changed = before != document.CursorIndex || extendSelection;
            return changed;
        }

        /// <summary>
        /// Handles the keyboard using the specified document
        /// </summary>
        /// <param name="document">The document</param>
        /// <param name="charWidth">The char width</param>
        /// <param name="height">The height</param>
        /// <param name="io">The io</param>
        /// <returns>The changed</returns>
        private bool HandleKeyboard(CodeEditorDocument document, float charWidth, float height, ImGuiIoPtr io)
        {
            bool changed = false;
            bool ctrl = io.KeyCtrl || io.KeySuper;
            bool shift = io.KeyShift;
            bool alt = io.KeyAlt;

            if (ctrl)
            {
                if (ImGui.IsKeyPressed(ImGuiKey.A))
                {
                    document.SelectAll();
                    return true;
                }

                if (ImGui.IsKeyPressed(ImGuiKey.C))
                {
                    CopySelection(document);
                    return false;
                }

                if (ImGui.IsKeyPressed(ImGuiKey.X))
                {
                    CopySelection(document);
                    changed |= document.Backspace();
                    return changed;
                }

                if (ImGui.IsKeyPressed(ImGuiKey.V))
                {
                    string clipboard = ImGui.GetClipboardText();
                    if (!string.IsNullOrEmpty(clipboard))
                    {
                        changed |= document.InsertText(clipboard);
                    }

                    return changed;
                }

                if (ImGui.IsKeyPressed(ImGuiKey.Z))
                {
                    changed |= shift ? document.Redo() : document.Undo();
                    return changed;
                }

                if (ImGui.IsKeyPressed(ImGuiKey.Y))
                {
                    changed |= document.Redo();
                    return changed;
                }

                if (ImGui.IsKeyPressed(ImGuiKey.S))
                {
                    SaveRequested = true;
                    return false;
                }

                if (ImGui.IsKeyPressed(ImGuiKey.F))
                {
                    FindRequested = true;
                    return false;
                }

                if (ImGui.IsKeyPressed(ImGuiKey.LeftArrow, true))
                {
                    document.MoveWordLeft(shift);
                    return true;
                }

                if (ImGui.IsKeyPressed(ImGuiKey.RightArrow, true))
                {
                    document.MoveWordRight(shift);
                    return true;
                }

                if (ImGui.IsKeyPressed(ImGuiKey.Home))
                {
                    document.MoveCursor(0, shift);
                    return true;
                }

                if (ImGui.IsKeyPressed(ImGuiKey.End))
                {
                    document.MoveCursor(document.Text.Length, shift);
                    return true;
                }
            }

            if (ImGui.IsKeyPressed(ImGuiKey.LeftArrow, true))
            {
                document.MoveLeft(shift);
                return true;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.RightArrow, true))
            {
                document.MoveRight(shift);
                return true;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.UpArrow, true))
            {
                document.MoveVertical(-1, shift);
                return true;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.DownArrow, true))
            {
                document.MoveVertical(1, shift);
                return true;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.Home))
            {
                document.MoveHome(shift);
                return true;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.End))
            {
                document.MoveEnd(shift);
                return true;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.PageUp))
            {
                document.MoveVertical(-Math.Max(1, (int) (height / LineHeight) - 1), shift);
                return true;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.PageDown))
            {
                document.MoveVertical(Math.Max(1, (int) (height / LineHeight) - 1), shift);
                return true;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.Escape))
            {
                IsFocused = false;
                return false;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.Tab, true))
            {
                changed |= document.ApplyTab(shift);
                return changed;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.Enter, true) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter, true))
            {
                changed |= document.InsertNewline();
                return changed;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.Backspace, true))
            {
                changed |= document.Backspace();
                return changed;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.Delete, true))
            {
                changed |= document.Delete();
                return changed;
            }

            if (!ctrl && !alt)
            {
                ImVectorG<ushort> chars = io.InputQueueCharacters;
                for (int i = 0; i < chars.Size; i++)
                {
                    ushort code = chars[i];
                    if (code < 32 || code == 127)
                    {
                        continue;
                    }

                    char character = (char) code;
                    changed |= InsertTypedCharacter(document, character);
                }
            }

            _ = charWidth;
            return changed;
        }

        /// <summary>
        /// Inserts the typed character using the specified document
        /// </summary>
        /// <param name="document">The document</param>
        /// <param name="character">The character</param>
        /// <returns>The bool</returns>
        private static bool InsertTypedCharacter(CodeEditorDocument document, char character)
        {
            if (!AutoClosingPairs)
            {
                return document.InsertText(new string(character, 1));
            }

            if (character == '{')
            {
                return document.InsertPair('{', '}');
            }

            if (character == '(')
            {
                return document.InsertPair('(', ')');
            }

            if (character == '[')
            {
                return document.InsertPair('[', ']');
            }

            if (character == '"')
            {
                return document.InsertPair('"', '"');
            }

            if (character == '\'')
            {
                return document.InsertPair('\'', '\'');
            }

            if ((character == '}' || character == ')' || character == ']' || character == '"' || character == '\'') &&
                !document.HasSelection &&
                document.CursorIndex < document.Text.Length &&
                document.Text[document.CursorIndex] == character)
            {
                document.MoveRight();
                return true;
            }

            return document.InsertText(new string(character, 1));
        }

        /// <summary>
        /// Copies the selection using the specified document
        /// </summary>
        /// <param name="document">The document</param>
        private static void CopySelection(CodeEditorDocument document)
        {
            if (!document.HasSelection)
            {
                return;
            }

            string text = document.Text.Substring(document.SelectionStart, document.SelectionEnd - document.SelectionStart);
            ImGui.SetClipboardText(text);
        }

        /// <summary>
        /// Draws the line numbers using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="document">The document</param>
        /// <param name="min">The min</param>
        /// <param name="firstLine">The first line</param>
        /// <param name="lastLine">The last line</param>
        /// <param name="cursorLine">The cursor line</param>
        private void DrawLineNumbers(ImDrawListPtr drawList, CodeEditorDocument document, Vector2F min, int firstLine,
            int lastLine, int cursorLine)
        {
            for (int line = firstLine; line <= lastLine; line++)
            {
                float y = min.Y + (line * LineHeight) - _scrollY + 3f;
                string number = (line + 1).ToString();
                float textWidth = EditorUi.MeasureText(number).X;
                Vector4F color = line == cursorLine ? EditorTheme.TextSecondary : EditorTheme.TextMuted;
                drawList.AddText(new Vector2F(min.X + Gutter - 10f - textWidth, y), ImGui.GetColorU32(color), number);
            }
        }

        /// <summary>
        /// Draws the selection using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="document">The document</param>
        /// <param name="min">The min</param>
        /// <param name="firstLine">The first line</param>
        /// <param name="lastLine">The last line</param>
        /// <param name="charWidth">The char width</param>
        private void DrawSelection(ImDrawListPtr drawList, CodeEditorDocument document, Vector2F min, int firstLine,
            int lastLine, float charWidth)
        {
            if (!document.HasSelection)
            {
                return;
            }

            int selectionStart = document.SelectionStart;
            int selectionEnd = document.SelectionEnd;
            for (int line = firstLine; line <= lastLine; line++)
            {
                int lineStart = document.GetLineStart(line);
                int lineEnd = document.GetLineEnd(line);
                if (selectionEnd < lineStart || selectionStart > lineEnd + 1)
                {
                    continue;
                }

                int startInLine = Math.Clamp(selectionStart, lineStart, lineEnd);
                int endInLine = Math.Clamp(selectionEnd, lineStart, lineEnd);
                bool includesNewline = selectionEnd > lineEnd && selectionEnd >= lineStart;
                int startColumn = document.GetVisualColumn(startInLine);
                int endColumn = document.GetVisualColumn(endInLine);
                if (includesNewline && endInLine == lineEnd)
                {
                    endColumn++;
                }

                if (endColumn <= startColumn)
                {
                    continue;
                }

                float y = min.Y + (line * LineHeight) - _scrollY;
                float x1 = min.X + Gutter + 6f - _scrollX + (startColumn * charWidth);
                float x2 = x1 + ((endColumn - startColumn) * charWidth);
                drawList.AddRectFilled(new Vector2F(x1, y + 2f), new Vector2F(x2, y + LineHeight - 2f),
                    ImGui.GetColorU32(EditorTheme.WithAlpha(EditorTheme.Selection, 0.85f)));
            }
        }

        /// <summary>
        /// Draws the tokens using the specified draw list
        /// </summary>
        /// <param name="drawList">The draw list</param>
        /// <param name="document">The document</param>
        /// <param name="tokens">The tokens</param>
        /// <param name="min">The min</param>
        /// <param name="max">The max</param>
        /// <param name="firstLine">The first line</param>
        /// <param name="lastLine">The last line</param>
        /// <param name="charWidth">The char width</param>
        private void DrawTokens(ImDrawListPtr drawList, CodeEditorDocument document, List<CodeToken> tokens, Vector2F min,
            Vector2F max, int firstLine, int lastLine, float charWidth)
        {
            drawList.PushClipRect(new Vector2F(min.X + Gutter + 1f, min.Y), max, true);
            int tokenIndex = 0;
            for (int line = firstLine; line <= lastLine; line++)
            {
                int lineStart = document.GetLineStart(line);
                int lineEnd = document.GetLineEnd(line);
                float y = min.Y + (line * LineHeight) - _scrollY + 3f;
                while (tokenIndex < tokens.Count && tokens[tokenIndex].Start + tokens[tokenIndex].Length <= lineStart)
                {
                    tokenIndex++;
                }

                int cursor = tokenIndex;
                while (cursor < tokens.Count && tokens[cursor].Start < lineEnd)
                {
                    CodeToken token = tokens[cursor];
                    int segmentStart = Math.Max(token.Start, lineStart);
                    int segmentEnd = Math.Min(token.Start + token.Length, lineEnd);
                    if (segmentEnd > segmentStart)
                    {
                        int visualColumn = document.GetVisualColumn(segmentStart);
                        float x = min.X + Gutter + 6f - _scrollX + (visualColumn * charWidth);
                        string segment = document.Text.Substring(segmentStart, segmentEnd - segmentStart).Replace("\t", "    ");
                        drawList.AddText(new Vector2F(x, y), ImGui.GetColorU32(ColorForToken(token.Kind)), segment);
                    }

                    cursor++;
                }
            }

            drawList.PopClipRect();
        }

        /// <summary>
        /// Ensures the cursor visible using the specified document
        /// </summary>
        /// <param name="document">The document</param>
        /// <param name="size">The size</param>
        /// <param name="charWidth">The char width</param>
        private void EnsureCursorVisible(CodeEditorDocument document, Vector2F size, float charWidth)
        {
            int cursorLine = document.GetLineIndexAt(document.CursorIndex);
            float y = cursorLine * LineHeight;
            if (y < _scrollY)
            {
                _scrollY = y;
            }
            else if (y + LineHeight > _scrollY + size.Y)
            {
                _scrollY = y - size.Y + LineHeight;
            }

            float x = document.GetVisualColumn(document.CursorIndex) * charWidth;
            float codeWidth = MathF.Max(20f, size.X - Gutter - 12f);
            if (x < _scrollX)
            {
                _scrollX = x;
            }
            else if (x + charWidth > _scrollX + codeWidth)
            {
                _scrollX = x - codeWidth + charWidth;
            }

            _scrollY = MathF.Max(0f, _scrollY);
            _scrollX = MathF.Max(0f, _scrollX);
        }

        /// <summary>
        /// Gets the tokens using the specified document
        /// </summary>
        /// <param name="document">The document</param>
        /// <returns>The tokens</returns>
        private List<CodeToken> GetTokens(CodeEditorDocument document)
        {
            if (!ReferenceEquals(_tokenDocument, document) || _tokenVersion != document.Version)
            {
                _tokenDocument = document;
                _tokenVersion = document.Version;
                _tokens = CSharpSyntaxHighlighter.Tokenize(document.Text);
            }

            return _tokens;
        }

        /// <summary>
        /// Measures the char width
        /// </summary>
        /// <returns>The float</returns>
        private static float MeasureCharWidth()
        {
            float width = EditorUi.MeasureText("M").X;
            return width > 1f ? width : MathF.Max(6f, ImGui.GetFontSize() * 0.6f);
        }

        /// <summary>
        /// Colors the for token using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The vector</returns>
        private static Vector4F ColorForToken(CodeTokenKind kind)
        {
            if (!SyntaxHighlighting)
            {
                return EditorTheme.TextPrimary;
            }

            switch (kind)
            {
                case CodeTokenKind.Keyword:
                    return EditorTheme.SyntaxKeyword;
                case CodeTokenKind.TypeName:
                    return EditorTheme.SyntaxType;
                case CodeTokenKind.Method:
                    return EditorTheme.SyntaxMethod;
                case CodeTokenKind.String:
                    return EditorTheme.SyntaxString;
                case CodeTokenKind.Comment:
                    return EditorTheme.SyntaxComment;
                case CodeTokenKind.Number:
                    return EditorTheme.SyntaxNumber;
                case CodeTokenKind.Preprocessor:
                    return EditorTheme.SyntaxPreprocessor;
                case CodeTokenKind.Punctuation:
                    return EditorTheme.SyntaxPunctuation;
                default:
                    return EditorTheme.TextPrimary;
            }
        }
    }
}
