// --------------------------------------------------------------------------
//  File:MechanicTypes.cs
//  Alis: MECHANIC EMPIRE - core enums, vehicle/component state and domain models
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.MechanicEmpire
{
    public enum GameScreen
    {
        MainMenu, SaveSelect, Workshop, Vehicle, Engine, Diagnostics, Inventory, WorkOrders,
        Economy, Employees, Upgrades, Customization, TestTrack, Settings, Credits
    }

    public enum VehicleCategory
    {
        Compact, Sedan, Sports, Suv, Van, Classic, Luxury, Race
    }

    public enum Subsystem
    {
        Engine, Transmission, Brakes, Suspension, Electrical, Cooling, Body, Interior
    }

    public enum WorkOrderState
    {
        Pending, Inspection, Diagnosis, WaitingParts, InProgress, Testing, Completed, Delivered
    }

    public enum FluidKind
    {
        EngineOil, Coolant, BrakeFluid, PowerSteering, TransmissionOil, Fuel
    }

    public enum TireType
    {
        Touring, Sport, OffRoad, Winter, Racing
    }

    public enum PaintFinish
    {
        Matte, Gloss, Metallic, Pearl
    }

    public enum EmployeeRole
    {
        GeneralMechanic, EngineSpecialist, Electrician, Bodyworker, Painter, Diagnostician, Receptionist
    }

    public enum DiagnosticTool
    {
        None, ObdScanner, Multimeter, BatteryTester, OilPressureGauge, CompressionTester, Thermometer,
        CoolantPressureTester
    }

    public enum FaultKind
    {
        Misfire, DeadBattery, AlternatorFault, Overheating, OilLeak, LowOilPressure, CloggedFilter,
        InjectionProblem, SensorFault, ElectricalFault, BrakeWear, SuspensionDamage, ClutchWear,
        TransmissionProblem, CoolantLeak
    }

    public enum VehicleView
    {
        Exterior, Front, Rear, Top, Underside, EngineBay, Interior
    }

    public enum MechanicEventKind
    {
        UrgentOrder, SupplierDelay, ToolBreakdown, Inspection, ClassicOffer, VipClient, BonusJob
    }

    public enum ToolCategory
    {
        Hand, Electric, Machine, Diagnostic
    }

    public readonly struct ServiceResult
    {
        public bool Success { get; }
        public string Message { get; }
        public ServiceResult(bool success, string message)
        {
            Success = success;
            Message = message ?? string.Empty;
        }
        public static ServiceResult Ok(string message = "") => new ServiceResult(true, message);
        public static ServiceResult Fail(string message) => new ServiceResult(false, message);
    }

    public sealed class VehicleModelDefinition
    {
        public string Id;
        public string Brand;
        public string Model;
        public int Year;
        public VehicleCategory Category;
        public string EngineFamily;
        public float EnginePowerHp;
        public float WeightKg;
        public float Consumption;
        public string FuelType;
        public string Transmission;
        public string Drivetrain;
        public int BaseValue;
        public string PaintHex;
        public string Plate;
        public string DefaultFaultProfile;
    }

    public sealed class ComponentTemplate
    {
        public string Id;
        public string Name;
        public string Description;
        public Subsystem Subsystem;
        public float BasePrice;
        public bool Repairable = true;
        public string EngineFamily;
        public string RepairTool;
        public bool TorqueSensitive;
        public bool NeedsLift;
        public FluidKind? DrainedFluid;
        public List<string> Prerequisites = new List<string>();
        public float DiagramX;
        public float DiagramY;
        public float DiagramW = 54f;
        public float DiagramH = 40f;
        public float ConditionThreshold = 45f;
    }

    public sealed class VehicleComponent
    {
        public string Id = string.Empty;
        public string TemplateId = string.Empty;
        public string Name = string.Empty;
        public Subsystem Subsystem;
        public float Condition = 100f;
        public float Wear;
        public float Damage;
        public float Dirt;
        public float Corrosion;
        public float Temperature = 24f;
        public float Quality = 80f;
        public float Reliability = 85f;
        public bool Installed = true;
        public bool Connected = true;
        public bool FastenersRemoved;
        public bool NegativeDisconnected;
        public bool PositiveDisconnected;
        public bool Misinstalled;
        public bool Repairable = true;
        public float Price;
        public string EngineFamily = string.Empty;
        public bool TorqueSensitive;
        public List<string> Prerequisites = new List<string>();
        public HashSet<string> CompletedSteps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public float OverallCondition => Math.Max(0f, Math.Min(100f, Condition));
        public bool Removable => ChemistryInstalled() && Installed;
        private bool ChemistryInstalled() => Installed;
        public bool IsServicable => Installed && Condition < 95f;
    }

    public sealed class FluidState
    {
        public FluidKind Kind;
        public string Name;
        public float Level = 100f;
        public float Capacity;
        public float Quality = 100f;
        public float Temperature = 22f;
        public bool Leaking;
    }

    public sealed class TireState
    {
        public int Index;
        public string Position;
        public TireType Type = TireType.Touring;
        public float PressurePsi = 32f;
        public float Wear;
        public float Damage;
        public bool Mounted = true;
        public bool Balanced = true;
        public float Overall => Math.Max(0f, Math.Min(100f, 100f - Wear * 0.75f - Damage * 0.5f));
    }

    public sealed class FaultInstance
    {
        public string Id = string.Empty;
        public FaultKind Kind;
        public string TargetId = string.Empty;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public DiagnosticTool RequiredTool;
        public float Severity = 50f;
        public bool Discovered;
        public bool Confirmed;
        public bool Resolved;
        public bool VisibleOnInspection;
        public string Symptom = string.Empty;
    }

    public sealed class Customer
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public int PortraitIndex;
        public int Budget;
        public int Exigency = 2;
        public float PatienceHours = 12f;
        public string Preference = string.Empty;
        public int History;
    }

    public sealed class WorkOrder
    {
        public string Id = string.Empty;
        public string CustomerId = string.Empty;
        public string VehicleId = string.Empty;
        public string ReportedProblem = string.Empty;
        public WorkOrderState State = WorkOrderState.Pending;
        public int QuoteAmount;
        public bool QuoteSent;
        public bool QuoteApproved;
        public int DeadlineDay = 1;
        public int DeadlineHour = 18;
        public int Reward;
        public int Satisfaction = 70;
        public bool Paid;
        public bool InvoiceIssued;
        public string AssignedEmployeeId = string.Empty;
        public bool Urgent;
        public int CreatedDay = 1;
    }

    public sealed class Employee
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public EmployeeRole Role;
        public float Skill = 55f;
        public float Experience;
        public float Speed = 1f;
        public float Precision = 0.7f;
        public int Salary = 120;
        public float Fatigue;
        public bool Hired;
        public string AssignedOrderId = string.Empty;
        public int PortraitIndex;
    }

    public sealed class WarehouseItem
    {
        public string TemplateId = string.Empty;
        public int Quantity;
        public float Quality = 80f;
        public int UnitCost;
        public string SupplierId = string.Empty;
    }

    public sealed class Supplier
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public float PriceMultiplier = 1f;
        public float Availability = 1f;
        public int DeliveryHours = 1;
    }

    public sealed class LedgerEntry
    {
        public int Id;
        public int Day;
        public string Description = string.Empty;
        public int Amount;
        public string Category = string.Empty;
    }

    public sealed class MechanicEventInstance
    {
        public string Id = string.Empty;
        public MechanicEventKind Kind;
        public string Title = string.Empty;
        public string Description = string.Empty;
        public float RemainingHours = 12f;
        public bool Active = true;
        public string TargetId = string.Empty;
        public int Value;
    }

    public sealed class DiagnosisRecord
    {
        public int Day;
        public string VehicleId = string.Empty;
        public DiagnosticTool Tool;
        public string Summary = string.Empty;
        public string Detail = string.Empty;
        public int Findings;
    }

    public sealed class RepairOptionDefinition
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string ToolId = string.Empty;
        public int Cost;
        public float Hours;
        public float ConditionGain;
        public float WearReduction;
        public float DirtReduction;
        public float CorrosionReduction;
        public float DamageReduction;
        public string TargetTemplateId = string.Empty;
    }

    public sealed class ToolDefinition
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public ToolCategory Category;
        public float Condition = 100f;
        public float Speed = 1f;
        public float Precision = 0.8f;
        public bool Owned;
        public int Price;
        public string Description = string.Empty;
    }

    public sealed class WorkshopUpgradeDefinition
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public int Cost;
        public string ZoneName = string.Empty;
        public string UnlocksTask = string.Empty;
        public float SpeedBonus;
        public float PrecisionBonus;
        public int ReputationRequired;
    }

    public sealed class VehicleModificationDefinition
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Description = string.Empty;
        public string Category = string.Empty;
        public int Price;
        public float PowerBonus;
        public float HandlingBonus;
        public float BrakingBonus;
        public float ValueBonus;
    }

    public sealed class ActiveInteraction
    {
        public string VehicleId = string.Empty;
        public string ComponentId = string.Empty;
        public string Action = string.Empty;
        public string ToolId = string.Empty;
        public string Label = string.Empty;
        public float Duration;
        public float Elapsed;
        public string RepairId = string.Empty;
        public bool Diagnostic;
        public DiagnosticTool DiagnosticTool;
        public float Progress => Duration <= 0.001f ? 1f : Math.Max(0f, Math.Min(1f, Elapsed / Duration));
    }

    public sealed class VehicleRecord
    {
        public string Id = string.Empty;
        public string ModelId = string.Empty;
        public int MileageKm;
        public string Plate = string.Empty;
        public string PaintColor = "#3f78b8";
        public PaintFinish Finish = PaintFinish.Gloss;
        public string RimStyle = "Stock";
        public string Vinyl = string.Empty;
        public bool OwnedByPlayer;
        public bool IsRestorationProject;
        public bool Restored;
        public bool InWorkshop = true;
        public bool Sold;
        public float ValueMultiplier = 1f;
        public bool AlignmentOk = true;
        public List<VehicleComponent> Components = new List<VehicleComponent>();
        public Dictionary<FluidKind, FluidState> Fluids = new Dictionary<FluidKind, FluidState>();
        public List<TireState> Tires = new List<TireState>();
        public List<FaultInstance> Faults = new List<FaultInstance>();
        public List<string> InstalledMods = new List<string>();

        public VehicleComponent FindComponent(string templateId)
        {
            for (int i = 0; i < Components.Count; i++)
            {
                if (string.Equals(Components[i].TemplateId, templateId, StringComparison.OrdinalIgnoreCase))
                {
                    return Components[i];
                }
            }
            return null;
        }

        public VehicleComponent FindComponentByInstanceId(string instanceId)
        {
            for (int i = 0; i < Components.Count; i++)
            {
                if (string.Equals(Components[i].Id, instanceId, StringComparison.OrdinalIgnoreCase)) return Components[i];
            }
            return null;
        }

        public float OverallCondition()
        {
            if (Components.Count == 0) return 0f;
            float total = 0f;
            for (int i = 0; i < Components.Count; i++) total += Components[i].OverallCondition;
            return total / Components.Count;
        }

        public bool AllFaultsResolved()
        {
            for (int i = 0; i < Faults.Count; i++)
            {
                if (!Faults[i].Resolved) return false;
            }
            return true;
        }

        public bool AllComponentsAssembled()
        {
            for (int i = 0; i < Components.Count; i++)
            {
                VehicleComponent c = Components[i];
                if (!c.Installed || !c.Connected || c.FastenersRemoved) return false;
            }
            return true;
        }
    }

    public sealed class TestTrackState
    {
        public bool Active;
        public string VehicleId = string.Empty;
        public string OrderId = string.Empty;
        public float X = 640f;
        public float Y = 360f;
        public float Heading;
        public float Speed;
        public float EngineTemp = 24f;
        public float Rpm = 850f;
        public float Throttle;
        public float Brake;
        public float Steer;
        public float Distance;
        public float PeakSpeed;
        public float AccelerationTime = -1f;
        public float BrakingDistance;
        public float TestTime;
        public bool BrakeTestArmed;
        public float BrakeStartSpeed;
        public float Stability;
        public string ResultMessage = string.Empty;
        public bool TestPassed;
    }
}
