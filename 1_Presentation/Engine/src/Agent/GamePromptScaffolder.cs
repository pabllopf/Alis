#if ALIS_EXTENSION_AI_AGENT
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Alis.App.Engine.Editor;
using Alis.App.Engine.Engine2D;
using Alis.Core.Aspect.Math.Vector;
using Alis.Extension.Ai.Agent;

namespace Alis.App.Engine.Agent
{
    /// <summary>Game genre inferred from a natural-language game prompt.</summary>
    public enum GamePromptGenre
    {
        /// <summary>Top-down collection or exploration game.</summary>
        TopDown,

        /// <summary>Side-view platformer.</summary>
        Platformer,

        /// <summary>Endless side-scrolling runner.</summary>
        Runner,

        /// <summary>Arena wave shooter or survivor game.</summary>
        ArenaShooter,

        /// <summary>Paddle and ball game.</summary>
        Pong
    }

    /// <summary>Result of scaffolding a playable game scene and starter script from a prompt.</summary>
    public sealed class GameScaffoldResult
    {
        /// <summary>Gets whether scaffolding succeeded.</summary>
        public bool Success { get; internal set; }

        /// <summary>Gets the failure reason when <see cref="Success" /> is false.</summary>
        public string Error { get; internal set; } = string.Empty;

        /// <summary>Gets the generated scene name.</summary>
        public string SceneName { get; internal set; } = string.Empty;

        /// <summary>Gets the detected genre identifier.</summary>
        public string Genre { get; internal set; } = string.Empty;

        /// <summary>Gets the project-relative scene path.</summary>
        public string ScenePath { get; internal set; } = string.Empty;

        /// <summary>Gets the project-relative starter script path.</summary>
        public string ScriptPath { get; internal set; } = string.Empty;

        /// <summary>Gets the number of scene objects generated.</summary>
        public int ObjectCount { get; internal set; }

        /// <summary>Gets a compact description of the generated game.</summary>
        public string Summary { get; internal set; } = string.Empty;

        /// <summary>Gets the original user prompt.</summary>
        public string Prompt { get; internal set; } = string.Empty;

        /// <summary>Gets the generated scene document.</summary>
        public SceneDocument Scene { get; internal set; }
    }

    /// <summary>
    ///     Deterministic prompt-to-game scaffolder. It infers a genre from keywords, builds a
    ///     validated playable scene with built-in behaviors, and writes the scene plus a starter
    ///     C# gameplay script so agents can immediately refine and test the result.
    /// </summary>
    public static class GamePromptScaffolder
    {
        /// <summary>Creates a playable scene and starter script inside the project.</summary>
        public static GameScaffoldResult Create(string projectRoot, string prompt, string sceneName = null)
        {
            string text = (prompt ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return new GameScaffoldResult {Error = "Prompt is required."};
            }

            string resolvedName = ResolveSceneName(sceneName, text);
            GamePromptGenre genre = DetectGenre(text);
            SceneDocument scene = BuildScene(resolvedName, text, genre);
            SceneValidationResult validation = SceneValidator.Validate(scene);
            if (!validation.IsValid)
            {
                return new GameScaffoldResult
                {
                    Error = "Generated scene failed validation.",
                    SceneName = resolvedName,
                    Genre = ToGenreId(genre),
                    Prompt = text
                };
            }

            string json = SceneDocumentCodec.Serialize(scene);
            if (!SceneStorage.Save(projectRoot, resolvedName, json, out string location))
            {
                return new GameScaffoldResult
                {
                    Error = "Could not save generated scene: " + location,
                    SceneName = resolvedName,
                    Genre = ToGenreId(genre),
                    Prompt = text
                };
            }

            string scriptName = ToPascalCase(resolvedName) + "Game";
            string scriptPath = "Assets/Scripts/" + scriptName + ".cs";
            string scriptContent = BuildScript(scriptName, resolvedName, text, genre);
            if (!ScriptStorage.SaveScript(projectRoot, scriptPath, scriptContent, out string scriptError))
            {
                return new GameScaffoldResult
                {
                    Error = "Scene was saved but the starter script could not be written: " + scriptError,
                    SceneName = resolvedName,
                    Genre = ToGenreId(genre),
                    ScenePath = ToProjectRelativePath(projectRoot, location),
                    Prompt = text,
                    Scene = scene
                };
            }

            return new GameScaffoldResult
            {
                Success = true,
                SceneName = resolvedName,
                Genre = ToGenreId(genre),
                ScenePath = ToProjectRelativePath(projectRoot, location),
                ScriptPath = scriptPath,
                ObjectCount = scene.Objects.Count,
                Summary = "Created " + resolvedName + " (" + ToGenreId(genre) + ") with " +
                          scene.Objects.Count.ToString(CultureInfo.InvariantCulture) + " objects, " +
                          scene.Joints.Count.ToString(CultureInfo.InvariantCulture) + " joints and a starter script at " +
                          scriptPath + ".",
                Prompt = text,
                Scene = scene
            };
        }

        /// <summary>Infers the closest game genre from natural-language keywords.</summary>
        public static GamePromptGenre DetectGenre(string prompt)
        {
            string text = (prompt ?? string.Empty).ToLowerInvariant();
            if (ContainsAny(text, "pong", "tennis", "paddle"))
            {
                return GamePromptGenre.Pong;
            }

            if (ContainsAny(text, "platformer", "platform", "jump", "mario", "king"))
            {
                return GamePromptGenre.Platformer;
            }

            if (ContainsAny(text, "runner", "endless", "dino", "flappy", "obstacle run"))
            {
                return GamePromptGenre.Runner;
            }

            if (ContainsAny(text, "shooter", "shoot", "asteroid", "arena", "survivor", "wave", "space", "ruin", "inefable", "bullet"))
            {
                return GamePromptGenre.ArenaShooter;
            }

            return GamePromptGenre.TopDown;
        }

        /// <summary>Builds a complete scene document for the requested name, prompt and genre.</summary>
        public static SceneDocument BuildScene(string sceneName, string prompt, GamePromptGenre genre)
        {
            string name = string.IsNullOrWhiteSpace(sceneName) ? "Prompt Game" : sceneName.Trim();
            SceneDocument scene = new SceneDocument
            {
                Name = name,
                WorldSize = new Vector2F(1280f, 720f),
                BackgroundColor = GetBackground(genre),
                Gravity = genre == GamePromptGenre.Platformer || genre == GamePromptGenre.Runner ? 980f : 0f,
                NextJointId = 1,
                NextAnimationClipId = 1,
                NextAudioClipId = 4,
                AudioListenerPosition = new Vector2F(640f, 360f)
            };
            scene.AudioClips.Add(new SceneAudioClip
            {
                Id = 1,
                Name = "Jump",
                Resource = "Audio/Engine_jump.wav",
                Loop = false,
                BaseVolume = 0.75f,
                Priority = 2
            });
            scene.AudioClips.Add(new SceneAudioClip
            {
                Id = 2,
                Name = "Collect",
                Resource = "Audio/Engine_coin.wav",
                Loop = false,
                BaseVolume = 0.9f,
                Priority = 3
            });
            scene.AudioClips.Add(new SceneAudioClip
            {
                Id = 3,
                Name = "Loop",
                Resource = "Audio/Engine_loop.wav",
                Loop = true,
                BaseVolume = 0.4f,
                MaxInstances = 1,
                Priority = 1
            });

            int nextId = 1;
            SceneObject Add(string objectName, SceneShapeKind shape, float x, float y, float width, float height)
            {
                SceneObject obj = new SceneObject
                {
                    Id = nextId++,
                    Name = objectName,
                    Shape = shape,
                    Position = new Vector2F(x, y),
                    Size = new Vector2F(width, height),
                    Order = 1
                };
                scene.Objects.Add(obj);
                return obj;
            }

            SceneObject player = Add("Player", SceneShapeKind.Rectangle, 200f, 560f, 44f, 60f);
            player.Color = new Vector4F(0.25f, 0.62f, 0.95f, 1f);
            player.CornerRadius = 6f;
            player.PhysicsEnabled = true;
            player.FixedRotation = true;
            player.Restitution = 0.1f;
            player.Friction = 0.4f;
            player.GravityScale = scene.Gravity > 0f ? 1f : 0f;
            player.Tag = "Player";
            player.AudioClipId = 1;
            player.AudioEnabled = true;
            player.AudioPlayOnStart = false;
            player.Behaviors.Add(new SceneBehavior
            {
                Name = "Player Controller",
                Kind = SceneBehaviorKind.PlayerController,
                Speed = genre == GamePromptGenre.Pong ? 520f : 270f,
                JumpSpeed = scene.Gravity > 0f ? 520f : 0f,
                Actions = new List<SceneAction>
                {
                    new SceneAction {Kind = SceneActionKind.PlayAudio, ClipId = 1}
                }
            });

            switch (genre)
            {
                case GamePromptGenre.Platformer:
                    BuildPlatformer(scene, Add, player, nextId);
                    break;
                case GamePromptGenre.Runner:
                    BuildRunner(scene, Add, player, nextId);
                    break;
                case GamePromptGenre.ArenaShooter:
                    BuildArena(scene, Add, player, nextId);
                    break;
                case GamePromptGenre.Pong:
                    BuildPong(scene, Add, player, nextId);
                    break;
                default:
                    BuildTopDown(scene, Add, player, nextId);
                    break;
            }

            // The counter local function increments only inside Add; advance it for every generated object.
            nextId = 1;
            for (int i = 0; i < scene.Objects.Count; i++)
            {
                if (scene.Objects[i].Id >= nextId)
                {
                    nextId = scene.Objects[i].Id + 1;
                }
            }

            scene.NextId = nextId;
            scene.Camera = new SceneCamera2D
            {
                Enabled = true,
                Position = new Vector2F(640f, 360f),
                Zoom = 0.72f,
                FollowObjectId = player.Id,
                Smoothing = 4f,
                ClampToWorld = true
            };

            SceneObject title = Add("Title", SceneShapeKind.Text, 640f, 64f, 640f, 52f);
            title.Text = name;
            title.FontSize = 34f;
            title.Color = new Vector4F(0.95f, 0.88f, 0.68f, 1f);
            title.Order = 10;

            SceneObject hint = Add("How To Play", SceneShapeKind.Text, 640f, 116f, 900f, 36f);
            hint.Text = GetHint(genre);
            hint.FontSize = 18f;
            hint.Color = new Vector4F(0.78f, 0.83f, 0.92f, 1f);
            hint.Order = 10;

            for (int i = 0; i < scene.Objects.Count; i++)
            {
                scene.Objects[i].RefreshDefaultComponents();
            }

            return scene;
        }

        private static void BuildPlatformer(SceneDocument scene, Func<string, SceneShapeKind, float, float, float, float, SceneObject> add,
            SceneObject player, int nextId)
        {
            SceneObject ground = add("Ground", SceneShapeKind.Rectangle, 640f, 690f, 1280f, 60f);
            ground.Color = new Vector4F(0.18f, 0.36f, 0.24f, 1f);
            ground.PhysicsEnabled = true;
            ground.Static = true;
            ground.Tag = "Ground";

            float[] platformX = {420f, 760f, 1080f};
            float[] platformY = {520f, 410f, 300f};
            for (int i = 0; i < platformX.Length; i++)
            {
                SceneObject platform = add("Platform " + (i + 1), SceneShapeKind.Rectangle, platformX[i], platformY[i], 220f, 24f);
                platform.Color = new Vector4F(0.78f, 0.72f, 0.55f, 1f);
                platform.PhysicsEnabled = true;
                platform.Static = true;
                platform.CornerRadius = 5f;
                platform.Tag = "Ground";
            }

            AddCollectibles(scene, add, player, new[]
            {
                new Vector2F(420f, 470f), new Vector2F(760f, 360f), new Vector2F(900f, 660f),
                new Vector2F(1080f, 250f), new Vector2F(300f, 660f)
            });
            AddPatrolEnemy(add, 640f, 635f, 150f, 95f);
            AddPatrolEnemy(add, 960f, 635f, 120f, 110f);
            AddHazard(add, 520f, 635f, 54f, 50f);
            AddHazard(add, 1180f, 650f, 60f, 60f);
            AddGoal(scene, add, player, 1170f, 585f, 150f, 120f);
            player.Position = new Vector2F(140f, 550f);
        }

        private static void BuildRunner(SceneDocument scene, Func<string, SceneShapeKind, float, float, float, float, SceneObject> add,
            SceneObject player, int nextId)
        {
            SceneObject ground = add("Ground", SceneShapeKind.Rectangle, 2200f, 690f, 4400f, 60f);
            ground.Color = new Vector4F(0.22f, 0.26f, 0.32f, 1f);
            ground.PhysicsEnabled = true;
            ground.Static = true;
            ground.Tag = "Ground";
            scene.WorldSize = new Vector2F(1600f, 720f);
            player.Position = new Vector2F(260f, 540f);
            player.Behaviors[0].Speed = 320f;
            for (int i = 0; i < 3; i++)
            {
                SceneObject hazard = add("Runner Hazard " + (i + 1), SceneShapeKind.Triangle, 520f + i * 280f, 636f, 56f, 58f);
                hazard.Color = new Vector4F(0.92f, 0.30f, 0.34f, 1f);
                hazard.PhysicsEnabled = true;
                hazard.Static = true;
                hazard.Tag = "Hazard";
            }

            for (int i = 0; i < 3; i++)
            {
                SceneObject coin = add("Runner Coin " + (i + 1), SceneShapeKind.Circle, 430f + i * 260f, 430f, 34f, 34f);
                ConfigureCollectible(coin, player.Id);
            }

            SceneObject patrol = add("Runner Drone", SceneShapeKind.Circle, 760f, 320f, 40f, 40f);
            patrol.Color = new Vector4F(0.92f, 0.42f, 0.72f, 1f);
            patrol.PhysicsEnabled = false;
            patrol.Behaviors.Add(new SceneBehavior
            {
                Name = "Drone Patrol",
                Kind = SceneBehaviorKind.Patrol,
                Speed = 130f,
                Range = 180f
            });
            AddGoal(scene, add, player, 1380f, 570f, 140f, 140f);
        }

        private static void BuildArena(SceneDocument scene, Func<string, SceneShapeKind, float, float, float, float, SceneObject> add,
            SceneObject player, int nextId)
        {
            AddBorderWalls(add);
            player.Position = new Vector2F(640f, 390f);
            player.Behaviors[0].Speed = 300f;
            player.Behaviors[0].Actions.Clear();
            player.Behaviors[0].Actions.Add(new SceneAction {Kind = SceneActionKind.PlayAudio, ClipId = 1});

            for (int i = 0; i < 4; i++)
            {
                float x = 240f + (i % 2) * 800f;
                float y = 220f + (i / 2) * 360f;
                SceneObject enemy = add("Arena Enemy " + (i + 1), SceneShapeKind.Polygon, x, y, 42f, 42f);
                enemy.PolygonSides = 5;
                enemy.Color = new Vector4F(0.92f, 0.36f, 0.42f, 1f);
                enemy.PhysicsEnabled = false;
                enemy.Tag = "Enemy";
                enemy.Behaviors.Add(new SceneBehavior
                {
                    Name = "Enemy Chase",
                    Kind = SceneBehaviorKind.FollowTarget,
                    TargetObjectId = player.Id,
                    Speed = 85f + i * 12f
                });
            }

            AddCollectibles(scene, add, player, new[]
            {
                new Vector2F(400f, 260f), new Vector2F(880f, 260f),
                new Vector2F(400f, 540f), new Vector2F(880f, 540f)
            });
            AddGoal(scene, add, player, 1080f, 390f, 150f, 170f);
        }

        private static void BuildPong(SceneDocument scene, Func<string, SceneShapeKind, float, float, float, float, SceneObject> add,
            SceneObject player, int nextId)
        {
            AddBorderWalls(add);
            player.Position = new Vector2F(120f, 390f);
            player.Size = new Vector2F(26f, 120f);
            player.Behaviors[0].Speed = 520f;
            player.Behaviors[0].Actions.Clear();

            SceneObject rival = add("Rival Paddle", SceneShapeKind.Rectangle, 1160f, 390f, 26f, 120f);
            rival.Color = new Vector4F(0.92f, 0.42f, 0.42f, 1f);
            rival.PhysicsEnabled = true;
            rival.Static = true;
            rival.Tag = "Enemy";
            rival.Behaviors.Add(new SceneBehavior
            {
                Name = "Rival Oscillator",
                Kind = SceneBehaviorKind.Oscillator,
                Range = 180f,
                Frequency = 0.45f
            });

            SceneObject ball = add("Ball", SceneShapeKind.Circle, 640f, 390f, 30f, 30f);
            ball.Color = new Vector4F(0.98f, 0.98f, 0.85f, 1f);
            ball.PhysicsEnabled = false;
            ball.Behaviors.Add(new SceneBehavior
            {
                Name = "Ball Drift",
                Kind = SceneBehaviorKind.Oscillator,
                Range = 260f,
                Frequency = 0.7f
            });

            SceneObject coin = add("Bonus Star", SceneShapeKind.Circle, 640f, 210f, 32f, 32f);
            ConfigureCollectible(coin, player.Id);
            AddGoal(scene, add, player, 1040f, 390f, 100f, 280f);
        }

        private static void BuildTopDown(SceneDocument scene, Func<string, SceneShapeKind, float, float, float, float, SceneObject> add,
            SceneObject player, int nextId)
        {
            AddBorderWalls(add);
            player.Position = new Vector2F(180f, 390f);
            player.Behaviors[0].Speed = 260f;
            player.Behaviors[0].Actions.Clear();

            for (int i = 0; i < 3; i++)
            {
                SceneObject pillar = add("Pillar " + (i + 1), SceneShapeKind.Circle, 430f + i * 220f, 480f, 74f, 74f);
                pillar.Color = new Vector4F(0.45f, 0.50f, 0.58f, 1f);
                pillar.PhysicsEnabled = true;
                pillar.Static = true;
                pillar.Tag = "Obstacle";
            }

            AddCollectibles(scene, add, player, new[]
            {
                new Vector2F(360f, 260f), new Vector2F(620f, 230f),
                new Vector2F(880f, 260f), new Vector2F(620f, 590f)
            });
            AddPatrolEnemy(add, 720f, 350f, 150f, 95f);
            AddPatrolEnemy(add, 980f, 430f, 120f, 110f);
            AddGoal(scene, add, player, 1140f, 390f, 150f, 200f);
        }

        private static void AddBorderWalls(Func<string, SceneShapeKind, float, float, float, float, SceneObject> add)
        {
            Func<string, SceneShapeKind, float, float, float, float, SceneObject> addWall = add;
            SceneObject[] walls =
            {
                addWall("Top Wall", SceneShapeKind.Rectangle, 640f, 24f, 1280f, 48f),
                addWall("Bottom Wall", SceneShapeKind.Rectangle, 640f, 696f, 1280f, 48f),
                addWall("Left Wall", SceneShapeKind.Rectangle, 24f, 360f, 48f, 720f),
                addWall("Right Wall", SceneShapeKind.Rectangle, 1256f, 360f, 48f, 720f)
            };
            for (int i = 0; i < walls.Length; i++)
            {
                walls[i].Color = new Vector4F(0.20f, 0.24f, 0.30f, 1f);
                walls[i].PhysicsEnabled = true;
                walls[i].Static = true;
                walls[i].Tag = "Wall";
            }
        }

        private static void AddCollectibles(SceneDocument scene, Func<string, SceneShapeKind, float, float, float, float, SceneObject> add,
            SceneObject player, Vector2F[] positions)
        {
            for (int i = 0; i < positions.Length; i++)
            {
                SceneObject coin = add("Coin " + (i + 1), SceneShapeKind.Circle, positions[i].X, positions[i].Y, 32f, 32f);
                ConfigureCollectible(coin, player.Id);
            }
        }

        private static void ConfigureCollectible(SceneObject coin, int playerId)
        {
            coin.Color = new Vector4F(0.98f, 0.78f, 0.22f, 1f);
            coin.PhysicsEnabled = true;
            coin.Static = true;
            coin.IsTrigger = true;
            coin.Tag = "Collectible";
            coin.AudioClipId = 2;
            coin.AudioEnabled = true;
            coin.AudioSpatial = true;
            coin.AudioPlayOnStart = false;
            coin.Behaviors.Add(new SceneBehavior
            {
                Name = "Collect",
                Kind = SceneBehaviorKind.TriggerActions,
                TargetObjectId = playerId,
                Actions = new List<SceneAction>
                {
                    new SceneAction {Kind = SceneActionKind.PlayAudio, ClipId = 2},
                    new SceneAction {Kind = SceneActionKind.Destroy, TargetObjectId = 0}
                }
            });
        }

        private static void AddPatrolEnemy(Func<string, SceneShapeKind, float, float, float, float, SceneObject> add,
            float x, float y, float range, float speed)
        {
            SceneObject enemy = add("Patrol Enemy", SceneShapeKind.Circle, x, y, 40f, 40f);
            enemy.Color = new Vector4F(0.92f, 0.36f, 0.42f, 1f);
            enemy.PhysicsEnabled = false;
            enemy.Tag = "Enemy";
            enemy.Behaviors.Add(new SceneBehavior
            {
                Name = "Enemy Patrol",
                Kind = SceneBehaviorKind.Patrol,
                Range = range,
                Speed = speed
            });
        }

        private static void AddHazard(Func<string, SceneShapeKind, float, float, float, float, SceneObject> add,
            float x, float y, float width, float height)
        {
            SceneObject hazard = add("Spikes", SceneShapeKind.Triangle, x, y, width, height);
            hazard.Color = new Vector4F(0.92f, 0.28f, 0.32f, 1f);
            hazard.PhysicsEnabled = true;
            hazard.Static = true;
            hazard.Tag = "Hazard";
        }

        private static void AddGoal(SceneDocument scene, Func<string, SceneShapeKind, float, float, float, float, SceneObject> add,
            SceneObject player, float x, float y, float width, float height)
        {
            SceneObject goal = add("Goal", SceneShapeKind.Rectangle, x, y, width, height);
            goal.Color = new Vector4F(0.25f, 0.90f, 0.55f, 0.45f);
            goal.PhysicsEnabled = true;
            goal.Static = true;
            goal.IsTrigger = true;
            goal.Tag = "Goal";
            goal.Behaviors.Add(new SceneBehavior
            {
                Name = "Goal Reached",
                Kind = SceneBehaviorKind.TriggerActions,
                TargetObjectId = player.Id,
                Actions = new List<SceneAction>
                {
                    new SceneAction {Kind = SceneActionKind.PlayAudio, ClipId = 2}
                }
            });
        }

        private static Vector4F GetBackground(GamePromptGenre genre)
        {
            switch (genre)
            {
                case GamePromptGenre.Platformer:
                    return new Vector4F(0.10f, 0.16f, 0.24f, 1f);
                case GamePromptGenre.Runner:
                    return new Vector4F(0.18f, 0.13f, 0.22f, 1f);
                case GamePromptGenre.ArenaShooter:
                    return new Vector4F(0.07f, 0.09f, 0.14f, 1f);
                case GamePromptGenre.Pong:
                    return new Vector4F(0.05f, 0.07f, 0.08f, 1f);
                default:
                    return new Vector4F(0.08f, 0.12f, 0.14f, 1f);
            }
        }

        private static string GetHint(GamePromptGenre genre)
        {
            switch (genre)
            {
                case GamePromptGenre.Platformer:
                    return "Move: A/D or Arrows   Jump: Space   Collect coins and reach the green goal";
                case GamePromptGenre.Runner:
                    return "Move: A/D or Arrows   Jump: Space   Avoid hazards and reach the goal";
                case GamePromptGenre.ArenaShooter:
                    return "Move: WASD or Arrows   Avoid chasing enemies, collect stars and reach the goal";
                case GamePromptGenre.Pong:
                    return "Move paddle: W/S or Up/Down   Hit the ball past the rival paddle";
                default:
                    return "Move: WASD or Arrows   Collect stars, avoid enemies and reach the goal";
            }
        }

        private static string ResolveSceneName(string requestedName, string prompt)
        {
            string candidate = (requestedName ?? string.Empty).Trim();
            if (candidate.Length == 0)
            {
                string[] words = prompt.Split(new[] {' ', '\t', '\r', '\n', ',', '.', ';', ':', '!', '?'},
                    StringSplitOptions.RemoveEmptyEntries);
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < words.Length && i < 3; i++)
                {
                    string word = words[i].Trim();
                    if (word.Length == 0)
                    {
                        continue;
                    }

                    builder.Append(char.ToUpperInvariant(word[0]));
                    if (word.Length > 1)
                    {
                        builder.Append(word.Substring(1).ToLowerInvariant());
                    }

                    builder.Append(' ');
                }

                candidate = builder.ToString().Trim();
            }

            return candidate.Length == 0 ? "Prompt Game" : candidate;
        }

        private static string ToPascalCase(string value)
        {
            StringBuilder builder = new StringBuilder();
            bool upperNext = true;
            for (int i = 0; i < (value ?? string.Empty).Length; i++)
            {
                char c = value[i];
                if (!char.IsLetterOrDigit(c))
                {
                    upperNext = true;
                    continue;
                }

                builder.Append(upperNext ? char.ToUpperInvariant(c) : c);
                upperNext = false;
            }

            string result = builder.ToString();
            if (result.Length == 0)
            {
                return "PromptGame";
            }

            if (char.IsDigit(result[0]))
            {
                result = "Game" + result;
            }

            return result;
        }

        private static string ToGenreId(GamePromptGenre genre)
        {
            switch (genre)
            {
                case GamePromptGenre.Platformer:
                    return "platformer";
                case GamePromptGenre.Runner:
                    return "runner";
                case GamePromptGenre.ArenaShooter:
                    return "arena-shooter";
                case GamePromptGenre.Pong:
                    return "pong";
                default:
                    return "top-down";
            }
        }

        private static string ToProjectRelativePath(string projectRoot, string location)
        {
            if (string.IsNullOrEmpty(location))
            {
                return string.Empty;
            }

            try
            {
                string root = System.IO.Path.GetFullPath(projectRoot ?? string.Empty);
                string full = System.IO.Path.GetFullPath(location);
                if (full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                {
                    return System.IO.Path.GetRelativePath(root, full).Replace('\\', '/');
                }
            }
            catch
            {
                // Fall back to the raw location.
            }

            return location.Replace('\\', '/');
        }

        private static string BuildScript(string className, string sceneName, string prompt, GamePromptGenre genre)
        {
            string title = EscapeString(sceneName);
            string genreId = ToGenreId(genre);
            string summary = EscapeString(prompt.Length > 300 ? prompt.Substring(0, 300) : prompt);
            string target = genre == GamePromptGenre.Platformer ? "5" : "4";
            return "using System;\n\n" +
                   "namespace Alis.GeneratedGames\n{\n" +
                   "    /// <summary>\n" +
                   "    ///     Starter gameplay rules for scene '" + EscapeXml(sceneName) + "'. Prompt: " + EscapeXml(summary) + "\n" +
                   "    /// </summary>\n" +
                   "    public sealed class " + className + "\n" +
                   "    {\n" +
                   "        /// <summary>Display title for the generated game.</summary>\n" +
                   "        public const string Title = \"" + title + "\";\n\n" +
                   "        /// <summary>Genre inferred from the prompt.</summary>\n" +
                   "        public const string Genre = \"" + genreId + "\";\n\n" +
                   "        /// <summary>Target collectible score required to win.</summary>\n" +
                   "        public const int TargetScore = " + target + ";\n\n" +
                   "        /// <summary>Starting player lives.</summary>\n" +
                   "        public const int StartingLives = 3;\n\n" +
                   "        /// <summary>Gets the current player score.</summary>\n" +
                   "        public int Score { get; private set; }\n\n" +
                   "        /// <summary>Gets the remaining player lives.</summary>\n" +
                   "        public int Lives { get; private set; } = StartingLives;\n\n" +
                   "        /// <summary>Gets whether the win target has been reached.</summary>\n" +
                   "        public bool IsVictory => Score >= TargetScore;\n\n" +
                   "        /// <summary>Adds score and returns whether the game is won.</summary>\n" +
                   "        public bool AddScore(int amount)\n        {\n" +
                   "            if (amount > 0)\n            {\n                Score += amount;\n            }\n\n" +
                   "            return IsVictory;\n        }\n\n" +
                   "        /// <summary>Removes one life and returns whether the game is over.</summary>\n" +
                   "        public bool LoseLife()\n        {\n" +
                   "            if (Lives > 0)\n            {\n                Lives--;\n            }\n\n" +
                   "            return Lives <= 0;\n        }\n\n" +
                   "        /// <summary>Resets score and lives for a new run.</summary>\n" +
                   "        public void Reset()\n        {\n            Score = 0;\n            Lives = StartingLives;\n        }\n\n" +
                   "        /// <summary>Returns a compact status string.</summary>\n" +
                   "        public string Describe() => $\"{Title} ({Genre}) score {Score}/{TargetScore}, lives {Lives}\";\n" +
                   "    }\n}\n";
        }

        private static string EscapeString(string value)
        {
            return (value ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", " ").Replace("\n", " ");
        }

        private static string EscapeXml(string value)
        {
            return (value ?? string.Empty).Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")
                .Replace("\r", " ").Replace("\n", " ");
        }

        private static bool ContainsAny(string text, params string[] terms)
        {
            for (int i = 0; i < terms.Length; i++)
            {
                if (text.IndexOf(terms[i], StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
#endif
