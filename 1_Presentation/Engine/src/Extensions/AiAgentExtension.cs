using System;
using Alis.App.Engine.Core;

namespace Alis.App.Engine.Extensions
{
    /// <summary>
    ///     Runtime availability helper for the optional <c>ai.agent</c> extension. AI menus,
    ///     tool windows, MCP server startup and prompt scaffolding should be exposed only when
    ///     this extension is compiled into the running engine and enabled for the active project.
    /// </summary>
    public static class AiAgentExtension
    {
        /// <summary>Stable extension identifier.</summary>
        public const string ExtensionId = "ai.agent";

        /// <summary>Gets whether the AI agent extension is compiled into this engine build.</summary>
        public static bool IsCompiled
        {
            get
            {
                EngineExtensionDefinition definition = EngineExtensionCatalog.Find(ExtensionId);
                return definition != null && definition.CompiledInCurrentBuild;
            }
        }

        /// <summary>Gets whether the extension is enabled for a project root.</summary>
        public static bool IsEnabled(string projectRoot)
        {
            if (!IsCompiled)
            {
                return false;
            }

            return ProjectExtensionStore.Load(projectRoot).IsEnabled(ExtensionId);
        }

        /// <summary>Gets whether the extension is compiled and enabled for the active workspace.</summary>
        public static bool IsAvailable(SpaceWork spaceWork)
        {
            if (spaceWork == null || !IsCompiled)
            {
                return false;
            }

            return IsEnabled(spaceWork.Project.Path ?? string.Empty);
        }
    }
}
