// --------------------------------------------------------------------------
//  File:AnimalSystem.cs
//  Alis: FARMING SIMULATOR - livestock welfare, feeding, water, health, housing capacity, production and breeding
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.FarmingSimulator
{
    /// <summary>
    /// The animal system class
    /// </summary>
    public static class AnimalSystem
    {
        /// <summary>
        /// Creates the animal using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="species">The species</param>
        /// <param name="name">The name</param>
        /// <param name="female">The female</param>
        /// <param name="ageDays">The age days</param>
        /// <returns>The </returns>
        public static Animal CreateAnimal(FarmWorld w, AnimalSpecies species, string name = null, bool female = true, float ageDays = -1f)
        {
            AnimalDef d = AnimalCatalog.Get(species);
            float age = ageDays >= 0 ? ageDays : d.MaturityDays + 30f;
            Animal a = new Animal
            {
                Id = w.NextId(), Species = species, Name = name ?? (d.Name + " " + w.NextId()), Breed = d.Breed,
                AgeDays = age, WeightKg = age >= d.MaturityDays ? 400f * (species == AnimalSpecies.Chicken ? 0.01f : species == AnimalSpecies.Sheep ? 0.2f : 0.7f) : 80f,
                Health = 0.9f, Hunger = 0.2f, Thirst = 0.2f, Happiness = 0.75f, Female = female, Value = d.SalePrice * (age >= d.MaturityDays ? 1f : 0.55f),
                LactationHours = female && age >= d.MaturityDays && (species == AnimalSpecies.Cow || species == AnimalSpecies.Goat) ? 240f : 0f
            };
            return a;
        }

        /// <summary>
        /// Housings the capacity using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="species">The species</param>
        /// <param name="used">The used</param>
        /// <returns>The cap</returns>
        public static int HousingCapacity(FarmWorld w, AnimalSpecies species, out int used)
        {
            AnimalDef ad = AnimalCatalog.Get(species);
            int cap = 0;
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                BuildingInstance b = w.Buildings[i];
                if (!b.Completed) continue;
                BuildingDef bd = BuildingCatalog.Get(b.Type);
                if (bd.HousesSpecies == species) cap += bd.AnimalCapacity * Math.Max(1, b.Level);
            }
            used = w.Animals.Count(a => a.Species == species);
            return cap;
        }

        /// <summary>
        /// Cans the add animal using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="species">The species</param>
        /// <param name="reason">The reason</param>
        /// <returns>The bool</returns>
        public static bool CanAddAnimal(FarmWorld w, AnimalSpecies species, out string reason)
        {
            int cap = HousingCapacity(w, species, out int used);
            if (used >= cap) { reason = "No free capacity for " + AnimalCatalog.Get(species).Name + " (" + used + "/" + cap + "). Build or upgrade suitable housing."; return false; }
            reason = string.Empty; return true;
        }

        /// <summary>
        /// Buys the animal using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="species">The species</param>
        /// <param name="animal">The animal</param>
        /// <param name="msg">The msg</param>
        /// <param name="female">The female</param>
        /// <returns>The bool</returns>
        public static bool BuyAnimal(FarmWorld w, AnimalSpecies species, out Animal animal, out string msg, bool female = true)
        {
            animal = null; msg = string.Empty;
            if (w.Mode != FarmMode.Sandbox && !CanAddAnimal(w, species, out msg)) return false;
            if (w.Mode == FarmMode.Sandbox || CanAddAnimal(w, species, out _))
            {
                AnimalDef d = AnimalCatalog.Get(species);
                double price = d.BuyPrice * (w.Mode == FarmMode.Realistic ? 1.1 : 1.0);
                if (w.Money < price) { msg = "Not enough money to buy a " + d.Name + " (" + price.ToString("0") + ")."; return false; }
                animal = CreateAnimal(w, species, null, female);
                w.Animals.Add(animal);
                EconomySystem.Pay(w, price, "Livestock", "Purchased " + d.Name + " " + animal.Name);
                msg = "Bought " + animal.Name + " for " + price.ToString("0") + ".";
                w.Emit(FarmEventType.Purchase, msg, price);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Sells the animal using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="animal">The animal</param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool SellAnimal(FarmWorld w, Animal animal, out string msg)
        {
            msg = string.Empty;
            if (animal == null || !w.Animals.Contains(animal)) { msg = "Animal not found."; return false; }
            double price = animal.Value * (0.55 + 0.45 * animal.Health) * (animal.IsAdult ? 1f : 0.55f);
            w.Animals.Remove(animal);
            EconomySystem.Receive(w, price, "Livestock", "Sold " + animal.Name + " for " + price.ToString("0"));
            msg = "Sold " + animal.Name + " for " + price.ToString("0") + ".";
            w.Emit(FarmEventType.Sell, msg, price);
            return true;
        }

        /// <summary>
        /// Feeds the all using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool FeedAll(FarmWorld w, out string msg)
        {
            msg = string.Empty;
            int fed = 0;
            for (int i = 0; i < w.Animals.Count; i++)
            {
                Animal a = w.Animals[i];
                AnimalDef d = AnimalCatalog.Get(a.Species);
                double need = d.FeedPerDayKg * (a.IsAdult ? 1f : 0.55f) * Math.Max(0.4f, 1.15f - a.Hunger * 0.7f);
                string[] candidates = { d.PreferredFeed, "animal_feed", "hay", "corn", "wheat", "straw" };
                double got = 0;
                foreach (string feed in candidates)
                {
                    if (string.IsNullOrEmpty(feed)) continue;
                    double remain = need - got; if (remain <= 0.01) break;
                    double taken = StorageHelper.TakeFromFarm(w, feed, remain);
                    if (taken > 0)
                    {
                        ProductDef pd = ProductCatalog.Get(feed);
                        double value = pd != null ? Math.Max(0.3, pd.FeedValue) : 0.7;
                        got += taken * value * (feed == d.PreferredFeed ? 1.15 : 1.0);
                    }
                }
                if (got > 0.01)
                {
                    double coverage = Math.Min(1.0, got / Math.Max(0.5, need));
                    a.Hunger = FarmMath.Clamp01((float)(a.Hunger - coverage * 0.85));
                    a.Happiness = FarmMath.Clamp01(a.Happiness + 0.03f);
                    fed++;
                }
            }
            msg = fed > 0 ? "Fed " + fed + " animals." : "No suitable feed available in storage.";
            if (fed > 0) w.Emit(FarmEventType.Animal, msg, fed);
            return fed > 0;
        }

        /// <summary>
        /// Waters the all using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool WaterAll(FarmWorld w, out string msg)
        {
            double totalNeed = 0; for (int i = 0; i < w.Animals.Count; i++) totalNeed += AnimalCatalog.Get(w.Animals[i].Species).WaterPerDayL * (w.Animals[i].IsAdult ? 1 : 0.5);
            if (totalNeed <= 0 || w.WaterReserve <= 0.01) { msg = "No water available for livestock."; return false; }
            double used = Math.Min(totalNeed, w.WaterReserve); w.WaterReserve -= used; double coverage = used / totalNeed;
            for (int i = 0; i < w.Animals.Count; i++) { Animal a = w.Animals[i]; a.Thirst = FarmMath.Clamp01((float)(a.Thirst - coverage * 0.85)); if (coverage > 0.6) a.Happiness = FarmMath.Clamp01(a.Happiness + 0.02f); }
            msg = "Watered animals using " + used.ToString("0") + " L.";
            w.Emit(FarmEventType.Animal, msg, used);
            return true;
        }

        /// <summary>
        /// Cleans the all using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="msg">The msg</param>
        /// <returns>The bool</returns>
        public static bool CleanAll(FarmWorld w, out string msg)
        {
            double cost = 0; int cleaned = 0;
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                BuildingInstance b = w.Buildings[i];
                if (!b.Completed) continue;
                BuildingDef d = BuildingCatalog.Get(b.Type);
                if (d.AnimalCapacity <= 0) continue;
                if (b.Cleanliness < 0.99f) { cost += 35; b.Cleanliness = 1f; cleaned++; }
            }
            if (cleaned == 0) { msg = "Animal facilities are already clean."; return true; }
            if (w.Money < cost) { msg = "Not enough money for cleaning supplies."; return false; }
            EconomySystem.Pay(w, cost, "Animal care", "Cleaned livestock facilities");
            for (int i = 0; i < w.Animals.Count; i++) w.Animals[i].Happiness = FarmMath.Clamp01(w.Animals[i].Happiness + 0.05f);
            msg = "Cleaned " + cleaned + " livestock facilities.";
            w.Emit(FarmEventType.Animal, msg, cost);
            return true;
        }

        /// <summary>
        /// Updates the hourly using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="hours">The hours</param>
        public static void UpdateHourly(FarmWorld w, double hours)
        {
            float h = (float)hours;
            if (h <= 0) return;
            // Facility hygiene slowly declines.
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                BuildingInstance b = w.Buildings[i]; BuildingDef d = BuildingCatalog.Get(b.Type);
                if (!b.Completed || d.AnimalCapacity <= 0) continue;
                b.Cleanliness = Math.Max(0.05f, b.Cleanliness - 0.00045f * h);
            }
            for (int i = w.Animals.Count - 1; i >= 0; i--)
            {
                Animal a = w.Animals[i];
                AnimalDef d = AnimalCatalog.Get(a.Species);
                float feedRate = 0.00055f * h;
                float waterRate = 0.0007f * h;
                a.Hunger = FarmMath.Clamp01(a.Hunger + feedRate);
                a.Thirst = FarmMath.Clamp01(a.Thirst + waterRate);
                // automatic drinking from reserve if thirsty and water available
                if (a.Thirst > 0.55f && w.WaterReserve > 0.1)
                {
                    double sip = Math.Min(w.WaterReserve, d.WaterPerDayL * 0.05f * h);
                    w.WaterReserve -= sip; a.Thirst = FarmMath.Clamp01(a.Thirst - (float)(sip / Math.Max(1.0, d.WaterPerDayL)) * 0.45f);
                }
                float cleanliness = HousingCleanliness(w, a.Species);
                float welfare = 1f;
                if (a.Hunger > 0.78f) welfare -= 0.55f;
                if (a.Thirst > 0.78f) welfare -= 0.55f;
                if (cleanliness < 0.45f) welfare -= (0.45f - cleanliness) * 1.2f;
                if (w.Weather.FrostRisk > 0f && w.Weather.TemperatureC < 0f && cleanliness < 0.7f) welfare -= 0.2f;
                if (!a.IsAdult) welfare += 0.1f;
                if (welfare < 0.95f)
                {
                    float harm = (1f - Math.Max(0f, welfare)) * 0.006f * h;
                    a.Health = FarmMath.Clamp01(a.Health - harm);
                    a.Happiness = FarmMath.Clamp01(a.Happiness - harm * 0.7f);
                    a.Sickness = FarmMath.Clamp01(a.Sickness + (cleanliness < 0.4f ? 0.004f : 0.0012f) * h);
                }
                else
                {
                    a.Health = Math.Min(1f, a.Health + 0.0005f * h);
                    a.Sickness = Math.Max(0f, a.Sickness - 0.0008f * h);
                    a.Happiness = FarmMath.Clamp01(a.Happiness + 0.0006f * h);
                }
                if (a.Sickness > 0.6f) a.Health = Math.Max(0f, a.Health - 0.002f * h);
                if (a.Pregnant)
                {
                    a.PregnancyHours -= h;
                    if (a.PregnancyHours <= 0f) GiveBirth(w, a);
                }
                if (a.LactationHours > 0f) a.LactationHours = Math.Max(0f, a.LactationHours - h);
                if (a.Health <= 0f)
                {
                    w.Emit(FarmEventType.Animal, a.Name + " died from poor welfare or illness.", 0, 0, 0);
                    w.Animals.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Housings the cleanliness using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="species">The species</param>
        /// <returns>The min</returns>
        private static float HousingCleanliness(FarmWorld w, AnimalSpecies species)
        {
            BuildingDef def = BuildingCatalog.Get(AnimalCatalog.Get(species).Housing);
            float min = 1f;
            for (int i = 0; i < w.Buildings.Count; i++)
            {
                BuildingInstance b = w.Buildings[i];
                if (b.Completed && BuildingCatalog.Get(b.Type).HousesSpecies == species) min = Math.Min(min, b.Cleanliness);
            }
            return min;
        }

        /// <summary>
        /// Updates the daily using the specified w
        /// </summary>
        /// <param name="w">The </param>
        public static void UpdateDaily(FarmWorld w)
        {
            // Aging, pregnancy progress at day granularity and daily production.
            for (int i = 0; i < w.Animals.Count; i++)
            {
                Animal a = w.Animals[i]; AnimalDef d = AnimalCatalog.Get(a.Species);
                a.AgeDays += 1f;
                if (!a.IsAdult) { a.WeightKg *= 1.006f; a.Value = d.SalePrice * Math.Min(1f, 0.55f + 0.45f * a.AgeDays / Math.Max(1, d.MaturityDays)); }
                else a.Value = d.SalePrice * (0.55f + 0.45f * a.Health) * (0.7f + 0.3f * a.Happiness);
            }
            ProduceDaily(w);
            TryBreeding(w);
        }

        /// <summary>
        /// Produces the daily using the specified w
        /// </summary>
        /// <param name="w">The </param>
        public static void ProduceDaily(FarmWorld w)
        {
            for (int i = 0; i < w.Animals.Count; i++)
            {
                Animal a = w.Animals[i]; AnimalDef d = AnimalCatalog.Get(a.Species);
                a.ProducedToday = false;
                if (!a.IsAdult || a.Health < 0.35f || a.Hunger > 0.88f || a.Thirst > 0.88f) continue;
                if (string.IsNullOrEmpty(d.ProductId) || d.ProductPerDay <= 0f) continue;
                if ((a.Species == AnimalSpecies.Cow || a.Species == AnimalSpecies.Goat) && a.LactationHours <= 0f) continue;
                if (a.Species != AnimalSpecies.Chicken && !a.Female) continue;
                if (a.Pregnant && a.Species != AnimalSpecies.Chicken) continue;
                double units = d.ProductPerDay * (0.45f + 0.55f * a.Health) * (0.55f + 0.45f * a.Happiness) * (a.Species == AnimalSpecies.Chicken ? 0.85f : 1f);
                ProductDef pd = ProductCatalog.Get(d.ProductId);
                double stored = StorageHelper.AddToFarm(w, d.ProductId, units, pd != null && pd.StoredInCold);
                if (stored > 0.01)
                {
                    a.ProducedToday = true; a.DaysSinceProduct = 0; a.LastProductId = d.ProductId;
                    w.Emit(FarmEventType.Product, a.Name + " produced " + stored.ToString("0.0") + " " + (pd?.Name ?? d.ProductId) + ".", stored, 0, 0);
                }
                else w.Emit(FarmEventType.Error, "Storage full: could not store " + d.ProductId + " from " + a.Name + ".");
            }
        }

        /// <summary>
        /// Tries the breeding using the specified w
        /// </summary>
        /// <param name="w">The </param>
        public static void TryBreeding(FarmWorld w)
        {
            for (int i = 0; i < w.Animals.Count; i++)
            {
                Animal f = w.Animals[i];
                if (!f.Female || f.Pregnant || !f.IsAdult || f.Health < 0.65f || f.Hunger > 0.75f || f.Thirst > 0.75f) continue;
                AnimalDef d = AnimalCatalog.Get(f.Species);
                if (f.AgeDays > d.LifespanDays * 0.8f) continue;
                Animal male = w.Animals.FirstOrDefault(m => m != f && m.Species == f.Species && !m.Female && m.IsAdult && m.Health >= 0.65f);
                if (male == null) continue;
                int cap = HousingCapacity(w, f.Species, out int used);
                if (used + 1 > cap) { continue; } // no space, no breeding
                if (w.Mode == FarmMode.Realistic && w.Money < 60) continue;
                double chance = 0.45 * (0.5f + 0.5f * f.Happiness) * (0.5f + 0.5f * male.Health);
                if (f.Species == AnimalSpecies.Chicken) chance = 0.65;
                if (FarmRng.NextDouble(w) > chance) continue;
                f.Pregnant = true; f.PregnancyHours = d.GestationHours; f.LactationHours = 0f;
                w.Emit(FarmEventType.Animal, f.Name + " is pregnant (" + d.GestationHours.ToString("0") + "h gestation).", 0, 0, 0);
                break; // limit daily pregnancies
            }
        }

        /// <summary>
        /// Gives the birth using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <param name="mother">The mother</param>
        private static void GiveBirth(FarmWorld w, Animal mother)
        {
            AnimalDef d = AnimalCatalog.Get(mother.Species);
            mother.Pregnant = false; mother.PregnancyHours = 0f;
            int cap = HousingCapacity(w, mother.Species, out int used);
            if (used >= cap)
            {
                mother.Health = FarmMath.Clamp01(mother.Health - 0.12f); mother.Happiness = FarmMath.Clamp01(mother.Happiness - 0.15f);
                w.Emit(FarmEventType.Error, "No space for " + mother.Name + "'s offspring; both suffered stress.");
                return;
            }
            bool female = FarmRng.NextDouble(w) < 0.5;
            Animal baby = CreateAnimal(w, mother.Species, d.Name + " Calf " + w.NextId(), female, 0f);
            baby.Health = 0.8f; baby.Value = d.SalePrice * 0.45f; baby.WeightKg = mother.WeightKg * 0.09f; baby.LactationHours = 0f;
            w.Animals.Add(baby);
            if (mother.Species == AnimalSpecies.Cow || mother.Species == AnimalSpecies.Goat) mother.LactationHours = 720f;
            mother.Happiness = FarmMath.Clamp01(mother.Happiness + 0.05f);
            EconomySystem.Pay(w, 45, "Animal care", "Birth care for " + mother.Name);
            w.Emit(FarmEventType.Animal, mother.Name + " gave birth to " + baby.Name + ".", 1);
        }

        /// <summary>
        /// Totals the daily production potential using the specified w
        /// </summary>
        /// <param name="w">The </param>
        /// <returns>The total</returns>
        public static float TotalDailyProductionPotential(FarmWorld w)
        {
            float total = 0;
            for (int i = 0; i < w.Animals.Count; i++)
            {
                Animal a = w.Animals[i]; AnimalDef d = AnimalCatalog.Get(a.Species);
                if (!a.IsAdult) continue;
                total += d.ProductPerDay * a.Health * a.Happiness;
            }
            return total;
        }
    }
}
