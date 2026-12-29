namespace TopNotch.Services
{
    /// <summary>"Start when you log in" is a small file in the autostart folder, so GNOME Tweaks shows it too.</summary>
    public static class Startup
    {
        private static string File => Path.Combine(Paths.Config, "autostart", "topnotch.desktop");

        public static bool Enabled
        {
            get => System.IO.File.Exists(File);
            set
            {
                try
                {
                    if (!value) { System.IO.File.Delete(File); return; }
                    Directory.CreateDirectory(Path.GetDirectoryName(File));
                    var program = Environment.ProcessPath.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("$", "\\$").Replace("`", "\\`").Replace("%", "%%");
                    System.IO.File.WriteAllText(File, $"[Desktop Entry]\nType=Application\nName=TopNotch\nExec=\"{program}\"\nIcon=topnotch\nX-GNOME-Autostart-enabled=true\n");
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Log.Error("Startup", ex); }
            }
        }
    }
}
