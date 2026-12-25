using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media.Animation;
using TopNotch.Services;
using TopNotch.Shell;

namespace TopNotch
{
    public partial class App : Application
    {
        private Mutex _single;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            if (Installer.Handles(e.Args)) { Shutdown(Environment.ExitCode); return; }
            _single = new Mutex(true, Installer.RunningName, out var first);
            if (!first) { Shutdown(); return; }

            DispatcherUnhandledException += (s, a) => { Log.Error("UI", a.Exception); a.Handled = true; };
            // 30 frames per second looks smooth at this size and halves the drawing work.
            Timeline.DesiredFrameRateProperty.OverrideMetadata(typeof(Timeline), new FrameworkPropertyMetadata(30));

            new NotchWindow(new AppServices(Settings.Load(Settings.DefaultPath))).Show();
            Installer.CloseWhenAsked(() => Dispatcher.BeginInvoke(new Action(() => { MainWindow?.Close(); Shutdown(); })));
        }
    }

    /// <summary>Small error log beside the exe. Never pass user content (clipboard text, prompts) to it.</summary>
    public static class Log
    {
        private static readonly object Gate = new object();
        private static string _last;

        public static void Error(string area, Exception ex)
        {
            var line = area + ": " + ex.GetType().Name + " at " + (ex.TargetSite?.DeclaringType?.Name ?? "?") + "." + (ex.TargetSite?.Name ?? "?");
            lock (Gate)
            {
                if (line == _last) return; // a poll that keeps failing must not fill the disk
                _last = line;
                try { File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "errors.log"), DateTime.Now.ToString("s") + " " + line + Environment.NewLine); }
                catch (Exception io) when (io is IOException || io is UnauthorizedAccessException) { }
            }
        }
    }
}
