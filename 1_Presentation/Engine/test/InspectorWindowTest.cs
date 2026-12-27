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
    }
}
