using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     The kind of 2D physics joint connecting two bodies.
    /// </summary>
    public enum SceneJointKind
    {
        /// <summary>
        /// The distance scene joint kind
        /// </summary>
        Distance,
        /// <summary>
        /// The revolute scene joint kind
        /// </summary>
        Revolute,
        /// <summary>
        /// The weld scene joint kind
        /// </summary>
        Weld
    }

    /// <summary>
    ///     A persistent 2D physics joint between two scene objects.
    /// </summary>
    public sealed class SceneJoint
    {
        /// <summary>
        ///     Gets or sets the unique joint identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        ///     Gets or sets the display name.
        /// </summary>
        public string Name { get; set; } = "Joint";

        /// <summary>
        ///     Gets or sets the joint kind.
        /// </summary>
        public SceneJointKind Kind { get; set; } = SceneJointKind.Distance;

        /// <summary>
        ///     Gets or sets the first connected object identifier.
        /// </summary>
        public int BodyAId { get; set; }

        /// <summary>
        ///     Gets or sets the second connected object identifier.
        /// </summary>
        public int BodyBId { get; set; }

        /// <summary>
        ///     Gets or sets whether the joint is enabled.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        ///     Gets or sets whether the connected bodies can collide with each other.
        /// </summary>
        public bool CollideConnected { get; set; }

        /// <summary>
        ///     Gets or sets the local anchor point on the first body.
        /// </summary>
        public Vector2F AnchorA { get; set; }

        /// <summary>
        ///     Gets or sets the local anchor point on the second body.
        /// </summary>
        public Vector2F AnchorB { get; set; }

        /// <summary>
        ///     Gets or sets the spring frequency in hertz for soft joints. Zero means rigid.
        /// </summary>
        public float Frequency { get; set; }

        /// <summary>
        ///     Gets or sets the damping ratio for soft joints.
        /// </summary>
        public float DampingRatio { get; set; } = 0.2f;

        /// <summary>
        ///     Gets or sets whether a revolute joint motor is enabled.
        /// </summary>
        public bool MotorEnabled { get; set; }

        /// <summary>
        ///     Gets or sets the revolute motor target speed in degrees per second.
        /// </summary>
        public float MotorSpeed { get; set; } = 90f;

        /// <summary>
        ///     Gets or sets the revolute motor maximum torque.
        /// </summary>
        public float MaxMotorTorque { get; set; } = 50f;

        /// <summary>
        ///     Creates a deep copy of the joint.
        /// </summary>
        public SceneJoint Clone() => new SceneJoint
        {
            Id = Id,
            Name = Name,
            Kind = Kind,
            BodyAId = BodyAId,
            BodyBId = BodyBId,
            Enabled = Enabled,
            CollideConnected = CollideConnected,
            AnchorA = AnchorA,
            AnchorB = AnchorB,
            Frequency = Frequency,
            DampingRatio = DampingRatio,
            MotorEnabled = MotorEnabled,
            MotorSpeed = MotorSpeed,
            MaxMotorTorque = MaxMotorTorque
        };
    }
}
