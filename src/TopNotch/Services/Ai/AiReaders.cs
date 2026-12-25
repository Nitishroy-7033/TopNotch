using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using Dict = System.Collections.Generic.Dictionary<string, object>;

namespace TopNotch.Services.Ai
{
    /// <summary>
    /// Reads one tool's session files. These formats belong to the tools and can change, so readers
    /// only read, ignore what they do not know, and never keep prompts or replies.
    /// </summary>
    public interface IAiReader
    {
        string Tool { get; }
        List<AiSession> Read(DateTime nowUtc);
    }

    public static class AiFiles
    {
        /// <summary>Older sessions are left out of the list.</summary>
        public static readonly TimeSpan MaxAge = TimeSpan.FromHours(12);
        /// <summary>A finished session is shown as idle after this time.</summary>
        public static readonly TimeSpan FinishedFor = TimeSpan.FromMinutes(30);
        /// <summary>A "working" file that nobody writes to for this long belongs to a closed tool.</summary>
        public static readonly TimeSpan Stale = TimeSpan.FromMinutes(15);

        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        private static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static Dict Parse(string text)
        {
            try { return Json.DeserializeObject(text) as Dict; }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException) { return null; } // half-written line
        }

        public static object Get(Dict d, params string[] path)
        {
            object at = d;
            foreach (var key in path) if (!(at is Dict x) || !x.TryGetValue(key, out at)) return null;
            return at;
        }
        public static string Text(Dict d, params string[] path) => Get(d, path) as string;
        public static DateTime? UnixMs(object value) => value == null || value is string ? (DateTime?)null : Epoch.AddMilliseconds(Convert.ToDouble(value));
        public static DateTime? Iso(string text) => DateTimeOffset.TryParse(text, out var t) ? t.UtcDateTime : (DateTime?)null;
        public static string Folder(string path) => string.IsNullOrEmpty(path) ? "Unknown project" : Path.GetFileName(path.TrimEnd('\\', '/')) is var n && n.Length > 0 ? n : path;

        public static string ReadShared(string path)
        {
            using (var s = Open(path)) using (var r = new StreamReader(s)) return r.ReadToEnd();
        }
        public static string FirstLine(string path)
        {
            using (var s = Open(path)) using (var r = new StreamReader(s)) return r.ReadLine() ?? "";
        }
        /// <summary>The last lines of a log that may be many MB long.</summary>
        public static string[] Tail(string path, int bytes = 512 * 1024)
        {
            using (var s = Open(path))
            {
                var cut = s.Length > bytes;
                if (cut) s.Seek(-bytes, SeekOrigin.End);
                using (var r = new StreamReader(s, Encoding.UTF8))
                {
                    var lines = r.ReadToEnd().Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    return cut ? lines.Skip(1).ToArray() : lines;
                }
            }
        }
        private static FileStream Open(string path) => new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

        public static IEnumerable<FileInfo> Recent(string root, string pattern, DateTime nowUtc) =>
            !Directory.Exists(root) ? Enumerable.Empty<FileInfo>()
            : new DirectoryInfo(root).EnumerateFiles(pattern, SearchOption.AllDirectories).Where(f => nowUtc - f.LastWriteTimeUtc < MaxAge);

        /// <summary>Applies the shared age rules to what the log said last.</summary>
        public static AiState Age(AiState state, DateTime sinceUtc, DateTime lastWriteUtc, DateTime nowUtc)
        {
            if (state == AiState.Finished && nowUtc - sinceUtc > FinishedFor) return AiState.Idle;
            if (state == AiState.Working && nowUtc - lastWriteUtc > Stale) return AiState.Idle;
            return state;
        }
    }

    public class ClaudeReader : IAiReader
    {
        private readonly string _root;
        private readonly Func<int, DateTime?> _processStart;
        private readonly Dictionary<string, (DateTime Write, Dict Data)> _cache = new Dictionary<string, (DateTime, Dict)>();
        public ClaudeReader(string home, Func<int, DateTime?> processStart = null) { _root = Path.Combine(home, ".claude", "sessions"); _processStart = processStart ?? ProcessStart; }
        public string Tool => "Claude Code";

        public List<AiSession> Read(DateTime nowUtc)
        {
            var list = new List<AiSession>();
            if (!Directory.Exists(_root)) return list;
            foreach (var file in Directory.GetFiles(_root, "*.json"))
            {
                Dict d;
                try
                {
                    var write = File.GetLastWriteTimeUtc(file);
                    if (_cache.TryGetValue(file, out var c) && c.Write == write) d = c.Data;
                    else if ((d = AiFiles.Parse(AiFiles.ReadShared(file))) != null) _cache[file] = (write, d);
                }
                catch (IOException) { continue; }
                var status = AiFiles.Text(d, "status");
                if (status == null || !(AiFiles.Get(d, "pid") is int pid)) continue;
                // Files stay behind after a crash, and Windows reuses process ids, so check the start time as well.
                var started = AiFiles.UnixMs(AiFiles.Get(d, "startedAt"));
                var process = _processStart(pid);
                if (process == null || (started != null && process.Value > started.Value.AddMinutes(1))) continue;

                var since = AiFiles.UnixMs(AiFiles.Get(d, "statusUpdatedAt")) ?? AiFiles.UnixMs(AiFiles.Get(d, "updatedAt")) ?? started ?? nowUtc;
                var state = status == "busy" ? AiState.Working : IsWaiting(status) ? AiState.NeedsYou : AiState.Finished;
                if (state == AiState.Finished && nowUtc - since > AiFiles.MaxAge) continue;
                list.Add(new AiSession
                {
                    Tool = Tool, Id = AiFiles.Text(d, "sessionId") ?? file, Project = AiFiles.Folder(AiFiles.Text(d, "cwd")),
                    State = AiFiles.Age(state, since, nowUtc, nowUtc), SinceUtc = since,
                    Folder = AiFiles.Text(d, "cwd"), Pid = pid, Link = ChatLink(AiFiles.Text(d, "hostSessionId"))
                });
            }
            return list;
        }

        /// <summary>Sessions of the Claude desktop app can be opened by id. Terminal sessions have no such id.</summary>
        public static string ChatLink(string hostId) => hostId != null && System.Text.RegularExpressions.Regex.IsMatch(hostId, "^local_[A-Za-z0-9-]{1,64}$") ? "claude://claude.ai/epitaxy/" + hostId : null;

        private static bool IsWaiting(string s) => new[] { "wait", "permission", "input", "attention", "blocked" }.Any(w => s.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);

        private static DateTime? ProcessStart(int pid)
        {
            try { using (var p = Process.GetProcessById(pid)) return p.StartTime.ToUniversalTime(); }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is System.ComponentModel.Win32Exception) { return null; }
        }
    }

    /// <summary>Shared by the tools that append events to a log. Unchanged files are not read again.</summary>
    public abstract class LogReader : IAiReader
    {
        private sealed class Cached { public long Length; public DateTime Write; public AiSession Session; }
        private readonly Dictionary<string, Cached> _cache = new Dictionary<string, Cached>();
        private readonly string _root, _pattern;
        protected LogReader(string root, string pattern) { _root = root; _pattern = pattern; }
        public abstract string Tool { get; }
        protected abstract AiSession ReadFile(FileInfo file);

        public List<AiSession> Read(DateTime nowUtc)
        {
            var list = new List<AiSession>();
            var seen = new HashSet<string>();
            foreach (var file in AiFiles.Recent(_root, _pattern, nowUtc))
            {
                seen.Add(file.FullName);
                if (!_cache.TryGetValue(file.FullName, out var c) || c.Length != file.Length || c.Write != file.LastWriteTimeUtc)
                {
                    try { c = new Cached { Length = file.Length, Write = file.LastWriteTimeUtc, Session = ReadFile(file) }; }
                    catch (IOException) { continue; }
                    _cache[file.FullName] = c;
                }
                if (c.Session == null) continue;
                var s = c.Session;
                list.Add(new AiSession { Tool = Tool, Id = s.Id, Project = s.Project, Folder = s.Folder, Detail = s.Detail, SinceUtc = s.SinceUtc, State = AiFiles.Age(s.State, s.SinceUtc, file.LastWriteTimeUtc, nowUtc) });
            }
            foreach (var gone in _cache.Keys.Where(k => !seen.Contains(k)).ToList()) _cache.Remove(gone);
            return list;
        }
    }

    public class CodexReader : LogReader
    {
        public CodexReader(string home) : base(Path.Combine(home, ".codex", "sessions"), "rollout-*.jsonl") { }
        public override string Tool => "Codex";

        protected override AiSession ReadFile(FileInfo file)
        {
            var meta = AiFiles.Parse(AiFiles.FirstLine(file.FullName));
            var s = new AiSession { Id = AiFiles.Text(meta, "payload", "id") ?? file.Name, Project = AiFiles.Folder(AiFiles.Text(meta, "payload", "cwd")), Folder = AiFiles.Text(meta, "payload", "cwd"), State = AiState.Idle, SinceUtc = file.LastWriteTimeUtc };
            foreach (var line in AiFiles.Tail(file.FullName))
            {
                if (!line.Contains("\"event_msg\"")) continue;
                var e = AiFiles.Parse(line);
                var at = AiFiles.Iso(AiFiles.Text(e, "timestamp")) ?? s.SinceUtc;
                var type = AiFiles.Text(e, "payload", "type");
                if (type == "task_started") { s.State = AiState.Working; s.SinceUtc = at; }
                else if (type == "task_complete" || type == "turn_aborted") { s.State = AiState.Finished; s.SinceUtc = at; }
                else if (type != null && type.EndsWith("approval_request")) { s.State = AiState.NeedsYou; s.Detail = "approval"; s.SinceUtc = at; }
                else if (s.State == AiState.NeedsYou) { s.State = AiState.Working; s.Detail = null; s.SinceUtc = at; }
            }
            return s;
        }
    }

    public class CopilotReader : LogReader
    {
        public CopilotReader(string home) : base(Path.Combine(home, ".copilot", "session-state"), "events.jsonl") { }
        public override string Tool => "GitHub Copilot";

        protected override AiSession ReadFile(FileInfo file)
        {
            var start = AiFiles.Parse(AiFiles.FirstLine(file.FullName));
            var s = new AiSession { Id = file.Directory.Name, Project = AiFiles.Folder(AiFiles.Text(start, "data", "context", "cwd")), Folder = AiFiles.Text(start, "data", "context", "cwd"), State = AiState.Idle, SinceUtc = file.LastWriteTimeUtc };
            var asked = new HashSet<string>();
            foreach (var line in AiFiles.Tail(file.FullName))
            {
                if (!line.Contains("\"permission.") && !line.Contains("\"assistant.turn_") && !line.Contains("\"session.shutdown\"") && !line.Contains("\"user.message\"")) continue;
                var e = AiFiles.Parse(line);
                var at = AiFiles.Iso(AiFiles.Text(e, "timestamp")) ?? s.SinceUtc;
                switch (AiFiles.Text(e, "type"))
                {
                    case "user.message":
                    case "assistant.turn_start":
                        if (s.State != AiState.Working) s.SinceUtc = at;
                        s.State = AiState.Working; break;
                    case "assistant.turn_end": s.State = AiState.Finished; s.SinceUtc = at; break;
                    case "permission.requested": asked.Add(AiFiles.Text(e, "data", "requestId") ?? ""); s.State = AiState.NeedsYou; s.SinceUtc = at; break;
                    case "permission.completed":
                        asked.Remove(AiFiles.Text(e, "data", "requestId") ?? "");
                        if (asked.Count == 0 && s.State == AiState.NeedsYou) { s.State = AiState.Working; s.SinceUtc = at; }
                        break;
                    case "session.shutdown": asked.Clear(); s.State = AiState.Finished; s.SinceUtc = at; break;
                }
            }
            s.Detail = s.State == AiState.NeedsYou ? "permission" : null;
            return s;
        }
    }

    /// <summary>Written from the public Gemini CLI chat format. Not yet checked against a real session.</summary>
    public class GeminiReader : LogReader
    {
        public GeminiReader(string home) : base(Path.Combine(home, ".gemini", "tmp"), "session-*.json*") { }
        public override string Tool => "Gemini CLI";

        protected override AiSession ReadFile(FileInfo file)
        {
            string last = null, id = null;
            if (file.Extension == ".jsonl")
            {
                foreach (var line in AiFiles.Tail(file.FullName))
                {
                    var e = AiFiles.Parse(line);
                    id = AiFiles.Text(e, "sessionId") ?? id;
                    var type = AiFiles.Text(e, "type");
                    if (type == "user" || type == "gemini") last = type;
                }
            }
            else
            {
                if (file.Length > 20000000) return null;
                var d = AiFiles.Parse(AiFiles.ReadShared(file.FullName));
                if (d == null) return null;
                id = AiFiles.Text(d, "sessionId");
                last = AiFiles.Text((AiFiles.Get(d, "messages") as object[])?.LastOrDefault() as Dict, "type");
            }
            var folder = file.Directory.Name == "chats" ? file.Directory.Parent.Name : file.Directory.Name;
            return new AiSession
            {
                Id = id ?? file.Name, Project = folder.Length == 64 ? "Gemini project" : folder, // older versions use a hash as the folder name
                State = last == "user" ? AiState.Working : AiState.Finished, SinceUtc = file.LastWriteTimeUtc
            };
        }
    }
}
