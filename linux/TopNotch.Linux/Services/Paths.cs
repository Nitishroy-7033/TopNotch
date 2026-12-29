namespace TopNotch.Services
{
    /// <summary>The standard folders of a Linux desktop. The app folder itself can be read-only.</summary>
    public static class Paths
    {
        private static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        private static string Base(string variable, string otherwise) => Environment.GetEnvironmentVariable(variable) is { Length: > 0 } p && Path.IsPathRooted(p) ? p : Path.Combine(Home, otherwise);

        public static string Config => Base("XDG_CONFIG_HOME", ".config");
        public static string Settings => Path.Combine(Config, "topnotch", "settings.json");
        public static string ErrorLog => Path.Combine(Base("XDG_STATE_HOME", ".local/state"), "topnotch", "errors.log");
        /// <summary>Private to this user and cleared at log-out.</summary>
        public static string Lock => Path.Combine(Base("XDG_RUNTIME_DIR", ".cache"), "topnotch.lock");
    }
}

namespace TopNotch
{
    /// <summary>Small error log. Never pass user content (clipboard text, prompts) to it.</summary>
    public static class Log
    {
        private static readonly object Gate = new();
        private static string _last;

        public static void Error(string area, Exception ex)
        {
            var line = area + ": " + ex.GetType().Name + " at " + (ex.TargetSite?.DeclaringType?.Name ?? "?") + "." + (ex.TargetSite?.Name ?? "?");
            lock (Gate)
            {
                if (line == _last) return; // a poll that keeps failing must not fill the disk
                _last = line;
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(Services.Paths.ErrorLog));
                    File.AppendAllText(Services.Paths.ErrorLog, DateTime.Now.ToString("s") + " " + line + Environment.NewLine);
                }
                catch (Exception io) when (io is IOException or UnauthorizedAccessException) { }
            }
        }
    }
}
