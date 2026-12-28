//  --------------------------------------------------------------------------
//  File:DebugValidation.cs
//  Alis Sample RTS - Debug-only validation of every content and engine feature
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using Alis.Core.Audio;
using Alis.Sample.Ancient.Wars.Sparta.Game.Audio;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Multiplayer;
using Alis.Sample.Ancient.Wars.Sparta.Game.Persistence;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Game.Wiki;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Core
{
    /// <summary>Outcome of one Debug validation check.</summary>
    public sealed class DebugCheckResult
    {
        /// <summary>Stable check identifier used as localization key suffix.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>True when the checked feature works with the current data and build.</summary>
        public bool Passed { get; set; }

        /// <summary>Technical summary shown as a tooltip.</summary>
        public string Detail { get; set; } = string.Empty;
    }

    /// <summary>
    ///     Debug-build-only feature audit. It verifies that every content pack, gameplay service and
    ///     reused engine module is present, valid and reachable so the sample can be validated end to
    ///     end from its Debug validation panel or the <c>ALIS_RTS_DEBUG_VALIDATE</c> environment flag.
    ///     Release builds return an empty list and never expose the panel.
    /// </summary>
    public static class DebugValidation
    {
        /// <summary>Stable identifiers of all checks in display order.</summary>
        public static readonly string[] CheckIds =
        {
            "data", "missions", "factions", "progression", "localization", "wiki", "maps", "testing",
            "determinism", "save", "audio", "input", "graphics", "network", "cinematics"
        };

        /// <summary>Total number of validation checks.</summary>
        public const int TotalChecks = 15;

        /// <summary>Runs every validation check. Release builds return an empty list.</summary>
        /// <param name="database">Loaded game database.</param>
        /// <returns>Check results in <see cref="CheckIds" /> order, or empty in Release.</returns>
        public static List<DebugCheckResult> Run(GameDatabase database)
        {
            List<DebugCheckResult> results = new List<DebugCheckResult>();
#if !DEBUG
            return results;
#else
            results.Add(CheckData(database));
            results.Add(CheckMissions(database));
            results.Add(CheckFactions(database));
            results.Add(CheckProgression(database));
            results.Add(CheckLocalization(database));
            results.Add(CheckWiki(database));
            results.Add(CheckMaps(database));
            results.Add(CheckTestingGrounds(database));
            results.Add(CheckDeterminism(database));
            results.Add(CheckSaveRoundtrip(database));
            results.Add(CheckAudio());
            results.Add(CheckInputBindings());
            results.Add(CheckGraphicsOptions());
            results.Add(CheckNetworkProtocol());
            results.Add(CheckCinematics());
            return results;
#endif
        }

        /// <summary>
        /// Results the id
        /// </summary>
        /// <param name="id">The id</param>
        /// <param name="passed">The passed</param>
        /// <param name="detail">The detail</param>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult Result(string id, bool passed, string detail)
        {
            return new DebugCheckResult { Id = id, Passed = passed, Detail = detail };
        }

        /// <summary>
        /// Checks the data using the specified database
        /// </summary>
        /// <param name="database">The database</param>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult CheckData(GameDatabase database)
        {
            if (database == null)
            {
                return Result("data", false, "database is null");
            }

            List<string> errors = database.Validate();
            bool passed = errors.Count == 0 && database.Factions.Count == 3 &&
                          database.Units.Count > 0 && database.Buildings.Count > 0 &&
                          database.Techs.Count > 0 && database.Equipment.Count > 0;
            string detail = $"{database.Factions.Count} factions, {database.Units.Count} units, " +
                            $"{database.Buildings.Count} buildings, {database.Techs.Count} techs, " +
                            $"{database.Equipment.Count} equipment" +
                            (errors.Count > 0 ? $", errors={errors.Count}: {errors[0]}" : string.Empty);
            return Result("data", passed, detail);
        }

        /// <summary>
        /// Checks the missions using the specified database
        /// </summary>
        /// <param name="database">The database</param>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult CheckMissions(GameDatabase database)
        {
            if (database == null)
            {
                return Result("missions", false, "database is null");
            }

            List<MissionInfo> infos = new List<MissionInfo>();
            infos.AddRange(MissionCatalog.Missions);
            infos.AddRange(MissionCatalog.CustomTemplates);
            infos.AddRange(MissionCatalog.SpecialTemplates);
            int valid = 0;
            string firstError = string.Empty;
            for (int i = 0; i < infos.Count; i++)
            {
                try
                {
                    MissionDef mission = GameDatabase.LoadMission(infos[i].Id);
                    List<string> errors = database.ValidateMission(mission);
                    if (errors.Count == 0)
                    {
                        valid++;
                    }
                    else if (string.IsNullOrEmpty(firstError))
                    {
                        firstError = infos[i].Id + ": " + errors[0];
                    }
                }
                catch (Exception exception)
                {
                    if (string.IsNullOrEmpty(firstError))
                    {
                        firstError = infos[i].Id + ": " + exception.Message;
                    }
                }
            }

            string detail = $"{valid}/{infos.Count} mission templates validated" +
                            (string.IsNullOrEmpty(firstError) ? string.Empty : "; " + firstError);
            return Result("missions", infos.Count > 0 && valid == infos.Count, detail);
        }

        /// <summary>
        /// Checks the factions using the specified database
        /// </summary>
        /// <param name="database">The database</param>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult CheckFactions(GameDatabase database)
        {
            if (database == null)
            {
                return Result("factions", false, "database is null");
            }

            bool passed = database.Factions.Count == 3;
            for (int i = 0; i < database.Factions.Count; i++)
            {
                FactionDef faction = database.Factions[i];
                bool hasUnits = database.Units.Any(unit => unit.Faction == faction.Id);
                bool hasBuildings = database.Buildings.Any(building => building.Faction == faction.Id);
                bool hasBuildable = database.Buildings.Any(building => building.Faction == faction.Id && building.Buildable);
                passed &= hasUnits && hasBuildings && hasBuildable;
            }

            string detail = string.Join(", ", database.Factions.Select(faction =>
                $"{faction.Id}: {database.Units.Count(unit => unit.Faction == faction.Id)} units/" +
                $"{database.Buildings.Count(building => building.Faction == faction.Id)} buildings"));
            return Result("factions", passed, detail);
        }

        /// <summary>
        /// Checks the progression using the specified database
        /// </summary>
        /// <param name="database">The database</param>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult CheckProgression(GameDatabase database)
        {
            if (database == null)
            {
                return Result("progression", false, "database is null");
            }

            PlayerProfile profile = new PlayerProfile();
            for (int i = 0; i < MissionCatalog.Missions.Count; i++)
            {
                MissionInfo mission = MissionCatalog.Missions[i];
                profile.CompletedMissions.Add(mission.Id);
                profile.MissionBestStars[mission.Id] = MissionStars.Max;
            }

            bool campaigns = true;
            bool specialMaps = true;
            for (int i = 0; i < CampaignRewardCatalog.Campaigns.Length; i++)
            {
                CampaignRewardInfo reward = CampaignRewardCatalog.Campaigns[i];
                campaigns &= CampaignProgress.IsCampaignCompleted(profile, reward.CampaignIndex);
                specialMaps &= CampaignProgress.IsSpecialMapUnlocked(profile, reward.SpecialMapId);
                specialMaps &= CampaignProgress.IsUnitUnlocked(profile, reward.SpecialUnitId);
                specialMaps &= CampaignProgress.IsUnitUnlocked(profile, reward.UniqueUnitId);
            }

            int unlockedUnits = CampaignProgress.UnlockedUnitIds(profile).Count;
            int expectedUnits = CampaignRewardCatalog.AllGatedUnitIds().Count;
            bool debugSelectable = MissionCatalog.Missions.All(mission =>
                                      MissionCatalog.IsSelectable(GameBuild.UnlockAllContent, profile, mission.Id)) &&
                                  FrontEndCatalog.AllMaps.All(map =>
                                      GameBuild.UnlockAllContent || map.IsUnlocked(profile));
            bool passed = campaigns && specialMaps && unlockedUnits == expectedUnits && debugSelectable;
            string detail = $"campaigns={CampaignRewardCatalog.Campaigns.Length}, specialMaps={CampaignRewardCatalog.Campaigns.Length}, " +
                            $"unlockedUnits={unlockedUnits}/{expectedUnits}, debugSelectable={debugSelectable}";
            return Result("progression", passed, detail);
        }

        /// <summary>
        /// Checks the localization using the specified database
        /// </summary>
        /// <param name="database">The database</param>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult CheckLocalization(GameDatabase database)
        {
            if (database == null)
            {
                return Result("localization", false, "database is null");
            }

            IReadOnlyDictionary<string, string> english = Loc.Table(Language.English);
            IReadOnlyDictionary<string, string> spanish = Loc.Table(Language.Spanish);
            IReadOnlyDictionary<string, string> french = Loc.Table(Language.French);
            int missing = 0;
            foreach (string key in english.Keys)
            {
                if (!spanish.ContainsKey(key) || !french.ContainsKey(key))
                {
                    missing++;
                }
            }

            bool panelKeys = Loc.HasKey("debug.panel.title") && Loc.HasKey("debug.panel.run") &&
                             Loc.HasKey("debug.panel.close") && Loc.HasKey("debug.panel.summary");
            bool missionText = database.Units.All(unit => unit.Name != null &&
                                                           !string.IsNullOrWhiteSpace(unit.Name.Resolve()));
            bool passed = english.Count > 0 && english.Count == spanish.Count && english.Count == french.Count &&
                          missing == 0 && panelKeys && missionText;
            string detail = $"{english.Count}/{spanish.Count}/{french.Count} keys EN/ES/FR, missing={missing}, " +
                            $"panelKeys={panelKeys}";
            return Result("localization", passed, detail);
        }

        /// <summary>
        /// Checks the wiki using the specified database
        /// </summary>
        /// <param name="database">The database</param>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult CheckWiki(GameDatabase database)
        {
            if (database == null)
            {
                return Result("wiki", false, "database is null");
            }

            int total = 0;
            bool passed = true;
            for (int category = 0; category < WikiCatalog.CategoryCount; category++)
            {
                List<WikiEntry> entries = WikiCatalog.Build(database, category);
                total += entries.Count;
                passed &= entries.Count > 0;
                for (int i = 0; i < entries.Count; i++)
                {
                    passed &= !string.IsNullOrEmpty(entries[i].Name) && !entries[i].Name.StartsWith("!", StringComparison.Ordinal);
                }
            }

            passed &= total >= 193;
            string detail = $"{total} entries in {WikiCatalog.CategoryCount} categories";
            return Result("wiki", passed, detail);
        }

        /// <summary>
        /// Checks the maps using the specified database
        /// </summary>
        /// <param name="database">The database</param>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult CheckMaps(GameDatabase database)
        {
            bool passed = FrontEndCatalog.Campaigns.Length == 3 &&
                          FrontEndCatalog.MapCount == FrontEndCatalog.DistinctCustomMapCount();
            for (int i = 0; i < FrontEndCatalog.AllMaps.Length; i++)
            {
                CustomMapInfo map = FrontEndCatalog.AllMaps[i];
                passed &= map.Players >= 2 && MissionCatalog.HasTemplate(map.MissionId);
            }

#if DEBUG
            passed &= FrontEndCatalog.DebugMaps.Length == 1 &&
                      FrontEndCatalog.FindMapByTemplate(MissionCatalog.TestingGroundsId) != null &&
                      MissionCatalog.HasTemplate(MissionCatalog.TestingGroundsId);
#endif

            string detail = $"{FrontEndCatalog.MapCount} custom maps ({FrontEndCatalog.DebugMaps.Length} debug-only), " +
                            $"{FrontEndCatalog.Campaigns.Length} campaigns";
            return Result("maps", passed, detail);
        }

        /// <summary>
        /// Checks the testing grounds using the specified database
        /// </summary>
        /// <param name="database">The database</param>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult CheckTestingGrounds(GameDatabase database)
        {
#if DEBUG
            if (database == null)
            {
                return Result("testing", false, "database is null");
            }

            string[] factions = { "lacedaemonians", "persians", "egyptians" };
            bool passed = FrontEndCatalog.DebugMaps.Length == 1 &&
                          FrontEndCatalog.FindMapByTemplate(MissionCatalog.TestingGroundsId) != null;
            int units = 0;
            int buildings = 0;
            for (int i = 0; i < factions.Length && passed; i++)
            {
                MissionDef mission = SkirmishBuilder.Build(database, MissionCatalog.TestingGroundsId, factions[i],
                    "normal", 0, 0);
                List<string> errors = database.ValidateMission(mission);
                passed &= errors.Count == 0 && mission.Players.Count > 0 && mission.Players[0].Faction == factions[i];
                if (!passed)
                {
                    break;
                }

                SimWorld world = SimWorld.Create(database, mission, 123456789UL);
                units += world.Units.Count;
                buildings += world.Buildings.Count;
                PlayerState human = world.Player(world.LocalPlayerId);
                world.UnlockAllContentForTesting(human);
                int expectedUnits = database.Units.Count(unit => unit.Faction == factions[i]);
                int expectedBuildings = database.Buildings.Count(building => building.Faction == factions[i]);
                passed &= world.Units.Count(unit => unit.OwnerId == world.LocalPlayerId) >= expectedUnits;
                passed &= world.Buildings.Count(building => building.OwnerId == world.LocalPlayerId) >= expectedBuildings;
                passed &= human.Techs.Count == database.Techs.Count &&
                          human.AvailableEquipment.Count == database.Equipment.Count &&
                          CampaignRewardCatalog.AllGatedUnitIds().Where(id =>
                              database.TryUnit(id, out UnitDef def) && def.Faction == factions[i])
                              .All(id => human.UnlockedUnits.Contains(id));
            }

            string detail = $"3 factions, {buildings} buildings, {units} units, unlock-all rosters" +
                            (passed ? string.Empty : " (failed)");
            return Result("testing", passed, detail);
#else
            return Result("testing", false, "not a Debug build");
#endif
        }

        /// <summary>
        /// Checks the determinism using the specified database
        /// </summary>
        /// <param name="database">The database</param>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult CheckDeterminism(GameDatabase database)
        {
            if (database == null)
            {
                return Result("determinism", false, "database is null");
            }

            SimWorld first = SimWorld.Create(database, GameDatabase.LoadMission(MissionCatalog.DefaultId), 20261220UL);
            SimWorld second = SimWorld.Create(database, GameDatabase.LoadMission(MissionCatalog.DefaultId), 20261220UL);
            for (int i = 0; i < 30; i++)
            {
                first.Step();
                second.Step();
            }

            string firstHash = SimHash.ComputeHex(first);
            string secondHash = SimHash.ComputeHex(second);
            bool passed = firstHash == secondHash && first.Tick == second.Tick;
            return Result("determinism", passed, $"30 ticks, {firstHash} == {secondHash}");
        }

        /// <summary>
        /// Checks the save roundtrip using the specified database
        /// </summary>
        /// <param name="database">The database</param>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult CheckSaveRoundtrip(GameDatabase database)
        {
            if (database == null)
            {
                return Result("save", false, "database is null");
            }

            try
            {
                MissionDef mission = GameDatabase.LoadMission(MissionCatalog.DefaultId);
                SimWorld world = SimWorld.Create(database, mission, 20261220UL);
                for (int i = 0; i < 10; i++)
                {
                    world.Step();
                }

                SaveMetadata metadata = new SaveMetadata { MissionId = MissionCatalog.DefaultId };
                string json = SaveStore.SaveToJson(world, metadata, out string hash);
                SimWorld loaded = SaveStore.LoadFromJson(json, database, out SaveMetadata loadedMetadata);
                string loadedHash = SimHash.ComputeHex(loaded);
                bool passed = loadedHash == hash && loadedMetadata != null &&
                              loadedMetadata.MissionId == MissionCatalog.DefaultId;
                for (int i = 0; i < 10 && passed; i++)
                {
                    world.Step();
                    loaded.Step();
                }

                passed &= SimHash.ComputeHex(world) == SimHash.ComputeHex(loaded);
                return Result("save", passed, $"{hash} roundtrip + 10 ticks");
            }
            catch (Exception exception)
            {
                return Result("save", false, exception.Message);
            }
        }

        /// <summary>
        /// Checks the audio
        /// </summary>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult CheckAudio()
        {
            AudioLibrary library = AudioCatalog.BuildLibrary();
            AudioMixer mixer = new AudioMixer();
            AudioBus[] buses = { AudioBus.Master, AudioBus.Music, AudioBus.Ambience, AudioBus.Effects, AudioBus.Voices };
            bool busesValid = true;
            for (int i = 0; i < buses.Length; i++)
            {
                float volume = mixer.GetVolume(buses[i]);
                busesValid &= volume >= 0f && volume <= 1f;
            }

            bool passed = library.Count >= 289 && busesValid && AudioCatalog.UnitVoiceIds.Length == 67;
            return Result("audio", passed, $"{library.Count} clips, {buses.Length} buses, {AudioCatalog.UnitVoiceIds.Length} unit voices");
        }

        /// <summary>
        /// Checks the input bindings
        /// </summary>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult CheckInputBindings()
        {
            Dictionary<string, string> bindings = KeyBindingCatalog.DefaultBindings();
            bool passed = bindings.Count == KeyBindingCatalog.Actions.Length &&
                          KeyBindingCatalog.Actions.Length >= 19;
            for (int i = 0; i < KeyBindingCatalog.Actions.Length && passed; i++)
            {
                string action = KeyBindingCatalog.Actions[i];
                ConsoleKey key = KeyBindingCatalog.Resolve(bindings, action);
                passed &= bindings.ContainsKey(action) && key != ConsoleKey.NoName;
            }

            return Result("input", passed, $"{bindings.Count}/{KeyBindingCatalog.Actions.Length} remappable actions");
        }

        /// <summary>
        /// Checks the graphics options
        /// </summary>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult CheckGraphicsOptions()
        {
            bool passed = GraphicsOptions.Resolutions.Length >= 6 && GraphicsOptions.FpsLimits.Length == 3;
            for (int i = 0; i < GraphicsOptions.Resolutions.Length; i++)
            {
                passed &= GraphicsOptions.IsSupportedResolution(GraphicsOptions.Resolutions[i]);
            }

            for (int i = 0; i < GraphicsOptions.FpsLimits.Length; i++)
            {
                passed &= GraphicsOptions.IsSupportedFpsLimit(GraphicsOptions.FpsLimits[i]);
            }

            PlayerProfile profile = new PlayerProfile();
            GraphicsOptions.ApplyQualityPreset(profile, "low");
            passed &= profile.Quality == "low" && !profile.WaterReflections && !profile.ParticlesEnabled;
            GraphicsOptions.ApplyQualityPreset(profile, "high");
            passed &= profile.Quality == "high" && profile.WaterReflections && profile.WaterRefraction &&
                      profile.Brightness >= 0.6f && profile.Contrast >= 0.7f;
            PlayerProfile effects = new PlayerProfile
            {
                ParticleDensity = 99f,
                ParticleBudget = 99999,
                ShadowOffsetY = -99f,
                LightIntensity = 0f,
                NightDarkness = 99f
            };
            GraphicsOptions.NormalizeEffects(effects);
            passed &= effects.ParticleDensity == GraphicsOptions.ParticleDensityMax &&
                      effects.ParticleBudget == GraphicsOptions.ParticleBudgetMax &&
                      effects.ShadowOffsetY == GraphicsOptions.ShadowOffsetMin &&
                      effects.LightIntensity == GraphicsOptions.LightIntensityMin &&
                      effects.NightDarkness == GraphicsOptions.NightDarknessMax;
            return Result("graphics", passed,
                $"{GraphicsOptions.Resolutions.Length} resolutions, {GraphicsOptions.FpsLimits.Length} FPS caps, 3 presets, particle/shadow/light sliders");
        }

        /// <summary>
        /// Checks the network protocol
        /// </summary>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult CheckNetworkProtocol()
        {
            NetworkMatchConfig config = new NetworkMatchConfig
            {
                SessionId = "debug-session",
                GameName = "Debug Validation",
                MapIndex = 2,
                Difficulty = "hard"
            };
            config.Players.Add(new NetworkMatchPlayer
            {
                OwnerId = 0,
                PlayerId = "player-0",
                Name = "Tester",
                FactionIndex = 0,
                FactionId = "lacedaemonians",
                ColourIndex = 0,
                Team = 1,
                IsHuman = true,
                IsHost = true
            });
            string payload = NetworkProtocol.EncodeMatchConfig(config);
            bool decoded = NetworkProtocol.TryDecodeMatchConfig(payload, out NetworkMatchConfig roundtrip);
            bool passed = decoded && roundtrip.SessionId == config.SessionId &&
                          roundtrip.MapIndex == config.MapIndex && roundtrip.Players.Count == 1 &&
                          roundtrip.Players[0].FactionId == "lacedaemonians";
            return Result("network", passed, $"{payload.Length} bytes encoded/decoded");
        }

        /// <summary>
        /// Checks the cinematics
        /// </summary>
        /// <returns>The debug check result</returns>
        private static DebugCheckResult CheckCinematics()
        {
            CinematicCatalog catalog = CinematicCatalog.Default;
            int shots = catalog.AllShotIds().Count();
            bool passed = catalog.Campaigns.Count == 3 && catalog.Missions.Count == 12 &&
                          catalog.Skirmish != null && shots >= 41 && catalog.Missions.All(mission =>
                              mission.Shots.Count > 0 && mission.Shots.All(shot =>
                                  Loc.HasKey(shot.Speaker) && Loc.HasKey(shot.Text)));
            CampaignDialogue dialogue = new CampaignDialogue();
            passed &= dialogue.StoryCount >= 4 && dialogue.Start("lacedaemonian") && dialogue.IsActive;
            dialogue.Cancel();
            return Result("cinematics", passed,
                $"{catalog.Campaigns.Count} campaigns, {catalog.Missions.Count} missions, {shots} shots, {dialogue.StoryCount} dialogues");
        }
    }
}
