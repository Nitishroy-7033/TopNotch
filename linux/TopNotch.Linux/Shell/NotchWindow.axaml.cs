using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.VisualTree;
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
        private readonly X11 _x;
        private readonly TranslateTransform BotMove = new(4, -8), TimeMove = new(), Slide = new();
        private readonly ScaleTransform BotScale = new(.82, .82);
        private int _ticks;
        /// <summary>_full: a full-screen app is in front. _quiet: nothing may pop up over it. _hidden: the notch is gone.</summary>
        private bool _full, _quiet, _hidden;
        private string _placed;
        private Size _size = new(248, 34);
        private DateTime _keepOpenUntil;
        private double? _dragFrom;
        private DateTime _lastWheel;
        private PixelPoint _watched = new(-1, -1);

        public NotchWindow(AppServices app)
        {
            _app = app;
            _this = this;
            Themes.Apply(app.Settings); // before the window, so that it starts in the right colors
            InitializeComponent();
            BotBox.RenderTransform = new TransformGroup { Children = { BotScale, BotMove } };
            Time.RenderTransform = TimeMove;
            Track.RenderTransform = Slide;
            MutedMic.Data = Glyph.MicOff;
            ToastArrow.Data = Glyph.Right;
            Back.SetResourceReference(Backdrop.FillProperty, "Ink");
            // Only the X11 backend gives an "XID". The notch cannot work without one.
            if (TryGetPlatformHandle() is not { HandleDescriptor: "XID" } handle) throw new PlatformNotSupportedException("TopNotch for Linux needs X11 or XWayland.");
            _x = new X11(handle.Handle);
            _x.SkipWindowManager();
            SessionWindow.X = _x;
            _home = new HomeSection(app, s => Go(s));
            var settings = new SettingsSection(app.Settings);
            settings.QuitRequested += Close;
            _tray = new TraySection(app.Tray);
            var ai = new AiSection(app.Ai);
            ai.Jumped += Collapse;
            _sections = new ISection[] { _home, new MusicSection(app.Media), new TimerSection(app.Timer, app.Focus, app.Settings), new ClipboardSection(app.Clipboard), ai, new GitSection(app.Git), new ServersSection(app.Servers), _tray, new CallsSection(app.Calls), new ControlsSection(app.Controls), settings };
            foreach (FrameworkElement s in _sections) { s.Width = SectionWidth; s.Height = SectionHeight; Track.Children.Add(s); }
            _tabs = TabInfo.Select(t => MakeTab(t.Id, t.Name, t.Icon)).ToArray();

            SmallBot.ShowBody(false, false);
            _life = new RobotLife(SmallBot, BotMove, BotScale, TimeMove, SmallTimer, _x.Cursor) { CanPlay = () => View == NotchView.Small && !_hidden && _app.Settings.RobotPlays && _app.Settings.ShowRobot, HasMusic = () => _app.Media.Playing };
            _home.Poked += r => _life.Poke(r);

            _openSoon = Timer(app.Settings.HoverMs, () => { _openSoon.Stop(); if (View == NotchView.Small && _x.MouseIsOver()) Open(); });
            // After a move the notch is no longer under the mouse. It stays open for a while, so the user can follow it.
            _closeSoon = Timer(350, () => { if (DateTime.UtcNow < _keepOpenUntil) return; if (_x.MouseIsOver() || _tray.Dragging) return; _closeSoon.Stop(); Collapse(); });
            _lineSoon = Timer(900, () => { _lineSoon.Stop(); if (View == NotchView.Small && WantsLine && !_x.MouseIsOver()) SetView(NotchView.Line); });
            _alertEnd = Timer(7000, () => { if (_x.MouseIsOver()) return; EndAlert(); });
            _second = Timer(1000, OnSecond);
            Notch.PointerEntered += (s, e) =>
            {
                _closeSoon.Stop(); _lineSoon.Stop();
                // The line first becomes the small notch. A longer stay then opens it, so the small notch is seen first.
                var fromLine = View == NotchView.Line;
                if (fromLine) SetView(NotchView.Small);
                if (View != NotchView.Small || _app.Settings.OpenWith != "hover") return;
                _openSoon.Interval = TimeSpan.FromMilliseconds(fromLine ? Math.Max(450, _app.Settings.HoverMs) : _app.Settings.HoverMs);
                _openSoon.Start();
            };
            Notch.PointerExited += (s, e) => { _openSoon.Stop(); if (View == NotchView.Open) _closeSoon.Start(); else if (View == NotchView.Small && WantsLine) _lineSoon.Start(); };
            DragDrop.AddDragEnterHandler(Notch, OnDrag);
            DragDrop.AddDragOverHandler(Notch, OnDrag);
            DragDrop.AddDragLeaveHandler(Notch, (s, e) => _closeSoon.Start()); // also sent between parts of the notch; the next DragOver cancels it
            DragDrop.AddDropHandler(Notch, OnDrop);
            Panel.PointerWheelChanged += (s, e) => { if (!InScroller(e.Source)) Wheel(-(e.Delta.X != 0 ? e.Delta.X : e.Delta.Y)); };
            Viewport.AddHandler(PointerPressedEvent, (s, e) => _dragFrom = Current == Section.Tray || InSlider(e.Source) ? null : e.GetPosition(this).X, RoutingStrategies.Tunnel); // in the tray, dragging moves files
            AddHandler(PointerReleasedEvent, OnDragEnd, RoutingStrategies.Tunnel);

            app.Timer.Changed += RefreshAll;
            app.Media.Changed += RefreshAll;
            app.Clipboard.Changed += RefreshAll;
            app.Calls.Changed += RefreshAll;
            app.Ai.Changed += RefreshAll;
            app.Git.Changed += RefreshAll;
            app.Servers.Changed += RefreshAll;
            app.Tray.Changed += RefreshAll;
            app.Controls.Changed += RefreshAll;
            app.Focus.Announce += (title, text) => { if (app.Settings.AlertTimer && app.Settings.Sound) Desktop.PlaySound(); Raise(new Alert(AlertKind.TimerFinished, title, text)); };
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

        protected override void OnOpened(EventArgs e)
        {
            base.OnOpened(e);
            _app.Clipboard.Board = Clipboard;
            X11.WatchClipboard(() => Dispatcher.UIThread.Post(_app.Clipboard.OnClipboardChanged));
            Screens.Changed += (_, _) => Dispatcher.UIThread.Post(Place);
            ScalingChanged += (_, _) => Place();
            if (Application.Current.PlatformSettings is { } system) system.ColorValuesChanged += (_, _) => { if (_app.Settings.Theme == "windows") Themes.Apply(_app.Settings); };
            Place();
            _life.Start();
            _second.Start();
            OnSecond();
        }

        protected override void OnClosed(EventArgs e)
        {
            _second.Stop();
            _life.Stop();
            SessionWindow.X = null;
            _x.Dispose();
            base.OnClosed(e);
        }

        public sealed record ScreenInfo(string Name, bool Main, int Width, int Height, PixelRect Area, PixelRect Work);
        private static NotchWindow _this;
        public static List<ScreenInfo> ScreenList() => _this == null ? [] : _this.Screens.All.Select((s, i) => new ScreenInfo(s.DisplayName ?? "Screen " + (i + 1), s.IsPrimary, s.Bounds.Width, s.Bounds.Height, s.Bounds, s.WorkingArea)).ToList();

        /// <summary>The chosen place on the chosen screen, or on the main one when the chosen screen is not connected.</summary>
        private void Place()
        {
            var screens = ScreenList();
            if (screens.Count == 0) return;
            var s = _app.Settings;
            var at = screens.FindIndex(x => x.Name == s.Screen);
            var screen = screens[at >= 0 ? at : Math.Max(0, screens.FindIndex(x => x.Main))];
            // At the bottom the notch sits on the dock, not over it. A full-screen app hides the dock.
            var area = s.Edge == "bottom" && !_full ? screen.Work : screen.Area;
            int w = Pixels(Width), h = Pixels(Height);
            var x = s.Position.EndsWith("left") ? area.X : s.Position.EndsWith("right") ? area.Right - w : area.X + (area.Width - w) / 2;
            var y = s.Edge == "top" ? area.Y : s.Edge == "bottom" ? area.Bottom - h : area.Y + (area.Height - h) / 2;
            Position = new PixelPoint(x, y);
            var watch = new PixelPoint(screen.Area.X + screen.Area.Width / 2, screen.Area.Y);
            if (watch != _watched) { _watched = watch; _x.WatchFullScreen(watch); }
            TakeMouse();
        }

        private int Pixels(double v) => (int)Math.Round(v * RenderScaling);

        /// <summary>Tells X11 which part of the window is the notch now.</summary>
        private void TakeMouse()
        {
            if (_hidden) { _x.TakeMouseOnlyIn(default); return; }
            var s = _app.Settings;
            double w = _size.Width * s.Scale, h = _size.Height * s.Scale;
            var x = s.Position.EndsWith("left") ? 0 : s.Position.EndsWith("right") ? Width - w : (Width - w) / 2;
            var y = s.Edge == "top" ? 0 : s.Edge == "bottom" ? Height - h : (Height - h) / 2;
            _x.TakeMouseOnlyIn(new PixelRect(Pixels(x), Pixels(y), Pixels(w), Pixels(h)));
        }

        private void ApplySettings()
        {
            var s = _app.Settings;
            Themes.Apply(s);
            Back.Opacity = s.Opacity;
            if (Width != 720 * s.Scale)
            {
                Scaler.LayoutTransform = new ScaleTransform(s.Scale, s.Scale);
                Width = 720 * s.Scale; Height = 240 * s.Scale;
            }
            _openSoon.Interval = TimeSpan.FromMilliseconds(s.HoverMs);
            foreach (var t in TabInfo) _tabs[(int)t.Id].IsVisible = s.Shows(t.Id);
            if (!s.ShowRobot || !s.RobotPlays) _life.Rest();
            SmallBot.IsVisible = TabBotButton.IsVisible = ToastBotBox.IsVisible = s.ShowRobot;
            ShowTime();
            // The notch grows away from its own edge.
            Scaler.HorizontalAlignment = s.Position.EndsWith("left") ? HorizontalAlignment.Left : s.Position.EndsWith("right") ? HorizontalAlignment.Right : HorizontalAlignment.Center;
            Scaler.VerticalAlignment = s.Edge == "top" ? VerticalAlignment.Top : s.Edge == "bottom" ? VerticalAlignment.Bottom : VerticalAlignment.Center;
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
                Notch.IsVisible = !hide;
                TakeMouse();
                _life.Paused = hide;
            }
            if (View == NotchView.Line && !WantsLine) SetView(NotchView.Small);
            else if (View == NotchView.Small && WantsLine && !_x.MouseIsOver() && !_lineSoon.IsEnabled) _lineSoon.Start();
            if (changed && !quiet && (View == NotchView.Small || View == NotchView.Line)) ShowNextAlert();
        }

        private void ShowTime() => Time.Text = _app.Settings.ClockText(DateTime.Now, _app.Timer.Started);
        /// <summary>A hidden section still loads its data when a Home widget shows it.</summary>
        private bool Uses(Section s, string widget) => _app.Settings.Shows(s) || _app.Settings.Widgets.Contains(widget);
        private void PollServers() { if (Uses(Section.Servers, "servers")) _app.Servers.Poll(); }
        private void PollGit() { if (Uses(Section.Git, "git")) _app.PollGit(); }

        private void PollControls() => _ = _app.Controls.Poll(Uses(Section.Controls, "controls"));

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

            var full = _x.FullScreenAppRunning();
            if (full != _full) { _full = full; Place(); }
            Settle();
        }

        private void RefreshAll()
        {
            SmallTimer.Text = _app.Timer.Started ? _app.Timer.Text : "";
            MutedMic.IsVisible = _app.Controls.MicMuted;
            var top = _app.Ai.Sessions.FirstOrDefault();
            AiDot.IsVisible = !(top == null || top.State == AiState.Idle);
            if (top != null) AiDot.SetResourceReference(Avalonia.Controls.Shapes.Shape.FillProperty, Ui.StateColor(top.State));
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
            Motion.To(Notch, WidthProperty, w, 320, true);
            Motion.To(Notch, HeightProperty, h, 320, true);
            _size = new Size(w, h);
            TakeMouse();
            _x.Raise();
            // On a side edge both round corners share the height of the notch.
            Shape(line ? corner : Math.Min(corner * s.Round, s.OnSide ? h / 2 : h), line);
            _lineSoon.Stop();
            if (view == NotchView.Small && WantsLine && !_x.MouseIsOver()) _lineSoon.Start();
            foreach (var (layer, on) in new (UIElement, bool)[] { (Small, view == NotchView.Small), (Toast, view == NotchView.Alert), (Panel, view == NotchView.Open) })
            {
                layer.IsVisible = on;
                if (on && from != view) Motion.Once(layer, OpacityProperty, 200, (0, 0), (1, 1));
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
            Back.Shape(s.Edge, left || line ? corner : 0, right || line ? corner : 0, !line);
            Back.SetResourceReference(Backdrop.FillProperty, line ? "Dim" : "Ink"); // Ink would not be seen on a dark video
        }

        // ---- sections ----

        public void Go(Section section)
        {
            Current = section;
            _tabs[(int)section].IsChecked = true;
            Motion.To(Slide, TranslateTransform.XProperty, -SectionWidth * (int)section, 340, true);
            // Hidden sections must not be reachable for screen readers or keep drawing.
            for (var i = 0; i < _sections.Length; i++) ((UIElement)_sections[i]).IsEnabled = i == (int)section;
            _sections[(int)section].Refresh();
            if (View == NotchView.Open) _alerts.Seen(section);
        }

        private RadioButton MakeTab(Section id, string name, string icon)
        {
            var tab = id == Section.Settings ? GearTab : new RadioButton { Theme = Ui.Res<ControlTheme>("Tab"), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 2, 0) };
            tab.Content = name; tab.Tag = icon; ToolTip.SetTip(tab, name);
            AutomationProperties.SetName(tab, name);
            tab.IsCheckedChanged += (s, e) => { if (tab.IsChecked == true && Current != id) Go(id); }; // Checked, not Click, so screen readers can switch too
            if (id != Section.Settings) TabList.Children.Add(tab);
            return tab;
        }

        private void Step(int by)
        {
            var to = (int)Current + by;
            while (to >= 0 && to < _sections.Length && !_app.Settings.Shows((Section)to)) to += by;
            if (to >= 0 && to < _sections.Length) Go((Section)to);
        }

        private void Wheel(double delta)
        {
            // One flick of a touchpad sends many messages.
            if (delta == 0 || (DateTime.UtcNow - _lastWheel).TotalMilliseconds < 450) return;
            _lastWheel = DateTime.UtcNow;
            Step(Math.Sign(delta));
        }

        private static bool InSlider(object source) => (source as Visual)?.FindAncestorOfType<LevelBar>(true) != null;
        /// <summary>The wheel scrolls a long list, also when the list is already at its end.</summary>
        private static bool InScroller(object source) => (source as Visual)?.FindAncestorOfType<ScrollViewer>(true) is { } v && v.Extent.Height > v.Viewport.Height + 1;

        private void OnDragEnd(object sender, PointerReleasedEventArgs e)
        {
            if (_dragFrom == null) return;
            var dx = e.GetPosition(this).X - _dragFrom.Value;
            _dragFrom = null;
            if (Math.Abs(dx) < 50) return;
            e.Pointer.Capture(null); // so the button under the drag does not count as clicked
            e.Handled = true;
            Step(dx < 0 ? 1 : -1);
        }

        private void OnDrag(object s, DragEventArgs e)
        {
            e.Handled = true;
            _closeSoon.Stop();
            if (_tray.Dragging || !_app.Settings.Shows(Section.Tray) || !e.DataTransfer.Contains(DataFormat.File)) { e.DragEffects = DragDropEffects.None; return; }
            e.DragEffects = Wanted(e);
            if (View != NotchView.Open) { Current = Section.Tray; Open(); }
            else if (Current != Section.Tray) Go(Section.Tray);
        }

        private void OnDrop(object s, DragEventArgs e)
        {
            e.Handled = true;
            if (_tray.Dragging || !_app.Settings.Shows(Section.Tray) || e.DataTransfer.TryGetFiles() is not { } files) return;
            e.DragEffects = Wanted(e);
            _app.Tray.Add(files.Select(f => f.TryGetLocalPath()).Where(p => p != null).ToList());
        }

        /// <summary>Never Move, because then the other app would delete its file.</summary>
        private static DragDropEffects Wanted(DragEventArgs e) => e.DragEffects.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy : e.DragEffects & DragDropEffects.Link;

        private void OnSmallClick(object s, RoutedEventArgs e) => Open();
        private void OnToastClick(object s, RoutedEventArgs e) { if (_alerts.Current != null) Current = _alerts.Current.Target; Open(); }
        private void OnTabBotClick(object s, RoutedEventArgs e) => _life.Poke(TabBot);

        // ---- helpers ----

        private static DispatcherTimer Timer(double ms, Action tick)
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            t.Tick += (s, e) => tick();
            return t;
        }
    }
}
