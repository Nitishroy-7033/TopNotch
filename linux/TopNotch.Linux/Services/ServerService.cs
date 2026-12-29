using System.Globalization;
using System.Text.RegularExpressions;

namespace TopNotch.Services
{
    public class DevServer
    {
        public int Pid;
        public long Started;
        public string Name, Program;
        public List<int> Ports = new();
        public bool CanStop;
        public string Url => "http://localhost:" + Ports[0];
    }

    /// <summary>Finds programs that listen on a local port and look like development servers.</summary>
    public partial class ServerService
    {
        /// <summary>Linux hands out higher ports by itself, for internal use by apps.</summary>
        private const int FirstAutomaticPort = 32768;
        private static readonly HashSet<string> DevPrograms = new(StringComparer.OrdinalIgnoreCase) { "node", "python", "java", "dotnet", "ruby", "php", "deno", "bun", "go", "nginx", "httpd", "apache2", "caddy" };
        private bool _busy;

        public IReadOnlyList<DevServer> Servers { get; private set; } = new List<DevServer>();
        public event Action Changed;

        public async void Poll()
        {
            if (_busy) return;
            _busy = true;
            try { Servers = await Task.Run(Read); }
            catch (Exception ex) { Log.Error("Servers", ex); }
            finally { _busy = false; }
            Changed?.Invoke();
        }

        public List<DevServer> Read()
        {
            var ports = Listeners();
            var list = new List<DevServer>();
            if (ports.Count == 0) return list;
            foreach (var pid in Processes.All())
            {
                if (Processes.Program(pid) is not { } file) continue; // of another user
                var program = Version().Replace(Path.GetFileName(file), ""); // python3.12 is python
                if (!DevPrograms.Contains(program) && !IsBuildOutput(file)) continue;
                var mine = Processes.OpenFiles(pid).Select(f => ports.TryGetValue(f, out var port) ? port : 0).Where(p => p > 0).Distinct().OrderBy(p => p).ToList();
                if (mine.Count == 0) continue;
                list.Add(new DevServer { Pid = pid, Started = Processes.Started(pid), Name = NameFrom(Processes.Command(pid)) ?? program, Program = program, CanStop = true, Ports = mine });
            }
            // Worker processes share the port of their parent. Show the parent only, because stopping it stops them all.
            var pids = list.Select(s => s.Pid).ToHashSet();
            return list.Where(s => !pids.Contains(Processes.Parent(s.Pid))).OrderBy(s => s.Ports[0]).ToList();
        }

        public void Open(DevServer s) => Desktop.Open(s.Url);

        /// <summary>Asks the program to end, as Ctrl+C does. The start time check makes sure it is still the same one.</summary>
        public bool Stop(DevServer s)
        {
            if (!s.CanStop || s.Started == 0 || Processes.Started(s.Pid) != s.Started) return false;
            return Run.Read("kill", "-TERM", s.Pid.ToString()) != null;
        }

        private static bool IsBuildOutput(string file) => file.Contains("/bin/Debug/") || file.Contains("/bin/Release/") || file.Contains("/target/debug/");

        /// <summary>A short name for people. The full command is never shown because it can hold passwords.</summary>
        public static string NameFrom(string[] command)
        {
            for (var i = 1; i < command.Length; i++)
            {
                var word = command[i];
                if (word == "-m" && i + 1 < command.Length) return command[i + 1];
                var package = Regex.Match(word, @"([^/]+)/node_modules/");
                if (package.Success) return package.Groups[1].Value;
                if (word.StartsWith('-') || !Script().IsMatch(word)) continue;
                var parts = word.Split('/', StringSplitOptions.RemoveEmptyEntries);
                return parts.Length > 1 ? parts[^2] + "/" + parts[^1] : parts[^1];
            }
            return null;
        }

        /// <summary>Port of each listening socket. The key is written as in the list of open files.</summary>
        private static Dictionary<string, int> Listeners()
        {
            var found = new Dictionary<string, int>();
            foreach (var table in new[] { "/proc/net/tcp", "/proc/net/tcp6" })
            {
                if (!File.Exists(table)) continue;
                foreach (var line in File.ReadLines(table).Skip(1))
                {
                    var f = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (f.Length < 10 || f[3] != "0A") continue; // 0A: listening
                    var port = int.Parse(f[1][(f[1].LastIndexOf(':') + 1)..], NumberStyles.HexNumber);
                    if (port < FirstAutomaticPort) found[$"socket:[{f[9]}]"] = port;
                }
            }
            return found;
        }

        [GeneratedRegex(@"[\d.]+$")] private static partial Regex Version();
        [GeneratedRegex(@"\.(py|js|mjs|cjs|ts|jar|dll|rb|php)$", RegexOptions.IgnoreCase)] private static partial Regex Script();
    }
}
