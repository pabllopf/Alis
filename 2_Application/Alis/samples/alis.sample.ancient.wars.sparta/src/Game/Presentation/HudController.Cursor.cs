//  --------------------------------------------------------------------------
//  File:HudController.Cursor.cs
//  Alis Sample RTS - contextual cursor icon resolution and custom pointer drawing
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    /// The hud controller class
    /// </summary>
    public sealed partial class HudController
    {
        /// <summary>Maps a contextual cursor hint key to its action icon name.</summary>
        /// <param name="key">Localization key such as cursor.gather.</param>
        /// <returns>Icon name under ui_i_&lt;name&gt;.bmp, or empty for the default pointer.</returns>
        public static string CursorIconForKey(string key)
        {
            switch (key)
            {
                case "cursor.attack": return "attack";
                case "cursor.repair": return "repair";
                case "cursor.build": return "build";
                case "cursor.production": return "building";
                case "cursor.gather": return "axe";
                case "cursor.hunt": return "hunt";
                case "cursor.gold_hint": return "build";
                case "cursor.move": return "move";
                case "cursor.crew": return "worker";
                case "cursor.mount": return "mount";
                case "cursor.embark": return "embark";
                default: return string.Empty;
            }
        }

        /// <summary>
        ///     Draws the custom pointer arrow or, during gameplay only, a contextual helot action
        ///     icon at the pointer. Menus, HUD buttons, overlays and any UI region always keep the
        ///     default arrow pointer; region cursor icons are intentionally ignored.
        /// </summary>
        /// <param name="ui">Overlay batch drawn above the HUD.</param>
        /// <param name="frame">Per-frame pointer state.</param>
        private void DrawCursor(UiBatch ui, HudFrame frame)
        {
            CurrentCursorIcon = string.Empty;
            if (!frame.HasPointer)
            {
                return;
            }

            string icon = null;
            bool overUi = _pointerY <= HudTopHeight || _pointerY >= frame.ViewportHeight - HudBarHeight;
            if (!overUi)
            {
                for (int i = _regions.Count - 1; i >= 0; i--)
                {
                    Region region = _regions[i];
                    if (_pointerX >= region.X && _pointerX <= region.X + region.W &&
                        _pointerY >= region.Y && _pointerY <= region.Y + region.H)
                    {
                        overUi = true;
                        break;
                    }
                }
            }

            if (!overUi)
            {
                icon = _worldCursorIcon;
            }

            CurrentCursorIcon = icon ?? string.Empty;
            float px = MathF.Round(_pointerX);
            float py = MathF.Round(_pointerY);
            if (string.IsNullOrEmpty(CurrentCursorIcon))
            {
                DrawDefaultCursor(ui, px, py);
                return;
            }

            var image = UiAssets.Icon(CurrentCursorIcon);
            if (image == null)
            {
                DrawDefaultCursor(ui, px, py);
                return;
            }

            const float size = 22f;
            float x = px - size * 0.5f;
            float y = py - size * 0.5f;
            ui.Image(image, x + 1f, y + 1f, size, size, new Color(0, 0, 0, 125));
            ui.Image(image, x, y, size, size, new Color(255, 255, 255, 255));
        }

        /// <summary>Draws the transparent default arrow pointer with its hotspot at the pointer.</summary>
        /// <param name="ui">Overlay batch.</param>
        /// <param name="px">Rounded pointer X.</param>
        /// <param name="py">Rounded pointer Y.</param>
        private static void DrawDefaultCursor(UiBatch ui, float px, float py)
        {
            var arrow = UiAssets.Load("ui_cursor_arrow.bmp");
            if (arrow != null)
            {
                const float size = 20f;
                ui.Image(arrow, px - 1.5f, py - 1.25f, size, size);
                return;
            }

            ui.Rect(px, py, 2f, 12f, new Color(250, 242, 218, 255));
            ui.Rect(px, py, 7f, 2f, new Color(250, 242, 218, 255));
            ui.Rect(px + 2f, py + 2f, 2f, 7f, new Color(250, 242, 218, 255));
        }
    }
}
