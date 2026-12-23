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
            Assert.Equal("e_war_axe_sheet.bmp", AnimationLibrary.EquipmentSheet("war_axe"));
            Assert.Equal(string.Empty, AnimationLibrary.EquipmentSheet(""));
            Assert.True(AnimationLibrary.UsesEquipmentOverlay("hoplite"));
            Assert.False(AnimationLibrary.UsesEquipmentOverlay("helot"));
        }

        /// <summary>Repeated lookups reuse cached sheet names and clip instances to avoid per-frame allocations.</summary>
        [Fact]
        public void SheetAndClipLookupsShouldReuseCachedInstances()
        {
            Assert.Same(AnimationLibrary.UnitSheet("u_hoplite.bmp"), AnimationLibrary.UnitSheet("u_hoplite.bmp"));
            Assert.Same(AnimationLibrary.BuildingSheet("acropolis"), AnimationLibrary.BuildingSheet("acropolis"));
            Assert.Same(AnimationLibrary.EquipmentSheet("war_axe"), AnimationLibrary.EquipmentSheet("war_axe"));
            Assert.Same(AnimationLibrary.UnitClip("u_hoplite_sheet.bmp", "walk", 3), AnimationLibrary.UnitClip("u_hoplite_sheet.bmp", "walk", 3));
            Assert.Same(AnimationLibrary.BuildingClip("b_acropolis_sheet.bmp", true, 2), AnimationLibrary.BuildingClip("b_acropolis_sheet.bmp", true, 2));
            Assert.Same(AnimationLibrary.FortificationClip("b_stone_wall_sheet.bmp", 5, 1), AnimationLibrary.FortificationClip("b_stone_wall_sheet.bmp", 5, 1));
            Assert.Same(AnimationLibrary.Ambient("p_tree_sheet.bmp"), AnimationLibrary.Ambient("p_tree_sheet.bmp"));
            Assert.Same(AnimationLibrary.Effect("fire"), AnimationLibrary.Effect("fire"));
            Assert.Same(AnimationLibrary.Construction(), AnimationLibrary.Construction());
        }

        /// <summary>Every unit clip stays inside the 6x30 directional sheet and defines coherent playback metadata.</summary>
        [Fact]
        public void UnitClipsShouldFitTheSheetAndCoverAllRows()
        {
            Assert.Equal(6, AnimationLibrary.UnitColumns);
            Assert.Equal(6, AnimationLibrary.UnitClipRows);
            Assert.Equal(5, AnimationLibrary.UnitCanonicalDirections);
            Assert.Equal(30, AnimationLibrary.UnitRows);
            Assert.Equal(8, AnimationLibrary.UnitDirections);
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

        /// <summary>The eight compass directions map to five canonical sheets and mirror the west half.</summary>
        [Fact]
        public void UnitDirectionsShouldCoverAllCompassBearingsAndMirrorWest()
        {
            Assert.Equal(0, AnimationLibrary.UnitDirection(0.5f * MathF.PI));      // south
            Assert.Equal(1, AnimationLibrary.UnitDirection(0.25f * MathF.PI));     // south-east
            Assert.Equal(2, AnimationLibrary.UnitDirection(0f));                   // east
            Assert.Equal(3, AnimationLibrary.UnitDirection(-0.25f * MathF.PI));    // north-east
            Assert.Equal(4, AnimationLibrary.UnitDirection(-0.5f * MathF.PI));     // north
            Assert.Equal(5, AnimationLibrary.UnitDirection(-0.75f * MathF.PI));    // north-west
            Assert.Equal(6, AnimationLibrary.UnitDirection(MathF.PI));             // west
            Assert.Equal(7, AnimationLibrary.UnitDirection(0.75f * MathF.PI));     // south-west
            Assert.Equal(0, AnimationLibrary.UnitDirection(float.NaN));
            Assert.Equal(0, AnimationLibrary.NormalizeDirection(-8));
            Assert.Equal(7, AnimationLibrary.NormalizeDirection(-1));
            Assert.Equal(0, AnimationLibrary.CanonicalDirection(0));
            Assert.Equal(1, AnimationLibrary.CanonicalDirection(1));
            Assert.Equal(2, AnimationLibrary.CanonicalDirection(2));
            Assert.Equal(3, AnimationLibrary.CanonicalDirection(3));
            Assert.Equal(4, AnimationLibrary.CanonicalDirection(4));
            Assert.Equal(3, AnimationLibrary.CanonicalDirection(5));
            Assert.Equal(2, AnimationLibrary.CanonicalDirection(6));
            Assert.Equal(1, AnimationLibrary.CanonicalDirection(7));
            Assert.False(AnimationLibrary.DirectionNeedsMirror(0));
            Assert.False(AnimationLibrary.DirectionNeedsMirror(4));
            Assert.True(AnimationLibrary.DirectionNeedsMirror(5));
            Assert.True(AnimationLibrary.DirectionNeedsMirror(6));
            Assert.True(AnimationLibrary.DirectionNeedsMirror(7));
            for (int direction = 0; direction < AnimationLibrary.UnitDirections; direction++)
            {
                SpriteAnimationClip idle = AnimationLibrary.UnitClip("u_hoplite_sheet.bmp", "idle", direction);
                int expectedRow = AnimationLibrary.CanonicalDirection(direction) * AnimationLibrary.UnitClipRows;
                Assert.Equal(expectedRow * AnimationLibrary.UnitColumns, idle.StartFrame);
                Assert.Equal(AnimationLibrary.UnitRows, idle.Rows);
                Assert.True(idle.StartFrame + idle.FrameCount <= AnimationLibrary.UnitColumns * AnimationLibrary.UnitRows);
            }
        }

        /// <summary>Building idle/active rows, directional facades and ambient sheets are valid.</summary>
        [Fact]
        public void BuildingAndAmbientClipsShouldBeValid()
        {
            Assert.Equal(8, AnimationLibrary.BuildingRows);
            Assert.Equal(4, AnimationLibrary.BuildingDirections);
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
            for (int facade = 0; facade < AnimationLibrary.BuildingDirections; facade++)
            {
                SpriteAnimationClip facadeIdle = AnimationLibrary.BuildingClip("b_acropolis_sheet.bmp", false, facade);
                SpriteAnimationClip facadeActive = AnimationLibrary.BuildingClip("b_acropolis_sheet.bmp", true, facade);
                Assert.Equal(facade * AnimationLibrary.BuildingClipRows * AnimationLibrary.BuildingColumns, facadeIdle.StartFrame);
                Assert.Equal(facadeActive.StartFrame + AnimationLibrary.BuildingColumns, facadeActive.StartFrame + facadeActive.FrameCount);
                Assert.Equal(AnimationLibrary.BuildingRows, facadeIdle.Rows);
                Assert.True(facadeActive.StartFrame + facadeActive.FrameCount <= AnimationLibrary.BuildingColumns * AnimationLibrary.BuildingRows);
            }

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
            Assert.Equal("fx_world.bmp", AnimationLibrary.TorchProjectile().Resource);
            Assert.Equal("fire", AnimationLibrary.TorchProjectile().Name);
            Assert.Equal("construct", AnimationLibrary.Construction().Name);
        }

        /// <summary>Connection-aware wall, gate and tower clips cover all masks and both states.</summary>
        [Fact]
        public void FortificationClipsShouldCoverEveryMaskAndState()
        {
            Assert.Equal(16, AnimationLibrary.FortificationMasks);
            Assert.Equal(32, AnimationLibrary.FortificationRows);
            Assert.True(AnimationLibrary.UsesFortificationSheet("wooden_wall"));
            Assert.True(AnimationLibrary.UsesFortificationSheet("gate"));
            Assert.True(AnimationLibrary.UsesFortificationSheet("watchtower"));
            Assert.True(AnimationLibrary.UsesFortificationSheet("persian_watchtower"));
            Assert.False(AnimationLibrary.UsesFortificationSheet("acropolis"));
            for (int state = 0; state < 2; state++)
            {
                for (int mask = 0; mask < AnimationLibrary.FortificationMasks; mask++)
                {
                    SpriteAnimationClip clip = AnimationLibrary.FortificationClip("b_gate_sheet.bmp", mask, state);
                    Assert.Equal((state * AnimationLibrary.FortificationMasks + mask) * AnimationLibrary.FortificationColumns, clip.StartFrame);
                    Assert.Equal(AnimationLibrary.FortificationFrames, clip.FrameCount);
                    Assert.Equal(AnimationLibrary.FortificationColumns, clip.Columns);
                    Assert.Equal(AnimationLibrary.FortificationRows, clip.Rows);
                    Assert.True(clip.StartFrame + clip.FrameCount <= clip.Columns * clip.Rows);
                    Assert.True(clip.Loop);
                }
            }

            Assert.Equal("link_idle", AnimationLibrary.FortificationClip("b_wall_sheet.bmp", 0, 0).Name);
            Assert.Equal("link_active", AnimationLibrary.FortificationClip("b_wall_sheet.bmp", 0, 1).Name);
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
            Assert.Equal(1f / AnimationLibrary.UnitColumns, sprite.UvScaleX, 4);
            Assert.Equal(1f / AnimationLibrary.UnitRows, sprite.UvScaleY, 4);
            Assert.Equal(4f / AnimationLibrary.UnitColumns, sprite.UvOffsetX, 4);
            int linear = death.StartFrame + player.Frame;
            int row = linear / death.Columns;
            Assert.Equal((AnimationLibrary.UnitRows - 1 - row) / (float) AnimationLibrary.UnitRows, sprite.UvOffsetY, 4);

            SpriteAnimationClip effect = AnimationLibrary.Effect("slash");
            Assert.True(player.Play(effect));
            player.Update(0f);
            Assert.Equal(0, player.Frame);
        }

        /// <summary>Switching direction preserves the current animation frame when the layout matches.</summary>
        [Fact]
        public void ReplaceClipShouldPreserveFrameForDirectionChanges()
        {
            SpriteAnimationClip south = AnimationLibrary.UnitClip("u_hoplite_sheet.bmp", "walk", 0);
            SpriteAnimationClip east = AnimationLibrary.UnitClip("u_hoplite_sheet.bmp", "walk", 2);
            SpriteAnimationClip different = AnimationLibrary.UnitClip("u_hoplite_sheet.bmp", "attack", 2);
            SpriteAnimationPlayer player = new SpriteAnimationPlayer();
            Assert.False(player.ReplaceClip(null));
            Assert.True(player.Play(south, true));
            player.Update(2f / 12f + 0.001f);
            int frame = player.Frame;
            Assert.Equal(2, frame);
            Assert.True(player.ReplaceClip(east));
            Assert.Equal(frame, player.Frame);
            Assert.Same(east, player.Clip);
            Assert.True(player.ReplaceClip(different));
            Assert.Equal(0, player.Frame);
            Assert.Same(different, player.Clip);
        }
    }
}
