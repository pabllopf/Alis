// --------------------------------------------------------------------------
//  File: ProjectileSystem.cs
//  Alis: INFERNAL PROTOCOL - pooled projectiles, collisions, explosions and remote detonation
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.InfernalProtocol
{
    public sealed class Projectile
    {
        public int Id;
        public bool Active;
        public ProjectileKind Kind;
        public ProjectileOwner Owner;
        public Vec2 Position;
        public float Z;
        public Vec2 Direction = Vec2.UnitX;
        public float Speed;
        public float Damage;
        public float Radius = 0.18f;
        public float Range = 30f;
        public float Traveled;
        public float Age;
        public float ExplosiveRadius;
        public DamageType DamageType = DamageType.Bullet;
        public bool Homing;
        public int HomingTargetId = -1;
        public bool RemoteDetonable;
        public bool Detonated;
        public float OwnerId;
        public float Spin;
        public float TrailTimer;
        public bool Piercing;
        public bool Exploded;
        public List<int> HitTargets = new List<int>();
        public int Bounces;
        public float BaseSpeed;
        public float Gravity;
        public float VerticalVelocity;
    }

    /// <summary>Fixed-capacity projectile pool with wall/actor collision and explosive detonation requests.</summary>
    public sealed class ProjectileSystem
    {
        private readonly Projectile[] _pool = new Projectile[GameConfig.MaxProjectiles];
        private int _nextId = 1;
        private int _spawned;
        public int SpawnedCount => _spawned;
        public int ActiveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _pool.Length; i++) if (_pool[i] != null && _pool[i].Active) count++;
                return count;
            }
        }

        public ProjectileSystem()
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                _pool[i] = new Projectile { Id = 0 };
            }
        }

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

        public Projectile SpawnGrenade(Vec2 position, float z, Vec2 direction, float damage)
        {
            Projectile p = Spawn(ProjectileKind.Grenade, ProjectileOwner.Player, position, z, direction, 13f, damage, 18f, DamageType.Explosive, 0.22f);
            if (p == null) return null;
            p.ExplosiveRadius = 2.5f;
            p.Gravity = 9f;
            p.VerticalVelocity = 3.0f;
            return p;
        }

        public Projectile LastActiveOfKind(ProjectileKind kind, ProjectileOwner owner)
        {
            for (int i = _pool.Length - 1; i >= 0; i--)
            {
                Projectile p = _pool[i];
                if (p.Active && p.Kind == kind && p.Owner == owner) return p;
            }
            return null;
        }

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

        public void Deactivate(Projectile p)
        {
            if (p == null) return;
            p.Active = false;
            p.HitTargets.Clear();
        }

        public IEnumerable<Projectile> ActiveProjectiles()
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                if (_pool[i].Active) yield return _pool[i];
            }
        }
    }
}
