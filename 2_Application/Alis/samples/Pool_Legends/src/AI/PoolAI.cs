// --------------------------------------------------------------------------
//  File:PoolAI.cs
//  Alis: POOL LEGENDS - difficulty profiles, candidate shot simulation/evaluation, planning and visual thinking shot selection
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.PoolLegends
{
    /// <summary>
    /// The difficulty profile class
    /// </summary>
    public sealed class DifficultyProfile
    {
        /// <summary>
        /// The difficulty
        /// </summary>
        public AIDifficulty Difficulty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The aim error radians
        /// </summary>
        public float AimErrorRadians;
        /// <summary>
        /// The power error
        /// </summary>
        public float PowerError;
        /// <summary>
        /// The spin skill
        /// </summary>
        public float SpinSkill;
        /// <summary>
        /// The use banks
        /// </summary>
        public bool UseBanks;
        /// <summary>
        /// The use spin
        /// </summary>
        public bool UseSpin;
        /// <summary>
        /// The use safeties
        /// </summary>
        public bool UseSafeties;
        /// <summary>
        /// The plan position
        /// </summary>
        public bool PlanPosition;
        /// <summary>
        /// The top
        /// </summary>
        public int TopK = 1;
        /// <summary>
        /// The max candidates
        /// </summary>
        public int MaxCandidates = 40;

        /// <summary>
        /// Fors the d
        /// </summary>
        /// <param name="d">The </param>
        /// <returns>The difficulty profile</returns>
        public static DifficultyProfile For(AIDifficulty d)
        {
            switch (d)
            {
                case AIDifficulty.Beginner: return new DifficultyProfile { Difficulty = d, Name = "Beginner", AimErrorRadians = 0.060f, PowerError = 0.17f, SpinSkill = 0f, UseBanks = false, UseSpin = false, UseSafeties = false, PlanPosition = false, TopK = 5, MaxCandidates = 24 };
                case AIDifficulty.Intermediate: return new DifficultyProfile { Difficulty = d, Name = "Intermediate", AimErrorRadians = 0.026f, PowerError = 0.09f, SpinSkill = 0.25f, UseBanks = false, UseSpin = true, UseSafeties = false, PlanPosition = false, TopK = 4, MaxCandidates = 45 };
                case AIDifficulty.Advanced: return new DifficultyProfile { Difficulty = d, Name = "Advanced", AimErrorRadians = 0.011f, PowerError = 0.045f, SpinSkill = 0.65f, UseBanks = true, UseSpin = true, UseSafeties = true, PlanPosition = true, TopK = 3, MaxCandidates = 85 };
                default: return new DifficultyProfile { Difficulty = d, Name = "Professional", AimErrorRadians = 0.0035f, PowerError = 0.018f, SpinSkill = 1f, UseBanks = true, UseSpin = true, UseSafeties = true, PlanPosition = true, TopK = 1, MaxCandidates = 130 };
            }
        }
    }

    /// <summary>
    /// The ai shot class
    /// </summary>
    public sealed class AIShot
    {
        /// <summary>
        /// The aim angle
        /// </summary>
        public float AimAngle;
        /// <summary>
        /// The power
        /// </summary>
        public float Power = 0.5f;
        /// <summary>
        /// The masse
        /// </summary>
        public float SideSpin, TopSpin, Masse;
        /// <summary>
        /// The called ball id
        /// </summary>
        public int CalledBallId = -1;
        /// <summary>
        /// The called pocket index
        /// </summary>
        public int CalledPocketIndex = -1;
        /// <summary>
        /// The target ball id
        /// </summary>
        public int TargetBallId = -1;
        /// <summary>
        /// The target pocket index
        /// </summary>
        public int TargetPocketIndex = -1;
        /// <summary>
        /// The score
        /// </summary>
        public float Score;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
    }

    /// <summary>
    /// The ai candidate class
    /// </summary>
    public sealed class AICandidate
    {
        /// <summary>
        /// The aim angle
        /// </summary>
        public float AimAngle;
        /// <summary>
        /// The power
        /// </summary>
        public float Power = 0.5f;
        /// <summary>
        /// The masse
        /// </summary>
        public float SideSpin, TopSpin, Masse;
        /// <summary>
        /// The target ball id
        /// </summary>
        public int TargetBallId = -1;
        /// <summary>
        /// The target pocket
        /// </summary>
        public int TargetPocket = -1;
        /// <summary>
        /// The called ball id
        /// </summary>
        public int CalledBallId = -1;
        /// <summary>
        /// The called pocket index
        /// </summary>
        public int CalledPocketIndex = -1;
        /// <summary>
        /// The is bank
        /// </summary>
        public bool IsBank;
        /// <summary>
        /// The is safety
        /// </summary>
        public bool IsSafety;
        /// <summary>
        /// The is break
        /// </summary>
        public bool IsBreak;
        /// <summary>
        /// The score
        /// </summary>
        public float Score;
    }

    /// <summary>
    /// The ai simulation result class
    /// </summary>
    public sealed class AISimulationResult
    {
        /// <summary>
        /// The valid
        /// </summary>
        public bool Valid;
        /// <summary>
        /// The candidate
        /// </summary>
        public AICandidate Candidate;
        /// <summary>
        /// The context
        /// </summary>
        public ShotContext Context;
        /// <summary>
        /// The outcome
        /// </summary>
        public ShotOutcome Outcome;
        /// <summary>
        /// The after physics
        /// </summary>
        public PoolPhysics AfterPhysics;
        /// <summary>
        /// The after match
        /// </summary>
        public MatchState AfterMatch;
        /// <summary>
        /// The next potential
        /// </summary>
        public float NextPotential;
        /// <summary>
        /// The pool event
        /// </summary>
        public List<PoolEvent> Events = new List<PoolEvent>();
    }

    /// <summary>
    /// The shot evaluator class
    /// </summary>
    public static class ShotEvaluator
    {
        /// <summary>
        /// The sim step
        /// </summary>
        public const float SimStep = 1f / 90f;
        /// <summary>
        /// The sim max seconds
        /// </summary>
        public const float SimMaxSeconds = 6.5f;

        /// <summary>
        /// Simulates the physics
        /// </summary>
        /// <param name="physics">The physics</param>
        /// <param name="match">The match</param>
        /// <param name="rules">The rules</param>
        /// <param name="candidate">The candidate</param>
        /// <returns>The result</returns>
        public static AISimulationResult Simulate(PoolPhysics physics, MatchState match, RulesEngine rules, AICandidate candidate)
        {
            AISimulationResult result = new AISimulationResult { Candidate = candidate };
            if (physics == null || match == null || rules == null || candidate == null) return result;
            PoolBall cue = physics.CueBall;
            if (cue == null || !cue.Active || !physics.AllStopped()) return result;
            PoolPhysics sim = physics.Clone();
            sim.SubSteps = 4;
            sim.Events.Clear();
            List<int> ballsAtStart = sim.Balls.Where(b => b.Active && b.Id != 0).Select(b => b.Id).ToList();
            float cueStartX = cue.X, cueStartY = cue.Y;
            if (!sim.StrikeCue(candidate.AimAngle, candidate.Power, candidate.SideSpin, candidate.TopSpin, candidate.Masse)) return result;
            List<PoolEvent> events = new List<PoolEvent>();
            events.AddRange(sim.DrainEvents());
            int steps = 0; int maxSteps = (int)(SimMaxSeconds / SimStep);
            while (!sim.AllStopped() && steps < maxSteps)
            {
                sim.Step(SimStep);
                events.AddRange(sim.DrainEvents());
                steps++;
            }
            ShotContext ctx = ShotContext.Build(events, match.IsBreak, match.CurrentPlayerIndex, ballsAtStart, candidate.CalledBallId, candidate.CalledPocketIndex);
            ctx.CueStartX = cueStartX; ctx.CueStartY = cueStartY;
            ctx.AppliedPower = candidate.Power; ctx.AppliedSideSpin = candidate.SideSpin; ctx.AppliedTopSpin = candidate.TopSpin; ctx.AppliedMasse = candidate.Masse;
            MatchState mAfter = match.Clone();
            ShotOutcome outcome = rules.ProcessShot(mAfter, ctx);
            result.Valid = true; result.Context = ctx; result.Outcome = outcome; result.AfterPhysics = sim; result.AfterMatch = mAfter; result.Events = events;
            return result;
        }

        /// <summary>
        /// Simples the pot potential using the specified match
        /// </summary>
        /// <param name="match">The match</param>
        /// <param name="rules">The rules</param>
        /// <param name="physics">The physics</param>
        /// <param name="playerIndex">The player index</param>
        /// <returns>The float</returns>
        public static float SimplePotPotential(MatchState match, RulesEngine rules, PoolPhysics physics, int playerIndex)
        {
            if (match == null || physics == null || match.GameOver) return 0f;
            PoolTable t = physics.Table;
            PoolBall cue = physics.CueBall;
            if (cue == null || !cue.Active || playerIndex < 0 || playerIndex >= match.Players.Count) return 0f;
            List<int> activeObjectIds = physics.Balls.Where(b => b.Active && b.Id != 0).Select(b => b.Id).ToList();
            // Evaluate from the perspective of a given player by using a temporary current-player index.
            MatchState probe = match.Clone(); probe.CurrentPlayerIndex = playerIndex;
            List<int> legal = rules.GetLegalTargetBallIds(probe, activeObjectIds);
            float best = 0f;
            float r = t.BallRadius;
            foreach (int id in legal)
            {
                PoolBall target = physics.GetBall(id);
                if (target == null || !target.Active) continue;
                for (int pi = 0; pi < t.Pockets.Length; pi++)
                {
                    PocketDef p = t.Pockets[pi];
                    float dx = p.X - target.X, dy = p.Y - target.Y;
                    float distTP = PoolMath.Length(dx, dy);
                    if (distTP < 0.001f) continue;
                    dx /= distTP; dy /= distTP;
                    float gx = target.X - dx * (2f * r), gy = target.Y - dy * (2f * r);
                    if (!RackSystem.IsInsideTable(t, gx, gy, r * 0.5f)) continue;
                    bool cuePath = TrajectoryPredictor.PathClear(physics, cue.X, cue.Y, gx, gy, r * 0.85f, 0, id);
                    bool objPath = TrajectoryPredictor.PathClear(physics, target.X, target.Y, p.X, p.Y, r * 0.7f, id, 0);
                    if (cuePath && objPath)
                    {
                        float cut = Math.Abs((float)Math.Atan2(dy, dx) - (float)Math.Atan2(gy - cue.Y, gx - cue.X));
                        float score = 1f - Math.Min(0.35f, distTP / 3f) - Math.Min(0.25f, Math.Abs(cut) / 3f);
                        if (score > best) best = score;
                    }
                    else if (objPath) best = Math.Max(best, 0.22f);
                }
            }
            return PoolMath.Clamp(best, 0f, 1f);
        }

        /// <summary>
        /// Scores the candidate using the specified profile
        /// </summary>
        /// <param name="profile">The profile</param>
        /// <param name="originalPhysics">The original physics</param>
        /// <param name="originalMatch">The original match</param>
        /// <param name="sim">The sim</param>
        /// <param name="rules">The rules</param>
        /// <returns>The score</returns>
        public static float ScoreCandidate(DifficultyProfile profile, PoolPhysics originalPhysics, MatchState originalMatch, AISimulationResult sim, RulesEngine rules)
        {
            if (sim == null || !sim.Valid) return -10000f;
            ShotContext ctx = sim.Context; ShotOutcome outcome = sim.Outcome; MatchState after = sim.AfterMatch; AICandidate c = sim.Candidate;
            int shooter = originalMatch.CurrentPlayerIndex;
            float score = 0f;
            if (outcome.GameOver)
            {
                score += outcome.WinnerIndex == shooter ? 5000f : -5000f;
            }
            if (outcome.Foul) score -= 480f;
            else
            {
                int objects = ctx.PocketedObjectBallIds.Count;
                score += objects * (90f + (c.IsBank ? 70f : 0f));
                if (c.TargetBallId >= 0 && ctx.PocketedInfos.Any(i => i.BallId == c.TargetBallId && (c.TargetPocket < 0 || i.PocketIndex == c.TargetPocket))) score += 140f;
                score += outcome.PointsScored * 70f;
                if (outcome.ContinueTurn) score += 95f;
            }
            if (ctx.CueBallPocketed) { /* already covered by foul */ }
            bool safetySuccess = c.IsSafety && !outcome.Foul && ctx.FirstContactBallId >= 0 && ctx.PocketedObjectBallIds.Count == 0;
            if (safetySuccess) score += profile.UseSafeties ? 150f : 60f;

            if (profile.PlanPosition && !outcome.GameOver && sim.AfterPhysics != null && !outcome.Foul)
            {
                if (outcome.ContinueTurn)
                {
                    float next = SimplePotPotential(after, rules, sim.AfterPhysics, after.CurrentPlayerIndex);
                    sim.NextPotential = next;
                    score += next * 130f;
                    // Prefer keeping the cue ball away from cushions and near the centre of the table for position play.
                    PoolBall cueAfter = sim.AfterPhysics.CueBall;
                    if (cueAfter != null && cueAfter.Active)
                    {
                        float edge = Math.Min(Math.Min(cueAfter.X, sim.AfterPhysics.Table.Width - cueAfter.X), Math.Min(cueAfter.Y, sim.AfterPhysics.Table.Height - cueAfter.Y));
                        score += Math.Min(1f, edge / 0.25f) * 18f;
                    }
                }
                else if (after.Players.Count > 0)
                {
                    float opp = SimplePotPotential(after, rules, sim.AfterPhysics, after.CurrentPlayerIndex);
                    sim.NextPotential = opp;
                    score -= opp * 120f;
                }
            }
            // Power cost: over-hitting unnecessarily is risky, under-hitting fails to reach.
            if (!c.IsBreak) score -= Math.Max(0f, c.Power - 0.82f) * 80f;
            // Slight preference for simpler direct shots over banks when scores tie.
            if (c.IsBank) score -= 25f;
            return score;
        }
    }

    /// <summary>
    /// The pool ai class
    /// </summary>
    public static class PoolAI
    {
        /// <summary>
        /// Chooses the shot using the specified physics
        /// </summary>
        /// <param name="physics">The physics</param>
        /// <param name="match">The match</param>
        /// <param name="rules">The rules</param>
        /// <param name="difficulty">The difficulty</param>
        /// <param name="seedOverride">The seed override</param>
        /// <returns>The shot</returns>
        public static AIShot ChooseShot(PoolPhysics physics, MatchState match, RulesEngine rules, AIDifficulty difficulty = AIDifficulty.Intermediate, int? seedOverride = null)
        {
            DifficultyProfile profile = DifficultyProfile.For(difficulty);
            AIShot shot = new AIShot();
            if (physics == null || match == null || rules == null) { shot.Description = "No shot"; return shot; }
            PoolBall cue = physics.CueBall;
            if (cue == null || !cue.Active) return shot;
            PoolTable t = physics.Table;
            int shooter = match.CurrentPlayerIndex;
            int seed = seedOverride ?? (match.ShotNumber * 7919 + match.RackNumber * 104729 + (int)difficulty * 15485863 + (int)match.Rules * 32452843 + 20260501);
            Random rng = new Random(seed);

            // Break shot: aim at the apex ball with a very small deterministic variation.
            if (match.IsBreak)
            {
                int apexId = 1;
                PoolBall apex = physics.GetBall(apexId);
                if (apex == null || !apex.Active) apex = physics.Balls.Where(b => b.Active && b.Id != 0).OrderBy(b => b.X).FirstOrDefault();
                if (apex != null)
                {
                    float dx = apex.X - cue.X, dy = apex.Y - cue.Y;
                    float angle = (float)Math.Atan2(dy, dx) + (float)((rng.NextDouble() - 0.5) * (0.006 + profile.AimErrorRadians * 0.4));
                    shot.AimAngle = angle; shot.Power = 0.98f; shot.TargetBallId = apex.Id; shot.Description = "Break shot at the rack";
                    return shot;
                }
            }

            List<int> activeObjectIds = physics.Balls.Where(b => b.Active && b.Id != 0).Select(b => b.Id).ToList();
            List<int> legal = rules.GetLegalTargetBallIds(match, activeObjectIds);
            List<AICandidate> candidates = new List<AICandidate>();
            float r = t.BallRadius;
            bool tenBallCall = rules.Mode == RulesMode.TenBall && match.Config.CallShot;

            // 1. Direct pot candidates: target ball -> ghost ball -> pocket.
            foreach (int id in legal)
            {
                PoolBall target = physics.GetBall(id);
                if (target == null || !target.Active) continue;
                for (int pi = 0; pi < t.Pockets.Length && candidates.Count < profile.MaxCandidates; pi++)
                {
                    PocketDef pocket = t.Pockets[pi];
                    float dx = pocket.X - target.X, dy = pocket.Y - target.Y;
                    float distTP = PoolMath.Length(dx, dy);
                    if (distTP < 0.001f) continue;
                    dx /= distTP; dy /= distTP;
                    float gx = target.X - dx * (2f * r), gy = target.Y - dy * (2f * r);
                    if (!RackSystem.IsInsideTable(t, gx, gy, r * 0.5f)) continue;
                    bool cuePath = TrajectoryPredictor.PathClear(physics, cue.X, cue.Y, gx, gy, r * 0.82f, 0, id);
                    bool objPath = TrajectoryPredictor.PathClear(physics, target.X, target.Y, pocket.X, pocket.Y, r * 0.65f, id, 0);
                    if (!cuePath || !objPath) continue;
                    float distCue = PoolMath.Length(gx - cue.X, gy - cue.Y);
                    float powerBase = PoolMath.Clamp(0.22f + distTP * 0.16f + distCue * 0.11f, 0.20f, 0.88f);
                    float angle = (float)Math.Atan2(gy - cue.Y, gx - cue.X);
                    AICandidate c = new AICandidate
                    {
                        AimAngle = angle, Power = powerBase, TargetBallId = id, TargetPocket = pi,
                        CalledBallId = tenBallCall ? id : -1, CalledPocketIndex = tenBallCall ? pi : -1
                    };
                    candidates.Add(c);
                    if (profile.UseSpin && candidates.Count < profile.MaxCandidates)
                    {
                        // Controlled topspin variant for position play while keeping the same ghost-ball line.
                        candidates.Add(new AICandidate
                        {
                            AimAngle = angle, Power = PoolMath.Clamp(powerBase * 0.88f, 0.18f, 0.82f), TopSpin = 0.35f * profile.SpinSkill,
                            TargetBallId = id, TargetPocket = pi, CalledBallId = tenBallCall ? id : -1, CalledPocketIndex = tenBallCall ? pi : -1
                        });
                    }
                    if (profile.UseSpin && distCue > 0.35f && candidates.Count < profile.MaxCandidates)
                    {
                        candidates.Add(new AICandidate
                        {
                            AimAngle = angle, Power = PoolMath.Clamp(powerBase * 0.95f, 0.20f, 0.86f), TopSpin = -0.32f * profile.SpinSkill,
                            TargetBallId = id, TargetPocket = pi, CalledBallId = tenBallCall ? id : -1, CalledPocketIndex = tenBallCall ? pi : -1
                        });
                    }
                }
            }

            // 2. Bank candidates (advanced and professional).
            if (profile.UseBanks)
            {
                int bankTargets = 0;
                foreach (int id in legal)
                {
                    if (bankTargets >= 2 || candidates.Count >= profile.MaxCandidates) break;
                    PoolBall target = physics.GetBall(id);
                    if (target == null || !target.Active) continue;
                    bankTargets++;
                    for (int pi = 0; pi < t.Pockets.Length && candidates.Count < profile.MaxCandidates; pi++)
                    {
                        for (int rail = 0; rail < 4 && candidates.Count < profile.MaxCandidates; rail++)
                        {
                            if (!TrajectoryPredictor.TryBuildBankAim(t, target.X, target.Y, pi, rail, out float gx, out float gy, out float bx, out float by)) continue;
                            if (!TrajectoryPredictor.PathClear(physics, cue.X, cue.Y, gx, gy, r * 0.80f, 0, id)) continue;
                            float dist = PoolMath.Length(gx - cue.X, gy - cue.Y) + PoolMath.Length(bx - target.X, by - target.Y);
                            float power = PoolMath.Clamp(0.46f + dist * 0.14f, 0.42f, 0.95f);
                            candidates.Add(new AICandidate
                            {
                                AimAngle = (float)Math.Atan2(gy - cue.Y, gx - cue.X), Power = power, TargetBallId = id, TargetPocket = pi, IsBank = true,
                                CalledBallId = tenBallCall ? id : -1, CalledPocketIndex = tenBallCall ? pi : -1
                            });
                        }
                    }
                }
            }

            // 3. Safety candidates and legal-contact fallbacks.
            if (profile.UseSafeties && candidates.Count < profile.MaxCandidates)
            {
                foreach (int id in legal.Take(3))
                {
                    if (candidates.Count >= profile.MaxCandidates) break;
                    PoolBall target = physics.GetBall(id);
                    if (target == null || !target.Active) continue;
                    float angle = (float)Math.Atan2(target.Y - cue.Y, target.X - cue.X);
                    float offset = (rng.NextDouble() < 0.5 ? -1f : 1f) * 0.035f * (float)(0.5 + rng.NextDouble());
                    candidates.Add(new AICandidate { AimAngle = angle + offset, Power = 0.34f, TargetBallId = id, TargetPocket = -1, IsSafety = true, TopSpin = 0.12f * profile.SpinSkill });
                }
            }
            if (candidates.Count == 0)
            {
                foreach (int id in legal)
                {
                    PoolBall target = physics.GetBall(id);
                    if (target == null || !target.Active) continue;
                    float angle = (float)Math.Atan2(target.Y - cue.Y, target.X - cue.X);
                    candidates.Add(new AICandidate { AimAngle = angle, Power = profile.Difficulty == AIDifficulty.Beginner ? 0.42f : 0.34f, TargetBallId = id, IsSafety = true });
                }
            }
            // 4. If still nothing (e.g. no legal target), nudge toward the nearest object ball.
            if (candidates.Count == 0)
            {
                PoolBall nearest = physics.Balls.Where(b => b.Active && b.Id != 0).OrderBy(b => PoolMath.Length(b.X - cue.X, b.Y - cue.Y)).FirstOrDefault();
                float angle = nearest != null ? (float)Math.Atan2(nearest.Y - cue.Y, nearest.X - cue.X) : 0f;
                candidates.Add(new AICandidate { AimAngle = angle, Power = 0.35f, TargetBallId = nearest != null ? nearest.Id : -1 });
            }

            // 5. Simulate and evaluate every candidate using the same physics and rules as the player.
            List<AISimulationResult> evaluated = new List<AISimulationResult>();
            int maxSim = Math.Min(profile.MaxCandidates, candidates.Count);
            for (int i = 0; i < maxSim; i++)
            {
                AISimulationResult sim = ShotEvaluator.Simulate(physics, match, rules, candidates[i]);
                if (!sim.Valid) continue;
                sim.Candidate.Score = ShotEvaluator.ScoreCandidate(profile, physics, match, sim, rules);
                evaluated.Add(sim);
            }
            if (evaluated.Count == 0)
            {
                AICandidate fallback = candidates[0];
                return new AIShot { AimAngle = fallback.AimAngle, Power = fallback.Power, TargetBallId = fallback.TargetBallId, TargetPocketIndex = fallback.TargetPocket, Description = "Fallback legal contact" };
            }
            evaluated = evaluated.OrderByDescending(e => e.Candidate.Score).ToList();
            // Difficulty affects selection: stronger profiles take the best evaluated shot; beginners sometimes pick a lower-ranked option.
            int top = Math.Min(profile.TopK, evaluated.Count);
            int pick = 0;
            if (profile.Difficulty == AIDifficulty.Beginner)
            {
                double roll = rng.NextDouble();
                if (roll < 0.35 && top > 1) pick = 1;
                else if (roll < 0.50 && top > 2) pick = 2;
                else if (roll < 0.62 && top > 3) pick = Math.Min(top - 1, 3 + rng.Next(Math.Max(1, top - 3)));
            }
            else if (profile.Difficulty == AIDifficulty.Intermediate)
            {
                if (rng.NextDouble() < 0.22 && top > 1) pick = 1;
            }
            else if (profile.Difficulty == AIDifficulty.Advanced)
            {
                if (rng.NextDouble() < 0.12 && top > 1) pick = 1;
            }
            AISimulationResult chosen = evaluated[pick];
            AICandidate cb = chosen.Candidate;

            // Execution error makes lower difficulties miss more often while preserving rational shot selection.
            float errorRoll = (float)(rng.NextDouble() * 2.0 - 1.0);
            float aimError = errorRoll * profile.AimErrorRadians;
            float powerErrorRoll = (float)(rng.NextDouble() * 2.0 - 1.0);
            float finalPower = PoolMath.Clamp(cb.Power + powerErrorRoll * profile.PowerError, 0.08f, 1f);
            float finalSide = cb.SideSpin * profile.SpinSkill + (profile.SpinSkill > 0f ? (float)((rng.NextDouble() - 0.5) * 0.06 * (1f - profile.SpinSkill)) : 0f);
            float finalTop = cb.TopSpin * profile.SpinSkill;
            shot.AimAngle = cb.AimAngle + aimError;
            shot.Power = finalPower;
            shot.SideSpin = PoolMath.Clamp(finalSide, -1f, 1f);
            shot.TopSpin = PoolMath.Clamp(finalTop, -1f, 1f);
            shot.Masse = cb.Masse;
            shot.CalledBallId = cb.CalledBallId;
            shot.CalledPocketIndex = cb.CalledPocketIndex;
            shot.TargetBallId = cb.TargetBallId;
            shot.TargetPocketIndex = cb.TargetPocket;
            shot.Score = cb.Score;
            string pocketName = cb.TargetPocket >= 0 ? PocketName(cb.TargetPocket) : "safe area";
            shot.Description = (cb.IsSafety ? "Safety" : cb.IsBank ? "Bank" : "Pot") + " ball " + (cb.TargetBallId >= 0 ? cb.TargetBallId.ToString() : "?") + " toward " + pocketName + " (" + Math.Round(finalPower * 100) + "% power, score " + Math.Round(cb.Score) + ")";
            return shot;
        }

        /// <summary>
        /// Pockets the name using the specified pocket index
        /// </summary>
        /// <param name="pocketIndex">The pocket index</param>
        /// <returns>The string</returns>
        public static string PocketName(int pocketIndex)
        {
            switch (pocketIndex)
            {
                case 0: return "top-left corner";
                case 1: return "top side";
                case 2: return "top-right corner";
                case 3: return "bottom-left corner";
                case 4: return "bottom side";
                case 5: return "bottom-right corner";
                default: return "open table";
            }
        }
    }
}
