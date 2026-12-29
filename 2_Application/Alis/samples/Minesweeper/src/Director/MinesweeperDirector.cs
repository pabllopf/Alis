// --------------------------------------------------------------------------
//  File:MinesweeperDirector.cs
//  Alis: MINESWEEPER EVOLUTION - ALIS ImmediateModeGame director: lifecycle, input, audio and game flow
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Threading;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.Minesweeper
{
    public enum AppScreen
    {
        MainMenu, Difficulty, GameModes, Daily, Custom, Game, Statistics, Achievements, Records, Settings
    }

    internal enum CellAnimationType { Reveal, Flag, Question, Unflag, MineReveal, Exploded }

    internal sealed class CellAnimation
    {
        public int Cell;
        public CellAnimationType Type;
        public float Elapsed;
        public float Delay;
        public float Duration = 0.18f;
    }

    internal sealed class Particle
    {
        public float X, Y, VX, VY;
        public float Life, MaxLife;
        public float Size;
        public Rgba Color;
    }

    public sealed partial class MinesweeperDirector : ImmediateModeGame
    {
        public const float AreaX = 24f;
        public const float AreaY = 80f;
        public const float AreaW = 982f;
        public const float AreaH = 614f;
        public const float PanelX = 1018f;
        public const float PanelY = 76f;
        public const float PanelW = 238f;
        public const float PanelH = 628f;

        private readonly GameConfiguration _config = new GameConfiguration();
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<VisualTheme, UiWidgetTheme> _uiThemes = new Dictionary<VisualTheme, UiWidgetTheme>();
        private readonly Dictionary<int, CellAnimation> _cellAnims = new Dictionary<int, CellAnimation>();
        private readonly List<Particle> _particles = new List<Particle>();
        private readonly Random _rng = new Random(20261229);
        private readonly List<string> _lastUnlocked = new List<string>();

        private AppScreen _screen = AppScreen.MainMenu;
        private DifficultyLevel _selectedDifficulty = DifficultyLevel.Beginner;
        private GameSession _session;

        private float _time;
        private float _screenFade;
        private float _toastTimer;
        private string _toastText = string.Empty;
        private float _bannerTimer;
        private string _bannerText = string.Empty;
        private float _flash;
        private bool _blockUiInput;

        private float _mouseX, _mouseY;
        private bool _mouseValid;
        private bool _leftPressed, _rightPressed, _middlePressed, _leftDown;
        private float _wheel;

        private float _zoom = 1f;
        private float _panX, _panY;
        private int _selected = -1;
        private int _hover = -1;
        private double _lastClickTime = -10.0;
        private int _lastClickCell = -1;

        private bool _paused;
        private bool _confirmRestart;
        private bool _wasPausedBeforeConfirm;
        private bool _handledFinish;
        private bool _resultDismissed;
        private bool _lastWon;
        private bool _newBest;
        private string _hintMessage = string.Empty;
        private int _hintCell = -1;
        private float _hintTimer;
        private bool _solverHasLogical;
        private string _solverText = "Awaiting first click";

        private int _volumeDrag;
        private float _volumeX, _volumeW;

        private int _customWidth = 12;
        private int _customHeight = 12;
        private int _customMines = 24;
        private bool _customProtectNeighbors = true;
        private bool _customNoGuessing = false;
        private bool _customQuestions = true;
        private ulong _customSeed;

        private int _statsPage;

        private AudioSource _music;
        private bool _musicReady;
        private string _musicTrack = string.Empty;
        private float _lastMusicVolume = -1f;

        public GameConfiguration Configuration => _config;
        public GameSession Session => _session;
        public AppScreen Screen => _screen;
        protected override float DesignWidth => 1280f;
        protected override float DesignHeight => 720f;

        static MinesweeperDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        protected override void OnGameStart()
        {
            _customSeed = SeedService.NewSeed();
            UpdateMusicTrack();
        }

        protected override void OnGameExit()
        {
            try { _config.Save(); } catch (Exception) { }
            try { if (_musicReady) _music.Stop(); } catch (Exception) { }
        }

        private string T(string text) => SampleLocalization.Translate(text);

        private Image GetImage(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return null;
            if (_images.TryGetValue(fileName, out Image cached)) return cached;
            Image loaded = TryLoadImage(fileName);
            _images[fileName] = loaded;
            return loaded;
        }

        private UiWidgetTheme GetUiTheme()
        {
            MinesweeperPalette p = BoardThemes.Get(_config.Settings.Theme);
            if (_uiThemes.TryGetValue(p.Theme, out UiWidgetTheme cached)) return cached;
            UiWidgetShape shape = UiWidgetShape.Sharp;
            if (p.Theme == VisualTheme.Classic) shape = UiWidgetShape.Beveled;
            else if (p.Theme == VisualTheme.Dark || p.Theme == VisualTheme.Neon) shape = UiWidgetShape.CutCorner;
            else if (p.Theme == VisualTheme.Retro) shape = UiWidgetShape.Pixel;
            UiWidgetTheme theme = new UiWidgetTheme
            {
                Shape = shape,
                PanelFill = ToColor(p.Panel, 244),
                PanelRaised = ToColor(p.PanelRaised, 248),
                Border = ToColor(p.Border, 255),
                BorderBright = ToColor(p.Accent, 255),
                Accent = ToColor(p.Accent, 255),
                AccentSoft = ToColor(p.AccentSoft, 255),
                ButtonFill = ToColor(p.PanelRaised, 248),
                ButtonHover = ToColor(Blend(p.PanelRaised, p.Accent, 0.22f), 252),
                ButtonSelected = ToColor(Blend(p.PanelRaised, p.Accent, 0.42f), 252),
                ButtonDisabled = ToColor(Blend(p.Panel, p.BackgroundBottom, 0.35f), 232),
                Text = ToColor(p.Text, 255),
                MutedText = ToColor(p.MutedText, 255),
                SelectedText = ToColor(p.SelectedText, 255),
                Track = ToColor(p.BackgroundBottom, 255),
                Positive = ToColor(p.Success, 255),
                Negative = ToColor(p.Danger, 255)
            };
            _uiThemes[p.Theme] = theme;
            return theme;
        }

        private static Rgba Blend(Rgba a, Rgba b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return new Rgba((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t), (int)(a.A + (b.A - a.A) * t));
        }

        private static Color ToColor(Rgba c) => new Color(c.R, c.G, c.B, c.A);
        private static Color ToColor(Rgba c, int alpha) => new Color(c.R, c.G, c.B, Math.Max(0, Math.Min(255, alpha)));

        private void Toast(string text)
        {
            _toastText = text ?? string.Empty;
            _toastTimer = 3.2f;
        }

        private void Sfx(string file, float scale = 1f, bool interaction = false)
        {
            if (string.IsNullOrEmpty(file) || _config.Settings.SfxVolume <= 0) return;
            if (interaction && !_config.Settings.InteractionSounds) return;
            try { PlaySound(file, Math.Max(3f, _config.Settings.SfxVolume * scale)); }
            catch (Exception) { }
        }

        private void UpdateMusicTrack()
        {
            string wanted = _screen == AppScreen.Game ? "Audio/music_game.wav" : "Audio/music_menu.wav";
            float factor = _screen == AppScreen.Game ? 0.28f : 0.42f;
            float target = Math.Max(0f, Math.Min(100f, _config.Settings.MusicVolume)) * factor;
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

        private void ReadPointer()
        {
            PointerState pointer = Context?.Pointer;
            _leftPressed = _rightPressed = _middlePressed = false;
            _leftDown = false;
            _wheel = 0f;
            if (pointer != null && pointer.HasData)
            {
                Vector2F logical = Viewport.ToLogical(pointer.X, pointer.Y);
                _mouseX = logical.X;
                _mouseY = logical.Y;
                _mouseValid = true;
                _leftPressed = pointer.WasPressed(PointerButton.Left);
                _rightPressed = pointer.WasPressed(PointerButton.Right);
                _middlePressed = pointer.WasPressed(PointerButton.Middle);
                _leftDown = pointer.IsDown(PointerButton.Left);
                _wheel = pointer.Wheel;
            }
            else _mouseValid = false;
        }

        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            if (_screenFade > 0f) _screenFade = Math.Max(0f, _screenFade - deltaTime * 4.5f);
            if (_toastTimer > 0f) _toastTimer = Math.Max(0f, _toastTimer - deltaTime);
            ReadPointer();
            UpdateMusicTrack();
            UpdateVolumeDrag();
            UpdateAnimations(deltaTime);

            if (_screen == AppScreen.Game && _session != null)
            {
                if (_bannerTimer > 0f) _bannerTimer = Math.Max(0f, _bannerTimer - deltaTime);
                if (_hintTimer > 0f) _hintTimer = Math.Max(0f, _hintTimer - deltaTime);
                if (!_paused && !_confirmRestart)
                {
                    bool timedOut = _session.Tick(deltaTime);
                    if (timedOut)
                    {
                        SpawnLossAnimations(-1);
                        _flash = Math.Max(_flash, 0.35f);
                        _hintCell = -1;
                        HandleFinished();
                    }
                    else
                    {
                        bool overlayBlocked = _session.IsFinished && !_resultDismissed;
                        if (!overlayBlocked) HandleGamePointer();
                    }
                }
            }
            else
            {
                _hover = -1;
            }
        }

        private void UpdateVolumeDrag()
        {
            if (_volumeDrag == 0) return;
            if (!_leftDown)
            {
                _volumeDrag = 0;
                _config.Save();
                return;
            }
            float value = Math.Max(0f, Math.Min(1f, (_mouseX - _volumeX) / Math.Max(1f, _volumeW))) * 100f;
            if (_volumeDrag == 1) _config.Settings.MusicVolume = (int)Math.Round(value);
            else _config.Settings.SfxVolume = (int)Math.Round(value);
        }

        private void UpdateAnimations(float deltaTime)
        {
            if (_cellAnims.Count > 0)
            {
                List<int> finished = null;
                foreach (KeyValuePair<int, CellAnimation> pair in _cellAnims)
                {
                    CellAnimation anim = pair.Value;
                    if (anim.Delay > 0f) { anim.Delay -= deltaTime; continue; }
                    anim.Elapsed += deltaTime;
                    if (anim.Elapsed >= anim.Duration)
                    {
                        if (finished == null) finished = new List<int>();
                        finished.Add(pair.Key);
                    }
                }
                if (finished != null)
                    for (int i = 0; i < finished.Count; i++) _cellAnims.Remove(finished[i]);
            }
            if (_particles.Count > 0)
            {
                for (int i = _particles.Count - 1; i >= 0; i--)
                {
                    Particle p = _particles[i];
                    p.Life -= deltaTime;
                    if (p.Life <= 0f) { _particles.RemoveAt(i); continue; }
                    p.X += p.VX * deltaTime;
                    p.Y += p.VY * deltaTime;
                    p.VY += 220f * deltaTime;
                    p.VX *= 0.985f;
                }
            }
            if (_flash > 0f) _flash = Math.Max(0f, _flash - deltaTime * 2.8f);
        }

        // ------------------------------------------------------------------
        // Screen and session flow
        // ------------------------------------------------------------------

        private void GoToScreen(AppScreen screen)
        {
            if (screen != AppScreen.Game)
            {
                _paused = false;
                _confirmRestart = false;
                _session = null;
                ClearBoardVisuals();
            }
            _screen = screen;
            _hover = -1;
            _resultDismissed = false;
            _hintCell = -1;
            _hintMessage = string.Empty;
            _hintTimer = 0f;
            if (screen == AppScreen.Statistics) _statsPage = 0;
            if (screen == AppScreen.Custom) _customSeed = SeedService.NewSeed();
            _screenFade = 1f;
            UpdateMusicTrack();
        }

        private void EnterCustomScreen()
        {
            GoToScreen(AppScreen.Custom);
            _customSeed = SeedService.NewSeed();
        }

        private void EnterGame(GameSession session)
        {
            _session = session;
            _screen = AppScreen.Game;
            _paused = false;
            _confirmRestart = false;
            _wasPausedBeforeConfirm = false;
            _handledFinish = session != null && session.IsFinished;
            _resultDismissed = false;
            _lastWon = false;
            _newBest = false;
            _lastUnlocked.Clear();
            _zoom = 1f;
            _panX = _panY = 0f;
            _selected = session != null && session.Board.CellCount > 0 ? 0 : -1;
            _hover = -1;
            _lastClickCell = -1;
            _lastClickTime = -10.0;
            _hintMessage = string.Empty;
            _hintCell = -1;
            _hintTimer = 0f;
            _bannerTimer = 0f;
            _bannerText = string.Empty;
            _flash = 0f;
            ClearBoardVisuals();
            _screenFade = 1f;
            UpdateMusicTrack();
            UpdateSolverStatus();
        }

        private void StartNewGame(GameMode mode, DifficultyLevel difficulty, BoardConfig customConfig = null, ulong? seed = null, DateTime? dailyDate = null)
        {
            try
            {
                MinesweeperSettings settings = _config.Settings;
                GameSession session = GameSession.Create(mode, difficulty, customConfig, seed, dailyDate,
                    settings.QuestionMarksEnabled, settings.NoGuessing, settings.TimeAttackPenaltySeconds);
                Sfx("Audio/sfx_click.wav", 0.65f, true);
                EnterGame(session);
            }
            catch (Exception ex)
            {
                Toast("Could not start game: " + ex.Message);
                Sfx("Audio/sfx_warning.wav", 0.6f);
            }
        }

        private void StartSelectedClassic()
        {
            StartNewGame(GameMode.Classic, _selectedDifficulty);
        }

        private void StartDaily()
        {
            DateTime now = DateTime.UtcNow;
            StartNewGame(GameMode.DailyChallenge, _selectedDifficulty, null, null, now);
        }

        private void StartCustom()
        {
            BoardConfig cfg = BuildCustomConfig();
            if (!cfg.Validate(out string error))
            {
                Toast(error);
                Sfx("Audio/sfx_warning.wav", 0.6f);
                return;
            }
            StartNewGame(GameMode.Custom, DifficultyLevel.Custom, cfg, _customSeed);
        }

        private BoardConfig BuildCustomConfig()
        {
            int maxMines = Math.Max(1, _customWidth * _customHeight - 1);
            int mines = Math.Max(1, Math.Min(maxMines, _customMines));
            return new BoardConfig
            {
                Width = _customWidth, Height = _customHeight, Mines = mines,
                ProtectNeighbors = _customProtectNeighbors, AllowQuestionMarks = _customQuestions, NoGuessing = _customNoGuessing
            };
        }

        private void ClampCustomValues()
        {
            _customWidth = Math.Max(4, Math.Min(40, _customWidth));
            _customHeight = Math.Max(4, Math.Min(30, _customHeight));
            int maxMines = Math.Max(1, _customWidth * _customHeight - 1);
            _customMines = Math.Max(1, Math.Min(maxMines, _customMines));
        }

        private bool IsGameBlocked()
        {
            if (_session == null) return true;
            return _paused || _confirmRestart || (_session.IsFinished && !_resultDismissed);
        }

        private void HandleGamePointer()
        {
            if (_session == null) return;
            bool inArea = _mouseValid && _mouseX >= AreaX && _mouseX <= AreaX + AreaW && _mouseY >= AreaY && _mouseY <= AreaY + AreaH;
            _hover = inArea ? PointToCell(_mouseX, _mouseY) : -1;

            if (Math.Abs(_wheel) > 0.01f && inArea)
            {
                AdjustZoom(_wheel > 0f ? 1 : -1);
                _wheel = 0f;
            }

            bool swapped = _config.Settings.LeftHandedMouse;
            bool primaryDown = swapped ? _rightPressed : _leftPressed;
            bool secondaryDown = swapped ? _leftPressed : _rightPressed;
            bool consumeLeft = false, consumeRight = false, consumeMiddle = false;

            if (_middlePressed && _hover >= 0 && !_session.IsFinished)
            {
                consumeMiddle = true;
                PerformChord(_hover);
            }
            else if (primaryDown && _hover >= 0 && !_session.IsFinished)
            {
                consumeLeft = swapped ? false : true;
                consumeRight = swapped;
                double now = _time;
                bool doubleClick = _hover == _lastClickCell && (now - _lastClickTime) <= 0.36 && _session.Board.IsRevealedAt(_hover);
                if (doubleClick)
                {
                    _lastClickCell = -1;
                    _lastClickTime = -10.0;
                    PerformChord(_hover);
                }
                else
                {
                    _lastClickCell = _hover;
                    _lastClickTime = now;
                    _selected = _hover;
                    PerformReveal(_hover);
                }
            }
            else if (secondaryDown && _hover >= 0 && !_session.IsFinished)
            {
                consumeLeft = swapped;
                consumeRight = swapped ? false : true;
                _selected = _hover;
                MarkChange change = _session.CycleMark(_hover);
                ApplyMarkChange(_hover, change);
            }

            if (consumeLeft) _leftPressed = false;
            if (consumeRight) _rightPressed = false;
            if (consumeMiddle) _middlePressed = false;
        }

        private void PerformReveal(int index)
        {
            if (_session == null || index < 0) return;
            TurnResult result = _session.Reveal(index);
            HandleTurn(result, index, false);
        }

        private void PerformChord(int index)
        {
            if (_session == null || index < 0) return;
            TurnResult result = _session.Chord(index);
            HandleTurn(result, index, true);
        }

        private void PerformToggleFlag(int index)
        {
            if (_session == null || index < 0) return;
            MarkChange change = _session.ToggleFlag(index);
            ApplyMarkChange(index, change);
        }

        private void PerformToggleQuestion(int index)
        {
            if (_session == null || index < 0) return;
            MarkChange change = _session.ToggleQuestion(index);
            if (!change.Changed && !_session.QuestionMarksAllowed)
            {
                Toast("Question marks are disabled in this mode.");
                Sfx("Audio/sfx_warning.wav", 0.5f);
            }
            ApplyMarkChange(index, change);
        }

        private void ApplyMarkChange(int cell, MarkChange change)
        {
            if (!change.Changed) return;
            _hintCell = -1;
            CellAnimationType type;
            if (change.NewMark == MarkState.Flag) { type = CellAnimationType.Flag; Sfx("Audio/sfx_flag.wav", 0.72f); }
            else if (change.NewMark == MarkState.Question) { type = CellAnimationType.Question; Sfx("Audio/sfx_question.wav", 0.68f); }
            else { type = CellAnimationType.Unflag; Sfx(change.OldMark == MarkState.Flag ? "Audio/sfx_unflag.wav" : "Audio/sfx_question.wav", 0.62f); }
            AddCellAnimation(cell, type, 0f, 0.16f);
            if (change.OldMark == MarkState.None && change.NewMark == MarkState.Flag) { }
        }

        private void HandleTurn(TurnResult result, int origin, bool chord)
        {
            if (result == null) return;
            if (result.LevelCleared)
            {
                ClearBoardVisuals();
                _zoom = 1f; _panX = _panY = 0f;
                _selected = _session.Board.CellCount > 0 ? 0 : -1;
                _hover = -1;
                _hintMessage = string.Empty; _hintCell = -1; _hintTimer = 0f;
                _lastClickCell = -1; _lastClickTime = -10.0;
                _bannerText = "LEVEL " + result.CompletedLevel + " CLEARED - LEVEL " + _session.SurvivalLevel + " INCOMING";
                _bannerTimer = 1.8f;
                _flash = 0.25f;
                UpdateSolverStatus();
                Sfx("Audio/sfx_win.wav", 0.55f);
                return;
            }
            if (!result.Changed) return;
            SpawnRevealAnimations(result.Revealed, origin);
            if (result.Lost)
            {
                SpawnLossAnimations(result.TriggeredMine);
                _hintCell = -1; _hintMessage = string.Empty;
                if (result.TriggeredMine >= 0)
                {
                    _flash = 0.6f;
                    SpawnExplosionParticles(result.TriggeredMine);
                    Sfx("Audio/sfx_explode.wav", 0.9f);
                }
                HandleFinished();
                return;
            }
            if (result.Won)
            {
                _hintCell = -1; _hintMessage = string.Empty;
                SpawnVictoryParticles();
                UpdateSolverStatus();
                HandleFinished();
                return;
            }
            UpdateSolverStatus();
            if (result.Revealed.Count > 4) Sfx("Audio/sfx_empty.wav", 0.72f);
            else Sfx("Audio/sfx_reveal.wav", 0.68f);
        }

        private void HandleFinished()
        {
            if (_session == null || !_session.IsFinished || _handledFinish) return;
            _handledFinish = true;
            string key = _session.BucketKey;
            PlayerStats bucketBefore = _config.Data.GetBucket(key);
            double bestBefore = bucketBefore.BestTime;
            bool won = _session.Status == BoardStatus.Won;
            List<string> unlocked = _config.RecordFinishedSession(_session);
            _lastUnlocked.Clear();
            _lastUnlocked.AddRange(unlocked);
            double finalTime = _session.FinalTimeSeconds;
            _newBest = won && (bestBefore < 0.0 || finalTime < bestBefore - 1e-9);
            _lastWon = won;
            _resultDismissed = false;
            _paused = false;
            _confirmRestart = false;
            if (won) Sfx("Audio/sfx_win.wav", 0.9f);
            else Sfx("Audio/sfx_lose.wav", 0.82f);
            if (unlocked.Count > 0)
            {
                string names = string.Empty;
                for (int i = 0; i < unlocked.Count; i++)
                {
                    AchievementDefinition def = AchievementCatalog.Get(unlocked[i]);
                    if (def != null) names += (names.Length > 0 ? ", " : string.Empty) + def.Title;
                }
                if (names.Length > 0) Toast("Achievement unlocked: " + names);
            }
            UpdateSolverStatus();
        }

        private void PauseGame()
        {
            if (_session == null || _session.IsFinished) return;
            _paused = true;
            _session.Pause();
            Sfx("Audio/sfx_click.wav", 0.5f, true);
        }

        private void ResumeGame()
        {
            if (_session == null || _session.IsFinished) return;
            _paused = false;
            _confirmRestart = false;
            _session.Resume();
            Sfx("Audio/sfx_click.wav", 0.5f, true);
        }

        private void RequestRestart(bool fromPause)
        {
            if (_session == null) return;
            if (_session.IsFinished || !_config.Settings.ConfirmRestart)
            {
                RestartCurrent();
                return;
            }
            _wasPausedBeforeConfirm = fromPause || _paused;
            _paused = true;
            _session.Pause();
            _confirmRestart = true;
            Sfx("Audio/sfx_click.wav", 0.5f, true);
        }

        private void ConfirmRestartNow()
        {
            _confirmRestart = false;
            RestartCurrent();
        }

        private void CancelRestart()
        {
            _confirmRestart = false;
            if (!_wasPausedBeforeConfirm && _session != null)
            {
                _paused = false;
                _session.Resume();
            }
        }

        private void RestartCurrent()
        {
            if (_session == null) return;
            _session.Restart();
            EnterGame(_session);
            Sfx("Audio/sfx_click.wav", 0.65f, true);
        }

        private void SaveAndExit()
        {
            if (_session == null) return;
            bool ok = _config.SaveContinue(_session);
            if (!ok)
            {
                Toast("Save failed: " + _config.LastError);
                Sfx("Audio/sfx_warning.wav", 0.5f);
                return;
            }
            GoToScreen(AppScreen.MainMenu);
            Toast("Game saved. Use CONTINUE from the main menu.");
        }

        private void OpenContinue()
        {
            if (!_config.HasContinue) { Toast("No saved game to continue."); return; }
            if (!_config.TryLoadContinue(out GameSession session))
            {
                Toast("Could not load saved game: " + _config.LastError);
                Sfx("Audio/sfx_warning.wav", 0.5f);
                return;
            }
            EnterGame(session);
            Sfx("Audio/sfx_click.wav", 0.65f, true);
        }

        private void RequestHint()
        {
            if (_session == null) return;
            HintResult hint = _session.RequestHint();
            if (hint.Kind == HintKind.Disabled)
            {
                Toast(hint.Message);
                Sfx("Audio/sfx_warning.wav", 0.5f);
                return;
            }
            _hintMessage = hint.Message;
            _hintCell = hint.CellIndex;
            _hintTimer = 12f;
            Sfx(hint.Kind == HintKind.NoLogicalMove ? "Audio/sfx_warning.wav" : "Audio/sfx_hint.wav", 0.65f);
        }

        private void ResetView()
        {
            _zoom = 1f;
            _panX = _panY = 0f;
        }

        private void UpdateSolverStatus()
        {
            if (_session == null) { _solverText = string.Empty; return; }
            if (!_config.Settings.ShowSolverStatus) { _solverText = string.Empty; return; }
            if (ModeRules.IsCompetitiveNoAssist(_session.Mode))
            {
                _solverHasLogical = false;
                _solverText = "Solver assist disabled in " + _session.ModeLabel + ".";
                return;
            }
            if (_session.IsFinished)
            {
                _solverText = _session.Status == BoardStatus.Won ? "Board cleared." : "Game over.";
                _solverHasLogical = false;
                return;
            }
            if (!_session.Board.Generated)
            {
                _solverText = "Open any cell: first click is protected.";
                _solverHasLogical = true;
                return;
            }
            SolverResult analysis = LogicSolver.Analyze(_session.Board);
            if (analysis.KnownSafe.Count > 0)
            {
                _solverHasLogical = true;
                _solverText = "Logical move available (" + analysis.KnownSafe.Count + " safe cell" + (analysis.KnownSafe.Count == 1 ? "" : "s") + ").";
            }
            else if (analysis.KnownMines.Count > 0)
            {
                _solverHasLogical = true;
                _solverText = "Mine deduction available (" + analysis.KnownMines.Count + ").";
            }
            else
            {
                _solverHasLogical = false;
                _solverText = "No logical move: guessing may be required.";
            }
        }

        // ------------------------------------------------------------------
        // Board layout, zoom and pan
        // ------------------------------------------------------------------

        private float FitCell()
        {
            if (_session == null) return 32f;
            float desired = _config.Settings.CellPixels;
            float fit = Math.Min(AreaW / _session.Config.Width, AreaH / _session.Config.Height);
            return Math.Max(10f, Math.Min(desired, fit));
        }

        private void GetBoardLayout(out float cell, out float startX, out float startY)
        {
            if (_session == null) { cell = 32f; startX = AreaX; startY = AreaY; return; }
            cell = FitCell() * _zoom;
            float bw = cell * _session.Config.Width;
            float bh = cell * _session.Config.Height;
            startX = AreaX + (AreaW - bw) * 0.5f + _panX;
            startY = AreaY + (AreaH - bh) * 0.5f + _panY;
        }

        private void ClampCamera()
        {
            if (_session == null) return;
            float cell = FitCell() * _zoom;
            float bw = cell * _session.Config.Width;
            float bh = cell * _session.Config.Height;
            if (bw <= AreaW) _panX = 0f;
            else
            {
                float limitX = (bw - AreaW) * 0.5f;
                _panX = Math.Max(-limitX, Math.Min(limitX, _panX));
            }
            if (bh <= AreaH) _panY = 0f;
            else
            {
                float limitY = (bh - AreaH) * 0.5f;
                _panY = Math.Max(-limitY, Math.Min(limitY, _panY));
            }
        }

        private void AdjustZoom(int direction)
        {
            if (_session == null) return;
            float next = Math.Max(0.8f, Math.Min(2.0f, _zoom + direction * 0.1f));
            if (Math.Abs(next - _zoom) < 0.001f) return;
            _zoom = next;
            ClampCamera();
            Sfx("Audio/sfx_click.wav", 0.4f, true);
        }

        private void PanBy(float dx, float dy)
        {
            _panX += dx;
            _panY += dy;
            ClampCamera();
        }

        private int PointToCell(float x, float y)
        {
            if (_session == null) return -1;
            GetBoardLayout(out float cell, out float startX, out float startY);
            float bw = cell * _session.Config.Width, bh = cell * _session.Config.Height;
            if (x < startX || y < startY || x >= startX + bw || y >= startY + bh) return -1;
            int col = Math.Max(0, Math.Min(_session.Config.Width - 1, (int)((x - startX) / cell)));
            int row = Math.Max(0, Math.Min(_session.Config.Height - 1, (int)((y - startY) / cell)));
            return row * _session.Config.Width + col;
        }

        private void MoveSelection(int dx, int dy)
        {
            if (_session == null) return;
            int w = _session.Config.Width, h = _session.Config.Height;
            if (_selected < 0) { _selected = 0; return; }
            int x = Math.Max(0, Math.Min(w - 1, _selected % w + dx));
            int y = Math.Max(0, Math.Min(h - 1, _selected / w + dy));
            _selected = y * w + x;
            EnsureSelectedVisible();
        }

        private void EnsureSelectedVisible()
        {
            if (_session == null || _selected < 0) return;
            GetBoardLayout(out float cell, out float startX, out float startY);
            int col = _selected % _session.Config.Width, row = _selected / _session.Config.Width;
            float cx = startX + col * cell, cy = startY + row * cell;
            float adjustX = 0f, adjustY = 0f;
            if (cx < AreaX) adjustX = AreaX - cx;
            else if (cx + cell > AreaX + AreaW) adjustX = AreaX + AreaW - (cx + cell);
            if (cy < AreaY) adjustY = AreaY - cy;
            else if (cy + cell > AreaY + AreaH) adjustY = AreaY + AreaH - (cy + cell);
            if (adjustX != 0f || adjustY != 0f)
            {
                _panX += adjustX;
                _panY += adjustY;
                ClampCamera();
            }
        }

        // ------------------------------------------------------------------
        // Animations and particles (visual only; never touch board state)
        // ------------------------------------------------------------------

        private void ClearBoardVisuals()
        {
            _cellAnims.Clear();
            _particles.Clear();
        }

        private void AddCellAnimation(int cell, CellAnimationType type, float delay, float duration)
        {
            if (!_config.Settings.Animations || _config.Settings.ReducedMotion) return;
            _cellAnims[cell] = new CellAnimation { Cell = cell, Type = type, Delay = Math.Max(0f, delay), Duration = Math.Max(0.05f, duration) };
        }

        private void SpawnRevealAnimations(List<int> cells, int origin)
        {
            if (cells == null || cells.Count == 0) return;
            if (!_config.Settings.Animations || _config.Settings.ReducedMotion) return;
            int ox = origin >= 0 && _session != null ? origin % _session.Config.Width : 0;
            int oy = origin >= 0 && _session != null ? origin / _session.Config.Width : 0;
            int width = _session != null ? _session.Config.Width : 1;
            for (int i = 0; i < cells.Count; i++)
            {
                int cell = cells[i];
                int dx = Math.Abs(cell % width - ox), dy = Math.Abs(cell / width - oy);
                float delay = Math.Min(0.16f, (dx + dy) * 0.011f);
                AddCellAnimation(cell, CellAnimationType.Reveal, delay, 0.17f);
            }
        }

        private void SpawnLossAnimations(int detonated)
        {
            if (_session == null || !_session.Board.Generated) return;
            if (!_config.Settings.Animations || _config.Settings.ReducedMotion) return;
            int width = _session.Config.Width;
            int dx0 = detonated >= 0 ? detonated % width : width / 2;
            int dy0 = detonated >= 0 ? detonated / width : _session.Config.Height / 2;
            for (int i = 0; i < _session.Board.CellCount; i++)
            {
                if (!_session.Board.IsMineAt(i)) continue;
                if (i == detonated) _cellAnims[i] = new CellAnimation { Cell = i, Type = CellAnimationType.Exploded, Delay = 0f, Duration = 0.42f };
                else
                {
                    int dist = Math.Abs(i % width - dx0) + Math.Abs(i / width - dy0);
                    AddCellAnimation(i, CellAnimationType.MineReveal, 0.04f + Math.Min(0.3f, dist * 0.018f), 0.22f);
                }
            }
        }

        private void SpawnExplosionParticles(int cell)
        {
            if (_session == null || !_config.Settings.Particles || _config.Settings.ReducedMotion) return;
            GetBoardLayout(out float cellSize, out float startX, out float startY);
            float cx = startX + (cell % _session.Config.Width) * cellSize + cellSize * 0.5f;
            float cy = startY + (cell / _session.Config.Width) * cellSize + cellSize * 0.5f;
            MinesweeperPalette pal = BoardThemes.Get(_config.Settings.Theme);
            Rgba[] colors = { pal.Exploded, pal.Accent, pal.Warning, pal.Flag };
            for (int i = 0; i < 30; i++)
            {
                double angle = _rng.NextDouble() * Math.PI * 2.0;
                float speed = 70f + (float)_rng.NextDouble() * 210f;
                float life = 0.35f + (float)_rng.NextDouble() * 0.45f;
                _particles.Add(new Particle
                {
                    X = cx, Y = cy, VX = (float)Math.Cos(angle) * speed, VY = (float)Math.Sin(angle) * speed - 40f,
                    Life = life, MaxLife = life, Size = 2f + (float)_rng.NextDouble() * 4f, Color = colors[i % colors.Length]
                });
            }
        }

        private void SpawnVictoryParticles()
        {
            if (_session == null || !_config.Settings.Particles || _config.Settings.ReducedMotion) return;
            MinesweeperPalette pal = BoardThemes.Get(_config.Settings.Theme);
            Rgba[] colors = { pal.Accent, pal.Success, pal.AccentSoft, pal.Warning };
            float cx = AreaX + AreaW * 0.5f, cy = AreaY + AreaH * 0.45f;
            for (int i = 0; i < 55; i++)
            {
                double angle = _rng.NextDouble() * Math.PI * 2.0;
                float speed = 60f + (float)_rng.NextDouble() * 220f;
                float life = 0.6f + (float)_rng.NextDouble() * 0.8f;
                _particles.Add(new Particle
                {
                    X = cx + (float)(_rng.NextDouble() - 0.5) * 280f, Y = cy + (float)(_rng.NextDouble() - 0.5) * 120f,
                    VX = (float)Math.Cos(angle) * speed, VY = (float)Math.Sin(angle) * speed - 110f,
                    Life = life, MaxLife = life, Size = 3f + (float)_rng.NextDouble() * 5f, Color = colors[i % colors.Length]
                });
            }
        }

        // ------------------------------------------------------------------
        // Keyboard input
        // ------------------------------------------------------------------

        protected override void OnGameKeyHeld(ConsoleKey key) { }
        protected override void OnGameKeyReleased(ConsoleKey key) { }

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
            if (_screen == AppScreen.Game) { HandleGameKey(key); return; }
            if (key != ConsoleKey.Escape) return;
            if (_screen == AppScreen.MainMenu) Context?.Exit();
            else
            {
                if (_screen == AppScreen.Settings) _config.Save();
                GoToScreen(AppScreen.MainMenu);
            }
        }

        private void HandleGameKey(ConsoleKey key)
        {
            if (_session == null) return;
            if (_confirmRestart)
            {
                if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) ConfirmRestartNow();
                else if (key == ConsoleKey.Escape) CancelRestart();
                return;
            }
            if (_session.IsFinished && !_resultDismissed)
            {
                if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) RestartCurrent();
                else if (key == ConsoleKey.Escape) GoToScreen(AppScreen.MainMenu);
                return;
            }
            if (_paused)
            {
                if (key == ConsoleKey.Escape) ResumeGame();
                else if (key == ConsoleKey.R) RequestRestart(true);
                else if (key == ConsoleKey.S) SaveAndExit();
                return;
            }
            if (key == ConsoleKey.Escape)
            {
                if (_session.IsFinished) GoToScreen(AppScreen.MainMenu);
                else PauseGame();
                return;
            }
            if (_session.IsFinished) return;
            if (key == ConsoleKey.R) { RequestRestart(false); return; }
            if (key == ConsoleKey.H) { RequestHint(); return; }
            if (key == ConsoleKey.Add || key == ConsoleKey.OemPlus) { AdjustZoom(1); return; }
            if (key == ConsoleKey.Subtract || key == ConsoleKey.OemMinus) { AdjustZoom(-1); return; }
            if (key == ConsoleKey.D0 || key == ConsoleKey.NumPad0) { ResetView(); return; }
            if (!_config.Settings.KeyboardCursor) return;
            switch (key)
            {
                case ConsoleKey.LeftArrow: MoveSelection(-1, 0); return;
                case ConsoleKey.RightArrow: MoveSelection(1, 0); return;
                case ConsoleKey.UpArrow: MoveSelection(0, -1); return;
                case ConsoleKey.DownArrow: MoveSelection(0, 1); return;
                case ConsoleKey.Enter:
                case ConsoleKey.Spacebar:
                    if (_selected >= 0) PerformReveal(_selected);
                    return;
                case ConsoleKey.F:
                    if (_selected >= 0) PerformToggleFlag(_selected);
                    return;
                case ConsoleKey.Q:
                    if (_selected >= 0) PerformToggleQuestion(_selected);
                    return;
                case ConsoleKey.W: PanBy(0, 44f); return;
                case ConsoleKey.S: PanBy(0, -44f); return;
                case ConsoleKey.A: PanBy(44f, 0f); return;
                case ConsoleKey.D: PanBy(-44f, 0f); return;
            }
        }
    }

}
