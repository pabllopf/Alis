// --------------------------------------------------------------------------
//  File:BreakoutSaveSystem.cs
//  Alis: BREAKOUT ULTIMATE ARCADE EDITION - records, settings and continue-run persistence
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Alis.Sample.Breakout
{
    /// <summary>
    /// The breakout save system class
    /// </summary>
    public static class BreakoutSaveSystem
    {
        /// <summary>
        /// The header
        /// </summary>
        public const string Header = "BREAKOUT_ULTIMATE_SAVE_V1";
        /// <summary>
        /// The invariant culture
        /// </summary>
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>
        /// Gets the default directory
        /// </summary>
        /// <returns>The string</returns>
        public static string GetDefaultDirectory()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(root)) root = Path.GetTempPath();
            return Path.Combine(root, "BreakoutUltimate", "Save");
        }

        /// <summary>
        /// Saves the path using the specified directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <returns>The string</returns>
        public static string SavePath(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) directory = GetDefaultDirectory();
            return Path.Combine(directory, "breakout_save_v1.sav");
        }

        /// <summary>
        /// Deletes the directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool Delete(string directory, out string error)
        {
            error = string.Empty;
            try
            {
                string path = SavePath(directory);
                if (File.Exists(path)) File.Delete(path);
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        /// <summary>
        /// Saves the directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="data">The data</param>
        /// <param name="error">The error</param>
        /// <returns>The bool</returns>
        public static bool Save(string directory, BreakoutSaveData data, out string error)
        {
            error = string.Empty;
            try
            {
                if (data == null) { error = "No save data."; return false; }
                string path = SavePath(directory);
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(Header);
                BreakoutSettings s = data.Settings ?? new BreakoutSettings();
                sb.AppendLine("SETTINGS|" + s.MusicVolume + "|" + s.SfxVolume + "|" + s.PaddleSpeed.ToString("R", Inv) + "|" +
                              s.PaddleAcceleration.ToString("R", Inv) + "|" + s.PaddleDeceleration.ToString("R", Inv) + "|" +
                              s.MouseSensitivity.ToString("R", Inv) + "|" + (s.UseMouse ? "1" : "0") + "|" +
                              (s.AccelerationEnabled ? "1" : "0") + "|" + (s.ShowTrails ? "1" : "0") + "|" +
                              (s.ParticlesEnabled ? "1" : "0") + "|" + (s.ScreenShake ? "1" : "0"));
                BreakoutRecords r = data.Records ?? new BreakoutRecords();
                sb.AppendLine("RECORD|" + r.HighScore + "|" + r.BestLevel + "|" + r.TotalPlayTime.ToString("R", Inv) + "|" +
                              r.TotalBlocksDestroyed + "|" + r.GamesWon + "|" + r.GamesLost + "|" + r.MaxCombo + "|" + r.RunsPlayed);
                foreach (KeyValuePair<string, int> pair in r.ChallengeScores)
                    sb.AppendLine("CHALLENGE|" + Convert.ToBase64String(Encoding.UTF8.GetBytes(pair.Key)) + "|" + pair.Value);
                foreach (string id in r.CompletedChallenges)
                    sb.AppendLine("COMPLETED|" + Convert.ToBase64String(Encoding.UTF8.GetBytes(id)));
                BreakoutRunSnapshot run = data.ContinueRun;
                if (run != null)
                {
                    sb.AppendLine("RUN|" + (int)run.Mode + "|" + B64(run.ChallengeId) + "|" + run.LevelNumber + "|" + run.LevelIndex + "|" +
                                  run.GeneratedSeed + "|" + run.GeneratedWave + "|" + run.Score.ToString("R", Inv) + "|" + run.Lives + "|" +
                                  run.Combo + "|" + run.BlocksDestroyed + "|" + run.Launches + "|" + run.ElapsedTime.ToString("R", Inv) + "|" +
                                  run.LevelTime.ToString("R", Inv) + "|" + run.TimeRemaining.ToString("R", Inv) + "|" +
                                  run.SurvivalTimer.ToString("R", Inv) + "|" + run.PaddleX.ToString("R", Inv) + "|" +
                                  run.LevelInitialSpeed.ToString("R", Inv) + "|" + B64(run.LevelName) + "|" + B64(run.LevelFormation) + "|" +
                                  B64(run.LevelPalette) + "|" + B64(run.LevelBackground) + "|" + B64(run.LevelHint));
                    foreach (Block b in run.Blocks)
                    {
                        sb.AppendLine("RBLOCK|" + (int)b.Type + "|" + b.X.ToString("R", Inv) + "|" + b.Y.ToString("R", Inv) + "|" +
                                      b.Width.ToString("R", Inv) + "|" + b.Height.ToString("R", Inv) + "|" + b.Hp + "|" + b.MaxHp + "|" +
                                      b.BaseScore + "|" + (b.Alive ? "1" : "0") + "|" + b.GridRow + "|" + b.GridCol + "|" + b.Id + "|" +
                                      b.RegenTimer.ToString("R", Inv) + "|" + b.RegenInterval.ToString("R", Inv) + "|" + b.ColorPhase);
                    }
                    foreach (KeyValuePair<PowerUpType, float> pair in run.Effects)
                        sb.AppendLine("REFFECT|" + (int)pair.Key + "|" + pair.Value.ToString("R", Inv));
                }
                sb.AppendLine("END");
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
                return true;
            }
            catch (Exception ex)
            {
                error = "Save failed: " + ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Loads the directory
        /// </summary>
        /// <param name="directory">The directory</param>
        /// <param name="error">The error</param>
        /// <exception cref="InvalidDataException"></exception>
        /// <exception cref="InvalidDataException">Invalid block type.</exception>
        /// <exception cref="InvalidDataException">Invalid mode.</exception>
        /// <exception cref="InvalidDataException">Save file is truncated.</exception>
        /// <returns>The breakout save data</returns>
        public static BreakoutSaveData Load(string directory, out string error)
        {
            error = string.Empty;
            string path = SavePath(directory);
            if (!File.Exists(path)) { error = "No save file."; return new BreakoutSaveData(); }
            try
            {
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                if (lines.Length == 0 || lines[0].Trim().Trim('\uFEFF') != Header) { error = "Unsupported or corrupted save header."; return new BreakoutSaveData(); }
                BreakoutSaveData data = new BreakoutSaveData();
                BreakoutRunSnapshot run = null;
                foreach (string raw in lines.Skip(1))
                {
                    if (string.IsNullOrWhiteSpace(raw)) continue;
                    string[] p = raw.Trim().Split('|');
                    switch (p[0])
                    {
                        case "SETTINGS":
                            if (p.Length >= 12)
                            {
                                BreakoutSettings s = data.Settings;
                                s.MusicVolume = Math.Max(0, Math.Min(100, int.Parse(p[1], Inv)));
                                s.SfxVolume = Math.Max(0, Math.Min(100, int.Parse(p[2], Inv)));
                                s.PaddleSpeed = Math.Max(180f, Math.Min(2000f, float.Parse(p[3], Inv)));
                                s.PaddleAcceleration = Math.Max(200f, Math.Min(20000f, float.Parse(p[4], Inv)));
                                s.PaddleDeceleration = Math.Max(200f, Math.Min(20000f, float.Parse(p[5], Inv)));
                                s.MouseSensitivity = Math.Max(0.2f, Math.Min(3f, float.Parse(p[6], Inv)));
                                s.UseMouse = p[7] == "1";
                                s.AccelerationEnabled = p[8] == "1";
                                s.ShowTrails = p[9] == "1";
                                s.ParticlesEnabled = p[10] == "1";
                                s.ScreenShake = p[11] == "1";
                            }
                            break;
                        case "RECORD":
                            if (p.Length >= 9)
                            {
                                BreakoutRecords r = data.Records;
                                r.HighScore = int.Parse(p[1], Inv); r.BestLevel = int.Parse(p[2], Inv);
                                r.TotalPlayTime = float.Parse(p[3], Inv); r.TotalBlocksDestroyed = int.Parse(p[4], Inv);
                                r.GamesWon = int.Parse(p[5], Inv); r.GamesLost = int.Parse(p[6], Inv);
                                r.MaxCombo = int.Parse(p[7], Inv); r.RunsPlayed = int.Parse(p[8], Inv);
                            }
                            break;
                        case "CHALLENGE":
                            if (p.Length >= 3) data.Records.ChallengeScores[UnB64(p[1])] = int.Parse(p[2], Inv);
                            break;
                        case "COMPLETED":
                            if (p.Length >= 2) data.Records.CompletedChallenges.Add(UnB64(p[1]));
                            break;
                        case "RUN":
                            if (p.Length >= 23)
                            {
                                int modeInt = int.Parse(p[1], Inv);
                                if (!Enum.IsDefined(typeof(BreakoutMode), modeInt)) throw new InvalidDataException("Invalid mode.");
                                run = new BreakoutRunSnapshot
                                {
                                    Mode = (BreakoutMode)int.Parse(p[1], Inv), ChallengeId = UnB64(p[2]),
                                    LevelNumber = int.Parse(p[3], Inv), LevelIndex = int.Parse(p[4], Inv),
                                    GeneratedSeed = int.Parse(p[5], Inv), GeneratedWave = int.Parse(p[6], Inv),
                                    Score = double.Parse(p[7], Inv), Lives = int.Parse(p[8], Inv), Combo = int.Parse(p[9], Inv),
                                    BlocksDestroyed = int.Parse(p[10], Inv), Launches = int.Parse(p[11], Inv),
                                    ElapsedTime = float.Parse(p[12], Inv), LevelTime = float.Parse(p[13], Inv),
                                    TimeRemaining = float.Parse(p[14], Inv), SurvivalTimer = float.Parse(p[15], Inv),
                                    PaddleX = float.Parse(p[16], Inv), LevelInitialSpeed = float.Parse(p[17], Inv),
                                    LevelName = UnB64(p[18]), LevelFormation = UnB64(p[19]), LevelPalette = UnB64(p[20]),
                                    LevelBackground = UnB64(p[21]), LevelHint = UnB64(p[22])
                                };
                            }
                            break;
                        case "RBLOCK":
                            if (run != null && p.Length >= 16)
                            {
                                int blockTypeInt = int.Parse(p[1], Inv);
                                if (!Enum.IsDefined(typeof(BlockType), blockTypeInt)) throw new InvalidDataException("Invalid block type.");
                                run.Blocks.Add(new Block
                                {
                                    Type = (BlockType)blockTypeInt, X = float.Parse(p[2], Inv), Y = float.Parse(p[3], Inv),
                                    Width = float.Parse(p[4], Inv), Height = float.Parse(p[5], Inv), Hp = int.Parse(p[6], Inv),
                                    MaxHp = int.Parse(p[7], Inv), BaseScore = int.Parse(p[8], Inv), Alive = p[9] == "1",
                                    GridRow = int.Parse(p[10], Inv), GridCol = int.Parse(p[11], Inv), Id = int.Parse(p[12], Inv),
                                    RegenTimer = float.Parse(p[13], Inv), RegenInterval = float.Parse(p[14], Inv),
                                    ColorPhase = int.Parse(p[15], Inv)
                                });
                            }
                            break;
                        case "REFFECT":
                            if (run != null && p.Length >= 3) run.Effects[(PowerUpType)int.Parse(p[1], Inv)] = float.Parse(p[2], Inv);
                            break;
                        case "END":
                            break;
                        default:
                            throw new InvalidDataException("Unknown save record: " + p[0]);
                    }
                }
                if (!lines.Any(l => l.Trim() == "END")) throw new InvalidDataException("Save file is truncated.");
                data.ContinueRun = run;
                return data;
            }
            catch (Exception ex)
            {
                error = "Load failed: " + ex.Message;
                return new BreakoutSaveData();
            }
        }

        /// <summary>
        /// Bs the 64 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string B64(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? string.Empty));
        /// <summary>
        /// Uns the b 64 using the specified value
        /// </summary>
        /// <param name="value">The value</param>
        /// <returns>The string</returns>
        private static string UnB64(string value) => Encoding.UTF8.GetString(Convert.FromBase64String(value ?? string.Empty));
    }
}
