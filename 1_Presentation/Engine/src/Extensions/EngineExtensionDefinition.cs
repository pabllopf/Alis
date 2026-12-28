using System;

namespace Alis.App.Engine.Extensions
{
    /// <summary>
    ///     Functional category used to group optional engine extensions in the editor UI and catalog.
    /// </summary>
    public enum EngineExtensionCategory
    {
        /// <summary>
        /// The graphics engine extension category
        /// </summary>
        Graphics,
        /// <summary>
        /// The ui engine extension category
        /// </summary>
        UI,
        /// <summary>
        /// The media engine extension category
        /// </summary>
        Media,
        /// <summary>
        /// The io engine extension category
        /// </summary>
        IO,
        /// <summary>
        /// The language engine extension category
        /// </summary>
        Language,
        /// <summary>
        /// The math engine extension category
        /// </summary>
        Math,
        /// <summary>
        /// The networking engine extension category
        /// </summary>
        Networking,
        /// <summary>
        /// The security engine extension category
        /// </summary>
        Security,
        /// <summary>
        /// The services engine extension category
        /// </summary>
        Services,
        /// <summary>
        /// The cloud engine extension category
        /// </summary>
        Cloud,
        /// <summary>
        /// The commerce engine extension category
        /// </summary>
        Commerce,
        /// <summary>
        /// The advertising engine extension category
        /// </summary>
        Advertising,
        /// <summary>
        /// The ai engine extension category
        /// </summary>
        AI
    }

    /// <summary>
    ///     Describes one optional engine extension project that can be enabled or disabled per project.
    /// </summary>
    public sealed class EngineExtensionDefinition
    {
        /// <summary>Gets the stable lowercase identifier persisted in project extension settings.</summary>
        public string Id { get; internal set; } = string.Empty;

        /// <summary>Gets the user-facing extension name.</summary>
        public string DisplayName { get; internal set; } = string.Empty;

        /// <summary>Gets the concise description of the capability provided by the extension.</summary>
        public string Description { get; internal set; } = string.Empty;

        /// <summary>Gets the extension category.</summary>
        public EngineExtensionCategory Category { get; internal set; }

        /// <summary>Gets the extension assembly name produced by its project.</summary>
        public string AssemblyName { get; internal set; } = string.Empty;

        /// <summary>Gets the repository-relative path to the extension project file.</summary>
        public string ProjectPath { get; internal set; } = string.Empty;

        /// <summary>Gets the MSBuild property used to include or exclude this extension from project builds.</summary>
        public string MsBuildProperty { get; internal set; } = string.Empty;

        /// <summary>Gets whether the extension is enabled for new projects by default.</summary>
        public bool DefaultEnabled { get; internal set; }

        /// <summary>Gets whether the extension is mandatory and cannot be disabled.</summary>
        public bool Required { get; internal set; }

        /// <summary>Gets whether the extension is part of the current engine executable build.</summary>
        public bool CompiledInCurrentBuild { get; internal set; }

        /// <summary>Gets whether the extension is currently enabled in the supplied selection.</summary>
        public bool IsDefaultEnabled => Required || DefaultEnabled;
    }
}
