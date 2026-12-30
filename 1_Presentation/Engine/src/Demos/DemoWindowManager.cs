using System;

namespace Alis.App.Engine.Demos
{
    /// <summary>Identifies one optional demo window exposed in the Window → Demos menu.</summary>
    public enum DemoWindowId
    {
        /// <summary>The icon gallery demo window.</summary>
        IconDemo,

        /// <summary>The native Dear ImGui demo window.</summary>
        ImGuiDemo,

        /// <summary>The ImPlot demo and simple plot windows.</summary>
        ImPlotDemo,

        /// <summary>The ImNodes node editor demo window.</summary>
        NodeEditorDemo,

        /// <summary>The ImGuizmo transform demo window.</summary>
        ImGuizmoDemo
    }

    /// <summary>Implement for demo windows that can be opened and closed on demand.</summary>
    public interface IDemoWindow : IDemo
    {
        /// <summary>Gets whether the demo window is currently open.</summary>
        bool IsOpen { get; }

        /// <summary>Opens and focuses the demo window.</summary>
        void Open();

        /// <summary>Closes the demo window.</summary>
        void Close();

        /// <summary>Toggles the demo window visibility.</summary>
        void Toggle();
    }

    /// <summary>
    ///     Tracks optional ImGui sample/demo windows separately from production editor tool
    ///     windows. Every demo starts closed and is opened only from the Window → Demos menu.
    /// </summary>
    public sealed class DemoWindowManager
    {
        /// <summary>
        /// The icon demo
        /// </summary>
        private readonly IconDemo _iconDemo;
        /// <summary>
        /// The im gui demo
        /// </summary>
        private readonly ImGuiDemo _imGuiDemo;
        /// <summary>
        /// The im plot demo
        /// </summary>
        private readonly ImPlotDemo _imPlotDemo;
        /// <summary>
        /// The node demo
        /// </summary>
        private readonly ImNodeDemo _nodeDemo;
        /// <summary>
        /// The im guizmo demo
        /// </summary>
        private readonly ImGuizmoDemo _imGuizmoDemo;

        /// <summary>Initializes the manager over the shared demo instances.</summary>
        public DemoWindowManager(IconDemo iconDemo, ImGuiDemo imGuiDemo, ImPlotDemo imPlotDemo,
            ImNodeDemo nodeDemo, ImGuizmoDemo imGuizmoDemo)
        {
            _iconDemo = iconDemo ?? throw new ArgumentNullException(nameof(iconDemo));
            _imGuiDemo = imGuiDemo ?? throw new ArgumentNullException(nameof(imGuiDemo));
            _imPlotDemo = imPlotDemo ?? throw new ArgumentNullException(nameof(imPlotDemo));
            _nodeDemo = nodeDemo ?? throw new ArgumentNullException(nameof(nodeDemo));
            _imGuizmoDemo = imGuizmoDemo ?? throw new ArgumentNullException(nameof(imGuizmoDemo));
        }

        /// <summary>Gets whether any demo window is currently open.</summary>
        public bool IsAnyOpen => _iconDemo.IsOpen || _imGuiDemo.IsOpen || _imPlotDemo.IsOpen ||
                                 _nodeDemo.IsOpen || _imGuizmoDemo.IsOpen;

        /// <summary>Gets whether a specific demo window is open.</summary>
        public bool IsOpen(DemoWindowId id) => GetDemo(id).IsOpen;

        /// <summary>Gets the demo implementation for a descriptor identifier.</summary>
        public IDemoWindow GetDemo(DemoWindowId id)
        {
            switch (id)
            {
                case DemoWindowId.IconDemo:
                    return _iconDemo;
                case DemoWindowId.ImGuiDemo:
                    return _imGuiDemo;
                case DemoWindowId.ImPlotDemo:
                    return _imPlotDemo;
                case DemoWindowId.NodeEditorDemo:
                    return _nodeDemo;
                case DemoWindowId.ImGuizmoDemo:
                    return _imGuizmoDemo;
                default:
                    throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown demo window.");
            }
        }

        /// <summary>Opens and focuses a demo window.</summary>
        public void Open(DemoWindowId id) => GetDemo(id).Open();

        /// <summary>Closes a demo window.</summary>
        public void Close(DemoWindowId id) => GetDemo(id).Close();

        /// <summary>Toggles a demo window.</summary>
        public void Toggle(DemoWindowId id) => GetDemo(id).Toggle();

        /// <summary>Closes every demo window.</summary>
        public void CloseAll()
        {
            _iconDemo.Close();
            _imGuiDemo.Close();
            _imPlotDemo.Close();
            _nodeDemo.Close();
            _imGuizmoDemo.Close();
        }
    }
}
