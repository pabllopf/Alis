// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis: SPHERICAL - THE PHYSICS PUZZLE ADVENTURE sample entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.Spherical
{
    /// <summary>Entry point for SPHERICAL - THE PHYSICS PUZZLE ADVENTURE.</summary>
    public static class Program
    {
        /// <summary>Launches the ALIS video game host.</summary>
        public static void Main(string[] args)
        {
            VideoGame
                .Create()
                .Settings(setting => setting
                    .General(general => general
                        .Name("SPHERICAL - THE PHYSICS PUZZLE ADVENTURE")
                        .Author("Pablo Perdomo Falcón")
                        .Description("Complete 2D physics puzzle platformer with a custom fixed-step sphere physics engine, real materials, seven special spheres, interactive mechanisms, hazards, 50 hand-authored levels across five worlds, challenges, sandbox, level editor, progression, original procedural assets and synthesized audio on ALIS")
                        .License("GNU General Public License v3.0")
                        .Icon("app.bmp"))
                    .Audio(audio => audio.Volume(60))
                    .Graphic(graphic => graphic.Resolution(1280, 720))
                    .Physic(physic => physic.Debug(false).Gravity(0f, 0f)))
                .World(sceneManager => sceneManager
                    .Add<Scene>(gameScene => gameScene
                        .Name("SPHERICAL")
                        .Add<GameObject>(director => director
                            .Name("Spherical Director")
                            .Tag("Director")
                            .WithComponent(new SphericalDirector()))))
                .Run();
        }
    }
}
