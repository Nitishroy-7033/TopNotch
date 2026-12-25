using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace TopNotch.Services
{
    public enum Control { Mic, Speaker, Awake, Wifi, Bluetooth }
    public enum Level { Volume, Brightness }

    /// <summary>The real switches of the PC. Tests use another one, so they never mute or disconnect anything.</summary>
    public interface ISystemControls
    {
        /// <summary>Null means this PC does not have it, or Windows does not allow the change.</summary>
        bool? Read(Control c);
        Task<bool> Write(Control c, bool on);
        int? Read(Level l);
        bool Write(Level l, int percent);
        void Lock();
        void ScreenOff(IntPtr window);
    }

    /// <summary>Last known state of every switch. Windows stays the source: a change made elsewhere shows here too.</summary>
    public class ControlService
    {
        private readonly ISystemControls _pc;
        private readonly Dictionary<Control, bool?> _on = new Dictionary<Control, bool?>();
        private readonly Dictionary<Level, int?> _levels = new Dictionary<Level, int?>();

        private readonly HashSet<Level> _writing = new HashSet<Level>();
        private bool _reading;
        private int _change;

        public ControlService(ISystemControls pc) { _pc = pc; }
        public event Action Changed;

        public bool? this[Control c] => _on.TryGetValue(c, out var on) ? on : null;
        public int? this[Level l] => _levels.TryGetValue(l, out var level) ? level : null;
        public bool MicMuted => this[Control.Mic] == false;

        /// <summary>
        /// The small notch shows only the microphone, so the rest is read while the notch is open.
        /// Drivers can be slow to answer, so reading never happens on the thread that draws.
        /// </summary>
        public async Task Poll(bool all)
        {
            if (_reading) return;
            _reading = true;
            try { await Read(all); }
            finally { _reading = false; }
        }

        private async Task Read(bool all)
        {
            var change = _change;
            var on = new Dictionary<Control, bool?>();
            var levels = new Dictionary<Level, int?>();
            await Task.Run(() =>
            {
                foreach (Control c in Enum.GetValues(typeof(Control))) if (all || c == Control.Mic) on[c] = Try(() => _pc.Read(c), null);
                if (all) foreach (Level l in Enum.GetValues(typeof(Level))) levels[l] = Try(() => _pc.Read(l), null);
            });
            if (change != _change) return; // the user changed something meanwhile, so this is old news
            var before = Signature();
            foreach (var x in on) _on[x.Key] = x.Value;
            foreach (var x in levels) _levels[x.Key] = x.Value;
            if (Signature() != before) Changed?.Invoke();
        }

        /// <summary>False when Windows did not make the change.</summary>
        public async Task<bool> Set(Control c, bool on)
        {
            _change++;
            bool done;
            try { done = await _pc.Write(c, on); }
            catch (Exception ex) { Log.Error("Controls", ex); done = false; }
            _change++;
            await Read(true);
            return done && this[c] == on;
        }

        /// <summary>A drag sends many values. While one is being written, only the newest waits.</summary>
        public async Task Set(Level l, int percent)
        {
            percent = Math.Max(0, Math.Min(100, percent));
            if (this[l] == null || this[l] == percent) return;
            _change++;
            _levels[l] = percent;
            Changed?.Invoke();
            if (!_writing.Add(l)) return;
            try
            {
                int written;
                do { written = this[l].Value; await Task.Run(() => Try(() => _pc.Write(l, written), false)); _change++; }
                while (this[l] is int newest && newest != written);
            }
            finally { _writing.Remove(l); }
        }

        public void Lock() => _pc.Lock();
        public void ScreenOff(IntPtr window) => _pc.ScreenOff(window);

        /// <summary>A device that is unplugged during the call throws. The other switches must still work.</summary>
        private static T Try<T>(Func<T> read, T otherwise)
        {
            try { return read(); }
            catch (Exception ex) { Log.Error("Controls", ex); return otherwise; }
        }
        private string Signature() => string.Join("|", _on.Select(x => x.Key + "" + x.Value).Concat(_levels.Select(x => x.Key + "" + x.Value)));
    }
}
