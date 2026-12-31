using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace Alis.Extension.Ai.Agent
{
    /// <summary>Describes one MCP tool exposed by the engine.</summary>
    public sealed class McpToolDefinition
    {
        /// <summary>Initializes a tool definition.</summary>
        public McpToolDefinition(string name, string description, Dictionary<string, object> inputSchema,
            Func<Dictionary<string, object>, McpToolResult> handler)
        {
            Name = name ?? string.Empty;
            Description = description ?? string.Empty;
            InputSchema = inputSchema ?? new Dictionary<string, object>(StringComparer.Ordinal);
            Handler = handler;
        }

        /// <summary>Gets the tool name used by MCP clients.</summary>
        public string Name { get; }

        /// <summary>Gets the tool description shown to models.</summary>
        public string Description { get; }

        /// <summary>Gets the JSON schema object describing tool arguments.</summary>
        public Dictionary<string, object> InputSchema { get; }

        /// <summary>Gets the handler that executes the tool.</summary>
        public Func<Dictionary<string, object>, McpToolResult> Handler { get; }
    }

    /// <summary>Result returned from an MCP tool invocation.</summary>
    public sealed class McpToolResult
    {
        /// <summary>Gets whether the tool invocation failed.</summary>
        public bool IsError { get; private set; }

        /// <summary>Gets the text content returned to the model.</summary>
        public string Text { get; private set; } = string.Empty;

        /// <summary>Gets optional structured JSON content.</summary>
        public object StructuredContent { get; private set; }

        /// <summary>Creates a successful text result.</summary>
        public static McpToolResult Success(string text, object structured = null)
        {
            return new McpToolResult {IsError = false, Text = text ?? string.Empty, StructuredContent = structured};
        }

        /// <summary>Creates a successful JSON result.</summary>
        public static McpToolResult Json(object payload)
        {
            return Success(AgentJson.Serialize(payload, false), payload);
        }

        /// <summary>Creates a failed result.</summary>
        public static McpToolResult Error(string message)
        {
            return new McpToolResult {IsError = true, Text = message ?? "Tool failed."};
        }
    }

    /// <summary>Content returned when reading an MCP resource.</summary>
    public sealed class McpResourceContent
    {
        /// <summary>Gets or sets the resource URI.</summary>
        public Uri Uri { get; set; }

        /// <summary>Gets or sets the MIME type.</summary>
        public string MimeType { get; set; } = string.Empty;

        /// <summary>Gets or sets the text content for text resources.</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>Gets or sets the base64 content for binary resources.</summary>
        public string Blob { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the content is binary and serialized as base64.</summary>
        public bool IsBinary { get; set; }

        /// <summary>Creates a text resource content object.</summary>
        public static McpResourceContent FromText(string text, string mimeType = "text/plain")
        {
            return new McpResourceContent
            {
                Text = text ?? string.Empty,
                MimeType = mimeType ?? string.Empty,
                IsBinary = false
            };
        }

        /// <summary>Creates a binary resource content object from base64 data.</summary>
        public static McpResourceContent FromBase64(string base64, string mimeType = "application/octet-stream")
        {
            return new McpResourceContent
            {
                Blob = base64 ?? string.Empty,
                MimeType = mimeType ?? string.Empty,
                IsBinary = true
            };
        }
    }

    /// <summary>Describes one MCP resource and its content handler.</summary>
    public sealed class McpResourceDefinition
    {
        /// <summary>Initializes a resource definition.</summary>
        public McpResourceDefinition(string uri, string name, string description, string mimeType,
            Func<McpResourceContent> handler)
        {
            Uri = McpUri.TryParse(uri);
            Name = name ?? string.Empty;
            Description = description ?? string.Empty;
            MimeType = mimeType ?? string.Empty;
            Handler = handler ?? throw new ArgumentNullException(nameof(handler));
        }

        /// <summary>Gets the stable resource URI.</summary>
        public Uri Uri { get; }

        /// <summary>Gets the resource display name.</summary>
        public string Name { get; }

        /// <summary>Gets the resource description shown to clients.</summary>
        public string Description { get; }

        /// <summary>Gets the default MIME type advertised to clients.</summary>
        public string MimeType { get; }

        /// <summary>Gets the handler that loads the resource content.</summary>
        public Func<McpResourceContent> Handler { get; }
    }

    /// <summary>One argument accepted by an MCP prompt.</summary>
    public sealed class McpPromptArgument
    {
        /// <summary>Initializes a prompt argument.</summary>
        public McpPromptArgument(string name, string description, bool required = false)
        {
            Name = name ?? string.Empty;
            Description = description ?? string.Empty;
            Required = required;
        }

        /// <summary>Gets the argument name.</summary>
        public string Name { get; }

        /// <summary>Gets the argument description.</summary>
        public string Description { get; }

        /// <summary>Gets whether the argument is required.</summary>
        public bool Required { get; }
    }

    /// <summary>One message returned by an MCP prompt.</summary>
    public sealed class McpPromptMessage
    {
        /// <summary>Initializes a prompt message.</summary>
        public McpPromptMessage(string role, string content)
        {
            Role = string.IsNullOrWhiteSpace(role) ? "user" : role.Trim();
            Content = content ?? string.Empty;
        }

        /// <summary>Gets the message role, typically user or assistant.</summary>
        public string Role { get; }

        /// <summary>Gets the text content.</summary>
        public string Content { get; }
    }

    /// <summary>Result returned when expanding an MCP prompt.</summary>
    public sealed class McpPromptResult
    {
        /// <summary>Gets or sets the optional prompt description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the ordered prompt messages.</summary>
        public List<McpPromptMessage> Messages { get; set; } = new List<McpPromptMessage>();
    }

    /// <summary>Describes one reusable MCP prompt and its expansion handler.</summary>
    public sealed class McpPromptDefinition
    {
        /// <summary>Initializes a prompt definition.</summary>
        public McpPromptDefinition(string name, string description, IReadOnlyList<McpPromptArgument> arguments,
            Func<Dictionary<string, string>, McpPromptResult> handler)
        {
            Name = name ?? string.Empty;
            Description = description ?? string.Empty;
            Arguments = arguments != null
                ? new List<McpPromptArgument>(arguments)
                : new List<McpPromptArgument>();
            Handler = handler ?? throw new ArgumentNullException(nameof(handler));
        }

        /// <summary>Gets the stable prompt name.</summary>
        public string Name { get; }

        /// <summary>Gets the prompt description.</summary>
        public string Description { get; }

        /// <summary>Gets the declared prompt arguments.</summary>
        public IReadOnlyList<McpPromptArgument> Arguments { get; }

        /// <summary>Gets the handler that expands the prompt with named arguments.</summary>
        public Func<Dictionary<string, string>, McpPromptResult> Handler { get; }
    }

    /// <summary>Registry of MCP tools exposed by the engine.</summary>
    public sealed class McpToolRegistry
    {
        /// <summary>
        /// The mcp tool definition
        /// </summary>
        private readonly List<McpToolDefinition> _definitions = new List<McpToolDefinition>();
        /// <summary>
        /// The ordinal
        /// </summary>
        private readonly Dictionary<string, McpToolDefinition> _byName =
            new Dictionary<string, McpToolDefinition>(StringComparer.Ordinal);

        /// <summary>Gets the number of registered tools.</summary>
        public int Count => _definitions.Count;

        /// <summary>Gets a snapshot of registered tool definitions.</summary>
        public IReadOnlyList<McpToolDefinition> Definitions => _definitions;

        /// <summary>Registers a tool with a JSON schema string.</summary>
        public void Register(string name, string description, string inputSchemaJson,
            Func<Dictionary<string, object>, McpToolResult> handler)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Tool name is required.", nameof(name));
            }

            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            Dictionary<string, object> schema = null;
            if (!string.IsNullOrWhiteSpace(inputSchemaJson) &&
                AgentJson.TryParse(inputSchemaJson, out object parsed, out _))
            {
                schema = AgentJson.AsObject(parsed);
            }

            if (schema == null)
            {
                schema = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["type"] = "object",
                    ["properties"] = new Dictionary<string, object>(StringComparer.Ordinal)
                };
            }

            McpToolDefinition definition = new McpToolDefinition(name.Trim(), description, schema, handler);
            if (_byName.TryGetValue(definition.Name, out McpToolDefinition existing))
            {
                _definitions.Remove(existing);
            }

            _byName[definition.Name] = definition;
            _definitions.Add(definition);
        }

        /// <summary>Executes a tool by name. Unknown tools return an error result.</summary>
        public McpToolResult Call(string name, Dictionary<string, object> arguments)
        {
            if (string.IsNullOrWhiteSpace(name) || !_byName.TryGetValue(name.Trim(), out McpToolDefinition definition))
            {
                return McpToolResult.Error("Unknown tool: " + (name ?? string.Empty));
            }

            try
            {
                return definition.Handler(arguments ?? new Dictionary<string, object>(StringComparer.Ordinal)) ??
                       McpToolResult.Error("Tool returned no result.");
            }
            catch (Exception exception)
            {
                return McpToolResult.Error(exception.Message);
            }
        }
    }

    /// <summary>
    ///     Model Context Protocol JSON-RPC 2.0 dispatcher supporting the legacy initialize handshake
    ///     (2024-11-05 through 2025-11-25), tools and basic discovery calls.
    /// </summary>
    public sealed class McpServer
    {
        /// <summary>JSON property name for human-readable descriptions.</summary>
        private const string DescriptionField = "description";

        /// <summary>
        /// The supported versions
        /// </summary>
        private static readonly string[] SupportedVersions =
        {
            "2025-11-25", "2025-06-18", "2025-03-26", "2024-11-05"
        };

        /// <summary>
        /// The registry
        /// </summary>
        private readonly McpToolRegistry _registry;
        /// <summary>
        /// The resources
        /// </summary>
        private readonly List<McpResourceDefinition> _resources = new List<McpResourceDefinition>();
        /// <summary>
        /// The resources by uri
        /// </summary>
        private readonly Dictionary<string, McpResourceDefinition> _resourcesByUri =
            new Dictionary<string, McpResourceDefinition>(StringComparer.Ordinal);
        /// <summary>
        /// The prompts
        /// </summary>
        private readonly List<McpPromptDefinition> _prompts = new List<McpPromptDefinition>();
        /// <summary>
        /// The prompts by name
        /// </summary>
        private readonly Dictionary<string, McpPromptDefinition> _promptsByName =
            new Dictionary<string, McpPromptDefinition>(StringComparer.Ordinal);

        /// <summary>Initializes an MCP server around a tool registry.</summary>
        public McpServer(McpToolRegistry registry, string instructions = null)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            Instructions = instructions ?? string.Empty;
        }

        /// <summary>Gets the server name reported during initialization.</summary>
        public string Name { get; set; } = "alis-engine";

        /// <summary>Gets or sets the server version reported during initialization.</summary>
        public string Version { get; set; } = "1.5.6";

        /// <summary>Gets or sets optional server instructions injected into the client system prompt.</summary>
        public string Instructions { get; set; }

        /// <summary>Gets the tool registry served by this instance.</summary>
        public McpToolRegistry Tools => _registry;

        /// <summary>Gets the number of registered resources.</summary>
        public int ResourceCount => _resources.Count;

        /// <summary>Gets the number of registered prompts.</summary>
        public int PromptCount => _prompts.Count;

        /// <summary>Registers or replaces an MCP resource served by this instance.</summary>
        public void RegisterResource(McpResourceDefinition resource)
        {
            if (resource == null)
            {
                throw new ArgumentNullException(nameof(resource));
            }

            string resourceUri = McpUri.ToText(resource.Uri);
            if (string.IsNullOrWhiteSpace(resourceUri))
            {
                throw new ArgumentException("Resource URI is required.", nameof(resource));
            }

            if (_resourcesByUri.TryGetValue(resourceUri, out McpResourceDefinition existing))
            {
                _resources.Remove(existing);
            }

            _resourcesByUri[resourceUri] = resource;
            _resources.Add(resource);
        }

        /// <summary>Registers or replaces an MCP prompt served by this instance.</summary>
        public void RegisterPrompt(McpPromptDefinition prompt)
        {
            if (prompt == null)
            {
                throw new ArgumentNullException(nameof(prompt));
            }

            if (string.IsNullOrWhiteSpace(prompt.Name))
            {
                throw new ArgumentException("Prompt name is required.", nameof(prompt));
            }

            if (_promptsByName.TryGetValue(prompt.Name, out McpPromptDefinition existing))
            {
                _prompts.Remove(existing);
            }

            _promptsByName[prompt.Name] = prompt;
            _prompts.Add(prompt);
        }

        /// <summary>
        ///     Handles one JSON-RPC message. Returns true when a response should be written;
        ///     notifications and client responses return false.
        /// </summary>
        public bool HandleMessage(string json, out string responseJson)
        {
            responseJson = null;
            if (!AgentJson.TryParse(json, out object parsed, out string parseError))
            {
                responseJson = BuildError(null, -32700, "Parse error: " + parseError);
                return true;
            }

            Dictionary<string, object> message = AgentJson.AsObject(parsed);
            if (message == null)
            {
                responseJson = BuildError(null, -32600, "Invalid Request: expected a JSON object.");
                return true;
            }

            bool hasId = message.TryGetValue("id", out object id);
            string method = AgentJson.GetString(message, "method", string.Empty);
            if (string.IsNullOrEmpty(method))
            {
                if (hasId)
                {
                    responseJson = BuildError(id, -32600, "Invalid Request: missing method.");
                    return true;
                }

                return false;
            }

            if (!hasId || method.StartsWith("notifications/", StringComparison.Ordinal))
            {
                return false;
            }

            Dictionary<string, object> parameters = AgentJson.GetObject(message, "params");
            switch (method)
            {
                case "initialize":
                    responseJson = BuildResult(id, HandleInitialize(parameters));
                    return true;
                case "ping":
                    responseJson = BuildResult(id, new Dictionary<string, object>(StringComparer.Ordinal));
                    return true;
                case "tools/list":
                    responseJson = BuildResult(id, HandleToolsList());
                    return true;
                case "tools/call":
                    responseJson = BuildResult(id, HandleToolsCall(parameters));
                    return true;
                case "resources/list":
                    responseJson = BuildResult(id, HandleResourcesList());
                    return true;
                case "resources/templates/list":
                    responseJson = BuildResult(id, new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["resourceTemplates"] = new List<object>()
                    });
                    return true;
                case "resources/read":
                    responseJson = HandleResourcesRead(id, parameters);
                    return true;
                case "prompts/list":
                    responseJson = BuildResult(id, HandlePromptsList());
                    return true;
                case "prompts/get":
                    responseJson = HandlePromptsGet(id, parameters);
                    return true;
                case "logging/setLevel":
                    responseJson = BuildResult(id, new Dictionary<string, object>(StringComparer.Ordinal));
                    return true;
                default:
                    responseJson = BuildError(id, -32601, "Method not found: " + method);
                    return true;
            }
        }

        /// <summary>
        /// Handles the initialize using the specified parameters
        /// </summary>
        /// <param name="parameters">The parameters</param>
        /// <returns>The result</returns>
        private Dictionary<string, object> HandleInitialize(Dictionary<string, object> parameters)
        {
            string requested = AgentJson.GetString(parameters, "protocolVersion", string.Empty);
            string version = NegotiateProtocolVersion(requested);
            Dictionary<string, object> capabilities = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["tools"] = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["listChanged"] = false
                }
            };
            if (_resources.Count > 0)
            {
                capabilities["resources"] = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["listChanged"] = false
                };
            }

            if (_prompts.Count > 0)
            {
                capabilities["prompts"] = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["listChanged"] = false
                };
            }

            Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["protocolVersion"] = version,
                ["capabilities"] = capabilities,
                ["serverInfo"] = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["name"] = Name,
                    ["version"] = Version
                }
            };
            if (!string.IsNullOrEmpty(Instructions))
            {
                result["instructions"] = Instructions;
            }

            return result;
        }

        /// <summary>
        /// Handles the tools list
        /// </summary>
        /// <returns>A dictionary of string and object</returns>
        private Dictionary<string, object> HandleToolsList()
        {
            List<object> tools = new List<object>();
            for (int i = 0; i < _registry.Definitions.Count; i++)
            {
                McpToolDefinition definition = _registry.Definitions[i];
                tools.Add(new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["name"] = definition.Name,
                    [DescriptionField] = definition.Description,
                    ["inputSchema"] = definition.InputSchema
                });
            }

            return new Dictionary<string, object>(StringComparer.Ordinal) {["tools"] = tools};
        }

        /// <summary>
        /// Handles the tools call using the specified parameters
        /// </summary>
        /// <param name="parameters">The parameters</param>
        /// <returns>The result</returns>
        private Dictionary<string, object> HandleToolsCall(Dictionary<string, object> parameters)
        {
            string name = AgentJson.GetString(parameters, "name", string.Empty);
            Dictionary<string, object> arguments = AgentJson.GetObject(parameters, "arguments");
            McpToolResult toolResult = _registry.Call(name, arguments);
            List<object> content = new List<object>
            {
                new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["type"] = "text",
                    ["text"] = toolResult.Text ?? string.Empty
                }
            };
            Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["content"] = content,
                ["isError"] = toolResult.IsError
            };
            if (toolResult.StructuredContent != null)
            {
                result["structuredContent"] = toolResult.StructuredContent;
            }

            return result;
        }

        /// <summary>Builds the resources/list result.</summary>
        private Dictionary<string, object> HandleResourcesList()
        {
            List<object> resources = new List<object>();
            for (int i = 0; i < _resources.Count; i++)
            {
                McpResourceDefinition resource = _resources[i];
                Dictionary<string, object> item = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["uri"] = McpUri.ToText(resource.Uri),
                    ["name"] = resource.Name,
                    [DescriptionField] = resource.Description
                };
                if (!string.IsNullOrEmpty(resource.MimeType))
                {
                    item["mimeType"] = resource.MimeType;
                }

                resources.Add(item);
            }

            return new Dictionary<string, object>(StringComparer.Ordinal) {["resources"] = resources};
        }

        /// <summary>Handles resources/read and returns either the content result or a JSON-RPC error.</summary>
        private string HandleResourcesRead(object id, Dictionary<string, object> parameters)
        {
            string uri = AgentJson.GetString(parameters, "uri", string.Empty);
            if (string.IsNullOrWhiteSpace(uri) || !_resourcesByUri.TryGetValue(uri, out McpResourceDefinition resource))
            {
                return BuildError(id, -32602, "Unknown resource: " + uri);
            }

            try
            {
                McpResourceContent content = resource.Handler();
                if (content == null)
                {
                    content = McpResourceContent.FromText(string.Empty, resource.MimeType);
                }

                Dictionary<string, object> item = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["uri"] = McpUri.ToText(resource.Uri)
                };
                string mimeType = string.IsNullOrEmpty(content.MimeType) ? resource.MimeType : content.MimeType;
                if (!string.IsNullOrEmpty(mimeType))
                {
                    item["mimeType"] = mimeType;
                }

                if (content.IsBinary)
                {
                    item["blob"] = content.Blob ?? string.Empty;
                }
                else
                {
                    item["text"] = content.Text ?? string.Empty;
                }

                Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["contents"] = new List<object> {item}
                };
                return BuildResult(id, result);
            }
            catch (Exception exception)
            {
                return BuildError(id, -32603, "Resource read failed: " + exception.Message);
            }
        }

        /// <summary>Builds the prompts/list result.</summary>
        private Dictionary<string, object> HandlePromptsList()
        {
            List<object> prompts = new List<object>();
            for (int i = 0; i < _prompts.Count; i++)
            {
                McpPromptDefinition prompt = _prompts[i];
                List<object> arguments = new List<object>();
                for (int j = 0; j < prompt.Arguments.Count; j++)
                {
                    McpPromptArgument argument = prompt.Arguments[j];
                    arguments.Add(new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["name"] = argument.Name,
                        [DescriptionField] = argument.Description,
                        ["required"] = argument.Required
                    });
                }

                Dictionary<string, object> item = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["name"] = prompt.Name,
                    [DescriptionField] = prompt.Description,
                    ["arguments"] = arguments
                };
                prompts.Add(item);
            }

            return new Dictionary<string, object>(StringComparer.Ordinal) {["prompts"] = prompts};
        }

        /// <summary>Handles prompts/get and returns either the expanded prompt or a JSON-RPC error.</summary>
        private string HandlePromptsGet(object id, Dictionary<string, object> parameters)
        {
            string name = AgentJson.GetString(parameters, "name", string.Empty);
            if (string.IsNullOrWhiteSpace(name) || !_promptsByName.TryGetValue(name, out McpPromptDefinition prompt))
            {
                return BuildError(id, -32602, "Unknown prompt: " + name);
            }

            try
            {
                Dictionary<string, string> arguments = new Dictionary<string, string>(StringComparer.Ordinal);
                Dictionary<string, object> raw = AgentJson.GetObject(parameters, "arguments");
                if (raw != null)
                {
                    foreach (KeyValuePair<string, object> pair in raw)
                    {
                        arguments[pair.Key] = AgentJson.GetString(raw, pair.Key, string.Empty);
                    }
                }

                McpPromptResult expanded = prompt.Handler(arguments) ?? new McpPromptResult();
                List<object> messages = new List<object>();
                for (int i = 0; i < expanded.Messages.Count; i++)
                {
                    McpPromptMessage message = expanded.Messages[i];
                    if (message == null)
                    {
                        continue;
                    }

                    messages.Add(new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["role"] = message.Role,
                        ["content"] = new Dictionary<string, object>(StringComparer.Ordinal)
                        {
                            ["type"] = "text",
                            ["text"] = message.Content
                        }
                    });
                }

                Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    [DescriptionField] = string.IsNullOrEmpty(expanded.Description) ? prompt.Description : expanded.Description,
                    ["messages"] = messages
                };
                return BuildResult(id, result);
            }
            catch (Exception exception)
            {
                return BuildError(id, -32603, "Prompt expansion failed: " + exception.Message);
            }
        }

        /// <summary>
        /// Negotiates the protocol version using the specified requested
        /// </summary>
        /// <param name="requested">The requested</param>
        /// <returns>The string</returns>
        private static string NegotiateProtocolVersion(string requested)
        {
            for (int i = 0; i < SupportedVersions.Length; i++)
            {
                if (string.Equals(SupportedVersions[i], requested, StringComparison.Ordinal))
                {
                    return requested;
                }
            }

            return SupportedVersions[0];
        }

        /// <summary>
        /// Builds the result using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="result">The result</param>
        /// <returns>The string</returns>
        private static string BuildResult(object id, object result)
        {
            Dictionary<string, object> response = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["jsonrpc"] = "2.0",
                ["id"] = id,
                ["result"] = result
            };
            return AgentJson.Serialize(response, false);
        }

        /// <summary>
        /// Builds the error using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="code">The code</param>
        /// <param name="message">The message</param>
        /// <returns>The string</returns>
        private static string BuildError(object id, int code, string message)
        {
            Dictionary<string, object> response = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["jsonrpc"] = "2.0",
                ["id"] = id,
                ["error"] = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["code"] = code,
                    ["message"] = message
                }
            };
            return AgentJson.Serialize(response, false);
        }
    }

    /// <summary>Newline-delimited JSON transport used by OpenCode local MCP servers.</summary>
    public static class McpStdioServer
    {
        /// <summary>Processes messages from input until EOF, writing responses synchronously.</summary>
        public static void Run(McpServer server, TextReader input, TextWriter output)
        {
            if (server == null)
            {
                throw new ArgumentNullException(nameof(server));
            }

#if ANDROID || IOS
            input = input ?? new StringReader(string.Empty);
            output = output ?? new StringWriter(CultureInfo.InvariantCulture);
#else
            input = input ?? Console.In;
            output = output ?? Console.Out;
#endif
            string line;
            while ((line = input.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                if (server.HandleMessage(line, out string response) && response != null)
                {
                    output.WriteLine(response);
                    output.Flush();
                }
            }
        }
    }

#if NET5_0_OR_GREATER
    /// <summary>
    ///     Streamable HTTP MCP transport bound to localhost. Accepts JSON-RPC POSTs at
    ///     <c>/mcp</c>, optional bearer authentication and returns application/json responses
    ///     compatible with OpenCode remote MCP servers.
    /// </summary>
    public sealed class McpHttpServer : IDisposable
    {
        /// <summary>Content type used by MCP HTTP JSON responses.</summary>
        private const string JsonContentType = "application/json";

        private readonly McpServer _server;
        private readonly string _host;
        private readonly int _port;
        private readonly string _authToken;
        private readonly string _sessionId = Guid.NewGuid().ToString("N");
        private HttpListener _listener;
        private Thread _thread;
        private volatile bool _running;
        private int _requestsHandled;

        /// <summary>Initializes an HTTP MCP server for a host, port and optional bearer token.</summary>
        public McpHttpServer(McpServer server, string host, int port, string authToken = "")
        {
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _host = string.IsNullOrWhiteSpace(host) ? "127.0.0.1" : host.Trim();
            _port = port;
            _authToken = (authToken ?? string.Empty).Trim();
        }

        /// <summary>Gets whether the listener is running.</summary>
        public bool IsRunning => _running;

        /// <summary>Gets the bound host.</summary>
        public string Host => _host;

        /// <summary>Gets the bound port.</summary>
        public int Port => _port;

        /// <summary>Gets the MCP endpoint URL.</summary>
        public Uri Url => new Uri("http://" + _host + ":" + _port.ToString(CultureInfo.InvariantCulture) + "/mcp");

        /// <summary>Gets the last transport error, if any.</summary>
        public string LastError { get; private set; } = string.Empty;

        /// <summary>Gets the number of HTTP requests processed.</summary>
        public int RequestsHandled => Volatile.Read(ref _requestsHandled);

        /// <summary>Starts the HTTP listener and background accept loop.</summary>
        [SuppressMessage("SonarAnalyzer.CSharp", "S1075", Justification = "HttpListener prefixes require a trailing root path delimiter")]
        public bool Start(out string error)
        {
            error = string.Empty;
            if (_running)
            {
                return true;
            }

            if (_port <= 0 || _port > 65535)
            {
                error = "MCP HTTP port must be between 1 and 65535.";
                return false;
            }

            try
            {
                _listener = new HttpListener();
                _listener.Prefixes.Add("http://" + _host + ":" + _port.ToString(CultureInfo.InvariantCulture) + "/");
                _listener.Start();
                _running = true;
                _thread = new Thread(AcceptLoop)
                {
                    IsBackground = true,
                    Name = "Alis.Mcp.Http"
                };
                _thread.Start();
                return true;
            }
            catch (Exception exception)
            {
                LastError = exception.Message;
                error = "Could not listen on http://" + _host + ":" +
                        _port.ToString(CultureInfo.InvariantCulture) + "/: " + exception.Message;
                Stop();
                return false;
            }
        }

        /// <summary>Stops the HTTP listener and joins the accept loop.</summary>
        public void Stop()
        {
            _running = false;
            try
            {
                _listener?.Stop();
            }
            catch
            {
                // Listener may already be stopped.
            }

            try
            {
                _listener?.Close();
            }
            catch
            {
                // Ignore close failures.
            }

            _listener = null;
            Thread thread = _thread;
            _thread = null;
            if (thread != null && thread.IsAlive && !ReferenceEquals(thread, Thread.CurrentThread))
            {
                try
                {
                    thread.Join(1000);
                }
                catch
                {
                    // Best-effort shutdown.
                }
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Stop();
        }

        [SuppressMessage("SonarAnalyzer.CSharp", "S2589", Justification = "The volatile running flag can change from another thread during shutdown")]
        private void AcceptLoop()
        {
            while (_running && _listener != null)
            {
                try
                {
                    HttpListenerContext context = _listener.GetContext();
                    HandleContext(context);
                }
                catch (HttpListenerException)
                {
                    if (!_running)
                    {
                        break;
                    }
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (Exception exception)
                {
                    LastError = exception.Message;
                }
            }
        }

        private void HandleContext(HttpListenerContext context)
        {
            Interlocked.Increment(ref _requestsHandled);
            HttpListenerRequest request = context.Request;
            HttpListenerResponse response = context.Response;
            response.Headers["Mcp-Session-Id"] = _sessionId;
            try
            {
                string path = request.Url?.AbsolutePath ?? "/";
                if (!(string.Equals(path, "/mcp", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(path, "/mcp/", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(path, "/", StringComparison.Ordinal)))
                {
                    WriteText(response, 404, "Not Found", "MCP endpoint is /mcp.");
                    return;
                }

                if (string.Equals(request.HttpMethod, "OPTIONS", StringComparison.OrdinalIgnoreCase))
                {
                    response.Headers["Allow"] = "POST, DELETE, OPTIONS";
                    response.StatusCode = 204;
                    response.Close();
                    return;
                }

                if (string.Equals(request.HttpMethod, "DELETE", StringComparison.OrdinalIgnoreCase))
                {
                    WriteText(response, 200, JsonContentType, "{\"ok\":true}");
                    return;
                }

                if (!string.Equals(request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
                {
                    response.Headers["Allow"] = "POST, DELETE, OPTIONS";
                    WriteText(response, 405, JsonContentType,
                        "{\"jsonrpc\":\"2.0\",\"id\":null,\"error\":{\"code\":-32600,\"message\":\"Use POST /mcp for Streamable HTTP MCP.\"}}");
                    return;
                }

                if (!string.IsNullOrEmpty(_authToken))
                {
                    string header = request.Headers["Authorization"] ?? string.Empty;
                    if (!string.Equals(header, "Bearer " + _authToken, StringComparison.Ordinal))
                    {
                        response.Headers["WWW-Authenticate"] = "Bearer";
                        WriteText(response, 401, JsonContentType,
                            "{\"jsonrpc\":\"2.0\",\"id\":null,\"error\":{\"code\":-32001,\"message\":\"Unauthorized.\"}}");
                        return;
                    }
                }

                if (request.ContentLength64 > 8 * 1024 * 1024)
                {
                    WriteText(response, 413, JsonContentType,
                        "{\"jsonrpc\":\"2.0\",\"id\":null,\"error\":{\"code\":-32600,\"message\":\"Request too large.\"}}");
                    return;
                }

                string body;
                using (StreamReader reader = new StreamReader(request.InputStream, Encoding.UTF8))
                {
                    body = reader.ReadToEnd();
                }

                if (_server.HandleMessage(body, out string responseJson))
                {
                    WriteText(response, 200, JsonContentType, responseJson ?? string.Empty);
                }
                else
                {
                    response.StatusCode = 202;
                    response.ContentLength64 = 0;
                    response.Close();
                }
            }
            catch (Exception exception)
            {
                LastError = exception.Message;
                try
                {
                    WriteText(response, 500, JsonContentType,
                        AgentJson.Serialize(new Dictionary<string, object>(StringComparer.Ordinal)
                        {
                            ["jsonrpc"] = "2.0",
                            ["id"] = null,
                            ["error"] = new Dictionary<string, object>(StringComparer.Ordinal)
                            {
                                ["code"] = -32603,
                                ["message"] = exception.Message
                            }
                        }, false));
                }
                catch
                {
                    // Response may already be closed.
                }
            }
        }

        private static void WriteText(HttpListenerResponse response, int statusCode, string contentType, string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text ?? string.Empty);
            response.StatusCode = statusCode;
            response.ContentType = contentType;
            response.ContentEncoding = Encoding.UTF8;
            response.ContentLength64 = bytes.Length;
            using Stream output = response.OutputStream;
            output.Write(bytes, 0, bytes.Length);
            output.Flush();
            response.Close();
        }
    }
}
#endif
