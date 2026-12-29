using Tmds.DBus.Protocol;

namespace TopNotch.Services
{
    /// <summary>The real switches of the computer. Reads run on a background thread, so they may wait for an answer.</summary>
    public class LinuxControls : ISystemControls
    {
        private const string Network = "org.freedesktop.NetworkManager", Bluez = "org.bluez", Adapter = "org.bluez.Adapter1",
            Rfkill = "org.gnome.SettingsDaemon.Rfkill", Sessions = "org.gnome.SessionManager", Login = "org.freedesktop.login1";
        private uint? _awake;

        public bool? Read(Control c) => c switch
        {
            Control.Mic => Audio.MicOn,
            Control.Speaker => Audio.SpeakerOn,
            Control.Awake => _awake != null,
            Control.Wifi => Quietly(ReadWifi),
            _ => Quietly(async () => await FindAdapter() is { } a ? a.On : null)
        };

        public async Task<bool> Write(Control c, bool on)
        {
            switch (c)
            {
                case Control.Mic: return await Task.Run(() => Audio.SetMic(on));
                case Control.Speaker: return await Task.Run(() => Audio.SetSpeaker(on));
                case Control.Awake: return await KeepAwake(on);
                case Control.Wifi:
                    await Bus.System.Set(Network, "/org/freedesktop/NetworkManager", Network, "WirelessEnabled", VariantValue.Bool(on));
                    await Task.Delay(300);
                    return true;
                default:
                    if (on)
                    {
                        // GNOME switches Bluetooth off by blocking the radio, so take that block away first.
                        try { await Bus.Session.Set(Rfkill, "/org/gnome/SettingsDaemon/Rfkill", Rfkill, "BluetoothAirplaneMode", VariantValue.Bool(false)); await Task.Delay(700); }
                        catch (Exception ex) when (ex is DBusExceptionBase or TimeoutException) { } // not GNOME
                    }
                    if (await FindAdapter() is not { } a) return false;
                    if (a.On != on) await Bus.System.Set(Bluez, a.Path, Adapter, "Powered", VariantValue.Bool(on));
                    return true;
            }
        }

        private static async Task<bool?> ReadWifi()
        {
            var d = await Bus.System.GetAll(Network, "/org/freedesktop/NetworkManager", Network);
            if (!d["WirelessHardwareEnabled"].GetBool()) return null; // a switch on the case is off
            foreach (var path in d["Devices"].GetArray<ObjectPath>())
                if ((await Bus.System.Get(Network, path.ToString(), Network + ".Device", "DeviceType")).GetUInt32() == 2) return d["WirelessEnabled"].GetBool();
            return null;
        }

        private sealed record BluetoothAdapter(string Path, bool On);

        private static Task<BluetoothAdapter> FindAdapter() => Bus.System.Ask(Bluez, "/", "org.freedesktop.DBus.ObjectManager", "GetManagedObjects", (Message m, object _) =>
        {
            BluetoothAdapter found = null;
            var r = m.GetBodyReader();
            var objects = r.ReadDictionaryStart();
            while (r.HasNext(objects))
            {
                var path = r.ReadObjectPathAsString();
                var faces = r.ReadDictionaryStart();
                while (r.HasNext(faces))
                {
                    var face = r.ReadString();
                    var properties = r.ReadDictionaryOfStringToVariantValue();
                    if (face == Adapter && found == null) found = new BluetoothAdapter(path, properties["Powered"].GetBool());
                }
            }
            return found;
        });

        /// <summary>Stops automatic sleep. It ends with the app, and the screen may still turn off.</summary>
        private async Task<bool> KeepAwake(bool on)
        {
            if (on == (_awake != null)) return true;
            if (!on)
            {
                await Bus.Session.Call(Sessions, "/org/gnome/SessionManager", Sessions, "Uninhibit", "u", (ref MessageWriter w) => w.WriteUInt32(_awake.Value));
                _awake = null;
                return true;
            }
            _awake = await Bus.Session.Ask(Sessions, "/org/gnome/SessionManager", Sessions, "Inhibit", (Message m, object _) => m.GetBodyReader().ReadUInt32(), "susu",
                (ref MessageWriter w) => { w.WriteString("topnotch"); w.WriteUInt32(0); w.WriteString("Keep awake is on in TopNotch"); w.WriteUInt32(4); }); // 4: no sleep
            return true;
        }

        public int? Read(Level l) => l == Level.Volume ? Audio.Volume : Screen() is { } s ? (int)Math.Round(100.0 * s.Now / s.Max) : null;

        public bool Write(Level l, int percent)
        {
            if (l == Level.Volume) return Audio.SetVolume(percent);
            if (Screen() is not { } s) return false;
            var value = (uint)Math.Max(1, Math.Round(s.Max * Math.Max(1, percent) / 100.0)); // 0 can turn the screen black
            Bus.System.Call(Login, "/org/freedesktop/login1/session/auto", Login + ".Session", "SetBrightness", "ssu",
                (ref MessageWriter w) => { w.WriteString("backlight"); w.WriteString(s.Name); w.WriteUInt32(value); }).GetAwaiter().GetResult();
            return true;
        }

        /// <summary>Only built-in screens have this. Null on most desktop computers.</summary>
        private static (string Name, int Now, int Max)? Screen()
        {
            const string root = "/sys/class/backlight";
            if (!Directory.Exists(root)) return null;
            foreach (var d in Directory.GetDirectories(root))
                if (int.TryParse(File.ReadAllText(d + "/brightness"), out var now) && int.TryParse(File.ReadAllText(d + "/max_brightness"), out var max) && max > 0) return (Path.GetFileName(d), now, max);
            return null;
        }

        public async void Lock()
        {
            try { await Bus.Session.Call("org.gnome.ScreenSaver", "/org/gnome/ScreenSaver", "org.gnome.ScreenSaver", "Lock"); }
            catch (Exception ex) { Log.Error("Lock", ex); Run.Start("loginctl", "lock-session"); }
        }

        /// <summary>GNOME's own blank screen. The next key or mouse move turns the screen on again.</summary>
        public async void ScreenOff(IntPtr window)
        {
            try { await Bus.Session.Call("org.gnome.ScreenSaver", "/org/gnome/ScreenSaver", "org.gnome.ScreenSaver", "SetActive", "b", (ref MessageWriter w) => w.WriteBool(true)); }
            catch (Exception ex) { Log.Error("Screen off", ex); }
        }

        /// <summary>A missing service means that this computer does not have the device.</summary>
        private static bool? Quietly(Func<Task<bool?>> read)
        {
            try { return read().GetAwaiter().GetResult(); }
            catch (Exception ex) when (ex is DBusExceptionBase or TimeoutException or KeyNotFoundException or IOException) { return null; }
        }
    }
}
