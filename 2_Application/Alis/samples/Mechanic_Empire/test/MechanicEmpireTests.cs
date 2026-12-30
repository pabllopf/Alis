// --------------------------------------------------------------------------
//  File:MechanicEmpireTests.cs
//  Alis: MECHANIC EMPIRE - simulation, mechanics, diagnostics, business and save tests
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Alis.Sample.MechanicEmpire.Tests
{
    /// <summary>
    /// The mechanic empire tests class
    /// </summary>
    public sealed class MechanicEmpireTests
    {
        /// <summary>
        /// Runs the until idle using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="maxFrames">The max frames</param>
        private static void RunUntilIdle(MechanicGame game, int maxFrames = 400)
        {
            int frames = 0;
            while (game.ActiveInteraction != null && frames++ < maxFrames)
            {
                game.Update(0.05f);
            }
            Assert.Null(game.ActiveInteraction);
        }

        /// <summary>
        /// Executes the action using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="component">The component</param>
        /// <param name="action">The action</param>
        /// <param name="toolId">The tool id</param>
        /// <returns>The result</returns>
        private static ServiceResult ExecuteAction(MechanicGame game, VehicleRecord vehicle, VehicleComponent component, string action, string toolId)
        {
            ServiceResult result = DisassemblySystem.StartAction(game, vehicle.Id, component.TemplateId, action, toolId);
            Assert.True(result.Success, result.Message);
            RunUntilIdle(game);
            return result;
        }

        /// <summary>
        /// Executes the next using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="component">The component</param>
        private static void ExecuteNext(MechanicGame game, VehicleRecord vehicle, VehicleComponent component)
        {
            List<string> next = DisassemblySystem.NextActions(game, vehicle, component);
            Assert.NotEmpty(next);
            string action = next[0];
            string tool = DisassemblySystem.DefaultToolFor(vehicle, component, action);
            ExecuteAction(game, vehicle, component, action, tool);
        }

        /// <summary>
        /// Completes the repair using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="templateId">The template id</param>
        /// <param name="repairId">The repair id</param>
        /// <param name="toolId">The tool id</param>
        private static void CompleteRepair(MechanicGame game, string vehicleId, string templateId, string repairId, string toolId)
        {
            ServiceResult result = DisassemblySystem.StartRepair(game, vehicleId, templateId, repairId, toolId);
            Assert.True(result.Success, result.Message);
            RunUntilIdle(game);
        }

        /// <summary>
        /// Freshes the game
        /// </summary>
        /// <returns>The game</returns>
        private static MechanicGame FreshGame()
        {
            MechanicGame game = new MechanicGame();
            game.NewGame();
            return game;
        }

        /// <summary>
        /// Tests that full prototype flow should diagnose repair test deliver and pay
        /// </summary>
        [Fact]
        public void FullPrototypeFlow_ShouldDiagnoseRepairTestDeliverAndPay()
        {
            MechanicGame game = FreshGame();
            WorkOrder order = game.FindOrder("ord-1");
            VehicleRecord vehicle = game.FindVehicle("veh-1");
            Assert.NotNull(order);
            Assert.NotNull(vehicle);
            Assert.Equal(WorkOrderState.Pending, order.State);

            Assert.False(game.SendQuote(order.Id).Success);
            Assert.True(game.AcceptOrder(order.Id).Success);
            Assert.Equal(WorkOrderState.Inspection, order.State);

            DiagnosticSystem.InspectVehicle(game, vehicle.Id);
            Assert.DoesNotContain(vehicle.Faults, f => f.Discovered);

            Assert.True(DiagnosticSystem.RunTool(game, vehicle.Id, DiagnosticTool.BatteryTester).Success);
            Assert.Contains(vehicle.Faults, f => f.Kind == FaultKind.DeadBattery && f.Discovered);
            Assert.True(DiagnosticSystem.RunTool(game, vehicle.Id, DiagnosticTool.Multimeter).Success);
            Assert.Contains(vehicle.Faults, f => f.Kind == FaultKind.AlternatorFault && f.Discovered);
            Assert.True(DiagnosticSystem.RunTool(game, vehicle.Id, DiagnosticTool.ObdScanner).Success);
            Assert.Contains(vehicle.Faults, f => f.Kind == FaultKind.CloggedFilter && f.Discovered);
            Assert.Equal(WorkOrderState.Diagnosis, order.State);

            FaultInstance firstFault = vehicle.Faults.First(f => !f.Resolved && f.Discovered);
            Assert.True(DiagnosticSystem.ConfirmFault(game, vehicle.Id, firstFault.Id).Success);
            Assert.True(firstFault.Confirmed);

            ServiceResult quote = game.SendQuote(order.Id);
            Assert.True(quote.Success, quote.Message);
            Assert.True(order.QuoteSent && order.QuoteApproved);
            Assert.True(order.QuoteAmount > 0);
            Assert.Equal(WorkOrderState.InProgress, order.State);

            Assert.True(DisassemblySystem.InstallPartFromWarehouse(game, vehicle.Id, "battery").Success);
            VehicleComponent battery = vehicle.FindComponent("battery");
            Assert.False(battery.Connected);
            Assert.Equal(0, game.WarehouseQuantity("battery"));
            ExecuteNext(game, vehicle, battery);
            ExecuteNext(game, vehicle, battery);
            ExecuteNext(game, vehicle, battery);
            Assert.Equal("disconnect_negative", DisassemblySystem.NextActions(game, vehicle, battery)[0]);
            Assert.True(battery.Installed && battery.Connected && !battery.FastenersRemoved);

            VehicleComponent hood = vehicle.FindComponent("hood");
            ExecuteNext(game, vehicle, hood);
            ExecuteNext(game, vehicle, hood);
            ExecuteAction(game, vehicle, hood, "extract", "ratchet");
            Assert.False(hood.Installed);
            Assert.Equal(2, game.WarehouseQuantity("air_filter"));
            Assert.True(DisassemblySystem.InstallPartFromWarehouse(game, vehicle.Id, "air_filter").Success);
            Assert.Equal(1, game.WarehouseQuantity("air_filter"));
            VehicleComponent airFilter = vehicle.FindComponent("air_filter");
            ExecuteNext(game, vehicle, airFilter);
            ExecuteNext(game, vehicle, airFilter);
            Assert.True(airFilter.Installed && airFilter.Connected && !airFilter.FastenersRemoved);

            while (DisassemblySystem.NextActions(game, vehicle, hood)[0] != "connect")
            {
                ExecuteNext(game, vehicle, hood);
            }
            ExecuteNext(game, vehicle, hood);
            Assert.True(hood.Installed && hood.Connected && !hood.FastenersRemoved);

            CompleteRepair(game, vehicle.Id, "alternator", "repair_component", "ratchet");
            game.RefreshVehicleFaults(vehicle);
            Assert.True(vehicle.AllFaultsResolved());
            Assert.True(vehicle.FindComponent("air_filter").Condition >= 99f);
            Assert.True(vehicle.FindComponent("air_filter").Dirt < 5f);
            Assert.True(vehicle.AllComponentsAssembled());

            Assert.True(TestTrackSystem.BeginTest(game, order.Id).Success);
            Assert.Equal(WorkOrderState.Testing, order.State);
            Assert.True(game.Track.Active);
            for (int i = 0; i < 150; i++)
            {
                TestTrackSystem.UpdateTrack(game, 1f / 60f, 1f, 0f, 0f, false);
                game.Update(1f / 60f);
            }
            Assert.True(game.Track.Distance > 30f);
            Assert.True(game.Track.PeakSpeed > 25f);
            ServiceResult testResult = TestTrackSystem.CompleteTest(game);
            Assert.True(testResult.Success, testResult.Message);
            Assert.Equal(WorkOrderState.Completed, order.State);

            int cashBefore = game.Cash;
            ServiceResult delivery = game.DeliverOrder(order.Id);
            Assert.True(delivery.Success, delivery.Message);
            Assert.Equal(WorkOrderState.Delivered, order.State);
            Assert.True(order.Paid && order.InvoiceIssued);
            Assert.True(game.Cash > cashBefore);
            Assert.True(game.ReputationXp > 0);
            Assert.True(vehicle.AllFaultsResolved());
        }

        /// <summary>
        /// Tests that vehicle catalog should provide twelve models across eight categories
        /// </summary>
        [Fact]
        public void VehicleCatalog_ShouldProvideTwelveModelsAcrossEightCategories()
        {
            Assert.Equal(12, VehicleDatabase.All.Count);
            Assert.Equal(8, VehicleDatabase.All.Select(m => m.Category).Distinct().Count());
            foreach (VehicleCategory category in Enum.GetValues(typeof(VehicleCategory)))
            {
                Assert.Contains(VehicleDatabase.All, m => m.Category == category);
            }
            MechanicGame game = FreshGame();
            foreach (VehicleModelDefinition model in VehicleDatabase.All)
            {
                VehicleRecord vehicle = VehicleDatabase.CreateVehicle("test-" + model.Id, model.Id, 13);
                Assert.NotEmpty(vehicle.Components);
                Assert.Equal(6, vehicle.Fluids.Count);
                Assert.Equal(4, vehicle.Tires.Count);
                Assert.True(vehicle.OverallCondition() > 20f);
                Assert.True(DisassemblySystem.CanInstallTemplate(vehicle, "battery"));
            }
            Assert.True(ComponentDatabase.All.Count >= 60);
            Assert.True(ToolDatabase.All.Count >= 20);
            Assert.True(BusinessDatabase.AllUpgrades.Count >= 10);
            Assert.True(BusinessDatabase.AllMods.Count >= 12);
            Assert.Equal(3, BusinessDatabase.AllSuppliers.Count);
            Assert.Contains(ComponentDatabase.All.Values, t => !t.Repairable);
            Assert.Contains(ComponentDatabase.All.Values, t => t.Prerequisites.Count > 0);
            Assert.Contains(ComponentDatabase.All.Values, t => t.NeedsLift);
        }

        /// <summary>
        /// Tests that battery disassembly should enforce terminal order and reassemble properly
        /// </summary>
        [Fact]
        public void BatteryDisassembly_ShouldEnforceTerminalOrderAndReassembleProperly()
        {
            MechanicGame game = FreshGame();
            VehicleRecord vehicle = game.ActiveVehicle;
            VehicleComponent battery = vehicle.FindComponent("battery");
            Assert.Equal("disconnect_negative", DisassemblySystem.NextActions(game, vehicle, battery)[0]);
            ServiceResult blocked = DisassemblySystem.StartAction(game, vehicle.Id, "battery", "extract", "ratchet");
            Assert.False(blocked.Success);

            ExecuteAction(game, vehicle, battery, "disconnect_negative", "wrench_set");
            Assert.True(battery.NegativeDisconnected);
            Assert.False(battery.Connected);
            Assert.Equal("disconnect_positive", DisassemblySystem.NextActions(game, vehicle, battery)[0]);
            ExecuteAction(game, vehicle, battery, "disconnect_positive", "wrench_set");
            Assert.True(battery.PositiveDisconnected);
            Assert.Equal("remove_fasteners", DisassemblySystem.NextActions(game, vehicle, battery)[0]);
            ExecuteAction(game, vehicle, battery, "remove_fasteners", "ratchet");
            Assert.True(battery.FastenersRemoved);
            Assert.Equal("extract", DisassemblySystem.NextActions(game, vehicle, battery)[0]);
            ExecuteAction(game, vehicle, battery, "extract", "ratchet");
            Assert.False(battery.Installed);
            Assert.Equal("install", DisassemblySystem.NextActions(game, vehicle, battery)[0]);

            ExecuteAction(game, vehicle, battery, "install", "ratchet");
            Assert.True(battery.Installed);
            Assert.False(battery.Connected);
            ExecuteNext(game, vehicle, battery);
            Assert.False(battery.FastenersRemoved);
            ExecuteNext(game, vehicle, battery);
            Assert.False(battery.PositiveDisconnected);
            ExecuteNext(game, vehicle, battery);
            Assert.False(battery.NegativeDisconnected);
            Assert.True(battery.Connected);
            Assert.Equal("disconnect_negative", DisassemblySystem.NextActions(game, vehicle, battery)[0]);
            Assert.True(TestTrackSystem.CanStartEngine(vehicle, out _));
        }

        /// <summary>
        /// Tests that disassembly dependencies should block until prerequisites are removed
        /// </summary>
        [Fact]
        public void DisassemblyDependencies_ShouldBlockUntilPrerequisitesAreRemoved()
        {
            MechanicGame game = FreshGame();
            VehicleRecord vehicle = game.ActiveVehicle;
            VehicleComponent hood = vehicle.FindComponent("hood");
            VehicleComponent airFilter = vehicle.FindComponent("air_filter");
            VehicleComponent timingBelt = vehicle.FindComponent("timing_belt");

            ServiceResult earlyExtract = DisassemblySystem.StartAction(game, vehicle.Id, "timing_belt", "extract", "ratchet");
            Assert.False(earlyExtract.Success);
            ExecuteNext(game, vehicle, timingBelt);
            ExecuteNext(game, vehicle, timingBelt);
            Assert.Equal("extract", DisassemblySystem.NextActions(game, vehicle, timingBelt)[0]);
            string hoodBlock = DisassemblySystem.FirstBlockingPrerequisite(game, vehicle, timingBelt);
            Assert.Contains("Hood", hoodBlock);
            Assert.False(DisassemblySystem.StartAction(game, vehicle.Id, "timing_belt", "extract", "ratchet").Success);

            ExecuteNext(game, vehicle, hood);
            ExecuteNext(game, vehicle, hood);
            ExecuteAction(game, vehicle, hood, "extract", "ratchet");
            Assert.False(hood.Installed);
            string filterBlock = DisassemblySystem.FirstBlockingPrerequisite(game, vehicle, timingBelt);
            Assert.Contains("Air Filter", filterBlock);

            while (DisassemblySystem.NextActions(game, vehicle, airFilter)[0] != "extract")
            {
                ExecuteNext(game, vehicle, airFilter);
            }
            ExecuteAction(game, vehicle, airFilter, "extract", "ratchet");
            Assert.False(airFilter.Installed);

            Assert.Equal(string.Empty, DisassemblySystem.FirstBlockingPrerequisite(game, vehicle, timingBelt));
            ExecuteAction(game, vehicle, timingBelt, "extract", "ratchet");
            Assert.False(timingBelt.Installed);
        }

        /// <summary>
        /// Tests that repairs and tools should respect repairability ownership and misinstallation
        /// </summary>
        [Fact]
        public void RepairsAndTools_ShouldRespectRepairabilityOwnershipAndMisinstallation()
        {
            MechanicGame game = FreshGame();
            VehicleRecord vehicle = game.ActiveVehicle;
            VehicleComponent battery = vehicle.FindComponent("battery");
            ServiceResult repairBattery = DisassemblySystem.StartRepair(game, vehicle.Id, "battery", "repair_component", "ratchet");
            Assert.False(repairBattery.Success);
            Assert.Contains("cannot be repaired", repairBattery.Message, StringComparison.OrdinalIgnoreCase);

            VehicleComponent alternator = vehicle.FindComponent("alternator");
            float corrosionBefore = alternator.Corrosion;
            alternator.Corrosion = 40f;
            ServiceResult missingTool = DisassemblySystem.StartRepair(game, vehicle.Id, "alternator", "derust", "grinder");
            Assert.False(missingTool.Success);
            Assert.Contains("not owned", missingTool.Message, StringComparison.OrdinalIgnoreCase);
            int cashBefore = game.Cash;
            Assert.True(game.BuyTool("grinder").Success);
            Assert.Equal(cashBefore - 190, game.Cash);
            Assert.True(DisassemblySystem.StartRepair(game, vehicle.Id, "alternator", "derust", "grinder").Success);
            RunUntilIdle(game);
            Assert.True(alternator.Corrosion < 10f);

            int cashAfterTool = game.Cash;
            Assert.True(game.BuyTool("impact_gun").Success);
            Assert.True(game.HasTool("impact_gun"));
            Assert.Equal("disconnect", DisassemblySystem.NextActions(game, vehicle, alternator)[0]);
            ExecuteAction(game, vehicle, alternator, "disconnect", "impact_gun");
            Assert.False(alternator.Connected);
            Assert.True(game.Cash <= cashAfterTool - 360);

            ServiceResult repairService = game.RepairWorkshopTools();
            Assert.True(repairService.Success);
        }

        /// <summary>
        /// Tests that diagnostics should only reveal matching hidden faults and reject low budget quotes
        /// </summary>
        [Fact]
        public void Diagnostics_ShouldOnlyRevealMatchingHiddenFaultsAndRejectLowBudgetQuotes()
        {
            MechanicGame game = FreshGame();
            WorkOrder order = game.FindOrder("ord-1");
            VehicleRecord vehicle = game.FindVehicle("veh-1");
            Customer customer = game.FindCustomer(order.CustomerId);
            game.AcceptOrder(order.Id);
            DiagnosticSystem.InspectVehicle(game, vehicle.Id);

            DiagnosticSystem.RunTool(game, vehicle.Id, DiagnosticTool.BatteryTester);
            Assert.Contains(vehicle.Faults, f => f.Kind == FaultKind.DeadBattery && f.Discovered);
            Assert.DoesNotContain(vehicle.Faults, f => f.Kind == FaultKind.AlternatorFault && f.Discovered);
            DiagnosisRecord last = game.DiagnosisLog[game.DiagnosisLog.Count - 1];
            Assert.Equal(DiagnosticTool.BatteryTester, last.Tool);
            Assert.True(last.Findings >= 1);

            customer.Budget = 50;
            order.State = WorkOrderState.Diagnosis;
            ServiceResult quote = game.SendQuote(order.Id);
            Assert.False(quote.Success);
            Assert.True(order.QuoteSent);
            Assert.False(order.QuoteApproved);

            Assert.False(DiagnosticSystem.ConfirmFault(game, vehicle.Id, "missing").Success);
        }

        /// <summary>
        /// Tests that warehouse suppliers and orders should track stock and waiting for parts
        /// </summary>
        [Fact]
        public void WarehouseSuppliersAndOrders_ShouldTrackStockAndWaitingForParts()
        {
            MechanicGame game = FreshGame();
            WorkOrder order = game.FindOrder("ord-1");
            VehicleRecord vehicle = game.FindVehicle("veh-1");
            foreach (WarehouseItem item in game.Warehouse) if (item.TemplateId == "battery") item.Quantity = 0;
            game.AcceptOrder(order.Id);
            DiagnosticSystem.InspectVehicle(game, vehicle.Id);
            DiagnosticSystem.RunTool(game, vehicle.Id, DiagnosticTool.BatteryTester);
            Assert.False(game.PartsAvailableForOrder(vehicle));
            ServiceResult quote = game.SendQuote(order.Id);
            Assert.True(quote.Success, quote.Message);
            Assert.Equal(WorkOrderState.WaitingParts, order.State);

            int cashBefore = game.Cash;
            ServiceResult purchase = game.BuyPart("battery", 1, "pacific_parts");
            Assert.True(purchase.Success, purchase.Message);
            Assert.True(game.Cash < cashBefore);
            Assert.Equal(1, game.WarehouseQuantity("battery"));
            Assert.Equal(WorkOrderState.InProgress, order.State);
            Assert.False(game.BuyPart("does_not_exist", 1, "pacific_parts").Success);
            Assert.False(game.BuyPart("battery", 1, "missing_supplier").Success);

            int beforeBudget = game.Cash;
            ServiceResult budget = game.BuyPart("oil_filter", 2, "budget_barn");
            Assert.True(budget.Success, budget.Message);
            int budgetSpent = beforeBudget - game.Cash;
            int afterBudget = game.Cash;
            ServiceResult pacific = game.BuyPart("oil_filter", 2, "pacific_parts");
            Assert.True(pacific.Success, pacific.Message);
            int pacificSpent = afterBudget - game.Cash;
            Assert.True(budgetSpent < pacificSpent);
        }

        /// <summary>
        /// Tests that fluids tires and driving physics should respond to condition and setup
        /// </summary>
        [Fact]
        public void FluidsTiresAndDrivingPhysics_ShouldRespondToConditionAndSetup()
        {
            MechanicGame game = FreshGame();
            VehicleRecord vehicle = game.ActiveVehicle;
            Assert.True(FluidSystem.DrainFluid(game, vehicle.Id, FluidKind.EngineOil).Success);
            Assert.Equal(0f, vehicle.Fluids[FluidKind.EngineOil].Level);
            int cashBefore = game.Cash;
            Assert.True(FluidSystem.RefillFluid(game, vehicle.Id, FluidKind.EngineOil, true).Success);
            Assert.Equal(100f, vehicle.Fluids[FluidKind.EngineOil].Level);
            Assert.True(game.Cash < cashBefore);

            VehicleRecord coolantCar = VehicleDatabase.CreateVehicle("cool-1", "alder_touring", 77);
            foreach (string id in new[] { "radiator", "expansion_tank", "water_pump", "thermostat" })
            {
                VehicleComponent c = coolantCar.FindComponent(id);
                c.Condition = 90f; c.Damage = 0f;
            }
            VehicleComponent hoses = coolantCar.FindComponent("coolant_hoses");
            hoses.Condition = 34f; hoses.Damage = 18f;
            coolantCar.Fluids[FluidKind.Coolant].Leaking = true;
            game.Vehicles.Add(coolantCar);
            Assert.True(FluidSystem.IsLeakSourcePresent(coolantCar, FluidKind.Coolant));
            FluidSystem.DrainFluid(game, coolantCar.Id, FluidKind.Coolant);
            ServiceResult refillBlocked = FluidSystem.RefillFluid(game, coolantCar.Id, FluidKind.Coolant, true);
            Assert.False(refillBlocked.Success);
            CompleteRepair(game, coolantCar.Id, "coolant_hoses", "repair_component", "ratchet");
            Assert.False(FluidSystem.IsLeakSourcePresent(coolantCar, FluidKind.Coolant));
            Assert.True(FluidSystem.RefillFluid(game, coolantCar.Id, FluidKind.Coolant, true).Success);
            Assert.False(coolantCar.Fluids[FluidKind.Coolant].Leaking);

            TireState tire = vehicle.Tires[0];
            tire.PressurePsi = 32f;
            float gripNormal = TireSystem.GripMultiplier(vehicle);
            tire.PressurePsi = 18f;
            float gripLow = TireSystem.GripMultiplier(vehicle);
            Assert.True(gripNormal > gripLow);
            Assert.False(TireSystem.SetPressure(game, vehicle.Id, 0, 34f, true).Success);
            Assert.True(game.BuyTool("compressor").Success);
            Assert.True(TireSystem.SetPressure(game, vehicle.Id, 0, 34f, true).Success);
            Assert.Equal(34f, tire.PressurePsi);

            Assert.True(TireSystem.RemoveWheel(game, vehicle.Id, 0).Success);
            Assert.False(tire.Mounted);
            Assert.True(TireSystem.MountWheel(game, vehicle.Id, 0).Success);
            Assert.True(tire.Mounted);
            Assert.False(TireSystem.ReplaceTire(game, vehicle.Id, 0, TireType.Sport).Success);
            game.AddReputation(150);
            Assert.True(game.BuyUpgrade("tire_bay").Success);
            Assert.True(TireSystem.ReplaceTire(game, vehicle.Id, 0, TireType.Sport).Success);
            Assert.False(tire.Balanced);
            Assert.True(TireSystem.BalanceWheel(game, vehicle.Id, 0).Success);
            Assert.True(tire.Balanced);
            vehicle.AlignmentOk = false;
            float gripMisaligned = TireSystem.GripMultiplier(vehicle);
            Assert.True(TireSystem.AlignVehicle(game, vehicle.Id).Success);
            Assert.True(TireSystem.GripMultiplier(vehicle) > gripMisaligned);

            float cleanPower = TestTrackSystem.EffectivePower(vehicle);
            vehicle.FindComponent("cylinder_head").Condition = 12f;
            float damagedPower = TestTrackSystem.EffectivePower(vehicle);
            Assert.True(cleanPower > damagedPower);
            vehicle.FindComponent("cylinder_head").Condition = 95f;
            vehicle.FindComponent("battery").Condition = 100f;
            vehicle.FindComponent("battery").Connected = false;
            Assert.False(TestTrackSystem.CanStartEngine(vehicle, out string reason));
            Assert.Contains("terminal", reason, StringComparison.OrdinalIgnoreCase);
            Assert.True(TestTrackSystem.EffectivePower(vehicle) < cleanPower);

            MechanicGame driveGame = FreshGame();
            WorkOrder driveOrder = driveGame.FindOrder("ord-1");
            VehicleRecord driveVehicle = driveGame.FindVehicle("veh-1");
            driveOrder.State = WorkOrderState.InProgress;
            foreach (FaultInstance fault in driveVehicle.Faults) fault.Resolved = true;
            Assert.True(TestTrackSystem.BeginTest(driveGame, driveOrder.Id).Success);
            float startX = driveGame.Track.X;
            for (int i = 0; i < 60; i++) TestTrackSystem.UpdateTrack(driveGame, 1f / 60f, 1f, 0f, 0f, false);
            Assert.True(driveGame.Track.Speed > 1f);
            Assert.True(driveGame.Track.X != startX || driveGame.Track.Distance > 0f);
            float speedBeforeBrake = driveGame.Track.Speed;
            driveGame.Track.BrakeTestArmed = true;
            for (int i = 0; i < 15; i++) TestTrackSystem.UpdateTrack(driveGame, 1f / 60f, 0f, 1f, 0f, false);
            Assert.True(driveGame.Track.Speed <= speedBeforeBrake);
            Assert.True(driveGame.Track.BrakingDistance > 0f);
        }

        /// <summary>
        /// Tests that employees upgrades mods restoration and events should work end to end
        /// </summary>
        [Fact]
        public void EmployeesUpgradesModsRestorationAndEvents_ShouldWorkEndToEnd()
        {
            MechanicGame game = FreshGame();
            WorkOrder order = game.FindOrder("ord-1");
            VehicleRecord vehicle = game.FindVehicle("veh-1");
            game.AcceptOrder(order.Id);
            DiagnosticSystem.InspectVehicle(game, vehicle.Id);
            DiagnosticSystem.RunTool(game, vehicle.Id, DiagnosticTool.BatteryTester);
            Assert.True(game.SendQuote(order.Id).Success);
            Assert.Equal(WorkOrderState.InProgress, order.State);

            int cashBeforeHire = game.Cash;
            Assert.True(game.HireEmployee("emp-1").Success);
            Assert.True(game.Cash < cashBeforeHire);
            Assert.True(game.AssignEmployee(order.Id, "emp-1").Success);
            Employee mechanic = game.Employees.First(e => e.Id == "emp-1");
            Assert.Equal(order.Id, mechanic.AssignedOrderId);
            for (int i = 0; i < 120; i++) game.Update(0.25f);
            VehicleComponent battery = vehicle.FindComponent("battery");
            Assert.True(battery.Condition >= 99f);
            Assert.True(mechanic.Fatigue > 0f);
            Assert.True(game.Cash >= 0);

            game.AddReputation(400);
            Assert.True(game.ReputationTier >= 2);
            Assert.True(game.BuyUpgrade("pro_tools").Success);
            Assert.True(game.HasTool("impact_gun"));
            Assert.True(game.HasTool("grinder"));
            Assert.False(game.BuyUpgrade("pro_tools").Success);
            Assert.False(game.BuyUpgrade("showroom").Success);
            Assert.True(game.BuyUpgrade("lighting").Success);
            Assert.True(game.WorkshopPrecisionMultiplier() > 1f);

            game.AddLedger("Test capital", 100000);
            Assert.True(game.BuyUpgrade("paint_booth").Success);
            int valueBefore = game.CalculateVehicleValue(vehicle.Id);
            Assert.True(game.ApplyPaint(vehicle.Id, "#d33e32", PaintFinish.Pearl).Success);
            Assert.True(game.ApplyVinyl(vehicle.Id, "Race Stripe").Success);
            Assert.True(game.ApplyRims(vehicle.Id, "Alloy Sport").Success);
            Assert.True(game.InstallMod(vehicle.Id, "turbo_kit").Success);
            Assert.False(game.InstallMod(vehicle.Id, "turbo_kit").Success);
            Assert.True(game.CalculateVehicleValue(vehicle.Id) > valueBefore);
            Assert.True(TestTrackSystem.EffectivePower(vehicle) > 0f);

            ServiceResult project = game.BuyRestorationProject("regent_54");
            Assert.True(project.Success, project.Message);
            VehicleRecord classic = game.FindVehicle(project.Message);
            Assert.NotNull(classic);
            Assert.True(classic.OwnedByPlayer && classic.IsRestorationProject);
            foreach (VehicleComponent c in classic.Components)
            {
                c.Condition = 100f; c.Wear = 0f; c.Damage = 0f; c.Installed = true; c.Connected = true;
            }
            Assert.True(game.CompleteRestoration(classic.Id).Success);
            Assert.True(classic.Restored);
            int cashBeforeSale = game.Cash;
            Assert.True(game.SellRestoredVehicle(classic.Id).Success);
            Assert.True(classic.Sold);
            Assert.True(game.Cash > cashBeforeSale);

            int ordersBefore = game.Orders.Count;
            game.TriggerEvent(MechanicEventKind.UrgentOrder);
            Assert.Equal(ordersBefore + 1, game.Orders.Count);
            Assert.Contains(game.Orders, o => o.Urgent);
            game.TriggerEvent(MechanicEventKind.SupplierDelay);
            Assert.True(game.HasActiveEvent(MechanicEventKind.SupplierDelay));
            game.TriggerEvent(MechanicEventKind.ToolBreakdown);
            Assert.Contains(game.Tools.Values, t => t.Owned && t.Condition <= 0f);
            Assert.True(game.RepairWorkshopTools().Success);
            game.TriggerEvent(MechanicEventKind.VipClient);
            Assert.Contains(game.Orders, o => o.Id.StartsWith("ord-") && o.ReportedProblem.Contains("Luxury"));
            int cashBeforeBonus = game.Cash;
            game.TriggerEvent(MechanicEventKind.BonusJob);
            Assert.Equal(cashBeforeBonus + 520, game.Cash);
            game.TriggerEvent(MechanicEventKind.Inspection);

            MechanicGame classicGame = FreshGame();
            int cash = classicGame.Cash;
            classicGame.TriggerEvent(MechanicEventKind.ClassicOffer);
            MechanicEventInstance offer = classicGame.Events.First(e => e.Kind == MechanicEventKind.ClassicOffer);
            Assert.True(classicGame.BuyClassicOffer(offer.Id).Success);
            Assert.True(classicGame.Cash < cash);
            Assert.Contains(classicGame.Vehicles, v => v.OwnedByPlayer && v.ModelId == "regent_54");
        }

        /// <summary>
        /// Tests that event timer should trigger events during update
        /// </summary>
        [Fact]
        public void EventTimer_ShouldTriggerEventsDuringUpdate()
        {
            MechanicGame game = FreshGame();
            Assert.Empty(game.Events);
            for (int i = 0; i < 700; i++) game.Update(0.25f);
            Assert.NotEmpty(game.Events);
            Assert.Contains(game.Events, e => !string.IsNullOrEmpty(e.Title));
        }

        /// <summary>
        /// Tests that save and load should round trip full state without duplicating seeded data
        /// </summary>
        [Fact]
        public void SaveAndLoad_ShouldRoundTripFullStateWithoutDuplicatingSeededData()
        {
            string dir = Path.Combine(Path.GetTempPath(), "MechanicEmpireTests", Guid.NewGuid().ToString("N"));
            MechanicGame game = FreshGame();
            game.SaveDirectory = dir;
            try
            {
                WorkOrder order = game.FindOrder("ord-1");
                VehicleRecord vehicle = game.FindVehicle("veh-1");
                game.AcceptOrder(order.Id);
                DiagnosticSystem.InspectVehicle(game, vehicle.Id);
                DiagnosticSystem.RunTool(game, vehicle.Id, DiagnosticTool.BatteryTester);
                Assert.True(game.SendQuote(order.Id).Success);
                CompleteRepair(game, vehicle.Id, "alternator", "repair_component", "ratchet");
                game.AddReputation(400);
                Assert.True(game.BuyUpgrade("lighting").Success);
                Assert.True(game.BuyTool("compressor").Success);
                Assert.True(game.SaveToSlot(2, out string message));
                Assert.True(game.HasSave(2));

                int vehicles = game.Vehicles.Count;
                int orders = game.Orders.Count;
                int employees = game.Employees.Count;
                int stock = game.WarehouseQuantity("battery");
                int cash = game.Cash;
                int day = game.Day;
                float alternatorCondition = vehicle.FindComponent("alternator").Condition;

                game.NewGame();
                Assert.Equal(WorkOrderState.Pending, game.FindOrder("ord-1").State);
                Assert.False(game.HasUpgrade("lighting"));

                Assert.True(game.LoadSlot(2, out string loadMessage), loadMessage);
                Assert.Equal(vehicles, game.Vehicles.Count);
                Assert.Equal(orders, game.Orders.Count);
                Assert.Equal(employees, game.Employees.Count);
                Assert.Equal(stock, game.WarehouseQuantity("battery"));
                Assert.Equal(cash, game.Cash);
                Assert.Equal(day, game.Day);
                Assert.True(game.HasUpgrade("lighting"));
                Assert.True(game.HasTool("compressor"));
                WorkOrder loadedOrder = game.FindOrder("ord-1");
                Assert.Equal(WorkOrderState.InProgress, loadedOrder.State);
                Assert.True(loadedOrder.QuoteApproved);
                VehicleRecord loadedVehicle = game.FindVehicle("veh-1");
                Assert.True(loadedVehicle.Faults.Any(f => f.Kind == FaultKind.DeadBattery && f.Discovered));
                Assert.Equal(alternatorCondition, loadedVehicle.FindComponent("alternator").Condition, 2);

                string path = game.SavePath(3);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, "BROKEN|SAVE");
                Assert.False(game.LoadSlot(3, out _));
                Assert.True(game.SaveToFile(Path.Combine(dir, "ok.sav"), out _));
                Assert.False(game.LoadFromFile(Path.Combine(dir, "missing.sav"), out _));
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }
    }
}
