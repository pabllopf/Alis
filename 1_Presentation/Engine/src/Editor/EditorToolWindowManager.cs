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
    ///     Rider-style tool window visibility, focus and dock restoration state for the editor.
    /// </summary>
    public sealed class EditorToolWindowManager
    {
        private readonly Dictionary<EditorToolWindowId, bool> _visible = new Dictionary<EditorToolWindowId, bool>();
        private readonly Dictionary<EditorToolWindowId, string> _windowNames = new Dictionary<EditorToolWindowId, string>();
        private readonly Dictionary<EditorToolWindowId, uint> _dockIds = new Dictionary<EditorToolWindowId, uint>();
        private readonly HashSet<EditorToolWindowId> _restorePending = new HashSet<EditorToolWindowId>();
        private readonly HashSet<EditorToolWindowId> _focusPending = new HashSet<EditorToolWindowId>();
        private bool _resetLayoutRequested;

        /// <summary>
        ///     Initializes every tool window as visible.
        /// </summary>
        public EditorToolWindowManager()
        {
            foreach (EditorToolWindowId id in Enum.GetValues(typeof(EditorToolWindowId)))
            {
                _visible[id] = true;
            }
        }

        /// <summary>
        ///     Gets whether the tool window is currently open.
        /// </summary>
        public bool IsVisible(EditorToolWindowId id) => !_visible.TryGetValue(id, out bool visible) || visible;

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
        ///     Requests a full reset of the default dock layout and visibility state.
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
