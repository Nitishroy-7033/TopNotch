using System;

namespace TopNotch.Services
{
    /// <summary>Countdown based on an end time, so sleep or a busy PC cannot make it drift.</summary>
    public class TimerService
    {
        private readonly Func<DateTime> _now;
        private DateTime _end;
        private TimeSpan _left;

        public TimerService(int minutes, Func<DateTime> now = null)
        {
            _now = now ?? (() => DateTime.UtcNow);
            Total = _left = TimeSpan.FromMinutes(minutes);
        }

        public event Action Changed;
        public event Action Finished;

        public TimeSpan Total { get; private set; }
        public bool Running { get; private set; }

        public TimeSpan Left
        {
            get
            {
                if (!Running) return _left;
                var left = _end - _now();
                return left > TimeSpan.Zero ? left : TimeSpan.Zero;
            }
        }

        public bool Started => Running || (_left < Total && _left > TimeSpan.Zero);

        public string Text
        {
            get
            {
                var s = (int)Math.Ceiling(Left.TotalSeconds);
                return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60:00}:{s % 60:00}";
            }
        }

        public void Start(int minutes)
        {
            Total = _left = TimeSpan.FromMinutes(minutes);
            Running = false;
            Toggle();
        }

        public void Toggle()
        {
            if (Running) { _left = Left; Running = false; }
            else
            {
                if (_left <= TimeSpan.Zero) _left = Total;
                _end = _now() + _left;
                Running = true;
            }
            Changed?.Invoke();
        }

        public void Reset() { Running = false; _left = Total; Changed?.Invoke(); }

        public void Tick()
        {
            if (!Running) return;
            if (Left > TimeSpan.Zero) { Changed?.Invoke(); return; }
            Running = false;
            _left = TimeSpan.Zero;
            Changed?.Invoke();
            Finished?.Invoke();
        }
    }
}
