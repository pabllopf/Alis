// --------------------------------------------------------------------------
//  File: Effects.cs
//  Alis: INFERNAL PROTOCOL - ALIS particles, world effects, dynamic lights, screen fx and floating numbers
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Math.Definition;
using Alis.Core.Aspect.Math.Vector;
using Alis.Core.Graphic.Effects;

namespace Alis.Sample.InfernalProtocol
{
    /// <summary>
    /// The color 32
    /// </summary>
    public readonly struct Color32
    {
        /// <summary>
        /// The 
        /// </summary>
        public readonly byte R;
        /// <summary>
        /// The 
        /// </summary>
        public readonly byte G;
        /// <summary>
        /// The 
        /// </summary>
        public readonly byte B;
        /// <summary>
        /// The 
        /// </summary>
        public readonly byte A;
        /// <summary>
        /// Initializes a new instance of the <see cref="Color32"/> class
        /// </summary>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="a">The </param>
        public Color32(int r, int g, int b, int a = 255)
        {
            R = (byte)GameConfig.ClampInt(r, 0, 255);
            G = (byte)GameConfig.ClampInt(g, 0, 255);
            B = (byte)GameConfig.ClampInt(b, 0, 255);
            A = (byte)GameConfig.ClampInt(a, 0, 255);
        }

        /// <summary>
        /// Returns the color using the specified alpha
        /// </summary>
        /// <param name="alpha">The alpha</param>
        /// <returns>The color</returns>
        public Color ToColor(byte alpha = 255) => new Color(R, G, B, alpha);
    }

    /// <summary>
    /// The world effect kind enum
    /// </summary>
    public enum WorldEffectKind { /// <summary>
/// The muzzle world effect kind
/// </summary>
Muzzle, /// <summary>
/// The explosion world effect kind
/// </summary>
Explosion, /// <summary>
/// The portal world effect kind
/// </summary>
Portal, /// <summary>
/// The spark world effect kind
/// </summary>
Spark, /// <summary>
/// The blood world effect kind
/// </summary>
Blood, /// <summary>
/// The slash world effect kind
/// </summary>
Slash, /// <summary>
/// The chainsaw world effect kind
/// </summary>
Chainsaw, /// <summary>
/// The flame world effect kind
/// </summary>
Flame }

    /// <summary>
    /// The world effect class
    /// </summary>
    public sealed class WorldEffect
    {
        /// <summary>
        /// The kind
        /// </summary>
        public WorldEffectKind Kind;
        /// <summary>
        /// The position
        /// </summary>
        public Vec2 Position;
        /// <summary>
        /// The 
        /// </summary>
        public float Z;
        /// <summary>
        /// The age
        /// </summary>
        public float Age;
        /// <summary>
        /// The duration
        /// </summary>
        public float Duration = 0.4f;
        /// <summary>
        /// The size
        /// </summary>
        public float Size = 1f;
        /// <summary>
        /// The color 32
        /// </summary>
        public Color32 Color = new Color32(255, 180, 80);
        /// <summary>
        /// The variant
        /// </summary>
        public int Variant;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active;
        /// <summary>
        /// The cycle
        /// </summary>
        public float Cycle;
    }

    /// <summary>
    /// The floating number class
    /// </summary>
    public sealed class FloatingNumber
    {
        /// <summary>
        /// The position
        /// </summary>
        public Vec2 Position;
        /// <summary>
        /// The 
        /// </summary>
        public float Z;
        /// <summary>
        /// The empty
        /// </summary>
        public string Text = string.Empty;
        /// <summary>
        /// The age
        /// </summary>
        public float Age;
        /// <summary>
        /// The duration
        /// </summary>
        public float Duration = 0.75f;
        /// <summary>
        /// The color
        /// </summary>
        public Color32 Color;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active;
    }

    /// <summary>
    /// The dynamic light class
    /// </summary>
    public sealed class DynamicLight
    {
        /// <summary>
        /// The light source
        /// </summary>
        public LightSource Light = new LightSource();
        /// <summary>
        /// The age
        /// </summary>
        public float Age;
        /// <summary>
        /// The duration
        /// </summary>
        public float Duration = 0.3f;
        /// <summary>
        /// The start intensity
        /// </summary>
        public float StartIntensity = 1f;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active;
        /// <summary>
        /// The radius start
        /// </summary>
        public float RadiusStart;
    }

    /// <summary>
    /// The lighting effects class
    /// </summary>
    public sealed class LightingEffects
    {
        /// <summary>
        /// The dynamic light
        /// </summary>
        private readonly List<DynamicLight> _lights = new List<DynamicLight>();
        /// <summary>
        /// Gets the value of the dynamic lights
        /// </summary>
        public IReadOnlyList<DynamicLight> DynamicLights => _lights;
        /// <summary>
        /// Gets the value of the active count
        /// </summary>
        public int ActiveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _lights.Count; i++) if (_lights[i].Active) count++;
                return count;
            }
        }

        /// <summary>
        /// Resets this instance
        /// </summary>
        public void Reset()
        {
            for (int i = 0; i < _lights.Count; i++) _lights[i].Active = false;
        }

        /// <summary>
        /// Adds the light using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="radius">The radius</param>
        /// <param name="r">The </param>
        /// <param name="g">The </param>
        /// <param name="b">The </param>
        /// <param name="intensity">The intensity</param>
        /// <param name="duration">The duration</param>
        public void AddLight(Vec2 position, float z, float radius, float r, float g, float b, float intensity, float duration)
        {
            DynamicLight slot = null;
            for (int i = 0; i < _lights.Count; i++) if (!_lights[i].Active) { slot = _lights[i]; break; }
            if (slot == null)
            {
                if (_lights.Count >= 48) slot = _lights[0];
                else { slot = new DynamicLight(); _lights.Add(slot); }
            }

            slot.Active = true;
            slot.Age = 0f;
            slot.Duration = Math.Max(0.05f, duration);
            slot.StartIntensity = intensity;
            slot.RadiusStart = radius;
            slot.Light.Position = position;
            slot.Light.Z = z;
            slot.Light.Radius = radius;
            slot.Light.R = r;
            slot.Light.G = g;
            slot.Light.B = b;
            slot.Light.Intensity = intensity;
            slot.Light.Flicker = false;
            slot.Light.Active = true;
            slot.Light.ShowGlow = true;
        }

        /// <summary>
        /// Updates the dt
        /// </summary>
        /// <param name="dt">The dt</param>
        public void Update(float dt)
        {
            for (int i = 0; i < _lights.Count; i++)
            {
                DynamicLight l = _lights[i];
                if (!l.Active) continue;
                l.Age += dt;
                float t = GameConfig.Clamp(l.Age / l.Duration, 0f, 1f);
                l.Light.Intensity = l.StartIntensity * (1f - t) * (1f - t);
                l.Light.Radius = l.RadiusStart * (0.65f + 0.35f * (1f - t));
                if (l.Age >= l.Duration) l.Active = false;
            }
        }
    }

    /// <summary>
    /// The screen effects class
    /// </summary>
    public sealed class ScreenEffects
    {
        /// <summary>
        /// Gets or sets the value of the damage flash
        /// </summary>
        public float DamageFlash { get; private set; }
        /// <summary>
        /// Gets or sets the value of the pickup flash
        /// </summary>
        public float PickupFlash { get; private set; }
        /// <summary>
        /// Gets or sets the value of the hit marker
        /// </summary>
        public float HitMarker { get; private set; }
        /// <summary>
        /// Gets or sets the value of the hit marker kill
        /// </summary>
        public bool HitMarkerKill { get; private set; }
        /// <summary>
        /// Gets or sets the value of the muzzle flash
        /// </summary>
        public float MuzzleFlash { get; private set; }
        /// <summary>
        /// Gets or sets the value of the glory flash
        /// </summary>
        public float GloryFlash { get; private set; }
        /// <summary>
        /// The low health pulse
        /// </summary>
        public float LowHealthPulse;
        /// <summary>
        /// Gets or sets the value of the shake enabled
        /// </summary>
        public bool ShakeEnabled { get; set; } = true;

        /// <summary>
        /// Resets this instance
        /// </summary>
        public void Reset()
        {
            DamageFlash = PickupFlash = HitMarker = MuzzleFlash = GloryFlash = 0f;
            HitMarkerKill = false;
        }

        /// <summary>
        /// Triggers the damage flash using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        public void TriggerDamageFlash(float amount)
        {
            DamageFlash = Math.Max(DamageFlash, GameConfig.Clamp(amount, 0f, 1f));
        }

        /// <summary>
        /// Triggers the pickup flash using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        public void TriggerPickupFlash(float amount = 0.55f)
        {
            PickupFlash = Math.Max(PickupFlash, GameConfig.Clamp(amount, 0f, 1f));
        }

        /// <summary>
        /// Triggers the hit marker using the specified kill
        /// </summary>
        /// <param name="kill">The kill</param>
        public void TriggerHitMarker(bool kill)
        {
            HitMarker = kill ? 0.42f : 0.26f;
            HitMarkerKill = kill;
        }

        /// <summary>
        /// Triggers the muzzle using the specified amount
        /// </summary>
        /// <param name="amount">The amount</param>
        public void TriggerMuzzle(float amount = 0.16f)
        {
            MuzzleFlash = Math.Max(MuzzleFlash, amount);
        }

        /// <summary>
        /// Triggers the glory flash
        /// </summary>
        public void TriggerGloryFlash()
        {
            GloryFlash = 0.7f;
        }

        /// <summary>
        /// Updates the dt
        /// </summary>
        /// <param name="dt">The dt</param>
        public void Update(float dt)
        {
            if (dt <= 0f) return;
            DamageFlash = Math.Max(0f, DamageFlash - dt * 1.45f);
            PickupFlash = Math.Max(0f, PickupFlash - dt * 2.4f);
            HitMarker = Math.Max(0f, HitMarker - dt);
            MuzzleFlash = Math.Max(0f, MuzzleFlash - dt * 4.5f);
            GloryFlash = Math.Max(0f, GloryFlash - dt * 1.8f);
            LowHealthPulse += dt * 4.4f;
        }
    }

    /// <summary>Reusable particle, explosion, light and screen effects facade backed by ALIS ParticleSystem.</summary>
    public sealed class ExplosionSystem
    {
        /// <summary>
        /// The world effect
        /// </summary>
        private readonly List<WorldEffect> _effects = new List<WorldEffect>();
        /// <summary>
        /// The floating number
        /// </summary>
        private readonly List<FloatingNumber> _numbers = new List<FloatingNumber>();
        /// <summary>
        /// The particle emitter
        /// </summary>
        private readonly ParticleEmitter _muzzle = new ParticleEmitter();
        /// <summary>
        /// The particle emitter
        /// </summary>
        private readonly ParticleEmitter _blood = new ParticleEmitter();
        /// <summary>
        /// The particle emitter
        /// </summary>
        private readonly ParticleEmitter _explosion = new ParticleEmitter();
        /// <summary>
        /// The particle emitter
        /// </summary>
        private readonly ParticleEmitter _ember = new ParticleEmitter();
        /// <summary>
        /// The particle emitter
        /// </summary>
        private readonly ParticleEmitter _spark = new ParticleEmitter();
        /// <summary>
        /// The particle emitter
        /// </summary>
        private readonly ParticleEmitter _flame = new ParticleEmitter();
        /// <summary>
        /// The particle emitter
        /// </summary>
        private readonly ParticleEmitter _portal = new ParticleEmitter();
        /// <summary>
        /// The particle emitter
        /// </summary>
        private readonly ParticleEmitter _smoke = new ParticleEmitter();

        /// <summary>
        /// Gets the value of the particles
        /// </summary>
        public ParticleSystem Particles { get; }
        /// <summary>
        /// Gets the value of the lighting
        /// </summary>
        public LightingEffects Lighting { get; } = new LightingEffects();
        /// <summary>
        /// Gets the value of the screen
        /// </summary>
        public ScreenEffects Screen { get; } = new ScreenEffects();

        /// <summary>Camera used to project world-space particle bursts to the screen; set each frame by the game.</summary>
        public PlayerController Camera { get; set; }
        /// <summary>
        /// Gets the value of the world effects
        /// </summary>
        public IReadOnlyList<WorldEffect> WorldEffects => _effects;
        /// <summary>
        /// Gets the value of the floating numbers
        /// </summary>
        public IReadOnlyList<FloatingNumber> FloatingNumbers => _numbers;
        /// <summary>
        /// Gets the value of the particle count
        /// </summary>
        public int ParticleCount => Particles.Count;
        /// <summary>
        /// Gets the value of the active world effects
        /// </summary>
        public int ActiveWorldEffects
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _effects.Count; i++) if (_effects[i].Active) count++;
                return count;
            }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ExplosionSystem"/> class
        /// </summary>
        public ExplosionSystem()
        {
            Particles = new ParticleSystem(GameConfig.MaxParticleCapacity, 0x494E4645u);
            for (int i = 0; i < GameConfig.MaxWorldEffects; i++) _effects.Add(new WorldEffect());
            for (int i = 0; i < 48; i++) _numbers.Add(new FloatingNumber());
        }

        /// <summary>
        /// Clears this instance
        /// </summary>
        public void Clear() => Particles.Clear();

        /// <summary>
        /// Resets this instance
        /// </summary>
        public void Reset()
        {
            Particles.Clear();
            for (int i = 0; i < _effects.Count; i++) _effects[i].Active = false;
            for (int i = 0; i < _numbers.Count; i++) _numbers[i].Active = false;
            Lighting.Reset();
            Screen.Reset();
        }

        /// <summary>
        /// Updates the dt
        /// </summary>
        /// <param name="dt">The dt</param>
        public void Update(float dt)
        {
            if (dt <= 0f) return;
            Particles.Update(dt);
            Lighting.Update(dt);
            Screen.Update(dt);
            for (int i = 0; i < _effects.Count; i++)
            {
                WorldEffect e = _effects[i];
                if (!e.Active) continue;
                e.Age += dt;
                if (e.Age >= e.Duration) e.Active = false;
            }

            for (int i = 0; i < _numbers.Count; i++)
            {
                FloatingNumber n = _numbers[i];
                if (!n.Active) continue;
                n.Age += dt;
                n.Z += dt * 0.65f;
                if (n.Age >= n.Duration) n.Active = false;
            }
        }

        /// <summary>
        /// Adds the world using the specified kind
        /// </summary>
        /// <param name="kind">The kind</param>
        /// <param name="pos">The pos</param>
        /// <param name="z">The </param>
        /// <param name="duration">The duration</param>
        /// <param name="size">The size</param>
        /// <param name="color">The color</param>
        /// <param name="variant">The variant</param>
        /// <returns>The slot</returns>
        private WorldEffect AddWorld(WorldEffectKind kind, Vec2 pos, float z, float duration, float size, Color32 color, int variant = 0)
        {
            WorldEffect slot = null;
            for (int i = 0; i < _effects.Count; i++) if (!_effects[i].Active) { slot = _effects[i]; break; }
            if (slot == null) return null;
            slot.Active = true;
            slot.Kind = kind;
            slot.Position = pos;
            slot.Z = z;
            slot.Age = 0f;
            slot.Duration = duration;
            slot.Size = size;
            slot.Color = color;
            slot.Variant = variant;
            slot.Cycle = 0f;
            return slot;
        }

        /// <summary>
        /// Emits the emitter
        /// </summary>
        /// <param name="emitter">The emitter</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="start">The start</param>
        /// <param name="end">The end</param>
        /// <param name="count">The count</param>
        /// <param name="spread">The spread</param>
        /// <param name="speed">The speed</param>
        /// <param name="size0">The size</param>
        /// <param name="size1">The size</param>
        /// <param name="life">The life</param>
        /// <param name="gravityX">The gravity</param>
        /// <param name="gravityY">The gravity</param>
        /// <param name="scale">The scale</param>
        private void Emit(ParticleEmitter emitter, float x, float y, Color start, Color end, int count, float spread, float speed,
            float size0, float size1, float life, float gravityX, float gravityY, float scale = 1f)
        {
            emitter.Count = Math.Max(1, count);
            emitter.Position = new Vector2F(x, y);
            emitter.SpawnRadius = 6f * scale;
            emitter.SpreadDegrees = spread;
            emitter.DirectionDegrees = -90f;
            emitter.SpeedMin = speed * 0.4f * scale;
            emitter.SpeedMax = speed * scale;
            emitter.Acceleration = new Vector2F(gravityX * scale, gravityY * scale);
            emitter.Drag = 1.1f;
            emitter.SizeStartMin = size0 * 0.6f * scale;
            emitter.SizeStartMax = size0 * scale;
            emitter.SizeEndMin = size1 * 0.5f * scale;
            emitter.SizeEndMax = size1 * scale;
            emitter.LifeMin = life * 0.6f;
            emitter.LifeMax = life;
            emitter.StartColor = start;
            emitter.EndColor = end;
            emitter.Shape = ParticleShape.Soft;
            Particles.Emit(emitter);
        }

        /// <summary>
        /// Emits the world using the specified emitter
        /// </summary>
        /// <param name="emitter">The emitter</param>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="start">The start</param>
        /// <param name="end">The end</param>
        /// <param name="count">The count</param>
        /// <param name="spread">The spread</param>
        /// <param name="speed">The speed</param>
        /// <param name="size0">The size</param>
        /// <param name="size1">The size</param>
        /// <param name="life">The life</param>
        /// <param name="gravityX">The gravity</param>
        /// <param name="gravityY">The gravity</param>
        /// <param name="referenceDepth">The reference depth</param>
        private void EmitWorld(ParticleEmitter emitter, Vec2 position, float z, Color start, Color end, int count, float spread,
            float speed, float size0, float size1, float life, float gravityX, float gravityY, float referenceDepth = 4f)
        {
            if (Camera == null)
            {
                Emit(emitter, 640f, 380f, start, end, count, spread, speed, size0, size1, life, gravityX, gravityY);
                return;
            }

            if (!Raycaster.ProjectPoint(Camera, position, z, out float depth, out float sx, out float sy, out _))
            {
                return;
            }

            float scale = GameConfig.Clamp(referenceDepth / Math.Max(0.6f, depth), 0.35f, 2.2f);
            Emit(emitter, sx, sy, start, end, count, spread, speed, size0, size1, life, gravityX, gravityY, scale);
        }

        /// <summary>
        /// Muzzles the flash using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="player">The player</param>
        public void MuzzleFlash(Vec2 position, float z, bool player)
        {
            Color c0 = player ? new Color(255, 230, 150, 235) : new Color(255, 150, 70, 225);
            Color c1 = player ? new Color(255, 120, 40, 0) : new Color(180, 50, 20, 0);
            if (!player)
            {
                AddWorld(WorldEffectKind.Muzzle, position, z, 0.18f, 0.65f, new Color32(c0.R, c0.G, c0.B));
                Lighting.AddLight(position, z, 4.5f, 1f, 0.55f, 0.25f, 0.9f, 0.18f);
            }

            Screen.TriggerMuzzle(player ? 0.16f : 0.04f);
            EmitWorld(_muzzle, position, z, c0, c1, 4, 70f, 90f, 4f, 1f, 0.28f, 0f, -18f, 3f);
        }

        /// <summary>
        /// Explosions the position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="radius">The radius</param>
        /// <param name="color">The color</param>
        public void Explosion(Vec2 position, float z, float radius, Color32 color)
        {
            AddWorld(WorldEffectKind.Explosion, position, z, 0.55f, Math.Max(1.2f, radius * 0.9f), color);
            Lighting.AddLight(position, z + 0.3f, radius * 3.4f, color.R / 255f, color.G / 255f, color.B / 255f, 1.5f, 0.5f);
            Screen.ShakeEnabled = true;
            Screen.TriggerDamageFlash(0.04f);
            Color start = new Color((int)color.R, (int)color.G, (int)color.B, 235);
            Color end = new Color(80, 30, 20, 0);
            EmitWorld(_explosion, position, z, start, end, (int)(18 + radius * 6f), 360f, 240f, 8f, 2f, 0.62f, 0f, 160f);
            EmitWorld(_ember, position, z, new Color(255, 210, 120, 240), new Color(180, 40, 20, 0),
                (int)(16 + radius * 4f), 360f, 320f, 3f, 1f, 0.8f, 0f, 180f);
            EmitWorld(_smoke, position, z, new Color(92, 78, 72, 190), new Color(28, 24, 26, 0),
                (int)(10 + radius * 4f), 360f, 130f + radius * 20f, 7f + radius, 2f, 0.9f + radius * 0.08f, 0f, -70f);
        }

        /// <summary>
        /// Spawns the portal using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="height">The height</param>
        public void SpawnPortal(Vec2 position, float height)
        {
            AddWorld(WorldEffectKind.Portal, position, 0.1f, 0.6f, height * 0.55f, new Color32(190, 70, 255));
            Lighting.AddLight(position, 0.8f, 3.6f, 0.65f, 0.22f, 1f, 1.0f, 0.55f);
            EmitWorld(_portal, position, 0.1f, new Color(190, 90, 255, 220), new Color(60, 10, 120, 0), 10, 360f, 120f, 4f, 1f, 0.5f, 0f, -60f);
        }

        /// <summary>
        /// Impacts the spark using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="color">The color</param>
        public void ImpactSpark(Vec2 position, float z, Color32 color)
        {
            AddWorld(WorldEffectKind.Spark, position, z, 0.18f, 0.5f, color);
            Lighting.AddLight(position, z, 2.2f, color.R / 255f, color.G / 255f, color.B / 255f, 0.8f, 0.14f);
            EmitWorld(_spark, position, z, new Color((int)color.R, (int)color.G, (int)color.B, 230), new Color(120, 60, 30, 0), 8, 180f, 170f, 3f, 0.8f, 0.32f, 0f, 140f);
        }

        /// <summary>
        /// Bloods the splash using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="color">The color</param>
        public void BloodSplash(Vec2 position, float z, Color32 color)
        {
            AddWorld(WorldEffectKind.Blood, position, z, 0.28f, 0.65f, color);
            EmitWorld(_blood, position, z, new Color(170, 18, 26, 235), new Color(70, 4, 12, 0), 12, 100f, 180f, 5f, 1.5f, 0.46f, 0f, 220f);
        }

        /// <summary>
        /// Damages the number using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="amount">The amount</param>
        /// <param name="weakPoint">The weak point</param>
        /// <param name="armorReduced">The armor reduced</param>
        public void DamageNumber(Vec2 position, float z, int amount, bool weakPoint, bool armorReduced)
        {
            FloatingNumber slot = null;
            for (int i = 0; i < _numbers.Count; i++) if (!_numbers[i].Active) { slot = _numbers[i]; break; }
            if (slot == null) return;
            slot.Active = true;
            slot.Position = position;
            slot.Z = z;
            slot.Age = 0f;
            slot.Duration = weakPoint ? 0.9f : 0.7f;
            slot.Text = (armorReduced ? "ARMOR " : weakPoint ? "WEAK " : string.Empty) + Math.Max(1, amount);
            slot.Color = weakPoint ? new Color32(255, 232, 120) : armorReduced ? new Color32(150, 200, 255) : new Color32(255, 210, 190);
        }

        /// <summary>
        /// Melees the impact using the specified player position
        /// </summary>
        /// <param name="playerPosition">The player position</param>
        /// <param name="enemyPosition">The enemy position</param>
        public void MeleeImpact(Vec2 playerPosition, Vec2 enemyPosition)
        {
            AddWorld(WorldEffectKind.Slash, enemyPosition, 1.0f, 0.22f, 1.2f, new Color32(255, 90, 50));
            AddWorld(WorldEffectKind.Spark, enemyPosition, 1.0f, 0.18f, 0.6f, new Color32(255, 196, 120));
            Screen.TriggerDamageFlash(0.35f);
            EmitWorld(_blood, enemyPosition, 1.0f, new Color(220, 40, 30, 230), new Color(80, 8, 10, 0), 10, 360f, 150f, 5f, 1f, 0.4f, 0f, 120f);
            EmitWorld(_spark, enemyPosition, 1.0f, new Color(255, 220, 150, 240), new Color(255, 80, 30, 0), 8, 360f, 190f, 3f, 0.8f, 0.3f, 0f, 120f);
        }

        /// <summary>
        /// Staggers the burst using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        public void StaggerBurst(Vec2 position, float z)
        {
            AddWorld(WorldEffectKind.Portal, position, z, 0.45f, 1.35f, new Color32(255, 214, 90));
            Lighting.AddLight(position, z, 3.2f, 1f, 0.82f, 0.35f, 1.1f, 0.45f);
        }

        /// <summary>
        /// Glories the slash using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="variation">The variation</param>
        public void GlorySlash(Vec2 position, float z, int variation)
        {
            AddWorld(WorldEffectKind.Slash, position, z, 0.42f, 1.7f, new Color32(255, 190, 80), variation);
            AddWorld(WorldEffectKind.Blood, position, z - 0.25f, 0.4f, 1.05f, new Color32(180, 22, 28));
            EmitWorld(_spark, position, z, new Color(255, 220, 130, 240), new Color(255, 70, 30, 0), 20, 360f, 280f, 5f, 1f, 0.44f, 0f, 180f);
            EmitWorld(_ember, position, z, new Color(255, 170, 90, 230), new Color(140, 30, 16, 0), 10, 360f, 220f, 4f, 1f, 0.6f, 0f, -40f);
        }

        /// <summary>
        /// Glories the impact using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="variation">The variation</param>
        public void GloryImpact(Vec2 position, float z, int variation)
        {
            AddWorld(WorldEffectKind.Explosion, position, z, 0.42f, 1.45f, new Color32(255, 92, 48), variation);
            AddWorld(WorldEffectKind.Blood, position, z, 0.5f, 1.35f, new Color32(190, 20, 30));
            Lighting.AddLight(position, z, 5f, 1f, 0.45f, 0.22f, 1.3f, 0.45f);
            Screen.TriggerGloryFlash();
            Screen.TriggerHitMarker(true);
            EmitWorld(_blood, position, z, new Color(210, 24, 28, 245), new Color(80, 4, 10, 0), 24, 360f, 260f, 7f, 1.5f, 0.65f, 0f, 220f);
            EmitWorld(_spark, position, z, new Color(255, 225, 140, 240), new Color(255, 80, 40, 0), 16, 360f, 240f, 4f, 1f, 0.5f, 0f, 120f);
            EmitWorld(_smoke, position, z, new Color(88, 70, 68, 180), new Color(22, 18, 20, 0), 10, 360f, 170f, 8f, 2f, 0.85f, 0f, -60f);
        }

        /// <summary>
        /// Chainsaws the spray using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        public void ChainsawSpray(Vec2 position, float z)
        {
            AddWorld(WorldEffectKind.Chainsaw, position, z, 0.55f, 1.3f, new Color32(190, 20, 26));
            Lighting.AddLight(position, z, 2.8f, 1f, 0.35f, 0.2f, 0.8f, 0.35f);
            Screen.TriggerHitMarker(true);
            EmitWorld(_blood, position, z, new Color(190, 20, 26, 245), new Color(70, 4, 10, 0), 22, 360f, 220f, 6f, 1f, 0.62f, 0f, 230f);
        }

        /// <summary>
        /// Flames the cone using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="forward">The forward</param>
        /// <param name="range">The range</param>
        public void FlameCone(Vec2 position, Vec2 forward, float range)
        {
            for (int i = 0; i < 3; i++)
            {
                Vec2 p = position + forward * (0.5f + i * range * 0.28f);
                AddWorld(WorldEffectKind.Flame, p, 0.9f + i * 0.08f, 0.28f, 0.8f + i * 0.3f, new Color32(255, 130 + i * 25, 48));
            }

            Lighting.AddLight(position + forward * (range * 0.55f), 1.1f, range * 1.9f, 1f, 0.48f, 0.18f, 1.0f, 0.22f);
            EmitWorld(_flame, position + forward * Math.Max(0.6f, range * 0.35f), 1.05f, new Color(255, 150, 48, 235), new Color(180, 30, 10, 0), 14, 70f, 230f, 8f, 2f, 0.42f, 0f, -40f);
        }

        /// <summary>
        /// Armors the spark using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        public void ArmorSpark(Vec2 position, float z)
        {
            AddWorld(WorldEffectKind.Spark, position, z, 0.25f, 0.6f, new Color32(110, 190, 255));
            Lighting.AddLight(position, z, 2.2f, 0.4f, 0.7f, 1f, 0.8f, 0.2f);
            EmitWorld(_spark, position, z, new Color(120, 200, 255, 235), new Color(40, 80, 180, 0), 10, 360f, 170f, 4f, 1f, 0.4f, 0f, 40f);
        }

        /// <summary>
        /// Levels the embers using the specified dt
        /// </summary>
        /// <param name="dt">The dt</param>
        /// <param name="lowHealth">The low health</param>
        public void LevelEmbers(float dt, bool lowHealth)
        {
            if (Particles.Count > GameConfig.MaxParticleCapacity - 40 && !lowHealth) return;
            int count = lowHealth ? 2 : 1;
            Color start = lowHealth ? new Color(255, 162, 70, 185) : new Color(255, 130, 50, 140);
            Emit(_ember, 640f, 700f, start, new Color(120, 20, 10, 0), count, 360f, 45f, 3f, 0.6f, 1.8f, 0f, -30f);
        }

        /// <summary>
        /// Casts the light using the specified position
        /// </summary>
        /// <param name="position">The position</param>
        /// <param name="z">The </param>
        /// <param name="radius">The radius</param>
        /// <param name="color">The color</param>
        /// <param name="intensity">The intensity</param>
        /// <param name="duration">The duration</param>
        public void CastLight(Vec2 position, float z, float radius, Color32 color, float intensity, float duration)
        {
            Lighting.AddLight(position, z, radius, color.R / 255f, color.G / 255f, color.B / 255f, intensity, duration);
        }
    }
}
