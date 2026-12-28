// --------------------------------------------------------------------------
//  File: WorldMap.cs
//  Alis: INFERNAL PROTOCOL - 2D geometry grid, materials, doors, lights and world features
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    public enum WallMaterial { None, Metal, Industrial, Concrete, Rock, Flesh, Energy, Crystal, Tech, Infernal, Military, Cathedral, Core, DoorMetal, DoorHell, DoorEnergy }
    public enum FloorMaterial { Metal, Grate, Concrete, Rock, Blood, Obsidian, Tech, Ash }
    public enum CeilingMaterial { Metal, Dark, Hell, Energy }

    public sealed class MapCell
    {
        public WallMaterial Wall = WallMaterial.Rock;
        public FloorMaterial Floor = FloorMaterial.Concrete;
        public CeilingMaterial Ceiling = CeilingMaterial.Dark;
        public float CeilingHeight = GameConfig.DefaultRoomCeiling;
        public float FloorHeight;
        public int DoorId = -1;
    }

    public sealed class Door
    {
        public int Id;
        public int X;
        public int Y;
        public WallMaterial Material = WallMaterial.DoorMetal;
        public bool IsOpen = true;
        public bool IsLocked;
        public float Animation;

        public void Lock()
        {
            IsLocked = true;
            IsOpen = false;
        }

        public void Unlock()
        {
            IsLocked = false;
            IsOpen = true;
        }
    }

    public sealed class WorldFeature
    {
        public int Id;
        public WorldFeatureKind Kind;
        public Vec2 Position;
        public float Z;
        public float Radius = 0.8f;
        public bool Active = true;
        public bool Collected;
        public string Label = string.Empty;
        public string SpriteResource = string.Empty;
        public float Width = 1f;
        public float Height = 1f;
        public float Timer;
    }

    public sealed class PickupEntity
    {
        public int Id;
        public PickupKind Kind;
        public Vec2 Position;
        public float Z;
        public float Amount = 25f;
        public bool Active = true;
        public float BobPhase;
    }

    public sealed class LightSource
    {
        public Vec2 Position;
        public float Z = 1.4f;
        public float Radius = 5f;
        public float R = 1f;
        public float G = 0.55f;
        public float B = 0.25f;
        public float Intensity = 1f;
        public bool Flicker;
        public float Phase;
        public bool Active = true;
        public bool ShowGlow = true;
    }

    public struct RayTraceHit
    {
        public bool Hit;
        public float Distance;
        public int CellX;
        public int CellY;
        public WallMaterial Material;
        public int Side;
        public float WallU;
        public int DoorId;
        public Vec2 Point;
    }

    /// <summary>Square grid map with materials, doors, lights, features and DDA ray tracing.</summary>
    public sealed class WorldMap
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public MapCell[] Cells { get; private set; }
        public List<Door> Doors { get; } = new List<Door>();
        public List<WorldFeature> Features { get; } = new List<WorldFeature>();
        public List<PickupEntity> Pickups { get; } = new List<PickupEntity>();
        public List<LightSource> Lights { get; } = new List<LightSource>();
        public WallMaterial BaseWall { get; private set; } = WallMaterial.Rock;
        public FloorMaterial BaseFloor { get; private set; } = FloorMaterial.Concrete;
        public CeilingMaterial BaseCeiling { get; private set; } = CeilingMaterial.Dark;
        public float BaseCeilingHeight { get; private set; } = GameConfig.DefaultRoomCeiling;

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

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
        public bool InBounds(Vec2 p) => p.X >= 0f && p.Y >= 0f && p.X < Width && p.Y < Height;

        public MapCell GetCell(int x, int y)
        {
            if (!InBounds(x, y)) throw new ArgumentOutOfRangeException("cell out of bounds: " + x + "," + y);
            return Cells[y * Width + x];
        }

        public MapCell GetCellOrNull(int x, int y) => InBounds(x, y) ? Cells[y * Width + x] : null;

        public MapCell GetCellAt(Vec2 p)
        {
            int x = GameConfig.ClampInt((int)Math.Floor(p.X), 0, Width - 1);
            int y = GameConfig.ClampInt((int)Math.Floor(p.Y), 0, Height - 1);
            return Cells[y * Width + x];
        }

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

        public void SetWall(int x, int y, WallMaterial material)
        {
            if (!InBounds(x, y)) return;
            MapCell c = Cells[y * Width + x];
            c.Wall = material;
            c.FloorHeight = 0f;
            c.DoorId = -1;
        }

        public void SetFloorMaterial(int x, int y, FloorMaterial floor, float floorHeight = 0f)
        {
            if (!InBounds(x, y)) return;
            MapCell c = Cells[y * Width + x];
            if (c.Wall != WallMaterial.None) return;
            c.Floor = floor;
            c.FloorHeight = floorHeight;
        }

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

        public WorldFeature AddFeature(WorldFeature feature)
        {
            feature.Id = Features.Count;
            Features.Add(feature);
            return feature;
        }

        public PickupEntity AddPickup(PickupKind kind, float x, float y, float amount = 25f)
        {
            PickupEntity p = new PickupEntity { Id = Pickups.Count, Kind = kind, Position = new Vec2(x, y), Amount = amount, BobPhase = Pickups.Count * 0.7f };
            Pickups.Add(p);
            return p;
        }

        public LightSource AddLight(float x, float y, float z, float radius, float r, float g, float b, float intensity, bool flicker = false)
        {
            LightSource l = new LightSource { Position = new Vec2(x, y), Z = z, Radius = radius, R = r, G = g, B = b, Intensity = intensity, Flicker = flicker, Phase = Lights.Count * 1.37f };
            Lights.Add(l);
            return l;
        }

        public bool IsDoorOpen(MapCell cell)
        {
            return cell != null && cell.DoorId >= 0 && cell.DoorId < Doors.Count && Doors[cell.DoorId].IsOpen;
        }

        public bool IsSolid(int x, int y)
        {
            if (!InBounds(x, y)) return true;
            MapCell c = Cells[y * Width + x];
            if (c.Wall == WallMaterial.None) return false;
            if (c.DoorId >= 0 && c.DoorId < Doors.Count && Doors[c.DoorId].IsOpen) return false;
            return true;
        }

        public bool IsSolid(Vec2 p) => IsSolid((int)Math.Floor(p.X), (int)Math.Floor(p.Y));

        public bool IsWalkable(int x, int y) => !IsSolid(x, y);

        public float FloorHeightAt(Vec2 p)
        {
            int x = GameConfig.ClampInt((int)Math.Floor(p.X), 0, Width - 1);
            int y = GameConfig.ClampInt((int)Math.Floor(p.Y), 0, Height - 1);
            return Cells[y * Width + x].FloorHeight;
        }

        public float CeilingHeightAt(Vec2 p)
        {
            int x = GameConfig.ClampInt((int)Math.Floor(p.X), 0, Width - 1);
            int y = GameConfig.ClampInt((int)Math.Floor(p.Y), 0, Height - 1);
            return Cells[y * Width + x].CeilingHeight;
        }

        public WallMaterial WallAt(Vec2 p)
        {
            int x = GameConfig.ClampInt((int)Math.Floor(p.X), 0, Width - 1);
            int y = GameConfig.ClampInt((int)Math.Floor(p.Y), 0, Height - 1);
            return Cells[y * Width + x].Wall;
        }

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
