// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis: CIRCUIT MASTER - Advanced Electronics & Automation Simulator entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>Entry point for CIRCUIT MASTER.</summary>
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
                        .Name("CIRCUIT MASTER - Advanced Electronics & Automation Simulator")
                        .Author("Pablo Perdomo Falcón")
                        .Description("CIRCUIT MASTER: reusable digital circuit simulator, schematic editor, instruments, automation, challenges and subcircuits on ALIS")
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
                        .Name("CIRCUIT MASTER")
                        .Add<GameObject>(director => director
                            .Name("Circuit Master Director")
                            .Tag("Director")
                            .WithComponent(new CircuitDirector())
                        )
                    )
                )
                .Run();
        }
    }
}
