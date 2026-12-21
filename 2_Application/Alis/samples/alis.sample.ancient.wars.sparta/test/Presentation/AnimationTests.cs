//  --------------------------------------------------------------------------
//  File:AnimationTests.cs
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Ecs.Components.Render;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation.Animation;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Presentation
{
    /// <summary>Tests the sprite-sheet animation catalogue and playback logic.</summary>
    public class AnimationTests
    {
        /// <summary>Sheet naming helpers map static sprites to their animation sheets.</summary>
        [Fact]
        public void SheetNamesShouldFollowConvention()
        {
            Assert.Equal("u_hoplite_sheet.bmp", AnimationLibrary.UnitSheet("u_hoplite.bmp"));
            Assert.Equal("u_sacred_panther_sheet.bmp", AnimationLibrary.UnitSheet("u_sacred_panther"));
            Assert.Equal(string.Empty, AnimationLibrary.UnitSheet(""));
            Assert.Equal("b_acropolis_sheet.bmp", AnimationLibrary.BuildingSheet("acropolis"));
            Assert.Equal(string.Empty, AnimationLibrary.BuildingSheet(null));
        }

        /// <summary>Every unit clip stays inside the 6x6 sheet and defines coherent playback metadata.</summary>
        [Fact]
        public void UnitClipsShouldFitTheSheetAndCoverAllRows()
        {
            HashSet<int> rows = new HashSet<int>();
            foreach (string clipName in AnimationLibrary.UnitClipNames)
            {
                SpriteAnimationClip clip = AnimationLibrary.UnitClip("u_hoplite_sheet.bmp", clipName);
                Assert.Equal(clipName, clip.Name);
                Assert.Equal("u_hoplite_sheet.bmp", clip.Resource);
                Assert.Equal(AnimationLibrary.UnitColumns, clip.Columns);
                Assert.Equal(AnimationLibrary.UnitRows, clip.Rows);
                Assert.True(clip.StartFrame >= 0);
                Assert.True(clip.StartFrame + clip.FrameCount <= clip.Columns * clip.Rows);
                Assert.True(clip.Fps > 0f);
                Assert.True(clip.Duration > 0f);
                rows.Add(clip.StartFrame / clip.Columns);
                Assert.Equal(clipName == "death" ? 5 : (clipName == "walk" ? 6 : 4), clip.FrameCount);
                Assert.Equal(clipName != "death", clip.Loop);
            }

            Assert.Equal(6, rows.Count);
            SpriteAnimationClip fallback = AnimationLibrary.UnitClip("u_test_sheet.bmp", "unknown");
            Assert.Equal("idle", fallback.Name);
        }

        /// <summary>Building idle/active rows and ambient sheets are valid.</summary>
        [Fact]
        public void BuildingAndAmbientClipsShouldBeValid()
        {
            SpriteAnimationClip idle = AnimationLibrary.BuildingClip("b_acropolis_sheet.bmp", false);
            SpriteAnimationClip active = AnimationLibrary.BuildingClip("b_acropolis_sheet.bmp", true);
            Assert.Equal(0, idle.StartFrame);
            Assert.Equal(4, active.StartFrame);
            Assert.Equal(0, idle.StartFrame);
            Assert.Equal(AnimationLibrary.BuildingColumns, idle.FrameCount);
            Assert.Equal(AnimationLibrary.BuildingColumns, active.StartFrame);
            Assert.Equal(AnimationLibrary.BuildingColumns * 2, active.StartFrame + active.FrameCount);
            Assert.True(idle.Loop && active.Loop);
            Assert.True(active.Fps > idle.Fps);

            foreach (string resource in new[]
                     {
                         "p_tree_sheet.bmp", "p_gold_sheet.bmp", "p_hunt_sheet.bmp", "p_water_sheet.bmp",
                         "p_arrow_sheet.bmp", "p_construction_sheet.bmp"
                     })
            {
                SpriteAnimationClip clip = AnimationLibrary.Ambient(resource);
                Assert.Equal(resource, clip.Resource);
                Assert.Equal(4, clip.Columns);
                Assert.Equal(1, clip.Rows);
                Assert.Equal(4, clip.FrameCount);
                Assert.True(clip.Loop);
            }

            Assert.Equal("p_arrow_sheet.bmp", AnimationLibrary.Projectile().Resource);
            Assert.Equal("construct", AnimationLibrary.Construction().Name);
        }

        /// <summary>The world effect atlas exposes all 21 rows with unique names and valid ranges.</summary>
        [Fact]
        public void EffectAtlasShouldCoverEveryRow()
        {
            Assert.Equal(24, AnimationLibrary.EffectNames.Length);
            HashSet<string> names = new HashSet<string>();
            foreach (string name in AnimationLibrary.EffectNames)
            {
                Assert.True(names.Add(name), "Duplicate effect " + name);
                SpriteAnimationClip clip = AnimationLibrary.Effect(name);
                Assert.Equal(name, clip.Name);
                Assert.Equal("fx_world.bmp", clip.Resource);
                Assert.Equal(AnimationLibrary.EffectColumns, clip.Columns);
                Assert.Equal(AnimationLibrary.EffectRows, clip.Rows);
                Assert.Equal(4, clip.FrameCount);
                Assert.True(clip.StartFrame >= 0);
                Assert.True(clip.StartFrame + clip.FrameCount <= clip.Columns * clip.Rows);
                Assert.True(clip.Fps > 0f);
                int row = clip.StartFrame / AnimationLibrary.EffectColumns;
                Assert.InRange(row, 0, AnimationLibrary.EffectRows - 1);
            }

            Assert.Equal("slash", AnimationLibrary.Effect("unknown").Name);
            Assert.False(AnimationLibrary.Effect("slash").Loop);
            Assert.True(AnimationLibrary.Effect("smoke").Loop);
            Assert.True(AnimationLibrary.Effect("fire").Loop);
            Assert.False(AnimationLibrary.Effect("chop").Loop);
            Assert.Equal(20 * 4, AnimationLibrary.Effect("carry_food").StartFrame);
            Assert.Equal(21 * 4, AnimationLibrary.Effect("stone").StartFrame);
            Assert.Equal(22 * 4, AnimationLibrary.Effect("orb").StartFrame);
            Assert.Equal(23 * 4, AnimationLibrary.Effect("wreck").StartFrame);
            Assert.False(AnimationLibrary.Effect("wreck").Loop);
            Assert.Equal(18 * 4, AnimationLibrary.Effect("carry_wood").StartFrame);
        }

        /// <summary>Players loop clips, clamp one-shots and write UVs with the frame size.</summary>
        [Fact]
        public void PlayerShouldAdvanceLoopAndOneShotClips()
        {
            SpriteAnimationClip idle = AnimationLibrary.UnitClip("u_hoplite_sheet.bmp", "idle");
            SpriteAnimationClip death = AnimationLibrary.UnitClip("u_hoplite_sheet.bmp", "death");
            SpriteAnimationPlayer player = new SpriteAnimationPlayer();
            Assert.False(player.HasClip);
            Assert.False(player.Play(null));
            Assert.True(player.Play(idle));
            Assert.False(player.Play(idle));
            Assert.True(player.Play(idle, true));
            Assert.Equal(0, player.Frame);

            player.Update(1f / 6f + 0.001f);
            Assert.Equal(1, player.Frame);
            player.Update(3f / 6f);
            Assert.Equal(0, player.Frame);
            Assert.False(player.Finished);

            Assert.True(player.Play(death));
            player.Update(10f);
            Assert.Equal(4, player.Frame);
            Assert.True(player.Finished);
            Assert.Equal(4, player.Frame);

            Sprite sprite = new Sprite(new Context(), "u_hoplite_sheet.bmp", 0);
            player.Apply(ref sprite);
            Assert.Equal(1f / 6f, sprite.UvScaleX, 4);
            Assert.Equal(1f / 6f, sprite.UvScaleY, 4);
            Assert.Equal(4f / 6f, sprite.UvOffsetX, 4);
            Assert.Equal(1f / 6f, sprite.UvOffsetY, 4);

            SpriteAnimationClip effect = AnimationLibrary.Effect("slash");
            Assert.True(player.Play(effect));
            player.Update(0f);
            Assert.Equal(0, player.Frame);
        }
    }
}
