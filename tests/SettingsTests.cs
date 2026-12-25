using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media;
using TopNotch.Services;
using TopNotch.Shell;

namespace TopNotch.Tests
{
    public static class SettingsTests
    {
        private static string NewFile() => Path.Combine(Program.TempDir(), "settings.json");

        [Test] public static void Settings_choices_are_kept_and_bad_values_replaced()
        {
            var f = NewFile(); var s = Settings.Load(f);
            s.Theme = "forest"; s.Accent = "pink"; s.Size = "large"; s.HiddenTabs.Add("Servers"); s.FocusRounds = 2; s.Apply();
            var again = Settings.Load(f);
            Check.Equal("forest pink large 2", $"{again.Theme} {again.Accent} {again.Size} {again.FocusRounds}"); Check.True(!again.Shows(Section.Servers), "hidden tab");
            File.WriteAllText(f, "{\"Theme\":\"x\",\"Accent\":null,\"HoverMs\":-5,\"FocusRounds\":99,\"HiddenTabs\":[\"Home\",\"Settings\",\"Nope\",\"Git\"]}");
            var bad = Settings.Load(f);
            Check.Equal("black plain 50 12 Git", $"{bad.Theme} {bad.Accent} {bad.HoverMs} {bad.FocusRounds} {string.Join(",", bad.HiddenTabs)}");
            File.WriteAllText(f, "{\"RobotPlays\":false,\"TimerMinutes\":15}"); // a file from the version before
            var old = Settings.Load(f); Check.Equal("black hover normal False 15", $"{old.Theme} {old.OpenWith} {old.Size} {old.RobotPlays} {old.TimerMinutes}");
        }
        [Test] public static void Place_and_hide_choices()
        {
            var f = NewFile(); var s = Settings.Load(f);
            Check.Equal("top normal both line False", $"{s.Position} {s.Rounding} {s.Corners} {s.InFullScreen} {s.AutoHide}");
            s.Position = "bottom-right"; s.Rounding = "large"; s.Corners = "end"; s.InFullScreen = "hide"; s.AutoHide = true; s.Apply();
            s = Settings.Load(f);
            Check.Equal("bottom-right large end hide True bottom", $"{s.Position} {s.Rounding} {s.Corners} {s.InFullScreen} {s.AutoHide} {s.Edge}");
            File.WriteAllText(f, "{\"Position\":\"middle\",\"Rounding\":null,\"Corners\":\"x\",\"InFullScreen\":\"y\"}");
            s = Settings.Load(f); Check.Equal("top normal both line", $"{s.Position} {s.Rounding} {s.Corners} {s.InFullScreen}");
            // The switch of the version before: off meant that the notch stays.
            File.WriteAllText(f, "{\"HideInFullScreen\":false}"); s = Settings.Load(f); Check.Equal("show", s.InFullScreen);
            s.InFullScreen = "hide"; s.Apply(); Check.Equal("hide", Settings.Load(f).InFullScreen, "the old switch does not come back");
            File.WriteAllText(f, "{\"HideInFullScreen\":true}"); Check.Equal("line", Settings.Load(f).InFullScreen);
        }
        [Test] public static void Round_corners_follow_the_position()
        {
            var s = Settings.Load(NewFile());
            Check.Equal("(True, True)", s.RoundedSides().ToString());
            s.Corners = "start"; Check.Equal("(True, False)", s.RoundedSides().ToString());
            s.Position = "left"; Check.True(s.OnSide && s.Edge == "left", "side edge"); Check.Equal("(True, False)", s.RoundedSides().ToString());
            s.Position = "top-left"; Check.Equal("(False, True)", s.RoundedSides().ToString(), "the side on the screen edge is square");
            s.Position = "bottom-right"; s.Corners = "end"; Check.Equal("(True, False)", s.RoundedSides().ToString());
            s.Rounding = "none"; Check.Equal(0.0, s.Round);
        }
        [Test] public static void Settings_reset_keeps_widgets_and_tray()
        {
            var f = NewFile(); var s = Settings.Load(f);
            s.Theme = "light"; s.Sound = false; s.HiddenTabs.Add("Git"); s.Widgets = new List<string> { "git" }; s.Tray = new List<string> { "C:\\a.txt" };
            s.Reset(); s.Save(); s = Settings.Load(f);
            Check.Equal("black True 0 git 1", $"{s.Theme} {s.Sound} {s.HiddenTabs.Count} {s.Widgets.Single()} {s.Tray.Count}");
        }
        [Test] public static void Clock_formats()
        {
            var s = Settings.Load(NewFile()); var t = new DateTime(2026, 12, 25, 15, 7, 0);
            s.Clock = "24"; Check.Equal("15:07", s.ClockText(t, false)); s.Clock = "12"; Check.Equal("3:07 PM", s.ClockText(t, false));
            s.ShowDate = true; Check.True(s.ClockText(t, false).StartsWith("25 "), "date"); Check.Equal("3:07 PM", s.ClockText(t, true), "timer needs the room");
        }
        [Test] public static void Focus_uses_the_chosen_rounds()
        {
            var now = new DateTime(2026, 1, 1); var s = Settings.Load(NewFile()); s.FocusRounds = 2;
            var t = new TimerService(10, () => now); var f = new FocusService(t, s); var last = ""; f.Announce += (a, b) => last = a;
            f.Start(); Check.Equal("Focus 1 of 2", f.Text);
            for (var i = 0; i < 3; i++) { now = now.AddMinutes(30); t.Tick(); }
            Check.Equal("Focus session complete", last);
        }
        [Test] public static void Every_theme_is_readable()
        {
            foreach (var theme in new[] { "black", "graphite", "midnight", "forest", "light" })
                foreach (var accent in new[] { "plain", "blue", "teal", "green", "purple", "pink", "orange" })
                {
                    var c = Themes.Colors(theme, accent, true);
                    foreach (var (front, back) in new[] { ("Text", "Ink"), ("Text", "Raise2"), ("Dim", "Ink"), ("Dim", "Raise"), ("Need", "Ink"), ("Bad", "Ink"), ("Bad", "Raise"), ("On", "Need"), ("On", "Accent"), ("OnMain", "Main") })
                        Check.True(Contrast(c[front], c[back]) >= 4.5, $"{theme} {accent}: {front} on {back} is {Contrast(c[front], c[back]):0.0}");
                    foreach (var mark in new[] { "Work", "Done", "Accent" }) Check.True(Contrast(c[mark], c["Ink"]) >= 3, $"{theme} {accent}: {mark}");
                }
        }

        private static double Contrast(Color a, Color b) { double x = Light(a), y = Light(b); return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05); }
        private static double Light(Color c) => .2126 * Part(c.R) + .7152 * Part(c.G) + .0722 * Part(c.B);
        private static double Part(byte v) { var x = v / 255.0; return x <= .03928 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4); }
    }
}
