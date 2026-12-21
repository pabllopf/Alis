//  --------------------------------------------------------------------------
//  File:TextInputBufferTests.cs
//  Alis Sample RTS - tests for keyboard-driven text fields (profiles, saves, chat)
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Ui
{
    /// <summary>Tests the minimal text field buffer used by profiles, saves, lobby chat and in-game chat.</summary>
    public class TextInputBufferTests
    {
        /// <summary>Letters, digits, spaces and editing keys modify the buffer.</summary>
        [Fact]
        public void ShouldAcceptTextAndEditingKeys()
        {
            TextInputBuffer buffer = new TextInputBuffer(12);
            Assert.True(buffer.IsEmpty);
            foreach (ConsoleKey key in new[] { ConsoleKey.P, ConsoleKey.L, ConsoleKey.A, ConsoleKey.Y, ConsoleKey.E, ConsoleKey.R, ConsoleKey.Spacebar, ConsoleKey.D2 })
            {
                Assert.True(buffer.HandleKey(key, key == ConsoleKey.P));
            }

            Assert.Equal("Player 2", buffer.Text);
            Assert.True(buffer.HandleKey(ConsoleKey.Backspace));
            Assert.Equal("Player ", buffer.Text);
            Assert.True(buffer.HandleKey(ConsoleKey.OemMinus));
            Assert.Equal("Player -", buffer.Text);
            Assert.False(buffer.HandleKey(ConsoleKey.F5));
            Assert.True(buffer.HandleKey(ConsoleKey.Delete));
            Assert.True(buffer.IsEmpty);
        }

        /// <summary>Text is clamped to the configured length and leading spaces are ignored.</summary>
        [Fact]
        public void ShouldClampTextAndIgnoreLeadingSpaces()
        {
            TextInputBuffer buffer = new TextInputBuffer(4);
            Assert.True(buffer.HandleKey(ConsoleKey.Spacebar));
            Assert.True(buffer.IsEmpty);
            foreach (ConsoleKey key in new[] { ConsoleKey.A, ConsoleKey.B, ConsoleKey.C, ConsoleKey.D, ConsoleKey.E })
            {
                buffer.HandleKey(key);
            }

            Assert.Equal("abcd", buffer.Text);
            buffer.SetText("  LongName  ");
            Assert.Equal("Long", buffer.Text);
            buffer.Clear();
            Assert.True(buffer.IsEmpty);
        }
    }
}
