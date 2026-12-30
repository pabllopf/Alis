// --------------------------------------------------------------------------
//  File:RadioSystem.cs
//  Alis: PROJECT Z - emergency broadcasts, weather forecasts, temporary messages, location discovery and walkie-talkie contact
//  Copyright (c) 2021 GNU General Public License v3.0
// --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Sample.ProjectZ
{
    /// <summary>
    /// The radio broadcast definition class
    /// </summary>
    public sealed class RadioBroadcastDefinition
    {
        /// <summary>
        /// The empty
        /// </summary>
        public string Id = string.Empty;
        /// <summary>
        /// The frequency
        /// </summary>
        public string Frequency = "101.5";
        /// <summary>
        /// The empty
        /// </summary>
        public string Title = string.Empty;
        /// <summary>
        /// The empty
        /// </summary>
        public string Text = string.Empty;
        /// <summary>
        /// The emergency
        /// </summary>
        public RadioMessageKind Kind = RadioMessageKind.Emergency;
        /// <summary>
        /// The min day
        /// </summary>
        public int MinDay = 1;
        /// <summary>
        /// The max day
        /// </summary>
        public int MaxDay = 999;
        /// <summary>
        /// The start hour
        /// </summary>
        public float StartHour = 0f;
        /// <summary>
        /// The end hour
        /// </summary>
        public float EndHour = 24f;
        /// <summary>
        /// The temporary
        /// </summary>
        public bool Temporary;
        /// <summary>
        /// The reveal type
        /// </summary>
        public BuildingType? RevealType;
        /// <summary>
        /// The repeat every hours
        /// </summary>
        public int RepeatEveryHours;
        /// <summary>
        /// The duration hours
        /// </summary>
        public float DurationHours = 8f;
        /// <summary>
        /// The weather forecast
        /// </summary>
        public bool WeatherForecast;
    }

    /// <summary>
    /// The radio system class
    /// </summary>
    public static class RadioSystem
    {
        /// <summary>
        /// The military
        /// </summary>
        public static readonly RadioBroadcastDefinition[] Broadcasts =
        {
            new RadioBroadcastDefinition { Id = "weather", Frequency = "101.5", Title = "Civil Weather Service", Kind = RadioMessageKind.Weather, MinDay = 1, MaxDay = 999, StartHour = 6f, EndHour = 22f, RepeatEveryHours = 6, WeatherForecast = true },
            new RadioBroadcastDefinition { Id = "emergency_day1", Frequency = "101.5", Title = "Emergency Broadcast", Kind = RadioMessageKind.Emergency, MinDay = 1, MaxDay = 1, StartHour = 9f, EndHour = 12f, Text = "This is an official emergency bulletin. A highly aggressive pathogen is spreading through the city. Remain indoors, boil all water and avoid contact with the infected. Do not approach bites or scratches.", Temporary = true, DurationHours = 6f, RevealType = BuildingType.PoliceStation },
            new RadioBroadcastDefinition { Id = "curfew_day1", Frequency = "101.5", Title = "Curfew Notice", Kind = RadioMessageKind.Emergency, MinDay = 1, MaxDay = 2, StartHour = 18f, EndHour = 21f, Text = "A dusk curfew is in effect. Emergency services are overwhelmed. Hospitals are treating casualties; police stations are distributing limited supplies to survivors.", Temporary = true, DurationHours = 8f, RevealType = BuildingType.Hospital },
            new RadioBroadcastDefinition { Id = "checkpoint_day2", Frequency = "98.7", Title = "Military Checkpoint", Kind = RadioMessageKind.Location, MinDay = 2, MaxDay = 4, StartHour = 8f, EndHour = 11f, Text = "National Guard units have established a fortified compound. Ration packs and medicine are present, but the area is overrun. Approach quietly or not at all.", Temporary = true, DurationHours = 10f, RevealType = BuildingType.Military },
            new RadioBroadcastDefinition { Id = "supermarket_day2", Frequency = "101.5", Title = "Supply Advisory", Kind = RadioMessageKind.Location, MinDay = 2, MaxDay = 6, StartHour = 14f, EndHour = 17f, Text = "Residents report stockpiles of bottled water and canned food still inside the supermarket. The store is dark and the doors are compromised.", Temporary = true, DurationHours = 8f, RevealType = BuildingType.Supermarket },
            new RadioBroadcastDefinition { Id = "rumor_day3", Frequency = "93.1", Title = "Unverified Transmission", Kind = RadioMessageKind.Survivor, MinDay = 3, MaxDay = 8, StartHour = 20f, EndHour = 23f, Text = "If anyone can hear this: a school on the east side has been quiet for two nights. We left medical supplies in the classrooms. Watch the windows.", Temporary = true, DurationHours = 6f, RevealType = BuildingType.School },
            new RadioBroadcastDefinition { Id = "evac_day4", Frequency = "98.7", Title = "Evacuation Update", Kind = RadioMessageKind.Emergency, MinDay = 4, MaxDay = 999, StartHour = 7f, EndHour = 10f, Text = "Evacuation convoys have stopped running. The military compound is the last reported refuge. There will be no further organised rescue. Ration what you have and find a secure shelter.", Temporary = true, DurationHours = 12f, RevealType = BuildingType.Military }
        };

        /// <summary>
        /// Updates the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="gameHours">The game hours</param>
        /// <param name="deltaSeconds">The delta seconds</param>
        /// <param name="events">The events</param>
        public static void Update(WorldState world, float gameHours, float deltaSeconds, List<GameEvent> events = null)
        {
            if (world == null || world.Radio == null || gameHours <= 0f) return;
            RadioState radio = world.Radio;
            if (!radio.Listening) return;
            CharacterState p = world.Player;
            if (p == null || p.IsDead || !InventorySystem.HasItem(p, "battery_radio", 1))
            {
                radio.Listening = false;
                return;
            }
            radio.MessagePollTimer -= gameHours;
            if (radio.MessagePollTimer > 0f) return;
            radio.MessagePollTimer = 0.10f;
            radio.ScannerHours += 0.10f;
            int day = TimeSystem.Day(world);
            float hour = TimeSystem.HourFloat(world);
            for (int i = 0; i < Broadcasts.Length; i++)
            {
                RadioBroadcastDefinition def = Broadcasts[i];
                if (day < def.MinDay || day > def.MaxDay) continue;
                if (hour < def.StartHour || hour >= def.EndHour) continue;
                string key;
                if (def.RepeatEveryHours > 0)
                {
                    int slot = (int)Math.Floor(hour / def.RepeatEveryHours);
                    key = def.Id + "_d" + day + "_s" + slot;
                }
                else key = def.Id + "_d" + day;
                if (radio.DeliveredBroadcasts.Contains(key)) continue;
                Deliver(world, def, key, events);
            }
        }

        /// <summary>
        /// Delivers the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="def">The def</param>
        /// <param name="key">The key</param>
        /// <param name="events">The events</param>
        private static void Deliver(WorldState world, RadioBroadcastDefinition def, string key, List<GameEvent> events)
        {
            RadioState radio = world.Radio;
            radio.DeliveredBroadcasts.Add(key);
            string text = def.WeatherForecast ? BuildWeatherText(world) : def.Text;
            int revealId = -1;
            if (def.RevealType.HasValue && Reveal(world, def.RevealType.Value, out Building building))
            {
                revealId = building.Id;
                text += "  [Location marked: " + building.Name + " at grid " + (building.X + building.W / 2) + "," + (building.Y + building.H / 2) + "]";
            }
            float now = (float)world.Time.TotalHours;
            RadioMessage message = new RadioMessage
            {
                Id = key, Frequency = def.Frequency, Title = def.Title, Text = text, Kind = def.Kind, ReceivedAtHours = now,
                ExpiresAtHours = def.Temporary ? now + def.DurationHours : -1f, Temporary = def.Temporary,
                RevealsBuildingId = revealId, Read = false
            };
            radio.Messages.Add(message);
            if (radio.Messages.Count > 40) radio.Messages.RemoveAt(0);
            events?.Add(new GameEvent { Type = GameEventType.Radio, Message = "RADIO " + def.Frequency + " - " + def.Title, X = world.Player.X, Y = world.Player.Y, Success = true });
        }

        /// <summary>
        /// Builds the weather text using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The string</returns>
        private static string BuildWeatherText(WorldState world)
        {
            WeatherState w = world.Weather;
            string current = "Now: " + w.Current + ", " + w.TemperatureC.ToString("0") + "C, wind " + w.WindKph.ToString("0") + " km/h, rain/snow " + (w.Precipitation * 100f).ToString("0") + "%.";
            return "Civil Weather Service forecast. " + current + "  " + WeatherSystem.GetForecastSummary(world) + ". Boil rainwater and dress for the cold.";
        }

        /// <summary>
        /// Reveals the world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="type">The type</param>
        /// <param name="revealed">The revealed</param>
        /// <returns>The bool</returns>
        public static bool Reveal(WorldState world, BuildingType type, out Building revealed)
        {
            revealed = null;
            float best = float.MaxValue;
            for (int i = 0; i < world.Buildings.Count; i++)
            {
                Building b = world.Buildings[i];
                if (b.Type != type) continue;
                float dx = b.X - world.Player.TileX, dy = b.Y - world.Player.TileY;
                float d = dx * dx + dy * dy;
                if (!b.Discovered && d < best) { best = d; revealed = b; }
            }
            if (revealed == null)
            {
                // If all of that type are already known, still mark the nearest as known for the message.
                for (int i = 0; i < world.Buildings.Count; i++)
                {
                    Building b = world.Buildings[i];
                    if (b.Type != type) continue;
                    float dx = b.X - world.Player.TileX, dy = b.Y - world.Player.TileY;
                    float d = dx * dx + dy * dy;
                    if (d < best) { best = d; revealed = b; }
                }
            }
            if (revealed == null) return false;
            revealed.Discovered = true;
            return true;
        }

        /// <summary>
        /// Toggles the listening using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="events">The events</param>
        /// <returns>The bool</returns>
        public static bool ToggleListening(WorldState world, List<GameEvent> events = null)
        {
            if (world == null) return false;
            RadioState radio = world.Radio;
            if (!radio.Listening)
            {
                if (!InventorySystem.HasItem(world.Player, "battery_radio", 1))
                {
                    events?.Add(new GameEvent { Type = GameEventType.Warning, Message = "You need a battery radio.", X = world.Player.X, Y = world.Player.Y });
                    return false;
                }
                radio.Listening = true;
                radio.MessagePollTimer = 0f;
                events?.Add(new GameEvent { Type = GameEventType.Radio, Message = "Radio tuned to the emergency bands. Scanning...", X = world.Player.X, Y = world.Player.Y, Success = true });
            }
            else
            {
                radio.Listening = false;
                events?.Add(new GameEvent { Type = GameEventType.Radio, Message = "Radio switched off.", X = world.Player.X, Y = world.Player.Y, Success = true });
            }
            return true;
        }

        /// <summary>Uses a walkie-talkie to contact the nearest living survivor, raising trust and adding their message/location to the radio log.</summary>
        public static bool UseWalkieTalkie(WorldState world, List<GameEvent> events = null)
        {
            if (world == null || world.Player == null || !InventorySystem.HasItem(world.Player, "walkie_talkie", 1)) return false;
            if (world.Radio.MessagePollTimer > 0f && world.Radio.Messages.Count > 0) { /* scanner timer is unrelated to walkie use */ }
            Survivor best = null; float bestDist = float.MaxValue;
            for (int i = 0; i < world.Survivors.Count; i++)
            {
                Survivor sv = world.Survivors[i];
                if (sv.Hostile || sv.Character == null || sv.Character.IsDead) continue;
                float d = GridNavigation.DistanceTiles(world.Player.X, world.Player.Y, sv.Character.X, sv.Character.Y);
                if (d < bestDist) { bestDist = d; best = sv; }
            }
            if (best == null)
            {
                events?.Add(new GameEvent { Type = GameEventType.Radio, Message = "Walkie-talkie: only static.", X = world.Player.X, Y = world.Player.Y, Success = false });
                return false;
            }
            best.MetPlayer = true;
            best.Trust = Math.Min(100f, best.Trust + 6f);
            best.Morale = Math.Min(100f, best.Morale + 2f);
            int tx = best.Character.TileX, ty = best.Character.TileY;
            string text = "This is " + best.Character.Name + " (" + best.ProfessionLabel + "). I'm near grid " + tx + "," + ty + ". Watch the streets and carry water.";
            string key = "walkie_" + best.Id + "_" + (int)world.Time.TotalHours;
            world.Radio.Messages.Add(new RadioMessage
            {
                Id = key, Frequency = "WALKIE 3", Title = best.Character.Name + " on walkie-talkie", Text = text, Kind = RadioMessageKind.Survivor,
                ReceivedAtHours = (float)world.Time.TotalHours, Read = false
            });
            MarkChunksAround(world, tx, ty, 1);
            events?.Add(new GameEvent { Type = GameEventType.Radio, Message = "Walkie-talkie contact: " + best.Character.Name + " at grid " + tx + "," + ty, X = world.Player.X, Y = world.Player.Y, Success = true });
            return true;
        }

        /// <summary>
        /// Marks the chunks around using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="tileX">The tile</param>
        /// <param name="tileY">The tile</param>
        /// <param name="radius">The radius</param>
        private static void MarkChunksAround(WorldState world, int tileX, int tileY, int radius)
        {
            int cx = tileX / ProjectZConstants.ChunkSize, cy = tileY / ProjectZConstants.ChunkSize;
            for (int oy = -radius; oy <= radius; oy++)
                for (int ox = -radius; ox <= radius; ox++)
                {
                    int x = cx + ox, y = cy + oy;
                    if (x >= 0 && y >= 0 && x < ProjectZConstants.BlocksPerSide && y < ProjectZConstants.BlocksPerSide)
                        world.ChunkExplored[y * ProjectZConstants.BlocksPerSide + x] = true;
                }
        }

        /// <summary>
        /// Unreads the count using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <returns>The count</returns>
        public static int UnreadCount(WorldState world)
        {
            int count = 0;
            if (world?.Radio?.Messages == null) return 0;
            for (int i = 0; i < world.Radio.Messages.Count; i++)
                if (!world.Radio.Messages[i].Read) count++;
            return count;
        }

        /// <summary>
        /// Ises the expired using the specified world
        /// </summary>
        /// <param name="world">The world</param>
        /// <param name="message">The message</param>
        /// <returns>The bool</returns>
        public static bool IsExpired(WorldState world, RadioMessage message)
        {
            return message != null && message.Temporary && message.ExpiresAtHours > 0f && world.Time.TotalHours >= message.ExpiresAtHours;
        }
    }
}
