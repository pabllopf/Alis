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

namespace Alis.Sample.Asteroid
{
    /// <summary>
    ///     Entry point for the playable Asteroids sample.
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
                        .Name("Asteroids")
                        .Author("Pablo Perdomo Falcón")
                        .Description("Classic Asteroids arcade sample with waves, menus and audio")
                        .License("GNU General Public License v3.0")
                        .Icon("app.ico"))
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
                        .Name("Asteroids")
                        .Add<GameObject>(director => director
                            .Name("Asteroid Director")
                            .Tag("Director")
                            .WithComponent(new AsteroidDirector())
                        )
                    )
                )
                .Run();
        }
    }
}
