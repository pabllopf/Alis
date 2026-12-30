using Alis.Core.Aspect;
using Alis.Core.Generator;
using Alis.Core.Sample.Models;
using Alis.Core.Sample.Validation;

namespace Alis.Core.Sample.Validators
{
    /// <summary>
    ///     Validates the Aspect declaration layer and the generated module manifest.
    /// </summary>
    internal static class AspectValidator
    {
        /// <summary>Creates the Aspect validation module.</summary>
        internal static ValidationModule Create()
        {
            return new ValidationModule(
                "aspect",
                "Alis.Core.Aspect",
                "Marker contract and compile-time module manifest",
                new ValidationCheck(
                    "aspect.manifest",
                    "Generated CoreModuleManifest lists Alis.Core.Sample and every lower Alis module.",
                    ValidateManifest),
                new ValidationCheck(
                    "aspect.contract",
                    "IAspectCore is an implementable marker interface.",
                    ValidateContract));
        }

        /// <summary>
        /// Validates the manifest
        /// </summary>
        private static void ValidateManifest()
        {
            AssertEx.Equal("Alis.Core.Sample", CoreModuleManifest.AssemblyName, "Unexpected manifest assembly name.");
            AssertEx.NotNullOrEmpty(CoreModuleManifest.AssemblyVersion, "Manifest assembly version must not be empty.");
            string[] requiredModules =
            {
                "Alis.Core",
                "Alis.Core.Aspect",
                "Alis.Core.Aspect.Data",
                "Alis.Core.Aspect.Fluent",
                "Alis.Core.Aspect.Logging",
                "Alis.Core.Aspect.Math",
                "Alis.Core.Aspect.Memory",
                "Alis.Core.Aspect.Time",
                "Alis.Core.Audio",
                "Alis.Core.Ecs",
                "Alis.Core.Graphic",
                "Alis.Core.Physic"
            };

            for (int i = 0; i < requiredModules.Length; i++)
            {
                string module = requiredModules[i];
                AssertEx.True(CoreModuleManifest.Contains(module), "Generated manifest is missing module '" + module + "'.");
                AssertEx.NotNullOrEmpty(CoreModuleManifest.FindVersion(module), "Generated manifest has no version for '" + module + "'.");
            }

            AssertEx.False(CoreModuleManifest.Contains("Alis.Core.Sample.Missing"), "Unknown modules must not resolve.");
            AssertEx.False(CoreModuleManifest.Contains(null), "Null module lookup must return false.");
            AssertEx.True(CoreModuleManifest.FindVersion(null) == null, "Null version lookup must return null.");
        }

        /// <summary>
        /// Validates the contract
        /// </summary>
        private static void ValidateContract()
        {
            SampleAspectMarker marker = new SampleAspectMarker();
            IAspectCore contract = marker;
            AssertEx.NotNull(contract, "IAspectCore implementation must be assignable to the contract.");
            AssertEx.True(typeof(IAspectCore).IsInterface, "IAspectCore must be an interface.");
            AssertEx.True(typeof(IAspectCore).IsAbstract, "IAspectCore must remain an abstract interface contract.");
        }
    }
}
