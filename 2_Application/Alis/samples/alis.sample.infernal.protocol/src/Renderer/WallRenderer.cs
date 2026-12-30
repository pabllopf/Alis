// --------------------------------------------------------------------------
//  File: WallRenderer.cs
//  Alis: INFERNAL PROTOCOL - raycast wall columns with texture slices, materials and dynamic lighting
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The wall renderer class
    /// </summary>
    public sealed class WallRenderer
    {
        /// <summary>
        /// The lighting
        /// </summary>
        private readonly LightingRenderer _lighting;

        /// <summary>
        /// Initializes a new instance of the <see cref="WallRenderer"/> class
        /// </summary>
        /// <param name="lighting">The lighting</param>
        public WallRenderer(LightingRenderer lighting)
        {
            _lighting = lighting ?? new LightingRenderer();
        }

        /// <summary>
        /// Renders the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="game">The game</param>
        /// <param name="resolve">The resolve</param>
        /// <param name="wallDepth">The wall depth</param>
        public void Render(UiBatch ui, InfernalGame game, Func<string, Image> resolve, float[] wallDepth)
        {
            if (game == null || game.Level == null || game.Map == null || game.Player == null) return;
            PlayerController player = game.Player;
            WorldMap map = game.Map;
            LevelDefinition def = game.Level.Definition;
            float projection = Raycaster.ProjectionDistance();
            float horizon = player.HorizonY;
            float camZ = player.EyeZ;
            int columns = GameConfig.RayColumnCount;
            float[] imageWidths = new float[columns];
            _ = imageWidths;
            for (int col = 0; col < columns; col++)
            {
                RayTraceHit hit = Raycaster.CastColumn(map, player.Position, player.Yaw, col, columns);
                wallDepth[col] = hit.Hit ? hit.Distance : 100000f;
                if (!hit.Hit || hit.Distance <= 0.03f) continue;
                Image tex = resolve != null ? resolve(MaterialDatabase.WallTexture(hit.Material)) : null;
                if (tex == null || tex.Width <= 0 || tex.Height <= 0) continue;
                MapCell cell = map.GetCellOrNull(hit.CellX, hit.CellY);
                float ceilH = cell != null ? cell.CeilingHeight : def.CeilingHeight;
                float floorH = cell != null ? cell.FloorHeight : 0f;
                float top = horizon - (ceilH - camZ) * projection / hit.Distance;
                float bottom = horizon + (camZ - floorH) * projection / hit.Distance;
                if (bottom <= 0f || top >= GameConfig.DesignHeight) continue;
                float visibleTop = Math.Max(0f, top);
                float visibleBottom = Math.Min(GameConfig.DesignHeight, bottom);
                float visibleHeight = visibleBottom - visibleTop;
                if (visibleHeight <= 0.1f) continue;
                float totalHeight = Math.Max(0.001f, bottom - top);
                float srcY = (visibleTop - top) / totalHeight * tex.Height;
                float srcH = visibleHeight / totalHeight * tex.Height;
                srcY = GameConfig.Clamp(srcY, 0f, tex.Height - 1f);
                srcH = GameConfig.Clamp(srcH, 1f, tex.Height - srcY);
                float srcX = GameConfig.Clamp(hit.WallU * tex.Width, 0f, tex.Width - 1.5f);
                float srcW = Math.Min(2f, tex.Width - srcX);
                LightingSample light = _lighting.Sample(def, map, game.Effects, game.Time, hit.Point, 1.25f);
                Color tint = LightingRenderer.ToTint(light, hit.Distance, hit.Side == 0 ? 0.86f : 0.68f);
                ui.ImageRegion(tex, col * GameConfig.RayColumnWidth, visibleTop, GameConfig.RayColumnWidth + 0.45f, visibleHeight,
                    srcX, srcY, srcW, srcH, tint);
            }
        }
    }
}
