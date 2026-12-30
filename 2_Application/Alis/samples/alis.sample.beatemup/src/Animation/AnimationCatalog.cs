// --------------------------------------------------------------------------
//  File:AnimationCatalog.cs
//  Alis: NEON RAMPAGE - clip library for Ryan, enemy archetypes and the boss
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System.Collections.Generic;

namespace Alis.Sample.BeatEmUp
{
    /// <summary>Set of animation clips available to one fighter type.</summary>
    public sealed class FighterAnimationSet
    {
        /// <summary>
        /// The animation clip
        /// </summary>
        private readonly Dictionary<AnimationId, AnimationClip> _clips = new Dictionary<AnimationId, AnimationClip>();

        /// <summary>Gets a clip by identifier.</summary>
        /// <param name="id">Animation identifier.</param>
        /// <returns>Clip instance.</returns>
        public AnimationClip Get(AnimationId id)
        {
            return _clips[id];
        }

        /// <summary>Gets whether the set contains a clip.</summary>
        /// <param name="id">Animation identifier.</param>
        /// <returns>True when present.</returns>
        public bool Has(AnimationId id)
        {
            return _clips.ContainsKey(id);
        }

        /// <summary>Adds a clip to the set.</summary>
        /// <param name="clip">Clip to add.</param>
        internal void Add(AnimationClip clip)
        {
            _clips[clip.Id] = clip;
        }

        /// <summary>Gets all clips in the set.</summary>
        public IEnumerable<AnimationClip> All => _clips.Values;
    }

    /// <summary>
    ///     Static animation library. Each asset sheet stores right-facing frames in the top row
    ///     and mirrored left-facing frames in the bottom row. Attack clips carry frame events
    ///     that open and close hitboxes, trigger lunges, invulnerability windows and footstep FX.
    /// </summary>
    public static class AnimationCatalog
    {
        /// <summary>
        /// The build player set
        /// </summary>
        private static readonly FighterAnimationSet Player = BuildPlayerSet();
        /// <summary>
        /// The build enemy set
        /// </summary>
        private static readonly FighterAnimationSet Thug = BuildEnemySet("thug");
        /// <summary>
        /// The build enemy set
        /// </summary>
        private static readonly FighterAnimationSet Runner = BuildEnemySet("runner");
        /// <summary>
        /// The build enemy set
        /// </summary>
        private static readonly FighterAnimationSet Bruiser = BuildEnemySet("bruiser");
        /// <summary>
        /// The build enemy set
        /// </summary>
        private static readonly FighterAnimationSet Grappler = BuildEnemySet("grappler");
        /// <summary>
        /// The build boss set
        /// </summary>
        private static readonly FighterAnimationSet Boss = BuildBossSet();

        /// <summary>Gets the player animation set for Ryan.</summary>
        public static FighterAnimationSet PlayerSet => Player;

        /// <summary>Gets the animation set for an enemy archetype.</summary>
        /// <param name="kind">Enemy archetype.</param>
        /// <returns>Animation set.</returns>
        public static FighterAnimationSet EnemySet(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Runner:
                    return Runner;
                case EnemyKind.Bruiser:
                    return Bruiser;
                case EnemyKind.Grappler:
                    return Grappler;
                case EnemyKind.Boss:
                    return Boss;
                default:
                    return Thug;
            }
        }

        /// <summary>Gets the complete player animation set.</summary>
        public static FighterAnimationSet BuildPlayerSet()
        {
            FighterAnimationSet set = new FighterAnimationSet();
            Add(set, Make(AnimationId.Idle, "ryan_idle.bmp", 4, 6, true, 10));
            Add(set, Make(AnimationId.Walk, "ryan_walk.bmp", 6, 10, true, 20, Event(1, "Footstep"), Event(4, "Footstep")));
            Add(set, Make(AnimationId.Run, "ryan_run.bmp", 6, 14, true, 21, Event(1, "Footstep"), Event(4, "Footstep")));
            Add(set, Make(AnimationId.Jump, "ryan_jump.bmp", 3, 10, false, 40));
            Add(set, Make(AnimationId.JumpAttack, "ryan_jump_attack.bmp", 5, 24, false, 55,
                Event(1, "HitboxOn"), Event(4, "HitboxOff"), Event(1, "Swing")));
            Add(set, Make(AnimationId.LightAttack1, "ryan_light1.bmp", 5, 24, false, 60,
                Event(1, "HitboxOn"), Event(1, "Lunge"), Event(1, "Swing"), Event(3, "HitboxOff")));
            Add(set, Make(AnimationId.LightAttack2, "ryan_light2.bmp", 5, 24, false, 60,
                Event(1, "HitboxOn"), Event(1, "Lunge"), Event(1, "Swing"), Event(3, "HitboxOff")));
            Add(set, Make(AnimationId.LightAttack3, "ryan_light3.bmp", 7, 22, false, 65,
                Event(2, "HitboxOn"), Event(2, "Lunge"), Event(2, "Swing"), Event(5, "HitboxOff")));
            Add(set, Make(AnimationId.HeavyAttack, "ryan_heavy.bmp", 9, 22, false, 70,
                Event(3, "HitboxOn"), Event(4, "Lunge"), Event(3, "Swing"), Event(6, "HitboxOff")));
            Add(set, Make(AnimationId.Uppercut, "ryan_uppercut.bmp", 8, 24, false, 68,
                Event(2, "HitboxOn"), Event(2, "Lunge"), Event(2, "Swing"), Event(5, "HitboxOff")));
            Add(set, Make(AnimationId.Dash, "ryan_dash.bmp", 6, 24, false, 45,
                Event(0, "InvulnOn"), Event(0, "DashTrail"), Event(2, "DashTrail"), Event(4, "DashTrail"),
                Event(4, "InvulnOff")));
            Add(set, Make(AnimationId.DashAttack, "ryan_dash_attack.bmp", 5, 30, false, 75,
                Event(0, "InvulnOn"), Event(1, "HitboxOn"), Event(1, "Lunge"), Event(1, "Swing"),
                Event(3, "InvulnOff"), Event(4, "HitboxOff")));
            Add(set, Make(AnimationId.Hurt, "ryan_hurt.bmp", 4, 20, false, 85));
            Add(set, Make(AnimationId.Knockback, "ryan_knockback.bmp", 4, 16, false, 88));
            Add(set, Make(AnimationId.Fall, "ryan_fall.bmp", 3, 10, false, 84));
            Add(set, Make(AnimationId.GetUp, "ryan_getup.bmp", 4, 10, false, 80));
            Add(set, Make(AnimationId.Block, "ryan_block.bmp", 2, 4, true, 35));
            Add(set, Make(AnimationId.Death, "ryan_death.bmp", 6, 8, false, 100));
            Add(set, Make(AnimationId.Victory, "ryan_victory.bmp", 6, 8, true, 95));
            return set;
        }

        /// <summary>
        /// Builds the enemy set using the specified prefix
        /// </summary>
        /// <param name="prefix">The prefix</param>
        /// <returns>The set</returns>
        private static FighterAnimationSet BuildEnemySet(string prefix)
        {
            FighterAnimationSet set = new FighterAnimationSet();
            Add(set, Make(AnimationId.EnemyIdle, prefix + "_idle.bmp", 4, 6, true, 10));
            Add(set, Make(AnimationId.EnemyWalk, prefix + "_walk.bmp", 6, 10, true, 20,
                Event(1, "Footstep"), Event(4, "Footstep")));
            Add(set, Make(AnimationId.EnemyAttackLight, prefix + "_attack_light.bmp", 5, 24, false, 60,
                Event(1, "HitboxOn"), Event(1, "Swing"), Event(3, "HitboxOff")));
            Add(set, Make(AnimationId.EnemyAttackHeavy, prefix + "_attack_heavy.bmp", 8, 20, false, 65,
                Event(2, "HitboxOn"), Event(2, "Swing"), Event(5, "HitboxOff")));
            Add(set, Make(AnimationId.EnemyGrab, prefix + "_grab.bmp", 7, 18, false, 62,
                Event(2, "HitboxOn"), Event(2, "Swing"), Event(5, "HitboxOff")));
            Add(set, Make(AnimationId.EnemyHurt, prefix + "_hurt.bmp", 3, 20, false, 85));
            Add(set, Make(AnimationId.EnemyKnockback, prefix + "_knockback.bmp", 4, 16, false, 88));
            Add(set, Make(AnimationId.EnemyFall, prefix + "_fall.bmp", 3, 10, false, 84));
            Add(set, Make(AnimationId.EnemyGetUp, prefix + "_getup.bmp", 4, 10, false, 80));
            Add(set, Make(AnimationId.EnemyBlock, prefix + "_block.bmp", 2, 4, true, 35));
            Add(set, Make(AnimationId.EnemyDead, prefix + "_dead.bmp", 5, 8, false, 100));
            return set;
        }

        /// <summary>
        /// Builds the boss set
        /// </summary>
        /// <returns>The set</returns>
        private static FighterAnimationSet BuildBossSet()
        {
            FighterAnimationSet set = new FighterAnimationSet();
            Add(set, MakeBoss(AnimationId.BossIdle, "boss_idle.bmp", 4, 6, true, 10));
            Add(set, MakeBoss(AnimationId.BossWalk, "boss_walk.bmp", 6, 8, true, 20,
                Event(1, "Footstep"), Event(4, "Footstep")));
            Add(set, MakeBoss(AnimationId.BossPunch, "boss_punch.bmp", 8, 18, false, 65,
                Event(1, "Telegraph"), Event(3, "HitboxOn"), Event(3, "Swing"), Event(5, "HitboxOff")));
            Add(set, MakeBoss(AnimationId.BossSlam, "boss_slam.bmp", 10, 14, false, 68,
                Event(1, "Telegraph"), Event(5, "TelegraphPeak"), Event(7, "HitboxOn"), Event(7, "Shockwave"),
                Event(9, "HitboxOff")));
            Add(set, MakeBoss(AnimationId.BossCharge, "boss_charge.bmp", 10, 18, false, 66,
                Event(1, "Telegraph"), Event(3, "HitboxOn"), Event(3, "ChargeStart"), Event(8, "HitboxOff"),
                Event(8, "ChargeEnd")));
            Add(set, MakeBoss(AnimationId.BossDouble, "boss_double.bmp", 8, 20, false, 66,
                Event(1, "Telegraph"), Event(2, "HitboxOn"), Event(2, "Swing"), Event(3, "HitboxOff"),
                Event(4, "HitboxOn"), Event(4, "Swing"), Event(5, "HitboxOff")));
            Add(set, MakeBoss(AnimationId.BossRage, "boss_rage.bmp", 6, 10, false, 70,
                Event(1, "Telegraph"), Event(3, "HitboxOn"), Event(3, "Shockwave"), Event(5, "HitboxOff")));
            Add(set, MakeBoss(AnimationId.BossHurt, "boss_hurt.bmp", 3, 20, false, 85));
            Add(set, MakeBoss(AnimationId.BossKnockback, "boss_knockback.bmp", 4, 16, false, 88));
            Add(set, MakeBoss(AnimationId.BossDead, "boss_dead.bmp", 6, 8, false, 100));
            return set;
        }

        /// <summary>
        /// Makes the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="resource">The resource</param>
        /// <param name="frames">The frames</param>
        /// <param name="fps">The fps</param>
        /// <param name="loop">The loop</param>
        /// <param name="priority">The priority</param>
        /// <param name="events">The events</param>
        /// <returns>The animation clip</returns>
        private static AnimationClip Make(AnimationId id, string resource, int frames, float fps, bool loop, int priority,
            params (int frame, string name)[] events)
        {
            return Create(id, resource, 48, 72, frames, fps, loop, priority, events);
        }

        /// <summary>
        /// Makes the boss using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="resource">The resource</param>
        /// <param name="frames">The frames</param>
        /// <param name="fps">The fps</param>
        /// <param name="loop">The loop</param>
        /// <param name="priority">The priority</param>
        /// <param name="events">The events</param>
        /// <returns>The animation clip</returns>
        private static AnimationClip MakeBoss(AnimationId id, string resource, int frames, float fps, bool loop, int priority,
            params (int frame, string name)[] events)
        {
            return Create(id, resource, 72, 108, frames, fps, loop, priority, events);
        }

        /// <summary>
        /// Creates the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="resource">The resource</param>
        /// <param name="frameWidth">The frame width</param>
        /// <param name="frameHeight">The frame height</param>
        /// <param name="frames">The frames</param>
        /// <param name="fps">The fps</param>
        /// <param name="loop">The loop</param>
        /// <param name="priority">The priority</param>
        /// <param name="events">The events</param>
        /// <returns>The clip</returns>
        private static AnimationClip Create(AnimationId id, string resource, int frameWidth, int frameHeight,
            int frames, float fps, bool loop, int priority, params (int frame, string name)[] events)
        {
            AnimationClip clip = new AnimationClip
            {
                Id = id,
                SheetResource = resource,
                FrameWidth = frameWidth,
                FrameHeight = frameHeight,
                FrameCount = frames,
                Fps = fps,
                Loop = loop,
                Priority = priority
            };
            for (int i = 0; i < events.Length; i++)
            {
                int frame = events[i].frame;
                string name = events[i].name;
                if (!clip.Events.TryGetValue(frame, out string[] list))
                {
                    list = new string[0];
                }

                string[] next = new string[list.Length + 1];
                list.CopyTo(next, 0);
                next[list.Length] = name;
                clip.Events[frame] = next;
            }

            return clip;
        }

        /// <summary>
        /// Events the frame
        /// </summary>
        /// <param name="frame">The frame</param>
        /// <param name="name">The name</param>
        /// <returns>The int frame string name</returns>
        private static (int frame, string name) Event(int frame, string name)
        {
            return (frame, name);
        }

        /// <summary>
        /// Adds the set
        /// </summary>
        /// <param name="set">The set</param>
        /// <param name="clip">The clip</param>
        private static void Add(FighterAnimationSet set, AnimationClip clip)
        {
            set.Add(clip);
        }
    }
}
