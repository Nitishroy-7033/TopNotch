using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TopNotch.Robot;
using TopNotch.Services;
using TopNotch.Shell;

namespace TopNotch.Sections
{
    /// <summary>Up to three widgets the user picks. The pencil turns on edit mode.</summary>
    public class HomeSection : UserControl, ISection
    {
        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
            { ["music"] = "Music", ["timer"] = "Timer", ["clip"] = "Clipboard", ["ai"] = "AI sessions", ["git"] = "Git", ["servers"] = "Servers", ["tray"] = "File tray", ["robot"] = "Robot", ["call"] = "Calls", ["controls"] = "Controls" };
        private readonly AppServices _app;
        private readonly Action<Section> _go;
        private readonly List<Action> _refresh = new List<Action>();
        private bool _editing;

        public HomeSection(AppServices app, Action<Section> go) { _app = app; _go = go; Build(); }

        public RobotView Robot { get; private set; }
        public event Action<RobotView> Poked;

        public void Refresh() { foreach (var r in _refresh) r(); }
        public void StopEditing() { if (_editing) { _editing = false; Build(); } }

        private void Build()
        {
            _refresh.Clear();
            Robot = null;
            var g = new Grid { Margin = new Thickness(4, 0, 4, 0) };
            foreach (var key in _app.Settings.Widgets) AddColumn(g, Card(key), new GridLength(1, GridUnitType.Star));
            if (_editing && _app.Settings.Widgets.Count < Settings.MaxWidgets) AddColumn(g, Picker(), new GridLength(158));
            else if (_app.Settings.Widgets.Count == 0) AddColumn(g, Ui.Text("Press the pencil to add widgets.", true), new GridLength(1, GridUnitType.Star));
            var edit = Ui.Button("Ctl", _editing ? Glyph.Ok : Glyph.Edit, _editing ? "Finish editing" : "Edit widgets", () => { _editing = !_editing; Build(); });
            AddColumn(g, edit, GridLength.Auto);
            Content = g;
            Refresh();
        }

        private static void AddColumn(Grid g, FrameworkElement e, GridLength width)
        {
            Grid.SetColumn(e, g.ColumnDefinitions.Count);
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = width });
            if (!(e is Button)) e.Margin = new Thickness(0, 0, 8, 0);
            g.Children.Add(e);
        }

        private FrameworkElement Card(string key)
        {
            var inner = new Grid();
            var card = new Border { CornerRadius = new CornerRadius(14), Padding = new Thickness(12, 10, 12, 10), Child = inner };
            card.SetResourceReference(Border.BackgroundProperty, "Raise");
            if (key == "robot") inner.Children.Add(RobotCard());
            else
            {
                var top = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
                top.Children.Add(Ui.Text(Names[key], true, 12));
                var body = new StackPanel();
                top.Children.Add(body);
                inner.Children.Add(top);
                var foot = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom };
                inner.Children.Add(foot);
                Fill(key, body, foot);
            }
            if (_editing)
            {
                var remove = Ui.Button("Ctl", Glyph.Close, "Remove " + Names[key], () => Change(w => w.Remove(key)));
                remove.Width = remove.Height = 26; remove.FontSize = 10; remove.SetResourceReference(BackgroundProperty, "Raise2");
                remove.HorizontalAlignment = HorizontalAlignment.Right; remove.VerticalAlignment = VerticalAlignment.Top;
                remove.Margin = new Thickness(0, -5, -7, 0);
                inner.Children.Add(remove);
            }
            return card;
        }

        private void Fill(string key, StackPanel body, StackPanel foot)
        {
            Button Go(string text, Section s) => Ui.Button("Pill", text, text + ": " + Names[key], () => _go(s));
            void Lines(IEnumerable<UIElement> lines) { body.Children.Clear(); foreach (var l in lines) { ((FrameworkElement)l).Margin = new Thickness(0, 6, 0, 0); body.Children.Add(l); } }
            switch (key)
            {
                case "music":
                    var play = Ui.Button("CtlMain", Glyph.Play, "Play or pause", _app.Media.PlayPause);
                    foot.Children.Add(Ui.Button("Ctl", Glyph.Previous, "Previous", _app.Media.Previous));
                    foot.Children.Add(play);
                    foot.Children.Add(Ui.Button("Ctl", Glyph.Next, "Next", _app.Media.Next));
                    _refresh.Add(() =>
                    {
                        play.Content = _app.Media.Playing ? Glyph.Pause : Glyph.Play;
                        foot.Visibility = _app.Media.HasMedia ? Visibility.Visible : Visibility.Collapsed;
                        Lines(_app.Media.HasMedia ? new[] { Ui.Text(_app.Media.Title, bold: true), Ui.Text(_app.Media.Artist, true) } : new[] { Ui.Text("Nothing is playing") });
                    });
                    break;
                case "timer":
                    var time = Ui.Text("", size: 27, bold: true);
                    body.Children.Add(time);
                    var run = Ui.Button("CtlMain", Glyph.Play, "Start or pause timer", _app.Timer.Toggle);
                    foot.Children.Add(run);
                    _refresh.Add(() => { time.Text = _app.Timer.Text; run.Content = _app.Timer.Running ? Glyph.Pause : Glyph.Play; });
                    break;
                case "clip":
                    foot.Children.Add(Go("Show all", Section.Clipboard));
                    _refresh.Add(() => Lines(_app.Clipboard.History.Items.Count == 0 ? new[] { Ui.Text("Nothing copied yet") } : _app.Clipboard.History.Items.Take(3).Select(i => Ui.Text(i.Preview)).ToArray()));
                    break;
                case "ai":
                    foot.Children.Add(Go("Show all", Section.Ai));
                    _refresh.Add(() => Lines(_app.Ai.Sessions.Count == 0 ? new UIElement[] { Ui.Text("No sessions") } : _app.Ai.Sessions.Take(3).Select(s =>
                    {
                        var row = Ui.RowContent(Ui.Dot(s.State), Ui.Text(s.Project), new Border());
                        row.ColumnDefinitions[0].MinWidth = 16;
                        return (UIElement)row;
                    }).ToArray()));
                    break;
                case "git":
                    foot.Children.Add(Go("Show all", Section.Git));
                    _refresh.Add(() => Lines(_app.Git.Repos.Count == 0 ? new[] { Ui.Text("No repositories") } : _app.Git.Repos.OrderByDescending(r => r.Changed).Take(3).Select(r => Ui.Text(r.Name + ": " + r.Summary)).ToArray()));
                    break;
                case "servers":
                    foot.Children.Add(Go("Show all", Section.Servers));
                    _refresh.Add(() => Lines(_app.Servers.Servers.Count == 0 ? new[] { Ui.Text("None running") } : _app.Servers.Servers.Take(3).Select(s => Ui.Text(s.Ports[0] + "  " + s.Name)).ToArray()));
                    break;
                case "tray":
                    foot.Children.Add(Go("Open tray", Section.Tray));
                    _refresh.Add(() => Lines(_app.Tray.Items.Count == 0 ? new[] { Ui.Text("Drop files on the notch") } : _app.Tray.Items.Take(3).Select(p => Ui.Text(System.IO.Path.GetFileName(p.TrimEnd('\\')))).ToArray()));
                    break;
                case "controls":
                    var mic = Ui.Button("Ctl", Glyph.Mic, "Mute or unmute the microphone", () => Flip(Services.Control.Mic));
                    var speaker = Ui.Button("Ctl", Glyph.Speaker, "Mute or unmute the speaker", () => Flip(Services.Control.Speaker));
                    foreach (var b in new[] { mic, speaker }) { b.SetResourceReference(BackgroundProperty, "Raise2"); b.Margin = new Thickness(0, 0, 6, 0); foot.Children.Add(b); }
                    var more = Go("More", Section.Controls);
                    more.VerticalAlignment = VerticalAlignment.Center;
                    foot.Children.Add(more);
                    _refresh.Add(() =>
                    {
                        var pc = _app.Controls;
                        bool? hears = pc[Services.Control.Mic], plays = pc[Services.Control.Speaker];
                        mic.Content = hears == false ? Glyph.MicOff : Glyph.Mic;
                        mic.SetResourceReference(ForegroundProperty, ControlsSection.StateColor(Services.Control.Mic, hears));
                        speaker.Content = plays == false ? Glyph.SpeakerOff : Glyph.Speaker;
                        speaker.SetResourceReference(ForegroundProperty, ControlsSection.StateColor(Services.Control.Speaker, plays));
                        mic.IsEnabled = hears != null; speaker.IsEnabled = plays != null;
                        Lines(new[] { Ui.Text("Mic: " + ControlsSection.StateText(Services.Control.Mic, hears)), Ui.Text("Speaker: " + ControlsSection.StateText(Services.Control.Speaker, plays)) });
                    });
                    break;
                case "call":
                    foot.Children.Add(Go("Details", Section.Calls));
                    _refresh.Add(() =>
                    {
                        var c = _app.Calls.Active.FirstOrDefault();
                        Lines(new[] { Ui.Text(c == null ? "No call" : c.IsCallApp ? "In a call" : "Microphone or camera in use", bold: true), Ui.Text(c?.App ?? "Mic and camera not in use", true) });
                    });
                    break;
            }
        }

        private async void Flip(Services.Control c)
        {
            if (_app.Controls[c] is bool on) await _app.Controls.Set(c, !on);
            Refresh();
        }

        private UIElement RobotCard()
        {
            var robot = new RobotView();
            Robot = robot;
            _refresh.Add(() => robot.SetHeadphones(_app.Media.Playing));
            var b = Ui.Button("Flat", new Viewbox { Child = robot, Height = 130 }, "Play with the robot", () => Poked?.Invoke(robot));
            b.HorizontalAlignment = HorizontalAlignment.Center;
            return b;
        }

        private FrameworkElement Picker()
        {
            var list = new StackPanel { Margin = new Thickness(4) };
            var title = Ui.Text("Add a widget", true);
            title.Margin = new Thickness(8, 2, 0, 2);
            list.Children.Add(title);
            foreach (var k in Settings.AllWidgets.Except(_app.Settings.Widgets))
            {
                var key = k;
                var b = Ui.Button("Row", Ui.Text(Names[key]), "Add " + Names[key], () => Change(w => w.Add(key)));
                b.Padding = new Thickness(8, 3, 8, 3);
                list.Children.Add(b);
            }
            var frame = new Grid();
            var edge = new System.Windows.Shapes.Rectangle { StrokeDashArray = new DoubleCollection { 3, 3 }, RadiusX = 14, RadiusY = 14 };
            edge.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Line");
            frame.Children.Add(edge);
            frame.Children.Add(new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(2, 6, 2, 6), Focusable = false });
            return frame;
        }

        private void Change(Action<List<string>> change) { change(_app.Settings.Widgets); _app.Settings.Save(); Build(); }
    }
}
