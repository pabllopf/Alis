//  --------------------------------------------------------------------------
//  File:CampaignDialogueTests.cs
//  Alis Sample RTS - tests for campaign narrative dialogues
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System.Linq;
using Alis.Extension.Language.Dialogue;
using Alis.Extension.Language.Dialogue.Core;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;
using Alis.Sample.Ancient.Wars.Sparta.Game.Missions;
using Xunit;

namespace Alis.Sample.Ancient.Wars.Sparta.Test.Missions
{
    /// <summary>Tests campaign dialogue data, localization resolver and option branching.</summary>
    [Collection("Localization")]
    public class CampaignDialogueTests
    {
        /// <summary>The embedded dialogue file defines the three campaign stories and the skirmish story.</summary>
        [Fact]
        public void ShouldLoadAllCampaignDialogueStories()
        {
            CampaignDialogue dialogue = new CampaignDialogue();

            Assert.Equal(4, dialogue.StoryCount);
            Assert.Equal("lacedaemonian", CampaignDialogue.StoryForMission("thermopylae", false));
            Assert.Equal("lacedaemonian", CampaignDialogue.StoryForMission("sparta_coast", false));
            Assert.Equal("persian", CampaignDialogue.StoryForMission("persia", false));
            Assert.Equal("persian", CampaignDialogue.StoryForMission("persia_desert", false));
            Assert.Equal("egyptian", CampaignDialogue.StoryForMission("egypt", false));
            Assert.Equal("egyptian", CampaignDialogue.StoryForMission("egypt_islands", false));
            Assert.Equal("skirmish", CampaignDialogue.StoryForMission("skirmish", true));
            Assert.Equal("skirmish", CampaignDialogue.StoryForMission("thermopylae", true));
        }

        /// <summary>Dialogue text, speaker and options resolve in English, Spanish and French.</summary>
        [Fact]
        public void ShouldResolveDialogueTextInEveryLanguage()
        {
            Language previous = Loc.Current;
            CampaignDialogue dialogue = new CampaignDialogue();
            try
            {
                Loc.SetLanguage(Language.English);
                Assert.True(dialogue.Start("lacedaemonian"));
                Assert.Equal("Chronicler", dialogue.CurrentSpeaker);
                Assert.Equal(Loc.T("campaign.lacedaemonian.intro"), dialogue.CurrentText);
                Assert.Equal(new[] { "Continue" }, dialogue.CurrentOptions);

                Loc.SetLanguage(Language.Spanish);
                Assert.Equal("Cronista", dialogue.CurrentSpeaker);
                Assert.Equal("Los enviados del Gran Rey exigen tierra y agua, pero el desfiladero sigue cerrado por el bronce y la disciplina. Los lacedemonios sostienen el camino estrecho mientras sus aliados se reúnen. Cultiva el valle, levanta almacenes, instruye hoplitas y forma la falange antes de que la hueste persa irrumpa entre las montañas. La Acrópolis debe resistir y el Tachara al otro lado del paso debe caer.", dialogue.CurrentText);
                Assert.Equal(new[] { "Continuar" }, dialogue.CurrentOptions);

                Loc.SetLanguage(Language.French);
                Assert.Equal("Chroniqueur", dialogue.CurrentSpeaker);
                Assert.Equal(Loc.T("campaign.lacedaemonian.intro"), dialogue.CurrentText);
                Assert.Equal(new[] { "Continuer" }, dialogue.CurrentOptions);
                Assert.StartsWith("Les envoyés du Grand Roi", dialogue.CurrentText);
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Selecting options follows the NextDialogId chain until the end option finishes it.</summary>
        [Fact]
        public void ShouldAdvanceDialogueAndFinishAtEndOption()
        {
            Language previous = Loc.Current;
            CampaignDialogue dialogue = new CampaignDialogue();
            try
            {
                Loc.SetLanguage(Language.English);
                Assert.True(dialogue.StartForMission("persia", false));
                Assert.True(dialogue.IsActive);
                Assert.False(dialogue.Finished);
                Assert.Equal("Chronicler", dialogue.CurrentSpeaker);
                Assert.Equal(Loc.T("campaign.persian.intro"), dialogue.CurrentText);
                Assert.Equal(new[] { "Continue" }, dialogue.CurrentOptions);

                Assert.True(dialogue.SelectOption(0));
                Assert.True(dialogue.IsActive);
                Assert.Equal("Xerxes", dialogue.CurrentSpeaker);
                Assert.Equal(Loc.T("dialogue.persian.2"), dialogue.CurrentText);
                Assert.Equal(new[] { "To arms!" }, dialogue.CurrentOptions);

                Assert.True(dialogue.SelectOption(0));
                Assert.False(dialogue.IsActive);
                Assert.True(dialogue.Finished);
                Assert.Equal(string.Empty, dialogue.CurrentText);
                Assert.Empty(dialogue.CurrentOptions);
                Assert.Equal(DialogStateType.Completed, dialogue.Manager.CurrentState);
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Skirmish dialogues use the skirmish story and reject invalid options without closing.</summary>
        [Fact]
        public void ShouldRunSkirmishDialogueAndValidateOptions()
        {
            Language previous = Loc.Current;
            CampaignDialogue dialogue = new CampaignDialogue();
            try
            {
                Loc.SetLanguage(Language.French);
                Assert.True(dialogue.StartForMission("any", true));
                Assert.Equal("skirmish", dialogue.ActiveStoryId);
                Assert.False(dialogue.SelectOption(-1));
                Assert.False(dialogue.SelectOption(5));
                Assert.True(dialogue.IsActive);
                Assert.True(dialogue.SelectOption(0));
                Assert.Equal(Loc.T("dialogue.skirmish.2"), dialogue.CurrentText);
                Assert.True(dialogue.SelectOption(0));
                Assert.False(dialogue.IsActive);
                Assert.True(dialogue.Finished);
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Starting an unknown story fails and cancel closes an active dialogue.</summary>
        [Fact]
        public void ShouldRejectUnknownStoryAndCancelActiveDialogue()
        {
            CampaignDialogue dialogue = new CampaignDialogue();
            Assert.False(dialogue.Start("unknown"));
            Assert.False(dialogue.IsActive);
            Assert.False(dialogue.SelectOption(0));

            Assert.True(dialogue.Start("egyptian"));
            Assert.True(dialogue.IsActive);
            dialogue.Cancel();
            Assert.False(dialogue.IsActive);
            Assert.Equal(string.Empty, dialogue.ActiveStoryId);
            Assert.Equal(DialogStateType.Idle, dialogue.Manager.CurrentState);
        }
    }
}
