// --------------------------------------------------------------------------
//  File: WorldMap.cs
//  Alis: INFERNAL PROTOCOL - 2D geometry grid, materials, doors, lights and world features
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The wall material enum
    /// </summary>
    public enum WallMaterial { /// <summary>
/// The none wall material
/// </summary>
None, /// <summary>
/// The metal wall material
/// </summary>
Metal, /// <summary>
/// The industrial wall material
/// </summary>
Industrial, /// <summary>
/// The concrete wall material
/// </summary>
Concrete, /// <summary>
/// The rock wall material
/// </summary>
Rock, /// <summary>
/// The flesh wall material
/// </summary>
Flesh, /// <summary>
/// The energy wall material
/// </summary>
Energy, /// <summary>
/// The crystal wall material
/// </summary>
Crystal, /// <summary>
/// The tech wall material
/// </summary>
Tech, /// <summary>
/// The infernal wall material
/// </summary>
Infernal, /// <summary>
/// The military wall material
/// </summary>
Military, /// <summary>
/// The cathedral wall material
/// </summary>
Cathedral, /// <summary>
/// The core wall material
/// </summary>
Core, /// <summary>
/// The door metal wall material
/// </summary>
DoorMetal, /// <summary>
/// The door hell wall material
/// </summary>
DoorHell, /// <summary>
/// The door energy wall material
/// </summary>
DoorEnergy }
    /// <summary>
    /// The floor material enum
    /// </summary>
    public enum FloorMaterial { /// <summary>
/// The metal floor material
/// </summary>
Metal, /// <summary>
/// The grate floor material
/// </summary>
Grate, /// <summary>
/// The concrete floor material
/// </summary>
Concrete, /// <summary>
/// The rock floor material
/// </summary>
Rock, /// <summary>
/// The blood floor material
/// </summary>
Blood, /// <summary>
/// The obsidian floor material
/// </summary>
Obsidian, /// <summary>
/// The tech floor material
/// </summary>
Tech, /// <summary>
/// The ash floor material
/// </summary>
Ash }
    /// <summary>
    /// The ceiling material enum
    /// </summary>
    public enum CeilingMaterial { /// <summary>
/// The metal ceiling material
/// </summary>
Metal, /// <summary>
/// The dark ceiling material
/// </summary>
Dark, /// <summary>
/// The hell ceiling material
/// </summary>
Hell, /// <summary>
/// The energy ceiling material
/// </summary>
Energy }

    /// <summary>
    /// The map cell class
    /// </summary>
    public sealed class MapCell
    {
        /// <summary>
        /// The rock
        /// </summary>
        public WallMaterial Wall = WallMaterial.Rock;
        /// <summary>
        /// The concrete
        /// </summary>
        public FloorMaterial Floor = FloorMaterial.Concrete;
        /// <summary>
        /// The dark
        /// </summary>
        public CeilingMaterial Ceiling = CeilingMaterial.Dark;
        /// <summary>
        /// The default room ceiling
        /// </summary>
        public float CeilingHeight = GameConfig.DefaultRoomCeiling;
        /// <summary>
        /// The floor height
        /// </summary>
        public float FloorHeight;
        /// <summary>
        /// The door id
        /// </summary>
        public int DoorId = -1;
    }

    /// <summary>
    /// The door class
    /// </summary>
    public sealed class Door
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The 
        /// </summary>
        public int X;
        /// <summary>
        /// The 
        /// </summary>
        public int Y;
        /// <summary>
        /// The door metal
        /// </summary>
        public WallMaterial Material = WallMaterial.DoorMetal;
        /// <summary>
        /// The is open
        /// </summary>
        public bool IsOpen = true;
        /// <summary>
        /// The is locked
        /// </summary>
        public bool IsLocked;
        /// <summary>
        /// The animation
        /// </summary>
        public float Animation;

        /// <summary>
        /// Locks this instance
        /// </summary>
        public void Lock()
        {
            IsLocked = true;
            IsOpen = false;
        }

        /// <summary>
        /// Unlocks this instance
        /// </summary>
        public void Unlock()
        {
            IsLocked = false;
            IsOpen = true;
        }
    }

    /// <summary>
    /// The world feature class
    /// </summary>
    public sealed class WorldFeature
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The kind
        /// </summary>
        public WorldFeatureKind Kind;
        /// <summary>
        /// The position
        /// </summary>
        public Vec2 Position;
        /// <summary>
        /// The 
        /// </summary>
        public float Z;
        /// <summary>
        /// The radius
        /// </summary>
        public float Radius = 0.8f;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active = true;
        /// <summary>
        /// The collected
        /// </summary>
        public bool Collected;
        /// <summary>
        /// The empty
        /// </summary>
        public string Label = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string SpriteResource = string.Empty;
        /// <summary>
        /// The width
        /// </summary>
        public float Width = 1f;
        /// <summary>
        /// The height
        /// </summary>
        public float Height = 1f;
        /// <summary>
        /// The timer
        /// </summary>
        public float Timer;
    }

    /// <summary>
    /// The pickup entity class
    /// </summary>
    public sealed class PickupEntity
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The kind
        /// </summary>
        public PickupKind Kind;
        /// <summary>
        /// The position
        /// </summary>
        public Vec2 Position;
        /// <summary>
        /// The 
        /// </summary>
        public float Z;
        /// <summary>
        /// The amount
        /// </summary>
        public float Amount = 25f;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active = true;
        /// <summary>
        /// The bob phase
        /// </summary>
        public float BobPhase;
    }

    /// <summary>
    /// The light source class
    /// </summary>
    public sealed class LightSource
    {
        /// <summary>
        /// The position
        /// </summary>
        public Vec2 Position;
        /// <summary>
        /// The 
        /// </summary>
        public float Z = 1.4f;
        /// <summary>
        /// The radius
        /// </summary>
        public float Radius = 5f;
        /// <summary>
        /// The 
        /// </summary>
        public float R = 1f;
        /// <summary>
        /// The 
        /// </summary>
        public float G = 0.55f;
        /// <summary>
        /// The 
        /// </summary>
        public float B = 0.25f;
        /// <summary>
        /// The intensity
        /// </summary>
        public float Intensity = 1f;
        /// <summary>
        /// The flicker
        /// </summary>
        public bool Flicker;
        /// <summary>
        /// The phase
        /// </summary>
        public float Phase;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active = true;
        /// <summary>
        /// The show glow
        /// </summary>
        public bool ShowGlow = true;
    }

    /// <summary>
    /// The ray trace hit
    /// </summary>
    public struct RayTraceHit
    {
        /// <summary>
        /// The hit
        /// </summary>
        public bool Hit;
        /// <summary>
        /// The distance
        /// </summary>
        public float Distance;
        /// <summary>
        /// The cell
        /// </summary>
        public int CellX;
        /// <summary>
        /// The cell
        /// </summary>
        public int CellY;
        /// <summary>
        /// The material
        /// </summary>
        public WallMaterial Material;
        /// <summary>
        /// The side
        /// </summary>
        public int Side;
        /// <summary>
        /// The wall
        /// </summary>
        public float WallU;
        /// <summary>
        /// The door id
        /// </summary>
        public int DoorId;
        /// <summary>
        /// The point
        /// </summary>
        public Vec2 Point;
    }

    /// <summary>Square grid map with materials, doors, lights, features and DDA ray tracing.</summary>
    public sealed class WorldMap
    {
        /// <summary>
        /// Gets or sets the value of the width
        /// </summary>
        public int Width { get; private set; }
        /// <summary>
        /// Gets or sets the value of the height
        /// </summary>
        public int Height { get; private set; }
        /// <summary>
        /// Gets or sets the value of the cells
        /// </summary>
        public MapCell[] Cells { get; private set; }
        /// <summary>
        /// Gets the value of the doors
        /// </summary>
        public List<Door> Doors { get; } = new List<Door>();
        /// <summary>
        /// Gets the value of the features
        /// </summary>
        public List<WorldFeature> Features { get; } = new List<WorldFeature>();
        /// <summary>
        /// Gets the value of the pickups
        /// </summary>
        public List<PickupEntity> Pickups { get; } = new List<PickupEntity>();
        /// <summary>
        /// Gets the value of the lights
        /// </summary>
        public List<LightSource> Lights { get; } = new List<LightSource>();
        /// <summary>
        /// Gets or sets the value of the base wall
        /// </summary>
        public WallMaterial BaseWall { get; private set; } = WallMaterial.Rock;
        /// <summary>
        /// Gets or sets the value of the base floor
        /// </summary>
        public FloorMaterial BaseFloor { get; private set; } = FloorMaterial.Concrete;
        /// <summary>
        /// Gets or sets the value of the base ceiling
        /// </summary>
        public CeilingMaterial BaseCeiling { get; private set; } = CeilingMaterial.Dark;
        /// <summary>
        /// Gets or sets the value of the base ceiling height
        /// </summary>
        public float BaseCeilingHeight { get; private set; } = GameConfig.DefaultRoomCeiling;

        /// <summary>
        /// Initializes the width
        /// </summary>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <param name="wall">The wall</param>
        /// <param name="floor">The floor</param>
        /// <param name="ceiling">The ceiling</param>
        /// <param name="ceilingHeight">The ceiling height</param>
        public void Initialize(int width, int height, WallMaterial wall, FloorMaterial floor, CeilingMaterial ceiling, float ceilingHeight)
        {
            Width = Math.Max(8, width);
            Height = Math.Max(8, height);
            BaseWall = wall;
            BaseFloor = floor;
            BaseCeiling = ceiling;
            BaseCeilingHeight = ceilingHeight;
            Cells = new MapCell[Width * Height];
            Doors.Clear();
            Features.Clear();
            Pickups.Clear();
            Lights.Clear();
            for (int i = 0; i < Cells.Length; i++)
            {
                Cells[i] = new MapCell
                {
                    Wall = wall, Floor = floor, Ceiling = ceiling, CeilingHeight = ceilingHeight, DoorId = -1
                };
            }
        }

        /// <summary>
        /// Ins the bounds using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
        /// <summary>
        /// Ins the bounds using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The bool</returns>
        public bool InBounds(Vec2 p) => p.X >= 0f && p.Y >= 0f && p.X < Width && p.Y < Height;

        /// <summary>
        /// Gets the cell using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <exception cref="ArgumentOutOfRangeException"></exception>
        /// <returns>The map cell</returns>
        public MapCell GetCell(int x, int y)
        {
            if (!InBounds(x, y)) throw new ArgumentOutOfRangeException("cell out of bounds: " + x + "," + y);
            return Cells[y * Width + x];
        }

        /// <summary>
        /// Gets the cell or null using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The map cell</returns>
        public MapCell GetCellOrNull(int x, int y) => InBounds(x, y) ? Cells[y * Width + x] : null;

        /// <summary>
        /// Gets the cell at using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The map cell</returns>
        public MapCell GetCellAt(Vec2 p)
        {
            int x = GameConfig.ClampInt((int)Math.Floor(p.X), 0, Width - 1);
            int y = GameConfig.ClampInt((int)Math.Floor(p.Y), 0, Height - 1);
            return Cells[y * Width + x];
        }

        /// <summary>
        /// Carves the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="floor">The floor</param>
        /// <param name="ceiling">The ceiling</param>
        /// <param name="ceilingHeight">The ceiling height</param>
        public void Carve(int x, int y, FloorMaterial floor, CeilingMaterial ceiling, float ceilingHeight)
        {
            if (!InBounds(x, y)) return;
            MapCell c = Cells[y * Width + x];
            c.Wall = WallMaterial.None;
            c.Floor = floor;
            c.Ceiling = ceiling;
            c.CeilingHeight = ceilingHeight;
            c.FloorHeight = 0f;
            c.DoorId = -1;
        }

        /// <summary>
        /// Carves the rect using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="floor">The floor</param>
        /// <param name="ceiling">The ceiling</param>
        /// <param name="ceilingHeight">The ceiling height</param>
        public void CarveRect(int x, int y, int w, int h, FloorMaterial floor, CeilingMaterial ceiling, float ceilingHeight)
        {
            for (int yy = y; yy < y + h; yy++)
            {
                for (int xx = x; xx < x + w; xx++)
                {
                    Carve(xx, yy, floor, ceiling, ceilingHeight);
                }
            }
        }

        /// <summary>
        /// Sets the wall using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="material">The material</param>
        public void SetWall(int x, int y, WallMaterial material)
        {
            if (!InBounds(x, y)) return;
            MapCell c = Cells[y * Width + x];
            c.Wall = material;
            c.FloorHeight = 0f;
            c.DoorId = -1;
        }

        /// <summary>
        /// Sets the floor material using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="floor">The floor</param>
        /// <param name="floorHeight">The floor height</param>
        public void SetFloorMaterial(int x, int y, FloorMaterial floor, float floorHeight = 0f)
        {
            if (!InBounds(x, y)) return;
            MapCell c = Cells[y * Width + x];
            if (c.Wall != WallMaterial.None) return;
            c.Floor = floor;
            c.FloorHeight = floorHeight;
        }

        /// <summary>
        /// Adds the door using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="material">The material</param>
        /// <returns>The id</returns>
        public int AddDoor(int x, int y, WallMaterial material)
        {
            if (!InBounds(x, y)) return -1;
            MapCell c = Cells[y * Width + x];
            int id = Doors.Count;
            Doors.Add(new Door { Id = id, X = x, Y = y, Material = material, IsOpen = true, IsLocked = false });
            c.Wall = material;
            c.DoorId = id;
            return id;
        }

        /// <summary>
        /// Adds the feature using the specified feature
        /// </summary>
        /// <param name="feature">The feature</param>
        /// <returns>The feature</returns>
        public WorldFeature AddFeature(WorldFeature feature)
        {
            feature.Id = Features.Count;
            Features.Add(feature);
            return feature;
        }

        /// <summary>
        /// Adds the pickup using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="amount">The amount</param>
        /// <returns>The </returns>
        public PickupEntity AddPickup(PickupKind kind, float x, float y, float amount = 25f)
        {
            PickupEntity p = new PickupEntity { Id = Pickups.Count, Kind = kind, Position = new Vec2(x, y), Amount = amount, BobPhase = Pickups.Count * 0.7f };
            Pickups.Add(p);
            return p;
        }

        /// <summary>
        /// Adds the light using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="z">The </param>
        /// <param name="radius">The radius</param>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="intensity">The intensity</param>
        /// <param name="flicker">The flicker</param>
        /// <returns>The </returns>
        public LightSource AddLight(float x, float y, float z, float radius, float r, float g, float b, float intensity, bool flicker = false)
        {
            LightSource l = new LightSource { Position = new Vec2(x, y), Z = z, Radius = radius, R = r, G = g, B = b, Intensity = intensity, Flicker = flicker, Phase = Lights.Count * 1.37f };
            Lights.Add(l);
            return l;
        }

        /// <summary>
        /// Ises the door open using the specified cell
        /// </summary>
        /// <param name="cell">The cell</param>
        /// <returns>The bool</returns>
        public bool IsDoorOpen(MapCell cell)
        {
            return cell != null && cell.DoorId >= 0 && cell.DoorId < Doors.Count && Doors[cell.DoorId].IsOpen;
        }

        /// <summary>
        /// Ises the solid using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public bool IsSolid(int x, int y)
        {
            if (!InBounds(x, y)) return true;
            MapCell c = Cells[y * Width + x];
            if (c.Wall == WallMaterial.None) return false;
            if (c.DoorId >= 0 && c.DoorId < Doors.Count && Doors[c.DoorId].IsOpen) return false;
            return true;
        }

        /// <summary>
        /// Ises the solid using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The bool</returns>
        public bool IsSolid(Vec2 p) => IsSolid((int)Math.Floor(p.X), (int)Math.Floor(p.Y));

        /// <summary>
        /// Ises the walkable using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public bool IsWalkable(int x, int y) => !IsSolid(x, y);

        /// <summary>
        /// Floors the height at using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The float</returns>
        public float FloorHeightAt(Vec2 p)
        {
            int x = GameConfig.ClampInt((int)Math.Floor(p.X), 0, Width - 1);
            int y = GameConfig.ClampInt((int)Math.Floor(p.Y), 0, Height - 1);
            return Cells[y * Width + x].FloorHeight;
        }

        /// <summary>
        /// Ceilings the height at using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The float</returns>
        public float CeilingHeightAt(Vec2 p)
        {
            int x = GameConfig.ClampInt((int)Math.Floor(p.X), 0, Width - 1);
            int y = GameConfig.ClampInt((int)Math.Floor(p.Y), 0, Height - 1);
            return Cells[y * Width + x].CeilingHeight;
        }

        /// <summary>
        /// Walls the at using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The wall material</returns>
        public WallMaterial WallAt(Vec2 p)
        {
            int x = GameConfig.ClampInt((int)Math.Floor(p.X), 0, Width - 1);
            int y = GameConfig.ClampInt((int)Math.Floor(p.Y), 0, Height - 1);
            return Cells[y * Width + x].Wall;
        }

        /// <summary>
        /// Ises the position free using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="radius">The radius</param>
        /// <returns>The bool</returns>
        public bool IsPositionFree(Vec2 p, float radius)
        {
            for (int oy = -1; oy <= 1; oy++)
            {
                for (int ox = -1; ox <= 1; ox++)
                {
                    Vec2 sample = new Vec2(p.X + ox * radius * 0.72f, p.Y + oy * radius * 0.72f);
                    if (IsSolid(sample)) return false;
                }
            }
            return true;
        }

        /// <summary>Traces a grid ray using DDA. For renderer rays the forward component is 1 so distance is perpendicular depth.</summary>
        public RayTraceHit TraceRay(Vec2 origin, Vec2 dir, float maxDistance = 64f)
        {
            RayTraceHit hit = new RayTraceHit { Hit = false, Distance = maxDistance, Material = WallMaterial.None, DoorId = -1, Point = origin + dir * maxDistance };
            if (dir.LengthSquared < 0.0000001f) return hit;
            int mapX = (int)Math.Floor(origin.X);
            int mapY = (int)Math.Floor(origin.Y);
            float deltaX = Math.Abs(dir.X) < 0.000001f ? 1e30f : Math.Abs(1f / dir.X);
            float deltaY = Math.Abs(dir.Y) < 0.000001f ? 1e30f : Math.Abs(1f / dir.Y);
            int stepX, stepY;
            float sideX, sideY;
            if (dir.X < 0f) { stepX = -1; sideX = (origin.X - mapX) * deltaX; }
            else { stepX = 1; sideX = (mapX + 1f - origin.X) * deltaX; }
            if (dir.Y < 0f) { stepY = -1; sideY = (origin.Y - mapY) * deltaY; }
            else { stepY = 1; sideY = (mapY + 1f - origin.Y) * deltaY; }
            int side = 0;
            float distance = 0f;
            for (int step = 0; step < 512; step++)
            {
                if (sideX < sideY)
                {
                    distance = sideX; sideX += deltaX; mapX += stepX; side = 0;
                }
                else
                {
                    distance = sideY; sideY += deltaY; mapY += stepY; side = 1;
                }

                if (distance > maxDistance) break;
                if (!InBounds(mapX, mapY))
                {
                    hit.Hit = true; hit.Distance = distance; hit.CellX = mapX; hit.CellY = mapY;
                    hit.Material = WallMaterial.Rock; hit.Side = side; hit.WallU = 0.5f; hit.DoorId = -1;
                    hit.Point = origin + dir * distance;
                    return hit;
                }

                MapCell cell = Cells[mapY * Width + mapX];
                if (cell.Wall == WallMaterial.None) continue;
                if (cell.DoorId >= 0 && cell.DoorId < Doors.Count && Doors[cell.DoorId].IsOpen) continue;
                if (cell.DoorId >= 0 && cell.DoorId < Doors.Count)
                {
                    Door door = Doors[cell.DoorId];
                    door.Animation += 0f;
                }

                hit.Hit = true;
                hit.Distance = distance;
                hit.CellX = mapX;
                hit.CellY = mapY;
                hit.Material = cell.Wall;
                hit.Side = side;
                hit.DoorId = cell.DoorId;
                hit.Point = origin + dir * distance;
                float frac = side == 0 ? hit.Point.Y - (float)Math.Floor(hit.Point.Y) : hit.Point.X - (float)Math.Floor(hit.Point.X);
                if (side == 0 && dir.X > 0f) frac = 1f - frac;
                if (side == 1 && dir.Y < 0f) frac = 1f - frac;
                hit.WallU = GameConfig.Clamp(frac, 0f, 0.999f);
                return hit;
            }

            return hit;
        }
    }

    /// <summary>Material texture resolution and color metadata.</summary>
    public static class MaterialDatabase
    {
        /// <summary>
        /// Walls the texture using the specified material
        /// </summary>
        /// <param name="material">The material</param>
        /// <returns>The string</returns>
        public static string WallTexture(WallMaterial material)
        {
            switch (material)
            {
                case WallMaterial.Metal: return "Textures/wall_metal.bmp";
                case WallMaterial.Industrial: return "Textures/wall_industrial.bmp";
                case WallMaterial.Concrete: return "Textures/wall_concrete.bmp";
                case WallMaterial.Rock: return "Textures/wall_rock.bmp";
                case WallMaterial.Flesh: return "Textures/wall_flesh.bmp";
                case WallMaterial.Energy: return "Textures/wall_energy.bmp";
                case WallMaterial.Crystal: return "Textures/wall_crystal.bmp";
                case WallMaterial.Tech: return "Textures/wall_tech.bmp";
                case WallMaterial.Infernal: return "Textures/wall_infernal.bmp";
                case WallMaterial.Military: return "Textures/wall_military.bmp";
                case WallMaterial.Cathedral: return "Textures/wall_cathedral.bmp";
                case WallMaterial.Core: return "Textures/wall_core.bmp";
                case WallMaterial.DoorMetal: return "Textures/wall_door_metal.bmp";
                case WallMaterial.DoorHell: return "Textures/wall_door_hell.bmp";
                case WallMaterial.DoorEnergy: return "Textures/wall_door_energy.bmp";
                default: return "Textures/wall_rock.bmp";
            }
        }

        /// <summary>
        /// Floors the texture using the specified material
        /// </summary>
        /// <param name="material">The material</param>
        /// <returns>The string</returns>
        public static string FloorTexture(FloorMaterial material)
        {
            switch (material)
            {
                case FloorMaterial.Metal: return "Floors/metal.bmp";
                case FloorMaterial.Grate: return "Floors/grate.bmp";
                case FloorMaterial.Concrete: return "Floors/concrete.bmp";
                case FloorMaterial.Rock: return "Floors/rock.bmp";
                case FloorMaterial.Blood: return "Floors/blood.bmp";
                case FloorMaterial.Obsidian: return "Floors/obsidian.bmp";
                case FloorMaterial.Tech: return "Floors/tech.bmp";
                default: return "Floors/ash.bmp";
            }
        }

        /// <summary>
        /// Ceilings the texture using the specified material
        /// </summary>
        /// <param name="material">The material</param>
        /// <returns>The string</returns>
        public static string CeilingTexture(CeilingMaterial material)
        {
            switch (material)
            {
                case CeilingMaterial.Metal: return "Floors/ceil_metal.bmp";
                case CeilingMaterial.Hell: return "Floors/ceil_hell.bmp";
                case CeilingMaterial.Energy: return "Floors/ceil_energy.bmp";
                default: return "Floors/ceil_dark.bmp";
            }
        }
    }
}
