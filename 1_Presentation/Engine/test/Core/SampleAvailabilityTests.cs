using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Entity;
using Alis.App.Engine.Hub.Sections;
using Alis.App.Engine.Menus;
using Alis.Core.Graphic.Platforms;
using Xunit;

namespace Alis.App.Engine.Test.Core
{
    /// <summary>
    ///     Verifies that bundled sample content and sample project shortcuts are exposed only
    ///     by Debug builds while Release builds start with neutral content.
    /// </summary>
    public class SampleAvailabilityTests
    {
        /// <summary>
        /// Tests that embedded sample availability matches build configuration
        /// </summary>
        [Fact]
        public void EmbeddedSampleAvailability_MatchesBuildConfiguration()
        {
            Assert.Equal(EngineBuildInfo.IsDebugBuild, ProjectsSection.IsEmbeddedSampleAvailable);
        }

        /// <summary>
        /// Tests that embedded sample path recognizes browser and desktop locations
        /// </summary>
        [Fact]
        public void EmbeddedSamplePath_RecognizesBrowserAndDesktopLocations()
        {
            Assert.True(ProjectsSection.IsEmbeddedSamplePath("/alis/Engine/sample/alis.app.engine.sample"));
            Assert.True(ProjectsSection.IsEmbeddedSamplePath(
                @"C:\repo\1_Presentation\Engine\sample\alis.app.engine.sample"));
            Assert.True(ProjectsSection.IsEmbeddedSamplePath(
                "/Users/example/repo/1_Presentation/Engine/sample/alis.app.engine.sample/"));
            Assert.False(ProjectsSection.IsEmbeddedSamplePath("/tmp/my-project"));
            Assert.False(ProjectsSection.IsEmbeddedSamplePath(string.Empty));
        }

        /// <summary>
        /// Tests that editor initial scene uses sample only when requested
        /// </summary>
        [Fact]
        public void EditorInitialScene_UsesSampleOnlyWhenRequested()
        {
            SceneDocument sample = EditorState.CreateInitialScene(true);
            Assert.Equal("Sample 2D Scene", sample.Name);
            Assert.NotEmpty(sample.Objects);

            SceneDocument release = EditorState.CreateInitialScene(false);
            Assert.Equal("New Scene", release.Name);
            Assert.Empty(release.Objects);
        }

        /// <summary>
        /// Tests that editor state default scene follows build policy
        /// </summary>
        [Fact]
        public void EditorState_DefaultScene_FollowsBuildPolicy()
        {
            EditorState editor = new EditorState();
            if (EngineBuildInfo.IsDebugBuild)
            {
                Assert.NotEmpty(editor.Scene.Objects);
            }
            else
            {
                Assert.Empty(editor.Scene.Objects);
            }
        }

        /// <summary>
        /// Tests that sample scene menu is only present in debug builds
        /// </summary>
        [Fact]
        public void SampleSceneMenu_IsOnlyPresentInDebugBuilds()
        {
            List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups();
            bool hasSampleMenu = groups.Exists(group =>
                group.Items.Exists(item => item.ActionId == "Load Sample Scene"));
            Assert.Equal(EngineBuildInfo.IsDebugBuild, hasSampleMenu);
        }

        /// <summary>
        /// Tests that open project in editor rejects embedded sample path in release
        /// </summary>
        [Fact]
        public void OpenProjectInEditor_RejectsEmbeddedSamplePathInRelease()
        {
            if (EngineBuildInfo.IsDebugBuild)
            {
                return;
            }

            SpaceWork spaceWork = new SpaceWork();
            string originalName = spaceWork.Project.Name;
            spaceWork.OpenProjectInEditor(new Project("Embedded sample project",
                "/alis/Engine/sample/alis.app.engine.sample", "Embedded", "now", "1.0.0"));
            Assert.Equal(originalName, spaceWork.Project.Name);
            Assert.False(ProjectsSection.IsEmbeddedSamplePath(spaceWork.Project.Path));
        }
    }
}
