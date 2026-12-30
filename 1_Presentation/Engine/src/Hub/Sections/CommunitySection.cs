// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:CommunitySection.cs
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
    ///     The community section: curated community resources with category filters, search,
    ///     detail previews and safe external URL launching.
    /// </summary>
    /// <seealso cref="ASection" />
    public class CommunitySection : ASection
    {
        /// <summary>
        ///     Legacy gallery entity retained for API and test compatibility.
        /// </summary>
        internal readonly Gallery gallery = new Gallery();

        /// <summary>
        /// The create community resources
        /// </summary>
        private readonly List<HubContentResource> _resources = HubContentCatalog.CreateCommunityResources();
        /// <summary>
        /// The last scale
        /// </summary>
        private float _lastScale = 1f;
        /// <summary>
        /// The ui text buffer
        /// </summary>
        private readonly UiTextBuffer _searchBuffer = new UiTextBuffer(160);
        /// <summary>
        /// The empty
        /// </summary>
        private string _searchQuery = string.Empty;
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
        ///     Initializes a new instance of the <see cref="CommunitySection" /> class
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        public CommunitySection(SpaceWork spaceWork) : base(spaceWork)
        {
        }

        /// <summary>Gets the curated community resources.</summary>
        internal IReadOnlyList<HubContentResource> Resources => _resources;

        /// <summary>Gets the selected resource, if any.</summary>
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
            RenderCommunityResources();
        }

        /// <summary>Renders quick links, searchable resource cards and the selected resource preview.</summary>
        internal void RenderCommunityResources()
        {
            float scale = _lastScale;
            RenderQuickLinks(scale);
            ImGui.Spacing();
            HubUi.CardHeading(FontAwesome5.Users, Loc.T("Community"), Loc.F("{0} resource(s)", _resources.Count));

            float categoryWidth = 190f * scale;
            float searchWidth = Math.Max(140f, ImGui.GetContentRegionAvail().X - categoryWidth - 10f * scale);
            ImGui.SetNextItemWidth(searchWidth);
            if (ImGui.InputTextWithHint("##CommunitySearch", Loc.T("Search community resources"), ref _searchQuery, 160))
            {
                _searchBuffer.Write(_searchQuery);
            }

            List<string> categories = HubContentCatalog.GetCategories(_resources);
            if (!string.IsNullOrEmpty(_categoryFilter) && !categories.Contains(_categoryFilter))
            {
                _categoryFilter = string.Empty;
            }

            ImGui.SameLine();
            ImGui.SetNextItemWidth(categoryWidth);
            string categoryLabel = string.IsNullOrEmpty(_categoryFilter)
                ? Loc.T("All Categories")
                : _categoryFilter;
            if (ImGui.BeginCombo("##CommunityCategoryFilter", categoryLabel))
            {
                if (ImGui.Selectable(Loc.T("All Categories") + "##community-all",
                        string.IsNullOrEmpty(_categoryFilter)))
                {
                    _categoryFilter = string.Empty;
                }

                for (int i = 0; i < categories.Count; i++)
                {
                    string category = categories[i];
                    if (ImGui.Selectable(category + "##community-category-" + i,
                            string.Equals(_categoryFilter, category, StringComparison.OrdinalIgnoreCase)))
                    {
                        _categoryFilter = category;
                    }
                }

                ImGui.EndCombo();
            }

            List<HubContentResource> filtered =
                HubContentCatalog.Search(_resources, _searchQuery ?? string.Empty, HubContentKind.Community);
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
                HubUi.EmptyState("##CommunityEmptyState", FontAwesome5.Users,
                    Loc.T("No community resources match the current filters."), null,
                    new Vector2F(ImGui.GetContentRegionAvail().X, 150f * scale), null, null, scale);
            }
            else
            {
                HubUi.ContentCardGrid("CommunityCards", filtered, ref _selectedResource, scale, resource => OpenResource(resource));
            }

            if (_selectedResource != null)
            {
                RenderPreview(_selectedResource);
            }

            RenderFeedback();
        }

        /// <summary>
        /// Renders the quick links using the specified scale
        /// </summary>
        /// <param name="scale">The scale</param>
        private void RenderQuickLinks(float scale)
        {
            HubContentResource website = FindResource("website");
            HubContentResource repository = FindResource("repo");
            HubContentResource releases = FindResource("releases");
            float spacing = 10f * scale;
            float width = MathF.Max(120f, (ImGui.GetContentRegionAvail().X - spacing * 2f) / 3f);
            float height = 62f * scale;
            bool first = true;
            RenderQuickLink(website, FontAwesome5.Globe, EditorTheme.Cyan, width, height, scale, ref first);
            RenderQuickLink(repository, FontAwesome5.CodeBranch, EditorTheme.Purple, width, height, scale, ref first);
            RenderQuickLink(releases, FontAwesome5.CloudDownloadAlt, EditorTheme.Success, width, height, scale, ref first);
        }

        /// <summary>
        /// Renders the quick link using the specified resource
        /// </summary>
        /// <param name="resource">The resource</param>
        /// <param name="icon">The icon</param>
        /// <param name="accent">The accent</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="scale">The scale</param>
        /// <param name="first">The first</param>
        private void RenderQuickLink(HubContentResource resource, string icon, Vector4F accent, float width, float height,
            float scale, ref bool first)
        {
            if (resource == null)
            {
                return;
            }

            if (!first)
            {
                ImGui.SameLine();
            }

            first = false;
            if (HubUi.ActionCard("communityQuick_" + resource.Id, icon, resource.Title, null, accent,
                    new Vector2F(width, height), scale))
            {
                _selectedResource = resource;
                OpenResource(resource);
            }
        }

        /// <summary>
        /// Finds the resource using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The hub content resource</returns>
        private HubContentResource FindResource(string id)
        {
            for (int i = 0; i < _resources.Count; i++)
            {
                if (string.Equals(_resources[i].Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return _resources[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Renders the preview using the specified resource
        /// </summary>
        /// <param name="resource">The resource</param>
        private void RenderPreview(HubContentResource resource)
        {
            float scale = _lastScale;
            ImGui.Spacing();
            HubUi.BeginCard("##CommunityPreviewCard", new Vector2F(0f, 142f * scale), true);
            HubUi.CardHeading(HubUi.ContentIcon(resource.Kind), resource.Title, resource.Category);
            ImGui.TextDisabled(EditorUi.Ellipsize(resource.Description, MathF.Max(100f, ImGui.GetContentRegionAvail().X)));
            if (resource.Tags.Count > 0)
            {
                string tags = "#" + string.Join("  #", resource.Tags);
                ImGui.TextDisabled(EditorUi.Ellipsize(tags, MathF.Max(100f, ImGui.GetContentRegionAvail().X)));
            }

            if (HubUi.PrimaryButton(FontAwesome5.ExternalLinkAlt + " " + Loc.T("Open Resource"), "communityPreviewOpen",
                    170f * scale, 30f * scale))
            {
                OpenResource(resource);
            }

            ImGui.SameLine();
            if (HubUi.SecondaryButton(Loc.T("Close"), "communityPreviewClose", 90f * scale, 30f * scale))
            {
                _selectedResource = null;
            }

            HubUi.EndCard();
        }

        /// <summary>Opens a curated community resource with a safe URL check and structured feedback.</summary>
        internal bool OpenResource(HubContentResource resource)
        {
            if (resource == null)
            {
                _feedback = Loc.T("No community resource selected.");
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

        /// <summary>
        ///     Ons the destroy
        /// </summary>
        public override void OnDestroy()
        {
            _searchBuffer.Dispose();
        }
    }
}
