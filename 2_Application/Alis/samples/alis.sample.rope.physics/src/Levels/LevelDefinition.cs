// --------------------------------------------------------------------------
//  File:LevelDefinition.cs
//  Alis: ROPEBOUND - Physics Adventure - level definitions and runtime state
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Interactive anchor pair that can create/remove a rope route on demand.</summary>
    public sealed class InteractiveRopeLink
    {
        /// <summary>Gets or sets first anchor.</summary>
        public AnchorPoint AnchorA { get; set; }

        /// <summary>Gets or sets second anchor.</summary>
        public AnchorPoint AnchorB { get; set; }

        /// <summary>Gets or sets created rope length.</summary>
        public float Length { get; set; }

        /// <summary>Gets or sets rope segment count.</summary>
        public int Segments { get; set; }

        /// <summary>Gets or sets rope type.</summary>
        public RopeType Type { get; set; } = RopeType.Fixed;

        /// <summary>Gets or sets rope visual style.</summary>
        public RopeVisualStyle Style { get; set; } = RopeVisualStyle.Rope;

        /// <summary>Gets or sets rope name.</summary>
        public string Name { get; set; } = "ROUTE ROPE";

        /// <summary>Gets or sets active rope id, or 0 when not created.</summary>
        public int RopeId { get; set; }
    }

    /// <summary>Runtime objects and puzzle state created while loading a level.</summary>
    public sealed class LevelRuntime
    {
        /// <summary>Gets or sets definition used to build this runtime.</summary>
        public LevelDefinition Definition { get; set; }

        /// <summary>Gets or sets level index.</summary>
        public int Index { get; set; }

        /// <summary>Gets or sets level display name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets theme subtitle.</summary>
        public string Subtitle { get; set; } = string.Empty;

        /// <summary>Gets or sets tutorial hint.</summary>
        public string Hint { get; set; } = string.Empty;

        /// <summary>Gets or sets visual theme.</summary>
        public LevelTheme Theme { get; set; }

        /// <summary>Gets or sets world width.</summary>
        public float Width { get; set; }

        /// <summary>Gets or sets world height.</summary>
        public float Height { get; set; }

        /// <summary>Gets or sets initial spawn position.</summary>
        public Vector2F Spawn { get; set; }

        /// <summary>Gets or sets current respawn position.</summary>
        public Vector2F RespawnPosition { get; set; }

        /// <summary>Gets or sets current checkpoint index, or -1 for initial spawn.</summary>
        public int ActiveCheckpointIndex { get; set; } = -1;

        /// <summary>Gets or sets death Y threshold.</summary>
        public float DeathY { get; set; } = 520f;

        /// <summary>Gets anchors.</summary>
        public List<AnchorPoint> Anchors { get; } = new List<AnchorPoint>();

        /// <summary>Gets pendulums.</summary>
        public List<Pendulum> Pendulums { get; } = new List<Pendulum>();

        /// <summary>Gets pulley systems.</summary>
        public List<Pulley> Pulleys { get; } = new List<Pulley>();

        /// <summary>Gets suspended bridges.</summary>
        public List<Bridge> Bridges { get; } = new List<Bridge>();

        /// <summary>Gets pressure plates.</summary>
        public List<PressurePlate> Plates { get; } = new List<PressurePlate>();

        /// <summary>Gets mechanism gates.</summary>
        public List<Gate> Gates { get; } = new List<Gate>();

        /// <summary>Gets breakable barriers.</summary>
        public List<BreakableBarrier> Breakables { get; } = new List<BreakableBarrier>();

        /// <summary>Gets checkpoints.</summary>
        public List<Checkpoint> Checkpoints { get; } = new List<Checkpoint>();

        /// <summary>Gets hazards.</summary>
        public List<HazardZone> Hazards { get; } = new List<HazardZone>();

        /// <summary>Gets interactive rope links.</summary>
        public List<InteractiveRopeLink> InteractiveLinks { get; } = new List<InteractiveRopeLink>();

        /// <summary>Gets named trackable bodies for puzzle checks.</summary>
        public Dictionary<string, PhysicsBody> TrackedBodies { get; } = new Dictionary<string, PhysicsBody>();

        /// <summary>Gets or sets goal region.</summary>
        public Goal Goal { get; set; }

        /// <summary>Gets or sets whether puzzle objective was solved.</summary>
        public bool PuzzleSolved { get; set; }

        /// <summary>Gets or sets whether level has been completed.</summary>
        public bool Completed { get; set; }

        /// <summary>Gets or sets last built rope count statistic.</summary>
        public int RopesUsed { get; set; }

        /// <summary>Registers a tracked body by name.</summary>
        public void TrackBody(string name, PhysicsBody body)
        {
            if (!string.IsNullOrEmpty(name) && body != null)
            {
                TrackedBodies[name] = body;
            }
        }

        /// <summary>Gets tracked body by name, or null.</summary>
        public PhysicsBody GetTrackedBody(string name)
        {
            return name != null && TrackedBodies.TryGetValue(name, out PhysicsBody body) ? body : null;
        }
    }

    /// <summary>Immutable campaign level descriptor plus build callback.</summary>
    public sealed class LevelDefinition
    {
        /// <summary>Gets or sets zero-based level index.</summary>
        public int Index { get; set; }

        /// <summary>Gets or sets level title.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets short theme subtitle.</summary>
        public string Subtitle { get; set; } = string.Empty;

        /// <summary>Gets or sets gameplay hint line.</summary>
        public string Hint { get; set; } = string.Empty;

        /// <summary>Gets or sets visual theme.</summary>
        public LevelTheme Theme { get; set; }

        /// <summary>Gets or sets puzzle kind.</summary>
        public PuzzleKind Puzzle { get; set; }

        /// <summary>Gets or sets world width.</summary>
        public float Width { get; set; } = 1000f;

        /// <summary>Gets or sets world height.</summary>
        public float Height { get; set; } = 360f;

        /// <summary>Gets or sets initial player spawn.</summary>
        public Vector2F Spawn { get; set; }

        /// <summary>Gets or sets death Y threshold.</summary>
        public float DeathY { get; set; } = 460f;

        /// <summary>Gets or sets build callback populating a level context.</summary>
        public Action<LevelBuildContext> Build { get; set; }

        /// <summary>Gets or sets optional puzzle completion predicate.</summary>
        public Func<LevelRuntime, bool> PuzzleCheck { get; set; }
    }
}
