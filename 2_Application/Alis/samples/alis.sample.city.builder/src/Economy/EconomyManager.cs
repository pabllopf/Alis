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
        public TaxSystem Tax { get; } = new TaxSystem();
        public BudgetSystem BudgetSystem { get; } = new BudgetSystem();
        public BudgetReport LastReport { get; private set; } = new BudgetReport();
        public float Money { get; private set; } = CityConfig.StartingMoney;
        public float TotalIncome { get; private set; }
        public float TotalExpenses { get; private set; }
        public float LastIncome { get; private set; }
        public float LastExpenses { get; private set; }
        public float LastBalance { get; private set; }
        public float LastResidentialTaxRevenue { get; private set; }
        public float LastCommercialTaxRevenue { get; private set; }
        public float LastIndustrialTaxRevenue { get; private set; }
        public float LastMaintenanceCosts { get; private set; }
        public float LastServiceCosts { get; private set; }
        public float LastSalaryCosts { get; private set; }
        public float LastInfrastructureCosts { get; private set; }
        public float LastRepairCosts { get; private set; }
        public float LastTransportCosts { get; private set; }
        public float LastOtherIncome { get; private set; }
        public float Debt => Math.Max(0f, -Money);
        public float NetWorth => Money;
        public int BudgetPeriods { get; private set; }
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
