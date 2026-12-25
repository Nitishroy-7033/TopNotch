using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using TopNotch.Robot;
using TopNotch.Sections;
using TopNotch.Services;
using TopNotch.Services.Ai;

namespace TopNotch.Shell
{
    /// <summary>Line is the thin line of auto-hide and of full-screen apps.</summary>
    public enum NotchView { Small, Alert, Open, Line }

    public partial class NotchWindow : Window
    {
        private const double SectionWidth = 656, SectionHeight = 166, LineThickness = 5;
        public static readonly (Section Id, string Name, string Icon)[] TabInfo =
        {
            (Section.Home, "Home", Glyph.Home), (Section.Music, "Music", Glyph.Music), (Section.Timer, "Timer", Glyph.Timer), (Section.Clipboard, "Clipboard", Glyph.Clip),
            (Section.Ai, "AI sessions", Glyph.Ai), (Section.Git, "Git", Glyph.Git), (Section.Servers, "Servers", Glyph.Server), (Section.Tray, "File tray", Glyph.Tray), (Section.Calls, "Calls", Glyph.Mic), (Section.Controls, "Controls", Glyph.Sliders), (Section.Settings, "Settings", Glyph.Gear)
        };

        private readonly AppServices _app;
        private readonly AlertQueue _alerts = new AlertQueue();
        private readonly ISection[] _sections;
        private readonly HomeSection _home;
        private readonly TraySection _tray;
        private readonly RadioButton[] _tabs;
        private readonly RobotLife _life;
        private readonly DispatcherTimer _second, _openSoon, _closeSoon, _lineSoon, _alertEnd;
        private IntPtr _hwnd, _lastForeground;
        private int _ticks;
        /// <summary>_full: a full-screen app is in front. _quiet: nothing may pop up over it. _hidden: the notch is gone.</summary>
        private bool _full, _quiet, _hidden;
        private string _placed;
        private DateTime _keepOpenUntil;
        private double? _dragFrom;
        private DateTime _lastWheel;

        public NotchWindow(AppServices app)
        {
            _app = app;
            Themes.Apply(app.Settings); // before the window, so that it starts in the right colors
            InitializeComponent();
            _home = new HomeSection(app, s => Go(s));
            var settings = new SettingsSection(app.Settings);
            settings.QuitRequested += () => { Close(); Application.Current.Shutdown(); };
            _tray = new TraySection(app.Tray);
            var ai = new AiSection(app.Ai);
            ai.Jumped += Collapse;
            _sections = new ISection[] { _home, new MusicSection(app.Media), new TimerSection(app.Timer, app.Focus, app.Settings), new ClipboardSection(app.Clipboard), ai, new GitSection(app.Git), new ServersSection(app.Servers), _tray, new CallsSection(app.Calls), new ControlsSection(app.Controls), settings };
            foreach (FrameworkElement s in _sections) { s.Width = SectionWidth; s.Height = SectionHeight; Track.Children.Add(s); }
            _tabs = TabInfo.Select(t => MakeTab(t.Id, t.Name, t.Icon)).ToArray();

            SmallBot.ShowBody(false, false);
            _life = new RobotLife(SmallBot, BotMove, BotScale, TimeMove, SmallTimer) { CanPlay = () => View == NotchView.Small && !_hidden && _app.Settings.RobotPlays && _app.Settings.ShowRobot, HasMusic = () => _app.Media.Playing };
            _home.Poked += r => _life.Poke(r);

            _openSoon = Timer(app.Settings.HoverMs, () => { _openSoon.Stop(); if (View == NotchView.Small && Notch.IsMouseOver) Open(); });
            // After a move the notch is no longer under the mouse. It stays open for a while, so the user can follow it.
            _closeSoon = Timer(350, () => { if (DateTime.UtcNow < _keepOpenUntil) return; _closeSoon.Stop(); if (!Notch.IsMouseOver && !_tray.Dragging) Collapse(); });
            _lineSoon = Timer(900, () => { _lineSoon.Stop(); if (View == NotchView.Small && WantsLine && !Notch.IsMouseOver) SetView(NotchView.Line); });
            _alertEnd = Timer(7000, () => { if (Notch.IsMouseOver) return; EndAlert(); });
            _second = Timer(1000, OnSecond);
            Notch.MouseEnter += (s, e) =>
            {
                _closeSoon.Stop(); _lineSoon.Stop();
                // The line first becomes the small notch. A longer stay then opens it, so the small notch is seen first.
                var fromLine = View == NotchView.Line;
                if (fromLine) SetView(NotchView.Small);
                if (View != NotchView.Small || _app.Settings.OpenWith != "hover") return;
                _openSoon.Interval = TimeSpan.FromMilliseconds(fromLine ? Math.Max(450, _app.Settings.HoverMs) : _app.Settings.HoverMs);
                _openSoon.Start();
            };
            Notch.MouseLeave += (s, e) => { _openSoon.Stop(); if (View == NotchView.Open) _closeSoon.Start(); else if (View == NotchView.Small && WantsLine) _lineSoon.Start(); };
            Notch.DragEnter += OnDrag;
            Notch.DragOver += OnDrag;
            Notch.DragLeave += (s, e) => _closeSoon.Start(); // also sent between parts of the notch; the next DragOver cancels it
            Notch.Drop += OnDrop;
            Panel.MouseWheel += (s, e) => Wheel(-e.Delta);
            Viewport.PreviewMouseLeftButtonDown += (s, e) => _dragFrom = Current == Section.Tray || InSlider(e.OriginalSource) ? (double?)null : e.GetPosition(this).X; // in the tray, dragging moves files
            PreviewMouseLeftButtonUp += OnDragEnd;

            app.Timer.Changed += RefreshAll;
            app.Media.Changed += RefreshAll;
            app.Clipboard.Changed += RefreshAll;
            app.Calls.Changed += RefreshAll;
            app.Ai.Changed += RefreshAll;
            app.Git.Changed += RefreshAll;
            app.Servers.Changed += RefreshAll;
            app.Tray.Changed += RefreshAll;
            app.Controls.Changed += RefreshAll;
            app.Focus.Announce += (title, text) => { if (app.Settings.AlertTimer && app.Settings.Sound) System.Media.SystemSounds.Asterisk.Play(); Raise(new Alert(AlertKind.TimerFinished, title, text)); };
            app.Media.SongChanged += () => Raise(new Alert(AlertKind.SongChanged, app.Media.Title, app.Media.Artist));
            app.Clipboard.Copied += i => Raise(new Alert(AlertKind.TextCopied, "Copied", i.Preview));
            app.Calls.Started += d => Raise(new Alert(AlertKind.CallStarted, d.IsCallApp ? "Call started" : d.Mic ? "Microphone in use" : "Camera in use", d.App + " is using your " + (d.Mic ? "microphone" : "camera")));
            app.Ai.NeedsYou += s => Raise(new Alert(AlertKind.AiNeedsYou, s.Tool + " needs you", s.Project + (s.Detail == null ? "" : ": " + s.Detail)));
            app.Ai.Finished += s => Raise(new Alert(AlertKind.AiFinished, s.Tool + " finished", s.Project));

            app.Settings.Applied += ApplySettings;
            ApplySettings();
            Go(Section.Home);
            RefreshAll();
        }

        public NotchView View { get; private set; }
        public Section Current { get; private set; }

        // ---- window ----

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            _hwnd = new WindowInteropHelper(this).Handle;
            Native.MakeOverlay(_hwnd);
            HwndSource.FromHwnd(_hwnd).AddHook(OnMessage);
            Native.AddClipboardFormatListener(_hwnd);
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            SystemEvents.UserPreferenceChanged += OnWindowsThemeChanged;
            Place();
            _life.Start();
            _second.Start();
            OnSecond();
        }

        protected override void OnClosed(EventArgs e)
        {
            Native.RemoveClipboardFormatListener(_hwnd);
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            SystemEvents.UserPreferenceChanged -= OnWindowsThemeChanged;
            _second.Stop();
            _life.Stop();
            base.OnClosed(e);
        }

        private void OnDisplayChanged(object s, EventArgs e) => Dispatcher.BeginInvoke(new Action(Place));
        private void OnWindowsThemeChanged(object s, UserPreferenceChangedEventArgs e)
        {
            if (e.Category == UserPreferenceCategory.General && _app.Settings.Theme == "windows") Dispatcher.BeginInvoke(new Action(() => Themes.Apply(_app.Settings)));
        }
        protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi) { base.OnDpiChanged(oldDpi, newDpi); OnDisplayChanged(null, null); }

        /// <summary>The chosen place on the chosen screen, or on the main one when the chosen screen is not connected.</summary>
        private void Place()
        {
            if (_hwnd == IntPtr.Zero) return;
            var screens = Native.Screens();
            if (screens.Count == 0) return;
            var s = _app.Settings;
            var at = screens.FindIndex(x => x.Name == s.Screen);
            var screen = screens[at >= 0 ? at : Math.Max(0, screens.FindIndex(x => x.Main))];
            // At the bottom the notch sits on the taskbar, not over it. A full-screen app hides the taskbar.
            var area = s.Edge == "bottom" && !_full ? screen.Work : screen.Area;
            // Twice, because another screen can have another scaling, which changes the size in pixels.
            for (var pass = 0; pass < 2; pass++)
            {
                var (w, h) = Native.SizeOf(_hwnd);
                var x = s.Position.EndsWith("left") ? area.Left : s.Position.EndsWith("right") ? area.Right - w : area.Left + (area.Right - area.Left - w) / 2;
                var y = s.Edge == "top" ? area.Top : s.Edge == "bottom" ? area.Bottom - h : area.Top + (area.Bottom - area.Top - h) / 2;
                Native.MoveTo(_hwnd, x, y);
            }
        }

        private void ApplySettings()
        {
            var s = _app.Settings;
            Themes.Apply(s);
            Backdrop.Opacity = s.Opacity;
            if (Width != 720 * s.Scale)
            {
                Notch.LayoutTransform = new ScaleTransform(s.Scale, s.Scale);
                Width = 720 * s.Scale; Height = 240 * s.Scale;
            }
            _openSoon.Interval = TimeSpan.FromMilliseconds(s.HoverMs);
            foreach (var t in TabInfo) _tabs[(int)t.Id].Visibility = s.Shows(t.Id) ? Visibility.Visible : Visibility.Collapsed;
            if (!s.ShowRobot || !s.RobotPlays) _life.Rest();
            SmallBot.Visibility = TabBotButton.Visibility = ToastBotBox.Visibility = s.ShowRobot ? Visibility.Visible : Visibility.Collapsed;
            ShowTime();
            // The notch grows away from its own edge.
            Notch.HorizontalAlignment = s.Position.EndsWith("left") ? HorizontalAlignment.Left : s.Position.EndsWith("right") ? HorizontalAlignment.Right : HorizontalAlignment.Center;
            Notch.VerticalAlignment = s.Edge == "top" ? VerticalAlignment.Top : s.Edge == "bottom" ? VerticalAlignment.Bottom : VerticalAlignment.Center;
            var place = s.Position + "|" + s.Screen + "|" + s.Size;
            if (_placed != null && _placed != place && View == NotchView.Open) _keepOpenUntil = DateTime.UtcNow.AddSeconds(8);
            _placed = place;
            SetView(View); // new corners
            Place();
            Settle();
        }

        private bool WantsLine => _app.Settings.AutoHide || (_full && _app.Settings.InFullScreen == "line");

        /// <summary>Brings the notch in step with full-screen apps and auto-hide: gone, a line, or as usual.</summary>
        private void Settle()
        {
            var s = _app.Settings;
            var quiet = _full && s.InFullScreen != "show";
            var hide = _full && s.InFullScreen == "hide";
            var changed = quiet != _quiet || hide != _hidden;
            var wasQuiet = _quiet;
            _quiet = quiet; _hidden = hide;
            if (changed)
            {
                if (quiet && !wasQuiet) { _life.Rest(); if (View == NotchView.Alert) EndAlert(); }
                if ((quiet && !wasQuiet || hide) && View == NotchView.Open) Collapse();
                Visibility = hide ? Visibility.Hidden : Visibility.Visible;
                _life.Paused = hide;
            }
            if (View == NotchView.Line && !WantsLine) SetView(NotchView.Small);
            else if (View == NotchView.Small && WantsLine && !Notch.IsMouseOver && !_lineSoon.IsEnabled) _lineSoon.Start();
            if (changed && !quiet && (View == NotchView.Small || View == NotchView.Line)) ShowNextAlert();
        }

        private void ShowTime() => Time.Text = _app.Settings.ClockText(DateTime.Now, _app.Timer.Started);
        /// <summary>A hidden section still loads its data when a Home widget shows it.</summary>
        private bool Uses(Section s, string widget) => _app.Settings.Shows(s) || _app.Settings.Widgets.Contains(widget);
        private void PollServers() { if (Uses(Section.Servers, "servers")) _app.Servers.Poll(); }
        private void PollGit() { if (Uses(Section.Git, "git")) _app.PollGit(); }

        private void PollControls() => _ = _app.Controls.Poll(Uses(Section.Controls, "controls"));

        private IntPtr OnMessage(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
        {
            if (msg == Native.WmClipboardUpdate) _app.Clipboard.OnClipboardChanged();
            else if (msg == Native.WmMouseHWheel && View == NotchView.Open) { Wheel((short)((long)w >> 16)); handled = true; }
            else if (msg == Native.WmMouseActivate) { handled = true; return new IntPtr(Native.MaNoActivate); } // the user keeps typing where they were
            return IntPtr.Zero;
        }

        private void OnSecond()
        {
            _ticks++;
            _app.Timer.Tick();
            ShowTime();
            if (View == NotchView.Open || _ticks % 2 == 1) _app.Media.Poll();
            if (_ticks % 2 == 0) { _app.Calls.Poll(); if (View == NotchView.Open) PollControls(); else _ = _app.Controls.Poll(false); }
            if (_ticks % (View == NotchView.Open ? 2 : 4) == 1) _app.Ai.Poll();
            if (View == NotchView.Open)
            {
                if (_ticks % 3 == 0) PollServers();
                if (_ticks % 10 == 0) PollGit();
                _sections[(int)Current].Refresh();
            }

            var foreground = Native.GetForegroundWindow();
            if (foreground != _lastForeground) { _lastForeground = foreground; Native.KeepOnTop(_hwnd); }
            var full = Native.FullScreenAppRunning(_hwnd);
            if (full != _full) { _full = full; Place(); }
            Settle();
        }

        private void RefreshAll()
        {
            SmallTimer.Text = _app.Timer.Started ? _app.Timer.Text : "";
            MutedMic.Visibility = _app.Controls.MicMuted ? Visibility.Visible : Visibility.Collapsed;
            var top = _app.Ai.Sessions.FirstOrDefault();
            AiDot.Visibility = top == null || top.State == AiState.Idle ? Visibility.Collapsed : Visibility.Visible;
            if (top != null) AiDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, Ui.StateColor(top.State));
            Tabs.SetHasBadge(_tabs[(int)Section.Ai], _app.Ai.AnyNeedsYou);
            foreach (var r in new[] { SmallBot, TabBot, ToastBot }) r.SetHeadphones(_app.Media.Playing);
            if (View == NotchView.Open) _sections[(int)Current].Refresh();
        }

        // ---- the three sizes ----

        public void Open()
        {
            if (_hidden) return;
            _alertEnd.Stop();
            _alerts.Next(true);
            SetView(NotchView.Open);
            Go(Current);
            // These cost more to read, so they run only while the notch is open.
            PollServers();
            PollGit();
            PollControls();
        }

        public void Collapse()
        {
            SetView(NotchView.Small);
            _home.StopEditing();
            if (!_quiet) ShowNextAlert();
        }

        public void Raise(Alert alert)
        {
            if (!_app.Settings.Allows(alert.Kind)) return;
            var covered = _quiet || View == NotchView.Open;
            // Only the newest timer news matters, and it is the one alert that may interrupt focus.
            if (alert.Kind == AlertKind.TimerFinished) _alerts.Seen(Section.Timer);
            if (_alerts.Push(alert, covered || (_app.Focus.HoldsAlerts && alert.Kind != AlertKind.TimerFinished))) ShowAlert(alert);
        }

        private void ShowNextAlert() { var next = _alerts.Next(_app.Focus.HoldsAlerts); if (next != null) ShowAlert(next); }

        private void EndAlert()
        {
            _alertEnd.Stop();
            var next = _alerts.Next(_quiet || _app.Focus.HoldsAlerts);
            if (next != null) ShowAlert(next); else SetView(NotchView.Small);
        }

        private void ShowAlert(Alert a)
        {
            ToastTitle.Text = a.Title;
            ToastText.Text = a.Text;
            AutomationProperties.SetName(Toast, a.Title + ". " + a.Text);
            SetView(NotchView.Alert);
            switch (a.Kind)
            {
                case AlertKind.AiNeedsYou: ToastBot.Play(Mood.Wave); break;
                case AlertKind.AiFinished: ToastBot.Play(Mood.Jump, true); break;
                case AlertKind.TimerFinished: ToastBot.Play(Mood.Jump); break;
                case AlertKind.CallStarted: ToastBot.Play(Mood.Call); break;
                case AlertKind.SongChanged: ToastBot.Play(Mood.Dance, true); break;
                default: ToastBot.Play(Mood.Happy); break;
            }
            _alertEnd.Interval = TimeSpan.FromMilliseconds(_app.Settings.AlertMilliseconds(a));
            _alertEnd.Stop();
            _alertEnd.Start();
        }

        private void SetView(NotchView view)
        {
            var from = View;
            View = view;
            if (view != NotchView.Small) _life.Rest();
            if (view != NotchView.Alert) ToastBot.Play(Mood.Calm);
            var s = _app.Settings;
            var line = view == NotchView.Line;
            var (w, h, corner) = view == NotchView.Open ? (680.0, 226.0, 26.0) : view == NotchView.Alert ? (430.0, 58.0, 22.0) : !line ? (248.0, 34.0, 16.0)
                : s.OnSide ? (LineThickness, 64.0, 2.5) : (120.0, LineThickness, 2.5);
            Animate(Notch, WidthProperty, w, 320);
            Animate(Notch, HeightProperty, h, 320);
            // On a side edge both round corners share the height of the notch.
            Shape(line ? corner : Math.Min(corner * s.Round, s.OnSide ? h / 2 : h), line);
            _lineSoon.Stop();
            if (view == NotchView.Small && WantsLine && !Notch.IsMouseOver) _lineSoon.Start();
            foreach (var (layer, on) in new (UIElement, bool)[] { (Small, view == NotchView.Small), (Toast, view == NotchView.Alert), (Panel, view == NotchView.Open) })
            {
                layer.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
                if (on && from != view) layer.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Duration(200)));
            }
            _life.Extra = view == NotchView.Open ? new[] { TabBot, _home.Robot } : new[] { ToastBot };
        }

        /// <summary>The backdrop is drawn as if it hangs from the top of the screen, then turned to its own edge.</summary>
        private void Shape(double corner, bool line)
        {
            var s = _app.Settings;
            var (start, end) = s.RoundedSides();
            // A turn to the bottom or to the left edge swaps the two sides.
            var (left, right) = s.Edge == "bottom" || s.Edge == "left" ? (end, start) : (start, end);
            var angle = s.Edge == "bottom" ? 180 : s.Edge == "left" ? -90 : s.Edge == "right" ? 90 : 0;
            if (!(Backdrop.LayoutTransform is RotateTransform turn) || turn.Angle != angle) Backdrop.LayoutTransform = new RotateTransform(angle);
            Back.CornerRadius = new CornerRadius(0, 0, right || line ? corner : 0, left || line ? corner : 0);
            Back.SetResourceReference(Border.BackgroundProperty, line ? "Dim" : "Ink"); // Ink would not be seen on a dark video
            EarLeft.Visibility = left && !line && corner > 0 ? Visibility.Visible : Visibility.Collapsed;
            EarRight.Visibility = right && !line && corner > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        // ---- sections ----

        public void Go(Section section)
        {
            Current = section;
            _tabs[(int)section].IsChecked = true;
            Animate(Slide, TranslateTransform.XProperty, -SectionWidth * (int)section, 340);
            // Hidden sections must not be reachable for screen readers or keep drawing.
            for (var i = 0; i < _sections.Length; i++) ((UIElement)_sections[i]).IsEnabled = i == (int)section;
            _sections[(int)section].Refresh();
            if (View == NotchView.Open) _alerts.Seen(section);
        }

        private RadioButton MakeTab(Section id, string name, string icon)
        {
            var tab = id == Section.Settings ? GearTab : new RadioButton { Style = Ui.Res<Style>("Tab"), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 2, 0) };
            tab.Content = name; tab.Tag = icon; tab.ToolTip = name;
            AutomationProperties.SetName(tab, name);
            tab.Checked += (s, e) => { if (Current != id) Go(id); }; // Checked, not Click, so screen readers can switch too
            if (id != Section.Settings) TabList.Children.Add(tab);
            return tab;
        }

        private void Step(int by)
        {
            var to = (int)Current + by;
            while (to >= 0 && to < _sections.Length && !_app.Settings.Shows((Section)to)) to += by;
            if (to >= 0 && to < _sections.Length) Go((Section)to);
        }

        private void Wheel(int delta)
        {
            // One flick of a touchpad sends many messages.
            if (delta == 0 || (DateTime.UtcNow - _lastWheel).TotalMilliseconds < 450) return;
            _lastWheel = DateTime.UtcNow;
            Step(Math.Sign(delta));
        }

        private static bool InSlider(object source)
        {
            for (var x = source as Visual; x != null; x = VisualTreeHelper.GetParent(x) as Visual) if (x is Slider) return true;
            return false;
        }

        private void OnDragEnd(object sender, MouseButtonEventArgs e)
        {
            if (_dragFrom == null) return;
            var dx = e.GetPosition(this).X - _dragFrom.Value;
            _dragFrom = null;
            if (Math.Abs(dx) < 50) return;
            Mouse.Capture(null); // so the button under the drag does not count as clicked
            e.Handled = true;
            Step(dx < 0 ? 1 : -1);
        }

        private void OnDrag(object s, DragEventArgs e)
        {
            e.Handled = true;
            _closeSoon.Stop();
            if (_tray.Dragging || !_app.Settings.Shows(Section.Tray) || !e.Data.GetDataPresent(DataFormats.FileDrop)) { e.Effects = DragDropEffects.None; return; }
            e.Effects = e.AllowedEffects.HasFlag(DragDropEffects.Link) ? DragDropEffects.Link : DragDropEffects.Copy; // never Move
            if (View != NotchView.Open) { Current = Section.Tray; Open(); }
            else if (Current != Section.Tray) Go(Section.Tray);
        }

        private void OnDrop(object s, DragEventArgs e)
        {
            e.Handled = true;
            if (!_tray.Dragging && _app.Settings.Shows(Section.Tray) && e.Data.GetData(DataFormats.FileDrop) is string[] files)
            {
                e.Effects = e.AllowedEffects.HasFlag(DragDropEffects.Link) ? DragDropEffects.Link : DragDropEffects.Copy;
                _app.Tray.Add(files);
            }
        }

        private void OnSmallClick(object s, RoutedEventArgs e) => Open();
        private void OnToastClick(object s, RoutedEventArgs e) { if (_alerts.Current != null) Current = _alerts.Current.Target; Open(); }
        private void OnTabBotClick(object s, RoutedEventArgs e) => _life.Poke(TabBot);

        // ---- helpers ----

        private static Duration Duration(double ms) => new Duration(TimeSpan.FromMilliseconds(ms));
        private static void Animate(IAnimatable target, DependencyProperty p, double to, double ms)
        {
            if (!SystemParameters.ClientAreaAnimation) ms = 0;
            target.BeginAnimation(p, new DoubleAnimation(to, Duration(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        }
        private static DispatcherTimer Timer(double ms, Action tick)
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            t.Tick += (s, e) => tick();
            return t;
        }
    }
}
