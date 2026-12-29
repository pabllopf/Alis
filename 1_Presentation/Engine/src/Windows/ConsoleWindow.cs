// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:ConsoleWindow.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Logging;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Backends;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

using Alis.Core.Aspect.Data.Localization;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     The console / run output window with search, severity filters, copy, auto-scroll and editor commands.
    /// </summary>
    public class ConsoleWindow : IWindow, IDisposable, IAsyncDisposable
    {
        /// <summary>
        ///     The terminal
        /// </summary>
        public static string NameWindow => $"{FontAwesome5.Terminal} {Loc.T("Console")}###ConsoleWindow";

        /// <summary>
        ///     The command ptr kept for backwards compatibility with older callers.
        /// </summary>
        internal readonly IntPtr commandPtr;

        /// <summary>
        ///     The no collapse
        /// </summary>
        internal readonly ImGuiWindowFlags flags = ImGuiWindowFlags.NoCollapse;

        /// <summary>
        ///     The string writer
        /// </summary>
        internal readonly StringWriter stringWriter = new StringWriter();

        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _searchBuffer = new UiTextBuffer(128);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _commandBuffer = new UiTextBuffer(256);
        /// <summary>
        /// The auto scroll
        /// </summary>
        private bool _autoScroll = true;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;
        /// <summary>
        /// The last output length
        /// </summary>
        private int _lastOutputLength;
        /// <summary>
        /// The metrics
        /// </summary>
        private ConsoleMetrics _metrics;

        /// <summary>
        ///     Initializes a new instance of the <see cref="ConsoleWindow" /> class
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        public ConsoleWindow(SpaceWork spaceWork)
        {
            SpaceWork = spaceWork;
            commandPtr = Marshal.AllocHGlobal(256);
            Console.SetOut(stringWriter);
        }

        /// <summary>
        ///     Gets or sets the active severity filter.
        /// </summary>
        public ConsoleFilter Filter { get; set; } = ConsoleFilter.All;

        /// <summary>
        ///     Gets the line counters for the full console output.
        /// </summary>
        public ConsoleMetrics Metrics
        {
            get
            {
                RefreshMetrics();
                return _metrics;
            }
        }

        /// <summary>
        ///     Gets the value of the space work
        /// </summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>
        ///     Disposes this instance
        /// </summary>
        /// <returns>The value task</returns>
        public ValueTask DisposeAsync()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
            return ValueTask.CompletedTask;
        }

        /// <summary>
        ///     Disposes this instance
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        ///     Disposes the specified disposing
        /// </summary>
        /// <param name="disposing">The disposing</param>
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (disposing)
            {
                stringWriter?.Dispose();
                _searchBuffer.Dispose();
                _commandBuffer.Dispose();
                if (commandPtr != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(commandPtr);
                }
            }
        }

        /// <summary>
        ///     Initializes this instance
        /// </summary>
        public void Initialize()
        {
        }

        /// <summary>
        ///     Starts this instance
        /// </summary>
        public void Start()
        {
        }

        /// <summary>
        ///     Sets the active console filter.
        /// </summary>
        public void SetFilter(ConsoleFilter filter)
        {
            Filter = filter;
        }

        /// <summary>
        ///     Clears the current console buffer.
        /// </summary>
        public void ClearOutput()
        {
            stringWriter.GetStringBuilder().Clear();
            _lastOutputLength = 0;
            _metrics = new ConsoleMetrics(0, 0, 0, 0);
        }

        /// <summary>
        ///     Refreshes and returns the line counters for the current output.
        /// </summary>
        public ConsoleMetrics RefreshMetrics()
        {
            string output = stringWriter.ToString();
            string[] lines = output.Split(new[] {Environment.NewLine}, StringSplitOptions.None);
            int errors = 0;
            int warnings = 0;
            int info = 0;
            int total = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.Length == 0)
                {
                    continue;
                }

                total++;
                if (IsErrorLine(line))
                {
                    errors++;
                }
                else if (IsWarningLine(line))
                {
                    warnings++;
                }
                else if (IsInfoLine(line))
                {
                    info++;
                }
            }

            _metrics = new ConsoleMetrics(total, errors, warnings, info);
            return _metrics;
        }

        /// <summary>
        ///     Executes an editor console command, writing the result to the output buffer.
        /// </summary>
        public void ExecuteCommand(string commandLine)
        {
            string command = (commandLine ?? string.Empty).Trim();
            if (command.Length == 0)
            {
                return;
            }

            string[] parts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string verb = parts[0].ToLowerInvariant();
            EditorState editor = SpaceWork?.Editor;
            string projectPath = SpaceWork != null ? SpaceWork.Project.Path : string.Empty;

            switch (verb)
            {
                case "help":
                    WriteInfo(Loc.T(EngineBuildInfo.IsDebugBuild
                        ? "Commands: help, clear, play, pause, stop, step, save, load, sample, new, scene, modules, aspect, spawn <shape>, select <id>, delete, duplicate, copy, paste, frame, reset layout, graphics [id], nodes, node new|delete|add <kind>|remove <id>|link <from> <to>|link <from> <fromPin> <to> <toPin>|info"
                        : "Commands: help, clear, play, pause, stop, step, save, load, new, scene, modules, aspect, spawn <shape>, select <id>, delete, duplicate, copy, paste, frame, reset layout, graphics [id], nodes, node new|delete|add <kind>|remove <id>|link <from> <to>|link <from> <fromPin> <to> <toPin>|info"));
                    break;
                case "clear":
                    ClearOutput();
                    break;
                case "modules":
                case "module":
                    if (editor == null || editor.Runtime == null)
                    {
                        WriteWarning(Loc.T("Start Play mode to inspect the active runtime modules."));
                    }
                    else
                    {
                        WriteInfo(Loc.F("Runtime modules: {0}", editor.RuntimeModuleSummary));
                    }

                    break;
                case "aspect":
                case "aspects":
                    if (SpaceWork?.Aspect == null)
                    {
                        WriteWarning(Loc.T("Aspect runtime is not available."));
                    }
                    else
                    {
                        WriteInfo(Loc.F("Aspect runtime: {0}", SpaceWork.Aspect.Describe()));
                    }

                    break;
                case "play":
                    if (SpaceWork != null)
                    {
                        SpaceWork.PlayAndFocusGame();
                    }
                    else
                    {
                        editor?.Play();
                    }

                    WriteInfo(Loc.T("Play mode started."));
                    break;
                case "pause":
                    editor?.TogglePause();
                    WriteInfo(editor != null && editor.IsPaused ? Loc.T("Play mode paused.") : Loc.T("Play mode resumed."));
                    break;
                case "stop":
                    editor?.Stop();
                    WriteInfo(Loc.T("Play mode stopped."));
                    break;
                case "step":
                    editor?.Step();
                    WriteInfo(Loc.T("Simulation stepped one frame."));
                    break;
                case "save":
                    if (editor != null)
                    {
                        WriteInfo(editor.SaveScene(projectPath) ? Loc.F("Scene saved: {0}", editor.StatusMessage) : Loc.F("Save failed: {0}", editor.StatusMessage));
                    }
                    else
                    {
                        WriteWarning(Loc.T("No editor state available."));
                    }

                    break;
                case "load":
                    if (editor != null)
                    {
                        WriteInfo(editor.LoadScene(projectPath) ? Loc.T("Scene loaded.") : Loc.F("Load failed: {0}", editor.StatusMessage));
                    }
                    else
                    {
                        WriteWarning(Loc.T("No editor state available."));
                    }

                    break;
                case "sample":
                    if (EngineBuildInfo.IsDebugBuild)
                    {
                        editor?.LoadSampleScene();
                        WriteInfo(Loc.T("Sample scene loaded."));
                    }
                    else
                    {
                        WriteWarning(Loc.T("Sample scenes are only available in Debug builds."));
                    }

                    break;
                case "new":
                    editor?.NewScene();
                    WriteInfo(Loc.T("New scene created."));
                    break;
                case "scene":
                    if (editor != null)
                    {
                        WriteInfo(Loc.F("Scene '{0}': objects={1}, joints={2}, animClips={3}, audioClips={4}, mode={5}", editor.Scene.Name, editor.Scene.Objects.Count, editor.Scene.Joints.Count, editor.Scene.AnimationClips.Count, editor.Scene.AudioClips.Count, editor.IsPlaying ? (editor.IsPaused ? Loc.T("Paused") : Loc.T("Playing")) : Loc.T("Edit")));
                    }
                    else
                    {
                        WriteWarning(Loc.T("No editor state available."));
                    }

                    break;
                case "spawn":
                    if (editor == null)
                    {
                        WriteWarning(Loc.T("No editor state available."));
                        break;
                    }

                    string shapeName = parts.Length > 1 ? parts[1] : "rectangle";
                    SceneObject created = editor.CreateObject(ParseShape(shapeName));
                    WriteInfo(created != null ? Loc.F("Created {0} (#{1}).", created.Name, created.Id) : Loc.F("Unknown shape '{0}'.", shapeName));
                    break;
                case "select":
                    if (editor != null && parts.Length > 1 && int.TryParse(parts[1], out int objectId))
                    {
                        editor.SelectObject(objectId);
                        WriteInfo(editor.GetSelectedObject() != null ? Loc.F("Selected #{0}.", objectId) : Loc.F("Object #{0} not found.", objectId));
                    }
                    else
                    {
                        WriteWarning(Loc.T("Usage: select <id>"));
                    }

                    break;
                case "delete":
                    if (editor != null && editor.DeleteSelected())
                    {
                        WriteInfo(Loc.T("Deleted selected object."));
                    }
                    else
                    {
                        WriteWarning(Loc.T("No selected object to delete."));
                    }

                    break;
                case "duplicate":
                    if (editor != null && editor.DuplicateSelected() != null)
                    {
                        WriteInfo(Loc.T("Duplicated selected object."));
                    }
                    else
                    {
                        WriteWarning(Loc.T("No selected object to duplicate."));
                    }

                    break;
                case "copy":
                    if (editor != null && editor.CopySelected())
                    {
                        WriteInfo(Loc.T("Copied selected object."));
                    }
                    else
                    {
                        WriteWarning(Loc.T("No selected object to copy."));
                    }

                    break;
                case "paste":
                    if (editor != null && editor.Paste() != null)
                    {
                        WriteInfo(Loc.T("Pasted clipboard object."));
                    }
                    else
                    {
                        WriteWarning(Loc.T("Clipboard is empty."));
                    }

                    break;
                case "frame":
                    if (editor != null)
                    {
                        if (editor.GetSelectedObject() != null)
                        {
                            editor.FrameSelected();
                        }
                        else
                        {
                            editor.FrameScene();
                        }

                        WriteInfo(Loc.T("View framed."));
                    }

                    break;
                case "reset":
                    if (parts.Length > 1 && parts[1].Equals("layout", StringComparison.OrdinalIgnoreCase))
                    {
                        SpaceWork?.ToolWindows?.RequestResetLayout();
                        WriteInfo(Loc.T("Tool window layout reset requested."));
                    }
                    else
                    {
                        WriteWarning(Loc.T("Usage: reset layout"));
                    }

                    break;
                case "nodes":
                    SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.NodeGraph);
                    if (editor == null)
                    {
                        WriteWarning(Loc.T("No editor state available."));
                    }
                    else
                    {
                        SceneObject selectedObject = editor.GetSelectedObject();
                        if (selectedObject == null)
                        {
                            WriteInfo(Loc.T("Node Graph window opened. Select an object to edit its node script."));
                        }
                        else if (selectedObject.NodeGraph == null)
                        {
                            WriteInfo(Loc.F("Node Graph window opened for {0} (no script yet; use 'node new').", selectedObject.Name));
                        }
                        else
                        {
                            SceneNodeGraph selectedGraph = selectedObject.NodeGraph;
                            WriteInfo(Loc.F("Node Graph window opened for {0}: nodes={1}, links={2}, enabled={3}.", selectedObject.Name, selectedGraph.Nodes.Count, selectedGraph.Links.Count, selectedGraph.Enabled));
                        }
                    }

                    break;
                case "node":
                    if (editor == null)
                    {
                        WriteWarning(Loc.T("No editor state available."));
                        break;
                    }

                    ExecuteNodeCommand(editor, parts);
                    break;
                default:
                    WriteWarning(Loc.F("Unknown command '{0}'. Type 'help' for available commands.", verb));
                    break;
            }
        }

        /// <summary>
        ///     Renders this instance
        /// </summary>
        public void Render()
        {
            bool open = ImGui.Begin(NameWindow, flags);
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.Console);
            if (open)
            {
                RenderConsoleToolbar();
                RenderConsoleOutput();
                RenderCommandBar();
            }

            ImGui.End();
        }

        /// <summary>
        ///     Renders the console toolbar
        /// </summary>
        internal void RenderConsoleToolbar()
        {
            RenderFilterAndActionButtons();
            ImGui.Separator();
        }

        /// <summary>
        ///     Renders the search, filter, copy and auto-scroll actions.
        /// </summary>
        internal void RenderFilterAndActionButtons()
        {
            if (EditorUi.ToolbarButton(FontAwesome5.TrashAlt, Loc.T("Clear console output")))
            {
                ClearOutput();
            }

            ImGui.SameLine();
            float searchWidth = MathF.Max(90f, ImGui.GetContentRegionAvail().X - 230f);
            ImGui.SetNextItemWidth(searchWidth);
            _searchBuffer.InputText("##ConsoleSearch", 128);
            if (!string.IsNullOrEmpty(_searchBuffer.Text))
            {
                ImGui.SameLine();
                if (ImGui.SmallButton("x##ConsoleSearchClear"))
                {
                    _searchBuffer.Write(string.Empty);
                }
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.List, Loc.T("Show all lines"), Filter == ConsoleFilter.All))
            {
                Filter = ConsoleFilter.All;
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.TimesCircle, Loc.T("Show errors"), Filter == ConsoleFilter.Errors))
            {
                Filter = ConsoleFilter.Errors;
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.ExclamationTriangle, Loc.T("Show warnings"), Filter == ConsoleFilter.Warnings))
            {
                Filter = ConsoleFilter.Warnings;
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.InfoCircle, Loc.T("Show info / log lines"), Filter == ConsoleFilter.Info))
            {
                Filter = ConsoleFilter.Info;
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Copy, Loc.T("Copy visible output")))
            {
                CopyVisibleOutput();
            }

            ImGui.SameLine();
            if (EditorUi.ToolbarButton(FontAwesome5.Sync, _autoScroll ? Loc.T("Auto-scroll: on") : Loc.T("Auto-scroll: off"), _autoScroll))
            {
                _autoScroll = !_autoScroll;
            }
        }

        /// <summary>
        ///     Renders the filtered console output with auto-scroll.
        /// </summary>
        internal void RenderConsoleOutput()
        {
            float commandHeight = 32f;
            float outputHeight = MathF.Max(48f, ImGui.GetContentRegionAvail().Y - commandHeight);
            ImGui.BeginChild("ScrollingRegion", new Vector2F(0f, outputHeight), false, ImGuiWindowFlags.HorizontalScrollbar);

            string consoleOutput = stringWriter.ToString();
            RefreshMetrics();
            string[] consoleLines = consoleOutput.Split(new[] {Environment.NewLine}, StringSplitOptions.None);
            bool hasVisibleLine = false;
            for (int i = 0; i < consoleLines.Length; i++)
            {
                string line = consoleLines[i];
                if (!ShouldShowLine(line))
                {
                    continue;
                }

                RenderConsoleLine(line);
                hasVisibleLine = true;
            }

            if (!hasVisibleLine)
            {
                ImGui.TextDisabled(consoleOutput.Length == 0
                    ? Loc.T("Console output is empty. Logs and diagnostics appear here.")
                    : Loc.T("No console lines match the current search and filter."));
            }

            if (_autoScroll && consoleOutput.Length != _lastOutputLength)
            {
                ImGui.SetScrollHereY(1f);
                _lastOutputLength = consoleOutput.Length;
            }

            ImGui.EndChild();
        }

        /// <summary>
        /// Renders the command bar
        /// </summary>
        private void RenderCommandBar()
        {
            ImGui.Separator();
            ImGui.TextColored(EditorTheme.Info, ">");
            ImGui.SameLine();
            ImGui.SetNextItemWidth(-1f);
            if (_commandBuffer.InputText("##ConsoleCommand", 256, ImGuiInputTextFlags.EnterReturnsTrue))
            {
                string command = _commandBuffer.Text;
                _commandBuffer.Write(string.Empty);
                ExecuteCommand(command);
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(Loc.T("Type 'help' and press Enter to list editor commands."));
                ImGui.EndTooltip();
            }
        }

        /// <summary>
        /// Copies the visible output
        /// </summary>
        private void CopyVisibleOutput()
        {
            string consoleOutput = stringWriter.ToString();
            string[] lines = consoleOutput.Split(new[] {Environment.NewLine}, StringSplitOptions.None);
            StringWriter copy = new StringWriter();
            for (int i = 0; i < lines.Length; i++)
            {
                if (ShouldShowLine(lines[i]))
                {
                    copy.WriteLine(lines[i]);
                }
            }

            try
            {
                ImGui.SetClipboardText(copy.ToString());
            }
            catch
            {
                // Clipboard may be unavailable in headless sessions.
            }
        }

        /// <summary>
        /// Shoulds the show line using the specified line
        /// </summary>
        /// <param name="line">The line</param>
        /// <returns>The bool</returns>
        private bool ShouldShowLine(string line)
        {
            if (line == null)
            {
                return false;
            }

            string search = _searchBuffer.Text.Trim();
            if (search.Length > 0 && line.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            switch (Filter)
            {
                case ConsoleFilter.Errors:
                    return IsErrorLine(line);
                case ConsoleFilter.Warnings:
                    return IsWarningLine(line);
                case ConsoleFilter.Info:
                    return IsInfoLine(line) && !IsErrorLine(line) && !IsWarningLine(line);
                default:
                    return true;
            }
        }

        /// <summary>
        ///     Renders the console line
        /// </summary>
        /// <param name="line">The line</param>
        private static void RenderConsoleLine(string line)
        {
            if (line.Length == 0)
            {
                ImGui.Spacing();
                return;
            }

            ImGui.PushId(line.GetHashCode());

            PushLineColor(line);

            if (ImGui.Selectable(line, false, ImGuiSelectableFlags.AllowDoubleClick) && ImGui.IsMouseDoubleClicked(0))
            {
                Logger.Info($"Double-clicked on: {line}");
            }

            ImGui.PopStyleColor();
            ImGui.PopId();
        }

        /// <summary>
        ///     Pushes the line color based on content
        /// </summary>
        /// <param name="line">The line</param>
        private static void PushLineColor(string line)
        {
            if (line.Contains("Trace:"))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
                return;
            }

            if (line.Contains("Info:"))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Success);
                return;
            }

            if (line.Contains("Log:") || line.Contains("Message:"))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextPrimary);
                return;
            }

            if (line.Contains("Warning:", StringComparison.OrdinalIgnoreCase))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Warning);
                return;
            }

            if (line.Contains("Error:", StringComparison.OrdinalIgnoreCase) || line.Contains("Exception:", StringComparison.OrdinalIgnoreCase))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Error);
                return;
            }

            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextSecondary);
        }

        /// <summary>
        /// Ises the error line using the specified line
        /// </summary>
        /// <param name="line">The line</param>
        /// <returns>The bool</returns>
        private static bool IsErrorLine(string line) =>
            line.Contains("Error:", StringComparison.OrdinalIgnoreCase) ||
            line.Contains("Exception:", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Ises the warning line using the specified line
        /// </summary>
        /// <param name="line">The line</param>
        /// <returns>The bool</returns>
        private static bool IsWarningLine(string line) =>
            line.Contains("Warning:", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Ises the info line using the specified line
        /// </summary>
        /// <param name="line">The line</param>
        /// <returns>The bool</returns>
        private static bool IsInfoLine(string line) =>
            line.Contains("Info:", StringComparison.OrdinalIgnoreCase) ||
            line.Contains("Log:", StringComparison.OrdinalIgnoreCase) ||
            line.Contains("Message:", StringComparison.OrdinalIgnoreCase) ||
            line.Contains("Trace:", StringComparison.OrdinalIgnoreCase);

        /// <summary>Appends an informational or warning line to the console output buffer.</summary>
        public void WriteLine(string message, bool warning = false)
        {
            if (warning)
            {
                WriteWarning(message ?? string.Empty);
            }
            else
            {
                WriteInfo(message ?? string.Empty);
            }
        }

        /// <summary>
        /// Writes the info using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        private void WriteInfo(string message) => Console.WriteLine("Info: " + message);

        /// <summary>
        /// Writes the warning using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        private void WriteWarning(string message) => Console.WriteLine("Warning: " + message);

        /// <summary>
        /// Executes the node command using the specified editor
        /// </summary>
        /// <param name="editor">The editor</param>
        /// <param name="parts">The parts</param>
        private void ExecuteNodeCommand(EditorState editor, string[] parts)
        {
            if (parts.Length < 2)
            {
                WriteWarning("Usage: node new|delete|add <kind>|remove <id>|link <from> <to>|link <from> <fromPin> <to> <toPin>|info");
                return;
            }

            SceneObject owner = editor.GetSelectedObject();
            if (owner == null)
            {
                WriteWarning(Loc.T("Select an object first (use 'select <id>')."));
                return;
            }

            string action = parts[1].ToLowerInvariant();
            switch (action)
            {
                case "new":
                    if (editor.IsPlaying)
                    {
                        WriteWarning(Loc.T("Stop play mode to edit node graphs."));
                    }
                    else if (owner.NodeGraph != null)
                    {
                        WriteInfo($"{owner.Name} already has a node graph with {owner.NodeGraph.Nodes.Count} nodes.");
                    }
                    else
                    {
                        SceneNodeGraph created = editor.EnsureNodeGraph(owner);
                        WriteInfo(created != null ? $"Created node graph for {owner.Name} ({created.Nodes.Count} nodes)." : "Could not create node graph.");
                    }

                    break;
                case "delete":
                    WriteInfo(editor.DeleteNodeGraph(owner) ? Loc.F("Deleted node graph from {0}.", owner.Name) : Loc.T("No node graph to delete or play mode is active."));
                    break;
                case "add":
                    if (owner.NodeGraph == null)
                    {
                        WriteWarning(Loc.T("No node graph. Run 'node new' first."));
                        break;
                    }

                    if (parts.Length < 3 || !TryParseNodeKind(parts[2], out SceneNodeKind kind))
                    {
                        WriteWarning("Usage: node add start|tick|input|trigger|action|branch|delay|log");
                        break;
                    }

                    SceneGraphNode added = editor.AddGraphNode(owner, kind);
                    WriteInfo(added != null ? $"Added node #{added.Id} ({added.Kind}) to {owner.Name}." : "Could not add node (play mode active).");
                    break;
                case "remove":
                    if (parts.Length < 3 || !int.TryParse(parts[2], out int removeNodeId))
                    {
                        WriteWarning("Usage: node remove <nodeId>");
                        break;
                    }

                    WriteInfo(editor.RemoveGraphNode(owner, removeNodeId) ? $"Removed node #{removeNodeId}." : $"Node #{removeNodeId} not found or play mode active.");
                    break;
                case "link":
                    if (owner.NodeGraph == null)
                    {
                        WriteWarning(Loc.T("No node graph. Run 'node new' first."));
                        break;
                    }

                    if ((parts.Length != 4 && parts.Length < 6) ||
                        !int.TryParse(parts[2], out int fromNodeId) ||
                        !int.TryParse(parts[3], out int arg3))
                    {
                        WriteWarning("Usage: node link <fromNodeId> <toNodeId> or node link <fromNodeId> <fromPin> <toNodeId> <toPin>");
                        break;
                    }

                    int fromPin = 0;
                    int toNodeId;
                    int toPin = 0;
                    if (parts.Length == 4)
                    {
                        toNodeId = arg3;
                    }
                    else if (!int.TryParse(parts[4], out toNodeId) || !int.TryParse(parts[5], out toPin))
                    {
                        WriteWarning("Usage: node link <fromNodeId> <fromPin> <toNodeId> <toPin>");
                        break;
                    }
                    else
                    {
                        fromPin = arg3;
                    }

                    SceneGraphLink link = editor.ConnectGraphNodes(owner, fromNodeId, fromPin, toNodeId, toPin, out string error);
                    if (link != null)
                    {
                        WriteInfo($"Connected node #{fromNodeId}:{fromPin} -> node #{toNodeId}:{toPin} (link #{link.Id}).");
                    }
                    else
                    {
                        WriteWarning(Loc.F("Connection rejected: {0}", error));
                    }

                    break;
                case "info":
                    if (owner.NodeGraph == null)
                    {
                        WriteInfo($"{owner.Name} has no node graph.");
                        break;
                    }

                    SceneNodeGraph graph = owner.NodeGraph;
                    WriteInfo($"Graph '{graph.Name}' on {owner.Name}: nodes={graph.Nodes.Count}, links={graph.Links.Count}, enabled={graph.Enabled}, nextNodeId={graph.NextNodeId}, nextLinkId={graph.NextLinkId}");
                    for (int i = 0; i < graph.Nodes.Count; i++)
                    {
                        SceneGraphNode node = graph.Nodes[i];
                        if (node != null)
                        {
                            WriteInfo($"  node #{node.Id} {node.Kind} '{node.GetDisplayTitle()}' pos=({node.Position.X:0.#},{node.Position.Y:0.#}) enabled={node.Enabled}");
                        }
                    }

                    for (int i = 0; i < graph.Links.Count; i++)
                    {
                        SceneGraphLink item = graph.Links[i];
                        if (item != null)
                        {
                            WriteInfo($"  link #{item.Id} node #{item.FromNodeId}:{item.FromPin} -> node #{item.ToNodeId}:{item.ToPin}");
                        }
                    }

                    break;
                default:
                    WriteWarning("Usage: node new|delete|add <kind>|remove <id>|link <from> <to>|link <from> <fromPin> <to> <toPin>|info");
                    break;
            }
        }

        /// <summary>
        /// Tries the parse node kind using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="kind">The kind</param>
        /// <returns>The bool</returns>
        private static bool TryParseNodeKind(string text, out SceneNodeKind kind)
        {
            switch ((text ?? string.Empty).ToLowerInvariant())
            {
                case "start":
                case "eventstart":
                    kind = SceneNodeKind.EventStart;
                    return true;
                case "tick":
                case "eventtick":
                    kind = SceneNodeKind.EventTick;
                    return true;
                case "input":
                case "eventinput":
                    kind = SceneNodeKind.EventInput;
                    return true;
                case "trigger":
                case "eventtrigger":
                    kind = SceneNodeKind.EventTrigger;
                    return true;
                case "action":
                    kind = SceneNodeKind.Action;
                    return true;
                case "branch":
                case "if":
                    kind = SceneNodeKind.Branch;
                    return true;
                case "delay":
                case "wait":
                    kind = SceneNodeKind.Delay;
                    return true;
                case "log":
                case "print":
                    kind = SceneNodeKind.Log;
                    return true;
                default:
                    kind = SceneNodeKind.Action;
                    return false;
            }
        }

        /// <summary>
        /// Parses the shape using the specified shape name
        /// </summary>
        /// <param name="shapeName">The shape name</param>
        /// <returns>The scene shape kind</returns>
        private static SceneShapeKind ParseShape(string shapeName)
        {
            switch ((shapeName ?? string.Empty).ToLowerInvariant())
            {
                case "circle":
                    return SceneShapeKind.Circle;
                case "triangle":
                    return SceneShapeKind.Triangle;
                case "capsule":
                    return SceneShapeKind.Capsule;
                case "line":
                    return SceneShapeKind.Line;
                case "polygon":
                    return SceneShapeKind.Polygon;
                case "text":
                    return SceneShapeKind.Text;
                case "empty":
                    return SceneShapeKind.Empty;
                default:
                    return SceneShapeKind.Rectangle;
            }
        }
    }
}
