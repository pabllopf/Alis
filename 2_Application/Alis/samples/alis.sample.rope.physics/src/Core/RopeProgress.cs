// --------------------------------------------------------------------------
//  File:RopeProgress.cs
//  Alis: ROPEBOUND - Physics Adventure - campaign progress and save file
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Alis.Sample.RopePhysics
{
    /// <summary>Tracks completed levels, unlock order and best times/attempts.</summary>
    public sealed class RopeProgress
    {
        /// <summary>
        /// The level count
        /// </summary>
        private readonly bool[] _completed = new bool[RopeConfig.LevelCount];
        /// <summary>
        /// The level count
        /// </summary>
        private readonly float[] _bestTimes = new float[RopeConfig.LevelCount];
        /// <summary>
        /// The level count
        /// </summary>
        private readonly int[] _bestAttempts = new int[RopeConfig.LevelCount];

        /// <summary>Initializes empty progress with level 1 unlocked.</summary>
        public RopeProgress()
        {
            Reset();
        }

        /// <summary>Gets whether a level is completed.</summary>
        public bool IsCompleted(int index)
        {
            return index >= 0 && index < RopeConfig.LevelCount && _completed[index];
        }

        /// <summary>Gets whether a level is unlocked (first level or previous completed).</summary>
        public bool IsUnlocked(int index)
        {
            if (index < 0 || index >= RopeConfig.LevelCount)
            {
                return false;
            }

            return index == 0 || _completed[index - 1];
        }

        /// <summary>Gets count of unlocked levels.</summary>
        public int UnlockedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < RopeConfig.LevelCount; i++)
                {
                    if (IsUnlocked(i))
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Gets count of completed levels.</summary>
        public int CompletedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < RopeConfig.LevelCount; i++)
                {
                    if (_completed[i])
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Gets best time in seconds for a level (0 if none).</summary>
        public float GetBestTime(int index)
        {
            return index >= 0 && index < RopeConfig.LevelCount ? _bestTimes[index] : 0f;
        }

        /// <summary>Gets best attempt count for a level (0 if none).</summary>
        public int GetBestAttempts(int index)
        {
            return index >= 0 && index < RopeConfig.LevelCount ? _bestAttempts[index] : 0;
        }

        /// <summary>Records a level completion and unlocks the next one.</summary>
        /// <returns>True when this was a new completion or a new best time.</returns>
        public bool CompleteLevel(int index, float time, int attempts)
        {
            if (index < 0 || index >= RopeConfig.LevelCount)
            {
                return false;
            }

            time = float.IsNaN(time) || time < 0f ? 0f : time;
            attempts = Math.Max(1, attempts);
            bool improved = false;
            if (!_completed[index])
            {
                _completed[index] = true;
                _bestTimes[index] = time;
                _bestAttempts[index] = attempts;
                improved = true;
            }
            else if (time < _bestTimes[index] || _bestTimes[index] <= 0f)
            {
                _bestTimes[index] = time;
                _bestAttempts[index] = attempts;
                improved = true;
            }
            else if (Math.Abs(time - _bestTimes[index]) < 0.0001f && attempts < _bestAttempts[index])
            {
                _bestAttempts[index] = attempts;
            }

            return improved;
        }

        /// <summary>Resets all progress and best records.</summary>
        public void Reset()
        {
            for (int i = 0; i < RopeConfig.LevelCount; i++)
            {
                _completed[i] = false;
                _bestTimes[i] = 0f;
                _bestAttempts[i] = 0;
            }
        }

        /// <summary>Returns completed flags copy.</summary>
        public bool[] GetCompletedCopy()
        {
            return (bool[]) _completed.Clone();
        }

        /// <summary>Returns best times copy.</summary>
        public float[] GetBestTimesCopy()
        {
            return (float[]) _bestTimes.Clone();
        }

        /// <summary>Returns best attempts copy.</summary>
        public int[] GetBestAttemptsCopy()
        {
            return (int[]) _bestAttempts.Clone();
        }

        /// <summary>Restores state from arrays (used by save codec).</summary>
        internal void Restore(bool[] completed, float[] bestTimes, int[] bestAttempts)
        {
            for (int i = 0; i < RopeConfig.LevelCount; i++)
            {
                _completed[i] = completed != null && i < completed.Length && completed[i];
                _bestTimes[i] = bestTimes != null && i < bestTimes.Length ? Math.Max(0f, bestTimes[i]) : 0f;
                _bestAttempts[i] = bestAttempts != null && i < bestAttempts.Length ? Math.Max(0, bestAttempts[i]) : 0;
            }
        }
    }

    /// <summary>Versioned plain-text persistence for RopeBound campaign progress.</summary>
    public sealed class RopeSaveManager
    {
        /// <summary>Initializes save manager with default or explicit path.</summary>
        public RopeSaveManager(string filePath = null)
        {
            SaveFilePath = string.IsNullOrEmpty(filePath) ? BuildDefaultPath() : filePath;
        }

        /// <summary>Gets or sets active save path.</summary>
        public string SaveFilePath { get; set; }

        /// <summary>Returns whether save file exists.</summary>
        public bool HasSave()
        {
            return !string.IsNullOrEmpty(SaveFilePath) && File.Exists(SaveFilePath);
        }

        /// <summary>Deletes save file if present.</summary>
        public bool Delete()
        {
            try
            {
                if (HasSave())
                {
                    File.Delete(SaveFilePath);
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Writes progress to file.</summary>
        public bool Save(RopeProgress progress)
        {
            if (progress == null || string.IsNullOrEmpty(SaveFilePath))
            {
                return false;
            }

            try
            {
                string dir = Path.GetDirectoryName(SaveFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.WriteAllText(SaveFilePath, Serialize(progress), Encoding.UTF8);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Loads progress from file, or returns null when missing/corrupt.</summary>
        public RopeProgress Load()
        {
            if (!HasSave())
            {
                return null;
            }

            try
            {
                return Deserialize(File.ReadAllText(SaveFilePath, Encoding.UTF8));
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Serializes progress to text.</summary>
        public static string Serialize(RopeProgress p)
        {
            CultureInfo ci = CultureInfo.InvariantCulture;
            StringBuilder sb = new StringBuilder(512);
            sb.AppendLine("ALIS_ROPEBOUND_PROGRESS_V1");
            bool[] completed = p.GetCompletedCopy();
            float[] times = p.GetBestTimesCopy();
            int[] attempts = p.GetBestAttemptsCopy();
            sb.Append("completed=");
            for (int i = 0; i < completed.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(completed[i] ? "1" : "0");
            }

            sb.AppendLine();
            sb.Append("best_times=");
            for (int i = 0; i < times.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(times[i].ToString("R", ci));
            }

            sb.AppendLine();
            sb.Append("best_attempts=");
            for (int i = 0; i < attempts.Length; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(attempts[i].ToString(ci));
            }

            sb.AppendLine();
            return sb.ToString();
        }

        /// <summary>Parses progress text, returning null if invalid.</summary>
        public static RopeProgress Deserialize(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines.Length == 0 || lines[0].Trim() != "ALIS_ROPEBOUND_PROGRESS_V1")
            {
                return null;
            }

            bool[] completed = new bool[RopeConfig.LevelCount];
            float[] times = new float[RopeConfig.LevelCount];
            int[] attempts = new int[RopeConfig.LevelCount];
            bool sawData = false;
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, eq);
                string value = line.Substring(eq + 1);
                string[] parts = value.Split(',');
                if (key == "completed")
                {
                    sawData = true;
                    for (int k = 0; k < parts.Length && k < completed.Length; k++)
                    {
                        completed[k] = parts[k].Trim() == "1";
                    }
                }
                else if (key == "best_times")
                {
                    for (int k = 0; k < parts.Length && k < times.Length; k++)
                    {
                        float.TryParse(parts[k].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture,
                            out times[k]);
                    }
                }
                else if (key == "best_attempts")
                {
                    for (int k = 0; k < parts.Length && k < attempts.Length; k++)
                    {
                        int.TryParse(parts[k].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture,
                            out attempts[k]);
                    }
                }
            }

            if (!sawData)
            {
                return null;
            }

            RopeProgress progress = new RopeProgress();
            progress.Restore(completed, times, attempts);
            return progress;
        }

        /// <summary>
        /// Builds the default path
        /// </summary>
        /// <returns>The string</returns>
        private static string BuildDefaultPath()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(root))
            {
                root = AppContext.BaseDirectory;
            }

            return Path.Combine(root, RopeConfig.SaveFolderName, RopeConfig.SaveFileName);
        }
    }
}
