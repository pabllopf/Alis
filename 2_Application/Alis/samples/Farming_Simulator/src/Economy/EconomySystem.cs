// --------------------------------------------------------------------------
//  File:EconomySystem.cs
//  Alis: FARMING SIMULATOR - money, ledger, dynamic market, buyers, contracts, missions, land, loans, taxes and progression
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>
    /// The economy system class
    /// </summary>
    public static class EconomySystem
    {
        /// <summary>
        /// Pays the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="amount">The amount</param>
        /// <param name="category">The category</param>
        /// <param name="description">The description</param>
        /// <param name="emit">The emit</param>
        public static void Pay(FarmWorld w, double amount, string category, string description, bool emit = false)
        {
            if (amount <= 0) return;
            w.Money -= amount; w.TotalExpenses += amount;
            w.Ledger.Add(new LedgerEntry { Day = w.Time.Day, Category = category ?? "General", Description = description ?? string.Empty, Amount = -amount });
            if (emit) w.Emit(FarmEventType.Purchase, description + " (-" + amount.ToString("0") + ")", -amount);
        }

        /// <summary>
        /// Receives the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="amount">The amount</param>
        /// <param name="category">The category</param>
        /// <param name="description">The description</param>
        /// <param name="emit">The emit</param>
        public static void Receive(FarmWorld w, double amount, string category, string description, bool emit = false)
        {
            if (amount <= 0) return;
            w.Money += amount; w.TotalIncome += amount;
            w.Ledger.Add(new LedgerEntry { Day = w.Time.Day, Category = category ?? "General", Description = description ?? string.Empty, Amount = amount });
            if (emit) w.Emit(FarmEventType.Sell, description + " (+" + amount.ToString("0") + ")", amount);
        }

        /// <summary>
        /// Initializes the market using the specified w
        /// </summary>
        /// <param name="w">The </param>
        public static void InitializeMarket(FarmWorld w)
        {
            w.Market.PriceFactors.Clear(); w.Market.Supply.Clear(); w.Market.Demand.Clear(); w.Market.BuyerReputation.Clear();
            foreach (ProductDef p in ProductCatalog.All)
            {
                w.Market.PriceFactors[p.Id] = 1.0;
                w.Market.Supply[p.Id] = 10.0 + FarmRng.Range(w, 0, 25);
                w.Market.Demand[p.Id] = 25.0 + FarmRng.Range(w, 0, 30);
                w.ProductQuality[p.Id] = 0.85;
            }
            foreach (BuyerDef b in BuyerCatalog.All) w.Market.BuyerReputation[b.Id] = b.ReputationStart + FarmRng.Range(w, -5, 8);
            w.Market.MarketIndex = 1.0; w.Market.LastEventDay = w.Time.Day;
            w.Market.News.Clear(); w.Market.News.Add("Market stable. Grain and dairy demand is steady.");
        }

        /// <summary>
        /// Bases the price using the specified product id
        /// </summary>
        /// <param name="productId">The product id</param>
        /// <returns>The double</returns>
        public static double BasePrice(string productId)
        {
            ProductDef p = ProductCatalog.Get(productId);
            return p != null ? p.BasePrice : 1.0;
        }

        /// <summary>
        /// Prices the for using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="productId">The product id</param>
        /// <param name="quality">The quality</param>
        /// <param name="buyerId">The buyer id</param>
        /// <returns>The double</returns>
        public static double PriceFor(FarmWorld w, string productId, float quality = 0.85f, string buyerId = null)
        {
            ProductDef p = ProductCatalog.Get(productId);
            if (p == null) return 1.0;
            double factor = w.Market.PriceFactors.TryGetValue(productId, out double f) ? f : 1.0;
            double seasonMult = 1.0;
            if (p.Category == ProductCategory.Crop)
            {
                Season harvestSeason = p.Id == "grape" || p.Id == "sugar_beet" || p.Id == "oats" || p.Id == "lettuce" || p.Id == "carrot" ? Season.Autumn : Season.Summer;
                if (w.Time.Season == harvestSeason) seasonMult = 0.9;
                else if (w.Time.Season == Season.Winter) seasonMult = 1.22;
                else seasonMult = 1.05;
            }
            double buyerMult = 1.0;
            if (!string.IsNullOrEmpty(buyerId))
            {
                BuyerDef b = BuyerCatalog.Get(buyerId);
                buyerMult = b.PriceMultiplier * (p.Category == b.Preferred ? 1.08 : 0.94);
                if (w.Market.BuyerReputation.TryGetValue(b.Id, out double rep)) buyerMult *= 0.95 + Math.Min(1.0, rep / 100.0) * 0.14;
            }
            double qualityMult = 0.78 + Math.Max(0.2, Math.Min(1.15, quality)) * 0.38;
            double difficulty = w.Mode == FarmMode.Realistic || w.Options.RealisticRules ? 0.95 : 1.0;
            return Math.Max(0.01, p.BasePrice * factor * w.Market.MarketIndex * seasonMult * buyerMult * qualityMult * difficulty);
        }

        /// <summary>
        /// Buys the cost using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="productId">The product id</param>
        /// <param name="quantity">The quantity</param>
        /// <returns>The double</returns>
        public static double BuyCost(FarmWorld w, string productId, double quantity)
        {
            return PriceFor(w, productId, 0.85f) * 1.18 * quantity;
        }

        /// <summary>
        /// Buys the input using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="productId">The product id</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool BuyInput(FarmWorld w, string productId, double quantity, out string msg)
        {
            msg = string.Empty;
            ProductDef p = ProductCatalog.Get(productId);
            if (p == null || quantity <= 0) { msg = "Invalid product or quantity."; return false; }
            double cost = BuyCost(w, productId, quantity);
            if (w.Money < cost) { msg = "Not enough money: need " + cost.ToString("0") + "."; return false; }
            double stored;
            if (productId == "fuel") { double space = 14000 - w.FuelReserve; stored = Math.Min(quantity, Math.Max(0, space)); if (stored <= 0.01) { msg = "Fuel tank is full."; return false; } w.FuelReserve += stored; cost = BuyCost(w, productId, stored); }
            else stored = StorageHelper.AddToFarm(w, productId, quantity, false);
            if (stored <= 0.01) { msg = "Storage is full."; return false; }
            Pay(w, cost, "Purchases", "Bought " + stored.ToString("0.0") + " " + p.Name);
            if (w.Market.Supply.ContainsKey(productId)) w.Market.Supply[productId] += stored;
            msg = "Bought " + stored.ToString("0.0") + " " + p.Name + " for " + cost.ToString("0") + ".";
            w.Emit(FarmEventType.Purchase, msg, cost);
            return true;
        }

        /// <summary>
        /// Sells the product using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="productId">The product id</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="buyerId">The buyer id</param>
        /// <param name="revenue">The revenue</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool SellProduct(FarmWorld w, string productId, double quantity, string buyerId, out double revenue, out string msg)
        {
            revenue = 0; msg = string.Empty;
            ProductDef p = ProductCatalog.Get(productId);
            if (p == null || quantity <= 0) { msg = "Invalid product or quantity."; return false; }
            double available = StorageHelper.TakeFromFarm(w, productId, quantity, false);
            if (available <= 0.001) { msg = "No " + p.Name + " in storage to sell."; return false; }
            if (available + 0.001 < quantity)
            {
                StorageHelper.AddToFarm(w, productId, available, false);
                msg = "Not enough " + p.Name + " in storage (" + available.ToString("0.0") + " / " + quantity.ToString("0.0") + ").";
                return false;
            }
            double quality = w.ProductQuality.TryGetValue(productId, out double q) ? (double)q : 0.85;
            double price = PriceFor(w, productId, (float)quality, buyerId);
            revenue = available * price;
            Receive(w, revenue, "Sales", "Sold " + available.ToString("0.0") + " " + p.Name + " to " + BuyerCatalog.Get(buyerId).Name, true);
            w.Market.Supply[productId] = Math.Max(0, (w.Market.Supply.TryGetValue(productId, out double s) ? s : 10) - available * 0.08);
            w.Market.Demand[productId] = (w.Market.Demand.TryGetValue(productId, out double d) ? d : 20) + available * 0.02;
            if (w.Market.BuyerReputation.ContainsKey(buyerId)) w.Market.BuyerReputation[buyerId] = Math.Min(100, w.Market.BuyerReputation[buyerId] + available * 0.015);
            w.TotalTrades++;
            w.SoldUnits[productId] = (w.SoldUnits.TryGetValue(productId, out double sold) ? sold : 0) + available;
            w.Reputation = Math.Min(100, w.Reputation + available * 0.002);
            msg = "Sold " + available.ToString("0.0") + " " + p.Name + " at " + price.ToString("0.00") + "/unit for " + revenue.ToString("0") + ".";
            return true;
        }

        /// <summary>
        /// Buys the vehicle using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="defId">The def id</param>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool BuyVehicle(FarmWorld w, string defId, out VehicleInstance vehicle, out string msg)
        {
            vehicle = null; msg = string.Empty;
            VehicleDef def = VehicleCatalog.Get(defId);
            if (def == null) { msg = "Unknown vehicle."; return false; }
            if (w.Mode == FarmMode.Challenge && w.Options.ChallengeId == "limited_machinery" && def.Category == VehicleCategory.Tractor && w.Vehicles.Any(v => v.Category == VehicleCategory.Tractor))
            { msg = "This challenge allows only one tractor."; return false; }
            if (w.Money < def.Price) { msg = "Not enough money for " + def.Name + " (" + def.Price.ToString("0") + ")."; return false; }
            vehicle = new VehicleInstance { Id = w.NextId(), DefId = def.Id, Name = def.Name, Category = def.Category, X = 20f, Y = 28f, Angle = 0f, Fuel = def.FuelCapacity * 0.65f, FuelCapacity = def.FuelCapacity, Engine = 1f, Transmission = 1f, Tyres = 1f, Hydraulic = 1f, Electrical = 1f };
            vehicle.Cargo.CapacityKg = def.CargoCapacityKg; vehicle.Cargo.Name = def.Name + " Cargo";
            w.Vehicles.Add(vehicle); if (w.SelectedVehicleId < 0) w.SelectedVehicleId = vehicle.Id;
            Pay(w, def.Price, "Machinery", "Bought " + def.Name, true);
            msg = "Bought " + def.Name + " for " + def.Price.ToString("0") + ".";
            w.ProgressLevelCheck();
            return true;
        }

        /// <summary>
        /// Sells the vehicle using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="vehicleId">The vehicle id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool SellVehicle(FarmWorld w, int vehicleId, out string msg)
        {
            msg = string.Empty; VehicleInstance v = w.GetVehicle(vehicleId);
            if (v == null) { msg = "Vehicle not found."; return false; }
            VehicleDef def = VehicleCatalog.Get(v.DefId);
            if (def == null) { msg = "Unknown vehicle."; return false; }
            if (v.AttachedImplementId >= 0) VehicleSystem.Detach(w, v, out _);
            if (v.Cargo.UsedKg > 0.1f) { foreach (KeyValuePair<string, double> kv in v.Cargo.Contents.ToList()) StorageHelper.AddToFarm(w, kv.Key, kv.Value); }
            double price = Math.Max(100, def.Price * 0.52 * v.OverallCondition);
            w.Vehicles.Remove(v); if (w.SelectedVehicleId == v.Id) w.SelectedVehicleId = w.Vehicles.Count > 0 ? w.Vehicles[0].Id : -1;
            Receive(w, price, "Machinery", "Sold used " + v.Name, true);
            msg = "Sold " + v.Name + " for " + price.ToString("0") + ".";
            return true;
        }

        /// <summary>
        /// Buys the implement using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="defId">The def id</param>
        /// <param name="implement">The implement</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool BuyImplement(FarmWorld w, string defId, out ImplementInstance implement, out string msg)
        {
            implement = null; msg = string.Empty;
            ImplementDef def = ImplementCatalog.Get(defId);
            if (def == null) { msg = "Unknown implement."; return false; }
            if (w.Money < def.Price) { msg = "Not enough money for " + def.Name + " (" + def.Price.ToString("0") + ")."; return false; }
            implement = new ImplementInstance { Id = w.NextId(), DefId = def.Id, X = 22f, Y = 30f, Condition = 1f };
            w.Implements.Add(implement);
            Pay(w, def.Price, "Machinery", "Bought " + def.Name, true);
            msg = "Bought " + def.Name + " for " + def.Price.ToString("0") + ".";
            return true;
        }

        /// <summary>
        /// Sells the implement using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="implementId">The implement id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool SellImplement(FarmWorld w, int implementId, out string msg)
        {
            msg = string.Empty; ImplementInstance im = w.GetImplement(implementId);
            if (im == null) { msg = "Implement not found."; return false; }
            if (im.AttachedVehicleId >= 0) { VehicleInstance v = w.GetVehicle(im.AttachedVehicleId); if (v != null) VehicleSystem.Detach(w, v, out _); }
            ImplementDef def = ImplementCatalog.Get(im.DefId);
            double price = Math.Max(80, def.Price * 0.5 * im.Condition);
            if (!string.IsNullOrEmpty(im.LoadedProductId) && im.LoadedKg > 0.05) StorageHelper.AddToFarm(w, im.LoadedProductId, im.LoadedKg);
            w.Implements.Remove(im);
            Receive(w, price, "Machinery", "Sold used " + def.Name, true);
            msg = "Sold " + def.Name + " for " + price.ToString("0") + ".";
            return true;
        }

        /// <summary>
        /// Buys the parcel using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="parcelId">The parcel id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool BuyParcel(FarmWorld w, int parcelId, out string msg)
        {
            msg = string.Empty; Parcel p = w.GetParcel(parcelId);
            if (p == null) { msg = "Parcel not found."; return false; }
            if (p.Owner == PlotOwner.Player || p.Owner == PlotOwner.Leased) { msg = "You already control this parcel."; return false; }
            if (p.Owner == PlotOwner.Locked) { msg = "This parcel is locked by progression."; return false; }
            double price = p.PurchasePrice * (w.Mode == FarmMode.Realistic ? 1.15 : 1.0);
            if (w.Money < price) { msg = "Not enough money to buy " + p.Name + " (" + price.ToString("0") + ")."; return false; }
            Pay(w, price, "Land", "Purchased " + p.Name, true);
            p.Owner = PlotOwner.Player; w.SelectedParcelId = p.Id;
            msg = "Purchased " + p.Name + " (" + p.Width + "x" + p.Height + ").";
            w.ProgressLevelCheck();
            return true;
        }

        /// <summary>
        /// Leases the parcel using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="parcelId">The parcel id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool LeaseParcel(FarmWorld w, int parcelId, out string msg)
        {
            msg = string.Empty; Parcel p = w.GetParcel(parcelId);
            if (p == null) { msg = "Parcel not found."; return false; }
            if (p.Owner != PlotOwner.Unclaimed && p.Owner != PlotOwner.Npc) { msg = "Parcel is not available for lease."; return false; }
            double deposit = p.LeasePerDay * 5;
            if (w.Money < deposit) { msg = "Not enough money for lease deposit (" + deposit.ToString("0") + ")."; return false; }
            Pay(w, deposit, "Land", "Lease deposit " + p.Name);
            p.Owner = PlotOwner.Leased; w.SelectedParcelId = p.Id;
            msg = "Leased " + p.Name + " for " + p.LeasePerDay.ToString("0") + "/day.";
            return true;
        }

        /// <summary>
        /// Sells the parcel using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="parcelId">The parcel id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool SellParcel(FarmWorld w, int parcelId, out string msg)
        {
            msg = string.Empty; Parcel p = w.GetParcel(parcelId);
            if (p == null || !CropSystem.IsOwned(p)) { msg = "You do not own this parcel."; return false; }
            if (CropSystem.IsGrowing(p)) { msg = "Cannot sell a parcel with a growing crop."; return false; }
            p.Owner = PlotOwner.Unclaimed; p.CropId = string.Empty; p.Stage = CropStage.Unprepared; p.WorkProgress = 0;
            double price = p.PurchasePrice * 0.72 * Math.Max(0.5, p.SoilQuality);
            Receive(w, price, "Land", "Sold " + p.Name, true);
            msg = "Sold " + p.Name + " for " + price.ToString("0") + ".";
            return true;
        }

        /// <summary>
        /// Buys the water using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="liters">The liters</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool BuyWater(FarmWorld w, double liters, out string msg)
        {
            msg = string.Empty;
            double space = w.WaterCapacity - w.WaterReserve;
            double amount = Math.Min(liters, Math.Max(0, space));
            if (amount < 1) { msg = "Water reservoir is full."; return false; }
            double cost = amount * 0.04;
            if (w.Money < cost) { msg = "Not enough money for water."; return false; }
            Pay(w, cost, "Utilities", "Bought water");
            w.WaterReserve += amount; msg = "Bought " + amount.ToString("0") + " L water.";
            w.Emit(FarmEventType.Purchase, msg, cost);
            return true;
        }

        /// <summary>
        /// Takes the loan using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="amount">The amount</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool TakeLoan(FarmWorld w, double amount, out string msg)
        {
            msg = string.Empty;
            if (amount <= 0 || amount > 250000) { msg = "Invalid loan amount."; return false; }
            double maxLoan = Math.Max(20000, w.NetWorth() * 0.6);
            if (w.LoanBalance + amount > maxLoan) { msg = "Loan limit exceeded (max " + maxLoan.ToString("0") + ")."; return false; }
            w.LoanBalance += amount; Receive(w, amount, "Loans", "Bank loan received", true);
            msg = "Took a loan of " + amount.ToString("0") + " at " + (w.LoanRate * 100).ToString("0") + "% annual interest.";
            return true;
        }

        /// <summary>
        /// Repays the loan using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="amount">The amount</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool RepayLoan(FarmWorld w, double amount, out string msg)
        {
            msg = string.Empty;
            if (w.LoanBalance <= 0.01) { msg = "No debt to repay."; return false; }
            double pay = Math.Min(amount, w.LoanBalance);
            if (w.Money < pay) { msg = "Not enough money to repay loan."; return false; }
            Pay(w, pay, "Loans", "Loan repayment");
            w.LoanBalance -= pay; msg = "Repaid " + pay.ToString("0") + " of the loan.";
            return true;
        }

        /// <summary>
        /// Creates the contract using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="buyerId">The buyer id</param>
        /// <param name="productId">The product id</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="days">The days</param>
        /// <param name="bonusPerUnit">The bonus per unit</param>
        /// <returns>The </returns>
        public static SupplyContract CreateContract(FarmWorld w, string buyerId, string productId, double quantity, int days, double bonusPerUnit = 0.08)
        {
            if (!ProductCatalog.Exists(productId)) return null;
            BuyerDef buyer = BuyerCatalog.Get(buyerId);
            double basePrice = PriceFor(w, productId, 0.9f, buyer.Id) * (1.0 + bonusPerUnit);
            SupplyContract c = new SupplyContract { Id = w.NextId(), BuyerId = buyer.Id, ProductId = productId, Quantity = quantity, PricePerUnit = basePrice, DeadlineDay = w.Time.Day + Math.Max(1, days), Penalty = quantity * basePrice * 0.18, Bonus = quantity * basePrice * 0.1, Status = ContractStatus.Offered, CreatedDay = w.Time.Day };
            w.Contracts.Add(c); return c;
        }

        /// <summary>
        /// Generates the contracts using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="count">The count</param>
        public static void GenerateContracts(FarmWorld w, int count = 3)
        {
            int offered = w.Contracts.Count(c => c.Status == ContractStatus.Offered || c.Status == ContractStatus.Active);
            string[] sellable = { "wheat", "corn", "potato", "barley", "milk", "eggs", "flour", "bread", "cheese", "animal_feed", "wool" };
            for (int n = 0; n < count && offered < 6; n++)
            {
                string product = sellable[FarmRng.Range(ref w.RngState, 0, sellable.Length)];
                double qty = Math.Round(FarmRng.Range(w, 25, 140), 0);
                int days = FarmRng.Range(ref w.RngState, 12, 36);
                CreateContract(w, BuyerCatalog.All[FarmRng.Range(ref w.RngState, 0, BuyerCatalog.All.Length)].Id, product, qty, days);
                offered++;
            }
        }

        /// <summary>
        /// Accepts the contract using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="contractId">The contract id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool AcceptContract(FarmWorld w, int contractId, out string msg)
        {
            msg = string.Empty; SupplyContract c = w.Contracts.FirstOrDefault(x => x.Id == contractId);
            if (c == null || c.Status != ContractStatus.Offered) { msg = "Contract is not available."; return false; }
            c.Status = ContractStatus.Active; msg = "Accepted contract: " + c.Quantity.ToString("0") + " " + ProductCatalog.Get(c.ProductId).Name + " before day " + c.DeadlineDay + ".";
            w.Emit(FarmEventType.Contract, msg);
            return true;
        }

        /// <summary>
        /// Delivers the contract using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="contractId">The contract id</param>
        /// <param name="quantity">The quantity</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool DeliverContract(FarmWorld w, int contractId, double quantity, out string msg)
        {
            msg = string.Empty; SupplyContract c = w.Contracts.FirstOrDefault(x => x.Id == contractId);
            if (c == null || c.Status != ContractStatus.Active) { msg = "Contract is not active."; return false; }
            if (w.Time.Day > c.DeadlineDay) { msg = "Contract deadline has passed."; return false; }
            double remaining = c.Quantity - c.Delivered;
            if (quantity <= 0 || remaining <= 0.001) { msg = "Contract is already complete."; return false; }
            if (quantity > remaining + 0.001) { msg = "Delivery exceeds contract remaining (" + remaining.ToString("0.0") + ")."; return false; }
            double want = quantity;
            double taken = StorageHelper.TakeFromFarm(w, c.ProductId, want, false);
            if (taken + 0.001 < want) { StorageHelper.AddToFarm(w, c.ProductId, taken); msg = "Not enough " + ProductCatalog.Get(c.ProductId).Name + " in storage."; return false; }
            c.Delivered += taken;
            double pay = taken * c.PricePerUnit;
            Receive(w, pay, "Contracts", "Contract delivery " + ProductCatalog.Get(c.ProductId).Name, true);
            if (w.Market.BuyerReputation.ContainsKey(c.BuyerId)) w.Market.BuyerReputation[c.BuyerId] = Math.Min(100, w.Market.BuyerReputation[c.BuyerId] + 2.5);
            w.Reputation = Math.Min(100, w.Reputation + 1.5);
            if (c.Delivered >= c.Quantity - 0.001)
            {
                c.Status = ContractStatus.Completed; w.CompletedContracts++; w.CompletedMissions++;
                Receive(w, c.Bonus, "Contracts", "Contract completion bonus", true);
                msg = "Contract completed! Bonus " + c.Bonus.ToString("0") + ".";
                w.Emit(FarmEventType.Contract, msg, c.Bonus);
            }
            else msg = "Delivered " + taken.ToString("0") + " (" + c.Delivered.ToString("0") + "/" + c.Quantity.ToString("0") + ").";
            return true;
        }

        /// <summary>
        /// Updates the daily using the specified w
        /// </summary>
        /// <param name="w">The </param>
        public static void UpdateDaily(FarmWorld w)
        {
            int day = w.Time.Day;
            // Market evolution.
            string[] volatileProducts = { "wheat", "corn", "barley", "potato", "milk", "eggs", "flour", "bread", "cheese", "wool", "oil", "wine" };
            foreach (string pid in volatileProducts)
            {
                if (!w.Market.PriceFactors.ContainsKey(pid)) continue;
                double supply = w.Market.Supply.TryGetValue(pid, out double s) ? s : 10;
                double demand = w.Market.Demand.TryGetValue(pid, out double d) ? d : 20;
                double target = FarmMath.Clamp(demand / Math.Max(5.0, supply), 0.62, 1.55);
                double factor = w.Market.PriceFactors[pid];
                factor += (target - factor) * 0.16 + FarmRng.Range(w, -0.035, 0.035);
                w.Market.PriceFactors[pid] = FarmMath.Clamp(factor, 0.55, 1.85);
                w.Market.Supply[pid] = Math.Max(4, supply * 0.985 + FarmRng.Range(w, 0, 0.8));
                w.Market.Demand[pid] = Math.Max(5, demand * 0.99 + FarmRng.Range(w, 0, 0.7));
            }
            w.Market.MarketIndex = FarmMath.Clamp(w.Market.MarketIndex + FarmRng.Range(w, -0.018, 0.02), 0.82, 1.24);
            if (day % 7 == 0 || w.Market.News.Count == 0)
            {
                double roll = FarmRng.NextDouble(w);
                if (roll < 0.22) { w.Market.PriceFactors["milk"] = Math.Min(1.8, w.Market.PriceFactors["milk"] * 1.12); w.Market.News.Add("Dairy demand rises across the region."); }
                else if (roll < 0.44) { w.Market.PriceFactors["wheat"] = Math.Min(1.8, w.Market.PriceFactors["wheat"] * 1.1); w.Market.News.Add("Grain buyers offer higher prices this week."); }
                else if (roll < 0.6) { w.Market.PriceFactors["fuel"] = Math.Min(1.8, w.Market.PriceFactors["fuel"] * 1.15); w.Market.News.Add("Fuel prices climb at the pump."); }
                else if (roll < 0.8) { w.Market.News.Add("Local market expects strong demand for fresh produce."); }
                else { w.Market.News.Add("Quiet trading day in the valley."); }
                if (w.Market.News.Count > 8) w.Market.News.RemoveAt(0);
            }
            // Daily operating costs: leases, building upkeep, worker salaries, loan interest, animal upkeep.
            double lease = 0; double upkeep = 0; double salaries = 0;
            foreach (Parcel p in w.Parcels) if (p.Owner == PlotOwner.Leased) lease += p.LeasePerDay;
            foreach (BuildingInstance b in w.Buildings)
            {
                if (!b.Completed) continue;
                BuildingDef d = BuildingCatalog.Get(b.Type);
                upkeep += d.DailyUpkeep * (w.Mode == FarmMode.Realistic || w.Options.RealisticRules ? 1.25 : 1.0);
                b.Condition = Math.Max(0.2f, b.Condition - (d.Category == "Industry" ? 0.0009f : 0.0002f));
            }
            foreach (Worker wk in w.Workers) if (wk.Hired) salaries += wk.SalaryPerDay;
            if (lease > 0) Pay(w, lease, "Land", "Daily lease payments");
            if (upkeep > 0) Pay(w, upkeep, "Upkeep", "Facility upkeep");
            if (salaries > 0) Pay(w, salaries, "Wages", "Worker salaries");
            if (w.LoanBalance > 0.01) { double interest = w.LoanBalance * w.LoanRate / 365.0; Pay(w, interest, "Interest", "Loan interest"); }
            // Taxes each full year (336 days).
            if (day > 1 && (day - 1) % 336 == 0)
            {
                double tax = 0; foreach (Parcel p in w.Parcels) if (CropSystem.IsOwned(p)) tax += p.TaxPerYear;
                tax *= w.Mode == FarmMode.Realistic ? 1.2 : 1.0;
                if (tax > 0) { Pay(w, tax, "Taxes", "Annual land tax"); w.TotalTaxesPaid += tax; w.Emit(FarmEventType.Menu, "Annual land tax paid: " + tax.ToString("0"), -tax); }
            }
            // Contract deadlines.
            foreach (SupplyContract c in w.Contracts)
            {
                if (c.Status == ContractStatus.Active && day > c.DeadlineDay)
                {
                    c.Status = ContractStatus.Failed;
                    Pay(w, c.Penalty, "Penalties", "Failed contract penalty", true);
                    if (w.Market.BuyerReputation.ContainsKey(c.BuyerId)) w.Market.BuyerReputation[c.BuyerId] = Math.Max(0, w.Market.BuyerReputation[c.BuyerId] - 8);
                    w.Reputation = Math.Max(0, w.Reputation - 4);
                    w.Emit(FarmEventType.Contract, "Contract failed: penalty " + c.Penalty.ToString("0"), -c.Penalty);
                }
                else if (c.Status == ContractStatus.Offered && day - c.CreatedDay > 10) c.Status = ContractStatus.Failed;
            }
            if (day % 5 == 0) GenerateContracts(w, 1);
            UpdateMissions(w);
        }

        /// <summary>
        /// Generates the missions using the specified w
        /// </summary>
        /// <param name="w">The </param>
        public static void GenerateMissions(FarmWorld w)
        {
            w.Missions.Clear();
            int day = w.Time.Day;
            w.Missions.Add(new MissionDef { Id = w.NextId(), Title = "First Harvest", Description = "Harvest 120 units of crops for the valley cooperative.", Objective = "harvest_units", Target = 120, Reward = 2500, DeadlineDay = day + 45 });
            w.Missions.Add(new MissionDef { Id = w.NextId(), Title = "Wheat Delivery", Description = "Sell 80 units of wheat.", Objective = "sell_product", ProductId = "wheat", Target = 80, Reward = 1800, DeadlineDay = day + 45 });
            w.Missions.Add(new MissionDef { Id = w.NextId(), Title = "Livestock Starter", Description = "Own at least 2 animals on your farm.", Objective = "own_animals", Target = 2, Reward = 3200, DeadlineDay = day + 45 });
            w.Missions.Add(new MissionDef { Id = w.NextId(), Title = "Supply Partner", Description = "Complete 2 supply contracts.", Objective = "complete_contracts", Target = 2, Reward = 4200, DeadlineDay = day + 60 });
            w.Missions.Add(new MissionDef { Id = w.NextId(), Title = "Ready the Seedbed", Description = "Have at least 1 parcel cultivated and ready for seeding.", Objective = "prepared_parcels", Target = 1, Reward = 1200, DeadlineDay = day + 30 });
        }

        /// <summary>
        /// Accepts the mission using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="missionId">The mission id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool AcceptMission(FarmWorld w, int missionId, out string msg)
        {
            msg = string.Empty; MissionDef m = w.Missions.FirstOrDefault(x => x.Id == missionId);
            if (m == null || m.Completed || m.Failed) { msg = "Mission unavailable."; return false; }
            m.Accepted = true; msg = "Accepted mission: " + m.Title + ".";
            w.Emit(FarmEventType.Mission, msg);
            return true;
        }

        /// <summary>
        /// Claims the mission using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="missionId">The mission id</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool ClaimMission(FarmWorld w, int missionId, out string msg)
        {
            msg = string.Empty; MissionDef m = w.Missions.FirstOrDefault(x => x.Id == missionId);
            if (m == null || !m.Accepted || m.Completed || m.Failed) { msg = "Mission not ready to claim."; return false; }
            UpdateMissions(w);
            if (m.Progress + 0.001 < m.Target) { msg = "Objective incomplete (" + m.Progress.ToString("0") + "/" + m.Target.ToString("0") + ")."; return false; }
            m.Completed = true; w.CompletedMissions++;
            Receive(w, m.Reward, "Missions", "Mission reward: " + m.Title, true);
            w.Reputation = Math.Min(100, w.Reputation + m.ReputationReward);
            msg = "Mission complete: " + m.Title + " (+" + m.Reward.ToString("0") + ").";
            w.Emit(FarmEventType.Mission, msg, m.Reward);
            return true;
        }

        /// <summary>
        /// Updates the missions using the specified w
        /// </summary>
        /// <param name="w">The </param>
        public static void UpdateMissions(FarmWorld w)
        {
            foreach (MissionDef m in w.Missions)
            {
                if (!m.Accepted || m.Completed || m.Failed) continue;
                switch (m.Objective)
                {
                    case "harvest_units": m.Progress = w.TotalHarvestedUnits; break;
                    case "sell_product": m.Progress = w.SoldUnits.TryGetValue(m.ProductId, out double sold) ? sold : 0; break;
                    case "own_animals": m.Progress = w.Animals.Count; break;
                    case "complete_contracts": m.Progress = w.CompletedContracts; break;
                    case "prepared_parcels": m.Progress = w.Parcels.Count(p => CropSystem.IsOwned(p) && p.Stage == CropStage.Cultivated); break;
                    case "liquid_assets": m.Progress = w.Money; break;
                }
                if (w.Time.Day > m.DeadlineDay)
                {
                    m.Failed = true; w.Reputation = Math.Max(0, w.Reputation - 2);
                    w.Emit(FarmEventType.Mission, "Mission failed: " + m.Title, -50);
                    Pay(w, 50, "Penalties", "Failed mission penalty: " + m.Title);
                }
            }
        }

        /// <summary>
        /// Evaluates the challenge using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="won">The won</param>
        /// <param name="failed">The failed</param>
        /// <param name="reason">The reason</param>
        public static void EvaluateChallenge(FarmWorld w, out bool won, out bool failed, out string reason)
        {
            won = w.ChallengeWon; failed = w.ChallengeFailed; reason = w.ChallengeFailure;
            if (w.Mode != FarmMode.Challenge) return;
            ChallengeDef ch = ChallengeCatalog.All.FirstOrDefault(c => c.Id == w.Options.ChallengeId);
            if (ch == null) return;
            int elapsedDays = w.Time.Day - 1;
            bool win = false;
            switch (ch.Id)
            {
                case "profit_year": win = w.Money - w.StartingMoney >= ch.TargetProfit; break;
                case "livestock": win = w.Animals.Count(a => a.IsAdult && a.Health > 0.5f) >= ch.TargetAnimals; break;
                case "limited_machinery": win = w.TotalHarvestedUnits >= ch.TargetProduct && w.Vehicles.Count(v => v.Category == VehicleCategory.Tractor) <= 1; break;
                case "drought_year": win = w.TotalHarvestedUnits >= ch.TargetProduct; break;
                case "contracts": win = w.CompletedContracts >= 3; break;
                case "organic": win = w.NetProfit >= ch.TargetProfit && w.OrganicScore >= 0.65 && w.OrganicCertified; break;
            }
            if (win) { w.ChallengeWon = true; won = true; w.Emit(FarmEventType.LevelUp, "Challenge complete!"); }
            else if (elapsedDays >= ch.Days)
            {
                w.ChallengeFailed = true; failed = true; w.ChallengeFailure = "Time ran out for " + ch.Name + "."; w.Emit(FarmEventType.Error, w.ChallengeFailure);
            }
        }
    }

    /// <summary>
    /// The farm progress extensions class
    /// </summary>
    internal static class FarmProgressExtensions
    {
        /// <summary>
        /// Progresses the level check using the specified w
        /// </summary>
        /// <param name="w">The </param>
        public static void ProgressLevelCheck(this FarmWorld w)
        {
            double worth = w.NetWorth();
            int level = worth >= 400000 ? 6 : worth >= 200000 ? 5 : worth >= 100000 ? 4 : worth >= 60000 ? 3 : worth >= 40000 ? 2 : 1;
            if (w.Mode == FarmMode.Sandbox) level = Math.Max(level, 6);
            if (level > w.FarmLevel)
            {
                w.FarmLevel = level;
                w.Emit(FarmEventType.LevelUp, "Farm level " + level + " reached! Higher-tier crops, animals and contracts unlocked.", level);
            }
        }
    }
}
