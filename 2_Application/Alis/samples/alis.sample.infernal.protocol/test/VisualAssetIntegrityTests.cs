// --------------------------------------------------------------------------
//  File:VisualAssetIntegrityTests.cs
//  Alis: INFERNAL PROTOCOL - enemy sheet framing, death rendering and particle projection tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.InfernalProtocol.Test
{
    /// <summary>
    /// The visual asset integrity tests class
    /// </summary>
    public class VisualAssetIntegrityTests
    {
        /// <summary>
        /// Reads the embedded asset using the specified resource
        /// </summary>
        /// <param name="resource">The resource</param>
        /// <returns>The byte array</returns>
        private static byte[] ReadEmbeddedAsset(string resource)
        {
            using Stream stream = typeof(InfernalGame).Assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(stream);
            using ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read);
            ZipArchiveEntry entry = archive.Entries.FirstOrDefault(e =>
                string.Equals(e.FullName.Replace('\\', '/'), resource, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(e.Name, Path.GetFileName(resource), StringComparison.OrdinalIgnoreCase));
            Assert.NotNull(entry);
            using Stream entryStream = entry.Open();
            using MemoryStream copy = new MemoryStream();
            entryStream.CopyTo(copy);
            return copy.ToArray();
        }

        /// <summary>
        /// Loads the top down bgra using the specified resource
        /// </summary>
        /// <param name="resource">The resource</param>
        /// <param name="width">The width</param>
        /// <param name="height">The height</param>
        /// <returns>The pixels</returns>
        private static byte[] LoadTopDownBgra(string resource, out int width, out int height)
        {
            byte[] file = ReadEmbeddedAsset(resource);
            int offset = BitConverter.ToInt32(file, 10);
            width = BitConverter.ToInt32(file, 18);
            int signedHeight = BitConverter.ToInt32(file, 22);
            bool topDown = signedHeight < 0;
            height = Math.Abs(signedHeight);
            int stride = width * 4;
            byte[] pixels = new byte[height * stride];
            for (int y = 0; y < height; y++)
            {
                int sy = topDown ? y : height - 1 - y;
                Buffer.BlockCopy(file, offset + sy * stride, pixels, y * stride, stride);
            }

            return pixels;
        }

        /// <summary>
        /// Tests that enemy and boss sheets should keep every animation row inside its own cell
        /// </summary>
        [Fact]
        public void EnemyAndBossSheets_ShouldKeepEveryAnimationRowInsideItsOwnCell()
        {
            List<string> sheets = new List<string>();
            foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind))) sheets.Add(EnemyDatabase.Get(kind).Sheet);
            foreach (BossKind kind in EnemyDatabase.BossKinds) sheets.Add(EnemyDatabase.GetBoss(kind).Sheet);
            Assert.Equal(11, sheets.Count);

            foreach (string resource in sheets)
            {
                byte[] pixels = LoadTopDownBgra(resource, out int width, out int height);
                int cellW = width / 8;
                int cellH = height / 8;
                Assert.True(width % 8 == 0 && height % 8 == 0, resource);
                for (int row = 0; row < 8; row++)
                {
                    bool hasArt = false;
                    for (int col = 0; col < 8; col++)
                    {
                        for (int y = 0; y < cellH; y++)
                        {
                            int py = row * cellH + y;
                            for (int x = 0; x < cellW; x++)
                            {
                                int px = col * cellW + x;
                                byte alpha = pixels[(py * width + px) * 4 + 3];
                                if (alpha != 0) hasArt = true;
                                bool borderRow = y == 0 || y == cellH - 1;
                                if (borderRow)
                                {
                                    Assert.True(alpha == 0,
                                        $"{resource} row {row} col {col} spills onto cell border row {y}");
                                }
                            }
                        }
                    }

                    Assert.True(hasArt, $"{resource} row {row} should contain an animation frame");
                }
            }
        }

        /// <summary>
        /// Tests that enemy death row should be ground aligned puddle that fits bottom of cell
        /// </summary>
        [Fact]
        public void EnemyDeathRow_ShouldBeGroundAlignedPuddleThatFitsBottomOfCell()
        {
            foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind)))
            {
                string resource = EnemyDatabase.Get(kind).Sheet;
                byte[] pixels = LoadTopDownBgra(resource, out int width, out int height);
                int cellW = width / 8;
                int cellH = height / 8;
                int firstOpaqueRow = cellH;
                int lastOpaqueRow = -1;
                for (int y = 0; y < cellH; y++)
                {
                    bool any = false;
                    for (int x = 0; x < cellW * 8; x++)
                    {
                        if (pixels[((EnemyAnimation.RowDeath * cellH + y) * width + x) * 4 + 3] != 0)
                        {
                            any = true;
                            break;
                        }
                    }

                    if (any)
                    {
                        firstOpaqueRow = Math.Min(firstOpaqueRow, y);
                        lastOpaqueRow = Math.Max(lastOpaqueRow, y);
                    }
                }

                Assert.True(lastOpaqueRow >= cellH - 2, resource + " death puddle should rest on the floor line");
                Assert.True(lastOpaqueRow - firstOpaqueRow <= cellH / 3, resource + " death row should stay a low puddle");
            }
        }

        /// <summary>
        /// Tests that effects project particle bursts to world position and renderer draws them
        /// </summary>
        [Fact]
        public void Effects_ProjectParticleBurstsToWorldPositionAndRendererDrawsThem()
        {
            InfernalGame game = InfernalTestSupport.NewGame();
            game.DebugGodMode = true;
            InfernalTestSupport.Teleport(game, 10.5f, 16.5f, 0f);
            Vec2 target = new Vec2(14.2f, 18.6f);
            Assert.True(Raycaster.ProjectPoint(game.Player, target, 1.1f, out _, out float expectedX, out float expectedY, out _));
            game.Effects.Clear();
            game.Effects.Camera = game.Player;
            game.Effects.Explosion(target, 1.1f, 1.4f, new Color32(255, 140, 60));
            Assert.True(game.Effects.ParticleCount > 0);
            Particle first = game.Effects.Particles.Particles[0];
            float dx = first.Position.X - expectedX;
            float dy = first.Position.Y - expectedY;
            Assert.True(Math.Abs(dx) < 90f && Math.Abs(dy) < 90f,
                $"Particle should spawn near projected world point ({expectedX:0},{expectedY:0}), got ({first.Position.X:0},{first.Position.Y:0})");
            Assert.True(Math.Abs(first.Position.X - 640f) > 4f || Math.Abs(first.Position.Y - 380f) > 4f,
                "Projected burst should not collapse to the screen centre");

            InfernalDirector director = new InfernalDirector();
            director.Game.SaveDirectory = InfernalTestSupport.TempDirectory();
            director.Game.NewGame(Difficulty.Normal);
            director.Game.DebugGodMode = true;
            InfernalTestSupport.Teleport(director.Game, 10.5f, 16.5f, 0f);
            director.Game.Effects.Clear();
            director.Game.Effects.Camera = director.Game.Player;
            director.Game.Effects.Explosion(new Vec2(13.5f, 16.5f), 1f, 1.5f, new Color32(255, 130, 50));
            UiBatch batch = new UiBatch();
            director.RenderForTest(batch);
            Assert.True(batch.Images.Any(image => image.Image != null &&
                image.Width >= 3f && image.Width < 140f && image.Tint.A > 0),
                "Particle sprites should be queued in the rendered batch");
        }

        /// <summary>
        /// Tests that enemy kill should emit blood burst and mark death animation for renderer
        /// </summary>
        [Fact]
        public void EnemyKill_ShouldEmitBloodBurstAndMarkDeathAnimationForRenderer()
        {
            InfernalGame game = InfernalTestSupport.NewGame();
            game.DebugGodMode = true;
            InfernalTestSupport.Teleport(game, 10.5f, 16.5f, 0f);
            Enemy enemy = InfernalTestSupport.SpawnEnemyAt(game, EnemyKind.HellWalker, 12.2f, 16.5f, (float)Math.PI);
            enemy.Health = 5f;
            game.Effects.Clear();
            DamageResult result = game.DamageSystem.DamageEnemy(game, enemy, new DamageInfo
            {
                Amount = 25f, Type = DamageType.Bullet, Origin = game.Player.Position, FromPlayer = true
            });
            Assert.True(result.Killed);
            Assert.Equal(EnemyAIState.Dying, enemy.State);
            Assert.Equal(EnemyAnimation.RowDeath, EnemyAnimation.RowFor(enemy));
            Assert.Contains(game.Effects.WorldEffects, effect => effect.Active && effect.Kind == WorldEffectKind.Blood);

            InfernalDirector director = new InfernalDirector();
            director.Game.SaveDirectory = InfernalTestSupport.TempDirectory();
            director.Game.NewGame(Difficulty.Normal);
            director.Game.DebugGodMode = true;
            InfernalTestSupport.Teleport(director.Game, 10.5f, 16.5f, 0f);
            Enemy dying = InfernalTestSupport.SpawnEnemyAt(director.Game, EnemyKind.HellWalker, 12f, 16.5f, (float)Math.PI);
            dying.BeginDying();
            dying.DeathTimer = 0.1f;
            UiBatch batch = new UiBatch();
            director.RenderForTest(batch);
            Assert.Equal(EnemyAnimation.RowDeath, dying.LastAnimationRow);
            Assert.True(batch.Count > 500);
        }

        /// <summary>
        /// Tests that dead enemy should finish corpse fade and be removed from the active pool
        /// </summary>
        [Fact]
        public void DeadEnemy_ShouldFinishCorpseFadeAndBeRemovedFromTheActivePool()
        {
            InfernalGame game = InfernalTestSupport.NewGame();
            game.DebugGodMode = true;
            InfernalTestSupport.Teleport(game, 10.5f, 16.5f, 0f);
            Enemy enemy = InfernalTestSupport.SpawnEnemyAt(game, EnemyKind.HellWalker, 12f, 16.5f, (float)Math.PI);
            enemy.BeginDying();
            enemy.DeathTimer = 1.5f;
            InfernalTestSupport.Step(game, 0.1f);
            Assert.Equal(EnemyAIState.Dead, enemy.State);
            Assert.True(game.Enemies.Enemies.Contains(enemy));
            InfernalTestSupport.Step(game, 0.7f);
            Assert.False(game.Enemies.Enemies.Contains(enemy));
        }
    }
}
