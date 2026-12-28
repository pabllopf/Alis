// --------------------------------------------------------------------------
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

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.SplitCamera
{
    /// <summary>
    ///     Entry point for the playable Split Camera sample.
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
                        .Name("Split Camera - Shared Garden")
                        .Author("Pablo Perdomo Falcón")
                        .Description("Two-player split-screen shared arena with animations, co-op enemies and boss waves")
                        .License("GNU General Public License v3.0")
                        .Icon("icon/app.bmp"))
                    .Audio(audio => audio
                        .Volume(45))
                    .Graphic(graphic => graphic
                        .Resolution(1280, 720))
                    .Physic(physic => physic
                        .Debug(false)
                        .Gravity(0f, 0f))
                )
                .World(sceneManager => sceneManager
                    .Add<Scene>(gameScene => gameScene
                        .Name("Split Camera")
                        .Add<GameObject>(director => director
                            .Name("Split Camera Director")
                            .Tag("Director")
                            .WithComponent(new SplitCameraDirector())
                        )
                    )
                )
                .Run();
        }
    }
}
