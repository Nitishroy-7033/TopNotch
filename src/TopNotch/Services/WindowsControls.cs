using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Windows.Devices.Radios;

namespace TopNotch.Services
{
    public class WindowsControls : ISystemControls
    {
        private const uint Continuous = 0x80000000, SystemRequired = 1;
        private bool _awake;
        private List<Radio> _radios = new List<Radio>();
        private bool _loading;

        [DllImport("kernel32.dll")] private static extern uint SetThreadExecutionState(uint flags);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool LockWorkStation();
        [DllImport("user32.dll")] private static extern IntPtr DefWindowProc(IntPtr h, int msg, IntPtr w, IntPtr l);

        public bool? Read(Control c)
        {
            switch (c)
            {
                case Control.Mic: return Audio.MicOn;
                case Control.Speaker: return Audio.SpeakerOn;
                case Control.Awake: return _awake;
                default:
                    LoadRadios();
                    var radio = Find(c);
                    if (radio == null) return null;
                    var state = radio.State;
                    return state == RadioState.On ? true : state == RadioState.Off ? false : (bool?)null; // blocked by a hardware switch
            }
        }

        public async Task<bool> Write(Control c, bool on)
        {
            switch (c)
            {
                case Control.Mic: Audio.SetMic(on); return true;
                case Control.Speaker: Audio.SetSpeaker(on); return true;
                case Control.Awake:
                    // Belongs to this thread and ends with the app. The screen may still turn off.
                    if (SetThreadExecutionState(on ? Continuous | SystemRequired : Continuous) == 0) return false;
                    _awake = on;
                    return true;
                default:
                    var radio = Find(c);
                    if (radio == null || await MediaService.Await(Radio.RequestAccessAsync()) != RadioAccessStatus.Allowed) return false;
                    return await MediaService.Await(radio.SetStateAsync(on ? RadioState.On : RadioState.Off)) == RadioAccessStatus.Allowed;
            }
        }

        public int? Read(Level l) => l == Level.Volume ? Audio.Volume : Brightness.Level;
        public bool Write(Level l, int percent)
        {
            if (l == Level.Brightness) return Brightness.SetLevel(percent);
            Audio.SetVolume(percent);
            return true;
        }

        public void Lock() { if (!LockWorkStation()) Log.Error("Lock", new System.ComponentModel.Win32Exception()); }
        /// <summary>The same message Windows uses itself. The next key or mouse move turns the screen on again.</summary>
        public void ScreenOff(IntPtr window) => DefWindowProc(window, 0x0112, new IntPtr(0xF170), new IntPtr(2));

        private Radio Find(Control c) => _radios.FirstOrDefault(r => r.Kind == (c == Control.Wifi ? RadioKind.WiFi : RadioKind.Bluetooth));

        /// <summary>Fills the list in the background, so the switches appear at the next poll. An adapter can also be plugged in later.</summary>
        private async void LoadRadios()
        {
            if (_loading) return;
            _loading = true;
            try { _radios = (await MediaService.Await(Radio.GetRadiosAsync())).ToList(); }
            catch (Exception ex) { Log.Error("Radios", ex); }
            finally { _loading = false; }
        }
    }
}
