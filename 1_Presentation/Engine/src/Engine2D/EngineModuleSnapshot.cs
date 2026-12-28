using System.Text;
using Alis.Core.Graphic.Backends;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Snapshot of the live Alis module instances backing a <see cref="SceneRuntime" />:
    ///     Alis.Core.Physic, Alis.Core.Ecs, Alis.Core.Audio and Alis.Core.Graphic.
    /// </summary>
    public sealed class EngineModuleSnapshot
    {
        /// <summary>Gets a snapshot representing no active runtime.</summary>
        public static EngineModuleSnapshot Empty { get; } = new EngineModuleSnapshot
        {
            Available = false,
            PhysicsModule = "unavailable",
            EcsModule = "unavailable",
            AudioModule = "unavailable",
            GraphicsModule = "unavailable"
        };

        /// <summary>Gets whether a live runtime was captured.</summary>
        public bool Available { get; internal set; }

        /// <summary>Gets a short description of the Alis.Core.Physic instance.</summary>
        public string PhysicsModule { get; internal set; } = "Alis.Core.Physic.WorldPhysic";

        /// <summary>Gets a short description of the Alis.Core.Ecs instance.</summary>
        public string EcsModule { get; internal set; } = "Alis.Core.Ecs.Scene";

        /// <summary>Gets a short description of the Alis.Core.Audio instance.</summary>
        public string AudioModule { get; internal set; } = "Alis.Core.Audio.AudioEngine";

        /// <summary>Gets a short description of the active Alis.Core.Graphic backend or fallback.</summary>
        public string GraphicsModule { get; internal set; } = "Alis.Core.Graphic";

        /// <summary>Gets the active graphics backend id, or "software"/"none".</summary>
        public string GraphicsBackendId { get; internal set; } = "software";

        /// <summary>Gets the active device API name when a device is available.</summary>
        public string GraphicsApi { get; internal set; } = string.Empty;

        /// <summary>Gets whether the OpenGL framebuffer renderer is available.</summary>
        public bool GraphicsFramebufferAvailable { get; internal set; }

        /// <summary>Gets the number of physics bodies in the Alis.Core.Physic world.</summary>
        public int PhysicsBodies { get; internal set; }

        /// <summary>Gets the number of scene fixtures tracked by the physics wrapper.</summary>
        public int PhysicsFixtures { get; internal set; }

        /// <summary>Gets the number of runtime joints.</summary>
        public int PhysicsJoints { get; internal set; }

        /// <summary>Gets the number of contacts reported by Alis.Core.Physic.</summary>
        public int PhysicsContacts { get; internal set; }

        /// <summary>Gets the number of entities in the Alis.Core.Ecs scene.</summary>
        public int EcsEntities { get; internal set; }

        /// <summary>Gets the number of renderable-tagged entities reported by ECS queries.</summary>
        public int EcsRenderables { get; internal set; }

        /// <summary>Gets the number of audio clips registered in the Alis.Core.Audio library.</summary>
        public int AudioClips { get; internal set; }

        /// <summary>Gets the number of active voices reported by Alis.Core.Audio.</summary>
        public int AudioActiveVoices { get; internal set; }

        /// <summary>Gets the number of active looping audio handles.</summary>
        public int AudioLoops { get; internal set; }

        /// <summary>Gets the number of live VFX effects driven by Alis.Core.Graphic particles.</summary>
        public int VfxEffects { get; internal set; }

        /// <summary>Gets the number of live VFX particles.</summary>
        public int VfxParticles { get; internal set; }

        /// <summary>Gets whether every core Alis module instance is present.</summary>
        public bool AllCoreModulesPresent =>
            Available &&
            !string.IsNullOrEmpty(PhysicsModule) && PhysicsModule != "unavailable" &&
            !string.IsNullOrEmpty(EcsModule) && EcsModule != "unavailable" &&
            !string.IsNullOrEmpty(AudioModule) && AudioModule != "unavailable" &&
            !string.IsNullOrEmpty(GraphicsModule) && GraphicsModule != "unavailable";

        /// <summary>Builds a compact diagnostic summary of all module counts.</summary>
        /// <returns>Single-line summary suitable for logs and the console.</returns>
        public string Describe()
        {
            if (!Available)
            {
                return "physics=unavailable ecs=unavailable audio=unavailable graphics=unavailable";
            }

            StringBuilder builder = new StringBuilder();
            builder.Append("physics[").Append(PhysicsModule)
                .Append(" bodies=").Append(PhysicsBodies)
                .Append(" fixtures=").Append(PhysicsFixtures)
                .Append(" joints=").Append(PhysicsJoints)
                .Append(" contacts=").Append(PhysicsContacts).Append("] ");
            builder.Append("ecs[").Append(EcsModule)
                .Append(" entities=").Append(EcsEntities)
                .Append(" renderables=").Append(EcsRenderables).Append("] ");
            builder.Append("audio[").Append(AudioModule)
                .Append(" clips=").Append(AudioClips)
                .Append(" voices=").Append(AudioActiveVoices)
                .Append(" loops=").Append(AudioLoops).Append("] ");
            builder.Append("graphics[").Append(GraphicsModule)
                .Append(" backend=").Append(GraphicsBackendId);
            if (!string.IsNullOrEmpty(GraphicsApi))
            {
                builder.Append(" api=").Append(GraphicsApi);
            }

            builder.Append(" fbo=").Append(GraphicsFramebufferAvailable ? "on" : "off").Append("] ");
            builder.Append("vfx[effects=").Append(VfxEffects)
                .Append(" particles=").Append(VfxParticles).Append(']');
            return builder.ToString();
        }
    }

    /// <summary>
    ///     Captures and validates the Alis module instances used by the 2D engine runtime.
    /// </summary>
    public static class EngineModuleStatus
    {
        /// <summary>
        ///     Captures a snapshot of the live physics, ECS, audio and graphics modules for a runtime.
        /// </summary>
        /// <param name="runtime">Runtime to inspect; null returns <see cref="EngineModuleSnapshot.Empty" />.</param>
        /// <returns>Module snapshot with live counts.</returns>
        public static EngineModuleSnapshot Capture(SceneRuntime runtime)
        {
            if (runtime == null)
            {
                return EngineModuleSnapshot.Empty;
            }

            EngineModuleSnapshot snapshot = new EngineModuleSnapshot
            {
                Available = true,
                PhysicsModule = runtime.Physics != null && runtime.Physics.World != null
                    ? "Alis.Core.Physic.WorldPhysic"
                    : "unavailable",
                PhysicsBodies = runtime.Physics != null ? runtime.Physics.BodyCount : 0,
                PhysicsFixtures = runtime.Physics != null ? runtime.Physics.FixtureCount : 0,
                PhysicsJoints = runtime.Physics != null ? runtime.Physics.JointCount : 0,
                PhysicsContacts = runtime.Physics != null ? runtime.Physics.ContactCount : 0,
                EcsModule = runtime.Ecs != null && runtime.Ecs.EcsScene != null
                    ? "Alis.Core.Ecs.Scene"
                    : "unavailable",
                EcsEntities = runtime.Ecs != null ? runtime.Ecs.EntityCount : 0,
                EcsRenderables = runtime.Ecs != null ? runtime.Ecs.RenderableEntityCount : 0,
                AudioModule = runtime.Audio != null && runtime.Audio.Engine != null
                    ? "Alis.Core.Audio.AudioEngine"
                    : "unavailable",
                AudioClips = runtime.Audio != null ? runtime.Audio.ClipCount : 0,
                AudioActiveVoices = runtime.Audio != null ? runtime.Audio.ActiveVoices : 0,
                AudioLoops = runtime.Audio != null ? runtime.Audio.ActiveLoopCount : 0,
                VfxEffects = runtime.Vfx != null ? runtime.Vfx.ActiveEffectCount : 0,
                VfxParticles = runtime.Vfx != null ? runtime.Vfx.ActiveParticleCount : 0
            };

            IGraphicsBackend backend = GraphicsRuntime.Backend;
            IGraphicsDevice device = GraphicsRuntime.Device;
            if (backend != null)
            {
                snapshot.GraphicsModule = "Alis.Core.Graphic." + backend.Id;
                snapshot.GraphicsBackendId = backend.Id;
            }
            else if (device != null)
            {
                snapshot.GraphicsModule = "Alis.Core.Graphic";
                snapshot.GraphicsBackendId = string.IsNullOrEmpty(device.ApiName) ? "device" : device.ApiName;
            }
            else
            {
                snapshot.GraphicsModule = "Alis.Core.Graphic.software";
                snapshot.GraphicsBackendId = "software";
            }

            snapshot.GraphicsApi = device != null ? device.ApiName ?? string.Empty : string.Empty;
            snapshot.GraphicsFramebufferAvailable = SceneGlRenderer.IsAvailable;
            return snapshot;
        }

        /// <summary>Builds the diagnostic summary for a runtime or the unavailable fallback.</summary>
        /// <param name="runtime">Runtime to describe.</param>
        /// <returns>Single-line module summary.</returns>
        public static string Describe(SceneRuntime runtime) => Capture(runtime).Describe();

        /// <summary>
        ///     Verifies that every core Alis module instance is present on the runtime.
        /// </summary>
        /// <param name="runtime">Runtime to verify.</param>
        /// <param name="missing">Comma-separated missing module names, or empty when all are present.</param>
        /// <returns>True when physics, ECS, audio and graphics bindings are available.</returns>
        public static bool VerifyModulesPresent(SceneRuntime runtime, out string missing)
        {
            StringBuilder builder = new StringBuilder();
            if (runtime == null)
            {
                missing = "runtime";
                return false;
            }

            if (runtime.Physics == null || runtime.Physics.World == null)
            {
                builder.Append("physics");
            }

            if (runtime.Ecs == null || runtime.Ecs.EcsScene == null)
            {
                AppendMissing(builder, "ecs");
            }

            if (runtime.Audio == null || runtime.Audio.Engine == null)
            {
                AppendMissing(builder, "audio");
            }

            if (runtime.Vfx == null)
            {
                AppendMissing(builder, "vfx");
            }

            missing = builder.ToString();
            return missing.Length == 0;
        }

        /// <summary>
        /// Appends the missing using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="name">The name</param>
        private static void AppendMissing(StringBuilder builder, string name)
        {
            if (builder.Length > 0)
            {
                builder.Append(',');
            }

            builder.Append(name);
        }
    }
}
