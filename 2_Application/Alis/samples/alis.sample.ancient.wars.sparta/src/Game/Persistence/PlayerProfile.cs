using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Persistence
{
    /// <summary>Serializable player profile: options and campaign progress.</summary>
    public sealed class PlayerProfile
    {
        /// <summary>Display name of the active local profile.</summary>
        public string ProfileName { get; set; } = "Player";

        /// <summary>Language code ("en", "es" or "fr").</summary>
        public string Language { get; set; } = "en";

        /// <summary>Default AI difficulty ("easy", "normal" or "hard").</summary>
        public string Difficulty { get; set; } = "normal";

        /// <summary>True to always show health bars for visible entities.</summary>
        public bool AlwaysShowHealthBars { get; set; }

        /// <summary>Screen brightness multiplier in [0.6, 1.4].</summary>
        public float Brightness { get; set; } = 1f;

        /// <summary>Camera pan speed multiplier in [0.5, 2].</summary>
        public float CameraPanSpeed { get; set; } = 1f;

        /// <summary>Keyboard and edge-scroll camera speed multiplier in [0.5, 2].</summary>
        public float CameraKeySpeed { get; set; } = 1f;

        /// <summary>Mouse drag and wheel camera sensitivity multiplier in [0.5, 2].</summary>
        public float MouseSensitivity { get; set; } = 1f;

        /// <summary>Selected LAN adapter label ("Auto", "Ethernet" or "Wi-Fi").</summary>
        public string NetworkAdapter { get; set; } = "Auto";

        /// <summary>Selected LAN port (47624, 2302 or 7777).</summary>
        public int NetworkPort { get; set; } = 47624;

        /// <summary>Graphics quality label ("low", "medium" or "high").</summary>
        public string Quality { get; set; } = "high";

        /// <summary>Display resolution label ("1280x720", "1600x900" or "1920x1080") used in windowed mode.</summary>
        public string Resolution { get; set; } = "1280x720";

        /// <summary>True to run in a resizable window; false (default) opens the game in fullscreen.</summary>
        public bool Windowed { get; set; }

        /// <summary>Frame-rate cap in frames per second (30, 60 or 120).</summary>
        public int FpsLimit { get; set; } = 60;

        /// <summary>Visual contrast multiplier in [0.7, 1.3].</summary>
        public float Contrast { get; set; } = 1f;

        /// <summary>Shadow quality label ("low", "medium" or "high").</summary>
        public string ShadowsQuality { get; set; } = "high";

        /// <summary>True to draw water reflections.</summary>
        public bool WaterReflections { get; set; } = true;

        /// <summary>True to draw water refraction.</summary>
        public bool WaterRefraction { get; set; } = true;

        /// <summary>True to draw dynamic lights and building glow.</summary>
        public bool DynamicLights { get; set; } = true;

        /// <summary>True to draw footprints and wakes.</summary>
        public bool Footprints { get; set; } = true;

        /// <summary>True to emit procedural particles and weather effects.</summary>
        public bool ParticlesEnabled { get; set; } = true;

        /// <summary>Particle emission density multiplier in [0.25, 2] (1 = authored counts).</summary>
        public float ParticleDensity { get; set; } = 1f;

        /// <summary>Particle diameter multiplier in [0.5, 2] (1 = authored sizes).</summary>
        public float ParticleSize { get; set; } = 1f;

        /// <summary>Particle lifetime multiplier in [0.5, 2] (1 = authored durations).</summary>
        public float ParticleLifetime { get; set; } = 1f;

        /// <summary>Particle initial speed multiplier in [0.5, 2] (1 = authored speeds).</summary>
        public float ParticleSpeed { get; set; } = 1f;

        /// <summary>Particle opacity multiplier in [0.2, 1.5] (1 = authored colors).</summary>
        public float ParticleOpacity { get; set; } = 1f;

        /// <summary>Maximum live particles in [200, 5000].</summary>
        public int ParticleBudget { get; set; } = 1800;

        /// <summary>Wind influence multiplier in [0, 2] applied to smoke, embers and leaves.</summary>
        public float ParticleWind { get; set; } = 1f;

        /// <summary>Ground shadow opacity multiplier in [0.2, 2] (1 = authored opacity).</summary>
        public float ShadowOpacity { get; set; } = 1f;

        /// <summary>Ground shadow softness multiplier in [0.25, 2] (1 = authored softness).</summary>
        public float ShadowSoftness { get; set; } = 1f;

        /// <summary>Ground shadow size multiplier in [0.5, 2] (1 = authored footprint).</summary>
        public float ShadowSize { get; set; } = 1f;

        /// <summary>Horizontal sun/shadow offset in [-1, 1] (fraction of shadow width).</summary>
        public float ShadowOffsetX { get; set; }

        /// <summary>Vertical sun/shadow offset in [-1, 1] (fraction of shadow height).</summary>
        public float ShadowOffsetY { get; set; }

        /// <summary>Dynamic light intensity multiplier in [0.25, 2.5] (1 = authored brightness).</summary>
        public float LightIntensity { get; set; } = 1f;

        /// <summary>Dynamic light radius multiplier in [0.5, 2] (1 = authored glow size).</summary>
        public float LightRadius { get; set; } = 1f;

        /// <summary>Dynamic light flicker amplitude in [0, 2] (0 = steady glow).</summary>
        public float LightFlicker { get; set; } = 1f;

        /// <summary>Night tint and night-light darkness multiplier in [0, 2] (1 = authored night).</summary>
        public float NightDarkness { get; set; } = 1f;

        /// <summary>Terrain texture quality ("low", "medium" or "high").</summary>
        public string TerrainTextureQuality { get; set; } = "high";

        /// <summary>Object and building texture quality ("low", "medium" or "high").</summary>
        public string ObjectTextureQuality { get; set; } = "high";

        /// <summary>Actor and unit texture quality ("low", "medium" or "high").</summary>
        public string ActorTextureQuality { get; set; } = "high";

        /// <summary>Last selected mission id.</summary>
        public string SelectedMission { get; set; } = MissionCatalog.DefaultId;

        /// <summary>Mission ids completed with victory at least once.</summary>
        public List<string> CompletedMissions { get; set; } = new List<string>();

        /// <summary>Best star rating (0-3) achieved in each campaign mission.</summary>
        public Dictionary<string, int> MissionBestStars { get; set; } = new Dictionary<string, int>();

        /// <summary>Master audio volume in [0, 1].</summary>
        public float MasterVolume { get; set; } = 0.9f;

        /// <summary>Music volume in [0, 1].</summary>
        public float MusicVolume { get; set; } = 0.8f;

        /// <summary>Environment ambience volume in [0, 1].</summary>
        public float AmbienceVolume { get; set; } = 0.75f;

        /// <summary>Sound effects volume in [0, 1].</summary>
        public float SfxVolume { get; set; } = 0.8f;

        /// <summary>Unit and narrative voice volume in [0, 1].</summary>
        public float VoicesVolume { get; set; } = 0.85f;

        /// <summary>True when all audio output is muted.</summary>
        public bool Muted { get; set; }

        /// <summary>True when the music category is muted independently.</summary>
        public bool MusicMuted { get; set; }

        /// <summary>True when the ambience category is muted independently.</summary>
        public bool AmbienceMuted { get; set; }

        /// <summary>True when the effects category is muted independently.</summary>
        public bool SfxMuted { get; set; }

        /// <summary>True when the voices category is muted independently.</summary>
        public bool VoicesMuted { get; set; }

        /// <summary>Global UI scale factor in [0.8, 1.3] (accessibility).</summary>
        public float UiScale { get; set; } = 1f;

        /// <summary>True to show contextual tutorial hints during the first minute of a battle.</summary>
        public bool ShowTutorialHints { get; set; } = true;

        /// <summary>True to show the campaign objectives panel during a battle.</summary>
        public bool ShowObjectivesHud { get; set; } = true;

        /// <summary>True to autosave the finished battle into the reserve slot on victory.</summary>
        public bool AutoSaveOnVictory { get; set; }

        /// <summary>True to pause the battle when the window loses focus.</summary>
        public bool PauseOnFocusLost { get; set; } = true;

        /// <summary>Remappable keyboard action id to ConsoleKey name.</summary>
        public Dictionary<string, string> KeyBindings { get; set; } = KeyBindingCatalog.DefaultBindings();
    }
}