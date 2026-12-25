using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using TopNotch.Services;
using TopNotch.Services.Ai;
using TopNotch.Shell;

namespace TopNotch.Sections
{
    /// <summary>A scrolling list that is rebuilt only when its content changed, so hover and scroll stay put.</summary>
    public abstract class ListSection : UserControl, ISection
    {
        private readonly StackPanel _rows = new StackPanel();
        private readonly TextBlock _empty;
        private string _shown;

        protected ListSection(string emptyText)
        {
            _empty = new TextBlock { Text = emptyText, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }.Colored("Dim");
            var g = new Grid();
            g.Children.Add(new ScrollViewer { Content = _rows, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
            g.Children.Add(_empty);
            Content = g;
        }

        protected abstract string Signature();
        protected abstract IEnumerable<UIElement> Rows();

        public void Refresh()
        {
            var now = Signature();
            if (now == _shown) return;
            _shown = now;
            _rows.Children.Clear();
            foreach (var r in Rows()) _rows.Children.Add(r);
            _empty.Visibility = _rows.Children.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    public class ClipboardSection : ListSection
    {
        private readonly ClipboardService _clips;
        private ClipItem _copied;
        public ClipboardSection(ClipboardService clips) : base("Text, links and images you copy appear here. They are cleared when the app closes.") { _clips = clips; }

        protected override string Signature() => string.Join("|", _clips.History.Items.Select(i => i.GetHashCode() + Ui.Ago(DateTime.Now - i.At) + (i == _copied)));

        protected override IEnumerable<UIElement> Rows()
        {
            foreach (var i in _clips.History.Items)
            {
                var item = i;
                UIElement middle = Ui.Text(item.Preview);
                if (item.Image != null)
                {
                    var p = new StackPanel { Orientation = Orientation.Horizontal };
                    p.Children.Add(new Image { Source = item.Image, Height = 32, MaxWidth = 90, Margin = new Thickness(0, 0, 10, 0) });
                    p.Children.Add(middle);
                    middle = p;
                }
                var row = Ui.RowContent(Ui.Icon(item.Image != null ? Glyph.Image : item.IsLink ? Glyph.Link : Glyph.Text), middle, Ui.Text(item == _copied ? "Copied" : Ui.Ago(DateTime.Now - item.At), true));
                yield return Ui.Button("Row", row, "Copy " + item.Preview, () => { if (_clips.CopyBack(item)) { _copied = item; Refresh(); } });
            }
            if (_clips.History.Items.Count > 0)
            {
                var clear = Ui.Button("Pill", "Clear all", "Clear clipboard history", _clips.Clear);
                clear.HorizontalAlignment = HorizontalAlignment.Center;
                clear.Margin = new Thickness(0, 8, 0, 4);
                yield return clear;
            }
        }
    }

    public class AiSection : ListSection
    {
        private readonly AiService _ai;
        private string _notFound;
        public AiSection(AiService ai) : base("No AI coding sessions in the last 12 hours.") { _ai = ai; }
        public event Action Jumped;

        protected override string Signature() => _notFound + string.Join("|", _ai.Sessions.Select(s => s.Tool + s.Id + s.StateText + s.Project + Ui.Ago(DateTime.UtcNow - s.SinceUtc)));

        protected override IEnumerable<UIElement> Rows()
        {
            foreach (var x in _ai.Sessions)
            {
                var s = x;
                var second = s.StateText + (_notFound == s.Id ? ". Its window was not found" : "");
                var row = Ui.RowContent(Ui.Dot(s.State), Ui.TwoLines(s.Project, s.Tool, second, s.State == AiState.NeedsYou ? "Need" : "Dim"), Ui.Text(Ui.Ago(DateTime.UtcNow - s.SinceUtc), true));
                yield return Ui.Button("Row", row, "Go to " + s.Tool + " in " + s.Project + ", " + s.StateText, () => Jump(s));
            }
        }

        private void Jump(AiSession s)
        {
            if (SessionWindow.Show(s)) { _notFound = null; Jumped?.Invoke(); }
            else { _notFound = s.Id; Refresh(); }
        }
    }

    public class CallsSection : ListSection
    {
        private readonly CallService _calls;
        public CallsSection(CallService calls) : base("No app is using your microphone or camera.") { _calls = calls; }

        protected override string Signature() => string.Join("|", _calls.Active.Select(c => c.Id + c.Mic + c.Camera + (int)(DateTime.Now - c.Since).TotalSeconds));

        protected override IEnumerable<UIElement> Rows()
        {
            foreach (var c in _calls.Active)
            {
                var middle = new StackPanel { Margin = new Thickness(12, 0, 0, 0) };
                middle.Children.Add(Ui.Text(c.App, size: 19, bold: true));
                middle.Children.Add(Ui.Text($"Microphone {(c.Mic ? "on" : "off")}, camera {(c.Camera ? "on" : "off")}", true));
                var icon = Ui.Icon(c.Mic ? Glyph.Mic : Glyph.Camera, 32);
                icon.Colored("Done");
                yield return new Border { Padding = new Thickness(14, 12, 14, 12), Child = Ui.RowContent(icon, middle, Ui.Text(Ui.Clock(DateTime.Now - c.Since), size: 24, bold: true)) };
            }
        }
    }
}
