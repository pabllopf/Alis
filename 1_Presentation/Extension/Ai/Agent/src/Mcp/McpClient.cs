using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;

namespace Alis.Extension.Ai.Agent
{
    /// <summary>Transport used by <see cref="McpClient" /> to exchange JSON-RPC messages.</summary>
    public interface IMcpClientTransport : IDisposable
    {
        /// <summary>
        ///     Sends one JSON-RPC message and optionally reads the response for requests.
        /// </summary>
        bool Send(string messageJson, bool expectsResponse, out string responseJson, out string error);
    }

    /// <summary>In-process MCP client transport that dispatches directly to an <see cref="McpServer" />.</summary>
    public sealed class McpLocalClientTransport : IMcpClientTransport
    {
        /// <summary>
        /// The server
        /// </summary>
        private readonly McpServer _server;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>Initializes an in-process transport around an MCP server.</summary>
        public McpLocalClientTransport(McpServer server)
        {
            _server = server ?? throw new ArgumentNullException(nameof(server));
        }

        /// <inheritdoc />
        public bool Send(string messageJson, bool expectsResponse, out string responseJson, out string error)
        {
            responseJson = null;
            error = string.Empty;
            if (_disposed)
            {
                error = "The MCP local transport has been disposed.";
                return false;
            }

            bool handled = _server.HandleMessage(messageJson, out string response);
            if (!expectsResponse)
            {
                return true;
            }

            if (!handled || response == null)
            {
                error = "The MCP server did not return a response.";
                return false;
            }

            responseJson = response;
            return true;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _disposed = true;
        }
    }

    /// <summary>Streamable HTTP MCP client transport with optional bearer auth and session tracking.</summary>
    public sealed class McpHttpClientTransport : IMcpClientTransport
    {
        /// <summary>
        /// The endpoint url
        /// </summary>
        private readonly string _endpointUrl;
        /// <summary>
        /// The endpoint uri
        /// </summary>
        private readonly Uri _endpointUri;
        /// <summary>
        /// The auth token
        /// </summary>
        private readonly string _authToken;
        /// <summary>
        /// The client
        /// </summary>
        private readonly HttpClient _client;
        /// <summary>
        /// The owns client
        /// </summary>
        private readonly bool _ownsClient;
        /// <summary>
        /// The gate
        /// </summary>
        private readonly object _gate = new object();
        /// <summary>
        /// The empty
        /// </summary>
        private string _sessionId = string.Empty;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>Initializes an HTTP transport for a Streamable HTTP MCP endpoint URL.</summary>
        public McpHttpClientTransport(string endpointUrl, string authToken = "", HttpMessageHandler handler = null)
        {
            _endpointUrl = (endpointUrl ?? string.Empty).Trim();
            _endpointUri = Uri.TryCreate(_endpointUrl, UriKind.Absolute, out Uri parsedEndpoint)
                ? parsedEndpoint
                : null;
            _authToken = (authToken ?? string.Empty).Trim();
            _client = handler != null ? new HttpClient(handler, false) : new HttpClient();
            _ownsClient = true;
            _client.Timeout = TimeSpan.FromMinutes(3);
        }

        /// <summary>Gets the MCP endpoint URL.</summary>
        public Uri EndpointUrl => _endpointUri;

        /// <summary>Gets the last session identifier reported by the server.</summary>
        public string SessionId
        {
            get
            {
                lock (_gate)
                {
                    return _sessionId;
                }
            }
        }

        /// <inheritdoc />
        public bool Send(string messageJson, bool expectsResponse, out string responseJson, out string error)
        {
            responseJson = null;
            error = string.Empty;
            if (_disposed)
            {
                error = "The MCP HTTP transport has been disposed.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(_endpointUrl))
            {
                error = "The MCP HTTP endpoint URL is required.";
                return false;
            }

            try
            {
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, _endpointUrl);
                request.Content = new StringContent(messageJson ?? string.Empty, Encoding.UTF8, "application/json");
                request.Headers.TryAddWithoutValidation("Accept", "application/json, text/event-stream");
                if (!string.IsNullOrEmpty(_authToken))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _authToken);
                }

                lock (_gate)
                {
                    if (!string.IsNullOrEmpty(_sessionId))
                    {
                        request.Headers.TryAddWithoutValidation("Mcp-Session-Id", _sessionId);
                    }
                }

                using HttpResponseMessage response = AgentHttp.Send(_client, request, CancellationToken.None);
                string sessionId = GetSessionHeader(response);
                if (!string.IsNullOrEmpty(sessionId))
                {
                    lock (_gate)
                    {
                        _sessionId = sessionId;
                    }
                }

                string body = response.Content != null
                    ? response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                    : string.Empty;
                if (!response.IsSuccessStatusCode)
                {
                    error = "MCP HTTP request failed (" +
                            ((int) response.StatusCode).ToString(CultureInfo.InvariantCulture) + " " +
                            response.ReasonPhrase + "): " + Excerpt(body);
                    return false;
                }

                if (!expectsResponse)
                {
                    return true;
                }

                if (string.IsNullOrWhiteSpace(body))
                {
                    error = "MCP HTTP response was empty.";
                    return false;
                }

                responseJson = body;
                return true;
            }
            catch (Exception exception)
            {
                error = "MCP HTTP request failed: " + exception.Message;
                return false;
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_ownsClient)
            {
                _client.Dispose();
            }
        }

        /// <summary>
        /// Gets the session header using the specified response
        /// </summary>
        /// <param name="response">The response</param>
        /// <returns>The string</returns>
        private static string GetSessionHeader(HttpResponseMessage response)
        {
            if (response.Headers.TryGetValues("Mcp-Session-Id", out IEnumerable<string> values))
            {
                foreach (string value in values)
                {
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        return value.Trim();
                    }
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Excerpts the text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The string</returns>
        private static string Excerpt(string text)
        {
            string value = (text ?? string.Empty).Trim();
            return value.Length <= 1000 ? value : value.Substring(0, 1000) + "...";
        }
    }

    /// <summary>Newline-delimited JSON MCP client transport that launches a local server process.</summary>
    public sealed class McpStdioClientTransport : IMcpClientTransport
    {
        /// <summary>
        /// The command
        /// </summary>
        private readonly string _command;
        /// <summary>
        /// The arguments
        /// </summary>
        private readonly string _arguments;
        /// <summary>
        /// The working directory
        /// </summary>
        private readonly string _workingDirectory;
        /// <summary>
        /// The environment
        /// </summary>
        private readonly Dictionary<string, string> _environment;
        /// <summary>
        /// The gate
        /// </summary>
        private readonly object _gate = new object();
        /// <summary>
        /// The process
        /// </summary>
        private Process _process;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>Initializes a stdio client transport for a command and argument string.</summary>
        public McpStdioClientTransport(string command, string arguments = "", string workingDirectory = "",
            IDictionary<string, string> environment = null)
        {
            _command = (command ?? string.Empty).Trim();
            _arguments = arguments ?? string.Empty;
            _workingDirectory = (workingDirectory ?? string.Empty).Trim();
            _environment = new Dictionary<string, string>(StringComparer.Ordinal);
            if (environment != null)
            {
                foreach (KeyValuePair<string, string> pair in environment)
                {
                    _environment[pair.Key] = pair.Value;
                }
            }
        }

        /// <inheritdoc />
        public bool Send(string messageJson, bool expectsResponse, out string responseJson, out string error)
        {
            responseJson = null;
            error = string.Empty;
            if (_disposed)
            {
                error = "The MCP stdio transport has been disposed.";
                return false;
            }

            lock (_gate)
            {
                if (!EnsureStarted(out error))
                {
                    return false;
                }

                try
                {
                    _process.StandardInput.WriteLine(messageJson ?? string.Empty);
                    _process.StandardInput.Flush();
                    if (!expectsResponse)
                    {
                        return true;
                    }

                    string line = _process.StandardOutput.ReadLine();
                    while (line != null && line.Length == 0)
                    {
                        line = _process.StandardOutput.ReadLine();
                    }

                    if (line == null)
                    {
                        error = "MCP stdio process closed its output stream.";
                        return false;
                    }

                    responseJson = line;
                    return true;
                }
                catch (Exception exception)
                {
                    error = "MCP stdio request failed: " + exception.Message;
                    return false;
                }
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            Process process = _process;
            _process = null;
            if (process == null)
            {
                return;
            }

            try
            {
                if (process.StartInfo.RedirectStandardInput)
                {
                    process.StandardInput.Close();
                }
            }
            catch
            {
                // Input may already be closed.
            }

            try
            {
                if (!process.HasExited)
                {
                    process.Kill();
                    process.WaitForExit(1000);
                }
            }
            catch
            {
                // Process may have already exited.
            }

            try
            {
                process.Dispose();
            }
            catch
            {
                // Best-effort cleanup.
            }
        }

        /// <summary>
        /// Ensures the started using the specified error
        /// </summary>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private bool EnsureStarted(out string error)
        {
            error = string.Empty;
            if (_process != null)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(_command))
            {
                error = "MCP stdio command is required.";
                return false;
            }

            try
            {
                ProcessStartInfo info = new ProcessStartInfo
                {
                    FileName = _command,
                    Arguments = _arguments,
                    UseShellExecute = false,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                if (!string.IsNullOrEmpty(_workingDirectory))
                {
                    info.WorkingDirectory = _workingDirectory;
                }

                foreach (KeyValuePair<string, string> pair in _environment)
                {
                    info.EnvironmentVariables[pair.Key] = pair.Value;
                }

                Process process = new Process {StartInfo = info};
                if (!process.Start())
                {
                    process.Dispose();
                    error = "Could not start MCP stdio command: " + _command;
                    return false;
                }

                _process = process;
                Thread drain = new Thread(() => DrainErrors(process))
                {
                    IsBackground = true,
                    Name = "Alis.Mcp.Stdio.Stderr"
                };
                drain.Start();
                return true;
            }
            catch (Exception exception)
            {
                error = "Could not start MCP stdio command '" + _command + "': " + exception.Message;
                return false;
            }
        }

        /// <summary>
        /// Drains the errors using the specified process
        /// </summary>
        /// <param name="process">The process</param>
        private static void DrainErrors(Process process)
        {
            try
            {
                while (process.StandardError.ReadLine() != null)
                {
                    // Drain server diagnostics so the child process never blocks on a full stderr pipe.
                }
            }
            catch
            {
                // Process exited or was disposed.
            }
        }
    }

    /// <summary>Metadata for one resource listed by a remote MCP server.</summary>
    public sealed class McpResourceInfo
    {
        /// <summary>Gets or sets the resource URI.</summary>
        public Uri Uri { get; set; }

        /// <summary>Gets or sets the resource name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the resource description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the resource MIME type.</summary>
        public string MimeType { get; set; } = string.Empty;
    }

    /// <summary>Metadata for one prompt listed by a remote MCP server.</summary>
    public sealed class McpPromptInfo
    {
        /// <summary>Gets or sets the prompt name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the prompt description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the declared prompt arguments.</summary>
        public List<McpPromptArgument> Arguments { get; set; } = new List<McpPromptArgument>();
    }

    /// <summary>
    ///     Model Context Protocol JSON-RPC 2.0 client supporting initialization negotiation,
    ///     tools, resources and prompts over local, HTTP or stdio transports.
    /// </summary>
    public sealed class McpClient : IDisposable
    {
        /// <summary>JSON property name for human-readable descriptions.</summary>
        private const string DescriptionField = "description";

        /// <summary>
        /// The transport
        /// </summary>
        private readonly IMcpClientTransport _transport;
        /// <summary>
        /// The client name
        /// </summary>
        private readonly string _clientName;
        /// <summary>
        /// The client version
        /// </summary>
        private readonly string _clientVersion;
        /// <summary>
        /// The next id
        /// </summary>
        private long _nextId;
        /// <summary>
        /// The initialized
        /// </summary>
        private bool _initialized;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>Initializes an MCP client over an arbitrary transport.</summary>
        public McpClient(IMcpClientTransport transport, string clientName = "alis-ai-extension",
            string clientVersion = "1.0.0")
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            _clientName = string.IsNullOrWhiteSpace(clientName) ? "alis-ai-extension" : clientName.Trim();
            _clientVersion = string.IsNullOrWhiteSpace(clientVersion) ? "1.0.0" : clientVersion.Trim();
        }

        /// <summary>Initializes an in-process MCP client around a local server.</summary>
        public McpClient(McpServer server, string clientName = "alis-ai-extension",
            string clientVersion = "1.0.0")
            : this(new McpLocalClientTransport(server), clientName, clientVersion)
        {
        }

        /// <summary>Initializes an HTTP MCP client for a remote endpoint URL.</summary>
        public McpClient(string url, string authToken = "", HttpMessageHandler handler = null)
            : this(new McpHttpClientTransport(url, authToken, handler))
        {
        }

        /// <summary>Gets whether the initialize handshake completed successfully.</summary>
        public bool IsInitialized => _initialized;

        /// <summary>Gets the negotiated protocol version.</summary>
        public string ProtocolVersion { get; private set; } = string.Empty;

        /// <summary>Gets the server name reported during initialization.</summary>
        public string ServerName { get; private set; } = string.Empty;

        /// <summary>Gets the server version reported during initialization.</summary>
        public string ServerVersion { get; private set; } = string.Empty;

        /// <summary>Gets the server instructions reported during initialization.</summary>
        public string Instructions { get; private set; } = string.Empty;

        /// <summary>Performs the MCP initialize handshake and sends notifications/initialized.</summary>
        public bool Initialize(out string error)
        {
            error = string.Empty;
            if (_disposed)
            {
                error = "The MCP client has been disposed.";
                return false;
            }

            if (_initialized)
            {
                return true;
            }

            Dictionary<string, object> parameters = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["protocolVersion"] = "2025-11-25",
                ["capabilities"] = new Dictionary<string, object>(StringComparer.Ordinal),
                ["clientInfo"] = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["name"] = _clientName,
                    ["version"] = _clientVersion
                }
            };
            if (!SendRequest("initialize", parameters, out object result, out error))
            {
                return false;
            }

            Dictionary<string, object> resultObject = AgentJson.AsObject(result);
            if (resultObject == null)
            {
                error = "MCP initialize result must be a JSON object.";
                return false;
            }

            ProtocolVersion = AgentJson.GetString(resultObject, "protocolVersion", string.Empty);
            Dictionary<string, object> serverInfo = AgentJson.GetObject(resultObject, "serverInfo");
            ServerName = AgentJson.GetString(serverInfo, "name", string.Empty);
            ServerVersion = AgentJson.GetString(serverInfo, "version", string.Empty);
            Instructions = AgentJson.GetString(resultObject, "instructions", string.Empty);
            if (!SendNotification("notifications/initialized", null, out error))
            {
                return false;
            }

            _initialized = true;
            return true;
        }

        /// <summary>Sends an MCP ping request.</summary>
        public bool Ping(out string error)
        {
            if (!RequireInitialized(out error))
            {
                return false;
            }

            return SendRequest("ping", new Dictionary<string, object>(StringComparer.Ordinal), out _, out error);
        }

        /// <summary>Lists tools exposed by the remote server, wrapping each as a callable definition.</summary>
        public bool ListTools(out List<McpToolDefinition> tools, out string error)
        {
            tools = new List<McpToolDefinition>();
            if (!RequireInitialized(out error))
            {
                return false;
            }

            if (!SendRequest("tools/list", new Dictionary<string, object>(StringComparer.Ordinal), out object result,
                    out error))
            {
                return false;
            }

            Dictionary<string, object> resultObject = AgentJson.AsObject(result);
            List<object> items = AgentJson.GetArray(resultObject, "tools");
            if (items == null)
            {
                error = "MCP tools/list response has no tools array.";
                return false;
            }

            for (int i = 0; i < items.Count; i++)
            {
                Dictionary<string, object> item = AgentJson.AsObject(items[i]);
                if (item == null)
                {
                    continue;
                }

                string name = AgentJson.GetString(item, "name", string.Empty);
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                string capturedName = name.Trim();
                Dictionary<string, object> schema = AgentJson.GetObject(item, "inputSchema");
                if (schema == null)
                {
                    schema = new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["type"] = "object",
                        ["properties"] = new Dictionary<string, object>(StringComparer.Ordinal)
                    };
                }

                tools.Add(new McpToolDefinition(capturedName,
                    AgentJson.GetString(item, DescriptionField, string.Empty),
                    schema,
                    arguments => CallTool(capturedName, arguments)));
            }

            return true;
        }

        /// <summary>Lists remote tools and registers them in a local tool registry with an optional prefix.</summary>
        public bool ImportTools(McpToolRegistry registry, string prefix = "")
        {
            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            if (!ListTools(out List<McpToolDefinition> tools, out _))
            {
                return false;
            }

            string toolPrefix = prefix ?? string.Empty;
            for (int i = 0; i < tools.Count; i++)
            {
                McpToolDefinition definition = tools[i];
                registry.Register(toolPrefix + definition.Name, definition.Description,
                    AgentJson.Serialize(definition.InputSchema, false), definition.Handler);
            }

            return true;
        }

        /// <summary>Calls a remote MCP tool and converts text and structured content.</summary>
        public McpToolResult CallTool(string name, Dictionary<string, object> arguments)
        {
            if (!RequireInitialized(out string initError))
            {
                return McpToolResult.Error(initError);
            }

            Dictionary<string, object> parameters = CreateToolCallParameters(name, arguments);
            if (!SendRequest("tools/call", parameters, out object result, out string error))
            {
                return McpToolResult.Error(error);
            }

            return ConvertToolCallResult(result);
        }

        /// <summary>Creates the tools/call request parameter object.</summary>
        private static Dictionary<string, object> CreateToolCallParameters(string name,
            Dictionary<string, object> arguments)
        {
            return new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["name"] = name ?? string.Empty,
                ["arguments"] = arguments ?? new Dictionary<string, object>(StringComparer.Ordinal)
            };
        }

        /// <summary>Converts a JSON-RPC tools/call result object into a tool result.</summary>
        private static McpToolResult ConvertToolCallResult(object result)
        {
            Dictionary<string, object> resultObject = AgentJson.AsObject(result);
            if (resultObject == null)
            {
                return McpToolResult.Error("MCP tools/call result must be a JSON object.");
            }

            bool isError = AgentJson.GetBool(resultObject, "isError", false);
            string resultText = ReadToolTextContent(resultObject);
            if (isError)
            {
                return McpToolResult.Error(string.IsNullOrEmpty(resultText) ? "Remote tool failed." : resultText);
            }

            object structured = resultObject.TryGetValue("structuredContent", out object structuredValue)
                ? structuredValue
                : null;
            return McpToolResult.Success(resultText, structured);
        }

        /// <summary>Concatenates text content items from a tool result object.</summary>
        private static string ReadToolTextContent(Dictionary<string, object> resultObject)
        {
            StringBuilder text = new StringBuilder();
            List<object> content = AgentJson.GetArray(resultObject, "content");
            if (content == null)
            {
                return text.ToString();
            }

            for (int i = 0; i < content.Count; i++)
            {
                Dictionary<string, object> item = AgentJson.AsObject(content[i]);
                if (item == null)
                {
                    continue;
                }

                string type = AgentJson.GetString(item, "type", string.Empty);
                if (!string.Equals(type, "text", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (text.Length > 0)
                {
                    text.Append('\n');
                }

                text.Append(AgentJson.GetString(item, "text", string.Empty));
            }

            return text.ToString();
        }

        /// <summary>Lists resources exposed by the remote server.</summary>
        public bool ListResources(out List<McpResourceInfo> resources, out string error)
        {
            resources = new List<McpResourceInfo>();
            if (!RequireInitialized(out error))
            {
                return false;
            }

            if (!SendRequest("resources/list", new Dictionary<string, object>(StringComparer.Ordinal), out object result,
                    out error))
            {
                return false;
            }

            Dictionary<string, object> resultObject = AgentJson.AsObject(result);
            List<object> items = AgentJson.GetArray(resultObject, "resources");
            if (items == null)
            {
                error = "MCP resources/list response has no resources array.";
                return false;
            }

            for (int i = 0; i < items.Count; i++)
            {
                Dictionary<string, object> item = AgentJson.AsObject(items[i]);
                if (item == null)
                {
                    continue;
                }

                resources.Add(new McpResourceInfo
                {
                    Uri = McpUri.TryParse(AgentJson.GetString(item, "uri", string.Empty)),
                    Name = AgentJson.GetString(item, "name", string.Empty),
                    Description = AgentJson.GetString(item, DescriptionField, string.Empty),
                    MimeType = AgentJson.GetString(item, "mimeType", string.Empty)
                });
            }

            return true;
        }

        /// <summary>Reads one remote MCP resource by URI.</summary>
        public bool ReadResource(string uri, out List<McpResourceContent> contents, out string error)
        {
            contents = new List<McpResourceContent>();
            if (!RequireInitialized(out error))
            {
                return false;
            }

            Dictionary<string, object> parameters = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["uri"] = uri ?? string.Empty
            };
            if (!SendRequest("resources/read", parameters, out object result, out error))
            {
                return false;
            }

            Dictionary<string, object> resultObject = AgentJson.AsObject(result);
            List<object> items = AgentJson.GetArray(resultObject, "contents");
            if (items == null)
            {
                error = "MCP resources/read response has no contents array.";
                return false;
            }

            for (int i = 0; i < items.Count; i++)
            {
                Dictionary<string, object> item = AgentJson.AsObject(items[i]);
                if (item == null)
                {
                    continue;
                }

                bool hasBlob = item.ContainsKey("blob");
                contents.Add(new McpResourceContent
                {
                    Uri = McpUri.TryParse(AgentJson.GetString(item, "uri", uri)),
                    MimeType = AgentJson.GetString(item, "mimeType", string.Empty),
                    Text = AgentJson.GetString(item, "text", string.Empty),
                    Blob = AgentJson.GetString(item, "blob", string.Empty),
                    IsBinary = hasBlob
                });
            }

            return true;
        }

        /// <summary>Lists prompts exposed by the remote server.</summary>
        public bool ListPrompts(out List<McpPromptInfo> prompts, out string error)
        {
            prompts = new List<McpPromptInfo>();
            if (!RequireInitialized(out error))
            {
                return false;
            }

            if (!SendRequest("prompts/list", new Dictionary<string, object>(StringComparer.Ordinal), out object result,
                    out error))
            {
                return false;
            }

            Dictionary<string, object> resultObject = AgentJson.AsObject(result);
            List<object> items = AgentJson.GetArray(resultObject, "prompts");
            if (items == null)
            {
                error = "MCP prompts/list response has no prompts array.";
                return false;
            }

            for (int i = 0; i < items.Count; i++)
            {
                Dictionary<string, object> item = AgentJson.AsObject(items[i]);
                if (item == null)
                {
                    continue;
                }

                McpPromptInfo info = new McpPromptInfo
                {
                    Name = AgentJson.GetString(item, "name", string.Empty),
                    Description = AgentJson.GetString(item, DescriptionField, string.Empty)
                };
                List<object> arguments = AgentJson.GetArray(item, "arguments");
                if (arguments != null)
                {
                    for (int j = 0; j < arguments.Count; j++)
                    {
                        Dictionary<string, object> argument = AgentJson.AsObject(arguments[j]);
                        if (argument == null)
                        {
                            continue;
                        }

                        info.Arguments.Add(new McpPromptArgument(
                            AgentJson.GetString(argument, "name", string.Empty),
                            AgentJson.GetString(argument, DescriptionField, string.Empty),
                            AgentJson.GetBool(argument, "required", false)));
                    }
                }

                prompts.Add(info);
            }

            return true;
        }

        /// <summary>Expands one remote MCP prompt with named string arguments.</summary>
        public bool GetPrompt(string name, Dictionary<string, string> arguments, out McpPromptResult result,
            out string error)
        {
            result = new McpPromptResult();
            if (!RequireInitialized(out error))
            {
                return false;
            }

            Dictionary<string, object> argumentObject = new Dictionary<string, object>(StringComparer.Ordinal);
            if (arguments != null)
            {
                foreach (KeyValuePair<string, string> pair in arguments)
                {
                    argumentObject[pair.Key] = pair.Value ?? string.Empty;
                }
            }

            Dictionary<string, object> parameters = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["name"] = name ?? string.Empty,
                ["arguments"] = argumentObject
            };
            if (!SendRequest("prompts/get", parameters, out object rawResult, out error))
            {
                return false;
            }

            Dictionary<string, object> resultObject = AgentJson.AsObject(rawResult);
            if (resultObject == null)
            {
                error = "MCP prompts/get result must be a JSON object.";
                return false;
            }

            result.Description = AgentJson.GetString(resultObject, DescriptionField, string.Empty);
            List<object> messages = AgentJson.GetArray(resultObject, "messages");
            if (messages != null)
            {
                for (int i = 0; i < messages.Count; i++)
                {
                    Dictionary<string, object> item = AgentJson.AsObject(messages[i]);
                    if (item == null)
                    {
                        continue;
                    }

                    string role = AgentJson.GetString(item, "role", "user");
                    string content = ExtractMessageContent(item);
                    result.Messages.Add(new McpPromptMessage(role, content));
                }
            }

            return true;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _initialized = false;
            _transport.Dispose();
        }

        /// <summary>
        /// Requires the initialized using the specified error
        /// </summary>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private bool RequireInitialized(out string error)
        {
            error = string.Empty;
            if (_disposed)
            {
                error = "The MCP client has been disposed.";
                return false;
            }

            if (!_initialized)
            {
                error = "The MCP client is not initialized.";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Sends the request using the specified method
        /// </summary>
        /// <param name="method">The method</param>
        /// <param name="parameters">The parameters</param>
        /// <param name="result">The result</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private bool SendRequest(string method, Dictionary<string, object> parameters, out object result,
            out string error)
        {
            result = null;
            error = string.Empty;
            if (_disposed)
            {
                error = "The MCP client has been disposed.";
                return false;
            }

            long id = Interlocked.Increment(ref _nextId);
            Dictionary<string, object> request = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["jsonrpc"] = "2.0",
                ["id"] = id,
                ["method"] = method
            };
            if (parameters != null)
            {
                request["params"] = parameters;
            }

            string requestJson = AgentJson.Serialize(request, false);
            if (!_transport.Send(requestJson, true, out string responseJson, out string transportError))
            {
                error = string.IsNullOrWhiteSpace(transportError) ? "MCP transport failed." : transportError;
                return false;
            }

            if (string.IsNullOrWhiteSpace(responseJson))
            {
                error = "MCP transport returned an empty response.";
                return false;
            }

            if (!AgentJson.TryParse(responseJson, out object parsed, out string parseError))
            {
                error = "MCP response is not valid JSON: " + parseError;
                return false;
            }

            Dictionary<string, object> message = AgentJson.AsObject(parsed);
            if (message == null)
            {
                error = "MCP response must be a JSON object.";
                return false;
            }

            if (message.TryGetValue("id", out object responseId) && responseId != null)
            {
                string expected = id.ToString(CultureInfo.InvariantCulture);
                string actual = Convert.ToString(responseId, CultureInfo.InvariantCulture);
                if (!string.Equals(expected, actual, StringComparison.Ordinal))
                {
                    error = "MCP response id mismatch: expected " + expected + " but received " + actual + ".";
                    return false;
                }
            }

            Dictionary<string, object> errorObject = AgentJson.GetObject(message, "error");
            if (errorObject != null)
            {
                int code = AgentJson.GetInt(errorObject, "code", -32000);
                string messageText = AgentJson.GetString(errorObject, "message", "MCP request failed.");
                error = "MCP error " + code.ToString(CultureInfo.InvariantCulture) + ": " + messageText;
                return false;
            }

            if (!message.TryGetValue("result", out object resultValue))
            {
                error = "MCP response has no result.";
                return false;
            }

            result = resultValue;
            return true;
        }

        /// <summary>
        /// Sends the notification using the specified method
        /// </summary>
        /// <param name="method">The method</param>
        /// <param name="parameters">The parameters</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private bool SendNotification(string method, Dictionary<string, object> parameters, out string error)
        {
            error = string.Empty;
            Dictionary<string, object> notification = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["jsonrpc"] = "2.0",
                ["method"] = method
            };
            if (parameters != null)
            {
                notification["params"] = parameters;
            }

            if (!_transport.Send(AgentJson.Serialize(notification, false), false, out _, out string transportError))
            {
                error = string.IsNullOrWhiteSpace(transportError) ? "MCP transport failed." : transportError;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Extracts the message content using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        /// <returns>The string</returns>
        private static string ExtractMessageContent(Dictionary<string, object> message)
        {
            if (!message.TryGetValue("content", out object value) || value == null)
            {
                return string.Empty;
            }

            if (value is string text)
            {
                return text;
            }

            Dictionary<string, object> content = AgentJson.AsObject(value);
            if (content != null)
            {
                return AgentJson.GetString(content, "text", string.Empty);
            }

            return value.ToString() ?? string.Empty;
        }
    }
}
