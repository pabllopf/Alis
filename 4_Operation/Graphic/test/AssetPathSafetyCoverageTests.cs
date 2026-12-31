using System;
using System.IO;
using Alis.Core.Graphic;
using Xunit;

namespace Alis.Core.Graphic.Test
{
    /// <summary>
    ///     Covers path validation and root-containment branches of <see cref="AssetPathSafety" />.
    /// </summary>
    public class AssetPathSafetyCoverageTests
    {
        /// <summary>
        ///     Verifies empty, rooted, drive-prefixed and traversal paths are rejected.
        /// </summary>
        [Fact]
        public void IsSafeRelativePath_RejectsUnsafeAndMalformedPaths()
        {
            Assert.False(AssetPathSafety.IsSafeRelativePath(null));
            Assert.False(AssetPathSafety.IsSafeRelativePath(string.Empty));
            Assert.False(AssetPathSafety.IsSafeRelativePath("   "));
            Assert.False(AssetPathSafety.IsSafeRelativePath("/absolute/file.png"));
            Assert.False(AssetPathSafety.IsSafeRelativePath("\\absolute\\file.png"));
            Assert.False(AssetPathSafety.IsSafeRelativePath("C:\\assets\\file.png"));
            Assert.False(AssetPathSafety.IsSafeRelativePath("assets/file:name.png"));
            Assert.False(AssetPathSafety.IsSafeRelativePath("."));
            Assert.False(AssetPathSafety.IsSafeRelativePath(".."));
            Assert.False(AssetPathSafety.IsSafeRelativePath("assets//file.png"));
            Assert.False(AssetPathSafety.IsSafeRelativePath("assets/"));
            Assert.False(AssetPathSafety.IsSafeRelativePath("assets/./file.png"));
            Assert.False(AssetPathSafety.IsSafeRelativePath("assets/../file.png"));
        }

        /// <summary>
        ///     Verifies ordinary relative paths and surrounding whitespace are accepted.
        /// </summary>
        [Fact]
        public void IsSafeRelativePath_AcceptsNormalRelativePaths()
        {
            Assert.True(AssetPathSafety.IsSafeRelativePath("assets/file.png"));
            Assert.True(AssetPathSafety.IsSafeRelativePath("  assets\\Sprites\\hero.png  "));
            Assert.True(AssetPathSafety.IsSafeRelativePath("file.png"));
        }

        /// <summary>
        ///     Verifies invalid roots and unsafe relative paths fail without producing a path.
        /// </summary>
        [Fact]
        public void TryResolveUnderRoot_InvalidInputs_ReturnFalseAndNullPath()
        {
            string root = Path.GetFullPath("graphic-project-root");

            Assert.False(AssetPathSafety.TryResolveUnderRoot(null, "assets/file.png", out string nullRoot));
            Assert.Null(nullRoot);
            Assert.False(AssetPathSafety.TryResolveUnderRoot("  ", "assets/file.png", out string whitespaceRoot));
            Assert.Null(whitespaceRoot);
            Assert.False(AssetPathSafety.TryResolveUnderRoot(root, "../outside.png", out string traversal));
            Assert.Null(traversal);
            Assert.False(AssetPathSafety.TryResolveUnderRoot(root, "/absolute.png", out string absolute));
            Assert.Null(absolute);
        }

        /// <summary>
        ///     Verifies safe paths resolve beneath the canonical project root.
        /// </summary>
        [Fact]
        public void TryResolveUnderRoot_SafePaths_ResolveUnderCanonicalRoot()
        {
            string root = Path.GetFullPath("graphic-project-root");

            Assert.True(AssetPathSafety.TryResolveUnderRoot(root, "assets/Sprites/hero.png", out string full));
            Assert.Equal(Path.Combine(root, "assets", "Sprites", "hero.png"), full);

            string rootWithSeparator = root + Path.DirectorySeparatorChar;
            Assert.True(AssetPathSafety.TryResolveUnderRoot(rootWithSeparator, "  assets\\Sprites\\hero.png  ",
                out string trimmed));
            Assert.Equal(Path.Combine(root, "assets", "Sprites", "hero.png"), trimmed);
        }

        /// <summary>
        ///     Verifies invalid path characters are caught and reported as false.
        /// </summary>
        [Fact]
        public void TryResolveUnderRoot_WhenPathResolutionThrows_ReturnsFalseAndNullPath()
        {
            string root = Path.GetFullPath("graphic-project-root");

            Assert.False(AssetPathSafety.TryResolveUnderRoot(root, "assets/\0file.png", out string badRelative));
            Assert.Null(badRelative);
            Assert.False(AssetPathSafety.TryResolveUnderRoot("\0", "assets/file.png", out string badRoot));
            Assert.Null(badRoot);
        }
    }
}
