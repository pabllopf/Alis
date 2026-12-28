using System;
using System.Collections.Generic;

namespace Alis.Extension.Ai.Agent
{
    /// <summary>
    ///     Canonical agent execution modes matching the Ask / Plan / Build selector used by
    ///     Rider-style AI assistants.
    /// </summary>
    public static class AgentModes
    {
        /// <summary>Answer questions and explain the project without editing it.</summary>
        public const string Ask = "ask";

        /// <summary>Investigate and propose a plan before making changes.</summary>
        public const string Plan = "plan";

        /// <summary>Edit the project, run tools and drive the editor to complete the task.</summary>
        public const string Build = "build";

        /// <summary>Gets the supported mode identifiers in display order.</summary>
        public static readonly string[] All = {Ask, Plan, Build};

        /// <summary>Normalizes a mode identifier to one of the supported values.</summary>
        public static string Normalize(string mode)
        {
            string value = (mode ?? string.Empty).Trim().ToLowerInvariant();
            if (value == Ask || value == Plan || value == Build)
            {
                return value;
            }

            return Build;
        }

        /// <summary>Gets the human-readable label for a mode.</summary>
        public static string GetLabel(string mode)
        {
            switch (Normalize(mode))
            {
                case Ask:
                    return "Ask";
                case Plan:
                    return "Plan";
                default:
                    return "Build";
            }
        }
    }

    /// <summary>
    ///     Defines one selectable AI agent role: its identity, default mode and system prompt.
    ///     Built-in profiles ship with the extension; users can add or remove custom profiles.
    /// </summary>
    public sealed class AgentProfile
    {
        /// <summary>Gets or sets the stable lowercase agent identifier.</summary>
        public string Id { get; set; } = "assistant";

        /// <summary>Gets or sets the display name.</summary>
        public string Name { get; set; } = "Assistant";

        /// <summary>Gets or sets a short description shown in the agent manager.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the role-specific system prompt.</summary>
        public string SystemPrompt { get; set; } = string.Empty;

        /// <summary>Gets or sets the preferred execution mode.</summary>
        public string Mode { get; set; } = AgentModes.Build;

        /// <summary>Gets or sets whether this profile is provided built-in.</summary>
        public bool BuiltIn { get; set; }

        /// <summary>Creates a normalized deep copy of the profile.</summary>
        public AgentProfile Clone()
        {
            AgentProfile copy = new AgentProfile
            {
                Id = Id,
                Name = Name,
                Description = Description,
                SystemPrompt = SystemPrompt,
                Mode = Mode,
                BuiltIn = BuiltIn
            };
            copy.Normalize();
            return copy;
        }

        /// <summary>Normalizes identifiers, labels and defaults.</summary>
        public void Normalize()
        {
            Id = NormalizeId(Id);
            Name = (Name ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(Name))
            {
                Name = string.IsNullOrEmpty(Id) ? "Assistant" : Id;
            }

            Description = (Description ?? string.Empty).Trim();
            SystemPrompt = (SystemPrompt ?? string.Empty).Trim();
            Mode = AgentModes.Normalize(Mode);
        }

        /// <summary>Converts the profile into a JSON-compatible object tree.</summary>
        public Dictionary<string, object> ToJson()
        {
            AgentProfile normalized = Clone();
            return new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["id"] = normalized.Id,
                ["name"] = normalized.Name,
                ["description"] = normalized.Description,
                ["systemPrompt"] = normalized.SystemPrompt,
                ["mode"] = normalized.Mode,
                ["builtIn"] = normalized.BuiltIn
            };
        }

        /// <summary>Reads a profile from a JSON-compatible object tree.</summary>
        public static AgentProfile FromJson(Dictionary<string, object> data)
        {
            AgentProfile profile = new AgentProfile
            {
                Id = AgentJson.GetString(data, "id", string.Empty),
                Name = AgentJson.GetString(data, "name", string.Empty),
                Description = AgentJson.GetString(data, "description", string.Empty),
                SystemPrompt = AgentJson.GetString(data, "systemPrompt", string.Empty),
                Mode = AgentJson.GetString(data, "mode", AgentModes.Build),
                BuiltIn = AgentJson.GetBool(data, "builtIn", false)
            };
            profile.Normalize();
            return profile;
        }

        /// <summary>Normalizes an agent identifier into lowercase kebab case.</summary>
        public static string NormalizeId(string id)
        {
            string value = (id ?? string.Empty).Trim().ToLowerInvariant();
            if (value.Length == 0)
            {
                return "assistant";
            }

            System.Text.StringBuilder builder = new System.Text.StringBuilder(value.Length);
            bool lastDash = false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-')
                {
                    builder.Append(c);
                    lastDash = c == '-';
                }
                else if (c == ' ' || c == '.')
                {
                    if (!lastDash && builder.Length > 0)
                    {
                        builder.Append('-');
                        lastDash = true;
                    }
                }
            }

            string normalized = builder.ToString().Trim('-');
            return normalized.Length == 0 ? "assistant" : normalized;
        }
    }

    /// <summary>
    ///     Built-in agent roster and merge rules. Custom profiles can add roles or override
    ///     defaults while built-in roles remain available when the project has no customization.
    /// </summary>
    public static class AgentProfileCatalog
    {
        /// <summary>General-purpose assistant identifier.</summary>
        public const string AssistantId = "assistant";

        /// <summary>Game designer identifier.</summary>
        public const string GameDesignerId = "game-designer";

        /// <summary>Gameplay programmer identifier.</summary>
        public const string GameplayProgrammerId = "gameplay-programmer";

        /// <summary>World and content builder identifier.</summary>
        public const string WorldBuilderId = "world-builder";

        /// <summary>QA playtester identifier.</summary>
        public const string QaPlaytesterId = "qa-playtester";

        /// <summary>
        /// The shared workflow
        /// </summary>
        private const string SharedWorkflow =
            "You work inside the Alis Engine editor. Use the built-in MCP tools to inspect and edit " +
            "project files, Assets/Scripts C# files and Assets/Scenes scene documents. You can also drive " +
            "the editor: use list_windows/get_editor_state to inspect the workspace, show_window, hide_window, " +
            "toggle_window, move_window, show_all_windows and reset_layout to arrange tool windows, " +
            "execute_menu_action for editor commands, open_scene to load a scene, save_scene to persist it " +
            "and set_play_state to play, pause or stop the game. Always validate scenes with validate_scene " +
            "and keep changes inside the project root.";

        /// <summary>
        /// The game workflow
        /// </summary>
        private const string GameWorkflow =
            "When the user asks for a complete game from a prompt, first call create_game_from_prompt to " +
            "generate a playable scene and starter script, then refine gameplay with write_script, " +
            "write_file and write_scene. Validate every scene, open it in the editor, focus the Scene, Game, " +
            "Assets and Console windows as needed, and set the play state to play when the game is ready.";

        /// <summary>Returns fresh copies of all built-in agent profiles.</summary>
        public static List<AgentProfile> CreateDefaults()
        {
            return new List<AgentProfile>
            {
                new AgentProfile
                {
                    Id = AssistantId,
                    Name = "Assistant",
                    Description = "General game development copilot that can edit the project and arrange editor windows.",
                    Mode = AgentModes.Build,
                    BuiltIn = true,
                    SystemPrompt = SharedWorkflow + " " + GameWorkflow
                },
                new AgentProfile
                {
                    Id = GameDesignerId,
                    Name = "Game Designer",
                    Description = "Turns a short prompt into a complete game concept, rules, progression and scene plan.",
                    Mode = AgentModes.Plan,
                    BuiltIn = true,
                    SystemPrompt = "You are a senior game designer. Clarify the core loop, controls, goal, enemies, " +
                                   "scoring, difficulty curve and win/lose conditions, then translate the concept into " +
                                   "a concrete scene layout and script plan for Alis Engine. " + SharedWorkflow + " " + GameWorkflow
                },
                new AgentProfile
                {
                    Id = GameplayProgrammerId,
                    Name = "Gameplay Programmer",
                    Description = "Writes C# gameplay scripts and scene behaviors for players, enemies, pickups and rules.",
                    Mode = AgentModes.Build,
                    BuiltIn = true,
                    SystemPrompt = "You are a gameplay programmer for Alis Engine. Implement deterministic, readable " +
                                   "gameplay systems: movement, collisions, scoring, health, spawning, objectives and " +
                                   "menus. Prefer engine scene behaviors, actions and script attachments over ad-hoc " +
                                   "hacks, and test changes in play mode. " + SharedWorkflow + " " + GameWorkflow
                },
                new AgentProfile
                {
                    Id = WorldBuilderId,
                    Name = "World Builder",
                    Description = "Assembles scenes, platforms, hazards, decorations, cameras and audio into playable levels.",
                    Mode = AgentModes.Build,
                    BuiltIn = true,
                    SystemPrompt = "You are a level and world builder for Alis Engine. Compose readable scenes with " +
                                   "clear camera framing, platforms or arenas, objectives, hazards, collectibles, " +
                                   "audio clips and text indicators. Validate scene documents and arrange the editor " +
                                   "windows so the scene, inspector, assets and game view stay visible. " + SharedWorkflow + " " + GameWorkflow
                },
                new AgentProfile
                {
                    Id = QaPlaytesterId,
                    Name = "QA Playtester",
                    Description = "Inspects scenes, finds gameplay or validation problems and reports concrete fixes.",
                    Mode = AgentModes.Ask,
                    BuiltIn = true,
                    SystemPrompt = "You are a QA playtester for Alis Engine. Inspect scripts, scenes and project files, " +
                                   "validate scenes, look for broken references, impossible objectives, missing input " +
                                   "handling and visual issues. Report prioritized, actionable findings with exact file " +
                                   "or tool fix suggestions. " + SharedWorkflow
                }
            };
        }

        /// <summary>Merges built-in profiles with sanitized custom profiles, preserving order.</summary>
        public static List<AgentProfile> Merge(IEnumerable<AgentProfile> customAgents)
        {
            List<AgentProfile> defaults = CreateDefaults();
            Dictionary<string, AgentProfile> merged = new Dictionary<string, AgentProfile>(StringComparer.Ordinal);
            List<string> order = new List<string>();
            for (int i = 0; i < defaults.Count; i++)
            {
                AgentProfile profile = defaults[i].Clone();
                merged[profile.Id] = profile;
                order.Add(profile.Id);
            }

            if (customAgents != null)
            {
                foreach (AgentProfile candidate in customAgents)
                {
                    if (candidate == null)
                    {
                        continue;
                    }

                    AgentProfile profile = candidate.Clone();
                    if (merged.TryGetValue(profile.Id, out AgentProfile existing) && existing.BuiltIn)
                    {
                        // Built-in profiles cannot be overridden by project configuration.
                        continue;
                    }

                    if (!merged.ContainsKey(profile.Id))
                    {
                        order.Add(profile.Id);
                    }

                    merged[profile.Id] = profile;
                }
            }

            List<AgentProfile> result = new List<AgentProfile>(order.Count);
            for (int i = 0; i < order.Count; i++)
            {
                result.Add(merged[order[i]].Clone());
            }

            return result;
        }

        /// <summary>Finds a profile by identifier, returning the assistant profile when missing.</summary>
        public static AgentProfile Find(IEnumerable<AgentProfile> profiles, string id)
        {
            string normalized = AgentProfile.NormalizeId(id);
            if (profiles != null)
            {
                foreach (AgentProfile profile in profiles)
                {
                    if (profile != null && string.Equals(profile.Id, normalized, StringComparison.Ordinal))
                    {
                        return profile.Clone();
                    }
                }
            }

            return CreateDefaults()[0];
        }

        /// <summary>Removes duplicates and built-in markers from user-managed custom profiles.</summary>
        public static List<AgentProfile> SanitizeCustom(IEnumerable<AgentProfile> agents)
        {
            List<AgentProfile> result = new List<AgentProfile>();
            if (agents == null)
            {
                return result;
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (AgentProfile candidate in agents)
            {
                if (candidate == null)
                {
                    continue;
                }

                AgentProfile profile = candidate.Clone();
                profile.BuiltIn = false;
                if (seen.Add(profile.Id))
                {
                    result.Add(profile);
                }
            }

            return result;
        }
    }

    /// <summary>One quick-start prompt offered by the in-engine assistant panel.</summary>
    public sealed class AgentQuickPrompt
    {
        /// <summary>Initializes a quick prompt.</summary>
        public AgentQuickPrompt(string title, string prompt)
        {
            Title = title ?? string.Empty;
            Prompt = prompt ?? string.Empty;
        }

        /// <summary>Gets the short button label.</summary>
        public string Title { get; }

        /// <summary>Gets the full prompt inserted into the task box.</summary>
        public string Prompt { get; }
    }

    /// <summary>Built-in prompt library for creating complete games from short prompts.</summary>
    public static class AgentPromptLibrary
    {
        /// <summary>Gets quick prompts grouped by common game genres.</summary>
        public static List<AgentQuickPrompt> CreateQuickPrompts()
        {
            return new List<AgentQuickPrompt>
            {
                new AgentQuickPrompt("Platformer",
                    "Create a complete 2D platformer game with running, jumping, coins, patrolling enemies, hazards and a goal. Arrange the editor windows and make it playable."),
                new AgentQuickPrompt("Arena Shooter",
                    "Create a complete top-down arena shooter with a controllable hero, moving enemies, collectibles, score rules and a victory condition. Validate and play it."),
                new AgentQuickPrompt("Endless Runner",
                    "Create a complete endless runner game with auto-scrolling obstacles, collectibles, increasing difficulty and a score-based game over. Make it playable and show the Game view."),
                new AgentQuickPrompt("Pong",
                    "Create a complete pong game with two paddles, a bouncing ball, score rules and a winning score. Put the scene together and test play mode."),
                new AgentQuickPrompt("Puzzle",
                    "Create a complete collection puzzle game with a player, collectible objectives, hazards, timer pressure and a clear win state. Validate everything and arrange the workspace."),
                new AgentQuickPrompt("Survivors",
                    "Create a complete wave survival game with a hero, enemy waves, collectible upgrades and a final victory condition. Make it playable and organize the editor windows.")
            };
        }
    }
}
