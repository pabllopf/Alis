using System;
using System.IO;
using System.Reflection;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.FarmingSimulator.Tests
{
    /// <summary>
    /// The farm director tests class
    /// </summary>
    public sealed class FarmDirectorTests
    {
        /// <summary>
        /// The non public
        /// </summary>
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        /// <summary>
        /// The farm screen
        /// </summary>
        private static readonly FarmScreen[] AllScreens = (FarmScreen[])Enum.GetValues(typeof(FarmScreen));

        /// <summary>
        /// Sets the field using the specified d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void SetField(FarmDirector d, string name, object value) => typeof(FarmDirector).GetField(name, PrivateInstance).SetValue(d, value);
        /// <summary>
        /// Gets the field using the specified d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="name">The name</param>
        /// <returns>The object</returns>
        private static object GetField(FarmDirector d, string name) => typeof(FarmDirector).GetField(name, PrivateInstance).GetValue(d);
        /// <summary>
        /// Invokes the d
        /// </summary>
        /// <param name="d">The </param>
        /// <param name="method">The method</param>
        /// <param name="args">The args</param>
        /// <returns>The object</returns>
        private static object Invoke(FarmDirector d, string method, params object[] args) => typeof(FarmDirector).GetMethod(method, PrivateInstance).Invoke(d, args);

        /// <summary>
        /// Draws the d
        /// </summary>
        /// <param name="d">The </param>
        private static void Draw(FarmDirector d)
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
        private static void Frame(FarmDirector d, float dt = 1f / 60f) => Invoke(d, "UpdateGame", dt);

        /// <summary>
        /// Tests that director renders every menu screen view and overlay without exceptions
        /// </summary>
        [Fact]
        public void Director_RendersEveryMenuScreenViewAndOverlayWithoutExceptions()
        {
            string dir = Path.Combine(Path.GetTempPath(), "farming_director_" + Guid.NewGuid().ToString("N"));
            try
            {
                FarmConfiguration cfg = new FarmConfiguration(dir);
                FarmDirector d = new FarmDirector(cfg);

                // Menu screens without a world.
                foreach (FarmScreen s in new[] { FarmScreen.MainMenu, FarmScreen.NewGame, FarmScreen.LoadGame, FarmScreen.Settings, FarmScreen.Credits })
                {
                    SetField(d, "_screen", s); Draw(d);
                }
                // Switch New Game modes and challenge selection, including challenge panel.
                SetField(d, "_selectedMode", FarmMode.Challenge);
                SetField(d, "_challengeIndex", 3);
                SetField(d, "_screen", FarmScreen.NewGame); Draw(d);
                SetField(d, "_newGameNameEditing", true); Frame(d); Draw(d);
                Invoke(d, "OnGameKeyPressed", ConsoleKey.A); Invoke(d, "OnGameKeyReleased", ConsoleKey.A);
                Invoke(d, "OnGameKeyPressed", ConsoleKey.Backspace); Invoke(d, "OnGameKeyReleased", ConsoleKey.Backspace);

                // Start a real career farm through the private action used by the UI.
                SetField(d, "_selectedMode", FarmMode.Career);
                Invoke(d, "StartNewGame");
                Assert.Equal(FarmScreen.Game, d.Screen);
                Assert.NotNull(d.World);
                Frame(d); Draw(d);

                // Every gameplay and management screen with a live world.
                foreach (FarmScreen s in AllScreens)
                {
                    SetField(d, "_screen", s); Draw(d);
                }

                // View modes and contextual panels.
                FarmWorld w = d.World;
                FarmViewMode[] views = { FarmViewMode.FarmView, FarmViewMode.FieldView, FarmViewMode.VehicleView, FarmViewMode.AnimalView, FarmViewMode.ManagementView };
                SetField(d, "_screen", FarmScreen.Game);
                foreach (FarmViewMode v in views) { Invoke(d, "ApplyViewMode", v); Assert.Equal(v, w.ViewMode); Frame(d); Draw(d); }

                // Pause overlay and result overlay.
                d.Game.Pause(); Draw(d);
                Frame(d); Draw(d);
                d.Game.Resume();
                w.Mode = FarmMode.Challenge; w.Options.ChallengeId = "profit_year"; w.ChallengeWon = true; d.Game.Pause(); Draw(d);
                d.Game.Resume(); w.Mode = FarmMode.Career;

                // Selection and quick actions through real private handlers.
                FarmWorld world = d.World;
                Parcel p = world.Parcels[0];
                SetField(d, "_cameraX", 0f); SetField(d, "_cameraY", 0f); SetField(d, "_cameraZoom", 30f);
                Invoke(d, "DoQuickLand", ToolOperation.Plow);
                Invoke(d, "DoQuickLand", ToolOperation.Cultivate);
                Invoke(d, "DoQuickSeed");
                Assert.True(p.Stage >= CropStage.Seeded);
                Invoke(d, "DoQuickFertilize");
                Invoke(d, "DoQuickSpray");
                Invoke(d, "DoQuickIrrigate");
                Draw(d);

                // Keyboard and pointer handlers across screens.
                foreach (ConsoleKey k in new[] { ConsoleKey.Tab, ConsoleKey.M, ConsoleKey.B, ConsoleKey.Escape, ConsoleKey.Escape, ConsoleKey.F5, ConsoleKey.F9, ConsoleKey.F11, ConsoleKey.M })
                {
                    Invoke(d, "OnGameKeyPressed", k); Invoke(d, "OnGameKeyReleased", k);
                }
                SetField(d, "_screen", FarmScreen.Game);
                Invoke(d, "OnGameKeyPressed", ConsoleKey.E); Invoke(d, "OnGameKeyReleased", ConsoleKey.E);
                Invoke(d, "OnGameKeyPressed", ConsoleKey.G); Invoke(d, "OnGameKeyReleased", ConsoleKey.G);
                Invoke(d, "OnGameKeyPressed", ConsoleKey.R); Invoke(d, "OnGameKeyReleased", ConsoleKey.R);
                Invoke(d, "OnGameKeyPressed", ConsoleKey.Q); Invoke(d, "OnGameKeyReleased", ConsoleKey.Q);
                Invoke(d, "OnGameKeyPressed", ConsoleKey.H); Invoke(d, "OnGameKeyReleased", ConsoleKey.H);
                Invoke(d, "OnGameKeyPressed", ConsoleKey.Escape); Invoke(d, "OnGameKeyReleased", ConsoleKey.Escape);
                Frame(d); Draw(d);

                // Save/load slots via manager and loading through director.
                SetField(d, "_screen", FarmScreen.LoadGame); Draw(d);
                Assert.True((bool)Invoke(d, "SaveSlot", 1));
                Assert.True(FarmSaveSystem.ListSlots(dir)[0].Exists);
                Invoke(d, "ExitToMenu");
                Assert.Equal(FarmScreen.MainMenu, d.Screen);
                Assert.True((bool)Invoke(d, "LoadSlot", 1));
                Assert.Equal(FarmScreen.Game, d.Screen);
                Frame(d); Draw(d);

                // Building placement flow.
                SetField(d, "_buildCursorX", 34f); SetField(d, "_buildCursorY", 27f);
                d.Game.World.Money = 200000;
                SetField(d, "_screen", FarmScreen.BuildMode); Draw(d);
                int before = d.World.Buildings.Count;
                Invoke(d, "TryBuildSelected");
                Assert.True(d.World.Buildings.Count >= before);
                Draw(d);
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }
    }
}
