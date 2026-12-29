using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Alis.Core.Aspect.Data.Json;
using Alis.Core.Aspect.Math.Vector;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     AOT-safe JSON codec for <see cref="SceneDocument" />.
    /// </summary>
    public static class SceneDocumentCodec
    {
        /// <summary>
        ///     Serializes a scene document to JSON.
        /// </summary>
        public static string Serialize(SceneDocument scene)
        {
            if (scene == null)
            {
                throw new ArgumentNullException(nameof(scene));
            }

            StringBuilder builder = new StringBuilder(1024);
            builder.Append('{');
            bool first = true;
            AppendString(builder, ref first, "Name", scene.Name);
            AppendFloat(builder, ref first, "WorldWidth", scene.WorldSize.X);
            AppendFloat(builder, ref first, "WorldHeight", scene.WorldSize.Y);
            AppendFloat(builder, ref first, "BackgroundR", scene.BackgroundColor.X);
            AppendFloat(builder, ref first, "BackgroundG", scene.BackgroundColor.Y);
            AppendFloat(builder, ref first, "BackgroundB", scene.BackgroundColor.Z);
            AppendFloat(builder, ref first, "BackgroundA", scene.BackgroundColor.W);
            AppendFloat(builder, ref first, "Gravity", scene.Gravity);
            AppendInt(builder, ref first, "NextId", scene.NextId);
            AppendInt(builder, ref first, "NextJointId", scene.NextJointId);
            AppendInt(builder, ref first, "NextAnimationClipId", scene.NextAnimationClipId);
            AppendInt(builder, ref first, "NextAudioClipId", scene.NextAudioClipId);
            AppendFloat(builder, ref first, "ListenerX", scene.AudioListenerPosition.X);
            AppendFloat(builder, ref first, "ListenerY", scene.AudioListenerPosition.Y);
            SceneCamera2D camera = scene.Camera ?? new SceneCamera2D();
            AppendBool(builder, ref first, "CameraEnabled", camera.Enabled);
            AppendFloat(builder, ref first, "CameraPosX", camera.Position.X);
            AppendFloat(builder, ref first, "CameraPosY", camera.Position.Y);
            AppendFloat(builder, ref first, "CameraZoom", camera.Zoom);
            AppendInt(builder, ref first, "CameraFollowId", camera.FollowObjectId);
            AppendFloat(builder, ref first, "CameraOffsetX", camera.FollowOffset.X);
            AppendFloat(builder, ref first, "CameraOffsetY", camera.FollowOffset.Y);
            AppendFloat(builder, ref first, "CameraSmoothing", camera.Smoothing);
            AppendBool(builder, ref first, "CameraClampToWorld", camera.ClampToWorld);
            AppendFloat(builder, ref first, "CameraDeadZoneX", camera.DeadZoneSize.X);
            AppendFloat(builder, ref first, "CameraDeadZoneY", camera.DeadZoneSize.Y);
            AppendFloat(builder, ref first, "CameraLookAheadTime", camera.LookAheadTime);
            AppendFloat(builder, ref first, "CameraMaxLookAhead", camera.MaxLookAhead);
            AppendFloat(builder, ref first, "CameraTrauma", camera.Trauma);
            AppendFloat(builder, ref first, "CameraShakeDecay", camera.ShakeDecay);
            AppendFloat(builder, ref first, "CameraShakeMaxOffset", camera.ShakeMaxOffset);
            AppendFloat(builder, ref first, "CameraMinZoom", camera.MinZoom);
            AppendFloat(builder, ref first, "CameraMaxZoom", camera.MaxZoom);
            AppendBool(builder, ref first, "CameraPixelSnap", camera.PixelSnap);
            AppendName(builder, ref first, "SortingLayers");
            builder.Append('[');
            if (scene.SortingLayers != null)
            {
                for (int i = 0; i < scene.SortingLayers.Count; i++)
                {
                    if (i > 0)
                    {
                        builder.Append(',');
                    }

                    SerializeSortingLayer(builder, scene.SortingLayers[i]);
                }
            }

            builder.Append(']');
            AppendName(builder, ref first, "Materials");
            builder.Append(SceneMaterialLibraryCodec.SerializeArray(scene.MaterialLibrary));
            AppendName(builder, ref first, "Objects");
            builder.Append('[');

            for (int i = 0; i < scene.Objects.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SerializeObject(builder, scene.Objects[i]);
            }

            builder.Append(']');
            AppendName(builder, ref first, "Joints");
            builder.Append('[');
            for (int i = 0; i < scene.Joints.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SerializeJoint(builder, scene.Joints[i]);
            }

            builder.Append(']');
            AppendName(builder, ref first, "AnimationClips");
            builder.Append('[');
            for (int i = 0; i < scene.AnimationClips.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SerializeAnimationClip(builder, scene.AnimationClips[i]);
            }

            builder.Append(']');
            AppendName(builder, ref first, "AudioClips");
            builder.Append('[');
            for (int i = 0; i < scene.AudioClips.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SerializeAudioClip(builder, scene.AudioClips[i]);
            }

            builder.Append("]}");
            return builder.ToString();
        }

        /// <summary>
        ///     Serializes one scene object to JSON using the canonical scene object schema.
        /// </summary>
        public static string SerializeObjectJson(SceneObject sceneObject)
        {
            if (sceneObject == null)
            {
                throw new ArgumentNullException(nameof(sceneObject));
            }

            StringBuilder builder = new StringBuilder(512);
            SerializeObject(builder, sceneObject);
            return builder.ToString();
        }

        /// <summary>
        ///     Deserializes one scene object from the canonical scene object schema.
        /// </summary>
        public static bool TryDeserializeObjectJson(string json, out SceneObject sceneObject)
        {
            sceneObject = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            try
            {
                sceneObject = DeserializeObject(json);
                return sceneObject != null;
            }
            catch
            {
                sceneObject = null;
                return false;
            }
        }

        /// <summary>
        ///     Deserializes a scene document from JSON.
        /// </summary>
        public static bool TryDeserialize(string json, out SceneDocument scene)
        {
            scene = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            try
            {
                Dictionary<string, string> root = JsonNativeAot.ParseJsonToDictionary(json);
                SceneDocument document = new SceneDocument
                {
                    Name = GetString(root, "Name", "Untitled Scene"),
                    WorldSize = new Vector2F(
                        GetFloat(root, "WorldWidth", 1280f),
                        GetFloat(root, "WorldHeight", 720f)),
                    BackgroundColor = new Vector4F(
                        GetFloat(root, "BackgroundR", 0.08f),
                        GetFloat(root, "BackgroundG", 0.09f),
                        GetFloat(root, "BackgroundB", 0.11f),
                        GetFloat(root, "BackgroundA", 1f)),
                    Gravity = GetFloat(root, "Gravity", 980f),
                    NextId = GetInt(root, "NextId", 1),
                    NextJointId = GetInt(root, "NextJointId", 1),
                    NextAnimationClipId = GetInt(root, "NextAnimationClipId", 1),
                    NextAudioClipId = GetInt(root, "NextAudioClipId", 1),
                    AudioListenerPosition = new Vector2F(
                        GetFloat(root, "ListenerX", 640f),
                        GetFloat(root, "ListenerY", 360f)),
                    Camera = new SceneCamera2D
                    {
                        Enabled = GetBool(root, "CameraEnabled", true),
                        Position = new Vector2F(
                            GetFloat(root, "CameraPosX", 640f),
                            GetFloat(root, "CameraPosY", 360f)),
                        Zoom = EngineMathF.Max(0.001f, GetFloat(root, "CameraZoom", 0.5f)),
                        FollowObjectId = GetInt(root, "CameraFollowId", 0),
                        FollowOffset = new Vector2F(
                            GetFloat(root, "CameraOffsetX", 0f),
                            GetFloat(root, "CameraOffsetY", 0f)),
                        Smoothing = EngineMathF.Max(0f, GetFloat(root, "CameraSmoothing", 5f)),
                        ClampToWorld = GetBool(root, "CameraClampToWorld", true),
                        DeadZoneSize = new Vector2F(
                            EngineMathF.Max(0f, GetFloat(root, "CameraDeadZoneX", 0f)),
                            EngineMathF.Max(0f, GetFloat(root, "CameraDeadZoneY", 0f))),
                        LookAheadTime = EngineMathF.Max(0f, GetFloat(root, "CameraLookAheadTime", 0f)),
                        MaxLookAhead = EngineMathF.Max(0f, GetFloat(root, "CameraMaxLookAhead", 120f)),
                        Trauma = EngineMath.Clamp(GetFloat(root, "CameraTrauma", 0f), 0f, 1f),
                        ShakeDecay = EngineMathF.Max(0f, GetFloat(root, "CameraShakeDecay", 1.5f)),
                        ShakeMaxOffset = EngineMathF.Max(0f, GetFloat(root, "CameraShakeMaxOffset", 20f)),
                        MinZoom = EngineMathF.Max(0.001f, GetFloat(root, "CameraMinZoom", 0.02f)),
                        MaxZoom = EngineMathF.Max(0.001f, GetFloat(root, "CameraMaxZoom", 16f)),
                        PixelSnap = GetBool(root, "CameraPixelSnap", false)
                    },
                    SortingLayers = SceneSortingLayer.CreateDefaultList(),
                    MaterialLibrary = SceneMaterialLibrary.CreateDefault(),
                    Objects = new List<SceneObject>(),
                    Joints = new List<SceneJoint>(),
                    AnimationClips = new List<SceneAnimationClip>(),
                    AudioClips = new List<SceneAudioClip>()
                };

                if (root.TryGetValue("SortingLayers", out string sortingLayersRaw) &&
                    !string.IsNullOrWhiteSpace(sortingLayersRaw))
                {
                    List<string> layerJson = SplitObjectArray(sortingLayersRaw);
                    if (layerJson.Count > 0)
                    {
                        document.SortingLayers = new List<SceneSortingLayer>();
                        for (int i = 0; i < layerJson.Count; i++)
                        {
                            document.SortingLayers.Add(DeserializeSortingLayer(layerJson[i]));
                        }

                        SceneSortingLayerUtility.Normalize(document.SortingLayers);
                    }
                }

                if (root.TryGetValue("Materials", out string materialsRaw) && !string.IsNullOrWhiteSpace(materialsRaw) &&
                    SceneMaterialLibraryCodec.TryDeserializeArray(materialsRaw, out SceneMaterialLibrary parsedMaterials, out _))
                {
                    document.MaterialLibrary = parsedMaterials;
                }

                if (root.TryGetValue("Objects", out string objectsRaw) && !string.IsNullOrWhiteSpace(objectsRaw))
                {
                    List<string> objectJson = SplitObjectArray(objectsRaw);
                    for (int i = 0; i < objectJson.Count; i++)
                    {
                        SceneObject sceneObject = DeserializeObject(objectJson[i]);
                        document.Objects.Add(sceneObject);
                        if (sceneObject.Id >= document.NextId)
                        {
                            document.NextId = sceneObject.Id + 1;
                        }
                    }
                }

                if (root.TryGetValue("Joints", out string jointsRaw) && !string.IsNullOrWhiteSpace(jointsRaw))
                {
                    List<string> jointJson = SplitObjectArray(jointsRaw);
                    for (int i = 0; i < jointJson.Count; i++)
                    {
                        SceneJoint sceneJoint = DeserializeJoint(jointJson[i]);
                        document.Joints.Add(sceneJoint);
                        if (sceneJoint.Id >= document.NextJointId)
                        {
                            document.NextJointId = sceneJoint.Id + 1;
                        }
                    }
                }

                if (root.TryGetValue("AnimationClips", out string animationClipsRaw) && !string.IsNullOrWhiteSpace(animationClipsRaw))
                {
                    List<string> clipJson = SplitObjectArray(animationClipsRaw);
                    for (int i = 0; i < clipJson.Count; i++)
                    {
                        SceneAnimationClip clip = DeserializeAnimationClip(clipJson[i]);
                        document.AnimationClips.Add(clip);
                        if (clip.Id >= document.NextAnimationClipId)
                        {
                            document.NextAnimationClipId = clip.Id + 1;
                        }
                    }
                }

                if (root.TryGetValue("AudioClips", out string audioClipsRaw) && !string.IsNullOrWhiteSpace(audioClipsRaw))
                {
                    List<string> clipJson = SplitObjectArray(audioClipsRaw);
                    for (int i = 0; i < clipJson.Count; i++)
                    {
                        SceneAudioClip clip = DeserializeAudioClip(clipJson[i]);
                        document.AudioClips.Add(clip);
                        if (clip.Id >= document.NextAudioClipId)
                        {
                            document.NextAudioClipId = clip.Id + 1;
                        }
                    }
                }

                SceneHierarchy.NormalizeParents(document);
                scene = document;
                return true;
            }
            catch (Exception exception)
            {
                EngineDiagnostics.Error("SceneCodec", "SCENE_DESERIALIZE_FAILED",
                    "Scene JSON deserialization failed.", exception);
                return false;
            }
        }

        /// <summary>
        ///     Deserializes a scene document from JSON, returning a blank scene on failure.
        /// </summary>
        public static SceneDocument Deserialize(string json)
        {
            return TryDeserialize(json, out SceneDocument scene) ? scene : new SceneDocument();
        }

        /// <summary>
        /// Serializes the sorting layer using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="layer">The layer</param>
        private static void SerializeSortingLayer(StringBuilder builder, SceneSortingLayer layer)
        {
            if (layer == null)
            {
                builder.Append("{}");
                return;
            }

            builder.Append('{');
            bool first = true;
            AppendInt(builder, ref first, "Id", layer.Id);
            AppendString(builder, ref first, "Name", layer.Name ?? "Default");
            AppendInt(builder, ref first, "Order", layer.Order);
            builder.Append('}');
        }

        /// <summary>
        /// Deserializes the sorting layer using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The scene sorting layer</returns>
        private static SceneSortingLayer DeserializeSortingLayer(string json)
        {
            Dictionary<string, string> values = JsonNativeAot.ParseJsonToDictionary(json);
            return new SceneSortingLayer
            {
                Id = GetInt(values, "Id", SceneSortingLayer.DefaultId),
                Name = GetString(values, "Name", "Default"),
                Order = GetInt(values, "Order", 0)
            };
        }

        /// <summary>
        /// Serializes the object using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="sceneObject">The scene object</param>
        private static void SerializeObject(StringBuilder builder, SceneObject sceneObject)
        {
            builder.Append('{');
            bool first = true;
            AppendInt(builder, ref first, "Id", sceneObject.Id);
            AppendInt(builder, ref first, "ParentId", sceneObject.ParentId);
            AppendString(builder, ref first, "Name", sceneObject.Name);
            AppendBool(builder, ref first, "Active", sceneObject.Active);
            AppendBool(builder, ref first, "Visible", sceneObject.Visible);
            AppendBool(builder, ref first, "Locked", sceneObject.Locked);
            AppendInt(builder, ref first, "Layer", sceneObject.Layer);
            AppendInt(builder, ref first, "SortingLayerId", sceneObject.SortingLayerId);
            AppendInt(builder, ref first, "Order", sceneObject.Order);
            AppendInt(builder, ref first, "MaterialId", sceneObject.MaterialId);
            AppendString(builder, ref first, "Shape", sceneObject.Shape.ToString());
            AppendFloat(builder, ref first, "PosX", sceneObject.Position.X);
            AppendFloat(builder, ref first, "PosY", sceneObject.Position.Y);
            AppendFloat(builder, ref first, "Rotation", sceneObject.Rotation);
            AppendFloat(builder, ref first, "ScaleX", sceneObject.Scale.X);
            AppendFloat(builder, ref first, "ScaleY", sceneObject.Scale.Y);
            AppendFloat(builder, ref first, "SizeX", sceneObject.Size.X);
            AppendFloat(builder, ref first, "SizeY", sceneObject.Size.Y);
            AppendFloat(builder, ref first, "ColorR", sceneObject.Color.X);
            AppendFloat(builder, ref first, "ColorG", sceneObject.Color.Y);
            AppendFloat(builder, ref first, "ColorB", sceneObject.Color.Z);
            AppendFloat(builder, ref first, "ColorA", sceneObject.Color.W);
            AppendFloat(builder, ref first, "CornerRadius", sceneObject.CornerRadius);
            AppendBool(builder, ref first, "PhysicsEnabled", sceneObject.PhysicsEnabled);
            AppendBool(builder, ref first, "Static", sceneObject.Static);
            AppendBool(builder, ref first, "IsTrigger", sceneObject.IsTrigger);
            AppendFloat(builder, ref first, "Density", sceneObject.Density);
            AppendBool(builder, ref first, "FixedRotation", sceneObject.FixedRotation);
            AppendFloat(builder, ref first, "VelX", sceneObject.Velocity.X);
            AppendFloat(builder, ref first, "VelY", sceneObject.Velocity.Y);
            AppendFloat(builder, ref first, "AngularVelocity", sceneObject.AngularVelocity);
            AppendFloat(builder, ref first, "GravityScale", sceneObject.GravityScale);
            AppendFloat(builder, ref first, "Restitution", sceneObject.Restitution);
            AppendFloat(builder, ref first, "Friction", sceneObject.Friction);
            AppendInt(builder, ref first, "CollisionCategories", (int) (sceneObject.CollisionCategories & 0x7FFFFFFFu));
            AppendInt(builder, ref first, "CollisionMask", (int) (sceneObject.CollisionMask & 0x7FFFFFFFu));
            AppendInt(builder, ref first, "CollisionGroup", sceneObject.CollisionGroup);
            AppendString(builder, ref first, "Tag", sceneObject.Tag);
            AppendString(builder, ref first, "Icon", sceneObject.Icon.ToString());
            AppendString(builder, ref first, "IconColor", sceneObject.IconColor ?? string.Empty);
            AppendString(builder, ref first, "TexturePath", sceneObject.TexturePath);
            AppendInt(builder, ref first, "SpriteColumns", sceneObject.SpriteColumns);
            AppendInt(builder, ref first, "SpriteRows", sceneObject.SpriteRows);
            AppendInt(builder, ref first, "SpriteFrame", sceneObject.SpriteFrame);
            AppendBool(builder, ref first, "FlipX", sceneObject.FlipX);
            AppendBool(builder, ref first, "FlipY", sceneObject.FlipY);
            AppendFloat(builder, ref first, "LineThickness", sceneObject.LineThickness);
            AppendInt(builder, ref first, "PolygonSides", sceneObject.PolygonSides);
            AppendString(builder, ref first, "Text", sceneObject.Text);
            AppendFloat(builder, ref first, "FontSize", sceneObject.FontSize);
            AppendInt(builder, ref first, "AnimationClipId", sceneObject.AnimationClipId);
            AppendBool(builder, ref first, "AnimationAutoPlay", sceneObject.AnimationAutoPlay);
            AppendFloat(builder, ref first, "AnimationSpeed", sceneObject.AnimationSpeed);
            AppendInt(builder, ref first, "AudioClipId", sceneObject.AudioClipId);
            AppendBool(builder, ref first, "AudioEnabled", sceneObject.AudioEnabled);
            AppendBool(builder, ref first, "AudioSpatial", sceneObject.AudioSpatial);
            AppendBool(builder, ref first, "AudioPlayOnStart", sceneObject.AudioPlayOnStart);
            AppendFloat(builder, ref first, "AudioVolume", sceneObject.AudioVolume);
            AppendFloat(builder, ref first, "AudioMaxDistance", sceneObject.AudioMaxDistance);
            AppendString(builder, ref first, "Components", SerializeComponentNames(sceneObject.Components));
            AppendName(builder, ref first, "Behaviors");
            builder.Append('[');
            if (sceneObject.Behaviors != null)
            {
                bool firstBehavior = true;
                for (int i = 0; i < sceneObject.Behaviors.Count; i++)
                {
                    if (sceneObject.Behaviors[i] == null)
                    {
                        continue;
                    }

                    if (!firstBehavior)
                    {
                        builder.Append(',');
                    }

                    firstBehavior = false;
                    SerializeBehavior(builder, sceneObject.Behaviors[i]);
                }
            }

            builder.Append(']');
            AppendName(builder, ref first, "Scripts");
            builder.Append('[');
            if (sceneObject.Scripts != null)
            {
                bool firstScript = true;
                for (int i = 0; i < sceneObject.Scripts.Count; i++)
                {
                    if (sceneObject.Scripts[i] == null)
                    {
                        continue;
                    }

                    if (!firstScript)
                    {
                        builder.Append(',');
                    }

                    firstScript = false;
                    SerializeScriptAttachment(builder, sceneObject.Scripts[i]);
                }
            }

            builder.Append(']');
            AppendName(builder, ref first, "CustomComponents");
            builder.Append('[');
            if (sceneObject.CustomComponents != null)
            {
                bool firstCustom = true;
                for (int i = 0; i < sceneObject.CustomComponents.Count; i++)
                {
                    SceneCustomComponent component = sceneObject.CustomComponents[i];
                    if (component == null)
                    {
                        continue;
                    }

                    if (!firstCustom)
                    {
                        builder.Append(',');
                    }

                    firstCustom = false;
                    SerializeCustomComponent(builder, component);
                }
            }

            builder.Append(']');
            if (sceneObject.NodeGraph != null)
            {
                AppendName(builder, ref first, "NodeGraph");
                SerializeNodeGraph(builder, sceneObject.NodeGraph);
            }

            builder.Append('}');
        }

        /// <summary>
        /// Serializes the custom component using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="component">The component</param>
        private static void SerializeCustomComponent(StringBuilder builder, SceneCustomComponent component)
        {
            builder.Append('{');
            bool first = true;
            AppendInt(builder, ref first, "LocalId", component.LocalId);
            AppendString(builder, ref first, "Name", component.Name ?? string.Empty);
            AppendBool(builder, ref first, "Enabled", component.Enabled);
            AppendName(builder, ref first, "Properties");
            builder.Append('[');
            if (component.Properties != null)
            {
                bool firstProperty = true;
                for (int i = 0; i < component.Properties.Count; i++)
                {
                    SceneCustomComponentProperty property = component.Properties[i];
                    if (property == null)
                    {
                        continue;
                    }

                    if (!firstProperty)
                    {
                        builder.Append(',');
                    }

                    firstProperty = false;
                    builder.Append('{');
                    bool propertyFirst = true;
                    AppendString(builder, ref propertyFirst, "Name", property.Name ?? string.Empty);
                    AppendString(builder, ref propertyFirst, "Value", property.Value ?? string.Empty);
                    builder.Append('}');
                }
            }

            builder.Append("]}");
        }

        /// <summary>
        /// Deserializes the custom component using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <param name="usedLocalIds">The used local ids</param>
        /// <returns>The component</returns>
        private static SceneCustomComponent DeserializeCustomComponent(string json, HashSet<int> usedLocalIds)
        {
            Dictionary<string, string> values = JsonNativeAot.ParseJsonToDictionary(json);
            string name = SceneCustomComponent.NormalizeName(GetString(values, "Name", string.Empty));
            if (name.Length == 0)
            {
                return null;
            }

            int localId = GetInt(values, "LocalId", 0);
            if (localId <= 0 || !usedLocalIds.Add(localId))
            {
                localId = 1;
                while (usedLocalIds.Contains(localId))
                {
                    localId++;
                }

                usedLocalIds.Add(localId);
            }

            SceneCustomComponent component = new SceneCustomComponent
            {
                LocalId = localId,
                Name = name,
                Enabled = GetBool(values, "Enabled", true)
            };

            if (values.TryGetValue("Properties", out string propertiesRaw) &&
                !string.IsNullOrWhiteSpace(propertiesRaw))
            {
                List<string> propertyJson = SplitObjectArray(propertiesRaw);
                for (int i = 0; i < propertyJson.Count; i++)
                {
                    Dictionary<string, string> propertyValues = JsonNativeAot.ParseJsonToDictionary(propertyJson[i]);
                    string propertyName = SceneCustomComponent.NormalizePropertyName(
                        GetString(propertyValues, "Name", string.Empty));
                    if (propertyName.Length == 0 || component.HasProperty(propertyName))
                    {
                        continue;
                    }

                    component.Properties.Add(new SceneCustomComponentProperty
                    {
                        Name = propertyName,
                        Value = GetString(propertyValues, "Value", string.Empty)
                    });
                }
            }

            return component;
        }

        /// <summary>
        /// Serializes the script attachment using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="attachment">The attachment</param>
        private static void SerializeScriptAttachment(StringBuilder builder, SceneScriptAttachment attachment)
        {
            builder.Append('{');
            bool first = true;
            AppendInt(builder, ref first, "LocalId", attachment.LocalId);
            AppendString(builder, ref first, "TypeId", attachment.TypeId);
            AppendBool(builder, ref first, "Enabled", attachment.Enabled);
            AppendName(builder, ref first, "Fields");
            builder.Append('[');
            List<KeyValuePair<string, SceneSaveValue>> fields =
                new List<KeyValuePair<string, SceneSaveValue>>(attachment.Fields);
            fields.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            for (int i = 0; i < fields.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append('{');
                bool fieldFirst = true;
                AppendString(builder, ref fieldFirst, "Key", fields[i].Key);
                AppendString(builder, ref fieldFirst, "Kind", fields[i].Value.Kind.ToString());
                AppendString(builder, ref fieldFirst, "Value", fields[i].Value.Text);
                builder.Append('}');
            }

            builder.Append("]}");
        }

        /// <summary>
        /// Deserializes the script attachment using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The attachment</returns>
        private static SceneScriptAttachment DeserializeScriptAttachment(string json)
        {
            Dictionary<string, string> values = JsonNativeAot.ParseJsonToDictionary(json);
            SceneScriptAttachment attachment = new SceneScriptAttachment
            {
                LocalId = GetInt(values, "LocalId", 1),
                TypeId = GetString(values, "TypeId", string.Empty),
                Enabled = GetBool(values, "Enabled", true)
            };
            if (values.TryGetValue("Fields", out string fieldsRaw) && !string.IsNullOrWhiteSpace(fieldsRaw))
            {
                List<string> fieldJson = SplitObjectArray(fieldsRaw);
                for (int i = 0; i < fieldJson.Count; i++)
                {
                    Dictionary<string, string> fieldValues = JsonNativeAot.ParseJsonToDictionary(fieldJson[i]);
                    string key = GetString(fieldValues, "Key", string.Empty);
                    if (string.IsNullOrEmpty(key) ||
                        !Enum.TryParse(GetString(fieldValues, "Kind", "String"), true, out SceneSaveValueKind kind))
                    {
                        continue;
                    }

                    attachment.Fields[key] = new SceneSaveValue(kind, GetString(fieldValues, "Value", string.Empty));
                }
            }

            return attachment;
        }

        /// <summary>
        /// Deserializes the object using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The scene object</returns>
        private static SceneObject DeserializeObject(string json)
        {
            Dictionary<string, string> values = JsonNativeAot.ParseJsonToDictionary(json);
            SceneShapeKind shape = SceneShapeKind.Rectangle;
            if (values.TryGetValue("Shape", out string shapeValue) &&
                Enum.TryParse(shapeValue, true, out SceneShapeKind parsedShape))
            {
                shape = parsedShape;
            }

            string iconValue = GetString(values, "Icon", nameof(SceneObjectIcon.Auto));
            if (!Enum.TryParse(iconValue, true, out SceneObjectIcon parsedIcon))
            {
                parsedIcon = SceneObjectIcon.Auto;
            }

            SceneObject sceneObject = new SceneObject
            {
                Id = GetInt(values, "Id", 0),
                ParentId = EngineMath.Max(0, GetInt(values, "ParentId", 0)),
                Name = GetString(values, "Name", "GameObject"),
                Active = GetBool(values, "Active", true),
                Visible = GetBool(values, "Visible", true),
                Locked = GetBool(values, "Locked", false),
                Layer = GetInt(values, "Layer", 0),
                SortingLayerId = GetInt(values, "SortingLayerId", SceneSortingLayer.DefaultId),
                Order = GetInt(values, "Order", 0),
                MaterialId = GetInt(values, "MaterialId", 0),
                Shape = shape,
                Position = new Vector2F(GetFloat(values, "PosX", 0f), GetFloat(values, "PosY", 0f)),
                Rotation = GetFloat(values, "Rotation", 0f),
                Scale = new Vector2F(GetFloat(values, "ScaleX", 1f), GetFloat(values, "ScaleY", 1f)),
                Size = new Vector2F(GetFloat(values, "SizeX", 100f), GetFloat(values, "SizeY", 100f)),
                Color = new Vector4F(
                    GetFloat(values, "ColorR", 0.3f),
                    GetFloat(values, "ColorG", 0.62f),
                    GetFloat(values, "ColorB", 0.92f),
                    GetFloat(values, "ColorA", 1f)),
                CornerRadius = GetFloat(values, "CornerRadius", 0f),
                PhysicsEnabled = GetBool(values, "PhysicsEnabled", false),
                Static = GetBool(values, "Static", false),
                IsTrigger = GetBool(values, "IsTrigger", false),
                Density = EngineMathF.Max(0.0001f, GetFloat(values, "Density", 1f)),
                FixedRotation = GetBool(values, "FixedRotation", false),
                Velocity = new Vector2F(GetFloat(values, "VelX", 0f), GetFloat(values, "VelY", 0f)),
                AngularVelocity = GetFloat(values, "AngularVelocity", 0f),
                GravityScale = GetFloat(values, "GravityScale", 1f),
                Restitution = GetFloat(values, "Restitution", 0.25f),
                Friction = GetFloat(values, "Friction", 0.5f),
                CollisionCategories = (uint) GetInt(values, "CollisionCategories", 0x7FFFFFFF) & 0x7FFFFFFFu,
                CollisionMask = (uint) GetInt(values, "CollisionMask", 0x7FFFFFFF) & 0x7FFFFFFFu,
                CollisionGroup = GetInt(values, "CollisionGroup", 0),
                Tag = GetString(values, "Tag", "Untagged"),
                Icon = parsedIcon,
                IconColor = GetString(values, "IconColor", string.Empty),
                TexturePath = GetString(values, "TexturePath", string.Empty),
                SpriteColumns = EngineMath.Max(1, GetInt(values, "SpriteColumns", 1)),
                SpriteRows = EngineMath.Max(1, GetInt(values, "SpriteRows", 1)),
                SpriteFrame = EngineMath.Max(0, GetInt(values, "SpriteFrame", 0)),
                FlipX = GetBool(values, "FlipX", false),
                FlipY = GetBool(values, "FlipY", false),
                LineThickness = GetFloat(values, "LineThickness", 4f),
                PolygonSides = EngineMath.Clamp(GetInt(values, "PolygonSides", 6), 3, 64),
                Text = GetString(values, "Text", "Text"),
                FontSize = GetFloat(values, "FontSize", 24f),
                AnimationClipId = GetInt(values, "AnimationClipId", 0),
                AnimationAutoPlay = GetBool(values, "AnimationAutoPlay", true),
                AnimationSpeed = GetFloat(values, "AnimationSpeed", 1f),
                AudioClipId = GetInt(values, "AudioClipId", 0),
                AudioEnabled = GetBool(values, "AudioEnabled", true),
                AudioSpatial = GetBool(values, "AudioSpatial", false),
                AudioPlayOnStart = GetBool(values, "AudioPlayOnStart", false),
                AudioVolume = EngineMath.Clamp(GetFloat(values, "AudioVolume", 1f), 0f, 1f),
                AudioMaxDistance = EngineMathF.Max(1f, GetFloat(values, "AudioMaxDistance", 600f)),
                Behaviors = new List<SceneBehavior>(),
                NodeGraph = null,
                Scripts = new List<SceneScriptAttachment>(),
                CustomComponents = new List<SceneCustomComponent>()
            };

            if (values.TryGetValue("Behaviors", out string behaviorsRaw) && !string.IsNullOrWhiteSpace(behaviorsRaw))
            {
                List<string> behaviorJson = SplitObjectArray(behaviorsRaw);
                for (int i = 0; i < behaviorJson.Count; i++)
                {
                    sceneObject.Behaviors.Add(DeserializeBehavior(behaviorJson[i]));
                }
            }

            if (values.TryGetValue("Scripts", out string scriptsRaw) && !string.IsNullOrWhiteSpace(scriptsRaw))
            {
                List<string> scriptJson = SplitObjectArray(scriptsRaw);
                for (int i = 0; i < scriptJson.Count; i++)
                {
                    SceneScriptAttachment attachment = DeserializeScriptAttachment(scriptJson[i]);
                    if (!string.IsNullOrWhiteSpace(attachment.TypeId))
                    {
                        sceneObject.Scripts.Add(attachment);
                    }
                }
            }

            if (values.TryGetValue("CustomComponents", out string customComponentsRaw) &&
                !string.IsNullOrWhiteSpace(customComponentsRaw))
            {
                HashSet<int> usedLocalIds = new HashSet<int>();
                List<string> customJson = SplitObjectArray(customComponentsRaw);
                for (int i = 0; i < customJson.Count; i++)
                {
                    SceneCustomComponent component = DeserializeCustomComponent(customJson[i], usedLocalIds);
                    if (component != null && !sceneObject.HasCustomComponent(component.Name))
                    {
                        sceneObject.CustomComponents.Add(component);
                    }
                }
            }

            if (values.TryGetValue("NodeGraph", out string nodeGraphRaw) && !string.IsNullOrWhiteSpace(nodeGraphRaw))
            {
                sceneObject.NodeGraph = DeserializeNodeGraph(nodeGraphRaw);
            }

            if (values.TryGetValue("Components", out string componentsRaw))
            {
                sceneObject.Components = ParseComponentNames(componentsRaw);
            }
            else
            {
                sceneObject.RefreshDefaultComponents();
            }

            return sceneObject;
        }


        /// <summary>
        /// Serializes the component names using the specified components
        /// </summary>
        /// <param name="components">The components</param>
        /// <returns>The string</returns>
        private static string SerializeComponentNames(List<SceneComponentKind> components)
        {
            if (components == null || components.Count == 0)
            {
                return string.Empty;
            }

            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < components.Count; i++)
            {
                SceneComponentKind kind = components[i];
                if (!Enum.IsDefined(kind))
                {
                    continue;
                }

                if (builder.Length > 0)
                {
                    builder.Append(',');
                }

                builder.Append(kind.ToString());
            }

            return builder.ToString();
        }

        /// <summary>
        /// Parses the component names using the specified raw
        /// </summary>
        /// <param name="raw">The raw</param>
        /// <returns>The components</returns>
        private static List<SceneComponentKind> ParseComponentNames(string raw)
        {
            List<SceneComponentKind> components = new List<SceneComponentKind>();
            if (string.IsNullOrWhiteSpace(raw))
            {
                return components;
            }

            string[] parts = raw.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                if (part.Length == 0 || !Enum.TryParse(part, true, out SceneComponentKind kind) ||
                    !Enum.IsDefined(kind) || components.Contains(kind))
                {
                    continue;
                }

                components.Add(kind);
            }

            return components;
        }

        /// <summary>
        /// Serializes the node graph using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="graph">The graph</param>
        private static void SerializeNodeGraph(StringBuilder builder, SceneNodeGraph graph)
        {
            builder.Append('{');
            bool first = true;
            AppendString(builder, ref first, "Name", graph.Name);
            AppendBool(builder, ref first, "Enabled", graph.Enabled);
            AppendInt(builder, ref first, "NextNodeId", graph.NextNodeId);
            AppendInt(builder, ref first, "NextLinkId", graph.NextLinkId);
            AppendName(builder, ref first, "Nodes");
            builder.Append('[');
            if (graph.Nodes != null)
            {
                for (int i = 0; i < graph.Nodes.Count; i++)
                {
                    if (i > 0)
                    {
                        builder.Append(',');
                    }

                    SerializeGraphNode(builder, graph.Nodes[i]);
                }
            }

            builder.Append(']');
            AppendName(builder, ref first, "Links");
            builder.Append('[');
            if (graph.Links != null)
            {
                for (int i = 0; i < graph.Links.Count; i++)
                {
                    if (i > 0)
                    {
                        builder.Append(',');
                    }

                    SerializeGraphLink(builder, graph.Links[i]);
                }
            }

            builder.Append("]}");
        }

        /// <summary>
        /// Serializes the graph node using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="node">The node</param>
        private static void SerializeGraphNode(StringBuilder builder, SceneGraphNode node)
        {
            builder.Append('{');
            bool first = true;
            AppendInt(builder, ref first, "Id", node.Id);
            AppendString(builder, ref first, "Kind", node.Kind.ToString());
            AppendString(builder, ref first, "Title", node.Title);
            AppendFloat(builder, ref first, "PosX", node.Position.X);
            AppendFloat(builder, ref first, "PosY", node.Position.Y);
            AppendBool(builder, ref first, "Enabled", node.Enabled);
            AppendString(builder, ref first, "ActionKind", node.ActionKind.ToString());
            AppendInt(builder, ref first, "TargetObjectId", node.TargetObjectId);
            AppendInt(builder, ref first, "ClipId", node.ClipId);
            AppendFloat(builder, ref first, "ValueX", node.Value.X);
            AppendFloat(builder, ref first, "ValueY", node.Value.Y);
            AppendBool(builder, ref first, "BoolValue", node.BoolValue);
            AppendString(builder, ref first, "InputEvent", node.InputEvent.ToString());
            AppendString(builder, ref first, "Condition", node.Condition.ToString());
            AppendFloat(builder, ref first, "DelaySeconds", node.DelaySeconds);
            AppendString(builder, ref first, "Message", node.Message);
            builder.Append('}');
        }

        /// <summary>
        /// Serializes the graph link using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="link">The link</param>
        private static void SerializeGraphLink(StringBuilder builder, SceneGraphLink link)
        {
            builder.Append('{');
            bool first = true;
            AppendInt(builder, ref first, "Id", link.Id);
            AppendInt(builder, ref first, "FromNodeId", link.FromNodeId);
            AppendInt(builder, ref first, "FromPin", link.FromPin);
            AppendInt(builder, ref first, "ToNodeId", link.ToNodeId);
            AppendInt(builder, ref first, "ToPin", link.ToPin);
            builder.Append('}');
        }

        /// <summary>
        /// Deserializes the node graph using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The graph</returns>
        private static SceneNodeGraph DeserializeNodeGraph(string json)
        {
            Dictionary<string, string> values = JsonNativeAot.ParseJsonToDictionary(json);
            SceneNodeGraph graph = new SceneNodeGraph
            {
                Name = GetString(values, "Name", "Node Graph"),
                Enabled = GetBool(values, "Enabled", true),
                NextNodeId = EngineMath.Max(1, GetInt(values, "NextNodeId", 1)),
                NextLinkId = EngineMath.Max(1, GetInt(values, "NextLinkId", 1)),
                Nodes = new List<SceneGraphNode>(),
                Links = new List<SceneGraphLink>()
            };

            if (values.TryGetValue("Nodes", out string nodesRaw) && !string.IsNullOrWhiteSpace(nodesRaw))
            {
                List<string> nodeJson = SplitObjectArray(nodesRaw);
                for (int i = 0; i < nodeJson.Count; i++)
                {
                    SceneGraphNode node = DeserializeGraphNode(nodeJson[i]);
                    graph.Nodes.Add(node);
                    if (node.Id >= graph.NextNodeId)
                    {
                        graph.NextNodeId = node.Id + 1;
                    }
                }
            }

            if (values.TryGetValue("Links", out string linksRaw) && !string.IsNullOrWhiteSpace(linksRaw))
            {
                List<string> linkJson = SplitObjectArray(linksRaw);
                for (int i = 0; i < linkJson.Count; i++)
                {
                    SceneGraphLink link = DeserializeGraphLink(linkJson[i]);
                    graph.Links.Add(link);
                    if (link.Id >= graph.NextLinkId)
                    {
                        graph.NextLinkId = link.Id + 1;
                    }
                }
            }

            return graph;
        }

        /// <summary>
        /// Deserializes the graph node using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The scene graph node</returns>
        private static SceneGraphNode DeserializeGraphNode(string json)
        {
            Dictionary<string, string> values = JsonNativeAot.ParseJsonToDictionary(json);
            SceneNodeKind kind = SceneNodeKind.EventStart;
            Enum.TryParse(GetString(values, "Kind", "EventStart"), true, out kind);
            SceneActionKind actionKind = SceneActionKind.PlayAudio;
            Enum.TryParse(GetString(values, "ActionKind", "PlayAudio"), true, out actionKind);
            SceneNodeInputEvent inputEvent = SceneNodeInputEvent.Action;
            Enum.TryParse(GetString(values, "InputEvent", "Action"), true, out inputEvent);
            SceneNodeConditionKind condition = SceneNodeConditionKind.InputAction;
            Enum.TryParse(GetString(values, "Condition", "InputAction"), true, out condition);

            return new SceneGraphNode
            {
                Id = GetInt(values, "Id", 0),
                Kind = kind,
                Title = GetString(values, "Title", string.Empty),
                Position = new Vector2F(GetFloat(values, "PosX", 0f), GetFloat(values, "PosY", 0f)),
                Enabled = GetBool(values, "Enabled", true),
                ActionKind = actionKind,
                TargetObjectId = GetInt(values, "TargetObjectId", 0),
                ClipId = GetInt(values, "ClipId", 0),
                Value = new Vector2F(GetFloat(values, "ValueX", 0f), GetFloat(values, "ValueY", 0f)),
                BoolValue = GetBool(values, "BoolValue", true),
                InputEvent = inputEvent,
                Condition = condition,
                DelaySeconds = EngineMathF.Max(0.01f, GetFloat(values, "DelaySeconds", 1f)),
                Message = GetString(values, "Message", "Node Script")
            };
        }

        /// <summary>
        /// Deserializes the graph link using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The scene graph link</returns>
        private static SceneGraphLink DeserializeGraphLink(string json)
        {
            Dictionary<string, string> values = JsonNativeAot.ParseJsonToDictionary(json);
            return new SceneGraphLink
            {
                Id = GetInt(values, "Id", 0),
                FromNodeId = GetInt(values, "FromNodeId", 0),
                FromPin = GetInt(values, "FromPin", 0),
                ToNodeId = GetInt(values, "ToNodeId", 0),
                ToPin = GetInt(values, "ToPin", 0)
            };
        }

        /// <summary>
        /// Serializes the joint using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="sceneJoint">The scene joint</param>
        private static void SerializeJoint(StringBuilder builder, SceneJoint sceneJoint)
        {
            builder.Append('{');
            bool first = true;
            AppendInt(builder, ref first, "Id", sceneJoint.Id);
            AppendString(builder, ref first, "Name", sceneJoint.Name);
            AppendString(builder, ref first, "Kind", sceneJoint.Kind.ToString());
            AppendInt(builder, ref first, "BodyAId", sceneJoint.BodyAId);
            AppendInt(builder, ref first, "BodyBId", sceneJoint.BodyBId);
            AppendBool(builder, ref first, "Enabled", sceneJoint.Enabled);
            AppendBool(builder, ref first, "CollideConnected", sceneJoint.CollideConnected);
            AppendFloat(builder, ref first, "AnchorAX", sceneJoint.AnchorA.X);
            AppendFloat(builder, ref first, "AnchorAY", sceneJoint.AnchorA.Y);
            AppendFloat(builder, ref first, "AnchorBX", sceneJoint.AnchorB.X);
            AppendFloat(builder, ref first, "AnchorBY", sceneJoint.AnchorB.Y);
            AppendFloat(builder, ref first, "Frequency", sceneJoint.Frequency);
            AppendFloat(builder, ref first, "DampingRatio", sceneJoint.DampingRatio);
            AppendBool(builder, ref first, "MotorEnabled", sceneJoint.MotorEnabled);
            AppendFloat(builder, ref first, "MotorSpeed", sceneJoint.MotorSpeed);
            AppendFloat(builder, ref first, "MaxMotorTorque", sceneJoint.MaxMotorTorque);
            builder.Append('}');
        }

        /// <summary>
        /// Deserializes the joint using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The scene joint</returns>
        private static SceneJoint DeserializeJoint(string json)
        {
            Dictionary<string, string> values = JsonNativeAot.ParseJsonToDictionary(json);
            SceneJointKind kind = SceneJointKind.Distance;
            if (values.TryGetValue("Kind", out string kindValue) &&
                Enum.TryParse(kindValue, true, out SceneJointKind parsedKind))
            {
                kind = parsedKind;
            }

            return new SceneJoint
            {
                Id = GetInt(values, "Id", 0),
                Name = GetString(values, "Name", "Joint"),
                Kind = kind,
                BodyAId = GetInt(values, "BodyAId", 0),
                BodyBId = GetInt(values, "BodyBId", 0),
                Enabled = GetBool(values, "Enabled", true),
                CollideConnected = GetBool(values, "CollideConnected", false),
                AnchorA = new Vector2F(GetFloat(values, "AnchorAX", 0f), GetFloat(values, "AnchorAY", 0f)),
                AnchorB = new Vector2F(GetFloat(values, "AnchorBX", 0f), GetFloat(values, "AnchorBY", 0f)),
                Frequency = GetFloat(values, "Frequency", 0f),
                DampingRatio = GetFloat(values, "DampingRatio", 0.2f),
                MotorEnabled = GetBool(values, "MotorEnabled", false),
                MotorSpeed = GetFloat(values, "MotorSpeed", 90f),
                MaxMotorTorque = GetFloat(values, "MaxMotorTorque", 50f)
            };
        }

        /// <summary>
        /// Serializes the behavior using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="behavior">The behavior</param>
        private static void SerializeBehavior(StringBuilder builder, SceneBehavior behavior)
        {
            builder.Append('{');
            bool first = true;
            AppendString(builder, ref first, "Name", behavior.Name);
            AppendString(builder, ref first, "Kind", behavior.Kind.ToString());
            AppendBool(builder, ref first, "Enabled", behavior.Enabled);
            AppendFloat(builder, ref first, "Speed", behavior.Speed);
            AppendFloat(builder, ref first, "JumpSpeed", behavior.JumpSpeed);
            AppendFloat(builder, ref first, "Range", behavior.Range);
            AppendFloat(builder, ref first, "Frequency", behavior.Frequency);
            AppendInt(builder, ref first, "TargetObjectId", behavior.TargetObjectId);
            AppendName(builder, ref first, "Actions");
            builder.Append('[');
            if (behavior.Actions != null)
            {
                bool firstAction = true;
                for (int i = 0; i < behavior.Actions.Count; i++)
                {
                    if (behavior.Actions[i] == null)
                    {
                        continue;
                    }

                    if (!firstAction)
                    {
                        builder.Append(',');
                    }

                    firstAction = false;
                    SerializeAction(builder, behavior.Actions[i]);
                }
            }

            builder.Append("]}");
        }

        /// <summary>
        /// Deserializes the behavior using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The behavior</returns>
        private static SceneBehavior DeserializeBehavior(string json)
        {
            Dictionary<string, string> values = JsonNativeAot.ParseJsonToDictionary(json);
            SceneBehaviorKind kind = SceneBehaviorKind.PlayerController;
            if (values.TryGetValue("Kind", out string kindValue) &&
                Enum.TryParse(kindValue, true, out SceneBehaviorKind parsedKind))
            {
                kind = parsedKind;
            }

            SceneBehavior behavior = new SceneBehavior
            {
                Name = GetString(values, "Name", "Behavior"),
                Kind = kind,
                Enabled = GetBool(values, "Enabled", true),
                Speed = GetFloat(values, "Speed", 150f),
                JumpSpeed = GetFloat(values, "JumpSpeed", 420f),
                Range = GetFloat(values, "Range", 100f),
                Frequency = GetFloat(values, "Frequency", 1f),
                TargetObjectId = GetInt(values, "TargetObjectId", 0),
                Actions = new List<SceneAction>()
            };
            if (values.TryGetValue("Actions", out string actionsRaw) && !string.IsNullOrWhiteSpace(actionsRaw))
            {
                List<string> actionJson = SplitObjectArray(actionsRaw);
                for (int i = 0; i < actionJson.Count; i++)
                {
                    behavior.Actions.Add(DeserializeAction(actionJson[i]));
                }
            }

            return behavior;
        }

        /// <summary>
        /// Serializes the action using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="action">The action</param>
        private static void SerializeAction(StringBuilder builder, SceneAction action)
        {
            builder.Append('{');
            bool first = true;
            AppendString(builder, ref first, "Kind", action.Kind.ToString());
            AppendInt(builder, ref first, "TargetObjectId", action.TargetObjectId);
            AppendInt(builder, ref first, "ClipId", action.ClipId);
            AppendFloat(builder, ref first, "ValueX", action.Value.X);
            AppendFloat(builder, ref first, "ValueY", action.Value.Y);
            AppendBool(builder, ref first, "BoolValue", action.BoolValue);
            builder.Append('}');
        }

        /// <summary>
        /// Deserializes the action using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The scene action</returns>
        private static SceneAction DeserializeAction(string json)
        {
            Dictionary<string, string> values = JsonNativeAot.ParseJsonToDictionary(json);
            SceneActionKind kind = SceneActionKind.PlayAudio;
            if (values.TryGetValue("Kind", out string kindValue) &&
                Enum.TryParse(kindValue, true, out SceneActionKind parsedKind))
            {
                kind = parsedKind;
            }

            return new SceneAction
            {
                Kind = kind,
                TargetObjectId = GetInt(values, "TargetObjectId", 0),
                ClipId = GetInt(values, "ClipId", 0),
                Value = new Vector2F(GetFloat(values, "ValueX", 0f), GetFloat(values, "ValueY", 0f)),
                BoolValue = GetBool(values, "BoolValue", true)
            };
        }

        /// <summary>
        /// Serializes the animation clip using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="clip">The clip</param>
        private static void SerializeAnimationClip(StringBuilder builder, SceneAnimationClip clip)
        {
            builder.Append('{');
            bool first = true;
            AppendInt(builder, ref first, "Id", clip.Id);
            AppendString(builder, ref first, "Name", clip.Name);
            AppendName(builder, ref first, "Frames");
            builder.Append('[');
            if (clip.Frames != null)
            {
                for (int i = 0; i < clip.Frames.Count; i++)
                {
                    if (i > 0)
                    {
                        builder.Append(',');
                    }

                    builder.Append(clip.Frames[i].ToString(CultureInfo.InvariantCulture));
                }
            }

            builder.Append(']');
            AppendFloat(builder, ref first, "FramesPerSecond", clip.FramesPerSecond);
            AppendBool(builder, ref first, "Loop", clip.Loop);
            AppendName(builder, ref first, "Events");
            builder.Append('[');
            if (clip.Events != null)
            {
                for (int i = 0; i < clip.Events.Count; i++)
                {
                    if (i > 0)
                    {
                        builder.Append(',');
                    }

                    SerializeAnimationEvent(builder, clip.Events[i]);
                }
            }

            builder.Append("]}");
        }

        /// <summary>
        /// Serializes the animation event using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="animationEvent">The animation event</param>
        private static void SerializeAnimationEvent(StringBuilder builder, SceneAnimationEvent animationEvent)
        {
            builder.Append('{');
            bool first = true;
            AppendInt(builder, ref first, "Frame", animationEvent.Frame);
            AppendString(builder, ref first, "Name", animationEvent.Name);
            AppendInt(builder, ref first, "AudioClipId", animationEvent.AudioClipId);
            builder.Append('}');
        }

        /// <summary>
        /// Deserializes the animation clip using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The clip</returns>
        private static SceneAnimationClip DeserializeAnimationClip(string json)
        {
            Dictionary<string, string> values = JsonNativeAot.ParseJsonToDictionary(json);
            SceneAnimationClip clip = new SceneAnimationClip
            {
                Id = GetInt(values, "Id", 0),
                Name = GetString(values, "Name", "Animation"),
                FramesPerSecond = EngineMathF.Max(0.001f, GetFloat(values, "FramesPerSecond", 8f)),
                Loop = GetBool(values, "Loop", true),
                Frames = new List<int>(),
                Events = new List<SceneAnimationEvent>()
            };
            if (values.TryGetValue("Frames", out string framesRaw))
            {
                ParseIntArray(framesRaw, clip.Frames);
            }

            if (values.TryGetValue("Events", out string eventsRaw) && !string.IsNullOrWhiteSpace(eventsRaw))
            {
                List<string> eventJson = SplitObjectArray(eventsRaw);
                for (int i = 0; i < eventJson.Count; i++)
                {
                    clip.Events.Add(DeserializeAnimationEvent(eventJson[i]));
                }
            }

            if (clip.Frames.Count == 0)
            {
                clip.Frames.Add(0);
            }

            return clip;
        }

        /// <summary>
        /// Deserializes the animation event using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The scene animation event</returns>
        private static SceneAnimationEvent DeserializeAnimationEvent(string json)
        {
            Dictionary<string, string> values = JsonNativeAot.ParseJsonToDictionary(json);
            return new SceneAnimationEvent
            {
                Frame = EngineMath.Max(0, GetInt(values, "Frame", 0)),
                Name = GetString(values, "Name", "Event"),
                AudioClipId = EngineMath.Max(0, GetInt(values, "AudioClipId", 0))
            };
        }

        /// <summary>
        /// Serializes the audio clip using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="clip">The clip</param>
        private static void SerializeAudioClip(StringBuilder builder, SceneAudioClip clip)
        {
            builder.Append('{');
            bool first = true;
            AppendInt(builder, ref first, "Id", clip.Id);
            AppendString(builder, ref first, "Name", clip.Name);
            AppendString(builder, ref first, "Resource", clip.Resource);
            AppendString(builder, ref first, "Bus", clip.Bus.ToString());
            AppendBool(builder, ref first, "Loop", clip.Loop);
            AppendFloat(builder, ref first, "BaseVolume", clip.BaseVolume);
            AppendFloat(builder, ref first, "CooldownSeconds", clip.CooldownSeconds);
            AppendInt(builder, ref first, "MaxInstances", clip.MaxInstances);
            AppendInt(builder, ref first, "Priority", clip.Priority);
            builder.Append('}');
        }

        /// <summary>
        /// Deserializes the audio clip using the specified json
        /// </summary>
        /// <param name="json">The json</param>
        /// <returns>The scene audio clip</returns>
        private static SceneAudioClip DeserializeAudioClip(string json)
        {
            Dictionary<string, string> values = JsonNativeAot.ParseJsonToDictionary(json);
            Alis.Core.Audio.AudioBus bus = Alis.Core.Audio.AudioBus.Effects;
            if (values.TryGetValue("Bus", out string busValue) &&
                Enum.TryParse(busValue, true, out Alis.Core.Audio.AudioBus parsedBus))
            {
                bus = parsedBus;
            }

            return new SceneAudioClip
            {
                Id = GetInt(values, "Id", 0),
                Name = GetString(values, "Name", "Audio Clip"),
                Resource = GetString(values, "Resource", string.Empty),
                Bus = bus,
                Loop = GetBool(values, "Loop", false),
                BaseVolume = EngineMath.Clamp(GetFloat(values, "BaseVolume", 1f), 0f, 1f),
                CooldownSeconds = EngineMathF.Max(0f, GetFloat(values, "CooldownSeconds", 0f)),
                MaxInstances = EngineMath.Max(1, GetInt(values, "MaxInstances", 4)),
                Priority = GetInt(values, "Priority", 0)
            };
        }

        /// <summary>
        /// Parses the int array using the specified raw
        /// </summary>
        /// <param name="raw">The raw</param>
        /// <param name="result">The result</param>
        private static void ParseIntArray(string raw, List<int> result)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return;
            }

            string text = raw.Trim();
            int open = text.IndexOf('[');
            int close = text.LastIndexOf(']');
            if (open < 0 || close <= open)
            {
                return;
            }

            string inner = text.Substring(open + 1, close - open - 1);
            string[] parts = inner.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                if (part.Length > 0 &&
                    int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
                {
                    result.Add(value);
                }
            }
        }

        /// <summary>
        /// Splits the object array using the specified raw
        /// </summary>
        /// <param name="raw">The raw</param>
        /// <returns>The result</returns>
        private static List<string> SplitObjectArray(string raw)
        {
            List<string> result = new List<string>();
            string text = raw.Trim();
            int open = text.IndexOf('[');
            int close = text.LastIndexOf(']');
            if (open < 0 || close <= open)
            {
                return result;
            }

            text = text.Substring(open + 1, close - open - 1);
            int depth = 0;
            int objectStart = -1;
            bool inString = false;
            bool escaped = false;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (inString)
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (c == '\\')
                    {
                        escaped = true;
                    }
                    else if (c == '"')
                    {
                        inString = false;
                    }

                    continue;
                }

                if (c == '"')
                {
                    inString = true;
                }
                else if (c == '{')
                {
                    if (depth == 0)
                    {
                        objectStart = i;
                    }

                    depth++;
                }
                else if (c == '}')
                {
                    if (depth > 0)
                    {
                        depth--;
                        if (depth == 0 && objectStart >= 0)
                        {
                            result.Add(text.Substring(objectStart, i - objectStart + 1));
                            objectStart = -1;
                        }
                    }
                }
                else if (c == '[')
                {
                    depth++;
                }
                else if (c == ']' && depth > 0)
                {
                    depth--;
                }
            }

            return result;
        }

        /// <summary>
        /// Appends the name using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        private static void AppendName(StringBuilder builder, ref bool first, string name)
        {
            if (!first)
            {
                builder.Append(',');
            }

            first = false;
            builder.Append('"').Append(name).Append("\":");
        }

        /// <summary>
        /// Appends the string using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendString(StringBuilder builder, ref bool first, string name, string value)
        {
            AppendName(builder, ref first, name);
            builder.Append('"');
            AppendEscaped(builder, value ?? string.Empty);
            builder.Append('"');
        }

        /// <summary>
        /// Appends the float using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendFloat(StringBuilder builder, ref bool first, string name, float value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Appends the int using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendInt(StringBuilder builder, ref bool first, string name, int value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Appends the bool using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="first">The first</param>
        /// <param name="name">The name</param>
        /// <param name="value">The value</param>
        private static void AppendBool(StringBuilder builder, ref bool first, string name, bool value)
        {
            AppendName(builder, ref first, name);
            builder.Append(value ? "true" : "false");
        }

        /// <summary>
        /// Appends the escaped using the specified builder
        /// </summary>
        /// <param name="builder">The builder</param>
        /// <param name="value">The value</param>
        private static void AppendEscaped(StringBuilder builder, string value)
        {
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '\\': builder.Append("\\\\"); break;
                    case '"': builder.Append("\\\""); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    default:
                        if (c < 32)
                        {
                            builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            builder.Append(c);
                        }

                        break;
                }
            }
        }

        /// <summary>
        /// Gets the string using the specified values
        /// </summary>
        /// <param name="values">The values</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The string</returns>
        private static string GetString(Dictionary<string, string> values, string key, string fallback) =>
            values.TryGetValue(key, out string value) && value != null ? value : fallback;

        /// <summary>
        /// Gets the float using the specified values
        /// </summary>
        /// <param name="values">The values</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The fallback</returns>
        private static float GetFloat(Dictionary<string, string> values, string key, float fallback)
        {
            if (values.TryGetValue(key, out string value) &&
                float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
            {
                return parsed;
            }

            return fallback;
        }

        /// <summary>
        /// Gets the int using the specified values
        /// </summary>
        /// <param name="values">The values</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The fallback</returns>
        private static int GetInt(Dictionary<string, string> values, string key, int fallback)
        {
            if (values.TryGetValue(key, out string value) &&
                int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                return parsed;
            }

            return fallback;
        }

        /// <summary>
        /// Gets the bool using the specified values
        /// </summary>
        /// <param name="values">The values</param>
        /// <param name="key">The key</param>
        /// <param name="fallback">The fallback</param>
        /// <returns>The fallback</returns>
        private static bool GetBool(Dictionary<string, string> values, string key, bool fallback)
        {
            if (values.TryGetValue(key, out string value) &&
                bool.TryParse(value, out bool parsed))
            {
                return parsed;
            }

            return fallback;
        }
    }
}
