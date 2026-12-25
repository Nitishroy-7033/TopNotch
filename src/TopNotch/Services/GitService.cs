using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace TopNotch.Services
{
    public class GitStatus
    {
        public string Folder, Branch = "";
        public int Changed, Ahead, Behind;
        public string Name => Path.GetFileName(Folder.TrimEnd('\\', '/'));
        public string Summary
        {
            get
            {
                var parts = new List<string> { Changed == 0 ? "No changes" : Changed == 1 ? "1 changed file" : Changed + " changed files" };
                if (Ahead > 0) parts.Add(Ahead + " to push");
                if (Behind > 0) parts.Add(Behind + " to pull");
                return string.Join(", ", parts);
            }
        }
    }

    /// <summary>Runs "git status" for the given folders. It never changes a repository.</summary>
    public class GitService
    {
        private const int TimeoutMs = 8000;
        private bool _busy;

        public IReadOnlyList<GitStatus> Repos { get; private set; } = new List<GitStatus>();
        public bool Missing { get; private set; }
        public event Action Changed;

        public async void Poll(IEnumerable<string> folders)
        {
            if (_busy || Missing) return;
            _busy = true;
            var list = folders.Where(f => !string.IsNullOrEmpty(f)).Distinct(StringComparer.OrdinalIgnoreCase).Take(15).ToList();
            try { Repos = await Task.Run(() => list.AsParallel().AsOrdered().WithDegreeOfParallelism(3).Select(Read).Where(r => r != null).ToList()); }
            catch (AggregateException ex) when (ex.InnerException is System.ComponentModel.Win32Exception) { Missing = true; } // Git is not installed
            catch (Exception ex) { Log.Error("Git", ex); }
            finally { _busy = false; }
            Changed?.Invoke();
        }

        /// <summary>Null when the folder is not in a Git repository.</summary>
        public static GitStatus Read(string folder)
        {
            if (!Directory.Exists(folder)) return null;
            // fsmonitor is off because a repository can use that setting to start a program.
            var start = new ProcessStartInfo("git", "-c core.fsmonitor=false status --porcelain=v2 --branch")
            { WorkingDirectory = folder, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = System.Text.Encoding.UTF8 };
            start.EnvironmentVariables["GIT_OPTIONAL_LOCKS"] = "0"; // do not get in the way of a commit
            using (var p = Process.Start(start))
            {
                p.ErrorDataReceived += (s, e) => { };
                p.BeginErrorReadLine();
                var output = p.StandardOutput.ReadToEndAsync();
                if (!p.WaitForExit(TimeoutMs)) { try { p.Kill(); } catch (InvalidOperationException) { } return null; }
                if (p.ExitCode != 0) return null;
                var status = Parse(output.Result);
                status.Folder = folder;
                return status;
            }
        }

        public static GitStatus Parse(string porcelain)
        {
            var s = new GitStatus();
            var commit = "";
            foreach (var line in porcelain.Split('\n'))
            {
                if (line.StartsWith("# branch.head ")) s.Branch = line.Substring(14).Trim();
                else if (line.StartsWith("# branch.oid ")) commit = line.Substring(13).Trim();
                else if (line.StartsWith("# branch.ab "))
                {
                    var ab = line.Substring(12).Trim().Split(' ');
                    if (ab.Length == 2) { int.TryParse(ab[0].TrimStart('+'), out s.Ahead); int.TryParse(ab[1].TrimStart('-'), out s.Behind); }
                }
                else if (line.Length > 1 && "12u?".IndexOf(line[0]) >= 0) s.Changed++;
            }
            if (s.Branch == "(detached)") s.Branch = "commit " + commit.Substring(0, Math.Min(7, commit.Length));
            return s;
        }
    }
}
