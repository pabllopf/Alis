using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

using Alis.Core.Aspect.Data.Localization;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Dedicated integrated video player tool window.
    /// </summary>
    public class VideoPlayerWindow : IWindow
    {
        /// <summary>
        ///     The video player window title.
        /// </summary>
        public static string WindowName => $"{FontAwesome5.Film} {Loc.T("Video Player")}###VideoPlayerWindow";

        /// <summary>
        ///     Window flags.
        /// </summary>
        internal readonly ImGuiWindowFlags flags = ImGuiWindowFlags.NoCollapse;

        /// <summary>
        /// The view
        /// </summary>
        private readonly AssetPreviewView _view;

        /// <summary>
        ///     Initializes a new instance of the <see cref="VideoPlayerWindow" /> class.
        /// </summary>
        public VideoPlayerWindow(SpaceWork spaceWork)
        {
            SpaceWork = spaceWork;
            _view = new AssetPreviewView(spaceWork);
        }

        /// <summary>Gets the owning space work.</summary>
        public SpaceWork SpaceWork { get; }

        /// <summary>Initializes this instance.</summary>
        public void Initialize()
        {
        }

        /// <summary>Starts this instance.</summary>
        public void Start()
        {
        }

        /// <summary>Renders the dedicated video player window.</summary>
        public void Render()
        {
            bool open = ImGui.Begin(WindowName, flags);
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.VideoPlayer);
            if (open)
            {
                _view.RenderVideoPanel();
            }

            ImGui.End();
        }
    }
}
