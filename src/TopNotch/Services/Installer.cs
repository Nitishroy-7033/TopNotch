using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using Microsoft.Win32;

namespace TopNotch.Services
{
    /// <summary>
    /// The app is its own installer. A copy with "setup" in its name installs itself for this Windows account,
    /// so there is one file to download and no administrator permission is needed.
    /// </summary>
    public class Installer
    {
        private const string Title = "TopNotch", Exe = "TopNotch.exe", QuitName = @"Local\TopNotch.Quit";
        public const string RunningName = @"Local\TopNotch.SingleInstance";
        private readonly string _folder, _shortcut, _key;

        public Installer() : this(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "TopNotch"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Title + ".lnk"),
            @"Software\Microsoft\Windows\CurrentVersion\Uninstall\TopNotch") { }

        public Installer(string folder, string shortcut, string key) { _folder = folder; _shortcut = shortcut; _key = key; }

        public string Installed => Path.Combine(_folder, Exe);

        /// <summary>Browsers may rename a second download to "TopNotch-Setup (1).exe", so only a part of the name counts.</summary>
        public static bool IsSetup(string exe) => Path.GetFileNameWithoutExtension(exe).IndexOf("setup", StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>Handles a start that is not a normal one. False means: open the notch.</summary>
        public static bool Handles(string[] args)
        {
            var me = Assembly.GetExecutingAssembly().Location;
            var i = new Installer();
            if (args.Contains("--uninstall")) i.AskToUninstall(args.Contains("--quiet"), me);
            else if (IsSetup(me)) i.AskToInstall(args.Contains("--quiet"), me);
            else return false;
            return true;
        }

        private void AskToInstall(bool quiet, string me)
        {
            var question = (File.Exists(Installed) ? "Update TopNotch? Your settings are kept." : "Install TopNotch for your Windows account?")
                + "\n\nIt opens at the top middle of your screen. Move the mouse there to use it.";
            if (!quiet && MessageBox.Show(question, Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            try
            {
                StopRunning();
                Install(me);
                Process.Start(new ProcessStartInfo(Installed) { UseShellExecute = false, WorkingDirectory = _folder });
            }
            catch (Exception ex) { Failed("install", ex, quiet); }
        }

        private void AskToUninstall(bool quiet, string me)
        {
            if (!quiet && MessageBox.Show("Remove TopNotch and its settings from this PC?", Title, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            try
            {
                StopRunning();
                if (Startup.Enabled) Startup.Enabled = false; // only when it starts this copy
                Uninstall();
                // A running program cannot delete itself, so Windows does it a moment after this one has closed.
                if (string.Equals(me, Installed, StringComparison.OrdinalIgnoreCase))
                {
                    var last = new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & del \"%NOTCH%\\" + Exe + "\" & rmdir \"%NOTCH%\"")
                        { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetTempPath() };
                    last.EnvironmentVariables["NOTCH"] = _folder;
                    Process.Start(last);
                }
            }
            catch (Exception ex) { Failed("remove", ex, quiet); }
        }

        private static void Failed(string what, Exception ex, bool quiet)
        {
            Environment.ExitCode = 1;
            if (!quiet) MessageBox.Show("Could not " + what + " TopNotch.\n\n" + ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
        }

        /// <summary>Also updates: settings.json stays because only the exe is replaced.</summary>
        public void Install(string from)
        {
            Directory.CreateDirectory(_folder);
            var fresh = Installed + ".new"; // the old version stays whole if the disk is full
            File.WriteAllBytes(fresh, File.ReadAllBytes(from));
            File.Delete(Installed);
            File.Move(fresh, Installed);

            // Windows has no managed way to write a shortcut.
            var shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            var link = shell.GetType().InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { _shortcut });
            void Set(string name, string value) => link.GetType().InvokeMember(name, BindingFlags.SetProperty, null, link, new object[] { value });
            Set("TargetPath", Installed);
            Set("WorkingDirectory", _folder);
            Set("Description", "Opens the notch at the top of the screen");
            link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);

            // Puts the app in Windows Settings, Apps, with an Uninstall button.
            using (var k = Registry.CurrentUser.CreateSubKey(_key))
            {
                k.SetValue("DisplayName", Title);
                k.SetValue("DisplayVersion", Assembly.GetExecutingAssembly().GetName().Version.ToString(3));
                k.SetValue("DisplayIcon", Installed);
                k.SetValue("InstallLocation", _folder);
                k.SetValue("UninstallString", "\"" + Installed + "\" --uninstall");
                k.SetValue("QuietUninstallString", "\"" + Installed + "\" --uninstall --quiet");
                k.SetValue("EstimatedSize", (int)(new FileInfo(Installed).Length / 1024), RegistryValueKind.DWord);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        /// <summary>Deletes only what the app made. Anything else in the folder, and so the folder, stays.</summary>
        public void Uninstall()
        {
            foreach (var f in new[] { "settings.json", "errors.log", Exe + ".new" }) File.Delete(Path.Combine(_folder, f));
            File.Delete(_shortcut);
            Registry.CurrentUser.DeleteSubKeyTree(_key, false);
        }

        /// <summary>Lets a running notch close when a setup or uninstall asks for it.</summary>
        public static void CloseWhenAsked(Action close)
        {
            var asked = new EventWaitHandle(false, EventResetMode.AutoReset, QuitName);
            ThreadPool.RegisterWaitForSingleObject(asked, (s, late) => close(), null, -1, true);
        }

        private static void StopRunning()
        {
            if (!Running()) return;
            if (EventWaitHandle.TryOpenExisting(QuitName, out var quit)) using (quit) quit.Set();
            for (var i = 0; i < 50 && Running(); i++) Thread.Sleep(100);
            if (!Running()) return;
            // Versions before 1.1 do not listen.
            using (var me = Process.GetCurrentProcess())
                foreach (var p in Process.GetProcessesByName("TopNotch"))
                    using (p) if (p.Id != me.Id && p.SessionId == me.SessionId) { p.Kill(); p.WaitForExit(5000); }
        }

        private static bool Running()
        {
            if (!Mutex.TryOpenExisting(RunningName, out var m)) return false;
            m.Dispose();
            return true;
        }
    }
}
