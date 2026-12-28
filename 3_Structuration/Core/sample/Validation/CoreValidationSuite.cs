using Alis.Core.Sample.Validators;

namespace Alis.Core.Sample.Validation
{
    /// <summary>
    ///     Builds the full catalog of lower-module validation suites.
    /// </summary>
    internal static class CoreValidationSuite
    {
        /// <summary>
        ///     Creates every validation module in dependency order from the lower layers
        ///     up to the modules aggregated by Alis.Core.
        /// </summary>
        /// <returns>The validation modules.</returns>
        internal static ValidationModule[] CreateModules()
        {
            return new[]
            {
                AspectValidator.Create(),
                TimeValidator.Create(),
                MemoryValidator.Create(),
                LoggingValidator.Create(),
                MathValidator.Create(),
                DataValidator.Create(),
                FluentValidator.Create(),
                AudioValidator.Create(),
                EcsValidator.Create(),
                GraphicValidator.Create(),
                PhysicValidator.Create()
            };
        }
    }
}
