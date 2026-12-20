// --------------------------------------------------------------------------
// 
//                               █▀▀█ ░█─── ▀█▀ ░█▀▀▀█
//                              ░█▄▄█ ░█─── ░█─ ─▀▀▀▄▄
//                              ░█─░█ ░█▄▄█ ▄█▄ ░█▄▄▄█
// 
//  --------------------------------------------------------------------------
//  File:MusicDirector.cs
// 
//  Author:Pablo Perdomo Falcón
//  Web:https://www.pabllopf.dev/
// 
//  Copyright (c) 2021 GNU General Public License v3.0
// 
//  This program is free software:you can redistribute it and/or modify
//  it under the terms of the GNU General Public License as published by
//  the Free Software Foundation, either version 3 of the License, or
//  (at your option) any later version.
// 
//  This program is distributed in the hope that it will be useful,
//  but WITHOUT ANY WARRANTY without even the implied warranty of
//  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.See the
//  GNU General Public License for more details.
// 
//  You should have received a copy of the GNU General Public License
//  along with this program.If not, see <http://www.gnu.org/licenses/>.
// 
//  --------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace Alis.Core.Audio
{
    /// <summary>
    ///     Adaptive music state machine for reusable game soundtracks. Games map logical
    ///     states (menu, calm, battle, victory...) to loop clips and call <see cref="SetState" />
    ///     whenever gameplay changes. The outgoing loop overlaps the incoming loop for a short
    ///     transition before it is stopped, producing a musical hand-over even with simple
    ///     process-based playback backends.
    /// </summary>
    public sealed class MusicDirector : IDisposable
    {
        /// <summary>Audio engine that owns the voices.</summary>
        private readonly AudioEngine _engine;

        /// <summary>State to clip mapping.</summary>
        private readonly Dictionary<string, string> _states = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Crossfade overlap duration in seconds.</summary>
        private readonly float _overlapSeconds;

        /// <summary>Active state name, or empty when nothing is playing.</summary>
        private string _currentState = string.Empty;

        /// <summary>Handle of the current loop.</summary>
        private long _currentHandle;

        /// <summary>Handle of the outgoing loop during the overlap.</summary>
        private long _outgoingHandle;

        /// <summary>Remaining overlap time for the outgoing loop.</summary>
        private float _outgoingRemaining;

        /// <summary>Minimum delay before retrying a failed or interrupted state.</summary>
        private float _retryRemaining;

        /// <summary>True after disposal.</summary>
        private bool _disposed;

        /// <summary>
        ///     Creates a music director bound to an audio engine.
        /// </summary>
        /// <param name="engine">Engine used to start and stop loop voices.</param>
        /// <param name="overlapSeconds">Seconds the previous loop keeps playing after a change.</param>
        public MusicDirector(AudioEngine engine, float overlapSeconds = 0.75f)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
            _overlapSeconds = float.IsNaN(overlapSeconds) || overlapSeconds < 0f ? 0f : overlapSeconds;
        }

        /// <summary>Current logical music state, or empty when stopped.</summary>
        public string CurrentState => _currentState;

        /// <summary>Handle of the current loop voice, or 0.</summary>
        public long CurrentHandle => _currentHandle;

        /// <summary>Remaining overlap time of the outgoing loop, or 0.</summary>
        public float OutgoingRemaining => _outgoingRemaining;

        /// <summary>True while the current loop is active.</summary>
        public bool IsPlaying => _engine.IsHandleActive(_currentHandle);

        /// <summary>
        ///     Maps a logical music state to a registered loop clip. Re-mapping a state updates
        ///     the clip used on next entry.
        /// </summary>
        /// <param name="state">Logical state name.</param>
        /// <param name="clipId">Loop clip identifier.</param>
        public void Map(string state, string clipId)
        {
            if (string.IsNullOrWhiteSpace(state))
            {
                throw new ArgumentException("State cannot be empty.", nameof(state));
            }

            if (string.IsNullOrWhiteSpace(clipId))
            {
                throw new ArgumentException("Clip id cannot be empty.", nameof(clipId));
            }

            _states[state] = clipId;
        }

        /// <summary>
        ///     Switches to a music state. Returns true when a new loop was started. Unknown states
        ///     or repeated calls for the active state are ignored and return false.
        /// </summary>
        /// <param name="state">Logical state name.</param>
        /// <returns>True when the music changed.</returns>
        public bool SetState(string state)
        {
            if (_disposed || string.IsNullOrWhiteSpace(state) || _retryRemaining > 0f)
            {
                return false;
            }

            bool sameState = string.Equals(state, _currentState, StringComparison.OrdinalIgnoreCase);
            if (sameState && _engine.IsHandleActive(_currentHandle))
            {
                return false;
            }

            if (!_states.TryGetValue(state, out string clipId))
            {
                return false;
            }

            long newHandle = _engine.StartLoop(clipId, 1f);
            if (newHandle <= 0)
            {
                _retryRemaining = 1.5f;
                return false;
            }

            _retryRemaining = 0f;

            StopOutgoing();
            _outgoingHandle = _currentHandle;
            _outgoingRemaining = _outgoingHandle > 0 && _engine.IsHandleActive(_outgoingHandle) ? _overlapSeconds : 0f;
            if (_outgoingRemaining <= 0f)
            {
                _outgoingHandle = 0;
            }

            _currentHandle = newHandle;
            _currentState = state;
            return true;
        }

        /// <summary>Stops the current and outgoing music loops immediately.</summary>
        public void Stop()
        {
            StopOutgoing();
            if (_currentHandle > 0)
            {
                _engine.StopHandle(_currentHandle);
                _currentHandle = 0;
            }

            _currentState = string.Empty;
        }

        /// <summary>
        ///     Advances the overlap timer. Call once per frame after the engine update.
        /// </summary>
        /// <param name="deltaTime">Frame delta in seconds.</param>
        public void Update(float deltaTime)
        {
            if (float.IsNaN(deltaTime) || deltaTime < 0f)
            {
                deltaTime = 0f;
            }

            if (_retryRemaining > 0f)
            {
                _retryRemaining -= deltaTime;
                if (_retryRemaining < 0f)
                {
                    _retryRemaining = 0f;
                }
            }

            if (_outgoingHandle <= 0)
            {
                return;
            }

            _outgoingRemaining -= deltaTime;
            if (_outgoingRemaining > 0f)
            {
                return;
            }

            _engine.StopHandle(_outgoingHandle);
            _outgoingHandle = 0;
            _outgoingRemaining = 0f;
        }

        /// <summary>Stops every music loop managed by the director.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            Stop();
            _disposed = true;
        }

        /// <summary>Stops the outgoing overlap loop if one is still active.</summary>
        private void StopOutgoing()
        {
            if (_outgoingHandle > 0)
            {
                _engine.StopHandle(_outgoingHandle);
                _outgoingHandle = 0;
            }

            _outgoingRemaining = 0f;
        }
    }
}
