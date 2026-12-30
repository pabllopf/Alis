using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Alis.Sample.Spherical;
using Xunit;

namespace Alis.Sample.Spherical.Tests
{
    /// <summary>
    /// The spherical level game tests class
    /// </summary>
    public sealed class SphericalLevelGameTests
    {
        /// <summary>
        /// Tests that levels campaign has fifty hand authored validated levels across five distinct worlds
        /// </summary>
        [Fact]
        public void Levels_CampaignHasFiftyHandAuthoredValidatedLevelsAcrossFiveDistinctWorlds()
        {
            Assert.Equal(50, LevelCatalog.All.Count);
            Assert.Equal(5, Enum.GetValues(typeof(WorldTheme)).Length);
            HashSet<string> ids = new HashSet<string>();
            HashSet<string> signatures = new HashSet<string>();
            HashSet<MechanismKind> mechKinds = new HashSet<MechanismKind>();
            HashSet<HazardKind> hazardKinds = new HashSet<HazardKind>();
            HashSet<MaterialType> mats = new HashSet<MaterialType>();
            HashSet<SphereType> spheres = new HashSet<SphereType>();
            HashSet<GravityZoneMode> gravities = new HashSet<GravityZoneMode>();
            for (int i = 1; i <= 50; i++)
            {
                SphericalLevelDef l = LevelCatalog.Get(i);
                Assert.NotNull(l);
                Assert.Equal(i, l.CampaignIndex);
                Assert.True(ids.Add(l.Id), "Duplicate level id " + l.Id);
                Assert.True(signatures.Add(l.Signature()), "Level " + i + " repeats another layout signature.");
                Assert.True(LevelValidator.Validate(l, out string error), "Level " + i + " invalid: " + error);
                Assert.NotEmpty(l.Platforms);
                Assert.NotEmpty(l.AllowedSpheres);
                Assert.NotEmpty(l.Mechanisms);
                Assert.NotEmpty(l.Hazards);
                Assert.NotEmpty(l.Pickups);
                Assert.NotEmpty(l.Secrets);
                Assert.True(l.ParTime > 0f && l.GoldTime > 0f && l.GoldTime <= l.ParTime);
                Assert.False(string.IsNullOrWhiteSpace(l.Name));
                Assert.False(string.IsNullOrWhiteSpace(l.Hint));
                WorldTheme expectedTheme = (WorldTheme)((i - 1) / 10);
                Assert.Equal(expectedTheme, l.Theme);
                foreach (MechanismDef m in l.Mechanisms) mechKinds.Add(m.Kind);
                foreach (HazardDef h in l.Hazards) hazardKinds.Add(h.Kind);
                foreach (PlatformDef p in l.Platforms) mats.Add(p.Material);
                foreach (SphereType s in l.AllowedSpheres) spheres.Add(s);
                foreach (GravityZoneDef z in l.GravityZones) gravities.Add(z.Mode);
                // Every level must load into a live runtime with the three required anchors.
                LevelRuntime rt = LevelLoader.Load(l);
                Assert.NotNull(rt.Physics.PlayerBody);
                Assert.NotNull(rt.Player);
                Assert.True(rt.Player.Body.IsDynamic);
                Assert.Equal(l.StartSphere, rt.Player.Type);
                Assert.True(rt.Checkpoints.Count == l.Checkpoints.Count);
                Assert.True(rt.Pickups.Count == l.Pickups.Count);
                // Start and goal must not be inside a solid platform.
                Assert.False(OverlapsSolid(l, l.StartX, l.StartY, 10f), "Level " + i + " start overlaps a platform.");
                Assert.False(OverlapsSolid(l, l.GoalX, l.GoalY, 6f), "Level " + i + " goal overlaps a platform.");
            }
            for (int w = 0; w < 5; w++) Assert.Equal(10, LevelCatalog.ForWorld((WorldTheme)w).Count);
            Assert.Equal(50, signatures.Count);
            Assert.True(mechKinds.Count >= 14, "Campaign should use at least 14 mechanism kinds, found " + mechKinds.Count);
            Assert.True(hazardKinds.Count >= 8, "Campaign should use at least 8 hazard kinds, found " + hazardKinds.Count);
            Assert.True(mats.Count >= 8, "Campaign should use at least 8 materials, found " + mats.Count);
            Assert.True(spheres.Count >= 6, "Campaign should use every special sphere, found " + spheres.Count);
            Assert.True(gravities.Count >= 6, "Campaign should use varied gravity zones, found " + gravities.Count);
            Assert.True(LevelCatalog.All.Any(l => l.Theme == WorldTheme.GravityCore && l.GravityZones.Any(z => z.Mode == GravityZoneMode.Inverted)));
            Assert.True(LevelCatalog.All.Any(l => l.GravityZones.Any(z => z.Mode == GravityZoneMode.Zero)));
            Assert.True(LevelCatalog.All.Any(l => l.GravityZones.Any(z => z.Mode == GravityZoneMode.Right)));
            Assert.True(LevelCatalog.All.Any(l => l.GravityZones.Any(z => z.Mode == GravityZoneMode.Custom)));
            // Every challenge references a real level and has a real restriction.
            Assert.True(ChallengeCatalog.All.Length >= 8);
            foreach (ChallengeDef c in ChallengeCatalog.All)
            {
                Assert.NotNull(LevelCatalog.Get(c.LevelIndex));
                Assert.False(string.IsNullOrWhiteSpace(c.Name));
                Assert.False(string.IsNullOrWhiteSpace(c.Description));
                Assert.NotEqual(ChallengeRestriction.None, c.Restriction);
            }
            // Sandbox template is valid and has all sphere types available.
            SphericalLevelDef sandbox = LevelCatalog.CreateSandbox();
            Assert.True(LevelValidator.Validate(sandbox, out string serr), serr);
            Assert.Equal(7, sandbox.AllowedSpheres.Count);
        }

        /// <summary>
        /// Overlapses the solid using the specified l
        /// </summary>
        /// <param name="l">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="radius">The radius</param>
        /// <returns>The bool</returns>
        private static bool OverlapsSolid(SphericalLevelDef l, float x, float y, float radius)
        {
            foreach (PlatformDef p in l.Platforms)
            {
                if (Math.Abs(p.Rotation) > 0.001f) continue;
                if (Math.Abs(x - p.X) < p.Width * 0.5f + radius && Math.Abs(y - p.Y) < p.Height * 0.5f + radius) return true;
            }
            return false;
        }

        /// <summary>
        /// Tests that game goal completes with keys produces stars score and progress
        /// </summary>
        [Fact]
        public void Game_GoalCompletesWithKeysProducesStarsScoreAndProgress()
        {
            string dir = Path.Combine(Path.GetTempPath(), "spherical_progress_" + Guid.NewGuid().ToString("N"));
            try
            {
                SphericalConfiguration config = new SphericalConfiguration(dir);
                // Locked goal without keys.
                SphericalLevelDef locked = TestSupport.Flat(1000f, 720f);
                locked.Start(100f, 598f, SphereType.Normal);
                locked.Goal(700f, 598f, 1);
                SphericalGame lk = TestSupport.Game(locked, GameMode.Campaign, null, config);
                lk.Runtime.Player.Reset(700f, 598f);
                lk.Update(1f / 60f, new SphericalInput());
                Assert.Equal(PlayState.Playing, lk.State);
                Assert.False(string.IsNullOrEmpty(lk.Runtime.LastMessage));
                Assert.Contains("key", lk.Runtime.LastMessage.ToLowerInvariant());
                // With key collected the goal completes.
                SphericalLevelDef open = TestSupport.Flat(1000f, 720f);
                open.Start(100f, 598f, SphereType.Normal);
                open.Pickup(PickupKind.HiddenKey, 100f, 598f);
                open.Pickup(PickupKind.EnergyOrb, 100f, 598f);
                open.Pickup(PickupKind.GoldenSphere, 100f, 598f);
                open.Secret(100f, 598f, 120f, 120f, "Test Secret");
                open.Goal(700f, 598f, 1);
                SphericalGame g = TestSupport.Game(open, GameMode.Campaign, null, config);
                TestSupport.StepGame(g, 0.1f, new SphericalInput());
                Assert.Equal(1, g.Runtime.KeysCollected);
                Assert.True(g.Runtime.OrbsCollected == 1, $"Orb not collected; player x={g.Runtime.Player.Body.X}, y={g.Runtime.Player.Body.Y}, vx={g.Runtime.Player.Body.VX}, state={g.State}.");
                Assert.Equal(1, g.Runtime.GoldenCollected);
                Assert.Equal(1, g.Runtime.SecretsFound);
                g.Runtime.Player.Reset(700f, 598f);
                TestSupport.StepGame(g, 0.1f, new SphericalInput());
                Assert.Equal(PlayState.Completed, g.State);
                Assert.NotNull(g.LastResult);
                Assert.True(g.LastResult.Completed);
                Assert.True(g.LastResult.Stars >= 1 && g.LastResult.Stars <= 3);
                Assert.True(g.LastResult.Score > 0);
                Assert.Equal(1, g.LastResult.Keys);
                Assert.Equal(1, g.LastResult.SecretsFound);
                Assert.Equal(1, g.LastResult.TotalSecrets);
                // Campaign progress unlock on the real first level.
                SphericalGame campaign = TestSupport.Game(LevelCatalog.Get(1), GameMode.Campaign, null, config);
                campaign.Runtime.Player.Reset(LevelCatalog.Get(1).GoalX, LevelCatalog.Get(1).GoalY);
                TestSupport.StepGame(campaign, 0.1f, new SphericalInput());
                Assert.Equal(PlayState.Completed, campaign.State);
                Assert.NotNull(campaign.LastResult);
                LevelProgress lp = config.Progress.Get(LevelCatalog.Get(1).Id);
                Assert.True(lp.Completions >= 1);
                Assert.True(lp.Stars >= 1);
                Assert.True(lp.BestTime >= 0f);
                Assert.True(config.Progress.IsLevelUnlocked(LevelCatalog.Get(2).Id));
                Assert.True(config.Progress.IsWorldUnlocked(WorldTheme.GreenValley));
                Assert.Contains("first_completion", config.Progress.Achievements);
                Assert.True(config.Progress.TotalCompletions >= 1);
                Assert.True(config.Progress.CompletionPercent() > 0f);
                Assert.True(File.Exists(SphericalSaveSystem.ProgressPath(dir)));

                // Star rating checks time, restarts/failures, optional collectibles and secrets.
                SphericalLevelDef starLevel = LevelCatalog.Get(1);
                SphericalRunResult perfect = new SphericalRunResult { Completed = true, TimeSeconds = starLevel.GoldTime - 1f, Restarts = 0, Failures = 0, Orbs = starLevel.TotalOrbs, Keys = starLevel.TotalKeys, GoldenSpheres = starLevel.TotalGolden, SecretsFound = 1, TotalSecrets = 1, TotalOrbs = starLevel.TotalOrbs, TotalKeys = starLevel.TotalKeys, TotalGolden = starLevel.TotalGolden };
                Assert.Equal(3, StarRating.Calculate(starLevel, perfect));
                SphericalRunResult slow = new SphericalRunResult { Completed = true, TimeSeconds = starLevel.ParTime + 20f, Restarts = 4, Failures = 5, Orbs = 0, TotalOrbs = starLevel.TotalOrbs, TotalKeys = starLevel.TotalKeys, TotalGolden = starLevel.TotalGolden, TotalSecrets = 1, SecretsFound = 0 };
                Assert.Equal(1, StarRating.Calculate(starLevel, slow));
                SphericalRunResult medium = new SphericalRunResult { Completed = true, TimeSeconds = starLevel.ParTime - 1f, Restarts = 1, Failures = 1, Orbs = 0, TotalOrbs = starLevel.TotalOrbs, TotalKeys = starLevel.TotalKeys, TotalGolden = starLevel.TotalGolden, TotalSecrets = 1, SecretsFound = 0 };
                Assert.Equal(2, StarRating.Calculate(starLevel, medium));
                Assert.Equal(0, StarRating.Calculate(starLevel, new SphericalRunResult { Completed = false }));
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }

        /// <summary>
        /// Tests that game hazards respawn at checkpoints and full restart cleans state
        /// </summary>
        [Fact]
        public void Game_HazardsRespawnAtCheckpointsAndFullRestartCleansState()
        {
            // Spikes kill -> respawn at start; Restart clears collected pickups and timers.
            SphericalLevelDef level = TestSupport.Flat(1280f, 720f);
            level.Start(100f, 598f, SphereType.Normal);
            level.Spikes(320f, 621f, 70f, 22f);
            level.Pickup(PickupKind.EnergyOrb, 170f, 598f);
            SphericalGame g = TestSupport.Game(level);
            TestSupport.StepGame(g, 0.5f, new SphericalInput { MoveX = 1f }, 120f);
            Assert.True(g.Runtime.OrbsCollected == 1, $"Orb not collected; player x={g.Runtime.Player.Body.X}, y={g.Runtime.Player.Body.Y}, vx={g.Runtime.Player.Body.VX}, state={g.State}.");
            TestSupport.StepGame(g, 1.4f, new SphericalInput { MoveX = 1f }, 120f);
            Assert.True(g.Failures >= 1, "Rolling into spikes must cause a failure.");
            Assert.True(TestSupport.Dist(g.Runtime.Player.Body.X, g.Runtime.Player.Body.Y, level.StartX, level.StartY) < 50f);
            Assert.Equal(0, g.Restarts);
            g.RestartLevel();
            Assert.Equal(1, g.Restarts);
            Assert.Equal(0, g.Runtime.OrbsCollected);
            Assert.True(g.Runtime.Player.Body.X < 150f);
            Assert.True(g.LevelTime < 0.2f);
            Assert.Equal(PlayState.Playing, g.State);

            // Checkpoint changes the respawn point.
            SphericalLevelDef cpLevel = TestSupport.Flat(1280f, 720f);
            cpLevel.Start(100f, 598f, SphereType.Normal);
            cpLevel.Checkpoint(170f, 598f);
            cpLevel.Spikes(380f, 621f, 70f, 22f);
            SphericalGame cg = TestSupport.Game(cpLevel);
            TestSupport.StepGame(cg, 0.5f, new SphericalInput { MoveX = 1f }, 120f);
            Assert.True(cg.Runtime.Checkpoints[0].Reached);
            for (int i = 0; i < 400 && cg.Failures == 0; i++) cg.Update(1f / 120f, new SphericalInput { MoveX = 1f });
            Assert.True(cg.Failures >= 1);
            Assert.True(TestSupport.Dist(cg.Runtime.Player.Body.X, cg.Runtime.Player.Body.Y, 170f, 598f) < 60f, "Player should respawn at the last checkpoint.");

            // Other hazards: water, saw, laser, crusher, electric, fire all trigger failures.
            foreach (HazardKind kind in new[] { HazardKind.DeepWater, HazardKind.Saw, HazardKind.Laser, HazardKind.Crusher, HazardKind.ElectricZone, HazardKind.Fire })
            {
                SphericalLevelDef hz = TestSupport.Flat(1280f, 720f);
                hz.Start(140f, 598f, SphereType.Normal);
                HazardDef def = new HazardDef { Id = 1, Kind = kind, X = 140f, Y = 598f, Width = 90f, Height = 46f, Radius = 40f, Period = 3f, Phase = 0f, ActiveRatio = 0.8f };
                if (kind == HazardKind.Crusher || kind == HazardKind.FallingBlock) { def.Width = 140f; def.Height = 90f; def.Y = 600f; }
                hz.Hazards.Add(def);
                SphericalGame hg = TestSupport.Game(hz);
                hg.Runtime.Elapsed = 0.2f;
                TestSupport.StepGame(hg, 0.1f, new SphericalInput());
                Assert.True(hg.Failures >= 1 || hg.State == PlayState.Failed, "Hazard " + kind + " did not hurt the player.");
            }
            // Restart rules: PerfectRun and NoRestart challenges fail when restarting; NoJump forbids jumps.
            SphericalGame perfect = TestSupport.Game(level, GameMode.PerfectRun);
            perfect.RestartLevel();
            Assert.Equal(PlayState.Failed, perfect.State);
            Assert.True(perfect.FailedChallenge);
            ChallengeDef noRestart = new ChallengeDef { Id = "t_nr", Name = "No Restart", LevelIndex = 1, Restriction = ChallengeRestriction.NoRestart };
            SphericalGame nr = TestSupport.Game(TestSupport.Flat(), GameMode.Challenge, noRestart);
            nr.RestartLevel();
            Assert.Equal(PlayState.Failed, nr.State);
            ChallengeDef noJump = new ChallengeDef { Id = "t_nj", Name = "No Jump", LevelIndex = 1, Restriction = ChallengeRestriction.NoJump };
            SphericalGame nj = TestSupport.Game(TestSupport.Flat(), GameMode.Challenge, noJump);
            float y0 = nj.Runtime.Player.Body.Y;
            TestSupport.StepGame(nj, 0.4f, new SphericalInput { JumpPressed = true, JumpHeld = true });
            Assert.Equal(0, nj.Runtime.Player.Jumps);
            Assert.True(nj.Runtime.Player.Body.Y > y0 - 5f);
            ChallengeDef timed = new ChallengeDef { Id = "t_time", Name = "Timed", LevelIndex = 1, Restriction = ChallengeRestriction.TimeLimit, TimeLimit = 0.2f };
            SphericalGame td = TestSupport.Game(TestSupport.Flat(2400f, 720f), GameMode.Challenge, timed);
            TestSupport.StepGame(td, 0.5f, new SphericalInput());
            Assert.Equal(PlayState.Failed, td.State);
            Assert.Contains("time", td.FailureReason.ToLowerInvariant());
            ChallengeDef heavy = new ChallengeDef { Id = "t_heavy", Name = "Heavy Only", LevelIndex = 1, Restriction = ChallengeRestriction.HeavyOnly, ForcedSphere = SphereType.Heavy };
            SphericalGame hg2 = TestSupport.Game(TestSupport.Flat(), GameMode.Challenge, heavy);
            Assert.Equal(SphereType.Heavy, hg2.Runtime.Player.Type);
            Assert.Single(hg2.Runtime.AllowedSpheres);
            ChallengeDef forbid = new ChallengeDef { Id = "t_forbid", Name = "No Ice", LevelIndex = 1, Restriction = ChallengeRestriction.ForbidMaterial, ForbiddenMaterial = MaterialType.Ice };
            SphericalLevelDef iceGround = TestSupport.Flat();
            iceGround.Platforms.Clear();
            iceGround.Box(640f, 675f, 1280f, 90f, MaterialType.Ice);
            SphericalGame fg = TestSupport.Game(iceGround, GameMode.Challenge, forbid);
            TestSupport.StepGame(fg, 0.3f, new SphericalInput());
            Assert.Equal(PlayState.Failed, fg.State);
            Assert.Contains("forbidden", fg.FailureReason.ToLowerInvariant());
            ChallengeDef noLost = new ChallengeDef { Id = "t_lost", Name = "No Lost", LevelIndex = 1, Restriction = ChallengeRestriction.NoLostObjects };
            SphericalLevelDef cargo = TestSupport.Flat();
            cargo.Obj(DynamicObjectKind.Crate, 300f, 600f, 38f, 38f, MaterialType.Wood);
            SphericalGame lg = TestSupport.Game(cargo, GameMode.Challenge, noLost);
            lg.Runtime.Objects[0].Body.Y = cargo.Height + 300f;
            TestSupport.StepGame(lg, 0.1f, new SphericalInput());
            Assert.Equal(PlayState.Failed, lg.State);
        }

        /// <summary>
        /// Tests that game crystal breaks and meltable ice blocks feed door channels
        /// </summary>
        [Fact]
        public void Game_CrystalBreaksAndMeltableIceBlocksFeedDoorChannels()
        {
            foreach (bool mechanismBlock in new[] { false, true })
            {
                SphericalLevelDef l = TestSupport.Flat(1200f, 720f);
                l.Start(200f, 598f, SphereType.Heavy);
                if (mechanismBlock) l.Breakable(400f, 590f, 36f, 80f, MaterialType.Crystal, "brk");
                else l.BreakableBox(400f, 590f, 36f, 80f, MaterialType.Crystal, "brk");
                l.Door(700f, 570f, 28f, 120f, "brk");
                SphericalGame g = TestSupport.Game(l);
                g.Runtime.Player.Body.VX = 420f;
                TestSupport.StepGame(g, 2.0f, new SphericalInput { MoveX = 1f }, 120f);
                Assert.True(g.Runtime.ExternalSignals.TryGetValue("brk", out bool brk) && brk, $"Breaking crystal must latch its channel (player x={g.Runtime.Player.Body.X}, broken={g.Runtime.Platforms.Any(p => p.Broken) || g.Runtime.Mechanisms.Any(m => m.Broken)}, fail={g.Failures}).");
                RuntimeMechanism door = g.Runtime.Mechanisms.First(m => m.Def.Kind == MechanismKind.Door);
                Assert.False(door.Body.Collides, "Broken block channel should open its door.");
                if (mechanismBlock) Assert.True(g.Runtime.Mechanisms.First(m => m.Def.Kind == MechanismKind.BreakablePlatform).Broken);
                else Assert.True(g.Runtime.Platforms.Any(p => p.Broken));
            }
            // Fire melds through ice and leaves a channel signal.
            SphericalLevelDef fire = TestSupport.Flat(1200f, 720f);
            fire.Start(100f, 598f, SphereType.Fire);
            fire.IceBlock(360f, 590f, 36f, 80f, true, "icebreak", true);
            fire.Door(700f, 570f, 28f, 120f, "icebreak");
            SphericalGame fg = TestSupport.Game(fire);
            TestSupport.StepGame(fg, 1.2f, new SphericalInput { MoveX = 1f }, 120f);
            Assert.True(fg.Runtime.Platforms.Any(p => p.Melted));
            Assert.False(fg.Runtime.Mechanisms[0].Body.Collides);
        }
    }
}
