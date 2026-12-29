#if ALIS_EXTENSION_AI_AGENT
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Extensions;
using Alis.Extension.Ai.Agent;

namespace Alis.App.Engine.Agent
{
    /// <summary>
    ///     Registers and executes the Alis MCP tools that let agents inspect and edit every part
    ///     of a project: files, assets, C# scripts, scenes and extension selections.
    /// </summary>
    public sealed class AlisMcpToolProvider
    {
        private readonly string _projectRoot;
        private readonly AgentSettings _settings;
        private readonly Action _onProjectChanged;
        private readonly EditorAutomationController _editorAutomation;

        /// <summary>Initializes a tool provider for a project root and agent settings.</summary>
        public AlisMcpToolProvider(string projectRoot, AgentSettings settings, Action onProjectChanged = null,
            EditorAutomationController editorAutomation = null)
        {
            _projectRoot = Path.GetFullPath(string.IsNullOrWhiteSpace(projectRoot)
                ? Environment.CurrentDirectory
                : projectRoot);
            _settings = (settings ?? new AgentSettings()).Clone();
            _onProjectChanged = onProjectChanged;
            _editorAutomation = editorAutomation;
        }

        /// <summary>Gets the resolved absolute project root.</summary>
        public string ProjectRoot => _projectRoot;

        /// <summary>Creates an MCP registry with every Alis project editing tool.</summary>
        public McpToolRegistry CreateRegistry()
        {
            McpToolRegistry registry = new McpToolRegistry();
            RegisterProjectTools(registry);
            RegisterFileTools(registry);
            RegisterScriptTools(registry);
            RegisterSceneTools(registry);
            RegisterExtensionTools(registry);
            RegisterEditorTools(registry);
            RegisterGameTools(registry);
            return registry;
        }

        /// <summary>Creates a configured MCP server using this provider.</summary>
        public McpServer CreateServer(string instructions = null)
        {
            McpServer server = new McpServer(CreateRegistry(), instructions ?? BuildInstructions());
            server.Name = "alis-engine";
            server.Version = EngineCli.Version;
            return server;
        }

        private static string BuildInstructions()
        {
            return "Alis Engine project MCP server. Use the provided tools to inspect and edit " +
                   "project files, assets, C# scripts (Assets/Scripts), scene JSON documents " +
                   "(Assets/Scenes), and project extension selections. All paths are relative to " +
                   "the active project root. Prefer dedicated script/scene tools for those files so " +
                   "the engine keeps validation and storage rules consistent. " +
                   "You can also drive the live editor with list_windows, get_editor_state, " +
                   "show_window, hide_window, toggle_window, set_window_visibility, move_window, " +
                   "show_all_windows, reset_layout, apply_layout_preset, execute_menu_action, set_play_state, open_scene " +
                   "and save_scene. Use apply_layout_preset with game-dev, coding, play or default to " +
                   "rearrange the whole workspace. To create complete games from a prompt, call " +
                   "create_game_from_prompt first, then refine the generated scene and script with " +
                   "write_scene/write_script, verify with validate_scene and play with set_play_state.";
        }

        private void RegisterProjectTools(McpToolRegistry registry)
        {
            registry.Register("get_project_info",
                "Return project root, engine version, counts and active extension/agent settings.",
                """{"type":"object","properties":{}}""",
                _ => GetProjectInfo());

            registry.Register("list_files",
                "List project files and directories under a relative path. Build output folders are skipped.",
                """{"type":"object","properties":{"path":{"type":"string","description":"Relative folder, defaults to ."},"recursive":{"type":"boolean","description":"Recurse into subfolders."},"limit":{"type":"integer","description":"Maximum entries (default 200, max 1000)."}},"additionalProperties":false}""",
                arguments => ListFiles(arguments));

            registry.Register("read_file",
                "Read a project file as UTF-8 text or base64 bytes.",
                """{"type":"object","properties":{"path":{"type":"string","description":"Project-relative file path."},"encoding":{"type":"string","enum":["utf8","base64"],"description":"Return encoding (default utf8)."},"max_bytes":{"type":"integer","description":"Optional smaller byte limit."}},"required":["path"],"additionalProperties":false}""",
                arguments => ReadFile(arguments));

            registry.Register("write_file",
                "Create or replace a project file from UTF-8 text or base64 bytes. Requires write permission.",
                """{"type":"object","properties":{"path":{"type":"string","description":"Project-relative file path."},"content":{"type":"string","description":"File content."},"encoding":{"type":"string","enum":["utf8","base64"],"description":"Content encoding (default utf8)."},"create_directories":{"type":"boolean","description":"Create missing parent folders (default true)."}},"required":["path","content"],"additionalProperties":false}""",
                arguments => WriteFile(arguments));

            registry.Register("delete_file",
                "Delete one project file. Requires delete permission.",
                """{"type":"object","properties":{"path":{"type":"string","description":"Project-relative file path."}},"required":["path"],"additionalProperties":false}""",
                arguments => DeleteFile(arguments));

            registry.Register("create_directory",
                "Create a directory inside the project. Requires write permission.",
                """{"type":"object","properties":{"path":{"type":"string","description":"Project-relative directory path."}},"required":["path"],"additionalProperties":false}""",
                arguments => CreateDirectory(arguments));
        }

        private void RegisterFileTools(McpToolRegistry registry)
        {
            // File tool registrations are grouped in RegisterProjectTools; this hook keeps the
            // registration order explicit for future providers.
            _ = registry;
        }

        private void RegisterScriptTools(McpToolRegistry registry)
        {
            registry.Register("list_scripts",
                "List all C# scripts in the project.",
                """{"type":"object","properties":{}}""",
                _ => ListScripts());

            registry.Register("read_script",
                "Read a project C# script.",
                """{"type":"object","properties":{"path":{"type":"string","description":"Script path, e.g. Assets/Scripts/PlayerController.cs."}},"required":["path"],"additionalProperties":false}""",
                arguments => ReadScript(arguments));

            registry.Register("write_script",
                "Create or overwrite a project C# script. Requires write permission.",
                """{"type":"object","properties":{"path":{"type":"string","description":"Project-relative .cs path."},"content":{"type":"string","description":"Complete C# source."}},"required":["path","content"],"additionalProperties":false}""",
                arguments => WriteScript(arguments));

            registry.Register("create_script",
                "Create a new C# script under Assets/Scripts using the engine template when content is omitted.",
                """{"type":"object","properties":{"name":{"type":"string","description":"Script file or class name."},"content":{"type":"string","description":"Optional complete C# source."}},"required":["name"],"additionalProperties":false}""",
                arguments => CreateScript(arguments));

            registry.Register("delete_script",
                "Delete a project C# script. Requires delete permission.",
                """{"type":"object","properties":{"path":{"type":"string","description":"Project-relative .cs path."}},"required":["path"],"additionalProperties":false}""",
                arguments => DeleteScript(arguments));
        }

        private void RegisterSceneTools(McpToolRegistry registry)
        {
            registry.Register("list_scenes",
                "List scene documents stored in the project.",
                """{"type":"object","properties":{}}""",
                _ => ListScenes());

            registry.Register("read_scene",
                "Read a scene document JSON by scene name.",
                """{"type":"object","properties":{"name":{"type":"string","description":"Scene name without .scene.json."}},"required":["name"],"additionalProperties":false}""",
                arguments => ReadScene(arguments));

            registry.Register("write_scene",
                "Validate and write a scene document JSON by scene name. Requires write permission.",
                """{"type":"object","properties":{"name":{"type":"string","description":"Scene name without .scene.json."},"json":{"type":"string","description":"Complete scene JSON."}},"required":["name","json"],"additionalProperties":false}""",
                arguments => WriteScene(arguments));

            registry.Register("delete_scene",
                "Delete a scene document. Requires delete permission.",
                """{"type":"object","properties":{"name":{"type":"string","description":"Scene name without .scene.json."}},"required":["name"],"additionalProperties":false}""",
                arguments => DeleteScene(arguments));

            registry.Register("validate_scene",
                "Validate a scene JSON document passed directly or by scene name.",
                """{"type":"object","properties":{"json":{"type":"string","description":"Scene JSON to validate."},"name":{"type":"string","description":"Existing scene name to validate."}},"additionalProperties":false}""",
                arguments => ValidateScene(arguments));

            registry.Register("scene_summary",
                "Return a compact summary of a scene's objects, camera and collections.",
                """{"type":"object","properties":{"name":{"type":"string","description":"Scene name without .scene.json."}},"required":["name"],"additionalProperties":false}""",
                arguments => SceneSummary(arguments));
        }

        private void RegisterExtensionTools(McpToolRegistry registry)
        {
            registry.Register("list_extensions",
                "List every engine extension, whether it is enabled for this project and whether it is compiled in this build.",
                """{"type":"object","properties":{}}""",
                _ => ListExtensions());

            registry.Register("get_project_extensions",
                "Return the extension identifiers enabled for this project.",
                """{"type":"object","properties":{}}""",
                _ => GetProjectExtensions());

            registry.Register("set_extension",
                "Enable or disable one optional extension for this project. Requires write permission.",
                """{"type":"object","properties":{"id":{"type":"string","description":"Extension id, e.g. media.ffmpeg or ai.agent."},"enabled":{"type":"boolean","description":"True to enable, false to disable."}},"required":["id","enabled"],"additionalProperties":false}""",
                arguments => SetExtension(arguments));
        }

        private void RegisterEditorTools(McpToolRegistry registry)
        {
            registry.Register("list_windows",
                "List every editor tool window with visibility, sidebar side (Left/Right), top/bottom section and sidebar index.",
                """{"type":"object","properties":{}}""",
                _ => ListWindows());

            registry.Register("get_editor_state",
                "Return active project, scene, object counts, selection, play state and status message from the live editor.",
                """{"type":"object","properties":{}}""",
                _ => GetEditorState());

            registry.Register("show_window",
                "Show and focus an editor tool window (console, scene, game, agents, inspector, project, assets, hierarchy, etc.).",
                """{"type":"object","properties":{"id":{"type":"string","description":"Window id or alias, e.g. scene, game, console, agents, inspector."}},"required":["id"],"additionalProperties":false}""",
                arguments => ShowWindowTool(arguments));

            registry.Register("hide_window",
                "Hide an editor tool window.",
                """{"type":"object","properties":{"id":{"type":"string","description":"Window id or alias."}},"required":["id"],"additionalProperties":false}""",
                arguments => HideWindowTool(arguments));

            registry.Register("toggle_window",
                "Toggle visibility of an editor tool window.",
                """{"type":"object","properties":{"id":{"type":"string","description":"Window id or alias."}},"required":["id"],"additionalProperties":false}""",
                arguments => ToggleWindowTool(arguments));

            registry.Register("focus_window",
                "Alias of show_window: show and focus an editor tool window.",
                """{"type":"object","properties":{"id":{"type":"string","description":"Window id or alias."}},"required":["id"],"additionalProperties":false}""",
                arguments => ShowWindowTool(arguments));

            registry.Register("set_window_visibility",
                "Set explicit visibility for an editor tool window and optionally focus it.",
                """{"type":"object","properties":{"id":{"type":"string","description":"Window id or alias."},"visible":{"type":"boolean","description":"True to show, false to hide."},"focus":{"type":"boolean","description":"Focus the window when showing (default true)."}},"required":["id","visible"],"additionalProperties":false}""",
                arguments => SetWindowVisibilityTool(arguments));

            registry.Register("move_window",
                "Move an editor tool window button to a left/right sidebar, top/bottom section, index or relative position.",
                """{"type":"object","properties":{"id":{"type":"string","description":"Window id or alias to move."},"side":{"type":"string","enum":["left","right"],"description":"Target sidebar."},"section":{"type":"string","enum":["top","bottom"],"description":"Optional target top/bottom section."},"index":{"type":"integer","description":"Optional zero-based position in the sidebar."},"relative_to":{"type":"string","description":"Optional window id to move next to."},"after":{"type":"boolean","description":"Place after relative_to when true."},"prepend":{"type":"boolean","description":"Place at the start of the target section."}},"required":["id","side"],"additionalProperties":false}""",
                arguments => MoveWindowTool(arguments));

            registry.Register("show_all_windows",
                "Make every editor tool window visible without resetting dock positions.",
                """{"type":"object","properties":{}}""",
                _ => ShowAllWindowsTool());

            registry.Register("reset_layout",
                "Reset the editor tool window layout and sidebar order to defaults.",
                """{"type":"object","properties":{}}""",
                _ => ResetLayoutTool());

            registry.Register("apply_layout_preset",
                "Rearrange every editor tool window into a workspace preset: game-dev (scene/game/inspector/agents on the right, project/assets/console on the left), coding or play.",
                """{"type":"object","properties":{"preset":{"type":"string","enum":["default","game-dev","coding","play"],"description":"Layout preset to apply."}},"required":["preset"],"additionalProperties":false}""",
                arguments => ApplyLayoutPresetTool(arguments));

            registry.Register("execute_menu_action",
                "Execute a registered editor menu action by name, such as Play, Save, Scene View, Console or Create Empty.",
                """{"type":"object","properties":{"action":{"type":"string","description":"Registered menu action identifier."}},"required":["action"],"additionalProperties":false}""",
                arguments => ExecuteMenuActionTool(arguments));

            registry.Register("set_play_state",
                "Control play mode (play, pause, stop, step or reset) and focus the Game window when starting.",
                """{"type":"object","properties":{"state":{"type":"string","enum":["play","pause","stop","step","reset"],"description":"Play mode command."}},"required":["state"],"additionalProperties":false}""",
                arguments => SetPlayStateTool(arguments));

            registry.Register("open_scene",
                "Load a saved scene document into the live editor and focus the Scene window.",
                """{"type":"object","properties":{"name":{"type":"string","description":"Saved scene name without .scene.json."}},"required":["name"],"additionalProperties":false}""",
                arguments => OpenSceneTool(arguments));

            registry.Register("save_scene",
                "Save the current editor scene document to the project.",
                """{"type":"object","properties":{}}""",
                _ => SaveSceneTool());
        }

        private void RegisterGameTools(McpToolRegistry registry)
        {
            registry.Register("create_game_from_prompt",
                "Create a complete playable game scaffold from a prompt: infers the genre, writes a validated scene with player/behaviors/collectibles/enemies/goal and a starter C# script, then optionally opens it in the editor.",
                """{"type":"object","properties":{"prompt":{"type":"string","description":"Natural-language description of the game to create."},"name":{"type":"string","description":"Optional scene and game name."},"open_in_editor":{"type":"boolean","description":"Load the generated scene in the live editor (default true)."},"focus_windows":{"type":"boolean","description":"Arrange Scene, Game, Assets and Console windows (default true)."}},"required":["prompt"],"additionalProperties":false}""",
                arguments => CreateGameFromPromptTool(arguments));
        }

        private McpToolResult GetProjectInfo()
        {
            ProjectExtensionSettings extensions = ProjectExtensionStore.Load(_projectRoot);
            Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["name"] = Path.GetFileName(_projectRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)),
                ["projectRoot"] = _projectRoot,
                ["engineVersion"] = EngineCli.Version,
                ["enabledExtensions"] = ToObjectList(extensions.EnabledIds),
                ["scripts"] = ScriptStorage.ListScripts(_projectRoot).Count,
                ["scenes"] = SceneStorage.ListScenes(_projectRoot).Count,
                ["allowFileWrites"] = _settings.AllowFileWrites,
                ["allowFileDeletes"] = _settings.AllowFileDeletes,
                ["maxFileBytes"] = _settings.MaxFileBytes,
                ["provider"] = _settings.Provider,
                ["model"] = _settings.Model
            };
            return McpToolResult.Json(result);
        }

        private McpToolResult ListFiles(Dictionary<string, object> arguments)
        {
            string relative = AgentJson.GetString(arguments, "path", ".");
            string directory = ResolvePath(relative, true, out string error);
            if (directory == null)
            {
                return McpToolResult.Error(error);
            }

            if (!Directory.Exists(directory))
            {
                return McpToolResult.Error("Directory not found: " + relative);
            }

            bool recursive = AgentJson.GetBool(arguments, "recursive", false);
            int limit = AgentJson.GetInt(arguments, "limit", 200);
            if (limit <= 0)
            {
                limit = 200;
            }
            else if (limit > 1000)
            {
                limit = 1000;
            }

            List<string> entries = new List<string>();
            bool truncated = CollectEntries(directory, recursive, entries, limit + 1);
            entries.Sort(StringComparer.OrdinalIgnoreCase);
            List<object> output = new List<object>();
            int count = Math.Min(entries.Count, limit);
            for (int i = 0; i < count; i++)
            {
                string full = entries[i];
                string relativePath = Path.GetRelativePath(_projectRoot, full).Replace('\\', '/');
                bool isDirectory = Directory.Exists(full);
                Dictionary<string, object> entry = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["path"] = relativePath,
                    ["type"] = isDirectory ? "directory" : "file"
                };
                if (!isDirectory)
                {
                    try
                    {
                        FileInfo info = new FileInfo(full);
                        entry["size"] = info.Length;
                        entry["modifiedUtc"] = info.LastWriteTimeUtc.ToString("o", System.Globalization.CultureInfo.InvariantCulture);
                    }
                    catch
                    {
                        // Metadata is best-effort.
                    }
                }

                output.Add(entry);
            }

            Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["root"] = _projectRoot,
                ["path"] = relative,
                ["entries"] = output,
                ["truncated"] = truncated || entries.Count > limit
            };
            return McpToolResult.Json(result);
        }

        private McpToolResult ReadFile(Dictionary<string, object> arguments)
        {
            string relative = RequireString(arguments, "path", out string error);
            if (relative == null)
            {
                return McpToolResult.Error(error);
            }

            string full = ResolvePath(relative, false, out error);
            if (full == null)
            {
                return McpToolResult.Error(error);
            }

            if (!File.Exists(full))
            {
                return McpToolResult.Error("File not found: " + relative);
            }

            int limit = _settings.MaxFileBytes;
            int requested = AgentJson.GetInt(arguments, "max_bytes", limit);
            if (requested > 0 && requested < limit)
            {
                limit = requested;
            }

            FileInfo info = new FileInfo(full);
            if (info.Length > limit)
            {
                return McpToolResult.Error("File is larger than the configured read limit (" + limit + " bytes): " + relative);
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(full);
                string encoding = AgentJson.GetString(arguments, "encoding", "utf8").Trim().ToLowerInvariant();
                string content = encoding == "base64" ? Convert.ToBase64String(bytes) : Encoding.UTF8.GetString(bytes);
                Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["path"] = relative,
                    ["encoding"] = encoding == "base64" ? "base64" : "utf8",
                    ["bytes"] = bytes.Length,
                    ["content"] = content
                };
                return McpToolResult.Json(result);
            }
            catch (Exception exception)
            {
                return McpToolResult.Error("Could not read file: " + exception.Message);
            }
        }

        private McpToolResult WriteFile(Dictionary<string, object> arguments)
        {
            if (!_settings.AllowFileWrites)
            {
                return McpToolResult.Error("File writes are disabled in project.agent.json (allowFileWrites=false).");
            }

            string relative = RequireString(arguments, "path", out string error);
            if (relative == null)
            {
                return McpToolResult.Error(error);
            }

            if (!arguments.TryGetValue("content", out object contentValue) || contentValue == null)
            {
                return McpToolResult.Error("Argument 'content' is required.");
            }

            string content = contentValue as string ?? AgentJson.GetString(arguments, "content", string.Empty);
            string full = ResolvePath(relative, false, out error);
            if (full == null)
            {
                return McpToolResult.Error(error);
            }

            string encoding = AgentJson.GetString(arguments, "encoding", "utf8").Trim().ToLowerInvariant();
            byte[] bytes;
            try
            {
                bytes = encoding == "base64" ? Convert.FromBase64String(content) : Encoding.UTF8.GetBytes(content);
            }
            catch (Exception exception)
            {
                return McpToolResult.Error("Invalid file content: " + exception.Message);
            }

            if (bytes.Length > _settings.MaxFileBytes)
            {
                return McpToolResult.Error("File content exceeds maxFileBytes (" + _settings.MaxFileBytes + ").");
            }

            try
            {
                if (Directory.Exists(full))
                {
                    return McpToolResult.Error("Path is a directory: " + relative);
                }

                bool createDirectories = AgentJson.GetBool(arguments, "create_directories", true);
                string directory = Path.GetDirectoryName(full);
                if (createDirectories && !string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                Alis.App.Engine.Core.AtomicFile.WriteAllBytes(full, bytes);
                NotifyChanged();
                return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["path"] = relative,
                    ["bytes"] = bytes.Length,
                    ["written"] = true
                });
            }
            catch (Exception exception)
            {
                return McpToolResult.Error("Could not write file: " + exception.Message);
            }
        }

        private McpToolResult DeleteFile(Dictionary<string, object> arguments)
        {
            if (!_settings.AllowFileDeletes)
            {
                return McpToolResult.Error("File deletion is disabled in project.agent.json (allowFileDeletes=false).");
            }

            string relative = RequireString(arguments, "path", out string error);
            if (relative == null)
            {
                return McpToolResult.Error(error);
            }

            string full = ResolvePath(relative, false, out error);
            if (full == null)
            {
                return McpToolResult.Error(error);
            }

            if (!File.Exists(full))
            {
                return McpToolResult.Error("File not found: " + relative);
            }

            try
            {
                File.Delete(full);
                NotifyChanged();
                return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["path"] = relative,
                    ["deleted"] = true
                });
            }
            catch (Exception exception)
            {
                return McpToolResult.Error("Could not delete file: " + exception.Message);
            }
        }

        private McpToolResult CreateDirectory(Dictionary<string, object> arguments)
        {
            if (!_settings.AllowFileWrites)
            {
                return McpToolResult.Error("File writes are disabled in project.agent.json (allowFileWrites=false).");
            }

            string relative = RequireString(arguments, "path", out string error);
            if (relative == null)
            {
                return McpToolResult.Error(error);
            }

            string full = ResolvePath(relative, false, out error);
            if (full == null)
            {
                return McpToolResult.Error(error);
            }

            try
            {
                Directory.CreateDirectory(full);
                NotifyChanged();
                return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["path"] = relative,
                    ["created"] = true
                });
            }
            catch (Exception exception)
            {
                return McpToolResult.Error("Could not create directory: " + exception.Message);
            }
        }

        private McpToolResult ListScripts()
        {
            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["scripts"] = ToObjectList(ScriptStorage.ListScripts(_projectRoot))
            });
        }

        private McpToolResult ReadScript(Dictionary<string, object> arguments)
        {
            string path = RequireString(arguments, "path", out string error);
            if (path == null)
            {
                return McpToolResult.Error(error);
            }

            if (!ScriptStorage.LoadScript(_projectRoot, path, out string content, out error))
            {
                return McpToolResult.Error(error);
            }

            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["path"] = path,
                ["content"] = content
            });
        }

        private McpToolResult WriteScript(Dictionary<string, object> arguments)
        {
            if (!_settings.AllowFileWrites)
            {
                return McpToolResult.Error("File writes are disabled in project.agent.json (allowFileWrites=false).");
            }

            string path = RequireString(arguments, "path", out string error);
            if (path == null)
            {
                return McpToolResult.Error(error);
            }

            string content = AgentJson.GetString(arguments, "content", null);
            if (content == null)
            {
                return McpToolResult.Error("Argument 'content' is required.");
            }

            if (Encoding.UTF8.GetByteCount(content) > _settings.MaxFileBytes)
            {
                return McpToolResult.Error("Script exceeds maxFileBytes (" + _settings.MaxFileBytes + ").");
            }

            if (!ScriptStorage.SaveScript(_projectRoot, path, content, out error))
            {
                return McpToolResult.Error(error);
            }

            NotifyChanged();
            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["path"] = path,
                ["saved"] = true
            });
        }

        private McpToolResult CreateScript(Dictionary<string, object> arguments)
        {
            if (!_settings.AllowFileWrites)
            {
                return McpToolResult.Error("File writes are disabled in project.agent.json (allowFileWrites=false).");
            }

            string name = RequireString(arguments, "name", out string error);
            if (name == null)
            {
                return McpToolResult.Error(error);
            }

            string content = AgentJson.GetString(arguments, "content", string.Empty);
            if (string.IsNullOrEmpty(content))
            {
                string fileName = ScriptStorage.SanitizeScriptFileName(name);
                content = ScriptStorage.CreateDefaultScriptContent(ScriptStorage.GetClassName(fileName));
            }

            if (!ScriptStorage.CreateScript(_projectRoot, name, content, out string relativePath, out error))
            {
                return McpToolResult.Error(error);
            }

            NotifyChanged();
            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["path"] = relativePath,
                ["created"] = true
            });
        }

        private McpToolResult DeleteScript(Dictionary<string, object> arguments)
        {
            if (!_settings.AllowFileDeletes)
            {
                return McpToolResult.Error("File deletion is disabled in project.agent.json (allowFileDeletes=false).");
            }

            string path = RequireString(arguments, "path", out string error);
            if (path == null)
            {
                return McpToolResult.Error(error);
            }

            if (!ScriptStorage.DeleteScript(_projectRoot, path, out error))
            {
                return McpToolResult.Error(error);
            }

            NotifyChanged();
            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["path"] = path,
                ["deleted"] = true
            });
        }

        private McpToolResult ListScenes()
        {
            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["scenes"] = ToObjectList(SceneStorage.ListScenes(_projectRoot))
            });
        }

        private McpToolResult ReadScene(Dictionary<string, object> arguments)
        {
            string name = RequireString(arguments, "name", out string error);
            if (name == null)
            {
                return McpToolResult.Error(error);
            }

            if (!SceneStorage.TryLoad(_projectRoot, name, out string json, out string location))
            {
                return McpToolResult.Error("Scene not found: " + name + " (" + location + ")");
            }

            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["name"] = name,
                ["json"] = json,
                ["location"] = location
            });
        }

        private McpToolResult WriteScene(Dictionary<string, object> arguments)
        {
            if (!_settings.AllowFileWrites)
            {
                return McpToolResult.Error("File writes are disabled in project.agent.json (allowFileWrites=false).");
            }

            string name = RequireString(arguments, "name", out string error);
            if (name == null)
            {
                return McpToolResult.Error(error);
            }

            string json = AgentJson.GetString(arguments, "json", null);
            if (json == null)
            {
                return McpToolResult.Error("Argument 'json' is required.");
            }

            if (Encoding.UTF8.GetByteCount(json) > _settings.MaxFileBytes)
            {
                return McpToolResult.Error("Scene JSON exceeds maxFileBytes (" + _settings.MaxFileBytes + ").");
            }

            if (!SceneDocumentCodec.TryDeserialize(json, out SceneDocument scene))
            {
                return McpToolResult.Error("Scene JSON could not be parsed.");
            }

            SceneValidationResult validation = SceneValidator.Validate(scene);
            if (!validation.IsValid)
            {
                return McpToolResult.Error("Scene validation failed: " + FormatValidation(validation));
            }

            if (!SceneStorage.Save(_projectRoot, name, json, out string location))
            {
                return McpToolResult.Error("Could not save scene: " + location);
            }

            NotifyChanged();
            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["name"] = name,
                ["location"] = location,
                ["saved"] = true,
                ["valid"] = true
            });
        }

        private McpToolResult DeleteScene(Dictionary<string, object> arguments)
        {
            if (!_settings.AllowFileDeletes)
            {
                return McpToolResult.Error("File deletion is disabled in project.agent.json (allowFileDeletes=false).");
            }

            string name = RequireString(arguments, "name", out string error);
            if (name == null)
            {
                return McpToolResult.Error(error);
            }

            if (!SceneStorage.Delete(_projectRoot, name))
            {
                return McpToolResult.Error("Scene not found or could not be deleted: " + name);
            }

            NotifyChanged();
            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["name"] = name,
                ["deleted"] = true
            });
        }

        private McpToolResult ValidateScene(Dictionary<string, object> arguments)
        {
            string json = AgentJson.GetString(arguments, "json", null);
            if (string.IsNullOrEmpty(json))
            {
                string name = RequireString(arguments, "name", out string error);
                if (name == null)
                {
                    return McpToolResult.Error("Provide 'json' or 'name'. " + error);
                }

                if (!SceneStorage.TryLoad(_projectRoot, name, out json, out string location))
                {
                    return McpToolResult.Error("Scene not found: " + name + " (" + location + ")");
                }
            }

            if (!SceneDocumentCodec.TryDeserialize(json, out SceneDocument scene))
            {
                return McpToolResult.Error("Scene JSON could not be parsed.");
            }

            SceneValidationResult validation = SceneValidator.Validate(scene);
            List<object> messages = new List<object>();
            int warnings = 0;
            for (int i = 0; i < validation.Messages.Count; i++)
            {
                SceneValidationMessage message = validation.Messages[i];
                bool error = message.Severity == SceneValidationSeverity.Error;
                if (!error)
                {
                    warnings++;
                }

                messages.Add(new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["severity"] = error ? "error" : "warning",
                    ["message"] = message.Message
                });
            }

            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["valid"] = validation.IsValid,
                ["errorCount"] = validation.ErrorCount,
                ["warningCount"] = warnings,
                ["messages"] = messages
            });
        }

        private McpToolResult SceneSummary(Dictionary<string, object> arguments)
        {
            string name = RequireString(arguments, "name", out string error);
            if (name == null)
            {
                return McpToolResult.Error(error);
            }

            if (!SceneStorage.TryLoad(_projectRoot, name, out string json, out string location))
            {
                return McpToolResult.Error("Scene not found: " + name + " (" + location + ")");
            }

            if (!SceneDocumentCodec.TryDeserialize(json, out SceneDocument scene))
            {
                return McpToolResult.Error("Scene JSON could not be parsed.");
            }

            List<object> objects = new List<object>();
            for (int i = 0; i < scene.Objects.Count; i++)
            {
                SceneObject sceneObject = scene.Objects[i];
                if (sceneObject == null)
                {
                    continue;
                }

                objects.Add(new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["id"] = sceneObject.Id,
                    ["name"] = sceneObject.Name ?? string.Empty,
                    ["shape"] = sceneObject.Shape.ToString(),
                    ["positionX"] = sceneObject.Position.X,
                    ["positionY"] = sceneObject.Position.Y,
                    ["sizeX"] = sceneObject.Size.X,
                    ["sizeY"] = sceneObject.Size.Y,
                    ["visible"] = sceneObject.Visible,
                    ["tag"] = sceneObject.Tag ?? string.Empty,
                    ["layer"] = sceneObject.Layer,
                    ["order"] = sceneObject.Order
                });
            }

            Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["name"] = name,
                ["sceneName"] = scene.Name ?? string.Empty,
                ["location"] = location,
                ["worldWidth"] = scene.WorldSize.X,
                ["worldHeight"] = scene.WorldSize.Y,
                ["gravity"] = scene.Gravity,
                ["objectCount"] = scene.Objects.Count,
                ["jointCount"] = scene.Joints.Count,
                ["animationClipCount"] = scene.AnimationClips.Count,
                ["audioClipCount"] = scene.AudioClips.Count,
                ["cameraEnabled"] = scene.Camera != null && scene.Camera.Enabled,
                ["objects"] = objects
            };
            return McpToolResult.Json(result);
        }

        private McpToolResult ListWindows()
        {
            if (!TryGetAutomation(out EditorAutomationController automation, out string error))
            {
                return McpToolResult.Error(error);
            }

            return McpToolResult.Json(automation.ListWindows());
        }

        private McpToolResult GetEditorState()
        {
            if (!TryGetAutomation(out EditorAutomationController automation, out string error))
            {
                return McpToolResult.Error(error);
            }

            return McpToolResult.Json(automation.GetEditorState());
        }

        private McpToolResult ShowWindowTool(Dictionary<string, object> arguments)
        {
            if (!TryGetAutomation(out EditorAutomationController automation, out string error))
            {
                return McpToolResult.Error(error);
            }

            string id = RequireString(arguments, "id", out error);
            if (id == null)
            {
                return McpToolResult.Error(error);
            }

            if (!automation.ShowWindow(id, out error))
            {
                return McpToolResult.Error(error);
            }

            return BuildWindowActionResult(automation, id, "shown");
        }

        private McpToolResult HideWindowTool(Dictionary<string, object> arguments)
        {
            if (!TryGetAutomation(out EditorAutomationController automation, out string error))
            {
                return McpToolResult.Error(error);
            }

            string id = RequireString(arguments, "id", out error);
            if (id == null)
            {
                return McpToolResult.Error(error);
            }

            if (!automation.HideWindow(id, out error))
            {
                return McpToolResult.Error(error);
            }

            return BuildWindowActionResult(automation, id, "hidden");
        }

        private McpToolResult ToggleWindowTool(Dictionary<string, object> arguments)
        {
            if (!TryGetAutomation(out EditorAutomationController automation, out string error))
            {
                return McpToolResult.Error(error);
            }

            string id = RequireString(arguments, "id", out error);
            if (id == null)
            {
                return McpToolResult.Error(error);
            }

            if (!automation.ToggleWindow(id, out string state))
            {
                return McpToolResult.Error(state);
            }

            return BuildWindowActionResult(automation, id, "toggled-" + state);
        }

        private McpToolResult SetWindowVisibilityTool(Dictionary<string, object> arguments)
        {
            if (!TryGetAutomation(out EditorAutomationController automation, out string error))
            {
                return McpToolResult.Error(error);
            }

            string id = RequireString(arguments, "id", out error);
            if (id == null)
            {
                return McpToolResult.Error(error);
            }

            if (!arguments.ContainsKey("visible"))
            {
                return McpToolResult.Error("Argument 'visible' is required.");
            }

            bool visible = AgentJson.GetBool(arguments, "visible", true);
            bool focus = AgentJson.GetBool(arguments, "focus", true);
            if (!automation.SetWindowVisibility(id, visible, focus, out error))
            {
                return McpToolResult.Error(error);
            }

            return BuildWindowActionResult(automation, id, visible ? "shown" : "hidden");
        }

        private McpToolResult MoveWindowTool(Dictionary<string, object> arguments)
        {
            if (!TryGetAutomation(out EditorAutomationController automation, out string error))
            {
                return McpToolResult.Error(error);
            }

            string id = RequireString(arguments, "id", out error);
            if (id == null)
            {
                return McpToolResult.Error(error);
            }

            string side = RequireString(arguments, "side", out error);
            if (side == null)
            {
                return McpToolResult.Error(error);
            }

            string section = AgentJson.GetString(arguments, "section", string.Empty);
            string relativeTo = AgentJson.GetString(arguments, "relative_to", string.Empty);
            int index = AgentJson.GetInt(arguments, "index", -1);
            bool after = AgentJson.GetBool(arguments, "after", false);
            bool prepend = AgentJson.GetBool(arguments, "prepend", false);
            if (!automation.MoveWindow(id, side, section, index, relativeTo, after, prepend, out error))
            {
                return McpToolResult.Error(error);
            }

            return BuildWindowActionResult(automation, id, "moved");
        }

        private McpToolResult ShowAllWindowsTool()
        {
            if (!TryGetAutomation(out EditorAutomationController automation, out string error))
            {
                return McpToolResult.Error(error);
            }

            automation.ShowAllWindows();
            return McpToolResult.Json(automation.ListWindows());
        }

        private McpToolResult ResetLayoutTool()
        {
            if (!TryGetAutomation(out EditorAutomationController automation, out string error))
            {
                return McpToolResult.Error(error);
            }

            automation.ResetLayout();
            Dictionary<string, object> result = automation.ListWindows();
            result["layoutResetRequested"] = true;
            return McpToolResult.Json(result);
        }

        private McpToolResult ApplyLayoutPresetTool(Dictionary<string, object> arguments)
        {
            if (!TryGetAutomation(out EditorAutomationController automation, out string error))
            {
                return McpToolResult.Error(error);
            }

            string preset = RequireString(arguments, "preset", out error);
            if (preset == null)
            {
                return McpToolResult.Error(error);
            }

            if (!automation.ApplyLayoutPreset(preset, out error))
            {
                return McpToolResult.Error(error);
            }

            Dictionary<string, object> result = automation.ListWindows();
            result["preset"] = preset.Trim().ToLowerInvariant();
            return McpToolResult.Json(result);
        }

        private McpToolResult ExecuteMenuActionTool(Dictionary<string, object> arguments)
        {
            if (!TryGetAutomation(out EditorAutomationController automation, out string error))
            {
                return McpToolResult.Error(error);
            }

            string action = RequireString(arguments, "action", out error);
            if (action == null)
            {
                return McpToolResult.Error(error);
            }

            if (!automation.ExecuteMenuAction(action, out error))
            {
                return McpToolResult.Error(error);
            }

            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["executed"] = action,
                ["editor"] = automation.GetEditorState()
            });
        }

        private McpToolResult SetPlayStateTool(Dictionary<string, object> arguments)
        {
            if (!TryGetAutomation(out EditorAutomationController automation, out string error))
            {
                return McpToolResult.Error(error);
            }

            string state = RequireString(arguments, "state", out error);
            if (state == null)
            {
                return McpToolResult.Error(error);
            }

            if (!automation.SetPlayState(state, out error))
            {
                return McpToolResult.Error(error);
            }

            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["state"] = state.Trim().ToLowerInvariant(),
                ["editor"] = automation.GetEditorState()
            });
        }

        private McpToolResult OpenSceneTool(Dictionary<string, object> arguments)
        {
            if (!TryGetAutomation(out EditorAutomationController automation, out string error))
            {
                return McpToolResult.Error(error);
            }

            string name = RequireString(arguments, "name", out error);
            if (name == null)
            {
                return McpToolResult.Error(error);
            }

            if (!automation.OpenScene(name, out error))
            {
                return McpToolResult.Error(error);
            }

            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["opened"] = name,
                ["editor"] = automation.GetEditorState()
            });
        }

        private McpToolResult SaveSceneTool()
        {
            if (!TryGetAutomation(out EditorAutomationController automation, out string error))
            {
                return McpToolResult.Error(error);
            }

            if (!automation.SaveScene(out error))
            {
                return McpToolResult.Error(error);
            }

            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["saved"] = true,
                ["editor"] = automation.GetEditorState()
            });
        }

        private McpToolResult CreateGameFromPromptTool(Dictionary<string, object> arguments)
        {
            if (!_settings.AllowFileWrites)
            {
                return McpToolResult.Error("File writes are disabled in project.agent.json (allowFileWrites=false).");
            }

            string prompt = RequireString(arguments, "prompt", out string error);
            if (prompt == null)
            {
                return McpToolResult.Error(error);
            }

            string requestedName = AgentJson.GetString(arguments, "name", string.Empty);
            bool openInEditor = AgentJson.GetBool(arguments, "open_in_editor", true);
            bool focusWindows = AgentJson.GetBool(arguments, "focus_windows", true);
            GameScaffoldResult scaffold = GamePromptScaffolder.Create(_projectRoot, prompt, requestedName);
            if (!scaffold.Success)
            {
                return McpToolResult.Error(scaffold.Error);
            }

            NotifyChanged();
            bool opened = false;
            string openError = string.Empty;
            List<object> focused = new List<object>();
            EditorAutomationController automation = _editorAutomation;
            if (automation != null)
            {
                if (openInEditor)
                {
                    opened = automation.OpenScene(scaffold.SceneName, out openError);
                }

                if (focusWindows)
                {
                    string[] windows = {"Assets", "Console", "Scene", "Game"};
                    for (int i = 0; i < windows.Length; i++)
                    {
                        bool focus = string.Equals(windows[i], "Scene", StringComparison.Ordinal);
                        if (automation.SetWindowVisibility(windows[i], true, focus, out _))
                        {
                            focused.Add(windows[i]);
                        }
                    }
                }
            }

            Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["success"] = true,
                ["sceneName"] = scaffold.SceneName,
                ["genre"] = scaffold.Genre,
                ["scenePath"] = scaffold.ScenePath,
                ["scriptPath"] = scaffold.ScriptPath,
                ["objectCount"] = scaffold.ObjectCount,
                ["summary"] = scaffold.Summary,
                ["openedInEditor"] = opened,
                ["openError"] = openError,
                ["focusedWindows"] = focused
            };
            return McpToolResult.Json(result);
        }

        private bool TryGetAutomation(out EditorAutomationController automation, out string error)
        {
            automation = _editorAutomation;
            error = string.Empty;
            if (automation == null)
            {
                error = "Editor automation is unavailable in headless mode. Run the engine editor to control windows and play mode.";
                return false;
            }

            return true;
        }

        private static McpToolResult BuildWindowActionResult(EditorAutomationController automation, string requestedId,
            string action)
        {
            if (!EditorAutomationController.TryResolveWindow(requestedId, out EditorToolWindowId windowId, out string error))
            {
                return McpToolResult.Error(error);
            }

            Dictionary<string, object> list = automation.ListWindows();
            List<object> windows = AgentJson.GetArray(list, "windows");
            Dictionary<string, object> window = null;
            if (windows != null)
            {
                string canonical = windowId.ToString();
                for (int i = 0; i < windows.Count; i++)
                {
                    Dictionary<string, object> candidate = AgentJson.AsObject(windows[i]);
                    if (candidate != null &&
                        string.Equals(AgentJson.GetString(candidate, "id", string.Empty), canonical, StringComparison.Ordinal))
                    {
                        window = candidate;
                        break;
                    }
                }
            }

            Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["action"] = action,
                ["window"] = windowId.ToString()
            };
            if (window != null)
            {
                result["visible"] = AgentJson.GetBool(window, "visible", false);
                result["sidebar"] = AgentJson.GetString(window, "sidebar", string.Empty);
                result["section"] = AgentJson.GetString(window, "section", string.Empty);
                result["index"] = AgentJson.GetInt(window, "index", -1);
            }

            return McpToolResult.Json(result);
        }

        private McpToolResult ListExtensions()
        {
            ProjectExtensionSettings projectExtensions = ProjectExtensionStore.Load(_projectRoot);
            List<object> list = new List<object>();
            IReadOnlyList<EngineExtensionDefinition> all = EngineExtensionCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                EngineExtensionDefinition definition = all[i];
                list.Add(new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["id"] = definition.Id,
                    ["displayName"] = definition.DisplayName,
                    ["description"] = definition.Description,
                    ["category"] = definition.Category.ToString(),
                    ["assemblyName"] = definition.AssemblyName,
                    ["defaultEnabled"] = definition.DefaultEnabled,
                    ["required"] = definition.Required,
                    ["compiledInCurrentBuild"] = definition.CompiledInCurrentBuild,
                    ["enabled"] = projectExtensions.IsEnabled(definition.Id)
                });
            }

            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["extensions"] = list
            });
        }

        private McpToolResult GetProjectExtensions()
        {
            ProjectExtensionSettings extensions = ProjectExtensionStore.Load(_projectRoot);
            return McpToolResult.Json(new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["enabled"] = ToObjectList(extensions.EnabledIds),
                ["settingsPath"] = ProjectExtensionStore.GetSettingsPath(_projectRoot)
            });
        }

        private McpToolResult SetExtension(Dictionary<string, object> arguments)
        {
            if (!_settings.AllowFileWrites)
            {
                return McpToolResult.Error("File writes are disabled in project.agent.json (allowFileWrites=false).");
            }

            string id = RequireString(arguments, "id", out string error);
            if (id == null)
            {
                return McpToolResult.Error(error);
            }

            if (!arguments.ContainsKey("enabled"))
            {
                return McpToolResult.Error("Argument 'enabled' is required.");
            }

            bool enabled = AgentJson.GetBool(arguments, "enabled", false);
            if (!ProjectExtensionStore.SetEnabled(_projectRoot, id, enabled, out error))
            {
                return McpToolResult.Error(error);
            }

            NotifyChanged();
            return GetProjectExtensions();
        }

        private void NotifyChanged()
        {
            try
            {
                _onProjectChanged?.Invoke();
            }
            catch
            {
                // UI refresh callbacks must not break tool execution.
            }
        }

        private static string RequireString(Dictionary<string, object> arguments, string key, out string error)
        {
            error = string.Empty;
            if (arguments == null || !arguments.TryGetValue(key, out object value) || value == null)
            {
                error = "Argument '" + key + "' is required.";
                return null;
            }

            string text = value as string ?? AgentJson.GetString(arguments, key, string.Empty);
            if (string.IsNullOrWhiteSpace(text))
            {
                error = "Argument '" + key + "' cannot be empty.";
                return null;
            }

            return text.Trim();
        }

        private static List<object> ToObjectList(IEnumerable<string> values)
        {
            List<object> list = new List<object>();
            if (values == null)
            {
                return list;
            }

            foreach (string value in values)
            {
                list.Add(value);
            }

            return list;
        }

        private string ResolvePath(string relativePath, bool allowRoot, out string error)
        {
            error = string.Empty;
            string candidate = (relativePath ?? string.Empty).Trim().Replace('\\', '/');
            if (candidate.Length == 0 && allowRoot)
            {
                return _projectRoot;
            }

            if (candidate.Length == 0)
            {
                error = "Path is required.";
                return null;
            }

            if (candidate.StartsWith("/", StringComparison.Ordinal) || Path.IsPathRooted(candidate))
            {
                error = "Path must be relative to the project root.";
                return null;
            }

            string[] parts = candidate.Split(new[] {'/'}, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                if (allowRoot)
                {
                    return _projectRoot;
                }

                error = "Path is required.";
                return null;
            }

            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part == "." || part == ".." || part.IndexOf(':') >= 0)
                {
                    error = "Path escapes the project directory.";
                    return null;
                }
            }

            try
            {
                string relative = string.Join(Path.DirectorySeparatorChar.ToString(), parts);
                string full = Path.GetFullPath(Path.Combine(_projectRoot, relative));
                string prefix = _projectRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) +
                                Path.DirectorySeparatorChar;
                StringComparison comparison = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS()
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal;
                if (!full.StartsWith(prefix, comparison))
                {
                    error = "Path escapes the project directory.";
                    return null;
                }

                if (IsSymlinkEscape(full, prefix, comparison))
                {
                    error = "Path resolves through a symbolic link outside the project directory.";
                    return null;
                }

                return full;
            }
            catch (Exception exception)
            {
                error = "Invalid path: " + exception.Message;
                return null;
            }
        }

        /// <summary>
        ///     Returns whether any existing segment of a project path is a symbolic link whose final
        ///     target escapes the project root.
        /// </summary>
        private static bool IsSymlinkEscape(string fullPath, string projectPrefix, StringComparison comparison)
        {
            try
            {
                string relative = fullPath.Substring(projectPrefix.Length);
                string[] segments = relative.Split(new[] {Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar},
                    StringSplitOptions.RemoveEmptyEntries);
                string current = projectPrefix.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                for (int i = 0; i < segments.Length; i++)
                {
                    current = Path.Combine(current, segments[i]);
                    bool directory = Directory.Exists(current);
                    bool file = !directory && File.Exists(current);
                    if (!directory && !file)
                    {
                        continue;
                    }

                    FileAttributes attributes = File.GetAttributes(current);
                    if ((attributes & FileAttributes.ReparsePoint) == 0)
                    {
                        continue;
                    }

                    FileSystemInfo info = directory ? (FileSystemInfo)new DirectoryInfo(current) : new FileInfo(current);
                    FileSystemInfo target = info.ResolveLinkTarget(true);
                    if (target == null)
                    {
                        continue;
                    }

                    string targetFull = Path.GetFullPath(target.FullName);
                    if (!targetFull.StartsWith(projectPrefix, comparison))
                    {
                        return true;
                    }
                }
            }
            catch
            {
                return true;
            }

            return false;
        }

        private bool CollectEntries(string directory, bool recursive, List<string> entries, int maxEntries,
            int depth = 0)
        {
            if (entries.Count > maxEntries || depth > 128)
            {
                return true;
            }

            string[] files;
            string[] directories;
            try
            {
                files = Directory.GetFiles(directory);
                directories = Directory.GetDirectories(directory);
            }
            catch
            {
                return false;
            }

            for (int i = 0; i < files.Length; i++)
            {
                entries.Add(files[i]);
                if (entries.Count > maxEntries)
                {
                    return true;
                }
            }

            for (int i = 0; i < directories.Length; i++)
            {
                string child = directories[i];
                string name = Path.GetFileName(child);
                if (IsIgnoredDirectory(name))
                {
                    continue;
                }

                bool reparsePoint = false;
                try
                {
                    reparsePoint = (File.GetAttributes(child) & FileAttributes.ReparsePoint) != 0;
                }
                catch
                {
                    reparsePoint = true;
                }

                if (reparsePoint)
                {
                    // Never follow directory symlinks: they can escape the project or create loops.
                    continue;
                }

                if (recursive)
                {
                    if (CollectEntries(child, true, entries, maxEntries, depth + 1))
                    {
                        return true;
                    }
                }
                else
                {
                    entries.Add(child);
                    if (entries.Count > maxEntries)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsIgnoredDirectory(string name)
        {
            return string.Equals(name, "bin", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(name, "obj", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(name, ".git", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(name, "node_modules", StringComparison.OrdinalIgnoreCase);
        }

        private static string FormatValidation(SceneValidationResult validation)
        {
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < validation.Messages.Count; i++)
            {
                SceneValidationMessage message = validation.Messages[i];
                if (message.Severity != SceneValidationSeverity.Error)
                {
                    continue;
                }

                if (builder.Length > 0)
                {
                    builder.Append(" | ");
                }

                builder.Append(message.Message);
            }

            return builder.ToString();
        }
    }
}
#endif
