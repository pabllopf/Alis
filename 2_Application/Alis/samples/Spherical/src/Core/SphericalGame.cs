// --------------------------------------------------------------------------
//  File:SphericalGame.cs
//  Alis: SPHERICAL - fixed-step game orchestrator, modes, challenge rules, hazards, checkpoints, results and progression hand-off
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Spherical
{
    public sealed class SphericalGame
    {
        public SphericalConfiguration Config;
        public SphericalLevelDef LevelDef { get; private set; }
        public LevelRuntime Runtime { get; private set; }
        public PlayState State { get; private set; } = PlayState.Playing;
        public GameMode Mode { get; private set; } = GameMode.Campaign;
        public ChallengeDef Challenge { get; private set; }
        public SphericalRunResult LastResult { get; private set; }
        public float LevelTime { get; private set; }
        public float Accumulator { get; private set; }
        public float FixedStep = SphericalConstants.FixedStep;
        public int MaxStepsPerFrame = 24;
        public int LastStepCount { get; private set; }
        public float RealTime { get; private set; }
        public float Shake { get; private set; }
        public int Restarts { get; private set; }
        public int Failures { get; private set; }
        public bool TimeExpired { get; private set; }
        public bool FailedChallenge { get; private set; }
        public string FailureReason { get; private set; } = string.Empty;
        public bool RestrictJump { get; private set; }
        public bool NoRestartRule { get; private set; }
        public bool NoLostObjectsRule { get; private set; }
        public bool HasForbiddenMaterial { get; private set; }
        public MaterialType ForbiddenMaterial { get; private set; }
        public float ChallengeTimeRemaining { get; private set; }
        public bool HasChallengeTimeLimit { get; private set; }
        public bool Completed => State == PlayState.Completed;
        public bool Playing => State == PlayState.Playing;
        public bool Paused => State == PlayState.Paused;
        public SphericalSettings Settings => Config?.Settings ?? new SphericalSettings();
        public bool IsChallenge => Challenge != null || Mode == GameMode.Challenge;
        private bool _jumpLatch;
        private bool _interactLatch;
        private float _respawnCooldown;

        public SphericalGame(SphericalConfiguration config = null)
        {
            Config = config;
        }

        public void StartLevel(int campaignIndex, GameMode mode = GameMode.Campaign, ChallengeDef challenge = null)
        {
            SphericalLevelDef def = campaignIndex <= 0 ? LevelCatalog.CreateSandbox() : LevelCatalog.Get(campaignIndex);
            StartLevel(def, mode, challenge);
        }

        public void StartLevel(SphericalLevelDef def, GameMode mode = GameMode.Campaign, ChallengeDef challenge = null)
        {
            if (def == null) def = LevelCatalog.CreateSandbox();
            LevelDef = LevelSerializer.Clone(def);
            if (LevelDef.CampaignIndex == 0 && string.IsNullOrEmpty(LevelDef.Id)) LevelDef.Id = "custom";
            Mode = challenge != null ? GameMode.Challenge : mode;
            Challenge = challenge;
            Restarts = 0; Failures = 0; LevelTime = 0f; Accumulator = 0f; LastResult = null; FailedChallenge = false; TimeExpired = false; FailureReason = string.Empty;
            _jumpLatch = false; _interactLatch = false; _respawnCooldown = 0f;
            ApplyRulesFromChallenge();
            Runtime = BuildRuntime();
            State = PlayState.Playing;
            if (Config?.Progress != null && LevelDef.CampaignIndex >= 1)
            {
                LevelProgress lp = Config.Progress.Get(LevelDef.Id);
                lp.Attempts++;
                Config.Progress.LastLevelId = LevelDef.Id;
                Config.Progress.LastMode = (int)Mode;
            }
        }

        private void ApplyRulesFromChallenge()
        {
            RestrictJump = false; NoRestartRule = false; NoLostObjectsRule = false; HasForbiddenMaterial = false; HasChallengeTimeLimit = false;
            ChallengeTimeRemaining = 0f;
            if (Challenge != null)
            {
                switch (Challenge.Restriction)
                {
                    case ChallengeRestriction.NoJump: RestrictJump = true; break;
                    case ChallengeRestriction.TimeLimit: HasChallengeTimeLimit = true; ChallengeTimeRemaining = Challenge.TimeLimit; break;
                    case ChallengeRestriction.NoLostObjects: NoLostObjectsRule = true; break;
                    case ChallengeRestriction.ForbidMaterial: HasForbiddenMaterial = true; ForbiddenMaterial = Challenge.ForbiddenMaterial; break;
                    case ChallengeRestriction.NoRestart: NoRestartRule = true; break;
                    case ChallengeRestriction.EnergyOnly: HasChallengeTimeLimit = true; ChallengeTimeRemaining = Challenge.TimeLimit > 0f ? Challenge.TimeLimit : 30f; break;
                    case ChallengeRestriction.HeavyOnly: break;
                }
            }
            if (Mode == GameMode.PerfectRun) NoRestartRule = true;
        }

        private LevelRuntime BuildRuntime()
        {
            LevelRuntime rt = LevelLoader.Load(LevelDef);
            if (Challenge != null)
            {
                if (Challenge.ForcedSphere.HasValue || Challenge.Restriction == ChallengeRestriction.HeavyOnly || Challenge.Restriction == ChallengeRestriction.EnergyOnly)
                {
                    SphereType forced = Challenge.ForcedSphere ?? (Challenge.Restriction == ChallengeRestriction.EnergyOnly ? SphereType.Energy : SphereType.Heavy);
                    rt.ForcedSphere = forced;
                    rt.AllowedSpheresOverride = new List<SphereType> { forced };
                    rt.CurrentSphereIndex = 0;
                    rt.Player.SetType(forced);
                }
            }
            rt.RespawnX = LevelDef.StartX; rt.RespawnY = LevelDef.StartY;
            return rt;
        }

        public void Pause()
        {
            if (State == PlayState.Playing) State = PlayState.Paused;
        }

        public void Resume()
        {
            if (State == PlayState.Paused) State = PlayState.Playing;
        }

        public void RestartLevel()
        {
            if (State == PlayState.Completed) return;
            if (NoRestartRule || Mode == GameMode.PerfectRun)
            {
                FailedChallenge = true; FailureReason = "Restart is not allowed in this run."; State = PlayState.Failed;
                Runtime?.Emit(SphericalEventType.Defeat, Runtime.Player.Body.X, Runtime.Player.Body.Y, 0f, FailureReason);
                return;
            }
            Restarts++;
            RestartRuntime(false);
        }

        private void RestartRuntime(bool countFailure)
        {
            Accumulator = 0f; LevelTime = 0f; _jumpLatch = false; _interactLatch = false; _respawnCooldown = 0f;
            Runtime = BuildRuntime();
            if (countFailure) Failures++;
            if (Challenge != null && HasChallengeTimeLimit) ChallengeTimeRemaining = Challenge.Restriction == ChallengeRestriction.EnergyOnly && Challenge.TimeLimit <= 0f ? 30f : Challenge.TimeLimit;
            State = PlayState.Playing;
        }

        public void Update(double deltaSeconds, SphericalInput input)
        {
            if (State != PlayState.Playing || Runtime == null) return;
            if (double.IsNaN(deltaSeconds) || deltaSeconds <= 0.0) return;
            float frame = (float)Math.Min(SphericalConstants.MaxFrameDelta, deltaSeconds);
            RealTime += frame;
            if (input.JumpPressed) _jumpLatch = true;
            if (input.InteractPressed) _interactLatch = true;
            if (input.RestartPressed) { RestartLevel(); return; }
            Accumulator += frame;
            int steps = 0;
            while (Accumulator >= FixedStep && steps < MaxStepsPerFrame && State == PlayState.Playing)
            {
                StepFixed(FixedStep, input);
                Accumulator -= FixedStep;
                steps++;
            }
            if (steps >= MaxStepsPerFrame) Accumulator = 0f;
            LastStepCount = steps;
            if (Shake > 0f) Shake = Math.Max(0f, Shake - frame * 28f);
        }

        private SphericalInput ConsumeStepInput(SphericalInput frame)
        {
            SphericalInput step = frame;
            step.JumpPressed = _jumpLatch; _jumpLatch = false;
            step.InteractPressed = _interactLatch; _interactLatch = false;
            if (RestrictJump) { step.JumpPressed = false; step.JumpHeld = false; }
            step.RestartPressed = false;
            return step;
        }

        private void StepFixed(float dt, SphericalInput frame)
        {
            LevelRuntime rt = Runtime;
            LevelTime += dt;
            rt.Elapsed += dt;
            if (_respawnCooldown > 0f) _respawnCooldown = Math.Max(0f, _respawnCooldown - dt);
            if (HasChallengeTimeLimit)
            {
                ChallengeTimeRemaining -= dt;
                if (ChallengeTimeRemaining <= 0f) { FailRun("Time limit expired."); return; }
            }
            SphericalInput input = ConsumeStepInput(frame);
            if (input.InteractPressed) MechanismSystem.HandleInteract(rt);
            MechanismSystem.Update(dt, rt);
            CollectibleSystem.PrepareEnergyBarriers(rt);
            rt.Player.Step(dt, input, rt.Physics, Settings.Controls);
            for (int i = 0; i < rt.Player.Events.Count; i++)
            {
                SphericalEvent e = rt.Player.Events[i];
                rt.Events.Add(e);
                if (e.Type == SphericalEventType.Jump) { }
                if (e.Type == SphericalEventType.Land) { Shake = Math.Max(Shake, Math.Min(9f, e.Value / 90f)); rt.Emit(SphericalEventType.Hit, e.X, e.Y, e.Value * 0.4f, "land"); }
                if (e.Type == SphericalEventType.Mechanism) rt.SetMessage(e.Text, 1.8f);
            }
            rt.PreStepX = rt.Player.Body.X; rt.PreStepY = rt.Player.Body.Y;
            rt.Physics.Step(dt);
            ProcessImpacts(rt);
            // Challenge restrictions.
            if (HasForbiddenMaterial && rt.Player.Body.Grounded && rt.Player.Body.GroundMaterial == ForbiddenMaterial)
            {
                FailRun("Touched forbidden surface: " + MaterialCatalog.Get(ForbiddenMaterial).Name + ".");
                return;
            }
            if (NoLostObjectsRule)
            {
                for (int i = 0; i < rt.Objects.Count; i++)
                {
                    RuntimeObject ro = rt.Objects[i];
                    if (ro == null || ro.Body == null) continue;
                    if (ro.Body.Y > LevelDef.Height + 140f || ro.Body.X < -200f || ro.Body.X > LevelDef.Width + 200f)
                    {
                        FailRun("A physical object was lost."); return;
                    }
                }
            }
            // Hazards and respawn handling.
            if (_respawnCooldown <= 0f)
            {
                RuntimeHazard hit = HazardSystem.Update(dt, rt);
                if (hit != null)
                {
                    Failures++;
                    rt.Failures++;
                    rt.Deaths++;
                    rt.Emit(SphericalEventType.Hazard, hit.X, hit.Y, (float)hit.Def.Kind, hit.Def.Kind.ToString());
                    Shake = Math.Max(Shake, 10f);
                    if (NoRestartRule || Mode == GameMode.PerfectRun)
                    {
                        FailRun("Hazard hit: " + hit.Def.Kind + ".");
                        return;
                    }
                    rt.RespawnPlayer();
                    _respawnCooldown = 0.35f;
                    rt.SetMessage("Respawned" + (rt.RespawnX != LevelDef.StartX || rt.RespawnY != LevelDef.StartY ? " at checkpoint" : " at start"), 2.0f);
                    rt.Emit(SphericalEventType.Defeat, rt.RespawnX, rt.RespawnY, 0f, "Hazard");
                    return;
                }
            }
            // Energy barriers may need clearing while respawning; collectibles/goal.
            if (CollectibleSystem.Update(dt, rt))
            {
                CompleteLevel();
            }
            if (rt.MessageTimer > 0f) rt.MessageTimer = Math.Max(0f, rt.MessageTimer - dt);
        }

        private void ProcessImpacts(LevelRuntime rt)
        {
            PhysicsBody player = rt.Player.Body;
            int emitted = 0;
            for (int i = 0; i < rt.Physics.Impacts.Count && emitted < 6; i++)
            {
                ImpactEvent imp = rt.Physics.Impacts[i];
                bool involvesPlayer = imp.BodyA == player || imp.BodyB == player;
                if (!involvesPlayer && imp.Speed < 260f) continue;
                if (imp.Speed < 90f) continue;
                if (involvesPlayer && imp.Speed > 110f)
                {
                    SphericalEventType type = imp.IsBounce ? SphericalEventType.Bounce : SphericalEventType.Hit;
                    rt.Emit(type, imp.X, imp.Y, imp.Speed, MaterialCatalog.Get(imp.BodyA == player ? imp.MaterialB : imp.MaterialA).Name + "|" + (imp.IsBounce ? "bounce" : "hit"));
                    if (imp.Speed > 260f) Shake = Math.Max(Shake, Math.Min(8f, imp.Speed / 70f));
                    emitted++;
                }
            }
        }

        private void FailRun(string reason)
        {
            FailedChallenge = true;
            FailureReason = reason ?? "Failed";
            State = PlayState.Failed;
            LevelRuntime rt = Runtime;
            if (rt?.Player?.Body != null)
            {
                rt.Emit(SphericalEventType.Defeat, rt.Player.Body.X, rt.Player.Body.Y, 0f, FailureReason);
                rt.SetMessage(FailureReason, 3f);
            }
            LastResult = CreateResult(false);
            if (Challenge != null && Config?.Progress != null)
            {
                LevelProgress lp = Config.Progress.Get(LevelDef.Id);
                lp.Attempts++;
                Config.Progress.SaveProgressSafe(this);
            }
        }

        public void ForceFailForTests(string reason) => FailRun(reason);

        private void CompleteLevel()
        {
            LevelRuntime rt = Runtime;
            State = PlayState.Completed;
            rt.Completed = true;
            SphericalRunResult result = CreateResult(true);
            int stars = ProgressionSystem.ApplyResult(Config?.Progress, LevelDef, result, Challenge, Mode);
            if (Config?.Progress == null) result.Stars = StarRating.Calculate(LevelDef, result);
            else if (stars == 0) result.Stars = StarRating.Calculate(LevelDef, result);
            LastResult = result;
            rt.Emit(SphericalEventType.Victory, LevelDef.GoalX, LevelDef.GoalY, result.Stars, "Level complete");
            if (Config != null) Config.SaveProgress();
        }

        public SphericalRunResult CreateResult(bool completed)
        {
            LevelRuntime rt = Runtime;
            SphericalRunResult r = new SphericalRunResult
            {
                LevelIndex = LevelDef?.CampaignIndex ?? 0, LevelName = LevelDef?.Name ?? string.Empty, Theme = LevelDef?.Theme ?? WorldTheme.GreenValley,
                Mode = Mode, TimeSeconds = LevelTime, Restarts = Restarts, Failures = Failures, Deaths = rt?.Deaths ?? 0,
                Orbs = rt?.OrbsCollected ?? 0, TotalOrbs = LevelDef?.TotalOrbs ?? 0, TotalKeys = LevelDef?.TotalKeys ?? 0, TotalGolden = LevelDef?.TotalGolden ?? 0, Keys = rt?.KeysCollected ?? 0,
                GoldenSpheres = rt?.GoldenCollected ?? 0, SecretsFound = rt?.SecretsFound ?? 0, TotalSecrets = LevelDef?.Secrets?.Count ?? 0,
                Completed = completed, ChallengeId = Challenge?.Id ?? string.Empty
            };
            r.Stars = completed ? StarRating.Calculate(LevelDef, r) : 0;
            int timeBonus = completed ? (int)Math.Max(0f, (LevelDef.ParTime - (float)LevelTime) * 125f) : 0;
            r.Score = (completed ? 1000 : 0) + timeBonus + r.Orbs * 40 + r.Keys * 80 + r.GoldenSpheres * 160 + r.SecretsFound * 120 + r.Stars * 150 - r.Restarts * 50 - r.Failures * 30;
            if (r.Score < 0) r.Score = 0;
            return r;
        }

        public void DrainEvents(List<SphericalEvent> destination)
        {
            if (destination == null) { Runtime?.Events.Clear(); return; }
            if (Runtime == null) return;
            for (int i = 0; i < Runtime.Events.Count; i++) destination.Add(Runtime.Events[i]);
            Runtime.Events.Clear();
        }

        public void DrainEventsToRuntime() { }
    }

    internal static class ProgressSaveExtensions
    {
        public static void SaveProgressSafe(this ProgressState progress, SphericalGame game)
        {
            if (game?.Config == null) return;
            SphericalSaveSystem.SaveProgress(game.Config.Directory, progress, out _);
        }
    }
}
