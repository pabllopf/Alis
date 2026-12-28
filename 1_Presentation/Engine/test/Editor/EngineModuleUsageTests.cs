using System;
using System.IO;
using System.Reflection;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Windows;
using Xunit;

namespace Alis.App.Engine.Test.Editor
{
    /// <summary>Verifies the Engine app exposes live Alis physics, ECS, audio and graphics modules.</summary>
    public class EngineModuleUsageTests
    {
        /// <summary>
        /// Tests that editor play should expose live alis module snapshot
        /// </summary>
        [Fact]
        public void EditorPlay_ShouldExposeLiveAlisModuleSnapshot()
        {
            EditorState editor = new EditorState();
            Assert.False(editor.RuntimeModules.Available);

            editor.Play();
            Assert.True(editor.IsPlaying);
            EngineModuleSnapshot modules = editor.RuntimeModules;
            Assert.True(modules.Available);
            Assert.True(modules.AllCoreModulesPresent);
            Assert.Equal("Alis.Core.Physic.WorldPhysic", modules.PhysicsModule);
            Assert.Equal("Alis.Core.Ecs.Scene", modules.EcsModule);
            Assert.Equal("Alis.Core.Audio.AudioEngine", modules.AudioModule);
            Assert.StartsWith("Alis.Core.Graphic", modules.GraphicsModule);
            Assert.Equal(editor.Runtime.Physics.BodyCount, modules.PhysicsBodies);
            Assert.Equal(editor.Runtime.Ecs.EntityCount, modules.EcsEntities);
            Assert.Equal(editor.Runtime.Audio.ClipCount, modules.AudioClips);

            string summary = editor.RuntimeModuleSummary;
            Assert.Contains("Alis.Core.Physic.WorldPhysic", summary);
            Assert.Contains("Alis.Core.Ecs.Scene", summary);
            Assert.Contains("Alis.Core.Audio.AudioEngine", summary);
            Assert.Contains("Alis.Core.Graphic", summary);

            editor.Step();
            Assert.True(editor.RuntimeModules.Available);
            editor.Stop();
            Assert.False(editor.RuntimeModules.Available);
        }

        /// <summary>
        /// Consoles the modules command should report active runtime modules
        /// </summary>
        [NativeImGuiFact]
        public void ConsoleModulesCommand_ShouldReportActiveRuntimeModules()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            TextWriter originalOut = Console.Out;
            ConsoleWindow window = new ConsoleWindow(spaceWork);
            try
            {
                window.ExecuteCommand("modules");
                window.ExecuteCommand("play");
                window.ExecuteCommand("modules");
                FieldInfo writerField = typeof(ConsoleWindow).GetField("stringWriter",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                StringWriter writer = (StringWriter)writerField?.GetValue(window);
                string output = writer != null ? writer.ToString() : string.Empty;
                Assert.Contains("Alis.Core.Physic.WorldPhysic", output);
                Assert.Contains("Alis.Core.Ecs.Scene", output);
                Assert.Contains("Alis.Core.Audio.AudioEngine", output);
                Assert.Contains("Alis.Core.Graphic", output);
            }
            finally
            {
                window.Dispose();
                Console.SetOut(originalOut);
            }
        }
    }
}
