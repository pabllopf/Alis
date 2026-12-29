using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     A drawable 2D object in a scene.
    /// </summary>
    public sealed class SceneObject
    {
        /// <summary>
        ///     Gets or sets the unique object identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        ///     Gets or sets the parent object identifier, or zero when the object is a scene root.
        /// </summary>
        public int ParentId { get; set; }

        /// <summary>
        ///     Gets or sets the display name.
        /// </summary>
        public string Name { get; set; } = "GameObject";

        /// <summary>
        ///     Gets or sets whether the object is active.
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        ///     Gets or sets whether the object is visible.
        /// </summary>
        public bool Visible { get; set; } = true;

        /// <summary>
        ///     Gets or sets whether the object is locked in the editor.
        /// </summary>
        public bool Locked { get; set; }

        /// <summary>
        ///     Gets or sets the logical layer.
        /// </summary>
        public int Layer { get; set; }

        /// <summary>
        ///     Gets or sets the named sorting layer identifier.
        /// </summary>
        public int SortingLayerId { get; set; }

        /// <summary>
        ///     Gets or sets the sort order.
        /// </summary>
        public int Order { get; set; }

        /// <summary>
        ///     Gets or sets the optional scene material identifier (0 uses the object color directly).
        /// </summary>
        public int MaterialId { get; set; }

        /// <summary>
        ///     Gets or sets the shape kind.
        /// </summary>
        public SceneShapeKind Shape { get; set; } = SceneShapeKind.Rectangle;

        /// <summary>
        ///     Gets or sets the local position relative to the parent transform (world position for roots).
        /// </summary>
        public Vector2F Position { get; set; }

        /// <summary>
        ///     Gets or sets the local rotation in degrees relative to the parent transform.
        /// </summary>
        public float Rotation { get; set; }

        /// <summary>
        ///     Gets or sets the local scale relative to the parent transform.
        /// </summary>
        public Vector2F Scale { get; set; } = new Vector2F(1f, 1f);

        /// <summary>
        ///     Gets or sets the local shape size in world units.
        /// </summary>
        public Vector2F Size { get; set; } = new Vector2F(100f, 100f);

        /// <summary>
        ///     Gets or sets the RGBA fill color or sprite tint.
        /// </summary>
        public Vector4F Color { get; set; } = new Vector4F(0.3f, 0.62f, 0.92f, 1f);

        /// <summary>
        ///     Gets or sets the corner radius for rounded rectangles and capsules.
        /// </summary>
        public float CornerRadius { get; set; }

        /// <summary>
        ///     Gets or sets whether the object participates in 2D physics.
        /// </summary>
        public bool PhysicsEnabled { get; set; }

        /// <summary>
        ///     Gets or sets whether the object is static in the physics simulation.
        /// </summary>
        public bool Static { get; set; }

        /// <summary>
        ///     Gets or sets whether the object acts as a non-solid trigger (sensor).
        /// </summary>
        public bool IsTrigger { get; set; }

        /// <summary>
        ///     Gets or sets the collider density.
        /// </summary>
        public float Density { get; set; } = 1f;

        /// <summary>
        ///     Gets or sets whether the body rotation is locked in the physics simulation.
        /// </summary>
        public bool FixedRotation { get; set; }

        /// <summary>
        ///     Gets or sets the linear velocity.
        /// </summary>
        public Vector2F Velocity { get; set; }

        /// <summary>
        ///     Gets or sets the angular velocity in degrees per second.
        /// </summary>
        public float AngularVelocity { get; set; }

        /// <summary>
        ///     Gets or sets the gravity scale.
        /// </summary>
        public float GravityScale { get; set; } = 1f;

        /// <summary>
        ///     Gets or sets the bounce factor.
        /// </summary>
        public float Restitution { get; set; } = 0.25f;

        /// <summary>
        ///     Gets or sets the surface friction factor.
        /// </summary>
        public float Friction { get; set; } = 0.5f;

        /// <summary>Gets or sets the physics categories this object belongs to (bit flags, all categories by default).</summary>
        public uint CollisionCategories { get; set; } = 0x7FFFFFFFu;

        /// <summary>Gets or sets the physics categories this object can collide with (bit flags, all by default).</summary>
        public uint CollisionMask { get; set; } = 0x7FFFFFFFu;

        /// <summary>Gets or sets the optional collision group (zero disables group filtering).</summary>
        public int CollisionGroup { get; set; }

        /// <summary>
        ///     Gets or sets the tag.
        /// </summary>
        public string Tag { get; set; } = "Untagged";

        /// <summary>
        ///     Gets or sets the editor icon assigned to the GameObject.
        /// </summary>
        public SceneObjectIcon Icon { get; set; } = SceneObjectIcon.Auto;

        /// <summary>
        ///     Gets or sets the optional custom #RRGGBB icon color (empty uses the icon semantic color).
        /// </summary>
        public string IconColor { get; set; } = string.Empty;

        /// <summary>
        ///     Gets or sets the sprite texture path or embedded resource name.
        /// </summary>
        public string TexturePath { get; set; } = string.Empty;

        /// <summary>
        ///     Gets or sets the number of columns in the sprite sheet.
        /// </summary>
        public int SpriteColumns { get; set; } = 1;

        /// <summary>
        ///     Gets or sets the number of rows in the sprite sheet.
        /// </summary>
        public int SpriteRows { get; set; } = 1;

        /// <summary>
        ///     Gets or sets the active sprite frame index.
        /// </summary>
        public int SpriteFrame { get; set; }

        /// <summary>
        ///     Gets or sets whether the sprite is flipped horizontally.
        /// </summary>
        public bool FlipX { get; set; }

        /// <summary>
        ///     Gets or sets whether the sprite is flipped vertically.
        /// </summary>
        public bool FlipY { get; set; }

        /// <summary>
        ///     Gets or sets the line thickness in world units.
        /// </summary>
        public float LineThickness { get; set; } = 4f;

        /// <summary>
        ///     Gets or sets the number of sides of a regular polygon.
        /// </summary>
        public int PolygonSides { get; set; } = 6;

        /// <summary>
        ///     Gets or sets the text content.
        /// </summary>
        public string Text { get; set; } = "Text";

        /// <summary>
        ///     Gets or sets the text font size in world units.
        /// </summary>
        public float FontSize { get; set; } = 24f;

        /// <summary>
        ///     Gets or sets the animation clip identifier played by this object, or zero for none.
        /// </summary>
        public int AnimationClipId { get; set; }

        /// <summary>
        ///     Gets or sets whether the assigned animation clip starts automatically in play mode.
        /// </summary>
        public bool AnimationAutoPlay { get; set; } = true;

        /// <summary>
        ///     Gets or sets the animation playback speed multiplier.
        /// </summary>
        public float AnimationSpeed { get; set; } = 1f;

        /// <summary>
        ///     Gets or sets the audio clip identifier assigned to this object, or zero for none.
        /// </summary>
        public int AudioClipId { get; set; }

        /// <summary>
        ///     Gets or sets whether this object's assigned audio source is active.
        /// </summary>
        public bool AudioEnabled { get; set; } = true;

        /// <summary>
        ///     Gets or sets whether the audio source is spatialized from the object's position.
        /// </summary>
        public bool AudioSpatial { get; set; }

        /// <summary>
        ///     Gets or sets whether the audio source starts automatically in play mode.
        /// </summary>
        public bool AudioPlayOnStart { get; set; }

        /// <summary>
        ///     Gets or sets the audio source volume on a 0..1 scale.
        /// </summary>
        public float AudioVolume { get; set; } = 1f;

        /// <summary>
        ///     Gets or sets the audible distance for spatial audio sources.
        /// </summary>
        public float AudioMaxDistance { get; set; } = 600f;

        /// <summary>
        ///     Gets or sets the gameplay behavior components attached to the object.
        /// </summary>
        public List<SceneBehavior> Behaviors { get; set; } = new List<SceneBehavior>();

        /// <summary>
        ///     Gets or sets the optional visual node-script graph attached to this object.
        /// </summary>
        public SceneNodeGraph NodeGraph { get; set; }

        /// <summary>
        ///     Gets or sets the precompiled C# script components attached to this object.
        /// </summary>
        public List<SceneScriptAttachment> Scripts { get; set; } = new List<SceneScriptAttachment>();

        /// <summary>
        ///     Gets or sets the optional components attached to this object. Transform is always implicit;
        ///     all other capabilities are attached on demand.
        /// </summary>
        public List<SceneComponentKind> Components { get; set; } = new List<SceneComponentKind>();

        /// <summary>
        ///     Gets or sets user-defined custom components attached to this object.
        /// </summary>
        public List<SceneCustomComponent> CustomComponents { get; set; } = new List<SceneCustomComponent>();

        /// <summary>Gets whether the object has the requested optional component attached.</summary>
        public bool HasComponent(SceneComponentKind kind) => Components != null && Components.Contains(kind);

        /// <summary>Attaches an optional component kind once; returns true when it was added.</summary>
        public bool AddComponent(SceneComponentKind kind)
        {
            if (Components == null)
            {
                Components = new List<SceneComponentKind>();
            }

            if (Components.Contains(kind))
            {
                return false;
            }

            Components.Add(kind);
            return true;
        }

        /// <summary>Removes an optional component kind; returns true when it was attached.</summary>
        public bool RemoveComponent(SceneComponentKind kind) => Components != null && Components.Remove(kind);

        /// <summary>Finds a custom component by case-insensitive name, or null.</summary>
        public SceneCustomComponent FindCustomComponent(string name)
        {
            string normalized = SceneCustomComponent.NormalizeName(name);
            if (normalized.Length == 0 || CustomComponents == null)
            {
                return null;
            }

            for (int i = 0; i < CustomComponents.Count; i++)
            {
                SceneCustomComponent component = CustomComponents[i];
                if (component != null &&
                    string.Equals(component.Name, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return component;
                }
            }

            return null;
        }

        /// <summary>Returns whether a custom component with the supplied name is attached.</summary>
        public bool HasCustomComponent(string name) => FindCustomComponent(name) != null;

        /// <summary>Returns whether the specific custom component instance is attached to this object.</summary>
        public bool HasCustomComponent(SceneCustomComponent component) =>
            component != null && CustomComponents != null && CustomComponents.Contains(component);

        /// <summary>
        ///     Creates and attaches a custom component with a unique local id. Returns null when the name
        ///     is empty or already used by another custom component on this object.
        /// </summary>
        public SceneCustomComponent AddCustomComponent(string name)
        {
            string normalized = SceneCustomComponent.NormalizeName(name);
            if (normalized.Length == 0 || HasCustomComponent(normalized))
            {
                return null;
            }

            if (CustomComponents == null)
            {
                CustomComponents = new List<SceneCustomComponent>();
            }

            int nextId = 1;
            for (int i = 0; i < CustomComponents.Count; i++)
            {
                if (CustomComponents[i] != null && CustomComponents[i].LocalId >= nextId)
                {
                    nextId = CustomComponents[i].LocalId + 1;
                }
            }

            SceneCustomComponent component = new SceneCustomComponent
            {
                LocalId = nextId,
                Name = normalized,
                Enabled = true
            };
            CustomComponents.Add(component);
            return component;
        }

        /// <summary>Removes a custom component by name; returns true when it was attached.</summary>
        public bool RemoveCustomComponent(string name)
        {
            SceneCustomComponent component = FindCustomComponent(name);
            return component != null && RemoveCustomComponent(component);
        }

        /// <summary>Removes the specific custom component instance; returns true when it was attached.</summary>
        public bool RemoveCustomComponent(SceneCustomComponent component)
        {
            return component != null && CustomComponents != null && CustomComponents.Remove(component);
        }

        /// <summary>
        ///     Derives the component list from legacy scene-object fields when older documents did not
        ///     serialise components explicitly.
        /// </summary>
        public void RefreshDefaultComponents()
        {
            Components = new List<SceneComponentKind>();
            if (Shape != SceneShapeKind.Empty)
            {
                AddComponent(SceneComponentKind.Renderer);
            }

            if (PhysicsEnabled)
            {
                AddComponent(SceneComponentKind.Physics2D);
            }

            if (AnimationClipId > 0)
            {
                AddComponent(SceneComponentKind.Animator);
            }

            if (AudioClipId > 0)
            {
                AddComponent(SceneComponentKind.AudioSource);
            }

            if (Behaviors != null && Behaviors.Count > 0)
            {
                AddComponent(SceneComponentKind.GameplayBehavior);
            }

            if (NodeGraph != null)
            {
                AddComponent(SceneComponentKind.NodeScript);
            }
        }

        /// <summary>
        ///     Creates a deep copy of the object.
        /// </summary>
        public SceneObject Clone() => new SceneObject
        {
            Id = Id,
            ParentId = ParentId,
            Name = Name,
            Active = Active,
            Visible = Visible,
            Locked = Locked,
            Layer = Layer,
            SortingLayerId = SortingLayerId,
            Order = Order,
            MaterialId = MaterialId,
            Shape = Shape,
            Position = Position,
            Rotation = Rotation,
            Scale = Scale,
            Size = Size,
            Color = Color,
            CornerRadius = CornerRadius,
            PhysicsEnabled = PhysicsEnabled,
            Static = Static,
            IsTrigger = IsTrigger,
            Density = Density,
            FixedRotation = FixedRotation,
            Velocity = Velocity,
            AngularVelocity = AngularVelocity,
            GravityScale = GravityScale,
            Restitution = Restitution,
            Friction = Friction,
            CollisionCategories = CollisionCategories,
            CollisionMask = CollisionMask,
            CollisionGroup = CollisionGroup,
            Tag = Tag,
            Icon = Icon,
            IconColor = IconColor,
            TexturePath = TexturePath,
            SpriteColumns = SpriteColumns,
            SpriteRows = SpriteRows,
            SpriteFrame = SpriteFrame,
            FlipX = FlipX,
            FlipY = FlipY,
            LineThickness = LineThickness,
            PolygonSides = PolygonSides,
            Text = Text,
            FontSize = FontSize,
            AnimationClipId = AnimationClipId,
            AnimationAutoPlay = AnimationAutoPlay,
            AnimationSpeed = AnimationSpeed,
            AudioClipId = AudioClipId,
            AudioEnabled = AudioEnabled,
            AudioSpatial = AudioSpatial,
            AudioPlayOnStart = AudioPlayOnStart,
            AudioVolume = AudioVolume,
            AudioMaxDistance = AudioMaxDistance,
            Components = Components != null ? new List<SceneComponentKind>(Components) : new List<SceneComponentKind>(),
            CustomComponents = CloneCustomComponents(CustomComponents),
            Behaviors = CloneBehaviors(Behaviors),
            NodeGraph = NodeGraph != null ? NodeGraph.Clone() : null,
            Scripts = CloneScripts(Scripts)
        };

        /// <summary>
        /// Clones the custom components using the specified components
        /// </summary>
        /// <param name="components">The components</param>
        /// <returns>The clone</returns>
        private static List<SceneCustomComponent> CloneCustomComponents(List<SceneCustomComponent> components)
        {
            List<SceneCustomComponent> clone = new List<SceneCustomComponent>(
                components != null ? components.Count : 0);
            if (components != null)
            {
                for (int i = 0; i < components.Count; i++)
                {
                    if (components[i] != null)
                    {
                        clone.Add(components[i].Clone());
                    }
                }
            }

            return clone;
        }

        /// <summary>
        /// Clones the scripts using the specified scripts
        /// </summary>
        /// <param name="scripts">The scripts</param>
        /// <returns>The clone</returns>
        private static List<SceneScriptAttachment> CloneScripts(List<SceneScriptAttachment> scripts)
        {
            List<SceneScriptAttachment> clone = new List<SceneScriptAttachment>(scripts != null ? scripts.Count : 0);
            if (scripts != null)
            {
                for (int i = 0; i < scripts.Count; i++)
                {
                    if (scripts[i] != null)
                    {
                        clone.Add(scripts[i].Clone());
                    }
                }
            }

            return clone;
        }

        /// <summary>
        /// Clones the behaviors using the specified behaviors
        /// </summary>
        /// <param name="behaviors">The behaviors</param>
        /// <returns>The clone</returns>
        private static List<SceneBehavior> CloneBehaviors(List<SceneBehavior> behaviors)
        {
            List<SceneBehavior> clone = new List<SceneBehavior>(behaviors != null ? behaviors.Count : 0);
            if (behaviors != null)
            {
                for (int i = 0; i < behaviors.Count; i++)
                {
                    clone.Add(behaviors[i].Clone());
                }
            }

            return clone;
        }
    }
}
