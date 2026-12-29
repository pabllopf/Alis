using System;
using System.Collections.Generic;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Menus;
using Alis.Core.Graphic.Platforms;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test.Menus
{
    /// <summary>
    ///     Verifies the Rider-style Help menu options, the repository documentation index and
    ///     the searchable documentation browser modal.
    /// </summary>
    public class HelpMenuTests
    {
        /// <summary>Finds the repository root from the test output directory.</summary>
        private static string FindRoot()
        {
            string directory = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(directory) && !File.Exists(Path.Combine(directory, "alis.slnx")))
            {
                directory = Directory.GetParent(directory)?.FullName;
            }

            Assert.False(string.IsNullOrEmpty(directory));
            return directory;
        }

        /// <summary>The Help catalog exposes all Rider-style entries and a Licenses submenu.</summary>
        [Fact]
        public void HelpMenuCatalog_ExposesRiderStyleOptionsAndLicensesSubmenu()
        {
            List<AppMenuGroup> groups = EditorMenuCatalog.BuildGroups();
            AppMenuGroup help = Assert.Single(groups, group => group.Title == "Help");
            string[] expected =
            {
                "Documentation", "Tutorials", "Support", "Discussions", "Release Notes", "Roadmap",
                "Download Beta...", "Licenses", "Report Bug"
            };
            HashSet<string> registered = new HashSet<string>(TopMenuAction.GetRegisteredActions(), StringComparer.Ordinal);
            for (int i = 0; i < expected.Length; i++)
            {
                AppMenuItem item = Assert.Single(help.Items, entry => entry.ActionId == expected[i]);
                Assert.Contains(item.ActionId, registered);
            }

            AppMenuItem licenses = Assert.Single(help.Items, entry => entry.ActionId == "Licenses");
            Assert.True(licenses.HasChildren);
            Assert.Contains(licenses.Children, child => child.ActionId == "Alis License");
            Assert.Contains(licenses.Children, child => child.ActionId == "Third-Party Licenses");
            Assert.Contains(licenses.Children, child => child.ActionId == "Code of Conduct");
            foreach (AppMenuItem child in licenses.Children)
            {
                Assert.Contains(child.ActionId, registered);
            }

            Assert.Contains(help.Items, entry => entry.ActionId == "Search Documentation...");
        }

        /// <summary>The documentation index covers repository markdown and searches content.</summary>
        [Fact]
        public void DocumentationIndex_IndexesRepositoryDocsAndSearchesContent()
        {
            string root = FindRoot();
            DocumentationIndex.ResetCacheForTests();
            Assert.True(DocumentationIndex.IndexedDocumentCount(root) >= 40);

            List<DocumentationSearchResult> notifications = DocumentationIndex.Search(root, "notification", 10);
            Assert.Contains(notifications, result => result.RelativePath == "docs/implementation/notifications-window.md");

            List<DocumentationSearchResult> contextMenu = DocumentationIndex.Search(root, "context menu", 10);
            Assert.Contains(contextMenu, result => result.RelativePath == "docs/implementation/gameobject-context-menu.md");

            List<DocumentationSearchResult> timeline = DocumentationIndex.Search(root, "NotificationCenter", 10);
            Assert.Contains(timeline, result => result.RelativePath == "docs/implementation/notifications-window.md");
            Assert.False(string.IsNullOrEmpty(timeline[0].Snippet));

            Assert.True(DocumentationIndex.TryReadDocument(root,
                "docs/implementation/notifications-window.md", out string content, out _));
            Assert.Contains("NotificationCenter", content, StringComparison.OrdinalIgnoreCase);
            Assert.False(DocumentationIndex.TryReadDocument(root, "../outside.md", out _, out string error));
            Assert.False(string.IsNullOrEmpty(error));
        }

        /// <summary>The Help documentation modal renders search results and an inline document viewer.</summary>
        [NativeImGuiFact]
        public void HelpDocumentationPopup_RendersSearchResultsAndDocumentViewer()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            HelpDocumentationPopup.ResetForTests();
            HelpDocumentationPopup.OpenSearch();
            HelpDocumentationPopup.SetQueryForTests("notification");
            ImDrawData searchData = session.RenderWindow(() =>
            {
                ImGui.Begin("HelpHost");
                HelpDocumentationPopup.Render(spaceWork);
                ImGui.End();
            });
            Assert.True(searchData.Valid != 0);
            Assert.True(HelpDocumentationPopup.ResultCount > 0);
            Assert.Equal("docs/implementation/notifications-window.md", HelpDocumentationPopup.FirstResultPath);

            HelpDocumentationPopup.OpenDocument(spaceWork, "docs/implementation/notifications-window.md");
            ImDrawData viewerData = session.RenderWindow(() =>
            {
                ImGui.Begin("HelpHost");
                HelpDocumentationPopup.Render(spaceWork);
                ImGui.End();
            });
            Assert.True(viewerData.Valid != 0);
            Assert.True(HelpDocumentationPopup.IsViewingDocument);
            Assert.Equal("docs/implementation/notifications-window.md", HelpDocumentationPopup.ViewingPath);
            Assert.True(HelpDocumentationPopup.ViewingLineCount > 10);
            HelpDocumentationPopup.ResetForTests();
        }
    }
}
