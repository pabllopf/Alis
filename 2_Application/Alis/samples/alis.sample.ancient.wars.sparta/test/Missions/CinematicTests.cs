//  --------------------------------------------------------------------------
//  File:CinematicTests.cs
//  Alis Sample RTS - tests for mission cinematics, localized narration and camera shots
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Alis.Core.Aspect.Memory;
using Alis.Sample.Ancient.Wars.Sparta.Game.Data;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Alis.Sample.Ancient.Wars.Sparta.Game.Presentation;
using Alis.Sample.Ancient.Wars.Sparta.Game.Sim;
using Alis.Sample.Ancient.Wars.Sparta.Test.Sim;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Missions
{
    /// <summary>Covers cinematic data, localized subtitles/voices, shot playback and camera choreography.</summary>
    [Collection("Localization")]
    public class CinematicTests
    {
        /// <summary>Every campaign and mission has a cinematic with unique lines and localized voice assets.</summary>
        [Fact]
        public void Cinematics_ShouldCoverAllCampaignsMissionsAndLanguages()
        {
            Language previous = Loc.Current;
            try
            {
                CinematicCatalog catalog = new CinematicCatalog();
                Assert.Equal(3, catalog.Campaigns.Count);
                Assert.Equal(12, catalog.Missions.Count);
                Assert.NotNull(catalog.Skirmish);
                Assert.True(catalog.Skirmish.Shots.Count >= 2);

                HashSet<string> ids = new HashSet<string>();
                foreach (CinematicSequence sequence in catalog.Campaigns.Concat(catalog.Missions).Concat(new[] { catalog.Skirmish }))
                {
                    Assert.NotEmpty(sequence.Shots);
                    foreach (CinematicShot shot in sequence.Shots)
                    {
                        Assert.True(ids.Add(shot.Id), "Duplicate shot/line id: " + shot.Id);
                        Assert.True(shot.Duration >= 5f, shot.Id + " should last long enough for narration and subtitles.");
                        Assert.True(shot.ZoomFrom >= 0.6f && shot.ZoomTo >= 0.6f);
                        foreach (string language in new[] { "en", "es", "fr" })
                        {
                            Loc.SetLanguage(language);
                            Assert.False(string.IsNullOrWhiteSpace(Loc.T(shot.Speaker)), shot.Id + " speaker in " + language);
                            Assert.False(string.IsNullOrWhiteSpace(Loc.T(shot.Text)), shot.Id + " text in " + language);
                            using System.IO.Stream audio = AssetRegistry.GetResourceMemoryStreamByName(CinematicCatalog.VoiceResource(shot.Id, language));
                            Assert.NotNull(audio);
                            Assert.True(audio.Length > 1000, shot.Id + " voice clip should contain narration in " + language);
                        }
                    }
                }

                foreach (MissionInfo mission in MissionCatalog.Missions)
                {
                    Assert.NotNull(catalog.FindMission(mission.Id));
                }
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Mission one prepends the campaign prologue, later episodes do not, and localization switches voice clips.</summary>
        [Fact]
        public void CinematicDirector_ShouldPlayPrologueMissionShotsAndLocalizeSubtitlesAndVoices()
        {
            Language previous = Loc.Current;
            try
            {
                Loc.SetLanguage("en");
                CinematicDirector director = new CinematicDirector();
                Assert.True(director.StartForMission("thermopylae", false));
                Assert.True(director.HasSequence);
                Assert.Equal(4, director.ShotCount);
                Assert.Equal("campaign_lacedaemonian", director.CurrentShot.Id);
                Assert.Equal(DialogueSpeakerNarrator(), director.CurrentSpeaker);
                Assert.Equal(Loc.T("cine.campaign.lacedaemonian"), director.CurrentText);
                Assert.Equal("cinematic.campaign_lacedaemonian.en", director.CurrentVoiceClipId);
                Assert.True(director.ShotDuration >= 5f);
                Assert.Equal(0, director.ShotIndex);

                Loc.SetLanguage("es");
                Assert.Equal(Loc.T("cine.campaign.lacedaemonian"), director.CurrentText);
                Assert.EndsWith(".es", director.CurrentVoiceClipId);
                Loc.SetLanguage("fr");
                Assert.EndsWith(".fr", director.CurrentVoiceClipId);

                Assert.True(director.Advance());
                Assert.Equal("thermopylae_1", director.CurrentShot.Id);
                Assert.Equal(1, director.ShotIndex);

                // Time advances shots automatically and the sequence finishes at the end.
                for (int i = 0; i < director.ShotCount + 2 && director.IsActive; i++)
                {
                    director.Update(director.CurrentShot.Duration + 0.1f);
                }

                Assert.False(director.IsActive);
                Assert.True(director.IsFinished);
                Assert.Equal(1f, director.TotalProgress, 3);

                Assert.True(director.StartForMission("sparta_coast", false));
                Assert.Equal(3, director.ShotCount);
                Assert.Equal("sparta_coast_1", director.CurrentShot.Id);
                Assert.True(director.StartForMission("skirmish", true));
                Assert.Equal(2, director.ShotCount);
                Assert.True(director.StartCampaign("persian"));
                Assert.Equal("campaign_persian", director.CurrentShot.Id);

                director.Update(0.1f);
                director.Skip();
                Assert.False(director.IsActive);
                Assert.True(director.IsFinished);
                director.Cancel();
                Assert.False(director.IsFinished);
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Semantic anchors resolve to player/enemy landmarks and shots move and zoom the camera.</summary>
        [Fact]
        public void CinematicCamera_ShouldResolveAnchorsAndInterpolateFraming()
        {
            MissionDef mission = TestWorld.FlatMission(24, 16);
            SimWorld world = TestWorld.Create(mission);
            Unit hero = TestWorld.AddUnit(world, "leonidas", 0, 6.5f, 9.5f);
            Unit enemy = TestWorld.AddUnit(world, "hoplite", 1, 17.5f, 6.5f);
            Building ownHq = TestWorld.FindBuilding(world, 0, "acropolis");
            Building enemyHq = TestWorld.FindBuilding(world, 1, "tachara");

            Vector2 own = CinematicCamera.ResolveAnchor(world, 0, "player_hq");
            Vector2 enemyBase = CinematicCamera.ResolveAnchor(world, 0, "enemy_hq");
            Assert.Equal(ownHq.Center, own);
            Assert.Equal(enemyHq.Center, enemyBase);
            Assert.Equal(hero.Pos, CinematicCamera.ResolveAnchor(world, 0, "player_hero"));
            Assert.True(Vector2.Distance(CinematicCamera.ResolveAnchor(world, 0, "enemy_army"), enemy.Pos) < 0.01f);
            Assert.Equal(new Vector2(12f, 8f), CinematicCamera.ResolveAnchor(world, 0, "tile:12:8"));

            CinematicShot shot = new CinematicShot
            {
                Id = "test", Speaker = "dialogue.speaker.narrator", Text = "cine.thermopylae.1",
                From = "player_hq", To = "enemy_hq", ZoomFrom = 1.0f, ZoomTo = 2.0f,
                Duration = 6f, Easing = "linear", Effect = "battle"
            };
            CinematicCamera.Evaluate(shot, world, 0, 0f, 0f, out Vector2 start, out float startZoom);
            CinematicCamera.Evaluate(shot, world, 0, 6f, 0f, out Vector2 end, out float endZoom);
            Assert.True(Vector2.Distance(start, own) < 0.2f);
            Assert.True(Vector2.Distance(end, enemyBase) < 0.2f);
            Assert.True(startZoom < endZoom);
            CinematicCamera.Evaluate(shot, world, 0, 3f, 0f, out Vector2 middle, out float middleZoom);
            Assert.InRange(middleZoom, 1.4f, 1.6f);
            Assert.True(Vector2.Distance(middle, (own + enemyBase) * 0.5f) < 0.5f);

            CameraRig rig = new CameraRig(1280, 720, 24, 16);
            rig.MoveTo(own.X, own.Y);
            rig.SetZoom(1.0f);
            CinematicCamera.Apply(rig, shot, world, 0, 6f, 0f);
            Assert.InRange(rig.Zoom, 1.7f, 2.1f);
            Assert.True(rig.CenterX > own.X + 3f, "Camera must pan toward the enemy base.");
            Assert.True(rig.CenterY >= enemyBase.Y);
        }

        /// <summary>Subtitle reveal and fade helpers stay bounded and progressive.</summary>
        [Fact]
        public void CinematicOverlayHelpers_ShouldRevealTextAndFadeTransitions()
        {
            Assert.Equal(0, HudController.CinematicRevealCharacters(0, 1f));
            Assert.Equal(1, HudController.CinematicRevealCharacters(100, 0f));
            Assert.InRange(HudController.CinematicRevealCharacters(100, 0.5f), 30, 33);
            Assert.Equal(100, HudController.CinematicRevealCharacters(100, 10f));
            Assert.True(HudController.CinematicFadeAlpha(0f, 6f) > 100);
            Assert.Equal(0, HudController.CinematicFadeAlpha(3f, 6f));
            Assert.True(HudController.CinematicFadeAlpha(6f, 6f) > 100);
        }

        /// <summary>
        /// Dialogues the speaker narrator
        /// </summary>
        /// <returns>The string</returns>
        private static string DialogueSpeakerNarrator()
        {
            return Loc.T("dialogue.speaker.narrator");
        }
    }
}
