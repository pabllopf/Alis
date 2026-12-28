// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis: ROPEBOUND - Physics Adventure - sample entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Entry point for ROPEBOUND - PHYSICS ADVENTURE.</summary>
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
                        .Name("ROPEBOUND - Physics Adventure")
                        .Author("Pablo Perdomo Falcón")
                        .Description("ROPEBOUND - Physics Adventure: 2D physics puzzle platformer with dynamic ropes, constraints, pendulums, pulleys, bridges, objects and Physics Lab on ALIS")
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
                        .Name("ROPEBOUND - Physics Adventure")
                        .Add<GameObject>(director => director
                            .Name("RopeBound Director")
                            .Tag("Director")
                            .WithComponent(new RopeDirector())
                        )
                    )
                )
                .Run();
        }
    }
}
