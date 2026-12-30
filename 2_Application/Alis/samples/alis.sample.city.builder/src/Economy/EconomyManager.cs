// --------------------------------------------------------------------------
//  File: EconomyManager.cs
//  Alis: METROPOLIS - CITY ARCHITECT - treasury, taxes, debt and periodic budget
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Owns city funds, tax policy, periodic budget updates and cumulative income/expense statistics.</summary>
    public sealed class EconomyManager
    {
        /// <summary>
        /// Gets the value of the tax
        /// </summary>
        public TaxSystem Tax { get; } = new TaxSystem();
        /// <summary>
        /// Gets the value of the budget system
        /// </summary>
        public BudgetSystem BudgetSystem { get; } = new BudgetSystem();
        /// <summary>
        /// Gets or sets the value of the last report
        /// </summary>
        public BudgetReport LastReport { get; private set; } = new BudgetReport();
        /// <summary>
        /// Gets or sets the value of the money
        /// </summary>
        public float Money { get; private set; } = CityConfig.StartingMoney;
        /// <summary>
        /// Gets or sets the value of the total income
        /// </summary>
        public float TotalIncome { get; private set; }
        /// <summary>
        /// Gets or sets the value of the total expenses
        /// </summary>
        public float TotalExpenses { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last income
        /// </summary>
        public float LastIncome { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last expenses
        /// </summary>
        public float LastExpenses { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last balance
        /// </summary>
        public float LastBalance { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last residential tax revenue
        /// </summary>
        public float LastResidentialTaxRevenue { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last commercial tax revenue
        /// </summary>
        public float LastCommercialTaxRevenue { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last industrial tax revenue
        /// </summary>
        public float LastIndustrialTaxRevenue { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last maintenance costs
        /// </summary>
        public float LastMaintenanceCosts { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last service costs
        /// </summary>
        public float LastServiceCosts { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last salary costs
        /// </summary>
        public float LastSalaryCosts { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last infrastructure costs
        /// </summary>
        public float LastInfrastructureCosts { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last repair costs
        /// </summary>
        public float LastRepairCosts { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last transport costs
        /// </summary>
        public float LastTransportCosts { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last other income
        /// </summary>
        public float LastOtherIncome { get; private set; }
        /// <summary>
        /// Gets the value of the debt
        /// </summary>
        public float Debt => Math.Max(0f, -Money);
        /// <summary>
        /// Gets the value of the net worth
        /// </summary>
        public float NetWorth => Money;
        /// <summary>
        /// Gets or sets the value of the budget periods
        /// </summary>
        public int BudgetPeriods { get; private set; }
        /// <summary>
        /// Gets or sets the value of the last budget minute
        /// </summary>
        public double LastBudgetMinute { get; private set; } = -1;

        /// <summary>Resets treasury, taxes and cumulative totals.</summary>
        public void Reset(float startingMoney = CityConfig.StartingMoney)
        {
            Money = startingMoney;
            Tax.Reset();
            LastReport = new BudgetReport();
            TotalIncome = 0f;
            TotalExpenses = 0f;
            LastIncome = 0f;
            LastExpenses = 0f;
            LastBalance = 0f;
            LastResidentialTaxRevenue = 0f;
            LastCommercialTaxRevenue = 0f;
            LastIndustrialTaxRevenue = 0f;
            LastMaintenanceCosts = 0f;
            LastServiceCosts = 0f;
            LastSalaryCosts = 0f;
            LastInfrastructureCosts = 0f;
            LastRepairCosts = 0f;
            LastTransportCosts = 0f;
            LastOtherIncome = 0f;
            BudgetPeriods = 0;
            LastBudgetMinute = -1;
        }

        /// <summary>Spends money when affordable.</summary>
        public bool Charge(int amount)
        {
            if (amount < 0)
            {
                return false;
            }

            if (Money < amount)
            {
                return false;
            }

            Money -= amount;
            return true;
        }

        /// <summary>Adds money (refunds, rewards, grants).</summary>
        public void AddMoney(float amount)
        {
            if (float.IsNaN(amount) || float.IsInfinity(amount))
            {
                return;
            }

            Money += amount;
        }

        /// <summary>Sets money explicitly for save restore and tests.</summary>
        public void SetMoney(float amount)
        {
            Money = float.IsNaN(amount) || float.IsInfinity(amount) ? 0f : amount;
        }

        /// <summary>Runs one periodic budget interval using current city state.</summary>
        public void UpdateHourly(CityGame game)
        {
            if (game == null)
            {
                return;
            }

            LastReport = BudgetSystem.Calculate(game);
            LastIncome = LastReport.TotalIncome;
            LastExpenses = LastReport.TotalExpenses;
            LastBalance = LastReport.Balance;
            LastResidentialTaxRevenue = LastReport.ResidentialTaxRevenue;
            LastCommercialTaxRevenue = LastReport.CommercialTaxRevenue;
            LastIndustrialTaxRevenue = LastReport.IndustrialTaxRevenue;
            LastMaintenanceCosts = LastReport.MaintenanceCosts;
            LastServiceCosts = LastReport.ServiceCosts;
            LastSalaryCosts = LastReport.SalaryCosts;
            LastInfrastructureCosts = LastReport.InfrastructureCosts;
            LastRepairCosts = LastReport.RepairCosts;
            LastTransportCosts = LastReport.TransportCosts;
            LastOtherIncome = LastReport.OtherIncome;
            TotalIncome += LastIncome;
            TotalExpenses += LastExpenses;
            Money += LastBalance;
            BudgetPeriods++;
            LastBudgetMinute = game.Time.TotalMinutes;
        }

        /// <summary>Restores cumulative statistics loaded from a save.</summary>
        public void RestoreTotals(float totalIncome, float totalExpenses, int periods)
        {
            TotalIncome = totalIncome;
            TotalExpenses = totalExpenses;
            BudgetPeriods = Math.Max(0, periods);
        }

        /// <summary>Restores the most recent budget report and breakdown loaded from a save.</summary>
        public void RestoreLastReport(float income, float expenses, float residentialRevenue, float commercialRevenue,
            float industrialRevenue, float otherIncome, float maintenance, float services, float salaries,
            float infrastructure, float repairs, float transport)
        {
            LastIncome = income;
            LastExpenses = expenses;
            LastBalance = income - expenses;
            LastResidentialTaxRevenue = residentialRevenue;
            LastCommercialTaxRevenue = commercialRevenue;
            LastIndustrialTaxRevenue = industrialRevenue;
            LastMaintenanceCosts = maintenance;
            LastServiceCosts = services;
            LastSalaryCosts = salaries;
            LastInfrastructureCosts = infrastructure;
            LastRepairCosts = repairs;
            LastTransportCosts = transport;
            LastOtherIncome = otherIncome;
            LastReport = new BudgetReport
            {
                ResidentialTaxRevenue = residentialRevenue,
                CommercialTaxRevenue = commercialRevenue,
                IndustrialTaxRevenue = industrialRevenue,
                OtherIncome = otherIncome,
                TotalIncome = income,
                MaintenanceCosts = maintenance,
                ServiceCosts = services,
                SalaryCosts = salaries,
                InfrastructureCosts = infrastructure,
                RepairCosts = repairs,
                TransportCosts = transport,
                TotalExpenses = expenses
            };
        }
    }
}
