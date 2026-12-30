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
using Alis.Extension.Graphic.Ui.Fonts;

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
        /// The last scale
        /// </summary>
        private float _lastScale = 1f;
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
            _lastScale = MathF.Max(0.5f, scale);
            float tabHeight = 30f * scale;
            if (HubUi.PillButton("LearnTabTutorials", FontAwesome5.BookOpen + " " + Loc.T("Tutorials"), showTutorials, tabHeight))
            {
                SelectTab(showTutorials: true);
            }

            ImGui.SameLine();
            if (HubUi.PillButton("LearnTabDocs", FontAwesome5.Book + " " + Loc.T("Documentation"), showDocumentation, tabHeight))
            {
                SelectTab(showDocumentation: true);
            }

            ImGui.SameLine();
            if (HubUi.PillButton("LearnTabVideos", FontAwesome5.PlayCircle + " " + Loc.T("Videos"), showVideos, tabHeight))
            {
                SelectTab(showVideos: true);
            }

            ImGui.SameLine();
            if (HubUi.PillButton("LearnTabTips", FontAwesome5.Lightbulb + " " + Loc.T("Tips"), showTips, tabHeight))
            {
                SelectTab(showTips: true);
            }

            ImGui.Spacing();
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
            float scale = _lastScale;
            List<HubContentResource> allOfKind = HubContentCatalog.Search(_resources, string.Empty, kind);
            HubUi.CardHeading(HubUi.ContentIcon(kind), heading, Loc.F("{0} resource(s)", allOfKind.Count));
            ImGui.Spacing();

            float categoryWidth = 190f * scale;
            float searchWidth = Math.Max(140f, ImGui.GetContentRegionAvail().X - categoryWidth - 10f * scale);
            ImGui.SetNextItemWidth(searchWidth);
            _documentationSearchBuffer.InputText(Loc.T("Search") + "##LearnSearch", 100);
            string searchQuery = _documentationSearchBuffer.Text ?? string.Empty;

            ImGui.SameLine();
            List<string> categories = HubContentCatalog.GetCategories(allOfKind);
            if (!string.IsNullOrEmpty(_categoryFilter) && !categories.Contains(_categoryFilter))
            {
                _categoryFilter = string.Empty;
            }

            ImGui.SetNextItemWidth(categoryWidth);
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

            ImGui.Spacing();
            if (filtered.Count == 0)
            {
                HubUi.EmptyState("##LearnEmptyState", FontAwesome5.BookOpen,
                    Loc.T("No learning resources match the current filters."), null,
                    new Vector2F(ImGui.GetContentRegionAvail().X, 150f * scale), null, null, scale);
            }
            else
            {
                RenderResourceTable(filtered);
            }

            if (_selectedResource != null && _selectedResource.Kind == kind)
            {
                RenderPreview(_selectedResource);
            }

            RenderFeedback();
        }

        /// <summary>
        /// Renders the resource cards using the specified resources
        /// </summary>
        /// <param name="resources">The resources</param>
        private void RenderResourceTable(List<HubContentResource> resources)
        {
            HubUi.ContentCardGrid("LearnCards", resources, ref _selectedResource, _lastScale, resource => OpenResource(resource));
        }

        /// <summary>
        /// Renders the preview using the specified resource
        /// </summary>
        /// <param name="resource">The resource</param>
        private void RenderPreview(HubContentResource resource)
        {
            float scale = _lastScale;
            ImGui.Spacing();
            HubUi.BeginCard("##LearnPreviewCard", new Vector2F(0f, 146f * scale), true);
            Vector4F accent = HubUi.ContentAccent(resource.Kind);
            HubUi.CardHeading(HubUi.ContentIcon(resource.Kind), resource.Title,
                resource.Category + (resource.DurationMinutes > 0
                    ? "  ·  " + Loc.F("{0} min", resource.DurationMinutes)
                    : string.Empty));
            ImGui.TextDisabled(EditorUi.Ellipsize(resource.Description, MathF.Max(100f, ImGui.GetContentRegionAvail().X)));
            if (resource.Tags.Count > 0)
            {
                string tags = "#" + string.Join("  #", resource.Tags);
                ImGui.TextColored(EditorTheme.WithAlpha(accent, 0.9f),
                    EditorUi.Ellipsize(tags, MathF.Max(100f, ImGui.GetContentRegionAvail().X)));
            }

            if (HubUi.PrimaryButton(FontAwesome5.ExternalLinkAlt + " " + Loc.T("Open Resource"), "learnPreviewOpen",
                    170f * scale, 30f * scale))
            {
                OpenResource(resource);
            }

            ImGui.SameLine();
            if (HubUi.SecondaryButton(Loc.T("Close"), "learnPreviewClose", 90f * scale, 30f * scale))
            {
                _selectedResource = null;
            }

            HubUi.EndCard();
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
