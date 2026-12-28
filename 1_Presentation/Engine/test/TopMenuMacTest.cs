using System.Runtime.CompilerServices;
using Alis.App.Engine.Core;
using Alis.App.Engine.Menus;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    /// The top menu mac test class
    /// </summary>
    public class TopMenuMacTest
    {
        /// <summary>
        /// Tests that constructor should set space work
        /// </summary>
        [Fact]
        public void Constructor_ShouldSetSpaceWork()
        {
            SpaceWork spaceWork = (SpaceWork)RuntimeHelpers.GetUninitializedObject(typeof(SpaceWork));
            TopMenuMac menu = new TopMenuMac(spaceWork);

            Assert.NotNull(menu);
            Assert.Same(spaceWork, menu.SpaceWork);
        }

        /// <summary>
        /// Tests that space work property should return set value
        /// </summary>
        [Fact]
        public void SpaceWork_Property_ShouldReturnSetValue()
        {
            SpaceWork spaceWork = (SpaceWork)RuntimeHelpers.GetUninitializedObject(typeof(SpaceWork));
            TopMenuMac menu = new TopMenuMac(spaceWork);

            Assert.NotNull(menu.SpaceWork);
        }

        /// <summary>
        /// Tests that initialize should not throw
        /// </summary>
        [Fact]
        public void Initialize_ShouldNotThrow()
        {
            SpaceWork spaceWork = (SpaceWork)RuntimeHelpers.GetUninitializedObject(typeof(SpaceWork));
            TopMenuMac menu = new TopMenuMac(spaceWork);

            menu.Initialize();

            Assert.NotNull(menu);
        }

        /// <summary>
        /// Tests that start should not throw
        /// </summary>
        [Fact]
        public void Start_ShouldNotThrow()
        {
            SpaceWork spaceWork = (SpaceWork)RuntimeHelpers.GetUninitializedObject(typeof(SpaceWork));
            TopMenuMac menu = new TopMenuMac(spaceWork);

            menu.Start();

            Assert.NotNull(menu);
        }

        /// <summary>
        /// Tests that update should not throw
        /// </summary>
        [Fact]
        public void Update_ShouldNotThrow()
        {
            SpaceWork spaceWork = (SpaceWork)RuntimeHelpers.GetUninitializedObject(typeof(SpaceWork));
            TopMenuMac menu = new TopMenuMac(spaceWork);

            menu.Update();

            Assert.NotNull(menu);
        }

        /// <summary>
        /// Tests that should render in window menu bar uses native menu only on windowed mac os
        /// </summary>
        [Fact]
        public void ShouldRenderInWindowMenuBar_UsesNativeMenuOnlyOnWindowedMacOs()
        {
            Assert.True(TopMenuMac.ShouldRenderInWindowMenuBar(false, false, false));
            Assert.True(TopMenuMac.ShouldRenderInWindowMenuBar(false, true, false));
            Assert.True(TopMenuMac.ShouldRenderInWindowMenuBar(false, true, true));
            Assert.False(TopMenuMac.ShouldRenderInWindowMenuBar(true, true, false));
            Assert.True(TopMenuMac.ShouldRenderInWindowMenuBar(true, true, true));
            Assert.True(TopMenuMac.ShouldRenderInWindowMenuBar(true, false, false));
            Assert.True(TopMenuMac.ShouldRenderInWindowMenuBar(true, false, true));
        }

        /// <summary>
        /// Tests that layout flags fall back to in window menus in mac os fullscreen
        /// </summary>
        [Fact]
        public void LayoutFlags_FallBackToInWindowMenusInMacOsFullscreen()
        {
            SpaceWork spaceWork = (SpaceWork)RuntimeHelpers.GetUninitializedObject(typeof(SpaceWork));
            TopMenuMac menu = new TopMenuMac(spaceWork);
            menu.IsMacOsOverride = () => true;
            menu.NativeMenuInstalledOverride = () => true;
            try
            {
                menu.IsFullscreenOverride = () => false;
                Assert.False(menu.IsMacOsFullscreen);
                Assert.False(menu.ShouldUseInWindowMenuBar);
                Assert.True(menu.UseNativeMacMenuLayout);

                menu.IsFullscreenOverride = () => true;
                Assert.True(menu.IsMacOsFullscreen);
                Assert.True(menu.ShouldUseInWindowMenuBar);
                Assert.False(menu.UseNativeMacMenuLayout);

                menu.IsMacOsOverride = () => false;
                Assert.False(menu.IsMacOsFullscreen);
                Assert.True(menu.ShouldUseInWindowMenuBar);
                Assert.False(menu.UseNativeMacMenuLayout);
            }
            finally
            {
                TopMenuAction.SetSpaceWork(null);
            }
        }

        /// <summary>
        /// Tests that render should not throw
        /// </summary>
        [Fact]
        public void Render_ShouldNotThrow()
        {
            SpaceWork spaceWork = (SpaceWork)RuntimeHelpers.GetUninitializedObject(typeof(SpaceWork));
            TopMenuMac menu = new TopMenuMac(spaceWork);

            menu.Render();

            Assert.NotNull(menu);
        }
    }
}
