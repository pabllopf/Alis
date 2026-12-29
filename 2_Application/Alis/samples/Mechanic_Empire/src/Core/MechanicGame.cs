// --------------------------------------------------------------------------
//  File:MechanicGame.cs
//  Alis: MECHANIC EMPIRE - simulation state, clock, tools, notices and update loop
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.MechanicEmpire
{
    public sealed partial class MechanicGame
    {
        public const float DesignWidth = 1280f;
        public const float DesignHeight = 720f;
        public const int InitialCash = 6000;

        public GameScreen Screen { get; set; } = GameScreen.MainMenu;
        public int Day { get; private set; } = 1;
        public float TimeOfDay { get; private set; } = 8f;
        public int Cash { get; private set; } = InitialCash;
        public int Debt { get; private set; }
        public int ReputationXp { get; private set; }
        public int ReputationTier { get; private set; }
        public string PlayerName { get; set; } = "Alex Morgan";
        public string SaveDirectory { get; set; } = string.Empty;
        public int SaveSlot { get; set; } = 1;
        public float EngineZoom { get; set; } = 1f;

        public readonly Dictionary<string, ToolDefinition> Tools = new Dictionary<string, ToolDefinition>(StringComparer.OrdinalIgnoreCase);
        public readonly HashSet<string> Upgrades = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public readonly List<VehicleRecord> Vehicles = new List<VehicleRecord>();
        public readonly List<Customer> Customers = new List<Customer>();
        public readonly List<WorkOrder> Orders = new List<WorkOrder>();
        public readonly List<Employee> Employees = new List<Employee>();
        public readonly List<WarehouseItem> Warehouse = new List<WarehouseItem>();
        public readonly List<LedgerEntry> Ledger = new List<LedgerEntry>();
        public readonly List<DiagnosisRecord> DiagnosisLog = new List<DiagnosisRecord>();
        public readonly List<MechanicEventInstance> Events = new List<MechanicEventInstance>();
        public readonly List<string> SoundCues = new List<string>();

        public string ActiveVehicleId = string.Empty;
        public string ActiveOrderId = string.Empty;
        public string SelectedComponentTemplateId = string.Empty;
        public string SelectedToolId = "ratchet";
        public DiagnosticTool SelectedDiagnosticTool = DiagnosticTool.BatteryTester;
        public VehicleView ActiveView = VehicleView.Exterior;
        public ActiveInteraction ActiveInteraction { get; set; }
        public TestTrackState Track { get; internal set; } = new TestTrackState();
        public string LastNotice { get; private set; } = string.Empty;
        public float NoticeTimer { get; private set; }
        public bool EngineRunning { get; set; }
        public int NextId { get; private set; } = 1;
        private int _nextLedgerId = 1;
        private int _nextEventId = 1;
        private float _eventTimerHours = 6f;
        private readonly Dictionary<string, float> _employeeProgress = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        public MechanicGame()
        {
            ResetGameState(false);
        }

        public static string[] ReputationNames => new[]
        {
            "Beginner", "Local Mechanic", "Recognized Workshop", "Specialist", "Professional Center", "Automotive Empire"
        };

        public string CurrentReputationName => ReputationNames[Math.Max(0, Math.Min(ReputationNames.Length - 1, ReputationTier))];

        public void NewGame()
        {
            ResetGameState(true);
        }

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

        public void AdvanceHours(float hours)
        {
            if (hours <= 0f) return;
            AdvanceClock(hours, false);
        }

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

        public ToolDefinition Tool(string id)
        {
            return Tools.TryGetValue(id ?? string.Empty, out ToolDefinition tool) ? tool : null;
        }

        public bool HasTool(string id)
        {
            return Tools.TryGetValue(id ?? string.Empty, out ToolDefinition tool) && tool.Owned && tool.Condition > 5f;
        }

        public bool HasUpgrade(string id)
        {
            return Upgrades.Contains(id ?? string.Empty);
        }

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

        public VehicleRecord FindVehicle(string id)
        {
            for (int i = 0; i < Vehicles.Count; i++) if (Vehicles[i].Id == id) return Vehicles[i];
            return null;
        }

        public VehicleRecord ActiveVehicle => FindVehicle(ActiveVehicleId);

        public WorkOrder FindOrder(string id)
        {
            for (int i = 0; i < Orders.Count; i++) if (Orders[i].Id == id) return Orders[i];
            return null;
        }

        public WorkOrder ActiveOrder => FindOrder(ActiveOrderId);

        public WorkOrder FindOrderForVehicle(string vehicleId)
        {
            for (int i = 0; i < Orders.Count; i++)
            {
                if (Orders[i].VehicleId == vehicleId && Orders[i].State != WorkOrderState.Delivered) return Orders[i];
            }
            return null;
        }

        public Customer FindCustomer(string id)
        {
            for (int i = 0; i < Customers.Count; i++) if (Customers[i].Id == id) return Customers[i];
            return null;
        }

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

        public void ShowNotice(string text)
        {
            LastNotice = text ?? string.Empty;
            NoticeTimer = 4.2f;
        }

        public void PlaySfx(string file)
        {
            if (string.IsNullOrEmpty(file)) return;
            SoundCues.Add(file);
            if (SoundCues.Count > 16) SoundCues.RemoveAt(0);
        }

        public void DrainSoundCues(List<string> target)
        {
            if (target == null) return;
            for (int i = 0; i < SoundCues.Count; i++) target.Add(SoundCues[i]);
            SoundCues.Clear();
        }

        public void EnsureFaults(VehicleRecord vehicle)
        {
            if (vehicle == null) return;
            if (vehicle.Faults.Count == 0)
            {
                vehicle.Faults = VehicleDatabase.CreateFaults(vehicle);
            }
        }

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

        public void AddLedger(string description, int amount)
        {
            Ledger.Add(new LedgerEntry
            {
                Id = _nextLedgerId++, Day = Day, Description = description, Amount = amount, Category = amount >= 0 ? "Income" : "Expense"
            });
            Cash += amount;
        }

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

        public int NextLevelProgress(out int nextThreshold)
        {
            int[] thresholds = { 0, 150, 400, 900, 1600, 2600 };
            nextThreshold = ReputationTier < thresholds.Length - 1 ? thresholds[ReputationTier + 1] : thresholds[thresholds.Length - 1];
            return ReputationXp - thresholds[Math.Min(ReputationTier, thresholds.Length - 1)];
        }

        public int CurrentDayMinute()
        {
            return (int)(TimeOfDay * 60f);
        }

        public string ClockLabel()
        {
            int hour = (int)TimeOfDay;
            int minute = (int)((TimeOfDay - hour) * 60f);
            return (hour < 10 ? "0" : "") + hour + ":" + (minute < 10 ? "0" : "") + minute;
        }
    }
}
