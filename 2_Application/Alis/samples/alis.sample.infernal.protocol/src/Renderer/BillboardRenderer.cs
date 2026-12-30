// --------------------------------------------------------------------------
//  File: BillboardRenderer.cs
//  Alis: INFERNAL PROTOCOL - depth-sorted billboard drawing with per-column wall occlusion clipping
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The billboard renderer class
    /// </summary>
    public sealed class BillboardRenderer
    {
        /// <summary>
        /// Renders the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="items">The items</param>
        /// <param name="wallDepth">The wall depth</param>
        /// <param name="resolve">The resolve</param>
        public void Render(UiBatch ui, System.Collections.Generic.List<BillboardItem> items, float[] wallDepth,
            Func<string, Image> resolve)
        {
            if (ui == null || items == null || wallDepth == null) return;
            int columns = wallDepth.Length;
            for (int i = 0; i < items.Count; i++)
            {
                BillboardItem item = items[i];
                Image image = resolve != null ? resolve(item.Resource) : null;
                if (image == null || item.Width <= 0.1f || item.Height <= 0.1f || item.Tint.A == 0 || item.Alpha <= 0.001f) continue;
                float left = item.ScreenX;
                float right = left + item.Width;
                if (right <= 0f || left >= GameConfig.DesignWidth) continue;
                int colStart = GameConfig.ClampInt((int)Math.Floor(Math.Max(0f, left) / GameConfig.RayColumnWidth), 0, columns - 1);
                int colEnd = GameConfig.ClampInt((int)Math.Floor(Math.Min(GameConfig.DesignWidth - 0.001f, right) / GameConfig.RayColumnWidth), 0, columns - 1);
                bool inRun = false;
                int runStart = 0;
                for (int col = colStart; col <= colEnd + 1; col++)
                {
                    bool visible = false;
                    if (col <= colEnd)
                    {
                        float px0 = col * GameConfig.RayColumnWidth;
                        float px1 = px0 + GameConfig.RayColumnWidth;
                        bool overlaps = px1 > left && px0 < right;
                        visible = overlaps && item.Depth < wallDepth[col] + 0.04f;
                    }

                    if (visible && !inRun) { inRun = true; runStart = col; }
                    else if (!visible && inRun)
                    {
                        DrawRun(ui, image, item, runStart, col);
                        inRun = false;
                    }
                }
            }
        }

        /// <summary>
        /// Draws the run using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="image">The image</param>
        /// <param name="item">The item</param>
        /// <param name="startCol">The start col</param>
        /// <param name="endCol">The end col</param>
        private static void DrawRun(UiBatch ui, Image image, BillboardItem item, int startCol, int endCol)
        {
            if (endCol <= startCol) return;
            float destX = startCol * GameConfig.RayColumnWidth;
            float destW = (endCol - startCol) * GameConfig.RayColumnWidth;
            float u0 = (destX - item.ScreenX) / item.Width;
            float u1 = (destX + destW - item.ScreenX) / item.Width;
            u0 = GameConfig.Clamp(u0, 0f, 1f);
            u1 = GameConfig.Clamp(u1, 0f, 1f);
            if (u1 <= u0) return;
            float srcX = item.SourceX + u0 * item.SourceWidth;
            float srcW = (u1 - u0) * item.SourceWidth;
            if (srcW <= 0.01f) return;
            float top = Math.Max(-1600f, Math.Min(1600f, item.Top));
            float height = Math.Max(1f, Math.Min(3200f, item.Height));
            int alpha = GameConfig.ClampInt((int)(item.Alpha * item.Tint.A), 0, 255);
            if (alpha <= 0) return;
            Color tint = new Color(item.Tint.R, item.Tint.G, item.Tint.B, alpha);
            ui.ImageRegion(image, destX, top, destW + 0.4f, height, srcX, item.SourceY, srcW, item.SourceHeight, tint);
        }
    }
}
