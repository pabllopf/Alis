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
    public sealed class PoolBallSnapshot
    {
        public int Id;
        public BallKind Kind;
        public bool Active;
        public bool Pocketed;
        public float X, Y, VX, VY;
        public float Radius;
        public float Mass;
        public float Restitution;
        public float Friction;
        public BallMotionState State;
        public float SideSpin, TopSpin, SpinTime, Masse;
        public float Rotation, AngularVelocity;
        public float CaptureProgress;
        public float PocketX, PocketY, PocketFromX, PocketFromY;
        public int PocketIndex = -1;
    }

    public sealed class PoolMatchSnapshot
    {
        public int Version = PoolConstants.Version;
        public string SavedAt = string.Empty;
        public MatchSetup Setup = new MatchSetup();
        public MatchState Match = new MatchState();
        public List<PoolBallSnapshot> Balls = new List<PoolBallSnapshot>();
        public float ElapsedSeconds;
        public float CueAnimTime;
        public string ActiveModeDetail = string.Empty;
        public string TrainingExerciseId = string.Empty;
        public int TrainingAttemptsUsed;
        public int TrainingShotsUsed;
        public int TrainingScore;
        public bool TrainingCompleted;
        public bool TrainingFailed;
        public string ChallengeId = string.Empty;
        public int ChallengeAttemptsUsed;
        public int ChallengeShotsUsed;
        public int ChallengeScore;
        public bool ChallengeCompleted;
        public bool ChallengeFailed;
    }

    public sealed class PoolSlotInfo
    {
        public int Slot;
        public bool Exists;
        public string Player1 = string.Empty;
        public string Player2 = string.Empty;
        public string Mode = string.Empty;
        public string Rules = string.Empty;
        public int DayShot;
        public float ElapsedSeconds;
        public int CurrentPlayer;
        public bool GameOver;
        public string SavedAt = string.Empty;
    }

    public static class PoolSaveSystem
    {
        public static readonly JsonSerializerOptions JsonOptions = PoolJsonContext.Default.Options;
        public const int SlotCount = 3;

        public static string GetDefaultDirectory()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Path.GetTempPath();
            return Path.Combine(root, "Alis", "PoolLegends");
        }

        private static string Dir(string directory) => string.IsNullOrWhiteSpace(directory) ? GetDefaultDirectory() : directory;
        public static string SlotPath(string directory, int slot) => Path.Combine(Dir(directory), "match" + Math.Max(1, Math.Min(SlotCount, slot)) + ".plsave");
        public static string AutoSavePath(string directory) => Path.Combine(Dir(directory), "autosave.plsave");
        public static string ProfilePath(string directory) => Path.Combine(Dir(directory), "profile.json");
        public static string SettingsPath(string directory) => Path.Combine(Dir(directory), "settings.json");
        public static string ScenarioDirectory(string directory) => Path.Combine(Dir(directory), "scenarios");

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

        public static bool SaveMatch(string directory, int slot, PoolMatchSnapshot snapshot, out string error)
        {
            if (snapshot == null) { error = "No match snapshot to save."; return false; }
            snapshot.Version = PoolConstants.Version; snapshot.SavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            string json = JsonSerializer.Serialize(snapshot, PoolJsonContext.Default.PoolMatchSnapshot);
            return WriteWrapped(SlotPath(directory, slot), PoolConstants.SaveHeader, json, PoolConstants.SaveEnd, out error);
        }

        public static bool SaveAutoMatch(string directory, PoolMatchSnapshot snapshot, out string error)
        {
            if (snapshot == null) { error = "No match snapshot to save."; return false; }
            snapshot.Version = PoolConstants.Version; snapshot.SavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            string json = JsonSerializer.Serialize(snapshot, PoolJsonContext.Default.PoolMatchSnapshot);
            return WriteWrapped(AutoSavePath(directory), PoolConstants.SaveHeader, json, PoolConstants.SaveEnd, out error);
        }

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

        public static bool SaveScenario(string directory, PoolScenario scenario, out string error)
        {
            if (scenario == null) { error = "No scenario to save."; return false; }
            string id = string.IsNullOrWhiteSpace(scenario.Id) ? "custom" : scenario.Id;
            foreach (char c in Path.GetInvalidFileNameChars()) id = id.Replace(c, '_');
            string path = Path.Combine(ScenarioDirectory(directory), id + ".plscenario");
            string json = JsonSerializer.Serialize(scenario, PoolJsonContext.Default.PoolScenario);
            return WriteWrapped(path, PoolConstants.ScenarioHeader, json, PoolConstants.SaveEnd, out error);
        }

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

    public sealed class PoolConfiguration
    {
        public readonly string Directory;
        public PoolSettings Settings;
        public PoolProfile Profile;
        public string LastError = string.Empty;

        public PoolConfiguration(string directory = null)
        {
            Directory = string.IsNullOrWhiteSpace(directory) ? PoolSaveSystem.GetDefaultDirectory() : directory;
            Settings = PoolSaveSystem.LoadSettings(Directory, out string serr);
            if (!string.IsNullOrEmpty(serr)) LastError = serr;
            Profile = PoolSaveSystem.LoadProfile(Directory, out string perr);
            if (!string.IsNullOrEmpty(perr)) LastError = perr;
        }

        public bool SaveSettings()
        {
            bool ok = PoolSaveSystem.SaveSettings(Directory, Settings, out string err);
            LastError = err; return ok;
        }

        public bool SaveProfile()
        {
            bool ok = PoolSaveSystem.SaveProfile(Directory, Profile, out string err);
            LastError = err; return ok;
        }

        public void ReloadProfile()
        {
            Profile = PoolSaveSystem.LoadProfile(Directory, out string err);
            if (!string.IsNullOrEmpty(err)) LastError = err;
        }
    }
}
