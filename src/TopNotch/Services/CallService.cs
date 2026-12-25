using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;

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

    /// <summary>
    /// Windows records which app uses the microphone and camera. It is the same source as the
    /// microphone icon in the taskbar. A stop time of 0 means "in use now".
    /// </summary>
    public class CallService
    {
        private const string Store = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\";
        private static readonly string[] CallApps = { "teams", "zoom", "webex", "slack", "skype", "discord", "whatsapp", "meet", "telegram" };
        private static readonly Dictionary<string, string> NameCache = new Dictionary<string, string>();
        private HashSet<string> _known;

        public IReadOnlyList<DeviceUse> Active { get; private set; } = new List<DeviceUse>();
        public event Action Changed;
        public event Action<DeviceUse> Started;

        public void Poll()
        {
            List<DeviceUse> now;
            try { now = Read(); }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is IOException) { Log.Error("Calls", ex); return; }
            Apply(now);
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

        private static List<DeviceUse> Read()
        {
            var found = new Dictionary<string, DeviceUse>();
            foreach (var device in new[] { "microphone", "webcam" })
                foreach (var sub in new[] { "", @"\NonPackaged" })
                    using (var root = Registry.CurrentUser.OpenSubKey(Store + device + sub))
                    {
                        if (root == null) continue;
                        foreach (var name in root.GetSubKeyNames())
                        {
                            if (name == "NonPackaged") continue;
                            using (var k = root.OpenSubKey(name))
                            {
                                if (!(k?.GetValue("LastUsedTimeStart") is long start) || start <= 0 || !(k.GetValue("LastUsedTimeStop") is long stop) || stop != 0) continue;
                                var isPath = sub.Length > 0;
                                // An app that crashed can leave the record open for ever.
                                if (isPath && !IsRunning(name)) continue;
                                if (!found.TryGetValue(name, out var use))
                                {
                                    var app = FriendlyName(name, isPath);
                                    found[name] = use = new DeviceUse { Id = name, App = app, Since = DateTime.FromFileTimeUtc(start).ToLocalTime(), IsCallApp = CallApps.Any(c => app.ToLowerInvariant().Contains(c)) };
                                }
                                if (device == "microphone") use.Mic = true; else use.Camera = true;
                            }
                        }
                    }
            return found.Values.OrderBy(d => d.Since).ToList();
        }

        private static bool IsRunning(string key)
        {
            var processes = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(key.Replace('#', '\\')));
            foreach (var p in processes) p.Dispose();
            return processes.Length > 0;
        }

        /// <summary>Desktop apps are stored as a path with # for \. Store apps are stored as Name_publisherId.</summary>
        public static string FriendlyName(string key, bool isPath)
        {
            if (NameCache.TryGetValue(key, out var name)) return name;
            if (isPath)
            {
                var path = key.Replace('#', '\\');
                name = Path.GetFileNameWithoutExtension(path);
                try { var d = FileVersionInfo.GetVersionInfo(path).FileDescription; if (!string.IsNullOrWhiteSpace(d)) name = d.Trim(); }
                catch (Exception ex) when (ex is FileNotFoundException || ex is ArgumentException) { }
            }
            else
            {
                name = key.Split('_')[0];
                if (name.IndexOf("Teams", StringComparison.OrdinalIgnoreCase) >= 0) name = "Microsoft Teams";
                else name = name.Split('.').Last();
            }
            return NameCache[key] = name;
        }
    }
}
