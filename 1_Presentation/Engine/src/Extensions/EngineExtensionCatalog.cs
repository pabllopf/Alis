using System;
using System.Collections.Generic;
using System.Text;

namespace Alis.App.Engine.Extensions
{
    /// <summary>
    ///     Central catalog of the extension projects shipped with the repository. The same catalog
    ///     drives the editor Extensions window, per-project settings and optional project build flags.
    /// </summary>
    public static class EngineExtensionCatalog
    {
        /// <summary>
        /// The default enabled
        /// </summary>
        private static readonly List<EngineExtensionDefinition> Definitions = new List<EngineExtensionDefinition>
        {
            new EngineExtensionDefinition
            {
                Id = "graphics.ui",
                DisplayName = "UI & Editor Rendering (ImGui)",
                Description = "Core immediate-mode UI, fonts, docking and editor widgets. Required by the engine.",
                Category = EngineExtensionCategory.UI,
                AssemblyName = "Alis.Extension.Graphic.Ui",
                ProjectPath = "1_Presentation/Extension/Graphic/Ui/src/Alis.Extension.Graphic.Ui.csproj",
                DefaultEnabled = true,
                Required = true,
                CompiledInCurrentBuild = true
            },
            new EngineExtensionDefinition
            {
                Id = "ai.agent",
                DisplayName = "AI Agents & MCP Server",
                Description = "Embedded MCP server/client, project tools, model chat runner, agents and OpenCode integration.",
                Category = EngineExtensionCategory.AI,
                AssemblyName = "Alis.Extension.Ai.Agent",
                ProjectPath = "1_Presentation/Extension/Ai/Agent/src/Alis.Extension.Ai.Agent.csproj",
                MsBuildProperty = "AlisExtensionAiAgent",
                DefaultEnabled = false,
                CompiledInCurrentBuild = IsCompiled(CompiledAiAgent)
            },
            new EngineExtensionDefinition
            {
                Id = "graphics.opengl",
                DisplayName = "OpenGL Graphics Backend",
                Description = "OpenGL windowing and rendering backend for Windows, macOS, Linux and the web.",
                Category = EngineExtensionCategory.Graphics,
                AssemblyName = "Alis.Extension.Graphic.OpenGL",
                ProjectPath = "1_Presentation/Extension/Graphic/OpenGL/src/Alis.Extension.Graphic.OpenGL.csproj",
                MsBuildProperty = "AlisGraphicsOpenGL",
                DefaultEnabled = true,
                CompiledInCurrentBuild = IsCompiled(CompiledGraphicsOpenGL)
            },
            new EngineExtensionDefinition
            {
                Id = "graphics.vulkan",
                DisplayName = "Vulkan Graphics Backend",
                Description = "Vulkan rendering backend for desktop targets.",
                Category = EngineExtensionCategory.Graphics,
                AssemblyName = "Alis.Extension.Graphic.Vulkan",
                ProjectPath = "1_Presentation/Extension/Graphic/Vulkan/src/Alis.Extension.Graphic.Vulkan.csproj",
                MsBuildProperty = "AlisGraphicsVulkan",
                DefaultEnabled = true,
                CompiledInCurrentBuild = IsCompiled(CompiledGraphicsVulkan)
            },
            new EngineExtensionDefinition
            {
                Id = "graphics.direct3d",
                DisplayName = "Direct3D Graphics Backend",
                Description = "Direct3D rendering backend for Windows targets.",
                Category = EngineExtensionCategory.Graphics,
                AssemblyName = "Alis.Extension.Graphic.Direct3D",
                ProjectPath = "1_Presentation/Extension/Graphic/Direct3D/src/Alis.Extension.Graphic.Direct3D.csproj",
                MsBuildProperty = "AlisGraphicsDirect3D",
                DefaultEnabled = true,
                CompiledInCurrentBuild = IsCompiled(CompiledGraphicsDirect3D)
            },
            new EngineExtensionDefinition
            {
                Id = "graphics.metal",
                DisplayName = "Metal Graphics Backend",
                Description = "Metal rendering backend for macOS targets.",
                Category = EngineExtensionCategory.Graphics,
                AssemblyName = "Alis.Extension.Graphic.Metal",
                ProjectPath = "1_Presentation/Extension/Graphic/Metal/src/Alis.Extension.Graphic.Metal.csproj",
                MsBuildProperty = "AlisGraphicsMetal",
                DefaultEnabled = true,
                CompiledInCurrentBuild = IsCompiled(CompiledGraphicsMetal)
            },
            new EngineExtensionDefinition
            {
                Id = "graphics.glfw",
                DisplayName = "GLFW Windowing",
                Description = "GLFW native window, input and monitor bindings.",
                Category = EngineExtensionCategory.Graphics,
                AssemblyName = "Alis.Extension.Graphic.Glfw",
                ProjectPath = "1_Presentation/Extension/Graphic/Glfw/src/Alis.Extension.Graphic.Glfw.csproj",
                MsBuildProperty = "AlisExtensionGraphicGlfw",
                DefaultEnabled = false
            },
            new EngineExtensionDefinition
            {
                Id = "graphics.sdl2",
                DisplayName = "SDL2 Windowing",
                Description = "SDL2 native window, input, image and font bindings.",
                Category = EngineExtensionCategory.Graphics,
                AssemblyName = "Alis.Extension.Graphic.Sdl2",
                ProjectPath = "1_Presentation/Extension/Graphic/Sdl2/src/Alis.Extension.Graphic.Sdl2.csproj",
                MsBuildProperty = "AlisExtensionGraphicSdl2",
                DefaultEnabled = false
            },
            new EngineExtensionDefinition
            {
                Id = "graphics.sfml",
                DisplayName = "SFML Windowing",
                Description = "SFML window, graphics, audio and system bindings.",
                Category = EngineExtensionCategory.Graphics,
                AssemblyName = "Alis.Extension.Graphic.Sfml",
                ProjectPath = "1_Presentation/Extension/Graphic/Sfml/src/Alis.Extension.Graphic.Sfml.csproj",
                MsBuildProperty = "AlisExtensionGraphicSfml",
                DefaultEnabled = false
            },
            new EngineExtensionDefinition
            {
                Id = "io.filedialog",
                DisplayName = "Native File Dialogs",
                Description = "Cross-platform native file and folder picker dialogs.",
                Category = EngineExtensionCategory.IO,
                AssemblyName = "Alis.Extension.Io.FileDialog",
                ProjectPath = "1_Presentation/Extension/Io/FileDialog/src/Alis.Extension.Io.FileDialog.csproj",
                MsBuildProperty = "AlisExtensionFileDialog",
                DefaultEnabled = true,
                CompiledInCurrentBuild = IsCompiled(CompiledFileDialog)
            },
            new EngineExtensionDefinition
            {
                Id = "media.ffmpeg",
                DisplayName = "FFmpeg Media Tools",
                Description = "FFmpeg process wrapper for desktop audio/video decoding, encoding and frame extraction.",
                Category = EngineExtensionCategory.Media,
                AssemblyName = "Alis.Extension.Media.FFmpeg",
                ProjectPath = "1_Presentation/Extension/Media/FFmpeg/src/Alis.Extension.Media.FFmpeg.csproj",
                MsBuildProperty = "AlisExtensionMediaFFmpeg",
                DefaultEnabled = true,
                CompiledInCurrentBuild = IsCompiled(CompiledMediaFFmpeg)
            },
            new EngineExtensionDefinition
            {
                Id = "service.updater",
                DisplayName = "Application Updater",
                Description = "Installer and application update delivery helpers.",
                Category = EngineExtensionCategory.Services,
                AssemblyName = "Alis.Extension.Updater",
                ProjectPath = "1_Presentation/Extension/Updater/src/Alis.Extension.Updater.csproj",
                MsBuildProperty = "AlisExtensionUpdater",
                DefaultEnabled = true,
                CompiledInCurrentBuild = IsCompiled(CompiledUpdater)
            },
            new EngineExtensionDefinition
            {
                Id = "language.dialogue",
                DisplayName = "Dialogue System",
                Description = "Branching dialogue manager, dialogue nodes and selectable options.",
                Category = EngineExtensionCategory.Language,
                AssemblyName = "Alis.Extension.Language.Dialogue",
                ProjectPath = "1_Presentation/Extension/Language/Dialogue/src/Alis.Extension.Language.Dialogue.csproj",
                MsBuildProperty = "AlisExtensionLanguageDialogue",
                DefaultEnabled = false
            },
            new EngineExtensionDefinition
            {
                Id = "language.translator",
                DisplayName = "Translation Manager",
                Description = "Multi-language translation provider, cache and pluralization helpers.",
                Category = EngineExtensionCategory.Language,
                AssemblyName = "Alis.Extension.Language.Translator",
                ProjectPath = "1_Presentation/Extension/Language/Translator/src/Alis.Extension.Language.Translator.csproj",
                MsBuildProperty = "AlisExtensionLanguageTranslator",
                DefaultEnabled = false
            },
            new EngineExtensionDefinition
            {
                Id = "math.priorityqueue",
                DisplayName = "Priority Queues",
                Description = "Fast, stable, simple and generic priority queue data structures.",
                Category = EngineExtensionCategory.Math,
                AssemblyName = "Alis.Extension.Math.HighSpeedPriorityQueue",
                ProjectPath = "1_Presentation/Extension/Math/HighSpeedPriorityQueue/src/Alis.Extension.Math.HighSpeedPriorityQueue.csproj",
                MsBuildProperty = "AlisExtensionMathHighSpeedPriorityQueue",
                DefaultEnabled = false
            },
            new EngineExtensionDefinition
            {
                Id = "math.proceduraldungeon",
                DisplayName = "Procedural Dungeon",
                Description = "Procedural dungeon layout generation models, services and validators.",
                Category = EngineExtensionCategory.Math,
                AssemblyName = "Alis.Extension.Math.ProceduralDungeon",
                ProjectPath = "1_Presentation/Extension/Math/ProceduralDungeon/src/Alis.Extension.Math.ProceduralDungeon.csproj",
                MsBuildProperty = "AlisExtensionMathProceduralDungeon",
                DefaultEnabled = false
            },
            new EngineExtensionDefinition
            {
                Id = "network",
                DisplayName = "Networking",
                Description = "HTTP helpers, buffer pooling, WebSocket abstractions and network utilities.",
                Category = EngineExtensionCategory.Networking,
                AssemblyName = "Alis.Extension.Network",
                ProjectPath = "1_Presentation/Extension/Network/src/Alis.Extension.Network.csproj",
                MsBuildProperty = "AlisExtensionNetwork",
                DefaultEnabled = false
            },
            new EngineExtensionDefinition
            {
                Id = "profile",
                DisplayName = "Profiler",
                Description = "Profiling service with timing scopes and performance counters.",
                Category = EngineExtensionCategory.Services,
                AssemblyName = "Alis.Extension.Profile",
                ProjectPath = "1_Presentation/Extension/Profile/src/Alis.Extension.Profile.csproj",
                MsBuildProperty = "AlisExtensionProfile",
                DefaultEnabled = false
            },
            new EngineExtensionDefinition
            {
                Id = "security",
                DisplayName = "Security Utilities",
                Description = "Secure numeric primitives and memory-clearing helpers.",
                Category = EngineExtensionCategory.Security,
                AssemblyName = "Alis.Extension.Security",
                ProjectPath = "1_Presentation/Extension/Security/src/Alis.Extension.Security.csproj",
                MsBuildProperty = "AlisExtensionSecurity",
                DefaultEnabled = false
            },
            new EngineExtensionDefinition
            {
                Id = "thread",
                DisplayName = "Thread Manager",
                Description = "Managed thread scheduling, worker tasks and cancellation helpers.",
                Category = EngineExtensionCategory.Services,
                AssemblyName = "Alis.Extension.Thread",
                ProjectPath = "1_Presentation/Extension/Thread/src/Alis.Extension.Thread.csproj",
                MsBuildProperty = "AlisExtensionThread",
                DefaultEnabled = false
            },
            new EngineExtensionDefinition
            {
                Id = "ads.googleads",
                DisplayName = "Google Ads",
                Description = "Google Mobile Ads integration for rewarded and interstitial ads.",
                Category = EngineExtensionCategory.Advertising,
                AssemblyName = "Alis.Extension.Ads.GoogleAds",
                ProjectPath = "1_Presentation/Extension/Ads/GoogleAds/src/Alis.Extension.Ads.GoogleAds.csproj",
                MsBuildProperty = "AlisExtensionAdsGoogleAds",
                DefaultEnabled = false
            },
            new EngineExtensionDefinition
            {
                Id = "cloud.dropbox",
                DisplayName = "Dropbox Cloud Saves",
                Description = "Dropbox cloud storage manager for project saves and shared data.",
                Category = EngineExtensionCategory.Cloud,
                AssemblyName = "Alis.Extension.Cloud.DropBox",
                ProjectPath = "1_Presentation/Extension/Cloud/DropBox/src/Alis.Extension.Cloud.DropBox.csproj",
                MsBuildProperty = "AlisExtensionCloudDropBox",
                DefaultEnabled = false
            },
            new EngineExtensionDefinition
            {
                Id = "cloud.googledrive",
                DisplayName = "Google Drive Cloud Saves",
                Description = "Google Drive cloud storage manager for project saves and shared data.",
                Category = EngineExtensionCategory.Cloud,
                AssemblyName = "Alis.Extension.Cloud.GoogleDrive",
                ProjectPath = "1_Presentation/Extension/Cloud/GoogleDrive/src/Alis.Extension.Cloud.GoogleDrive.csproj",
                MsBuildProperty = "AlisExtensionCloudGoogleDrive",
                DefaultEnabled = false
            },
            new EngineExtensionDefinition
            {
                Id = "payment.stripe",
                DisplayName = "Stripe Payments",
                Description = "Stripe checkout, payment intent and refund integration.",
                Category = EngineExtensionCategory.Commerce,
                AssemblyName = "Alis.Extension.Payment.Stripe",
                ProjectPath = "1_Presentation/Extension/Payment/Stripe/src/Alis.Extension.Payment.Stripe.csproj",
                MsBuildProperty = "AlisExtensionPaymentStripe",
                DefaultEnabled = false
            }
        };

        /// <summary>
        /// The as read only
        /// </summary>
        private static readonly IReadOnlyList<EngineExtensionDefinition> ReadOnlyDefinitions = Definitions.AsReadOnly();

        /// <summary>Gets every engine extension known to the editor.</summary>
        public static IReadOnlyList<EngineExtensionDefinition> All => ReadOnlyDefinitions;

        /// <summary>Finds an extension by its stable identifier.</summary>
        public static EngineExtensionDefinition Find(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            string value = id.Trim();
            for (int i = 0; i < Definitions.Count; i++)
            {
                if (string.Equals(Definitions[i].Id, value, StringComparison.OrdinalIgnoreCase))
                {
                    return Definitions[i];
                }
            }

            return null;
        }

        /// <summary>Gets the extension identifiers enabled for a new project.</summary>
        public static HashSet<string> GetDefaultEnabledIds()
        {
            HashSet<string> result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < Definitions.Count; i++)
            {
                if (Definitions[i].IsDefaultEnabled)
                {
                    result.Add(Definitions[i].Id);
                }
            }

            return result;
        }

        /// <summary>
        ///     Sanitizes an extension selection: removes unknown ids, forces required extensions on
        ///     and sorts the result deterministically. A null selection falls back to defaults.
        /// </summary>
        public static HashSet<string> NormalizeEnabled(IEnumerable<string> enabledIds)
        {
            IEnumerable<string> source = enabledIds ?? GetDefaultEnabledIds();
            HashSet<string> known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < Definitions.Count; i++)
            {
                known.Add(Definitions[i].Id);
            }

            HashSet<string> result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string id in source)
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    continue;
                }

                string trimmed = id.Trim();
                if (known.Contains(trimmed))
                {
                    result.Add(trimmed);
                }
            }

            for (int i = 0; i < Definitions.Count; i++)
            {
                if (Definitions[i].Required)
                {
                    result.Add(Definitions[i].Id);
                }
            }

            return result;
        }

        /// <summary>Gets the deterministic sorted list of enabled extension identifiers.</summary>
        public static List<string> GetEnabledIdList(IEnumerable<string> enabledIds)
        {
            List<string> result = new List<string>();
            HashSet<string> normalized = NormalizeEnabled(enabledIds);
            for (int i = 0; i < Definitions.Count; i++)
            {
                if (normalized.Contains(Definitions[i].Id))
                {
                    result.Add(Definitions[i].Id);
                }
            }

            result.Sort(StringComparer.Ordinal);
            return result;
        }

        /// <summary>
        ///     Builds the explicit MSBuild property map for every optional extension. Disabled
        ///     extensions are passed as <c>false</c> so project builds do not reference them.
        /// </summary>
        public static Dictionary<string, string> BuildMsBuildProperties(IEnumerable<string> enabledIds)
        {
            HashSet<string> enabled = NormalizeEnabled(enabledIds);
            Dictionary<string, string> properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < Definitions.Count; i++)
            {
                EngineExtensionDefinition definition = Definitions[i];
                if (string.IsNullOrWhiteSpace(definition.MsBuildProperty))
                {
                    continue;
                }

                properties[definition.MsBuildProperty] = enabled.Contains(definition.Id) ? "true" : "false";
            }

            return properties;
        }

        /// <summary>Builds the deterministic <c>-p:Property=true|false</c> arguments for dotnet publish.</summary>
        public static List<string> BuildMsBuildArguments(IEnumerable<string> enabledIds)
        {
            Dictionary<string, string> properties = BuildMsBuildProperties(enabledIds);
            List<string> arguments = new List<string>(properties.Count);
            foreach (KeyValuePair<string, string> property in properties)
            {
                arguments.Add("-p:" + property.Key + "=" + property.Value);
            }

            return arguments;
        }

        /// <summary>Builds a compact summary of the enabled extensions for logs and status text.</summary>
        public static string DescribeSelection(IEnumerable<string> enabledIds)
        {
            List<string> enabled = GetEnabledIdList(enabledIds);
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < enabled.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(enabled[i]);
            }

            return builder.ToString();
        }

        /// <summary>Returns whether the optional extension slice is compiled into this engine binary.</summary>
        private static bool IsCompiled(bool value) => value;

#if ALIS_GRAPHICS_OPENGL
        private const bool CompiledGraphicsOpenGL = true;
#else
        /// <summary>
        /// The compiled graphics open gl
        /// </summary>
        private const bool CompiledGraphicsOpenGL = false;
#endif
#if ALIS_GRAPHICS_VULKAN
        private const bool CompiledGraphicsVulkan = true;
#else
        /// <summary>
        /// The compiled graphics vulkan
        /// </summary>
        private const bool CompiledGraphicsVulkan = false;
#endif
#if ALIS_GRAPHICS_DIRECT3D
        private const bool CompiledGraphicsDirect3D = true;
#else
        /// <summary>
        /// The compiled graphics direct
        /// </summary>
        private const bool CompiledGraphicsDirect3D = false;
#endif
#if ALIS_GRAPHICS_METAL
        private const bool CompiledGraphicsMetal = true;
#else
        /// <summary>
        /// The compiled graphics metal
        /// </summary>
        private const bool CompiledGraphicsMetal = false;
#endif
#if ALIS_EXTENSION_IO_FILEDIALOG
        private const bool CompiledFileDialog = true;
#else
        /// <summary>
        /// The compiled file dialog
        /// </summary>
        private const bool CompiledFileDialog = false;
#endif
#if !browserwasm && ALIS_EXTENSION_MEDIA_FFMPEG
        private const bool CompiledMediaFFmpeg = true;
#else
        /// <summary>
        /// The compiled media fmpeg
        /// </summary>
        private const bool CompiledMediaFFmpeg = false;
#endif
#if ALIS_EXTENSION_UPDATER
        private const bool CompiledUpdater = true;
#else
        /// <summary>
        /// The compiled updater
        /// </summary>
        private const bool CompiledUpdater = false;
#endif
#if ALIS_EXTENSION_AI_AGENT
        private const bool CompiledAiAgent = true;
#else
        /// <summary>
        /// The compiled ai agent
        /// </summary>
        private const bool CompiledAiAgent = false;
#endif
    }
}
