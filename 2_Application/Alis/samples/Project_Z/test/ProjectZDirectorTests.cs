using System;
using System.Collections.Generic;
using System.Reflection;
using Alis.Core.Graphic.Ui;
using Xunit;

namespace Alis.Sample.ProjectZ.Tests
{
    /// <summary>
    /// The project director tests class
    /// </summary>
    public sealed class ProjectZDirectorTests
    {
        /// <summary>
        /// The non public
        /// </summary>
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        /// <summary>
        /// Sets the field using the specified director
        /// </summary>
        /// <param name="director">The director</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void SetField(ProjectZDirector director, string name, object value)
        {
            typeof(ProjectZDirector).GetField(name, PrivateInstance).SetValue(director, value);
        }

        /// <summary>
        /// Sets the traits using the specified director
        /// </summary>
        /// <param name="director">The director</param>
        /// <param name="traits">The traits</param>
        private static void SetTraits(ProjectZDirector director, params TraitType[] traits)
        {
            HashSet<TraitType> set = (HashSet<TraitType>)typeof(ProjectZDirector).GetField("_selectedTraits", PrivateInstance).GetValue(director);
            set.Clear();
            for (int i = 0; i < traits.Length; i++) set.Add(traits[i]);
        }

        /// <summary>
        /// Invokes the director
        /// </summary>
        /// <param name="director">The director</param>
        /// <param name="method">The method</param>
        /// <param name="args">The args</param>
        private static void Invoke(ProjectZDirector director, string method, params object[] args)
        {
            typeof(ProjectZDirector).GetMethod(method, PrivateInstance).Invoke(director, args);
        }

        /// <summary>
        /// Draws the director
        /// </summary>
        /// <param name="director">The director</param>
        private static void Draw(ProjectZDirector director)
        {
            UiBatch ui = new UiBatch();
            Invoke(director, "DrawGame", ui, UiViewport.Fit(1280, 720));
            Assert.True(ui.Count > 0, "The director should submit UI commands for the active screen.");
        }

        /// <summary>
        /// Tests that director renders menus creation panels pause and death without exceptions
        /// </summary>
        [Fact]
        public void Director_RendersMenusCreationPanelsPauseAndDeathWithoutExceptions()
        {
            ProjectZDirector director = new ProjectZDirector();
            Invoke(director, "OnGameStart");
            Draw(director); // main menu

            Invoke(director, "OpenNewGame");
            Assert.Equal(ProjectZScreen.NewGame, director.Screen);
            Draw(director); // character creation

            // Exercise creation controls and keyboard typing through the real handler.
            SetField(director, "_editingField", 1);
            Invoke(director, "OnGameKeyPressed", ConsoleKey.A);
            Invoke(director, "OnGameKeyReleased", ConsoleKey.A);
            SetField(director, "_editingField", 0);
            SetField(director, "_professionIndex", 3);
            SetField(director, "_modeIndex", 1);
            SetTraits(director, TraitType.Strong, TraitType.GoodMemory);
            SetField(director, "_useCustomSeed", true);
            SetField(director, "_seedText", "123456789");
            SetField(director, "_lootIndex", 3);
            SetField(director, "_zombieIndex", 1);
            Draw(director);

            Invoke(director, "StartFromCreation");
            Assert.Equal(ProjectZScreen.Game, director.Screen);
            Assert.NotNull(director.Game);
            Assert.Equal("Alexa", director.Game.World.Player.Name);
            Assert.Equal(ProfessionType.Doctor, director.Game.World.Player.Profession);
            Assert.Contains(TraitType.Strong, director.Game.World.Player.Traits);
            Assert.Equal(123456789UL, director.Game.World.Seed);
            Assert.Equal(GameMode.Permadeath, director.Game.World.Rules.Mode);
            Assert.False(director.Game.World.Rules.ManualSaveAllowed);

            Invoke(director, "UpdateGame", 1f / 60f);
            Draw(director); // world + HUD

            foreach (ProjectZPanel panel in new[] { ProjectZPanel.Inventory, ProjectZPanel.Health, ProjectZPanel.Crafting, ProjectZPanel.Cook, ProjectZPanel.Build, ProjectZPanel.Map, ProjectZPanel.Radio, ProjectZPanel.Survivors, ProjectZPanel.Vehicle, ProjectZPanel.Pause })
            {
                SetField(director, "_panel", panel);
                if (panel == ProjectZPanel.Pause) director.Game.Paused = true;
                else director.Game.Paused = false;
                Draw(director);
            }
            SetField(director, "_panel", ProjectZPanel.None);
            director.Game.Paused = false;

            // Loading screens and settings render too.
            Invoke(director, "GoToScreen", ProjectZScreen.LoadGame);
            Draw(director);
            Invoke(director, "GoToScreen", ProjectZScreen.Settings);
            Draw(director);
            Invoke(director, "GoToScreen", ProjectZScreen.Help);
            Draw(director);

            // Death overlay and successor creation flow.
            Invoke(director, "GoToScreen", ProjectZScreen.Game);
            SetField(director, "_cameraSnap", true);
            HealthSystem.DamageSystemic(director.Game.World.Player, 1000f, DeathCause.ZombieAttack);
            director.Game.Paused = false;
            SetField(director, "_panel", ProjectZPanel.None);
            Invoke(director, "UpdateGame", 1f / 60f);
            Assert.True(director.Game.RunEnded);
            Draw(director); // death overlay

            Invoke(director, "OpenSuccessorCreation");
            Assert.Equal(ProjectZScreen.NewGame, director.Screen);
            Draw(director);
            SetTraits(director);
            Invoke(director, "StartFromCreation");
            Assert.Equal(ProjectZScreen.Game, director.Screen);
            Assert.False(director.Game.RunEnded);
            Assert.Equal(2, director.Game.World.CharacterGeneration);
            Invoke(director, "UpdateGame", 1f / 60f);
            Draw(director);
        }
    }
}
