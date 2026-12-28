//  --------------------------------------------------------------------------
//  File:TextInputBuffer.cs
//  Alis Sample RTS - minimal keyboard-driven text buffer for names, saves and chat
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Text;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Core
{
    /// <summary>
    ///     Small editable text field fed from <see cref="ConsoleKey" /> events. The engine only
    ///     forwards key codes, so letters, digits and a few punctuation keys are mapped here without
    ///     reflection or platform text APIs.
    /// </summary>
    public sealed class TextInputBuffer
    {
        /// <summary>
        /// The string builder
        /// </summary>
        private readonly StringBuilder _builder = new StringBuilder();

        /// <summary>Creates a buffer limiting the stored text length.</summary>
        /// <param name="maxLength">Maximum number of characters kept.</param>
        public TextInputBuffer(int maxLength = 24)
        {
            MaxLength = Math.Max(1, maxLength);
        }

        /// <summary>Maximum number of characters kept in the buffer.</summary>
        public int MaxLength { get; }

        /// <summary>Current text.</summary>
        public string Text => _builder.ToString();

        /// <summary>True when the buffer holds no characters.</summary>
        public bool IsEmpty => _builder.Length == 0;

        /// <summary>Replaces the buffer contents, clamped to the maximum length.</summary>
        /// <param name="text">New text or null to clear.</param>
        public void SetText(string text)
        {
            _builder.Clear();
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            string trimmed = text.Trim();
            for (int i = 0; i < trimmed.Length && _builder.Length < MaxLength; i++)
            {
                char c = trimmed[i];
                if (!char.IsControl(c))
                {
                    _builder.Append(c);
                }
            }
        }

        /// <summary>Removes every character from the buffer.</summary>
        public void Clear()
        {
            _builder.Clear();
        }

        /// <summary>
        ///     Applies one key press. Returns true when the key produced text or edited the buffer
        ///     (callers use that to stop hotkey handling while typing).
        /// </summary>
        /// <param name="key">Pressed console key.</param>
        /// <param name="shift">True when Shift is held.</param>
        /// <returns>True when the key was consumed by the text field.</returns>
        public bool HandleKey(ConsoleKey key, bool shift = false)
        {
            if (key == ConsoleKey.Backspace)
            {
                if (_builder.Length > 0)
                {
                    _builder.Length--;
                }

                return true;
            }

            if (key == ConsoleKey.Delete)
            {
                _builder.Clear();
                return true;
            }

            char value;
            if (key >= ConsoleKey.A && key <= ConsoleKey.Z)
            {
                value = (char) ('a' + (key - ConsoleKey.A));
                if (shift)
                {
                    value = char.ToUpperInvariant(value);
                }
            }
            else if (key >= ConsoleKey.D0 && key <= ConsoleKey.D9)
            {
                value = (char) ('0' + (key - ConsoleKey.D0));
            }
            else if (key >= ConsoleKey.NumPad0 && key <= ConsoleKey.NumPad9)
            {
                value = (char) ('0' + (key - ConsoleKey.NumPad0));
            }
            else if (key == ConsoleKey.Spacebar)
            {
                value = ' ';
            }
            else if (key == ConsoleKey.OemMinus)
            {
                value = shift ? '_' : '-';
            }
            else if (key == ConsoleKey.OemPeriod)
            {
                value = shift ? '>' : '.';
            }
            else if (key == ConsoleKey.Oem1)
            {
                value = shift ? ':' : ';';
            }
            else if (key == ConsoleKey.Oem2)
            {
                value = shift ? '?' : '/';
            }
            else if (key == ConsoleKey.OemPlus)
            {
                value = shift ? '+' : '=';
            }
            else
            {
                return false;
            }

            if (_builder.Length < MaxLength && !(_builder.Length == 0 && value == ' '))
            {
                _builder.Append(value);
            }

            return true;
        }
    }
}
