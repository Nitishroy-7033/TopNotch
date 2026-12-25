using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using TopNotch.Sections;
using TopNotch.Services;
using TopNotch.Services.Ai;
using TopNotch.Shell;

namespace TopNotch.Tests
{
    /// <summary>Draws the real window with sample data into PNG files: Tests.exe --shots folder</summary>
    public static class Shots
    {
        private static NotchWindow _w;
        private static string _dir;
        private static readonly SamplePc Pc = new SamplePc();

        private static AppServices Start(string dir)
        {
            Directory.CreateDirectory(_dir = dir);
            // The real app always runs inside the message loop, which sets this by itself.
            System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/TopNotch;component/Theme.xaml", UriKind.Relative) });
            var s = new AppServices(Settings.Load(Path.Combine(Program.TempDir(), "settings.json")), new AiService(new Sample()), Pc);
            foreach (var t in new[] { "SELECT id, name FROM projects", "https://example.com/docs", "npm run build" }) s.Clipboard.History.Add(new ClipItem { Text = t, At = DateTime.Now });
            _w = new NotchWindow(s);
            _w.Show();
            return s;
        }

        /// <summary>The settings pages and themes: Tests.exe --looks folder</summary>
        public static int Looks(string dir)
        {
            var s = Start(dir);
            var set = s.Settings;
            var failures = 0;
            void Expect(bool ok, string what) { if (!ok) { failures++; Console.WriteLine("FAIL " + what); } }
            Visibility Tab(int i) => ((UIElement)((Panel)_w.FindName("TabList")).Children[i]).Visibility;
            void Swipe(int by) => typeof(NotchWindow).GetMethod("Step", Hidden).Invoke(_w, new object[] { by });
            Wait(600);
            _w.Open(); _w.Go(Section.Settings);
            var page = (SettingsSection)((object[])typeof(NotchWindow).GetField("_sections", Hidden).GetValue(_w))[(int)Section.Settings];
            foreach (var p in new[] { "Look", "Place", "Behavior", "Tabs", "Alerts", "Timer", "System" }) { page.Show(p); Wait(450); Save("set-" + p); }

            // Every position: the window is on its edge, and the notch lies against the same edge of the window.
            var notch = (FrameworkElement)_w.FindName("Notch");
            var work = SystemParameters.WorkArea;
            foreach (var position in Settings.Positions)
            {
                set.Position = position; set.Apply(); Wait(450); Save("place-" + position);
                var wantLeft = position.EndsWith("left") ? 0 : position.EndsWith("right") ? SystemParameters.PrimaryScreenWidth - _w.Width : (SystemParameters.PrimaryScreenWidth - _w.Width) / 2;
                var wantTop = set.Edge == "top" ? 0 : set.Edge == "bottom" ? work.Bottom - _w.Height : (SystemParameters.PrimaryScreenHeight - _w.Height) / 2;
                Expect(Math.Abs(_w.Left - wantLeft) <= 1 && Math.Abs(_w.Top - wantTop) <= 1, $"{position} is at {_w.Left} {_w.Top}, not {wantLeft} {wantTop}");
                Expect(notch.VerticalAlignment == (set.Edge == "top" ? VerticalAlignment.Top : set.Edge == "bottom" ? VerticalAlignment.Bottom : VerticalAlignment.Center), position + " grows from its edge");
                Expect(_w.View == NotchView.Open, position + " keeps the settings open after the move");
            }
            set.Position = "top"; set.Rounding = "none"; set.Apply(); Wait(300); Save("round-none");
            set.Rounding = "large"; set.Corners = "start"; set.Apply(); Wait(300); Save("round-large-left");
            _w.Collapse(); Wait(450); Save("round-large-left-small");
            set.Rounding = "normal"; set.Corners = "both"; set.AutoHide = true; set.Apply(); Wait(1500);
            Expect(_w.View == NotchView.Line && notch.ActualHeight == 5, $"auto-hide gives a line, got {_w.View} {notch.ActualHeight}"); Save("line");
            _w.Raise(new Alert(AlertKind.AiFinished, "Sample", "An alert comes out of the line")); Wait(300);
            Expect(_w.View == NotchView.Alert, "alert from the line");
            set.Position = "left"; set.Apply(); _w.Collapse(); Wait(1700);
            Expect(_w.View == NotchView.Line && notch.ActualWidth == 5, $"side line is upright, got {_w.View} {notch.ActualWidth}"); Save("line-left");
            set.AutoHide = false; set.Apply(); Wait(450);
            Expect(_w.View == NotchView.Small, "no line without auto-hide"); Save("small-left");
            set.Position = "top"; set.Apply(); _w.Open(); _w.Go(Section.Settings); Wait(450);

            var robot = 0;
            foreach (var (theme, accent) in new[] { ("graphite", "teal"), ("midnight", "purple"), ("forest", "green"), ("light", "plain"), ("light", "orange") })
            {
                set.Theme = theme; set.Accent = accent; set.RobotColor = robot++ % 2 == 0 ? "accent" : "white"; set.Apply();
                _w.Go(Section.Home); Wait(500); Save("theme-" + theme + "-" + accent);
            }
            page.Show("Look"); _w.Go(Section.Settings); Wait(500); Save("light-settings");
            _w.Collapse(); Wait(500); _w.Collapse(); Save("light-small");
            Life.Play(Robot.Mood.Wave); Wait(1300); Save("light-play");
            _w.Raise(new Alert(AlertKind.TimerFinished, "Timer finished", "25 minutes are over")); Wait(500); Save("light-alert");

            set.HiddenTabs.AddRange(new[] { "Music", "Timer" }); set.Size = "large"; set.Transparency = "more"; set.ShowRobot = false; set.ShowDate = true; set.Apply(); Wait(200);
            Expect(Tab(1) == Visibility.Collapsed && Tab(3) == Visibility.Visible, "hidden tabs");
            _w.Go(Section.Home); Swipe(1); Expect(_w.Current == Section.Clipboard, "swipe skips hidden tabs, got " + _w.Current);
            Expect(_w.Width == 864 && _w.Height == 288, "large size, got " + _w.Width);
            Expect(Math.Abs(_w.Left + _w.Width / 2 - SystemParameters.PrimaryScreenWidth / 2) <= 1 && _w.Top == 0, $"large notch is centered, got {_w.Left} {_w.Top}");
            Expect(((UIElement)_w.FindName("SmallBot")).Visibility == Visibility.Collapsed, "robot is hidden");
            set.Reset(); set.Apply(); Wait(200);
            Expect(_w.Width == 720 && Tab(1) == Visibility.Visible && ((SolidColorBrush)Application.Current.FindResource("Ink")).Color == Colors.Black, "reset");
            Expect(Math.Abs(_w.Left + 360 - SystemParameters.PrimaryScreenWidth / 2) <= 1, "centered after reset, got " + _w.Left);
            Console.WriteLine(failures == 0 ? "look checks passed" : failures + " look checks failed");
            _w.Close();
            return failures;
        }
        private const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

        public static int Run(string dir)
        {
            var s = Start(dir);
            s.Timer.Start(25);
            Wait(1500);
            Save("small");
            var failures = 0;
            foreach (var act in new[] { Robot.Mood.Wave, Robot.Mood.Throw, Robot.Mood.Nap })
            {
                Life.Play(act); Wait(1300); Save("act-" + act);
                var n = (FrameworkElement)_w.FindName("Notch");
                if (n.ActualWidth != 248 || n.ActualHeight != 34) { failures++; Console.WriteLine($"FAIL robot changed the notch size: {n.ActualWidth} x {n.ActualHeight}"); }
            }
            foreach (AlertKind k in Enum.GetValues(typeof(AlertKind)))
            {
                _w.Collapse(); Wait(50);
                var a = new Alert(k, "Sample " + k, "Sample text");
                _w.Raise(a); Wait(450);
                if (k == AlertKind.AiNeedsYou) Save("alert");
                if (_w.View != NotchView.Alert) { failures++; Console.WriteLine("FAIL alert not shown: " + k); }
                ((System.Windows.Controls.Primitives.ButtonBase)_w.FindName("Toast")).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                if (_w.View != NotchView.Open || _w.Current != a.Target) { failures++; Console.WriteLine($"FAIL {k} opened {_w.Current}"); }
            }
            // During focus, alerts wait for the break. Only the timer may speak.
            _w.Collapse(); s.Focus.Start(); Wait(50);
            _w.Raise(new Alert(AlertKind.AiFinished, "held", ""));
            if (_w.View != NotchView.Small) { failures++; Console.WriteLine("FAIL alert broke the focus session"); }
            _w.Raise(new Alert(AlertKind.TimerFinished, "break", ""));
            if (_w.View != NotchView.Alert) { failures++; Console.WriteLine("FAIL timer alert was held"); }
            _w.Collapse(); s.Focus.Stop(); _w.Collapse(); Wait(50);
            if (_w.View != NotchView.Alert) { failures++; Console.WriteLine("FAIL held alert was lost"); }
            s.Focus.Start();
            s.Tray.Add(new[] { @"C:\Windows\win.ini", @"C:\Windows\Fonts", @"C:\gone\report.pdf" });
            _w.Open();
            foreach (Section x in Enum.GetValues(typeof(Section)))
            {
                _w.Go(x); Wait(900);
                if (x == Section.Calls) { s.Calls.Apply(new List<DeviceUse> { new DeviceUse { Id = "t", App = "Microsoft Teams", Mic = true, Since = DateTime.Now.AddMinutes(-14) } }); Wait(60); }
                Save("open-" + x);
            }
            failures += Controls(s);
            Console.WriteLine(failures == 0 ? "window checks passed" : failures + " window checks failed");
            _w.Close();
            return failures;
        }

        /// <summary>Presses the real buttons against a sample PC.</summary>
        private static int Controls(AppServices s)
        {
            var failures = 0;
            void Expect(bool ok, string what) { if (!ok) { failures++; Console.WriteLine("FAIL " + what); } }
            var page = (DependencyObject)((object[])typeof(NotchWindow).GetField("_sections", Hidden).GetValue(_w))[(int)Section.Controls];
            void Press(string name) { ((System.Windows.Controls.Primitives.ButtonBase)Find(page, name)).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Wait(60); }
            _w.Go(Section.Controls); Wait(500);
            Press("Microphone, On"); Expect(s.Controls.MicMuted, "mic tile mutes");
            Press("Speaker, On"); Expect(s.Controls[Services.Control.Speaker] == false, "speaker tile");
            Press("Bluetooth, On"); Expect(s.Controls[Services.Control.Bluetooth] == true, "Bluetooth must ask first"); Save("controls-ask");
            Press("Bluetooth, Turn off?"); Expect(s.Controls[Services.Control.Bluetooth] == false, "Bluetooth off after the second press");
            ((Slider)Find(page, "Volume")).Value = 25; Expect(s.Controls[Level.Volume] == 25, "volume slider");
            s.Settings.Widgets = new List<string> { "controls", "call", "robot" };
            typeof(HomeSection).GetMethod("Build", Hidden).Invoke(((object[])typeof(NotchWindow).GetField("_sections", Hidden).GetValue(_w))[0], null);
            _w.Go(Section.Home); Wait(500); Save("home-controls");
            while (_w.View != NotchView.Small) { _w.Collapse(); Wait(400); }
            Expect(((UIElement)_w.FindName("MutedMic")).Visibility == Visibility.Visible, "muted icon"); Save("small-muted");
            return failures;
        }
        private static DependencyObject Find(DependencyObject root, string name)
        {
            if (System.Windows.Automation.AutomationProperties.GetName(root) == name) return root;
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++) { var x = Find(VisualTreeHelper.GetChild(root, i), name); if (x != null) return x; }
            return null;
        }

        private static string Repo()
        {
            if (_repo != null) return _repo;
            _repo = Directory.CreateDirectory(Path.Combine(Program.TempDir(), "website")).FullName;
            using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("git", "init -q -b main") { WorkingDirectory = _repo, UseShellExecute = false, CreateNoWindow = true })) p.WaitForExit();
            Program.Put(_repo, "index.html", "x");
            return _repo;
        }
        private static string _repo;

        private static Robot.RobotLife Life => (Robot.RobotLife)typeof(NotchWindow).GetField("_life", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(_w);

        private static void Wait(double ms)
        {
            var f = new DispatcherFrame();
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            t.Tick += (s, e) => { t.Stop(); f.Continue = false; };
            t.Start();
            Dispatcher.PushFrame(f);
        }

        private static void Save(string name)
        {
            var v = new DrawingVisual();
            using (var d = v.RenderOpen())
            {
                d.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x3D, 0x5A, 0x66)), null, new Rect(0, 0, 720, 240));
                d.DrawRectangle(new VisualBrush((Visual)_w.Content) { Stretch = Stretch.None, AlignmentX = AlignmentX.Center, AlignmentY = AlignmentY.Top }, null, new Rect(0, 0, 720, 240));
            }
            var b = new RenderTargetBitmap(720, 240, 96, 96, PixelFormats.Pbgra32);
            b.Render(v);
            var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(b));
            using (var f = File.Create(Path.Combine(_dir, name + ".png"))) p.Save(f);
        }

        private sealed class Sample : IAiReader
        {
            public string Tool => "Sample";
            public List<AiSession> Read(DateTime now) => new List<AiSession>
            {
                new AiSession { Tool = "Claude Code", Id = "1", Project = "website", Folder = Repo(), State = AiState.NeedsYou, SinceUtc = now.AddMinutes(-12) },
                new AiSession { Tool = "GitHub Copilot", Id = "2", Project = "mobile-app", State = AiState.Working, SinceUtc = now.AddMinutes(-3) },
                new AiSession { Tool = "Codex", Id = "3", Project = "api-server", State = AiState.Finished, SinceUtc = now.AddMinutes(-8) }
            };
        }
    }
}
