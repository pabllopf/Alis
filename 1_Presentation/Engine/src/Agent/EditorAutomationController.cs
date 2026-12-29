#if ALIS_EXTENSION_AI_AGENT
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Alis.Extension.Graphic.Ui;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Menus;

namespace Alis.App.Engine.Agent
{
    /// <summary>
    ///     Thread-safe automation facade that lets AI agents inspect and drive the live editor:
    ///     tool-window visibility, docking side/section, layout reset, menu actions, scene
    ///     loading/saving and play-mode control. Calls made from background MCP threads are
    ///     queued to the UI thread and drained on every frame.
    /// </summary>
    public sealed class EditorAutomationController : IDisposable
    {
        private sealed class PendingCommand
        {
            private const int StateQueued = 0;
            private const int StateRunning = 1;
            private const int StateCancelled = 2;

            private int _state;
            public Func<object> Action;
            public readonly TaskCompletionSource<object> Completion =
                new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);

            /// <summary>Atomically claims the queued command for execution on the UI thread.</summary>
            public bool TryStart()
            {
                return Interlocked.CompareExchange(ref _state, StateRunning, StateQueued) == StateQueued;
            }

            /// <summary>Cancels a command that has not started; returns true when cancellation won.</summary>
            public bool TryCancel()
            {
                return Interlocked.CompareExchange(ref _state, StateCancelled, StateQueued) == StateQueued;
            }
        }

        private readonly SpaceWork _spaceWork;
        private readonly ConcurrentQueue<PendingCommand> _queue = new ConcurrentQueue<PendingCommand>();
        private int _uiThreadId;
        private volatile bool _hasUiThread;
        private volatile bool _disposed;

        /// <summary>Initializes the automation controller for a space work.</summary>
        public EditorAutomationController(SpaceWork spaceWork)
        {
            _spaceWork = spaceWork ?? throw new ArgumentNullException(nameof(spaceWork));
            // The controller is constructed by the host on its UI thread; background MCP threads
            // are queued once a live ImGui context or UI frame loop exists.
            _uiThreadId = Environment.CurrentManagedThreadId;
            _hasUiThread = false;
        }

        /// <summary>Returns whether background callers must marshal through the UI queue.</summary>
        private bool ShouldQueueForUi()
        {
            if (Environment.CurrentManagedThreadId == _uiThreadId)
            {
                return false;
            }

            return _hasUiThread || ImGui.GetCurrentContext() != IntPtr.Zero;
        }

        /// <summary>Gets the number of commands currently waiting to run on the UI thread.</summary>
        internal int PendingQueueCount => _queue.Count;

        /// <summary>Marks the calling render loop as the UI thread and drains queued commands.</summary>
        public void ProcessPending()
        {
            _uiThreadId = Environment.CurrentManagedThreadId;
            _hasUiThread = true;
            while (_queue.TryDequeue(out PendingCommand command))
            {
                if (!command.TryStart())
                {
                    command.Completion.TrySetCanceled();
                    continue;
                }

                RunCommand(command);
            }

            // Commands enqueued while the queue was draining run on the next frame.
        }

        /// <summary>Returns every tool window with visibility, sidebar and ordering state.</summary>
        public Dictionary<string, object> ListWindows()
        {
            return Execute(() => BuildWindowList());
        }

        /// <summary>Returns a compact snapshot of the active editor state.</summary>
        public Dictionary<string, object> GetEditorState()
        {
            return Execute(() => BuildEditorState());
        }

        /// <summary>Shows and focuses a tool window.</summary>
        public bool ShowWindow(string id, out string error)
        {
            error = string.Empty;
            EditorToolWindowManager manager = _spaceWork.ToolWindows;
            if (manager == null)
            {
                error = "Editor tool window manager is unavailable.";
                return false;
            }

            if (!TryResolveWindow(id, out EditorToolWindowId windowId, out error))
            {
                return false;
            }

            Execute(() =>
            {
                manager.ShowAndFocus(windowId);
                return true;
            });
            return true;
        }

        /// <summary>Hides a tool window.</summary>
        public bool HideWindow(string id, out string error)
        {
            error = string.Empty;
            EditorToolWindowManager manager = _spaceWork.ToolWindows;
            if (manager == null)
            {
                error = "Editor tool window manager is unavailable.";
                return false;
            }

            if (!TryResolveWindow(id, out EditorToolWindowId windowId, out error))
            {
                return false;
            }

            Execute(() =>
            {
                manager.Hide(windowId);
                return true;
            });
            return true;
        }

        /// <summary>Toggles a tool window's visibility.</summary>
        public bool ToggleWindow(string id, out string error)
        {
            error = string.Empty;
            EditorToolWindowManager manager = _spaceWork.ToolWindows;
            if (manager == null)
            {
                error = "Editor tool window manager is unavailable.";
                return false;
            }

            if (!TryResolveWindow(id, out EditorToolWindowId windowId, out error))
            {
                return false;
            }

            bool nowVisible = false;
            Execute(() =>
            {
                manager.Toggle(windowId);
                nowVisible = manager.IsVisible(windowId);
                return true;
            });
            error = nowVisible ? "visible" : "hidden";
            return true;
        }

        /// <summary>Sets explicit visibility and optional focus for a tool window.</summary>
        public bool SetWindowVisibility(string id, bool visible, bool focus, out string error)
        {
            error = string.Empty;
            EditorToolWindowManager manager = _spaceWork.ToolWindows;
            if (manager == null)
            {
                error = "Editor tool window manager is unavailable.";
                return false;
            }

            if (!TryResolveWindow(id, out EditorToolWindowId windowId, out error))
            {
                return false;
            }

            Execute(() =>
            {
                if (visible)
                {
                    if (focus)
                    {
                        manager.ShowAndFocus(windowId);
                    }
                    else if (!manager.IsVisible(windowId))
                    {
                        manager.Toggle(windowId);
                    }
                }
                else
                {
                    manager.Hide(windowId);
                }

                return true;
            });
            return true;
        }

        /// <summary>
        ///     Moves a tool window button to a sidebar position. Supports absolute index,
        ///     top/bottom section placement and relative placement next to another window.
        /// </summary>
        public bool MoveWindow(string id, string side, string section, int index, string relativeTo, bool after,
            bool prepend, out string error)
        {
            error = string.Empty;
            EditorToolWindowManager manager = _spaceWork.ToolWindows;
            if (manager == null)
            {
                error = "Editor tool window manager is unavailable.";
                return false;
            }

            if (!TryResolveWindow(id, out EditorToolWindowId windowId, out error))
            {
                return false;
            }

            if (!TryResolveSide(side, out EditorToolWindowSidebar targetSide, out error))
            {
                return false;
            }

            EditorToolWindowId relativeId = 0;
            bool hasRelative = !string.IsNullOrWhiteSpace(relativeTo);
            if (hasRelative && !TryResolveWindow(relativeTo, out relativeId, out error))
            {
                return false;
            }

            bool hasSection = !string.IsNullOrWhiteSpace(section);
            EditorToolWindowSection parsedSection = EditorToolWindowSection.Top;
            if (hasSection && !TryResolveSection(section, out parsedSection, out error))
            {
                return false;
            }

            Execute(() =>
            {
                if (hasRelative)
                {
                    manager.MoveToolWindowRelative(windowId, targetSide, relativeId, after);
                }
                else if (index >= 0 && !hasSection)
                {
                    manager.MoveToolWindow(windowId, targetSide, index);
                }
                else if (hasSection && index < 0)
                {
                    manager.MoveToolWindowToSection(windowId, targetSide, parsedSection, prepend);
                }
                else if (index >= 0)
                {
                    manager.MoveToolWindow(windowId, targetSide, index);
                }
                else
                {
                    IReadOnlyList<EditorToolWindowId> items = manager.GetSidebarItems(targetSide);
                    manager.MoveToolWindow(windowId, targetSide, items.Count);
                }

                return true;
            });
            return true;
        }

        /// <summary>Restores the default sidebar order and docking layout on the next frame.</summary>
        public void ResetLayout()
        {
            EditorToolWindowManager manager = _spaceWork.ToolWindows;
            if (manager == null)
            {
                return;
            }

            Execute(() =>
            {
                manager.RequestResetLayout();
                return true;
            });
        }

        /// <summary>Shows every hidden tool window.</summary>
        public void ShowAllWindows()
        {
            EditorToolWindowManager manager = _spaceWork.ToolWindows;
            if (manager == null)
            {
                return;
            }

            Execute(() =>
            {
                manager.ShowAll();
                return true;
            });
        }

        /// <summary>
        ///     Applies a named workspace layout that rearranges every tool window into useful
        ///     game-development, coding or play-testing sidebar groups.
        /// </summary>
        public bool ApplyLayoutPreset(string preset, out string error)
        {
            error = string.Empty;
            string normalized = (preset ?? string.Empty).Trim().ToLowerInvariant();
            if (normalized == "default" || normalized == "reset")
            {
                ResetLayout();
                return true;
            }

            EditorToolWindowManager manager = _spaceWork.ToolWindows;
            if (manager == null)
            {
                error = "Editor tool window manager is unavailable.";
                return false;
            }

            EditorToolWindowId[] leftTop;
            EditorToolWindowId[] leftBottom;
            EditorToolWindowId[] rightTop;
            EditorToolWindowId[] rightBottom;
            switch (normalized)
            {
                case "game-dev":
                case "game":
                case "gamedev":
                    leftTop = new[]
                    {
                        EditorToolWindowId.Hierarchy, EditorToolWindowId.Project, EditorToolWindowId.Assets,
                        EditorToolWindowId.ScriptEditor, EditorToolWindowId.NodeGraph, EditorToolWindowId.Preview
                    };
                    leftBottom = new[]
                    {
                        EditorToolWindowId.Console, EditorToolWindowId.Changes, EditorToolWindowId.History,
                        EditorToolWindowId.Export, EditorToolWindowId.VideoPlayer
                    };
                    rightTop = new[]
                    {
                        EditorToolWindowId.Scene, EditorToolWindowId.Game, EditorToolWindowId.Inspector,
                        EditorToolWindowId.Agents, EditorToolWindowId.Extensions
                    };
                    rightBottom = new[]
                    {
                        EditorToolWindowId.Settings, EditorToolWindowId.Metrics, EditorToolWindowId.AudioPlayer,
                        EditorToolWindowId.Notifications
                    };
                    break;
                case "coding":
                case "code":
                    leftTop = new[]
                    {
                        EditorToolWindowId.Hierarchy, EditorToolWindowId.Project, EditorToolWindowId.Assets,
                        EditorToolWindowId.ScriptEditor
                    };
                    leftBottom = new[]
                    {
                        EditorToolWindowId.Console, EditorToolWindowId.Changes, EditorToolWindowId.History,
                        EditorToolWindowId.Export
                    };
                    rightTop = new[]
                    {
                        EditorToolWindowId.Inspector, EditorToolWindowId.Agents, EditorToolWindowId.Settings,
                        EditorToolWindowId.Extensions, EditorToolWindowId.NodeGraph, EditorToolWindowId.Preview,
                        EditorToolWindowId.VideoPlayer
                    };
                    rightBottom = new[]
                    {
                        EditorToolWindowId.Metrics, EditorToolWindowId.AudioPlayer, EditorToolWindowId.Scene,
                        EditorToolWindowId.Game, EditorToolWindowId.Notifications
                    };
                    break;
                case "play":
                case "testing":
                case "playtest":
                    leftTop = new[]
                    {
                        EditorToolWindowId.Hierarchy, EditorToolWindowId.Project, EditorToolWindowId.Assets
                    };
                    leftBottom = new[]
                    {
                        EditorToolWindowId.Console, EditorToolWindowId.Changes, EditorToolWindowId.History,
                        EditorToolWindowId.Export
                    };
                    rightTop = new[]
                    {
                        EditorToolWindowId.Inspector, EditorToolWindowId.Game, EditorToolWindowId.Scene,
                        EditorToolWindowId.Agents, EditorToolWindowId.Extensions
                    };
                    rightBottom = new[]
                    {
                        EditorToolWindowId.Metrics, EditorToolWindowId.Settings, EditorToolWindowId.AudioPlayer,
                        EditorToolWindowId.Preview, EditorToolWindowId.VideoPlayer,
                        EditorToolWindowId.ScriptEditor, EditorToolWindowId.NodeGraph, EditorToolWindowId.Notifications
                    };
                    break;
                default:
                    error = "Layout preset must be default, game-dev, coding or play.";
                    return false;
            }

            Execute(() =>
            {
                for (int i = 0; i < leftTop.Length; i++)
                {
                    manager.MoveToolWindowToSection(leftTop[i], EditorToolWindowSidebar.Left,
                        EditorToolWindowSection.Top);
                }

                for (int i = 0; i < leftBottom.Length; i++)
                {
                    manager.MoveToolWindowToSection(leftBottom[i], EditorToolWindowSidebar.Left,
                        EditorToolWindowSection.Bottom);
                }

                for (int i = 0; i < rightTop.Length; i++)
                {
                    manager.MoveToolWindowToSection(rightTop[i], EditorToolWindowSidebar.Right,
                        EditorToolWindowSection.Top);
                }

                for (int i = 0; i < rightBottom.Length; i++)
                {
                    manager.MoveToolWindowToSection(rightBottom[i], EditorToolWindowSidebar.Right,
                        EditorToolWindowSection.Bottom);
                }

                manager.ShowAll();
                return true;
            });
            return true;
        }

        /// <summary>Executes a registered editor menu action by identifier.</summary>
        public bool ExecuteMenuAction(string action, out string error)
        {
            error = string.Empty;
            string candidate = (action ?? string.Empty).Trim();
            if (candidate.Length == 0)
            {
                error = "Menu action is required.";
                return false;
            }

            IReadOnlyList<string> registered = TopMenuAction.GetRegisteredActions();
            bool exists = false;
            for (int i = 0; i < registered.Count; i++)
            {
                if (string.Equals(registered[i], candidate, StringComparison.Ordinal))
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                for (int i = 0; i < registered.Count; i++)
                {
                    if (string.Equals(registered[i], candidate, StringComparison.OrdinalIgnoreCase))
                    {
                        candidate = registered[i];
                        exists = true;
                        break;
                    }
                }
            }

            if (string.Equals(candidate, "Quit Alis", StringComparison.OrdinalIgnoreCase))
            {
                error = "Automation cannot quit the editor.";
                return false;
            }

            if (!exists && !candidate.StartsWith("language:", StringComparison.OrdinalIgnoreCase))
            {
                error = "Unknown menu action: " + candidate;
                return false;
            }

            Execute(() =>
            {
                TopMenuAction.SetSpaceWork(_spaceWork);
                TopMenuAction.ExecuteMenuAction(candidate);
                return true;
            });
            return true;
        }

        /// <summary>Controls play mode: play, pause, stop, step or reset.</summary>
        public bool SetPlayState(string state, out string error)
        {
            error = string.Empty;
            string normalized = (state ?? string.Empty).Trim().ToLowerInvariant();
            if (normalized != "play" && normalized != "pause" && normalized != "stop" &&
                normalized != "step" && normalized != "reset")
            {
                error = "Play state must be play, pause, stop, step or reset.";
                return false;
            }

            EditorState editor = _spaceWork.Editor;
            if (editor == null)
            {
                error = "Editor state is unavailable.";
                return false;
            }

            Execute(() =>
            {
                switch (normalized)
                {
                    case "play":
                        editor.Play();
                        _spaceWork.ToolWindows?.ShowAndFocus(EditorToolWindowId.Game);
                        break;
                    case "pause":
                        if (!editor.IsPlaying)
                        {
                            editor.Play();
                        }

                        if (!editor.IsPaused)
                        {
                            editor.TogglePause();
                        }

                        break;
                    case "stop":
                        editor.Stop();
                        break;
                    case "step":
                        editor.Step();
                        _spaceWork.ToolWindows?.ShowAndFocus(EditorToolWindowId.Game);
                        break;
                    case "reset":
                        editor.Stop();
                        editor.Play();
                        _spaceWork.ToolWindows?.ShowAndFocus(EditorToolWindowId.Game);
                        break;
                }

                return true;
            });
            return true;
        }

        /// <summary>Loads a saved scene into the editor and focuses the Scene window.</summary>
        public bool OpenScene(string name, out string error)
        {
            error = string.Empty;
            EditorState editor = _spaceWork.Editor;
            if (editor == null)
            {
                error = "Editor state is unavailable.";
                return false;
            }

            string sceneName = (name ?? string.Empty).Trim();
            if (sceneName.Length == 0)
            {
                error = "Scene name is required.";
                return false;
            }

            string projectRoot = _spaceWork.Project.Path ?? string.Empty;
            bool loaded = false;
            string status = string.Empty;
            Execute(() =>
            {
                loaded = editor.LoadScene(projectRoot, sceneName);
                status = editor.StatusMessage;
                if (loaded)
                {
                    _spaceWork.ToolWindows?.ShowAndFocus(EditorToolWindowId.Scene);
                }

                return loaded;
            });
            if (!loaded)
            {
                error = string.IsNullOrWhiteSpace(status) ? "Scene not found: " + sceneName : status;
            }

            return loaded;
        }

        /// <summary>Saves the current editor scene to the project.</summary>
        public bool SaveScene(out string error)
        {
            error = string.Empty;
            EditorState editor = _spaceWork.Editor;
            if (editor == null)
            {
                error = "Editor state is unavailable.";
                return false;
            }

            string projectRoot = _spaceWork.Project.Path ?? string.Empty;
            bool saved = false;
            string status = string.Empty;
            Execute(() =>
            {
                saved = editor.SaveScene(projectRoot);
                status = editor.StatusMessage;
                return saved;
            });
            if (!saved)
            {
                error = string.IsNullOrWhiteSpace(status) ? "Scene could not be saved." : status;
            }

            return saved;
        }

        /// <summary>Queues a fire-and-forget callback on the UI thread.</summary>
        public void Post(Action action)
        {
            if (action == null || _disposed)
            {
                return;
            }

            if (!ShouldQueueForUi())
            {
                try
                {
                    action();
                }
                catch
                {
                    // Fire-and-forget UI updates are best-effort.
                }

                return;
            }

            _queue.Enqueue(new PendingCommand
            {
                Action = () =>
                {
                    action();
                    return null;
                }
            });
        }

        /// <summary>Attempts to resolve a tool-window identifier or alias.</summary>
        public static bool TryResolveWindow(string name, out EditorToolWindowId id, out string error)
        {
            error = string.Empty;
            id = EditorToolWindowId.Console;
            string normalized = NormalizeToken(name);
            if (normalized.Length == 0)
            {
                error = "Window id is required.";
                return false;
            }

            switch (normalized)
            {
                case "solution":
                case "hierarchy":
                case "explorer":
                    id = EditorToolWindowId.Hierarchy;
                    return true;
                case "console":
                case "output":
                case "log":
                    id = EditorToolWindowId.Console;
                    return true;
                case "script":
                case "scripteditor":
                case "code":
                case "editor":
                    id = EditorToolWindowId.ScriptEditor;
                    return true;
                case "nodegraph":
                case "graph":
                case "visualscript":
                    id = EditorToolWindowId.NodeGraph;
                    return true;
                case "agents":
                case "agent":
                case "assistant":
                case "ai":
                    id = EditorToolWindowId.Agents;
                    return true;
                case "audio":
                case "audioplayer":
                    id = EditorToolWindowId.AudioPlayer;
                    return true;
                case "video":
                case "videoplayer":
                    id = EditorToolWindowId.VideoPlayer;
                    return true;
                case "metrics":
                case "runtime":
                    id = EditorToolWindowId.Metrics;
                    return true;
                case "changes":
                case "git":
                    id = EditorToolWindowId.Changes;
                    return true;
                case "history":
                case "branches":
                    id = EditorToolWindowId.History;
                    return true;
                case "export":
                case "build":
                    id = EditorToolWindowId.Export;
                    return true;
                case "notifications":
                case "notification":
                case "notify":
                case "alerts":
                    id = EditorToolWindowId.Notifications;
                    return true;
                case "extensions":
                case "plugins":
                    id = EditorToolWindowId.Extensions;
                    return true;
                case "assets":
                case "files":
                    id = EditorToolWindowId.Assets;
                    return true;
                case "project":
                case "scenes":
                    id = EditorToolWindowId.Project;
                    return true;
                case "scene":
                case "sceneview":
                    id = EditorToolWindowId.Scene;
                    return true;
                case "game":
                case "gameview":
                    id = EditorToolWindowId.Game;
                    return true;
                case "inspector":
                    id = EditorToolWindowId.Inspector;
                    return true;
                case "preview":
                    id = EditorToolWindowId.Preview;
                    return true;
                case "settings":
                case "preferences":
                    id = EditorToolWindowId.Settings;
                    return true;
            }

            string[] names = Enum.GetNames<EditorToolWindowId>();
            for (int i = 0; i < names.Length; i++)
            {
                if (string.Equals(NormalizeToken(names[i]), normalized, StringComparison.Ordinal))
                {
                    id = Enum.Parse<EditorToolWindowId>(names[i]);
                    return true;
                }
            }

            error = "Unknown window id: " + (name ?? string.Empty);
            return false;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            while (_queue.TryDequeue(out PendingCommand command))
            {
                command.TryCancel();
                command.Completion.TrySetException(new ObjectDisposedException(nameof(EditorAutomationController)));
            }
        }

        private T Execute<T>(Func<T> action)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(EditorAutomationController));
            }

            if (!ShouldQueueForUi())
            {
                return action();
            }

            PendingCommand command = new PendingCommand {Action = () => action()};
            _queue.Enqueue(command);
            Task<object> task = command.Completion.Task;
            try
            {
                if (!task.Wait(TimeSpan.FromSeconds(10)))
                {
                    command.TryCancel();
                    throw new TimeoutException("The editor did not process the agent command in time.");
                }
            }
            catch (AggregateException aggregate)
            {
                Exception inner = aggregate.GetBaseException();
                if (inner is ObjectDisposedException)
                {
                    throw inner;
                }

                throw new InvalidOperationException(inner.Message, inner);
            }

            if (task.IsCanceled)
            {
                throw new TimeoutException("The editor did not process the agent command in time.");
            }

            if (task.IsFaulted)
            {
                Exception inner = task.Exception != null ? task.Exception.GetBaseException() : null;
                if (inner is ObjectDisposedException)
                {
                    throw inner;
                }

                throw new InvalidOperationException(inner != null ? inner.Message : "Agent command failed.", inner);
            }

            object result = task.Status == TaskStatus.RanToCompletion ? task.Result : null;
            return result is T typed ? typed : default;
        }

        private static void RunCommand(PendingCommand command)
        {
            try
            {
                object result = command.Action != null ? command.Action() : null;
                command.Completion.TrySetResult(result);
            }
            catch (Exception exception)
            {
                command.Completion.TrySetException(exception);
            }
        }

        private Dictionary<string, object> BuildWindowList()
        {
            EditorToolWindowManager manager = _spaceWork.ToolWindows;
            List<object> windows = new List<object>();
            List<object> left = new List<object>();
            List<object> right = new List<object>();
            if (manager != null)
            {
                IReadOnlyList<EditorToolWindowId> leftItems = manager.GetSidebarItems(EditorToolWindowSidebar.Left);
                IReadOnlyList<EditorToolWindowId> rightItems = manager.GetSidebarItems(EditorToolWindowSidebar.Right);
                for (int i = 0; i < leftItems.Count; i++)
                {
                    left.Add(leftItems[i].ToString());
                }

                for (int i = 0; i < rightItems.Count; i++)
                {
                    right.Add(rightItems[i].ToString());
                }

                int order = 0;
                foreach (EditorToolWindowId id in Enum.GetValues<EditorToolWindowId>())
                {
                    EditorToolWindowSidebar side = manager.GetSidebar(id);
                    IReadOnlyList<EditorToolWindowId> items = manager.GetSidebarItems(side);
                    int index = IndexOf(items, id);
                    windows.Add(new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["id"] = id.ToString(),
                        ["visible"] = manager.IsVisible(id),
                        ["sidebar"] = side.ToString(),
                        ["section"] = manager.GetSidebarSection(id).ToString(),
                        ["index"] = index,
                        ["order"] = order++
                    });
                }
            }

            return new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["windows"] = windows,
                ["leftSidebar"] = left,
                ["rightSidebar"] = right
            };
        }

        private Dictionary<string, object> BuildEditorState()
        {
            EditorState editor = _spaceWork.Editor;
            SceneObject selected = editor?.GetSelectedObject();
            Dictionary<string, object> result = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["projectName"] = _spaceWork.Project.Name ?? string.Empty,
                ["projectPath"] = _spaceWork.Project.Path ?? string.Empty,
                ["sceneName"] = editor?.Scene.Name ?? string.Empty,
                ["objectCount"] = editor?.Scene.Objects.Count ?? 0,
                ["jointCount"] = editor?.Scene.Joints.Count ?? 0,
                ["animationClipCount"] = editor?.Scene.AnimationClips.Count ?? 0,
                ["audioClipCount"] = editor?.Scene.AudioClips.Count ?? 0,
                ["selectedObjectId"] = editor?.SelectedObjectId ?? 0,
                ["selectedObjectName"] = selected?.Name ?? string.Empty,
                ["selectedCount"] = editor?.SelectedCount ?? 0,
                ["isPlaying"] = editor != null && editor.IsPlaying,
                ["isPaused"] = editor != null && editor.IsPaused,
                ["runtimeTime"] = editor?.RuntimeTime ?? 0f,
                ["statusMessage"] = editor?.StatusMessage ?? string.Empty
            };
            return result;
        }

        private static int IndexOf(IReadOnlyList<EditorToolWindowId> items, EditorToolWindowId id)
        {
            if (items == null)
            {
                return -1;
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == id)
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool TryResolveSide(string side, out EditorToolWindowSidebar result, out string error)
        {
            error = string.Empty;
            result = EditorToolWindowSidebar.Left;
            string normalized = NormalizeToken(side);
            if (normalized == "left")
            {
                result = EditorToolWindowSidebar.Left;
                return true;
            }

            if (normalized == "right")
            {
                result = EditorToolWindowSidebar.Right;
                return true;
            }

            error = "Sidebar must be 'left' or 'right'.";
            return false;
        }

        private static bool TryResolveSection(string section, out EditorToolWindowSection result, out string error)
        {
            error = string.Empty;
            result = EditorToolWindowSection.Top;
            string normalized = NormalizeToken(section);
            if (normalized == "top")
            {
                result = EditorToolWindowSection.Top;
                return true;
            }

            if (normalized == "bottom")
            {
                result = EditorToolWindowSection.Bottom;
                return true;
            }

            error = "Section must be 'top' or 'bottom'.";
            return false;
        }

        private static string NormalizeToken(string value)
        {
            string text = (value ?? string.Empty).Trim().ToLowerInvariant();
            System.Text.StringBuilder builder = new System.Text.StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
                {
                    builder.Append(c);
                }
            }

            return builder.ToString();
        }
    }
}
#endif
