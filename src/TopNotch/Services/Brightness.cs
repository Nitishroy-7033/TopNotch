using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace TopNotch.Services
{
    /// <summary>Brightness of the built-in screen. Asks the display driver directly, because WMI can hang for a minute.</summary>
    internal static class Brightness
    {
        private const uint QueryLevels = 0x230494, Query = 0x230498, Set = 0x23049C;
        private const byte OnBattery = 2, OnBoth = 3;
        private static byte[] _levels;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFile(string name, uint access, FileShare share, IntPtr security, FileMode mode, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DeviceIoControl(SafeFileHandle device, uint code, byte[] input, int inputSize, byte[] output, int outputSize, out int returned, IntPtr overlapped);

        /// <summary>Null when the screen cannot be controlled, such as an external monitor.</summary>
        public static int? Level
        {
            get
            {
                if (Levels().Length == 0) return null;
                var now = new byte[3]; // which one is in use, level when plugged in, level on battery
                return Ask(Query, null, now) < 3 ? (int?)null : now[0] == OnBattery ? now[2] : now[1];
            }
        }

        public static bool SetLevel(int percent)
        {
            var levels = Levels();
            if (levels.Length == 0) return false;
            var level = levels.OrderBy(l => Math.Abs(l - percent)).First();
            return Ask(Set, new[] { OnBoth, level, level }, null) >= 0;
        }

        private static byte[] Levels()
        {
            if (_levels != null) return _levels;
            var found = new byte[256];
            var count = Ask(QueryLevels, null, found);
            return _levels = found.Take(Math.Max(0, count)).ToArray();
        }

        /// <summary>Number of bytes in the answer, or -1.</summary>
        private static int Ask(uint code, byte[] input, byte[] output)
        {
            using (var screen = CreateFile(@"\\.\LCD", 0xC0000000, FileShare.ReadWrite, IntPtr.Zero, FileMode.Open, 0, IntPtr.Zero))
                return !screen.IsInvalid && DeviceIoControl(screen, code, input, input?.Length ?? 0, output, output?.Length ?? 0, out var n, IntPtr.Zero) ? n : -1;
        }
    }
}
