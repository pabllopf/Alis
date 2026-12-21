//  --------------------------------------------------------------------------
//  File:SpriteAnimation.cs
//  Alis: Guerras del Egeo — reusable sprite-sheet animation definitions and playback
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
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
    ///     Catalogue of animation clips generated by <c>tools/generate_animation_assets.py</c>.
    ///     Units use a 6×6 sheet (idle, walk, attack, work, death, cast); buildings use a 4×2
    ///     sheet (idle, active); props, arrow and construction use 4×1 loops; world effects use
    ///     the 4×21 <c>fx_world.bmp</c> atlas.
    /// </summary>
    public static class AnimationLibrary
    {
        /// <summary>Columns in every unit animation sheet.</summary>
        public const int UnitColumns = 6;
        /// <summary>Rows in every unit animation sheet.</summary>
        public const int UnitRows = 6;
        /// <summary>Columns in every building animation sheet.</summary>
        public const int BuildingColumns = 4;
        /// <summary>Rows in every building animation sheet.</summary>
        public const int BuildingRows = 2;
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

        /// <summary>Returns the animation-sheet resource name for a unit sprite file.</summary>
        /// <param name="spriteFile">Static sprite name such as <c>u_hoplite.bmp</c>.</param>
        /// <returns>Sheet name such as <c>u_hoplite_sheet.bmp</c>.</returns>
        public static string UnitSheet(string spriteFile)
        {
            if (string.IsNullOrWhiteSpace(spriteFile))
            {
                return string.Empty;
            }

            string name = spriteFile.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase)
                ? spriteFile.Substring(0, spriteFile.Length - 4)
                : spriteFile;
            return name + "_sheet.bmp";
        }

        /// <summary>Returns the animation-sheet resource name for a building definition.</summary>
        /// <param name="buildingDefId">Building definition id.</param>
        /// <returns>Sheet name such as <c>b_acropolis_sheet.bmp</c>.</returns>
        public static string BuildingSheet(string buildingDefId)
        {
            return string.IsNullOrWhiteSpace(buildingDefId) ? string.Empty : "b_" + buildingDefId + "_sheet.bmp";
        }

        /// <summary>Builds a unit clip (idle, walk, attack, work, death or cast).</summary>
        /// <param name="sheetResource">Unit sheet resource name.</param>
        /// <param name="clipName">Clip name from <see cref="UnitClipNames" />.</param>
        /// <returns>Clip definition.</returns>
        public static SpriteAnimationClip UnitClip(string sheetResource, string clipName)
        {
            string key = clipName ?? "idle";
            switch (key)
            {
                case "walk":
                    return new SpriteAnimationClip("walk", sheetResource, UnitColumns, UnitRows, 6, 6, 12f, true);
                case "attack":
                    return new SpriteAnimationClip("attack", sheetResource, UnitColumns, UnitRows, 12, 4, 14f, true);
                case "work":
                    return new SpriteAnimationClip("work", sheetResource, UnitColumns, UnitRows, 18, 4, 9f, true);
                case "death":
                    return new SpriteAnimationClip("death", sheetResource, UnitColumns, UnitRows, 24, 5, 10f, false);
                case "cast":
                    return new SpriteAnimationClip("cast", sheetResource, UnitColumns, UnitRows, 30, 4, 10f, true);
                default:
                    return new SpriteAnimationClip("idle", sheetResource, UnitColumns, UnitRows, 0, 4, 6f, true);
            }
        }

        /// <summary>Builds a building clip (idle or active row).</summary>
        /// <param name="sheetResource">Building sheet resource name.</param>
        /// <param name="active">True for the faster production/working row.</param>
        /// <returns>Clip definition.</returns>
        public static SpriteAnimationClip BuildingClip(string sheetResource, bool active)
        {
            return active
                ? new SpriteAnimationClip("active", sheetResource, BuildingColumns, BuildingRows, 4, 4, 8f, true)
                : new SpriteAnimationClip("idle", sheetResource, BuildingColumns, BuildingRows, 0, 4, 4f, true);
        }

        /// <summary>Construction-site loop.</summary>
        /// <returns>Clip definition.</returns>
        public static SpriteAnimationClip Construction()
        {
            return new SpriteAnimationClip("construct", "p_construction_sheet.bmp", 4, 1, 0, 4, 6f, true);
        }

        /// <summary>Returns the ambient sheet clip for a prop or projectile resource.</summary>
        /// <param name="resource">Sheet resource name.</param>
        /// <returns>Clip definition.</returns>
        public static SpriteAnimationClip Ambient(string resource)
        {
            switch (resource)
            {
                case "p_tree_sheet.bmp":
                    return new SpriteAnimationClip("sway", resource, 4, 1, 0, 4, 4f, true);
                case "p_gold_sheet.bmp":
                    return new SpriteAnimationClip("glint", resource, 4, 1, 0, 4, 5f, true);
                case "p_hunt_sheet.bmp":
                    return new SpriteAnimationClip("graze", resource, 4, 1, 0, 4, 4f, true);
                case "p_water_sheet.bmp":
                    return new SpriteAnimationClip("ripple", resource, 4, 1, 0, 4, 5f, true);
                case "p_arrow_sheet.bmp":
                    return new SpriteAnimationClip("fly", resource, 4, 1, 0, 4, 16f, true);
                case "p_construction_sheet.bmp":
                    return Construction();
                default:
                    return new SpriteAnimationClip("loop", resource, 4, 1, 0, 4, 6f, true);
            }
        }

        /// <summary>Arrow projectile flight clip.</summary>
        /// <returns>Clip definition.</returns>
        public static SpriteAnimationClip Projectile()
        {
            return Ambient("p_arrow_sheet.bmp");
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

            return new SpriteAnimationClip(EffectNames[index], "fx_world.bmp", EffectColumns, EffectRows,
                index * EffectColumns, EffectColumns, EffectFps[index], EffectLoop[index]);
        }

        /// <summary>Enumerates every effect name defined by the library.</summary>
        /// <returns>Read-only list of effect names.</returns>
        public static IReadOnlyList<string> AllEffectNames() => EffectNames;
    }
}
