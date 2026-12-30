// --------------------------------------------------------------------------
//  File:MechanicTypes.cs
//  Alis: MECHANIC EMPIRE - core enums, vehicle/component state and domain models
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.MechanicEmpire
{
    /// <summary>
    /// The game screen enum
    /// </summary>
    public enum GameScreen
    {
        /// <summary>
        /// The main menu game screen
        /// </summary>
        MainMenu, /// <summary>
/// The save select game screen
/// </summary>
SaveSelect, /// <summary>
/// The workshop game screen
/// </summary>
Workshop, /// <summary>
/// The vehicle game screen
/// </summary>
Vehicle, /// <summary>
/// The engine game screen
/// </summary>
Engine, /// <summary>
/// The diagnostics game screen
/// </summary>
Diagnostics, /// <summary>
/// The inventory game screen
/// </summary>
Inventory, /// <summary>
/// The work orders game screen
/// </summary>
WorkOrders,
        /// <summary>
        /// The economy game screen
        /// </summary>
        Economy, /// <summary>
/// The employees game screen
/// </summary>
Employees, /// <summary>
/// The upgrades game screen
/// </summary>
Upgrades, /// <summary>
/// The customization game screen
/// </summary>
Customization, /// <summary>
/// The test track game screen
/// </summary>
TestTrack, /// <summary>
/// The settings game screen
/// </summary>
Settings, /// <summary>
/// The credits game screen
/// </summary>
Credits
    }

    /// <summary>
    /// The vehicle category enum
    /// </summary>
    public enum VehicleCategory
    {
        /// <summary>
        /// The compact vehicle category
        /// </summary>
        Compact, /// <summary>
/// The sedan vehicle category
/// </summary>
Sedan, /// <summary>
/// The sports vehicle category
/// </summary>
Sports, /// <summary>
/// The suv vehicle category
/// </summary>
Suv, /// <summary>
/// The van vehicle category
/// </summary>
Van, /// <summary>
/// The classic vehicle category
/// </summary>
Classic, /// <summary>
/// The luxury vehicle category
/// </summary>
Luxury, /// <summary>
/// The race vehicle category
/// </summary>
Race
    }

    /// <summary>
    /// The subsystem enum
    /// </summary>
    public enum Subsystem
    {
        /// <summary>
        /// The engine subsystem
        /// </summary>
        Engine, /// <summary>
/// The transmission subsystem
/// </summary>
Transmission, /// <summary>
/// The brakes subsystem
/// </summary>
Brakes, /// <summary>
/// The suspension subsystem
/// </summary>
Suspension, /// <summary>
/// The electrical subsystem
/// </summary>
Electrical, /// <summary>
/// The cooling subsystem
/// </summary>
Cooling, /// <summary>
/// The body subsystem
/// </summary>
Body, /// <summary>
/// The interior subsystem
/// </summary>
Interior
    }

    /// <summary>
    /// The work order state enum
    /// </summary>
    public enum WorkOrderState
    {
        /// <summary>
        /// The pending work order state
        /// </summary>
        Pending, /// <summary>
/// The inspection work order state
/// </summary>
Inspection, /// <summary>
/// The diagnosis work order state
/// </summary>
Diagnosis, /// <summary>
/// The waiting parts work order state
/// </summary>
WaitingParts, /// <summary>
/// The in progress work order state
/// </summary>
InProgress, /// <summary>
/// The testing work order state
/// </summary>
Testing, /// <summary>
/// The completed work order state
/// </summary>
Completed, /// <summary>
/// The delivered work order state
/// </summary>
Delivered
    }

    /// <summary>
    /// The fluid kind enum
    /// </summary>
    public enum FluidKind
    {
        /// <summary>
        /// The engine oil fluid kind
        /// </summary>
        EngineOil, /// <summary>
/// The coolant fluid kind
/// </summary>
Coolant, /// <summary>
/// The brake fluid fluid kind
/// </summary>
BrakeFluid, /// <summary>
/// The power steering fluid kind
/// </summary>
PowerSteering, /// <summary>
/// The transmission oil fluid kind
/// </summary>
TransmissionOil, /// <summary>
/// The fuel fluid kind
/// </summary>
Fuel
    }

    /// <summary>
    /// The tire type enum
    /// </summary>
    public enum TireType
    {
        /// <summary>
        /// The touring tire type
        /// </summary>
        Touring, /// <summary>
/// The sport tire type
/// </summary>
Sport, /// <summary>
/// The off road tire type
/// </summary>
OffRoad, /// <summary>
/// The winter tire type
/// </summary>
Winter, /// <summary>
/// The racing tire type
/// </summary>
Racing
    }

    /// <summary>
    /// The paint finish enum
    /// </summary>
    public enum PaintFinish
    {
        /// <summary>
        /// The matte paint finish
        /// </summary>
        Matte, /// <summary>
/// The gloss paint finish
/// </summary>
Gloss, /// <summary>
/// The metallic paint finish
/// </summary>
Metallic, /// <summary>
/// The pearl paint finish
/// </summary>
Pearl
    }

    /// <summary>
    /// The employee role enum
    /// </summary>
    public enum EmployeeRole
    {
        /// <summary>
        /// The general mechanic employee role
        /// </summary>
        GeneralMechanic, /// <summary>
/// The engine specialist employee role
/// </summary>
EngineSpecialist, /// <summary>
/// The electrician employee role
/// </summary>
Electrician, /// <summary>
/// The bodyworker employee role
/// </summary>
Bodyworker, /// <summary>
/// The painter employee role
/// </summary>
Painter, /// <summary>
/// The diagnostician employee role
/// </summary>
Diagnostician, /// <summary>
/// The receptionist employee role
/// </summary>
Receptionist
    }

    /// <summary>
    /// The diagnostic tool enum
    /// </summary>
    public enum DiagnosticTool
    {
        /// <summary>
        /// The none diagnostic tool
        /// </summary>
        None, /// <summary>
/// The obd scanner diagnostic tool
/// </summary>
ObdScanner, /// <summary>
/// The multimeter diagnostic tool
/// </summary>
Multimeter, /// <summary>
/// The battery tester diagnostic tool
/// </summary>
BatteryTester, /// <summary>
/// The oil pressure gauge diagnostic tool
/// </summary>
OilPressureGauge, /// <summary>
/// The compression tester diagnostic tool
/// </summary>
CompressionTester, /// <summary>
/// The thermometer diagnostic tool
/// </summary>
Thermometer,
        /// <summary>
        /// The coolant pressure tester diagnostic tool
        /// </summary>
        CoolantPressureTester
    }

    /// <summary>
    /// The fault kind enum
    /// </summary>
    public enum FaultKind
    {
        /// <summary>
        /// The misfire fault kind
        /// </summary>
        Misfire, /// <summary>
/// The dead battery fault kind
/// </summary>
DeadBattery, /// <summary>
/// The alternator fault fault kind
/// </summary>
AlternatorFault, /// <summary>
/// The overheating fault kind
/// </summary>
Overheating, /// <summary>
/// The oil leak fault kind
/// </summary>
OilLeak, /// <summary>
/// The low oil pressure fault kind
/// </summary>
LowOilPressure, /// <summary>
/// The clogged filter fault kind
/// </summary>
CloggedFilter,
        /// <summary>
        /// The injection problem fault kind
        /// </summary>
        InjectionProblem, /// <summary>
/// The sensor fault fault kind
/// </summary>
SensorFault, /// <summary>
/// The electrical fault fault kind
/// </summary>
ElectricalFault, /// <summary>
/// The brake wear fault kind
/// </summary>
BrakeWear, /// <summary>
/// The suspension damage fault kind
/// </summary>
SuspensionDamage, /// <summary>
/// The clutch wear fault kind
/// </summary>
ClutchWear,
        /// <summary>
        /// The transmission problem fault kind
        /// </summary>
        TransmissionProblem, /// <summary>
/// The coolant leak fault kind
/// </summary>
CoolantLeak
    }

    /// <summary>
    /// The vehicle view enum
    /// </summary>
    public enum VehicleView
    {
        /// <summary>
        /// The exterior vehicle view
        /// </summary>
        Exterior, /// <summary>
/// The front vehicle view
/// </summary>
Front, /// <summary>
/// The rear vehicle view
/// </summary>
Rear, /// <summary>
/// The top vehicle view
/// </summary>
Top, /// <summary>
/// The underside vehicle view
/// </summary>
Underside, /// <summary>
/// The engine bay vehicle view
/// </summary>
EngineBay, /// <summary>
/// The interior vehicle view
/// </summary>
Interior
    }

    /// <summary>
    /// The mechanic event kind enum
    /// </summary>
    public enum MechanicEventKind
    {
        /// <summary>
        /// The urgent order mechanic event kind
        /// </summary>
        UrgentOrder, /// <summary>
/// The supplier delay mechanic event kind
/// </summary>
SupplierDelay, /// <summary>
/// The tool breakdown mechanic event kind
/// </summary>
ToolBreakdown, /// <summary>
/// The inspection mechanic event kind
/// </summary>
Inspection, /// <summary>
/// The classic offer mechanic event kind
/// </summary>
ClassicOffer, /// <summary>
/// The vip client mechanic event kind
/// </summary>
VipClient, /// <summary>
/// The bonus job mechanic event kind
/// </summary>
BonusJob
    }

    /// <summary>
    /// The tool category enum
    /// </summary>
    public enum ToolCategory
    {
        /// <summary>
        /// The hand tool category
        /// </summary>
        Hand, /// <summary>
/// The electric tool category
/// </summary>
Electric, /// <summary>
/// The machine tool category
/// </summary>
Machine, /// <summary>
/// The diagnostic tool category
/// </summary>
Diagnostic
    }

    /// <summary>
    /// The service result
    /// </summary>
    public readonly struct ServiceResult
    {
        /// <summary>
        /// Gets the value of the success
        /// </summary>
        public bool Success { get; }
        /// <summary>
        /// Gets the value of the message
        /// </summary>
        public string Message { get; }
        /// <summary>
        /// Initializes a new instance of the <see cref="ServiceResult"/> class
        /// </summary>
        /// <param name="success">The success</param>
        /// <param name="message">The message</param>
        public ServiceResult(bool success, string message)
        {
            Success = success;
            Message = message ?? string.Empty;
        }
        /// <summary>
        /// Oks the message
        /// </summary>
        /// <param name="message">The message</param>
        /// <returns>The service result</returns>
        public static ServiceResult Ok(string message = "") => new ServiceResult(true, message);
        /// <summary>
        /// Fails the message
        /// </summary>
        /// <param name="message">The message</param>
        /// <returns>The service result</returns>
        public static ServiceResult Fail(string message) => new ServiceResult(false, message);
    }

    /// <summary>
    /// The vehicle model definition class
    /// </summary>
    public sealed class VehicleModelDefinition
    {
        /// <summary>
        /// The id
        /// </summary>
        public string Id;
        /// <summary>
        /// The brand
        /// </summary>
        public string Brand;
        /// <summary>
        /// The model
        /// </summary>
        public string Model;
        /// <summary>
        /// The year
        /// </summary>
        public int Year;
        /// <summary>
        /// The category
        /// </summary>
        public VehicleCategory Category;
        /// <summary>
        /// The engine family
        /// </summary>
        public string EngineFamily;
        /// <summary>
        /// The engine power hp
        /// </summary>
        public float EnginePowerHp;
        /// <summary>
        /// The weight kg
        /// </summary>
        public float WeightKg;
        /// <summary>
        /// The consumption
        /// </summary>
        public float Consumption;
        /// <summary>
        /// The fuel type
        /// </summary>
        public string FuelType;
        /// <summary>
        /// The transmission
        /// </summary>
        public string Transmission;
        /// <summary>
        /// The drivetrain
        /// </summary>
        public string Drivetrain;
        /// <summary>
        /// The base value
        /// </summary>
        public int BaseValue;
        /// <summary>
        /// The paint hex
        /// </summary>
        public string PaintHex;
        /// <summary>
        /// The plate
        /// </summary>
        public string Plate;
        /// <summary>
        /// The default fault profile
        /// </summary>
        public string DefaultFaultProfile;
    }

    /// <summary>
    /// The component template class
    /// </summary>
    public sealed class ComponentTemplate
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
        /// The description
        /// </summary>
        public string Description;
        /// <summary>
        /// The subsystem
        /// </summary>
        public Subsystem Subsystem;
        /// <summary>
        /// The base price
        /// </summary>
        public float BasePrice;
        /// <summary>
        /// The repairable
        /// </summary>
        public bool Repairable = true;
        /// <summary>
        /// The engine family
        /// </summary>
        public string EngineFamily;
        /// <summary>
        /// The repair tool
        /// </summary>
        public string RepairTool;
        /// <summary>
        /// The torque sensitive
        /// </summary>
        public bool TorqueSensitive;
        /// <summary>
        /// The needs lift
        /// </summary>
        public bool NeedsLift;
        /// <summary>
        /// The drained fluid
        /// </summary>
        public FluidKind? DrainedFluid;
        /// <summary>
        /// The list
        /// </summary>
        public List<string> Prerequisites = new List<string>();
        /// <summary>
        /// The diagram
        /// </summary>
        public float DiagramX;
        /// <summary>
        /// The diagram
        /// </summary>
        public float DiagramY;
        /// <summary>
        /// The diagram
        /// </summary>
        public float DiagramW = 54f;
        /// <summary>
        /// The diagram
        /// </summary>
        public float DiagramH = 40f;
        /// <summary>
        /// The condition threshold
        /// </summary>
        public float ConditionThreshold = 45f;
    }

    /// <summary>
    /// The vehicle component class
    /// </summary>
    public sealed class VehicleComponent
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string TemplateId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The subsystem
        /// </summary>
        public Subsystem Subsystem;
        /// <summary>
        /// The condition
        /// </summary>
        public float Condition = 100f;
        /// <summary>
        /// The wear
        /// </summary>
        public float Wear;
        /// <summary>
        /// The damage
        /// </summary>
        public float Damage;
        /// <summary>
        /// The dirt
        /// </summary>
        public float Dirt;
        /// <summary>
        /// The corrosion
        /// </summary>
        public float Corrosion;
        /// <summary>
        /// The temperature
        /// </summary>
        public float Temperature = 24f;
        /// <summary>
        /// The quality
        /// </summary>
        public float Quality = 80f;
        /// <summary>
        /// The reliability
        /// </summary>
        public float Reliability = 85f;
        /// <summary>
        /// The installed
        /// </summary>
        public bool Installed = true;
        /// <summary>
        /// The connected
        /// </summary>
        public bool Connected = true;
        /// <summary>
        /// The fasteners removed
        /// </summary>
        public bool FastenersRemoved;
        /// <summary>
        /// The negative disconnected
        /// </summary>
        public bool NegativeDisconnected;
        /// <summary>
        /// The positive disconnected
        /// </summary>
        public bool PositiveDisconnected;
        /// <summary>
        /// The misinstalled
        /// </summary>
        public bool Misinstalled;
        /// <summary>
        /// The repairable
        /// </summary>
        public bool Repairable = true;
        /// <summary>
        /// The price
        /// </summary>
        public float Price;
        /// <summary>
        /// The empty
        /// </summary>
        public string EngineFamily = string.Empty;
        /// <summary>
        /// The torque sensitive
        /// </summary>
        public bool TorqueSensitive;
        /// <summary>
        /// The list
        /// </summary>
        public List<string> Prerequisites = new List<string>();
        /// <summary>
        /// The ordinal ignore case
        /// </summary>
        public HashSet<string> CompletedSteps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets the value of the overall condition
        /// </summary>
        public float OverallCondition => Math.Max(0f, Math.Min(100f, Condition));
        /// <summary>
        /// Gets the value of the removable
        /// </summary>
        public bool Removable => ChemistryInstalled() && Installed;
        /// <summary>
        /// Chemistries the installed
        /// </summary>
        /// <returns>The bool</returns>
        private bool ChemistryInstalled() => Installed;
        /// <summary>
        /// Gets the value of the is servicable
        /// </summary>
        public bool IsServicable => Installed && Condition < 95f;
    }

    /// <summary>
    /// The fluid state class
    /// </summary>
    public sealed class FluidState
    {
        /// <summary>
        /// The kind
        /// </summary>
        public FluidKind Kind;
        /// <summary>
        /// The name
        /// </summary>
        public string Name;
        /// <summary>
        /// The level
        /// </summary>
        public float Level = 100f;
        /// <summary>
        /// The capacity
        /// </summary>
        public float Capacity;
        /// <summary>
        /// The quality
        /// </summary>
        public float Quality = 100f;
        /// <summary>
        /// The temperature
        /// </summary>
        public float Temperature = 22f;
        /// <summary>
        /// The leaking
        /// </summary>
        public bool Leaking;
    }

    /// <summary>
    /// The tire state class
    /// </summary>
    public sealed class TireState
    {
        /// <summary>
        /// The index
        /// </summary>
        public int Index;
        /// <summary>
        /// The position
        /// </summary>
        public string Position;
        /// <summary>
        /// The touring
        /// </summary>
        public TireType Type = TireType.Touring;
        /// <summary>
        /// The pressure psi
        /// </summary>
        public float PressurePsi = 32f;
        /// <summary>
        /// The wear
        /// </summary>
        public float Wear;
        /// <summary>
        /// The damage
        /// </summary>
        public float Damage;
        /// <summary>
        /// The mounted
        /// </summary>
        public bool Mounted = true;
        /// <summary>
        /// The balanced
        /// </summary>
        public bool Balanced = true;
        /// <summary>
        /// Gets the value of the overall
        /// </summary>
        public float Overall => Math.Max(0f, Math.Min(100f, 100f - Wear * 0.75f - Damage * 0.5f));
    }

    /// <summary>
    /// The fault instance class
    /// </summary>
    public sealed class FaultInstance
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The kind
        /// </summary>
        public FaultKind Kind;
        /// <summary>
        /// The empty
        /// </summary>
        public string TargetId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The required tool
        /// </summary>
        public DiagnosticTool RequiredTool;
        /// <summary>
        /// The severity
        /// </summary>
        public float Severity = 50f;
        /// <summary>
        /// The discovered
        /// </summary>
        public bool Discovered;
        /// <summary>
        /// The confirmed
        /// </summary>
        public bool Confirmed;
        /// <summary>
        /// The resolved
        /// </summary>
        public bool Resolved;
        /// <summary>
        /// The visible on inspection
        /// </summary>
        public bool VisibleOnInspection;
        /// <summary>
        /// The empty
        /// </summary>
        public string Symptom = string.Empty;
    }

    /// <summary>
    /// The customer class
    /// </summary>
    public sealed class Customer
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The portrait index
        /// </summary>
        public int PortraitIndex;
        /// <summary>
        /// The budget
        /// </summary>
        public int Budget;
        /// <summary>
        /// The exigency
        /// </summary>
        public int Exigency = 2;
        /// <summary>
        /// The patience hours
        /// </summary>
        public float PatienceHours = 12f;
        /// <summary>
        /// The empty
        /// </summary>
        public string Preference = string.Empty;
        /// <summary>
        /// The history
        /// </summary>
        public int History;
    }

    /// <summary>
    /// The work order class
    /// </summary>
    public sealed class WorkOrder
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string CustomerId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string VehicleId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ReportedProblem = string.Empty;
        /// <summary>
        /// The pending
        /// </summary>
        public WorkOrderState State = WorkOrderState.Pending;
        /// <summary>
        /// The quote amount
        /// </summary>
        public int QuoteAmount;
        /// <summary>
        /// The quote sent
        /// </summary>
        public bool QuoteSent;
        /// <summary>
        /// The quote approved
        /// </summary>
        public bool QuoteApproved;
        /// <summary>
        /// The deadline day
        /// </summary>
        public int DeadlineDay = 1;
        /// <summary>
        /// The deadline hour
        /// </summary>
        public int DeadlineHour = 18;
        /// <summary>
        /// The reward
        /// </summary>
        public int Reward;
        /// <summary>
        /// The satisfaction
        /// </summary>
        public int Satisfaction = 70;
        /// <summary>
        /// The paid
        /// </summary>
        public bool Paid;
        /// <summary>
        /// The invoice issued
        /// </summary>
        public bool InvoiceIssued;
        /// <summary>
        /// The empty
        /// </summary>
        public string AssignedEmployeeId = string.Empty;
        /// <summary>
        /// The urgent
        /// </summary>
        public bool Urgent;
        /// <summary>
        /// The created day
        /// </summary>
        public int CreatedDay = 1;
    }

    /// <summary>
    /// The employee class
    /// </summary>
    public sealed class Employee
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The role
        /// </summary>
        public EmployeeRole Role;
        /// <summary>
        /// The skill
        /// </summary>
        public float Skill = 55f;
        /// <summary>
        /// The experience
        /// </summary>
        public float Experience;
        /// <summary>
        /// The speed
        /// </summary>
        public float Speed = 1f;
        /// <summary>
        /// The precision
        /// </summary>
        public float Precision = 0.7f;
        /// <summary>
        /// The salary
        /// </summary>
        public int Salary = 120;
        /// <summary>
        /// The fatigue
        /// </summary>
        public float Fatigue;
        /// <summary>
        /// The hired
        /// </summary>
        public bool Hired;
        /// <summary>
        /// The empty
        /// </summary>
        public string AssignedOrderId = string.Empty;
        /// <summary>
        /// The portrait index
        /// </summary>
        public int PortraitIndex;
    }

    /// <summary>
    /// The warehouse item class
    /// </summary>
    public sealed class WarehouseItem
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string TemplateId = string.Empty;
        /// <summary>
        /// The quantity
        /// </summary>
        public int Quantity;
        /// <summary>
        /// The quality
        /// </summary>
        public float Quality = 80f;
        /// <summary>
        /// The unit cost
        /// </summary>
        public int UnitCost;
        /// <summary>
        /// The empty
        /// </summary>
        public string SupplierId = string.Empty;
    }

    /// <summary>
    /// The supplier class
    /// </summary>
    public sealed class Supplier
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The price multiplier
        /// </summary>
        public float PriceMultiplier = 1f;
        /// <summary>
        /// The availability
        /// </summary>
        public float Availability = 1f;
        /// <summary>
        /// The delivery hours
        /// </summary>
        public int DeliveryHours = 1;
    }

    /// <summary>
    /// The ledger entry class
    /// </summary>
    public sealed class LedgerEntry
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The day
        /// </summary>
        public int Day;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The amount
        /// </summary>
        public int Amount;
        /// <summary>
        /// The empty
        /// </summary>
        public string Category = string.Empty;
    }

    /// <summary>
    /// The mechanic event instance class
    /// </summary>
    public sealed class MechanicEventInstance
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The kind
        /// </summary>
        public MechanicEventKind Kind;
        /// <summary>
        /// The empty
        /// </summary>
        public string Title = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The remaining hours
        /// </summary>
        public float RemainingHours = 12f;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active = true;
        /// <summary>
        /// The empty
        /// </summary>
        public string TargetId = string.Empty;
        /// <summary>
        /// The value
        /// </summary>
        public int Value;
    }

    /// <summary>
    /// The diagnosis record class
    /// </summary>
    public sealed class DiagnosisRecord
    {
        /// <summary>
        /// The day
        /// </summary>
        public int Day;
        /// <summary>
        /// The empty
        /// </summary>
        public string VehicleId = string.Empty;
        /// <summary>
        /// The tool
        /// </summary>
        public DiagnosticTool Tool;
        /// <summary>
        /// The empty
        /// </summary>
        public string Summary = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Detail = string.Empty;
        /// <summary>
        /// The findings
        /// </summary>
        public int Findings;
    }

    /// <summary>
    /// The repair option definition class
    /// </summary>
    public sealed class RepairOptionDefinition
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ToolId = string.Empty;
        /// <summary>
        /// The cost
        /// </summary>
        public int Cost;
        /// <summary>
        /// The hours
        /// </summary>
        public float Hours;
        /// <summary>
        /// The condition gain
        /// </summary>
        public float ConditionGain;
        /// <summary>
        /// The wear reduction
        /// </summary>
        public float WearReduction;
        /// <summary>
        /// The dirt reduction
        /// </summary>
        public float DirtReduction;
        /// <summary>
        /// The corrosion reduction
        /// </summary>
        public float CorrosionReduction;
        /// <summary>
        /// The damage reduction
        /// </summary>
        public float DamageReduction;
        /// <summary>
        /// The empty
        /// </summary>
        public string TargetTemplateId = string.Empty;
    }

    /// <summary>
    /// The tool definition class
    /// </summary>
    public sealed class ToolDefinition
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The category
        /// </summary>
        public ToolCategory Category;
        /// <summary>
        /// The condition
        /// </summary>
        public float Condition = 100f;
        /// <summary>
        /// The speed
        /// </summary>
        public float Speed = 1f;
        /// <summary>
        /// The precision
        /// </summary>
        public float Precision = 0.8f;
        /// <summary>
        /// The owned
        /// </summary>
        public bool Owned;
        /// <summary>
        /// The price
        /// </summary>
        public int Price;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
    }

    /// <summary>
    /// The workshop upgrade definition class
    /// </summary>
    public sealed class WorkshopUpgradeDefinition
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The cost
        /// </summary>
        public int Cost;
        /// <summary>
        /// The empty
        /// </summary>
        public string ZoneName = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string UnlocksTask = string.Empty;
        /// <summary>
        /// The speed bonus
        /// </summary>
        public float SpeedBonus;
        /// <summary>
        /// The precision bonus
        /// </summary>
        public float PrecisionBonus;
        /// <summary>
        /// The reputation required
        /// </summary>
        public int ReputationRequired;
    }

    /// <summary>
    /// The vehicle modification definition class
    /// </summary>
    public sealed class VehicleModificationDefinition
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Category = string.Empty;
        /// <summary>
        /// The price
        /// </summary>
        public int Price;
        /// <summary>
        /// The power bonus
        /// </summary>
        public float PowerBonus;
        /// <summary>
        /// The handling bonus
        /// </summary>
        public float HandlingBonus;
        /// <summary>
        /// The braking bonus
        /// </summary>
        public float BrakingBonus;
        /// <summary>
        /// The value bonus
        /// </summary>
        public float ValueBonus;
    }

    /// <summary>
    /// The active interaction class
    /// </summary>
    public sealed class ActiveInteraction
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string VehicleId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ComponentId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Action = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ToolId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Label = string.Empty;
        /// <summary>
        /// The duration
        /// </summary>
        public float Duration;
        /// <summary>
        /// The elapsed
        /// </summary>
        public float Elapsed;
        /// <summary>
        /// The empty
        /// </summary>
        public string RepairId = string.Empty;
        /// <summary>
        /// The diagnostic
        /// </summary>
        public bool Diagnostic;
        /// <summary>
        /// The diagnostic tool
        /// </summary>
        public DiagnosticTool DiagnosticTool;
        /// <summary>
        /// Gets the value of the progress
        /// </summary>
        public float Progress => Duration <= 0.001f ? 1f : Math.Max(0f, Math.Min(1f, Elapsed / Duration));
    }

    /// <summary>
    /// The vehicle record class
    /// </summary>
    public sealed class VehicleRecord
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string ModelId = string.Empty;
        /// <summary>
        /// The mileage km
        /// </summary>
        public int MileageKm;
        /// <summary>
        /// The empty
        /// </summary>
        public string Plate = string.Empty;
        /// <summary>
        /// The paint color
        /// </summary>
        public string PaintColor = "#3f78b8";
        /// <summary>
        /// The gloss
        /// </summary>
        public PaintFinish Finish = PaintFinish.Gloss;
        /// <summary>
        /// The rim style
        /// </summary>
        public string RimStyle = "Stock";
        /// <summary>
        /// The empty
        /// </summary>
        public string Vinyl = string.Empty;
        /// <summary>
        /// The owned by player
        /// </summary>
        public bool OwnedByPlayer;
        /// <summary>
        /// The is restoration project
        /// </summary>
        public bool IsRestorationProject;
        /// <summary>
        /// The restored
        /// </summary>
        public bool Restored;
        /// <summary>
        /// The in workshop
        /// </summary>
        public bool InWorkshop = true;
        /// <summary>
        /// The sold
        /// </summary>
        public bool Sold;
        /// <summary>
        /// The value multiplier
        /// </summary>
        public float ValueMultiplier = 1f;
        /// <summary>
        /// The alignment ok
        /// </summary>
        public bool AlignmentOk = true;
        /// <summary>
        /// The vehicle component
        /// </summary>
        public List<VehicleComponent> Components = new List<VehicleComponent>();
        /// <summary>
        /// The fluid state
        /// </summary>
        public Dictionary<FluidKind, FluidState> Fluids = new Dictionary<FluidKind, FluidState>();
        /// <summary>
        /// The tire state
        /// </summary>
        public List<TireState> Tires = new List<TireState>();
        /// <summary>
        /// The fault instance
        /// </summary>
        public List<FaultInstance> Faults = new List<FaultInstance>();
        /// <summary>
        /// The list
        /// </summary>
        public List<string> InstalledMods = new List<string>();

        /// <summary>
        /// Finds the component using the specified template id
        /// </summary>
        /// <param name="templateId">The template id</param>
        /// <returns>The vehicle component</returns>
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

        /// <summary>
        /// Finds the component by instance id using the specified instance id
        /// </summary>
        /// <param name="instanceId">The instance id</param>
        /// <returns>The vehicle component</returns>
        public VehicleComponent FindComponentByInstanceId(string instanceId)
        {
            for (int i = 0; i < Components.Count; i++)
            {
                if (string.Equals(Components[i].Id, instanceId, StringComparison.OrdinalIgnoreCase)) return Components[i];
            }
            return null;
        }

        /// <summary>
        /// Overalls the condition
        /// </summary>
        /// <returns>The float</returns>
        public float OverallCondition()
        {
            if (Components.Count == 0) return 0f;
            float total = 0f;
            for (int i = 0; i < Components.Count; i++) total += Components[i].OverallCondition;
            return total / Components.Count;
        }

        /// <summary>
        /// Alls the faults resolved
        /// </summary>
        /// <returns>The bool</returns>
        public bool AllFaultsResolved()
        {
            for (int i = 0; i < Faults.Count; i++)
            {
                if (!Faults[i].Resolved) return false;
            }
            return true;
        }

        /// <summary>
        /// Alls the components assembled
        /// </summary>
        /// <returns>The bool</returns>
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

    /// <summary>
    /// The test track state class
    /// </summary>
    public sealed class TestTrackState
    {
        /// <summary>
        /// The active
        /// </summary>
        public bool Active;
        /// <summary>
        /// The empty
        /// </summary>
        public string VehicleId = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string OrderId = string.Empty;
        /// <summary>
        /// The 
        /// </summary>
        public float X = 640f;
        /// <summary>
        /// The 
        /// </summary>
        public float Y = 360f;
        /// <summary>
        /// The heading
        /// </summary>
        public float Heading;
        /// <summary>
        /// The speed
        /// </summary>
        public float Speed;
        /// <summary>
        /// The engine temp
        /// </summary>
        public float EngineTemp = 24f;
        /// <summary>
        /// The rpm
        /// </summary>
        public float Rpm = 850f;
        /// <summary>
        /// The throttle
        /// </summary>
        public float Throttle;
        /// <summary>
        /// The brake
        /// </summary>
        public float Brake;
        /// <summary>
        /// The steer
        /// </summary>
        public float Steer;
        /// <summary>
        /// The distance
        /// </summary>
        public float Distance;
        /// <summary>
        /// The peak speed
        /// </summary>
        public float PeakSpeed;
        /// <summary>
        /// The acceleration time
        /// </summary>
        public float AccelerationTime = -1f;
        /// <summary>
        /// The braking distance
        /// </summary>
        public float BrakingDistance;
        /// <summary>
        /// The test time
        /// </summary>
        public float TestTime;
        /// <summary>
        /// The brake test armed
        /// </summary>
        public bool BrakeTestArmed;
        /// <summary>
        /// The brake start speed
        /// </summary>
        public float BrakeStartSpeed;
        /// <summary>
        /// The stability
        /// </summary>
        public float Stability;
        /// <summary>
        /// The empty
        /// </summary>
        public string ResultMessage = string.Empty;
        /// <summary>
        /// The test passed
        /// </summary>
        public bool TestPassed;
    }
}
