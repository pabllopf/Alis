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

            if (scene.WorldSize.X <= 0f || scene.WorldSize.Y <= 0f ||
                !IsFinite(scene.WorldSize.X) || !IsFinite(scene.WorldSize.Y))
            {
                result.Add(SceneValidationSeverity.Error, "World size must be positive and finite.");
            }

            List<SceneObject> objects = scene.Objects;
            if (objects == null)
            {
                result.Add(SceneValidationSeverity.Error, "Scene objects list is null.");
                objects = new List<SceneObject>();
            }

            HashSet<int> objectIds = new HashSet<int>();
            for (int i = 0; i < objects.Count; i++)
            {
                SceneObject obj = objects[i];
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

                List<SceneBehavior> behaviors = obj.Behaviors;
                if (behaviors == null)
                {
                    result.Add(SceneValidationSeverity.Warning, "Object #" + obj.Id + " has a null behavior list.");
                    behaviors = new List<SceneBehavior>();
                }

                for (int b = 0; b < behaviors.Count; b++)
                {
                    SceneBehavior behavior = behaviors[b];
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

                    List<SceneAction> actions = behavior.Actions;
                    if (actions == null)
                    {
                        result.Add(SceneValidationSeverity.Warning,
                            "Object #" + obj.Id + " behavior '" + behavior.Name + "' has a null action list.");
                        actions = new List<SceneAction>();
                    }

                    for (int a = 0; a < actions.Count; a++)
                    {
                        SceneAction action = actions[a];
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
                List<SceneScriptAttachment> scripts = obj.Scripts;
                if (scripts == null)
                {
                    result.Add(SceneValidationSeverity.Warning, "Object #" + obj.Id + " has a null script list.");
                    scripts = new List<SceneScriptAttachment>();
                }

                for (int s = 0; s < scripts.Count; s++)
                {
                    SceneScriptAttachment script = scripts[s];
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
            List<SceneJoint> joints = scene.Joints;
            if (joints == null)
            {
                result.Add(SceneValidationSeverity.Error, "Scene joints list is null.");
                joints = new List<SceneJoint>();
            }

            for (int i = 0; i < joints.Count; i++)
            {
                SceneJoint joint = joints[i];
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
            List<SceneAnimationClip> animationClips = scene.AnimationClips;
            if (animationClips == null)
            {
                result.Add(SceneValidationSeverity.Error, "Scene animation clip list is null.");
                animationClips = new List<SceneAnimationClip>();
            }

            for (int i = 0; i < animationClips.Count; i++)
            {
                SceneAnimationClip clip = animationClips[i];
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
            List<SceneAudioClip> audioClips = scene.AudioClips;
            if (audioClips == null)
            {
                result.Add(SceneValidationSeverity.Error, "Scene audio clip list is null.");
                audioClips = new List<SceneAudioClip>();
            }

            for (int i = 0; i < audioClips.Count; i++)
            {
                SceneAudioClip clip = audioClips[i];
                if (clip == null || clip.Id <= 0 || !audioIds.Add(clip.Id))
                {
                    result.Add(SceneValidationSeverity.Error, "Audio clip has duplicate/invalid id.");
                }
            }

            return result;
        }

        /// <summary>Returns whether a float value is finite.</summary>
        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
