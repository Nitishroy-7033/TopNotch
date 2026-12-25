using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TopNotch.Services.Ai;

namespace TopNotch.Tests
{
    public static class AiTests
    {
        private static readonly DateTime Now = DateTime.UtcNow;
        private static long Ms(DateTime t) => (long)(t - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
        private static string At(double minutesAgo) => Now.AddMinutes(-minutesAgo).ToString("o");
        private static string Lines(params string[] l) => string.Join("\n", l.Select(x => x.Replace('\'', '"'))) + "\n";

        private static string Claude(string status, double minutesAgo = 1, int pid = 7) =>
            $"{{\"pid\":{pid},\"sessionId\":\"{status}{pid}\",\"cwd\":\"C:\\\\work\\\\shop\",\"startedAt\":{Ms(Now.AddHours(-20))},\"status\":\"{status}\",\"statusUpdatedAt\":{Ms(Now.AddMinutes(-minutesAgo))}}}";
        private static AiState? ClaudeState(string json, Func<int, DateTime?> process = null)
        {
            var home = Program.TempDir(); Program.Put(home, @".claude\sessions\1.json", json);
            return new ClaudeReader(home, process ?? (p => Now.AddHours(-20))).Read(Now).SingleOrDefault()?.State;
        }

        [Test] public static void Claude_states()
        {
            Check.Equal(AiState.Working, ClaudeState(Claude("busy", 90)).Value, "long work is still work");
            Check.Equal(AiState.Finished, ClaudeState(Claude("idle", 5)).Value); Check.Equal(AiState.Idle, ClaudeState(Claude("idle", 60)).Value);
            Check.Equal(AiState.NeedsYou, ClaudeState(Claude("waiting")).Value); Check.True(ClaudeState(Claude("idle", 60 * 13)) == null, "old idle sessions are left out");
        }
        [Test] public static void Claude_ignores_dead_and_reused_processes()
        {
            Check.True(ClaudeState(Claude("busy"), p => null) == null, "closed"); Check.True(ClaudeState(Claude("busy"), p => Now) == null, "another program got the same id");
        }
        [Test] public static void Claude_half_written_file_is_skipped() => Check.True(ClaudeState("{\"pid\":7,\"sta") == null, "no session");

        private static AiSession Codex(params string[] events)
        {
            var home = Program.TempDir();
            Program.Put(home, @".codex\sessions\2026\01\01\rollout-x.jsonl", Lines(new[] { "{'type':'session_meta','payload':{'id':'c1','cwd':'C:\\\\work\\\\api'}}" }.Concat(events).ToArray()));
            return new CodexReader(home).Read(Now).Single();
        }
        private static string CodexEvent(string type, double ago) => $"{{'timestamp':'{At(ago)}','type':'event_msg','payload':{{'type':'{type}'}}}}";
        [Test] public static void Codex_states()
        {
            Check.Equal(AiState.Working, Codex(CodexEvent("task_started", 2)).State);
            var done = Codex(CodexEvent("task_started", 2), CodexEvent("task_complete", 1)); Check.Equal(AiState.Finished, done.State); Check.Equal("api", done.Project);
            Check.Equal(AiState.NeedsYou, Codex(CodexEvent("task_started", 2), CodexEvent("exec_approval_request", 1)).State);
            Check.Equal(AiState.Working, Codex(CodexEvent("exec_approval_request", 2), CodexEvent("agent_message", 1)).State);
        }

        private static string CopilotEvent(string type, double ago, string id = "r") => $"{{'type':'{type}','data':{{'requestId':'{id}'}},'timestamp':'{At(ago)}'}}";
        private static AiSession Copilot(DateTime now, params string[] events)
        {
            var home = Program.TempDir();
            Program.Put(home, @".copilot\session-state\s1\events.jsonl", Lines(new[] { "{'type':'session.start','data':{'context':{'cwd':'C:\\\\work\\\\web'}}}" }.Concat(events).ToArray()));
            return new CopilotReader(home).Read(now).Single();
        }
        [Test] public static void Copilot_states()
        {
            var ask = new[] { CopilotEvent("assistant.turn_start", 3), CopilotEvent("permission.requested", 2) };
            Check.Equal(AiState.NeedsYou, Copilot(Now, ask).State); Check.Equal("web", Copilot(Now, ask).Project);
            Check.Equal(AiState.Working, Copilot(Now, ask.Concat(new[] { CopilotEvent("permission.completed", 1) }).ToArray()).State);
            Check.Equal(AiState.Finished, Copilot(Now, ask.Concat(new[] { CopilotEvent("session.shutdown", 1) }).ToArray()).State);
            Check.Equal(AiState.Idle, Copilot(Now.AddHours(1), CopilotEvent("assistant.turn_start", 0)).State, "closed without saying so");
        }
        [Test] public static void Gemini_states()
        {
            var home = Program.TempDir();
            Program.Put(home, @".gemini\tmp\shop\chats\session-1.json", "{\"sessionId\":\"g\",\"messages\":[{\"type\":\"user\"},{\"type\":\"gemini\"}]}");
            Program.Put(home, @".gemini\tmp\blog\chats\session-2.jsonl", "{\"type\":\"user\"}\n");
            var s = new GeminiReader(home).Read(Now).OrderBy(x => x.Project).ToList();
            Check.Equal("blog Working,shop Finished", string.Join(",", s.Select(x => x.Project + " " + x.State)));
        }
        [Test] public static void Log_is_read_while_the_tool_writes_and_when_it_grows()
        {
            var home = Program.TempDir(); var f = Program.Put(home, @".codex\sessions\rollout-y.jsonl", Lines("{'type':'session_meta','payload':{'id':'y','cwd':'C:\\\\a'}}", CodexEvent("task_started", 1)));
            var r = new CodexReader(home);
            using (var w = new FileStream(f, FileMode.Append, FileAccess.Write, FileShare.Read))
            {
                Check.Equal(AiState.Working, r.Read(Now).Single().State);
                var more = System.Text.Encoding.UTF8.GetBytes(new string(' ', 600 * 1024) + "\n" + Lines(CodexEvent("task_complete", 0))); w.Write(more, 0, more.Length); w.Flush(true);
            }
            Check.Equal(AiState.Finished, r.Read(Now).Single().State);
        }

        private sealed class Broken : IAiReader { public string Tool => "Broken"; public List<AiSession> Read(DateTime n) => throw new InvalidDataException(); }
        private sealed class Fixed : IAiReader { public string Tool => "Fixed"; public List<AiSession> Read(DateTime n) => new List<AiSession> { new AiSession { Id = "1", State = AiState.Idle }, new AiSession { Id = "2", State = AiState.NeedsYou } }; }
        [Test] public static void One_broken_reader_does_not_hide_the_others() => Check.Equal("2,1", string.Join(",", new AiService(new Broken(), new Fixed()).ReadAll(Now).Select(s => s.Id)));

        [Test] public static void Ai_alerts_once_per_change()
        {
            var ai = new AiService(); var log = new List<string>();
            ai.NeedsYou += s => log.Add("needs"); ai.Finished += s => log.Add("done");
            void Set(AiState st, int secondsAgo) => ai.Apply(new List<AiSession> { new AiSession { Tool = "t", Id = "1", State = st, SinceUtc = Now.AddSeconds(-secondsAgo) } }, Now);
            Set(AiState.Finished, 60); // already there at start: no alert
            Set(AiState.Working, 5); Set(AiState.Finished, 1); Check.Equal(0, log.Count, "a short stop is not the end");
            Set(AiState.Working, 1); Set(AiState.NeedsYou, 1); Set(AiState.NeedsYou, 3); Set(AiState.Working, 1); Set(AiState.Finished, 1); Set(AiState.Finished, 6); Set(AiState.Finished, 9); Set(AiState.Idle, 2000);
            Check.Equal("needs,done", string.Join(",", log));
        }
    }
}
