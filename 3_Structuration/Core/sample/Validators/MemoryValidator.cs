using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Alis.Core.Aspect.Memory;
using Alis.Core.Generator;
using Alis.Core.Sample.Validation;

namespace Alis.Core.Sample.Validators
{
    /// <summary>
    ///     Validates the AssetRegistry embedded asset pack loader.
    /// </summary>
    internal static class MemoryValidator
    {
        /// <summary>Creates the Memory validation module.</summary>
        internal static ValidationModule Create()
        {
            return new ValidationModule(
                "memory",
                "Alis.Core.Aspect.Memory",
                "Embedded assets.pack indexing, extraction, registration and error handling",
                new ValidationCheck(
                    "memory.embedded-assets",
                    "Embedded sample assets are indexed, measured, streamed and extracted from assets.pack.",
                    ValidateEmbeddedAssets),
                new ValidationCheck(
                    "memory.registration-invalidation",
                    "Re-registering an assembly invalidates cached indexes and extracted resources.",
                    ValidateRegistrationInvalidation),
                new ValidationCheck(
                    "memory.errors",
                    "Invalid resource names and missing resources produce the expected exceptions.",
                    ValidateErrors));
        }

        /// <summary>
        /// Validates the embedded assets
        /// </summary>
        private static void ValidateEmbeddedAssets()
        {
            string[] names = AssetRegistry.GetResourceNames();
            AssertEx.True(names.Length >= 4, "Expected at least four embedded sample assets.");
            AssertEx.True(Array.IndexOf(names, "tile000.bmp") >= 0, "tile000.bmp must be indexed.");
            AssertEx.True(Array.IndexOf(names, "logo.bmp") >= 0, "logo.bmp must be indexed.");
            AssertEx.True(Array.IndexOf(names, "MONO_V5.bmp") >= 0, "MONO_V5.bmp must be indexed.");
            AssertEx.True(Array.IndexOf(names, "FontSample.otf") >= 0, "FontSample.otf must be indexed.");

            string[] filtered = AssetRegistry.GetResourceNames("font");
            AssertEx.Equal(1, filtered.Length, "Prefix filtering must return only matching entries.");
            AssertEx.Equal("FontSample.otf", filtered[0], "Prefix filtering must ignore case.");

            long length = AssetRegistry.GetResourceLength("tile000.bmp");
            using (MemoryStream stream = AssetRegistry.GetResourceMemoryStreamByName("tile000.bmp"))
            {
                AssertEx.Equal(length, stream.Length, "Reported resource length must match stream length.");
                AssertEx.True(stream.Length > 0, "Embedded tile resource must not be empty.");
                int first = stream.ReadByte();
                int second = stream.ReadByte();
                AssertEx.Equal((int) 'B', first, "Embedded BMP resource must start with the BM signature.");
                AssertEx.Equal((int) 'M', second, "Embedded BMP resource must start with the BM signature.");
            }

            using (MemoryStream upper = AssetRegistry.GetResourceMemoryStreamByName("TILE000.BMP"))
            {
                AssertEx.Equal(length, upper.Length, "Resource lookup must be case-insensitive.");
            }

            using (MemoryStream slashed = AssetRegistry.GetResourceMemoryStreamByName("\\TILE000.BMP"))
            {
                AssertEx.Equal(length, slashed.Length, "Resource lookup must normalize separators and leading slashes.");
            }

            string path = AssetRegistry.GetResourcePathByName("tile000.bmp");
            AssertEx.True(File.Exists(path), "Extracted resource path must exist on disk.");
            AssertEx.Equal(length, new FileInfo(path).Length, "Extracted file must match the resource length.");
            AssertEx.Equal(path, AssetRegistry.GetResourcePathByName("tile000.bmp"), "Extracted resource path must be cached.");
        }

        /// <summary>
        /// Validates the registration invalidation
        /// </summary>
        private static void ValidateRegistrationInvalidation()
        {
            string assemblyName = CoreModuleManifest.AssemblyName;
            Func<Stream> originalLoader = Alis.Core.Aspect.Memory.Generator.ResourceAnchor.LoadAsset;
            try
            {
                byte[] firstZip = CreateZip(new Dictionary<string, string>
                {
                    ["alpha/data.txt"] = "hello-pack",
                    ["beta.bin"] = "beta-data"
                });
                AssetRegistry.RegisterAssembly(assemblyName, () => new MemoryStream(firstZip, false));

                string[] firstNames = AssetRegistry.GetResourceNames();
                AssertEx.Equal(2, firstNames.Length, "Synthetic package must expose two entries.");
                AssertEx.Equal("alpha/data.txt", firstNames[0], "Resources must be sorted by name.");
                AssertEx.Equal("beta.bin", firstNames[1], "Resources must be sorted by name.");
                AssertEx.Equal(10L, AssetRegistry.GetResourceLength("alpha/data.txt"), "Synthetic entry length mismatch.");

                using (MemoryStream stream = AssetRegistry.GetResourceMemoryStreamByName("alpha/data.txt"))
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    AssertEx.Equal("hello-pack", reader.ReadToEnd(), "Synthetic entry content mismatch.");
                }

                string extracted = AssetRegistry.GetResourcePathByName("beta.bin");
                AssertEx.Equal("beta-data", File.ReadAllText(extracted, Encoding.UTF8), "Extracted synthetic content mismatch.");

                byte[] secondZip = CreateZip(new Dictionary<string, string>
                {
                    ["gamma.txt"] = "replaced"
                });
                AssetRegistry.RegisterAssembly(assemblyName, () => new MemoryStream(secondZip, false));

                string[] secondNames = AssetRegistry.GetResourceNames();
                AssertEx.Equal(1, secondNames.Length, "Second registration must replace the cached entries.");
                AssertEx.Equal("gamma.txt", secondNames[0], "Second registration content mismatch.");
                AssertEx.Equal(8L, AssetRegistry.GetResourceLength("gamma.txt"), "Second synthetic entry length mismatch.");
                AssertEx.Throws<FileNotFoundException>(
                    () => AssetRegistry.GetResourceMemoryStreamByName("alpha/data.txt"),
                    "Old cached entries must disappear after re-registration.");
            }
            finally
            {
                AssetRegistry.RegisterAssembly(assemblyName, originalLoader);
            }

            AssertEx.True(Array.IndexOf(AssetRegistry.GetResourceNames(), "tile000.bmp") >= 0,
                "Original embedded assets must be restored after the probe.");
        }

        /// <summary>
        /// Validates the errors
        /// </summary>
        private static void ValidateErrors()
        {
            AssertEx.Throws<ArgumentException>(() => AssetRegistry.GetResourceMemoryStreamByName(null),
                "Null stream resource name must throw ArgumentException.");
            AssertEx.Throws<ArgumentException>(() => AssetRegistry.GetResourceMemoryStreamByName("   "),
                "Whitespace stream resource name must throw ArgumentException.");
            AssertEx.Throws<ArgumentException>(() => AssetRegistry.GetResourcePathByName(null),
                "Null path resource name must throw ArgumentException.");
            AssertEx.Throws<ArgumentException>(() => AssetRegistry.GetResourcePathByName(string.Empty),
                "Empty path resource name must throw ArgumentException.");
            AssertEx.Throws<ArgumentException>(() => AssetRegistry.GetResourceLength(null),
                "Null length resource name must throw ArgumentException.");

            FileNotFoundException notFound = AssertEx.Throws<FileNotFoundException>(
                () => AssetRegistry.GetResourceMemoryStreamByName("missing-file.bmp"),
                "Missing resource must throw FileNotFoundException.");
            AssertEx.Contains(notFound.Message, "assets.pack", "Missing resource message must reference assets.pack.");
        }

        /// <summary>
        /// Creates the zip using the specified entries
        /// </summary>
        /// <param name="entries">The entries</param>
        /// <returns>The byte array</returns>
        private static byte[] CreateZip(Dictionary<string, string> entries)
        {
            using MemoryStream memory = new MemoryStream();
            using (ZipArchive archive = new ZipArchive(memory, ZipArchiveMode.Create, true))
            {
                foreach (KeyValuePair<string, string> pair in entries)
                {
                    ZipArchiveEntry entry = archive.CreateEntry(pair.Key);
                    using Stream stream = entry.Open();
                    byte[] bytes = Encoding.UTF8.GetBytes(pair.Value);
                    stream.Write(bytes, 0, bytes.Length);
                }
            }

            return memory.ToArray();
        }
    }
}
