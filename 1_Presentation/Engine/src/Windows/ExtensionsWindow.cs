using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Extensions;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Plugin/extension manager window. Lists every optional repository extension and lets each
    ///     project enable or disable the extensions included in its exports and builds.
    /// </summary>
    public class ExtensionsWindow : IWindow, IDisposable
    {
        /// <summary>Window title.</summary>
        public static string WindowName => $"{FontAwesome5.PuzzlePiece} {Loc.T("Extensions")}###ExtensionsWindow";

        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _filterBuffer = new UiTextBuffer(128);
        /// <summary>
        /// The create default
        /// </summary>
        private ProjectExtensionSettings _settings = ProjectExtensionSettings.CreateDefault();
        /// <summary>
        /// The loaded root
        /// </summary>
        private string _loadedRoot = "\0";
        /// <summary>
        /// The empty
        /// </summary>
        private string _feedback = string.Empty;
        /// <summary>
        /// The feedback is error
        /// </summary>
        private bool _feedbackIsError;
        /// <summary>
        /// The disposed
        /// </summary>
        private bool _disposed;

        /// <summary>Initializes the extension manager for a host space work.</summary>
        public ExtensionsWindow(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>Gets the owning space work.</summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>Gets the active project extension settings.</summary>
        public ProjectExtensionSettings Settings => _settings;

        /// <summary>Gets the last status or error feedback.</summary>
        public string Feedback => _feedback;

        /// <summary>Gets whether the last operation failed.</summary>
        public bool HasError => _feedbackIsError;

        /// <summary>Gets the number of enabled extensions for the active project.</summary>
        public int EnabledCount => _settings.EnabledIds.Count;

        /// <summary>Ensures the active project selection is loaded and returns the enabled count.</summary>
        public int GetEnabledCount()
        {
            EnsureProject();
            return _settings.EnabledIds.Count;
        }

        /// <summary>Gets the active project root.</summary>
        public string ProjectRoot => SpaceWork?.Project.Path ?? string.Empty;

        /// <inheritdoc />
        public void Initialize()
        {
        }

        /// <inheritdoc />
        public void Start()
        {
        }

        /// <summary>Reloads the extension selection from the active project.</summary>
        public void Reload()
        {
            string root = ProjectRoot;
            _settings = ProjectExtensionStore.Load(root);
            _loadedRoot = root;
        }

        /// <summary>Returns whether an extension is enabled for the active project.</summary>
        public bool IsEnabled(string extensionId) => _settings.IsEnabled(extensionId);

        /// <summary>Enables or disables an extension and persists the project selection.</summary>
        public bool SetEnabled(string extensionId, bool enabled)
        {
            EnsureProject();
            EngineExtensionDefinition definition = EngineExtensionCatalog.Find(extensionId);
            if (definition == null)
            {
                SetFeedback("Unknown extension: " + extensionId, true);
                return false;
            }

            if (definition.Required && !enabled)
            {
                SetFeedback(definition.DisplayName + " is required by the engine.", true);
                return false;
            }

            _settings.SetEnabled(definition.Id, enabled);
            return SaveSelection("Saved extension selection.");
        }

        /// <summary>Enables every known extension in the active project.</summary>
        public bool EnableAll()
        {
            EnsureProject();
            _settings.EnableAll();
            return SaveSelection("Enabled all extensions.");
        }

        /// <summary>Restores the default extension selection in the active project.</summary>
        public bool ResetToDefaults()
        {
            EnsureProject();
            _settings.ResetToDefaults();
            return SaveSelection("Extension selection reset to defaults.");
        }

        /// <summary>Disables every optional extension, keeping mandatory modules only.</summary>
        public bool DisableOptional()
        {
            EnsureProject();
            _settings.DisableOptional();
            return SaveSelection("Disabled all optional extensions.");
        }

        /// <inheritdoc />
        public void Render()
        {
            bool open = ImGui.Begin(WindowName, ImGuiWindowFlags.NoCollapse);
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.Extensions);
            if (!open)
            {
                ImGui.End();
                return;
            }

            EnsureProject();
            RenderHeader();
            ImGui.Separator();
            RenderList();
            ImGui.End();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _filterBuffer.Dispose();
        }

        /// <summary>
        /// Ensures the project
        /// </summary>
        private void EnsureProject()
        {
            string root = ProjectRoot;
            if (!string.Equals(root, _loadedRoot, StringComparison.Ordinal))
            {
                Reload();
            }
        }

        /// <summary>
        /// Renders the header
        /// </summary>
        private void RenderHeader()
        {
            ImGui.TextUnformatted(Loc.T("Extensions"));
            ImGui.SameLine();
            ImGui.TextDisabled(Loc.F("Enabled {0} of {1} extensions for this project.",
                _settings.EnabledIds.Count, EngineExtensionCatalog.All.Count));

            if (ImGui.SmallButton(FontAwesome5.CheckCircle + " " + Loc.T("Enable all") + "##extensionsEnableAll"))
            {
                EnableAll();
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.Undo + " " + Loc.T("Reset defaults") + "##extensionsResetDefaults"))
            {
                ResetToDefaults();
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(FontAwesome5.Times + " " + Loc.T("Disable optional") + "##extensionsDisableOptional"))
            {
                DisableOptional();
            }

            ImGui.TextWrapped(Loc.T("Project extension selection controls which optional extension assemblies are included in Export / Build. Disabled extensions are left out of the compiled output."));
            ImGui.TextDisabled(Loc.F("Project: {0}", ProjectRoot));
            ImGui.TextDisabled(Loc.F("Settings: {0}", ProjectExtensionStore.GetSettingsPath(ProjectRoot)));

            ImGui.SetNextItemWidth(260f);
            _filterBuffer.InputText("##ExtensionFilter", 128);
            if (!string.IsNullOrEmpty(_filterBuffer.Text))
            {
                ImGui.SameLine();
                ImGui.TextDisabled(Loc.T("Filter extensions"));
            }

            if (!string.IsNullOrEmpty(_feedback))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, _feedbackIsError ? EditorTheme.Error : EditorTheme.Success);
                ImGui.TextWrapped(_feedback);
                ImGui.PopStyleColor();
            }
        }

        /// <summary>
        /// Renders the list
        /// </summary>
        private void RenderList()
        {
            float height = MathF.Max(120f, ImGui.GetContentRegionAvail().Y);
            if (ImGui.BeginChild("##ExtensionsList", new Vector2F(0f, height), true))
            {
                string filter = _filterBuffer.Text.Trim();
                EngineExtensionCategory[] categories = Enum.GetValues<EngineExtensionCategory>();
                for (int c = 0; c < categories.Length; c++)
                {
                    EngineExtensionCategory category = (EngineExtensionCategory) categories.GetValue(c);
                    if (!HasCategoryMatch(category, filter))
                    {
                        continue;
                    }

                    ImGui.Spacing();
                    ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextSecondary);
                    ImGui.TextUnformatted(category.ToString().ToUpperInvariant());
                    ImGui.PopStyleColor();
                    ImGui.Separator();

                    IReadOnlyList<EngineExtensionDefinition> all = EngineExtensionCatalog.All;
                    for (int i = 0; i < all.Count; i++)
                    {
                        EngineExtensionDefinition definition = all[i];
                        if (definition.Category != category || !Matches(definition, filter))
                        {
                            continue;
                        }

                        RenderExtension(definition);
                    }
                }
            }

            ImGui.EndChild();
        }

        /// <summary>
        /// Renders the extension using the specified definition
        /// </summary>
        /// <param name="definition">The definition</param>
        private void RenderExtension(EngineExtensionDefinition definition)
        {
            ImGui.PushId(definition.Id);
            bool enabled = _settings.IsEnabled(definition.Id) || definition.Required;
            ImGui.BeginDisabled(definition.Required);
            bool changed = ImGui.Checkbox("##extensionEnabled", ref enabled);
            ImGui.EndDisabled();
            if (changed && !definition.Required)
            {
                SetEnabled(definition.Id, enabled);
            }

            ImGui.SameLine();
            ImGui.TextUnformatted(definition.DisplayName);
            ImGui.SameLine();
            ImGui.TextDisabled("(" + definition.Id + ")");
            if (definition.Required)
            {
                ImGui.SameLine();
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.Warning);
                ImGui.TextUnformatted(Loc.T("Required"));
                ImGui.PopStyleColor();
            }
            else if (definition.CompiledInCurrentBuild)
            {
                ImGui.SameLine();
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
                ImGui.TextUnformatted(Loc.T("Compiled in engine build"));
                ImGui.PopStyleColor();
            }
            else
            {
                ImGui.SameLine();
                ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextMuted);
                ImGui.TextUnformatted(Loc.T("Not compiled in engine build"));
                ImGui.PopStyleColor();
            }

            ImGui.Indent();
            ImGui.PushStyleColor(ImGuiCol.Text, EditorTheme.TextSecondary);
            ImGui.TextWrapped(definition.Description);
            ImGui.PopStyleColor();
            ImGui.TextDisabled(definition.AssemblyName + "  |  " + definition.ProjectPath);
            ImGui.Unindent();
            ImGui.Separator();
            ImGui.PopId();
        }

        /// <summary>
        /// Saves the selection using the specified success message
        /// </summary>
        /// <param name="successMessage">The success message</param>
        /// <returns>The bool</returns>
        private bool SaveSelection(string successMessage)
        {
            if (ProjectExtensionStore.Save(ProjectRoot, _settings, out string error))
            {
                SetFeedback(successMessage, false);
                SpaceWork?.Editor?.SetStatus(successMessage);
                SpaceWork?.RefreshExtensionStates(true);
                return true;
            }

            _settings = ProjectExtensionStore.Load(ProjectRoot);
            SetFeedback(error, true);
            return false;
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
        }

        /// <summary>
        /// Hases the category match using the specified category
        /// </summary>
        /// <param name="category">The category</param>
        /// <param name="filter">The filter</param>
        /// <returns>The bool</returns>
        private static bool HasCategoryMatch(EngineExtensionCategory category, string filter)
        {
            IReadOnlyList<EngineExtensionDefinition> all = EngineExtensionCatalog.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Category == category && Matches(all[i], filter))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Matcheses the definition
        /// </summary>
        /// <param name="definition">The definition</param>
        /// <param name="filter">The filter</param>
        /// <returns>The bool</returns>
        private static bool Matches(EngineExtensionDefinition definition, string filter)
        {
            if (string.IsNullOrEmpty(filter))
            {
                return true;
            }

            return definition.DisplayName.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   definition.Id.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   definition.Description.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   definition.AssemblyName.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   definition.Category.ToString().IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
