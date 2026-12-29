using System;
using System.Collections.Generic;
using Alis.Sample.ProjectZ;

namespace Alis.Sample.ProjectZ.Tests
{
    internal static class TestSupport
    {
        public const float Ts = ProjectZConstants.TileSize;

        public static ProjectZGameOptions QuietOptions(Action<ProjectZGameOptions> configure = null)
        {
            ProjectZGameOptions o = new ProjectZGameOptions
            {
                PlayerName = "Tester", Profession = ProfessionType.Unemployed, Mode = GameMode.Sandbox,
                UseCustomSeed = true, Seed = 424242UL, TimeMinutesPerSecond = 1f, InfectionEnabled = true,
                InfectionChanceScale = 1f, LootAbundance = 1.25f, ZombiePopulationMultiplier = 0f,
                NeedRateScale = 1f, ZombieDamageScale = 1f, DayNightEnabled = true, WeatherEnabled = true,
                EventsEnabled = false, HordesEnabled = false, ManualSaveAllowed = true, AllowNewCharacterAfterDeath = true
            };
            configure?.Invoke(o);
            return o;
        }

        public static ProjectZGame NewCityGame(Action<ProjectZGameOptions> configure = null)
        {
            return ProjectZGame.CreateNew(QuietOptions(configure));
        }

        public static WorldState FlatWorld(bool withPlayer = true, float startTileX = 40f, float startTileY = 40f)
        {
            WorldState w = new WorldState
            {
                Seed = 77UL, Rng = new Rng(77UL), WorldName = "Test Flat", Width = ProjectZConstants.WorldSize, Height = ProjectZConstants.WorldSize,
                Tiles = new Tile[ProjectZConstants.WorldSize * ProjectZConstants.WorldSize], Rules = new ProjectZRules { Mode = GameMode.Sandbox, EventsEnabled = false, HordesEnabled = false, ZombieDamageScale = 1f, NeedRateScale = 1f },
                Time = new WorldTimeState { TotalHours = 10.0 }, Weather = new WeatherState(), Radio = new RadioState(), Utilities = new UtilitiesState()
            };
            for (int i = 0; i < w.Tiles.Length; i++) w.Tiles[i] = new Tile { Kind = TileKind.Grass, BuildingId = -1, RoomId = -1 };
            WeatherSystem.Initialize(w);
            UtilitiesSystem.Initialize(w);
            w.Utilities.ScheduledPowerOutHours = 100000f; w.Utilities.ScheduledWaterOutHours = 100000f;
            if (withPlayer)
            {
                CharacterState p = CharacterFactory.Create("Tester", ProfessionType.Unemployed, new List<TraitType>(), true);
                p.X = Px(startTileX); p.Y = Px(startTileY);
                w.Player = p;
            }
            w.LastProcessedHourIndex = (float)Math.Floor(w.Time.TotalHours);
            return w;
        }

        public static float Px(float tile) => (tile + 0.5f) * Ts;

        public static Tile SetTile(WorldState w, int x, int y, TileKind kind, PropKind prop = PropKind.None)
        {
            Tile t = w.TileAt(x, y);
            t.Kind = kind; t.Prop = prop; t.BuildingId = -1; t.RoomId = -1;
            return t;
        }

        public static void FillFloor(WorldState w, int x0, int y0, int width, int height)
        {
            for (int y = y0; y < y0 + height; y++)
                for (int x = x0; x < x0 + width; x++)
                    w.TileAt(x, y).Kind = TileKind.Floor;
        }

        public static WorldContainer AddContainer(WorldState w, int tileX, int tileY, ContainerKind kind, params string[] items)
        {
            Tile t = w.TileAt(tileX, tileY);
            t.Kind = TileKind.Furniture;
            switch (kind)
            {
                case ContainerKind.Fridge: t.Prop = PropKind.Fridge; break;
                case ContainerKind.Wardrobe: t.Prop = PropKind.Wardrobe; break;
                case ContainerKind.Drawer: t.Prop = PropKind.Drawer; break;
                case ContainerKind.Shelf: t.Prop = PropKind.Shelf; break;
                case ContainerKind.Crate: t.Prop = PropKind.Crate; break;
                case ContainerKind.Locker: t.Prop = PropKind.Locker; break;
                default: t.Prop = PropKind.Counter; break;
            }
            WorldContainer c = new WorldContainer { Id = w.NextId(), TileX = tileX, TileY = tileY, Kind = kind, Name = kind.ToString(), Searched = false, CapacityKg = 40f };
            if (items != null) for (int i = 0; i < items.Length; i++) InventorySystem.AddItems(c.Items, items[i], 1);
            w.Containers.Add(c); t.ContainerId = c.Id;
            return c;
        }

        public static Zombie AddZombie(WorldState w, float tileX, float tileY, ZombieType type = ZombieType.Standard)
        {
            Zombie z = ZombieSystem.CreateZombie(w, type, Px(tileX), Px(tileY));
            z.State = ZombieState.Idle; z.IdleTimer = 99f; z.PerceptionTimer = 0f;
            w.Zombies.Add(z);
            return z;
        }

        public static void EquipWeapon(CharacterState c, string itemId, float condition = 1f, int ammo = -1)
        {
            c.Equipment.Weapon = InventorySystem.MakeStack(itemId, 1, condition);
            if (ammo >= 0) c.Equipment.Weapon.AmmoInMag = ammo;
        }

        public static void SetSkill(CharacterState c, SkillType skill, int level) => SkillSystem.SetLevel(c, skill, level);

        public static void ResetCooldowns(CharacterState c)
        {
            c.AttackCooldown = 0f; c.ActionCooldown = 0f;
            c.Survival.Stamina = SurvivalSystem.MaxStamina(c);
        }

        public static void Give(CharacterState c, string itemId, int quantity = 1)
        {
            InventorySystem.AddItems(c.Inventory, itemId, quantity);
        }

        public static int TotalItemsInContainer(WorldContainer c)
        {
            int n = 0; if (c?.Items == null) return 0;
            for (int i = 0; i < c.Items.Count; i++) n += c.Items[i].Quantity;
            return n;
        }

        public static int CountBleedingInjuries(CharacterState c)
        {
            int n = 0;
            for (int p = 0; p < c.Body.Count; p++)
                for (int i = 0; i < c.Body[p].Injuries.Count; i++)
                    if (c.Body[p].Injuries[i].BleedingRate > 0f && !c.Body[p].Injuries[i].Bandaged && !c.Body[p].Injuries[i].Sutured) n++;
            return n;
        }
    }
}
