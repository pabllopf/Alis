# Engine AI Assistant and Agent Manager

The `ai.agent` extension now includes a Rider-style AI assistant inside the Alis Engine
editor together with the existing embedded MCP server. The **Agents** tool window is the
single place to manage agents, run prompts, browse tool calls and configure the model/MCP
connection.

## Assistant window

Open it from the **Agents** sidebar button, **Tools → Agents...**, **Tools → AI Assistant...**,
**Window → Agents**, **Window → AI Assistant**, or the `AI Assistant` / `Open AI Assistant`
menu aliases. The window has three tabs:

### AI Assistant

- Workspace label (`Local | <project>`), active agent selector, Ask/Plan/Build mode selector
  and configured model reference.
- Task status line with Running, Completed, Failed and Cancelled states.
- Scrollable transcript showing user prompts, assistant responses, MCP tool calls with their
  arguments/results and errors.
- Multiline prompt box (`Describe the task for the agent`), **Send**, **Create game**,
  **Stop** and **Clear** actions.
- **Quick prompt** combo with complete game templates for platformer, arena shooter,
  endless runner, pong, puzzle and survivors genres.
- **Create game** scaffolds a playable scene and starter script directly from the prompt
  without needing a model endpoint, using the same `create_game_from_prompt` tool exposed
  over MCP.

### Agents

- Lists built-in profiles: `assistant`, `game-designer`, `gameplay-programmer`,
  `world-builder` and `qa-playtester`.
- Shows the active profile description, default mode, built-in marker and system prompt.
- Custom agents can be created with id, name, description, default mode and system prompt,
  selected as active, and removed. Built-in profiles cannot be overwritten or removed.
- Custom agents are stored in `project.agent.json` under `agents`, with `selectedAgent` and
  `mode` persisted alongside the existing MCP/provider settings.

### MCP & Model

- Existing MCP server configuration (enable/autostart, host, port, bearer token, write/delete
  permissions and file size limit).
- Provider preset, base URL, model id and optional API key used by the in-engine
  OpenAI-compatible chat runner.
- OpenCode configuration generation, endpoint copy and launch command preview.

## In-engine model runner

The model chat and tool-loop implementation lives in the AI extension itself:
`OpenAiCompatibleChatClient` (`Chat/AgentChat.cs`) and `OpenAiCompatibleAgentRunner`
(`Chat/AgentRunner.cs`). The runner calls the configured OpenAI-compatible
`<baseUrl>/chat/completions` endpoint with the active agent's system prompt, the transcript
history and the complete Alis MCP tool catalog converted to function tools.

- Supports Ollama, LM Studio, vLLM and custom OpenAI-compatible endpoints (optional bearer
  API key).
- Lists provider models through the OpenAI-compatible `<baseUrl>/models` endpoint.
- Executes tool calls in-process against the same `McpToolRegistry` served by the MCP
  transport, so the assistant and external OpenCode agents share identical project tools.
- Strips the optional `alis_` prefix used by OpenCode from tool names.
- Applies `AgentToolPolicy` per mode: Ask and Plan block mutating project/editor tools, while
  Build allows every registered tool. Custom policies can allow or deny named tools.
- Supports up to 16 tool rounds, cancellation, structured error reporting and tool-call
  transcript logging.
- Accepts any `IAgentChatClient` implementation for custom providers and deterministic tests.
- Runs tasks on a background thread so the editor remains responsive; UI updates are queued
  to the render loop when needed.
- `AgentSession` can export/import transcripts as JSON and save/load them to disk through
  `AgentTranscriptCodec`.

## Editor automation tools

The MCP registry now exposes live editor control tools. Calls from background MCP/agent
threads are queued to the UI thread by `EditorAutomationController` and drained each frame
by `SpaceWork.OnRender`; headless CLI sessions return a clear error because no editor exists.

| Tool | Purpose |
| --- | --- |
| `list_windows` | List all tool windows with visibility, sidebar side, top/bottom section and index. |
| `get_editor_state` | Active project, scene name, object/joint/clip counts, selection, play state and status. |
| `show_window` / `focus_window` / `hide_window` / `toggle_window` | Control visibility and focus by window id or alias (`scene`, `game`, `console`, `agents`, `inspector`, `project`, `assets`, `hierarchy`, `script`, etc.). |
| `set_window_visibility` | Set explicit visibility with optional focus. |
| `move_window` | Move a window to a left/right sidebar, top/bottom section, index or relative to another window. |
| `show_all_windows` / `reset_layout` | Restore visibility or reset the complete layout. |
| `apply_layout_preset` | Rearrange every window for `game-dev`, `coding`, `play` or `default`. |
| `execute_menu_action` | Run any registered editor menu action (Quit Alis is blocked). |
| `set_play_state` | `play`, `pause`, `stop`, `step` or `reset`; starting play focuses the Game window. |
| `open_scene` / `save_scene` | Load a saved scene into the editor or save the active scene. |
| `create_game_from_prompt` | Build a validated playable scene and starter script from a prompt, then open it and arrange Scene/Game/Assets/Console. |

### Layout presets

- `game-dev`: left top Hierarchy/Project/Assets/Script Editor/Node Graph/Preview; left bottom
  Console/Changes/History/Export/Video Player; right top Scene/Game/Inspector/Agents/Extensions;
  right bottom Settings/Runtime Metrics/Audio Player.
- `coding`: focuses the script editor, explorer, console and agent windows.
- `play`: puts Game/Scene first on the right and keeps Console/Settings/Metrics accessible.

## Prompt-to-game scaffolding

`GamePromptScaffolder` builds a complete deterministic scene and starter C# script from a
natural-language prompt:

- Detects a genre from keywords: `platformer`, `runner`, `arena-shooter`, `pong` or generic
  `top-down`.
- Creates a validated `SceneDocument` with world/camera, audio clips, a physics-enabled player
  with `PlayerController`, ground/platforms or arena walls, collectible triggers, patrolling or
  chasing enemies, hazards, a goal trigger, title and how-to-play text.
- Writes `Assets/Scenes/<Name>.scene.json` through `SceneStorage` and
  `Assets/Scripts/<Name>Game.cs` through `ScriptStorage` with score, lives and win condition
  starter rules.
- The agent or assistant can then refine the scene/scripts with existing MCP file, script and
  scene tools, validate scenes, load them and enter play mode.

## Tests and sample

- `1_Presentation/Extension/Ai/Agent/test/Alis.Extension.Ai.Agent.Test.csproj`: extension unit
  tests for JSON, settings, provider presets, profiles, sessions, transcripts, OpenCode config,
  MCP server/client/transports, resources, prompts, chat requests, model listing, runner tool
  loops, tool policies and error handling.
- `1_Presentation/Extension/Ai/Agent/sample/Alis.Extension.Ai.Agent.Sample.csproj`: standalone
  deterministic demo of MCP server/client, resources, prompts, chat and agent sessions.
- `1_Presentation/Engine/test/Agent/AgentAssistantTests.cs`: agent settings codec, profile
  catalog/session management, session lifecycle and system prompts, runner tool-call loop and
  error handling, window/layout/menu/play automation, prompt-to-game genres and file output,
  MCP editor/game tools, runtime task execution with live window movement, and native ImGui
  rendering of the assistant panel.
- `1_Presentation/Engine/test/Agent/AgentTests.cs`: MCP protocol, stdio/HTTP transports,
  project tools, permissions, OpenCode config, runtime lifecycle and Agents window rendering.
