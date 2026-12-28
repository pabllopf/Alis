//  --------------------------------------------------------------------------
//  File:HudController.cs
//  Alis Sample RTS - HUD, minimap, selection panel, command card and overlays
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Presentation
{
    /// <summary>
    ///     Builds the immediate-mode HUD into the engine's <see cref="UiBatch" /> every frame and
    ///     handles hit testing. Layout uses logical viewport pixels with the origin at the top-left.
    /// </summary>
    public sealed partial class HudController
    {
        // ---- Layout constants -------------------------------------------------
        /// <summary>
        /// The top bar height
        /// </summary>
        private const float TopBarHeight = 32f;
        /// <summary>
        /// The bottom bar height
        /// </summary>
        private const float BottomBarHeight = 152f;
        /// <summary>
        /// The panel height
        /// </summary>
        private const float PanelHeight = 140f;
        /// <summary>
        /// The minimap panel
        /// </summary>
        private const float MinimapPanelX = 8f;
        /// <summary>
        /// The minimap panel width
        /// </summary>
        private const float MinimapPanelWidth = 132f;
        /// <summary>
        /// The selection panel
        /// </summary>
        private const float SelectionPanelX = 148f;
        /// <summary>
        /// The command card width
        /// </summary>
        private const float CommandCardWidth = 282f;
        /// <summary>
        /// The minimap
        /// </summary>
        private const float MinimapX = 40f;
        /// <summary>
        /// The minimap offset
        /// </summary>
        private const float MinimapYOffset = 29f;
        /// <summary>
        /// The minimap width
        /// </summary>
        private const float MinimapWidth = 112f;
        /// <summary>
        /// The minimap height
        /// </summary>
        private const float MinimapHeight = 94f;

        // ---- Palette ------------------------------------------------------------
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color PanelFill = new Color(15, 18, 23, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color PanelSolid = new Color(18, 22, 27, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color PanelBorder = new Color(130, 112, 76, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color BarBackground = new Color(8, 10, 12, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color Gold = new Color(236, 198, 92, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color TextMain = new Color(238, 232, 216, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color TextDim = new Color(170, 164, 150, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color TextMuted = new Color(118, 116, 108, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color Good = new Color(118, 202, 110, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color Bad = new Color(228, 98, 86, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color Warn = new Color(238, 178, 84, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color Info = new Color(146, 190, 238, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color OwnColor = new Color(226, 96, 78, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color EnemyColor = new Color(98, 148, 224, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color SelectionGlow = new Color(255, 224, 128, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ButtonFill = new Color(36, 42, 50, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ButtonHover = new Color(54, 60, 70, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ButtonActive = new Color(84, 66, 34, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ButtonBorder = new Color(84, 82, 74, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color ButtonHoverBorder = new Color(200, 178, 120, 255);
        /// <summary>
        /// The color
        /// </summary>
        private static readonly Color DimOverlay = new Color(4, 6, 9, 210);
        /// <summary>
        /// The scrim used behind modal popups and confirmation dialogs.
        /// </summary>
        private static readonly Color ModalScrim = new Color(3, 5, 8, 230);

        /// <summary>
        /// The game
        /// </summary>
        private readonly RtsGame _game;
        /// <summary>
        /// The region
        /// </summary>
        private readonly List<Region> _regions = new List<Region>();
        /// <summary>
        /// The notification
        /// </summary>
        private readonly List<Notification> _notifications = new List<Notification>();
        /// <summary>
        /// The minimap ping
        /// </summary>
        private readonly List<MinimapPing> _pings = new List<MinimapPing>();
        /// <summary>
        /// The order marker
        /// </summary>
        private readonly List<OrderMarker> _markers = new List<OrderMarker>();
        /// <summary>
        /// The event log entry
        /// </summary>
        private readonly List<EventLogEntry> _eventLog = new List<EventLogEntry>();
        /// <summary>
        /// The minimap terrain run
        /// </summary>
        private readonly List<MinimapTerrainRun> _minimapTerrainRuns = new List<MinimapTerrainRun>();
        /// <summary>
        /// The minimap fog run
        /// </summary>
        private readonly List<MinimapFogRun> _minimapFogRuns = new List<MinimapFogRun>();
        /// <summary>
        /// The minimap terrain map
        /// </summary>
        private MapGrid _minimapTerrainMap;
        /// <summary>
        /// The minimap fog map
        /// </summary>
        private MapGrid _minimapFogMap;
        /// <summary>
        /// The min value
        /// </summary>
        private int _minimapFogPlayer = int.MinValue;
        /// <summary>
        /// The na
        /// </summary>
        private float _minimapFogTime = float.NaN;
        /// <summary>
        /// The minimap fog refresh interval
        /// </summary>
        private const float MinimapFogRefreshInterval = 0.2f;

        /// <summary>
        /// The pointer
        /// </summary>
        private float _pointerX;
        /// <summary>
        /// The pointer
        /// </summary>
        private float _pointerY;
        /// <summary>
        /// The has pointer
        /// </summary>
        private bool _hasPointer;
        /// <summary>Icon selected by the world entity under the pointer for the current selection.</summary>
        private string _worldCursorIcon = string.Empty;
        /// <summary>Current contextual cursor icon name (empty for the default pointer).</summary>
        public string CurrentCursorIcon { get; private set; } = string.Empty;
        /// <summary>
        /// The sample timer
        /// </summary>
        private float _sampleTimer;
        /// <summary>
        /// The prev total gold
        /// </summary>
        private float _prevTotalGold;
        /// <summary>
        /// The prev total wood
        /// </summary>
        private float _prevTotalWood;
        /// <summary>
        /// The prev total food
        /// </summary>
        private float _prevTotalFood;
        /// <summary>
        /// The rate gold
        /// </summary>
        private float _rateGold;
        /// <summary>
        /// The rate wood
        /// </summary>
        private float _rateWood;
        /// <summary>
        /// The rate food
        /// </summary>
        private float _rateFood;

        /// <summary>Creates the HUD controller bound to the running game.</summary>
        /// <param name="game">The game director.</param>
        public HudController(RtsGame game)
        {
            _game = game;
        }

        /// <summary>Adds an alert to the HUD notification stack.</summary>
        /// <param name="text">Message text.</param>
        /// <param name="kind">Severity used for the color accent.</param>
        public void AddNotification(string text, AlertKind kind)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            _notifications.Add(new Notification { Resolve = () => text, Kind = kind, TimeLeft = 7.5f });
            RecordEvent(() => text, kind, false, 0f, 0f);
            TrimNotifications();
        }

        /// <summary>Adds an alert whose text is localized when it is drawn, so it follows language changes.</summary>
        /// <param name="key">Localization key.</param>
        /// <param name="kind">Severity used for the color accent.</param>
        /// <param name="args">Optional format arguments.</param>
        public void AddLocalizedNotification(string key, AlertKind kind, params object[] args)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            _notifications.Add(new Notification { Resolve = () => Loc.T(key, args), Kind = kind, TimeLeft = 7.5f });
            RecordEvent(() => Loc.T(key, args), kind, false, 0f, 0f);
            TrimNotifications();
        }

        /// <summary>Adds an alert from a localized data text (mission briefing and similar).</summary>
        /// <param name="text">Localized text resolved when drawn.</param>
        /// <param name="kind">Severity used for the color accent.</param>
        public void AddLocalizedNotification(LocalizedText text, AlertKind kind)
        {
            if (text == null)
            {
                return;
            }

            _notifications.Add(new Notification { Resolve = () => Loc.T(text), Kind = kind, TimeLeft = 7.5f });
            RecordEvent(() => Loc.T(text), kind, false, 0f, 0f);
            TrimNotifications();
        }

        /// <summary>Adds a HUD notification from a simulation alert, creating a minimap ping and click jump when positioned.</summary>
        /// <param name="alert">Alert event.</param>
        public void AddAlertNotification(AlertEvent alert)
        {
            if (alert == null || string.IsNullOrWhiteSpace(alert.Key))
            {
                return;
            }

            Notification notification = new Notification { Resolve = () => alert.Text, Kind = alert.Kind, TimeLeft = 7.5f };
            if (alert.HasWorldPosition)
            {
                notification.HasJump = true;
                notification.JumpX = alert.WorldPosition.X;
                notification.JumpY = alert.WorldPosition.Y;
                Color pingColor = alert.Kind == AlertKind.Danger || alert.Kind == AlertKind.Warning ? Bad : Good;
                _pings.Add(new MinimapPing { X = alert.WorldPosition.X, Y = alert.WorldPosition.Y, Color = pingColor, TimeLeft = 6f });
                if (_pings.Count > 32)
                {
                    _pings.RemoveAt(0);
                }
            }

            _notifications.Add(notification);
            RecordEvent(notification.Resolve, alert.Kind, notification.HasJump, notification.JumpX, notification.JumpY);
            TrimNotifications();
        }

        /// <summary>Records one entry in the F12 event log.</summary>
        private void RecordEvent(Func<string> resolve, AlertKind kind, bool hasJump, float jumpX, float jumpY)
        {
            _eventLog.Add(new EventLogEntry { Resolve = resolve, Kind = kind, HasJump = hasJump, JumpX = jumpX, JumpY = jumpY });
            if (_eventLog.Count > 40)
            {
                _eventLog.RemoveAt(0);
            }
        }

        /// <summary>Adds a transient world-space order marker (0 move, 1 attack, 2 work).</summary>
        /// <param name="position">Target position in simulation coordinates.</param>
        /// <param name="kind">Marker kind (0 move, 1 attack, 2 work).</param>
        public void AddOrderMarker(Vector2 position, int kind)
        {
            _markers.Add(new OrderMarker { X = position.X, Y = position.Y, Kind = kind, TimeLeft = 0.7f, Duration = 0.7f });
            if (_markers.Count > 24)
            {
                _markers.RemoveAt(0);
            }
        }

        /// <summary>
        /// Trims the notifications
        /// </summary>
        private void TrimNotifications()
        {
            if (_notifications.Count > 8)
            {
                _notifications.RemoveAt(0);
            }
        }

        /// <summary>Clears transient HUD state when a mission restarts.</summary>
        public void Reset()
        {
            _notifications.Clear();
            _regions.Clear();
            _sampleTimer = 0f;
            _prevTotalGold = 0f;
            _prevTotalWood = 0f;
            _prevTotalFood = 0f;
            _rateGold = 0f;
            _rateWood = 0f;
            _rateFood = 0f;
            _pings.Clear();
            _markers.Clear();
            _eventLog.Clear();
            ResetMinimapCaches();
        }

        /// <summary>
        /// Resets the minimap caches
        /// </summary>
        private void ResetMinimapCaches()
        {
            _minimapTerrainRuns.Clear();
            _minimapFogRuns.Clear();
            _minimapTerrainMap = null;
            _minimapFogMap = null;
            _minimapFogPlayer = int.MinValue;
            _minimapFogTime = float.NaN;
        }

        /// <summary>
        ///     Builds run-length terrain spans once per map so large maps do not rescan every tile
        ///     on every HUD frame. Rows remain stable because terrain never changes during a battle.
        /// </summary>
        private void EnsureMinimapTerrainRuns(MapGrid map)
        {
            if (map == null || ReferenceEquals(_minimapTerrainMap, map))
            {
                return;
            }

            _minimapTerrainMap = map;
            _minimapTerrainRuns.Clear();
            for (int row = 0; row < map.Height; row++)
            {
                int start = 0;
                char value = map.TerrainAt(0, row);
                for (int col = 1; col < map.Width; col++)
                {
                    char current = map.TerrainAt(col, row);
                    if (current != value)
                    {
                        _minimapTerrainRuns.Add(new MinimapTerrainRun { Row = row, Start = start, End = col, Terrain = value });
                        start = col;
                        value = current;
                    }
                }

                _minimapTerrainRuns.Add(new MinimapTerrainRun { Row = row, Start = start, End = map.Width, Terrain = value });
            }
        }

        /// <summary>
        ///     Rebuilds visible/explored fog spans at a low cadence, amortizing large-map minimap
        ///     updates while keeping pings, units and the camera rectangle live every frame.
        /// </summary>
        private void EnsureMinimapFogRuns(SimWorld world, int humanId)
        {
            VisibilityGrid fog = world.VisibilityFor(humanId);
            if (fog == null)
            {
                if (!ReferenceEquals(_minimapFogMap, world.Map) || _minimapFogRuns.Count > 0)
                {
                    _minimapFogMap = world.Map;
                    _minimapFogPlayer = humanId;
                    _minimapFogTime = world.Time;
                    _minimapFogRuns.Clear();
                }

                return;
            }

            float now = world.Time;
            if (ReferenceEquals(_minimapFogMap, world.Map) && _minimapFogPlayer == humanId &&
                !float.IsNaN(_minimapFogTime) && MathF.Abs(now - _minimapFogTime) < MinimapFogRefreshInterval)
            {
                return;
            }

            _minimapFogMap = world.Map;
            _minimapFogPlayer = humanId;
            _minimapFogTime = now;
            _minimapFogRuns.Clear();
            for (int row = 0; row < fog.Height; row++)
            {
                int col = 0;
                while (col < fog.Width)
                {
                    VisibilityState state = world.GetVisibilityState(humanId, col, row);
                    if (state == VisibilityState.Visible)
                    {
                        col++;
                        continue;
                    }

                    int start = col;
                    while (col + 1 < fog.Width && world.GetVisibilityState(humanId, col + 1, row) == state)
                    {
                        col++;
                    }

                    _minimapFogRuns.Add(new MinimapFogRun { Row = row, Start = start, End = col + 1, State = state });
                    col++;
                }
            }
        }

        /// <summary>Updates timers and income rate estimates.</summary>
        /// <param name="world">Current simulation world.</param>
        /// <param name="dt">Real frame delta in seconds.</param>
        public void Update(SimWorld world, float dt)
        {
            for (int i = _notifications.Count - 1; i >= 0; i--)
            {
                _notifications[i].TimeLeft -= dt;
                if (_notifications[i].TimeLeft <= 0f)
                {
                    _notifications.RemoveAt(i);
                }
            }

            for (int i = _pings.Count - 1; i >= 0; i--)
            {
                _pings[i].TimeLeft -= dt;
                if (_pings[i].TimeLeft <= 0f)
                {
                    _pings.RemoveAt(i);
                }
            }

            for (int i = _markers.Count - 1; i >= 0; i--)
            {
                _markers[i].TimeLeft -= dt;
                if (_markers[i].TimeLeft <= 0f)
                {
                    _markers.RemoveAt(i);
                }
            }

            if (world == null || world.LocalPlayerId < 0)
            {
                return;
            }

            PlayerState player = world.Player(world.LocalPlayerId);
            if (_sampleTimer <= 0f && _prevTotalGold == 0f && _prevTotalWood == 0f && _prevTotalFood == 0f)
            {
                _prevTotalGold = player.TotalGoldCollected;
                _prevTotalWood = player.TotalWoodCollected;
                _prevTotalFood = player.TotalFoodCollected;
            }

            _sampleTimer += dt;
            if (_sampleTimer >= 0.5f)
            {
                float interval = _sampleTimer;
                _sampleTimer = 0f;
                _rateGold = (player.TotalGoldCollected - _prevTotalGold) / interval;
                _rateWood = (player.TotalWoodCollected - _prevTotalWood) / interval;
                _rateFood = (player.TotalFoodCollected - _prevTotalFood) / interval;
                _prevTotalGold = player.TotalGoldCollected;
                _prevTotalWood = player.TotalWoodCollected;
                _prevTotalFood = player.TotalFoodCollected;
            }
        }

        /// <summary>Handles a pointer click against the regions built during the last frame.</summary>
        /// <param name="x">Pointer X in logical pixels.</param>
        /// <param name="y">Pointer Y in logical pixels.</param>
        /// <returns>True when the click hit a HUD region.</returns>
        public bool HandleClick(float x, float y)
        {
            // Keep callback-visible pointer coordinates aligned with the click being dispatched.
            _pointerX = x;
            _pointerY = y;
            for (int i = _regions.Count - 1; i >= 0; i--)
            {
                Region region = _regions[i];
                if (x >= region.X && x <= region.X + region.W && y >= region.Y && y <= region.Y + region.H)
                {
                    region.OnClick?.Invoke();
                    return true;
                }
            }

            return false;
        }

        /// <summary>True when the pointer is over any HUD region or panel.</summary>
        /// <param name="x">Pointer X in logical pixels.</param>
        /// <param name="y">Pointer Y in logical pixels.</param>
        /// <param name="viewportHeight">Viewport height in logical pixels.</param>
        public bool IsPointerOverHud(float x, float y, int viewportHeight)
        {
            if (_game.DebugPanelVisible)
            {
                return true;
            }

            if (y <= TopBarHeight)
            {
                return true;
            }

            if (y >= viewportHeight - BottomBarHeight)
            {
                return true;
            }

            return IsPointerOverRegion(x, y);
        }

        /// <summary>True when the point falls inside any hit-test region built for the last frame.</summary>
        /// <param name="x">Pointer X in logical pixels.</param>
        /// <param name="y">Pointer Y in logical pixels.</param>
        /// <returns>True when a click at that point would be consumed by the HUD.</returns>
        public bool IsPointerOverRegion(float x, float y)
        {
            for (int i = 0; i < _regions.Count; i++)
            {
                Region region = _regions[i];
                if (x >= region.X && x <= region.X + region.W && y >= region.Y && y <= region.Y + region.H)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Computes the minimap interior rectangle for a viewport.</summary>
        public void GetMinimapLayout(int viewportWidth, int viewportHeight, out float x, out float y, out float width, out float height)
        {
            x = MinimapX;
            y = viewportHeight - BottomBarHeight + MinimapYOffset;
            width = MinimapWidth;
            height = MinimapHeight;
        }

        /// <summary>Converts a screen position inside the minimap interior to simulation coordinates.</summary>
        public bool TryMinimapToSim(float screenX, float screenY, MapGrid map, out float simX, out float simY)
        {
            float bottom = _game.ViewportHeight - BottomBarHeight;
            float x = MinimapX;
            float y = bottom + MinimapYOffset;
            simX = 0f;
            simY = 0f;
            if (map == null || screenX < x || screenX > x + MinimapWidth || screenY < y || screenY > y + MinimapHeight)
            {
                return false;
            }

            float fx = (screenX - x) / MinimapWidth;
            float fy = (screenY - y) / MinimapHeight;
            simX = fx * map.Width;
            simY = fy * map.Height;
            return true;
        }

        // ======================================================================
        // Build
        // ======================================================================

        /// <summary>Builds the whole HUD for the current frame.</summary>
        /// <param name="ui">Overlay batch to append commands to.</param>
        /// <param name="frame">Per-frame state.</param>
        public void Build(UiBatch ui, HudFrame frame)
        {
            _regions.Clear();
            _pointerX = frame.PointerX;
            _pointerY = frame.PointerY;
            _hasPointer = frame.HasPointer;
            _worldCursorIcon = string.Empty;
            CurrentCursorIcon = string.Empty;

#if DEBUG
            if (_game.DebugPanelVisible)
            {
                ui.Rect(0f, 0f, frame.ViewportWidth, frame.ViewportHeight, UiTheme.InkSolid);
                DrawDebugPanel(ui, frame);
                DrawTooltip(ui, frame);
                DrawCursor(ui, frame);
                return;
            }
#endif

            SimWorld world = _game.World;
            if (world == null)
            {
                if (_game.ConfirmDialogVisible)
                {
                    DrawConfirmDialog(ui, frame);
                }

                DrawTooltip(ui, frame);
                DrawCursor(ui, frame);
                return;
            }

            if (_game.Screen != GameScreen.InGame)
            {
                float windowRight = frame.WindowLeft + frame.WindowWidth;
                float windowBottom = frame.WindowTop + frame.WindowHeight;
                if (frame.WindowLeft < -0.5f)
                {
                    ui.Rect(frame.WindowLeft, frame.WindowTop, -frame.WindowLeft, frame.WindowHeight, UiTheme.InkSolid);
                }

                if (windowRight > frame.ViewportWidth + 0.5f)
                {
                    ui.Rect(frame.ViewportWidth, frame.WindowTop, windowRight - frame.ViewportWidth, frame.WindowHeight, UiTheme.InkSolid);
                }

                if (frame.WindowTop < -0.5f)
                {
                    ui.Rect(0f, frame.WindowTop, frame.ViewportWidth, -frame.WindowTop, UiTheme.InkSolid);
                }

                if (windowBottom > frame.ViewportHeight + 0.5f)
                {
                    ui.Rect(0f, frame.ViewportHeight, frame.ViewportWidth, windowBottom - frame.ViewportHeight, UiTheme.InkSolid);
                }

                DrawFrontEnd(ui, frame);
                if (_game.ConfirmDialogVisible)
                {
                    DrawConfirmDialog(ui, frame);
                }

                DrawTooltip(ui, frame);
                DrawCursor(ui, frame);
                return;
            }

            if (_game.HideGameplayHud)
            {
                _worldCursorIcon = string.Empty;
                CurrentCursorIcon = string.Empty;
                return;
            }

            if (IsWorldOverlaySuppressed(world))
            {
                _worldCursorIcon = string.Empty;
            }
            else
            {
                DrawWorldOverlays(ui, frame);
            }

            DrawWeatherOverlay(ui, frame, world);
            float brightness = _game.Profile != null ? _game.Profile.Brightness : 1f;
            if (brightness < 0.999f)
            {
                int alpha = (int) Math.Clamp((1f - brightness) * 300f, 0f, 150f);
                ui.Rect(0f, 0f, frame.ViewportWidth, frame.ViewportHeight, new Color(0, 0, 0, alpha));
            }
            else if (brightness > 1.001f)
            {
                int alpha = (int) Math.Clamp((brightness - 1f) * 160f, 0f, 70f);
                ui.Rect(0f, 0f, frame.ViewportWidth, frame.ViewportHeight, new Color(255, 247, 224, alpha));
            }

            DrawTopHud(ui, frame, world);
            DrawObjectivesHud(ui, frame, world);
            DrawTutorialHint(ui, frame, world);
            DrawNotificationsHud(ui, frame);
            DrawBottomHud(ui, frame, world);
            DrawDebug(ui, frame);
            if (_game.EventLogVisible)
            {
                DrawEventLogOverlay(ui, frame);
            }

            if (frame.HelpVisible)
            {
                DrawHelpOverlay(ui, frame);
            }

            if (world.Mission != null && world.Mission.IsFinished)
            {
                DrawEndOverlayHud(ui, frame, world);
            }

            if (_game.PauseMenuVisible && !world.Ended)
            {
                DrawPauseOverlay(ui, frame);
            }
            else if (!string.IsNullOrEmpty(_game.DesignerUnitId) && !world.Ended)
            {
                DrawDesignerOverlay(ui, frame, world);
            }

            if (!_game.PauseMenuVisible && !world.Ended)
            {
                if (_game.ChatVisible)
                {
                    DrawChatOverlay(ui, frame);
                }
                else if (_game.DiplomacyVisible)
                {
                    DrawDiplomacyOverlay(ui, frame, world);
                }
            }

            if (_game.ConfirmDialogVisible)
            {
                DrawConfirmDialog(ui, frame);
            }

            DrawTooltip(ui, frame);
            DrawCursor(ui, frame);
        }

        /// <summary>
        ///     True when a modal menu, confirmation, results screen or full-screen panel owns the frame
        ///     and world-space markers (selection rings, health bars, placement ghosts) must stay hidden.
        /// </summary>
        /// <param name="world">Current simulation world.</param>
        /// <returns>True when world overlays should be suppressed.</returns>
        private bool IsWorldOverlaySuppressed(SimWorld world)
        {
            return _game.PauseMenuVisible || _game.MissionMenuVisible || _game.HelpVisible || _game.ConfirmDialogVisible ||
                   _game.DebugPanelVisible || !string.IsNullOrEmpty(_game.DesignerUnitId) || _game.DiplomacyVisible ||
                   (world != null && world.Mission != null && world.Mission.IsFinished);
        }

        /// <summary>Lightweight deterministic weather overlay (rain, snow, dust, wind streaks) and day tint.</summary>
        private void DrawWeatherOverlay(UiBatch ui, HudFrame frame, SimWorld world)
        {
            string weather = world.Weather;
            float w = frame.ViewportWidth;
            float h = frame.ViewportHeight;
            float t = world.Time;
            float nightScale = _game.Profile != null
                ? Math.Clamp(_game.Profile.NightDarkness, GraphicsOptions.NightDarknessMin, GraphicsOptions.NightDarknessMax)
                : 1f;
            float night = NightStrength(t) * nightScale;
            if (night > 0.05f)
            {
                ui.Rect(0f, 0f, w, h, new Color(18, 26, 58, (int) Math.Clamp(night * 34f, 0f, 68f)));
            }

            if (_game.Profile != null && !_game.Profile.ParticlesEnabled)
            {
                return;
            }

            if (weather == "rain")
            {
                for (int i = 0; i < 70; i++)
                {
                    float x = (i * 97 + t * 210f) % (w + 60f) - 30f;
                    float y = (i * 53 + t * 520f) % (h + 40f) - 20f;
                    ui.Line(x, y, x - 5f, y + 14f, 1f, new Color(170, 200, 230, 95));
                }
            }
            else if (weather == "snow")
            {
                for (int i = 0; i < 60; i++)
                {
                    float x = (i * 83 + MathF.Sin(t * 0.8f + i) * 12f + t * 18f) % w;
                    float y = (i * 61 + t * 46f) % h;
                    ui.Rect(x, y, 2f, 2f, new Color(240, 244, 250, 150));
                }
            }
            else if (weather == "dust")
            {
                for (int i = 0; i < 12; i++)
                {
                    float x = (i * 137 + t * 90f) % (w + 180f) - 180f;
                    float y = (i * 71) % h;
                    ui.Rect(x, y, 180f, 2f, new Color(216, 182, 118, 38));
                }
            }

            if (MathF.Abs(world.WindX) + MathF.Abs(world.WindY) > 0.1f)
            {
                float wx = world.WindX * 22f;
                float wy = world.WindY * 12f;
                float ax = w - 56f;
                float ay = 42f;
                ui.Line(ax, ay, ax + wx, ay + wy, 2f, new Color(230, 210, 160, 190));
                ui.Rect(ax + wx - 2f, ay + wy - 2f, 4f, 4f, new Color(230, 210, 160, 220));
            }
        }

        /// <summary>Shows a contextual tutorial line during the opening of a battle when enabled.</summary>
        private void DrawTutorialHint(UiBatch ui, HudFrame frame, SimWorld world)
        {
            if (!_game.TutorialHintsVisible || world.Ended || world.Time > 110f || _game.PauseMenuVisible || frame.HelpVisible ||
                _game.ChatVisible || _game.DiplomacyVisible || _game.ConfirmDialogVisible ||
                !string.IsNullOrEmpty(_game.DesignerUnitId))
            {
                return;
            }

            // Dedicated top-centre column between objectives/notifications and the event log.
            if (!TryGetHudTutorialBounds(frame, _game.EventLogVisible, out float x, out float y, out float width))
            {
                return;
            }

            string key = world.Time < 30f ? "tutorial.early_tip" : world.Time < 70f ? "tutorial.mid_tip" : "tutorial.late_tip";
            string text = Loc.T(key);
            const float scale = 0.9f;
            int charsPerLine = Math.Max(24, (int) ((width - 42f) / (BitmapFont.Advance * scale)));
            List<string> lines = Wrap(text, charsPerLine).ToList();
            float boxH = lines.Count * 15f + 10f;
            if (y + boxH > HudPanelsBottom(frame))
            {
                return;
            }

            ui.Rect(x + 2f, y + 3f, width, boxH, new Color(0, 0, 0, 120));
            ui.Rect(x, y, width, boxH, new Color(10, 12, 15, 255));
            ui.Rect(x, y, width, 2f, UiTheme.Bronze);
            ui.Rect(x, y + boxH - 2f, width, 2f, UiTheme.SteelDeep);
            ui.Outline(x, y, width, boxH, 1f, new Color(146, 118, 70, 235));
            for (int i = 0; i < lines.Count; i++)
            {
                ui.Text(UiTheme.FitTextExact(lines[i], width - 42f, scale), x + 12f, y + 6f + i * 15f, UiTheme.GoldBright, scale, UiTextAlign.Left, false);
            }

            MenuIconButton(ui, x + width - 24f, y + 2f, 20f, 20f, "panel_hide", _game.ToggleTutorialHints, Loc.T("hud.hide_tips_tip"));
        }

        // ----------------------------------------------------------------------
        // World-space overlays
        // ----------------------------------------------------------------------

        /// <summary>Number of yellow experience stars shown above a unit (hero level or veteran rank).</summary>
        /// <param name="unit">Unit to inspect.</param>
        /// <returns>Zero for workers/support/dead units, otherwise its current rank or hero level.</returns>
        public static int ExperienceStarCount(Unit unit)
        {
            if (unit == null || unit.Def == null || unit.IsDead)
            {
                return 0;
            }

            if (unit.Def.IsHero)
            {
                return Math.Clamp(unit.Level, 1, 6);
            }

            if (SimWorld.IsVeteranCandidate(unit.Def))
            {
                return Math.Clamp(unit.VeteranLevel, 1, 3);
            }

            return 0;
        }

        /// <summary>
        /// Draws the world overlays using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawWorldOverlays(UiBatch ui, HudFrame frame)
        {
            SimWorld world = _game.World;
            CameraRig camera = _game.Camera;
            SelectionState selection = _game.Selection;
            int humanId = world.LocalPlayerId;

            DrawWorldFog(ui, frame, world, camera, humanId);
            DrawDynamicLights(ui, frame, world);
            for (int i = 0; i < world.HealingZones.Count; i++)
            {
                HealingZone zone = world.HealingZones[i];
                Vector2 center = camera.SimToScreen(zone.Pos);
                float alpha = MathF.Min(1f, zone.TimeLeft / 1.5f);
                Color color = new Color(120, 225, 145, (int) (180 * Math.Clamp(alpha, 0.25f, 1f)));
                float radius = zone.Radius * camera.PixelsPerTile;
                DrawSelectionRing(ui, center.X, center.Y, radius, radius * 0.68f, color, 1.5f);
            }

            foreach (OrderMarker marker in _markers)
            {
                Vector2 screen = camera.SimToScreen(new Vector2(marker.X, marker.Y));
                float alpha = marker.Duration > 0f ? SimMath.Clamp(marker.TimeLeft / marker.Duration, 0f, 1f) : 0f;
                Color color = marker.Kind == 1 ? Bad : marker.Kind == 2 ? Gold : Good;
                Color faded = new Color(color.R, color.G, color.B, (int) (255 * alpha));
                float radius = 8f + (1f - alpha) * 6f;
                ui.Outline(screen.X - radius, screen.Y - radius, radius * 2f, radius * 2f, 1.5f, faded);
            }

            if (frame.FormationPreviewActive)
            {
                DrawFormationPreview(ui, frame, camera);
            }

            // Health bars and construction progress.
            foreach (Unit unit in world.Units)
            {
                if (unit.IsDead || unit.GarrisonBuildingId >= 0)
                {
                    continue;
                }

                Vector2 unitScreen = camera.SimToScreen(unit.Pos);
                if (unitScreen.X < -40f || unitScreen.Y < -40f || unitScreen.X > frame.ViewportWidth + 40f || unitScreen.Y > frame.ViewportHeight + 40f)
                {
                    continue;
                }

                if (unit.OwnerId != humanId && !world.IsUnitVisibleTo(unit, humanId))
                {
                    continue;
                }

                bool selected = selection.UnitIds.Contains(unit.Id);
                bool retraining = unit.IsRetraining;
                bool showSlots = unit.HasSlotIndicator;
                bool alwaysBars = _game.Profile != null && _game.Profile.AlwaysShowHealthBars;
                bool showBar = retraining || unit.Hp < unit.MaxHp - 0.01f || selected || frame.AltHeld || alwaysBars;
                if (!showBar && !showSlots)
                {
                    continue;
                }

                Vector2 screen = unitScreen;
                float spritePx = camera.PixelsPerTile;
                float top = screen.Y - spritePx * 0.74f - 6f;
                float barWidth = MathF.Max(20f, spritePx * 0.7f);
                if (showBar)
                {
                    DrawBar(ui, screen.X - barWidth * 0.5f, top, barWidth, 3f, unit.Hp / unit.MaxHp, unit.OwnerId == humanId ? Good : Bad, null);
                    if (retraining)
                    {
                        float fraction = unit.RetrainTotal > 0f ? Math.Clamp(1f - unit.RetrainRemaining / unit.RetrainTotal, 0f, 1f) : 1f;
                        DrawBar(ui, screen.X - barWidth * 0.5f, top + 5f, barWidth, 3f, fraction, Info, null);
                    }
                }
                if (showSlots)
                {
                    DrawUnitSlotPips(ui, unit, screen.X, top - (showBar ? 10f : 4f), spritePx);
                }
                if (selected)
                {
                    float pulse = 1f + 0.035f * MathF.Sin(_game.RealTime * 3.4f + unit.Id * 0.7f);
                    Color selectionColor = unit.OwnerId == humanId ? UiTheme.Selection : new Color(202, 108, 94, 190);
                    DrawUnitSelectionRing(ui, screen.X, screen.Y + spritePx * 0.34f, spritePx * 0.40f * pulse,
                        spritePx * 0.17f * pulse, selectionColor);
                }

                if (unit.HitFlash > 0f)
                {
                    float flash = Math.Clamp(unit.HitFlash / 0.18f, 0f, 1f);
                    float ring = spritePx * (0.58f - 0.2f * flash);
                    Color glow = new Color(255, 240, 205, (int) (175 * flash));
                    DrawSelectionRing(ui, screen.X, screen.Y - spritePx * 0.08f, ring, ring * 0.62f, glow, 1.5f);
                }

                if (unit.Def.IsHero)
                {
                    ui.Text(Loc.T("hud.hero_level", unit.Level), screen.X, top - 20f, Gold, 1f, UiTextAlign.Center, true);
                }
            }

            // Small yellow experience stars sit above every visible unit that can earn ranks.
            foreach (Unit unit in world.Units)
            {
                if (unit.IsDead || unit.BoardedIn >= 0 || unit.CrewOf >= 0 || unit.GarrisonBuildingId >= 0)
                {
                    continue;
                }

                Vector2 screen = camera.SimToScreen(unit.Pos);
                if (screen.X < -30f || screen.Y < -30f || screen.X > frame.ViewportWidth + 30f || screen.Y > frame.ViewportHeight + 30f)
                {
                    continue;
                }

                if (unit.OwnerId != humanId && !world.IsUnitVisibleTo(unit, humanId))
                {
                    continue;
                }

                int stars = ExperienceStarCount(unit);
                if (stars <= 0)
                {
                    continue;
                }

                float spritePx = camera.PixelsPerTile;
                float top = screen.Y - spritePx * 0.74f - 6f;
                float starSize = Math.Clamp(spritePx * 0.18f, 5f, 9f);
                UiTheme.DrawStarRow(ui, screen.X, top - 6f, stars, starSize, 1.5f, UiTheme.StarYellow);
            }

            foreach (Building building in world.Buildings)
            {
                if (building.IsDead)
                {
                    continue;
                }

                Vector2 screen = camera.SimToScreen(building.Center);
                float pixels = camera.PixelsPerTile;
                float screenSpan = MathF.Max(building.Width, building.Height) * pixels * 0.5f + 48f;
                if (screen.X < -screenSpan || screen.Y < -screenSpan ||
                    screen.X > frame.ViewportWidth + screenSpan || screen.Y > frame.ViewportHeight + screenSpan)
                {
                    continue;
                }

                if (building.OwnerId != humanId && !world.IsBuildingVisibleTo(building, humanId))
                {
                    continue;
                }

                bool selected = selection.BuildingId == building.Id;
                bool alwaysBuildingBars = _game.Profile != null && _game.Profile.AlwaysShowHealthBars;
                if (building.Complete && building.Hp >= building.MaxHp - 0.01f && !selected && !frame.AltHeld && !alwaysBuildingBars)
                {
                    continue;
                }

                float top = screen.Y - building.Height * pixels * 0.5f - 10f;
                float barWidth = MathF.Min(120f, MathF.Max(30f, building.Width * pixels * 0.65f));
                if (!building.Complete)
                {
                    DrawBar(ui, screen.X - barWidth * 0.5f, top, barWidth, 4f, building.BuildProgress, Warn, null);
                    ui.Text(Loc.T("hud.work_progress", (int) (building.BuildProgress * 100f)), screen.X, top - 14f, Warn, 1f, UiTextAlign.Center, true);
                }
                else
                {
                    DrawBar(ui, screen.X - barWidth * 0.5f, top, barWidth, 4f, building.Hp / building.MaxHp, building.OwnerId == humanId ? Good : Bad, null);
                }

                if (selected)
                {
                    float left = screen.X - building.Width * pixels * 0.5f;
                    float topY = screen.Y - building.Height * pixels * 0.5f;
                    Color selectionColor = building.OwnerId == humanId ? UiTheme.Selection : new Color(202, 108, 94, 190);
                    ui.Outline(left - 1f, topY - 1f, building.Width * pixels + 2f, building.Height * pixels + 2f, 2.5f, UiTheme.SelectionShadow);
                    ui.Outline(left, topY, building.Width * pixels, building.Height * pixels, 1.5f, selectionColor);
                }
            }

            foreach (Building building in world.Buildings)
            {
                if (building.IsDead || building.OwnerId != humanId || !building.HasRally)
                {
                    continue;
                }

                Vector2 rally = camera.SimToScreen(new Vector2(building.RallyX, building.RallyY));
                if (rally.X < -20f || rally.Y < -20f || rally.X > frame.ViewportWidth + 20f || rally.Y > frame.ViewportHeight + 20f)
                {
                    continue;
                }

                bool rallySelected = selection.BuildingId == building.Id;
                Color flagColor = rallySelected ? Gold : new Color(210, 76, 62, 255);
                ui.Line(rally.X, rally.Y, rally.X, rally.Y - 22f, 2f, new Color(24, 20, 15, 235));
                ui.Line(rally.X, rally.Y, rally.X, rally.Y - 22f, 1f, UiTheme.Parchment);
                ui.Rect(rally.X + 1f, rally.Y - 22f, 11f, 3f, flagColor);
                ui.Rect(rally.X + 1f, rally.Y - 19f, 8f, 3f, flagColor);
                ui.Rect(rally.X + 1f, rally.Y - 16f, 5f, 3f, flagColor);
                UiTheme.DrawDiamond(ui, rally.X, rally.Y + 2f, 3f, flagColor);
            }

            if (frame.BoxSelecting)
            {
                float x = MathF.Min(frame.BoxStartX, frame.BoxCurrentX);
                float y = MathF.Min(frame.BoxStartY, frame.BoxCurrentY);
                float w = MathF.Abs(frame.BoxCurrentX - frame.BoxStartX);
                float h = MathF.Abs(frame.BoxCurrentY - frame.BoxStartY);
                ui.Rect(x, y, w, h, new Color(120, 170, 230, 40));
                ui.Outline(x, y, w, h, 1f, new Color(170, 210, 250, 230));
            }

            if (!string.IsNullOrEmpty(frame.PlacingDefId) && _game.Database.TryBuilding(frame.PlacingDefId, out BuildingDef def))
            {
                _worldCursorIcon = "build";
                if (_game.TryGetPlacementCell(frame, out int col, out int row))
                {
                    Vector2 topLeft = camera.SimToScreen(new Vector2(col, row));
                    float w = def.Width * camera.PixelsPerTile;
                    float h = def.Height * camera.PixelsPerTile;
                    bool valid = _game.IsPlacementValid(def.Id, col, row, out string reason);
                    Color fill = valid ? new Color(90, 200, 110, 70) : new Color(230, 90, 80, 80);
                    Color border = valid ? new Color(140, 240, 150, 255) : new Color(255, 120, 110, 255);
                    ui.Rect(topLeft.X, topLeft.Y, w, h, fill);
                    ui.Outline(topLeft.X, topLeft.Y, w, h, 2f, border);
                    Vector2 labelAt = camera.SimToScreen(new Vector2(col + def.Width * 0.5f, row + def.Height * 0.5f));
                    ui.Text(Loc.T(def.Name), labelAt.X, labelAt.Y - 7f, TextMain, 1f, UiTextAlign.Center, true);
                    if (!valid)
                    {
                        ui.Text(reason, frame.PointerX + 16f, frame.PointerY + 22f, Bad, 1f, UiTextAlign.Left, true);
                    }
                }
            }

            if (frame.AttackMoveArmed && frame.HasPointer)
            {
                _worldCursorIcon = string.Empty;
                ui.Text(Loc.T("hud.attack_move_hint"), frame.PointerX + 24f, frame.PointerY + 16f, Gold, 1f, UiTextAlign.Left, true);
            }
            else if (frame.PatrolArmed && frame.HasPointer)
            {
                _worldCursorIcon = string.Empty;
                ui.Text(Loc.T("hud.patrol_hint"), frame.PointerX + 24f, frame.PointerY + 16f, Gold, 1f, UiTextAlign.Left, true);
            }
            else if (frame.FormationPreviewActive)
            {
                _worldCursorIcon = string.Empty;
            }
            else if (frame.HasPointer && !frame.BoxSelecting && !_game.MissionMenuVisible && string.IsNullOrEmpty(_game.DesignerUnitId))
            {
                string cursorHint = GetCursorHint(world, frame, humanId, out string cursorIcon);
                _worldCursorIcon = cursorIcon ?? string.Empty;
                if (!string.IsNullOrEmpty(cursorHint))
                {
                    ui.Text(cursorHint, frame.PointerX + 24f, frame.PointerY + 24f, TextDim, 1f, UiTextAlign.Left, true);
                }
            }
        }

        /// <summary>
        ///     Draws ghost destination slots and a forward arrow for the right-button formation preview.
        /// </summary>
        /// <param name="ui">Overlay batch.</param>
        /// <param name="frame">Current HUD frame with preview data.</param>
        /// <param name="camera">Camera converting simulation coordinates to screen pixels.</param>
        private static void DrawFormationPreview(UiBatch ui, HudFrame frame, CameraRig camera)
        {
            Vector2[] slots = frame.FormationPreviewSlots;
            if (slots == null || slots.Length == 0)
            {
                return;
            }

            Vector2 anchor = camera.SimToScreen(frame.FormationPreviewDestination);
            Vector2 facing = frame.FormationPreviewFacing;
            Color glow = new Color(255, 224, 128, 230);
            Color soft = new Color(236, 198, 92, 42);
            Color shadow = new Color(12, 10, 7, 170);
            if (facing.LengthSquared() > 0.0001f)
            {
                facing = Vector2.Normalize(facing);
                Vector2 tip = camera.SimToScreen(frame.FormationPreviewDestination + facing * 1.8f);
                Vector2 dir = tip - anchor;
                float length = dir.Length();
                if (length > 0.1f)
                {
                    dir /= length;
                    Vector2 side = new Vector2(-dir.Y, dir.X);
                    ui.Line(anchor.X, anchor.Y, tip.X, tip.Y, 3f, shadow);
                    ui.Line(anchor.X, anchor.Y, tip.X, tip.Y, 1.5f, glow);
                    float head = MathF.Min(12f, length * 0.35f);
                    ui.Line(tip.X, tip.Y, tip.X - dir.X * head + side.X * head * 0.55f, tip.Y - dir.Y * head + side.Y * head * 0.55f, 2f, glow);
                    ui.Line(tip.X, tip.Y, tip.X - dir.X * head - side.X * head * 0.55f, tip.Y - dir.Y * head - side.Y * head * 0.55f, 2f, glow);
                }
            }

            float radius = Math.Clamp(camera.PixelsPerTile * 0.22f, 5f, 10f);
            for (int i = 0; i < slots.Length; i++)
            {
                Vector2 slot = camera.SimToScreen(slots[i]);
                ui.Rect(slot.X - radius, slot.Y - radius, radius * 2f, radius * 2f, soft);
                ui.Outline(slot.X - radius, slot.Y - radius, radius * 2f, radius * 2f, 1.5f, glow);
                UiTheme.DrawDiamond(ui, slot.X, slot.Y, MathF.Max(2f, radius * 0.28f), new Color(255, 236, 170, 255));
            }

            ui.Outline(anchor.X - 6f, anchor.Y - 6f, 12f, 12f, 1.5f, glow);
            ui.Line(anchor.X - 9f, anchor.Y, anchor.X + 9f, anchor.Y, 1f, glow);
            ui.Line(anchor.X, anchor.Y - 9f, anchor.X, anchor.Y + 9f, 1f, glow);
            if (frame.HasPointer)
            {
                ui.Text(FormationName(frame.FormationPreviewFormation), frame.PointerX + 24f, frame.PointerY + 24f, Gold, 1f, UiTextAlign.Left, true);
            }
        }

        /// <summary>Returns the deterministic night strength in [0, 1] for a day cycle of 180 seconds.</summary>
        private static float NightStrength(float time)
        {
            float cycle = (time % 180f) / 180f;
            return cycle < 0.5f ? 0f : Math.Clamp(MathF.Sin((cycle - 0.5f) * 2f * MathF.PI), 0f, 1f);
        }

        /// <summary>
        ///     Draws warm dynamic light glows for burning/damaged structures and lit buildings at night.
        ///     Controlled live by the Video → Dynamic lights option.
        /// </summary>
        private void DrawDynamicLights(UiBatch ui, HudFrame frame, SimWorld world)
        {
            if (_game.Profile == null || !_game.Profile.DynamicLights)
            {
                return;
            }

            var glow = UiAssets.Load("ui_light_glow.bmp");
            if (glow == null || world == null)
            {
                return;
            }

            CameraRig camera = _game.Camera;
            int humanId = world.LocalPlayerId;
            float time = world.Time;
            float intensity = Math.Clamp(_game.Profile.LightIntensity,
                GraphicsOptions.LightIntensityMin, GraphicsOptions.LightIntensityMax);
            float radius = Math.Clamp(_game.Profile.LightRadius,
                GraphicsOptions.LightRadiusMin, GraphicsOptions.LightRadiusMax);
            float flicker = Math.Clamp(_game.Profile.LightFlicker,
                GraphicsOptions.LightFlickerMin, GraphicsOptions.LightFlickerMax);
            float nightScale = Math.Clamp(_game.Profile.NightDarkness,
                GraphicsOptions.NightDarknessMin, GraphicsOptions.NightDarknessMax);
            float pulse = 1f + MathF.Sin(time * 7.5f) * 0.12f * flicker;
            float night = Math.Clamp(NightStrength(time) * nightScale, 0f, 2f);
            foreach (Building building in world.Buildings)
            {
                if (building.IsDead)
                {
                    continue;
                }

                Vector2 center = camera.SimToScreen(building.Center + new Vector2(0f, -building.Height * 0.15f));
                float baseSize = MathF.Max(32f, MathF.Max(building.Width, building.Height) * camera.PixelsPerTile);
                if (center.X + baseSize < 0f || center.Y + baseSize < 0f ||
                    center.X - baseSize > frame.ViewportWidth || center.Y - baseSize > frame.ViewportHeight)
                {
                    continue;
                }

                if (building.OwnerId != humanId && !world.IsBuildingVisibleTo(building, humanId))
                {
                    continue;
                }

                bool burning = building.BurnTime > 0f || (building.Complete && building.Hp < building.MaxHp * 0.28f);
                if (!burning && night < 0.08f)
                {
                    continue;
                }

                if (burning)
                {
                    float size = baseSize * 1.75f * pulse * radius;
                    int alpha = (int) Math.Clamp(150f * pulse * intensity, 0f, 255f);
                    ui.Image(glow, center.X - size * 0.5f, center.Y - size * 0.5f, size, size, new Color(255, 142, 62, alpha));
                }
                else
                {
                    float size = baseSize * 0.78f * (0.75f + night * 0.55f) * pulse * radius;
                    int alpha = (int) Math.Clamp(62f * night * pulse * intensity, 0f, 255f);
                    ui.Image(glow, center.X - size * 0.5f, center.Y - size * 0.5f, size, size, new Color(255, 214, 142, alpha));
                }
            }

            foreach (Unit unit in world.Units)
            {
                if (unit.IsDead || unit.GarrisonBuildingId >= 0)
                {
                    continue;
                }

                Vector2 center = camera.SimToScreen(unit.Pos);
                float size = camera.PixelsPerTile * 1.55f * pulse * radius;
                if (center.X + size < 0f || center.Y + size < 0f ||
                    center.X - size > frame.ViewportWidth || center.Y - size > frame.ViewportHeight)
                {
                    continue;
                }

                if (unit.OwnerId != humanId && !world.IsUnitVisibleTo(unit, humanId))
                {
                    continue;
                }

                bool burning = false;
                for (int i = 0; i < unit.Statuses.Count; i++)
                {
                    if (unit.Statuses[i].Kind == StatusKind.Burn)
                    {
                        burning = true;
                        break;
                    }
                }

                if (!burning)
                {
                    continue;
                }

                ui.Image(glow, center.X - size * 0.5f, center.Y - size * 0.5f, size, size,
                    new Color(255, 150, 66, (int) Math.Clamp(145f * pulse * intensity, 0f, 255f)));
            }
        }

        /// <summary>Returns the contextual order hint and cursor icon under the pointer for the current selection.</summary>
        private string GetCursorHint(SimWorld world, HudFrame frame, int humanId, out string cursorIcon)
        {
            cursorIcon = string.Empty;
            SelectionState selection = _game.Selection;
            bool hasOwnUnits = false;
            bool hasSelectedWorker = false;
            foreach (int id in selection.UnitIds)
            {
                if (world.TryGetUnit(id, out Unit selected) && selected.OwnerId == humanId &&
                    selected.Def != null && world.CanUnitAct(selected))
                {
                    hasOwnUnits = true;
                    if (selected.Def.IsWorker)
                    {
                        hasSelectedWorker = true;
                    }
                }
            }

            // Contextual action icons belong exclusively to the helots/workers during gameplay.
            if (!hasOwnUnits || !hasSelectedWorker || !string.IsNullOrEmpty(frame.PlacingDefId))
            {
                return string.Empty;
            }

            Vector2 sim = frame.PointerSim;
            foreach (Unit unit in world.Units)
            {
                if (unit.IsDead || unit.GarrisonBuildingId >= 0 || unit.Def == null || unit.OwnerId != humanId ||
                    Vector2.DistanceSquared(unit.Pos, sim) > 0.65f * 0.65f)
                {
                    continue;
                }

                bool hasWorker = false;
                bool hasBoarder = false;
                bool hasRider = false;
                foreach (int id in selection.UnitIds)
                {
                    if (id == unit.Id || !world.TryGetUnit(id, out Unit selected) || selected.OwnerId != humanId ||
                        selected.Def == null || selected.IsDead || !world.CanUnitAct(selected))
                    {
                        continue;
                    }

                    if (selected.Def.IsWorker)
                    {
                        hasWorker = true;
                    }

                    if (!selected.Def.IsWorker && !selected.Def.IsNaval && !selected.Def.IsStationary)
                    {
                        hasBoarder = true;
                        if (selected.Def.IsMilitary && !selected.Def.IsAnimal)
                        {
                            hasRider = true;
                        }
                    }
                    else if (selected.Def.IsWorker && !unit.Def.IsAnimal)
                    {
                        hasBoarder = true;
                    }
                }

                if (unit.Def.NeedsCrew && !unit.Def.IsNaval && unit.CrewCount < unit.Def.CrewRequired && hasWorker)
                {
                    cursorIcon = CursorIconForKey("cursor.crew");
                    return Loc.T("cursor.crew");
                }

                if (unit.Def.TransportCapacity > 0 && unit.Passengers.Count < unit.Def.TransportCapacity)
                {
                    if (unit.Def.IsAnimal && hasRider)
                    {
                        cursorIcon = string.Empty;
                        return Loc.T("cursor.mount");
                    }

                    if (!unit.Def.IsAnimal && hasBoarder)
                    {
                        cursorIcon = CursorIconForKey("cursor.embark");
                        return Loc.T("cursor.embark");
                    }
                }
            }

            int col = (int) MathF.Floor(sim.X);
            int row = (int) MathF.Floor(sim.Y);
            foreach (Building building in world.Buildings)
            {
                if (building.IsDead || !building.ContainsCell(col, row))
                {
                    continue;
                }

                if (building.OwnerId == humanId)
                {
                    if (!building.Complete)
                    {
                        cursorIcon = CursorIconForKey("cursor.build");
                        return Loc.T("cursor.build");
                    }

                    if (building.Hp < building.MaxHp - 0.01f)
                    {
                        cursorIcon = CursorIconForKey("cursor.repair");
                        return Loc.T("cursor.repair");
                    }

                    if (building.Def.IsTower && building.Garrison.Count < building.Def.GarrisonCapacity)
                    {
                        bool hasLandUnits = false;
                        foreach (int id in selection.UnitIds)
                        {
                            if (world.TryGetUnit(id, out Unit selected) && selected.OwnerId == humanId &&
                                selected.Def != null && !selected.Def.IsNaval && world.CanUnitAct(selected))
                            {
                                hasLandUnits = true;
                                break;
                            }
                        }

                        if (hasLandUnits)
                        {
                            cursorIcon = string.Empty;
                            return Loc.T("cursor.garrison");
                        }
                    }

                    if (building.Def.Trains.Count > 0 || building.Def.Research)
                    {
                        cursorIcon = string.Empty;
                        return Loc.T("cursor.production");
                    }

                    return string.Empty;
                }

                if (world.AreAllied(building.OwnerId, humanId)) return string.Empty;

                if (world.IsBuildingVisibleTo(building, humanId))
                {
                    cursorIcon = string.Empty;
                    return string.Empty;
                }
            }

            int nodeId = world.Map.NodeAt(col, row);
            if (nodeId >= 0 && world.TryGetNode(nodeId, out ResourceNode node))
            {
                string key = node.IsGold ? "cursor.gold_hint" : node.IsHunt ? "cursor.hunt" : "cursor.gather";
                cursorIcon = CursorIconForKey(key);
                return Loc.T(key);
            }

            foreach (Unit unit in world.Units)
            {
                if (!unit.IsDead && unit.GarrisonBuildingId < 0 && !world.AreAllied(unit.OwnerId, humanId) && world.IsUnitVisibleTo(unit, humanId) &&
                    Vector2.DistanceSquared(unit.Pos, sim) <= 0.6f * 0.6f)
                {
                    cursorIcon = string.Empty;
                    return string.Empty;
                }
            }

            cursorIcon = CursorIconForKey("cursor.move");
            return Loc.T("cursor.move");
        }

        /// <summary>Darkens unknown and explored map cells in the main view for the human player.</summary>
        /// <param name="ui">The ui batch.</param>
        /// <param name="frame">Per-frame state.</param>
        /// <param name="world">Simulation world.</param>
        /// <param name="camera">Camera rig.</param>
        /// <param name="humanId">Human player id.</param>
        private static void DrawWorldFog(UiBatch ui, HudFrame frame, SimWorld world, CameraRig camera, int humanId)
        {
            VisibilityGrid fog = world.VisibilityFor(humanId);
            if (fog == null)
            {
                return;
            }

            float tile = camera.PixelsPerTile;
            float halfW = camera.VisibleWidth * 0.5f;
            float halfH = camera.VisibleHeight * 0.5f;
            int minCol = Math.Max(0, (int) MathF.Floor(camera.CenterX - halfW) - 1);
            int maxCol = Math.Min(fog.Width - 1, (int) MathF.Ceiling(camera.CenterX + halfW) + 1);
            int minRow = Math.Max(0, (int) MathF.Floor(camera.CenterY - halfH) - 1);
            int maxRow = Math.Min(fog.Height - 1, (int) MathF.Ceiling(camera.CenterY + halfH) + 1);
            if (minCol > maxCol || minRow > maxRow)
            {
                return;
            }

            Vector2 origin = camera.SimToScreen(new Vector2(minCol, minRow));
            Color unknown = new Color(4, 6, 9, 236);
            Color explored = new Color(4, 6, 9, 112);
            for (int row = minRow; row <= maxRow; row++)
            {
                int col = minCol;
                while (col <= maxCol)
                {
                    VisibilityState state = world.GetVisibilityState(humanId, col, row);
                    if (state == VisibilityState.Visible)
                    {
                        col++;
                        continue;
                    }

                    int runStart = col;
                    while (col + 1 <= maxCol && world.GetVisibilityState(humanId, col + 1, row) == state)
                    {
                        col++;
                    }

                    float x = origin.X + (runStart - minCol) * tile;
                    float y = origin.Y + (row - minRow) * tile;
                    ui.Rect(x, y, (col - runStart + 1) * tile + 0.6f, tile + 0.6f, state == VisibilityState.Unknown ? unknown : explored);
                    col++;
                }
            }
        }

        /// <summary>Draws an original-style ground selection ring under a unit.</summary>
        private static void DrawSelectionRing(UiBatch ui, float cx, float cy, float rx, float ry, Color color, float width = 1.5f)
        {
            const int segments = 20;
            float px = cx + rx;
            float py = cy;
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * MathF.PI * 2f / segments;
                float nx = cx + MathF.Cos(angle) * rx;
                float ny = cy + MathF.Sin(angle) * ry;
                ui.Line(px, py, nx, ny, width, color);
                px = nx;
                py = ny;
            }
        }

        /// <summary>
        ///     Draws a subtle double-stroked ground ring for selected units: a dark under-stroke
        ///     keeps contrast on light terrain and a translucent jade/team line marks ownership.
        /// </summary>
        /// <param name="ui">Overlay batch.</param>
        /// <param name="cx">Center X in logical pixels.</param>
        /// <param name="cy">Center Y in logical pixels.</param>
        /// <param name="rx">Horizontal radius in logical pixels.</param>
        /// <param name="ry">Vertical radius in logical pixels.</param>
        /// <param name="color">Main ring color.</param>
        private static void DrawUnitSelectionRing(UiBatch ui, float cx, float cy, float rx, float ry, Color color)
        {
            DrawSelectionRing(ui, cx, cy, rx, ry, UiTheme.SelectionShadow, 2.6f);
            DrawSelectionRing(ui, cx, cy, rx, ry, color, 1.25f);
        }

        /// <summary>
        /// Draws the bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="fraction">The fraction</param>
        /// <param name="fill">The fill</param>
        /// <param name="background">The background</param>
        private static void DrawBar(UiBatch ui, float x, float y, float w, float h, float fraction, Color fill, Color? background)
        {
            fraction = SimMath.Clamp(fraction, 0f, 1f);
            ui.Rect(x - 1f, y - 1f, w + 2f, h + 2f, background ?? BarBackground);
            if (fraction > 0f)
            {
                Color color = fraction > 0.5f ? fill : (fraction > 0.25f ? Warn : Bad);
                if (fill.B == 224 || fill.R == 226)
                {
                    // Team-colored bars only shift to red when nearly depleted.
                    color = fraction > 0.25f ? fill : Bad;
                }

                ui.Rect(x, y, w * fraction, h, color);
            }
        }

        /// <summary>
        ///     Draws one small square per crew or passenger slot above a vehicle, animal, ship or
        ///     siege machine: yellow for occupied slots and grey for free slots.
        /// </summary>
        /// <param name="ui">Overlay batch.</param>
        /// <param name="unit">Carrier unit to inspect.</param>
        /// <param name="centerX">Horizontal center in logical pixels.</param>
        /// <param name="topY">Top edge of the pip row in logical pixels.</param>
        /// <param name="pixelsPerTile">Current zoom in pixels per tile, used to scale the pips.</param>
        private static void DrawUnitSlotPips(UiBatch ui, Unit unit, float centerX, float topY, float pixelsPerTile)
        {
            int capacity = unit.SlotCapacity;
            if (capacity <= 0)
            {
                return;
            }

            int occupied = unit.OccupiedSlots;
            float size = Math.Clamp(pixelsPerTile * 0.11f, 3f, 5.5f);
            float gap = MathF.Max(1.5f, size * 0.35f);
            float width = capacity * size + (capacity - 1) * gap;
            float x = centerX - width * 0.5f;
            ui.Rect(x - 2f, topY - 2f, width + 4f, size + 4f, new Color(8, 10, 12, 225));
            ui.Rect(x - 2f, topY - 2f, width + 4f, 1f, new Color(150, 120, 68, 220));
            Color occupiedFill = new Color(246, 206, 82, 255);
            Color occupiedHighlight = new Color(255, 238, 160, 255);
            Color freeFill = new Color(90, 94, 99, 255);
            Color freeHighlight = new Color(138, 142, 147, 255);
            for (int i = 0; i < capacity; i++)
            {
                float px = x + i * (size + gap);
                bool filled = i < occupied;
                ui.Rect(px, topY, size, size, filled ? occupiedFill : freeFill);
                ui.Rect(px, topY, size, 1f, filled ? occupiedHighlight : freeHighlight);
            }
        }

        // ----------------------------------------------------------------------
        // Top bar
        // ----------------------------------------------------------------------

        /// <summary>
        /// Draws the top bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="world">The world</param>
        private void DrawTopBar(UiBatch ui, HudFrame frame, SimWorld world)
        {
            float w = frame.ViewportWidth;
            ui.Rect(0f, 0f, w, TopBarHeight, PanelFill);
            ui.Line(0f, TopBarHeight, w, TopBarHeight, 1f, PanelBorder);

            int humanId = world.LocalPlayerId;
            if (humanId < 0)
            {
                return;
            }

            PlayerState player = world.Player(humanId);
            float goldCap = world.GetStorageCap(player, ResourceKind.Gold);
            float woodCap = world.GetStorageCap(player, ResourceKind.Wood);
            float foodCap = world.GetStorageCap(player, ResourceKind.Food);
            float x = 10f;

            ui.Text(Loc.T("hud.gold"), x, 2f, Gold, 1f, UiTextAlign.Left, false);
            ui.Text($"{MathF.Floor(player.Gold):0}/{goldCap:0}  +{_rateGold:0.0}/s", x, 16f, TextMain, 1f, UiTextAlign.Left, false);
            x += 152f;

            ui.Text(Loc.T("hud.wood"), x, 2f, new Color(198, 156, 104, 255), 1f, UiTextAlign.Left, false);
            ui.Text($"{MathF.Floor(player.Wood):0}/{woodCap:0}  +{_rateWood:0.0}/s", x, 16f, TextMain, 1f, UiTextAlign.Left, false);
            x += 156f;

            ui.Text(Loc.T("hud.food"), x, 2f, new Color(150, 200, 110, 255), 1f, UiTextAlign.Left, false);
            ui.Text($"{MathF.Floor(player.Food):0}/{foodCap:0}  +{_rateFood:0.0}/s", x, 16f, TextMain, 1f, UiTextAlign.Left, false);
            x += 162f;

            int popCap = world.GetPopCap(player);
            int popUsed = world.GetPopUsed(player);
            ui.Text(Loc.T("hud.population"), x, 2f, TextDim, 1f, UiTextAlign.Left, false);
            ui.Text($"{popUsed}/{popCap}", x, 16f, popUsed >= popCap && popCap > 0 ? Bad : TextMain, 1f, UiTextAlign.Left, false);
            x += 86f;

            ui.Text(Loc.T("hud.time"), x, 2f, TextDim, 1f, UiTextAlign.Left, false);
            ui.Text(FormatTime(world.Time), x, 16f, TextMain, 1f, UiTextAlign.Left, false);
            if (world.Ai != null)
            {
                // Enemy wave countdown appears next to the clock.
                ui.Text(Loc.T("hud.wave_in", (int) MathF.Ceiling(world.Ai.NextWaveIn)), x + 52f, 16f, Warn, 1f, UiTextAlign.Left, false);
            }

            // Right anchored buttons.
            float right = w - 8f;
            right = AddTopButton(ui, right, Loc.T("hud.exit_btn"), () => _game.ExitGame(), Loc.T("tip.exit"), false);
            right = AddTopButton(ui, right, Loc.T("hud.missions_btn"), _game.ToggleMissionMenu, Loc.T("tip.missions"), _game.MissionMenuVisible);
            right = AddTopButton(ui, right, Loc.T("hud.help_btn"), _game.ToggleHelp, Loc.T("tip.help"), frame.HelpVisible);
            right = AddTopButton(ui, right, Loc.T("hud.debug_btn"), _game.ToggleDebug, Loc.T("tip.debug"), frame.DebugVisible);
            right = AddTopButton(ui, right, Loc.T("hud.language_btn"), _game.ToggleLanguage, Loc.T("tip.language"), false);
            right = AddTopButton(ui, right, Loc.T("hud.speed_btn", frame.Speed), _game.CycleSpeed, Loc.T("tip.speed"), frame.Speed != 1);
            AddTopButton(ui, right, Loc.T(frame.Paused ? "hud.resume_btn" : "hud.pause_btn"), _game.TogglePause, Loc.T("tip.pause"), frame.Paused);
        }

        /// <summary>
        /// Adds the top button using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="right">The right</param>
        /// <param name="label">The label</param>
        /// <param name="action">The action</param>
        /// <param name="tooltip">The tooltip</param>
        /// <param name="active">The active</param>
        /// <returns>The float</returns>
        private float AddTopButton(UiBatch ui, float right, string label, Action action, string tooltip, bool active)
        {
            float width = label.Length * 6f + 14f;
            float x = right - width;
            Button(ui, x, 5f, width, 22f, label, action, tooltip, active);
            return x - 4f;
        }

        // ----------------------------------------------------------------------
        // Objectives
        // ----------------------------------------------------------------------

        /// <summary>
        /// Draws the objectives using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="frame">The frame</param>
        private void DrawObjectives(UiBatch ui, SimWorld world, HudFrame frame)
        {
            if (world.Mission == null)
            {
                return;
            }

            float x = 8f;
            float y = TopBarHeight + 8f;
            float width = 304f;
            List<string> lines = new List<string>();
            List<Color> colors = new List<Color>();
            lines.Add(Loc.T("hud.objectives"));
            colors.Add(Gold);

            foreach (ObjectiveRuntime objective in world.Mission.Objectives)
            {
                string marker = objective.State == ObjectiveState.Completed ? "[OK]" : objective.State == ObjectiveState.Failed ? "[X]" : "[ ]";
                Color color = objective.State == ObjectiveState.Completed ? Good : objective.State == ObjectiveState.Failed ? Bad : (objective.Def.Primary ? TextMain : TextDim);
                string text = marker + " " + Loc.T(objective.Def.Text);
                if (objective.Def.Kind == "CollectResource" && objective.State == ObjectiveState.Pending)
                {
                    text += Loc.T("hud.objective_progress", MathF.Floor(objective.Progress), objective.Def.Amount);
                }

                foreach (string wrapped in Wrap(text, 46))
                {
                    lines.Add(wrapped);
                    colors.Add(color);
                }

                if (objective.Def.Reward != null && objective.State == ObjectiveState.Pending)
                {
                    lines.Add(Loc.T("hud.reward_prefix") + CostFull(0, objective.Def.Reward.Wood, objective.Def.Reward.Food));
                    colors.Add(TextMuted);
                }
            }

            float height = lines.Count * 14f + 8f;
            ui.Panel(x, y, width, height, PanelFill, new Color(70, 66, 54, 220), 1f);
            for (int i = 0; i < lines.Count; i++)
            {
                ui.Text(lines[i], x + 8f, y + 4f + i * 14f, colors[i], 1f, UiTextAlign.Left, i > 0 && !SameColor(colors[i], TextMuted));
            }

            // The panel is not interactive but must swallow clicks so they do not reach the map.
            _regions.Add(new Region { X = x, Y = y, W = width, H = height, OnClick = () => { } });
        }

        // ----------------------------------------------------------------------
        // Notifications
        // ----------------------------------------------------------------------

        /// <summary>
        /// Draws the notifications using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawNotifications(UiBatch ui, HudFrame frame)
        {
            float width = 286f;
            float x = frame.ViewportWidth - width - 8f;
            float startY = TopBarHeight + 8f;
            float y = startY;
            int shown = 0;
            for (int i = _notifications.Count - 1; i >= 0 && shown < 6; i--)
            {
                Notification notification = _notifications[i];
                List<string> lines = Wrap(notification.Resolve(), 42).ToList();
                float height = lines.Count * 14f + 6f;
                float alpha = MathF.Min(1f, notification.TimeLeft / 1.2f);
                Color accent = notification.Kind == AlertKind.Danger ? Bad : notification.Kind == AlertKind.Warning ? Warn : notification.Kind == AlertKind.Success ? Good : Info;
                byte panelAlpha = (byte) (255 * SimMath.Clamp(alpha, 0.25f, 1f));
                ui.Rect(x, y, width, height, new Color(16, 20, 26, (int)panelAlpha));
                ui.Rect(x, y, 3f, height, accent);
                for (int line = 0; line < lines.Count; line++)
                {
                    ui.Text(lines[line], x + 9f, y + 3f + line * 14f, TextMain, 1f, UiTextAlign.Left, true);
                }

                if (notification.HasJump)
                {
                    float jumpX = notification.JumpX;
                    float jumpY = notification.JumpY;
                    _regions.Add(new Region { X = x, Y = y, W = width, H = height, OnClick = () => _game.Camera.MoveTo(jumpX, jumpY) });
                }
                else
                {
                    _regions.Add(new Region { X = x, Y = y, W = width, H = height, OnClick = () => { } });
                }

                y += height + 3f;
                shown++;
            }
        }

        // ----------------------------------------------------------------------
        // Bottom bar: minimap, selection panel, command card
        // ----------------------------------------------------------------------

        /// <summary>
        /// Draws the bottom bar using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="world">The world</param>
        private void DrawBottomBar(UiBatch ui, HudFrame frame, SimWorld world)
        {
            float w = frame.ViewportWidth;
            float bottom = frame.ViewportHeight - BottomBarHeight;
            ui.Rect(0f, bottom, w, BottomBarHeight, PanelFill);
            ui.Line(0f, bottom, w, bottom, 1f, PanelBorder);

            DrawMinimap(ui, frame, world, bottom);

            float commandX = w - CommandCardWidth - 8f;
            float selectionWidth = commandX - SelectionPanelX - 6f;
            DrawSelectionPanel(ui, frame, world, bottom, selectionWidth);
            DrawCommandCard(ui, frame, world, bottom, commandX);
            DrawGroupBar(ui, world, bottom);
        }

        /// <summary>Draws the clickable control group bar above the bottom panel.</summary>
        /// <param name="ui">The ui batch.</param>
        /// <param name="world">Simulation world.</param>
        /// <param name="bottom">Top edge of the bottom bar.</param>
        private void DrawGroupBar(UiBatch ui, SimWorld world, float bottom)
        {
            int humanId = world.LocalPlayerId;
            if (humanId < 0)
            {
                return;
            }

            float x = 8f;
            float y = bottom - 24f;
            for (int digit = 1; digit <= SelectionGroups.MaxGroup; digit++)
            {
                int group = digit;
                bool hasUnits = _game.Groups.CountFor(world, humanId, digit) > 0;
                Button(ui, x + (digit - 1) * 24f, y, 22f, 20f, digit.ToString(), () => _game.SelectGroup(group), Loc.T("tip.group", digit), hasUnits, true, "soldier");
            }
        }

        /// <summary>
        /// Draws the minimap using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="world">The world</param>
        /// <param name="bottom">The bottom</param>
        private void DrawMinimap(UiBatch ui, HudFrame frame, SimWorld world, float bottom)
        {
            float px = MinimapPanelX;
            float py = bottom + 6f;
            ui.Panel(px, py, MinimapPanelWidth, PanelHeight, PanelSolid, PanelBorder, 1f);

            MapGrid map = world.Map;
            float mx = MinimapX;
            float my = bottom + MinimapYOffset;
            float cellW = MinimapWidth / map.Width;
            float cellH = MinimapHeight / map.Height;

            // Cached terrain runs per row (far fewer rectangles than one per cell).
            EnsureMinimapTerrainRuns(map);
            for (int i = 0; i < _minimapTerrainRuns.Count; i++)
            {
                MinimapTerrainRun run = _minimapTerrainRuns[i];
                ui.Rect(mx + run.Start * cellW, my + run.Row * cellH, (run.End - run.Start) * cellW + 0.5f, cellH + 0.5f,
                    TerrainColor(run.Terrain));
            }

            int humanId = world.LocalPlayerId;

            // Nodes, buildings and units as dots (hidden when not yet explored or not visible).
            foreach (ResourceNode node in world.Nodes)
            {
                if (node.Depleted || node.Covered || !world.IsCellExploredTo(humanId, node.Col, node.Row)) continue;
                Color nodeColor = node.IsGold ? Gold : node.IsHunt ? new Color(206, 132, 74, 255) : new Color(44, 98, 44, 255);
                ui.Rect(mx + node.Col * cellW + 0.5f, my + node.Row * cellH + 0.5f, 1.2f, 1.2f, nodeColor);
            }

            foreach (Building building in world.Buildings)
            {
                if (building.IsDead || !world.IsBuildingVisibleTo(building, humanId)) continue;
                Color color = building.OwnerId == humanId ? OwnColor
                    : world.AreAllied(building.OwnerId, humanId) ? new Color(110, 200, 130, 255) : EnemyColor;
                ui.Rect(mx + building.Col * cellW, my + building.Row * cellH, building.Width * cellW, building.Height * cellH, color);
                ui.Rect(mx + building.Col * cellW, my + building.Row * cellH, building.Width * cellW, 1.2f, new Color(255, 235, 200, 255));
            }

            foreach (Unit unit in world.Units)
            {
                if (unit.IsDead || unit.GarrisonBuildingId >= 0 || !world.IsUnitVisibleTo(unit, humanId)) continue;
                bool idleWorker = unit.OwnerId == humanId && unit.Def.IsWorker && unit.Order == UnitOrder.None && unit.State == UnitState.Idle;
                Color color = idleWorker ? new Color(255, 210, 90, 255)
                    : unit.OwnerId == humanId ? new Color(255, 120, 100, 255)
                    : world.AreAllied(unit.OwnerId, humanId) ? new Color(110, 200, 130, 255) : new Color(130, 180, 255, 255);
                float size = unit.Def.IsHero || idleWorker ? 3f : 2.2f;
                ui.Rect(mx + unit.Pos.X * cellW - size * 0.5f, my + unit.Pos.Y * cellH - size * 0.5f, size, size, color);
            }

            VisibilityGrid fog = world.VisibilityFor(humanId);
            if (fog != null)
            {
                EnsureMinimapFogRuns(world, humanId);
                Color unknown = new Color(5, 7, 10, 238);
                Color explored = new Color(5, 7, 10, 118);
                for (int i = 0; i < _minimapFogRuns.Count; i++)
                {
                    MinimapFogRun run = _minimapFogRuns[i];
                    ui.Rect(mx + run.Start * cellW, my + run.Row * cellH, (run.End - run.Start) * cellW + 0.5f, cellH + 0.5f,
                        run.State == VisibilityState.Unknown ? unknown : explored);
                }
            }

            if (world.Mission != null)
            {
                foreach (ObjectiveRuntime objective in world.Mission.Objectives)
                {
                    if (objective.State != ObjectiveState.Pending || (objective.Def.Kind != "DestroyAll" && objective.Def.Kind != "ProtectBuilding"))
                    {
                        continue;
                    }

                    foreach (Building building in world.Buildings)
                    {
                        if (building.IsDead || building.DefId != objective.Def.Building || building.OwnerId != objective.Def.Owner)
                        {
                            continue;
                        }

                        ui.Rect(mx + building.Center.X * cellW - 1.8f, my + building.Center.Y * cellH - 1.8f, 3.6f, 3.6f, Gold);
                    }
                }
            }

            foreach (MinimapPing ping in _pings)
            {
                float alpha = MathF.Min(1f, ping.TimeLeft / 1.5f);
                Color pingColor = new Color(ping.Color.R, ping.Color.G, ping.Color.B, (int) (255 * SimMath.Clamp(alpha, 0.25f, 1f)));
                ui.Rect(mx + ping.X * cellW - 1.8f, my + ping.Y * cellH - 1.8f, 3.6f, 3.6f, pingColor);
            }

            // Camera viewport rectangle.
            CameraRig camera = _game.Camera;
            float vx = (camera.CenterX - camera.VisibleWidth * 0.5f) / map.Width * MinimapWidth;
            float vy = (camera.CenterY - camera.VisibleHeight * 0.5f) / map.Height * MinimapHeight;
            float vw = camera.VisibleWidth / map.Width * MinimapWidth;
            float vh = camera.VisibleHeight / map.Height * MinimapHeight;
            float clampedX = SimMath.Clamp(vx, 0f, MinimapWidth - 1f);
            float clampedY = SimMath.Clamp(vy, 0f, MinimapHeight - 1f);
            float clampedW = MathF.Min(vw, MinimapWidth - clampedX);
            float clampedH = MathF.Min(vh, MinimapHeight - clampedY);
            ui.Outline(mx + clampedX, my + clampedY, clampedW, clampedH, 1f, TextMain);

            ui.Outline(mx - 1f, my - 1f, MinimapWidth + 2f, MinimapHeight + 2f, 1f, new Color(72, 70, 60, 255));
            ui.Text(Loc.T("hud.minimap_caption"), px + 8f, bottom + 118f, TextMuted, 1f, UiTextAlign.Left, false);
            _regions.Add(new Region
            {
                X = px,
                Y = py,
                W = MinimapPanelWidth,
                H = PanelHeight,
                Tooltip = Loc.T("tip.minimap"),
                OnClick = () =>
                {
                    if (TryMinimapToSim(_pointerX, _pointerY, _game.World.Map, out float simX, out float simY))
                    {
                        _game.Camera.MoveTo(simX, simY);
                    }
                }
            });
        }

        /// <summary>
        /// Terrains the color using the specified terrain
        /// </summary>
        /// <param name="terrain">The terrain</param>
        /// <returns>The color</returns>
        private static Color TerrainColor(char terrain)
        {
            switch (terrain)
            {
                case '~': return new Color(34, 78, 118, 255);
                case '#': return new Color(92, 88, 82, 255);
                case ',': return new Color(176, 156, 112, 255);
                case 'f': return new Color(52, 92, 46, 255);
                default: return new Color(84, 124, 60, 255);
            }
        }

        // ----------------------------------------------------------------------
        // Selection panel
        // ----------------------------------------------------------------------

        /// <summary>
        /// Draws the selection panel using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="world">The world</param>
        /// <param name="bottom">The bottom</param>
        /// <param name="width">The width</param>
        private void DrawSelectionPanel(UiBatch ui, HudFrame frame, SimWorld world, float bottom, float width)
        {
            float x = SelectionPanelX;
            float y = bottom + 6f;
            ui.Panel(x, y, width, PanelHeight, PanelSolid, PanelBorder, 1f);
            float textX = x + 10f;
            float textY = y + 6f;
            int humanId = world.LocalPlayerId;
            SelectionState selection = _game.Selection;

            List<Unit> ownUnits = selection.OwnUnits(world, humanId);
            if (ownUnits.Count > 0)
            {
                DrawOwnUnitsInfo(ui, ownUnits, textX, textY, width);
                return;
            }

            if (selection.UnitIds.Count > 0 && world.TryGetUnit(selection.UnitIds[0], out Unit enemy))
            {
                DrawUnitInspection(ui, world, enemy, textX, textY, width);
                return;
            }

            if (selection.BuildingId >= 0 && world.TryGetBuilding(selection.BuildingId, out Building building))
            {
                DrawBuildingInfo(ui, world, building, textX, textY, width, humanId);
                return;
            }

            ui.Text(Loc.T("hud.no_selection"), textX, textY, Gold, 1f);
            string[] hints =
            {
                Loc.T("hud.no_selection_1"),
                Loc.T("hud.no_selection_2"),
                Loc.T("hud.no_selection_3"),
                Loc.T("hud.no_selection_4"),
                Loc.T("hud.no_selection_5")
            };
            for (int i = 0; i < hints.Length; i++)
            {
                ui.Text(hints[i], textX, textY + 20f + i * 15f, TextDim, 1f);
            }
        }

        /// <summary>
        /// Draws the own units info using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="units">The units</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        private void DrawOwnUnitsInfo(UiBatch ui, List<Unit> units, float x, float y, float width)
        {
            SimWorld world = _game.World;
            Unit first = units[0];
            bool sameType = units.TrueForAll(u => u.DefId == first.DefId);
            string firstName = Loc.T(first.Def.Name);
            string title = sameType ? (units.Count > 1 ? $"{firstName} x{units.Count}" : firstName) : Loc.T("hud.selected_forces");
            ui.Text(title, x, y, Gold, 1f);

            if (!sameType)
            {
                Dictionary<string, int> counts = new Dictionary<string, int>();
                foreach (Unit unit in units)
                {
                    string unitName = Loc.T(unit.Def.Name);
                    counts.TryGetValue(unitName, out int count);
                    counts[unitName] = count + 1;
                }

                string summary = string.Join(" | ", counts.Select(pair => pair.Value + " " + pair.Key));
                int line = 0;
                foreach (string wrapped in Wrap(summary, 110))
                {
                    ui.Text(wrapped, x, y + 18f + line * 14f, TextMain, 1f);
                    line++;
                }

                ui.Text(Loc.T("hud.select_one_type"), x, y + 68f, TextDim, 1f);
                return;
            }

            float hp = 0f;
            float maxHp = 0f;
            foreach (Unit unit in units)
            {
                hp += unit.Hp;
                maxHp += unit.MaxHp;
            }

            EquipmentDef primary = world.Db.EquipmentById(first.Loadout.Primary);
            float lineY = y + 18f;
            ui.Text(Loc.T("hud.unit_stats", hp, maxHp, primary.Damage, DamageTypeName(primary.DamageType), primary.Range, world.GetUnitArmor(first) * 100f, first.Def.Speed), x, lineY, TextMain, 1f);
            lineY += 15f;
            string statusLine = Loc.T("hud.unit_status", StanceName(first.Stance), FormationName(first.Formation), StateName(first));
            if (first.VeteranLevel > 1)
            {
                statusLine += " | " + Loc.T("hud.veteran_level", first.VeteranLevel);
            }

            ui.Text(statusLine, x, lineY, first.VeteranLevel > 1 ? Gold : TextDim, 1f);
            lineY += 15f;

            if (first.Def.IsHero)
            {
                float cooldownLeft = first.AbilityCooldownLeft;
                string ability = Loc.T("hud.hero_status", first.Def.AbilityName, MathF.Max(0f, first.Def.AbilityDuration - MathF.Max(0f, first.AbilityBuffUntil - world.Time)), cooldownLeft, first.Xp);
                ui.Text(ability, x, lineY, cooldownLeft <= 0.01f ? Gold : TextDim, 1f);
                lineY += 15f;
            }

            if (first.Def.IsWorker)
            {
                string carry = first.CarryAmount > 0.5f
                    ? Loc.T("hud.carry_wood", first.CarryAmount.ToString("0", CultureInfo.InvariantCulture), first.Def.CarryCapacity)
                    : Loc.T("hud.carry_empty");
                string job = first.State == UnitState.Working && first.WorkBuildingId >= 0 && world.TryGetBuilding(first.WorkBuildingId, out Building work)
                    ? Loc.T("hud.working_at", work.Def.Name)
                    : StateName(first);
                ui.Text(Loc.T("hud.worker_job", carry, job), x, lineY, TextDim, 1f);
                ui.Text(Loc.T("hud.worker_hint"), x, lineY + 16f, TextMuted, 1f);
                int idleCount = 0;
                foreach (Unit unit in world.Units)
                {
                    if (!unit.IsDead && unit.GarrisonBuildingId < 0 && unit.OwnerId == world.LocalPlayerId && unit.Def.IsWorker &&
                        unit.Order == UnitOrder.None && unit.State == UnitState.Idle)
                    {
                        idleCount++;
                    }
                }

                Button(ui, x, lineY + 34f, 170f, 20f, Loc.T("cmd.idle_workers", idleCount), _game.SelectNextIdleWorker, Loc.T("tip.idle_workers"), false, true, "worker");
                Button(ui, x + 174f, lineY + 34f, 134f, 20f, Loc.T("cmd.auto_repair", Loc.T(_game.AutoRepair ? "common.yes" : "common.no")), _game.ToggleAutoRepair, Loc.T("tip.auto_repair"), _game.AutoRepair, true, "repair");
                return;
            }

            if (first.Def.NeedsCrew || first.Def.TransportCapacity > 0)
            {
                string status = string.Empty;
                bool missingCrew = first.Def.NeedsCrew && first.CrewCount < first.Def.CrewRequired;
                if (first.Def.NeedsCrew)
                {
                    status = Loc.T("cmd.crew_button", first.CrewCount, first.Def.CrewRequired);
                }

                if (first.Def.TransportCapacity > 0)
                {
                    string seats = Loc.T("hud.seats", first.Passengers.Count, first.Def.TransportCapacity);
                    status = string.IsNullOrEmpty(status) ? seats : status + " | " + seats;
                }

                ui.Text(status, x, lineY, missingCrew ? Warn : TextDim, 1f);
                lineY += 15f;
            }

            // Equipment rows for a single unit type.
            PlayerState player = world.Player(first.OwnerId);
            bool canWeapons = first.Def.CanEquipWeapons;
            bool canShield = first.Def.CanEquipShield;
            if (!canWeapons && !canShield)
            {
                ui.Text(Loc.T("hud.equipment_line", EquipmentLabel(world, first.Loadout.Primary), EquipmentLabel(world, first.Loadout.Secondary), EquipmentLabel(world, first.Loadout.Shield)), x, lineY, TextDim, 1f);
                return;
            }

            float rowY = lineY + 2f;
            float buttonSize = 20f;
            if (canWeapons)
            {
                DrawEquipRow(ui, world, player, first, "primary", Loc.T("equip.primary"), rowY, x, width, buttonSize);
                rowY += 21f;
                DrawEquipRow(ui, world, player, first, "secondary", Loc.T("equip.secondary"), rowY, x, width, buttonSize);
                rowY += 21f;
            }

            if (canShield)
            {
                DrawEquipRow(ui, world, player, first, "shield", Loc.T("equip.shield"), rowY, x, width, buttonSize);
            }
        }

        /// <summary>
        /// Draws the equip row using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="player">The player</param>
        /// <param name="unit">The unit</param>
        /// <param name="slot">The slot</param>
        /// <param name="label">The label</param>
        /// <param name="y">The </param>
        /// <param name="x">The </param>
        /// <param name="width">The width</param>
        /// <param name="buttonSize">The button size</param>
        private void DrawEquipRow(UiBatch ui, SimWorld world, PlayerState player, Unit unit, string slot, string label, float y, float x, float width, float buttonSize)
        {
            ui.Text(label + ":", x, y + 4f, TextDim, 1f);
            string current = slot == "primary" ? unit.Loadout.Primary : slot == "secondary" ? unit.Loadout.Secondary : unit.Loadout.Shield;
            string value = EquipmentLabel(world, current);
            float valueX = x + 88f;
            ui.Text(UiTheme.FitTextExact(value, width - 176f, 1f), valueX, y + 4f, slot == "primary" ? TextMain : (string.IsNullOrEmpty(current) ? TextMuted : TextMain), 1f);
            if (slot == "primary")
            {
                ui.Text(Loc.T("hud.bow_no_shield"), valueX + 118f, y + 4f, TextMuted, 1f);
            }
        }

        /// <summary>
        /// Draws the unit inspection using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="unit">The unit</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        private void DrawUnitInspection(UiBatch ui, SimWorld world, Unit unit, float x, float y, float width)
        {
            ui.Text(Loc.T(unit.Def.Name) + Loc.T("hud.enemy"), x, y, Bad, 1f);
            ui.Text(Loc.T("hud.enemy_unit_info", unit.Hp, unit.MaxHp, ArmorTypeName(unit.Def.ArmorType), world.GetUnitArmor(unit) * 100f), x, y + 18f, TextMain, 1f);
            int line = 0;
            foreach (string wrapped in Wrap(Loc.T(unit.Def.Description), 105))
            {
                ui.Text(wrapped, x, y + 34f + line * 14f, TextDim, 1f);
                line++;
            }

            ui.Text(Loc.T("hud.enemy_unit_hint"), x, y + 34f + line * 14f + 4f, TextMuted, 1f);
        }

        /// <summary>
        /// Draws the building info using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="building">The building</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="width">The width</param>
        /// <param name="humanId">The human id</param>
        private void DrawBuildingInfo(UiBatch ui, SimWorld world, Building building, float x, float y, float width, int humanId)
        {
            bool own = building.OwnerId == humanId;
            ui.Text(Loc.T(building.Def.Name) + (own ? string.Empty : Loc.T("hud.enemy")), x, y, own ? Gold : Bad, 1f);
            float healthY = y + 18f;
            ui.Text(building.Complete
                ? Loc.T("hud.building_health", building.Hp, building.MaxHp)
                : Loc.T("hud.building_construction", (int) (building.BuildProgress * 100f), building.Hp, building.MaxHp), x, healthY, TextMain, 1f);

            string extra = string.Empty;
            if (building.Complete && building.Def.WorkerSlots > 0)
            {
                int working = 0;
                foreach (int workerId in building.Workers)
                {
                    if (world.TryGetUnit(workerId, out Unit worker) && worker.State == UnitState.Working) working++;
                }

                if (building.Def.FoodPerWorkerSecond > 0f)
                {
                    extra = Loc.T("hud.workers_food", working, building.Def.WorkerSlots, building.Def.FoodPerWorkerSecond * working * world.Player(building.OwnerId).GatherMultiplier);
                }
                else if (building.Def.GoldPerWorkerSecond > 0f)
                {
                    extra = Loc.T("hud.workers_gold", working, building.Def.WorkerSlots, building.Def.GoldPerWorkerSecond * working * world.Player(building.OwnerId).GatherMultiplier);
                }
            }

            if (own && building.Complete && !string.IsNullOrEmpty(building.UpgradingTo) && building.UpgradeTotal > 0f)
            {
                string targetName = world.Db.TryBuilding(building.UpgradingTo, out BuildingDef upTarget) ? Loc.T(upTarget.Name) : building.UpgradingTo;
                float pct = (1f - SimMath.Clamp(building.UpgradeRemaining / building.UpgradeTotal, 0f, 1f)) * 100f;
                extra = Loc.T("hud.building_upgrading", targetName, (int) pct, (int) MathF.Ceiling(MathF.Max(0f, building.UpgradeRemaining)));
            }
            else if (building.Complete && building.Def.IsGate)
            {
                extra = Loc.T(building.GateOpen ? "hud.gate_open" : "hud.gate_closed");
            }
            else if (building.Complete && building.Def.IsTower)
            {
                extra = Loc.T("hud.tower_garrison", building.Garrison.Count, building.Def.GarrisonCapacity);
            }
            else if (building.Queue.Count > 0)
            {
                QueueItem head = building.Queue[0];
                string itemName = QueueName(world, head);
                string queueText = Loc.T("hud.queue_progress", itemName, (int) MathF.Ceiling(head.Remaining));
                if (building.Queue.Count > 1)
                {
                    queueText += Loc.T("hud.queue_more", building.Queue.Count - 1);
                }

                extra = string.IsNullOrEmpty(extra) ? queueText : extra + " | " + queueText;
            }

            float lineY = healthY + 15f;
            if (!string.IsNullOrEmpty(extra))
            {
                ui.Text(extra, x, lineY, Info, 1f);
                lineY += 15f;
            }

            if (own && building.Complete && building.Def.UpgradesTo is string upgradesTo && upgradesTo.Length > 0 &&
                string.IsNullOrEmpty(building.UpgradingTo) && world.Db.TryBuilding(upgradesTo, out BuildingDef upgradeDef))
            {
                PlayerState owner = world.Player(building.OwnerId);
                bool canUpgrade = world.CanAfford(owner, building.Def.UpgradeCostGold, building.Def.UpgradeCostWood, 0);
                string upgradeTip = Loc.T("tip.upgrade_building", upgradeDef.Name, CostFull(building.Def.UpgradeCostGold, building.Def.UpgradeCostWood, 0), building.Def.UpgradeSeconds);
                Button(ui, x + width - 126f, y + 1f, 118f, 20f, Loc.T("cmd.upgrade_building"), () => _game.UpgradeBuilding(building.Id), upgradeTip, false, true, "upgrade");
                if (!canUpgrade)
                {
                    ui.Text(Loc.T("alert.not_enough_resources_upgrade"), x + width - 126f, y + 23f, Bad, 1f, UiTextAlign.Left, false);
                }
            }

            if (own && building.Queue.Count > 0 && string.IsNullOrEmpty(building.UpgradingTo))
            {
                int rows = Math.Min(3, building.Queue.Count);
                float qy = lineY;
                for (int qi = 0; qi < rows; qi++)
                {
                    QueueItem item = building.Queue[qi];
                    float progress = item.Total > 0f ? 1f - SimMath.Clamp(item.Remaining / item.Total, 0f, 1f) : 0f;
                    DrawBar(ui, x, qy + 4f, 68f, 5f, progress, Info, null);
                    string rowText = Loc.T("hud.queue_row", qi + 1, QueueName(world, item), (int) MathF.Ceiling(MathF.Max(0f, item.Remaining)));
                    ui.Text(rowText, x + 76f, qy, qi == 0 ? TextMain : TextDim, 1f, UiTextAlign.Left, false);
                    int index = qi;
                    Button(ui, x + width - 26f, qy - 1f, 20f, 15f, "x", () => _game.CancelQueue(building.Id, index), Loc.T("tip.cancel_queue"), false, true, "cross");
                    qy += 16f;
                }

                if (building.Queue.Count > rows)
                {
                    ui.Text(Loc.T("hud.queue_more_items", building.Queue.Count - rows), x + 76f, qy, TextMuted, 1f, UiTextAlign.Left, false);
                }

                return;
            }

            int descriptionLine = 0;
            foreach (string wrapped in Wrap(Loc.T(building.Def.Description), 105))
            {
                ui.Text(wrapped, x, lineY + descriptionLine * 14f, TextDim, 1f);
                descriptionLine++;
            }

            lineY += descriptionLine * 14f + 3f;
            if (own && building.Complete)
            {
                string hint = !building.Complete ? string.Empty
                    : building.Def.IsGate ? Loc.T("hud.gate_hint")
                        : building.Def.IsTower ? Loc.T("hud.tower_hint")
                        : building.Def.Research && building.Def.WorkerSlots > 0 ? Loc.T("hud.building_hint_workshop")
                        : building.Queue.Count > 0 || building.Def.Trains.Count > 0
                            ? Loc.T("hud.building_hint_production")
                            : building.Def.WorkerSlots > 0 ? Loc.T("hud.building_hint_workers")
                            : string.Empty;
                if (!string.IsNullOrEmpty(hint))
                {
                    ui.Text(hint, x, lineY, TextMuted, 1f);
                }
            }
        }

        // ----------------------------------------------------------------------
        // Command card
        // ----------------------------------------------------------------------

        /// <summary>
        /// Draws the command card using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="world">The world</param>
        /// <param name="bottom">The bottom</param>
        /// <param name="x">The </param>
        private void DrawCommandCard(UiBatch ui, HudFrame frame, SimWorld world, float bottom, float x)
        {
            float y = bottom + 6f;
            ui.Panel(x, y, CommandCardWidth, PanelHeight, PanelSolid, PanelBorder, 1f);
            float innerX = x + 4f;
            float innerY = y + 5f;
            int humanId = world.LocalPlayerId;
            SelectionState selection = _game.Selection;
            List<Unit> ownUnits = selection.OwnUnits(world, humanId);

            if (ownUnits.Count > 0)
            {
                Unit pendingHero = ownUnits.Find(u => u.Def.IsHero && u.PendingSkillPicks > 0);
                if (pendingHero != null)
                {
                    DrawHeroSkillChoices(ui, world, pendingHero, innerX, innerY);
                    return;
                }

                bool hasWorker = ownUnits.Exists(u => u.Def.IsWorker);
                bool hasMilitary = ownUnits.Exists(u => u.Def.IsMilitary);
                if (hasWorker && !hasMilitary)
                {
                    DrawBuildPalette(ui, world, humanId, innerX, innerY);
                }
                else if (hasWorker && hasMilitary)
                {
                    DrawMilitaryOrders(ui, ownUnits, innerX, innerY);
                    ui.Text(Loc.T("hud.mixed_selection_hint"), innerX, innerY + 112f, TextMuted, 1f);
                }
                else
                {
                    DrawMilitaryOrders(ui, ownUnits, innerX, innerY);
                }

                return;
            }

            Building ownBuilding = selection.OwnBuilding(world, humanId);
            if (ownBuilding != null)
            {
                DrawBuildingCommands(ui, world, ownBuilding, innerX, innerY);
                return;
            }

            ui.Text(Loc.T("cmd.quick_help_title"), innerX + 2f, innerY, Gold, 1f);
            string[] lines =
            {
                Loc.T("cmd.quick_help_1"), Loc.T("cmd.quick_help_2"), Loc.T("cmd.quick_help_3"),
                Loc.T("cmd.quick_help_4"), Loc.T("cmd.quick_help_5"), Loc.T("cmd.quick_help_6")
            };
            for (int i = 0; i < lines.Length; i++)
            {
                ui.Text(lines[i], innerX + 2f, innerY + 19f + i * 15f, TextDim, 1f);
            }

            Button(ui, innerX, innerY + 110f, 134f, 22f, Loc.T("cmd.auto_salvage_short", Loc.T(_game.AutoSalvage ? "common.yes" : "common.no")), _game.ToggleAutoSalvage, Loc.T("tip.auto_salvage_short"), false, true, "salvage");
        }

        /// <summary>Draws the pending hero skill choice buttons in the command card.</summary>
        /// <param name="ui">The ui batch.</param>
        /// <param name="world">Simulation world.</param>
        /// <param name="hero">Hero with pending skill picks.</param>
        /// <param name="x">Inner left edge.</param>
        /// <param name="y">Inner top edge.</param>
        private void DrawHeroSkillChoices(UiBatch ui, SimWorld world, Unit hero, float x, float y)
        {
            ui.Text(Loc.T("cmd.hero_skills_title"), x + 2f, y, Gold, 1f);
            List<HeroSkillDef> choices = world.GetHeroSkillChoices(hero);
            float rowH = 30f;
            for (int i = 0; i < choices.Count && i < 3; i++)
            {
                HeroSkillDef skill = choices[i];
                float by = y + 19f + i * (rowH + 2f);
                string tooltip = Loc.T("cmd.hero_skill_tip", skill.Name, skill.Level, skill.Description);
                string skillId = skill.Id;
                int heroId = hero.Id;
                DrawSmallCommandButton(ui, x, by, CommandCardWidth - 8f, rowH, Loc.T(skill.Name),
                    Loc.T("cmd.hero_skill_level", skill.Level), TextDim,
                    () => _game.ChooseHeroSkill(heroId, skillId), tooltip, "skill");
            }
        }

        /// <summary>
        /// Draws the build palette using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="humanId">The human id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void DrawBuildPalette(UiBatch ui, SimWorld world, int humanId, float x, float y)
        {
            float width = CommandCardWidth - 8f;
            ui.Text(Loc.T("cmd.build_title"), x + 2f, y, Gold, 1f);
            PlayerState player = world.Player(humanId);
            List<BuildingDef> buildings = new List<BuildingDef>();
            List<BuildingDef> lockedBuildings = new List<BuildingDef>();
            foreach (BuildingDef candidate in world.Db.BuildableBuildings(player.Faction))
            {
                if (world.IsBuildingUnlocked(player, candidate))
                {
                    buildings.Add(candidate);
                }
                else
                {
                    lockedBuildings.Add(candidate);
                }
            }

            buildings.AddRange(lockedBuildings);
            int pages = Math.Max(1, (buildings.Count + 8) / 9);
            int page = Math.Clamp(_game.BuildPalettePage, 0, pages - 1);
            if (pages > 1)
            {
                ui.Text(Loc.T("hud.build_page", page + 1, pages), x + width - 74f, y + 1f, TextDim, 1f, UiTextAlign.Left, false);
                Button(ui, x + width - 26f, y - 1f, 12f, 16f, "<", () => _game.CycleBuildPalette(-1), Loc.T("tip.equip_prev"), false, true, "arrow_left");
                Button(ui, x + width - 12f, y - 1f, 12f, 16f, ">", () => _game.CycleBuildPalette(1), Loc.T("tip.equip_next"), false, true, "arrow_right");
            }

            float cellW = (CommandCardWidth - 8f - 2f * 3f) / 3f;
            float cellH = 30f;
            int startIndex = page * 9;
            for (int i = startIndex; i < buildings.Count && i < startIndex + 9; i++)
            {
                BuildingDef def = buildings[i];
                int index = i - startIndex;
                int col = index % 3;
                int row = index / 3;
                float bx = x + col * (cellW + 3f);
                float by = y + 19f + row * (cellH + 1f);
                bool unlocked = world.IsBuildingUnlocked(player, def);
                bool affordable = unlocked && world.CanAfford(player, def.Gold, def.Wood, 0);
                bool active = unlocked && _game.PlacingDefId == def.Id;
                string name = ShortBuildingName(def.Id, def.Name);
                string cost = unlocked ? CostShort(def.Gold, def.Wood, 0) : Loc.T("hud.cost_locked");
                Color costColor = !unlocked ? TextMuted : affordable ? TextDim : Bad;
                ui.Panel(bx, by, cellW, cellH, active ? ButtonActive : ButtonFill, active ? Gold : (_pointerX >= bx && _pointerX <= bx + cellW && _pointerY >= by && _pointerY <= by + cellH ? ButtonHoverBorder : ButtonBorder), 1f);
                ui.Text(name, bx + 4f, by + 2f, active ? Gold : (affordable ? TextMain : TextMuted), 1f, UiTextAlign.Left, false);
                ui.Text(cost, bx + 4f, by + 15f, costColor, 1f, UiTextAlign.Left, false);
                string tooltip = Loc.T("cmd.build_tip", def.Name, def.Description, CostFull(def.Gold, def.Wood, 0), def.BuildSeconds, def.Hp);
                if (!unlocked)
                {
                    if (!string.IsNullOrEmpty(def.RequiresBuilding) && world.Db.TryBuilding(def.RequiresBuilding, out BuildingDef required))
                    {
                        tooltip += "\n" + Loc.T("place.requires_building", required.Name);
                    }

                    if (!string.IsNullOrEmpty(def.RequiresTech) && world.Db.TryTech(def.RequiresTech, out TechDef requiredTech))
                    {
                        tooltip += "\n" + Loc.T("place.requires_tech", def.Name, requiredTech.Name);
                    }
                }

                _regions.Add(new Region
                {
                    X = bx,
                    Y = by,
                    W = cellW,
                    H = cellH,
                    Tooltip = tooltip,
                    CursorIcon = "b_" + def.Id,
                    OnClick = unlocked ? () => _game.BeginPlacement(def.Id) : null
                });
            }

            if (_game.PlacingDefId != null)
            {
                ui.Text(Loc.T("cmd.place_active"), x + 2f, y + 113f, Warn, 1f);
            }
            else
            {
                ui.Text(Loc.T("cmd.place_idle"), x + 2f, y + 113f, TextMuted, 1f);
            }
        }

        /// <summary>
        /// Draws the military orders using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="ownUnits">The own units</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void DrawMilitaryOrders(UiBatch ui, List<Unit> ownUnits, float x, float y)
        {
            ui.Text(Loc.T("cmd.orders_title"), x + 2f, y, Gold, 1f);
            Unit first = ownUnits[0];
            Stance stance = first.Stance;
            float rowY = y + 19f;
            float quarter = (CommandCardWidth - 8f - 3f * 2f) / 4f;
            Stance[] stances = { Stance.Aggressive, Stance.Defensive, Stance.HoldGround, Stance.Passive };
            string[] stanceLabels = { Loc.T("stance.aggressive"), Loc.T("stance.defensive"), Loc.T("stance.hold"), Loc.T("stance.passive") };
            string[] stanceCursorIcons = { "stance_aggressive", "stance_defensive", "stance_hold", "stance_passive" };
            string[] stanceTips =
            {
                Loc.T("tip.stance_aggressive"),
                Loc.T("tip.stance_defensive"),
                Loc.T("tip.stance_hold"),
                Loc.T("tip.stance_passive")
            };
            for (int i = 0; i < 4; i++)
            {
                Stance s = stances[i];
                Button(ui, x + i * (quarter + 2f), rowY, quarter, 24f, stanceLabels[i], () => _game.IssueStance(s), stanceTips[i], stance == s, true, stanceCursorIcons[i]);
            }

            rowY += 28f;
            float third = (CommandCardWidth - 8f - 2f * 2f) / 3f;
            Formation[] formations = { Formation.Line, Formation.Column, Formation.Free };
            string[] formationLabels = { Loc.T("formation.line"), Loc.T("formation.column"), Loc.T("formation.free") };
            string[] formationCursorIcons = { "formation_line", "formation_column", "formation_free" };
            string[] formationTips =
            {
                Loc.T("tip.formation_line"),
                Loc.T("tip.formation_column"),
                Loc.T("tip.formation_free")
            };
            for (int i = 0; i < 3; i++)
            {
                Formation f = formations[i];
                Button(ui, x + i * (third + 2f), rowY, third, 24f, formationLabels[i], () => _game.IssueFormation(f), formationTips[i], first.Formation == f, true, formationCursorIcons[i]);
            }

            rowY += 28f;
            Unit abilityUnit = ownUnits.Find(u => u.Def.IsHero || !string.IsNullOrEmpty(u.Def.AbilityEffect));
            bool hasAbilityButton = abilityUnit != null;
            float attackWidth = hasAbilityButton ? 78f : 124f;
            float patrolWidth = hasAbilityButton ? 56f : 82f;
            float stopWidth = hasAbilityButton ? 40f : 62f;
            Button(ui, x, rowY, attackWidth, 24f, Loc.T("cmd.attack_move"), _game.ToggleAttackMove, Loc.T("tip.attack_move"), _game.AttackMoveArmed, true, "attack_move");
            Button(ui, x + attackWidth + 2f, rowY, patrolWidth, 24f, Loc.T("cmd.patrol"), _game.TogglePatrol, Loc.T("tip.patrol"), _game.PatrolArmed, true, "patrol");
            Button(ui, x + attackWidth + 2f + patrolWidth + 2f, rowY, stopWidth, 24f, Loc.T("cmd.stop"), _game.IssueStop, Loc.T("tip.stop"), false, true, "stop");
            if (hasAbilityButton)
            {
                float bx = x + attackWidth + 2f + patrolWidth + 2f + stopWidth + 2f;
                float bw = CommandCardWidth - 8f - (bx - x);
                bool ready = abilityUnit.AbilityCooldownLeft <= 0.01f;
                string abilityName = Loc.T(abilityUnit.Def.AbilityName);
                string abilityLabel = ready ? abilityName : Loc.T("cmd.ability_cooldown", abilityName, (int) MathF.Ceiling(abilityUnit.AbilityCooldownLeft));
                string abilityTip = abilityUnit.Def.IsHero
                    ? Loc.T("tip.ability", abilityName, (abilityUnit.Def.AbilityMultiplier - 1f) * 100f, abilityUnit.Def.AbilityRadius, abilityUnit.Def.AbilityDuration, abilityUnit.Def.AbilityCooldown)
                    : Loc.T("tip.support_ability", abilityName, abilityUnit.Def.AbilityRadius, abilityUnit.Def.AbilityCooldown);
                Button(ui, bx, rowY, bw, 24f, abilityLabel, _game.IssueUnitAbility, abilityTip, ready, true, "ability");
            }

            rowY += 28f;
            Unit crewMachine = ownUnits.Find(u => u.Def != null && u.Def.NeedsCrew);
            Unit transportUnit = ownUnits.Find(u => u.Def != null && u.Passengers.Count > 0);
            bool showCrewButton = crewMachine != null;
            bool showDisembarkButton = transportUnit != null;
            if (showCrewButton && showDisembarkButton)
            {
                float half = (CommandCardWidth - 8f - 2f) / 2f;
                Button(ui, x, rowY, half, 22f,
                    Loc.T("cmd.crew_button", crewMachine.CrewCount, crewMachine.Def.CrewRequired),
                    _game.IssueCrewForSelected, Loc.T("tip.crew_assign"), crewMachine.CrewCount < crewMachine.Def.CrewRequired, true, "worker");
                string transportLabel = Loc.T(transportUnit.Def.IsAnimal ? "cmd.dismount_count" : "cmd.disembark_count", transportUnit.Passengers.Count);
                Button(ui, x + half + 2f, rowY, half, 22f, transportLabel, _game.IssueDisembarkSelected, Loc.T("tip.disembark"), false, true, transportUnit.Def.IsAnimal ? "mount" : "embark");
            }
            else if (showCrewButton)
            {
                Button(ui, x, rowY, CommandCardWidth - 8f, 22f,
                    Loc.T("cmd.crew_button", crewMachine.CrewCount, crewMachine.Def.CrewRequired),
                    _game.IssueCrewForSelected, Loc.T("tip.crew_assign"), crewMachine.CrewCount < crewMachine.Def.CrewRequired, true, "worker");
            }
            else if (showDisembarkButton)
            {
                string transportLabel = Loc.T(transportUnit.Def.IsAnimal ? "cmd.dismount_count" : "cmd.disembark_count", transportUnit.Passengers.Count);
                Button(ui, x, rowY, CommandCardWidth - 8f, 22f, transportLabel, _game.IssueDisembarkSelected, Loc.T("tip.disembark"), false, true, transportUnit.Def.IsAnimal ? "mount" : "embark");
            }
            else
            {
                WeaponPreference preference = first.WeaponPreference;
                string weaponLabel = preference == WeaponPreference.Primary ? Loc.T("cmd.weapon_primary")
                    : preference == WeaponPreference.Secondary ? Loc.T("cmd.weapon_secondary") : Loc.T("cmd.weapon_auto");
                float weaponW = 112f;
                Button(ui, x, rowY, CommandCardWidth - 8f - weaponW - 2f, 22f, Loc.T("cmd.auto_salvage_short", Loc.T(_game.AutoSalvage ? "common.yes" : "common.no")), _game.ToggleAutoSalvage, Loc.T("tip.auto_salvage"), _game.AutoSalvage, true, "salvage");
                Button(ui, x + CommandCardWidth - 8f - weaponW, rowY, weaponW, 22f, weaponLabel, _game.IssueToggleWeapon, Loc.T("tip.weapon_toggle"), preference != WeaponPreference.Auto, true, "weapon");
            }
        }

        /// <summary>
        /// Draws the building commands using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="world">The world</param>
        /// <param name="building">The building</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        private void DrawBuildingCommands(UiBatch ui, SimWorld world, Building building, float x, float y)
        {
            if (!building.Complete)
            {
                ui.Text(Loc.T("cmd.site_title"), x + 2f, y, Warn, 1f);
                ui.Text(Loc.T("cmd.site_1"), x + 2f, y + 20f, TextDim, 1f);
                ui.Text(Loc.T("cmd.site_2"), x + 2f, y + 35f, TextDim, 1f);
                ui.Text(Loc.T("cmd.site_3"), x + 2f, y + 56f, TextMuted, 1f);
                return;
            }

            PlayerState player = world.Player(building.OwnerId);
            if (building.Def.IsGate)
            {
                ui.Text(Loc.T("cmd.gate_title"), x + 2f, y, Gold, 1f);
                string gateLabel = Loc.T(building.GateOpen ? "cmd.gate_close" : "cmd.gate_open");
                Button(ui, x, y + 20f, CommandCardWidth - 8f, 28f, gateLabel, () => _game.IssueToggleGate(building.Id),
                    Loc.T("tip.gate_toggle"), building.GateOpen, true, "b_" + building.Def.Id);
                ui.Text(Loc.T(building.GateOpen ? "cmd.gate_open_help" : "cmd.gate_closed_help"), x + 2f, y + 56f, TextDim, 1f);
                return;
            }

            if (building.Def.IsTower)
            {
                ui.Text(Loc.T("cmd.tower_title"), x + 2f, y, Gold, 1f);
                ui.Text(Loc.T("cmd.tower_garrison", building.Garrison.Count, building.Def.GarrisonCapacity), x + 2f, y + 20f, TextMain, 1f);
                ui.Text(Loc.T("cmd.tower_range", building.Def.TowerRange, building.Def.TowerDamage), x + 2f, y + 36f, TextDim, 1f);
                bool hasGarrison = building.Garrison.Count > 0;
                Button(ui, x, y + 58f, CommandCardWidth - 8f, 26f, Loc.T("cmd.tower_ungarrison"), () => _game.IssueUngarrison(building.Id),
                    Loc.T("tip.tower_ungarrison"), false, hasGarrison, "b_" + building.Def.Id);
                ui.Text(Loc.T("cmd.tower_hint"), x + 2f, y + 91f, TextMuted, 1f);
                return;
            }

            if (building.Def.Trains.Count > 0)
            {
                ui.Text(Loc.T(building.Def.TrainingMode == "ranged" ? "cmd.train_ranged" : "cmd.train"), x + 2f, y, Gold, 1f);
                float rowH = 30f;
                for (int i = 0; i < building.Def.Trains.Count && i < 3; i++)
                {
                    UnitDef def = world.Db.Unit(building.Def.Trains[i]);
                    float by = y + 19f + i * (rowH + 3f);
                    bool fallenHero = def.IsHero && player.FallenHeroes.Contains(def.Id);
                    bool unlocked = world.IsUnitUnlocked(player, def.Id);
                    int reviveGold = SimWorld.HeroReviveGold(def);
                    int reviveWood = SimWorld.HeroReviveWood(def);
                    int reviveFood = SimWorld.HeroReviveFood(def);
                    bool affordable = fallenHero
                        ? world.CanAfford(player, reviveGold, reviveWood, reviveFood)
                        : world.CanAfford(player, def.Gold, def.Wood, def.Food);
                    bool hovered = _pointerX >= x && _pointerX <= x + CommandCardWidth - 8f && _pointerY >= by && _pointerY <= by + rowH;
                    bool rangedUnavailable = unlocked && !fallenHero && building.Def.TrainingMode == "ranged" && !_game.HasAvailableRangedWeapon(player);
                    Color labelColor = !unlocked || rangedUnavailable ? Bad : (affordable ? TextMain : TextMuted);
                    ui.Panel(x, by, CommandCardWidth - 8f, rowH, hovered ? ButtonHover : ButtonFill, hovered ? ButtonHoverBorder : ButtonBorder, 1f);
                    ui.Text(Loc.T(def.Name), x + 6f, by + 1f, labelColor, 1f, UiTextAlign.Left, false);
                    string detail = !unlocked
                        ? Loc.T("cmd.unit_locked") + " - " + UnitUnlockRequirement(def.Id)
                        : fallenHero
                            ? Loc.T("cmd.revive_detail", CostFull(reviveGold, reviveWood, reviveFood))
                            : rangedUnavailable
                                ? Loc.T("cmd.ranged_requires_bow")
                                : Loc.T("cmd.train_detail", CostFull(def.Gold, def.Wood, def.Food), def.TrainSeconds, def.Pop);
                    ui.Text(detail, x + 6f, by + 15f, !unlocked || rangedUnavailable || (fallenHero && !affordable) ? Bad : TextDim, 1f, UiTextAlign.Left, false);
                    bool editable = UnitDesigner.CanDesign(def);
                    string tooltip = !unlocked
                        ? Loc.T("tip.unit_locked", UnitUnlockRequirement(def.Id))
                        : fallenHero
                            ? Loc.T("tip.revive_hero", def.Name, CostFull(reviveGold, reviveWood, reviveFood))
                            : Loc.T("cmd.train_tip", def.Name, def.Description, CostFull(def.Gold, def.Wood, def.Food), def.TrainSeconds);
                    if (editable && !fallenHero && unlocked)
                    {
                        tooltip += "\n" + Loc.T("cmd.design_tip", def.Name);
                    }

                    if (unlocked)
                    {
                        string unitId = def.Id;
                        _regions.Add(new Region
                        {
                            X = x,
                            Y = by,
                            W = CommandCardWidth - 8f,
                            H = rowH,
                            Tooltip = tooltip,
                            CursorIcon = "train",
                            OnClick = () =>
                            {
                                if (fallenHero)
                                {
                                    _game.ReviveHero(unitId);
                                }
                                else if (editable)
                                {
                                    _game.OpenUnitDesigner(building.Id, unitId);
                                }
                                else
                                {
                                    _game.IssueTrain(building.Id, unitId);
                                }
                            }
                        });
                    }
                }

                ui.Text(Loc.T("cmd.train_queue_hint"), x + 2f, y + 117f, TextMuted, 1f);
                return;
            }

            if (building.Def.Research)
            {
                ui.Text(Loc.T("cmd.research_title"), x + 2f, y, Gold, 1f);
                float colW = (CommandCardWidth - 8f - 2f) / 2f;
                float rowH = 27f;
                int index = 0;
                foreach (TechDef tech in world.Db.Techs)
                {
                    if (!string.IsNullOrEmpty(tech.Faction) && tech.Faction != player.Faction) continue;
                    int col = index % 2;
                    int row = index / 2;
                    float bx = x + col * (colW + 2f);
                    float by = y + 18f + row * (rowH + 1f);
                    bool done = player.Techs.Contains(tech.Id);
                    bool queued = IsQueued(world, player.Id, QueueKind.Tech, tech.Id);
                    bool prerequisiteMet = string.IsNullOrEmpty(tech.RequiresTech) || player.Techs.Contains(tech.RequiresTech);
                    bool affordable = world.CanAfford(player, tech.CostGold, tech.CostWood, 0);
                    string state = done ? Loc.T("cmd.state_researched") : queued ? Loc.T("cmd.state_in_progress") : !prerequisiteMet ? Loc.T("hud.cost_locked") : CostShort(tech.CostGold, tech.CostWood, 0);
                    Color nameColor = done ? Good : queued ? Info : (prerequisiteMet && affordable ? TextMain : TextMuted);
                    string techTooltip = Loc.T("cmd.tech_tip", tech.Name, tech.Description, CostFull(tech.CostGold, tech.CostWood, 0), tech.Seconds);
                    if (!prerequisiteMet && world.Db.TryTech(tech.RequiresTech, out TechDef requiredTech))
                    {
                        techTooltip += "\n" + Loc.T("cmd.requires_tech", requiredTech.Name);
                    }

                    DrawSmallCommandButton(ui, bx, by, colW, rowH, Loc.T(tech.Name), state, nameColor, () => _game.IssueResearch(building.Id, tech.Id),
                        techTooltip, "research");
                    index++;
                }

                foreach (EquipmentDef equipment in world.Db.Equipment)
                {
                    if (!equipment.NeedsCrafting)
                    {
                        continue;
                    }

                    int col = index % 2;
                    int row = index / 2;
                    float bx = x + col * (colW + 2f);
                    float by = y + 18f + row * (rowH + 1f);
                    bool crafted = player.AvailableEquipment.Contains(equipment.Id);
                    bool queued = IsQueued(world, player.Id, QueueKind.Craft, equipment.Id);
                    bool unlocked = player.Techs.Contains(equipment.Tech);
                    bool affordable = world.CanAfford(player, equipment.CostGold, equipment.CostWood, 0);
                    string state = crafted ? Loc.T("cmd.state_available") : queued ? Loc.T("cmd.state_crafting") : !unlocked ? Loc.T("cmd.requires_tech", world.Db.Tech(equipment.Tech).Name) : CostShort(equipment.CostGold, equipment.CostWood, 0);
                    Color nameColor = crafted ? Good : queued ? Info : (!unlocked ? TextMuted : (affordable ? TextMain : TextMuted));
                    EquipmentDef captured = equipment;
                    string researchName = string.IsNullOrEmpty(equipment.Tech) ? Loc.T("common.none") : Loc.T(world.Db.Tech(equipment.Tech).Name);
                    DrawSmallCommandButton(ui, bx, by, colW, rowH, Loc.T(equipment.Name), state, nameColor, () => _game.IssueCraft(building.Id, captured.Id),
                        Loc.T("cmd.equip_tip", equipment.Name, equipment.Description, researchName, CostFull(equipment.CostGold, equipment.CostWood, 0), equipment.CraftSeconds), "craft");
                    index++;
                }

                return;
            }

            ui.Text(Loc.T("cmd.no_commands_title"), x + 2f, y, Gold, 1f);
            ui.Text(Loc.T("cmd.no_commands_line"), x + 2f, y + 20f, TextDim, 1f);
            if (building.Def.WorkerSlots > 0)
            {
                ui.Text(Loc.T("cmd.no_commands_workers_1"), x + 2f, y + 40f, TextDim, 1f);
                ui.Text(Loc.T("cmd.no_commands_workers_2"), x + 2f, y + 55f, TextDim, 1f);
            }
            else if (building.Def.IsDropoff)
            {
                ui.Text(Loc.T("cmd.no_commands_dropoff"), x + 2f, y + 40f, TextDim, 1f);
            }
        }

        /// <summary>Draws the F12 event log with clickable positioned entries.</summary>
        /// <param name="ui">The ui batch.</param>
        /// <param name="frame">Per-frame state.</param>
        private void DrawEventLog(UiBatch ui, HudFrame frame)
        {
            int shown = Math.Min(12, _eventLog.Count);
            float width = 430f;
            float height = 34f + Math.Max(1, shown) * 15f;
            float x = 8f;
            float y = TopBarHeight + 8f;
            ui.Panel(x, y, width, height, PanelSolid, PanelBorder, 1f);
            _regions.Add(new Region { X = x, Y = y, W = width, H = height, OnClick = () => { } });
            ui.Text(Loc.T("hud.event_log_title"), x + 8f, y + 5f, Gold, 1f, UiTextAlign.Left, false);
            if (shown == 0)
            {
                ui.Text(Loc.T("hud.event_log_empty"), x + 8f, y + 23f, TextMuted, 1f, UiTextAlign.Left, false);
                return;
            }

            for (int i = 0; i < shown; i++)
            {
                EventLogEntry entry = _eventLog[_eventLog.Count - 1 - i];
                float rowY = y + 22f + i * 15f;
                Color color = entry.Kind == AlertKind.Danger ? Bad : entry.Kind == AlertKind.Warning ? Warn : entry.Kind == AlertKind.Success ? Good : Info;
                string text = entry.Resolve();
                if (text.Length > 68) text = text.Substring(0, 67) + "...";
                ui.Text(text, x + 8f, rowY, color, 1f, UiTextAlign.Left, false);
                if (entry.HasJump)
                {
                    float jumpX = entry.JumpX;
                    float jumpY = entry.JumpY;
                    _regions.Add(new Region { X = x + 2f, Y = rowY - 1f, W = width - 4f, H = 14f, OnClick = () => _game.Camera.MoveTo(jumpX, jumpY) });
                }
            }
        }

        /// <summary>Draws the pause menu with resume, missions, language and exit actions.</summary>
        /// <param name="ui">The ui batch.</param>
        /// <param name="frame">Per-frame state.</param>
        private void DrawPauseMenu(UiBatch ui, HudFrame frame)
        {
            float width = 300f;
            float height = 236f;
            float x = (frame.ViewportWidth - width) * 0.5f;
            float y = MathF.Max(TopBarHeight + 10f, (frame.ViewportHeight - height) * 0.5f);
            ui.Panel(0f, 0f, frame.ViewportWidth, frame.ViewportHeight, DimOverlay, DimOverlay, 1f);
            _regions.Add(new Region { X = 0f, Y = 0f, W = frame.ViewportWidth, H = frame.ViewportHeight, OnClick = () => { } });
            ui.Panel(x, y, width, height, PanelSolid, PanelBorder, 1f);
            ui.Text(Loc.T("hud.pause_menu_title"), x + width * 0.5f, y + 14f, Gold, 1.3f, UiTextAlign.Center, true);
            float bw = width - 40f;
            float bx = x + 20f;
            float by = y + 44f;
            Button(ui, bx, by, bw, 26f, Loc.T("hud.resume_btn"), _game.ResumeFromPauseMenu, Loc.T("tip.pause"), false, true, "play");
            by += 32f;
            Button(ui, bx, by, bw, 26f, Loc.T("hud.missions_btn"), _game.ToggleMissionMenu, Loc.T("tip.missions"), false, true, "missions");
            by += 32f;
            Button(ui, bx, by, bw, 26f, Loc.T("hud.language_btn"), _game.ToggleLanguage, Loc.T("tip.language"), false, true, "language");
            by += 32f;
            Button(ui, bx, by, bw, 26f, Loc.T("hud.exit_btn"), _game.ExitGame, Loc.T("tip.exit"), false, true, "exit");
        }

        /// <summary>Draws the modal mission/faction selection overlay.</summary>
        /// <param name="ui">The ui batch.</param>
        /// <param name="frame">Per-frame state.</param>
        private void DrawMissionMenu(UiBatch ui, HudFrame frame)
        {
            IReadOnlyList<MissionInfo> missions = MissionCatalog.Missions;
            float width = 560f;
            float rowH = 66f;
            float height = 102f + missions.Count * (rowH + 6f);
            float x = (frame.ViewportWidth - width) * 0.5f;
            float y = MathF.Max(TopBarHeight + 10f, (frame.ViewportHeight - height) * 0.5f - 10f);

            ui.Panel(0f, 0f, frame.ViewportWidth, frame.ViewportHeight, DimOverlay, DimOverlay, 1f);
            _regions.Add(new Region { X = 0f, Y = 0f, W = frame.ViewportWidth, H = frame.ViewportHeight, OnClick = _game.CloseMissionMenu });
            ui.Panel(x, y, width, height, PanelSolid, PanelBorder, 1f);
            _regions.Add(new Region { X = x, Y = y, W = width, H = height, OnClick = () => { } });

            ui.Text(Loc.T("hud.mission_select_title"), x + 16f, y + 12f, Gold, 1f, UiTextAlign.Left, false);
            ui.Text(Loc.T("hud.mission_select_hint"), x + 16f, y + 30f, TextDim, 1f, UiTextAlign.Left, false);

            for (int i = 0; i < missions.Count; i++)
            {
                MissionInfo info = missions[i];
                float bx = x + 14f;
                float by = y + 54f + i * (rowH + 6f);
                float bw = width - 28f;
                bool hovered = _pointerX >= bx && _pointerX <= bx + bw && _pointerY >= by && _pointerY <= by + rowH;
                bool current = _game.CurrentMissionId == info.Id;
                ui.Panel(bx, by, bw, rowH, hovered ? ButtonHover : ButtonFill, hovered ? ButtonHoverBorder : (current ? Gold : ButtonBorder), 1f);
                bool completed = _game.Profile.CompletedMissions != null && _game.Profile.CompletedMissions.Contains(info.Id);
                ui.Text(Loc.T(info.Name), bx + 10f, by + 7f, current ? Gold : TextMain, 1.1f, UiTextAlign.Left, false);
                if (completed)
                {
                    int bestStars = _game.BestStarsForMission(info.Id);
                    ui.Text(Loc.T("hud.mission_completed") + " [" + MissionStars.Glyphs(bestStars) + "]", bx + bw - 162f, by + 8f, Good, 1f, UiTextAlign.Left, false);
                }
                int line = 0;
                foreach (string wrapped in Wrap(Loc.T(info.Description), 78))
                {
                    ui.Text(wrapped, bx + 10f, by + 25f + line * 13f, TextDim, 1f, UiTextAlign.Left, false);
                    line++;
                    if (line >= 2) break;
                }

                string missionId = info.Id;
                _regions.Add(new Region { X = bx, Y = by, W = bw, H = rowH, OnClick = () => _game.StartMissionById(missionId) });
            }

            Button(ui, x + width - 130f, y + height - 34f, 116f, 22f, Loc.T("hud.designer_cancel"), _game.CloseMissionMenu, Loc.T("tip.close_missions"), false, true, "back");
        }

        /// <summary>Draws the modal unit designer overlay for choosing a unit loadout and training it.</summary>
        /// <param name="ui">The ui batch.</param>
        /// <param name="frame">Per-frame state.</param>
        /// <param name="world">Current simulation world.</param>
        private void DrawDesigner(UiBatch ui, HudFrame frame, SimWorld world)
        {
            if (world.LocalPlayerId < 0 || !world.Db.TryUnit(_game.DesignerUnitId, out UnitDef def) ||
                !world.TryGetBuilding(_game.DesignerBuildingId, out Building building))
            {
                return;
            }

            PlayerState player = world.Player(world.LocalPlayerId);
            float width = 452f;
            float height = 246f;
            float x = (frame.ViewportWidth - width) * 0.5f;
            float y = MathF.Max(TopBarHeight + 14f, (frame.ViewportHeight - height) * 0.5f - 18f);

            ui.Panel(0f, 0f, frame.ViewportWidth, frame.ViewportHeight, DimOverlay, DimOverlay, 1f);
            _regions.Add(new Region
            {
                X = 0f,
                Y = 0f,
                W = frame.ViewportWidth,
                H = frame.ViewportHeight,
                OnClick = _game.CloseUnitDesigner
            });

            ui.Panel(x, y, width, height, PanelSolid, PanelBorder, 1f);
            _regions.Add(new Region { X = x, Y = y, W = width, H = height, OnClick = () => { } });

            ui.Text(Loc.T("hud.designer_title", def.Name), x + 14f, y + 10f, Gold, 1f, UiTextAlign.Left, false);
            int hintLine = 0;
            foreach (string line in Wrap(Loc.T("hud.designer_hint"), 66))
            {
                ui.Text(line, x + 14f, y + 27f + hintLine * 12f, TextDim, 1f, UiTextAlign.Left, false);
                hintLine++;
            }

            float rowY = y + 64f;
            if (def.CanEquipWeapons)
            {
                DrawDesignerRow(ui, world, player, "primary", Loc.T("equip.primary"), _game.DesignerLoadout.Primary, x + 14f, rowY, width - 28f);
                rowY += 30f;
                DrawDesignerRow(ui, world, player, "secondary", Loc.T("equip.secondary"), _game.DesignerLoadout.Secondary, x + 14f, rowY, width - 28f);
                rowY += 30f;
            }

            if (def.CanEquipShield)
            {
                DrawDesignerRow(ui, world, player, "shield", Loc.T("equip.shield"), _game.DesignerLoadout.Shield, x + 14f, rowY, width - 28f);
                rowY += 30f;
            }

            UnitTrainPlan plan = UnitDesigner.Plan(world.Db, player, def, building.Def, _game.DesignerLoadout, true);
            float summaryY = y + height - 66f;
            if (plan.IsValid)
            {
                bool affordable = world.CanAfford(player, plan.Gold, plan.Wood, plan.Food);
                ui.Text(Loc.T("hud.designer_cost", CostFull(plan.Gold, plan.Wood, plan.Food), plan.Seconds), x + 14f, summaryY, affordable ? Good : Bad, 1f, UiTextAlign.Left, false);
            }
            else
            {
                ui.Text(Loc.T(plan.ErrorKey), x + 14f, summaryY, Bad, 1f, UiTextAlign.Left, false);
            }

            bool canTrain = plan.IsValid && world.CanAfford(player, plan.Gold, plan.Wood, plan.Food);
            Button(ui, x + 14f, y + height - 38f, 150f, 24f, Loc.T("hud.designer_train"), _game.ConfirmUnitDesign, Loc.T("cmd.train_tip", def.Name, def.Description, plan.IsValid ? CostFull(plan.Gold, plan.Wood, plan.Food) : Loc.T("common.none"), plan.Seconds), false, canTrain, "train");
            Button(ui, x + width - 130f, y + height - 38f, 116f, 24f, Loc.T("hud.designer_cancel"), _game.CloseUnitDesigner, Loc.T("tip.cancel", Loc.T("hud.designer_cancel")), false, true, "back");
        }

        /// <summary>Draws one equipment slot row of the unit designer with previous/next buttons.</summary>
        private void DrawDesignerRow(UiBatch ui, SimWorld world, PlayerState player, string slot, string label, string currentId, float x, float y, float width)
        {
            ui.Text(label, x, y + 5f, TextMain, 1f, UiTextAlign.Left, false);
            float leftX = x + 92f;
            Button(ui, leftX, y, 24f, 22f, "<", () => _game.CycleDesignerSlot(slot, -1), Loc.T("tip.equip_prev"), false, true, "arrow_left");
            Button(ui, x + width - 24f, y, 24f, 22f, ">", () => _game.CycleDesignerSlot(slot, 1), Loc.T("tip.equip_next"), false, true, "arrow_right");

            float boxX = leftX + 28f;
            int stock = player.LootStockOf(currentId);
            EquipmentDef sellDef = null;
            bool sellable = stock > 0 && !string.IsNullOrEmpty(currentId) && world.Db.TryEquipment(currentId, out sellDef);
            float boxW = width - 92f - 56f - (sellable ? 52f : 0f);
            ui.Panel(boxX, y, boxW, 22f, ButtonFill, ButtonBorder, 1f);
            string name = string.IsNullOrEmpty(currentId) ? Loc.T("hud.designer_empty") : EquipmentLabel(world, currentId);
            string stockText = stock > 0 ? " | " + Loc.T("hud.designer_stock", stock) : string.Empty;
            ui.Text(name + stockText, boxX + 6f, y + 5f, stock > 0 ? Good : TextMain, 1f, UiTextAlign.Left, false);
            if (sellable)
            {
                int sellGold = UnitDesigner.SellValue(sellDef);
                string itemId = currentId;
                Button(ui, x + width - 100f, y, 21f, 22f, "x1", () => _game.SellLoot(itemId, 1), Loc.T("tip.sell_loot", sellDef.Name, sellGold), false, true, "sell");
                if (stock >= 5)
                {
                    Button(ui, x + width - 76f, y, 21f, 22f, "x5", () => _game.SellLoot(itemId, 5), Loc.T("tip.sell_loot", sellDef.Name, sellGold * 5), false, true, "sell");
                }
            }
        }

        /// <summary>
        /// Draws the small command button using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="title">The title</param>
        /// <param name="subtitle">The subtitle</param>
        /// <param name="subtitleColor">The subtitle color</param>
        /// <param name="onClick">The on click</param>
        /// <param name="tooltip">The tooltip</param>
        private void DrawSmallCommandButton(UiBatch ui, float x, float y, float w, float h, string title, string subtitle, Color subtitleColor, Action onClick, string tooltip, string cursorIcon = null)
        {
            bool hovered = _pointerX >= x && _pointerX <= x + w && _pointerY >= y && _pointerY <= y + h;
            ui.Panel(x, y, w, h, hovered ? ButtonHover : ButtonFill, hovered ? ButtonHoverBorder : ButtonBorder, 1f);
            ui.Text(UiTheme.FitTextExact(title, w - 8f, 1f), x + 4f, y + 1f, TextMain, 1f, UiTextAlign.Left, false);
            ui.Text(UiTheme.FitTextExact(subtitle, w - 8f, 1f), x + 4f, y + 13f, subtitleColor, 1f, UiTextAlign.Left, false);
            _regions.Add(new Region { X = x, Y = y, W = w, H = h, Tooltip = tooltip, CursorIcon = cursorIcon, OnClick = onClick });
        }

        /// <summary>
        /// Ises the queued using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="playerId">The player id</param>
        /// <param name="kind">The kind</param>
        /// <param name="defId">The def id</param>
        /// <returns>The bool</returns>
        private static bool IsQueued(SimWorld world, int playerId, QueueKind kind, string defId)
        {
            foreach (Building building in world.Buildings)
            {
                if (building.OwnerId != playerId || building.IsDead) continue;
                foreach (QueueItem item in building.Queue)
                {
                    if (item.Kind == kind && item.DefId == defId)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // ----------------------------------------------------------------------
        // Overlays: tooltip, debug, help, end
        // ----------------------------------------------------------------------

        /// <summary>
        /// Draws the tooltip using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawTooltip(UiBatch ui, HudFrame frame)
        {
            if (!frame.HasPointer)
            {
                return;
            }

            Region hovered = null;
            for (int i = _regions.Count - 1; i >= 0; i--)
            {
                Region region = _regions[i];
                if (_pointerX >= region.X && _pointerX <= region.X + region.W && _pointerY >= region.Y && _pointerY <= region.Y + region.H)
                {
                    if (!string.IsNullOrEmpty(region.Tooltip))
                    {
                        hovered = region;
                    }

                    break;
                }
            }

            if (hovered == null)
            {
                return;
            }

            List<string> lines = new List<string>();
            foreach (string raw in hovered.Tooltip.Split('\n'))
            {
                lines.AddRange(Wrap(raw, 42));
            }

            int widest = 0;
            foreach (string line in lines)
            {
                if (line.Length > widest) widest = line.Length;
            }

            float boxW = widest * BitmapFont.Advance + 22f;
            float boxH = lines.Count * 14f + 14f;
            float margin = 6f;
            float bx = _pointerX + 14f;
            float by = _pointerY + 16f;
            if (bx + boxW > frame.ViewportWidth - margin) bx = _pointerX - boxW - 8f;
            if (by + boxH > frame.ViewportHeight - margin) by = _pointerY - boxH - 8f;
            bx = Math.Clamp(bx, margin, MathF.Max(margin, frame.ViewportWidth - margin - boxW));
            by = Math.Clamp(by, margin, MathF.Max(margin, frame.ViewportHeight - margin - boxH));
            // Opaque tooltip so battlefield and UI underneath never bleed through the text.
            ui.Rect(bx + 3f, by + 4f, boxW, boxH, new Color(0, 0, 0, 165));
            ui.Panel(bx, by, boxW, boxH, new Color(6, 8, 11, 255), new Color(205, 163, 92, 255), 1f);
            ui.Rect(bx + 3f, by + 3f, boxW - 6f, 1f, new Color(232, 198, 128, 110));
            for (int i = 0; i < lines.Count; i++)
            {
                ui.Text(lines[i], bx + 10f, by + 7f + i * 14f, i == 0 ? new Color(246, 238, 216, 255) : new Color(220, 212, 194, 255), 1f, UiTextAlign.Left, false);
            }
        }

        /// <summary>
        /// Draws the debug using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawDebug(UiBatch ui, HudFrame frame)
        {
            if (!frame.DebugVisible)
            {
                return;
            }

            string[] lines = frame.DebugText.Split('\n');
            float width = 0f;
            foreach (string line in lines)
            {
                width = MathF.Max(width, line.Length * BitmapFont.Advance + 18f);
            }

            float x = 8f;
            float y = frame.ViewportHeight - BottomBarHeight - lines.Length * 14f - 18f;
            ui.Panel(x, y, width, lines.Length * 14f + 8f, new Color(8, 12, 18, 255), new Color(205, 163, 92, 255), 1f);
            for (int i = 0; i < lines.Length; i++)
            {
                ui.Text(lines[i], x + 7f, y + 4f + i * 14f, new Color(180, 232, 200, 255), 1f, UiTextAlign.Left, false);
            }
        }

        /// <summary>
        /// Draws the help using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        private void DrawHelp(UiBatch ui, HudFrame frame)
        {
            float width = 560f;
            float x = (frame.ViewportWidth - width) * 0.5f;
            float y = TopBarHeight + 12f;
            string[] lines =
            {
                Loc.T("help.title"),
                Loc.T("help.l1"),
                Loc.T("help.l2"),
                Loc.T("help.l3"),
                Loc.T("help.l4"),
                Loc.T("help.l5"),
                Loc.T("help.l6"),
                Loc.T("help.l7"),
                Loc.T("help.l8"),
                Loc.T("help.l9"),
                Loc.T("help.l10"),
                Loc.T("help.l11"),
                Loc.T("help.l12"),
                Loc.T("help.l13"),
                "",
                Loc.T("help.tips_title"),
                "| " + Loc.T("help.tip1"),
                "| " + Loc.T("help.tip2"),
                "| " + Loc.T("help.tip3"),
                "| " + Loc.T("help.tip4"),
                "| " + Loc.T("help.tip5"),
                "| " + Loc.T("help.tip6"),
                "| " + Loc.T("help.tip7")
            };
            float height = lines.Length * 14f + 12f;
            ui.Panel(x, y, width, height, PanelSolid, PanelBorder, 1f);
            for (int i = 0; i < lines.Length; i++)
            {
                bool header = i == 0 || (i == 15 && lines.Length > 15);
                ui.Text(lines[i], x + 10f, y + 7f + i * 14f, header ? Gold : TextMain, 1f, UiTextAlign.Left, false);
            }

            // Clicking anywhere outside the help panel (or on the top bar) closes the help overlay.
            _regions.Add(new Region { X = 0f, Y = 0f, W = frame.ViewportWidth, H = frame.ViewportHeight, OnClick = _game.ToggleHelp });
        }

        /// <summary>
        /// Draws the end overlay using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="frame">The frame</param>
        /// <param name="world">The world</param>
        private void DrawEndOverlay(UiBatch ui, HudFrame frame, SimWorld world)
        {
            ui.Rect(0f, 0f, frame.ViewportWidth, frame.ViewportHeight, DimOverlay);
            _regions.Add(new Region { X = 0f, Y = 0f, W = frame.ViewportWidth, H = frame.ViewportHeight, OnClick = () => { } });
            float width = 520f;
            float height = 250f;
            float x = (frame.ViewportWidth - width) * 0.5f;
            float y = (frame.ViewportHeight - height) * 0.5f - 20f;
            bool victory = world.LocalVictory;
            ui.Panel(x, y, width, height, new Color(18, 22, 28, 255), victory ? Gold : Bad, 2f);
            ui.Text(Loc.T(victory ? "end.victory" : "end.defeat"), frame.ViewportWidth * 0.5f, y + 18f, victory ? Gold : Bad, 3f, UiTextAlign.Center, true);
            string reason = Loc.T(victory ? "end.victory_reason" : "end.defeat_reason");
            string[] lines = Wrap(reason, 74).ToArray();
            for (int i = 0; i < lines.Length; i++)
            {
                ui.Text(lines[i], frame.ViewportWidth * 0.5f, y + 82f + i * 15f, TextMain, 1f, UiTextAlign.Center, false);
            }

            int stars = !_game.CurrentIsSkirmish && MissionCatalog.Find(_game.CurrentMissionId) != null ? world.Mission.Stars : 0;
            ui.Text(Loc.T("end.stars_value", stars, MissionStars.Max) + "   [" + MissionStars.Glyphs(stars) + "]", frame.ViewportWidth * 0.5f, y + 114f, Gold, 1.05f, UiTextAlign.Center, true);
            ui.Text(Loc.T("end.mission_time", FormatTime(world.Time)), frame.ViewportWidth * 0.5f, y + 138f, TextDim, 1f, UiTextAlign.Center, false);
            ui.Text(Loc.T("end.restart_hint"), frame.ViewportWidth * 0.5f, y + 158f, TextMuted, 1f, UiTextAlign.Center, false);
            float bw = 180f;
            float bx = frame.ViewportWidth * 0.5f - bw * 0.5f;
            Button(ui, bx, y + 198f, bw, 28f, Loc.T("end.play_again"), _game.RestartMission, Loc.T("tip.play_again"), false, true, "play");
        }

        // ----------------------------------------------------------------------
        // Widgets & formatting
        // ----------------------------------------------------------------------

        /// <summary>
        /// Buttons the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="label">The label</param>
        /// <param name="onClick">The on click</param>
        /// <param name="tooltip">The tooltip</param>
        /// <param name="active">The active</param>
        /// <param name="enabled">The enabled</param>
        /// <returns>The hovered</returns>
        private bool Button(UiBatch ui, float x, float y, float w, float h, string label, Action onClick, string tooltip, bool active = false, bool enabled = true, string cursorIcon = null)
        {
            bool hovered = _pointerX >= x && _pointerX <= x + w && _pointerY >= y && _pointerY <= y + h;
            Color fill = active ? ButtonActive : (hovered && enabled ? ButtonHover : ButtonFill);
            Color border = active ? Gold : (hovered && enabled ? ButtonHoverBorder : ButtonBorder);
            Color text = !enabled ? TextMuted : (active ? Gold : TextMain);
            ui.Panel(x, y, w, h, fill, border, 1f);
            ui.Text(label, x + w * 0.5f, y + (h - 13f) * 0.5f, text, 1f, UiTextAlign.Center, false);
            if (enabled)
            {
                _regions.Add(new Region { X = x, Y = y, W = w, H = h, Tooltip = tooltip, CursorIcon = cursorIcon, OnClick = onClick });
            }

            return hovered;
        }

        /// <summary>
        /// Wraps the text
        /// </summary>
        /// <param name="text">The text</param>
        /// <param name="maxChars">The max chars</param>
        /// <returns>An enumerable of string</returns>
        internal static IEnumerable<string> Wrap(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text))
            {
                yield break;
            }

            if (maxChars < 8)
            {
                maxChars = 8;
            }

            string[] paragraphs = text.Split('\n');
            foreach (string paragraph in paragraphs)
            {
                if (paragraph.Length <= maxChars)
                {
                    yield return paragraph;
                    continue;
                }

                StringBuilder line = new StringBuilder();
                foreach (string word in paragraph.Split(' '))
                {
                    string remaining = word;
                    while (remaining.Length > maxChars)
                    {
                        if (line.Length > 0)
                        {
                            yield return line.ToString();
                            line.Clear();
                        }

                        yield return remaining.Substring(0, maxChars);
                        remaining = remaining.Substring(maxChars);
                    }

                    if (line.Length > 0 && line.Length + 1 + remaining.Length > maxChars)
                    {
                        yield return line.ToString();
                        line.Clear();
                    }

                    if (line.Length > 0)
                    {
                        line.Append(' ');
                    }

                    line.Append(remaining);
                }

                if (line.Length > 0)
                {
                    yield return line.ToString();
                }
            }
        }

        /// <summary>
        /// Units the unlock requirement using the specified unit id
        /// </summary>
        /// <param name="unitId">The unit id</param>
        /// <returns>The string</returns>
        private static string UnitUnlockRequirement(string unitId)
        {
            CampaignRewardInfo reward = CampaignRewardCatalog.ForUnit(unitId);
            if (reward == null)
            {
                return string.Empty;
            }

            if (CampaignRewardCatalog.IsUniqueUnit(unitId))
            {
                return Loc.T("campaign.reward_unique_requirement");
            }

            CampaignRewardInfo campaign = CampaignRewardCatalog.ForCampaign(reward.CampaignIndex);
            return campaign != null ? Loc.T("campaign.reward_requirement", Loc.T(campaign.Name)) : string.Empty;
        }

        /// <summary>
        /// Formats the time using the specified seconds
        /// </summary>
        /// <param name="seconds">The seconds</param>
        /// <returns>The string</returns>
        private static string FormatTime(float seconds)
        {
            int total = (int) MathF.Max(0f, seconds);
            return $"{total / 60:00}:{total % 60:00}";
        }

        /// <summary>
        /// Sames the color using the specified a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <returns>The bool</returns>
        private static bool SameColor(Color a, Color b) => a.R == b.R && a.G == b.G && a.B == b.B && a.A == b.A;

        /// <summary>
        /// Damages the type name using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
        private static string DamageTypeName(string type) => Loc.T(type == "slash" ? "damage.slash" : type == "blunt" ? "damage.blunt" : "damage.pierce");

        /// <summary>
        /// Armors the type name using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <returns>The string</returns>
        private static string ArmorTypeName(string type) => Loc.T(type == "heavy" ? "armor.heavy" : type == "medium" ? "armor.medium" : "armor.light");

        /// <summary>
        /// Stances the name using the specified stance
        /// </summary>
        /// <param name="stance">The stance</param>
        /// <returns>The string</returns>
        private static string StanceName(Stance stance) => Loc.T(stance == Stance.Aggressive ? "stance.aggressive" : stance == Stance.Defensive ? "stance.defensive" : stance == Stance.HoldGround ? "stance.hold" : "stance.passive");

        /// <summary>
        /// Formations the name using the specified formation
        /// </summary>
        /// <param name="formation">The formation</param>
        /// <returns>The string</returns>
        private static string FormationName(Formation formation) => Loc.T(formation == Formation.Line ? "formation.line" : formation == Formation.Column ? "formation.column" : "formation.free");

        /// <summary>
        /// States the name using the specified unit
        /// </summary>
        /// <param name="unit">The unit</param>
        /// <returns>The string</returns>
        private static string StateName(Unit unit)
        {
            switch (unit.State)
            {
                case UnitState.Moving: return Loc.T("state.moving");
                case UnitState.Attacking: return Loc.T("state.attacking");
                case UnitState.Gathering: return Loc.T("state.gathering");
                case UnitState.Building: return Loc.T("state.building");
                case UnitState.Working: return Loc.T("state.working");
                case UnitState.Salvaging: return Loc.T("state.salvaging");
                case UnitState.Retraining: return Loc.T("state.retraining");
                case UnitState.Idle: return Loc.T("state.idle");
                default: return Loc.T("state.idle");
            }
        }

        /// <summary>
        /// Equipments the label using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="equipmentId">The equipment id</param>
        /// <returns>The string</returns>
        private static string EquipmentLabel(SimWorld world, string equipmentId)
        {
            if (string.IsNullOrEmpty(equipmentId))
            {
                return Loc.T("common.none");
            }

            return world.Db.TryEquipment(equipmentId, out EquipmentDef def) ? Loc.T(def.Name) : equipmentId;
        }

        /// <summary>
        /// Queues the name using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="item">The item</param>
        /// <returns>The string</returns>
        private static string QueueName(SimWorld world, QueueItem item)
        {
            if (item.Kind == QueueKind.Unit && world.Db.TryUnit(item.DefId, out UnitDef unit)) return Loc.T(unit.Name);
            if (item.Kind == QueueKind.Tech && world.Db.TryTech(item.DefId, out TechDef tech)) return Loc.T(tech.Name);
            if (item.Kind == QueueKind.Craft && world.Db.TryEquipment(item.DefId, out EquipmentDef equipment)) return Loc.T(equipment.Name);
            return item.DefId;
        }

        /// <summary>
        /// Costs the full using the specified gold
        /// </summary>
        /// <param name="gold">The gold</param>
        /// <param name="wood">The wood</param>
        /// <param name="food">The food</param>
        /// <returns>The string</returns>
        private static string CostFull(int gold, int wood, int food)
        {
            List<string> parts = new List<string>();
            if (gold > 0) parts.Add(Loc.T("cost.gold", gold));
            if (wood > 0) parts.Add(Loc.T("cost.wood", wood));
            if (food > 0) parts.Add(Loc.T("cost.food", food));
            return parts.Count == 0 ? Loc.T("cost.free") : string.Join(", ", parts);
        }

        /// <summary>
        /// Costs the short using the specified gold
        /// </summary>
        /// <param name="gold">The gold</param>
        /// <param name="wood">The wood</param>
        /// <param name="food">The food</param>
        /// <returns>The string</returns>
        private static string CostShort(int gold, int wood, int food)
        {
            List<string> parts = new List<string>();
            if (gold > 0) parts.Add(Loc.T("cost.gold_short", gold));
            if (wood > 0) parts.Add(Loc.T("cost.wood_short", wood));
            if (food > 0) parts.Add(Loc.T("cost.food_short", food));
            return parts.Count == 0 ? Loc.T("cost.free") : string.Join(" ", parts);
        }

        /// <summary>Compact names for build palette buttons.</summary>
        public static string ShortBuildingName(string defId, LocalizedText fallback)
        {
            string key = "short." + defId;
            if (Loc.HasKey(key))
            {
                return Loc.T(key);
            }

            string name = Loc.T(fallback);
            return name.Length > 13 ? name.Substring(0, 13) : name;
        }

        /// <summary>Clickable HUD region built every frame.</summary>
        private sealed class Region
        {
            /// <summary>
            /// The 
            /// </summary>
            public float X;
            /// <summary>
            /// The 
            /// </summary>
            public float Y;
            /// <summary>
            /// The 
            /// </summary>
            public float W;
            /// <summary>
            /// The 
            /// </summary>
            public float H;
            /// <summary>
            /// The tooltip
            /// </summary>
            public string Tooltip;
            /// <summary>Contextual cursor icon shown while hovering this region, or null for the pointer arrow.</summary>
            public string CursorIcon;
            /// <summary>
            /// The on click
            /// </summary>
            public Action OnClick;
        }

        /// <summary>Transient HUD alert.</summary>
        private sealed class Notification
        {
            /// <summary>
            /// The text
            /// </summary>
            public Func<string> Resolve;
            /// <summary>
            /// The kind
            /// </summary>
            public AlertKind Kind;
            /// <summary>
            /// The time left
            /// </summary>
            public float TimeLeft;
            /// <summary>True when clicking the notification jumps the camera to a world position.</summary>
            public bool HasJump;
            /// <summary>Jump target X in simulation tiles.</summary>
            public float JumpX;
            /// <summary>Jump target Y in simulation tiles.</summary>
            public float JumpY;
        }

        /// <summary>
        /// The minimap terrain run
        /// </summary>
        private struct MinimapTerrainRun
        {
            /// <summary>
            /// The row
            /// </summary>
            public int Row;
            /// <summary>
            /// The start
            /// </summary>
            public int Start;
            /// <summary>
            /// The end
            /// </summary>
            public int End;
            /// <summary>
            /// The terrain
            /// </summary>
            public char Terrain;
        }

        /// <summary>
        /// The minimap fog run
        /// </summary>
        private struct MinimapFogRun
        {
            /// <summary>
            /// The row
            /// </summary>
            public int Row;
            /// <summary>
            /// The start
            /// </summary>
            public int Start;
            /// <summary>
            /// The end
            /// </summary>
            public int End;
            /// <summary>
            /// The state
            /// </summary>
            public VisibilityState State;
        }

        /// <summary>Transient minimap ping marking a recent positioned alert.</summary>
        private sealed class MinimapPing
        {
            /// <summary>
            /// The 
            /// </summary>
            public float X;
            /// <summary>
            /// The 
            /// </summary>
            public float Y;
            /// <summary>
            /// The color
            /// </summary>
            public Color Color;
            /// <summary>
            /// The time left
            /// </summary>
            public float TimeLeft;
        }

        /// <summary>Entry of the F12 event history.</summary>
        private sealed class EventLogEntry
        {
            /// <summary>
            /// The resolve
            /// </summary>
            public Func<string> Resolve;
            /// <summary>
            /// The kind
            /// </summary>
            public AlertKind Kind;
            /// <summary>
            /// The has jump
            /// </summary>
            public bool HasJump;
            /// <summary>
            /// The jump
            /// </summary>
            public float JumpX;
            /// <summary>
            /// The jump
            /// </summary>
            public float JumpY;
        }

        /// <summary>Transient world-space marker showing the last issued order destination.</summary>
        private sealed class OrderMarker
        {
            /// <summary>
            /// The 
            /// </summary>
            public float X;
            /// <summary>
            /// The 
            /// </summary>
            public float Y;
            /// <summary>
            /// The kind
            /// </summary>
            public int Kind;
            /// <summary>
            /// The time left
            /// </summary>
            public float TimeLeft;
            /// <summary>
            /// The duration
            /// </summary>
            public float Duration;
        }
    }
}
