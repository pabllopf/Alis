//  --------------------------------------------------------------------------
//  File:CinematicDirector.cs
//  Alis Sample RTS - deterministic playback state for mission and campaign cinematics
//  Copyright (c) 2021 GNU General Public License v3.0
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using Alis.Sample.Ancient.Wars.Sparta.Game.Localization;

namespace Alis.Sample.Ancient.Wars.Sparta.Game.Missions
{
    /// <summary>
    ///     Drives a sequence of <see cref="CinematicShot" /> entries: elapsed time, automatic shot
    ///     advancement, manual next/skip controls, localized subtitles and voice clip lookup.
    ///     Camera interpolation lives in <c>CinematicCamera</c> so this state remains headless.
    /// </summary>
    public sealed class CinematicDirector
    {
        /// <summary>
        /// The catalog
        /// </summary>
        private readonly CinematicCatalog _catalog;
        /// <summary>
        /// The cinematic shot
        /// </summary>
        private readonly List<CinematicShot> _shots = new List<CinematicShot>();
        /// <summary>
        /// The sequence
        /// </summary>
        private CinematicSequence _sequence;
        /// <summary>
        /// The index
        /// </summary>
        private int _index;
        /// <summary>
        /// The shot elapsed
        /// </summary>
        private float _shotElapsed;
        /// <summary>
        /// The total elapsed
        /// </summary>
        private float _totalElapsed;
        /// <summary>
        /// The active
        /// </summary>
        private bool _active;
        /// <summary>
        /// The finished
        /// </summary>
        private bool _finished;

        /// <summary>Creates a director over the embedded cinematic catalogue.</summary>
        public CinematicDirector() : this(CinematicCatalog.Default)
        {
        }

        /// <summary>Creates a director over an explicit catalogue (tests and tools).</summary>
        /// <param name="catalog">Cinematic catalogue.</param>
        public CinematicDirector(CinematicCatalog catalog)
        {
            _catalog = catalog ?? CinematicCatalog.Default;
        }

        /// <summary>Active sequence, or null when nothing was started.</summary>
        public CinematicSequence Sequence => _sequence;

        /// <summary>True when the sequence has at least one shot (started or finished).</summary>
        public bool HasSequence => _sequence != null && _shots.Count > 0;

        /// <summary>True while a shot is being played.</summary>
        public bool IsActive => _active;

        /// <summary>True once the sequence reached its last shot or was skipped.</summary>
        public bool IsFinished => _finished;

        /// <summary>Index of the current shot (equals ShotCount when finished).</summary>
        public int ShotIndex => _index;

        /// <summary>Number of shots in the active sequence.</summary>
        public int ShotCount => _shots.Count;

        /// <summary>Increments whenever the active shot changes or the sequence starts/ends.</summary>
        public int ShotRevision { get; private set; }

        /// <summary>Current shot, or null when inactive.</summary>
        public CinematicShot CurrentShot => _active && _index >= 0 && _index < _shots.Count ? _shots[_index] : null;

        /// <summary>Seconds elapsed in the current shot.</summary>
        public float ShotElapsed => _shotElapsed;

        /// <summary>Duration of the current shot in seconds.</summary>
        public float ShotDuration => CurrentShot?.Duration ?? 0f;

        /// <summary>Normalized progress of the current shot in [0, 1].</summary>
        public float ShotProgress => ShotDuration > 0f ? Math.Clamp(_shotElapsed / ShotDuration, 0f, 1f) : 1f;

        /// <summary>Total duration of the sequence in seconds.</summary>
        public float TotalDuration
        {
            get
            {
                float total = 0f;
                for (int i = 0; i < _shots.Count; i++)
                {
                    total += _shots[i].Duration;
                }

                return total;
            }
        }

        /// <summary>Overall sequence progress in [0, 1].</summary>
        public float TotalProgress => TotalDuration > 0f ? Math.Clamp(_totalElapsed / TotalDuration, 0f, 1f) : 0f;

        /// <summary>Seconds elapsed across the whole sequence.</summary>
        public float TotalElapsed => _totalElapsed;

        /// <summary>True when another shot follows the current one.</summary>
        public bool HasNextShot => _active && _index + 1 < _shots.Count;

        /// <summary>Localization key of the active speaker.</summary>
        public string CurrentSpeakerKey => CurrentShot?.Speaker ?? string.Empty;

        /// <summary>Localization key of the active subtitle text.</summary>
        public string CurrentTextKey => CurrentShot?.Text ?? string.Empty;

        /// <summary>Resolved speaker name in the active language.</summary>
        public string CurrentSpeaker => string.IsNullOrEmpty(CurrentSpeakerKey) ? string.Empty : Loc.T(CurrentSpeakerKey);

        /// <summary>Resolved subtitle text in the active language.</summary>
        public string CurrentText => string.IsNullOrEmpty(CurrentTextKey) ? string.Empty : Loc.T(CurrentTextKey);

        /// <summary>Audio clip id of the active line in the active language.</summary>
        public string CurrentVoiceClipId => CurrentShot != null ? CinematicCatalog.VoiceClipId(CurrentShot.Id, Loc.CurrentCode) : string.Empty;

        /// <summary>Starts the sequence for a mission or skirmish.</summary>
        /// <param name="missionId">Mission catalog id.</param>
        /// <param name="skirmish">True for a generated skirmish.</param>
        /// <param name="includeCampaignPrologue">True to prepend the campaign prologue on the first episode.</param>
        /// <returns>True when a sequence started.</returns>
        public bool StartForMission(string missionId, bool skirmish, bool includeCampaignPrologue = true)
        {
            CinematicSequence sequence = _catalog.BuildForMission(missionId, skirmish, includeCampaignPrologue);
            return StartSequence(sequence);
        }

        /// <summary>Starts a campaign prologue sequence by campaign id.</summary>
        /// <param name="campaignId">Campaign/faction id.</param>
        /// <returns>True when the campaign sequence exists and started.</returns>
        public bool StartCampaign(string campaignId)
        {
            return StartSequence(_catalog.FindCampaign(campaignId));
        }

        /// <summary>Starts an explicit sequence.</summary>
        /// <param name="sequence">Sequence to play.</param>
        /// <returns>True when the sequence contains shots.</returns>
        public bool StartSequence(CinematicSequence sequence)
        {
            _sequence = sequence;
            _shots.Clear();
            _index = 0;
            _shotElapsed = 0f;
            _totalElapsed = 0f;
            _active = false;
            _finished = false;
            if (sequence != null && sequence.Shots != null)
            {
                _shots.AddRange(sequence.Shots);
            }

            ShotRevision++;
            if (_shots.Count == 0)
            {
                _finished = true;
                return false;
            }

            _active = true;
            return true;
        }

        /// <summary>
        ///     Advances elapsed time. Automatically changes to the next shot and reports whether the
        ///     active shot changed during this update.
        /// </summary>
        /// <param name="dt">Frame delta time in seconds.</param>
        /// <returns>True when the current shot changed or the sequence finished.</returns>
        public bool Update(float dt)
        {
            if (!_active)
            {
                return false;
            }

            float step = dt > 0f ? dt : 0f;
            _shotElapsed += step;
            _totalElapsed = MathF.Min(TotalDuration, _totalElapsed + step);
            bool changed = false;
            while (_active && _shotElapsed >= _shots[_index].Duration)
            {
                _shotElapsed -= _shots[_index].Duration;
                if (_shotElapsed < 0f)
                {
                    _shotElapsed = 0f;
                }

                _index++;
                changed = true;
                if (_index >= _shots.Count)
                {
                    _active = false;
                    _finished = true;
                    _shotElapsed = 0f;
                    _totalElapsed = TotalDuration;
                    break;
                }
            }

            if (changed)
            {
                ShotRevision++;
            }

            return changed;
        }

        /// <summary>Moves to the next shot. Returns false when the sequence ended.</summary>
        public bool Advance()
        {
            if (!_active)
            {
                return false;
            }

            _index++;
            _shotElapsed = 0f;
            ShotRevision++;
            if (_index >= _shots.Count)
            {
                _active = false;
                _finished = true;
                _totalElapsed = TotalDuration;
                return false;
            }

            _totalElapsed = 0f;
            for (int i = 0; i < _index; i++)
            {
                _totalElapsed += _shots[i].Duration;
            }

            return true;
        }

        /// <summary>Skips the remaining sequence immediately.</summary>
        public void Skip()
        {
            if (!_active)
            {
                return;
            }

            _index = _shots.Count;
            _shotElapsed = 0f;
            _totalElapsed = TotalDuration;
            _active = false;
            _finished = true;
            ShotRevision++;
        }

        /// <summary>Ends and resets the director (normally when the loading screen closes).</summary>
        public void Cancel()
        {
            _active = false;
            _finished = false;
            _index = 0;
            _shotElapsed = 0f;
            _totalElapsed = 0f;
            ShotRevision++;
        }
    }
}
