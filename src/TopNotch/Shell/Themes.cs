using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using TopNotch.Services;

namespace TopNotch.Shell
{
    /// <summary>Fills in the named colors that every part of the notch uses. The parts follow a change at once.</summary>
    public static class Themes
    {
        // Background, card, raised card, text, quiet text, lines
        private static readonly Dictionary<string, string[]> Base = new Dictionary<string, string[]>
        {
            ["black"] = new[] { "#000000", "#161618", "#232326", "#F4F4F5", "#A1A1A8", "#4A4A50" },
            ["graphite"] = new[] { "#202124", "#2C2D31", "#3A3B40", "#F4F4F5", "#B8B8C0", "#5C5D64" },
            ["midnight"] = new[] { "#0B1530", "#152145", "#213060", "#EEF2FF", "#A9B5D8", "#46568A" },
            ["forest"] = new[] { "#0C1F17", "#163026", "#214236", "#EDF7F1", "#A8C2B5", "#456B59" },
            ["light"] = new[] { "#F7F7F9", "#EBEBEF", "#DCDCE2", "#17171A", "#54545E", "#A9A9B4" }
        };
        // For dark themes, for the light theme
        private static readonly Dictionary<string, string[]> Accents = new Dictionary<string, string[]>
        {
            ["blue"] = new[] { "#6CB6FF", "#1259A8" }, ["teal"] = new[] { "#4FD1C5", "#0B6470" }, ["green"] = new[] { "#5FD38A", "#176B36" },
            ["purple"] = new[] { "#B79CFF", "#6338C4" }, ["pink"] = new[] { "#FF8FB8", "#A81F5E" }, ["orange"] = new[] { "#FFA35C", "#994000" }
        };

        public static bool WindowsIsLight
        {
            get
            {
                try { return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0) is int v && v == 1; }
                catch (Exception ex) when (ex is System.Security.SecurityException || ex is System.IO.IOException) { return false; }
            }
        }

        public static Dictionary<string, Color> Colors(string theme, string accent, bool colorRobot)
        {
            if (theme == "windows") theme = WindowsIsLight ? "light" : "black";
            var light = theme == "light";
            var b = Base[theme];
            var plain = !Accents.TryGetValue(accent, out var pair);
            var a = Of((pair ?? Accents["blue"])[light ? 1 : 0]);
            var on = light ? Color.FromRgb(255, 255, 255) : Color.FromRgb(0, 0, 0);
            return new Dictionary<string, Color>
            {
                ["Ink"] = Of(b[0]), ["Raise"] = Of(b[1]), ["Raise2"] = Of(b[2]), ["Text"] = Of(b[3]), ["Dim"] = Of(b[4]), ["Line"] = Of(b[5]),
                ["Work"] = Of(Accents["blue"][light ? 1 : 0]), ["Need"] = Of(light ? "#8F4A00" : "#FFB84D"), ["Done"] = Of(Accents["green"][light ? 1 : 0]), ["Bad"] = Of(light ? "#B3261E" : "#FF7B72"),
                ["Accent"] = a, ["On"] = on, ["Main"] = plain ? Of(b[3]) : a, ["OnMain"] = plain ? Of(b[0]) : on,
                ["RobotShell"] = colorRobot ? a : Of(light ? "#D0D7E0" : "#EEF0F2"),
                ["RobotLimb"] = colorRobot ? Color.FromRgb((byte)(a.R * .78), (byte)(a.G * .78), (byte)(a.B * .78)) : Of(light ? "#AEB8C5" : "#CFD4D9"),
                ["RobotLight"] = colorRobot ? Color.FromRgb(255, 255, 255) : a
            };
        }

        public static void Apply(Settings s)
        {
            foreach (var c in Colors(s.Theme, s.Accent, s.RobotColor == "accent"))
            {
                var brush = new SolidColorBrush(c.Value);
                brush.Freeze();
                Application.Current.Resources[c.Key] = brush;
            }
        }

        private static Color Of(string code) => (Color)ColorConverter.ConvertFromString(code);
    }
}
