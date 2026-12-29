// --------------------------------------------------------------------------
//  File:CircuitDirector.cs
//  Alis: CIRCUIT MASTER - ALIS ImmediateModeGame director, input, audio and helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.CircuitMaster
{
    public sealed partial class CircuitDirector : ImmediateModeGame
    {
        public const float TopBarH = 64f;
        public const float LeftW = 232f;
        public const float RightW = 280f;
        public const float BottomH = 132f;
        public const float CanvasLeft = LeftW;
        public const float CanvasTop = TopBarH;
        public const float CanvasRight = 1000f;
        public const float CanvasBottom = 588f;

        private readonly CircuitMasterGame _game = new CircuitMasterGame();
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private readonly List<KeyValuePair<string, float>> _momentaryReleases = new List<KeyValuePair<string, float>>();
        private AudioSource _ambience;
        private bool _ambienceStarted;
        private float _time;
        private float _volume = 55f;
        private bool _soundEnabled = true;
        private float _lastAmbienceVolume = -1f;

        private float _mouseX, _mouseY;
        private bool _mouseValid;
        private bool _leftPressed, _leftReleased, _leftDown;
        private bool _rightPressed, _rightDown, _middleDown;
        private float _wheel;

        private float _camX, _camY;
        private float _zoom = 1f;
        private bool _needsFit = true;

        private string _textFocus = string.Empty;
        private string _textBuffer = string.Empty;

        private bool _placing;
        private ComponentKind _placementKind;
        private string _placementKey = string.Empty;
        private string _placementSubcircuitId = string.Empty;
        private bool _libraryDragCandidate;
        private string _libraryDragKey = string.Empty;

        private bool _dragCandidate;
        private string _dragComponentId = string.Empty;
        private bool _draggingComponents;
        private float _dragStartMouseX, _dragStartMouseY;
        private float _dragLastWorldX, _dragLastWorldY;

        private string _wireStartTerminal = string.Empty;
        private bool _wirePressActive;
        private bool _wireDragMoved;
        private float _wirePressMouseX, _wirePressMouseY;
        private readonly List<WirePoint> _wireWaypoints = new List<WirePoint>();

        private bool _marqueeActive;
        private float _marqueeStartX, _marqueeStartY;

        private bool _panningCanvas;
        private float _panLastMouseX, _panLastMouseY;

        private string _lastClickedComponent = string.Empty;
        private float _lastClickTime = -10f;
        private string _hoverTerminalId = string.Empty;
        private string _hoverComponentId = string.Empty;
        private string _hoverWireId = string.Empty;

        private int _menuIndex;
        private int _challengeLevel = 1;
        private int _selectedChallengeIndex;
        private int _selectedTutorialIndex;
        private int _selectedLibraryIndex;
        private int _selectedSlotIndex = 1;
        private GameScreen _saveReturnScreen = GameScreen.MainMenu;
        private GameScreen _optionsReturnScreen = GameScreen.MainMenu;
        private GameScreen _creditsReturnScreen = GameScreen.MainMenu;

        private int _categoryIndex;
        private int _libraryScroll;
        private int _bottomTab;
        private float _scopeTimeScale = 1f;
        private float _scopeVerticalScale = 1f;
        private bool _showTechnical = true;
        private bool _blockUiInput;

        private static readonly UiWidgetTheme Theme = CreateTheme();
        private static readonly string[] WireColors = { "#ffb347", "#56b8e4", "#70e89c", "#ff6a8b", "#c59bff", "#f4e06d", "#dfe7f2" };
        private static readonly string[] MenuItems =
        {
            "Continue", "New Project", "Laboratory", "Challenges", "Tutorials", "Circuit Library", "Options", "Credits", "Quit"
        };

        public CircuitMasterGame Game => _game;
        protected override float DesignWidth => CircuitMasterGame.DesignWidth;
        protected override float DesignHeight => CircuitMasterGame.DesignHeight;

        static CircuitDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        private static UiWidgetTheme CreateTheme()
        {
            return new UiWidgetTheme
            {
                Shape = UiWidgetShape.CutCorner,
                PanelFill = new Color(10, 16, 26, 252),
                PanelRaised = new Color(18, 28, 44, 252),
                Border = new Color(56, 88, 122, 255),
                BorderBright = new Color(78, 214, 255, 255),
                Accent = new Color(78, 214, 255, 255),
                AccentSoft = new Color(244, 190, 92, 255),
                ButtonFill = new Color(18, 30, 46, 250),
                ButtonHover = new Color(30, 50, 74, 252),
                ButtonSelected = new Color(28, 78, 102, 252),
                ButtonDisabled = new Color(14, 20, 28, 230),
                Text = new Color(232, 242, 252, 255),
                MutedText = new Color(152, 176, 202, 255),
                SelectedText = new Color(244, 252, 255, 255),
                Track = new Color(6, 10, 18, 255),
                Positive = new Color(112, 236, 162, 255),
                Negative = new Color(255, 106, 116, 255)
            };
        }

        protected override void OnGameStart()
        {
            _volume = Math.Max(0f, Math.Min(100f, _game.Settings.MasterVolume));
            _soundEnabled = _game.Settings.SoundEnabled;
            _selectedSlotIndex = Math.Max(1, Math.Min(3, _game.LastSavedSlot > 0 ? _game.LastSavedSlot : 1));
            try
            {
                _ambience = CreateAudioSource("ambience_lab.wav", true, _volume * 0.25f);
                _ambience.Play();
                _ambienceStarted = true;
                _lastAmbienceVolume = _volume * 0.25f;
            }
            catch (Exception) { }
        }

        protected override void OnGameExit()
        {
            try { if (_ambienceStarted) _ambience.Stop(); }
            catch (Exception) { }
        }

        private Image GetImage(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return null;
            if (_images.TryGetValue(fileName, out Image cached)) return cached;
            Image loaded = TryLoadImage(fileName);
            _images[fileName] = loaded;
            return loaded;
        }

        private Image ComponentIcon(string catalogKey) => GetImage(catalogKey + ".bmp");
        private Image IconForKind(ComponentKind kind)
        {
            ComponentCatalogEntry entry = ComponentCatalog.Get(kind);
            return entry != null ? ComponentIcon(entry.Key) : null;
        }

        private void Sfx(string file, float volume = 40f)
        {
            if (!_soundEnabled || string.IsNullOrEmpty(file)) return;
            try { PlaySound(file, Math.Max(5f, _volume * volume / 55f)); }
            catch (Exception) { }
        }

        private void ApplyAmbienceVolume()
        {
            try
            {
                if (_ambienceStarted)
                {
                    float target = _soundEnabled ? _volume * 0.25f : 0f;
                    if (Math.Abs(target - _lastAmbienceVolume) > 0.5f)
                    {
                        _ambience.Volume = target;
                        _lastAmbienceVolume = target;
                    }
                }
            }
            catch (Exception) { }
        }

        private void Flash(string message)
        {
            if (!string.IsNullOrEmpty(message)) _game.ShowStatus(message);
        }

        private void ApplyResult(ConnectionResult result, bool errorSfx = true)
        {
            if (result.Success) Sfx("sfx_connect.wav");
            else
            {
                if (errorSfx) Sfx("sfx_error.wav");
                Flash(result.Message);
            }
        }

        private void BeginTextEdit(string target, string initial)
        {
            _textFocus = target;
            _textBuffer = initial ?? string.Empty;
        }

        private void CommitTextEdit(bool cancel = false)
        {
            string target = _textFocus;
            string value = _textBuffer;
            _textFocus = string.Empty;
            if (cancel || string.IsNullOrEmpty(target)) return;
            if (target == "search") { _libraryScroll = 0; return; }
            if (target == "label")
            {
                string id = FirstSelectedComponent();
                if (!string.IsNullOrEmpty(id)) _game.SetComponentLabel(id, value);
            }
            else if (target == "project")
            {
                _game.RenameProject(value);
            }
            else if (target == "subcircuit")
            {
                _game.CreateSubcircuitFromSelection(value);
            }
            else if (target == "subcircuit_search")
            {
                _libraryScroll = 0;
            }
        }

        private string FirstSelectedComponent()
        {
            foreach (string id in _game.SelectedComponents) return id;
            return string.Empty;
        }

        private static char? KeyToChar(ConsoleKey key, bool shift)
        {
            if (key >= ConsoleKey.A && key <= ConsoleKey.Z)
            {
                string s = key.ToString();
                if (s.Length == 1)
                {
                    char c = s[0];
                    return shift ? c : char.ToLowerInvariant(c);
                }
            }
            if (key >= ConsoleKey.D0 && key <= ConsoleKey.D9)
            {
                string s = key.ToString();
                if (s.Length == 2) return s[1];
            }
            if (key >= ConsoleKey.NumPad0 && key <= ConsoleKey.NumPad9)
            {
                string s = key.ToString();
                if (s.Length > 0) return s[s.Length - 1];
            }
            switch (key)
            {
                case ConsoleKey.Spacebar: return ' ';
                case ConsoleKey.OemMinus: return '-';
                case ConsoleKey.OemPeriod: return '.';
                case ConsoleKey.OemComma: return ',';
                default: return null;
            }
        }

        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            PointerState pointer = Context?.Pointer;
            _leftPressed = _leftReleased = _rightPressed = false;
            _wheel = 0f;
            _leftDown = _rightDown = _middleDown = false;
            if (pointer != null && pointer.HasData)
            {
                Vector2F logical = Viewport.ToLogical(pointer.X, pointer.Y);
                _mouseX = logical.X;
                _mouseY = logical.Y;
                _mouseValid = true;
                _leftPressed = pointer.WasPressed(PointerButton.Left);
                _leftReleased = pointer.WasReleased(PointerButton.Left);
                _leftDown = pointer.IsDown(PointerButton.Left);
                _rightPressed = pointer.WasPressed(PointerButton.Right);
                _rightDown = pointer.IsDown(PointerButton.Right);
                _middleDown = pointer.IsDown(PointerButton.Middle);
                _wheel = pointer.Wheel;
            }
            else
            {
                _mouseValid = false;
            }

            if (_textFocus == "search" || _textFocus == "subcircuit_search") _game.SearchText = _textBuffer;

            for (int i = _momentaryReleases.Count - 1; i >= 0; i--)
            {
                if (_time >= _momentaryReleases[i].Value)
                {
                    string id = _momentaryReleases[i].Key;
                    _momentaryReleases.RemoveAt(i);
                    if (_game.Project.FindComponent(id) != null) _game.SetInput(id, false);
                }
            }

            _game.Update(deltaTime);
            if (_game.Screen == GameScreen.Editor)
            {
                _game.CaptureOscilloscope();
            }
            ApplyAmbienceVolume();
        }

        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            if (key == ConsoleKey.F8)
            {
                SampleLocalization.Toggle();
                return;
            }
            if (key == ConsoleKey.F11)
            {
                if (Context?.GraphicManager != null) Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
                return;
            }
            if (key == ConsoleKey.F5)
            {
                QuickSave();
                return;
            }
            if (key == ConsoleKey.F9)
            {
                QuickLoad();
                return;
            }

            if (!string.IsNullOrEmpty(_textFocus))
            {
                if (key == ConsoleKey.Escape) { CommitTextEdit(true); return; }
                if (key == ConsoleKey.Enter) { CommitTextEdit(false); return; }
                if (key == ConsoleKey.Backspace)
                {
                    if (_textBuffer.Length > 0) _textBuffer = _textBuffer.Substring(0, _textBuffer.Length - 1);
                    return;
                }
                if (key == ConsoleKey.Delete) { _textBuffer = string.Empty; return; }
                bool shift = Context != null && Context.Modifiers.HasFlag(KeyModifiers.Shift);
                char? c = KeyToChar(key, shift);
                if (c.HasValue && _textBuffer.Length < 36)
                {
                    _textBuffer += c.Value;
                    if (_textFocus == "search" || _textFocus == "subcircuit_search") _game.SearchText = _textBuffer;
                }
                return;
            }

            switch (_game.Screen)
            {
                case GameScreen.MainMenu: HandleMainMenuKey(key); break;
                case GameScreen.Editor: HandleEditorKey(key); break;
                case GameScreen.Challenges: HandleChallengesKey(key); break;
                case GameScreen.Tutorials: HandleTutorialsKey(key); break;
                case GameScreen.CircuitLibrary: HandleLibraryKey(key); break;
                case GameScreen.Options: HandleOptionsKey(key); break;
                case GameScreen.SaveSlots: HandleSaveSlotsKey(key); break;
                case GameScreen.Credits: if (key == ConsoleKey.Escape || key == ConsoleKey.Enter) _game.Screen = _creditsReturnScreen; break;
            }
        }

        private void HandleMainMenuKey(ConsoleKey key)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) _menuIndex = (_menuIndex + MenuItems.Length - 1) % MenuItems.Length;
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) _menuIndex = (_menuIndex + 1) % MenuItems.Length;
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) ActivateMenuItem(_menuIndex);
            else if (key == ConsoleKey.Escape) Context?.Exit();
            else if (key >= ConsoleKey.D1 && key <= ConsoleKey.D9)
            {
                int idx = key - ConsoleKey.D1;
                if (idx >= 0 && idx < MenuItems.Length) { _menuIndex = idx; ActivateMenuItem(idx); }
            }
        }

        private void ActivateMenuItem(int index)
        {
            Sfx("sfx_click.wav");
            switch (Math.Max(0, Math.Min(MenuItems.Length - 1, index)))
            {
                case 0: QuickLoad(); break;
                case 1:
                    _game.NewProject("New Project");
                    _needsFit = true;
                    Sfx("sfx_place.wav");
                    break;
                case 2:
                    _game.NewProject("Laboratory Sandbox");
                    _needsFit = true;
                    Sfx("sfx_place.wav");
                    break;
                case 3: _game.Screen = GameScreen.Challenges; break;
                case 4: _game.Screen = GameScreen.Tutorials; break;
                case 5: _game.Screen = GameScreen.CircuitLibrary; break;
                case 6: _optionsReturnScreen = GameScreen.MainMenu; _game.Screen = GameScreen.Options; break;
                case 7: _creditsReturnScreen = GameScreen.MainMenu; _game.Screen = GameScreen.Credits; break;
                default: Context?.Exit(); break;
            }
        }

        private void QuickSave()
        {
            if (_game.Screen != GameScreen.Editor)
            {
                Flash("Open a project to save.");
                return;
            }
            if (_game.SaveToSlot(_selectedSlotIndex, out string error)) Sfx("sfx_confirm.wav");
            else Sfx("sfx_error.wav");
        }

        private void QuickLoad()
        {
            int slot = _selectedSlotIndex;
            if (!SaveManager.HasProject(_game.SaveDirectory, slot))
            {
                slot = 0;
                for (int candidate = 1; candidate <= 3; candidate++)
                    if (SaveManager.HasProject(_game.SaveDirectory, candidate)) { slot = candidate; break; }
            }
            if (slot <= 0) { Flash("No saved project available."); Sfx("sfx_error.wav"); return; }
            if (_game.LoadFromSlot(slot, out string error))
            {
                _needsFit = true;
                _placing = false;
                _wireStartTerminal = string.Empty;
                Sfx("sfx_confirm.wav");
            }
            else Sfx("sfx_error.wav");
        }

        private void HandleChallengesKey(ConsoleKey key)
        {
            IReadOnlyList<ChallengeDefinition> list = ChallengeSystem.ForLevel((ChallengeLevel)_challengeLevel);
            if (key == ConsoleKey.Escape) _game.Screen = GameScreen.MainMenu;
            else if (key >= ConsoleKey.D1 && key <= ConsoleKey.D5) { _challengeLevel = (key - ConsoleKey.D1) + 1; _selectedChallengeIndex = 0; }
            else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) _selectedChallengeIndex = Math.Max(0, _selectedChallengeIndex - 1);
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) _selectedChallengeIndex = Math.Min(list.Count - 1, _selectedChallengeIndex + 1);
            else if ((key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) && list.Count > 0)
            {
                ChallengeDefinition def = list[Math.Max(0, Math.Min(list.Count - 1, _selectedChallengeIndex))];
                _game.StartChallenge(def);
                _needsFit = true;
                _placing = false;
                _wireStartTerminal = string.Empty;
                Sfx("sfx_confirm.wav");
            }
        }

        private void HandleTutorialsKey(ConsoleKey key)
        {
            if (key == ConsoleKey.Escape) _game.Screen = GameScreen.MainMenu;
            else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) _selectedTutorialIndex = Math.Max(0, _selectedTutorialIndex - 1);
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) _selectedTutorialIndex = Math.Min(TutorialSystem.All.Count - 1, _selectedTutorialIndex + 1);
            else if ((key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) && TutorialSystem.All.Count > 0)
            {
                TutorialDefinition def = TutorialSystem.All[Math.Max(0, Math.Min(TutorialSystem.All.Count - 1, _selectedTutorialIndex))];
                _game.StartTutorial(def);
                _needsFit = true;
                _placing = false;
                _wireStartTerminal = string.Empty;
                Sfx("sfx_confirm.wav");
            }
        }

        private void HandleLibraryKey(ConsoleKey key)
        {
            if (key == ConsoleKey.Escape) _game.Screen = GameScreen.MainMenu;
            else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A) _selectedLibraryIndex = Math.Max(0, _selectedLibraryIndex - 1);
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D) _selectedLibraryIndex = Math.Min(ExampleCircuits.All.Count - 1, _selectedLibraryIndex + 1);
            else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) _selectedLibraryIndex = Math.Max(0, _selectedLibraryIndex - 2);
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) _selectedLibraryIndex = Math.Min(ExampleCircuits.All.Count - 1, _selectedLibraryIndex + 2);
            else if ((key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) && ExampleCircuits.All.Count > 0)
            {
                ExampleCircuitInfo info = ExampleCircuits.All[Math.Max(0, Math.Min(ExampleCircuits.All.Count - 1, _selectedLibraryIndex))];
                _game.LoadExample(info.Id);
                _needsFit = true;
                Sfx("sfx_confirm.wav");
            }
        }

        private void HandleOptionsKey(ConsoleKey key)
        {
            if (key == ConsoleKey.Escape || key == ConsoleKey.Backspace)
            {
                _game.SaveProgress();
                _game.Screen = _optionsReturnScreen;
            }
        }

        private void HandleSaveSlotsKey(ConsoleKey key)
        {
            if (key == ConsoleKey.Escape) _game.Screen = _saveReturnScreen;
            else if (key >= ConsoleKey.D1 && key <= ConsoleKey.D3) _selectedSlotIndex = key - ConsoleKey.D0;
        }

        private void HandleEditorKey(ConsoleKey key)
        {
            if (key == ConsoleKey.Escape) { EditorEscape(); return; }
            if (key == ConsoleKey.Delete || key == ConsoleKey.Backspace)
            {
                if (_game.DeleteSelected()) Sfx("sfx_click.wav");
                return;
            }
            if (key == ConsoleKey.Spacebar)
            {
                _game.TogglePause();
                Sfx("sfx_click.wav");
                return;
            }
            switch (key)
            {
                case ConsoleKey.Z: if (_game.Undo()) Sfx("sfx_click.wav"); break;
                case ConsoleKey.Y: if (_game.Redo()) Sfx("sfx_click.wav"); break;
                case ConsoleKey.R: if (_game.RotateSelected()) Sfx("sfx_step.wav"); break;
                case ConsoleKey.C: if (_game.CopySelection()) Sfx("sfx_click.wav"); break;
                case ConsoleKey.V: if (_game.PasteClipboard()) Sfx("sfx_place.wav"); break;
                case ConsoleKey.D: if (_game.DuplicateSelected()) Sfx("sfx_place.wav"); break;
                case ConsoleKey.G: if (_game.GroupSelected()) Sfx("sfx_click.wav"); break;
                case ConsoleKey.U: if (_game.UngroupSelected()) Sfx("sfx_click.wav"); break;
                case ConsoleKey.F: FitView(); Sfx("sfx_click.wav"); break;
                case ConsoleKey.N: _game.StepSimulation(); Sfx("sfx_step.wav"); break;
                case ConsoleKey.OemPlus:
                case ConsoleKey.Add: ZoomAtCenter(1.15f); break;
                case ConsoleKey.OemMinus:
                case ConsoleKey.Subtract: ZoomAtCenter(1f / 1.15f); break;
                case ConsoleKey.LeftArrow: _camX -= 40f / _zoom; break;
                case ConsoleKey.RightArrow: _camX += 40f / _zoom; break;
                case ConsoleKey.UpArrow: _camY -= 40f / _zoom; break;
                case ConsoleKey.DownArrow: _camY += 40f / _zoom; break;
                case ConsoleKey.Enter:
                    if (!string.IsNullOrEmpty(FirstSelectedComponent()) && !_game.SubcircuitReadOnly)
                    {
                        CircuitComponent sel = _game.FindActiveComponent(FirstSelectedComponent());
                        if (sel != null && sel.Kind == ComponentKind.CustomSubcircuit)
                        {
                            _game.EnterSubcircuit(sel.GetProperty("SubcircuitId"));
                            _needsFit = true;
                        }
                    }
                    else if (_game.ActiveChallenge != null) CheckChallenge();
                    break;
            }
        }

        private void EditorEscape()
        {
            if (_placing) { _placing = false; _placementKey = string.Empty; _placementSubcircuitId = string.Empty; return; }
            if (!string.IsNullOrEmpty(_wireStartTerminal)) { CancelWire(); return; }
            if (_game.SubcircuitReadOnly) { _game.LeaveSubcircuit(); _needsFit = true; return; }
            if (_game.ActiveChallenge != null) { _game.Screen = GameScreen.Challenges; return; }
            if (_game.ActiveTutorial != null) { _game.Screen = GameScreen.Tutorials; return; }
            _game.Screen = GameScreen.MainMenu;
        }

        private void CancelWire()
        {
            _wireStartTerminal = string.Empty;
            _wirePressActive = false;
            _wireDragMoved = false;
            _wireWaypoints.Clear();
        }

        private void ZoomAtCenter(float factor)
        {
            float old = _zoom;
            _zoom = Math.Max(0.35f, Math.Min(2.6f, _zoom * factor));
            float cx = (CanvasLeft + CanvasRight) * 0.5f, cy = (CanvasTop + CanvasBottom) * 0.5f;
            float wx = _camX + (cx - CanvasLeft) / old;
            float wy = _camY + (cy - CanvasTop) / old;
            _camX = wx - (cx - CanvasLeft) / _zoom;
            _camY = wy - (cy - CanvasTop) / _zoom;
        }

        private void ZoomAtPointer(float factor)
        {
            float old = _zoom;
            _zoom = Math.Max(0.35f, Math.Min(2.6f, _zoom * factor));
            float wx = _camX + (_mouseX - CanvasLeft) / old;
            float wy = _camY + (_mouseY - CanvasTop) / old;
            _camX = wx - (_mouseX - CanvasLeft) / _zoom;
            _camY = wy - (_mouseY - CanvasTop) / _zoom;
        }

        private float WorldToScreenX(float wx) => CanvasLeft + (wx - _camX) * _zoom;
        private float WorldToScreenY(float wy) => CanvasTop + (wy - _camY) * _zoom;
        private float ScreenToWorldX(float sx) => _camX + (sx - CanvasLeft) / _zoom;
        private float ScreenToWorldY(float sy) => _camY + (sy - CanvasTop) / _zoom;

        private float Snap(float world)
        {
            float grid = Math.Max(4, _game.Settings.GridSize);
            return (float)Math.Round(world / grid) * grid;
        }

        private bool InCanvas(float x, float y) => x >= CanvasLeft && x <= CanvasRight && y >= CanvasTop && y <= CanvasBottom;

        private void FitView()
        {
            IList<CircuitComponent> comps = _game.CurrentComponents;
            if (comps == null || comps.Count == 0)
            {
                _camX = 0f; _camY = 0f; _zoom = 1f;
                return;
            }
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (CircuitComponent c in comps)
            {
                float hw = CircuitGeometry.RotatedWidth(c) * 0.5f + 40f;
                float hh = CircuitGeometry.RotatedHeight(c) * 0.5f + 40f;
                minX = Math.Min(minX, c.X - hw); maxX = Math.Max(maxX, c.X + hw);
                minY = Math.Min(minY, c.Y - hh); maxY = Math.Max(maxY, c.Y + hh);
            }
            float cw = Math.Max(160f, maxX - minX), ch = Math.Max(120f, maxY - minY);
            float cwScreen = CanvasRight - CanvasLeft, chScreen = CanvasBottom - CanvasTop;
            _zoom = Math.Max(0.35f, Math.Min(1.5f, Math.Min(cwScreen / cw, chScreen / ch)));
            _camX = (minX + maxX) * 0.5f - (cwScreen * 0.5f) / _zoom;
            _camY = (minY + maxY) * 0.5f - (chScreen * 0.5f) / _zoom;
        }
    }
}
