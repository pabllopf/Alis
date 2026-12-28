// --------------------------------------------------------------------------
//  File:DialogManagerLocalizationTests.cs
//  Alis.Extension.Language.Dialogue - tests for text resolver and option transitions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;
using Alis.Extension.Language.Dialogue.Core;
using Xunit;

namespace Alis.Extension.Language.Dialogue.Test
{
    /// <summary>Tests the optional text resolver and next-dialog transitions of DialogManager.</summary>
    public class DialogManagerLocalizationTests
    {
        /// <summary>
        /// Creates the manager
        /// </summary>
        /// <returns>The manager</returns>
        private static DialogManager CreateManager()
        {
            DialogManager manager = new DialogManager();
            Dialog first = new Dialog("first", "ui.first");
            first.AddOption(new DialogOption("ui.continue", null) { NextDialogId = "second" });
            first.AddOption(new DialogOption("ui.end", null) { NextDialogId = "end" });
            first.AddOption(new DialogOption("ui.raw", null));
            first.AddOption(new DialogOption("ui.missing_target", null) { NextDialogId = "nowhere" });
            Dialog second = new Dialog("second", "ui.second");
            second.AddOption(new DialogOption("ui.finish", null) { NextDialogId = "end" });
            manager.AddDialog(first);
            manager.AddDialog(second);
            return manager;
        }

        /// <summary>
        /// Tables
        /// </summary>
        /// <returns>A dictionary of string and string</returns>
        private static Dictionary<string, string> Table()
        {
            return new Dictionary<string, string>
            {
                ["ui.first"] = "First line",
                ["ui.second"] = "Second line",
                ["ui.continue"] = "Continue",
                ["ui.end"] = "End now",
                ["ui.raw"] = "Raw option",
                ["ui.finish"] = "Finish",
                ["ui.missing_target"] = "Missing target"
            };
        }

        /// <summary>Texts are resolved lazily, so changing language updates the active dialog immediately.</summary>
        [Fact]
        public void TextResolver_ShouldResolveCurrentTextAndOptionsLazily()
        {
            DialogManager manager = CreateManager();
            Dictionary<string, string> table = Table();
            string language = "en";
            manager.SetTextResolver(key => language == "fr" && key == "ui.first" ? "Première ligne" : table[key]);

            Assert.Equal(string.Empty, manager.CurrentText);
            Assert.Empty(manager.GetAvailableOptionTexts());

            manager.StartDialog("first");
            Assert.Equal("First line", manager.CurrentText);
            Assert.Equal(new[] { "Continue", "End now", "Raw option", "Missing target" }, manager.GetAvailableOptionTexts());

            language = "fr";
            Assert.Equal("Première ligne", manager.CurrentText);
            Assert.Equal(manager.ResolveText("ui.continue"), "Continue");
        }

        /// <summary>ResolveText is safe for empty text, missing resolvers and null resolver results.</summary>
        [Fact]
        public void ResolveText_ShouldHandleEmptyAndMissingResolverSafely()
        {
            DialogManager manager = CreateManager();
            Assert.Equal(string.Empty, manager.ResolveText(null));
            Assert.Equal(string.Empty, manager.ResolveText(""));
            Assert.Equal("raw", manager.ResolveText("raw"));

            manager.SetTextResolver(key => null);
            Assert.Equal("raw", manager.ResolveText("raw"));

            manager.SetTextResolver(key => "resolved");
            Assert.Equal("resolved", manager.ResolveText("raw"));
            manager.SetTextResolver(null);
            Assert.Equal("raw", manager.ResolveText("raw"));
        }

        /// <summary>Selecting an option with NextDialogId opens the next dialog and triggers its events.</summary>
        [Fact]
        public void SelectOption_ShouldFollowNextDialogIdToAnotherDialog()
        {
            DialogManager manager = CreateManager();
            manager.SetTextResolver(key => Table()[key]);
            List<DialogEventType> events = new List<DialogEventType>();
            manager.RegisterObserver(new RecordingObserver(events));

            manager.StartDialog("first");
            manager.SelectOption(0);

            Assert.Equal("second", manager.GetCurrentDialog().Id);
            Assert.Equal(DialogStateType.Running, manager.CurrentState);
            Assert.Equal("Second line", manager.CurrentText);
            Assert.Equal(new[] { "Finish" }, manager.GetAvailableOptionTexts());
            Assert.Contains(DialogEventType.OnDialogStart, events);
            Assert.Contains(DialogEventType.OnOptionSelected, events);
        }

        /// <summary>Selecting an option whose NextDialogId is end completes the dialog; unknown targets stay put.</summary>
        [Fact]
        public void SelectOption_ShouldEndOrStayAccordingToNextDialogId()
        {
            DialogManager manager = CreateManager();

            manager.StartDialog("first");
            manager.SelectOption(3);
            Assert.Equal("first", manager.GetCurrentDialog().Id);
            Assert.Equal(DialogStateType.Running, manager.CurrentState);

            manager.SelectOption(2);
            Assert.Equal("first", manager.GetCurrentDialog().Id);

            manager.SelectOption(1);
            Assert.Null(manager.GetCurrentDialog());
            Assert.Equal(DialogStateType.Completed, manager.CurrentState);
            Assert.Equal(string.Empty, manager.CurrentText);
            Assert.Empty(manager.GetAvailableOptionTexts());
        }

        /// <summary>Reset clears the active dialog without publishing events and keeps registered dialogs and resolver.</summary>
        [Fact]
        public void Reset_ShouldClearActiveDialogAndPreserveRegistrations()
        {
            DialogManager manager = CreateManager();
            manager.SetTextResolver(key => Table()[key]);
            List<DialogEventType> events = new List<DialogEventType>();
            manager.RegisterObserver(new RecordingObserver(events));

            manager.StartDialog("first");
            events.Clear();
            manager.Reset();

            Assert.Null(manager.GetCurrentDialog());
            Assert.Equal(DialogStateType.Idle, manager.CurrentState);
            Assert.Empty(events);
            Assert.NotNull(manager.GetDialog("first"));
            Assert.Equal("Continue", manager.ResolveText("ui.continue"));

            manager.StartDialog("first");
            Assert.Equal("First line", manager.CurrentText);
            Assert.Equal(DialogStateType.Running, manager.CurrentState);
        }

        /// <summary>Out-of-range or idle option selection is ignored like the existing API.</summary>
        [Fact]
        public void SelectOption_WhenIdleOrOutOfRange_ShouldBeIgnored()
        {
            DialogManager manager = CreateManager();
            manager.SelectOption(0);
            Assert.Equal(DialogStateType.Idle, manager.CurrentState);

            manager.StartDialog("first");
            manager.SelectOption(-1);
            manager.SelectOption(99);
            Assert.Equal("first", manager.GetCurrentDialog().Id);
        }

        /// <summary>
        /// The recording observer class
        /// </summary>
        /// <seealso cref="IDialogEventObserver"/>
        private sealed class RecordingObserver : IDialogEventObserver
        {
            /// <summary>
            /// The events
            /// </summary>
            private readonly List<DialogEventType> _events;

            /// <summary>
            /// Initializes a new instance of the <see cref="RecordingObserver"/> class
            /// </summary>
            /// <param name="events">The events</param>
            public RecordingObserver(List<DialogEventType> events)
            {
                _events = events;
            }

            /// <summary>
            /// Ons the dialog event using the specified dialog event
            /// </summary>
            /// <param name="dialogEvent">The dialog event</param>
            public void OnDialogEvent(DialogEvent dialogEvent)
            {
                _events.Add(dialogEvent.EventType);
            }
        }
    }
}
