using System;
using System.Collections.Generic;
using System.IO;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Editable text document backing the in-engine C# code editor. Tracks cursor and
    ///     selection state, line indexes, undo/redo history, dirty state and search operations.
    /// </summary>
    public sealed class CodeEditorDocument
    {
        /// <summary>
        /// The edit snapshot class
        /// </summary>
        private sealed class EditSnapshot
        {
            /// <summary>
            /// The text
            /// </summary>
            public string Text;
            /// <summary>
            /// The cursor
            /// </summary>
            public int Cursor;
            /// <summary>
            /// The anchor
            /// </summary>
            public int Anchor;
        }

        /// <summary>
        /// The max history
        /// </summary>
        private const int MaxHistory = 256;
        /// <summary>
        /// The edit snapshot
        /// </summary>
        private readonly List<EditSnapshot> _undoHistory = new List<EditSnapshot>();
        /// <summary>
        /// The edit snapshot
        /// </summary>
        private readonly List<EditSnapshot> _redoHistory = new List<EditSnapshot>();
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<int> _lineStarts = new List<int>();
        /// <summary>
        /// The empty
        /// </summary>
        private string _text = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _savedText = string.Empty;
        /// <summary>
        /// The cursor
        /// </summary>
        private int _cursor;
        /// <summary>
        /// The anchor
        /// </summary>
        private int _anchor;
        /// <summary>
        /// The version
        /// </summary>
        private int _version;

        /// <summary>Gets the document display name.</summary>
        public string DisplayName => string.IsNullOrEmpty(RelativePath) ? "Untitled.cs" : Path.GetFileName(RelativePath);

        /// <summary>Gets the project-relative path of the document.</summary>
        public string RelativePath { get; private set; } = string.Empty;

        /// <summary>Gets the full file path on disk when available.</summary>
        public string FilePath { get; private set; } = string.Empty;

        /// <summary>Gets the current source text.</summary>
        public string Text => _text;

        /// <summary>Gets a monotonically increasing text version.</summary>
        public int Version => _version;

        /// <summary>Gets the cursor character index.</summary>
        public int CursorIndex => _cursor;

        /// <summary>Gets the selection anchor character index.</summary>
        public int SelectionAnchor => _anchor;

        /// <summary>Gets the selection start index.</summary>
        public int SelectionStart => Math.Min(_cursor, _anchor);

        /// <summary>Gets the selection end index.</summary>
        public int SelectionEnd => Math.Max(_cursor, _anchor);

        /// <summary>Gets whether a selection range exists.</summary>
        public bool HasSelection => _cursor != _anchor;

        /// <summary>Gets whether the text differs from the last loaded or saved content.</summary>
        public bool IsDirty => !string.Equals(_text, _savedText, StringComparison.Ordinal);

        /// <summary>Gets the number of lines.</summary>
        public int LineCount => _lineStarts.Count;

        /// <summary>Gets the one-based cursor line.</summary>
        public int CursorLine => GetLineIndexAt(_cursor) + 1;

        /// <summary>Gets the one-based cursor column.</summary>
        public int CursorColumn => GetColumn(_cursor) + 1;

        /// <summary>Creates a new document from loaded source text.</summary>
        public static CodeEditorDocument Create(string filePath, string relativePath, string text)
        {
            CodeEditorDocument document = new CodeEditorDocument();
            document.Load(filePath, relativePath, text);
            return document;
        }

        /// <summary>Loads source text and resets history, selection and cursor.</summary>
        public void Load(string filePath, string relativePath, string text)
        {
            FilePath = filePath ?? string.Empty;
            RelativePath = (relativePath ?? string.Empty).Replace('\\', '/').TrimStart('/');
            _text = NormalizeNewlines(text ?? string.Empty);
            _savedText = _text;
            _cursor = 0;
            _anchor = 0;
            _undoHistory.Clear();
            _redoHistory.Clear();
            _version++;
            RebuildLineIndex();
        }

        /// <summary>Replaces the full text while optionally recording undo history.</summary>
        public bool SetText(string text, bool recordUndo = true)
        {
            string normalized = NormalizeNewlines(text ?? string.Empty);
            if (string.Equals(normalized, _text, StringComparison.Ordinal))
            {
                return false;
            }

            if (recordUndo)
            {
                PushUndo();
            }

            _text = normalized;
            _cursor = Math.Clamp(_cursor, 0, _text.Length);
            _anchor = _cursor;
            _version++;
            RebuildLineIndex();
            return true;
        }

        /// <summary>Marks the current text as saved.</summary>
        public void MarkSaved()
        {
            _savedText = _text;
        }

        /// <summary>Updates the document path after save-as.</summary>
        public void SetPaths(string filePath, string relativePath)
        {
            FilePath = filePath ?? string.Empty;
            RelativePath = (relativePath ?? string.Empty).Replace('\\', '/').TrimStart('/');
        }

        /// <summary>Selects a range of text.</summary>
        public void Select(int anchor, int cursor)
        {
            _anchor = Math.Clamp(anchor, 0, _text.Length);
            _cursor = Math.Clamp(cursor, 0, _text.Length);
        }

        /// <summary>Selects the entire document.</summary>
        public void SelectAll()
        {
            _anchor = 0;
            _cursor = _text.Length;
        }

        /// <summary>Clears the selection and places the cursor at the given index.</summary>
        public void MoveCursor(int index, bool extendSelection = false)
        {
            _cursor = Math.Clamp(index, 0, _text.Length);
            if (!extendSelection)
            {
                _anchor = _cursor;
            }
        }

        /// <summary>Moves the cursor one character left.</summary>
        public void MoveLeft(bool extendSelection = false)
        {
            MoveCursor(_cursor - 1, extendSelection);
        }

        /// <summary>Moves the cursor one character right.</summary>
        public void MoveRight(bool extendSelection = false)
        {
            MoveCursor(_cursor + 1, extendSelection);
        }

        /// <summary>Moves the cursor one word left.</summary>
        public void MoveWordLeft(bool extendSelection = false)
        {
            int index = _cursor;
            while (index > 0 && !IsIdentifierCharacter(_text[index - 1]))
            {
                index--;
            }

            while (index > 0 && IsIdentifierCharacter(_text[index - 1]))
            {
                index--;
            }

            MoveCursor(index, extendSelection);
        }

        /// <summary>Moves the cursor one word right.</summary>
        public void MoveWordRight(bool extendSelection = false)
        {
            int index = _cursor;
            while (index < _text.Length && IsIdentifierCharacter(_text[index]))
            {
                index++;
            }

            while (index < _text.Length && char.IsWhiteSpace(_text[index]))
            {
                index++;
            }

            MoveCursor(index, extendSelection);
        }

        /// <summary>Moves the cursor to the start of the current line.</summary>
        public void MoveHome(bool extendSelection = false)
        {
            int line = GetLineIndexAt(_cursor);
            int start = GetLineStart(line);
            int firstNonWhitespace = start;
            int lineEnd = GetLineEnd(line);
            while (firstNonWhitespace < lineEnd && (_text[firstNonWhitespace] == ' ' || _text[firstNonWhitespace] == '\t'))
            {
                firstNonWhitespace++;
            }

            int target = _cursor == firstNonWhitespace ? start : firstNonWhitespace;
            MoveCursor(target, extendSelection);
        }

        /// <summary>Moves the cursor to the end of the current line.</summary>
        public void MoveEnd(bool extendSelection = false)
        {
            int line = GetLineIndexAt(_cursor);
            MoveCursor(GetLineEnd(line), extendSelection);
        }

        /// <summary>Moves the cursor vertically by a number of lines.</summary>
        public void MoveVertical(int lineDelta, bool extendSelection = false)
        {
            int line = Math.Clamp(GetLineIndexAt(_cursor) + lineDelta, 0, LineCount - 1);
            int column = GetColumn(_cursor);
            MoveCursor(GetIndexFromLineColumn(line, column), extendSelection);
        }

        /// <summary>Selects the word at the current cursor position.</summary>
        public void SelectWordAtCursor()
        {
            int index = _cursor;
            if (index >= _text.Length && index > 0)
            {
                index--;
            }

            if (_text.Length == 0 || !IsIdentifierCharacter(_text[index]))
            {
                return;
            }

            int start = index;
            while (start > 0 && IsIdentifierCharacter(_text[start - 1]))
            {
                start--;
            }

            int end = index + 1;
            while (end < _text.Length && IsIdentifierCharacter(_text[end]))
            {
                end++;
            }

            Select(start, end);
        }

        /// <summary>Inserts text replacing the current selection.</summary>
        public bool InsertText(string value)
        {
            string inserted = NormalizeNewlines(value ?? string.Empty);
            if (inserted.Length == 0 && !HasSelection)
            {
                return false;
            }

            PushUndo();
            DeleteSelectionWithoutUndo();
            int start = _cursor;
            _text = _text.Insert(start, inserted);
            _cursor = start + inserted.Length;
            _anchor = _cursor;
            _version++;
            RebuildLineIndex();
            return true;
        }

        /// <summary>Inserts a newline with C# block indentation.</summary>
        public bool InsertNewline()
        {
            PushUndo();
            DeleteSelectionWithoutUndo();
            int cursor = _cursor;
            int lineIndex = GetLineIndexAt(cursor);
            int lineStart = GetLineStart(lineIndex);
            string indent = GetLeadingWhitespace(lineStart, cursor);
            char previous = cursor > 0 ? _text[cursor - 1] : '\0';
            char next = cursor < _text.Length ? _text[cursor] : '\0';
            string innerIndent = previous == '{' ? indent + "    " : indent;
            string insertion;
            int offset;
            if (previous == '{' && next == '}')
            {
                insertion = "\n" + innerIndent + "\n" + indent;
                offset = 1 + innerIndent.Length;
            }
            else
            {
                insertion = "\n" + innerIndent;
                offset = insertion.Length;
            }

            _text = _text.Insert(cursor, insertion);
            _cursor = cursor + offset;
            _anchor = _cursor;
            _version++;
            RebuildLineIndex();
            return true;
        }

        /// <summary>Inserts an auto-closing pair around the selection or at the cursor.</summary>
        public bool InsertPair(char open, char close)
        {
            PushUndo();
            int start = SelectionStart;
            int end = SelectionEnd;
            if (HasSelection)
            {
                string selected = _text.Substring(start, end - start);
                _text = _text.Remove(start, end - start).Insert(start, open + selected + close);
                _cursor = start + 1 + selected.Length;
                _anchor = _cursor;
            }
            else
            {
                _text = _text.Insert(_cursor, new string(new[] {open, close}));
                _cursor++;
                _anchor = _cursor;
            }

            _version++;
            RebuildLineIndex();
            return true;
        }

        /// <summary>Applies a four-space tab or removes one indentation level.</summary>
        public bool ApplyTab(bool shift)
        {
            PushUndo();
            if (HasSelection && SelectionStart != SelectionEnd)
            {
                int selStart = SelectionStart;
                int selEnd = SelectionEnd;
                int firstLine = GetLineIndexAt(selStart);
                int lastLine = GetLineIndexAt(selEnd);
                if (lastLine > firstLine && GetLineStart(lastLine) == selEnd)
                {
                    lastLine--;
                }

                if (shift)
                {
                    for (int line = lastLine; line >= firstLine; line--)
                    {
                        int start = GetLineStart(line);
                        int removed = Math.Min(4, CountLeadingSpaces(start));
                        if (removed <= 0)
                        {
                            continue;
                        }

                        _text = _text.Remove(start, removed);
                        RebuildLineIndex();
                        if (selStart > start)
                        {
                            selStart = Math.Max(start, selStart - removed);
                        }

                        if (selEnd > start)
                        {
                            selEnd = Math.Max(start, selEnd - removed);
                        }
                    }
                }
                else
                {
                    for (int line = lastLine; line >= firstLine; line--)
                    {
                        int start = GetLineStart(line);
                        _text = _text.Insert(start, "    ");
                        RebuildLineIndex();
                        if (selStart >= start)
                        {
                            selStart += 4;
                        }

                        if (selEnd >= start)
                        {
                            selEnd += 4;
                        }
                    }
                }

                Select(selStart, selEnd);
                _version++;
                RebuildLineIndex();
                return true;
            }

            if (shift)
            {
                int start = GetLineStart(GetLineIndexAt(_cursor));
                int removed = Math.Min(4, CountLeadingSpaces(start));
                if (removed == 0)
                {
                    _undoHistory.RemoveAt(_undoHistory.Count - 1);
                    return false;
                }

                _text = _text.Remove(start, removed);
                MoveCursor(Math.Max(start, _cursor - removed));
                _version++;
                RebuildLineIndex();
                return true;
            }

            DeleteSelectionWithoutUndo();
            int insertAt = _cursor;
            _text = _text.Insert(insertAt, "    ");
            _cursor = insertAt + 4;
            _anchor = _cursor;
            _version++;
            RebuildLineIndex();
            return true;
        }

        /// <summary>Deletes the selection or the character before the cursor.</summary>
        public bool Backspace()
        {
            if (!HasSelection && _cursor == 0)
            {
                return false;
            }

            PushUndo();
            if (HasSelection)
            {
                DeleteSelectionWithoutUndo();
                _version++;
                RebuildLineIndex();
                return true;
            }

            int deleteCount = 1;
            if (_cursor < _text.Length && IsPairedBracket(_text[_cursor - 1], _text[_cursor]))
            {
                deleteCount = 2;
            }

            _text = _text.Remove(_cursor - 1, deleteCount);
            _cursor--;
            _anchor = _cursor;
            _version++;
            RebuildLineIndex();
            return true;
        }

        /// <summary>Deletes the selection or the character after the cursor.</summary>
        public bool Delete()
        {
            if (!HasSelection && _cursor >= _text.Length)
            {
                return false;
            }

            PushUndo();
            if (HasSelection)
            {
                DeleteSelectionWithoutUndo();
                _version++;
                RebuildLineIndex();
                return true;
            }

            _text = _text.Remove(_cursor, 1);
            _version++;
            RebuildLineIndex();
            return true;
        }

        /// <summary>Restores the previous undo snapshot.</summary>
        public bool Undo()
        {
            if (_undoHistory.Count == 0)
            {
                return false;
            }

            EditSnapshot current = Capture();
            _redoHistory.Add(current);
            EditSnapshot snapshot = _undoHistory[_undoHistory.Count - 1];
            _undoHistory.RemoveAt(_undoHistory.Count - 1);
            Restore(snapshot);
            return true;
        }

        /// <summary>Reapplies the last undone snapshot.</summary>
        public bool Redo()
        {
            if (_redoHistory.Count == 0)
            {
                return false;
            }

            _undoHistory.Add(Capture());
            EditSnapshot snapshot = _redoHistory[_redoHistory.Count - 1];
            _redoHistory.RemoveAt(_redoHistory.Count - 1);
            Restore(snapshot);
            return true;
        }

        /// <summary>Gets the start character index of a zero-based line.</summary>
        public int GetLineStart(int lineIndex)
        {
            if (lineIndex <= 0)
            {
                return 0;
            }

            if (lineIndex >= _lineStarts.Count)
            {
                return _text.Length;
            }

            return _lineStarts[lineIndex];
        }

        /// <summary>Gets the exclusive end character index of a zero-based line without the newline.</summary>
        public int GetLineEnd(int lineIndex)
        {
            int start = GetLineStart(lineIndex);
            if (lineIndex < 0 || lineIndex >= _lineStarts.Count - 1)
            {
                return _text.Length;
            }

            return Math.Max(start, _lineStarts[lineIndex + 1] - 1);
        }

        /// <summary>Gets the text of a zero-based line without its newline.</summary>
        public string GetLineText(int lineIndex)
        {
            int start = GetLineStart(lineIndex);
            int end = GetLineEnd(lineIndex);
            return end <= start ? string.Empty : _text.Substring(start, end - start);
        }

        /// <summary>Gets the zero-based line index containing a character index.</summary>
        public int GetLineIndexAt(int index)
        {
            if (index <= 0 || _lineStarts.Count <= 1)
            {
                return 0;
            }

            int low = 0;
            int high = _lineStarts.Count - 1;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (_lineStarts[middle] <= index)
                {
                    low = middle;
                }
                else
                {
                    high = middle - 1;
                }
            }

            return low;
        }

        /// <summary>Gets the zero-based column of a character index.</summary>
        public int GetColumn(int index)
        {
            int clamped = Math.Clamp(index, 0, _text.Length);
            return clamped - GetLineStart(GetLineIndexAt(clamped));
        }

        /// <summary>Gets the character index for a zero-based line and column.</summary>
        public int GetIndexFromLineColumn(int lineIndex, int column)
        {
            int line = Math.Clamp(lineIndex, 0, _lineStarts.Count - 1);
            int start = GetLineStart(line);
            int end = GetLineEnd(line);
            return Math.Clamp(start + Math.Max(0, column), start, end);
        }

        /// <summary>Searches forward or backward for the query and selects the match.</summary>
        public bool FindNext(string query, bool forward, bool matchCase, out int matchStart, out int matchLength)
        {
            matchStart = -1;
            matchLength = 0;
            if (string.IsNullOrEmpty(query) || _text.Length == 0)
            {
                return false;
            }

            StringComparison comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            int index;
            if (forward)
            {
                int startAt = HasSelection ? SelectionEnd : _cursor;
                index = _text.IndexOf(query, Math.Clamp(startAt, 0, _text.Length), comparison);
                if (index < 0 && startAt > 0)
                {
                    index = _text.IndexOf(query, 0, Math.Min(startAt, _text.Length), comparison);
                }
            }
            else
            {
                int startAt = Math.Clamp(SelectionStart - 1, 0, _text.Length - 1);
                index = startAt >= 0 ? _text.LastIndexOf(query, startAt, comparison) : -1;
                if (index < 0 && _text.Length > 0)
                {
                    index = _text.LastIndexOf(query, _text.Length - 1, comparison);
                }
            }

            if (index < 0)
            {
                return false;
            }

            matchStart = index;
            matchLength = query.Length;
            Select(index, index + query.Length);
            return true;
        }

        /// <summary>Counts all occurrences of a query.</summary>
        public int CountMatches(string query, bool matchCase)
        {
            if (string.IsNullOrEmpty(query))
            {
                return 0;
            }

            StringComparison comparison = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            int count = 0;
            int index = 0;
            while (index < _text.Length)
            {
                int found = _text.IndexOf(query, index, comparison);
                if (found < 0)
                {
                    break;
                }

                count++;
                index = found + Math.Max(1, query.Length);
            }

            return count;
        }

        /// <summary>Gets the visual column treating tabs as four-column stops.</summary>
        public int GetVisualColumn(int index)
        {
            int line = GetLineIndexAt(index);
            int start = GetLineStart(line);
            int end = Math.Clamp(index, start, GetLineEnd(line));
            int column = 0;
            for (int i = start; i < end; i++)
            {
                column = _text[i] == '\t' ? column + (4 - (column % 4)) : column + 1;
            }

            return column;
        }

        /// <summary>Converts a zero-based line and visual column to a character index.</summary>
        public int GetIndexFromVisualColumn(int lineIndex, int visualColumn)
        {
            int line = Math.Clamp(lineIndex, 0, _lineStarts.Count - 1);
            int start = GetLineStart(line);
            int end = GetLineEnd(line);
            int column = 0;
            for (int i = start; i < end; i++)
            {
                int width = _text[i] == '\t' ? 4 - (column % 4) : 1;
                if (visualColumn <= column + (width / 2))
                {
                    return i;
                }

                column += width;
                if (visualColumn < column)
                {
                    return i + 1;
                }
            }

            return end;
        }

        /// <summary>
        /// Pushes the undo
        /// </summary>
        private void PushUndo()
        {
            _undoHistory.Add(Capture());
            if (_undoHistory.Count > MaxHistory)
            {
                _undoHistory.RemoveAt(0);
            }

            _redoHistory.Clear();
        }

        /// <summary>
        /// Captures this instance
        /// </summary>
        /// <returns>The edit snapshot</returns>
        private EditSnapshot Capture() => new EditSnapshot {Text = _text, Cursor = _cursor, Anchor = _anchor};

        /// <summary>
        /// Restores the snapshot
        /// </summary>
        /// <param name="snapshot">The snapshot</param>
        private void Restore(EditSnapshot snapshot)
        {
            _text = snapshot.Text;
            _cursor = Math.Clamp(snapshot.Cursor, 0, _text.Length);
            _anchor = Math.Clamp(snapshot.Anchor, 0, _text.Length);
            _version++;
            RebuildLineIndex();
        }

        /// <summary>
        /// Deletes the selection without undo
        /// </summary>
        private void DeleteSelectionWithoutUndo()
        {
            if (!HasSelection)
            {
                return;
            }

            int start = SelectionStart;
            int length = SelectionEnd - start;
            _text = _text.Remove(start, length);
            _cursor = start;
            _anchor = start;
        }

        /// <summary>
        /// Rebuilds the line index
        /// </summary>
        private void RebuildLineIndex()
        {
            _lineStarts.Clear();
            _lineStarts.Add(0);
            for (int i = 0; i < _text.Length; i++)
            {
                if (_text[i] == '\n')
                {
                    _lineStarts.Add(i + 1);
                }
            }
        }

        /// <summary>
        /// Gets the leading whitespace using the specified line start
        /// </summary>
        /// <param name="lineStart">The line start</param>
        /// <param name="cursor">The cursor</param>
        /// <returns>The string</returns>
        private string GetLeadingWhitespace(int lineStart, int cursor)
        {
            int end = Math.Min(cursor, _text.Length);
            int index = lineStart;
            while (index < end && (_text[index] == ' ' || _text[index] == '\t'))
            {
                index++;
            }

            return _text.Substring(lineStart, index - lineStart);
        }

        /// <summary>
        /// Counts the leading spaces using the specified line start
        /// </summary>
        /// <param name="lineStart">The line start</param>
        /// <returns>The count</returns>
        private int CountLeadingSpaces(int lineStart)
        {
            int count = 0;
            int lineEnd = GetLineEnd(GetLineIndexAt(lineStart));
            while (lineStart + count < lineEnd && count < 4 && _text[lineStart + count] == ' ')
            {
                count++;
            }

            return count;
        }

        /// <summary>
        /// Ises the paired bracket using the specified open
        /// </summary>
        /// <param name="open">The open</param>
        /// <param name="close">The close</param>
        /// <returns>The bool</returns>
        private static bool IsPairedBracket(char open, char close)
        {
            return (open == '{' && close == '}') ||
                   (open == '(' && close == ')') ||
                   (open == '[' && close == ']') ||
                   (open == '"' && close == '"') ||
                   (open == '\'' && close == '\'');
        }

        /// <summary>
        /// Ises the identifier character using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The bool</returns>
        private static bool IsIdentifierCharacter(char value)
        {
            return char.IsLetterOrDigit(value) || value == '_';
        }

        /// <summary>
        /// Normalizes the newlines using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The string</returns>
        internal static string NormalizeNewlines(string text)
        {
            if (string.IsNullOrEmpty(text) || (text.IndexOf('\r') < 0 && text.IndexOf('\n') >= 0))
            {
                return text ?? string.Empty;
            }

            return text.Replace("\r\n", "\n").Replace('\r', '\n');
        }
    }
}
