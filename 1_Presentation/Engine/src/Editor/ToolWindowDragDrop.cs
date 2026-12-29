using System;
using System.Runtime.InteropServices;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     ImGui payload helpers used to drag tool window buttons between editor sidebars.
    /// </summary>
    internal static class ToolWindowDragDrop
    {
        /// <summary>
        /// The payload type
        /// </summary>
        internal const string PayloadType = "ALIS_TOOL_WINDOW";

        /// <summary>
        ///     Starts a drag source for the last ImGui item with the given tool window payload.
        /// </summary>
        internal static void BeginSource(EditorToolWindowId id, string displayName)
        {
            if (!ImGui.BeginDragDropSource())
            {
                return;
            }

            try
            {
                IntPtr data = Marshal.AllocHGlobal(sizeof(int));
                try
                {
                    Marshal.WriteInt32(data, (int) id);
                    ImGui.SetDragDropPayload(PayloadType, data, sizeof(int));
                }
                finally
                {
                    Marshal.FreeHGlobal(data);
                }

                if (!string.IsNullOrEmpty(displayName))
                {
                    ImGui.TextUnformatted(displayName);
                }
            }
            finally
            {
                ImGui.EndDragDropSource();
            }
        }

        /// <summary>
        ///     Checks whether the last ImGui item is the current tool-window drop target.
        /// </summary>
        internal static bool TryAcceptTarget(out EditorToolWindowId id, out bool delivery)
        {
            id = default;
            delivery = false;
            if (!ImGui.BeginDragDropTarget())
            {
                return false;
            }

            try
            {
                ImGuiPayload payload = ImGui.AcceptDragDropPayload(PayloadType,
                    ImGuiDragDropFlags.AcceptBeforeDelivery | ImGuiDragDropFlags.AcceptNoDrawDefaultRect);
                if (payload.Data == IntPtr.Zero || payload.DataSize < sizeof(int))
                {
                    return false;
                }

                int rawId = Marshal.ReadInt32(payload.Data);
                if (rawId < (int) EditorToolWindowId.Hierarchy || rawId > (int) EditorToolWindowId.Notifications)
                {
                    return false;
                }

                id = (EditorToolWindowId) rawId;
                delivery = payload.Delivery != 0;
                return true;
            }
            finally
            {
                ImGui.EndDragDropTarget();
            }
        }
    }
}
