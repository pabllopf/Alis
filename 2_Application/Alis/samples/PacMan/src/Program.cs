// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis: PAC-MAN THE MAZE MASTER - ALIS application entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.PacMan
{
    /// <summary>Entry point for PAC-MAN THE MAZE MASTER.</summary>
    public static class Program
    {
        /// <summary>Launches the ALIS video game host.</summary>
        public static void Main(string[] args)
        {
            VideoGame
                .Create()
                .Settings(setting => setting
                    .General(general => general
                        .Name("PAC-MAN - THE MAZE MASTER")
                        .Author("Pablo Perdomo Falcón")
                        .Description("Complete arcade Pac-Man with classic ghost AI, scatter/chase, power pellets, fruit, six modes, statistics, records and original audio on ALIS")
                        .License("GNU General Public License v3.0")
                        .Icon("app.bmp"))
                    .Audio(audio => audio.Volume(60))
                    .Graphic(graphic => graphic.Resolution(1280, 720))
                    .Physic(physic => physic.Debug(false).Gravity(0f, 0f)))
                .World(sceneManager => sceneManager
                    .Add<Scene>(gameScene => gameScene
                        .Name("PAC-MAN")
                        .Add<GameObject>(director => director
                            .Name("PacMan Director")
                            .Tag("Director")
                            .WithComponent(new PacManDirector()))))
                .Run();
        }
    }
}
