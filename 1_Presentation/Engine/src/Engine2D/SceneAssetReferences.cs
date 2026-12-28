using System;
using System.Collections.Generic;
using System.IO;

namespace Alis.App.Engine.Engine2D
{
    /// <summary>
    ///     Scans scene assets and project folders for menu commands such as Find References
    ///     and Remove Unused Assets. All operations are deterministic and safe on missing or
    ///     browser-hosted folders.
    /// </summary>
    public static class SceneAssetReferences
    {
        /// <summary>Collects every asset path referenced by objects, animation events and audio clips.</summary>
        public static void CollectReferences(SceneDocument scene, List<string> destination)
        {
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            destination.Clear();
            if (scene == null)
            {
                return;
            }

            for (int i = 0; i < scene.Objects.Count; i++)
            {
                SceneObject sceneObject = scene.Objects[i];
                if (sceneObject == null)
                {
                    continue;
                }

                AddReference(destination, sceneObject.TexturePath);
                if (sceneObject.AudioClipId > 0)
                {
                    SceneAudioClip clip = scene.FindAudioClip(sceneObject.AudioClipId);
                    if (clip != null)
                    {
                        AddReference(destination, clip.Resource);
                    }
                }
            }

            for (int i = 0; i < scene.AudioClips.Count; i++)
            {
                SceneAudioClip clip = scene.AudioClips[i];
                if (clip != null)
                {
                    AddReference(destination, clip.Resource);
                }
            }

            for (int i = 0; i < scene.AnimationClips.Count; i++)
            {
                SceneAnimationClip clip = scene.AnimationClips[i];
                if (clip == null || clip.Events == null)
                {
                    continue;
                }

                for (int e = 0; e < clip.Events.Count; e++)
                {
                    SceneAnimationEvent animationEvent = clip.Events[e];
                    if (animationEvent != null && animationEvent.AudioClipId > 0)
                    {
                        SceneAudioClip audioClip = scene.FindAudioClip(animationEvent.AudioClipId);
                        if (audioClip != null)
                        {
                            AddReference(destination, audioClip.Resource);
                        }
                    }
                }
            }
        }

        /// <summary>
        ///     Returns whether an asset reference expression points to the supplied asset path.
        ///     Matching is case-insensitive, treats backslashes as slashes and strips a leading
        ///     Assets/ prefix; a bare file name matches assets with that file name.
        /// </summary>
        public static bool MatchesReference(string reference, string assetPath)
        {
            string left = Normalize(reference);
            string right = Normalize(assetPath);
            if (left.Length == 0 || right.Length == 0)
            {
                return false;
            }

            if (string.Equals(left, right, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string leftName = FileName(left);
            string rightName = FileName(right);
            if (!left.Contains("/") && string.Equals(left, rightName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return !right.Contains("/") && string.Equals(leftName, right, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     Finds scene objects using the supplied asset directly or through an attached clip.
        ///     Returns the number of matches and fills <paramref name="destination" />.
        /// </summary>
        public static int FindObjectsUsingAsset(SceneDocument scene, string assetPath, List<SceneObject> destination)
        {
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            destination.Clear();
            if (scene == null || string.IsNullOrWhiteSpace(assetPath))
            {
                return 0;
            }

            for (int i = 0; i < scene.Objects.Count; i++)
            {
                SceneObject sceneObject = scene.Objects[i];
                if (sceneObject == null)
                {
                    continue;
                }

                bool uses = MatchesReference(sceneObject.TexturePath, assetPath);
                if (!uses && sceneObject.AudioClipId > 0)
                {
                    SceneAudioClip clip = scene.FindAudioClip(sceneObject.AudioClipId);
                    uses = clip != null && MatchesReference(clip.Resource, assetPath);
                }

                if (uses)
                {
                    destination.Add(sceneObject);
                }
            }

            return destination.Count;
        }

        /// <summary>
        ///     Scans the project Assets folder and fills <paramref name="destination" /> with full
        ///     paths of files not referenced by the scene. Scene files and metadata are ignored.
        /// </summary>
        public static int FindUnusedAssets(SceneDocument scene, string projectRoot, List<string> destination)
        {
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            destination.Clear();
            if (scene == null || string.IsNullOrWhiteSpace(projectRoot) || Engine2DPlatform.IsBrowser())
            {
                return 0;
            }

            string assetsRoot;
            try
            {
                assetsRoot = Path.GetFullPath(Path.Combine(projectRoot, "Assets"));
                if (!Directory.Exists(assetsRoot))
                {
                    return 0;
                }
            }
            catch
            {
                return 0;
            }

            List<string> references = new List<string>();
            CollectReferences(scene, references);
            string[] files;
            try
            {
                files = Directory.GetFiles(assetsRoot, "*", SearchOption.AllDirectories);
            }
            catch
            {
                return 0;
            }

            string rootPrefix = assetsRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) +
                                Path.DirectorySeparatorChar;
            for (int i = 0; i < files.Length; i++)
            {
                string file = files[i];
                string fileName = Path.GetFileName(file);
                if (string.IsNullOrEmpty(fileName) || fileName.StartsWith(".", StringComparison.Ordinal) ||
                    fileName.EndsWith(".meta", StringComparison.OrdinalIgnoreCase) ||
                    fileName.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) ||
                    fileName.EndsWith(".scene.json", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string relative = file.Substring(rootPrefix.Length).Replace('\\', '/');
                if (!IsReferenced(relative, references))
                {
                    destination.Add(file);
                }
            }

            destination.Sort(StringComparer.OrdinalIgnoreCase);
            return destination.Count;
        }

        /// <summary>Deletes the supplied asset files, returning how many were removed.</summary>
        public static int DeleteAssetFiles(IReadOnlyList<string> paths)
        {
            if (paths == null)
            {
                return 0;
            }

            int removed = 0;
            for (int i = 0; i < paths.Count; i++)
            {
                string path = paths[i];
                if (string.IsNullOrWhiteSpace(path))
                {
                    continue;
                }

                try
                {
                    string full = Path.GetFullPath(path);
                    string normalized = full.Replace('\\', '/');
                    if (normalized.IndexOf("/Assets/", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    if (File.Exists(full))
                    {
                        File.Delete(full);
                        removed++;
                    }
                }
                catch
                {
                    // Skip files that are locked or already removed.
                }
            }

            return removed;
        }

        /// <summary>
        /// Ises the referenced using the specified relative path
        /// </summary>
        /// <param name="relativePath">The relative path</param>
        /// <param name="references">The references</param>
        /// <returns>The bool</returns>
        private static bool IsReferenced(string relativePath, List<string> references)
        {
            for (int i = 0; i < references.Count; i++)
            {
                if (MatchesReference(references[i], relativePath))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Adds the reference using the specified destination
        /// </summary>
        /// <param name="destination">The destination</param>
        /// <param name="value">The value</param>
        private static void AddReference(List<string> destination, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            string normalized = Normalize(value);
            if (normalized.Length > 0 && !destination.Contains(normalized))
            {
                destination.Add(normalized);
            }
        }

        /// <summary>
        /// Normalizes the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The normalized</returns>
        private static string Normalize(string value)
        {
            string normalized = (value ?? string.Empty).Replace('\\', '/').Trim();
            while (normalized.StartsWith("./", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(2);
            }

            normalized = normalized.TrimStart('/');
            if (normalized.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized.Substring("Assets/".Length);
            }

            return normalized;
        }

        /// <summary>
        /// Files the name using the specified normalized path
        /// </summary>
        /// <param name="normalizedPath">The normalized path</param>
        /// <returns>The string</returns>
        private static string FileName(string normalizedPath)
        {
            int slash = normalizedPath.LastIndexOf('/');
            return slash >= 0 ? normalizedPath.Substring(slash + 1) : normalizedPath;
        }
    }
}
