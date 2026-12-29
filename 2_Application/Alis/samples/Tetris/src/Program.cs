// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis: TETRIS BLOCK MASTER - ALIS application entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.Tetris
{
    /// <summary>Entry point for TETRIS BLOCK MASTER.</summary>
    public static class Program
    {
        /// <summary>Launches the ALIS video game host.</summary>
        public static void Main(string[] args)
        {
            VideoGame
                .Create()
                .Settings(setting => setting
                    .General(general => general
                        .Name("TETRIS - BLOCK MASTER")
                        .Author("Pablo Perdomo Falcón")
                        .Description("Complete 2D arcade Tetris with SRS wall kicks, 7-bag, HOLD, ghost piece, lock delay, T-Spins, combos, six modes, challenges, achievements, statistics, records and original audio on ALIS")
                        .License("GNU General Public License v3.0")
                        .Icon("app.bmp"))
                    .Audio(audio => audio.Volume(60))
                    .Graphic(graphic => graphic.Resolution(1280, 720))
                    .Physic(physic => physic.Debug(false).Gravity(0f, 0f)))
                .World(sceneManager => sceneManager
                    .Add<Scene>(gameScene => gameScene
                        .Name("TETRIS BLOCK MASTER")
                        .Add<GameObject>(director => director
                            .Name("Tetris Director")
                            .Tag("Director")
                            .WithComponent(new TetrisDirector()))))
                .Run();
        }
    }
}
