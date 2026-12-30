// --------------------------------------------------------------------------
//  File:RogueGame.cs
//  Alis: Rogue sample - complete deterministic roguelike simulation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Graphic.Ui;

namespace Alis.Sample.Rogue
{
    /// <summary>
    ///     Deterministic top-down roguelike: procedural rooms and corridors, four themed floors,
    ///     multiple enemy archetypes, boss, relic pickups, supply chests, drops, active abilities,
    ///     level-up upgrades, equipment slots and inventory, plus localized menus.
    /// </summary>
    public sealed class RogueGame
    {
        /// <summary>Logical design width.</summary>
        public const float DesignWidth = 1280f;

        /// <summary>Logical design height.</summary>
        public const float DesignHeight = 720f;

        /// <summary>Grid width in tiles.</summary>
        public const int GridWidth = 22;

        /// <summary>Grid height in tiles.</summary>
        public const int GridHeight = 12;

        /// <summary>Tile size in logical pixels.</summary>
        public const float TileSize = 48f;

        /// <summary>Board left offset.</summary>
        public const float BoardX = 24f;

        /// <summary>Board top offset.</summary>
        public const float BoardY = 72f;

        /// <summary>Final floor that completes the run.</summary>
        public const int FinalLevel = 4;

        /// <summary>Player collision radius.</summary>
        public const float PlayerRadius = 17f;

        /// <summary>Base player movement speed.</summary>
        public const float PlayerSpeed = 255f;

        /// <summary>Equipment backpack capacity.</summary>
        public const int BackpackCapacity = 9;

        /// <summary>Base max health at level 1.</summary>
        public const int BaseMaxHealth = 10;

        /// <summary>Base attack at level 1.</summary>
        public const int BaseAttack = 3;

        /// <summary>Base max energy.</summary>
        public const int BaseMaxEnergy = 100;

        /// <summary>Base critical chance percentage.</summary>
        public const int BaseCritChance = 5;

        /// <summary>Base energy regeneration per second.</summary>
        public const float BaseEnergyRegen = 6f;

        /// <summary>
        /// The grid height
        /// </summary>
        private readonly bool[,] _walls = new bool[GridWidth, GridHeight];
        /// <summary>
        /// The rogue room
        /// </summary>
        private readonly List<RogueRoom> _rooms = new List<RogueRoom>();
        /// <summary>
        /// The rogue treasure
        /// </summary>
        private readonly List<RogueTreasure> _treasures = new List<RogueTreasure>();
        /// <summary>
        /// The rogue enemy
        /// </summary>
        private readonly List<RogueEnemy> _enemies = new List<RogueEnemy>();
        /// <summary>
        /// The rogue chest
        /// </summary>
        private readonly List<RogueChest> _chests = new List<RogueChest>();
        /// <summary>
        /// The rogue drop
        /// </summary>
        private readonly List<RogueDrop> _drops = new List<RogueDrop>();
        /// <summary>
        /// The rogue projectile
        /// </summary>
        private readonly List<RogueProjectile> _projectiles = new List<RogueProjectile>();
        /// <summary>
        /// The rogue effect
        /// </summary>
        private readonly List<RogueEffect> _effects = new List<RogueEffect>();
        /// <summary>
        /// The rogue floating text
        /// </summary>
        private readonly List<RogueFloatingText> _floatingTexts = new List<RogueFloatingText>();
        /// <summary>
        /// The rogue item
        /// </summary>
        private readonly List<RogueItem> _backpack = new List<RogueItem>();
        /// <summary>
        /// The rogue item
        /// </summary>
        private readonly Dictionary<EquipmentSlot, RogueItem> _equipped = new Dictionary<EquipmentSlot, RogueItem>();
        /// <summary>
        /// The rogue upgrade def
        /// </summary>
        private readonly List<RogueUpgradeDef> _upgrades = new List<RogueUpgradeDef>();
        /// <summary>
        /// The ordinal
        /// </summary>
        private readonly Dictionary<string, int> _upgradeCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        /// <summary>
        /// The rogue upgrade def
        /// </summary>
        private readonly List<RogueUpgradeDef> _upgradeChoices = new List<RogueUpgradeDef>();
        /// <summary>
        /// The rogue inventory entry
        /// </summary>
        private readonly List<RogueInventoryEntry> _inventoryEntries = new List<RogueInventoryEntry>();
        /// <summary>
        /// The ability cooldowns
        /// </summary>
        private readonly float[] _abilityCooldowns = new float[3];
        /// <summary>
        /// The run seed
        /// </summary>
        private const uint RunSeed = 0x20C0E026u;
        /// <summary>
        /// The floor random
        /// </summary>
        private RogueRandom _floorRandom;
        /// <summary>
        /// The combat random
        /// </summary>
        private RogueRandom _combatRandom;
        /// <summary>
        /// The choice random
        /// </summary>
        private RogueRandom _choiceRandom;
        /// <summary>
        /// The attack timer
        /// </summary>
        private float _attackTimer;
        /// <summary>
        /// The attack cooldown
        /// </summary>
        private float _attackCooldown;
        /// <summary>
        /// The damage cooldown
        /// </summary>
        private float _damageCooldown;
        /// <summary>
        /// The invulnerable
        /// </summary>
        private float _invulnerable;
        /// <summary>
        /// The elapsed
        /// </summary>
        private float _elapsed;
        /// <summary>
        /// The exit
        /// </summary>
        private float _exitX;
        /// <summary>
        /// The exit
        /// </summary>
        private float _exitY;
        /// <summary>
        /// The exit open
        /// </summary>
        private bool _exitOpen;
        /// <summary>
        /// The energy regen carry
        /// </summary>
        private float _energyRegenCarry;
        /// <summary>
        /// The pending level ups
        /// </summary>
        private int _pendingLevelUps;
        /// <summary>
        /// The level up selection
        /// </summary>
        private int _levelUpSelection;
        /// <summary>
        /// The playing
        /// </summary>
        private RogueScreen _inventoryReturnScreen = RogueScreen.Playing;
        /// <summary>
        /// The menu
        /// </summary>
        private RogueScreen _helpReturnScreen = RogueScreen.Menu;
        /// <summary>
        /// The empty
        /// </summary>
        private string _notificationKey = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        private object[] _notificationArgs = Array.Empty<object>();
        /// <summary>
        /// The notification timer
        /// </summary>
        private float _notificationTimer;
        /// <summary>
        /// The event serial
        /// </summary>
        private int _eventSerial;

        /// <summary>Initializes the game in the main menu.</summary>
        public RogueGame()
        {
            MainMenu = new UiMenu();
            PauseMenu = new UiMenu();
            GameOverMenu = new UiMenu();
            VictoryMenu = new UiMenu();
            InventoryMenu = new UiMenu();
            RebuildMenus();
            Screen = RogueScreen.Menu;
            RecalculateStats(false);
            Health = MaxHealth;
            Energy = MaxEnergy;
            BuildFloor(1);
            RebuildInventoryMenu();
        }

        /// <summary>Gets the current screen.</summary>
        public RogueScreen Screen { get; private set; }

        /// <summary>Gets the main menu.</summary>
        public UiMenu MainMenu { get; }

        /// <summary>Gets the pause menu.</summary>
        public UiMenu PauseMenu { get; }

        /// <summary>Gets the game-over menu.</summary>
        public UiMenu GameOverMenu { get; }

        /// <summary>Gets the victory menu.</summary>
        public UiMenu VictoryMenu { get; }

        /// <summary>Gets the inventory selection menu.</summary>
        public UiMenu InventoryMenu { get; }

        /// <summary>Gets player center X.</summary>
        public float PlayerX { get; private set; }

        /// <summary>Gets player center Y.</summary>
        public float PlayerY { get; private set; }

        /// <summary>Gets player facing X.</summary>
        public float FacingX { get; private set; } = 1f;

        /// <summary>Gets player facing Y.</summary>
        public float FacingY { get; private set; }

        /// <summary>Gets the cardinal facing direction used for sprite rows.</summary>
        public RogueDirection FacingDirection { get; private set; } = RogueDirection.Right;

        /// <summary>Gets whether the player moved during the last update.</summary>
        public bool IsMoving { get; private set; }

        /// <summary>Gets current floor number.</summary>
        public int Level { get; private set; } = 1;

        /// <summary>Gets the hero level shown in the HUD.</summary>
        public int HeroLevel { get; private set; } = 1;

        /// <summary>Gets remaining health.</summary>
        public int Health { get; private set; }

        /// <summary>Gets maximum health including upgrades and equipment.</summary>
        public int MaxHealth { get; private set; }

        /// <summary>Gets total attack power.</summary>
        public int AttackPower { get; private set; }

        /// <summary>Gets total defense.</summary>
        public int Defense { get; private set; }

        /// <summary>Gets movement speed in pixels per second.</summary>
        public float MoveSpeed { get; private set; } = PlayerSpeed;

        /// <summary>Gets maximum energy.</summary>
        public int MaxEnergy { get; private set; }

        /// <summary>Gets current energy.</summary>
        public int Energy { get; private set; }

        /// <summary>Gets critical hit chance percentage.</summary>
        public int CritChance { get; private set; }

        /// <summary>Gets lifesteal percentage.</summary>
        public int LifestealPercent { get; private set; }

        /// <summary>Gets ability damage bonus percentage.</summary>
        public int AbilityPowerPercent { get; private set; }

        /// <summary>Gets cooldown reduction percentage.</summary>
        public int CooldownReductionPercent { get; private set; }

        /// <summary>Gets ability area bonus percentage.</summary>
        public int AreaPercent { get; private set; }

        /// <summary>Gets gold gain bonus percentage.</summary>
        public int GoldBonusPercent { get; private set; }

        /// <summary>Gets potion healing amount.</summary>
        public int PotionPower { get; private set; }

        /// <summary>Gets energy regeneration bonus percentage.</summary>
        public int EnergyRegenBonusPercent { get; private set; }

        /// <summary>Gets remaining healing potions.</summary>
        public int Potions { get; private set; } = 2;

        /// <summary>Gets current gold.</summary>
        public int Gold { get; private set; }

        /// <summary>Gets current experience towards the next hero level.</summary>
        public int Experience { get; private set; }

        /// <summary>Gets experience required for the next hero level.</summary>
        public int NextLevelXp => 20 + (HeroLevel - 1) * 15;

        /// <summary>Gets current score.</summary>
        public int Score { get; private set; }

        /// <summary>Gets best score this session.</summary>
        public int BestScore { get; private set; }

        /// <summary>Gets enemies defeated during the current run.</summary>
        public int Kills { get; private set; }

        /// <summary>Gets elapsed seconds on the current floor.</summary>
        public float Elapsed => _elapsed;

        /// <summary>Gets the latest gameplay event.</summary>
        public RogueEvent LastEvent { get; private set; }

        /// <summary>Gets the world X coordinate of the last event.</summary>
        public float LastEventX { get; private set; }

        /// <summary>Gets the world Y coordinate of the last event.</summary>
        public float LastEventY { get; private set; }

        /// <summary>Gets whether the last event killed its target or ended the run.</summary>
        public bool LastEventKill { get; private set; }

        /// <summary>Gets whether the last event involved the floor boss.</summary>
        public bool LastEventBoss { get; private set; }

        /// <summary>Gets an incrementing serial used to consume each emitted event once.</summary>
        public int EventSerial => _eventSerial;

        /// <summary>Gets remaining attack swing seconds.</summary>
        public float AttackSwing => _attackTimer;

        /// <summary>Gets remaining invulnerability seconds from Blink.</summary>
        public float Invulnerable => _invulnerable;

        /// <summary>Gets treasures (relic blooms) on the floor.</summary>
        public IReadOnlyList<RogueTreasure> Treasures => _treasures;

        /// <summary>Gets enemies on the floor.</summary>
        public IReadOnlyList<RogueEnemy> Enemies => _enemies;

        /// <summary>Gets supply chests on the floor.</summary>
        public IReadOnlyList<RogueChest> Chests => _chests;

        /// <summary>Gets dropped loot on the floor.</summary>
        public IReadOnlyList<RogueDrop> Drops => _drops;

        /// <summary>Gets active projectiles.</summary>
        public IReadOnlyList<RogueProjectile> Projectiles => _projectiles;

        /// <summary>Gets active visual effects.</summary>
        public IReadOnlyList<RogueEffect> Effects => _effects;

        /// <summary>Gets floating world texts.</summary>
        public IReadOnlyList<RogueFloatingText> FloatingTexts => _floatingTexts;

        /// <summary>Gets the backpack items.</summary>
        public IReadOnlyList<RogueItem> Backpack => _backpack;

        /// <summary>Gets selectable inventory rows.</summary>
        public IReadOnlyList<RogueInventoryEntry> InventoryEntries => _inventoryEntries;

        /// <summary>Gets collected upgrades in acquisition order.</summary>
        public IReadOnlyList<RogueUpgradeDef> Upgrades => _upgrades;

        /// <summary>Gets pending level-up upgrade choices.</summary>
        public IReadOnlyList<RogueUpgradeDef> PendingUpgradeChoices => _upgradeChoices;

        /// <summary>Gets or sets the selected level-up card index.</summary>
        public int LevelUpSelection
        {
            get => _levelUpSelection;
            private set => _levelUpSelection = value;
        }

        /// <summary>Gets the equipped weapon, or null.</summary>
        public RogueItem EquippedWeapon => GetEquipped(EquipmentSlot.Weapon);

        /// <summary>Gets the equipped armor, or null.</summary>
        public RogueItem EquippedArmor => GetEquipped(EquipmentSlot.Armor);

        /// <summary>Gets the equipped trinket, or null.</summary>
        public RogueItem EquippedTrinket => GetEquipped(EquipmentSlot.Trinket);

        /// <summary>Gets whether the exit portal is active.</summary>
        public bool ExitOpen => _exitOpen;

        /// <summary>Gets exit portal center X.</summary>
        public float ExitX => _exitX;

        /// <summary>Gets exit portal center Y.</summary>
        public float ExitY => _exitY;

        /// <summary>Gets the number of collected treasures on the current floor.</summary>
        public int CollectedTreasures { get; private set; }

        /// <summary>Gets the total treasure count on the current floor.</summary>
        public int TotalTreasures => _treasures.Count;

        /// <summary>Gets whether the final floor boss is alive.</summary>
        public bool IsBossAlive
        {
            get
            {
                for (int i = 0; i < _enemies.Count; i++)
                {
                    if (_enemies[i].Alive && _enemies[i].Type == RogueEnemyKind.Boss)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Gets the localized floor name key for the current floor.</summary>
        public string FloorNameKey => "floor." + Math.Max(1, Math.Min(FinalLevel, Level)) + ".name";

        /// <summary>Gets the visual theme of the current floor.</summary>
        public RogueTheme Theme
        {
            get
            {
                switch (Level)
                {
                    case 2:
                        return RogueTheme.FloodedHalls;
                    case 3:
                        return RogueTheme.EmberCatacombs;
                    case 4:
                        return RogueTheme.ThroneOfAsh;
                    default:
                        return RogueTheme.Cellar;
                }
            }
        }

        /// <summary>Gets the current notification localization key, or an empty string.</summary>
        public string NotificationKey => _notificationKey;

        /// <summary>Gets current notification formatting arguments.</summary>
        public object[] NotificationArgs => _notificationArgs;

        /// <summary>Gets remaining notification display time.</summary>
        public float NotificationTimer => _notificationTimer;

        /// <summary>Tests whether a grid cell blocks movement.</summary>
        /// <param name="x">Column.</param>
        /// <param name="y">Row.</param>
        /// <returns>True when blocked or out of bounds.</returns>
        public bool IsWall(int x, int y)
        {
            return x < 0 || y < 0 || x >= GridWidth || y >= GridHeight || _walls[x, y];
        }

        /// <summary>Starts a fresh run from floor 1.</summary>
        public void StartGame()
        {
            Score = 0;
            Kills = 0;
            Gold = 0;
            HeroLevel = 1;
            Experience = 0;
            Potions = 2;
            _upgrades.Clear();
            _upgradeCounts.Clear();
            _upgradeChoices.Clear();
            _backpack.Clear();
            _equipped.Clear();
            _pendingLevelUps = 0;
            _levelUpSelection = 0;
            _damageCooldown = 0f;
            _attackTimer = 0f;
            _attackCooldown = 0f;
            _invulnerable = 0f;
            _energyRegenCarry = 0f;
            for (int i = 0; i < _abilityCooldowns.Length; i++)
            {
                _abilityCooldowns[i] = 0f;
            }

            _notificationKey = string.Empty;
            _notificationArgs = Array.Empty<object>();
            _notificationTimer = 0f;
            _combatRandom = new RogueRandom(RunSeed ^ 0x9E3779B9u);
            _choiceRandom = new RogueRandom(RunSeed ^ 0xA5A5A5A5u);
            RecalculateStats(false);
            Health = MaxHealth;
            Energy = MaxEnergy;
            Screen = RogueScreen.Playing;
            BuildFloor(1);
            RebuildInventoryMenu();
            NormalizeMenus();
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToMenu()
        {
            Screen = RogueScreen.Menu;
            MainMenu.Select(0);
        }

        /// <summary>Pauses the active floor.</summary>
        public void Pause()
        {
            if (Screen == RogueScreen.Playing)
            {
                Screen = RogueScreen.Paused;
                PauseMenu.Select(0);
            }
        }

        /// <summary>Resumes a paused floor.</summary>
        public void Resume()
        {
            if (Screen == RogueScreen.Paused)
            {
                Screen = RogueScreen.Playing;
            }
        }

        /// <summary>Opens the inventory screen from play or pause.</summary>
        public void OpenInventory()
        {
            if (Screen != RogueScreen.Playing && Screen != RogueScreen.Paused)
            {
                return;
            }

            _inventoryReturnScreen = Screen;
            RebuildInventoryMenu();
            InventoryMenu.Select(0);
            Screen = RogueScreen.Inventory;
        }

        /// <summary>Closes the inventory screen and returns to the previous screen.</summary>
        public void CloseInventory()
        {
            if (Screen != RogueScreen.Inventory)
            {
                return;
            }

            Screen = _inventoryReturnScreen;
            if (Screen == RogueScreen.Paused)
            {
                PauseMenu.Select(1);
            }
        }

        /// <summary>Opens the help screen.</summary>
        public void OpenHelp()
        {
            _helpReturnScreen = Screen;
            Screen = RogueScreen.Help;
        }

        /// <summary>Closes the help screen and restores the previous screen.</summary>
        public void CloseHelp()
        {
            if (Screen == RogueScreen.Help)
            {
                Screen = _helpReturnScreen;
                if (Screen == RogueScreen.Menu)
                {
                    MainMenu.Select(2);
                }
            }
        }

        /// <summary>Cycles the active language and rebuilds localized menus.</summary>
        /// <returns>The new active language.</returns>
        public Language ToggleLanguage()
        {
            Language language = RogueLoc.Toggle();
            RebuildMenus();
            RebuildInventoryMenu();
            return language;
        }

        /// <summary>Sets the active language and rebuilds localized menus.</summary>
        /// <param name="language">Language to activate.</param>
        public void SetLanguage(Language language)
        {
            RogueLoc.SetLanguage(language);
            RebuildMenus();
            RebuildInventoryMenu();
        }

        /// <summary>Gets the number of stacks acquired for an upgrade id.</summary>
        /// <param name="upgradeId">Stable upgrade id.</param>
        /// <returns>Stack count, or zero.</returns>
        public int GetUpgradeStacks(string upgradeId)
        {
            return upgradeId != null && _upgradeCounts.TryGetValue(upgradeId, out int count) ? count : 0;
        }

        /// <summary>Gets the equipped item in a slot, or null.</summary>
        /// <param name="slot">Equipment slot.</param>
        /// <returns>Equipped item or null.</returns>
        public RogueItem GetEquipped(EquipmentSlot slot)
        {
            return _equipped.TryGetValue(slot, out RogueItem item) ? item : null;
        }

        /// <summary>Gets the effective cooldown of an ability after upgrade reductions.</summary>
        /// <param name="kind">Ability kind.</param>
        /// <returns>Cooldown in seconds.</returns>
        public float GetAbilityCooldown(RogueAbilityKind kind)
        {
            RogueAbilityDef def = RogueAbilityCatalog.Get(kind);
            float multiplier = 1f - Math.Min(60, CooldownReductionPercent) / 100f;
            return Math.Max(0.5f, def.Cooldown * multiplier);
        }

        /// <summary>Gets the energy cost of an ability.</summary>
        /// <param name="kind">Ability kind.</param>
        /// <returns>Energy cost.</returns>
        public int GetAbilityCost(RogueAbilityKind kind)
        {
            return RogueAbilityCatalog.Get(kind).EnergyCost;
        }

        /// <summary>Gets remaining cooldown seconds for an ability.</summary>
        /// <param name="kind">Ability kind.</param>
        /// <returns>Remaining seconds.</returns>
        public float GetAbilityCooldownRemaining(RogueAbilityKind kind)
        {
            int index = (int) kind;
            if (index < 0 || index >= _abilityCooldowns.Length)
            {
                return 0f;
            }

            return Math.Max(0f, _abilityCooldowns[index]);
        }

        /// <summary>Triggers a basic melee attack swing.</summary>
        /// <returns>True when the swing started.</returns>
        public bool Attack()
        {
            if (Screen != RogueScreen.Playing || _attackCooldown > 0f)
            {
                return false;
            }

            EmitEvent(RogueEvent.Attack, PlayerX, PlayerY, false, false);
            _attackTimer = 0.2f;
            _attackCooldown = 0.38f;
            int damage = AttackPower;
            bool critical = _combatRandom.Range(0, 100) < CritChance;
            if (critical)
            {
                damage = (int) Math.Ceiling(damage * 1.6f);
            }

            int totalDealt = 0;
            float range = 92f;
            for (int i = 0; i < _enemies.Count; i++)
            {
                RogueEnemy enemy = _enemies[i];
                if (!enemy.Alive)
                {
                    continue;
                }

                float dx = enemy.X - PlayerX;
                float dy = enemy.Y - PlayerY;
                float distance = (float) Math.Sqrt(dx * dx + dy * dy);
                if (distance > range + enemy.Radius)
                {
                    continue;
                }

                bool inFront = distance <= 52f;
                if (!inFront && distance > 0.01f)
                {
                    float dot = (dx * FacingX + dy * FacingY) / distance;
                    inFront = dot >= 0.1f;
                }

                if (!inFront)
                {
                    continue;
                }

                totalDealt += damage;
                ApplyDamageToEnemy(enemy, damage);
                if (Screen != RogueScreen.Playing)
                {
                    break;
                }
            }

            if (totalDealt > 0 && LifestealPercent > 0)
            {
                int heal = Math.Max(1, totalDealt * LifestealPercent / 100);
                HealHero(heal, false);
            }

            return true;
        }

        /// <summary>Uses a healing potion.</summary>
        /// <returns>True when a potion was consumed.</returns>
        public bool UsePotion()
        {
            if (Screen != RogueScreen.Playing)
            {
                return false;
            }

            if (Potions <= 0)
            {
                Notify("notify.potion_none");
                return false;
            }

            if (Health >= MaxHealth)
            {
                Notify("notify.potion_full");
                return false;
            }

            Potions--;
            HealHero(PotionPower, true);
            EmitEvent(RogueEvent.Potion, PlayerX, PlayerY, false, false);
            return true;
        }

        /// <summary>Opens the nearest unopened supply chest within reach.</summary>
        /// <returns>True when a chest was opened.</returns>
        public bool Interact()
        {
            if (Screen != RogueScreen.Playing)
            {
                return false;
            }

            RogueChest nearest = null;
            float bestDistance = 72f * 72f;
            for (int i = 0; i < _chests.Count; i++)
            {
                RogueChest chest = _chests[i];
                if (chest.Opened)
                {
                    continue;
                }

                float dx = chest.X - PlayerX;
                float dy = chest.Y - PlayerY;
                float distance = dx * dx + dy * dy;
                if (distance <= bestDistance)
                {
                    bestDistance = distance;
                    nearest = chest;
                }
            }

            if (nearest == null)
            {
                return false;
            }

            OpenChest(nearest);
            return true;
        }

        /// <summary>Uses Whirlwind if energy and cooldown allow it.</summary>
        /// <returns>True when the ability was used.</returns>
        public bool UseWhirlwind()
        {
            return UseAbility(RogueAbilityKind.Whirlwind);
        }

        /// <summary>Uses Shadow Bolt if energy and cooldown allow it.</summary>
        /// <returns>True when the ability was used.</returns>
        public bool UseShadowBolt()
        {
            return UseAbility(RogueAbilityKind.ShadowBolt);
        }

        /// <summary>Uses Blink if energy and cooldown allow it.</summary>
        /// <returns>True when the ability was used.</returns>
        public bool UseBlink()
        {
            return UseAbility(RogueAbilityKind.Blink);
        }

        /// <summary>Uses an active ability.</summary>
        /// <param name="kind">Ability kind.</param>
        /// <returns>True when the ability was used.</returns>
        public bool UseAbility(RogueAbilityKind kind)
        {
            if (Screen != RogueScreen.Playing)
            {
                return false;
            }

            int index = (int) kind;
            if (_abilityCooldowns[index] > 0f)
            {
                Notify("notify.cooldown");
                return false;
            }

            RogueAbilityDef def = RogueAbilityCatalog.Get(kind);
            if (Energy < def.EnergyCost)
            {
                Notify("notify.no_energy");
                return false;
            }

            bool used;
            switch (kind)
            {
                case RogueAbilityKind.Whirlwind:
                    used = ExecuteWhirlwind();
                    break;
                case RogueAbilityKind.ShadowBolt:
                    used = ExecuteShadowBolt();
                    break;
                default:
                    used = ExecuteBlink();
                    break;
            }

            if (!used)
            {
                return false;
            }

            Energy -= def.EnergyCost;
            _abilityCooldowns[index] = GetAbilityCooldown(kind);
            return true;
        }

        /// <summary>Advances the simulation.</summary>
        /// <param name="deltaTime">Frame seconds.</param>
        /// <param name="moveX">Horizontal input in [-1, 1].</param>
        /// <param name="moveY">Vertical input in [-1, 1].</param>
        public void Update(float deltaTime, float moveX, float moveY)
        {
            if (Screen != RogueScreen.Playing || deltaTime <= 0f)
            {
                return;
            }

            _elapsed += deltaTime;
            UpdateTimers(deltaTime);
            if (Screen != RogueScreen.Playing)
            {
                return;
            }

            float length = (float) Math.Sqrt(moveX * moveX + moveY * moveY);
            IsMoving = length > 0.001f;
            if (IsMoving)
            {
                moveX /= length;
                moveY /= length;
                FacingX = moveX;
                FacingY = moveY;
                UpdateFacingDirection();
                float speed = MoveSpeed * deltaTime;
                MovePlayer(moveX * speed, 0f);
                MovePlayer(0f, moveY * speed);
            }

            UpdateTreasurePickups();
            if (Screen != RogueScreen.Playing)
            {
                return;
            }

            UpdateDrops();
            UpdateProjectiles(deltaTime);
            if (Screen != RogueScreen.Playing)
            {
                return;
            }

            UpdateEnemies(deltaTime);
            UpdateExitState();
            if (Screen != RogueScreen.Playing)
            {
                return;
            }

            if (_exitOpen)
            {
                float dx = _exitX - PlayerX;
                float dy = _exitY - PlayerY;
                if (dx * dx + dy * dy <= 48f * 48f)
                {
                    if (Level >= FinalLevel)
                    {
                        WinRun();
                        return;
                    }

                    int nextLevel = Level + 1;
                    float stairsX = _exitX;
                    float stairsY = _exitY;
                    BuildFloor(nextLevel);
                    Health = Math.Min(MaxHealth, Health + 3);
                    Energy = Math.Min(MaxEnergy, Energy + 25);
                    Notify("notify.floor_clear");
                    EmitEvent(RogueEvent.Stairs, stairsX, stairsY, false, false);
                }
            }
        }

        /// <summary>Moves the level-up card selection with wrapping.</summary>
        /// <param name="delta">Direction delta.</param>
        public void MoveLevelUpSelection(int delta)
        {
            if (Screen != RogueScreen.LevelUp || _upgradeChoices.Count == 0)
            {
                return;
            }

            int count = _upgradeChoices.Count;
            int next = (_levelUpSelection + delta) % count;
            if (next < 0)
            {
                next += count;
            }

            _levelUpSelection = next;
        }

        /// <summary>Chooses a level-up upgrade card.</summary>
        /// <param name="index">Card index.</param>
        /// <returns>True when the choice was applied.</returns>
        public bool ChooseUpgrade(int index)
        {
            if (Screen != RogueScreen.LevelUp || index < 0 || index >= _upgradeChoices.Count)
            {
                return false;
            }

            RogueUpgradeDef choice = _upgradeChoices[index];
            ApplyUpgrade(choice);
            if (_pendingLevelUps > 0)
            {
                _pendingLevelUps--;
            }

            if (_pendingLevelUps > 0)
            {
                RollUpgradeChoices();
                Notify("notify.level_up");
            }
            else
            {
                _upgradeChoices.Clear();
                Screen = RogueScreen.Playing;
            }

            return true;
        }

        /// <summary>Activates an inventory row: equips backpack items or unequips slots.</summary>
        /// <param name="entryIndex">Row index.</param>
        /// <returns>True when the loadout changed.</returns>
        public bool ActivateInventoryEntry(int entryIndex)
        {
            if (entryIndex < 0 || entryIndex >= _inventoryEntries.Count)
            {
                return false;
            }

            RogueInventoryEntry entry = _inventoryEntries[entryIndex];
            if (entry.IsEquipped)
            {
                if (entry.Item == null)
                {
                    return false;
                }

                return Unequip(entry.Slot);
            }

            return EquipFromBackpack(entry.BackpackIndex);
        }

        /// <summary>Equips a backpack item, swapping any previous item in that slot.</summary>
        /// <param name="index">Backpack index.</param>
        /// <returns>True when equipped.</returns>
        public bool EquipFromBackpack(int index)
        {
            if (index < 0 || index >= _backpack.Count)
            {
                return false;
            }

            RogueItem item = _backpack[index];
            _backpack.RemoveAt(index);
            if (_equipped.TryGetValue(item.Slot, out RogueItem previous) && previous != null)
            {
                _backpack.Insert(Math.Min(index, _backpack.Count), previous);
            }

            _equipped[item.Slot] = item;
            ApplyLoadoutChange();
            RebuildInventoryMenu();
            Notify("item.equipped", item.DisplayName);
            return true;
        }

        /// <summary>Moves an equipped item back into the backpack.</summary>
        /// <param name="slot">Equipment slot.</param>
        /// <returns>True when unequipped.</returns>
        public bool Unequip(EquipmentSlot slot)
        {
            if (!_equipped.TryGetValue(slot, out RogueItem item) || item == null)
            {
                return false;
            }

            if (_backpack.Count >= BackpackCapacity)
            {
                Notify("inventory.full");
                return false;
            }

            _equipped.Remove(slot);
            _backpack.Add(item);
            ApplyLoadoutChange();
            RebuildInventoryMenu();
            Notify("item.unequipped", item.DisplayName);
            return true;
        }

        /// <summary>Adds an item to the backpack, salvaging it when full.</summary>
        /// <param name="item">Item to add.</param>
        /// <param name="notify">Whether to emit a “found” notification.</param>
        /// <returns>True when added to the backpack; false when salvaged.</returns>
        public bool PickUpItem(RogueItem item, bool notify = true)
        {
            if (item == null)
            {
                return false;
            }

            if (_backpack.Count >= BackpackCapacity)
            {
                int gold = GainGold(item.Value);
                Notify("notify.backpack_full", item.DisplayName, gold);
                return false;
            }

            _backpack.Add(item);
            RebuildInventoryMenu();
            if (notify)
            {
                Notify("item.found", item.DisplayName);
            }

            EmitEvent(RogueEvent.PickupItem, PlayerX, PlayerY, false, false);
            return true;
        }

        /// <summary>Rebuilds localized menus, preserving selections where possible.</summary>
        public void RebuildMenus()
        {
            int mainSelection = MainMenu.SelectedIndex;
            int pauseSelection = PauseMenu.SelectedIndex;
            int gameOverSelection = GameOverMenu.SelectedIndex;
            int victorySelection = VictoryMenu.SelectedIndex;

            MainMenu.Clear();
            MainMenu.AddItem(RogueLoc.T("menu.new_run"));
            MainMenu.AddItem(RogueLoc.T("menu.language", LanguageCatalog.NativeName(RogueLoc.Current)));
            MainMenu.AddItem(RogueLoc.T("menu.help"));
            MainMenu.AddItem(RogueLoc.T("menu.quit"));
            MainMenu.Select(mainSelection < 0 ? 0 : mainSelection);

            PauseMenu.Clear();
            PauseMenu.AddItem(RogueLoc.T("menu.resume"));
            PauseMenu.AddItem(RogueLoc.T("menu.inventory"));
            PauseMenu.AddItem(RogueLoc.T("menu.restart"));
            PauseMenu.AddItem(RogueLoc.T("menu.main_menu"));
            PauseMenu.Select(pauseSelection < 0 ? 0 : pauseSelection);

            GameOverMenu.Clear();
            GameOverMenu.AddItem(RogueLoc.T("menu.try_again"));
            GameOverMenu.AddItem(RogueLoc.T("menu.main_menu"));
            GameOverMenu.Select(gameOverSelection < 0 ? 0 : gameOverSelection);

            VictoryMenu.Clear();
            VictoryMenu.AddItem(RogueLoc.T("menu.again"));
            VictoryMenu.AddItem(RogueLoc.T("menu.main_menu"));
            VictoryMenu.Select(victorySelection < 0 ? 0 : victorySelection);

            RebuildInventoryMenu();
        }

        /// <summary>Rebuilds the inventory menu rows.</summary>
        public void RebuildInventoryMenu()
        {
            int selected = InventoryMenu.SelectedIndex;
            InventoryMenu.Clear();
            _inventoryEntries.Clear();

            EquipmentSlot[] slots = { EquipmentSlot.Weapon, EquipmentSlot.Armor, EquipmentSlot.Trinket };
            for (int i = 0; i < slots.Length; i++)
            {
                EquipmentSlot slot = slots[i];
                RogueItem item = GetEquipped(slot);
                _inventoryEntries.Add(new RogueInventoryEntry { IsEquipped = true, Slot = slot, Item = item });
                string label = RogueLoc.T("inventory.equipped_row",
                    RogueLoc.T(RogueItemCatalog.SlotKey(slot)),
                    item != null ? item.DisplayName : RogueLoc.T("hud.slot.empty"));
                InventoryMenu.AddItem(label);
            }

            for (int i = 0; i < _backpack.Count; i++)
            {
                _inventoryEntries.Add(new RogueInventoryEntry
                {
                    IsEquipped = false,
                    BackpackIndex = i,
                    Item = _backpack[i]
                });
                InventoryMenu.AddItem(_backpack[i].DisplayName);
            }

            if (_inventoryEntries.Count > 0)
            {
                int clamped = selected < 0 ? 0 : Math.Min(selected, _inventoryEntries.Count - 1);
                InventoryMenu.Select(clamped);
            }
        }

        /// <summary>Sets player position for deterministic tests.</summary>
        /// <param name="x">Center X.</param>
        /// <param name="y">Center Y.</param>
        internal void SetPlayerForTest(float x, float y)
        {
            PlayerX = x;
            PlayerY = y;
            _damageCooldown = 0f;
        }

        /// <summary>Adds a deterministic enemy for tests.</summary>
        /// <param name="x">Center X.</param>
        /// <param name="y">Center Y.</param>
        /// <param name="kind">Enemy kind index.</param>
        internal void AddEnemyForTest(float x, float y, int kind = 0)
        {
            int kindCount = Enum.GetValues(typeof(RogueEnemyKind)).Length;
            RogueEnemyKind type = (RogueEnemyKind) (Math.Abs(kind) % kindCount);
            RogueEnemy enemy = CreateEnemy(type, x, y);
            _enemies.Add(enemy);
        }

        /// <summary>Removes all enemies for deterministic tests.</summary>
        internal void ClearEnemiesForTest()
        {
            _enemies.Clear();
        }

        /// <summary>Rebuilds the specified floor for deterministic tests.</summary>
        /// <param name="level">Floor number.</param>
        internal void SetLevelForTest(int level)
        {
            BuildFloor(level);
        }

        /// <summary>Sets health for deterministic tests.</summary>
        /// <param name="value">New health value.</param>
        internal void SetHealthForTest(int value)
        {
            Health = Math.Max(0, Math.Min(MaxHealth, value));
        }

        /// <summary>Sets energy for deterministic tests.</summary>
        /// <param name="value">New energy value.</param>
        internal void SetEnergyForTest(int value)
        {
            Energy = Math.Max(0, Math.Min(MaxEnergy, value));
        }

        /// <summary>Sets an ability cooldown for deterministic tests.</summary>
        /// <param name="kind">Ability kind.</param>
        /// <param name="value">Cooldown seconds.</param>
        internal void SetAbilityCooldownForTest(RogueAbilityKind kind, float value)
        {
            _abilityCooldowns[(int) kind] = Math.Max(0f, value);
        }

        /// <summary>Grants experience directly for deterministic tests.</summary>
        /// <param name="amount">Experience amount.</param>
        internal void GrantExperienceForTest(int amount)
        {
            GainExperience(amount);
        }

        /// <summary>Applies a specific upgrade directly for deterministic tests.</summary>
        /// <param name="upgrade">Upgrade definition.</param>
        internal void ApplyUpgradeForTest(RogueUpgradeDef upgrade)
        {
            if (upgrade != null)
            {
                ApplyUpgrade(upgrade);
            }
        }

        /// <summary>
        /// Recalculates the stats using the specified grant health delta
        /// </summary>
        /// <param name="grantHealthDelta">The grant health delta</param>
        private void RecalculateStats(bool grantHealthDelta)
        {
            int oldMaxHealth = MaxHealth;
            int oldMaxEnergy = MaxEnergy;

            int maxHealth = BaseMaxHealth + (HeroLevel - 1) * 2;
            int attack = BaseAttack + (HeroLevel - 1) / 2;
            int defense = 0;
            int speedPercent = 0;
            int maxEnergy = BaseMaxEnergy;
            int crit = BaseCritChance;
            int lifesteal = 0;
            int potionPower = 0;
            int cooldownReduction = 0;
            int abilityPower = 0;
            int goldBonus = 0;
            int area = 0;
            int energyRegen = 0;

            for (int i = 0; i < _upgrades.Count; i++)
            {
                RogueUpgradeDef upgrade = _upgrades[i];
                maxHealth += upgrade.MaxHealth;
                attack += upgrade.Attack;
                defense += upgrade.Defense;
                speedPercent += upgrade.SpeedPercent;
                maxEnergy += upgrade.MaxEnergy;
                crit += upgrade.CritPercent;
                lifesteal += upgrade.LifestealPercent;
                potionPower += upgrade.PotionPower;
                cooldownReduction += upgrade.CooldownReductionPercent;
                abilityPower += upgrade.AbilityPowerPercent;
                goldBonus += upgrade.GoldBonusPercent;
                area += upgrade.AreaPercent;
                energyRegen += upgrade.EnergyRegenPercent;
            }

            foreach (KeyValuePair<EquipmentSlot, RogueItem> pair in _equipped)
            {
                RogueItem item = pair.Value;
                if (item == null)
                {
                    continue;
                }

                attack += item.Attack;
                defense += item.Defense;
                maxHealth += item.Health;
                maxEnergy += item.Energy;
                crit += item.Crit;
                speedPercent += item.SpeedPercent;
                lifesteal += item.Lifesteal;
            }

            MaxHealth = Math.Max(1, maxHealth);
            AttackPower = Math.Max(1, attack);
            Defense = Math.Max(0, defense);
            MoveSpeed = PlayerSpeed * (1f + speedPercent / 100f);
            MaxEnergy = Math.Max(10, maxEnergy);
            CritChance = Math.Min(80, Math.Max(0, crit));
            LifestealPercent = Math.Min(50, Math.Max(0, lifesteal));
            PotionPower = 5 + potionPower;
            CooldownReductionPercent = Math.Min(60, Math.Max(0, cooldownReduction));
            AbilityPowerPercent = Math.Max(0, abilityPower);
            GoldBonusPercent = Math.Max(0, goldBonus);
            AreaPercent = Math.Max(0, area);
            EnergyRegenBonusPercent = Math.Max(0, energyRegen);

            if (grantHealthDelta && MaxHealth > oldMaxHealth)
            {
                Health += MaxHealth - oldMaxHealth;
            }

            if (grantHealthDelta && MaxEnergy > oldMaxEnergy)
            {
                Energy += MaxEnergy - oldMaxEnergy;
            }

            if (Health > MaxHealth)
            {
                Health = MaxHealth;
            }

            if (Energy > MaxEnergy)
            {
                Energy = MaxEnergy;
            }
        }

        /// <summary>
        /// Applies the loadout change
        /// </summary>
        private void ApplyLoadoutChange()
        {
            RecalculateStats(true);
        }

        /// <summary>
        /// Rebuilds the stats after level up
        /// </summary>
        private void RebuildStatsAfterLevelUp()
        {
            int oldMax = MaxHealth;
            RecalculateStats(false);
            int gainedMax = Math.Max(0, MaxHealth - oldMax);
            Health = Math.Min(MaxHealth, Health + 3 + gainedMax);
            Energy = Math.Min(MaxEnergy, Energy + 20);
        }

        /// <summary>
        /// Gains the experience using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        private void GainExperience(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            Experience += amount;
            bool leveled = false;
            while (Experience >= NextLevelXp)
            {
                Experience -= NextLevelXp;
                HeroLevel++;
                _pendingLevelUps++;
                leveled = true;
            }

            if (!leveled)
            {
                return;
            }

            RebuildStatsAfterLevelUp();
            if (Screen == RogueScreen.Playing)
            {
                RollUpgradeChoices();
                Notify("notify.level_up");
                AddEffect(PlayerX, PlayerY, 80f, 0.5f, RogueEffectKind.LevelUp);
                EmitEvent(RogueEvent.LevelUp, PlayerX, PlayerY, false, false);
            }
        }

        /// <summary>
        /// Rolls the upgrade choices
        /// </summary>
        private void RollUpgradeChoices()
        {
            _upgradeChoices.Clear();
            _upgradeChoices.AddRange(RogueUpgradeCatalog.RollChoices(3, ref _choiceRandom));
            _levelUpSelection = 0;
            Screen = RogueScreen.LevelUp;
        }

        /// <summary>
        /// Applies the upgrade using the specified upgrade
        /// </summary>
        /// <param name="upgrade">The upgrade</param>
        private void ApplyUpgrade(RogueUpgradeDef upgrade)
        {
            int oldMaxHealth = MaxHealth;
            int oldMaxEnergy = MaxEnergy;
            _upgrades.Add(upgrade);
            _upgradeCounts[upgrade.Id] = GetUpgradeStacks(upgrade.Id) + 1;
            if (upgrade.PotionCount != 0)
            {
                Potions += upgrade.PotionCount;
            }

            RecalculateStats(false);
            Health = Math.Min(MaxHealth, Health + Math.Max(0, MaxHealth - oldMaxHealth));
            Energy = Math.Min(MaxEnergy, Energy + Math.Max(0, MaxEnergy - oldMaxEnergy));
            RebuildInventoryMenu();
        }

        /// <summary>
        /// Updates the timers using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateTimers(float deltaTime)
        {
            if (_attackTimer > 0f)
            {
                _attackTimer -= deltaTime;
            }

            if (_attackCooldown > 0f)
            {
                _attackCooldown -= deltaTime;
            }

            if (_damageCooldown > 0f)
            {
                _damageCooldown -= deltaTime;
            }

            if (_invulnerable > 0f)
            {
                _invulnerable -= deltaTime;
            }

            if (_notificationTimer > 0f)
            {
                _notificationTimer -= deltaTime;
            }

            for (int i = 0; i < _abilityCooldowns.Length; i++)
            {
                if (_abilityCooldowns[i] > 0f)
                {
                    _abilityCooldowns[i] -= deltaTime;
                }
            }

            if (Energy < MaxEnergy)
            {
                _energyRegenCarry += BaseEnergyRegen * (1f + EnergyRegenBonusPercent / 100f) * deltaTime;
                int whole = (int) _energyRegenCarry;
                if (whole > 0)
                {
                    Energy = Math.Min(MaxEnergy, Energy + whole);
                    _energyRegenCarry -= whole;
                }
            }

            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                _effects[i].Life -= deltaTime;
                if (_effects[i].Life <= 0f)
                {
                    _effects.RemoveAt(i);
                }
            }

            for (int i = _floatingTexts.Count - 1; i >= 0; i--)
            {
                _floatingTexts[i].Life -= deltaTime;
                if (_floatingTexts[i].Life <= 0f)
                {
                    _floatingTexts.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Updates the facing direction
        /// </summary>
        private void UpdateFacingDirection()
        {
            if (Math.Abs(FacingX) >= Math.Abs(FacingY))
            {
                FacingDirection = FacingX >= 0f ? RogueDirection.Right : RogueDirection.Left;
            }
            else
            {
                FacingDirection = FacingY >= 0f ? RogueDirection.Down : RogueDirection.Up;
            }
        }

        /// <summary>
        /// Moves the player using the specified dx
        /// </summary>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        private void MovePlayer(float dx, float dy)
        {
            float nextX = PlayerX + dx;
            float nextY = PlayerY + dy;
            if (!CollidesWithWall(nextX, PlayerY, PlayerRadius))
            {
                PlayerX = nextX;
            }

            if (!CollidesWithWall(PlayerX, nextY, PlayerRadius))
            {
                PlayerY = nextY;
            }
        }

        /// <summary>
        /// Collideses the with wall using the specified center x
        /// </summary>
        /// <param name="centerX">The center</param>
        /// <param name="centerY">The center</param>
        /// <param name="radius">The radius</param>
        /// <returns>The bool</returns>
        private bool CollidesWithWall(float centerX, float centerY, float radius)
        {
            float minX = centerX - radius;
            float maxX = centerX + radius;
            float minY = centerY - radius;
            float maxY = centerY + radius;
            int cellMinX = (int) Math.Floor((minX - BoardX) / TileSize);
            int cellMaxX = (int) Math.Floor((maxX - BoardX) / TileSize);
            int cellMinY = (int) Math.Floor((minY - BoardY) / TileSize);
            int cellMaxY = (int) Math.Floor((maxY - BoardY) / TileSize);
            for (int y = cellMinY; y <= cellMaxY; y++)
            {
                for (int x = cellMinX; x <= cellMaxX; x++)
                {
                    if (IsWall(x, y))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Updates the treasure pickups
        /// </summary>
        private void UpdateTreasurePickups()
        {
            for (int i = 0; i < _treasures.Count; i++)
            {
                RogueTreasure treasure = _treasures[i];
                if (treasure.Collected)
                {
                    continue;
                }

                float dx = treasure.X - PlayerX;
                float dy = treasure.Y - PlayerY;
                if (dx * dx + dy * dy <= 40f * 40f)
                {
                    treasure.Collected = true;
                    CollectedTreasures++;
                    Score += 50;
                    int gold = GainGold(5 + Level * 2);
                    AddFloatingText(treasure.X, treasure.Y - 12f, "notify.gold", new Color(255, 224, 120, 255), false, gold);
                    EmitEvent(RogueEvent.Treasure, treasure.X, treasure.Y, false, false);
                    if (Score > BestScore)
                    {
                        BestScore = Score;
                    }
                }
            }

            UpdateExitState();
        }

        /// <summary>
        /// Updates the exit state
        /// </summary>
        private void UpdateExitState()
        {
            bool relicsCollected = _treasures.Count > 0 && CollectedTreasures >= _treasures.Count;
            bool bossCleared = Level < FinalLevel || !IsBossAlive;
            _exitOpen = relicsCollected && bossCleared;
        }

        /// <summary>
        /// Updates the drops
        /// </summary>
        private void UpdateDrops()
        {
            for (int i = 0; i < _drops.Count; i++)
            {
                RogueDrop drop = _drops[i];
                if (drop.Collected)
                {
                    continue;
                }

                float dx = drop.X - PlayerX;
                float dy = drop.Y - PlayerY;
                if (dx * dx + dy * dy > 34f * 34f)
                {
                    continue;
                }

                drop.Collected = true;
                if (drop.Kind == RogueDropKind.Gold)
                {
                    int gold = GainGold(drop.Amount);
                    AddFloatingText(drop.X, drop.Y - 10f, "notify.gold", new Color(255, 224, 120, 255), false, gold);
                    EmitEvent(RogueEvent.PickupGold, drop.X, drop.Y, false, false);
                }
                else if (drop.Kind == RogueDropKind.Potion)
                {
                    Potions += Math.Max(1, drop.Amount);
                    AddFloatingText(drop.X, drop.Y - 10f, "notify.potion", new Color(255, 150, 170, 255), false, Math.Max(1, drop.Amount));
                    EmitEvent(RogueEvent.PickupPotion, drop.X, drop.Y, false, false);
                }
                else if (drop.Kind == RogueDropKind.Equipment && drop.Item != null)
                {
                    if (!PickUpItem(drop.Item, true))
                    {
                        EmitEvent(RogueEvent.PickupGold, drop.X, drop.Y, false, false);
                    }
                }
            }
        }

        /// <summary>
        /// Updates the projectiles using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateProjectiles(float deltaTime)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                RogueProjectile projectile = _projectiles[i];
                projectile.Life -= deltaTime;
                if (projectile.Life <= 0f)
                {
                    _projectiles.RemoveAt(i);
                    continue;
                }

                projectile.X += projectile.Vx * deltaTime;
                projectile.Y += projectile.Vy * deltaTime;
                if (CollidesWithWall(projectile.X, projectile.Y, projectile.Radius))
                {
                    AddEffect(projectile.X, projectile.Y, 18f, 0.2f, RogueEffectKind.Impact);
                    _projectiles.RemoveAt(i);
                    continue;
                }

                if (projectile.Friendly)
                {
                    bool hit = false;
                    for (int j = 0; j < _enemies.Count; j++)
                    {
                        RogueEnemy enemy = _enemies[j];
                        if (!enemy.Alive)
                        {
                            continue;
                        }

                        float dx = enemy.X - projectile.X;
                        float dy = enemy.Y - projectile.Y;
                        float radius = projectile.Radius + enemy.Radius;
                        if (dx * dx + dy * dy <= radius * radius)
                        {
                            ApplyDamageToEnemy(enemy, projectile.Damage);
                            hit = true;
                            break;
                        }
                    }

                    if (hit)
                    {
                        AddEffect(projectile.X, projectile.Y, 22f, 0.22f, RogueEffectKind.Impact);
                        _projectiles.RemoveAt(i);
                        if (Screen != RogueScreen.Playing)
                        {
                            return;
                        }
                    }
                }
                else
                {
                    float dx = PlayerX - projectile.X;
                    float dy = PlayerY - projectile.Y;
                    float radius = projectile.Radius + PlayerRadius;
                    if (dx * dx + dy * dy <= radius * radius)
                    {
                        _projectiles.RemoveAt(i);
                        AddEffect(projectile.X, projectile.Y, 20f, 0.22f, RogueEffectKind.Impact);
                        DamagePlayer(projectile.Damage);
                        if (Screen != RogueScreen.Playing)
                        {
                            return;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Updates the enemies using the specified delta time
        /// </summary>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateEnemies(float deltaTime)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                RogueEnemy enemy = _enemies[i];
                if (!enemy.Alive)
                {
                    continue;
                }

                if (enemy.HitFlash > 0f)
                {
                    enemy.HitFlash = Math.Max(0f, enemy.HitFlash - deltaTime);
                }

                float dx = PlayerX - enemy.X;
                float dy = PlayerY - enemy.Y;
                float distance = (float) Math.Sqrt(dx * dx + dy * dy);

                if (enemy.RangedAttack)
                {
                    UpdateRangedEnemy(enemy, dx, dy, distance, deltaTime);
                    if (Screen != RogueScreen.Playing)
                    {
                        return;
                    }
                }

                bool aggro = distance <= enemy.AggroRange;
                if (aggro)
                {
                    if (distance > 0.01f)
                    {
                        bool keepDistance = enemy.RangedAttack && !enemy.IsBoss && distance < 150f;
                        float direction = keepDistance ? -1f : 1f;
                        if (enemy.IsBoss && distance < 90f)
                        {
                            direction = 0f;
                        }

                        float speed = enemy.MoveSpeed * direction * deltaTime;
                        TryMoveEnemy(enemy, dx / distance * speed, dy / distance * speed);
                    }
                }
                else
                {
                    float speed = enemy.MoveSpeed * 0.5f * deltaTime;
                    float nextX = enemy.X + enemy.PatrolX * speed;
                    if (CollidesWithWall(nextX, enemy.Y, enemy.Radius))
                    {
                        enemy.PatrolX = -enemy.PatrolX;
                    }
                    else
                    {
                        enemy.X = nextX;
                    }
                }

                dx = PlayerX - enemy.X;
                dy = PlayerY - enemy.Y;
                distance = (float) Math.Sqrt(dx * dx + dy * dy);
                if (distance <= enemy.ContactRange && _damageCooldown <= 0f && _invulnerable <= 0f)
                {
                    DamagePlayer(enemy.AttackDamage);
                    if (Screen != RogueScreen.Playing)
                    {
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// Updates the ranged enemy using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        /// <param name="distance">The distance</param>
        /// <param name="deltaTime">The delta time</param>
        private void UpdateRangedEnemy(RogueEnemy enemy, float dx, float dy, float distance, float deltaTime)
        {
            if (enemy.RangedTimer > 0f)
            {
                enemy.RangedTimer -= deltaTime;
            }

            if (enemy.RangedTimer > 0f || distance > enemy.AggroRange || distance > enemy.RangedRange || distance <= 0.01f)
            {
                return;
            }

            enemy.RangedTimer = Math.Max(0.5f, enemy.RangedCooldown);
            float nx = dx / distance;
            float ny = dy / distance;
            if (enemy.IsBoss)
            {
                float baseAngle = (float) Math.Atan2(ny, nx);
                for (int i = -1; i <= 1; i++)
                {
                    float angle = baseAngle + i * 0.28f;
                    SpawnProjectile(enemy.X, enemy.Y, (float) Math.Cos(angle), (float) Math.Sin(angle),
                        215f, enemy.AttackDamage, false, 7f);
                }
            }
            else
            {
                SpawnProjectile(enemy.X, enemy.Y, nx, ny, 185f, enemy.AttackDamage, false, 6f);
            }

            EmitEvent(RogueEvent.EnemyShot, enemy.X + nx * 16f, enemy.Y + ny * 16f);
        }

        /// <summary>
        /// Spawns the projectile using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="nx">The nx</param>
        /// <param name="ny">The ny</param>
        /// <param name="speed">The speed</param>
        /// <param name="damage">The damage</param>
        /// <param name="friendly">The friendly</param>
        /// <param name="radius">The radius</param>
        private void SpawnProjectile(float x, float y, float nx, float ny, float speed, int damage, bool friendly, float radius)
        {
            float length = (float) Math.Sqrt(nx * nx + ny * ny);
            if (length < 0.001f)
            {
                nx = 1f;
                ny = 0f;
            }
            else
            {
                nx /= length;
                ny /= length;
            }

            _projectiles.Add(new RogueProjectile
            {
                X = x,
                Y = y,
                Vx = nx * speed,
                Vy = ny * speed,
                Damage = damage,
                Friendly = friendly,
                Radius = radius,
                Life = 2.4f
            });
        }

        /// <summary>
        /// Tries the move enemy using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="dx">The dx</param>
        /// <param name="dy">The dy</param>
        private void TryMoveEnemy(RogueEnemy enemy, float dx, float dy)
        {
            if (dx != 0f)
            {
                float nextX = enemy.X + dx;
                if (!CollidesWithWall(nextX, enemy.Y, enemy.Radius))
                {
                    enemy.X = nextX;
                }
            }

            if (dy != 0f)
            {
                float nextY = enemy.Y + dy;
                if (!CollidesWithWall(enemy.X, nextY, enemy.Radius))
                {
                    enemy.Y = nextY;
                }
            }
        }

        /// <summary>
        /// Applies the damage to enemy using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        /// <param name="damage">The damage</param>
        private void ApplyDamageToEnemy(RogueEnemy enemy, int damage)
        {
            if (!enemy.Alive)
            {
                return;
            }

            int finalDamage = Math.Max(1, damage);
            enemy.Health -= finalDamage;
            enemy.HitFlash = 0.16f;
            AddFloatingText(enemy.X, enemy.Y - 22f, "-" + finalDamage.ToString(CultureInfo.InvariantCulture),
                new Color(255, 236, 170, 255), true);
            if (enemy.Health > 0)
            {
                EmitEvent(RogueEvent.Hit, enemy.X, enemy.Y, false, false);
                return;
            }

            enemy.Health = 0;
            enemy.Alive = false;
            Kills++;
            Score += enemy.ScoreValue;
            if (Score > BestScore)
            {
                BestScore = Score;
            }

            AddEffect(enemy.X, enemy.Y, 30f, 0.32f, RogueEffectKind.Death);
            SpawnEnemyDrops(enemy);
            if (enemy.IsBoss)
            {
                Notify("notify.boss_defeated");
            }

            EmitEvent(enemy.IsBoss ? RogueEvent.BossDied : RogueEvent.EnemyDied, enemy.X, enemy.Y,
                true, enemy.IsBoss);
            GainExperience(enemy.Experience);
        }

        /// <summary>
        /// Spawns the enemy drops using the specified enemy
        /// </summary>
        /// <param name="enemy">The enemy</param>
        private void SpawnEnemyDrops(RogueEnemy enemy)
        {
            _drops.Add(new RogueDrop
            {
                X = enemy.X,
                Y = enemy.Y,
                Kind = RogueDropKind.Gold,
                Amount = Math.Max(1, enemy.GoldDrop)
            });

            if (enemy.IsBoss)
            {
                _drops.Add(new RogueDrop { X = enemy.X + 18f, Y = enemy.Y, Kind = RogueDropKind.Potion, Amount = 2 });
                RogueItem bossItem = RogueItemCatalog.Create(Math.Max(3, Level), ref _floorRandom);
                _drops.Add(new RogueDrop { X = enemy.X - 18f, Y = enemy.Y, Kind = RogueDropKind.Equipment, Item = bossItem });
                return;
            }

            if (_combatRandom.Range(0, 100) < 18)
            {
                _drops.Add(new RogueDrop { X = enemy.X + 10f, Y = enemy.Y, Kind = RogueDropKind.Potion, Amount = 1 });
            }

            if (_combatRandom.Range(0, 100) < 10)
            {
                RogueItem item = RogueItemCatalog.Create(Level, ref _floorRandom);
                _drops.Add(new RogueDrop { X = enemy.X - 10f, Y = enemy.Y, Kind = RogueDropKind.Equipment, Item = item });
            }
        }

        /// <summary>
        /// Damages the player using the specified raw damage
        /// </summary>
        /// <param name="rawDamage">The raw damage</param>
        private void DamagePlayer(int rawDamage)
        {
            if (Screen != RogueScreen.Playing || _invulnerable > 0f || _damageCooldown > 0f)
            {
                return;
            }

            int damage = Math.Max(1, rawDamage - Defense);
            Health -= damage;
            _damageCooldown = 0.75f;
            AddFloatingText(PlayerX, PlayerY - 28f, "-" + damage.ToString(CultureInfo.InvariantCulture),
                new Color(255, 120, 120, 255), true);
            if (Health > 0)
            {
                EmitEvent(RogueEvent.Hurt, PlayerX, PlayerY, false, false);
                return;
            }

            Health = 0;
            if (Score > BestScore)
            {
                BestScore = Score;
            }

            Screen = RogueScreen.GameOver;
            GameOverMenu.Select(0);
            Notify("notify.game_over", Level);
            EmitEvent(RogueEvent.GameOver, PlayerX, PlayerY, true, false);
        }

        /// <summary>
        /// Heals the hero using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        /// <param name="emitEffect">The emit effect</param>
        private void HealHero(int amount, bool emitEffect)
        {
            if (amount <= 0)
            {
                return;
            }

            int before = Health;
            Health = Math.Min(MaxHealth, Health + amount);
            int healed = Health - before;
            if (healed > 0)
            {
                AddFloatingText(PlayerX, PlayerY - 28f, "+" + healed.ToString(CultureInfo.InvariantCulture),
                    new Color(150, 255, 170, 255), true);
                if (emitEffect)
                {
                    AddEffect(PlayerX, PlayerY, 34f, 0.35f, RogueEffectKind.Heal);
                }
            }
        }

        /// <summary>
        /// Wins the run
        /// </summary>
        private void WinRun()
        {
            if (Score > BestScore)
            {
                BestScore = Score;
            }

            Screen = RogueScreen.Victory;
            VictoryMenu.Select(0);
            Notify("notify.victory");
            EmitEvent(RogueEvent.Victory, PlayerX, PlayerY, true, false);
        }

        /// <summary>
        /// Opens the chest using the specified chest
        /// </summary>
        /// <param name="chest">The chest</param>
        private void OpenChest(RogueChest chest)
        {
            chest.Opened = true;
            Score += 15;
            string lootLabel = RogueLoc.T("inventory.empty_slot");
            bool hasLoot = false;
            if (chest.Item != null)
            {
                bool kept = PickUpItem(chest.Item, false);
                lootLabel = kept ? chest.Item.DisplayName : RogueLoc.T("notify.gold", chest.Gold);
                hasLoot = true;
            }

            if (chest.Gold > 0)
            {
                int gold = GainGold(chest.Gold);
                if (!hasLoot)
                {
                    lootLabel = RogueLoc.T("notify.gold", gold);
                    hasLoot = true;
                }
            }

            if (hasLoot)
            {
                Notify("notify.chest_opened", lootLabel);
            }
            else
            {
                Notify("notify.chest_empty");
            }

            EmitEvent(RogueEvent.Chest, chest.X, chest.Y, false, false);
        }

        /// <summary>
        /// Executes the whirlwind
        /// </summary>
        /// <returns>The bool</returns>
        private bool ExecuteWhirlwind()
        {
            float radius = 95f * (1f + AreaPercent / 100f);
            int damage = (int) Math.Ceiling((AttackPower * 0.9f + 2f) * (1f + AbilityPowerPercent / 100f));
            AddEffect(PlayerX, PlayerY, radius, 0.34f, RogueEffectKind.Whirlwind);
            for (int i = 0; i < _enemies.Count; i++)
            {
                RogueEnemy enemy = _enemies[i];
                if (!enemy.Alive)
                {
                    continue;
                }

                float dx = enemy.X - PlayerX;
                float dy = enemy.Y - PlayerY;
                float reach = radius + enemy.Radius;
                if (dx * dx + dy * dy <= reach * reach)
                {
                    ApplyDamageToEnemy(enemy, damage);
                    if (Screen != RogueScreen.Playing)
                    {
                        break;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Executes the shadow bolt
        /// </summary>
        /// <returns>The bool</returns>
        private bool ExecuteShadowBolt()
        {
            float nx = FacingX;
            float ny = FacingY;
            if (Math.Abs(nx) < 0.01f && Math.Abs(ny) < 0.01f)
            {
                nx = 1f;
            }

            int damage = (int) Math.Ceiling((AttackPower * 0.8f + 2f) * (1f + AbilityPowerPercent / 100f));
            SpawnProjectile(PlayerX + nx * 22f, PlayerY + ny * 22f, nx, ny, 520f, damage, true, 8f);
            AddEffect(PlayerX + nx * 18f, PlayerY + ny * 18f, 24f, 0.2f, RogueEffectKind.Impact);
            return true;
        }

        /// <summary>
        /// Executes the blink
        /// </summary>
        /// <returns>The bool</returns>
        private bool ExecuteBlink()
        {
            float nx = FacingX;
            float ny = FacingY;
            float length = (float) Math.Sqrt(nx * nx + ny * ny);
            if (length < 0.001f)
            {
                nx = 1f;
                ny = 0f;
            }
            else
            {
                nx /= length;
                ny /= length;
            }

            AddEffect(PlayerX, PlayerY, 26f, 0.25f, RogueEffectKind.Blink);
            float maxDistance = 112f;
            float step = 8f;
            for (float travelled = step; travelled <= maxDistance; travelled += step)
            {
                float nextX = PlayerX + nx * step;
                float nextY = PlayerY + ny * step;
                if (CollidesWithWall(nextX, nextY, PlayerRadius))
                {
                    break;
                }

                PlayerX = nextX;
                PlayerY = nextY;
            }

            _invulnerable = 0.45f;
            _damageCooldown = 0f;
            AddEffect(PlayerX, PlayerY, 30f, 0.3f, RogueEffectKind.Blink);
            return true;
        }

        /// <summary>
        /// Builds the floor using the specified level
        /// </summary>
        /// <param name="level">The level</param>
        private void BuildFloor(int level)
        {
            Level = Math.Max(1, level);
            _elapsed = 0f;
            IsMoving = false;
            CollectedTreasures = 0;
            _exitOpen = false;
            _treasures.Clear();
            _enemies.Clear();
            _chests.Clear();
            _drops.Clear();
            _projectiles.Clear();
            _effects.Clear();
            _floatingTexts.Clear();
            _damageCooldown = 0f;
            _invulnerable = 0f;
            _attackTimer = 0f;
            _attackCooldown = 0f;
            for (int i = 0; i < _abilityCooldowns.Length; i++)
            {
                _abilityCooldowns[i] = 0f;
            }

            _floorRandom = new RogueRandom(RunSeed + (uint) Level * 977u);
            GenerateDungeon();

            RogueRoom startRoom = _rooms[0];
            RogueRoom exitRoom = _rooms[_rooms.Count - 1];
            PlayerX = CellCenterX(startRoom.CenterX);
            PlayerY = CellCenterY(startRoom.CenterY);
            _exitX = CellCenterX(exitRoom.CenterX);
            _exitY = CellCenterY(exitRoom.CenterY);
            FacingX = 1f;
            FacingY = 0f;
            FacingDirection = RogueDirection.Right;

            if (Health > MaxHealth)
            {
                Health = MaxHealth;
            }

            if (Energy > MaxEnergy)
            {
                Energy = MaxEnergy;
            }

            int chestCount = 1 + (Level >= 2 ? 1 : 0) + (Level >= 4 ? 1 : 0);
            for (int i = 0; i < chestCount; i++)
            {
                if (!TryFindSpawnCell(false, 110f, 90f, out float chestX, out float chestY))
                {
                    break;
                }

                RogueItem item = RogueItemCatalog.Create(Level, ref _floorRandom);
                _chests.Add(new RogueChest
                {
                    X = chestX,
                    Y = chestY,
                    Item = item,
                    Gold = 8 + Level * 4 + _floorRandom.Range(0, 8)
                });
            }

            int treasureCount = 3 + Level;
            for (int i = 0; i < treasureCount; i++)
            {
                if (!TryFindSpawnCell(false, 70f, 50f, out float treasureX, out float treasureY))
                {
                    break;
                }

                _treasures.Add(new RogueTreasure { X = treasureX, Y = treasureY });
            }

            int enemyCount = 4 + Level * 2;
            for (int i = 0; i < enemyCount; i++)
            {
                if (!TryFindSpawnCell(false, 170f, 80f, out float enemyX, out float enemyY))
                {
                    break;
                }

                RogueEnemyKind kind = PickEnemyKind();
                _enemies.Add(CreateEnemy(kind, enemyX, enemyY));
            }

            if (Level >= FinalLevel)
            {
                if (TryFindSpawnCell(true, 150f, 60f, out float bossX, out float bossY))
                {
                    _enemies.Add(CreateEnemy(RogueEnemyKind.Boss, bossX, bossY));
                }
                else
                {
                    _enemies.Add(CreateEnemy(RogueEnemyKind.Boss, _exitX - TileSize, _exitY));
                }
            }

            UpdateExitState();
        }

        /// <summary>
        /// Generates the dungeon
        /// </summary>
        private void GenerateDungeon()
        {
            for (int y = 0; y < GridHeight; y++)
            {
                for (int x = 0; x < GridWidth; x++)
                {
                    _walls[x, y] = true;
                }
            }

            _rooms.Clear();
            int targetRooms = 4 + (Level >= 2 ? 1 : 0) + (Level >= 3 ? 1 : 0);
            int attempts = 140;
            while (_rooms.Count < targetRooms && attempts-- > 0)
            {
                int width = 4 + _floorRandom.Range(0, 3);
                int height = 3 + _floorRandom.Range(0, 3);
                int maxX = GridWidth - 1 - width;
                int maxY = GridHeight - 1 - height;
                if (maxX <= 1 || maxY <= 1)
                {
                    continue;
                }

                int x = 1 + _floorRandom.Range(0, maxX);
                int y = 1 + _floorRandom.Range(0, maxY);
                bool overlaps = false;
                for (int i = 0; i < _rooms.Count; i++)
                {
                    RogueRoom room = _rooms[i];
                    if (x <= room.X + room.Width && x + width >= room.X &&
                        y <= room.Y + room.Height && y + height >= room.Y)
                    {
                        overlaps = true;
                        break;
                    }
                }

                if (overlaps)
                {
                    continue;
                }

                RogueRoom created = new RogueRoom(x, y, width, height);
                _rooms.Add(created);
                for (int yy = y; yy < y + height; yy++)
                {
                    for (int xx = x; xx < x + width; xx++)
                    {
                        _walls[xx, yy] = false;
                    }
                }
            }

            if (_rooms.Count < 2)
            {
                for (int y = 0; y < GridHeight; y++)
                {
                    for (int x = 0; x < GridWidth; x++)
                    {
                        _walls[x, y] = true;
                    }
                }

                _rooms.Clear();
                RogueRoom first = new RogueRoom(1, 1, 5, 3);
                RogueRoom second = new RogueRoom(15, 8, 5, 3);
                _rooms.Add(first);
                _rooms.Add(second);
                CarveRoom(first);
                CarveRoom(second);
            }

            for (int i = 1; i < _rooms.Count; i++)
            {
                ConnectRooms(_rooms[i - 1], _rooms[i], i % 2 == 1);
            }

            if (_rooms.Count > 2)
            {
                ConnectRooms(_rooms[_rooms.Count - 1], _rooms[0], false);
            }
        }

        /// <summary>
        /// Carves the room using the specified room
        /// </summary>
        /// <param name="room">The room</param>
        private void CarveRoom(RogueRoom room)
        {
            for (int y = room.Y; y < room.Y + room.Height; y++)
            {
                for (int x = room.X; x < room.X + room.Width; x++)
                {
                    _walls[x, y] = false;
                }
            }
        }

        /// <summary>
        /// Connects the rooms using the specified from
        /// </summary>
        /// <param name="from">The from</param>
        /// <param name="to">The to</param>
        /// <param name="horizontalFirst">The horizontal first</param>
        private void ConnectRooms(RogueRoom from, RogueRoom to, bool horizontalFirst)
        {
            if (horizontalFirst)
            {
                CarveHorizontal(from.CenterX, to.CenterX, from.CenterY);
                CarveVertical(from.CenterY, to.CenterY, to.CenterX);
            }
            else
            {
                CarveVertical(from.CenterY, to.CenterY, from.CenterX);
                CarveHorizontal(from.CenterX, to.CenterX, to.CenterY);
            }
        }

        /// <summary>
        /// Carves the horizontal using the specified x 1
        /// </summary>
        /// <param name="x1">The </param>
        /// <param name="x2">The </param>
        /// <param name="y">The </param>
        private void CarveHorizontal(int x1, int x2, int y)
        {
            if (y <= 0 || y >= GridHeight - 1)
            {
                return;
            }

            int min = Math.Min(x1, x2);
            int max = Math.Max(x1, x2);
            for (int x = Math.Max(1, min); x <= Math.Min(GridWidth - 2, max); x++)
            {
                _walls[x, y] = false;
            }
        }

        /// <summary>
        /// Carves the vertical using the specified y 1
        /// </summary>
        /// <param name="y1">The </param>
        /// <param name="y2">The </param>
        /// <param name="x">The </param>
        private void CarveVertical(int y1, int y2, int x)
        {
            if (x <= 0 || x >= GridWidth - 1)
            {
                return;
            }

            int min = Math.Min(y1, y2);
            int max = Math.Max(y1, y2);
            for (int y = Math.Max(1, min); y <= Math.Min(GridHeight - 2, max); y++)
            {
                _walls[x, y] = false;
            }
        }

        /// <summary>
        /// Cells the center x using the specified cell x
        /// </summary>
        /// <param name="cellX">The cell</param>
        /// <returns>The float</returns>
        private static float CellCenterX(int cellX)
        {
            return BoardX + cellX * TileSize + TileSize * 0.5f;
        }

        /// <summary>
        /// Cells the center y using the specified cell y
        /// </summary>
        /// <param name="cellY">The cell</param>
        /// <returns>The float</returns>
        private static float CellCenterY(int cellY)
        {
            return BoardY + cellY * TileSize + TileSize * 0.5f;
        }

        /// <summary>
        /// Tries the find spawn cell using the specified last room only
        /// </summary>
        /// <param name="lastRoomOnly">The last room only</param>
        /// <param name="avoidPlayer">The avoid player</param>
        /// <param name="avoidExit">The avoid exit</param>
        /// <param name="worldX">The world</param>
        /// <param name="worldY">The world</param>
        /// <returns>The bool</returns>
        private bool TryFindSpawnCell(bool lastRoomOnly, float avoidPlayer, float avoidExit, out float worldX, out float worldY)
        {
            for (int attempt = 0; attempt < 320; attempt++)
            {
                int roomIndex = lastRoomOnly ? _rooms.Count - 1 : _floorRandom.Range(0, _rooms.Count);
                RogueRoom room = _rooms[roomIndex];
                int cellX = room.X + _floorRandom.Range(0, room.Width);
                int cellY = room.Y + _floorRandom.Range(0, room.Height);
                if (_walls[cellX, cellY])
                {
                    continue;
                }

                float candidateX = CellCenterX(cellX);
                float candidateY = CellCenterY(cellY);
                if (DistanceSquared(candidateX, candidateY, PlayerX, PlayerY) < avoidPlayer * avoidPlayer)
                {
                    continue;
                }

                if (DistanceSquared(candidateX, candidateY, _exitX, _exitY) < avoidExit * avoidExit)
                {
                    continue;
                }

                if (IsSpawnOccupied(candidateX, candidateY, 32f))
                {
                    continue;
                }

                worldX = candidateX;
                worldY = candidateY;
                return true;
            }

            for (int attempt = 0; attempt < 240; attempt++)
            {
                int roomIndex = lastRoomOnly ? _rooms.Count - 1 : _floorRandom.Range(0, _rooms.Count);
                RogueRoom room = _rooms[roomIndex];
                int cellX = room.X + _floorRandom.Range(0, room.Width);
                int cellY = room.Y + _floorRandom.Range(0, room.Height);
                if (_walls[cellX, cellY])
                {
                    continue;
                }

                float candidateX = CellCenterX(cellX);
                float candidateY = CellCenterY(cellY);
                if (IsSpawnOccupied(candidateX, candidateY, 20f))
                {
                    continue;
                }

                worldX = candidateX;
                worldY = candidateY;
                return true;
            }

            worldX = _exitX;
            worldY = _exitY;
            return false;
        }

        /// <summary>
        /// Ises the spawn occupied using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="spacing">The spacing</param>
        /// <returns>The bool</returns>
        private bool IsSpawnOccupied(float x, float y, float spacing)
        {
            float min = spacing * spacing;
            for (int i = 0; i < _treasures.Count; i++)
            {
                if (DistanceSquared(x, y, _treasures[i].X, _treasures[i].Y) < min)
                {
                    return true;
                }
            }

            for (int i = 0; i < _chests.Count; i++)
            {
                if (DistanceSquared(x, y, _chests[i].X, _chests[i].Y) < min)
                {
                    return true;
                }
            }

            for (int i = 0; i < _enemies.Count; i++)
            {
                if (DistanceSquared(x, y, _enemies[i].X, _enemies[i].Y) < min)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Picks the enemy kind
        /// </summary>
        /// <returns>The rogue enemy kind</returns>
        private RogueEnemyKind PickEnemyKind()
        {
            int roll = _floorRandom.Range(0, 100);
            if (Level <= 1)
            {
                if (roll < 28) return RogueEnemyKind.Rat;
                return roll < 68 ? RogueEnemyKind.Goblin : RogueEnemyKind.Skeleton;
            }

            if (Level == 2)
            {
                if (roll < 18) return RogueEnemyKind.Rat;
                if (roll < 42) return RogueEnemyKind.Goblin;
                if (roll < 66) return RogueEnemyKind.Skeleton;
                if (roll < 84) return RogueEnemyKind.Cultist;
                return RogueEnemyKind.Wraith;
            }

            if (Level == 3)
            {
                if (roll < 10) return RogueEnemyKind.Rat;
                if (roll < 28) return RogueEnemyKind.Goblin;
                if (roll < 50) return RogueEnemyKind.Skeleton;
                if (roll < 68) return RogueEnemyKind.Cultist;
                if (roll < 84) return RogueEnemyKind.Wraith;
                return RogueEnemyKind.Brute;
            }

            if (roll < 8) return RogueEnemyKind.Rat;
            if (roll < 22) return RogueEnemyKind.Goblin;
            if (roll < 40) return RogueEnemyKind.Skeleton;
            if (roll < 58) return RogueEnemyKind.Cultist;
            if (roll < 74) return RogueEnemyKind.Wraith;
            return RogueEnemyKind.Brute;
        }

        /// <summary>
        /// Creates the enemy using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The rogue enemy</returns>
        private RogueEnemy CreateEnemy(RogueEnemyKind kind, float x, float y)
        {
            int floorBonus = Math.Max(0, Level - 1);
            int health;
            int damage;
            float speed;
            int experience;
            int gold;
            int score;
            float aggro;
            float contact;
            float radius;
            bool ranged = false;
            float rangedRange = 0f;
            float rangedCooldown = 0f;
            float rangedTimer = 0f;

            switch (kind)
            {
                case RogueEnemyKind.Skeleton:
                    health = 6 + floorBonus;
                    damage = 2;
                    speed = 56f;
                    experience = 12;
                    gold = 5 + Level;
                    score = 50;
                    aggro = 280f;
                    contact = 34f;
                    radius = 14f;
                    break;
                case RogueEnemyKind.Cultist:
                    health = 5 + floorBonus;
                    damage = 2;
                    speed = 50f;
                    experience = 11;
                    gold = 6 + Level;
                    score = 55;
                    aggro = 340f;
                    contact = 30f;
                    radius = 14f;
                    ranged = true;
                    rangedRange = 320f;
                    rangedCooldown = 2.2f;
                    rangedTimer = 1.1f;
                    break;
                case RogueEnemyKind.Brute:
                    health = 11 + floorBonus * 2;
                    damage = 3;
                    speed = 40f;
                    experience = 20;
                    gold = 10 + Level * 2;
                    score = 90;
                    aggro = 260f;
                    contact = 38f;
                    radius = 16f;
                    break;
                case RogueEnemyKind.Boss:
                    health = 42 + floorBonus * 6;
                    damage = 4;
                    speed = 46f;
                    experience = 100;
                    gold = 60;
                    score = 500;
                    aggro = 520f;
                    contact = 46f;
                    radius = 22f;
                    ranged = true;
                    rangedRange = 360f;
                    rangedCooldown = 3f;
                    rangedTimer = 1.4f;
                    break;
                case RogueEnemyKind.Rat:
                    health = 2 + floorBonus / 2;
                    damage = 1;
                    speed = 96f;
                    experience = 5;
                    gold = 1 + Level;
                    score = 18;
                    aggro = 350f;
                    contact = 28f;
                    radius = 10f;
                    break;
                case RogueEnemyKind.Wraith:
                    health = 5 + floorBonus;
                    damage = 2;
                    speed = 62f;
                    experience = 14;
                    gold = 7 + Level;
                    score = 70;
                    aggro = 380f;
                    contact = 30f;
                    radius = 13f;
                    ranged = true;
                    rangedRange = 340f;
                    rangedCooldown = 2.0f;
                    rangedTimer = 0.75f;
                    break;
                default:
                    health = 4 + floorBonus;
                    damage = 1;
                    speed = 74f;
                    experience = 8;
                    gold = 3 + Level;
                    score = 35;
                    aggro = 300f;
                    contact = 34f;
                    radius = 14f;
                    break;
            }

            return new RogueEnemy
            {
                X = x,
                Y = y,
                Kind = (int) kind,
                Type = kind,
                Health = health,
                MaxHealth = health,
                AttackDamage = damage,
                MoveSpeed = speed,
                Experience = experience,
                GoldDrop = gold,
                ScoreValue = score,
                AggroRange = aggro,
                ContactRange = contact,
                Radius = radius,
                RangedAttack = ranged,
                RangedRange = rangedRange,
                RangedCooldown = rangedCooldown,
                RangedTimer = rangedTimer,
                PatrolX = _floorRandom.Range(0, 2) == 0 ? 1f : -1f
            };
        }

        /// <summary>
        /// Gains the gold using the specified base amount
        /// </summary>
        /// <param name="baseAmount">The base amount</param>
        /// <returns>The amount</returns>
        private int GainGold(int baseAmount)
        {
            if (baseAmount <= 0)
            {
                return 0;
            }

            int amount = (int) Math.Ceiling(baseAmount * (1f + GoldBonusPercent / 100f));
            Gold += amount;
            return amount;
        }

        /// <summary>
        /// Emits the event using the specified game event
        /// </summary>
        /// <param name="gameEvent">The game event</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="kill">The kill</param>
        /// <param name="boss">The boss</param>
        private void EmitEvent(RogueEvent gameEvent, float x, float y, bool kill = false, bool boss = false)
        {
            LastEvent = gameEvent;
            LastEventX = x;
            LastEventY = y;
            LastEventKill = kill;
            LastEventBoss = boss;
            _eventSerial++;
        }

        /// <summary>
        /// Adds the effect using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="radius">The radius</param>
        /// <param name="duration">The duration</param>
        /// <param name="kind">The kind</param>
        private void AddEffect(float x, float y, float radius, float duration, RogueEffectKind kind)
        {
            _effects.Add(new RogueEffect
            {
                X = x,
                Y = y,
                Radius = radius,
                Life = duration,
                MaxLife = duration,
                Kind = kind
            });
        }

        /// <summary>
        /// Adds the floating text using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="text">The text</param>
        /// <param name="color">The color</param>
        /// <param name="literal">The literal</param>
        /// <param name="args">The args</param>
        private void AddFloatingText(float x, float y, string text, Color color, bool literal, params object[] args)
        {
            _floatingTexts.Add(new RogueFloatingText
            {
                X = x,
                Y = y,
                Text = text ?? string.Empty,
                Literal = literal,
                Args = args ?? Array.Empty<object>(),
                Color = color,
                Life = 0.9f,
                MaxLife = 0.9f
            });
        }

        /// <summary>
        /// Notifies the key
        /// </summary>
        /// <param name="key">The key</param>
        /// <param name="args">The args</param>
        private void Notify(string key, params object[] args)
        {
            _notificationKey = key ?? string.Empty;
            _notificationArgs = args ?? Array.Empty<object>();
            _notificationTimer = 2.4f;
        }

        /// <summary>
        /// Distances the squared using the specified x 1
        /// </summary>
        /// <param name="x1">The </param>
        /// <param name="y1">The </param>
        /// <param name="x2">The </param>
        /// <param name="y2">The </param>
        /// <returns>The float</returns>
        private static float DistanceSquared(float x1, float y1, float x2, float y2)
        {
            float dx = x2 - x1;
            float dy = y2 - y1;
            return dx * dx + dy * dy;
        }

        /// <summary>
        /// Normalizes the menus
        /// </summary>
        private void NormalizeMenus()
        {
            if (MainMenu.Count > 0)
            {
                MainMenu.Select(0);
            }
        }
    }
}
