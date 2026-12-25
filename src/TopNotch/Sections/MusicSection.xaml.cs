using System;
using System.Windows;
using System.Windows.Controls;
using TopNotch.Services;
using TopNotch.Shell;

namespace TopNotch.Sections
{
    /// <summary>A part of the open notch. Refresh is called while the section is on screen.</summary>
    public interface ISection { void Refresh(); }

    public partial class MusicSection : UserControl, ISection
    {
        private readonly MediaService _media;
        public MusicSection(MediaService media) { _media = media; InitializeComponent(); }

        public void Refresh()
        {
            Full.Visibility = _media.HasMedia ? Visibility.Visible : Visibility.Collapsed;
            Empty.Visibility = _media.HasMedia ? Visibility.Collapsed : Visibility.Visible;
            if (!_media.HasMedia) return;
            SongTitle.Text = _media.Title;
            Artist.Text = _media.Artist;
            Art.ImageSource = _media.Art;
            Play.Content = _media.Playing ? Glyph.Pause : Glyph.Play;
            // Live streams have no length.
            Times.Visibility = _media.Length > TimeSpan.Zero ? Visibility.Visible : Visibility.Hidden;
            if (_media.Length <= TimeSpan.Zero) return;
            Fill.Width = Bar.ActualWidth * _media.Position.TotalSeconds / _media.Length.TotalSeconds;
            At.Text = Ui.Clock(_media.Position);
            Remain.Text = "-" + Ui.Clock(_media.Length - _media.Position);
        }

        private void OnPrevious(object s, RoutedEventArgs e) => _media.Previous();
        private void OnPlay(object s, RoutedEventArgs e) => _media.PlayPause();
        private void OnNext(object s, RoutedEventArgs e) => _media.Next();
    }
}
