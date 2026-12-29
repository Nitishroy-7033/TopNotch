namespace TopNotch.Services
{
    /// <summary>Reads /proc, where Linux shows every process as a folder.</summary>
    public static class Processes
    {
        public static IEnumerable<int> All() => Directory.EnumerateDirectories("/proc").Select(d => int.TryParse(Path.GetFileName(d), out var pid) ? pid : 0).Where(p => p > 0);

        /// <summary>The program file, or null for processes of other users.</summary>
        public static string Program(int pid) => Try(() => File.ResolveLinkTarget($"/proc/{pid}/exe", false)?.FullName.Replace(" (deleted)", ""));
        /// <summary>The words of the command line. Never show it whole, because it can hold passwords.</summary>
        public static string[] Command(int pid) => Try(() => File.ReadAllText($"/proc/{pid}/cmdline").Split('\0', StringSplitOptions.RemoveEmptyEntries)) ?? [];

        public static int Parent(int pid) => Stat(pid) is { } s ? int.Parse(s[1]) : 0;
        /// <summary>Start time in clock ticks since boot. Together with the id it names one process for ever.</summary>
        public static long Started(int pid) => Stat(pid) is { } s ? long.Parse(s[19]) : 0;

        /// <summary>The clock time of the start. Process.StartTime of .NET is wrong after the computer has slept.</summary>
        public static DateTime? StartedUtc(int pid)
        {
            var ticks = Started(pid);
            if (ticks == 0) return null;
            var boot = File.ReadLines("/proc/stat").First(l => l.StartsWith("btime ")).Split(' ')[1];
            return DateTime.UnixEpoch.AddSeconds(long.Parse(boot) + ticks / 100.0); // /proc always counts 100 ticks per second
        }

        /// <summary>What the open files of a process point to, such as "/dev/video0" or "socket:[123]".</summary>
        public static IEnumerable<string> OpenFiles(int pid)
        {
            var files = Try(() => Directory.GetFileSystemEntries($"/proc/{pid}/fd")) ?? [];
            foreach (var f in files) if (Try(() => new FileInfo(f).LinkTarget) is { } target) yield return target;
        }

        /// <summary>The fields after the name. The name itself can hold spaces and brackets.</summary>
        private static string[] Stat(int pid) => Try(() => { var s = File.ReadAllText($"/proc/{pid}/stat"); return s[(s.LastIndexOf(')') + 2)..].Split(' '); });

        private static T Try<T>(Func<T> read) where T : class
        {
            try { return read(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; } // ended just now, or another user's
        }
    }
}
