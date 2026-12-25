using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using TopNotch.Services.Ai;

namespace TopNotch.Shell
{
    /// <summary>Brings the window of an AI session to the front.</summary>
    public static class SessionWindow
    {
        private static readonly HashSet<string> Hosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "Code", "Code - Insiders", "Cursor", "Windsurf", "WindowsTerminal", "conhost", "cmd", "powershell", "pwsh", "idea64", "pycharm64", "webstorm64", "rider64", "devenv", "wezterm-gui", "alacritty", "mintty", "Codex" };

        /// <summary>False when no window was found.</summary>
        public static bool Show(AiSession s)
        {
            if (s.Link != null)
            {
                // The Claude app opens the exact chat. This link is not documented, so fall back if it fails.
                try { Process.Start(s.Link); return true; }
                catch (System.ComponentModel.Win32Exception) { }
            }
            var window = s.Pid > 0 ? OwnerWindow(s.Pid) : IntPtr.Zero;
            if (window == IntPtr.Zero) window = WindowNaming(s.Project);
            if (window == IntPtr.Zero) return false;
            if (IsIconic(window)) ShowWindow(window, 9);
            return SetForegroundWindow(window);
        }

        /// <summary>A tool has no window itself. Its terminal or editor is one of its parents.</summary>
        private static IntPtr OwnerWindow(int pid)
        {
            var parents = Parents();
            for (var step = 0; step < 10 && pid > 4; step++)
            {
                try
                {
                    using (var p = Process.GetProcessById(pid))
                    {
                        if (p.ProcessName.Equals("explorer", StringComparison.OrdinalIgnoreCase)) return IntPtr.Zero;
                        if (p.MainWindowHandle != IntPtr.Zero) return p.MainWindowHandle;
                    }
                }
                catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException) { return IntPtr.Zero; }
                if (!parents.TryGetValue(pid, out pid)) break;
            }
            return IntPtr.Zero;
        }

        /// <summary>Editors and terminals normally show the project name in the title.</summary>
        private static IntPtr WindowNaming(string project)
        {
            var found = IntPtr.Zero;
            if (string.IsNullOrEmpty(project) || project.Length < 3) return found;
            EnumWindows((h, l) =>
            {
                if (!IsWindowVisible(h)) return true;
                var title = new StringBuilder(300);
                GetWindowText(h, title, title.Capacity);
                if (title.ToString().IndexOf(project, StringComparison.OrdinalIgnoreCase) < 0) return true;
                GetWindowThreadProcessId(h, out var pid);
                try { using (var p = Process.GetProcessById(pid)) if (Hosts.Contains(p.ProcessName)) { found = h; return false; } }
                catch (ArgumentException) { }
                return true;
            }, IntPtr.Zero);
            return found;
        }

        private static Dictionary<int, int> Parents()
        {
            var map = new Dictionary<int, int>();
            var snap = CreateToolhelp32Snapshot(2, 0);
            if (snap == new IntPtr(-1)) return map;
            var e = new ProcessEntry { Size = Marshal.SizeOf(typeof(ProcessEntry)) };
            for (var ok = Process32FirstW(snap, ref e); ok; ok = Process32NextW(snap, ref e)) map[e.Pid] = e.Parent;
            CloseHandle(snap);
            return map;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct ProcessEntry
        {
            public int Size, Usage, Pid;
            public IntPtr Heap;
            public int Module, Threads, Parent, Priority, Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Exe;
        }
        private delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("kernel32.dll")] private static extern IntPtr CreateToolhelp32Snapshot(int flags, int pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern bool Process32FirstW(IntPtr h, ref ProcessEntry e);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern bool Process32NextW(IntPtr h, ref ProcessEntry e);
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr h);
        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc p, IntPtr l);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] private static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);
    }
}
