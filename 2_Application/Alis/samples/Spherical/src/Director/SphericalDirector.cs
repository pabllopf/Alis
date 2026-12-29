// --------------------------------------------------------------------------
//  File:SphericalDirector.cs
//  Alis: SPHERICAL - ImmediateModeGame director: lifecycle, input, audio, screens, campaign flow, editor/sandbox and effects
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Spherical
{
    internal sealed class SphericalParticle
    {
        public float X, Y, VX, VY;
        public float Life, MaxLife, Size;
        public Color Color;
        public float Gravity;
        public string Image = "Props/dot.bmp";
        public float Rotation;
        public float Spin;
        public float Grow;
        public bool Additive;
    }

    internal sealed class ToastEntry
    {
        public string Text = string.Empty;
        public Color Color;
        public float Life;
        public float MaxLife;
    }

    public sealed partial class SphericalDirector : ImmediateModeGame
    {
        public const float DesignW = 1280f;
        public const float DesignH = 720f;
        public const float EditorCanvasX = 262f;
        public const float EditorCanvasY = 92f;
        public const float EditorCanvasW = 762f;
        public const float EditorCanvasH = 604f;

        private readonly SphericalConfiguration _config;
        private readonly SphericalGame _game = new SphericalGame();
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private readonly List<SphericalParticle> _particles = new List<SphericalParticle>();
        private readonly List<SphericalEvent> _eventBuffer = new List<SphericalEvent>();
        private readonly List<ToastEntry> _toasts = new List<ToastEntry>();
        private readonly HashSet<ConsoleKey> _keysDown = new HashSet<ConsoleKey>();
        private readonly Random _rng = new Random(20260417);

        private SphericalScreen _screen = SphericalScreen.MainMenu;
        private SphericalScreen _settingsReturn = SphericalScreen.MainMenu;
        private SphericalScreen _controlsReturn = SphericalScreen.MainMenu;
        private WorldTheme _selectedWorld = WorldTheme.GreenValley;
        private GameMode _selectedGameMode = GameMode.Campaign;
        private int _selectedLevelIndex = 1;
        private int _challengeIndex;
        private LevelEditor _editor = new LevelEditor();
        private LevelEditor _sandboxEditor = new LevelEditor();
        private LevelRuntime _editorPreview;
        private bool _editorPreviewDirty = true;
        private string _editorMessage = string.Empty;
        private int _toolPage;
        private int _customLevelIndex = -1;
        private float _editorDragLastX, _editorDragLastY;
        private bool _editorDragging;
        private bool _sandboxDirty;
        private bool _sandboxPlayMode;
        private bool _playtestFromEditor;
        private bool _completionHandled;
        private SphericalLevelDef _currentLevel;
        private GameMode _currentMode = GameMode.Campaign;
        private ChallengeDef _currentChallenge;
        private SphericalInput _lastInput;
        private float _gameTimeReal;

        private float _time;
        private float _screenFade = 1f;
        private float _cameraX, _cameraY;
        private float _cameraZoom = 1f;
        private bool _cameraSnap = true;
        private float _frameTimeSmoothed = 1f / 60f;
        private float _ambientTimer;
        private float _rollTimer;
        private float _dustTimer;
        private float _comboFlash;
        private string _bannerText = string.Empty;
        private Color _bannerColor = new Color(255, 210, 110, 255);
        private float _bannerTimer;

        private float _mouseX, _mouseY, _prevMouseX, _prevMouseY;
        private bool _mouseValid;
        private bool _leftPressed, _leftDown, _rightPressed, _rightDown;
        private bool _jumpLatch, _interactLatch, _restartLatch;

        private AudioSource _music;
        private bool _musicReady;
        private string _musicTrack = string.Empty;
        private float _lastMusicVolume = -1f;

        public SphericalConfiguration Configuration => _config;
        public SphericalGame Game => _game;
        public SphericalScreen Screen => _screen;
        public LevelEditor Editor => _screen == SphericalScreen.Sandbox ? _sandboxEditor : _editor;
        public bool SandboxPlayMode => _sandboxPlayMode;
        protected override float DesignWidth => DesignW;
        protected override float DesignHeight => DesignH;

        public SphericalDirector() : this(null) { }

        public SphericalDirector(SphericalConfiguration config)
        {
            _config = config ?? new SphericalConfiguration();
            _config.Progress.EnsureDefaults();
            _game.Config = _config;
            _sandboxEditor.Load(LevelCatalog.CreateSandbox());
            _selectedLevelIndex = DetermineStartLevel();
        }

        private int DetermineStartLevel()
        {
            for (int i = 1; i <= SphericalConstants.TotalCampaignLevels; i++)
            {
                SphericalLevelDef def = LevelCatalog.Get(i);
                if (def == null) continue;
                LevelProgress lp = _config.Progress.Get(def.Id);
                if (lp.Unlocked && lp.Completions <= 0) return i;
            }
            int last = 1;
            for (int i = 1; i <= SphericalConstants.TotalCampaignLevels; i++)
            {
                SphericalLevelDef def = LevelCatalog.Get(i);
                if (def != null && _config.Progress.Get(def.Id).Completions > 0) last = i;
            }
            return last;
        }

        protected override void OnGameStart()
        {
            _config.Settings.Sanitize();
            _game.Config = _config;
            SphericalSaveSystem.SaveSettings(_config.Directory, _config.Settings, out _);
            UpdateMusicTrack();
        }

        protected override void OnGameExit()
        {
            try { _config.SaveSettings(); } catch (Exception) { }
            try { if (_musicReady) _music.Stop(); } catch (Exception) { }
        }

        // ------------------------------------------------------------------
        //  Assets, audio, toast and particles
        // ------------------------------------------------------------------

        private Image GetImage(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            if (_images.TryGetValue(name, out Image img)) return img;
            Image loaded = TryLoadImage(name);
            _images[name] = loaded;
            return loaded;
        }

        private void Sfx(string file, float scale = 1f)
        {
            if (string.IsNullOrEmpty(file)) return;
            if (!_config.Settings.SfxEnabled || _config.Settings.SfxVolume <= 0) return;
            try { PlaySound(file, Math.Max(2f, Math.Min(100f, _config.Settings.SfxVolume * scale))); } catch (Exception) { }
        }

        private void UpdateMusicTrack()
        {
            string wanted = "Audio/music_menu.wav";
            if (_screen == SphericalScreen.Game) wanted = LevelCatalog.WorldMusic(_game.LevelDef?.Theme ?? WorldTheme.GreenValley);
            else if (_screen == SphericalScreen.Sandbox) wanted = "Audio/music_valley.wav";
            else if (_screen == SphericalScreen.Editor) wanted = "Audio/music_menu.wav";
            float target = _config.Settings.MusicEnabled && _config.Settings.MusicVolume > 0 ? Math.Min(100f, _config.Settings.MusicVolume) * 0.34f : 0f;
            try
            {
                if (wanted != _musicTrack)
                {
                    if (_musicReady) { _music.Stop(); _musicReady = false; }
                    _musicTrack = wanted; _lastMusicVolume = -1f;
                    if (target > 0.1f)
                    {
                        _music = CreateAudioSource(wanted, true, target); _music.Play(); _musicReady = true; _lastMusicVolume = target;
                    }
                }
                else if (_musicReady && Math.Abs(target - _lastMusicVolume) > 0.3f)
                {
                    if (target <= 0.1f) { _music.Stop(); _musicReady = false; _lastMusicVolume = target; }
                    else { _music.Volume = target; _lastMusicVolume = target; }
                }
                else if (!_musicReady && target > 0.1f)
                {
                    _music = CreateAudioSource(wanted, true, target); _music.Play(); _musicReady = true; _lastMusicVolume = target;
                }
            }
            catch (Exception) { }
        }

        private void ShowToast(string text, Color color, float life = 3.2f)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            if (_toasts.Count > 0 && _toasts[_toasts.Count - 1].Text == text && _toasts[_toasts.Count - 1].Life > life * 0.5f) return;
            _toasts.Add(new ToastEntry { Text = text, Color = color, Life = life, MaxLife = life });
            while (_toasts.Count > 6) _toasts.RemoveAt(0);
        }

        private void ShowBanner(string text, Color color, float seconds = 2.2f)
        {
            _bannerText = text ?? string.Empty; _bannerColor = color; _bannerTimer = seconds;
        }

        private void SpawnParticle(float x, float y, float vx, float vy, float life, float size, Color color, string image = "Props/dot.bmp", float gravity = 0f, bool additive = true)
        {
            if (!_config.Settings.ShowParticles || _particles.Count >= 420) return;
            _particles.Add(new SphericalParticle { X = x, Y = y, VX = vx, VY = vy, Life = life, MaxLife = life, Size = size, Color = color, Image = image, Gravity = gravity, Additive = additive });
        }

        private void SpawnRing(float x, float y, Color color, int count = 12, float speed = 120f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * (float)(Math.PI * 2.0) + (float)_rng.NextDouble() * 0.2f;
                float s = speed * (0.55f + (float)_rng.NextDouble() * 0.65f);
                SpawnParticle(x, y, (float)Math.Cos(a) * s, (float)Math.Sin(a) * s, 0.35f + (float)_rng.NextDouble() * 0.25f, 5f + (float)_rng.NextDouble() * 4f, color, "Props/spark.bmp", 120f);
            }
        }

        private void SpawnDust(float x, float y, MaterialType mat, float strength)
        {
            Color c;
            switch (mat)
            {
                case MaterialType.Ice: c = new Color(206, 244, 255, 200); break;
                case MaterialType.Metal: c = new Color(200, 214, 230, 190); break;
                case MaterialType.Wood: c = new Color(214, 174, 112, 190); break;
                case MaterialType.Sand: c = new Color(226, 202, 142, 200); break;
                case MaterialType.Gel: c = new Color(150, 255, 220, 200); break;
                case MaterialType.Rubber: c = new Color(255, 152, 180, 180); break;
                default: c = new Color(188, 192, 198, 180); break;
            }
            int n = Math.Min(4, 1 + (int)(strength * 2f));
            for (int i = 0; i < n; i++) SpawnParticle(x + (float)(_rng.NextDouble() - 0.5) * 18f, y + 10f, (float)(_rng.NextDouble() - 0.5) * 70f, -20f - (float)_rng.NextDouble() * 55f, 0.3f + (float)_rng.NextDouble() * 0.35f, 4f + (float)_rng.NextDouble() * 4f, c, "Props/dot.bmp", 90f);
        }

        private void ClearEffects()
        {
            _particles.Clear();
            _editorDragging = false;
            _cameraSnap = true;
            _rollTimer = 0f;
            _dustTimer = 0f;
            _comboFlash = 0f;
        }

        private void ReadPointer()
        {
            _prevMouseX = _mouseX; _prevMouseY = _mouseY;
            PointerState pointer = Context?.Pointer;
            _leftPressed = false; _leftDown = false; _rightPressed = false; _rightDown = false;
            if (pointer != null && pointer.HasData)
            {
                Vector2F logical = Viewport.ToLogical(pointer.X, pointer.Y);
                _mouseX = logical.X; _mouseY = logical.Y; _mouseValid = true;
                _leftPressed = pointer.WasPressed(PointerButton.Left);
                _leftDown = pointer.IsDown(PointerButton.Left);
                _rightPressed = pointer.WasPressed(PointerButton.Right);
                _rightDown = pointer.IsDown(PointerButton.Right);
            }
            else _mouseValid = false;
        }

        // ------------------------------------------------------------------
        //  Frame update
        // ------------------------------------------------------------------

        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            _frameTimeSmoothed = _frameTimeSmoothed * 0.92f + deltaTime * 0.08f;
            ReadPointer();
            if (_screenFade > 0f) _screenFade = Math.Max(0f, _screenFade - deltaTime * 2.8f);
            if (_bannerTimer > 0f) _bannerTimer = Math.Max(0f, _bannerTimer - deltaTime);
            if (_comboFlash > 0f) _comboFlash = Math.Max(0f, _comboFlash - deltaTime * 2.5f);
            for (int i = _toasts.Count - 1; i >= 0; i--) { _toasts[i].Life -= deltaTime; if (_toasts[i].Life <= 0f) _toasts.RemoveAt(i); }
            UpdateParticles(deltaTime);

            if (_screen == SphericalScreen.Game && _game.Runtime != null)
            {
                UpdateGameplay(deltaTime, true);
            }
            else if (_screen == SphericalScreen.Sandbox)
            {
                UpdateSandbox(deltaTime);
            }
            else if (_screen == SphericalScreen.Editor)
            {
                UpdateEditor(deltaTime);
            }
            UpdateMusicTrack();
        }

        private SphericalInput BuildInput()
        {
            float x = 0f;
            if (_keysDown.Contains(ConsoleKey.A) || _keysDown.Contains(ConsoleKey.LeftArrow)) x -= 1f;
            if (_keysDown.Contains(ConsoleKey.D) || _keysDown.Contains(ConsoleKey.RightArrow)) x += 1f;
            bool jumpHeld = _keysDown.Contains(ConsoleKey.Spacebar) || _keysDown.Contains(ConsoleKey.W) || _keysDown.Contains(ConsoleKey.UpArrow);
            bool interactHeld = _keysDown.Contains(ConsoleKey.E);
            SphericalInput input = new SphericalInput
            {
                MoveX = x, JumpHeld = jumpHeld, JumpPressed = _jumpLatch, InteractHeld = interactHeld, InteractPressed = _interactLatch, RestartPressed = _restartLatch
            };
            _jumpLatch = false; _interactLatch = false; _restartLatch = false;
            _lastInput = input;
            return input;
        }

        private void UpdateGameplay(float dt, bool allowInput)
        {
            if (_game.State == PlayState.Playing)
            {
                if (allowInput)
                {
                    SphericalInput input = BuildInput();
                    if (_keysDown.Contains(ConsoleKey.Q)) { _game.Runtime.CycleSphere(); _keysDown.Remove(ConsoleKey.Q); Sfx("Audio/switch.wav", 0.45f); SpawnRing(_game.Runtime.Player.Body.X, _game.Runtime.Player.Body.Y, new Color(180, 226, 255, 230), 10, 100f); }
                    _game.Update(dt, input);
                }
                else _game.Update(dt, new SphericalInput());
                ProcessEvents();
                _gameTimeReal += dt;
                UpdateCamera(dt);
                UpdateAmbientAndRoll(dt);
                if (_game.State == PlayState.Completed && !_completionHandled) HandleCompleted();
                else if (_game.State == PlayState.Failed && !_completionHandled) HandleFailed();
            }
            else if (_game.State == PlayState.Completed || _game.State == PlayState.Failed)
            {
                UpdateCamera(dt);
            }
        }

        private void UpdateSandbox(float dt)
        {
            if (_sandboxEditor == null) return;
            if (!_sandboxPlayMode)
            {
                if (_rightDown && _mouseValid && InEditorCanvas()) { float dx = _mouseX - _prevMouseX, dy = _mouseY - _prevMouseY; _sandboxEditor.PanX -= dx / Math.Max(0.2f, _sandboxEditor.Zoom); _sandboxEditor.PanY -= dy / Math.Max(0.2f, _sandboxEditor.Zoom); }
                PanEditorWithKeys(_sandboxEditor, dt);
                if (_leftDown && _sandboxEditor.Tool == EditorTool.Select)
                {
                    if (!_editorDragging) { if (_mouseValid && InEditorCanvas()) BeginEditorDrag(_sandboxEditor); }
                    else ContinueEditorDrag(_sandboxEditor, true);
                }
                else if (_editorDragging) EndEditorDrag(_sandboxEditor, true);
                if (_leftPressed && _mouseValid && InEditorCanvas())
                {
                    float wx = CanvasToWorldX(_mouseX, _sandboxEditor), wy = CanvasToWorldY(_mouseY, _sandboxEditor);
                    bool placed = _sandboxEditor.Click(wx, wy);
                    _leftPressed = false;
                    if (placed)
                    {
                        Sfx("Audio/ui_button.wav", 0.35f);
                        _sandboxDirty = true; _editorMessage = _sandboxEditor.Status;
                        if (_sandboxEditor.Tool == EditorTool.Select) _sandboxPlayMode = false;
                    }
                }
                if (_sandboxDirty)
                {
                    _sandboxDirty = false;
                    ReloadSandbox();
                }
                // Keep the physics world alive in build mode as well.
                _game.Update(dt, new SphericalInput());
                ProcessEvents();
            }
            else
            {
                if (_game.Runtime != null)
                {
                    SphericalInput input = BuildInput();
                    if (_keysDown.Contains(ConsoleKey.Q)) { _game.Runtime.CycleSphere(); _keysDown.Remove(ConsoleKey.Q); Sfx("Audio/switch.wav", 0.45f); }
                    _game.Update(dt, input);
                    ProcessEvents();
                    UpdateSandboxCamera();
                    UpdateAmbientAndRoll(dt);
                }
            }
            if (_sandboxEditor.Tool == EditorTool.Select && !_editorDragging) { }
        }

        private void UpdateEditor(float dt)
        {
            if (_editorPreviewDirty)
            {
                _editorPreviewDirty = false;
                try { _editorPreview = LevelLoader.Load(_editor.Level); _editorMessage = "Preview updated."; }
                catch (Exception ex) { _editorPreview = null; _editorMessage = "Preview error: " + ex.Message; }
            }
            if (_rightDown && _mouseValid && InEditorCanvas()) { float dx = _mouseX - _prevMouseX, dy = _mouseY - _prevMouseY; _editor.PanX -= dx / Math.Max(0.2f, _editor.Zoom); _editor.PanY -= dy / Math.Max(0.2f, _editor.Zoom); }
            PanEditorWithKeys(_editor, dt);
            if (_leftDown && _editor.Tool == EditorTool.Select)
            {
                if (!_editorDragging) { if (_mouseValid && InEditorCanvas()) BeginEditorDrag(_editor); }
                else ContinueEditorDrag(_editor, false);
            }
            else if (_editorDragging) EndEditorDrag(_editor, false);
            if (_leftPressed && _mouseValid && InEditorCanvas())
            {
                float wx = CanvasToWorldX(_mouseX, _editor), wy = CanvasToWorldY(_mouseY, _editor);
                bool changed = _editor.Click(wx, wy);
                _leftPressed = false;
                if (changed) { _editorPreviewDirty = true; _editorMessage = _editor.Status; Sfx("Audio/ui_button.wav", 0.3f); }
            }
        }

        private void PanEditorWithKeys(LevelEditor ed, float dt)
        {
            float speed = 420f * dt / Math.Max(0.2f, ed.Zoom);
            if (_keysDown.Contains(ConsoleKey.A) || _keysDown.Contains(ConsoleKey.LeftArrow)) ed.PanX -= speed;
            if (_keysDown.Contains(ConsoleKey.D) || _keysDown.Contains(ConsoleKey.RightArrow)) ed.PanX += speed;
            if (_keysDown.Contains(ConsoleKey.W) || _keysDown.Contains(ConsoleKey.UpArrow)) ed.PanY -= speed;
            if (_keysDown.Contains(ConsoleKey.S) || _keysDown.Contains(ConsoleKey.DownArrow)) ed.PanY += speed;
            ed.PanX = Math.Max(-200f, Math.Min(ed.Level.Width + 200f, ed.PanX));
            ed.PanY = Math.Max(-200f, Math.Min(ed.Level.Height + 200f, ed.PanY));
        }

        private bool InEditorCanvas()
        {
            return _mouseX >= EditorCanvasX && _mouseX <= EditorCanvasX + EditorCanvasW && _mouseY >= EditorCanvasY && _mouseY <= EditorCanvasY + EditorCanvasH;
        }

        private float CanvasToWorldX(float sx, LevelEditor ed) => ed.PanX + (sx - EditorCanvasX) / Math.Max(0.15f, ed.Zoom);
        private float CanvasToWorldY(float sy, LevelEditor ed) => ed.PanY + (sy - EditorCanvasY) / Math.Max(0.15f, ed.Zoom);
        private float WorldToCanvasX(float wx, LevelEditor ed) => EditorCanvasX + (wx - ed.PanX) * ed.Zoom;
        private float WorldToCanvasY(float wy, LevelEditor ed) => EditorCanvasY + (wy - ed.PanY) * ed.Zoom;

        private void BeginEditorDrag(LevelEditor ed)
        {
            float wx = CanvasToWorldX(_mouseX, ed), wy = CanvasToWorldY(_mouseY, ed);
            if (ed.SelectAt(wx, wy)) { _editorDragging = true; _editorDragLastX = wx; _editorDragLastY = wy; }
        }

        private void ContinueEditorDrag(LevelEditor ed, bool sandbox)
        {
            if (!_editorDragging) return;
            float wx = CanvasToWorldX(_mouseX, ed), wy = CanvasToWorldY(_mouseY, ed);
            float dx = wx - _editorDragLastX, dy = wy - _editorDragLastY;
            if (Math.Abs(dx) > 0.3f || Math.Abs(dy) > 0.3f)
            {
                if (ed.GridSnap) { dx = ed.Snap(dx); dy = ed.Snap(dy); }
                if (Math.Abs(dx) > 0.01f || Math.Abs(dy) > 0.01f) { ed.MoveSelected(dx, dy); _editorDragLastX += dx; _editorDragLastY += dy; if (sandbox) _sandboxDirty = true; else _editorPreviewDirty = true; }
            }
        }

        private void EndEditorDrag(LevelEditor ed, bool sandbox)
        {
            if (!_editorDragging) return;
            _editorDragging = false;
            if (sandbox) _sandboxDirty = true; else _editorPreviewDirty = true;
        }

        private void UpdateCamera(float dt)
        {
            if (_game?.Runtime?.Player?.Body == null) return;
            SphericalLevelDef level = _game.LevelDef;
            PhysicsBody p = _game.Runtime.Player.Body;
            float viewW = DesignW, viewH = DesignH;
            float fitZoom = Math.Min(1f, Math.Min(viewW / Math.Max(320f, level.Width), viewH / Math.Max(240f, level.Height)));
            if (level.Width < DesignW && level.Height < DesignH) fitZoom = Math.Min(viewW / level.Width, viewH / level.Height);
            float speed = (float)Math.Sqrt(p.VX * p.VX + p.VY * p.VY);
            float speedZoom = Math.Min(0.10f, speed / 3800f);
            float targetZoom = Math.Max(0.35f, fitZoom - speedZoom);
            float smooth = Math.Max(1f, _config.Settings.Controls.CameraSmoothing);
            if (_cameraSnap) { _cameraZoom = targetZoom; }
            else _cameraZoom += (targetZoom - _cameraZoom) * Math.Min(1f, dt * smooth * 0.5f);
            float worldW = viewW / _cameraZoom, worldH = viewH / _cameraZoom;
            float targetX = p.X - worldW * 0.5f;
            float targetY = p.Y - worldH * 0.52f;
            if (level.Width <= worldW) targetX = (level.Width - worldW) * 0.5f;
            else targetX = Math.Max(0f, Math.Min(level.Width - worldW, targetX));
            if (level.Height <= worldH) targetY = (level.Height - worldH) * 0.5f;
            else targetY = Math.Max(0f, Math.Min(level.Height - worldH, targetY));
            if (_cameraSnap) { _cameraX = targetX; _cameraY = targetY; _cameraSnap = false; }
            else
            {
                float blend = Math.Min(1f, dt * smooth);
                _cameraX += (targetX - _cameraX) * blend; _cameraY += (targetY - _cameraY) * blend;
            }
        }

        private void UpdateSandboxCamera()
        {
            if (_game?.Runtime?.Player?.Body == null || _sandboxEditor == null) return;
            float zoom = _sandboxEditor.Zoom;
            float cx = _game.Runtime.Player.Body.X - EditorCanvasW * 0.5f / zoom;
            float cy = _game.Runtime.Player.Body.Y - EditorCanvasH * 0.5f / zoom;
            cx = Math.Max(0f, Math.Min(_sandboxEditor.Level.Width - EditorCanvasW / zoom, cx));
            cy = Math.Max(0f, Math.Min(_sandboxEditor.Level.Height - EditorCanvasH / zoom, cy));
            _sandboxEditor.PanX += (cx - _sandboxEditor.PanX) * 0.12f;
            _sandboxEditor.PanY += (cy - _sandboxEditor.PanY) * 0.12f;
        }

        private void UpdateParticles(float dt)
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                SphericalParticle p = _particles[i];
                p.Life -= dt;
                if (p.Life <= 0f) { _particles.RemoveAt(i); continue; }
                p.X += p.VX * dt; p.Y += p.VY * dt; p.VY += p.Gravity * dt; p.Rotation += p.Spin * dt;
                p.Size += p.Grow * dt;
            }
        }

        private void UpdateAmbientAndRoll(float dt)
        {
            LevelRuntime rt = _game.Runtime;
            if (rt?.Player?.Body == null) return;
            PhysicsBody body = rt.Player.Body;
            SphericalLevelDef def = _game.LevelDef;
            if (_config.Settings.ShowParticles)
            {
                _ambientTimer -= dt;
                if (_ambientTimer <= 0f && _particles.Count < 260)
                {
                    _ambientTimer = 0.12f + (float)_rng.NextDouble() * 0.16f;
                    float x = _cameraX + (float)_rng.NextDouble() * (DesignW / _cameraZoom);
                    float y = _cameraY + (float)_rng.NextDouble() * (DesignH / _cameraZoom);
                    switch (def.Theme)
                    {
                        case WorldTheme.GreenValley:
                            SpawnParticle(x, y, -25f - (float)_rng.NextDouble() * 35f, 18f + (float)_rng.NextDouble() * 28f, 4.0f, 4f + (float)_rng.NextDouble() * 3f, new Color(176, 218, 112, 165), "Props/dot.bmp", 0f, false); break;
                        case WorldTheme.IndustrialComplex:
                            SpawnParticle(x, y + 80f, 10f, -26f - (float)_rng.NextDouble() * 22f, 2.8f, 7f + (float)_rng.NextDouble() * 5f, new Color(178, 188, 198, 52), "Props/dot.bmp", 0f, false); break;
                        case WorldTheme.FrozenDomain:
                            SpawnParticle(x, y, -18f + (float)_rng.NextDouble() * 36f, 38f + (float)_rng.NextDouble() * 38f, 3.8f, 3f + (float)_rng.NextDouble() * 3f, new Color(220, 244, 255, 180), "Props/dot.bmp", 0f, false); break;
                        case WorldTheme.MagneticLab:
                            SpawnParticle(x, y, (float)(_rng.NextDouble() - 0.5) * 40f, -15f - (float)_rng.NextDouble() * 30f, 2.8f, 3f + (float)_rng.NextDouble() * 2f, new Color(188, 132, 255, 170), "Props/spark.bmp", 0f, true); break;
                        default:
                            SpawnParticle(x, y, (float)(_rng.NextDouble() - 0.5) * 22f, -12f + (float)_rng.NextDouble() * 24f, 3.2f, 3f + (float)_rng.NextDouble() * 2f, new Color(126, 232, 238, 165), "Props/spark.bmp", 0f, true); break;
                    }
                }
            }
            // Rolling material sound and surface particles.
            float speed = (float)Math.Sqrt(body.VX * body.VX + body.VY * body.VY);
            if (_game.State == PlayState.Playing && body.Grounded && speed > 42f)
            {
                _rollTimer -= dt;
                if (_rollTimer <= 0f)
                {
                    _rollTimer = Math.Max(0.18f, 0.42f - speed / 1100f);
                    MaterialDef mat = MaterialCatalog.Get(body.GroundMaterial);
                    Sfx(mat.RollSound, 0.20f + Math.Min(0.32f, speed / 900f));
                }
                _dustTimer -= dt;
                if (_dustTimer <= 0f)
                {
                    _dustTimer = body.GroundMaterial == MaterialType.Ice ? 0.10f : 0.18f;
                    SpawnDust(body.X - Math.Sign(body.VX) * 8f, body.Y + body.Radius * 0.65f, body.GroundMaterial, Math.Min(1f, speed / 500f));
                }
            }
            // Active field particles: fans, magnets, fires, electric arcs, water ripples.
            for (int i = 0; i < rt.Mechanisms.Count; i++)
            {
                RuntimeMechanism m = rt.Mechanisms[i];
                if (m.Def.Kind == MechanismKind.Fan && m.On && _particles.Count < 380)
                {
                    if (_rng.NextDouble() < 0.35)
                    {
                        float px = m.Def.X - m.Def.Width * 0.5f + (float)_rng.NextDouble() * m.Def.Width;
                        float py = m.Def.Y - m.Def.Height * 0.5f + (float)_rng.NextDouble() * m.Def.Height;
                        SpawnParticle(px, py, m.Def.MoveX * 190f, m.Def.MoveY * 190f, 0.7f, 3f, new Color(206, 232, 246, 120), "Props/dot.bmp", 0f, false);
                    }
                }
                else if (m.Def.Kind == MechanismKind.Magnet && m.On && _particles.Count < 360 && _rng.NextDouble() < 0.3)
                {
                    float a = (float)(_rng.NextDouble() * Math.PI * 2.0); float r = 12f + (float)_rng.NextDouble() * m.Def.Range;
                    float px = m.Def.X + (float)Math.Cos(a) * r, py = m.Def.Y + (float)Math.Sin(a) * r;
                    float dir = m.Def.Strength >= 0f ? -1f : 1f;
                    SpawnParticle(px, py, (float)Math.Cos(a) * 120f * dir, (float)Math.Sin(a) * 120f * dir, 0.55f, 3f, new Color(196, 144, 255, 150), "Props/spark.bmp", 0f, true);
                }
            }
            for (int i = 0; i < rt.Hazards.Count; i++)
            {
                RuntimeHazard hz = rt.Hazards[i];
                if (!hz.Active) continue;
                if (hz.Def.Kind == HazardKind.Fire && _particles.Count < 340 && _rng.NextDouble() < 0.35)
                    SpawnParticle(hz.Def.X + (float)(_rng.NextDouble() - 0.5) * hz.Def.Width, hz.Def.Y + 4f, (float)(_rng.NextDouble() - 0.5) * 18f, -70f - (float)_rng.NextDouble() * 50f, 0.5f, 4f + (float)_rng.NextDouble() * 3f, new Color(255, 156, 52, 210), "Props/spark.bmp", -30f);
                else if (hz.Def.Kind == HazardKind.DeepWater && _particles.Count < 340 && _rng.NextDouble() < 0.18)
                    SpawnParticle(hz.Def.X + (float)(_rng.NextDouble() - 0.5) * hz.Def.Width, hz.Def.Y - 4f, 0f, -16f, 0.8f, 4f, new Color(136, 204, 240, 130), "Props/dot.bmp", 0f, false);
            }
        }

        private void ProcessEvents()
        {
            if (_game?.Runtime == null) return;
            _eventBuffer.Clear();
            _game.DrainEvents(_eventBuffer);
            for (int i = 0; i < _eventBuffer.Count; i++)
            {
                SphericalEvent e = _eventBuffer[i];
                Color c = EventColor(e);
                string text = e.Type == SphericalEventType.Mechanism || e.Type == SphericalEventType.Door || e.Type == SphericalEventType.Platform ? string.Empty : e.Text;
                if (e.Type == SphericalEventType.Land) text = string.Empty;
                if (!string.IsNullOrEmpty(text)) ShowToast(text, c, 2.6f);
                switch (e.Type)
                {
                    case SphericalEventType.Jump:
                        Sfx("Audio/jump.wav", 0.42f); SpawnRing(e.X, e.Y + 14f, new Color(220, 238, 255, 160), 7, 60f); break;
                    case SphericalEventType.Land:
                        Sfx("Audio/land.wav", 0.35f); SpawnRing(e.X, e.Y + 14f, new Color(214, 220, 228, 170), 8, 70f); break;
                    case SphericalEventType.Bounce:
                        Sfx("Audio/bounce.wav", 0.42f); SpawnRing(e.X, e.Y, new Color(255, 176, 214, 220), 12, 140f); _comboFlash = 0.4f; break;
                    case SphericalEventType.Hit:
                        Sfx("Audio/hit.wav", 0.32f); SpawnRing(e.X, e.Y, new Color(255, 236, 194, 200), 8, 120f); break;
                    case SphericalEventType.Switch:
                        Sfx("Audio/switch.wav", 0.5f); SpawnRing(e.X, e.Y, new Color(255, 220, 120, 230), 12, 110f); break;
                    case SphericalEventType.Door:
                        Sfx("Audio/door.wav", 0.45f); ShowBanner(e.Value > 0.5f ? "GATE OPEN" : "GATE CLOSED", e.Value > 0.5f ? new Color(126, 228, 156, 255) : new Color(255, 160, 120, 255), 1.1f); break;
                    case SphericalEventType.Platform:
                        Sfx("Audio/platform.wav", 0.3f); break;
                    case SphericalEventType.Pickup:
                        if (e.Value == 100f) { Sfx("Audio/pickup.wav", 0.5f); SpawnRing(e.X, e.Y, new Color(120, 240, 180, 230), 12, 100f); }
                        else if (e.Value == 200f) { Sfx("Audio/victory.wav", 0.35f); SpawnRing(e.X, e.Y, new Color(255, 214, 102, 240), 22, 130f); ShowBanner("SECRET FOUND", new Color(255, 214, 102, 255), 1.8f); }
                        else
                        {
                            Sfx("Audio/pickup.wav", 0.46f);
                            Color pc = e.Text == "GoldenSphere" ? new Color(255, 206, 92, 240) : e.Text == "HiddenKey" ? new Color(255, 224, 132, 240) : new Color(126, 246, 232, 240);
                            SpawnRing(e.X, e.Y, pc, 12, 110f);
                        }
                        break;
                    case SphericalEventType.Break:
                        Sfx("Audio/break.wav", 0.55f); SpawnRing(e.X, e.Y, new Color(196, 230, 250, 230), 18, 170f); _comboFlash = 0.5f; break;
                    case SphericalEventType.Spring:
                        Sfx("Audio/spring.wav", 0.55f); SpawnRing(e.X, e.Y, new Color(255, 190, 130, 210), 10, 120f); break;
                    case SphericalEventType.Mechanism:
                        Sfx("Audio/mechanism.wav", 0.36f); ShowToast(e.Text, new Color(196, 176, 255, 255), 2.0f); break;
                    case SphericalEventType.Hazard:
                        Sfx("Audio/hazard.wav", 0.6f); SpawnRing(e.X, e.Y, new Color(255, 90, 90, 240), 20, 190f); ShowBanner("DANGER", new Color(255, 92, 92, 255), 1.0f); break;
                    case SphericalEventType.Defeat:
                        Sfx("Audio/defeat.wav", 0.6f); ShowBanner("RESPAWN", new Color(255, 132, 120, 255), 1.2f); break;
                }
            }
        }

        private static Color EventColor(SphericalEvent e)
        {
            switch (e.Type)
            {
                case SphericalEventType.Pickup: return new Color(160, 240, 230, 255);
                case SphericalEventType.Switch: return new Color(255, 224, 132, 255);
                case SphericalEventType.Break: return new Color(196, 230, 250, 255);
                case SphericalEventType.Spring: return new Color(255, 190, 130, 255);
                case SphericalEventType.Door: return new Color(160, 214, 255, 255);
                case SphericalEventType.Hazard:
                case SphericalEventType.Defeat: return new Color(255, 120, 120, 255);
                default: return new Color(226, 232, 242, 255);
            }
        }

        private void HandleCompleted()
        {
            _completionHandled = true;
            SphericalRunResult result = _game.LastResult;
            if (result == null) return;
            Sfx("Audio/victory.wav", 0.8f);
            _comboFlash = 1f;
            ShowBanner("LEVEL COMPLETE", new Color(255, 214, 102, 255), 2.6f);
            SpawnConfetti();
            if (_config.Progress.Achievements.Contains("editor") == false && _playtestFromEditor) ProgressionSystem.Unlock(_config.Progress, "editor");
            _config.SaveProgress();
        }

        private void HandleFailed()
        {
            _completionHandled = true;
            Sfx("Audio/defeat.wav", 0.75f);
            _comboFlash = 1f;
            SpawnRing(_game.Runtime.Player.Body.X, _game.Runtime.Player.Body.Y, new Color(255, 92, 92, 220), 18, 180f);
        }

        private void SpawnConfetti()
        {
            if (!_config.Settings.ShowParticles) return;
            for (int i = 0; i < 46; i++)
            {
                float x = _game.LevelDef.GoalX + (float)(_rng.NextDouble() - 0.5) * 80f;
                float y = _game.LevelDef.GoalY + (float)(_rng.NextDouble() - 0.5) * 40f;
                Color c = i % 3 == 0 ? new Color(255, 210, 102, 240) : i % 3 == 1 ? new Color(126, 232, 238, 240) : new Color(255, 156, 198, 240);
                SpawnParticle(x, y, (float)(_rng.NextDouble() - 0.5) * 260f, -140f - (float)_rng.NextDouble() * 220f, 1.3f + (float)_rng.NextDouble() * 0.8f, 5f + (float)_rng.NextDouble() * 5f, c, "Props/spark.bmp", 360f);
            }
        }

        private void UpdateMusicAfterScreenChange() => UpdateMusicTrack();

        // ------------------------------------------------------------------
        //  Screen and session flow
        // ------------------------------------------------------------------

        private void GoToScreen(SphericalScreen screen)
        {
            _screen = screen;
            _screenFade = 1f;
            _keysDown.Clear();
            _editorDragging = false;
            if (screen == SphericalScreen.Editor)
            {
                if (_editorPreviewDirty == false) _editorPreviewDirty = true;
                _playtestFromEditor = false;
            }
            UpdateMusicTrack();
        }

        private void OpenWorlds() { GoToScreen(SphericalScreen.Worlds); }
        private void OpenSettings(SphericalScreen returnScreen) { _settingsReturn = returnScreen; GoToScreen(SphericalScreen.Settings); }
        private void OpenControls(SphericalScreen returnScreen) { _controlsReturn = returnScreen; GoToScreen(SphericalScreen.Controls); }

        private void OpenLevelSelect(WorldTheme world)
        {
            _selectedWorld = world;
            _selectedLevelIndex = 1 + (int)world * 10;
            for (int i = 0; i < 10; i++)
            {
                int idx = 1 + (int)world * 10 + i;
                if (_config.Progress.IsLevelUnlocked(LevelCatalog.Get(idx).Id)) _selectedLevelIndex = idx;
            }
            _selectedGameMode = GameMode.Campaign;
            GoToScreen(SphericalScreen.LevelSelect);
        }

        private void ContinueLast()
        {
            int idx = DetermineStartLevel();
            SphericalLevelDef def = LevelCatalog.Get(idx);
            if (def == null) { OpenWorlds(); return; }
            StartLevel(def, GameMode.Campaign, null);
        }

        private void StartLevel(SphericalLevelDef def, GameMode mode, ChallengeDef challenge)
        {
            if (def == null) return;
            _currentLevel = def; _currentMode = mode; _currentChallenge = challenge;
            _completionHandled = false;
            _playtestFromEditor = false;
            _gameTimeReal = 0f;
            _game.StartLevel(def, mode, challenge);
            _cameraSnap = true;
            _screen = SphericalScreen.Game;
            _screenFade = 1f;
            _keysDown.Clear();
            ClearEffects();
            _jumpLatch = false; _interactLatch = false; _restartLatch = false;
            Sfx("Audio/ui_button.wav", 0.45f);
            UpdateMusicTrack();
        }

        private void StartSelectedLevel(GameMode mode)
        {
            SphericalLevelDef def = LevelCatalog.Get(_selectedLevelIndex);
            if (def == null) return;
            if (!_config.Progress.IsLevelUnlocked(def.Id)) { ShowToast("Complete earlier levels to unlock this stage.", new Color(255, 170, 110, 255)); Sfx("Audio/defeat.wav", 0.25f); return; }
            StartLevel(def, mode, null);
        }

        private void StartSelectedChallenge()
        {
            if (_challengeIndex < 0 || _challengeIndex >= ChallengeCatalog.All.Length) return;
            ChallengeDef ch = ChallengeCatalog.All[_challengeIndex];
            SphericalLevelDef def = LevelCatalog.Get(ch.LevelIndex);
            if (def == null) return;
            if (!_config.Progress.IsLevelUnlocked(def.Id)) { ShowToast("Unlock the challenge level in campaign first.", new Color(255, 170, 110, 255)); return; }
            StartLevel(def, GameMode.Challenge, ch);
        }

        private void OpenSandbox()
        {
            _sandboxEditor.Load(LevelCatalog.CreateSandbox());
            _sandboxEditor.PanX = 0f; _sandboxEditor.PanY = 0f;
            _sandboxEditor.Zoom = Math.Min(EditorCanvasW / _sandboxEditor.Level.Width, EditorCanvasH / _sandboxEditor.Level.Height);
            _sandboxEditor.Tool = EditorTool.Select;
            _sandboxPlayMode = false;
            _sandboxDirty = false;
            _game.Config = _config;
            _game.StartLevel(_sandboxEditor.Level, GameMode.Sandbox);
            ApplySandboxSphere();
            _cameraSnap = true;
            _screen = SphericalScreen.Sandbox;
            _screenFade = 1f; _keysDown.Clear(); ClearEffects();
            UpdateMusicTrack();
        }

        private void ReloadSandbox()
        {
            _completionHandled = false;
            _game.StartLevel(_sandboxEditor.Level, GameMode.Sandbox);
            ApplySandboxSphere();
            _cameraSnap = true; ClearEffects();
        }

        private void ApplySandboxSphere()
        {
            if (_game.Runtime == null || _sandboxEditor == null) return;
            SphereType wanted = _sandboxEditor.Sphere;
            _game.Runtime.Player.SetType(wanted);
            if (_game.Runtime.AllowedSpheresOverride == null)
            {
                for (int i = 0; i < _game.Runtime.AllowedSpheres.Count; i++) if (_game.Runtime.AllowedSpheres[i] == wanted) { _game.Runtime.CurrentSphereIndex = i; break; }
            }
        }

        private void OpenEditor()
        {
            _editor.PanX = 0f; _editor.PanY = 0f;
            _editor.Zoom = Math.Min(EditorCanvasW / _editor.Level.Width, EditorCanvasH / _editor.Level.Height);
            _editorPreviewDirty = true;
            _playtestFromEditor = false;
            _customLevelIndex = _config.Progress.CustomLevels.Count > 0 ? 0 : -1;
            GoToScreen(SphericalScreen.Editor);
        }

        private void PlaytestEditor()
        {
            if (!_editor.Validate(out string err)) { _editorMessage = "Fix validation errors: " + err; ShowToast(_editorMessage, new Color(255, 130, 120, 255)); Sfx("Audio/defeat.wav", 0.25f); return; }
            _currentLevel = LevelSerializer.Clone(_editor.Level);
            _currentMode = GameMode.Campaign; _currentChallenge = null;
            _completionHandled = false; _gameTimeReal = 0f;
            _game.StartLevel(_editor.Level, GameMode.Campaign, null);
            _playtestFromEditor = true; _cameraSnap = true; _screen = SphericalScreen.Game; _screenFade = 1f; _keysDown.Clear(); ClearEffects();
            UpdateMusicTrack();
        }

        private void PauseGame()
        {
            if (_game.State == PlayState.Playing) _game.Pause();
        }

        private void ResumeGame()
        {
            if (_game.State == PlayState.Paused) _game.Resume();
            _keysDown.Clear();
        }

        private void RetryCurrent()
        {
            _completionHandled = false;
            if (_screen == SphericalScreen.Sandbox) { ReloadSandbox(); return; }
            if (_currentChallenge != null)
            {
                StartLevel(LevelCatalog.Get(_currentChallenge.LevelIndex), GameMode.Challenge, _currentChallenge);
                return;
            }
            if (_playtestFromEditor)
            {
                _game.StartLevel(_editor.Level, _currentMode, null);
                _completionHandled = false; _cameraSnap = true; ClearEffects(); _game.Resume();
                return;
            }
            if (_currentLevel != null)
            {
                _game.StartLevel(_currentLevel, _currentMode, null);
                _completionHandled = false; _cameraSnap = true; ClearEffects(); _keysDown.Clear();
            }
        }

        private void RestartDuringPlay()
        {
            _game.RestartLevel();
            _completionHandled = false;
            _cameraSnap = true;
            ClearEffects();
            if (_game.State == PlayState.Failed) HandleFailed();
        }

        private void ContinueAfterComplete()
        {
            if (_playtestFromEditor)
            {
                _playtestFromEditor = false;
                _editorPreviewDirty = true;
                GoToScreen(SphericalScreen.Editor);
                return;
            }
            if (_currentChallenge != null) { GoToScreen(SphericalScreen.Challenges); return; }
            if (_currentMode == GameMode.Sandbox) { OpenSandbox(); return; }
            if (_currentLevel != null && _currentLevel.CampaignIndex >= 1 && _currentLevel.CampaignIndex < SphericalConstants.TotalCampaignLevels)
            {
                int nextIdx = _currentLevel.CampaignIndex + 1;
                StartLevel(LevelCatalog.Get(nextIdx), _currentMode, null);
                return;
            }
            OpenLevelSelect(_currentLevel?.Theme ?? WorldTheme.GreenValley);
        }

        private void ExitGameToLevelSelect()
        {
            if (_playtestFromEditor) { _playtestFromEditor = false; _editorPreviewDirty = true; GoToScreen(SphericalScreen.Editor); return; }
            if (_currentChallenge != null) { GoToScreen(SphericalScreen.Challenges); return; }
            OpenLevelSelect(_currentLevel?.Theme ?? _selectedWorld);
        }

        private void ExitGameToMainMenu()
        {
            _keysDown.Clear();
            _completionHandled = false;
            GoToScreen(SphericalScreen.MainMenu);
        }

        private void OpenCustomLevel(LevelEditor ed, int dir)
        {
            List<SphericalLevelDef> customs = _config.Progress.CustomLevels;
            if (customs.Count == 0) { ed.NewLevel(); _customLevelIndex = -1; if (ed == _editor) _editorPreviewDirty = true; return; }
            if (_customLevelIndex < 0) _customLevelIndex = 0;
            else _customLevelIndex = (_customLevelIndex + dir + customs.Count) % customs.Count;
            ed.Load(customs[_customLevelIndex]);
            ed.Zoom = Math.Min(EditorCanvasW / Math.Max(320f, ed.Level.Width), EditorCanvasH / Math.Max(240f, ed.Level.Height));
            ed.PanX = 0f; ed.PanY = 0f;
            if (ed == _editor) _editorPreviewDirty = true;
        }

        private void HandleEditorKey(LevelEditor ed, ConsoleKey key, bool sandbox)
        {
            if (key == ConsoleKey.Delete || key == ConsoleKey.Backspace) { ed.DeleteSelected(); }
            else if (key == ConsoleKey.R) { ed.RotateSelected(15f); }
            else if (key == ConsoleKey.F) { ed.DuplicateSelected(); }
            else if (key == ConsoleKey.G) { ed.GridSnap = !ed.GridSnap; }
            else if (key == ConsoleKey.OemPlus || key == ConsoleKey.Add) { ed.Zoom = Math.Min(2.2f, ed.Zoom * 1.12f); }
            else if (key == ConsoleKey.OemMinus || key == ConsoleKey.Subtract) { ed.Zoom = Math.Max(0.25f, ed.Zoom / 1.12f); }
            else return;
            if (sandbox) _sandboxDirty = true; else _editorPreviewDirty = true;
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
            if (_screen == SphericalScreen.MainMenu)
            {
                if (key == ConsoleKey.Escape) Context?.Exit();
                return;
            }
            if (_screen == SphericalScreen.Settings)
            {
                if (key == ConsoleKey.Escape) { _config.SaveSettings(); GoToScreen(_settingsReturn); }
                return;
            }
            if (_screen == SphericalScreen.Controls)
            {
                if (key == ConsoleKey.Escape) GoToScreen(_controlsReturn);
                return;
            }
            if (_screen == SphericalScreen.Worlds || _screen == SphericalScreen.LevelSelect || _screen == SphericalScreen.Challenges || _screen == SphericalScreen.Credits)
            {
                if (key == ConsoleKey.Escape)
                {
                    if (_screen == SphericalScreen.LevelSelect) GoToScreen(SphericalScreen.Worlds);
                    else GoToScreen(SphericalScreen.MainMenu);
                }
                return;
            }
            if (_screen == SphericalScreen.Editor || _screen == SphericalScreen.Sandbox)
            {
                bool sandbox = _screen == SphericalScreen.Sandbox;
                LevelEditor ed = sandbox ? _sandboxEditor : _editor;
                if (key == ConsoleKey.Escape)
                {
                    if (sandbox) { _game.Resume(); GoToScreen(SphericalScreen.MainMenu); }
                    else GoToScreen(SphericalScreen.MainMenu);
                    return;
                }
                if (sandbox && _sandboxPlayMode)
                {
                    if (key == ConsoleKey.Spacebar || key == ConsoleKey.W || key == ConsoleKey.UpArrow) _jumpLatch = true;
                    if (key == ConsoleKey.E) _interactLatch = true;
                    if (key == ConsoleKey.R) _restartLatch = true;
                    return;
                }
                HandleEditorKey(ed, key, sandbox);
                return;
            }
            if (_screen != SphericalScreen.Game || _game == null) return;
            if (_game.State == PlayState.Completed)
            {
                if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) ContinueAfterComplete();
                else if (key == ConsoleKey.R) RetryCurrent();
                else if (key == ConsoleKey.Escape) GoToScreen(_currentChallenge != null ? SphericalScreen.Challenges : SphericalScreen.LevelSelect);
                return;
            }
            if (_game.State == PlayState.Failed)
            {
                if (key == ConsoleKey.Enter || key == ConsoleKey.R) RetryCurrent();
                else if (key == ConsoleKey.Escape) { _game.Resume(); ExitGameToLevelSelect(); }
                return;
            }
            if (_game.State == PlayState.Paused)
            {
                if (key == ConsoleKey.Escape) ResumeGame();
                else if (key == ConsoleKey.R) { ResumeGame(); RetryCurrent(); }
                return;
            }
            if (key == ConsoleKey.Escape) { PauseGame(); return; }
            if (key == ConsoleKey.Spacebar || key == ConsoleKey.W || key == ConsoleKey.UpArrow) _jumpLatch = true;
            else if (key == ConsoleKey.E) _interactLatch = true;
            else if (key == ConsoleKey.R) _restartLatch = true;
        }

        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            _keysDown.Remove(key);
        }
    }
}
