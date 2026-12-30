using System;
using System.IO;
using System.Reflection;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.Spherical.Tests
{
    /// <summary>
    /// The spherical director tests class
    /// </summary>
    public sealed class SphericalDirectorTests
    {
        /// <summary>
        /// The non public
        /// </summary>
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        /// <summary>
        /// Sets the field using the specified d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void SetField(SphericalDirector d, string name, object value) => typeof(SphericalDirector).GetField(name, PrivateInstance).SetValue(d, value);
        /// <summary>
        /// Gets the field using the specified d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="name">The name</param>
        /// <returns>The object</returns>
        private static object GetField(SphericalDirector d, string name) => typeof(SphericalDirector).GetField(name, PrivateInstance).GetValue(d);
        /// <summary>
        /// Invokes the d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="method">The method</param>
        /// <param name="args">The args</param>
        private static void Invoke(SphericalDirector d, string method, params object[] args) => typeof(SphericalDirector).GetMethod(method, PrivateInstance).Invoke(d, args);

        /// <summary>
        /// Draws the d
        /// </summary>
        /// <param name="d">The </param>
        private static void Draw(SphericalDirector d)
        {
            UiBatch ui = new UiBatch();
            Invoke(d, "DrawGame", ui, UiViewport.Fit(1280, 720));
            Assert.True(ui.Count > 0);
        }

        /// <summary>
        /// Frames the d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="dt">The dt</param>
        private static void Frame(SphericalDirector d, float dt = 1f / 60f)
        {
            Invoke(d, "UpdateGame", dt);
        }

        /// <summary>
        /// Tests that director renders every menu and screen without exceptions
        /// </summary>
        [Fact]
        public void Director_RendersEveryMenuAndScreenWithoutExceptions()
        {
            string dir = Path.Combine(Path.GetTempPath(), "spherical_director_" + Guid.NewGuid().ToString("N"));
            try
            {
                SphericalConfiguration cfg = new SphericalConfiguration(dir);
                SphericalDirector d = new SphericalDirector(cfg);
                Draw(d); // main menu

                SetField(d, "_screen", SphericalScreen.Worlds); Draw(d);
                SetField(d, "_selectedWorld", WorldTheme.IndustrialComplex); SetField(d, "_screen", SphericalScreen.LevelSelect); Draw(d);
                SetField(d, "_selectedGameMode", GameMode.TimeAttack); Draw(d);
                SetField(d, "_selectedGameMode", GameMode.PerfectRun); Draw(d);
                SetField(d, "_challengeIndex", 0); SetField(d, "_screen", SphericalScreen.Challenges); Draw(d);
                SetField(d, "_settingsReturn", SphericalScreen.MainMenu); SetField(d, "_screen", SphericalScreen.Settings); Draw(d);
                SetField(d, "_controlsReturn", SphericalScreen.MainMenu); SetField(d, "_screen", SphericalScreen.Controls); Draw(d);
                SetField(d, "_screen", SphericalScreen.Credits); Draw(d);

                // Editor screen: place elements on the editor model and render preview + properties.
                Invoke(d, "OpenEditor");
                Draw(d);
                LevelEditor ed = d.Editor;
                ed.Tool = EditorTool.Crate;
                Assert.True(ed.Click(420f, 690f));
                SetField(d, "_editorPreviewDirty", true);
                Frame(d); Draw(d);
                ed.Tool = EditorTool.Platform;
                Assert.True(ed.Click(520f, 420f));
                ed.Tool = EditorTool.Select;
                ed.SelectAt(520f, 420f);
                SetField(d, "_editorPreviewDirty", true);
                Frame(d); Draw(d);
                // Playtest the custom level from the real editor.
                Invoke(d, "PlaytestEditor");
                Assert.Equal(SphericalScreen.Game, d.Screen);
                Frame(d); Draw(d);
                d.Game.Pause();
                Frame(d); Draw(d); // pause overlay
                Invoke(d, "ResumeGame");
                Frame(d); Draw(d);

                // Sandbox build and play modes.
                Invoke(d, "OpenSandbox");
                Assert.Equal(SphericalScreen.Sandbox, d.Screen);
                Draw(d);
                LevelEditor sb = d.Editor;
                sb.Tool = EditorTool.Barrel;
                Assert.True(sb.Click(460f, 700f));
                SetField(d, "_sandboxDirty", true);
                SetField(d, "_sandboxEditor", sb);
                Invoke(d, "ReloadSandbox");
                Frame(d); Draw(d);
                SetField(d, "_sandboxPlayMode", true);
                SetField(d, "_sandboxEditor", sb);
                Frame(d); Draw(d);
                SetField(d, "_sandboxPlayMode", false);

                // Real level completion -> complete overlay, progress saved, Continue advances.
                Invoke(d, "StartLevel", LevelCatalog.Get(1), GameMode.Campaign, null);
                Assert.Equal(SphericalScreen.Game, d.Screen);
                Frame(d); Draw(d);
                d.Game.Runtime.Player.Reset(LevelCatalog.Get(1).GoalX, LevelCatalog.Get(1).GoalY);
                Frame(d); Draw(d);
                Assert.Equal(PlayState.Completed, d.Game.State);
                Assert.True(cfg.Progress.Get("w1_01").Completions >= 1);
                Invoke(d, "ContinueAfterComplete");
                Assert.Equal(SphericalScreen.Game, d.Screen);
                Assert.Equal(2, d.Game.LevelDef.CampaignIndex);

                // Challenge failure overlay.
                SetField(d, "_challengeIndex", 0);
                Invoke(d, "StartSelectedChallenge");
                Frame(d); Draw(d);
                d.Game.ForceFailForTests("Test failure");
                Frame(d); Draw(d);
                Assert.Equal(PlayState.Failed, d.Game.State);
                Invoke(d, "RetryCurrent");
                Frame(d); Draw(d);
                Assert.Equal(PlayState.Playing, d.Game.State);

                // Settings from pause and virtual key handlers.
                d.Game.Pause();
                Invoke(d, "OpenSettings", SphericalScreen.Game);
                Draw(d);
                Invoke(d, "GoToScreen", SphericalScreen.Game);
                Draw(d);
                Invoke(d, "ResumeGame");
                Invoke(d, "OnGameKeyPressed", ConsoleKey.A);
                Frame(d); Draw(d);
                Invoke(d, "OnGameKeyReleased", ConsoleKey.A);
                Invoke(d, "ExitGameToMainMenu");
                Draw(d);
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }
    }
}
