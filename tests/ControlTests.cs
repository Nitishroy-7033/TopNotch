using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TopNotch.Services;

namespace TopNotch.Tests
{
    /// <summary>Stands in for the PC, so tests never mute, disconnect or lock anything.</summary>
    public class SamplePc : ISystemControls
    {
        public readonly Dictionary<Control, bool?> On = new Dictionary<Control, bool?>
            { [Control.Mic] = true, [Control.Speaker] = true, [Control.Awake] = false, [Control.Wifi] = true, [Control.Bluetooth] = true };
        public int? Volume = 64, Light = 60;
        public bool Refuses, Throws;
        public int Reads, Delay;

        public bool? Read(Control c) { Reads++; System.Threading.Thread.Sleep(Delay); if (Throws && c == Control.Speaker) throw new InvalidOperationException(); return On[c]; }
        public Task<bool> Write(Control c, bool on) { if (Refuses) return Task.FromResult(false); On[c] = on; return Task.FromResult(true); }
        public int? Read(Level l) => l == Level.Volume ? Volume : Light;
        public bool Write(Level l, int percent) { if (l == Level.Volume) Volume = percent; else Light = percent; return true; }
        public void Lock() { }
        public void ScreenOff(IntPtr window) { }
    }

    public static class ControlTests
    {
        [Test] public static void Controls_switch_and_report()
        {
            var pc = new SamplePc(); var c = new ControlService(pc); var changes = 0; c.Changed += () => changes++;
            c.Poll(true).Wait(); c.Poll(true).Wait(); Check.Equal(1, changes, "changes"); Check.True(!c.MicMuted, "mic is on");
            Check.True(c.Set(Control.Mic, false).Result && c.MicMuted, "mute");
            pc.On[Control.Mic] = true; c.Poll(false).Wait(); Check.True(!c.MicMuted, "a change made in Windows shows here");
        }
        [Test] public static void Controls_never_claim_a_change_that_failed()
        {
            var pc = new SamplePc { Refuses = true }; var c = new ControlService(pc); c.Poll(true).Wait();
            Check.True(!c.Set(Control.Speaker, false).Result, "result"); Check.Equal(true, c[Control.Speaker].Value);
        }
        [Test] public static void Controls_one_broken_device_leaves_the_others()
        {
            var pc = new SamplePc { Throws = true }; pc.On[Control.Bluetooth] = null; var c = new ControlService(pc); c.Poll(true).Wait();
            Check.True(c[Control.Speaker] == null && c[Control.Bluetooth] == null && c[Control.Wifi] == true && !c.MicMuted, "states");
        }
        [Test] public static void Controls_small_notch_reads_only_the_microphone()
        {
            var pc = new SamplePc(); new ControlService(pc).Poll(false).Wait(); Check.Equal(1, pc.Reads);
        }
        [Test] public static void Levels_stay_between_0_and_100()
        {
            var pc = new SamplePc { Light = null }; var c = new ControlService(pc); c.Poll(true).Wait();
            c.Set(Level.Volume, 140).Wait(); Check.Equal(100, pc.Volume.Value); c.Set(Level.Brightness, 50).Wait(); Check.True(pc.Light == null, "no screen to control");
        }
        [Test] public static void Slow_devices_do_not_block_and_old_answers_are_dropped()
        {
            var pc = new SamplePc(); var c = new ControlService(pc); c.Poll(true).Wait();
            pc.Delay = 300; var t = System.Diagnostics.Stopwatch.StartNew(); var poll = c.Poll(false);
            Check.True(t.ElapsedMilliseconds < 150, "poll returned after " + t.ElapsedMilliseconds + " ms");
            var set = c.Set(Level.Volume, 10); System.Threading.Tasks.Task.WaitAll(poll, set);
            Check.Equal(10, c[Level.Volume].Value); Check.Equal(10, pc.Volume.Value);
        }
        /// <summary>Reads the real PC. Changes nothing.</summary>
        [Test] public static void Real_devices_can_be_read()
        {
            var pc = new WindowsControls(); pc.Read(Control.Wifi); System.Threading.Thread.Sleep(1500);
            foreach (Control x in Enum.GetValues(typeof(Control))) Time(x.ToString(), () => pc.Read(x)?.ToString());
            foreach (Level x in Enum.GetValues(typeof(Level))) Time(x.ToString(), () => pc.Read(x)?.ToString());
        }
        private static void Time(string name, Func<string> read)
        {
            var t = System.Diagnostics.Stopwatch.StartNew(); var value = read();
            Console.WriteLine($"      {name} = {value ?? "not available"}, {t.ElapsedMilliseconds} ms");
        }
    }
}
