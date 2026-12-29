// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis: MECHANIC EMPIRE - Automotive Workshop Simulator entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>Entry point for MECHANIC EMPIRE.</summary>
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
                        .Name("MECHANIC EMPIRE - Automotive Workshop Simulator")
                        .Author("Pablo Perdomo Falcón")
                        .Description("MECHANIC EMPIRE: modular automotive workshop simulator with diagnosis, disassembly, repair, test driving, staff, economy and workshop progression on ALIS")
                        .License("GNU General Public License v3.0")
                        .Icon("app.bmp"))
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
                        .Name("MECHANIC EMPIRE")
                        .Add<GameObject>(director => director
                            .Name("Mechanic Empire Director")
                            .Tag("Director")
                            .WithComponent(new MechanicDirector())
                        )
                    )
                )
                .Run();
        }
    }
}
