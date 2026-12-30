// --------------------------------------------------------------------------
//  File:CircuitDirector.Editor.cs
//  Alis: CIRCUIT MASTER - editor canvas, camera, direct interactions and component rendering
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.CircuitMaster
{
    /// <summary>
    /// The circuit director class
    /// </summary>
    public sealed partial class CircuitDirector
    {
        /// <summary>
        /// The canvas left
        /// </summary>
        private const float CanvasWidth = CanvasRight - CanvasLeft;
        /// <summary>
        /// The canvas top
        /// </summary>
        private const float CanvasHeight = CanvasBottom - CanvasTop;

        /// <summary>
        /// Draws the editor using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawEditor(UiBatch ui)
        {
            if (_needsFit) { FitView(); _needsFit = false; }
            bool modal = _game.LastEvaluation != null;
            _blockUiInput = modal;
            if (!modal) { UpdateEditorHover(); HandleCanvasInput(); }
            DrawTopBar(ui);
            DrawCanvas(ui);
            DrawLeftPanel(ui);
            DrawRightPanel(ui);
            DrawBottomPanel(ui);
            if (modal)
            {
                _blockUiInput = false;
                DrawEvaluationModal(ui);
            }
            else
            {
                _blockUiInput = false;
                DrawTutorialAndChallengeOverlay(ui);
                if (_game.StatusTimer > 0f && !string.IsNullOrEmpty(_game.StatusMessage)) DrawStatusToast(ui);
            }
        }

        /// <summary>
        /// Updates the editor hover
        /// </summary>
        private void UpdateEditorHover()
        {
            _hoverTerminalId = string.Empty;
            _hoverComponentId = string.Empty;
            _hoverWireId = string.Empty;
            if (!_mouseValid || !InCanvas(_mouseX, _mouseY)) return;
            float wx = ScreenToWorldX(_mouseX), wy = ScreenToWorldY(_mouseY);
            _hoverTerminalId = HitTestTerminal(wx, wy);
            if (string.IsNullOrEmpty(_hoverTerminalId)) _hoverComponentId = HitTestComponent(wx, wy);
            if (string.IsNullOrEmpty(_hoverTerminalId) && string.IsNullOrEmpty(_hoverComponentId)) _hoverWireId = HitTestWire(wx, wy);
        }

        /// <summary>
        /// Hits the test terminal using the specified world x
        /// </summary>
        /// <param name="worldX">The world</param>
        /// <param name="worldY">The world</param>
        /// <returns>The best</returns>
        private string HitTestTerminal(float worldX, float worldY)
        {
            float threshold = 12f / _zoom;
            string best = string.Empty;
            float bestDist = threshold;
            foreach (CircuitComponent c in _game.CurrentComponents)
            {
                foreach (TerminalDefinition t in c.Terminals)
                {
                    CircuitGeometry.TerminalWorldPosition(c, t, out float tx, out float ty);
                    float dx = tx - worldX, dy = ty - worldY;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d < bestDist) { bestDist = d; best = t.Id; }
                }
            }
            return best;
        }

        /// <summary>
        /// Hits the test component using the specified world x
        /// </summary>
        /// <param name="worldX">The world</param>
        /// <param name="worldY">The world</param>
        /// <returns>The string</returns>
        private string HitTestComponent(float worldX, float worldY)
        {
            IList<CircuitComponent> comps = _game.CurrentComponents;
            for (int i = comps.Count - 1; i >= 0; i--)
            {
                if (CircuitGeometry.ContainsPoint(comps[i], worldX, worldY)) return comps[i].Id;
            }
            return string.Empty;
        }

        /// <summary>
        /// Hits the test wire using the specified world x
        /// </summary>
        /// <param name="worldX">The world</param>
        /// <param name="worldY">The world</param>
        /// <returns>The best</returns>
        private string HitTestWire(float worldX, float worldY)
        {
            float threshold = 7f / _zoom;
            string best = string.Empty;
            float bestDist = threshold;
            foreach (CircuitWire wire in _game.CurrentWires)
            {
                if (!_game.TryFindActiveTerminal(wire.FromTerminalId, out CircuitComponent fromComp, out TerminalDefinition fromTerm)) continue;
                if (!_game.TryFindActiveTerminal(wire.ToTerminalId, out CircuitComponent toComp, out TerminalDefinition toTerm)) continue;
                CircuitGeometry.TerminalWorldPosition(fromComp, fromTerm, out float x1, out float y1);
                CircuitGeometry.TerminalWorldPosition(toComp, toTerm, out float x2, out float y2);
                List<WirePoint> route = CircuitGeometry.BuildOrthogonalRoute(x1, y1, wire.Waypoints, x2, y2);
                for (int i = 0; i + 1 < route.Count; i++)
                {
                    float d = DistanceToSegment(worldX, worldY, route[i].X, route[i].Y, route[i + 1].X, route[i + 1].Y);
                    if (d < bestDist) { bestDist = d; best = wire.Id; }
                }
            }
            return best;
        }

        /// <summary>
        /// Distances the to segment using the specified px
        /// </summary>
        /// <param name="px">The px</param>
        /// <param name="py">The py</param>
        /// <param name="x1">The </param>
        /// <param name="y1">The </param>
        /// <param name="x2">The </param>
        /// <param name="y2">The </param>
        /// <returns>The float</returns>
        private static float DistanceToSegment(float px, float py, float x1, float y1, float x2, float y2)
        {
            float vx = x2 - x1, vy = y2 - y1;
            float len2 = vx * vx + vy * vy;
            if (len2 < 0.0001f) return (float)Math.Sqrt((px - x1) * (px - x1) + (py - y1) * (py - y1));
            float t = Math.Max(0f, Math.Min(1f, ((px - x1) * vx + (py - y1) * vy) / len2));
            float cx = x1 + vx * t, cy = y1 + vy * t;
            return (float)Math.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
        }

        /// <summary>
        /// Handles the canvas input
        /// </summary>
        private void HandleCanvasInput()
        {
            bool shift = Context != null && Context.Modifiers.HasFlag(KeyModifiers.Shift);
            bool inside = InCanvas(_mouseX, _mouseY);
            if (inside && Math.Abs(_wheel) > 0.01f) { ZoomAtPointer(_wheel > 0 ? 1.12f : 1f / 1.12f); _wheel = 0f; }

            // Active pan.
            if (_panningCanvas)
            {
                if (_middleDown || (_game.Tool == EditorTool.Pan && _leftDown))
                {
                    float dx = _mouseX - _panLastMouseX, dy = _mouseY - _panLastMouseY;
                    _camX -= dx / _zoom; _camY -= dy / _zoom;
                    _panLastMouseX = _mouseX; _panLastMouseY = _mouseY;
                    return;
                }
                _panningCanvas = false;
            }
            if (inside && ((_middleDown && !_panningCanvas) || (_game.Tool == EditorTool.Pan && _leftPressed)))
            {
                _panningCanvas = true; _panLastMouseX = _mouseX; _panLastMouseY = _mouseY;
                if (_leftPressed) _leftPressed = false;
                return;
            }

            if (_rightPressed)
            {
                if (_placing) { _placing = false; _placementKey = string.Empty; _placementSubcircuitId = string.Empty; }
                else if (!string.IsNullOrEmpty(_wireStartTerminal)) CancelWire();
                else _game.ClearSelection();
                _rightPressed = false;
                Sfx("sfx_click.wav");
                return;
            }

            if (_libraryDragCandidate && _leftReleased)
            {
                if (inside) PlaceCurrentPlacement();
                _libraryDragCandidate = false; _libraryDragKey = string.Empty;
                return;
            }

            // Ongoing component drag.
            if (_draggingComponents)
            {
                float wx = ScreenToWorldX(_mouseX), wy = ScreenToWorldY(_mouseY);
                float dx = wx - _dragLastWorldX, dy = wy - _dragLastWorldY;
                if (_leftDown)
                {
                    _game.MoveSelected(dx, dy, false);
                    _dragLastWorldX = wx; _dragLastWorldY = wy;
                }
                if (_leftReleased)
                {
                    _draggingComponents = false; _dragCandidate = false;
                    _game.NotifyEditorChanged();
                    Sfx("sfx_place.wav");
                    _leftReleased = false;
                    return;
                }
                return;
            }

            if (_dragCandidate && !_draggingComponents)
            {
                float moved = Math.Abs(_mouseX - _dragStartMouseX) + Math.Abs(_mouseY - _dragStartMouseY);
                if (_leftDown && moved > 5f)
                {
                    _draggingComponents = true;
                    _game.PushUndo("Move components");
                    _dragLastWorldX = ScreenToWorldX(_mouseX);
                    _dragLastWorldY = ScreenToWorldY(_mouseY);
                    return;
                }
                if (_leftReleased)
                {
                    CircuitComponent clicked = _game.FindActiveComponent(_dragComponentId);
                    _dragCandidate = false;
                    _leftReleased = false;
                    if (clicked != null) OnComponentClicked(clicked);
                    return;
                }
            }

            if (_marqueeActive && _leftReleased)
            {
                SelectInMarquee(shift);
                _marqueeActive = false;
                _leftReleased = false;
                return;
            }

            if (_wirePressActive && _leftReleased)
            {
                _wirePressActive = false;
                if (_wireDragMoved)
                {
                    if (!string.IsNullOrEmpty(_hoverTerminalId) && !string.Equals(_hoverTerminalId, _wireStartTerminal, StringComparison.OrdinalIgnoreCase))
                    {
                        TryFinishWire(_hoverTerminalId);
                    }
                    else
                    {
                        CancelWire();
                    }
                }
                _leftReleased = false;
                return;
            }
            if (_wirePressActive && _leftDown && !_wireDragMoved)
            {
                if (Math.Abs(_mouseX - _wirePressMouseX) + Math.Abs(_mouseY - _wirePressMouseY) > 6f) _wireDragMoved = true;
            }

            if (_placing)
            {
                if (inside && _leftPressed)
                {
                    PlaceCurrentPlacement();
                    _leftPressed = false;
                    return;
                }
                if (_game.Tool == EditorTool.Pan) return;
            }

            // Active click-click wire creation.
            if (!string.IsNullOrEmpty(_wireStartTerminal))
            {
                if (_leftPressed)
                {
                    _leftPressed = false;
                    if (!string.IsNullOrEmpty(_hoverTerminalId))
                    {
                        if (string.Equals(_hoverTerminalId, _wireStartTerminal, StringComparison.OrdinalIgnoreCase)) CancelWire();
                        else TryFinishWire(_hoverTerminalId);
                    }
                    else if (inside)
                    {
                        if (_wireWaypoints.Count < 10)
                            _wireWaypoints.Add(new WirePoint(Snap(ScreenToWorldX(_mouseX)), Snap(ScreenToWorldY(_mouseY))));
                        Sfx("sfx_wire.wav");
                    }
                    return;
                }
                return;
            }

            if (!inside || !_leftPressed || _game.SubcircuitReadOnly) return;
            _leftPressed = false;
            float wxp = ScreenToWorldX(_mouseX), wyp = ScreenToWorldY(_mouseY);
            if (!string.IsNullOrEmpty(_hoverTerminalId))
            {
                if (_game.Tool == EditorTool.Wire || _game.Tool == EditorTool.Select || _game.Tool == EditorTool.Delete)
                {
                    _game.ProbeTerminalId = _hoverTerminalId;
                    _wireStartTerminal = _hoverTerminalId;
                    _wirePressActive = true;
                    _wireDragMoved = false;
                    _wirePressMouseX = _mouseX; _wirePressMouseY = _mouseY;
                    _wireWaypoints.Clear();
                    Sfx("sfx_wire.wav");
                    if (_hoverTerminalId != _lastClickedComponent) { }
                    return;
                }
            }
            if (!string.IsNullOrEmpty(_hoverComponentId))
            {
                CircuitComponent comp = _game.FindActiveComponent(_hoverComponentId);
                if (comp == null) return;
                if (_game.Tool == EditorTool.Delete)
                {
                    _game.SelectComponent(comp.Id);
                    _game.DeleteSelected();
                    Sfx("sfx_click.wav");
                    return;
                }
                bool nowDouble = comp.Id == _lastClickedComponent && _time - _lastClickTime < 0.35f;
                _lastClickedComponent = comp.Id;
                _lastClickTime = _time;
                if (nowDouble && comp.Kind == ComponentKind.CustomSubcircuit)
                {
                    _game.EnterSubcircuit(comp.GetProperty("SubcircuitId"));
                    _needsFit = true;
                    return;
                }
                if (shift) _game.SelectComponent(comp.Id, true);
                else if (!_game.SelectedComponents.Contains(comp.Id))
                {
                    if (!string.IsNullOrEmpty(comp.GroupId)) _game.SelectGroup(comp.Id);
                    else _game.SelectComponent(comp.Id);
                }
                _dragCandidate = true;
                _dragComponentId = comp.Id;
                _dragStartMouseX = _mouseX; _dragStartMouseY = _mouseY;
                return;
            }
            if (!string.IsNullOrEmpty(_hoverWireId))
            {
                _game.SelectWire(_hoverWireId, shift);
                Sfx("sfx_click.wav");
                return;
            }
            if (!shift) _game.ClearSelection();
            _marqueeActive = true;
            _marqueeStartX = _mouseX; _marqueeStartY = _mouseY;
            return;
        }

        /// <summary>
        /// Libs the drag key
        /// </summary>
        /// <returns>The string</returns>
        private string _libDragKey() => _libraryDragCandidate ? _libraryDragKey : string.Empty;

        /// <summary>
        /// Places the current placement
        /// </summary>
        private void PlaceCurrentPlacement()
        {
            if (string.IsNullOrEmpty(_placementKey) && string.IsNullOrEmpty(_placementSubcircuitId)) return;
            float wx = Snap(ScreenToWorldX(_mouseX));
            float wy = Snap(ScreenToWorldY(_mouseY));
            bool ok;
            if (!string.IsNullOrEmpty(_placementSubcircuitId))
                ok = _game.PlaceCustomSubcircuit(_placementSubcircuitId, wx, wy) != null;
            else
                ok = _game.PlaceComponent(_placementKind, wx, wy, _placementKey);
            if (ok) Sfx("sfx_place.wav");
            else Sfx("sfx_error.wav");
        }

        /// <summary>
        /// Tries the finish wire using the specified target terminal id
        /// </summary>
        /// <param name="targetTerminalId">The target terminal id</param>
        private void TryFinishWire(string targetTerminalId)
        {
            List<WirePoint> wps = new List<WirePoint>(_wireWaypoints);
            ConnectionResult result = _game.ConnectTerminals(_wireStartTerminal, targetTerminalId, CurrentWireColor(), wps);
            if (result.Success)
            {
                CancelWire();
                Sfx("sfx_connect.wav");
            }
            else
            {
                Sfx("sfx_error.wav");
                CancelWire();
            }
        }

        /// <summary>
        /// Currents the wire color
        /// </summary>
        /// <returns>The string</returns>
        private string CurrentWireColor()
        {
            return WireColors[Math.Abs(_wireColorIndex) % WireColors.Length];
        }

        /// <summary>
        /// The wire color index
        /// </summary>
        private int _wireColorIndex;

        /// <summary>
        /// Selects the in marquee using the specified shift
        /// </summary>
        /// <param name="shift">The shift</param>
        private void SelectInMarquee(bool shift)
        {
            float x1 = ScreenToWorldX(_marqueeStartX), y1 = ScreenToWorldY(_marqueeStartY);
            float x2 = ScreenToWorldX(_mouseX), y2 = ScreenToWorldY(_mouseY);
            float minX = Math.Min(x1, x2), maxX = Math.Max(x1, x2), minY = Math.Min(y1, y2), maxY = Math.Max(y1, y2);
            if (!shift) _game.ClearSelection();
            foreach (CircuitComponent c in _game.CurrentComponents)
            {
                if (c.X >= minX && c.X <= maxX && c.Y >= minY && c.Y <= maxY) _game.SelectedComponents.Add(c.Id);
            }
            if (_game.SelectedComponents.Count > 0) Sfx("sfx_click.wav");
        }

        /// <summary>
        /// Ons the component clicked using the specified comp
        /// </summary>
        /// <param name="comp">The comp</param>
        private void OnComponentClicked(CircuitComponent comp)
        {
            if (comp == null) return;
            switch (comp.Kind)
            {
                case ComponentKind.Switch:
                case ComponentKind.DigitalInput:
                case ComponentKind.PresenceSensor:
                    _game.SetInput(comp.Id, !comp.GetBool("Value"));
                    Sfx("sfx_toggle.wav");
                    break;
                case ComponentKind.PushButton:
                    _game.SetInput(comp.Id, true);
                    _momentaryReleases.Add(new KeyValuePair<string, float>(comp.Id, _time + 0.22f));
                    Sfx("sfx_toggle.wav");
                    break;
                case ComponentKind.DipSwitch:
                {
                    int bits = Math.Max(1, Math.Min(16, comp.GetInt("Bits", 4)));
                    uint mask = SignalMath.Mask(bits);
                    _game.SetInputValue(comp.Id, ((uint)Math.Max(0, comp.GetInt("Value", 0)) + 1u) & mask);
                    Sfx("sfx_toggle.wav");
                    break;
                }
                case ComponentKind.Selector:
                {
                    int w = Math.Max(1, Math.Min(16, comp.GetInt("Width", 4)));
                    uint mask = SignalMath.Mask(w);
                    _game.SetInputValue(comp.Id, ((uint)Math.Max(0, comp.GetInt("Value", 0)) + 1u) & mask);
                    Sfx("sfx_toggle.wav");
                    break;
                }
                case ComponentKind.TemperatureSensor:
                {
                    float t = comp.GetFloat("Temperature", 22f) + 5f;
                    if (t > 70f) t = 10f;
                    _game.SetTemperature(comp.Id, t);
                    Sfx("sfx_toggle.wav");
                    break;
                }
                case ComponentKind.CustomSubcircuit:
                    if (Hover(CanvasLeft, CanvasTop, CanvasWidth, CanvasHeight) && _time - _lastClickTime < 0.35f)
                    {
                        _game.EnterSubcircuit(comp.GetProperty("SubcircuitId"));
                        _needsFit = true;
                    }
                    break;
                default:
                    Sfx("sfx_click.wav");
                    break;
            }
        }

        /// <summary>
        /// Adds the alpha using the specified c
        /// </summary>
        /// <param name="c">The </param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color WithAlpha(Color c, int alpha)
        {
            return new Color((int)c.R, (int)c.G, (int)c.B, alpha);
        }

        /// <summary>
        /// Parses the color using the specified hex
        /// </summary>
        /// <param name="hex">The hex</param>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        private static Color ParseColor(string hex, int alpha = 255)
        {
            try
            {
                string h = (hex ?? "#4ed6ff").TrimStart('#');
                if (h.Length < 6) return new Color(78, 214, 255, alpha);
                return new Color(Convert.ToInt32(h.Substring(0, 2), 16), Convert.ToInt32(h.Substring(2, 2), 16),
                    Convert.ToInt32(h.Substring(4, 2), 16), alpha);
            }
            catch (Exception) { return new Color(78, 214, 255, alpha); }
        }

        /// <summary>
        /// States the color using the specified state
        /// </summary>
        /// <param name="state">The state</param>
        /// <returns>The color</returns>
        private static Color StateColor(LogicState state)
        {
            switch (state)
            {
                case LogicState.Low: return new Color(62, 100, 130, 255);
                case LogicState.High: return new Color(112, 240, 164, 255);
                case LogicState.Unknown: return new Color(255, 178, 72, 255);
                default: return new Color(255, 96, 108, 255);
            }
        }

        /// <summary>
        /// States the color using the specified signal
        /// </summary>
        /// <param name="signal">The signal</param>
        /// <returns>The color</returns>
        private static Color StateColor(LogicSignal signal)
        {
            if (!signal.IsKnown) return StateColor(signal.State);
            return signal.State == LogicState.High ? StateColor(LogicState.High) : StateColor(LogicState.Low);
        }

        /// <summary>
        /// Draws the canvas using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCanvas(UiBatch ui)
        {
            Image bench = GetImage("workbench_bg.bmp");
            if (bench != null) ui.BackgroundImage(bench, CanvasLeft, CanvasTop, CanvasWidth, CanvasHeight);
            else ui.Rect(CanvasLeft, CanvasTop, CanvasWidth, CanvasHeight, new Color(7, 12, 20, 255));
            ui.Rect(CanvasLeft, CanvasTop, CanvasWidth, CanvasHeight, new Color(6, 10, 18, 138));

            if (_game.Settings.ShowGrid) DrawGrid(ui, bench == null);
            DrawGroupOutlines(ui);
            DrawWires(ui);
            DrawWirePreview(ui);
            DrawComponents(ui);
            DrawTerminals(ui);
            DrawPlacementGhost(ui);
            DrawMarquee(ui);
            DrawCanvasHud(ui);
            ui.Outline(CanvasLeft, CanvasTop, CanvasWidth, CanvasHeight, 2f, new Color(44, 72, 102, 255));
        }

        /// <summary>
        /// Draws the grid using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="drawBackground">The draw background</param>
        private void DrawGrid(UiBatch ui, bool drawBackground)
        {
            float grid = Math.Max(4, _game.Settings.GridSize);
            float stepPx = grid * _zoom;
            if (stepPx < 6f) return;
            float startWorldX = (float)Math.Floor(_camX / grid) * grid;
            float startWorldY = (float)Math.Floor(_camY / grid) * grid;
            int cols = (int)Math.Ceiling(CanvasWidth / stepPx) + 2;
            int rows = (int)Math.Ceiling(CanvasHeight / stepPx) + 2;
            int skip = stepPx < 14f ? 2 : 1;
            Color line = new Color(42, 70, 96, 92);
            Color bright = new Color(58, 96, 128, 120);
            for (int c = 0; c <= cols; c++)
            {
                float wx = startWorldX + c * grid;
                if (Math.Abs(wx / grid) % (skip * 4) == 0) { }
                float sx = WorldToScreenX(wx);
                if (sx < CanvasLeft || sx > CanvasRight) continue;
                bool major = ((int)Math.Round(wx / grid)) % 4 == 0;
                if (major || skip == 1) ui.Line(sx, CanvasTop, sx, CanvasBottom, 1f, major ? bright : line);
            }
            for (int r = 0; r <= rows; r++)
            {
                float wy = startWorldY + r * grid;
                float sy = WorldToScreenY(wy);
                if (sy < CanvasTop || sy > CanvasBottom) continue;
                bool major = ((int)Math.Round(wy / grid)) % 4 == 0;
                if (major || skip == 1) ui.Line(CanvasLeft, sy, CanvasRight, sy, 1f, major ? bright : line);
            }
            if (stepPx >= 18f)
            {
                for (int c = 0; c <= cols; c++)
                {
                    float sx = WorldToScreenX(startWorldX + c * grid);
                    if (sx < CanvasLeft || sx > CanvasRight) continue;
                    for (int r = 0; r <= rows; r++)
                    {
                        float sy = WorldToScreenY(startWorldY + r * grid);
                        if (sy < CanvasTop || sy > CanvasBottom) continue;
                        ui.Rect(sx - 1f, sy - 1f, 2f, 2f, new Color(90, 142, 174, 120));
                    }
                }
            }
        }

        /// <summary>
        /// Draws the group outlines using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawGroupOutlines(UiBatch ui)
        {
            Dictionary<string, float[]> groups = new Dictionary<string, float[]>(StringComparer.OrdinalIgnoreCase);
            foreach (CircuitComponent c in _game.CurrentComponents)
            {
                if (string.IsNullOrEmpty(c.GroupId)) continue;
                float hw = CircuitGeometry.RotatedWidth(c) * 0.5f, hh = CircuitGeometry.RotatedHeight(c) * 0.5f;
                if (!groups.TryGetValue(c.GroupId, out float[] b))
                {
                    b = new float[] { c.X - hw, c.Y - hh, c.X + hw, c.Y + hh };
                    groups[c.GroupId] = b;
                }
                else
                {
                    b[0] = Math.Min(b[0], c.X - hw); b[1] = Math.Min(b[1], c.Y - hh);
                    b[2] = Math.Max(b[2], c.X + hw); b[3] = Math.Max(b[3], c.Y + hh);
                }
            }
            foreach (KeyValuePair<string, float[]> pair in groups)
            {
                float[] b = pair.Value;
                float x = WorldToScreenX(b[0] - 14f), y = WorldToScreenY(b[1] - 14f);
                float w = (b[2] - b[0] + 28f) * _zoom, h = (b[3] - b[1] + 28f) * _zoom;
                ui.Outline(x, y, w, h, 1.5f, new Color(182, 140, 255, 130));
            }
        }

        /// <summary>
        /// Resolves the wire ends using the specified wire
        /// </summary>
        /// <param name="wire">The wire</param>
        /// <param name="x1">The </param>
        /// <param name="y1">The </param>
        /// <param name="x2">The </param>
        /// <param name="y2">The </param>
        private void ResolveWireEnds(CircuitWire wire, out float x1, out float y1, out float x2, out float y2)
        {
            x1 = y1 = x2 = y2 = 0f;
            if (_game.TryFindActiveTerminal(wire.FromTerminalId, out CircuitComponent fromComp, out TerminalDefinition fromTerm))
                CircuitGeometry.TerminalWorldPosition(fromComp, fromTerm, out x1, out y1);
            if (_game.TryFindActiveTerminal(wire.ToTerminalId, out CircuitComponent toComp, out TerminalDefinition toTerm))
                CircuitGeometry.TerminalWorldPosition(toComp, toTerm, out x2, out y2);
        }

        /// <summary>
        /// Draws the wires using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWires(UiBatch ui)
        {
            foreach (CircuitWire wire in _game.CurrentWires)
            {
                ResolveWireEnds(wire, out float x1, out float y1, out float x2, out float y2);
                List<WirePoint> route = CircuitGeometry.BuildOrthogonalRoute(x1, y1, wire.Waypoints, x2, y2);
                bool selected = _game.SelectedWires.Contains(wire.Id);
                bool hovered = _hoverWireId == wire.Id;
                Color baseCol = ParseColor(wire.Color);
                LogicSignal signal = _game.Simulation.GetTerminalSignal(wire.FromTerminalId);
                float thickness = Math.Max(2f, 2.6f * _zoom);
                DrawOrthoRoute(ui, route, thickness + 4f, new Color(0, 0, 0, 140));
                DrawOrthoRoute(ui, route, thickness + 1.6f, selected ? Theme.BorderBright : hovered ? new Color(210, 232, 248, 235) : WithAlpha(baseCol, 235));
                if (selected || _game.Settings.ShowSignals)
                {
                    Color stateCol = StateColor(signal);
                    if (selected) DrawOrthoRoute(ui, route, thickness + 5f, WithAlpha(stateCol, 70));
                    if (_game.Settings.ShowSignals && signal.State != LogicState.HighZ)
                        DrawSignalPulses(ui, route, signal, wire.Waypoints.Count > 0);
                }
            }
        }

        /// <summary>
        /// Draws the ortho route using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="route">The route</param>
        /// <param name="thickness">The thickness</param>
        /// <param name="color">The color</param>
        private void DrawOrthoRoute(UiBatch ui, List<WirePoint> route, float thickness, Color color)
        {
            for (int i = 0; i + 1 < route.Count; i++)
            {
                float sx1 = WorldToScreenX(route[i].X), sy1 = WorldToScreenY(route[i].Y);
                float sx2 = WorldToScreenX(route[i + 1].X), sy2 = WorldToScreenY(route[i + 1].Y);
                ui.Line(sx1, sy1, sx2, sy2, thickness, color);
            }
        }

        /// <summary>
        /// Draws the signal pulses using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="route">The route</param>
        /// <param name="signal">The signal</param>
        /// <param name="bus">The bus</param>
        private void DrawSignalPulses(UiBatch ui, List<WirePoint> route, LogicSignal signal, bool bus)
        {
            float total = 0f;
            for (int i = 0; i + 1 < route.Count; i++)
            {
                float dx = (route[i + 1].X - route[i].X) * _zoom, dy = (route[i + 1].Y - route[i].Y) * _zoom;
                total += (float)Math.Sqrt(dx * dx + dy * dy);
            }
            if (total < 8f) return;
            Color col = StateColor(signal);
            col = WithAlpha(col, 230);
            int pulses = bus ? 2 : 1;
            for (int p = 0; p < pulses; p++)
            {
                float t = ((_time * 0.55f + p * 0.5f) % 1f) * total;
                if (signal.State == LogicState.Unknown) t = ((_time * 0.9f + p * 0.4f) % 1f) * total;
                GetPointAlongRoute(route, t, out float wx, out float wy);
                float sx = WorldToScreenX(wx), sy = WorldToScreenY(wy);
                ui.Rect(sx - 5f, sy - 5f, 10f, 10f, WithAlpha(col, 60));
                ui.Rect(sx - 2.5f, sy - 2.5f, 5f, 5f, col);
            }
        }

        /// <summary>
        /// Gets the point along route using the specified route
        /// </summary>
        /// <param name="route">The route</param>
        /// <param name="screenDistance">The screen distance</param>
        /// <param name="wx">The wx</param>
        /// <param name="wy">The wy</param>
        private void GetPointAlongRoute(List<WirePoint> route, float screenDistance, out float wx, out float wy)
        {
            float remaining = screenDistance;
            for (int i = 0; i + 1 < route.Count; i++)
            {
                float dx = (route[i + 1].X - route[i].X) * _zoom, dy = (route[i + 1].Y - route[i].Y) * _zoom;
                float len = (float)Math.Sqrt(dx * dx + dy * dy);
                if (remaining <= len || i == route.Count - 2)
                {
                    float t = len > 0.001f ? Math.Max(0f, Math.Min(1f, remaining / len)) : 0f;
                    wx = route[i].X + (route[i + 1].X - route[i].X) * t;
                    wy = route[i].Y + (route[i + 1].Y - route[i].Y) * t;
                    return;
                }
                remaining -= len;
            }
            wx = route[0].X; wy = route[0].Y;
        }

        /// <summary>
        /// Draws the wire preview using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawWirePreview(UiBatch ui)
        {
            if (string.IsNullOrEmpty(_wireStartTerminal)) return;
            if (!_game.TryFindActiveTerminal(_wireStartTerminal, out CircuitComponent c, out TerminalDefinition t)) return;
            if (!_mouseValid) return;
            CircuitGeometry.TerminalWorldPosition(c, t, out float x1, out float y1);
            bool targetValid = false;
            float x2, y2;
            if (!string.IsNullOrEmpty(_hoverTerminalId) && !string.Equals(_hoverTerminalId, _wireStartTerminal, StringComparison.OrdinalIgnoreCase) &&
                _game.TryFindActiveTerminal(_hoverTerminalId, out CircuitComponent tc, out TerminalDefinition tt))
            {
                CircuitGeometry.TerminalWorldPosition(tc, tt, out x2, out y2);
                targetValid = _game.Project.ValidateConnection(_wireStartTerminal, _hoverTerminalId).Success;
            }
            else
            {
                x2 = Snap(ScreenToWorldX(_mouseX));
                y2 = Snap(ScreenToWorldY(_mouseY));
            }
            List<WirePoint> route = CircuitGeometry.BuildOrthogonalRoute(x1, y1, _wireWaypoints, x2, y2);
            Color col = targetValid ? new Color(112, 240, 164, 230) : string.IsNullOrEmpty(_hoverTerminalId) ? new Color(78, 214, 255, 190) : new Color(255, 106, 116, 230);
            DrawOrthoRoute(ui, route, 2.2f, WithAlpha(col, 80));
            DrawOrthoRoute(ui, route, 1.4f, col);
            foreach (WirePoint wp in _wireWaypoints)
            {
                float sx = WorldToScreenX(wp.X), sy = WorldToScreenY(wp.Y);
                ui.Rect(sx - 4f, sy - 4f, 8f, 8f, new Color(8, 14, 22, 230));
                ui.Outline(sx - 4f, sy - 4f, 8f, 8f, 1.2f, col);
            }
            if (targetValid)
            {
                float sx = WorldToScreenX(x2), sy = WorldToScreenY(y2);
                ui.Rect(sx - 8f, sy - 8f, 16f, 16f, new Color(112, 240, 164, 70));
            }
        }

        /// <summary>
        /// Draws the components using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawComponents(UiBatch ui)
        {
            foreach (CircuitComponent c in _game.CurrentComponents)
            {
                float sx = WorldToScreenX(c.X), sy = WorldToScreenY(c.Y);
                float w = CircuitGeometry.RotatedWidth(c) * _zoom, h = CircuitGeometry.RotatedHeight(c) * _zoom;
                if (sx + w < CanvasLeft - 80f || sx - w > CanvasRight + 80f || sy + h < CanvasTop - 80f || sy - h > CanvasBottom + 80f) continue;
                bool selected = _game.SelectedComponents.Contains(c.Id);
                bool hovered = _hoverComponentId == c.Id;
                // Shadow
                ui.Rect(sx - w * 0.5f + 4f, sy - h * 0.5f + 5f, w, h, new Color(0, 0, 0, 92));
                Image icon = IconForKind(c.Kind);
                float rotDeg = c.Rotation * 90f;
                if (icon != null)
                {
                    float iw = (c.Kind == ComponentKind.CustomSubcircuit ? w : c.Width * _zoom);
                    float ih = (c.Kind == ComponentKind.CustomSubcircuit ? h : c.Height * _zoom);
                    ui.Image(icon, sx - iw * 0.5f, sy - ih * 0.5f, iw, ih, hovered ? new Color(220, 242, 255, 255) : new Color(255, 255, 255, 255), rotDeg);
                }
                else
                {
                    ui.Rect(sx - c.Width * _zoom * 0.5f, sy - c.Height * _zoom * 0.5f, c.Width * _zoom, c.Height * _zoom, new Color(28, 38, 56, 255));
                    ui.Outline(sx - c.Width * _zoom * 0.5f, sy - c.Height * _zoom * 0.5f, c.Width * _zoom, c.Height * _zoom, 1.5f, new Color(140, 166, 198, 255));
                }
                DrawComponentDetails(ui, c, sx, sy, w, h);
                if (selected)
                {
                    ui.Outline(sx - w * 0.5f - 4f, sy - h * 0.5f - 4f, w + 8f, h + 8f, 2.2f, Theme.BorderBright);
                    ui.Rect(sx - w * 0.5f - 4f, sy - h * 0.5f - 4f, 28f, 4f, Theme.BorderBright);
                    ui.Rect(sx + w * 0.5f - 24f, sy + h * 0.5f, 28f, 4f, Theme.BorderBright);
                }
                else if (hovered)
                {
                    ui.Outline(sx - w * 0.5f - 3f, sy - h * 0.5f - 3f, w + 6f, h + 6f, 1.4f, new Color(150, 214, 246, 200));
                }
                if (_game.Settings.ShowLabels)
                {
                    string label = string.IsNullOrEmpty(c.Label) ? c.Id : c.Label;
                    float scale = Math.Max(0.62f, Math.Min(0.78f, 0.66f + _zoom * 0.08f));
                    ui.Text(label, sx, sy + h * 0.5f + 8f, selected ? Theme.SelectedText : new Color(208, 224, 240, 255), scale, UiTextAlign.Center);
                }
            }
        }

        /// <summary>
        /// Draws the terminals using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawTerminals(UiBatch ui)
        {
            foreach (CircuitComponent c in _game.CurrentComponents)
            {
                foreach (TerminalDefinition t in c.Terminals)
                {
                    CircuitGeometry.TerminalWorldPosition(c, t, out float wx, out float wy);
                    float sx = WorldToScreenX(wx), sy = WorldToScreenY(wy);
                    if (sx < CanvasLeft - 12f || sx > CanvasRight + 12f || sy < CanvasTop - 12f || sy > CanvasBottom + 12f) continue;
                    LogicSignal signal = _game.Simulation.GetTerminalSignal(t.Id);
                    bool hovered = _hoverTerminalId == t.Id;
                    bool probing = _game.ProbeTerminalId == t.Id;
                    bool floating = t.Direction == TerminalDirection.Input && (signal.State == LogicState.HighZ || !_game.Simulation.HasDriverOnNet(t.Id));
                    Color col = floating && _game.Settings.ShowDiagnostics ? new Color(255, 96, 108, 255) : StateColor(signal);
                    float size = hovered ? 12f : 9f;
                    ui.Rect(sx - size * 0.5f - 2f, sy - size * 0.5f - 2f, size + 4f, size + 4f, new Color(5, 9, 15, 240));
                    ui.Rect(sx - size * 0.5f, sy - size * 0.5f, size, size, new Color(212, 168, 88, 255));
                    ui.Rect(sx - size * 0.5f + 2f, sy - size * 0.5f + 2f, size - 4f, size - 4f, col);
                    if (probing)
                    {
                        ui.Outline(sx - 11f, sy - 11f, 22f, 22f, 2.2f, new Color(255, 214, 96, 255));
                        ui.Rect(sx - 2f, sy - 16f, 4f, 5f, new Color(255, 214, 96, 255));
                    }
                    if ((hovered || probing) && _game.Settings.ShowLabels)
                    {
                        string text = c.Label + "." + t.Name + " " + signal;
                        float tw = BitmapFont.MeasureWidth(text, 0.62f) + 12f;
                        float bx = Math.Max(CanvasLeft + 4f, Math.Min(CanvasRight - tw - 4f, sx - tw * 0.5f));
                        float by = sy + 14f;
                        if (by > CanvasBottom - 22f) by = sy - 32f;
                        ui.Rect(bx, by, tw, 20f, new Color(6, 12, 20, 235));
                        ui.Outline(bx, by, tw, 20f, 1f, new Color(78, 214, 255, 200));
                        ui.Text(text, bx + 6f, by + 4f, Theme.SelectedText, 0.62f);
                    }
                }
            }
        }

        /// <summary>
        /// Badges the ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="sx">The sx</param>
        /// <param name="sy">The sy</param>
        /// <param name="text">The text</param>
        /// <param name="color">The color</param>
        /// <param name="scale">The scale</param>
        private void Badge(UiBatch ui, float sx, float sy, string text, Color color, float scale = 0.62f)
        {
            float w = BitmapFont.MeasureWidth(text, scale) + 10f;
            float h = BitmapFont.LineHeight * scale + 5f;
            ui.Rect(sx - w * 0.5f, sy - h * 0.5f, w, h, new Color(5, 10, 17, 214));
            ui.Text(text, sx, sy - h * 0.5f + 2f, color, scale, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the component details using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="c">The </param>
        /// <param name="sx">The sx</param>
        /// <param name="sy">The sy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        private void DrawComponentDetails(UiBatch ui, CircuitComponent c, float sx, float sy, float w, float h)
        {
            LogicState sink = _game.Simulation.GetSinkState(c.Id);
            uint value = _game.Simulation.GetComponentValue(c.Id);
            float scale = Math.Max(0.62f, Math.Min(0.76f, 0.6f + _zoom * 0.08f));
            switch (c.Kind)
            {
                case ComponentKind.Switch:
                case ComponentKind.DigitalInput:
                case ComponentKind.PresenceSensor:
                    Badge(ui, sx, sy, c.GetBool("Value") ? "HIGH" : "LOW", c.GetBool("Value") ? Theme.Positive : Theme.MutedText, scale);
                    break;
                case ComponentKind.PushButton:
                    Badge(ui, sx, sy, c.GetBool("Value") ? "PRESSED" : "READY", c.GetBool("Value") ? Theme.AccentSoft : Theme.MutedText, scale);
                    break;
                case ComponentKind.DipSwitch:
                {
                    int bits = Math.Max(1, Math.Min(16, c.GetInt("Bits", 4)));
                    int val = c.GetInt("Value", 0);
                    Badge(ui, sx, sy, val.ToString("X") + " " + FormatBits((uint)val, bits), Theme.Accent, Math.Max(0.58f, scale - 0.03f));
                    break;
                }
                case ComponentKind.Selector:
                {
                    int bits = Math.Max(1, Math.Min(16, c.GetInt("Width", 4)));
                    int val = c.GetInt("Value", 0);
                    Badge(ui, sx, sy, "0x" + val.ToString("X") + " " + FormatBits((uint)val, bits), Theme.Accent, Math.Max(0.58f, scale - 0.03f));
                    break;
                }
                case ComponentKind.TemperatureSensor:
                    Badge(ui, sx, sy, c.GetFloat("Temperature", 22f).ToString("0") + "C / " + c.GetFloat("Threshold", 30f).ToString("0") + "C",
                        c.GetFloat("Temperature", 22f) >= c.GetFloat("Threshold", 30f) ? Theme.Negative : Theme.AccentSoft, scale);
                    break;
                case ComponentKind.Clock:
                case ComponentKind.Oscillator:
                case ComponentKind.PulseGenerator:
                case ComponentKind.SignalGenerator:
                {
                    LogicSignal q = _game.Simulation.GetTerminalSignal(c.Id + ".Q");
                    Badge(ui, sx, sy - h * 0.18f, c.GetFloat("Frequency", 1f).ToString("0.##", CultureInfo.InvariantCulture) + " Hz",
                        c.GetBool("Enabled", true) ? Theme.Accent : Theme.MutedText, scale);
                    Badge(ui, sx, sy + h * 0.2f, q.State == LogicState.High ? "HIGH" : "LOW", StateColor(q), Math.Max(0.58f, scale - 0.02f));
                    break;
                }
                case ComponentKind.Led:
                case ComponentKind.Lamp:
                case ComponentKind.Buzzer:
                {
                    Color col = ComponentColor(c.GetProperty("Color", "red"));
                    if (sink == LogicState.High)
                    {
                        ui.Rect(sx - w * 0.55f, sy - h * 0.55f, w * 1.1f, h * 1.1f, WithAlpha(col, 46));
                        ui.Rect(sx - w * 0.35f, sy - h * 0.35f, w * 0.7f, h * 0.7f, WithAlpha(col, 72));
                    }
                    else if (sink == LogicState.Unknown)
                    {
                        float a = 0.35f + 0.25f * (float)Math.Sin(_time * 8f);
                        ui.Rect(sx - w * 0.45f, sy - h * 0.45f, w * 0.9f, h * 0.9f, new Color(255, 178, 72, (int)(a * 100)));
                    }
                    if (c.Kind == ComponentKind.Buzzer && sink == LogicState.High)
                        Badge(ui, sx, sy - h * 0.2f, "BEEP", Theme.AccentSoft, scale);
                    else if (c.Kind != ComponentKind.Buzzer)
                        Badge(ui, sx, sy, sink == LogicState.High ? "ON" : sink == LogicState.Low ? "OFF" : sink.ToString().ToUpperInvariant(), StateColor(sink), scale);
                    break;
                }
                case ComponentKind.LedRgb:
                {
                    bool r = (_game.Simulation.GetTerminalSignal(c.Id + ".R").BitValue ?? 0) == 1;
                    bool g = (_game.Simulation.GetTerminalSignal(c.Id + ".G").BitValue ?? 0) == 1;
                    bool b = (_game.Simulation.GetTerminalSignal(c.Id + ".B").BitValue ?? 0) == 1;
                    if (r) ui.Rect(sx - w * 0.5f, sy - h * 0.5f, w, h, new Color(255, 70, 74, 46));
                    if (g) ui.Rect(sx - w * 0.38f, sy - h * 0.38f, w * 0.76f, h * 0.76f, new Color(90, 240, 140, 46));
                    if (b) ui.Rect(sx - w * 0.3f, sy - h * 0.3f, w * 0.6f, h * 0.6f, new Color(88, 140, 255, 56));
                    Badge(ui, sx, sy, (r ? "R" : "-") + (g ? "G" : "-") + (b ? "B" : "-"), new Color(230, 240, 255, 255), scale);
                    break;
                }
                case ComponentKind.SevenSegment:
                {
                    int val = (int)(value & 0xF);
                    bool known = sink == LogicState.High;
                    DrawSevenSegment(ui, sx, sy, w, h, known ? val : -1, ComponentColor(c.GetProperty("Color", "red")));
                    break;
                }
                case ComponentKind.LedMatrix:
                {
                    uint bits = value;
                    for (int row = 0; row < 4; row++)
                    {
                        for (int col = 0; col < 4; col++)
                        {
                            bool on = ((bits >> (row * 4 + col)) & 1u) != 0;
                            float px = sx - 18f * _zoom + col * 10f * _zoom;
                            float py = sy - 18f * _zoom + row * 10f * _zoom;
                            ui.Rect(px, py, 7f * Math.Max(0.6f, _zoom), 7f * Math.Max(0.6f, _zoom), on ? new Color(112, 240, 164, 255) : new Color(24, 44, 34, 235));
                        }
                    }
                    break;
                }
                case ComponentKind.HexDisplay:
                {
                    int width = Math.Max(1, c.GetInt("Width", 8));
                    bool known = sink == LogicState.High;
                    string text = known ? "0x" + value.ToString("X" + Math.Max(1, (width + 3) / 4)) : "--";
                    Badge(ui, sx, sy, text, ComponentColor(c.GetProperty("Color", "cyan")), scale);
                    break;
                }
                case ComponentKind.BinaryIndicator:
                {
                    int width = Math.Max(1, Math.Min(16, c.GetInt("Width", 8)));
                    bool known = sink == LogicState.High;
                    Badge(ui, sx, sy, known ? FormatBits(value, width) : new string('?', width), Theme.Accent, Math.Max(0.58f, scale - 0.02f));
                    break;
                }
                case ComponentKind.DigitalOutput:
                    Badge(ui, sx, sy, sink.ToString().ToUpperInvariant(), StateColor(sink), scale);
                    break;
                case ComponentKind.Adder:
                case ComponentKind.Subtractor:
                case ComponentKind.Alu:
                {
                    string pin = c.Kind == ComponentKind.Adder ? "SUM" : c.Kind == ComponentKind.Subtractor ? "DIFF" : "Y";
                    int width = Math.Max(1, c.GetInt("Width", 4));
                    LogicSignal outSig = _game.Simulation.GetTerminalSignal(c.Id + "." + pin);
                    int? v = SignalMath.AsValue(outSig, width);
                    Badge(ui, sx, sy, v.HasValue ? "0x" + v.Value.ToString("X" + Math.Max(1, (width + 3) / 4)) : "--", Theme.Accent, scale);
                    break;
                }
                case ComponentKind.Comparator:
                    Badge(ui, sx, sy, "GT" + BitChar(c.Id, "GT") + " EQ" + BitChar(c.Id, "EQ") + " LT" + BitChar(c.Id, "LT"), Theme.Accent, Math.Max(0.58f, scale - 0.03f));
                    break;
                case ComponentKind.HalfAdder:
                    Badge(ui, sx, sy, "S" + BitChar(c.Id, "SUM") + " C" + BitChar(c.Id, "CARRY"), Theme.Accent, scale);
                    break;
                case ComponentKind.FullAdder:
                    Badge(ui, sx, sy, "S" + BitChar(c.Id, "SUM") + " C" + BitChar(c.Id, "COUT"), Theme.Accent, scale);
                    break;
                case ComponentKind.Mux:
                case ComponentKind.Decoder:
                    Badge(ui, sx, sy, "Y" + BitChar(c.Id, c.Kind == ComponentKind.Mux ? "Y" : "Y0"), Theme.Accent, scale);
                    break;
                case ComponentKind.Demux:
                    Badge(ui, sx, sy, "D" + BitChar(c.Id, "D"), Theme.Accent, scale);
                    break;
                case ComponentKind.SrLatch:
                case ComponentKind.SrFlipFlop:
                case ComponentKind.DFlipFlop:
                case ComponentKind.JkFlipFlop:
                case ComponentKind.TFlipFlop:
                case ComponentKind.DLatch:
                case ComponentKind.MemoryBit:
                {
                    LogicSignal q = _game.Simulation.GetTerminalSignal(c.Id + ".Q");
                    Badge(ui, sx, sy, "Q=" + (q.State == LogicState.High ? "1" : q.State == LogicState.Low ? "0" : "?"), StateColor(q), scale);
                    break;
                }
                case ComponentKind.Register:
                case ComponentKind.BinaryCounter:
                case ComponentKind.ShiftRegister:
                case ComponentKind.ProgrammableCounter:
                {
                    int width = Math.Max(1, c.GetInt("Width", 4));
                    LogicSignal q = _game.Simulation.GetTerminalSignal(c.Id + ".Q");
                    Badge(ui, sx, sy, q.IsKnown ? "0x" + value.ToString("X") + " " + FormatBits(value, Math.Min(width, 8)) : "UNKNOWN", StateColor(q), Math.Max(0.58f, scale - 0.03f));
                    break;
                }
                case ComponentKind.DecadeCounter:
                {
                    LogicSignal q = _game.Simulation.GetTerminalSignal(c.Id + ".Q");
                    Badge(ui, sx, sy, q.IsKnown ? value.ToString() : "?", StateColor(q), scale);
                    break;
                }
                case ComponentKind.RegisterFile:
                case ComponentKind.Ram:
                case ComponentKind.Rom:
                {
                    int width = Math.Max(1, c.GetInt("Width", 4));
                    LogicSignal q = _game.Simulation.GetTerminalSignal(c.Id + ".Q");
                    int? v = SignalMath.AsValue(q, width);
                    Badge(ui, sx, sy, v.HasValue ? "Q=0x" + v.Value.ToString("X") : "Q=--", Theme.Accent, scale);
                    break;
                }
                case ComponentKind.Timer:
                case ComponentKind.TimeComparator:
                {
                    float duration = Math.Max(1f, c.GetFloat("DurationMs", 1000f));
                    Badge(ui, sx, sy, (int)(value / 10f) + "% / " + duration.ToString("0") + "ms", Theme.AccentSoft, scale);
                    break;
                }
                case ComponentKind.SequenceGenerator:
                case ComponentKind.StateController:
                {
                    string text = c.Kind == ComponentKind.SequenceGenerator ? "STEP " + (value + 1) : "STATE " + (c.GetInt("Initial", 0) % 4);
                    Badge(ui, sx, sy, value >= 0 && value < 100 ? "SEQ " + value : "CTRL", Theme.Accent, scale);
                    break;
                }
                case ComponentKind.AutomationModule:
                    Badge(ui, sx, sy, "SEQ " + (int)(value / 10f) + "%", Theme.AccentSoft, scale);
                    break;
                case ComponentKind.Motor:
                {
                    bool running = _game.Simulation.GetTerminalSignal(c.Id + ".RUN").State == LogicState.High;
                    float phase = _game.Simulation.GetComponentPhase(c.Id) * (float)Math.PI / 180f;
                    ui.Line(sx, sy, sx + (float)Math.Cos(phase) * 16f * _zoom, sy + (float)Math.Sin(phase) * 16f * _zoom, 2.2f, running ? Theme.Positive : Theme.MutedText);
                    Badge(ui, sx, sy + h * 0.22f, running ? "RUN" : "STOP", running ? Theme.Positive : Theme.MutedText, scale);
                    break;
                }
                case ComponentKind.CustomSubcircuit:
                    Badge(ui, sx, sy, "SUB", Theme.AccentSoft, scale);
                    break;
                case ComponentKind.Bus4:
                case ComponentKind.Bus8:
                case ComponentKind.Bus16:
                case ComponentKind.BusCustom:
                case ComponentKind.BusSplitter:
                case ComponentKind.BusMerger:
                {
                    int width = Math.Max(1, c.GetInt("Width", 4));
                    LogicSignal sig = _game.Simulation.GetTerminalSignal(c.Id + "." + (c.FindTerminal("D") != null ? "D" : c.FindTerminal("Y") != null ? "Y" : "A"));
                    int? v = SignalMath.AsValue(sig, width);
                    Badge(ui, sx, sy, v.HasValue ? "0x" + v.Value.ToString("X") : "--", StateColor(sig), scale);
                    break;
                }
                default:
                    break;
            }
        }

        /// <summary>
        /// Bits the char using the specified comp id
        /// </summary>
        /// <param name="compId">The comp id</param>
        /// <param name="terminal">The terminal</param>
        /// <returns>The string</returns>
        private string BitChar(string compId, string terminal)
        {
            int? bit = SignalMath.AsBit(_game.Simulation.GetTerminalSignal(compId + "." + terminal));
            return bit.HasValue ? (bit.Value == 1 ? "1" : "0") : "?";
        }

        /// <summary>
        /// Formats the bits using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <param name="width">The width</param>
        /// <returns>The string</returns>
        private static string FormatBits(uint value, int width)
        {
            width = Math.Max(1, Math.Min(16, width));
            char[] chars = new char[width];
            for (int i = 0; i < width; i++)
            {
                int bit = width - 1 - i;
                chars[i] = ((value >> bit) & 1u) != 0 ? '1' : '0';
            }
            return new string(chars);
        }

        /// <summary>
        /// Components the color using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns>The color</returns>
        private static Color ComponentColor(string name)
        {
            switch ((name ?? "red").ToLowerInvariant())
            {
                case "green": return new Color(112, 240, 164, 255);
                case "amber":
                case "yellow": return new Color(255, 190, 76, 255);
                case "blue": return new Color(84, 150, 255, 255);
                case "cyan": return new Color(84, 226, 244, 255);
                case "white": return new Color(236, 244, 255, 255);
                case "purple": return new Color(178, 130, 255, 255);
                default: return new Color(255, 92, 100, 255);
            }
        }

        /// <summary>
        /// Draws the seven segment using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        /// <param name="sx">The sx</param>
        /// <param name="sy">The sy</param>
        /// <param name="w">The </param>
        /// <param name="h">The </param>
        /// <param name="value">The value</param>
        /// <param name="color">The color</param>
        private void DrawSevenSegment(UiBatch ui, float sx, float sy, float w, float h, int value, Color color)
        {
            bool[][] map = new bool[16][];
            // segments: a b c d e f g
            map[0] = S(1, 1, 1, 1, 1, 1, 0); map[1] = S(0, 1, 1, 0, 0, 0, 0); map[2] = S(1, 1, 0, 1, 1, 0, 1);
            map[3] = S(1, 1, 1, 1, 0, 0, 1); map[4] = S(0, 1, 1, 0, 0, 1, 1); map[5] = S(1, 0, 1, 1, 0, 1, 1);
            map[6] = S(1, 0, 1, 1, 1, 1, 1); map[7] = S(1, 1, 1, 0, 0, 0, 0); map[8] = S(1, 1, 1, 1, 1, 1, 1);
            map[9] = S(1, 1, 1, 1, 0, 1, 1); map[10] = S(1, 1, 1, 0, 1, 1, 1); map[11] = S(0, 0, 1, 1, 1, 1, 1);
            map[12] = S(1, 0, 0, 1, 1, 1, 0); map[13] = S(0, 1, 1, 1, 1, 0, 1); map[14] = S(1, 0, 0, 1, 1, 1, 1);
            map[15] = S(1, 0, 0, 0, 1, 1, 1);
            float segW = Math.Max(10f, w * 0.28f), segT = Math.Max(2f, h * 0.055f);
            float x = sx - segW * 0.5f, y = sy - segW * 0.82f;
            Color on = color, off = new Color(20, 28, 34, 210);
            bool[] segs = value >= 0 && value < 16 ? map[value] : S(0, 0, 0, 0, 0, 0, 0);
            if (value < 0)
            {
                ui.Rect(x, y + segW * 0.45f, segW, segT * 1.5f, new Color(255, 190, 76, 220));
                return;
            }
            // a top, b top-right, c bottom-right, d bottom, e bottom-left, f top-left, g middle
            ui.Rect(x, y, segW, segT, segs[0] ? on : off);
            ui.Rect(x + segW - segT, y, segT, segW * 0.5f, segs[1] ? on : off);
            ui.Rect(x + segW - segT, y + segW * 0.5f, segT, segW * 0.5f, segs[2] ? on : off);
            ui.Rect(x, y + segW - segT, segW, segT, segs[3] ? on : off);
            ui.Rect(x, y + segW * 0.5f, segT, segW * 0.5f, segs[4] ? on : off);
            ui.Rect(x, y, segT, segW * 0.5f, segs[5] ? on : off);
            ui.Rect(x, y + segW * 0.5f - segT * 0.5f, segW, segT, segs[6] ? on : off);
        }

        /// <summary>
        /// Ses the a
        /// </summary>
        /// <param name="a">The </param>
        /// <param name="b">The </param>
        /// <param name="c">The </param>
        /// <param name="d">The </param>
        /// <param name="e">The </param>
        /// <param name="f">The </param>
        /// <param name="g">The </param>
        /// <returns>The bool array</returns>
        private static bool[] S(int a, int b, int c, int d, int e, int f, int g) => new[] { a != 0, b != 0, c != 0, d != 0, e != 0, f != 0, g != 0 };

        /// <summary>
        /// Draws the placement ghost using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawPlacementGhost(UiBatch ui)
        {
            if (!_placing || !_mouseValid || !InCanvas(_mouseX, _mouseY)) return;
            float wx = Snap(ScreenToWorldX(_mouseX)), wy = Snap(ScreenToWorldY(_mouseY));
            float sx = WorldToScreenX(wx), sy = WorldToScreenY(wy);
            ComponentKind kind = _placementKind;
            string key = _placementKey;
            if (!string.IsNullOrEmpty(_placementSubcircuitId))
            {
                SubcircuitDefinition def = _game.Project.FindSubcircuit(_placementSubcircuitId);
                if (def != null)
                {
                    key = string.Empty;
                    kind = ComponentKind.CustomSubcircuit;
                }
            }
            Image icon = string.IsNullOrEmpty(key) ? null : ComponentIcon(key);
            float w = 96f * _zoom, h = 64f * _zoom;
            if (icon != null) ui.Image(icon, sx - w * 0.5f, sy - h * 0.5f, w, h, new Color(255, 255, 255, 150));
            else
            {
                ui.Rect(sx - w * 0.5f, sy - h * 0.5f, w, h, new Color(40, 72, 96, 170));
                ui.Outline(sx - w * 0.5f, sy - h * 0.5f, w, h, 1.6f, Theme.BorderBright);
            }
            ui.Outline(sx - w * 0.5f - 2f, sy - h * 0.5f - 2f, w + 4f, h + 4f, 1.2f, new Color(78, 214, 255, 180));
            ui.Rect(sx - 3f, sy - 3f, 6f, 6f, new Color(255, 214, 96, 255));
            string hint = T("CLICK TO PLACE") + "  •  " + T("RIGHT CLICK / ESC CANCEL");
            float tw = BitmapFont.MeasureWidth(hint, 0.62f) + 12f;
            ui.Rect(sx - tw * 0.5f, sy + h * 0.5f + 8f, tw, 20f, new Color(5, 10, 17, 220));
            ui.Text(hint, sx, sy + h * 0.5f + 12f, Theme.SelectedText, 0.62f, UiTextAlign.Center);
        }

        /// <summary>
        /// Draws the marquee using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawMarquee(UiBatch ui)
        {
            if (!_marqueeActive || !_mouseValid) return;
            float x = Math.Min(_marqueeStartX, _mouseX), y = Math.Min(_marqueeStartY, _mouseY);
            float w = Math.Abs(_mouseX - _marqueeStartX), h = Math.Abs(_mouseY - _marqueeStartY);
            ui.Rect(x, y, w, h, new Color(78, 214, 255, 36));
            ui.Outline(x, y, w, h, 1.4f, new Color(78, 214, 255, 230));
        }

        /// <summary>
        /// Draws the canvas hud using the specified ui
        /// </summary>
        /// <param name="ui">The ui</param>
        private void DrawCanvasHud(UiBatch ui)
        {
            string topLeft = _game.SubcircuitReadOnly ? T("SUBCIRCUIT VIEW (READ-ONLY)") : T("TOOL") + ": " + T(_game.Tool.ToString().ToUpperInvariant());
            if (_placing) topLeft += "  •  " + T("PLACEMENT MODE");
            if (!_game.Simulation.Settings.Paused)
            {
                UiWidgets.Chip(ui, CanvasLeft + 8f, CanvasBottom - 28f, 198f, 22f,
                    T("RUNNING") + "  " + _game.Simulation.TickCount + " " + T("TICKS") + "  " + _game.Simulation.SimTimeMs.ToString("0", CultureInfo.InvariantCulture) + " ms",
                    Theme, Theme.Positive, 0.6f);
            }
            else
            {
                UiWidgets.Chip(ui, CanvasLeft + 8f, CanvasBottom - 28f, 172f, 22f, T("PAUSED") + "  " + _game.Simulation.TickCount + " " + T("TICKS"), Theme, Theme.AccentSoft, 0.6f);
            }
            UiWidgets.Chip(ui, CanvasLeft + 216f, CanvasBottom - 28f, 136f, 22f, T("ZOOM") + " " + (_zoom * 100f).ToString("0", CultureInfo.InvariantCulture) + "%", Theme, Theme.AccentSoft, 0.6f);
            if (!string.IsNullOrEmpty(_game.ProbeTerminalId)) UiWidgets.Chip(ui, CanvasLeft + 358f, CanvasBottom - 28f, 230f, 22f, T("PROBE") + " " + _game.TerminalDisplay(_game.ProbeTerminalId), Theme, Theme.Accent, 0.6f);
            if (_game.SubcircuitReadOnly)
            {
                string text = T("READ-ONLY HIERARCHY VIEW - ESC RETURNS TO ROOT");
                float tw = BitmapFont.MeasureWidth(text, 0.66f) + 18f;
                ui.Rect((CanvasLeft + CanvasRight - tw) * 0.5f, CanvasTop + 8f, tw, 24f, new Color(120, 72, 24, 230));
                ui.Text(text, (CanvasLeft + CanvasRight) * 0.5f, CanvasTop + 14f, Theme.SelectedText, 0.66f, UiTextAlign.Center);
            }
        }
    }
}
