using System.Text.Json;
using System.Text.RegularExpressions;

namespace TopNotch.Services
{
    /// <summary>Speaker and microphones through pactl, which works with PipeWire and with PulseAudio.</summary>
    public static partial class Audio
    {
        public sealed record Recorder(string Id, string App);

        public static bool? SpeakerOn => Run.Read("pactl", "get-sink-mute", "@DEFAULT_SINK@") is { } s ? !s.Contains("yes") : null;
        public static bool SetSpeaker(bool on) => Run.Read("pactl", "set-sink-mute", "@DEFAULT_SINK@", on ? "0" : "1") != null;
        public static int? Volume => Run.Read("pactl", "get-sink-volume", "@DEFAULT_SINK@") is { } s && Percent().Match(s) is { Success: true } m ? Math.Min(100, int.Parse(m.Groups[1].Value)) : null;
        public static bool SetVolume(int percent) => Run.Read("pactl", "set-sink-volume", "@DEFAULT_SINK@", percent + "%") != null;

        /// <summary>On when any microphone can be heard. Null when there is none.</summary>
        public static bool? MicOn => Microphones() is { Count: > 0 } mics ? mics.Any(m => !m.Muted) : null;

        /// <summary>Changes every microphone, because apps can use another one than the default.</summary>
        public static bool SetMic(bool on)
        {
            var mics = Microphones();
            return mics.Count > 0 && mics.Select(m => Run.Read("pactl", "set-source-mute", m.Name, on ? "0" : "1") != null).ToList().All(ok => ok);
        }

        private static List<(string Name, bool Muted)> Microphones() =>
            // A monitor is a copy of what the speaker plays, not a microphone.
            List("sources").Where(s => !Text(s, "name").EndsWith(".monitor")).Select(s => (Text(s, "name"), s.TryGetProperty("mute", out var m) && m.ValueKind == JsonValueKind.True)).ToList();

        /// <summary>Programs that record from a microphone now.</summary>
        public static List<Recorder> Recorders()
        {
            var found = new List<Recorder>();
            var outputs = List("source-outputs");
            if (outputs.Count == 0) return found;
            var monitors = List("sources").Where(s => Text(s, "name").EndsWith(".monitor")).Select(s => Text(s, "index")).ToHashSet();
            foreach (var o in outputs)
            {
                if (monitors.Contains(Text(o, "source")) || !o.TryGetProperty("properties", out var p)) continue;
                // Volume meters of the sound settings listen too, but nobody hears that.
                if (Text(p, "media.name") == "Peak detect" || Text(p, "application.id") is "org.PulseAudio.pavucontrol" or "org.gnome.VolumeControl") continue;
                var app = Text(p, "application.name");
                if (app.Length == 0) app = Text(p, "application.process.binary");
                if (app.Length > 0) found.Add(new Recorder(Text(p, "application.process.id") is { Length: > 0 } pid ? pid : app, app));
            }
            return found;
        }

        private static List<JsonElement> List(string what)
        {
            if (Run.Read("pactl", "-f", "json", "list", what) is not { } text) return [];
            try { using var d = JsonDocument.Parse(text); return d.RootElement.EnumerateArray().Select(e => e.Clone()).ToList(); }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException) { return []; }
        }
        private static string Text(JsonElement e, string key) => e.TryGetProperty(key, out var v) ? v.ToString() : "";

        [GeneratedRegex(@"(\d+)%")] private static partial Regex Percent();
    }
}
