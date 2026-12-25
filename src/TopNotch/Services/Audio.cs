using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TopNotch.Services
{
    /// <summary>Mute and volume of the Windows sound devices.</summary>
    internal static class Audio
    {
        private const int Render = 0, Capture = 1, Active = 1, Multimedia = 1, AllContexts = 23;
        private static Guid _noContext = Guid.Empty;

        /// <summary>True when at least one microphone can hear. Null when there is none.</summary>
        public static bool? MicOn
        {
            get
            {
                bool? on = null;
                Each(Capture, v => { v.GetMute(out var muted); on = on == true || !muted; });
                return on;
            }
        }

        /// <summary>All microphones, because a call app may use another one than the Windows default.</summary>
        public static void SetMic(bool on) => Each(Capture, v => v.SetMute(!on, ref _noContext));

        public static bool? SpeakerOn { get { bool? on = null; Speaker(v => { v.GetMute(out var muted); on = !muted; }); return on; } }
        public static void SetSpeaker(bool on) => Speaker(v => v.SetMute(!on, ref _noContext));
        public static int? Volume { get { int? level = null; Speaker(v => { v.GetMasterVolumeLevelScalar(out var x); level = (int)Math.Round(x * 100); }); return level; } }
        public static void SetVolume(int percent) => Speaker(v => v.SetMasterVolumeLevelScalar(percent / 100f, ref _noContext));

        private static void Speaker(Action<IAudioEndpointVolume> use)
        {
            var all = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            try { if (all.GetDefaultAudioEndpoint(Render, Multimedia, out var device) == 0) Use(device, use); } // fails when no speaker is connected
            finally { Marshal.ReleaseComObject(all); }
        }

        private static void Each(int flow, Action<IAudioEndpointVolume> use)
        {
            var all = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            try
            {
                Marshal.ThrowExceptionForHR(all.EnumAudioEndpoints(flow, Active, out var list));
                try
                {
                    list.GetCount(out var count);
                    for (uint i = 0; i < count; i++) { list.Item(i, out var device); Use(device, use); }
                }
                finally { Marshal.ReleaseComObject(list); }
            }
            finally { Marshal.ReleaseComObject(all); }
        }

        private static void Use(IMMDevice device, Action<IAudioEndpointVolume> use)
        {
            object volume = null;
            try
            {
                var id = typeof(IAudioEndpointVolume).GUID;
                device.Activate(ref id, AllContexts, IntPtr.Zero, out volume);
                use((IAudioEndpointVolume)volume);
            }
            finally { if (volume != null) Marshal.ReleaseComObject(volume); Marshal.ReleaseComObject(device); }
        }

        // The order of the methods is the Windows contract. Unused ones hold their place.
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] private class MMDeviceEnumerator { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int flow, int states, out IMMDeviceCollection devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
        }

        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection { void GetCount(out uint count); void Item(uint index, out IMMDevice device); }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice { void Activate(ref Guid id, int context, IntPtr options, [MarshalAs(UnmanagedType.IUnknown)] out object found); }

        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            void RegisterControlChangeNotify(IntPtr n);
            void UnregisterControlChangeNotify(IntPtr n);
            void GetChannelCount(out uint n);
            void SetMasterVolumeLevel(float db, ref Guid context);
            void SetMasterVolumeLevelScalar(float level, ref Guid context);
            void GetMasterVolumeLevel(out float db);
            void GetMasterVolumeLevelScalar(out float level);
            void SetChannelVolumeLevel(uint channel, float db, ref Guid context);
            void SetChannelVolumeLevelScalar(uint channel, float level, ref Guid context);
            void GetChannelVolumeLevel(uint channel, out float db);
            void GetChannelVolumeLevelScalar(uint channel, out float level);
            void SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid context);
            void GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        }
    }
}
