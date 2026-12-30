// --------------------------------------------------------------------------
//  File: WeaponsAndCombatTests.cs
//  Alis: INFERNAL PROTOCOL - arsenal, mods, projectiles, damage, weak points, resources and explosions
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Linq;
using Xunit;

namespace Alis.Sample.InfernalProtocol.Test
{
    /// <summary>
    /// The weapons and combat tests class
    /// </summary>
    public class WeaponsAndCombatTests
    {
        /// <summary>
        /// Dummies the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="kind">The kind</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="facing">The facing</param>
        /// <param name="health">The health</param>
        /// <returns>The </returns>
        private static Enemy Dummy(InfernalGame game, EnemyKind kind, float x, float y, float facing = (float)Math.PI, float health = 5000f)
        {
            Enemy e = InfernalTestSupport.SpawnEnemyAt(game, kind, x, y, facing);
            e.State = EnemyAIState.Staggered;
            e.AnimState = EnemyAnimState.Staggered;
            e.StaggerTimer = 999f;
            e.AttackCooldown = 999f;
            e.MaxHealth = health;
            e.Health = health;
            e.StaggerCooldown = 0f;
            return e;
        }

        /// <summary>
        /// Aims the east using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private static void AimEast(InfernalGame game)
        {
            InfernalTestSupport.Teleport(game, 3.0f, 16.5f, 0f);
            game.Player.Pitch = 0f;
        }

        /// <summary>
        /// Selects the weapon using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="id">The id</param>
        /// <param name="mod">The mod</param>
        private static void SelectWeapon(InfernalGame game, WeaponId id, int mod = 0)
        {
            Assert.True(game.Resources.HasWeapon(id));
            Assert.True(game.Weapons.SwitchTo(game.Resources, id, true));
            game.Resources.SetActiveMod(id, mod);
            game.Weapons.CurrentRuntime.FireCooldown = 0f;
            game.Weapons.CurrentRuntime.State = WeaponAnimState.Idle;
        }

        /// <summary>
        /// Tests that arsenal should expose eight weapons magazines mods and sprite sheets
        /// </summary>
        [Fact]
        public void Arsenal_ShouldExposeEightWeaponsMagazinesModsAndSpriteSheets()
        {
            Assert.Equal(8, WeaponCatalog.Count);
            Assert.Equal(8, GameConfig.WeaponCount);
            Assert.Equal(WeaponId.CombatShotgun, WeaponCatalog.Get(WeaponId.CombatShotgun).Id);
            Assert.Equal("COMBAT SHOTGUN", WeaponCatalog.Get(WeaponId.CombatShotgun).Name);
            Assert.Equal(8, WeaponCatalog.Get(WeaponId.CombatShotgun).MagazineSize);
            Assert.Equal(12, WeaponCatalog.Get(WeaponId.SuperShotgun).Pellets);
            Assert.Equal(2, WeaponCatalog.Get(WeaponId.SuperShotgun).MagazineSize);
            Assert.Equal("EXPLOSIVE GRENADE", WeaponCatalog.Get(WeaponId.CombatShotgun).Mod0Name);
            Assert.Equal("AUTO FIRE", WeaponCatalog.Get(WeaponId.CombatShotgun).Mod1Name);
            Assert.Equal("PRECISION BOLT", WeaponCatalog.Get(WeaponId.HeavyAssaultRifle).Mod0Name);
            Assert.Equal("MICRO MISSILES", WeaponCatalog.Get(WeaponId.HeavyAssaultRifle).Mod1Name);
            Assert.Equal("HEAT BLAST", WeaponCatalog.Get(WeaponId.PlasmaRifle).Mod0Name);
            Assert.Equal("ENERGY SHIELD", WeaponCatalog.Get(WeaponId.PlasmaRifle).Mod1Name);
            Assert.Equal("REMOTE DETONATION", WeaponCatalog.Get(WeaponId.RocketLauncher).Mod0Name);
            Assert.Equal("LOCK-ON BURST", WeaponCatalog.Get(WeaponId.RocketLauncher).Mod1Name);
            Assert.Equal("MEAT HOOK", WeaponCatalog.Get(WeaponId.SuperShotgun).Mod0Name);
            Assert.Equal("CHAIN HOOK", WeaponCatalog.Get(WeaponId.SuperShotgun).Mod1Name);
            Assert.Equal("DESTROYER BLADE", WeaponCatalog.Get(WeaponId.Ballista).Mod0Name);
            Assert.Equal("HEAVY BOLT", WeaponCatalog.Get(WeaponId.Ballista).Mod1Name);
            Assert.Equal("GUN SHIELD", WeaponCatalog.Get(WeaponId.Chaingun).Mod0Name);
            Assert.Equal("MOBILE TURRET", WeaponCatalog.Get(WeaponId.Chaingun).Mod1Name);
            Assert.Equal(2, WeaponCatalog.Get(WeaponId.AbyssalCannon).MagazineSize);
            Assert.True(WeaponCatalog.Get(WeaponId.AbyssalCannon).Damage > 200f);
            Assert.True(WeaponCatalog.Get(WeaponId.RocketLauncher).ExplosiveRadius > 2f);
            foreach (WeaponDefinition def in WeaponCatalog.All)
            {
                Assert.StartsWith("Weapons/", def.SpriteSheet);
                Assert.EndsWith(".bmp", def.SpriteSheet);
                Assert.False(string.IsNullOrWhiteSpace(def.Name));
                Assert.True(def.MagazineSize > 0);
                Assert.True(def.Damage > 0f);
                Assert.False(string.IsNullOrWhiteSpace(def.Mod0Name));
                Assert.False(string.IsNullOrWhiteSpace(def.Mod1Name));
            }

            InfernalGame game = InfernalTestSupport.NewGame();
            Assert.True(game.Resources.HasWeapon(WeaponId.CombatShotgun));
            Assert.True(game.Resources.HasWeapon(WeaponId.HeavyAssaultRifle));
            Assert.False(game.Resources.HasWeapon(WeaponId.Ballista));
            Assert.False(game.TrySelectWeaponSlot((int)WeaponId.Ballista));
            Assert.Contains(game.Notifications, n => n.Text.Contains("LOCKED"));
            game.UnlockAllWeaponsAndMods();
            Assert.Equal(8, game.Resources.UnlockedWeaponCount);
            Assert.True(game.Resources.IsModUnlocked(WeaponId.AbyssalCannon, 0));
            Assert.True(game.Resources.IsModUnlocked(WeaponId.AbyssalCannon, 1));
            Assert.True(game.TrySelectWeaponSlot((int)WeaponId.PlasmaRifle));
            Assert.Equal(WeaponId.CombatShotgun, game.Weapons.Previous);
            Assert.False(game.TrySelectWeaponSlot(-1));
            Assert.False(game.TrySelectWeaponSlot(99));
        }

        /// <summary>
        /// Tests that weapon manager should switch equip reload animate and respect magazines
        /// </summary>
        [Fact]
        public void WeaponManager_ShouldSwitchEquipReloadAnimateAndRespectMagazines()
        {
            InfernalGame game = InfernalTestSupport.NewGame();
            game.UnlockAllWeaponsAndMods();
            game.DebugGodMode = true;
            AimEast(game);
            Assert.Equal(WeaponId.CombatShotgun, game.Weapons.Current);
            Assert.Equal(WeaponAnimState.Idle, game.Weapons.AnimState);
            Assert.Equal(0, game.Weapons.FrameIndex);
            Assert.Equal(8, game.Weapons.CurrentRuntime.MagazineAmmo);

            // Equip transition uses frame 3 and blocks firing until complete.
            Assert.True(game.Weapons.SwitchTo(game.Resources, WeaponId.PlasmaRifle));
            Assert.Equal(WeaponAnimState.Equipping, game.Weapons.AnimState);
            Assert.Equal(3, game.Weapons.FrameIndex);
            Assert.False(game.TryUseWeapon(false));
            game.Weapons.Update(0.1f, game.Resources);
            Assert.True(game.Weapons.IsSwitching);
            game.Weapons.Update(0.25f, game.Resources);
            Assert.Equal(WeaponAnimState.Idle, game.Weapons.AnimState);
            Assert.Equal(0, game.Weapons.FrameIndex);

            // Switching uses previous weapon.
            Assert.True(game.Weapons.SwitchPrevious(game.Resources));
            Assert.Equal(WeaponId.CombatShotgun, game.Weapons.Current);
            game.Weapons.Update(0.4f, game.Resources);
            Assert.Equal(WeaponId.PlasmaRifle, game.Weapons.Previous);

            // Firing consumes a round, sets firing/recoil frames and cooldown.
            float reserveBefore = game.Resources.Ammo;
            Assert.True(game.TryUseWeapon(false));
            Assert.Equal(7, game.Weapons.CurrentRuntime.MagazineAmmo);
            Assert.Equal(reserveBefore, game.Resources.Ammo, 2);
            Assert.True(game.Weapons.CurrentRuntime.FireCooldown > 0f);
            Assert.True(game.Weapons.FrameIndex == 1 || game.Weapons.FrameIndex == 0);
            Assert.False(game.TryUseWeapon(false));
            game.Weapons.Update(0.2f, game.Resources);
            int shots = 0;
            while (game.Weapons.CurrentRuntime.MagazineAmmo > 0 && shots++ < 20)
            {
                game.Weapons.CurrentRuntime.FireCooldown = 0f;
                game.Weapons.CurrentRuntime.State = WeaponAnimState.Idle;
                Assert.True(game.TryUseWeapon(false));
                game.Weapons.Update(0.2f, game.Resources);
            }

            Assert.Equal(0, game.Weapons.CurrentRuntime.MagazineAmmo);
            // Empty magazine triggers reload automatically through the game loop.
            game.Update(1f / 60f);
            Assert.True(game.Weapons.IsReloading);
            Assert.Equal(2, game.Weapons.FrameIndex);
            float reserveDuringReload = game.Resources.Ammo;
            InfernalTestSupport.Step(game, 1.3f);
            Assert.False(game.Weapons.IsReloading);
            Assert.Equal(8, game.Weapons.CurrentRuntime.MagazineAmmo);
            Assert.True(game.Resources.Ammo < reserveDuringReload);

            // Manual reload cancellation and ammo limits.
            game.Weapons.CurrentRuntime.MagazineAmmo = 2;
            game.Resources.SetAmmo(3f);
            Assert.True(game.Weapons.BeginReload(game.Resources));
            game.Weapons.CancelReload();
            Assert.Equal(WeaponAnimState.Idle, game.Weapons.AnimState);
            Assert.Equal(2, game.Weapons.CurrentRuntime.MagazineAmmo);
            Assert.True(game.Weapons.BeginReload(game.Resources));
            InfernalTestSupport.Step(game, 1.3f);
            Assert.Equal(5, game.Weapons.CurrentRuntime.MagazineAmmo);
            Assert.Equal(0f, game.Resources.Ammo, 2);
            Assert.False(game.Weapons.BeginReload(game.Resources));
            game.Resources.SetAmmo(0f);
            game.Weapons.CurrentRuntime.MagazineAmmo = 0;
            game.Weapons.CurrentRuntime.FireCooldown = 0f;
            game.Update(1f / 60f);
            game.Weapons.CurrentRuntime.FireCooldown = 0f;
            Assert.False(game.TryUseWeapon(false));
            Assert.Contains("empty", game.DrainSoundCues());

            // Keyboard slot selection and Q switch.
            game.OnKeyPressed(ConsoleKey.D3);
            InfernalTestSupport.Step(game, 0.35f);
            game.OnKeyReleased(ConsoleKey.D3);
            Assert.Equal(WeaponId.PlasmaRifle, game.Weapons.Current);
            game.OnKeyPressed(ConsoleKey.Q);
            InfernalTestSupport.Step(game, 0.35f);
            game.OnKeyReleased(ConsoleKey.Q);
            Assert.Equal(WeaponId.CombatShotgun, game.Weapons.Current);

            // Mod toggle key cycles between both modifications.
            game.OnKeyPressed(game.Settings.GetKey(PlayerAction.Special));
            game.Update(1f / 60f);
            game.OnKeyReleased(game.Settings.GetKey(PlayerAction.Special));
            Assert.Equal(1, game.Resources.GetActiveMod(WeaponId.CombatShotgun));
            Assert.Contains("AUTO FIRE", game.CurrentModName());
            game.OnKeyPressed(game.Settings.GetKey(PlayerAction.Special));
            game.Update(1f / 60f);
            game.OnKeyReleased(game.Settings.GetKey(PlayerAction.Special));
            Assert.Equal(0, game.Resources.GetActiveMod(WeaponId.CombatShotgun));
            Assert.Equal("EXPLOSIVE GRENADE", game.CurrentModName());
        }

        /// <summary>
        /// Tests that weapons should fire hitscan pellets and projectiles across the arsenal
        /// </summary>
        [Fact]
        public void Weapons_ShouldFireHitscanPelletsAndProjectilesAcrossTheArsenal()
        {
            // Shotgun pellets damage a target and leave muzzle feedback.
            InfernalGame shotgunGame = InfernalTestSupport.NewGame();
            shotgunGame.UnlockAllWeaponsAndMods();
            shotgunGame.DebugGodMode = true;
            AimEast(shotgunGame);
            Enemy target = Dummy(shotgunGame, EnemyKind.HellWalker, 4.35f, 16.5f);
            Assert.True(shotgunGame.TryUseWeapon(false));
            Assert.True(target.Health < target.MaxHealth);
            Assert.True(shotgunGame.Effects.WorldEffects.Any(e => e.Active));
            Assert.True(shotgunGame.Effects.ParticleCount > 0);
            Assert.True(shotgunGame.Notifications.Count >= 0);
            Assert.Contains("shotgun", shotgunGame.DrainSoundCues());
            Assert.True(shotgunGame.Statistics.ShotsFired == 1);

            // Grenade alt consumes a grenade and spawns a bouncing grenade projectile.
            SelectWeapon(shotgunGame, WeaponId.CombatShotgun, 0);
            int grenadesBefore = shotgunGame.Resources.Grenades;
            Assert.True(shotgunGame.TryUseWeapon(true));
            Assert.Equal(grenadesBefore - 1, shotgunGame.Resources.Grenades);
            Assert.Equal(1, shotgunGame.Projectiles.ActiveCount);

            // HAR normal hitscan, precision bolt high damage, micro missiles spawn two rockets.
            InfernalGame rifleGame = InfernalTestSupport.NewGame();
            rifleGame.UnlockAllWeaponsAndMods();
            rifleGame.DebugGodMode = true;
            AimEast(rifleGame);
            Enemy rifleTarget = Dummy(rifleGame, EnemyKind.HellWalker, 4.4f, 16.5f);
            SelectWeapon(rifleGame, WeaponId.HeavyAssaultRifle, 0);
            Assert.True(rifleGame.TryUseWeapon(false));
            float normalDamage = rifleTarget.MaxHealth - rifleTarget.Health;
            Assert.True(normalDamage > 1f);
            rifleGame.Weapons.CurrentRuntime.FireCooldown = 0f;
            rifleGame.Weapons.CurrentRuntime.State = WeaponAnimState.Idle;
            Assert.True(rifleGame.TryUseWeapon(true));
            float precisionDamage = rifleTarget.MaxHealth - rifleTarget.Health - normalDamage;
            Assert.True(precisionDamage > normalDamage * 1.5f);
            SelectWeapon(rifleGame, WeaponId.HeavyAssaultRifle, 1);
            Assert.True(rifleGame.TryUseWeapon(true));
            Assert.Equal(2, rifleGame.Projectiles.ActiveCount);
            InfernalTestSupport.Step(rifleGame, 0.25f);
            Assert.True(rifleTarget.Health < rifleTarget.MaxHealth - precisionDamage - normalDamage);

            // Plasma projectiles, heat blast and energy shield.
            InfernalGame plasmaGame = InfernalTestSupport.NewGame();
            plasmaGame.UnlockAllWeaponsAndMods();
            plasmaGame.DebugGodMode = true;
            AimEast(plasmaGame);
            Enemy plasmaTarget = Dummy(plasmaGame, EnemyKind.HellWalker, 4.2f, 16.5f);
            SelectWeapon(plasmaGame, WeaponId.PlasmaRifle, 1);
            Assert.True(plasmaGame.TryUseWeapon(false));
            Assert.Equal(ProjectileKind.Plasma, plasmaGame.Projectiles.ActiveProjectiles().First().Kind);
            InfernalTestSupport.Step(plasmaGame, 0.2f);
            Assert.True(plasmaTarget.Health < plasmaTarget.MaxHealth);
            plasmaGame.Weapons.CurrentRuntime.FireCooldown = 0f;
            plasmaGame.Weapons.CurrentRuntime.State = WeaponAnimState.Idle;
            Assert.True(plasmaGame.TryUseWeapon(true));
            Assert.True(plasmaGame.Weapons.ShieldActive);
            Assert.Equal(37, plasmaGame.Weapons.CurrentRuntime.MagazineAmmo);
            SelectWeapon(plasmaGame, WeaponId.PlasmaRifle, 0);
            float beforeHeat = plasmaTarget.Health;
            Assert.True(plasmaGame.TryUseWeapon(true));
            Assert.True(plasmaTarget.Health < beforeHeat - 20f);
            Assert.Contains(plasmaGame.Effects.WorldEffects, e => e.Active && e.Kind == WorldEffectKind.Explosion);

            // Rocket launcher: explosive AoE, remote detonation and lock-on homing.
            InfernalGame rocketGame = InfernalTestSupport.NewGame();
            rocketGame.UnlockAllWeaponsAndMods();
            rocketGame.DebugGodMode = true;
            AimEast(rocketGame);
            Enemy rocketTarget = Dummy(rocketGame, EnemyKind.ArmoredBrute, 4.35f, 16.5f);
            Enemy splashTarget = Dummy(rocketGame, EnemyKind.HellWalker, 4.2f, 17.5f);
            SelectWeapon(rocketGame, WeaponId.RocketLauncher, 1);
            Assert.True(rocketGame.TryUseWeapon(true));
            Projectile homing = rocketGame.Projectiles.ActiveProjectiles().First();
            Assert.Equal(ProjectileKind.Rocket, homing.Kind);
            Assert.True(homing.Homing);
            Assert.Equal(rocketTarget.RuntimeId, homing.HomingTargetId);
            InfernalTestSupport.Step(rocketGame, 0.35f);
            Assert.True(rocketTarget.Health < rocketTarget.MaxHealth);
            Assert.True(splashTarget.Health < splashTarget.MaxHealth, "Rocket explosion should deal area damage");
            SelectWeapon(rocketGame, WeaponId.RocketLauncher, 0);
            rocketGame.Enemies.Enemies.First(e => e == splashTarget).Position = new Vec2(4.8f, 16.7f);
            rocketTarget.Health = rocketTarget.MaxHealth;
            Assert.True(rocketGame.TryUseWeapon(false));
            Assert.True(rocketGame.Projectiles.LastActiveOfKind(ProjectileKind.Rocket, ProjectileOwner.Player) != null);
            Assert.True(rocketGame.TryUseWeapon(true));
            Assert.Equal(0, rocketGame.Projectiles.ActiveCount);
            Assert.True(rocketTarget.Health < rocketTarget.MaxHealth);

            // Super shotgun pellets and chainsaw-style close burst.
            InfernalGame ssgGame = InfernalTestSupport.NewGame();
            ssgGame.UnlockAllWeaponsAndMods();
            ssgGame.DebugGodMode = true;
            AimEast(ssgGame);
            Enemy ssgTarget = Dummy(ssgGame, EnemyKind.HellWalker, 4.25f, 16.5f);
            SelectWeapon(ssgGame, WeaponId.SuperShotgun, 0);
            Assert.True(ssgGame.TryUseWeapon(false));
            float ssgDamage = ssgTarget.MaxHealth - ssgTarget.Health;
            Assert.True(ssgDamage > 40f);
            Assert.Equal(1, ssgGame.Weapons.CurrentRuntime.MagazineAmmo);
            Assert.Contains("super_shotgun", ssgGame.DrainSoundCues());

            // Ballista projectile and piercing destroyer blade.
            InfernalGame ballistaGame = InfernalTestSupport.NewGame();
            ballistaGame.UnlockAllWeaponsAndMods();
            ballistaGame.DebugGodMode = true;
            AimEast(ballistaGame);
            Enemy first = Dummy(ballistaGame, EnemyKind.ArmoredBrute, 4.25f, 16.5f);
            Enemy second = Dummy(ballistaGame, EnemyKind.ArmoredBrute, 5.15f, 16.5f);
            SelectWeapon(ballistaGame, WeaponId.Ballista, 0);
            Assert.True(ballistaGame.TryUseWeapon(true));
            Projectile blade = ballistaGame.Projectiles.ActiveProjectiles().First();
            Assert.True(blade.Piercing);
            InfernalTestSupport.Step(ballistaGame, 0.14f);
            Assert.True(first.Health < first.MaxHealth);
            Assert.True(second.Health < second.MaxHealth, "Destroyer blade should pierce both enemies");

            // Chaingun hitscan, gun shield and mobile turret.
            InfernalGame chaingunGame = InfernalTestSupport.NewGame();
            chaingunGame.UnlockAllWeaponsAndMods();
            chaingunGame.DebugGodMode = true;
            AimEast(chaingunGame);
            Enemy chainTarget = Dummy(chaingunGame, EnemyKind.HellWalker, 4.3f, 16.5f);
            SelectWeapon(chaingunGame, WeaponId.Chaingun, 0);
            Assert.True(chaingunGame.TryUseWeapon(false));
            Assert.True(chainTarget.Health < chainTarget.MaxHealth);
            chaingunGame.Weapons.CurrentRuntime.FireCooldown = 0f;
            chaingunGame.Weapons.CurrentRuntime.State = WeaponAnimState.Idle;
            Assert.True(chaingunGame.TryUseWeapon(true));
            Assert.True(chaingunGame.Weapons.ShieldActive);
            SelectWeapon(chaingunGame, WeaponId.Chaingun, 1);
            float beforeTurret = chainTarget.Health;
            Assert.True(chaingunGame.TryUseWeapon(true));
            Assert.True(chainTarget.Health < beforeTurret);

            // Abyssal cannon limited ammo, spectacular explosion and overcharge.
            InfernalGame cannonGame = InfernalTestSupport.NewGame();
            cannonGame.UnlockAllWeaponsAndMods();
            cannonGame.DebugGodMode = true;
            AimEast(cannonGame);
            Enemy bossDummy = Dummy(cannonGame, EnemyKind.ArmoredBrute, 4.25f, 16.5f);
            Enemy bossDummy2 = Dummy(cannonGame, EnemyKind.HellWalker, 4.2f, 17.4f);
            SelectWeapon(cannonGame, WeaponId.AbyssalCannon, 1);
            Assert.Equal(2, cannonGame.Weapons.CurrentRuntime.MagazineAmmo);
            Assert.True(cannonGame.TryUseWeapon(true));
            Assert.Equal(1, cannonGame.Weapons.CurrentRuntime.MagazineAmmo);
            Assert.Equal(ProjectileKind.AbyssalCannon, cannonGame.Projectiles.ActiveProjectiles().First().Kind);
            Assert.True(cannonGame.Projectiles.ActiveProjectiles().First().ExplosiveRadius >= 5f);
            Assert.Equal(WeaponAnimState.Special, cannonGame.Weapons.CurrentRuntime.State);
            InfernalTestSupport.Step(cannonGame, 0.2f);
            Assert.True(bossDummy.Health < bossDummy.MaxHealth - 100f);
            Assert.True(bossDummy2.Health < bossDummy2.MaxHealth);
            Assert.Contains(cannonGame.Effects.WorldEffects, e => e.Active && e.Kind == WorldEffectKind.Explosion);
            Assert.Contains("cannon", cannonGame.DrainSoundCues());
        }

        /// <summary>
        /// Tests that super shotgun meat hook should latch enemies cones and grapple features
        /// </summary>
        [Fact]
        public void SuperShotgun_MeatHook_ShouldLatchEnemiesConesAndGrappleFeatures()
        {
            InfernalGame game = InfernalTestSupport.NewGame();
            game.UnlockAllWeaponsAndMods();
            game.DebugGodMode = true;
            AimEast(game);
            Enemy enemy = Dummy(game, EnemyKind.ArmoredBrute, 4.7f, 16.5f);
            SelectWeapon(game, WeaponId.SuperShotgun, 0);
            Vec2 start = game.Player.Position;
            Assert.True(game.TryFireMeatHook(false));
            Assert.True(game.MeatHookActive);
            Assert.Same(enemy, game.MeatHookEnemy);
            InfernalTestSupport.Step(game, 0.35f);
            Assert.True(game.Player.Position.X > start.X + 0.4f, "Meat hook should pull the player toward the target");
            InfernalTestSupport.Step(game, 0.8f);
            Assert.False(game.MeatHookActive);
            Assert.Null(game.MeatHookEnemy);

            // Grapple point is targeted by the hook as well and gives an upward release impulse.
            game.Enemies.Reset();
            game.Projectiles.Reset();
            game.Map.AddFeature(new WorldFeature
            {
                Kind = WorldFeatureKind.GrapplePoint, Position = new Vec2(6.2f, 16.5f), Z = 2.1f, Radius = 0.8f, Active = true
            });
            InfernalTestSupport.Teleport(game, 3.0f, 16.5f, 0f);
            Assert.True(game.TryFireMeatHook(true));
            Assert.NotNull(game.MeatHookFeature);
            InfernalTestSupport.Step(game, 0.2f);
            Assert.True(game.Player.Position.X > 3.5f || game.Player.VelocityZ > 0f);
        }

        /// <summary>
        /// Tests that projectiles and explosions should collide explode pool and expire
        /// </summary>
        [Fact]
        public void ProjectilesAndExplosions_ShouldCollideExplodePoolAndExpire()
        {
            InfernalGame game = InfernalTestSupport.NewGame();
            game.DebugGodMode = true;
            AimEast(game);

            // Wall impact deactivates a plasma projectile and spawns sparks.
            Projectile plasma = game.Projectiles.Spawn(ProjectileKind.Plasma, ProjectileOwner.Player, new Vec2(5.2f, 14.5f), 1.3f,
                new Vec2(1f, 0f), 12f, 10f, 10f, DamageType.Plasma);
            InfernalTestSupport.Step(game, 0.15f);
            Assert.False(plasma.Active);

            // Enemy impact damages target and consumes projectile.
            Enemy target = Dummy(game, EnemyKind.HellWalker, 4.3f, 16.5f);
            Projectile bolt = game.Projectiles.Spawn(ProjectileKind.Plasma, ProjectileOwner.Player, new Vec2(3.0f, 16.5f), 1.4f,
                new Vec2(1f, 0f), 15f, 20f, 10f, DamageType.Plasma);
            InfernalTestSupport.Step(game, 0.15f);
            Assert.False(bolt.Active);
            Assert.True(target.Health < target.MaxHealth);
            Assert.True(game.Statistics.ShotsHit >= 1);

            // Enemy projectile hits the player unless invulnerable.
            game.DebugGodMode = false;
            game.Player.Reset(new Vec2(3.0f, 16.5f), 0f);
            game.Resources.RestoreState(100f, 0f, 50f, 50f, 2, 100f, 100f, 240f, 120f);
            Projectile enemyBolt = game.Projectiles.Spawn(ProjectileKind.EnemyFire, ProjectileOwner.Enemy, new Vec2(4.0f, 16.5f), 1.4f,
                new Vec2(-1f, 0f), 9f, 22f, 10f, DamageType.Fire);
            enemyBolt.OwnerId = 77;
            InfernalTestSupport.Step(game, 0.2f);
            Assert.True(game.Resources.Health < 100f);
            Assert.False(enemyBolt.Active);

            // Explosions apply radius falloff to multiple enemies and self damage.
            game.DebugGodMode = false;
            game.Player.Reset(new Vec2(3.0f, 16.5f), 0f);
            game.Resources.RestoreState(100f, 50f, 50f, 50f, 2, 100f, 100f, 240f, 120f);
            Enemy near = Dummy(game, EnemyKind.HellWalker, 4.3f, 16.5f);
            Enemy far = Dummy(game, EnemyKind.HellWalker, 4.6f, 17.7f);
            Enemy outside = Dummy(game, EnemyKind.HellWalker, 2.2f, 14.2f);
            float beforeNear = near.Health, beforeFar = far.Health, beforeOut = outside.Health;
            int effectCountBefore = game.Effects.ActiveWorldEffects;
            game.HandleExplosion(new Vec2(4.2f, 16.5f), 1f, 2.2f, 120f, DamageType.Explosive, true, new Color32(255, 140, 60));
            float nearDamage = beforeNear - near.Health;
            float farDamage = beforeFar - far.Health;
            Assert.True(nearDamage > farDamage && nearDamage > 0f);
            Assert.Equal(beforeOut, outside.Health, 2);
            Assert.True(game.Resources.Health < 100f, "Player close to own explosion takes reduced self damage");
            Assert.True(game.Effects.ActiveWorldEffects > effectCountBefore);
            Assert.True(game.Effects.ParticleCount > 0);
            Assert.True(game.Effects.Lighting.ActiveCount > 0);
            Assert.Contains("explosion", game.DrainSoundCues());

            // Lifetime/range expiry deactivates projectiles and pool returns null when full.
            Projectile shortShot = game.Projectiles.Spawn(ProjectileKind.Plasma, ProjectileOwner.Player, new Vec2(2.2f, 14.5f), 1.4f,
                new Vec2(-1f, 0f), 12f, 5f, 1.2f, DamageType.Plasma);
            InfernalTestSupport.Step(game, 0.35f);
            Assert.False(shortShot.Active);
            game.Projectiles.Reset();
            int spawned = 0;
            for (int i = 0; i < GameConfig.MaxProjectiles; i++)
            {
                if (game.Projectiles.Spawn(ProjectileKind.Plasma, ProjectileOwner.Enemy, new Vec2(3.5f, 14.5f), 1.2f, new Vec2(0f, 1f), 1f, 1f, 50f, DamageType.Plasma) != null) spawned++;
            }

            Assert.Equal(GameConfig.MaxProjectiles, spawned);
            Assert.Null(game.Projectiles.Spawn(ProjectileKind.Plasma, ProjectileOwner.Enemy, new Vec2(3.5f, 14.5f), 1.2f, new Vec2(0f, 1f), 1f, 1f, 50f, DamageType.Plasma));
            Assert.Equal(GameConfig.MaxProjectiles, game.Projectiles.ActiveCount);
            game.Projectiles.Reset();
            Assert.Equal(0, game.Projectiles.ActiveCount);
        }

        /// <summary>
        /// Tests that damage and resources should handle armor weak points shield stagger and pickups
        /// </summary>
        [Fact]
        public void DamageAndResources_ShouldHandleArmorWeakPointsShieldStaggerAndPickups()
        {
            InfernalGame game = InfernalTestSupport.NewGame();
            Assert.Equal(100f, game.Resources.Health, 2);
            Assert.Equal(96f, game.Resources.Ammo, 2);
            Assert.Equal(60f, game.Resources.Fuel, 2);
            Assert.Equal(3, game.Resources.Grenades);
            game.Resources.SetArmor(50f);
            float lost = game.Resources.ApplyDamage(20f);
            Assert.Equal(20f * (1f - GameConfig.ArmorAbsorb), lost, 2);
            Assert.Equal(50f - 20f * GameConfig.ArmorAbsorb, game.Resources.Armor, 2);
            secondHalfOfResourcesTest(game);
        }

        /// <summary>
        /// Seconds the half of resources test using the specified game
        /// </summary>
        /// <param name="game">The game</param>
        private static void secondHalfOfResourcesTest(InfernalGame game)
        {
            Assert.True(game.Resources.ApplyPickup(PickupKind.Health, 100f));
            Assert.Equal(game.Resources.MaxHealth, game.Resources.Health, 2);
            Assert.False(game.Resources.ApplyPickup(PickupKind.Health, 50f));
            Assert.True(game.Resources.AddArmor(200f) > 0f);
            Assert.Equal(game.Resources.MaxArmor, game.Resources.Armor, 2);
            Assert.True(game.Resources.AddAmmo(500f) > 0f);
            Assert.Equal(game.Resources.MaxAmmo, game.Resources.Ammo, 2);
            Assert.True(game.Resources.AddFuel(500f) > 0f);
            Assert.Equal(game.Resources.MaxFuel, game.Resources.Fuel, 2);
            Assert.True(game.Resources.ConsumeGrenade());
            Assert.Equal(2, game.Resources.Grenades);
            game.Resources.AddGrenades(9);
            Assert.Equal(game.Resources.MaxGrenades, game.Resources.Grenades);
            Assert.False(game.Resources.ConsumeAmmo(99999f));
            Assert.False(game.Resources.ConsumeFuel(99999f));

            // Damage to player applies difficulty, shield and death flow.
            InfernalGame hard = InfernalTestSupport.NewGame(Difficulty.Hard);
            hard.DebugGodMode = false;
            hard.Resources.SetArmor(0f);
            hard.Resources.SetHealth(100f);
            hard.DamageSystem.DamagePlayer(hard, 20f, DamageType.Melee, Vec2.Zero);
            Assert.True(hard.Resources.Health < 100f - 20f);
            hard.Player.Reset(new Vec2(3f, 16.5f), 0f);
            hard.Resources.SetHealth(100f);
            hard.DebugGodMode = true;
            float godHealth = hard.Resources.Health;
            hard.DamageSystem.DamagePlayer(hard, 30f, DamageType.Melee, Vec2.Zero);
            Assert.Equal(godHealth, hard.Resources.Health, 2);
            hard.DebugGodMode = false;
            hard.Resources.SetHealth(10f);
            hard.Resources.SetArmor(0f);
            hard.DamageSystem.DamagePlayer(hard, 100f, DamageType.Melee, Vec2.Zero);
            Assert.True(hard.Player.IsDead);
            Assert.True(hard.Resources.IsDead);
            Assert.Equal(1, hard.Statistics.Deaths);
            InfernalTestSupport.Step(hard, GameConfig.ResultsDelay + 0.2f);
            Assert.Equal(GameScreen.Results, hard.Screen);
            Assert.False(hard.LastVictory);

            // Front armor, back weak point, stagger threshold and Dread Lord shield.
            InfernalGame combat = InfernalTestSupport.NewGame();
            combat.DebugGodMode = true;
            Enemy brute = Dummy(combat, EnemyKind.ArmoredBrute, 4.2f, 16.5f, (float)Math.PI, 400f);
            brute.State = EnemyAIState.Chase;
            DamageResult front = combat.DamageSystem.DamageEnemy(combat, brute, new DamageInfo
            {
                Amount = 50f, Type = DamageType.Bullet, Origin = new Vec2(3f, 16.5f), FromPlayer = true
            });
            Assert.True(front.ArmorReduced);
            Assert.Equal(50f * 0.34f, front.Applied, 1);
            float healthAfterFront = brute.Health;
            DamageResult back = combat.DamageSystem.DamageEnemy(combat, brute, new DamageInfo
            {
                Amount = 50f, Type = DamageType.Bullet, Origin = new Vec2(5.5f, 16.5f), FromPlayer = true, IsWeakPoint = true
            });
            Assert.False(back.ArmorReduced);
            Assert.True(back.WeakPointHit);
            Assert.Equal(50f * 2.05f, back.Applied, 1);
            Assert.True(brute.Health < healthAfterFront);
            Assert.True(combat.Statistics.WeakPointHits >= 1);

            Enemy staggeree = Dummy(combat, EnemyKind.HellWalker, 4.2f, 16.5f, 0f, 100f);
            staggeree.State = EnemyAIState.Chase;
            DamageResult stun = combat.DamageSystem.DamageEnemy(combat, staggeree, new DamageInfo
            {
                Amount = 70f, Type = DamageType.Bullet, Origin = new Vec2(3f, 16.5f), FromPlayer = true
            });
            Assert.True(stun.Staggered);
            Assert.True(staggeree.IsStaggered);
            Assert.Equal(EnemyAIState.Staggered, staggeree.State);
            Assert.Equal(1, combat.Statistics.Staggers);

            Enemy dread = Dummy(combat, EnemyKind.DreadLord, 4.2f, 16.5f, 0f, 1000f);
            dread.State = EnemyAIState.Chase;
            Assert.True(dread.Shield > 0f);
            DamageResult shielded = combat.DamageSystem.DamageEnemy(combat, dread, new DamageInfo
            {
                Amount = 100f, Type = DamageType.Bullet, Origin = new Vec2(3f, 16.5f), FromPlayer = true
            });
            Assert.True(shielded.ShieldBlocked);
            Assert.True(dread.Health > 1000f - 100f);
            Assert.True(dread.Shield < 80f);

            // Arachnoid destructible cannon weak point disables ranged attacks.
            Enemy spider = Dummy(combat, EnemyKind.Arachnoid, 4.2f, 16.5f, 0f, 800f);
            Assert.True(spider.IsRanged);
            Assert.True(EnemyWeakPoints.IsWeakPointHit(spider, new Vec2(3f, 16.5f), 0.85f, Vec2.UnitX));
            DamageResult cannonHit = combat.DamageSystem.DamageEnemy(combat, spider, new DamageInfo
            {
                Amount = 60f, Type = DamageType.Bullet, Origin = new Vec2(3f, 16.5f), FromPlayer = true, IsWeakPoint = true
            });
            Assert.True(cannonHit.WeakPointHit);
            Assert.True(spider.WeaponDestroyed);
            Assert.False(spider.IsRanged);
            Assert.Contains(combat.Notifications, n => n.Text.Contains("ARACHNOID"));

            // Cacodemon eye and boss core weak points are detected by aim height.
            Enemy caco = Dummy(combat, EnemyKind.Cacodemon, 4.2f, 16.5f, 0f, 200f);
            Assert.True(EnemyWeakPoints.IsWeakPointHit(caco, new Vec2(3f, 16.5f), 1.1f, Vec2.UnitX));
            Assert.False(EnemyWeakPoints.IsWeakPointHit(caco, new Vec2(3f, 16.5f), 0.2f, Vec2.UnitX));
            Enemy boss = combat.Enemies.SpawnBoss(combat, BossKind.AbyssalTitan, new Vec2(4.5f, 16.5f), 0f);
            Assert.NotNull(boss);
            Assert.Equal(WeakPointKind.Core, EnemyWeakPoints.GetWeakPointKind(boss));
            Assert.True(EnemyWeakPoints.IsWeakPointHit(boss, new Vec2(3f, 16.5f), 1.6f, Vec2.UnitX));
            Assert.False(EnemyWeakPoints.IsWeakPointHit(boss, new Vec2(3f, 16.5f), boss.Height + 1f, Vec2.UnitX));

            // World pickups are collected only when useful and trigger feedback.
            InfernalTestSupport.Teleport(combat, 3.2f, 16.5f, 0f);
            combat.Resources.SetHealth(40f);
            PickupEntity health = combat.Map.AddPickup(PickupKind.Health, 3.5f, 16.5f, 25f);
            combat.Update(1f / 60f);
            Assert.False(health.Active);
            Assert.True(combat.Resources.Health > 40f);
            Assert.Contains("pickup", combat.DrainSoundCues());
        }
    }
}
