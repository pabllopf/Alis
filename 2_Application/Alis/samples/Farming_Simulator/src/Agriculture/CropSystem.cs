// --------------------------------------------------------------------------
//  File:CropSystem.cs
//  Alis: FARMING SIMULATOR - soil, land preparation, seeding, fertilization, irrigation, spraying, growth stages, rotation and harvest
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>
    /// The crop system class
    /// </summary>
    public static class CropSystem
    {
        /// <summary>
        /// Ises the owned using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The bool</returns>
        public static bool IsOwned(Parcel p) => p != null && (p.Owner == PlotOwner.Player || p.Owner == PlotOwner.Leased);
        /// <summary>
        /// Ises the growing using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The bool</returns>
        public static bool IsGrowing(Parcel p) => p != null && !string.IsNullOrEmpty(p.CropId) && p.Stage >= CropStage.Seeded && p.Stage <= CropStage.ReadyHarvest;
        /// <summary>
        /// Ises the prepared using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The bool</returns>
        public static bool IsPrepared(Parcel p) => p != null && p.Stage == CropStage.Cultivated;

        /// <summary>
        /// Applies the land operation using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        /// <param name="op">The op</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool ApplyLandOperation(FarmWorld w, Parcel p, ToolOperation op, out string msg)
        {
            msg = string.Empty;
            if (p == null) { msg = "No parcel selected."; return false; }
            if (!IsOwned(p) && w.Mode != FarmMode.Sandbox) { msg = "You do not own this parcel."; return false; }
            if (IsGrowing(p)) { msg = "Cannot prepare land while a crop is growing."; return false; }
            switch (op)
            {
                case ToolOperation.RemoveResidue:
                    if (p.Stage != CropStage.Harvested && p.Stage != CropStage.Unprepared) { msg = "Only harvested or stubble land needs residue removal."; return false; }
                    p.Stage = CropStage.Unprepared; p.Weeds *= 0.6f; p.WorkProgress = 0; p.Coverage = 0;
                    msg = "Residue removed from " + p.Name + "."; break;
                case ToolOperation.Subsoil:
                    if (p.Stage == CropStage.Harvested) { msg = "Remove residue before subsoiling."; return false; }
                    p.Compaction *= 0.35f; p.Subsoiled = true; p.SoilQuality = FarmMath.Clamp01(p.SoilQuality + 0.03f); p.WorkProgress = 0;
                    msg = "Subsoiled " + p.Name + ": compaction relieved."; break;
                case ToolOperation.Plow:
                    if (p.Stage != CropStage.Unprepared && p.Stage != CropStage.Plowed) { msg = "Remove residue before ploughing."; return false; }
                    if (p.Stage == CropStage.Plowed) { msg = "Parcel is already ploughed."; return false; }
                    p.Stage = CropStage.Plowed; p.Weeds *= 0.35f; p.Pests *= 0.8f; p.Compaction = FarmMath.Clamp01(p.Compaction + 0.03f); p.Coverage = 0;
                    msg = "Ploughed " + p.Name + "."; break;
                case ToolOperation.Cultivate:
                    if (p.Stage != CropStage.Plowed && p.Stage != CropStage.Cultivated) { msg = "Plough the parcel before cultivating."; return false; }
                    if (p.Stage == CropStage.Cultivated) { msg = "Parcel is already cultivated."; return false; }
                    p.Stage = CropStage.Cultivated; p.Weeds *= 0.25f; p.Compaction = FarmMath.Clamp01(p.Compaction - 0.02f); p.Coverage = 0;
                    msg = "Cultivated " + p.Name + ": seedbed ready."; break;
                case ToolOperation.Level:
                    if (p.Stage != CropStage.Plowed && p.Stage != CropStage.Cultivated) { msg = "Plough the parcel before levelling."; return false; }
                    p.Compaction *= 0.55f; p.Leveled = true; p.SoilQuality = FarmMath.Clamp01(p.SoilQuality + 0.04f); p.Slope *= 0.5f;
                    msg = "Levelled " + p.Name + "."; break;
                default:
                    msg = "Not a land preparation operation."; return false;
            }
            w?.Emit(FarmEventType.FieldWork, msg, 0, p.X * FarmConstants.TileSize, p.Y * FarmConstants.TileSize);
            return true;
        }

        /// <summary>
        /// Requireds the seed kg using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="crop">The crop</param>
        /// <returns>The double</returns>
        public static double RequiredSeedKg(Parcel p, CropDef crop) => Math.Max(1.0, p.Surface * 10.0 * crop.SeedRate);

        /// <summary>
        /// Cans the seed using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        /// <param name="crop">The crop</param>
        /// <param name="reason">The reason</param>
        /// <returns>The bool</returns>
        public static bool CanSeed(FarmWorld w, Parcel p, CropDef crop, out string reason)
        {
            reason = string.Empty;
            if (p == null || crop == null) { reason = "No parcel or crop selected."; return false; }
            if (!IsOwned(p) && w.Mode != FarmMode.Sandbox) { reason = "You do not own this parcel."; return false; }
            if (IsGrowing(p)) { reason = "A crop is already growing."; return false; }
            if (p.Stage != CropStage.Cultivated) { reason = "Prepare the seedbed by ploughing and cultivating first."; return false; }
            if (w.Mode != FarmMode.Sandbox && w.Mode != FarmMode.Custom && !crop.Seasons.Contains(w.Time.Season)) { reason = crop.Name + " is out of season in " + TimeWeatherSystem.SeasonNames[(int)w.Time.Season] + "."; return false; }
            if (p.ExcessWater > 0.7f) { reason = "Soil is too wet for seeding."; return false; }
            return true;
        }

        /// <summary>
        /// Seeds the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        /// <param name="cropId">The crop id</param>
        /// <param name="seedsKg">The seeds kg</param>
        /// <param name="msg">The msg</param>
        /// <param name="consumeFromStorage">The consume from storage</param>
        /// <returns>The required</returns>
        public static double Seed(FarmWorld w, Parcel p, string cropId, double seedsKg, out string msg, bool consumeFromStorage = false)
        {
            msg = string.Empty;
            CropDef crop = CropCatalog.Get(cropId);
            if (!CanSeed(w, p, crop, out msg)) return 0;
            double required = RequiredSeedKg(p, crop);
            if (seedsKg + 0.001 < required)
            {
                p.Coverage = (float)Math.Max(0, seedsKg / required);
                msg = "Not enough seed: " + seedsKg.ToString("0.0") + " / " + required.ToString("0.0") + " kg (coverage " + Math.Round(p.Coverage * 100) + "%).";
                return 0;
            }
            string seedProduct = "seed_" + cropId;
            if (consumeFromStorage && StorageHelper.TakeFromFarm(w, seedProduct, required, false) + 0.001 < required)
            {
                msg = "Insufficient " + crop.Name + " seeds in storage."; p.Coverage = 0; return 0;
            }
            p.CropId = cropId; p.Stage = CropStage.Seeded; p.GrowthHours = 0; p.CareHours = 0; p.MoistureSumHours = 0; p.NutrientSumHours = 0;
            p.TemperatureStressHours = 0; p.WeatherDamage = 0; p.GrowthDamage = 0; p.WaterStress = 0; p.ExcessWater = 0; p.Coverage = 1f; p.WorkProgress = 0;
            p.FirstPlantDay = w.Time.Day; p.LastHarvestSeason = (int)w.Time.Season; p.Organic = p.ChemicalLoad < 0.08f && p.OrganicMatter >= 0.45f;
            string last = p.RotationHistory.Count > 0 ? p.RotationHistory[p.RotationHistory.Count - 1] : string.Empty;
            if (last == cropId) { p.RotationBonus = -0.14f; p.Disease += 0.08f; p.Pests += 0.05f; }
            else if (!string.IsNullOrEmpty(last)) { p.RotationBonus = crop.HarvestClass == CropHarvestClass.Grain && p.RotationHistory.Contains("corn") ? 0.12f : 0.08f; p.Weeds *= 0.85f; }
            else p.RotationBonus = 0.03f;
            msg = "Seeded " + crop.Name + " in " + p.Name + " (" + required.ToString("0.0") + " kg, coverage 100%).";
            w.Emit(FarmEventType.Plant, msg, required, p.X * FarmConstants.TileSize, p.Y * FarmConstants.TileSize);
            return required;
        }

        /// <summary>
        /// Applies the fertilizer using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        /// <param name="productId">The product id</param>
        /// <param name="kg">The kg</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool ApplyFertilizer(FarmWorld w, Parcel p, string productId, double kg, out string msg)
        {
            msg = string.Empty;
            if (p == null || !IsOwned(p)) { msg = "You do not own this parcel."; return false; }
            if (p.Stage == CropStage.Harvested || p.Stage == CropStage.Unprepared) { msg = "Prepare the soil before fertilizing."; return false; }
            if (p.Stage == CropStage.Mature || p.Stage == CropStage.ReadyHarvest) { msg = "Crop is too mature to fertilize."; return false; }
            ProductDef pd = ProductCatalog.Get(productId);
            if (pd == null || pd.Category != ProductCategory.Fertilizer) { msg = "That is not a fertilizer."; return false; }
            if (kg <= 0) { msg = "No fertilizer loaded."; return false; }
            CropDef crop = CropCatalog.Get(p.CropId);
            float need = (crop != null ? crop.NutrientNeed : 0.45f) * p.Surface * 10f;
            double effective = Math.Min(kg, Math.Max(0.5, need * 1.25));
            double waste = Math.Max(0, kg - effective);
            float perKg = (float)(effective / Math.Max(1.0, need));
            string id = productId;
            float chem = 0f;
            if (id.Contains("organic")) { p.OrganicMatter = FarmMath.Clamp01(p.OrganicMatter + 0.10f * perKg); p.Nitrogen = FarmMath.Clamp01(p.Nitrogen + 0.08f * perKg); p.Phosphorus = FarmMath.Clamp01(p.Phosphorus + 0.06f * perKg); p.Potassium = FarmMath.Clamp01(p.Potassium + 0.06f * perKg); }
            else if (id.Contains("nitrogen")) { p.Nitrogen = FarmMath.Clamp01(p.Nitrogen + 0.22f * perKg); chem = 0.03f * (float)perKg; }
            else if (id.Contains("phosphorus")) { p.Phosphorus = FarmMath.Clamp01(p.Phosphorus + 0.24f * perKg); chem = 0.03f * (float)perKg; }
            else if (id.Contains("potassium")) { p.Potassium = FarmMath.Clamp01(p.Potassium + 0.24f * perKg); chem = 0.03f * (float)perKg; }
            else if (id.Contains("liquid")) { p.Nitrogen = FarmMath.Clamp01(p.Nitrogen + 0.12f * perKg); p.Phosphorus = FarmMath.Clamp01(p.Phosphorus + 0.08f * perKg); p.Potassium = FarmMath.Clamp01(p.Potassium + 0.10f * perKg); chem = 0.04f * (float)perKg; }
            else { p.Nitrogen = FarmMath.Clamp01(p.Nitrogen + 0.12f * perKg); p.Phosphorus = FarmMath.Clamp01(p.Phosphorus + 0.12f * perKg); p.Potassium = FarmMath.Clamp01(p.Potassium + 0.12f * perKg); chem = 0.035f * (float)perKg; }
            p.ChemicalLoad = FarmMath.Clamp01(p.ChemicalLoad + chem);
            if (p.ChemicalLoad > 0.12f) p.Organic = false;
            bool overload = kg > need * 1.8 || p.Nitrogen > 0.95f || p.Phosphorus > 0.95f || p.Potassium > 0.95f;
            if (overload)
            {
                float burn = (float)Math.Min(0.35, (kg / Math.Max(1.0, need) - 1.5) * 0.16);
                p.GrowthDamage = FarmMath.Clamp01(p.GrowthDamage + Math.Max(0.06f, burn));
                p.Contamination = FarmMath.Clamp01(p.Contamination + 0.08f);
                p.SoilQuality = FarmMath.Clamp01(p.SoilQuality - 0.02f);
                p.OrganicMatter = FarmMath.Clamp01(p.OrganicMatter - 0.015f);
                p.Organic = false;
                if (crop != null) p.WeatherDamage = FarmMath.Clamp01(p.WeatherDamage + 0.03f);
            }
            msg = "Applied " + pd.Name + " (" + kg.ToString("0.0") + " kg" + (waste > 0.2 ? ", wasted " + waste.ToString("0.0") + " kg" : string.Empty) + ")" + (overload ? " - over-fertilization damaged the soil/crop!" : ".");
            w.Emit(FarmEventType.FieldWork, msg, kg, p.X * FarmConstants.TileSize, p.Y * FarmConstants.TileSize);
            return true;
        }

        /// <summary>
        /// Applies the spray using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        /// <param name="productId">The product id</param>
        /// <param name="liters">The liters</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool ApplySpray(FarmWorld w, Parcel p, string productId, double liters, out string msg)
        {
            msg = string.Empty;
            if (p == null || !IsOwned(p)) { msg = "You do not own this parcel."; return false; }
            if (liters <= 0) { msg = "No spray loaded."; return false; }
            float power = (float)Math.Min(1.0, liters / Math.Max(2.0, p.Surface * 6.0));
            if (productId == "herbicide") p.Weeds = Math.Max(0, p.Weeds - power * 0.85f);
            else if (productId == "pesticide") p.Pests = Math.Max(0, p.Pests - power * 0.85f);
            else if (productId == "fungicide") p.Disease = Math.Max(0, p.Disease - power * 0.85f);
            else { msg = "Unknown spray product."; return false; }
            float load = power * 0.12f;
            p.ChemicalLoad = FarmMath.Clamp01(p.ChemicalLoad + load);
            if (p.ChemicalLoad > 0.15f) p.Organic = false;
            bool over = liters > p.Surface * 12.0;
            if (over) { p.Contamination = FarmMath.Clamp01(p.Contamination + 0.06f); p.GrowthDamage = FarmMath.Clamp01(p.GrowthDamage + 0.04f); }
            msg = "Sprayed " + productId + " on " + p.Name + (over ? " (overuse: residue and contamination)." : ".");
            w.Emit(FarmEventType.FieldWork, msg, liters, p.X * FarmConstants.TileSize, p.Y * FarmConstants.TileSize);
            return true;
        }

        /// <summary>
        /// Irrigates the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        /// <param name="liters">The liters</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool Irrigate(FarmWorld w, Parcel p, double liters, out string msg)
        {
            msg = string.Empty;
            if (p == null || !IsOwned(p)) { msg = "You do not own this parcel."; return false; }
            if (liters <= 0 || w.WaterReserve <= 0.01) { msg = "No water available."; return false; }
            double used = Math.Min(liters, w.WaterReserve);
            w.WaterReserve -= used;
            float gain = (float)(used / Math.Max(30.0, p.Surface * 260.0));
            p.Moisture = FarmMath.Clamp01(p.Moisture + gain);
            msg = "Irrigated " + p.Name + " with " + used.ToString("0") + " L water.";
            w.Emit(FarmEventType.FieldWork, msg, used, p.X * FarmConstants.TileSize, p.Y * FarmConstants.TileSize);
            return true;
        }

        /// <summary>
        /// Updates the hourly using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="hours">The hours</param>
        public static void UpdateHourly(FarmWorld w, double hours)
        {
            if (hours <= 0) return;
            float h = (float)hours;
            float temp = w.Weather.TemperatureC;
            for (int i = 0; i < w.Parcels.Count; i++)
            {
                Parcel p = w.Parcels[i];
                if (!IsOwned(p)) continue;
                // Irrigation systems deliver water automatically while reserve lasts.
                CropDef crop = CropCatalog.Get(p.CropId);
                if (p.Irrigation >= IrrigationType.Sprinkler && IsGrowing(p) && crop != null)
                {
                    float deficit = crop.WaterNeed - p.Moisture;
                    if (deficit > 0.04f)
                    {
                        double needLiters = deficit * p.Surface * 260.0 * 0.35;
                        if (w.WaterReserve >= needLiters) { w.WaterReserve -= needLiters; p.Moisture = FarmMath.Clamp01(p.Moisture + deficit * (p.Irrigation == IrrigationType.Drip ? 0.3f : 0.5f)); }
                    }
                }
                // Weather moisture and evaporation.
                float rain = w.Weather.Rain * 0.0009f * h;
                float drought = w.Weather.Drought * 0.006f * h;
                float heat = Math.Max(0f, (temp - 26f) * 0.0005f) * h;
                p.Moisture = FarmMath.Clamp01(p.Moisture + rain - drought - heat - 0.0012f * h);
                if (w.Weather.FrostRisk > 0) p.Moisture = Math.Max(0f, p.Moisture - 0.0005f * h);
                if (IsGrowing(p) && crop != null)
                {
                    p.GrowthHours += h;
                    p.CareHours += h;
                    p.MoistureSumHours += p.Moisture * h;
                    float nutrient = (p.Nitrogen + p.Phosphorus + p.Potassium) / 3f;
                    p.NutrientSumHours += nutrient * h;
                    bool waterOk = p.Moisture >= crop.WaterNeed * 0.55f && p.Moisture <= 0.94f;
                    if (p.Moisture < crop.WaterNeed * 0.55f) p.WaterStress += h / 24f;
                    if (p.Moisture > 0.94f) { p.ExcessWater += h / 24f; p.Disease = FarmMath.Clamp01(p.Disease + 0.004f * h); }
                    bool tempOk = temp >= crop.OptimalTempMin && temp <= crop.OptimalTempMax;
                    if (!tempOk) p.TemperatureStressHours += h;
                    if (w.Weather.HailDamage > 0) p.WeatherDamage = FarmMath.Clamp01(p.WeatherDamage + w.Weather.HailDamage * 0.25f * h);
                    if (w.Weather.FrostRisk > 0 && temp < crop.OptimalTempMin - 2f) p.WeatherDamage = FarmMath.Clamp01(p.WeatherDamage + 0.02f * (1f - crop.WeatherResistance) * h);
                    if (w.Weather.Current == WeatherKind.Storm) p.WeatherDamage = FarmMath.Clamp01(p.WeatherDamage + 0.004f * (1f - crop.WeatherResistance) * h);
                    if (w.Weather.Current == WeatherKind.Wind) p.WeatherDamage = FarmMath.Clamp01(p.WeatherDamage + 0.001f * (1f - crop.WeatherResistance) * h);
                    // Slow ecological pressures.
                    p.Weeds = FarmMath.Clamp01(p.Weeds + 0.0025f * h * (1f - p.Coverage * 0.25f));
                    if (temp > 18f) p.Pests = FarmMath.Clamp01(p.Pests + 0.0018f * h * (1f - crop.DiseaseResistance * 0.5f));
                    if (p.Moisture > 0.75f || w.Weather.Current == WeatherKind.Fog || w.Weather.Current == WeatherKind.Rain) p.Disease = FarmMath.Clamp01(p.Disease + 0.0016f * h * (1f - crop.DiseaseResistance * 0.55f));
                    if (p.Nitrogen < 0.2f) p.GrowthDamage = FarmMath.Clamp01(p.GrowthDamage + 0.002f * h);
                    // Nutrient consumption in proportion to growth.
                    float uptake = 0.00055f * h * crop.NutrientNeed;
                    p.Nitrogen = Math.Max(0, p.Nitrogen - uptake);
                    p.Phosphorus = Math.Max(0, p.Phosphorus - uptake * 0.6f);
                    p.Potassium = Math.Max(0, p.Potassium - uptake * 0.7f);
                    p.Weeds = FarmMath.Clamp01(p.Weeds);
                    p.GrowthHours = Math.Max(0, p.GrowthHours);
                    p.Stage = StageFor(crop, p.GrowthHours);
                }
                else if (p.Stage == CropStage.Seeded || p.Stage == CropStage.Harvested)
                {
                    p.Weeds = FarmMath.Clamp01(p.Weeds + 0.0015f * h);
                }
            }
        }

        /// <summary>
        /// Stages the for using the specified crop
        /// </summary>
        /// <param name="crop">The crop</param>
        /// <param name="hours">The hours</param>
        /// <returns>The crop stage</returns>
        public static CropStage StageFor(CropDef crop, float hours)
        {
            if (hours < crop.GerminationHours * 0.5f) return CropStage.Seeded;
            if (hours < crop.GerminationHours) return CropStage.Germinating;
            float p = (hours - crop.GerminationHours) / Math.Max(1f, crop.GrowthHours);
            if (p < 0.14f) return CropStage.Sprout;
            if (p < 0.32f) return CropStage.EarlyGrowth;
            if (p < 0.54f) return CropStage.MidGrowth;
            if (p < 0.78f) return CropStage.AdvancedGrowth;
            if (p < 0.98f) return CropStage.Mature;
            return CropStage.ReadyHarvest;
        }

        /// <summary>
        /// Yields the potential using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The float</returns>
        public static float YieldPotential(Parcel p)
        {
            CropDef crop = CropCatalog.Get(p.CropId);
            if (crop == null || p.CareHours < 0.1f) return 0;
            float avgMoisture = p.MoistureSumHours / Math.Max(1f, p.CareHours);
            float waterFit = 1f - Math.Min(0.55f, Math.Abs(avgMoisture - crop.WaterNeed) * 1.1f);
            float avgNutrient = p.NutrientSumHours / Math.Max(1f, p.CareHours);
            float nutrientFit = FarmMath.Clamp(0.55f + avgNutrient * 0.6f, 0.55f, 1.12f);
            float soil = FarmMath.Clamp(0.72f + p.SoilQuality * 0.42f, 0.65f, 1.18f);
            float weeds = 1f - p.Weeds * 0.32f;
            float pests = 1f - p.Pests * 0.42f;
            float disease = 1f - p.Disease * 0.48f;
            float compaction = 1f - p.Compaction * 0.22f;
            float weather = 1f - p.WeatherDamage * 0.82f;
            float damage = 1f - p.GrowthDamage * 0.62f;
            float rotation = 1f + p.RotationBonus;
            float structure = (p.Subsoiled ? 1.05f : 1f) * (p.Leveled ? 1.04f : 1f);
            float organic = p.Organic ? 1.06f : (p.ChemicalLoad > 0.35f ? 0.94f : 1f);
            float contamin = 1f - p.Contamination * 0.5f;
            float result = crop.BaseYield * p.Surface * waterFit * nutrientFit * soil * weeds * pests * disease * compaction * weather * damage * rotation * structure * organic * contamin;
            return Math.Max(0f, result);
        }

        /// <summary>
        /// Estimateds the yield using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The float</returns>
        public static float EstimatedYield(Parcel p) => IsGrowing(p) ? YieldPotential(p) * (0.85f + 0.15f * GrowthFraction(p)) : 0f;
        /// <summary>
        /// Growths the fraction using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The float</returns>
        public static float GrowthFraction(Parcel p)
        {
            CropDef c = CropCatalog.Get(p.CropId);
            if (c == null) return 0;
            return FarmMath.Clamp01(p.GrowthHours / Math.Max(1f, c.GerminationHours + c.GrowthHours));
        }

        /// <summary>
        /// Cans the harvest manually using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <param name="reason">The reason</param>
        /// <returns>The bool</returns>
        public static bool CanHarvestManually(Parcel p, out string reason)
        {
            reason = string.Empty;
            CropDef crop = CropCatalog.Get(p.CropId);
            if (crop == null || !p.ReadyToHarvest) { reason = "Crop is not ready to harvest."; return false; }
            if (crop.HarvestClass == CropHarvestClass.Grain || crop.HarvestClass == CropHarvestClass.Corn || crop.HarvestClass == CropHarvestClass.Potato || crop.HarvestClass == CropHarvestClass.Beet || crop.HarvestClass == CropHarvestClass.Cotton) { reason = "This crop requires a compatible harvester."; return false; }
            return true;
        }

        /// <summary>
        /// Harvesters the supports using the specified vehicle
        /// </summary>
        /// <param name="vehicle">The vehicle</param>
        /// <param name="crop">The crop</param>
        /// <returns>The bool</returns>
        public static bool HarvesterSupports(VehicleDef vehicle, CropDef crop)
        {
            return vehicle != null && crop != null && vehicle.Category == VehicleCategory.Harvester && vehicle.HarvestClass.HasValue && vehicle.HarvestClass.Value == crop.HarvestClass;
        }

        /// <summary>
        /// Harvests the w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        /// <param name="efficiency">The efficiency</param>
        /// <param name="quality">The quality</param>
        /// <param name="msg">The msg</param>
        /// <returns>The yield</returns>
        public static float Harvest(FarmWorld w, Parcel p, float efficiency, out float quality, out string msg)
        {
            quality = 1f; msg = string.Empty;
            if (p == null || !IsOwned(p)) { msg = "You do not own this parcel."; return 0; }
            CropDef crop = CropCatalog.Get(p.CropId);
            if (crop == null || !p.ReadyToHarvest) { msg = "Crop is not ready to harvest."; return 0; }
            float eff = FarmMath.Clamp(efficiency, 0.25f, 1f);
            float yield = YieldPotential(p) * eff;
            quality = FarmMath.Clamp(0.38f + p.SoilQuality * 0.25f + (1f - p.Disease) * 0.16f + (1f - p.Pests) * 0.08f + (1f - p.WeatherDamage) * 0.08f + (p.Organic ? 0.08f : 0f) - p.Contamination * 0.3f - p.ChemicalLoad * 0.05f, 0.35f, 1f);
            p.HarvestedYield = yield; p.HarvestedQuality = quality; p.LastYield = yield; p.TotalProduced += yield;
            p.RotationHistory.Add(p.CropId);
            if (p.RotationHistory.Count > 6) p.RotationHistory.RemoveAt(0);
            // Legumes fix nitrogen; other crops deplete soil nutrients.
            if (crop.Id == "soybean" || crop.Id == "barley" || crop.Id == "oats") p.Nitrogen = FarmMath.Clamp01(p.Nitrogen + 0.10f);
            else p.Nitrogen = Math.Max(0, p.Nitrogen - 0.08f);
            p.Phosphorus = Math.Max(0, p.Phosphorus - 0.04f); p.Potassium = Math.Max(0, p.Potassium - 0.05f);
            p.OrganicMatter = FarmMath.Clamp01(p.OrganicMatter - 0.015f);
            p.Stage = CropStage.Harvested; p.CropId = string.Empty; p.GrowthHours = 0; p.Coverage = 0; p.WorkProgress = 0;
            p.Weeds = Math.Max(0, p.Weeds * 0.85f); p.WeatherDamage = 0; p.GrowthDamage = 0; p.WaterStress = 0; p.ExcessWater = 0;
            w.TotalHarvestedUnits += (int)Math.Round(yield);
            msg = "Harvested " + crop.Name + " from " + p.Name + ": " + yield.ToString("0") + " units (quality " + Math.Round(quality * 100) + "%).";
            w.Emit(FarmEventType.Harvest, msg, yield, p.X * FarmConstants.TileSize, p.Y * FarmConstants.TileSize);
            return yield;
        }

        /// <summary>
        /// Harvests the manually using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="p">The </param>
        /// <param name="quality">The quality</param>
        /// <param name="msg">The msg</param>
        /// <returns>The float</returns>
        public static float HarvestManually(FarmWorld w, Parcel p, out float quality, out string msg)
        {
            if (!CanHarvestManually(p, out msg)) { quality = 1f; return 0; }
            return Harvest(w, p, 0.82f, out quality, out msg);
        }
    }
}
