using System;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Fluent.Components;
using Alis.Core.Aspect.Fluent.Words;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Kernel;
using Alis.Core.Ecs.Systems;
using Alis.Core.Sample.Models;
using Alis.Core.Sample.Validation;

namespace Alis.Core.Sample.Validators
{
    /// <summary>
    ///     Validates fluent builder words, key event metadata and component lifecycle contracts.
    /// </summary>
    internal static class FluentValidator
    {
        /// <summary>Creates the Fluent validation module.</summary>
        internal static ValidationModule Create()
        {
            return new ValidationModule(
                "fluent",
                "Alis.Core.Aspect.Fluent",
                "Fluent builder interfaces, key metadata and ECS component lifecycle callbacks",
                new ValidationCheck(
                    "fluent.builder-words",
                    "Builders compose name/model/color/tag words and KeyEventInfo exposes modifiers.",
                    ValidateBuilderAndKeys),
                new ValidationCheck(
                    "fluent.component-lifecycle",
                    "IOnInit, IOnUpdate and IOnDestroy execute through the ECS scene with IGameObject access.",
                    ValidateComponentLifecycle));
        }

        /// <summary>
        /// Validates the builder and keys
        /// </summary>
        private static void ValidateBuilderAndKeys()
        {
            SampleConfig config = SampleConfig
                .Create()
                .WithName("Astra")
                .WithModel("Vanguard")
                .WithColor("Azure")
                .WithTag("validation")
                .Build();
            AssertEx.Equal("Astra", config.Name, "Fluent builder name mismatch.");
            AssertEx.Equal("Vanguard", config.Model, "Fluent builder model mismatch.");
            AssertEx.Equal("Azure", config.Color, "Fluent builder color mismatch.");
            AssertEx.Equal("validation", config.Tag, "Fluent builder tag mismatch.");

            IBuild<SampleConfig> buildContract = new SampleConfigBuilder();
            AssertEx.NotNull(buildContract.Build(), "IBuild contract must produce a config.");
            IHasBuilder<SampleConfigBuilder> hasBuilder = config;
            AssertEx.NotNull(hasBuilder.Builder(), "IHasBuilder must return a builder instance.");
            IWithName<SampleConfigBuilder, string> nameWord = new SampleConfigBuilder();
            AssertEx.NotNull(nameWord.WithName("Word"), "IWithName must be implementable.");
            IWithModel<SampleConfigBuilder, string> modelWord = new SampleConfigBuilder();
            AssertEx.NotNull(modelWord.WithModel("Model"), "IWithModel must be implementable.");
            IWithColor<SampleConfigBuilder, string> colorWord = new SampleConfigBuilder();
            AssertEx.NotNull(colorWord.WithColor("Red"), "IWithColor must be implementable.");
            IWithTag<SampleConfigBuilder, string> tagWord = new SampleConfigBuilder();
            AssertEx.NotNull(tagWord.WithTag("Tag"), "IWithTag must be implementable.");

            DateTime timestamp = new DateTime(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);
            KeyEventInfo info = new KeyEventInfo(ConsoleKey.W, timestamp, TimeSpan.FromMilliseconds(75),
                KeyModifiers.Shift | KeyModifiers.Control | KeyModifiers.Alt);
            AssertEx.Equal(ConsoleKey.W, info.Key, "KeyEventInfo key mismatch.");
            AssertEx.Equal(timestamp, info.Timestamp, "KeyEventInfo timestamp mismatch.");
            AssertEx.Equal(TimeSpan.FromMilliseconds(75), info.HoldDuration, "KeyEventInfo hold duration mismatch.");
            AssertEx.True(info.Shift && info.Control && info.Alt, "KeyEventInfo modifier flags mismatch.");
            AssertEx.False(new KeyEventInfo(ConsoleKey.A, timestamp, TimeSpan.Zero).Shift, "No modifiers must report false.");
            IComponentBase marker = new SampleMover();
            AssertEx.NotNull(marker, "Component interfaces must inherit the IComponentBase marker.");
        }

        /// <summary>
        /// Validates the component lifecycle
        /// </summary>
        private static void ValidateComponentLifecycle()
        {
            SampleLifecycle.ResetCounters();
            using Scene scene = new Scene();
            SampleLifecycle lifecycle = new SampleLifecycle();
            GameObject entity = scene.Create(new SamplePosition { X = 2f, Y = 3f }, lifecycle);
            AssertEx.True(entity.Has<SampleLifecycle>(), "Lifecycle component must be attached.");
            SampleLifecycle stored = entity.Get<SampleLifecycle>();
            AssertEx.True(stored.Initialized, "IOnInit must run when the component is created.");
            AssertEx.True(stored.SawSelf, "IOnInit must receive an IGameObject that exposes siblings.");
            AssertEx.Equal(1, SampleLifecycle.InitCount, "IOnInit must run once per creation.");

            scene.Update();
            scene.Update();
            AssertEx.Equal(2, entity.Get<SampleLifecycle>().Updates, "IOnUpdate must run on each scene update.");
            AssertEx.Equal(1, SampleLifecycle.InitCount, "IOnInit must not rerun on scene updates.");

            entity.Add(new SampleMover { Dx = 1.5f, Dy = -0.5f });
            scene.Update();
            SamplePosition position = entity.Get<SamplePosition>();
            AssertEx.Near(3.5f, position.X, 0.001f, "IOnUpdate<SamplePosition> must mutate the argument component.");
            AssertEx.Near(2.5f, position.Y, 0.001f, "IOnUpdate<SamplePosition> must mutate the argument component.");

            entity.Delete();
            AssertEx.Equal(1, SampleLifecycle.DestroyCount, "IOnDestroy must run when the entity is deleted.");
            AssertEx.False(entity.IsAlive, "Deleted entity must not be alive.");
            AssertEx.Equal(0, scene.EntityCount, "Scene must remove the deleted entity.");
        }
    }
}
