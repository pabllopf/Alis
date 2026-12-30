using System;
using System.IO;
using System.Reflection;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.PoolLegends.Tests
{
    /// <summary>
    /// The pool director tests class
    /// </summary>
    public sealed class PoolDirectorTests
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
        private static void SetField(PoolDirector d, string name, object value) => typeof(PoolDirector).GetField(name, PrivateInstance).SetValue(d, value);
        /// <summary>
        /// Gets the field using the specified d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="name">The name</param>
        /// <returns>The object</returns>
        private static object GetField(PoolDirector d, string name) => typeof(PoolDirector).GetField(name, PrivateInstance).GetValue(d);
        /// <summary>
        /// Invokes the d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="method">The method</param>
        /// <param name="args">The args</param>
        /// <returns>The object</returns>
        private static object Invoke(PoolDirector d, string method, params object[] args) => typeof(PoolDirector).GetMethod(method, PrivateInstance).Invoke(d, args);

        /// <summary>
        /// Draws the d
        /// </summary>
        /// <param name="d">The </param>
        private static void Draw(PoolDirector d)
        {
            UiBatch ui = new UiBatch();
            Invoke(d, "DrawGame", ui, UiViewport.Fit(1280, 720));
            Assert.True(ui.Count > 0, "Screen " + d.Screen + " drew nothing");
        }

        /// <summary>
        /// Frames the d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="dt">The dt</param>
        private static void Frame(PoolDirector d, float dt = 1f / 60f) => Invoke(d, "UpdateGame", dt);

        /// <summary>
        /// Tests that director renders every screen menu view and overlay without exceptions
        /// </summary>
        [Fact]
        public void Director_RendersEveryScreenMenuViewAndOverlayWithoutExceptions()
        {
            string dir = Path.Combine(Path.GetTempPath(), "pool_director_" + Guid.NewGuid().ToString("N"));
            try
            {
                PoolConfiguration cfg = new PoolConfiguration(dir);
                PoolDirector d = new PoolDirector(cfg);
                // Every screen without an active match first.
                foreach (PoolScreen s in (PoolScreen[])Enum.GetValues(typeof(PoolScreen)))
                {
                    SetField(d, "_screen", s); Draw(d);
                }
                // Training tabs.
                foreach (int tab in new[] { 0, 1, 2 })
                {
                    SetField(d, "_trainingTab", tab); SetField(d, "_screen", PoolScreen.Training); Draw(d);
                }
                // Customization tabs.
                foreach (int tab in new[] { 0, 1, 2 })
                {
                    SetField(d, "_customTab", tab); SetField(d, "_screen", PoolScreen.Customization); Draw(d);
                }
                // Name editing path on player and menu screens.
                SetField(d, "_editingName", 0);
                Invoke(d, "OnGameKeyPressed", ConsoleKey.A); Invoke(d, "OnGameKeyReleased", ConsoleKey.A);
                Invoke(d, "OnGameKeyPressed", ConsoleKey.Backspace); Invoke(d, "OnGameKeyReleased", ConsoleKey.Backspace);
                Invoke(d, "OnGameKeyPressed", ConsoleKey.Enter); Invoke(d, "OnGameKeyReleased", ConsoleKey.Enter);
                SetField(d, "_editingName", -1);

                // Start a real quick match through the setup action.
                SetField(d, "_selectedMode", PoolGameMode.QuickMatch);
                SetField(d, "_selectedRules", RulesMode.EightBall);
                SetField(d, "_selectedDifficulty", AIDifficulty.Intermediate);
                SetField(d, "_playerSetupKind", 0);
                SetField(d, "_draftConfig", RulesConfig.ForMode(RulesMode.EightBall));
                Invoke(d, "StartConfiguredMatch");
                Assert.Equal(PoolScreen.Game, d.Screen);
                Assert.NotNull(d.World());
                Frame(d); Draw(d);
                // HUD controls, spin pad, side panel buttons, keyboard action paths.
                foreach (ConsoleKey k in new[] { ConsoleKey.T, ConsoleKey.G, ConsoleKey.D1, ConsoleKey.D2, ConsoleKey.D3, ConsoleKey.P, ConsoleKey.O, ConsoleKey.F5, ConsoleKey.F9, ConsoleKey.Spacebar, ConsoleKey.Escape, ConsoleKey.Escape })
                {
                    Invoke(d, "OnGameKeyPressed", k); Invoke(d, "OnGameKeyReleased", k);
                    Frame(d); Draw(d);
                }
                // Pause overlay.
                Invoke(d, "TogglePause"); Draw(d); Invoke(d, "TogglePause");
                // Force a legal game-over state and render the result overlay.
                d.Game.Match.GameOver = true; d.Game.Match.WinnerIndex = 0;
                Invoke(d, "HandleMatchFinished");
                SetField(d, "_resultDismissed", false); Draw(d);
                SetField(d, "_resultDismissed", true); d.Game.Match.GameOver = false;
                // Save and load through the director actions.
                Assert.True((bool)Invoke(d, "SaveMatchSlot", 1));
                Assert.True((bool)Invoke(d, "LoadMatchSlot", 1));
                Assert.Equal(PoolScreen.Game, d.Screen);
                Frame(d); Draw(d);

                // Training, challenge and scenario launches.
                Invoke(d, "StartTrainingIndex", 0);
                Assert.True(d.Game.TrainingActive);
                Frame(d); Draw(d);
                d.Game.Training.Completed = true;
                Invoke(d, "HandleTrainingFinished");
                SetField(d, "_resultDismissed", false); Draw(d);
                SetField(d, "_resultDismissed", true);
                Invoke(d, "StartChallengeIndex", 4);
                Assert.True(d.Game.ChallengeActive);
                Frame(d); Draw(d);
                d.Game.Challenges.Completed = true;
                Invoke(d, "HandleChallengeFinished");
                SetField(d, "_resultDismissed", false); Draw(d);
                SetField(d, "_resultDismissed", true);
                Invoke(d, "StartFreePractice");
                Frame(d); Draw(d);
                // Scenario play through training library helper.
                PoolScenario sc = ScenarioCatalog.Get("bank_shot");
                Invoke(d, "PlayScenario", sc, false);
                Assert.Equal(PoolScreen.Game, d.Screen);
                Frame(d); Draw(d);
                // Restart current match path.
                Invoke(d, "RestartCurrentMatch"); Frame(d); Draw(d);
                // Exit to menu and continue screens.
                Invoke(d, "ExitToMenu");
                Assert.Equal(PoolScreen.MainMenu, d.Screen);
                // Screen with active tournament and career completion states.
                cfg.Profile.ActiveTournament = TournamentManager.Create(cfg.Profile, 8, AIDifficulty.Intermediate, RulesMode.EightBall, "Render Cup", 7);
                Invoke(d, "StartCareerStage");
                Frame(d); Draw(d);
                SetField(d, "_screen", PoolScreen.Career); Draw(d);
                SetField(d, "_screen", PoolScreen.Tournaments); Draw(d);
                // Editor tool switching and table preview.
                SetField(d, "_screen", PoolScreen.Editor);
                foreach (int tool in new[] { 0, 1, 2, 3 }) { SetField(d, "_editorTool", tool); Frame(d); Draw(d); }
                // Every screen once more with populated profile/history from the match.
                foreach (PoolScreen s in (PoolScreen[])Enum.GetValues(typeof(PoolScreen)))
                {
                    SetField(d, "_screen", s); Frame(d); Draw(d);
                }
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }
    }

    /// <summary>
    /// The pool director test extensions class
    /// </summary>
    internal static class PoolDirectorTestExtensions
    {
        /// <summary>
        /// Worlds the d
        /// </summary>
        /// <param name="d">The </param>
        /// <returns>The object</returns>
        public static object World(this PoolDirector d) => d.Game.Physics;
    }
}
