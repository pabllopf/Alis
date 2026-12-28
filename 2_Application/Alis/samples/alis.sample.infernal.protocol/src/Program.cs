// --------------------------------------------------------------------------
//  File: Program.cs
//  Alis: INFERNAL PROTOCOL - sample entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>Entry point for INFERNAL PROTOCOL.</summary>
    public static class Program
    {
        /// <summary>Launches the ALIS video game host.</summary>
        public static void Main(string[] args)
        {
            VideoGame
                .Create()
                .Settings(setting => setting
                    .General(general => general
                        .Name("INFERNAL PROTOCOL")
                        .Author("Pablo Perdomo Falcón")
                        .Description("INFERNAL PROTOCOL: 2.5D billboard first-person shooter with raycasting, multi-directional enemy sprites, arsenal, glory kills, chainsaw, flamethrower, bosses and campaign")
                        .License("GNU General Public License v3.0")
                        .Icon("UI/app.bmp"))
                    .Audio(audio => audio
                        .Volume(65))
                    .Graphic(graphic => graphic
                        .Resolution(1280, 720))
                    .Physic(physic => physic
                        .Debug(false)
                        .Gravity(0f, 0f))
                )
                .World(sceneManager => sceneManager
                    .Add<Scene>(gameScene => gameScene
                        .Name("INFERNAL PROTOCOL")
                        .Add<GameObject>(director => director
                            .Name("Infernal Protocol Director")
                            .Tag("Director")
                            .WithComponent(new InfernalDirector())
                        )
                    )
                )
                .Run();
        }
    }
}
