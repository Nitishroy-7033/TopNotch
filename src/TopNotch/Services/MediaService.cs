using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace TopNotch.Services
{
    /// <summary>What Windows reports as playing now: the same source as the media keys pop-up.</summary>
    public class MediaService
    {
        private GlobalSystemMediaTransportControlsSessionManager _manager;
        private GlobalSystemMediaTransportControlsSession _session;
        private bool _busy;
        private int _polls;
        private string _artKey;

        public string Title { get; private set; }
        public string Artist { get; private set; }
        public ImageSource Art { get; private set; }
        public bool Playing { get; private set; }
        public bool HasMedia => !string.IsNullOrEmpty(Title);
        public TimeSpan Position { get; private set; }
        public TimeSpan Length { get; private set; }

        public event Action Changed;
        public event Action SongChanged;

        public async void Poll()
        {
            if (_busy) return;
            _busy = true;
            try { await Refresh(); }
            catch (Exception ex) { Log.Error("Media", ex); _session = null; } // a player that closes mid-call throws COM errors
            finally { _busy = false; }
        }

        private async Task Refresh()
        {
            if (_manager == null) _manager = await Await(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
            _session = _manager.GetCurrentSession();
            if (_session == null) { if (HasMedia) { Title = Artist = null; Art = null; Playing = false; _artKey = null; Changed?.Invoke(); } return; }

            var wasPlaying = Playing;
            Playing = _session.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            var line = _session.GetTimelineProperties();
            Length = line.EndTime - line.StartTime;
            Position = line.Position - line.StartTime;
            // Players report their position rarely, so add the time since the last report.
            if (Playing && line.LastUpdatedTime.Year > 2000) Position += DateTimeOffset.UtcNow - line.LastUpdatedTime;
            if (Position > Length) Position = Length;
            if (Position < TimeSpan.Zero) Position = TimeSpan.Zero;

            var p = await Await(_session.TryGetMediaPropertiesAsync());
            var newSong = p.Title != Title || p.Artist != Artist;
            var hadSong = HasMedia;
            Title = p.Title; Artist = p.Artist;
            var key = _session.SourceAppUserModelId + "|" + Title + "|" + Artist;
            // Cover art often arrives a moment after the title, so retry while it is missing.
            if (key != _artKey || (Art == null && ++_polls % 3 == 0))
            {
                if (key != _artKey) _polls = 0;
                _artKey = key;
                Art = p.Thumbnail == null ? null : await LoadArt(p.Thumbnail);
            }
            Changed?.Invoke();
            if (newSong && HasMedia && Playing && (hadSong || !wasPlaying)) SongChanged?.Invoke();
        }

        private static async Task<ImageSource> LoadArt(IRandomAccessStreamReference reference)
        {
            try
            {
                using (var stream = await Await(reference.OpenReadAsync()))
                using (var reader = new DataReader(stream.GetInputStreamAt(0)))
                {
                    if (stream.Size == 0 || stream.Size > 20000000) return null;
                    await Await(reader.LoadAsync((uint)stream.Size));
                    var bytes = new byte[reader.UnconsumedBufferLength];
                    reader.ReadBytes(bytes);
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.DecodePixelWidth = 280;
                    image.StreamSource = new MemoryStream(bytes);
                    image.EndInit();
                    image.Freeze();
                    return image;
                }
            }
            catch (Exception ex) { Log.Error("Art", ex); return null; } // no picture is fine, no song title is not
        }

        public void PlayPause() => Send(s => s.TryTogglePlayPauseAsync());
        public void Next() => Send(s => s.TrySkipNextAsync());
        public void Previous() => Send(s => s.TrySkipPreviousAsync());

        private async void Send(Func<GlobalSystemMediaTransportControlsSession, IAsyncOperation<bool>> command)
        {
            if (_session == null) return;
            try { await Await(command(_session)); }
            catch (Exception ex) { Log.Error("Media", ex); }
            Poll();
        }

        // The usual AsTask() helper needs a Windows SDK file that is not on every PC, so this does the same job.
        internal static Task<T> Await<T>(IAsyncOperation<T> op)
        {
            var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            op.Completed = (o, status) =>
            {
                try
                {
                    if (status == AsyncStatus.Completed) done.TrySetResult(o.GetResults());
                    else if (status == AsyncStatus.Canceled) done.TrySetCanceled();
                    else done.TrySetException(o.ErrorCode ?? new IOException("Windows media call failed"));
                }
                catch (Exception ex) { done.TrySetException(ex); }
            };
            return done.Task;
        }
    }
}
