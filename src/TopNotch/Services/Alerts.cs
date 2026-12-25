using System.Collections.Generic;

namespace TopNotch.Services
{
    public enum Section { Home, Music, Timer, Clipboard, Ai, Git, Servers, Tray, Calls, Controls, Settings }
    public enum AlertKind { AiNeedsYou, AiFinished, TimerFinished, CallStarted, SongChanged, TextCopied }

    public class Alert
    {
        public Alert(AlertKind kind, string title, string text) { Kind = kind; Title = title; Text = text; }
        public AlertKind Kind { get; }
        public string Title { get; }
        public string Text { get; }

        /// <summary>Previews are brief and may be dropped. Other alerts wait until they can be shown.</summary>
        public bool IsPreview => Kind == AlertKind.SongChanged || Kind == AlertKind.TextCopied;
        public int Milliseconds => IsPreview ? 2500 : 7000;

        public Section Target
        {
            get
            {
                switch (Kind)
                {
                    case AlertKind.TimerFinished: return Section.Timer;
                    case AlertKind.CallStarted: return Section.Calls;
                    case AlertKind.SongChanged: return Section.Music;
                    case AlertKind.TextCopied: return Section.Clipboard;
                    default: return Section.Ai;
                }
            }
        }
    }

    /// <summary>Decides which alert is on screen. "Blocked" means the notch is open or hidden, or a focus session holds alerts.</summary>
    public class AlertQueue
    {
        private const int MaxWaiting = 5;
        private readonly Queue<Alert> _waiting = new Queue<Alert>();

        public Alert Current { get; private set; }

        /// <summary>Returns true when the new alert should be shown now.</summary>
        public bool Push(Alert alert, bool blocked)
        {
            var free = Current == null || Current.IsPreview;
            if (!blocked && free) { Current = alert; return true; }
            if (!alert.IsPreview)
            {
                if (_waiting.Count == MaxWaiting) _waiting.Dequeue();
                _waiting.Enqueue(alert);
            }
            return false;
        }

        /// <summary>Ends the current alert and returns the next one to show, if any.</summary>
        public Alert Next(bool blocked)
        {
            Current = !blocked && _waiting.Count > 0 ? _waiting.Dequeue() : null;
            return Current;
        }

        /// <summary>The user is now looking at this section, so alerts for it are old news.</summary>
        public void Seen(Section section)
        {
            var keep = new List<Alert>();
            foreach (var a in _waiting) if (a.Target != section) keep.Add(a);
            _waiting.Clear();
            foreach (var a in keep) _waiting.Enqueue(a);
        }
    }
}
