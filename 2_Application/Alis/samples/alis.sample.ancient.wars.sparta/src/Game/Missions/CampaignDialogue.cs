//  --------------------------------------------------------------------------
//  File:CampaignDialogue.cs
//  Alis Sample RTS - campaign narrative dialogues powered by the Alis dialogue extension
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Data.Json;
using Alis.Extension.Language.Dialogue;
using Alis.Extension.Language.Dialogue.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Missions
{
    /// <summary>
    ///     Loads campaign dialogue trees from <c>campaign_dialogues.json</c> and drives them
    ///     through <see cref="DialogManager" /> with a localization text resolver.
    /// </summary>
    public sealed class CampaignDialogue
    {
        /// <summary>
        /// The story class
        /// </summary>
        private sealed class Story
        {
            /// <summary>
            /// The empty
            /// </summary>
            public string Id = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string StartId = string.Empty;
            /// <summary>
            /// The node
            /// </summary>
            public List<Node> Nodes = new List<Node>();
        }

        /// <summary>
        /// The node class
        /// </summary>
        private sealed class Node
        {
            /// <summary>
            /// The empty
            /// </summary>
            public string Id = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string SpeakerKey = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string TextKey = string.Empty;
            /// <summary>
            /// The option
            /// </summary>
            public List<Option> Options = new List<Option>();
        }

        /// <summary>
        /// The option class
        /// </summary>
        private sealed class Option
        {
            /// <summary>
            /// The empty
            /// </summary>
            public string TextKey = string.Empty;
            /// <summary>
            /// The empty
            /// </summary>
            public string NextId = string.Empty;
        }

        /// <summary>
        /// The ordinal
        /// </summary>
        private readonly Dictionary<string, Story> _stories = new Dictionary<string, Story>(StringComparer.Ordinal);
        /// <summary>
        /// The ordinal
        /// </summary>
        private readonly Dictionary<string, string> _speakers = new Dictionary<string, string>(StringComparer.Ordinal);
        /// <summary>
        /// The dialog manager
        /// </summary>
        private DialogManager _manager = new DialogManager();
        /// <summary>
        /// The story
        /// </summary>
        private Story _story;

        /// <summary>Creates the dialogue catalogue by reading the embedded mission dialogue resource.</summary>
        public CampaignDialogue()
        {
            Load(GameDatabase.ReadEmbeddedResource("campaign_dialogues.json"));
        }

        /// <summary>Id of the active story, or empty when none was started.</summary>
        public string ActiveStoryId => _story?.Id ?? string.Empty;

        /// <summary>True while a dialog node is active.</summary>
        public bool IsActive => _manager.GetCurrentDialog() != null;

        /// <summary>True once an active story reached its terminal option.</summary>
        public bool Finished
        {
            get
            {
                DialogStateType state = _manager.CurrentState;
                return state == DialogStateType.Completed || state == DialogStateType.Idle;
            }
        }

        /// <summary>Underlying Alis dialogue manager (exposed for diagnostics and tests).</summary>
        public DialogManager Manager => _manager;

        /// <summary>Number of loaded dialogue stories.</summary>
        public int StoryCount => _stories.Count;

        /// <summary>Translation key of the active speaker, or empty when inactive.</summary>
        public string CurrentSpeakerKey
        {
            get
            {
                Dialog dialog = _manager.GetCurrentDialog();
                return dialog != null && _speakers.TryGetValue(dialog.Id, out string key) ? key : string.Empty;
            }
        }

        /// <summary>Resolved speaker label in the active language.</summary>
        public string CurrentSpeaker => string.IsNullOrEmpty(CurrentSpeakerKey) ? string.Empty : Loc.T(CurrentSpeakerKey);

        /// <summary>Resolved body text of the active dialog in the active language.</summary>
        public string CurrentText => _manager.CurrentText;

        /// <summary>Resolved option labels of the active dialog in display order.</summary>
        public IReadOnlyList<string> CurrentOptions => _manager.GetAvailableOptionTexts();

        /// <summary>Maps a mission id and skirmish flag to its dialogue story id.</summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="skirmish">True for a generated skirmish battle.</param>
        /// <returns>Story id.</returns>
        public static string StoryForMission(string missionId, bool skirmish)
        {
            if (skirmish)
            {
                return "skirmish";
            }

            switch (FrontEndCatalog.CampaignIndexForMission(missionId))
            {
                case 1: return "persian";
                case 2: return "egyptian";
                default: return "lacedaemonian";
            }
        }

        /// <summary>Starts a story from its first dialog node.</summary>
        /// <param name="storyId">Story id (lacedaemonian, persian, egyptian or skirmish).</param>
        /// <returns>True when the story exists and started.</returns>
        public bool Start(string storyId)
        {
            if (string.IsNullOrEmpty(storyId) || !_stories.TryGetValue(storyId, out Story story))
            {
                return false;
            }

            _story = story;
            _manager = CreateManager(story);
            _manager.SetTextResolver(text => Loc.T(text));
            _manager.StartDialog(story.StartId);
            return _manager.GetCurrentDialog() != null;
        }

        /// <summary>Starts the story associated with a mission or skirmish.</summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="skirmish">True for a skirmish.</param>
        /// <returns>True when started.</returns>
        public bool StartForMission(string missionId, bool skirmish)
        {
            return Start(StoryForMission(missionId, skirmish));
        }

        /// <summary>Selects one of the current dialog options by index.</summary>
        /// <param name="optionIndex">Zero-based option index.</param>
        /// <returns>True when the option was accepted.</returns>
        public bool SelectOption(int optionIndex)
        {
            if (!IsActive)
            {
                return false;
            }

            IReadOnlyList<string> options = CurrentOptions;
            if (optionIndex < 0 || optionIndex >= options.Count)
            {
                return false;
            }

            _manager.SelectOption(optionIndex);
            return true;
        }

        /// <summary>Ends any active dialog immediately.</summary>
        public void Cancel()
        {
            _manager.EndDialog();
            _manager.Reset();
            _story = null;
        }

        /// <summary>
        /// Creates the manager using the specified story
        /// </summary>
        /// <param name="story">The story</param>
        /// <returns>The manager</returns>
        private DialogManager CreateManager(Story story)
        {
            DialogManager manager = new DialogManager();
            foreach (Node node in story.Nodes)
            {
                Dialog dialog = new Dialog(node.Id, node.TextKey);
                foreach (Option option in node.Options)
                {
                    dialog.AddOption(new DialogOption(option.TextKey, null) { NextDialogId = option.NextId });
                }

                manager.AddDialog(dialog);
            }

            return manager;
        }

        /// <summary>
        /// Loads the json
        /// </summary>
        /// <param name="json">The json</param>
        private void Load(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json, JsonRead.DocumentOptions);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !JsonRead.TryGet(root, "stories", out JsonElement stories) ||
                stories.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            foreach (JsonElement storyElement in stories.EnumerateArray())
            {
                Story story = new Story
                {
                    Id = JsonRead.StringValue(storyElement, "id"),
                    StartId = JsonRead.StringValue(storyElement, "start")
                };
                if (string.IsNullOrEmpty(story.Id) || string.IsNullOrEmpty(story.StartId))
                {
                    continue;
                }

                if (JsonRead.TryGet(storyElement, "nodes", out JsonElement nodes) && nodes.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement nodeElement in nodes.EnumerateArray())
                    {
                        Node node = new Node
                        {
                            Id = JsonRead.StringValue(nodeElement, "id"),
                            SpeakerKey = JsonRead.StringValue(nodeElement, "speaker"),
                            TextKey = JsonRead.StringValue(nodeElement, "text")
                        };
                        if (string.IsNullOrEmpty(node.Id) || string.IsNullOrEmpty(node.TextKey))
                        {
                            continue;
                        }

                        if (JsonRead.TryGet(nodeElement, "options", out JsonElement options) && options.ValueKind == JsonValueKind.Array)
                        {
                            foreach (JsonElement optionElement in options.EnumerateArray())
                            {
                                string textKey = JsonRead.StringValue(optionElement, "text");
                                if (!string.IsNullOrEmpty(textKey))
                                {
                                    node.Options.Add(new Option
                                    {
                                        TextKey = textKey,
                                        NextId = JsonRead.StringValue(optionElement, "next")
                                    });
                                }
                            }
                        }

                        story.Nodes.Add(node);
                        _speakers[node.Id] = node.SpeakerKey;
                    }
                }

                if (story.Nodes.Count > 0)
                {
                    _stories[story.Id] = story;
                }
            }
        }
    }
}
