//  --------------------------------------------------------------------------
//  File:SpriteAnimation.cs
//  Alis: Aegean Wars — reusable sprite-sheet animation definitions and playback
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Alis.Core.Ecs.Components.Render;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation.Animation
{
    /// <summary>
    ///     Immutable description of one sprite-sheet animation clip: the sheet resource, grid
    ///     layout (columns and rows), first linear frame, frame count, playback speed and loop mode.
    /// </summary>
    public sealed class SpriteAnimationClip
    {
        /// <summary>Creates a clip description.</summary>
        /// <param name="name">Logical clip name.</param>
        /// <param name="resource">Sprite-sheet BMP loaded from the asset archive.</param>
        /// <param name="columns">Sheet columns.</param>
        /// <param name="rows">Sheet rows.</param>
        /// <param name="startFrame">Zero-based linear frame of the first cell (row-major from the top).</param>
        /// <param name="frameCount">Number of frames in the clip.</param>
        /// <param name="fps">Playback speed in frames per second.</param>
        /// <param name="loop">True to wrap at the end; false to hold the last frame.</param>
        public SpriteAnimationClip(string name, string resource, int columns, int rows, int startFrame,
            int frameCount, float fps, bool loop)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Clip name is required.", nameof(name));
            if (string.IsNullOrWhiteSpace(resource)) throw new ArgumentException("Clip resource is required.", nameof(resource));
            if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns));
            if (rows <= 0) throw new ArgumentOutOfRangeException(nameof(rows));
            if (startFrame < 0) throw new ArgumentOutOfRangeException(nameof(startFrame));
            if (frameCount <= 0) throw new ArgumentOutOfRangeException(nameof(frameCount));
            if (startFrame + frameCount > columns * rows)
            {
                throw new ArgumentOutOfRangeException(nameof(frameCount), "Clip exceeds the sheet grid.");
            }

            Name = name;
            Resource = resource;
            Columns = columns;
            Rows = rows;
            StartFrame = startFrame;
            FrameCount = frameCount;
            Fps = fps <= 0f ? 1f : fps;
            Loop = loop;
        }

        /// <summary>Logical clip name.</summary>
        public string Name { get; }

        /// <summary>Sprite-sheet resource name.</summary>
        public string Resource { get; }

        /// <summary>Sheet columns.</summary>
        public int Columns { get; }

        /// <summary>Sheet rows.</summary>
        public int Rows { get; }

        /// <summary>First linear frame index.</summary>
        public int StartFrame { get; }

        /// <summary>Frame count.</summary>
        public int FrameCount { get; }

        /// <summary>Playback speed in frames per second.</summary>
        public float Fps { get; }

        /// <summary>True when playback loops.</summary>
        public bool Loop { get; }

        /// <summary>Total duration of one pass in seconds.</summary>
        public float Duration => FrameCount / Fps;
    }

    /// <summary>
    ///     Lightweight frame counter for a <see cref="SpriteAnimationClip" />. Advances with real
    ///     delta time and writes the current cell's UV rectangle into an engine <see cref="Sprite" />.
    /// </summary>
    public sealed class SpriteAnimationPlayer
    {
        /// <summary>Active clip, or null before the first Play.</summary>
        public SpriteAnimationClip Clip { get; private set; }

        /// <summary>Zero-based frame inside the active clip.</summary>
        public int Frame { get; private set; }

        /// <summary>Sub-frame elapsed time in seconds.</summary>
        public float Elapsed { get; private set; }

        /// <summary>True after a non-looping clip reached its final frame.</summary>
        public bool Finished { get; private set; }

        /// <summary>True when a clip has been assigned.</summary>
        public bool HasClip => Clip != null;

        /// <summary>
        ///     Starts a clip. Re-playing the same clip is ignored unless <paramref name="restart" />
        ///     is true; switching to another clip always starts from frame zero.
        /// </summary>
        /// <param name="clip">Clip to play.</param>
        /// <param name="restart">True to reset the current clip to frame zero.</param>
        /// <returns>True when playback state changed.</returns>
        public bool Play(SpriteAnimationClip clip, bool restart = false)
        {
            if (clip == null)
            {
                return false;
            }

            if (!restart && ReferenceEquals(Clip, clip))
            {
                if (!Finished)
                {
                    return false;
                }
            }

            Clip = clip;
            Frame = 0;
            Elapsed = 0f;
            Finished = false;
            return true;
        }

        /// <summary>
        ///     Switches to another clip that represents the same animation in a different
        ///     direction without restarting the current frame. Falls back to a normal play when
        ///     the frame count differs.
        /// </summary>
        /// <param name="clip">Replacement clip.</param>
        /// <returns>True when playback state changed.</returns>
        public bool ReplaceClip(SpriteAnimationClip clip)
        {
            if (clip == null)
            {
                return false;
            }

            if (Clip == null || Clip.FrameCount != clip.FrameCount || Clip.Fps != clip.Fps)
            {
                return Play(clip, true);
            }

            Clip = clip;
            if (Frame >= clip.FrameCount)
            {
                Frame = clip.FrameCount - 1;
            }

            return true;
        }

        /// <summary>Advances playback by <paramref name="deltaTime" /> seconds.</summary>
        /// <param name="deltaTime">Real frame delta in seconds.</param>
        public void Update(float deltaTime)
        {
            if (Clip == null || Finished || float.IsNaN(deltaTime) || deltaTime <= 0f)
            {
                return;
            }

            Elapsed += deltaTime;
            float step = 1f / Clip.Fps;
            while (Elapsed >= step && !Finished)
            {
                Elapsed -= step;
                if (Frame + 1 < Clip.FrameCount)
                {
                    Frame++;
                }
                else if (Clip.Loop)
                {
                    Frame = 0;
                }
                else
                {
                    Frame = Clip.FrameCount - 1;
                    Finished = true;
                    Elapsed = 0f;
                }
            }
        }

        /// <summary>Copies the current cell rectangle to the sprite as UV coordinates.</summary>
        /// <param name="sprite">Target sprite whose texture is the clip's sheet.</param>
        public void Apply(ref Sprite sprite)
        {
            if (Clip == null)
            {
                return;
            }

            int linear = Clip.StartFrame + Frame;
            int column = linear % Clip.Columns;
            int row = linear / Clip.Columns;
            sprite.SetSheetFrame(column, row, Clip.Columns, Clip.Rows);
        }
    }

    /// <summary>
    ///     Catalogue of animation clips generated by <c>docs/scripts/macos/generate_animation_assets.py</c>.
    ///     Units use a 6×30 sheet (6 clips × 5 canonical facings; the runtime mirrors three of
    ///     them for all eight compass directions); buildings use a 4×8 sheet (idle/active × 4
    ///     2.5D facades); props, arrow and construction use 4×1 loops; world effects use the
    ///     4×24 <c>fx_world.bmp</c> atlas.
    /// </summary>
    public static class AnimationLibrary
    {
        /// <summary>Columns in every unit animation sheet.</summary>
        public const int UnitColumns = 6;
        /// <summary>Clip rows per canonical facing in a unit sheet.</summary>
        public const int UnitClipRows = 6;
        /// <summary>Number of canonical directional rows stored in a unit sheet.</summary>
        public const int UnitCanonicalDirections = 5;
        /// <summary>Total rows in every unit animation sheet (6 clips × 5 canonical facings).</summary>
        public const int UnitRows = UnitClipRows * UnitCanonicalDirections;
        /// <summary>Number of compass directions supported by the unit renderer.</summary>
        public const int UnitDirections = 8;
        /// <summary>Columns in every building animation sheet.</summary>
        public const int BuildingColumns = 4;
        /// <summary>Clip rows per building facade (idle and active).</summary>
        public const int BuildingClipRows = 2;
        /// <summary>Number of 2.5D facades stored in a building sheet.</summary>
        public const int BuildingDirections = 4;
        /// <summary>Total rows in every building animation sheet (2 clips × 4 facades).</summary>
        public const int BuildingRows = BuildingClipRows * BuildingDirections;
        /// <summary>Columns in every connection-aware wall/gate/tower sheet.</summary>
        public const int FortificationColumns = 4;
        /// <summary>Number of four-neighbour connection masks stored in a fortification sheet.</summary>
        public const int FortificationMasks = 16;
        /// <summary>Rows in a fortification sheet: 16 masks for state A and 16 for state B.</summary>
        public const int FortificationRows = FortificationMasks * 2;
        /// <summary>Frames in each animated fortification clip row.</summary>
        public const int FortificationFrames = 4;
        /// <summary>Columns in prop, construction, arrow and effect sheets.</summary>
        public const int EffectColumns = 4;
        /// <summary>Rows in the world effect atlas.</summary>
        public const int EffectRows = 24;

        /// <summary>Unit clip names in sheet-row order.</summary>
        public static readonly string[] UnitClipNames = { "idle", "walk", "attack", "work", "death", "cast" };

        /// <summary>World effect names in atlas-row order.</summary>
        public static readonly string[] EffectNames =
        {
            "slash", "thrust", "chop", "mine", "hammer", "hoe", "block", "impact", "dust", "smoke", "fire",
            "heal", "poison", "burn", "stun", "armor_break", "aura", "bow",
            "carry_wood", "carry_gold", "carry_food", "stone", "orb", "wreck"
        };

        /// <summary>Frames per second of each effect row in <see cref="EffectNames" /> order.</summary>
        private static readonly float[] EffectFps = { 16f, 16f, 14f, 14f, 14f, 12f, 14f, 16f, 10f, 6f, 10f, 8f, 8f, 10f, 8f, 8f, 8f, 16f, 6f, 6f, 6f, 14f, 12f, 8f };

        /// <summary>Loop flags of each effect row in <see cref="EffectNames" /> order.</summary>
        private static readonly bool[] EffectLoop =
        {
            false, false, false, false, false, false, false, false, false, true, true, true, true, true, true, true, true,
            false, true, true, true, false, false, false
        };

        /// <summary>Cached unit sheet names derived from static sprite file names.</summary>
        private static readonly ConcurrentDictionary<string, string> UnitSheetCache = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Cached building sheet names derived from building definition ids.</summary>
        private static readonly ConcurrentDictionary<string, string> BuildingSheetCache = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Cached equipment overlay sheet names.</summary>
        private static readonly ConcurrentDictionary<string, string> EquipmentSheetCache = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Cached unit clip tables indexed by [clip, canonical direction] for each sheet.</summary>
        private static readonly ConcurrentDictionary<string, SpriteAnimationClip[,]> UnitClipCache = new ConcurrentDictionary<string, SpriteAnimationClip[,]>(StringComparer.Ordinal);

        /// <summary>Cached building clip tables indexed by [active, facade] for each sheet.</summary>
        private static readonly ConcurrentDictionary<string, SpriteAnimationClip[,]> BuildingClipCache = new ConcurrentDictionary<string, SpriteAnimationClip[,]>(StringComparer.Ordinal);

        /// <summary>Cached fortification clip tables indexed by [state, connection mask] for each sheet.</summary>
        private static readonly ConcurrentDictionary<string, SpriteAnimationClip[,]> FortificationClipCache = new ConcurrentDictionary<string, SpriteAnimationClip[,]>(StringComparer.Ordinal);

        /// <summary>Cached ambient prop, water and animal clips keyed by resource name.</summary>
        private static readonly ConcurrentDictionary<string, SpriteAnimationClip> AmbientClipCache = new ConcurrentDictionary<string, SpriteAnimationClip>(StringComparer.Ordinal);

        /// <summary>Cached world effect clips in <see cref="EffectNames" /> order.</summary>
        private static readonly SpriteAnimationClip[] EffectClips = new SpriteAnimationClip[EffectNames.Length];

        /// <summary>Shared construction-site clip.</summary>
        private static readonly SpriteAnimationClip ConstructionClip = new SpriteAnimationClip("construct", "p_construction_sheet.bmp", 4, 1, 0, 4, 6f, true);

        /// <summary>Returns the animation-sheet resource name for a unit sprite file.</summary>
        /// <param name="spriteFile">Static sprite name such as <c>u_hoplite.bmp</c>.</param>
        /// <returns>Sheet name such as <c>u_hoplite_sheet.bmp</c>.</returns>
        public static string UnitSheet(string spriteFile)
        {
            if (string.IsNullOrWhiteSpace(spriteFile))
            {
                return string.Empty;
            }

            if (UnitSheetCache.TryGetValue(spriteFile, out string cached))
            {
                return cached;
            }

            string name = spriteFile.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase)
                ? spriteFile.Substring(0, spriteFile.Length - 4)
                : spriteFile;
            return UnitSheetCache.GetOrAdd(spriteFile, name + "_sheet.bmp");
        }

        /// <summary>Returns the animation-sheet resource name for a building definition.</summary>
        /// <param name="buildingDefId">Building definition id.</param>
        /// <returns>Sheet name such as <c>b_acropolis_sheet.bmp</c>.</returns>
        public static string BuildingSheet(string buildingDefId)
        {
            if (string.IsNullOrWhiteSpace(buildingDefId))
            {
                return string.Empty;
            }

            if (BuildingSheetCache.TryGetValue(buildingDefId, out string cached))
            {
                return cached;
            }

            return BuildingSheetCache.GetOrAdd(buildingDefId, "b_" + buildingDefId + "_sheet.bmp");
        }

        /// <summary>Returns the overlay animation-sheet resource name for an equipment piece.</summary>
        /// <param name="equipmentId">Equipment definition id such as <c>war_axe</c>.</param>
        /// <returns>Sheet name such as <c>e_war_axe_sheet.bmp</c>.</returns>
        public static string EquipmentSheet(string equipmentId)
        {
            if (string.IsNullOrWhiteSpace(equipmentId))
            {
                return string.Empty;
            }

            if (EquipmentSheetCache.TryGetValue(equipmentId, out string cached))
            {
                return cached;
            }

            return EquipmentSheetCache.GetOrAdd(equipmentId, "e_" + equipmentId + "_sheet.bmp");
        }

        /// <summary>
        ///     True for humanoid military units whose body sheet is generated without baked equipment
        ///     so the runtime composes the animated weapon and shield overlays of their live loadout.
        /// </summary>
        /// <param name="unitDefId">Unit definition id.</param>
        /// <returns>True when the unit uses equipment overlay sheets.</returns>
        public static bool UsesEquipmentOverlay(string unitDefId)
        {
            switch (unitDefId)
            {
                case "psiloi":
                case "spartiate":
                case "hoplite":
                case "leonidas":
                case "xerxes":
                case "inaros":
                case "mighty_nadsez":
                case "kara":
                case "noble":
                case "persian_archer":
                case "persian_spearman":
                case "immortal":
                case "pharaohs_guard":
                case "egyptian_archer":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Builds an equipment overlay clip with the same directional grid as unit sheets.</summary>
        /// <param name="sheetResource">Equipment sheet resource name.</param>
        /// <param name="clipName">Clip name from <see cref="UnitClipNames" />.</param>
        /// <param name="direction">Compass direction in [0, 7] clockwise from south.</param>
        /// <returns>Clip definition.</returns>
        public static SpriteAnimationClip EquipmentClip(string sheetResource, string clipName, int direction = 0)
        {
            return UnitClip(string.IsNullOrEmpty(sheetResource) ? "u_placeholder_sheet.bmp" : sheetResource, clipName, direction);
        }

        /// <summary>Maps one of the eight compass directions to its canonical stored row.</summary>
        /// <param name="direction">Direction in [0, 7] clockwise from south.</param>
        /// <returns>Canonical row in [0, 4].</returns>
        public static int CanonicalDirection(int direction)
        {
            int d = NormalizeDirection(direction);
            return d <= 4 ? d : 8 - d;
        }

        /// <summary>True when a compass direction must be horizontally mirrored at runtime.</summary>
        /// <param name="direction">Direction in [0, 7] clockwise from south.</param>
        /// <returns>True for south-west, west and north-west.</returns>
        public static bool DirectionNeedsMirror(int direction) => NormalizeDirection(direction) > 4;

        /// <summary>Normalizes any integer into the eight compass directions.</summary>
        /// <param name="direction">Raw direction index.</param>
        /// <returns>Direction in [0, 7].</returns>
        public static int NormalizeDirection(int direction) => ((direction % UnitDirections) + UnitDirections) % UnitDirections;

        /// <summary>
        ///     Converts a simulation facing angle (radians, x right / y down) to a compass direction
        ///     clockwise from south: 0 south, 1 south-east, 2 east, 3 north-east, 4 north, 5 north-west,
        ///     6 west, 7 south-west.
        /// </summary>
        /// <param name="facingRadians">Simulation facing angle in radians.</param>
        /// <returns>Compass direction in [0, 7].</returns>
        public static int UnitDirection(float facingRadians)
        {
            float dx = MathF.Cos(facingRadians);
            float dy = MathF.Sin(facingRadians);
            if (!float.IsFinite(dx) || !float.IsFinite(dy))
            {
                return 0;
            }

            if (MathF.Abs(dx) < 0.0001f && MathF.Abs(dy) < 0.0001f)
            {
                return 0;
            }

            return NormalizeDirection((int) MathF.Round(MathF.Atan2(dx, dy) / (MathF.PI / 4f)));
        }

        /// <summary>Builds a unit clip for the default south-facing canonical row.</summary>
        /// <param name="sheetResource">Unit sheet resource name.</param>
        /// <param name="clipName">Clip name from <see cref="UnitClipNames" />.</param>
        /// <returns>Clip definition.</returns>
        public static SpriteAnimationClip UnitClip(string sheetResource, string clipName)
        {
            return UnitClip(sheetResource, clipName, 0);
        }

        /// <summary>Builds a unit clip for one of the eight compass directions.</summary>
        /// <param name="sheetResource">Unit sheet resource name.</param>
        /// <param name="clipName">Clip name from <see cref="UnitClipNames" />.</param>
        /// <param name="direction">Compass direction in [0, 7] clockwise from south.</param>
        /// <returns>Clip definition.</returns>
        public static SpriteAnimationClip UnitClip(string sheetResource, string clipName, int direction)
        {
            string key = string.IsNullOrEmpty(sheetResource) ? "u_placeholder_sheet.bmp" : sheetResource;
            SpriteAnimationClip[,] table = UnitClipCache.GetOrAdd(key, CreateUnitClipTable);
            int clipIndex = ClipIndex(clipName);
            int dir = CanonicalDirection(direction);
            SpriteAnimationClip cached = table[clipIndex, dir];
            if (cached != null)
            {
                return cached;
            }

            lock (table)
            {
                cached = table[clipIndex, dir];
                if (cached == null)
                {
                    cached = CreateUnitClip(key, clipIndex, dir);
                    table[clipIndex, dir] = cached;
                }
            }

            return cached;
        }

        /// <summary>
        /// Creates the unit clip table using the specified sheet
        /// </summary>
        /// <param name="sheet">The sheet</param>
        /// <returns>The sprite animation clip</returns>
        private static SpriteAnimationClip[,] CreateUnitClipTable(string sheet)
        {
            return new SpriteAnimationClip[UnitClipRows, UnitCanonicalDirections];
        }

        /// <summary>
        /// Clips the index using the specified clip name
        /// </summary>
        /// <param name="clipName">The clip name</param>
        /// <returns>The int</returns>
        private static int ClipIndex(string clipName)
        {
            switch (clipName)
            {
                case "walk": return 1;
                case "attack": return 2;
                case "work": return 3;
                case "death": return 4;
                case "cast": return 5;
                default: return 0;
            }
        }

        /// <summary>
        /// Creates the unit clip using the specified sheet resource
        /// </summary>
        /// <param name="sheetResource">The sheet resource</param>
        /// <param name="clipIndex">The clip index</param>
        /// <param name="canonicalDirection">The canonical direction</param>
        /// <returns>The sprite animation clip</returns>
        private static SpriteAnimationClip CreateUnitClip(string sheetResource, int clipIndex, int canonicalDirection)
        {
            int rowOffset = canonicalDirection * UnitClipRows;
            switch (clipIndex)
            {
                case 1:
                    return new SpriteAnimationClip("walk", sheetResource, UnitColumns, UnitRows, (rowOffset + 1) * UnitColumns, 6, 12f, true);
                case 2:
                    return new SpriteAnimationClip("attack", sheetResource, UnitColumns, UnitRows, (rowOffset + 2) * UnitColumns, 4, 14f, true);
                case 3:
                    return new SpriteAnimationClip("work", sheetResource, UnitColumns, UnitRows, (rowOffset + 3) * UnitColumns, 4, 9f, true);
                case 4:
                    return new SpriteAnimationClip("death", sheetResource, UnitColumns, UnitRows, (rowOffset + 4) * UnitColumns, 5, 10f, false);
                case 5:
                    return new SpriteAnimationClip("cast", sheetResource, UnitColumns, UnitRows, (rowOffset + 5) * UnitColumns, 4, 10f, true);
                default:
                    return new SpriteAnimationClip("idle", sheetResource, UnitColumns, UnitRows, rowOffset * UnitColumns, 4, 6f, true);
            }
        }

        /// <summary>Builds a building clip for the default front facade.</summary>
        /// <param name="sheetResource">Building sheet resource name.</param>
        /// <param name="active">True for the faster production/working row.</param>
        /// <returns>Clip definition.</returns>
        public static SpriteAnimationClip BuildingClip(string sheetResource, bool active)
        {
            return BuildingClip(sheetResource, active, 0);
        }

        /// <summary>Builds a building clip for one of the four 2.5D facades.</summary>
        /// <param name="sheetResource">Building sheet resource name.</param>
        /// <param name="active">True for the faster production/working row.</param>
        /// <param name="direction">Facade orientation in [0, 3].</param>
        /// <returns>Clip definition.</returns>
        public static SpriteAnimationClip BuildingClip(string sheetResource, bool active, int direction)
        {
            int facade = ((direction % BuildingDirections) + BuildingDirections) % BuildingDirections;
            int activeIndex = active ? 1 : 0;
            SpriteAnimationClip[,] table = BuildingClipCache.GetOrAdd(sheetResource, _ => new SpriteAnimationClip[BuildingClipRows, BuildingDirections]);
            SpriteAnimationClip cached = table[activeIndex, facade];
            if (cached != null)
            {
                return cached;
            }

            lock (table)
            {
                cached = table[activeIndex, facade];
                if (cached == null)
                {
                    int row = facade * BuildingClipRows + activeIndex;
                    cached = active
                        ? new SpriteAnimationClip("active", sheetResource, BuildingColumns, BuildingRows, row * BuildingColumns, 4, 8f, true)
                        : new SpriteAnimationClip("idle", sheetResource, BuildingColumns, BuildingRows, row * BuildingColumns, 4, 4f, true);
                    table[activeIndex, facade] = cached;
                }
            }

            return cached;
        }

        /// <summary>True for wall, gate and tower definition ids that use connection-aware sheets.</summary>
        /// <param name="buildingDefId">Building definition id.</param>
        /// <returns>True when the id is a fortification.</returns>
        public static bool UsesFortificationSheet(string buildingDefId)
        {
            switch (buildingDefId)
            {
                case "wooden_wall":
                case "stone_wall":
                case "gate":
                case "watchtower":
                case "persian_wooden_wall":
                case "persian_stone_wall":
                case "persian_gate":
                case "persian_watchtower":
                case "egyptian_wooden_wall":
                case "egyptian_stone_wall":
                case "egyptian_gate":
                case "egyptian_watchtower":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Builds a clip for a connection-aware wall/gate/tower mask and state row.</summary>
        /// <param name="sheetResource">Fortification sheet resource name.</param>
        /// <param name="connectionMask">North/east/south/west bitmask in [0, 15].</param>
        /// <param name="state">0 for gates closed or walls/towers idle, 1 for gates open or towers occupied.</param>
        /// <returns>Clip definition with four animation frames.</returns>
        public static SpriteAnimationClip FortificationClip(string sheetResource, int connectionMask, int state = 0)
        {
            int mask = ((connectionMask % FortificationMasks) + FortificationMasks) % FortificationMasks;
            int clampedState = state == 0 ? 0 : 1;
            SpriteAnimationClip[,] table = FortificationClipCache.GetOrAdd(sheetResource, _ => new SpriteAnimationClip[2, FortificationMasks]);
            SpriteAnimationClip cached = table[clampedState, mask];
            if (cached != null)
            {
                return cached;
            }

            lock (table)
            {
                cached = table[clampedState, mask];
                if (cached == null)
                {
                    int row = clampedState * FortificationMasks + mask;
                    string name = clampedState == 0 ? "link_idle" : "link_active";
                    cached = new SpriteAnimationClip(name, sheetResource, FortificationColumns, FortificationRows,
                        row * FortificationColumns, FortificationFrames, 4f, true);
                    table[clampedState, mask] = cached;
                }
            }

            return cached;
        }

        /// <summary>Construction-site loop.</summary>
        /// <returns>Clip definition.</returns>
        public static SpriteAnimationClip Construction()
        {
            return ConstructionClip;
        }

        /// <summary>Returns the ambient sheet clip for a prop or projectile resource.</summary>
        /// <param name="resource">Sheet resource name.</param>
        /// <returns>Clip definition.</returns>
        public static SpriteAnimationClip Ambient(string resource)
        {
            string key = resource ?? string.Empty;
            if (AmbientClipCache.TryGetValue(key, out SpriteAnimationClip cached))
            {
                return cached;
            }

            switch (key)
            {
                case "p_tree_sheet.bmp":
                    cached = new SpriteAnimationClip("sway", key, 4, 1, 0, 4, 4f, true);
                    break;
                case "p_gold_sheet.bmp":
                    cached = new SpriteAnimationClip("glint", key, 4, 1, 0, 4, 5f, true);
                    break;
                case "p_hunt_sheet.bmp":
                    cached = new SpriteAnimationClip("graze", key, 4, 1, 0, 4, 4f, true);
                    break;
                case "p_water_sheet.bmp":
                    cached = new SpriteAnimationClip("ripple", key, 4, 1, 0, 4, 5f, true);
                    break;
                case "p_arrow_sheet.bmp":
                    cached = new SpriteAnimationClip("fly", key, 4, 1, 0, 4, 16f, true);
                    break;
                case "p_construction_sheet.bmp":
                    return Construction();
                default:
                    cached = new SpriteAnimationClip("loop", key, 4, 1, 0, 4, 6f, true);
                    break;
            }

            return AmbientClipCache.GetOrAdd(key, cached);
        }

        /// <summary>Arrow projectile flight clip.</summary>
        /// <returns>Clip definition.</returns>
        public static SpriteAnimationClip Projectile()
        {
            return Ambient("p_arrow_sheet.bmp");
        }

        /// <summary>Fire torch projectile flight clip (animated flame from the world effect atlas).</summary>
        /// <returns>Clip definition.</returns>
        public static SpriteAnimationClip TorchProjectile()
        {
            return Effect("fire");
        }

        /// <summary>Looks up a world effect clip in the <c>fx_world.bmp</c> atlas.</summary>
        /// <param name="effectName">Effect name from <see cref="EffectNames" />.</param>
        /// <returns>Clip definition.</returns>
        public static SpriteAnimationClip Effect(string effectName)
        {
            int index = Array.IndexOf(EffectNames, effectName);
            if (index < 0)
            {
                index = 0;
            }

            SpriteAnimationClip cached = EffectClips[index];
            if (cached != null)
            {
                return cached;
            }

            lock (EffectClips)
            {
                cached = EffectClips[index];
                if (cached == null)
                {
                    cached = new SpriteAnimationClip(EffectNames[index], "fx_world.bmp", EffectColumns, EffectRows,
                        index * EffectColumns, EffectColumns, EffectFps[index], EffectLoop[index]);
                    EffectClips[index] = cached;
                }
            }

            return cached;
        }

        /// <summary>Enumerates every effect name defined by the library.</summary>
        /// <returns>Read-only list of effect names.</returns>
        public static IReadOnlyList<string> AllEffectNames() => EffectNames;
    }
}
