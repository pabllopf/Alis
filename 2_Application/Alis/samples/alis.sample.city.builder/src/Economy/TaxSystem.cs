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
        public float ResidentialTax { get; private set; } = CityConfig.DefaultResidentialTax;
        public float CommercialTax { get; private set; } = CityConfig.DefaultCommercialTax;
        public float IndustrialTax { get; private set; } = CityConfig.DefaultIndustrialTax;
        public float AverageTax => (ResidentialTax + CommercialTax + IndustrialTax) / 3f;

        /// <summary>Resets tax rates to defaults.</summary>
        public void Reset()
        {
            ResidentialTax = CityConfig.DefaultResidentialTax;
            CommercialTax = CityConfig.DefaultCommercialTax;
            IndustrialTax = CityConfig.DefaultIndustrialTax;
        }

        public void SetResidentialTax(float rate) => ResidentialTax = CityConfig.Clamp(rate, CityConfig.MinTaxRate, CityConfig.MaxTaxRate);
        public void SetCommercialTax(float rate) => CommercialTax = CityConfig.Clamp(rate, CityConfig.MinTaxRate, CityConfig.MaxTaxRate);
        public void SetIndustrialTax(float rate) => IndustrialTax = CityConfig.Clamp(rate, CityConfig.MinTaxRate, CityConfig.MaxTaxRate);

        public void AdjustResidential(float delta) => SetResidentialTax(ResidentialTax + delta);
        public void AdjustCommercial(float delta) => SetCommercialTax(CommercialTax + delta);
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
