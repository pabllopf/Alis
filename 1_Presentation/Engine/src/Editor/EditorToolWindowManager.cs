using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Identifies the dockable editor tool windows managed by the sidebar and status bars.
    /// </summary>
    public enum EditorToolWindowId
    {
        /// <summary>
        /// The hierarchy editor tool window id
        /// </summary>
        Hierarchy,
        /// <summary>
        /// The project editor tool window id
        /// </summary>
        Project,
        /// <summary>
        /// The inspector editor tool window id
        /// </summary>
        Inspector,
        /// <summary>
        /// The node graph editor tool window id
        /// </summary>
        NodeGraph,
        /// <summary>
        /// The script editor editor tool window id
        /// </summary>
        ScriptEditor,
        /// <summary>
        /// The extensions editor tool window id
        /// </summary>
        Extensions,
        /// <summary>
        /// The agents editor tool window id
        /// </summary>
        Agents,
        /// <summary>
        /// The assets editor tool window id
        /// </summary>
        Assets,
        /// <summary>
        /// The preview editor tool window id
        /// </summary>
        Preview,
        /// <summary>
        /// The console editor tool window id
        /// </summary>
        Console,
        /// <summary>
        /// The audio player editor tool window id
        /// </summary>
        AudioPlayer,
        /// <summary>
        /// The video player editor tool window id
        /// </summary>
        VideoPlayer,
        /// <summary>
        /// The settings editor tool window id
        /// </summary>
        Settings,
        /// <summary>
        /// The scene editor tool window id
        /// </summary>
        Scene,
        /// <summary>
        /// The game editor tool window id
        /// </summary>
        Game,
        /// <summary>
        /// The metrics editor tool window id
        /// </summary>
        Metrics,
        /// <summary>
        /// The changes editor tool window id
        /// </summary>
        Changes,
        /// <summary>
        /// The history editor tool window id
        /// </summary>
        History,
        /// <summary>
        /// The export editor tool window id
        /// </summary>
        Export,
        /// <summary>
        /// The notifications timeline editor tool window id
        /// </summary>
        Notifications
    }

    /// <summary>
    ///     Identifies the vertical menu bar that hosts a tool window button.
    /// </summary>
    public enum EditorToolWindowSidebar
    {
        /// <summary>
        /// The left editor tool window sidebar
        /// </summary>
        Left,
        /// <summary>
        /// The right editor tool window sidebar
        /// </summary>
        Right
    }

    /// <summary>
    ///     Identifies the top or bottom section of a vertical tool window sidebar, matching
    ///     Rider's draggable tool window groups.
    /// </summary>
    public enum EditorToolWindowSection
    {
        /// <summary>
        /// The top editor tool window section
        /// </summary>
        Top,
        /// <summary>
        /// The bottom editor tool window section
        /// </summary>
        Bottom
    }

    /// <summary>
    ///     Tool window visibility, focus, sidebar ordering and dock restoration state for the editor.
    /// </summary>
    public sealed class EditorToolWindowManager
    {
        /// <summary>
        /// The export
        /// </summary>
        private static readonly EditorToolWindowId[] DefaultLeftSidebar =
        {
            EditorToolWindowId.Hierarchy,
            EditorToolWindowId.Project,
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

        /// <summary>
        /// The scene
        /// </summary>
        private static readonly EditorToolWindowId[] DefaultRightSidebar =
        {
            EditorToolWindowId.Notifications,
            EditorToolWindowId.Settings,
            EditorToolWindowId.Extensions,
            EditorToolWindowId.Agents,
            EditorToolWindowId.AudioPlayer,
            EditorToolWindowId.Inspector,
            EditorToolWindowId.Game,
            EditorToolWindowId.Metrics,
            EditorToolWindowId.Scene
        };

        /// <summary>
        /// The editor tool window id
        /// </summary>
        private readonly Dictionary<EditorToolWindowId, bool> _visible = new Dictionary<EditorToolWindowId, bool>();
        /// <summary>
        /// The editor tool window id
        /// </summary>
        private readonly Dictionary<EditorToolWindowId, string> _windowNames = new Dictionary<EditorToolWindowId, string>();
        /// <summary>
        /// The editor tool window id
        /// </summary>
        private readonly Dictionary<EditorToolWindowId, uint> _dockIds = new Dictionary<EditorToolWindowId, uint>();
        /// <summary>
        /// The editor tool window id
        /// </summary>
        private readonly HashSet<EditorToolWindowId> _restorePending = new HashSet<EditorToolWindowId>();
        /// <summary>
        /// The editor tool window id
        /// </summary>
        private readonly HashSet<EditorToolWindowId> _focusPending = new HashSet<EditorToolWindowId>();
        /// <summary>
        /// The editor tool window id
        /// </summary>
        private readonly List<EditorToolWindowId> _leftSidebar = new List<EditorToolWindowId>();
        /// <summary>
        /// The editor tool window id
        /// </summary>
        private readonly List<EditorToolWindowId> _rightSidebar = new List<EditorToolWindowId>();
        /// <summary>
        /// The editor tool window section
        /// </summary>
        private readonly Dictionary<EditorToolWindowId, EditorToolWindowSection> _sections =
            new Dictionary<EditorToolWindowId, EditorToolWindowSection>();
        /// <summary>Whether a layout preset request is pending for the next frame.</summary>
        private bool _layoutRequested;
        /// <summary>Layout preset requested for the next frame.</summary>
        private EditorWorkspaceLayout _requestedLayout = EditorWorkspaceLayout.Default;
        /// <summary>Whether the pending layout request also resets sidebar ordering.</summary>
        private bool _resetSidebarRequested;
        /// <summary>Origin of the current dockspace content area used to classify moved windows.</summary>
        private Vector2F _dockAreaPos;
        /// <summary>Size of the current dockspace content area used to classify moved windows.</summary>
        private Vector2F _dockAreaSize;
        /// <summary>Whether a valid dockspace content rectangle has been supplied.</summary>
        private bool _hasDockArea;
        /// <summary>Last dock quadrant observed for each tool window.</summary>
        private readonly Dictionary<EditorToolWindowId, int> _observedRegions =
            new Dictionary<EditorToolWindowId, int>();
        /// <summary>Tool window buttons explicitly removed from the sidebars.</summary>
        private readonly HashSet<EditorToolWindowId> _sidebarHidden = new HashSet<EditorToolWindowId>();
        /// <summary>Tool window that currently owns the active focus.</summary>
        private EditorToolWindowId _focusedWindow;
        /// <summary>Whether a visible tool window currently owns focus.</summary>
        private bool _hasFocusedWindow;

        /// <summary>
        ///     Initializes every tool window as visible in its default sidebar.
        /// </summary>
        public EditorToolWindowManager()
        {
            foreach (EditorToolWindowId id in Enum.GetValues<EditorToolWindowId>())
            {
                _visible[id] = true;
            }

            ResetSidebarOrder();
        }

        /// <summary>Gets the last applied named workspace layout.</summary>
        public EditorWorkspaceLayout ActiveLayout { get; internal set; } = EditorWorkspaceLayout.Default;

        /// <summary>Gets or sets whether sidebar buttons display their tool window names.</summary>
        public bool ShowToolWindowNames { get; set; }

        /// <summary>
        ///     Gets whether the tool window is currently open.
        /// </summary>
        public bool IsVisible(EditorToolWindowId id) => !_visible.TryGetValue(id, out bool visible) || visible;

        /// <summary>
        ///     Gets whether the tool window currently has a button in a sidebar. Closing a window
        ///     by clicking its sidebar button keeps the button; the Hide action removes it.
        /// </summary>
        public bool IsSidebarButtonVisible(EditorToolWindowId id) => !_sidebarHidden.Contains(id);

        /// <summary>
        ///     Gets whether the tool window is currently the focused/active tool window. Only the
        ///     focused window is highlighted in blue on the sidebars.
        /// </summary>
        public bool IsFocused(EditorToolWindowId id) =>
            _hasFocusedWindow && _focusedWindow == id && IsVisible(id);

        /// <summary>Clears the per-frame focus observation before tool windows render.</summary>
        public void BeginFocusFrame()
        {
            _hasFocusedWindow = false;
        }

        /// <summary>Records the currently focused tool window observed during its render pass.</summary>
        public void SetFocusedWindow(EditorToolWindowId id)
        {
            if (!IsVisible(id))
            {
                return;
            }

            _focusedWindow = id;
            _hasFocusedWindow = true;
        }

        /// <summary>
        ///     Gets the sidebar that currently hosts the tool window button.
        /// </summary>
        public EditorToolWindowSidebar GetSidebar(EditorToolWindowId id)
        {
            return _rightSidebar.Contains(id) ? EditorToolWindowSidebar.Right : EditorToolWindowSidebar.Left;
        }

        /// <summary>
        ///     Sets the current dockspace content rectangle used to map docked tool windows to the
        ///     sidebar section nearest their actual position.
        /// </summary>
        public void SetDockAreaBounds(Vector2F position, Vector2F size)
        {
            _dockAreaPos = position;
            _dockAreaSize = size;
            _hasDockArea = size.X > 1f && size.Y > 1f;
        }

        /// <summary>
        ///     Updates the hosting sidebar side and top/bottom section from an observed docked tool
        ///     window rectangle. Moving a window to another dock region (for example bottom-right)
        ///     moves its sidebar button to the matching sidebar section automatically.
        /// </summary>
        public void ObserveWindowBounds(EditorToolWindowId id, Vector2F windowPos, Vector2F windowSize,
            bool docked)
        {
            if (!docked || !_hasDockArea || windowSize.X < 8f || windowSize.Y < 8f)
            {
                return;
            }

            float centerX = windowPos.X + (windowSize.X * 0.5f);
            float centerY = windowPos.Y + (windowSize.Y * 0.5f);
            float middleX = _dockAreaPos.X + (_dockAreaSize.X * 0.5f);
            float middleY = _dockAreaPos.Y + (_dockAreaSize.Y * 0.5f);
            EditorToolWindowSidebar side = centerX < middleX
                ? EditorToolWindowSidebar.Left
                : EditorToolWindowSidebar.Right;
            EditorToolWindowSection section = centerY < middleY
                ? EditorToolWindowSection.Top
                : EditorToolWindowSection.Bottom;
            int region = ((int) side * 2) + (int) section;
            bool firstObservation = !_observedRegions.TryGetValue(id, out int previousRegion);
            _observedRegions[id] = region;
            if (!firstObservation && previousRegion == region)
            {
                // Keep a user's manual sidebar ordering until the window itself moves to
                // another dock quadrant.
                return;
            }

            if (GetSidebar(id) == side && GetSidebarSection(id) == section)
            {
                return;
            }

            MoveToolWindowToSection(id, side, section);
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
            foreach (EditorToolWindowId id in Enum.GetValues<EditorToolWindowId>())
            {
                _sections[id] = GetDefaultSection(id);
            }

            _observedRegions.Clear();
        }

        /// <summary>
        /// Gets the default section using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The editor tool window section</returns>
        private static EditorToolWindowSection GetDefaultSection(EditorToolWindowId id)
        {
            return id switch
            {
                EditorToolWindowId.Hierarchy or EditorToolWindowId.Project or EditorToolWindowId.Inspector or
                    EditorToolWindowId.NodeGraph or EditorToolWindowId.ScriptEditor or EditorToolWindowId.Assets or
                    EditorToolWindowId.Preview or EditorToolWindowId.VideoPlayer or EditorToolWindowId.Settings or
                    EditorToolWindowId.Extensions or EditorToolWindowId.Agents or EditorToolWindowId.AudioPlayer or
                    EditorToolWindowId.Notifications
                    => EditorToolWindowSection.Top,
                _ => EditorToolWindowSection.Bottom
            };
        }

        /// <summary>
        /// Moves the tool window internal using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="targetSide">The target side</param>
        /// <param name="section">The section</param>
        /// <param name="targetIndex">The target index</param>
        private void MoveToolWindowInternal(EditorToolWindowId id, EditorToolWindowSidebar targetSide,
            EditorToolWindowSection section, int targetIndex)
        {
            List<EditorToolWindowId> target = GetSidebarList(targetSide);
            _leftSidebar.Remove(id);
            _rightSidebar.Remove(id);
            InsertIntoSidebar(id, target, section, targetIndex);
        }

        /// <summary>
        /// Inserts the into sidebar using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="target">The target</param>
        /// <param name="section">The section</param>
        /// <param name="index">The index</param>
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

        /// <summary>
        /// Counts the section using the specified sidebar
        /// </summary>
        /// <param name="sidebar">The sidebar</param>
        /// <param name="section">The section</param>
        /// <returns>The count</returns>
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

        /// <summary>
        /// Gets the sidebar list using the specified side
        /// </summary>
        /// <param name="side">The side</param>
        /// <returns>A list of editor tool window id</returns>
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
        ///     Opens a tool window without changing the active keyboard focus.
        /// </summary>
        public void Show(EditorToolWindowId id)
        {
            _sidebarHidden.Remove(id);
            if (IsVisible(id))
            {
                return;
            }

            _visible[id] = true;
            _restorePending.Add(id);
        }

        /// <summary>
        ///     Opens and focuses a tool window.
        /// </summary>
        public void ShowAndFocus(EditorToolWindowId id)
        {
            _sidebarHidden.Remove(id);
            bool wasVisible = IsVisible(id);
            _visible[id] = true;
            if (!wasVisible)
            {
                _restorePending.Add(id);
            }

            _focusPending.Add(id);
            // Optimistically mark the requested window as focused for the current frame; the
            // next frame observes the real ImGui focus state.
            SetFocusedWindow(id);
        }

        /// <summary>
        ///     Hides a tool window while keeping its sidebar button so it can be toggled back.
        /// </summary>
        public void Hide(EditorToolWindowId id)
        {
            _visible[id] = false;
            _focusPending.Remove(id);
            _restorePending.Remove(id);
            if (_hasFocusedWindow && _focusedWindow == id)
            {
                _hasFocusedWindow = false;
            }
        }

        /// <summary>
        ///     Hides a tool window and removes its sidebar button. Reopen it from the Window menu.
        /// </summary>
        public void HideFromSidebar(EditorToolWindowId id)
        {
            Hide(id);
            _sidebarHidden.Add(id);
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

        /// <summary>Requests a named workspace dock layout for the next frame.</summary>
        public void RequestLayout(EditorWorkspaceLayout layout)
        {
            _requestedLayout = layout;
            _layoutRequested = true;
            _resetSidebarRequested = false;
        }

        /// <summary>
        ///     Requests a full reset of the default dock layout, visibility state and sidebar order.
        /// </summary>
        public void RequestResetLayout()
        {
            _requestedLayout = EditorWorkspaceLayout.Default;
            _layoutRequested = true;
            _resetSidebarRequested = true;
        }

        /// <summary>
        ///     Consumes a pending layout request and returns the layout to build. Marks every tool
        ///     window visible so the new dock groups are populated.
        /// </summary>
        public bool ConsumeLayoutRequest(out EditorWorkspaceLayout layout)
        {
            layout = _requestedLayout;
            if (!_layoutRequested)
            {
                return false;
            }

            _layoutRequested = false;
            if (_resetSidebarRequested)
            {
                ResetSidebarOrder();
            }

            _resetSidebarRequested = false;
            foreach (EditorToolWindowId id in Enum.GetValues<EditorToolWindowId>())
            {
                _visible[id] = true;
                _restorePending.Add(id);
                _focusPending.Remove(id);
            }

            _observedRegions.Clear();
            _sidebarHidden.Clear();
            _hasFocusedWindow = false;
            ActiveLayout = layout;
            return true;
        }

        /// <summary>
        ///     Consumes a pending layout request and returns true when the dock layout must rebuild.
        /// </summary>
        public bool ConsumeResetLayoutRequest() => ConsumeLayoutRequest(out _);

        /// <summary>Captures sidebar ordering, visibility and name-display state for persistence.</summary>
        public EditorToolWindowLayoutState CaptureLayoutState()
        {
            EditorToolWindowLayoutState state = new EditorToolWindowLayoutState
            {
                ShowToolWindowNames = ShowToolWindowNames
            };
            CaptureSidebar(_leftSidebar, state.LeftTop, state.LeftBottom);
            CaptureSidebar(_rightSidebar, state.RightTop, state.RightBottom);
            foreach (EditorToolWindowId id in Enum.GetValues<EditorToolWindowId>())
            {
                if (!IsVisible(id))
                {
                    state.Hidden.Add(id.ToString());
                }

                if (!IsSidebarButtonVisible(id))
                {
                    state.SidebarHidden.Add(id.ToString());
                }
            }

            return state;
        }

        /// <summary>
        /// Captures the sidebar using the specified sidebar
        /// </summary>
        /// <param name="sidebar">The sidebar</param>
        /// <param name="top">The top</param>
        /// <param name="bottom">The bottom</param>
        private void CaptureSidebar(List<EditorToolWindowId> sidebar, List<string> top, List<string> bottom)
        {
            for (int i = 0; i < sidebar.Count; i++)
            {
                EditorToolWindowId id = sidebar[i];
                if (GetSidebarSection(id) == EditorToolWindowSection.Top)
                {
                    top.Add(id.ToString());
                }
                else
                {
                    bottom.Add(id.ToString());
                }
            }
        }

        /// <summary>Applies persisted sidebar ordering, visibility and name-display state.</summary>
        public void ApplyLayoutState(EditorToolWindowLayoutState state)
        {
            if (state == null)
            {
                ResetToStartupDefaults();
                return;
            }

            _leftSidebar.Clear();
            _rightSidebar.Clear();
            _sections.Clear();
            HashSet<EditorToolWindowId> placed = new HashSet<EditorToolWindowId>();
            AppendSidebarState(state.LeftTop, EditorToolWindowSidebar.Left, EditorToolWindowSection.Top, placed);
            AppendSidebarState(state.LeftBottom, EditorToolWindowSidebar.Left, EditorToolWindowSection.Bottom, placed);
            AppendSidebarState(state.RightTop, EditorToolWindowSidebar.Right, EditorToolWindowSection.Top, placed);
            AppendSidebarState(state.RightBottom, EditorToolWindowSidebar.Right, EditorToolWindowSection.Bottom, placed);
            foreach (EditorToolWindowId id in Enum.GetValues<EditorToolWindowId>())
            {
                if (placed.Contains(id))
                {
                    continue;
                }

                EditorToolWindowSidebar side = IsDefaultLeftSidebar(id)
                    ? EditorToolWindowSidebar.Left
                    : EditorToolWindowSidebar.Right;
                EditorToolWindowSection section = GetDefaultSection(id);
                GetSidebarList(side).Add(id);
                _sections[id] = section;
            }

            HashSet<EditorToolWindowId> hidden = new HashSet<EditorToolWindowId>();
            if (state.Hidden != null)
            {
                for (int i = 0; i < state.Hidden.Count; i++)
                {
                    if (Enum.TryParse(state.Hidden[i], true, out EditorToolWindowId id))
                    {
                        hidden.Add(id);
                    }
                }
            }

            HashSet<EditorToolWindowId> sidebarHidden = new HashSet<EditorToolWindowId>();
            if (state.SidebarHidden != null)
            {
                for (int i = 0; i < state.SidebarHidden.Count; i++)
                {
                    if (Enum.TryParse(state.SidebarHidden[i], true, out EditorToolWindowId id))
                    {
                        sidebarHidden.Add(id);
                    }
                }
            }

            _sidebarHidden.Clear();
            foreach (EditorToolWindowId id in Enum.GetValues<EditorToolWindowId>())
            {
                _visible[id] = !hidden.Contains(id) && !sidebarHidden.Contains(id);
                if (sidebarHidden.Contains(id))
                {
                    _sidebarHidden.Add(id);
                }
            }

            _restorePending.Clear();
            _focusPending.Clear();
            _observedRegions.Clear();
            _hasFocusedWindow = false;
            _layoutRequested = false;
            _resetSidebarRequested = false;
            ShowToolWindowNames = state.ShowToolWindowNames;
        }

        /// <summary>
        /// Appends the sidebar state using the specified ids
        /// </summary>
        /// <param name="ids">The ids</param>
        /// <param name="side">The side</param>
        /// <param name="section">The section</param>
        /// <param name="placed">The placed</param>
        private void AppendSidebarState(List<string> ids, EditorToolWindowSidebar side,
            EditorToolWindowSection section, HashSet<EditorToolWindowId> placed)
        {
            if (ids == null)
            {
                return;
            }

            for (int i = 0; i < ids.Count; i++)
            {
                if (!Enum.TryParse(ids[i], true, out EditorToolWindowId id) || !placed.Add(id))
                {
                    continue;
                }

                GetSidebarList(side).Add(id);
                _sections[id] = section;
            }
        }

        /// <summary>Restores startup project defaults: default sidebars and optional windows hidden.</summary>
        public void ResetToStartupDefaults()
        {
            ResetSidebarOrder();
            ShowToolWindowNames = false;
            foreach (EditorToolWindowId id in Enum.GetValues<EditorToolWindowId>())
            {
                _visible[id] = id != EditorToolWindowId.Metrics &&
                               id != EditorToolWindowId.Changes &&
                               id != EditorToolWindowId.History &&
                               id != EditorToolWindowId.Export;
            }

            _restorePending.Clear();
            _focusPending.Clear();
            _dockIds.Clear();
            _observedRegions.Clear();
            _sidebarHidden.Clear();
            _hasFocusedWindow = false;
            _layoutRequested = false;
            _resetSidebarRequested = false;
            ActiveLayout = EditorWorkspaceLayout.Default;
        }

        /// <summary>
        /// Ises the default left sidebar using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        private static bool IsDefaultLeftSidebar(EditorToolWindowId id)
        {
            for (int i = 0; i < DefaultLeftSidebar.Length; i++)
            {
                if (DefaultLeftSidebar[i] == id)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        ///     Marks every tool window visible without resetting dock positions.
        /// </summary>
        public void ShowAll()
        {
            _sidebarHidden.Clear();
            foreach (EditorToolWindowId id in Enum.GetValues<EditorToolWindowId>())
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
