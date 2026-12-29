namespace TopNotch.Services
{
    public class DeviceUse
    {
        public string Id;
        public string App;
        public bool Mic;
        public bool Camera;
        public DateTime Since;
        public bool IsCallApp;
    }

    /// <summary>Which programs use the microphone (from the sound server) and the camera (from open device files).</summary>
    public class CallService
    {
        private static readonly string[] CallApps = { "teams", "zoom", "webex", "slack", "skype", "discord", "whatsapp", "meet", "telegram", "signal", "element" };
        /// <summary>They pass the camera on to other programs, or only look which cameras there are.</summary>
        private static readonly HashSet<string> Middlemen = new() { "pipewire", "wireplumber", "pipewire-media-session" };
        private readonly Dictionary<string, DateTime> _since = new();
        private HashSet<string> _known;
        private bool _busy;

        public IReadOnlyList<DeviceUse> Active { get; private set; } = new List<DeviceUse>();
        public event Action Changed;
        public event Action<DeviceUse> Started;

        public async void Poll()
        {
            if (_busy) return;
            _busy = true;
            try { Apply(await Task.Run(Read)); }
            catch (Exception ex) { Log.Error("Calls", ex); }
            finally { _busy = false; }
        }

        public void Apply(List<DeviceUse> now)
        {
            string Key(IEnumerable<DeviceUse> l) => string.Join("|", l.Select(d => d.Id + d.Mic + d.Camera));
            var changed = Key(now) != Key(Active);
            Active = now;
            if (changed) Changed?.Invoke();
            var ids = new HashSet<string>(now.Select(d => d.Id));
            // On the first poll the user already knows about a running call.
            if (_known != null) foreach (var d in now.Where(d => !_known.Contains(d.Id))) Started?.Invoke(d);
            _known = ids;
        }

        private List<DeviceUse> Read()
        {
            var found = new Dictionary<string, DeviceUse>();
            DeviceUse Use(string app)
            {
                // By name, because a browser uses one process for the microphone and another one for the camera.
                var id = app.ToLowerInvariant();
                if (!_since.TryGetValue(id, out var since)) _since[id] = since = DateTime.Now;
                if (!found.TryGetValue(id, out var use)) found[id] = use = new DeviceUse { Id = id, App = app, Since = since, IsCallApp = CallApps.Any(id.Contains) };
                return use;
            }

            foreach (var r in Audio.Recorders()) Use(Nice(r.App)).Mic = true;
            if (Directory.GetFiles("/dev", "video*").Length > 0)
                foreach (var pid in Processes.All())
                    if (Processes.OpenFiles(pid).Any(f => f.StartsWith("/dev/video")) && Path.GetFileName(Processes.Program(pid)) is { } name && !Middlemen.Contains(name)) Use(Nice(name)).Camera = true;

            foreach (var gone in _since.Keys.Where(k => !found.ContainsKey(k)).ToList()) _since.Remove(gone);
            return found.Values.OrderBy(d => d.Since).ToList();
        }

        /// <summary>A name for people, the same one for the sound name and for the program name of an app.</summary>
        public static string Nice(string app)
        {
            var key = app.Trim().ToLowerInvariant();
            if (key.EndsWith(" input")) { app = app.Trim()[..^6]; key = key[..^6]; }
            return key switch
            {
                "chrome" or "google-chrome" => "Google Chrome",
                "firefox" or "firefox-bin" => "Firefox",
                "zoom" or "zoom voiceengine" or "zoom workplace" => "Zoom",
                "webrtc voiceengine" => "Voice call",
                "teams-for-linux" => "Microsoft Teams",
                _ => app.Length > 1 ? char.ToUpperInvariant(app[0]) + app[1..] : app
            };
        }
    }
}
