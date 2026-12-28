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
        private static readonly string[] QualityLabels = {"Low", "Medium", "High", "Ultra"};
        private static readonly GraphicsQualityPreset[] QualityPresets =
        {
            GraphicsQualityPreset.Low, GraphicsQualityPreset.Medium, GraphicsQualityPreset.High,
            GraphicsQualityPreset.Ultra
        };

        private static readonly string[] WindowModeValues =
        {
            "Windowed", "BorderlessFullscreen", "ExclusiveFullscreen"
        };

        private static readonly string[] WindowModeLabels =
        {
            "Windowed", "Borderless fullscreen", "Exclusive fullscreen"
        };

        private static readonly string[] TextureFilterValues = {"Nearest", "Linear"};

        private readonly ScenePreferencesStore _store;
        private ScenePreferences _preferences;
        private bool _loaded;
        private int _activeTab;
        private string _status = string.Empty;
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

        /// <inheritdoc />
        public override void OnRender(float scale)
        {
            EnsureLoaded();
            RenderTabs(scale);

            float footerHeight = 44f * scale;
            float bodyHeight = MathF.Max(160f, ImGui.GetContentRegionAvail().Y - footerHeight);
            ImGui.BeginChild("##HubPreferencesBody", new Vector2F(0f, bodyHeight), false, ImGuiWindowFlags.None);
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

            ImGui.EndChild();
            RenderFooter(scale);
        }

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

        private void RenderTabs(float scale)
        {
            float height = 32f * scale;
            if (HubUi.PillButton("prefs-general", FontAwesome5.SlidersH + " " + Loc.T("General"), _activeTab == 0, height))
            {
                _activeTab = 0;
            }

            ImGui.SameLine();
            if (HubUi.PillButton("prefs-graphics", FontAwesome5.Palette + " " + Loc.T("Graphics"), _activeTab == 1, height))
            {
                _activeTab = 1;
            }

            ImGui.SameLine();
            if (HubUi.PillButton("prefs-audio", FontAwesome5.VolumeUp + " " + Loc.T("Audio"), _activeTab == 2, height))
            {
                _activeTab = 2;
            }

            ImGui.SameLine();
            if (HubUi.PillButton("prefs-editor", FontAwesome5.Wrench + " " + Loc.T("Editor"), _activeTab == 3, height))
            {
                _activeTab = 3;
            }

            ImGui.Spacing();
        }

        private void RenderGeneralTab(float scale)
        {
            RenderLanguageCard(scale);
            ImGui.Spacing();
            RenderScaleCard(scale);
            ImGui.Spacing();
            RenderRecentProjectsCard(scale);
        }

        private void RenderLanguageCard(float scale)
        {
            IReadOnlyList<LanguageInfo> languages = Loc.Languages;
            float available = MathF.Max(200f, ImGui.GetContentRegionAvail().X - 26f * scale);
            int rows = 1;
            float rowWidth = 0f;
            for (int i = 0; i < languages.Count; i++)
            {
                float width = MathF.Max(120f * scale, EditorUi.MeasureText(languages[i].NativeName).X + 30f * scale);
                if (rowWidth > 0f && rowWidth + width > available)
                {
                    rows++;
                    rowWidth = 0f;
                }

                rowWidth += width + 8f * scale;
            }

            float height = (64f + rows * 36f) * scale;
            HubUi.BeginCard("##PrefLanguageCard", new Vector2F(0f, height));
            string currentName = Loc.CurrentLanguage;
            for (int i = 0; i < languages.Count; i++)
            {
                if (languages[i].Code == _preferences.LanguageCode)
                {
                    currentName = languages[i].NativeName;
                    break;
                }
            }

            HubUi.CardHeading(FontAwesome5.Globe, Loc.T("Language"), currentName);
            float cursorX = 0f;
            for (int i = 0; i < languages.Count; i++)
            {
                LanguageInfo info = languages[i];
                float width = MathF.Max(120f * scale, EditorUi.MeasureText(info.NativeName).X + 30f * scale);
                if (cursorX > 0f && cursorX + width > available)
                {
                    cursorX = 0f;
                }
                else if (cursorX > 0f)
                {
                    ImGui.SameLine();
                }

                if (HubUi.PillButton("prefLang_" + info.Code, info.NativeName, info.Code == _preferences.LanguageCode,
                        28f * scale, width))
                {
                    ChangeLanguage(info.Code);
                }

                cursorX += width + 8f * scale;
            }

            HubUi.EndCard();
        }

        private void RenderScaleCard(float scale)
        {
            HubUi.BeginCard("##PrefScaleCard", new Vector2F(0f, 108f * scale));
            HubUi.CardHeading(FontAwesome5.SlidersH, Loc.T("Interface scale"),
                MathF.Round(_preferences.UiScale * 100f).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "%");
            float uiScale = _preferences.UiScale;
            ImGui.SetNextItemWidth(MathF.Min(320f * scale, MathF.Max(120f, ImGui.GetContentRegionAvail().X - 210f * scale)));
            if (ImGui.SliderFloat("##PrefUiScale", ref uiScale, 0.75f, 1.5f, "%.2f"))
            {
                _preferences.UiScale = MathF.Round(uiScale * 100f) / 100f;
                ApplyAndSave();
            }

            ImGui.SameLine();
            if (HubUi.PillButton("prefScaleCompact", Loc.T("Compact"), MathF.Abs(_preferences.UiScale - 0.85f) < 0.01f,
                    26f * scale))
            {
                _preferences.UiScale = 0.85f;
                ApplyAndSave();
            }

            ImGui.SameLine();
            if (HubUi.PillButton("prefScaleDefault", Loc.T("Default"), MathF.Abs(_preferences.UiScale - 1f) < 0.01f,
                    26f * scale))
            {
                _preferences.UiScale = 1f;
                ApplyAndSave();
            }

            ImGui.SameLine();
            if (HubUi.PillButton("prefScaleLarge", Loc.T("Large"), MathF.Abs(_preferences.UiScale - 1.15f) < 0.01f,
                    26f * scale))
            {
                _preferences.UiScale = 1.15f;
                ApplyAndSave();
            }

            HubUi.EndCard();
        }

        private void RenderRecentProjectsCard(float scale)
        {
            HubUi.BeginCard("##PrefRecentProjectsCard", new Vector2F(0f, 116f * scale));
            HubProjectsSectionAccess(out ProjectsSection projectsSection, out int count);
            HubUi.CardHeading(FontAwesome5.FolderOpen, Loc.T("Recent projects"),
                Loc.F("Recent project list: {0}", count));
            if (HubUi.SecondaryButton(FontAwesome5.Trash + " " + Loc.T("Clear Recent Projects"), "prefClearRecents",
                    220f * scale, 30f * scale))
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

            HubUi.EndCard();
        }

        private void HubProjectsSectionAccess(out ProjectsSection section, out int count)
        {
            section = SpaceWork?.HubWindow?.ProjectsSection;
            count = 0;
            if (section != null)
            {
                count = section.Catalog.GetRecords().Count;
            }
        }

        private void RenderGraphicsTab(float scale)
        {
            HubUi.BeginCard("##PrefGraphicsPreset", new Vector2F(0f, 104f * scale));
            HubUi.CardHeading(FontAwesome5.Palette, Loc.T("Quality preset"), _preferences.GraphicsQuality);
            for (int i = 0; i < QualityPresets.Length; i++)
            {
                GraphicsQualityPreset preset = QualityPresets[i];
                bool selected = string.Equals(_preferences.GraphicsQuality, preset.ToString(),
                    StringComparison.OrdinalIgnoreCase);
                if (i > 0)
                {
                    ImGui.SameLine();
                }

                if (HubUi.PillButton("prefQuality_" + i, Loc.T(QualityLabels[i]), selected, 28f * scale, 88f * scale))
                {
                    EngineRuntimeSettings.ApplyGraphicsPreset(_preferences, preset);
                    ApplyAndSave(false);
                }
            }

            HubUi.EndCard();
            ImGui.Spacing();

            HubUi.BeginCard("##PrefDisplayCard", new Vector2F(0f, 306f * scale));
            HubUi.CardHeading(FontAwesome5.Desktop, Loc.T("Display"));
            bool displayChanged = false;
            bool vsync = _preferences.VSync;
            if (ImGui.Checkbox(Loc.T("VSync") + "##prefVsync", ref vsync))
            {
                _preferences.VSync = vsync;
                displayChanged = true;
            }

            int targetFps = _preferences.TargetFps;
            ImGui.SetNextItemWidth(MathF.Min(240f, MathF.Max(120f, ImGui.GetContentRegionAvail().X - 150f)));
            if (ImGui.SliderInt(Loc.T("Target FPS") + "##prefTargetFps", ref targetFps, 0, 240, "%d"))
            {
                _preferences.TargetFps = targetFps;
                displayChanged = true;
            }

            float renderScale = _preferences.RenderScale;
            ImGui.SetNextItemWidth(MathF.Min(240f, MathF.Max(120f, ImGui.GetContentRegionAvail().X - 150f)));
            if (ImGui.SliderFloat(Loc.T("Render scale") + "##prefRenderScale", ref renderScale, 0.5f, 1.5f, "%.2f"))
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
            ImGui.SetNextItemWidth(140f);
            if (ImGui.DragInt(Loc.T("Resolution width") + "##prefResW", ref width, 8f, 320, 7680, "%d"))
            {
                _preferences.ResolutionWidth = width;
                displayChanged = true;
            }

            int height = _preferences.ResolutionHeight;
            ImGui.SetNextItemWidth(140f);
            if (ImGui.DragInt(Loc.T("Resolution height") + "##prefResH", ref height, 8f, 240, 4320, "%d"))
            {
                _preferences.ResolutionHeight = height;
                displayChanged = true;
            }

            bool filterChanged = DrawChoice("prefTextureFilter", "Texture filtering", TextureFilterValues,
                TextureFilterValues, _preferences.TextureFilter, out string textureFilter);
            if (filterChanged)
            {
                _preferences.TextureFilter = textureFilter;
                _preferences.GraphicsQuality = "Custom";
            }

            if (displayChanged || filterChanged)
            {
                ApplyAndSave(displayChanged);
            }

            HubUi.EndCard();
            ImGui.Spacing();

            HubUi.BeginCard("##PrefImageCard", new Vector2F(0f, 228f * scale));
            HubUi.CardHeading(FontAwesome5.Image, Loc.T("Image"));
            bool imageChanged = false;
            ImGui.SetNextItemWidth(MathF.Min(260f, MathF.Max(120f, ImGui.GetContentRegionAvail().X - 120f)));
            float brightness = _preferences.Brightness;
            if (ImGui.SliderFloat(Loc.T("Brightness") + "##prefBrightness", ref brightness, 0.25f, 2f, "%.2f"))
            {
                _preferences.Brightness = brightness;
                imageChanged = true;
            }

            ImGui.SetNextItemWidth(MathF.Min(260f, MathF.Max(120f, ImGui.GetContentRegionAvail().X - 120f)));
            float contrast = _preferences.Contrast;
            if (ImGui.SliderFloat(Loc.T("Contrast") + "##prefContrast", ref contrast, 0.25f, 2f, "%.2f"))
            {
                _preferences.Contrast = contrast;
                imageChanged = true;
            }

            ImGui.SetNextItemWidth(MathF.Min(260f, MathF.Max(120f, ImGui.GetContentRegionAvail().X - 120f)));
            float saturation = _preferences.Saturation;
            if (ImGui.SliderFloat(Loc.T("Saturation") + "##prefSaturation", ref saturation, 0f, 2f, "%.2f"))
            {
                _preferences.Saturation = saturation;
                imageChanged = true;
            }

            ImGui.SetNextItemWidth(MathF.Min(260f, MathF.Max(120f, ImGui.GetContentRegionAvail().X - 120f)));
            float gamma = _preferences.Gamma;
            if (ImGui.SliderFloat(Loc.T("Gamma") + "##prefGamma", ref gamma, 0.25f, 2.5f, "%.2f"))
            {
                _preferences.Gamma = gamma;
                imageChanged = true;
            }

            ImGui.SetNextItemWidth(MathF.Min(260f, MathF.Max(120f, ImGui.GetContentRegionAvail().X - 120f)));
            float vignette = _preferences.Vignette;
            if (ImGui.SliderFloat(Loc.T("Vignette") + "##prefVignette", ref vignette, 0f, 1f, "%.2f"))
            {
                _preferences.Vignette = vignette;
                imageChanged = true;
            }

            if (imageChanged)
            {
                _preferences.GraphicsQuality = "Custom";
                ApplyAndSave(false);
            }

            HubUi.EndCard();
            ImGui.Spacing();
            if (HubUi.SecondaryButton(Loc.T("Reset graphics"), "prefResetGraphics", 160f * scale, 30f * scale))
            {
                float uiScale = _preferences.UiScale;
                _preferences.ResetVideo();
                _preferences.UiScale = uiScale;
                ApplyAndSave(true);
            }
        }

        private void RenderAudioTab(float scale)
        {
            HubUi.BeginCard("##PrefMixerCard", new Vector2F(0f, 268f * scale));
            HubUi.CardHeading(FontAwesome5.VolumeUp, Loc.T("Audio mixer"));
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

            HubUi.EndCard();
            ImGui.Spacing();

            HubUi.BeginCard("##PrefAudioOptionsCard", new Vector2F(0f, 122f * scale));
            HubUi.CardHeading(FontAwesome5.Headphones, Loc.T("Audio"));
            int maxVoices = _preferences.MaxAudioVoices;
            ImGui.SetNextItemWidth(MathF.Min(220f, MathF.Max(120f, ImGui.GetContentRegionAvail().X - 140f)));
            bool audioOptionChanged = false;
            if (ImGui.SliderInt(Loc.T("Max voices") + "##prefMaxVoices", ref maxVoices, 1, 128, "%d"))
            {
                _preferences.MaxAudioVoices = maxVoices;
                audioOptionChanged = true;
            }

            bool spatial = _preferences.SpatialAudioEnabled;
            if (ImGui.Checkbox(Loc.T("Spatial audio") + "##prefSpatialAudio", ref spatial))
            {
                _preferences.SpatialAudioEnabled = spatial;
                audioOptionChanged = true;
            }

            if (audioOptionChanged)
            {
                ApplyAndSave(false);
            }

            HubUi.EndCard();
            ImGui.Spacing();
            if (HubUi.SecondaryButton(Loc.T("Reset audio"), "prefResetAudio", 160f * scale, 30f * scale))
            {
                _preferences.ResetAudio();
                ApplyAndSave(false);
            }
        }

        private bool RenderBusRow(string id, string labelKey, string muteKey, ref float volume, ref bool muted)
        {
            float pct = MathF.Round(volume * 100f);
            bool changed = false;
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(EditorTheme.TextSecondary, Loc.T(labelKey));
            ImGui.SameLine();
            ImGui.SetNextItemWidth(MathF.Max(100f, ImGui.GetContentRegionAvail().X - 58f));
            if (ImGui.SliderFloat("##prefBus_" + id, ref pct, 0f, 100f, "%.0f%%"))
            {
                volume = Math.Clamp(pct / 100f, 0f, 1f);
                changed = true;
            }

            ImGui.SameLine();
            bool nextMuted = muted;
            if (ImGui.Checkbox("##prefMute_" + id, ref nextMuted))
            {
                muted = nextMuted;
                changed = true;
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(Loc.T(muteKey));
            }

            return changed;
        }

        private void RenderEditorTab(float scale)
        {
            HubUi.BeginCard("##PrefEditorSceneCard", new Vector2F(0f, 96f * scale));
            HubUi.CardHeading(FontAwesome5.LayerGroup, Loc.T("2D Scene View"));
            bool showGrid = _preferences.ShowGrid;
            if (ImGui.Checkbox(Loc.T("Show Grid") + "##prefShowGrid", ref showGrid))
            {
                _preferences.ShowGrid = showGrid;
                if (SpaceWork?.Editor != null)
                {
                    SpaceWork.Editor.ShowGrid = showGrid;
                }

                ApplyAndSave(false);
            }

            HubUi.EndCard();
            ImGui.Spacing();

            HubUi.BeginCard("##PrefDiagnosticsCard", new Vector2F(0f, 226f * scale));
            HubUi.CardHeading(FontAwesome5.ClipboardList, Loc.T("Diagnostics"));
            bool diagnosticsChanged = false;
            LogLevel currentLevel = EngineDiagnostics.Options.TraceLevel;
            if (EngineDiagnostics.TryParseLevel(_preferences.TraceLevel, out LogLevel parsedLevel))
            {
                currentLevel = parsedLevel;
            }

            ImGui.SetNextItemWidth(180f);
            if (ImGui.BeginCombo("##prefTraceLevel", Loc.T(EngineDiagnostics.LevelName(currentLevel))))
            {
                LogLevel[] levels =
                {
                    LogLevel.None, LogLevel.Critical, LogLevel.Error, LogLevel.Warning, LogLevel.Info,
                    LogLevel.Debug, LogLevel.Trace
                };
                for (int i = 0; i < levels.Length; i++)
                {
                    LogLevel level = levels[i];
                    if (ImGui.Selectable(Loc.T(EngineDiagnostics.LevelName(level)) + "##prefTrace" + i, level == currentLevel))
                    {
                        _preferences.TraceLevel = EngineDiagnostics.LevelName(level);
                        diagnosticsChanged = true;
                    }
                }

                ImGui.EndCombo();
            }

            ImGui.SameLine();
            ImGui.TextDisabled(Loc.T("Trace level"));
            bool debugValidation = _preferences.EnableDebugValidation;
            if (ImGui.Checkbox(Loc.T("Enable debug validations") + "##prefDebugValidation", ref debugValidation))
            {
                _preferences.EnableDebugValidation = debugValidation;
                diagnosticsChanged = true;
            }

            bool strictValidation = _preferences.StrictValidation;
            if (ImGui.Checkbox(Loc.T("Strict validation (Debug)") + "##prefStrictValidation", ref strictValidation))
            {
                _preferences.StrictValidation = strictValidation;
                diagnosticsChanged = true;
            }

            bool consoleLogs = _preferences.WriteLogsToConsole;
            if (ImGui.Checkbox(Loc.T("Write logs to console") + "##prefConsoleLogs", ref consoleLogs))
            {
                _preferences.WriteLogsToConsole = consoleLogs;
                diagnosticsChanged = true;
            }

            bool fileLogs = _preferences.WriteLogsToFile;
            if (ImGui.Checkbox(Loc.T("Write logs to file") + "##prefFileLogs", ref fileLogs))
            {
                _preferences.WriteLogsToFile = fileLogs;
                diagnosticsChanged = true;
            }

            if (diagnosticsChanged)
            {
                ApplyAndSave(false);
            }

            HubUi.EndCard();
            ImGui.Spacing();

            HubUi.BeginCard("##PrefMaintenanceCard", new Vector2F(0f, 124f * scale));
            HubUi.CardHeading(FontAwesome5.Wrench, Loc.T("Advanced"));
            if (HubUi.SecondaryButton(FontAwesome5.Cog + " " + Loc.T("Reset Tool Window Layout"), "prefResetLayout",
                    240f * scale, 30f * scale))
            {
                SpaceWork?.ToolWindows?.RequestResetLayout();
                _status = Loc.T("Settings saved.");
                _statusIsError = false;
            }

            HubUi.EndCard();
        }

        private void RenderFooter(float scale)
        {
            ImGui.Separator();
            if (!string.IsNullOrEmpty(_status))
            {
                ImGui.TextColored(_statusIsError ? EditorTheme.Error : EditorTheme.Success,
                    (_statusIsError ? FontAwesome5.TimesCircle : FontAwesome5.CheckCircle) + "  " + _status);
                ImGui.SameLine();
            }

            float buttonWidth = 132f * scale;
            float totalButtonsWidth = buttonWidth * 2f + 8f * scale;
            ImGui.SetCursorPosX(MathF.Max(0f, ImGui.GetWindowWidth() - totalButtonsWidth - 28f * scale));
            if (HubUi.PrimaryButton(Loc.T("Save"), "prefSave", buttonWidth, 30f * scale))
            {
                ApplyAndSave(true);
            }

            ImGui.SameLine();
            if (HubUi.SecondaryButton(Loc.T("Reset defaults"), "prefResetDefaults", buttonWidth, 30f * scale))
            {
                ResetToDefaults();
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

        private void ApplyRuntimeState(bool applyDisplay)
        {
            if (_preferences == null)
            {
                return;
            }

            EngineRuntimeSettings.Apply(_preferences);
            if (SpaceWork?.Editor != null)
            {
                SpaceWork.Editor.ShowGrid = _preferences.ShowGrid;
            }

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

            ImGui.SetNextItemWidth(220f);
            bool changed = false;
            if (ImGui.BeginCombo(Loc.T(labelKey) + "##" + id, Loc.T(previewKey)))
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
