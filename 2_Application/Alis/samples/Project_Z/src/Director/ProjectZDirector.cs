// --------------------------------------------------------------------------
//  File:ProjectZDirector.cs
//  Alis: PROJECT Z - ImmediateModeGame director: lifecycle, input, audio, menus and session flow
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.ProjectZ
{
    public enum ProjectZScreen { MainMenu, NewGame, LoadGame, Settings, Help, Game }
    public enum ProjectZPanel { None, Inventory, Health, Crafting, Cook, Build, Map, Radio, Survivors, Vehicle, Pause }

    internal sealed class ToastEntry
    {
        public string Text = string.Empty;
        public Color Color;
        public float Life;
        public float MaxLife;
    }

    public sealed partial class ProjectZDirector : ImmediateModeGame
    {
        public const float DesignW = 1280f;
        public const float DesignH = 720f;

        private static readonly string[] NamePresets = { "Alex", "Mara", "Rook", "June", "Theo", "Nadia", "Cole", "Iris" };
        private static readonly float[] LootValues = { 0.5f, 0.75f, 1.0f, 1.25f, 1.5f, 1.75f, 2.0f };
        private static readonly float[] ZombieValues = { 0.25f, 0.5f, 0.75f, 1.0f, 1.25f, 1.5f, 1.75f, 2.0f };
        private static readonly float[] TimeSpeeds = { 0.5f, 1.0f, 2.0f, 4.0f, 8.0f };
        private static readonly GameMode[] Modes = { GameMode.Survival, GameMode.Permadeath, GameMode.Sandbox };

        private readonly ProjectZConfiguration _config = new ProjectZConfiguration();
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private readonly List<ToastEntry> _toasts = new List<ToastEntry>();
        private readonly List<GameEvent> _eventBuffer = new List<GameEvent>();
        private readonly HashSet<ConsoleKey> _keysDown = new HashSet<ConsoleKey>();

        private ProjectZScreen _screen = ProjectZScreen.MainMenu;
        private ProjectZPanel _panel = ProjectZPanel.None;
        private ProjectZGame _game;
        private bool _successorMode;
        private bool _blockUiInput;

        private float _time;
        private float _screenFade;
        private float _bannerTimer;
        private string _bannerText = string.Empty;
        private Color _bannerColor;
        private float _cameraX, _cameraY;
        private bool _cameraSnap = true;
        private float _stepSoundTimer;
        private float _damageFlash;

        private float _mouseX, _mouseY;
        private bool _mouseValid;
        private bool _leftPressed, _leftDown, _rightPressed;

        private AudioSource _music;
        private bool _musicReady;
        private string _musicTrack = string.Empty;
        private float _lastMusicVolume = -1f;

        // Character creation state.
        private string _nameText = "Alex";
        private int _namePresetIndex;
        private int _professionIndex;
        private readonly HashSet<TraitType> _selectedTraits = new HashSet<TraitType>();
        private int _modeIndex;
        private bool _useCustomSeed;
        private string _seedText = "20260417";
        private int _lootIndex = 2;
        private int _zombieIndex = 3;
        private int _timeIndex = 1;
        private bool _optInfection = true;
        private bool _optEvents = true;
        private bool _optHordes = true;
        private bool _optAllowNewCharacter = true;
        private int _editingField; // 0 none, 1 name, 2 seed
        private bool _replaceOnType;
        private string _creationError = string.Empty;

        // Panel paging and selections.
        private int _inventoryPage;
        private int _inventorySelected;
        private int _containerPage;
        private int _containerSelected;
        private int _healthPartIndex;
        private int _healthInjuryIndex;
        private int _craftPage;
        private int _craftSelected;
        private int _cookPage;
        private int _cookSelected;
        private int _buildPage;
        private int _buildSelected;
        private int _radioPage;
        private int _radioSelected;
        private int _survivorPage;
        private int _selectedSurvivorId = -1;
        private int _selectedVehicleId = -1;
        private int _vehicleCargoSelected;
        private int _mapPage;
        private string _lastLoadError = string.Empty;
        private string _lastSaveMessage = string.Empty;

        public ProjectZConfiguration Configuration => _config;
        public ProjectZGame Game => _game;
        public ProjectZScreen Screen => _screen;
        public ProjectZPanel Panel => _panel;
        protected override float DesignWidth => DesignW;
        protected override float DesignHeight => DesignH;

        protected override void OnGameStart()
        {
            _config.Settings.Sanitize();
            UpdateMusicTrack();
        }

        protected override void OnGameExit()
        {
            try { _config.SaveSettings(); } catch (Exception) { }
            try { if (_musicReady) _music.Stop(); } catch (Exception) { }
        }

        // ------------------------------------------------------------------
        //  Audio and images
        // ------------------------------------------------------------------

        private Image GetImage(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return null;
            if (_images.TryGetValue(fileName, out Image cached)) return cached;
            Image loaded = TryLoadImage(fileName);
            _images[fileName] = loaded;
            return loaded;
        }

        private void Sfx(string file, float scale = 1f)
        {
            if (string.IsNullOrEmpty(file)) return;
            if (!_config.Settings.SfxEnabled || _config.Settings.SfxVolume <= 0) return;
            try { PlaySound(file, Math.Max(3f, _config.Settings.SfxVolume * scale)); } catch (Exception) { }
        }

        private void UpdateMusicTrack()
        {
            bool inGame = _screen == ProjectZScreen.Game && _game != null && !_game.RunEnded;
            string wanted = inGame ? "Audio/music_game.wav" : "Audio/music_menu.wav";
            float factor = inGame ? 0.22f : 0.30f;
            float target = _config.Settings.MusicEnabled ? Math.Max(0f, Math.Min(100f, _config.Settings.MusicVolume)) * factor : 0f;
            try
            {
                if (wanted != _musicTrack)
                {
                    if (_musicReady) { _music.Stop(); _musicReady = false; }
                    _musicTrack = wanted;
                    _lastMusicVolume = -1f;
                    if (target > 0.1f)
                    {
                        _music = CreateAudioSource(wanted, true, target);
                        _music.Play();
                        _musicReady = true;
                        _lastMusicVolume = target;
                    }
                }
                else if (_musicReady && Math.Abs(target - _lastMusicVolume) > 0.3f)
                {
                    if (target <= 0.1f) { _music.Stop(); _musicReady = false; _lastMusicVolume = target; }
                    else { _music.Volume = target; _lastMusicVolume = target; }
                }
                else if (!_musicReady && target > 0.1f)
                {
                    _music = CreateAudioSource(wanted, true, target);
                    _music.Play();
                    _musicReady = true;
                    _lastMusicVolume = target;
                }
            }
            catch (Exception) { }
        }

        private void ShowToast(string text, Color color, float life = 4.0f)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            _toasts.Add(new ToastEntry { Text = text, Color = color, Life = life, MaxLife = life });
            while (_toasts.Count > 7) _toasts.RemoveAt(0);
        }

        private void ShowBanner(string text, Color color, float seconds = 2.6f)
        {
            _bannerText = text ?? string.Empty;
            _bannerColor = color;
            _bannerTimer = seconds;
        }

        private void ReadPointer()
        {
            PointerState pointer = Context?.Pointer;
            _leftPressed = false; _leftDown = false; _rightPressed = false;
            if (pointer != null && pointer.HasData)
            {
                Vector2F logical = Viewport.ToLogical(pointer.X, pointer.Y);
                _mouseX = logical.X; _mouseY = logical.Y; _mouseValid = true;
                _leftPressed = pointer.WasPressed(PointerButton.Left);
                _leftDown = pointer.IsDown(PointerButton.Left);
                _rightPressed = pointer.WasPressed(PointerButton.Right);
            }
            else _mouseValid = false;
        }

        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            ReadPointer();
            if (_screenFade > 0f) _screenFade = Math.Max(0f, _screenFade - deltaTime * 4.0f);
            if (_bannerTimer > 0f) _bannerTimer = Math.Max(0f, _bannerTimer - deltaTime);
            if (_damageFlash > 0f) _damageFlash = Math.Max(0f, _damageFlash - deltaTime * 2.2f);
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                _toasts[i].Life -= deltaTime;
                if (_toasts[i].Life <= 0f) _toasts.RemoveAt(i);
            }

            if (_screen == ProjectZScreen.Game && _game != null)
            {
                WorldState w = _game.World;
                if (!_game.RunEnded && _panel != ProjectZPanel.Pause)
                {
                    float mx = 0f, my = 0f;
                    if (_panel == ProjectZPanel.None && !w.Player.IsDead)
                    {
                        if (_keysDown.Contains(ConsoleKey.A) || _keysDown.Contains(ConsoleKey.LeftArrow)) mx -= 1f;
                        if (_keysDown.Contains(ConsoleKey.D) || _keysDown.Contains(ConsoleKey.RightArrow)) mx += 1f;
                        if (_keysDown.Contains(ConsoleKey.W) || _keysDown.Contains(ConsoleKey.UpArrow)) my -= 1f;
                        if (_keysDown.Contains(ConsoleKey.S) || _keysDown.Contains(ConsoleKey.DownArrow)) my += 1f;
                    }
                    KeyModifiers mods = Context?.Modifiers ?? KeyModifiers.None;
                    bool sprint = (mods & KeyModifiers.Shift) != 0;
                    bool sneak = (mods & KeyModifiers.Control) != 0;
                    _game.SetMoveInput(mx, my, sprint, sneak);
                    if (_panel == ProjectZPanel.None && !w.Player.IsInVehicle && !w.Player.IsDead)
                    {
                        bool wantAttack = _keysDown.Contains(ConsoleKey.F) || _keysDown.Contains(ConsoleKey.Spacebar);
                        bool mouseAttack = _leftPressed && _mouseValid && _mouseY > 40f && _mouseY < 560f && _mouseX > 8f && _mouseX < 440f;
                        if (mouseAttack) _leftPressed = false;
                        if ((wantAttack || mouseAttack) && w.ActiveAction.Kind == ActionKind.None && w.Player.AttackCooldown <= 0f)
                        {
                            AimPoint(out float ax, out float ay);
                            _game.AttackAt(ax, ay);
                        }
                        if ((mx != 0f || my != 0f) && !w.Player.Survival.IsSleeping)
                        {
                            _stepSoundTimer -= deltaTime;
                            if (_stepSoundTimer <= 0f) { _stepSoundTimer = sneak ? 0.55f : sprint ? 0.26f : 0.36f; Sfx("Audio/sfx_step.wav", 0.16f); }
                        }
                    }
                    _game.Update(deltaTime);
                    ProcessEvents(w);
                }
                if (_game.RunEnded && _panel == ProjectZPanel.None && _game.Paused) _game.Paused = false;
                if (_game.RunEnded) _panel = ProjectZPanel.None;
                UpdateCamera(deltaTime, _cameraSnap ? 1f : Math.Min(1f, deltaTime * 6.5f));
                _cameraSnap = false;
            }
            UpdateMusicTrack();
        }

        private void UpdateCamera(float dt, float blend)
        {
            if (_game?.World?.Player == null) return;
            WorldState w = _game.World;
            float ts = ProjectZConstants.TileSize;
            float halfW = DesignW * 0.5f, halfH = DesignH * 0.5f;
            float targetX = w.Player.X - halfW;
            float targetY = w.Player.Y - halfH;
            float maxX = Math.Max(0f, w.Width * ts - DesignW);
            float maxY = Math.Max(0f, w.Height * ts - DesignH);
            targetX = Math.Max(0f, Math.Min(maxX, targetX));
            targetY = Math.Max(0f, Math.Min(maxY, targetY));
            if (blend >= 1f || _cameraSnap) { _cameraX = targetX; _cameraY = targetY; }
            else { _cameraX += (targetX - _cameraX) * blend; _cameraY += (targetY - _cameraY) * blend; }
        }

        private void AimPoint(out float ax, out float ay)
        {
            CharacterState p = _game.World.Player;
            if (_mouseValid && _panel == ProjectZPanel.None)
            {
                ax = _mouseX + _cameraX; ay = _mouseY + _cameraY;
                return;
            }
            float fx = p.FacingX, fy = p.FacingY;
            float len = (float)Math.Sqrt(fx * fx + fy * fy);
            if (len < 0.01f) { fx = 0f; fy = 1f; len = 1f; }
            ax = p.X + fx / len * 64f; ay = p.Y + fy / len * 64f;
        }

        private void ProcessEvents(WorldState w)
        {
            _eventBuffer.Clear();
            _game.DrainEvents(_eventBuffer);
            for (int i = 0; i < _eventBuffer.Count; i++)
            {
                GameEvent e = _eventBuffer[i];
                Color color = EventColor(e);
                ShowToast(e.Message, color);
                switch (e.Type)
                {
                    case GameEventType.Combat:
                        Sfx(e.Message != null && (e.Message.IndexOf("shot", StringComparison.OrdinalIgnoreCase) >= 0 || e.Message.IndexOf("fire", StringComparison.OrdinalIgnoreCase) >= 0) ? "Audio/sfx_gunshot.wav" : "Audio/sfx_hit.wav", 0.55f);
                        break;
                    case GameEventType.Injury:
                        Sfx("Audio/sfx_death.wav", 0.42f); _damageFlash = Math.Max(_damageFlash, 0.55f);
                        break;
                    case GameEventType.Death:
                        Sfx("Audio/sfx_death.wav", 0.9f); ShowBanner("YOU DIED", new Color(255, 92, 92, 255), 3.5f);
                        break;
                    case GameEventType.Loot: Sfx("Audio/sfx_pickup.wav", 0.5f); break;
                    case GameEventType.Crafted: Sfx("Audio/sfx_craft.wav", 0.6f); break;
                    case GameEventType.Built: Sfx("Audio/sfx_build.wav", 0.65f); break;
                    case GameEventType.LevelUp:
                    case GameEventType.Skill: Sfx("Audio/sfx_levelup.wav", 0.55f); break;
                    case GameEventType.Save: Sfx("Audio/sfx_radio.wav", 0.25f); break;
                    case GameEventType.Npc: Sfx("Audio/sfx_radio.wav", 0.22f); break;
                    case GameEventType.WorldEvent:
                        Sfx("Audio/sfx_radio.wav", 0.5f);
                        ShowBanner("WORLD EVENT", color, 2.2f);
                        break;
                    case GameEventType.Radio: Sfx("Audio/sfx_radio.wav", 0.45f); break;
                    case GameEventType.Vehicle: Sfx("Audio/sfx_vehicle.wav", 0.35f); break;
                }
            }
        }

        private static Color EventColor(GameEvent e)
        {
            if (e.Type == GameEventType.Warning || e.Type == GameEventType.Injury || e.Type == GameEventType.Death) return new Color(255, 120, 120, 255);
            if (e.Type == GameEventType.ZombieKilled || e.Type == GameEventType.Skill || e.Type == GameEventType.LevelUp || e.Type == GameEventType.Built || e.Type == GameEventType.Crafted) return new Color(126, 228, 156, 255);
            if (e.Type == GameEventType.Loot) return new Color(255, 214, 102, 255);
            if (e.Type == GameEventType.Combat) return new Color(255, 170, 120, 255);
            if (e.Type == GameEventType.WorldEvent || e.Type == GameEventType.Radio) return new Color(110, 200, 255, 255);
            return new Color(220, 226, 238, 255);
        }

        // ------------------------------------------------------------------
        //  Screen flow
        // ------------------------------------------------------------------

        private void GoToScreen(ProjectZScreen screen)
        {
            if (screen != ProjectZScreen.Game)
            {
                _panel = ProjectZPanel.None;
                _editingField = 0;
            }
            _screen = screen;
            _screenFade = 1f;
            _keysDown.Clear();
            UpdateMusicTrack();
        }

        private void OpenSuccessorCreation()
        {
            if (_game == null) return;
            _successorMode = true;
            _creationError = string.Empty;
            _editingField = 0;
            _selectedTraits.Clear();
            _nameText = (_namePresetIndex + 1) % NamePresets.Length >= 0 ? NamePresets[(_namePresetIndex + 1) % NamePresets.Length] : "Alex";
            _namePresetIndex = (_namePresetIndex + 1) % NamePresets.Length;
            GoToScreen(ProjectZScreen.NewGame);
        }

        private void OpenNewGame()
        {
            _successorMode = false;
            _creationError = string.Empty;
            _editingField = 0;
            _selectedTraits.Clear();
            _nameText = NamePresets[Math.Abs(_namePresetIndex) % NamePresets.Length];
            GoToScreen(ProjectZScreen.NewGame);
        }

        private ProjectZGameOptions BuildOptions()
        {
            ProjectZGameOptions o;
            if (_successorMode && _game != null)
            {
                o = ProjectZGame.OptionsFromWorld(_game.World);
            }
            else
            {
                o = new ProjectZGameOptions
                {
                    Mode = Modes[Math.Max(0, Math.Min(Modes.Length - 1, _modeIndex))],
                    UseCustomSeed = _useCustomSeed,
                    Seed = ParseSeed(),
                    InfectionEnabled = _optInfection, InfectionChanceScale = 1f,
                    LootAbundance = LootValues[Math.Max(0, Math.Min(LootValues.Length - 1, _lootIndex))],
                    ZombiePopulationMultiplier = ZombieValues[Math.Max(0, Math.Min(ZombieValues.Length - 1, _zombieIndex))],
                    TimeMinutesPerSecond = TimeSpeeds[Math.Max(0, Math.Min(TimeSpeeds.Length - 1, _timeIndex))],
                    NeedRateScale = 1f, ZombieDamageScale = 1f,
                    DayNightEnabled = true, WeatherEnabled = true,
                    EventsEnabled = _optEvents, HordesEnabled = _optHordes,
                    ManualSaveAllowed = Modes[Math.Max(0, Math.Min(Modes.Length - 1, _modeIndex))] != GameMode.Permadeath,
                    AllowNewCharacterAfterDeath = _optAllowNewCharacter
                };
            }
            o.PlayerName = string.IsNullOrWhiteSpace(_nameText) ? "Alex" : _nameText.Trim();
            o.Profession = ProfessionDatabase.SelectableProfessions[Math.Max(0, Math.Min(ProfessionDatabase.SelectableProfessions.Length - 1, _professionIndex))];
            o.Traits = new List<TraitType>();
            for (int i = 0; i < TraitDatabase.AllTraits.Length; i++) if (_selectedTraits.Contains(TraitDatabase.AllTraits[i])) o.Traits.Add(TraitDatabase.AllTraits[i]);
            return o;
        }

        private ulong ParseSeed()
        {
            if (ulong.TryParse(_seedText, out ulong value) && value != 0UL) return value;
            return 20260417UL;
        }

        private void StartFromCreation()
        {
            ProjectZGameOptions options = BuildOptions();
            if (_successorMode && _game != null)
            {
                if (!_game.StartNewCharacterInSameWorld(options, out string error))
                {
                    _creationError = error;
                    ShowToast(error, new Color(255, 120, 120, 255));
                    Sfx("Audio/sfx_button.wav", 0.4f);
                    return;
                }
                _successorMode = false;
                _creationError = string.Empty;
                SetupSession(_game);
                _panel = ProjectZPanel.None;
                _cameraSnap = true;
                GoToScreen(ProjectZScreen.Game);
                Sfx("Audio/sfx_heal.wav", 0.6f);
                ShowBanner("A NEW SURVIVOR", new Color(126, 228, 156, 255), 2.4f);
                return;
            }
            _creationError = string.Empty;
            ProjectZGame game = ProjectZGame.CreateNew(options);
            SetupSession(game);
            _panel = ProjectZPanel.None;
            _cameraSnap = true;
            GoToScreen(ProjectZScreen.Game);
            Sfx("Audio/sfx_door.wav", 0.55f);
            ShowBanner("WILLOW CREEK", new Color(255, 196, 92, 255), 2.4f);
        }

        private void SetupSession(ProjectZGame game)
        {
            _game = game;
            if (_game == null) return;
            _game.SaveDirectory = _config.Directory;
            _game.AutosaveIntervalSeconds = _config.Settings.AutosaveMinutes <= 0 ? 0f : _config.Settings.AutosaveMinutes * 60f;
            _game.Paused = false;
            _cameraSnap = true;
            _toasts.Clear();
            _inventoryPage = _containerPage = 0;
            _inventorySelected = _containerSelected = 0;
            _healthPartIndex = _healthInjuryIndex = 0;
            _craftPage = _craftSelected = 0;
            _cookPage = _cookSelected = 0;
            _buildPage = _buildSelected = 0;
            _radioPage = _radioSelected = 0;
            _survivorPage = 0;
            _selectedSurvivorId = -1;
            _selectedVehicleId = -1;
            _vehicleCargoSelected = 0;
            _stepSoundTimer = 0f;
        }

        private void LoadSlot(string slot)
        {
            ProjectZGame loaded = _config.LoadGame(slot, out string error);
            if (loaded == null)
            {
                _lastLoadError = string.IsNullOrEmpty(error) ? "Could not load that save." : error;
                ShowToast(_lastLoadError, new Color(255, 120, 120, 255));
                Sfx("Audio/sfx_button.wav", 0.4f);
                return;
            }
            _successorMode = false;
            SetupSession(loaded);
            _panel = ProjectZPanel.None;
            _cameraSnap = true;
            GoToScreen(ProjectZScreen.Game);
            Sfx("Audio/sfx_door.wav", 0.55f);
            ShowToast("Loaded " + slot + ".", new Color(126, 228, 156, 255));
            if (loaded.World.RunEnded) ShowBanner("THIS SURVIVOR IS DEAD", new Color(255, 120, 120, 255), 2.6f);
            else ShowBanner("DAY " + TimeSystem.Day(loaded.World), new Color(255, 196, 92, 255), 2.0f);
        }

        private bool SaveSlot(string slot, bool quick = false)
        {
            if (_game == null) return false;
            bool ok = _config.SaveGame(slot, _game, false, out string error);
            _lastSaveMessage = ok ? "Saved to " + slot + "." : (string.IsNullOrEmpty(error) ? "Save failed." : error);
            ShowToast(_lastSaveMessage, ok ? new Color(126, 228, 156, 255) : new Color(255, 120, 120, 255));
            Sfx(ok ? "Audio/sfx_craft.wav" : "Audio/sfx_button.wav", 0.45f);
            return ok;
        }

        private void TogglePanel(ProjectZPanel panel)
        {
            if (_game == null) return;
            if (_game.RunEnded) return;
            _panel = _panel == panel ? ProjectZPanel.None : panel;
            _editingField = 0;
            if (_panel == ProjectZPanel.Inventory) { _inventoryPage = 0; _containerPage = 0; _inventorySelected = 0; _containerSelected = 0; }
            if (_panel == ProjectZPanel.Health) { _healthPartIndex = Math.Min(_healthPartIndex, Math.Max(0, _game.World.Player.Body.Count - 1)); _healthInjuryIndex = 0; }
            if (_panel == ProjectZPanel.Crafting) { _craftPage = 0; _craftSelected = 0; }
            if (_panel == ProjectZPanel.Cook) { _cookPage = 0; _cookSelected = 0; }
            if (_panel == ProjectZPanel.Build) { _buildPage = 0; _buildSelected = 0; }
            if (_panel == ProjectZPanel.Radio) { _radioPage = 0; _radioSelected = 0; }
            if (_panel == ProjectZPanel.Survivors) { _survivorPage = 0; }
            if (_panel == ProjectZPanel.Vehicle) { _vehicleCargoSelected = 0; }
            _game.Paused = _panel == ProjectZPanel.Pause;
            Sfx("Audio/sfx_button.wav", 0.35f);
        }

        // ------------------------------------------------------------------
        //  Keyboard
        // ------------------------------------------------------------------

        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            if (key == ConsoleKey.F11)
            {
                if (Context?.GraphicManager != null) Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
                return;
            }
            _keysDown.Add(key);
            if (_editingField != 0)
            {
                HandleFieldKey(key);
                return;
            }
            if (_screen == ProjectZScreen.MainMenu)
            {
                if (key == ConsoleKey.Escape) Context?.Exit();
                return;
            }
            if (_screen == ProjectZScreen.NewGame)
            {
                if (key == ConsoleKey.Escape)
                {
                    if (_successorMode) { _successorMode = false; GoToScreen(ProjectZScreen.Game); }
                    else GoToScreen(ProjectZScreen.MainMenu);
                }
                else if (key == ConsoleKey.Enter) StartFromCreation();
                return;
            }
            if (_screen == ProjectZScreen.LoadGame || _screen == ProjectZScreen.Settings || _screen == ProjectZScreen.Help)
            {
                if (key == ConsoleKey.Escape) GoToScreen(ProjectZScreen.MainMenu);
                return;
            }
            if (_screen != ProjectZScreen.Game || _game == null) return;
            HandleGameKey(key);
        }

        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            _keysDown.Remove(key);
        }

        private void HandleFieldKey(ConsoleKey key)
        {
            if (key == ConsoleKey.Escape || key == ConsoleKey.Enter || key == ConsoleKey.Tab)
            {
                _editingField = 0; _replaceOnType = false; return;
            }
            if (key == ConsoleKey.Backspace)
            {
                if (_editingField == 1) { if (_nameText.Length > 0) _nameText = _nameText.Substring(0, _nameText.Length - 1); _replaceOnType = false; }
                else if (_editingField == 2) { if (_seedText.Length > 0) _seedText = _seedText.Substring(0, _seedText.Length - 1); _replaceOnType = false; }
                return;
            }
            char? ch = KeyChar(key);
            if (!ch.HasValue) return;
            if (_editingField == 1)
            {
                if (_replaceOnType) { _nameText = string.Empty; _replaceOnType = false; }
                if (_nameText.Length < 18)
                {
                    char c = ch.Value;
                    if (_nameText.Length == 0) c = char.ToUpperInvariant(c);
                    _nameText += c;
                }
            }
            else if (_editingField == 2)
            {
                if (ch.Value < '0' || ch.Value > '9') return;
                if (_replaceOnType) { _seedText = string.Empty; _replaceOnType = false; }
                if (_seedText.Length < 18) _seedText += ch.Value;
            }
        }

        private static char? KeyChar(ConsoleKey key)
        {
            if (key >= ConsoleKey.A && key <= ConsoleKey.Z) return (char)('a' + (key - ConsoleKey.A));
            if (key >= ConsoleKey.D0 && key <= ConsoleKey.D9) return (char)('0' + (key - ConsoleKey.D0));
            if (key == ConsoleKey.Spacebar) return ' ';
            return null;
        }

        private void HandleGameKey(ConsoleKey key)
        {
            if (_game == null) return;
            if (_game.RunEnded)
            {
                if (key == ConsoleKey.Enter || key == ConsoleKey.R) OpenSuccessorCreation();
                else if (key == ConsoleKey.Escape || key == ConsoleKey.M) ReturnToMainMenu();
                return;
            }
            if (key == ConsoleKey.F5)
            {
                SaveSlot("slot1", true);
                return;
            }
            if (key == ConsoleKey.Escape)
            {
                if (_panel != ProjectZPanel.None) TogglePanel(_panel);
                else TogglePanel(ProjectZPanel.Pause);
                return;
            }
            if (key == ConsoleKey.Tab) { TogglePanel(ProjectZPanel.Inventory); return; }
            if (key == ConsoleKey.H) { TogglePanel(ProjectZPanel.Health); return; }
            if (key == ConsoleKey.C) { TogglePanel(ProjectZPanel.Crafting); return; }
            if (key == ConsoleKey.K) { TogglePanel(ProjectZPanel.Cook); return; }
            if (key == ConsoleKey.B) { TogglePanel(ProjectZPanel.Build); return; }
            if (key == ConsoleKey.M) { TogglePanel(ProjectZPanel.Map); return; }
            if (key == ConsoleKey.O) { TogglePanel(ProjectZPanel.Radio); return; }
            if (key == ConsoleKey.P) { TogglePanel(ProjectZPanel.Survivors); return; }
            if (key == ConsoleKey.U) { TogglePanel(ProjectZPanel.Vehicle); return; }
            if (key == ConsoleKey.Backspace)
            {
                if (_game.World.ActiveAction.Kind != ActionKind.None) _game.CancelAction();
                return;
            }
            if (_panel != ProjectZPanel.None) return;
            switch (key)
            {
                case ConsoleKey.E: Interact(); break;
                case ConsoleKey.R: _game.ReloadWeapon(); break;
                case ConsoleKey.Q: AimPoint(out float qx, out float qy); _game.PushAt(qx, qy); break;
                case ConsoleKey.X: AimPoint(out float xx, out float xy); _game.ExecuteAt(xx, xy); break;
                case ConsoleKey.G: if (_game.World.Player.IsInVehicle) _game.ExitVehicle(); else _game.EnterNearestVehicle(); break;
                case ConsoleKey.V: _game.ToggleVehicleEngine(); break;
                case ConsoleKey.Z: SleepNow(); break;
            }
        }

        private void SleepNow()
        {
            if (_game == null || _game.World.Player.IsInVehicle) { ShowToast("Find a bed or a safe room before sleeping.", new Color(255, 120, 120, 255)); return; }
            bool started = _game.Sleep(6.0);
            if (started) Sfx("Audio/sfx_heal.wav", 0.4f);
            _cameraSnap = true;
        }

        private void ApplyHeavyBandageOrEat()
        {
            CharacterState p = _game.World.Player;
            if (p == null || p.IsDead) return;
            ItemStack med = p.Inventory.Items.FirstOrDefault(s => ItemDatabase.Get(s.ItemId)?.Medical == MedicalEffect.Heal || ItemDatabase.Get(s.ItemId)?.Medical == MedicalEffect.Bandage);
            if (med != null) { _game.UseMedicalNow(med.ItemId); return; }
            ItemStack food = p.Inventory.Items.FirstOrDefault(s => ItemDatabase.Get(s.ItemId)?.IsFood == true);
            if (food != null) { FoodSystem.Eat(_game.World, p, food); Sfx("Audio/sfx_eat.wav", 0.5f); return; }
            ShowToast("Nothing to eat or treat with.", new Color(255, 120, 120, 255));
        }

        private void ReturnToMainMenu()
        {
            if (_game != null && _game.World != null && !_game.RunEnded && !string.IsNullOrEmpty(_game.SaveDirectory) && _game.World.Rules.Mode != GameMode.Permadeath)
            {
                // The manual save policy and autosave handle persistence; returning to the menu keeps the current file untouched.
            }
            _game = null;
            _successorMode = false;
            _panel = ProjectZPanel.None;
            GoToScreen(ProjectZScreen.MainMenu);
        }

        private void Interact()
        {
            WorldState w = _game.World;
            CharacterState p = w.Player;
            if (p == null || p.IsDead) return;
            if (p.IsInVehicle)
            {
                if (_game.ExitVehicle()) Sfx("Audio/sfx_door.wav", 0.4f);
                return;
            }
            // 1. Nearby container: search first, then open the container panel.
            WorldContainer container = FindNearbyContainer(2.6f);
            if (container != null)
            {
                if (!container.Searched) { if (_game.BeginSearchContainer(container.Id)) Sfx("Audio/sfx_door.wav", 0.25f); }
                else { _panel = ProjectZPanel.Inventory; _inventoryPage = 0; _containerPage = 0; Sfx("Audio/sfx_button.wav", 0.35f); }
                return;
            }
            // 2. Ground item within reach.
            GroundItem ground = InventorySystem.FindNearestGroundItem(w, p, 1.7f);
            if (ground != null) { _game.PickUpNearestItem(); return; }
            // 3. Nearby survivor: talk.
            Survivor survivor = _game.FindNearbySurvivor(2.8f);
            if (survivor != null)
            {
                string line = _game.TalkToNearestSurvivor();
                if (!string.IsNullOrEmpty(line)) Sfx("Audio/sfx_radio.wav", 0.35f);
                return;
            }
            // 4. Nearby vehicle.
            Vehicle vehicle = VehicleSystem.FindNearestVehicle(w, p, 2.6f);
            if (vehicle != null) { if (_game.EnterNearestVehicle()) Sfx("Audio/sfx_door.wav", 0.45f); return; }
            // 5. Door or window near the player, preferring the aimed/mouse tile.
            if (InteractWithAimedDoorOrWindow()) return;
            ShowToast("Nothing to interact with here.", new Color(180, 190, 205, 255), 2.0f);
        }

        private bool InteractWithAimedDoorOrWindow()
        {
            WorldState w = _game.World;
            CharacterState p = w.Player;
            float ts = ProjectZConstants.TileSize;
            int bestX = -1, bestY = -1; float bestDot = -2f; float bestDist = float.MaxValue;
            int aimTx = -1, aimTy = -1;
            if (_mouseValid && _panel == ProjectZPanel.None)
            {
                aimTx = (int)Math.Floor((_mouseX + _cameraX) / ts);
                aimTy = (int)Math.Floor((_mouseY + _cameraY) / ts);
            }
            for (int y = p.TileY - 2; y <= p.TileY + 2; y++)
            {
                for (int x = p.TileX - 2; x <= p.TileX + 2; x++)
                {
                    Tile t = w.TileAt(x, y);
                    if (t == null || (t.Kind != TileKind.Door && t.Kind != TileKind.Window)) continue;
                    float dx = (x + 0.5f) * ts - p.X, dy = (y + 0.5f) * ts - p.Y;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dist > 2.25f * ts) continue;
                    float dot = 0f;
                    if (dist > 0.01f) dot = (dx * p.FacingX + dy * p.FacingY) / dist;
                    if (x == aimTx && y == aimTy) dot += 5f;
                    if (dot > bestDot || (Math.Abs(dot - bestDot) < 0.001f && dist < bestDist)) { bestDot = dot; bestDist = dist; bestX = x; bestY = y; }
                }
            }
            if (bestX < 0) return false;
            Tile target = w.TileAt(bestX, bestY);
            if (target.Kind == TileKind.Door) return _game.ToggleDoorAt(bestX, bestY);
            if (target.Kind == TileKind.Window)
            {
                if (target.Broken) { ShowToast("Climb through the broken window by walking into it.", new Color(180, 190, 205, 255), 2.2f); return true; }
                return _game.BreakWindowAt(bestX, bestY);
            }
            return false;
        }

        private WorldContainer FindNearbyContainer(float rangeTiles)
        {
            if (_game?.World?.Player == null) return null;
            WorldState w = _game.World; CharacterState p = w.Player;
            float ts = ProjectZConstants.TileSize, best = rangeTiles * ts;
            WorldContainer found = null;
            for (int i = 0; i < w.Containers.Count; i++)
            {
                WorldContainer c = w.Containers[i];
                float dx = (c.TileX + 0.5f) * ts - p.X, dy = (c.TileY + 0.5f) * ts - p.Y;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d <= best) { best = d; found = c; }
            }
            return found;
        }
    }
}
