using System;
using TopNotch.Services.Ai;

namespace TopNotch.Shell
{
    public static class Tabs
    {
        public static readonly AttachedProperty<bool> HasBadgeProperty = AvaloniaProperty.RegisterAttached<Control, bool>("HasBadge", typeof(Tabs));
        public static bool GetHasBadge(Control o) => o.GetValue(HasBadgeProperty);
        public static void SetHasBadge(Control o, bool v) => o.SetValue(HasBadgeProperty, v);
    }

    /// <summary>Small building blocks for lists and widgets.</summary>
    public static class Ui
    {
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, Dictionary<AvaloniaProperty, string>> Named = new();

        public static T Res<T>(string key) => (T)Application.Current.FindResource(key);

        /// <summary>The control follows this named resource, also after a theme change.</summary>
        public static void SetResourceReference(this Control c, AvaloniaProperty p, string key)
        {
            var names = Named.GetOrCreateValue(c);
            if (names.TryGetValue(p, out var now) && now == key) return;
            names[p] = key;
            c.Bind(p, Application.Current.GetResourceObservable(key));
        }

        public static void SetIcon(this Button b, string glyph)
        {
            if (b.Content is IconView i) i.Data = glyph;
            else b.Content = new IconView { Data = glyph };
        }
        public static string StateColor(AiState s) => (s == AiState.NeedsYou ? "Need" : s == AiState.Working ? "Work" : s == AiState.Finished ? "Done" : "Dim");
        public static Ellipse Dot(AiState s) { var e = new Ellipse { Width = 8, Height = 8, VerticalAlignment = VerticalAlignment.Center }; e.SetResourceReference(Shape.FillProperty, StateColor(s)); return e; }

        /// <summary>Colors are set by name, so they follow a theme change.</summary>
        public static TextBlock Colored(this TextBlock t, string key) { t.SetResourceReference(TextBlock.ForegroundProperty, key); return t; }

        public static TextBlock Text(string text, bool dim = false, double size = 13, bool bold = false) => new TextBlock
        {
            Text = text, FontSize = size, FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal, TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        }.Colored(dim ? "Dim" : "Text");
        public static IconView Colored(this IconView i, string key) { i.SetResourceReference(IconView.ForegroundProperty, key); return i; }
        public static IconView Icon(string glyph, double size = 16) => new IconView { Data = glyph, Size = size, VerticalAlignment = VerticalAlignment.Center }.Colored("Dim");

        public static Button Button(string style, object content, string name, Action click)
        {
            var b = new Button { Theme = Res<ControlTheme>(style), Content = content };
            if (style.StartsWith("Ctl")) b.SetIcon((string)content);
            if (style != "Pill" && style != "Row") ToolTip.SetTip(b, name);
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
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 28 });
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
