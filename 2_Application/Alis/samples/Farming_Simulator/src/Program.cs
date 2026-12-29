// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis: FARMING SIMULATOR - ULTIMATE FARMING EMPIRE sample entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>Entry point for FARMING SIMULATOR - ULTIMATE FARMING EMPIRE.</summary>
    public static class Program
    {
        /// <summary>Launches the ALIS video game host.</summary>
        public static void Main(string[] args)
        {
            VideoGame
                .Create()
                .Settings(setting => setting
                    .General(general => general
                        .Name("FARMING SIMULATOR - ULTIMATE FARMING EMPIRE")
                        .Author("Pablo Perdomo Falcón")
                        .Description("Complete 2D top-down farming, management and lifecycle game with fifteen crops, six livestock species, drivable machinery, real field operations, nine production chains, dynamic markets, supply contracts, workers, buildings, missions, seasons, six game modes, full management UI, three save slots, original procedural assets and synthesized audio on ALIS")
                        .License("GNU General Public License v3.0")
                        .Icon("app.bmp"))
                    .Audio(audio => audio.Volume(55))
                    .Graphic(graphic => graphic.Resolution(1280, 720))
                    .Physic(physic => physic.Debug(false).Gravity(0f, 0f)))
                .World(sceneManager => sceneManager
                    .Add<Scene>(gameScene => gameScene
                        .Name("FARMING SIMULATOR")
                        .Add<GameObject>(director => director
                            .Name("Farm Director")
                            .Tag("Director")
                            .WithComponent(new FarmDirector()))))
                .Run();
        }
    }
}
