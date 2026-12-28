//  --------------------------------------------------------------------------
//  File:AudioCatalog.cs
//  Alis: Aegean Wars — original soundtrack, ambience, effects and voice catalogue
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Core.Audio;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Audio
{
    /// <summary>
    ///     Declarative audio catalogue of the sample. Every clip points to an original procedurally
    ///     synthesised WAV under <c>Assets/Audio</c> and declares its bus, base gain, retrigger
    ///     cooldown, concurrency limit and priority.
    /// </summary>
    public static class AudioCatalog
    {
        /// <summary>Music state names used by the adaptive director.</summary>
        public const string StateMenu = "menu";
        /// <summary>Campaign, custom game and front-end options theme.</summary>
        public const string StateCampaign = "campaign";
        /// <summary>Narrative loading theme for the Spartan campaign.</summary>
        public const string StateLoadingSparta = "loading.thermopylae";
        /// <summary>Narrative loading theme for the Persian campaign.</summary>
        public const string StateLoadingPersia = "loading.persia";
        /// <summary>Narrative loading theme for the Egyptian campaign.</summary>
        public const string StateLoadingEgypt = "loading.egypt";
        /// <summary>Calm exploration/economy battle music.</summary>
        public const string StateCalm = "calm";
        /// <summary>Tense skirmish battle music.</summary>
        public const string StateTense = "tense";
        /// <summary>Full war battle music.</summary>
        public const string StateWar = "war";
        /// <summary>Victory results music.</summary>
        public const string StateVictory = "victory";
        /// <summary>Defeat results music.</summary>
        public const string StateDefeat = "defeat";

        /// <summary>Names of the 67 unit definitions, in data order, that own a short selection voice clip.</summary>
        public static readonly string[] UnitVoiceIds =
        {
            "helot", "psiloi", "spartiate", "hoplite",
            "leonidas", "flute_player", "battering_ram", "persian_archer",
            "persian_spearman", "immortal", "healer", "persian_slave",
            "xerxes", "mystery", "fire_acolyte", "nubian_mercenary",
            "inaros", "pharaohs_guard", "egyptian_archer", "priest_of_horus",
            "priest_of_anubis", "priestess_of_bastet", "sacred_panther", "mighty_nadsez",
            "horse", "chariot", "battle_chariot", "siege_tower",
            "catapult", "barge", "bireme", "trireme",
            "siege_ladders", "stationary_shield", "stationary_bow", "kara",
            "noble", "racer", "armoured_racer", "camel",
            "elephant", "war_elephant", "bolt_thrower", "persian_siege_ladders",
            "persian_stationary_shield", "persian_stationary_bow", "persian_battering_ram", "persian_barge",
            "persian_light_ship", "persian_heavy_ship", "egyptian_horse", "heavy_battle_chariot",
            "stone_thrower", "egyptian_battering_ram", "egyptian_siege_ladders", "egyptian_stationary_shield",
            "egyptian_stationary_bow", "egyptian_barge", "egyptian_light_ship", "egyptian_heavy_ship",
            "persian_horse", "spartan_royal_guard", "persian_royal_cavalry", "egyptian_nile_guard",
            "spartan_myrmidon", "persian_savaran", "egyptian_royal_medjay"
        };

        /// <summary>Returns the catalogue id of a unit's short selection voice.</summary>
        /// <param name="unitId">Unit definition id.</param>
        /// <returns>Catalogue id such as <c>voice.unit.hoplite</c>.</returns>
        public static string UnitVoiceId(string unitId)
        {
            return string.IsNullOrWhiteSpace(unitId) ? string.Empty : "voice.unit." + unitId;
        }

        /// <summary>Returns the packed WAV resource path of a unit's short selection voice.</summary>
        /// <param name="unitId">Unit definition id.</param>
        /// <returns>Asset path under <c>Assets/Audio/Voice/Units</c>.</returns>
        public static string UnitVoiceResource(string unitId)
        {
            return string.IsNullOrWhiteSpace(unitId) ? string.Empty : "Audio/Voice/Units/voice_unit_" + unitId + ".wav";
        }

        /// <summary>Builds a library with every clip used by the sample.</summary>
        /// <returns>A fresh audio library.</returns>
        public static AudioLibrary BuildLibrary()
        {
            AudioLibrary library = new AudioLibrary();

            // ---- Adaptive music (looping, reserved high priority) ----------------
            Music(library, "music.menu", "music_menu.wav", 0.62f);
            Music(library, "music.campaign", "music_campaign.wav", 0.58f);
            Music(library, "music.loading.sparta", "music_loading_sparta.wav", 0.66f);
            Music(library, "music.loading.persia", "music_loading_persia.wav", 0.66f);
            Music(library, "music.loading.egypt", "music_loading_egypt.wav", 0.66f);
            Music(library, "music.calm", "music_calm.wav", 0.54f);
            Music(library, "music.tense", "music_tense.wav", 0.6f);
            Music(library, "music.war", "music_war.wav", 0.68f);
            Music(library, "music.victory", "music_victory.wav", 0.7f);
            Music(library, "music.defeat", "music_defeat.wav", 0.6f);

            // ---- Ambience beds ----------------------------------------------------
            library.Register("amb.coast", "Audio/Ambience/amb_coast.wav", AudioBus.Ambience, true, 0.62f, 0f, 1, 90);
            library.Register("amb.desert", "Audio/Ambience/amb_desert.wav", AudioBus.Ambience, true, 0.6f, 0f, 1, 90);
            library.Register("amb.nile", "Audio/Ambience/amb_nile.wav", AudioBus.Ambience, true, 0.6f, 0f, 1, 90);

            // ---- Interface and alerts -------------------------------------------
            Sfx(library, "ui.click", "ui_click.wav", 0.62f, 0.05f, 3, 20);
            Sfx(library, "ui.hover", "ui_hover.wav", 0.25f, 0.06f, 2, 5);
            Sfx(library, "ui.confirm", "ui_confirm.wav", 0.68f, 0.15f, 2, 25);
            Sfx(library, "ui.cancel", "ui_cancel.wav", 0.65f, 0.15f, 2, 25);
            Sfx(library, "ui.open", "ui_open.wav", 0.62f, 0.12f, 2, 22);
            Sfx(library, "ui.close", "ui_close.wav", 0.56f, 0.12f, 2, 22);
            Sfx(library, "ui.tab", "ui_tab.wav", 0.52f, 0.06f, 2, 18);
            Sfx(library, "ui.slider", "ui_slider.wav", 0.42f, 0.04f, 2, 15);
            Sfx(library, "ui.error", "ui_error.wav", 0.72f, 0.25f, 1, 30);
            Sfx(library, "ui.toggle", "ui_toggle.wav", 0.58f, 0.08f, 2, 18);
            Sfx(library, "alert.info", "alert_info.wav", 0.5f, 0.3f, 1, 35);
            Sfx(library, "alert.warning", "alert_warning.wav", 0.72f, 0.6f, 1, 45);
            Sfx(library, "alert.danger", "alert_danger.wav", 0.82f, 0.7f, 1, 55);
            Sfx(library, "wave.horn", "wave_horn.wav", 0.85f, 3f, 1, 60);
            Sfx(library, "objective.complete", "objective_complete.wav", 0.78f, 0.8f, 1, 55);
            Sfx(library, "minimap.ping", "minimap_ping.wav", 0.42f, 0.18f, 2, 20);

            // ---- Selection and orders -------------------------------------------
            Sfx(library, "select.unit", "select_unit.wav", 0.48f, 0.06f, 2, 18);
            Sfx(library, "select.building", "select_building.wav", 0.56f, 0.08f, 2, 18);
            Sfx(library, "select.hero", "select_hero.wav", 0.62f, 0.2f, 1, 24);
            Sfx(library, "select.enemy", "select_enemy.wav", 0.48f, 0.08f, 2, 16);
            Sfx(library, "order.move", "order_move.wav", 0.5f, 0.08f, 2, 18);
            Sfx(library, "order.attack", "order_attack.wav", 0.66f, 0.16f, 1, 28);
            Sfx(library, "order.patrol", "order_patrol.wav", 0.58f, 0.2f, 1, 24);
            Sfx(library, "order.stop", "order_stop.wav", 0.56f, 0.1f, 1, 20);
            Sfx(library, "order.stance", "order_stance.wav", 0.48f, 0.1f, 1, 18);
            Sfx(library, "order.formation", "order_formation.wav", 0.52f, 0.1f, 1, 18);
            Sfx(library, "order.gather", "order_gather.wav", 0.52f, 0.1f, 2, 18);
            Sfx(library, "order.build", "order_build.wav", 0.56f, 0.1f, 1, 20);
            Sfx(library, "order.rally", "order_rally.wav", 0.52f, 0.18f, 1, 18);
            Sfx(library, "order.weapon", "order_weapon.wav", 0.52f, 0.18f, 1, 18);
            Sfx(library, "order.queue", "order_queue.wav", 0.42f, 0.08f, 2, 16);

            // ---- Work, economy, construction and production ----------------------
            Sfx(library, "work.chop", "work_chop.wav", 0.42f, 0.16f, 2, 22);
            Sfx(library, "work.chop2", "work_chop2.wav", 0.42f, 0.16f, 2, 22);
            Sfx(library, "work.mine", "work_mine.wav", 0.48f, 0.16f, 2, 22);
            Sfx(library, "work.farm", "work_farm.wav", 0.38f, 0.2f, 2, 18);
            Sfx(library, "res.gold", "res_gold.wav", 0.55f, 0.1f, 2, 22);
            Sfx(library, "res.wood", "res_wood.wav", 0.5f, 0.1f, 2, 22);
            Sfx(library, "res.food", "res_food.wav", 0.45f, 0.1f, 2, 20);
            Sfx(library, "build.place", "build_place.wav", 0.72f, 0.12f, 1, 35);
            Sfx(library, "build.hammer", "build_hammer.wav", 0.42f, 0.08f, 3, 22);
            Sfx(library, "build.hammer2", "build_hammer2.wav", 0.42f, 0.08f, 3, 22);
            Sfx(library, "build.complete", "build_complete.wav", 0.78f, 0.35f, 1, 45);
            Sfx(library, "building.upgrade", "building_upgrade.wav", 0.74f, 0.5f, 1, 45);
            Sfx(library, "building.destroyed", "building_destroyed.wav", 0.85f, 0.45f, 1, 55);
            Sfx(library, "hit.building", "hit_building.wav", 0.55f, 0.08f, 3, 26);
            Sfx(library, "train.start", "train_start.wav", 0.5f, 0.12f, 1, 24);
            Sfx(library, "train.complete", "train_complete.wav", 0.62f, 0.25f, 1, 32);
            Sfx(library, "train.cancel", "train_cancel.wav", 0.48f, 0.12f, 1, 22);
            Sfx(library, "research.start", "research_start.wav", 0.48f, 0.12f, 1, 24);
            Sfx(library, "research.complete", "research_complete.wav", 0.68f, 0.3f, 1, 36);
            Sfx(library, "craft.start", "craft_start.wav", 0.56f, 0.12f, 1, 24);
            Sfx(library, "craft.complete", "craft_complete.wav", 0.68f, 0.3f, 1, 36);
            Sfx(library, "sell.loot", "sell_loot.wav", 0.56f, 0.12f, 1, 24);
            Sfx(library, "salvage", "salvage.wav", 0.5f, 0.14f, 2, 22);
            Sfx(library, "revive.hero", "revive_hero.wav", 0.84f, 0.8f, 1, 55);
            Sfx(library, "ability.hero", "ability_hero.wav", 0.84f, 0.7f, 1, 55);
            Sfx(library, "ability.support", "ability_support.wav", 0.74f, 0.7f, 1, 48);

            // ---- Combat ----------------------------------------------------------
            Sfx(library, "sword.clash1", "sword_clash1.wav", 0.52f, 0.08f, 3, 32);
            Sfx(library, "sword.clash2", "sword_clash2.wav", 0.52f, 0.08f, 3, 32);
            Sfx(library, "sword.clash3", "sword_clash3.wav", 0.52f, 0.08f, 3, 32);
            Sfx(library, "sword.hit", "sword_hit.wav", 0.5f, 0.06f, 4, 30);
            Sfx(library, "spear.hit", "spear_hit.wav", 0.5f, 0.06f, 4, 30);
            Sfx(library, "shield.block", "shield_block.wav", 0.5f, 0.07f, 3, 30);
            Sfx(library, "arrow.shot", "arrow_shot.wav", 0.46f, 0.06f, 3, 26);
            Sfx(library, "arrow.hit", "arrow_hit.wav", 0.46f, 0.05f, 4, 28);
            Sfx(library, "unit.death1", "unit_death1.wav", 0.56f, 0.14f, 2, 32);
            Sfx(library, "unit.death2", "unit_death2.wav", 0.56f, 0.14f, 2, 32);
            Sfx(library, "hero.death", "hero_death.wav", 0.82f, 0.5f, 1, 55);
            Sfx(library, "siege.ram", "siege_ram.wav", 0.68f, 0.16f, 2, 36);
            Sfx(library, "fire.crackle", "fire_crackle.wav", 0.32f, 0.4f, 1, 14);

            // ---- Voices ----------------------------------------------------------
            Voice(library, "voice.spartan.ack1", "voice_spartan_ack1.wav", 0.62f, 0.5f);
            Voice(library, "voice.spartan.ack2", "voice_spartan_ack2.wav", 0.62f, 0.5f);
            Voice(library, "voice.spartan.select", "voice_spartan_select.wav", 0.55f, 0.9f);
            Voice(library, "voice.spartan.attack", "voice_spartan_attack.wav", 0.68f, 0.8f);
            Voice(library, "voice.spartan.build", "voice_spartan_build.wav", 0.58f, 0.7f);
            Voice(library, "voice.persian.ack1", "voice_persian_ack1.wav", 0.62f, 0.5f);
            Voice(library, "voice.persian.ack2", "voice_persian_ack2.wav", 0.62f, 0.5f);
            Voice(library, "voice.persian.select", "voice_persian_select.wav", 0.55f, 0.9f);
            Voice(library, "voice.persian.attack", "voice_persian_attack.wav", 0.68f, 0.8f);
            Voice(library, "voice.egyptian.ack1", "voice_egyptian_ack1.wav", 0.62f, 0.5f);
            Voice(library, "voice.egyptian.ack2", "voice_egyptian_ack2.wav", 0.62f, 0.5f);
            Voice(library, "voice.egyptian.select", "voice_egyptian_select.wav", 0.55f, 0.9f);
            Voice(library, "voice.egyptian.attack", "voice_egyptian_attack.wav", 0.68f, 0.8f);
            Voice(library, "voice.hero.spartan", "voice_hero_spartan.wav", 0.72f, 1.0f);
            Voice(library, "voice.hero.persian", "voice_hero_persian.wav", 0.72f, 1.0f);
            Voice(library, "voice.hero.egyptian", "voice_hero_egyptian.wav", 0.72f, 1.0f);
            for (int i = 0; i < UnitVoiceIds.Length; i++)
            {
                UnitVoice(library, UnitVoiceIds[i]);
            }

            RegisterCinematicNarration(library);

            return library;
        }

        /// <summary>Maps every logical music state to its loop clip.</summary>
        /// <param name="director">Music director to configure.</param>
        public static void MapMusic(MusicDirector director)
        {
            director.Map(StateMenu, "music.menu");
            director.Map(StateCampaign, "music.campaign");
            director.Map(StateLoadingSparta, "music.loading.sparta");
            director.Map(StateLoadingPersia, "music.loading.persia");
            director.Map(StateLoadingEgypt, "music.loading.egypt");
            director.Map(StateCalm, "music.calm");
            director.Map(StateTense, "music.tense");
            director.Map(StateWar, "music.war");
            director.Map(StateVictory, "music.victory");
            director.Map(StateDefeat, "music.defeat");
        }

        /// <summary>Returns the music state used on the narrative loading screen for a mission.</summary>
        /// <param name="missionId">Mission catalog id.</param>
        /// <returns>Music state constant.</returns>
        public static string LoadingMusicState(string missionId)
        {
            if (!string.IsNullOrEmpty(missionId))
            {
                if (missionId.StartsWith("persia", StringComparison.OrdinalIgnoreCase)) return StateLoadingPersia;
                if (missionId.StartsWith("egypt", StringComparison.OrdinalIgnoreCase)) return StateLoadingEgypt;
            }

            return StateLoadingSparta;
        }

        /// <summary>Returns the loading music state for a campaign/faction index.</summary>
        /// <param name="campaignIndex">0 Sparta, 1 Persia, 2 Egypt.</param>
        /// <returns>Music state constant.</returns>
        public static string LoadingMusicStateForCampaign(int campaignIndex)
        {
            switch (((campaignIndex % 3) + 3) % 3)
            {
                case 1: return StateLoadingPersia;
                case 2: return StateLoadingEgypt;
                default: return StateLoadingSparta;
            }
        }

        /// <summary>Returns the ambience clip used by a mission's environment.</summary>
        /// <param name="missionId">Mission catalog id.</param>
        /// <returns>Ambience clip id.</returns>
        public static string AmbienceForMission(string missionId)
        {
            switch (missionId)
            {
                case "persia": return "amb.desert";
                case "egypt": return "amb.nile";
                default: return "amb.coast";
            }
        }

        /// <summary>Returns the voice suffix (spartan, persian or egyptian) for a campaign/faction index.</summary>
        /// <param name="factionIndex">0 Spartans, 1 Persians, 2 Egyptians.</param>
        /// <returns>Voice id suffix.</returns>
        public static string VoiceSuffix(int factionIndex)
        {
            switch (((factionIndex % 3) + 3) % 3)
            {
                case 1: return "persian";
                case 2: return "egyptian";
                default: return "spartan";
            }
        }

        /// <summary>
        /// Musics the library
        /// </summary>
        /// <param name="library">The library</param>
        /// <param name="id">The id</param>
        /// <param name="file">The file</param>
        /// <param name="baseVolume">The base volume</param>
        private static void Music(AudioLibrary library, string id, string file, float baseVolume)
        {
            library.Register(id, "Audio/Music/" + file, AudioBus.Music, true, baseVolume, 0f, 2, 100);
        }

        /// <summary>
        /// Sfxes the library
        /// </summary>
        /// <param name="library">The library</param>
        /// <param name="id">The id</param>
        /// <param name="file">The file</param>
        /// <param name="baseVolume">The base volume</param>
        /// <param name="cooldown">The cooldown</param>
        /// <param name="maxInstances">The max instances</param>
        /// <param name="priority">The priority</param>
        private static void Sfx(AudioLibrary library, string id, string file, float baseVolume, float cooldown, int maxInstances, int priority)
        {
            library.Register(id, "Audio/Sfx/" + file, AudioBus.Effects, false, baseVolume, cooldown, maxInstances, priority);
        }

        /// <summary>
        /// Voices the library
        /// </summary>
        /// <param name="library">The library</param>
        /// <param name="id">The id</param>
        /// <param name="file">The file</param>
        /// <param name="baseVolume">The base volume</param>
        /// <param name="cooldown">The cooldown</param>
        private static void Voice(AudioLibrary library, string id, string file, float baseVolume, float cooldown)
        {
            library.Register(id, "Audio/Voice/" + file, AudioBus.Voices, false, baseVolume, cooldown, 2, 45);
        }

        /// <summary>
        /// Units the voice using the specified library
        /// </summary>
        /// <param name="library">The library</param>
        /// <param name="unitId">The unit id</param>
        private static void UnitVoice(AudioLibrary library, string unitId)
        {
            library.Register(UnitVoiceId(unitId), UnitVoiceResource(unitId), AudioBus.Voices, false, 0.5f, 9f, 1, 45);
        }

        /// <summary>
        /// Registers the cinematic narration using the specified library
        /// </summary>
        /// <param name="library">The library</param>
        private static void RegisterCinematicNarration(AudioLibrary library)
        {
            HashSet<string> registered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string shotId in CinematicCatalog.Default.AllShotIds())
            {
                if (string.IsNullOrEmpty(shotId))
                {
                    continue;
                }

                string[] languages = { "en", "es", "fr" };
                for (int i = 0; i < languages.Length; i++)
                {
                    string language = languages[i];
                    string clipId = CinematicCatalog.VoiceClipId(shotId, language);
                    if (!registered.Add(clipId))
                    {
                        continue;
                    }

                    library.Register(clipId, CinematicCatalog.VoiceResource(shotId, language), AudioBus.Voices, false, 0.94f, 0.08f, 1, 75);
                }
            }
        }
    }
}
