using System.Runtime.CompilerServices;
using Alis.App.Engine.Core;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Windows;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    /// The inspector window test class
    /// </summary>
    public class InspectorWindowTest
    {
        /// <summary>
        /// Tests that constructor should set space work
        /// </summary>
        [Fact]
        public void Constructor_ShouldSetSpaceWork()
        {
            SpaceWork spaceWork = (SpaceWork)RuntimeHelpers.GetUninitializedObject(typeof(SpaceWork));
            InspectorWindow window = new InspectorWindow(spaceWork);

            Assert.NotNull(window);
            Assert.Same(spaceWork, window.SpaceWork);
        }

        /// <summary>
        /// Tests that space work property should return set value
        /// </summary>
        [Fact]
        public void SpaceWork_Property_ShouldReturnSetValue()
        {
            SpaceWork spaceWork = (SpaceWork)RuntimeHelpers.GetUninitializedObject(typeof(SpaceWork));
            InspectorWindow window = new InspectorWindow(spaceWork);

            Assert.NotNull(window.SpaceWork);
        }

        /// <summary>
        /// Tests that name window should not be null or empty
        /// </summary>
        [Fact]
        public void NameWindow_ShouldNotBeNullOrEmpty()
        {
            Assert.NotNull(InspectorWindow.NameWindow);
            Assert.NotEmpty(InspectorWindow.NameWindow);
        }

        /// <summary>
        /// Tests that initialize should not throw
        /// </summary>
        [Fact]
        public void Initialize_ShouldNotThrow()
        {
            SpaceWork spaceWork = (SpaceWork)RuntimeHelpers.GetUninitializedObject(typeof(SpaceWork));
            InspectorWindow window = new InspectorWindow(spaceWork);

            window.Initialize();

            Assert.NotNull(window);
        }

        /// <summary>
        /// Tests that start should not throw
        /// </summary>
        [Fact]
        public void Start_ShouldNotThrow()
        {
            SpaceWork spaceWork = (SpaceWork)RuntimeHelpers.GetUninitializedObject(typeof(SpaceWork));
            InspectorWindow window = new InspectorWindow(spaceWork);

            window.Start();

            Assert.NotNull(window);
        }

        /// <summary>Inspector renders attached built-in and custom components with their properties.</summary>
        [NativeImGuiFact]
        public void InspectorWindow_Render_WithCustomComponents_ShowsEditableRows()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWork();
            TestEditorScenes.LoadSampleScene(spaceWork.Editor);
            SceneObject selected = spaceWork.Editor.Scene.Objects[0];
            spaceWork.Editor.SelectObject(selected.Id);
            SceneCustomComponent custom = spaceWork.Editor.AddCustomComponent(selected, "Health");
            Assert.NotNull(custom);
            Assert.True(spaceWork.Editor.AddCustomComponentProperty(selected, custom, "Max", "100"));
            InspectorWindow window = new InspectorWindow(spaceWork);

            ImDrawData drawData = session.RenderWindow(window.Render);

            Assert.True(drawData.Valid != 0);
            Assert.True(drawData.TotalVtxCount > 0);
        }

        /// <summary>The component picker maps Unity-style categories and filters available components by search tokens.</summary>
        [Fact]
        public void ComponentPicker_SearchFiltersByCategoryAndHidesAttachedComponents()
        {
            Assert.Equal("Rendering", InspectorWindow.GetComponentCategoryKey(SceneComponentKind.Renderer));
            Assert.Equal("Physics", InspectorWindow.GetComponentCategoryKey(SceneComponentKind.Physics2D));
            Assert.Equal("Animation", InspectorWindow.GetComponentCategoryKey(SceneComponentKind.Animator));
            Assert.Equal("Audio", InspectorWindow.GetComponentCategoryKey(SceneComponentKind.AudioSource));
            Assert.Equal("Scripts", InspectorWindow.GetComponentCategoryKey(SceneComponentKind.GameplayBehavior));
            Assert.Equal("Scripts", InspectorWindow.GetComponentCategoryKey(SceneComponentKind.NodeScript));

            SceneObject target = new SceneObject { Id = 1, Name = "Picker Target" };
            Assert.Contains(SceneComponentKind.Renderer, InspectorWindow.SearchAvailableComponents("render", target));
            Assert.Contains(SceneComponentKind.Physics2D, InspectorWindow.SearchAvailableComponents("PHYS", target));
            Assert.Contains(SceneComponentKind.Physics2D, InspectorWindow.SearchAvailableComponents("physics 2d", target));
            Assert.Contains(SceneComponentKind.AudioSource, InspectorWindow.SearchAvailableComponents("audio source", target));
            Assert.Contains(SceneComponentKind.GameplayBehavior, InspectorWindow.SearchAvailableComponents("scripts", target));
            Assert.Contains(SceneComponentKind.NodeScript, InspectorWindow.SearchAvailableComponents("node", target));
            Assert.DoesNotContain(SceneComponentKind.Renderer, InspectorWindow.SearchAvailableComponents("audio", target));
            Assert.Empty(InspectorWindow.SearchAvailableComponents("not-a-component", target));

            target.AddComponent(SceneComponentKind.Renderer);
            Assert.Empty(InspectorWindow.SearchAvailableComponents("renderer", target));
            Assert.DoesNotContain(SceneComponentKind.Renderer, InspectorWindow.SearchAvailableComponents("", target));
        }

        /// <summary>The Add Component popup renders category rows, search results and empty search states.</summary>
        [NativeImGuiFact]
        public void InspectorWindow_AddComponentPicker_RendersCategoriesAndSearch()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            TestEditorScenes.LoadSampleScene(spaceWork.Editor);
            SceneObject selected = spaceWork.Editor.Scene.Objects[0];
            selected.Components = new System.Collections.Generic.List<SceneComponentKind>();
            spaceWork.Editor.SelectObject(selected.Id);
            InspectorWindow window = new InspectorWindow(spaceWork);
            window.RequestComponentPickerForTests();

            ImDrawData categoriesData = session.RenderWindow(window.Render);
            Assert.True(categoriesData.Valid != 0);
            Assert.True(categoriesData.TotalVtxCount > 0);

            window.ComponentSearchText = "phys";
            ImDrawData searchData = session.RenderWindow(window.Render);
            Assert.True(searchData.Valid != 0);
            Assert.True(searchData.TotalVtxCount > 0);

            window.ComponentSearchText = "does-not-exist";
            ImDrawData emptySearchData = session.RenderWindow(window.Render);
            Assert.True(emptySearchData.Valid != 0);
            Assert.True(emptySearchData.TotalVtxCount > 0);
        }
    }
}
