using TopNotch.Services;

namespace TopNotch
{
    internal static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            // On a Wayland desktop this is XWayland, which lets the notch choose its own place. Plain Wayland does not.
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY")))
            {
                Console.Error.WriteLine("TopNotch needs X11 or XWayland, but DISPLAY is not set.");
                return 1;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Paths.Lock));
            FileStream only;
            try { only = new FileStream(Paths.Lock, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) { Console.Error.WriteLine("TopNotch is already running."); return 0; }
            using (only) return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }

        public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect()
            // The window is small. Drawing it without the graphics card starts faster and saves memory.
            .With(new X11PlatformOptions { RenderingMode = [X11RenderingMode.Software] });
    }
}
