// --------------------------------------------------------------------------
//  File: CityDirector.World.cs
//  Alis: METROPOLIS - CITY ARCHITECT - isometric terrain, buildings, traffic, agents and info layers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.CityBuilder
{
    /// <summary>
    /// The city director class
    /// </summary>
    public sealed partial class CityDirector
    {
        /// <summary>
        /// The render entry class
        /// </summary>
        private sealed class RenderEntry
        {
            /// <summary>
            /// The depth
            /// </summary>
            public float Depth;
            /// <summary>
            /// The building
            /// </summary>
            public Building Building;
            /// <summary>
            /// The vehicle
            /// </summary>
            public Vehicle Vehicle;
            /// <summary>
            /// The agent
            /// </summary>
            public CitizenAgent Agent;
        }

        /// <summary>
        /// The render entry
        /// </summary>
        private readonly List<RenderEntry> _renderEntries = new List<RenderEntry>();

        /// <summary>
        /// Projects the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The vector</returns>
        private Vector2F Project(Vector2F world)
        {
            return _game.Camera.WorldToScreen(world);
        }

        /// <summary>
        /// Gets the value of the zoom
        /// </summary>
        private float Zoom => _game.Camera.Zoom;

        /// <summary>
        /// Draws the world using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWorld(UiBatch ui)
        {
            CityMap map = _game.Map;
            if (map == null)
            {
                ui.Rect(0f, 0f, CityConfig.DesignWidth, CityConfig.DesignHeight, new Color(12, 22, 30, 255));
                return;
            }

            ui.Rect(0f, 0f, CityConfig.DesignWidth, CityConfig.DesignHeight, new Color(24, 42, 46, 255));
            DrawTerrain(ui, map);
            DrawZoneAndInfoOverlays(ui, map);
            DrawNetworkOverlay(ui);
            DrawRenderQueue(ui);
            DrawParticles(ui);
            DrawPlacementPreview(ui);
            DrawSelectionOutline(ui);
            DrawDebugWorld(ui, map);
            DrawLightingAndWeather(ui);
        }

        /// <summary>
        /// Ises the screen visible using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="margin">The margin</param>
        /// <returns>The bool</returns>
        private bool IsScreenVisible(Vector2F world, float margin = 120f)
        {
            Vector2F s = Project(world);
            float m = margin * Zoom;
            return s.X >= -m && s.X <= CityConfig.DesignWidth + m && s.Y >= -m && s.Y <= CityConfig.DesignHeight + m;
        }

        /// <summary>
        /// Draws the terrain using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="map">The map</param>
        private void DrawTerrain(UiBatch ui, CityMap map)
        {
            int width = map.Width;
            int height = map.Height;
            float zoom = Zoom;
            float tileW = CityConfig.TileWidth * zoom;
            float tileH = CityConfig.TileHeight * zoom;
            for (int sum = 0; sum <= width + height - 2; sum++)
            {
                int xMin = Math.Max(0, sum - (height - 1));
                int xMax = Math.Min(width - 1, sum);
                for (int x = xMin; x <= xMax; x++)
                {
                    int y = sum - x;
                    CityCell cell = map.GetCell(x, y);
                    Vector2F center = IsoMath.GridToWorld(x, y);
                    if (!IsScreenVisible(center, 80f))
                    {
                        continue;
                    }

                    Vector2F screen = Project(center);
                    string resource;
                    if (cell.Road != RoadType.None)
                    {
                        resource = _game.Roads.GetRoadSprite(x, y);
                    }
                    else
                    {
                        resource = "Terrain/" + cell.Terrain.ToString().ToLowerInvariant() + ".bmp";
                    }

                    Image tile = GetImage(resource);
                    Color tint = new Color(255, 255, 255, 255);
                    if (cell.Terrain == TerrainType.Water && cell.Road == RoadType.None)
                    {
                        float shimmer = 0.92f + 0.08f * (float)Math.Sin(_time * 1.8f + x * 0.6f + y * 0.4f);
                        tint = new Color((int)(210 * shimmer), (int)(232 * shimmer), 255, 255);
                    }

                    if (tile != null)
                    {
                        ui.Image(tile, screen.X - tileW * 0.5f, screen.Y - tileH * 0.5f, tileW, tileH, tint);
                    }
                    else
                    {
                        ui.Rect(screen.X - tileW * 0.5f, screen.Y - tileH * 0.5f, tileW, tileH,
                            TerrainFallbackColor(cell.Terrain));
                    }
                }
            }
        }

        /// <summary>
        /// Terrains the fallback color using the specified terrain
        /// </summary>
        /// <param name="terrain">The terrain</param>
        /// <returns>The color</returns>
        private static Color TerrainFallbackColor(TerrainType terrain)
        {
            switch (terrain)
            {
                case TerrainType.Dirt: return new Color(126, 102, 72, 255);
                case TerrainType.Sand: return new Color(198, 178, 124, 255);
                case TerrainType.Water: return new Color(54, 108, 156, 255);
                case TerrainType.Rock: return new Color(108, 108, 116, 255);
                case TerrainType.Forest: return new Color(42, 96, 58, 255);
                case TerrainType.Road: return new Color(78, 80, 90, 255);
                case TerrainType.Sidewalk: return new Color(166, 160, 148, 255);
                default: return new Color(84, 134, 76, 255);
            }
        }

        /// <summary>
        /// Draws the zone and info overlays using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="map">The map</param>
        private void DrawZoneAndInfoOverlays(UiBatch ui, CityMap map)
        {
            Image highlight = GetImage("Effects/tile_highlight.bmp");
            if (highlight == null)
            {
                return;
            }

            float tileW = CityConfig.TileWidth * Zoom;
            float tileH = CityConfig.TileHeight * Zoom;
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    CityCell cell = map.GetCell(x, y);
                    Vector2F center = IsoMath.GridToWorld(x, y);
                    if (!IsScreenVisible(center, 60f))
                    {
                        continue;
                    }

                    Color? overlay = null;
                    if (_game.CurrentInfoLayer == InfoLayer.Normal)
                    {
                        if (cell.Zone != ZoneType.None && !cell.Occupied)
                        {
                            overlay = ZoneTint(cell.Zone, _game.Debug != null && _game.Debug.Enabled &&
                                                         _game.Debug.IsEnabled(DebugOverlayFlag.Zones) ? (byte)145 : (byte)70);
                        }
                    }
                    else
                    {
                        overlay = GetInfoLayerTint(x, y, cell);
                    }

                    if (!overlay.HasValue)
                    {
                        continue;
                    }

                    Vector2F screen = Project(center);
                    ui.Image(highlight, screen.X - tileW * 0.5f, screen.Y - tileH * 0.5f, tileW, tileH,
                        overlay.Value);
                }
            }
        }

        /// <summary>
        /// Gets the info layer tint using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="cell">The cell</param>
        /// <returns>The color</returns>
        private Color? GetInfoLayerTint(int x, int y, CityCell cell)
        {
            switch (_game.CurrentInfoLayer)
            {
                case InfoLayer.Electricity:
                    if (cell.Occupied)
                    {
                        Building b = _game.Buildings.Get(cell.BuildingId);
                        if (b != null)
                        {
                            if (b.PowerState == PowerState.Powered) return new Color(96, 244, 166, 110);
                            if (b.PowerState == PowerState.Overloaded) return new Color(255, 206, 82, 120);
                            if (b.PowerState == PowerState.Unpowered) return new Color(255, 88, 78, 125);
                        }
                    }

                    return null;
                case InfoLayer.Water:
                    if (cell.Occupied)
                    {
                        Building b = _game.Buildings.Get(cell.BuildingId);
                        if (b != null)
                        {
                            if (b.WaterState == WaterState.Connected) return new Color(82, 198, 255, 110);
                            if (b.WaterState == WaterState.LowSupply) return new Color(255, 208, 86, 120);
                            if (b.WaterState == WaterState.NoWater || b.WaterState == WaterState.Disconnected)
                                return new Color(248, 92, 108, 120);
                        }
                    }

                    return null;
                case InfoLayer.Traffic:
                    if (cell.Road != RoadType.None)
                    {
                        switch (cell.Traffic)
                        {
                            case TrafficLevel.Jammed: return new Color(245, 58, 66, 165);
                            case TrafficLevel.High: return new Color(246, 146, 56, 145);
                            case TrafficLevel.Medium: return new Color(246, 220, 86, 120);
                            default: return new Color(96, 224, 132, 90);
                        }
                    }

                    return null;
                case InfoLayer.Pollution:
                    float pollution = _game.Pollution.GetCombined(x, y);
                    if (pollution < 3f) return new Color(52, 150, 88, 40);
                    float ratio = CityConfig.Clamp(pollution / 80f, 0f, 1f);
                    return new Color(230, (int)(176 * (1f - ratio) + 50), 48, (int)(60 + ratio * 130f));
                case InfoLayer.Happiness:
                    DistrictData d = _game.Happiness.GetDistrict(x, y);
                    if (d != null)
                    {
                        float h = CityConfig.Clamp(d.Happiness / 100f, 0f, 1f);
                        return new Color((int)(244 * (1f - h) + 80 * h), (int)(96 + 142 * h), 96, 82);
                    }

                    return null;
                case InfoLayer.Security:
                {
                    float coverage = _game.Police.GetCoverageAt(_game.Map, x, y);
                    return coverage > 0.01f ? new Color(86, 132, 244, (int)(50 + coverage * 130f)) : null;
                }
                case InfoLayer.Health:
                {
                    float coverage = _game.Healthcare.GetCoverageAt(_game.Map, x, y);
                    return coverage > 0.01f ? new Color(246, 100, 152, (int)(50 + coverage * 130f)) : null;
                }
                case InfoLayer.Education:
                {
                    float coverage = _game.Education.GetCoverageAt(_game.Map, x, y);
                    return coverage > 0.01f ? new Color(246, 180, 78, (int)(50 + coverage * 130f)) : null;
                }
                default:
                    return null;
            }
        }

        /// <summary>
        /// Zones the tint using the specified zone
        /// </summary>
        /// <param name="zone">The zone</param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color ZoneTint(ZoneType zone, byte alpha)
        {
            switch (zone)
            {
                case ZoneType.Residential: return new Color(92, 224, 140, (int)alpha);
                case ZoneType.Commercial: return new Color(92, 176, 246, (int)alpha);
                case ZoneType.Industrial: return new Color(246, 198, 82, (int)alpha);
                default: return new Color(255, 255, 255, (int)alpha);
            }
        }

        /// <summary>
        /// Draws the network overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawNetworkOverlay(UiBatch ui)
        {
            bool showPower = _game.CurrentInfoLayer == InfoLayer.Electricity ||
                             (_game.Debug.Enabled && _game.Debug.IsEnabled(DebugOverlayFlag.PowerNetwork));
            bool showWater = _game.CurrentInfoLayer == InfoLayer.Water ||
                             (_game.Debug.Enabled && _game.Debug.IsEnabled(DebugOverlayFlag.WaterNetwork));
            if (showPower)
            {
                IReadOnlyList<PowerLink> links = _game.Electricity.Links;
                for (int i = 0; i < links.Count; i++)
                {
                    Vector2F a = Project(links[i].From);
                    Vector2F b = Project(links[i].To);
                    ui.Line(a.X, a.Y, b.X, b.Y, 1.8f * Zoom,
                        links[i].Energized ? new Color(255, 226, 104, 180) : new Color(140, 146, 158, 110));
                }

                IReadOnlyList<PowerNode> nodes = _game.Electricity.Nodes;
                for (int i = 0; i < nodes.Count; i++)
                {
                    Vector2F p = Project(nodes[i].Position);
                    ui.Outline(p.X - 7f, p.Y - 7f, 14f, 14f, 1.5f,
                        nodes[i].Energized ? new Color(255, 236, 128, 240) : new Color(164, 104, 104, 200));
                }
            }

            if (showWater)
            {
                IReadOnlyList<WaterLink> links = _game.Water.Links;
                for (int i = 0; i < links.Count; i++)
                {
                    Vector2F a = Project(links[i].From);
                    Vector2F b = Project(links[i].To);
                    ui.Line(a.X, a.Y, b.X, b.Y, 2f * Zoom,
                        links[i].Active ? new Color(86, 196, 255, 190) : new Color(112, 128, 146, 110));
                }
            }
        }

        /// <summary>
        /// Draws the render queue using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawRenderQueue(UiBatch ui)
        {
            _renderEntries.Clear();
            for (int i = 0; i < _game.Buildings.Count; i++)
            {
                Building b = _game.Buildings.Buildings[i];
                if (!IsScreenVisible(b.CenterWorld, 200f))
                {
                    continue;
                }

                _renderEntries.Add(new RenderEntry
                {
                    Building = b,
                    Depth = b.OriginX + b.OriginY + b.Width + b.Height - 1 + 0.25f
                });
            }

            for (int i = 0; i < _game.Traffic.Vehicles.Count; i++)
            {
                Vehicle v = _game.Traffic.Vehicles[i];
                if (!v.Active || !IsScreenVisible(v.Position, 100f))
                {
                    continue;
                }

                GridPos cell = v.CurrentCell;
                _renderEntries.Add(new RenderEntry
                {
                    Vehicle = v,
                    Depth = cell.IsValid ? cell.X + cell.Y + 0.75f + v.SegmentProgress * 0.1f : 0f
                });
            }

            for (int i = 0; i < _game.Population.Agents.Count; i++)
            {
                CitizenAgent agent = _game.Population.Agents[i];
                if (!agent.Active || !IsScreenVisible(agent.Position, 80f))
                {
                    continue;
                }

                GridPos cell = agent.CurrentCell;
                _renderEntries.Add(new RenderEntry
                {
                    Agent = agent,
                    Depth = cell.IsValid ? cell.X + cell.Y + 0.8f + agent.SegmentProgress * 0.1f : 0f
                });
            }

            _renderEntries.Sort((a, b) => a.Depth.CompareTo(b.Depth));
            for (int i = 0; i < _renderEntries.Count; i++)
            {
                RenderEntry entry = _renderEntries[i];
                if (entry.Building != null) DrawBuilding(ui, entry.Building);
                else if (entry.Vehicle != null) DrawVehicle(ui, entry.Vehicle);
                else if (entry.Agent != null) DrawAgent(ui, entry.Agent);
            }
        }

        /// <summary>
        /// Draws the building using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="b">The </param>
        private void DrawBuilding(UiBatch ui, Building b)
        {
            Vector2F screen = Project(b.CenterWorld);
            float zoom = Zoom;
            float footprintSpan = (b.Width + b.Height) * 16f * zoom;
            float spriteWidth = Math.Max(36f * zoom, footprintSpan);
            Image img = GetImage(b.Definition.SpriteResource);
            float aspect = img != null && img.Width > 0 ? img.Height / (float)img.Width : 1.35f;
            float spriteHeight = spriteWidth * aspect;
            float baseY = screen.Y + ((b.Width + b.Height) * 3.5f + 8f) * zoom;
            float x = screen.X - spriteWidth * 0.5f;
            float y = baseY - spriteHeight;

            // Ground shadow.
            ui.Rect(screen.X - spriteWidth * 0.36f, baseY - 4f * zoom, spriteWidth * 0.72f, 7f * zoom,
                new Color(8, 12, 18, 88));

            Color tint = new Color(255, 255, 255, 255);
            if (!b.Enabled) tint = new Color(148, 150, 156, 220);
            if (b.State == BuildingState.Damaged) tint = new Color(174, 166, 160, 240);
            if (b.State == BuildingState.Destroyed) tint = new Color(86, 80, 78, 230);
            if (b.State == BuildingState.Burning) tint = new Color(255, 174, 122, 255);
            if (img != null)
            {
                ui.Image(img, x, y, spriteWidth, spriteHeight, tint);
            }
            else
            {
                Color fallback = b.Definition.Category == BuildingCategory.Residential ? new Color(206, 178, 132, 255) :
                    b.Definition.Category == BuildingCategory.Commercial ? new Color(120, 176, 212, 255) :
                    b.Definition.Category == BuildingCategory.Industrial ? new Color(168, 150, 116, 255) :
                    b.Definition.Category == BuildingCategory.Decoration ? new Color(84, 158, 92, 255) :
                    new Color(178, 146, 206, 255);
                ui.Rect(x + 6f, y + 6f, spriteWidth - 12f, spriteHeight - 12f, fallback);
            }

            if (b.State == BuildingState.Burning)
            {
                float flicker = 0.6f + 0.4f * (float)Math.Sin(_time * 11f + b.Id);
                ui.Outline(x - 2f, y - 2f, spriteWidth + 4f, spriteHeight + 4f, 1.5f,
                    new Color(255, 116, 56, (int)(150 + 90 * flicker)));
                ui.Rect(screen.X - 4f, y + spriteHeight * 0.32f, 8f, 8f * flicker,
                    new Color(255, 214, 92, 230));
            }
            else if (b.State == BuildingState.Damaged)
            {
                ui.Line(screen.X - 8f, y + spriteHeight * 0.45f, screen.X + 4f, y + spriteHeight * 0.6f, 1.2f,
                    new Color(48, 44, 42, 200));
            }
            else if (b.State == BuildingState.Destroyed)
            {
                ui.Rect(screen.X - spriteWidth * 0.28f, baseY - 10f * zoom, spriteWidth * 0.56f, 8f * zoom,
                    new Color(52, 48, 46, 230));
            }

            if (b.Level > 1)
            {
                for (int l = 0; l < b.Level - 1; l++)
                {
                    ui.Rect(x + spriteWidth - 12f * zoom - l * 7f * zoom, y + 4f * zoom, 5f * zoom, 5f * zoom,
                        new Color(255, 228, 124, 245));
                }
            }

            if (b.IsUpgrading)
            {
                float progress = b.UpgradeHoursTotal > 0f
                    ? 1f - b.UpgradeHoursRemaining / b.UpgradeHoursTotal
                    : 0f;
                ui.Outline(x + 2f, y + 2f, spriteWidth - 4f, spriteHeight - 4f, 1.2f,
                    new Color(110, 218, 255, 200));
                ui.Rect(screen.X - spriteWidth * 0.32f, y - 6f * zoom, spriteWidth * 0.64f, 4f * zoom,
                    new Color(22, 30, 42, 220));
                ui.Rect(screen.X - spriteWidth * 0.32f, y - 6f * zoom, spriteWidth * 0.64f * progress, 4f * zoom,
                    new Color(110, 224, 255, 250));
            }

            if (_game.SelectedBuilding == b)
            {
                ui.Outline(x - 3f, y - 3f, spriteWidth + 6f, spriteHeight + 6f, 2f,
                    new Color(255, 244, 180, 230));
            }

            if (b.Level >= 3 && b.Definition.Category == BuildingCategory.Residential)
            {
                ui.Rect(screen.X - 2f, y + spriteHeight * 0.14f, 4f, 6f * zoom, new Color(255, 240, 170, 220));
            }
        }

        /// <summary>
        /// Draws the vehicle using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="v">The </param>
        private void DrawVehicle(UiBatch ui, Vehicle v)
        {
            Vector2F screen = Project(v.Position);
            float zoom = Zoom;
            string resource = "Vehicles/car.bmp";
            if (v.Type == VehicleType.Bus) resource = "Vehicles/bus.bmp";
            else if (v.Type == VehicleType.Truck) resource = "Vehicles/truck.bmp";
            else if (v.Type == VehicleType.Emergency) resource = "Vehicles/emergency.bmp";
            Image img = GetImage(resource);
            float w = (v.Type == VehicleType.Car ? 20f : 26f) * zoom;
            float h = 12f * zoom;
            ui.Rect(screen.X - w * 0.45f, screen.Y + 1f * zoom, w * 0.9f, 4f * zoom, new Color(8, 10, 14, 70));
            if (img != null)
            {
                ui.Image(img, screen.X - w * 0.5f, screen.Y - h * 0.55f, w, h);
            }
            else
            {
                Color c = v.Type == VehicleType.Bus ? new Color(244, 188, 76, 255) :
                    v.Type == VehicleType.Truck ? new Color(196, 204, 212, 255) :
                    v.Type == VehicleType.Emergency ? new Color(244, 86, 86, 255) : new Color(92, 178, 236, 255);
                ui.Rect(screen.X - w * 0.5f, screen.Y - h * 0.5f, w, h, c);
            }

            if (v.Type == VehicleType.Emergency)
            {
                bool flash = ((int)(_time * 6f + v.Id) & 1) == 0;
                ui.Rect(screen.X - 2f, screen.Y - h * 0.5f - 3f, 4f, 3f,
                    flash ? new Color(255, 72, 72, 255) : new Color(92, 176, 255, 255));
            }
        }

        /// <summary>
        /// Draws the agent using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="agent">The agent</param>
        private void DrawAgent(UiBatch ui, CitizenAgent agent)
        {
            Vector2F screen = Project(agent.Position);
            float zoom = Zoom;
            float w = 7f * zoom;
            float h = 12f * zoom;
            string resource = "Citizens/citizen_" + (agent.ColorIndex % 5) + ".bmp";
            Image img = GetImage(resource);
            float bob = (float)Math.Sin(_time * 7f + agent.Id) * 0.8f * zoom;
            ui.Rect(screen.X - w * 0.35f, screen.Y + 1f * zoom, w * 0.7f, 2.5f * zoom, new Color(8, 10, 14, 70));
            if (img != null)
            {
                ui.Image(img, screen.X - w * 0.5f, screen.Y - h + bob, w, h);
            }
            else
            {
                ui.Rect(screen.X - w * 0.5f, screen.Y - h + bob, w, h, new Color(236, 212, 174, 255));
            }

            if (agent.Activity == CitizenActivity.Shopping)
            {
                ui.Rect(screen.X + w * 0.4f, screen.Y - h * 0.4f + bob, 3f, 3f, new Color(246, 222, 104, 255));
            }
        }

        /// <summary>
        /// Draws the particles using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawParticles(UiBatch ui)
        {
            IReadOnlyList<Particle> particles = _game.Effects.Particles.Particles;
            for (int i = 0; i < particles.Count; i++)
            {
                Particle p = particles[i];
                if (!IsScreenVisible(p.Position, 40f))
                {
                    continue;
                }

                Vector2F screen = Project(p.Position);
                float size = CityConfig.Clamp(p.CurrentSize * Zoom * 0.5f, 1f, 12f);
                Color color = p.CurrentColor;
                if (color.A <= 2)
                {
                    continue;
                }

                ui.Rect(screen.X - size * 0.5f, screen.Y - size * 0.5f, size, size, color);
            }
        }

        /// <summary>
        /// Draws the placement preview using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPlacementPreview(UiBatch ui)
        {
            if (_game.Screen != CityScreen.Playing || _game.ToolKind == BuildToolKind.None)
            {
                return;
            }

            int gx = _game.HoverGridX;
            int gy = _game.HoverGridY;
            if (!_game.Map.InBounds(gx, gy))
            {
                return;
            }

            PlacementCheck check = _game.GetPlacementCheck(gx, gy);
            if (check == null)
            {
                return;
            }

            Color color = check.Status == PlacementStatus.Valid ? new Color(92, 236, 134, 125) :
                check.Status == PlacementStatus.ValidNoConnections ? new Color(250, 212, 84, 125) :
                new Color(250, 84, 84, 130);
            Image highlight = GetImage("Effects/tile_highlight.bmp");
            float tileW = CityConfig.TileWidth * Zoom;
            float tileH = CityConfig.TileHeight * Zoom;
            int width = Math.Max(1, check.Width);
            int height = Math.Max(1, check.Height);
            for (int y = gy; y < gy + height; y++)
            {
                for (int x = gx; x < gx + width; x++)
                {
                    if (!_game.Map.InBounds(x, y))
                    {
                        continue;
                    }

                    Vector2F screen = Project(IsoMath.GridToWorld(x, y));
                    if (highlight != null)
                    {
                        ui.Image(highlight, screen.X - tileW * 0.5f, screen.Y - tileH * 0.5f, tileW, tileH, color);
                    }
                    else
                    {
                        ui.Outline(screen.X - tileW * 0.5f, screen.Y - tileH * 0.5f, tileW, tileH, 1.5f, color);
                    }
                }
            }

            if (check.Kind == BuildToolKind.Building && !string.IsNullOrEmpty(check.SpriteResource))
            {
                Image preview = GetImage(check.SpriteResource);
                Vector2F center = Project(IsoMath.GridToWorld(gx + (width - 1) * 0.5f, gy + (height - 1) * 0.5f));
                if (preview != null)
                {
                    float sw = Math.Max(36f * Zoom, (width + height) * 16f * Zoom);
                    float sh = sw * (preview.Height / (float)Math.Max(1, preview.Width));
                    ui.Image(preview, center.X - sw * 0.5f, center.Y - sh * 0.82f, sw, sh,
                        new Color((int)color.R, (int)color.G, (int)color.B, 175));
                }
            }

            Vector2F labelPos = Project(IsoMath.GridToWorld(gx + (width - 1) * 0.5f, gy + (height - 1) * 0.5f));
            string cost = check.Cost > 0 ? "  $" + check.Cost : string.Empty;
            ui.Text(check.DisplayName + cost + "  " + check.Reason, labelPos.X, labelPos.Y - 46f,
                check.Status == PlacementStatus.Invalid ? new Color(255, 164, 154, 255) :
                check.Status == PlacementStatus.ValidNoConnections ? new Color(255, 234, 150, 255) :
                new Color(196, 255, 208, 255), 0.72f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the selection outline using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawSelectionOutline(UiBatch ui)
        {
            Building selected = _game.SelectedBuilding;
            if (selected == null)
            {
                if (_game.Screen == CityScreen.Playing && _game.Map.InBounds(_game.HoverGridX, _game.HoverGridY) &&
                    _game.ToolKind == BuildToolKind.None)
                {
                    Vector2F s = Project(IsoMath.GridToWorld(_game.HoverGridX, _game.HoverGridY));
                    Image highlight = GetImage("Effects/tile_highlight.bmp");
                    if (highlight != null)
                    {
                        ui.Image(highlight, s.X - CityConfig.TileWidth * 0.5f * Zoom,
                            s.Y - CityConfig.TileHeight * 0.5f * Zoom, CityConfig.TileWidth * Zoom,
                            CityConfig.TileHeight * Zoom, new Color(255, 255, 255, 42));
                    }
                }

                return;
            }

            Vector2F center = Project(selected.CenterWorld);
            Image tile = GetImage("Effects/tile_highlight.bmp");
            for (int y = selected.OriginY; y < selected.OriginY + selected.Height; y++)
            {
                for (int x = selected.OriginX; x < selected.OriginX + selected.Width; x++)
                {
                    Vector2F s = Project(IsoMath.GridToWorld(x, y));
                    if (tile != null)
                    {
                        ui.Image(tile, s.X - CityConfig.TileWidth * 0.5f * Zoom,
                            s.Y - CityConfig.TileHeight * 0.5f * Zoom, CityConfig.TileWidth * Zoom,
                            CityConfig.TileHeight * Zoom, new Color(255, 238, 156, 95));
                    }
                }
            }

            ui.Outline(center.X - 26f * Zoom, center.Y - 36f * Zoom, 52f * Zoom, 44f * Zoom, 1.4f,
                new Color(255, 240, 166, 190));
        }

        /// <summary>
        /// Draws the debug world using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="map">The map</param>
        private void DrawDebugWorld(UiBatch ui, CityMap map)
        {
            if (_game.Debug == null || !_game.Debug.Enabled)
            {
                return;
            }

            float tileW = CityConfig.TileWidth * Zoom;
            float tileH = CityConfig.TileHeight * Zoom;
            if (_game.Debug.IsEnabled(DebugOverlayFlag.Grid))
            {
                for (int y = 0; y < map.Height; y++)
                {
                    for (int x = 0; x < map.Width; x++)
                    {
                        Vector2F c = IsoMath.GridToWorld(x, y);
                        if (!IsScreenVisible(c, 40f))
                        {
                            continue;
                        }

                        Vector2F s = Project(c);
                        Vector2F top = new Vector2F(s.X, s.Y - tileH * 0.5f);
                        Vector2F right = new Vector2F(s.X + tileW * 0.5f, s.Y);
                        Vector2F bottom = new Vector2F(s.X, s.Y + tileH * 0.5f);
                        Vector2F left = new Vector2F(s.X - tileW * 0.5f, s.Y);
                        Color line = new Color(190, 232, 255, 42);
                        ui.Line(top.X, top.Y, right.X, right.Y, 0.8f, line);
                        ui.Line(right.X, right.Y, bottom.X, bottom.Y, 0.8f, line);
                        ui.Line(bottom.X, bottom.Y, left.X, left.Y, 0.8f, line);
                        ui.Line(left.X, left.Y, top.X, top.Y, 0.8f, line);
                    }
                }
            }

            if (_game.Debug.IsEnabled(DebugOverlayFlag.BuildingBounds))
            {
                for (int i = 0; i < _game.Buildings.Count; i++)
                {
                    Building b = _game.Buildings.Buildings[i];
                    Vector2F c = Project(b.CenterWorld);
                    float w = (b.Width + b.Height) * 18f * Zoom;
                    float h = 42f * Zoom;
                    ui.Outline(c.X - w * 0.5f, c.Y - h * 0.75f, w, h, 1f, new Color(255, 142, 92, 200));
                    ui.Text("ID " + b.Id + " L" + b.Level, c.X, c.Y - h * 0.75f - 10f,
                        new Color(255, 196, 154, 235), 0.65f, UiTextAlign.Center);
                }
            }

            if (_game.Debug.IsEnabled(DebugOverlayFlag.InfluenceRadii))
            {
                for (int i = 0; i < _game.Buildings.Count; i++)
                {
                    Building b = _game.Buildings.Buildings[i];
                    if (b.Definition.InfluenceRadius <= 0)
                    {
                        continue;
                    }

                    Vector2F c = Project(b.CenterWorld);
                    float r = b.Definition.InfluenceRadius * CityConfig.TileWidth * 0.5f * Zoom;
                    DrawIsoDiamondOutline(ui, c.X, c.Y, r, r * 0.5f, new Color(146, 224, 255, 80));
                    if (b.Definition.IsPowerGenerator || b.Definition.IsPowerNode)
                    {
                        float link = CityConfig.PowerNodeLinkCells * CityConfig.TileWidth * 0.5f * Zoom;
                        DrawIsoDiamondOutline(ui, c.X, c.Y, link, link * 0.5f, new Color(255, 222, 104, 65));
                    }
                }
            }

            if (_game.Debug.IsEnabled(DebugOverlayFlag.VehicleRoutes))
            {
                for (int i = 0; i < _game.Traffic.Vehicles.Count; i++)
                {
                    Vehicle v = _game.Traffic.Vehicles[i];
                    if (!v.Active)
                    {
                        continue;
                    }

                    for (int p = 0; p + 1 < v.Path.Count; p++)
                    {
                        Vector2F a = Project(IsoMath.GridToWorld(v.Path[p].X, v.Path[p].Y));
                        Vector2F b = Project(IsoMath.GridToWorld(v.Path[p + 1].X, v.Path[p + 1].Y));
                        ui.Line(a.X, a.Y, b.X, b.Y, 1f, new Color(255, 112, 190, 110));
                    }
                }
            }

            if (_game.Debug.IsEnabled(DebugOverlayFlag.Zones))
            {
                Image highlight = GetImage("Effects/tile_highlight.bmp");
                if (highlight != null)
                {
                    for (int y = 0; y < map.Height; y++)
                    {
                        for (int x = 0; x < map.Width; x++)
                        {
                            CityCell cell = map.GetCell(x, y);
                            if (cell.Zone == ZoneType.None)
                            {
                                continue;
                            }

                            Vector2F s = Project(IsoMath.GridToWorld(x, y));
                            if (!IsScreenVisible(IsoMath.GridToWorld(x, y), 60f))
                            {
                                continue;
                            }

                            ui.Image(highlight, s.X - tileW * 0.5f, s.Y - tileH * 0.5f, tileW, tileH,
                                ZoneTint(cell.Zone, 150));
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Draws the iso diamond outline using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="cx">The cx</param>
        /// <param name="cy">The cy</param>
        /// <param name="halfW">The half</param>
        /// <param name="halfH">The half</param>
        /// <param name="color">The color</param>
        private static void DrawIsoDiamondOutline(UiBatch ui, float cx, float cy, float halfW, float halfH, Color color)
        {
            ui.Line(cx, cy - halfH, cx + halfW, cy, 1f, color);
            ui.Line(cx + halfW, cy, cx, cy + halfH, 1f, color);
            ui.Line(cx, cy + halfH, cx - halfW, cy, 1f, color);
            ui.Line(cx - halfW, cy, cx, cy - halfH, 1f, color);
        }

        /// <summary>
        /// Draws the lighting and weather using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawLightingAndWeather(UiBatch ui)
        {
            float ambient = _game.Lighting.AmbientAlpha;
            bool night = _game.Lighting.IsNight;
            if (ambient > 0.01f)
            {
                ui.Rect(0f, 0f, CityConfig.DesignWidth, CityConfig.DesignHeight,
                    new Color(8, 14, 36, (int)(ambient * 190f)));
            }

            if (night)
            {
                Image glow = GetImage("Effects/glow.bmp");
                for (int i = 0; i < _game.Buildings.Count; i++)
                {
                    Building b = _game.Buildings.Buildings[i];
                    if (!_game.Lighting.IsWindowLit(b) && !_game.Lighting.IsLampLit(b))
                    {
                        continue;
                    }

                    if (!IsScreenVisible(b.CenterWorld, 120f))
                    {
                        continue;
                    }

                    Vector2F screen = Project(b.CenterWorld);
                    bool lamp = _game.Lighting.IsLampLit(b);
                    float radius = (lamp ? 34f : 20f + b.Level * 3f) * Zoom;
                    float alpha = _game.Lighting.GetLightIntensity(b);
                    Color tint = lamp ? new Color(255, 214, 122, (int)(165 * alpha)) :
                        new Color(255, 226, 150, (int)(125 * alpha));
                    if (glow != null)
                    {
                        ui.Image(glow, screen.X - radius, screen.Y - radius - 8f * Zoom, radius * 2f, radius * 2f,
                            tint);
                    }
                    else
                    {
                        ui.Rect(screen.X - radius * 0.25f, screen.Y - radius * 0.25f, radius * 0.5f, radius * 0.5f,
                            tint);
                    }

                    if (!lamp)
                    {
                        float bx = screen.X - 2f * Zoom;
                        float by = screen.Y - 22f * Zoom - b.Level * 3f * Zoom;
                        ui.Rect(bx, by, 4f * Zoom, 4f * Zoom, new Color(255, 236, 168, 220));
                    }
                }
            }

            if (_game.Weather != null && _game.Weather.FogAlpha > 0.01f)
            {
                ui.Rect(0f, 0f, CityConfig.DesignWidth, CityConfig.DesignHeight,
                    new Color(186, 198, 206, (int)(_game.Weather.FogAlpha * 255f)));
            }

            if (_game.Weather != null && _game.Weather.IsRaining)
            {
                int drops = _game.Weather.Current == WeatherType.Storm ? 96 : 54;
                float intensity = _game.Weather.RainIntensity;
                for (int i = 0; i < drops; i++)
                {
                    float rx = ((i * 173.3f + _time * 380f) % CityConfig.DesignWidth);
                    float ry = ((i * 97.7f + _time * 520f) % CityConfig.DesignHeight);
                    float len = 10f + 10f * intensity;
                    ui.Line(rx, ry, rx - 4f, ry + len, 1f, new Color(170, 208, 244, (int)(90 + 100 * intensity)));
                }
            }
        }
    }
}
