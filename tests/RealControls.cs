using System;
using System.Linq;
using TopNotch.Services;

namespace TopNotch.Tests
{
    /// <summary>
    /// Tests.exe --real: changes the real switches of this PC for a moment and puts them back.
    /// Never turns off Wi-Fi or Bluetooth, and does not touch the microphone while an app uses it.
    /// </summary>
    public static class RealControls
    {
        private static int _failures;

        public static int Run()
        {
            var pc = new WindowsControls();
            pc.Read(Control.Wifi);
            System.Threading.Thread.Sleep(2000);
            var calls = new CallService(); calls.Poll();
            var inUse = calls.Active.Any();
            if (inUse) Console.WriteLine("skip  microphone: an app is using it or the camera");
            foreach (var c in new[] { Control.Mic, Control.Speaker, Control.Awake })
                if (pc.Read(c) is bool was && !(inUse && c == Control.Mic))
                {
                    try { Report(c + " changes", pc.Write(c, !was).Result && pc.Read(c) == !was); }
                    finally { pc.Write(c, was).Wait(); }
                    Report(c + " is back", pc.Read(c) == was);
                }
            foreach (var l in new[] { Level.Volume, Level.Brightness })
                if (pc.Read(l) is int was)
                {
                    var other = was >= 50 ? was - 10 : was + 10;
                    try { Report(l + " changes", pc.Write(l, other) && Reaches(pc, l, other)); }
                    finally { pc.Write(l, was); }
                    Report(l + " is back", Reaches(pc, l, was));
                }
            // Asking for the state it already has proves that Windows allows the change, without cutting the connection.
            foreach (var c in new[] { Control.Wifi, Control.Bluetooth }) if (pc.Read(c) == true) Report(c + " may be changed", pc.Write(c, true).Result);
            return _failures;
        }

        /// <summary>The screen needs a moment to report its new brightness.</summary>
        private static bool Reaches(WindowsControls pc, Level l, int wanted)
        {
            for (var i = 0; i < 20; i++) { if (Math.Abs(pc.Read(l).Value - wanted) <= 1) return true; System.Threading.Thread.Sleep(50); }
            return false;
        }
        private static void Report(string what, bool ok) { if (!ok) _failures++; Console.WriteLine((ok ? "pass  " : "FAIL  ") + what); }
    }
}
