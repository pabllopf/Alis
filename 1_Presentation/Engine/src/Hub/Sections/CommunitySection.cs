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
            RenderCommunityResources();
        }

        /// <summary>Renders the searchable and filterable community resource table plus preview.</summary>
        internal void RenderCommunityResources()
        {
            ImGui.Text(Loc.T("Community and Resources"));
            ImGui.TextDisabled(Loc.F("{0} official links, samples and documentation resources", _resources.Count));
            ImGui.Separator();

            float searchWidth = Math.Max(160f, ImGui.GetContentRegionAvail().X - 280f);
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
            ImGui.SetNextItemWidth(200f);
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

            ImGui.TextDisabled(Loc.F("Showing {0} of {1} resource(s)", filtered.Count, _resources.Count));
            ImGui.NewLine();

            if (filtered.Count == 0)
            {
                ImGui.TextDisabled(Loc.T("No community resources match the current filters."));
            }
            else if (ImGui.BeginTable("CommunityResourcesTable", 4,
                         ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.Resizable))
            {
                ImGui.TableSetupColumn(Loc.T("Title") + "##communityTitle", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn(Loc.T("Category") + "##communityCategory",
                    ImGuiTableColumnFlags.WidthFixed, 130);
                ImGui.TableSetupColumn(Loc.T("Description") + "##communityDescription",
                    ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn(Loc.T("Actions") + "##communityActions",
                    ImGuiTableColumnFlags.WidthFixed, 170);
                ImGui.TableHeadersRow();

                for (int i = 0; i < filtered.Count; i++)
                {
                    HubContentResource resource = filtered[i];
                    ImGui.TableNextRow();

                    ImGui.TableSetColumnIndex(0);
                    bool selected = _selectedResource != null &&
                                    string.Equals(_selectedResource.Id, resource.Id, StringComparison.OrdinalIgnoreCase);
                    if (ImGui.Selectable(resource.Title + "##communitySelect-" + resource.Id, selected))
                    {
                        _selectedResource = resource;
                    }

                    if (ImGui.IsItemHovered())
                    {
                        ImGui.SetTooltip(resource.Url);
                    }

                    ImGui.TableSetColumnIndex(1);
                    ImGui.TextColored(EditorTheme.TextSecondary, resource.Category);

                    ImGui.TableSetColumnIndex(2);
                    ImGui.TextWrapped(resource.Description);

                    ImGui.TableSetColumnIndex(3);
                    if (ImGui.Button(Loc.T("Open") + "##communityOpen-" + resource.Id))
                    {
                        _selectedResource = resource;
                        OpenResource(resource);
                    }

                    ImGui.SameLine();
                    if (ImGui.Button(Loc.T("Details") + "##communityDetails-" + resource.Id))
                    {
                        _selectedResource = resource;
                    }
                }

                ImGui.EndTable();
            }

            if (_selectedResource != null)
            {
                RenderPreview(_selectedResource);
            }

            RenderFeedback();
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
            ImGui.TextDisabled(resource.Category);
            ImGui.TextWrapped(resource.Description);
            if (!string.IsNullOrEmpty(resource.Url))
            {
                ImGui.TextDisabled(resource.Url);
            }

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

            if (ImGui.Button(Loc.T("Open Resource") + "##communityPreviewOpen"))
            {
                OpenResource(resource);
            }

            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Close") + "##communityPreviewClose"))
            {
                _selectedResource = null;
            }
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
