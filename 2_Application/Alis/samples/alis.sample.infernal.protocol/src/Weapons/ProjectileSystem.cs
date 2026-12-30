// --------------------------------------------------------------------------
//  File: ProjectileSystem.cs
//  Alis: INFERNAL PROTOCOL - pooled projectiles, collisions, explosions and remote detonation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The projectile class
    /// </summary>
    public sealed class Projectile
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active;
        /// <summary>
        /// The kind
        /// </summary>
        public ProjectileKind Kind;
        /// <summary>
        /// The owner
        /// </summary>
        public ProjectileOwner Owner;
        /// <summary>
        /// The position
        /// </summary>
        public Vec2 Position;
        /// <summary>
        /// The 
        /// </summary>
        public float Z;
        /// <summary>
        /// The unit
        /// </summary>
        public Vec2 Direction = Vec2.UnitX;
        /// <summary>
        /// The speed
        /// </summary>
        public float Speed;
        /// <summary>
        /// The damage
        /// </summary>
        public float Damage;
        /// <summary>
        /// The radius
        /// </summary>
        public float Radius = 0.18f;
        /// <summary>
        /// The range
        /// </summary>
        public float Range = 30f;
        /// <summary>
        /// The traveled
        /// </summary>
        public float Traveled;
        /// <summary>
        /// The age
        /// </summary>
        public float Age;
        /// <summary>
        /// The explosive radius
        /// </summary>
        public float ExplosiveRadius;
        /// <summary>
        /// The bullet
        /// </summary>
        public DamageType DamageType = DamageType.Bullet;
        /// <summary>
        /// The homing
        /// </summary>
        public bool Homing;
        /// <summary>
        /// The homing target id
        /// </summary>
        public int HomingTargetId = -1;
        /// <summary>
        /// The remote detonable
        /// </summary>
        public bool RemoteDetonable;
        /// <summary>
        /// The detonated
        /// </summary>
        public bool Detonated;
        /// <summary>
        /// The owner id
        /// </summary>
        public float OwnerId;
        /// <summary>
        /// The spin
        /// </summary>
        public float Spin;
        /// <summary>
        /// The trail timer
        /// </summary>
        public float TrailTimer;
        /// <summary>
        /// The piercing
        /// </summary>
        public bool Piercing;
        /// <summary>
        /// The exploded
        /// </summary>
        public bool Exploded;
        /// <summary>
        /// The list
        /// </summary>
        public List<int> HitTargets = new List<int>();
        /// <summary>
        /// The bounces
        /// </summary>
        public int Bounces;
        /// <summary>
        /// The base speed
        /// </summary>
        public float BaseSpeed;
        /// <summary>
        /// The gravity
        /// </summary>
        public float Gravity;
        /// <summary>
        /// The vertical velocity
        /// </summary>
        public float VerticalVelocity;
    }

    /// <summary>Fixed-capacity projectile pool with wall/actor collision and explosive detonation requests.</summary>
    public sealed class ProjectileSystem
    {
        /// <summary>
        /// The max projectiles
        /// </summary>
        private readonly Projectile[] _pool = new Projectile[GameConfig.MaxProjectiles];
        /// <summary>
        /// The next id
        /// </summary>
        private int _nextId = 1;
        /// <summary>
        /// The spawned
        /// </summary>
        private int _spawned;
        /// <summary>
        /// Gets the value of the spawned count
        /// </summary>
        public int SpawnedCount => _spawned;
        /// <summary>
        /// Gets the value of the active count
        /// </summary>
        public int ActiveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _pool.Length; i++) if (_pool[i] != null && _pool[i].Active) count++;
                return count;
            }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ProjectileSystem"/> class
        /// </summary>
        public ProjectileSystem()
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                _pool[i] = new Projectile { Id = 0 };
            }
        }

        /// <summary>
        /// Resets this instance
        /// </summary>
        public void Reset()
        {
            _nextId = 1;
            _spawned = 0;
            for (int i = 0; i < _pool.Length; i++)
            {
                _pool[i].Active = false;
                _pool[i].HitTargets.Clear();
            }
        }

        /// <summary>
        /// Spawns the kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="owner">The owner</param>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="direction">The direction</param>
        /// <param name="speed">The speed</param>
        /// <param name="damage">The damage</param>
        /// <param name="range">The range</param>
        /// <param name="damageType">The damage type</param>
        /// <param name="radius">The radius</param>
        /// <returns>The </returns>
        public Projectile Spawn(ProjectileKind kind, ProjectileOwner owner, Vec2 position, float z, Vec2 direction,
            float speed, float damage, float range, DamageType damageType, float radius = 0.18f)
        {
            Projectile p = null;
            for (int i = 0; i < _pool.Length; i++)
            {
                if (!_pool[i].Active) { p = _pool[i]; break; }
            }

            if (p == null) return null;
            p.Id = _nextId++;
            p.Active = true;
            p.Kind = kind;
            p.Owner = owner;
            p.Position = position;
            p.Z = z;
            p.Direction = direction.LengthSquared > 0.00001f ? direction.Normalized : Vec2.UnitX;
            p.Speed = speed;
            p.BaseSpeed = speed;
            p.Damage = damage;
            p.Radius = radius;
            p.Range = range;
            p.Traveled = 0f;
            p.Age = 0f;
            p.ExplosiveRadius = 0f;
            p.DamageType = damageType;
            p.Homing = false;
            p.HomingTargetId = -1;
            p.RemoteDetonable = false;
            p.Detonated = false;
            p.Piercing = false;
            p.Exploded = false;
            p.HitTargets.Clear();
            p.Bounces = 0;
            p.Gravity = 0f;
            p.VerticalVelocity = 0f;
            p.TrailTimer = 0f;
            p.Spin = 0f;
            _spawned++;
            return p;
        }

        /// <summary>
        /// Spawns the rocket using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="direction">The direction</param>
        /// <param name="damage">The damage</param>
        /// <param name="remote">The remote</param>
        /// <param name="homing">The homing</param>
        /// <param name="targetId">The target id</param>
        /// <returns>The </returns>
        public Projectile SpawnRocket(Vec2 position, float z, Vec2 direction, float damage, bool remote, bool homing, int targetId)
        {
            Projectile p = Spawn(ProjectileKind.Rocket, ProjectileOwner.Player, position, z, direction, 15f, damage, 34f, DamageType.Explosive, 0.2f);
            if (p == null) return null;
            p.ExplosiveRadius = 2.8f;
            p.RemoteDetonable = remote;
            p.Homing = homing;
            p.HomingTargetId = targetId;
            return p;
        }

        /// <summary>
        /// Spawns the grenade using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="direction">The direction</param>
        /// <param name="damage">The damage</param>
        /// <returns>The </returns>
        public Projectile SpawnGrenade(Vec2 position, float z, Vec2 direction, float damage)
        {
            Projectile p = Spawn(ProjectileKind.Grenade, ProjectileOwner.Player, position, z, direction, 13f, damage, 18f, DamageType.Explosive, 0.22f);
            if (p == null) return null;
            p.ExplosiveRadius = 2.5f;
            p.Gravity = 9f;
            p.VerticalVelocity = 3.0f;
            return p;
        }

        /// <summary>
        /// Lasts the active of kind using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="owner">The owner</param>
        /// <returns>The projectile</returns>
        public Projectile LastActiveOfKind(ProjectileKind kind, ProjectileOwner owner)
        {
            for (int i = _pool.Length - 1; i >= 0; i--)
            {
                Projectile p = _pool[i];
                if (p.Active && p.Kind == kind && p.Owner == owner) return p;
            }
            return null;
        }

        /// <summary>
        /// Detonates the remote using the specified detonated
        /// </summary>
        /// <param name="detonated">The detonated</param>
        /// <returns>The bool</returns>
        public bool DetonateRemote(out Projectile detonated)
        {
            detonated = null;
            for (int i = 0; i < _pool.Length; i++)
            {
                Projectile p = _pool[i];
                if (p.Active && p.Owner == ProjectileOwner.Player && p.RemoteDetonable && !p.Detonated)
                {
                    p.Detonated = true;
                    detonated = p;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Updates the game
        /// </summary>
        /// <param name="game">The game</param>
        /// <param name="dt">The dt</param>
        public void Update(InfernalGame game, float dt)
        {
            if (game == null || dt <= 0f) return;
            WorldMap map = game.Map;
            for (int i = 0; i < _pool.Length; i++)
            {
                Projectile p = _pool[i];
                if (!p.Active) continue;
                p.Age += dt;
                p.TrailTimer -= dt;
                if (p.Homing && p.Owner == ProjectileOwner.Player && p.HomingTargetId > 0)
                {
                    Enemy target = game.Enemies.GetById(p.HomingTargetId);
                    if (target != null && target.IsAlive)
                    {
                        Vec2 toTarget = (target.Position - p.Position).Normalized;
                        float turn = Math.Min(1f, dt * 3.8f);
                        p.Direction = Vec2.Lerp(p.Direction, toTarget, turn).Normalized;
                    }
                }
                else if (p.Homing && p.Owner == ProjectileOwner.Enemy && game.Player != null)
                {
                    Vec2 toPlayer = (game.Player.Position - p.Position).Normalized;
                    float turn = Math.Min(1f, dt * 1.9f);
                    p.Direction = Vec2.Lerp(p.Direction, toPlayer, turn).Normalized;
                }

                if (p.Gravity > 0f)
                {
                    p.VerticalVelocity -= p.Gravity * dt;
                    p.Z += p.VerticalVelocity * dt;
                    if (p.Z < 0.15f) { p.Z = 0.15f; p.VerticalVelocity = Math.Abs(p.VerticalVelocity) * 0.3f; }
                }

                float step = p.Speed * dt;
                Vec2 from = p.Position;
                Vec2 to = from + p.Direction * step;
                RayTraceHit hit = map.TraceRay(from, p.Direction, step);
                if (hit.Hit && hit.Distance <= step + 0.001f)
                {
                    p.Position = hit.Point;
                    p.Traveled += hit.Distance;
                    game.HandleProjectileImpact(p, true, null, hit.Point);
                    continue;
                }

                p.Position = to;
                p.Traveled += step;

                if (p.Owner == ProjectileOwner.Player)
                {
                    for (int e = 0; e < game.Enemies.ActiveEnemies.Count; e++)
                    {
                        Enemy enemy = game.Enemies.ActiveEnemies[e];
                        if (!enemy.IsAlive) continue;
                        if (p.Piercing && p.HitTargets.Contains(enemy.RuntimeId)) continue;
                        if (!enemy.CollidesWith(p.Position, p.Z, p.Radius)) continue;
                        if (p.Piercing) p.HitTargets.Add(enemy.RuntimeId);
                        game.HandleProjectileImpact(p, false, enemy, p.Position);
                        if (!p.Active) break;
                    }
                }
                else if (!p.Active)
                {
                    continue;
                }
                else
                {
                    PlayerController player = game.Player;
                    if (player != null && !player.IsDead && !game.PlayerInvulnerable)
                    {
                        float distance = Vec2.Distance(p.Position, player.Position);
                        if (distance < player.Radius + p.Radius && p.Z >= player.Z - 0.25f && p.Z <= player.Z + GameConfig.PlayerHeight + 0.25f)
                        {
                            game.HandleProjectileImpact(p, false, null, p.Position);
                            continue;
                        }
                    }
                }

                if (!p.Active) continue;
                if (p.Traveled >= p.Range || p.Age > 6.5f)
                {
                    game.HandleProjectileImpact(p, false, null, p.Position);
                }
            }
        }

        /// <summary>
        /// Deactivates the p
        /// </summary>
        /// <param name="p">The </param>
        public void Deactivate(Projectile p)
        {
            if (p == null) return;
            p.Active = false;
            p.HitTargets.Clear();
        }

        /// <summary>
        /// Actives the projectiles
        /// </summary>
        /// <returns>An enumerable of projectile</returns>
        public IEnumerable<Projectile> ActiveProjectiles()
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                if (_pool[i].Active) yield return _pool[i];
            }
        }
    }
}
