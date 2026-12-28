# Alis.Extension.Ai.Agent

The AI extension for Alis Engine. It provides the shared building blocks used by the in-engine
assistant and by external MCP clients: Model Context Protocol server and client transports,
a dependency-free JSON/JSONC codec, OpenAI-compatible model chat clients and tool-calling agent
runner, agent profiles/sessions, transcript persistence, tool permissions, project settings and
OpenCode configuration generation.

The extension has no third-party runtime dependencies and is multi-targeted through the
repository `.config/Config.props` configuration.

## Features

- **MCP server**: JSON-RPC 2.0 dispatcher supporting protocol revisions `2024-11-05` through
  `2025-11-25`, `initialize`, `ping`, `tools/list`, `tools/call`, `resources/list`,
  `resources/read`, `resources/templates/list`, `prompts/list`, `prompts/get` and
  `logging/setLevel`.
- **MCP transports**: newline-delimited stdio server/client, Streamable HTTP server/client with
  optional bearer authentication and `Mcp-Session-Id` tracking, plus an in-process local client
  transport.
- **MCP client**: initialize handshake, tool listing/calling, proxy tool import with optional
  prefixes, resource listing/reading and prompt listing/expansion.
- **Model chat**: provider presets for Ollama, LM Studio, vLLM and custom OpenAI-compatible
  endpoints, model listing (`/models`), chat completions (`/chat/completions`), tool-call
  parsing and deterministic error reporting.
- **Agents**: built-in profiles (assistant, game designer, gameplay programmer, world builder,
  QA playtester), custom profiles, Ask/Plan/Build modes, agent sessions, task lifecycle,
  transcript export/import and files, and allow/deny tool policies.
- **In-engine tool loop**: `OpenAiCompatibleAgentRunner` drives model tool calls against any
  `McpToolRegistry`, strips OpenCode `alis_` tool prefixes, respects tool policies and reports
  tool invocations.
- **Settings and OpenCode**: `project.agent.json` codec, model reference helpers, OpenCode
  local/remote MCP configuration generation, recursive JSONC merge and config writing.

## Quick start

### MCP server and client

```csharp
using Alis.Extension.Ai.Agent;

McpToolRegistry registry = new McpToolRegistry();
registry.Register("echo", "Echoes text.",
    """{"type":"object","properties":{"text":{"type":"string"}},"required":["text"]}""",
    arguments => McpToolResult.Success(AgentJson.GetString(arguments, "text")));

McpServer server = new McpServer(registry, "Alis project MCP server.");
server.RegisterResource(new McpResourceDefinition("alis://readme", "readme", "Readme", "text/plain",
    () => McpResourceContent.FromText("Project notes")));
server.RegisterPrompt(new McpPromptDefinition("brief", "Game brief",
    new[] { new McpPromptArgument("genre", "Game genre", true) },
    args => new McpPromptResult
    {
        Messages = new List<McpPromptMessage>
        {
            new McpPromptMessage("user", "Design a " + args["genre"] + " game.")
        }
    }));

using McpClient client = new McpClient(server);
client.Initialize(out string error);
McpToolResult result = client.CallTool("echo",
    new Dictionary<string, object> { ["text"] = "hello" });
```

For a remote engine server use `new McpClient(url, authToken)` or construct
`McpHttpClientTransport`. For local processes use `McpStdioClientTransport(command, arguments,
workingDirectory, environment)`. `client.ImportTools(registry, "remote_")` registers remote tools
as local proxy tools.

### Chat client and agent runner

```csharp
AgentSettings settings = new AgentSettings
{
    Provider = "ollama",
    BaseUrl = "http://127.0.0.1:11434/v1",
    Model = "qwen3:8b"
};

using OpenAiCompatibleAgentRunner runner = new OpenAiCompatibleAgentRunner(settings);
runner.TryListModels(out List<AgentModelInfo> models, out string listError);
runner.ToolPolicy = AgentToolPolicy.ForMode(AgentModes.Build);

AgentSession session = new AgentSession();
session.Configure(null, AgentProfileCatalog.GameplayProgrammerId, AgentModes.Build);
session.BeginTask("Create a platformer", null);

AgentRunResult result = runner.Run(
    session.BuildSystemPrompt("/path/to/project"),
    session.GetMessages(),
    registry,
    invocation => session.RecordToolCall(invocation.ToolName, invocation.ResultText, invocation.IsError),
    CancellationToken.None);
```

`OpenAiCompatibleAgentRunner` accepts any `IAgentChatClient` implementation through its
alternative constructor, which makes the tool loop testable without HTTP. `AgentToolPolicy`
supports allow-all, allow-only, denylists and `ForMode(...)`; Ask and Plan modes block mutating
project/editor tools while Build mode allows every registered tool.

### Persistence and configuration

- `AgentSettingsCodec.Serialize` / `TryDeserialize` handle `project.agent.json`.
- `AgentSession.ExportTranscript`, `ImportTranscript`, `SaveTranscript` and `LoadTranscript`
  persist chat history with `AgentTranscriptCodec`.
- `OpenCodeConfigBuilder.BuildConfig` / `WriteConfig` generate or merge
  `.opencode/opencode.json` for local stdio or remote HTTP MCP servers and local model providers.

## Architecture

| File | Responsibility |
| --- | --- |
| `Json/AgentJson.cs` | Dependency-free JSON/JSONC parser, writer, clone and recursive merge. |
| `AgentSettings.cs` | Project agent settings model, codec and provider presets. |
| `AgentProfile.cs` | Modes, profiles, built-in agent catalog, merge rules and quick prompts. |
| `AgentSession.cs` | Thread-safe agent roster, mode, transcript, task lifecycle and system prompt. |
| `OpenCodeConfigBuilder.cs` | OpenCode configuration generation and file merge/write. |
| `Chat/AgentChat.cs` | Provider catalog, chat message/request/response models and OpenAI-compatible chat client. |
| `Chat/AgentRunner.cs` | Tool policy and OpenAI-compatible tool-calling agent runner. |
| `Chat/AgentTranscriptCodec.cs` | Transcript JSON codec and file storage. |
| `Mcp/McpServer.cs` | Tool registry, MCP server dispatcher, resources/prompts, stdio and HTTP servers. |
| `Mcp/McpClient.cs` | MCP client, local/HTTP/stdio transports, tool/resource/prompt calls and proxy import. |

## Tests and sample

- `test/Alis.Extension.Ai.Agent.Test.csproj` contains unit tests for JSON, settings, profiles,
  sessions, transcripts, OpenCode config, MCP server/client/transports, resources, prompts, chat
  requests, model listing, runner tool loops, policies and error paths.
- `sample/Alis.Extension.Ai.Agent.Sample.csproj` runs a deterministic end-to-end demo of the
  MCP server/client, resources, prompts, agent session and chat runner without network access.

```sh
dotnet test 1_Presentation/Extension/Ai/Agent/test/Alis.Extension.Ai.Agent.Test.csproj
dotnet run --project 1_Presentation/Extension/Ai/Agent/sample/Alis.Extension.Ai.Agent.Sample.csproj
```
