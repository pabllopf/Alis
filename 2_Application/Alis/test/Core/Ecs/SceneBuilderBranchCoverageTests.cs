using Alis.Builder.Core.Ecs.Entity;
using Alis.Core.Ecs.Systems.Scope;
using Xunit;

namespace Alis.Test.Core.Ecs
{
    /// <summary>
    ///     Covers the null-name fallback branch of <see cref="SceneBuilder.Name" />.
    /// </summary>
    public class SceneBuilderBranchCoverageTests
    {
        /// <summary>
        ///     Verifies assigning a null scene name stores an empty string and returns the builder.
        /// </summary>
        [Fact]
        public void Name_WithNullValue_StoresEmptyNameAndReturnsBuilder()
        {
            Context context = new Context();
            SceneBuilder builder = new SceneBuilder(context);

            SceneBuilder result = builder.Name(null);

            Assert.Same(builder, result);
            Assert.Equal(string.Empty, builder.Build().Name);
        }
    }
}
