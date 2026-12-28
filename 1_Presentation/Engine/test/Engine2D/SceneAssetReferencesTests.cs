using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Engine2D;
using Alis.Core.Audio;
using Xunit;

namespace Alis.App.Engine.Test.Engine2D
{
    /// <summary>Tests for scene asset reference scanning and safe unused-asset cleanup helpers.</summary>
    public class SceneAssetReferencesTests
    {
        /// <summary>
        /// Tests that matches reference normalizes slashes prefix and bare file names
        /// </summary>
        [Fact]
        public void MatchesReference_NormalizesSlashesPrefixAndBareFileNames()
        {
            Assert.True(SceneAssetReferences.MatchesReference("Sprites\\Hero.png", "Sprites/Hero.png"));
            Assert.True(SceneAssetReferences.MatchesReference("/Assets/Sprites/Hero.png", "Sprites/Hero.png"));
            Assert.True(SceneAssetReferences.MatchesReference("Hero.png", "Sprites/Hero.png"));
            Assert.True(SceneAssetReferences.MatchesReference("./Sprites/Hero.png", "Assets/Sprites/Hero.png"));
            Assert.True(SceneAssetReferences.MatchesReference("sprites/hero.PNG", "Sprites/Hero.png"));
            Assert.False(SceneAssetReferences.MatchesReference("Sprites/Other.png", "Sprites/Hero.png"));
            Assert.False(SceneAssetReferences.MatchesReference("", "Sprites/Hero.png"));
            Assert.False(SceneAssetReferences.MatchesReference(null, "Sprites/Hero.png"));
            Assert.False(SceneAssetReferences.MatchesReference("Hero.png", ""));
        }

        /// <summary>
        /// Tests that find objects using asset detects textures and audio clips
        /// </summary>
        [Fact]
        public void FindObjectsUsingAsset_DetectsTexturesAndAudioClips()
        {
            SceneDocument scene = new SceneDocument { Name = "References" };
            scene.AudioClips.Add(new SceneAudioClip
            {
                Id = 1,
                Name = "Step",
                Resource = "Audio/Sfx/step.wav",
                Bus = AudioBus.Effects
            });
            scene.Objects.Add(new SceneObject
            {
                Id = 1, Name = "Hero", TexturePath = "Sprites/Hero.png"
            });
            scene.Objects.Add(new SceneObject
            {
                Id = 2, Name = "Speaker", AudioClipId = 1
            });
            scene.Objects.Add(new SceneObject
            {
                Id = 3, Name = "Other", TexturePath = "Sprites/Other.png"
            });
            List<SceneObject> matches = new List<SceneObject>();
            Assert.Equal(1, SceneAssetReferences.FindObjectsUsingAsset(scene, "Sprites/Hero.png", matches));
            Assert.Equal(1, matches[0].Id);
            Assert.Equal(1, SceneAssetReferences.FindObjectsUsingAsset(scene, "Audio/Sfx/step.wav", matches));
            Assert.Equal(2, matches[0].Id);
            Assert.Equal(0, SceneAssetReferences.FindObjectsUsingAsset(scene, "missing.png", matches));
            Assert.Equal(0, SceneAssetReferences.FindObjectsUsingAsset(null, "x.png", matches));
            Assert.Throws<ArgumentNullException>(() => SceneAssetReferences.FindObjectsUsingAsset(scene, "x.png", null));

            List<string> references = new List<string>();
            SceneAssetReferences.CollectReferences(scene, references);
            Assert.Contains("Sprites/Hero.png", references);
            Assert.Contains("Sprites/Other.png", references);
            Assert.Contains("Audio/Sfx/step.wav", references);
            Assert.Throws<ArgumentNullException>(() => SceneAssetReferences.CollectReferences(scene, null));
        }

        /// <summary>
        /// Tests that find unused assets scans only project assets and deletes safely
        /// </summary>
        [Fact]
        public void FindUnusedAssets_ScansOnlyProjectAssetsAndDeletesSafely()
        {
            string root = Path.Combine(Path.GetTempPath(), "alis_refs_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "Assets", "Sprites"));
            Directory.CreateDirectory(Path.Combine(root, "Assets", "Scenes"));
            string used = Path.Combine(root, "Assets", "Sprites", "used.png");
            string unused = Path.Combine(root, "Assets", "Sprites", "unused.png");
            string sceneFile = Path.Combine(root, "Assets", "Scenes", "main.scene.json");
            string outside = Path.Combine(root, "outside.png");
            File.WriteAllText(used, "used");
            File.WriteAllText(unused, "unused");
            File.WriteAllText(sceneFile, "{}");
            File.WriteAllText(outside, "outside");
            try
            {
                SceneDocument scene = new SceneDocument { Name = "Main" };
                scene.Objects.Add(new SceneObject { Id = 1, TexturePath = "Sprites/used.png" });
                List<string> paths = new List<string>();
                Assert.Equal(1, SceneAssetReferences.FindUnusedAssets(scene, root, paths));
                Assert.Equal(unused, paths[0]);
                Assert.True(File.Exists(used));
                Assert.True(File.Exists(sceneFile));

                // Files outside Assets are ignored even if supplied to the deletion helper.
                Assert.Equal(1, SceneAssetReferences.DeleteAssetFiles(new List<string> { unused, outside, used + ".missing" }));
                Assert.False(File.Exists(unused));
                Assert.True(File.Exists(outside));
                Assert.True(File.Exists(used));
                Assert.Equal(0, SceneAssetReferences.DeleteAssetFiles(null));
                Assert.Throws<ArgumentNullException>(() => SceneAssetReferences.FindUnusedAssets(scene, root, null));

                // Missing project folder or scene returns zero instead of throwing.
                Assert.Equal(0, SceneAssetReferences.FindUnusedAssets(scene, Path.Combine(root, "missing"), paths));
                Assert.Equal(0, SceneAssetReferences.FindUnusedAssets(null, root, paths));
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }
    }
}
