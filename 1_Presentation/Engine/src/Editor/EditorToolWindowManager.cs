using System;
using System.Collections.Generic;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Identifies the dockable editor tool windows managed by the sidebar and status bars.
    /// </summary>
    public enum EditorToolWindowId
    {
        Hierarchy,
        Project,
        Inspector,
        NodeGraph,
        ScriptEditor,
        Extensions,
        Agents,
        Assets,
        Preview,
        Console,
        AudioPlayer,
        VideoPlayer,
        Settings,
        Scene,
        Game,
        Metrics,
        Changes,
        History,
        Export
    }

    /// <summary>
    ///     Identifies the vertical menu bar that hosts a tool window button.
    /// </summary>
    public enum EditorToolWindowSidebar
    {
        Left,
        Right
    }

    /// <summary>
    ///     Identifies the top or bottom section of a vertical tool window sidebar, matching
    ///     Rider's draggable tool window groups.
    /// </summary>
    public enum EditorToolWindowSection
    {
        Top,
        Bottom
    }

    /// <summary>
    ///     Tool window visibility, focus, sidebar ordering and dock restoration state for the editor.
    /// </summary>
    public sealed class EditorToolWindowManager
    {
        private static readonly EditorToolWindowId[] DefaultLeftSidebar =
        {
            EditorToolWindowId.Hierarchy,
            EditorToolWindowId.Project,
            EditorToolWindowId.Inspector,
            EditorToolWindowId.NodeGraph,
            EditorToolWindowId.ScriptEditor,
            EditorToolWindowId.Assets,
            EditorToolWindowId.Preview,
            EditorToolWindowId.VideoPlayer,
            EditorToolWindowId.Console,
            EditorToolWindowId.Changes,
            EditorToolWindowId.History,
            EditorToolWindowId.Export
        };

        private static readonly EditorToolWindowId[] DefaultRightSidebar =
        {
            EditorToolWindowId.Settings,
            EditorToolWindowId.Extensions,
            EditorToolWindowId.Agents,
            EditorToolWindowId.AudioPlayer,
            EditorToolWindowId.Game,
            EditorToolWindowId.Metrics,
            EditorToolWindowId.Scene
        };

        private readonly Dictionary<EditorToolWindowId, bool> _visible = new Dictionary<EditorToolWindowId, bool>();
        private readonly Dictionary<EditorToolWindowId, string> _windowNames = new Dictionary<EditorToolWindowId, string>();
        private readonly Dictionary<EditorToolWindowId, uint> _dockIds = new Dictionary<EditorToolWindowId, uint>();
        private readonly HashSet<EditorToolWindowId> _restorePending = new HashSet<EditorToolWindowId>();
        private readonly HashSet<EditorToolWindowId> _focusPending = new HashSet<EditorToolWindowId>();
        private readonly List<EditorToolWindowId> _leftSidebar = new List<EditorToolWindowId>();
        private readonly List<EditorToolWindowId> _rightSidebar = new List<EditorToolWindowId>();
        private readonly Dictionary<EditorToolWindowId, EditorToolWindowSection> _sections =
            new Dictionary<EditorToolWindowId, EditorToolWindowSection>();
        private bool _resetLayoutRequested;

        /// <summary>
        ///     Initializes every tool window as visible in its default sidebar.
        /// </summary>
        public EditorToolWindowManager()
        {
            foreach (EditorToolWindowId id in Enum.GetValues(typeof(EditorToolWindowId)))
            {
                _visible[id] = true;
            }

            ResetSidebarOrder();
        }

        /// <summary>
        ///     Gets whether the tool window is currently open.
        /// </summary>
        public bool IsVisible(EditorToolWindowId id) => !_visible.TryGetValue(id, out bool visible) || visible;

        /// <summary>
        ///     Gets the sidebar that currently hosts the tool window button.
        /// </summary>
        public EditorToolWindowSidebar GetSidebar(EditorToolWindowId id)
        {
            return _rightSidebar.Contains(id) ? EditorToolWindowSidebar.Right : EditorToolWindowSidebar.Left;
        }

        /// <summary>
        ///     Gets the ordered tool window buttons hosted by the given sidebar (top section first,
        ///     then bottom section).
        /// </summary>
        public IReadOnlyList<EditorToolWindowId> GetSidebarItems(EditorToolWindowSidebar side)
        {
            return new List<EditorToolWindowId>(GetSidebarList(side));
        }

        /// <summary>
        ///     Gets the ordered tool window buttons hosted by one top/bottom section of a sidebar.
        /// </summary>
        public IReadOnlyList<EditorToolWindowId> GetSidebarItems(EditorToolWindowSidebar side,
            EditorToolWindowSection section)
        {
            List<EditorToolWindowId> source = GetSidebarList(side);
            List<EditorToolWindowId> result = new List<EditorToolWindowId>();
            for (int i = 0; i < source.Count; i++)
            {
                EditorToolWindowId id = source[i];
                if (GetSidebarSection(id) == section)
                {
                    result.Add(id);
                }
            }

            return result;
        }

        /// <summary>Gets the top or bottom section that currently hosts a tool window button.</summary>
        public EditorToolWindowSection GetSidebarSection(EditorToolWindowId id)
        {
            return _sections.TryGetValue(id, out EditorToolWindowSection section)
                ? section
                : GetDefaultSection(id);
        }

        /// <summary>
        ///     Moves a tool window button to a sidebar and final zero-based position. When the position
        ///     falls in the top half of the sidebar the button joins the top section; otherwise it joins
        ///     the bottom section.
        /// </summary>
        public void MoveToolWindow(EditorToolWindowId id, EditorToolWindowSidebar targetSide, int targetIndex)
        {
            List<EditorToolWindowId> target = GetSidebarList(targetSide);
            _leftSidebar.Remove(id);
            _rightSidebar.Remove(id);

            int index = Math.Clamp(targetIndex, 0, target.Count);
            int topCount = CountSection(target, EditorToolWindowSection.Top);
            EditorToolWindowSection section = index <= topCount
                ? EditorToolWindowSection.Top
                : EditorToolWindowSection.Bottom;
            InsertIntoSidebar(id, target, section, index);
        }

        /// <summary>
        ///     Moves a tool window button relative to another button in the target sidebar. The moved
        ///     button joins the target button's top/bottom section.
        /// </summary>
        public void MoveToolWindowRelative(EditorToolWindowId id, EditorToolWindowSidebar targetSide,
            EditorToolWindowId targetId, bool after)
        {
            List<EditorToolWindowId> target = GetSidebarList(targetSide);
            int targetIndex = target.IndexOf(targetId);
            if (targetIndex < 0)
            {
                MoveToolWindowToSection(id, targetSide, EditorToolWindowSection.Bottom);
                return;
            }

            EditorToolWindowSection section = GetSidebarSection(targetId);
            int insertionIndex = targetIndex + (after ? 1 : 0);
            if (GetSidebar(id) == targetSide)
            {
                int sourceIndex = target.IndexOf(id);
                if (sourceIndex < insertionIndex)
                {
                    insertionIndex--;
                }
            }

            MoveToolWindowInternal(id, targetSide, section, insertionIndex);
        }

        /// <summary>
        ///     Moves a tool window button to the end of a specific top/bottom sidebar section.
        /// </summary>
        public void MoveToolWindowToSection(EditorToolWindowId id, EditorToolWindowSidebar targetSide,
            EditorToolWindowSection section)
        {
            MoveToolWindowToSection(id, targetSide, section, false);
        }

        /// <summary>
        ///     Moves a tool window button to the start or end of a specific top/bottom sidebar section.
        /// </summary>
        public void MoveToolWindowToSection(EditorToolWindowId id, EditorToolWindowSidebar targetSide,
            EditorToolWindowSection section, bool prepend)
        {
            List<EditorToolWindowId> target = GetSidebarList(targetSide);
            _leftSidebar.Remove(id);
            _rightSidebar.Remove(id);
            int topCount = CountSection(target, EditorToolWindowSection.Top);
            int index = prepend ? (section == EditorToolWindowSection.Top ? 0 : topCount) : target.Count;
            InsertIntoSidebar(id, target, section, index);
        }

        /// <summary>
        ///     Restores every sidebar to its default button order, side and top/bottom section.
        /// </summary>
        public void ResetSidebarOrder()
        {
            _leftSidebar.Clear();
            _rightSidebar.Clear();
            _sections.Clear();
            _leftSidebar.AddRange(DefaultLeftSidebar);
            _rightSidebar.AddRange(DefaultRightSidebar);
            foreach (EditorToolWindowId id in Enum.GetValues(typeof(EditorToolWindowId)))
            {
                _sections[id] = GetDefaultSection(id);
            }
        }

        private static EditorToolWindowSection GetDefaultSection(EditorToolWindowId id)
        {
            return id switch
            {
                EditorToolWindowId.Hierarchy or EditorToolWindowId.Project or EditorToolWindowId.Inspector or
                    EditorToolWindowId.NodeGraph or EditorToolWindowId.ScriptEditor or EditorToolWindowId.Assets or
                    EditorToolWindowId.Preview or EditorToolWindowId.VideoPlayer or EditorToolWindowId.Settings or
                    EditorToolWindowId.Extensions or EditorToolWindowId.Agents or EditorToolWindowId.AudioPlayer
                    => EditorToolWindowSection.Top,
                _ => EditorToolWindowSection.Bottom
            };
        }

        private void MoveToolWindowInternal(EditorToolWindowId id, EditorToolWindowSidebar targetSide,
            EditorToolWindowSection section, int targetIndex)
        {
            List<EditorToolWindowId> target = GetSidebarList(targetSide);
            _leftSidebar.Remove(id);
            _rightSidebar.Remove(id);
            InsertIntoSidebar(id, target, section, targetIndex);
        }

        private void InsertIntoSidebar(EditorToolWindowId id, List<EditorToolWindowId> target,
            EditorToolWindowSection section, int index)
        {
            int topCount = CountSection(target, EditorToolWindowSection.Top);
            int minimum = section == EditorToolWindowSection.Top ? 0 : topCount;
            int maximum = section == EditorToolWindowSection.Top ? topCount : target.Count;
            int clamped = Math.Clamp(index, minimum, maximum);
            target.Insert(clamped, id);
            _sections[id] = section;
        }

        private int CountSection(List<EditorToolWindowId> sidebar, EditorToolWindowSection section)
        {
            int count = 0;
            for (int i = 0; i < sidebar.Count; i++)
            {
                if (GetSidebarSection(sidebar[i]) == section)
                {
                    count++;
                }
            }

            return count;
        }

        private List<EditorToolWindowId> GetSidebarList(EditorToolWindowSidebar side)
        {
            return side == EditorToolWindowSidebar.Right ? _rightSidebar : _leftSidebar;
        }

        /// <summary>
        ///     Registers the ImGui window name for a tool window.
        /// </summary>
        public void RegisterWindow(EditorToolWindowId id, string windowName)
        {
            if (!string.IsNullOrEmpty(windowName))
            {
                _windowNames[id] = windowName;
            }
        }

        /// <summary>
        ///     Registers the dock node restored when a hidden tool window is reopened.
        /// </summary>
        public void RegisterDock(EditorToolWindowId id, uint dockId)
        {
            if (dockId != 0)
            {
                _dockIds[id] = dockId;
            }
        }

        /// <summary>
        ///     Opens and focuses a tool window.
        /// </summary>
        public void ShowAndFocus(EditorToolWindowId id)
        {
            bool wasVisible = IsVisible(id);
            _visible[id] = true;
            if (!wasVisible)
            {
                _restorePending.Add(id);
            }

            _focusPending.Add(id);
        }

        /// <summary>
        ///     Hides a tool window.
        /// </summary>
        public void Hide(EditorToolWindowId id)
        {
            _visible[id] = false;
            _focusPending.Remove(id);
            _restorePending.Remove(id);
        }

        /// <summary>
        ///     Toggles the visibility of a tool window.
        /// </summary>
        public void Toggle(EditorToolWindowId id)
        {
            if (IsVisible(id))
            {
                Hide(id);
            }
            else
            {
                ShowAndFocus(id);
            }
        }

        /// <summary>
        ///     Requests a full reset of the default dock layout, visibility state and sidebar order.
        /// </summary>
        public void RequestResetLayout()
        {
            _resetLayoutRequested = true;
        }

        /// <summary>
        ///     Consumes a pending layout reset request and marks every tool window visible.
        /// </summary>
        public bool ConsumeResetLayoutRequest()
        {
            if (!_resetLayoutRequested)
            {
                return false;
            }

            _resetLayoutRequested = false;
            foreach (EditorToolWindowId id in Enum.GetValues(typeof(EditorToolWindowId)))
            {
                _visible[id] = true;
                _restorePending.Add(id);
                _focusPending.Remove(id);
            }

            ResetSidebarOrder();
            return true;
        }

        /// <summary>
        ///     Marks every tool window visible without resetting dock positions.
        /// </summary>
        public void ShowAll()
        {
            foreach (EditorToolWindowId id in Enum.GetValues(typeof(EditorToolWindowId)))
            {
                if (!IsVisible(id))
                {
                    _visible[id] = true;
                    _restorePending.Add(id);
                }
            }
        }

        /// <summary>
        ///     Applies pending dock restoration and focus before a tool window renders.
        ///     Returns false when the window is hidden and must not be rendered.
        /// </summary>
        public bool PrepareRender(EditorToolWindowId id)
        {
            if (!IsVisible(id))
            {
                return false;
            }

            if (_restorePending.Remove(id) && _dockIds.TryGetValue(id, out uint dockId) && dockId != 0)
            {
                ImGui.SetNextWindowDockId(dockId, ImGuiCond.Always);
            }

            if (_focusPending.Remove(id))
            {
                ImGui.SetNextWindowFocus();
                if (_windowNames.TryGetValue(id, out string windowName) && !string.IsNullOrEmpty(windowName))
                {
                    ImGui.SetWindowFocus(windowName);
                }
            }

            return true;
        }
    }
}
