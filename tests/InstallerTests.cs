using System;
using System.IO;
using Microsoft.Win32;
using TopNotch.Services;

namespace TopNotch.Tests
{
    public static class InstallerTests
    {
        [Test] public static void Only_a_file_named_setup_installs()
        {
            Check.True(Installer.IsSetup(@"C:\d\TopNotch-Setup.exe"), "setup"); Check.True(Installer.IsSetup(@"C:\d\topnotch-setup (1).exe"), "second download");
            Check.True(!Installer.IsSetup(@"C:\setup\TopNotch.exe"), "a folder name does not count");
        }

        [Test] public static void Install_update_and_uninstall()
        {
            var root = Program.TempDir();
            string folder = Path.Combine(root, "app folder"), link = Path.Combine(root, "Notch.lnk"), key = @"Software\TopNotchTests\" + Guid.NewGuid().ToString("N");
            var i = new Installer(folder, link, key);
            try
            {
                i.Install(Program.Put(root, "one.exe", "first"));
                Check.Equal("first", File.ReadAllText(i.Installed)); Check.True(File.Exists(link), "shortcut");
                using (var k = Registry.CurrentUser.OpenSubKey(key)) Check.Equal("\"" + i.Installed + "\" --uninstall", (string)k.GetValue("UninstallString"));

                Program.Put(folder, "settings.json", "mine"); Program.Put(folder, "other.txt", "not ours");
                i.Install(Program.Put(root, "two.exe", "second"));
                Check.Equal("second", File.ReadAllText(i.Installed)); Check.Equal("mine", File.ReadAllText(Path.Combine(folder, "settings.json")), "settings after an update");

                i.Uninstall();
                Check.True(!File.Exists(link) && !File.Exists(Path.Combine(folder, "settings.json")), "shortcut and settings are gone");
                Check.True(File.Exists(Path.Combine(folder, "other.txt")), "other files stay");
                using (var k = Registry.CurrentUser.OpenSubKey(key)) Check.True(k == null, "not listed in Windows any more");
            }
            finally { Registry.CurrentUser.DeleteSubKeyTree(@"Software\TopNotchTests", false); }
        }
    }
}
