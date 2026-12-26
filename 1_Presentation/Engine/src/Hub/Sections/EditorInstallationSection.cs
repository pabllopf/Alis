// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:EditorInstallationSection.cs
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
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security;
using System.Text.Json;
using System.Threading.Tasks;
using Alis.App.Engine.Core;
using Alis.App.Engine.Hub.Entities;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Logging;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Graphic.Ui;

namespace Alis.App.Engine.Hub.Sections
{
    /// <summary>
    ///     The editor installation section class
    /// </summary>
    /// <seealso cref="ASection" />
    public class EditorInstallationSection : ASection
    {
        /// <summary>
        /// The get environment variable
        /// </summary>
        private static readonly string ReleasesApiUrl = Environment.GetEnvironmentVariable("GITHUB_RELEASES_API_URL") ?? new UriBuilder("https", "api.github.com", -1, "/repos/pabllopf/Alis/releases").Uri.ToString();

        /// <summary>
        /// The installed version
        /// </summary>
        private List<InstalledVersion> installedVersions = new List<InstalledVersion>();

        /// <summary>
        ///     The is visible
        /// </summary>
        public bool IsVisible;

        /// <summary>
        ///     The selected version index
        /// </summary>
        internal int selectedVersionIndex;

        /// <summary>
        ///     The empty
        /// </summary>
        internal string[] versions = Array.Empty<string>();

        /// <summary>
        ///     Initializes a new instance of the <see cref="EditorInstallationSection" /> class
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        public EditorInstallationSection(SpaceWork spaceWork) : base(spaceWork)
        {
        }

        private bool versionsLoaded;

        /// <summary>
        ///     Installs the new version
        /// </summary>
        private void InstallNewVersion()
        {
            EnsureVersionsLoaded();
            ImGui.OpenPopup(Loc.T("Install New Version"));
        }

        private void EnsureVersionsLoaded()
        {
            if (versionsLoaded)
            {
                return;
            }

            versionsLoaded = true;
            if (OperatingSystem.IsBrowser())
            {
                versions = Array.Empty<string>();
                return;
            }

            try
            {
                List<string> availableVersions = FetchAvailableVersionsAsync().GetAwaiter().GetResult();
                versions = availableVersions.ToArray();
            }
            catch (Exception exception)
            {
                Logger.Info("Unable to fetch available editor versions: " + exception.Message);
                versions = Array.Empty<string>();
            }
        }

        /// <summary>
        ///     Renders the install new version popup
        /// </summary>
        internal void RenderInstallNewVersionPopup()
        {
            ImGui.SetNextWindowSize(new Vector2F(500, 250));
            ImGui.SetNextWindowPos(new Vector2F(ImGui.GetIo().DisplaySize.X / 2 - 250, ImGui.GetIo().DisplaySize.Y / 2 - 125));
            if (ImGui.BeginPopupModal(Loc.T("Install New Version"), ref IsVisible, ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove))
            {
                if (versions.Length == 0)
                {
                    ImGui.Text(Loc.T("No versions available."));
                    ImGui.Separator();
                    if (ImGui.Button(Loc.T("Close")))
                    {
                        ImGui.CloseCurrentPopup();
                        IsVisible = false;
                    }

                    ImGui.EndPopup();
                    return;
                }

                ImGui.Text(Loc.T("Select the version to install:"));
                ImGui.Separator();

                ImGui.SetNextItemWidth(100);
                if (ImGui.BeginCombo(Loc.T("Version"), $"{versions[selectedVersionIndex]}", ImGuiComboFlags.HeightLarge))
                {
                    for (int i = 0; i < versions.Length; i++)
                    {
                        if (ImGui.Selectable($"{versions[i]}"))
                        {
                            selectedVersionIndex = i;
                        }
                    }

                    ImGui.EndCombo();
                }

                ImGui.Separator();

                if (ImGui.Button(Loc.T("Install")))
                {
                    string selectedVersion = versions[selectedVersionIndex];
                    StartInstallation(selectedVersion);
                    ImGui.CloseCurrentPopup();
                    IsVisible = false;
                }

                ImGui.SameLine();

                if (ImGui.Button(Loc.T("Cancel")))
                {
                    ImGui.CloseCurrentPopup();
                    IsVisible = false;
                }

                ImGui.EndPopup();
            }
        }

        /// <summary>
        ///     Starts the installation using the specified version
        /// </summary>
        /// <param name="version">The version</param>
        internal void StartInstallation(string version)
        {
            if (OperatingSystem.IsBrowser())
            {
                Logger.Info("Installing editors is not available in the browser host.");
                return;
            }

            string installerPath = GetInstallerPath();

            if (!string.IsNullOrEmpty(installerPath) && File.Exists(installerPath))
            {
                string installRoot = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Editor");
                Process.Start(new ProcessStartInfo
                {
                    FileName = installerPath,
                    Arguments = $"-versionToInstall \"{version.Replace("\"", string.Empty)}\" -installDir \"{installRoot.Replace("\"", string.Empty)}\"",
                    UseShellExecute = true
                });
            }
            else
            {
                Logger.Info("Installer not found at: " + installerPath);
            }
        }

        /// <summary>
        ///     Gets the installer path
        /// </summary>
        /// <returns>The installer path or null when the optional installer bundle is absent.</returns>
        private static string GetInstallerPath()
        {
            string basePath = AppDomain.CurrentDomain.BaseDirectory;
            string installerPath = Path.Combine(basePath, "Installer");
            if (!Directory.Exists(installerPath))
            {
                return null;
            }

            string searchPattern = OperatingSystem.IsWindows() ? "Alis.App.Installer.exe" : "Alis.App.Installer";
            string[] files = Directory.GetFiles(installerPath, searchPattern, SearchOption.AllDirectories);
            return files.Length == 0 ? null : files[0];
        }


        /// <summary>
        ///     Reveals the in finder using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        internal void RevealInFinder(string path)
        {
            if (OperatingSystem.IsBrowser())
            {
                return;
            }

            ValidateFilePath(path);
            Process.Start(new ProcessStartInfo("/usr/bin/open", path) { UseShellExecute = true });
        }

        /// <summary>
        ///     Opens the in terminal using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        internal void OpenInTerminal(string path)
        {
            if (OperatingSystem.IsBrowser())
            {
                return;
            }

            ValidateFilePath(path);
            Process.Start(new ProcessStartInfo("/usr/bin/open", "-a Terminal " + path) { UseShellExecute = true });
        }

        /// <summary>
        ///     Validates that a file path is safe to use with shell commands
        /// </summary>
        /// <param name="path">The path to validate</param>
        private static void ValidateFilePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Path cannot be null or empty.", nameof(path));
            }

            string[] dangerousChars = { ";", "|", "&", "$", "`", "(", ")", "{", "}", "<", ">", "?", "*", "[", "]", "\\", "\"" };
            foreach (string charSeq in dangerousChars)
            {
                if (path.Contains(charSeq))
                {
                    throw new SecurityException($"Path contains potentially dangerous characters: {charSeq}");
                }
            }
        }

        /// <summary>
        ///     Deletes the installation using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        private static void DeleteInstallation(string path)
        {
            if (OperatingSystem.IsBrowser())
            {
                return;
            }

            Directory.Delete(path, true);
        }

        /// <summary>
        ///     Ons the init
        /// </summary>
        public override void OnInit()
        {
            DetectInstalledVersions();
        }

        /// <summary>
        ///     Fetches the available versions
        /// </summary>
        /// <returns>The version list</returns>
        private static async Task<List<string>> FetchAvailableVersionsAsync()
        {
            List<string> versionList = new List<string>();

            using HttpClient client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(5);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Alis-Hub");

            using HttpResponseMessage response = await client.GetAsync(ReleasesApiUrl);
            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync();
            using JsonDocument document = JsonDocument.Parse(json);

            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return versionList;
            }

            foreach (JsonElement release in document.RootElement.EnumerateArray())
            {
                if (release.TryGetProperty("tag_name", out JsonElement tag) &&
                    (tag.ValueKind == JsonValueKind.String))
                {
                    string version = tag.GetString();
                    if (!string.IsNullOrWhiteSpace(version))
                    {
                        versionList.Add(version);
                    }
                }
            }

            return versionList;
        }

        /// <summary>
        ///     Detects the installed versions
        /// </summary>
        internal void DetectInstalledVersions()
        {
            installedVersions = new List<InstalledVersion>();
            if (OperatingSystem.IsBrowser())
            {
                return;
            }

            string dirProject = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Editor");
            if (!Directory.Exists(dirProject))
            {
                return;
            }

            string[] directories = Directory.GetDirectories(dirProject, "v*", SearchOption.TopDirectoryOnly);

            Array.Sort(directories, (a, b) => string.Compare(b, a, StringComparison.Ordinal));

            foreach (string directory in directories)
            {
                string version = Path.GetFileName(directory);
                string releaseDate = Directory.GetCreationTime(directory).ToString("yyyy-MM-dd");
                installedVersions.Add(new InstalledVersion(version, releaseDate, directory));
            }
        }

        /// <summary>
        ///     Ons the start
        /// </summary>
        public override void OnStart()
        {
        }

        /// <summary>
        ///     Ons the update
        /// </summary>
        public override void OnUpdate()
        {
        }

        /// <summary>
        ///     Ons the render
        /// </summary>
       public override void OnRender(float scale)
        {
            DetectInstalledVersions();

            if (ImGui.Button(Loc.T("Install New Version")))
            {
                InstallNewVersion();
            }

            RenderInstallNewVersionPopup();

            ImGui.NewLine();

            RenderInstallationsTable();
        }

        /// <summary>
        ///     Renders the installations table
        /// </summary>
        internal void RenderInstallationsTable()
        {
            if (!ImGui.BeginTable("InstallsTable", 3, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg))
            {
                return;
            }

            ImGui.TableSetupColumn(Loc.T("Version") + "##colVersion", ImGuiTableColumnFlags.WidthFixed, 100);
            ImGui.TableSetupColumn(Loc.T("Installation Date") + "##colDate", ImGuiTableColumnFlags.WidthFixed, 150);
            ImGui.TableSetupColumn(Loc.T("Actions") + "##colActions", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableHeadersRow();

            foreach (InstalledVersion version in installedVersions)
            {
                RenderInstallationRow(version);
            }

            ImGui.EndTable();
        }

        /// <summary>
        ///     Renders a single installation row
        /// </summary>
        internal void RenderInstallationRow(InstalledVersion version)
        {
            ImGui.TableNextRow();

            ImGui.TableSetColumnIndex(0);
            ImGui.Text(version.Version);

            ImGui.TableSetColumnIndex(1);
            ImGui.Text(version.ReleaseDate);

            ImGui.TableSetColumnIndex(2);

            if (ImGui.Button(Loc.T("Actions") + $"##{version.Version}"))
            {
                ImGui.OpenPopup($"ActionsPopup##{version.Version}");
            }

            if (ImGui.BeginPopup($"ActionsPopup##{version.Version}"))
            {
                if (ImGui.MenuItem(Loc.T("Reveal in Finder")))
                {
                    RevealInFinder(version.InstallPath);
                }

                if (ImGui.MenuItem(Loc.T("Open in Terminal")))
                {
                    OpenInTerminal(version.InstallPath);
                }

                if (ImGui.MenuItem(Loc.T("Delete")))
                {
                    DeleteInstallation(version.InstallPath);
                }

                ImGui.EndPopup();
            }
        }

        /// <summary>
        ///     Ons the destroy
        /// </summary>
        public override void OnDestroy()
        {
        }
    }
}