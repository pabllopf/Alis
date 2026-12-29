using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

using Alis.Core.Aspect.Data.Localization;

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Dedicated image and sprite-sheet preview tool window.
    /// </summary>
    public class PreviewWindow : IWindow
    {
        /// <summary>
        ///     The preview window title.
        /// </summary>
        public static string WindowName => $"{FontAwesome5.FileImage} {Loc.T("Preview")}###PreviewWindow";

        /// <summary>
        ///     Window flags.
        /// </summary>
        internal readonly ImGuiWindowFlags flags = ImGuiWindowFlags.NoCollapse;

        /// <summary>
        /// The view
        /// </summary>
        private readonly AssetPreviewView _view;

        /// <summary>
        ///     Initializes a new instance of the <see cref="PreviewWindow" /> class.
        /// </summary>
        public PreviewWindow(SpaceWork spaceWork)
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

        /// <summary>Renders the dedicated image/sprite preview window.</summary>
        public void Render()
        {
            bool open = ImGui.Begin(WindowName, flags);
            EditorUi.ObserveToolWindowBounds(SpaceWork, EditorToolWindowId.Preview);
            if (open)
            {
                _view.RenderImagePanel();
            }

            ImGui.End();
        }
    }
}
