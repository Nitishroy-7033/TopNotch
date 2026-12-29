using System;
using TopNotch.Services;
using TopNotch.Shell;

namespace TopNotch.Sections
{
    public class TimerSection : UserControl, ISection
    {
        private readonly TimerService _timer;
        private readonly Settings _settings;
        private readonly FocusService _focus;
        private readonly TextBlock Time = Ui.Text("", size: 58, bold: true), Status = Ui.Text("", true);
        private readonly StackPanel Presets = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        private readonly Button FocusButton, Run;

        public TimerSection(TimerService timer, FocusService focus, Settings settings)
        {
            _timer = timer; _settings = settings; _focus = focus;
            Status.Margin = new Thickness(3, 0, 0, 0);
            var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, Children = { Time, Status } };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
            void Add(Button b, double after) { b.Margin = new Thickness(0, 0, after, 0); b.VerticalAlignment = VerticalAlignment.Center; buttons.Children.Add(b); }
            FocusButton = Ui.Button("Pill", "", "Focus session", () => { if (_focus.Phase == FocusPhase.None) _focus.Start(); else _focus.Stop(); });
            Run = Ui.Button("CtlMain", Glyph.Play, "Start or pause timer", _timer.Toggle);
            Add(FocusButton, 10);
            Add(Ui.Button("Ctl", Glyph.Minus, "1 minute less", () => Begin((int)_timer.Total.TotalMinutes - 1, _timer.Running)), 8);
            Add(Ui.Button("Ctl", Glyph.Plus, "1 minute more", () => Begin((int)_timer.Total.TotalMinutes + 1, _timer.Running)), 8);
            Add(Ui.Button("Ctl", Glyph.Reset, "Reset timer", _timer.Reset), 12);
            Add(Run, 0);
            var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Children = { Presets, buttons } };
            Content = new Panel { Margin = new Thickness(22, 0), Children = { left, right } };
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
            ToolTip.SetTip(FocusButton, _focus.Phase == FocusPhase.None ? $"{_settings.FocusRounds} rounds of work and break. Alerts wait until the break." : null);
            Status.Text = _focus.Text != null ? _focus.Text + (_timer.Running ? "" : ", paused") : _timer.Running ? "Running" : _timer.Left == TimeSpan.Zero ? "Finished" : _timer.Started ? "Paused" : "Ready";
            Run.SetIcon(_timer.Running ? Glyph.Pause : Glyph.Play);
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

    }
}
