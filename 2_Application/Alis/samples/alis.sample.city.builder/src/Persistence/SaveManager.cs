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
        public bool Exists { get; set; }
        public int Slot { get; set; }
        public int Population { get; set; }
        public float Money { get; set; }
        public int Buildings { get; set; }
        public int CompletedGoals { get; set; }
        public string DateLabel { get; set; } = string.Empty;
        public double GameMinutes { get; set; }
        public string Title => Slot == 0 ? "AUTOSAVE" : "CITY SLOT " + Slot;
        public string Summary => Exists
            ? Population + " CITIZENS  $" + ((int)Money) + "  " + Buildings + " BLDG  " + DateLabel
            : "EMPTY SLOT";
    }

    /// <summary>Stores plain-text city saves in four slots (0 autosave, 1-3 manual).</summary>
    public sealed class CitySaveManager
    {
        public const int MaxSlot = 3;
        private string _saveDirectory;

        public CitySaveManager(string directory = null)
        {
            _saveDirectory = string.IsNullOrWhiteSpace(directory) ? BuildDefaultDirectory() : directory;
        }

        public string SaveDirectory
        {
            get => _saveDirectory;
            set => _saveDirectory = string.IsNullOrWhiteSpace(value) ? BuildDefaultDirectory() : value;
        }

        public string GetSlotPath(int slot)
        {
            int safe = CityConfig.ClampInt(slot, 0, MaxSlot);
            return Path.Combine(_saveDirectory, safe == 0 ? "autosave.txt" : "slot" + safe + ".txt");
        }

        public bool HasSlot(int slot)
        {
            return File.Exists(GetSlotPath(slot));
        }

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

        public CitySaveInfo GetInfo(int slot)
        {
            string text = ReadSlot(slot);
            CitySaveInfo info = CitySerializer.ReadSummary(text);
            info.Slot = CityConfig.ClampInt(slot, 0, MaxSlot);
            return info;
        }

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
