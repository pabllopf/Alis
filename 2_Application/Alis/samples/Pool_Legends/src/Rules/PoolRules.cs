// --------------------------------------------------------------------------
//  File:PoolRules.cs
//  Alis: POOL LEGENDS - match state, shot context and independent rules engines for every billiards modality
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.PoolLegends
{
    /// <summary>
    /// The player state class
    /// </summary>
    public sealed class PlayerState
    {
        /// <summary>
        /// The index
        /// </summary>
        public int Index;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The is ai
        /// </summary>
        public bool IsAI;
        /// <summary>
        /// The none
        /// </summary>
        public PlayerGroup Group = PlayerGroup.None;
        /// <summary>
        /// The score
        /// </summary>
        public int Score;
        /// <summary>
        /// The fouls
        /// </summary>
        public int Fouls;
        /// <summary>
        /// The racks won
        /// </summary>
        public int RacksWon;
        /// <summary>
        /// The eliminated
        /// </summary>
        public bool Eliminated;
        /// <summary>
        /// The shots
        /// </summary>
        public int Shots;
        /// <summary>
        /// The balls pocketed
        /// </summary>
        public int BallsPocketed;
        /// <summary>
        /// Gets the value of the fouls this match
        /// </summary>
        public int FoulsThisMatch => Fouls;

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The player state</returns>
        public PlayerState Clone() => (PlayerState)MemberwiseClone();
    }

    /// <summary>
    /// The match state class
    /// </summary>
    public sealed class MatchState
    {
        /// <summary>
        /// The quick match
        /// </summary>
        public PoolGameMode Mode = PoolGameMode.QuickMatch;
        /// <summary>
        /// The eight ball
        /// </summary>
        public RulesMode Rules = RulesMode.EightBall;
        /// <summary>
        /// The rules config
        /// </summary>
        public RulesConfig Config = new RulesConfig();
        /// <summary>
        /// The player state
        /// </summary>
        public List<PlayerState> Players = new List<PlayerState>();
        /// <summary>
        /// The current player index
        /// </summary>
        public int CurrentPlayerIndex;
        /// <summary>
        /// The is open table
        /// </summary>
        public bool IsOpenTable = true;
        /// <summary>
        /// The is break
        /// </summary>
        public bool IsBreak = true;
        /// <summary>
        /// The is ball in hand
        /// </summary>
        public bool IsBallInHand;
        /// <summary>
        /// The shot number
        /// </summary>
        public int ShotNumber;
        /// <summary>
        /// The rack number
        /// </summary>
        public int RackNumber = 1;
        /// <summary>
        /// The game over
        /// </summary>
        public bool GameOver;
        /// <summary>
        /// The winner index
        /// </summary>
        public int WinnerIndex = -1;
        /// <summary>
        /// The empty
        /// </summary>
        public string StatusMessage = string.Empty;
        /// <summary>
        /// The last outcome
        /// </summary>
        public ShotOutcome LastOutcome;
        /// <summary>
        /// The called ball id
        /// </summary>
        public int CalledBallId = -1;
        /// <summary>
        /// The called pocket index
        /// </summary>
        public int CalledPocketIndex = -1;
        /// <summary>
        /// The free practice
        /// </summary>
        public bool FreePractice;
        /// <summary>
        /// The pending ball in hand
        /// </summary>
        public bool PendingBallInHand;
        /// <summary>
        /// The ball in hand behind head string
        /// </summary>
        public bool BallInHandBehindHeadString;

        /// <summary>
        /// Gets the value of the current player
        /// </summary>
        public PlayerState CurrentPlayer => Players.Count == 0 ? null : Players[Math.Max(0, Math.Min(Players.Count - 1, CurrentPlayerIndex))];
        /// <summary>
        /// Gets the value of the player count
        /// </summary>
        public int PlayerCount => Players.Count;

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The </returns>
        public MatchState Clone()
        {
            MatchState m = new MatchState
            {
                Mode = Mode, Rules = Rules, Config = (Config ?? new RulesConfig()).Clone(), CurrentPlayerIndex = CurrentPlayerIndex,
                IsOpenTable = IsOpenTable, IsBreak = IsBreak, IsBallInHand = IsBallInHand, ShotNumber = ShotNumber, RackNumber = RackNumber,
                GameOver = GameOver, WinnerIndex = WinnerIndex, StatusMessage = StatusMessage, CalledBallId = CalledBallId,
                CalledPocketIndex = CalledPocketIndex, FreePractice = FreePractice, PendingBallInHand = PendingBallInHand,
                BallInHandBehindHeadString = BallInHandBehindHeadString
            };
            for (int i = 0; i < Players.Count; i++) m.Players.Add(Players[i].Clone());
            m.LastOutcome = LastOutcome == null ? null : LastOutcome.Clone();
            return m;
        }

        /// <summary>
        /// Indexes the of player using the specified p
        /// </summary>
        /// <param name="p">The </param>
        /// <returns>The int</returns>
        public int IndexOfPlayer(PlayerState p) => p == null ? 0 : Players.IndexOf(p);
    }

    /// <summary>
    /// The pocketed info class
    /// </summary>
    public sealed class PocketedInfo
    {
        /// <summary>
        /// The ball id
        /// </summary>
        public int BallId;
        /// <summary>
        /// The pocket index
        /// </summary>
        public int PocketIndex;
        /// <summary>
        /// The after first contact
        /// </summary>
        public bool AfterFirstContact;
    }

    /// <summary>
    /// The shot context class
    /// </summary>
    public sealed class ShotContext
    {
        /// <summary>
        /// The is break
        /// </summary>
        public bool IsBreak;
        /// <summary>
        /// The shooter index
        /// </summary>
        public int ShooterIndex;
        /// <summary>
        /// The first contact ball id
        /// </summary>
        public int FirstContactBallId = -1;
        /// <summary>
        /// The cue ball pocketed
        /// </summary>
        public bool CueBallPocketed;
        /// <summary>
        /// The cushion after contact
        /// </summary>
        public bool CushionAfterContact;
        /// <summary>
        /// The cushion hit count
        /// </summary>
        public int CushionHitCount;
        /// <summary>
        /// The cushion hits after contact
        /// </summary>
        public int CushionHitsAfterContact;
        /// <summary>
        /// The hash set
        /// </summary>
        public HashSet<int> CushionBallIdsAfterContact = new HashSet<int>();
        /// <summary>
        /// The pocketed info
        /// </summary>
        public List<PocketedInfo> PocketedInfos = new List<PocketedInfo>();
        /// <summary>
        /// The hash set
        /// </summary>
        public HashSet<int> BallsOnTableAtStart = new HashSet<int>();
        /// <summary>
        /// The called ball id
        /// </summary>
        public int CalledBallId = -1;
        /// <summary>
        /// The called pocket index
        /// </summary>
        public int CalledPocketIndex = -1;
        /// <summary>
        /// The cue strike count
        /// </summary>
        public int CueStrikeCount;
        /// <summary>
        /// The cue start
        /// </summary>
        public float CueStartX, CueStartY;
        /// <summary>
        /// The applied power
        /// </summary>
        public float AppliedPower;
        /// <summary>
        /// The applied side spin
        /// </summary>
        public float AppliedSideSpin;
        /// <summary>
        /// The applied top spin
        /// </summary>
        public float AppliedTopSpin;
        /// <summary>
        /// The applied masse
        /// </summary>
        public float AppliedMasse;
        /// <summary>
        /// The hash set
        /// </summary>
        public HashSet<int> CueContactBallIds = new HashSet<int>();
        /// <summary>
        /// Gets the value of the any ball hit
        /// </summary>
        public bool AnyBallHit => FirstContactBallId >= 0;
        /// <summary>
        /// Gets the value of the pocketed ball ids
        /// </summary>
        public List<int> PocketedBallIds => PocketedInfos.Select(p => p.BallId).ToList();
        /// <summary>
        /// Gets the value of the pocketed object ball ids
        /// </summary>
        public List<int> PocketedObjectBallIds => PocketedInfos.Where(p => p.BallId != 0).Select(p => p.BallId).ToList();

        /// <summary>
        /// Builds the events
        /// </summary>
        /// <param name="events">The events</param>
        /// <param name="isBreak">The is break</param>
        /// <param name="shooterIndex">The shooter index</param>
        /// <param name="ballsAtStart">The balls at start</param>
        /// <param name="calledBallId">The called ball id</param>
        /// <param name="calledPocketIndex">The called pocket index</param>
        /// <returns>The ctx</returns>
        public static ShotContext Build(IEnumerable<PoolEvent> events, bool isBreak, int shooterIndex, IEnumerable<int> ballsAtStart, int calledBallId = -1, int calledPocketIndex = -1)
        {
            ShotContext ctx = new ShotContext { IsBreak = isBreak, ShooterIndex = shooterIndex, CalledBallId = calledBallId, CalledPocketIndex = calledPocketIndex };
            if (ballsAtStart != null) foreach (int id in ballsAtStart) ctx.BallsOnTableAtStart.Add(id);
            HashSet<int> cushionBallsBefore = new HashSet<int>();
            if (events != null)
            {
                foreach (PoolEvent ev in events)
                {
                    switch (ev.Type)
                    {
                        case PoolEventType.CueStrike:
                            ctx.CueStrikeCount++;
                            break;
                        case PoolEventType.BallHit:
                            if (ev.BallA == 0 || ev.BallB == 0)
                            {
                                int other = ev.BallA == 0 ? ev.BallB : ev.BallA;
                                if (ctx.FirstContactBallId < 0) ctx.FirstContactBallId = other;
                                if (other >= 0) ctx.CueContactBallIds.Add(other);
                            }
                            break;
                        case PoolEventType.Cushion:
                            ctx.CushionHitCount++;
                            if (ctx.FirstContactBallId >= 0)
                            {
                                ctx.CushionAfterContact = true;
                                ctx.CushionHitsAfterContact++;
                                ctx.CushionBallIdsAfterContact.Add(ev.BallA);
                            }
                            break;
                        case PoolEventType.Pocket:
                            bool after = ctx.FirstContactBallId >= 0;
                            ctx.PocketedInfos.Add(new PocketedInfo { BallId = ev.BallA, PocketIndex = ev.PocketIndex, AfterFirstContact = after });
                            if (ev.BallA == 0) ctx.CueBallPocketed = true;
                            break;
                    }
                }
            }
            return ctx;
        }
    }

    /// <summary>
    /// The shot outcome class
    /// </summary>
    public sealed class ShotOutcome
    {
        /// <summary>
        /// The foul
        /// </summary>
        public bool Foul;
        /// <summary>
        /// The empty
        /// </summary>
        public string FoulReason = string.Empty;
        /// <summary>
        /// The continue turn
        /// </summary>
        public bool ContinueTurn;
        /// <summary>
        /// The game over
        /// </summary>
        public bool GameOver;
        /// <summary>
        /// The winner index
        /// </summary>
        public int WinnerIndex = -1;
        /// <summary>
        /// The ball in hand
        /// </summary>
        public bool BallInHand;
        /// <summary>
        /// The re rack
        /// </summary>
        public bool ReRack;
        /// <summary>
        /// The re rack 14
        /// </summary>
        public bool ReRack14;
        /// <summary>
        /// The re rack full
        /// </summary>
        public bool ReRackFull;
        /// <summary>
        /// The rack won
        /// </summary>
        public bool RackWon;
        /// <summary>
        /// The rack winner index
        /// </summary>
        public int RackWinnerIndex = -1;
        /// <summary>
        /// The next player index
        /// </summary>
        public int NextPlayerIndex;
        /// <summary>
        /// The points scored
        /// </summary>
        public int PointsScored;
        /// <summary>
        /// The list
        /// </summary>
        public List<int> RespotBallIds = new List<int>();
        /// <summary>
        /// The empty
        /// </summary>
        public string Message = string.Empty;
        /// <summary>
        /// The scored
        /// </summary>
        public bool Scored;

        /// <summary>
        /// Clones this instance
        /// </summary>
        /// <returns>The shot outcome</returns>
        public ShotOutcome Clone() => new ShotOutcome
        {
            Foul = Foul, FoulReason = FoulReason, ContinueTurn = ContinueTurn, GameOver = GameOver, WinnerIndex = WinnerIndex,
            BallInHand = BallInHand, ReRack = ReRack, ReRack14 = ReRack14, ReRackFull = ReRackFull, RackWon = RackWon,
            RackWinnerIndex = RackWinnerIndex, NextPlayerIndex = NextPlayerIndex, PointsScored = PointsScored,
            RespotBallIds = new List<int>(RespotBallIds), Message = Message, Scored = Scored
        };
    }

    /// <summary>
    /// The rules engine class
    /// </summary>
    public abstract class RulesEngine
    {
        /// <summary>
        /// Gets or sets the value of the config
        /// </summary>
        public RulesConfig Config { get; set; }
        /// <summary>
        /// Gets the value of the mode
        /// </summary>
        public abstract RulesMode Mode { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="RulesEngine"/> class
        /// </summary>
        protected RulesEngine()
        {
            Config = new RulesConfig();
        }

        /// <summary>
        /// Initializes the match using the specified m
        /// </summary>
        /// <param name="m">The </param>
        public virtual void InitializeMatch(MatchState m)
        {
            m.Config = Config;
            m.IsOpenTable = true;
            m.IsBreak = true;
            m.IsBallInHand = false;
            m.BallInHandBehindHeadString = false;
            m.GameOver = false;
            m.WinnerIndex = -1;
            m.RackNumber = 1;
            m.ShotNumber = 0;
            m.LastOutcome = null;
            m.CalledBallId = -1; m.CalledPocketIndex = -1;
            for (int i = 0; i < m.Players.Count; i++)
            {
                PlayerState p = m.Players[i];
                p.Group = PlayerGroup.None; p.Score = 0; p.Fouls = 0; p.RacksWon = 0; p.Eliminated = false; p.Shots = 0; p.BallsPocketed = 0;
            }
        }

        /// <summary>
        /// Processes the shot using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ctx">The ctx</param>
        /// <returns>The shot outcome</returns>
        public abstract ShotOutcome ProcessShot(MatchState m, ShotContext ctx);

        /// <summary>
        /// Gets the legal target ball ids using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ballsOnTable">The balls on table</param>
        /// <returns>A list of int</returns>
        public virtual List<int> GetLegalTargetBallIds(MatchState m, ICollection<int> ballsOnTable)
        {
            return ballsOnTable == null ? new List<int>() : ballsOnTable.Where(id => id >= 1 && id <= 15).OrderBy(id => id).ToList();
        }

        /// <summary>
        /// Objectives the text using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ballsOnTable">The balls on table</param>
        /// <returns>The string</returns>
        public virtual string ObjectiveText(MatchState m, ICollection<int> ballsOnTable)
        {
            List<int> legal = GetLegalTargetBallIds(m, ballsOnTable);
            if (legal.Count == 0) return "No legal target balls";
            return "Legal targets: " + string.Join(", ", legal.Select(id => id == 8 ? "8-ball" : id.ToString()));
        }

        /// <summary>
        /// Others the player using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="shooter">The shooter</param>
        /// <returns>The int</returns>
        protected static int OtherPlayer(MatchState m, int shooter) => m.Players.Count <= 1 ? shooter : (shooter + 1) % m.Players.Count;

        /// <summary>
        /// Nexts the active player using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="shooter">The shooter</param>
        /// <returns>The shooter</returns>
        protected static int NextActivePlayer(MatchState m, int shooter)
        {
            if (m.Players.Count == 0) return 0;
            for (int step = 1; step <= m.Players.Count; step++)
            {
                int idx = (shooter + step) % m.Players.Count;
                if (!m.Players[idx].Eliminated) return idx;
            }
            return shooter;
        }

        /// <summary>
        /// Rails the foul using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="cfg">The cfg</param>
        /// <returns>The bool</returns>
        protected static bool RailFoul(ShotContext ctx, RulesConfig cfg)
        {
            if (!cfg.RequireRailAfterContact) return false;
            if (ctx.FirstContactBallId < 0) return false;
            if (ctx.PocketedObjectBallIds.Count > 0) return false;
            return !ctx.CushionAfterContact;
        }

        /// <summary>
        /// Breaks the cushion foul using the specified ctx
        /// </summary>
        /// <param name="ctx">The ctx</param>
        /// <param name="cfg">The cfg</param>
        /// <returns>The bool</returns>
        protected static bool BreakCushionFoul(ShotContext ctx, RulesConfig cfg)
        {
            if (!ctx.IsBreak || !cfg.BreakRequiresFourCushions) return false;
            return ctx.CushionBallIdsAfterContact.Count < 4;
        }

        /// <summary>
        /// Finishes the turn using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="shooter">The shooter</param>
        /// <param name="continueTurn">The continue turn</param>
        /// <param name="outcome">The outcome</param>
        protected void FinishTurn(MatchState m, int shooter, bool continueTurn, ShotOutcome outcome)
        {
            if (outcome.GameOver) { outcome.ContinueTurn = false; if (outcome.NextPlayerIndex < 0) outcome.NextPlayerIndex = outcome.WinnerIndex; m.CurrentPlayerIndex = outcome.NextPlayerIndex; m.IsBallInHand = false; m.StatusMessage = outcome.Message; m.LastOutcome = outcome; return; }
            outcome.ContinueTurn = continueTurn;
            if (!continueTurn) { outcome.NextPlayerIndex = OtherPlayer(m, shooter); m.CurrentPlayerIndex = outcome.NextPlayerIndex; }
            else { outcome.NextPlayerIndex = shooter; m.CurrentPlayerIndex = shooter; }
            m.IsBallInHand = outcome.BallInHand;
            m.StatusMessage = outcome.Message;
            m.LastOutcome = outcome;
        }
    }

    /// <summary>
    /// The eight ball rules class
    /// </summary>
    /// <seealso cref="RulesEngine"/>
    public sealed class EightBallRules : RulesEngine
    {
        /// <summary>
        /// The simplified
        /// </summary>
        private readonly bool _simplified;
        /// <summary>
        /// Gets the value of the mode
        /// </summary>
        public override RulesMode Mode => _simplified ? RulesMode.SimplifiedEightBall : RulesMode.EightBall;

        /// <summary>
        /// Initializes a new instance of the <see cref="EightBallRules"/> class
        /// </summary>
        /// <param name="simplified">The simplified</param>
        public EightBallRules(bool simplified = false)
        {
            _simplified = simplified;
            Config = RulesConfig.ForMode(Mode);
        }

        /// <summary>
        /// Initializes the match using the specified m
        /// </summary>
        /// <param name="m">The </param>
        public override void InitializeMatch(MatchState m)
        {
            base.InitializeMatch(m);
            m.IsOpenTable = true;
            for (int i = 0; i < m.Players.Count; i++) m.Players[i].Group = PlayerGroup.None;
        }

        /// <summary>
        /// Gets the legal target ball ids using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ballsOnTable">The balls on table</param>
        /// <returns>The result</returns>
        public override List<int> GetLegalTargetBallIds(MatchState m, ICollection<int> ballsOnTable)
        {
            List<int> result = new List<int>();
            if (ballsOnTable == null || m.Players.Count == 0) return result;
            PlayerState p = m.CurrentPlayer;
            if (m.IsOpenTable || p.Group == PlayerGroup.None)
            {
                result.AddRange(ballsOnTable.Where(id => id >= 1 && id <= 15 && id != 8).OrderBy(id => id));
                return result;
            }
            List<int> own = ballsOnTable.Where(id => PoolNames.IsBallOfGroup(id, p.Group)).OrderBy(id => id).ToList();
            if (own.Count > 0) return own;
            if (ballsOnTable.Contains(8)) result.Add(8);
            return result;
        }

        /// <summary>
        /// Objectives the text using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ballsOnTable">The balls on table</param>
        /// <returns>The string</returns>
        public override string ObjectiveText(MatchState m, ICollection<int> ballsOnTable)
        {
            PlayerState p = m.CurrentPlayer;
            if (m.IsOpenTable || p.Group == PlayerGroup.None) return "Open table - hit any solid or stripe (not the 8-ball)";
            bool cleared = ballsOnTable != null && !ballsOnTable.Any(id => PoolNames.IsBallOfGroup(id, p.Group));
            if (cleared) return "Group cleared - pocket the 8-ball to win";
            return "Group: " + PoolNames.GroupName(p.Group) + " - hit your group first";
        }

        /// <summary>
        /// Processes the shot using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ctx">The ctx</param>
        /// <returns>The outcome</returns>
        public override ShotOutcome ProcessShot(MatchState m, ShotContext ctx)
        {
            ShotOutcome outcome = new ShotOutcome();
            if (m.Players.Count == 0) return outcome;
            int shooter = ctx.ShooterIndex;
            PlayerState p = m.Players[shooter];
            int otherIdx = OtherPlayer(m, shooter);
            PlayerState opp = m.Players[otherIdx];
            bool cueScratch = ctx.CueBallPocketed;
            bool noContact = ctx.FirstContactBallId < 0;
            List<PocketedInfo> objectInfos = ctx.PocketedInfos.Where(i => i.BallId != 0).ToList();
            List<int> pocketedObjects = objectInfos.Select(i => i.BallId).ToList();
            bool eightPocketed = pocketedObjects.Contains(8);
            bool eightAfterContact = objectInfos.Any(i => i.BallId == 8 && i.AfterFirstContact);
            bool wasOpen = m.IsOpenTable || p.Group == PlayerGroup.None;
            bool clearedAtStart = p.Group != PlayerGroup.None && !ctx.BallsOnTableAtStart.Any(id => PoolNames.IsBallOfGroup(id, p.Group));

            // Break shot: 8-ball is re-spotted and the table remains open.
            if (ctx.IsBreak)
            {
                string breakFoul = string.Empty;
                if (noContact) breakFoul = "Break did not contact the rack";
                else if (cueScratch) breakFoul = "Cue ball scratched on the break";
                else if (BreakCushionFoul(ctx, Config)) breakFoul = "Break did not drive four balls to cushions";
                if (eightPocketed) outcome.RespotBallIds.Add(8);
                if (!string.IsNullOrEmpty(breakFoul))
                {
                    outcome.Foul = true; outcome.FoulReason = breakFoul; outcome.BallInHand = true; p.Fouls++;
                    m.IsOpenTable = true; m.IsBreak = false; m.CurrentPlayerIndex = otherIdx;
                    outcome.Message = "Foul: " + breakFoul + ". " + opp.Name + " has ball in hand.";
                    FinishTurn(m, shooter, false, outcome);
                    return outcome;
                }
                bool pocketedStayer = pocketedObjects.Any(id => id != 8);
                m.IsOpenTable = true; m.IsBreak = false;
                outcome.ContinueTurn = pocketedStayer;
                outcome.Message = pocketedStayer ? p.Name + " pockets on the break and continues. Table is open." : "Legal break. " + (eightPocketed ? "8-ball re-spotted. " : string.Empty) + "Table is open.";
                FinishTurn(m, shooter, pocketedStayer, outcome);
                return outcome;
            }

            string foulReason = string.Empty;
            if (noContact) foulReason = "No ball contacted";
            else if (cueScratch) foulReason = "Cue ball pocketed";
            else if (wasOpen)
            {
                if (ctx.FirstContactBallId == 8) foulReason = "8-ball contacted first on an open table";
            }
            else if (clearedAtStart)
            {
                if (ctx.FirstContactBallId != 8) foulReason = "Must contact the 8-ball first after clearing your group";
            }
            else if (!PoolNames.IsBallOfGroup(ctx.FirstContactBallId, p.Group))
            {
                foulReason = "Wrong group contacted first (" + ctx.FirstContactBallId + ")";
            }

            // Pocketing an opponent's ball is a foul only in the simplified bar-rules variant.
            if (string.IsNullOrEmpty(foulReason) && !wasOpen && _simplified && p.Group != PlayerGroup.None)
            {
                PlayerGroup own = p.Group;
                if (pocketedObjects.Any(id => id != 8 && PoolNames.IsBallOfGroup(id, PoolNames.Opposite(own)))) foulReason = "Pocketed an opponent's ball";
            }
            if (string.IsNullOrEmpty(foulReason) && RailFoul(ctx, Config)) foulReason = "No ball reached a cushion after contact";
            bool foul = !string.IsNullOrEmpty(foulReason);

            // Early 8-ball or 8-ball on a foul loses immediately.
            if (eightPocketed)
            {
                bool legalEight = clearedAtStart && !foul && eightAfterContact && ctx.FirstContactBallId == 8;
                if (legalEight)
                {
                    outcome.GameOver = true; outcome.WinnerIndex = shooter; outcome.ContinueTurn = false; outcome.NextPlayerIndex = shooter; outcome.Scored = true;
                    outcome.Message = p.Name + " pockets the 8-ball legally and wins the game!";
                    m.GameOver = true; m.WinnerIndex = shooter; m.StatusMessage = outcome.Message; m.LastOutcome = outcome; m.CurrentPlayerIndex = shooter; m.IsBallInHand = false; m.IsBreak = false;
                    return outcome;
                }
                outcome.GameOver = true; outcome.WinnerIndex = otherIdx; outcome.ContinueTurn = false; outcome.NextPlayerIndex = otherIdx;
                outcome.Message = p.Name + " pocketed the 8-ball " + (clearedAtStart ? "on a foul" : "too early") + ". " + opp.Name + " wins!";
                m.GameOver = true; m.WinnerIndex = otherIdx; m.StatusMessage = outcome.Message; m.LastOutcome = outcome; m.CurrentPlayerIndex = otherIdx; m.IsBallInHand = false; m.IsBreak = false;
                return outcome;
            }

            if (foul)
            {
                outcome.Foul = true; outcome.FoulReason = foulReason; outcome.BallInHand = true; outcome.ContinueTurn = false; p.Fouls++;
                m.IsBallInHand = outcome.BallInHand; m.IsBreak = false;
                outcome.Message = "Foul: " + foulReason + ". " + opp.Name + " has ball in hand.";
                FinishTurn(m, shooter, false, outcome);
                return outcome;
            }

            // Assign groups on the first legal pocket from an open table.
            if (wasOpen && pocketedObjects.Any(id => id != 8))
            {
                int firstId = objectInfos.First(i => i.BallId != 8).BallId;
                PlayerGroup assigned = firstId >= 1 && firstId <= 7 ? PlayerGroup.Solids : PlayerGroup.Stripes;
                p.Group = assigned; opp.Group = PoolNames.Opposite(assigned); m.IsOpenTable = false;
            }

            bool pocketedOwn = p.Group != PlayerGroup.None && pocketedObjects.Any(id => PoolNames.IsBallOfGroup(id, p.Group));
            outcome.ContinueTurn = pocketedOwn;
            outcome.Scored = pocketedOwn;
            if (pocketedOwn) outcome.Message = p.Name + " pockets a " + PoolNames.GroupName(p.Group) + " ball and continues.";
            else if (pocketedObjects.Any(id => id != 8 && p.Group != PlayerGroup.None)) outcome.Message = "Legal shot, but only an opponent's ball dropped. Turn passes to " + opp.Name + ".";
            else outcome.Message = "Legal shot, no ball pocketed. " + opp.Name + " is at the table.";
            m.IsBreak = false;
            FinishTurn(m, shooter, pocketedOwn, outcome);
            return outcome;
        }
    }

    /// <summary>
    /// The nine ball rules class
    /// </summary>
    /// <seealso cref="RulesEngine"/>
    public sealed class NineBallRules : RulesEngine
    {
        /// <summary>
        /// The quick
        /// </summary>
        private readonly bool _quick;
        /// <summary>
        /// Gets the value of the mode
        /// </summary>
        public override RulesMode Mode => _quick ? RulesMode.QuickNine : RulesMode.NineBall;

        /// <summary>
        /// Initializes a new instance of the <see cref="NineBallRules"/> class
        /// </summary>
        /// <param name="quick">The quick</param>
        public NineBallRules(bool quick = false)
        {
            _quick = quick;
            Config = RulesConfig.ForMode(Mode);
        }

        /// <summary>
        /// Gets the legal target ball ids using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ballsOnTable">The balls on table</param>
        /// <returns>The result</returns>
        public override List<int> GetLegalTargetBallIds(MatchState m, ICollection<int> ballsOnTable)
        {
            List<int> result = new List<int>();
            if (ballsOnTable == null) return result;
            int lowest = int.MaxValue;
            foreach (int id in ballsOnTable) if (id >= 1 && id <= 15 && id < lowest) lowest = id;
            if (lowest != int.MaxValue) result.Add(lowest);
            return result;
        }

        /// <summary>
        /// Objectives the text using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ballsOnTable">The balls on table</param>
        /// <returns>The string</returns>
        public override string ObjectiveText(MatchState m, ICollection<int> ballsOnTable)
        {
            List<int> legal = GetLegalTargetBallIds(m, ballsOnTable);
            return legal.Count == 0 ? "No object balls remaining" : "Must hit the lowest ball first: " + legal[0];
        }

        /// <summary>
        /// Prepares the next rack using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="winner">The winner</param>
        /// <param name="outcome">The outcome</param>
        private void PrepareNextRack(MatchState m, int winner, ShotOutcome outcome)
        {
            outcome.RackWon = true; outcome.RackWinnerIndex = winner; outcome.ReRack = true; outcome.ContinueTurn = false;
            outcome.NextPlayerIndex = winner; m.CurrentPlayerIndex = winner;
            m.RackNumber++; m.IsBreak = true; m.IsOpenTable = true; m.IsBallInHand = false; m.IsBallInHand = false;
        }

        /// <summary>
        /// Processes the shot using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ctx">The ctx</param>
        /// <returns>The outcome</returns>
        public override ShotOutcome ProcessShot(MatchState m, ShotContext ctx)
        {
            ShotOutcome outcome = new ShotOutcome();
            int shooter = ctx.ShooterIndex; PlayerState p = m.Players[shooter];
            int otherIdx = OtherPlayer(m, shooter); PlayerState opp = m.Players[otherIdx];
            List<int> pocketedObjects = ctx.PocketedObjectBallIds;
            bool ninePocketed = pocketedObjects.Contains(9);
            int lowest = int.MaxValue;
            foreach (int id in ctx.BallsOnTableAtStart) if (id >= 1 && id <= 15 && id < lowest) lowest = id;
            if (lowest == int.MaxValue) lowest = -1;
            string foul = string.Empty;
            if (ctx.FirstContactBallId < 0) foul = "No ball contacted";
            else if (lowest >= 0 && ctx.FirstContactBallId != lowest) foul = "Must hit the " + lowest + " ball first";
            else if (ctx.CueBallPocketed) foul = "Cue ball pocketed";
            else if (RailFoul(ctx, Config)) foul = "No ball reached a cushion after contact";
            else if (BreakCushionFoul(ctx, Config)) foul = "Break did not drive four balls to cushions";
            bool isFoul = !string.IsNullOrEmpty(foul);

            if (ninePocketed)
            {
                bool legalNine = !isFoul && (!ctx.IsBreak || Config.MagicNineOnBreak);
                if (legalNine)
                {
                    p.RacksWon++; outcome.PointsScored = 1; outcome.Scored = true;
                    if (p.RacksWon >= Math.Max(1, Config.RaceToRacks))
                    {
                        outcome.GameOver = true; outcome.WinnerIndex = shooter; outcome.ContinueTurn = false; outcome.NextPlayerIndex = shooter;
                        outcome.Message = p.Name + " pockets the 9-ball legally and wins the match!";
                        m.GameOver = true; m.WinnerIndex = shooter; m.IsBreak = false; m.LastOutcome = outcome; m.StatusMessage = outcome.Message; m.CurrentPlayerIndex = shooter; m.IsBallInHand = false;
                        return outcome;
                    }
                    outcome.Message = p.Name + " pockets the 9-ball and wins rack " + m.RackNumber + "!";
                    PrepareNextRack(m, shooter, outcome);
                    m.StatusMessage = outcome.Message; m.LastOutcome = outcome;
                    return outcome;
                }
                if (isFoul) outcome.RespotBallIds.Add(9);
                else
                {
                    // 9 on the break with magic-nine disabled is spotted, not a foul.
                    outcome.RespotBallIds.Add(9);
                }
            }

            if (isFoul)
            {
                outcome.Foul = true; outcome.FoulReason = foul; outcome.BallInHand = true; outcome.ContinueTurn = false; p.Fouls++;
                m.IsBreak = false;
                outcome.Message = "Foul: " + foul + ". " + opp.Name + " has ball in hand.";
                FinishTurn(m, shooter, false, outcome);
                return outcome;
            }

            int pocketedNonNine = pocketedObjects.Count(id => id != 9);
            outcome.ContinueTurn = pocketedNonNine > 0;
            outcome.Scored = pocketedNonNine > 0;
            outcome.Message = pocketedNonNine > 0 ? p.Name + " pockets a ball and continues." : "Legal shot. " + opp.Name + " is at the table.";
            m.IsBreak = false;
            FinishTurn(m, shooter, pocketedNonNine > 0, outcome);
            return outcome;
        }
    }

    /// <summary>
    /// The ten ball rules class
    /// </summary>
    /// <seealso cref="RulesEngine"/>
    public sealed class TenBallRules : RulesEngine
    {
        /// <summary>
        /// Gets the value of the mode
        /// </summary>
        public override RulesMode Mode => RulesMode.TenBall;
        /// <summary>
        /// Initializes a new instance of the <see cref="TenBallRules"/> class
        /// </summary>
        public TenBallRules() { Config = RulesConfig.ForMode(Mode); }

        /// <summary>
        /// Gets the legal target ball ids using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ballsOnTable">The balls on table</param>
        /// <returns>The result</returns>
        public override List<int> GetLegalTargetBallIds(MatchState m, ICollection<int> ballsOnTable)
        {
            List<int> result = new List<int>();
            if (ballsOnTable == null) return result;
            int lowest = int.MaxValue;
            foreach (int id in ballsOnTable) if (id >= 1 && id <= 10 && id < lowest) lowest = id;
            if (lowest != int.MaxValue) result.Add(lowest);
            return result;
        }

        /// <summary>
        /// Objectives the text using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ballsOnTable">The balls on table</param>
        /// <returns>The string</returns>
        public override string ObjectiveText(MatchState m, ICollection<int> ballsOnTable)
        {
            List<int> legal = GetLegalTargetBallIds(m, ballsOnTable);
            string call = Config.CallShot ? " - call ball and pocket" : string.Empty;
            return legal.Count == 0 ? "No object balls remaining" : "Lowest ball first: " + legal[0] + call;
        }

        /// <summary>
        /// Processes the shot using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ctx">The ctx</param>
        /// <returns>The outcome</returns>
        public override ShotOutcome ProcessShot(MatchState m, ShotContext ctx)
        {
            ShotOutcome outcome = new ShotOutcome();
            int shooter = ctx.ShooterIndex; PlayerState p = m.Players[shooter];
            int otherIdx = OtherPlayer(m, shooter); PlayerState opp = m.Players[otherIdx];
            List<int> pocketedObjects = ctx.PocketedObjectBallIds;
            int lowest = int.MaxValue;
            foreach (int id in ctx.BallsOnTableAtStart) if (id >= 1 && id <= 10 && id < lowest) lowest = id;
            if (lowest == int.MaxValue) lowest = -1;
            bool called = Config.CallShot && !ctx.IsBreak;
            string foul = string.Empty;
            if (ctx.FirstContactBallId < 0) foul = "No ball contacted";
            else if (lowest >= 0 && ctx.FirstContactBallId != lowest) foul = "Must hit the " + lowest + " ball first";
            else if (ctx.CueBallPocketed) foul = "Cue ball pocketed";
            else if (RailFoul(ctx, Config)) foul = "No ball reached a cushion after contact";
            else if (BreakCushionFoul(ctx, Config)) foul = "Break did not drive four balls to cushions";
            else if (called && (ctx.CalledBallId <= 0 || ctx.CalledPocketIndex < 0)) foul = "No ball and pocket called";
            bool isFoul = !string.IsNullOrEmpty(foul);

            bool tenPocketed = pocketedObjects.Contains(10);
            bool tenWon = false;
            if (!called)
            {
                if (tenPocketed)
                {
                    bool legalTen = !isFoul && (!ctx.IsBreak || Config.MagicNineOnBreak);
                    if (legalTen) tenWon = true;
                    else if (isFoul) outcome.RespotBallIds.Add(10);
                    else outcome.RespotBallIds.Add(10);
                }
                if (tenWon)
                {
                    p.RacksWon++; outcome.PointsScored = 1; outcome.Scored = true;
                    if (p.RacksWon >= Math.Max(1, Config.RaceToRacks))
                    {
                        outcome.GameOver = true; outcome.WinnerIndex = shooter; outcome.ContinueTurn = false; outcome.NextPlayerIndex = shooter;
                        outcome.Message = p.Name + " pockets the 10-ball legally and wins the match!";
                        m.GameOver = true; m.WinnerIndex = shooter; m.IsBreak = false; m.LastOutcome = outcome; m.StatusMessage = outcome.Message; m.CurrentPlayerIndex = shooter; m.IsBallInHand = false;
                        return outcome;
                    }
                    outcome.RackWon = true; outcome.RackWinnerIndex = shooter; outcome.ReRack = true; outcome.NextPlayerIndex = shooter; m.CurrentPlayerIndex = shooter;
                    m.RackNumber++; m.IsBreak = true; m.IsOpenTable = true; m.IsBallInHand = false;
                    outcome.Message = p.Name + " wins rack " + (m.RackNumber - 1) + " with the 10-ball!";
                    m.StatusMessage = outcome.Message; m.LastOutcome = outcome;
                    return outcome;
                }
                if (isFoul)
                {
                    outcome.Foul = true; outcome.FoulReason = foul; outcome.BallInHand = true; outcome.ContinueTurn = false; p.Fouls++;
                    m.IsBreak = false; outcome.Message = "Foul: " + foul + ". " + opp.Name + " has ball in hand.";
                    FinishTurn(m, shooter, false, outcome); return outcome;
                }
                int pocketedNonTen = pocketedObjects.Count(id => id != 10);
                outcome.ContinueTurn = pocketedNonTen > 0; outcome.Scored = pocketedNonTen > 0;
                outcome.Message = pocketedNonTen > 0 ? p.Name + " pockets a ball and continues." : "Legal shot. " + opp.Name + " is at the table.";
                m.IsBreak = false;
                FinishTurn(m, shooter, pocketedNonTen > 0, outcome);
                return outcome;
            }

            // Called-shot 10-ball.
            PocketedInfo calledInfo = ctx.PocketedInfos.FirstOrDefault(i => i.BallId == ctx.CalledBallId);
            bool calledLegallyPocketed = !isFoul && calledInfo != null && calledInfo.PocketIndex == ctx.CalledPocketIndex;
            bool tenCalledLegally = calledLegallyPocketed && ctx.CalledBallId == 10;
            if (tenCalledLegally)
            {
                p.RacksWon++; outcome.PointsScored = 1; outcome.Scored = true;
                if (p.RacksWon >= Math.Max(1, Config.RaceToRacks))
                {
                    outcome.GameOver = true; outcome.WinnerIndex = shooter; outcome.ContinueTurn = false; outcome.NextPlayerIndex = shooter;
                    outcome.Message = p.Name + " pockets the called 10-ball and wins the match!";
                    m.GameOver = true; m.WinnerIndex = shooter; m.IsBreak = false; m.LastOutcome = outcome; m.StatusMessage = outcome.Message; m.CurrentPlayerIndex = shooter; m.IsBallInHand = false;
                    return outcome;
                }
                outcome.RackWon = true; outcome.RackWinnerIndex = shooter; outcome.ReRack = true; outcome.NextPlayerIndex = shooter; m.CurrentPlayerIndex = shooter;
                m.RackNumber++; m.IsBreak = true; m.OpenTableReset();
                outcome.Message = p.Name + " wins rack " + (m.RackNumber - 1) + " with the called 10-ball!";
                m.StatusMessage = outcome.Message; m.LastOutcome = outcome;
                return outcome;
            }
            if (isFoul)
            {
                outcome.Foul = true; outcome.FoulReason = foul; outcome.BallInHand = true; outcome.ContinueTurn = false; p.Fouls++;
                foreach (int id in pocketedObjects) if (!outcome.RespotBallIds.Contains(id)) outcome.RespotBallIds.Add(id);
                m.IsBreak = false; outcome.Message = "Foul: " + foul + ". " + opp.Name + " has ball in hand.";
                FinishTurn(m, shooter, false, outcome); return outcome;
            }
            // Spot every pocketed ball that was not legally called in its called pocket.
            foreach (int id in pocketedObjects)
            {
                if (calledLegallyPocketed && id == ctx.CalledBallId) continue;
                if (!outcome.RespotBallIds.Contains(id)) outcome.RespotBallIds.Add(id);
            }
            outcome.ContinueTurn = calledLegallyPocketed;
            outcome.Scored = calledLegallyPocketed;
            p.BallsPocketed += calledLegallyPocketed ? 1 : 0;
            outcome.Message = calledLegallyPocketed ? p.Name + " pockets the called " + ctx.CalledBallId + " in pocket " + (ctx.CalledPocketIndex + 1) + " and continues." :
                (calledInfo != null && calledInfo.PocketIndex != ctx.CalledPocketIndex ? "Called ball dropped in the wrong pocket - re-spotted. Turn passes." : "Called shot not pocketed. Turn passes to " + opp.Name + ".");
            m.IsBreak = false;
            FinishTurn(m, shooter, calledLegallyPocketed, outcome);
            return outcome;
        }
    }

    /// <summary>
    /// The straight pool rules class
    /// </summary>
    /// <seealso cref="RulesEngine"/>
    public sealed class StraightPoolRules : RulesEngine
    {
        /// <summary>
        /// Gets the value of the mode
        /// </summary>
        public override RulesMode Mode => RulesMode.StraightPool;
        /// <summary>
        /// Initializes a new instance of the <see cref="StraightPoolRules"/> class
        /// </summary>
        public StraightPoolRules() { Config = RulesConfig.ForMode(Mode); }

        /// <summary>
        /// Objectives the text using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ballsOnTable">The balls on table</param>
        /// <returns>The string</returns>
        public override string ObjectiveText(MatchState m, ICollection<int> ballsOnTable)
        {
            PlayerState p = m.CurrentPlayer;
            return "Any object ball is legal - target " + Config.StraightPoolTarget + " points (score " + (p != null ? p.Score : 0) + ")";
        }

        /// <summary>
        /// Processes the shot using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ctx">The ctx</param>
        /// <returns>The outcome</returns>
        public override ShotOutcome ProcessShot(MatchState m, ShotContext ctx)
        {
            ShotOutcome outcome = new ShotOutcome();
            int shooter = ctx.ShooterIndex; PlayerState p = m.Players[shooter];
            int otherIdx = OtherPlayer(m, shooter); PlayerState opp = m.Players[otherIdx];
            List<int> pocketedObjects = ctx.PocketedObjectBallIds;
            string foul = string.Empty;
            if (ctx.FirstContactBallId < 0) foul = "No ball contacted";
            else if (ctx.CueBallPocketed) foul = "Cue ball pocketed";
            else if (RailFoul(ctx, Config)) foul = "No ball reached a cushion after contact";
            else if (BreakCushionFoul(ctx, Config)) foul = "Break did not drive four balls to cushions";
            if (!string.IsNullOrEmpty(foul))
            {
                outcome.Foul = true; outcome.FoulReason = foul; outcome.BallInHand = true; outcome.ContinueTurn = false; p.Fouls++;
                outcome.PointsScored = -1;
                if (p.Score > 0) p.Score--;
                // Balls pocketed on a foul are spotted in straight pool.
                foreach (int id in pocketedObjects) if (!outcome.RespotBallIds.Contains(id)) outcome.RespotBallIds.Add(id);
                m.IsBreak = false;
                outcome.Message = "Foul: " + foul + " (-1 point). " + opp.Name + " has ball in hand.";
                FinishTurn(m, shooter, false, outcome);
                return outcome;
            }
            int scored = pocketedObjects.Count;
            p.Score += scored; outcome.PointsScored = scored; outcome.Scored = scored > 0;
            if (p.Score >= Config.StraightPoolTarget)
            {
                outcome.GameOver = true; outcome.WinnerIndex = shooter; outcome.ContinueTurn = false; outcome.NextPlayerIndex = shooter;
                outcome.Message = p.Name + " reaches " + p.Score + " points and wins Straight Pool!";
                m.GameOver = true; m.WinnerIndex = shooter; m.IsBreak = false; m.LastOutcome = outcome; m.StatusMessage = outcome.Message; m.CurrentPlayerIndex = shooter; m.IsBallInHand = false;
                return outcome;
            }
            int remaining = ctx.BallsOnTableAtStart.Count - scored;
            if (remaining <= 0) { outcome.ReRackFull = true; outcome.Message = p.Name + " scores " + scored + " and clears the table - full re-rack!"; }
            else if (remaining == 1) { outcome.ReRack14 = true; outcome.Message = p.Name + " scores " + scored + " and re-racks 14 balls."; }
            else outcome.Message = scored > 0 ? p.Name + " scores " + scored + " point" + (scored == 1 ? string.Empty : "s") + " and continues." : "Legal shot, no score. " + opp.Name + " is at the table.";
            m.IsBreak = false;
            FinishTurn(m, shooter, scored > 0, outcome);
            return outcome;
        }
    }

    /// <summary>
    /// The one pocket rules class
    /// </summary>
    /// <seealso cref="RulesEngine"/>
    public sealed class OnePocketRules : RulesEngine
    {
        /// <summary>
        /// Gets the value of the mode
        /// </summary>
        public override RulesMode Mode => RulesMode.OnePocket;
        /// <summary>
        /// Initializes a new instance of the <see cref="OnePocketRules"/> class
        /// </summary>
        public OnePocketRules() { Config = RulesConfig.ForMode(Mode); }

        /// <summary>
        /// Targets the pocket for player using the specified player index
        /// </summary>
        /// <param name="playerIndex">The player index</param>
        /// <returns>The int</returns>
        public static int TargetPocketForPlayer(int playerIndex) => playerIndex == 0 ? 2 : 5;

        /// <summary>
        /// Objectives the text using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ballsOnTable">The balls on table</param>
        /// <returns>The string</returns>
        public override string ObjectiveText(MatchState m, ICollection<int> ballsOnTable)
        {
            PlayerState p = m.CurrentPlayer;
            int pocket = TargetPocketForPlayer(m.CurrentPlayerIndex);
            string pname = pocket == 2 ? "top-right" : pocket == 5 ? "bottom-right" : "corner";
            return "Any ball legal - only balls in your " + pname + " pocket score (target " + Config.OnePocketTarget + "). Score " + (p != null ? p.Score : 0);
        }

        /// <summary>
        /// Processes the shot using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ctx">The ctx</param>
        /// <returns>The outcome</returns>
        public override ShotOutcome ProcessShot(MatchState m, ShotContext ctx)
        {
            ShotOutcome outcome = new ShotOutcome();
            int shooter = ctx.ShooterIndex; PlayerState p = m.Players[shooter];
            int otherIdx = OtherPlayer(m, shooter); PlayerState opp = m.Players[otherIdx];
            List<PocketedInfo> objectInfos = ctx.PocketedInfos.Where(i => i.BallId != 0).ToList();
            List<int> pocketedObjects = objectInfos.Select(i => i.BallId).ToList();
            string foul = string.Empty;
            if (ctx.FirstContactBallId < 0) foul = "No ball contacted";
            else if (ctx.CueBallPocketed) foul = "Cue ball pocketed";
            else if (RailFoul(ctx, Config)) foul = "No ball reached a cushion after contact";
            else if (BreakCushionFoul(ctx, Config)) foul = "Break did not drive four balls to cushions";
            if (!string.IsNullOrEmpty(foul))
            {
                outcome.Foul = true; outcome.FoulReason = foul; outcome.BallInHand = true; outcome.ContinueTurn = false; p.Fouls++;
                outcome.PointsScored = -1; if (p.Score > 0) p.Score--;
                foreach (int id in pocketedObjects) if (!outcome.RespotBallIds.Contains(id)) outcome.RespotBallIds.Add(id);
                m.IsBreak = false;
                outcome.Message = "Foul: " + foul + " (-1 point). " + opp.Name + " has ball in hand.";
                FinishTurn(m, shooter, false, outcome);
                return outcome;
            }
            int target = TargetPocketForPlayer(shooter);
            int scored = 0;
            foreach (PocketedInfo info in objectInfos)
            {
                if (info.PocketIndex == target) scored++;
                else if (!outcome.RespotBallIds.Contains(info.BallId)) outcome.RespotBallIds.Add(info.BallId);
            }
            p.Score += scored; outcome.PointsScored = scored; outcome.Scored = scored > 0;
            if (p.Score >= Config.OnePocketTarget)
            {
                outcome.GameOver = true; outcome.WinnerIndex = shooter; outcome.ContinueTurn = false; outcome.NextPlayerIndex = shooter;
                outcome.Message = p.Name + " reaches " + p.Score + " points in One Pocket and wins!";
                m.GameOver = true; m.WinnerIndex = shooter; m.IsBreak = false; m.LastOutcome = outcome; m.StatusMessage = outcome.Message; m.CurrentPlayerIndex = shooter; m.IsBallInHand = false;
                return outcome;
            }
            if (scored > 0) outcome.Message = p.Name + " scores " + scored + " in the " + (target == 2 ? "top-right" : "bottom-right") + " pocket and continues.";
            else if (pocketedObjects.Count > 0) outcome.Message = "Ball pocketed in the wrong pocket - re-spotted. " + opp.Name + " is at the table.";
            else outcome.Message = "Legal shot, no score. " + opp.Name + " is at the table.";
            m.IsBreak = false;
            FinishTurn(m, shooter, scored > 0, outcome);
            return outcome;
        }
    }

    /// <summary>
    /// The cutthroat rules class
    /// </summary>
    /// <seealso cref="RulesEngine"/>
    public sealed class CutthroatRules : RulesEngine
    {
        /// <summary>
        /// Gets the value of the mode
        /// </summary>
        public override RulesMode Mode => RulesMode.Cutthroat;
        /// <summary>
        /// Initializes a new instance of the <see cref="CutthroatRules"/> class
        /// </summary>
        public CutthroatRules() { Config = RulesConfig.ForMode(Mode); }

        /// <summary>
        /// Owners the of ball using the specified ball id
        /// </summary>
        /// <param name="ballId">The ball id</param>
        /// <returns>The int</returns>
        public static int OwnerOfBall(int ballId)
        {
            if (ballId >= 1 && ballId <= 5) return 0;
            if (ballId >= 6 && ballId <= 10) return 1;
            if (ballId >= 11 && ballId <= 15) return 2;
            return -1;
        }

        /// <summary>
        /// Objectives the text using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ballsOnTable">The balls on table</param>
        /// <returns>The string</returns>
        public override string ObjectiveText(MatchState m, ICollection<int> ballsOnTable)
        {
            PlayerState p = m.CurrentPlayer;
            if (ballsOnTable == null) return "Any ball legal - be the last player with balls on the table";
            int own = ballsOnTable.Count(id => OwnerOfBall(id) == m.CurrentPlayerIndex);
            return "Any ball legal - protect your group (" + own + " left) and eliminate rivals";
        }

        /// <summary>
        /// Processes the shot using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ctx">The ctx</param>
        /// <returns>The outcome</returns>
        public override ShotOutcome ProcessShot(MatchState m, ShotContext ctx)
        {
            ShotOutcome outcome = new ShotOutcome();
            int shooter = ctx.ShooterIndex; PlayerState p = m.Players[shooter];
            List<int> pocketedObjects = ctx.PocketedObjectBallIds;
            string foul = string.Empty;
            if (ctx.FirstContactBallId < 0) foul = "No ball contacted";
            else if (ctx.CueBallPocketed) foul = "Cue ball pocketed";
            else if (RailFoul(ctx, Config)) foul = "No ball reached a cushion after contact";
            else if (BreakCushionFoul(ctx, Config)) foul = "Break did not drive four balls to cushions";

            // Eliminations are evaluated from balls remaining after this shot.
            int[] before = new int[m.Players.Count];
            int[] after = new int[m.Players.Count];
            foreach (int id in ctx.BallsOnTableAtStart) { int o = OwnerOfBall(id); if (o >= 0 && o < m.Players.Count) before[o]++; }
            for (int i = 0; i < m.Players.Count; i++) after[i] = before[i];
            foreach (int id in pocketedObjects) { int o = OwnerOfBall(id); if (o >= 0 && o < m.Players.Count) after[o] = Math.Max(0, after[o] - 1); }
            for (int i = 0; i < m.Players.Count; i++)
                if (!m.Players[i].Eliminated && before[i] > 0 && after[i] == 0)
                {
                    m.Players[i].Eliminated = true;
                    outcome.Message += m.Players[i].Name + " is eliminated! ";
                }

            if (!string.IsNullOrEmpty(foul))
            {
                outcome.Foul = true; outcome.FoulReason = foul; outcome.BallInHand = true; outcome.ContinueTurn = false; p.Fouls++;
                outcome.PointsScored = 0;
                m.IsBreak = false;
                outcome.Message = "Foul: " + foul + ". " + outcome.Message;
            }
            else
            {
                int opponentBalls = pocketedObjects.Count(id => { int o = OwnerOfBall(id); return o >= 0 && o < m.Players.Count && o != shooter; });
                p.Score += opponentBalls;
                outcome.PointsScored = opponentBalls; outcome.Scored = opponentBalls > 0;
                outcome.ContinueTurn = opponentBalls > 0 && !p.Eliminated;
                outcome.Message = (pocketedObjects.Count > 0 ? p.Name + " pockets " + string.Join(", ", pocketedObjects) + ". " : "Legal shot. ") + outcome.Message;
                m.IsBreak = false;
            }

            // Determine whether only one player remains.
            List<PlayerState> alive = m.Players.Where(x => !x.Eliminated).ToList();
            if (alive.Count <= 1 && m.Players.Count >= 2)
            {
                int winner = alive.Count == 1 ? alive[0].Index : shooter;
                outcome.GameOver = true; outcome.WinnerIndex = winner; outcome.ContinueTurn = false; outcome.NextPlayerIndex = winner;
                outcome.Message += (winner == shooter ? p.Name : m.Players[winner].Name) + " wins Cutthroat!";
                m.GameOver = true; m.WinnerIndex = winner; m.IsBreak = false; m.LastOutcome = outcome; m.StatusMessage = outcome.Message; m.CurrentPlayerIndex = winner; m.IsBallInHand = false;
                return outcome;
            }

            if (outcome.Foul)
            {
                int next = NextActivePlayer(m, shooter);
                outcome.NextPlayerIndex = next; m.CurrentPlayerIndex = next; m.IsBallInHand = true;
                outcome.ContinueTurn = false;
            }
            else
            {
                int next = outcome.ContinueTurn ? shooter : NextActivePlayer(m, shooter);
                outcome.NextPlayerIndex = next; m.CurrentPlayerIndex = next; m.IsBallInHand = false;
            }
            m.StatusMessage = outcome.Message; m.LastOutcome = outcome;
            return outcome;
        }
    }

    /// <summary>
    /// The free practice rules class
    /// </summary>
    /// <seealso cref="RulesEngine"/>
    public sealed class FreePracticeRules : RulesEngine
    {
        /// <summary>
        /// Gets the value of the mode
        /// </summary>
        public override RulesMode Mode => RulesMode.FreePractice;
        /// <summary>
        /// Initializes a new instance of the <see cref="FreePracticeRules"/> class
        /// </summary>
        public FreePracticeRules() { Config = RulesConfig.ForMode(Mode); }

        /// <summary>
        /// Objectives the text using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ballsOnTable">The balls on table</param>
        /// <returns>The string</returns>
        public override string ObjectiveText(MatchState m, ICollection<int> ballsOnTable)
        {
            return "Free practice - place balls, try shots and use trajectory prediction";
        }

        /// <summary>
        /// Processes the shot using the specified m
        /// </summary>
        /// <param name="m">The </param>
        /// <param name="ctx">The ctx</param>
        /// <returns>The outcome</returns>
        public override ShotOutcome ProcessShot(MatchState m, ShotContext ctx)
        {
            ShotOutcome outcome = new ShotOutcome();
            int pocketed = ctx.PocketedObjectBallIds.Count;
            PlayerState p = m.Players.Count > 0 ? m.Players[ctx.ShooterIndex % m.Players.Count] : null;
            if (p != null) { p.Score += pocketed; }
            outcome.PointsScored = pocketed; outcome.Scored = pocketed > 0; outcome.ContinueTurn = true; outcome.NextPlayerIndex = ctx.ShooterIndex;
            outcome.Message = pocketed > 0 ? "Practice: " + pocketed + " ball" + (pocketed == 1 ? string.Empty : "s") + " pocketed." : "Practice shot.";
            if (ctx.CueBallPocketed) { outcome.BallInHand = true; outcome.Message += " Cue ball pocketed - replace it anywhere."; }
            m.IsBallInHand = outcome.BallInHand; m.IsBreak = false; m.CurrentPlayerIndex = ctx.ShooterIndex; m.StatusMessage = outcome.Message; m.LastOutcome = outcome;
            return outcome;
        }
    }

    /// <summary>
    /// The rules factory class
    /// </summary>
    public static class RulesFactory
    {
        /// <summary>
        /// Creates the mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The rules engine</returns>
        public static RulesEngine Create(RulesMode mode)
        {
            switch (mode)
            {
                case RulesMode.EightBall: return new EightBallRules(false);
                case RulesMode.SimplifiedEightBall: return new EightBallRules(true);
                case RulesMode.NineBall: return new NineBallRules(false);
                case RulesMode.QuickNine: return new NineBallRules(true);
                case RulesMode.TenBall: return new TenBallRules();
                case RulesMode.StraightPool: return new StraightPoolRules();
                case RulesMode.OnePocket: return new OnePocketRules();
                case RulesMode.Cutthroat: return new CutthroatRules();
                default: return new FreePracticeRules();
            }
        }

        /// <summary>
        /// Ruleses the summary using the specified mode
        /// </summary>
        /// <param name="mode">The mode</param>
        /// <returns>The string</returns>
        public static string RulesSummary(RulesMode mode)
        {
            switch (mode)
            {
                case RulesMode.EightBall: return "15 balls, groups assigned on the first legal pocket, 8-ball last. Fouls give ball in hand.";
                case RulesMode.SimplifiedEightBall: return "Arcade 8-ball: open table, no rail requirement, pocketing an opponent ball is a foul.";
                case RulesMode.NineBall: return "Balls 1-9 in order: always hit the lowest ball first. Legal 9-ball wins the rack; race to 2 racks.";
                case RulesMode.QuickNine: return "Fast single-rack 9-ball, lowest ball first, no rail-after-contact requirement. Pocket the 9 to win.";
                case RulesMode.TenBall: return "Balls 1-10, lowest ball first, optional called ball and pocket. Legal 10-ball wins.";
                case RulesMode.StraightPool: return "Any ball is legal, each ball scores 1 point, fouls cost 1 point. First to the target score wins; re-rack 14 when one remains.";
                case RulesMode.OnePocket: return "Any ball legal, but only balls in your assigned foot corner pocket score. Wrong-pocket balls are spotted.";
                case RulesMode.Cutthroat: return "Three players own five balls each. Pocket rivals' balls, protect yours; last player with balls wins.";
                default: return "No fouls, no turn pressure; ideal for training and scenario practice.";
            }
        }
    }

    /// <summary>
    /// The match state extensions class
    /// </summary>
    internal static class MatchStateExtensions
    {
        /// <summary>
        /// Opens the table reset using the specified m
        /// </summary>
        /// <param name="m">The </param>
        public static void OpenTableReset(this MatchState m)
        {
            m.IsOpenTable = true; m.IsBreak = true; m.IsBallInHand = false;
        }
    }
}
