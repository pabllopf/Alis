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
    /// <summary>
    /// The project screen enum
    /// </summary>
    public enum ProjectZScreen { /// <summary>
/// The main menu project screen
/// </summary>
MainMenu, /// <summary>
/// The new game project screen
/// </summary>
NewGame, /// <summary>
/// The load game project screen
/// </summary>
LoadGame, /// <summary>
/// The settings project screen
/// </summary>
Settings, /// <summary>
/// The help project screen
/// </summary>
Help, /// <summary>
/// The game project screen
/// </summary>
Game }
    /// <summary>
    /// The project panel enum
    /// </summary>
    public enum ProjectZPanel { /// <summary>
/// The none project panel
/// </summary>
None, /// <summary>
/// The inventory project panel
/// </summary>
Inventory, /// <summary>
/// The health project panel
/// </summary>
Health, /// <summary>
/// The crafting project panel
/// </summary>
Crafting, /// <summary>
/// The cook project panel
/// </summary>
Cook, /// <summary>
/// The build project panel
/// </summary>
Build, /// <summary>
/// The map project panel
/// </summary>
Map, /// <summary>
/// The radio project panel
/// </summary>
Radio, /// <summary>
/// The survivors project panel
/// </summary>
Survivors, /// <summary>
/// The vehicle project panel
/// </summary>
Vehicle, /// <summary>
/// The pause project panel
/// </summary>
Pause }

    /// <summary>
    /// The toast entry class
    /// </summary>
    internal sealed class ToastEntry
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Text = string.Empty;
        /// <summary>
        /// The color
        /// </summary>
        public Color Color;
        /// <summary>
        /// The life
        /// </summary>
        public float Life;
        /// <summary>
        /// The max life
        /// </summary>
        public float MaxLife;
    }

    /// <summary>
    /// The project director class
    /// </summary>
    /// <seealso cref="ImmediateModeGame"/>
    public sealed partial class ProjectZDirector : ImmediateModeGame
    {
        /// <summary>
        /// The design
        /// </summary>
        public const float DesignW = 1280f;
        /// <summary>
        /// The design
        /// </summary>
        public const float DesignH = 720f;

        /// <summary>
        /// The name presets
        /// </summary>
        private static readonly string[] NamePresets = { "Alex", "Mara", "Rook", "June", "Theo", "Nadia", "Cole", "Iris" };
        /// <summary>
        /// The loot values
        /// </summary>
        private static readonly float[] LootValues = { 0.5f, 0.75f, 1.0f, 1.25f, 1.5f, 1.75f, 2.0f };
        /// <summary>
        /// The zombie values
        /// </summary>
        private static readonly float[] ZombieValues = { 0.25f, 0.5f, 0.75f, 1.0f, 1.25f, 1.5f, 1.75f, 2.0f };
        /// <summary>
        /// The time speeds
        /// </summary>
        private static readonly float[] TimeSpeeds = { 0.5f, 1.0f, 2.0f, 4.0f, 8.0f };
        /// <summary>
        /// The sandbox
        /// </summary>
        private static readonly GameMode[] Modes = { GameMode.Survival, GameMode.Permadeath, GameMode.Sandbox };

        /// <summary>
        /// The project configuration
        /// </summary>
        private readonly ProjectZConfiguration _config = new ProjectZConfiguration();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The toast entry
        /// </summary>
        private readonly List<ToastEntry> _toasts = new List<ToastEntry>();
        /// <summary>
        /// The game event
        /// </summary>
        private readonly List<GameEvent> _eventBuffer = new List<GameEvent>();
        /// <summary>
        /// The console key
        /// </summary>
        private readonly HashSet<ConsoleKey> _keysDown = new HashSet<ConsoleKey>();

        /// <summary>
        /// The main menu
        /// </summary>
        private ProjectZScreen _screen = ProjectZScreen.MainMenu;
        /// <summary>
        /// The none
        /// </summary>
        private ProjectZPanel _panel = ProjectZPanel.None;
        /// <summary>
        /// The game
        /// </summary>
        private ProjectZGame _game;
        /// <summary>
        /// The successor mode
        /// </summary>
        private bool _successorMode;
        /// <summary>
        /// The block ui input
        /// </summary>
        private bool _blockUiInput;

        /// <summary>
        /// The time
        /// </summary>
        private float _time;
        /// <summary>
        /// The screen fade
        /// </summary>
        private float _screenFade;
        /// <summary>
        /// The banner timer
        /// </summary>
        private float _bannerTimer;
        /// <summary>
        /// The empty
        /// </summary>
        private string _bannerText = string.Empty;
        /// <summary>
        /// The banner color
        /// </summary>
        private Color _bannerColor;
        /// <summary>
        /// The camera
        /// </summary>
        private float _cameraX, _cameraY;
        /// <summary>
        /// The camera snap
        /// </summary>
        private bool _cameraSnap = true;
        /// <summary>
        /// The step sound timer
        /// </summary>
        private float _stepSoundTimer;
        /// <summary>
        /// The damage flash
        /// </summary>
        private float _damageFlash;

        /// <summary>
        /// The mouse
        /// </summary>
        private float _mouseX, _mouseY;
        /// <summary>
        /// The mouse valid
        /// </summary>
        private bool _mouseValid;
        /// <summary>
        /// The right pressed
        /// </summary>
        private bool _leftPressed, _leftDown, _rightPressed;

        /// <summary>
        /// The music
        /// </summary>
        private AudioSource _music;
        /// <summary>
        /// The music ready
        /// </summary>
        private bool _musicReady;
        /// <summary>
        /// The empty
        /// </summary>
        private string _musicTrack = string.Empty;
        /// <summary>
        /// The last music volume
        /// </summary>
        private float _lastMusicVolume = -1f;

        // Character creation state.
        /// <summary>
        /// The name text
        /// </summary>
        private string _nameText = "Alex";
        /// <summary>
        /// The name preset index
        /// </summary>
        private int _namePresetIndex;
        /// <summary>
        /// The profession index
        /// </summary>
        private int _professionIndex;
        /// <summary>
        /// The trait type
        /// </summary>
        private readonly HashSet<TraitType> _selectedTraits = new HashSet<TraitType>();
        /// <summary>
        /// The mode index
        /// </summary>
        private int _modeIndex;
        /// <summary>
        /// The use custom seed
        /// </summary>
        private bool _useCustomSeed;
        /// <summary>
        /// The seed text
        /// </summary>
        private string _seedText = "20260417";
        /// <summary>
        /// The loot index
        /// </summary>
        private int _lootIndex = 2;
        /// <summary>
        /// The zombie index
        /// </summary>
        private int _zombieIndex = 3;
        /// <summary>
        /// The time index
        /// </summary>
        private int _timeIndex = 1;
        /// <summary>
        /// The opt infection
        /// </summary>
        private bool _optInfection = true;
        /// <summary>
        /// The opt events
        /// </summary>
        private bool _optEvents = true;
        /// <summary>
        /// The opt hordes
        /// </summary>
        private bool _optHordes = true;
        /// <summary>
        /// The opt allow new character
        /// </summary>
        private bool _optAllowNewCharacter = true;
        /// <summary>
        /// The editing field
        /// </summary>
        private int _editingField; // 0 none, 1 name, 2 seed
        /// <summary>
        /// The replace on type
        /// </summary>
        private bool _replaceOnType;
        /// <summary>
        /// The empty
        /// </summary>
        private string _creationError = string.Empty;

        // Panel paging and selections.
        /// <summary>
        /// The inventory page
        /// </summary>
        private int _inventoryPage;
        /// <summary>
        /// The inventory selected
        /// </summary>
        private int _inventorySelected;
        /// <summary>
        /// The container page
        /// </summary>
        private int _containerPage;
        /// <summary>
        /// The container selected
        /// </summary>
        private int _containerSelected;
        /// <summary>
        /// The health part index
        /// </summary>
        private int _healthPartIndex;
        /// <summary>
        /// The health injury index
        /// </summary>
        private int _healthInjuryIndex;
        /// <summary>
        /// The craft page
        /// </summary>
        private int _craftPage;
        /// <summary>
        /// The craft selected
        /// </summary>
        private int _craftSelected;
        /// <summary>
        /// The cook page
        /// </summary>
        private int _cookPage;
        /// <summary>
        /// The cook selected
        /// </summary>
        private int _cookSelected;
        /// <summary>
        /// The build page
        /// </summary>
        private int _buildPage;
        /// <summary>
        /// The build selected
        /// </summary>
        private int _buildSelected;
        /// <summary>
        /// The radio page
        /// </summary>
        private int _radioPage;
        /// <summary>
        /// The radio selected
        /// </summary>
        private int _radioSelected;
        /// <summary>
        /// The survivor page
        /// </summary>
        private int _survivorPage;
        /// <summary>
        /// The selected survivor id
        /// </summary>
        private int _selectedSurvivorId = -1;
        /// <summary>
        /// The selected vehicle id
        /// </summary>
        private int _selectedVehicleId = -1;
        /// <summary>
        /// The vehicle cargo selected
        /// </summary>
        private int _vehicleCargoSelected;
        /// <summary>
        /// The map page
        /// </summary>
        private int _mapPage;
        /// <summary>
        /// The empty
        /// </summary>
        private string _lastLoadError = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private string _lastSaveMessage = string.Empty;

        /// <summary>
        /// Gets the value of the configuration
        /// </summary>
        public ProjectZConfiguration Configuration => _config;
        /// <summary>
        /// Gets the value of the game
        /// </summary>
        public ProjectZGame Game => _game;
        /// <summary>
        /// Gets the value of the screen
        /// </summary>
        public ProjectZScreen Screen => _screen;
        /// <summary>
        /// Gets the value of the panel
        /// </summary>
        public ProjectZPanel Panel => _panel;
        /// <summary>
        /// Gets the value of the design width
        /// </summary>
        protected override float DesignWidth => DesignW;
        /// <summary>
        /// Gets the value of the design height
        /// </summary>
        protected override float DesignHeight => DesignH;

        /// <summary>
        /// Ons the game start
        /// </summary>
        protected override void OnGameStart()
        {
            _config.Settings.Sanitize();
            UpdateMusicTrack();
        }

        /// <summary>
        /// Ons the game exit
        /// </summary>
        protected override void OnGameExit()
        {
            try { _config.SaveSettings(); } catch (Exception) { }
            try { if (_musicReady) _music.Stop(); } catch (Exception) { }
        }

        // ------------------------------------------------------------------
        //  Audio and images
        // ------------------------------------------------------------------

        /// <summary>
        /// Gets the image using the specified file name
        /// </summary>
        /// <param name="fileName">The file name</param>
        /// <returns>The loaded</returns>
        private Image GetImage(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return null;
            if (_images.TryGetValue(fileName, out Image cached)) return cached;
            Image loaded = TryLoadImage(fileName);
            _images[fileName] = loaded;
            return loaded;
        }

        /// <summary>
        /// Sfxes the file
        /// </summary>
        /// <param name="file">The file</param>
        /// <param name="scale">The scale</param>
        private void Sfx(string file, float scale = 1f)
        {
            if (string.IsNullOrEmpty(file)) return;
            if (!_config.Settings.SfxEnabled || _config.Settings.SfxVolume <= 0) return;
            try { PlaySound(file, Math.Max(3f, _config.Settings.SfxVolume * scale)); } catch (Exception) { }
        }

        /// <summary>
        /// Updates the music track
        /// </summary>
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

        /// <summary>
        /// Shows the toast using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="color">The color</param>
        /// <param name="life">The life</param>
        private void ShowToast(string text, Color color, float life = 4.0f)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            _toasts.Add(new ToastEntry { Text = text, Color = color, Life = life, MaxLife = life });
            while (_toasts.Count > 7) _toasts.RemoveAt(0);
        }

        /// <summary>
        /// Shows the banner using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="color">The color</param>
        /// <param name="seconds">The seconds</param>
        private void ShowBanner(string text, Color color, float seconds = 2.6f)
        {
            _bannerText = text ?? string.Empty;
            _bannerColor = color;
            _bannerTimer = seconds;
        }

        /// <summary>
        /// Reads the pointer
        /// </summary>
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

        /// <summary>
        /// Updates the game using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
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

        /// <summary>
        /// Updates the camera using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="blend">The blend</param>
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

        /// <summary>
        /// Aims the point using the specified ax
        /// </summary>
        /// <param name="ax">The ax</param>
        /// <param name="ay">The ay</param>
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

        /// <summary>
        /// Processes the events using the specified w
        /// </summary>
        /// <param name="w">The </param>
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

        /// <summary>
        /// Events the color using the specified e
        /// </summary>
        /// <param name="e">The </param>
        /// <returns>The color</returns>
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

        /// <summary>
        /// Goes the to screen using the specified screen
        /// </summary>
        /// <param name="screen">The screen</param>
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

        /// <summary>
        /// Opens the successor creation
        /// </summary>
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

        /// <summary>
        /// Opens the new game
        /// </summary>
        private void OpenNewGame()
        {
            _successorMode = false;
            _creationError = string.Empty;
            _editingField = 0;
            _selectedTraits.Clear();
            _nameText = NamePresets[Math.Abs(_namePresetIndex) % NamePresets.Length];
            GoToScreen(ProjectZScreen.NewGame);
        }

        /// <summary>
        /// Builds the options
        /// </summary>
        /// <returns>The </returns>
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

        /// <summary>
        /// Parses the seed
        /// </summary>
        /// <returns>The ulong</returns>
        private ulong ParseSeed()
        {
            if (ulong.TryParse(_seedText, out ulong value) && value != 0UL) return value;
            return 20260417UL;
        }

        /// <summary>
        /// Starts the from creation
        /// </summary>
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

        /// <summary>
        /// Setup the session using the specified game
        /// </summary>
        /// <param name="game">The game</param>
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

        /// <summary>
        /// Loads the slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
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

        /// <summary>
        /// Saves the slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <param name="quick">The quick</param>
        /// <returns>The ok</returns>
        private bool SaveSlot(string slot, bool quick = false)
        {
            if (_game == null) return false;
            bool ok = _config.SaveGame(slot, _game, false, out string error);
            _lastSaveMessage = ok ? "Saved to " + slot + "." : (string.IsNullOrEmpty(error) ? "Save failed." : error);
            ShowToast(_lastSaveMessage, ok ? new Color(126, 228, 156, 255) : new Color(255, 120, 120, 255));
            Sfx(ok ? "Audio/sfx_craft.wav" : "Audio/sfx_button.wav", 0.45f);
            return ok;
        }

        /// <summary>
        /// Toggles the panel using the specified panel
        /// </summary>
        /// <param name="panel">The panel</param>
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

        /// <summary>
        /// Ons the game key pressed using the specified key
        /// </summary>
        /// <param name="key">The key</param>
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

        /// <summary>
        /// Ons the game key released using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            _keysDown.Remove(key);
        }

        /// <summary>
        /// Handles the field key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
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

        /// <summary>
        /// Keys the char using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <returns>The char</returns>
        private static char? KeyChar(ConsoleKey key)
        {
            if (key >= ConsoleKey.A && key <= ConsoleKey.Z) return (char)('a' + (key - ConsoleKey.A));
            if (key >= ConsoleKey.D0 && key <= ConsoleKey.D9) return (char)('0' + (key - ConsoleKey.D0));
            if (key == ConsoleKey.Spacebar) return ' ';
            return null;
        }

        /// <summary>
        /// Handles the game key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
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

        /// <summary>
        /// Sleeps the now
        /// </summary>
        private void SleepNow()
        {
            if (_game == null || _game.World.Player.IsInVehicle) { ShowToast("Find a bed or a safe room before sleeping.", new Color(255, 120, 120, 255)); return; }
            bool started = _game.Sleep(6.0);
            if (started) Sfx("Audio/sfx_heal.wav", 0.4f);
            _cameraSnap = true;
        }

        /// <summary>
        /// Applies the heavy bandage or eat
        /// </summary>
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

        /// <summary>
        /// Returns the to main menu
        /// </summary>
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

        /// <summary>
        /// Interacts this instance
        /// </summary>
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

        /// <summary>
        /// Interacts the with aimed door or window
        /// </summary>
        /// <returns>The bool</returns>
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

        /// <summary>
        /// Finds the nearby container using the specified range tiles
        /// </summary>
        /// <param name="rangeTiles">The range tiles</param>
        /// <returns>The found</returns>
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
