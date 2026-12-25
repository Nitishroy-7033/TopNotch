using System;

namespace TopNotch.Services
{
    public enum FocusPhase { None, Work, Break }

    /// <summary>Work and break rounds on top of the normal timer.</summary>
    public class FocusService
    {
        private int Rounds => Math.Max(Round, _settings.FocusRounds);
        private readonly TimerService _timer;
        private readonly Settings _settings;

        public FocusService(TimerService timer, Settings settings)
        {
            _timer = timer; _settings = settings;
            timer.Finished += OnFinished;
        }

        public FocusPhase Phase { get; private set; }
        public int Round { get; private set; }
        /// <summary>Alerts wait while this is true. A paused session does not hold them.</summary>
        public bool HoldsAlerts => Phase == FocusPhase.Work && _timer.Running;
        public string Text => Phase == FocusPhase.Work ? $"Focus {Round} of {Rounds}" : Phase == FocusPhase.Break ? $"Break {Round} of {Rounds - 1}" : null;

        /// <summary>Title and text for each end of a timer, with or without a focus session.</summary>
        public event Action<string, string> Announce;

        public void Start() { Round = 1; Begin(FocusPhase.Work); }

        /// <summary>Back to the plain timer.</summary>
        public void Stop()
        {
            Phase = FocusPhase.None;
            _timer.Start(_settings.TimerMinutes);
            _timer.Reset();
        }

        /// <summary>The user set the timer by hand, which ends the session but keeps their time.</summary>
        public void Leave() => Phase = FocusPhase.None;

        private void Begin(FocusPhase phase)
        {
            Phase = phase;
            _timer.Start(phase == FocusPhase.Work ? _settings.FocusMinutes : _settings.BreakMinutes);
        }

        private void OnFinished()
        {
            if (Phase == FocusPhase.Work && Round < Rounds)
            {
                Begin(FocusPhase.Break);
                Announce?.Invoke("Time for a break", $"Focus {Round} of {Rounds} done. Rest for {_settings.BreakMinutes} minutes");
            }
            else if (Phase == FocusPhase.Work)
            {
                Stop();
                Announce?.Invoke("Focus session complete", $"All {Rounds} rounds are done");
            }
            else if (Phase == FocusPhase.Break)
            {
                Round++;
                Begin(FocusPhase.Work);
                Announce?.Invoke("Back to focus", $"Round {Round} of {Rounds} has started");
            }
            else Announce?.Invoke("Timer finished", (int)_timer.Total.TotalMinutes + " minutes are over");
        }
    }
}
