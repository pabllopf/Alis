// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis: POOL LEGENDS - ULTIMATE BILLIARDS SIMULATOR sample entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.PoolLegends
{
    /// <summary>Entry point for POOL LEGENDS - ULTIMATE BILLIARDS SIMULATOR.</summary>
    public static class Program
    {
        /// <summary>Launches the ALIS video game host.</summary>
        public static void Main(string[] args)
        {
            VideoGame
                .Create()
                .Settings(setting => setting
                    .General(general => general
                        .Name("POOL LEGENDS - ULTIMATE BILLIARDS SIMULATOR")
                        .Author("Pablo Perdomo Falcón")
                        .Description("Complete 2D top-down billiards simulator with fixed-step ball physics, spin, cushions and pockets, official 8-ball, 9-ball, 10-ball, straight pool, one pocket and cutthroat rules, four-level AI, trajectory prediction, 14 training exercises, 6 challenges, career, tournaments, statistics, customization, scenario editor, local multiplayer, versioned saves, original procedural assets and synthesized audio on ALIS")
                        .License("GNU General Public License v3.0")
                        .Icon("app.bmp"))
                    .Audio(audio => audio.Volume(60))
                    .Graphic(graphic => graphic.Resolution(1280, 720))
                    .Physic(physic => physic.Debug(false).Gravity(0f, 0f)))
                .World(sceneManager => sceneManager
                    .Add<Scene>(gameScene => gameScene
                        .Name("POOL LEGENDS")
                        .Add<GameObject>(director => director
                            .Name("Pool Director")
                            .Tag("Director")
                            .WithComponent(new PoolDirector()))))
                .Run();
        }
    }
}
