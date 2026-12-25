using System.Reflection;
using Microsoft.Win32;

namespace TopNotch.Services
{
    /// <summary>"Start with Windows" uses the normal per-user Run list, so Task Manager shows it too.</summary>
    public static class Startup
    {
        private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Name = "TopNotch";
        private static string Command => "\"" + Assembly.GetExecutingAssembly().Location + "\"";

        public static bool Enabled
        {
            get { using (var k = Registry.CurrentUser.OpenSubKey(Run)) return (k?.GetValue(Name) as string) == Command; }
            set
            {
                using (var k = Registry.CurrentUser.CreateSubKey(Run))
                {
                    if (value) k.SetValue(Name, Command); else k.DeleteValue(Name, false);
                }
            }
        }
    }
}
