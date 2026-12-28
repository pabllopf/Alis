//  --------------------------------------------------------------------------
//  File:KeyBindingCatalog.cs
//  Remappable keyboard actions with defaults and safe cycling for the options screen
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Persistence
{
    /// <summary>Static list of remappable controls and their default keys.</summary>
    public static class KeyBindingCatalog
    {
        /// <summary>Action ids in options display order.</summary>
        public static readonly string[] Actions =
        {
            "pause", "speed", "language", "mute", "attack_move", "patrol", "stop", "select_idle", "toggle_weapon",
            "stance_aggressive", "stance_defensive", "stance_hold", "stance_passive", "formation_line", "formation_column",
            "formation_free", "help", "debug", "event_log"
        };

        /// <summary>
        /// The 12
        /// </summary>
        private static readonly Dictionary<string, ConsoleKey> Defaults = new Dictionary<string, ConsoleKey>
        {
            { "pause", ConsoleKey.Spacebar },
            { "speed", ConsoleKey.T },
            { "language", ConsoleKey.L },
            { "mute", ConsoleKey.N },
            { "attack_move", ConsoleKey.A },
            { "patrol", ConsoleKey.P },
            { "stop", ConsoleKey.S },
            { "select_idle", ConsoleKey.Tab },
            { "toggle_weapon", ConsoleKey.V },
            { "stance_aggressive", ConsoleKey.Q },
            { "stance_defensive", ConsoleKey.E },
            { "stance_hold", ConsoleKey.H },
            { "stance_passive", ConsoleKey.F },
            { "formation_line", ConsoleKey.Z },
            { "formation_column", ConsoleKey.X },
            { "formation_free", ConsoleKey.C },
            { "help", ConsoleKey.F1 },
            { "debug", ConsoleKey.F3 },
            { "event_log", ConsoleKey.F12 }
        };

        /// <summary>
        /// The 12
        /// </summary>
        private static readonly ConsoleKey[] Candidates =
        {
            ConsoleKey.A, ConsoleKey.B, ConsoleKey.C, ConsoleKey.D, ConsoleKey.E, ConsoleKey.F, ConsoleKey.G, ConsoleKey.H,
            ConsoleKey.I, ConsoleKey.J, ConsoleKey.K, ConsoleKey.L, ConsoleKey.M, ConsoleKey.N, ConsoleKey.O, ConsoleKey.P,
            ConsoleKey.Q, ConsoleKey.R, ConsoleKey.S, ConsoleKey.T, ConsoleKey.U, ConsoleKey.V, ConsoleKey.W, ConsoleKey.X,
            ConsoleKey.Y, ConsoleKey.Z, ConsoleKey.Spacebar, ConsoleKey.Tab, ConsoleKey.F1, ConsoleKey.F2, ConsoleKey.F3,
            ConsoleKey.F4, ConsoleKey.F5, ConsoleKey.F6, ConsoleKey.F7, ConsoleKey.F8, ConsoleKey.F9, ConsoleKey.F10,
            ConsoleKey.F11, ConsoleKey.F12
        };

        /// <summary>Returns the default key for an action.</summary>
        /// <param name="action">Action id.</param>
        /// <returns>Default console key.</returns>
        public static ConsoleKey DefaultKey(string action)
        {
            return action != null && Defaults.TryGetValue(action, out ConsoleKey key) ? key : ConsoleKey.None;
        }

        /// <summary>Builds a fresh copy of the default binding strings.</summary>
        /// <returns>Dictionary of action id to key name.</returns>
        public static Dictionary<string, string> DefaultBindings()
        {
            Dictionary<string, string> bindings = new Dictionary<string, string>();
            foreach (string action in Actions)
            {
                bindings[action] = Defaults[action].ToString();
            }

            return bindings;
        }

        /// <summary>Resolves a binding from the profile, falling back to the default key.</summary>
        /// <param name="profileBindings">Persisted bindings dictionary.</param>
        /// <param name="action">Action id.</param>
        /// <returns>The effective console key.</returns>
        public static ConsoleKey Resolve(Dictionary<string, string> profileBindings, string action)
        {
            if (profileBindings != null && action != null && profileBindings.TryGetValue(action, out string text) &&
                Enum.TryParse(text, true, out ConsoleKey key) && key != ConsoleKey.None)
            {
                return key;
            }

            return DefaultKey(action);
        }

        /// <summary>Normalizes persisted bindings in place (missing, invalid or duplicate entries reset to defaults).</summary>
        /// <param name="bindings">Dictionary to normalize.</param>
        public static void Normalize(Dictionary<string, string> bindings)
        {
            if (bindings == null)
            {
                return;
            }

            HashSet<ConsoleKey> used = new HashSet<ConsoleKey>();
            foreach (string action in Actions)
            {
                ConsoleKey key = DefaultKey(action);
                if (bindings.TryGetValue(action, out string raw) && Enum.TryParse(raw, true, out ConsoleKey parsed) &&
                    parsed != ConsoleKey.None && !used.Contains(parsed))
                {
                    key = parsed;
                }
                else
                {
                    if (used.Contains(key))
                    {
                        foreach (ConsoleKey candidate in Candidates)
                        {
                            if (!used.Contains(candidate))
                            {
                                key = candidate;
                                break;
                            }
                        }
                    }
                }

                bindings[action] = key.ToString();
                used.Add(key);
            }

            List<string> extras = new List<string>();
            foreach (string id in bindings.Keys)
            {
                if (!Defaults.ContainsKey(id))
                {
                    extras.Add(id);
                }
            }

            for (int i = 0; i < extras.Count; i++)
            {
                bindings.Remove(extras[i]);
            }
        }

        /// <summary>Returns the next candidate key for an action, skipping keys used by other actions.</summary>
        /// <param name="bindings">Current persisted bindings.</param>
        /// <param name="action">Action being remapped.</param>
        /// <returns>A free key, or the current key when none is available.</returns>
        public static ConsoleKey NextAvailable(Dictionary<string, string> bindings, string action)
        {
            ConsoleKey current = Resolve(bindings, action);
            HashSet<ConsoleKey> usedByOthers = new HashSet<ConsoleKey>();
            foreach (string other in Actions)
            {
                if (other != action)
                {
                    usedByOthers.Add(Resolve(bindings, other));
                }
            }

            int start = Array.IndexOf(Candidates, current);
            for (int step = 1; step <= Candidates.Length; step++)
            {
                ConsoleKey candidate = Candidates[(Math.Max(0, start) + step) % Candidates.Length];
                if (!usedByOthers.Contains(candidate))
                {
                    return candidate;
                }
            }

            return current;
        }

        /// <summary>Formats a key name for the options screen.</summary>
        /// <param name="key">Console key.</param>
        /// <returns>Short readable label.</returns>
        public static string Label(ConsoleKey key)
        {
            switch (key)
            {
                case ConsoleKey.Spacebar: return "Space";
                case ConsoleKey.Tab: return "Tab";
                default: return key.ToString();
            }
        }
    }
}
