// --------------------------------------------------------------------------
//  File:AlisPerformanceBenchmarks.cs
//  Alis benchmark suite - focused short benchmarks across ECS, UI and particles
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using Alis.Benchmark.CustomEcs.Components;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Kernel;
using Alis.Core.Ecs.Systems;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.Ui;
using BenchmarkDotNet.Attributes;

namespace Alis.Benchmark.Performance
{
    /// <summary>
    ///     Compact set of representative gameplay-engine hot paths used for short before/after
    ///     performance passes. Every benchmark is deterministic and bounded to keep full runs short.
    /// </summary>
    public class AlisPerformanceBenchmarks
    {
        /// <summary>
        /// The entity count
        /// </summary>
        private const int EntityCount = 2048;
        /// <summary>
        /// The add remove count
        /// </summary>
        private const int AddRemoveCount = 1024;

        /// <summary>
        /// The query scene
        /// </summary>
        private Scene _queryScene;
        /// <summary>
        /// The query one
        /// </summary>
        private Query _queryOne;
        /// <summary>
        /// The query two
        /// </summary>
        private Query _queryTwo;
        /// <summary>
        /// The touch two
        /// </summary>
        private QueryDelegates.Query<Component1, Component2> _touchTwo;

        /// <summary>
        /// The add remove scene
        /// </summary>
        private Scene _addRemoveScene;
        /// <summary>
        /// The add remove entities
        /// </summary>
        private GameObject[] _addRemoveEntities;

        /// <summary>
        /// The vertex batch
        /// </summary>
        private UiBatch _vertexBatch;
        /// <summary>
        /// The queue batch
        /// </summary>
        private UiBatch _queueBatch;
        /// <summary>
        /// The text sample
        /// </summary>
        private string _textSample;

        /// <summary>
        /// The emit system
        /// </summary>
        private ParticleSystem _emitSystem;
        /// <summary>
        /// The update system
        /// </summary>
        private ParticleSystem _updateSystem;
        /// <summary>
        /// The frame system
        /// </summary>
        private ParticleSystem _frameSystem;
        /// <summary>
        /// The emit template
        /// </summary>
        private ParticleEmitter _emitTemplate;
        /// <summary>
        /// The update template
        /// </summary>
        private ParticleEmitter _updateTemplate;

        /// <summary>
        /// Setup this instance
        /// </summary>
        [GlobalSetup]
        public void Setup()
        {
            _queryScene = new Scene();
            for (int i = 0; i < EntityCount; i++)
            {
                _queryScene.Create(new Component1 { Value = i }, new Component2 { Value = i });
            }

            _queryOne = _queryScene.Query<With<Component1>>();
            _queryTwo = _queryScene.Query<With<Component1>, With<Component2>>();
            _touchTwo = TouchTwoComponents;

            _addRemoveScene = new Scene();
            _addRemoveEntities = new GameObject[AddRemoveCount];
            for (int i = 0; i < AddRemoveCount; i++)
            {
                _addRemoveEntities[i] = _addRemoveScene.Create(default(Component16));
            }

            _textSample = "ALIS UI BENCHMARK 0123456789 ABCDEFGHIJKLMNOPQRSTUVWXYZ abcdefghijklmnopqrstuvwxyz - score: 123456";
            _vertexBatch = new UiBatch();
            for (int i = 0; i < 64; i++)
            {
                _vertexBatch.Rect(12f + i, 8f + i * 0.5f, 120f, 18f, new Color(20, 28, 44, 180));
                _vertexBatch.Line(12f, 20f + i, 240f, 20f + i, 1f, new Color(160, 190, 230, 120));
            }

            for (int i = 0; i < 16; i++)
            {
                _vertexBatch.Text(_textSample, 24f, 16f + i * 16f, new Color(240, 246, 255, 255), 1.25f, UiTextAlign.Left, true);
            }

            _queueBatch = new UiBatch();

            _emitTemplate = new ParticleEmitter
            {
                Count = 1024,
                Position = new Vector2F(0f, 0f),
                SpreadDegrees = 360f,
                SpeedMin = 10f,
                SpeedMax = 120f,
                Acceleration = new Vector2F(0f, -40f),
                Drag = 1.2f,
                SizeStartMin = 1f,
                SizeStartMax = 4f,
                SizeEndMin = 0.5f,
                SizeEndMax = 2f,
                LifeMin = 0.5f,
                LifeMax = 1.5f,
                Shape = ParticleShape.Soft
            };

            _updateTemplate = new ParticleEmitter
            {
                Count = 2048,
                Position = new Vector2F(0f, 0f),
                SpreadDegrees = 360f,
                SpeedMin = 10f,
                SpeedMax = 120f,
                Acceleration = new Vector2F(0f, -40f),
                Drag = 1.2f,
                SizeStartMin = 1f,
                SizeStartMax = 4f,
                SizeEndMin = 0.5f,
                SizeEndMax = 2f,
                LifeMin = 1_000_000f,
                LifeMax = 1_000_000f,
                Shape = ParticleShape.Soft
            };

            _emitSystem = new ParticleSystem(4096, 0x51A7C0DEu);
            _updateSystem = new ParticleSystem(4096, 0x51A7C0DFu);
            _updateSystem.Emit(_updateTemplate);
            _frameSystem = new ParticleSystem(4096, 0x51A7C0E0u);
        }

        /// <summary>
        /// Cleanups this instance
        /// </summary>
        [GlobalCleanup]
        public void Cleanup()
        {
            _queryScene?.Dispose();
            _addRemoveScene?.Dispose();
        }

        /// <summary>
        /// Touches the two components using the specified first
        /// </summary>
        /// <param name="first">The first</param>
        /// <param name="second">The second</param>
        private static void TouchTwoComponents(ref Component1 first, ref Component2 second)
        {
            first.Value += second.Value;
        }

        /// <summary>
        /// The increment component
        /// </summary>
        private struct IncrementComponent1 : IAction<Component1>
        {
            /// <summary>
            /// Runs the component
            /// </summary>
            /// <param name="component">The component</param>
            public void Run(ref Component1 component)
            {
                component.Value++;
            }
        }

        /// <summary>
        /// Ecses the query inline one component
        /// </summary>
        /// <returns>The entity count</returns>
        [Benchmark]
        [BenchmarkCategory("ECS")]
        public int Ecs_Query_Inline_OneComponent()
        {
            _queryOne.Inline<IncrementComponent1, Component1>(default);
            return EntityCount;
        }

        /// <summary>
        /// Ecses the query delegate two components
        /// </summary>
        /// <returns>The entity count</returns>
        [Benchmark]
        [BenchmarkCategory("ECS")]
        public int Ecs_Query_Delegate_TwoComponents()
        {
            _queryTwo.Delegate(_touchTwo);
            return EntityCount;
        }

        /// <summary>
        /// Ecses the add remove one component
        /// </summary>
        /// <returns>The add remove count</returns>
        [Benchmark]
        [BenchmarkCategory("ECS")]
        public int Ecs_AddRemove_OneComponent()
        {
            for (int i = 0; i < _addRemoveEntities.Length; i++)
            {
                GameObject entity = _addRemoveEntities[i];
                entity.Add(default(Component1));
                entity.Remove<Component1>();
            }

            return AddRemoveCount;
        }

        /// <summary>
        /// Ecses the add remove four components
        /// </summary>
        /// <returns>The add remove count</returns>
        [Benchmark]
        [BenchmarkCategory("ECS")]
        public int Ecs_AddRemove_FourComponents()
        {
            for (int i = 0; i < _addRemoveEntities.Length; i++)
            {
                GameObject entity = _addRemoveEntities[i];
                entity.Add(default(Component1), default(Component2), default(Component3), default(Component4));
                entity.Remove<Component1, Component2, Component3, Component4>();
            }

            return AddRemoveCount;
        }

        /// <summary>
        /// Ecses the create and dispose scene 2048
        /// </summary>
        /// <returns>The count</returns>
        [Benchmark]
        [BenchmarkCategory("ECS")]
        public int Ecs_CreateAndDisposeScene_2048()
        {
            Scene scene = new Scene();
            scene.EnsureCapacity(GameObject.EntityTypeOf([Component<Component1>.Id]), EntityCount);
            for (int i = 0; i < EntityCount; i++)
            {
                scene.Create(new Component1 { Value = i });
            }

            int count = scene.EntityCount;
            scene.Dispose();
            return count;
        }

        /// <summary>
        /// Uis the build vertex data text heavy
        /// </summary>
        /// <exception cref="InvalidOperationException">UI vertex build produced no geometry.</exception>
        [Benchmark]
        [BenchmarkCategory("UI")]
        public void Ui_BuildVertexData_TextHeavy()
        {
            UiRenderer.BuildVertexData(_vertexBatch, out float[] solid, out float[] text);
            if (solid.Length == 0 || text.Length == 0)
            {
                throw new InvalidOperationException("UI vertex build produced no geometry.");
            }
        }

        /// <summary>
        /// Uis the batch queue and transform
        /// </summary>
        [Benchmark]
        [BenchmarkCategory("UI")]
        public void Ui_Batch_QueueAndTransform()
        {
            for (int i = 0; i < 64; i++)
            {
                _queueBatch.Rect(12f + i, 8f + i * 0.5f, 120f, 18f, new Color(20, 28, 44, 180));
                _queueBatch.Line(12f, 20f + i, 240f, 20f + i, 1f, new Color(160, 190, 230, 120));
                _queueBatch.Text(_textSample, 24f, 16f + i * 16f, new Color(240, 246, 255, 255), 1f, UiTextAlign.Left, true);
            }

            _queueBatch.Transform(1.25f, 4f, 8f);
            _queueBatch.Clear();
        }

        /// <summary>
        /// Bitmaps the font measure width
        /// </summary>
        /// <returns>The width</returns>
        [Benchmark]
        [BenchmarkCategory("UI")]
        public float BitmapFont_MeasureWidth()
        {
            float width = 0f;
            for (int i = 0; i < 1024; i++)
            {
                width += BitmapFont.MeasureWidth(_textSample, 1f);
            }

            return width;
        }

        /// <summary>
        /// Particles the emit 1024
        /// </summary>
        /// <returns>The int</returns>
        [Benchmark]
        [BenchmarkCategory("Particles")]
        public int Particle_Emit_1024()
        {
            _emitSystem.Clear();
            _emitSystem.Emit(_emitTemplate);
            return _emitSystem.Count;
        }

        /// <summary>
        /// Particles the update 2048
        /// </summary>
        /// <returns>The int</returns>
        [Benchmark]
        [BenchmarkCategory("Particles")]
        public int Particle_Update_2048()
        {
            for (int i = 0; i < 8; i++)
            {
                _updateSystem.Update(0.016f);
            }

            return _updateSystem.Count;
        }

        /// <summary>
        /// Particles the emit and update frame
        /// </summary>
        /// <returns>The int</returns>
        [Benchmark]
        [BenchmarkCategory("Particles")]
        public int Particle_EmitAndUpdate_Frame()
        {
            _frameSystem.Clear();
            _frameSystem.Emit(_emitTemplate);
            _frameSystem.Update(0.016f);
            return _frameSystem.Count;
        }
    }
}
