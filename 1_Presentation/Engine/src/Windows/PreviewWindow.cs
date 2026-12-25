using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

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
        public static readonly string WindowName = $"{FontAwesome5.FileImage} Preview";

        /// <summary>
        ///     Window flags.
        /// </summary>
        internal readonly ImGuiWindowFlags flags = ImGuiWindowFlags.NoCollapse;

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
            if (open)
            {
                _view.RenderImagePanel();
            }

            ImGui.End();
        }
    }
}
