// --------------------------------------------------------------------------
//  File:GrandmasterDirector.cs
//  Alis: GRANDMASTER CHESS - ALIS ImmediateModeGame director: state, input, audio and AI scheduling
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.GrandmasterChess
{
    /// <summary>
    /// The grandmaster director class
    /// </summary>
    /// <seealso cref="ImmediateModeGame"/>
    public sealed partial class GrandmasterDirector : ImmediateModeGame
    {
        /// <summary>
        /// The board
        /// </summary>
        public const float BoardX = 32f;
        /// <summary>
        /// The board
        /// </summary>
        public const float BoardY = 72f;
        /// <summary>
        /// The cell
        /// </summary>
        public const float Cell = 74f;
        /// <summary>
        /// The board size
        /// </summary>
        public const float BoardSize = 592f;
        /// <summary>
        /// The panel
        /// </summary>
        public const float PanelX = 650f;
        /// <summary>
        /// The panel
        /// </summary>
        public const float PanelY = 68f;
        /// <summary>
        /// The panel
        /// </summary>
        public const float PanelW = 610f;
        /// <summary>
        /// The panel
        /// </summary>
        public const float PanelH = 640f;
        /// <summary>
        /// The eval
        /// </summary>
        public const float EvalX = 632f;

        /// <summary>
        /// The text focus enum
        /// </summary>
        private enum TextFocus { /// <summary>
/// The none text focus
/// </summary>
None, /// <summary>
/// The setup fen text focus
/// </summary>
SetupFen, /// <summary>
/// The editor fen text focus
/// </summary>
EditorFen, /// <summary>
/// The import text focus
/// </summary>
Import }
        /// <summary>
        /// The slider drag enum
        /// </summary>
        private enum SliderDrag { /// <summary>
/// The none slider drag
/// </summary>
None, /// <summary>
/// The music slider drag
/// </summary>
Music, /// <summary>
/// The sfx slider drag
/// </summary>
Sfx }

        /// <summary>
        /// The move animation class
        /// </summary>
        private sealed class MoveAnimation
        {
            /// <summary>
            /// The move
            /// </summary>
            public ChessMove Move;
            /// <summary>
            /// The moved
            /// </summary>
            public Piece Moved;
            /// <summary>
            /// The captured
            /// </summary>
            public Piece Captured;
            /// <summary>
            /// The captured square
            /// </summary>
            public int CapturedSquare;
            /// <summary>
            /// The elapsed
            /// </summary>
            public float Elapsed;
            /// <summary>
            /// The duration
            /// </summary>
            public float Duration = 0.2f;
            /// <summary>
            /// The delay
            /// </summary>
            public float Delay;
            /// <summary>
            /// The is castle
            /// </summary>
            public bool IsCastle;
            /// <summary>
            /// The rook to
            /// </summary>
            public int RookFrom, RookTo;
            /// <summary>
            /// The rook piece
            /// </summary>
            public Piece RookPiece;
        }

        /// <summary>
        /// The anim duration
        /// </summary>
        private const float AnimDuration = 0.19f;

        /// <summary>
        /// The game configuration
        /// </summary>
        private readonly GameConfiguration _config = new GameConfiguration();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The move animation
        /// </summary>
        private readonly List<MoveAnimation> _animations = new List<MoveAnimation>();
        /// <summary>
        /// The chess move
        /// </summary>
        private readonly List<ChessMove> _selectedMoves = new List<ChessMove>();
        /// <summary>
        /// The chess move
        /// </summary>
        private readonly List<ChessMove> _promotionMoves = new List<ChessMove>();

        /// <summary>
        /// The time
        /// </summary>
        private float _time;
        /// <summary>
        /// The screen fade
        /// </summary>
        private float _screenFade;
        /// <summary>
        /// The mouse
        /// </summary>
        private float _mouseX, _mouseY;
        /// <summary>
        /// The mouse valid
        /// </summary>
        private bool _mouseValid;
        /// <summary>
        /// The left down
        /// </summary>
        private bool _leftPressed, _leftReleased, _leftDown;
        /// <summary>
        /// The empty
        /// </summary>
        private string _toastText = string.Empty;
        /// <summary>
        /// The toast timer
        /// </summary>
        private float _toastTimer;
        /// <summary>
        /// The block ui input
        /// </summary>
        private bool _blockUiInput;

        /// <summary>
        /// The main menu
        /// </summary>
        private ChessScreen _screen = ChessScreen.MainMenu;
        /// <summary>
        /// The play vs ai
        /// </summary>
        private GameSetupMode _setupMode = GameSetupMode.PlayVsAI;
        /// <summary>
        /// The white
        /// </summary>
        private PieceColor _setupColor = PieceColor.White;
        /// <summary>
        /// The normal
        /// </summary>
        private DifficultyLevel _setupDifficulty = DifficultyLevel.Normal;
        /// <summary>
        /// The setup time index
        /// </summary>
        private int _setupTimeIndex = 4;
        /// <summary>
        /// The custom minutes
        /// </summary>
        private int _customMinutes = 10;
        /// <summary>
        /// The custom increment
        /// </summary>
        private int _customIncrement = 0;
        /// <summary>
        /// The start fen
        /// </summary>
        private string _setupFen = FENManager.StartFen;
        /// <summary>
        /// The setup custom fen
        /// </summary>
        private bool _setupCustomFen;

        /// <summary>
        /// The match
        /// </summary>
        private ChessMatch _match;
        /// <summary>
        /// The paused
        /// </summary>
        private bool _paused;
        /// <summary>
        /// The result dismissed
        /// </summary>
        private bool _resultDismissed;
        /// <summary>
        /// The flip board
        /// </summary>
        private bool _flipBoard;
        /// <summary>
        /// The selected square
        /// </summary>
        private int _selectedSquare = -1;
        /// <summary>
        /// The dragging
        /// </summary>
        private bool _dragging;
        /// <summary>
        /// The drag origin
        /// </summary>
        private float _dragOriginX, _dragOriginY;
        /// <summary>
        /// The promotion to
        /// </summary>
        private int _promotionFrom = -1, _promotionTo = -1;

        /// <summary>
        /// The ai cts
        /// </summary>
        private CancellationTokenSource _aiCts;
        /// <summary>
        /// The ai task
        /// </summary>
        private Task<SearchResult> _aiTask;
        /// <summary>
        /// The empty
        /// </summary>
        private string _aiFen = string.Empty;
        /// <summary>
        /// The ai think time
        /// </summary>
        private float _aiThinkTime;
        /// <summary>
        /// The last clock tick second
        /// </summary>
        private int _lastClockTickSecond = -1;
        /// <summary>
        /// The ai thinking
        /// </summary>
        private bool _aiThinking;
        /// <summary>
        /// The last ai result
        /// </summary>
        private SearchResult _lastAiResult;
        /// <summary>
        /// The empty
        /// </summary>
        private string _lastAiFen = string.Empty;

        /// <summary>
        /// The analysis cts
        /// </summary>
        private CancellationTokenSource _analysisCts;
        /// <summary>
        /// The analysis task
        /// </summary>
        private Task<SearchResult> _analysisTask;
        /// <summary>
        /// The empty
        /// </summary>
        private string _analysisFen = string.Empty;
        /// <summary>
        /// The analysis result
        /// </summary>
        private SearchResult _analysisResult;
        /// <summary>
        /// The analysis running
        /// </summary>
        private bool _analysisRunning;
        /// <summary>
        /// The move analysis cts
        /// </summary>
        private CancellationTokenSource _moveAnalysisCts;
        /// <summary>
        /// The move analysis task
        /// </summary>
        private Task<MoveAnalysis> _moveAnalysisTask;
        /// <summary>
        /// The move analysis ply
        /// </summary>
        private int _moveAnalysisPly;

        /// <summary>
        /// The puzzle
        /// </summary>
        private PuzzleSession _puzzle;
        /// <summary>
        /// The puzzle index
        /// </summary>
        private int _puzzleIndex;
        /// <summary>
        /// The lesson mode
        /// </summary>
        private bool _lessonMode;
        /// <summary>
        /// The active lesson
        /// </summary>
        private TrainingLesson _activeLesson;
        /// <summary>
        /// The opening
        /// </summary>
        private OpeningDefinition _opening;

        /// <summary>
        /// The none
        /// </summary>
        private TextFocus _textFocus = TextFocus.None;
        /// <summary>
        /// The empty
        /// </summary>
        private string _textBuffer = string.Empty;
        /// <summary>
        /// The shift
        /// </summary>
        private bool _shift;
        /// <summary>
        /// The slider drag
        /// </summary>
        private SliderDrag _sliderDrag;
        /// <summary>
        /// The slider
        /// </summary>
        private float _sliderX = 62f, _sliderW = 456f;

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

        /// <summary>
        /// The start position
        /// </summary>
        private ChessPosition _editorPosition = ChessPosition.StartPosition();
        /// <summary>
        /// The white
        /// </summary>
        private Piece _editorBrush = new Piece(PieceType.Pawn, PieceColor.White);
        /// <summary>
        /// The editor erase
        /// </summary>
        private bool _editorErase;
        /// <summary>
        /// The empty
        /// </summary>
        private string _editorMessage = string.Empty;

        /// <summary>
        /// The analysis auto play
        /// </summary>
        private bool _analysisAutoPlay;
        /// <summary>
        /// The analysis auto timer
        /// </summary>
        private float _analysisAutoTimer;

        /// <summary>
        /// The preset time names
        /// </summary>
        private static readonly string[] PresetTimeNames =
        {
            "No clock", "Bullet 1+0", "Blitz 3+2", "Blitz 5+0", "Rapid 10+5", "Rapid 15+10", "Classical 30+0", "Custom"
        };
        /// <summary>
        /// The preset seconds
        /// </summary>
        private static readonly int[] PresetSeconds = { 0, 60, 180, 300, 600, 900, 1800, -1 };
        /// <summary>
        /// The preset increments
        /// </summary>
        private static readonly int[] PresetIncrements = { 0, 0, 2, 0, 5, 10, 0, -1 };

        /// <summary>
        /// The create theme
        /// </summary>
        private static readonly UiWidgetTheme Theme = CreateTheme();

        /// <summary>
        /// Gets the value of the configuration
        /// </summary>
        public GameConfiguration Configuration => _config;
        /// <summary>
        /// Gets the value of the match
        /// </summary>
        public ChessMatch Match => _match;
        /// <summary>
        /// Gets the value of the design width
        /// </summary>
        protected override float DesignWidth => 1280f;
        /// <summary>
        /// Gets the value of the design height
        /// </summary>
        protected override float DesignHeight => 720f;

        /// <summary>
        /// Initializes a new instance of the <see cref="GrandmasterDirector"/> class
        /// </summary>
        static GrandmasterDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>
        /// Creates the theme
        /// </summary>
        /// <returns>The ui widget theme</returns>
        private static UiWidgetTheme CreateTheme()
        {
            return new UiWidgetTheme
            {
                Shape = UiWidgetShape.CutCorner,
                PanelFill = new Color(15, 17, 26, 246),
                PanelRaised = new Color(24, 27, 40, 250),
                Border = new Color(88, 78, 64, 255),
                BorderBright = new Color(228, 178, 86, 255),
                Accent = new Color(228, 178, 86, 255),
                AccentSoft = new Color(92, 178, 226, 255),
                ButtonFill = new Color(25, 28, 42, 248),
                ButtonHover = new Color(42, 46, 66, 250),
                ButtonSelected = new Color(74, 58, 36, 252),
                ButtonDisabled = new Color(17, 18, 26, 230),
                Text = new Color(238, 236, 228, 255),
                MutedText = new Color(160, 158, 150, 255),
                SelectedText = new Color(255, 244, 214, 255),
                Track = new Color(8, 9, 14, 255),
                Positive = new Color(112, 214, 150, 255),
                Negative = new Color(230, 88, 92, 255)
            };
        }

        /// <summary>
        /// Ons the game start
        /// </summary>
        protected override void OnGameStart()
        {
            FENManager.TryParse(_setupFen, out _, out _);
            UpdateMusicTrack();
        }

        /// <summary>
        /// Ons the game exit
        /// </summary>
        protected override void OnGameExit()
        {
            CancelAi();
            CancelAnalysis();
            try { if (_musicReady) _music.Stop(); } catch (Exception) { }
        }

        /// <summary>
        /// Ts the text
        /// </summary>
        /// <param name="text">The text</param>
        /// <returns>The string</returns>
        private string T(string text) => SampleLocalization.Translate(text);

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
            if (string.IsNullOrEmpty(file) || _config.Settings.SfxVolume <= 0) return;
            try { PlaySound(file, Math.Max(4f, _config.Settings.SfxVolume * scale)); }
            catch (Exception) { }
        }

        /// <summary>
        /// Toasts the message
        /// </summary>
        /// <param name="message">The message</param>
        private void Toast(string message)
        {
            _toastText = message ?? string.Empty;
            _toastTimer = 3.0f;
        }

        /// <summary>
        /// Hovers the x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <returns>The bool</returns>
        private bool Hover(float x, float y, float w, float h)
        {
            return _mouseValid && _mouseX >= x && _mouseX <= x + w && _mouseY >= y && _mouseY <= y + h;
        }

        /// <summary>
        /// Updates the music track
        /// </summary>
        private void UpdateMusicTrack()
        {
            string wanted = string.Empty;
            if (_screen == ChessScreen.MainMenu || _screen == ChessScreen.PlaySetup || _screen == ChessScreen.Options ||
                _screen == ChessScreen.Statistics || _screen == ChessScreen.SavedGames || _screen == ChessScreen.Editor ||
                _screen == ChessScreen.Openings) wanted = "Audio/music_menu.wav";
            else if (_screen == ChessScreen.Puzzles || _screen == ChessScreen.Training) wanted = "Audio/music_train.wav";
            float target = Math.Max(0f, Math.Min(100f, _config.Settings.MusicVolume)) * 0.42f;
            try
            {
                if (wanted != _musicTrack)
                {
                    if (_musicReady) { _music.Stop(); _musicReady = false; }
                    _musicTrack = wanted;
                    _lastMusicVolume = -1f;
                    if (!string.IsNullOrEmpty(wanted) && target > 0.1f)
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
                else if (!_musicReady && !string.IsNullOrEmpty(wanted) && target > 0.1f)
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
        /// Updates the game using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            if (_toastTimer > 0f) _toastTimer = Math.Max(0f, _toastTimer - deltaTime);
            ReadPointer();
            UpdateMusicTrack();
            if (_screenFade > 0f) _screenFade = Math.Max(0f, _screenFade - deltaTime * 4.2f);
            UpdateAnimations(deltaTime);
            UpdateTextAndSlider();
            HandleBoardPress();

            if (_screen == ChessScreen.Game || _screen == ChessScreen.Puzzles || _screen == ChessScreen.Training ||
                _screen == ChessScreen.Analysis || _screen == ChessScreen.Openings)
            {
                if (_match != null && _screen == ChessScreen.Game && !_paused && !_match.IsFinished && _match.ViewingLivePosition && _promotionMoves.Count == 0)
                {
                    _match.Tick(deltaTime);
                    if (_match.IsFinished) HandleMatchFinished();
                    else if (_match.Clocks.Enabled)
                    {
                        double remaining = _match.Clocks.Remaining(_match.SideToMove);
                        if (remaining < 20000.0)
                        {
                            int second = (int)(remaining / 1000.0);
                            if (second != _lastClockTickSecond) { _lastClockTickSecond = second; Sfx("Audio/sfx_clock.wav", 0.5f); }
                        }
                        else _lastClockTickSecond = -1;
                    }
                }
                if (_match != null && _screen == ChessScreen.Game && _paused) { }
                PollAi(deltaTime);
                PollAnalysis();
                UpdateAnalysisAutoPlay(deltaTime);
            }
            else CancelAi();
            if (_animations.Count > 0 && _screen != ChessScreen.Game && _screen != ChessScreen.Puzzles && _screen != ChessScreen.Training &&
                _screen != ChessScreen.Analysis && _screen != ChessScreen.Openings)
                _animations.Clear();
        }

        /// <summary>
        /// Reads the pointer
        /// </summary>
        private void ReadPointer()
        {
            PointerState pointer = Context?.Pointer;
            _leftPressed = _leftReleased = false;
            _leftDown = false;
            if (pointer != null && pointer.HasData)
            {
                Vector2F logical = Viewport.ToLogical(pointer.X, pointer.Y);
                _mouseX = logical.X;
                _mouseY = logical.Y;
                _mouseValid = true;
                _leftPressed = pointer.WasPressed(PointerButton.Left);
                _leftReleased = pointer.WasReleased(PointerButton.Left);
                _leftDown = pointer.IsDown(PointerButton.Left);
            }
            else _mouseValid = false;
        }

        /// <summary>
        /// Updates the animations using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateAnimations(float deltaTime)
        {
            for (int i = _animations.Count - 1; i >= 0; i--)
            {
                MoveAnimation a = _animations[i];
                if (a.Delay > 0f) { a.Delay -= deltaTime; continue; }
                a.Elapsed += deltaTime;
                if (a.Elapsed >= a.Duration) _animations.RemoveAt(i);
            }
        }

        /// <summary>
        /// Updates the text and slider
        /// </summary>
        private void UpdateTextAndSlider()
        {
            if (_sliderDrag != SliderDrag.None)
            {
                if (!_leftDown) { _sliderDrag = SliderDrag.None; _config.Save(); }
                else
                {
                    float value = Math.Max(0f, Math.Min(1f, (_mouseX - _sliderX) / Math.Max(1f, _sliderW))) * 100f;
                    if (_sliderDrag == SliderDrag.Music) _config.Settings.MusicVolume = (int)Math.Round(value);
                    else _config.Settings.SfxVolume = (int)Math.Round(value);
                }
            }
        }

        /// <summary>
        /// Ons the game key held using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyHeld(ConsoleKey key) { }

        /// <summary>
        /// Ons the game key released using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyReleased(ConsoleKey key) { }

        /// <summary>
        /// Ons the game key pressed using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            if (_textFocus != TextFocus.None) { HandleTextKey(key); return; }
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
            if (_promotionMoves.Count > 0 && _screen == ChessScreen.Game)
            {
                PieceType promo;
                if (key == ConsoleKey.Q) promo = PieceType.Queen;
                else if (key == ConsoleKey.R) promo = PieceType.Rook;
                else if (key == ConsoleKey.B) promo = PieceType.Bishop;
                else if (key == ConsoleKey.N) promo = PieceType.Knight;
                else return;
                CompletePromotion(promo);
                return;
            }
            if (_screen == ChessScreen.Game || _screen == ChessScreen.Analysis || _screen == ChessScreen.Openings)
            {
                if (key == ConsoleKey.Escape)
                {
                    if (_selectedSquare >= 0) { ClearSelection(); return; }
                    if (_screen == ChessScreen.Game)
                    {
                        if (_match != null && _match.IsFinished) { GoToScreen(ChessScreen.MainMenu); return; }
                        _paused = !_paused;
                        if (_paused) CancelAi(); else StartAiIfNeeded();
                        return;
                    }
                    GoToScreen(ChessScreen.MainMenu);
                    return;
                }
                if (key == ConsoleKey.LeftArrow) JumpToPly((_match?.History.CurrentPly ?? 0) - 1);
                else if (key == ConsoleKey.RightArrow) JumpToPly((_match?.History.CurrentPly ?? 0) + 1);
                else if (key == ConsoleKey.F5 && _screen == ChessScreen.Game) SaveCurrentGame();
                else if (key == ConsoleKey.F && _match != null && _screen == ChessScreen.Game) OfferOrClaimDraw();
                else if (key == ConsoleKey.U && _match != null && _screen == ChessScreen.Game) UndoMove();
                return;
            }
            if (_screen == ChessScreen.Puzzles || _screen == ChessScreen.Training)
            {
                if (key == ConsoleKey.Escape) GoToScreen(ChessScreen.MainMenu);
                else if (key == ConsoleKey.H && _puzzle != null) ShowPuzzleHint();
                else if (key == ConsoleKey.R && _puzzle != null) RestartPuzzle();
                else if (key == ConsoleKey.N && _puzzle != null) NextPuzzle();
                return;
            }
            switch (_screen)
            {
                case ChessScreen.MainMenu:
                    if (key == ConsoleKey.Escape) Context?.Exit();
                    break;
                case ChessScreen.PlaySetup:
                    if (key == ConsoleKey.Escape || key == ConsoleKey.Enter) { if (key == ConsoleKey.Enter) StartSetupGame(); else GoToScreen(ChessScreen.MainMenu); }
                    break;
                case ChessScreen.Statistics:
                case ChessScreen.Options:
                case ChessScreen.SavedGames:
                    if (key == ConsoleKey.Escape) { _config.Save(); GoToScreen(ChessScreen.MainMenu); }
                    break;
                case ChessScreen.Editor:
                    if (key == ConsoleKey.Escape) GoToScreen(ChessScreen.MainMenu);
                    break;
                case ChessScreen.Openings:
                    if (key == ConsoleKey.Escape) GoToScreen(ChessScreen.MainMenu);
                    break;
            }
        }

        /// <summary>
        /// Goes the to screen using the specified screen
        /// </summary>
        /// <param name="screen">The screen</param>
        private void GoToScreen(ChessScreen screen)
        {
            CancelAi();
            CancelAnalysis();
            _paused = false;
            if (screen != ChessScreen.Openings && screen != ChessScreen.Game && screen != ChessScreen.Analysis && screen != ChessScreen.Puzzles && screen != ChessScreen.Training)
                _match = null;
            if (screen != ChessScreen.Puzzles && screen != ChessScreen.Training) { _puzzle = null; _lessonMode = false; _activeLesson = null; }
            if (screen != ChessScreen.Editor) _textFocus = TextFocus.None;
            ClearSelection();
            _promotionMoves.Clear();
            _animations.Clear();
            _analysisAutoPlay = false;
            _screen = screen;
            _screenFade = 1f;
            _resultDismissed = false;
            UpdateMusicTrack();
        }

        /// <summary>
        /// Starts the setup using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        private void StartSetup(GameSetupMode mode)
        {
            _setupMode = mode;
            _setupDifficulty = _config.Settings.DefaultDifficulty;
            _setupFen = FENManager.StartFen;
            _setupCustomFen = false;
            _setupColor = PieceColor.White;
            _setupTimeIndex = mode == GameSetupMode.AnalysisBoard ? 0 : 4;
            GoToScreen(ChessScreen.PlaySetup);
        }

        /// <summary>
        /// Selecteds the time control
        /// </summary>
        /// <returns>The time control</returns>
        private TimeControl SelectedTimeControl()
        {
            int idx = Math.Max(0, Math.Min(PresetTimeNames.Length - 1, _setupTimeIndex));
            if (idx == PresetTimeNames.Length - 1)
            {
                int seconds = Math.Max(1, Math.Min(180, _customMinutes)) * 60;
                int inc = Math.Max(0, Math.Min(60, _customIncrement));
                return TimeControl.Preset(TimeControlKind.Custom, "Custom " + _customMinutes + "+" + _customIncrement, seconds, inc);
            }
            int sec = PresetSeconds[idx];
            if (sec <= 0) return TimeControl.None();
            TimeControlKind kind;
            if (sec <= 60) kind = TimeControlKind.Bullet;
            else if (sec <= 300) kind = TimeControlKind.Blitz;
            else if (sec <= 900) kind = TimeControlKind.Rapid;
            else kind = TimeControlKind.Classical;
            return TimeControl.Preset(kind, PresetTimeNames[idx], sec, PresetIncrements[idx]);
        }

        /// <summary>
        /// Starts the setup game
        /// </summary>
        private void StartSetupGame()
        {
            if (_textFocus == TextFocus.SetupFen && !string.IsNullOrWhiteSpace(_textBuffer))
            {
                if (FENManager.TryParse(_textBuffer, out ChessPosition typed, out string typedError))
                { _setupFen = FENManager.ToFen(typed); _setupCustomFen = true; _textFocus = TextFocus.None; }
                else { Toast("Invalid FEN: " + typedError); return; }
            }
            string fen = _setupCustomFen ? _setupFen : FENManager.StartFen;
            if (!FENManager.TryParse(fen, out _, out string error))
            {
                Toast("Invalid FEN: " + error);
                return;
            }
            StartNewMatch(_setupMode, _setupColor, _setupDifficulty, SelectedTimeControl(), fen, null, null);
        }

        /// <summary>
        /// Starts the new match using the specified setup
        /// </summary>
        /// <param name="setup">The setup</param>
        /// <param name="color">The color</param>
        /// <param name="difficulty">The difficulty</param>
        /// <param name="timeControl">The time control</param>
        /// <param name="fen">The fen</param>
        /// <param name="whiteName">The white name</param>
        /// <param name="blackName">The black name</param>
        private void StartNewMatch(GameSetupMode setup, PieceColor color, DifficultyLevel difficulty, TimeControl timeControl, string fen, string whiteName, string blackName)
        {
            CancelAi();
            CancelAnalysis();
            PieceColor randomColor = color;
            if (color == PieceColor.None) randomColor = ((int)(_time * 1000) & 1) == 0 ? PieceColor.White : PieceColor.Black;
            GameMode mode = setup == GameSetupMode.PlayVsAI ? GameMode.VsAI
                : setup == GameSetupMode.LocalTwoPlayers ? GameMode.Local
                : setup == GameSetupMode.AnalysisBoard ? GameMode.Analysis : GameMode.FreePlay;
            TimeControl tc = mode == GameMode.Analysis ? TimeControl.None() : timeControl;
            _match = ChessMatch.Create(mode, randomColor, difficulty, tc, whiteName, blackName, fen);
            _textFocus = TextFocus.None;
            _shift = false;
            _flipBoard = mode == GameMode.VsAI && randomColor == PieceColor.Black;
            _paused = false;
            _resultDismissed = false;
            _animations.Clear();
            ClearSelection();
            _promotionMoves.Clear();
            _lastAiResult = null;
            _analysisResult = null;
            _analysisFen = string.Empty;
            _lastClockTickSecond = -1;
            _screen = setup == GameSetupMode.AnalysisBoard ? ChessScreen.Analysis : ChessScreen.Game;
            _screenFade = 1f;
            UpdateMusicTrack();
            StartAiIfNeeded();
            if (_screen == ChessScreen.Analysis) ScheduleAnalysis();
        }

        /// <summary>
        /// Restarts the match
        /// </summary>
        private void RestartMatch()
        {
            if (_match == null) return;
            MatchSetupSnapshot snap = new MatchSetupSnapshot(_match);
            if (_screen == ChessScreen.Game && _match.Mode == GameMode.VsAI)
            {
                bool originalFlip = _flipBoard;
                StartNewMatch(GameSetupMode.PlayVsAI, _match.HumanColor, _match.Difficulty, _match.TimeControlConfig, _match.InitialFen, null, null);
                _flipBoard = originalFlip;
            }
            else if (_match.Mode == GameMode.Local)
                StartNewMatch(GameSetupMode.LocalTwoPlayers, PieceColor.White, _match.Difficulty, _match.TimeControlConfig, _match.InitialFen, null, null);
            else if (_match.Mode == GameMode.FreePlay)
                StartNewMatch(GameSetupMode.FreePlay, PieceColor.White, _match.Difficulty, TimeControl.None(), _match.InitialFen, null, null);
            else if (_match.Mode == GameMode.Analysis)
                StartNewMatch(GameSetupMode.AnalysisBoard, PieceColor.White, _match.Difficulty, TimeControl.None(), _match.InitialFen, null, null);
            else if (_match.Mode == GameMode.Opening && _opening != null)
                StartOpening(_opening, 0);
        }

        /// <summary>
        /// The match setup snapshot class
        /// </summary>
        private sealed class MatchSetupSnapshot
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="MatchSetupSnapshot"/> class
            /// </summary>
            /// <param name="m">The </param>
            public MatchSetupSnapshot(ChessMatch m) { }
        }

        /// <summary>
        /// Clears the selection
        /// </summary>
        private void ClearSelection()
        {
            _selectedSquare = -1;
            _selectedMoves.Clear();
            _dragging = false;
        }

        /// <summary>
        /// Points the to square using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The int</returns>
        private int PointToSquare(float x, float y)
        {
            if (x < BoardX || y < BoardY || x >= BoardX + BoardSize || y >= BoardY + BoardSize) return -1;
            int col = (int)((x - BoardX) / Cell);
            int row = (int)((y - BoardY) / Cell);
            col = Math.Max(0, Math.Min(7, col));
            row = Math.Max(0, Math.Min(7, row));
            if (_flipBoard) { col = 7 - col; row = 7 - row; }
            return row * 8 + col;
        }

        /// <summary>
        /// Cans the interact with board
        /// </summary>
        /// <returns>The bool</returns>
        private bool CanInteractWithBoard()
        {
            if (_match == null || _paused || _match.IsFinished) return false;
            bool branching = _match.Mode == GameMode.Analysis || _match.Mode == GameMode.FreePlay || _match.Mode == GameMode.Opening;
            if (!_match.ViewingLivePosition && !branching) return false;
            if (_screen == ChessScreen.Puzzles || _screen == ChessScreen.Training)
                return _puzzle != null && !_puzzle.Solved && !_puzzle.Failed && !_puzzle.Match.IsFinished;
            if (_screen == ChessScreen.Game) return _match.IsHumanTurn && !_aiThinking && _promotionMoves.Count == 0;
            if (_screen == ChessScreen.Analysis || _screen == ChessScreen.Openings) return _promotionMoves.Count == 0;
            return false;
        }

        /// <summary>
        /// Selects the square using the specified square
        /// </summary>
        /// <param name="square">The square</param>
        private void SelectSquare(int square)
        {
            _selectedSquare = square;
            _selectedMoves.Clear();
            List<ChessMove> legal = _match.LegalMovesFrom(square);
            _selectedMoves.AddRange(legal);
            _dragging = legal.Count > 0;
            _dragOriginX = _mouseX;
            _dragOriginY = _mouseY;
            Sfx("Audio/sfx_select.wav", 0.55f);
        }

        /// <summary>
        /// Handles the board press
        /// </summary>
        private void HandleBoardPress()
        {
            if (_leftPressed && _mouseValid && _mouseX >= BoardX && _mouseX <= BoardX + BoardSize && _mouseY >= BoardY && _mouseY <= BoardY + BoardSize)
            {
                int sq = PointToSquare(_mouseX, _mouseY);
                if (sq < 0) return;
                if (_screen == ChessScreen.Editor)
                {
                    _leftPressed = false;
                    HandleEditorClick(sq);
                    return;
                }
                if (!CanInteractWithBoard()) return;
                _leftPressed = false;
                Piece targetPiece = _match.Position.Get(sq);
                if (_selectedSquare >= 0)
                {
                    ChessMove targetMove = default(ChessMove);
                    bool found = false;
                    for (int i = 0; i < _selectedMoves.Count; i++)
                        if (_selectedMoves[i].To == sq) { targetMove = _selectedMoves[i]; found = true; break; }
                    if (found)
                    {
                        AttemptMoveTo(targetMove);
                        return;
                    }
                    if (targetPiece.Color == _match.SideToMove && !targetPiece.IsNone)
                    {
                        SelectSquare(sq);
                        return;
                    }
                    ClearSelection();
                    Sfx("Audio/sfx_toggle.wav", 0.4f);
                    return;
                }
                if (!targetPiece.IsNone && targetPiece.Color == _match.SideToMove)
                    SelectSquare(sq);
            }
            else if (_leftReleased && _dragging && CanInteractWithBoard())
            {
                int sq = PointToSquare(_mouseX, _mouseY);
                if (sq >= 0 && sq != _selectedSquare)
                {
                    for (int i = 0; i < _selectedMoves.Count; i++)
                    {
                        if (_selectedMoves[i].To == sq)
                        {
                            _dragging = false;
                            AttemptMoveTo(_selectedMoves[i]);
                            return;
                        }
                    }
                }
                _dragging = false;
            }
        }

        /// <summary>
        /// Attempts the move to using the specified move
        /// </summary>
        /// <param name="move">The move</param>
        private void AttemptMoveTo(ChessMove move)
        {
            if (_match == null) return;
            if (move.IsPromotion)
            {
                List<ChessMove> promos = new List<ChessMove>();
                for (int i = 0; i < _selectedMoves.Count; i++)
                    if (_selectedMoves[i].From == move.From && _selectedMoves[i].To == move.To && _selectedMoves[i].IsPromotion)
                        promos.Add(_selectedMoves[i]);
                if (promos.Count > 1)
                {
                    if (_config.Settings.AutoPromoteQueen)
                    {
                        for (int i = 0; i < promos.Count; i++)
                            if (promos[i].Promotion == PieceType.Queen) { ExecutePlayerMove(promos[i]); return; }
                    }
                    _promotionMoves.Clear();
                    _promotionMoves.AddRange(promos);
                    _promotionFrom = move.From;
                    _promotionTo = move.To;
                    _dragging = false;
                    return;
                }
            }
            ExecutePlayerMove(move);
        }

        /// <summary>
        /// Completes the promotion using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        private void CompletePromotion(PieceType type)
        {
            if (_promotionMoves.Count == 0) return;
            ChessMove chosen = default(ChessMove);
            bool found = false;
            for (int i = 0; i < _promotionMoves.Count; i++)
                if (_promotionMoves[i].Promotion == type) { chosen = _promotionMoves[i]; found = true; break; }
            _promotionMoves.Clear();
            if (found) ExecutePlayerMove(chosen);
        }

        /// <summary>
        /// Executes the player move using the specified move
        /// </summary>
        /// <param name="move">The move</param>
        private void ExecutePlayerMove(ChessMove move)
        {
            if (_match == null) return;
            if (_screen == ChessScreen.Puzzles || _screen == ChessScreen.Training)
            {
                ExecutePuzzleMove(move);
                return;
            }
            ExecuteMoveInternal(move, false);
        }

        /// <summary>
        /// Executes the puzzle move using the specified move
        /// </summary>
        /// <param name="move">The move</param>
        private void ExecutePuzzleMove(ChessMove move)
        {
            if (_puzzle == null) return;
            int beforeCount = _puzzle.Match.History.Records.Count;
            bool legal = _puzzle.Match.IsLegal(move);
            bool correct = _puzzle.TryMove(move);
            if (!legal) { Sfx("Audio/sfx_illegal.wav", 0.7f); ClearSelection(); return; }
            AnimateNewRecords(_puzzle.Match, beforeCount, 0f);
            ClearSelection();
            if (_puzzle.Solved)
            {
                Sfx("Audio/sfx_victory.wav", 0.85f);
                if (_screen == ChessScreen.Training && _lessonMode && _activeLesson != null)
                    _config.RecordPuzzleSession(_puzzle, true, _activeLesson);
                else _config.RecordPuzzleSession(_puzzle, false, null);
            }
            else if (_puzzle.Failed) Sfx("Audio/sfx_illegal.wav", 0.8f);
            else Sfx("Audio/sfx_move.wav", 0.75f);
        }

        /// <summary>
        /// Executes the move internal using the specified move
        /// </summary>
        /// <param name="move">The move</param>
        /// <param name="fromAi">The from ai</param>
        private void ExecuteMoveInternal(ChessMove move, bool fromAi)
        {
            if (_match == null) return;
            Piece moved = _match.Position.Get(move.From);
            Piece captured = move.IsEnPassant
                ? _match.Position.Get(moved.Color == PieceColor.White ? move.To + 8 : move.To - 8)
                : _match.Position.Get(move.To);
            int beforeCount = _match.History.Records.Count;
            if (!_match.TryMakeMove(move, fromAi))
            {
                if (!fromAi) Sfx("Audio/sfx_illegal.wav", 0.6f);
                return;
            }
            ClearSelection();
            _promotionMoves.Clear();
            AnimateNewRecords(_match, beforeCount, 0f);
            MoveRecord last = _match.History.Records[_match.History.TotalPlies - 1];
            if (last.IsCheckmate) Sfx("Audio/sfx_checkmate.wav", 0.95f);
            else if (last.IsCheck) Sfx("Audio/sfx_check.wav", 0.85f);
            else if (last.IsCastle) Sfx("Audio/sfx_castle.wav", 0.85f);
            else if (last.IsPromotion) Sfx("Audio/sfx_promote.wav", 0.9f);
            else if (last.CapturedType != PieceType.None) Sfx("Audio/sfx_capture.wav", 0.85f);
            else Sfx("Audio/sfx_move.wav", 0.8f);

            if (_match.IsFinished) HandleMatchFinished();
            else
            {
                StartAiIfNeeded();
                if (_screen == ChessScreen.Analysis) ScheduleAnalysis();
            }
        }

        /// <summary>
        /// Animates the new records using the specified match
        /// </summary>
        /// <param name="match">The match</param>
        /// <param name="fromIndex">The from index</param>
        /// <param name="initialDelay">The initial delay</param>
        private void AnimateNewRecords(ChessMatch match, int fromIndex, float initialDelay)
        {
            if (match == null) return;
            bool animate = _config.Settings.Animations;
            for (int i = fromIndex; i < match.History.Records.Count; i++)
            {
                MoveRecord rec = match.History.Records[i];
                if (!animate) continue;
                AddAnimation(rec, initialDelay + (i - fromIndex) * AnimDuration);
            }
        }

        /// <summary>
        /// Adds the animation using the specified rec
        /// </summary>
        /// <param name="rec">The rec</param>
        /// <param name="delay">The delay</param>
        private void AddAnimation(MoveRecord rec, float delay)
        {
            Piece moved = rec.MovedColor == PieceColor.None ? Piece.None : new Piece(rec.MovedType, rec.MovedColor);
            Piece captured = rec.CapturedType == PieceType.None ? Piece.None : new Piece(rec.CapturedType, rec.MovedColor == PieceColor.White ? PieceColor.Black : PieceColor.White);
            int capturedSquare = rec.Move.IsEnPassant
                ? (rec.MovedColor == PieceColor.White ? rec.Move.To + 8 : rec.Move.To - 8)
                : rec.Move.To;
            MoveAnimation anim = new MoveAnimation
            {
                Move = rec.Move, Moved = moved, Captured = captured, CapturedSquare = capturedSquare,
                Duration = AnimDuration, Delay = delay
            };
            if (rec.IsCastle)
            {
                anim.IsCastle = true;
                bool kingside = (rec.Move.Flags & MoveFlags.CastleKingSide) != 0;
                if (rec.MovedColor == PieceColor.White)
                {
                    anim.RookFrom = kingside ? 63 : 56;
                    anim.RookTo = kingside ? 61 : 59;
                }
                else
                {
                    anim.RookFrom = kingside ? 7 : 0;
                    anim.RookTo = kingside ? 5 : 3;
                }
                anim.RookPiece = new Piece(PieceType.Rook, rec.MovedColor);
            }
            _animations.Add(anim);
        }

        /// <summary>
        /// Handles the match finished
        /// </summary>
        private void HandleMatchFinished()
        {
            if (_match == null || _match.Outcome == null) return;
            CancelAi();
            CancelAnalysis();
            _selectedSquare = -1; _selectedMoves.Clear();
            GameOutcome outcome = _match.Outcome;
            if (_match.Mode == GameMode.VsAI || _match.Mode == GameMode.Local || _match.Mode == GameMode.FreePlay)
            {
                List<string> unlocked = _config.RecordFinishedMatch(_match);
                if (unlocked.Count > 0)
                {
                    string names = string.Empty;
                    for (int i = 0; i < unlocked.Count; i++)
                    {
                        AchievementDefinition def = Array.Find(SaveManager.Achievements, a => a.Id == unlocked[i]);
                        if (def != null) names += (names.Length > 0 ? ", " : string.Empty) + def.Title;
                    }
                    if (names.Length > 0) Toast("Achievement unlocked: " + names);
                }
            }
            bool playerLost = _match.Mode == GameMode.VsAI && !outcome.PlayerWon && outcome.Result != GameResultKind.Draw;
            Sfx(playerLost ? "Audio/sfx_defeat.wav" : "Audio/sfx_victory.wav", 0.9f);
        }

        /// <summary>
        /// Starts the ai if needed
        /// </summary>
        private void StartAiIfNeeded()
        {
            if (_match == null || _aiTask != null || _screen != ChessScreen.Game || _paused) return;
            if (_match.Mode != GameMode.VsAI || _match.IsFinished || !_match.ViewingLivePosition) return;
            if (_match.Position.SideToMove == _match.HumanColor) return;
            ChessPosition snapshot = _match.Position.Clone();
            _aiFen = _match.Fen;
            _aiCts = new CancellationTokenSource();
            _aiThinkTime = 0f;
            _aiThinking = true;
            DifficultyLevel level = _match.Difficulty;
            CancellationToken token = _aiCts.Token;
            _aiTask = Task.Run(() => ChessEngine.FindBestMove(snapshot, level, 0, token), token);
        }

        /// <summary>
        /// Polls the ai using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void PollAi(float deltaTime)
        {
            if (_aiThinking) _aiThinkTime += deltaTime;
            if (_aiTask == null) return;
            if (!_aiTask.IsCompleted) return;
            Task<SearchResult> task = _aiTask;
            _aiTask = null;
            _aiThinking = false;
            SearchResult result = null;
            try { result = task.GetAwaiter().GetResult(); }
            catch (OperationCanceledException) { }
            catch (Exception) { }
            _lastAiResult = result;
            _lastAiFen = _aiFen;
            if (result == null || _match == null || _screen != ChessScreen.Game || _paused || _match.IsFinished) return;
            if (_match.Fen != _aiFen || !_match.IsAiTurn || !_match.ViewingLivePosition) return;
            if (!_match.IsLegal(result.BestMove)) return;
            ExecuteMoveInternal(result.BestMove, true);
        }

        /// <summary>
        /// Cancels the ai
        /// </summary>
        private void CancelAi()
        {
            try { _aiCts?.Cancel(); } catch (Exception) { }
            _aiCts = null;
            _aiTask = null;
            _aiThinking = false;
        }

        /// <summary>
        /// Schedules the analysis
        /// </summary>
        private void ScheduleAnalysis()
        {
            if (_screen != ChessScreen.Analysis || _match == null) return;
            if (_paused) return;
            string fen = _match.Fen;
            if (fen == _analysisFen && (_analysisTask != null || _analysisResult != null)) return;
            CancelAnalysis();
            _analysisFen = fen;
            _analysisResult = null;
            _analysisRunning = true;
            ChessPosition snapshot = _match.Position.Clone();
            _analysisCts = new CancellationTokenSource();
            CancellationToken token = _analysisCts.Token;
            _analysisTask = Task.Run(() => ChessEngine.FindBestMove(snapshot, DifficultyLevel.Hard, 280, token), token);
        }

        /// <summary>
        /// Polls the analysis
        /// </summary>
        private void PollAnalysis()
        {
            if (_analysisTask != null && _analysisTask.IsCompleted)
            {
                Task<SearchResult> task = _analysisTask;
                _analysisTask = null;
                _analysisRunning = false;
                try { _analysisResult = task.GetAwaiter().GetResult(); }
                catch (Exception) { _analysisResult = null; }
            }
            if (_moveAnalysisTask != null && _moveAnalysisTask.IsCompleted)
            {
                Task<MoveAnalysis> task = _moveAnalysisTask;
                _moveAnalysisTask = null;
                try
                {
                    MoveAnalysis analysis = task.GetAwaiter().GetResult();
                    if (_match != null && _moveAnalysisPly >= 1 && _moveAnalysisPly <= _match.History.TotalPlies)
                        _match.History.Records[_moveAnalysisPly - 1].Analysis = analysis;
                }
                catch (Exception) { }
            }
        }

        /// <summary>
        /// Cancels the analysis
        /// </summary>
        private void CancelAnalysis()
        {
            try { _analysisCts?.Cancel(); _moveAnalysisCts?.Cancel(); } catch (Exception) { }
            _analysisCts = null;
            _analysisTask = null;
            _moveAnalysisCts = null;
            _moveAnalysisTask = null;
            _analysisRunning = false;
        }

        /// <summary>
        /// Schedules the move analysis using the specified ply
        /// </summary>
        /// <param name="ply">The ply</param>
        private void ScheduleMoveAnalysis(int ply)
        {
            if (_match == null || ply < 1 || ply > _match.History.TotalPlies) return;
            if (_moveAnalysisTask != null) return;
            MoveRecord rec = _match.History.Records[ply - 1];
            if (rec.Analysis != null) return;
            if (!FENManager.TryParse(rec.FenBefore, out ChessPosition before, out _)) return;
            ChessMove move = rec.Move;
            _moveAnalysisPly = ply;
            _moveAnalysisCts = new CancellationTokenSource();
            CancellationToken token = _moveAnalysisCts.Token;
            _moveAnalysisTask = Task.Run(() => ChessEngine.AnalyzeMove(before, move, 90), token);
        }

        /// <summary>
        /// Updates the analysis auto play using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateAnalysisAutoPlay(float deltaTime)
        {
            if (!_analysisAutoPlay || _match == null || _screen != ChessScreen.Analysis) return;
            _analysisAutoTimer += deltaTime;
            if (_analysisAutoTimer >= 0.75f)
            {
                _analysisAutoTimer = 0f;
                if (_match.History.CurrentPly >= _match.History.TotalPlies) { _analysisAutoPlay = false; return; }
                int next = _match.History.CurrentPly + 1;
                JumpToPly(next);
                _analysisAutoPlay = true;
                _analysisAutoTimer = 0f;
            }
        }

        /// <summary>
        /// Jumps the to ply using the specified ply
        /// </summary>
        /// <param name="ply">The ply</param>
        private void JumpToPly(int ply)
        {
            if (_match == null) return;
            if (_screen == ChessScreen.Puzzles || _screen == ChessScreen.Training) return;
            if (_match.JumpToPly(ply))
            {
                _resultDismissed = false;
                ClearSelection();
                _promotionMoves.Clear();
                _animations.Clear();
                _analysisAutoPlay = false;
                StartAiIfNeeded();
                if (_screen == ChessScreen.Analysis) ScheduleAnalysis();
            }
        }

        /// <summary>
        /// Undoes the move
        /// </summary>
        private void UndoMove()
        {
            if (_match == null || _screen == ChessScreen.Puzzles || _screen == ChessScreen.Training) return;
            if (_match.Mode == GameMode.Analysis || _match.Mode == GameMode.FreePlay || _match.Mode == GameMode.Opening)
            {
                if (_match.UndoLast()) { ClearSelection(); _promotionMoves.Clear(); _animations.Clear(); if (_screen == ChessScreen.Analysis) ScheduleAnalysis(); }
                return;
            }
            if (_match.IsFinished)
            {
                Toast("Finish or restart the game to continue after the result.");
                return;
            }
            int target = _match.History.CurrentPly - 1;
            if (target < 0) return;
            if (_match.Mode == GameMode.VsAI)
            {
                if (!_match.JumpToPly(target)) return;
                if (_match.Position.SideToMove != _match.HumanColor && target > 0) _match.JumpToPly(target - 1);
                else if (_match.Position.SideToMove != _match.HumanColor) _match.JumpToPly(0);
            }
            else _match.JumpToPly(target);
            CancelAi();
            ClearSelection();
            _promotionMoves.Clear();
            _animations.Clear();
            StartAiIfNeeded();
        }

        /// <summary>
        /// Resigns the game
        /// </summary>
        private void ResignGame()
        {
            if (_match == null || _match.IsFinished) return;
            if (_screen != ChessScreen.Game) return;
            PieceColor resigning = _match.Mode == GameMode.VsAI ? _match.HumanColor : _match.SideToMove;
            _match.Resign(resigning);
            HandleMatchFinished();
        }

        /// <summary>
        /// Offers the or claim draw
        /// </summary>
        private void OfferOrClaimDraw()
        {
            if (_match == null || _match.IsFinished || _screen != ChessScreen.Game) return;
            if (_match.ClaimDraw()) { HandleMatchFinished(); return; }
            if (_match.Mode == GameMode.VsAI)
            {
                int whiteEval = Evaluation.EvaluateWhite(_match.Position);
                PieceColor aiColor = _match.HumanColor == PieceColor.White ? PieceColor.Black : PieceColor.White;
                int aiEval = aiColor == PieceColor.White ? whiteEval : -whiteEval;
                if (aiEval <= 60)
                {
                    _match.AgreeDraw();
                    HandleMatchFinished();
                    Toast("The engine accepts the draw.");
                }
                else
                {
                    Sfx("Audio/sfx_illegal.wav", 0.5f);
                    Toast("The engine declines the draw offer.");
                }
                return;
            }
            if (_match.Mode == GameMode.Local || _match.Mode == GameMode.FreePlay)
            {
                _match.AgreeDraw();
                HandleMatchFinished();
            }
        }

        /// <summary>
        /// Saves the current game
        /// </summary>
        private void SaveCurrentGame()
        {
            if (_match == null || _match.IsFinished || _match.Mode == GameMode.Analysis || _match.Mode == GameMode.Opening ||
                _match.Mode == GameMode.Puzzle || _match.Mode == GameMode.Training)
            {
                Toast("Only ongoing playable games can be saved.");
                return;
            }
            if (!_match.ViewingLivePosition)
            {
                Toast("Return to the live position before saving.");
                return;
            }
            SavedGame saved = _config.SaveMatch(_match);
            if (saved != null) Toast("Game saved: " + saved.Name);
            else Toast("Save failed: " + _config.LastError);
        }

        /// <summary>
        /// Exports the current using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The bool</returns>
        private bool ExportCurrent(string kind)
        {
            if (_match == null) return false;
            string content;
            string extension;
            if (kind == "pgn") { content = _match.ExportPgn(); extension = ".pgn"; }
            else { content = _match.Fen; extension = ".fen"; }
            string name = "grandmaster_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + extension;
            if (SaveManager.ExportText(_config.Directory, name, content, out string path, out string error))
            {
                Toast("Exported " + Path.GetFileName(path));
                return true;
            }
            Toast("Export failed: " + error);
            return false;
        }

        /// <summary>
        /// Loads the saved game using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        private void LoadSavedGame(string id)
        {
            if (!_config.LoadSaved(id, out ChessMatch match))
            {
                Toast("Load failed: " + _config.LastError);
                return;
            }
            CancelAi(); CancelAnalysis();
            _match = match;
            _textFocus = TextFocus.None;
            _shift = false;
            _paused = false;
            _resultDismissed = false;
            _flipBoard = match.Mode == GameMode.VsAI && match.HumanColor == PieceColor.Black;
            _selectedSquare = -1; _selectedMoves.Clear(); _promotionMoves.Clear(); _animations.Clear();
            _screen = ChessScreen.Game;
            _screenFade = 1f;
            UpdateMusicTrack();
            StartAiIfNeeded();
            Toast("Game loaded.");
        }

        /// <summary>
        /// Starts the puzzle using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <param name="lessonMode">The lesson mode</param>
        private void StartPuzzle(int index, bool lessonMode)
        {
            CancelAi(); CancelAnalysis();
            _lessonMode = lessonMode;
            if (lessonMode)
            {
                IReadOnlyList<TrainingLesson> lessons = TrainingManager.All;
                _puzzleIndex = Math.Max(0, Math.Min(lessons.Count - 1, index));
                _activeLesson = lessons[_puzzleIndex];
                _puzzle = new PuzzleSession(_activeLesson.Exercise);
            }
            else
            {
                IReadOnlyList<PuzzleDefinition> puzzles = PuzzleManager.All;
                _puzzleIndex = Math.Max(0, Math.Min(puzzles.Count - 1, index));
                _activeLesson = null;
                _puzzle = new PuzzleSession(puzzles[_puzzleIndex]);
            }
            _match = _puzzle.Match;
            _textFocus = TextFocus.None;
            _shift = false;
            _paused = false;
            _resultDismissed = false;
            _flipBoard = _match.SideToMove == PieceColor.Black;
            _selectedSquare = -1; _selectedMoves.Clear(); _promotionMoves.Clear(); _animations.Clear();
            _screen = lessonMode ? ChessScreen.Training : ChessScreen.Puzzles;
            _screenFade = 1f;
            UpdateMusicTrack();
        }

        /// <summary>
        /// Restarts the puzzle
        /// </summary>
        private void RestartPuzzle()
        {
            if (_puzzle == null) return;
            _puzzle.Restart();
            _match = _puzzle.Match;
            _flipBoard = _match.SideToMove == PieceColor.Black;
            ClearSelection(); _promotionMoves.Clear(); _animations.Clear();
        }

        /// <summary>
        /// Nexts the puzzle
        /// </summary>
        private void NextPuzzle()
        {
            if (_lessonMode) StartPuzzle((_puzzleIndex + 1) % TrainingManager.All.Count, true);
            else StartPuzzle((_puzzleIndex + 1) % PuzzleManager.All.Count, false);
        }

        /// <summary>
        /// Shows the puzzle hint
        /// </summary>
        private void ShowPuzzleHint()
        {
            if (_puzzle == null) return;
            if (_puzzle.Solved || _puzzle.Failed) { Toast(_puzzle.Feedback); return; }
            Toast(_puzzle.Hint());
            Sfx("Audio/sfx_toggle.wav", 0.55f);
        }

        /// <summary>
        /// Starts the opening using the specified opening
        /// </summary>
        /// <param name="opening">The opening</param>
        /// <param name="initialPlies">The initial plies</param>
        private void StartOpening(OpeningDefinition opening, int initialPlies)
        {
            CancelAi(); CancelAnalysis();
            _opening = opening ?? OpeningManager.All[0];
            _match = OpeningManager.CreateExplorer(_opening, initialPlies);
            _textFocus = TextFocus.None;
            _shift = false;
            _paused = false;
            _resultDismissed = false;
            _flipBoard = false;
            _selectedSquare = -1; _selectedMoves.Clear(); _promotionMoves.Clear(); _animations.Clear();
            _screen = ChessScreen.Openings;
            _screenFade = 1f;
            UpdateMusicTrack();
        }

        /// <summary>
        /// Openings the step using the specified direction
        /// </summary>
        /// <param name="direction">The direction</param>
        private void OpeningStep(int direction)
        {
            if (_match == null || _opening == null) return;
            int current = _match.History.CurrentPly;
            if (direction > 0)
            {
                if (current < _opening.MovesSan.Count && current == _match.History.TotalPlies)
                {
                    if (PGNManager.TryParseSan(_match.Position, _opening.MovesSan[current], out ChessMove move))
                        ExecuteMoveInternal(move, false);
                }
                else if (current < _match.History.TotalPlies) JumpToPly(current + 1);
            }
            else JumpToPly(current - 1);
        }

        /// <summary>
        /// Opens the import screen
        /// </summary>
        private void OpenImportScreen()
        {
            GoToScreen(ChessScreen.SavedGames);
            _textBuffer = string.Empty;
            _textFocus = TextFocus.None;
        }

        /// <summary>
        /// Imports the from text using the specified pgn
        /// </summary>
        /// <param name="pgn">The pgn</param>
        private void ImportFromText(bool pgn)
        {
            string text = _textBuffer ?? string.Empty;
            if (!pgn)
            {
                if (!FENManager.TryParse(text, out ChessPosition pos, out string fenError))
                {
                    Toast("Invalid FEN: " + fenError);
                    return;
                }
                StartNewMatch(GameSetupMode.AnalysisBoard, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), FENManager.ToFen(pos), null, null);
                Toast("FEN imported into Analysis.");
                return;
            }
            if (!PGNManager.TryImport(text, out PgnGame game, out string error))
            {
                Toast("Invalid PGN: " + error);
                return;
            }
            StartNewMatch(GameSetupMode.AnalysisBoard, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), game.InitialFen, null, null);
            for (int i = 0; i < game.Moves.Count; i++)
            {
                bool fromAi = false;
                if (!_match.TryMakeMove(game.Moves[i], fromAi)) { Toast("PGN import failed at ply " + (i + 1)); break; }
            }
            _match.Outcome = null;
            _match.History.SetCursor(_match.History.TotalPlies);
            JumpToPly(_match.History.TotalPlies);
            Toast("Imported PGN: " + game.Moves.Count + " moves. Use arrows to replay.");
        }

        /// <summary>
        /// Imports the file using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        private void ImportFile(string path)
        {
            if (!SaveManager.TryReadText(path, out string content, out string error)) { Toast("Import failed: " + error); return; }
            _textBuffer = content;
            if (path.EndsWith(".pgn", StringComparison.OrdinalIgnoreCase)) ImportFromText(true);
            else ImportFromText(false);
        }

        /// <summary>
        /// Handles the editor click using the specified sq
        /// </summary>
        /// <param name="sq">The sq</param>
        private void HandleEditorClick(int sq)
        {
            if (_editorErase) _editorPosition.Set(sq, Piece.None);
            else _editorPosition.Set(sq, _editorBrush);
            _editorPosition.ResetHistoryFromCurrent();
            _editorMessage = EditorValidationText();
            Sfx("Audio/sfx_select.wav", 0.45f);
        }

        /// <summary>
        /// Editors the validation text
        /// </summary>
        /// <returns>The string</returns>
        private string EditorValidationText()
        {
            List<string> issues = GameValidator.Validate(_editorPosition, _editorPosition.SideToMove);
            return issues.Count == 0 ? "Position is valid. Ready to play or analyse." : string.Join(" ", issues.ToArray());
        }

        /// <summary>
        /// Editors the apply fen using the specified fen
        /// </summary>
        /// <param name="fen">The fen</param>
        private void EditorApplyFen(string fen)
        {
            if (!FENManager.TryParse(fen, out ChessPosition pos, out string error))
            {
                _editorMessage = "FEN rejected: " + error;
                return;
            }
            _editorPosition = pos;
            _editorMessage = EditorValidationText();
            _textBuffer = FENManager.ToFen(pos);
            Sfx("Audio/sfx_toggle.wav", 0.6f);
        }

        /// <summary>
        /// Editors the start using the specified analysis
        /// </summary>
        /// <param name="analysis">The analysis</param>
        private void EditorStart(bool analysis)
        {
            string fen = FENManager.ToFen(_editorPosition);
            if (!FENManager.TryParse(fen, out _, out string error))
            {
                _editorMessage = "Cannot start: " + error;
                Toast(_editorMessage);
                return;
            }
            StartNewMatch(analysis ? GameSetupMode.AnalysisBoard : GameSetupMode.FreePlay, PieceColor.White, DifficultyLevel.Normal, TimeControl.None(), fen, null, null);
        }

        /// <summary>
        /// Handles the text key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleTextKey(ConsoleKey key)
        {
            if (key == ConsoleKey.Escape) { _textFocus = TextFocus.None; return; }
            if (key == ConsoleKey.Tab) { _shift = !_shift; return; }
            if (key == ConsoleKey.Backspace)
            {
                if (_textBuffer.Length > 0) _textBuffer = _textBuffer.Substring(0, _textBuffer.Length - 1);
                return;
            }
            if (key == ConsoleKey.Enter)
            {
                if (_textFocus == TextFocus.SetupFen)
                {
                    if (FENManager.TryParse(_textBuffer, out ChessPosition pos, out string error))
                    { _setupFen = FENManager.ToFen(pos); _setupCustomFen = true; Toast("FEN loaded into setup."); _textFocus = TextFocus.None; }
                    else Toast("Invalid FEN: " + error);
                }
                else if (_textFocus == TextFocus.EditorFen)
                {
                    EditorApplyFen(_textBuffer);
                    _textFocus = TextFocus.None;
                }
                return;
            }
            char c = KeyToChar(key, _shift);
            if (c != '\0' && _textBuffer.Length < 4096) _textBuffer += c;
        }

        /// <summary>
        /// Keys the to char using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="shift">The shift</param>
        /// <returns>The char</returns>
        private static char KeyToChar(ConsoleKey key, bool shift)
        {
            if (key == ConsoleKey.Spacebar) return ' ';
            if (key >= ConsoleKey.A && key <= ConsoleKey.Z)
            {
                char c = (char)('a' + (key - ConsoleKey.A));
                return shift ? char.ToUpperInvariant(c) : c;
            }
            if (key >= ConsoleKey.D0 && key <= ConsoleKey.D9)
            {
                char d = (char)('0' + (key - ConsoleKey.D0));
                if (!shift) return d;
                const string shifted = ")!@#$%^&*(";
                return shifted[key - ConsoleKey.D0];
            }
            if (key >= ConsoleKey.NumPad0 && key <= ConsoleKey.NumPad9) return (char)('0' + (key - ConsoleKey.NumPad0));
            switch (key)
            {
                case ConsoleKey.OemMinus: return shift ? '_' : '-';
                case ConsoleKey.OemPlus: return shift ? '+' : '=';
                case ConsoleKey.OemComma: return shift ? '<' : ',';
                case ConsoleKey.OemPeriod: return shift ? '>' : '.';
                case ConsoleKey.Oem1: return shift ? ':' : ';';
                case ConsoleKey.Oem2: return shift ? '?' : '/';
                case ConsoleKey.Oem3: return shift ? '~' : '`';
                case ConsoleKey.Oem4: return shift ? '{' : '[';
                case ConsoleKey.Oem5: return shift ? '|' : '\\';
                case ConsoleKey.Oem6: return shift ? '}' : ']';
                case ConsoleKey.Oem7: return shift ? '"' : '\'';
                case ConsoleKey.Multiply: return '*';
                default: return '\0';
            }
        }
    }
}
