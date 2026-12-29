using System.Collections.Generic;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>Severity of a scene validation diagnostic.</summary>
    public enum SceneValidationSeverity
    {
        /// <summary>
        /// The warning scene validation severity
        /// </summary>
        Warning,
        /// <summary>
        /// The error scene validation severity
        /// </summary>
        Error
    }

    /// <summary>A single scene validation diagnostic.</summary>
    public sealed class SceneValidationMessage
    {
        /// <summary>Initializes a validation message.</summary>
        public SceneValidationMessage(SceneValidationSeverity severity, string message)
        {
            Severity = severity;
            Message = message ?? string.Empty;
        }

        /// <summary>Gets the severity.</summary>
        public SceneValidationSeverity Severity { get; }

        /// <summary>Gets the diagnostic text.</summary>
        public string Message { get; }
    }

    /// <summary>Result of validating a scene document before build/run.</summary>
    public sealed class SceneValidationResult
    {
        /// <summary>Gets the diagnostics.</summary>
        public List<SceneValidationMessage> Messages { get; } = new List<SceneValidationMessage>();

        /// <summary>Gets the number of error diagnostics.</summary>
        public int ErrorCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Messages.Count; i++)
                {
                    if (Messages[i].Severity == SceneValidationSeverity.Error)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Gets whether validation passed without errors.</summary>
        public bool IsValid => ErrorCount == 0;

        /// <summary>Adds a diagnostic.</summary>
        public void Add(SceneValidationSeverity severity, string message)
        {
            Messages.Add(new SceneValidationMessage(severity, message));
            EngineDiagnostics.Log(
                severity == SceneValidationSeverity.Error ? Alis.Core.Aspect.Logging.Abstractions.LogLevel.Error :
                Alis.Core.Aspect.Logging.Abstractions.LogLevel.Warning,
                "SceneValidation",
                severity == SceneValidationSeverity.Error ? "SCENE_VALIDATION_ERROR" : "SCENE_VALIDATION_WARNING",
                message);
        }
    }

    /// <summary>Validation rules for scene documents used by CLI build/run and editor diagnostics.</summary>
    public static class SceneValidator
    {
        /// <summary>Validates a scene document and returns structured diagnostics.</summary>
        public static SceneValidationResult Validate(SceneDocument scene)
        {
            SceneValidationResult result = new SceneValidationResult();
            if (scene == null)
            {
                result.Add(SceneValidationSeverity.Error, "Scene is null.");
                return result;
            }

            if (string.IsNullOrWhiteSpace(scene.Name))
            {
                result.Add(SceneValidationSeverity.Warning, "Scene has no display name.");
            }

            if (scene.WorldSize.X <= 0f || scene.WorldSize.Y <= 0f || float.IsNaN(scene.WorldSize.X) ||
                float.IsNaN(scene.WorldSize.Y))
            {
                result.Add(SceneValidationSeverity.Error, "World size must be positive and finite.");
            }

            HashSet<int> objectIds = new HashSet<int>();
            for (int i = 0; i < scene.Objects.Count; i++)
            {
                SceneObject obj = scene.Objects[i];
                if (obj == null)
                {
                    result.Add(SceneValidationSeverity.Error, "Object at index " + i + " is null.");
                    continue;
                }

                if (obj.Id <= 0)
                {
                    result.Add(SceneValidationSeverity.Error, "Object '" + obj.Name + "' has a non-positive id " + obj.Id + ".");
                }
                else if (!objectIds.Add(obj.Id))
                {
                    result.Add(SceneValidationSeverity.Error, "Duplicate object id " + obj.Id + ".");
                }

                if (float.IsNaN(obj.Position.X) || float.IsNaN(obj.Position.Y) || float.IsInfinity(obj.Position.X) ||
                    float.IsInfinity(obj.Position.Y))
                {
                    result.Add(SceneValidationSeverity.Error, "Object #" + obj.Id + " has invalid position.");
                }

                if (obj.ParentId > 0)
                {
                    if (obj.ParentId == obj.Id)
                    {
                        result.Add(SceneValidationSeverity.Error, "Object #" + obj.Id + " is parented to itself.");
                    }
                    else if (scene.FindObject(obj.ParentId) == null)
                    {
                        result.Add(SceneValidationSeverity.Error,
                            "Object #" + obj.Id + " references missing parent " + obj.ParentId + ".");
                    }
                    else if (SceneHierarchy.HasAncestor(scene, scene.FindObject(obj.ParentId), obj.Id))
                    {
                        result.Add(SceneValidationSeverity.Error,
                            "Object #" + obj.Id + " has a cyclic parent hierarchy.");
                    }
                }

                if (obj.AnimationClipId > 0 && scene.FindAnimationClip(obj.AnimationClipId) == null)
                {
                    result.Add(SceneValidationSeverity.Error,
                        "Object #" + obj.Id + " references missing animation clip " + obj.AnimationClipId + ".");
                }

                if (obj.AudioClipId > 0 && scene.FindAudioClip(obj.AudioClipId) == null)
                {
                    result.Add(SceneValidationSeverity.Error,
                        "Object #" + obj.Id + " references missing audio clip " + obj.AudioClipId + ".");
                }

                for (int b = 0; b < obj.Behaviors.Count; b++)
                {
                    SceneBehavior behavior = obj.Behaviors[b];
                    if (behavior == null)
                    {
                        result.Add(SceneValidationSeverity.Error, "Object #" + obj.Id + " has a null behavior.");
                        continue;
                    }

                    if (behavior.TargetObjectId > 0 && scene.FindObject(behavior.TargetObjectId) == null)
                    {
                        result.Add(SceneValidationSeverity.Error,
                            "Object #" + obj.Id + " behavior '" + behavior.Name + "' targets missing object " +
                            behavior.TargetObjectId + ".");
                    }

                    for (int a = 0; a < behavior.Actions.Count; a++)
                    {
                        SceneAction action = behavior.Actions[a];
                        if (action != null && action.TargetObjectId > 0 && scene.FindObject(action.TargetObjectId) == null)
                        {
                            result.Add(SceneValidationSeverity.Error,
                                "Object #" + obj.Id + " action targets missing object " + action.TargetObjectId + ".");
                        }
                    }
                }

                if (obj.NodeGraph != null && !obj.NodeGraph.Validate(out string graphError))
                {
                    result.Add(SceneValidationSeverity.Error,
                        "Object #" + obj.Id + " node graph invalid: " + graphError);
                }

                HashSet<int> scriptIds = new HashSet<int>();
                for (int s = 0; s < obj.Scripts.Count; s++)
                {
                    SceneScriptAttachment script = obj.Scripts[s];
                    if (script == null)
                    {
                        result.Add(SceneValidationSeverity.Error, "Object #" + obj.Id + " has a null script attachment.");
                        continue;
                    }

                    if (script.LocalId <= 0 || !scriptIds.Add(script.LocalId))
                    {
                        result.Add(SceneValidationSeverity.Error,
                            "Object #" + obj.Id + " has duplicate/invalid script local id " + script.LocalId + ".");
                    }

                    if (string.IsNullOrWhiteSpace(script.TypeId))
                    {
                        result.Add(SceneValidationSeverity.Error, "Object #" + obj.Id + " script attachment has empty TypeId.");
                    }
                    else if (SceneScriptRegistry.Shared.Find(script.TypeId) == null)
                    {
                        result.Add(SceneValidationSeverity.Warning,
                            "Object #" + obj.Id + " script type is not registered in this build: " + script.TypeId + ".");
                    }
                }
            }

            if (scene.Camera != null && scene.Camera.FollowObjectId > 0 && scene.FindObject(scene.Camera.FollowObjectId) == null)
            {
                result.Add(SceneValidationSeverity.Error,
                    "Camera follows missing object " + scene.Camera.FollowObjectId + ".");
            }

            HashSet<int> jointIds = new HashSet<int>();
            for (int i = 0; i < scene.Joints.Count; i++)
            {
                SceneJoint joint = scene.Joints[i];
                if (joint == null)
                {
                    result.Add(SceneValidationSeverity.Error, "Joint at index " + i + " is null.");
                    continue;
                }

                if (joint.Id <= 0 || !jointIds.Add(joint.Id))
                {
                    result.Add(SceneValidationSeverity.Error, "Joint has duplicate/invalid id " + joint.Id + ".");
                }

                if (scene.FindObject(joint.BodyAId) == null || scene.FindObject(joint.BodyBId) == null)
                {
                    result.Add(SceneValidationSeverity.Error,
                        "Joint #" + joint.Id + " references a missing body.");
                }
            }

            HashSet<int> clipIds = new HashSet<int>();
            for (int i = 0; i < scene.AnimationClips.Count; i++)
            {
                SceneAnimationClip clip = scene.AnimationClips[i];
                if (clip == null)
                {
                    result.Add(SceneValidationSeverity.Error, "Animation clip at index " + i + " is null.");
                    continue;
                }

                if (clip.Id <= 0 || !clipIds.Add(clip.Id))
                {
                    result.Add(SceneValidationSeverity.Error, "Animation clip has duplicate/invalid id " + clip.Id + ".");
                }

                if (clip.Frames == null || clip.Frames.Count == 0)
                {
                    result.Add(SceneValidationSeverity.Error, "Animation clip #" + clip.Id + " has no frames.");
                }
                else if (clip.FramesPerSecond <= 0f)
                {
                    result.Add(SceneValidationSeverity.Error, "Animation clip #" + clip.Id + " requires a positive FPS.");
                }
            }

            HashSet<int> audioIds = new HashSet<int>();
            for (int i = 0; i < scene.AudioClips.Count; i++)
            {
                SceneAudioClip clip = scene.AudioClips[i];
                if (clip == null || clip.Id <= 0 || !audioIds.Add(clip.Id))
                {
                    result.Add(SceneValidationSeverity.Error, "Audio clip has duplicate/invalid id.");
                }
            }

            return result;
        }
    }
}
