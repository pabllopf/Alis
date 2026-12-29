using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Full in-engine C# script editor tool window. Lists project scripts, opens multiple
    ///     documents, edits them with syntax highlighting and normal keyboard shortcuts, and saves
    ///     changes back to the project without external tools.
    /// </summary>
    public class ScriptEditorWindow : IWindow, IDisposable
    {
        /// <summary>Window title.</summary>
        public static string WindowName => $"{FontAwesome5.FileCode} Script Editor###ScriptEditorWindow";

        /// <summary>
        /// The script editor document entry
        /// </summary>
        private readonly List<ScriptEditorDocumentEntry> _documents = new List<ScriptEditorDocumentEntry>();
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _scripts = new List<string>();
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _filterBuffer = new UiTextBuffer(128);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _newScriptNameBuffer = new UiTextBuffer(128);
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _findBuffer = new UiTextBuffer(128);
        /// <summary>
        /// The code editor view
        /// </summary>
        private readonly CodeEditorView _editorView = new CodeEditorView();
        /// <summary>
        /// The loaded project root
        /// </summary>
        private string _loadedProjectRoot = "\0";
        /// <summary>
        /// The last list refresh frame
        /// </summary>
        private int _lastListRefreshFrame = -1000;
        /// <summary>
        /// The current
        /// </summary>
        private ScriptEditorDocumentEntry _current;
        /// <summary>
        /// The empty
        /// </summary>
        private string _feedback = string.Empty;
        /// <summary>
        /// The feedback is error
        /// </summary>
        private bool _feedbackIsError;
        /// <summary>
        /// The open new script popup
        /// </summary>
        private bool _openNewScriptPopup;
        /// <summary>
        /// The open close popup
        /// </summary>
        private bool _openClosePopup;
        /// <summary>
        /// The empty
        /// </summary>
        private string _pendingClosePath = string.Empty;
        /// <summary>
        /// The show find bar
        /// </summary>
        private bool _showFindBar;
        /// <summary>
        /// The match case
        /// </summary>
        private bool _matchCase;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>Initializes the script editor for a host space work.</summary>
        public ScriptEditorWindow(SpaceWork spaceWork)
        {
            SpaceWork = spaceWork;
            _newScriptNameBuffer.Write("NewScript");
        }

        /// <summary>Gets the owning space work.</summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>Gets the active document or null.</summary>
        public CodeEditorDocument CurrentDocument => _current?.Document;

        /// <summary>Gets the number of open documents.</summary>
        public int OpenDocumentCount => _documents.Count;

        /// <summary>Gets the last status or error message.</summary>
        public string Feedback => _feedback;

        /// <summary>Refreshes the project script list after external edits (for example MCP agent edits).</summary>
        public void RefreshFromDisk()
        {
            RefreshScripts();
            if (ImGui.GetCurrentContext() != IntPtr.Zero)
            {
                _lastListRefreshFrame = ImGui.GetFrameCount();
            }
        }

        /// <summary>Gets the reusable editor view.</summary>
        public CodeEditorView EditorView => _editorView;

        /// <summary>Initializes this instance.</summary>
        public void Initialize()
        {
        }

        /// <summary>Starts this instance.</summary>
        public void Start()
        {
        }

        /// <summary>Requests creating a new script through the dialog.</summary>
        public void RequestNewScript()
        {
            _openNewScriptPopup = true;
            _newScriptNameBuffer.Write("NewScript");
            SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.ScriptEditor);
        }

        /// <summary>Opens or focuses a script by project-relative path.</summary>
        public bool OpenScript(string path)
        {
            return OpenScript(path, 0);
        }

        /// <summary>
        ///     Opens or focuses a script and optionally moves the caret to a one-based line number.
        /// </summary>
        public bool OpenScript(string path, int lineNumber)
        {
            string projectRoot = SpaceWork?.Project.Path ?? string.Empty;
            if (!ScriptStorage.TryResolveScriptPath(projectRoot, path, out string relativePath))
            {
                SetFeedback("Invalid script path: " + path, true);
                return false;
            }

            ScriptEditorDocumentEntry existing = FindOpenDocument(relativePath);
            if (existing != null)
            {
                _current = existing;
                GoToLine(existing, lineNumber);
                _editorView.Focus();
                return true;
            }

            if (!ScriptStorage.LoadScript(projectRoot, relativePath, out string content, out string error))
            {
                SetFeedback(error, true);
                return false;
            }

            CodeEditorDocument document = CodeEditorDocument.Create(relativePath, relativePath, content);
            ScriptEditorDocumentEntry entry = new ScriptEditorDocumentEntry(document);
            _documents.Add(entry);
            _current = entry;
            _feedback = "Opened script: " + relativePath;
            _feedbackIsError = false;
            GoToLine(entry, lineNumber);
            _editorView.Focus();
            SpaceWork?.Editor?.SetStatus(_feedback);
            return true;
        }

        /// <summary>Opens a script selected from another editor window such as Assets.</summary>
        public bool OpenFromAssetPath(string assetPath)
        {
            return OpenFromAssetPath(assetPath, 0);
        }

        /// <summary>
        ///     Opens a script from another window and optionally jumps to a one-based line.
        /// </summary>
        public bool OpenFromAssetPath(string assetPath, int lineNumber)
        {
            string projectRoot = SpaceWork?.Project.Path ?? string.Empty;
            if (!ScriptStorage.TryResolveScriptPath(projectRoot, assetPath, out string relativePath))
            {
                SetFeedback("Script is outside the project: " + assetPath, true);
                return false;
            }

            SpaceWork?.ToolWindows?.ShowAndFocus(EditorToolWindowId.ScriptEditor);
            return OpenScript(relativePath, lineNumber);
        }

        /// <summary>Moves the code editor caret to a one-based source line when valid.</summary>
        private void GoToLine(ScriptEditorDocumentEntry entry, int lineNumber)
        {
            if (entry?.Document == null || lineNumber <= 0)
            {
                return;
            }

            int lineIndex = Math.Clamp(lineNumber - 1, 0, Math.Max(0, entry.Document.LineCount - 1));
            int index = entry.Document.GetLineStart(lineIndex);
            if (ImGui.GetCurrentContext() != IntPtr.Zero)
            {
                _editorView.GoToPosition(entry.Document, index);
            }
            else
            {
                entry.Document.MoveCursor(index);
            }
        }

        /// <summary>Creates a new script in Assets/Scripts and opens it.</summary>
        public bool CreateNewScript(string desiredName)
        {
            string projectRoot = SpaceWork?.Project.Path ?? string.Empty;
            string fileName = ScriptStorage.SanitizeScriptFileName(desiredName);
            string content = ScriptStorage.CreateDefaultScriptContent(ScriptStorage.GetClassName(fileName));
            if (!ScriptStorage.CreateScript(projectRoot, fileName, content, out string relativePath, out string error))
            {
                SetFeedback(error, true);
                return false;
            }

            RefreshScripts();
            _feedback = "Created script: " + relativePath;
            _feedbackIsError = false;
            SpaceWork?.Editor?.SetStatus(_feedback);
            return OpenScript(relativePath);
        }

        /// <summary>Saves the active document.</summary>
        public bool SaveCurrent()
        {
            return _current != null && SaveDocument(_current);
        }

        /// <summary>Saves every modified document and returns the number saved.</summary>
        public int SaveAll()
        {
            int saved = 0;
            for (int i = 0; i < _documents.Count; i++)
            {
                if (_documents[i].Document.IsDirty && SaveDocument(_documents[i]))
                {
                    saved++;
                }
            }

            if (saved > 0)
            {
                SetFeedback("Saved " + saved + " script(s).", false);
            }

            return saved;
        }

        /// <summary>Reloads the active document from storage when it has no unsaved changes.</summary>
        public bool ReloadCurrent()
        {
            if (_current == null)
            {
                return false;
            }

            if (_current.Document.IsDirty)
            {
                SetFeedback("Save or discard changes before reloading this script.", true);
                return false;
            }

            string projectRoot = SpaceWork?.Project.Path ?? string.Empty;
            if (!ScriptStorage.LoadScript(projectRoot, _current.Document.RelativePath, out string content, out string error))
            {
                SetFeedback(error, true);
                return false;
            }

            _current.Document.Load(_current.Document.RelativePath, _current.Document.RelativePath, content);
            SetFeedback("Reloaded script: " + _current.Document.RelativePath, false);
            return true;
        }

        /// <summary>Renders the script editor window.</summary>
        public void Render()
        {
            bool open = ImGui.Begin(WindowName, ImGuiWindowFlags.NoCollapse);
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.ScriptEditor);
            if (open)
            {
                EnsureScriptsLoaded();
                RenderToolbar();
                ImGui.Separator();
                RenderBody();
                RenderNewScriptPopup();
                RenderCloseConfirmPopup();
            }

            ImGui.End();
        }

        /// <summary>Releases text buffers used by dialogs and search.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _filterBuffer.Dispose();
            _newScriptNameBuffer.Dispose();
            _findBuffer.Dispose();
        }

        /// <summary>
        /// Renders the toolbar
        /// </summary>
        private void RenderToolbar()
        {
            if (ImGui.Button(FontAwesome5.FileCode + " New Script"))
            {
                RequestNewScript();
            }

            ImGui.SameLine();
            ImGui.BeginDisabled(_current == null);
            if (ImGui.Button(FontAwesome5.Save + " Save"))
            {
                SaveCurrent();
            }

            ImGui.SameLine();
            if (ImGui.Button("Save All"))
            {
                SaveAll();
            }

            ImGui.SameLine();
            if (ImGui.Button("Reload"))
            {
                ReloadCurrent();
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            ImGui.BeginDisabled(_current == null);
            if (ImGui.Button("Undo"))
            {
                _current.Document.Undo();
            }

            ImGui.SameLine();
            if (ImGui.Button("Redo"))
            {
                _current.Document.Redo();
            }

            ImGui.SameLine();
            if (ImGui.Button("Find"))
            {
                _showFindBar = !_showFindBar;
                if (_showFindBar)
                {
                    _editorView.IsFocused = false;
                    _findBuffer.Write(string.Empty);
                }
                else
                {
                    _editorView.Focus();
                }
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.Button(FontAwesome5.Sync + " Scripts"))
            {
                RefreshScripts();
                SetFeedback("Script list refreshed.", false);
            }

            if (!string.IsNullOrEmpty(_feedback))
            {
                ImGui.SameLine();
                Vector4F color = _feedbackIsError ? EditorTheme.Error : EditorTheme.TextMuted;
                ImGui.TextColored(color, _feedback);
            }
        }

        /// <summary>
        /// Renders the body
        /// </summary>
        private void RenderBody()
        {
            Vector2F available = ImGui.GetContentRegionAvail();
            float listWidth = Math.Clamp(available.X * 0.24f, 190f, 300f);
            float bodyHeight = MathF.Max(160f, available.Y);
            if (ImGui.BeginChild("##ScriptListPanel", new Vector2F(listWidth, bodyHeight), true))
            {
                RenderScriptList();
            }

            ImGui.EndChild();
            ImGui.SameLine();
            if (ImGui.BeginChild("##ScriptWorkspace", new Vector2F(0f, bodyHeight), false))
            {
                RenderWorkspace();
            }

            ImGui.EndChild();
        }

        /// <summary>
        /// Renders the script list
        /// </summary>
        private void RenderScriptList()
        {
            ImGui.TextDisabled("PROJECT SCRIPTS");
            _filterBuffer.InputText("##ScriptFilter", 128);
            ImGui.Separator();
            string filter = _filterBuffer.Text.Trim();
            if (_scripts.Count == 0)
            {
                ImGui.TextWrapped("No C# scripts found in this project. Create a new script to start coding.");
            }
            else
            {
                for (int i = 0; i < _scripts.Count; i++)
                {
                    string script = _scripts[i];
                    if (filter.Length > 0 && script.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    bool selected = _current != null &&
                                    string.Equals(_current.Document.RelativePath, script, StringComparison.OrdinalIgnoreCase);
                    if (ImGui.Selectable(script, selected))
                    {
                        OpenScript(script);
                    }
                }
            }

            if (ImGui.Button("New C# Script"))
            {
                RequestNewScript();
            }

            ImGui.Spacing();
            ImGui.TextDisabled("C# source files");
        }

        /// <summary>
        /// Renders the workspace
        /// </summary>
        private void RenderWorkspace()
        {
            if (_documents.Count == 0)
            {
                ImGui.TextDisabled("No open scripts");
                ImGui.Separator();
                ImGui.TextWrapped("Select a script from the project list or create a new C# script to start coding.");
                ImGui.Spacing();
                if (ImGui.Button("New Script"))
                {
                    RequestNewScript();
                }

                return;
            }

            RenderTabs();
            ImGui.Separator();
            if (_showFindBar)
            {
                RenderFindBar();
            }

            float editorHeight = MathF.Max(120f, ImGui.GetContentRegionAvail().Y - 24f);
            bool changed = _editorView.Draw(_current.Document, new Vector2F(ImGui.GetContentRegionAvail().X, editorHeight));
            if (_editorView.SaveRequested)
            {
                SaveCurrent();
            }

            if (_editorView.FindRequested)
            {
                _showFindBar = true;
                _findBuffer.Write(string.Empty);
            }

            if (changed)
            {
                _feedback = string.Empty;
                _feedbackIsError = false;
            }

            RenderStatusBar();
        }

        /// <summary>
        /// Renders the tabs
        /// </summary>
        private void RenderTabs()
        {
            for (int i = 0; i < _documents.Count; i++)
            {
                ScriptEditorDocumentEntry entry = _documents[i];
                CodeEditorDocument document = entry.Document;
                ImGui.PushId(i);
                string label = document.DisplayName + (document.IsDirty ? "*" : string.Empty);
                if (ImGui.Selectable(label, ReferenceEquals(entry, _current), ImGuiSelectableFlags.None,
                        new Vector2F(MathF.Max(74f, 14f + (label.Length * 8f)), 0f)))
                {
                    _current = entry;
                    _editorView.Focus();
                }

                ImGui.SameLine();
                if (ImGui.SmallButton("x"))
                {
                    RequestClose(entry);
                }

                ImGui.PopId();
                if (i < _documents.Count - 1)
                {
                    ImGui.SameLine();
                }
            }
        }

        /// <summary>
        /// Renders the find bar
        /// </summary>
        private void RenderFindBar()
        {
            ImGui.TextUnformatted("Find");
            ImGui.SameLine();
            bool enter = _findBuffer.InputText("##ScriptFind", 128, ImGuiInputTextFlags.EnterReturnsTrue);
            ImGui.SameLine();
            ImGui.Checkbox("Match case", ref _matchCase);
            ImGui.SameLine();
            if (ImGui.Button("Next") || enter)
            {
                SearchNext(true);
            }

            ImGui.SameLine();
            if (ImGui.Button("Previous"))
            {
                SearchNext(false);
            }

            ImGui.SameLine();
            if (ImGui.Button("Close Find"))
            {
                _showFindBar = false;
                _editorView.Focus();
            }

            if (_current != null && !string.IsNullOrEmpty(_findBuffer.Text))
            {
                int count = _current.Document.CountMatches(_findBuffer.Text, _matchCase);
                ImGui.SameLine();
                ImGui.TextDisabled(count + " match(es)");
            }
        }

        /// <summary>
        /// Renders the status bar
        /// </summary>
        private void RenderStatusBar()
        {
            if (_current == null)
            {
                return;
            }

            CodeEditorDocument document = _current.Document;
            string status = "Ln " + document.CursorLine + ", Col " + document.CursorColumn +
                            "  |  Spaces: 4  |  UTF-8  |  C#  |  " + document.RelativePath +
                            "  |  " + (document.IsDirty ? "Modified" : "Saved");
            ImGui.TextDisabled(status);
        }

        /// <summary>
        /// Searches the next using the specified forward
        /// </summary>
        /// <param name="forward">The forward</param>
        private void SearchNext(bool forward)
        {
            if (_current == null || string.IsNullOrEmpty(_findBuffer.Text))
            {
                return;
            }

            if (!_current.Document.FindNext(_findBuffer.Text, forward, _matchCase, out _, out _))
            {
                SetFeedback("No matches found for '" + _findBuffer.Text + "'.", false);
            }
            else
            {
                _editorView.Focus();
            }
        }

        /// <summary>
        /// Saves the document using the specified entry
        /// </summary>
        /// <param name="entry">The entry</param>
        /// <returns>The bool</returns>
        private bool SaveDocument(ScriptEditorDocumentEntry entry)
        {
            string projectRoot = SpaceWork?.Project.Path ?? string.Empty;
            if (!ScriptStorage.SaveScript(projectRoot, entry.Document.RelativePath, entry.Document.Text, out string error))
            {
                SetFeedback(error, true);
                return false;
            }

            entry.Document.MarkSaved();
            SetFeedback("Saved script: " + entry.Document.RelativePath, false);
            SpaceWork?.Editor?.SetStatus(_feedback);
            return true;
        }

        /// <summary>
        /// Requests the close using the specified entry
        /// </summary>
        /// <param name="entry">The entry</param>
        private void RequestClose(ScriptEditorDocumentEntry entry)
        {
            if (entry == null)
            {
                return;
            }

            if (entry.Document.IsDirty)
            {
                _pendingClosePath = entry.Document.RelativePath;
                _openClosePopup = true;
                return;
            }

            CloseDocument(entry);
        }

        /// <summary>
        /// Closes the document using the specified entry
        /// </summary>
        /// <param name="entry">The entry</param>
        private void CloseDocument(ScriptEditorDocumentEntry entry)
        {
            int index = _documents.IndexOf(entry);
            if (index < 0)
            {
                return;
            }

            _documents.RemoveAt(index);
            if (ReferenceEquals(_current, entry))
            {
                _current = _documents.Count > 0 ? _documents[Math.Min(index, _documents.Count - 1)] : null;
            }

            if (_current != null)
            {
                _editorView.Focus();
            }
        }

        /// <summary>
        /// Renders the new script popup
        /// </summary>
        private void RenderNewScriptPopup()
        {
            if (_openNewScriptPopup)
            {
                _openNewScriptPopup = false;
                ImGui.OpenPopup("New Script##ScriptEditorNewPopup");
            }

            if (!ImGui.BeginPopupModal("New Script##ScriptEditorNewPopup"))
            {
                return;
            }

            ImGui.TextUnformatted("Script name");
            ImGui.SetNextItemWidth(280f);
            bool enter = _newScriptNameBuffer.InputText("##ScriptEditorNewName", 128, ImGuiInputTextFlags.EnterReturnsTrue);
            ImGui.TextDisabled("Saved as Assets/Scripts/<name>.cs");
            ImGui.Spacing();
            bool create = ImGui.Button("Create") || enter;
            ImGui.SameLine();
            if (ImGui.Button("Cancel"))
            {
                ImGui.CloseCurrentPopup();
            }

            if (create)
            {
                string name = _newScriptNameBuffer.Text;
                if (CreateNewScript(name))
                {
                    ImGui.CloseCurrentPopup();
                }
            }

            ImGui.EndPopup();
        }

        /// <summary>
        /// Renders the close confirm popup
        /// </summary>
        private void RenderCloseConfirmPopup()
        {
            if (_openClosePopup)
            {
                _openClosePopup = false;
                ImGui.OpenPopup("Unsaved Script##ScriptEditorClosePopup");
            }

            if (!ImGui.BeginPopupModal("Unsaved Script##ScriptEditorClosePopup"))
            {
                return;
            }

            ImGui.TextWrapped("The script '" + _pendingClosePath + "' has unsaved changes.");
            ScriptEditorDocumentEntry entry = FindOpenDocument(_pendingClosePath);
            if (ImGui.Button("Save and Close"))
            {
                if (entry != null && SaveDocument(entry))
                {
                    CloseDocument(entry);
                    ImGui.CloseCurrentPopup();
                }
            }

            ImGui.SameLine();
            if (ImGui.Button("Discard"))
            {
                if (entry != null)
                {
                    CloseDocument(entry);
                }

                ImGui.CloseCurrentPopup();
            }

            ImGui.SameLine();
            if (ImGui.Button("Cancel"))
            {
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }

        /// <summary>
        /// Ensures the scripts loaded
        /// </summary>
        private void EnsureScriptsLoaded()
        {
            string projectRoot = SpaceWork?.Project.Path ?? string.Empty;
            int frame = ImGui.GetFrameCount();
            if (!string.Equals(_loadedProjectRoot, projectRoot, StringComparison.Ordinal) ||
                frame - _lastListRefreshFrame > 120)
            {
                RefreshScripts();
                _lastListRefreshFrame = frame;
            }
        }

        /// <summary>
        /// Refreshes the scripts
        /// </summary>
        private void RefreshScripts()
        {
            string projectRoot = SpaceWork?.Project.Path ?? string.Empty;
            _loadedProjectRoot = projectRoot;
            _scripts.Clear();
            List<string> loaded = ScriptStorage.ListScripts(projectRoot);
            _scripts.AddRange(loaded);
        }

        /// <summary>
        /// Finds the open document using the specified relative path
        /// </summary>
        /// <param name="relativePath">The relative path</param>
        /// <returns>The script editor document entry</returns>
        private ScriptEditorDocumentEntry FindOpenDocument(string relativePath)
        {
            for (int i = 0; i < _documents.Count; i++)
            {
                if (string.Equals(_documents[i].Document.RelativePath, relativePath, StringComparison.OrdinalIgnoreCase))
                {
                    return _documents[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Sets the feedback using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        /// <param name="isError">The is error</param>
        private void SetFeedback(string message, bool isError)
        {
            _feedback = message ?? string.Empty;
            _feedbackIsError = isError;
            if (isError && !string.IsNullOrEmpty(_feedback))
            {
                SpaceWork?.Notifications?.Add(NotificationSeverity.Error, _feedback, "Scripts",
                    NotificationTarget.ScriptEditor);
            }
        }

        /// <summary>
        /// The script editor document entry class
        /// </summary>
        private sealed class ScriptEditorDocumentEntry
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="ScriptEditorDocumentEntry"/> class
            /// </summary>
            /// <param name="document">The document</param>
            public ScriptEditorDocumentEntry(CodeEditorDocument document)
            {
                Document = document;
            }

            /// <summary>
            /// Gets the value of the document
            /// </summary>
            public CodeEditorDocument Document { get; }
        }
    }
}
