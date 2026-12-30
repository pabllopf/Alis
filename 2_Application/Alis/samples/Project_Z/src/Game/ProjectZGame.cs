// --------------------------------------------------------------------------
//  File:ProjectZGame.cs
//  Alis: PROJECT Z - main simulation orchestrator, time, input, actions, survival, zombies, NPCs, vehicles, events, saving and death
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The project game class
    /// </summary>
    public sealed class ProjectZGame
    {
        /// <summary>
        /// The game event
        /// </summary>
        private readonly List<GameEvent> _events = new List<GameEvent>();
        /// <summary>
        /// The accumulator
        /// </summary>
        private double _accumulator;
        /// <summary>
        /// The move
        /// </summary>
        private float _moveX, _moveY;
        /// <summary>
        /// The sneak
        /// </summary>
        private bool _sprint, _sneak;
        /// <summary>
        /// The explore timer
        /// </summary>
        private float _exploreTimer;
        /// <summary>
        /// The autosave timer
        /// </summary>
        private float _autosaveTimer;
        /// <summary>
        /// The project game options
        /// </summary>
        private ProjectZGameOptions _options = new ProjectZGameOptions();

        /// <summary>
        /// Gets or sets the value of the world
        /// </summary>
        public WorldState World { get; private set; }
        /// <summary>
        /// Gets the value of the options
        /// </summary>
        public ProjectZGameOptions Options => _options;
        /// <summary>
        /// Gets or sets the value of the chunks
        /// </summary>
        public ChunkManager Chunks { get; private set; } = new ChunkManager();
        /// <summary>
        /// Gets or sets the value of the paused
        /// </summary>
        public bool Paused { get; set; }
        /// <summary>
        /// The empty
        /// </summary>
        public string SaveDirectory = string.Empty;
        /// <summary>
        /// The autosave interval seconds
        /// </summary>
        public float AutosaveIntervalSeconds = 90f;
        /// <summary>
        /// Gets or sets the value of the last autosave failed
        /// </summary>
        public bool LastAutosaveFailed { get; private set; }
        /// <summary>
        /// Gets the value of the run ended
        /// </summary>
        public bool RunEnded => World != null && World.RunEnded;

        /// <summary>
        /// Initializes a new instance of the <see cref="ProjectZGame"/> class
        /// </summary>
        private ProjectZGame() { }

        /// <summary>
        /// Creates the new using the specified options
        /// </summary>
        /// <param name="options">The options</param>
        /// <returns>The game</returns>
        public static ProjectZGame CreateNew(ProjectZGameOptions options)
        {
            options = options != null ? options.Clone() : new ProjectZGameOptions();
            ulong seed = options.UseCustomSeed ? options.Seed : ((ulong)DateTime.UtcNow.Ticks ^ 0xA5A5A5A55A5A5A5AUL);
            if (seed == 0UL) seed = 20260417UL;
            ProjectZRules rules = options.BuildRules();
            WorldState world = CityGenerator.Generate(rules, seed, "Willow Creek", options.PlayerName, options.Profession, options.Traits);
            ProjectZGame game = new ProjectZGame { World = world, _options = options };
            world.LastProcessedHourIndex = (float)Math.Floor(world.Time.TotalHours);
            game.Chunks.Update(world, world.Player.TileX, world.Player.TileY);
            game._exploreTimer = 0.4f;
            game._events.Add(new GameEvent { Type = GameEventType.Info, Message = "Day 1, 08:00. You wake in a quiet house. The city is falling silent.", X = world.Player.X, Y = world.Player.Y, Success = true });
            game._events.Add(new GameEvent { Type = GameEventType.Info, Message = "Search containers (E), gather water and supplies, barricade a room and survive the night.", X = world.Player.X, Y = world.Player.Y, Success = true });
            return game;
        }

        /// <summary>
        /// Creates the loaded world using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="options">The options</param>
        /// <returns>The game</returns>
        public static ProjectZGame FromLoadedWorld(WorldState world, ProjectZGameOptions options)
        {
            ProjectZGame game = new ProjectZGame { World = world, _options = options ?? OptionsFromWorld(world) };
            world.ActiveAction = world.ActiveAction ?? new PendingAction();
            if (world.ReadBookIds == null) world.ReadBookIds = new List<string>();
            if (world.LastProcessedHourIndex < 0f) world.LastProcessedHourIndex = (float)Math.Floor(world.Time.TotalHours);
            if (world.Player != null) world.Player.EnsureBody();
            if (world.Survivors != null)
                for (int i = 0; i < world.Survivors.Count; i++) world.Survivors[i]?.Character?.EnsureBody();
            game.Chunks.Update(world, world.Player.TileX, world.Player.TileY);
            return game;
        }

        /// <summary>
        /// Optionses the from world using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The </returns>
        public static ProjectZGameOptions OptionsFromWorld(WorldState world)
        {
            ProjectZGameOptions o = new ProjectZGameOptions();
            if (world == null) return o;
            if (world.Player != null)
            {
                o.PlayerName = world.Player.Name; o.Profession = world.Player.Profession; o.Traits = new List<TraitType>(world.Player.Traits ?? new List<TraitType>());
            }
            o.Mode = world.Rules.Mode; o.UseCustomSeed = true; o.Seed = world.Seed;
            o.TimeMinutesPerSecond = world.Rules.TimeMinutesPerSecond; o.InfectionEnabled = world.Rules.InfectionEnabled;
            o.LootAbundance = world.Rules.LootAbundance; o.ZombiePopulationMultiplier = world.Rules.ZombiePopulationMultiplier;
            o.NeedRateScale = world.Rules.NeedRateScale; o.ZombieDamageScale = world.Rules.ZombieDamageScale;
            o.DayNightEnabled = world.Rules.DayNightEnabled; o.WeatherEnabled = world.Rules.WeatherEnabled;
            o.EventsEnabled = world.Rules.EventsEnabled; o.HordesEnabled = world.Rules.HordesEnabled;
            o.ManualSaveAllowed = world.Rules.ManualSaveAllowed; o.AllowNewCharacterAfterDeath = world.Rules.AllowNewCharacterAfterDeath;
            return o;
        }

        /// <summary>
        /// Sets the move input using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="sprint">The sprint</param>
        /// <param name="sneak">The sneak</param>
        public void SetMoveInput(float x, float y, bool sprint, bool sneak)
        {
            _moveX = x; _moveY = y; _sprint = sprint; _sneak = sneak;
        }

        /// <summary>
        /// Drains the events using the specified destination
        /// </summary>
        /// <param name="destination">The destination</param>
        public void DrainEvents(List<GameEvent> destination)
        {
            if (destination == null) { _events.Clear(); return; }
            for (int i = 0; i < _events.Count; i++) destination.Add(_events[i]);
            _events.Clear();
        }

        /// <summary>
        /// Emits the type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="message">The message</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="success">The success</param>
        /// <param name="value">The value</param>
        private void Emit(GameEventType type, string message, float x, float y, bool success = true, int value = 0)
        {
            _events.Add(new GameEvent { Type = type, Message = message ?? string.Empty, X = x, Y = y, Success = success, Value = value });
        }

        /// <summary>
        /// Updates the delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        public void Update(double deltaTime)
        {
            if (Paused || World == null || World.RunEnded) return;
            if (double.IsNaN(deltaTime) || deltaTime <= 0.0) return;
            double dt = Math.Min(deltaTime, 0.25);
            _accumulator += dt;
            int steps = 0;
            while (_accumulator >= ProjectZConstants.FixedStep && steps < 16 && !World.RunEnded)
            {
                Step((float)ProjectZConstants.FixedStep);
                _accumulator -= ProjectZConstants.FixedStep;
                steps++;
            }
            if (steps >= 16) _accumulator = 0.0;
        }

        /// <summary>
        /// Steps the dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void Step(float dt)
        {
            WorldState w = World;
            CharacterState p = w.Player;
            if (p == null) return;
            if (p.IsDead) { HandlePlayerDeath(); return; }
            float gameHours = (float)(dt * w.Rules.TimeMinutesPerSecond / 60.0);
            TimeSystem.AdvanceHours(w, gameHours);
            WeatherSystem.Update(w, gameHours);
            UtilitiesSystem.Update(w, gameHours, dt);

            if (p.AttackCooldown > 0f) p.AttackCooldown = Math.Max(0f, p.AttackCooldown - dt);
            if (p.ActionCooldown > 0f) p.ActionCooldown = Math.Max(0f, p.ActionCooldown - dt);
            if (p.ExposureCooldown > 0f) p.ExposureCooldown = Math.Max(0f, p.ExposureCooldown - dt);

            if (w.ActiveAction.Kind != ActionKind.None)
            {
                w.ActiveAction.Elapsed += dt;
                if (w.ActiveAction.Elapsed >= w.ActiveAction.Duration) CompleteActiveAction();
                if (p.IsDead || w.RunEnded) return;
            }
            bool rooted = w.ActiveAction.Kind != ActionKind.None || p.Survival.IsSleeping;
            float throttle = p.IsInVehicle ? -_moveY : 0f, steer = p.IsInVehicle ? _moveX : 0f;
            VehicleSystem.Update(w, dt, throttle, steer, _events);
            if (p.IsInVehicle)
            {
                Vehicle v = w.GetVehicle(p.VehicleId);
                if (v != null) { p.X = v.X; p.Y = v.Y; }
                p.IsRunning = false; p.IsSprinting = false; p.IsSneaking = false; p.Animation = "drive";
            }
            else if (!rooted)
            {
                UpdatePlayerOnFoot(dt);
            }
            else if (w.ActiveAction.Kind != ActionKind.None) p.Animation = w.ActiveAction.Kind == ActionKind.SearchContainer || w.ActiveAction.Kind == ActionKind.Forage || w.ActiveAction.Kind == ActionKind.Harvest ? "pickup" : "action";

            // Player physiology.
            SurvivalSystem.Tick(w, p, gameHours);
            HealthSystem.Tick(w, p, gameHours);
            FoodSystem.TickInventorySpoilage(w, p.Inventory, gameHours, false);
            if (p.IsDead) { HandlePlayerDeath(); return; }

            // Autonomous survivors.
            for (int i = 0; i < w.Survivors.Count; i++)
            {
                Survivor sv = w.Survivors[i];
                if (sv?.Character == null || sv.Character.IsDead) continue;
                SurvivalSystem.Tick(w, sv.Character, gameHours);
                HealthSystem.Tick(w, sv.Character, gameHours);
                FoodSystem.TickInventorySpoilage(w, sv.Character.Inventory, gameHours, false);
            }
            SurvivorSystem.Update(w, dt, _events);

            ZombieSystem.Update(w, gameHours, dt, _events, false);
            EventSystem.Update(w, gameHours, dt, _events);
            RadioSystem.Update(w, gameHours, dt, _events);

            // Hourly world simulation (containers, crops, environment).
            float currentHour = (float)Math.Floor(w.Time.TotalHours);
            if (currentHour > w.LastProcessedHourIndex + 0.001f)
            {
                float hoursPassed = Math.Min(24f, currentHour - w.LastProcessedHourIndex);
                int whole = (int)Math.Floor(hoursPassed);
                if (whole >= 1)
                {
                    FoodSystem.TickWorldContainerSpoilage(w, whole);
                    GatheringSystem.TickCrops(w, whole);
                }
                w.LastProcessedHourIndex = currentHour;
            }

            if (p.IsDead) { HandlePlayerDeath(); return; }
            w.PlaytimeSeconds += dt;
            w.SimulationHours += gameHours;

            _exploreTimer -= dt;
            if (_exploreTimer <= 0f)
            {
                _exploreTimer = 0.45f;
                Chunks.Update(w, p.TileX, p.TileY);
                Chunks.MarkExplored(w, p.TileX, p.TileY);
                DiscoverNearbyBuildings(w, p);
                if (p.IsInVehicle)
                {
                    Vehicle v = w.GetVehicle(p.VehicleId);
                    if (v != null && v.EngineOn && w.Rng.Chance(0.25f)) SurvivalSystem.AddStress(p, 0.04f);
                }
            }

            if (AutosaveIntervalSeconds > 0f && !string.IsNullOrEmpty(SaveDirectory) && !w.RunEnded)
            {
                _autosaveTimer += dt;
                if (_autosaveTimer >= AutosaveIntervalSeconds)
                {
                    _autosaveTimer = 0f;
                    LastAutosaveFailed = !ProjectZSaveSystem.Save(SaveDirectory, "autosave", this, true, out string error);
                    if (!LastAutosaveFailed) Emit(GameEventType.Save, "Autosaved.", p.X, p.Y, true);
                }
            }
        }

        /// <summary>
        /// Updates the player on foot using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdatePlayerOnFoot(float dt)
        {
            WorldState w = World;
            CharacterState p = w.Player;
            float ts = ProjectZConstants.TileSize;
            float len = (float)Math.Sqrt(_moveX * _moveX + _moveY * _moveY);
            if (len < 0.01f)
            {
                p.IsRunning = false; p.IsSprinting = false; p.IsSneaking = false; p.Animation = "idle"; p.AnimTime += dt;
                return;
            }
            float nx = _moveX / len, ny = _moveY / len;
            p.FacingX = nx; p.FacingY = ny;
            bool sneak = _sneak;
            bool sprint = _sprint && !sneak && p.Survival.Stamina > 2f;
            bool running = !sneak;
            float baseSpeed = sneak ? 1.70f : sprint ? 4.65f : 3.15f;
            if (p.Survival.Stamina <= 10f) baseSpeed *= 0.82f;
            if (sprint)
            {
                SurvivalSystem.RecordExertion(p, 9.0f * dt, 10.5f * dt);
                SkillSystem.GainXp(p, SkillType.Endurance, 0.35f * dt);
                SkillSystem.GainXp(p, SkillType.Speed, 0.25f * dt);
                if (p.Survival.Stamina <= 1f) { sprint = false; running = false; Emit(GameEventType.Warning, "You are out of breath.", p.X, p.Y, false); }
            }
            float speed = baseSpeed * SurvivalSystem.GetMoveSpeedMultiplier(w, p);
            Tile under = w.TileAt(p.TileX, p.TileY);
            if (under != null && under.Kind == TileKind.Window && under.Broken) speed *= 0.55f;
            float vx = nx * speed * ts * dt, vy = ny * speed * ts * dt;
            bool moved = GridNavigation.MoveCharacter(w, p, vx, vy, 0.30f, false);
            if (moved)
            {
                w.TotalDistanceWalked += speed * dt;
                p.StepTimer -= dt;
                if (p.StepTimer <= 0f)
                {
                    float noiseBase = 4.0f; // stance multiplier inside GetNoiseMultiplier separates sneak, walk/run and sprint.
                    float radius = noiseBase * SurvivalSystem.GetNoiseMultiplier(p);
                    p.StepTimer = sneak ? 0.52f : sprint ? 0.22f : 0.33f;
                    ZombieSystem.EmitNoise(w, p.X, p.Y, radius, sprint ? 0.6f : 0.35f, sprint ? NoiseType.Run : NoiseType.Footstep, 0.16f);
                }
            }
            p.IsSneaking = sneak; p.IsSprinting = sprint; p.IsRunning = running && !sprint;
            p.Animation = sneak ? "sneak" : sprint ? "sprint" : moved ? "run" : "idle";
            p.AnimTime += dt;
        }

        /// <summary>
        /// Discovers the nearby buildings using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        private void DiscoverNearbyBuildings(WorldState w, CharacterState p)
        {
            float ts = ProjectZConstants.TileSize;
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                Building b = w.Buildings[i];
                if (p.TileX >= b.X && p.TileX < b.X + b.W && p.TileY >= b.Y && p.TileY < b.Y + b.H)
                {
                    b.Discovered = true; b.Visited = true;
                    if (b.AlarmActive) SurvivalSystem.AddStress(p, 0.08f);
                    continue;
                }
                if (b.Discovered) continue;
                float bx = (b.X + b.W * 0.5f) * ts, by = (b.Y + b.H * 0.5f) * ts;
                if (GridNavigation.DistanceTiles(p.X, p.Y, bx, by) <= 9.5f * ts) b.Discovered = true;
            }
        }

        /// <summary>
        /// Handles the player death
        /// </summary>
        private void HandlePlayerDeath()
        {
            WorldState w = World;
            if (w == null || w.RunEnded) return;
            CharacterState p = w.Player;
            p.Survival.IsSleeping = false;
            if (p.IsInVehicle)
            {
                Vehicle v = w.GetVehicle(p.VehicleId);
                if (v != null) { v.EngineOn = false; v.Occupied = false; v.Speed = 0f; }
                p.IsInVehicle = false; p.VehicleId = -1;
            }
            w.ActiveAction = new PendingAction();
            w.LastDeathCause = p.DeathCause == DeathCause.None ? DeathCause.Other : p.DeathCause;
            w.RunEnded = true;
            w.Deaths++;
            Emit(GameEventType.Death, p.Name + " died: " + w.LastDeathCause + ". The world will remember what you changed.", p.X, p.Y, false);
            if (!string.IsNullOrEmpty(SaveDirectory))
                ProjectZSaveSystem.Save(SaveDirectory, "autosave", this, true, out _);
        }

        // ------------------------------------------------------------------
        //  Timed actions
        // ------------------------------------------------------------------

        /// <summary>
        /// Cans the start action
        /// </summary>
        /// <returns>The bool</returns>
        private bool CanStartAction()
        {
            CharacterState p = World.Player;
            if (p == null || p.IsDead || World.RunEnded) return false;
            if (p.IsInVehicle) { Emit(GameEventType.Warning, "Exit the vehicle first.", p.X, p.Y, false); return false; }
            if (World.ActiveAction != null && World.ActiveAction.Kind != ActionKind.None) { Emit(GameEventType.Warning, "Finish or cancel the current action first.", p.X, p.Y, false); return false; }
            if (p.Survival.IsSleeping) { Emit(GameEventType.Warning, "You are asleep.", p.X, p.Y, false); return false; }
            return true;
        }

        /// <summary>
        /// Starts the action using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="label">The label</param>
        /// <param name="duration">The duration</param>
        /// <param name="targetId">The target id</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <param name="recipeId">The recipe id</param>
        /// <param name="itemId">The item id</param>
        /// <param name="injuryIndex">The injury index</param>
        /// <param name="bodyPart">The body part</param>
        /// <param name="extra">The extra</param>
        private void StartAction(ActionKind kind, string label, float duration, int targetId = -1, int tileX = -1, int tileY = -1, string recipeId = "", string itemId = "", int injuryIndex = -1, BodyPart bodyPart = BodyPart.Torso, int extra = -1)
        {
            World.ActiveAction = new PendingAction
            {
                Kind = kind, Label = label, Duration = Math.Max(0.25f, duration), Elapsed = 0f, TargetId = targetId,
                TileX = tileX, TileY = tileY, RecipeId = recipeId ?? string.Empty, ItemId = itemId ?? string.Empty,
                InjuryIndex = injuryIndex, BodyPart = bodyPart, Extra = extra
            };
            Emit(GameEventType.Info, label, World.Player.X, World.Player.Y, true);
        }

        /// <summary>
        /// Cancels the action
        /// </summary>
        public void CancelAction()
        {
            if (World.ActiveAction == null || World.ActiveAction.Kind == ActionKind.None) return;
            World.ActiveAction = new PendingAction();
            Emit(GameEventType.Info, "Action cancelled.", World.Player.X, World.Player.Y, true);
        }

        /// <summary>
        /// Completes the active action
        /// </summary>
        private void CompleteActiveAction()
        {
            PendingAction action = World.ActiveAction;
            World.ActiveAction = new PendingAction();
            CharacterState p = World.Player;
            float ts = ProjectZConstants.TileSize;
            switch (action.Kind)
            {
                case ActionKind.SearchContainer:
                {
                    WorldContainer container = World.GetContainer(action.TargetId);
                    if (container == null || GridNavigation.DistanceTiles(p.X, p.Y, (container.TileX + 0.5f) * ts, (container.TileY + 0.5f) * ts) > 2.8f * ts) { Emit(GameEventType.Warning, "You moved away from the container.", p.X, p.Y, false); break; }
                    container.Searched = true;
                    SkillSystem.GainXp(p, SkillType.Foraging, 10f);
                    Emit(GameEventType.Loot, "Searched " + container.Name + (container.Items.Count == 0 ? " - empty." : " - " + container.Items.Count + " item stack(s)."), p.X, p.Y, true);
                    break;
                }
                case ActionKind.Craft:
                {
                    CraftingSystem.Craft(World, p, action.RecipeId, _events);
                    break;
                }
                case ActionKind.Build:
                    ConstructionSystem.Build(World, p, (ConstructionType)action.Extra, action.TileX, action.TileY, _events);
                    break;
                case ActionKind.TreatInjury:
                {
                    BodyPartState part = p.GetBodyPart(action.BodyPart);
                    Injury injury = null;
                    for (int i = 0; i < part.Injuries.Count; i++) if (part.Injuries[i].Id == action.InjuryIndex) { injury = part.Injuries[i]; break; }
                    if (injury == null) { Emit(GameEventType.Warning, "The wound is no longer there.", p.X, p.Y, false); break; }
                    if (HealthSystem.TreatInjury(World, p, action.BodyPart, injury, action.ItemId)) Emit(GameEventType.Info, "Treated " + EnumNames.InjuryName(injury.Type) + " with " + (ItemDatabase.Get(action.ItemId)?.Name ?? action.ItemId) + ".", p.X, p.Y, true);
                    else Emit(GameEventType.Warning, "Treatment failed - item missing or invalid.", p.X, p.Y, false);
                    break;
                }
                case ActionKind.Cook:
                {
                    if (FoodSystem.Cook(World, p, action.RecipeId, out string msg)) Emit(GameEventType.Crafted, msg, p.X, p.Y, true);
                    else Emit(GameEventType.Warning, msg, p.X, p.Y, false);
                    break;
                }
                case ActionKind.Disassemble:
                    ConstructionSystem.Disassemble(World, p, action.TileX, action.TileY, _events);
                    break;
                case ActionKind.Refuel:
                {
                    if (action.Extra == 0) { Vehicle v = World.GetVehicle(action.TargetId); if (v != null) VehicleSystem.Refuel(World, p, v, _events); }
                    else { GeneratorState g = World.GetGenerator(action.TargetId); if (g != null) VehicleSystem.RefuelGenerator(World, p, g, _events); }
                    break;
                }
                case ActionKind.RepairVehicle:
                {
                    Vehicle v = World.GetVehicle(action.TargetId);
                    if (v != null) VehicleSystem.RepairPart(World, p, v, action.ItemId, _events);
                    break;
                }
                case ActionKind.ReplaceTire:
                {
                    Vehicle v = World.GetVehicle(action.TargetId);
                    if (v != null) VehicleSystem.ReplaceTire(World, p, v, action.Extra, _events);
                    break;
                }
                case ActionKind.ReplaceBattery:
                {
                    Vehicle v = World.GetVehicle(action.TargetId);
                    if (v != null) VehicleSystem.ReplaceBattery(World, p, v, _events);
                    break;
                }
                case ActionKind.CollectWater:
                {
                    if (action.Extra == 0)
                    {
                        WaterCollectorState collector = World.GetCollector(action.TargetId);
                        if (collector != null && UtilitiesSystem.CollectWaterFromCollector(World, p, collector) > 0) Emit(GameEventType.Loot, "Filled a bottle from the rain collector (dirty water - boil it).", p.X, p.Y, true);
                        else Emit(GameEventType.Warning, "Could not collect water (need an empty bottle, water or free capacity).", p.X, p.Y, false);
                    }
                    else if (action.Extra == 1)
                    {
                        if (UtilitiesSystem.FillBottleFromEnvironment(World, p) > 0) Emit(GameEventType.Loot, "Filled a bottle from the water source (dirty water).", p.X, p.Y, true);
                        else Emit(GameEventType.Warning, "No water source within reach or no empty bottle.", p.X, p.Y, false);
                    }
                    else
                    {
                        if (UtilitiesSystem.FillBottleAtSink(World, p)) Emit(GameEventType.Loot, "Filled a bottle with clean tap water.", p.X, p.Y, true);
                        else Emit(GameEventType.Warning, "The tap is dry, too far away, or you have no empty bottle.", p.X, p.Y, false);
                    }
                    break;
                }
                case ActionKind.ReadBook:
                {
                    ReadBookNow(action.ItemId);
                    break;
                }
                case ActionKind.PlantSeed:
                {
                    if (GatheringSystem.Plant(World, p, action.TileX, action.TileY, out string msg)) Emit(GameEventType.Skill, msg, p.X, p.Y, true);
                    else Emit(GameEventType.Warning, msg, p.X, p.Y, false);
                    break;
                }
                case ActionKind.Harvest:
                {
                    if (GatheringSystem.Harvest(World, p, action.TileX, action.TileY, out string msg)) Emit(GameEventType.Loot, msg, p.X, p.Y, true);
                    else Emit(GameEventType.Warning, msg, p.X, p.Y, false);
                    break;
                }
                case ActionKind.Forage:
                {
                    if (GatheringSystem.Forage(World, p, out string msg)) Emit(GameEventType.Loot, msg, p.X, p.Y, true);
                    else Emit(GameEventType.Info, msg, p.X, p.Y, false);
                    break;
                }
                case ActionKind.Fish:
                {
                    if (GatheringSystem.Fish(World, p, out string msg)) Emit(GameEventType.Loot, msg, p.X, p.Y, true);
                    else Emit(GameEventType.Info, msg, p.X, p.Y, false);
                    break;
                }
            }
        }

        /// <summary>
        /// Reads the book now using the specified item id
        /// </summary>
        /// <param name="itemId">The item id</param>
        private void ReadBookNow(string itemId)
        {
            CharacterState p = World.Player;
            ItemDefinition def = ItemDatabase.Get(itemId);
            if (def == null || !InventorySystem.HasItem(p, itemId, 1)) { Emit(GameEventType.Warning, "The book is gone.", p.X, p.Y, false); return; }
            bool already = World.ReadBookIds.Contains(itemId);
            if (!already && def.BookSkill.HasValue && def.BookXp > 0f)
            {
                int gained = SkillSystem.GainXp(p, def.BookSkill.Value, def.BookXp);
                World.ReadBookIds.Add(itemId);
                Emit(GameEventType.Skill, "Read " + def.Name + ": " + EnumNames.SkillName(def.BookSkill.Value) + " +" + def.BookXp.ToString("0") + " XP" + (gained > 0 ? " (level up!)" : string.Empty), p.X, p.Y, true);
            }
            else if (def.BookStressRelief > 0f)
            {
                SurvivalSystem.AddStress(p, -def.BookStressRelief);
                p.Survival.MentalHealth = Math.Min(100f, p.Survival.MentalHealth + 4f);
                Emit(GameEventType.Info, "Read a few chapters. Stress " + (-def.BookStressRelief).ToString("0") + ".", p.X, p.Y, true);
            }
            else Emit(GameEventType.Info, "You have already learned what this book offers.", p.X, p.Y, false);
        }

        /// <summary>
        /// Begins the search container using the specified container id
        /// </summary>
        /// <param name="containerId">The container id</param>
        /// <returns>The bool</returns>
        public bool BeginSearchContainer(int containerId)
        {
            if (!CanStartAction()) return false;
            WorldContainer container = World.GetContainer(containerId);
            if (container == null) return false;
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(World.Player.X, World.Player.Y, (container.TileX + 0.5f) * ts, (container.TileY + 0.5f) * ts) > 2.6f * ts) { Emit(GameEventType.Warning, "Too far from the container.", World.Player.X, World.Player.Y, false); return false; }
            if (container.Searched) { Emit(GameEventType.Info, "That container has already been searched.", World.Player.X, World.Player.Y, false); return false; }
            float duration = 2.8f - World.Player.Skills.Level(SkillType.Foraging) * 0.08f - (World.Player.HasTrait(TraitType.Organized) ? 0.4f : 0f);
            StartAction(ActionKind.SearchContainer, "Searching " + container.Name, Math.Max(1.1f, duration), targetId: containerId);
            return true;
        }

        /// <summary>
        /// Begins the craft using the specified recipe id
        /// </summary>
        /// <param name="recipeId">The recipe id</param>
        /// <returns>The bool</returns>
        public bool BeginCraft(string recipeId)
        {
            if (!CanStartAction()) return false;
            RecipeDefinition recipe = RecipeDatabase.Get(recipeId);
            if (recipe == null) return false;
            if (!CraftingSystem.CanCraft(World.Player, recipe)) { Emit(GameEventType.Warning, CraftingSystem.MissingRequirement(World.Player, recipe), World.Player.X, World.Player.Y, false); return false; }
            StartAction(ActionKind.Craft, "Crafting " + recipe.Name, recipe.TimeSeconds, recipeId: recipeId);
            return true;
        }

        /// <summary>
        /// Begins the build using the specified type
        /// </summary>
        /// <param name="type">The type</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <returns>The bool</returns>
        public bool BeginBuild(ConstructionType type, int tileX, int tileY)
        {
            if (!CanStartAction()) return false;
            if (!ConstructionSystem.CanBuild(World, World.Player, type, tileX, tileY, out string reason)) { Emit(GameEventType.Warning, reason, World.Player.X, World.Player.Y, false); return false; }
            ConstructionDefinition def = ConstructionCatalog.Get(type);
            StartAction(ActionKind.Build, def.Name, def.TimeSeconds, tileX: tileX, tileY: tileY, extra: (int)type);
            return true;
        }

        /// <summary>
        /// Begins the treat injury using the specified part
        /// </summary>
        /// <param name="part">The part</param>
        /// <param name="injuryId">The injury id</param>
        /// <param name="itemId">The item id</param>
        /// <returns>The bool</returns>
        public bool BeginTreatInjury(BodyPart part, int injuryId, string itemId)
        {
            if (!CanStartAction()) return false;
            BodyPartState partState = World.Player.GetBodyPart(part);
            Injury injury = null;
            for (int i = 0; i < partState.Injuries.Count; i++) if (partState.Injuries[i].Id == injuryId) { injury = partState.Injuries[i]; break; }
            if (injury == null) return false;
            if (!HealthSystem.CanTreatWith(World.Player, injury, itemId)) { Emit(GameEventType.Warning, "That item cannot treat this injury.", World.Player.X, World.Player.Y, false); return false; }
            float duration = 3f + injury.Severity * 4f + (itemId == "suture_kit" || itemId == "first_aid_kit" ? 4f : 0f);
            ItemDefinition def = ItemDatabase.Get(itemId);
            if (def != null && def.Medical == MedicalEffect.Painkiller || def != null && def.Medical == MedicalEffect.Antibiotic || def != null && def.Medical == MedicalEffect.Vitamins) duration = 1.0f;
            StartAction(ActionKind.TreatInjury, "Treating " + EnumNames.InjuryName(injury.Type), Math.Max(1f, duration), itemId: itemId, injuryIndex: injuryId, bodyPart: part);
            return true;
        }

        /// <summary>
        /// Uses the medical now using the specified item id
        /// </summary>
        /// <param name="itemId">The item id</param>
        /// <returns>The ok</returns>
        public bool UseMedicalNow(string itemId)
        {
            CharacterState p = World.Player;
            if (p == null || p.IsDead || World.ActiveAction.Kind != ActionKind.None) return false;
            bool ok = HealthSystem.UseMedicalItem(World, p, itemId);
            Emit(ok ? GameEventType.Info : GameEventType.Warning, ok ? "Used " + (ItemDatabase.Get(itemId)?.Name ?? itemId) + "." : "Cannot use that medical item right now.", p.X, p.Y, ok);
            return ok;
        }

        /// <summary>
        /// Begins the cooking using the specified recipe id
        /// </summary>
        /// <param name="recipeId">The recipe id</param>
        /// <returns>The bool</returns>
        public bool BeginCooking(string recipeId)
        {
            if (!CanStartAction()) return false;
            CookingRecipe recipe = FoodSystem.GetCookingRecipe(recipeId);
            if (recipe == null) return false;
            if (!FoodSystem.CanCook(World, World.Player, recipe)) { Emit(GameEventType.Warning, "Missing ingredients, pot or heat source.", World.Player.X, World.Player.Y, false); return false; }
            StartAction(ActionKind.Cook, recipe.Name, recipe.TimeSeconds, recipeId: recipeId);
            return true;
        }

        /// <summary>
        /// Begins the disassemble using the specified tile x
        /// </summary>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <returns>The bool</returns>
        public bool BeginDisassemble(int tileX, int tileY)
        {
            if (!CanStartAction()) return false;
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(World.Player.X, World.Player.Y, (tileX + 0.5f) * ts, (tileY + 0.5f) * ts) > 2.2f * ts) { Emit(GameEventType.Warning, "Too far away.", World.Player.X, World.Player.Y, false); return false; }
            ConstructionRecord record = ConstructionSystem.FindRecord(World, tileX, tileY);
            if (record == null) { Emit(GameEventType.Warning, "Nothing player-made to disassemble there.", World.Player.X, World.Player.Y, false); return false; }
            StartAction(ActionKind.Disassemble, "Disassembling " + record.Label, 6.5f, tileX: tileX, tileY: tileY);
            return true;
        }

        /// <summary>
        /// Begins the refuel vehicle using the specified vehicle id
        /// </summary>
        /// <param name="vehicleId">The vehicle id</param>
        /// <returns>The bool</returns>
        public bool BeginRefuelVehicle(int vehicleId)
        {
            if (!CanStartAction()) return false;
            Vehicle v = World.GetVehicle(vehicleId);
            if (v == null) return false;
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(World.Player.X, World.Player.Y, v.X, v.Y) > 3.2f * ts || !InventorySystem.HasItem(World.Player, "fuel_can", 1)) { Emit(GameEventType.Warning, "Need a fuel can and to be beside the vehicle.", World.Player.X, World.Player.Y, false); return false; }
            StartAction(ActionKind.Refuel, "Refuelling " + v.Name, 3f, targetId: vehicleId, extra: 0);
            return true;
        }

        /// <summary>
        /// Begins the refuel generator using the specified generator id
        /// </summary>
        /// <param name="generatorId">The generator id</param>
        /// <returns>The bool</returns>
        public bool BeginRefuelGenerator(int generatorId)
        {
            if (!CanStartAction()) return false;
            GeneratorState g = World.GetGenerator(generatorId);
            if (g == null) return false;
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(World.Player.X, World.Player.Y, (g.TileX + 0.5f) * ts, (g.TileY + 0.5f) * ts) > 2.5f * ts || !InventorySystem.HasItem(World.Player, "fuel_can", 1)) { Emit(GameEventType.Warning, "Need a fuel can and to stand beside the generator.", World.Player.X, World.Player.Y, false); return false; }
            StartAction(ActionKind.Refuel, "Refuelling generator", 3f, targetId: generatorId, extra: 1);
            return true;
        }

        /// <summary>
        /// Begins the repair vehicle using the specified vehicle id
        /// </summary>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="part">The part</param>
        /// <returns>The bool</returns>
        public bool BeginRepairVehicle(int vehicleId, string part)
        {
            if (!CanStartAction()) return false;
            Vehicle v = World.GetVehicle(vehicleId);
            if (v == null) return false;
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(World.Player.X, World.Player.Y, v.X, v.Y) > 3.4f * ts) { Emit(GameEventType.Warning, "Too far from the vehicle.", World.Player.X, World.Player.Y, false); return false; }
            StartAction(ActionKind.RepairVehicle, "Repairing " + (string.IsNullOrEmpty(part) ? "vehicle" : part), 6f, targetId: vehicleId, itemId: part);
            return true;
        }

        /// <summary>
        /// Begins the replace tire using the specified vehicle id
        /// </summary>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="tireIndex">The tire index</param>
        /// <returns>The bool</returns>
        public bool BeginReplaceTire(int vehicleId, int tireIndex)
        {
            if (!CanStartAction()) return false;
            Vehicle v = World.GetVehicle(vehicleId);
            if (v == null || tireIndex < 0 || tireIndex >= 4 || !InventorySystem.HasItem(World.Player, "tire", 1) || !InventorySystem.HasToolTag(World.Player, "wrench")) { Emit(GameEventType.Warning, "Need a spare tyre, wrench and a vehicle.", World.Player.X, World.Player.Y, false); return false; }
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(World.Player.X, World.Player.Y, v.X, v.Y) > 3.4f * ts) return false;
            StartAction(ActionKind.ReplaceTire, "Changing tyre " + (tireIndex + 1), 5f, targetId: vehicleId, extra: tireIndex);
            return true;
        }

        /// <summary>
        /// Begins the replace battery using the specified vehicle id
        /// </summary>
        /// <param name="vehicleId">The vehicle id</param>
        /// <returns>The bool</returns>
        public bool BeginReplaceBattery(int vehicleId)
        {
            if (!CanStartAction()) return false;
            Vehicle v = World.GetVehicle(vehicleId);
            if (v == null || !InventorySystem.HasItem(World.Player, "car_battery", 1) || !InventorySystem.HasToolTag(World.Player, "screwdriver")) { Emit(GameEventType.Warning, "Need a car battery, screwdriver and vehicle.", World.Player.X, World.Player.Y, false); return false; }
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(World.Player.X, World.Player.Y, v.X, v.Y) > 3.4f * ts) return false;
            StartAction(ActionKind.ReplaceBattery, "Changing car battery", 5f, targetId: vehicleId);
            return true;
        }

        /// <summary>
        /// Begins the collect water from collector using the specified collector id
        /// </summary>
        /// <param name="collectorId">The collector id</param>
        /// <returns>The bool</returns>
        public bool BeginCollectWaterFromCollector(int collectorId)
        {
            if (!CanStartAction()) return false;
            WaterCollectorState col = World.GetCollector(collectorId);
            if (col == null) return false;
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(World.Player.X, World.Player.Y, (col.TileX + 0.5f) * ts, (col.TileY + 0.5f) * ts) > 2.4f * ts) return false;
            if (!InventorySystem.HasItem(World.Player, "empty_bottle", 1) || col.WaterLiters < 0.5f) { Emit(GameEventType.Warning, "Need an empty bottle and at least 0.5 L in the collector.", World.Player.X, World.Player.Y, false); return false; }
            StartAction(ActionKind.CollectWater, "Filling bottle from rain collector", 2f, targetId: collectorId, extra: 0);
            return true;
        }

        /// <summary>
        /// Begins the fill bottle using the specified from sink
        /// </summary>
        /// <param name="fromSink">The from sink</param>
        /// <returns>The bool</returns>
        public bool BeginFillBottle(bool fromSink)
        {
            if (!CanStartAction()) return false;
            if (!InventorySystem.HasItem(World.Player, "empty_bottle", 1)) { Emit(GameEventType.Warning, "Need an empty bottle.", World.Player.X, World.Player.Y, false); return false; }
            StartAction(ActionKind.CollectWater, fromSink ? "Filling bottle at sink" : "Filling bottle from water", 2f, extra: fromSink ? 2 : 1);
            return true;
        }

        /// <summary>
        /// Begins the read book using the specified item id
        /// </summary>
        /// <param name="itemId">The item id</param>
        /// <returns>The bool</returns>
        public bool BeginReadBook(string itemId)
        {
            if (!CanStartAction()) return false;
            ItemDefinition def = ItemDatabase.Get(itemId);
            if (def == null || !InventorySystem.HasItem(World.Player, itemId, 1) || (def.Category != ItemCategory.Book)) return false;
            StartAction(ActionKind.ReadBook, "Reading " + def.Name, 5f, itemId: itemId);
            return true;
        }

        /// <summary>
        /// Begins the plant seed using the specified tile x
        /// </summary>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <returns>The bool</returns>
        public bool BeginPlantSeed(int tileX, int tileY)
        {
            if (!CanStartAction()) return false;
            if (!GatheringSystem.CanPlant(World, World.Player, tileX, tileY, out string reason)) { Emit(GameEventType.Warning, reason, World.Player.X, World.Player.Y, false); return false; }
            StartAction(ActionKind.PlantSeed, "Planting seeds", 5f, tileX: tileX, tileY: tileY);
            return true;
        }

        /// <summary>
        /// Begins the harvest using the specified tile x
        /// </summary>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <returns>The bool</returns>
        public bool BeginHarvest(int tileX, int tileY)
        {
            if (!CanStartAction()) return false;
            if (!GatheringSystem.CanHarvest(World, World.Player, tileX, tileY, out string reason)) { Emit(GameEventType.Warning, reason, World.Player.X, World.Player.Y, false); return false; }
            StartAction(ActionKind.Harvest, "Harvesting crop", 4f, tileX: tileX, tileY: tileY);
            return true;
        }

        /// <summary>
        /// Begins the forage
        /// </summary>
        /// <returns>The bool</returns>
        public bool BeginForage()
        {
            if (!CanStartAction()) return false;
            StartAction(ActionKind.Forage, "Foraging the undergrowth", 4f);
            return true;
        }

        /// <summary>
        /// Begins the fish
        /// </summary>
        /// <returns>The bool</returns>
        public bool BeginFish()
        {
            if (!CanStartAction()) return false;
            if (!GatheringSystem.CanFish(World, World.Player, out string reason)) { Emit(GameEventType.Warning, reason, World.Player.X, World.Player.Y, false); return false; }
            StartAction(ActionKind.Fish, "Fishing", 8f);
            return true;
        }

        // ------------------------------------------------------------------
        //  Direct player interactions
        // ------------------------------------------------------------------

        /// <summary>
        /// Toggles the door at using the specified tile x
        /// </summary>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <returns>The bool</returns>
        public bool ToggleDoorAt(int tileX, int tileY)
        {
            CharacterState p = World.Player; Tile tile = InteractionTile(tileX, tileY);
            if (p == null || p.IsDead || p.IsInVehicle || tile == null || tile.Kind != TileKind.Door) return false;
            if (tile.HasBarricade) { Emit(GameEventType.Warning, "The door is barricaded. Remove the barricade first.", p.X, p.Y, false); return false; }
            if (tile.Locked)
            {
                if (InventorySystem.HasToolTag(p, "crowbar"))
                {
                    tile.Locked = false;
                    ZombieSystem.EmitNoise(World, (tileX + 0.5f) * ProjectZConstants.TileSize, (tileY + 0.5f) * ProjectZConstants.TileSize, 6f, 0.6f, NoiseType.Door, 0.25f);
                    SkillSystem.GainXp(p, SkillType.Mechanics, 8f);
                    Emit(GameEventType.Info, "Pried the lock open with the crowbar.", p.X, p.Y, true);
                    return true;
                }
                Emit(GameEventType.Warning, "The door is locked. Try a window or a crowbar.", p.X, p.Y, false);
                return false;
            }
            tile.Open = !tile.Open;
            float ts = ProjectZConstants.TileSize;
            ZombieSystem.EmitNoise(World, (tileX + 0.5f) * ts, (tileY + 0.5f) * ts, tile.Open ? 2.6f : 3.6f, 0.35f, NoiseType.Door, 0.2f);
            return true;
        }

        /// <summary>
        /// Breaks the window at using the specified tile x
        /// </summary>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <returns>The bool</returns>
        public bool BreakWindowAt(int tileX, int tileY)
        {
            CharacterState p = World.Player; Tile tile = InteractionTile(tileX, tileY);
            if (p == null || p.IsDead || p.IsInVehicle || tile == null || tile.Kind != TileKind.Window) return false;
            if (tile.HasBarricade) { Emit(GameEventType.Warning, "The window is barricaded.", p.X, p.Y, false); return false; }
            if (tile.Broken) return false;
            tile.Broken = true; tile.StructureHp = 0f;
            float ts = ProjectZConstants.TileSize;
            float cx = (tileX + 0.5f) * ts, cy = (tileY + 0.5f) * ts;
            ZombieSystem.EmitNoise(World, cx, cy, 11f, 0.9f, NoiseType.WindowBreak, 0.35f);
            SurvivalSystem.RecordExertion(p, 3f, 1.5f);
            SurvivalSystem.AddFear(p, 3f);
            if (World.Rng.Chance(p.HasTrait(TraitType.Clumsy) ? 0.35f : 0.16f))
            {
                HealthSystem.AddInjury(p, World.Rng.Chance(0.5f) ? BodyPart.LeftHand : BodyPart.RightHand, InjuryType.Cut, 0.22f, false);
                Emit(GameEventType.Injury, "Glass cut your hand as the window shattered!", p.X, p.Y, false);
            }
            else Emit(GameEventType.Info, "Window shattered. That was loud.", p.X, p.Y, true);
            return true;
        }

        /// <summary>
        /// Interactions the tile using the specified tile x
        /// </summary>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <returns>The tile</returns>
        private Tile InteractionTile(int tileX, int tileY)
        {
            CharacterState p = World.Player;
            if (p == null || p.IsDead) return null;
            float ts = ProjectZConstants.TileSize;
            float dist = GridNavigation.DistanceTiles(p.X, p.Y, (tileX + 0.5f) * ts, (tileY + 0.5f) * ts);
            if (dist > 2.25f * ts) return null;
            return World.TileAt(tileX, tileY);
        }

        /// <summary>
        /// Attacks the at using the specified aim x
        /// </summary>
        /// <param name="aimX">The aim</param>
        /// <param name="aimY">The aim</param>
        /// <returns>The bool</returns>
        public bool AttackAt(float aimX, float aimY)
        {
            if (World.Player.IsInVehicle) return false;
            return CombatSystem.Attack(World, World.Player, aimX, aimY, _events);
        }

        /// <summary>
        /// Pushes the at using the specified aim x
        /// </summary>
        /// <param name="aimX">The aim</param>
        /// <param name="aimY">The aim</param>
        /// <returns>The bool</returns>
        public bool PushAt(float aimX, float aimY) => !World.Player.IsInVehicle && CombatSystem.Push(World, World.Player, aimX, aimY, _events);

        /// <summary>
        /// Executes the at using the specified aim x
        /// </summary>
        /// <param name="aimX">The aim</param>
        /// <param name="aimY">The aim</param>
        /// <returns>The bool</returns>
        public bool ExecuteAt(float aimX, float aimY) => !World.Player.IsInVehicle && CombatSystem.Execute(World, World.Player, aimX, aimY, _events);

        /// <summary>
        /// Reloads the weapon
        /// </summary>
        /// <returns>The bool</returns>
        public bool ReloadWeapon() => CombatSystem.Reload(World, World.Player, _events);

        /// <summary>
        /// Picks the up nearest item
        /// </summary>
        /// <returns>The ok</returns>
        public bool PickUpNearestItem()
        {
            CharacterState p = World.Player;
            if (p == null || p.IsDead || p.IsInVehicle) return false;
            GroundItem item = InventorySystem.FindNearestGroundItem(World, p, 1.7f);
            if (item == null) return false;
            ItemDefinition def = ItemDatabase.Get(item.Stack.ItemId);
            bool ok = InventorySystem.PickUpGroundItem(World, p, item);
            Emit(ok ? GameEventType.Loot : GameEventType.Warning, ok ? "Picked up " + (def?.Name ?? item.Stack.ItemId) + " x" + item.Stack.Quantity : "Too heavy to carry that.", p.X, p.Y, ok);
            return ok;
        }

        /// <summary>
        /// Enters the nearest vehicle
        /// </summary>
        /// <returns>The bool</returns>
        public bool EnterNearestVehicle()
        {
            if (World.Player.IsInVehicle) return false;
            Vehicle v = VehicleSystem.FindNearestVehicle(World, World.Player, 2.6f);
            if (v == null) return false;
            return VehicleSystem.EnterVehicle(World, World.Player, v, _events);
        }

        /// <summary>
        /// Exits the vehicle
        /// </summary>
        /// <returns>The bool</returns>
        public bool ExitVehicle()
        {
            if (!World.Player.IsInVehicle) return false;
            return VehicleSystem.ExitVehicle(World, World.Player, _events);
        }

        /// <summary>
        /// Toggles the vehicle engine
        /// </summary>
        /// <returns>The bool</returns>
        public bool ToggleVehicleEngine()
        {
            CharacterState p = World.Player;
            if (!p.IsInVehicle) return false;
            Vehicle v = World.GetVehicle(p.VehicleId);
            return v != null && VehicleSystem.ToggleEngine(World, p, v, _events);
        }

        /// <summary>
        /// Talks the to nearest survivor
        /// </summary>
        /// <returns>The string</returns>
        public string TalkToNearestSurvivor()
        {
            Survivor sv = FindNearbySurvivor(2.8f);
            if (sv == null) return string.Empty;
            return SurvivorSystem.Talk(World, sv, _events);
        }

        /// <summary>
        /// Gives the item to nearest survivor using the specified item id
        /// </summary>
        /// <param name="itemId">The item id</param>
        /// <returns>The bool</returns>
        public bool GiveItemToNearestSurvivor(string itemId)
        {
            Survivor sv = FindNearbySurvivor(2.8f);
            return sv != null && SurvivorSystem.GiveItem(World, sv, itemId, _events);
        }

        /// <summary>
        /// Assigns the task using the specified survivor id
        /// </summary>
        /// <param name="survivorId">The survivor id</param>
        /// <param name="task">The task</param>
        /// <returns>The bool</returns>
        public bool AssignTask(int survivorId, SurvivorTask task)
        {
            Survivor sv = World.GetSurvivor(survivorId);
            if (sv == null) return false;
            float ts = ProjectZConstants.TileSize;
            if (GridNavigation.DistanceTiles(World.Player.X, World.Player.Y, sv.Character.X, sv.Character.Y) > 4.5f * ts) { Emit(GameEventType.Warning, "That survivor is too far away to give orders.", World.Player.X, World.Player.Y, false); return false; }
            return SurvivorSystem.AssignTask(World, sv, task, _events);
        }

        /// <summary>
        /// Finds the nearby survivor using the specified range tiles
        /// </summary>
        /// <param name="rangeTiles">The range tiles</param>
        /// <returns>The found</returns>
        public Survivor FindNearbySurvivor(float rangeTiles)
        {
            float ts = ProjectZConstants.TileSize; float best = rangeTiles * ts; Survivor found = null;
            for (int i = 0; i < World.Survivors.Count; i++)
            {
                Survivor sv = World.Survivors[i];
                if (sv.Character == null || sv.Character.IsDead) continue;
                float d = GridNavigation.DistanceTiles(World.Player.X, World.Player.Y, sv.Character.X, sv.Character.Y);
                if (d <= best) { best = d; found = sv; }
            }
            return found;
        }

        /// <summary>
        /// Toggles the radio
        /// </summary>
        /// <returns>The bool</returns>
        public bool ToggleRadio() => RadioSystem.ToggleListening(World, _events);
        /// <summary>
        /// Uses the walkie talkie
        /// </summary>
        /// <returns>The bool</returns>
        public bool UseWalkieTalkie() => RadioSystem.UseWalkieTalkie(World, _events);

        // ------------------------------------------------------------------
        //  Sleep, passive time and new character in the same world
        // ------------------------------------------------------------------

        /// <summary>
        /// Ises the bed near using the specified range tiles
        /// </summary>
        /// <param name="rangeTiles">The range tiles</param>
        /// <returns>The bool</returns>
        public bool IsBedNear(float rangeTiles)
        {
            float ts = ProjectZConstants.TileSize; int r = (int)Math.Ceiling(rangeTiles);
            int tx = World.Player.TileX, ty = World.Player.TileY;
            for (int y = ty - r; y <= ty + r; y++)
                for (int x = tx - r; x <= tx + r; x++)
                {
                    Tile t = World.TileAt(x, y);
                    if (t == null || t.Kind != TileKind.Furniture || t.Prop != PropKind.Bed) continue;
                    if (GridNavigation.DistanceTiles(World.Player.X, World.Player.Y, (x + 0.5f) * ts, (y + 0.5f) * ts) <= (rangeTiles + 0.6f) * ts) return true;
                }
            return false;
        }

        /// <summary>
        /// Sleeps the hours
        /// </summary>
        /// <param name="hours">The hours</param>
        /// <returns>The bool</returns>
        public bool Sleep(double hours)
        {
            CharacterState p = World.Player;
            if (p == null || p.IsDead || World.RunEnded || World.ActiveAction.Kind != ActionKind.None) return false;
            if (p.IsInVehicle) { Emit(GameEventType.Warning, "Find a bed or a safe room before sleeping.", p.X, p.Y, false); return false; }
            if (hours <= 0) return false;
            float ts = ProjectZConstants.TileSize;
            for (int i = 0; i < World.Zombies.Count; i++)
            {
                Zombie z = World.Zombies[i];
                if (z.IsDead) continue;
                if (GridNavigation.DistanceTiles(p.X, p.Y, z.X, z.Y) <= 10f * ts && GridNavigation.HasLineOfSight(World, p.X, p.Y, z.X, z.Y))
                {
                    Emit(GameEventType.Warning, "Too dangerous to sleep - infected are nearby.", p.X, p.Y, false);
                    return false;
                }
            }
            for (int i = 0; i < World.Events.Count; i++)
            {
                WorldEvent ev = World.Events[i];
                if (ev.Active && ev.Kind == EventKind.Fire)
                {
                    float dx = p.X - ev.X, dy = p.Y - ev.Y;
                    if (dx * dx + dy * dy <= (ev.RadiusTiles + 1f) * ts * (ev.RadiusTiles + 1f) * ts) { Emit(GameEventType.Warning, "You cannot sleep near a fire.", p.X, p.Y, false); return false; }
                }
            }
            bool bed = IsBedNear(2.4f);
            p.Survival.IsSleeping = true; p.Animation = "sleep"; World.ActiveAction = new PendingAction();
            FastForwardHours((float)Math.Min(12.0, hours), true);
            p.Survival.IsSleeping = false; p.Animation = "idle";
            if (p.IsDead) return true;
            if (bed)
            {
                p.Survival.Sleepiness = Math.Max(0f, p.Survival.Sleepiness - 10f);
                p.Survival.Fatigue = Math.Max(0f, p.Survival.Fatigue - 8f);
                p.Survival.Stress = Math.Max(0f, p.Survival.Stress - 8f);
                p.Survival.MentalHealth = Math.Min(100f, p.Survival.MentalHealth + 6f);
            }
            Emit(GameEventType.Info, (bed ? "Slept in a bed for " : "Rested for ") + hours.ToString("0.#") + " hours.", p.X, p.Y, true);
            return true;
        }

        /// <summary>Advances world time with weather, utilities, physiology, spoilage, crops and radio while skipping real-time zombie movement. Used by sleep and tests.</summary>
        public void FastForwardHours(float hours, bool affectPlayer = true)
        {
            if (World == null || hours <= 0f) return;
            WorldState w = World;
            CharacterState p = w.Player;
            float remaining = Math.Min(48f, hours);
            while (remaining > 0.0001f && !w.RunEnded)
            {
                float chunk = Math.Min(10f / 60f, remaining);
                TimeSystem.AdvanceHours(w, chunk);
                WeatherSystem.Update(w, chunk);
                UtilitiesSystem.Update(w, chunk, 0f);
                if (affectPlayer && p != null && !p.IsDead)
                {
                    SurvivalSystem.Tick(w, p, chunk);
                    HealthSystem.Tick(w, p, chunk);
                    FoodSystem.TickInventorySpoilage(w, p.Inventory, chunk, false);
                }
                for (int i = 0; i < w.Survivors.Count; i++)
                {
                    Survivor sv = w.Survivors[i];
                    if (sv.Character == null || sv.Character.IsDead) continue;
                    SurvivalSystem.Tick(w, sv.Character, chunk);
                    HealthSystem.Tick(w, sv.Character, chunk);
                    FoodSystem.TickInventorySpoilage(w, sv.Character.Inventory, chunk, false);
                }
                FoodSystem.TickWorldContainerSpoilage(w, chunk);
                GatheringSystem.TickCrops(w, chunk);
                RadioSystem.Update(w, chunk, chunk * 3600f, _events);
                remaining -= chunk;
                if (affectPlayer && p != null && p.IsDead) break;
            }
            w.LastProcessedHourIndex = (float)Math.Floor(w.Time.TotalHours);
            if (affectPlayer && p != null && p.IsDead) HandlePlayerDeath();
        }

        /// <summary>
        /// Starts the new character in same world using the specified options
        /// </summary>
        /// <param name="options">The options</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public bool StartNewCharacterInSameWorld(ProjectZGameOptions options, out string error)
        {
            error = string.Empty;
            if (World == null) { error = "No world."; return false; }
            if (!World.RunEnded) { error = "The current character is still alive."; return false; }
            if (!World.Rules.AllowNewCharacterAfterDeath) { error = "This world does not allow a new character after death."; return false; }
            if (options == null) options = OptionsFromWorld(World);
            CharacterState nc = CharacterFactory.Create(options.PlayerName, options.Profession, options.Traits, true);
            int blockX = StartBlockCenterX(), blockY = StartBlockCenterY();
            TilePoint spot = GridNavigation.FindNearestWalkable(World, blockX, blockY, 12, true);
            nc.X = (spot.X + 0.5f) * ProjectZConstants.TileSize; nc.Y = (spot.Y + 0.5f) * ProjectZConstants.TileSize;
            World.Player = nc;
            World.CharacterGeneration++;
            World.RunEnded = false;
            World.LastDeathCause = DeathCause.None;
            World.ActiveAction = new PendingAction();
            World.Rules = options.BuildRules();
            _options = options.Clone();
            _moveX = _moveY = 0f; _sprint = _sneak = false; _accumulator = 0.0;
            RelocateNearbyZombies(nc, 8f);
            World.LastProcessedHourIndex = (float)Math.Floor(World.Time.TotalHours);
            Chunks.Update(World, nc.TileX, nc.TileY);
            Emit(GameEventType.Info, "A new survivor, " + nc.Name + ", enters the same broken city. The world remembers everything.", nc.X, nc.Y, true);
            return true;
        }

        /// <summary>
        /// Starts the block center x
        /// </summary>
        /// <returns>The int</returns>
        private int StartBlockCenterX() => 1 * ProjectZConstants.BlockSize + 8;
        /// <summary>
        /// Starts the block center y
        /// </summary>
        /// <returns>The int</returns>
        private int StartBlockCenterY() => 1 * ProjectZConstants.BlockSize + 8;

        /// <summary>
        /// Relocates the nearby zombies using the specified nc
        /// </summary>
        /// <param name="nc">The nc</param>
        /// <param name="radiusTiles">The radius tiles</param>
        private void RelocateNearbyZombies(CharacterState nc, float radiusTiles)
        {
            float ts = ProjectZConstants.TileSize;
            for (int i = 0; i < World.Zombies.Count; i++)
            {
                Zombie z = World.Zombies[i];
                if (z.IsDead) continue;
                if (GridNavigation.DistanceTiles(nc.X, nc.Y, z.X, z.Y) > radiusTiles * ts) continue;
                float angle = World.Rng.NextFloat() * (float)(Math.PI * 2.0);
                float dist = (26f + World.Rng.NextFloat() * 12f) * ts;
                int tx = (int)Math.Floor((nc.X + (float)Math.Cos(angle) * dist) / ts), ty = (int)Math.Floor((nc.Y + (float)Math.Sin(angle) * dist) / ts);
                TilePoint spot = GridNavigation.FindNearestWalkable(World, Math.Max(1, Math.Min(World.Width - 2, tx)), Math.Max(1, Math.Min(World.Height - 2, ty)), 8, false);
                z.X = (spot.X + 0.5f) * ts; z.Y = (spot.Y + 0.5f) * ts; z.HomeX = z.X; z.HomeY = z.Y;
                z.State = ZombieState.Idle; z.HasTarget = false; z.TargetSurvivorId = -1; z.Path.Clear(); z.PathIndex = 0;
            }
        }

        /// <summary>
        /// Creates the result
        /// </summary>
        /// <returns>The </returns>
        public ProjectZRunResult CreateResult()
        {
            WorldState w = World; CharacterState p = w.Player;
            ProjectZRunResult r = new ProjectZRunResult
            {
                CharacterName = p?.Name ?? string.Empty, Profession = p?.Profession ?? ProfessionType.Unemployed,
                Traits = p?.Traits != null ? new List<TraitType>(p.Traits) : new List<TraitType>(),
                WorldName = w.WorldName, Seed = w.Seed, Mode = w.Rules.Mode, Permadeath = w.Rules.Permadeath || w.Rules.Mode == GameMode.Permadeath,
                Dead = p != null && p.IsDead, DeathCause = w.LastDeathCause, SurvivalHours = w.Time.TotalHours - 8.0,
                DaysSurvived = Math.Max(0, TimeSystem.Day(w) - 1), CharacterGeneration = w.CharacterGeneration,
                ZombiesKilled = w.TotalZombiesKilled, ItemsLooted = w.TotalItemsLooted, ItemsCrafted = w.TotalCrafted,
                StructuresBuilt = w.TotalBuilt, DistanceWalkedTiles = w.TotalDistanceWalked / ProjectZConstants.TileSize,
                BuildingsDiscovered = CountDiscoveredBuildings(w), SurvivorsMet = CountSurvivorsMet(w), SurvivorsRecruited = CountRecruited(w),
                SkillsTotal = SumSkills(p), FinishedUtc = DateTime.UtcNow
            };
            r.SurvivalScore = (int)(r.DaysSurvived * 250.0 + Math.Min(72, r.SurvivalHours) * 6.0 + r.ZombiesKilled * 4.0 + r.ItemsCrafted * 8.0 + r.StructuresBuilt * 10.0 + r.SurvivorsRecruited * 80.0 + r.SkillsTotal * 12.0 + r.BuildingsDiscovered * 4.0 - (r.Dead ? 100 : 0));
            if (r.SurvivalScore < 0) r.SurvivalScore = 0;
            return r;
        }

        /// <summary>
        /// Counts the discovered buildings using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <returns>The </returns>
        private static int CountDiscoveredBuildings(WorldState w)
        {
            int c = 0; for (int i = 0; i < w.Buildings.Count; i++) if (w.Buildings[i].Discovered) c++; return c;
        }
        /// <summary>
        /// Counts the survivors met using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <returns>The </returns>
        private static int CountSurvivorsMet(WorldState w)
        {
            int c = 0; for (int i = 0; i < w.Survivors.Count; i++) if (w.Survivors[i].MetPlayer) c++; return c;
        }
        /// <summary>
        /// Counts the recruited using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <returns>The </returns>
        private static int CountRecruited(WorldState w)
        {
            int c = 0; for (int i = 0; i < w.Survivors.Count; i++) if (w.Survivors[i].GroupId == 1 && !w.Survivors[i].Hostile && !w.Survivors[i].Character.IsDead) c++; return c;
        }
        /// <summary>
        /// Sums the skills using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The sum</returns>
        private static int SumSkills(CharacterState p)
        {
            if (p?.Skills == null) return 0;
            int sum = 0; for (int i = 0; i < p.Skills.Levels.Length; i++) sum += p.Skills.Levels[i]; return sum;
        }

        /// <summary>
        /// Saves the game using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <param name="autosave">The autosave</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public bool SaveGame(string slot, bool autosave, out string error)
        {
            if (string.IsNullOrEmpty(SaveDirectory)) { error = "No save directory configured."; return false; }
            return ProjectZSaveSystem.Save(SaveDirectory, slot, this, autosave, out error);
        }
    }
}
