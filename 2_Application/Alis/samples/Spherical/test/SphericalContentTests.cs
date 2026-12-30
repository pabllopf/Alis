using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Alis.Sample.Spherical;
using Xunit;

namespace Alis.Sample.Spherical.Tests
{
    /// <summary>
    /// The spherical content tests class
    /// </summary>
    public sealed class SphericalContentTests
    {
        /// <summary>
        /// Tests that game every campaign level completes when goal reached with required keys
        /// </summary>
        [Fact]
        public void Game_EveryCampaignLevelCompletesWhenGoalReachedWithRequiredKeys()
        {
            for (int i = 1; i <= 50; i++)
            {
                SphericalLevelDef def = LevelCatalog.Get(i);
                SphericalGame g = new SphericalGame();
                g.StartLevel(def, GameMode.Campaign);
                g.Runtime.KeysCollected = def.GoalRequiredKeys;
                g.Runtime.Player.Reset(def.GoalX, def.GoalY);
                TestSupport.StepGame(g, 0.1f, new SphericalInput());
                Assert.True(g.State == PlayState.Completed, "Level " + i + " (" + def.Name + ") did not complete at its goal, state=" + g.State + " reason=" + g.FailureReason + " left=" + g.Runtime.Player.Body.X + "," + g.Runtime.Player.Body.Y);
                Assert.NotNull(g.LastResult);
                Assert.True(g.LastResult.Completed);
                Assert.InRange(g.LastResult.Stars, 1, 3);
                Assert.True(g.LastResult.Score >= 0);
                SphericalRunResult result = g.LastResult;
                Assert.Equal(i, result.LevelIndex);
                Assert.Equal(def.Name, result.LevelName);
                Assert.Equal(def.Theme, result.Theme);
            }
        }

        /// <summary>
        /// Tests that assets embedded asset pack contains spherical backdrops spheres tiles props and audio
        /// </summary>
        [Fact]
        public void Assets_EmbeddedAssetPackContainsSphericalBackdropsSpheresTilesPropsAndAudio()
        {
            System.Reflection.Assembly assembly = typeof(SphericalGame).Assembly;
            using Stream stream = assembly.GetManifestResourceStream("Alis.Assets.assets.zip");
            Assert.NotNull(stream);
            using ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read);
            HashSet<string> names = new HashSet<string>(zip.Entries.Select(e => e.FullName.Replace('\\', '/')), StringComparer.Ordinal);
            Assert.True(names.Count >= 70, "Expected at least 70 embedded assets, found " + names.Count + ".");
            string[] required =
            {
                "app.bmp", "Backgrounds/bg_menu.bmp", "Backgrounds/bg_valley.bmp", "Backgrounds/bg_industrial.bmp", "Backgrounds/bg_frozen.bmp", "Backgrounds/bg_magnetic.bmp", "Backgrounds/bg_gravity.bmp",
                "Spheres/ball_normal.bmp", "Spheres/ball_heavy.bmp", "Spheres/ball_bouncy.bmp", "Spheres/ball_ice.bmp", "Spheres/ball_magnetic.bmp", "Spheres/ball_fire.bmp", "Spheres/ball_energy.bmp", "Spheres/shadow.bmp",
                "Tiles/stone.bmp", "Tiles/wood.bmp", "Tiles/metal.bmp", "Tiles/ice.bmp", "Tiles/crystal.bmp", "Tiles/rubber.bmp", "Tiles/sand.bmp", "Tiles/gel.bmp", "Tiles/adhesive.bmp", "Tiles/magnetic.bmp",
                "Props/crate.bmp", "Props/barrel.bmp", "Props/weight.bmp", "Props/boulder.bmp", "Props/gear.bmp", "Props/saw.bmp", "Props/spikes.bmp", "Props/spring.bmp", "Props/door.bmp", "Props/portal.bmp", "Props/checkpoint.bmp",
                "Props/orb.bmp", "Props/golden_sphere.bmp", "Props/key.bmp", "Props/fan.bmp", "Props/magnet.bmp", "Props/flame.bmp", "Props/emitter.bmp", "Props/conveyor.bmp", "Props/piston.bmp", "Props/spark.bmp", "Props/dot.bmp",
                "Audio/music_menu.wav", "Audio/music_valley.wav", "Audio/music_industrial.wav", "Audio/music_frozen.wav", "Audio/music_magnetic.wav", "Audio/music_gravity.wav",
                "Audio/roll_stone.wav", "Audio/roll_metal.wav", "Audio/roll_ice.wav", "Audio/roll_wood.wav", "Audio/roll_soft.wav",
                "Audio/jump.wav", "Audio/land.wav", "Audio/bounce.wav", "Audio/hit.wav", "Audio/switch.wav", "Audio/door.wav", "Audio/platform.wav", "Audio/pickup.wav", "Audio/hazard.wav", "Audio/victory.wav", "Audio/defeat.wav", "Audio/spring.wav", "Audio/break.wav", "Audio/mechanism.wav", "Audio/ui_button.wav"
            };
            foreach (string name in required) Assert.Contains(name, names);
            foreach (ZipArchiveEntry entry in zip.Entries) Assert.True(entry.Length > 0, "Asset " + entry.FullName + " is empty.");
            ZipArchiveEntry crate = zip.GetEntry("Props/crate.bmp");
            Assert.NotNull(crate);
            using Stream cs = crate.Open();
            byte[] header = new byte[2];
            Assert.Equal(2, cs.Read(header, 0, 2));
            Assert.Equal((byte)'B', header[0]); Assert.Equal((byte)'M', header[1]);
        }
    }
}
