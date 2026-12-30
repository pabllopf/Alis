// --------------------------------------------------------------------------
//  File:MechanicGame.Business.cs
//  Alis: MECHANIC EMPIRE - customers, work orders, economy, warehouse, staff and events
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
        /// Creates the prototype order
        /// </summary>
        private void CreatePrototypeOrder()
        {
            VehicleModelDefinition model = VehicleDatabase.Get("vesper_c1");
            VehicleRecord vehicle = VehicleDatabase.CreateVehicle("veh-1", model.Id, 1001);
            vehicle.Plate = "LU-VC18";
            Vehicles.Add(vehicle);
            EnsureFaults(vehicle);
            Customer customer = new Customer
            {
                Id = "cus-1", Name = "Marta Ruiz", PortraitIndex = 0, Budget = 1400, Exigency = 3,
                PatienceHours = 14f, Preference = "Reliable daily driver", History = 0
            };
            Customers.Add(customer);
            WorkOrder order = new WorkOrder
            {
                Id = "ord-1", CustomerId = customer.Id, VehicleId = vehicle.Id,
                ReportedProblem = "Car struggles to start, battery warning flickers and acceleration feels weak.",
                State = WorkOrderState.Pending, DeadlineDay = 2, DeadlineHour = 18, Reward = 0, CreatedDay = 1
            };
            Orders.Add(order);
        }

        /// <summary>
        /// Creates the secondary order
        /// </summary>
        private void CreateSecondaryOrder()
        {
            VehicleModelDefinition model = VehicleDatabase.Get("alder_240");
            VehicleRecord vehicle = VehicleDatabase.CreateVehicle("veh-2", model.Id, 2002);
            vehicle.Plate = "NO-AD20";
            Vehicles.Add(vehicle);
            EnsureFaults(vehicle);
            Customer customer = new Customer
            {
                Id = "cus-2", Name = "Daniel Park", PortraitIndex = 1, Budget = 980, Exigency = 2,
                PatienceHours = 16f, Preference = "Quiet safe brakes", History = 1
            };
            Customers.Add(customer);
            Orders.Add(new WorkOrder
            {
                Id = "ord-2", CustomerId = customer.Id, VehicleId = vehicle.Id,
                ReportedProblem = "Brakes squeal and the car takes too long to stop.",
                State = WorkOrderState.Pending, DeadlineDay = 3, DeadlineHour = 17, CreatedDay = 1
            });
        }

        /// <summary>
        /// Seeds the employees
        /// </summary>
        private void SeedEmployees()
        {
            Employee[] candidates =
            {
                new Employee { Id = "emp-1", Name = "Elena Vargas", Role = EmployeeRole.GeneralMechanic, Skill = 62, Salary = 140, Speed = 1.0f, Precision = 0.78f, PortraitIndex = 2 },
                new Employee { Id = "emp-2", Name = "Marcus Cole", Role = EmployeeRole.EngineSpecialist, Skill = 74, Salary = 190, Speed = 0.92f, Precision = 0.86f, PortraitIndex = 3 },
                new Employee { Id = "emp-3", Name = "Sofia Reyes", Role = EmployeeRole.Electrician, Skill = 70, Salary = 175, Speed = 0.95f, Precision = 0.88f, PortraitIndex = 4 },
                new Employee { Id = "emp-4", Name = "Dario Moss", Role = EmployeeRole.Bodyworker, Skill = 66, Salary = 165, Speed = 0.9f, Precision = 0.82f, PortraitIndex = 5 },
                new Employee { Id = "emp-5", Name = "Nadia Frost", Role = EmployeeRole.Painter, Skill = 68, Salary = 160, Speed = 0.94f, Precision = 0.84f, PortraitIndex = 6 },
                new Employee { Id = "emp-6", Name = "Owen Park", Role = EmployeeRole.Diagnostician, Skill = 72, Salary = 180, Speed = 0.9f, Precision = 0.9f, PortraitIndex = 7 },
                new Employee { Id = "emp-7", Name = "Iris Bell", Role = EmployeeRole.Receptionist, Skill = 58, Salary = 120, Speed = 1.05f, Precision = 0.76f, PortraitIndex = 0 }
            };
            foreach (Employee e in candidates) Employees.Add(e);
        }

        /// <summary>
        /// Accepts the order using the specified order id
        /// </summary>
        /// <param name="orderId">The order id</param>
        /// <returns>The service result</returns>
        public ServiceResult AcceptOrder(string orderId)
        {
            WorkOrder order = FindOrder(orderId);
            if (order == null) return ServiceResult.Fail("Work order not found.");
            if (order.State != WorkOrderState.Pending) return ServiceResult.Fail("Order is already accepted.");
            order.State = WorkOrderState.Inspection;
            ActiveOrderId = order.Id;
            ActiveVehicleId = order.VehicleId;
            ActiveView = VehicleView.Exterior;
            ShowNotice("Vehicle received. Inspect it and use diagnostic tools to find hidden faults.");
            PlaySfx("sfx_confirm.wav");
            return ServiceResult.Ok(order.Id);
        }

        /// <summary>
        /// Sends the quote using the specified order id
        /// </summary>
        /// <param name="orderId">The order id</param>
        /// <returns>The service result</returns>
        public ServiceResult SendQuote(string orderId)
        {
            WorkOrder order = FindOrder(orderId);
            if (order == null) return ServiceResult.Fail("Work order not found.");
            if (order.State != WorkOrderState.Inspection && order.State != WorkOrderState.Diagnosis)
            {
                return ServiceResult.Fail("The order must be in inspection or diagnosis before quoting.");
            }
            VehicleRecord vehicle = FindVehicle(order.VehicleId);
            Customer customer = FindCustomer(order.CustomerId);
            if (vehicle == null || customer == null) return ServiceResult.Fail("Order data missing.");
            EnsureFaults(vehicle);
            int discovered = 0;
            foreach (FaultInstance fault in vehicle.Faults)
            {
                if (!fault.Resolved && fault.Discovered) discovered++;
            }
            if (discovered == 0) return ServiceResult.Fail("Discover at least one fault with inspection or diagnostics first.");
            int baseQuote = DiagnosticSystem.RequiredRepairQuote(this, vehicle);
            int quote = (int)Math.Ceiling(baseQuote * 1.25f / 10f) * 10;
            order.QuoteSent = true;
            order.QuoteAmount = quote;
            if (quote > customer.Budget)
            {
                order.QuoteApproved = false;
                customer.Exigency = Math.Min(5, customer.Exigency + 1);
                ShowNotice("Customer rejected the quote of $" + quote + " (budget $" + customer.Budget + ").");
                PlaySfx("sfx_error.wav");
                return ServiceResult.Fail("Customer rejected the quote.");
            }
            order.QuoteApproved = true;
            order.Reward = order.Urgent ? (int)Math.Round(quote * 1.18f) : quote;
            bool partsReady = PartsAvailableForOrder(vehicle);
            order.State = partsReady ? WorkOrderState.InProgress : WorkOrderState.WaitingParts;
            ShowNotice(partsReady
                ? "Quote of $" + quote + " approved. Start repairs in the engine bay."
                : "Quote approved, but parts are missing. Buy required parts in Inventory.");
            PlaySfx("sfx_confirm.wav");
            return ServiceResult.Ok(quote.ToString());
        }

        /// <summary>
        /// Partses the available for order using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <returns>The bool</returns>
        public bool PartsAvailableForOrder(VehicleRecord vehicle)
        {
            if (vehicle == null) return false;
            foreach (FaultInstance fault in vehicle.Faults)
            {
                if (fault.Resolved) continue;
                ComponentTemplate template = ComponentDatabase.Get(fault.TargetId);
                if (template == null) continue;
                VehicleComponent component = vehicle.FindComponent(fault.TargetId);
                if (component == null) continue;
                if (!template.Repairable || (component.Condition < 20f && !template.Repairable))
                {
                    if (WarehouseQuantity(template.Id) <= 0) return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Warehouses the quantity using the specified template id
        /// </summary>
        /// <param name="templateId">The template id</param>
        /// <returns>The total</returns>
        public int WarehouseQuantity(string templateId)
        {
            int total = 0;
            foreach (WarehouseItem item in Warehouse)
            {
                if (string.Equals(item.TemplateId, templateId, StringComparison.OrdinalIgnoreCase)) total += item.Quantity;
            }
            return total;
        }

        /// <summary>
        /// Delivers the order using the specified order id
        /// </summary>
        /// <param name="orderId">The order id</param>
        /// <returns>The service result</returns>
        public ServiceResult DeliverOrder(string orderId)
        {
            WorkOrder order = FindOrder(orderId);
            if (order == null) return ServiceResult.Fail("Work order not found.");
            if (order.State != WorkOrderState.Completed) return ServiceResult.Fail("Complete a successful test drive before delivery.");
            VehicleRecord vehicle = FindVehicle(order.VehicleId);
            Customer customer = FindCustomer(order.CustomerId);
            if (vehicle == null || customer == null) return ServiceResult.Fail("Order data missing.");
            RefreshVehicleFaults(vehicle);
            if (!vehicle.AllFaultsResolved()) return ServiceResult.Fail("Active faults remain. Repair the vehicle before delivery.");
            if (!vehicle.AllComponentsAssembled()) return ServiceResult.Fail("Reassemble and connect all components before delivery.");
            int reward = order.Reward > 0 ? order.Reward : order.QuoteAmount;
            int condition = (int)Math.Round(vehicle.OverallCondition());
            int satisfaction = 68 + (int)(condition * 0.16f) + (order.Urgent ? 4 : 0) - Math.Max(0, customer.Exigency - 3) * 3;
            order.Satisfaction = Math.Max(20, Math.Min(100, satisfaction));
            AddLedger("Customer invoice " + order.Id + " - " + customer.Name, reward);
            order.Paid = true;
            order.InvoiceIssued = true;
            order.State = WorkOrderState.Delivered;
            order.Reward = reward;
            customer.History++;
            vehicle.InWorkshop = false;
            int repGain = 45 + order.Satisfaction / 4 + (order.Urgent ? 15 : 0);
            AddReputation(repGain);
            ReleaseEmployee(order.Id);
            ShowNotice("Vehicle delivered. Invoice paid: $" + reward + "  Satisfaction " + order.Satisfaction + "%");
            PlaySfx("sfx_cash.wav");
            if (ActiveOrderId == order.Id)
            {
                ActiveOrderId = string.Empty;
                ActiveVehicleId = string.Empty;
            }
            return ServiceResult.Ok(reward.ToString());
        }

        /// <summary>
        /// Buys the part using the specified template id
        /// </summary>
        /// <param name="templateId">The template id</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="supplierId">The supplier id</param>
        /// <returns>The service result</returns>
        public ServiceResult BuyPart(string templateId, int quantity, string supplierId)
        {
            ComponentTemplate template = ComponentDatabase.Get(templateId);
            if (template == null) return ServiceResult.Fail("Unknown part: " + templateId);
            if (quantity <= 0) return ServiceResult.Fail("Quantity must be positive.");
            Supplier supplier = BusinessDatabase.GetSupplier(supplierId);
            if (supplier == null) return ServiceResult.Fail("Supplier not found.");
            if (supplier.Availability < 0.75f && ((_nextLedgerId + quantity) % 4 == 0))
            {
                return ServiceResult.Fail(supplier.Name + " does not have that part in stock right now.");
            }
            int unit = (int)Math.Round(template.BasePrice * supplier.PriceMultiplier * 0.85f);
            int total = unit * quantity;
            if (Cash < total) return ServiceResult.Fail("Not enough cash: need $" + total + ".");
            AddLedger("Parts purchase: " + template.Name + " x" + quantity + " (" + supplier.Name + ")", -total);
            bool found = false;
            foreach (WarehouseItem item in Warehouse)
            {
                if (string.Equals(item.TemplateId, templateId, StringComparison.OrdinalIgnoreCase) && item.SupplierId == supplier.Id)
                {
                    item.Quantity += quantity;
                    item.UnitCost = unit;
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                Warehouse.Add(new WarehouseItem { TemplateId = templateId, Quantity = quantity, Quality = 86f, UnitCost = unit, SupplierId = supplier.Id });
            }
            int delay = supplier.DeliveryHours;
            if (HasActiveEvent(MechanicEventKind.SupplierDelay)) delay += 4;
            AdvanceHours(delay * 0.25f);
            RefreshWaitingOrders();
            ShowNotice("Purchased " + template.Name + " x" + quantity + " for $" + total + ".");
            PlaySfx("sfx_confirm.wav");
            return ServiceResult.Ok(total.ToString());
        }

        /// <summary>
        /// Hases the active event using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <returns>The bool</returns>
        public bool HasActiveEvent(MechanicEventKind kind)
        {
            foreach (MechanicEventInstance e in Events) if (e.Active && e.Kind == kind) return true;
            return false;
        }

        /// <summary>
        /// Refreshes the waiting orders
        /// </summary>
        private void RefreshWaitingOrders()
        {
            foreach (WorkOrder order in Orders)
            {
                if (order.State != WorkOrderState.WaitingParts) continue;
                VehicleRecord vehicle = FindVehicle(order.VehicleId);
                if (vehicle != null && PartsAvailableForOrder(vehicle)) order.State = WorkOrderState.InProgress;
            }
        }

        /// <summary>
        /// Consumes the warehouse part using the specified template id
        /// </summary>
        /// <param name="templateId">The template id</param>
        /// <param name="consumed">The consumed</param>
        /// <returns>The bool</returns>
        public bool ConsumeWarehousePart(string templateId, out WarehouseItem consumed)
        {
            consumed = null;
            foreach (WarehouseItem item in Warehouse)
            {
                if (item.Quantity > 0 && string.Equals(item.TemplateId, templateId, StringComparison.OrdinalIgnoreCase))
                {
                    item.Quantity--;
                    consumed = new WarehouseItem
                    {
                        TemplateId = item.TemplateId, Quantity = 1, Quality = item.Quality, UnitCost = item.UnitCost, SupplierId = item.SupplierId
                    };
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Buys the tool using the specified tool id
        /// </summary>
        /// <param name="toolId">The tool id</param>
        /// <returns>The service result</returns>
        public ServiceResult BuyTool(string toolId)
        {
            ToolDefinition tool = Tool(toolId);
            if (tool == null) return ServiceResult.Fail("Tool not found.");
            if (tool.Owned && tool.Condition > 5f) return ServiceResult.Fail("Tool already owned.");
            if (Cash < tool.Price) return ServiceResult.Fail("Not enough cash for " + tool.Name + ".");
            AddLedger("Tool purchase: " + tool.Name, -tool.Price);
            tool.Owned = true;
            tool.Condition = 100f;
            ShowNotice("Purchased tool: " + tool.Name);
            PlaySfx("sfx_confirm.wav");
            return ServiceResult.Ok(tool.Name);
        }

        /// <summary>
        /// Repairs the workshop tools
        /// </summary>
        /// <returns>The service result</returns>
        public ServiceResult RepairWorkshopTools()
        {
            int broken = 0;
            foreach (ToolDefinition tool in Tools.Values) if (tool.Owned && tool.Condition < 95f) broken++;
            if (broken == 0) return ServiceResult.Ok("All tools are in good condition.");
            int cost = broken * 35;
            if (Cash < cost) return ServiceResult.Fail("Not enough cash to service tools ($" + cost + ").");
            AddLedger("Tool maintenance", -cost);
            foreach (ToolDefinition tool in Tools.Values) if (tool.Owned) tool.Condition = 100f;
            ShowNotice("Workshop tools serviced for $" + cost + ".");
            return ServiceResult.Ok();
        }

        /// <summary>
        /// Buys the upgrade using the specified upgrade id
        /// </summary>
        /// <param name="upgradeId">The upgrade id</param>
        /// <returns>The service result</returns>
        public ServiceResult BuyUpgrade(string upgradeId)
        {
            WorkshopUpgradeDefinition def = BusinessDatabase.GetUpgrade(upgradeId);
            if (def == null) return ServiceResult.Fail("Upgrade not found.");
            if (HasUpgrade(upgradeId)) return ServiceResult.Fail("Upgrade already installed.");
            if (ReputationTier < def.ReputationRequired) return ServiceResult.Fail("Requires reputation tier: " + ReputationNames[def.ReputationRequired]);
            if (Cash < def.Cost) return ServiceResult.Fail("Not enough cash for " + def.Name + ".");
            AddLedger("Workshop upgrade: " + def.Name, -def.Cost);
            Upgrades.Add(upgradeId);
            GrantUpgradeTools(upgradeId);
            AddReputation(15);
            ShowNotice("Workshop upgraded: " + def.Name);
            PlaySfx("sfx_confirm.wav");
            return ServiceResult.Ok(def.Name);
        }

        /// <summary>
        /// Grants the upgrade tools using the specified upgrade id
        /// </summary>
        /// <param name="upgradeId">The upgrade id</param>
        private void GrantUpgradeTools(string upgradeId)
        {
            void Grant(params string[] ids)
            {
                foreach (string id in ids)
                {
                    ToolDefinition tool = Tool(id);
                    if (tool != null)
                    {
                        tool.Owned = true;
                        tool.Condition = 100f;
                    }
                }
            }
            if (upgradeId == "pro_tools") Grant("impact_gun", "drill", "grinder", "sander", "welder");
            else if (upgradeId == "advanced_diagnostics") Grant("compression_tester", "coolant_tester");
            else if (upgradeId == "tire_bay") Grant("tire_machine", "balancer");
            else if (upgradeId == "restoration_bay") Grant("puller", "press");
        }

        /// <summary>
        /// Hires the employee using the specified employee id
        /// </summary>
        /// <param name="employeeId">The employee id</param>
        /// <returns>The service result</returns>
        public ServiceResult HireEmployee(string employeeId)
        {
            Employee employee = null;
            foreach (Employee e in Employees) if (e.Id == employeeId) employee = e;
            if (employee == null) return ServiceResult.Fail("Candidate not found.");
            if (employee.Hired) return ServiceResult.Fail("Employee already hired.");
            int signOn = employee.Salary;
            if (Cash < signOn) return ServiceResult.Fail("Not enough cash for hiring costs.");
            AddLedger("Hiring: " + employee.Name, -signOn);
            employee.Hired = true;
            employee.Fatigue = 0f;
            ShowNotice("Hired " + employee.Name + " as " + employee.Role + ".");
            PlaySfx("sfx_confirm.wav");
            return ServiceResult.Ok(employee.Name);
        }

        /// <summary>
        /// Assigns the employee using the specified order id
        /// </summary>
        /// <param name="orderId">The order id</param>
        /// <param name="employeeId">The employee id</param>
        /// <returns>The service result</returns>
        public ServiceResult AssignEmployee(string orderId, string employeeId)
        {
            Employee employee = null;
            foreach (Employee e in Employees) if (e.Id == employeeId) employee = e;
            WorkOrder order = FindOrder(orderId);
            if (employee == null || order == null) return ServiceResult.Fail("Employee or order not found.");
            if (!employee.Hired) return ServiceResult.Fail("Employee is not hired.");
            if (order.State == WorkOrderState.Delivered) return ServiceResult.Fail("Order is already delivered.");
            if (!string.IsNullOrEmpty(employee.AssignedOrderId))
            {
                WorkOrder previous = FindOrder(employee.AssignedOrderId);
                if (previous != null && previous.AssignedEmployeeId == employee.Id) previous.AssignedEmployeeId = string.Empty;
            }
            if (!string.IsNullOrEmpty(order.AssignedEmployeeId))
            {
                foreach (Employee e in Employees) if (e.Id == order.AssignedEmployeeId) e.AssignedOrderId = string.Empty;
            }
            employee.AssignedOrderId = order.Id;
            order.AssignedEmployeeId = employee.Id;
            _employeeProgress[employee.Id] = 0f;
            ShowNotice(employee.Name + " assigned to order " + order.Id + ".");
            return ServiceResult.Ok(employee.Id);
        }

        /// <summary>
        /// Releases the employee using the specified order id
        /// </summary>
        /// <param name="orderId">The order id</param>
        private void ReleaseEmployee(string orderId)
        {
            WorkOrder order = FindOrder(orderId);
            if (order == null) return;
            foreach (Employee e in Employees)
            {
                if (e.AssignedOrderId == orderId)
                {
                    e.AssignedOrderId = string.Empty;
                }
            }
            order.AssignedEmployeeId = string.Empty;
        }

        /// <summary>
        /// Updates the employees using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        private void UpdateEmployees(float dt)
        {
            foreach (Employee employee in Employees)
            {
                if (!employee.Hired || string.IsNullOrEmpty(employee.AssignedOrderId)) continue;
                WorkOrder order = FindOrder(employee.AssignedOrderId);
                if (order == null || order.State == WorkOrderState.Delivered || order.State == WorkOrderState.Completed)
                {
                    employee.AssignedOrderId = string.Empty;
                    continue;
                }
                if (order.State != WorkOrderState.InProgress) continue;
                float rate = 0.09f * Math.Max(0.4f, employee.Speed) * (0.5f + employee.Skill / 140f) * (1f - employee.Fatigue * 0.25f);
                _employeeProgress.TryGetValue(employee.Id, out float progress);
                progress += dt * rate;
                if (progress >= 1f)
                {
                    progress = 0f;
                    bool did = EmployeeRepairStep(order, employee);
                    if (!did)
                    {
                        order.State = WorkOrderState.WaitingParts;
                        ShowNotice(employee.Name + " needs parts for order " + order.Id + ".");
                    }
                }
                _employeeProgress[employee.Id] = progress;
                employee.Experience += dt * 0.02f;
                employee.Fatigue = Math.Min(1f, employee.Fatigue + dt * 0.0025f);
                if (employee.Fatigue > 0.85f && LastNotice != "Employee fatigue is high.") ShowNotice("Employee fatigue is high.");
            }
        }

        /// <summary>
        /// Employees the repair step using the specified order
        /// </summary>
        /// <param name="order">The order</param>
        /// <param name="employee">The employee</param>
        /// <returns>The bool</returns>
        private bool EmployeeRepairStep(WorkOrder order, Employee employee)
        {
            VehicleRecord vehicle = FindVehicle(order.VehicleId);
            if (vehicle == null) return false;
            RefreshVehicleFaults(vehicle);
            foreach (FaultInstance fault in vehicle.Faults)
            {
                if (fault.Resolved) continue;
                VehicleComponent component = vehicle.FindComponent(fault.TargetId);
                if (component == null) continue;
                if (component.Repairable && component.Installed)
                {
                    int cost = 28;
                    if (Cash >= cost) AddLedger("Employee material: " + component.Name, -cost);
                    RepairSystem.ApplyCompletedRepair(this, vehicle, component, "repair_component");
                    ShowNotice(employee.Name + " repaired " + component.Name + ".");
                    return true;
                }
                if (ConsumeWarehousePart(component.TemplateId, out WarehouseItem item))
                {
                    component.Condition = 100f;
                    component.Wear = component.Damage = component.Dirt = component.Corrosion = 0f;
                    component.Quality = item.Quality;
                    component.Reliability = 94f;
                    component.Installed = true;
                    component.Connected = true;
                    component.FastenersRemoved = false;
                    component.NegativeDisconnected = false;
                    component.PositiveDisconnected = false;
                    component.Misinstalled = false;
                    component.CompletedSteps.Clear();
                    RefreshVehicleFaults(vehicle);
                    ShowNotice(employee.Name + " replaced " + component.Name + ".");
                    return true;
                }
                return false;
            }
            return false;
        }

        /// <summary>
        /// Triggers the event using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        public void TriggerEvent(MechanicEventKind kind)
        {
            MechanicEventInstance evt = new MechanicEventInstance
            {
                Id = "evt-" + _nextEventId++, Kind = kind, RemainingHours = 12f, Active = true
            };
            switch (kind)
            {
                case MechanicEventKind.UrgentOrder:
                {
                    string modelId = Day % 2 == 0 ? "alder_touring" : "trail_4x4";
                    VehicleModelDefinition model = VehicleDatabase.Get(modelId);
                    string vid = "veh-" + NextId++;
                    VehicleRecord vehicle = VehicleDatabase.CreateVehicle(vid, model.Id, 5000 + NextId);
                    Vehicles.Add(vehicle);
                    EnsureFaults(vehicle);
                    Customer customer = new Customer
                    {
                        Id = "cus-" + NextId++, Name = "Rapid Fleet Services", PortraitIndex = 4, Budget = 2600,
                        Exigency = 5, PatienceHours = 6f, Preference = "Urgent turnaround", History = 0
                    };
                    Customers.Add(customer);
                    WorkOrder order = new WorkOrder
                    {
                        Id = "ord-" + NextId++, CustomerId = customer.Id, VehicleId = vehicle.Id,
                        ReportedProblem = "Urgent breakdown - vehicle needed for an important delivery.",
                        State = WorkOrderState.Pending, Urgent = true, DeadlineDay = Day, DeadlineHour = Math.Min(23, (int)TimeOfDay + 6),
                        CreatedDay = Day
                    };
                    Orders.Add(order);
                    evt.TargetId = order.Id;
                    evt.Title = "Urgent Order";
                    evt.Description = "A fleet customer needs a rapid repair; bonus reward available.";
                    break;
                }
                case MechanicEventKind.SupplierDelay:
                    evt.Title = "Supplier Delay";
                    evt.Description = "Parts deliveries from suppliers are delayed for several hours.";
                    ShowNotice("Supplier delay: parts deliveries will take longer.");
                    break;
                case MechanicEventKind.ToolBreakdown:
                {
                    ToolDefinition broken = null;
                    foreach (ToolDefinition tool in Tools.Values)
                    {
                        if (tool.Owned && tool.Condition > 0f && (broken == null || tool.Price > broken.Price)) broken = tool;
                    }
                    if (broken != null)
                    {
                        broken.Condition = 0f;
                        evt.TargetId = broken.Id;
                        evt.Title = "Tool Breakdown";
                        evt.Description = broken.Name + " failed and needs workshop servicing.";
                    }
                    else
                    {
                        evt.Title = "Tool Inspection";
                        evt.Description = "A routine tool inspection found no faults.";
                    }
                    break;
                }
                case MechanicEventKind.Inspection:
                    evt.Title = "Workshop Inspection";
                    evt.Description = "Health and safety inspection of the workshop.";
                    if (ReputationXp >= 100) AddReputation(25);
                    else AddLedger("Inspection fee", -100);
                    ShowNotice("Workshop inspection completed.");
                    break;
                case MechanicEventKind.ClassicOffer:
                    evt.TargetId = "regent_54";
                    evt.Value = 4500;
                    evt.Title = "Classic Restoration Offer";
                    evt.Description = "A barn-find Aurelia Regent 54 is offered for restoration.";
                    break;
                case MechanicEventKind.VipClient:
                {
                    VehicleModelDefinition model = VehicleDatabase.Get("sovereign_l");
                    string vid = "veh-" + NextId++;
                    VehicleRecord vehicle = VehicleDatabase.CreateVehicle(vid, model.Id, 6000 + NextId);
                    Vehicles.Add(vehicle);
                    EnsureFaults(vehicle);
                    Customer customer = new Customer
                    {
                        Id = "cus-" + NextId++, Name = "Countess Vivienne", PortraitIndex = 6, Budget = 4200,
                        Exigency = 4, PatienceHours = 10f, Preference = "Concours condition", History = 2
                    };
                    Customers.Add(customer);
                    WorkOrder order = new WorkOrder
                    {
                        Id = "ord-" + NextId++, CustomerId = customer.Id, VehicleId = vehicle.Id,
                        ReportedProblem = "Luxury vehicle has electrical and cooling complaints before an event.",
                        State = WorkOrderState.Pending, DeadlineDay = Day + 1, DeadlineHour = 16, CreatedDay = Day
                    };
                    Orders.Add(order);
                    evt.TargetId = order.Id;
                    evt.Title = "VIP Client";
                    evt.Description = "A premium client requires careful diagnosis and premium workmanship.";
                    break;
                }
                case MechanicEventKind.BonusJob:
                    AddLedger("Workshop bonus job", 520);
                    AddReputation(30);
                    evt.Title = "Bonus Job";
                    evt.Description = "A quick referral job paid $520 and boosted reputation.";
                    break;
            }
            Events.Add(evt);
            if (!string.IsNullOrEmpty(evt.Title)) ShowNotice(evt.Title + ": " + evt.Description);
        }

        /// <summary>
        /// Updates the event timer using the specified hours
        /// </summary>
        /// <param name="hours">The hours</param>
        private void UpdateEventTimer(float hours)
        {
            foreach (MechanicEventInstance evt in Events)
            {
                if (!evt.Active) continue;
                evt.RemainingHours -= hours;
                if (evt.RemainingHours <= 0f) evt.Active = false;
            }
            _eventTimerHours -= hours;
            if (_eventTimerHours <= 0f)
            {
                _eventTimerHours = 18f;
                if (Events.Count < 8)
                {
                    MechanicEventKind kind = (MechanicEventKind)((Day * 3 + _nextEventId) % 7);
                    TriggerEvent(kind);
                }
            }
        }

        /// <summary>
        /// Buys the classic offer using the specified event id
        /// </summary>
        /// <param name="eventId">The event id</param>
        /// <returns>The service result</returns>
        public ServiceResult BuyClassicOffer(string eventId)
        {
            MechanicEventInstance evt = null;
            foreach (MechanicEventInstance e in Events) if (e.Id == eventId && e.Active) evt = e;
            if (evt == null || evt.Kind != MechanicEventKind.ClassicOffer) return ServiceResult.Fail("Classic offer not available.");
            if (Cash < evt.Value) return ServiceResult.Fail("Not enough cash for the classic vehicle.");
            VehicleModelDefinition model = VehicleDatabase.Get(evt.TargetId);
            string id = "veh-" + NextId++;
            VehicleRecord vehicle = VehicleDatabase.CreateVehicle(id, model.Id, 7000 + NextId, true);
            vehicle.IsRestorationProject = true;
            Vehicles.Add(vehicle);
            AddLedger("Classic project purchase: " + model.Model, -evt.Value);
            evt.Active = false;
            ActiveVehicleId = id;
            ShowNotice("Classic " + model.Model + " acquired for restoration.");
            return ServiceResult.Ok(id);
        }

        /// <summary>
        /// Applies the paint using the specified vehicle id
        /// </summary>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="colorHex">The color hex</param>
        /// <param name="finish">The finish</param>
        /// <returns>The service result</returns>
        public ServiceResult ApplyPaint(string vehicleId, string colorHex, PaintFinish finish)
        {
            VehicleRecord vehicle = FindVehicle(vehicleId);
            if (vehicle == null) return ServiceResult.Fail("Vehicle not found.");
            if (!HasUpgrade("paint_booth")) return ServiceResult.Fail("Paint booth upgrade required.");
            int extra = finish == PaintFinish.Matte ? 0 : finish == PaintFinish.Gloss ? 60 : finish == PaintFinish.Metallic ? 140 : 220;
            int cost = 320 + extra;
            if (Cash < cost) return ServiceResult.Fail("Not enough cash for paint ($" + cost + ").");
            AddLedger("Paint and finish: " + finish, -cost);
            vehicle.PaintColor = string.IsNullOrEmpty(colorHex) ? "#3f78b8" : colorHex;
            vehicle.Finish = finish;
            foreach (string id in new[] { "hood", "doors", "fenders", "roof", "trunk" })
            {
                VehicleComponent c = vehicle.FindComponent(id);
                if (c != null) c.Condition = Math.Min(100f, c.Condition + 15f);
            }
            AdvanceHours(1.0f / Math.Max(0.5f, WorkshopSpeedMultiplier()));
            ShowNotice("Body painted with " + finish + " finish.");
            PlaySfx("sfx_spray.wav");
            return ServiceResult.Ok(finish.ToString());
        }

        /// <summary>
        /// Applies the rims using the specified vehicle id
        /// </summary>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="rimStyle">The rim style</param>
        /// <returns>The service result</returns>
        public ServiceResult ApplyRims(string vehicleId, string rimStyle)
        {
            VehicleRecord vehicle = FindVehicle(vehicleId);
            if (vehicle == null) return ServiceResult.Fail("Vehicle not found.");
            if (string.IsNullOrEmpty(rimStyle)) rimStyle = "Stock";
            if (string.Equals(vehicle.RimStyle, rimStyle, StringComparison.OrdinalIgnoreCase)) return ServiceResult.Fail("Those rims are already fitted.");
            int cost = rimStyle == "Stock" ? 120 : rimStyle == "Alloy Sport" ? 480 : rimStyle == "Track Mesh" ? 620 : 740;
            if (Cash < cost) return ServiceResult.Fail("Not enough cash for " + rimStyle + " rims ($" + cost + ").");
            AddLedger("Rim set: " + rimStyle, -cost);
            vehicle.RimStyle = rimStyle;
            AdvanceHours(0.5f / Math.Max(0.5f, WorkshopSpeedMultiplier()));
            ShowNotice(rimStyle + " rims fitted.");
            PlaySfx("sfx_confirm.wav");
            return ServiceResult.Ok(rimStyle);
        }

        /// <summary>
        /// Applies the vinyl using the specified vehicle id
        /// </summary>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="vinylId">The vinyl id</param>
        /// <returns>The service result</returns>
        public ServiceResult ApplyVinyl(string vehicleId, string vinylId)
        {
            VehicleRecord vehicle = FindVehicle(vehicleId);
            if (vehicle == null) return ServiceResult.Fail("Vehicle not found.");
            if (!HasUpgrade("paint_booth")) return ServiceResult.Fail("Paint booth upgrade required.");
            if (Cash < 140) return ServiceResult.Fail("Not enough cash for vinyl.");
            AddLedger("Vinyl application: " + vinylId, -140);
            vehicle.Vinyl = vinylId ?? string.Empty;
            AdvanceHours(0.4f / Math.Max(0.5f, WorkshopSpeedMultiplier()));
            ShowNotice("Vinyl applied.");
            PlaySfx("sfx_spray.wav");
            return ServiceResult.Ok(vehicle.Vinyl);
        }

        /// <summary>
        /// Installs the mod using the specified vehicle id
        /// </summary>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="modId">The mod id</param>
        /// <returns>The service result</returns>
        public ServiceResult InstallMod(string vehicleId, string modId)
        {
            VehicleRecord vehicle = FindVehicle(vehicleId);
            if (vehicle == null) return ServiceResult.Fail("Vehicle not found.");
            VehicleModificationDefinition def = BusinessDatabase.GetMod(modId);
            if (def == null) return ServiceResult.Fail("Modification not found.");
            if (vehicle.InstalledMods.Contains(modId)) return ServiceResult.Fail("Modification already installed.");
            if (Cash < def.Price) return ServiceResult.Fail("Not enough cash for " + def.Name + ".");
            AddLedger("Performance modification: " + def.Name, -def.Price);
            vehicle.InstalledMods.Add(modId);
            AdvanceHours(0.8f / Math.Max(0.5f, WorkshopSpeedMultiplier()));
            ShowNotice(def.Name + " installed. " + def.Description);
            PlaySfx("sfx_impact.wav");
            return ServiceResult.Ok(def.Id);
        }

        /// <summary>
        /// Calculates the vehicle value using the specified vehicle id
        /// </summary>
        /// <param name="vehicleId">The vehicle id</param>
        /// <returns>The int</returns>
        public int CalculateVehicleValue(string vehicleId)
        {
            VehicleRecord vehicle = FindVehicle(vehicleId);
            if (vehicle == null) return 0;
            VehicleModelDefinition model = VehicleDatabase.Get(vehicle.ModelId);
            float condition = vehicle.OverallCondition() / 100f;
            float value = model.BaseValue * (0.55f + condition * 0.58f) * vehicle.ValueMultiplier;
            if (vehicle.Restored) value *= 1.18f;
            foreach (string mod in vehicle.InstalledMods)
            {
                VehicleModificationDefinition def = BusinessDatabase.GetMod(mod);
                if (def != null) value += def.ValueBonus * 0.85f;
            }
            if (vehicle.Finish == PaintFinish.Gloss) value += 120f;
            else if (vehicle.Finish == PaintFinish.Metallic) value += 320f;
            else if (vehicle.Finish == PaintFinish.Pearl) value += 560f;
            if (!string.IsNullOrEmpty(vehicle.Vinyl)) value += 80f;
            return (int)Math.Round(value);
        }

        /// <summary>
        /// Buys the restoration project using the specified model id
        /// </summary>
        /// <param name="modelId">The model id</param>
        /// <returns>The service result</returns>
        public ServiceResult BuyRestorationProject(string modelId)
        {
            VehicleModelDefinition model = VehicleDatabase.Get(modelId);
            int cost = (int)Math.Round(model.BaseValue * 0.24f);
            if (Cash < cost) return ServiceResult.Fail("Not enough cash for the restoration project ($" + cost + ").");
            string id = "veh-" + NextId++;
            VehicleRecord vehicle = VehicleDatabase.CreateVehicle(id, model.Id, 8000 + NextId, true);
            vehicle.IsRestorationProject = model.Category == VehicleCategory.Classic || model.DefaultFaultProfile == "classic";
            vehicle.PaintColor = "#6b4a3a";
            AddLedger("Restoration project: " + model.Model, -cost);
            Vehicles.Add(vehicle);
            ActiveVehicleId = id;
            ShowNotice(model.Model + " acquired for restoration.");
            return ServiceResult.Ok(id);
        }

        /// <summary>
        /// Completes the restoration using the specified vehicle id
        /// </summary>
        /// <param name="vehicleId">The vehicle id</param>
        /// <returns>The service result</returns>
        public ServiceResult CompleteRestoration(string vehicleId)
        {
            VehicleRecord vehicle = FindVehicle(vehicleId);
            if (vehicle == null) return ServiceResult.Fail("Vehicle not found.");
            if (!vehicle.OwnedByPlayer) return ServiceResult.Fail("Vehicle is not owned by the workshop.");
            if (!vehicle.IsRestorationProject) return ServiceResult.Fail("Vehicle is not a restoration project.");
            if (vehicle.OverallCondition() < 72f) return ServiceResult.Fail("Restore components to at least 72% average condition first.");
            vehicle.Restored = true;
            AddReputation(65);
            ShowNotice("Restoration complete. Value: $" + CalculateVehicleValue(vehicleId));
            PlaySfx("sfx_confirm.wav");
            return ServiceResult.Ok(CalculateVehicleValue(vehicleId).ToString());
        }

        /// <summary>
        /// Sells the restored vehicle using the specified vehicle id
        /// </summary>
        /// <param name="vehicleId">The vehicle id</param>
        /// <returns>The service result</returns>
        public ServiceResult SellRestoredVehicle(string vehicleId)
        {
            VehicleRecord vehicle = FindVehicle(vehicleId);
            if (vehicle == null) return ServiceResult.Fail("Vehicle not found.");
            if (!vehicle.OwnedByPlayer || vehicle.Sold) return ServiceResult.Fail("Vehicle is not available for sale.");
            if (!vehicle.Restored && vehicle.OverallCondition() < 78f) return ServiceResult.Fail("Complete the restoration and inspections before selling.");
            int value = CalculateVehicleValue(vehicle.Id);
            AddLedger("Vehicle sale: " + VehicleDisplayName(vehicle), value);
            vehicle.Sold = true;
            vehicle.InWorkshop = false;
            AddReputation(70);
            ShowNotice("Vehicle sold for $" + value + ".");
            PlaySfx("sfx_cash.wav");
            return ServiceResult.Ok(value.ToString());
        }

        /// <summary>
        /// Vehicles the display name using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <returns>The string</returns>
        public static string VehicleDisplayName(VehicleRecord vehicle)
        {
            VehicleModelDefinition model = VehicleDatabase.Get(vehicle.ModelId);
            return model.Brand + " " + model.Model;
        }
    }
}
