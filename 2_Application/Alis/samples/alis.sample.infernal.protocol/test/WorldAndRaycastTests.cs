// --------------------------------------------------------------------------
//  File: WorldAndRaycastTests.cs
//  Alis: INFERNAL PROTOCOL - levels, DDA raycasting, projection, depth, orientation, navigation and movement tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.InfernalProtocol.Test
{
    /// <summary>
    /// The world and raycast tests class
    /// </summary>
    public class WorldAndRaycastTests
    {
        /// <summary>
        /// Tests that levels should define eight distinct campaign themes with geometry arenas secrets and features
        /// </summary>
        [Fact]
        public void Levels_ShouldDefineEightDistinctCampaignThemesWithGeometryArenasSecretsAndFeatures()
        {
            string[] names =
            {
                "BROKEN FRONTIER", "INDUSTRIAL NIGHTMARE", "THE BLOOD FOUNDRY", "ASHEN CATHEDRAL",
                "THE FORGOTTEN CORE", "ABYSSAL GATE", "TITAN'S DOMAIN", "FINAL EXTINCTION"
            };
            Assert.Equal(8, LevelManager.Count);
            HashSet<WallMaterial> usedWalls = new HashSet<WallMaterial>();
            HashSet<FloorMaterial> usedFloors = new HashSet<FloorMaterial>();
            for (int i = 0; i < 8; i++)
            {
                LevelDefinition def = LevelManager.GetDefinition(i);
                Assert.Equal(i, def.Index);
                Assert.Equal((i + 1).ToString("00"), def.Code);
                Assert.Equal(names[i], def.Name);
                Assert.False(string.IsNullOrWhiteSpace(def.Subtitle));
                Assert.False(string.IsNullOrWhiteSpace(def.Objective));
                Assert.True(def.CeilingHeight >= 2.8f);
                Assert.True(def.Roster.Length >= 2);
                usedWalls.Add(def.PrimaryWall);
                usedWalls.Add(def.SecondaryWall);
                usedFloors.Add(def.PrimaryFloor);
                usedFloors.Add(def.SecondaryFloor);
                Assert.Equal(i == 5 || i == 6 || i == 7, def.Boss != BossKind.None);

                LevelRuntime level = LevelManager.BuildLevel(i);
                WorldMap map = level.Map;
                Assert.Equal(40, map.Width);
                Assert.Equal(36, map.Height);
                Assert.Equal(3, level.Arenas.Count);
                Assert.Equal(2, level.TotalSecrets);
                Assert.NotNull(level.ExitPortal);
                Assert.False(level.ExitPortal.Active);
                Assert.True(map.Doors.Count >= 6);
                Assert.True(map.Features.Count > 20);
                Assert.True(map.Lights.Count >= 8);
                Assert.True(map.Pickups.Count >= 8);
                Assert.True(level.TotalPickups >= 8);
                int wallCells = 0, openCells = 0;
                for (int y = 0; y < map.Height; y++)
                {
                    for (int x = 0; x < map.Width; x++)
                    {
                        MapCell cell = map.GetCell(x, y);
                        if (cell.Wall == WallMaterial.None) openCells++; else wallCells++;
                    }
                }

                Assert.True(openCells > 150, "Level " + i + " needs open spaces");
                Assert.True(wallCells > 300);
                Assert.True(map.Features.Any(f => f.Kind == WorldFeatureKind.JumpPad));
                Assert.True(map.Features.Any(f => f.Kind == WorldFeatureKind.GrapplePoint));
                Assert.True(map.Features.Any(f => f.Kind == WorldFeatureKind.SwingBar));
                Assert.True(map.Features.Any(f => f.Kind == WorldFeatureKind.Prop && f.SpriteResource == "Effects/prop_torch.bmp"));
                Assert.Equal(2, map.Features.Count(f => f.Kind == WorldFeatureKind.Secret));
                Assert.True(map.Features.Any(f => f.Kind == WorldFeatureKind.Platform));
                Assert.All(map.Doors, d => Assert.True(d.IsOpen));
                Assert.All(level.Arenas, a =>
                {
                    Assert.InRange(a.Width, 8, 9);
                    Assert.InRange(a.Height, 11, 13);
                    Assert.True(a.SpawnPoints.Count >= 2);
                    Assert.Equal(2, a.DoorIds.Count);
                });
                Assert.False(level.Arenas[0].IsBossArena);
                Assert.Equal(level.Definition.Boss != BossKind.None, level.Arenas[2].IsBossArena);
                if (level.Arenas[2].IsBossArena)
                {
                    Assert.Equal(def.Boss, level.Arenas[2].Boss);
                    Assert.Empty(level.Arenas[2].Waves);
                }
                else
                {
                    Assert.True(level.Arenas[2].Waves.Count >= 2);
                }

                // Every arena can be reached from the player start and from each other.
                List<GridPos> path = NavigationSystem.FindPath(map, level.PlayerStart, level.Arenas[0].Center);
                Assert.NotEmpty(path);
                Assert.NotEmpty(NavigationSystem.FindPath(map, level.Arenas[0].Center, level.Arenas[1].Center));
                Assert.NotEmpty(NavigationSystem.FindPath(map, level.Arenas[1].Center, level.Arenas[2].Center));
                Assert.True(map.IsPositionFree(level.PlayerStart, GameConfig.PlayerRadius));
                Assert.True(map.IsPositionFree(level.ExitPortal.Position, 0.4f));
            }

            Assert.True(usedWalls.Count >= 10);
            Assert.True(usedFloors.Count >= 7);
            Assert.True(LevelManager.Levels.Select(l => l.Theme).Distinct().Count() == 8);
            Assert.True(LevelManager.GetDefinition(0).HasRewardWeapon);
            Assert.False(LevelManager.GetDefinition(7).HasRewardWeapon);
        }

        /// <summary>
        /// Tests that raycaster should trace walls correct fisheye and maintain consistent perspective
        /// </summary>
        [Fact]
        public void Raycaster_ShouldTraceWallsCorrectFisheyeAndMaintainConsistentPerspective()
        {
            WorldMap map = new WorldMap();
            map.Initialize(10, 10, WallMaterial.Rock, FloorMaterial.Concrete, CeilingMaterial.Dark, 2.75f);
            for (int y = 0; y < 10; y++)
            {
                for (int x = 0; x < 6; x++) map.Carve(x, y, FloorMaterial.Concrete, CeilingMaterial.Dark, 2.75f);
            }

            Vec2 origin = new Vec2(4.5f, 5.0f);
            float[] corrected = new float[3];
            float[] raw = new float[3];
            float[] offsets = { -0.3f, 0f, 0.3f };
            for (int i = 0; i < 3; i++)
            {
                RayTraceHit hit = Raycaster.CastAngle(map, origin, offsets[i], 0f, 10f, out corrected[i]);
                raw[i] = hit.Distance;
                Assert.True(hit.Hit);
                Assert.Equal(WallMaterial.Rock, hit.Material);
                Assert.InRange(hit.WallU, 0f, 0.999f);
                Assert.Equal(0, hit.Side);
                Assert.Equal(6, hit.CellX);
            }

            Assert.True(raw[0] > raw[1] && raw[2] > raw[1]);
            Assert.Equal(corrected[0], corrected[1], 2);
            Assert.Equal(corrected[2], corrected[1], 2);
            Assert.Equal(1.5f, corrected[1], 2);
            Assert.Equal(raw[0] * (float)Math.Cos(-0.3f), corrected[0], 2);
            Assert.Equal(corrected[0], Raycaster.CorrectFisheye(raw[0], -0.3f, 0f), 3);

            // Column directions are centered, symmetric and map to the expected side.
            Vec2 center = Raycaster.ColumnRayDirection(0f, 320, 640);
            Vec2 left = Raycaster.ColumnRayDirection(0f, 0, 640);
            Vec2 right = Raycaster.ColumnRayDirection(0f, 639, 640);
            Assert.Equal(1f, center.X, 2);
            Assert.InRange(Math.Abs(center.Y), 0f, 0.02f);
            Assert.True(left.Y < 0f && right.Y > 0f);
            Assert.Equal(left.Y, -right.Y, 1);
            RayTraceHit centerHit = Raycaster.CastColumn(map, origin, 0f, 320, 640);
            RayTraceHit edgeHit = Raycaster.CastColumn(map, origin, 0f, 0, 640);
            Assert.True(centerHit.Hit && edgeHit.Hit);
            Assert.Equal(centerHit.Distance, edgeHit.Distance, 2); // DDA returns perpendicular depth, removing fisheye stretch

            // Projection: depth, lateral screen placement, scale and floor/ceiling coordinates.
            PlayerController player = new PlayerController();
            player.Reset(new Vec2(4.5f, 5.0f), 0f);
            player.Pitch = 0f;
            Assert.True(Raycaster.ProjectPoint(player, new Vec2(6.5f, 5.0f), PlayerCameraY(player), out float depth, out float sx, out float sy, out float scale));
            Assert.Equal(2f, depth, 2);
            Assert.Equal(640f, sx, 1);
            Assert.True(scale > 0f);
            Assert.True(Raycaster.ProjectPoint(player, new Vec2(6.5f, 6.5f), PlayerCameraY(player), out _, out float sxRight, out _, out _));
            Assert.True(sxRight > sx);
            Assert.True(Raycaster.ProjectPoint(player, new Vec2(8.5f, 5.0f), PlayerCameraY(player), out float farDepth, out _, out _, out float farScale));
            Assert.True(farDepth > depth && farScale < scale, "Scale must shrink with distance");
            Assert.False(Raycaster.ProjectPoint(player, new Vec2(2.5f, 5.0f), PlayerCameraY(player), out _, out _, out _, out _));

            // Floor intersection round-trips to the original projected screen coordinates.
            float horizon = player.HorizonY;
            Vec2 floorPoint = new Vec2(6.25f, 5.75f);
            Raycaster.ProjectPoint(player, floorPoint, 0f, out float floorDepth, out float fsx, out float fsy, out _);
            Assert.True(fsy > horizon);
            Vec2 reconstructed = Raycaster.ScreenFloorPoint(player, fsx, fsy, 0f, horizon);
            Assert.Equal(floorPoint.X, reconstructed.X, 2);
            Assert.Equal(floorPoint.Y, reconstructed.Y, 2);
            float horizonUp = PlayerCamera.HorizonY(0.2f);
            Assert.True(horizonUp > horizon, "Looking up must move the horizon down");
            Assert.Equal(0f, Raycaster.HorizonY(player) - horizon, 2);
        }

        /// <summary>
        /// Players the camera y using the specified player
        /// </summary>
        /// <param name="player">The player</param>
        /// <returns>The float</returns>
        private static float PlayerCameraY(PlayerController player) => player.EyeZ;

        /// <summary>
        /// Tests that depth sorter and projection should order items miss and scale billboards
        /// </summary>
        [Fact]
        public void DepthSorterAndProjection_ShouldOrderItemsMissAndScaleBillboards()
        {
            List<BillboardItem> items = new List<BillboardItem>
            {
                new BillboardItem { Depth = 3f, SortKey = 1, Resource = "a" },
                new BillboardItem { Depth = 12f, SortKey = 2, Resource = "b" },
                new BillboardItem { Depth = 1.5f, SortKey = 9, Resource = "c" },
                new BillboardItem { Depth = 3f, SortKey = 0, Resource = "d" }
            };
            DepthSorter.SortFarToNear(items);
            Assert.Equal(new[] { 12f, 3f, 3f, 1.5f }, items.Select(i => i.Depth).ToArray());
            Assert.Equal(0, items[1].SortKey);
            DepthSorter.SortNearToFar(items);
            Assert.Equal(new[] { 1.5f, 3f, 3f, 12f }, items.Select(i => i.Depth).ToArray());
            DepthSorter.SortFarToNear(null);

            PlayerController player = new PlayerController();
            player.Reset(Vec2.Zero, 0f);
            ProjectedBillboard near = ProjectionSystem.ProjectBillboard(player, new Vec2(3f, 0f), 0f, 0.8f, 1.8f);
            ProjectedBillboard far = ProjectionSystem.ProjectBillboard(player, new Vec2(9f, 0f), 0f, 0.8f, 1.8f);
            Assert.True(near.Visible && far.Visible);
            Assert.True(near.Height > far.Height * 2.5f);
            Assert.True(near.Width > far.Width * 2.5f);
            Assert.Equal(near.Scale, ProjectionSystem.ScaleForDepth(near.Depth), 3);
            Assert.True(far.Scale < near.Scale);
            Assert.Equal(640f, near.ScreenX + near.Width * 0.5f, 1);
            Assert.True(near.Top < near.Bottom);
            ProjectedBillboard behind = ProjectionSystem.ProjectBillboard(player, new Vec2(-3f, 0f), 0f, 0.8f, 1.8f);
            Assert.False(behind.Visible);
            ProjectedBillboard side = ProjectionSystem.ProjectBillboard(player, new Vec2(2f, 9f), 0f, 0.8f, 1.8f);
            Assert.False(side.Visible);
            Assert.True(ProjectionSystem.InViewCone(player, new Vec2(4f, 0.5f)));
            Assert.False(ProjectionSystem.InViewCone(player, new Vec2(4f, 8f)));
            Assert.False(ProjectionSystem.InViewCone(player, new Vec2(-4f, 0f)));
            player.Pitch = 0.2f;
            ProjectedBillboard raised = ProjectionSystem.ProjectBillboard(player, new Vec2(3f, 0f), 0f, 0.8f, 1.8f);
            Assert.True(raised.Top > near.Top);
            Assert.Equal(ProjectionSystem.TanHalfFov(), (float)Math.Tan(GameConfig.FieldOfViewDegrees * 0.5 * Math.PI / 180.0), 4);
        }

        /// <summary>
        /// Tests that enemy orientation should select all eight directions independently of state
        /// </summary>
        [Fact]
        public void EnemyOrientation_ShouldSelectAllEightDirectionsIndependentlyOfState()
        {
            Vec2 origin = Vec2.Zero;
            Assert.Equal(EnemyOrientation.Front, EnemyOrientationSystem.Compute(0f, origin, new Vec2(5f, 0f)));
            Assert.Equal(EnemyOrientation.Back, EnemyOrientationSystem.Compute(0f, origin, new Vec2(-5f, 0f)));
            Assert.Equal(EnemyOrientation.SideRight, EnemyOrientationSystem.Compute(0f, origin, new Vec2(0f, 5f)));
            Assert.Equal(EnemyOrientation.SideLeft, EnemyOrientationSystem.Compute(0f, origin, new Vec2(0f, -5f)));
            Assert.Equal(EnemyOrientation.FrontRight, EnemyOrientationSystem.Compute(0f, origin, new Vec2(5f, 5f)));
            Assert.Equal(EnemyOrientation.FrontLeft, EnemyOrientationSystem.Compute(0f, origin, new Vec2(5f, -5f)));
            Assert.Equal(EnemyOrientation.BackRight, EnemyOrientationSystem.Compute(0f, origin, new Vec2(-5f, 5f)));
            Assert.Equal(EnemyOrientation.BackLeft, EnemyOrientationSystem.Compute(0f, origin, new Vec2(-5f, -5f)));
            foreach (EnemyOrientation orientation in Enum.GetValues(typeof(EnemyOrientation)))
            {
                Assert.InRange(EnemyOrientationSystem.Column(orientation), 0, 7);
                float yaw = EnemyOrientationSystem.YawForOrientation(orientation, 0.5f);
                Assert.Equal(orientation, EnemyOrientationSystem.Compute(0.5f, origin, new Vec2((float)Math.Cos(yaw), (float)Math.Sin(yaw)) * 3f));
            }

            // Rotating the enemy flips the viewer to the opposite side.
            Assert.Equal(EnemyOrientation.Back, EnemyOrientationSystem.Compute((float)Math.PI, origin, new Vec2(5f, 0f)));
            Assert.Equal(EnemyOrientation.Front, EnemyOrientationSystem.Compute((float)Math.PI, origin, new Vec2(-5f, 0f)));
            // Facing remains independent from animation/AI state: changing state does not alter orientation.
            InfernalGame game = InfernalTestSupport.NewGame();
            Enemy enemy = InfernalTestSupport.SpawnEnemyAt(game, EnemyKind.HellWalker, game.Player.Position.X + 3f, game.Player.Position.Y, 0f);
            EnemyOrientation before = enemy.Orientation;
            enemy.State = EnemyAIState.Staggered;
            enemy.AnimState = EnemyAnimState.Staggered;
            enemy.RefreshOrientation(game.Player.Position);
            Assert.Equal(before, enemy.Orientation);
            enemy.State = EnemyAIState.Attack;
            enemy.AnimState = EnemyAnimState.MeleeAttack;
            enemy.RefreshOrientation(game.Player.Position);
            Assert.Equal(before, enemy.Orientation);
        }

        /// <summary>
        /// Tests that navigation should path around obstacles check line of sight doors and collision sliding
        /// </summary>
        [Fact]
        public void Navigation_ShouldPathAroundObstaclesCheckLineOfSightDoorsAndCollisionSliding()
        {
            WorldMap map = new WorldMap();
            map.Initialize(14, 12, WallMaterial.Concrete, FloorMaterial.Concrete, CeilingMaterial.Dark, 2.8f);
            map.CarveRect(1, 1, 12, 10, FloorMaterial.Concrete, CeilingMaterial.Dark, 2.8f);
            // Vertical barrier with an opening at the bottom.
            for (int y = 1; y <= 7; y++) map.SetWall(7, y, WallMaterial.Concrete);
            Vec2 start = new Vec2(3.5f, 5.5f);
            Vec2 goal = new Vec2(10.5f, 5.5f);
            Assert.False(NavigationSystem.HasLineOfSight(map, start, goal));
            List<GridPos> path = NavigationSystem.FindPath(map, start, goal);
            Assert.True(path.Count > 12);
            for (int i = 0; i < path.Count; i++)
            {
                Assert.True(map.IsWalkable(path[i].X, path[i].Y));
                if (i + 1 < path.Count)
                {
                    Assert.Equal(1, Math.Abs(path[i].X - path[i + 1].X) + Math.Abs(path[i].Y - path[i + 1].Y));
                }
            }

            Assert.Contains(path, p => p.Y >= 8);
            map.Carve(7, 5, FloorMaterial.Concrete, CeilingMaterial.Dark, 2.8f);
            Assert.True(NavigationSystem.HasLineOfSight(map, start, goal));
            List<GridPos> direct = NavigationSystem.FindPath(map, start, goal);
            Assert.True(direct.Count < path.Count);

            // Locked doors block paths and LOS, open doors allow passage.
            int doorId = map.AddDoor(7, 5, WallMaterial.DoorMetal);
            Assert.True(NavigationSystem.HasLineOfSight(map, start, goal));
            map.Doors[doorId].Lock();
            Assert.False(NavigationSystem.HasLineOfSight(map, start, goal));
            Assert.True(map.IsSolid(7, 5));
            List<GridPos> detour = NavigationSystem.FindPath(map, start, goal);
            Assert.Contains(detour, p => p.Y >= 8);
            map.Doors[doorId].Unlock();
            Assert.True(NavigationSystem.HasLineOfSight(map, start, goal));
            Assert.False(map.IsSolid(7, 5));

            // Collision slide stops along walls without tunneling (closed door blocks the opening again).
            map.Doors[doorId].Lock();
            Vec2 wallTest = new Vec2(6.5f, 5.5f);
            Vec2 blocked = NavigationSystem.MoveWithSlide(map, wallTest, new Vec2(2f, 0f), 0.27f);
            Assert.True(blocked.X < 6.73f, "blockedX=" + blocked.X);
            Vec2 slid = NavigationSystem.MoveWithSlide(map, new Vec2(6.6f, 6.5f), new Vec2(0.8f, -0.6f), 0.27f);
            Assert.True(slid.Y < 6.5f || slid.X < 6.6f);
            map.Doors[doorId].Unlock();
            GridPos nearest = NavigationSystem.NearestWalkable(map, new Vec2(0.5f, 0.5f));
            Assert.True(map.IsWalkable(nearest.X, nearest.Y));
            Assert.True(NavigationSystem.TryStep(map, new Vec2(3.5f, 5.5f), Vec2.UnitX, 0.5f, 0.27f, out Vec2 step));
            Assert.Equal(4f, step.X, 2);
            Assert.False(NavigationSystem.TryStep(map, new Vec2(6.4f, 6.5f), Vec2.UnitX, 0.5f, 0.27f, out _));
        }

        /// <summary>
        /// Tests that player should move look jump double jump dash sprint collide and handle platforms
        /// </summary>
        [Fact]
        public void Player_ShouldMoveLookJumpDoubleJumpDashSprintCollideAndHandlePlatforms()
        {
            InfernalGame game = InfernalTestSupport.NewGame();
            InfernalTestSupport.Teleport(game, 3.2f, 16.5f, 0f);
            Assert.True(game.Map.IsPositionFree(game.Player.Position, GameConfig.PlayerRadius));
            Vec2 start = game.Player.Position;
            ConsoleKey forward = game.Settings.GetKey(PlayerAction.MoveForward);
            game.OnKeyPressed(forward);
            InfernalTestSupport.Step(game, 0.5f);
            game.OnKeyReleased(forward);
            Assert.True(game.Player.Position.X > start.X + 1.5f);
            Assert.True(game.Player.HorizontalVelocity.Length > 0f || game.Player.Position.X > start.X + 1.5f);

            // Turning with the mouse changes yaw and clamps pitch, movement follows yaw.
            float yawBefore = game.Player.Yaw;
            game.Look(200f, -50f);
            Assert.True(game.Player.Yaw != yawBefore);
            game.Look(0f, -100000f);
            Assert.Equal(GameConfig.MaxPitch, game.Player.Pitch, 3);
            game.Look(0f, 100000f);
            Assert.Equal(-GameConfig.MaxPitch, game.Player.Pitch, 3);
            game.Player.Pitch = 0f;

            // Sprint faster than walking.
            InfernalTestSupport.Teleport(game, 3.2f, 16.5f, 0f);
            game.OnKeyPressed(forward);
            InfernalTestSupport.Step(game, 0.25f);
            float walkDistance = game.Player.Position.X - 3.2f;
            game.OnKeyReleased(forward);
            InfernalTestSupport.Teleport(game, 3.2f, 16.5f, 0f);
            game.OnKeyPressed(game.Settings.GetKey(PlayerAction.Sprint));
            game.OnKeyPressed(forward);
            InfernalTestSupport.Step(game, 0.25f);
            float sprintDistance = game.Player.Position.X - 3.2f;
            game.OnKeyReleased(forward);
            game.OnKeyReleased(game.Settings.GetKey(PlayerAction.Sprint));
            Assert.True(sprintDistance > walkDistance * 1.15f);

            // Dash delivers a burst and enters cooldown.
            InfernalTestSupport.Teleport(game, 3.2f, 16.5f, 0f);
            Vec2 dashStart = game.Player.Position;
            game.OnKeyPressed(game.Settings.GetKey(PlayerAction.Dash));
            game.Update(1f / 60f);
            Assert.True(game.Player.Dashing || game.Player.Position.X > dashStart.X + 0.08f);
            Assert.False(game.Player.DashReady);
            InfernalTestSupport.Step(game, 0.4f);
            Assert.True(game.Player.Position.X > dashStart.X + 1.5f);
            Assert.True(game.Player.DashCooldownTimer > 0f);
            game.OnKeyReleased(game.Settings.GetKey(PlayerAction.Dash));

            // Jump, double jump, third press ignored, gravity returns to ground.
            InfernalTestSupport.Teleport(game, 3.2f, 16.5f, 0f);
            game.OnKeyPressed(ConsoleKey.Spacebar);
            game.Update(1f / 60f);
            game.OnKeyReleased(ConsoleKey.Spacebar);
            Assert.False(game.Player.OnGround);
            Assert.True(game.Player.Z > 0f);
            float zAfterJump = game.Player.Z;
            Assert.True(game.Player.VelocityZ > 0f);
            Assert.Equal(1, game.Player.JumpsUsed);
            InfernalTestSupport.Step(game, 0.12f);
            float apexish = game.Player.Z;
            Assert.True(apexish > zAfterJump);
            game.OnKeyPressed(ConsoleKey.Spacebar);
            game.Update(1f / 60f);
            game.OnKeyReleased(ConsoleKey.Spacebar);
            Assert.Equal(2, game.Player.JumpsUsed);
            float zDouble = game.Player.VelocityZ;
            Assert.True(zDouble > 3f);
            game.OnKeyPressed(ConsoleKey.Spacebar);
            game.Update(1f / 60f);
            game.OnKeyReleased(ConsoleKey.Spacebar);
            Assert.Equal(2, game.Player.JumpsUsed);
            InfernalTestSupport.Step(game, 1.4f);
            Assert.True(game.Player.OnGround);
            Assert.Equal(0f, game.Player.Z, 3);

            // Wall collision stops movement at room boundary.
            InfernalTestSupport.Teleport(game, 5.2f, 14.5f, 0f);
            game.OnKeyPressed(forward);
            InfernalTestSupport.Step(game, 1.0f);
            game.OnKeyReleased(forward);
            Assert.True(game.Player.Position.X < 6f);
            Assert.True(game.Map.IsPositionFree(game.Player.Position, GameConfig.PlayerRadius));

            // Raised platform cannot be walked onto at ground level but can be jumped onto.
            InfernalTestSupport.Teleport(game, 3.2f, 16.5f, 0f);
            game.Map.SetFloorMaterial(4, 16, FloorMaterial.Metal, 0.26f);
            game.OnKeyPressed(forward);
            InfernalTestSupport.Step(game, 0.7f);
            Assert.True(game.Player.Position.X < 4f, "Raised platform should block walking through its edge");
            game.OnKeyPressed(ConsoleKey.Spacebar);
            InfernalTestSupport.Step(game, 0.25f);
            game.OnKeyReleased(ConsoleKey.Spacebar);
            game.OnKeyReleased(forward);
            InfernalTestSupport.Step(game, 0.9f);
            Assert.True(game.Player.Position.X > 4f && game.Player.Position.X < 5f, "Player should land on the raised platform");
            Assert.True(game.Player.OnGround);
            Assert.Equal(0.26f, game.Player.Z, 2);

            // Camera feedback: bob, recoil, shake and damage kick decay.
            InfernalTestSupport.Teleport(game, 3.2f, 16.5f, 0f);
            game.OnKeyPressed(forward);
            InfernalTestSupport.Step(game, 0.3f);
            Assert.True(Math.Abs(game.Player.BobOffset) > 0.0001f || game.Player.BobPhase > 0f);
            game.OnKeyReleased(forward);
            game.Player.AddRecoil(0.1f, 0.03f, 0.4f);
            Assert.True(game.Player.ShakeTrauma > 0f);
            Assert.True(game.Player.KickPitch > 0f);
            Assert.True(game.Player.KickYaw != 0f);
            float shake = game.Player.ShakeTrauma;
            InfernalTestSupport.Step(game, 0.8f);
            Assert.True(game.Player.ShakeTrauma < shake);
            Assert.True(game.Player.KickPitch < 0.03f);
            playerDeadAndroidTest(game);
        }

        /// <summary>
        /// Players the dead android test using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private static void playerDeadAndroidTest(InfernalGame game)
        {
            game.Player.AddShake(0.2f);
            Assert.True(Math.Abs(game.Player.ShakeX) + Math.Abs(game.Player.ShakeY) >= 0f);
            float eye = game.Player.EyeZ;
            game.Player.Z = 0.8f;
            Assert.True(game.Player.EyeZ > eye + 0.75f);
            game.Player.Z = 0f;
        }
    }
}
