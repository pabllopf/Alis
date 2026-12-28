// --------------------------------------------------------------------------
//  File:LevelManager.cs
//  Alis: ROPEBOUND - Physics Adventure - campaign level manager
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Tracks campaign definitions and current loaded level.</summary>
    public sealed class LevelManager
    {
        /// <summary>Initializes level manager using the catalog or supplied definitions.</summary>
        public LevelManager(IReadOnlyList<LevelDefinition> definitions = null)
        {
            Levels = definitions ?? LevelCatalog.All;
        }

        /// <summary>Gets available level definitions.</summary>
        public IReadOnlyList<LevelDefinition> Levels { get; }

        /// <summary>Gets current level index, or -1 before loading.</summary>
        public int CurrentIndex { get; private set; } = -1;

        /// <summary>Gets current loaded runtime, or null.</summary>
        public LevelRuntime Current { get; private set; }

        /// <summary>Gets whether a next level exists.</summary>
        public bool HasNext => CurrentIndex >= 0 && CurrentIndex + 1 < Levels.Count;

        /// <summary>Loads a level into a physics world.</summary>
        public LevelRuntime Load(int index, PhysicsWorld world, RopeManager ropes)
        {
            LevelDefinition definition = index >= 0 && index < Levels.Count ? Levels[index] : null;
            if (definition == null)
            {
                return null;
            }

            CurrentIndex = index;
            Current = LevelLoader.Load(definition, world, ropes);
            return Current;
        }

        /// <summary>Gets next level definition, or null.</summary>
        public LevelDefinition GetNextDefinition()
        {
            return HasNext ? Levels[CurrentIndex + 1] : null;
        }
    }
}
