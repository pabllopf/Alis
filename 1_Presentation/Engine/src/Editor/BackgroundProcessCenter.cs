using System;
using System.Collections.Generic;

namespace Alis.App.Engine.Editor
{
    /// <summary>Lifecycle state of a background process shown in the editor status bar.</summary>
    public enum BackgroundProcessState
    {
        /// <summary>Process is currently running.</summary>
        Running,
        /// <summary>Process is paused by the user.</summary>
        Paused,
        /// <summary>Process completed successfully.</summary>
        Completed,
        /// <summary>Process finished with an error.</summary>
        Failed,
        /// <summary>Process was cancelled.</summary>
        Cancelled
    }

    /// <summary>A tracked background task with progress and detail lines.</summary>
    public sealed class BackgroundProcess
    {
        /// <summary>Gets the stable process identifier.</summary>
        public int Id { get; internal set; }

        /// <summary>Gets the display title.</summary>
        public string Title { get; internal set; } = string.Empty;

        /// <summary>Gets the short status line beneath the progress bar.</summary>
        public string Status { get; internal set; } = string.Empty;

        /// <summary>Gets the secondary detail line (path, log line or command).</summary>
        public string Detail { get; internal set; } = string.Empty;

        /// <summary>Gets the progress in the 0..1 range.</summary>
        public float Progress { get; internal set; }

        /// <summary>Gets whether the process has an indeterminate progress indicator.</summary>
        public bool Indeterminate { get; internal set; } = true;

        /// <summary>Gets the process lifecycle state.</summary>
        public BackgroundProcessState State { get; internal set; } = BackgroundProcessState.Running;

        /// <summary>Gets when the process started.</summary>
        public DateTimeOffset StartedAt { get; internal set; }

        /// <summary>Gets whether the process can be paused and resumed.</summary>
        public bool CanPause { get; internal set; }

        /// <summary>Gets whether the process is currently active (running or paused).</summary>
        public bool IsActive => State == BackgroundProcessState.Running || State == BackgroundProcessState.Paused;

        /// <summary>Gets whether the process is paused.</summary>
        public bool IsPaused => State == BackgroundProcessState.Paused;

        /// <summary>Optional callback invoked when pause/resume is toggled.</summary>
        internal Action<bool> PauseHandler { get; set; }
    }

    /// <summary>
    ///     Thread-safe registry of background processes (builds, agent tasks, long operations)
    ///     displayed in the status bar process indicator and Processes popup.
    /// </summary>
    public sealed class BackgroundProcessCenter
    {
        /// <summary>
        /// The gate
        /// </summary>
        private readonly object _gate = new object();
        /// <summary>
        /// The processes
        /// </summary>
        private readonly List<BackgroundProcess> _processes = new List<BackgroundProcess>();
        /// <summary>
        /// The next id
        /// </summary>
        private int _nextId;
        /// <summary>
        /// The max retained entries
        /// </summary>
        private int _maxEntries = 40;

        /// <summary>Gets or sets how many recent process entries are retained.</summary>
        public int MaxEntries
        {
            get
            {
                lock (_gate)
                {
                    return _maxEntries;
                }
            }
            set
            {
                lock (_gate)
                {
                    _maxEntries = Math.Max(1, value);
                    TrimLocked();
                }
            }
        }

        /// <summary>Gets the number of running or paused processes.</summary>
        public int ActiveCount
        {
            get
            {
                lock (_gate)
                {
                    int count = 0;
                    for (int i = 0; i < _processes.Count; i++)
                    {
                        if (_processes[i].IsActive)
                        {
                            count++;
                        }
                    }

                    return count;
                }
            }
        }

        /// <summary>Gets the total number of retained process entries.</summary>
        public int Count
        {
            get
            {
                lock (_gate)
                {
                    return _processes.Count;
                }
            }
        }

        /// <summary>
        /// Registers a new background process and returns its live handle.
        /// The optional pause handler is invoked with true when paused and false when resumed.
        /// </summary>
        public BackgroundProcess Begin(string title, string status = "", string detail = "",
            bool indeterminate = true, bool canPause = false, Action<bool> pauseHandler = null)
        {
            lock (_gate)
            {
                BackgroundProcess process = new BackgroundProcess
                {
                    Id = ++_nextId,
                    Title = (title ?? string.Empty).Trim(),
                    Status = (status ?? string.Empty).Trim(),
                    Detail = (detail ?? string.Empty).Trim(),
                    Progress = 0f,
                    Indeterminate = indeterminate,
                    State = BackgroundProcessState.Running,
                    StartedAt = DateTimeOffset.Now,
                    CanPause = canPause,
                    PauseHandler = pauseHandler
                };
                _processes.Insert(0, process);
                TrimLocked();
                return process;
            }
        }

        /// <summary>Updates progress, status or detail text for a process.</summary>
        public void Update(int id, float? progress = null, string status = null, string detail = null,
            bool? indeterminate = null)
        {
            lock (_gate)
            {
                BackgroundProcess process = FindLocked(id);
                if (process == null)
                {
                    return;
                }

                if (progress.HasValue)
                {
                    process.Progress = Math.Clamp(progress.Value, 0f, 1f);
                }

                if (status != null)
                {
                    process.Status = status.Trim();
                }

                if (detail != null)
                {
                    process.Detail = detail.Trim();
                }

                if (indeterminate.HasValue)
                {
                    process.Indeterminate = indeterminate.Value;
                }
            }
        }

        /// <summary>Toggles pause state for a process and invokes its pause handler when present.</summary>
        public bool TogglePause(int id)
        {
            bool paused;
            Action<bool> handler;
            lock (_gate)
            {
                BackgroundProcess process = FindLocked(id);
                if (process == null || !process.CanPause || !process.IsActive)
                {
                    return false;
                }

                paused = process.State == BackgroundProcessState.Running;
                process.State = paused ? BackgroundProcessState.Paused : BackgroundProcessState.Running;
                handler = process.PauseHandler;
            }

            if (handler != null)
            {
                try
                {
                    handler(paused);
                }
                catch
                {
                    // Process pause callbacks must never crash the UI.
                }
            }

            return true;
        }

        /// <summary>Marks a process as successfully completed.</summary>
        public void Complete(int id, string status = null)
        {
            Finish(id, BackgroundProcessState.Completed, status ?? "Completed");
        }

        /// <summary>Marks a process as failed.</summary>
        public void Fail(int id, string status = null)
        {
            Finish(id, BackgroundProcessState.Failed, status ?? "Failed");
        }

        /// <summary>Marks a process as cancelled.</summary>
        public void Cancel(int id, string status = null)
        {
            Finish(id, BackgroundProcessState.Cancelled, status ?? "Cancelled");
        }

        /// <summary>Removes one process entry.</summary>
        public bool Remove(int id)
        {
            lock (_gate)
            {
                for (int i = 0; i < _processes.Count; i++)
                {
                    if (_processes[i].Id == id)
                    {
                        _processes.RemoveAt(i);
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Removes all completed, failed and cancelled entries.</summary>
        public void ClearFinished()
        {
            lock (_gate)
            {
                for (int i = _processes.Count - 1; i >= 0; i--)
                {
                    if (!_processes[i].IsActive)
                    {
                        _processes.RemoveAt(i);
                    }
                }
            }
        }

        /// <summary>Removes every process entry.</summary>
        public void ClearAll()
        {
            lock (_gate)
            {
                _processes.Clear();
            }
        }

        /// <summary>Returns a snapshot of every retained process ordered newest first.</summary>
        public IReadOnlyList<BackgroundProcess> Snapshot()
        {
            lock (_gate)
            {
                return new List<BackgroundProcess>(_processes);
            }
        }

        /// <summary>Returns only running or paused processes ordered newest first.</summary>
        public List<BackgroundProcess> GetActive()
        {
            lock (_gate)
            {
                List<BackgroundProcess> active = new List<BackgroundProcess>();
                for (int i = 0; i < _processes.Count; i++)
                {
                    if (_processes[i].IsActive)
                    {
                        active.Add(_processes[i]);
                    }
                }

                return active;
            }
        }

        /// <summary>Gets the most recently started active process, or null.</summary>
        public BackgroundProcess CurrentActive
        {
            get
            {
                lock (_gate)
                {
                    for (int i = 0; i < _processes.Count; i++)
                    {
                        if (_processes[i].IsActive)
                        {
                            return _processes[i];
                        }
                    }

                    return null;
                }
            }
        }

        /// <summary>Finds a process by identifier, or null.</summary>
        public BackgroundProcess Find(int id)
        {
            lock (_gate)
            {
                return FindLocked(id);
            }
        }

        /// <summary>Finishes a process with the supplied terminal state.</summary>
        private void Finish(int id, BackgroundProcessState state, string status)
        {
            lock (_gate)
            {
                BackgroundProcess process = FindLocked(id);
                if (process == null)
                {
                    return;
                }

                process.State = state;
                process.Indeterminate = false;
                process.Progress = state == BackgroundProcessState.Completed ? 1f : process.Progress;
                process.Status = (status ?? process.Status ?? string.Empty).Trim();
                process.CanPause = false;
                process.PauseHandler = null;
            }
        }

        /// <summary>Finds a process while the lock is held.</summary>
        private BackgroundProcess FindLocked(int id)
        {
            for (int i = 0; i < _processes.Count; i++)
            {
                if (_processes[i].Id == id)
                {
                    return _processes[i];
                }
            }

            return null;
        }

        /// <summary>Removes oldest entries beyond MaxEntries while the lock is held.</summary>
        private void TrimLocked()
        {
            while (_processes.Count > _maxEntries)
            {
                _processes.RemoveAt(_processes.Count - 1);
            }
        }
    }
}
