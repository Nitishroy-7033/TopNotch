using Avalonia.Media.Imaging;
using Tmds.DBus.Protocol;

namespace TopNotch.Services
{
    /// <summary>What players report over MPRIS, the same source as the media controls of GNOME.</summary>
    public class MediaService
    {
        private const string Prefix = "org.mpris.MediaPlayer2.", ObjectPath = "/org/mpris/MediaPlayer2", Player = "org.mpris.MediaPlayer2.Player";
        private string _player, _artKey;
        private bool _busy;

        public string Title { get; private set; }
        public string Artist { get; private set; }
        public Bitmap Art { get; private set; }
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
            catch (Exception ex) { Log.Error("Media", ex); }
            finally { _busy = false; }
        }

        private async Task Refresh()
        {
            string name = null;
            Dictionary<string, VariantValue> state = null;
            var best = 0;
            foreach (var service in (await Bus.Session.Services()).Where(s => s.StartsWith(Prefix)))
            {
                Dictionary<string, VariantValue> d;
                try { d = await Bus.Session.GetAll(service, ObjectPath, Player); }
                catch (Exception ex) when (ex is DBusExceptionBase or TimeoutException or IOException) { continue; } // closed just now, or hangs
                var status = Text(d, "PlaybackStatus");
                // The one that plays wins. Then the one shown last, so a pause does not switch players.
                var rank = status == "Playing" ? 3 : status != "Paused" ? 0 : service == _player ? 2 : 1;
                if (rank > best) { best = rank; name = service; state = d; }
            }
            var info = state != null && state.TryGetValue("Metadata", out var m) ? Fields(m) : null;
            var title = info == null ? null : Text(info, "xesam:title");
            if (string.IsNullOrEmpty(title)) title = info == null || Text(info, "xesam:url") is not { } url ? null : Path.GetFileName(Uri.UnescapeDataString(url));
            if (string.IsNullOrEmpty(title))
            {
                _player = null;
                if (HasMedia) { Title = Artist = _artKey = null; Art = null; Playing = false; Changed?.Invoke(); }
                return;
            }

            var artist = info.TryGetValue("xesam:artist", out var a) ? a.Type == VariantValueType.Array ? string.Join(", ", a.GetArray<string>()) : a.Type == VariantValueType.String ? a.GetString() : "" : "";
            bool wasPlaying = Playing, newSong = title != Title || artist != Artist, hadSong = HasMedia;
            _player = name; Title = title; Artist = artist; Playing = best == 3;
            Length = Microseconds(info, "mpris:length");
            Position = Microseconds(state, "Position");
            if (Length > TimeSpan.Zero && Position > Length) Position = Length;
            if (Position < TimeSpan.Zero) Position = TimeSpan.Zero;

            var key = Text(info, "mpris:artUrl") ?? "";
            if (key != _artKey) { _artKey = key; Art = await Task.Run(() => LoadArt(key)); }
            Changed?.Invoke();
            if (newSong && Playing && (hadSong || !wasPlaying)) SongChanged?.Invoke();
        }

        /// <summary>Only pictures on this computer. The app never uses the network, so a web address shows no picture.</summary>
        private static Bitmap LoadArt(string address)
        {
            try
            {
                if (address.StartsWith("data:image/") && address.IndexOf(";base64,") is > 0 and var at) return Decode(new MemoryStream(Convert.FromBase64String(address[(at + 8)..])));
                if (!Uri.TryCreate(address, UriKind.Absolute, out var u) || !u.IsFile || !string.IsNullOrEmpty(u.Host)) return null;
                var file = new FileInfo(u.LocalPath);
                if (!file.Exists || file.Length > 20000000) return null;
                using var s = file.OpenRead();
                return Decode(s);
            }
            catch (Exception ex) { Log.Error("Art", ex); return null; } // no picture is fine, no song title is not
        }
        private static Bitmap Decode(Stream s) { using (s) return Bitmap.DecodeToWidth(s, 280); }

        public void PlayPause() => Send("PlayPause");
        public void Next() => Send("Next");
        public void Previous() => Send("Previous");

        private async void Send(string command)
        {
            if (_player == null) return;
            try { await Bus.Session.Call(_player, ObjectPath, Player, command); }
            catch (Exception ex) { Log.Error("Media", ex); }
            await Task.Delay(150); // players report the new state a moment later
            Poll();
        }

        private static Dictionary<string, VariantValue> Fields(VariantValue v)
        {
            var d = new Dictionary<string, VariantValue>();
            if (v.Type != VariantValueType.Dictionary) return d;
            for (var i = 0; i < v.Count; i++) { var e = v.GetDictionaryEntry(i); d[e.Key.GetString()] = Plain(e.Value); }
            return d;
        }
        private static VariantValue Plain(VariantValue v) => v.Type == VariantValueType.Variant ? v.GetVariantValue() : v;
        private static string Text(Dictionary<string, VariantValue> d, string key) => d.TryGetValue(key, out var v) && v.Type == VariantValueType.String ? v.GetString() : null;

        /// <summary>The standard says Int64, but players also send other number types.</summary>
        private static TimeSpan Microseconds(Dictionary<string, VariantValue> d, string key)
        {
            if (!d.TryGetValue(key, out var v)) return TimeSpan.Zero;
            var n = v.Type switch
            {
                VariantValueType.Int64 => v.GetInt64(), VariantValueType.UInt64 => v.GetUInt64(), VariantValueType.Int32 => v.GetInt32(),
                VariantValueType.UInt32 => v.GetUInt32(), VariantValueType.Double => v.GetDouble(), _ => 0.0
            };
            return n is > 0 and < 1e13 ? TimeSpan.FromMilliseconds(n / 1000) : TimeSpan.Zero; // live streams send a huge number
        }
    }
}
