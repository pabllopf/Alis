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
    public enum Direction { /// <summary>
/// The none direction
/// </summary>
None = -1, /// <summary>
/// The up direction
/// </summary>
Up = 0, /// <summary>
/// The left direction
/// </summary>
Left = 1, /// <summary>
/// The down direction
/// </summary>
Down = 2, /// <summary>
/// The right direction
/// </summary>
Right = 3 }

    /// <summary>
    /// The maze variant enum
    /// </summary>
    public enum MazeVariant { /// <summary>
/// The classic maze variant
/// </summary>
Classic = 0, /// <summary>
/// The open core maze variant
/// </summary>
OpenCore = 1, /// <summary>
/// The twin lanes maze variant
/// </summary>
TwinLanes = 2 }

    /// <summary>
    /// The game mode enum
    /// </summary>
    public enum GameMode { /// <summary>
/// The classic arcade game mode
/// </summary>
ClassicArcade = 0, /// <summary>
/// The endless game mode
/// </summary>
Endless = 1, /// <summary>
/// The time attack game mode
/// </summary>
TimeAttack = 2, /// <summary>
/// The ghost challenge game mode
/// </summary>
GhostChallenge = 3, /// <summary>
/// The custom maze game mode
/// </summary>
CustomMaze = 4 }

    /// <summary>
    /// The game state enum
    /// </summary>
    public enum GameState { /// <summary>
/// The ready game state
/// </summary>
Ready = 0, /// <summary>
/// The playing game state
/// </summary>
Playing = 1, /// <summary>
/// The dying game state
/// </summary>
Dying = 2, /// <summary>
/// The level transition game state
/// </summary>
LevelTransition = 3, /// <summary>
/// The game over game state
/// </summary>
GameOver = 4, /// <summary>
/// The challenge won game state
/// </summary>
ChallengeWon = 5 }

    /// <summary>
    /// The ghost id enum
    /// </summary>
    public enum GhostId { /// <summary>
/// The blinky ghost id
/// </summary>
Blinky = 0, /// <summary>
/// The pinky ghost id
/// </summary>
Pinky = 1, /// <summary>
/// The inky ghost id
/// </summary>
Inky = 2, /// <summary>
/// The clyde ghost id
/// </summary>
Clyde = 3 }

    /// <summary>
    /// The ghost state enum
    /// </summary>
    public enum GhostState { /// <summary>
/// The home ghost state
/// </summary>
Home = 0, /// <summary>
/// The exiting ghost state
/// </summary>
Exiting = 1, /// <summary>
/// The scatter ghost state
/// </summary>
Scatter = 2, /// <summary>
/// The chase ghost state
/// </summary>
Chase = 3, /// <summary>
/// The frightened ghost state
/// </summary>
Frightened = 4, /// <summary>
/// The eaten ghost state
/// </summary>
Eaten = 5, /// <summary>
/// The respawning ghost state
/// </summary>
Respawning = 6 }

    /// <summary>
    /// The fruit type enum
    /// </summary>
    public enum FruitType { /// <summary>
/// The cherry fruit type
/// </summary>
Cherry = 0, /// <summary>
/// The strawberry fruit type
/// </summary>
Strawberry = 1, /// <summary>
/// The orange fruit type
/// </summary>
Orange = 2, /// <summary>
/// The apple fruit type
/// </summary>
Apple = 3, /// <summary>
/// The melon fruit type
/// </summary>
Melon = 4, /// <summary>
/// The galaxian fruit type
/// </summary>
Galaxian = 5, /// <summary>
/// The bell fruit type
/// </summary>
Bell = 6, /// <summary>
/// The key fruit type
/// </summary>
Key = 7 }

    /// <summary>
    /// The difficulty preset enum
    /// </summary>
    public enum DifficultyPreset { /// <summary>
/// The easy difficulty preset
/// </summary>
Easy = 0, /// <summary>
/// The normal difficulty preset
/// </summary>
Normal = 1, /// <summary>
/// The hard difficulty preset
/// </summary>
Hard = 2, /// <summary>
/// The expert difficulty preset
/// </summary>
Expert = 3 }

    /// <summary>
    /// The game event type enum
    /// </summary>
    public enum GameEventType
    {
        /// <summary>
        /// The pellet eaten game event type
        /// </summary>
        PelletEaten, /// <summary>
/// The power pellet eaten game event type
/// </summary>
PowerPelletEaten, /// <summary>
/// The ghost eaten game event type
/// </summary>
GhostEaten, /// <summary>
/// The fruit spawned game event type
/// </summary>
FruitSpawned, /// <summary>
/// The fruit eaten game event type
/// </summary>
FruitEaten, /// <summary>
/// The fruit expired game event type
/// </summary>
FruitExpired,
        /// <summary>
        /// The extra life game event type
        /// </summary>
        ExtraLife, /// <summary>
/// The death game event type
/// </summary>
Death, /// <summary>
/// The level complete game event type
/// </summary>
LevelComplete, /// <summary>
/// The level start game event type
/// </summary>
LevelStart, /// <summary>
/// The game over game event type
/// </summary>
GameOver, /// <summary>
/// The challenge won game event type
/// </summary>
ChallengeWon, /// <summary>
/// The frightened end game event type
/// </summary>
FrightenedEnd, /// <summary>
/// The mode changed game event type
/// </summary>
ModeChanged
    }

    /// <summary>Event emitted by simulation for audio, floating text and particle effects.</summary>
    public struct GameEvent
    {
        /// <summary>
        /// The type
        /// </summary>
        public GameEventType Type;
        /// <summary>
        /// The points
        /// </summary>
        public int Points;
        /// <summary>
        /// The tile
        /// </summary>
        public float TileX;
        /// <summary>
        /// The tile
        /// </summary>
        public float TileY;
        /// <summary>
        /// The ghost index
        /// </summary>
        public int GhostIndex;
        /// <summary>
        /// The fruit
        /// </summary>
        public FruitType Fruit;
    }

    /// <summary>Simple RGBA color used by visual effects and floating score text.</summary>
    public struct Rgba
    {
        /// <summary>
        /// The 
        /// </summary>
        public byte R, G, B, A;
        /// <summary>
        /// Initializes a new instance of the <see cref="Rgba"/> class
        /// </summary>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="a">The </param>
        public Rgba(int r, int g, int b, int a = 255) { R = (byte)r; G = (byte)g; B = (byte)b; A = (byte)a; }
    }

    /// <summary>
    /// The tile point
    /// </summary>
    public struct TilePoint
    {
        /// <summary>
        /// The 
        /// </summary>
        public int X;
        /// <summary>
        /// The 
        /// </summary>
        public int Y;
        /// <summary>
        /// Initializes a new instance of the <see cref="TilePoint"/> class
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        public TilePoint(int x, int y) { X = x; Y = y; }
        /// <summary>
        /// Returns the string
        /// </summary>
        /// <returns>The string</returns>
        public override string ToString() => "(" + X + "," + Y + ")";
    }

    /// <summary>
    /// The direction util class
    /// </summary>
    public static class DirectionUtil
    {
        /// <summary>
        /// The right
        /// </summary>
        public static readonly Direction[] TieOrder = { Direction.Up, Direction.Left, Direction.Down, Direction.Right };
        /// <summary>
        /// The dx
        /// </summary>
        private static readonly int[] DX = { 0, -1, 0, 1 };
        /// <summary>
        /// The dy
        /// </summary>
        private static readonly int[] DY = { -1, 0, 1, 0 };

        /// <summary>
        /// Dxes the of using the specified d
        /// </summary>
        /// <param name="d">The </param>
        /// <returns>The int</returns>
        public static int DXOf(Direction d) => d == Direction.None ? 0 : DX[(int)d];
        /// <summary>
        /// Dys the of using the specified d
        /// </summary>
        /// <param name="d">The </param>
        /// <returns>The int</returns>
        public static int DYOf(Direction d) => d == Direction.None ? 0 : DY[(int)d];
        /// <summary>
        /// Opposites the d
        /// </summary>
        /// <param name="d">The </param>
        /// <returns>The direction</returns>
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

        /// <summary>
        /// Creates the delta using the specified dx
        /// </summary>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <returns>The direction</returns>
        public static Direction FromDelta(int dx, int dy)
        {
            if (dx < 0) return Direction.Left;
            if (dx > 0) return Direction.Right;
            if (dy < 0) return Direction.Up;
            if (dy > 0) return Direction.Down;
            return Direction.None;
        }

        /// <summary>
        /// Parses the c
        /// </summary>
        /// <param name="c">The </param>
        /// <returns>The direction</returns>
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

    /// <summary>
    /// The fruit catalog class
    /// </summary>
    public static class FruitCatalog
    {
        /// <summary>
        /// Fors the level using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        /// <returns>The fruit type</returns>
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

        /// <summary>
        /// Values the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The int</returns>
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

        /// <summary>
        /// Names the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Sprites the name using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Ghosts the eat score using the specified chain index
        /// </summary>
        /// <param name="chainIndex">The chain index</param>
        /// <returns>The int</returns>
        public static int GhostEatScore(int chainIndex) => 200 << Math.Max(0, Math.Min(3, chainIndex));

        /// <summary>
        /// Modes the name using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Modes the description using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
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

        /// <summary>
        /// Variants the name using the specified variant
        /// </summary>
        /// <param name="variant">The variant</param>
        /// <returns>The string</returns>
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
