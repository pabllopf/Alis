// --------------------------------------------------------------------------
//  File:RopeTypes.cs
//  Alis: ROPEBOUND - Physics Adventure - shared enums and value types
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

namespace Alis.Sample.RopePhysics
{
    /// <summary>Top-level screens of the game.</summary>
    public enum RopeScreen
    {
        /// <summary>Title/main menu.</summary>
        MainMenu,

        /// <summary>Level selection grid.</summary>
        LevelSelect,

        /// <summary>Audio/gameplay options.</summary>
        Options,

        /// <summary>Active puzzle level.</summary>
        Playing,

        /// <summary>Pause menu overlay.</summary>
        Paused,

        /// <summary>Level completed screen.</summary>
        Victory,

        /// <summary>Free-form PHYSICS LAB sandbox.</summary>
        PhysicsLab
    }

    /// <summary>ROPE animation and physics state machine states.</summary>
    public enum PlayerState
    {
        /// <summary>Standing still.</summary>
        Idle,

        /// <summary>Walking on the ground.</summary>
        Walk,

        /// <summary>Running on the ground.</summary>
        Run,

        /// <summary>Rising after a jump.</summary>
        Jump,

        /// <summary>Falling through the air.</summary>
        Fall,

        /// <summary>Holding a rope while nearly stationary.</summary>
        Grab,

        /// <summary>Swinging on a rope.</summary>
        Swing,

        /// <summary>Climbing up or down a rope.</summary>
        Climb,

        /// <summary>Brief state after releasing a rope.</summary>
        Release,

        /// <summary>Landing recovery frame.</summary>
        Land,

        /// <summary>Pushing a physical object.</summary>
        Push,

        /// <summary>Pulling a rope or object while grounded.</summary>
        Pull,

        /// <summary>Hurt/knockback recovery.</summary>
        Hurt,

        /// <summary>Dead and awaiting respawn.</summary>
        Dead
    }

    /// <summary>Behaviour categories for dynamic rope simulation.</summary>
    public enum RopeType
    {
        /// <summary>Both ends fixed to anchors.</summary>
        Fixed,

        /// <summary>Top anchored, lower end free.</summary>
        Hanging,

        /// <summary>Both ends free in the world.</summary>
        FreeEnds,

        /// <summary>Stretchy elastic rope.</summary>
        Elastic,

        /// <summary>Almost inextensible rigid rope.</summary>
        Rigid,

        /// <summary>At least one endpoint follows a moving anchor/body.</summary>
        MovingAnchor,

        /// <summary>Connected to a physical object.</summary>
        AttachedObject,

        /// <summary>Pinned at additional intermediate anchors.</summary>
        MultiAnchor
    }

    /// <summary>Runtime state of a rope.</summary>
    public enum RopeState
    {
        /// <summary>Simulating normally.</summary>
        Active,

        /// <summary>An attached anchor broke; constraints detached.</summary>
        Broken,

        /// <summary>Cut/removed from active simulation.</summary>
        Cut
    }

    /// <summary>Visual style for rendered ropes.</summary>
    public enum RopeVisualStyle
    {
        /// <summary>Braided fiber rope.</summary>
        Rope,

        /// <summary>Linked metal chain.</summary>
        Chain,

        /// <summary>Dark steel cable.</summary>
        Cable
    }

    /// <summary>Dynamic physical body archetypes.</summary>
    public enum BodyKind
    {
        /// <summary>Wooden crate.</summary>
        Crate,

        /// <summary>Rolling barrel.</summary>
        Barrel,

        /// <summary>Heavy round rock/boulder.</summary>
        Rock,

        /// <summary>Iron counterweight.</summary>
        Weight,

        /// <summary>Kinematic moving platform.</summary>
        MovingPlatform,

        /// <summary>Generic solid block.</summary>
        Block,

        /// <summary>Heavy pulley/plate counterweight.</summary>
        Counterweight,

        /// <summary>Pendulum bob.</summary>
        PendulumBob,

        /// <summary>Sliding pulley-driven gate.</summary>
        Gate,

        /// <summary>Rising/falling lift platform.</summary>
        Platform,

        /// <summary>Thin dynamic bridge plank.</summary>
        BridgePlank,

        /// <summary>Physics Lab box.</summary>
        LabBox,

        /// <summary>Physics Lab weight.</summary>
        LabWeight,

        /// <summary>Custom generic body.</summary>
        Custom
    }

    /// <summary>Collision primitive types.</summary>
    public enum BodyShape
    {
        /// <summary>Axis-aligned box with half extents.</summary>
        Box,

        /// <summary>Circle with radius.</summary>
        Circle
    }

    /// <summary>Simulation state of a dynamic body.</summary>
    public enum BodyState
    {
        /// <summary>Actively simulated.</summary>
        Active,

        /// <summary>At rest (sleeping bodies skip gravity work).</summary>
        Sleeping,

        /// <summary>Kinematic/frozen body.</summary>
        Frozen,

        /// <summary>Broken/removed body.</summary>
        Broken
    }

    /// <summary>Anchor point categories for ropes, pulleys and bridges.</summary>
    public enum AnchorKind
    {
        /// <summary>Fixed world anchor.</summary>
        Static,

        /// <summary>Anchor attached to a moving/dynamic body.</summary>
        Moving,

        /// <summary>Static anchor that also stores rotation angle.</summary>
        Rotating,

        /// <summary>Interactive anchor that can create/remove a rope route.</summary>
        Interactive,

        /// <summary>Destructible anchor that breaks when damaged/overloaded.</summary>
        Destructible
    }

    /// <summary>Tools available in the PHYSICS LAB sandbox.</summary>
    public enum LabTool
    {
        /// <summary>Create a rope between two clicked points.</summary>
        Rope,

        /// <summary>Create a pendulum.</summary>
        Pendulum,

        /// <summary>Create a dynamic box.</summary>
        Box,

        /// <summary>Create a dynamic weight.</summary>
        Weight,

        /// <summary>Create a static anchor.</summary>
        Anchor,

        /// <summary>Create a fixed pulley with two hanging loads.</summary>
        Pulley,

        /// <summary>Delete the nearest object/rope/anchor.</summary>
        Delete
    }

    /// <summary>Individual debug visualization layers that can be toggled independently.</summary>
    public enum DebugFlag
    {
        /// <summary>Draw physics particles.</summary>
        Particles,

        /// <summary>Draw rope segments and geometry.</summary>
        Segments,

        /// <summary>Draw constraints and endpoint links.</summary>
        Constraints,

        /// <summary>Draw anchors and grip bindings.</summary>
        Anchors,

        /// <summary>Draw body/platform/player hitboxes.</summary>
        Hitboxes,

        /// <summary>Draw contact normals.</summary>
        Normals,

        /// <summary>Draw velocity vectors.</summary>
        Velocities,

        /// <summary>Draw force/gravity vectors.</summary>
        Forces,

        /// <summary>Draw masses.</summary>
        Mass,

        /// <summary>Draw rope tension and constraint error.</summary>
        Tension,

        /// <summary>Draw constraint/segment distances.</summary>
        Distances,

        /// <summary>Solver iterations and counts panel.</summary>
        SolverInfo
    }

    /// <summary>Visual theme for level backdrops, platform tiles and ambience.</summary>
    public enum LevelTheme
    {
        /// <summary>Lush forest canopy.</summary>
        Forest,

        /// <summary>Underground cave with crystals.</summary>
        Cave,

        /// <summary>Overgrown ancient ruins.</summary>
        Ruins,

        /// <summary>Abandoned industrial factory.</summary>
        Factory,

        /// <summary>Windy mountain cliffs.</summary>
        Cliff,

        /// <summary>Sunlit temple courtyards.</summary>
        Temple,

        /// <summary>Mechanical engine halls.</summary>
        Machine,

        /// <summary>Final twilight canyon.</summary>
        Final
    }

    /// <summary>Visual style of static platform tiles.</summary>
    public enum PlatformStyle
    {
        /// <summary>Masonry stone blocks.</summary>
        Stone,

        /// <summary>Wooden scaffold planks.</summary>
        Wood,

        /// <summary>Riveted metal plates.</summary>
        Metal,

        /// <summary>Craggy mountain cliff rock.</summary>
        Cliff,

        /// <summary>Carved temple stone.</summary>
        Temple,

        /// <summary>Damp cave rock.</summary>
        Cave
    }

    /// <summary>Puzzle identifier associated with each campaign level.</summary>
    public enum PuzzleKind
    {
        /// <summary>Swing across the first chasm.</summary>
        FirstRope,

        /// <summary>Drag a crate onto a pressure plate with a rope.</summary>
        HeavyBox,

        /// <summary>Smash a cracked barrier with a pendulum.</summary>
        Pendulum,

        /// <summary>Cross a deforming suspended bridge.</summary>
        Bridge,

        /// <summary>Use a pulley to lift a platform.</summary>
        Pulley,

        /// <summary>Move a counterweight to open a gate.</summary>
        Counterweight,

        /// <summary>Create a new rope at an interactive anchor.</summary>
        BrokenRope,

        /// <summary>Combine ropes, pendulums, pulleys and anchors.</summary>
        FinalSwing
    }

    /// <summary>Point-of-interest event types raised by the simulation for audio/effects.</summary>
    public enum RopeEvent
    {
        /// <summary>Rope grabbed by player.</summary>
        RopeGrab,

        /// <summary>Rope released by player.</summary>
        RopeRelease,

        /// <summary>Rope segment stretched significantly.</summary>
        RopeStretch,

        /// <summary>Rope or anchor broke.</summary>
        RopeBreak,

        /// <summary>Player jumped.</summary>
        Jump,

        /// <summary>Player landed.</summary>
        Land,

        /// <summary>Player footstep.</summary>
        Step,

        /// <summary>Player pushed an object.</summary>
        Push,

        /// <summary>Physical impact.</summary>
        Impact,

        /// <summary>Breakable object shattered.</summary>
        Break,

        /// <summary>Mechanism/plate/gate activated.</summary>
        Mechanism,

        /// <summary>Pulley engaged/moved.</summary>
        Pulley,

        /// <summary>Checkpoint activated.</summary>
        Checkpoint,

        /// <summary>Goal reached.</summary>
        Goal,

        /// <summary>Player hurt.</summary>
        Hurt,

        /// <summary>Player died.</summary>
        Death,

        /// <summary>UI click.</summary>
        UiClick,

        /// <summary>UI denied action.</summary>
        UiDeny
    }

    /// <summary>Axis-aligned 2D rectangle using min/max bounds in world pixels.</summary>
    public readonly struct Aabb
    {
        /// <summary>Initializes a rectangle from edges.</summary>
        public Aabb(float minX, float minY, float maxX, float maxY)
        {
            MinX = minX;
            MinY = minY;
            MaxX = maxX;
            MaxY = maxY;
        }

        /// <summary>Gets left edge.</summary>
        public float MinX { get; }

        /// <summary>Gets top edge.</summary>
        public float MinY { get; }

        /// <summary>Gets right edge.</summary>
        public float MaxX { get; }

        /// <summary>Gets bottom edge.</summary>
        public float MaxY { get; }

        /// <summary>Gets width.</summary>
        public float Width => MaxX - MinX;

        /// <summary>Gets height.</summary>
        public float Height => MaxY - MinY;

        /// <summary>Gets center.</summary>
        public Alis.Core.Aspect.Math.Vector.Vector2F Center =>
            new Alis.Core.Aspect.Math.Vector.Vector2F((MinX + MaxX) * 0.5f, (MinY + MaxY) * 0.5f);

        /// <summary>Creates a rectangle from center and size.</summary>
        public static Aabb FromCenter(float cx, float cy, float width, float height)
        {
            float hw = System.Math.Abs(width) * 0.5f;
            float hh = System.Math.Abs(height) * 0.5f;
            return new Aabb(cx - hw, cy - hh, cx + hw, cy + hh);
        }

        /// <summary>Creates a rectangle from top-left and size.</summary>
        public static Aabb FromTopLeft(float x, float y, float width, float height)
        {
            return new Aabb(x, y, x + width, y + height);
        }

        /// <summary>Returns whether this rectangle overlaps another.</summary>
        public bool Intersects(Aabb other)
        {
            return MinX < other.MaxX && MaxX > other.MinX && MinY < other.MaxY && MaxY > other.MinY;
        }

        /// <summary>Returns whether a point lies inside.</summary>
        public bool Contains(float x, float y)
        {
            return x >= MinX && x <= MaxX && y >= MinY && y <= MaxY;
        }

        /// <summary>Returns whether a point lies inside.</summary>
        public bool Contains(Alis.Core.Aspect.Math.Vector.Vector2F p)
        {
            return Contains(p.X, p.Y);
        }

        /// <summary>Closes this rectangle to a point.</summary>
        public Alis.Core.Aspect.Math.Vector.Vector2F ClampPoint(Alis.Core.Aspect.Math.Vector.Vector2F p)
        {
            return new Alis.Core.Aspect.Math.Vector.Vector2F(
                System.Math.Max(MinX, System.Math.Min(MaxX, p.X)),
                System.Math.Max(MinY, System.Math.Min(MaxY, p.Y)));
        }

        /// <summary>Expands every edge by a margin.</summary>
        public Aabb Expand(float margin)
        {
            return new Aabb(MinX - margin, MinY - margin, MaxX + margin, MaxY + margin);
        }

        /// <summary>Moves the rectangle.</summary>
        public Aabb Offset(float dx, float dy)
        {
            return new Aabb(MinX + dx, MinY + dy, MaxX + dx, MaxY + dy);
        }
    }
}
