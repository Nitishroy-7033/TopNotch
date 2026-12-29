using TopNotch.Services;
using TopNotch.Services.Ai;

namespace TopNotch.Shell
{
    /// <summary>
    /// Brings the window of an AI session to the front. Wayland does not let one app raise another, so there this
    /// works for editors, which open their project again, and for apps that still use X11.
    /// </summary>
    internal static class SessionWindow
    {
        private static readonly string[] Editors = { "code", "code-insiders", "codium", "cursor", "windsurf" };

        public static X11 X { get; set; }

        /// <summary>False when no window was found.</summary>
        public static bool Show(AiSession s)
        {
            var windows = X?.Windows() ?? [];
            var parents = Parents(s.Pid);
            // A tool has no window itself. Its terminal or editor is one of its parents. Titles normally hold the project name.
            var owned = parents.Select(p => windows.Where(w => w.Pid == p).OrderByDescending(w => Names(w, s.Project)).FirstOrDefault()).FirstOrDefault(w => w != null);
            var window = owned ?? windows.FirstOrDefault(w => Names(w, s.Project));
            if (window != null) { X.Activate(window.Id); return true; }

            var editor = parents.Select(p => Path.GetFileName(Processes.Program(p))).FirstOrDefault(n => Editors.Contains(n));
            return editor != null && Directory.Exists(s.Folder) && Run.Start(editor, s.Folder);
        }

        private static bool Names(X11.AppWindow w, string project) => project is { Length: > 2 } && w.Title.Contains(project, StringComparison.OrdinalIgnoreCase);

        private static List<int> Parents(int pid)
        {
            var list = new List<int>();
            for (; pid > 1 && list.Count < 12; pid = Processes.Parent(pid)) list.Add(pid);
            return list;
        }
    }
}
