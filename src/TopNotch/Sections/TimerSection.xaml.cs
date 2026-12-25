using System;
using System.Windows;
using System.Windows.Controls;
using TopNotch.Services;
using TopNotch.Shell;

namespace TopNotch.Sections
{
    public partial class TimerSection : UserControl, ISection
    {
        private readonly TimerService _timer;
        private readonly Settings _settings;
        private readonly FocusService _focus;

        public TimerSection(TimerService timer, FocusService focus, Settings settings)
        {
            _timer = timer; _settings = settings; _focus = focus;
            InitializeComponent();
            foreach (var m in new[] { 5, 15, 25, 50 })
            {
                var minutes = m;
                var b = Ui.Button("Pill", m + " min", m + " minutes", () => Begin(minutes, true));
                b.Tag = m;
                b.Margin = new Thickness(6, 0, 0, 0);
                Presets.Children.Add(b);
            }
        }

        public void Refresh()
        {
            Time.Text = _timer.Text;
            FocusButton.Content = _focus.Phase == FocusPhase.None ? $"Focus {_settings.FocusMinutes} / {_settings.BreakMinutes}" : "End focus";
            FocusButton.ToolTip = _focus.Phase == FocusPhase.None ? $"{_settings.FocusRounds} rounds of work and break. Alerts wait until the break." : null;
            Status.Text = _focus.Text != null ? _focus.Text + (_timer.Running ? "" : ", paused") : _timer.Running ? "Running" : _timer.Left == TimeSpan.Zero ? "Finished" : _timer.Started ? "Paused" : "Ready";
            Run.Content = _timer.Running ? Glyph.Pause : Glyph.Play;
            foreach (Button b in Presets.Children)
            {
                var on = _focus.Phase == FocusPhase.None && (int)b.Tag == (int)_timer.Total.TotalMinutes;
                b.SetResourceReference(BackgroundProperty, on ? "Main" : "Raise2");
                b.SetResourceReference(ForegroundProperty, on ? "OnMain" : "Text");
            }
        }

        private void Begin(int minutes, bool start)
        {
            minutes = Math.Max(1, Math.Min(180, minutes));
            _focus.Leave();
            _settings.TimerMinutes = minutes;
            _settings.Save();
            _timer.Start(minutes);
            if (!start) _timer.Reset();
        }

        private void OnLess(object s, RoutedEventArgs e) => Begin((int)_timer.Total.TotalMinutes - 1, _timer.Running);
        private void OnMore(object s, RoutedEventArgs e) => Begin((int)_timer.Total.TotalMinutes + 1, _timer.Running);
        private void OnReset(object s, RoutedEventArgs e) => _timer.Reset();
        private void OnFocus(object s, RoutedEventArgs e) { if (_focus.Phase == FocusPhase.None) _focus.Start(); else _focus.Stop(); }
        private void OnRun(object s, RoutedEventArgs e) => _timer.Toggle();
    }
}
