// --------------------------------------------------------------------------
//  File:MechanicGame.cs
//  Alis: MECHANIC EMPIRE - simulation state, clock, tools, notices and update loop
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>
    /// The mechanic game class
    /// </summary>
    public sealed partial class MechanicGame
    {
        /// <summary>
        /// The design width
        /// </summary>
        public const float DesignWidth = 1280f;
        /// <summary>
        /// The design height
        /// </summary>
        public const float DesignHeight = 720f;
        /// <summary>
        /// The initial cash
        /// </summary>
        public const int InitialCash = 6000;

        /// <summary>
        /// Gets or sets the value of the screen
        /// </summary>
        public GameScreen Screen { get; set; } = GameScreen.MainMenu;
        /// <summary>
        /// Gets or sets the value of the day
        /// </summary>
        public int Day { get; private set; } = 1;
        /// <summary>
        /// Gets or sets the value of the time of day
        /// </summary>
        public float TimeOfDay { get; private set; } = 8f;
        /// <summary>
        /// Gets or sets the value of the cash
        /// </summary>
        public int Cash { get; private set; } = InitialCash;
        /// <summary>
        /// Gets or sets the value of the debt
        /// </summary>
        public int Debt { get; private set; }
        /// <summary>
        /// Gets or sets the value of the reputation xp
        /// </summary>
        public int ReputationXp { get; private set; }
        /// <summary>
        /// Gets or sets the value of the reputation tier
        /// </summary>
        public int ReputationTier { get; private set; }
        /// <summary>
        /// Gets or sets the value of the player name
        /// </summary>
        public string PlayerName { get; set; } = "Alex Morgan";
        /// <summary>
        /// Gets or sets the value of the save directory
        /// </summary>
        public string SaveDirectory { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the save slot
        /// </summary>
        public int SaveSlot { get; set; } = 1;
        /// <summary>
        /// Gets or sets the value of the engine zoom
        /// </summary>
        public float EngineZoom { get; set; } = 1f;

        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        public readonly Dictionary<string, ToolDefinition> Tools = new Dictionary<string, ToolDefinition>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        public readonly HashSet<string> Upgrades = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// The vehicle record
        /// </summary>
        public readonly List<VehicleRecord> Vehicles = new List<VehicleRecord>();
        /// <summary>
        /// The customer
        /// </summary>
        public readonly List<Customer> Customers = new List<Customer>();
        /// <summary>
        /// The work order
        /// </summary>
        public readonly List<WorkOrder> Orders = new List<WorkOrder>();
        /// <summary>
        /// The employee
        /// </summary>
        public readonly List<Employee> Employees = new List<Employee>();
        /// <summary>
        /// The warehouse item
        /// </summary>
        public readonly List<WarehouseItem> Warehouse = new List<WarehouseItem>();
        /// <summary>
        /// The ledger entry
        /// </summary>
        public readonly List<LedgerEntry> Ledger = new List<LedgerEntry>();
        /// <summary>
        /// The diagnosis record
        /// </summary>
        public readonly List<DiagnosisRecord> DiagnosisLog = new List<DiagnosisRecord>();
        /// <summary>
        /// The mechanic event instance
        /// </summary>
        public readonly List<MechanicEventInstance> Events = new List<MechanicEventInstance>();
        /// <summary>
        /// The list
        /// </summary>
        public readonly List<string> SoundCues = new List<string>();

        /// <summary>
        /// The empty
        /// </summary>
        public string ActiveVehicleId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ActiveOrderId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string SelectedComponentTemplateId = string.Empty;
        /// <summary>
        /// The selected tool id
        /// </summary>
        public string SelectedToolId = "ratchet";
        /// <summary>
        /// The battery tester
        /// </summary>
        public DiagnosticTool SelectedDiagnosticTool = DiagnosticTool.BatteryTester;
        /// <summary>
        /// The exterior
        /// </summary>
        public VehicleView ActiveView = VehicleView.Exterior;
        /// <summary>
        /// Gets or sets the value of the active interaction
        /// </summary>
        public ActiveInteraction ActiveInteraction { get; set; }
        /// <summary>
        /// Gets or sets the value of the track
        /// </summary>
        public TestTrackState Track { get; internal set; } = new TestTrackState();
        /// <summary>
        /// Gets or sets the value of the last notice
        /// </summary>
        public string LastNotice { get; private set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the notice timer
        /// </summary>
        public float NoticeTimer { get; private set; }
        /// <summary>
        /// Gets or sets the value of the engine running
        /// </summary>
        public bool EngineRunning { get; set; }
        /// <summary>
        /// Gets or sets the value of the next id
        /// </summary>
        public int NextId { get; private set; } = 1;
        /// <summary>
        /// The next ledger id
        /// </summary>
        private int _nextLedgerId = 1;
        /// <summary>
        /// The next event id
        /// </summary>
        private int _nextEventId = 1;
        /// <summary>
        /// The event timer hours
        /// </summary>
        private float _eventTimerHours = 6f;
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        private readonly Dictionary<string, float> _employeeProgress = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Initializes a new instance of the <see cref="MechanicGame"/> class
        /// </summary>
        public MechanicGame()
        {
            ResetGameState(false);
        }

        /// <summary>
        /// Gets the value of the reputation names
        /// </summary>
        public static string[] ReputationNames => new[]
        {
            "Beginner", "Local Mechanic", "Recognized Workshop", "Specialist", "Professional Center", "Automotive Empire"
        };

        /// <summary>
        /// Gets the value of the current reputation name
        /// </summary>
        public string CurrentReputationName => ReputationNames[Math.Max(0, Math.Min(ReputationNames.Length - 1, ReputationTier))];

        /// <summary>
        /// News the game
        /// </summary>
        public void NewGame()
        {
            ResetGameState(true);
        }

        /// <summary>
        /// Resets the game state using the specified enter workshop
        /// </summary>
        /// <param name="enterWorkshop">The enter workshop</param>
        private void ResetGameState(bool enterWorkshop)
        {
            Day = 1;
            TimeOfDay = 8f;
            Cash = InitialCash;
            Debt = 0;
            ReputationXp = 0;
            ReputationTier = 0;
            NextId = 1;
            _nextLedgerId = 1;
            _nextEventId = 1;
            _eventTimerHours = 6f;
            ActiveInteraction = null;
            Track = new TestTrackState();
            EngineRunning = false;
            LastNotice = string.Empty;
            NoticeTimer = 0f;
            SoundCues.Clear();
            Tools.Clear();
            Upgrades.Clear();
            Vehicles.Clear();
            Customers.Clear();
            Orders.Clear();
            Employees.Clear();
            Warehouse.Clear();
            Ledger.Clear();
            DiagnosisLog.Clear();
            Events.Clear();
            _employeeProgress.Clear();

            foreach (KeyValuePair<string, ToolDefinition> pair in ToolDatabase.All)
            {
                ToolDefinition src = pair.Value;
                Tools[pair.Key] = new ToolDefinition
                {
                    Id = src.Id, Name = src.Name, Category = src.Category, Price = src.Price,
                    Description = src.Description, Speed = src.Speed, Precision = src.Precision,
                    Owned = src.Owned, Condition = 100f
                };
            }

            SeedWarehouse();
            SeedEmployees();
            CreatePrototypeOrder();
            CreateSecondaryOrder();
            NextId = 3;
            ActiveVehicleId = Vehicles.Count > 0 ? Vehicles[0].Id : string.Empty;
            ActiveOrderId = Orders.Count > 0 ? Orders[0].Id : string.Empty;
            ActiveView = VehicleView.Exterior;
            Screen = enterWorkshop ? GameScreen.Workshop : GameScreen.MainMenu;
        }

        /// <summary>
        /// Seeds the warehouse
        /// </summary>
        private void SeedWarehouse()
        {
            AddStock("battery", 1, "pacific_parts");
            AddStock("alternator", 1, "pacific_parts");
            AddStock("air_filter", 2, "pacific_parts");
            AddStock("oil_filter", 2, "pacific_parts");
            AddStock("spark_plugs", 2, "pacific_parts");
            AddStock("brake_pads", 2, "pacific_parts");
            AddStock("brake_discs", 1, "pacific_parts");
            AddStock("coolant_hoses", 1, "pacific_parts");
            AddStock("radiator", 1, "pacific_parts");
            AddStock("shocks", 2, "pacific_parts");
            AddStock("clutch", 1, "pacific_parts");
            AddStock("fluids", 1, "pacific_parts");
        }

        /// <summary>
        /// Adds the stock using the specified template id
        /// </summary>
        /// <param name="templateId">The template id</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="supplierId">The supplier id</param>
        private void AddStock(string templateId, int quantity, string supplierId)
        {
            ComponentTemplate template = ComponentDatabase.Get(templateId);
            float basePrice = template != null ? template.BasePrice : 60f;
            Supplier supplier = BusinessDatabase.GetSupplier(supplierId);
            float mult = supplier != null ? supplier.PriceMultiplier : 1f;
            Warehouse.Add(new WarehouseItem
            {
                TemplateId = templateId, Quantity = quantity, Quality = 88f,
                UnitCost = (int)Math.Round(basePrice * mult * 0.72f), SupplierId = supplierId
            });
        }

        /// <summary>
        /// Updates the delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        public void Update(float deltaTime)
        {
            if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            float dt = Math.Min(deltaTime, 0.25f);
            if (NoticeTimer > 0f) NoticeTimer = Math.Max(0f, NoticeTimer - deltaTime);
            if (Screen == GameScreen.MainMenu || Screen == GameScreen.SaveSelect || Screen == GameScreen.Credits || Screen == GameScreen.Settings)
            {
                return;
            }

            if (ActiveInteraction != null)
            {
                ActiveInteraction.Elapsed += dt;
                if (ActiveInteraction.Elapsed >= ActiveInteraction.Duration)
                {
                    ActiveInteraction completed = ActiveInteraction;
                    ActiveInteraction = null;
                    DisassemblySystem.CompleteAction(this, completed);
                }
            }

            float gameHours = dt * 0.05f;
            AdvanceClock(gameHours, true);
            if (EngineRunning && !string.IsNullOrEmpty(ActiveVehicleId))
            {
                VehicleRecord active = FindVehicle(ActiveVehicleId);
                if (active != null)
                {
                    FluidSystem.UpdateVehicleFluids(active, gameHours, true);
                    if (active.Fluids[FluidKind.Coolant].Temperature > 112f)
                    {
                        EngineRunning = false;
                        ShowNotice("Engine overheated and stalled - cooling system needs attention.");
                    }
                }
            }
            UpdateEmployees(dt);
        }

        /// <summary>
        /// Advances the hours using the specified hours
        /// </summary>
        /// <param name="hours">The hours</param>
        public void AdvanceHours(float hours)
        {
            if (hours <= 0f) return;
            AdvanceClock(hours, false);
        }

        /// <summary>
        /// Advances the clock using the specified hours
        /// </summary>
        /// <param name="hours">The hours</param>
        /// <param name="runEvents">The run events</param>
        private void AdvanceClock(float hours, bool runEvents)
        {
            TimeOfDay += hours;
            while (TimeOfDay >= 24f)
            {
                TimeOfDay -= 24f;
                Day++;
                OnNewDay();
            }
            if (runEvents) UpdateEventTimer(hours);
        }

        /// <summary>
        /// Ons the new day
        /// </summary>
        private void OnNewDay()
        {
            int daily = 180 + 45 + Upgrades.Count * 12;
            AddLedger("Rent and electricity", -daily);
            int salaries = 0;
            foreach (Employee employee in Employees)
            {
                if (employee.Hired) salaries += employee.Salary;
            }
            if (salaries > 0) AddLedger("Employee salaries", -salaries);
            if (Cash < 0)
            {
                Debt += -Cash;
                ShowNotice("Workshop account is overdrawn. Debt increased.");
            }
        }

        /// <summary>
        /// Tools the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The tool definition</returns>
        public ToolDefinition Tool(string id)
        {
            return Tools.TryGetValue(id ?? string.Empty, out ToolDefinition tool) ? tool : null;
        }

        /// <summary>
        /// Hases the tool using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        public bool HasTool(string id)
        {
            return Tools.TryGetValue(id ?? string.Empty, out ToolDefinition tool) && tool.Owned && tool.Condition > 5f;
        }

        /// <summary>
        /// Hases the upgrade using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The bool</returns>
        public bool HasUpgrade(string id)
        {
            return Upgrades.Contains(id ?? string.Empty);
        }

        /// <summary>
        /// Workshops the speed multiplier
        /// </summary>
        /// <returns>The float</returns>
        public float WorkshopSpeedMultiplier()
        {
            float mult = 1f;
            foreach (string id in Upgrades)
            {
                WorkshopUpgradeDefinition def = BusinessDatabase.GetUpgrade(id);
                if (def != null) mult += def.SpeedBonus;
            }
            if (Employees != null)
            {
                foreach (Employee e in Employees)
                {
                    if (e.Hired && e.Role == EmployeeRole.GeneralMechanic && !string.IsNullOrEmpty(e.AssignedOrderId))
                    {
                        mult += 0.08f;
                        break;
                    }
                }
            }
            return Math.Max(0.5f, mult);
        }

        /// <summary>
        /// Workshops the precision multiplier
        /// </summary>
        /// <returns>The float</returns>
        public float WorkshopPrecisionMultiplier()
        {
            float mult = 1f;
            foreach (string id in Upgrades)
            {
                WorkshopUpgradeDefinition def = BusinessDatabase.GetUpgrade(id);
                if (def != null) mult += def.PrecisionBonus;
            }
            return Math.Max(0.5f, mult);
        }

        /// <summary>
        /// Finds the vehicle using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The vehicle record</returns>
        public VehicleRecord FindVehicle(string id)
        {
            for (int i = 0; i < Vehicles.Count; i++) if (Vehicles[i].Id == id) return Vehicles[i];
            return null;
        }

        /// <summary>
        /// Gets the value of the active vehicle
        /// </summary>
        public VehicleRecord ActiveVehicle => FindVehicle(ActiveVehicleId);

        /// <summary>
        /// Finds the order using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The work order</returns>
        public WorkOrder FindOrder(string id)
        {
            for (int i = 0; i < Orders.Count; i++) if (Orders[i].Id == id) return Orders[i];
            return null;
        }

        /// <summary>
        /// Gets the value of the active order
        /// </summary>
        public WorkOrder ActiveOrder => FindOrder(ActiveOrderId);

        /// <summary>
        /// Finds the order for vehicle using the specified vehicle id
        /// </summary>
        /// <param name="vehicleId">The vehicle id</param>
        /// <returns>The work order</returns>
        public WorkOrder FindOrderForVehicle(string vehicleId)
        {
            for (int i = 0; i < Orders.Count; i++)
            {
                if (Orders[i].VehicleId == vehicleId && Orders[i].State != WorkOrderState.Delivered) return Orders[i];
            }
            return null;
        }

        /// <summary>
        /// Finds the customer using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The customer</returns>
        public Customer FindCustomer(string id)
        {
            for (int i = 0; i < Customers.Count; i++) if (Customers[i].Id == id) return Customers[i];
            return null;
        }

        /// <summary>
        /// Selects the vehicle using the specified vehicle id
        /// </summary>
        /// <param name="vehicleId">The vehicle id</param>
        public void SelectVehicle(string vehicleId)
        {
            if (FindVehicle(vehicleId) != null)
            {
                ActiveVehicleId = vehicleId;
                WorkOrder order = FindOrderForVehicle(vehicleId);
                if (order != null) ActiveOrderId = order.Id;
                SelectedComponentTemplateId = string.Empty;
            }
        }

        /// <summary>
        /// Shows the notice using the specified text
        /// </summary>
        /// <param name="text">The text</param>
        public void ShowNotice(string text)
        {
            LastNotice = text ?? string.Empty;
            NoticeTimer = 4.2f;
        }

        /// <summary>
        /// Plays the sfx using the specified file
        /// </summary>
        /// <param name="file">The file</param>
        public void PlaySfx(string file)
        {
            if (string.IsNullOrEmpty(file)) return;
            SoundCues.Add(file);
            if (SoundCues.Count > 16) SoundCues.RemoveAt(0);
        }

        /// <summary>
        /// Drains the sound cues using the specified target
        /// </summary>
        /// <param name="target">The target</param>
        public void DrainSoundCues(List<string> target)
        {
            if (target == null) return;
            for (int i = 0; i < SoundCues.Count; i++) target.Add(SoundCues[i]);
            SoundCues.Clear();
        }

        /// <summary>
        /// Ensures the faults using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        public void EnsureFaults(VehicleRecord vehicle)
        {
            if (vehicle == null) return;
            if (vehicle.Faults.Count == 0)
            {
                vehicle.Faults = VehicleDatabase.CreateFaults(vehicle);
            }
        }

        /// <summary>
        /// Refreshes the vehicle faults using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        public void RefreshVehicleFaults(VehicleRecord vehicle)
        {
            if (vehicle == null) return;
            List<FaultInstance> active = VehicleDatabase.CreateFaults(vehicle);
            foreach (FaultInstance existing in vehicle.Faults)
            {
                if (existing.Resolved) continue;
                bool findings = false;
                foreach (FaultInstance candidate in active)
                {
                    if (candidate.Kind == existing.Kind && candidate.TargetId == existing.TargetId)
                    {
                        findings = true;
                        break;
                    }
                }
                if (!findings) existing.Resolved = true;
            }
            foreach (FaultInstance candidate in active)
            {
                bool exists = false;
                foreach (FaultInstance existing in vehicle.Faults)
                {
                    if (existing.Kind == candidate.Kind && existing.TargetId == candidate.TargetId)
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists) vehicle.Faults.Add(candidate);
            }
        }

        /// <summary>
        /// Adds the ledger using the specified description
        /// </summary>
        /// <param name="description">The description</param>
        /// <param name="amount">The amount</param>
        public void AddLedger(string description, int amount)
        {
            Ledger.Add(new LedgerEntry
            {
                Id = _nextLedgerId++, Day = Day, Description = description, Amount = amount, Category = amount >= 0 ? "Income" : "Expense"
            });
            Cash += amount;
        }

        /// <summary>
        /// Adds the reputation using the specified points
        /// </summary>
        /// <param name="points">The points</param>
        public void AddReputation(int points)
        {
            if (points <= 0) return;
            ReputationXp += points;
            int[] thresholds = { 0, 150, 400, 900, 1600, 2600 };
            int tier = 0;
            for (int i = 0; i < thresholds.Length; i++) if (ReputationXp >= thresholds[i]) tier = i;
            if (tier > ReputationTier)
            {
                ReputationTier = tier;
                ShowNotice("Reputation increased: " + CurrentReputationName + "!");
            }
        }

        /// <summary>
        /// Nexts the level progress using the specified next threshold
        /// </summary>
        /// <param name="nextThreshold">The next threshold</param>
        /// <returns>The int</returns>
        public int NextLevelProgress(out int nextThreshold)
        {
            int[] thresholds = { 0, 150, 400, 900, 1600, 2600 };
            nextThreshold = ReputationTier < thresholds.Length - 1 ? thresholds[ReputationTier + 1] : thresholds[thresholds.Length - 1];
            return ReputationXp - thresholds[Math.Min(ReputationTier, thresholds.Length - 1)];
        }

        /// <summary>
        /// Currents the day minute
        /// </summary>
        /// <returns>The int</returns>
        public int CurrentDayMinute()
        {
            return (int)(TimeOfDay * 60f);
        }

        /// <summary>
        /// Clocks the label
        /// </summary>
        /// <returns>The string</returns>
        public string ClockLabel()
        {
            int hour = (int)TimeOfDay;
            int minute = (int)((TimeOfDay - hour) * 60f);
            return (hour < 10 ? "0" : "") + hour + ":" + (minute < 10 ? "0" : "") + minute;
        }
    }
}
