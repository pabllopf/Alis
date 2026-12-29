using System;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Shared viewport-space geometry for the editor chrome (top rows, sidebars, dock area and
    ///     status bar). All windows derive their bounds from this single calculation so native
    ///     macOS windowed mode, macOS in-window fullscreen and Windows/Linux layouts stay aligned.
    /// </summary>
    internal readonly struct EditorChromeLayout
    {
        /// <summary>Horizontal gap between the viewport edges/sidebars and the dockspace.</summary>
        public const float DockWindowPadding = 8f;

        /// <summary>Vertical gap kept above the bottom status bar.</summary>
        public const float BottomGap = 4f;

        /// <summary>Top inset used by the native macOS windowed sidebar strips.</summary>
        public const float NativeSidebarTop = 40f;

        /// <summary>Small top inset used by in-window sidebar strips below the two top rows.</summary>
        public const float InWindowSidebarInset = 6f;

        /// <summary>Initializes a new chrome layout snapshot.</summary>
        public EditorChromeLayout(Vector2F workPos, Vector2F workSize, bool useNativeMacMenuLayout,
            float topRowsHeight, float sidebarWidth)
        {
            WorkPos = workPos;
            WorkSize = new Vector2F(MathF.Max(1f, workSize.X), MathF.Max(1f, workSize.Y));
            UseNativeMacMenuLayout = useNativeMacMenuLayout;
            SidebarWidth = MathF.Max(1f, sidebarWidth);
            TopOffset = useNativeMacMenuLayout ? 0f : MathF.Max(0f, topRowsHeight);

            float bottomLimit = WorkPos.Y + WorkSize.Y - EditorTheme.StatusBarHeight - BottomGap;
            float dockHeight = MathF.Max(1f, bottomLimit - (WorkPos.Y + TopOffset));
            DockWindowPos = new Vector2F(WorkPos.X + SidebarWidth, WorkPos.Y + TopOffset);
            DockWindowSize = new Vector2F(MathF.Max(1f, WorkSize.X - (SidebarWidth * 2f)), dockHeight);
            DockContentSize = new Vector2F(
                MathF.Max(1f, DockWindowSize.X - (DockWindowPadding * 2f)),
                MathF.Max(1f, DockWindowSize.Y - (DockWindowPadding * 2f)));

            float sidebarTop = WorkPos.Y + (useNativeMacMenuLayout ? NativeSidebarTop : TopOffset + InWindowSidebarInset);
            float sidebarHeight = MathF.Max(1f, bottomLimit - sidebarTop);
            LeftSidebarPos = new Vector2F(WorkPos.X, sidebarTop);
            RightSidebarPos = new Vector2F(WorkPos.X + WorkSize.X - SidebarWidth, sidebarTop);
            SidebarSize = new Vector2F(SidebarWidth, sidebarHeight);
        }

        /// <summary>Gets the main viewport work-area origin.</summary>
        public Vector2F WorkPos { get; }

        /// <summary>Gets the main viewport work-area size.</summary>
        public Vector2F WorkSize { get; }

        /// <summary>Gets whether the native macOS windowed menu layout is active.</summary>
        public bool UseNativeMacMenuLayout { get; }

        /// <summary>Gets the combined height of in-window menu and control rows below the viewport top.</summary>
        public float TopOffset { get; }

        /// <summary>Gets the width of each sidebar strip.</summary>
        public float SidebarWidth { get; }

        /// <summary>Gets the top-left position of the dockspace host window.</summary>
        public Vector2F DockWindowPos { get; }

        /// <summary>Gets the size of the dockspace host window.</summary>
        public Vector2F DockWindowSize { get; }

        /// <summary>Gets the content size inside the default window padding of the dockspace host.</summary>
        public Vector2F DockContentSize { get; }

        /// <summary>Gets the top-left position of the left sidebar strip.</summary>
        public Vector2F LeftSidebarPos { get; }

        /// <summary>Gets the top-left position of the right sidebar strip.</summary>
        public Vector2F RightSidebarPos { get; }

        /// <summary>Gets the size shared by both sidebar strips.</summary>
        public Vector2F SidebarSize { get; }

        /// <summary>Gets the top edge of the bottom status bar.</summary>
        public float StatusBarTop => WorkPos.Y + WorkSize.Y - EditorTheme.StatusBarHeight - BottomGap;

        /// <summary>Returns the viewport work-area origin with a fallback to the viewport origin.</summary>
        public static Vector2F GetWorkPos(ImGuiViewportPtr viewport)
        {
            if (viewport.NativePtr == IntPtr.Zero)
            {
                return Vector2F.Zero;
            }

            Vector2F pos = viewport.Pos;
            Vector2F workPos = viewport.WorkPos;
            return workPos.X == 0f && workPos.Y == 0f && (pos.X != 0f || pos.Y != 0f) ? pos : workPos;
        }

        /// <summary>Returns the viewport work-area size with a fallback to the viewport size.</summary>
        public static Vector2F GetWorkSize(ImGuiViewportPtr viewport)
        {
            if (viewport.NativePtr == IntPtr.Zero)
            {
                return new Vector2F(1f, 1f);
            }

            Vector2F workSize = viewport.WorkSize;
            if (workSize.X > 0f && workSize.Y > 0f)
            {
                return workSize;
            }

            Vector2F size = viewport.Size;
            return new Vector2F(MathF.Max(1f, size.X), MathF.Max(1f, size.Y));
        }

        /// <summary>Calculates the chrome layout for a viewport.</summary>
        public static EditorChromeLayout Calculate(ImGuiViewportPtr viewport, bool useNativeMacMenuLayout,
            float topRowsHeight, float sidebarWidth)
        {
            return new EditorChromeLayout(GetWorkPos(viewport), GetWorkSize(viewport), useNativeMacMenuLayout,
                topRowsHeight, sidebarWidth);
        }
    }
}
