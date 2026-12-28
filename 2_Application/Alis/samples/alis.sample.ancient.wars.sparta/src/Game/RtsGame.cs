//  --------------------------------------------------------------------------
//  File:RtsGame.cs
//  Alis Sample RTS - game director component that drives simulation and presentation
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Fluent.Components;
using Alis.Core.Aspect.Fluent.Words;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs;
using Alis.Core.Ecs.Components;
using Alis.Core.Ecs.Components.Render;
using Alis.Core.Ecs.Systems.Configuration.Graphic;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Ecs.Systems.Scope;
using Alis.Core.Graphic.Effects;
using Alis.Core.Graphic.OpenGL;
using Alis.Sample.Ancient.Wars.Sparta.Game.Ai;
using Alis.Sample.Ancient.Wars.Sparta.Game.Audio;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Game.Wiki;

namespace Alis.Sample.Ancient.Wars.Sparta.Game
{
    /// <summary>
    ///     The only scripted component of the sample. Every frame it consumes input, runs the
    ///     fixed-step simulation, turns simulation events into HUD notifications and visual
    ///     effects, and finally synchronizes the ECS sprite views before the engine renders.
    ///     Units themselves never carry scripted components: they are plain pooled sprites.
    /// </summary>
    public sealed class RtsGame : IOnUpdate, IOnBeforeDraw, IOnPressKey, IOnHoldKey, IOnReleaseKey, IOnExit, IHasContext<Context>
    {
        /// <summary>Seed used for every mission start so runs are reproducible.</summary>
        private const ulong MissionSeed = 20261220UL;

        /// <summary>
        /// The bottom bar height
        /// </summary>
        private const float BottomBarHeight = 152f;
        /// <summary>
        ///     Top HUD-safe inset in logical pixels: lets the camera pan top map edges below the
        ///     top bar, hero column, objectives/notifications column, tutorial strip and event log.
        /// </summary>
        private const float TopPlayfieldInset = 340f;
        /// <summary>
        ///     Bottom HUD-safe inset in logical pixels: clears the bottom bar plus the floating
        ///     idle-worker button above it so the bottom-left map corner stays interactable.
        /// </summary>
        private const float BottomPlayfieldInset = 192f;
        /// <summary>Minimum right-button drag distance (tiles) before the formation facing turns.</summary>
        private const float FormationDragThreshold = 0.35f;

        /// <summary>Injected by the scene manager: the game context.</summary>
        public Context Context { get; set; }

        /// <summary>Loaded rules database.</summary>
        public GameDatabase Database { get; private set; }

        /// <summary>Current simulation world.</summary>
        public SimWorld World { get; private set; }

        /// <summary>Campaign dialogue catalogue and active Alis dialog manager.</summary>
        public CampaignDialogue Dialogue { get; private set; }

        /// <summary>Directed cinematic intro for the mission or skirmish being loaded.</summary>
        public CinematicDirector Cinematic { get; private set; }

        /// <summary>Camera controller.</summary>
        public CameraRig Camera { get; private set; }

        /// <summary>Current selection.</summary>
        public SelectionState Selection { get; } = new SelectionState();

        /// <summary>Building id currently being placed, or null.</summary>
        public string PlacingDefId { get; private set; }

        /// <summary>True when the next left click issues an attack-move order.</summary>
        public bool AttackMoveArmed { get; private set; }

        /// <summary>True while the next left click issues a patrol order for the selected units.</summary>
        public bool PatrolArmed { get; private set; }

        /// <summary>True while the event log panel (F12) is visible.</summary>
        public bool EventLogVisible { get; private set; }

        /// <summary>True while the simulation is paused.</summary>
        public bool Paused { get; private set; }

        /// <summary>Simulation speed multiplier: 1, 2 or 4.</summary>
        public int Speed { get; private set; } = 1;

        /// <summary>True when the help panel is visible.</summary>
        public bool HelpVisible { get; private set; }

        /// <summary>True when the debug overlay is visible.</summary>
        public bool DebugVisible { get; private set; }

        /// <summary>True while the Debug-only validation panel is open (always false in Release).</summary>
        public bool DebugPanelVisible { get; private set; }

        /// <summary>Results of the last Debug validation run.</summary>
        public IReadOnlyList<DebugCheckResult> DebugChecks => _debugChecks;

        /// <summary>Short status line shown by the Debug validation panel.</summary>
        public string DebugStatus => _debugStatus;

        /// <summary>Unit definition id being configured in the unit designer, or null when closed.</summary>
        public string DesignerUnitId { get; private set; }

        /// <summary>Building that will train the unit being configured, or -1.</summary>
        public int DesignerBuildingId { get; private set; } = -1;

        /// <summary>Id of the loaded mission (thermopylae, persia or egypt).</summary>
        public string CurrentMissionId { get; private set; } = Missions.MissionCatalog.DefaultId;

        /// <summary>True while the mission selection modal is visible.</summary>
        public bool MissionMenuVisible { get; private set; }

        /// <summary>True while the pause menu modal is visible.</summary>
        public bool PauseMenuVisible { get; private set; }

        /// <summary>True while a confirmation dialog is waiting for the player.</summary>
        public bool ConfirmDialogVisible => _confirmAction != null;

        /// <summary>Localized title of the confirmation dialog.</summary>
        public string ConfirmDialogTitle => Loc.T(string.IsNullOrEmpty(_confirmTitleKey) ? "confirm.title" : _confirmTitleKey);

        /// <summary>Localized body message of the confirmation dialog.</summary>
        public string ConfirmDialogMessage => string.IsNullOrEmpty(_confirmMessageKey)
            ? string.Empty
            : _confirmArgs == null ? Loc.T(_confirmMessageKey) : Loc.T(_confirmMessageKey, _confirmArgs);

        /// <summary>Localized label for the confirmation button.</summary>
        public string ConfirmDialogAcceptLabel => Loc.T(string.IsNullOrEmpty(_confirmAcceptKey) ? "confirm.exit_accept" : _confirmAcceptKey);

        /// <summary>Localized label for the cancel button.</summary>
        public string ConfirmDialogCancelLabel => Loc.T("confirm.cancel");

        /// <summary>True when the options screen is showing settings over a paused battle.</summary>
        public bool OptionsOpenedFromGame => Screen == GameScreen.Options && _optionsReturnScreen == GameScreen.InGame;

        /// <summary>Top-level screen currently displayed (front-end screens or live game).</summary>
        public GameScreen Screen { get; private set; } = GameScreen.InGame;

        /// <summary>Elapsed time on the narrative loading screen.</summary>
        public float LoadingTimer { get; private set; }

        /// <summary>Seconds the loading screen stays before allowing the battlefield.</summary>
        public float LoadingDuration { get; private set; } = 4f;

        /// <summary>Selected campaign index in the campaign mission selector.</summary>
        public int SelectedCampaign { get; private set; }

        /// <summary>Mission id highlighted inside the selected campaign chain.</summary>
        public string SelectedMissionId { get; private set; } = Missions.MissionCatalog.DefaultId;

        /// <summary>Selected custom map index.</summary>
        public int SelectedMap { get; private set; }

        /// <summary>Best star rating recorded for a campaign mission (0 when not completed).</summary>
        /// <param name="missionId">Mission id.</param>
        /// <returns>Best stars in [0, 3].</returns>
        public int BestStarsForMission(string missionId) => CampaignProgress.BestStars(Profile, missionId);

        /// <summary>Stars earned in the last finished mission (0 on defeat or skirmish).</summary>
        public int LastMissionStars { get; private set; }

        /// <summary>Unlock report produced by the last campaign victory, or null.</summary>
        public CampaignUnlockResult LastUnlocks { get; private set; }

        /// <summary>Custom game faction index (0 Lacedaemonians, 1 Persians, 2 Egyptians).</summary>
        public int CustomFactionIndex { get; private set; }

        /// <summary>Number of AI opponents in the custom battle (0 to map capacity minus one, max 7).</summary>
        public int CustomOpponentCount { get; private set; } = 1;

        /// <summary>Number of open human slots without AI in the custom battle (0 to remaining seats).</summary>
        public int CustomOpenSlots { get; private set; }

        /// <summary>True while a generated skirmish battle is loaded instead of a campaign mission.</summary>
        public bool CurrentIsSkirmish { get; private set; }

        /// <summary>Campaign index whose art/faction represents the current skirmish.</summary>
        public int SkirmishFactionIndex { get; private set; }

        /// <summary>Short feedback line shown in the tactical pause menu after saving.</summary>
        public string SaveStatus { get; private set; } = string.Empty;

        /// <summary>
        /// The default id
        /// </summary>
        private string _skirmishTemplate = MissionCatalog.DefaultId;
        /// <summary>
        /// The skirmish faction
        /// </summary>
        private string _skirmishFaction = "lacedaemonians";
        /// <summary>
        /// The skirmish difficulty
        /// </summary>
        private string _skirmishDifficulty = "normal";
        /// <summary>
        /// The skirmish opponents
        /// </summary>
        private int _skirmishOpponents;
        /// <summary>
        /// The skirmish open slots
        /// </summary>
        private int _skirmishOpenSlots;
        /// <summary>
        /// The empty
        /// </summary>
        private string _skirmishOpponentFactions = string.Empty;
        /// <summary>
        /// The custom opponent factions
        /// </summary>
        private readonly int[] _customOpponentFactions = { 1, 2, 0, 1, 2, 0, 1 };
        /// <summary>
        /// The custom opponent colours
        /// </summary>
        private readonly int[] _customOpponentColours = { 1, 2, 0, 1, 2, 0, 1 };
        /// <summary>
        /// The custom opponent teams
        /// </summary>
        private readonly int[] _customOpponentTeams = { 2, 2, 2, 2, 2, 2, 2 };

        /// <summary>Custom game team index (1-4).</summary>
        public int CustomTeam { get; private set; } = 1;

        /// <summary>Custom game colour index (0 red, 1 blue, 2 gold).</summary>
        public int CustomColorIndex { get; private set; }

        /// <summary>Active options tab index: 0 Video, 1 Audio, 2 Game, 3 Controls.</summary>
        public int OptionsTab { get; private set; }

        /// <summary>True while the profile panel is open over the main menu.</summary>
        public bool ProfilePanelVisible { get; private set; }

        /// <summary>Optional short status message shown on front-end screens.</summary>
        public string FrontEndStatus { get; private set; } = string.Empty;

        /// <summary>Zero-based page of the build palette (9 entries per page).</summary>
        public int BuildPalettePage { get; private set; }

        /// <summary>Zero-based page of the contextual building command grid.</summary>
        public int BuildingCommandPage { get; private set; }

        /// <summary>
        /// The campaign opened from game
        /// </summary>
        private bool _campaignOpenedFromGame;
        /// <summary>
        /// The main menu
        /// </summary>
        private GameScreen _optionsReturnScreen = GameScreen.MainMenu;
        /// <summary>
        /// The main menu
        /// </summary>
        private GameScreen _loadReturnScreen = GameScreen.MainMenu;
        /// <summary>
        /// The main menu
        /// </summary>
        private GameScreen _wikiReturnScreen = GameScreen.MainMenu;
        /// <summary>
        /// The wiki opened from game
        /// </summary>
        private bool _wikiOpenedFromGame;
        /// <summary>
        /// The confirm title key
        /// </summary>
        private string _confirmTitleKey;
        /// <summary>
        /// The confirm message key
        /// </summary>
        private string _confirmMessageKey;
        /// <summary>
        /// The confirm accept key
        /// </summary>
        private string _confirmAcceptKey;
        /// <summary>
        /// The confirm args
        /// </summary>
        private object[] _confirmArgs;
        /// <summary>
        /// The confirm action
        /// </summary>
        private Action _confirmAction;
        /// <summary>
        /// The wiki entry
        /// </summary>
        private readonly List<WikiEntry> _wikiEntries = new List<WikiEntry>();
        /// <summary>
        /// The wiki location
        /// </summary>
        private readonly List<WikiLocation> _wikiBackStack = new List<WikiLocation>();
        /// <summary>
        /// The wiki location
        /// </summary>
        private readonly List<WikiLocation> _wikiForwardStack = new List<WikiLocation>();
        /// <summary>
        /// The wiki history limit
        /// </summary>
        private const int WikiHistoryLimit = 64;
        /// <summary>
        /// The wiki cached category
        /// </summary>
        private int _wikiCachedCategory = -1;
        /// <summary>
        /// The empty
        /// </summary>
        private string _wikiCachedLanguage = string.Empty;

        /// <summary>
        /// The wiki location class
        /// </summary>
        private sealed class WikiLocation
        {
            /// <summary>
            /// The category
            /// </summary>
            public int Category;
            /// <summary>
            /// The empty
            /// </summary>
            public string EntryId = string.Empty;
            /// <summary>
            /// The scroll
            /// </summary>
            public int Scroll;
        }

        /// <summary>Active encyclopedia category index (0 units .. 6 guide).</summary>
        public int WikiCategoryIndex { get; private set; }

        /// <summary>Selected entry index inside the active encyclopedia category.</summary>
        public int WikiEntryIndex { get; private set; }

        /// <summary>First line offset of the detail pane scroll.</summary>
        public int WikiScroll { get; private set; }

        /// <summary>Entries of the active encyclopedia category in the current language.</summary>
        public IReadOnlyList<WikiEntry> WikiEntries
        {
            get
            {
                EnsureWikiEntries();
                return _wikiEntries;
            }
        }

        /// <summary>True when the encyclopedia has a previous visited page in its history.</summary>
        public bool CanWikiGoBack => _wikiBackStack.Count > 0;

        /// <summary>True when the encyclopedia has a next visited page in its history.</summary>
        public bool CanWikiGoForward => _wikiForwardStack.Count > 0;

        /// <summary>Game audio facade (music, ambience, effects and voices).</summary>
        private GameAudio _audio;

        /// <summary>Adaptive battle music band: 0 calm, 1 tense, 2 war.</summary>
        private int _audioMusicBand;

        /// <summary>Smoothed combat intensity driving the adaptive soundtrack.</summary>
        private float _combatHeat;

        /// <summary>Timer between ambient world work sounds.</summary>
        private float _workSoundTimer;

        /// <summary>Rotation counters for deterministic sound variants.</summary>
        private int _sfxVariant;
        /// <summary>
        /// The work sound cursor
        /// </summary>
        private int _workSoundCursor;

        /// <summary>Timer for periodic proximity threat checks.</summary>
        private float _pressureTimer;

        /// <summary>Audio facade exposed to the HUD and tests.</summary>
        public GameAudio Audio => _audio;

        /// <summary>Persistent player profile (options and campaign progress).</summary>
        public Persistence.PlayerProfile Profile { get; private set; } = new Persistence.PlayerProfile();

        /// <summary>Editable name buffer used when creating a local profile.</summary>
        public Core.TextInputBuffer ProfileNameInput { get; } = new Core.TextInputBuffer(20);

        /// <summary>Profile row highlighted in the players panel.</summary>
        public string SelectedProfileName { get; private set; } = "Player";

        /// <summary>Editable save name buffer shown on the Save Game screen.</summary>
        public Core.TextInputBuffer SaveNameInput { get; } = new Core.TextInputBuffer(24);

        /// <summary>Selected one-based save slot on the Save Game screen.</summary>
        public int SaveSlotIndex { get; private set; } = 1;

        /// <summary>Online lobby and room state used by the multiplayer screens.</summary>
        public LocalLobby Lobby { get; private set; } = new LocalLobby();

        /// <summary>Active network host/guest session, or null when offline.</summary>
        public NetworkMultiplayerSession NetworkSession => _network;

        /// <summary>Editable hosted-game name buffer on the multiplayer create form.</summary>
        public Core.TextInputBuffer MultiplayerNameInput { get; } = new Core.TextInputBuffer(24);

        /// <summary>Editable host listen address buffer on the multiplayer create form.</summary>
        public Core.TextInputBuffer MultiplayerHostAddressInput { get; } = new Core.TextInputBuffer(64);

        /// <summary>Editable server address buffer on the multiplayer join form.</summary>
        public Core.TextInputBuffer MultiplayerJoinAddressInput { get; } = new Core.TextInputBuffer(64);

        /// <summary>Focused text field on the multiplayer forms (0 primary, 1 host address).</summary>
        public int MultiplayerInputFocus { get; private set; }

        /// <summary>Editable lobby chat buffer on the multiplayer screen.</summary>
        public Core.TextInputBuffer MultiplayerChatInput { get; } = new Core.TextInputBuffer(48);

        /// <summary>
        /// The network
        /// </summary>
        private NetworkMultiplayerSession _network;
        /// <summary>
        /// The network match config
        /// </summary>
        private NetworkMatchConfig _networkMatchConfig;
        /// <summary>
        /// The network local owner id
        /// </summary>
        private int _networkLocalOwnerId = -1;
        /// <summary>
        /// The network attach pending
        /// </summary>
        private bool _networkAttachPending;
        /// <summary>
        /// The network lost handled
        /// </summary>
        private bool _networkLostHandled;

        /// <summary>Editable in-game chat line buffer.</summary>
        public Core.TextInputBuffer ChatInput { get; } = new Core.TextInputBuffer(60);

        /// <summary>True when the in-game chat panel receives keyboard input.</summary>
        public bool ChatVisible { get; private set; }

        /// <summary>True when in-game chat sends to allies instead of all players.</summary>
        public bool ChatAlliesOnly { get; private set; }

        /// <summary>True when the in-game diplomacy panel is open.</summary>
        public bool DiplomacyVisible { get; private set; }

        /// <summary>True when the minimap draws terrain colours.</summary>
        public bool MinimapShowTerrain { get; private set; } = true;

        /// <summary>True when the minimap colours units ally/enemy instead of by army colour.</summary>
        public bool MinimapAllyColors { get; private set; }

        /// <summary>True when the lower selection and command panels are hidden.</summary>
        public bool BottomHudHidden { get; private set; }

        /// <summary>True while a marketing trailer scene renders clean cinematic footage without HUD.</summary>
        public bool HideGameplayHud { get; private set; }

        /// <summary>True when the campaign objectives panel is visible in battle.</summary>
        public bool ObjectivesHudVisible => Profile == null || Profile.ShowObjectivesHud;

        /// <summary>True when contextual gameplay tips are visible during battle.</summary>
        public bool TutorialHintsVisible => Profile == null || Profile.ShowTutorialHints;

        /// <summary>Local chat history shown by the in-game chat panel.</summary>
        private readonly List<string> _chatLog = new List<string>();
        /// <summary>
        /// The diplomacy target index
        /// </summary>
        private int _diplomacyTargetIndex;
        /// <summary>
        /// The diplomacy gold
        /// </summary>
        private int _diplomacyGold;
        /// <summary>
        /// The diplomacy wood
        /// </summary>
        private int _diplomacyWood;
        /// <summary>
        /// The diplomacy food
        /// </summary>
        private int _diplomacyFood;

        /// <summary>In-game chat history.</summary>
        public IReadOnlyList<string> ChatLog => _chatLog;

        /// <summary>Selected recipient index for diplomacy transfers.</summary>
        public int DiplomacyTargetIndex => _diplomacyTargetIndex;

        /// <summary>Gold amount staged in the diplomacy panel.</summary>
        public int DiplomacyGold => _diplomacyGold;

        /// <summary>Wood amount staged in the diplomacy panel.</summary>
        public int DiplomacyWood => _diplomacyWood;

        /// <summary>Food amount staged in the diplomacy panel.</summary>
        public int DiplomacyFood => _diplomacyFood;

        /// <summary>Current loadout selected in the unit designer.</summary>
        public Loadout DesignerLoadout { get; private set; }

        /// <summary>True when the designer overlay is retraining selected existing units instead of training a new one.</summary>
        public bool DesignerRetraining { get; private set; }

        /// <summary>Number of selected units queued for the active retraining order.</summary>
        public int DesignerRetrainUnitCount => _designerRetrainUnitIds.Count;

        /// <summary>True when the selected retraining loadout differs from at least one targeted unit.</summary>
        public bool DesignerRetrainHasChanges
        {
            get
            {
                if (!DesignerRetraining || World == null)
                {
                    return false;
                }

                for (int i = 0; i < _designerRetrainUnitIds.Count; i++)
                {
                    if (World.TryGetUnit(_designerRetrainUnitIds[i], out Unit unit) && !unit.Loadout.Equals(DesignerLoadout))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// The list
        /// </summary>
        private readonly List<int> _designerRetrainUnitIds = new List<int>();

        /// <summary>True when idle workers automatically salvage nearby corpses.</summary>
        public bool AutoSalvage => World != null && World.LocalPlayerId >= 0 && World.Player(World.LocalPlayerId).AutoSalvage;

        /// <summary>True when idle workers automatically repair nearby damaged buildings.</summary>
        public bool AutoRepair => World != null && World.LocalPlayerId >= 0 && World.Player(World.LocalPlayerId).AutoRepair;

        /// <summary>Control groups 1-9.</summary>
        public SelectionGroups Groups => _groups;

        /// <summary>Logical viewport width in pixels (design coordinates used by HUD and camera).</summary>
        public int ViewportWidth => _viewportW;

        /// <summary>Logical viewport height in pixels (design coordinates used by HUD and camera).</summary>
        public int ViewportHeight => _viewportH;

        /// <summary>Active logical-to-window layout transform (scale and letterbox offsets).</summary>
        public ScreenLayout Layout => _layout;

        /// <summary>Actual window logical width in pixels (content area, before UI scaling).</summary>
        public int WindowLogicalWidth => _windowLogicalWidth;

        /// <summary>Actual window logical height in pixels.</summary>
        public int WindowLogicalHeight => _windowLogicalHeight;

        /// <summary>Framebuffer width in physical pixels reported by the engine graphic manager.</summary>
        public int FramebufferWidth => Context?.GraphicManager?.FramebufferWidth ?? _windowLogicalWidth;

        /// <summary>Framebuffer height in physical pixels reported by the engine graphic manager.</summary>
        public int FramebufferHeight => Context?.GraphicManager?.FramebufferHeight ?? _windowLogicalHeight;

        /// <summary>Current uniform UI/render scale applied to logical coordinates.</summary>
        public float RenderScale => _layout.Scale;

        /// <summary>Real elapsed time in seconds (presentation pulses and HUD animation).</summary>
        public float RealTime => _realTime;

        /// <summary>
        /// The scene
        /// </summary>
        private Scene _scene;
        /// <summary>
        /// The camera entity
        /// </summary>
        private GameObject _cameraEntity;
        /// <summary>
        /// The views
        /// </summary>
        private ViewSync _views;
        /// <summary>
        /// The hud
        /// </summary>
        private HudController _hud;
        /// <summary>
        /// The mission def
        /// </summary>
        private MissionDef _missionDef;
        /// <summary>
        /// The hud frame
        /// </summary>
        private readonly HudFrame _frame = new HudFrame();

        /// <summary>
        /// The logical viewport width used by the HUD and camera.
        /// </summary>
        private int _viewportW = 1280;
        /// <summary>
        /// The logical viewport height used by the HUD and camera.
        /// </summary>
        private int _viewportH = 720;
        /// <summary>
        /// The screen layout
        /// </summary>
        private ScreenLayout _layout = new ScreenLayout(1f, 0f, 0f, 1280, 720);
        /// <summary>
        /// The window logical width
        /// </summary>
        private int _windowLogicalWidth = 1280;
        /// <summary>
        /// The window logical height
        /// </summary>
        private int _windowLogicalHeight = 720;
        /// <summary>
        /// The pending windowed width
        /// </summary>
        private int _pendingWindowedWidth;
        /// <summary>
        /// The pending windowed height
        /// </summary>
        private int _pendingWindowedHeight;
        /// <summary>
        /// The map height
        /// </summary>
        private float _mapHeight = 40f;
        /// <summary>
        /// The initialized
        /// </summary>
        private bool _initialized;
        /// <summary>
        /// The cinematic shot revision
        /// </summary>
        private int _cinematicShotRevision = -1;
        /// <summary>
        /// The empty
        /// </summary>
        private string _cinematicLanguage = string.Empty;
        /// <summary>
        /// The cinematic clock
        /// </summary>
        private float _cinematicClock;
        /// <summary>
        /// The last real dt
        /// </summary>
        private float _lastRealDt = 1f / 60f;
        /// <summary>
        /// The accumulator
        /// </summary>
        private float _accumulator;
        /// <summary>
        /// The real time
        /// </summary>
        private float _realTime;
        /// <summary>
        /// The fps smooth
        /// </summary>
        private float _fpsSmooth = 60f;
        /// <summary>
        /// The empty
        /// </summary>
        private string _debugText = string.Empty;
        /// <summary>
        /// The debug timer
        /// </summary>
        private float _debugTimer;
        /// <summary>
        /// The debug check result
        /// </summary>
        private readonly List<DebugCheckResult> _debugChecks = new List<DebugCheckResult>();
        /// <summary>
        /// The empty
        /// </summary>
        private string _debugStatus = string.Empty;
#if DEBUG
        private float _debugTraceTimer;
#endif

        // Input buffering (key events are dispatched during GraphicManager.OnDraw, consumed next OnUpdate).
        /// <summary>
        /// The console key
        /// </summary>
        private readonly List<KeyEventInfo> _pressedQueue = new List<KeyEventInfo>();
        /// <summary>
        /// The selection groups
        /// </summary>
        private readonly SelectionGroups _groups = new SelectionGroups();
        /// <summary>
        /// The idle worker cursor
        /// </summary>
        private int _idleWorkerCursor;
        /// <summary>
        /// The select voice counter
        /// </summary>
        private int _selectVoiceCounter;
        /// <summary>
        /// The console key
        /// </summary>
        private readonly HashSet<ConsoleKey> _heldNow = new HashSet<ConsoleKey>();

        // Pointer state in logical pixels and simulation coordinates.
        /// <summary>
        /// The has pointer
        /// </summary>
        private bool _hasPointer;
        /// <summary>
        /// The pointer
        /// </summary>
        private float _pointerX = -1000f;
        /// <summary>
        /// The pointer
        /// </summary>
        private float _pointerY = -1000f;
        /// <summary>
        /// The pointer sim
        /// </summary>
        private Vector2 _pointerSim;

        // Right-button formation drag state used for ground move preview and orientation.
        /// <summary>
        /// The formation drag active
        /// </summary>
        private bool _formationDragActive;
        /// <summary>
        /// The formation drag destination
        /// </summary>
        private Vector2 _formationDragDestination;
        /// <summary>
        /// The formation drag facing
        /// </summary>
        private Vector2 _formationDragFacing;
        /// <summary>
        /// The formation drag preview facing
        /// </summary>
        private Vector2 _formationDragPreviewFacing;
        /// <summary>
        /// The empty
        /// </summary>
        private int[] _formationDragUnitIds = Array.Empty<int>();
        /// <summary>
        /// The line
        /// </summary>
        private Formation _formationDragFormation = Formation.Line;
        /// <summary>
        /// The formation drag queue
        /// </summary>
        private bool _formationDragQueue;
        /// <summary>
        /// The vector
        /// </summary>
        private Vector2[] _formationDragSlots = Array.Empty<Vector2>();

        /// <summary>True while a right-button ground drag is previewing a formation.</summary>
        internal bool FormationPreviewActive => _formationDragActive && _formationDragSlots.Length > 0;

        /// <summary>Preview destination slots in selection order while dragging a formation.</summary>
        internal Vector2[] FormationPreviewSlots => _formationDragSlots;

        /// <summary>Formation anchor in simulation coordinates while dragging.</summary>
        internal Vector2 FormationPreviewDestination => _formationDragDestination;

        /// <summary>Resolved forward direction of the active formation preview.</summary>
        internal Vector2 FormationPreviewFacing => _formationDragPreviewFacing;

        /// <summary>Formation style of the active preview.</summary>
        internal Formation FormationPreviewFormation => _formationDragFormation;

        // Left button drag state (world interaction).
        /// <summary>
        /// The left down on world
        /// </summary>
        private bool _leftDownOnWorld;
        /// <summary>
        /// The drag start screen
        /// </summary>
        private Vector2 _dragStartScreen;
        /// <summary>
        /// The drag current screen
        /// </summary>
        private Vector2 _dragCurrentScreen;

        // Double click detection.
        /// <summary>
        /// The last click time
        /// </summary>
        private float _lastClickTime = -10f;
        /// <summary>
        /// The last click entity id
        /// </summary>
        private int _lastClickEntityId = -1;
        /// <summary>
        /// The empty
        /// </summary>
        private string _lastClickDefId = string.Empty;

        // Automation: when ALIS_RTS_SHOT is set, a frame is captured to that BMP path and the game exits.
        /// <summary>
        /// The auto shot path
        /// </summary>
        private string _autoShotPath;
        /// <summary>
        /// The auto shot frame
        /// </summary>
        private int _autoShotFrame = 90;
        /// <summary>
        /// The frame counter
        /// </summary>
        private int _frameCounter;
        /// <summary>
        /// The demo mode
        /// </summary>
        private bool _demoMode;
        /// <summary>
        /// The trailer mode
        /// </summary>
        private bool _trailerMode;
        /// <summary>
        /// The empty
        /// </summary>
        private string _trailerScene = string.Empty;
        /// <summary>
        /// The trailer reveal all
        /// </summary>
        private bool _trailerRevealAll;

        // ------------------------------------------------------------------
        // Engine lifecycle callbacks
        // ------------------------------------------------------------------

        /// <summary>Called once per frame before the fixed-stepped simulation.</summary>
        /// <param name="self">The owning entity.</param>
        public void OnUpdate(IGameObject self)
        {
            if (!_initialized)
            {
                Initialize(self);
            }

            float dt = Context.TimeManager.DeltaTime;
            if (float.IsNaN(dt) || dt <= 0f)
            {
                dt = 1f / 60f;
            }

            if (dt > 0.1f)
            {
                dt = 0.1f;
            }

            _lastRealDt = dt;
            _realTime += dt;
            _fpsSmooth = _fpsSmooth * 0.92f + (1f / dt) * 0.08f;

            UpdateLayout();
            if ((_pendingWindowedWidth > 0 || _pendingWindowedHeight > 0) && Context.GraphicManager != null && !Context.GraphicManager.IsFullscreen)
            {
                int pendingWidth = _pendingWindowedWidth;
                int pendingHeight = _pendingWindowedHeight;
                _pendingWindowedWidth = 0;
                _pendingWindowedHeight = 0;
                Context.GraphicManager.ResizeWindow(pendingWidth, pendingHeight);
                UpdateLayout();
            }

            UpdatePointer();
            Context.GraphicManager?.SetCursorVisible(false);
            UpdateMultiplayerNetwork();
            ProcessPressedKeys();
            if (Screen == GameScreen.Loading)
            {
                LoadingTimer += dt;
                UpdateCinematic(dt);
            }

            if (Screen == GameScreen.InGame)
            {
                HandleCameraInput(dt);
                HandleMouse(dt);
                StepSimulation(dt);
                DrainSimEvents();
                PruneTransientState();
                _hud.Update(World, dt);
            }
            else
            {
                CancelFormationDrag();
                HandleFrontEndMouse();
                _hud.Update(World, dt);
            }

            UpdateAudio(dt);
            UpdateDebug(dt);
            _heldNow.Clear();
            if (!string.IsNullOrEmpty(_trailerScene))
            {
                RunTrailerSceneScript();
            }
            else if (_trailerMode)
            {
                RunTrailerScript();
            }
            else if (_demoMode && Screen == GameScreen.InGame)
            {
                RunDemoScript();
            }

            ProcessAutoShot();
        }

        /// <summary>
        ///     Scripted actions used by the ALIS_RTS_DEMO automation mode (visual checks and docs):
        ///     workers gather wood, a farm and a barracks are placed and the HQ starts training.
        /// </summary>
        private void RunDemoScript()
        {
            int humanId = World.LocalPlayerId;
            if (_frameCounter == 10)
            {
                List<int> workers = new List<int>();
                foreach (Unit unit in World.Units)
                {
                    if (unit.OwnerId == humanId && unit.Def.IsWorker) workers.Add(unit.Id);
                }

                ResourceNode tree = null;
                float best = float.MaxValue;
                foreach (ResourceNode node in World.Nodes)
                {
                    if (node.Kind != "wood") continue;
                    float d = Vector2.DistanceSquared(node.Center, new Vector2(8.5f, 15.5f));
                    if (d < best)
                    {
                        best = d;
                        tree = node;
                    }
                }

                if (tree != null && workers.Count > 0)
                {
                    QueueCommand(new GatherCommand { PlayerId = humanId, UnitIds = new[] { workers[0], workers[1] }, NodeId = tree.Id });
                }
            }
            else if (_frameCounter == 12)
            {
                QueueCommand(new PlaceBuildingCommand { PlayerId = humanId, DefId = "farm", Col = 9, Row = 12 });
            }
            else if (_frameCounter == 16)
            {
                List<int> workers = new List<int>();
                foreach (Unit unit in World.Units)
                {
                    if (unit.OwnerId == humanId && unit.Def.IsWorker) workers.Add(unit.Id);
                }

                Building site = null;
                foreach (Building building in World.Buildings)
                {
                    if (building.OwnerId == humanId && !building.Complete) site = building;
                }

                if (site != null && workers.Count > 2)
                {
                    QueueCommand(new BuildCommand { PlayerId = humanId, UnitIds = new[] { workers[2] }, BuildingId = site.Id });
                }

                QueueCommand(new PlaceBuildingCommand { PlayerId = humanId, DefId = "barracks", Col = 11, Row = 19 });
            }
            else if (_frameCounter == 20)
            {
                List<int> workers = new List<int>();
                foreach (Unit unit in World.Units)
                {
                    if (unit.OwnerId == humanId && unit.Def.IsWorker) workers.Add(unit.Id);
                }

                Building site = null;
                foreach (Building building in World.Buildings)
                {
                    if (building.OwnerId == humanId && !building.Complete) site = building;
                }

                if (site != null && workers.Count > 3)
                {
                    QueueCommand(new BuildCommand { PlayerId = humanId, UnitIds = new[] { workers[3] }, BuildingId = site.Id });
                }

                Building hq = null;
                foreach (Building building in World.Buildings)
                {
                    if (building.OwnerId == humanId && building.DefId == "acropolis") hq = building;
                }

                if (hq != null)
                {
                    QueueCommand(new TrainUnitCommand { PlayerId = humanId, BuildingId = hq.Id, UnitDefId = "helot" });
                }
            }
            else if (_frameCounter == 24)
            {
                foreach (Unit unit in World.Units)
                {
                    if (unit.OwnerId == humanId && unit.DefId == "hoplite")
                    {
                        Selection.SetUnits(new[] { unit.Id }, false);
                        break;
                    }
                }
            }
            else if (_frameCounter == 30)
            {
                foreach (Building building in World.Buildings)
                {
                    if (building.OwnerId == humanId && building.DefId == "acropolis")
                    {
                        Selection.SelectBuilding(building.Id);
                        break;
                    }
                }
            }
            else if (_frameCounter == 60)
            {
                // Send the starting soldiers to hold the pass and move the camera there.
                List<int> soldiers = new List<int>();
                foreach (Unit unit in World.Units)
                {
                    if (unit.OwnerId == humanId && unit.Def.IsMilitary) soldiers.Add(unit.Id);
                }

                if (soldiers.Count > 0)
                {
                    QueueCommand(new MoveCommand
                    {
                        PlayerId = humanId,
                        UnitIds = soldiers.ToArray(),
                        Destination = new Vector2(21.5f, 16.5f),
                        AttackMove = true,
                        Formation = Formation.Line
                    });
                }

                Selection.Clear();
                Camera.MoveTo(21.5f, 16.5f);
                Camera.SetZoom(1.7f);
            }
        }

        /// <summary>
        ///     Applies optional documentation capture environment overrides: camera framing, unit or
        ///     building selection and mission templates. These are read-only presentation helpers and
        ///     never alter simulation rules.
        /// </summary>
        private void ApplyDocumentationStaging()
        {
            if (Camera != null)
            {
                string cameraEnv = Environment.GetEnvironmentVariable("ALIS_RTS_CAMERA");
                if (!string.IsNullOrWhiteSpace(cameraEnv))
                {
                    string[] parts = cameraEnv.Split(',');
                    if (parts.Length >= 2 &&
                        float.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float cx) &&
                        float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float cy))
                    {
                        Camera.MoveTo(cx, cy);
                        if (parts.Length >= 3 &&
                            float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float zoom))
                        {
                            Camera.SetZoom(zoom);
                        }
                    }
                }
            }

            if (World == null)
            {
                return;
            }

            string selectUnit = Environment.GetEnvironmentVariable("ALIS_RTS_SELECT_UNIT");
            if (!string.IsNullOrWhiteSpace(selectUnit))
            {
                for (int i = 0; i < World.Units.Count; i++)
                {
                    Unit unit = World.Units[i];
                    if (!unit.IsDead && unit.OwnerId == World.LocalPlayerId && unit.DefId == selectUnit)
                    {
                        Selection.SetUnits(new[] { unit.Id }, false);
                        break;
                    }
                }
            }

            string selectBuilding = Environment.GetEnvironmentVariable("ALIS_RTS_SELECT_BUILDING");
            if (!string.IsNullOrWhiteSpace(selectBuilding))
            {
                for (int i = 0; i < World.Buildings.Count; i++)
                {
                    Building building = World.Buildings[i];
                    if (!building.IsDead && building.OwnerId == World.LocalPlayerId && building.DefId == selectBuilding)
                    {
                        Selection.SelectBuilding(building.Id);
                        break;
                    }
                }
            }
        }

        /// <summary>
        ///     Runs the scripted trailer sequence used for documentation videos: menu tour, mission
        ///     selection, cinematic intro, economy, army march, battle, naval showcase and HUD panels.
        /// </summary>
        private void RunTrailerScript()
        {
            int f = _frameCounter;
            if (f == 90) OpenCampaignSelect();
            else if (f == 160) CycleFactionSelection(1);
            else if (f == 190) CycleFactionSelection(-1);
            else if (f == 220) ChooseFaction(0);
            else if (f == 270) SelectCampaignMission("thermopylae");
            else if (f == 300) ConfirmCampaign();
            else if (f == 450) SkipCinematic();

            if (f >= 455 && Screen == GameScreen.InGame && World != null && !World.Ended)
            {
                RunTrailerBattleScript(f);
                UpdateTrailerCamera(f);
            }
        }

        /// <summary>
        /// Spawns the trailer unit using the specified owner id
        /// </summary>
        /// <param name="ownerId">The owner id</param>
        /// <param name="defId">The def id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The unit</returns>
        private Unit SpawnTrailerUnit(int ownerId, string defId, float x, float y)
        {
            if (!Database.TryUnit(defId, out UnitDef def) || ownerId < 0 || ownerId >= World.Players.Count)
            {
                return null;
            }

            return World.SpawnUnit(def, ownerId, new Vector2(x, y), false, World.DefaultLoadout(def, null, World.Player(ownerId)));
        }

        /// <summary>
        /// Runs the trailer battle script using the specified f
        /// </summary>
        /// <param name="f">The </param>
        private void RunTrailerBattleScript(int f)
        {
            int humanId = World.LocalPlayerId;
            if (humanId < 0)
            {
                return;
            }

            if (f == 455)
            {
                SetSpeed(1);
                ResourceNode tree = null;
                float best = float.MaxValue;
                foreach (ResourceNode node in World.Nodes)
                {
                    if (node.Kind != "wood") continue;
                    float d = Vector2.DistanceSquared(node.Center, new Vector2(8.5f, 15.5f));
                    if (d < best)
                    {
                        best = d;
                        tree = node;
                    }
                }

                List<int> workers = new List<int>();
                foreach (Unit unit in World.Units)
                {
                    if (unit.OwnerId == humanId && unit.Def.IsWorker) workers.Add(unit.Id);
                }

                if (tree != null && workers.Count >= 2)
                {
                    QueueCommand(new GatherCommand { PlayerId = humanId, UnitIds = new[] { workers[0], workers[1] }, NodeId = tree.Id });
                }

                foreach (Building building in World.Buildings)
                {
                    if (building.OwnerId == humanId && building.DefId == "acropolis")
                    {
                        Selection.SelectBuilding(building.Id);
                        break;
                    }
                }
            }
            else if (f == 470)
            {
                QueueCommand(new PlaceBuildingCommand { PlayerId = humanId, DefId = "farm", Col = 9, Row = 12 });
            }
            else if (f == 482)
            {
                List<int> workers = new List<int>();
                foreach (Unit unit in World.Units)
                {
                    if (unit.OwnerId == humanId && unit.Def.IsWorker) workers.Add(unit.Id);
                }

                Building site = null;
                foreach (Building building in World.Buildings)
                {
                    if (building.OwnerId == humanId && !building.Complete) site = building;
                }

                if (site != null && workers.Count > 2)
                {
                    QueueCommand(new BuildCommand { PlayerId = humanId, UnitIds = new[] { workers[2] }, BuildingId = site.Id });
                }

                QueueCommand(new PlaceBuildingCommand { PlayerId = humanId, DefId = "barracks", Col = 11, Row = 19 });
            }
            else if (f == 492)
            {
                List<int> workers = new List<int>();
                foreach (Unit unit in World.Units)
                {
                    if (unit.OwnerId == humanId && unit.Def.IsWorker) workers.Add(unit.Id);
                }

                Building site = null;
                foreach (Building building in World.Buildings)
                {
                    if (building.OwnerId == humanId && !building.Complete) site = building;
                }

                if (site != null && workers.Count > 3)
                {
                    QueueCommand(new BuildCommand { PlayerId = humanId, UnitIds = new[] { workers[3] }, BuildingId = site.Id });
                }

                foreach (Building building in World.Buildings)
                {
                    if (building.OwnerId == humanId && building.DefId == "acropolis")
                    {
                        IssueTrain(building.Id, "hoplite");
                        break;
                    }
                }
            }
            else if (f == 510)
            {
                foreach (Unit unit in World.Units)
                {
                    if (unit.OwnerId == humanId && !unit.IsDead && unit.DefId == "hoplite")
                    {
                        Selection.SetUnits(new[] { unit.Id }, false);
                        break;
                    }
                }
            }
            else if (f == 630)
            {
                List<int> soldiers = new List<int>();
                foreach (Unit unit in World.Units)
                {
                    if (unit.OwnerId == humanId && !unit.IsDead && unit.Def.IsMilitary) soldiers.Add(unit.Id);
                }

                if (soldiers.Count > 0)
                {
                    QueueCommand(new MoveCommand
                    {
                        PlayerId = humanId,
                        UnitIds = soldiers.ToArray(),
                        Destination = new Vector2(22.0f, 17.0f),
                        AttackMove = true,
                        Formation = Formation.Line
                    });
                }

                SetSpeed(2);
            }
            else if (f == 720)
            {
                List<Unit> ownGroup = new List<Unit>();
                List<Unit> enemyGroup = new List<Unit>();
                string[] ownDefs = { "hoplite", "hoplite", "hoplite", "spartiate", "spartiate", "psiloi", "psiloi" };
                for (int i = 0; i < ownDefs.Length; i++)
                {
                    Unit unit = SpawnTrailerUnit(humanId, ownDefs[i], 18.0f + (i % 4) * 0.9f, 16.4f + (i / 4) * 1.1f);
                    if (unit != null) ownGroup.Add(unit);
                }

                Unit hero = SpawnTrailerUnit(humanId, "leonidas", 17.0f, 17.0f);
                if (hero != null) ownGroup.Add(hero);
                string[] enemyDefs = { "immortal", "immortal", "persian_spearman", "persian_spearman", "persian_spearman", "persian_archer", "persian_archer", "persian_archer" };
                for (int i = 0; i < enemyDefs.Length; i++)
                {
                    Unit unit = SpawnTrailerUnit(1, enemyDefs[i], 23.0f + (i % 4) * 0.9f, 15.8f + (i / 4) * 1.2f);
                    if (unit != null) enemyGroup.Add(unit);
                }

                if (ownGroup.Count > 0)
                {
                    int[] ids = new int[ownGroup.Count];
                    for (int i = 0; i < ids.Length; i++) ids[i] = ownGroup[i].Id;
                    if (enemyGroup.Count > 0)
                    {
                        QueueCommand(new AttackCommand { PlayerId = humanId, UnitIds = ids, TargetId = enemyGroup[0].Id });
                    }
                }

                if (enemyGroup.Count > 0 && ownGroup.Count > 2)
                {
                    int[] enemyIds = new int[enemyGroup.Count];
                    for (int i = 0; i < enemyIds.Length; i++) enemyIds[i] = enemyGroup[i].Id;
                    QueueCommand(new AttackCommand { PlayerId = 1, UnitIds = enemyIds, TargetId = ownGroup[2].Id });
                }

                Selection.SetUnits(new[] { ownGroup[0].Id, ownGroup[1].Id, ownGroup[2].Id, ownGroup[3].Id }, false);
            }
            else if (f == 780)
            {
                SpawnTrailerUnit(1, "persian_archer", 25.4f, 17.0f);
                SpawnTrailerUnit(1, "persian_archer", 25.6f, 18.2f);
                SpawnTrailerUnit(0, "psiloi", 18.4f, 18.2f);
            }
            else if (f == 900)
            {
                SetSpeed(1);
            }
            else if (f == 1200)
            {
                ToggleBottomHud();
                Unit shipA = SpawnTrailerUnit(humanId, "trireme", 18.5f, 36.9f);
                Unit shipB = SpawnTrailerUnit(humanId, "bireme", 21.5f, 36.7f);
                Unit shipC = SpawnTrailerUnit(humanId, "barge", 16.5f, 36.6f);
                Unit enemyA = SpawnTrailerUnit(1, "persian_heavy_ship", 29.5f, 36.8f);
                Unit enemyB = SpawnTrailerUnit(1, "persian_light_ship", 27.0f, 36.4f);
                List<int> ownShips = new List<int>();
                if (shipA != null) ownShips.Add(shipA.Id);
                if (shipB != null) ownShips.Add(shipB.Id);
                if (shipC != null) ownShips.Add(shipC.Id);
                if (ownShips.Count > 0)
                {
                    QueueCommand(new MoveCommand { PlayerId = humanId, UnitIds = ownShips.ToArray(), Destination = new Vector2(25.5f, 36.7f), Formation = Formation.Line });
                    Selection.SetUnits(ownShips, false);
                }

                List<int> enemyShips = new List<int>();
                if (enemyA != null) enemyShips.Add(enemyA.Id);
                if (enemyB != null) enemyShips.Add(enemyB.Id);
                if (enemyShips.Count > 0)
                {
                    QueueCommand(new MoveCommand { PlayerId = 1, UnitIds = enemyShips.ToArray(), Destination = new Vector2(19.5f, 36.7f), Formation = Formation.Line });
                }
            }
            else if (f == 1410) ToggleBottomHud();
            else if (f == 1440) ToggleDiplomacy();
            else if (f == 1500) ToggleDiplomacy();
            else if (f == 1510) ToggleEventLog();
            else if (f == 1560) ToggleEventLog();
            else if (f == 1580) ToggleHelp();
            else if (f == 1630) ToggleHelp();
            else if (f == 1640) OpenPauseMenu();
            else if (f == 1700) ResumeFromPauseMenu();
        }

        /// <summary>
        /// Updates the trailer camera using the specified f
        /// </summary>
        /// <param name="f">The </param>
        private void UpdateTrailerCamera(int f)
        {
            if (f < 630)
            {
                LerpTrailerCamera(f, 455, 630, 6.5f, 15.3f, 1.55f, 9.6f, 16.3f, 1.34f);
            }
            else if (f < 760)
            {
                LerpTrailerCamera(f, 630, 760, 9.6f, 16.3f, 1.34f, 21.5f, 17.0f, 1.62f);
            }
            else if (f < 1200)
            {
                LerpTrailerCamera(f, 760, 1200, 21.5f, 17.0f, 1.62f, 23.0f, 16.8f, 1.48f);
            }
            else if (f < 1410)
            {
                LerpTrailerCamera(f, 1200, 1410, 21.0f, 36.5f, 1.42f, 24.0f, 36.8f, 1.56f);
            }
            else
            {
                LerpTrailerCamera(f, 1410, 1799, 21.8f, 17.0f, 1.55f, 22.8f, 16.6f, 1.38f);
            }
        }

        /// <summary>
        /// Lerps the trailer camera using the specified f
        /// </summary>
        /// <param name="f">The </param>
        /// <param name="startFrame">The start frame</param>
        /// <param name="endFrame">The end frame</param>
        /// <param name="x0">The </param>
        /// <param name="y0">The </param>
        /// <param name="z0">The </param>
        /// <param name="x1">The </param>
        /// <param name="y1">The </param>
        /// <param name="z1">The </param>
        private void LerpTrailerCamera(int f, int startFrame, int endFrame, float x0, float y0, float z0,
            float x1, float y1, float z1)
        {
            float t = endFrame <= startFrame ? 1f : Math.Clamp((f - startFrame) / (float) (endFrame - startFrame), 0f, 1f);
            t = t * t * (3f - 2f * t);
            Camera.MoveTo(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t);
            Camera.SetZoom(z0 + (z1 - z0) * t);
        }

        // ------------------------------------------------------------------
        // Marketing trailer capture scenes (ALIS_RTS_TRAILER_SCENE)
        // ------------------------------------------------------------------
        /// <summary>
        /// Begins the trailer scene using the specified scene
        /// </summary>
        /// <param name="scene">The scene</param>
        private void BeginTrailerScene(string scene)
        {
            _trailerScene = scene;
            _trailerRevealAll = false;
            HideGameplayHud = false;
            Camera?.SetScreenMargins(0f, 0f, 0f, 0f);
            PauseMenuVisible = false;
            MissionMenuVisible = false;
            PlacingDefId = null;
            AttackMoveArmed = false;
            PatrolArmed = false;
            switch (scene)
            {
                case "ui":
                    Screen = GameScreen.MainMenu;
                    SelectedCampaign = 0;
                    SelectedMissionId = MissionCatalog.DefaultId;
                    break;
                case "city_sparta":
                    StartTrailerCityScene("lacedaemonians");
                    break;
                case "city_persia":
                    StartTrailerCityScene("persians");
                    break;
                case "city_egypt":
                    StartTrailerCityScene("egyptians");
                    break;
                case "units_land":
                    StartTrailerUnitsLandScene();
                    break;
                case "units_naval":
                    StartTrailerUnitsNavalScene();
                    break;
                case "battle_land":
                    StartTrailerBattleLandScene();
                    break;
                case "battle_naval":
                    StartTrailerBattleNavalScene();
                    break;
                default:
                    StartTrailerCityScene("lacedaemonians");
                    break;
            }
        }

        /// <summary>
        /// Builds the trailer mission using the specified template mission id
        /// </summary>
        /// <param name="templateMissionId">The template mission id</param>
        /// <returns>The mission</returns>
        private MissionDef BuildTrailerMission(string templateMissionId)
        {
            MissionDef template = GameDatabase.LoadMission(string.IsNullOrWhiteSpace(templateMissionId) ? MissionCatalog.DefaultId : templateMissionId);
            MissionDef mission = new MissionDef
            {
                Id = "trailer_" + templateMissionId,
                Name = template.Name,
                Briefing = template.Briefing,
                Weather = "clear",
                WindX = 0.35f,
                WindY = 0.14f,
                Map = new MapDef
                {
                    Width = template.Map.Width,
                    Height = template.Map.Height,
                    TileSize = template.Map.TileSize,
                    ChunkSize = template.Map.ChunkSize,
                    MapId = template.Map.MapId,
                    Tiles = new List<string>(template.Map.Tiles)
                },
                Nodes = new List<NodeDef>(),
                Players = new List<PlayerDef>(),
                InitialBuildings = new List<StartBuildingDef>(),
                InitialUnits = new List<StartUnitDef>(),
                Objectives = new List<ObjectiveDef>(),
                Triggers = new List<TriggerDef>(),
                Ais = new List<AiConfig>(),
                Ai = null
            };
            mission.Players.Add(new PlayerDef { Id = 0, Name = new LocalizedText("Lacedaemonians", "Lacedemonios", "Lacédémoniens"), Faction = "lacedaemonians", Human = true, Gold = 99999, Wood = 99999, Food = 99999 });
            mission.Players.Add(new PlayerDef { Id = 1, Name = new LocalizedText("Persians", "Persas", "Perses"), Faction = "persians", Human = false, Gold = 99999, Wood = 99999, Food = 99999 });
            mission.Players.Add(new PlayerDef { Id = 2, Name = new LocalizedText("Egyptians", "Egipcios", "Égyptiens"), Faction = "egyptians", Human = false, Gold = 99999, Wood = 99999, Food = 99999 });
            mission.Objectives.Add(new ObjectiveDef
            {
                Id = "trailer_hold",
                Primary = true,
                Kind = "SurviveTime",
                Amount = 3600f,
                Text = new LocalizedText("Forge your legend", "Forja tu leyenda", "Forgez votre légende")
            });
            return mission;
        }

        /// <summary>
        /// Activates the trailer mission using the specified mission
        /// </summary>
        /// <param name="mission">The mission</param>
        /// <param name="cameraX">The camera</param>
        /// <param name="cameraY">The camera</param>
        /// <param name="zoom">The zoom</param>
        /// <param name="hideHud">The hide hud</param>
        private void ActivateTrailerMission(MissionDef mission, float cameraX, float cameraY, float zoom, bool hideHud)
        {
            _missionDef = mission;
            World = SimWorld.Create(Database, mission, MissionSeed);
            World.DrainEvents();
            _mapHeight = mission.Map.Height;
            Camera.Resize(mission.Map.Width, mission.Map.Height);
            Camera.SetZoom(zoom);
            Camera.MoveTo(cameraX, cameraY);
            _views.SetCameraView(Camera);
            _views.Bind(World, _mapHeight);
            ApplyGraphicsProfile(false);
            Screen = GameScreen.InGame;
            Paused = false;
            Speed = 1;
            _accumulator = 0f;
            Selection.Clear();
            PlacingDefId = null;
            AttackMoveArmed = false;
            PatrolArmed = false;
            _hud.Reset();
            HideGameplayHud = hideHud;
            _views.SetCameraView(Camera);
        }

        /// <summary>
        /// Reveals the trailer field
        /// </summary>
        private void RevealTrailerField()
        {
            if (_trailerRevealAll && World != null)
            {
                World.VisibilityFor(0)?.Reveal(new Vector2(World.Map.Width * 0.5f, World.Map.Height * 0.5f), 2048f);
            }
        }

        /// <summary>
        /// Trailers the worker id using the specified faction
        /// </summary>
        /// <param name="faction">The faction</param>
        /// <returns>The string</returns>
        private string TrailerWorkerId(string faction)
        {
            foreach (UnitDef def in Database.Units)
            {
                if (def.Faction == faction && def.Class == "worker")
                {
                    return def.Id;
                }
            }

            return "helot";
        }

        /// <summary>
        /// Spawns the trailer ship using the specified owner id
        /// </summary>
        /// <param name="ownerId">The owner id</param>
        /// <param name="defId">The def id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The ship</returns>
        private Unit SpawnTrailerShip(int ownerId, string defId, float x, float y)
        {
            Unit ship = SpawnTrailerUnit(ownerId, defId, x, y);
            if (ship == null)
            {
                return null;
            }

            ship.Facing = 0f;
            if (ship.Def.CrewRequired <= 0)
            {
                return ship;
            }

            string faction = World.Player(ownerId).Faction;
            string workerDef = TrailerWorkerId(faction);
            List<int> crewIds = new List<int>();
            for (int i = 0; i < ship.Def.CrewRequired; i++)
            {
                Unit crew = SpawnTrailerUnit(ownerId, workerDef, x + 0.35f + i * 0.3f, y + 0.2f);
                if (crew != null)
                {
                    Vector2 deck = new Vector2(x + 0.35f + i * 0.3f, y + 0.2f);
                    crew.Pos = deck;
                    crew.PrevPos = deck;
                    crew.Anchor = deck;
                    crewIds.Add(crew.Id);
                }
            }

            if (crewIds.Count > 0)
            {
                World.Enqueue(new CrewCommand { PlayerId = ownerId, UnitIds = crewIds.ToArray(), TargetId = ship.Id });
            }

            return ship;
        }

        /// <summary>
        /// Spawns the trailer squad using the specified owner id
        /// </summary>
        /// <param name="ownerId">The owner id</param>
        /// <param name="defs">The defs</param>
        /// <param name="startX">The start</param>
        /// <param name="startY">The start</param>
        /// <param name="columns">The columns</param>
        /// <param name="stepX">The step</param>
        /// <param name="stepY">The step</param>
        /// <param name="facing">The facing</param>
        /// <param name="crewed">The crewed</param>
        /// <returns>The int array</returns>
        private int[] SpawnTrailerSquad(int ownerId, string[] defs, float startX, float startY, int columns, float stepX, float stepY, float facing, bool crewed)
        {
            List<int> ids = new List<int>();
            for (int i = 0; i < defs.Length; i++)
            {
                if (string.IsNullOrEmpty(defs[i]))
                {
                    continue;
                }

                float x = startX + (i % Math.Max(1, columns)) * stepX;
                float y = startY + (i / Math.Max(1, columns)) * stepY;
                Unit unit = SpawnTrailerUnit(ownerId, defs[i], x, y);
                if (unit == null)
                {
                    continue;
                }

                unit.Facing = facing;
                ids.Add(unit.Id);
                if (crewed && unit.Def.CrewRequired > 0)
                {
                    string faction = World.Player(ownerId).Faction;
                    string workerDef = TrailerWorkerId(faction);
                    List<int> crewIds = new List<int>();
                    for (int c = 0; c < unit.Def.CrewRequired; c++)
                    {
                        Unit crew = SpawnTrailerUnit(ownerId, workerDef, x + 0.3f + c * 0.28f, y + 0.25f);
                        if (crew != null)
                        {
                            crewIds.Add(crew.Id);
                        }
                    }

                    if (crewIds.Count > 0)
                    {
                        World.Enqueue(new CrewCommand { PlayerId = ownerId, UnitIds = crewIds.ToArray(), TargetId = unit.Id });
                    }
                }
            }

            return ids.ToArray();
        }

        /// <summary>
        /// Trailers the attack move using the specified owner id
        /// </summary>
        /// <param name="ownerId">The owner id</param>
        /// <param name="ids">The ids</param>
        /// <param name="destination">The destination</param>
        private void TrailerAttackMove(int ownerId, int[] ids, Vector2 destination)
        {
            if (ids == null || ids.Length == 0)
            {
                return;
            }

            World.Enqueue(new MoveCommand
            {
                PlayerId = ownerId,
                UnitIds = ids,
                Destination = destination,
                AttackMove = true,
                Formation = Formation.Free
            });
        }

        /// <summary>
        /// Trailers the footprint free using the specified occupied
        /// </summary>
        /// <param name="occupied">The occupied</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="bw">The bw</param>
        /// <param name="bh">The bh</param>
        /// <returns>The bool</returns>
        private bool TrailerFootprintFree(bool[,] occupied, int w, int h, int x, int y, int bw, int bh)
        {
            if (x < 1 || y < 1 || x + bw > w - 1 || y + bh > h - 1)
            {
                return false;
            }

            for (int yy = Math.Max(1, y - 2); yy <= Math.Min(h - 2, y + bh + 1); yy++)
            {
                for (int xx = Math.Max(1, x - 2); xx <= Math.Min(w - 2, x + bw + 1); xx++)
                {
                    if (occupied[xx, yy])
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Builds the trailer city using the specified faction
        /// </summary>
        /// <param name="faction">The faction</param>
        /// <param name="ownerId">The owner id</param>
        /// <param name="originX">The origin</param>
        /// <param name="originY">The origin</param>
        private void BuildTrailerCity(string faction, int ownerId, int originX, int originY)
        {
            const int width = 35;
            const int height = 19;
            BuildingDef wallDef = null;
            BuildingDef gateDef = null;
            BuildingDef towerDef = null;
            List<BuildingDef> traps = new List<BuildingDef>();
            List<BuildingDef> interior = new List<BuildingDef>();
            foreach (BuildingDef def in Database.Buildings)
            {
                if (!string.Equals(def.Faction, faction, StringComparison.Ordinal))
                {
                    continue;
                }

                if (def.IsGate)
                {
                    gateDef = def;
                }
                else if (def.IsTower)
                {
                    towerDef = def;
                }
                else if (def.IsWall && (wallDef == null || !def.Id.Contains("wooden")))
                {
                    wallDef = def;
                }
                else if (def.IsTrap)
                {
                    traps.Add(def);
                }
                else if (!def.IsWall && !def.IsGate && !def.IsTower)
                {
                    interior.Add(def);
                }
            }

            if (wallDef == null)
            {
                wallDef = Database.Buildings.FirstOrDefault(d => d.IsWall);
            }

            if (gateDef == null)
            {
                gateDef = Database.Buildings.FirstOrDefault(d => d.IsGate);
            }

            if (towerDef == null)
            {
                towerDef = Database.Buildings.FirstOrDefault(d => d.IsTower);
            }

            int gateCol = originX + width / 2;
            int gateRow = originY + height - 1;
            for (int y = originY; y < originY + height; y++)
            {
                for (int x = originX; x < originX + width; x++)
                {
                    bool perimeter = x == originX || x == originX + width - 1 || y == originY || y == originY + height - 1;
                    if (!perimeter)
                    {
                        continue;
                    }

                    bool corner = (x == originX || x == originX + width - 1) && (y == originY || y == originY + height - 1);
                    bool gateFlank = y == gateRow && (x == gateCol - 1 || x == gateCol + 1);
                    if (y == gateRow && x == gateCol && gateDef != null)
                    {
                        World.SpawnBuilding(gateDef.Id, ownerId, x, y, true);
                    }
                    else if ((corner || gateFlank) && towerDef != null)
                    {
                        World.SpawnBuilding(towerDef.Id, ownerId, x, y, true);
                    }
                    else if (wallDef != null)
                    {
                        World.SpawnBuilding(wallDef.Id, ownerId, x, y, true);
                    }
                }
            }

            interior.Sort((a, b) =>
            {
                int areaA = a.Width * a.Height;
                int areaB = b.Width * b.Height;
                if (areaA != areaB)
                {
                    return areaB.CompareTo(areaA);
                }

                return string.CompareOrdinal(a.Id, b.Id);
            });
            bool[,] occupied = new bool[width, height];
            foreach (BuildingDef def in interior)
            {
                bool placed = false;
                for (int y = 1; y + def.Height <= height - 1 && !placed; y++)
                {
                    for (int x = 1; x + def.Width <= width - 1; x++)
                    {
                        if (!TrailerFootprintFree(occupied, width, height, x, y, def.Width, def.Height))
                        {
                            continue;
                        }

                        World.SpawnBuilding(def.Id, ownerId, originX + x, originY + y, true);
                        for (int yy = y; yy < y + def.Height; yy++)
                        {
                            for (int xx = x; xx < x + def.Width; xx++)
                            {
                                occupied[xx, yy] = true;
                            }
                        }

                        placed = true;
                        break;
                    }
                }
            }

            for (int i = 0; i < traps.Count; i++)
            {
                int tx = gateCol + (i % 2 == 0 ? -3 - i : 3 + i);
                int ty = gateRow + 2 + (i / 2);
                if (tx > 0 && tx < World.Map.Width - 1 && ty < World.Map.Height - 1)
                {
                    World.SpawnBuilding(traps[i].Id, ownerId, tx, ty, true);
                }
            }
        }

        /// <summary>
        /// Starts the trailer city scene using the specified faction
        /// </summary>
        /// <param name="faction">The faction</param>
        private void StartTrailerCityScene(string faction)
        {
            MissionDef mission = BuildTrailerMission(MissionCatalog.TestingGroundsId);
            mission.Nodes.Add(new NodeDef { Kind = "wood", Col = 7, Row = 24, Amount = 70 });
            mission.Nodes.Add(new NodeDef { Kind = "wood", Col = 32, Row = 24, Amount = 70 });
            mission.Nodes.Add(new NodeDef { Kind = "gold", Col = 28, Row = 22, Amount = 99999 });
            ActivateTrailerMission(mission, 21.5f, 21.2f, 1.62f, true);
            BuildTrailerCity(faction, 0, 4, 1);
            string[] guards = faction == "lacedaemonians"
                ? new[] { "leonidas", "spartan_royal_guard", "spartan_myrmidon", "hoplite", "spartiate", "psiloi", "flute_player" }
                : faction == "persians"
                    ? new[] { "xerxes", "immortal", "noble", "persian_spearman", "persian_archer", "camel", "war_elephant" }
                    : new[] { "inaros", "pharaohs_guard", "egyptian_royal_medjay", "egyptian_archer", "nubian_mercenary", "egyptian_horse", "sacred_panther" };
            SpawnTrailerSquad(0, guards, 15.2f, 22.5f, 7, 1.62f, 1.5f, MathF.PI * 0.5f, false);
            string factionId = faction;
            string workerDef = TrailerWorkerId(factionId);
            int[] woodWorkers = SpawnTrailerSquad(0, new[] { workerDef, workerDef }, 8.0f, 24.0f, 2, 1.2f, 0f, 0f, false);
            int[] goldWorkers = SpawnTrailerSquad(0, new[] { workerDef }, 27.2f, 22.8f, 1, 0f, 0f, 0f, false);
            ResourceNode woodA = World.Nodes.FirstOrDefault(n => n.Kind == "wood" && n.Col == 7 && n.Row == 24);
            ResourceNode goldNode = World.Nodes.FirstOrDefault(n => n.Kind == "gold" && n.Col == 28 && n.Row == 22);
            if (woodA != null && woodWorkers.Length > 0)
            {
                World.Enqueue(new GatherCommand { PlayerId = 0, UnitIds = new[] { woodWorkers[0] }, NodeId = woodA.Id });
            }

            if (goldNode != null && goldWorkers.Length > 0)
            {
                World.Enqueue(new GatherCommand { PlayerId = 0, UnitIds = goldWorkers, NodeId = goldNode.Id });
            }

            BuildingDef siteDef = Database.Buildings.FirstOrDefault(d => d.Faction == factionId && d.Buildable && !d.RequiresGoldNode && !d.RequiresCoast && d.Width <= 2 && d.Height <= 2 && !d.IsTrap);
            if (siteDef != null)
            {
                Building site = World.SpawnBuilding(siteDef.Id, 0, 14, 25, false);
                int[] builder = SpawnTrailerSquad(0, new[] { workerDef }, 16.6f, 25.4f, 1, 0f, 0f, 0f, false);
                if (builder.Length > 0)
                {
                    World.Enqueue(new BuildCommand { PlayerId = 0, UnitIds = builder, BuildingId = site.Id });
                }
            }

            World.DrainEvents();
            _trailerRevealAll = true;
        }

        /// <summary>
        /// Starts the trailer units land scene
        /// </summary>
        private void StartTrailerUnitsLandScene()
        {
            MissionDef mission = BuildTrailerMission(MissionCatalog.TestingGroundsId);
            ActivateTrailerMission(mission, 21.2f, 10.2f, 1.03f, true);
            string[] factions = { "lacedaemonians", "persians", "egyptians" };
            int row = 0;
            foreach (string faction in factions)
            {
                int col = 0;
                foreach (UnitDef def in Database.Units)
                {
                    if (!string.Equals(def.Faction, faction, StringComparison.Ordinal) || def.IsNaval)
                    {
                        continue;
                    }

                    if (col >= 11)
                    {
                        col = 0;
                        row++;
                    }

                    Unit unit = SpawnTrailerUnit(0, def.Id, 10.5f + col * 2.15f, 4.2f + row * 2.15f);
                    if (unit != null)
                    {
                        unit.Facing = MathF.PI * 0.5f;
                    }

                    col++;
                }

                if (col > 0)
                {
                    row++;
                }
            }

            World.DrainEvents();
            _trailerRevealAll = true;
        }

        /// <summary>
        /// Starts the trailer units naval scene
        /// </summary>
        private void StartTrailerUnitsNavalScene()
        {
            MissionDef mission = BuildTrailerMission(MissionCatalog.TestingGroundsId);
            ActivateTrailerMission(mission, 40.4f, 25.3f, 1.64f, true);
            string[] factions = { "lacedaemonians", "persians", "egyptians" };
            int index = 0;
            foreach (string faction in factions)
            {
                foreach (UnitDef def in Database.Units)
                {
                    if (!string.Equals(def.Faction, faction, StringComparison.Ordinal) || !def.IsNaval)
                    {
                        continue;
                    }

                    Unit ship = SpawnTrailerShip(0, def.Id, 38.2f + (index % 3) * 2.15f, 22.2f + (index / 3) * 2.85f);
                    if (ship != null)
                    {
                        ship.Facing = 0f;
                    }

                    index++;
                }
            }

            World.DrainEvents();
            _trailerRevealAll = true;
        }

        /// <summary>
        /// Starts the trailer battle land scene
        /// </summary>
        private void StartTrailerBattleLandScene()
        {
            MissionDef mission = BuildTrailerMission(MissionCatalog.TestingGroundsId);
            ActivateTrailerMission(mission, 13.0f, 24.2f, 1.68f, false);
            BuildTrailerCity("lacedaemonians", 0, 4, 1);
            string[] spartans =
            {
                "hoplite", "hoplite", "spartiate", "spartiate", "spartan_royal_guard", "spartan_myrmidon",
                "psiloi", "psiloi", "leonidas", "flute_player", "horse", "battle_chariot", "battering_ram",
                "catapult", "siege_tower", "siege_ladders", "stationary_shield", "stationary_bow", "helot"
            };
            string[] persians =
            {
                "immortal", "immortal", "persian_spearman", "persian_spearman", "persian_archer", "persian_archer",
                "kara", "noble", "xerxes", "racer", "armoured_racer", "camel", "elephant", "war_elephant",
                "persian_battering_ram", "fire_acolyte"
            };
            string[] egyptians =
            {
                "nubian_mercenary", "inaros", "pharaohs_guard", "egyptian_archer", "priest_of_horus",
                "priest_of_anubis", "priestess_of_bastet", "sacred_panther", "mighty_nadsez", "egyptian_horse",
                "heavy_battle_chariot", "stone_thrower", "egyptian_battering_ram", "egyptian_nile_guard"
            };
            int[] own = SpawnTrailerSquad(0, spartans, 7.0f, 22.2f, 4, 1.9f, 1.6f, 0f, true);
            int[] enemyA = SpawnTrailerSquad(1, persians, 26.2f, 22.0f, 4, 1.8f, 1.6f, MathF.PI, true);
            int[] enemyB = SpawnTrailerSquad(2, egyptians, 26.5f, 27.8f, 4, 1.8f, 1.55f, MathF.PI, true);
            TrailerAttackMove(0, own, new Vector2(30f, 26.0f));
            TrailerAttackMove(1, enemyA, new Vector2(14.5f, 26.0f));
            TrailerAttackMove(2, enemyB, new Vector2(17.5f, 27.2f));
            World.DrainEvents();
            if (own.Length > 8)
            {
                Selection.SetUnits(new[] { own[8], own[0], own[1], own[4] }, false);
            }

            _trailerRevealAll = true;
        }

        /// <summary>
        /// Starts the trailer battle naval scene
        /// </summary>
        private void StartTrailerBattleNavalScene()
        {
            MissionDef mission = BuildTrailerMission("sparta_coast");
            ActivateTrailerMission(mission, 23.6f, 33.0f, 1.56f, true);
            List<int> own = new List<int>();
            List<int> persia = new List<int>();
            List<int> egypt = new List<int>();
            string[] factions = { "lacedaemonians", "persians", "egyptians" };
            for (int fi = 0; fi < factions.Length; fi++)
            {
                string faction = factions[fi];
                int slot = 0;
                foreach (UnitDef def in Database.Units)
                {
                    if (!string.Equals(def.Faction, faction, StringComparison.Ordinal) || !def.IsNaval)
                    {
                        continue;
                    }

                    float x = fi == 0 ? 12.8f + slot * 3.0f : fi == 1 ? 27.6f + slot * 3.0f : 18.8f + slot * 3.2f;
                    float y = fi == 2 ? 34.4f : 35.4f;
                    Unit ship = SpawnTrailerShip(fi, def.Id, x, y);
                    if (ship != null)
                    {
                        ship.Facing = fi == 1 ? MathF.PI : 0f;
                        if (fi == 0) own.Add(ship.Id);
                        else if (fi == 1) persia.Add(ship.Id);
                        else egypt.Add(ship.Id);
                    }

                    slot++;
                }
            }

            TrailerAttackMove(0, own.ToArray(), new Vector2(24.0f, 35.8f));
            TrailerAttackMove(1, persia.ToArray(), new Vector2(24.0f, 35.8f));
            TrailerAttackMove(2, egypt.ToArray(), new Vector2(24.0f, 35.2f));
            World.DrainEvents();
            _trailerRevealAll = true;
        }

        /// <summary>
        /// Runs the trailer scene script
        /// </summary>
        private void RunTrailerSceneScript()
        {
            int f = _frameCounter;
            switch (_trailerScene)
            {
                case "ui":
                    RunTrailerUiScene(f);
                    return;
                case "city_sparta":
                case "city_persia":
                case "city_egypt":
                    if (f < 90)
                    {
                        LerpTrailerCamera(f, 0, 90, 15.5f, 7.8f, 1.45f, 20.5f, 11.8f, 1.25f);
                    }
                    else if (f < 190)
                    {
                        LerpTrailerCamera(f, 90, 190, 20.5f, 11.8f, 1.25f, 22f, 10.6f, 0.93f);
                    }
                    else
                    {
                        LerpTrailerCamera(f, 190, 260, 22f, 10.6f, 0.93f, 23.3f, 10.9f, 0.99f);
                    }

                    RevealTrailerField();
                    return;
                case "units_land":
                    if (f < 110)
                    {
                        LerpTrailerCamera(f, 0, 110, 21.6f, 9.8f, 1.36f, 21.0f, 10.2f, 1.25f);
                    }
                    else
                    {
                        LerpTrailerCamera(f, 110, 250, 21.0f, 10.2f, 1.25f, 21.5f, 10.1f, 1.3f);
                    }

                    RevealTrailerField();
                    return;
                case "units_naval":
                    if (f < 90)
                    {
                        LerpTrailerCamera(f, 0, 90, 40.2f, 24.4f, 1.72f, 40.4f, 25.6f, 1.58f);
                    }
                    else
                    {
                        LerpTrailerCamera(f, 90, 179, 40.4f, 25.6f, 1.58f, 40.4f, 25.9f, 1.53f);
                    }

                    RevealTrailerField();
                    return;
                case "battle_land":
                    RunTrailerBattleLandScene(f);
                    RevealTrailerField();
                    return;
                case "battle_naval":
                    RunTrailerBattleNavalScene(f);
                    RevealTrailerField();
                    return;
            }
        }

        /// <summary>
        /// Runs the trailer ui scene using the specified f
        /// </summary>
        /// <param name="f">The </param>
        private void RunTrailerUiScene(int f)
        {
            if (f == 70) OpenCampaignSelect();
            else if (f == 100) CycleFactionSelection(1);
            else if (f == 135) CycleFactionSelection(1);
            else if (f == 170) CycleFactionSelection(1);
            else if (f == 200) ChooseFaction(0);
            else if (f == 240) CycleCampaign(1);
            else if (f == 280) CycleCampaign(1);
            else if (f == 320)
            {
                CycleCampaign(1);
                SelectCampaignMission("sparta_coast");
            }
            else if (f == 355) ToggleLanguage();
            else if (f == 415) ToggleLanguage();
            else if (f == 475) ToggleLanguage();
            else if (f == 520) OpenMultiplayer();
            else if (f == 545) LobbyOpenCreate();
            else if (f == 565)
            {
                MultiplayerNameInput.SetText("Aegean Host");
                Lobby.CreateGame("Aegean Host", 0, 0);
                Screen = GameScreen.Multiplayer;
            }
            else if (f == 595) LobbyAddAi();
            else if (f == 620) LobbyAddAi();
            else if (f == 645) LobbyAddAi();
            else if (f == 675) LobbyCycleFaction(1, 1);
            else if (f == 695) LobbyCycleFaction(2, 1);
        }

        /// <summary>
        /// Runs the trailer battle land scene using the specified f
        /// </summary>
        /// <param name="f">The </param>
        private void RunTrailerBattleLandScene(int f)
        {
            if (f == 90)
            {
                HideGameplayHud = true;
            }

            if (f == 130)
            {
                int[] waveA = SpawnTrailerSquad(0, new[] { "hoplite", "spartiate", "psiloi" }, 7.5f, 27.5f, 3, 1.4f, 0f, 0f, true);
                int[] waveB = SpawnTrailerSquad(1, new[] { "immortal", "persian_archer", "persian_spearman" }, 30.5f, 26.5f, 3, 1.3f, 0f, MathF.PI, true);
                TrailerAttackMove(0, waveA, new Vector2(28f, 26f));
                TrailerAttackMove(1, waveB, new Vector2(16f, 26f));
            }
            else if (f == 240)
            {
                int[] waveA = SpawnTrailerSquad(0, new[] { "hoplite", "spartan_royal_guard", "horse" }, 8.0f, 24.0f, 3, 1.4f, 0f, 0f, true);
                int[] waveB = SpawnTrailerSquad(2, new[] { "pharaohs_guard", "egyptian_archer", "heavy_battle_chariot" }, 32.0f, 29.0f, 3, 1.4f, 0f, MathF.PI, true);
                TrailerAttackMove(0, waveA, new Vector2(26f, 27f));
                TrailerAttackMove(2, waveB, new Vector2(17f, 27f));
            }
            else if (f == 360)
            {
                int[] waveA = SpawnTrailerSquad(0, new[] { "spartiate", "hoplite", "catapult" }, 9.0f, 28.5f, 3, 1.5f, 0f, 0f, true);
                int[] waveB = SpawnTrailerSquad(1, new[] { "persian_spearman", "persian_archer", "war_elephant" }, 32.0f, 24.5f, 3, 1.4f, 0f, MathF.PI, true);
                TrailerAttackMove(0, waveA, new Vector2(28f, 27f));
                TrailerAttackMove(1, waveB, new Vector2(15f, 26f));
            }

            if (f < 110)
            {
                LerpTrailerCamera(f, 0, 110, 11.5f, 24.2f, 1.68f, 15.5f, 25.0f, 1.48f);
            }
            else if (f < 300)
            {
                LerpTrailerCamera(f, 110, 300, 15.5f, 25.0f, 1.48f, 23.0f, 25.8f, 1.32f);
            }
            else if (f < 430)
            {
                LerpTrailerCamera(f, 300, 430, 23.0f, 25.8f, 1.32f, 21.5f, 23.5f, 1.12f);
            }
            else
            {
                LerpTrailerCamera(f, 430, 539, 21.5f, 23.5f, 1.12f, 23.5f, 13.6f, 0.86f);
            }
        }

        /// <summary>
        /// Runs the trailer battle naval scene using the specified f
        /// </summary>
        /// <param name="f">The </param>
        private void RunTrailerBattleNavalScene(int f)
        {
            if (f == 120)
            {
                Unit a = SpawnTrailerShip(0, "trireme", 15.5f, 32.8f);
                Unit b = SpawnTrailerShip(1, "persian_heavy_ship", 32.5f, 32.8f);
                if (a != null) TrailerAttackMove(0, new[] { a.Id }, new Vector2(24f, 35.5f));
                if (b != null) TrailerAttackMove(1, new[] { b.Id }, new Vector2(24f, 35.5f));
            }
            else if (f == 230)
            {
                Unit a = SpawnTrailerShip(2, "egyptian_heavy_ship", 22.4f, 33.0f);
                if (a != null) TrailerAttackMove(2, new[] { a.Id }, new Vector2(24f, 35.5f));
            }

            if (f < 140)
            {
                LerpTrailerCamera(f, 0, 140, 22.8f, 33.4f, 1.64f, 24.6f, 33.2f, 1.52f);
            }
            else if (f < 300)
            {
                LerpTrailerCamera(f, 140, 300, 24.6f, 33.2f, 1.52f, 25.6f, 33.2f, 1.58f);
            }
            else
            {
                LerpTrailerCamera(f, 300, 419, 25.6f, 33.2f, 1.58f, 23.6f, 33.3f, 1.46f);
            }
        }

        /// <summary>Optional screenshot automation for visual checks (environment variable ALIS_RTS_SHOT).</summary>
        private void ProcessAutoShot()
        {
            _frameCounter++;
            if (string.IsNullOrEmpty(_autoShotPath) || _frameCounter != _autoShotFrame)
            {
                return;
            }

            Context.GraphicManager.CaptureFramePath = _autoShotPath;
            Context.GraphicManager.CaptureFrameDelay = 1;
            Context.GraphicManager.ExitAfterCapture = true;
            _autoShotPath = null;
        }

        /// <summary>Stops all audio voices when the scene exits.</summary>
        /// <param name="self">The owning entity.</param>
        public void OnExit(IGameObject self)
        {
            Context.GraphicManager?.SetCursorVisible(true);
            CloseNetworkSession();
            _views?.ClearAll();
            TextureUploader.ClearSpriteTextureCache();
            if (_audio != null)
            {
                _audio.Dispose();
                _audio = null;
            }
        }

        /// <summary>Runs right before the engine renders the scene and the UI overlay.</summary>
        /// <param name="self">The owning entity.</param>
        public void OnBeforeDraw(IGameObject self)
        {
            if (!_initialized)
            {
                return;
            }

            UpdateLayout();
            _views.SetCameraView(Camera);
            _views.Sync(_lastRealDt);
            Camera.Apply(_cameraEntity);

            _frame.ViewportWidth = _viewportW;
            _frame.ViewportHeight = _viewportH;
            _frame.WindowLeft = -_layout.OffsetX / MathF.Max(0.0001f, _layout.Scale);
            _frame.WindowTop = -_layout.OffsetY / MathF.Max(0.0001f, _layout.Scale);
            _frame.WindowWidth = _windowLogicalWidth / MathF.Max(0.0001f, _layout.Scale);
            _frame.WindowHeight = _windowLogicalHeight / MathF.Max(0.0001f, _layout.Scale);
            _frame.PointerX = _pointerX;
            _frame.PointerY = _pointerY;
            _frame.HasPointer = _hasPointer;
            _frame.PointerSim = _pointerSim;
            _frame.Paused = Paused;
            _frame.Speed = Speed;
            _frame.PlacingDefId = PlacingDefId;
            _frame.AttackMoveArmed = AttackMoveArmed;
            _frame.PatrolArmed = PatrolArmed;
            if (_formationDragActive)
            {
                UpdateFormationDrag(_pointerSim);
            }

            _frame.FormationPreviewActive = FormationPreviewActive && !HasBlockingOverlay;
            _frame.FormationPreviewDestination = _formationDragDestination;
            _frame.FormationPreviewFacing = _formationDragPreviewFacing;
            _frame.FormationPreviewFormation = _formationDragFormation;
            _frame.FormationPreviewSlots = _frame.FormationPreviewActive ? _formationDragSlots : Array.Empty<Vector2>();
            _frame.HelpVisible = HelpVisible;
            _frame.DebugVisible = DebugVisible;
            _frame.AltHeld = (Context.Modifiers & KeyModifiers.Alt) != 0;
            _frame.DebugText = _debugText;
            _frame.RealFps = _fpsSmooth;
            _frame.BoxSelecting = _leftDownOnWorld && Vector2.Distance(_dragStartScreen, _dragCurrentScreen) > 6f;
            _frame.BoxStartX = _dragStartScreen.X;
            _frame.BoxStartY = _dragStartScreen.Y;
            _frame.BoxCurrentX = _dragCurrentScreen.X;
            _frame.BoxCurrentY = _dragCurrentScreen.Y;
            _hud.Build(Context.Ui, _frame);
            Context.Ui.Transform(_layout.Scale, _layout.OffsetX, _layout.OffsetY);
        }

        /// <summary>Buffers a key press for the next update.</summary>
        /// <param name="info">Key metadata.</param>
        public void OnPressKey(KeyEventInfo info) => _pressedQueue.Add(info);

        /// <summary>Records keys held down this frame (WASD / arrows camera panning).</summary>
        /// <param name="info">Key metadata.</param>
        public void OnHoldKey(KeyEventInfo info) => _heldNow.Add(info.Key);

        /// <summary>Key releases need no extra state.</summary>
        /// <param name="info">Key metadata.</param>
        public void OnReleaseKey(KeyEventInfo info)
        {
        }

        // ------------------------------------------------------------------
        // Setup
        // ------------------------------------------------------------------

        /// <summary>
        /// Initializes the self
        /// </summary>
        /// <param name="self">The self</param>
        private void Initialize(IGameObject self)
        {
            GameObject gameObject = (GameObject) self;
            _scene = gameObject.Scene;

            Profile = Persistence.ProfileStore.Load();
            if (Environment.GetEnvironmentVariable("ALIS_RTS_CAPTURE") == "1")
            {
                Profile.Windowed = true;
                Profile.Resolution = "1280x720";
                Profile.FpsLimit = 30;
                Profile.PauseOnFocusLost = false;
                if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ALIS_RTS_LANG")))
                {
                    Profile.Language = "en";
                }
            }

            SelectedProfileName = Profile.ProfileName;
            ProfileNameInput.SetText(Profile.ProfileName);
            Lobby = new LocalLobby(Profile.ProfileName);
            MultiplayerNameInput.SetText(Lobby.GameName);
            ResetMultiplayerAddressInputs();
            TextureUploader.ResourceScaleProvider = ResolveTextureScale;
            string resolutionEnv = Environment.GetEnvironmentVariable("ALIS_RTS_RESOLUTION");
            if (!string.IsNullOrWhiteSpace(resolutionEnv) && GraphicsOptions.IsSupportedResolution(resolutionEnv.Trim()))
            {
                Profile.Resolution = resolutionEnv.Trim().ToLowerInvariant();
            }

            ApplyResolutionFromProfile(false);
            string envLanguage = Environment.GetEnvironmentVariable("ALIS_RTS_LANG");
            Loc.SetLanguage(!string.IsNullOrWhiteSpace(envLanguage) ? envLanguage : Profile.Language);
            _audio = new GameAudio(Profile, null, Environment.GetEnvironmentVariable("ALIS_RTS_NO_AUDIO") != "1");
            PlayProfilePreferences();
            _demoMode = Environment.GetEnvironmentVariable("ALIS_RTS_DEMO") == "1";
            _trailerMode = Environment.GetEnvironmentVariable("ALIS_RTS_TRAILER") == "1";
            string recordPath = Environment.GetEnvironmentVariable("ALIS_RTS_RECORD");
            if (!string.IsNullOrWhiteSpace(recordPath) && Context?.GraphicManager != null)
            {
                Context.GraphicManager.RecordRawPath = recordPath;
                int.TryParse(Environment.GetEnvironmentVariable("ALIS_RTS_RECORD_FRAMES"), out int recordFrames);
                Context.GraphicManager.RecordFrameLimit = Math.Max(0, recordFrames);
                Context.GraphicManager.ExitAfterRecord = recordFrames > 0;
            }

            _autoShotPath = Environment.GetEnvironmentVariable("ALIS_RTS_SHOT");
            string shotFrame = Environment.GetEnvironmentVariable("ALIS_RTS_SHOT_FRAME");
            if (!string.IsNullOrEmpty(shotFrame) && int.TryParse(shotFrame, out int parsedFrame) && parsedFrame > 0)
            {
                _autoShotFrame = parsedFrame;
            }

            UpdateLayout(true);

            Database = GameDatabase.LoadDefault();
            Dialogue = new CampaignDialogue();
            Cinematic = new CinematicDirector();
            string missionId = Environment.GetEnvironmentVariable("ALIS_RTS_MISSION") ?? Profile.SelectedMission ?? Missions.MissionCatalog.DefaultId;
            if (Missions.MissionCatalog.FindTemplate(missionId) == null)
            {
                missionId = Missions.MissionCatalog.DefaultId;
            }

            CurrentMissionId = missionId;
            CurrentIsSkirmish = false;
            _missionDef = GameDatabase.LoadMission(missionId);
            _mapHeight = _missionDef.Map.Height;

            Camera = new CameraRig(_viewportW, _viewportH, _missionDef.Map.Width, _missionDef.Map.Height);
            Camera.SetScreenMargins(0f, TopPlayfieldInset, 0f, BottomPlayfieldInset);
            Camera.Resize(_missionDef.Map.Width, _missionDef.Map.Height);
            _cameraEntity = _scene.Create<Transform, Camera>(
                new Transform(new Vector2F(Camera.CenterX, _mapHeight - Camera.CenterY), 0f, new Vector2F(1f, 1f)),
                new Camera(Context, new Vector2F(Camera.CenterX, _mapHeight - Camera.CenterY), new Vector2F(_viewportW / Camera.Zoom, _viewportH / Camera.Zoom)));

            _views = new ViewSync(Context, _scene, Database);
            _hud = new HudController(this);
            ApplyGraphicsProfile(false);
            _initialized = true;
            SelectedCampaign = FrontEndCatalog.CampaignIndexForMission(CurrentMissionId);
            SelectedMissionId = CurrentMissionId;
            CustomFactionIndex = SelectedCampaign;
            StartMission();
            string screenEnv = Environment.GetEnvironmentVariable("ALIS_RTS_SCREEN");
            if (!string.IsNullOrWhiteSpace(screenEnv))
            {
                ApplyStartupScreen(screenEnv.Trim().ToLowerInvariant());
            }
            else if (_trailerMode)
            {
                Screen = GameScreen.MainMenu;
            }
            else if (_demoMode || !string.IsNullOrEmpty(_autoShotPath))
            {
                Screen = GameScreen.InGame;
            }
            else
            {
                Screen = GameScreen.MainMenu;
            }

            string trailerScene = Environment.GetEnvironmentVariable("ALIS_RTS_TRAILER_SCENE");
            if (!string.IsNullOrWhiteSpace(trailerScene))
            {
                BeginTrailerScene(trailerScene.Trim().ToLowerInvariant());
            }

            ApplyDocumentationStaging();
#if DEBUG
            string debugPanelEnv = Environment.GetEnvironmentVariable("ALIS_RTS_DEBUG_PANEL");
            string debugValidateEnv = Environment.GetEnvironmentVariable("ALIS_RTS_DEBUG_VALIDATE");
            if (debugPanelEnv == "1" || debugValidateEnv == "1")
            {
                if (!DebugPanelVisible)
                {
                    ToggleDebugPanel();
                }

                if (debugValidateEnv == "1")
                {
                    RunDebugValidation();
                }
            }
#endif
            UpdateLayout(true);
            GameBuild.Trace($"startup mode={GameBuild.ModeLabel} unlockAll={GameBuild.UnlockAllContent} profile={Profile.ProfileName} language={Loc.CurrentCode} difficulty={Profile.Difficulty} resolution={Profile.Resolution} window={_windowLogicalWidth}x{_windowLogicalHeight} framebuffer={FramebufferWidth}x{FramebufferHeight} mission={CurrentMissionId} screen={Screen} demo={_demoMode} autoshot={!string.IsNullOrEmpty(_autoShotPath)}");
        }

        /// <summary>
        /// Updates the layout using the specified force
        /// </summary>
        /// <param name="force">The force</param>
        private void UpdateLayout(bool force = false)
        {
            int windowWidth = 1280;
            int windowHeight = 720;
            if (Context?.GraphicManager != null)
            {
                windowWidth = Context.GraphicManager.WindowWidth;
                windowHeight = Context.GraphicManager.WindowHeight;
            }

            if (windowWidth <= 0 || windowHeight <= 0)
            {
                Vector2F configured = Context?.Setting.Graphic.WindowSize ?? new Vector2F(1280, 720);
                windowWidth = configured.X > 0 ? (int) configured.X : 1280;
                windowHeight = configured.Y > 0 ? (int) configured.Y : 720;
            }

            windowWidth = Math.Max(1, windowWidth);
            windowHeight = Math.Max(1, windowHeight);
            _windowLogicalWidth = windowWidth;
            _windowLogicalHeight = windowHeight;
            ScreenLayout next = Screen == GameScreen.InGame
                ? ScreenLayoutCalculator.Gameplay(windowWidth, windowHeight, Profile?.UiScale ?? 1f)
                : ScreenLayoutCalculator.FrontEnd(windowWidth, windowHeight);
            bool changed = force || MathF.Abs(next.Scale - _layout.Scale) > 0.0001f ||
                           MathF.Abs(next.OffsetX - _layout.OffsetX) > 0.01f ||
                           MathF.Abs(next.OffsetY - _layout.OffsetY) > 0.01f ||
                           next.LogicalWidth != _layout.LogicalWidth || next.LogicalHeight != _layout.LogicalHeight;
            if (!changed)
            {
                return;
            }

            int previousWidth = _viewportW;
            int previousHeight = _viewportH;
            _layout = next;
            _viewportW = next.LogicalWidth;
            _viewportH = next.LogicalHeight;
            if (Camera != null)
            {
                Camera.SetScreenMargins(0f, TopPlayfieldInset, 0f, BottomPlayfieldInset);
                if (previousWidth != _viewportW || previousHeight != _viewportH)
                {
                    Camera.SetViewportSize(_viewportW, _viewportH);
                }
            }
        }

        /// <summary>Applies the resolution stored in the active profile to the native window.</summary>
        /// <param name="announce">True to publish a status message in the options screen.</param>
        public void ApplyResolutionFromProfile(bool announce)
        {
            string resolution = Profile?.Resolution ?? "1280x720";
            if (!ScreenLayoutCalculator.TryParseResolution(resolution, out int width, out int height))
            {
                width = 1280;
                height = 720;
            }

            if (Context?.GraphicManager != null)
            {
                bool windowed = Profile == null || Profile.Windowed;
                Context.GraphicManager.SetFullscreen(!windowed);
                if (windowed)
                {
                    if (Context.GraphicManager.IsFullscreen)
                    {
                        _pendingWindowedWidth = width;
                        _pendingWindowedHeight = height;
                    }
                    else
                    {
                        _pendingWindowedWidth = 0;
                        _pendingWindowedHeight = 0;
                        Context.GraphicManager.ResizeWindow(width, height);
                    }
                }
                else
                {
                    _pendingWindowedWidth = 0;
                    _pendingWindowedHeight = 0;
                }
            }

            UpdateLayout(true);
            if (announce)
            {
                FrontEndStatus = Loc.T("options.resolution_applied", resolution);
            }
        }

        /// <summary>
        ///     Pushes the active profile's graphics options into the renderer: contrast uniforms,
        ///     texture quality scale, shadows, water reflections/refraction, particles, footprints
        ///     and dynamic lights.
        /// </summary>
        /// <param name="reloadTextures">True to invalidate existing sprite textures for the new quality scale.</param>
        public void ApplyGraphicsProfile(bool reloadTextures)
        {
            if (Profile == null)
            {
                return;
            }

            ApplyFpsLimit();
            float contrast = Math.Clamp(Profile.Contrast, 0.7f, 1.3f);
            Sprite.GlobalContrast = contrast;
            WorldEffectsRenderer.GlobalContrast = contrast;
            TextureUploader.ResourceScaleProvider = ResolveTextureScale;
            if (_views != null)
            {
                _views.ParticlesEnabled = Profile.ParticlesEnabled;
                _views.FootprintsEnabled = Profile.Footprints;
                _views.ParticleDensity = Profile.ParticleDensity;
                _views.ParticleSize = Profile.ParticleSize;
                _views.ParticleLifetime = Profile.ParticleLifetime;
                _views.ParticleSpeed = Profile.ParticleSpeed;
                _views.ParticleOpacity = Profile.ParticleOpacity;
                _views.ParticleBudget = Profile.ParticleBudget;
                _views.ParticleWind = Profile.ParticleWind;
                _views.ShadowsQuality = Profile.ShadowsQuality;
                _views.ShadowOpacity = Profile.ShadowOpacity;
                _views.ShadowSoftness = Profile.ShadowSoftness;
                _views.ShadowSize = Profile.ShadowSize;
                _views.ShadowOffsetX = Profile.ShadowOffsetX;
                _views.ShadowOffsetY = Profile.ShadowOffsetY;
                _views.WaterReflections = Profile.WaterReflections;
                _views.WaterRefraction = Profile.WaterRefraction;
                if (reloadTextures)
                {
                    _views.RefreshSpriteTextures();
                }
            }
        }

        /// <summary>Pushes the active profile's frame-rate cap into the engine loop immediately.</summary>
        public void ApplyFpsLimit()
        {
            if (Profile == null)
            {
                return;
            }

            int fps = GraphicsOptions.NormalizeFpsLimit(Profile.FpsLimit);
            Profile.FpsLimit = fps;
            if (Context?.Setting == null)
            {
                return;
            }

            GraphicSetting graphic = Context.Setting.Graphic;
            if (Math.Abs(graphic.TargetFrames - fps) > 0.001)
            {
                graphic.TargetFrames = fps;
                Context.Setting.Graphic = graphic;
            }
        }

        /// <summary>Cycles the frame-rate cap through 30, 60 and 120 FPS and applies it live.</summary>
        /// <param name="direction">+1 for the next cap, -1 for the previous one.</param>
        public void CycleFpsLimit(int direction = 1)
        {
            int next = GraphicsOptions.CycleFpsLimit(Profile.FpsLimit, direction);
            if (next == Profile.FpsLimit)
            {
                return;
            }

            Profile.FpsLimit = next;
            Persistence.ProfileStore.Save(Profile);
            ApplyFpsLimit();
            FrontEndStatus = Loc.T("options.fps_applied", next);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>
        /// Resolves the texture scale using the specified resource name
        /// </summary>
        /// <param name="resourceName">The resource name</param>
        /// <returns>The float</returns>
        private float ResolveTextureScale(string resourceName)
        {
            return GraphicsOptions.TextureScaleForResource(resourceName, Profile);
        }

        /// <summary>
        /// Qualities the preset label using the specified quality
        /// </summary>
        /// <param name="quality">The quality</param>
        /// <returns>The string</returns>
        private static string QualityPresetLabel(string quality)
        {
            switch (quality)
            {
                case "low": return Loc.T("options.quality_low");
                case "medium": return Loc.T("options.quality_medium");
                default: return Loc.T("options.quality_high");
            }
        }

        /// <summary>
        /// Marks the custom quality
        /// </summary>
        private void MarkCustomQuality()
        {
            if (Profile != null)
            {
                Profile.Quality = "custom";
            }
        }

        /// <summary>
        /// Applies the startup screen using the specified screen
        /// </summary>
        /// <param name="screen">The screen</param>
        private void ApplyStartupScreen(string screen)
        {
            GameBuild.Trace($"startup_screen requested={screen}");
            switch (screen)
            {
                case "main":
                case "mainmenu":
                    Screen = GameScreen.MainMenu;
                    break;
                case "profile":
                    Screen = GameScreen.MainMenu;
                    if (!ProfilePanelVisible)
                    {
                        ToggleProfilePanel();
                    }

                    break;
                case "faction":
                case "factions":
                case "campaign":
                case "missions":
                    Screen = GameScreen.FactionSelect;
                    SelectedCampaign = FrontEndCatalog.CampaignIndexForMission(CurrentMissionId);
                    SelectedMissionId = Missions.MissionCatalog.Find(CurrentMissionId) != null ? CurrentMissionId : Missions.MissionCatalog.DefaultId;
                    break;
                case "campaign-select":
                case "campaign-missions":
                case "mission-select":
                    Screen = GameScreen.CampaignSelect;
                    SelectedCampaign = FrontEndCatalog.CampaignIndexForMission(CurrentMissionId);
                    SelectedMissionId = Missions.MissionCatalog.Find(CurrentMissionId) != null ? CurrentMissionId : Missions.MissionCatalog.DefaultId;
                    break;
                case "loading":
                    Screen = GameScreen.Loading;
                    StartCinematicForCurrentMission();
                    break;
                case "custom":
                case "customgame":
                    Screen = GameScreen.CustomGame;
                    break;
                case "options":
                    Screen = GameScreen.Options;
                    OptionsTab = 0;
                    if (int.TryParse(Environment.GetEnvironmentVariable("ALIS_RTS_OPTIONS_TAB"), out int requestedTab))
                    {
                        OptionsTab = ((requestedTab % 6) + 6) % 6;
                    }

                    break;
                case "load":
                case "loadgame":
                    Screen = GameScreen.LoadGame;
                    break;
                case "save":
                case "savegame":
                    Screen = GameScreen.InGame;
                    OpenSaveGame();
                    break;
                case "credits":
                    Screen = GameScreen.Credits;
                    break;
                case "multiplayer":
                    Screen = GameScreen.Multiplayer;
                    break;
                case "wiki":
                case "encyclopedia":
                    Screen = GameScreen.Wiki;
                    _wikiReturnScreen = GameScreen.MainMenu;
                    _wikiOpenedFromGame = false;
                    if (int.TryParse(Environment.GetEnvironmentVariable("ALIS_RTS_WIKI_CAT"), out int wikiCat))
                    {
                        WikiCategoryIndex = Math.Clamp(wikiCat, 0, WikiCatalog.CategoryCount - 1);
                    }

                    if (int.TryParse(Environment.GetEnvironmentVariable("ALIS_RTS_WIKI_ENTRY"), out int wikiEntry))
                    {
                        WikiEntryIndex = Math.Max(0, wikiEntry);
                    }

                    break;
                case "pause":
                    Screen = GameScreen.InGame;
                    OpenPauseMenu();
                    break;
                case "chat":
                    Screen = GameScreen.InGame;
                    ToggleChat();
                    break;
                case "diplomacy":
                    Screen = GameScreen.InGame;
                    ToggleDiplomacy();
                    break;
                case "hidden":
                case "hud-hidden":
                    Screen = GameScreen.InGame;
                    ToggleBottomHud();
                    break;
                case "eventlog":
                case "event-log":
                    Screen = GameScreen.InGame;
                    ToggleEventLog();
                    break;
                case "help":
                    Screen = GameScreen.InGame;
                    ToggleHelp();
                    break;
                case "mp-create":
                    Screen = GameScreen.Multiplayer;
                    LobbyOpenCreate();
                    break;
                case "mp-join":
                    Screen = GameScreen.Multiplayer;
                    LobbyOpenJoin();
                    break;
                case "mp-room":
                    Screen = GameScreen.Multiplayer;
                    LobbyOpenCreate();
                    LobbyCreateFromInput();
                    LobbyAddAi();
                    LobbyCycleFaction(0, 1);
                    break;
                case "retrain-designer":
                    Screen = GameScreen.InGame;
                    foreach (Unit candidate in World.Units)
                    {
                        if (candidate.IsDead || candidate.OwnerId != World.LocalPlayerId || !UnitDesigner.CanDesign(candidate.Def))
                        {
                            continue;
                        }

                        Building trainer = World.FindRetrainBuilding(World.LocalPlayerId, candidate.DefId, candidate.Loadout);
                        if (trainer == null)
                        {
                            continue;
                        }

                        Selection.SetUnits(new[] { candidate.Id }, false);
                        OpenRetrainDesigner();
                        if (DesignerRetraining)
                        {
                            break;
                        }
                    }

                    break;
                case "designer":
                    Screen = GameScreen.InGame;
                    bool opened = false;
                    foreach (Building building in World.Buildings)
                    {
                        if (building.IsDead || building.OwnerId != World.LocalPlayerId || !building.Complete)
                        {
                            continue;
                        }

                        foreach (string trainId in building.Def.Trains)
                        {
                            if (Database.TryUnit(trainId, out UnitDef trainDef) && UnitDesigner.CanDesign(trainDef))
                            {
                                Selection.SelectBuilding(building.Id);
                                OpenUnitDesigner(building.Id, trainId);
                                opened = true;
                                break;
                            }
                        }

                        if (opened) break;
                    }

                    break;
                default:
                    Screen = GameScreen.InGame;
                    break;
            }
        }

        /// <summary>
        /// Starts the mission
        /// </summary>
        private void StartMission()
        {
            if (!IsNetworkMatch)
            {
                if (_missionDef?.Ai != null)
                {
                    _missionDef.Ai.Difficulty = string.IsNullOrEmpty(Profile?.Difficulty) ? "normal" : Profile.Difficulty;
                }

                if (_missionDef?.Ais != null && !string.IsNullOrEmpty(Profile?.Difficulty))
                {
                    for (int i = 0; i < _missionDef.Ais.Count; i++)
                    {
                        _missionDef.Ais[i].Difficulty = Profile.Difficulty;
                    }
                }
            }

            World = SimWorld.Create(Database, _missionDef, MissionSeed);
            if (_networkAttachPending && _network != null)
            {
                World.SetLocalPlayer(_networkLocalOwnerId);
            }

            ApplyProfileCampaignUnlocks();
#if DEBUG
            ApplyDebugUnlocks();
#endif
            LastMissionStars = 0;
            LastUnlocks = null;
            World.DrainEvents(); // discard initial spawn events; views are built by diffing state
            _mapHeight = _missionDef.Map.Height;
            Camera.Resize(_missionDef.Map.Width, _missionDef.Map.Height);
            Camera.SetZoom(1.6f);
            FocusCameraOnHome();
            _views.SetCameraView(Camera);
            _views.Bind(World, _mapHeight);
            ApplyGraphicsProfile(false);

            Selection.Clear();
            PlacingDefId = null;
            AttackMoveArmed = false;
            PatrolArmed = false;
            CancelFormationDrag();
            EventLogVisible = false;
            Paused = false;
            Speed = _demoMode ? 4 : 1;
            _combatHeat = 0f;
            _audioMusicBand = 0;
            _workSoundTimer = 0f;
            _pressureTimer = 0f;
            _accumulator = 0f;
            _leftDownOnWorld = false;
            _pressedQueue.Clear();
            _lastClickEntityId = -1;
            DesignerUnitId = null;
            DesignerBuildingId = -1;
            DesignerRetraining = false;
            _designerRetrainUnitIds.Clear();
            MissionMenuVisible = false;
            PauseMenuVisible = false;
            ClearConfirmation();
            ChatVisible = false;
            DiplomacyVisible = false;
            ChatAlliesOnly = false;
            BottomHudHidden = false;
            ChatInput.Clear();
            _chatLog.Clear();
            _diplomacyGold = 0;
            _diplomacyWood = 0;
            _diplomacyFood = 0;
            BuildPalettePage = 0;
            _groups.Clear();
            _idleWorkerCursor = 0;
            _selectVoiceCounter = 0;
            BuildingCommandPage = 0;
            _hud.Reset();
            _hud.AddLocalizedNotification(_missionDef.Briefing, AlertKind.Info);
            _hud.AddLocalizedNotification("notify.main_objective", AlertKind.Info);
            if (_networkAttachPending && _network != null)
            {
                _networkAttachPending = false;
                _network.AttachMatchWorld(World, _networkLocalOwnerId);
            }

            GameBuild.Trace($"mission_start mission={(CurrentIsSkirmish ? "skirmish" : CurrentMissionId)} template={_skirmishTemplate} faction={_skirmishFaction} difficulty={(CurrentIsSkirmish ? _skirmishDifficulty : Profile?.Difficulty)} seed={MissionSeed} human={World.LocalPlayerId} players={World.Players.Count} ais={World.Ais.Count} units={World.Units.Count} buildings={World.Buildings.Count} nodes={World.Nodes.Count} hash={SimHash.ComputeHex(World)}");
            Screen = GameScreen.InGame;
        }

        /// <summary>
        /// Focuses the camera on home
        /// </summary>
        private void FocusCameraOnHome()
        {
            if (World == null || Camera == null)
            {
                return;
            }

            Building home = null;
            for (int i = 0; i < World.Buildings.Count; i++)
            {
                Building building = World.Buildings[i];
                if (building.IsDead || building.Def == null || building.OwnerId != World.LocalPlayerId)
                {
                    continue;
                }

                if (building.Def.PopCapBonus > 0 || building.DefId == "acropolis" || building.DefId == "tachara" || building.DefId == "pharaohs_house")
                {
                    home = building;
                    break;
                }
            }

            if (home != null)
            {
                Camera.MoveTo(home.Center.X + 2.0f, home.Center.Y + 0.8f);
            }
        }

        // ------------------------------------------------------------------
        // Cinematics
        // ------------------------------------------------------------------

        /// <summary>Starts the directed cinematic intro for the current mission or skirmish.</summary>
        private void StartCinematicForCurrentMission()
        {
            LoadingTimer = 0f;
            _cinematicClock = 0f;
            _cinematicShotRevision = -1;
            _cinematicLanguage = string.Empty;
            if (Cinematic == null)
            {
                return;
            }

            if (!Cinematic.StartForMission(CurrentMissionId, CurrentIsSkirmish))
            {
                LoadingDuration = 1f;
                return;
            }

            LoadingDuration = MathF.Max(1f, Cinematic.TotalDuration);
            PlayCinematicVoiceForCurrentShot();
            ApplyCinematicCamera();
        }

        /// <summary>
        /// Applies the cinematic camera
        /// </summary>
        private void ApplyCinematicCamera()
        {
            if (World == null || Camera == null || Cinematic == null || Cinematic.CurrentShot == null)
            {
                return;
            }

            CinematicCamera.Apply(Camera, Cinematic.CurrentShot, World, World.LocalPlayerId, Cinematic.ShotElapsed, _cinematicClock);
        }

        /// <summary>
        /// Plays the cinematic voice for current shot
        /// </summary>
        private void PlayCinematicVoiceForCurrentShot()
        {
            if (Cinematic == null || Cinematic.CurrentShot == null)
            {
                return;
            }

            _cinematicShotRevision = Cinematic.ShotRevision;
            _cinematicLanguage = Loc.CurrentCode;
            _audio?.PlayNarration(Cinematic.CurrentVoiceClipId, 0.95f);
        }

        /// <summary>
        /// Updates the cinematic using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateCinematic(float dt)
        {
            if (Cinematic == null || !Cinematic.HasSequence)
            {
                return;
            }

            _cinematicClock += dt;
            if (!Cinematic.IsActive)
            {
                return;
            }

            bool languageChanged = !string.Equals(_cinematicLanguage, Loc.CurrentCode, StringComparison.OrdinalIgnoreCase);
            bool changed = Cinematic.Update(dt);
            if (changed || languageChanged || _cinematicShotRevision != Cinematic.ShotRevision)
            {
                if (Cinematic.IsActive)
                {
                    PlayCinematicVoiceForCurrentShot();
                    ApplyCinematicCamera();
                }
                else
                {
                    _audio?.StopNarration();
                }
            }
            else if (Cinematic.IsActive)
            {
                ApplyCinematicCamera();
            }

            if (!Cinematic.IsActive && Cinematic.IsFinished)
            {
                FinishLoading();
            }
        }

        /// <summary>Advances to the next cinematic shot, or starts the battle after the last one.</summary>
        public void AdvanceCinematic()
        {
            if (Screen != GameScreen.Loading)
            {
                return;
            }

            if (Cinematic == null || !Cinematic.HasSequence || !Cinematic.IsActive)
            {
                FinishLoading();
                return;
            }

            if (!Cinematic.Advance())
            {
                FinishLoading();
                return;
            }

            PlayCinematicVoiceForCurrentShot();
            ApplyCinematicCamera();
            _audio?.PlayUi("ui.tab", 0.75f);
        }

        /// <summary>Skips the rest of the cinematic and enters the battle immediately.</summary>
        public void SkipCinematic()
        {
            if (Screen == GameScreen.Loading)
            {
                FinishLoading();
            }
        }

        // ------------------------------------------------------------------
        // Pointer & input
        // ------------------------------------------------------------------

        /// <summary>
        /// Updates the pointer
        /// </summary>
        private void UpdatePointer()
        {
            PointerState pointer = Context.Pointer;
            _hasPointer = pointer.HasData;
            if (!_hasPointer)
            {
                _pointerX = -1000f;
                _pointerY = -1000f;
                return;
            }

            int pointerWindowWidth = pointer.ViewportWidth > 0 ? pointer.ViewportWidth : Context.GraphicManager.WindowWidth;
            int pointerWindowHeight = pointer.ViewportHeight > 0 ? pointer.ViewportHeight : Context.GraphicManager.WindowHeight;
            Vector2 logicalPointer = _layout.ToLogical(pointer.NormalizedX * pointerWindowWidth, pointer.NormalizedY * pointerWindowHeight);
            _pointerX = logicalPointer.X;
            _pointerY = logicalPointer.Y;
            _pointerSim = Camera.ScreenToSim(_pointerX, _pointerY);
        }

        /// <summary>
        /// Processes the pressed keys
        /// </summary>
        private void ProcessPressedKeys()
        {
            if (_pressedQueue.Count == 0)
            {
                return;
            }

            for (int i = 0; i < _pressedQueue.Count; i++)
            {
                HandleKey(_pressedQueue[i]);
            }

            _pressedQueue.Clear();
        }

        /// <summary>
        /// Handles the key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleKey(KeyEventInfo info)
        {
            ConsoleKey key = info.Key;
            if (ConfirmDialogVisible)
            {
                if (key == ConsoleKey.Escape)
                {
                    CancelConfirmation();
                }
                else if (key == ConsoleKey.Enter)
                {
                    AcceptConfirmation();
                }

                return;
            }

#if DEBUG
            if (key == ConsoleKey.F4)
            {
                ToggleDebugPanel();
                return;
            }

            if (DebugPanelVisible)
            {
                if (key == ConsoleKey.Escape)
                {
                    CloseDebugPanel();
                }

                return;
            }
#endif

            if (key == ConsoleKey.F2)
            {
                ToggleWiki();
                return;
            }

            if (Screen == GameScreen.Wiki)
            {
                HandleWikiKey(info);
                return;
            }

            if (Screen != GameScreen.InGame)
            {
                HandleFrontEndKey(info);
                return;
            }

            if (ChatVisible && World != null && !World.Ended)
            {
                if (key == ConsoleKey.Escape)
                {
                    CloseChat();
                    return;
                }

                if (key == ConsoleKey.Enter)
                {
                    SendChatMessage();
                    return;
                }

                if (ChatInput.HandleKey(key, info.Shift))
                {
                    return;
                }
            }

            if (key == ConsoleKey.F5)
            {
                QuickSaveGame();
                return;
            }

            if (World.Ended && key == ConsoleKey.Enter)
            {
                RestartMission();
                return;
            }

            if (key >= ConsoleKey.D1 && key <= ConsoleKey.D9)
            {
                int digit = key - ConsoleKey.D1 + 1;
                if (info.Control)
                {
                    AssignGroup(digit);
                }
                else
                {
                    SelectGroup(digit, info.Shift);
                }

                return;
            }

            if (key == ConsoleKey.Escape)
            {
                if (MissionMenuVisible) CloseMissionMenu();
                else if (PauseMenuVisible) ResumeFromPauseMenu();
                else if (DesignerUnitId != null) CloseUnitDesigner();
                else if (PlacingDefId != null) PlacingDefId = null;
                else if (AttackMoveArmed) AttackMoveArmed = false;
                else if (PatrolArmed) PatrolArmed = false;
                else if (_formationDragActive) CancelFormationDrag();
                else if (HelpVisible) ToggleHelp();
                else OpenPauseMenu();
                return;
            }

            if (key == GetKeyBinding("pause"))
            {
                TogglePause();
                return;
            }

            if (key == GetKeyBinding("speed")) { CycleSpeed(); return; }
            if (key == GetKeyBinding("language")) { ToggleLanguage(); return; }
            if (key == GetKeyBinding("mute")) { ToggleMute(); return; }
            if (key == GetKeyBinding("attack_move")) { ToggleAttackMove(); return; }
            if (key == GetKeyBinding("patrol")) { TogglePatrol(); return; }
            if (key == GetKeyBinding("stop")) { IssueStop(); return; }
            if (key == GetKeyBinding("toggle_weapon")) { IssueToggleWeapon(); return; }
            if (key == GetKeyBinding("select_idle")) { SelectNextIdleWorker(); return; }
            if (key == GetKeyBinding("stance_aggressive")) { IssueStance(Stance.Aggressive); return; }
            if (key == GetKeyBinding("stance_defensive")) { IssueStance(Stance.Defensive); return; }
            if (key == GetKeyBinding("stance_hold")) { IssueStance(Stance.HoldGround); return; }
            if (key == GetKeyBinding("stance_passive")) { IssueStance(Stance.Passive); return; }
            if (key == GetKeyBinding("formation_line")) { IssueFormation(Formation.Line); return; }
            if (key == GetKeyBinding("formation_column")) { IssueFormation(Formation.Column); return; }
            if (key == GetKeyBinding("formation_free")) { IssueFormation(Formation.Free); return; }
            if (key == GetKeyBinding("help")) { ToggleHelp(); return; }
            if (key == GetKeyBinding("debug")) { ToggleDebug(); return; }
            if (key == GetKeyBinding("event_log")) { ToggleEventLog(); return; }
        }

        /// <summary>
        /// Handles the camera input using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void HandleCameraInput(float dt)
        {
            if (ConfirmDialogVisible)
            {
                return;
            }

            PointerState pointer = Context.Pointer;
            float panX = 0f;
            float panY = 0f;
            if (_heldNow.Contains(ConsoleKey.A) || _heldNow.Contains(ConsoleKey.LeftArrow)) panX -= 1f;
            if (_heldNow.Contains(ConsoleKey.D) || _heldNow.Contains(ConsoleKey.RightArrow)) panX += 1f;
            if (_heldNow.Contains(ConsoleKey.W) || _heldNow.Contains(ConsoleKey.UpArrow)) panY -= 1f;
            if (_heldNow.Contains(ConsoleKey.S) || _heldNow.Contains(ConsoleKey.DownArrow)) panY += 1f;
            float panMultiplier = Profile != null ? Profile.CameraPanSpeed : 1f;
            float keyMultiplier = panMultiplier * (Profile != null ? Profile.CameraKeySpeed : 1f);
            float mouseMultiplier = Profile != null ? Profile.MouseSensitivity : 1f;
            if (panX != 0f || panY != 0f)
            {
                float panSpeed = 15f * keyMultiplier / Camera.Zoom;
                Camera.Pan(panX * panSpeed * dt, panY * panSpeed * dt);
            }

            if (_hasPointer && pointer.Middle && (pointer.DeltaX != 0f || pointer.DeltaY != 0f))
            {
                Camera.Pan(-pointer.DeltaX * panMultiplier * mouseMultiplier / Camera.PixelsPerTile,
                    -pointer.DeltaY * panMultiplier * mouseMultiplier / Camera.PixelsPerTile);
            }

            if (_hasPointer && pointer.Wheel != 0f && pointer.Y > 2f)
            {
                Camera.ZoomAt(_pointerX, _pointerY, pointer.Wheel * 0.2f * mouseMultiplier);
            }

            // Minimap drag: while the left button is held over the minimap the camera follows the cursor.
            if (pointer.Left && _hasPointer && !HasBlockingOverlay && _pointerY >= _viewportH - BottomBarHeight)
            {
                if (_hud.TryMinimapToSim(_pointerX, _pointerY, World.Map, out float simX, out float simY))
                {
                    Camera.MoveTo(simX, simY);
                }
            }
        }

        /// <summary>True while a modal panel or the end overlay blocks world interaction.</summary>
        private bool HasBlockingOverlay =>
            World != null && (ConfirmDialogVisible || MissionMenuVisible || PauseMenuVisible || HelpVisible ||
                              DebugPanelVisible || !string.IsNullOrEmpty(DesignerUnitId) || World.Ended ||
                              (World.Mission != null && World.Mission.IsFinished));

        /// <summary>Handles mouse input on the main menu, campaign, loading and settings screens.</summary>
        private void HandleFrontEndMouse()
        {
            if (!_hasPointer)
            {
                return;
            }

            PointerState pointer = Context.Pointer;
#if DEBUG
            if (DebugPanelVisible)
            {
                if (pointer.LeftPressed)
                {
                    _hud.HandleClick(_pointerX, _pointerY);
                }
                else if (pointer.RightPressed)
                {
                    CloseDebugPanel();
                }

                return;
            }
#endif
            if (ConfirmDialogVisible)
            {
                if (pointer.LeftPressed)
                {
                    _hud.HandleClick(_pointerX, _pointerY);
                }
                else if (pointer.RightPressed)
                {
                    CancelConfirmation();
                }

                return;
            }

            if (Screen == GameScreen.Wiki && pointer.Wheel != 0f)
            {
                ScrollWiki(pointer.Wheel > 0f ? -3 : 3);
            }

            if (Screen == GameScreen.Loading)
            {
                if (Cinematic != null && Cinematic.HasSequence)
                {
                    if (pointer.LeftPressed)
                    {
                        if (!_hud.HandleClick(_pointerX, _pointerY))
                        {
                            AdvanceCinematic();
                        }
                    }
                    else if (pointer.RightPressed)
                    {
                        FinishLoading();
                    }

                    return;
                }

                if (pointer.LeftPressed && Dialogue != null && Dialogue.IsActive)
                {
                    _hud.HandleClick(_pointerX, _pointerY);
                }
                else if (pointer.LeftPressed || pointer.RightPressed)
                {
                    FinishLoading();
                }

                return;
            }

            if (pointer.LeftPressed)
            {
                _hud.HandleClick(_pointerX, _pointerY);
            }
            else if (pointer.RightPressed && Screen != GameScreen.MainMenu && !ProfilePanelVisible)
            {
                GoBackFromFrontEnd();
            }
        }

        /// <summary>Handles keyboard shortcuts and text entry on front-end screens.</summary>
        /// <param name="info">Key event metadata.</param>
        private void HandleFrontEndKey(KeyEventInfo info)
        {
            ConsoleKey key = info.Key;
            if (Screen == GameScreen.MainMenu && ProfilePanelVisible)
            {
                if (key == ConsoleKey.Escape)
                {
                    ProfilePanelVisible = false;
                    _audio?.PlayUi("ui.close", 0.75f);
                    return;
                }

                if (key == ConsoleKey.Enter)
                {
                    CreateProfileFromInput();
                    return;
                }

                ProfileNameInput.HandleKey(key, info.Shift);
                return;
            }

            if (Screen == GameScreen.SaveGame)
            {
                if (key == ConsoleKey.Escape)
                {
                    GoBackFromFrontEnd();
                    return;
                }

                if (key == ConsoleKey.Enter)
                {
                    SaveCurrentGame();
                    return;
                }

                if (key >= ConsoleKey.D1 && key <= ConsoleKey.D6)
                {
                    SelectSaveSlot((key - ConsoleKey.D1) + 1);
                    _audio?.PlayUi("ui.tab", 0.7f);
                    return;
                }

                if (key == ConsoleKey.UpArrow)
                {
                    SelectSaveSlot(SaveSlotIndex == 1 ? SaveStore.SlotCount : SaveSlotIndex - 1);
                    return;
                }

                if (key == ConsoleKey.DownArrow)
                {
                    SelectSaveSlot(SaveSlotIndex == SaveStore.SlotCount ? 1 : SaveSlotIndex + 1);
                    return;
                }

                SaveNameInput.HandleKey(key, info.Shift);
                return;
            }

            if (Screen == GameScreen.Multiplayer)
            {
                if (key == ConsoleKey.Escape)
                {
                    if (Lobby != null && Lobby.Mode != LobbyMode.Browser)
                    {
                        RequestLobbyLeaveRoom();
                    }
                    else
                    {
                        GoBackFromFrontEnd();
                    }

                    return;
                }

                if (key == ConsoleKey.Enter)
                {
                    if (Lobby.Mode == LobbyMode.Create)
                    {
                        LobbyCreateFromInput();
                    }
                    else if (Lobby.Mode == LobbyMode.Join)
                    {
                        LobbyJoinSelected();
                    }
                    else if (Lobby.Mode == LobbyMode.Room)
                    {
                        LobbySendChat();
                    }

                    return;
                }

                if (Lobby.Mode == LobbyMode.Create)
                {
                    Core.TextInputBuffer active = MultiplayerInputFocus == 1 ? MultiplayerHostAddressInput : MultiplayerNameInput;
                    active.HandleKey(key, info.Shift);
                    return;
                }

                if (Lobby.Mode == LobbyMode.Join && MultiplayerInputFocus == 0)
                {
                    if (MultiplayerJoinAddressInput.HandleKey(key, info.Shift))
                    {
                        return;
                    }
                }

                if (Lobby.Mode == LobbyMode.Room)
                {
                    MultiplayerChatInput.HandleKey(key, info.Shift);
                    return;
                }
            }

            if (Screen == GameScreen.FactionSelect)
            {
                if (key == ConsoleKey.LeftArrow)
                {
                    CycleFactionSelection(-1);
                    return;
                }

                if (key == ConsoleKey.RightArrow)
                {
                    CycleFactionSelection(1);
                    return;
                }

                if (key == ConsoleKey.Enter)
                {
                    ChooseFaction(SelectedCampaign);
                    return;
                }

                if (key >= ConsoleKey.D1 && key <= ConsoleKey.D3)
                {
                    ChooseFaction(FrontEndCatalog.FactionSelectOrder[key - ConsoleKey.D1]);
                    return;
                }
            }

            if (key == GetKeyBinding("language"))
            {
                ToggleLanguage();
                return;
            }

            if (key == GetKeyBinding("mute"))
            {
                ToggleMute();
                return;
            }

            if (Screen == GameScreen.Loading)
            {
                if (Cinematic != null && Cinematic.HasSequence)
                {
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        AdvanceCinematic();
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        FinishLoading();
                    }

                    return;
                }

                if (Dialogue != null && Dialogue.IsActive)
                {
                    if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        SelectDialogueOption(0);
                    }
                    else if (key == ConsoleKey.Escape)
                    {
                        FinishLoading();
                    }
                }
                else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar || key == ConsoleKey.Escape)
                {
                    FinishLoading();
                }

                return;
            }

            if (key == ConsoleKey.Escape)
            {
                if (ProfilePanelVisible)
                {
                    ProfilePanelVisible = false;
                }
                else if (Screen == GameScreen.MainMenu)
                {
                    ExitGame();
                }
                else
                {
                    GoBackFromFrontEnd();
                }
            }
        }

        /// <summary>Handles keyboard navigation on the in-game encyclopedia screen.</summary>
        /// <param name="info">Pressed key metadata.</param>
        private void HandleWikiKey(KeyEventInfo info)
        {
            ConsoleKey key = info.Key;
            if (info.Alt && key == ConsoleKey.LeftArrow)
            {
                WikiGoBack();
                return;
            }

            if (info.Alt && key == ConsoleKey.RightArrow)
            {
                WikiGoForward();
                return;
            }

            if (key == ConsoleKey.Backspace)
            {
                WikiGoBack();
                return;
            }

            if (key == GetKeyBinding("language"))
            {
                ToggleLanguage();
                return;
            }

            if (key == GetKeyBinding("mute"))
            {
                ToggleMute();
                return;
            }

            switch (key)
            {
                case ConsoleKey.Escape:
                    CloseWiki();
                    break;
                case ConsoleKey.LeftArrow:
                    CycleWikiCategory(-1);
                    break;
                case ConsoleKey.RightArrow:
                    CycleWikiCategory(1);
                    break;
                case ConsoleKey.UpArrow:
                    CycleWikiEntry(-1);
                    break;
                case ConsoleKey.DownArrow:
                    CycleWikiEntry(1);
                    break;
                case ConsoleKey.PageUp:
                    ScrollWiki(-14);
                    break;
                case ConsoleKey.PageDown:
                    ScrollWiki(14);
                    break;
                case ConsoleKey.Home:
                    SetWikiScroll(0);
                    break;
                case ConsoleKey.End:
                    SetWikiScroll(int.MaxValue / 2);
                    break;
            }
        }

        /// <summary>
        /// Handles the mouse using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void HandleMouse(float dt)
        {
            if (!_hasPointer)
            {
                return;
            }

            PointerState pointer = Context.Pointer;
#if DEBUG
            if (DebugPanelVisible)
            {
                if (pointer.LeftPressed)
                {
                    _hud.HandleClick(_pointerX, _pointerY);
                }
                else if (pointer.RightPressed)
                {
                    CloseDebugPanel();
                }

                return;
            }
#endif
            if (ConfirmDialogVisible)
            {
                CancelFormationDrag();
                if (pointer.LeftPressed)
                {
                    _hud.HandleClick(_pointerX, _pointerY);
                }
                else if (pointer.RightPressed)
                {
                    CancelConfirmation();
                }

                return;
            }

            bool overHud = _hud.IsPointerOverHud(_pointerX, _pointerY, _viewportH);
            if (_formationDragActive && HasBlockingOverlay)
            {
                CancelFormationDrag();
            }

            if (_formationDragActive)
            {
                UpdateFormationDrag(_pointerSim);
                if (pointer.RightReleased || !pointer.Right)
                {
                    CommitFormationDrag();
                }
            }

            if (pointer.LeftPressed)
            {
                bool consumed = _hud.HandleClick(_pointerX, _pointerY);
                if (consumed)
                {
                    _leftDownOnWorld = false;
                }
                else if (!overHud && !HasBlockingOverlay)
                {
                    if (PlacingDefId != null)
                    {
                        TryPlaceAtPointer();
                        _leftDownOnWorld = false;
                    }
                    else if (AttackMoveArmed)
                    {
                        IssueAttackMoveAtPointer();
                        _leftDownOnWorld = false;
                    }
                    else if (PatrolArmed)
                    {
                        IssuePatrolAtPointer();
                        _leftDownOnWorld = false;
                    }
                    else
                    {
                        _leftDownOnWorld = true;
                        _dragStartScreen = new Vector2(_pointerX, _pointerY);
                        _dragCurrentScreen = _dragStartScreen;
                    }
                }
            }
            else if (_leftDownOnWorld)
            {
                _dragCurrentScreen = new Vector2(_pointerX, _pointerY);
                if (pointer.LeftReleased || !pointer.Left)
                {
                    _leftDownOnWorld = false;
                    bool dragging = Vector2.Distance(_dragStartScreen, _dragCurrentScreen) > 6f;
                    if (!World.Ended)
                    {
                        if (dragging)
                        {
                            DoBoxSelect();
                        }
                        else
                        {
                            DoClickSelect();
                        }
                    }
                }
            }
            else if (!pointer.Left)
            {
                _leftDownOnWorld = false;
            }

            if (pointer.RightPressed && !_formationDragActive && !overHud && !HasBlockingOverlay)
            {
                if (PlacingDefId != null)
                {
                    PlacingDefId = null;
                }
                else
                {
                    HandleRightClick();
                }
            }
        }

        // ------------------------------------------------------------------
        // Selection
        // ------------------------------------------------------------------

        /// <summary>
        /// Does the click select
        /// </summary>
        private void DoClickSelect()
        {
            int humanId = World.LocalPlayerId;
            bool shift = (Context.Modifiers & KeyModifiers.Shift) != 0;
            bool control = (Context.Modifiers & KeyModifiers.Control) != 0;
            int ownUnitId = PickUnitAt(_pointerSim, humanId, 0.55f);
            if (ownUnitId >= 0 && World.TryGetUnit(ownUnitId, out Unit own))
            {
                if (control)
                {
                    SelectSameTypeOnScreen(own.DefId, shift);
                    _lastClickEntityId = ownUnitId;
                    _lastClickDefId = own.DefId;
                    PlaySelectSound(own, false);
                    return;
                }

                if (shift)
                {
                    Selection.ToggleUnit(ownUnitId);
                    _lastClickEntityId = ownUnitId;
                    _lastClickDefId = own.DefId;
                    PlaySelectSound(own, false);
                    return;
                }

                bool doubleClick = _lastClickEntityId == ownUnitId && World.Time - 0f >= 0f && (_realTime - _lastClickTime) < 0.35f && _lastClickDefId == own.DefId;
                _lastClickTime = _realTime;
                _lastClickEntityId = ownUnitId;
                _lastClickDefId = own.DefId;
                if (doubleClick)
                {
                    SelectSameTypeOnScreen(own.DefId, false);
                }
                else
                {
                    Selection.SetUnits(new[] { ownUnitId }, false);
                }

                PlaySelectSound(own, !doubleClick);
                return;
            }

            int otherUnitId = PickUnitAt(_pointerSim, humanId, 0.55f, enemyOnly: true);
            if (otherUnitId >= 0)
            {
                Selection.SetUnits(new[] { otherUnitId }, false);
                _lastClickTime = _realTime;
                _lastClickEntityId = otherUnitId;
                _lastClickDefId = string.Empty;
                _audio?.PlayUi("select.enemy");
                return;
            }

            int buildingId = PickBuildingAt(_pointerSim);
            if (buildingId >= 0)
            {
                bool ownBuilding = World.TryGetBuilding(buildingId, out Building clickedBuilding) && clickedBuilding.OwnerId == humanId;
                Selection.SelectBuilding(buildingId);
                _lastClickTime = _realTime;
                _lastClickEntityId = buildingId;
                _lastClickDefId = string.Empty;
                _audio?.PlayUi(ownBuilding ? "select.building" : "select.enemy");
                return;
            }

            if (!shift)
            {
                Selection.Clear();
            }

            _lastClickEntityId = -1;
        }

        /// <summary>
        /// Selects the same type on screen using the specified def id
        /// </summary>
        /// <param name="defId">The def id</param>
        private void SelectSameTypeOnScreen(string defId, bool additive = false)
        {
            float halfW = Camera.VisibleWidth * 0.5f;
            float halfH = Camera.VisibleHeight * 0.5f;
            List<int> ids = new List<int>();
            foreach (Unit unit in World.Units)
            {
                if (unit.IsDead || unit.OwnerId != World.LocalPlayerId || unit.DefId != defId)
                {
                    continue;
                }

                if (MathF.Abs(unit.Pos.X - Camera.CenterX) <= halfW && MathF.Abs(unit.Pos.Y - Camera.CenterY) <= halfH)
                {
                    ids.Add(unit.Id);
                }
            }

            if (ids.Count > 0)
            {
                Selection.SetUnits(ids, additive);
                _audio?.PlayUi("select.unit");
                if (World.TryGetUnit(ids[0], out Unit firstSameType))
                {
                    PlayUnitSelectVoice(firstSameType);
                }
            }
            else if (!additive)
            {
                Selection.Clear();
            }
        }

        /// <summary>
        /// Does the box select
        /// </summary>
        private void DoBoxSelect()
        {
            float minX = MathF.Min(_dragStartScreen.X, _dragCurrentScreen.X);
            float maxX = MathF.Max(_dragStartScreen.X, _dragCurrentScreen.X);
            float minY = MathF.Min(_dragStartScreen.Y, _dragCurrentScreen.Y);
            float maxY = MathF.Max(_dragStartScreen.Y, _dragCurrentScreen.Y);
            List<int> ids = new List<int>();
            foreach (Unit unit in World.Units)
            {
                if (unit.IsDead || unit.OwnerId != World.LocalPlayerId)
                {
                    continue;
                }

                Vector2 screen = Camera.SimToScreen(unit.Pos);
                if (screen.X >= minX && screen.X <= maxX && screen.Y >= minY && screen.Y <= maxY)
                {
                    ids.Add(unit.Id);
                }
            }

            bool additive = (Context.Modifiers & KeyModifiers.Shift) != 0;
            if (ids.Count > 0)
            {
                Selection.SetUnits(ids, additive);
                _audio?.PlayUi("select.unit");
                if (World.TryGetUnit(ids[0], out Unit firstBoxed))
                {
                    PlayUnitSelectVoice(firstBoxed);
                }
            }
            else if (!additive)
            {
                Selection.Clear();
            }
        }

        /// <summary>
        /// Picks the unit at using the specified sim
        /// </summary>
        /// <param name="sim">The sim</param>
        /// <param name="humanId">The human id</param>
        /// <param name="radius">The radius</param>
        /// <param name="enemyOnly">The enemy only</param>
        /// <returns>The best id</returns>
        private int PickUnitAt(Vector2 sim, int humanId, float radius, bool enemyOnly = false)
        {
            int bestId = -1;
            float bestDistanceSq = radius * radius;
            foreach (Unit unit in World.Units)
            {
                if (unit.IsDead || unit.GarrisonBuildingId >= 0)
                {
                    continue;
                }

                if (enemyOnly ? World.AreAllied(unit.OwnerId, humanId) : unit.OwnerId != humanId)
                {
                    continue;
                }

                if (!World.AreAllied(unit.OwnerId, humanId) && !World.IsUnitVisibleTo(unit, humanId))
                {
                    continue;
                }

                float distanceSq = Vector2.DistanceSquared(unit.Pos, sim);
                // Buildings often hide part of the sprite; prefer the closest unit that beats the threshold.
                if (distanceSq <= bestDistanceSq || (bestId < 0 && distanceSq <= radius * radius * 2.2f))
                {
                    if (distanceSq <= radius * radius * 2.2f)
                    {
                        bestDistanceSq = distanceSq;
                        bestId = unit.Id;
                    }
                }
            }

            return bestId;
        }

        /// <summary>
        /// Picks the building at using the specified sim
        /// </summary>
        /// <param name="sim">The sim</param>
        /// <returns>The int</returns>
        private int PickBuildingAt(Vector2 sim)
        {
            int col = (int) MathF.Floor(sim.X);
            int row = (int) MathF.Floor(sim.Y);
            foreach (Building building in World.Buildings)
            {
                if (!building.IsDead && building.ContainsCell(col, row) &&
                    (building.OwnerId == World.LocalPlayerId || World.IsBuildingVisibleTo(building, World.LocalPlayerId)))
                {
                    return building.Id;
                }
            }

            return -1;
        }

        // ------------------------------------------------------------------
        // Orders
        // ------------------------------------------------------------------

        /// <summary>
        ///     Handles right-clicking an owned unit: crews machines with selected workers and boards
        ///     selected land units onto ships, siege towers, ladders or mounts.
        /// </summary>
        /// <param name="humanId">Local player id.</param>
        /// <param name="target">Owned unit under the cursor.</param>
        /// <param name="allUnits">Selected owned unit ids.</param>
        /// <param name="workers">Selected owned worker ids.</param>
        /// <returns>True when the interaction consumed the order.</returns>
        private bool TryIssueOwnUnitInteraction(int humanId, Unit target, int[] allUnits, int[] workers)
        {
            if (target == null || target.IsDead || target.Def == null)
            {
                return false;
            }

            bool handled = false;
            bool crewedThisClick = false;
            if (target.Def.NeedsCrew && !target.Def.IsNaval && workers.Length > 0)
            {
                if (target.CrewCount < target.Def.CrewRequired)
                {
                    QueueCommand(new CrewCommand { PlayerId = humanId, UnitIds = workers, TargetId = target.Id });
                    _hud.AddOrderMarker(target.Pos, 2);
                    _audio?.PlayUi("order.gather", 0.85f);
                    PlaySelectionAck();
                    handled = true;
                    crewedThisClick = true;
                }
            }

            if (target.Def.TransportCapacity > 0)
            {
                List<int> boarders = new List<int>();
                for (int i = 0; i < allUnits.Length; i++)
                {
                    int id = allUnits[i];
                    if (id == target.Id || (crewedThisClick && workers.Contains(id)))
                    {
                        continue;
                    }

                    if (!World.TryGetUnit(id, out Unit passenger) || passenger.IsDead || passenger.BoardedIn >= 0 ||
                        passenger.CrewOf >= 0 || passenger.GarrisonBuildingId >= 0 || passenger.Def == null || passenger.Def.IsNaval ||
                        passenger.Def.IsStationary || !World.CanUnitAct(passenger))
                    {
                        continue;
                    }

                    if (target.Def.IsAnimal && (!passenger.Def.IsMilitary || passenger.Def.IsAnimal))
                    {
                        continue;
                    }

                    boarders.Add(id);
                }

                if (boarders.Count > 0)
                {
                    if (target.Passengers.Count >= target.Def.TransportCapacity)
                    {
                        World.Alert("alert.transport_full", AlertKind.Warning, target.Def.Name);
                        _audio?.PlayUi("ui.error", 0.65f);
                        return true;
                    }

                    if (target.Def.IsAnimal)
                    {
                        QueueCommand(new MountCommand { PlayerId = humanId, UnitIds = boarders.ToArray(), TargetId = target.Id });
                    }
                    else
                    {
                        QueueCommand(new EmbarkCommand { PlayerId = humanId, UnitIds = boarders.ToArray(), TargetId = target.Id });
                    }

                    _hud.AddOrderMarker(target.Pos, 0);
                    _audio?.PlayUi("order.move", 0.85f);
                    PlaySelectionAck();
                    handled = true;
                }
            }

            if (!handled && target.Def.NeedsCrew && !target.Def.IsNaval && workers.Length > 0 &&
                target.CrewCount >= target.Def.CrewRequired && target.Def.TransportCapacity == 0)
            {
                World.Alert("alert.crew_full", AlertKind.Warning, target.Def.Name);
                _audio?.PlayUi("ui.error", 0.65f);
                return true;
            }

            return handled;
        }

        /// <summary>Assigns the nearest free workers to the selected machines that still need crew.</summary>
        public void IssueCrewForSelected()
        {
            if (World == null || World.Ended)
            {
                return;
            }

            int humanId = World.LocalPlayerId;
            bool needsCrew = false;
            foreach (Unit machine in Selection.OwnUnits(World, humanId))
            {
                if (machine.Def != null && machine.Def.NeedsCrew &&
                    machine.CrewCount + CountPendingCrew(World, humanId, machine.Id) < machine.Def.CrewRequired)
                {
                    needsCrew = true;
                    break;
                }
            }

            if (!needsCrew)
            {
                return;
            }

            string missingMachine = Loc.T("common.none");
            foreach (Unit selectedMachine in Selection.OwnUnits(World, humanId))
            {
                if (selectedMachine.Def != null && selectedMachine.Def.NeedsCrew &&
                    selectedMachine.CrewCount < selectedMachine.Def.CrewRequired)
                {
                    missingMachine = Loc.T(selectedMachine.Def.Name);
                    break;
                }
            }

            bool assigned = false;
            List<Unit> selected = Selection.OwnUnits(World, humanId);
            for (int m = 0; m < selected.Count; m++)
            {
                Unit machine = selected[m];
                if (machine.Def == null || !machine.Def.NeedsCrew || machine.CrewCount >= machine.Def.CrewRequired)
                {
                    continue;
                }

                int missing = machine.Def.CrewRequired - machine.CrewCount - CountPendingCrew(World, humanId, machine.Id);
                if (missing <= 0)
                {
                    continue;
                }

                List<Unit> candidates = new List<Unit>();
                foreach (Unit worker in World.Units)
                {
                    if (worker.IsDead || worker.OwnerId != humanId || worker.Def == null || !worker.Def.IsWorker ||
                        worker.BoardedIn >= 0 || worker.CrewOf >= 0 || worker.GarrisonBuildingId >= 0)
                    {
                        continue;
                    }

                    if (worker.Order == UnitOrder.Crew && worker.TargetId == machine.Id)
                    {
                        continue;
                    }

                    candidates.Add(worker);
                }

                candidates.Sort((a, b) =>
                {
                    int pa = a.Order == UnitOrder.None && a.State == UnitState.Idle ? 0 : 1;
                    int pb = b.Order == UnitOrder.None && b.State == UnitState.Idle ? 0 : 1;
                    int cmp = pa.CompareTo(pb);
                    if (cmp != 0)
                    {
                        return cmp;
                    }

                    cmp = Vector2.DistanceSquared(a.Pos, machine.Pos).CompareTo(Vector2.DistanceSquared(b.Pos, machine.Pos));
                    return cmp != 0 ? cmp : a.Id.CompareTo(b.Id);
                });

                int take = Math.Min(missing, candidates.Count);
                if (take <= 0)
                {
                    continue;
                }

                int[] ids = new int[take];
                for (int i = 0; i < take; i++)
                {
                    ids[i] = candidates[i].Id;
                }

                QueueCommand(new CrewCommand { PlayerId = humanId, UnitIds = ids, TargetId = machine.Id });
                assigned = true;
            }

            if (assigned)
            {
                _audio?.PlayUi("order.gather", 0.85f);
                PlaySelectionAck();
            }
            else
            {
                World.Alert("alert.crew_no_workers", AlertKind.Warning, missingMachine);
                _audio?.PlayUi("ui.error", 0.65f);
            }
        }

        /// <summary>
        /// Counts the pending crew using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="ownerId">The owner id</param>
        /// <param name="machineId">The machine id</param>
        /// <returns>The pending</returns>
        private static int CountPendingCrew(SimWorld world, int ownerId, int machineId)
        {
            int pending = 0;
            foreach (Unit worker in world.Units)
            {
                if (!worker.IsDead && worker.OwnerId == ownerId && worker.Def != null && worker.Def.IsWorker &&
                    worker.Order == UnitOrder.Crew && worker.TargetId == machineId && worker.CrewOf < 0)
                {
                    pending++;
                }
            }

            return pending;
        }

        /// <summary>Unloads all passengers or riders from the selected transports and mounts.</summary>
        public void IssueDisembarkSelected()
        {
            if (World == null || World.Ended)
            {
                return;
            }

            int humanId = World.LocalPlayerId;
            List<int> ids = new List<int>();
            bool anyAnimal = false;
            bool anyOther = false;
            foreach (Unit unit in Selection.OwnUnits(World, humanId))
            {
                if (unit.Passengers.Count > 0)
                {
                    ids.Add(unit.Id);
                    if (unit.Def != null && unit.Def.IsAnimal)
                    {
                        anyAnimal = true;
                    }
                    else
                    {
                        anyOther = true;
                    }
                }
                else if (unit.BoardedIn >= 0)
                {
                    ids.Add(unit.Id);
                }
            }

            if (ids.Count == 0)
            {
                return;
            }

            if (anyAnimal && !anyOther)
            {
                QueueCommand(new DismountCommand { PlayerId = humanId, UnitIds = ids.ToArray() });
            }
            else
            {
                QueueCommand(new DisembarkCommand { PlayerId = humanId, UnitIds = ids.ToArray() });
            }

            _hud.AddOrderMarker(Selection.OwnUnits(World, humanId)[0].Pos, 0);
            _audio?.PlayUi("order.move", 0.85f);
            PlaySelectionAck();
        }

        /// <summary>
        /// Handles the right click
        /// </summary>
        private void HandleRightClick()
        {
            int humanId = World.LocalPlayerId;
            bool queueOrder = (Context.Modifiers & KeyModifiers.Shift) != 0;
            int[] allUnits = Selection.OwnUnitIds(World, humanId);
            int[] military = Selection.OwnUnitIds(World, humanId, militaryOnly: true);
            int[] workers = Selection.OwnUnitIds(World, humanId, workersOnly: true);
            Building ownSelected = Selection.OwnBuilding(World, humanId);

            if (allUnits.Length == 0)
            {
                if (ownSelected != null && ownSelected.Complete)
                {
                    QueueCommand(new RallyCommand { PlayerId = humanId, BuildingId = ownSelected.Id, Destination = _pointerSim });
                    _hud.AddOrderMarker(_pointerSim, 0);
                    _hud.AddLocalizedNotification("notify.rally_set", AlertKind.Info, ownSelected.Def.Name);
                    _audio?.PlayUi("order.rally");
                }

                return;
            }

            int ownUnitAtCursor = PickUnitAt(_pointerSim, humanId, 0.65f, enemyOnly: false);
            if (ownUnitAtCursor >= 0 && World.TryGetUnit(ownUnitAtCursor, out Unit ownTarget) &&
                TryIssueOwnUnitInteraction(humanId, ownTarget, allUnits, workers))
            {
                return;
            }

            int enemyUnit = PickUnitAt(_pointerSim, humanId, 0.6f, enemyOnly: true);
            int buildingAtCursor = PickBuildingAt(_pointerSim);
            Building targetBuilding = null;
            if (buildingAtCursor >= 0 && World.TryGetBuilding(buildingAtCursor, out Building building))
            {
                targetBuilding = building;
            }

            if (enemyUnit >= 0)
            {
                if (military.Length > 0)
                {
                    QueueCommand(new AttackCommand { PlayerId = humanId, UnitIds = military, TargetId = enemyUnit });
                    _hud.AddOrderMarker(_pointerSim, 1);
                    _audio?.PlayUi("order.attack");
                    PlaySelectionAck(true);
                }
                else
                {
                    BeginFormationDrag(allUnits, _pointerSim, queueOrder);
                }

                return;
            }

            if (targetBuilding != null && targetBuilding.OwnerId == humanId)
            {
                if (targetBuilding.Def != null && targetBuilding.Def.IsTower && targetBuilding.Complete && allUnits.Length > 0)
                {
                    QueueCommand(new GarrisonCommand { PlayerId = humanId, BuildingId = targetBuilding.Id, UnitIds = allUnits });
                    _hud.AddOrderMarker(targetBuilding.Center, 2);
                    _audio?.PlayUi("order.gather", 0.85f);
                    PlaySelectionAck();
                    return;
                }

                if (!targetBuilding.Complete && workers.Length > 0)
                {
                    QueueCommand(new BuildCommand { PlayerId = humanId, UnitIds = workers, BuildingId = targetBuilding.Id });
                    _hud.AddOrderMarker(targetBuilding.Center, 2);
                    _audio?.PlayUi("order.build");
                    PlaySelectionAck();
                    return;
                }

                if (targetBuilding.Complete && targetBuilding.Hp < targetBuilding.MaxHp - 0.01f && workers.Length > 0)
                {
                    QueueCommand(new RepairCommand { PlayerId = humanId, UnitIds = workers, BuildingId = targetBuilding.Id });
                    _hud.AddOrderMarker(targetBuilding.Center, 2);
                    _audio?.PlayUi("order.build");
                    PlaySelectionAck();
                    return;
                }

                if (targetBuilding.Complete && targetBuilding.Def.WorkerSlots > 0 && workers.Length > 0)
                {
                    QueueCommand(new AssignWorkerCommand { PlayerId = humanId, UnitIds = workers, BuildingId = targetBuilding.Id });
                    _hud.AddOrderMarker(targetBuilding.Center, 2);
                    _audio?.PlayUi("order.gather");
                    PlaySelectionAck();
                    return;
                }
            }
            else if (targetBuilding != null)
            {
                if (military.Length > 0)
                {
                    QueueCommand(new AttackCommand { PlayerId = humanId, UnitIds = military, TargetId = targetBuilding.Id });
                    _hud.AddOrderMarker(targetBuilding.Center, 1);
                    _audio?.PlayUi("order.attack");
                    PlaySelectionAck(true);
                }
                else
                {
                    BeginFormationDrag(allUnits, _pointerSim, queueOrder);
                }

                return;
            }

            int corpseId = PickCorpseAt(_pointerSim, 0.65f);
            if (corpseId >= 0 && workers.Length > 0)
            {
                QueueCommand(new SalvageCommand { PlayerId = humanId, UnitIds = workers, CorpseId = corpseId });
                _hud.AddOrderMarker(_pointerSim, 2);
                _audio?.PlayUi("order.gather");
                PlaySelectionAck();
                return;
            }

            int nodeId = World.Map.NodeAt((int) MathF.Floor(_pointerSim.X), (int) MathF.Floor(_pointerSim.Y));
            if (nodeId >= 0 && World.TryGetNode(nodeId, out ResourceNode node))
            {
                if (workers.Length == 0)
                {
                    _audio?.PlayUi("ui.error", 0.7f);
                    return;
                }

                if (node.IsGold)
                {
                    _hud.AddLocalizedNotification("notify.gold_mine_hint", AlertKind.Info);
                    _audio?.PlayUi("alert.info", 0.65f);
                    return;
                }

                if (node.IsHunt)
                {
                    QueueCommand(new HuntCommand { PlayerId = humanId, UnitIds = workers, NodeId = node.Id });
                }
                else
                {
                    QueueCommand(new GatherCommand { PlayerId = humanId, UnitIds = workers, NodeId = node.Id });
                }

                _hud.AddOrderMarker(node.Center, 2);
                _audio?.PlayUi("order.gather");
                PlaySelectionAck();
                return;
            }

            BeginFormationDrag(allUnits, _pointerSim, queueOrder);
        }

        /// <summary>
        /// Moves the selected using the specified unit ids
        /// </summary>
        /// <param name="unitIds">The unit ids</param>
        /// <param name="destination">The destination</param>
        /// <param name="queue">True to append after the current move.</param>
        /// <param name="facing">Optional forward direction for an oriented formation.</param>
        /// <param name="formationOverride">Formation captured when the ground drag began.</param>
        private void MoveSelected(int[] unitIds, Vector2 destination, bool queue = false, Vector2 facing = default, Formation? formationOverride = null)
        {
            Formation formation = formationOverride ?? Formation.Line;
            if (!formationOverride.HasValue && unitIds.Length > 0 && World.TryGetUnit(unitIds[0], out Unit first))
            {
                formation = first.Formation;
            }

            QueueCommand(new MoveCommand
            {
                PlayerId = World.LocalPlayerId,
                UnitIds = unitIds,
                Destination = destination,
                AttackMove = false,
                Formation = formation,
                Facing = facing,
                Queue = queue
            });
            _hud.AddOrderMarker(destination, 0);
            _audio?.PlayUi(queue ? "order.queue" : "order.move");
            PlaySelectionAck();
        }

        /// <summary>
        ///     Starts a right-button ground move hold. While held, moving the pointer turns the
        ///     formation preview; releasing commits the move in the chosen orientation.
        /// </summary>
        /// <param name="unitIds">Selected owned unit ids at press time.</param>
        /// <param name="destination">Formation anchor in simulation coordinates.</param>
        /// <param name="queue">True when Shift-queued.</param>
        internal void BeginFormationDrag(int[] unitIds, Vector2 destination, bool queue = false)
        {
            if (World == null || unitIds == null || unitIds.Length == 0)
            {
                return;
            }

            Formation formation = Formation.Line;
            if (World.TryGetUnit(unitIds[0], out Unit first))
            {
                formation = first.Formation;
            }

            _formationDragActive = true;
            _formationDragDestination = destination;
            _formationDragFacing = Vector2.Zero;
            _formationDragPreviewFacing = Vector2.Zero;
            _formationDragUnitIds = (int[]) unitIds.Clone();
            _formationDragFormation = formation;
            _formationDragQueue = queue;
            _formationDragSlots = Array.Empty<Vector2>();
            UpdateFormationDrag(_pointerSim);
        }

        /// <summary>Updates the right-button formation preview and facing from the current pointer.</summary>
        /// <param name="pointerSim">Pointer position in simulation coordinates.</param>
        internal void UpdateFormationDrag(Vector2 pointerSim)
        {
            _formationDragSlots = Array.Empty<Vector2>();
            _formationDragPreviewFacing = Vector2.Zero;
            if (!_formationDragActive || World == null)
            {
                return;
            }

            Vector2 drag = pointerSim - _formationDragDestination;
            _formationDragFacing = drag.LengthSquared() >= FormationDragThreshold * FormationDragThreshold
                ? Vector2.Normalize(drag)
                : Vector2.Zero;
            List<Unit> movable = new List<Unit>();
            for (int i = 0; i < _formationDragUnitIds.Length; i++)
            {
                if (World.TryGetUnit(_formationDragUnitIds[i], out Unit unit) && unit.Def != null &&
                    unit.OwnerId == World.LocalPlayerId && World.CanUnitAct(unit) && !unit.Def.IsStationary)
                {
                    movable.Add(unit);
                }
            }

            if (movable.Count == 0)
            {
                return;
            }

            List<Vector2> slots = FormationLayouts.ComputeSlots(World, movable, _formationDragDestination, _formationDragFormation, _formationDragFacing);
            _formationDragSlots = slots.ToArray();
            _formationDragPreviewFacing = FormationLayouts.ResolveDirection(World, movable, _formationDragDestination, _formationDragFacing);
        }

        /// <summary>Commits the active right-button formation drag as a group move order.</summary>
        internal void CommitFormationDrag()
        {
            if (!_formationDragActive)
            {
                return;
            }

            int[] ids = _formationDragUnitIds;
            Vector2 destination = _formationDragDestination;
            Vector2 facing = _formationDragFacing;
            Formation formation = _formationDragFormation;
            bool queue = _formationDragQueue;
            CancelFormationDrag();
            MoveSelected(ids, destination, queue, facing, formation);
        }

        /// <summary>Cancels an active right-button formation preview without issuing an order.</summary>
        internal void CancelFormationDrag()
        {
            _formationDragActive = false;
            _formationDragDestination = Vector2.Zero;
            _formationDragFacing = Vector2.Zero;
            _formationDragPreviewFacing = Vector2.Zero;
            _formationDragUnitIds = Array.Empty<int>();
            _formationDragQueue = false;
            _formationDragSlots = Array.Empty<Vector2>();
        }

        /// <summary>
        /// Picks the corpse at using the specified sim
        /// </summary>
        /// <param name="sim">The sim</param>
        /// <param name="radius">The radius</param>
        /// <returns>The best id</returns>
        private int PickCorpseAt(Vector2 sim, float radius)
        {
            int bestId = -1;
            float bestDistanceSq = radius * radius;
            foreach (Corpse corpse in World.Corpses)
            {
                if (corpse.Removed) continue;
                float distanceSq = Vector2.DistanceSquared(corpse.Pos, sim);
                if (distanceSq <= bestDistanceSq)
                {
                    bestDistanceSq = distanceSq;
                    bestId = corpse.Id;
                }
            }

            return bestId;
        }

        /// <summary>
        /// Issues the attack move at pointer
        /// </summary>
        private void IssueAttackMoveAtPointer()
        {
            int humanId = World.LocalPlayerId;
            int[] ids = Selection.OwnUnitIds(World, humanId);
            if (ids.Length > 0)
            {
                Formation formation = Formation.Line;
                if (World.TryGetUnit(ids[0], out Unit first))
                {
                    formation = first.Formation;
                }

                QueueCommand(new MoveCommand
                {
                    PlayerId = humanId,
                    UnitIds = ids,
                    Destination = _pointerSim,
                    AttackMove = true,
                    Formation = formation
                });
                _hud.AddOrderMarker(_pointerSim, 1);
                _audio?.PlayUi("order.attack");
                PlaySelectionAck(true);
            }
            else
            {
                _audio?.PlayUi("ui.error", 0.65f);
            }

            AttackMoveArmed = false;
        }

        /// <summary>Issues a patrol order at the pointer for the selected units.</summary>
        private void IssuePatrolAtPointer()
        {
            int humanId = World.LocalPlayerId;
            int[] ids = Selection.OwnUnitIds(World, humanId, militaryOnly: true);
            if (ids.Length == 0)
            {
                ids = Selection.OwnUnitIds(World, humanId);
            }

            if (ids.Length > 0)
            {
                QueueCommand(new PatrolCommand { PlayerId = humanId, UnitIds = ids, Destination = _pointerSim });
                _hud.AddOrderMarker(_pointerSim, 0);
                _audio?.PlayUi("order.patrol");
                PlaySelectionAck();
            }
            else
            {
                _audio?.PlayUi("ui.error", 0.65f);
            }

            PatrolArmed = false;
        }

        // ------------------------------------------------------------------
        // Building placement
        // ------------------------------------------------------------------

        /// <summary>Computes the top-left footprint cell under the pointer for the current placement.</summary>
        public bool TryGetPlacementCell(HudFrame frame, out int col, out int row)
        {
            col = 0;
            row = 0;
            if (string.IsNullOrEmpty(frame.PlacingDefId) || !Database.TryBuilding(frame.PlacingDefId, out BuildingDef def))
            {
                return false;
            }

            Vector2 sim = frame.PointerSim;
            col = (int) MathF.Floor(sim.X - (def.Width - 1) * 0.5f);
            row = (int) MathF.Floor(sim.Y - (def.Height - 1) * 0.5f);
            return true;
        }

        /// <summary>
        /// Tries the get placement cell using the specified col
        /// </summary>
        /// <param name="col">The col</param>
        /// <param name="row">The row</param>
        /// <returns>The bool</returns>
        private bool TryGetPlacementCell(out int col, out int row)
        {
            _frame.PlacingDefId = PlacingDefId;
            _frame.PointerSim = _pointerSim;
            return TryGetPlacementCell(_frame, out col, out row);
        }

        /// <summary>Checks whether a building can be placed at a cell (mirrors the simulation rules for the preview).</summary>
        public bool IsPlacementValid(string defId, int col, int row, out string reason)
        {
            reason = string.Empty;
            if (!Database.TryBuilding(defId, out BuildingDef def) || World.LocalPlayerId < 0)
            {
                reason = Loc.T("place.unknown_building");
                return false;
            }

            PlayerState player = World.Player(World.LocalPlayerId);
            if (def.MaxCount > 0 && World.CountBuildings(player.Id, def.Id) >= def.MaxCount)
            {
                reason = Loc.T("place.max_reached");
                return false;
            }

            if (!World.IsBuildingUnlocked(player, def, out string lockKey, out string requirementName))
            {
                reason = lockKey == "place.requires_tech"
                    ? Loc.T(lockKey, def.Name, requirementName)
                    : Loc.T(lockKey, requirementName);
                return false;
            }

            Building towerBase = null;
            if (def.IsTower)
            {
                if (!World.TryGetTowerBase(player, col, row, out towerBase))
                {
                    reason = Loc.T("place.tower_needs_wall", def.Name);
                    return false;
                }
            }
            else if (!World.Map.IsAreaFreeForBuilding(col, row, def.Width, def.Height, def.RequiresGoldNode, out PlacementError error))
            {
                reason = Loc.T(MapGrid.PlacementErrorKey(error));
                return false;
            }

            if (def.RequiresGoldNode)
            {
                int nodeId = World.Map.NodeAt(col, row);
                if (nodeId < 0 || !World.TryGetNode(nodeId, out ResourceNode node) || !node.IsGold || node.Covered)
                {
                    reason = Loc.T("place.gold_only");
                    return false;
                }
            }

            if (!World.CanAfford(player, def.Gold, def.Wood, 0))
            {
                reason = Loc.T("place.not_enough_resources");
                return false;
            }

            return true;
        }

        /// <summary>
        /// Tries the place at pointer
        /// </summary>
        private void TryPlaceAtPointer()
        {
            if (!TryGetPlacementCell(out int col, out int row))
            {
                return;
            }

            string defId = PlacingDefId;
            if (!IsPlacementValid(defId, col, row, out string reason))
            {
                _hud.AddLocalizedNotification("alert.cannot_build_here", AlertKind.Warning, reason.ToLowerInvariant());
                _audio?.PlayUi("ui.error", 0.8f);
                return;
            }

            QueueCommand(new PlaceBuildingCommand { PlayerId = World.LocalPlayerId, DefId = defId, Col = col, Row = row });
            PlacingDefId = null;
        }

        // ------------------------------------------------------------------
        // Simulation stepping & event bridge
        // ------------------------------------------------------------------

        /// <summary>
        /// Steps the simulation using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void StepSimulation(float dt)
        {
            if (IsNetworkMatch)
            {
                StepNetworkSimulation(dt);
                return;
            }

            if (Paused || ConfirmDialogVisible || World.Ended || MissionMenuVisible || PauseMenuVisible)
            {
                return;
            }

            _accumulator += dt * Speed;
            int ticks = 0;
            while (_accumulator >= SimConstants.TickSeconds && ticks < 16)
            {
                World.Step();
                _accumulator -= SimConstants.TickSeconds;
                ticks++;
                if (World.Ended)
                {
                    _accumulator = 0f;
                    break;
                }
            }

            if (ticks >= 16)
            {
                _accumulator = 0f;
            }
        }

        /// <summary>True while a networked match is active.</summary>
        public bool IsNetworkMatch => _network != null && _network.IsMatchActive && _network.MatchConfig != null;

        /// <summary>Advances a networked battle: host paces ticks, guests follow received batches.</summary>
        private void StepNetworkSimulation(float dt)
        {
            if (World == null || World.Ended || _network == null)
            {
                return;
            }

            if (ConfirmDialogVisible || PauseMenuVisible)
            {
                return;
            }

            if (_network.IsHost)
            {
                _accumulator += dt * Speed;
                int ticks = 0;
                while (_accumulator >= SimConstants.TickSeconds && ticks < 16)
                {
                    if (!_network.TryAdvanceHost(World))
                    {
                        break;
                    }

                    _accumulator -= SimConstants.TickSeconds;
                    ticks++;
                    if (World.Ended)
                    {
                        _accumulator = 0f;
                        break;
                    }
                }

                if (ticks >= 16)
                {
                    _accumulator = 0f;
                }
                else if (_accumulator > SimConstants.TickSeconds * 4f)
                {
                    _accumulator = SimConstants.TickSeconds * 4f;
                }
            }
            else
            {
                int ticks = 0;
                while (ticks < 16 && _network.TryAdvanceClient(World))
                {
                    ticks++;
                    if (World.Ended)
                    {
                        break;
                    }
                }
            }
        }

        /// <summary>Queues a player command locally or into the lockstep network turn buffer.</summary>
        private void QueueCommand(SimCommand command)
        {
            if (command == null || World == null)
            {
                return;
            }

            if (IsNetworkMatch && _network != null && !World.Ended)
            {
                command.PlayerId = World.LocalPlayerId;
                _network.QueueMatchCommand(command);
                return;
            }

            World.Enqueue(command);
        }

        /// <summary>
        /// Drains the sim events
        /// </summary>
        private void DrainSimEvents()
        {
            List<SimEvent> events = World.DrainEvents();
            float listenerX = Camera.CenterX;
            float listenerY = Camera.CenterY;
            int humanId = World.LocalPlayerId;
            for (int i = 0; i < events.Count; i++)
            {
                switch (events[i])
                {
                    case AlertEvent alert:
                        _hud.AddAlertNotification(alert);
                        if (alert.Kind == AlertKind.Danger)
                        {
                            if (alert.HasWorldPosition)
                            {
                                _audio?.PlayAt("alert.danger", alert.WorldPosition.X, alert.WorldPosition.Y, listenerX, listenerY, 26f, 0.85f);
                            }
                            else
                            {
                                _audio?.PlayUi("alert.danger", 0.8f);
                            }
                        }
                        else if (alert.Kind == AlertKind.Warning)
                        {
                            if (alert.HasWorldPosition)
                            {
                                _audio?.PlayAt("alert.warning", alert.WorldPosition.X, alert.WorldPosition.Y, listenerX, listenerY, 24f, 0.75f);
                            }
                            else
                            {
                                _audio?.PlayUi("alert.warning", 0.7f);
                            }
                        }
                        else if (alert.Kind == AlertKind.Success)
                        {
                            _audio?.PlayUi("alert.info", 0.7f);
                        }

                        break;
                    case AttackEvent attack:
                        if (attack.Torch)
                        {
                            _views.AddTorchProjectile(attack.From, attack.To);
                            _audio?.PlayAt("hit.building", attack.To.X, attack.To.Y, listenerX, listenerY, 17f, 0.8f);
                            _audio?.PlayAt("fire.crackle", attack.To.X, attack.To.Y, listenerX, listenerY, 22f, 0.78f);
                        }
                        else if (attack.Ranged)
                        {
                            _views.AddProjectile(attack.From, attack.To);
                            _audio?.PlayAt("arrow.shot", attack.From.X, attack.From.Y, listenerX, listenerY, 20f, 0.7f);
                            _audio?.PlayAt("arrow.hit", attack.To.X, attack.To.Y, listenerX, listenerY, 20f, 0.82f);
                        }
                        else
                        {
                            _audio?.PlayAt(PickMeleeClip(attack), attack.To.X, attack.To.Y, listenerX, listenerY, 17f, 0.9f);
                            bool heavy = World.TryGetUnit(attack.AttackerId, out Unit attacker) && attacker.Def != null &&
                                         (attacker.Def.Class == "siege" || attacker.Def.IsAnimal);
                            _views.AddAttackParticles(attack.To, attack.DamageType, attack.TargetIsBuilding, heavy);
                        }

                        _combatHeat = Math.Min(1f, _combatHeat + (attack.TargetIsBuilding ? 0.035f : 0.05f));
                        break;
                    case UnitSpawnedEvent spawned when spawned.FromQueue && spawned.OwnerId == humanId:
                        _audio?.PlayAt("train.complete", spawned.Pos.X, spawned.Pos.Y, listenerX, listenerY, 24f, 0.85f);
                        _views.AddEffect("dust", spawned.Pos, 0.8f, 0f, 0.5f);
                        _views.AddDustParticles(spawned.Pos, 3);
                        break;
                    case UnitDiedEvent died:
                        _views.AddUnitDeath(died.DefId, died.Pos);
                        if (World.Db.TryUnit(died.DefId, out UnitDef diedDef) && diedDef.IsNaval)
                        {
                            _views.AddEffect("wreck", died.Pos, 1.35f, 0f, 1.4f);
                        }
                        if (died.WasHero)
                        {
                            _audio?.PlayAt("hero.death", died.Pos.X, died.Pos.Y, listenerX, listenerY, 26f, 0.92f);
                        }
                        else
                        {
                            string deathClip = _sfxVariant++ % 2 == 0 ? "unit.death1" : "unit.death2";
                            _audio?.PlayAt(deathClip, died.Pos.X, died.Pos.Y, listenerX, listenerY, 18f, 0.85f);
                        }

                        _combatHeat = Math.Min(1f, _combatHeat + 0.06f);
                        break;
                    case BuildingPlacedEvent placed when !placed.Complete:
                        if (World.TryGetBuilding(placed.BuildingId, out Building placedBuilding))
                        {
                            _views.AddEffect("dust", placedBuilding.Center, MathF.Max(1f, placedBuilding.Width * 0.55f), 0f, 0.6f);
                            _views.AddDustParticles(placedBuilding.Center, Math.Min(12, 4 + placedBuilding.Width * 2));
                            if (placed.OwnerId == humanId)
                            {
                                _audio?.PlayAt("build.place", placedBuilding.Center.X, placedBuilding.Center.Y, listenerX, listenerY, 24f, 0.9f);
                            }
                        }
                        else if (placed.OwnerId == humanId)
                        {
                            _audio?.PlayUi("build.place", 0.8f);
                        }

                        break;
                    case BuildingCompletedEvent completed:
                        if (World.TryGetBuilding(completed.BuildingId, out Building completedBuilding))
                        {
                            _views.AddEffect("dust", completedBuilding.Center + new Vector2(0f, completedBuilding.Height * 0.15f),
                                MathF.Max(1f, completedBuilding.Width * 0.6f), 0f, 0.7f);
                            _views.AddDustParticles(completedBuilding.Center + new Vector2(0f, completedBuilding.Height * 0.2f),
                                5 + completedBuilding.Width * 2);
                            if (completed.OwnerId == humanId)
                            {
                                _audio?.PlayAt("build.complete", completedBuilding.Center.X, completedBuilding.Center.Y, listenerX, listenerY, 26f, 0.9f);
                            }
                        }
                        else if (completed.OwnerId == humanId)
                        {
                            _audio?.PlayUi("build.complete", 0.8f);
                        }

                        break;
                    case BuildingDestroyedEvent destroyed:
                        _views.AddRubble(destroyed.Center, destroyed.Width, destroyed.Height);
                        _views.AddBuildingCollapse(destroyed.Center, destroyed.Width, destroyed.Height);
                        _audio?.PlayAt("building.destroyed", destroyed.Center.X, destroyed.Center.Y, listenerX, listenerY, 28f, 0.95f);
                        _combatHeat = Math.Min(1f, _combatHeat + (destroyed.OwnerId == humanId ? 0.25f : 0.12f));
                        break;
                    case StatusAppliedEvent status:
                        if (World.TryGetUnit(status.UnitId, out Unit statusTarget))
                        {
                            _views.AddStatusEffect(statusTarget.Pos, status.Kind);
                        }

                        break;
                    case AreaDamageEvent area:
                    {
                        _views.AddEffect(area.Radius >= 1.6f ? "stone" : "impact", area.Center, MathF.Max(1f, area.Radius * 0.9f), 0f, 0.45f);
                        _views.AddEffect("dust", area.Center, MathF.Max(1f, area.Radius * 0.8f), 0f, 0.6f);
                        bool fire = World.TryGetUnit(area.CasterId, out Unit areaCaster) && areaCaster.Def != null &&
                                    (areaCaster.Def.AbilityEffect == "areaDamage" || areaCaster.Def.AbilityEffect == "blindBurn");
                        _views.AddAreaParticles(area.Center, area.Radius, fire);
                        break;
                    }
                    case TechResearchedEvent tech when tech.PlayerId == humanId:
                        GameBuild.Trace($"event tech_researched player={tech.PlayerId} tech={tech.TechId}");
                        _audio?.PlayUi("research.complete", 0.9f);
                        break;
                    case EquipmentUnlockedEvent equipment when equipment.PlayerId == humanId && equipment.Source == "crafted":
                        GameBuild.Trace($"event equipment_unlocked player={equipment.PlayerId} equipment={equipment.EquipmentId}");
                        _audio?.PlayUi("craft.complete", 0.9f);
                        break;
                    case UnitCapturedEvent captured:
                        GameBuild.Trace($"event unit_captured unit={captured.UnitId} def={captured.DefId} from={captured.FromOwnerId} to={captured.ToOwnerId}");
                        break;
                    case WaveEvent wave:
                        GameBuild.Trace($"event wave number={wave.WaveNumber} size={wave.Size}");
                        _audio?.PlayUi("wave.horn", 0.9f);
                        _combatHeat = Math.Max(_combatHeat, 0.78f);
                        break;
                    case ObjectiveEvent objective:
                        GameBuild.Trace($"event objective id={objective.ObjectiveId} state={objective.State} primary={objective.Primary}");
                        if (objective.State == ObjectiveState.Completed)
                        {
                            _audio?.PlayUi("objective.complete", 0.9f);
                        }
                        else if (objective.State == ObjectiveState.Failed)
                        {
                            _audio?.PlayUi("alert.danger", 0.85f);
                        }

                        break;
                    case CorpseRemovedEvent corpse when corpse.Salvaged:
                        _audio?.PlayUi("salvage", 0.75f);
                        break;
                    case MissionEndedEvent ended:
                        bool localVictory = World.LocalVictory;
                        GameBuild.Trace($"event mission_end victory={localVictory} worldVictory={ended.Victory} reason={ended.ReasonKey} time={World.Time:0.0} tick={World.Tick} hash={SimHash.ComputeHex(World)}");
                        if (localVictory)
                        {
                            if (!CurrentIsSkirmish && Missions.MissionCatalog.Find(CurrentMissionId) != null)
                            {
                                int stars = ended.Stars > 0 ? ended.Stars : World.Mission.Stars;
                                LastUnlocks = CampaignProgress.RecordVictory(Profile, CurrentMissionId, stars);
                                LastMissionStars = stars;
                                Persistence.ProfileStore.Save(Profile);
                                GameBuild.Trace($"campaign_victory mission={CurrentMissionId} stars={stars} best={LastUnlocks.BestStars} campaignComplete={LastUnlocks.CampaignJustCompleted} allPerfect={LastUnlocks.AllMissionsPerfectJustCompleted}");
                                AnnounceCampaignUnlocks(LastUnlocks);
                            }
                            else
                            {
                                LastMissionStars = 0;
                                LastUnlocks = null;
                            }

                            if (Profile.AutoSaveOnVictory)
                            {
                                SaveStore.Save(SaveStore.SlotCount, World, CreateSaveMetadata(), out _);
                            }

                            _audio?.PlayUi("objective.complete", 0.95f);
                        }
                        else
                        {
                            LastMissionStars = 0;
                            LastUnlocks = null;
                            _audio?.PlayUi("alert.danger", 0.9f);
                        }

                        break;
                }
            }
        }

        /// <summary>Chooses the melee impact clip for an attack event.</summary>
        private string PickMeleeClip(AttackEvent attack)
        {
            _sfxVariant = (_sfxVariant + 1) % 100000;
            if (attack.TargetIsBuilding)
            {
                return "hit.building";
            }

            if (attack.DamageType == "pierce")
            {
                return _sfxVariant % 3 == 0 ? "shield.block" : "spear.hit";
            }

            if (attack.DamageType == "blunt")
            {
                return _sfxVariant % 2 == 0 ? "shield.block" : "sword.hit";
            }

            switch (_sfxVariant % 4)
            {
                case 0: return "shield.block";
                case 1: return "sword.clash1";
                case 2: return "sword.clash2";
                default: return "sword.clash3";
            }
        }

        // ------------------------------------------------------------------
        // Audio state, adaptive music and world ambience
        // ------------------------------------------------------------------

        /// <summary>Advances the audio engine, adaptive music state and world ambience.</summary>
        private void UpdateAudio(float dt)
        {
            if (_audio == null)
            {
                return;
            }

            _audio.Update(dt);
            _combatHeat = Math.Clamp(_combatHeat - dt * 0.03f, 0f, 1f);
            _pressureTimer -= dt;
            if (_pressureTimer <= 0f && Screen == GameScreen.InGame && World != null && !World.Ended)
            {
                _pressureTimer = 0.5f;
                if (HasEnemyNearOwnBuildings(out float threat))
                {
                    _combatHeat = Math.Max(_combatHeat, threat);
                }
            }

            UpdateMusicBand();
            _audio.SetMusic(ResolveMusicState());
            UpdateAmbienceState();
            if (Screen == GameScreen.InGame && !Paused && !PauseMenuVisible && World != null && !World.Ended)
            {
                UpdateWorldLifeAudio(dt);
            }
        }

        /// <summary>
        /// Updates the music band
        /// </summary>
        private void UpdateMusicBand()
        {
            if (_audioMusicBand == 0)
            {
                if (_combatHeat >= 0.28f) _audioMusicBand = 1;
            }
            else if (_audioMusicBand == 1)
            {
                if (_combatHeat >= 0.62f) _audioMusicBand = 2;
                else if (_combatHeat < 0.16f) _audioMusicBand = 0;
            }
            else if (_combatHeat < 0.46f)
            {
                _audioMusicBand = 1;
            }
        }

        /// <summary>
        /// Resolves the music state
        /// </summary>
        /// <returns>The string</returns>
        private string ResolveMusicState()
        {
            if (Screen == GameScreen.Loading)
            {
                return CurrentIsSkirmish
                    ? AudioCatalog.LoadingMusicStateForCampaign(SkirmishFactionIndex)
                    : AudioCatalog.LoadingMusicState(CurrentMissionId);
            }

            if (Screen == GameScreen.CampaignSelect || Screen == GameScreen.FactionSelect || Screen == GameScreen.CustomGame)
            {
                return AudioCatalog.StateCampaign;
            }

            if (Screen == GameScreen.Options)
            {
                return _optionsReturnScreen == GameScreen.InGame ? InGameMusicState() : AudioCatalog.StateCampaign;
            }

            if (Screen == GameScreen.LoadGame)
            {
                return _loadReturnScreen == GameScreen.InGame ? InGameMusicState() : AudioCatalog.StateMenu;
            }

            if (Screen == GameScreen.Wiki)
            {
                return _wikiOpenedFromGame ? InGameMusicState() : AudioCatalog.StateMenu;
            }

            if (Screen == GameScreen.InGame)
            {
                return InGameMusicState();
            }

            return AudioCatalog.StateMenu;
        }

        /// <summary>
        /// Ins the game music state
        /// </summary>
        /// <returns>The string</returns>
        private string InGameMusicState()
        {
            if (World != null && World.Mission != null && World.Mission.IsFinished)
            {
                return World.LocalVictory ? AudioCatalog.StateVictory : AudioCatalog.StateDefeat;
            }

            if (_audioMusicBand >= 2) return AudioCatalog.StateWar;
            return _audioMusicBand == 1 ? AudioCatalog.StateTense : AudioCatalog.StateCalm;
        }

        /// <summary>
        /// Updates the ambience state
        /// </summary>
        private void UpdateAmbienceState()
        {
            string desired = null;
            if (Screen == GameScreen.InGame && !Paused && !PauseMenuVisible && World != null && !World.Ended)
            {
                desired = AudioCatalog.AmbienceForMission(CurrentMissionId);
            }
            else if (Screen == GameScreen.MainMenu || Screen == GameScreen.Credits)
            {
                desired = "amb.coast";
            }

            _audio.SetAmbience(desired);
        }

        /// <summary>
        /// Hases the enemy near own buildings using the specified threat
        /// </summary>
        /// <param name="threat">The threat</param>
        /// <returns>The bool</returns>
        private bool HasEnemyNearOwnBuildings(out float threat)
        {
            threat = 0f;
            if (World == null || World.LocalPlayerId < 0)
            {
                return false;
            }

            int humanId = World.LocalPlayerId;
            foreach (Unit unit in World.Units)
            {
                if (unit.IsDead || unit.OwnerId == humanId || !unit.Def.IsMilitary)
                {
                    continue;
                }

                foreach (Building building in World.Buildings)
                {
                    if (building.IsDead || building.OwnerId != humanId)
                    {
                        continue;
                    }

                    float dx = unit.Pos.X - building.Center.X;
                    float dy = unit.Pos.Y - building.Center.Y;
                    float d2 = dx * dx + dy * dy;
                    if (d2 < 100f)
                    {
                        threat = d2 < 36f ? 0.75f : 0.38f;
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Plays throttled work and construction sounds for visible activity.</summary>
        private void UpdateWorldLifeAudio(float dt)
        {
            _workSoundTimer -= dt;
            if (_workSoundTimer > 0f)
            {
                return;
            }

            _workSoundTimer = 1.15f;
            int humanId = World.LocalPlayerId;
            if (humanId < 0)
            {
                return;
            }

            float cx = Camera.CenterX;
            float cy = Camera.CenterY;
            float halfW = Camera.VisibleWidth * 0.5f + 1.5f;
            float halfH = Camera.VisibleHeight * 0.5f + 1.5f;

            foreach (Building building in World.Buildings)
            {
                if (building.IsDead || building.OwnerId != humanId || building.MaxHp <= 0f || building.Hp > building.MaxHp * 0.3f)
                {
                    continue;
                }

                if (MathF.Abs(building.Center.X - cx) <= halfW && MathF.Abs(building.Center.Y - cy) <= halfH)
                {
                    _audio.PlayAt("fire.crackle", building.Center.X, building.Center.Y, cx, cy, 18f, 0.5f);
                    return;
                }
            }

            foreach (Building building in World.Buildings)
            {
                if (building.IsDead || building.Complete || building.OwnerId != humanId)
                {
                    continue;
                }

                if (MathF.Abs(building.Center.X - cx) <= halfW && MathF.Abs(building.Center.Y - cy) <= halfH)
                {
                    _workSoundCursor = (_workSoundCursor + 1) % 1000;
                    _audio.PlayAt(_workSoundCursor % 2 == 0 ? "build.hammer" : "build.hammer2",
                        building.Center.X, building.Center.Y, cx, cy, 22f, 0.72f);
                    return;
                }
            }

            foreach (Unit unit in World.Units)
            {
                if (unit.IsDead || unit.OwnerId != humanId || !unit.Def.IsWorker)
                {
                    continue;
                }

                string clip = null;
                if (unit.State == UnitState.Building)
                {
                    clip = "build.hammer";
                }
                else if (unit.State == UnitState.Gathering)
                {
                    if (unit.CarryNodeId >= 0 && World.TryGetNode(unit.CarryNodeId, out ResourceNode node))
                    {
                        clip = node.IsGold ? "work.mine" : "work.chop";
                    }
                    else
                    {
                        clip = _workSoundCursor % 2 == 0 ? "work.chop" : "work.chop2";
                    }
                }
                else if (unit.State == UnitState.Working)
                {
                    clip = "work.farm";
                    if (unit.WorkBuildingId >= 0 && World.TryGetBuilding(unit.WorkBuildingId, out Building workplace) && workplace.Def != null)
                    {
                        if (workplace.Def.GoldPerWorkerSecond > 0f)
                        {
                            clip = "work.mine";
                        }
                        else if (workplace.Def.FoodPerWorkerSecond <= 0f)
                        {
                            clip = "work.chop";
                        }
                    }
                }

                if (clip == null || MathF.Abs(unit.Pos.X - cx) > halfW || MathF.Abs(unit.Pos.Y - cy) > halfH)
                {
                    continue;
                }

                _workSoundCursor = (_workSoundCursor + 1) % 1000;
                if (clip == "work.chop" && _workSoundCursor % 2 == 1)
                {
                    clip = "work.chop2";
                }

                _audio.PlayAt(clip, unit.Pos.X, unit.Pos.Y, cx, cy, 22f, 0.78f);
                return;
            }
        }

        /// <summary>Plays a selection/command acknowledgement for the first selected own unit.</summary>
        private void PlaySelectionAck(bool attack = false)
        {
            if (_audio == null || World == null || World.LocalPlayerId < 0)
            {
                return;
            }

            Unit first = null;
            int humanId = World.LocalPlayerId;
            foreach (Unit unit in World.Units)
            {
                if (unit.IsDead || unit.OwnerId != humanId || !Selection.UnitIds.Contains(unit.Id))
                {
                    continue;
                }

                first = unit;
                if (unit.Def.IsHero)
                {
                    break;
                }
            }

            if (first == null)
            {
                return;
            }

            int factionIndex = FrontEndCatalog.CampaignIndexForMission(CurrentMissionId);
            if (attack)
            {
                _audio.PlayAttackVoice(factionIndex, first.Pos.X, first.Pos.Y, Camera.CenterX, Camera.CenterY);
            }
            else
            {
                _audio.PlayAck(factionIndex, first.Def.IsHero, first.Def.IsWorker, first.Pos.X, first.Pos.Y, Camera.CenterX, Camera.CenterY);
            }
        }

        /// <summary>
        /// Plays the select sound using the specified unit
        /// </summary>
        /// <param name="unit">The unit</param>
        /// <param name="withVoice">The with voice</param>
        private void PlaySelectSound(Unit unit, bool withVoice = true)
        {
            if (_audio == null || unit == null)
            {
                return;
            }

            _audio.PlayUi(unit.Def != null && unit.Def.IsHero ? "select.hero" : "select.unit");
            if (withVoice)
            {
                PlayUnitSelectVoice(unit);
            }
        }

        /// <summary>
        ///     Occasionally plays the short custom selection voice of an owned unit, alternating
        ///     selections (heroes always attempt it) while <see cref="GameAudio" /> throttles the
        ///     global gap and per-clip cooldown so repeated clicks never become heavy.
        /// </summary>
        /// <param name="unit">Owned unit just selected.</param>
        public void PlayUnitSelectVoice(Unit unit)
        {
            if (_audio == null || World == null || unit == null || unit.Def == null ||
                unit.OwnerId != World.LocalPlayerId)
            {
                return;
            }

            int selectionIndex = _selectVoiceCounter++;
            if (!unit.Def.IsHero && (selectionIndex & 1) != 0)
            {
                return;
            }

            int factionIndex = FrontEndCatalog.CampaignIndexForMission(CurrentMissionId);
            float cx = Camera != null ? Camera.CenterX : unit.Pos.X;
            float cy = Camera != null ? Camera.CenterY : unit.Pos.Y;
            _audio.PlayUnitSelectVoice(unit.Def.Id, factionIndex, unit.Pos.X, unit.Pos.Y, cx, cy);
        }

        /// <summary>
        /// Prunes the transient state
        /// </summary>
        private void PruneTransientState()
        {
            Selection.Prune(World, World.LocalPlayerId);
            _groups.Prune(World, World.LocalPlayerId);
            if (PlacingDefId != null && !Database.TryBuilding(PlacingDefId, out _))
            {
                PlacingDefId = null;
            }

            if (DesignerUnitId != null)
            {
                bool buildingValid = World.TryGetBuilding(DesignerBuildingId, out Building designerBuilding) &&
                                     designerBuilding.OwnerId == World.LocalPlayerId && !designerBuilding.IsDead &&
                                     designerBuilding.Complete && designerBuilding.Def.Trains.Contains(DesignerUnitId);
                bool retrainUnitsValid = true;
                if (DesignerRetraining)
                {
                    retrainUnitsValid = false;
                    for (int i = 0; i < _designerRetrainUnitIds.Count; i++)
                    {
                        if (World.TryGetUnit(_designerRetrainUnitIds[i], out Unit selectedUnit) &&
                            selectedUnit.OwnerId == World.LocalPlayerId && !selectedUnit.IsRetraining)
                        {
                            retrainUnitsValid = true;
                            break;
                        }
                    }
                }

                if (World.Ended || !buildingValid || (DesignerRetraining && !retrainUnitsValid))
                {
                    CloseUnitDesigner();
                }
            }
        }

        /// <summary>
        /// Applies the profile campaign unlocks
        /// </summary>
        private void ApplyProfileCampaignUnlocks()
        {
            if (World == null || Profile == null || IsNetworkMatch)
            {
                return;
            }

            System.Collections.Generic.List<string> unlocked = CampaignProgress.UnlockedUnitIds(Profile);
            if (unlocked.Count == 0)
            {
                return;
            }

            for (int i = 0; i < World.Players.Count; i++)
            {
                PlayerState player = World.Players[i];
                if (player != null && player.IsHuman)
                {
                    World.UnlockUnitsForPlayer(player, unlocked);
                }
            }
        }

        /// <summary>
        /// Announces the campaign unlocks using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        private void AnnounceCampaignUnlocks(CampaignUnlockResult result)
        {
            if (result == null || _hud == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(result.NextMissionId))
            {
                Missions.MissionInfo next = Missions.MissionCatalog.Find(result.NextMissionId);
                if (next != null)
                {
                    _hud.AddLocalizedNotification("end.next_mission_unlocked", AlertKind.Success, Loc.T(next.Name));
                }
            }

            for (int i = 0; i < result.UnlockedSpecialMapIds.Count; i++)
            {
                CustomMapInfo map = FrontEndCatalog.FindMapByTemplate(result.UnlockedSpecialMapIds[i]);
                if (map != null)
                {
                    _hud.AddLocalizedNotification("end.unlocked_map", AlertKind.Success, Loc.T(map.Name));
                }
            }

            for (int i = 0; i < result.UnlockedSpecialUnitIds.Count; i++)
            {
                if (Database.TryUnit(result.UnlockedSpecialUnitIds[i], out UnitDef unit))
                {
                    _hud.AddLocalizedNotification("end.unlocked_special_unit", AlertKind.Success, Loc.T(unit.Name));
                }
            }

            for (int i = 0; i < result.UnlockedUniqueUnitIds.Count; i++)
            {
                if (Database.TryUnit(result.UnlockedUniqueUnitIds[i], out UnitDef unit))
                {
                    _hud.AddLocalizedNotification("end.unlocked_unique_unit", AlertKind.Success, Loc.T(unit.Name));
                }
            }
        }

        // ------------------------------------------------------------------
        // Debug info
        // ------------------------------------------------------------------

#if DEBUG
        /// <summary>Debug-build helper: unlocks every technology and equipment piece for the human player.</summary>
        private void ApplyDebugUnlocks()
        {
            if (World == null || World.LocalPlayerId < 0)
            {
                return;
            }

            if (IsNetworkMatch)
            {
                int addedTotal = 0;
                for (int i = 0; i < World.Players.Count; i++)
                {
                    PlayerState player = World.Players[i];
                    if (player != null && player.IsHuman)
                    {
                        addedTotal += World.UnlockAllContentForTesting(player);
                    }
                }

                GameBuild.Trace($"unlock-all network players={World.Players.Count} added={addedTotal}");
                return;
            }

            PlayerState human = World.Player(World.LocalPlayerId);
            int added = World.UnlockAllContentForTesting(human);
            GameBuild.Trace($"unlock-all human={human.Id} faction={human.Faction} added={added} techs={human.Techs.Count}/{Database.Techs.Count} equipment={human.AvailableEquipment.Count}/{Database.Equipment.Count}");
        }
#endif

        /// <summary>
        /// Updates the debug using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateDebug(float dt)
        {
            if (!DebugVisible)
            {
                _debugText = string.Empty;
                return;
            }

#if DEBUG
            _debugTraceTimer -= dt;
            if (_debugTraceTimer <= 0f)
            {
                _debugTraceTimer = 5f;
                GameBuild.Trace($"overlay tick={World.Tick} fps={_fpsSmooth:0} units={World.Units.Count} buildings={World.Buildings.Count} nodes={World.Nodes.Count} selection={Selection.UnitIds.Count} speed={Speed} paused={Paused} hash={SimHash.ComputeHex(World)}");
            }
#endif
            _debugTimer -= dt;
            if (_debugTimer > 0f && _debugText.Length > 0)
            {
                return;
            }

            _debugTimer = 0.2f;
            StringBuilder sb = new StringBuilder();
            sb.Append($"FPS {_fpsSmooth:0} | dt {_lastRealDt * 1000f:0.0} ms | sim {World.Time:0.0} s (tick {World.Tick})\n");
            sb.Append($"Units {World.Units.Count} | Buildings {World.Buildings.Count} | Nodes {World.Nodes.Count} | Corpses {World.Corpses.Count}\n");
            sb.Append($"Pending paths {World.Pathfinder.PendingRequestCount} | expansions {World.Pathfinder.TotalExpansions}\n");
            if (World.Ai != null)
            {
                sb.Append($"AI wave {World.Ai.WaveNumber} | next in {World.Ai.NextWaveIn:0} s\n");
            }

            sb.Append($"Camera ({Camera.CenterX:0.0}, {Camera.CenterY:0.0}) zoom {Camera.Zoom:0.00} | pointer ({_pointerX:0}, {_pointerY:0}) sim ({_pointerSim.X:0.0}, {_pointerSim.Y:0.0})\n");
            sb.Append($"Selection {Selection.UnitIds.Count} units | building {Selection.BuildingId} | SimHash {SimHash.ComputeHex(World)}");
#if DEBUG
            sb.Append($"\nBUILD {GameBuild.ModeLabel} | unlockAll {GameBuild.UnlockAllContent} | progress {Profile?.CompletedMissions?.Count ?? 0}/{MissionCatalog.Missions.Count} | mission {CurrentMissionId} | screen {Screen}");
            string recentTrace = GameBuild.RecentTraceText(3);
            if (!string.IsNullOrEmpty(recentTrace))
            {
                sb.Append("\nTRACE " + recentTrace);
            }
#endif
            _debugText = sb.ToString();
        }

        // ------------------------------------------------------------------
        // Actions invoked by HUD buttons and hotkeys
        // ------------------------------------------------------------------

        /// <summary>Starts placement mode for a buildable building.</summary>
        public void BeginPlacement(string defId)
        {
            if (World.Ended || string.IsNullOrEmpty(defId))
            {
                return;
            }

            if (World.LocalPlayerId >= 0 && Database.TryBuilding(defId, out BuildingDef def) &&
                !World.IsBuildingUnlocked(World.Player(World.LocalPlayerId), def))
            {
                return;
            }

            PlacingDefId = defId;
            AttackMoveArmed = false;
            PatrolArmed = false;
            CancelFormationDrag();
            _audio?.PlayUi("order.build", 0.85f);
        }

        /// <summary>Enqueues training of a unit.</summary>
        public void IssueTrain(int buildingId, string unitDefId)
        {
            QueueCommand(new TrainUnitCommand { PlayerId = World.LocalPlayerId, BuildingId = buildingId, UnitDefId = unitDefId });
            _audio?.PlayUi("train.start");
        }

        /// <summary>Enqueues research of a technology.</summary>
        public void IssueResearch(int buildingId, string techId)
        {
            QueueCommand(new ResearchCommand { PlayerId = World.LocalPlayerId, BuildingId = buildingId, TechId = techId });
            _audio?.PlayUi("research.start");
        }

        /// <summary>Enqueues one-time crafting of a piece of equipment.</summary>
        public void IssueCraft(int buildingId, string equipmentId)
        {
            QueueCommand(new CraftCommand { PlayerId = World.LocalPlayerId, BuildingId = buildingId, EquipmentId = equipmentId });
            _audio?.PlayUi("craft.start");
        }

        /// <summary>Opens the unit designer overlay for a trainable unit of a building.</summary>
        /// <param name="buildingId">Building that will train the unit.</param>
        /// <param name="unitDefId">Unit definition id.</param>
        public void OpenUnitDesigner(int buildingId, string unitDefId)
        {
            if (World.Ended || !World.TryGetBuilding(buildingId, out Building building) || building.OwnerId != World.LocalPlayerId ||
                !building.Complete || !Database.TryUnit(unitDefId, out UnitDef def) || !building.Def.Trains.Contains(unitDefId) ||
                !World.IsUnitUnlocked(World.Player(World.LocalPlayerId), unitDefId))
            {
                return;
            }

            if (!UnitDesigner.CanDesign(def))
            {
                IssueTrain(buildingId, unitDefId);
                return;
            }

            DesignerBuildingId = buildingId;
            DesignerUnitId = unitDefId;
            DesignerRetraining = false;
            _designerRetrainUnitIds.Clear();
            DesignerLoadout = World.DefaultLoadout(def, building.Def, World.Player(World.LocalPlayerId));
            _audio?.PlayUi("ui.open", 0.8f);
        }

        /// <summary>Opens the designer to retrain the selected units with a new loadout.</summary>
        public void OpenRetrainDesigner()
        {
            if (World == null || World.Ended || World.LocalPlayerId < 0)
            {
                return;
            }

            List<Unit> selected = Selection.OwnUnits(World, World.LocalPlayerId);
            if (selected.Count == 0)
            {
                return;
            }

            string defId = selected[0].DefId;
            selected.RemoveAll(u => u.DefId != defId || u.IsRetraining || !World.CanUnitAct(u));
            if (selected.Count == 0 || !Database.TryUnit(defId, out UnitDef def) || !UnitDesigner.CanDesign(def))
            {
                return;
            }

            PlayerState player = World.Player(World.LocalPlayerId);
            Building building = World.FindRetrainBuilding(player.Id, defId, selected[0].Loadout);
            if (building == null)
            {
                _hud?.AddLocalizedNotification("alert.retrain_needs_building", AlertKind.Warning, Loc.T(def.Name));
                _audio?.PlayUi("alert.warning", 0.7f);
                return;
            }

            DesignerRetraining = true;
            DesignerBuildingId = building.Id;
            DesignerUnitId = defId;
            DesignerLoadout = selected[0].Loadout;
            _designerRetrainUnitIds.Clear();
            for (int i = 0; i < selected.Count; i++)
            {
                _designerRetrainUnitIds.Add(selected[i].Id);
            }

            _audio?.PlayUi("ui.open", 0.8f);
        }

        /// <summary>Closes the unit designer overlay.</summary>
        public void CloseUnitDesigner()
        {
            bool wasOpen = DesignerUnitId != null;
            DesignerUnitId = null;
            DesignerBuildingId = -1;
            DesignerRetraining = false;
            _designerRetrainUnitIds.Clear();
            if (wasOpen)
            {
                _audio?.PlayUi("ui.close", 0.75f);
            }
        }

        /// <summary>Cycles one equipment slot of the unit designer through the available options.</summary>
        /// <param name="slot">primary, secondary or shield.</param>
        /// <param name="direction">+1 next, -1 previous.</param>
        public void CycleDesignerSlot(string slot, int direction)
        {
            if (DesignerUnitId == null || World == null || !Database.TryUnit(DesignerUnitId, out UnitDef def))
            {
                return;
            }

            PlayerState player = World.Player(World.LocalPlayerId);
            List<string> options = new List<string>();
            if (slot == "primary" && def.CanEquipWeapons)
            {
                options.AddRange(player.AvailableForSlot("primary", Database));
            }
            else if (slot == "secondary" && def.CanEquipWeapons)
            {
                options.Add(string.Empty);
                foreach (string id in player.AvailableForSlot("secondary", Database))
                {
                    if (id != DesignerLoadout.Primary)
                    {
                        options.Add(id);
                    }
                }
            }
            else if (slot == "shield" && def.CanEquipShield)
            {
                options.Add(string.Empty);
                options.AddRange(player.AvailableForSlot("shield", Database));
            }
            else
            {
                return;
            }

            if (options.Count == 0)
            {
                return;
            }

            Loadout loadout = DesignerLoadout;
            string current = slot == "primary" ? loadout.Primary : slot == "secondary" ? loadout.Secondary : loadout.Shield;
            int index = options.IndexOf(current ?? string.Empty);
            if (index < 0)
            {
                index = 0;
            }

            index = ((index + direction) % options.Count + options.Count) % options.Count;
            string chosen = options[index] ?? string.Empty;
            if (slot == "primary")
            {
                loadout.Primary = chosen;
                if (Database.TryEquipment(chosen, out EquipmentDef primary) && (primary.Ranged || primary.TwoHanded))
                {
                    loadout.Shield = string.Empty;
                }
            }
            else if (slot == "secondary")
            {
                loadout.Secondary = chosen;
                if (Database.TryEquipment(chosen, out EquipmentDef secondary) && secondary.TwoHanded)
                {
                    loadout.Shield = string.Empty;
                }
            }
            else
            {
                loadout.Shield = chosen;
            }

            DesignerLoadout = loadout;
            if (DesignerRetraining && World != null)
            {
                Building retrainBuilding = World.FindRetrainBuilding(World.LocalPlayerId, DesignerUnitId, DesignerLoadout);
                if (retrainBuilding != null)
                {
                    DesignerBuildingId = retrainBuilding.Id;
                }
            }

            _audio?.PlayUi("ui.tab", 0.75f);
        }

        /// <summary>Enqueues training or retraining from the designer overlay and closes it.</summary>
        public void ConfirmUnitDesign()
        {
            if (DesignerUnitId != null && DesignerBuildingId >= 0)
            {
                if (DesignerRetraining)
                {
                    if (_designerRetrainUnitIds.Count > 0)
                    {
                        QueueCommand(new RetrainUnitCommand
                        {
                            PlayerId = World.LocalPlayerId,
                            BuildingId = DesignerBuildingId,
                            UnitDefId = DesignerUnitId,
                            UnitIds = _designerRetrainUnitIds.ToArray(),
                            Loadout = DesignerLoadout
                        });
                        _audio?.PlayUi("train.start");
                        PlaySelectionAck();
                    }
                }
                else
                {
                    QueueCommand(new TrainUnitCommand
                    {
                        PlayerId = World.LocalPlayerId,
                        BuildingId = DesignerBuildingId,
                        UnitDefId = DesignerUnitId,
                        Loadout = DesignerLoadout
                    });
                    _audio?.PlayUi("train.start");
                    PlaySelectionAck();
                }

                CloseUnitDesigner();
            }
        }

        /// <summary>Sells recovered loot stock (single or batch) for gold.</summary>
        /// <param name="equipmentId">Equipment id.</param>
        /// <param name="amount">Number of copies.</param>
        public void SellLoot(string equipmentId, int amount)
        {
            if (!World.Ended && !string.IsNullOrEmpty(equipmentId))
            {
                QueueCommand(new SellLootCommand { PlayerId = World.LocalPlayerId, EquipmentId = equipmentId, Amount = amount });
                _audio?.PlayUi("sell.loot");
            }
        }

        /// <summary>Starts upgrading a completed owned building.</summary>
        /// <param name="buildingId">Building id.</param>
        public void UpgradeBuilding(int buildingId)
        {
            if (!World.Ended)
            {
                QueueCommand(new UpgradeBuildingCommand { PlayerId = World.LocalPlayerId, BuildingId = buildingId });
                _audio?.PlayUi("order.build", 0.85f);
            }
        }

        /// <summary>Cycles the build palette page for factions with more than nine buildings.</summary>
        /// <param name="delta">+1 next page, -1 previous page.</param>
        public void CycleBuildPalette(int delta)
        {
            if (World == null || World.LocalPlayerId < 0)
            {
                return;
            }

            PlayerState player = World.Player(World.LocalPlayerId);
            int count = Database.BuildableBuildings(player.Faction).Count();
            int pages = Math.Max(1, (count + 8) / 9);
            BuildPalettePage = ((BuildPalettePage + delta) % pages + pages) % pages;
            _audio?.PlayUi("ui.tab", 0.7f);
        }

        /// <summary>Cancels a queue entry of a building and refunds its cost.</summary>
        /// <param name="buildingId">Building id.</param>
        /// <param name="queueIndex">Zero-based queue index.</param>
        public void CancelQueue(int buildingId, int queueIndex)
        {
            if (!World.Ended)
            {
                QueueCommand(new CancelQueueCommand { PlayerId = World.LocalPlayerId, BuildingId = buildingId, QueueIndex = queueIndex });
                _audio?.PlayUi("train.cancel");
            }
        }

        /// <summary>Assigns the currently selected own units to a control group.</summary>
        /// <param name="digit">Group digit (1-9).</param>
        public void AssignGroup(int digit)
        {
            if (World.Ended)
            {
                return;
            }

            int[] ids = Selection.OwnUnitIds(World, World.LocalPlayerId);
            if (ids.Length == 0)
            {
                return;
            }

            _groups.Assign(digit, ids);
            _hud.AddLocalizedNotification("notify.group_assigned", AlertKind.Info, digit, ids.Length);
            _audio?.PlayUi("ui.click", 0.8f);
        }

        /// <summary>Selects the units stored in a control group.</summary>
        /// <param name="digit">Group digit (1-9).</param>
        /// <param name="additive">True to keep the current selection.</param>
        public void SelectGroup(int digit, bool additive = false)
        {
            _groups.Select(Selection, World, World.LocalPlayerId, digit, additive);
            if (Selection.UnitIds.Count > 0)
            {
                _audio?.PlayUi("select.unit");
                int[] selected = Selection.OwnUnitIds(World, World.LocalPlayerId);
                if (selected.Length > 0 && World.TryGetUnit(selected[0], out Unit firstGroupUnit))
                {
                    PlayUnitSelectVoice(firstGroupUnit);
                }
            }
        }

        /// <summary>Changes the stance of the selected military units.</summary>
        public void IssueStance(Stance stance)
        {
            int[] ids = Selection.OwnUnitIds(World, World.LocalPlayerId);
            if (ids.Length > 0)
            {
                QueueCommand(new StanceCommand { PlayerId = World.LocalPlayerId, UnitIds = ids, Stance = stance });
                _audio?.PlayUi("order.stance");
                PlaySelectionAck();
            }
        }

        /// <summary>Changes the formation preference of the selected units.</summary>
        public void IssueFormation(Formation formation)
        {
            int[] ids = Selection.OwnUnitIds(World, World.LocalPlayerId);
            if (ids.Length > 0)
            {
                QueueCommand(new FormationCommand { PlayerId = World.LocalPlayerId, UnitIds = ids, Formation = formation });
                _audio?.PlayUi("order.formation");
                PlaySelectionAck();
            }
        }

        /// <summary>Enqueues choosing a hero skill for the given hero.</summary>
        /// <param name="heroId">Hero unit id.</param>
        /// <param name="skillId">Chosen skill id.</param>
        public void ChooseHeroSkill(int heroId, string skillId)
        {
            QueueCommand(new ChooseHeroSkillCommand { PlayerId = World.LocalPlayerId, UnitId = heroId, SkillId = skillId });
            _audio?.PlayUi("ui.confirm", 0.85f);
        }

        /// <summary>Cycles the manual weapon preference of the selected military units.</summary>
        public void IssueToggleWeapon()
        {
            int[] ids = Selection.OwnUnitIds(World, World.LocalPlayerId, militaryOnly: true);
            if (ids.Length > 0)
            {
                QueueCommand(new ToggleWeaponCommand { PlayerId = World.LocalPlayerId, UnitIds = ids });
                _audio?.PlayUi("order.weapon", 0.85f);
            }
        }

        /// <summary>Toggles an owned completed gate between closed and open.</summary>
        /// <param name="buildingId">Gate building id.</param>
        public void IssueToggleGate(int buildingId)
        {
            if (!World.Ended)
            {
                QueueCommand(new ToggleGateCommand { PlayerId = World.LocalPlayerId, BuildingId = buildingId });
                _audio?.PlayUi("order.build", 0.85f);
            }
        }

        /// <summary>Releases every unit and artillery piece garrisoned in an owned tower.</summary>
        /// <param name="buildingId">Tower building id.</param>
        public void IssueUngarrison(int buildingId)
        {
            if (!World.Ended)
            {
                QueueCommand(new GarrisonCommand { PlayerId = World.LocalPlayerId, BuildingId = buildingId, Ungarrison = true });
                _audio?.PlayUi("order.build", 0.85f);
            }
        }

        /// <summary>Garrisons the selected own units inside an owned completed tower.</summary>
        /// <param name="buildingId">Tower building id.</param>
        public void IssueGarrisonSelected(int buildingId)
        {
            if (World.Ended)
            {
                return;
            }

            int[] ids = Selection.OwnUnitIds(World, World.LocalPlayerId);
            if (ids.Length > 0)
            {
                QueueCommand(new GarrisonCommand { PlayerId = World.LocalPlayerId, BuildingId = buildingId, UnitIds = ids });
                _audio?.PlayUi("order.gather", 0.85f);
                PlaySelectionAck();
            }
        }

        /// <summary>Stops the selected units.</summary>
        public void IssueStop()
        {
            int[] ids = Selection.OwnUnitIds(World, World.LocalPlayerId);
            if (ids.Length > 0)
            {
                QueueCommand(new StopCommand { PlayerId = World.LocalPlayerId, UnitIds = ids });
                _audio?.PlayUi("order.stop");
            }
        }

        /// <summary>Triggers the ability of the selected hero or support unit, if any.</summary>
        public void IssueHeroAbility() => IssueUnitAbility();

        /// <summary>Triggers the ability of the selected hero or support unit, if any.</summary>
        public void IssueUnitAbility()
        {
            foreach (Unit unit in Selection.OwnUnits(World, World.LocalPlayerId))
            {
                if (unit.Def.IsHero)
                {
                    QueueCommand(new HeroAbilityCommand { PlayerId = World.LocalPlayerId, UnitId = unit.Id });
                    _views?.NotifyCast(unit.Id);
                    _audio?.PlayAt("ability.hero", unit.Pos.X, unit.Pos.Y, Camera.CenterX, Camera.CenterY, 26f, 0.95f);
                    PlaySelectionAck();
                    return;
                }

                if (!string.IsNullOrEmpty(unit.Def.AbilityEffect))
                {
                    QueueCommand(new UseAbilityCommand { PlayerId = World.LocalPlayerId, UnitId = unit.Id });
                    _views?.NotifyCast(unit.Id);
                    _audio?.PlayAt("ability.support", unit.Pos.X, unit.Pos.Y, Camera.CenterX, Camera.CenterY, 26f, 0.9f);
                    return;
                }
            }

            _audio?.PlayUi("ui.error", 0.65f);
        }

        /// <summary>Enqueues reviving a fallen hero at the main building.</summary>
        /// <param name="unitDefId">Hero unit definition id.</param>
        public void ReviveHero(string unitDefId)
        {
            if (unitDefId != null && !World.Ended)
            {
                QueueCommand(new ReviveHeroCommand { PlayerId = World.LocalPlayerId, UnitDefId = unitDefId });
                _audio?.PlayUi("ui.confirm", 0.9f);
            }
        }

        /// <summary>Arms or disarms attack-move mode for the next left click.</summary>
        public void ToggleAttackMove()
        {
            if (World.Ended) return;
            AttackMoveArmed = !AttackMoveArmed;
            if (AttackMoveArmed)
            {
                PatrolArmed = false;
                PlacingDefId = null;
            }

            CancelFormationDrag();

            _audio?.PlayUi(AttackMoveArmed ? "order.attack" : "ui.cancel", 0.8f);
        }

        /// <summary>Arms or disarms patrol mode for the next left click.</summary>
        public void TogglePatrol()
        {
            if (World.Ended) return;
            PatrolArmed = !PatrolArmed;
            if (PatrolArmed)
            {
                AttackMoveArmed = false;
                PlacingDefId = null;
            }

            CancelFormationDrag();

            _audio?.PlayUi(PatrolArmed ? "order.patrol" : "ui.cancel", 0.8f);
        }

        /// <summary>Shows or hides the event log panel (F12).</summary>
        public void ToggleEventLog()
        {
            EventLogVisible = !EventLogVisible;
            _audio?.PlayUi(EventLogVisible ? "ui.open" : "ui.close", 0.75f);
        }

        /// <summary>Opens or closes the in-game chat panel.</summary>
        public void ToggleChat()
        {
            if (Screen != GameScreen.InGame || World == null || World.Ended)
            {
                return;
            }

            ChatVisible = !ChatVisible;
            if (ChatVisible)
            {
                DiplomacyVisible = false;
                ChatInput.Clear();
                if (_chatLog.Count == 0)
                {
                    _chatLog.Add(Loc.T("chat.welcome"));
                }
            }

            _audio?.PlayUi(ChatVisible ? "ui.open" : "ui.close", 0.8f);
        }

        /// <summary>Closes the in-game chat panel.</summary>
        public void CloseChat()
        {
            if (ChatVisible)
            {
                ChatVisible = false;
                _audio?.PlayUi("ui.close", 0.75f);
            }
        }

        /// <summary>Switches in-game chat between all players and allies only.</summary>
        public void ToggleChatChannel()
        {
            ChatAlliesOnly = !ChatAlliesOnly;
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Appends the typed in-game chat line to the local chat log.</summary>
        public void SendChatMessage()
        {
            if (ChatInput.IsEmpty || World == null)
            {
                return;
            }

            string prefix = ChatAlliesOnly ? "[" + Loc.T("chat.allies") + "] " : string.Empty;
            string text = ChatInput.Text.Trim();
            _chatLog.Add(prefix + Profile.ProfileName + ": " + text);
            if (_chatLog.Count > 30)
            {
                _chatLog.RemoveAt(0);
            }

            if (IsNetworkMatch && _network != null)
            {
                _network.SendMatchChat(text, ChatAlliesOnly);
            }

            ChatInput.Clear();
            _audio?.PlayUi("ui.click", 0.65f);
        }

        /// <summary>Opens or closes the in-game diplomacy transfer panel.</summary>
        public void ToggleDiplomacy()
        {
            if (Screen != GameScreen.InGame || World == null || World.Ended)
            {
                return;
            }

            DiplomacyVisible = !DiplomacyVisible;
            if (DiplomacyVisible)
            {
                ChatVisible = false;
                _diplomacyGold = 0;
                _diplomacyWood = 0;
                _diplomacyFood = 0;
                _diplomacyTargetIndex = FindNextDiplomacyTarget(World.LocalPlayerId, -1);
            }

            _audio?.PlayUi(DiplomacyVisible ? "ui.open" : "ui.close", 0.8f);
        }

        /// <summary>Cycles the diplomacy recipient to the next non-human player.</summary>
        /// <param name="direction">+1 or -1.</param>
        public void CycleDiplomacyTarget(int direction)
        {
            if (World == null || World.Players.Count <= 1)
            {
                _diplomacyTargetIndex = 0;
                return;
            }

            int humanId = World.LocalPlayerId;
            int current = _diplomacyTargetIndex;
            for (int step = 0; step < World.Players.Count; step++)
            {
                int candidate = ((current + direction * (step + 1)) % World.Players.Count + World.Players.Count) % World.Players.Count;
                if (World.Players[candidate].Id != humanId)
                {
                    _diplomacyTargetIndex = candidate;
                    break;
                }
            }

            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>
        /// Finds the next diplomacy target using the specified human id
        /// </summary>
        /// <param name="humanId">The human id</param>
        /// <param name="current">The current</param>
        /// <returns>The int</returns>
        private int FindNextDiplomacyTarget(int humanId, int current)
        {
            if (World == null || World.Players.Count == 0)
            {
                return 0;
            }

            for (int i = 0; i < World.Players.Count; i++)
            {
                if (i != current && World.Players[i].Id != humanId)
                {
                    return i;
                }
            }

            return 0;
        }

        /// <summary>Adjusts one staged diplomacy resource amount.</summary>
        /// <param name="resource">0 gold, 1 wood, 2 food.</param>
        /// <param name="delta">Amount delta (for example +/-50).</param>
        public void AdjustDiplomacyAmount(int resource, int delta)
        {
            if (resource == 0)
            {
                _diplomacyGold = Math.Clamp(_diplomacyGold + delta, 0, 9999);
            }
            else if (resource == 1)
            {
                _diplomacyWood = Math.Clamp(_diplomacyWood + delta, 0, 9999);
            }
            else
            {
                _diplomacyFood = Math.Clamp(_diplomacyFood + delta, 0, 9999);
            }

            _audio?.PlayUi("ui.slider", 0.6f);
        }

        /// <summary>Enqueues the staged resource transfer to the selected player.</summary>
        public void ConfirmDiplomacyTransfer()
        {
            if (World == null || World.Players.Count <= 1 || _diplomacyTargetIndex < 0 || _diplomacyTargetIndex >= World.Players.Count)
            {
                _audio?.PlayUi("ui.cancel", 0.7f);
                return;
            }

            PlayerState target = World.Players[_diplomacyTargetIndex];
            if (target.Id == World.LocalPlayerId || (_diplomacyGold == 0 && _diplomacyWood == 0 && _diplomacyFood == 0))
            {
                _audio?.PlayUi("ui.cancel", 0.7f);
                return;
            }

            QueueCommand(new TransferCommand
            {
                PlayerId = World.LocalPlayerId,
                TargetPlayerId = target.Id,
                Gold = _diplomacyGold,
                Wood = _diplomacyWood,
                Food = _diplomacyFood
            });
            _diplomacyGold = 0;
            _diplomacyWood = 0;
            _diplomacyFood = 0;
            _audio?.PlayUi("ui.confirm");
        }

        /// <summary>Shows or hides battlefield terrain colours on the minimap.</summary>
        public void ToggleMinimapTerrain()
        {
            MinimapShowTerrain = !MinimapShowTerrain;
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Switches minimap unit colours between army colours and ally/enemy.</summary>
        public void ToggleMinimapColorMode()
        {
            MinimapAllyColors = !MinimapAllyColors;
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Hides or restores the lower selection and command panels.</summary>
        public void ToggleBottomHud()
        {
            BottomHudHidden = !BottomHudHidden;
            _audio?.PlayUi(BottomHudHidden ? "ui.close" : "ui.open", 0.75f);
        }

        /// <summary>Centres the camera on the human player's main building.</summary>
        public void ResetCameraToBase()
        {
            if (World == null || Camera == null)
            {
                return;
            }

            Building home = null;
            foreach (Building building in World.Buildings)
            {
                if (!building.IsDead && building.OwnerId == World.LocalPlayerId && building.Def.PopCapBonus > 0)
                {
                    home = building;
                    break;
                }
            }

            if (home != null)
            {
                Camera.MoveTo(home.Center.X + 2.0f, home.Center.Y + 0.8f);
                _audio?.PlayUi("minimap.ping", 0.65f);
            }
        }

        /// <summary>Opens the main menu immediately.</summary>
        public void GoToMainMenu()
        {
            CloseNetworkSession();
            CloseUnitDesigner();
            ClearConfirmation();
            PauseMenuVisible = false;
            MissionMenuVisible = false;
            ProfilePanelVisible = false;
            ChatVisible = false;
            DiplomacyVisible = false;
            Paused = true;
            FrontEndStatus = string.Empty;
            _audio?.PlayUi("ui.close");
            Screen = GameScreen.MainMenu;
        }

        /// <summary>True while a started battle still has progress that would be lost by leaving it.</summary>
        public bool HasUnfinishedBattle =>
            World != null && World.Mission != null && !World.Ended && !World.Mission.IsFinished &&
            (Screen == GameScreen.InGame || Screen == GameScreen.SaveGame ||
             (Screen == GameScreen.Options && _optionsReturnScreen == GameScreen.InGame) ||
             (Screen == GameScreen.LoadGame && _loadReturnScreen == GameScreen.InGame) ||
             (Screen == GameScreen.Wiki && _wikiOpenedFromGame) ||
             ((Screen == GameScreen.FactionSelect || Screen == GameScreen.CampaignSelect) && _campaignOpenedFromGame));

        /// <summary>Queues an explicit yes/no confirmation before a destructive action runs.</summary>
        private void AskConfirmation(string titleKey, string messageKey, string acceptKey, Action action, params object[] args)
        {
            _confirmTitleKey = titleKey;
            _confirmMessageKey = messageKey;
            _confirmAcceptKey = acceptKey;
            _confirmArgs = args != null && args.Length > 0 ? (object[]) args.Clone() : null;
            _confirmAction = action;
            _audio?.PlayUi("ui.open", 0.8f);
        }

        /// <summary>
        /// Clears the confirmation
        /// </summary>
        private void ClearConfirmation()
        {
            _confirmTitleKey = null;
            _confirmMessageKey = null;
            _confirmAcceptKey = null;
            _confirmArgs = null;
            _confirmAction = null;
        }

        /// <summary>Accepts the pending confirmation dialog and executes its action.</summary>
        public void AcceptConfirmation()
        {
            if (_confirmAction == null)
            {
                return;
            }

            Action action = _confirmAction;
            ClearConfirmation();
            _audio?.PlayUi("ui.confirm", 0.85f);
            action();
        }

        /// <summary>Cancels the pending confirmation dialog without changing state.</summary>
        public void CancelConfirmation()
        {
            if (_confirmAction == null)
            {
                return;
            }

            ClearConfirmation();
            _audio?.PlayUi("ui.cancel", 0.75f);
        }

        /// <summary>Returns from the current front-end screen to its logical parent.</summary>
        public void GoBackFromFrontEnd()
        {
            FrontEndStatus = string.Empty;
            _audio?.PlayUi("ui.cancel");
            switch (Screen)
            {
                case GameScreen.MainMenu:
                    ProfilePanelVisible = false;
                    break;
                case GameScreen.Options:
                    if (_optionsReturnScreen == GameScreen.InGame)
                    {
                        Screen = GameScreen.InGame;
                        PauseMenuVisible = true;
                        Paused = true;
                    }
                    else
                    {
                        Screen = _optionsReturnScreen;
                    }

                    break;
                case GameScreen.LoadGame:
                    if (_loadReturnScreen == GameScreen.InGame)
                    {
                        Screen = GameScreen.InGame;
                        PauseMenuVisible = true;
                        Paused = true;
                    }
                    else
                    {
                        Screen = _loadReturnScreen;
                    }

                    break;
                case GameScreen.FactionSelect:
                case GameScreen.CampaignSelect:
                    if (_campaignOpenedFromGame)
                    {
                        _campaignOpenedFromGame = false;
                        Screen = GameScreen.InGame;
                        PauseMenuVisible = true;
                        Paused = true;
                    }
                    else
                    {
                        Screen = GameScreen.MainMenu;
                    }

                    break;
                case GameScreen.Wiki:
                    CloseWiki(false);
                    break;
                case GameScreen.SaveGame:
                    Screen = GameScreen.InGame;
                    PauseMenuVisible = true;
                    Paused = true;
                    break;
                case GameScreen.Multiplayer:
                    if (Lobby != null && Lobby.Mode != LobbyMode.Browser)
                    {
                        CloseNetworkSession();
                        Lobby.BackToBrowser();
                    }
                    else
                    {
                        CloseNetworkSession();
                        Screen = GameScreen.MainMenu;
                    }

                    break;
                case GameScreen.Loading:
                    FinishLoading();
                    break;
                default:
                    Screen = GameScreen.MainMenu;
                    break;
            }
        }

        /// <summary>Opens or closes the local profile panel over the main menu.</summary>
        public void ToggleProfilePanel()
        {
            ProfilePanelVisible = !ProfilePanelVisible;
            FrontEndStatus = string.Empty;
            if (ProfilePanelVisible)
            {
                SelectedProfileName = Profile.ProfileName;
                int count = Persistence.ProfileStore.ListProfiles().Count;
                string suggestion = "Player " + (count + 1);
                while (Persistence.ProfileStore.ListProfiles().Exists(name => string.Equals(name, suggestion, StringComparison.OrdinalIgnoreCase)))
                {
                    count++;
                    suggestion = "Player " + (count + 1);
                }

                ProfileNameInput.SetText(suggestion);
            }

            _audio?.PlayUi(ProfilePanelVisible ? "ui.open" : "ui.close");
        }

        /// <summary>Asks for confirmation before clearing completed-mission progress for the active profile.</summary>
        public void ResetProfileProgress()
        {
            if (Profile == null)
            {
                return;
            }

            string name = Profile.ProfileName;
            AskConfirmation("confirm.reset_profile_title", "confirm.reset_profile_message", "confirm.reset_profile_accept",
                ResetProfileProgressNow, name);
        }

        /// <summary>
        /// Resets the profile progress now
        /// </summary>
        private void ResetProfileProgressNow()
        {
            if (Profile == null)
            {
                return;
            }

            Profile.CompletedMissions = new List<string>();
            Profile.MissionBestStars = new Dictionary<string, int>();
            Persistence.ProfileStore.Save(Profile);
            GameBuild.Trace($"profile_reset profile={Profile.ProfileName}");
            FrontEndStatus = Loc.T("profile.reset_done");
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Highlights a profile row in the players panel.</summary>
        /// <param name="name">Profile display name.</param>
        public void SelectProfileRow(string name)
        {
            if (!string.IsNullOrWhiteSpace(name))
            {
                SelectedProfileName = name.Trim();
                ProfileNameInput.SetText(SelectedProfileName);
            }
        }

        /// <summary>Creates a local profile from the editable name buffer and activates it.</summary>
        public void CreateProfileFromInput()
        {
            string requested = ProfileNameInput.Text;
            Persistence.PlayerProfile created = Persistence.ProfileStore.CreateProfile(requested);
            ApplyActiveProfile(created);
            GameBuild.Trace($"profile_created profile={created.ProfileName}");
            FrontEndStatus = Loc.T("profile.created", created.ProfileName);
            _audio?.PlayUi("ui.confirm");
        }

        /// <summary>Switches the active profile to a saved identity.</summary>
        /// <param name="name">Profile display name.</param>
        /// <returns>True when the profile existed and is now active.</returns>
        public bool SelectProfileByName(string name)
        {
            Persistence.PlayerProfile loaded = Persistence.ProfileStore.SelectProfile(name);
            if (loaded == null)
            {
                GameBuild.TraceWarning($"profile_select_failed name={name}");
                FrontEndStatus = Loc.T("profile.missing");
                _audio?.PlayUi("ui.cancel", 0.75f);
                return false;
            }

            ApplyActiveProfile(loaded);
            GameBuild.Trace($"profile_selected profile={loaded.ProfileName}");
            FrontEndStatus = Loc.T("profile.selected", loaded.ProfileName);
            _audio?.PlayUi("ui.confirm");
            return true;
        }

        /// <summary>Asks for confirmation before deleting a local profile.</summary>
        /// <param name="name">Profile display name.</param>
        /// <returns>True when the profile was removed immediately, false while awaiting confirmation or on failure.</returns>
        public bool DeleteProfileByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return DeleteProfileByNameNow(name);
            }

            AskConfirmation("confirm.delete_profile_title", "confirm.delete_profile_message", "confirm.delete_profile_accept",
                () => DeleteProfileByNameNow(name), name.Trim());
            return false;
        }

        /// <summary>
        /// Deletes the profile by name now using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The bool</returns>
        private bool DeleteProfileByNameNow(string name)
        {
            bool removed = Persistence.ProfileStore.DeleteProfile(name);
            if (!removed)
            {
                GameBuild.TraceWarning($"profile_delete_rejected name={name}");
                FrontEndStatus = Loc.T("profile.delete_last");
                _audio?.PlayUi("ui.cancel", 0.75f);
                return false;
            }

            ApplyActiveProfile(Persistence.ProfileStore.Load());
            GameBuild.Trace($"profile_deleted name={name}");
            FrontEndStatus = Loc.T("profile.deleted", name);
            _audio?.PlayUi("ui.cancel", 0.75f);
            return true;
        }

        /// <summary>
        /// Applies the active profile using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        private void ApplyActiveProfile(Persistence.PlayerProfile profile)
        {
            Profile = profile ?? new Persistence.PlayerProfile();
            SelectedProfileName = Profile.ProfileName;
            ProfileNameInput.SetText(Profile.ProfileName);
            Loc.SetLanguage(Profile.Language);
            _audio?.ApplyProfile(Profile);
            Lobby?.SetLocalName(Profile.ProfileName);
            ApplyResolutionFromProfile(false);
            ApplyGraphicsProfile(true);
            UpdateLayout(true);
            GameBuild.Trace($"profile_active profile={Profile.ProfileName} progress={Profile.CompletedMissions?.Count ?? 0}/{MissionCatalog.Missions.Count} language={Loc.CurrentCode} difficulty={Profile.Difficulty} resolution={Profile.Resolution}");
        }

        /// <summary>Opens the in-game encyclopedia from any screen, pausing live battles.</summary>
        public void OpenWiki()
        {
            if (Screen == GameScreen.Wiki)
            {
                return;
            }

            _wikiReturnScreen = Screen;
            _wikiOpenedFromGame = Screen == GameScreen.InGame;
            if (_wikiOpenedFromGame)
            {
                PauseMenuVisible = false;
                MissionMenuVisible = false;
                Paused = true;
                PlacingDefId = null;
                AttackMoveArmed = false;
                PatrolArmed = false;
                CancelFormationDrag();
            }

            _wikiBackStack.Clear();
            _wikiForwardStack.Clear();
            ProfilePanelVisible = false;
            FrontEndStatus = string.Empty;
            _audio?.PlayUi("ui.open");
            Screen = GameScreen.Wiki;
        }

        /// <summary>Closes the encyclopedia and returns to the screen that opened it.</summary>
        public void CloseWiki()
        {
            CloseWiki(true);
        }

        /// <summary>
        /// Closes the wiki using the specified sound
        /// </summary>
        /// <param name="sound">The sound</param>
        private void CloseWiki(bool sound)
        {
            if (Screen != GameScreen.Wiki)
            {
                return;
            }

            FrontEndStatus = string.Empty;
            if (sound)
            {
                _audio?.PlayUi("ui.close");
            }

            if (_wikiOpenedFromGame)
            {
                _wikiOpenedFromGame = false;
                Screen = GameScreen.InGame;
                PauseMenuVisible = true;
                Paused = true;
            }
            else
            {
                Screen = _wikiReturnScreen == GameScreen.Wiki ? GameScreen.MainMenu : _wikiReturnScreen;
            }
        }

        /// <summary>Opens the encyclopedia or closes it when already visible (F2).</summary>
        public void ToggleWiki()
        {
            if (Screen == GameScreen.Wiki)
            {
                CloseWiki();
            }
            else
            {
                OpenWiki();
            }
        }

        /// <summary>
        /// Captures the wiki location
        /// </summary>
        /// <returns>The wiki location</returns>
        private WikiLocation CaptureWikiLocation()
        {
            string entryId = string.Empty;
            if (_wikiEntries.Count > 0)
            {
                int index = Math.Clamp(WikiEntryIndex, 0, _wikiEntries.Count - 1);
                entryId = _wikiEntries[index].Id;
            }

            return new WikiLocation { Category = WikiCategoryIndex, EntryId = entryId, Scroll = WikiScroll };
        }

        /// <summary>
        /// Pushes the wiki history
        /// </summary>
        private void PushWikiHistory()
        {
            if (Screen != GameScreen.Wiki)
            {
                return;
            }

            EnsureWikiEntries();
            _wikiForwardStack.Clear();
            _wikiBackStack.Add(CaptureWikiLocation());
            if (_wikiBackStack.Count > WikiHistoryLimit)
            {
                _wikiBackStack.RemoveAt(0);
            }
        }

        /// <summary>
        /// Applies the wiki location using the specified location
        /// </summary>
        /// <param name="location">The location</param>
        private void ApplyWikiLocation(WikiLocation location)
        {
            int categoryCount = WikiCatalog.CategoryCount;
            int category = ((location.Category % categoryCount) + categoryCount) % categoryCount;
            List<WikiEntry> entries = WikiCatalog.Build(Database, category);
            int index = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Id == location.EntryId)
                {
                    index = i;
                    break;
                }
            }

            WikiCategoryIndex = category;
            _wikiCachedCategory = category;
            _wikiCachedLanguage = Loc.CurrentCode;
            _wikiEntries.Clear();
            _wikiEntries.AddRange(entries);
            WikiEntryIndex = entries.Count == 0 ? 0 : Math.Clamp(index, 0, entries.Count - 1);
            WikiScroll = 0;
            SetWikiScroll(location.Scroll);
        }

        /// <summary>Navigates to an encyclopedia entry by category and id (used by inline cross-links).</summary>
        /// <param name="category">Target category index.</param>
        /// <param name="entryId">Target entry id.</param>
        /// <returns>True when the target exists and was selected.</returns>
        public bool NavigateWikiLink(int category, string entryId)
        {
            if (Screen != GameScreen.Wiki || string.IsNullOrEmpty(entryId))
            {
                return false;
            }

            int categoryCount = WikiCatalog.CategoryCount;
            int nextCategory = ((category % categoryCount) + categoryCount) % categoryCount;
            List<WikiEntry> entries = WikiCatalog.Build(Database, nextCategory);
            int nextIndex = -1;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Id == entryId)
                {
                    nextIndex = i;
                    break;
                }
            }

            if (nextIndex < 0)
            {
                return false;
            }

            WikiLocation current = CaptureWikiLocation();
            if (current.Category == nextCategory && current.EntryId == entryId)
            {
                SetWikiScroll(0);
                return true;
            }

            _wikiForwardStack.Clear();
            _wikiBackStack.Add(current);
            if (_wikiBackStack.Count > WikiHistoryLimit)
            {
                _wikiBackStack.RemoveAt(0);
            }

            WikiCategoryIndex = nextCategory;
            _wikiCachedCategory = nextCategory;
            _wikiCachedLanguage = Loc.CurrentCode;
            _wikiEntries.Clear();
            _wikiEntries.AddRange(entries);
            WikiEntryIndex = nextIndex;
            WikiScroll = 0;
            _audio?.PlayUi("ui.click", 0.55f);
            return true;
        }

        /// <summary>Returns to the previously visited encyclopedia entry/category.</summary>
        public void WikiGoBack()
        {
            if (Screen != GameScreen.Wiki || _wikiBackStack.Count == 0)
            {
                return;
            }

            WikiLocation target = _wikiBackStack[_wikiBackStack.Count - 1];
            _wikiBackStack.RemoveAt(_wikiBackStack.Count - 1);
            _wikiForwardStack.Add(CaptureWikiLocation());
            if (_wikiForwardStack.Count > WikiHistoryLimit)
            {
                _wikiForwardStack.RemoveAt(0);
            }

            ApplyWikiLocation(target);
            _audio?.PlayUi("ui.tab", 0.65f);
        }

        /// <summary>Revisits the next entry/category after going back in the encyclopedia history.</summary>
        public void WikiGoForward()
        {
            if (Screen != GameScreen.Wiki || _wikiForwardStack.Count == 0)
            {
                return;
            }

            WikiLocation target = _wikiForwardStack[_wikiForwardStack.Count - 1];
            _wikiForwardStack.RemoveAt(_wikiForwardStack.Count - 1);
            _wikiBackStack.Add(CaptureWikiLocation());
            if (_wikiBackStack.Count > WikiHistoryLimit)
            {
                _wikiBackStack.RemoveAt(0);
            }

            ApplyWikiLocation(target);
            _audio?.PlayUi("ui.tab", 0.65f);
        }

        /// <summary>Switches to a specific encyclopedia category (0..6).</summary>
        /// <param name="category">Category index.</param>
        public void SetWikiCategory(int category)
        {
            int count = WikiCatalog.CategoryCount;
            int next = ((category % count) + count) % count;
            if (next == WikiCategoryIndex && Screen == GameScreen.Wiki)
            {
                return;
            }

            PushWikiHistory();
            WikiCategoryIndex = next;
            WikiEntryIndex = 0;
            WikiScroll = 0;
            EnsureWikiEntries();
            _audio?.PlayUi("ui.tab");
        }

        /// <summary>Cycles to the previous or next encyclopedia category.</summary>
        /// <param name="delta">Number of categories to move.</param>
        public void CycleWikiCategory(int delta)
        {
            SetWikiCategory(WikiCategoryIndex + delta);
        }

        /// <summary>Selects an entry of the active encyclopedia category, clamped to its range.</summary>
        /// <param name="index">Zero-based entry index.</param>
        public void SelectWikiEntry(int index)
        {
            EnsureWikiEntries();
            if (_wikiEntries.Count == 0)
            {
                WikiEntryIndex = 0;
                WikiScroll = 0;
                return;
            }

            int next = Math.Clamp(index, 0, _wikiEntries.Count - 1);
            if (next == WikiEntryIndex)
            {
                WikiScroll = 0;
                return;
            }

            PushWikiHistory();
            WikiEntryIndex = next;
            WikiScroll = 0;
            _audio?.PlayUi("ui.click", 0.55f);
        }

        /// <summary>Cycles the selected entry inside the active encyclopedia category.</summary>
        /// <param name="delta">Entry step (+1 or -1).</param>
        public void CycleWikiEntry(int delta)
        {
            EnsureWikiEntries();
            int count = _wikiEntries.Count;
            if (count == 0)
            {
                return;
            }

            int next = ((WikiEntryIndex + delta) % count + count) % count;
            if (next != WikiEntryIndex)
            {
                PushWikiHistory();
                WikiEntryIndex = next;
                WikiScroll = 0;
            }

            _audio?.PlayUi("ui.click", 0.55f);
        }

        /// <summary>Adjusts the detail scroll offset, clamped to a non-negative value.</summary>
        /// <param name="delta">Line delta.</param>
        public void ScrollWiki(int delta)
        {
            SetWikiScroll(WikiScroll + delta);
        }

        /// <summary>Sets the detail scroll offset, clamped at the current content end.</summary>
        /// <param name="scroll">Requested first line.</param>
        public void SetWikiScroll(int scroll)
        {
            EnsureWikiEntries();
            int total = 0;
            if (_wikiEntries.Count > 0)
            {
                WikiEntry entry = _wikiEntries[Math.Clamp(WikiEntryIndex, 0, _wikiEntries.Count - 1)];
                total = HudController.CountWikiVisualLines(entry);
            }

            int max = Math.Max(0, total - HudController.WikiDetailVisibleLines);
            int clamped = Math.Clamp(scroll, 0, max);
            if (clamped != WikiScroll)
            {
                WikiScroll = clamped;
            }
        }

        /// <summary>
        /// Ensures the wiki entries
        /// </summary>
        private void EnsureWikiEntries()
        {
            if (_wikiCachedCategory == WikiCategoryIndex && _wikiCachedLanguage == Loc.CurrentCode)
            {
                return;
            }

            _wikiCachedCategory = WikiCategoryIndex;
            _wikiCachedLanguage = Loc.CurrentCode;
            _wikiEntries.Clear();
            _wikiEntries.AddRange(WikiCatalog.Build(Database, WikiCategoryIndex));
            if (_wikiEntries.Count == 0)
            {
                WikiEntryIndex = 0;
            }
            else
            {
                WikiEntryIndex = Math.Clamp(WikiEntryIndex, 0, _wikiEntries.Count - 1);
            }

            WikiScroll = 0;
        }

        /// <summary>Opens the faction selector from the main menu; choosing a faction shows the campaign mission screen.</summary>
        public void OpenCampaignSelect()
        {
            _campaignOpenedFromGame = false;
            string preferred = Profile?.SelectedMission ?? CurrentMissionId;
            SelectedCampaign = FrontEndCatalog.CampaignIndexForMission(preferred);
            SelectedMissionId = Missions.MissionCatalog.Find(preferred) != null ? preferred : Missions.MissionCatalog.DefaultId;
            FrontEndStatus = string.Empty;
            ProfilePanelVisible = false;
            _audio?.PlayUi("ui.open");
            Screen = GameScreen.FactionSelect;
        }

        /// <summary>Opens the faction selector from the pause or in-game mission menu after confirmation.</summary>
        public void OpenCampaignSelectFromGame()
        {
            if (HasUnfinishedBattle && Screen == GameScreen.InGame)
            {
                AskConfirmation("confirm.leave_title", "confirm.leave_message", "confirm.leave_accept", OpenCampaignSelectFromGameNow);
                return;
            }

            OpenCampaignSelectFromGameNow();
        }

        /// <summary>
        /// Opens the campaign select from game now
        /// </summary>
        private void OpenCampaignSelectFromGameNow()
        {
            _campaignOpenedFromGame = true;
            SelectedCampaign = FrontEndCatalog.CampaignIndexForMission(CurrentMissionId);
            SelectedMissionId = Missions.MissionCatalog.Find(CurrentMissionId) != null ? CurrentMissionId : Missions.MissionCatalog.Missions[0].Id;
            PauseMenuVisible = false;
            FrontEndStatus = string.Empty;
            _audio?.PlayUi("ui.open");
            Screen = GameScreen.FactionSelect;
        }

        /// <summary>Cycles the highlighted faction inside the faction selector.</summary>
        /// <param name="direction">+1 next or -1 previous.</param>
        public void CycleFactionSelection(int direction)
        {
            int[] order = FrontEndCatalog.FactionSelectOrder;
            int position = 0;
            for (int i = 0; i < order.Length; i++)
            {
                if (order[i] == SelectedCampaign)
                {
                    position = i;
                    break;
                }
            }

            int next = order[((position + direction) % order.Length + order.Length) % order.Length];
            if (next != SelectedCampaign)
            {
                SelectedCampaign = next;
                System.Collections.Generic.List<Missions.MissionInfo> chain = FrontEndCatalog.MissionsForCampaign(next);
                if (chain.Count > 0 && (Missions.MissionCatalog.Find(SelectedMissionId) == null || Missions.MissionCatalog.Find(SelectedMissionId).Campaign != next))
                {
                    SelectedMissionId = chain[0].Id;
                }

                FrontEndStatus = string.Empty;
                _audio?.PlayUi("ui.tab");
            }
        }

        /// <summary>Chooses a faction and opens the existing campaign mission selector for it.</summary>
        /// <param name="index">Zero-based campaign/faction index.</param>
        public void ChooseFaction(int index)
        {
            int count = FrontEndCatalog.Campaigns.Length;
            int next = ((index % count) + count) % count;
            SelectedCampaign = next;
            System.Collections.Generic.List<Missions.MissionInfo> chain = FrontEndCatalog.MissionsForCampaign(next);
            string preferred = _campaignOpenedFromGame ? CurrentMissionId : (Profile?.SelectedMission ?? CurrentMissionId);
            if (chain.Count > 0 && (string.IsNullOrEmpty(preferred) || FrontEndCatalog.CampaignIndexForMission(preferred) != next || Missions.MissionCatalog.Find(preferred) == null))
            {
                SelectedMissionId = chain[0].Id;
            }
            else if (Missions.MissionCatalog.Find(preferred) != null)
            {
                SelectedMissionId = preferred;
            }

            FrontEndStatus = string.Empty;
            _audio?.PlayUi("ui.confirm");
            Screen = GameScreen.CampaignSelect;
        }

        /// <summary>Selects a campaign index in the mission selector.</summary>
        /// <param name="index">Zero-based campaign index.</param>
        public void SelectCampaign(int index)
        {
            int count = FrontEndCatalog.Campaigns.Length;
            int next = ((index % count) + count) % count;
            bool changed = next != SelectedCampaign;
            SelectedCampaign = next;
            System.Collections.Generic.List<Missions.MissionInfo> chain = FrontEndCatalog.MissionsForCampaign(next);
            if (chain.Count > 0 && (Missions.MissionCatalog.Find(SelectedMissionId) == null || Missions.MissionCatalog.Find(SelectedMissionId).Campaign != next))
            {
                SelectedMissionId = chain[0].Id;
            }

            FrontEndStatus = string.Empty;
            if (changed)
            {
                _audio?.PlayUi("ui.tab");
            }
        }

        /// <summary>True when a campaign mission is unlocked for the current profile.</summary>
        /// <param name="missionId">Mission id.</param>
        /// <returns>True when selectable.</returns>
        public bool IsMissionUnlocked(string missionId)
        {
#if DEBUG
            return Missions.MissionCatalog.IsSelectable(true, Profile, missionId);
#else
            return Missions.MissionCatalog.IsSelectable(false, Profile, missionId);
#endif
        }

        /// <summary>Selects a mission row inside the campaign screen, respecting unlocks.</summary>
        /// <param name="missionId">Mission id.</param>
        public void SelectCampaignMission(string missionId)
        {
            Missions.MissionInfo info = Missions.MissionCatalog.Find(missionId);
            if (info == null || info.Campaign != SelectedCampaign)
            {
                return;
            }

            bool normallyUnlocked = Missions.MissionCatalog.IsUnlocked(Profile, missionId);
            if (!IsMissionUnlocked(missionId))
            {
                GameBuild.TraceWarning($"campaign_mission_locked mission={missionId}");
                Missions.MissionInfo previous = Missions.MissionCatalog.PreviousMission(missionId);
                FrontEndStatus = Loc.T("campaign.locked_status", previous != null ? Loc.T(previous.Name) : Loc.T(info.Name));
                _audio?.PlayUi("ui.cancel", 0.75f);
                return;
            }

            bool changed = SelectedMissionId != missionId;
            SelectedMissionId = missionId;
            FrontEndStatus = string.Empty;
            if (GameBuild.UnlockAllContent && !normallyUnlocked)
            {
                GameBuild.Trace($"debug_unlock_override mission={missionId} campaign={info.Campaign}");
            }

            GameBuild.Trace($"campaign_mission_selected mission={missionId} campaign={SelectedCampaign} normallyUnlocked={normallyUnlocked}");
            if (changed)
            {
                _audio?.PlayUi("ui.tab");
            }
        }

        /// <summary>Cycles the selected campaign in the mission selector.</summary>
        /// <param name="direction">+1 next or -1 previous.</param>
        public void CycleCampaign(int direction) => SelectCampaign(SelectedCampaign + direction);

        /// <summary>Cycles the persisted default difficulty.</summary>
        /// <param name="direction">+1 harder or -1 easier.</param>
        public void CycleDifficulty(int direction)
        {
            Profile.Difficulty = FrontEndCatalog.CycleDifficulty(Profile.Difficulty, direction);
            Persistence.ProfileStore.Save(Profile);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Starts the selected campaign mission through the narrative loading screen.</summary>
        public void ConfirmCampaign()
        {
            string missionId = string.IsNullOrEmpty(SelectedMissionId) ? FrontEndCatalog.Campaigns[SelectedCampaign].MissionId : SelectedMissionId;
            Missions.MissionInfo info = Missions.MissionCatalog.Find(missionId);
            if (info == null || !IsMissionUnlocked(info.Id))
            {
                GameBuild.TraceWarning($"campaign_confirm_locked mission={missionId}");
                Missions.MissionInfo previous = info != null ? Missions.MissionCatalog.PreviousMission(info.Id) : null;
                FrontEndStatus = Loc.T("campaign.locked_status", previous != null ? Loc.T(previous.Name) : info != null ? Loc.T(info.Name) : missionId);
                _audio?.PlayUi("ui.cancel", 0.75f);
                return;
            }

            if (GameBuild.UnlockAllContent && !Missions.MissionCatalog.IsUnlocked(Profile, info.Id))
            {
                GameBuild.Trace($"debug_unlock_override mission={info.Id} source=confirm");
            }

            GameBuild.Trace($"campaign_confirm mission={info.Id} campaign={info.Campaign}");
            _audio?.PlayUi("ui.confirm");
            BeginMissionWithLoading(info.Id);
        }

        /// <summary>Opens the custom battle configuration screen.</summary>
        public void OpenCustomGame()
        {
            FrontEndStatus = string.Empty;
            ProfilePanelVisible = false;
            SelectedMap = 0;
            CustomFactionIndex = FrontEndCatalog.MapAt(0).SuggestedFaction;
            CustomOpponentCount = 1;
            CustomOpenSlots = 0;
            CustomColorIndex = 0;
            CustomTeam = 1;
            ResetCustomOpponentSlots();
            _audio?.PlayUi("ui.open");
            Screen = GameScreen.CustomGame;
        }

        /// <summary>True when the custom map at an index is available to the active profile.</summary>
        /// <param name="index">Zero-based map index.</param>
        /// <returns>True for regular maps and unlocked special maps.</returns>
        public bool IsMapUnlocked(int index)
        {
#if DEBUG
            return GameBuild.UnlockAllContent || FrontEndCatalog.MapAt(index).IsUnlocked(Profile);
#else
            return FrontEndCatalog.MapAt(index).IsUnlocked(Profile);
#endif
        }

        /// <summary>Maximum number of additional seats (opponents or open slots) allowed by the selected custom map.</summary>
        private int CustomSeatLimit => System.Math.Max(0, FrontEndCatalog.MapAt(SelectedMap).Players - 1);

        /// <summary>Selects a custom map row.</summary>
        /// <param name="index">Zero-based map index.</param>
        public void SelectCustomMap(int index)
        {
            int count = FrontEndCatalog.MapCount;
            int next = ((index % count) + count) % count;
            CustomMapInfo candidate = FrontEndCatalog.MapAt(next);
            if (!IsMapUnlocked(next))
            {
                CampaignInfo campaign = FrontEndCatalog.Campaigns[System.Math.Clamp(candidate.UnlockCampaign, 0, FrontEndCatalog.Campaigns.Length - 1)];
                FrontEndStatus = Loc.T("custom.map_locked_status", Loc.T(campaign.Name));
                GameBuild.TraceWarning($"custom_map_locked map={candidate.MissionId} campaign={candidate.UnlockCampaign}");
                _audio?.PlayUi("ui.cancel", 0.75f);
                return;
            }

            bool changed = next != SelectedMap;
            SelectedMap = next;
            CustomFactionIndex = candidate.SuggestedFaction;
            CustomOpponentCount = System.Math.Min(CustomOpponentCount, CustomSeatLimit);
            CustomOpenSlots = System.Math.Min(CustomOpenSlots, System.Math.Max(0, CustomSeatLimit - CustomOpponentCount));
            if (changed)
            {
                ResetCustomOpponentSlots();
                FrontEndStatus = string.Empty;
                _audio?.PlayUi("ui.tab");
            }
        }

        /// <summary>Cycles the custom game faction.</summary>
        /// <param name="direction">+1 next or -1 previous.</param>
        public void CycleCustomFaction(int direction)
        {
            int count = FrontEndCatalog.Campaigns.Length;
            CustomFactionIndex = ((CustomFactionIndex + direction) % count + count) % count;
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Cycles the custom game team (1-4).</summary>
        public void CycleCustomTeam()
        {
            int maxTeams = Multiplayer.LocalLobby.MaxTeams;
            CustomTeam = (CustomTeam % maxTeams) + 1;
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Cycles the custom game colour.</summary>
        public void CycleCustomColor()
        {
            CustomColorIndex = (CustomColorIndex + 1) % 3;
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Cycles the number of AI opponents in the custom battle.</summary>
        /// <param name="direction">+1 or -1.</param>
        public void CycleCustomOpponents(int direction)
        {
            int maxOpponents = CustomSeatLimit;
            int next = ((CustomOpponentCount + direction) % (maxOpponents + 1) + (maxOpponents + 1)) % (maxOpponents + 1);
            if (next != CustomOpponentCount)
            {
                CustomOpponentCount = next;
                int maxOpen = System.Math.Max(0, CustomSeatLimit - CustomOpponentCount);
                if (CustomOpenSlots > maxOpen)
                {
                    CustomOpenSlots = maxOpen;
                }

                _audio?.PlayUi("ui.toggle");
            }
        }

        /// <summary>Cycles the number of open human slots in the custom battle.</summary>
        /// <param name="direction">+1 or -1.</param>
        public void CycleCustomOpenSlots(int direction)
        {
            int maxOpen = System.Math.Max(0, CustomSeatLimit - CustomOpponentCount);
            int next = ((CustomOpenSlots + direction) % (maxOpen + 1) + (maxOpen + 1)) % (maxOpen + 1);
            if (next != CustomOpenSlots)
            {
                CustomOpenSlots = next;
                _audio?.PlayUi("ui.toggle");
            }
        }

        /// <summary>
        /// Resets the custom opponent slots
        /// </summary>
        private void ResetCustomOpponentSlots()
        {
            int[] defaultFactions = { 1, 2, 0, 1, 2, 0, 1 };
            int[] defaultColours = { 1, 2, 0, 1, 2, 0, 1 };
            for (int i = 0; i < _customOpponentFactions.Length; i++)
            {
                _customOpponentFactions[i] = defaultFactions[i % defaultFactions.Length];
                _customOpponentColours[i] = defaultColours[i % defaultColours.Length];
                _customOpponentTeams[i] = 2;
            }
        }

        /// <summary>Returns the faction index configured for an AI opponent row.</summary>
        /// <param name="index">Zero-based opponent index (0-6).</param>
        /// <returns>Faction index (0-2).</returns>
        public int CustomOpponentFaction(int index)
        {
            return _customOpponentFactions[Math.Clamp(index, 0, _customOpponentFactions.Length - 1)];
        }

        /// <summary>Returns the colour index configured for an AI opponent row.</summary>
        /// <param name="index">Zero-based opponent index (0-6).</param>
        /// <returns>Colour index (0-2).</returns>
        public int CustomOpponentColour(int index)
        {
            return _customOpponentColours[Math.Clamp(index, 0, _customOpponentColours.Length - 1)];
        }

        /// <summary>Returns the team configured for an AI opponent row.</summary>
        /// <param name="index">Zero-based opponent index (0-6).</param>
        /// <returns>Team number (1-4).</returns>
        public int CustomOpponentTeam(int index)
        {
            return _customOpponentTeams[Math.Clamp(index, 0, _customOpponentTeams.Length - 1)];
        }

        /// <summary>Cycles the faction of an AI opponent row in the custom game table.</summary>
        /// <param name="index">Zero-based opponent index.</param>
        /// <param name="direction">+1 or -1.</param>
        public void CycleCustomOpponentFaction(int index, int direction)
        {
            int slot = Math.Clamp(index, 0, _customOpponentFactions.Length - 1);
            _customOpponentFactions[slot] = ((_customOpponentFactions[slot] + direction) % 3 + 3) % 3;
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Cycles the colour of an AI opponent row in the custom game table.</summary>
        /// <param name="index">Zero-based opponent index.</param>
        /// <param name="direction">+1 or -1.</param>
        public void CycleCustomOpponentColour(int index, int direction)
        {
            int slot = Math.Clamp(index, 0, _customOpponentColours.Length - 1);
            _customOpponentColours[slot] = ((_customOpponentColours[slot] + direction) % 3 + 3) % 3;
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Cycles the team of an AI opponent row in the custom game table (1-4).</summary>
        /// <param name="index">Zero-based opponent index.</param>
        /// <param name="direction">+1 or -1.</param>
        public void CycleCustomOpponentTeam(int index, int direction)
        {
            int slot = Math.Clamp(index, 0, _customOpponentTeams.Length - 1);
            int maxTeams = Multiplayer.LocalLobby.MaxTeams;
            _customOpponentTeams[slot] = ((_customOpponentTeams[slot] - 1 + direction) % maxTeams + maxTeams) % maxTeams + 1;
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Starts the configured custom battle from a generated skirmish mission.</summary>
        public void ConfirmCustomGame()
        {
            if (!IsMapUnlocked(SelectedMap))
            {
                CustomMapInfo blocked = FrontEndCatalog.MapAt(SelectedMap);
                CampaignInfo blockedCampaign = FrontEndCatalog.Campaigns[System.Math.Clamp(blocked.UnlockCampaign, 0, FrontEndCatalog.Campaigns.Length - 1)];
                FrontEndStatus = Loc.T("custom.map_locked_status", Loc.T(blockedCampaign.Name));
                _audio?.PlayUi("ui.cancel", 0.75f);
                return;
            }

            string factionId = FrontEndCatalog.FactionIdForCampaign(CustomFactionIndex);
            _skirmishTemplate = FrontEndCatalog.MapAt(SelectedMap).MissionId;
            _skirmishFaction = factionId;
            _skirmishDifficulty = string.IsNullOrEmpty(Profile.Difficulty) ? "normal" : Profile.Difficulty;
            _skirmishOpponents = CustomOpponentCount;
            _skirmishOpenSlots = CustomOpenSlots;
            string[] opponentFactions = new string[CustomOpponentCount];
            for (int i = 0; i < CustomOpponentCount; i++)
            {
                opponentFactions[i] = FrontEndCatalog.FactionIdForCampaign(_customOpponentFactions[Math.Clamp(i, 0, _customOpponentFactions.Length - 1)]);
            }

            _skirmishOpponentFactions = string.Join(",", opponentFactions);
            _missionDef = Missions.SkirmishBuilder.Build(Database, _skirmishTemplate, factionId,
                _skirmishDifficulty, CustomOpponentCount, CustomOpenSlots, opponentFactions,
                CustomTeam, _customOpponentTeams);
            GameBuild.Trace($"custom_start template={_skirmishTemplate} faction={factionId} difficulty={_skirmishDifficulty} opponents={_skirmishOpponents} open={_skirmishOpenSlots} team={CustomTeam} opponentTeams={string.Join(",", _customOpponentTeams)}");
            CurrentMissionId = "skirmish";
            CurrentIsSkirmish = true;
            SkirmishFactionIndex = CustomFactionIndex;
            _audio?.PlayUi("ui.confirm");
            StartMission();
            Screen = GameScreen.Loading;
            StartCinematicForCurrentMission();
        }

        /// <summary>Opens the options screen from a front-end screen or from the pause menu.</summary>
        public void OpenOptions()
        {
            _optionsReturnScreen = Screen == GameScreen.InGame ? GameScreen.InGame : Screen;
            if (_optionsReturnScreen == GameScreen.InGame && OptionsTab == 3)
            {
                OptionsTab = 0;
            }

            PauseMenuVisible = false;
            ProfilePanelVisible = false;
            FrontEndStatus = string.Empty;
            _audio?.PlayUi("ui.open");
            Screen = GameScreen.Options;
        }

        /// <summary>Selects an options tab.</summary>
        /// <param name="tab">0 Video, 1 Audio, 2 Game, 3 Network, 4 Controls, 5 Effects.</param>
        public void SetOptionsTab(int tab)
        {
            int next = ((tab % 6) + 6) % 6;
            bool changed = next != OptionsTab;
            OptionsTab = next;
            FrontEndStatus = string.Empty;
            if (changed)
            {
                _audio?.PlayUi("ui.tab");
            }
        }

        /// <summary>Adjusts master volume and persists the profile.</summary>
        /// <param name="delta">Volume delta in [0, 1].</param>
        public void AdjustMasterVolume(float delta)
        {
            float before = Profile.MasterVolume;
            Profile.MasterVolume = Math.Clamp(Profile.MasterVolume + delta, 0f, 1f);
            if (Math.Abs(before - Profile.MasterVolume) < 0.0001f)
            {
                return;
            }

            Persistence.ProfileStore.Save(Profile);
            _audio?.ApplyProfile(Profile);
            _audio?.PlayUi("ui.slider", 0.85f);
        }

        /// <summary>Adjusts music volume and persists the profile.</summary>
        /// <param name="delta">Volume delta in [0, 1].</param>
        public void AdjustMusicVolume(float delta)
        {
            float before = Profile.MusicVolume;
            Profile.MusicVolume = Math.Clamp(Profile.MusicVolume + delta, 0f, 1f);
            if (Math.Abs(before - Profile.MusicVolume) < 0.0001f)
            {
                return;
            }

            Persistence.ProfileStore.Save(Profile);
            _audio?.ApplyProfile(Profile);
            _audio?.PlayUi("ui.slider", 0.85f);
        }

        /// <summary>Adjusts ambience volume and persists the profile.</summary>
        /// <param name="delta">Volume delta in [0, 1].</param>
        public void AdjustAmbienceVolume(float delta)
        {
            float before = Profile.AmbienceVolume;
            Profile.AmbienceVolume = Math.Clamp(Profile.AmbienceVolume + delta, 0f, 1f);
            if (Math.Abs(before - Profile.AmbienceVolume) < 0.0001f)
            {
                return;
            }

            Persistence.ProfileStore.Save(Profile);
            _audio?.ApplyProfile(Profile);
            _audio?.PlayUi("ui.slider", 0.85f);
        }

        /// <summary>Adjusts sound-effects volume and persists the profile.</summary>
        /// <param name="delta">Volume delta in [0, 1].</param>
        public void AdjustSfxVolume(float delta)
        {
            float before = Profile.SfxVolume;
            Profile.SfxVolume = Math.Clamp(Profile.SfxVolume + delta, 0f, 1f);
            if (Math.Abs(before - Profile.SfxVolume) < 0.0001f)
            {
                return;
            }

            Persistence.ProfileStore.Save(Profile);
            _audio?.ApplyProfile(Profile);
            _audio?.PlayUi("ui.slider", 0.85f);
        }

        /// <summary>Adjusts voices volume and persists the profile.</summary>
        /// <param name="delta">Volume delta in [0, 1].</param>
        public void AdjustVoicesVolume(float delta)
        {
            float before = Profile.VoicesVolume;
            Profile.VoicesVolume = Math.Clamp(Profile.VoicesVolume + delta, 0f, 1f);
            if (Math.Abs(before - Profile.VoicesVolume) < 0.0001f)
            {
                return;
            }

            Persistence.ProfileStore.Save(Profile);
            _audio?.ApplyProfile(Profile);
            _audio?.PlayUi("ui.slider", 0.85f);
        }

        /// <summary>Toggles audio master mute with audible feedback.</summary>
        public void ToggleMute()
        {
            bool wasMuted = Profile.Muted;
            Profile.Muted = !wasMuted;
            Persistence.ProfileStore.Save(Profile);
            if (!wasMuted)
            {
                _audio?.PlayUi("ui.toggle");
            }

            _audio?.ApplyProfile(Profile);
            if (wasMuted)
            {
                _audio?.PlayUi("ui.toggle");
            }
        }

        /// <summary>Toggles the music category mute independently.</summary>
        public void ToggleMusicMute()
        {
            Profile.MusicMuted = !Profile.MusicMuted;
            Persistence.ProfileStore.Save(Profile);
            _audio?.ApplyProfile(Profile);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Toggles the ambience category mute independently.</summary>
        public void ToggleAmbienceMute()
        {
            Profile.AmbienceMuted = !Profile.AmbienceMuted;
            Persistence.ProfileStore.Save(Profile);
            _audio?.ApplyProfile(Profile);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Toggles the effects category mute independently.</summary>
        public void ToggleSfxMute()
        {
            bool muting = !Profile.SfxMuted;
            Profile.SfxMuted = muting;
            Persistence.ProfileStore.Save(Profile);
            if (muting)
            {
                _audio?.PlayUi("ui.toggle");
            }

            _audio?.ApplyProfile(Profile);
            if (!muting)
            {
                _audio?.PlayUi("ui.toggle");
            }
        }

        /// <summary>Toggles the voices category mute independently.</summary>
        public void ToggleVoicesMute()
        {
            Profile.VoicesMuted = !Profile.VoicesMuted;
            Persistence.ProfileStore.Save(Profile);
            _audio?.ApplyProfile(Profile);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Plays a short confirmation plus a faction acknowledgement to preview the mix.</summary>
        public void TestAudioPreview()
        {
            if (_audio == null)
            {
                return;
            }

            _audio.PlayUi("ui.confirm");
            int factionIndex = FrontEndCatalog.CampaignIndexForMission(Profile?.SelectedMission ?? CurrentMissionId);
            _audio.PlayUi("voice." + AudioCatalog.VoiceSuffix(factionIndex) + ".ack1", 0.9f);
            _audio.PlayUi("wave.horn", 0.35f);
        }

        /// <summary>Toggles persistent full health bars.</summary>
        public void ToggleHealthBars()
        {
            Profile.AlwaysShowHealthBars = !Profile.AlwaysShowHealthBars;
            Persistence.ProfileStore.Save(Profile);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Adjusts screen brightness multiplier.</summary>
        /// <param name="delta">Brightness delta.</param>
        public void AdjustBrightness(float delta)
        {
            float before = Profile.Brightness;
            Profile.Brightness = Math.Clamp(Profile.Brightness + delta, 0.6f, 1.4f);
            if (Math.Abs(before - Profile.Brightness) < 0.0001f)
            {
                return;
            }

            Persistence.ProfileStore.Save(Profile);
            _audio?.PlayUi("ui.slider", 0.7f);
        }

        /// <summary>Adjusts camera pan speed multiplier.</summary>
        /// <param name="delta">Speed delta.</param>
        public void AdjustCameraPanSpeed(float delta)
        {
            float before = Profile.CameraPanSpeed;
            Profile.CameraPanSpeed = Math.Clamp(Profile.CameraPanSpeed + delta, 0.5f, 2f);
            if (Math.Abs(before - Profile.CameraPanSpeed) < 0.0001f)
            {
                return;
            }

            Persistence.ProfileStore.Save(Profile);
            _audio?.PlayUi("ui.slider", 0.7f);
        }

        /// <summary>Adjusts keyboard camera speed multiplier.</summary>
        /// <param name="delta">Speed delta.</param>
        public void AdjustCameraKeySpeed(float delta)
        {
            float before = Profile.CameraKeySpeed;
            Profile.CameraKeySpeed = Math.Clamp(Profile.CameraKeySpeed + delta, 0.5f, 2f);
            if (Math.Abs(before - Profile.CameraKeySpeed) < 0.0001f)
            {
                return;
            }

            Persistence.ProfileStore.Save(Profile);
            _audio?.PlayUi("ui.slider", 0.7f);
        }

        /// <summary>Adjusts mouse camera sensitivity multiplier.</summary>
        /// <param name="delta">Sensitivity delta.</param>
        public void AdjustMouseSensitivity(float delta)
        {
            float before = Profile.MouseSensitivity;
            Profile.MouseSensitivity = Math.Clamp(Profile.MouseSensitivity + delta, 0.5f, 2f);
            if (Math.Abs(before - Profile.MouseSensitivity) < 0.0001f)
            {
                return;
            }

            Persistence.ProfileStore.Save(Profile);
            _audio?.PlayUi("ui.slider", 0.7f);
        }

        /// <summary>Adjusts visual contrast multiplier.</summary>
        /// <param name="delta">Contrast delta.</param>
        public void AdjustContrast(float delta)
        {
            float before = Profile.Contrast;
            Profile.Contrast = Math.Clamp(Profile.Contrast + delta, 0.7f, 1.3f);
            if (Math.Abs(before - Profile.Contrast) < 0.0001f)
            {
                return;
            }

            Persistence.ProfileStore.Save(Profile);
            ApplyGraphicsProfile(false);
            _audio?.PlayUi("ui.slider", 0.7f);
        }

        /// <summary>Cycles the master graphics preset and applies every dependent option.</summary>
        public void CycleQuality()
        {
            string next = GraphicsOptions.NextQuality(Profile.Quality);
            GraphicsOptions.ApplyQualityPreset(Profile, next);
            Persistence.ProfileStore.Save(Profile);
            ApplyGraphicsProfile(true);
            FrontEndStatus = Loc.T("options.quality_preset", QualityPresetLabel(next));
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Cycles the display resolution and resizes the native window immediately when windowed.</summary>
        public void CycleResolution()
        {
            Profile.Resolution = GraphicsOptions.CycleResolution(Profile.Resolution, 1);
            Persistence.ProfileStore.Save(Profile);
            ApplyResolutionFromProfile(true);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Switches between fullscreen (default) and windowed mode and persists the choice.</summary>
        public void ToggleWindowMode()
        {
            Profile.Windowed = !Profile.Windowed;
            Persistence.ProfileStore.Save(Profile);
            ApplyResolutionFromProfile(false);
            FrontEndStatus = Loc.T("options.display_mode_applied",
                Loc.T(Profile.Windowed ? "options.display_windowed" : "options.display_fullscreen"));
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Cycles shadow quality (disables, softens or enables procedural ground shadows).</summary>
        public void CycleShadowsQuality()
        {
            Profile.ShadowsQuality = GraphicsOptions.NextTextureQuality(Profile.ShadowsQuality);
            MarkCustomQuality();
            Persistence.ProfileStore.Save(Profile);
            ApplyGraphicsProfile(false);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Cycles terrain texture quality and reloads terrain/water textures.</summary>
        public void CycleTerrainTextureQuality()
        {
            Profile.TerrainTextureQuality = GraphicsOptions.NextTextureQuality(Profile.TerrainTextureQuality);
            MarkCustomQuality();
            Persistence.ProfileStore.Save(Profile);
            ApplyGraphicsProfile(true);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Cycles object and building texture quality and reloads their textures.</summary>
        public void CycleObjectTextureQuality()
        {
            Profile.ObjectTextureQuality = GraphicsOptions.NextTextureQuality(Profile.ObjectTextureQuality);
            MarkCustomQuality();
            Persistence.ProfileStore.Save(Profile);
            ApplyGraphicsProfile(true);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Cycles unit and actor texture quality and reloads their textures.</summary>
        public void CycleActorTextureQuality()
        {
            Profile.ActorTextureQuality = GraphicsOptions.NextTextureQuality(Profile.ActorTextureQuality);
            MarkCustomQuality();
            Persistence.ProfileStore.Save(Profile);
            ApplyGraphicsProfile(true);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Toggles water reflection overlays in the live renderer.</summary>
        public void ToggleWaterReflections()
        {
            Profile.WaterReflections = !Profile.WaterReflections;
            MarkCustomQuality();
            Persistence.ProfileStore.Save(Profile);
            ApplyGraphicsProfile(false);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Toggles water refraction sway in the live renderer.</summary>
        public void ToggleWaterRefraction()
        {
            Profile.WaterRefraction = !Profile.WaterRefraction;
            MarkCustomQuality();
            Persistence.ProfileStore.Save(Profile);
            ApplyGraphicsProfile(false);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Toggles dynamic light glows in the live renderer.</summary>
        public void ToggleDynamicLights()
        {
            Profile.DynamicLights = !Profile.DynamicLights;
            MarkCustomQuality();
            Persistence.ProfileStore.Save(Profile);
            ApplyGraphicsProfile(false);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Toggles footprints and wakes in the live renderer.</summary>
        public void ToggleFootprints()
        {
            Profile.Footprints = !Profile.Footprints;
            MarkCustomQuality();
            Persistence.ProfileStore.Save(Profile);
            ApplyGraphicsProfile(false);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Toggles procedural particles and weather particles in the live renderer.</summary>
        public void ToggleParticlesEnabled()
        {
            Profile.ParticlesEnabled = !Profile.ParticlesEnabled;
            MarkCustomQuality();
            Persistence.ProfileStore.Save(Profile);
            ApplyGraphicsProfile(false);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>
        /// Commits the effect option using the specified changed
        /// </summary>
        /// <param name="changed">The changed</param>
        private void CommitEffectOption(bool changed)
        {
            if (!changed)
            {
                return;
            }

            MarkCustomQuality();
            Persistence.ProfileStore.Save(Profile);
            ApplyGraphicsProfile(false);
            _audio?.PlayUi("ui.slider", 0.7f);
        }

        /// <summary>Adjusts particle emission density in [0.25, 2] and applies it live.</summary>
        /// <param name="delta">Density delta (normally 0.05).</param>
        public void AdjustParticleDensity(float delta)
        {
            float before = Profile.ParticleDensity;
            Profile.ParticleDensity = Math.Clamp(Profile.ParticleDensity + delta,
                GraphicsOptions.ParticleDensityMin, GraphicsOptions.ParticleDensityMax);
            CommitEffectOption(Math.Abs(before - Profile.ParticleDensity) > 0.0001f);
        }

        /// <summary>Adjusts particle size in [0.5, 2] and applies it live.</summary>
        /// <param name="delta">Size delta (normally 0.05).</param>
        public void AdjustParticleSize(float delta)
        {
            float before = Profile.ParticleSize;
            Profile.ParticleSize = Math.Clamp(Profile.ParticleSize + delta,
                GraphicsOptions.ParticleSizeMin, GraphicsOptions.ParticleSizeMax);
            CommitEffectOption(Math.Abs(before - Profile.ParticleSize) > 0.0001f);
        }

        /// <summary>Adjusts particle lifetime in [0.5, 2] and applies it live.</summary>
        /// <param name="delta">Lifetime delta (normally 0.05).</param>
        public void AdjustParticleLifetime(float delta)
        {
            float before = Profile.ParticleLifetime;
            Profile.ParticleLifetime = Math.Clamp(Profile.ParticleLifetime + delta,
                GraphicsOptions.ParticleLifetimeMin, GraphicsOptions.ParticleLifetimeMax);
            CommitEffectOption(Math.Abs(before - Profile.ParticleLifetime) > 0.0001f);
        }

        /// <summary>Adjusts particle speed in [0.5, 2] and applies it live.</summary>
        /// <param name="delta">Speed delta (normally 0.05).</param>
        public void AdjustParticleSpeed(float delta)
        {
            float before = Profile.ParticleSpeed;
            Profile.ParticleSpeed = Math.Clamp(Profile.ParticleSpeed + delta,
                GraphicsOptions.ParticleSpeedMin, GraphicsOptions.ParticleSpeedMax);
            CommitEffectOption(Math.Abs(before - Profile.ParticleSpeed) > 0.0001f);
        }

        /// <summary>Adjusts particle opacity in [0.2, 1.5] and applies it live.</summary>
        /// <param name="delta">Opacity delta (normally 0.05).</param>
        public void AdjustParticleOpacity(float delta)
        {
            float before = Profile.ParticleOpacity;
            Profile.ParticleOpacity = Math.Clamp(Profile.ParticleOpacity + delta,
                GraphicsOptions.ParticleOpacityMin, GraphicsOptions.ParticleOpacityMax);
            CommitEffectOption(Math.Abs(before - Profile.ParticleOpacity) > 0.0001f);
        }

        /// <summary>Adjusts the active particle budget in [200, 5000] and applies it live.</summary>
        /// <param name="delta">Budget delta (normally 100).</param>
        public void AdjustParticleBudget(int delta)
        {
            int before = Profile.ParticleBudget;
            Profile.ParticleBudget = Math.Clamp(Profile.ParticleBudget + delta,
                GraphicsOptions.ParticleBudgetMin, GraphicsOptions.ParticleBudgetMax);
            CommitEffectOption(before != Profile.ParticleBudget);
        }

        /// <summary>Adjusts wind influence on smoke, embers and leaves in [0, 2] and applies it live.</summary>
        /// <param name="delta">Wind delta (normally 0.05).</param>
        public void AdjustParticleWind(float delta)
        {
            float before = Profile.ParticleWind;
            Profile.ParticleWind = Math.Clamp(Profile.ParticleWind + delta,
                GraphicsOptions.ParticleWindMin, GraphicsOptions.ParticleWindMax);
            CommitEffectOption(Math.Abs(before - Profile.ParticleWind) > 0.0001f);
        }

        /// <summary>Adjusts ground shadow opacity in [0.2, 2] and applies it live.</summary>
        /// <param name="delta">Opacity multiplier delta (normally 0.05).</param>
        public void AdjustShadowOpacity(float delta)
        {
            float before = Profile.ShadowOpacity;
            Profile.ShadowOpacity = Math.Clamp(Profile.ShadowOpacity + delta,
                GraphicsOptions.ShadowOpacityMin, GraphicsOptions.ShadowOpacityMax);
            CommitEffectOption(Math.Abs(before - Profile.ShadowOpacity) > 0.0001f);
        }

        /// <summary>Adjusts ground shadow softness in [0.25, 2] and applies it live.</summary>
        /// <param name="delta">Softness multiplier delta (normally 0.05).</param>
        public void AdjustShadowSoftness(float delta)
        {
            float before = Profile.ShadowSoftness;
            Profile.ShadowSoftness = Math.Clamp(Profile.ShadowSoftness + delta,
                GraphicsOptions.ShadowSoftnessMin, GraphicsOptions.ShadowSoftnessMax);
            CommitEffectOption(Math.Abs(before - Profile.ShadowSoftness) > 0.0001f);
        }

        /// <summary>Adjusts ground shadow size in [0.5, 2] and applies it live.</summary>
        /// <param name="delta">Size multiplier delta (normally 0.05).</param>
        public void AdjustShadowSize(float delta)
        {
            float before = Profile.ShadowSize;
            Profile.ShadowSize = Math.Clamp(Profile.ShadowSize + delta,
                GraphicsOptions.ShadowSizeMin, GraphicsOptions.ShadowSizeMax);
            CommitEffectOption(Math.Abs(before - Profile.ShadowSize) > 0.0001f);
        }

        /// <summary>Adjusts the horizontal sun/shadow offset in [-1, 1] and applies it live.</summary>
        /// <param name="delta">Offset delta (normally 0.05).</param>
        public void AdjustShadowOffsetX(float delta)
        {
            float before = Profile.ShadowOffsetX;
            Profile.ShadowOffsetX = Math.Clamp(Profile.ShadowOffsetX + delta,
                GraphicsOptions.ShadowOffsetMin, GraphicsOptions.ShadowOffsetMax);
            CommitEffectOption(Math.Abs(before - Profile.ShadowOffsetX) > 0.0001f);
        }

        /// <summary>Adjusts the vertical sun/shadow offset in [-1, 1] and applies it live.</summary>
        /// <param name="delta">Offset delta (normally 0.05).</param>
        public void AdjustShadowOffsetY(float delta)
        {
            float before = Profile.ShadowOffsetY;
            Profile.ShadowOffsetY = Math.Clamp(Profile.ShadowOffsetY + delta,
                GraphicsOptions.ShadowOffsetMin, GraphicsOptions.ShadowOffsetMax);
            CommitEffectOption(Math.Abs(before - Profile.ShadowOffsetY) > 0.0001f);
        }

        /// <summary>Adjusts dynamic light intensity in [0.25, 2.5] and applies it live.</summary>
        /// <param name="delta">Intensity delta (normally 0.05 or 0.1).</param>
        public void AdjustLightIntensity(float delta)
        {
            float before = Profile.LightIntensity;
            Profile.LightIntensity = Math.Clamp(Profile.LightIntensity + delta,
                GraphicsOptions.LightIntensityMin, GraphicsOptions.LightIntensityMax);
            CommitEffectOption(Math.Abs(before - Profile.LightIntensity) > 0.0001f);
        }

        /// <summary>Adjusts dynamic light radius in [0.5, 2] and applies it live.</summary>
        /// <param name="delta">Radius delta (normally 0.05).</param>
        public void AdjustLightRadius(float delta)
        {
            float before = Profile.LightRadius;
            Profile.LightRadius = Math.Clamp(Profile.LightRadius + delta,
                GraphicsOptions.LightRadiusMin, GraphicsOptions.LightRadiusMax);
            CommitEffectOption(Math.Abs(before - Profile.LightRadius) > 0.0001f);
        }

        /// <summary>Adjusts dynamic light flicker amplitude in [0, 2] and applies it live.</summary>
        /// <param name="delta">Flicker delta (normally 0.05 or 0.1).</param>
        public void AdjustLightFlicker(float delta)
        {
            float before = Profile.LightFlicker;
            Profile.LightFlicker = Math.Clamp(Profile.LightFlicker + delta,
                GraphicsOptions.LightFlickerMin, GraphicsOptions.LightFlickerMax);
            CommitEffectOption(Math.Abs(before - Profile.LightFlicker) > 0.0001f);
        }

        /// <summary>Adjusts night tint and night-light darkness in [0, 2] and applies it live.</summary>
        /// <param name="delta">Darkness delta (normally 0.05 or 0.1).</param>
        public void AdjustNightDarkness(float delta)
        {
            float before = Profile.NightDarkness;
            Profile.NightDarkness = Math.Clamp(Profile.NightDarkness + delta,
                GraphicsOptions.NightDarknessMin, GraphicsOptions.NightDarknessMax);
            CommitEffectOption(Math.Abs(before - Profile.NightDarkness) > 0.0001f);
        }

        /// <summary>Cycles the LAN adapter selection.</summary>
        public void CycleNetworkAdapter()
        {
            Profile.NetworkAdapter = Profile.NetworkAdapter == "Auto" ? "Ethernet" : Profile.NetworkAdapter == "Ethernet" ? "Wi-Fi" : "Auto";
            Persistence.ProfileStore.Save(Profile);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Cycles the LAN port selection.</summary>
        public void CycleNetworkPort()
        {
            Profile.NetworkPort = Profile.NetworkPort == 47624 ? 2302 : Profile.NetworkPort == 2302 ? 7777 : 47624;
            Persistence.ProfileStore.Save(Profile);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Returns the effective console key for a remappable action.</summary>
        /// <param name="action">Action id from KeyBindingCatalog.</param>
        /// <returns>The configured key or its default.</returns>
        public ConsoleKey GetKeyBinding(string action)
        {
            return KeyBindingCatalog.Resolve(Profile?.KeyBindings, action);
        }

        /// <summary>Cycles a remappable action to the next key not used by another action.</summary>
        /// <param name="action">Action id from KeyBindingCatalog.</param>
        public void CycleKeyBinding(string action)
        {
            if (Profile == null || string.IsNullOrEmpty(action))
            {
                return;
            }

            if (Profile.KeyBindings == null)
            {
                Profile.KeyBindings = KeyBindingCatalog.DefaultBindings();
            }

            ConsoleKey next = KeyBindingCatalog.NextAvailable(Profile.KeyBindings, action);
            Profile.KeyBindings[action] = next.ToString();
            Persistence.ProfileStore.Save(Profile);
            _audio?.PlayUi("ui.toggle", 0.75f);
        }

        /// <summary>Adjusts the global UI scale factor.</summary>
        /// <param name="delta">Scale delta (snapped to 0.05 steps inside 0.8-1.3).</param>
        public void AdjustUiScale(float delta)
        {
            float before = Profile.UiScale;
            Profile.UiScale = Math.Clamp(MathF.Round((Profile.UiScale + delta) * 20f) / 20f, 0.8f, 1.3f);
            if (Math.Abs(before - Profile.UiScale) < 0.0001f)
            {
                return;
            }

            Persistence.ProfileStore.Save(Profile);
            UpdateLayout(true);
            _audio?.PlayUi("ui.slider", 0.7f);
        }

        /// <summary>Shows or hides contextual gameplay tips during battle and remembers the choice.</summary>
        public void ToggleTutorialHints()
        {
            Profile.ShowTutorialHints = !Profile.ShowTutorialHints;
            Persistence.ProfileStore.Save(Profile);
            _audio?.PlayUi(Profile.ShowTutorialHints ? "ui.open" : "ui.close", 0.75f);
        }

        /// <summary>Shows or hides the campaign objectives panel during battle and remembers the choice.</summary>
        public void ToggleObjectivesHud()
        {
            Profile.ShowObjectivesHud = !Profile.ShowObjectivesHud;
            Persistence.ProfileStore.Save(Profile);
            _audio?.PlayUi(Profile.ShowObjectivesHud ? "ui.open" : "ui.close", 0.75f);
        }

        /// <summary>Toggles automatic saving on victory.</summary>
        public void ToggleAutoSaveOnVictory()
        {
            Profile.AutoSaveOnVictory = !Profile.AutoSaveOnVictory;
            Persistence.ProfileStore.Save(Profile);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Toggles pausing when the window loses focus.</summary>
        public void TogglePauseOnFocusLost()
        {
            Profile.PauseOnFocusLost = !Profile.PauseOnFocusLost;
            Persistence.ProfileStore.Save(Profile);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Restores default option values, keeping window mode and resolution when changed during a battle.</summary>
        public void ResetOptions()
        {
            bool inGame = OptionsOpenedFromGame;
            string previousResolution = Profile.Resolution;
            bool previousWindowed = Profile.Windowed;
            Profile.Language = "en";
            Profile.Difficulty = "normal";
            Profile.AlwaysShowHealthBars = false;
            Profile.Brightness = 1f;
            Profile.Contrast = 1f;
            Profile.CameraPanSpeed = 1f;
            Profile.CameraKeySpeed = 1f;
            Profile.MouseSensitivity = 1f;
            Profile.Quality = "high";
            Profile.Resolution = inGame ? previousResolution : "1280x720";
            Profile.Windowed = inGame && previousWindowed;
            Profile.FpsLimit = GraphicsOptions.DefaultFpsLimit;
            Profile.ShadowsQuality = "high";
            Profile.WaterReflections = true;
            Profile.WaterRefraction = true;
            Profile.DynamicLights = true;
            Profile.Footprints = true;
            Profile.ParticlesEnabled = true;
            Profile.ParticleDensity = 1f;
            Profile.ParticleSize = 1f;
            Profile.ParticleLifetime = 1f;
            Profile.ParticleSpeed = 1f;
            Profile.ParticleOpacity = 1f;
            Profile.ParticleBudget = GraphicsOptions.DefaultParticleBudget;
            Profile.ParticleWind = 1f;
            Profile.ShadowOpacity = 1f;
            Profile.ShadowSoftness = 1f;
            Profile.ShadowSize = 1f;
            Profile.ShadowOffsetX = 0f;
            Profile.ShadowOffsetY = 0f;
            Profile.LightIntensity = 1f;
            Profile.LightRadius = 1f;
            Profile.LightFlicker = 1f;
            Profile.NightDarkness = 1f;
            Profile.TerrainTextureQuality = "high";
            Profile.ObjectTextureQuality = "high";
            Profile.ActorTextureQuality = "high";
            Profile.NetworkAdapter = "Auto";
            Profile.NetworkPort = 47624;
            Profile.MasterVolume = 0.9f;
            Profile.MusicVolume = 0.8f;
            Profile.AmbienceVolume = 0.75f;
            Profile.SfxVolume = 0.8f;
            Profile.VoicesVolume = 0.85f;
            Profile.Muted = false;
            Profile.MusicMuted = false;
            Profile.AmbienceMuted = false;
            Profile.SfxMuted = false;
            Profile.VoicesMuted = false;
            Profile.UiScale = 1f;
            Profile.ShowTutorialHints = true;
            Profile.ShowObjectivesHud = true;
            Profile.AutoSaveOnVictory = false;
            Profile.PauseOnFocusLost = true;
            Profile.KeyBindings = KeyBindingCatalog.DefaultBindings();
            Loc.SetLanguage(Profile.Language);
            Persistence.ProfileStore.Save(Profile);
            _audio?.ApplyProfile(Profile);
            if (!inGame)
            {
                ApplyResolutionFromProfile(false);
            }

            ApplyGraphicsProfile(true);
            UpdateLayout(true);
            FrontEndStatus = Loc.T("options.reset_done");
            _audio?.PlayUi("ui.confirm");
        }

        /// <summary>Quick-saves the running battle into the first empty slot (or slot 1).</summary>
        public void QuickSaveGame()
        {
            if (World == null || Screen != GameScreen.InGame && Screen != GameScreen.LoadGame && Screen != GameScreen.SaveGame)
            {
                return;
            }

            SaveMetadata metadata = CreateSaveMetadata();
            metadata.Name = Loc.T("save.quick_name", CurrentMissionDisplayName());
            int slot = SaveStore.FirstEmptyOrFirstSlot();
            bool ok = SaveStore.Save(slot, World, metadata, out string error);
            SaveStatus = ok ? Loc.T("save.quick_done", slot) : Loc.T("save.failed");
            FrontEndStatus = SaveStatus;
            if (!ok && !string.IsNullOrEmpty(error))
            {
                SaveStatus += " " + error;
                GameBuild.TraceWarning($"quicksave_failed slot={slot} error={error}");
            }
            else
            {
                GameBuild.Trace($"quicksave_ok slot={slot} mission={CurrentMissionId} skirmish={CurrentIsSkirmish} hash={SimHash.ComputeHex(World)}");
            }

            _audio?.PlayUi(ok ? "ui.confirm" : "ui.cancel", 0.8f);
        }

        /// <summary>Opens the Save Game screen from the tactical pause menu.</summary>
        public void OpenSaveGame()
        {
            if (World == null || Screen != GameScreen.InGame)
            {
                return;
            }

            PauseMenuVisible = false;
            Paused = true;
            SaveSlotIndex = SaveStore.FirstEmptyOrFirstSlot();
            SaveNameInput.SetText(Loc.T("save.default_name", CurrentMissionDisplayName()));
            FrontEndStatus = string.Empty;
            SaveStatus = string.Empty;
            _audio?.PlayUi("ui.open");
            Screen = GameScreen.SaveGame;
        }

        /// <summary>Selects a slot on the Save Game screen.</summary>
        /// <param name="slot">One-based slot number.</param>
        public void SelectSaveSlot(int slot)
        {
            SaveSlotIndex = Math.Clamp(slot, 1, SaveStore.SlotCount);
        }

        /// <summary>Saves the running battle into a specific slot, asking before overwriting an occupied slot.</summary>
        /// <param name="slot">One-based slot number.</param>
        /// <returns>True when the save was written immediately, false while awaiting confirmation or on failure.</returns>
        public bool SaveGameToSlot(int slot)
        {
            if (World == null)
            {
                return false;
            }

            int index = Math.Clamp(slot, 1, SaveStore.SlotCount);
            if (SaveStore.SlotInfo(index).Exists)
            {
                AskConfirmation("confirm.overwrite_save_title", "confirm.overwrite_save_message", "confirm.overwrite_save_accept",
                    () => SaveGameToSlotNow(index), index);
                return false;
            }

            return SaveGameToSlotNow(index);
        }

        /// <summary>
        /// Saves the game to slot now using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The ok</returns>
        private bool SaveGameToSlotNow(int index)
        {
            if (World == null)
            {
                return false;
            }

            SaveMetadata metadata = CreateSaveMetadata();
            string typed = SaveNameInput.Text.Trim();
            metadata.Name = string.IsNullOrEmpty(typed) ? Loc.T("save.default_name", CurrentMissionDisplayName()) : typed;
            SaveSlotIndex = index;
            bool ok = SaveStore.Save(index, World, metadata, out string error);
            SaveStatus = ok ? Loc.T("save.slot_done", index) : Loc.T("save.failed");
            FrontEndStatus = SaveStatus;
            if (!ok && !string.IsNullOrEmpty(error))
            {
                SaveStatus += " " + error;
                GameBuild.TraceWarning($"save_failed slot={index} error={error}");
            }
            else
            {
                GameBuild.Trace($"save_ok slot={index} mission={CurrentMissionId} skirmish={CurrentIsSkirmish} hash={SimHash.ComputeHex(World)}");
            }

            _audio?.PlayUi(ok ? "ui.confirm" : "ui.cancel", 0.8f);
            return ok;
        }

        /// <summary>Saves the battle into the selected slot.</summary>
        public void SaveCurrentGame()
        {
            SaveGameToSlot(SaveSlotIndex);
        }

        /// <summary>
        /// Currents the mission display name
        /// </summary>
        /// <returns>The string</returns>
        private string CurrentMissionDisplayName()
        {
            if (CurrentIsSkirmish)
            {
                return Loc.T("custom.title");
            }

            Missions.MissionInfo info = Missions.MissionCatalog.Find(CurrentMissionId);
            return info != null ? Loc.T(info.Name) : Loc.T("custom.title");
        }

        /// <summary>
        /// Creates the save metadata
        /// </summary>
        /// <returns>The save metadata</returns>
        private SaveMetadata CreateSaveMetadata()
        {
            return new SaveMetadata
            {
                MissionId = CurrentIsSkirmish ? "skirmish" : CurrentMissionId,
                SkirmishTemplate = _skirmishTemplate,
                SkirmishFaction = _skirmishFaction,
                SkirmishDifficulty = _skirmishDifficulty,
                SkirmishOpponents = _skirmishOpponents,
                SkirmishOpenSlots = _skirmishOpenSlots,
                SkirmishOpponentFactions = _skirmishOpponentFactions
            };
        }

        /// <summary>Asks for confirmation, then deletes a save slot from the load or save browser.</summary>
        /// <param name="slot">One-based slot number.</param>
        public void DeleteSaveSlot(int slot)
        {
            int index = Math.Clamp(slot, 1, SaveStore.SlotCount);
            if (!SaveStore.SlotInfo(index).Exists)
            {
                _audio?.PlayUi("ui.cancel", 0.75f);
                return;
            }

            AskConfirmation("confirm.delete_save_title", "confirm.delete_save_message", "confirm.delete_save_accept",
                () => DeleteSaveSlotNow(index), index);
        }

        /// <summary>
        /// Deletes the save slot now using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        private void DeleteSaveSlotNow(int slot)
        {
            bool deleted = SaveStore.DeleteSlot(slot);
            GameBuild.Trace($"save_delete slot={slot} deleted={deleted}");
            _audio?.PlayUi("ui.cancel", 0.75f);
        }

        /// <summary>Loads a save slot after confirmation when it would discard an unfinished battle.</summary>
        /// <param name="slot">One-based slot number.</param>
        public bool LoadGameSlot(int slot)
        {
            if (World != null && World.Mission != null && !World.Ended && !World.Mission.IsFinished &&
                (Screen == GameScreen.InGame || (Screen == GameScreen.LoadGame && _loadReturnScreen == GameScreen.InGame)))
            {
                int index = Math.Clamp(slot, 1, SaveStore.SlotCount);
                AskConfirmation("confirm.load_slot_title", "confirm.load_slot_message", "confirm.load_slot_accept",
                    () => LoadGameSlotNow(index), index);
                return false;
            }

            return LoadGameSlotNow(slot);
        }

        /// <summary>
        /// Loads the game slot now using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        private bool LoadGameSlotNow(int slot)
        {
            LoadedSave loaded = SaveStore.LoadSlot(slot, Database);
            if (loaded == null)
            {
                GameBuild.TraceWarning($"load_failed slot={slot}");
                FrontEndStatus = Loc.T("load.failed");
                _audio?.PlayUi("ui.cancel", 0.75f);
                return false;
            }

            _missionDef = loaded.Mission;
            World = loaded.World;
            ApplyProfileCampaignUnlocks();
#if DEBUG
            ApplyDebugUnlocks();
#endif
            LastMissionStars = 0;
            LastUnlocks = null;
            CurrentMissionId = loaded.Metadata.MissionId;
            CurrentIsSkirmish = loaded.Metadata.IsSkirmish;
            if (CurrentIsSkirmish)
            {
                _skirmishTemplate = loaded.Metadata.SkirmishTemplate;
                _skirmishFaction = loaded.Metadata.SkirmishFaction;
                _skirmishDifficulty = loaded.Metadata.SkirmishDifficulty;
                _skirmishOpponents = loaded.Metadata.SkirmishOpponents;
                _skirmishOpenSlots = loaded.Metadata.SkirmishOpenSlots;
                _skirmishOpponentFactions = loaded.Metadata.SkirmishOpponentFactions ?? string.Empty;
                SkirmishFactionIndex = FrontEndCatalog.CampaignIndexForMission(_skirmishTemplate);
            }
            else
            {
                SelectedMissionId = CurrentMissionId;
                SelectedCampaign = FrontEndCatalog.CampaignIndexForMission(CurrentMissionId);
            }

            _mapHeight = loaded.Mission.Map.Height;
            Camera.Resize(loaded.Mission.Map.Width, loaded.Mission.Map.Height);
            Camera.SetZoom(1.6f);
            Building home = null;
            foreach (Building building in World.Buildings)
            {
                if (!building.IsDead && building.OwnerId == World.LocalPlayerId && building.Def.PopCapBonus > 0)
                {
                    home = building;
                    break;
                }
            }

            if (home != null)
            {
                Camera.MoveTo(home.Center.X + 2.0f, home.Center.Y + 0.8f);
            }

            _views.SetCameraView(Camera);
            _views.Bind(World, _mapHeight);
            ApplyGraphicsProfile(false);

            Selection.Clear();
            PlacingDefId = null;
            AttackMoveArmed = false;
            PatrolArmed = false;
            CancelFormationDrag();
            PauseMenuVisible = false;
            Paused = false;
            Speed = 1;
            SaveStatus = string.Empty;
            FrontEndStatus = string.Empty;
            GameBuild.Trace($"load_ok slot={slot} mission={CurrentMissionId} skirmish={CurrentIsSkirmish} time={World.Time:0.0} hash={SimHash.ComputeHex(World)}");
            Screen = GameScreen.InGame;
            _audio?.PlayUi("ui.confirm");
            return true;
        }

        /// <summary>Opens the saved-game browser.</summary>
        public void OpenLoadGame()
        {
            _loadReturnScreen = Screen == GameScreen.InGame ? GameScreen.InGame : Screen;
            PauseMenuVisible = false;
            ProfilePanelVisible = false;
            FrontEndStatus = string.Empty;
            _audio?.PlayUi("ui.open");
            Screen = GameScreen.LoadGame;
        }

        /// <summary>Opens the credits screen.</summary>
        public void OpenCredits()
        {
            FrontEndStatus = string.Empty;
            ProfilePanelVisible = false;
            _audio?.PlayUi("ui.open");
            Screen = GameScreen.Credits;
        }

        /// <summary>Opens the multiplayer lobby screen.</summary>
        public void OpenMultiplayer()
        {
            FrontEndStatus = string.Empty;
            ProfilePanelVisible = false;
            CloseNetworkSession();
            Lobby ??= new LocalLobby(Profile.ProfileName);
            Lobby.SetLocalName(Profile.ProfileName);
            Lobby.BackToBrowser();
            MultiplayerNameInput.SetText(Lobby.GameName);
            ResetMultiplayerAddressInputs();
            MultiplayerInputFocus = 0;
            _audio?.PlayUi("ui.open");
            Screen = GameScreen.Multiplayer;
        }

        /// <summary>Resets host and join address buffers from the profile network port.</summary>
        public void ResetMultiplayerAddressInputs()
        {
            int port = Profile != null && Profile.NetworkPort > 0 ? Profile.NetworkPort : 47624;
            MultiplayerHostAddressInput.SetText("ws://0.0.0.0:" + port);
            MultiplayerJoinAddressInput.SetText("ws://127.0.0.1:" + port);
        }

        /// <summary>Selects which multiplayer form text buffer receives keyboard input.</summary>
        /// <param name="focus">0 primary field, 1 host address field.</param>
        public void SetMultiplayerInputFocus(int focus)
        {
            MultiplayerInputFocus = Math.Clamp(focus, 0, 1);
        }

        /// <summary>Opens the host-game form in the multiplayer screen.</summary>
        public void LobbyOpenCreate()
        {
            CloseNetworkSession();
            Lobby.OpenCreate();
            MultiplayerNameInput.SetText(Lobby.GameName);
            MultiplayerInputFocus = 0;
            FrontEndStatus = string.Empty;
            _audio?.PlayUi("ui.tab");
        }

        /// <summary>Opens the join browser, clears old rooms and probes the entered address.</summary>
        public void LobbyOpenJoin()
        {
            CloseNetworkSession();
            Lobby.OpenJoin();
            Lobby.ClearSessions();
            MultiplayerInputFocus = 0;
            FrontEndStatus = Loc.T("mp.probing");
            _audio?.PlayUi("ui.tab");
            StartLobbyProbe();
        }

        /// <summary>Refreshes the found-games list without changing the entered address.</summary>
        public void LobbyRefresh()
        {
            if (Lobby == null || Lobby.Mode != LobbyMode.Join)
            {
                LobbyOpenJoin();
                return;
            }

            EnsureNetworkSession();
            Lobby.ClearSessions();
            FrontEndStatus = Loc.T("mp.probing");
            _audio?.PlayUi("ui.load");
            StartLobbyProbe();
        }

        /// <summary>
        /// Starts the lobby probe
        /// </summary>
        private void StartLobbyProbe()
        {
            if (OperatingSystem.IsBrowser())
            {
                FrontEndStatus = Loc.T("mp.network_unavailable");
                return;
            }

            if (!NetworkAddress.TryParse(MultiplayerJoinAddressInput.Text, Profile.NetworkPort, out Uri address))
            {
                FrontEndStatus = Loc.T("mp.invalid_address");
                _audio?.PlayUi("ui.cancel", 0.75f);
                return;
            }

            EnsureNetworkSession();
            _network.Probe(address, Profile.ProfileName);
        }

        /// <summary>Asks before leaving an active multiplayer room; leaves browser/form screens immediately.</summary>
        public void RequestLobbyLeaveRoom()
        {
            if (Lobby != null && Lobby.Mode == LobbyMode.Room)
            {
                AskConfirmation("confirm.leave_room_title", "confirm.leave_room_message", "confirm.leave_room_accept", LobbyBackToBrowser);
                return;
            }

            LobbyBackToBrowser();
        }

        /// <summary>Returns to the multiplayer browser and closes any active room or probe immediately.</summary>
        public void LobbyBackToBrowser()
        {
            CloseNetworkSession();
            Lobby.BackToBrowser();
            FrontEndStatus = string.Empty;
            _audio?.PlayUi("ui.close", 0.75f);
        }

        /// <summary>Selects a found game in the join browser.</summary>
        /// <param name="index">Zero-based session index.</param>
        public void LobbySelectSession(int index)
        {
            Lobby.SelectSession(index);
            _audio?.PlayUi("ui.tab", 0.7f);
        }

        /// <summary>Joins the selected session as a guest over the ALIS network module.</summary>
        public void LobbyJoinSelected()
        {
            IReadOnlyList<LobbySessionInfo> sessions = Lobby.Sessions;
            if (sessions.Count == 0)
            {
                FrontEndStatus = Loc.T("mp.no_games");
                _audio?.PlayUi("ui.cancel", 0.75f);
                return;
            }

            if (OperatingSystem.IsBrowser())
            {
                FrontEndStatus = Loc.T("mp.network_unavailable");
                return;
            }

            LobbySessionInfo selected = sessions[Math.Clamp(Lobby.SelectedSession, 0, sessions.Count - 1)];
            if (!NetworkAddress.TryParse(MultiplayerJoinAddressInput.Text, Profile.NetworkPort, out Uri address))
            {
                FrontEndStatus = Loc.T("mp.invalid_address");
                _audio?.PlayUi("ui.cancel", 0.75f);
                return;
            }

            EnsureNetworkSession();
            if (!_network.Join(address, Profile.ProfileName, selected.Id, -1))
            {
                return;
            }

            MultiplayerChatInput.Clear();
            FrontEndStatus = Loc.T("mp.connecting");
            _audio?.PlayUi("ui.tab");
        }

        /// <summary>Creates a hosted network room from the create form.</summary>
        public void LobbyCreateFromInput()
        {
            string name = MultiplayerNameInput.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                name = "Aegean Host";
            }

            if (OperatingSystem.IsBrowser())
            {
                FrontEndStatus = Loc.T("mp.network_unavailable");
                _audio?.PlayUi("ui.cancel", 0.75f);
                return;
            }

            if (!NetworkAddress.TryParse(MultiplayerHostAddressInput.Text, Profile.NetworkPort, out Uri listenAddress))
            {
                FrontEndStatus = Loc.T("mp.invalid_address");
                _audio?.PlayUi("ui.cancel", 0.75f);
                return;
            }

            CloseNetworkSession();
            EnsureNetworkSession();
            int mapIndex = Lobby.ClampedMapIndex(FrontEndCatalog.Maps.Length);
            int mapCapacity = FrontEndCatalog.Maps[mapIndex].Players;
            if (!_network.Host(listenAddress, name, mapIndex, 0, mapCapacity, out string errorKey))
            {
                FrontEndStatus = Loc.T(string.IsNullOrEmpty(errorKey) ? "mp.host_failed" : errorKey);
                CloseNetworkSession();
                _audio?.PlayUi("ui.cancel", 0.75f);
                return;
            }

            MultiplayerNameInput.SetText(Lobby.GameName);
            MultiplayerChatInput.Clear();
            FrontEndStatus = Loc.T("mp.created", Lobby.GameName);
            _audio?.PlayUi("ui.confirm");
        }

        /// <summary>Cycles the selected map on the create form.</summary>
        /// <param name="direction">+1 or -1.</param>
        public void LobbyCycleMap(int direction)
        {
            Lobby.CycleMap(direction, FrontEndCatalog.Maps.Length);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Adds an AI slot to the hosted room.</summary>
        public void LobbyAddAi()
        {
            if (_network != null && !_network.IsHost)
            {
                _audio?.PlayUi("ui.cancel", 0.75f);
                return;
            }

            int capacity = FrontEndCatalog.Maps[Lobby.ClampedMapIndex(FrontEndCatalog.Maps.Length)].Players;
            if (Lobby.AddAi(capacity))
            {
                if (_network != null && _network.IsHost)
                {
                    _network.BroadcastRoomState();
                }

                _audio?.PlayUi("ui.toggle");
            }
        }

        /// <summary>Removes the last AI slot from the hosted room.</summary>
        public void LobbyRemoveAi()
        {
            if (_network != null && !_network.IsHost)
            {
                _audio?.PlayUi("ui.cancel", 0.75f);
                return;
            }

            if (Lobby.RemoveAi())
            {
                if (_network != null && _network.IsHost)
                {
                    _network.BroadcastRoomState();
                }

                _audio?.PlayUi("ui.toggle");
            }
        }

        /// <summary>Cycles a participant's faction inside the room.</summary>
        /// <param name="index">Participant index.</param>
        /// <param name="direction">+1 or -1.</param>
        public void LobbyCycleFaction(int index, int direction)
        {
            if (_network != null && !_network.IsHost)
            {
                if (index == Lobby.LocalPlayerIndex)
                {
                    _network.SendLobbyAction("faction", direction, false);
                    _audio?.PlayUi("ui.toggle");
                }
                else
                {
                    _audio?.PlayUi("ui.cancel", 0.75f);
                }

                return;
            }

            Lobby.CycleFaction(index, direction);
            _network?.BroadcastRoomState();
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Cycles a participant's army colour inside the room.</summary>
        /// <param name="index">Participant index.</param>
        /// <param name="direction">+1 or -1.</param>
        public void LobbyCycleColour(int index, int direction)
        {
            if (_network != null && !_network.IsHost)
            {
                if (index == Lobby.LocalPlayerIndex)
                {
                    _network.SendLobbyAction("colour", direction, false);
                    _audio?.PlayUi("ui.toggle");
                }
                else
                {
                    _audio?.PlayUi("ui.cancel", 0.75f);
                }

                return;
            }

            Lobby.CycleColour(index, direction);
            _network?.BroadcastRoomState();
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Cycles a participant's team inside the room.</summary>
        /// <param name="index">Participant index.</param>
        /// <param name="direction">+1 or -1.</param>
        public void LobbyCycleTeam(int index, int direction)
        {
            if (_network != null && !_network.IsHost)
            {
                if (index == Lobby.LocalPlayerIndex)
                {
                    _network.SendLobbyAction("team", direction, false);
                    _audio?.PlayUi("ui.toggle");
                }
                else
                {
                    _audio?.PlayUi("ui.cancel", 0.75f);
                }

                return;
            }

            Lobby.CycleTeam(index, direction);
            _network?.BroadcastRoomState();
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Toggles the local participant's ready state in the room.</summary>
        public void LobbyToggleReady()
        {
            int localIndex = Lobby.LocalPlayerIndex;
            if (localIndex < 0)
            {
                _audio?.PlayUi("ui.cancel", 0.75f);
                return;
            }

            if (_network != null && !_network.IsHost)
            {
                bool nextReady = !Lobby.Players[localIndex].Ready;
                _network.SendLobbyAction("ready", 0, nextReady);
                _audio?.PlayUi("ui.toggle");
                return;
            }

            Lobby.ToggleLocalReady();
            _network?.BroadcastRoomState();
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Sends the typed lobby chat message.</summary>
        public void LobbySendChat()
        {
            if (MultiplayerChatInput.IsEmpty)
            {
                return;
            }

            string text = MultiplayerChatInput.Text.Trim();
            bool sent = _network != null ? _network.SendLobbyChat(text) : Lobby.SendLocalChat(text);
            if (sent)
            {
                MultiplayerChatInput.Clear();
                _audio?.PlayUi("ui.click", 0.65f);
            }
        }

        /// <summary>Starts the networked battle configured by the host room.</summary>
        public void LobbyStartGame()
        {
            if (Lobby == null || !Lobby.CanStart)
            {
                FrontEndStatus = Loc.T("mp.not_ready");
                _audio?.PlayUi("ui.cancel", 0.75f);
                return;
            }

            if (_network != null && _network.IsHost)
            {
                string difficulty = string.IsNullOrEmpty(Profile.Difficulty) ? "normal" : Profile.Difficulty;
                NetworkMatchConfig config = _network.BeginHostMatch(difficulty);
                if (config == null)
                {
                    FrontEndStatus = Loc.T("mp.host_failed");
                    return;
                }

                StartNetworkMatch(config);
                return;
            }

            int mapIndex = Lobby.ClampedMapIndex(FrontEndCatalog.Maps.Length);
            CustomMapInfo map = FrontEndCatalog.Maps[mapIndex];
            int localIndex = Lobby.LocalPlayerIndex;
            int factionIndex = localIndex >= 0 ? Lobby.Players[localIndex].FactionIndex : 0;
            Lobby.CountStartSlots(out int aiCount, out int guests);
            _skirmishTemplate = map.MissionId;
            _skirmishFaction = FrontEndCatalog.FactionIdForCampaign(factionIndex);
            _skirmishDifficulty = string.IsNullOrEmpty(Profile.Difficulty) ? "normal" : Profile.Difficulty;
            _skirmishOpponents = Math.Clamp(aiCount, 0, SkirmishBuilder.MaxPlayers - 1);
            _skirmishOpenSlots = Math.Clamp(guests, 0, SkirmishBuilder.MaxPlayers - 1 - _skirmishOpponents);
            string[] lobbyOpponentFactions = new string[_skirmishOpponents];
            int[] lobbyOpponentTeams = new int[_skirmishOpponents];
            int lobbyAiIndex = 0;
            int lobbyHumanTeam = localIndex >= 0 ? Lobby.Players[localIndex].Team : 1;
            for (int i = 0; i < Lobby.Players.Count && lobbyAiIndex < _skirmishOpponents; i++)
            {
                if (!Lobby.Players[i].IsAi)
                {
                    continue;
                }

                lobbyOpponentFactions[lobbyAiIndex] = FrontEndCatalog.FactionIdForCampaign(Lobby.Players[i].FactionIndex);
                lobbyOpponentTeams[lobbyAiIndex] = Lobby.Players[i].Team;
                lobbyAiIndex++;
            }

            _skirmishOpponentFactions = string.Join(",", lobbyOpponentFactions);
            _missionDef = Missions.SkirmishBuilder.Build(Database, _skirmishTemplate, _skirmishFaction,
                _skirmishDifficulty, _skirmishOpponents, _skirmishOpenSlots, lobbyAiIndex > 0 ? lobbyOpponentFactions : null,
                lobbyHumanTeam, lobbyAiIndex > 0 ? lobbyOpponentTeams : null);
            GameBuild.Trace($"lobby_start template={_skirmishTemplate} faction={_skirmishFaction} difficulty={_skirmishDifficulty} opponents={_skirmishOpponents} guests={_skirmishOpenSlots} players={Lobby.Players.Count} team={lobbyHumanTeam}");
            CurrentMissionId = "skirmish";
            CurrentIsSkirmish = true;
            SkirmishFactionIndex = factionIndex;
            FrontEndStatus = string.Empty;
            _audio?.PlayUi("ui.confirm");
            StartMission();
            Screen = GameScreen.Loading;
            StartCinematicForCurrentMission();
        }

        // ------------------------------------------------------------------
        // Network session lifecycle and match bootstrap
        // ------------------------------------------------------------------

        /// <summary>
        /// Ensures the network session
        /// </summary>
        private void EnsureNetworkSession()
        {
            if (_network != null)
            {
                return;
            }

            _network = new NetworkMultiplayerSession(Lobby);
            _network.StatusChanged += OnNetworkStatus;
            _network.MatchChatReceived += OnNetworkMatchChat;
            _networkLostHandled = false;
        }

        /// <summary>
        /// Closes the network session
        /// </summary>
        private void CloseNetworkSession()
        {
            NetworkMultiplayerSession session = _network;
            _network = null;
            _networkMatchConfig = null;
            _networkLocalOwnerId = -1;
            _networkAttachPending = false;
            _networkLostHandled = false;
            if (session != null)
            {
                session.StatusChanged -= OnNetworkStatus;
                session.MatchChatReceived -= OnNetworkMatchChat;
                session.Dispose();
            }
        }

        /// <summary>
        /// Ons the network status using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="arg">The arg</param>
        private void OnNetworkStatus(string key, string arg)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            FrontEndStatus = string.IsNullOrEmpty(arg) ? Loc.T(key) : Loc.T(key, arg);
            if (key == "mp.joined")
            {
                MultiplayerChatInput.Clear();
                _audio?.PlayUi("ui.confirm");
            }
        }

        /// <summary>
        /// Ons the network match chat using the specified message
        /// </summary>
        /// <param name="message">The message</param>
        private void OnNetworkMatchChat(NetworkChatMessage message)
        {
            if (World == null || message == null)
            {
                return;
            }

            int localOwner = World.LocalPlayerId;
            if (message.AlliesOnly && message.SenderOwnerId != localOwner && !World.AreAllied(localOwner, message.SenderOwnerId))
            {
                return;
            }

            string prefix = (message.AlliesOnly ? "[" + Loc.T("chat.allies") + "] " : string.Empty) +
                            (string.IsNullOrWhiteSpace(message.SenderName) ? Loc.T("mp.guest") : message.SenderName) + ": " + message.Text;
            _chatLog.Add(prefix);
            if (_chatLog.Count > 30)
            {
                _chatLog.RemoveAt(0);
            }

            _audio?.PlayUi("ui.click", 0.65f);
        }

        /// <summary>Pumps queued network events, applies host starts and reports connection loss.</summary>
        public void UpdateMultiplayerNetwork()
        {
            if (_network == null)
            {
                return;
            }

            _network.Pump();
            if (_network.TryTakePendingMatch(out NetworkMatchConfig config))
            {
                StartNetworkMatch(config);
            }

            if (_network.ConnectionLost && !_networkLostHandled)
            {
                _networkLostHandled = true;
                FrontEndStatus = Loc.T("mp.disconnected");
                if (Screen == GameScreen.Multiplayer)
                {
                    CloseNetworkSession();
                    Lobby.BackToBrowser();
                }
                else if (Screen == GameScreen.InGame || Screen == GameScreen.Loading)
                {
                    _chatLog.Add("System: " + Loc.T("mp.host_left"));
                    Paused = true;
                    _audio?.PlayUi("alert.danger", 0.85f);
                }
            }
        }

        /// <summary>Creates the deterministic multi-human mission for a host or guest match start.</summary>
        private void StartNetworkMatch(NetworkMatchConfig config)
        {
            if (config == null || _network == null)
            {
                return;
            }

            NetworkMatchPlayer local = config.FindByPlayerId(_network.LocalPlayerId);
            if (local == null)
            {
                FrontEndStatus = Loc.T("mp.join_failed");
                return;
            }

            int mapIndex = Math.Clamp(config.MapIndex, 0, FrontEndCatalog.Maps.Length - 1);
            CustomMapInfo map = FrontEndCatalog.Maps[mapIndex];
            List<SkirmishSeat> seats = new List<SkirmishSeat>();
            string opponentFactions = string.Empty;
            for (int i = 0; i < config.Players.Count; i++)
            {
                NetworkMatchPlayer player = config.Players[i];
                seats.Add(new SkirmishSeat
                {
                    OwnerId = player.OwnerId,
                    Name = player.Name,
                    FactionId = string.IsNullOrEmpty(player.FactionId) ? FrontEndCatalog.FactionIdForCampaign(player.FactionIndex) : player.FactionId,
                    Team = player.Team,
                    IsHuman = player.IsHuman,
                    IsAi = player.IsAi
                });
                if (player.IsAi)
                {
                    string faction = string.IsNullOrEmpty(player.FactionId) ? FrontEndCatalog.FactionIdForCampaign(player.FactionIndex) : player.FactionId;
                    opponentFactions += (opponentFactions.Length == 0 ? string.Empty : ",") + faction;
                }
            }

            _missionDef = SkirmishBuilder.BuildMultiplayer(Database, map.MissionId, config.Difficulty, seats);
            _skirmishTemplate = map.MissionId;
            _skirmishFaction = local.FactionId;
            _skirmishDifficulty = config.Difficulty;
            _skirmishOpponents = 0;
            _skirmishOpenSlots = 0;
            for (int i = 0; i < config.Players.Count; i++)
            {
                if (config.Players[i].IsAi)
                {
                    _skirmishOpponents++;
                }
            }

            _skirmishOpponentFactions = opponentFactions;
            _networkMatchConfig = config;
            _networkLocalOwnerId = local.OwnerId;
            _networkAttachPending = true;
            CurrentMissionId = "skirmish";
            CurrentIsSkirmish = true;
            SkirmishFactionIndex = local.FactionIndex;
            FrontEndStatus = string.Empty;
            _audio?.PlayUi("ui.confirm");
            StartMission();
            Screen = GameScreen.Loading;
            StartCinematicForCurrentMission();
        }

        /// <summary>Loads a mission and enters the narrative loading screen.</summary>
        /// <param name="missionId">Mission catalog id.</param>
        public void BeginMissionWithLoading(string missionId)
        {
            Missions.MissionInfo info = Missions.MissionCatalog.Find(missionId) ?? Missions.MissionCatalog.Find(Missions.MissionCatalog.DefaultId);
            CurrentMissionId = info.Id;
            CurrentIsSkirmish = false;
            SelectedMissionId = info.Id;
            Profile.SelectedMission = info.Id;
            Persistence.ProfileStore.Save(Profile);
            _missionDef = GameDatabase.LoadMission(info.Id);
            GameBuild.Trace($"mission_load mission={info.Id}");
            StartMission();
            Screen = GameScreen.Loading;
            StartCinematicForCurrentMission();
        }

        /// <summary>Selects an option in the active campaign dialogue, starting the battle after the last one.</summary>
        /// <param name="optionIndex">Zero-based option index.</param>
        public void SelectDialogueOption(int optionIndex)
        {
            if (Dialogue == null || !Dialogue.IsActive)
            {
                return;
            }

            if (!Dialogue.SelectOption(optionIndex))
            {
                _audio?.PlayUi("ui.error", 0.7f);
                return;
            }

            if (!Dialogue.IsActive)
            {
                FinishLoading();
            }
            else
            {
                _audio?.PlayUi("ui.tab", 0.75f);
            }
        }

        /// <summary>Leaves the loading screen and starts playing the loaded mission.</summary>
        public void FinishLoading()
        {
            if (Screen == GameScreen.Loading)
            {
                Dialogue?.Cancel();
                Cinematic?.Cancel();
                _audio?.StopNarration();
                FocusCameraOnHome();
                Screen = GameScreen.InGame;
                LoadingTimer = 0f;
                Paused = false;
                _audio?.PlayUi("ui.confirm");
            }
        }

        /// <summary>Returns to the main menu, asking first when an unfinished battle would be lost.</summary>
        public void ReturnToMainMenu()
        {
            if (HasUnfinishedBattle)
            {
                AskConfirmation("confirm.abandon_title", "confirm.abandon_message", "confirm.abandon_accept", GoToMainMenu);
                return;
            }

            GoToMainMenu();
        }

        /// <summary>Advances the contextual building command page.</summary>
        /// <param name="delta">Page delta.</param>
        public void CycleBuildingCommandPage(int delta)
        {
            int next = Math.Max(0, BuildingCommandPage + delta);
            if (next != BuildingCommandPage)
            {
                BuildingCommandPage = next;
                _audio?.PlayUi("ui.tab", 0.75f);
            }
        }

        /// <summary>Pauses or resumes the simulation.</summary>
        public void TogglePause()
        {
            if (World.Ended) return;
            Paused = !Paused;
            _audio?.PlayUi(Paused ? "ui.open" : "ui.close", 0.8f);
        }

        /// <summary>Cycles simulation speed between 1x, 2x and 4x.</summary>
        public void CycleSpeed()
        {
            Speed = Speed == 1 ? 2 : Speed == 2 ? 4 : 1;
            _audio?.PlayUi("ui.click", 0.8f);
        }

        /// <summary>Selects a simulation speed preset (1x, 2x or 4x).</summary>
        /// <param name="speed">Requested speed multiplier.</param>
        public void SetSpeed(int speed)
        {
            if (speed == 1 || speed == 2 || speed == 4)
            {
                bool changed = Speed != speed;
                Speed = speed;
                if (changed)
                {
                    _audio?.PlayUi("ui.click", 0.8f);
                }
            }
        }

        /// <summary>Enables or disables automatic salvage of idle workers.</summary>
        public void ToggleAutoSalvage()
        {
            if (World.LocalPlayerId < 0) return;
            PlayerState player = World.Player(World.LocalPlayerId);
            player.AutoSalvage = !player.AutoSalvage;
            _hud.AddLocalizedNotification(player.AutoSalvage ? "notify.auto_salvage_on" : "notify.auto_salvage_off", AlertKind.Info);
            _audio?.PlayUi("ui.toggle", 0.8f);
        }

        /// <summary>Enables or disables automatic repair of damaged buildings by idle workers.</summary>
        public void ToggleAutoRepair()
        {
            if (World.LocalPlayerId < 0) return;
            PlayerState player = World.Player(World.LocalPlayerId);
            player.AutoRepair = !player.AutoRepair;
            _hud.AddLocalizedNotification(player.AutoRepair ? "notify.auto_repair_on" : "notify.auto_repair_off", AlertKind.Info);
            _audio?.PlayUi("ui.toggle", 0.8f);
        }

        /// <summary>Selects and focuses the next idle worker of the human player.</summary>
        public void SelectNextIdleWorker()
        {
            if (World == null || World.LocalPlayerId < 0 || World.Ended)
            {
                return;
            }

            List<Unit> idle = new List<Unit>();
            foreach (Unit unit in World.Units)
            {
                if (!unit.IsDead && unit.GarrisonBuildingId < 0 && unit.OwnerId == World.LocalPlayerId && unit.Def.IsWorker &&
                    unit.Order == UnitOrder.None && unit.State == UnitState.Idle)
                {
                    idle.Add(unit);
                }
            }

            if (idle.Count == 0)
            {
                _hud.AddLocalizedNotification("notify.no_idle_workers", AlertKind.Info);
                _audio?.PlayUi("ui.error", 0.65f);
                return;
            }

            if (_idleWorkerCursor < 0 || _idleWorkerCursor >= idle.Count)
            {
                _idleWorkerCursor = 0;
            }

            Unit chosen = idle[_idleWorkerCursor];
            _idleWorkerCursor = (_idleWorkerCursor + 1) % idle.Count;
            Selection.SetUnits(new[] { chosen.Id }, false);
            Camera.MoveTo(chosen.Pos.X, chosen.Pos.Y);
            PlaySelectSound(chosen);
        }

        /// <summary>Cycles the game language through English, Spanish and French.</summary>
        public void ToggleLanguage()
        {
            Loc.Toggle();
            Profile.Language = Loc.CurrentCode;
            Persistence.ProfileStore.Save(Profile);
            _hud.AddLocalizedNotification("notify.language_switched", AlertKind.Info);
            _audio?.PlayUi("ui.toggle");
        }

        /// <summary>Shows or hides the mission/faction selection menu.</summary>
        public void ToggleMissionMenu()
        {
            if (World != null && World.Ended)
            {
                return;
            }

            MissionMenuVisible = false;
            _audio?.PlayUi("ui.open", 0.8f);
            if (Screen == GameScreen.InGame)
            {
                OpenCampaignSelectFromGame();
            }
            else if (Screen == GameScreen.CampaignSelect || Screen == GameScreen.FactionSelect)
            {
                GoBackFromFrontEnd();
            }
            else
            {
                OpenCampaignSelect();
            }
        }

        /// <summary>Closes the mission/faction selection menu.</summary>
        public void CloseMissionMenu()
        {
            MissionMenuVisible = false;
            _audio?.PlayUi("ui.close", 0.75f);
        }

        /// <summary>Loads a mission by catalog id and restarts the scenario.</summary>
        /// <param name="missionId">Mission catalog id.</param>
        public void StartMissionById(string missionId)
        {
            GameBuild.Trace($"mission_start_requested mission={missionId}");
            _audio?.PlayUi("ui.confirm");
            BeginMissionWithLoading(missionId);
        }

        /// <summary>Pauses the battle when the window loses focus if the player enabled that option.</summary>
        public void NotifyFocusLost()
        {
            if (Profile == null || !Profile.PauseOnFocusLost || Screen != GameScreen.InGame || World == null || World.Ended || Paused || PauseMenuVisible)
            {
                return;
            }

            OpenPauseMenu();
        }

        /// <summary>Opens the pause menu and pauses the simulation.</summary>
        public void OpenPauseMenu()
        {
            if (World == null || World.Ended || Screen != GameScreen.InGame)
            {
                return;
            }

            PauseMenuVisible = true;
            Paused = true;
            CloseUnitDesigner();
            PlacingDefId = null;
            AttackMoveArmed = false;
            PatrolArmed = false;
            CancelFormationDrag();
            _audio?.PlayUi("ui.open", 0.85f);
        }

        /// <summary>Closes the pause menu and resumes the simulation.</summary>
        public void ResumeFromPauseMenu()
        {
            PauseMenuVisible = false;
            Paused = false;
            _audio?.PlayUi("ui.close", 0.8f);
        }

        /// <summary>Applies persisted option values that the running systems can consume.</summary>
        private void PlayProfilePreferences()
        {
            if (Profile != null)
            {
                Profile.Language = Loc.CurrentCode;
            }

            if (_audio != null)
            {
                _audio.ApplyProfile(Profile);
            }
        }

        /// <summary>Shows or hides the help panel.</summary>
        public void ToggleHelp()
        {
            HelpVisible = !HelpVisible;
            _audio?.PlayUi(HelpVisible ? "ui.open" : "ui.close", 0.75f);
        }

        /// <summary>Shows or hides the debug overlay.</summary>
        public void ToggleDebug()
        {
            DebugVisible = !DebugVisible;
#if DEBUG
            _debugTraceTimer = 0f;
#endif
            GameBuild.Trace($"overlay_visible={DebugVisible} mode={GameBuild.ModeLabel} unlockAll={GameBuild.UnlockAllContent}");
            _audio?.PlayUi("ui.tab", 0.65f);
        }

        /// <summary>Shows or hides the Debug-only validation panel (no-op in Release).</summary>
        public void ToggleDebugPanel()
        {
#if DEBUG
            DebugPanelVisible = !DebugPanelVisible;
            if (DebugPanelVisible && _debugChecks.Count == 0)
            {
                RunDebugValidation();
            }

            if (!DebugPanelVisible)
            {
                _debugStatus = string.Empty;
            }

            GameBuild.Trace($"debug_panel_visible={DebugPanelVisible} checks={_debugChecks.Count}");
#endif
        }

        /// <summary>Closes the Debug validation panel (no-op in Release).</summary>
        public void CloseDebugPanel()
        {
#if DEBUG
            if (!DebugPanelVisible)
            {
                return;
            }

            DebugPanelVisible = false;
            _debugStatus = string.Empty;
            GameBuild.Trace("debug_panel_closed");
#endif
        }

        /// <summary>Runs every Debug validation check and stores the results in <see cref="DebugChecks" />.</summary>
        public void RunDebugValidation()
        {
#if DEBUG
            _debugChecks.Clear();
            _debugChecks.AddRange(DebugValidation.Run(Database));
            int passed = 0;
            StringBuilder failed = new StringBuilder();
            for (int i = 0; i < _debugChecks.Count; i++)
            {
                if (_debugChecks[i].Passed)
                {
                    passed++;
                }
                else
                {
                    if (failed.Length > 0)
                    {
                        failed.Append(',');
                    }

                    failed.Append(_debugChecks[i].Id);
                }
            }

            _debugStatus = Loc.T("debug.status.checks", passed, _debugChecks.Count);
            GameBuild.Trace($"debug_checks passed={passed}/{_debugChecks.Count} failed=[{failed}] mode={GameBuild.ModeLabel}");
#else
            _debugChecks.Clear();
            _debugStatus = string.Empty;
#endif
        }

        /// <summary>
        ///     Debug/testing action: unlocks every technology, equipment piece and campaign reward for
        ///     human players, stocks their resources and reveals the whole map.
        /// </summary>
        public void DebugApplyFullContent()
        {
#if DEBUG
            if (World == null)
            {
                _debugStatus = Loc.T("debug.status.missing_world");
                return;
            }

            int added = 0;
            for (int i = 0; i < World.Players.Count; i++)
            {
                PlayerState player = World.Players[i];
                if (player == null || !player.IsHuman)
                {
                    continue;
                }

                added += World.UnlockAllContentForTesting(player);
                player.Gold = MathF.Max(player.Gold, 99999f);
                player.Wood = MathF.Max(player.Wood, 99999f);
                player.Food = MathF.Max(player.Food, 99999f);
            }

            World.RevealMapForTesting();
            _debugStatus = Loc.T("debug.status.unlocked", added);
            GameBuild.Trace($"debug_unlock_all added={added} players={World.Players.Count} hash={SimHash.ComputeHex(World)}");
#endif
        }

        /// <summary>Debug/testing action: reveals the whole map to every human player.</summary>
        public void DebugRevealMap()
        {
#if DEBUG
            if (World == null)
            {
                _debugStatus = Loc.T("debug.status.missing_world");
                return;
            }

            World.RevealMapForTesting();
            _debugStatus = Loc.T("debug.status.reveal");
            GameBuild.Trace($"debug_reveal_map players={World.Players.Count}");
#endif
        }

        /// <summary>
        ///     Debug/testing action: completes every campaign mission with three stars so all special
        ///     maps, special units, unique units and reward UI states can be validated.
        /// </summary>
        public void DebugCompleteCampaignProgress()
        {
#if DEBUG
            if (Profile == null)
            {
                return;
            }

            Profile.CompletedMissions ??= new List<string>();
            Profile.MissionBestStars ??= new Dictionary<string, int>();
            for (int i = 0; i < MissionCatalog.Missions.Count; i++)
            {
                MissionInfo mission = MissionCatalog.Missions[i];
                if (!Profile.CompletedMissions.Contains(mission.Id))
                {
                    Profile.CompletedMissions.Add(mission.Id);
                }

                Profile.MissionBestStars[mission.Id] = MissionStars.Max;
            }

            Persistence.ProfileStore.Save(Profile);
            _debugStatus = Loc.T("debug.status.campaign");
            GameBuild.Trace($"debug_campaign_complete missions={MissionCatalog.Missions.Count} stars={MissionStars.Max}");
#endif
        }

        /// <summary>Debug/testing action: starts the testing grounds for a faction campaign index.</summary>
        /// <param name="factionIndex">0 Lacedaemonians, 1 Persians, 2 Egyptians.</param>
        public void DebugStartTestingGrounds(int factionIndex)
        {
#if DEBUG
            if (Database == null)
            {
                _debugStatus = Loc.T("debug.status.missing_world");
                return;
            }

            int campaign = ((factionIndex % FrontEndCatalog.Campaigns.Length) + FrontEndCatalog.Campaigns.Length) %
                           FrontEndCatalog.Campaigns.Length;
            string factionId = FrontEndCatalog.FactionIdForCampaign(campaign);
            _skirmishTemplate = MissionCatalog.TestingGroundsId;
            _skirmishFaction = factionId;
            _skirmishDifficulty = string.IsNullOrEmpty(Profile?.Difficulty) ? "normal" : Profile.Difficulty;
            _skirmishOpponents = 0;
            _skirmishOpenSlots = 0;
            _skirmishOpponentFactions = string.Empty;
            _missionDef = SkirmishBuilder.Build(Database, _skirmishTemplate, _skirmishFaction, _skirmishDifficulty, 0, 0);
            CurrentMissionId = "skirmish";
            CurrentIsSkirmish = true;
            SkirmishFactionIndex = campaign;
            _audio?.PlayUi("ui.confirm");
            StartMission();
            _debugStatus = Loc.T("debug.status.testing", Loc.T("faction.short." + factionId));
            GameBuild.Trace($"debug_testing_grounds faction={factionId} units={World.Units.Count} buildings={World.Buildings.Count}");
#endif
        }

        /// <summary>Debug/testing action: finishes the active battle immediately as victory or defeat.</summary>
        /// <param name="victory">True for victory, false for defeat.</param>
        public void DebugFinishBattle(bool victory)
        {
#if DEBUG
            if (World == null || World.Ended)
            {
                _debugStatus = Loc.T("debug.status.missing_world");
                return;
            }

            World.ForceFinishForTesting(victory);
            DrainSimEvents();
            _debugStatus = Loc.T(victory ? "debug.status.win" : "debug.status.lose");
            GameBuild.Trace($"debug_finish_battle victory={victory} ended={World.Ended} worldVictory={World.Victory}");
#endif
        }

        /// <summary>Debug/testing action: changes the active quick-validation faction and starts its testing grounds.</summary>
        public void DebugStartTestingGrounds()
        {
            DebugStartTestingGrounds(SkirmishFactionIndex);
        }

        /// <summary>Restarts the mission from scratch, asking first when a battle is still in progress.</summary>
        public void RestartMission()
        {
            if (HasUnfinishedBattle)
            {
                AskConfirmation("confirm.restart_title", "confirm.restart_message", "confirm.restart_accept", RestartMissionNow);
                return;
            }

            RestartMissionNow();
        }

        /// <summary>
        /// Restarts the mission now
        /// </summary>
        private void RestartMissionNow()
        {
            StartMission();
            Screen = GameScreen.InGame;
            _audio?.PlayUi("ui.confirm");
        }

        /// <summary>Asks for confirmation before closing the game window.</summary>
        public void ExitGame()
        {
            AskConfirmation("confirm.exit_title",
                HasUnfinishedBattle ? "confirm.exit_battle_message" : "confirm.exit_message",
                "confirm.exit_accept", ExitGameNow);
        }

        /// <summary>
        /// Exits the game now
        /// </summary>
        private void ExitGameNow()
        {
            if (_audio != null)
            {
                _audio.PlayUi("ui.cancel", 0.8f);
                _audio.Dispose();
                _audio = null;
            }

            Context.Exit();
        }

        /// <summary>True when the player owns at least one ranged weapon type available for archers.</summary>
        public bool HasAvailableRangedWeapon(PlayerState player)
        {
            foreach (EquipmentDef def in Database.Equipment)
            {
                if (def.Kind == "weapon" && def.Ranged && player.AvailableEquipment.Contains(def.Id))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
