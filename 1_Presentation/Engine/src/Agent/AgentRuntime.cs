#if ALIS_EXTENSION_AI_AGENT
using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Extensions;
using Alis.Extension.Ai.Agent;

namespace Alis.App.Engine.Agent
{
    /// <summary>
    ///     Owns the embedded MCP server lifecycle for the active project, project agent settings
    ///     and OpenCode configuration generation.
    /// </summary>
    public sealed class AgentRuntime : IDisposable
    {
        private readonly SpaceWork _spaceWork;
        private AgentSettings _settings = new AgentSettings();
        private McpHttpServer _server;
        private string _loadedRoot = "\0";
        private string _serverToken = string.Empty;
        private bool _disposed;

        /// <summary>Initializes the agent runtime for a host space work.</summary>
        public AgentRuntime(SpaceWork spaceWork)
        {
            _spaceWork = spaceWork;
            _settings.Normalize();
        }

        /// <summary>Gets the active project root.</summary>
        public string ProjectRoot => _spaceWork?.Project.Path ?? string.Empty;

        /// <summary>Gets the loaded agent settings.</summary>
        public AgentSettings Settings => _settings;

        /// <summary>Gets whether the HTTP MCP server is currently listening.</summary>
        public bool IsServerRunning => _server != null && _server.IsRunning;

        /// <summary>Gets the active MCP endpoint URL, or an empty string when stopped.</summary>
        public string ServerUrl => _server != null && _server.IsRunning ? _server.Url : string.Empty;

        /// <summary>Gets the active or configured HTTP port.</summary>
        public int ActivePort => _server != null ? _server.Port : _settings.Port;

        /// <summary>Gets the last server or settings error.</summary>
        public string LastError { get; private set; } = string.Empty;

        /// <summary>Reloads settings for the current project.</summary>
        public void Reload()
        {
            _loadedRoot = ProjectRoot;
            _settings = AgentProjectSettingsStore.Load(ProjectRoot);
            _settings.Normalize();
        }

        /// <summary>Gets whether the ai.agent extension is enabled for the active project.</summary>
        public bool IsExtensionEnabled()
        {
            return ProjectExtensionStore.Load(ProjectRoot).IsEnabled("ai.agent");
        }

        /// <summary>Synchronizes server and settings with the current project and extension state.</summary>
        public void SyncWithProject()
        {
            string root = ProjectRoot;
            if (!string.Equals(root, _loadedRoot, StringComparison.Ordinal))
            {
                Reload();
            }

            if (!IsExtensionEnabled() || !_settings.EnableMcpServer)
            {
                StopServer();
                return;
            }

            if (OperatingSystem.IsBrowser() || Engine2DPlatform.IsBrowser())
            {
                StopServer();
                return;
            }

            if (IsServerRunning && (!string.Equals(_server.Host, _settings.Host, StringComparison.OrdinalIgnoreCase) ||
                                   _server.Port != _settings.Port ||
                                   !string.Equals(_serverToken, _settings.AuthToken, StringComparison.Ordinal)))
            {
                StopServer();
            }

            if (_settings.AutoStartServer && !IsServerRunning)
            {
                StartServer(out string error);
                if (!string.IsNullOrEmpty(error))
                {
                    LastError = error;
                }
            }
        }

        /// <summary>Persists settings and applies their effect to the running server.</summary>
        public bool SaveSettings(AgentSettings settings, out string error)
        {
            error = string.Empty;
            if (settings == null)
            {
                error = "Agent settings are null.";
                return false;
            }

            AgentSettings normalized = settings.Clone();
            if (!AgentProjectSettingsStore.Save(ProjectRoot, normalized, out error))
            {
                return false;
            }

            bool wasRunning = IsServerRunning;
            _settings = normalized;
            _loadedRoot = ProjectRoot;
            if (!normalized.EnableMcpServer)
            {
                StopServer();
            }
            else if (wasRunning || normalized.AutoStartServer)
            {
                StopServer();
                SyncWithProject();
            }

            return true;
        }

        /// <summary>Starts the embedded HTTP MCP server on the configured host and port.</summary>
        public bool StartServer(out string error)
        {
            error = string.Empty;
            LastError = string.Empty;
            if (OperatingSystem.IsBrowser() || Engine2DPlatform.IsBrowser())
            {
                error = "The MCP HTTP server is only available in desktop hosts.";
                LastError = error;
                return false;
            }

            if (!IsExtensionEnabled())
            {
                error = "The ai.agent extension is disabled for this project.";
                LastError = error;
                return false;
            }

            if (!_settings.EnableMcpServer)
            {
                error = "The MCP server is disabled in project.agent.json.";
                LastError = error;
                return false;
            }

            if (IsServerRunning)
            {
                return true;
            }

            string projectRoot = ResolveProjectRoot();
            AlisMcpToolProvider provider = new AlisMcpToolProvider(projectRoot, _settings, OnProjectChanged);
            int startPort = _settings.Port;
            string lastError = string.Empty;
            for (int offset = 0; offset < 10 && startPort + offset <= 65535; offset++)
            {
                int candidatePort = startPort + offset;
                McpServer mcpServer = provider.CreateServer();
                McpHttpServer server = new McpHttpServer(mcpServer, _settings.Host, candidatePort, _settings.AuthToken);
                if (server.Start(out lastError))
                {
                    _server = server;
                    _serverToken = _settings.AuthToken;
                    LastError = string.Empty;
                    return true;
                }

                server.Dispose();
            }

            error = string.IsNullOrEmpty(lastError) ? "Could not start MCP server." : lastError;
            LastError = error;
            return false;
        }

        /// <summary>Stops the embedded HTTP MCP server when running.</summary>
        public void StopServer()
        {
            McpHttpServer server = _server;
            _server = null;
            _serverToken = string.Empty;
            if (server != null)
            {
                try
                {
                    server.Dispose();
                }
                catch
                {
                    // Best-effort shutdown.
                }
            }
        }

        /// <summary>Writes or merges the OpenCode configuration for the active project.</summary>
        public bool WriteOpenCodeConfig(bool useRemoteServer, out string configPath, out string error)
        {
            configPath = string.Empty;
            error = string.Empty;
            List<string> command = BuildEngineLaunchCommand();
            return OpenCodeConfigBuilder.WriteConfig(ResolveProjectRoot(), _settings, command, useRemoteServer,
                out configPath, out error);
        }

        /// <summary>Builds the command OpenCode should run for the local stdio MCP server.</summary>
        public static List<string> BuildEngineLaunchCommand()
        {
            List<string> command = new List<string>();
            string processPath = Environment.ProcessPath ?? string.Empty;
            string processName = string.IsNullOrEmpty(processPath)
                ? string.Empty
                : Path.GetFileNameWithoutExtension(processPath);
            bool dotnetHost = string.Equals(processName, "dotnet", StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(processName, "testhost", StringComparison.OrdinalIgnoreCase) ||
                              processName.IndexOf("vstest", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              processName.IndexOf("xunit", StringComparison.OrdinalIgnoreCase) >= 0;
            string dllPath = Path.Combine(AppContext.BaseDirectory, "Alis.App.Engine.dll");
            if (!File.Exists(dllPath))
            {
                dllPath = Path.Combine(AppContext.BaseDirectory, "Alis.App.Engine.Test.dll");
            }

            if (dotnetHost)
            {
                string host = string.IsNullOrEmpty(processPath) ? "dotnet" : processPath;
                command.Add(host);
                if (File.Exists(dllPath))
                {
                    command.Add(dllPath);
                }
            }
            else if (!string.IsNullOrEmpty(processPath) && File.Exists(processPath))
            {
                command.Add(processPath);
            }
            else if (File.Exists(dllPath))
            {
                command.Add("dotnet");
                command.Add(dllPath);
            }
            else
            {
                command.Add("Alis.App.Engine");
            }

            return command;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            StopServer();
        }

        private string ResolveProjectRoot()
        {
            string root = ProjectRoot;
            if (string.IsNullOrWhiteSpace(root) || root.StartsWith("/alis/", StringComparison.Ordinal))
            {
                return Environment.CurrentDirectory;
            }

            return Path.GetFullPath(root);
        }

        private void OnProjectChanged()
        {
            try
            {
                _spaceWork?.ScriptEditorWindow?.RefreshFromDisk();
                _spaceWork?.AssetsWindow?.RefreshAssets(false);
                _spaceWork?.Editor?.SetStatus("Agent updated project files.");
            }
            catch
            {
                // UI refreshes are best-effort while MCP calls run on a background thread.
            }
        }
    }
}
#endif
