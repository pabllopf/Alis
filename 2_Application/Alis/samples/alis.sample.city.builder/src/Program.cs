// --------------------------------------------------------------------------
//  File: Program.cs
//  Alis: METROPOLIS - CITY ARCHITECT - sample entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Entry point for METROPOLIS - CITY ARCHITECT.</summary>
    public static class Program
    {
        /// <summary>Launches the ALIS video game host.</summary>
        public static void Main(string[] args)
        {
            VideoGame
                .Create()
                .Settings(setting => setting
                    .General(general => general
                        .Name("METROPOLIS - City Architect")
                        .Author("Pablo Perdomo Falcón")
                        .Description("METROPOLIS - City Architect: 2D isometric city builder with zoning, roads, utilities, services, population, economy, traffic, pollution, events, statistics, info layers, saves, debug and original ALIS assets")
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
                        .Name("METROPOLIS - City Architect")
                        .Add<GameObject>(director => director
                            .Name("City Builder Director")
                            .Tag("Director")
                            .WithComponent(new CityDirector())
                        )
                    )
                )
                .Run();
        }
    }
}
