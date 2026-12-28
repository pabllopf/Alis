// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:HubImprovementTests.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Alis.App.Engine.Core;
using Alis.App.Engine.Hub;
using Alis.App.Engine.Hub.Entities;
using Alis.App.Engine.Hub.Sections;
using Alis.Extension.Graphic.Ui;
using Xunit;

namespace Alis.App.Engine.Test
{
    /// <summary>
    ///     Tests for the expanded Hub project catalog, project lifecycle service, release client,
    ///     editor installation manager, learning/community catalogs and section UI flows.
    /// </summary>
    public class HubImprovementTests : IDisposable
    {
        /// <summary>
        /// The list
        /// </summary>
        private readonly List<string> _tempDirectories = new List<string>();

        /// <summary>
        /// Creates the temp directory using the specified prefix
        /// </summary>
        /// <param name="prefix">The prefix</param>
        /// <returns>The path</returns>
        private string CreateTempDirectory(string prefix)
        {
            string path = Path.Combine(Path.GetTempPath(), "alis-hub-" + prefix + "-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            _tempDirectories.Add(path);
            return path;
        }

        /// <summary>
        /// Disposes this instance
        /// </summary>
        public void Dispose()
        {
            for (int i = 0; i < _tempDirectories.Count; i++)
            {
                try
                {
                    if (Directory.Exists(_tempDirectories[i]))
                    {
                        Directory.Delete(_tempDirectories[i], true);
                    }
                }
                catch
                {
                    // Best-effort cleanup for temporary test folders.
                }
            }
        }

        #region Project catalog

        /// <summary>
        /// Tests that project catalog round trips records and persists changes
        /// </summary>
        [Fact]
        public void ProjectCatalog_RoundTripsRecordsAndPersistsChanges()
        {
            string root = CreateTempDirectory("catalog");
            string storage = Path.Combine(root, "nested", "recent-projects.json");
            HubProjectCatalog catalog = new HubProjectCatalog(storage);

            Assert.True(catalog.Load());
            HubProjectRecord first = catalog.AddOrUpdate("Beta Project", Path.Combine(root, "beta"), "v1.2.0", "created");
            first.LastOpenedUtc = "2026-01-02T03:04:05.0000000Z";
            HubProjectRecord second = catalog.AddOrUpdate("Alpha Project", Path.Combine(root, "alpha"), "v1.10.0", "imported");
            second.LastOpenedUtc = "2026-01-01T03:04:05.0000000Z";
            Assert.True(catalog.SetPinned(second.Path, true));
            Assert.True(catalog.Save(out string saveError));
            Assert.Equal(string.Empty, saveError);

            HubProjectCatalog reloaded = new HubProjectCatalog(storage);
            Assert.True(reloaded.Load());
            List<HubProjectRecord> records = reloaded.GetRecords();
            Assert.Equal(2, records.Count);
            Assert.Equal("Alpha Project", records[0].Name);
            Assert.True(records[0].Pinned);
            Assert.Equal("imported", records[0].Source);
            Assert.Equal("v1.10.0", records[0].EditorVersion);
            Assert.Equal("Beta Project", records[1].Name);

            Assert.True(reloaded.Remove(records[0].Path));
            reloaded.Clear();
            Assert.Empty(reloaded.GetRecords());
            Assert.True(reloaded.Save(out _));
            HubProjectCatalog empty = new HubProjectCatalog(storage);
            Assert.True(empty.Load());
            Assert.Empty(empty.GetRecords());
        }

        /// <summary>
        /// Tests that project catalog corrupt file is backed up and recovers on next save
        /// </summary>
        [Fact]
        public void ProjectCatalog_CorruptFileIsBackedUpAndRecoversOnNextSave()
        {
            string root = CreateTempDirectory("corrupt");
            string storage = Path.Combine(root, "recent-projects.json");
            File.WriteAllText(storage, "{not valid json", Encoding.UTF8);

            HubProjectCatalog catalog = new HubProjectCatalog(storage);
            Assert.False(catalog.Load());
            Assert.NotEqual(string.Empty, catalog.LastError);
            Assert.Empty(catalog.GetRecords());
            Assert.True(File.Exists(storage + ".corrupt"));

            catalog.AddOrUpdate("Recovered", Path.Combine(root, "recovered"), "v1.0.0", "local");
            Assert.True(catalog.Save(out _));
            HubProjectCatalog loaded = new HubProjectCatalog(storage);
            Assert.True(loaded.Load());
            Assert.Single(loaded.GetRecords());
        }

        /// <summary>
        /// Tests that project catalog rejects unknown schema and deduplicates paths
        /// </summary>
        [Fact]
        public void ProjectCatalog_RejectsUnknownSchemaAndDeduplicatesPaths()
        {
            string root = CreateTempDirectory("schema");
            string storage = Path.Combine(root, "recent-projects.json");
            File.WriteAllText(storage, "{\"schemaVersion\":999,\"projects\":[]}", Encoding.UTF8);
            HubProjectCatalog invalid = new HubProjectCatalog(storage);
            Assert.False(invalid.Load());
            Assert.Contains("schema version", invalid.LastError, StringComparison.OrdinalIgnoreCase);

            string duplicatePath = Path.Combine(root, "same-game");
            string json = "{\"schemaVersion\":1,\"projects\":[" +
                          "{\"name\":\"Older\",\"path\":\"" + duplicatePath.Replace("\\", "\\\\") +
                          "\",\"editorVersion\":\"v1.0.0\",\"lastOpenedUtc\":\"2026-01-01T00:00:00.0000000Z\",\"pinned\":false,\"source\":\"local\"}," +
                          "{\"name\":\"Newer\",\"path\":\"" + duplicatePath.Replace("\\", "\\\\") +
                          "\",\"editorVersion\":\"v1.1.0\",\"lastOpenedUtc\":\"2026-02-01T00:00:00.0000000Z\",\"pinned\":true,\"source\":\"created\"}]}";
            File.WriteAllText(storage, json, Encoding.UTF8);
            HubProjectCatalog catalog = new HubProjectCatalog(storage);
            Assert.True(catalog.Load());
            List<HubProjectRecord> records = catalog.GetRecords();
            Assert.Single(records);
            Assert.Equal("Newer", records[0].Name);
            Assert.True(records[0].Pinned);
        }

        /// <summary>
        /// Tests that project catalog search filters and sorts with pinned first
        /// </summary>
        [Fact]
        public void ProjectCatalog_SearchFiltersAndSortsWithPinnedFirst()
        {
            string root = CreateTempDirectory("search");
            HubProjectCatalog catalog = new HubProjectCatalog(Path.Combine(root, "recent.json"));
            HubProjectRecord beta = catalog.AddOrUpdate("Beta", Path.Combine(root, "z-beta"), "v2.0.0", "created");
            HubProjectRecord alpha = catalog.AddOrUpdate("Alpha", Path.Combine(root, "a-alpha"), "v1.5.0", "imported");
            beta.LastOpenedUtc = "2026-03-01T00:00:00.0000000Z";
            alpha.LastOpenedUtc = "2026-01-01T00:00:00.0000000Z";
            catalog.SetPinned(alpha.Path, true);

            List<HubProjectRecord> recent = catalog.Search(string.Empty, HubProjectSortMode.Recent);
            Assert.Equal("Alpha", recent[0].Name);
            Assert.Equal("Beta", recent[1].Name);

            List<HubProjectRecord> byName = catalog.Search(string.Empty, HubProjectSortMode.Name);
            Assert.Equal("Alpha", byName[0].Name);

            List<HubProjectRecord> byVersion = catalog.Search(string.Empty, HubProjectSortMode.Version);
            Assert.Equal("Alpha", byVersion[0].Name);
            Assert.True(catalog.SetPinned(alpha.Path, false));
            byVersion = catalog.Search(string.Empty, HubProjectSortMode.Version);
            Assert.Equal("Beta", byVersion[0].Name);
            catalog.SetPinned(alpha.Path, true);

            List<HubProjectRecord> filtered = catalog.Search("imported");
            Assert.Single(filtered);
            Assert.Equal("Alpha", filtered[0].Name);
            Assert.Empty(catalog.Search("does-not-exist"));
        }

        /// <summary>
        /// Tests that project catalog add or update ignores empty paths and normalizes names
        /// </summary>
        [Fact]
        public void ProjectCatalog_AddOrUpdateIgnoresEmptyPathsAndNormalizesNames()
        {
            string root = CreateTempDirectory("normalize");
            HubProjectCatalog catalog = new HubProjectCatalog(Path.Combine(root, "recent.json"));
            Assert.Null(catalog.AddOrUpdate("Ignored", "  "));
            HubProjectRecord record = catalog.AddOrUpdate(string.Empty, Path.Combine(root, "my-game") + Path.DirectorySeparatorChar);
            Assert.NotNull(record);
            Assert.Equal("my-game", record.Name);
            Assert.False(string.IsNullOrEmpty(record.LastOpenedUtc));
            Assert.Null(catalog.Find(Path.Combine(root, "other")));
        }

        #endregion

        #region Project lifecycle service

        /// <summary>
        /// Tests that project service create scaffolds manifest scene script and extensions
        /// </summary>
        [Fact]
        public void ProjectService_CreateScaffoldsManifestSceneScriptAndExtensions()
        {
            string root = CreateTempDirectory("project-parent");
            HubProjectService service = new HubProjectService();
            HubProjectCreateResult result = service.Create(root, "MyGame", "v1.5.6");

            Assert.True(result.Success, result.Error);
            Assert.Equal("MyGame", result.Project.Name);
            Assert.True(Directory.Exists(result.ProjectPath));
            Assert.True(File.Exists(Path.Combine(result.ProjectPath, HubProjectService.ManifestFileName)));
            Assert.True(File.Exists(Path.Combine(result.ProjectPath, "Assets", "Scenes", "Main.scene.json")));
            Assert.True(File.Exists(Path.Combine(result.ProjectPath, "Assets", "Scripts", "PlayerController.cs")));
            Assert.True(File.Exists(Path.Combine(result.ProjectPath, "project.extensions.json")));
            Assert.True(result.Inspection.Valid);
            Assert.True(result.Inspection.HasManifest);
            Assert.Equal("MyGame", result.Inspection.Name);
            Assert.Equal("v1.5.6", result.Inspection.EditorVersion);
            Assert.Equal(1, result.Inspection.SceneCount);
            Assert.Equal(1, result.Inspection.ScriptCount);
            Assert.True(result.Inspection.AssetCount >= 2);
        }

        /// <summary>
        /// Tests that project service create validates names and existing folders and cleans up failures
        /// </summary>
        [Fact]
        public void ProjectService_CreateValidatesNamesAndExistingFoldersAndCleansUpFailures()
        {
            string root = CreateTempDirectory("invalid-project");
            HubProjectService service = new HubProjectService();

            HubProjectCreateResult emptyName = service.Create(root, "  ");
            Assert.False(emptyName.Success);
            Assert.NotEqual(string.Empty, emptyName.Error);

            HubProjectCreateResult badName = service.Create(root, "bad/name");
            Assert.False(badName.Success);

            HubProjectCreateResult emptyParent = service.Create(string.Empty, "Game");
            Assert.False(emptyParent.Success);

            HubProjectCreateResult first = service.Create(root, "Existing");
            Assert.True(first.Success);
            HubProjectCreateResult duplicate = service.Create(root, "Existing");
            Assert.False(duplicate.Success);
            Assert.Contains("already exists", duplicate.Error, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Tests that project service inspect reports missing folders and warnings
        /// </summary>
        [Fact]
        public void ProjectService_InspectReportsMissingFoldersAndWarnings()
        {
            HubProjectService service = new HubProjectService();
            Assert.False(service.Inspect("", out HubProjectInspection empty));
            Assert.NotEqual(string.Empty, empty.Error);

            string missing = Path.Combine(CreateTempDirectory("missing-parent"), "missing");
            Assert.False(service.Inspect(missing, out HubProjectInspection missingInspection));
            Assert.Contains("does not exist", missingInspection.Error, StringComparison.OrdinalIgnoreCase);

            string legacy = CreateTempDirectory("legacy-project");
            Assert.True(service.Inspect(legacy, out HubProjectInspection legacyInspection));
            Assert.True(legacyInspection.Valid);
            Assert.False(legacyInspection.HasManifest);
            Assert.NotEmpty(legacyInspection.Warnings);
        }

        /// <summary>
        /// Tests that project service import validates folder and clone sources
        /// </summary>
        [Fact]
        public void ProjectService_ImportValidatesFolderAndCloneSources()
        {
            string root = CreateTempDirectory("import");
            HubProjectService service = new HubProjectService();
            Assert.True(service.Import(root, out HubProjectInspection inspection));
            Assert.True(inspection.Valid);

            Assert.True(HubProjectService.IsSupportedCloneSource("https://github.com/pabllopf/Alis.git", out _));
            Assert.True(HubProjectService.IsSupportedCloneSource("git@github.com:pabllopf/Alis.git", out _));
            Assert.False(HubProjectService.IsSupportedCloneSource("", out string emptyError));
            Assert.NotEqual(string.Empty, emptyError);
            Assert.False(HubProjectService.IsSupportedCloneSource("--upload-pack=evil", out _));
            Assert.False(HubProjectService.IsSupportedCloneSource("ftp://example.com/repo", out _));

            string localRepo = Path.Combine(root, "local-repo");
            Directory.CreateDirectory(Path.Combine(localRepo, ".git"));
            Assert.True(HubProjectService.IsSupportedCloneSource(localRepo, out _));

            HubCloneResult invalidClone = service.CloneRepository("not a repo", root, "CloneTarget");
            Assert.False(invalidClone.Success);
            HubCloneResult existingDestination = service.CloneRepository(localRepo, root, "local-repo");
            Assert.False(existingDestination.Success);
            Assert.Contains("already exists", existingDestination.Error, StringComparison.OrdinalIgnoreCase);
        }

        #endregion

        #region Release service and installation manager

        /// <summary>
        /// Tests that release service parses sorts and skips invalid entries
        /// </summary>
        [Fact]
        public void ReleaseService_ParsesSortsAndSkipsInvalidEntries()
        {
            const string json = "[" +
                                "{\"tag_name\":\"v1.2.0\",\"name\":\"One Two\",\"body\":\"Notes\",\"html_url\":\"https://example.com/1\",\"draft\":false,\"prerelease\":true}," +
                                "{\"name\":\"Missing Tag\"}," +
                                "42," +
                                "{\"tag_name\":\"v1.10.0\",\"name\":\"\",\"published_at\":\"2026-01-01T00:00:00Z\"}," +
                                "{\"tag_name\":\"v1.9.0\",\"draft\":true}]";

            Assert.True(HubReleaseService.TryParseReleases(json, out List<HubReleaseInfo> releases, out string error));
            Assert.Equal(string.Empty, error);
            Assert.Equal(3, releases.Count);
            Assert.Equal("v1.10.0", releases[0].Tag);
            Assert.Equal("v1.10.0", releases[0].Name);
            Assert.Equal(HubContentCatalog.ReleasesUrl, releases[0].HtmlUrl);
            Assert.Equal("v1.9.0", releases[1].Tag);
            Assert.Equal("v1.2.0", releases[2].Tag);
            Assert.True(releases[2].Prerelease);

            Assert.False(HubReleaseService.TryParseReleases("", out _, out string emptyError));
            Assert.NotEqual(string.Empty, emptyError);
            Assert.False(HubReleaseService.TryParseReleases("{}", out _, out string objectError));
            Assert.NotEqual(string.Empty, objectError);
            Assert.False(HubReleaseService.TryParseReleases("not-json", out _, out string parseError));
            Assert.NotEqual(string.Empty, parseError);
        }

        /// <summary>
        /// Tests that release service compares versions numerically
        /// </summary>
        [Fact]
        public void ReleaseService_ComparesVersionsNumerically()
        {
            Assert.True(HubReleaseService.CompareVersionTags("v1.10.0", "v1.2.0") > 0);
            Assert.True(HubReleaseService.CompareVersionTags("1.2", "v1.2.0") < 0);
            Assert.Equal(0, HubReleaseService.CompareVersionTags("V1.2.0", "v1.2.0"));
            Assert.True(HubReleaseService.CompareVersionTags("v2.0.0-beta", "v2.0.0-alpha") > 0);
        }

        /// <summary>
        /// Tests that release service fetch handles success http failure and cancellation
        /// </summary>
        /// <exception cref="HttpRequestException">offline</exception>
        [Fact]
        public async Task ReleaseService_FetchHandlesSuccessHttpFailureAndCancellation()
        {
            const string json = "[{\"tag_name\":\"v2.0.0\",\"name\":\"Release 2\"}]";
            using HubReleaseService success = new HubReleaseService("https://example.test/releases",
                new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                }));
            HubReleaseFetchResult successResult = await success.FetchReleasesAsync();
            Assert.True(successResult.Success);
            Assert.Equal(200, successResult.StatusCode);
            Assert.Single(successResult.Releases);
            Assert.Equal("v2.0.0", successResult.Releases[0].Tag);

            using HubReleaseService failure = new HubReleaseService("https://example.test/releases",
                new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                {
                    Content = new StringContent("service unavailable")
                }));
            HubReleaseFetchResult failureResult = await failure.FetchReleasesAsync();
            Assert.False(failureResult.Success);
            Assert.Equal(503, failureResult.StatusCode);
            Assert.Contains("503", failureResult.Error);

            using HubReleaseService throwing = new HubReleaseService("https://example.test/releases",
                new StubHttpHandler(_ => throw new HttpRequestException("offline")));
            HubReleaseFetchResult throwingResult = await throwing.FetchReleasesAsync();
            Assert.False(throwingResult.Success);
            Assert.Contains("offline", throwingResult.Error);

            using CancellationTokenSource cancellation = new CancellationTokenSource();
            cancellation.Cancel();
            using HubReleaseService canceled = new HubReleaseService("https://example.test/releases",
                new StubHttpHandler(request =>
                {
                    request.Options.ToString();
                    cancellation.Token.ThrowIfCancellationRequested();
                    return new HttpResponseMessage(HttpStatusCode.OK);
                }));
            HubReleaseFetchResult canceledResult = await canceled.FetchReleasesAsync(cancellation.Token);
            Assert.False(canceledResult.Success);
            Assert.Contains("cancel", canceledResult.Error, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Tests that installation manager scans sorts deletes inside root only and detects latest
        /// </summary>
        [Fact]
        public void InstallationManager_ScansSortsDeletesInsideRootOnlyAndDetectsLatest()
        {
            string root = CreateTempDirectory("installs");
            Directory.CreateDirectory(Path.Combine(root, "v1.2.0"));
            Directory.CreateDirectory(Path.Combine(root, "v1.10.0"));
            File.WriteAllText(Path.Combine(root, "v9.9.9"), "not a directory");
            HubEditorInstallationManager manager = new HubEditorInstallationManager(root);

            List<InstalledVersion> installed = manager.ScanInstalled();
            Assert.Equal(2, installed.Count);
            Assert.Equal("v1.10.0", installed[0].Version);
            Assert.Equal("v1.2.0", installed[1].Version);
            Assert.True(manager.IsLatestInstalled("v1.10.0", installed));
            Assert.False(manager.IsLatestInstalled("v1.2.0", installed));

            string outside = CreateTempDirectory("outside-install");
            Assert.False(manager.TryDelete(outside, out string outsideError));
            Assert.Contains("outside", outsideError, StringComparison.OrdinalIgnoreCase);
            Assert.True(Directory.Exists(outside));

            Assert.True(manager.TryDelete(Path.Combine(root, "v1.2.0"), out string deleteError));
            Assert.Equal(string.Empty, deleteError);
            Assert.False(Directory.Exists(Path.Combine(root, "v1.2.0")));
            Assert.False(manager.TryDelete(Path.Combine(root, "v1.2.0"), out _));
            Assert.Single(manager.ScanInstalled());
        }

        /// <summary>
        /// Tests that installation manager builds safe installer arguments and finds bundled installer
        /// </summary>
        [Fact]
        public void InstallationManager_BuildsSafeInstallerArgumentsAndFindsBundledInstaller()
        {
            string root = CreateTempDirectory("manager");
            string installerDirectory = Path.Combine(root, "Installer", "nested");
            Directory.CreateDirectory(installerDirectory);
            string installerPath = Path.Combine(installerDirectory,
                OperatingSystem.IsWindows() ? "Alis.App.Installer.exe" : "Alis.App.Installer");
            File.WriteAllText(installerPath, "stub");
            Assert.Equal(installerPath, HubEditorInstallationManager.FindInstallerPath(root));

            string installRoot = Path.Combine(root, "Editor");
            Assert.True(HubEditorInstallationManager.TryBuildInstallerStartInfo(installerPath, "v2.0.0", installRoot,
                out System.Diagnostics.ProcessStartInfo startInfo, out string error));
            Assert.Equal(string.Empty, error);
            Assert.Equal(installerPath, startInfo.FileName);
            Assert.Contains("-versionToInstall", startInfo.ArgumentList);
            Assert.Contains("v2.0.0", startInfo.ArgumentList);
            Assert.Contains(installRoot, startInfo.ArgumentList);

            Assert.False(HubEditorInstallationManager.TryBuildInstallerStartInfo(installerPath, "v2;rm -rf", installRoot,
                out _, out string versionError));
            Assert.Contains("invalid characters", versionError, StringComparison.OrdinalIgnoreCase);
            Assert.False(HubEditorInstallationManager.TryBuildInstallerStartInfo(Path.Combine(root, "missing"), "v2.0.0",
                installRoot, out _, out string missingError));
            Assert.Contains("not found", missingError, StringComparison.OrdinalIgnoreCase);
            Assert.Null(HubEditorInstallationManager.FindInstallerPath(CreateTempDirectory("no-installer")));
        }

        /// <summary>
        /// Tests that installation section fetch failure can be retried non blocking
        /// </summary>
        [Fact]
        public async Task InstallationSection_FetchFailureCanBeRetriedNonBlocking()
        {
            string root = CreateTempDirectory("section-installs");
            HubEditorInstallationManager manager = new HubEditorInstallationManager(root);
            int attempts = 0;
            const string releases = "[{\"tag_name\":\"v2.0.0\",\"name\":\"Two\"},{\"tag_name\":\"v1.9.0\",\"draft\":true},{\"tag_name\":\"v1.8.0\"}]";
            using HubReleaseService service = new HubReleaseService("https://example.test/releases",
                new StubHttpHandler(_ =>
                {
                    attempts++;
                    if (attempts == 1)
                    {
                        return new HttpResponseMessage(HttpStatusCode.InternalServerError)
                        {
                            Content = new StringContent("server error")
                        };
                    }

                    return new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(releases, Encoding.UTF8, "application/json")
                    };
                }));
            EditorInstallationSection section = new EditorInstallationSection(new SpaceWork(), manager, service);
            try
            {
                section.BeginReleaseFetch();
                Assert.True(section.IsLoadingReleases);
                await section.WaitForReleaseFetchAsync();
                Assert.False(section.IsLoadingReleases);
                Assert.True(section.ReleaseError);
                Assert.Empty(section.versions);
                Assert.Contains("500", section.ReleaseStatus);

                section.RefreshAvailableVersions();
                await section.WaitForReleaseFetchAsync();
                Assert.False(section.ReleaseError);
                Assert.Equal(2, section.versions.Length);
                Assert.Equal("v2.0.0", section.versions[0]);
                Assert.Equal("v1.8.0", section.versions[1]);
                Assert.Equal(2, section.AvailableReleases.Count);
                Assert.Contains("2", section.ReleaseStatus);
            }
            finally
            {
                section.OnDestroy();
            }
        }

        /// <summary>
        /// Tests that installation section start and delete flows report structured feedback
        /// </summary>
        [Fact]
        public void InstallationSection_StartAndDeleteFlowsReportStructuredFeedback()
        {
            string root = CreateTempDirectory("section-delete");
            string installRoot = Path.Combine(root, "Editor");
            string installedPath = Path.Combine(installRoot, "v1.0.0");
            Directory.CreateDirectory(installedPath);
            HubEditorInstallationManager manager = new HubEditorInstallationManager(installRoot);
            using HubReleaseService service = new HubReleaseService("https://example.test/releases",
                new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("[]")
                }));
            EditorInstallationSection section = new EditorInstallationSection(new SpaceWork(), manager, service);
            try
            {
                section.OnInit();
                Assert.Single(section.InstalledVersions);
                InstalledVersion installed = section.InstalledVersions[0];
                Assert.True(section.ConfirmDeleteInstallation(installed, out string deleteError));
                Assert.Equal(string.Empty, deleteError);
                Assert.Empty(section.InstalledVersions);
                Assert.False(section.FeedbackIsError);
                Assert.True(section.Feedback.Contains("v1.0.0", StringComparison.OrdinalIgnoreCase));

                InstalledVersion outside = new InstalledVersion("v9.0.0", "2026-01-01",
                    CreateTempDirectory("outside-delete"));
                Assert.False(section.ConfirmDeleteInstallation(outside, out string outsideError));
                Assert.NotEqual(string.Empty, outsideError);
                Assert.True(section.FeedbackIsError);

                Assert.False(section.TryStartInstallation("   "));
                Assert.True(section.FeedbackIsError);
                Assert.False(section.TryStartInstallation("bad version;rm"));
                Assert.True(section.FeedbackIsError);
            }
            finally
            {
                section.OnDestroy();
            }
        }

        #endregion

        #region Learning and community content

        /// <summary>
        /// Tests that content catalog provides curated searchable resources and categories
        /// </summary>
        [Fact]
        public void ContentCatalog_ProvidesCuratedSearchableResourcesAndCategories()
        {
            List<HubContentResource> learning = HubContentCatalog.CreateLearningResources();
            List<HubContentResource> community = HubContentCatalog.CreateCommunityResources();
            Assert.True(learning.Count >= 12);
            Assert.True(community.Count >= 8);

            Assert.Contains(learning, item => item.Kind == HubContentKind.Tutorial);
            Assert.Contains(learning, item => item.Kind == HubContentKind.Documentation);
            Assert.Contains(learning, item => item.Kind == HubContentKind.Video);
            Assert.Contains(learning, item => item.Kind == HubContentKind.Tip);
            Assert.All(learning, item => Assert.StartsWith("https://", item.Url));
            Assert.All(community, item => Assert.StartsWith("https://", item.Url));
            Assert.All(community, item => Assert.Equal(HubContentKind.Community, item.Kind));

            List<HubContentResource> search = HubContentCatalog.Search(learning, "mcp");
            Assert.NotEmpty(search);
            Assert.All(search, item => Assert.True(item.Matches("mcp")));
            Assert.Empty(HubContentCatalog.Search(learning, "no-such-learning-topic"));
            Assert.Empty(HubContentCatalog.Search(null, "anything"));
            Assert.NotEmpty(HubContentCatalog.Search(learning, "documentation", HubContentKind.Documentation));

            List<string> categories = HubContentCatalog.GetCategories(community);
            Assert.Contains("Samples", categories);
            Assert.Contains("Support", categories);
            Assert.Equal(categories.Count, new HashSet<string>(categories).Count);
            Assert.Empty(HubContentCatalog.GetCategories(null));
            Assert.False(learning[0].Matches(null, HubContentKind.Community));
        }

        /// <summary>
        /// Tests that hub shell launcher rejects unsafe urls and builds platform commands
        /// </summary>
        [Fact]
        public void HubShellLauncher_RejectsUnsafeUrlsAndBuildsPlatformCommands()
        {
            Assert.False(HubShellLauncher.TryOpenUrl(null, out string nullError));
            Assert.NotEqual(string.Empty, nullError);
            Assert.False(HubShellLauncher.TryOpenUrl("javascript:alert(1)", out string scriptError));
            Assert.NotEqual(string.Empty, scriptError);
            Assert.False(HubShellLauncher.TryOpenUrl("file:///etc/passwd", out string fileError));
            Assert.NotEqual(string.Empty, fileError);
            Assert.False(HubShellLauncher.TryOpenUrl("ftp://example.com/file", out _));
            Assert.False(HubShellLauncher.TryOpenFolder(Path.Combine(Path.GetTempPath(), "alis-missing-" + Guid.NewGuid().ToString("N")), out string missingError));
            Assert.NotEqual(string.Empty, missingError);

            HubProcessCommand windows = HubShellLauncher.BuildOpenFolderCommand("/tmp/project", "windows");
            Assert.Equal("explorer.exe", windows.FileName);
            Assert.Equal("/tmp/project", windows.Arguments[0]);
            HubProcessCommand macOS = HubShellLauncher.BuildOpenFolderCommand("/tmp/project", "macos");
            Assert.Equal("/usr/bin/open", macOS.FileName);
            HubProcessCommand linux = HubShellLauncher.BuildOpenFolderCommand("/tmp/project", "linux");
            Assert.Equal("xdg-open", linux.FileName);

            HubProcessCommand terminalWindows = HubShellLauncher.BuildOpenTerminalCommand("/tmp/project", "windows");
            Assert.Contains("/tmp/project", terminalWindows.Arguments);
            HubProcessCommand terminalMac = HubShellLauncher.BuildOpenTerminalCommand("/tmp/project", "macos");
            Assert.Equal("Terminal", terminalMac.Arguments[1]);
            HubProcessCommand terminalLinux = HubShellLauncher.BuildOpenTerminalCommand("/tmp/project", "linux");
            Assert.Equal("x-terminal-emulator", terminalLinux.FileName);
        }

        /// <summary>
        /// Tests that learn and community sections handle invalid resource open requests
        /// </summary>
        [Fact]
        public void LearnAndCommunitySections_HandleInvalidResourceOpenRequests()
        {
            SpaceWork spaceWork = new SpaceWork();
            LearnSection learn = new LearnSection(spaceWork);
            try
            {
                Assert.NotEmpty(learn.Resources);
                Assert.False(learn.OpenResource(null));
                Assert.True(learn.FeedbackIsError);
                HubContentResource invalid = new HubContentResource
                {
                    Id = "bad-url",
                    Title = "Invalid",
                    Url = "javascript:alert(1)"
                };
                Assert.False(learn.OpenResource(invalid));
                Assert.True(learn.FeedbackIsError);
                Assert.NotEqual(string.Empty, learn.Feedback);
            }
            finally
            {
                learn.OnDestroy();
            }

            CommunitySection community = new CommunitySection(spaceWork);
            try
            {
                Assert.NotEmpty(community.Resources);
                Assert.NotNull(community.gallery);
                Assert.False(community.OpenResource(null));
                Assert.True(community.FeedbackIsError);
                HubContentResource invalid = new HubContentResource
                {
                    Id = "bad-url",
                    Title = "Invalid",
                    Url = "ftp://example.com"
                };
                Assert.False(community.OpenResource(invalid));
                Assert.NotEmpty(community.Feedback);
            }
            finally
            {
                community.OnDestroy();
            }
        }

        /// <summary>
        /// Tests that hub window notifications can be shown and dismissed
        /// </summary>
        [Fact]
        public void HubWindow_NotificationsCanBeShownAndDismissed()
        {
            SpaceWork spaceWork = new SpaceWork();
            HubWindow window = spaceWork.HubWindow;
            window.Notify("Saved project");
            Assert.Equal("Saved project", window.Notification);
            Assert.False(window.NotificationIsError);
            window.Notify("Something failed", true);
            Assert.True(window.NotificationIsError);
            window.DismissNotification();
            Assert.Equal(string.Empty, window.Notification);
        }

        #endregion

        #region Native ImGui rendering

        /// <summary>
        /// Hubs the sections render projects popups and all shell sections
        /// </summary>
        [NativeImGuiFact]
        public void HubSections_RenderProjectsPopupsAndAllShellSections()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            ProjectsSection projects = new ProjectsSection(spaceWork);
            try
            {
                projects.RequestCreateProject();
                projects.RequestImportProject();
                projects.RequestCloneProject();
                for (int i = 0; i < 3; i++)
                {
                    session.RenderWindow(() =>
                    {
                        ImGui.Begin("ProjectsTest");
                        projects.OnRender(1f);
                        ImGui.End();
                    });
                }

                projects.searchQuery = "missing-project";
                session.RenderWindow(() =>
                {
                    ImGui.Begin("ProjectsTest");
                    projects.OnRender(1f);
                    ImGui.End();
                });
            }
            finally
            {
                projects.OnDestroy();
            }
        }

        /// <summary>
        /// Hubs the sections render install popups and delete confirmation
        /// </summary>
        [NativeImGuiFact]
        public void HubSections_RenderInstallPopupsAndDeleteConfirmation()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            string root = CreateTempDirectory("native-installs");
            string installRoot = Path.Combine(root, "Editor");
            Directory.CreateDirectory(Path.Combine(installRoot, "v1.0.0"));
            HubEditorInstallationManager manager = new HubEditorInstallationManager(installRoot);
            using HubReleaseService service = new HubReleaseService("https://example.test/releases",
                new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("[{\"tag_name\":\"v2.0.0\",\"name\":\"Two\"}]", Encoding.UTF8,
                        "application/json")
                }));
            EditorInstallationSection section = new EditorInstallationSection(spaceWork, manager, service);
            try
            {
                section.OnInit();
                section.RequestInstallPopup();
                section.WaitForReleaseFetchAsync().GetAwaiter().GetResult();
                for (int i = 0; i < 3; i++)
                {
                    session.RenderWindow(() =>
                    {
                        ImGui.Begin("InstallsTest");
                        section.OnRender(1f);
                        ImGui.End();
                    });
                }

                section.RequestDeleteInstallation(section.InstalledVersions[0]);
                for (int i = 0; i < 3; i++)
                {
                    session.RenderWindow(() =>
                    {
                        ImGui.Begin("InstallsTest");
                        section.OnRender(1f);
                        ImGui.End();
                    });
                }
            }
            finally
            {
                section.OnDestroy();
            }
        }

        /// <summary>
        /// Hubs the sections render learn and community resources with preview
        /// </summary>
        [NativeImGuiFact]
        public void HubSections_RenderLearnAndCommunityResourcesWithPreview()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            LearnSection learn = new LearnSection(spaceWork);
            CommunitySection community = new CommunitySection(spaceWork);
            try
            {
                for (int i = 0; i < 4; i++)
                {
                    session.RenderWindow(() =>
                    {
                        ImGui.Begin("LearnTest");
                        learn.OnRender(1f);
                        ImGui.End();
                    });
                }

                for (int i = 0; i < 3; i++)
                {
                    session.RenderWindow(() =>
                    {
                        ImGui.Begin("CommunityTest");
                        community.OnRender(1f);
                        ImGui.End();
                    });
                }
            }
            finally
            {
                learn.OnDestroy();
                community.OnDestroy();
            }
        }

        /// <summary>
        /// Hubs the window renders all sections and modals
        /// </summary>
        [NativeImGuiFact]
        public void HubWindow_RendersAllSectionsAndModals()
        {
            using NativeImGuiSession session = NativeImGuiSession.Create();
            SpaceWork spaceWork = session.CreateSpaceWorkWithFonts();
            HubWindow window = spaceWork.HubWindow;
            window.OnInit();
            for (int section = 0; section < 4; section++)
            {
                window.SelectSection(section);
                session.RenderWindow(() => window.OnRender(1f));
            }

            window.RequestAbout();
            window.RequestPreferences();
            window.Notify("Hub ready");
            for (int i = 0; i < 3; i++)
            {
                session.RenderWindow(() => window.OnRender(1f));
            }

            window.DismissNotification();
            session.RenderWindow(() => window.OnRender(1f));
            window.OnDestroy();
        }

        #endregion

        /// <summary>
        /// The stub http handler class
        /// </summary>
        /// <seealso cref="HttpMessageHandler"/>
        private sealed class StubHttpHandler : HttpMessageHandler
        {
            /// <summary>
            /// The handler
            /// </summary>
            private readonly Func<HttpRequestMessage, HttpResponseMessage> _handler;

            /// <summary>
            /// Initializes a new instance of the <see cref="StubHttpHandler"/> class
            /// </summary>
            /// <param name="handler">The handler</param>
            public StubHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
            {
                _handler = handler;
            }

            /// <summary>
            /// Sends the request
            /// </summary>
            /// <param name="request">The request</param>
            /// <param name="cancellationToken">The cancellation token</param>
            /// <returns>A task containing the http response message</returns>
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.FromResult(_handler(request));
            }
        }
    }
}
