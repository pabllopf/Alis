using Xunit;

namespace Alis.Core.Audio.Test.Players
{
    /// <summary>
    ///     Verifies the module-initialized OpenAL shim exercised BrowserPlayer's context
    ///     initialization failures and native catch paths deterministically.
    /// </summary>
    public class BrowserPlayerOpenAlShimCoverageTests
    {
        /// <summary>
        ///     Asserts every BrowserPlayer OpenAL failure and catch path completed as expected.
        /// </summary>
        [Fact]
        public void OpenAlFailureBranches_Bootstrap_RecordsExpectedBehavior()
        {
            Assert.True(OpenAlShimBootstrap.DeviceFailureObserved);
            Assert.True(OpenAlShimBootstrap.ContextFailureObserved);
            Assert.True(OpenAlShimBootstrap.MakeCurrentFailureObserved);
            Assert.True(OpenAlShimBootstrap.PauseCatchObserved);
            Assert.True(OpenAlShimBootstrap.StopCatchObserved);
            Assert.True(OpenAlShimBootstrap.SetVolumeCatchObserved);
        }
    }
}
