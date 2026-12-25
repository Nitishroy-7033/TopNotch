using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using TopNotch.Services;
using TopNotch.Shell;

namespace TopNotch.Sections
{
    /// <summary>Groups on the left, the choices of one group on the right. Every choice works at once.</summary>
    public class SettingsSection : UserControl, ISection
    {
        private readonly Settings _s;
        private readonly StackPanel _groups = new StackPanel { Width = 104 }, _rows = new StackPanel();
        private readonly ScrollViewer _scroll;
        private readonly DispatcherTimer _forget = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        private readonly (string Name, Action Fill)[] _pages;
        private bool _sure;

        public SettingsSection(Settings settings)
        {
            _s = settings;
            _pages = new (string, Action)[] { ("Look", Look), ("Place", PlacePage), ("Behavior", Behavior),("Tabs", TabsPage), ("Alerts", AlertsPage), ("Timer", TimerPage), ("System", SystemPage) };
            _forget.Tick += (s, e) => { _forget.Stop(); _sure = false; Show(Page); };
            _scroll = new ScrollViewer { Content = _rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Margin = new Thickness(8, 0, 0, 0) };
            var dock = new DockPanel();
            DockPanel.SetDock(_groups, Dock.Left);
            dock.Children.Add(_groups);
            dock.Children.Add(_scroll);
            Content = dock;
            Show("Look");
        }

        public string Page { get; private set; }
        public event Action QuitRequested;
        public void Refresh() { }

        public void Show(string page)
        {
            if (page != Page) _scroll.ScrollToTop();
            Page = page;
            _groups.Children.Clear();
            foreach (var p in _pages)
            {
                var name = p.Name;
                var on = name == page;
                var b = Ui.Button("Row", Ui.Text(name, !on, bold: on), name + " settings" + (on ? ", selected" : ""), () => { _sure = false; Show(name); });
                b.Padding = new Thickness(10, 2, 10, 2);
                b.Height = 23; // seven groups in the height of a section
                if (on) b.SetResourceReference(BackgroundProperty, "Raise2");
                _groups.Children.Add(b);
            }
            _rows.Children.Clear();
            _pages.First(p => p.Name == page).Fill();
        }

        // ---- pages ----

        private void Look()
        {
            Choice("Theme", _s.Theme, v => _s.Theme = v, new[] { ("black", "Black"), ("graphite", "Graphite"), ("midnight", "Midnight"), ("forest", "Forest"), ("light", "Light"), ("windows", "Match Windows") }, k => Themes.Colors(k, "plain", false)["Ink"]);
            Choice("Accent", _s.Accent, v => _s.Accent = v, new[] { ("plain", "Plain"), ("blue", "Blue"), ("teal", "Teal"), ("green", "Green"), ("purple", "Purple"), ("pink", "Pink"), ("orange", "Orange") }, k => Themes.Colors(_s.Theme, k, false)["Main"]);
            Choice("Size", _s.Size, v => _s.Size = v, new[] { ("small", "Small"), ("normal", "Normal"), ("large", "Large") });
            Choice("Background", _s.Transparency, v => _s.Transparency = v, new[] { ("solid", "Solid"), ("slight", "Slightly clear"), ("more", "More clear") });
            Choice("Robot color", _s.RobotColor, v => _s.RobotColor = v, new[] { ("white", "White"), ("accent", "Same as accent") });
            Choice("Clock", _s.Clock, v => _s.Clock = v, new[] { ("windows", "Match Windows"), ("12", "12-hour"), ("24", "24-hour") });
            Switch("Show the date when no timer is running", _s.ShowDate, v => _s.ShowDate = v);
        }

        private void Behavior()
        {
            Choice("Open with", _s.OpenWith, v => _s.OpenWith = v, new[] { ("hover", "Hover"), ("click", "Click") });
            if (_s.OpenWith == "hover") Choice("Hover time", _s.HoverMs.ToString(), v => _s.HoverMs = int.Parse(v), new[] { ("100", "Short"), ("300", "Medium"), ("700", "Long") });
            Choice("Full screen", _s.InFullScreen, v => _s.InFullScreen = v, new[] { ("line", "Thin line"), ("hide", "Hide"), ("show", "Keep showing") });
            Switch("Always shrink to a thin line when not in use", _s.AutoHide, v => _s.AutoHide = v);
            Switch("Show the robot", _s.ShowRobot, v => _s.ShowRobot = v);
            Switch("Robot comes out to play", _s.RobotPlays, v => _s.RobotPlays = v);
            Note("Move the mouse to the thin line to bring the notch back.");
        }

        private void PlacePage()
        {
            Choice("Position", _s.Position, v => _s.Position = v, new[] { ("top-left", "Top left"), ("top", "Top"), ("top-right", "Top right"), ("left", "Left"), ("right", "Right"), ("bottom-left", "Bottom left"), ("bottom", "Bottom"), ("bottom-right", "Bottom right") });
            var screens = Native.Screens();
            var chosen = screens.Any(x => x.Name == _s.Screen) ? _s.Screen : "";
            Choice("Screen", chosen, v => _s.Screen = v, new[] { ("", "Main screen") }.Concat(screens.Where(x => !x.Main).Select(x => (x.Name, $"Screen {x.Name.Replace(@"\\.\DISPLAY", "")}, {x.Area.Right - x.Area.Left} x {x.Area.Bottom - x.Area.Top}"))).ToArray());
            Choice("Rounding", _s.Rounding, v => _s.Rounding = v, new[] { ("none", "Square"), ("small", "Slight"), ("normal", "Normal"), ("large", "Extra") });
            if (_s.Rounding == "none") return;
            // The names follow the position: on a side edge the two free corners are the top and the bottom one.
            if (_s.Position.Contains("-")) Note("In a screen corner only the free corner is round.");
            else Choice("Round", _s.Corners, v => _s.Corners = v, _s.OnSide ? new[] { ("both", "Both corners"), ("start", "Top only"), ("end", "Bottom only") } : new[] { ("both", "Both corners"), ("start", "Left only"), ("end", "Right only") });
        }

        private void Note(string text)
        {
            var note = Ui.Text(text, true);
            note.Margin = new Thickness(10, 8, 0, 0);
            _rows.Children.Add(note);
        }

        private void TabsPage()
        {
            foreach (var t in NotchWindow.TabInfo.Where(t => Settings.CanHide(t.Id)))
                Switch(t.Name, _s.Shows(t.Id), v => { if (v) _s.HiddenTabs.Remove(t.Id.ToString()); else _s.HiddenTabs.Add(t.Id.ToString()); });
        }

        private void AlertsPage()
        {
            Choice("Stay for", _s.AlertTime, v => _s.AlertTime = v, new[] { ("short", "Short, 4 s"), ("normal", "Normal, 7 s"), ("long", "Long, 14 s") });
            Switch("AI session needs you or finishes", _s.AlertAi, v => _s.AlertAi = v);
            Switch("Timer finished", _s.AlertTimer, v => _s.AlertTimer = v);
            Switch("Sound when the timer finishes", _s.Sound, v => _s.Sound = v);
            Switch("Call started", _s.AlertCall, v => _s.AlertCall = v);
            Switch("Preview when the song changes", _s.PreviewSong, v => _s.PreviewSong = v);
            Switch("Preview when text is copied", _s.PreviewCopy, v => _s.PreviewCopy = v);
        }

        private void TimerPage()
        {
            Number("Focus", " min", _s.FocusMinutes, 5, 5, 180, v => _s.FocusMinutes = v);
            Number("Break", " min", _s.BreakMinutes, 1, 1, 60, v => _s.BreakMinutes = v);
            Number("Rounds", "", _s.FocusRounds, 1, 1, 12, v => _s.FocusRounds = v);
            var note = Ui.Text("A running focus session uses new lengths from its next step.", true);
            note.Margin = new Thickness(10, 8, 0, 0);
            _rows.Children.Add(note);
        }

        private void SystemPage()
        {
            Switch("Start with Windows", Startup.Enabled, v => Startup.Enabled = v);
            var line = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 8, 0, 4) };
            // Two clicks, because all choices are lost.
            var reset = Ui.Button("Pill", _sure ? "Reset now?" : "Reset settings", _sure ? "Confirm reset of settings" : "Reset settings", Reset);
            if (_sure) { reset.SetResourceReference(BackgroundProperty, "Need"); reset.SetResourceReference(ForegroundProperty, "On"); }
            reset.Margin = new Thickness(0, 0, 8, 0);
            line.Children.Add(reset);
            line.Children.Add(Ui.Button("Pill", "Quit TopNotch", "Quit TopNotch", () => QuitRequested?.Invoke()));
            _rows.Children.Add(line);
            var note = Ui.Text("Reset keeps your Home widgets, file tray and Start with Windows.", true);
            note.Margin = new Thickness(10, 6, 0, 0);
            _rows.Children.Add(note);
        }

        private void Reset()
        {
            _forget.Stop();
            if (!_sure) { _sure = true; _forget.Start(); Show(Page); return; }
            _sure = false;
            _s.Reset();
            _s.Apply();
            Show(Page);
        }

        // ---- rows ----

        private void Choice(string label, string now, Action<string> set, (string Key, string Name)[] options, Func<string, Color> color = null)
        {
            var wrap = new WrapPanel();
            foreach (var o in options)
            {
                var key = o.Key;
                var on = key == now;
                object content = o.Name;
                if (color != null)
                {
                    var p = new StackPanel { Orientation = Orientation.Horizontal };
                    var dot = new Ellipse { Width = 11, Height = 11, Fill = new SolidColorBrush(color(key)), StrokeThickness = 1, Margin = new Thickness(0, 0, 6, 0) };
                    dot.SetResourceReference(Shape.StrokeProperty, "Line");
                    p.Children.Add(dot);
                    p.Children.Add(new TextBlock { Text = o.Name });
                    content = p;
                }
                var b = Ui.Button("Pill", content, label + ": " + o.Name + (on ? ", selected" : ""), () => { set(key); _s.Apply(); Show(Page); });
                b.Padding = new Thickness(10, 4, 10, 4);
                b.Margin = new Thickness(0, 2, 5, 3);
                if (on) { b.SetResourceReference(BackgroundProperty, "Main"); b.SetResourceReference(ForegroundProperty, "OnMain"); }
                wrap.Children.Add(b);
            }
            Labeled(label, wrap);
        }

        private void Number(string label, string unit, int now, int step, int min, int max, Action<int> set)
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal };
            void Add(string glyph, string name, int to)
            {
                var b = Ui.Button("Ctl", glyph, label + ": " + name, () => { set(to); _s.Apply(); Show(Page); });
                b.Width = b.Height = 28; b.FontSize = 12; b.IsEnabled = to != now;
                line.Children.Add(b);
            }
            Add("\uE738", "less", Math.Max(min, now - step));
            var value = Ui.Text(now + unit, bold: true);
            value.Width = 62; value.TextAlignment = TextAlignment.Center;
            line.Children.Add(value);
            Add("\uE710", "more", Math.Min(max, now + step));
            Labeled(label, line);
        }

        private void Labeled(string label, UIElement choices)
        {
            var row = new DockPanel { Margin = new Thickness(10, 1, 0, 1) };
            var text = Ui.Text(label);
            text.Width = 88; text.VerticalAlignment = VerticalAlignment.Top; text.Margin = new Thickness(0, 6, 0, 0);
            row.Children.Add(text);
            row.Children.Add(choices);
            _rows.Children.Add(row);
        }

        private void Switch(string text, bool on, Action<bool> set)
        {
            var c = new CheckBox { Style = Ui.Res<Style>("Switch"), Content = text, IsChecked = on };
            RoutedEventHandler changed = (s, e) => { set(c.IsChecked == true); _s.Apply(); };
            c.Checked += changed; c.Unchecked += changed;
            _rows.Children.Add(c);
        }
    }
}
