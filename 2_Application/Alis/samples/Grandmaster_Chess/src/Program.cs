// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis: GRANDMASTER CHESS - ALIS application entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>Entry point for GRANDMASTER CHESS.</summary>
    public static class Program
    {
        /// <summary>Launches the ALIS video game host.</summary>
        public static void Main(string[] args)
        {
            VideoGame
                .Create()
                .Settings(setting => setting
                    .General(general => general
                        .Name("GRANDMASTER CHESS")
                        .Author("Pablo Perdomo Falcón")
                        .Description("Complete 2D chess game with official rules, AI, clocks, puzzles, openings, analysis and persistence on ALIS")
                        .License("GNU General Public License v3.0")
                        .Icon("app.bmp"))
                    .Audio(audio => audio.Volume(60))
                    .Graphic(graphic => graphic.Resolution(1280, 720))
                    .Physic(physic => physic.Debug(false).Gravity(0f, 0f)))
                .World(sceneManager => sceneManager
                    .Add<Scene>(gameScene => gameScene
                        .Name("GRANDMASTER CHESS")
                        .Add<GameObject>(director => director
                            .Name("Grandmaster Chess Director")
                            .Tag("Director")
                            .WithComponent(new GrandmasterDirector()))))
                .Run();
        }
    }
}
