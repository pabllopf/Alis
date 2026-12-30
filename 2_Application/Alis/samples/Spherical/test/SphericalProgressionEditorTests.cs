using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Alis.Sample.Spherical;
using Xunit;

namespace Alis.Sample.Spherical.Tests
{
    /// <summary>
    /// The spherical progression editor tests class
    /// </summary>
    public sealed class SphericalProgressionEditorTests
    {
        /// <summary>
        /// Tests that persistence save load preserves stars records collectibles settings achievements challenges and custom levels
        /// </summary>
        [Fact]
        public void Persistence_SaveLoadPreservesStarsRecordsCollectiblesSettingsAchievementsChallengesAndCustomLevels()
        {
            string dir = Path.Combine(Path.GetTempPath(), "spherical_save_" + Guid.NewGuid().ToString("N"));
            try
            {
                SphericalConfiguration cfg = new SphericalConfiguration(dir);
                SphericalGame g1 = TestSupport.Game(LevelCatalog.Get(1), GameMode.Campaign, null, cfg);
                g1.Runtime.Player.Reset(LevelCatalog.Get(1).GoalX, LevelCatalog.Get(1).GoalY);
                TestSupport.StepGame(g1, 0.1f, new SphericalInput());
                Assert.Equal(PlayState.Completed, g1.State);
                SphericalGame g2 = TestSupport.Game(LevelCatalog.Get(2), GameMode.Campaign, null, cfg);
                g2.Runtime.Player.Reset(LevelCatalog.Get(2).GoalX, LevelCatalog.Get(2).GoalY);
                TestSupport.StepGame(g2, 0.1f, new SphericalInput());
                Assert.Equal(PlayState.Completed, g2.State);
                // Complete a challenge and unlock an achievement.
                ChallengeDef ch = ChallengeCatalog.All[0];
                SphericalGame cg = TestSupport.Game(LevelCatalog.Get(ch.LevelIndex), GameMode.Challenge, ch, cfg);
                cg.Runtime.Player.Reset(LevelCatalog.Get(ch.LevelIndex).GoalX, LevelCatalog.Get(ch.LevelIndex).GoalY);
                TestSupport.StepGame(cg, 0.1f, new SphericalInput());
                Assert.Equal(PlayState.Completed, cg.State);
                cfg.Progress.Settings.MusicVolume = 33;
                cfg.Progress.Settings.SfxVolume = 81;
                cfg.Progress.Settings.MusicEnabled = false;
                cfg.Progress.Settings.Controls.CameraSmoothing = 11.5f;
                cfg.Progress.Settings.Controls.AccelerationScale = 1.4f;
                ProgressionSystem.Unlock(cfg.Progress, "editor");
                int customId = cfg.Progress.CustomLevels.Count;
                SphericalLevelDef custom = TestSupport.Flat(1000f, 720f);
                custom.Id = "my_custom"; custom.Name = "My Custom Puzzle"; custom.IsCustom = true;
                custom.Pickup(PickupKind.EnergyOrb, 200f, 580f);
                cfg.Progress.CustomLevels.Add(custom);
                Assert.True(cfg.SaveSettings());
                Assert.True(cfg.SaveProgress());
                Assert.True(File.Exists(SphericalSaveSystem.ProgressPath(dir)));
                string text = File.ReadAllText(SphericalSaveSystem.ProgressPath(dir));
                Assert.StartsWith(SphericalConstants.SaveHeader, text.TrimStart('\uFEFF'));
                Assert.EndsWith(SphericalConstants.SaveEnd, text.TrimEnd());

                SphericalConfiguration loaded = new SphericalConfiguration(dir);
                Assert.True(string.IsNullOrEmpty(loaded.LastError), loaded.LastError);
                Assert.Equal(33, loaded.Settings.MusicVolume);
                Assert.Equal(81, loaded.Settings.SfxVolume);
                Assert.False(loaded.Settings.MusicEnabled);
                Assert.InRange(loaded.Settings.Controls.CameraSmoothing, 11.4f, 11.6f);
                Assert.InRange(loaded.Settings.Controls.AccelerationScale, 1.39f, 1.41f);
                LevelProgress lp1 = loaded.Progress.Get(LevelCatalog.Get(1).Id);
                Assert.True(lp1.Unlocked && lp1.Completions >= 1 && lp1.Stars >= 1 && lp1.BestTime >= 0f);
                Assert.True(loaded.Progress.IsLevelUnlocked(LevelCatalog.Get(3).Id));
                Assert.Contains("first_completion", loaded.Progress.Achievements);
                Assert.Contains("editor", loaded.Progress.Achievements);
                Assert.Contains(ch.Id, loaded.Progress.CompletedChallenges);
                Assert.True(loaded.Progress.Get(LevelCatalog.Get(ch.LevelIndex).Id).ChallengeCompleted);
                Assert.True(loaded.Progress.TotalCompletions >= 3);
                Assert.True(loaded.Progress.CompletionPercent() > 0f);
                Assert.Equal(1, loaded.Progress.CustomLevels.Count);
                Assert.Equal("my_custom", loaded.Progress.CustomLevels[0].Id);
                Assert.Equal(1, loaded.Progress.CustomLevels[0].Pickups.Count);
                Assert.True(LevelValidator.Validate(loaded.Progress.CustomLevels[0], out _));

                // Missing save yields defaults; corrupted header/truncated file reports error and falls back safely.
                string emptyDir = Path.Combine(dir, "empty");
                SphericalConfiguration fresh = new SphericalConfiguration(emptyDir);
                Assert.True(fresh.Progress.IsLevelUnlocked("w1_01"));
                Assert.False(fresh.Progress.IsLevelUnlocked("w1_02"));
                string path = SphericalSaveSystem.ProgressPath(dir);
                string original = File.ReadAllText(path);
                File.WriteAllText(path, "NOT_SPHERICAL\n{}\nEND\n");
                ProgressState corrupt = SphericalSaveSystem.LoadProgress(dir, out string err);
                Assert.False(string.IsNullOrEmpty(err));
                Assert.True(corrupt.IsLevelUnlocked("w1_01"));
                File.WriteAllText(path, original.Substring(0, original.Length - 15));
                ProgressState truncated = SphericalSaveSystem.LoadProgress(dir, out err);
                Assert.False(string.IsNullOrEmpty(err));
                Assert.NotNull(truncated);
                Assert.True(SphericalSaveSystem.DeleteProgress(dir, out err));
                Assert.False(File.Exists(path));
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }

        /// <summary>
        /// Tests that editor places selects transforms saves loads and playtests custom levels
        /// </summary>
        [Fact]
        public void Editor_PlacesSelectsTransformsSavesLoadsAndPlaytestsCustomLevels()
        {
            string dir = Path.Combine(Path.GetTempPath(), "spherical_editor_" + Guid.NewGuid().ToString("N"));
            try
            {
                SphericalConfiguration cfg = new SphericalConfiguration(dir);
                LevelEditor editor = new LevelEditor();
                Assert.NotNull(editor.Level);
                Assert.True(editor.Validate(out string err), err);
                Assert.True(editor.GridSnap);
                Assert.Equal(128f, editor.Snap(120f));

                // Place one of every tool category through the real placement API.
                EditorTool[] tools =
                {
                    EditorTool.Platform, EditorTool.Ramp, EditorTool.Crate, EditorTool.Barrel, EditorTool.Weight, EditorTool.MetalBox,
                    EditorTool.FrozenBlock, EditorTool.Boulder, EditorTool.SecondarySphere, EditorTool.PressurePlate, EditorTool.Lever, EditorTool.Door,
                    EditorTool.MovingPlatform, EditorTool.Hydraulic, EditorTool.Spring, EditorTool.Fan, EditorTool.Magnet, EditorTool.Gear,
                    EditorTool.Conveyor, EditorTool.Pulley, EditorTool.Spikes, EditorTool.Saw, EditorTool.Laser, EditorTool.Crusher,
                    EditorTool.ElectricZone, EditorTool.Water, EditorTool.GravityZone, EditorTool.Orb, EditorTool.HiddenKey, EditorTool.GoldenSphere,
                    EditorTool.Checkpoint, EditorTool.Secret
                };
                int i = 0;
                foreach (EditorTool tool in tools)
                {
                    editor.Tool = tool;
                    float x = 200f + (i % 6) * 160f, y = 200f + (i / 6) * 120f;
                    Assert.True(editor.Click(x, y), "Tool " + tool + " failed to place.");
                    i++;
                }
                Assert.True(editor.Level.Objects.Count >= 7);
                Assert.True(editor.Level.Mechanisms.Count >= 11);
                Assert.True(editor.Level.Hazards.Count >= 6);
                Assert.True(editor.Level.Pickups.Count >= 3);
                Assert.True(editor.Level.GravityZones.Count >= 1);
                Assert.True(editor.Level.Secrets.Count >= 1);
                Assert.True(editor.Level.Checkpoints.Count >= 1);
                Assert.True(editor.Level.Platforms.Count >= 5);

                // Select, move, rotate, scale, duplicate and delete a platform.
                editor.Tool = EditorTool.Select;
                Assert.True(editor.Click(200f, 200f));
                Assert.Equal(1, editor.SelectedKind);
                int platformCount = editor.Level.Platforms.Count;
                editor.MoveSelected(32f, -16f);
                editor.RotateSelected(15f);
                editor.ScaleSelected(48f);
                Assert.True(editor.Level.Platforms.Any(p => Math.Abs(p.Width - 176f) < 0.1f));
                editor.DuplicateSelected();
                Assert.Equal(platformCount + 1, editor.Level.Platforms.Count);
                editor.DeleteSelected();
                Assert.Equal(platformCount, editor.Level.Platforms.Count);
                Assert.True(editor.Click(200f, 200f));
                Assert.True(editor.CycleMaterial(1));
                Assert.False(editor.Click(-500f, -500f));

                // Layer filtering and grid toggle.
                editor.Layer = EditorLayer.Objects;
                Assert.True(editor.Click(520f, 200f));
                editor.GridSnap = false;
                Assert.Equal(123.4f, editor.Snap(123.4f), 3);
                editor.Layer = EditorLayer.All; editor.GridSnap = true;

                // Save, clone, serialize, validate and reload through the configuration.
                editor.Level.Name = "Editor Test Level";
                Assert.True(editor.SaveCustom(cfg, out err), err);
                Assert.Single(cfg.Progress.CustomLevels);
                SphericalLevelDef saved = cfg.Progress.CustomLevels[0];
                string json = LevelSerializer.ToJson(saved);
                SphericalLevelDef roundtrip = LevelSerializer.FromJson(json);
                Assert.Equal(saved.Id, roundtrip.Id);
                Assert.Equal(saved.Platforms.Count, roundtrip.Platforms.Count);
                Assert.Equal(saved.Mechanisms.Count, roundtrip.Mechanisms.Count);
                Assert.Equal(saved.Hazards.Count, roundtrip.Hazards.Count);
                Assert.True(LevelValidator.Validate(roundtrip, out err), err);
                LevelEditor editor2 = new LevelEditor();
                editor2.Load(saved);
                Assert.Equal("Editor Test Level", editor2.Level.Name);
                // Playtest the custom level; it loads into live physics and can be completed.
                SphericalGame game = TestSupport.Game(roundtrip, GameMode.Campaign, null, cfg);
                Assert.NotNull(game.Runtime);
                game.Runtime.Player.Reset(roundtrip.GoalX, roundtrip.GoalY);
                TestSupport.StepGame(game, 0.1f, new SphericalInput());
                Assert.Equal(PlayState.Completed, game.State);
                // Invalid level fails validation and refuses saving.
                editor.NewLevel();
                editor.Level.Platforms.Clear();
                Assert.False(editor.Validate(out err));
                Assert.False(editor.SaveCustom(cfg, out err));
                Assert.Contains("validation", err.ToLowerInvariant());
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }

        /// <summary>
        /// Tests that stability all levels load fast and complex simulation stays bounded
        /// </summary>
        [Fact]
        public void Stability_AllLevelsLoadFastAndComplexSimulationStaysBounded()
        {
            Stopwatch sw = Stopwatch.StartNew();
            foreach (SphericalLevelDef l in LevelCatalog.All)
            {
                LevelRuntime rt = LevelLoader.Load(l);
                Assert.NotNull(rt.Player);
            }
            sw.Stop();
            Assert.True(sw.Elapsed.TotalSeconds < 10.0, "Loading 50 levels took too long: " + sw.Elapsed.TotalSeconds);

            // Simulate a dense Gravity Core level for several seconds without exceptions or unbounded bodies.
            SphericalGame g = TestSupport.Game(LevelCatalog.Get(50), GameMode.Campaign);
            int initialBodies = g.Runtime.Physics.Bodies.Count;
            SphericalInput input = new SphericalInput();
            Stopwatch sim = Stopwatch.StartNew();
            for (int i = 0; i < 300; i++)
            {
                input.MoveX = (i / 60) % 2 == 0 ? 1f : -1f;
                input.JumpPressed = i % 45 == 0;
                input.JumpHeld = i % 45 < 10;
                g.Update(1f / 60f, input);
            }
            sim.Stop();
            Assert.True(sim.Elapsed.TotalSeconds < 8.0, "Simulation took too long: " + sim.Elapsed.TotalSeconds);
            Assert.True(g.Runtime.Physics.Bodies.Count <= initialBodies + 2);
            Assert.True(g.Runtime.Physics.LastContactCount >= 0);
            Assert.False(float.IsNaN(g.Runtime.Player.Body.X) || float.IsNaN(g.Runtime.Player.Body.Y));
            // Restarting resets the simulation deterministically with fresh state.
            g.RestartLevel();
            Assert.Equal(1, g.Restarts);
            for (int i = 0; i < 90; i++) g.Update(1f / 60f, new SphericalInput { MoveX = 1f });
            float firstRunX = g.Runtime.Player.Body.X;
            g.StartLevel(LevelCatalog.Get(50), GameMode.Campaign);
            for (int i = 0; i < 90; i++) g.Update(1f / 60f, new SphericalInput { MoveX = 1f });
            Assert.InRange(Math.Abs(firstRunX - g.Runtime.Player.Body.X), 0f, 4f);
            // Sandbox loads and simulates with all special spheres available.
            SphericalGame sandbox = new SphericalGame();
            sandbox.StartLevel(0, GameMode.Sandbox);
            Assert.Equal(GameMode.Sandbox, sandbox.Mode);
            Assert.Equal(7, sandbox.Runtime.AllowedSpheres.Count);
            sandbox.Runtime.CycleSphere();
            Assert.NotEqual(SphereType.Normal, sandbox.Runtime.Player.Type);
            TestSupport.StepGame(sandbox, 0.5f, new SphericalInput { MoveX = 1f });
            Assert.Equal(PlayState.Playing, sandbox.State);
        }
    }
}
