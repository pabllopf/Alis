// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis: Tower Defense - Last Bastion - sample entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.TowerDefense
{
    /// <summary>
    ///     Entry point for TOWER DEFENSE - LAST BASTION, a complete 2D strategy tower defense
    ///     sample on ALIS with A* navigation, five tower archetypes, seven enemy types, waves,
    ///     economy, upgrades and audio.
    /// </summary>
    public static class Program
    {
        /// <summary>Launches the ALIS video game host.</summary>
        /// <param name="args">Command-line arguments.</param>
        public static void Main(string[] args)
        {
            VideoGame
                .Create()
                .Settings(setting => setting
                    .General(general => general
                        .Name("Tower Defense - Last Bastion")
                        .Author("Pablo Perdomo Falcón")
                        .Description("Tower Defense - Last Bastion: 2D strategy defense with A* navigation, 5 towers, 7 enemies and 10 waves")
                        .License("GNU General Public License v3.0")
                        .Icon("UI/app.bmp"))
                    .Audio(audio => audio
                        .Volume(55))
                    .Graphic(graphic => graphic
                        .Resolution(1280, 720))
                    .Physic(physic => physic
                        .Debug(false)
                        .Gravity(0f, 0f))
                )
                .World(sceneManager => sceneManager
                    .Add<Scene>(gameScene => gameScene
                        .Name("Tower Defense - Last Bastion")
                        .Add<GameObject>(director => director
                            .Name("Tower Defense Director")
                            .Tag("Director")
                            .WithComponent(new TowerDirector())
                        )
                    )
                )
                .Run();
        }
    }
}
