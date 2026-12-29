#if ALIS_EXTENSION_AI_AGENT
using System;
using System.IO;
using System.Text;
using System.Threading;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Extensions;
using Alis.Extension.Ai.Agent;

namespace Alis.App.Engine.Agent
{
    /// <summary>
    ///     Headless agent CLI commands: <c>--mcp-server</c> runs the newline-delimited stdio
    ///     MCP transport for OpenCode local servers; <c>--mcp-http</c> starts the HTTP transport.
    /// </summary>
    public static class AgentCli
    {
        /// <summary>
        ///     Returns true when the arguments selected an agent command. The exit code is set
        ///     to zero on success and non-zero on invalid arguments or startup failure.
        /// </summary>
        public static bool TryRun(string[] args, out int exitCode)
        {
            exitCode = 0;
            if (args == null || args.Length == 0)
            {
                return false;
            }

            string command = (args[0] ?? string.Empty).Trim().ToLowerInvariant();
            bool stdio = command == "--mcp-server" || command == "--mcp" || command == "--mcp-stdio";
            bool httpMode = command == "--mcp-http";
            if (!stdio && !httpMode)
            {
                return false;
            }

            string projectRoot = string.Empty;
            string hostOverride = string.Empty;
            string tokenOverride = string.Empty;
            int portOverride = -1;
            for (int i = 1; i < args.Length; i++)
            {
                string argument = args[i] ?? string.Empty;
                if ((string.Equals(argument, "--project", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(argument, "--project-root", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(argument, "--host", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(argument, "--port", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(argument, "--token", StringComparison.OrdinalIgnoreCase)))
                {
                    if (i + 1 >= args.Length)
                    {
                        Console.Error.WriteLine("error: " + argument + " requires a value.");
                        exitCode = 2;
                        return true;
                    }

                    string value = args[++i] ?? string.Empty;
                    if (argument == "--project" || argument == "--project-root")
                    {
                        projectRoot = value;
                    }
                    else if (argument == "--host")
                    {
                        hostOverride = value;
                    }
                    else if (argument == "--port")
                    {
                        if (!int.TryParse(value, out portOverride) || portOverride <= 0 || portOverride > 65535)
                        {
                            Console.Error.WriteLine("error: invalid --port value '" + value + "'.");
                            exitCode = 2;
                            return true;
                        }
                    }
                    else
                    {
                        tokenOverride = value;
                    }

                    continue;
                }

                Console.Error.WriteLine("error: unknown argument '" + argument + "'.");
                exitCode = 2;
                return true;
            }

            if (string.IsNullOrWhiteSpace(projectRoot))
            {
                projectRoot = Environment.CurrentDirectory;
            }

            projectRoot = Path.GetFullPath(projectRoot);
            if (!AiAgentExtension.IsEnabled(projectRoot))
            {
                Console.Error.WriteLine("error: the optional ai.agent extension is disabled for this project. " +
                                        "Enable it in the Extensions window or project.extensions.json before starting the MCP server.");
                exitCode = 1;
                return true;
            }

            AgentSettings settings = AgentProjectSettingsStore.Load(projectRoot);
            if (!string.IsNullOrEmpty(hostOverride))
            {
                settings.Host = hostOverride;
            }

            if (portOverride > 0)
            {
                settings.Port = portOverride;
            }

            if (!string.IsNullOrEmpty(tokenOverride))
            {
                settings.AuthToken = tokenOverride;
            }

            settings.Normalize();
            AlisMcpToolProvider provider = new AlisMcpToolProvider(projectRoot, settings);
            if (stdio)
            {
                try
                {
                    Console.InputEncoding = new UTF8Encoding(false);
                    Console.OutputEncoding = new UTF8Encoding(false);
                }
                catch
                {
                    // Encoding overrides are unavailable when streams are redirected on some hosts.
                }

                McpServer server = provider.CreateServer();
                McpStdioServer.Run(server, Console.In, Console.Out);
                exitCode = 0;
                return true;
            }

            McpServer httpProtocolServer = provider.CreateServer();
            McpHttpServer httpListener = new McpHttpServer(httpProtocolServer, settings.Host, settings.Port, settings.AuthToken);
            if (!httpListener.Start(out string error))
            {
                Console.Error.WriteLine("error: " + error);
                exitCode = 1;
                return true;
            }

            Console.Error.WriteLine("[mcp] listening on " + httpListener.Url.OriginalString);
            while (httpListener.IsRunning)
            {
                Thread.Sleep(200);
            }

            httpListener.Dispose();
            exitCode = 0;
            return true;
        }
    }
}
#endif
