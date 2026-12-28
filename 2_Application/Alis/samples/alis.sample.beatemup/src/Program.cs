// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis: NEON RAMPAGE - 2D side-scrolling beat 'em up sample
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>
    ///     Entry point for NEON RAMPAGE, a complete 2D side-scrolling beat 'em up demo
    ///     built on the ALIS immediate-mode UI renderer, particle system and audio engine.
    /// </summary>
    public static class Program
    {
        /// <summary>
        ///     Main entry point of the sample.
        /// </summary>
        /// <param name="args">Command-line arguments.</param>
        public static void Main(string[] args)
        {
            VideoGame
                .Create()
                .Settings(setting => setting
                    .General(general => general
                        .Name("NEON RAMPAGE")
                        .Author("Pablo Perdomo Falcón")
                        .Description("NEON RAMPAGE - The Streets Have No Mercy. Arcade beat 'em up with five zones, combos and a boss.")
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
                        .Name("NEON RAMPAGE")
                        .Add<GameObject>(director => director
                            .Name("Beat Em Up Director")
                            .Tag("Director")
                            .WithComponent(new BeatDirector())
                        )
                    )
                )
                .Run();
        }
    }
}
