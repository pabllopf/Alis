// --------------------------------------------------------------------------
//  File:ScenarioEditor.cs
//  Alis: POOL LEGENDS - situation editor, predefined scenario library and layout serialization model
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;

namespace Alis.Sample.PoolLegends
{
    /// <summary>
    /// The scenario ball def class
    /// </summary>
    public sealed class ScenarioBallDef
    {
        /// <summary>
        /// The ball id
        /// </summary>
        public int BallId;
        /// <summary>
        /// The 
        /// </summary>
        public float X, Y;
        /// <summary>
        /// The cue
        /// </summary>
        public BallKind Kind = BallKind.Cue;
    }

    /// <summary>
    /// The pool scenario class
    /// </summary>
    public sealed class PoolScenario
    {
        /// <summary>
        /// The id
        /// </summary>
        public string Id = "custom";
        /// <summary>
        /// The name
        /// </summary>
        public string Name = "Custom Scenario";
        /// <summary>
        /// The description
        /// </summary>
        public string Description = "Custom billiards situation";
        /// <summary>
        /// The free practice
        /// </summary>
        public ScenarioPlayMode PlayMode = ScenarioPlayMode.FreePractice;
        /// <summary>
        /// The seed
        /// </summary>
        public int Seed = 20260501;
        /// <summary>
        /// The scenario ball def
        /// </summary>
        public List<ScenarioBallDef> Balls = new List<ScenarioBallDef>();
    }

    /// <summary>
    /// The scenario catalog class
    /// </summary>
    public static class ScenarioCatalog
    {
        /// <summary>
        /// The build
        /// </summary>
        public static readonly PoolScenario[] All = Build();
        /// <summary>
        /// Bs the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The scenario ball def</returns>
        private static ScenarioBallDef B(int id, float x, float y) => new ScenarioBallDef { BallId = id, X = x, Y = y, Kind = PoolPhysics.KindForId(id) };

        /// <summary>
        /// Builds
        /// </summary>
        /// <returns>The pool scenario array</returns>
        private static PoolScenario[] Build()
        {
            PoolScenario rack8 = new PoolScenario { Id = "rack8", Name = "8-Ball Break", Description = "Standard 8-ball rack with the cue ball behind the head string.", PlayMode = ScenarioPlayMode.EightBall };
            rack8.Balls.Add(B(0, 0.56f, 0.56f));
            float[] xs = { 1.68f, 1.73f, 1.73f, 1.78f, 1.78f, 1.78f, 1.83f, 1.83f, 1.83f, 1.83f, 1.88f, 1.88f, 1.88f, 1.88f, 1.88f };
            float[] ys = { 0.56f, 0.515f, 0.605f, 0.47f, 0.56f, 0.65f, 0.425f, 0.515f, 0.605f, 0.695f, 0.38f, 0.47f, 0.56f, 0.65f, 0.74f };
            int[] ids = { 1, 9, 2, 10, 8, 3, 11, 4, 12, 5, 13, 6, 14, 7, 15 };
            for (int i = 0; i < 15; i++) rack8.Balls.Add(B(ids[i], xs[i], ys[i]));
            PoolScenario cut = new PoolScenario { Id = "cut_corner", Name = "Cut Shot Practice", Description = "Cut the 1-ball into the top-right corner pocket.", PlayMode = ScenarioPlayMode.FreePractice };
            cut.Balls.Add(B(0, 0.62f, 0.74f)); cut.Balls.Add(B(1, 1.72f, 0.42f)); cut.Balls.Add(B(2, 1.30f, 0.32f));
            PoolScenario bank = new PoolScenario { Id = "bank_shot", Name = "One-Rail Bank", Description = "Bank the 3-ball off a cushion into a corner pocket.", PlayMode = ScenarioPlayMode.FreePractice };
            bank.Balls.Add(B(0, 0.56f, 0.62f)); bank.Balls.Add(B(3, 1.38f, 0.48f)); bank.Balls.Add(B(8, 1.55f, 0.35f));
            PoolScenario cluster = new PoolScenario { Id = "cluster", Name = "Cluster Breakout", Description = "A tight cluster of balls with the cue ball in the open.", PlayMode = ScenarioPlayMode.FreePractice };
            cluster.Balls.Add(B(0, 0.45f, 0.56f));
            cluster.Balls.Add(B(1, 1.12f, 0.50f)); cluster.Balls.Add(B(2, 1.18f, 0.54f)); cluster.Balls.Add(B(3, 1.16f, 0.61f)); cluster.Balls.Add(B(4, 1.25f, 0.57f)); cluster.Balls.Add(B(5, 1.09f, 0.59f));
            PoolScenario straight = new PoolScenario { Id = "straight_layout", Name = "Straight Pool Spread", Description = "Open table spread for straight pool scoring and re-rack practice.", PlayMode = ScenarioPlayMode.StraightPool };
            straight.Balls.Add(B(0, 0.48f, 0.56f)); straight.Balls.Add(B(1, 1.05f, 0.30f)); straight.Balls.Add(B(2, 1.25f, 0.72f)); straight.Balls.Add(B(3, 1.55f, 0.38f)); straight.Balls.Add(B(4, 1.72f, 0.70f)); straight.Balls.Add(B(8, 1.48f, 0.58f));
            PoolScenario cutthroat = new PoolScenario { Id = "cutthroat_layout", Name = "Cutthroat Chaos", Description = "Three groups scattered around the table for Cutthroat practice.", PlayMode = ScenarioPlayMode.FreePractice };
            cutthroat.Balls.Add(B(0, 0.42f, 0.56f));
            for (int i = 0; i < 15; i++)
            {
                float x = 0.95f + (i % 5) * 0.24f; float y = 0.28f + (i / 5) * 0.27f;
                cutthroat.Balls.Add(B(i + 1, x + ((i % 2) * 0.04f), y));
            }
            return new[] { rack8, cut, bank, cluster, straight, cutthroat };
        }

        /// <summary>
        /// Gets the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <returns>The pool scenario</returns>
        public static PoolScenario Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return null;
        }

        /// <summary>
        /// Clones the s
        /// </summary>
        /// <param name="s">The </param>
        /// <returns>The </returns>
        public static PoolScenario Clone(PoolScenario s)
        {
            if (s == null) return null;
            PoolScenario c = new PoolScenario { Id = s.Id, Name = s.Name, Description = s.Description, PlayMode = s.PlayMode, Seed = s.Seed };
            for (int i = 0; i < s.Balls.Count; i++) c.Balls.Add(new ScenarioBallDef { BallId = s.Balls[i].BallId, X = s.Balls[i].X, Y = s.Balls[i].Y, Kind = s.Balls[i].Kind });
            return c;
        }
    }

    /// <summary>
    /// The scenario editor class
    /// </summary>
    public sealed class ScenarioEditor
    {
        /// <summary>
        /// The pool scenario
        /// </summary>
        public PoolScenario Scenario = new PoolScenario();
        /// <summary>
        /// The empty
        /// </summary>
        public string Status = string.Empty;
        /// <summary>
        /// The selected ball id
        /// </summary>
        public int SelectedBallId = -1;
        /// <summary>
        /// The pool table
        /// </summary>
        public PoolTable Table = new PoolTable();

        /// <summary>
        /// Initializes a new instance of the <see cref="ScenarioEditor"/> class
        /// </summary>
        public ScenarioEditor()
        {
            LoadPredefined(0);
        }

        /// <summary>
        /// News the empty using the specified name
        /// </summary>
        /// <param name="name">The name</param>
        public void NewEmpty(string name = "New Scenario")
        {
            Scenario = new PoolScenario { Id = "custom", Name = name, Description = "Custom scenario", PlayMode = ScenarioPlayMode.FreePractice };
            Scenario.Balls.Add(new ScenarioBallDef { BallId = 0, X = Table.HeadSpotX, Y = Table.CenterY, Kind = BallKind.Cue });
            SelectedBallId = 0; Status = "New empty scenario.";
        }

        /// <summary>
        /// Loads the predefined using the specified index
        /// </summary>
        /// <param name="index">The index</param>
        public void LoadPredefined(int index)
        {
            if (ScenarioCatalog.All.Length == 0) { NewEmpty(); return; }
            index = ((index % ScenarioCatalog.All.Length) + ScenarioCatalog.All.Length) % ScenarioCatalog.All.Length;
            Scenario = ScenarioCatalog.Clone(ScenarioCatalog.All[index]);
            SelectedBallId = Scenario.Balls.Count > 0 ? Scenario.Balls[0].BallId : -1;
            Status = "Loaded preset: " + Scenario.Name;
        }

        /// <summary>
        /// Loads the scenario using the specified scenario
        /// </summary>
        /// <param name="scenario">The scenario</param>
        /// <returns>The bool</returns>
        public bool LoadScenario(PoolScenario scenario)
        {
            if (scenario == null) { Status = "Scenario is null."; return false; }
            Scenario = ScenarioCatalog.Clone(scenario);
            for (int i = 0; i < Scenario.Balls.Count; i++)
            {
                ScenarioBallDef b = Scenario.Balls[i];
                b.X = PoolMath.Clamp(b.X, Table.BallRadius, Table.Width - Table.BallRadius);
                b.Y = PoolMath.Clamp(b.Y, Table.BallRadius, Table.Height - Table.BallRadius);
            }
            SelectedBallId = Scenario.Balls.Count > 0 ? Scenario.Balls[0].BallId : -1;
            Status = "Loaded scenario: " + Scenario.Name;
            return true;
        }

        /// <summary>
        /// Finds the ball using the specified ball id
        /// </summary>
        /// <param name="ballId">The ball id</param>
        /// <returns>The scenario ball def</returns>
        public ScenarioBallDef FindBall(int ballId) => Scenario.Balls.FirstOrDefault(b => b.BallId == ballId);

        /// <summary>
        /// Adds the ball using the specified ball id
        /// </summary>
        /// <param name="ballId">The ball id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public bool AddBall(int ballId, float x, float y)
        {
            if (ballId < 0 || ballId > 15) { Status = "Ball number must be 0-15."; return false; }
            if (FindBall(ballId) != null) { Status = "Ball " + ballId + " is already on the table."; return false; }
            if (!IsPlacementFree(ballId, x, y)) { Status = "Position overlaps another ball or pocket."; return false; }
            Scenario.Balls.Add(new ScenarioBallDef { BallId = ballId, X = x, Y = y, Kind = PoolPhysics.KindForId(ballId) });
            SelectedBallId = ballId; Status = "Added ball " + ballId + ".";
            return true;
        }

        /// <summary>
        /// Moves the ball using the specified ball id
        /// </summary>
        /// <param name="ballId">The ball id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public bool MoveBall(int ballId, float x, float y)
        {
            ScenarioBallDef b = FindBall(ballId);
            if (b == null) { Status = "Ball not found."; return false; }
            if (!IsPlacementFree(ballId, x, y)) { Status = "Position overlaps another ball or pocket."; return false; }
            b.X = x; b.Y = y; SelectedBallId = ballId; Status = "Moved ball " + ballId + ".";
            return true;
        }

        /// <summary>
        /// Removes the ball using the specified ball id
        /// </summary>
        /// <param name="ballId">The ball id</param>
        /// <returns>The bool</returns>
        public bool RemoveBall(int ballId)
        {
            ScenarioBallDef b = FindBall(ballId);
            if (b == null) { Status = "Ball not found."; return false; }
            if (ballId == 0) { Status = "The cue ball is required and cannot be removed."; return false; }
            Scenario.Balls.Remove(b);
            if (SelectedBallId == ballId) SelectedBallId = Scenario.Balls.Count > 0 ? Scenario.Balls[0].BallId : -1;
            Status = "Removed ball " + ballId + ".";
            return true;
        }

        /// <summary>
        /// Changes the ball number using the specified old id
        /// </summary>
        /// <param name="oldId">The old id</param>
        /// <param name="newId">The new id</param>
        /// <returns>The bool</returns>
        public bool ChangeBallNumber(int oldId, int newId)
        {
            if (newId < 0 || newId > 15) { Status = "Ball number must be 0-15."; return false; }
            if (oldId == newId) return true;
            ScenarioBallDef b = FindBall(oldId);
            if (b == null) { Status = "Ball not found."; return false; }
            if (oldId == 0 || newId == 0) { Status = "The cue ball number cannot be swapped; place the cue separately."; return false; }
            ScenarioBallDef existing = FindBall(newId);
            if (existing != null) existing.BallId = oldId; // swap labels
            b.BallId = newId; b.Kind = PoolPhysics.KindForId(newId);
            SelectedBallId = newId; Status = "Ball number changed to " + newId + ".";
            return true;
        }

        /// <summary>
        /// Sets the ball kind using the specified ball id
        /// </summary>
        /// <param name="ballId">The ball id</param>
        /// <param name="kind">The kind</param>
        /// <returns>The bool</returns>
        public bool SetBallKind(int ballId, BallKind kind)
        {
            ScenarioBallDef b = FindBall(ballId);
            if (b == null) { Status = "Ball not found."; return false; }
            b.Kind = kind; Status = "Ball " + ballId + " type set to " + kind + ".";
            return true;
        }

        /// <summary>
        /// Sets the cue position using the specified x
        /// </summary>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public bool SetCuePosition(float x, float y) => MoveBall(0, x, y);

        /// <summary>
        /// Ises the placement free using the specified ball id
        /// </summary>
        /// <param name="ballId">The ball id</param>
        /// <param name="x">The </param>
        /// <param name="y">The </param>
        /// <returns>The bool</returns>
        public bool IsPlacementFree(int ballId, float x, float y)
        {
            if (x < Table.BallRadius || x > Table.Width - Table.BallRadius || y < Table.BallRadius || y > Table.Height - Table.BallRadius) return false;
            for (int i = 0; i < Table.Pockets.Length; i++)
            {
                PocketDef p = Table.Pockets[i];
                if (PoolMath.Length(x - p.X, y - p.Y) < p.CaptureRadius + Table.BallRadius * 1.1f) return false;
            }
            foreach (ScenarioBallDef b in Scenario.Balls)
            {
                if (b.BallId == ballId) continue;
                if (PoolMath.Length(x - b.X, y - b.Y) < Table.BallRadius * 2f + 0.002f) return false;
            }
            return true;
        }

        /// <summary>
        /// Applies the to physics using the specified physics
        /// </summary>
        /// <param name="physics">The physics</param>
        public void ApplyToPhysics(PoolPhysics physics)
        {
            physics.ClearAll();
            foreach (ScenarioBallDef b in Scenario.Balls)
            {
                physics.ActivateBall(b.BallId, b.X, b.Y);
                PoolBall pb = physics.GetBall(b.BallId);
                if (pb != null) pb.Kind = b.Kind;
            }
        }

        /// <summary>
        /// Captures the from physics using the specified physics
        /// </summary>
        /// <param name="physics">The physics</param>
        /// <param name="name">The name</param>
        /// <returns>The pool scenario</returns>
        public PoolScenario CaptureFromPhysics(PoolPhysics physics, string name)
        {
            Scenario = new PoolScenario { Id = "custom", Name = string.IsNullOrWhiteSpace(name) ? "Custom Scenario" : name, Description = "Captured from table", PlayMode = ScenarioPlayMode.FreePractice };
            foreach (PoolBall b in physics.Balls)
                if (b.Active) Scenario.Balls.Add(new ScenarioBallDef { BallId = b.Id, X = b.X, Y = b.Y, Kind = b.Kind });
            return ScenarioCatalog.Clone(Scenario);
        }
    }
}
