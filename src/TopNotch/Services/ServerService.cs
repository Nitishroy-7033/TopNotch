using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace TopNotch.Services
{
    public class DevServer
    {
        public int Pid;
        public DateTime Started;
        public string Name, Program;
        public List<int> Ports = new List<int>();
        public bool CanStop;
        public string Url => "http://localhost:" + Ports[0];
    }

    /// <summary>Finds programs that listen on a local port and look like development servers.</summary>
    public class ServerService
    {
        /// <summary>Windows hands out higher ports by itself, for internal use by apps.</summary>
        private const int FirstAutomaticPort = 49152;
        private static readonly HashSet<string> DevPrograms = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "node", "python", "pythonw", "java", "javaw", "dotnet", "ruby", "php", "deno", "bun", "go", "nginx", "httpd", "iisexpress", "com.docker.backend" };
        private readonly Dictionary<string, DevServer> _known = new Dictionary<string, DevServer>();
        private bool _busy;

        public IReadOnlyList<DevServer> Servers { get; private set; } = new List<DevServer>();
        public event Action Changed;

        public async void Poll()
        {
            if (_busy) return;
            _busy = true;
            try { Servers = await Task.Run(() => Read()); }
            catch (Exception ex) { Log.Error("Servers", ex); }
            finally { _busy = false; }
            Changed?.Invoke();
        }

        public List<DevServer> Read()
        {
            var list = new List<DevServer>();
            var keys = new HashSet<string>();
            foreach (var group in Listeners().Where(l => l.Port < FirstAutomaticPort).GroupBy(l => l.Pid))
            {
                try
                {
                    using (var p = Process.GetProcessById(group.Key))
                    {
                        if (!DevPrograms.Contains(p.ProcessName) && !IsBuildOutput(p)) continue;
                        var key = p.Id + "|" + p.StartTime.Ticks;
                        keys.Add(key);
                        if (!_known.TryGetValue(key, out var known))
                        {
                            var docker = p.ProcessName.StartsWith("com.docker", StringComparison.OrdinalIgnoreCase);
                            var name = docker ? "Docker containers" : DevPrograms.Contains(p.ProcessName) ? NameFrom(CommandLine(p.Id)) ?? p.ProcessName : p.ProcessName;
                            _known[key] = known = new DevServer { Pid = p.Id, Started = p.StartTime, Name = name, Program = docker ? "Docker" : p.ProcessName, CanStop = !docker };
                        }
                        // A new object each time: the list on screen must not change under the UI.
                        list.Add(new DevServer { Pid = known.Pid, Started = known.Started, Name = known.Name, Program = known.Program, CanStop = known.CanStop, Ports = group.Select(l => l.Port).Distinct().OrderBy(x => x).ToList() });
                    }
                }
                catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is System.ComponentModel.Win32Exception) { } // closed just now, or not the user's program
            }
            foreach (var gone in _known.Keys.Where(k => !keys.Contains(k)).ToList()) _known.Remove(gone);
            return list.OrderBy(s => s.Ports[0]).ToList();
        }

        public void Open(DevServer s) => Process.Start(s.Url);

        /// <summary>Ends the program. The start time check makes sure it is still the same one.</summary>
        public bool Stop(DevServer s)
        {
            if (!s.CanStop) return false;
            try
            {
                using (var p = Process.GetProcessById(s.Pid))
                {
                    if (p.StartTime != s.Started) return false;
                    p.Kill();
                    return true;
                }
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is System.ComponentModel.Win32Exception) { return false; }
        }

        private static bool IsBuildOutput(Process p) => p.MainModule.FileName is var f && (f.IndexOf(@"\bin\Debug\", StringComparison.OrdinalIgnoreCase) >= 0 || f.IndexOf(@"\bin\Release\", StringComparison.OrdinalIgnoreCase) >= 0 || f.IndexOf(@"\target\debug\", StringComparison.OrdinalIgnoreCase) >= 0);

        /// <summary>Asks the process directly. The usual way, WMI, can hang for minutes on a busy PC.</summary>
        public static string CommandLine(int pid)
        {
            var process = OpenProcess(LimitedInformation, false, pid);
            if (process == IntPtr.Zero) return null;
            var buffer = IntPtr.Zero;
            try
            {
                NtQueryInformationProcess(process, CommandLineInformation, IntPtr.Zero, 0, out var size);
                if (size <= 0 || size > 1 << 20) return null;
                buffer = Marshal.AllocHGlobal(size);
                if (NtQueryInformationProcess(process, CommandLineInformation, buffer, size, out _) != 0) return null;
                // The answer is a length in bytes, then a pointer to the text.
                return Marshal.PtrToStringUni(Marshal.ReadIntPtr(buffer, IntPtr.Size), (ushort)Marshal.ReadInt16(buffer) / 2);
            }
            finally { Marshal.FreeHGlobal(buffer); CloseHandle(process); }
        }

        private const int LimitedInformation = 0x1000, CommandLineInformation = 60;
        [DllImport("kernel32.dll")] private static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr h);
        [DllImport("ntdll.dll")] private static extern int NtQueryInformationProcess(IntPtr process, int kind, IntPtr buffer, int size, out int needed);

        /// <summary>A short name for people. The full command is never shown because it can hold passwords.</summary>
        public static string NameFrom(string command)
        {
            if (string.IsNullOrEmpty(command)) return null;
            var m = Regex.Match(command, @"([^\\/:""]+)[\\/]node_modules[\\/]", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value;
            m = Regex.Match(command, @"\s-m\s+([\w.]+)");
            if (m.Success) return m.Groups[1].Value;
            m = Regex.Match(command, @"([^\\/:""\s]+)[\\/]([^\\/:""\s]+\.(?:py|js|mjs|cjs|ts|jar|dll|rb|php))\b", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value + "/" + m.Groups[2].Value;
            m = Regex.Match(command, @"\s([\w.-]+\.(?:py|js|mjs|cjs|ts|jar|dll|rb|php))\b", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : null;
        }

        // ---- open ports, from Windows ----

        [DllImport("iphlpapi.dll")] private static extern int GetExtendedTcpTable(IntPtr table, ref int size, bool sort, int family, int tableClass, int reserved);
        private const int ListenersWithPid = 3;

        private static IEnumerable<(int Port, int Pid)> Listeners()
        {
            // family, row size, place of port, place of process id
            foreach (var (family, row, port, pid) in new[] { (2, 24, 8, 20), (23, 56, 20, 52) })
            {
                var size = 0;
                GetExtendedTcpTable(IntPtr.Zero, ref size, false, family, ListenersWithPid, 0);
                size += 4096; // the list can grow between the two calls
                var buffer = Marshal.AllocHGlobal(size);
                var found = new List<(int, int)>();
                try
                {
                    if (GetExtendedTcpTable(buffer, ref size, false, family, ListenersWithPid, 0) != 0) continue;
                    for (var i = 0; i < Marshal.ReadInt32(buffer); i++)
                    {
                        var at = 4 + i * row;
                        found.Add((Marshal.ReadByte(buffer, at + port) << 8 | Marshal.ReadByte(buffer, at + port + 1), Marshal.ReadInt32(buffer, at + pid)));
                    }
                }
                finally { Marshal.FreeHGlobal(buffer); }
                foreach (var f in found) yield return f;
            }
        }
    }
}
