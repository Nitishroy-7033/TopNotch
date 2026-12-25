using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace TopNotch.Shell
{
    internal static class Native
    {
        public const int WmClipboardUpdate = 0x031D, WmMouseHWheel = 0x020E, WmMouseActivate = 0x0021, MaNoActivate = 3;
        private const int GwlExStyle = -20, ExToolWindow = 0x80, ExNoActivate = 0x08000000;

        [StructLayout(LayoutKind.Sequential)] public struct Point { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo { public int Size; public Rect Monitor, Work; public int Flags; }

        [DllImport("user32.dll")] public static extern bool GetCursorPos(out Point p);
        [DllImport("user32.dll")] public static extern bool AddClipboardFormatListener(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr h, out Rect r);
        [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr h, int flags);
        [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr m, ref MonitorInfo i);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int ht, uint flags);
        [DllImport("shell32.dll")] private static extern int SHQueryUserNotificationState(out int state);

        /// <summary>No taskbar button, not in Alt+Tab, and clicks do not take focus from the user's app.</summary>
        public static void MakeOverlay(IntPtr h) => SetWindowLong(h, GwlExStyle, GetWindowLong(h, GwlExStyle) | ExToolWindow | ExNoActivate);

        public static void KeepOnTop(IntPtr h) => SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);

        private delegate bool MonitorProc(IntPtr monitor, IntPtr dc, IntPtr rect, IntPtr data);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct NamedMonitorInfo { public int Size; public Rect Monitor, Work; public int Flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name; }
        [DllImport("user32.dll")] private static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorProc proc, IntPtr data);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")] private static extern bool GetNamedMonitorInfo(IntPtr m, ref NamedMonitorInfo i);

        /// <summary>Work is the area without the taskbar.</summary>
        public static List<(string Name, bool Main, Rect Area, Rect Work)> Screens()
        {
            var list = new List<(string, bool, Rect, Rect)>();
            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (m, dc, r, d) =>
            {
                var i = new NamedMonitorInfo { Size = Marshal.SizeOf(typeof(NamedMonitorInfo)) };
                if (GetNamedMonitorInfo(m, ref i)) list.Add((i.Name, (i.Flags & 1) != 0, i.Monitor, i.Work));
                return true;
            }, IntPtr.Zero);
            return list;
        }

        /// <summary>Moves without a change of size or focus. Uses real pixels, because screens can have different scaling.</summary>
        public static void MoveTo(IntPtr h, int x, int y) => SetWindowPos(h, IntPtr.Zero, x, y, 0, 0, 0x0001 | 0x0004 | 0x0010);
        public static (int Width, int Height) SizeOf(IntPtr h) => GetWindowRect(h, out var r) ? (r.Right - r.Left, r.Bottom - r.Top) : (0, 0);

        /// <summary>True for full-screen video, games and presentations on the notch's own monitor.</summary>
        public static bool FullScreenAppRunning(IntPtr notch)
        {
            if (SHQueryUserNotificationState(out var state) == 0 && (state == 3 || state == 4)) return true; // full-screen game, presentation
            var h = GetForegroundWindow();
            if (h == IntPtr.Zero || h == notch) return false;
            var name = new StringBuilder(64);
            GetClassName(h, name, name.Capacity);
            var c = name.ToString();
            if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "XamlExplorerHostIslandWindow" || c.StartsWith("Windows.UI.Core")) return false; // desktop, taskbar, task view, Start
            var monitor = MonitorFromWindow(h, 2);
            if (monitor != MonitorFromWindow(notch, 2)) return false;
            var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            if (!GetMonitorInfo(monitor, ref info) || !GetWindowRect(h, out var r)) return false;
            var covers = r.Left <= info.Monitor.Left && r.Top <= info.Monitor.Top && r.Right >= info.Monitor.Right && r.Bottom >= info.Monitor.Bottom;
            return covers && !IsZoomed(h); // a maximised window is not full screen
        }
    }
}
