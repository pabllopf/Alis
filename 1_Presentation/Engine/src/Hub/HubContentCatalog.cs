using System;
using System.Collections.Generic;

namespace Alis.App.Engine.Hub
{
    /// <summary>Kind of Hub learning or community resource.</summary>
    public enum HubContentKind
    {
        /// <summary>
        /// The tutorial hub content kind
        /// </summary>
        Tutorial,
        /// <summary>
        /// The documentation hub content kind
        /// </summary>
        Documentation,
        /// <summary>
        /// The video hub content kind
        /// </summary>
        Video,
        /// <summary>
        /// The tip hub content kind
        /// </summary>
        Tip,
        /// <summary>
        /// The community hub content kind
        /// </summary>
        Community
    }

    /// <summary>One searchable Hub learning/community resource with a safe URL and tags.</summary>
    public sealed class HubContentResource
    {
        /// <summary>Gets or sets the stable resource identifier.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the display title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the short description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the target URL.</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>Gets or sets the category or section label.</summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>Gets or sets the resource kind.</summary>
        public HubContentKind Kind { get; set; } = HubContentKind.Documentation;

        /// <summary>Gets or sets the optional duration estimate in minutes.</summary>
        public int DurationMinutes { get; set; }

        /// <summary>Gets the searchable tags.</summary>
        public List<string> Tags { get; } = new List<string>();

        /// <summary>Returns whether the resource matches a search query across title, description, category and tags.</summary>
        public bool Matches(string query, HubContentKind? kind = null)
        {
            if (kind.HasValue && kind.Value != Kind)
            {
                return false;
            }

            string needle = (query ?? string.Empty).Trim();
            if (needle.Length == 0)
            {
                return true;
            }

            if (Contains(Title, needle) || Contains(Description, needle) || Contains(Category, needle) ||
                Contains(Url, needle) || Contains(Id, needle))
            {
                return true;
            }

            for (int i = 0; i < Tags.Count; i++)
            {
                if (Contains(Tags[i], needle))
                {
                    return true;
                }
            }

            return Contains(Kind.ToString(), needle);
        }

        /// <summary>
        /// Containses the value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="needle">The needle</param>
        /// <returns>The bool</returns>
        private static bool Contains(string value, string needle) =>
            !string.IsNullOrEmpty(value) && value.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>
    ///     Curated, deterministic local catalog of Hub learning and community resources. All URLs
    ///     point to the project website, repository documentation or issue tracker so the Hub
    ///     never offers dead placeholder links.
    /// </summary>
    public static class HubContentCatalog
    {
        /// <summary>Gets the official Alis website URL.</summary>
        public const string WebsiteUrl = "https://www.alisengine.com";

        /// <summary>Gets the repository URL.</summary>
        public const string RepositoryUrl = "https://github.com/pabllopf/Alis";

        /// <summary>Gets the issues URL.</summary>
        public const string IssuesUrl = "https://github.com/pabllopf/Alis/issues";

        /// <summary>Gets the releases URL.</summary>
        public const string ReleasesUrl = "https://github.com/pabllopf/Alis/releases";

        /// <summary>Creates the curated learning resources.</summary>
        public static List<HubContentResource> CreateLearningResources()
        {
            List<HubContentResource> resources = new List<HubContentResource>
            {
                Tutorial("getting-started", "Getting started with Alis",
                    "Create a project, open the editor and understand the workspace layout.",
                    WebsiteUrl, "Tutorials", 5, "intro", "project", "editor", "hub"),
                Tutorial("first-scene", "Build your first 2D scene",
                    "Add a player, platforms, physics behaviors and run the scene in play mode.",
                    RepositoryUrl + "/blob/master/docs/implementation/alis2d-plan-review.md", "Tutorials", 10,
                    "scene", "play", "physics", "2d"),
                Tutorial("game-from-prompt", "Create a complete game from a prompt",
                    "Use the built-in AI assistant and MCP tools to scaffold and refine a playable game.",
                    RepositoryUrl + "/blob/master/docs/implementation/engine-ai-assistant.md", "Tutorials", 8,
                    "ai", "agent", "mcp", "prompt", "game"),
                Tutorial("game-samples", "Explore playable game samples",
                    "Browse the complete sample projects included in the engine repository.",
                    RepositoryUrl + "/blob/master/docs/implementation/game-samples.md", "Tutorials", 6,
                    "samples", "games", "examples", "2d"),
                Tutorial("export-game", "Export and run a standalone game",
                    "Use the Export window to publish desktop and web players with the selected extensions.",
                    RepositoryUrl + "/blob/master/docs/implementation/engine-extensions.md", "Tutorials", 7,
                    "export", "build", "platform", "publish"),
                Documentation("editor-ui", "Editor UI and workspace guide",
                    "Tool windows, docking, themes, sidebars, menus and keyboard workflows.",
                    RepositoryUrl + "/blob/master/docs/implementation/engine-ui-style.md", "Documentation", 4,
                    "ui", "theme", "dock", "sidebar", "windows"),
                Documentation("asset-pipeline", "Assets, import keys and metadata",
                    "Stable GUID sidecars, reimport cache, dependency hashes and catalog diagnostics.",
                    RepositoryUrl + "/blob/master/docs/implementation/alis2d-progress.md", "Documentation", 6,
                    "assets", "import", "meta", "guid", "catalog"),
                Documentation("extensions", "Extensions and optional modules",
                    "Enable, disable and export project extensions and optional graphics backends.",
                    RepositoryUrl + "/blob/master/docs/implementation/engine-extensions.md", "Documentation", 5,
                    "extensions", "plugins", "modules", "backends"),
                Documentation("mcp", "AI agents and embedded MCP server",
                    "Agent profiles, chat assistant, editor automation tools and OpenCode setup.",
                    RepositoryUrl + "/blob/master/docs/implementation/engine-agent-mcp.md", "Documentation", 8,
                    "ai", "mcp", "opencode", "automation", "windows"),
                Documentation("generators", "Source generators and module APIs",
                    "Catalog of built-in generators and portable engine module APIs.",
                    RepositoryUrl + "/blob/master/docs/implementation/generator-catalog.md", "Documentation", 5,
                    "generators", "modules", "api", "csharp"),
                Documentation("2d-plan", "ALIS 2D engine plan and status",
                    "Architecture, compatibility matrix, delivered features and remaining roadmap.",
                    RepositoryUrl + "/blob/master/docs/implementation/alis2d-plan-review.md", "Documentation", 12,
                    "2d", "roadmap", "architecture", "compatibility"),
                Documentation("master-plan", "ALIS 2D master implementation plan",
                    "The complete modular C# implementation backlog and compatibility contracts.",
                    RepositoryUrl + "/blob/master/alis.slnx", "Documentation", 2,
                    "solution", "repository", "source"),
                Video("youtube-channel", "Video tutorials and engine demos",
                    "Watch walkthroughs, visual scripting demos and release highlights.",
                    WebsiteUrl, "Videos", 0, "video", "demo", "tutorial"),
                Tip("tips-shortcuts", "Useful editor shortcuts",
                    "Use Cmd/Ctrl+S to save, Cmd/Ctrl+Z to undo, Cmd/Ctrl+D to duplicate and Space to jump while playing.",
                    RepositoryUrl + "/blob/master/docs/implementation/engine-ui-style.md", "Tips", 0,
                    "shortcuts", "productivity", "editor"),
                Tip("tips-save-version", "Keep project history safe",
                    "Commit project files with Git before large experiments; use the Changes and History windows to review edits.",
                    RepositoryUrl + "/blob/master/docs/implementation/alis2d-progress.md", "Tips", 0,
                    "git", "save", "history", "backup"),
                Tip("tips-agent", "Ask the AI assistant to arrange windows",
                    "Ask the assistant to move tool windows, focus the Console or run play mode through the embedded MCP automation tools.",
                    RepositoryUrl + "/blob/master/docs/implementation/engine-ai-assistant.md", "Tips", 0,
                    "ai", "mcp", "windows", "layout", "automation"),
                Tip("tips-assets", "Reimport only what changed",
                    "Run assets reimport from the CLI or re-import individual assets when sources or import settings change.",
                    RepositoryUrl + "/blob/master/docs/implementation/alis2d-progress.md", "Tips", 0,
                    "assets", "reimport", "cache", "cli")
            };
            return resources;
        }

        /// <summary>Creates curated community resources (samples, docs, releases and issue tracker).</summary>
        public static List<HubContentResource> CreateCommunityResources()
        {
            return new List<HubContentResource>
            {
                Community("repo", "Alis repository", "Source code, samples, documentation and the full C# engine.",
                    RepositoryUrl, "Samples", "github", "source", "samples"),
                Community("samples", "Playable game samples", "Complete 2D samples with mechanics, menus and tests.",
                    RepositoryUrl + "/tree/master/2_Application/Alis/samples", "Samples",
                    "samples", "games", "2d"),
                Community("issues", "Issue tracker", "Report bugs, request features and follow engine development.",
                    IssuesUrl, "Support", "bug", "feature", "issues", "support"),
                Community("releases", "Engine releases", "Download the latest editor builds and release notes.",
                    ReleasesUrl, "Releases", "download", "release", "version"),
                Community("website", "Alis website", "Product news, documentation portal and downloads.",
                    WebsiteUrl, "Web", "website", "docs", "download"),
                Community("ai", "AI assistant and MCP", "Guide to the in-engine assistant, agent manager and MCP tools.",
                    RepositoryUrl + "/blob/master/docs/implementation/engine-ai-assistant.md", "Documentation",
                    "ai", "mcp", "agents", "automation"),
                Community("generators", "Generator catalog", "Module generators and portable API references.",
                    RepositoryUrl + "/blob/master/docs/implementation/generator-catalog.md", "Documentation",
                    "generators", "api", "modules"),
                Community("extensions", "Extensions and backends", "Optional modules, graphics backends and export profiles.",
                    RepositoryUrl + "/blob/master/docs/implementation/engine-extensions.md", "Documentation",
                    "extensions", "backend", "export"),
                Community("roadmap", "ALIS 2D roadmap", "Architecture decisions, compatibility status and remaining work.",
                    RepositoryUrl + "/blob/master/docs/implementation/alis2d-plan-review.md", "Documentation",
                    "2d", "roadmap", "plan"),
                Community("license", "License and attribution", "GNU GPL v3 licensing details for Alis and its dependencies.",
                    RepositoryUrl + "/blob/master/license.md", "Documentation",
                    "license", "gpl", "legal")
            };
        }

        /// <summary>Filters resources by query and optional kind while preserving catalog order.</summary>
        public static List<HubContentResource> Search(IEnumerable<HubContentResource> resources, string query,
            HubContentKind? kind = null)
        {
            List<HubContentResource> result = new List<HubContentResource>();
            if (resources == null)
            {
                return result;
            }

            foreach (HubContentResource resource in resources)
            {
                if (resource != null && resource.Matches(query, kind))
                {
                    result.Add(resource);
                }
            }

            return result;
        }

        /// <summary>Returns unique categories for a resource collection in order of first appearance.</summary>
        public static List<string> GetCategories(IEnumerable<HubContentResource> resources)
        {
            List<string> categories = new List<string>();
            if (resources == null)
            {
                return categories;
            }

            foreach (HubContentResource resource in resources)
            {
                if (resource == null || string.IsNullOrWhiteSpace(resource.Category))
                {
                    continue;
                }

                if (!categories.Contains(resource.Category))
                {
                    categories.Add(resource.Category);
                }
            }

            return categories;
        }

        /// <summary>
        /// Tutorials the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="title">The title</param>
        /// <param name="description">The description</param>
        /// <param name="url">The url</param>
        /// <param name="category">The category</param>
        /// <param name="minutes">The minutes</param>
        /// <param name="tags">The tags</param>
        /// <returns>The resource</returns>
        private static HubContentResource Tutorial(string id, string title, string description, string url,
            string category, int minutes, params string[] tags)
        {
            HubContentResource resource = Resource(id, title, description, url, category, HubContentKind.Tutorial,
                minutes, tags);
            return resource;
        }

        /// <summary>
        /// Documentations the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="title">The title</param>
        /// <param name="description">The description</param>
        /// <param name="url">The url</param>
        /// <param name="category">The category</param>
        /// <param name="minutes">The minutes</param>
        /// <param name="tags">The tags</param>
        /// <returns>The hub content resource</returns>
        private static HubContentResource Documentation(string id, string title, string description, string url,
            string category, int minutes, params string[] tags)
        {
            return Resource(id, title, description, url, category, HubContentKind.Documentation, minutes, tags);
        }

        /// <summary>
        /// Videoes the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="title">The title</param>
        /// <param name="description">The description</param>
        /// <param name="url">The url</param>
        /// <param name="category">The category</param>
        /// <param name="minutes">The minutes</param>
        /// <param name="tags">The tags</param>
        /// <returns>The hub content resource</returns>
        private static HubContentResource Video(string id, string title, string description, string url,
            string category, int minutes, params string[] tags)
        {
            return Resource(id, title, description, url, category, HubContentKind.Video, minutes, tags);
        }

        /// <summary>
        /// Tips the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="title">The title</param>
        /// <param name="description">The description</param>
        /// <param name="url">The url</param>
        /// <param name="category">The category</param>
        /// <param name="minutes">The minutes</param>
        /// <param name="tags">The tags</param>
        /// <returns>The hub content resource</returns>
        private static HubContentResource Tip(string id, string title, string description, string url,
            string category, int minutes, params string[] tags)
        {
            return Resource(id, title, description, url, category, HubContentKind.Tip, minutes, tags);
        }

        /// <summary>
        /// Communities the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="title">The title</param>
        /// <param name="description">The description</param>
        /// <param name="url">The url</param>
        /// <param name="category">The category</param>
        /// <param name="tags">The tags</param>
        /// <returns>The hub content resource</returns>
        private static HubContentResource Community(string id, string title, string description, string url,
            string category, params string[] tags)
        {
            return Resource(id, title, description, url, category, HubContentKind.Community, 0, tags);
        }

        /// <summary>
        /// Resources the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="title">The title</param>
        /// <param name="description">The description</param>
        /// <param name="url">The url</param>
        /// <param name="category">The category</param>
        /// <param name="kind">The kind</param>
        /// <param name="minutes">The minutes</param>
        /// <param name="tags">The tags</param>
        /// <returns>The resource</returns>
        private static HubContentResource Resource(string id, string title, string description, string url,
            string category, HubContentKind kind, int minutes, params string[] tags)
        {
            HubContentResource resource = new HubContentResource
            {
                Id = id ?? string.Empty,
                Title = title ?? string.Empty,
                Description = description ?? string.Empty,
                Url = url ?? string.Empty,
                Category = category ?? string.Empty,
                Kind = kind,
                DurationMinutes = Math.Max(0, minutes)
            };
            if (tags != null)
            {
                for (int i = 0; i < tags.Length; i++)
                {
                    if (!string.IsNullOrWhiteSpace(tags[i]))
                    {
                        resource.Tags.Add(tags[i].Trim());
                    }
                }
            }

            return resource;
        }
    }
}
