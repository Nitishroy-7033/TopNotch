using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using TopNotch.Services;
using TopNotch.Services.Ai;

namespace TopNotch.Tests
{
    public static class WorkTests
    {
        [Test] public static void Git_reads_status_text()
        {
            var s = GitService.Parse("# branch.oid abcdef0123\n# branch.head main\n# branch.upstream origin/main\n# branch.ab +2 -1\n1 .M N... 1 1 1 a b f.txt\n2 R. N... 1 1 1 a b R100 x\ty\nu UU N... 1 1 1 1 a b c z\n? new.txt\n! ignored\n");
            Check.Equal("main", s.Branch); Check.Equal("4 changed files, 2 to push, 1 to pull", s.Summary);
            Check.Equal("commit abcdef0", GitService.Parse("# branch.oid abcdef0123\n# branch.head (detached)\n").Branch);
            Check.Equal("No changes", GitService.Parse("# branch.head main\n").Summary);
        }
        [Test] public static void Git_reads_a_real_repository()
        {
            var dir = Program.TempDir();
            Check.True(GitService.Read(dir) == null, "plain folder"); Check.True(GitService.Read(dir + "\\gone") == null, "missing folder");
            using (var p = Process.Start(new ProcessStartInfo("git", "init -q -b trunk") { WorkingDirectory = dir, UseShellExecute = false, CreateNoWindow = true })) p.WaitForExit();
            Program.Put(dir, "a.txt", "a");
            var s = GitService.Read(dir); Check.Equal("trunk", s.Branch); Check.Equal(1, s.Changed);
        }
        [Test] public static void Server_names_are_short_and_hide_the_command()
        {
            Check.Equal("shop", ServerService.NameFrom("\"C:\\Program Files\\nodejs\\node.exe\" \"E:\\work\\shop\\node_modules\\vite\\bin\\vite.js\" --token abc"));
            Check.Equal("http.server", ServerService.NameFrom("python.exe -m http.server 8000"));
            Check.Equal("api/main.py", ServerService.NameFrom("python E:/work/api/main.py --password x"));
            Check.Equal("server.js", ServerService.NameFrom("node server.js")); Check.True(ServerService.NameFrom("node --secret abc") == null, "unknown command");
        }
        [Test] public static void Server_is_found_with_its_port_and_can_be_stopped()
        {
            Check.True(ServerService.CommandLine(Process.GetCurrentProcess().Id).Contains("TopNotch.Tests"), "own command line");
            var js = Program.Put(Program.TempDir(), "server.js", "require('http').createServer().listen(0,'127.0.0.1')".Replace("listen(0", "listen(38471"));
            using (var p = Process.Start(new ProcessStartInfo("node", "\"" + js + "\"") { UseShellExecute = false, CreateNoWindow = true }))
                try
                {
                    var service = new ServerService();
                    DevServer s = null;
                    for (var i = 0; i < 50 && s == null; i++) { System.Threading.Thread.Sleep(100); s = service.Read().FirstOrDefault(x => x.Pid == p.Id); }
                    Check.True(s != null, "not found"); Check.Equal("http://localhost:38471", s.Url); Check.True(s.Name.EndsWith("/server.js"), s.Name);
                    Check.True(service.Stop(s), "stop"); Check.True(p.WaitForExit(5000), "still running");
                }
                finally { if (!p.HasExited) p.Kill(); }
        }
        [Test] public static void Server_stop_checks_it_is_the_same_program()
        {
            var me = Process.GetCurrentProcess();
            Check.True(!new ServerService().Stop(new DevServer { Pid = me.Id, Started = me.StartTime.AddSeconds(-5), CanStop = true }), "another start time");
            Check.True(!new ServerService().Stop(new DevServer { Pid = me.Id, Started = me.StartTime, CanStop = false }), "Docker cannot be stopped here");
        }
        [Test] public static void Tray_keeps_order_without_repeats_and_survives_restart()
        {
            var file = Path.Combine(Program.TempDir(), "settings.json"); var real = Program.Put(Program.TempDir(), "keep.txt", "x");
            var t = new TrayService(Settings.Load(file)); t.Add(new[] { real }); t.Add(new[] { "C:\\b.txt", real.ToUpperInvariant() });
            Check.Equal(2, t.Items.Count); Check.Equal("C:\\b.txt", new TrayService(Settings.Load(file)).Items[0]);
            t.Clear(); Check.Equal(0, t.Items.Count); Check.True(File.Exists(real), "clearing must not delete files");
        }
        [Test] public static void Focus_runs_four_rounds()
        {
            var now = new DateTime(2026, 1, 1); var s = Settings.Load(Path.Combine(Program.TempDir(), "s.json"));
            var t = new TimerService(10, () => now); var f = new FocusService(t, s); var log = new List<string>(); f.Announce += (a, b) => log.Add(a);
            f.Start(); Check.True(f.HoldsAlerts, "holds during work"); t.Toggle(); Check.True(!f.HoldsAlerts, "not while paused"); t.Toggle();
            for (var i = 0; i < 7; i++)
            {
                Check.Equal(i % 2 == 0 ? FocusPhase.Work : FocusPhase.Break, f.Phase); Check.Equal(i % 2 == 0 ? "25:00" : "05:00", t.Text);
                Check.Equal(i % 2 == 0, f.HoldsAlerts, "holds"); now = now.AddMinutes(30); t.Tick();
            }
            Check.Equal(FocusPhase.None, f.Phase); Check.Equal(7, log.Count); Check.Equal("Focus session complete", log.Last()); Check.True(!t.Running, "stopped");
            t.Start(10); now = now.AddMinutes(11); t.Tick(); Check.Equal("Timer finished", log.Last(), "plain timer still announces");
        }
        [Test] public static void Chat_link_accepts_only_app_ids()
        {
            Check.Equal("claude://claude.ai/epitaxy/local_ab-12", ClaudeReader.ChatLink("local_ab-12"));
            foreach (var bad in new[] { null, "", "x", "local_a&b=1", "local_../x" }) Check.True(ClaudeReader.ChatLink(bad) == null, "bad id " + bad);
        }
    }
}
