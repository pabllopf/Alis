// --------------------------------------------------------------------------
//  File:MechanicDirector.cs
//  Alis: MECHANIC EMPIRE - ALIS ImmediateModeGame director, input, audio and helpers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Audio;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>
    /// The mechanic director class
    /// </summary>
    /// <seealso cref="ImmediateModeGame"/>
    public sealed partial class MechanicDirector : ImmediateModeGame
    {
        /// <summary>
        /// The mechanic game
        /// </summary>
        private readonly MechanicGame _game = new MechanicGame();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Image> _images = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ambience
        /// </summary>
        private AudioSource _ambience;
        /// <summary>
        /// The ambience started
        /// </summary>
        private bool _ambienceStarted;
        /// <summary>
        /// The volume
        /// </summary>
        private float _volume = 55f;
        /// <summary>
        /// The music enabled
        /// </summary>
        private bool _musicEnabled = true;
        /// <summary>
        /// The volume dragging
        /// </summary>
        private bool _volumeDragging;
        /// <summary>
        /// The mouse
        /// </summary>
        private float _mouseX;
        /// <summary>
        /// The mouse
        /// </summary>
        private float _mouseY;
        /// <summary>
        /// The mouse valid
        /// </summary>
        private bool _mouseValid;
        /// <summary>
        /// The click pending
        /// </summary>
        private bool _clickPending;
        /// <summary>
        /// The hold action
        /// </summary>
        private bool _holdAction;
        /// <summary>
        /// The brake key
        /// </summary>
        private bool _up, _down, _left, _right, _brakeKey;
        /// <summary>
        /// The menu index
        /// </summary>
        private int _menuIndex;
        /// <summary>
        /// The paused
        /// </summary>
        private bool _paused;
        /// <summary>
        /// The main menu
        /// </summary>
        private GameScreen _settingsReturn = GameScreen.MainMenu;
        /// <summary>
        /// The order index
        /// </summary>
        private int _orderIndex;
        /// <summary>
        /// The component index
        /// </summary>
        private int _componentIndex;
        /// <summary>
        /// The inventory index
        /// </summary>
        private int _inventoryIndex;
        /// <summary>
        /// The supplier index
        /// </summary>
        private int _supplierIndex;
        /// <summary>
        /// The employee index
        /// </summary>
        private int _employeeIndex;
        /// <summary>
        /// The paint color index
        /// </summary>
        private int _paintColorIndex;
        /// <summary>
        /// The paint finish index
        /// </summary>
        private int _paintFinishIndex;
        /// <summary>
        /// The tire index
        /// </summary>
        private int _tireIndex;
        /// <summary>
        /// The new vinyl
        /// </summary>
        private string _newVinyl = "Race Stripe";
        /// <summary>
        /// The empty
        /// </summary>
        private string _focus = string.Empty;
        /// <summary>
        /// The focus timer
        /// </summary>
        private float _focusTimer;
        /// <summary>
        /// The prev brake
        /// </summary>
        private bool _prevBrake;
        /// <summary>
        /// The create theme
        /// </summary>
        private static readonly UiWidgetTheme Theme = CreateTheme();

        /// <summary>
        /// The menu items
        /// </summary>
        private static readonly string[] MenuItems = { "New Game", "Continue", "Load Game", "Settings", "Credits", "Quit" };
        /// <summary>
        /// The paint colors
        /// </summary>
        private static readonly string[] PaintColors = { "#3f78b8", "#d33e32", "#e8b52f", "#70b49c", "#1c1d24", "#b8bec8", "#7d2b2b", "#6b4a3a", "#744a8c", "#2f6f8f" };
        /// <summary>
        /// The vinyls
        /// </summary>
        private static readonly string[] Vinyls = { "None", "Race Stripe", "Number 54", "Fleet Logo" };
        /// <summary>
        /// The rim styles
        /// </summary>
        private static readonly string[] RimStyles = { "Stock", "Alloy Sport", "Track Mesh", "Classic Chrome" };

        /// <summary>
        /// Gets the value of the game
        /// </summary>
        public MechanicGame Game => _game;
        /// <summary>
        /// Gets the value of the design width
        /// </summary>
        protected override float DesignWidth => MechanicGame.DesignWidth;
        /// <summary>
        /// Gets the value of the design height
        /// </summary>
        protected override float DesignHeight => MechanicGame.DesignHeight;

        /// <summary>
        /// Initializes a new instance of the <see cref="MechanicDirector"/> class
        /// </summary>
        static MechanicDirector()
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
                PanelFill = new Color(12, 17, 26, 250),
                PanelRaised = new Color(22, 30, 44, 252),
                Border = new Color(72, 94, 126, 255),
                BorderBright = new Color(255, 178, 74, 255),
                Accent = new Color(255, 170, 64, 255),
                AccentSoft = new Color(86, 184, 228, 255),
                ButtonFill = new Color(24, 34, 50, 250),
                ButtonHover = new Color(38, 54, 78, 252),
                ButtonSelected = new Color(78, 58, 38, 252),
                ButtonDisabled = new Color(18, 22, 30, 230),
                Text = new Color(238, 244, 252, 255),
                MutedText = new Color(162, 180, 206, 255),
                SelectedText = new Color(255, 246, 220, 255),
                Track = new Color(8, 12, 20, 255),
                Positive = new Color(112, 232, 156, 255),
                Negative = new Color(255, 108, 108, 255)
            };
        }

        /// <summary>
        /// Ons the game start
        /// </summary>
        protected override void OnGameStart()
        {
            _ambience = CreateAudioSource("ambience_workshop.wav", true, _volume * 0.45f);
            _ambienceStarted = true;
            try
            {
                _ambience.Play();
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Ons the game exit
        /// </summary>
        protected override void OnGameExit()
        {
            try
            {
                if (_ambienceStarted) _ambience.Stop();
            }
            catch (Exception)
            {
            }
        }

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
        /// Components the image using the specified template id
        /// </summary>
        /// <param name="templateId">The template id</param>
        /// <returns>The image</returns>
        private Image ComponentImage(string templateId) => GetImage(templateId + ".bmp");
        /// <summary>
        /// Tools the image using the specified tool id
        /// </summary>
        /// <param name="toolId">The tool id</param>
        /// <returns>The image</returns>
        private Image ToolImage(string toolId) => GetImage(toolId + ".bmp");
        /// <summary>
        /// Portraits the index
        /// </summary>
        /// <param name="index">The index</param>
        /// <returns>The image</returns>
        private Image Portrait(int index) => GetImage("portrait_" + (Math.Abs(index) % 8) + ".bmp");
        /// <summary>
        /// Vehicles the image using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="view">The view</param>
        /// <returns>The image</returns>
        private Image VehicleImage(VehicleRecord vehicle, VehicleView view)
        {
            if (vehicle == null) return null;
            string suffix = view == VehicleView.Front ? "front" : view == VehicleView.Rear ? "rear" : view == VehicleView.Top ? "top" : "side";
            return GetImage(vehicle.ModelId + "_" + suffix + ".bmp");
        }

        /// <summary>
        /// Flashes the message
        /// </summary>
        /// <param name="message">The message</param>
        private void Flash(string message)
        {
            _focus = message ?? string.Empty;
            _focusTimer = 3.2f;
            if (!string.IsNullOrEmpty(message)) _game.ShowNotice(message);
        }

        /// <summary>
        /// Applies the result using the specified result
        /// </summary>
        /// <param name="result">The result</param>
        private void ApplyResult(ServiceResult result)
        {
            if (!string.IsNullOrEmpty(result.Message)) Flash(result.Message);
        }

        /// <summary>
        /// Applies the volume
        /// </summary>
        private void ApplyVolume()
        {
            try
            {
                if (_ambienceStarted) _ambience.Volume = _musicEnabled ? _volume * 0.45f : 0f;
            }
            catch (Exception)
            {
            }
        }

        /// <summary>
        /// Cycles the tool using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        private void CycleTool(int delta)
        {
            List<string> ids = new List<string>();
            foreach (ToolDefinition t in _game.Tools.Values)
            {
                if (t.Owned) ids.Add(t.Id);
            }
            ids.Sort(StringComparer.OrdinalIgnoreCase);
            if (ids.Count == 0) return;
            int index = ids.IndexOf(_game.SelectedToolId);
            index = (index + delta + ids.Count * 4) % ids.Count;
            _game.SelectedToolId = ids[index];
            Flash("Tool: " + _game.Tools[_game.SelectedToolId].Name);
        }

        /// <summary>
        /// Cycles the component using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        private void CycleComponent(int delta)
        {
            VehicleRecord v = _game.ActiveVehicle;
            if (v == null || v.Components.Count == 0) return;
            List<VehicleComponent> installed = new List<VehicleComponent>();
            foreach (VehicleComponent c in v.Components)
            {
                if (string.IsNullOrEmpty(_focus) || true) installed.Add(c);
            }
            int current = 0;
            for (int i = 0; i < installed.Count; i++)
            {
                if (installed[i].TemplateId == _game.SelectedComponentTemplateId) { current = i; break; }
            }
            current = (current + delta + installed.Count) % installed.Count;
            _game.SelectedComponentTemplateId = installed[current].TemplateId;
        }

        /// <summary>
        /// Selecteds the component
        /// </summary>
        /// <returns>The vehicle component</returns>
        private VehicleComponent SelectedComponent()
        {
            VehicleRecord v = _game.ActiveVehicle;
            if (v == null || string.IsNullOrEmpty(_game.SelectedComponentTemplateId)) return null;
            return v.FindComponent(_game.SelectedComponentTemplateId);
        }

        /// <summary>
        /// Performs the next action for using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="component">The component</param>
        private void PerformNextActionFor(VehicleRecord vehicle, VehicleComponent component)
        {
            if (vehicle == null || component == null) return;
            List<string> next = DisassemblySystem.NextActions(_game, vehicle, component);
            if (next.Count == 0) { Flash("No further action needed for " + component.Name + "."); return; }
            string action = next[0];
            string tool = DisassemblySystem.DefaultToolFor(vehicle, component, action);
            if (component.TemplateId == "engine_block" || component.TemplateId == "gearbox" || component.TemplateId == "cylinder_head") tool = "engine_crane";
            _game.SelectedToolId = tool;
            ServiceResult result = DisassemblySystem.StartAction(_game, vehicle.Id, component.TemplateId, action, tool);
            if (!result.Success) Flash(result.Message);
            else Flash(result.Message);
        }

        /// <summary>
        /// Updates the game using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        protected override void UpdateGame(float deltaTime)
        {
            if (_focusTimer > 0f) _focusTimer = Math.Max(0f, _focusTimer - deltaTime);
            PointerState pointer = Context?.Pointer;
            if (pointer != null && pointer.HasData)
            {
                Vector2F logical = Viewport.ToLogical(pointer.X, pointer.Y);
                _mouseX = logical.X;
                _mouseY = logical.Y;
                _mouseValid = true;
                _clickPending = pointer.WasPressed(PointerButton.Left);
                UpdateVolumeDrag(pointer);
            }
            else
            {
                _mouseValid = false;
                _clickPending = false;
            }

            List<string> cues = new List<string>();
            _game.DrainSoundCues(cues);
            for (int i = 0; i < cues.Count; i++) PlaySound(cues[i], 42f);

            if (_game.Screen == GameScreen.TestTrack && _game.Track != null && _game.Track.Active)
            {
                float throttle = _up ? 1f : 0f;
                float brake = (_down || _brakeKey) ? 1f : 0f;
                float steer = (_right ? 1f : 0f) - (_left ? 1f : 0f);
                if (brake > 0f && !_prevBrake && _game.Track.Speed > 8f)
                {
                    _game.Track.BrakeTestArmed = true;
                    _game.Track.BrakingDistance = 0f;
                    _game.Track.BrakeStartSpeed = _game.Track.Speed;
                }
                _prevBrake = brake > 0f;
                TestTrackSystem.UpdateTrack(_game, deltaTime, throttle, brake, steer, _brakeKey);
                _game.Update(deltaTime);
                return;
            }
            _prevBrake = false;

            if (_game.Screen == GameScreen.Engine && _holdAction && _game.ActiveInteraction == null)
            {
                VehicleRecord v = _game.ActiveVehicle;
                VehicleComponent c = SelectedComponent();
                if (v != null && c != null) PerformNextActionFor(v, c);
            }
            _game.Update(_paused ? 0f : deltaTime);
        }

        /// <summary>
        /// Updates the volume drag using the specified pointer
        /// </summary>
        /// <param name="pointer">The pointer</param>
        private void UpdateVolumeDrag(PointerState pointer)
        {
            if (_game.Screen != GameScreen.Settings) { _volumeDragging = false; return; }
            float trackX = 500f, trackY = 286f, trackW = 280f;
            bool hit = _mouseX >= trackX - 8f && _mouseX <= trackX + trackW + 8f && _mouseY >= trackY - 6f && _mouseY <= trackY + 34f;
            if (pointer.WasPressed(PointerButton.Left) && hit) _volumeDragging = true;
            if (_volumeDragging)
            {
                if (!pointer.IsDown(PointerButton.Left)) { _volumeDragging = false; return; }
                _volume = Math.Max(0f, Math.Min(100f, (_mouseX - trackX) / trackW * 100f));
                ApplyVolume();
            }
        }

        /// <summary>
        /// Ons the game key pressed using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {
            if (key == ConsoleKey.F8)
            {
                SampleLocalization.Toggle();
                return;
            }
            if (key == ConsoleKey.F11)
            {
                if (Context?.GraphicManager != null)
                    Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
                return;
            }
            if (key == ConsoleKey.F5)
            {
                SaveNow(1);
                return;
            }
            if (key == ConsoleKey.F9)
            {
                LoadNow(1);
                return;
            }

            if (_paused)
            {
                if (key == ConsoleKey.Escape) _paused = false;
                return;
            }

            switch (_game.Screen)
            {
                case GameScreen.MainMenu:
                    if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) _menuIndex = (_menuIndex + MenuItems.Length - 1) % MenuItems.Length;
                    else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) _menuIndex = (_menuIndex + 1) % MenuItems.Length;
                    else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) ActivateMenuItem(_menuIndex);
                    else if (key == ConsoleKey.Escape) Context?.Exit();
                    break;
                case GameScreen.SaveSelect:
                case GameScreen.Settings:
                case GameScreen.Credits:
                    if (key == ConsoleKey.Escape)
                    {
                        _game.Screen = _settingsReturn == GameScreen.SaveSelect ? GameScreen.MainMenu : _settingsReturn;
                    }
                    break;
                case GameScreen.Workshop:
                    HandleWorkshopKey(key);
                    break;
                case GameScreen.Vehicle:
                    if (key == ConsoleKey.Escape || key == ConsoleKey.V) _game.Screen = GameScreen.Workshop;
                    else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A) _game.ActiveView = (VehicleView)(((int)_game.ActiveView + 6) % 7);
                    else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D) _game.ActiveView = (VehicleView)(((int)_game.ActiveView + 1) % 7);
                    else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) CycleComponent(-1);
                    else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) CycleComponent(1);
                    else if (key == ConsoleKey.D) _game.ActiveView = (VehicleView)(((int)_game.ActiveView + 1) % 7);
                    break;
                case GameScreen.Engine:
                    if (key == ConsoleKey.Escape || key == ConsoleKey.G) _game.Screen = GameScreen.Workshop;
                    else if (key == ConsoleKey.Tab || key == ConsoleKey.DownArrow || key == ConsoleKey.S) CycleComponent(1);
                    else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) CycleComponent(-1);
                    else if (key == ConsoleKey.Q) CycleTool(1);
                    else if (key == ConsoleKey.Spacebar || key == ConsoleKey.E)
                    {
                        VehicleRecord v = _game.ActiveVehicle;
                        VehicleComponent c = SelectedComponent();
                        PerformNextActionFor(v, c);
                    }
                    else if (key == ConsoleKey.R)
                    {
                        VehicleRecord v = _game.ActiveVehicle;
                        VehicleComponent c = SelectedComponent();
                        if (v != null && c != null)
                        {
                            RepairOptionDefinition opt = ToolDatabase.GetRepair("repair_component");
                            ApplyResult(DisassemblySystem.StartRepair(_game, v.Id, c.TemplateId, "repair_component", opt.ToolId));
                        }
                    }
                    else if (key == ConsoleKey.X)
                    {
                        VehicleRecord v = _game.ActiveVehicle;
                        VehicleComponent c = SelectedComponent();
                        if (v != null && c != null) ApplyResult(DisassemblySystem.InstallPartFromWarehouse(_game, v.Id, c.TemplateId));
                    }
                    else if (key == ConsoleKey.E) { }
                    break;
                case GameScreen.Diagnostics:
                    if (key >= ConsoleKey.D1 && key <= ConsoleKey.D7)
                    {
                        int idx = key - ConsoleKey.D1;
                        DiagnosticTool[] tools = AllDiagnosticTools;
                        _game.SelectedDiagnosticTool = tools[Math.Max(0, Math.Min(tools.Length - 1, idx))];
                    }
                    else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        ApplyResult(DiagnosticSystem.RunTool(_game, _game.ActiveVehicleId, _game.SelectedDiagnosticTool));
                    }
                    else if (key == ConsoleKey.Q) ApplyResult(_game.SendQuote(_game.ActiveOrderId));
                    else if (key == ConsoleKey.C)
                    {
                        VehicleRecord v = _game.ActiveVehicle;
                        if (v != null)
                        {
                            foreach (FaultInstance f in v.Faults) if (f.Discovered && !f.Resolved) f.Confirmed = true;
                            Flash("Discovered faults confirmed.");
                        }
                    }
                    else if (key == ConsoleKey.Escape || key == ConsoleKey.D) _game.Screen = GameScreen.Workshop;
                    break;
                case GameScreen.Inventory:
                    if (key == ConsoleKey.Escape || key == ConsoleKey.I) _game.Screen = GameScreen.Workshop;
                    else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) _inventoryIndex = Math.Max(0, _inventoryIndex - 1);
                    else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) _inventoryIndex = Math.Min(InventoryList.Count - 1, _inventoryIndex + 1);
                    else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar) BuySelectedInventory();
                    break;
                case GameScreen.WorkOrders:
                    if (key == ConsoleKey.Escape || key == ConsoleKey.O) _game.Screen = GameScreen.Workshop;
                    else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W) _orderIndex = Math.Max(0, _orderIndex - 1);
                    else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S) _orderIndex = Math.Min(_game.Orders.Count - 1, _orderIndex + 1);
                    else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
                    {
                        WorkOrder o = _orderIndex >= 0 && _orderIndex < _game.Orders.Count ? _game.Orders[_orderIndex] : null;
                        if (o != null) { _game.SelectVehicle(o.VehicleId); _orderIndex = _game.Orders.IndexOf(o); }
                    }
                    break;
                case GameScreen.Economy:
                case GameScreen.Employees:
                case GameScreen.Upgrades:
                case GameScreen.Customization:
                    if (key == ConsoleKey.Escape) _game.Screen = GameScreen.Workshop;
                    break;
                case GameScreen.TestTrack:
                    if (key == ConsoleKey.Enter) ApplyResult(TestTrackSystem.CompleteTest(_game));
                    else if (key == ConsoleKey.Escape)
                    {
                        if (_game.Track.Active) ApplyResult(TestTrackSystem.CompleteTest(_game));
                        _game.Screen = GameScreen.Workshop;
                    }
                    else if (key == ConsoleKey.Spacebar)
                    {
                        _brakeKey = true;
                    }
                    break;
            }
        }

        /// <summary>
        /// Ons the game key held using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            if (key == ConsoleKey.W || key == ConsoleKey.UpArrow) _up = true;
            if (key == ConsoleKey.S || key == ConsoleKey.DownArrow) _down = true;
            if (key == ConsoleKey.A || key == ConsoleKey.LeftArrow) _left = true;
            if (key == ConsoleKey.D || key == ConsoleKey.RightArrow) _right = true;
            if (_game.Screen == GameScreen.Engine && key == ConsoleKey.E) _holdAction = true;
        }

        /// <summary>
        /// Ons the game key released using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            if (key == ConsoleKey.W || key == ConsoleKey.UpArrow) _up = false;
            if (key == ConsoleKey.S || key == ConsoleKey.DownArrow) _down = false;
            if (key == ConsoleKey.A || key == ConsoleKey.LeftArrow) _left = false;
            if (key == ConsoleKey.D || key == ConsoleKey.RightArrow) _right = false;
            if (key == ConsoleKey.Spacebar) _brakeKey = false;
            if (key == ConsoleKey.E) _holdAction = false;
        }

        /// <summary>
        /// Handles the workshop key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleWorkshopKey(ConsoleKey key)
        {
            if (key == ConsoleKey.Escape) { _paused = true; return; }
            if (key == ConsoleKey.V) _game.Screen = GameScreen.Vehicle;
            else if (key == ConsoleKey.G) _game.Screen = GameScreen.Engine;
            else if (key == ConsoleKey.D && _game.SelectedDiagnosticTool != DiagnosticTool.None) _game.Screen = GameScreen.Diagnostics;
            else if (key == ConsoleKey.I) _game.Screen = GameScreen.Inventory;
            else if (key == ConsoleKey.O) _game.Screen = GameScreen.WorkOrders;
            else if (key == ConsoleKey.M) _game.Screen = GameScreen.Customization;
            else if (key == ConsoleKey.B) _game.Screen = GameScreen.Economy;
            else if (key == ConsoleKey.E) _game.Screen = GameScreen.Employees;
            else if (key == ConsoleKey.U) _game.Screen = GameScreen.Upgrades;
            else if (key == ConsoleKey.T)
            {
                _game.Screen = GameScreen.TestTrack;
                _up = _down = _left = _right = _brakeKey = false;
            }
            else if (key == ConsoleKey.Spacebar)
            {
                WorkOrder activeOrder = _game.ActiveOrder;
                if (activeOrder != null && activeOrder.State == WorkOrderState.Pending) ApplyResult(_game.AcceptOrder(activeOrder.Id));
            }
        }

        /// <summary>
        /// Saves the now using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        private void SaveNow(int slot)
        {
            bool ok = _game.SaveToSlot(slot, out string message);
            Flash(message);
            if (ok) _game.PlaySfx("sfx_confirm.wav");
        }

        /// <summary>
        /// Loads the now using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        private void LoadNow(int slot)
        {
            bool ok = _game.LoadSlot(slot, out string message);
            Flash(message);
            if (ok) { _paused = false; _game.PlaySfx("sfx_confirm.wav"); }
        }

        /// <summary>
        /// Activates the menu item using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        private void ActivateMenuItem(int index)
        {
            _game.PlaySfx("sfx_click.wav");
            switch (Math.Max(0, Math.Min(MenuItems.Length - 1, index)))
            {
                case 0: _game.NewGame(); _paused = false; break;
                case 1: LoadNow(1); break;
                case 2: _settingsReturn = GameScreen.MainMenu; _game.Screen = GameScreen.SaveSelect; break;
                case 3: _settingsReturn = GameScreen.MainMenu; _game.Screen = GameScreen.Settings; break;
                case 4: _settingsReturn = GameScreen.MainMenu; _game.Screen = GameScreen.Credits; break;
                default: Context?.Exit(); break;
            }
        }

        /// <summary>
        /// Buys the selected inventory
        /// </summary>
        private void BuySelectedInventory()
        {
            List<InventoryEntry> list = InventoryList;
            if (_inventoryIndex < 0 || _inventoryIndex >= list.Count) return;
            InventoryEntry entry = list[_inventoryIndex];
            if (entry.IsTool) ApplyResult(_game.BuyTool(entry.Id));
            else
            {
                Supplier supplier = BusinessDatabase.AllSuppliers[Math.Max(0, Math.Min(_supplierIndex, BusinessDatabase.AllSuppliers.Count - 1))];
                ApplyResult(_game.BuyPart(entry.Id, 1, supplier.Id));
            }
        }

        /// <summary>
        /// The coolant pressure tester
        /// </summary>
        private static readonly DiagnosticTool[] AllDiagnosticTools =
        {
            DiagnosticTool.BatteryTester, DiagnosticTool.Multimeter, DiagnosticTool.ObdScanner,
            DiagnosticTool.OilPressureGauge, DiagnosticTool.CompressionTester, DiagnosticTool.Thermometer,
            DiagnosticTool.CoolantPressureTester
        };

        /// <summary>
        /// The inventory entry class
        /// </summary>
        private sealed class InventoryEntry
        {
            /// <summary>
            /// The id
            /// </summary>
            public string Id;
            /// <summary>
            /// The name
            /// </summary>
            public string Name;
            /// <summary>
            /// The is tool
            /// </summary>
            public bool IsTool;
            /// <summary>
            /// The detail
            /// </summary>
            public string Detail;
            /// <summary>
            /// The price
            /// </summary>
            public int Price;
            /// <summary>
            /// The stock
            /// </summary>
            public int Stock;
        }

        /// <summary>
        /// Gets the value of the inventory list
        /// </summary>
        private List<InventoryEntry> InventoryList
        {
            get
            {
                List<InventoryEntry> list = new List<InventoryEntry>();
                foreach (KeyValuePair<string, ComponentTemplate> pair in ComponentDatabase.All)
                {
                    int stock = _game.WarehouseQuantity(pair.Key);
                    list.Add(new InventoryEntry
                    {
                        Id = pair.Key, Name = pair.Value.Name, IsTool = false,
                        Detail = T(pair.Value.Subsystem.ToString()) + "  " + T("STOCK") + " " + stock, Price = (int)pair.Value.BasePrice, Stock = stock
                    });
                }
                foreach (KeyValuePair<string, ToolDefinition> pair in _game.Tools)
                {
                    if (pair.Value.Category == ToolCategory.Diagnostic && pair.Value.Owned) continue;
                    ToolDefinition t = pair.Value;
                    int owned = t.Owned && t.Condition > 5f ? 1 : 0;
                    list.Add(new InventoryEntry { Id = t.Id, Name = t.Name, IsTool = true, Detail = T(t.Category.ToString()) + (owned > 0 ? "  " + T("OWNED") : "  " + T("SHOP TOOL")), Price = t.Price, Stock = owned });
                }
                return list;
            }
        }
    }
}
