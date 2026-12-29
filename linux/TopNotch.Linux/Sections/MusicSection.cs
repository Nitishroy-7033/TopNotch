using TopNotch.Services;
using TopNotch.Shell;

namespace TopNotch.Sections
{
    /// <summary>A part of the open notch. Refresh is called while the section is on screen.</summary>
    public interface ISection { void Refresh(); }

    public class MusicSection : UserControl, ISection
    {
        private readonly MediaService _media;
        private readonly TextBlock _empty = Ui.Text("Nothing is playing. Start a song or video to control it here.", true), _title = Ui.Text("", size: 19, bold: true), _artist = Ui.Text("", true), _at = Ui.Text("", true), _remain = Ui.Text("", true);
        private readonly Grid _full = new() { Margin = new Thickness(4, 0), VerticalAlignment = VerticalAlignment.Center, ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        private readonly Grid _times = new() { Margin = new Thickness(0, 12, 0, 0), RowDefinitions = new RowDefinitions("Auto,Auto") };
        private readonly ImageBrush _art = new() { Stretch = Stretch.UniformToFill };
        private readonly Border _bar = Bar("Raise2"), _fill = Bar("Main");
        private readonly Button _play;

        public MusicSection(MediaService media)
        {
            _media = media;
            _empty.HorizontalAlignment = HorizontalAlignment.Center;

            var cover = new Border { Width = 138, Height = 138, CornerRadius = new CornerRadius(12), Background = Brush.Parse("#C8452D") };
            var note = new IconView { Data = Glyph.Music, Size = 46, Foreground = Brush.Parse("#FFE3C9"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            cover.Child = new Panel { Children = { note, new Border { CornerRadius = new CornerRadius(12), Background = _art } } };

            _fill.HorizontalAlignment = HorizontalAlignment.Left;
            _remain.HorizontalAlignment = HorizontalAlignment.Right;
            foreach (var t in new[] { _at, _remain }) { t.Margin = new Thickness(0, 4, 0, 0); Grid.SetRow(t, 1); }
            foreach (var e in new UIElement[] { _bar, _fill, _at, _remain }) _times.Children.Add(e);

            _play = Ui.Button("CtlMain", Glyph.Play, "Play or pause", media.PlayPause);
            _play.Margin = new Thickness(12, 0);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            foreach (var b in new[] { Ui.Button("Ctl", Glyph.Previous, "Previous", media.Previous), _play, Ui.Button("Ctl", Glyph.Next, "Next", media.Next) }) buttons.Children.Add(b);

            var right = new StackPanel { Margin = new Thickness(18, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            foreach (var e in new UIElement[] { _title, _artist, _times, buttons }) right.Children.Add(e);
            Grid.SetColumn(right, 1);
            _full.Children.Add(cover);
            _full.Children.Add(right);
            Content = new Panel { Children = { _empty, _full } };
        }

        public void Refresh()
        {
            _full.IsVisible = _media.HasMedia;
            _empty.IsVisible = !_media.HasMedia;
            if (!_media.HasMedia) return;
            _title.Text = _media.Title;
            _artist.Text = _media.Artist;
            _art.Source = _media.Art;
            _play.SetIcon(_media.Playing ? Glyph.Pause : Glyph.Play);
            // Live streams have no length.
            _times.Opacity = _media.Length > TimeSpan.Zero ? 1 : 0;
            if (_media.Length <= TimeSpan.Zero) return;
            _fill.Width = _bar.Bounds.Width * _media.Position.TotalSeconds / _media.Length.TotalSeconds;
            _at.Text = Ui.Clock(_media.Position);
            _remain.Text = "-" + Ui.Clock(_media.Length - _media.Position);
        }

        private static Border Bar(string color) { var b = new Border { Height = 4, CornerRadius = new CornerRadius(2) }; b.SetResourceReference(Border.BackgroundProperty, color); return b; }
    }
}
