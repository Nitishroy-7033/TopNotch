using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Shapes;
using TopNotch.Services.Ai;

namespace TopNotch.Shell
{
    public static class Tabs
    {
        public static readonly DependencyProperty HasBadgeProperty = DependencyProperty.RegisterAttached("HasBadge", typeof(bool), typeof(Tabs), new PropertyMetadata(false));
        public static bool GetHasBadge(DependencyObject o) => (bool)o.GetValue(HasBadgeProperty);
        public static void SetHasBadge(DependencyObject o, bool v) => o.SetValue(HasBadgeProperty, v);
    }

    public static class Glyph
    {
        public const string Home = "\uE80F", Music = "\uE8D6", Timer = "\uE916", Clip = "\uE77F", Ai = "\uE99A", Mic = "\uE720", Camera = "\uE722", Gear = "\uE713",
            Play = "\uE768", Pause = "\uE769", Previous = "\uE892", Next = "\uE893", Text = "\uE8A5", Link = "\uE71B", Image = "\uEB9F", Edit = "\uE70F", Ok = "\uE73E", Close = "\uE711",
            Git = "\uEA3C", Server = "\uE968", Tray = "\uE8DE", Folder = "\uE8B7",
            MicOff = "\uEC54", Speaker = "\uE767", SpeakerOff = "\uE74F", Awake = "\uEC32", Wifi = "\uE701", Bluetooth = "\uE702", Sun = "\uE706", Sliders = "\uE9E9";
    }

    /// <summary>Small building blocks for lists and widgets.</summary>
    public static class Ui
    {
        public static T Res<T>(string key) => (T)Application.Current.FindResource(key);
        public static string StateColor(AiState s) => (s == AiState.NeedsYou ? "Need" : s == AiState.Working ? "Work" : s == AiState.Finished ? "Done" : "Dim");
        public static Ellipse Dot(AiState s) { var e = new Ellipse { Width = 8, Height = 8, VerticalAlignment = VerticalAlignment.Center }; e.SetResourceReference(Shape.FillProperty, StateColor(s)); return e; }

        /// <summary>Colors are set by name, so they follow a theme change.</summary>
        public static TextBlock Colored(this TextBlock t, string key) { t.SetResourceReference(TextBlock.ForegroundProperty, key); return t; }

        public static TextBlock Text(string text, bool dim = false, double size = 13, bool bold = false) => new TextBlock
        {
            Text = text, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        }.Colored(dim ? "Dim" : "Text");
        public static TextBlock Icon(string glyph, double size = 15) => new TextBlock { Style = Res<Style>("Icon"), Text = glyph, FontSize = size }.Colored("Dim");

        public static Button Button(string style, object content, string name, Action click)
        {
            var b = new Button { Style = Res<Style>(style), Content = content, ToolTip = style == "Pill" || style == "Row" ? null : name };
            AutomationProperties.SetName(b, name);
            b.Click += (s, e) => click();
            return b;
        }

        /// <summary>Bold name with a quiet note beside it, and a quiet second line.</summary>
        public static StackPanel TwoLines(string name, string note, string second, string secondBrush = "Dim")
        {
            var first = new StackPanel { Orientation = Orientation.Horizontal };
            first.Children.Add(Text(name, bold: true));
            var n = Text(note, true);
            n.Margin = new Thickness(7, 0, 0, 0);
            first.Children.Add(n);
            var both = new StackPanel();
            both.Children.Add(first);
            var line = Text(second, true);
            line.Colored(secondBrush);
            both.Children.Add(line);
            return both;
        }

        /// <summary>Left mark, growing middle, right note.</summary>
        public static Grid RowContent(UIElement left, UIElement middle, UIElement right)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 26 });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var i = 0;
            foreach (var e in new[] { left, middle, right })
            {
                if (e is FrameworkElement f && i != 1) f.HorizontalAlignment = i == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right;
                if (e is FrameworkElement r && i == 2) r.Margin = new Thickness(12, 0, 0, 0);
                Grid.SetColumn(e, i++);
                g.Children.Add(e);
            }
            return g;
        }

        public static string Ago(TimeSpan t)
        {
            if (t.TotalMinutes < 1) return "Just now";
            if (t.TotalHours < 1) return (int)t.TotalMinutes + " min";
            return t.TotalDays < 1 ? (int)t.TotalHours + " h" : (int)t.TotalDays + " d";
        }
        public static string Clock(TimeSpan t) => t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes}:{t.Seconds:00}";
    }
}
