using System;
using System.Collections.Generic;

namespace Alis.App.Engine.Editor
{
    /// <summary>Severity of an editor timeline notification.</summary>
    public enum NotificationSeverity
    {
        /// <summary>Informational event.</summary>
        Info,
        /// <summary>Completed operation.</summary>
        Success,
        /// <summary>Non-fatal warning.</summary>
        Warning,
        /// <summary>Failed operation.</summary>
        Error
    }

    /// <summary>Editor tool window associated with a notification click.</summary>
    public enum NotificationTarget
    {
        /// <summary>No follow-up window.</summary>
        None,
        /// <summary>Open the Console window.</summary>
        Console,
        /// <summary>Open the Export / Build window.</summary>
        Export,
        /// <summary>Open the Script Editor window.</summary>
        ScriptEditor,
        /// <summary>Open the Git Changes window.</summary>
        Changes,
        /// <summary>Open the Git History / Log window.</summary>
        History
    }

    /// <summary>Single entry in the editor Notifications timeline.</summary>
    public sealed class EditorNotification
    {
        /// <summary>Gets the stable notification identifier.</summary>
        public int Id { get; internal set; }

        /// <summary>Gets the notification severity.</summary>
        public NotificationSeverity Severity { get; internal set; }

        /// <summary>Gets the user-facing notification message.</summary>
        public string Message { get; internal set; } = string.Empty;

        /// <summary>Gets the producing subsystem (Build, Git, Scripts, Menus...).</summary>
        public string Source { get; internal set; } = string.Empty;

        /// <summary>Gets the tool window opened when the card is clicked.</summary>
        public NotificationTarget Target { get; internal set; }

        /// <summary>Gets the notification timestamp.</summary>
        public DateTimeOffset Timestamp { get; internal set; }

        /// <summary>Gets whether the notification has been marked as read.</summary>
        public bool IsRead { get; internal set; }
    }

    /// <summary>
    ///     Thread-safe notification timeline shared by editor windows. New entries are inserted
    ///     at the top (newest first) and the list is bounded to <see cref="MaxItems" />.
    /// </summary>
    public sealed class NotificationCenter
    {
        /// <summary>
        /// The gate
        /// </summary>
        private readonly object _gate = new object();
        /// <summary>
        /// The items
        /// </summary>
        private readonly List<EditorNotification> _items = new List<EditorNotification>();
        /// <summary>
        /// The next id
        /// </summary>
        private int _nextId;
        /// <summary>
        /// The max items
        /// </summary>
        private int _maxItems = 200;

        /// <summary>Gets or sets the maximum number of retained notifications.</summary>
        public int MaxItems
        {
            get
            {
                lock (_gate)
                {
                    return _maxItems;
                }
            }
            set
            {
                lock (_gate)
                {
                    _maxItems = Math.Max(1, value);
                    TrimLocked();
                }
            }
        }

        /// <summary>Gets the number of notifications currently in the timeline.</summary>
        public int Count
        {
            get
            {
                lock (_gate)
                {
                    return _items.Count;
                }
            }
        }

        /// <summary>Gets the number of notifications not yet marked as read.</summary>
        public int UnreadCount
        {
            get
            {
                lock (_gate)
                {
                    int count = 0;
                    for (int i = 0; i < _items.Count; i++)
                    {
                        if (!_items[i].IsRead)
                        {
                            count++;
                        }
                    }

                    return count;
                }
            }
        }

        /// <summary>Adds a notification to the top of the timeline.</summary>
        public EditorNotification Add(NotificationSeverity severity, string message, string source = "",
            NotificationTarget target = NotificationTarget.None, DateTimeOffset? timestamp = null)
        {
            string text = (message ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return null;
            }

            lock (_gate)
            {
                EditorNotification notification = new EditorNotification
                {
                    Id = ++_nextId,
                    Severity = severity,
                    Message = text,
                    Source = (source ?? string.Empty).Trim(),
                    Target = target,
                    Timestamp = timestamp ?? DateTimeOffset.Now,
                    IsRead = false
                };
                _items.Insert(0, notification);
                TrimLocked();
                return notification;
            }
        }

        /// <summary>Returns a snapshot of the timeline ordered newest first.</summary>
        public IReadOnlyList<EditorNotification> Snapshot()
        {
            lock (_gate)
            {
                return new List<EditorNotification>(_items);
            }
        }

        /// <summary>Marks one notification as read.</summary>
        public bool MarkRead(int id)
        {
            lock (_gate)
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    if (_items[i].Id == id)
                    {
                        if (_items[i].IsRead)
                        {
                            return false;
                        }

                        _items[i].IsRead = true;
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Marks every notification as read and returns how many changed.</summary>
        public int MarkAllRead()
        {
            lock (_gate)
            {
                int changed = 0;
                for (int i = 0; i < _items.Count; i++)
                {
                    if (!_items[i].IsRead)
                    {
                        _items[i].IsRead = true;
                        changed++;
                    }
                }

                return changed;
            }
        }

        /// <summary>Removes a single notification by identifier.</summary>
        public bool Remove(int id)
        {
            lock (_gate)
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    if (_items[i].Id == id)
                    {
                        _items.RemoveAt(i);
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Removes every notification and returns whether the timeline had entries.</summary>
        public bool ClearAll()
        {
            lock (_gate)
            {
                if (_items.Count == 0)
                {
                    return false;
                }

                _items.Clear();
                return true;
            }
        }

        /// <summary>
        /// Trims the oldest entries beyond <see cref="MaxItems" />.
        /// </summary>
        private void TrimLocked()
        {
            while (_items.Count > _maxItems)
            {
                _items.RemoveAt(_items.Count - 1);
            }
        }
    }
}
