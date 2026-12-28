//  --------------------------------------------------------------------------
//  File:CinematicCatalog.cs
//  Alis Sample RTS - data-driven cinematic scripts for campaigns, missions and skirmishes
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Aspect.Data.Json;
using Alis.Sample.Ancient.Wars.Sparta.Game.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Missions
{
    /// <summary>One directed camera shot with its narration line and transition settings.</summary>
    public sealed class CinematicShot
    {
        /// <summary>Stable line id also used as the voice-over file suffix.</summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>Localization key of the speaker label.</summary>
        public string Speaker { get; set; } = string.Empty;
        /// <summary>Localization key of the subtitle text.</summary>
        public string Text { get; set; } = string.Empty;
        /// <summary>Semantic camera anchor at the start of the shot.</summary>
        public string From { get; set; } = "map_overview";
        /// <summary>Semantic camera anchor at the end of the shot.</summary>
        public string To { get; set; } = "map_overview";
        /// <summary>Initial camera zoom.</summary>
        public float ZoomFrom { get; set; } = 1f;
        /// <summary>Final camera zoom.</summary>
        public float ZoomTo { get; set; } = 1f;
        /// <summary>Shot duration in seconds.</summary>
        public float Duration { get; set; } = 6f;
        /// <summary>Easing curve id (linear, easeIn, easeOut, easeInOut, smooth).</summary>
        public string Easing { get; set; } = "easeInOut";
        /// <summary>Atmospheric effect id used by the overlay and camera shake.</summary>
        public string Effect { get; set; } = "dawn";
    }

    /// <summary>A named sequence of cinematic shots (campaign prologue, mission intro or skirmish).</summary>
    public sealed class CinematicSequence
    {
        /// <summary>Sequence id (campaign id, mission id or skirmish).</summary>
        public string Id { get; set; } = string.Empty;
        /// <summary>Campaign id that owns the sequence.</summary>
        public string Campaign { get; set; } = string.Empty;
        /// <summary>Localization key of the sequence title.</summary>
        public string Title { get; set; } = string.Empty;
        /// <summary>Localization key of the sequence subtitle.</summary>
        public string Subtitle { get; set; } = string.Empty;
        /// <summary>Adaptive loading music state for the sequence.</summary>
        public string Music { get; set; } = "loading.thermopylae";
        /// <summary>Reference artwork used for stills or fallback screens.</summary>
        public string Art { get; set; } = "ui_loading_thermopylae.bmp";
        /// <summary>Ordered shots of the sequence.</summary>
        public List<CinematicShot> Shots { get; set; } = new List<CinematicShot>();
    }

    /// <summary>
    ///     Loads and indexes <c>cinematics.json</c> using the AOT-safe <see cref="JsonDocument" />
    ///     helpers. Every mission has its own three-shot cinematic; each campaign has a prologue
    ///     played before its first episode; skirmishes use a short generic battle intro.
    /// </summary>
    public sealed class CinematicCatalog
    {
        /// <summary>
        /// The campaign order
        /// </summary>
        private static readonly string[] CampaignOrder = { "lacedaemonian", "persian", "egyptian" };

        /// <summary>
        /// The ordinal
        /// </summary>
        private readonly Dictionary<string, CinematicSequence> _campaigns = new Dictionary<string, CinematicSequence>(StringComparer.Ordinal);
        /// <summary>
        /// The ordinal
        /// </summary>
        private readonly Dictionary<string, CinematicSequence> _missions = new Dictionary<string, CinematicSequence>(StringComparer.Ordinal);
        /// <summary>
        /// The cinematic sequence
        /// </summary>
        private readonly List<CinematicSequence> _missionList = new List<CinematicSequence>();
        /// <summary>
        /// The cinematic sequence
        /// </summary>
        private readonly List<CinematicSequence> _campaignList = new List<CinematicSequence>();
        /// <summary>
        /// The skirmish
        /// </summary>
        private CinematicSequence _skirmish;

        /// <summary>Shared catalogue loaded from the embedded data file.</summary>
        public static CinematicCatalog Default { get; } = new CinematicCatalog();

        /// <summary>Creates the catalogue from the embedded cinematics resource.</summary>
        public CinematicCatalog() : this(GameDatabase.ReadEmbeddedResource("cinematics.json"))
        {
        }

        /// <summary>Creates the catalogue from raw JSON (used by tests and tools).</summary>
        /// <param name="json">JSON document content.</param>
        public CinematicCatalog(string json)
        {
            Load(json);
        }

        /// <summary>Loaded campaign sequences in canonical campaign order.</summary>
        public IReadOnlyList<CinematicSequence> Campaigns => _campaignList;

        /// <summary>Loaded mission sequences in mission catalogue order.</summary>
        public IReadOnlyList<CinematicSequence> Missions => _missionList;

        /// <summary>Generic skirmish sequence, or null when absent.</summary>
        public CinematicSequence Skirmish => _skirmish;

        /// <summary>All shot ids present in the catalogue (used to register voice clips).</summary>
        public IEnumerable<string> AllShotIds()
        {
            for (int i = 0; i < _campaignList.Count; i++)
            {
                foreach (CinematicShot shot in _campaignList[i].Shots)
                {
                    yield return shot.Id;
                }
            }

            for (int i = 0; i < _missionList.Count; i++)
            {
                foreach (CinematicShot shot in _missionList[i].Shots)
                {
                    yield return shot.Id;
                }
            }

            if (_skirmish != null)
            {
                foreach (CinematicShot shot in _skirmish.Shots)
                {
                    yield return shot.Id;
                }
            }
        }

        /// <summary>Returns one campaign sequence by id, or null when unknown.</summary>
        /// <param name="campaignId">Campaign/faction id.</param>
        /// <returns>The campaign sequence or null.</returns>
        public CinematicSequence FindCampaign(string campaignId)
        {
            return !string.IsNullOrEmpty(campaignId) && _campaigns.TryGetValue(campaignId, out CinematicSequence sequence)
                ? sequence
                : null;
        }

        /// <summary>Returns one mission sequence by id, or null when unknown.</summary>
        /// <param name="missionId">Mission catalog id.</param>
        /// <returns>The mission sequence or null.</returns>
        public CinematicSequence FindMission(string missionId)
        {
            return !string.IsNullOrEmpty(missionId) && _missions.TryGetValue(missionId, out CinematicSequence sequence)
                ? sequence
                : null;
        }

        /// <summary>
        ///     Builds the playback sequence for a mission (prepending its campaign prologue on the
        ///     first episode of the campaign) or for a generated skirmish.
        /// </summary>
        /// <param name="missionId">Mission catalog id or "skirmish".</param>
        /// <param name="skirmish">True for a generated skirmish battle.</param>
        /// <param name="includeCampaignPrologue">True to prepend the campaign prologue on episode one.</param>
        /// <returns>A sequence containing the ordered shots, or null when nothing matches.</returns>
        public CinematicSequence BuildForMission(string missionId, bool skirmish, bool includeCampaignPrologue = true)
        {
            if (skirmish)
            {
                return _skirmish;
            }

            CinematicSequence mission = FindMission(missionId);
            if (mission == null)
            {
                return null;
            }

            if (!includeCampaignPrologue || MissionCatalog.Find(missionId)?.Order != 0)
            {
                return mission;
            }

            CinematicSequence campaign = FindCampaign(mission.Campaign);
            if (campaign == null || campaign.Shots.Count == 0)
            {
                return mission;
            }

            CinematicSequence combined = new CinematicSequence
            {
                Id = mission.Id,
                Campaign = mission.Campaign,
                Title = mission.Title,
                Subtitle = mission.Subtitle,
                Music = mission.Music,
                Art = mission.Art,
                Shots = new List<CinematicShot>()
            };
            combined.Shots.AddRange(campaign.Shots);
            combined.Shots.AddRange(mission.Shots);
            return combined;
        }

        /// <summary>Normalizes a language code to en, es or fr.</summary>
        /// <param name="language">Language code.</param>
        /// <returns>Normalized code.</returns>
        public static string NormalizeLanguage(string language)
        {
            if (string.Equals(language, "es", StringComparison.OrdinalIgnoreCase))
            {
                return "es";
            }

            if (string.Equals(language, "fr", StringComparison.OrdinalIgnoreCase))
            {
                return "fr";
            }

            return "en";
        }

        /// <summary>Audio engine clip id for one localized cinematic line.</summary>
        /// <param name="lineId">Shot/line id.</param>
        /// <param name="language">Language code.</param>
        /// <returns>Stable clip id.</returns>
        public static string VoiceClipId(string lineId, string language)
        {
            return "cinematic." + lineId + "." + NormalizeLanguage(language);
        }

        /// <summary>Asset-pack resource path for one localized cinematic line.</summary>
        /// <param name="lineId">Shot/line id.</param>
        /// <param name="language">Language code.</param>
        /// <returns>Resource path under Audio/Voice/Cinematics.</returns>
        public static string VoiceResource(string lineId, string language)
        {
            return "Audio/Voice/Cinematics/cine_" + lineId + "_" + NormalizeLanguage(language) + ".wav";
        }

        /// <summary>
        /// Loads the json
        /// </summary>
        /// <param name="json">The json</param>
        private void Load(string json)
        {
            using JsonDocument document = JsonDocument.Parse(json, JsonRead.DocumentOptions);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            if (JsonRead.TryGet(root, "campaigns", out JsonElement campaigns) && campaigns.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement element in campaigns.EnumerateArray())
                {
                    CinematicSequence sequence = ParseSequence(element, isCampaign: true);
                    if (sequence != null)
                    {
                        _campaigns[sequence.Id] = sequence;
                    }
                }
            }

            for (int i = 0; i < CampaignOrder.Length; i++)
            {
                if (_campaigns.TryGetValue(CampaignOrder[i], out CinematicSequence campaign))
                {
                    _campaignList.Add(campaign);
                }
            }

            if (JsonRead.TryGet(root, "missions", out JsonElement missions) && missions.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement element in missions.EnumerateArray())
                {
                    CinematicSequence sequence = ParseSequence(element, isCampaign: false);
                    if (sequence != null)
                    {
                        _missions[sequence.Id] = sequence;
                    }
                }
            }

            for (int i = 0; i < MissionCatalog.Missions.Count; i++)
            {
                if (_missions.TryGetValue(MissionCatalog.Missions[i].Id, out CinematicSequence mission))
                {
                    _missionList.Add(mission);
                }
            }

            foreach (KeyValuePair<string, CinematicSequence> pair in _missions)
            {
                bool alreadyAdded = false;
                for (int i = 0; i < _missionList.Count; i++)
                {
                    if (ReferenceEquals(_missionList[i], pair.Value))
                    {
                        alreadyAdded = true;
                        break;
                    }
                }

                if (!alreadyAdded)
                {
                    _missionList.Add(pair.Value);
                }
            }

            if (JsonRead.TryGetObject(root, "skirmish", out JsonElement skirmish))
            {
                _skirmish = ParseSequence(skirmish, isCampaign: false);
            }
        }

        /// <summary>
        /// Parses the sequence using the specified element
        /// </summary>
        /// <param name="element">The element</param>
        /// <param name="isCampaign">The is campaign</param>
        /// <returns>The cinematic sequence</returns>
        private static CinematicSequence ParseSequence(JsonElement element, bool isCampaign)
        {
            string id = JsonRead.StringValue(element, "id");
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            CinematicSequence sequence = new CinematicSequence
            {
                Id = id,
                Campaign = JsonRead.StringValue(element, "campaign", isCampaign ? id : string.Empty),
                Title = JsonRead.StringValue(element, "title"),
                Subtitle = JsonRead.StringValue(element, "subtitle"),
                Music = JsonRead.StringValue(element, "music", "loading.thermopylae"),
                Art = JsonRead.StringValue(element, "art", "ui_loading_thermopylae.bmp")
            };

            if (JsonRead.TryGet(element, "shots", out JsonElement shots) && shots.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement shotElement in shots.EnumerateArray())
                {
                    string shotId = JsonRead.StringValue(shotElement, "id");
                    string text = JsonRead.StringValue(shotElement, "text");
                    if (string.IsNullOrEmpty(shotId) || string.IsNullOrEmpty(text))
                    {
                        continue;
                    }

                    sequence.Shots.Add(new CinematicShot
                    {
                        Id = shotId,
                        Speaker = JsonRead.StringValue(shotElement, "speaker", "dialogue.speaker.narrator"),
                        Text = text,
                        From = JsonRead.StringValue(shotElement, "from", "map_overview"),
                        To = JsonRead.StringValue(shotElement, "to", "map_overview"),
                        ZoomFrom = JsonRead.FloatValue(shotElement, "zoomFrom", 1f),
                        ZoomTo = JsonRead.FloatValue(shotElement, "zoomTo", 1f),
                        Duration = MathF.Max(0.5f, JsonRead.FloatValue(shotElement, "duration", 6f)),
                        Easing = JsonRead.StringValue(shotElement, "easing", "easeInOut"),
                        Effect = JsonRead.StringValue(shotElement, "effect", "dawn")
                    });
                }
            }

            return sequence.Shots.Count > 0 ? sequence : null;
        }
    }
}
