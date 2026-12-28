using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Extensions;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Menus
{
    /// <summary>
    ///     The top menu class. Builds the editor menu bar from <see cref="EditorMenuCatalog" />
    ///     and works both as a standalone ImGui main menu bar and embedded in a tool bar.
    /// </summary>
    /// <seealso cref="IMenu" />
    public class TopMenu : IMenu
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="TopMenu" /> class.
        /// </summary>
        /// <param name="spaceWork">The space work.</param>
        public TopMenu(SpaceWork spaceWork) => SpaceWork = spaceWork;

        /// <summary>Gets the owning space work.</summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>Initializes this instance.</summary>
        public void Initialize()
        {
            TopMenuAction.SetSpaceWork(SpaceWork);
        }

        /// <summary>Updates this instance.</summary>
        public void Update()
        {
        }

        /// <summary>Starts this instance.</summary>
        public void Start()
        {
        }

        /// <summary>
        ///     Renders the full standalone ImGui main menu bar. Used on Windows, Linux, web and tests.
        /// </summary>
        public void Render()
        {
            ApplyTopMenuStyling();
            ImGui.BeginMainMenuBar();
            RenderMenuBarItems();
            ImGui.EndMainMenuBar();
            ImGui.PopStyleVar(2);
            ImGui.PopStyleColor(3);
        }

        /// <summary>
        ///     Renders the menu groups inside an existing ImGui menu bar. This allows Windows,
        ///     Linux and web hosts to place the editor menus in the window below the title bar.
        /// </summary>
        public void RenderMenuBarItems()
        {
            List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups(AiAgentExtension.IsAvailable(SpaceWork));
            for (int g = 0; g < groups.Count; g++)
            {
                AppMenuGroup group = groups[g];
                if (!ImGui.BeginMenu(group.Title))
                {
                    continue;
                }

                for (int i = 0; i < group.Items.Count; i++)
                {
                    AppMenuItem item = group.Items[i];
                    if (item == null)
                    {
                        continue;
                    }

                    if (item.Separator)
                    {
                        ImGui.Separator();
                        continue;
                    }

                    string shortcut = item.Shortcut ?? string.Empty;
                    if (ImGui.MenuItem(item.Label, shortcut))
                    {
                        TopMenuAction.ExecuteMenuAction(item.ActionId);
                    }
                }

                ImGui.EndMenu();
            }
        }

        /// <summary>
        /// Applies the top menu styling
        /// </summary>
        private static void ApplyTopMenuStyling()
        {
            ImGui.PushStyleColor(ImGuiCol.Button, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.FrameBg, EditorTheme.Background);
            ImGui.PushStyleColor(ImGuiCol.WindowBg, EditorTheme.Background);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0);
        }
    }
}
