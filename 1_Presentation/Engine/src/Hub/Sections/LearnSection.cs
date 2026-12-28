// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:LearnSection.cs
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
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Hub.Entities;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Hub.Sections
{
    /// <summary>
    ///     The learn section: searchable tutorials, documentation, videos and tips backed by the
    ///     curated local Hub content catalog with safe external URL launching.
    /// </summary>
    /// <seealso cref="ASection" />
    public class LearnSection : ASection
    {
        /// <summary>
        ///     The show documentation
        /// </summary>
        private bool showDocumentation;

        /// <summary>
        ///     The show tips
        /// </summary>
        private bool showTips;

        /// <summary>
        ///     The show tutorials
        /// </summary>
        private bool showTutorials = true;

        /// <summary>
        ///     The show videos
        /// </summary>
        private bool showVideos;

        /// <summary>
        ///     Documentation search field buffer.
        /// </summary>
        private readonly UiTextBuffer _documentationSearchBuffer = new UiTextBuffer(100);

        /// <summary>
        /// The create learning resources
        /// </summary>
        private readonly List<HubContentResource> _resources = HubContentCatalog.CreateLearningResources();
        /// <summary>
        /// The empty
        /// </summary>
        private string _categoryFilter = string.Empty;
        /// <summary>
        /// The selected resource
        /// </summary>
        private HubContentResource _selectedResource;
        /// <summary>
        /// The empty
        /// </summary>
        private string _feedback = string.Empty;
        /// <summary>
        /// The feedback is error
        /// </summary>
        private bool _feedbackIsError;

        /// <summary>
        ///     Initializes a new instance of the <see cref="LearnSection" /> class
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        public LearnSection(SpaceWork spaceWork) : base(spaceWork)
        {
        }

        /// <summary>Gets the curated learning resources displayed by the section.</summary>
        internal IReadOnlyList<HubContentResource> Resources => _resources;

        /// <summary>Gets the selected learning resource, if any.</summary>
        internal HubContentResource SelectedResource => _selectedResource;

        /// <summary>Gets the last operation feedback message.</summary>
        internal string Feedback => _feedback;

        /// <summary>Gets whether the last feedback message is an error.</summary>
        internal bool FeedbackIsError => _feedbackIsError;

        /// <summary>
        ///     Ons the init
        /// </summary>
        public override void OnInit()
        {
        }

        /// <summary>
        ///     Ons the start
        /// </summary>
        public override void OnStart()
        {
        }

        /// <summary>
        ///     Ons the update
        /// </summary>
        public override void OnUpdate()
        {
        }

        /// <summary>
        ///     Ons the render
        /// </summary>
        public override void OnRender(float scale)
        {
            ImGui.Text(Loc.T("Learn and Explore"));
            ImGui.TextDisabled(Loc.F("{0} curated guides, references and tips", _resources.Count));
            ImGui.Separator();

            if (TabButton("📚 " + Loc.T("Tutorials"), showTutorials))
            {
                SelectTab(showTutorials: true);
            }

            ImGui.SameLine();
            if (TabButton("📖 " + Loc.T("Documentation"), showDocumentation))
            {
                SelectTab(showDocumentation: true);
            }

            ImGui.SameLine();
            if (TabButton("🎥 " + Loc.T("Videos"), showVideos))
            {
                SelectTab(showVideos: true);
            }

            ImGui.SameLine();
            if (TabButton("💡 " + Loc.T("Tips"), showTips))
            {
                SelectTab(showTips: true);
            }

            ImGui.Separator();

            if (showTutorials)
            {
                DisplayTutorials();
            }
            else if (showDocumentation)
            {
                DisplayDocumentation();
            }
            else if (showVideos)
            {
                DisplayVideos();
            }
            else if (showTips)
            {
                DisplayTips();
            }
            else
            {
                SelectTab(showTutorials: true);
            }
        }

        /// <summary>
        /// Tabs the button using the specified label
        /// </summary>
        /// <param name="label">The label</param>
        /// <param name="selected">The selected</param>
        /// <returns>The clicked</returns>
        private static bool TabButton(string label, bool selected)
        {
            if (selected)
            {
                ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Selection);
            }

            bool clicked = ImGui.Button(label);
            if (selected)
            {
                ImGui.PopStyleColor();
            }

            return clicked;
        }

        /// <summary>
        /// Selects the tab using the specified show tutorials
        /// </summary>
        /// <param name="showTutorials">The show tutorials</param>
        /// <param name="showDocumentation">The show documentation</param>
        /// <param name="showVideos">The show videos</param>
        /// <param name="showTips">The show tips</param>
        private void SelectTab(bool showTutorials = false, bool showDocumentation = false, bool showVideos = false,
            bool showTips = false)
        {
            this.showTutorials = showTutorials;
            this.showDocumentation = showDocumentation;
            this.showVideos = showVideos;
            this.showTips = showTips;
            _categoryFilter = string.Empty;
            _selectedResource = null;
        }

        /// <summary>
        ///     Ons the destroy
        /// </summary>
        public override void OnDestroy()
        {
            _documentationSearchBuffer.Dispose();
        }

        /// <summary>
        ///     Displays the tutorials
        /// </summary>
        internal void DisplayTutorials()
        {
            DisplayResources(HubContentKind.Tutorial, Loc.T("Step-by-Step Tutorials"));
        }

        /// <summary>
        ///     Displays the documentation
        /// </summary>
        private void DisplayDocumentation()
        {
            DisplayResources(HubContentKind.Documentation, Loc.T("Documentation"));
        }

        /// <summary>
        ///     Displays the videos
        /// </summary>
        internal void DisplayVideos()
        {
            DisplayResources(HubContentKind.Video, Loc.T("Learning Videos"));
        }

        /// <summary>
        ///     Displays the tips
        /// </summary>
        private void DisplayTips()
        {
            DisplayResources(HubContentKind.Tip, Loc.T("Quick Tips"));
        }

        /// <summary>
        /// Displays the resources using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="heading">The heading</param>
        private void DisplayResources(HubContentKind kind, string heading)
        {
            ImGui.Text(heading);
            ImGui.SameLine();
            List<HubContentResource> allOfKind = HubContentCatalog.Search(_resources, string.Empty, kind);
            ImGui.TextDisabled(Loc.F("{0} resource(s)", allOfKind.Count));
            ImGui.Separator();

            float searchWidth = Math.Max(160f, ImGui.GetContentRegionAvail().X - 280f);
            ImGui.SetNextItemWidth(searchWidth);
            _documentationSearchBuffer.InputText(Loc.T("Search") + "##LearnSearch", 100);
            string searchQuery = _documentationSearchBuffer.Text ?? string.Empty;

            ImGui.SameLine();
            List<string> categories = HubContentCatalog.GetCategories(allOfKind);
            if (!string.IsNullOrEmpty(_categoryFilter) && !categories.Contains(_categoryFilter))
            {
                _categoryFilter = string.Empty;
            }

            ImGui.SetNextItemWidth(200f);
            string categoryLabel = string.IsNullOrEmpty(_categoryFilter)
                ? Loc.T("All Categories")
                : _categoryFilter;
            if (ImGui.BeginCombo("##LearnCategoryFilter", categoryLabel))
            {
                if (ImGui.Selectable(Loc.T("All Categories") + "##category-all", string.IsNullOrEmpty(_categoryFilter)))
                {
                    _categoryFilter = string.Empty;
                }

                for (int i = 0; i < categories.Count; i++)
                {
                    string category = categories[i];
                    if (ImGui.Selectable(category + "##category-" + i,
                            string.Equals(_categoryFilter, category, StringComparison.OrdinalIgnoreCase)))
                    {
                        _categoryFilter = category;
                    }
                }

                ImGui.EndCombo();
            }

            List<HubContentResource> filtered = HubContentCatalog.Search(allOfKind, searchQuery, kind);
            if (!string.IsNullOrEmpty(_categoryFilter))
            {
                for (int i = filtered.Count - 1; i >= 0; i--)
                {
                    if (!string.Equals(filtered[i].Category, _categoryFilter, StringComparison.OrdinalIgnoreCase))
                    {
                        filtered.RemoveAt(i);
                    }
                }
            }

            if (!string.IsNullOrEmpty(searchQuery) || !string.IsNullOrEmpty(_categoryFilter))
            {
                ImGui.TextDisabled(Loc.F("Showing {0} of {1} resource(s)", filtered.Count, allOfKind.Count));
            }

            if (filtered.Count == 0)
            {
                ImGui.Spacing();
                ImGui.TextDisabled(Loc.T("No learning resources match the current filters."));
            }
            else
            {
                ImGui.Spacing();
                RenderResourceTable(filtered);
            }

            if (_selectedResource != null && _selectedResource.Kind == kind)
            {
                RenderPreview(_selectedResource);
            }

            RenderFeedback();
        }

        /// <summary>
        /// Renders the resource table using the specified resources
        /// </summary>
        /// <param name="resources">The resources</param>
        private void RenderResourceTable(List<HubContentResource> resources)
        {
            string tableId = "LearnResourcesTable##" + resources.Count + "##" + _documentationSearchBuffer.Text;
            if (!ImGui.BeginTable(tableId, 4,
                    ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.Resizable))
            {
                return;
            }

            ImGui.TableSetupColumn(Loc.T("Title") + "##learnTitle", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn(Loc.T("Category") + "##learnCategory", ImGuiTableColumnFlags.WidthFixed, 130);
            ImGui.TableSetupColumn(Loc.T("Duration") + "##learnDuration", ImGuiTableColumnFlags.WidthFixed, 80);
            ImGui.TableSetupColumn(Loc.T("Actions") + "##learnActions", ImGuiTableColumnFlags.WidthFixed, 170);
            ImGui.TableHeadersRow();

            for (int i = 0; i < resources.Count; i++)
            {
                HubContentResource resource = resources[i];
                ImGui.TableNextRow();

                ImGui.TableSetColumnIndex(0);
                bool selected = _selectedResource != null &&
                                string.Equals(_selectedResource.Id, resource.Id, StringComparison.OrdinalIgnoreCase);
                if (ImGui.Selectable(resource.Title + "##learnSelect-" + resource.Id, selected,
                        ImGuiSelectableFlags.SpanAllColumns))
                {
                    _selectedResource = resource;
                }

                if (ImGui.IsItemHovered())
                {
                    ImGui.SetTooltip(resource.Description);
                }

                ImGui.TableSetColumnIndex(1);
                ImGui.TextColored(EditorTheme.TextSecondary, resource.Category);

                ImGui.TableSetColumnIndex(2);
                string duration = resource.DurationMinutes > 0
                    ? Loc.F("{0} min", resource.DurationMinutes)
                    : "—";
                ImGui.TextColored(EditorTheme.TextSecondary, duration);

                ImGui.TableSetColumnIndex(3);
                if (ImGui.Button(Loc.T("Open") + "##learnOpen-" + resource.Id))
                {
                    _selectedResource = resource;
                    OpenResource(resource);
                }

                ImGui.SameLine();
                if (ImGui.Button(Loc.T("Details") + "##learnDetails-" + resource.Id))
                {
                    _selectedResource = resource;
                }
            }

            ImGui.EndTable();
        }

        /// <summary>
        /// Renders the preview using the specified resource
        /// </summary>
        /// <param name="resource">The resource</param>
        private void RenderPreview(HubContentResource resource)
        {
            ImGui.Spacing();
            ImGui.Separator();
            ImGui.TextUnformatted(resource.Title);
            ImGui.TextDisabled(resource.Category + (resource.DurationMinutes > 0
                ? "  ·  " + Loc.F("{0} min", resource.DurationMinutes)
                : string.Empty));
            ImGui.TextWrapped(resource.Description);
            if (resource.Tags.Count > 0)
            {
                string tags = string.Empty;
                for (int i = 0; i < resource.Tags.Count; i++)
                {
                    if (i > 0)
                    {
                        tags += ", ";
                    }

                    tags += resource.Tags[i];
                }

                ImGui.TextDisabled("#" + tags.Replace(", ", "  #"));
            }

            if (ImGui.Button(Loc.T("Open Resource") + "##learnPreviewOpen"))
            {
                OpenResource(resource);
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Close") + "##learnPreviewClose"))
            {
                _selectedResource = null;
            }
        }

        /// <summary>Opens a curated resource with a safe URL check and structured feedback.</summary>
        internal bool OpenResource(HubContentResource resource)
        {
            if (resource == null)
            {
                _feedback = Loc.T("No learning resource selected.");
                _feedbackIsError = true;
                return false;
            }

            if (!HubShellLauncher.TryOpenUrl(resource.Url, out string error))
            {
                _feedback = error;
                _feedbackIsError = true;
                return false;
            }

            _feedback = Loc.F("Opened {0}.", resource.Title);
            _feedbackIsError = false;
            return true;
        }

        /// <summary>
        /// Renders the feedback
        /// </summary>
        private void RenderFeedback()
        {
            if (string.IsNullOrEmpty(_feedback))
            {
                return;
            }

            ImGui.PushStyleColor(ImGuiCol.Text, _feedbackIsError ? EditorTheme.Error : EditorTheme.Success);
            ImGui.TextWrapped(_feedback);
            ImGui.PopStyleColor();
        }
    }
}
