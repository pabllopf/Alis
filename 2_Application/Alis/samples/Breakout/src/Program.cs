// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis: BREAKOUT ULTIMATE ARCADE EDITION - entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.Breakout
{
    /// <summary>Entry point for BREAKOUT Ultimate Arcade Edition.</summary>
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
                        .Name("BREAKOUT - Ultimate Arcade Edition")
                        .Author("Pablo Perdomo Falcón")
                        .Description("BREAKOUT: ultimate arcade brick-breaker with 30 levels, 6 modes, power-ups, obstacles, combos and records on ALIS")
                        .License("GNU General Public License v3.0")
                        .Icon("app.bmp"))
                    .Audio(audio => audio.Volume(60))
                    .Graphic(graphic => graphic.Resolution(1280, 720))
                    .Physic(physic => physic.Debug(false).Gravity(0f, 0f)))
                .World(sceneManager => sceneManager
                    .Add<Scene>(gameScene => gameScene
                        .Name("BREAKOUT")
                        .Add<GameObject>(director => director
                            .Name("Breakout Director")
                            .Tag("Director")
                            .WithComponent(new BreakoutDirector()))))
                .Run();
        }
    }
}
