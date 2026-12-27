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

        /// <summary>Initializes a tool provider for a project root and agent settings.</summary>
        public AlisMcpToolProvider(string projectRoot, AgentSettings settings, Action onProjectChanged = null)
        {
            _projectRoot = Path.GetFullPath(string.IsNullOrWhiteSpace(projectRoot)
                ? Environment.CurrentDirectory
                : projectRoot);
            _settings = (settings ?? new AgentSettings()).Clone();
            _onProjectChanged = onProjectChanged;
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
                   "the engine keeps validation and storage rules consistent.";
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

                File.WriteAllBytes(full, bytes);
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
                if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    error = "Path escapes the project directory.";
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

        private bool CollectEntries(string directory, bool recursive, List<string> entries, int maxEntries)
        {
            if (entries.Count > maxEntries)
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

                if (recursive)
                {
                    if (CollectEntries(child, true, entries, maxEntries))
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
