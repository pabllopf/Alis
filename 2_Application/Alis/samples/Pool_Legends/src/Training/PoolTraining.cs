// --------------------------------------------------------------------------
//  File:PoolTraining.cs
//  Alis: POOL LEGENDS - fourteen guided exercises, challenge scenarios, shot evaluator and progress tracking
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.PoolLegends
{
    /// <summary>
    /// The exercise def class
    /// </summary>
    public sealed class ExerciseDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The category
        /// </summary>
        public string Category = "Fundamentals";
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Instructions = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Tip = string.Empty;
        /// <summary>
        /// The straight pocket
        /// </summary>
        public ExerciseObjective Objective = ExerciseObjective.StraightPocket;
        /// <summary>
        /// The max attempts
        /// </summary>
        public int MaxAttempts = 5;
        /// <summary>
        /// The max shots
        /// </summary>
        public int MaxShots = 1;
        /// <summary>
        /// The ideal shots
        /// </summary>
        public int IdealShots = 1;
        /// <summary>
        /// The target ball id
        /// </summary>
        public int TargetBallId = 1;
        /// <summary>
        /// The target ball id
        /// </summary>
        public int TargetBallId2 = -1;
        /// <summary>
        /// The target pocket index
        /// </summary>
        public int TargetPocketIndex = -1;
        /// <summary>
        /// The required cushions
        /// </summary>
        public int RequiredCushions;
        /// <summary>
        /// The param
        /// </summary>
        public float ParamA;
        /// <summary>
        /// The zone radius
        /// </summary>
        public float ZoneX, ZoneY, ZoneRadius;
        /// <summary>
        /// The points base
        /// </summary>
        public int PointsBase = 100;
        /// <summary>
        /// The reward coins
        /// </summary>
        public int RewardCoins;
        /// <summary>
        /// The scenario ball def
        /// </summary>
        public List<ScenarioBallDef> Balls = new List<ScenarioBallDef>();
    }

    /// <summary>
    /// The challenge def class
    /// </summary>
    public sealed class ChallengeDef
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Name = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Description = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Instructions = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Tip = string.Empty;
        /// <summary>
        /// The straight pocket
        /// </summary>
        public ExerciseObjective Objective = ExerciseObjective.StraightPocket;
        /// <summary>
        /// The max attempts
        /// </summary>
        public int MaxAttempts = 3;
        /// <summary>
        /// The max shots
        /// </summary>
        public int MaxShots = 1;
        /// <summary>
        /// The ideal shots
        /// </summary>
        public int IdealShots = 1;
        /// <summary>
        /// The target ball id
        /// </summary>
        public int TargetBallId = 1;
        /// <summary>
        /// The target ball id
        /// </summary>
        public int TargetBallId2 = -1;
        /// <summary>
        /// The target pocket index
        /// </summary>
        public int TargetPocketIndex = -1;
        /// <summary>
        /// The required cushions
        /// </summary>
        public int RequiredCushions;
        /// <summary>
        /// The param
        /// </summary>
        public float ParamA;
        /// <summary>
        /// The zone radius
        /// </summary>
        public float ZoneX, ZoneY, ZoneRadius;
        /// <summary>
        /// The reward coins
        /// </summary>
        public int RewardCoins = 250;
        /// <summary>
        /// The reward rating
        /// </summary>
        public int RewardRating = 35;
        /// <summary>
        /// The scenario ball def
        /// </summary>
        public List<ScenarioBallDef> Balls = new List<ScenarioBallDef>();

        /// <summary>
        /// Returns the exercise
        /// </summary>
        /// <returns>The exercise def</returns>
        public ExerciseDef ToExercise()
        {
            return new ExerciseDef
            {
                Id = Id, Name = Name, Category = "Challenge", Description = Description, Instructions = Instructions, Tip = Tip, Objective = Objective,
                MaxAttempts = MaxAttempts, MaxShots = MaxShots, IdealShots = IdealShots, TargetBallId = TargetBallId, TargetBallId2 = TargetBallId2,
                TargetPocketIndex = TargetPocketIndex, RequiredCushions = RequiredCushions, ParamA = ParamA, ZoneX = ZoneX, ZoneY = ZoneY, ZoneRadius = ZoneRadius,
                PointsBase = 200, RewardCoins = RewardCoins, Balls = Balls.Select(b => new ScenarioBallDef { BallId = b.BallId, X = b.X, Y = b.Y, Kind = b.Kind }).ToList()
            };
        }
    }

    /// <summary>
    /// The training catalog class
    /// </summary>
    public static class TrainingCatalog
    {
        /// <summary>
        /// The table width
        /// </summary>
        private const float W = PoolConstants.TableWidth;
        /// <summary>
        /// The table height
        /// </summary>
        private const float H = PoolConstants.TableHeight;
        /// <summary>
        /// The pool table
        /// </summary>
        private static readonly PoolTable Table = new PoolTable();

        /// <summary>
        /// Bs the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The scenario ball def</returns>
        private static ScenarioBallDef B(int id, float x, float y) => new ScenarioBallDef { BallId = id, X = x, Y = y, Kind = PoolPhysics.KindForId(id) };

        /// <summary>
        /// Ons the line to pocket using the specified pocket index
        /// </summary>
        /// <param name="pocketIndex">The pocket index</param>
        /// <param name="distanceFromPocket">The distance from pocket</param>
        /// <param name="lateral">The lateral</param>
        /// <returns>The float float</returns>
        private static (float x, float y) OnLineToPocket(int pocketIndex, float distanceFromPocket, float lateral = 0f)
        {
            PocketDef p = Table.Pockets[pocketIndex];
            float dx = Table.Width * 0.5f - p.X, dy = Table.Height * 0.5f - p.Y;
            PoolMath.Normalize(ref dx, ref dy);
            float px = -dy, py = dx;
            float x = p.X + dx * distanceFromPocket + px * lateral;
            float y = p.Y + dy * distanceFromPocket + py * lateral;
            return (PoolMath.Clamp(x, Table.BallRadius + 0.005f, W - Table.BallRadius - 0.005f), PoolMath.Clamp(y, Table.BallRadius + 0.005f, H - Table.BallRadius - 0.005f));
        }

        /// <summary>
        /// The build exercises
        /// </summary>
        public static readonly ExerciseDef[] Exercises = BuildExercises();
        /// <summary>
        /// The build challenges
        /// </summary>
        public static readonly ChallengeDef[] Challenges = BuildChallenges();

        /// <summary>
        /// Builds the exercises
        /// </summary>
        /// <returns>The exercise def array</returns>
        private static ExerciseDef[] BuildExercises()
        {
            List<ExerciseDef> list = new List<ExerciseDef>();
            // 1. Straight shot
            (float sx, float sy) = OnLineToPocket(2, 1.02f); (float tx, float ty) = OnLineToPocket(2, 0.36f);
            list.Add(Ex("straight", "Straight Shot", "Fundamentals", "Golpe recto: pocket the 1-ball with a straight cue stroke into the top-right corner.",
                "Aim the cue ball directly at the ghost-ball point behind the 1-ball. Keep the stroke smooth and hit the centre of the cue ball.", "Look at the line from the pocket through the object ball to find the contact point.",
                ExerciseObjective.StraightPocket, B(0, sx, sy), B(1, tx, ty), 1, 2, 1, 5, 100));
            // 2. Cut shot
            list.Add(Ex("cut", "Cut Shot", "Fundamentals", "Golpe angular: cut the 1-ball into the top-right corner from an angle.",
                "Send the cue ball to the right side of the 1-ball ghost position. The cue ball deflects left while the 1-ball travels to the corner.", "A thinner cut needs a firmer stroke to transfer enough speed to the object ball.",
                ExerciseObjective.CutPocket, B(0, 0.74f, 0.74f), B(1, 1.72f, 0.42f), B(2, 1.24f, 0.30f), 1, 2, 1, 5, 120));
            // 3. Power control
            list.Add(Ex("power", "Power Control", "Control", "Control de potencia: pocket speed and stop the cue ball inside the target circle.",
                "Hit the 1-ball softly enough that the cue ball settles inside the glowing target zone near the object ball.", "Try 35-55% power. A soft, accelerating stroke is easier to repeat than a jab.",
                ExerciseObjective.PowerZone, B(0, 0.50f, 0.56f), B(1, 1.36f, 0.56f), 1, -1, 1, 5, 120, "zoneX", 1.14f, "zoneY", 0.56f, "zoneRadius", 0.13f));
            // 4. Backspin
            list.Add(Ex("backspin", "Backspin Draw", "Spin", "Efecto de retroceso: hit low on the cue ball and pull it back after contact.",
                "Set the tip contact point low (backspin), hit the 1-ball and make the cue ball return behind its starting line.", "Commit to the stroke: decelerating on a draw shot reduces spin transfer.",
                ExerciseObjective.Backspin, B(0, 0.62f, 0.56f), B(1, 1.28f, 0.56f), 1, -1, 1, 5, 140, "paramA", 0.04f));
            // 5. Topspin
            list.Add(Ex("topspin", "Topspin Follow", "Spin", "Efecto de avance: strike above centre and follow through after contact.",
                "Use topspin and make the cue ball continue forward past the 1-ball's starting position.", "Raise the tip contact point slightly above centre and accelerate through the cue ball.",
                ExerciseObjective.Topspin, B(0, 0.62f, 0.56f), B(1, 1.20f, 0.56f), 1, -1, 1, 5, 140, "paramA", 0.025f));
            // 6. Side spin
            list.Add(Ex("sidespin", "Side Spin", "Spin", "Efecto lateral: apply left or right english and drive the cue ball to a cushion.",
                "Choose left or right side spin, contact the 1-ball and make the cue ball rebound off at least one cushion without scratching.", "Side spin changes the cushion rebound angle; adjust your aim slightly to compensate.",
                ExerciseObjective.SideSpin, B(0, 0.62f, 0.42f), B(1, 1.20f, 0.42f), 1, -1, 1, 5, 140, "requiredCushions", 1));
            // 7. One-cushion bank
            list.Add(Ex("bank1", "One-Cushion Bank", "Banks", "Rebote en una banda: bank the 1-ball off one cushion and into a pocket.",
                "Use the bank aim helper or aim at the mirrored pocket line so the 1-ball rebounds off a rail and drops.", "The cushion absorbs energy: use 60-80% power for a single rail bank.",
                ExerciseObjective.BankOneCushion, B(0, 0.56f, 0.62f), B(1, 1.34f, 0.58f), 1, -1, 2, 5, 160, "requiredCushions", 1, "ideal", 1));
            // 8. Two-cushion bank
            list.Add(Ex("bank2", "Two-Cushion Bank", "Banks", "Rebote en dos bandas: bank the 1-ball through two cushions into a pocket.",
                "Find a two-rail path with the trajectory preview and send the 1-ball around two cushions into a pocket.", "Start with the full trajectory preview enabled to understand the rail angles.",
                ExerciseObjective.BankTwoCushions, B(0, 0.50f, 0.58f), B(1, 1.16f, 0.52f), 1, -1, 3, 5, 200, "requiredCushions", 2, "ideal", 1));
            // 9. Side pocket
            list.Add(Ex("sidepocket", "Side Pocket Cut", "Pocketing", "Introducción en tronera lateral: cut the 1-ball into the top side pocket.",
                "Aim at the ghost ball on the top side pocket line. The side pocket has a wider entrance but a smaller margin for error.", "Keep the cue ball low and aim for the centre of the side pocket opening.",
                ExerciseObjective.SidePocket, B(0, 0.60f, 0.82f), B(1, 1.16f, 0.43f), 1, 1, 1, 5, 130));
            // 10. Corner pocket
            (float ccx, float ccy) = OnLineToPocket(5, 0.98f); (float ctx, float cty) = OnLineToPocket(5, 0.36f);
            list.Add(Ex("corner", "Corner Pocket", "Pocketing", "Introducción en tronera de esquina: pocket the 1-ball in the bottom-right corner.",
                "Line up the cue ball, 1-ball and bottom-right corner pocket and stroke straight through the cue ball.", "Corner pockets reward precision: focus on the ghost-ball contact point.",
                ExerciseObjective.CornerPocket, B(0, ccx, ccy), B(1, ctx, cty), 1, 5, 1, 5, 130));
            // 11. Position control
            (float pcx, float pcy) = OnLineToPocket(2, 0.98f); (float ptx, float pty) = OnLineToPocket(2, 0.36f);
            list.Add(Ex("position", "Position Control", "Position", "Control de posición: pocket the 1-ball and finish with the cue ball in the centre zone.",
                "Pocket the 1-ball in the top-right corner and use speed and follow/draw so the cue ball stops in the glowing centre zone.", "Plan the cue ball's final position before you shoot, not after contact.",
                ExerciseObjective.PositionZone, B(0, pcx, pcy), B(1, ptx, pty), 1, 2, 2, 5, 180, "zoneX", 1.08f, "zoneY", 0.56f, "zoneRadius", 0.20f, "ideal", 1));
            // 12. Combination
            list.Add(Ex("combination", "Combination Shot", "Tactics", "Combinaciones: hit ball 2 first and pocket the 1-ball as a combination.",
                "Contact ball 2 first so it drives the 1-ball into a pocket. Any pocket counts for this exercise.", "Visualize the line from the 1-ball to the pocket and place ball 2 on that line from the cue ball.",
                ExerciseObjective.Combination, B(0, 0.56f, 0.64f), B(2, 1.02f, 0.53f), B(1, 1.58f, 0.35f), 1, -1, 2, 5, 180, "targetBall2", 2, "ideal", 1));
            // 13. Defense
            list.Add(Ex("defense", "Defensive Shot", "Tactics", "Tiros defensivos: contact a ball and leave the cue ball in the safe area without pocketing.",
                "Make a legal contact, avoid pocketing any object ball and leave the cue ball inside the marked safe zone.", "A soft safety reduces the chance of leaving an easy shot for your opponent.",
                ExerciseObjective.Defense, B(0, 0.62f, 0.56f), B(1, 1.42f, 0.42f), B(8, 1.50f, 0.72f), 1, -1, 2, 5, 160, "zoneX", 1.52f, "zoneY", 0.86f, "zoneRadius", 0.19f));
            // 14. Safety
            list.Add(Ex("safety", "Safety with Cushion", "Tactics", "Tiros de seguridad: use a cushion and leave the cue ball hidden in the safe zone.",
                "Contact a ball, avoid pocketing, make the cue ball touch at least one cushion and finish in the safe zone.", "Thin the object ball and let the cue ball travel to the rail and back into the safe area.",
                ExerciseObjective.Safety, B(0, 0.62f, 0.42f), B(1, 1.18f, 0.50f), B(2, 1.58f, 0.36f), 1, -1, 2, 5, 180, "zoneX", 0.88f, "zoneY", 0.80f, "zoneRadius", 0.22f, "requiredCushions", 1));
            return list.ToArray();
        }

        /// <summary>
        /// Builds the challenges
        /// </summary>
        /// <returns>The challenge def array</returns>
        private static ChallengeDef[] BuildChallenges()
        {
            List<ChallengeDef> list = new List<ChallengeDef>();
            (float tx, float ty) = OnLineToPocket(2, 0.35f);
            list.Add(Ch("ch_tough", "Tough Corner", "Pocket the 1-ball into the top-right corner from a difficult angle with a blocker nearby.",
                "Use a cut shot around the 8-ball and drop the 1-ball in the top-right corner. You have 3 attempts.", "A firm, accurate stroke beats a hard jab.", ExerciseObjective.CornerPocket,
                B(0, 0.76f, 0.34f), B(1, tx, ty), B(8, 1.22f, 0.27f), 1, 2, 1, 3, 260, 35));
            list.Add(Ch("ch_carom", "Carom Master", "Carambola: strike the cue ball so it contacts two different object balls in one shot.",
                "Hit ball 1 and then ball 2 with the cue ball in a single stroke. No pocket is required.", "Aim to glance off the first ball at a shallow angle toward the second.", ExerciseObjective.Carom,
                B(0, 0.62f, 0.56f), B(1, 1.02f, 0.50f), B(2, 1.28f, 0.62f), 1, -1, 1, 3, 300, 45));
            list.Add(Ch("ch_double", "Double Drop", "Pocket two object balls in the same turn/shot.",
                "Set up a combination or kiss and drop two object balls on one stroke. You have 2 shots per attempt.", "Use the full trajectory preview to see where each ball travels.", ExerciseObjective.TwoBallsOneTurn,
                B(0, 0.60f, 0.63f), B(1, 1.74f, 0.29f), B(9, 1.67f, 0.43f), B(8, 1.40f, 0.55f), 1, -1, 2, 3, 340, 55));
            list.Add(Ch("ch_spin", "Spin Artist", "Use side or vertical spin to pocket the 1-ball in the bottom-right corner.",
                "Apply at least 30% side/top/back spin and pocket the 1-ball in the bottom-right corner.", "Pick a clear spin preset on the cue-ball pad and adjust your aim.", ExerciseObjective.SpinPocket,
                B(0, 0.64f, 0.50f), B(1, 1.48f, 0.44f), B(2, 1.30f, 0.68f), 1, 5, 2, 3, 320, 50));
            list.Add(Ch("ch_clear", "Clear the Table", "Resolver la mesa con un número limitado de golpes: clear all four object balls within 6 shots.",
                "Pocket all four object balls before running out of shots. You have 2 attempts.", "Plan each shot to leave the cue ball with a simple next ball.", ExerciseObjective.ClearTable,
                B(0, 0.46f, 0.56f), B(1, 1.02f, 0.32f), B(2, 1.32f, 0.74f), B(3, 1.62f, 0.36f), B(4, 1.78f, 0.68f), 4, -1, 6, 2, 600, 90));
            list.Add(Ch("ch_bank", "Bank Shot", "Introducir una bola mediante rebote de banda: bank any object ball into a pocket after at least one cushion.",
                "Pocket an object ball after it rebounds from at least one cushion. Two shots per attempt.", "Use the trajectory preview and aim at the mirrored pocket line.", ExerciseObjective.BankPocket,
                B(0, 0.56f, 0.62f), B(1, 1.36f, 0.54f), B(2, 1.56f, 0.32f), 1, -1, 2, 3, 420, 65, "requiredCushions", 1));
            return list.ToArray();
        }

        /// <summary>
        /// Exes the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="cat">The cat</param>
        /// <param name="desc">The desc</param>
        /// <param name="instr">The instr</param>
        /// <param name="tip">The tip</param>
        /// <param name="obj">The obj</param>
        /// <param name="args">The args</param>
        /// <returns>The </returns>
        private static ExerciseDef Ex(string id, string name, string cat, string desc, string instr, string tip, ExerciseObjective obj, params object[] args)
        {
            // Explicit helper construction for clarity and type safety.
            ExerciseDef d = new ExerciseDef { Id = id, Name = name, Category = cat, Description = desc, Instructions = instr, Tip = tip, Objective = obj };
            int ai = 0;
            bool first = true;
            while (ai < args.Length)
            {
                object a = args[ai];
                if (a is ScenarioBallDef b) { d.Balls.Add(b); ai++; continue; }
                if (a is int && first) { d.TargetBallId = (int)a; ai++; first = false; continue; }
                break;
            }
            // Remaining positional ints: targetPocket, maxShots, maxAttempts, points; optional named values come after.
            if (ai < args.Length) { d.TargetPocketIndex = (int)args[ai++]; }
            if (ai < args.Length) { d.MaxShots = (int)args[ai++]; d.IdealShots = d.MaxShots; }
            if (ai < args.Length) { d.MaxAttempts = (int)args[ai++]; }
            if (ai < args.Length) { d.PointsBase = (int)args[ai++]; }
            while (ai < args.Length)
            {
                string key = args[ai++] as string; if (key == null || ai >= args.Length) break; object val = args[ai++];
                switch (key)
                {
                    case "zoneX": d.ZoneX = Convert.ToSingle(val); break;
                    case "zoneY": d.ZoneY = Convert.ToSingle(val); break;
                    case "zoneRadius": d.ZoneRadius = Convert.ToSingle(val); break;
                    case "paramA": d.ParamA = Convert.ToSingle(val); break;
                    case "requiredCushions": d.RequiredCushions = Convert.ToInt32(val); break;
                    case "targetBall2": d.TargetBallId2 = Convert.ToInt32(val); break;
                    case "ideal": d.IdealShots = Convert.ToInt32(val); break;
                }
            }
            return d;
        }

        /// <summary>
        /// Ches the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="name">The name</param>
        /// <param name="desc">The desc</param>
        /// <param name="instr">The instr</param>
        /// <param name="tip">The tip</param>
        /// <param name="obj">The obj</param>
        /// <param name="args">The args</param>
        /// <returns>The </returns>
        private static ChallengeDef Ch(string id, string name, string desc, string instr, string tip, ExerciseObjective obj, params object[] args)
        {
            ChallengeDef d = new ChallengeDef { Id = id, Name = name, Description = desc, Instructions = instr, Tip = tip, Objective = obj };
            int ai = 0; bool first = true;
            while (ai < args.Length)
            {
                object a = args[ai];
                if (a is ScenarioBallDef b) { d.Balls.Add(b); ai++; continue; }
                if (a is int && first) { d.TargetBallId = (int)a; ai++; first = false; continue; }
                break;
            }
            if (ai < args.Length) d.TargetPocketIndex = (int)args[ai++];
            if (ai < args.Length) { d.MaxShots = (int)args[ai++]; d.IdealShots = d.MaxShots; }
            if (ai < args.Length) d.MaxAttempts = (int)args[ai++];
            if (ai < args.Length) d.RewardCoins = (int)args[ai++];
            if (ai < args.Length) d.RewardRating = (int)args[ai++];
            while (ai < args.Length)
            {
                string key = args[ai++] as string; if (key == null || ai >= args.Length) break; object val = args[ai++];
                switch (key)
                {
                    case "zoneX": d.ZoneX = Convert.ToSingle(val); break;
                    case "zoneY": d.ZoneY = Convert.ToSingle(val); break;
                    case "zoneRadius": d.ZoneRadius = Convert.ToSingle(val); break;
                    case "requiredCushions": d.RequiredCushions = Convert.ToInt32(val); break;
                    case "ideal": d.IdealShots = Convert.ToInt32(val); break;
                }
            }
            return d;
        }

        /// <summary>
        /// Gets the exercise using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The exercise def</returns>
        public static ExerciseDef GetExercise(string id)
        {
            for (int i = 0; i < Exercises.Length; i++) if (Exercises[i].Id == id) return Exercises[i];
            return Exercises.Length > 0 ? Exercises[0] : null;
        }

        /// <summary>
        /// Gets the challenge using the specified id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The challenge def</returns>
        public static ChallengeDef GetChallenge(string id)
        {
            for (int i = 0; i < Challenges.Length; i++) if (Challenges[i].Id == id) return Challenges[i];
            return Challenges.Length > 0 ? Challenges[0] : null;
        }
    }

    /// <summary>
    /// The training evaluation class
    /// </summary>
    public sealed class TrainingEvaluation
    {
        /// <summary>
        /// The resolved
        /// </summary>
        public bool Resolved = true;
        /// <summary>
        /// The passed
        /// </summary>
        public bool Passed;
        /// <summary>
        /// The score
        /// </summary>
        public int Score;
        /// <summary>
        /// The stars
        /// </summary>
        public int Stars;
        /// <summary>
        /// The empty
        /// </summary>
        public string Feedback = string.Empty;
        /// <summary>
        /// The needs reset
        /// </summary>
        public bool NeedsReset;
        /// <summary>
        /// The shots used
        /// </summary>
        public int ShotsUsed;
        /// <summary>
        /// The attempts used
        /// </summary>
        public int AttemptsUsed;
    }

    /// <summary>
    /// The training evaluator class
    /// </summary>
    public static class TrainingEvaluator
    {
        /// <summary>
        /// Ins the zone using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <param name="def">The def</param>
        /// <returns>The bool</returns>
        public static bool InZone(float x, float y, ExerciseDef def)
            => def.ZoneRadius > 0f && PoolMath.Length(x - def.ZoneX, y - def.ZoneY) <= def.ZoneRadius;

        /// <summary>
        /// Evaluates the def
        /// </summary>
        /// <param name="def">The def</param>
        /// <param name="physics">The physics</param>
        /// <param name="ctx">The ctx</param>
        /// <param name="outcome">The outcome</param>
        /// <param name="shotsUsed">The shots used</param>
        /// <param name="attemptsUsed">The attempts used</param>
        /// <returns>The result</returns>
        public static TrainingEvaluation Evaluate(ExerciseDef def, PoolPhysics physics, ShotContext ctx, ShotOutcome outcome, int shotsUsed, int attemptsUsed)
        {
            TrainingEvaluation result = new TrainingEvaluation { ShotsUsed = shotsUsed, AttemptsUsed = attemptsUsed };
            if (def == null || physics == null || ctx == null) { result.Passed = false; result.Feedback = "Missing exercise or shot context."; return result; }
            bool scratch = ctx.CueBallPocketed;
            bool foul = scratch || (outcome != null && outcome.Foul);
            bool contactTarget = ctx.FirstContactBallId == def.TargetBallId;
            bool targetPocketed = def.TargetBallId > 0 && ctx.PocketedInfos.Any(i => i.BallId == def.TargetBallId && (def.TargetPocketIndex < 0 || i.PocketIndex == def.TargetPocketIndex));
            bool anyObjectPocketed = ctx.PocketedObjectBallIds.Count > 0;
            PoolBall cue = physics.CueBall;
            float cueEndX = cue.Active ? cue.X : cue.PocketX;
            float cueEndY = cue.Active ? cue.Y : cue.PocketY;
            ScenarioBallDef targetStart = def.Balls.FirstOrDefault(b => b.BallId == def.TargetBallId);
            float targetStartX = targetStart != null ? targetStart.X : ctx.CueStartX;
            bool passed = false;
            string feedback = string.Empty;

            switch (def.Objective)
            {
                case ExerciseObjective.StraightPocket:
                case ExerciseObjective.CutPocket:
                case ExerciseObjective.SidePocket:
                case ExerciseObjective.CornerPocket:
                    passed = !scratch && contactTarget && targetPocketed;
                    feedback = passed ? "Target ball pocketed in the correct pocket." : (!contactTarget ? "You did not contact the 1-ball first." : scratch ? "Cue ball scratched." : "The target ball did not drop in the required pocket.");
                    break;
                case ExerciseObjective.BankOneCushion:
                case ExerciseObjective.BankTwoCushions:
                case ExerciseObjective.BankPocket:
                    passed = !scratch && targetPocketed && ctx.CushionHitsAfterContact >= Math.Max(1, def.RequiredCushions);
                    feedback = passed ? "Bank shot pocketed after " + ctx.CushionHitsAfterContact + " cushion hit(s)!" : scratch ? "Cue ball scratched." : !targetPocketed ? "Target ball was not pocketed." : "Not enough cushion rebounds before pocketing (needed " + def.RequiredCushions + ").";
                    break;
                case ExerciseObjective.PowerZone:
                    passed = !scratch && contactTarget && InZone(cueEndX, cueEndY, def);
                    feedback = passed ? "Cue ball stopped inside the target zone." : !contactTarget ? "You missed the object ball." : "Cue ball finished outside the target zone - adjust power.";
                    break;
                case ExerciseObjective.Backspin:
                    passed = !scratch && contactTarget && ctx.AppliedTopSpin <= -0.3f && cueEndX <= ctx.CueStartX - def.ParamA;
                    feedback = passed ? "Draw shot pulled the cue ball back." : ctx.AppliedTopSpin > -0.3f ? "Use backspin (tip below centre) of at least 30%." : "Cue ball did not return behind its starting line.";
                    break;
                case ExerciseObjective.Topspin:
                    passed = !scratch && contactTarget && ctx.AppliedTopSpin >= 0.3f && cueEndX >= targetStartX + def.ParamA;
                    feedback = passed ? "Follow shot carried the cue ball forward." : ctx.AppliedTopSpin < 0.3f ? "Use topspin (tip above centre) of at least 30%." : "Cue ball did not follow through far enough.";
                    break;
                case ExerciseObjective.SideSpin:
                    passed = !scratch && contactTarget && Math.Abs(ctx.AppliedSideSpin) >= 0.3f && ctx.CushionHitsAfterContact >= Math.Max(1, def.RequiredCushions);
                    feedback = passed ? "Side spin applied and cue ball reached the cushion." : Math.Abs(ctx.AppliedSideSpin) < 0.3f ? "Apply at least 30% left or right side spin." : "Cue ball must touch a cushion after contact.";
                    break;
                case ExerciseObjective.SpinPocket:
                    passed = !scratch && targetPocketed && (Math.Abs(ctx.AppliedSideSpin) >= 0.3f || Math.Abs(ctx.AppliedTopSpin) >= 0.3f);
                    feedback = passed ? "Spin shot pocketed the target ball!" : !targetPocketed ? "Target ball did not drop in the required pocket." : "Use at least 30% side or vertical spin.";
                    break;
                case ExerciseObjective.PositionZone:
                    passed = !scratch && targetPocketed && InZone(cueEndX, cueEndY, def);
                    feedback = passed ? "Ball pocketed and cue ball finished in the position zone." : !targetPocketed ? "Target ball was not pocketed in the required pocket." : "Cue ball missed the position zone.";
                    break;
                case ExerciseObjective.Combination:
                    passed = !scratch && def.TargetBallId2 > 0 && ctx.FirstContactBallId == def.TargetBallId2 && targetPocketed;
                    feedback = passed ? "Combination pocketed!" : ctx.FirstContactBallId != def.TargetBallId2 ? "You must contact ball " + def.TargetBallId2 + " first." : "The target ball did not drop.";
                    break;
                case ExerciseObjective.Defense:
                    passed = !scratch && ctx.FirstContactBallId >= 0 && !anyObjectPocketed && InZone(cueEndX, cueEndY, def);
                    feedback = passed ? "Good defensive shot - cue ball is safe." : !anyObjectPocketed ? "You must contact a ball." : anyObjectPocketed ? "A ball was pocketed - safety failed." : "Cue ball missed the safe zone.";
                    break;
                case ExerciseObjective.Safety:
                    passed = !scratch && ctx.FirstContactBallId >= 0 && !anyObjectPocketed && InZone(cueEndX, cueEndY, def) && ctx.CushionHitsAfterContact >= Math.Max(1, def.RequiredCushions);
                    feedback = passed ? "Safety executed with cushion and safe cue ball." : anyObjectPocketed ? "A ball was pocketed - safety failed." : ctx.CushionHitsAfterContact < Math.Max(1, def.RequiredCushions) ? "Cue ball must use at least one cushion." : "Cue ball missed the safe zone.";
                    break;
                case ExerciseObjective.Carom:
                    passed = !scratch && ctx.FirstContactBallId >= 0 && ctx.CueContactBallIds.Count >= 2;
                    feedback = passed ? "Carom! Cue ball contacted two object balls." : "Cue ball contacted only " + ctx.CueContactBallIds.Count + " object ball(s).";
                    break;
                case ExerciseObjective.TwoBallsOneTurn:
                    passed = !scratch && ctx.PocketedObjectBallIds.Count >= 2 && ctx.FirstContactBallId >= 0;
                    feedback = passed ? "Two balls dropped on the same shot!" : "Only " + ctx.PocketedObjectBallIds.Count + " object ball(s) dropped.";
                    break;
                case ExerciseObjective.ClearTable:
                {
                    int left = physics.Balls.Count(b => b.Id != 0 && b.Active);
                    if (left == 0 && !scratch) { passed = true; feedback = "Table cleared within the shot limit!"; break; }
                    if (shotsUsed < def.MaxShots)
                    {
                        result.Resolved = false; result.Passed = false; result.Feedback = left + " object ball(s) left - keep shooting (" + (def.MaxShots - shotsUsed) + " shots left).";
                        return result;
                    }
                    result.Resolved = true; result.Passed = false; result.Feedback = "Out of shots - " + left + " ball(s) remained on the table.";
                    return result;
                }
            }

            result.Passed = passed;
            if (passed)
            {
                int bonus = Math.Max(0, def.MaxShots - shotsUsed) * 20 + Math.Max(0, def.MaxAttempts - attemptsUsed - 1) * 15;
                result.Score = def.PointsBase + bonus;
                result.AttemptsUsed = attemptsUsed;
                result.ShotsUsed = shotsUsed;
                result.Stars = (attemptsUsed == 0 && shotsUsed <= Math.Max(1, def.IdealShots)) ? 3 : attemptsUsed <= 1 ? 2 : 1;
                result.Feedback = feedback + "  +" + result.Score + " points  (" + result.Stars + " stars)";
                result.Resolved = true;
            }
            else
            {
                result.AttemptsUsed = attemptsUsed + 1;
                result.ShotsUsed = shotsUsed;
                result.Stars = 0;
                result.NeedsReset = result.AttemptsUsed < def.MaxAttempts;
                result.Feedback = feedback + (result.NeedsReset ? "  Retry (" + result.AttemptsUsed + "/" + def.MaxAttempts + " attempts used)." : "  No attempts left.");
                result.Resolved = true;
            }
            return result;
        }
    }

    /// <summary>
    /// The training manager class
    /// </summary>
    public sealed class TrainingManager
    {
        /// <summary>
        /// The exercises
        /// </summary>
        public List<ExerciseDef> Exercises = new List<ExerciseDef>(TrainingCatalog.Exercises);
        /// <summary>
        /// The current index
        /// </summary>
        public int CurrentIndex;
        /// <summary>
        /// The attempts used
        /// </summary>
        public int AttemptsUsed;
        /// <summary>
        /// The shots used
        /// </summary>
        public int ShotsUsed;
        /// <summary>
        /// The score
        /// </summary>
        public int Score;
        /// <summary>
        /// The best stars
        /// </summary>
        public int BestStars;
        /// <summary>
        /// The completed
        /// </summary>
        public bool Completed;
        /// <summary>
        /// The failed
        /// </summary>
        public bool Failed;
        /// <summary>
        /// The needs reset
        /// </summary>
        public bool NeedsReset;
        /// <summary>
        /// The empty
        /// </summary>
        public string LastFeedback = string.Empty;
        /// <summary>
        /// The last evaluation
        /// </summary>
        public TrainingEvaluation LastEvaluation;

        /// <summary>
        /// Gets the value of the current
        /// </summary>
        public ExerciseDef Current => Exercises.Count == 0 ? null : Exercises[Math.Max(0, Math.Min(Exercises.Count - 1, CurrentIndex))];
        /// <summary>
        /// Gets the value of the solved
        /// </summary>
        public bool Solved => Completed;
        /// <summary>
        /// Gets or sets the value of the solved count
        /// </summary>
        public int SolvedCount { get; private set; }

        /// <summary>
        /// Selects the index
        /// </summary>
        /// <param name="index">The index</param>
        public void Select(int index)
        {
            if (Exercises.Count == 0) return;
            CurrentIndex = ((index % Exercises.Count) + Exercises.Count) % Exercises.Count;
            ResetExercise();
        }

        /// <summary>
        /// Nexts this instance
        /// </summary>
        public void Next() => Select(CurrentIndex + 1);
        /// <summary>
        /// Previouses this instance
        /// </summary>
        public void Previous() => Select(CurrentIndex - 1);

        /// <summary>
        /// Resets the exercise
        /// </summary>
        public void ResetExercise()
        {
            AttemptsUsed = 0; ShotsUsed = 0; Score = 0; BestStars = 0; Completed = false; Failed = false; NeedsReset = false; LastFeedback = string.Empty; LastEvaluation = null;
        }

        /// <summary>
        /// Applies the to physics using the specified physics
        /// </summary>
        /// <param name="physics">The physics</param>
        public void ApplyToPhysics(PoolPhysics physics)
        {
            if (physics == null || Current == null) return;
            physics.ClearAll();
            foreach (ScenarioBallDef b in Current.Balls)
            {
                physics.ActivateBall(b.BallId, b.X, b.Y);
                PoolBall pb = physics.GetBall(b.BallId);
                if (pb != null) pb.Kind = b.Kind;
            }
            physics.Events.Clear();
        }

        /// <summary>
        /// Evaluates the shot using the specified physics
        /// </summary>
        /// <param name="physics">The physics</param>
        /// <param name="ctx">The ctx</param>
        /// <param name="outcome">The outcome</param>
        /// <returns>The ev</returns>
        public TrainingEvaluation EvaluateShot(PoolPhysics physics, ShotContext ctx, ShotOutcome outcome)
        {
            if (Current == null) return new TrainingEvaluation { Feedback = "No exercise selected." };
            ShotsUsed++;
            TrainingEvaluation ev = TrainingEvaluator.Evaluate(Current, physics, ctx, outcome, ShotsUsed, AttemptsUsed);
            LastEvaluation = ev;
            if (!ev.Resolved)
            {
                LastFeedback = ev.Feedback; NeedsReset = false; return ev;
            }
            if (ev.Passed)
            {
                Completed = true; Score = ev.Score; BestStars = Math.Max(BestStars, ev.Stars); ShotsUsed = ev.ShotsUsed; AttemptsUsed = ev.AttemptsUsed;
                LastFeedback = ev.Feedback; NeedsReset = false; SolvedCount++;
            }
            else
            {
                AttemptsUsed = ev.AttemptsUsed; LastFeedback = ev.Feedback;
                if (AttemptsUsed >= Current.MaxAttempts) { Failed = true; NeedsReset = false; }
                else { NeedsReset = true; ShotsUsed = 0; }
            }
            return ev;
        }

        /// <summary>
        /// Begins the next attempt using the specified physics
        /// </summary>
        /// <param name="physics">The physics</param>
        public void BeginNextAttempt(PoolPhysics physics)
        {
            if (Completed || Failed) return;
            ShotsUsed = 0; NeedsReset = false;
            ApplyToPhysics(physics);
        }
    }

    /// <summary>
    /// The challenge manager class
    /// </summary>
    public sealed class ChallengeManager
    {
        /// <summary>
        /// The challenges
        /// </summary>
        public List<ChallengeDef> Challenges = new List<ChallengeDef>(TrainingCatalog.Challenges);
        /// <summary>
        /// The current index
        /// </summary>
        public int CurrentIndex;
        /// <summary>
        /// The attempts used
        /// </summary>
        public int AttemptsUsed;
        /// <summary>
        /// The shots used
        /// </summary>
        public int ShotsUsed;
        /// <summary>
        /// The score
        /// </summary>
        public int Score;
        /// <summary>
        /// The stars
        /// </summary>
        public int Stars;
        /// <summary>
        /// The completed
        /// </summary>
        public bool Completed;
        /// <summary>
        /// The failed
        /// </summary>
        public bool Failed;
        /// <summary>
        /// The needs reset
        /// </summary>
        public bool NeedsReset;
        /// <summary>
        /// The coins earned
        /// </summary>
        public int CoinsEarned;
        /// <summary>
        /// The rating earned
        /// </summary>
        public int RatingEarned;
        /// <summary>
        /// The empty
        /// </summary>
        public string LastFeedback = string.Empty;
        /// <summary>
        /// The last evaluation
        /// </summary>
        public TrainingEvaluation LastEvaluation;

        /// <summary>
        /// Gets the value of the current
        /// </summary>
        public ChallengeDef Current => Challenges.Count == 0 ? null : Challenges[Math.Max(0, Math.Min(Challenges.Count - 1, CurrentIndex))];

        /// <summary>
        /// Selects the index
        /// </summary>
        /// <param name="index">The index</param>
        public void Select(int index)
        {
            if (Challenges.Count == 0) return;
            CurrentIndex = ((index % Challenges.Count) + Challenges.Count) % Challenges.Count;
            ResetChallenge();
        }

        /// <summary>
        /// Resets the challenge
        /// </summary>
        public void ResetChallenge()
        {
            AttemptsUsed = 0; ShotsUsed = 0; Score = 0; Stars = 0; Completed = false; Failed = false; NeedsReset = false; CoinsEarned = 0; RatingEarned = 0; LastFeedback = string.Empty; LastEvaluation = null;
        }

        /// <summary>
        /// Applies the to physics using the specified physics
        /// </summary>
        /// <param name="physics">The physics</param>
        public void ApplyToPhysics(PoolPhysics physics)
        {
            if (physics == null || Current == null) return;
            physics.ClearAll();
            physicalClear(physics);
        }

        /// <summary>
        /// Physicals the clear using the specified physics
        /// </summary>
        /// <param name="physics">The physics</param>
        private void physicalClear(PoolPhysics physics)
        {
            foreach (ScenarioBallDef b in Current.Balls)
            {
                physics.ActivateBall(b.BallId, b.X, b.Y);
                PoolBall pb = physics.GetBall(b.BallId);
                if (pb != null) pb.Kind = b.Kind;
            }
            physics.Events.Clear();
        }

        /// <summary>
        /// Evaluates the shot using the specified physics
        /// </summary>
        /// <param name="physics">The physics</param>
        /// <param name="ctx">The ctx</param>
        /// <param name="outcome">The outcome</param>
        /// <returns>The ev</returns>
        public TrainingEvaluation EvaluateShot(PoolPhysics physics, ShotContext ctx, ShotOutcome outcome)
        {
            if (Current == null) return new TrainingEvaluation { Feedback = "No challenge selected." };
            ShotsUsed++;
            TrainingEvaluation ev = TrainingEvaluator.Evaluate(Current.ToExercise(), physics, ctx, outcome, ShotsUsed, AttemptsUsed);
            LastEvaluation = ev;
            if (!ev.Resolved) { LastFeedback = ev.Feedback; NeedsReset = false; return ev; }
            if (ev.Passed)
            {
                Completed = true; Score = ev.Score; Stars = ev.Stars; AttemptsUsed = ev.AttemptsUsed; ShotsUsed = ev.ShotsUsed;
                CoinsEarned = Current.RewardCoins; RatingEarned = Current.RewardRating; LastFeedback = ev.Feedback; NeedsReset = false;
            }
            else
            {
                AttemptsUsed = ev.AttemptsUsed; LastFeedback = ev.Feedback;
                if (AttemptsUsed >= Current.MaxAttempts) { Failed = true; NeedsReset = false; }
                else { NeedsReset = true; ShotsUsed = 0; }
            }
            return ev;
        }

        /// <summary>
        /// Begins the next attempt using the specified physics
        /// </summary>
        /// <param name="physics">The physics</param>
        public void BeginNextAttempt(PoolPhysics physics)
        {
            if (Completed || Failed) return;
            ShotsUsed = 0; NeedsReset = false;
            ApplyToPhysics(physics);
        }
    }
}
