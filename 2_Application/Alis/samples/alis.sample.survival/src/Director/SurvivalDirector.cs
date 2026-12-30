// --------------------------------------------------------------------------
//  File:SurvivalDirector.cs
//  Alis: WILDERNESS - The Last Survivor - input routing, audio and frame orchestration
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Fluent;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Ecs.Components.Ui;
using Alis.Core.Ecs.Systems.Input;
using Alis.Core.Graphic;
using Alis.Core.Graphic.Ui;
using Alis.Extension.Language.Translator;

namespace Alis.Sample.Survival
{
    /// <summary>Immediate-mode input/audio/presentation director for Wilderness.</summary>
    public sealed partial class SurvivalDirector : ImmediateModeGame
    {
        /// <summary>
        /// The survival game
        /// </summary>
        private readonly SurvivalGame _game = new SurvivalGame();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, Image> _images =
            new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The audio
        /// </summary>
        private SurvivalAudio _audio;
        /// <summary>
        /// The time
        /// </summary>
        private float _time;
        /// <summary>
        /// The smoothed fps
        /// </summary>
        private float _smoothedFps = 60f;
        /// <summary>
        /// The last delta time
        /// </summary>
        private float _lastDeltaTime;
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
        /// The up
        /// </summary>
        private bool _up;
        /// <summary>
        /// The down
        /// </summary>
        private bool _down;
        /// <summary>
        /// The left
        /// </summary>
        private bool _left;
        /// <summary>
        /// The right
        /// </summary>
        private bool _right;
        /// <summary>
        /// The run held
        /// </summary>
        private bool _runHeld;
        /// <summary>
        /// The interact held
        /// </summary>
        private bool _interactHeld;
        /// <summary>
        /// The hurt flash
        /// </summary>
        private float _hurtFlash;
        /// <summary>
        /// The pickup flash
        /// </summary>
        private float _pickupFlash;
        /// <summary>
        /// The storm flash
        /// </summary>
        private float _stormFlash;
        /// <summary>
        /// The last master
        /// </summary>
        private float _lastMaster = -1f;
        /// <summary>
        /// The last music
        /// </summary>
        private float _lastMusic = -1f;
        /// <summary>
        /// The last sfx
        /// </summary>
        private float _lastSfx = -1f;
        /// <summary>
        /// The main menu
        /// </summary>
        private SurvivalScreen _lastScreen = SurvivalScreen.MainMenu;
        /// <summary>
        /// The none
        /// </summary>
        private SurvivalPanel _lastPanel = SurvivalPanel.None;
        /// <summary>
        /// The last placement
        /// </summary>
        private bool _lastPlacement;

        /// <summary>Gets the simulation driven by this director.</summary>
        public SurvivalGame Game => _game;

        /// <summary>Gets logical design width.</summary>
        protected override float DesignWidth => SurvivalConfig.DesignWidth;

        /// <summary>Gets logical design height.</summary>
        protected override float DesignHeight => SurvivalConfig.DesignHeight;

        /// <summary>Initializes the shared Alis localization tables and UI translation hook.</summary>
        static SurvivalDirector()
        {
            SampleLocalization.Initialize(Alis.Core.Aspect.Memory.Generator.ResourceAnchor.ReadText);
            UiBatch.TextTranslator = SampleLocalization.Translate;
        }

        /// <summary>Initializes audio and enables autosave for the real interactive app.</summary>
        protected override void OnGameStart()
        {
            _audio = new SurvivalAudio();
            _audio.ApplySettings(_game.Settings);
            CacheVolumes();
            UpdateMusic();
            _game.AutoSaveEnabled = true;
        }

        /// <summary>Updates input, simulation, audio and screen-local timers.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        protected override void UpdateGame(float deltaTime)
        {
            _time += deltaTime;
            _lastDeltaTime = deltaTime;
            if (deltaTime > 0.0001f)
            {
                float instant = 1f / deltaTime;
                _smoothedFps += (instant - _smoothedFps) * 0.08f;
            }

            if (Context?.Pointer != null && Context.Pointer.HasData)
            {
                Vector2F logical = Viewport.ToLogical(Context.Pointer.X, Context.Pointer.Y);
                _mouseX = logical.X;
                _mouseY = logical.Y;
                _mouseValid = true;
            }
            else
            {
                _mouseValid = false;
            }

            HandlePointer();
            if (_game.Panel != SurvivalPanel.None || _game.PlacementActive ||
                _game.Screen != SurvivalScreen.Playing)
            {
                _interactHeld = false;
            }

            if (_game.Screen == SurvivalScreen.Playing)
            {
                _game.SetMoveInput((_right ? 1f : 0f) - (_left ? 1f : 0f),
                    (_down ? 1f : 0f) - (_up ? 1f : 0f));
                _game.SetRunHeld(_runHeld || Context?.Modifiers.HasFlag(KeyModifiers.Shift) == true);
                _game.SetInteractHeld(_interactHeld);
                _game.Update(deltaTime);
            }
            else
            {
                _game.SetMoveInput(0f, 0f);
                _game.SetRunHeld(false);
                _game.SetInteractHeld(false);
                _game.Update(deltaTime);
            }

            if (_hurtFlash > 0f) _hurtFlash = Math.Max(0f, _hurtFlash - deltaTime);
            if (_pickupFlash > 0f) _pickupFlash = Math.Max(0f, _pickupFlash - deltaTime);
            if (_stormFlash > 0f) _stormFlash = Math.Max(0f, _stormFlash - deltaTime);
            List<string> cues = _game.DrainSoundCues();
            for (int i = 0; i < cues.Count; i++)
            {
                _audio?.PlaySfx(cues[i]);
                if (cues[i] == "player_hurt")
                {
                    _hurtFlash = Math.Max(_hurtFlash, 0.24f);
                }
                else if (cues[i] == "pickup" || cues[i] == "build" || cues[i] == "chest_open" || cues[i] == "craft")
                {
                    _pickupFlash = Math.Max(_pickupFlash, 0.2f);
                }
                else if (cues[i] == "thunder")
                {
                    _stormFlash = Math.Max(_stormFlash, 0.42f);
                }
            }

            SyncAudioSettings();
            UpdateMusic();
            if (_audio != null)
            {
                _audio.Update(deltaTime);
            }

            if (_lastScreen != _game.Screen || _lastPanel != _game.Panel || _lastPlacement != _game.PlacementActive)
            {
                if (_lastScreen != _game.Screen)
                {
                    _up = _down = _left = _right = _runHeld = _interactHeld = false;
                }

                _lastScreen = _game.Screen;
                _lastPanel = _game.Panel;
                _lastPlacement = _game.PlacementActive;
            }

            if (_game.ExitRequested)
            {
                Context?.Exit();
            }
        }

        /// <summary>Routes key presses across menus, panels and gameplay.</summary>
        /// <param name="key">Key.</param>
        protected override void OnGameKeyPressed(ConsoleKey key)
        {

            if (key == ConsoleKey.F8)
            {
                SampleLocalization.Toggle();
                return;
            }
            if (key == ConsoleKey.F11)
            {
                ToggleFullscreen();
                return;
            }

            if (key == ConsoleKey.F3)
            {
                _game.ToggleDebug();
                _audio?.PlaySfx("ui_click", 0.5f);
                return;
            }

            if (key == ConsoleKey.F5 &&
                (_game.Screen == SurvivalScreen.Playing || _game.Screen == SurvivalScreen.Paused))
            {
                _game.SaveGame();
                return;
            }

            UpdateMovement(key, true);
            if (_game.Screen == SurvivalScreen.Options)
            {
                HandleOptionsKey(key);
                return;
            }

            if (_game.Screen != SurvivalScreen.Playing)
            {
                HandleMenuKey(key);
                return;
            }

            HandlePlayingKey(key);
        }

        /// <summary>Updates held keys.</summary>
        /// <param name="key">Held key.</param>
        protected override void OnGameKeyHeld(ConsoleKey key)
        {
            UpdateMovement(key, true);
        }

        /// <summary>Updates released keys.</summary>
        /// <param name="key">Released key.</param>
        protected override void OnGameKeyReleased(ConsoleKey key)
        {
            UpdateMovement(key, false);
        }

        /// <summary>Disposes audio.</summary>
        protected override void OnGameExit()
        {
            if (_audio != null)
            {
                _audio.Dispose();
                _audio = null;
            }
        }

        /// <summary>Renders directly into a batch for headless UI tests.</summary>
        /// <param name="ui">Target batch.</param>
        internal void RenderForTest(UiBatch ui)
        {
            DrawGame(ui, UiViewport.Fit(1280, 720, SurvivalConfig.DesignWidth, SurvivalConfig.DesignHeight));
        }

        /// <summary>Checks whether a loaded image decodes from the embedded pack (tests).</summary>
        /// <param name="resource">Resource path.</param>
        /// <returns>True when present/decoded.</returns>
        internal bool HasImageForTest(string resource)
        {
            return GetImage(resource) != null;
        }

        /// <summary>
        /// Updates the movement using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="down">The down</param>
        private void UpdateMovement(ConsoleKey key, bool down)
        {
            if (key == ConsoleKey.W || key == ConsoleKey.UpArrow)
            {
                _up = down;
            }
            else if (key == ConsoleKey.S || key == ConsoleKey.DownArrow)
            {
                _down = down;
            }
            else if (key == ConsoleKey.A || key == ConsoleKey.LeftArrow)
            {
                _left = down;
            }
            else if (key == ConsoleKey.D || key == ConsoleKey.RightArrow)
            {
                _right = down;
            }
            else if (key == ConsoleKey.E && _game.Screen == SurvivalScreen.Playing &&
                     _game.Panel == SurvivalPanel.None && !_game.PlacementActive)
            {
                _interactHeld = down;
            }
        }

        /// <summary>
        /// Handles the menu key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleMenuKey(ConsoleKey key)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _game.NavigateMenu(-1);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.NavigateMenu(1);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                _audio?.PlaySfx("ui_click", 0.7f);
                _game.MenuActivate();
            }
            else if (key == ConsoleKey.Escape)
            {
                if (_game.Screen == SurvivalScreen.MainMenu)
                {
                    _game.RequestExit();
                }
                else
                {
                    _game.MenuBack();
                    _audio?.PlaySfx("ui_click", 0.6f);
                }
            }
        }

        /// <summary>
        /// Handles the options key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleOptionsKey(ConsoleKey key)
        {
            if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _game.MoveOptionsRow(-1);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.MoveOptionsRow(1);
            }
            else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A)
            {
                AdjustOptionFromInput(-1f);
            }
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D)
            {
                AdjustOptionFromInput(1f);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                _audio?.PlaySfx("ui_click", 0.65f);
                _game.ActivateOptionsRow();
            }
            else if (key == ConsoleKey.Escape || key == ConsoleKey.Backspace)
            {
                _game.CloseOptions();
                _audio?.PlaySfx("ui_click", 0.65f);
            }
        }

        /// <summary>
        /// Adjusts the option from input using the specified direction
        /// </summary>
        /// <param name="direction">The direction</param>
        private void AdjustOptionFromInput(float direction)
        {
            int row = _game.OptionsRowIndex;
            if (row >= 0 && row <= 2)
            {
                _game.AdjustOption(row, direction * 0.1f);
            }
            else if (row == 3)
            {
                _game.AdjustOption(row, direction);
            }
        }

        /// <summary>
        /// Handles the playing key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandlePlayingKey(ConsoleKey key)
        {
            if (_game.Panel != SurvivalPanel.None)
            {
                HandlePanelKey(key);
                return;
            }

            if (_game.PlacementActive)
            {
                if (key == ConsoleKey.Escape)
                {
                    _game.CancelPlacement();
                    _audio?.PlaySfx("ui_click", 0.55f);
                }
                else if (key == ConsoleKey.R)
                {
                    _game.RotatePlacement();
                }

                return;
            }

            if (key == ConsoleKey.Escape)
            {
                _game.Pause();
                _audio?.PlaySfx("ui_click", 0.6f);
                return;
            }

            if (key == ConsoleKey.I || key == ConsoleKey.Tab)
            {
                _game.ToggleInventory();
                return;
            }

            if (key == ConsoleKey.C)
            {
                _game.ToggleCrafting();
                return;
            }

            if (key == ConsoleKey.B)
            {
                _game.ToggleBuildPanel();
                return;
            }

            if (key == ConsoleKey.M)
            {
                _game.ToggleMapPanel();
                return;
            }

            if (key == ConsoleKey.Spacebar)
            {
                _game.TryAttack();
            }
            else if (key == ConsoleKey.Q)
            {
                _game.TryDodge();
            }
            else if (key == ConsoleKey.F)
            {
                _game.UseSelectedHotbarItem();
            }
            else if (key >= ConsoleKey.D1 && key <= ConsoleKey.D8)
            {
                _game.SelectHotbar((int) (key - ConsoleKey.D1));
            }
            else if (key >= ConsoleKey.NumPad1 && key <= ConsoleKey.NumPad8)
            {
                _game.SelectHotbar((int) (key - ConsoleKey.NumPad1));
            }
        }

        /// <summary>
        /// Handles the panel key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandlePanelKey(ConsoleKey key)
        {
            if (key == ConsoleKey.Escape || key == ConsoleKey.Backspace)
            {
                _game.ClosePanel();
                _audio?.PlaySfx("ui_click", 0.55f);
                return;
            }

            switch (_game.Panel)
            {
                case SurvivalPanel.Inventory:
                    HandleInventoryKey(key);
                    break;
                case SurvivalPanel.Crafting:
                    HandleCraftingKey(key);
                    break;
                case SurvivalPanel.Build:
                    HandleBuildKey(key);
                    break;
                case SurvivalPanel.Map:
                    if (key == ConsoleKey.M)
                    {
                        _game.ClosePanel();
                    }

                    break;
                case SurvivalPanel.Campfire:
                case SurvivalPanel.Furnace:
                    HandleStationKey(key);
                    break;
                case SurvivalPanel.Storage:
                    if (key == ConsoleKey.E)
                    {
                        _game.ClosePanel();
                    }

                    break;
            }
        }

        /// <summary>
        /// Handles the inventory key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleInventoryKey(ConsoleKey key)
        {
            if (key == ConsoleKey.I || key == ConsoleKey.Tab)
            {
                _game.ClosePanel();
                return;
            }

            int current = _game.SelectedInventorySlot;
            if (current < 0)
            {
                current = 0;
            }

            int col = current % 8;
            int row = current / 8;
            if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A)
            {
                col = (col + 7) % 8;
            }
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D)
            {
                col = (col + 1) % 8;
            }
            else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                row = (row + 2) % 3;
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                row = (row + 1) % 3;
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar || key == ConsoleKey.F)
            {
                _game.UseInventorySlot(current);
                return;
            }
            else if (key == ConsoleKey.X)
            {
                _game.DropInventorySlot(current);
                return;
            }
            else if (key == ConsoleKey.R)
            {
                _game.RepairInventorySlot(current);
                return;
            }
            else
            {
                return;
            }

            _game.SelectInventorySlot(row * 8 + col);
        }

        /// <summary>
        /// Handles the crafting key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleCraftingKey(ConsoleKey key)
        {
            if (key == ConsoleKey.C)
            {
                _game.ClosePanel();
            }
            else if (key == ConsoleKey.LeftArrow || key == ConsoleKey.A)
            {
                _game.MoveCraftingCategory(-1);
            }
            else if (key == ConsoleKey.RightArrow || key == ConsoleKey.D)
            {
                _game.MoveCraftingCategory(1);
            }
            else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _game.MoveRecipeSelection(-1);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.MoveRecipeSelection(1);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                _game.TryCraftSelectedRecipe();
            }
        }

        /// <summary>
        /// Handles the build key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleBuildKey(ConsoleKey key)
        {
            if (key == ConsoleKey.B)
            {
                _game.ClosePanel();
            }
            else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _game.MoveBuildSelection(-1);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.MoveBuildSelection(1);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                _game.BeginPlacement(_game.GetSelectedBuildStructure());
            }
        }

        /// <summary>
        /// Handles the station key using the specified key
        /// </summary>
        /// <param name="key">The key</param>
        private void HandleStationKey(ConsoleKey key)
        {
            if (key == ConsoleKey.E)
            {
                _game.ClosePanel();
            }
            else if (key == ConsoleKey.UpArrow || key == ConsoleKey.W)
            {
                _game.MoveStationRecipeSelection(-1);
            }
            else if (key == ConsoleKey.DownArrow || key == ConsoleKey.S)
            {
                _game.MoveStationRecipeSelection(1);
            }
            else if (key == ConsoleKey.Enter || key == ConsoleKey.Spacebar)
            {
                _game.TryStartSelectedStationRecipe();
            }
        }

        /// <summary>
        /// Handles the pointer
        /// </summary>
        private void HandlePointer()
        {
            if (Context?.Pointer == null || !Context.Pointer.HasData || !_mouseValid)
            {
                return;
            }

            bool left = Context.Pointer.WasPressed(PointerButton.Left);
            bool right = Context.Pointer.WasPressed(PointerButton.Right);
            if (!left && !right)
            {
                return;
            }

            if (_game.Screen == SurvivalScreen.Options)
            {
                if (left)
                {
                    HandleOptionsClick();
                }

                return;
            }

            if (_game.Screen != SurvivalScreen.Playing)
            {
                if (left)
                {
                    UiMenu menu = _game.ActiveMenu();
                    int hit = SurvivalUiLayout.HitTestMenu(menu, _mouseX, _mouseY, _game.Screen);
                    if (hit >= 0)
                    {
                        menu.Select(hit);
                        _audio?.PlaySfx("ui_click", 0.7f);
                        _game.MenuActivate();
                    }
                }

                return;
            }

            if (_game.Panel != SurvivalPanel.None)
            {
                HandlePanelPointer(left, right);
                return;
            }

            if (_game.PlacementActive)
            {
                if (right)
                {
                    _game.CancelPlacement();
                    return;
                }

                if (left)
                {
                    HandleWorldLeftClick();
                }

                return;
            }

            if (left)
            {
                HandleWorldLeftClick();
            }
        }

        /// <summary>
        /// Handles the options click
        /// </summary>
        private void HandleOptionsClick()
        {
            for (int row = 0; row < 4; row++)
            {
                if (SurvivalUiLayout.OptionMinus(row).Contains(_mouseX, _mouseY))
                {
                    _game.SelectOptionsRow(row);
                    _game.AdjustOption(row, row == 3 ? -1f : -0.1f);
                    return;
                }

                if (SurvivalUiLayout.OptionPlus(row).Contains(_mouseX, _mouseY))
                {
                    _game.SelectOptionsRow(row);
                    _game.AdjustOption(row, row == 3 ? 1f : 0.1f);
                    return;
                }

                if (SurvivalUiLayout.OptionRow(row).Contains(_mouseX, _mouseY))
                {
                    _game.SelectOptionsRow(row);
                    _audio?.PlaySfx("ui_click", 0.4f);
                    return;
                }
            }

            if (SurvivalUiLayout.OptionsBackButton.Contains(_mouseX, _mouseY) ||
                SurvivalUiLayout.OptionRow(4).Contains(_mouseX, _mouseY))
            {
                _game.SelectOptionsRow(4);
                _game.CloseOptions();
                _audio?.PlaySfx("ui_click", 0.65f);
            }
        }

        /// <summary>
        /// Handles the panel pointer using the specified left
        /// </summary>
        /// <param name="left">The left</param>
        /// <param name="right">The right</param>
        private void HandlePanelPointer(bool left, bool right)
        {
            SurvivalUiRect panelRect = CurrentPanelRect();
            if (left && SurvivalUiLayout.CloseButton(panelRect).Contains(_mouseX, _mouseY))
            {
                _game.ClosePanel();
                _audio?.PlaySfx("ui_click", 0.55f);
                return;
            }

            switch (_game.Panel)
            {
                case SurvivalPanel.Inventory:
                {
                    for (int i = 0; i < _game.Player.Inventory.Capacity; i++)
                    {
                        if (SurvivalUiLayout.InventorySlot(i).Contains(_mouseX, _mouseY))
                        {
                            _game.HandleInventorySlotClick(i, right);
                            return;
                        }
                    }

                    if (left && SurvivalUiLayout.ArmorSlotRect.Contains(_mouseX, _mouseY))
                    {
                        _game.UnequipArmor();
                        return;
                    }

                    int sel = _game.SelectedInventorySlot;
                    if (left && SurvivalUiLayout.InventoryUseButton.Contains(_mouseX, _mouseY))
                    {
                        if (sel >= 0)
                        {
                            _game.UseInventorySlot(sel);
                        }

                        return;
                    }

                    if (left && SurvivalUiLayout.InventoryDropButton.Contains(_mouseX, _mouseY))
                    {
                        if (sel >= 0)
                        {
                            _game.DropInventorySlot(sel);
                        }

                        return;
                    }

                    if (left && SurvivalUiLayout.InventoryRepairButton.Contains(_mouseX, _mouseY))
                    {
                        if (sel >= 0 && !_game.RepairInventorySlot(sel))
                        {
                            _game.RepairEquippedArmor();
                        }

                        return;
                    }

                    if (left && SurvivalUiLayout.InventoryUnequipButton.Contains(_mouseX, _mouseY))
                    {
                        _game.UnequipArmor();
                    }

                    break;
                }
                case SurvivalPanel.Crafting:
                {
                    for (int i = 0; i < 3; i++)
                    {
                        if (left && SurvivalUiLayout.CraftCategoryTab(i).Contains(_mouseX, _mouseY))
                        {
                            _game.SetCraftingCategory((RecipeCategory) i);
                            return;
                        }
                    }

                    int scroll = GetRecipeScrollOffset();
                    for (int row = 0; row < 9; row++)
                    {
                        int index = scroll + row;
                        if (index >= _game.DisplayedRecipes.Count)
                        {
                            break;
                        }

                        if (left && SurvivalUiLayout.CraftRecipeRow(row).Contains(_mouseX, _mouseY))
                        {
                            _game.SelectRecipeIndex(index);
                            return;
                        }
                    }

                    if (left && SurvivalUiLayout.CraftButton.Contains(_mouseX, _mouseY))
                    {
                        _game.TryCraftSelectedRecipe();
                    }

                    break;
                }
                case SurvivalPanel.Build:
                {
                    for (int i = 0; i < StructureCatalog.Order.Length; i++)
                    {
                        if (left && SurvivalUiLayout.BuildRow(i).Contains(_mouseX, _mouseY))
                        {
                            _game.SelectBuildIndex(i);
                            return;
                        }
                    }

                    if (left && SurvivalUiLayout.BuildPlaceButton.Contains(_mouseX, _mouseY))
                    {
                        _game.BeginPlacement(_game.GetSelectedBuildStructure());
                    }

                    break;
                }
                case SurvivalPanel.Storage:
                {
                    if (!left || _game.OpenStructure == null || _game.OpenStructure.Storage == null)
                    {
                        break;
                    }

                    int chestCap = _game.OpenStructure.Storage.Capacity;
                    for (int i = 0; i < chestCap; i++)
                    {
                        if (SurvivalUiLayout.ChestSlot(i).Contains(_mouseX, _mouseY))
                        {
                            _game.WithdrawFromChest(i);
                            return;
                        }
                    }

                    for (int i = 0; i < _game.Player.Inventory.Capacity; i++)
                    {
                        if (SurvivalUiLayout.StorageInventorySlot(i).Contains(_mouseX, _mouseY))
                        {
                            _game.DepositToChest(i);
                            return;
                        }
                    }

                    break;
                }
                case SurvivalPanel.Campfire:
                case SurvivalPanel.Furnace:
                {
                    if (!left)
                    {
                        break;
                    }

                    for (int i = 0; i < _game.StationRecipes.Count; i++)
                    {
                        if (SurvivalUiLayout.StationRecipeRow(i).Contains(_mouseX, _mouseY))
                        {
                            _game.SelectStationRecipeIndex(i);
                            return;
                        }
                    }

                    if (SurvivalUiLayout.StationStartButton.Contains(_mouseX, _mouseY))
                    {
                        _game.TryStartSelectedStationRecipe();
                    }

                    break;
                }
            }
        }

        /// <summary>
        /// Handles the world left click
        /// </summary>
        private void HandleWorldLeftClick()
        {
            float wx = ScreenToWorldX(_mouseX);
            float wy = ScreenToWorldY(_mouseY);
            if (_game.PlacementActive)
            {
                _game.TryConfirmPlacement(wx, wy);
            }
            else
            {
                _game.SetMoveInput(0f, 0f);
                _game.TryAttack();
            }
        }

        /// <summary>
        /// Screens the to world x using the specified screen x
        /// </summary>
        /// <param name="screenX">The screen</param>
        /// <returns>The float</returns>
        internal float ScreenToWorldX(float screenX)
        {
            return screenX + _game.CameraX - SurvivalConfig.DesignWidth * 0.5f;
        }

        /// <summary>
        /// Screens the to world y using the specified screen y
        /// </summary>
        /// <param name="screenY">The screen</param>
        /// <returns>The float</returns>
        internal float ScreenToWorldY(float screenY)
        {
            return screenY + _game.CameraY - SurvivalConfig.DesignHeight * 0.5f;
        }

        /// <summary>
        /// Currents the panel rect
        /// </summary>
        /// <returns>The survival ui rect</returns>
        private SurvivalUiRect CurrentPanelRect()
        {
            switch (_game.Panel)
            {
                case SurvivalPanel.Inventory:
                    return SurvivalUiLayout.InventoryPanel;
                case SurvivalPanel.Crafting:
                    return SurvivalUiLayout.CraftingPanel;
                case SurvivalPanel.Build:
                    return SurvivalUiLayout.BuildPanel;
                case SurvivalPanel.Map:
                    return SurvivalUiLayout.MapPanel;
                case SurvivalPanel.Storage:
                    return SurvivalUiLayout.StoragePanel;
                case SurvivalPanel.Campfire:
                case SurvivalPanel.Furnace:
                    return SurvivalUiLayout.StationPanel;
                default:
                    return SurvivalUiLayout.InventoryPanel;
            }
        }

        /// <summary>
        /// Gets the recipe scroll offset
        /// </summary>
        /// <returns>The int</returns>
        private int GetRecipeScrollOffset()
        {
            int count = _game.DisplayedRecipes.Count;
            if (count <= 9)
            {
                return 0;
            }

            return Math.Max(0, Math.Min(count - 9, _game.SelectedRecipeIndex - 4));
        }

        /// <summary>
        /// Updates the music
        /// </summary>
        private void UpdateMusic()
        {
            if (_audio == null)
            {
                return;
            }

            if (_game.Screen == SurvivalScreen.Playing || _game.Screen == SurvivalScreen.Paused ||
                _game.Screen == SurvivalScreen.Death)
            {
                _audio.SetMusic(_game.Clock.IsDuskOrNight ? "music_night" : "music_day");
                _audio.SetAmbience(_game.Weather.IsRaining ? "amb_rain" : string.Empty);
            }
            else
            {
                _audio.SetMusic("music_day");
                _audio.SetAmbience(string.Empty);
            }
        }

        /// <summary>
        /// Caches the volumes
        /// </summary>
        private void CacheVolumes()
        {
            _lastMaster = _game.Settings.MasterVolume;
            _lastMusic = _game.Settings.MusicVolume;
            _lastSfx = _game.Settings.SfxVolume;
        }

        /// <summary>
        /// Syncs the audio settings
        /// </summary>
        private void SyncAudioSettings()
        {
            if (_audio == null)
            {
                return;
            }

            SurvivalSettings settings = _game.Settings;
            if (Math.Abs(settings.MasterVolume - _lastMaster) > 0.0001f ||
                Math.Abs(settings.MusicVolume - _lastMusic) > 0.0001f ||
                Math.Abs(settings.SfxVolume - _lastSfx) > 0.0001f)
            {
                CacheVolumes();
                _audio.ApplySettings(settings);
            }
        }

        /// <summary>
        /// Toggles the fullscreen
        /// </summary>
        private void ToggleFullscreen()
        {
            if (Context?.GraphicManager == null)
            {
                return;
            }

            Context.GraphicManager.SetFullscreen(!Context.GraphicManager.IsFullscreen);
        }

        /// <summary>
        /// Gets the image using the specified resource
        /// </summary>
        /// <param name="resource">The resource</param>
        /// <returns>The loaded</returns>
        private Image GetImage(string resource)
        {
            if (string.IsNullOrEmpty(resource))
            {
                return null;
            }

            if (_images.TryGetValue(resource, out Image cached))
            {
                return cached;
            }

            Image loaded = TryLoadImage(resource);
            _images[resource] = loaded;
            return loaded;
        }
    }
}
