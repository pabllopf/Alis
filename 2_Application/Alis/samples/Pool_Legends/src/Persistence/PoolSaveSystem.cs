// --------------------------------------------------------------------------
//  File:PoolSaveSystem.cs
//  Alis: POOL LEGENDS - versioned match slots, profile, settings, scenarios and reflection-free source-generated JSON
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace Alis.Sample.PoolLegends
{
    /// <summary>
    /// The pool ball snapshot class
    /// </summary>
    public sealed class PoolBallSnapshot
    {
        /// <summary>
        /// The id
        /// </summary>
        public int Id;
        /// <summary>
        /// The kind
        /// </summary>
        public BallKind Kind;
        /// <summary>
        /// The active
        /// </summary>
        public bool Active;
        /// <summary>
        /// The pocketed
        /// </summary>
        public bool Pocketed;
        /// <summary>
        /// The vy
        /// </summary>
        public float X, Y, VX, VY;
        /// <summary>
        /// The radius
        /// </summary>
        public float Radius;
        /// <summary>
        /// The mass
        /// </summary>
        public float Mass;
        /// <summary>
        /// The restitution
        /// </summary>
        public float Restitution;
        /// <summary>
        /// The friction
        /// </summary>
        public float Friction;
        /// <summary>
        /// The state
        /// </summary>
        public BallMotionState State;
        /// <summary>
        /// The masse
        /// </summary>
        public float SideSpin, TopSpin, SpinTime, Masse;
        /// <summary>
        /// The angular velocity
        /// </summary>
        public float Rotation, AngularVelocity;
        /// <summary>
        /// The capture progress
        /// </summary>
        public float CaptureProgress;
        /// <summary>
        /// The pocket from
        /// </summary>
        public float PocketX, PocketY, PocketFromX, PocketFromY;
        /// <summary>
        /// The pocket index
        /// </summary>
        public int PocketIndex = -1;
    }

    /// <summary>
    /// The pool match snapshot class
    /// </summary>
    public sealed class PoolMatchSnapshot
    {
        /// <summary>
        /// The version
        /// </summary>
        public int Version = PoolConstants.Version;
        /// <summary>
        /// The empty
        /// </summary>
        public string SavedAt = string.Empty;
        /// <summary>
        /// The match setup
        /// </summary>
        public MatchSetup Setup = new MatchSetup();
        /// <summary>
        /// The match state
        /// </summary>
        public MatchState Match = new MatchState();
        /// <summary>
        /// The pool ball snapshot
        /// </summary>
        public List<PoolBallSnapshot> Balls = new List<PoolBallSnapshot>();
        /// <summary>
        /// The elapsed seconds
        /// </summary>
        public float ElapsedSeconds;
        /// <summary>
        /// The cue anim time
        /// </summary>
        public float CueAnimTime;
        /// <summary>
        /// The empty
        /// </summary>
        public string ActiveModeDetail = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string TrainingExerciseId = string.Empty;
        /// <summary>
        /// The training attempts used
        /// </summary>
        public int TrainingAttemptsUsed;
        /// <summary>
        /// The training shots used
        /// </summary>
        public int TrainingShotsUsed;
        /// <summary>
        /// The training score
        /// </summary>
        public int TrainingScore;
        /// <summary>
        /// The training completed
        /// </summary>
        public bool TrainingCompleted;
        /// <summary>
        /// The training failed
        /// </summary>
        public bool TrainingFailed;
        /// <summary>
        /// The empty
        /// </summary>
        public string ChallengeId = string.Empty;
        /// <summary>
        /// The challenge attempts used
        /// </summary>
        public int ChallengeAttemptsUsed;
        /// <summary>
        /// The challenge shots used
        /// </summary>
        public int ChallengeShotsUsed;
        /// <summary>
        /// The challenge score
        /// </summary>
        public int ChallengeScore;
        /// <summary>
        /// The challenge completed
        /// </summary>
        public bool ChallengeCompleted;
        /// <summary>
        /// The challenge failed
        /// </summary>
        public bool ChallengeFailed;
    }

    /// <summary>
    /// The pool slot info class
    /// </summary>
    public sealed class PoolSlotInfo
    {
        /// <summary>
        /// The slot
        /// </summary>
        public int Slot;
        /// <summary>
        /// The exists
        /// </summary>
        public bool Exists;
        /// <summary>
        /// The empty
        /// </summary>
        public string Player1 = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Player2 = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Mode = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Rules = string.Empty;
        /// <summary>
        /// The day shot
        /// </summary>
        public int DayShot;
        /// <summary>
        /// The elapsed seconds
        /// </summary>
        public float ElapsedSeconds;
        /// <summary>
        /// The current player
        /// </summary>
        public int CurrentPlayer;
        /// <summary>
        /// The game over
        /// </summary>
        public bool GameOver;
        /// <summary>
        /// The empty
        /// </summary>
        public string SavedAt = string.Empty;
    }

    /// <summary>
    /// The pool save system class
    /// </summary>
    public static class PoolSaveSystem
    {
        /// <summary>
        /// The options
        /// </summary>
        public static readonly JsonSerializerOptions JsonOptions = PoolJsonContext.Default.Options;
        /// <summary>
        /// The slot count
        /// </summary>
        public const int SlotCount = 3;

        /// <summary>
        /// Gets the default directory
        /// </summary>
        /// <returns>The string</returns>
        public static string GetDefaultDirectory()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Path.GetTempPath();
            return Path.Combine(root, "Alis", "PoolLegends");
        }

        /// <summary>
        /// Dirs the directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The string</returns>
        private static string Dir(string directory) => string.IsNullOrWhiteSpace(directory) ? GetDefaultDirectory() : directory;
        /// <summary>
        /// Slots the path using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="slot">The slot</param>
        /// <returns>The string</returns>
        public static string SlotPath(string directory, int slot) => Path.Combine(Dir(directory), "match" + Math.Max(1, Math.Min(SlotCount, slot)) + ".plsave");
        /// <summary>
        /// Autoes the save path using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The string</returns>
        public static string AutoSavePath(string directory) => Path.Combine(Dir(directory), "autosave.plsave");
        /// <summary>
        /// Profiles the path using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The string</returns>
        public static string ProfilePath(string directory) => Path.Combine(Dir(directory), "profile.json");
        /// <summary>
        /// Settingses the path using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The string</returns>
        public static string SettingsPath(string directory) => Path.Combine(Dir(directory), "settings.json");
        /// <summary>
        /// Scenarioes the directory using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The string</returns>
        public static string ScenarioDirectory(string directory) => Path.Combine(Dir(directory), "scenarios");

        /// <summary>
        /// Writes the wrapped using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="header">The header</param>
        /// <param name="json">The json</param>
        /// <param name="end">The end</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        private static bool WriteWrapped(string path, string header, string json, string end, out string error)
        {
            error = string.Empty;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                StringBuilder sb = new StringBuilder(json.Length + 96);
                sb.AppendLine(header).AppendLine(json).AppendLine(end);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch (Exception ex) { error = "Save failed: " + ex.Message; return false; }
        }

        /// <summary>
        /// Reads the wrapped using the specified path
        /// </summary>
        /// <param name="path">The path</param>
        /// <param name="header">The header</param>
        /// <param name="end">The end</param>
        /// <param name="error">The error</param>
        /// <returns>The string</returns>
        private static string ReadWrapped(string path, string header, string end, out string error)
        {
            error = string.Empty;
            if (!File.Exists(path)) { error = "Save file not found."; return null; }
            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length < 3 || lines[0].Trim().Trim('\uFEFF') != header || lines[lines.Length - 1].Trim() != end)
                { error = "Save file is corrupted or truncated."; return null; }
                string payload = lines[1].Trim();
                if (payload.Length == 0) { error = "Save payload is empty."; return null; }
                return payload;
            }
            catch (Exception ex) { error = "Load failed: " + ex.Message; return null; }
        }

        /// <summary>
        /// Saves the match using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="slot">The slot</param>
        /// <param name="snapshot">The snapshot</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool SaveMatch(string directory, int slot, PoolMatchSnapshot snapshot, out string error)
        {
            if (snapshot == null) { error = "No match snapshot to save."; return false; }
            snapshot.Version = PoolConstants.Version; snapshot.SavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            string json = JsonSerializer.Serialize(snapshot, PoolJsonContext.Default.PoolMatchSnapshot);
            return WriteWrapped(SlotPath(directory, slot), PoolConstants.SaveHeader, json, PoolConstants.SaveEnd, out error);
        }

        /// <summary>
        /// Saves the auto match using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="snapshot">The snapshot</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool SaveAutoMatch(string directory, PoolMatchSnapshot snapshot, out string error)
        {
            if (snapshot == null) { error = "No match snapshot to save."; return false; }
            snapshot.Version = PoolConstants.Version; snapshot.SavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            string json = JsonSerializer.Serialize(snapshot, PoolJsonContext.Default.PoolMatchSnapshot);
            return WriteWrapped(AutoSavePath(directory), PoolConstants.SaveHeader, json, PoolConstants.SaveEnd, out error);
        }

        /// <summary>
        /// Loads the match using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="slot">The slot</param>
        /// <param name="error">The error</param>
        /// <returns>The pool match snapshot</returns>
        public static PoolMatchSnapshot LoadMatch(string directory, int slot, out string error)
        {
            string payload = ReadWrapped(SlotPath(directory, slot), PoolConstants.SaveHeader, PoolConstants.SaveEnd, out error);
            if (payload == null) return null;
            try
            {
                PoolMatchSnapshot s = JsonSerializer.Deserialize(payload, PoolJsonContext.Default.PoolMatchSnapshot);
                if (s == null) { error = "Save data could not be read."; return null; }
                if (s.Version != PoolConstants.Version) error = "Unsupported save version " + s.Version + ".";
                s.Setup = s.Setup ?? new MatchSetup(); s.Match = s.Match ?? new MatchState(); s.Balls = s.Balls ?? new List<PoolBallSnapshot>();
                return s;
            }
            catch (Exception ex) { error = "Load failed: " + ex.Message; return null; }
        }

        /// <summary>
        /// Loads the auto match using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="error">The error</param>
        /// <returns>The pool match snapshot</returns>
        public static PoolMatchSnapshot LoadAutoMatch(string directory, out string error)
        {
            string payload = ReadWrapped(AutoSavePath(directory), PoolConstants.SaveHeader, PoolConstants.SaveEnd, out error);
            if (payload == null) return null;
            try
            {
                PoolMatchSnapshot s = JsonSerializer.Deserialize(payload, PoolJsonContext.Default.PoolMatchSnapshot);
                if (s == null) { error = "Autosave data could not be read."; return null; }
                s.Setup = s.Setup ?? new MatchSetup(); s.Match = s.Match ?? new MatchState(); s.Balls = s.Balls ?? new List<PoolBallSnapshot>();
                return s;
            }
            catch (Exception ex) { error = "Autosave load failed: " + ex.Message; return null; }
        }

        /// <summary>
        /// Lists the slots using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The list</returns>
        public static PoolSlotInfo[] ListSlots(string directory)
        {
            PoolSlotInfo[] list = new PoolSlotInfo[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                PoolSlotInfo info = new PoolSlotInfo { Slot = i + 1 };
                string path = SlotPath(directory, i + 1);
                if (File.Exists(path))
                {
                    PoolMatchSnapshot s = LoadMatch(directory, i + 1, out _);
                    if (s != null && s.Setup != null && s.Match != null)
                    {
                        info.Exists = true; info.Player1 = s.Setup.Player1Name; info.Player2 = s.Setup.Player2Name;
                        info.Mode = PoolNames.ModeName(s.Setup.Mode); info.Rules = PoolNames.RulesName(s.Setup.Rules); info.DayShot = s.Match.ShotNumber;
                        info.ElapsedSeconds = s.ElapsedSeconds; info.CurrentPlayer = s.Match.CurrentPlayerIndex; info.GameOver = s.Match.GameOver;
                        info.SavedAt = string.IsNullOrEmpty(s.SavedAt) ? File.GetLastWriteTime(path).ToString("yyyy-MM-dd HH:mm") : s.SavedAt;
                    }
                }
                list[i] = info;
            }
            return list;
        }

        /// <summary>
        /// Saves the profile using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="profile">The profile</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool SaveProfile(string directory, PoolProfile profile, out string error)
        {
            try
            {
                if (profile == null) profile = new PoolProfile();
                profile.EnsureDefaults();
                string json = JsonSerializer.Serialize(profile, PoolJsonContext.Default.PoolProfile);
                return WriteWrapped(ProfilePath(directory), PoolConstants.ProfileHeader, json, PoolConstants.SaveEnd, out error);
            }
            catch (Exception ex) { error = "Profile save failed: " + ex.Message; return false; }
        }

        /// <summary>
        /// Loads the profile using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="error">The error</param>
        /// <returns>The pool profile</returns>
        public static PoolProfile LoadProfile(string directory, out string error)
        {
            string payload = ReadWrapped(ProfilePath(directory), PoolConstants.ProfileHeader, PoolConstants.SaveEnd, out error);
            if (payload == null)
            {
                if (error == "Save file not found.") error = string.Empty;
                PoolProfile fresh = new PoolProfile(); fresh.EnsureDefaults(); return fresh;
            }
            try
            {
                PoolProfile p = JsonSerializer.Deserialize(payload, PoolJsonContext.Default.PoolProfile);
                if (p == null) p = new PoolProfile();
                p.EnsureDefaults();
                if (p.Version != PoolConstants.Version) error = "Unsupported profile version " + p.Version + ".";
                return p;
            }
            catch (Exception ex) { error = "Profile load failed: " + ex.Message; PoolProfile fresh = new PoolProfile(); fresh.EnsureDefaults(); return fresh; }
        }

        /// <summary>
        /// Saves the settings using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="settings">The settings</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool SaveSettings(string directory, PoolSettings settings, out string error)
        {
            error = string.Empty;
            try
            {
                if (settings == null) settings = new PoolSettings();
                settings.Sanitize();
                Directory.CreateDirectory(Dir(directory));
                string path = SettingsPath(directory);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(settings, PoolJsonContext.Default.PoolSettings), new UTF8Encoding(false));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch (Exception ex) { error = "Settings save failed: " + ex.Message; return false; }
        }

        /// <summary>
        /// Loads the settings using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="error">The error</param>
        /// <returns>The pool settings</returns>
        public static PoolSettings LoadSettings(string directory, out string error)
        {
            error = string.Empty;
            string path = SettingsPath(directory);
            if (!File.Exists(path)) return new PoolSettings();
            try
            {
                PoolSettings s = JsonSerializer.Deserialize(File.ReadAllText(path, Encoding.UTF8), PoolJsonContext.Default.PoolSettings);
                if (s == null) s = new PoolSettings();
                s.Sanitize();
                return s;
            }
            catch (Exception ex) { error = "Settings load failed: " + ex.Message; return new PoolSettings(); }
        }

        /// <summary>
        /// Saves the scenario using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="scenario">The scenario</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool SaveScenario(string directory, PoolScenario scenario, out string error)
        {
            if (scenario == null) { error = "No scenario to save."; return false; }
            string id = string.IsNullOrWhiteSpace(scenario.Id) ? "custom" : scenario.Id;
            foreach (char c in Path.GetInvalidFileNameChars()) id = id.Replace(c, '_');
            string path = Path.Combine(ScenarioDirectory(directory), id + ".plscenario");
            string json = JsonSerializer.Serialize(scenario, PoolJsonContext.Default.PoolScenario);
            return WriteWrapped(path, PoolConstants.ScenarioHeader, json, PoolConstants.SaveEnd, out error);
        }

        /// <summary>
        /// Loads the scenario using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="scenarioId">The scenario id</param>
        /// <param name="error">The error</param>
        /// <returns>The pool scenario</returns>
        public static PoolScenario LoadScenario(string directory, string scenarioId, out string error)
        {
            string id = string.IsNullOrWhiteSpace(scenarioId) ? "custom" : scenarioId;
            foreach (char c in Path.GetInvalidFileNameChars()) id = id.Replace(c, '_');
            string path = Path.Combine(ScenarioDirectory(directory), id + ".plscenario");
            string payload = ReadWrapped(path, PoolConstants.ScenarioHeader, PoolConstants.SaveEnd, out error);
            if (payload == null) return null;
            try
            {
                PoolScenario s = JsonSerializer.Deserialize(payload, PoolJsonContext.Default.PoolScenario);
                if (s == null) { error = "Scenario data could not be read."; return null; }
                return s;
            }
            catch (Exception ex) { error = "Scenario load failed: " + ex.Message; return null; }
        }

        /// <summary>
        /// Lists the scenarios using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The list</returns>
        public static List<PoolScenario> ListScenarios(string directory)
        {
            List<PoolScenario> list = new List<PoolScenario>();
            string dir = ScenarioDirectory(directory);
            if (!Directory.Exists(dir)) return list;
            foreach (string file in Directory.GetFiles(dir, "*.plscenario").OrderBy(f => f))
            {
                string id = Path.GetFileNameWithoutExtension(file);
                PoolScenario s = LoadScenario(directory, id, out _);
                if (s != null) list.Add(s);
            }
            return list;
        }
    }

    /// <summary>
    /// The pool configuration class
    /// </summary>
    public sealed class PoolConfiguration
    {
        /// <summary>
        /// The directory
        /// </summary>
        public readonly string Directory;
        /// <summary>
        /// The settings
        /// </summary>
        public PoolSettings Settings;
        /// <summary>
        /// The profile
        /// </summary>
        public PoolProfile Profile;
        /// <summary>
        /// The empty
        /// </summary>
        public string LastError = string.Empty;

        /// <summary>
        /// Initializes a new instance of the <see cref="PoolConfiguration"/> class
        /// </summary>
        /// <param name="directory">The directory</param>
        public PoolConfiguration(string directory = null)
        {
            Directory = string.IsNullOrWhiteSpace(directory) ? PoolSaveSystem.GetDefaultDirectory() : directory;
            Settings = PoolSaveSystem.LoadSettings(Directory, out string serr);
            if (!string.IsNullOrEmpty(serr)) LastError = serr;
            Profile = PoolSaveSystem.LoadProfile(Directory, out string perr);
            if (!string.IsNullOrEmpty(perr)) LastError = perr;
        }

        /// <summary>
        /// Saves the settings
        /// </summary>
        /// <returns>The ok</returns>
        public bool SaveSettings()
        {
            bool ok = PoolSaveSystem.SaveSettings(Directory, Settings, out string err);
            LastError = err; return ok;
        }

        /// <summary>
        /// Saves the profile
        /// </summary>
        /// <returns>The ok</returns>
        public bool SaveProfile()
        {
            bool ok = PoolSaveSystem.SaveProfile(Directory, Profile, out string err);
            LastError = err; return ok;
        }

        /// <summary>
        /// Reloads the profile
        /// </summary>
        public void ReloadProfile()
        {
            Profile = PoolSaveSystem.LoadProfile(Directory, out string err);
            if (!string.IsNullOrEmpty(err)) LastError = err;
        }
    }
}
