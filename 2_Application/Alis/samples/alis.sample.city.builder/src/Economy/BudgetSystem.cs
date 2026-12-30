// --------------------------------------------------------------------------
//  File: BudgetSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - periodic income and expense breakdown
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Hourly budget report with detailed revenue and expense categories.</summary>
    public sealed class BudgetReport
    {
        /// <summary>
        /// Gets or sets the value of the residential tax revenue
        /// </summary>
        public float ResidentialTaxRevenue { get; set; }
        /// <summary>
        /// Gets or sets the value of the commercial tax revenue
        /// </summary>
        public float CommercialTaxRevenue { get; set; }
        /// <summary>
        /// Gets or sets the value of the industrial tax revenue
        /// </summary>
        public float IndustrialTaxRevenue { get; set; }
        /// <summary>
        /// Gets or sets the value of the other income
        /// </summary>
        public float OtherIncome { get; set; }
        /// <summary>
        /// Gets or sets the value of the total income
        /// </summary>
        public float TotalIncome { get; set; }
        /// <summary>
        /// Gets or sets the value of the maintenance costs
        /// </summary>
        public float MaintenanceCosts { get; set; }
        /// <summary>
        /// Gets or sets the value of the service costs
        /// </summary>
        public float ServiceCosts { get; set; }
        /// <summary>
        /// Gets or sets the value of the salary costs
        /// </summary>
        public float SalaryCosts { get; set; }
        /// <summary>
        /// Gets or sets the value of the infrastructure costs
        /// </summary>
        public float InfrastructureCosts { get; set; }
        /// <summary>
        /// Gets or sets the value of the repair costs
        /// </summary>
        public float RepairCosts { get; set; }
        /// <summary>
        /// Gets or sets the value of the transport costs
        /// </summary>
        public float TransportCosts { get; set; }
        /// <summary>
        /// Gets or sets the value of the total expenses
        /// </summary>
        public float TotalExpenses { get; set; }
        /// <summary>
        /// Gets the value of the balance
        /// </summary>
        public float Balance => TotalIncome - TotalExpenses;
    }

    /// <summary>Calculates one budget period from population, buildings, taxes, roads and events.</summary>
    public sealed class BudgetSystem
    {
        /// <summary>Calculates the current hourly budget report.</summary>
        public BudgetReport Calculate(CityGame game)
        {
            BudgetReport report = new BudgetReport();
            if (game == null || game.Buildings == null || game.Population == null || game.Economy == null)
            {
                return report;
            }

            TaxSystem tax = game.Economy.Tax;
            float incomeMultiplier = game.Events != null ? game.Events.IncomeMultiplier : 1f;
            float commercialBoost = game.Events != null ? game.Events.CommercialIncomeMultiplier : 1f;
            float festivalBoost = game.Events != null && game.Events.IsActive(CityEventKind.Festival) ? 1.15f : 1f;
            float resIncome = 0f;
            for (int i = 0; i < game.Population.Citizens.Count; i++)
            {
                Citizen c = game.Population.Citizens[i];
                if (c.Income > 0f)
                {
                    resIncome += c.Income * tax.ResidentialTax;
                }
            }

            report.ResidentialTaxRevenue = resIncome;

            float commercialRevenue = 0f;
            float industrialRevenue = 0f;
            float tourism = 0f;
            float maintenance = 0f;
            float services = 0f;
            float salaries = 0f;
            float infrastructure = 0f;
            float repairs = 0f;
            float transport = 0f;
            float stormRepair = game.Events != null && game.Events.IsActive(CityEventKind.Storm) ? 0.3f : 0f;

            for (int i = 0; i < game.Buildings.Count; i++)
            {
                Building b = game.Buildings.Buildings[i];
                if (b.State == BuildingState.Destroyed)
                {
                    continue;
                }

                float levelMaint = b.Definition.Maintenance * (1f + 0.25f * (b.Level - 1));
                float maintMultiplier = !b.Enabled ? 0.35f : b.State == BuildingState.Normal ? 1f : 1.25f;
                float cost = levelMaint * maintMultiplier;
                bool utility = b.Definition.IsPowerGenerator || b.Definition.IsPowerNode ||
                               b.Definition.IsWaterNode || b.Definition.IsWaterPipe ||
                               string.Equals(b.DefinitionId, "SOLAR_PLANT", StringComparison.OrdinalIgnoreCase) ||
                               string.Equals(b.DefinitionId, "WIND_TURBINE", StringComparison.OrdinalIgnoreCase);
                bool transportBuilding = b.Definition.TransportQuality > 0;
                if (b.Definition.Category == BuildingCategory.Services)
                {
                    if (transportBuilding)
                    {
                        transport += cost;
                    }
                    else if (utility)
                    {
                        infrastructure += cost;
                    }
                    else
                    {
                        services += cost;
                    }
                }
                else if (b.Definition.Category == BuildingCategory.Decoration)
                {
                    maintenance += cost;
                }
                else
                {
                    maintenance += cost;
                }

                if (b.Definition.Category == BuildingCategory.Services && b.Definition.JobCapacity > 0)
                {
                    salaries += b.Definition.JobCapacity * b.LevelMultiplier * 1.6f;
                }

                if (b.State == BuildingState.Damaged)
                {
                    repairs += levelMaint * 1.15f;
                }
                else if (b.State == BuildingState.Burning)
                {
                    repairs += levelMaint * 2.4f;
                }

                if (b.State == BuildingState.Normal && b.Enabled)
                {
                    float efficiency = CityConfig.Clamp(b.Efficiency, 0.15f, 1.15f);
                    int workers = Math.Max(0, b.Workers);
                    if (b.Definition.Category == BuildingCategory.Commercial)
                    {
                        float turnover = workers * (42f + b.Level * 4f) * efficiency * commercialBoost * festivalBoost;
                        commercialRevenue += turnover;
                    }
                    else if (b.Definition.Category == BuildingCategory.Industrial)
                    {
                        float goodsFactor = 1f + b.Definition.GoodsProduction / 70f;
                        float turnover = workers * 37f * efficiency * goodsFactor;
                        industrialRevenue += turnover;
                    }
                }

                tourism += b.Definition.TourismValue * (b.LevelMultiplier) *
                           (b.Definition.ParkQuality > 0f ? 1.5f : 1f);
            }

            float roadMaintenance = game.Roads != null ? game.Roads.GetMaintenanceCost() : 0f;
            infrastructure += roadMaintenance;

            report.CommercialTaxRevenue = commercialRevenue * tax.CommercialTax;
            report.IndustrialTaxRevenue = industrialRevenue * tax.IndustrialTax;
            float happinessFactor = game.Happiness != null ? game.Happiness.AverageHappiness / 100f : 0.5f;
            float tourismIncome = tourism * (2.5f + happinessFactor * 2.5f) *
                                  (game.Events != null ? game.Events.TourismMultiplier : 1f);
            report.OtherIncome = tourismIncome * incomeMultiplier;

            report.TotalIncome = (report.ResidentialTaxRevenue + report.CommercialTaxRevenue +
                                  report.IndustrialTaxRevenue) * incomeMultiplier + report.OtherIncome;
            report.MaintenanceCosts = maintenance;
            report.ServiceCosts = services;
            report.SalaryCosts = salaries;
            report.InfrastructureCosts = infrastructure;
            report.RepairCosts = repairs * (1f + stormRepair);
            report.TransportCosts = transport;
            report.TotalExpenses = maintenance + services + salaries + infrastructure + report.RepairCosts + transport;
            return report;
        }
    }
}
