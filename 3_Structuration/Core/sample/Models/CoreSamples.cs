using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Fluent.Components;
using Alis.Core.Aspect.Fluent.Words;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Kernel.Events;
using Alis.Core.Ecs.Systems;

namespace Alis.Core.Sample.Models
{
    /// <summary>
    ///     Plain ECS component used to validate queries and mutations.
    /// </summary>
    internal struct SamplePosition
    {
        /// <summary>Gets or sets the X coordinate.</summary>
        public float X { get; set; }

        /// <summary>Gets or sets the Y coordinate.</summary>
        public float Y { get; set; }
    }

    /// <summary>
    ///     Fluent update component that moves a <see cref="SamplePosition" /> by a delta.
    /// </summary>
    internal struct SampleMover : IOnUpdate<SamplePosition>
    {
        /// <summary>Gets or sets the X delta applied on each update.</summary>
        public float Dx { get; set; }

        /// <summary>Gets or sets the Y delta applied on each update.</summary>
        public float Dy { get; set; }

        /// <summary>
        ///     Applies the delta to the referenced position component.
        /// </summary>
        public void Update(IGameObject self, ref SamplePosition arg)
        {
            arg.X += Dx;
            arg.Y += Dy;
        }
    }

    /// <summary>
    ///     Component exercising the init, update and destroy lifecycle callbacks.
    /// </summary>
    internal struct SampleLifecycle : IOnInit, IOnUpdate, IOnDestroy
    {
        /// <summary>Counts init callbacks across all instances.</summary>
        public static int InitCount;

        /// <summary>Counts destroy callbacks across all instances.</summary>
        public static int DestroyCount;

        /// <summary>Gets or sets how many update callbacks were invoked.</summary>
        public int Updates { get; set; }

        /// <summary>Gets or sets whether the init callback ran.</summary>
        public bool Initialized { get; set; }

        /// <summary>Gets or sets whether the owning entity was visible during init.</summary>
        public bool SawSelf { get; set; }

        /// <summary>Resets the static counters used by validation checks.</summary>
        public static void ResetCounters()
        {
            InitCount = 0;
            DestroyCount = 0;
        }

        /// <inheritdoc />
        public void OnInit(IGameObject self)
        {
            Initialized = true;
            SawSelf = self != null && self.Has<SamplePosition>();
            InitCount++;
        }

        /// <inheritdoc />
        public void OnUpdate(IGameObject self)
        {
            Updates++;
        }

        /// <inheritdoc />
        public void OnDestroy()
        {
            DestroyCount++;
        }
    }

    /// <summary>
    ///     Query inline action used to validate <c>Inline</c> execution.
    /// </summary>
    internal struct SampleIncrementAction : Alis.Core.Ecs.Systems.IAction<int>
    {
        /// <summary>Gets or sets the increment applied to each value.</summary>
        public int Delta { get; set; }

        /// <inheritdoc />
        public void Run(ref int value)
        {
            value += Delta;
        }
    }

    /// <summary>
    ///     Generic component action used to validate runtime component enumeration and generic events.
    /// </summary>
    internal sealed class SampleComponentObserver : IGenericAction
    {
        /// <summary>Gets the number of visited components.</summary>
        public int Count { get; private set; }

        /// <summary>Gets the sum of visited integer components.</summary>
        public int Sum { get; private set; }

        /// <inheritdoc />
        public void Invoke<T>(ref T type)
        {
            Count++;
            if (type is int value)
            {
                Sum += value;
            }
        }
    }

    /// <summary>
    ///     Generic event handler used by the ECS event checks.
    /// </summary>
    internal sealed class SampleGenericEventHandler : IGenericAction<GameObject>
    {
        /// <summary>Gets how many times the handler was invoked.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc />
        public void Invoke<T>(GameObject param, ref T type)
        {
            Calls++;
        }
    }

    /// <summary>
    ///     Fluent-configured value object used by the fluent builder checks.
    /// </summary>
    internal sealed class SampleConfig : IHasBuilder<SampleConfigBuilder>
    {
        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = "default";

        /// <summary>Gets or sets the model.</summary>
        public string Model { get; set; } = "default";

        /// <summary>Gets or sets the color.</summary>
        public string Color { get; set; } = "default";

        /// <summary>Gets or sets the tag.</summary>
        public string Tag { get; set; } = "default";

        /// <summary>Returns a new builder for this configuration type.</summary>
        public SampleConfigBuilder Builder() => new SampleConfigBuilder();

        /// <summary>Creates a new builder.</summary>
        public static SampleConfigBuilder Create() => new SampleConfigBuilder();
    }

    /// <summary>
    ///     Fluent builder implementing several word interfaces.
    /// </summary>
    internal sealed class SampleConfigBuilder :
        IBuild<SampleConfig>,
        IWithName<SampleConfigBuilder, string>,
        IWithModel<SampleConfigBuilder, string>,
        IWithColor<SampleConfigBuilder, string>,
        IWithTag<SampleConfigBuilder, string>
    {
        /// <summary>
        /// The sample config
        /// </summary>
        private readonly SampleConfig _config = new SampleConfig();

        /// <inheritdoc />
        public SampleConfig Build() => _config;

        /// <inheritdoc />
        public SampleConfigBuilder WithName(string value)
        {
            _config.Name = value;
            return this;
        }

        /// <inheritdoc />
        public SampleConfigBuilder WithModel(string value)
        {
            _config.Model = value;
            return this;
        }

        /// <inheritdoc />
        public SampleConfigBuilder WithColor(string value)
        {
            _config.Color = value;
            return this;
        }

        /// <inheritdoc />
        public SampleConfigBuilder WithTag(string value)
        {
            _config.Tag = value;
            return this;
        }
    }

    /// <summary>
    ///     Minimal marker implementation of the Aspect contract.
    /// </summary>
    internal sealed class SampleAspectMarker : Alis.Core.Aspect.IAspectCore
    {
    }
}
