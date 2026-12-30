// --------------------------------------------------------------------------
//  File: SaveManager.cs
//  Alis: METROPOLIS - CITY ARCHITECT - multi-slot save storage and metadata
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.IO;

namespace Alis.Sample.CityBuilder
{
    /// <summary>Summary metadata shown in the load-city screen.</summary>
    public sealed class CitySaveInfo
    {
        /// <summary>
        /// Gets or sets the value of the exists
        /// </summary>
        public bool Exists { get; set; }
        /// <summary>
        /// Gets or sets the value of the slot
        /// </summary>
        public int Slot { get; set; }
        /// <summary>
        /// Gets or sets the value of the population
        /// </summary>
        public int Population { get; set; }
        /// <summary>
        /// Gets or sets the value of the money
        /// </summary>
        public float Money { get; set; }
        /// <summary>
        /// Gets or sets the value of the buildings
        /// </summary>
        public int Buildings { get; set; }
        /// <summary>
        /// Gets or sets the value of the completed goals
        /// </summary>
        public int CompletedGoals { get; set; }
        /// <summary>
        /// Gets or sets the value of the date label
        /// </summary>
        public string DateLabel { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the value of the game minutes
        /// </summary>
        public double GameMinutes { get; set; }
        /// <summary>
        /// Gets the value of the title
        /// </summary>
        public string Title => Slot == 0 ? "AUTOSAVE" : "CITY SLOT " + Slot;
        /// <summary>
        /// Gets the value of the summary
        /// </summary>
        public string Summary => Exists
            ? Population + " CITIZENS  $" + ((int)Money) + "  " + Buildings + " BLDG  " + DateLabel
            : "EMPTY SLOT";
    }

    /// <summary>Stores plain-text city saves in four slots (0 autosave, 1-3 manual).</summary>
    public sealed class CitySaveManager
    {
        /// <summary>
        /// The max slot
        /// </summary>
        public const int MaxSlot = 3;
        /// <summary>
        /// The save directory
        /// </summary>
        private string _saveDirectory;

        /// <summary>
        /// Initializes a new instance of the <see cref="CitySaveManager"/> class
        /// </summary>
        /// <param name="directory">The directory</param>
        public CitySaveManager(string directory = null)
        {
            _saveDirectory = string.IsNullOrWhiteSpace(directory) ? BuildDefaultDirectory() : directory;
        }

        /// <summary>
        /// Gets or sets the value of the save directory
        /// </summary>
        public string SaveDirectory
        {
            get => _saveDirectory;
            set => _saveDirectory = string.IsNullOrWhiteSpace(value) ? BuildDefaultDirectory() : value;
        }

        /// <summary>
        /// Gets the slot path using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The string</returns>
        public string GetSlotPath(int slot)
        {
            int safe = CityConfig.ClampInt(slot, 0, MaxSlot);
            return Path.Combine(_saveDirectory, safe == 0 ? "autosave.txt" : "slot" + safe + ".txt");
        }

        /// <summary>
        /// Hases the slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        public bool HasSlot(int slot)
        {
            return File.Exists(GetSlotPath(slot));
        }

        /// <summary>
        /// Writes the slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <param name="text">The text</param>
        /// <returns>The bool</returns>
        public bool WriteSlot(int slot, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            try
            {
                if (!Directory.Exists(_saveDirectory))
                {
                    Directory.CreateDirectory(_saveDirectory);
                }

                File.WriteAllText(GetSlotPath(slot), text);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Reads the slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The string</returns>
        public string ReadSlot(int slot)
        {
            try
            {
                string path = GetSlotPath(slot);
                return File.Exists(path) ? File.ReadAllText(path) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Deletes the slot using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The bool</returns>
        public bool DeleteSlot(int slot)
        {
            try
            {
                string path = GetSlotPath(slot);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Gets the info using the specified slot
        /// </summary>
        /// <param name="slot">The slot</param>
        /// <returns>The info</returns>
        public CitySaveInfo GetInfo(int slot)
        {
            string text = ReadSlot(slot);
            CitySaveInfo info = CitySerializer.ReadSummary(text);
            info.Slot = CityConfig.ClampInt(slot, 0, MaxSlot);
            return info;
        }

        /// <summary>
        /// Builds the default directory
        /// </summary>
        /// <returns>The string</returns>
        private static string BuildDefaultDirectory()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(root))
            {
                root = AppContext.BaseDirectory;
            }

            return Path.Combine(root, "Alis", "metropolis-cities");
        }
    }
}
