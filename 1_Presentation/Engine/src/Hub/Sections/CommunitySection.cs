using Alis.App.Engine.Core;
using Alis.App.Engine.Hub.Entities;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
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

namespace Alis.App.Engine.Hub.Sections
{
    /// <summary>
    ///     The community section class
    /// </summary>
    /// <seealso cref="ASection" />
    public class CommunitySection : ASection
    {
        /// <summary>
        ///     The gallery
        /// </summary>
        internal readonly Gallery gallery = new Gallery();

        /// <summary>
        ///     Initializes a new instance of the <see cref="CommunitySection" /> class
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        public CommunitySection(SpaceWork spaceWork) : base(spaceWork)
        {
        }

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
            if (ImGui.BeginMenuBar())
            {
                if (ImGui.BeginMenu(Loc.T("Samples")))
                {
                    ImGui.EndMenu();
                }

                if (ImGui.BeginMenu(Loc.T("Web")))
                {
                    ImGui.EndMenu();
                }

                if (ImGui.BeginMenu(Loc.T("Templates")))
                {
                    ImGui.EndMenu();
                }

                ImGui.EndMenuBar();
            }

            ImGui.NewLine();

            if (ImGui.BeginTable("ResourceTable", 4, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg))
            {
                ImGui.TableSetupColumn(Loc.T("Image") + "##colImage", ImGuiTableColumnFlags.WidthFixed, 100);
                ImGui.TableSetupColumn(Loc.T("Name") + "##colName", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn(Loc.T("Description") + "##colDesc", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn(Loc.T("Access") + "##colAccess", ImGuiTableColumnFlags.WidthFixed, 100);
                ImGui.TableHeadersRow();

                foreach (GalleryItem item in gallery.Items)
                {
                    ImGui.TableNextRow();

                    ImGui.TableSetColumnIndex(0);


                    ImGui.Image(ImageLoader.LoadTextureFromFile(item.ImagePath), new Vector2F(100, 100));

                    ImGui.TableSetColumnIndex(1);
                    ImGui.Text(item.Title);

                    ImGui.TableSetColumnIndex(2);
                    ImGui.Text(item.Description);

                    ImGui.TableSetColumnIndex(3);
                    if (ImGui.Button(Loc.T("Open")))
                    {
                        PlatformLauncher.OpenUrl(item.Url);
                    }
                }

                ImGui.EndTable();
            }
        }

        /// <summary>
        ///     Ons the destroy
        /// </summary>
        public override void OnDestroy()
        {
        }
    }
}