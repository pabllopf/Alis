// --------------------------------------------------------------------------
//  File:PacManTypes.cs
//  Alis: PAC-MAN THE MAZE MASTER - core enums, directions, events and tile helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.PacMan
{
    /// <summary>Cardinal directions ordered by classic ghost tie-break priority (Up, Left, Down, Right).</summary>
    public enum Direction { None = -1, Up = 0, Left = 1, Down = 2, Right = 3 }

    public enum MazeVariant { Classic = 0, OpenCore = 1, TwinLanes = 2 }

    public enum GameMode { ClassicArcade = 0, Endless = 1, TimeAttack = 2, GhostChallenge = 3, CustomMaze = 4 }

    public enum GameState { Ready = 0, Playing = 1, Dying = 2, LevelTransition = 3, GameOver = 4, ChallengeWon = 5 }

    public enum GhostId { Blinky = 0, Pinky = 1, Inky = 2, Clyde = 3 }

    public enum GhostState { Home = 0, Exiting = 1, Scatter = 2, Chase = 3, Frightened = 4, Eaten = 5, Respawning = 6 }

    public enum FruitType { Cherry = 0, Strawberry = 1, Orange = 2, Apple = 3, Melon = 4, Galaxian = 5, Bell = 6, Key = 7 }

    public enum DifficultyPreset { Easy = 0, Normal = 1, Hard = 2, Expert = 3 }

    public enum GameEventType
    {
        PelletEaten, PowerPelletEaten, GhostEaten, FruitSpawned, FruitEaten, FruitExpired,
        ExtraLife, Death, LevelComplete, LevelStart, GameOver, ChallengeWon, FrightenedEnd, ModeChanged
    }

    /// <summary>Event emitted by simulation for audio, floating text and particle effects.</summary>
    public struct GameEvent
    {
        public GameEventType Type;
        public int Points;
        public float TileX;
        public float TileY;
        public int GhostIndex;
        public FruitType Fruit;
    }

    /// <summary>Simple RGBA color used by visual effects and floating score text.</summary>
    public struct Rgba
    {
        public byte R, G, B, A;
        public Rgba(int r, int g, int b, int a = 255) { R = (byte)r; G = (byte)g; B = (byte)b; A = (byte)a; }
    }

    public struct TilePoint
    {
        public int X;
        public int Y;
        public TilePoint(int x, int y) { X = x; Y = y; }
        public override string ToString() => "(" + X + "," + Y + ")";
    }

    public static class DirectionUtil
    {
        public static readonly Direction[] TieOrder = { Direction.Up, Direction.Left, Direction.Down, Direction.Right };
        private static readonly int[] DX = { 0, -1, 0, 1 };
        private static readonly int[] DY = { -1, 0, 1, 0 };

        public static int DXOf(Direction d) => d == Direction.None ? 0 : DX[(int)d];
        public static int DYOf(Direction d) => d == Direction.None ? 0 : DY[(int)d];
        public static Direction Opposite(Direction d)
        {
            switch (d)
            {
                case Direction.Up: return Direction.Down;
                case Direction.Down: return Direction.Up;
                case Direction.Left: return Direction.Right;
                case Direction.Right: return Direction.Left;
                default: return Direction.None;
            }
        }

        public static Direction FromDelta(int dx, int dy)
        {
            if (dx < 0) return Direction.Left;
            if (dx > 0) return Direction.Right;
            if (dy < 0) return Direction.Up;
            if (dy > 0) return Direction.Down;
            return Direction.None;
        }

        public static Direction Parse(char c)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'U': return Direction.Up;
                case 'D': return Direction.Down;
                case 'L': return Direction.Left;
                case 'R': return Direction.Right;
                default: return Direction.None;
            }
        }
    }

    public static class FruitCatalog
    {
        public static FruitType ForLevel(int level)
        {
            if (level <= 1) return FruitType.Cherry;
            if (level == 2) return FruitType.Strawberry;
            if (level <= 4) return FruitType.Orange;
            if (level <= 6) return FruitType.Apple;
            if (level <= 8) return FruitType.Melon;
            if (level <= 10) return FruitType.Galaxian;
            if (level <= 12) return FruitType.Bell;
            return FruitType.Key;
        }

        public static int Value(FruitType type)
        {
            switch (type)
            {
                case FruitType.Cherry: return 100;
                case FruitType.Strawberry: return 300;
                case FruitType.Orange: return 500;
                case FruitType.Apple: return 700;
                case FruitType.Melon: return 1000;
                case FruitType.Galaxian: return 2000;
                case FruitType.Bell: return 3000;
                default: return 5000;
            }
        }

        public static string Name(FruitType type)
        {
            switch (type)
            {
                case FruitType.Cherry: return "Cherry";
                case FruitType.Strawberry: return "Strawberry";
                case FruitType.Orange: return "Orange";
                case FruitType.Apple: return "Apple";
                case FruitType.Melon: return "Melon";
                case FruitType.Galaxian: return "Galaxian";
                case FruitType.Bell: return "Bell";
                default: return "Key";
            }
        }

        public static string SpriteName(FruitType type)
        {
            switch (type)
            {
                case FruitType.Cherry: return "Sprites/fruit_cherry.bmp";
                case FruitType.Strawberry: return "Sprites/fruit_strawberry.bmp";
                case FruitType.Orange: return "Sprites/fruit_orange.bmp";
                case FruitType.Apple: return "Sprites/fruit_apple.bmp";
                case FruitType.Melon: return "Sprites/fruit_melon.bmp";
                case FruitType.Galaxian: return "Sprites/fruit_galaxian.bmp";
                case FruitType.Bell: return "Sprites/fruit_bell.bmp";
                default: return "Sprites/fruit_key.bmp";
            }
        }

        public static int GhostEatScore(int chainIndex) => 200 << Math.Max(0, Math.Min(3, chainIndex));

        public static string ModeName(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.ClassicArcade: return "Classic Arcade";
                case GameMode.Endless: return "Endless";
                case GameMode.TimeAttack: return "Time Attack";
                case GameMode.GhostChallenge: return "Ghost Challenge";
                default: return "Custom Maze";
            }
        }

        public static string ModeDescription(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.ClassicArcade: return "Faithful arcade rules: 3 lives, extra life at 10,000, classic ghost timing, fruit and level progression.";
                case GameMode.Endless: return "Keep clearing mazes forever. Every five cleared levels awards an extra life while difficulty keeps scaling.";
                case GameMode.TimeAttack: return "Score as much as possible inside the countdown. Clearing a maze adds bonus seconds; running out of time ends the run.";
                case GameMode.GhostChallenge: return "Focused challenges built around ghost patterns, power pellets, survival and maze clearing.";
                default: return "Choose maze openings, a speed/frightened preset and starting lives for a custom run.";
            }
        }

        public static string VariantName(MazeVariant variant)
        {
            switch (variant)
            {
                case MazeVariant.OpenCore: return "Open Core";
                case MazeVariant.TwinLanes: return "Twin Lanes";
                default: return "Classic";
            }
        }
    }
}
