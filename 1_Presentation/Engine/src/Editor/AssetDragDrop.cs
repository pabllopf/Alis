using System;
using System.Runtime.InteropServices;
using System.Text;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Editor
{
    /// <summary>
    ///     Shared ImGui payload helpers used to drag assets from the Asset Browser into the Scene View.
    /// </summary>
    internal static class AssetDragDrop
    {
        /// <summary>
        /// The payload type
        /// </summary>
        internal const string PayloadType = "ALIS_ASSET";

        /// <summary>Normalizes a project-relative or embedded asset path, rejecting traversal and rooted paths.</summary>
        internal static string NormalizePath(string path)
        {
            string normalized = (path ?? string.Empty).Trim().Replace('\\', '/');
            while (normalized.StartsWith("./", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(2);
            }

            if (normalized.Length == 0 || normalized[0] == '/' || normalized.IndexOf(':') >= 0 ||
                System.IO.Path.IsPathRooted(normalized))
            {
                return string.Empty;
            }

            string[] segments = normalized.Split('/');
            for (int i = 0; i < segments.Length; i++)
            {
                if (segments[i].Length == 0 || segments[i] == "." || segments[i] == "..")
                {
                    return string.Empty;
                }
            }

            return normalized;
        }

        /// <summary>Encodes an asset path into UTF-8 payload bytes.</summary>
        internal static byte[] EncodePayload(string relativePath)
        {
            string normalized = NormalizePath(relativePath);
            return normalized.Length == 0 ? Array.Empty<byte>() : Encoding.UTF8.GetBytes(normalized);
        }

        /// <summary>Decodes an asset path from UTF-8 payload bytes.</summary>
        internal static string DecodePayload(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
            {
                return string.Empty;
            }

            return NormalizePath(Encoding.UTF8.GetString(bytes));
        }

        /// <summary>
        ///     Starts an ImGui drag-drop source for the last item when an asset path is available.
        /// </summary>
        internal static bool BeginDragSource(string relativePath, string displayName)
        {
            string normalized = NormalizePath(relativePath);
            if (normalized.Length == 0 || !ImGui.BeginDragDropSource())
            {
                return false;
            }

            try
            {
                byte[] bytes = EncodePayload(normalized);
                IntPtr data = Marshal.AllocHGlobal(bytes.Length);
                try
                {
                    Marshal.Copy(bytes, 0, data, bytes.Length);
                    ImGui.SetDragDropPayload(PayloadType, data, (uint) bytes.Length);
                }
                finally
                {
                    Marshal.FreeHGlobal(data);
                }

                ImGui.TextUnformatted(string.IsNullOrWhiteSpace(displayName) ? normalized : displayName);
            }
            finally
            {
                ImGui.EndDragDropSource();
            }

            return true;
        }

        /// <summary>
        ///     Accepts an asset payload over the last ImGui item, reporting whether it is only
        ///     hovering (preview) or has been released (delivery).
        /// </summary>
        internal static bool TryAcceptDrop(out string relativePath, out bool delivery)
        {
            relativePath = string.Empty;
            delivery = false;
            if (!ImGui.BeginDragDropTarget())
            {
                return false;
            }

            try
            {
                ImGuiPayload payload = ImGui.AcceptDragDropPayload(
                    PayloadType,
                    ImGuiDragDropFlags.AcceptBeforeDelivery | ImGuiDragDropFlags.AcceptNoDrawDefaultRect);
                if (payload.Data == IntPtr.Zero || payload.DataSize <= 0)
                {
                    return false;
                }

                byte[] bytes = new byte[payload.DataSize];
                Marshal.Copy(payload.Data, bytes, 0, bytes.Length);
                relativePath = DecodePayload(bytes);
                delivery = payload.Delivery != 0;
                return relativePath.Length > 0;
            }
            finally
            {
                ImGui.EndDragDropTarget();
            }
        }

        /// <summary>
        ///     Accepts an asset payload and returns true only once it has been dropped.
        /// </summary>
        internal static bool TryAcceptDrop(out string relativePath)
        {
            if (!TryAcceptDrop(out relativePath, out bool delivery) || !delivery)
            {
                relativePath = string.Empty;
                return false;
            }

            return true;
        }
    }
}
