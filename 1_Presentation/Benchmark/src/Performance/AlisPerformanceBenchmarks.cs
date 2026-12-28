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
        private const int EntityCount = 2048;
        private const int AddRemoveCount = 1024;

        private Scene _queryScene;
        private Query _queryOne;
        private Query _queryTwo;
        private QueryDelegates.Query<Component1, Component2> _touchTwo;

        private Scene _addRemoveScene;
        private GameObject[] _addRemoveEntities;

        private UiBatch _vertexBatch;
        private UiBatch _queueBatch;
        private string _textSample;

        private ParticleSystem _emitSystem;
        private ParticleSystem _updateSystem;
        private ParticleSystem _frameSystem;
        private ParticleEmitter _emitTemplate;
        private ParticleEmitter _updateTemplate;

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

        [GlobalCleanup]
        public void Cleanup()
        {
            _queryScene?.Dispose();
            _addRemoveScene?.Dispose();
        }

        private static void TouchTwoComponents(ref Component1 first, ref Component2 second)
        {
            first.Value += second.Value;
        }

        private struct IncrementComponent1 : IAction<Component1>
        {
            public void Run(ref Component1 component)
            {
                component.Value++;
            }
        }

        [Benchmark]
        [BenchmarkCategory("ECS")]
        public int Ecs_Query_Inline_OneComponent()
        {
            _queryOne.Inline<IncrementComponent1, Component1>(default);
            return EntityCount;
        }

        [Benchmark]
        [BenchmarkCategory("ECS")]
        public int Ecs_Query_Delegate_TwoComponents()
        {
            _queryTwo.Delegate(_touchTwo);
            return EntityCount;
        }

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

        [Benchmark]
        [BenchmarkCategory("Particles")]
        public int Particle_Emit_1024()
        {
            _emitSystem.Clear();
            _emitSystem.Emit(_emitTemplate);
            return _emitSystem.Count;
        }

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
