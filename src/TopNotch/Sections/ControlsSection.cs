using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using TopNotch.Services;
using TopNotch.Shell;
using Control = TopNotch.Services.Control;

namespace TopNotch.Sections
{
    /// <summary>Switches for the PC: one tile each, two sliders, lock and screen off.</summary>
    public class ControlsSection : UserControl, ISection
    {
        private static readonly (Control Id, string Name, string On, string Off)[] Tiles =
        {
            (Control.Mic, "Microphone", Glyph.Mic, Glyph.MicOff), (Control.Speaker, "Speaker", Glyph.Speaker, Glyph.SpeakerOff),
            (Control.Awake, "Keep awake", Glyph.Awake, Glyph.Awake), (Control.Wifi, "Wi-Fi", Glyph.Wifi, Glyph.Wifi), (Control.Bluetooth, "Bluetooth", Glyph.Bluetooth, Glyph.Bluetooth)
        };

        private readonly ControlService _pc;
        private readonly List<Action> _refresh = new List<Action>();
        private readonly DispatcherTimer _forget = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        private Control? _asked, _failed;

        public ControlsSection(ControlService pc)
        {
            _pc = pc;
            _forget.Tick += (s, e) => { _forget.Stop(); _asked = _failed = null; Refresh(); };
            var tiles = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Height = 84 };
            foreach (var t in Tiles) tiles.Children.Add(Tile(t.Id, t.Name, t.On, t.Off));

            var levels = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            levels.Children.Add(LevelRow(Services.Level.Volume, "Volume", Glyph.Speaker));
            levels.Children.Add(LevelRow(Services.Level.Brightness, "Brightness", Glyph.Sun));

            var buttons = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(18, 0, 4, 0) };
            buttons.Children.Add(Ui.Button("Pill", "Lock", "Lock this PC", _pc.Lock));
            var off = Ui.Button("Pill", "Screen off", "Turn the screen off", ScreenOff);
            off.Margin = new Thickness(6, 0, 0, 0);
            buttons.Children.Add(off);

            var bottom = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
            DockPanel.SetDock(buttons, Dock.Right);
            bottom.Children.Add(buttons);
            bottom.Children.Add(levels);
            var all = new DockPanel();
            DockPanel.SetDock(tiles, Dock.Top);
            all.Children.Add(tiles);
            all.Children.Add(bottom);
            Content = all;
        }

        public void Refresh() { foreach (var r in _refresh) r(); }

        public static string StateText(Control c, bool? on) => on == null ? "Not available" : on.Value ? "On" : c == Control.Mic || c == Control.Speaker ? "Muted" : "Off";
        /// <summary>Red marks what is silent. Green marks what is running.</summary>
        public static string StateColor(Control c, bool? on) => on == true ? "Done" : on == false && c <= Control.Speaker ? "Bad" : "Dim";

        private Button Tile(Control id, string name, string onIcon, string offIcon)
        {
            TextBlock icon = Ui.Icon(onIcon, 20), title = Ui.Text(name), state = Ui.Text("", true, 12);
            var tile = Tile(icon, title, state, name, () => Press(id));
            _refresh.Add(() =>
            {
                var on = _pc[id];
                var asks = _asked == id;
                icon.Text = on == false ? offIcon : onIcon;
                state.Text = asks ? "Turn off?" : _failed == id ? "Did not work" : StateText(id, on);
                icon.Colored(asks ? "On" : StateColor(id, on));
                title.Colored(asks ? "On" : "Text");
                state.Colored(asks ? "On" : _failed == id ? "Need" : "Dim");
                tile.SetResourceReference(BackgroundProperty, asks ? "Need" : "Raise");
                tile.IsEnabled = on != null;
                AutomationProperties.SetName(tile, name + ", " + state.Text);
            });
            return tile;
        }

        private static Button Tile(TextBlock icon, TextBlock title, TextBlock state, string name, Action press)
        {
            title.Margin = new Thickness(0, 5, 0, 0);
            var content = new StackPanel();
            foreach (var line in new[] { icon, title, state }) { line.HorizontalAlignment = HorizontalAlignment.Center; content.Children.Add(line); }
            var tile = Ui.Button("Tile", content, name, press);
            tile.ToolTip = null;
            return tile;
        }

        /// <summary>Turning a radio off can cut a call, a mouse or a keyboard, so the first click only asks.</summary>
        private async void Press(Control c)
        {
            var on = _pc[c];
            if (on == null) return;
            _forget.Stop();
            _failed = null;
            if (on.Value && (c == Control.Wifi || c == Control.Bluetooth) && _asked != c) { _asked = c; _forget.Start(); Refresh(); return; }
            _asked = null;
            if (!await _pc.Set(c, !on.Value)) { _failed = c; _forget.Start(); }
            Refresh();
        }

        private FrameworkElement LevelRow(Services.Level id, string name, string glyph)
        {
            var number = Ui.Text("", true);
            number.Width = 76;
            number.TextAlignment = TextAlignment.Right;
            var icon = Ui.Icon(glyph);
            icon.Margin = new Thickness(10, 0, 12, 0);
            var slider = new Slider { Style = Ui.Res<Style>("Level"), Maximum = 100 };
            AutomationProperties.SetName(slider, name);
            var showing = false;
            slider.ValueChanged += (s, e) => { if (!showing) _ = _pc.Set(id, (int)Math.Round(slider.Value)); };
            // The whole bar can be dragged, not only the knob.
            void Move(System.Windows.Input.MouseEventArgs e) => slider.Value = 100 * Math.Max(0, Math.Min(1, (e.GetPosition(slider).X - 7) / Math.Max(1, slider.ActualWidth - 14)));
            slider.PreviewMouseLeftButtonDown += (s, e) => { slider.CaptureMouse(); Move(e); e.Handled = true; };
            slider.PreviewMouseMove += (s, e) => { if (slider.IsMouseCaptured) Move(e); };
            slider.PreviewMouseLeftButtonUp += (s, e) => { if (slider.IsMouseCaptured) { slider.ReleaseMouseCapture(); e.Handled = true; } };

            var row = new DockPanel { Height = 32 };
            DockPanel.SetDock(icon, Dock.Left);
            DockPanel.SetDock(number, Dock.Right);
            foreach (var e in new UIElement[] { icon, number, slider }) row.Children.Add(e);
            _refresh.Add(() =>
            {
                var level = _pc[id];
                number.Text = level == null ? "Not available" : level + "%";
                slider.IsEnabled = level != null;
                if (slider.IsMouseCaptured) return;
                showing = true; slider.Value = level ?? 0; showing = false;
            });
            return row;
        }

        private async void ScreenOff()
        {
            await Task.Delay(600); // a hand that leaves the mouse would turn it on again
            if (PresentationSource.FromVisual(this) is HwndSource window) _pc.ScreenOff(window.Handle);
        }
    }
}
