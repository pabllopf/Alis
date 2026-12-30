// --------------------------------------------------------------------------
//  File: FloorCeilingRenderer.cs
//  Alis: INFERNAL PROTOCOL - perspective floor and ceiling projection with textured sampled bands
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The floor ceiling renderer class
    /// </summary>
    public sealed class FloorCeilingRenderer
    {
        /// <summary>
        /// The lighting
        /// </summary>
        private readonly LightingRenderer _lighting;
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Image> _textureCache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes a new instance of the <see cref="FloorCeilingRenderer"/> class
        /// </summary>
        /// <param name="lighting">The lighting</param>
        public FloorCeilingRenderer(LightingRenderer lighting)
        {
            _lighting = lighting ?? new LightingRenderer();
        }

        /// <summary>
        /// Renders the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="game">The game</param>
        /// <param name="white">The white</param>
        /// <param name="resolve">The resolve</param>
        public void Render(UiBatch ui, InfernalGame game, Image white, Func<string, Image> resolve)
        {
            if (game == null || game.Level == null || game.Map == null || game.Player == null || white == null) return;
            PlayerController player = game.Player;
            WorldMap map = game.Map;
            LevelDefinition def = game.Level.Definition;
            float projection = Raycaster.ProjectionDistance();
            float horizon = player.HorizonY;
            float camZ = player.EyeZ;
            if (camZ <= 0.2f) return;
            float camCeiling = map.CeilingHeightAt(player.Position);
            float ceilingZ = Math.Max(camZ + 0.2f, camCeiling);
            Vec2 forward = player.Forward;
            Vec2 right = player.Right;
            const float rowStep = 4f;
            float centerX = GameConfig.DesignWidth * 0.5f;
            for (float y = 0f; y < GameConfig.DesignHeight; y += rowStep)
            {
                float sy = y + rowStep * 0.5f;
                bool ceiling = sy < horizon;
                float denom = ceiling ? horizon - sy : sy - horizon;
                if (denom <= 0.25f) continue;
                float rowDist = ceiling ? (ceilingZ - camZ) * projection / denom : camZ * projection / denom;
                if (rowDist <= 0.1f || rowDist > 80f) continue;
                int segments = rowDist < 6f ? 26 : rowDist < 12f ? 18 : rowDist < 22f ? 12 : 8;
                float segWidth = GameConfig.DesignWidth / segments;
                float zSample = ceiling ? ceilingZ : 0f;
                for (int seg = 0; seg < segments; seg++)
                {
                    float screenX = seg * segWidth + segWidth * 0.5f;
                    float lateral = (screenX - centerX) / projection * rowDist;
                    Vec2 world = player.Position + forward * rowDist + right * lateral;
                    MapCell cell = map.GetCellAt(world);
                    FloorMaterial floorMat = cell.Floor;
                    CeilingMaterial ceilMat = cell.Ceiling;
                    Color32 sample = ceiling ? SampleTexture(resolve, MaterialDatabase.CeilingTexture(ceilMat), world) :
                        SampleTexture(resolve, MaterialDatabase.FloorTexture(floorMat), world);
                    LightingSample light = _lighting.Sample(def, map, game.Effects, game.Time, world, zSample);
                    Color color = LightingRenderer.ShadeSample(sample, light, rowDist, 0.02f);
                    ui.Image(white, seg * segWidth, y, segWidth + 0.6f, rowStep + 0.5f, color);
                }
            }

            _ = camZ;
        }

        /// <summary>
        /// Samples the texture using the specified resolve
        /// </summary>
        /// <param name="resolve">The resolve</param>
        /// <param name="resource">The resource</param>
        /// <param name="world">The world</param>
        /// <returns>The color 32</returns>
        private Color32 SampleTexture(Func<string, Image> resolve, string resource, Vec2 world)
        {
            Image tex = ResolveTexture(resolve, resource);
            if (tex == null || tex.Data == null || tex.Width <= 0 || tex.Height <= 0)
            {
                return new Color32(42, 40, 46);
            }

            float u = world.X - (float)Math.Floor(world.X);
            float v = world.Y - (float)Math.Floor(world.Y);
            int tx = GameConfig.ClampInt((int)(u * tex.Width), 0, tex.Width - 1);
            int ty = GameConfig.ClampInt((int)(v * tex.Height), 0, tex.Height - 1);
            int idx = (ty * tex.Width + tx) * 4;
            if (idx + 3 >= tex.Data.Length) return new Color32(42, 40, 46);
            return new Color32(tex.Data[idx], tex.Data[idx + 1], tex.Data[idx + 2], 255);
        }

        /// <summary>
        /// Resolves the texture using the specified resolve
        /// </summary>
        /// <param name="resolve">The resolve</param>
        /// <param name="resource">The resource</param>
        /// <returns>The image</returns>
        private Image ResolveTexture(Func<string, Image> resolve, string resource)
        {
            if (_textureCache.TryGetValue(resource, out Image cached)) return cached;
            Image image = resolve != null ? resolve(resource) : null;
            _textureCache[resource] = image;
            return image;
        }
    }
}
