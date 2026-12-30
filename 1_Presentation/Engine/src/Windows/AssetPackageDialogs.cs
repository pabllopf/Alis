using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Packages;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic;
using Alis.Extension.Graphic.Ui;

#if ALIS_EXTENSION_IO_FILEDIALOG
using Alis.Extension.Io.FileDialog;
#endif

namespace Alis.App.Engine.Windows
{
    /// <summary>
    ///     Modal Export Package and Import Package dialogs shared by the Assets menu and the
    ///     Assets window. The dialogs call <see cref="AssetPackageService" /> for all package
    ///     creation, verification and conflict handling.
    /// </summary>
    public static class AssetPackageDialogs
    {
        /// <summary>
        /// The export popup id
        /// </summary>
        private const string ExportPopupId = "Export Package##AssetPackageExportPopup";
        /// <summary>
        /// The import popup id
        /// </summary>
        private const string ImportPopupId = "Import Package##AssetPackageImportPopup";
        /// <summary>
        /// The max rendered import assets
        /// </summary>
        private const int MaxRenderedImportAssets = 200;

        /// <summary>
        /// The request export
        /// </summary>
        private static bool _requestExport;
        /// <summary>
        /// The request import
        /// </summary>
        private static bool _requestImport;
        /// <summary>
        /// The export dialog open
        /// </summary>
        private static bool _exportDialogOpen;
        /// <summary>
        /// The import dialog open
        /// </summary>
        private static bool _importDialogOpen;

        /// <summary>
        /// The empty
        /// </summary>
        private static string _exportName = string.Empty;
        /// <summary>
        /// The export version
        /// </summary>
        private static string _exportVersion = "1.0.0";
        /// <summary>
        /// The empty
        /// </summary>
        private static string _exportAuthor = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private static string _exportDescription = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private static string _exportOutputDirectory = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private static string _exportFileName = string.Empty;
        /// <summary>
        /// The export file name auto
        /// </summary>
        private static bool _exportFileNameAuto = true;
        /// <summary>
        /// The empty
        /// </summary>
        private static string _exportError = string.Empty;
        /// <summary>
        /// The export asset choice
        /// </summary>
        private static readonly List<ExportAssetChoice> ExportChoices = new List<ExportAssetChoice>();

        /// <summary>
        /// The empty
        /// </summary>
        private static string _importPath = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private static string _importError = string.Empty;
        /// <summary>
        /// The import manifest
        /// </summary>
        private static AssetPackageManifest _importManifest;
        /// <summary>
        /// The empty
        /// </summary>
        private static string _importLoadedPath = string.Empty;
        /// <summary>
        /// The skip existing
        /// </summary>
        private static AssetPackageImportConflictPolicy _importPolicy = AssetPackageImportConflictPolicy.SkipExisting;
        /// <summary>
        /// The empty
        /// </summary>
        private static string _lastExportDirectory = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private static string _lastImportDirectory = string.Empty;

        /// <summary>Gets whether the export dialog is currently active.</summary>
        internal static bool IsExportDialogOpen => _exportDialogOpen;

        /// <summary>Gets whether the import dialog is currently active.</summary>
        internal static bool IsImportDialogOpen => _importDialogOpen;

        /// <summary>Gets the selected project-relative asset paths in the active export dialog.</summary>
        internal static IReadOnlyList<string> SelectedExportAssets
        {
            get
            {
                List<string> selected = new List<string>();
                for (int i = 0; i < ExportChoices.Count; i++)
                {
                    if (ExportChoices[i].Selected)
                    {
                        selected.Add(ExportChoices[i].RelativePath);
                    }
                }

                return selected;
            }
        }

        /// <summary>Gets the absolute output path currently configured by the export dialog.</summary>
        internal static string ExportTargetPath
        {
            get
            {
                if (string.IsNullOrWhiteSpace(_exportOutputDirectory))
                {
                    return string.Empty;
                }

                return Path.Combine(_exportOutputDirectory, _exportFileName);
            }
        }

        /// <summary>Gets the manifest currently loaded in the import dialog, or null.</summary>
        internal static AssetPackageManifest ImportManifest => _importManifest;

        /// <summary>Opens the Export Package dialog for the active project.</summary>
        public static void OpenExport(SpaceWork spaceWork)
        {
            ResetExportState();
            if (OperatingSystem.IsBrowser() || Engine2DPlatform.IsBrowser())
            {
                ReportStatus(spaceWork, Loc.T("Asset packages require the desktop editor."), true);
                return;
            }

            string projectRoot = spaceWork?.Project.Path ?? string.Empty;
            if (string.IsNullOrWhiteSpace(projectRoot) || !Directory.Exists(projectRoot))
            {
                ReportStatus(spaceWork, Loc.T("Open a project before exporting an asset package."), true);
                return;
            }

            List<string> assets = AssetPackageService.ListProjectAssets(projectRoot);
            if (assets.Count == 0)
            {
                ReportStatus(spaceWork, Loc.T("No project assets were found to export."), true);
                return;
            }

            AssetsWindow assetsWindow = spaceWork?.AssetsWindow;
            string selectedAsset = assetsWindow?.SelectedAssetRelativePath ?? string.Empty;
            string currentFolder = assetsWindow?.CurrentRelativeFolder ?? string.Empty;
            string selectedFullPath = selectedAsset.Length > 0 ? "Assets/" + selectedAsset.Replace('\\', '/').TrimStart('/') : string.Empty;
            string folderPrefix = currentFolder.Length > 0
                ? "Assets/" + currentFolder.Replace('\\', '/').Trim('/') + "/"
                : string.Empty;

            int selectedCount = 0;
            for (int i = 0; i < assets.Count; i++)
            {
                string path = assets[i];
                ExportAssetChoice choice = new ExportAssetChoice
                {
                    RelativePath = path,
                    Size = ReadFileSize(projectRoot, path)
                };
                ExportChoices.Add(choice);
            }

            if (selectedFullPath.Length > 0)
            {
                for (int i = 0; i < ExportChoices.Count; i++)
                {
                    if (string.Equals(ExportChoices[i].RelativePath, selectedFullPath, StringComparison.OrdinalIgnoreCase))
                    {
                        ExportChoices[i].Selected = true;
                        selectedCount++;
                    }
                }
            }

            if (selectedCount == 0 && folderPrefix.Length > 0)
            {
                for (int i = 0; i < ExportChoices.Count; i++)
                {
                    if (ExportChoices[i].RelativePath.StartsWith(folderPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        ExportChoices[i].Selected = true;
                        selectedCount++;
                    }
                }
            }

            if (selectedCount == 0)
            {
                for (int i = 0; i < ExportChoices.Count; i++)
                {
                    ExportChoices[i].Selected = true;
                }

                selectedCount = ExportChoices.Count;
            }

            _exportName = BuildDefaultPackageName(spaceWork, selectedCount == 1 ? selectedFullPath : string.Empty);
            _exportVersion = "1.0.0";
            _exportAuthor = string.Empty;
            _exportDescription = string.Empty;
            _exportOutputDirectory = !string.IsNullOrWhiteSpace(_lastExportDirectory) &&
                                     Directory.Exists(_lastExportDirectory)
                ? _lastExportDirectory
                : Path.Combine(projectRoot, "Builds", "Packages");
            _exportFileName = AssetPackageService.SuggestPackageFileName(_exportName, _exportVersion);
            _exportFileNameAuto = true;
            _exportError = string.Empty;
            _requestExport = true;
            _exportDialogOpen = true;
        }

        /// <summary>Opens the Import Package dialog for the active project.</summary>
        public static void OpenImport(SpaceWork spaceWork)
        {
            ResetImportState();
            if (OperatingSystem.IsBrowser() || Engine2DPlatform.IsBrowser())
            {
                ReportStatus(spaceWork, Loc.T("Asset packages require the desktop editor."), true);
                return;
            }

            string projectRoot = spaceWork?.Project.Path ?? string.Empty;
            if (string.IsNullOrWhiteSpace(projectRoot) || !Directory.Exists(projectRoot))
            {
                ReportStatus(spaceWork, Loc.T("Open a project before importing an asset package."), true);
                return;
            }

            _importPath = string.Empty;
            _importManifest = null;
            _importLoadedPath = string.Empty;
            _importPolicy = AssetPackageImportConflictPolicy.SkipExisting;
            _importError = string.Empty;
            _requestImport = true;
            _importDialogOpen = true;
        }

        /// <summary>Inspects an import package and updates the import dialog preview state.</summary>
        internal static bool LoadImportPackage(string packagePath, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(packagePath))
            {
                _importManifest = null;
                _importLoadedPath = string.Empty;
                error = Loc.T("Select an .alispkg package file.");
                return false;
            }

            if (AssetPackageService.TryInspect(packagePath, out AssetPackageManifest manifest, out error))
            {
                _importManifest = manifest;
                _importLoadedPath = Path.GetFullPath(packagePath);
                return true;
            }

            _importManifest = null;
            _importLoadedPath = string.Empty;
            return false;
        }

        /// <summary>Renders active package dialogs. Called once per frame from the editor modal pass.</summary>
        public static void Render(SpaceWork spaceWork)
        {
            if (_requestExport)
            {
                _requestExport = false;
                ImGui.OpenPopup(ExportPopupId);
            }

            if (_requestImport)
            {
                _requestImport = false;
                ImGui.OpenPopup(ImportPopupId);
            }

            RenderExportPopup(spaceWork);
            RenderImportPopup(spaceWork);
        }

        /// <summary>Clears cached dialog state; intended for tests and project lifecycle resets.</summary>
        internal static void ResetForTests()
        {
            ResetExportState();
            ResetImportState();
            _requestExport = false;
            _requestImport = false;
            _exportDialogOpen = false;
            _importDialogOpen = false;
            _lastExportDirectory = string.Empty;
            _lastImportDirectory = string.Empty;
        }

        /// <summary>
        /// Renders the export popup using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        private static void RenderExportPopup(SpaceWork spaceWork)
        {
            bool open = _exportDialogOpen;
            ImGui.SetNextWindowSize(new Vector2F(720f, 610f), ImGuiCond.FirstUseEver);
            if (!ImGui.BeginPopupModal(ExportPopupId, ref open))
            {
                if (_exportDialogOpen)
                {
                    _exportDialogOpen = false;
                }

                return;
            }

            bool closeRequested = false;
            ImGui.TextUnformatted(Loc.T("Export Package"));
            ImGui.TextDisabled(Loc.T("Create a shareable .alispkg file with selected project assets and metadata sidecars."));
            ImGui.Separator();

            ImGui.TextUnformatted(Loc.T("Package details"));
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(Loc.T("Name"));
            ImGui.SameLine();
            ImGui.SetNextItemWidth(280f);
            if (ImGui.InputText("##pkgExportName", ref _exportName, 128) && _exportFileNameAuto)
            {
                _exportFileName = AssetPackageService.SuggestPackageFileName(_exportName, _exportVersion);
            }

            ImGui.SameLine();
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(Loc.T("Version"));
            ImGui.SameLine();
            ImGui.SetNextItemWidth(110f);
            if (ImGui.InputText("##pkgExportVersion", ref _exportVersion, 64) && _exportFileNameAuto)
            {
                _exportFileName = AssetPackageService.SuggestPackageFileName(_exportName, _exportVersion);
            }

            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(Loc.T("Author"));
            ImGui.SameLine();
            ImGui.SetNextItemWidth(320f);
            ImGui.InputText("##pkgExportAuthor", ref _exportAuthor, 128);
            ImGui.TextUnformatted(Loc.T("Description"));
            ImGui.InputTextMultiline("##pkgExportDescription", ref _exportDescription, 1024,
                new Vector2F(ImGui.GetContentRegionAvail().X, 48f));

            ImGui.Separator();
            int selectedCount = 0;
            long selectedBytes = 0;
            for (int i = 0; i < ExportChoices.Count; i++)
            {
                if (ExportChoices[i].Selected)
                {
                    selectedCount++;
                    selectedBytes += Math.Max(0, ExportChoices[i].Size);
                }
            }

            ImGui.TextUnformatted(Loc.F("Assets ({0} selected of {1}, {2})", selectedCount, ExportChoices.Count,
                FormatFileSize(selectedBytes)));
            if (ImGui.SmallButton(Loc.T("Select all") + "##pkgSelectAll"))
            {
                for (int i = 0; i < ExportChoices.Count; i++)
                {
                    ExportChoices[i].Selected = true;
                }
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(Loc.T("Select none") + "##pkgSelectNone"))
            {
                for (int i = 0; i < ExportChoices.Count; i++)
                {
                    ExportChoices[i].Selected = false;
                }
            }

            ImGui.SameLine();
            if (ImGui.SmallButton(Loc.T("Select current folder") + "##pkgSelectFolder"))
            {
                string currentFolder = spaceWork?.AssetsWindow?.CurrentRelativeFolder ?? string.Empty;
                string prefix = currentFolder.Length > 0 ? "Assets/" + currentFolder.Trim('/') + "/" : "Assets/";
                for (int i = 0; i < ExportChoices.Count; i++)
                {
                    ExportChoices[i].Selected = ExportChoices[i].RelativePath.StartsWith(prefix,
                        StringComparison.OrdinalIgnoreCase);
                }
            }

            float listHeight = MathF.Max(120f, ImGui.GetContentRegionAvail().Y - 190f);
            ImGui.BeginChild("##pkgExportAssets", new Vector2F(0f, listHeight), true);
            for (int i = 0; i < ExportChoices.Count; i++)
            {
                ExportAssetChoice choice = ExportChoices[i];
                bool selected = choice.Selected;
                if (ImGui.Checkbox(choice.RelativePath + "##pkgExportChoice" + i.ToString(CultureInfo.InvariantCulture),
                        ref selected))
                {
                    choice.Selected = selected;
                }

                ImGui.SameLine();
                ImGui.TextDisabled(FormatFileSize(choice.Size));
            }

            ImGui.EndChild();

            ImGui.Separator();
            ImGui.TextUnformatted(Loc.T("Output"));
            ImGui.TextUnformatted(Loc.T("Output folder"));
            float browseWidth = 92f;
            ImGui.SetNextItemWidth(MathF.Max(120f, ImGui.GetContentRegionAvail().X - browseWidth - 8f));
            ImGui.InputText("##pkgExportDirectory", ref _exportOutputDirectory, 512);
            ImGui.SameLine();
            ImGui.BeginDisabled(!CanUseFileDialog());
            if (ImGui.Button(Loc.T("Browse...") + "##pkgExportBrowse"))
            {
                BrowseExportDirectory(spaceWork);
            }

            ImGui.EndDisabled();
            ImGui.TextUnformatted(Loc.T("Package file"));
            ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X);
            if (ImGui.InputText("##pkgExportFileName", ref _exportFileName, 256))
            {
                _exportFileNameAuto = false;
            }

            if (!string.IsNullOrEmpty(_exportError))
            {
                ImGui.TextColored(EditorTheme.Error, _exportError);
            }

            ImGui.Separator();
            bool canExport = !string.IsNullOrWhiteSpace(_exportName) && selectedCount > 0 &&
                             !string.IsNullOrWhiteSpace(_exportOutputDirectory) &&
                             !string.IsNullOrWhiteSpace(_exportFileName);
            ImGui.BeginDisabled(!canExport);
            if (ImGui.Button(Loc.T("Export Package") + "##pkgExportConfirm"))
            {
                if (ExecuteExport(spaceWork))
                {
                    closeRequested = true;
                }
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Cancel") + "##pkgExportCancel"))
            {
                closeRequested = true;
            }

            if (closeRequested)
            {
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
            _exportDialogOpen = open && !closeRequested;
        }

        /// <summary>
        /// Renders the import popup using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        private static void RenderImportPopup(SpaceWork spaceWork)
        {
            bool open = _importDialogOpen;
            ImGui.SetNextWindowSize(new Vector2F(680f, 560f), ImGuiCond.FirstUseEver);
            if (!ImGui.BeginPopupModal(ImportPopupId, ref open))
            {
                if (_importDialogOpen)
                {
                    _importDialogOpen = false;
                }

                return;
            }

            bool closeRequested = false;
            ImGui.TextUnformatted(Loc.T("Import Package"));
            ImGui.TextDisabled(Loc.T("Load a verified .alispkg asset package into the active project."));
            ImGui.Separator();

            ImGui.TextUnformatted(Loc.T("Package file"));
            float browseWidth = 92f;
            float loadWidth = 70f;
            ImGui.SetNextItemWidth(MathF.Max(140f,
                ImGui.GetContentRegionAvail().X - browseWidth - loadWidth - 16f));
            ImGui.InputText("##pkgImportPath", ref _importPath, 1024);
            ImGui.SameLine();
            ImGui.BeginDisabled(!CanUseFileDialog());
            if (ImGui.Button(Loc.T("Browse...") + "##pkgImportBrowse"))
            {
                BrowseImportFile(spaceWork);
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Load") + "##pkgImportLoad"))
            {
                if (!LoadImportPackage(_importPath, out string loadError))
                {
                    _importError = loadError;
                }
                else
                {
                    _importError = string.Empty;
                }
            }

            if (!string.IsNullOrEmpty(_importError))
            {
                ImGui.TextColored(EditorTheme.Error, _importError);
            }

            if (_importManifest != null)
            {
                ImGui.Separator();
                ImGui.TextUnformatted(_importManifest.Name + "  " + _importManifest.Version);
                string details = string.Empty;
                if (!string.IsNullOrEmpty(_importManifest.Author))
                {
                    details = Loc.F("Author: {0}", _importManifest.Author);
                }

                if (!string.IsNullOrEmpty(_importManifest.EditorVersion))
                {
                    details += (details.Length > 0 ? "  ·  " : string.Empty) +
                               Loc.F("Engine: {0}", _importManifest.EditorVersion);
                }

                if (!string.IsNullOrEmpty(_importManifest.CreatedUtc))
                {
                    details += (details.Length > 0 ? "  ·  " : string.Empty) + _importManifest.CreatedUtc;
                }

                if (details.Length > 0)
                {
                    ImGui.TextDisabled(details);
                }

                ImGui.TextDisabled(Loc.F("{0} assets  ·  {1}", _importManifest.Assets.Count,
                    FormatFileSize(_importManifest.TotalBytes)));
                if (!string.IsNullOrWhiteSpace(_importManifest.Description))
                {
                    ImGui.TextWrapped(_importManifest.Description);
                }

                ImGui.Separator();
                ImGui.TextUnformatted(Loc.T("Conflict policy"));
                string[] policyLabels =
                {
                    Loc.T("Skip existing"), Loc.T("Overwrite existing"), Loc.T("Keep both (rename)")
                };
                int policyIndex = Math.Clamp((int) _importPolicy, 0, policyLabels.Length - 1);
                ImGui.SetNextItemWidth(260f);
                if (ImGui.BeginCombo("##pkgImportPolicy", policyLabels[policyIndex]))
                {
                    for (int i = 0; i < policyLabels.Length; i++)
                    {
                        if (ImGui.Selectable(policyLabels[i] + "##pkgImportPolicyItem" + i, i == policyIndex))
                        {
                            _importPolicy = (AssetPackageImportConflictPolicy) i;
                        }
                    }

                    ImGui.EndCombo();
                }

                ImGui.TextDisabled(Loc.T("Existing files with the same path are skipped, overwritten or renamed before import."));

                ImGui.BeginChild("##pkgImportAssets", new Vector2F(0f, MathF.Max(100f, ImGui.GetContentRegionAvail().Y - 90f)), true);
                int shown = Math.Min(MaxRenderedImportAssets, _importManifest.Assets.Count);
                for (int i = 0; i < shown; i++)
                {
                    AssetPackageAssetInfo asset = _importManifest.Assets[i];
                    ImGui.TextUnformatted(asset.Path);
                    ImGui.SameLine();
                    ImGui.TextDisabled(FormatFileSize(asset.Size));
                }

                if (_importManifest.Assets.Count > shown)
                {
                    ImGui.TextDisabled(Loc.F("...and {0} more assets", _importManifest.Assets.Count - shown));
                }

                ImGui.EndChild();
            }
            else
            {
                ImGui.Spacing();
                ImGui.TextWrapped(Loc.T("Select an Alis package file or browse for a .alispkg file. The package contents are verified before import."));
            }

            ImGui.Separator();
            bool canImport = _importManifest != null && !string.IsNullOrEmpty(_importLoadedPath);
            ImGui.BeginDisabled(!canImport);
            if (ImGui.Button(Loc.T("Import Package") + "##pkgImportConfirm"))
            {
                if (ExecuteImport(spaceWork))
                {
                    closeRequested = true;
                }
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.Button(Loc.T("Cancel") + "##pkgImportCancel"))
            {
                closeRequested = true;
            }

            if (closeRequested)
            {
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
            _importDialogOpen = open && !closeRequested;
        }

        /// <summary>Executes the configured export dialog state and reports the result.</summary>
        internal static bool ExecuteExport(SpaceWork spaceWork)
        {
            _exportError = string.Empty;
            string projectRoot = spaceWork?.Project.Path ?? string.Empty;
            if (string.IsNullOrWhiteSpace(projectRoot) || !Directory.Exists(projectRoot))
            {
                _exportError = Loc.T("Project folder was not found.");
                return false;
            }

            if (ExportChoices.Count == 0)
            {
                _exportError = Loc.T("No project assets were found to export.");
                return false;
            }

            AssetPackageExportOptions options = new AssetPackageExportOptions
            {
                PackageName = _exportName,
                Version = _exportVersion,
                Author = _exportAuthor,
                Description = _exportDescription
            };
            for (int i = 0; i < ExportChoices.Count; i++)
            {
                if (ExportChoices[i].Selected)
                {
                    options.AssetPaths.Add(ExportChoices[i].RelativePath);
                }
            }

            if (options.AssetPaths.Count == 0)
            {
                _exportError = Loc.T("Select at least one asset to export.");
                return false;
            }

            string outputPath = Path.Combine(_exportOutputDirectory ?? string.Empty, _exportFileName ?? string.Empty);
            if (!AssetPackageService.Export(projectRoot, outputPath, options, out AssetPackageExportResult result,
                    out string error))
            {
                _exportError = error;
                return false;
            }

            _lastExportDirectory = Path.GetDirectoryName(result.PackagePath) ?? _exportOutputDirectory;
            ReportStatus(spaceWork, Loc.F("Exported {0} assets to {1}", result.AssetCount, result.PackagePath), false);
            return true;
        }

        /// <summary>Executes the configured import dialog state and refreshes asset caches.</summary>
        internal static bool ExecuteImport(SpaceWork spaceWork)
        {
            _importError = string.Empty;
            if (_importManifest == null || string.IsNullOrEmpty(_importLoadedPath))
            {
                _importError = Loc.T("Load a valid package before importing.");
                return false;
            }

            string projectRoot = spaceWork?.Project.Path ?? string.Empty;
            if (!AssetPackageService.Import(projectRoot, _importLoadedPath, _importPolicy,
                    out AssetPackageImportResult result, out string error))
            {
                _importError = error;
                return false;
            }

            TextureLibrary.Clear();
            SoftwareSceneRenderer.ClearTextureCache();
            spaceWork?.AssetsWindow?.RefreshAssets();
            _lastImportDirectory = Path.GetDirectoryName(_importLoadedPath) ?? string.Empty;

            string summary = Loc.F("Imported {0} assets from {1}.", result.ImportedAssets.Count, result.Manifest.Name);
            if (result.RenamedAssets.Count > 0)
            {
                summary += " " + Loc.F("{0} renamed to keep both copies.", result.RenamedAssets.Count);
            }

            if (result.SkippedAssets.Count > 0)
            {
                summary += " " + Loc.F("{0} existing assets skipped.", result.SkippedAssets.Count);
            }

            ReportStatus(spaceWork, summary, false);
            return true;
        }

        /// <summary>
        /// Browses the export directory using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        private static void BrowseExportDirectory(SpaceWork spaceWork)
        {
#if ALIS_EXTENSION_IO_FILEDIALOG
            try
            {
                IFilePicker picker = FilePickerFactory.CreateFilePicker();
                string defaultPath = Directory.Exists(_exportOutputDirectory)
                    ? _exportOutputDirectory
                    : Directory.Exists(spaceWork?.Project.Path) ? spaceWork.Project.Path : null;
                FilePickerOptions options = new FilePickerOptions(Loc.T("Select Package Output Folder"),
                    FileDialogType.SelectFolder)
                {
                    DefaultPath = defaultPath
                };
                FilePickerResult result = picker.PickFolder(options);
                if (result.IsSuccess && !string.IsNullOrEmpty(result.SelectedPath))
                {
                    _exportOutputDirectory = result.SelectedPath;
                    _exportError = string.Empty;
                }
                else if (!result.IsCancelled && !string.IsNullOrEmpty(result.ErrorMessage))
                {
                    _exportError = result.ErrorMessage;
                }
            }
            catch (Exception exception)
            {
                _exportError = Loc.F("Could not open the folder picker: {0}", exception.Message);
            }
#else
            _exportError = Loc.T("The optional file dialog extension is not included in this build.");
#endif
        }

        /// <summary>
        /// Browses the import file using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        private static void BrowseImportFile(SpaceWork spaceWork)
        {
#if ALIS_EXTENSION_IO_FILEDIALOG
            try
            {
                IFilePicker picker = FilePickerFactory.CreateFilePicker();
                string startPath = !string.IsNullOrWhiteSpace(_lastImportDirectory) &&
                                   Directory.Exists(_lastImportDirectory)
                    ? _lastImportDirectory
                    : Directory.Exists(spaceWork?.Project.Path) ? spaceWork.Project.Path : null;
                FilePickerOptions options = new FilePickerOptions(Loc.T("Select Alis Asset Package"),
                    FileDialogType.OpenFile)
                {
                    DefaultPath = startPath
                };
                options.WithFilter(new FilePickerFilter(Loc.T("Alis Asset Packages"), "alispkg"));
                FilePickerResult result = picker.PickFile(options);
                if (result.IsSuccess && !string.IsNullOrEmpty(result.SelectedPath))
                {
                    _importPath = result.SelectedPath;
                    if (!LoadImportPackage(_importPath, out string loadError))
                    {
                        _importError = loadError;
                    }
                    else
                    {
                        _importError = string.Empty;
                    }
                }
                else if (!result.IsCancelled && !string.IsNullOrEmpty(result.ErrorMessage))
                {
                    _importError = result.ErrorMessage;
                }
            }
            catch (Exception exception)
            {
                _importError = Loc.F("Could not open the file picker: {0}", exception.Message);
            }
#else
            _importError = Loc.T("The optional file dialog extension is not included in this build.");
#endif
        }

        /// <summary>
        /// Cans the use file dialog
        /// </summary>
        /// <returns>The bool</returns>
        private static bool CanUseFileDialog()
        {
            return !OperatingSystem.IsBrowser() && !Engine2DPlatform.IsBrowser();
        }

        /// <summary>
        /// Resets the export state
        /// </summary>
        private static void ResetExportState()
        {
            _requestExport = false;
            _exportDialogOpen = false;
            _exportName = string.Empty;
            _exportVersion = "1.0.0";
            _exportAuthor = string.Empty;
            _exportDescription = string.Empty;
            _exportOutputDirectory = string.Empty;
            _exportFileName = string.Empty;
            _exportFileNameAuto = true;
            _exportError = string.Empty;
            ExportChoices.Clear();
        }

        /// <summary>
        /// Resets the import state
        /// </summary>
        private static void ResetImportState()
        {
            _requestImport = false;
            _importDialogOpen = false;
            _importPath = string.Empty;
            _importError = string.Empty;
            _importManifest = null;
            _importLoadedPath = string.Empty;
            _importPolicy = AssetPackageImportConflictPolicy.SkipExisting;
        }

        /// <summary>
        /// Builds the default package name using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        /// <param name="singleAssetPath">The single asset path</param>
        /// <returns>The string</returns>
        private static string BuildDefaultPackageName(SpaceWork spaceWork, string singleAssetPath)
        {
            if (!string.IsNullOrEmpty(singleAssetPath))
            {
                string name = Path.GetFileName(singleAssetPath);
                if (name.EndsWith(".scene.json", StringComparison.OrdinalIgnoreCase))
                {
                    name = name.Substring(0, name.Length - ".scene.json".Length);
                }
                else
                {
                    name = Path.GetFileNameWithoutExtension(name);
                }

                if (!string.IsNullOrWhiteSpace(name))
                {
                    return name;
                }
            }

            string projectName = spaceWork?.Project.Name ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(projectName))
            {
                return projectName.Trim();
            }

            string projectRoot = spaceWork?.Project.Path ?? string.Empty;
            string folderName = Path.GetFileName(projectRoot.TrimEnd(Path.DirectorySeparatorChar,
                Path.AltDirectorySeparatorChar));
            return string.IsNullOrWhiteSpace(folderName) ? "AssetPackage" : folderName;
        }

        /// <summary>
        /// Reads the file size using the specified project root
        /// </summary>
        /// <param name="projectRoot">The project root</param>
        /// <param name="relativePath">The relative path</param>
        /// <returns>The long</returns>
        private static long ReadFileSize(string projectRoot, string relativePath)
        {
            try
            {
                string full = Path.Combine(projectRoot, relativePath.Replace('/', Path.DirectorySeparatorChar));
                return File.Exists(full) ? new FileInfo(full).Length : 0;
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// Formats the file size using the specified bytes
        /// </summary>
        /// <param name="bytes">The bytes</param>
        /// <returns>The string</returns>
        private static string FormatFileSize(long bytes)
        {
            if (bytes < 1024)
            {
                return bytes.ToString(CultureInfo.InvariantCulture) + " B";
            }

            if (bytes < 1024L * 1024L)
            {
                return (bytes / 1024f).ToString("0.0", CultureInfo.InvariantCulture) + " KB";
            }

            if (bytes < 1024L * 1024L * 1024L)
            {
                return (bytes / (1024f * 1024f)).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
            }

            return (bytes / (1024f * 1024f * 1024f)).ToString("0.0", CultureInfo.InvariantCulture) + " GB";
        }

        /// <summary>
        /// Reports the status using the specified space work
        /// </summary>
        /// <param name="spaceWork">The space work</param>
        /// <param name="message">The message</param>
        /// <param name="error">The error</param>
        private static void ReportStatus(SpaceWork spaceWork, string message, bool error)
        {
            spaceWork?.Editor?.SetStatus(message);
            spaceWork?.Notifications?.Add(error ? NotificationSeverity.Error : NotificationSeverity.Success,
                message, "Assets", NotificationTarget.Console);
        }

        /// <summary>
        /// The export asset choice class
        /// </summary>
        private sealed class ExportAssetChoice
        {
            /// <summary>
            /// The empty
            /// </summary>
            public string RelativePath = string.Empty;
            /// <summary>
            /// The size
            /// </summary>
            public long Size;
            /// <summary>
            /// The selected
            /// </summary>
            public bool Selected;
        }
    }
}
