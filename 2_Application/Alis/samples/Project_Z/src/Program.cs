// --------------------------------------------------------------------------
//  File:Program.cs
//  Alis: PROJECT Z - OPEN WORLD ZOMBIE SURVIVAL SIMULATOR entry point
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using Alis.Core.Ecs;
using Alis.Core.Ecs.Systems;

namespace Alis.Sample.ProjectZ
{
    /// <summary>Entry point for PROJECT Z.</summary>
    public static class Program
    {
        /// <summary>Launches the ALIS video game host.</summary>
        public static void Main(string[] args)
        {
            VideoGame
                .Create()
                .Settings(setting => setting
                    .General(general => general
                        .Name("PROJECT Z - OPEN WORLD ZOMBIE SURVIVAL SIMULATOR")
                        .Author("Pablo Perdomo Falcón")
                        .Description("Systemic top-down open-world zombie survival simulator with fifteen districts, enterable buildings, survival needs and infection, sensory zombie AI with memory and hordes, crafting, barricades, agriculture, vehicles, autonomous survivors, events, radio, weather, persistent saves and original procedural assets on ALIS")
                        .License("GNU General Public License v3.0")
                        .Icon("app.bmp"))
                    .Audio(audio => audio.Volume(60))
                    .Graphic(graphic => graphic.Resolution(1280, 720))
                    .Physic(physic => physic.Debug(false).Gravity(0f, 0f)))
                .World(sceneManager => sceneManager
                    .Add<Scene>(gameScene => gameScene
                        .Name("PROJECT Z")
                        .Add<GameObject>(director => director
                            .Name("Project Z Director")
                            .Tag("Director")
                            .WithComponent(new ProjectZDirector()))))
                .Run();
        }
    }
}
