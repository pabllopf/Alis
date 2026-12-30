// --------------------------------------------------------------------------
//  File: TaxSystem.cs
//  Alis: METROPOLIS - CITY ARCHITECT - independent residential, commercial and industrial taxes
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Stores and clamps the three independent tax rates.</summary>
    public sealed class TaxSystem
    {
        /// <summary>
        /// Gets or sets the value of the residential tax
        /// </summary>
        public float ResidentialTax { get; private set; } = CityConfig.DefaultResidentialTax;
        /// <summary>
        /// Gets or sets the value of the commercial tax
        /// </summary>
        public float CommercialTax { get; private set; } = CityConfig.DefaultCommercialTax;
        /// <summary>
        /// Gets or sets the value of the industrial tax
        /// </summary>
        public float IndustrialTax { get; private set; } = CityConfig.DefaultIndustrialTax;
        /// <summary>
        /// Gets the value of the average tax
        /// </summary>
        public float AverageTax => (ResidentialTax + CommercialTax + IndustrialTax) / 3f;

        /// <summary>Resets tax rates to defaults.</summary>
        public void Reset()
        {
            ResidentialTax = CityConfig.DefaultResidentialTax;
            CommercialTax = CityConfig.DefaultCommercialTax;
            IndustrialTax = CityConfig.DefaultIndustrialTax;
        }

        /// <summary>
        /// Sets the residential tax using the specified rate
        /// </summary>
        /// <param name="rate">The rate</param>
        public void SetResidentialTax(float rate) => ResidentialTax = CityConfig.Clamp(rate, CityConfig.MinTaxRate, CityConfig.MaxTaxRate);
        /// <summary>
        /// Sets the commercial tax using the specified rate
        /// </summary>
        /// <param name="rate">The rate</param>
        public void SetCommercialTax(float rate) => CommercialTax = CityConfig.Clamp(rate, CityConfig.MinTaxRate, CityConfig.MaxTaxRate);
        /// <summary>
        /// Sets the industrial tax using the specified rate
        /// </summary>
        /// <param name="rate">The rate</param>
        public void SetIndustrialTax(float rate) => IndustrialTax = CityConfig.Clamp(rate, CityConfig.MinTaxRate, CityConfig.MaxTaxRate);

        /// <summary>
        /// Adjusts the residential using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        public void AdjustResidential(float delta) => SetResidentialTax(ResidentialTax + delta);
        /// <summary>
        /// Adjusts the commercial using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        public void AdjustCommercial(float delta) => SetCommercialTax(CommercialTax + delta);
        /// <summary>
        /// Adjusts the industrial using the specified delta
        /// </summary>
        /// <param name="delta">The delta</param>
        public void AdjustIndustrial(float delta) => SetIndustrialTax(IndustrialTax + delta);

        /// <summary>Adjusts row 0 residential, 1 commercial, 2 industrial.</summary>
        public void Adjust(int row, float delta)
        {
            switch (row)
            {
                case 0: AdjustResidential(delta); break;
                case 1: AdjustCommercial(delta); break;
                case 2: AdjustIndustrial(delta); break;
            }
        }

        /// <summary>
        /// Gets the tax using the specified row
        /// </summary>
        /// <param name="row">The row</param>
        /// <returns>The float</returns>
        public float GetTax(int row)
        {
            switch (row)
            {
                case 0: return ResidentialTax;
                case 1: return CommercialTax;
                case 2: return IndustrialTax;
                default: return 0f;
            }
        }

        /// <summary>
        /// Gets the label using the specified row
        /// </summary>
        /// <param name="row">The row</param>
        /// <returns>The string</returns>
        public string GetLabel(int row)
        {
            switch (row)
            {
                case 0: return "RESIDENTIAL TAX";
                case 1: return "COMMERCIAL TAX";
                case 2: return "INDUSTRIAL TAX";
                default: return "TAX";
            }
        }
    }
}
