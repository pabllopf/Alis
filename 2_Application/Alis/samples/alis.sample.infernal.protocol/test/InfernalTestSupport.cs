// --------------------------------------------------------------------------
//  File: InfernalTestSupport.cs
//  Alis: INFERNAL PROTOCOL - shared deterministic test helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.IO;
using Xunit;

namespace Alis.Sample.InfernalProtocol.Test
{
    internal static class InfernalTestSupport
    {
        public static string TempDirectory()
        {
            return Path.Combine(Path.GetTempPath(), "alis-infernal-tests", Guid.NewGuid().ToString("N"));
        }

        public static InfernalGame NewGame(Difficulty difficulty = Difficulty.Normal)
        {
            InfernalGame game = new InfernalGame();
            game.SaveDirectory = TempDirectory();
            game.NewGame(difficulty);
            game.ClearHeldKeys();
            game.SetFireInput(false, false);
            return game;
        }

        public static void Teleport(InfernalGame game, float x, float y, float yaw = 0f)
        {
            game.Player.Position = new Vec2(x, y);
            game.Player.Yaw = yaw;
            game.Player.Pitch = 0f;
            game.Player.Z = game.Map.FloorHeightAt(new Vec2(x, y));
            game.Player.VelocityZ = 0f;
            game.Player.OnGround = true;
            game.Player.HorizontalVelocity = Vec2.Zero;
        }

        public static Enemy SpawnEnemyAt(InfernalGame game, EnemyKind kind, float x, float y, float facing = 0f)
        {
            Enemy enemy = game.Enemies.Spawn(kind, new Vec2(x, y), facing, 0f);
            Assert.NotNull(enemy);
            enemy.State = EnemyAIState.Chase;
            enemy.AttackCooldown = 0.2f;
            enemy.RefreshOrientation(game.Player.Position);
            return enemy;
        }

        public static Enemy SpawnEnemyAhead(InfernalGame game, EnemyKind kind, float distance, float facing = 0f)
        {
            Vec2 pos = game.Player.Position + game.Player.Forward * distance;
            Enemy enemy = SpawnEnemyAt(game, kind, pos.X, pos.Y, facing);
            return enemy;
        }

        public static void CompleteArenasBefore(InfernalGame game, int count)
        {
            for (int i = 0; i < count && i < game.Level.Arenas.Count; i++) game.Level.Arenas[i].Completed = true;
            game.CombatDirector.SyncCompletedArenas();
        }

        public static void Step(InfernalGame game, float seconds, float dt = 1f / 60f)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(seconds / dt));
            for (int i = 0; i < steps; i++) game.Update(dt);
        }

        public static void StepDirector(InfernalDirector director, float seconds, float dt = 1f / 60f)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(seconds / dt));
            for (int i = 0; i < steps; i++) director.UpdateForTest(dt);
        }
    }
}
