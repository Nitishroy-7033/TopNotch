using System.Diagnostics;

namespace TopNotch.Services
{
    /// <summary>Starts small command line tools. Arguments are passed as a list, never through a shell.</summary>
    public static class Run
    {
        /// <summary>The output, or null when the tool is missing, fails or takes too long.</summary>
        public static string Read(string tool, params string[] args)
        {
            try
            {
                var start = new ProcessStartInfo(tool, args) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
                start.Environment["LC_ALL"] = "C.UTF-8";
                using var p = Process.Start(start);
                p.ErrorDataReceived += (_, _) => { };
                p.BeginErrorReadLine();
                var output = p.StandardOutput.ReadToEndAsync();
                if (!p.WaitForExit(4000)) { p.Kill(true); return null; }
                return p.ExitCode == 0 ? output.Result : null;
            }
            catch (System.ComponentModel.Win32Exception) { return null; } // not installed
        }

        /// <summary>Starts a program and leaves it alone. False when it is not installed.</summary>
        public static bool Start(string tool, params string[] args)
        {
            try
            {
                // setsid: the program must not end with the notch.
                using var p = Process.Start(new ProcessStartInfo("setsid", ["-f", tool, .. args]) { UseShellExecute = false });
                return p.WaitForExit(4000) && p.ExitCode == 0;
            }
            catch (System.ComponentModel.Win32Exception) { return false; }
        }
    }

    public static class Desktop
    {
        public static void Open(string pathOrLink) => Run.Start("xdg-open", pathOrLink);

        /// <summary>Opens the file manager with this file selected.</summary>
        public static async void ShowInFolder(string path)
        {
            try { await Bus.Session.Call("org.freedesktop.FileManager1", "/org/freedesktop/FileManager1", "org.freedesktop.FileManager1", "ShowItems", "ass", (ref Tmds.DBus.Protocol.MessageWriter w) => { w.WriteArray(new[] { new Uri(path).AbsoluteUri }); w.WriteString(""); }); }
            catch (Exception ex) { Log.Error("Files", ex); Open(Path.GetDirectoryName(path) ?? path); }
        }

        public static void PlaySound() => Run.Start("paplay", "/usr/share/sounds/freedesktop/stereo/complete.oga");
    }
}
