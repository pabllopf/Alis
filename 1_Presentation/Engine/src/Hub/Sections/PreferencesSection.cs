using System;
using System.Collections.Generic;
using Alis.App.Engine.Core;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.App.Engine.Localization;
using Alis.Core.Aspect.Data.Localization;
using Alis.Core.Aspect.Logging.Abstractions;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Backends;
using Alis.Extension.Graphic.Ui;
using Alis.Extension.Graphic.Ui.Fonts;

namespace Alis.App.Engine.Hub.Sections
{
    /// <summary>
    ///     Full Hub preferences workspace with live-applied, persisted settings for language,
    ///     interface scale, recent projects, graphics, audio and editor diagnostics.
    /// </summary>
    public class PreferencesSection : ASection
    {
        /// <summary>
        /// The quality labels
        /// </summary>
        private static readonly string[] QualityLabels = {"Low", "Medium", "High", "Ultra"};
        /// <summary>
        /// The ultra
        /// </summary>
        private static readonly GraphicsQualityPreset[] QualityPresets =
        {
            GraphicsQualityPreset.Low, GraphicsQualityPreset.Medium, GraphicsQualityPreset.High,
            GraphicsQualityPreset.Ultra
        };

        /// <summary>
        /// The window mode values
        /// </summary>
        private static readonly string[] WindowModeValues =
        {
            "Windowed", "BorderlessFullscreen", "ExclusiveFullscreen"
        };

        /// <summary>
        /// The window mode labels
        /// </summary>
        private static readonly string[] WindowModeLabels =
        {
            "Windowed", "Borderless fullscreen", "Exclusive fullscreen"
        };

        /// <summary>
        /// The texture filter values
        /// </summary>
        private static readonly string[] TextureFilterValues = {"Nearest", "Linear"};

        /// <summary>
        /// The store
        /// </summary>
        private readonly ScenePreferencesStore _store;
        /// <summary>
        /// The preferences
        /// </summary>
        private ScenePreferences _preferences;
        /// <summary>
        /// The loaded
        /// </summary>
        private bool _loaded;
        /// <summary>
        /// The active tab
        /// </summary>
        private int _activeTab;
        /// <summary>
        /// The empty
        /// </summary>
        private string _searchQuery = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _status = string.Empty;
        /// <summary>
        /// The status is error
        /// </summary>
        private bool _statusIsError;

        /// <summary>Initializes the preferences section using the default preferences store.</summary>
        public PreferencesSection(SpaceWork spaceWork) : this(spaceWork, null)
        {
        }

        /// <summary>Initializes the preferences section with an explicit store for tests.</summary>
        internal PreferencesSection(SpaceWork spaceWork, ScenePreferencesStore store) : base(spaceWork)
        {
            _store = store;
        }

        /// <summary>Gets the active preferences snapshot.</summary>
        public ScenePreferences Preferences => _preferences;

        /// <summary>Gets the active preference tab index (0 General, 1 Graphics, 2 Audio, 3 Editor).</summary>
        public int ActiveTab => _activeTab;

        /// <summary>Gets the latest save/apply status message.</summary>
        public string Status => _status;

        /// <summary>Gets whether the latest status represents an error.</summary>
        public bool StatusIsError => _statusIsError;

        /// <summary>Selects one of the preference tabs.</summary>
        public void SelectTab(int index)
        {
            _activeTab = Math.Clamp(index, 0, 3);
        }

        /// <inheritdoc />
        public override void OnInit()
        {
            EnsureLoaded();
        }

        /// <inheritdoc />
        public override void OnStart()
        {
            EnsureLoaded();
        }

        /// <inheritdoc />
        public override void OnUpdate()
        {
        }

        /// <inheritdoc />
        public override void OnDestroy()
        {
        }

        /// <summary>
        /// The tab keys
        /// </summary>
        private static readonly string[] TabKeys = {"General", "Graphics", "Audio", "Editor"};
        /// <summary>
        /// The wrench
        /// </summary>
        private static readonly string[] TabIcons =
        {
            FontAwesome5.SlidersH, FontAwesome5.Palette, FontAwesome5.VolumeUp, FontAwesome5.Wrench
        };
        /// <summary>
        /// The tab search terms
        /// </summary>
        private static readonly string[] TabSearchTerms =
        {
            "language translations interface scale recent projects workspace",
            "quality preset display fps render scale vsync window resolution texture filtering brightness contrast saturation gamma vignette post processing",
            "audio mixer master music ambience effects voices volume mute spatial max voices",
            "2d scene view grid diagnostics traces logs debug validation console file advanced layout"
        };

        /// <inheritdoc />
        public override void OnRender(float scale)
        {
            EnsureLoaded();
            float footerHeight = 46f * scale;
            float bodyHeight = MathF.Max(160f, ImGui.GetContentRegionAvail().Y - footerHeight);
            float sidebarWidth = PreferencesUi.SidebarWidth(ImGui.GetContentRegionAvail().X);
            PreferencesUi.BeginSidebar("##HubPreferencesSidebar", new Vector2F(sidebarWidth, bodyHeight));
            PreferencesUi.SearchBox("HubPreferencesSearch", ref _searchQuery, Loc.T("Search") + "...");
            ImGui.Dummy(new Vector2F(0f, 6f * scale));
            bool hasMatch = false;
            float itemWidth = MathF.Max(80f, ImGui.GetContentRegionAvail().X);
            for (int i = 0; i < TabKeys.Length; i++)
            {
                string title = Loc.T(TabKeys[i]);
                if (!PreferencesUi.Matches(_searchQuery, title, TabSearchTerms[i]))
                {
                    continue;
                }

                hasMatch = true;
                if (PreferencesUi.CategoryItem("hubPref_" + i, TabIcons[i], title, i == _activeTab, itemWidth,
                        32f * scale))
                {
                    _activeTab = i;
                }
            }

            if (!hasMatch)
            {
                ImGui.TextDisabled(Loc.T("No results"));
            }

            PreferencesUi.EndSidebar();
            ImGui.SameLine(0f, 0f);
            PreferencesUi.BeginContent("##HubPreferencesBody", new Vector2F(0f, bodyHeight));
            PreferencesUi.PageTitle(SpaceWork, TabIcons[_activeTab], Loc.T(TabKeys[_activeTab]));
            switch (_activeTab)
            {
                case 1:
                    RenderGraphicsTab(scale);
                    break;
                case 2:
                    RenderAudioTab(scale);
                    break;
                case 3:
                    RenderEditorTab(scale);
                    break;
                default:
                    RenderGeneralTab(scale);
                    break;
            }

            PreferencesUi.EndContent();
            RenderFooter(scale);
        }

        /// <summary>
        /// Ensures the loaded
        /// </summary>
        private void EnsureLoaded()
        {
            if (_loaded)
            {
                return;
            }

            _loaded = true;
            try
            {
                ScenePreferencesStore store = _store ?? new ScenePreferencesStore();
                _preferences = store.LoadOrDefault(out string diagnostic);
                _preferences.Normalize();
                if (!string.IsNullOrEmpty(diagnostic) &&
                    diagnostic.IndexOf("not found", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    _status = diagnostic;
                    _statusIsError = true;
                }
                else
                {
                    _status = Loc.T("Saved");
                    _statusIsError = false;
                }
            }
            catch (Exception exception)
            {
                _preferences = SpaceWork?.Aspect?.CreateDefaultPreferences() ?? new ScenePreferences();
                _preferences.Normalize();
                _status = exception.Message;
                _statusIsError = true;
            }
        }

        /// <summary>
        /// Renders the general tab using the specified scale
        /// </summary>
        /// <param name="scale">The scale</param>
        private void RenderGeneralTab(float scale)
        {
            PreferencesUi.GroupHeader(Loc.T("Language"));
            IReadOnlyList<LanguageInfo> languages = Loc.Languages;
            string currentName = Loc.CurrentLanguage;
            for (int i = 0; i < languages.Count; i++)
            {
                if (languages[i].Code == _preferences.LanguageCode)
                {
                    currentName = languages[i].NativeName;
                    break;
                }
            }

            if (PreferencesUi.BeginComboRow(Loc.T("Language") + "##prefLanguage", currentName))
            {
                for (int i = 0; i < languages.Count; i++)
                {
                    LanguageInfo info = languages[i];
                    if (ImGui.Selectable(info.NativeName + "##prefLanguageItem" + info.Code,
                            info.Code == _preferences.LanguageCode))
                    {
                        ChangeLanguage(info.Code);
                    }
                }

                ImGui.EndCombo();
            }

            PreferencesUi.GroupHeader(Loc.T("Interface"));
            float uiScale = _preferences.UiScale;
            if (PreferencesUi.SliderFloatRow(Loc.T("Interface scale"), ref uiScale, 0.75f, 1.5f, "%.2f"))
            {
                _preferences.UiScale = MathF.Round(uiScale * 100f) / 100f;
                ApplyAndSave();
            }

            float controlWidth = PreferencesUi.BeginRow(Loc.T("Presets"));
            float buttonWidth = MathF.Min(112f * scale, MathF.Max(64f, (controlWidth - 12f) / 3f));
            float buttonHeight = 24f * scale;
            if (PreferencesUi.SecondaryButton(Loc.T("Compact"), "prefScaleCompact", buttonWidth, buttonHeight))
            {
                _preferences.UiScale = 0.85f;
                ApplyAndSave();
            }

            ImGui.SameLine(0f, 6f);
            if (PreferencesUi.SecondaryButton(Loc.T("Default"), "prefScaleDefault", buttonWidth, buttonHeight))
            {
                _preferences.UiScale = 1f;
                ApplyAndSave();
            }

            ImGui.SameLine(0f, 6f);
            if (PreferencesUi.SecondaryButton(Loc.T("Large"), "prefScaleLarge", buttonWidth, buttonHeight))
            {
                _preferences.UiScale = 1.15f;
                ApplyAndSave();
            }

            PreferencesUi.GroupHeader(Loc.T("Recent projects"));
            HubProjectsSectionAccess(out ProjectsSection projectsSection, out int count);
            PreferencesUi.ValueRow(Loc.T("Recent projects"), Loc.F("Recent project list: {0}", count));
            if (PreferencesUi.RowButton(Loc.T("Recent projects"), Loc.T("Clear Recent Projects"), "prefClearRecents",
                    220f))
            {
                if (projectsSection != null)
                {
                    projectsSection.Catalog.Clear();
                    if (projectsSection.Catalog.Save(out string error))
                    {
                        projectsSection.RefreshFromCatalog();
                        _status = Loc.T("Settings saved.");
                        _statusIsError = false;
                    }
                    else
                    {
                        _status = error;
                        _statusIsError = true;
                    }
                }
            }
        }

        /// <summary>
        /// Hubs the projects section access using the specified section
        /// </summary>
        /// <param name="section">The section</param>
        /// <param name="count">The count</param>
        private void HubProjectsSectionAccess(out ProjectsSection section, out int count)
        {
            section = SpaceWork?.HubWindow?.ProjectsSection;
            count = 0;
            if (section != null)
            {
                count = section.Catalog.GetRecords().Count;
            }
        }

        /// <summary>
        /// Renders the graphics tab using the specified scale
        /// </summary>
        /// <param name="scale">The scale</param>
        private void RenderGraphicsTab(float scale)
        {
            PreferencesUi.GroupHeader(Loc.T("Quality preset"));
            if (DrawChoice("prefQuality", "Quality preset", QualityLabels, QualityLabels,
                    _preferences.GraphicsQuality, out string quality))
            {
                GraphicsQualityPreset preset;
                if (Enum.TryParse(quality, true, out preset))
                {
                    EngineRuntimeSettings.ApplyGraphicsPreset(_preferences, preset);
                    ApplyAndSave(false);
                }
            }

            PreferencesUi.GroupHeader(Loc.T("Display"));
            bool displayChanged = false;
            bool vsync = _preferences.VSync;
            if (PreferencesUi.ToggleRow(Loc.T("VSync"), ref vsync))
            {
                _preferences.VSync = vsync;
                displayChanged = true;
            }

            int targetFps = _preferences.TargetFps;
            if (PreferencesUi.SliderIntRow(Loc.T("Target FPS"), ref targetFps, 0, 240, "%d"))
            {
                _preferences.TargetFps = targetFps;
                displayChanged = true;
            }

            float renderScale = _preferences.RenderScale;
            if (PreferencesUi.SliderFloatRow(Loc.T("Render scale"), ref renderScale, 0.5f, 1.5f, "%.2f"))
            {
                _preferences.RenderScale = renderScale;
                _preferences.GraphicsQuality = "Custom";
                displayChanged = true;
            }

            if (DrawChoice("prefWindowMode", "Window mode", WindowModeValues, WindowModeLabels,
                    _preferences.WindowMode, out string windowMode))
            {
                _preferences.WindowMode = windowMode;
                _preferences.Fullscreen = !string.Equals(windowMode, "Windowed", StringComparison.Ordinal);
                displayChanged = true;
            }

            int width = _preferences.ResolutionWidth;
            if (PreferencesUi.DragIntRow(Loc.T("Resolution width"), ref width, 8f, 320, 7680, "%d"))
            {
                _preferences.ResolutionWidth = width;
                displayChanged = true;
            }

            int height = _preferences.ResolutionHeight;
            if (PreferencesUi.DragIntRow(Loc.T("Resolution height"), ref height, 8f, 240, 4320, "%d"))
            {
                _preferences.ResolutionHeight = height;
                displayChanged = true;
            }

            PreferencesUi.GroupHeader(Loc.T("Image"));
            bool imageChanged = false;
            float brightness = _preferences.Brightness;
            if (PreferencesUi.SliderFloatRow(Loc.T("Brightness"), ref brightness, 0.25f, 2f, "%.2f"))
            {
                _preferences.Brightness = brightness;
                imageChanged = true;
            }

            float contrast = _preferences.Contrast;
            if (PreferencesUi.SliderFloatRow(Loc.T("Contrast"), ref contrast, 0.25f, 2f, "%.2f"))
            {
                _preferences.Contrast = contrast;
                imageChanged = true;
            }

            float saturation = _preferences.Saturation;
            if (PreferencesUi.SliderFloatRow(Loc.T("Saturation"), ref saturation, 0f, 2f, "%.2f"))
            {
                _preferences.Saturation = saturation;
                imageChanged = true;
            }

            float gamma = _preferences.Gamma;
            if (PreferencesUi.SliderFloatRow(Loc.T("Gamma"), ref gamma, 0.25f, 2.5f, "%.2f"))
            {
                _preferences.Gamma = gamma;
                imageChanged = true;
            }

            float vignette = _preferences.Vignette;
            if (PreferencesUi.SliderFloatRow(Loc.T("Vignette"), ref vignette, 0f, 1f, "%.2f"))
            {
                _preferences.Vignette = vignette;
                imageChanged = true;
            }

            if (displayChanged || imageChanged)
            {
                if (imageChanged)
                {
                    _preferences.GraphicsQuality = "Custom";
                }

                ApplyAndSave(displayChanged);
            }

            ImGui.Dummy(new Vector2F(0f, 4f));
            if (PreferencesUi.RowButton(Loc.T("Graphics"), Loc.T("Reset graphics"), "prefResetGraphics", 200f))
            {
                float uiScale = _preferences.UiScale;
                _preferences.ResetVideo();
                _preferences.UiScale = uiScale;
                ApplyAndSave(true);
            }
        }

        /// <summary>
        /// Renders the audio tab using the specified scale
        /// </summary>
        /// <param name="scale">The scale</param>
        private void RenderAudioTab(float scale)
        {
            PreferencesUi.GroupHeader(Loc.T("Audio mixer"));
            bool changed = false;
            float master = _preferences.MasterVolume;
            bool masterMuted = _preferences.MasterMuted;
            changed |= RenderBusRow("master", "Master volume", "Mute master", ref master, ref masterMuted);
            _preferences.MasterVolume = master;
            _preferences.MasterMuted = masterMuted;
            float music = _preferences.MusicVolume;
            bool musicMuted = _preferences.MusicMuted;
            changed |= RenderBusRow("music", "Music volume", "Mute music", ref music, ref musicMuted);
            _preferences.MusicVolume = music;
            _preferences.MusicMuted = musicMuted;
            float ambience = _preferences.AmbienceVolume;
            bool ambienceMuted = _preferences.AmbienceMuted;
            changed |= RenderBusRow("ambience", "Ambience volume", "Mute ambience", ref ambience, ref ambienceMuted);
            _preferences.AmbienceVolume = ambience;
            _preferences.AmbienceMuted = ambienceMuted;
            float effects = _preferences.SfxVolume;
            bool effectsMuted = _preferences.EffectsMuted;
            changed |= RenderBusRow("effects", "Effects volume", "Mute effects", ref effects, ref effectsMuted);
            _preferences.SfxVolume = effects;
            _preferences.EffectsMuted = effectsMuted;
            float voices = _preferences.VoicesVolume;
            bool voicesMuted = _preferences.VoicesMuted;
            changed |= RenderBusRow("voices", "Voices volume", "Mute voices", ref voices, ref voicesMuted);
            _preferences.VoicesVolume = voices;
            _preferences.VoicesMuted = voicesMuted;
            if (changed)
            {
                ApplyAndSave(false);
            }

            PreferencesUi.GroupHeader(Loc.T("Audio"));
            int maxVoices = _preferences.MaxAudioVoices;
            if (PreferencesUi.SliderIntRow(Loc.T("Max voices"), ref maxVoices, 1, 128, "%d"))
            {
                _preferences.MaxAudioVoices = maxVoices;
                ApplyAndSave(false);
            }

            bool spatial = _preferences.SpatialAudioEnabled;
            if (PreferencesUi.ToggleRow(Loc.T("Spatial audio"), ref spatial))
            {
                _preferences.SpatialAudioEnabled = spatial;
                ApplyAndSave(false);
            }

            ImGui.Dummy(new Vector2F(0f, 4f));
            if (PreferencesUi.RowButton(Loc.T("Audio"), Loc.T("Reset audio"), "prefResetAudio", 200f))
            {
                _preferences.ResetAudio();
                ApplyAndSave(false);
            }
        }

        /// <summary>
        /// Renders the bus row using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="labelKey">The label key</param>
        /// <param name="muteKey">The mute key</param>
        /// <param name="volume">The volume</param>
        /// <param name="muted">The muted</param>
        /// <returns>The bool</returns>
        private bool RenderBusRow(string id, string labelKey, string muteKey, ref float volume, ref bool muted)
        {
            float nextVolume = volume;
            bool nextMuted = muted;
            ImGui.PushId("prefMixer_" + id);
            float controlWidth = PreferencesUi.BeginRow(Loc.T(labelKey));
            float toggleWidth = MathF.Max(18f, ImGui.GetFrameHeight()) * 1.85f;
            float sliderWidth = MathF.Max(60f, controlWidth - toggleWidth - 10f);
            ImGui.SetNextItemWidth(sliderWidth);
            float percentage = MathF.Round(nextVolume * 100f);
            bool volumeChanged = ImGui.SliderFloat("##vol", ref percentage, 0f, 100f, "%.0f%%");
            if (volumeChanged)
            {
                nextVolume = Math.Clamp(percentage / 100f, 0f, 1f);
                volume = nextVolume;
            }

            ImGui.SameLine(0f, 8f);
            bool muteChanged = PreferencesUi.ToggleInline("mute", ref muted);
            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T(muteKey));
            }

            ImGui.PopId();
            return volumeChanged || muteChanged;
        }

        /// <summary>
        /// Renders the editor tab using the specified scale
        /// </summary>
        /// <param name="scale">The scale</param>
        private void RenderEditorTab(float scale)
        {
            PreferencesUi.GroupHeader(Loc.T("2D Scene View"));
            bool showGrid = _preferences.ShowGrid;
            if (PreferencesUi.ToggleRow(Loc.T("Show Grid"), ref showGrid))
            {
                _preferences.ShowGrid = showGrid;
                if (SpaceWork?.Editor != null)
                {
                    SpaceWork.Editor.ShowGrid = showGrid;
                }

                ApplyAndSave(false);
            }

            PreferencesUi.GroupHeader(Loc.T("Diagnostics"));
            bool diagnosticsChanged = false;
            LogLevel currentLevel = EngineDiagnostics.Options.TraceLevel;
            if (EngineDiagnostics.TryParseLevel(_preferences.TraceLevel, out LogLevel parsedLevel))
            {
                currentLevel = parsedLevel;
            }

            if (PreferencesUi.BeginComboRow(Loc.T("Trace level") + "##prefTraceLevel",
                    Loc.T(EngineDiagnostics.LevelName(currentLevel))))
            {
                LogLevel[] levels =
                {
                    LogLevel.None, LogLevel.Critical, LogLevel.Error, LogLevel.Warning, LogLevel.Info,
                    LogLevel.Debug, LogLevel.Trace
                };
                for (int i = 0; i < levels.Length; i++)
                {
                    LogLevel level = levels[i];
                    if (ImGui.Selectable(Loc.T(EngineDiagnostics.LevelName(level)) + "##prefTrace" + i,
                            level == currentLevel))
                    {
                        _preferences.TraceLevel = EngineDiagnostics.LevelName(level);
                        diagnosticsChanged = true;
                    }
                }

                ImGui.EndCombo();
            }

            bool debugValidation = _preferences.EnableDebugValidation;
            if (PreferencesUi.ToggleRow(Loc.T("Enable debug validations"), ref debugValidation))
            {
                _preferences.EnableDebugValidation = debugValidation;
                diagnosticsChanged = true;
            }

            bool strictValidation = _preferences.StrictValidation;
            if (PreferencesUi.ToggleRow(Loc.T("Strict validation (Debug)"), ref strictValidation))
            {
                _preferences.StrictValidation = strictValidation;
                diagnosticsChanged = true;
            }

            bool consoleLogs = _preferences.WriteLogsToConsole;
            if (PreferencesUi.ToggleRow(Loc.T("Write logs to console"), ref consoleLogs))
            {
                _preferences.WriteLogsToConsole = consoleLogs;
                diagnosticsChanged = true;
            }

            bool fileLogs = _preferences.WriteLogsToFile;
            if (PreferencesUi.ToggleRow(Loc.T("Write logs to file"), ref fileLogs))
            {
                _preferences.WriteLogsToFile = fileLogs;
                diagnosticsChanged = true;
            }

            if (diagnosticsChanged)
            {
                ApplyAndSave(false);
            }

            PreferencesUi.GroupHeader(Loc.T("Advanced"));
            if (PreferencesUi.RowButton(Loc.T("Workspace"), Loc.T("Reset Tool Window Layout"), "prefResetLayout",
                    240f))
            {
                SpaceWork?.ToolWindows?.RequestResetLayout();
                _status = Loc.T("Settings saved.");
                _statusIsError = false;
            }
        }

        /// <summary>
        /// Renders the footer using the specified scale
        /// </summary>
        /// <param name="scale">The scale</param>
        private void RenderFooter(float scale)
        {
            ImGui.Separator();
            if (!string.IsNullOrEmpty(_status))
            {
                ImGui.AlignTextToFramePadding();
                ImGui.TextColored(_statusIsError ? EditorTheme.Error : EditorTheme.Success,
                    (_statusIsError ? FontAwesome5.TimesCircle : FontAwesome5.CheckCircle) + "  " + _status);
                ImGui.SameLine();
            }

            float buttonWidth = 126f * scale;
            float height = 28f * scale;
            float spacing = 8f * scale;
            float totalWidth = (buttonWidth * 2f) + spacing;
            ImGui.SetCursorPosX(MathF.Max(0f, ImGui.GetWindowWidth() - totalWidth - 14f * scale));
            if (PreferencesUi.SecondaryButton(Loc.T("Reset defaults"), "prefResetDefaults", buttonWidth, height))
            {
                ResetToDefaults();
            }

            ImGui.SameLine(0f, spacing);
            if (PreferencesUi.PrimaryButton(Loc.T("Save"), "prefSave", buttonWidth, height))
            {
                ApplyAndSave(true);
            }
        }

        /// <summary>Changes the active UI language, applies it immediately and persists preferences.</summary>
        public bool ChangeLanguage(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return false;
            }

            _preferences.LanguageCode = Loc.NormalizeLanguage(code);
            if (EngineLocalization.IsInitialized)
            {
                EngineLocalization.SetLanguage(_preferences.LanguageCode);
            }
            else
            {
                Loc.SetLanguage(_preferences.LanguageCode);
            }

            return ApplyAndSave(false);
        }

        /// <summary>Applies preferences to runtime services and persists them to the store.</summary>
        public bool ApplyAndSave(bool applyDisplay = false)
        {
            if (_preferences == null)
            {
                _preferences = SpaceWork?.Aspect?.CreateDefaultPreferences() ?? new ScenePreferences();
            }

            _preferences.Normalize();
            ApplyRuntimeState(applyDisplay);
            try
            {
                ScenePreferencesStore store = _store ?? new ScenePreferencesStore();
                if (!store.Save(_preferences, out string error))
                {
                    _status = string.IsNullOrWhiteSpace(error) ? "Save failed." : error;
                    _statusIsError = true;
                    return false;
                }

                _status = Loc.T("Saved");
                _statusIsError = false;
                return true;
            }
            catch (Exception exception)
            {
                _status = exception.Message;
                _statusIsError = true;
                return false;
            }
        }

        /// <summary>Restores every persisted preference to its default value.</summary>
        public void ResetToDefaults()
        {
            _preferences = SpaceWork?.Aspect?.CreateDefaultPreferences() ?? new ScenePreferences();
            _preferences.Normalize();
            if (EngineLocalization.IsInitialized && ScenePreferences.IsKnownLanguage(_preferences.LanguageCode))
            {
                EngineLocalization.SetLanguage(_preferences.LanguageCode);
            }

            ApplyAndSave(true);
            _status = Loc.T("Settings saved.");
            _statusIsError = false;
        }

        /// <summary>
        /// Applies the runtime state using the specified apply display
        /// </summary>
        /// <param name="applyDisplay">The apply display</param>
        private void ApplyRuntimeState(bool applyDisplay)
        {
            if (_preferences == null)
            {
                return;
            }

            EngineRuntimeSettings.Apply(_preferences);
            SpaceWork?.Editor?.ApplyPreferences(_preferences);

            if (applyDisplay && GraphicsRuntime.Platform != null)
            {
                EngineRuntimeSettings.ApplyDisplay(out _);
            }

            SceneAudioSystem runtimeAudio = SpaceWork?.Editor?.RuntimeAudio;
            if (runtimeAudio != null)
            {
                runtimeAudio.ApplySettings(EngineRuntimeSettings.Audio);
            }
        }

        /// <summary>
        /// Draws the choice using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="labelKey">The label key</param>
        /// <param name="values">The values</param>
        /// <param name="displayKeys">The display keys</param>
        /// <param name="current">The current</param>
        /// <param name="selected">The selected</param>
        /// <returns>The changed</returns>
        private static bool DrawChoice(string id, string labelKey, string[] values, string[] displayKeys,
            string current, out string selected)
        {
            selected = current;
            string previewKey = current;
            for (int i = 0; i < values.Length; i++)
            {
                if (string.Equals(values[i], current, StringComparison.OrdinalIgnoreCase))
                {
                    previewKey = displayKeys[i];
                    break;
                }
            }

            bool changed = false;
            if (PreferencesUi.BeginComboRow(Loc.T(labelKey) + "##" + id, Loc.T(previewKey)))
            {
                for (int i = 0; i < values.Length; i++)
                {
                    bool isSelected = string.Equals(values[i], current, StringComparison.OrdinalIgnoreCase);
                    if (ImGui.Selectable(Loc.T(displayKeys[i]) + "##" + id + i, isSelected))
                    {
                        selected = values[i];
                        changed = true;
                    }
                }

                ImGui.EndCombo();
            }

            return changed;
        }
    }
}
