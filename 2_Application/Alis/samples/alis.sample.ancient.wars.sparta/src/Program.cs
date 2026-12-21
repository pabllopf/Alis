//  --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:Program.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;
using Alis.Sample.Ancient.Wars.Sparta.Game;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;

namespace Alis.Sample.Ancient.Wars.Sparta
{
    /// <summary>
    ///     Entry point of the real-time strategy game "Ancient Wars: Sparta".
    ///     The program only composes the engine settings and a bootstrap scene holding the
    ///     <see cref="RtsGame" /> director; everything else (map, units, HUD, camera) is created
    ///     at runtime from the data-driven simulation.
    /// </summary>
    public static class Program
    {
        /// <summary>
        ///     Main the args
        /// </summary>
        /// <param name="args">The args</param>
        public static void Main(string[] args)
        {
            VideoGame
                .Create()
                .Settings(setting => setting
                    .General(general => general
#if DEBUG
                        .Name(GameBuild.GameTitle + " [DEBUG]")
#else
                        .Name(GameBuild.GameTitle)
#endif
                        .Author("Pablo Perdomo Falcón")
                        .Description(GameBuild.GameTitle + " - real-time strategy in the ancient Aegean")
                        .Debug(false)
                        .License("GNU General Public License v3.0")
                        .Icon("app.ico")
                        .Build()
                    )
                    .Audio(audio => audio
                        .Volume(100)
                        .Build()
                    )
                    .Graphic(graphic => graphic
                        .Resolution(1280, 720)
                        .BackgroundColor(new Color(10, 14, 20, 255))
                        .Build()
                    )
                    .Physic(physic => physic
                        .Gravity(0f, 0f)
                        .Debug(false)
                        .Build()
                    )
                    .Build()
                )
                .World(sceneManager => sceneManager
                    .Add<Scene>(gameScene => gameScene
                        .Name("Battle")
                        .Add<GameObject>(director => director
                            .Name("RtsGame")
                            .Tag("Director")
                            .WithComponent(new RtsGame())
                            .Build()
                        )
                        .Build()
                    )
                    .Build()
                )
                .Run();
        }
    }
}
