# Engine Agents and MCP Server

The Alis Engine includes an optional, project-configurable agent integration implemented as
the `ai.agent` extension (`1_Presentation/Extension/Ai/Agent`). It provides:

- An embedded Model Context Protocol (MCP) server owned by the engine.
- Project-editing MCP tools for files, assets, C# scripts, scenes and extension selections.
- MCP resources and prompts support (`resources/list`, `resources/read`, `prompts/list`,
  `prompts/get`) in addition to tools.
- An MCP client with local, Streamable HTTP and stdio transports, tool proxy import,
  resource reading and prompt expansion.
- OpenAI-compatible model chat client and tool-calling agent runner with model listing,
  provider presets, tool policies and transcript persistence.
- OpenCode-compatible local (stdio) and remote (Streamable HTTP) transports.
- OpenCode configuration generation with local model provider presets (Ollama, LM Studio,
  vLLM and custom OpenAI-compatible endpoints).
- An **Agents** tool window with extension state, server controls, edit permissions and
  OpenCode generation, now extended with a Rider-style AI assistant panel, transcript,
  Ask/Plan/Build modes and an agent manager. See `docs/implementation/engine-ai-assistant.md`.

## Enabling and configuring the extension

- `ai.agent` is an optional extension in the repository extension catalog. It is enabled by
  default for new and sample projects and can be enabled or disabled per project from the
  **Extensions** window or `project.extensions.json`.
- Disabling `ai.agent` for a project stops its MCP server and prevents it from starting.
- Project agent settings are stored in `project.agent.json` at the project root. Browser
  hosts persist the same document in `localStorage` under a project-scoped `project.agent.*`
  key.

Example `project.agent.json`:

```json
{
  "schemaVersion": 1,
  "enableMcpServer": true,
  "autoStartServer": true,
  "host": "127.0.0.1",
  "port": 43710,
  "authToken": "",
  "allowFileWrites": true,
  "allowFileDeletes": true,
  "maxFileBytes": 4194304,
  "provider": "ollama",
  "baseUrl": "http://127.0.0.1:11434/v1",
  "model": "qwen3:8b"
}
```

### Agents tool window

- Open **Agents** from the right sidebar, **Tools → Agents...**, **Window → Agents**,
  **Settings → Extensions → Agents → Manage agents...**, or the `Open Agents` menu alias.
- Controls:
  - Enable/disable the MCP server for the project and start it automatically with the engine.
  - Configure host, port, optional bearer token, file write/delete permissions and max file size.
  - Select local provider preset (`ollama`, `lmstudio`, `vllm`, `openai-compatible`),
    base URL and model.
  - Start/stop the server, save settings, copy the MCP endpoint and write the OpenCode project
    configuration.
- If the extension was excluded from the engine binary at compile time, the window reports
  that the optional `Alis.Extension.Ai.Agent` assembly is not included in the build.

## MCP server transports

### Embedded HTTP server (Streamable HTTP)

- Starts automatically on `http://127.0.0.1:43710/mcp` when `ai.agent` is enabled in the
  project, `enableMcpServer` is true and `autoStartServer` is true on desktop hosts.
- If the configured port is busy, the runtime tries the next available ports and reports the
  active URL in the Agents window.
- `POST /mcp` accepts JSON-RPC 2.0 MCP messages and returns JSON responses. Notifications
  return `202 Accepted`. `DELETE /mcp` succeeds; `GET /mcp` returns `405 Method Not Allowed`
  because the server does not open an SSE stream. Responses include `Mcp-Session-Id`.
- Optional bearer authentication is enabled when `authToken` is non-empty.
- The server binds to `host` (default localhost only) and is unavailable in browser hosts.

### Local stdio server (OpenCode local MCP)

Used by OpenCode `type: "local"` servers over newline-delimited JSON-RPC:

```sh
Alis.App.Engine --mcp-server --project /path/to/project
# or when launched with dotnet:
dotnet Alis.App.Engine.dll --mcp-server --project /path/to/project
```

Headless HTTP mode is also available:

```sh
Alis.App.Engine --mcp-http --project /path/to/project --port 43710
```

The CLI also accepts `--host` and `--token` overrides.

### Protocol compatibility

- Implements the MCP `initialize` handshake for protocol revisions `2024-11-05` through
  `2025-11-25`, `ping`, `tools/list`, `tools/call`, `resources/list`, `resources/read`,
  `resources/templates/list`, `prompts/list`, `prompts/get` and `logging/setLevel`.
- `server/discover` returns `-32601 Method not found`, so OpenCode V2 probes fall back to the
  legacy initialize handshake. Generated OpenCode configurations set `"protocol": "legacy"`
  to skip the probe.
- Tools are returned on `tools/list` with JSON input schemas and called through `tools/call`
  with standard text/structured content results and `isError` on failures.
- Registered resources advertise `resources` capability and return text or base64 blob content;
  registered prompts advertise `prompts` capability, argument metadata and expanded messages.
  Existing unregistered servers keep returning empty discovery lists.

### MCP client

`McpClient` in `1_Presentation/Extension/Ai/Agent/src/Mcp/McpClient.cs` consumes any MCP server:

- Local in-process transport (`new McpClient(server)`), HTTP Streamable transport
  (`new McpClient(url, authToken)` or `McpHttpClientTransport`) and stdio process transport
  (`McpStdioClientTransport`).
- Performs `initialize` / `notifications/initialized`, `ping`, tool listing/calling,
  provider tool import (`ImportTools(registry, prefix)`) and resource/prompt calls.
- Tracks `Mcp-Session-Id`, bearer tokens and protocol errors deterministically.
- URI metadata uses `System.Uri` (`AgentSettings.BaseUrl`, `AgentModelProviderInfo.DefaultBaseUrl`,
  chat client/runner `EndpointUrl` and `ModelsEndpointUrl`, `McpHttpClientTransport.EndpointUrl`,
  MCP resource URIs and `McpHttpServer.Url`). MCP resource identifiers preserve their exact
  original text for protocol messages, and persisted settings JSON still stores `baseUrl` as text.
- Chat and MCP HTTP transports use a synchronous send helper that calls `HttpClient.Send` on
  modern target frameworks, avoiding blocked async tasks and disposal-race warnings while keeping
  synchronous editor/tool execution deterministic; legacy target frameworks fall back to awaiting
  the send task.

## MCP tools

All paths are project-relative and validated to stay inside the project root. Paths using
`..`, absolute paths, drive separators or colons are rejected. Binary assets use base64
encoding.

| Tool | Purpose |
| --- | --- |
| `get_project_info` | Project root, engine version, script/scene counts, permissions and enabled extensions. |
| `list_files` | List files/directories (recursive optional, limit, skips `bin`, `obj`, `.git`, `node_modules`). |
| `read_file` | Read text (`utf8`) or `base64` bytes with size limit. |
| `write_file` | Create/replace a file from text or base64 bytes (requires write permission). |
| `delete_file` | Delete a file (requires delete permission). |
| `create_directory` | Create a directory inside the project. |
| `list_scripts` / `read_script` | List and read project C# scripts. |
| `write_script` / `create_script` / `delete_script` | Write, template-create or delete scripts under `Assets/Scripts/`. |
| `list_scenes` / `read_scene` | List and read scene documents (`Assets/Scenes/*.scene.json`). |
| `write_scene` / `delete_scene` | Validate and save or delete a scene document. |
| `validate_scene` | Parse and validate scene JSON by value or scene name. |
| `scene_summary` | Summarize objects, camera, joints and clip collections. |
| `list_extensions` / `get_project_extensions` / `set_extension` | Inspect or change the project extension selection. |
| `list_windows` / `get_editor_state` | Inspect tool-window visibility/layout and live editor state. |
| `show_window` / `hide_window` / `toggle_window` / `focus_window` / `set_window_visibility` | Control editor tool-window visibility and focus. |
| `move_window` / `show_all_windows` / `reset_layout` / `apply_layout_preset` | Move windows, restore visibility or apply `game-dev`/`coding`/`play` layouts. |
| `execute_menu_action` / `set_play_state` / `open_scene` / `save_scene` | Run editor menu actions, control play mode and load/save scenes. |
| `create_game_from_prompt` | Generate a validated playable scene and starter script from a prompt and open it in the editor. |

After successful edit tools, the runtime refreshes the script list and asset browser in the
active editor when available.

## Optional extension lifecycle

AI agents, the assistant UI and MCP server are optional through the `ai.agent` extension:

- New projects do not enable `ai.agent` by default; enable it in the **Extensions** window
  (AI category), through `project.extensions.json`, or by using the game prompt field when
  creating a project in the Hub (which opts the new project in automatically).
- When `ai.agent` is disabled for the active project, the Agents sidebar button, Agents/AI
  Assistant menus, Settings Agents section and Agents tool window are hidden, and agent tasks,
  prompt scaffolding and MCP server startup return a disabled-extension error. The MCP CLI
  (`--mcp-server` / `--mcp-http`) also refuses to start for projects where the extension is
  disabled.
- When the extension is not compiled into the engine (`-p:AlisExtensionAiAgent=false`, or an
  export from a project without `ai.agent`), the engine still builds normally and all AI UI and
  CLI commands stay unavailable.
- Enabling the extension immediately synchronizes the runtime; disabling it stops any running
  MCP server and updates native macOS menus when present.

## OpenCode with local models

The **Agents** window writes or merges `.opencode/opencode.json` (or an existing root
`opencode.json`) without removing unrelated settings. The generated file contains:

- `mcp.servers.alis`:
  - `type: "local"` with the engine command and `--mcp-server --project <root>` by default.
  - Or `type: "remote"` with `url`, `oauth: false` and optional `Authorization` header.
  - `protocol: "legacy"`.
- A local provider preset:
  - `ollama` → `providers.ollama.settings.baseURL` (default `http://127.0.0.1:11434/v1`)
  - `lmstudio` → `providers.lmstudio.settings.baseURL` (default `http://127.0.0.1:1234/v1`)
  - `vllm` → `providers.vllm.settings.baseURL` (default `http://127.0.0.1:8000/v1`)
  - `openai-compatible` → provider id `local`, package
    `@opencode/ai/providers/openai-compatible`, `settings.baseURL` and listed model.
- Top-level `model` in `provider/model` form when a model is configured.

Generated example:

```json
{
  "$schema": "https://opencode.ai/config.json",
  "mcp": {
    "servers": {
      "alis": {
        "type": "local",
        "command": ["Alis.App.Engine", "--mcp-server", "--project", "/path/to/project"],
        "cwd": "/path/to/project",
        "protocol": "legacy"
      }
    }
  },
  "providers": {
    "ollama": {
      "settings": {
        "baseURL": "http://127.0.0.1:11434/v1"
      }
    }
  },
  "model": "ollama/qwen3:8b"
}
```

OpenCode exposes the tools as `alis_<tool-name>` (for example `alis_read_file`,
`alis_write_scene`, `alis_set_extension`). Existing project `AGENTS.md` instructions apply,
so agents are expected to edit only through the provided project-relative tools.

## Security and permissions

- The HTTP server binds to localhost by default and must be explicitly exposed to another
  host.
- `allowFileWrites=false` blocks `write_file`, `create_directory`, script/scene writes and
  extension changes.
- `allowFileDeletes=false` blocks `delete_file`, `delete_script` and `delete_scene`.
- `maxFileBytes` limits file, script and scene reads/writes.
- Required extensions such as `graphics.ui` cannot be disabled through `set_extension`.
- Browser builds keep the extension/window code but do not start the desktop MCP listener.

## Architecture

- `1_Presentation/Extension/Ai/Agent/src/Json/AgentJson.cs`: dependency-free JSON/JSONC parser
  and writer used by MCP, settings and OpenCode config.
- `1_Presentation/Extension/Ai/Agent/src/Mcp/McpServer.cs`: MCP JSON-RPC dispatcher, tool
  registry, resource/prompt registry, stdio transport and Streamable HTTP listener.
- `1_Presentation/Extension/Ai/Agent/src/Mcp/McpClient.cs`: MCP client, local/HTTP/stdio
  transports, proxy tool import and resource/prompt access.
- `1_Presentation/Extension/Ai/Agent/src/AgentSettings.cs`: `project.agent.json` model, codec
  and provider presets.
- `1_Presentation/Extension/Ai/Agent/src/AgentProfile.cs`: agent modes, built-in/custom
  profiles, merge rules and quick prompts.
- `1_Presentation/Extension/Ai/Agent/src/AgentSession.cs`: agent roster, transcript, task
  lifecycle, system prompts and transcript export/import helpers.
- `1_Presentation/Extension/Ai/Agent/src/Chat/AgentChat.cs`: provider catalog, model info and
  OpenAI-compatible chat-completions client with model listing.
- `1_Presentation/Extension/Ai/Agent/src/Chat/AgentRunner.cs`: tool policies and the
  OpenAI-compatible agent runner that executes MCP tool calls in-process.
- `1_Presentation/Extension/Ai/Agent/src/Chat/AgentTranscriptCodec.cs`: transcript JSON codec
  and file storage.
- `1_Presentation/Extension/Ai/Agent/src/OpenCodeConfigBuilder.cs`: OpenCode config
  generation, recursive merge and file writing.
- `1_Presentation/Engine/src/Agent/AlisMcpToolProvider.cs`: Alis project editing tools.
- `1_Presentation/Engine/src/Agent/AgentProjectSettingsStore.cs`: project file/browser storage.
- `1_Presentation/Engine/src/Agent/AgentRuntime.cs`: server lifecycle, automatic start/stop,
  extension gating, editor refresh and assistant task execution.
- `1_Presentation/Engine/src/Agent/AgentCli.cs`: `--mcp-server` / `--mcp-http` CLI commands.
- `1_Presentation/Engine/src/Windows/AgentsWindow.cs`: Agents tool window UI.
- `1_Presentation/Engine/src/Extensions/EngineExtensionCatalog.cs`: `ai.agent` extension entry
  and `AlisExtensionAiAgent` MSBuild flag.

Tests live in `1_Presentation/Extension/Ai/Agent/test/Alis.Extension.Ai.Agent.Test.csproj` and
`1_Presentation/Engine/test/Agent/AgentTests.cs`. The standalone extension sample is
`1_Presentation/Extension/Ai/Agent/sample/Alis.Extension.Ai.Agent.Sample.csproj`, and the
extension reference documentation is `1_Presentation/Extension/Ai/Agent/src/.docs/Alis.Extension.Ai.Agent.md`.
