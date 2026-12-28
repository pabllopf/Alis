// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis: WILDERNESS - The Last Survivor - sample entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.Survival
{
    /// <summary>Entry point for WILDERNESS - THE LAST SURVIVOR.</summary>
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
                        .Name("WILDERNESS - The Last Survivor")
                        .Author("Pablo Perdomo Falcón")
                        .Description("WILDERNESS - The Last Survivor: 2D survival sandbox with procedural island, building, crafting, wildlife, night creatures and saves")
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
                        .Name("WILDERNESS - The Last Survivor")
                        .Add<GameObject>(director => director
                            .Name("Wilderness Director")
                            .Tag("Director")
                            .WithComponent(new SurvivalDirector())
                        )
                    )
                )
                .Run();
        }
    }
}
