// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis: MINESWEEPER EVOLUTION - ALIS application entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.Minesweeper
{
    /// <summary>Entry point for MINESWEEPER EVOLUTION.</summary>
    public static class Program
    {
        /// <summary>Launches the ALIS video game host.</summary>
        public static void Main(string[] args)
        {
            VideoGame
                .Create()
                .Settings(setting => setting
                    .General(general => general
                        .Name("MINESWEEPER EVOLUTION")
                        .Author("Pablo Perdomo Falcón")
                        .Description("Complete Minesweeper game with six modes, logical solver, no-guess generation, achievements, statistics and six themes on ALIS")
                        .License("GNU General Public License v3.0")
                        .Icon("app.bmp"))
                    .Audio(audio => audio.Volume(60))
                    .Graphic(graphic => graphic.Resolution(1280, 720))
                    .Physic(physic => physic.Debug(false).Gravity(0f, 0f)))
                .World(sceneManager => sceneManager
                    .Add<Scene>(gameScene => gameScene
                        .Name("MINESWEEPER EVOLUTION")
                        .Add<GameObject>(director => director
                            .Name("Minesweeper Director")
                            .Tag("Director")
                            .WithComponent(new MinesweeperDirector()))))
                .Run();
        }
    }
}
