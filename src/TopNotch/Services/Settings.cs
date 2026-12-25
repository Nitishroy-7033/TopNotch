using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace TopNotch.Services
{
    /// <summary>User choices, kept in one JSON file beside the exe so the app stays portable.</summary>
    public class Settings
    {
        public const int MaxWidgets = 3;
        public static readonly string[] AllWidgets = { "music", "timer", "clip", "ai", "git", "servers", "tray", "robot", "call", "controls" };
        public static readonly string[] Positions = { "top", "top-left", "top-right", "left", "right", "bottom-left", "bottom", "bottom-right" };
        public static string DefaultPath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");

        public List<string> Widgets { get; set; } = new List<string> { "music", "robot", "ai" };
        public string Theme { get; set; } = "black";
        public string Accent { get; set; } = "plain";
        public string Size { get; set; } = "normal";
        public string Transparency { get; set; } = "solid";
        public string RobotColor { get; set; } = "white";
        public string Clock { get; set; } = "windows";
        public bool ShowDate { get; set; }
        public string OpenWith { get; set; } = "hover";
        public int HoverMs { get; set; } = 100;
        /// <summary>Windows name of the screen. Empty means the main one.</summary>
        public string Screen { get; set; } = "";
        public List<string> HiddenTabs { get; set; } = new List<string>();
        public string AlertTime { get; set; } = "normal";
        public bool Sound { get; set; } = true;
        public bool ShowRobot { get; set; } = true;
        public bool RobotPlays { get; set; } = true;
        public bool AlertAi { get; set; } = true;
        public bool AlertTimer { get; set; } = true;
        public bool AlertCall { get; set; } = true;
        public bool PreviewSong { get; set; } = true;
        public bool PreviewCopy { get; set; } = true;
        /// <summary>Where the notch sits: an edge, or an edge and a screen corner.</summary>
        public string Position { get; set; } = "top";
        public string Rounding { get; set; } = "normal";
        /// <summary>"start" is the left corner, or the top one on the left and right edges.</summary>
        public string Corners { get; set; } = "both";
        /// <summary>A thin line until the mouse comes to it.</summary>
        public bool AutoHide { get; set; }
        public string InFullScreen { get; set; } = "line";
        /// <summary>Only read from files of the version before. InFullScreen replaces it.</summary>
        public bool? HideInFullScreen { get; set; }
        public int TimerMinutes { get; set; } = 25;
        public int FocusMinutes { get; set; } = 25;
        public int BreakMinutes { get; set; } = 5;
        public int FocusRounds { get; set; } = 4;
        /// <summary>Paths of the files in the tray.</summary>
        public List<string> Tray { get; set; } = new List<string>();

        [ScriptIgnore] public string FilePath { get; private set; }

        public static Settings Load(string path)
        {
            Settings s = null;
            try { if (File.Exists(path)) s = new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(path)); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException) { Log.Error("Settings", ex); }
            s = s ?? new Settings();
            s.FilePath = path;
            s.Widgets = (s.Widgets ?? new List<string>()).Where(AllWidgets.Contains).Distinct().Take(MaxWidgets).ToList();
            s.Theme = OneOf(s.Theme, "black", "graphite", "midnight", "forest", "light", "windows");
            s.Accent = OneOf(s.Accent, "plain", "blue", "teal", "green", "purple", "pink", "orange");
            s.Size = OneOf(s.Size, "normal", "small", "large");
            s.Transparency = OneOf(s.Transparency, "solid", "slight", "more");
            s.RobotColor = OneOf(s.RobotColor, "white", "accent");
            s.Clock = OneOf(s.Clock, "windows", "12", "24");
            s.OpenWith = OneOf(s.OpenWith, "hover", "click");
            s.AlertTime = OneOf(s.AlertTime, "normal", "short", "long");
            s.Position = OneOf(s.Position, Positions);
            s.Rounding = OneOf(s.Rounding, "normal", "none", "small", "large");
            s.Corners = OneOf(s.Corners, "both", "start", "end");
            s.InFullScreen = OneOf(s.HideInFullScreen == false ? "show" : s.InFullScreen, "line", "hide", "show");
            s.HideInFullScreen = null;
            s.Screen = s.Screen ?? "";
            s.HoverMs = Math.Max(50, Math.Min(2000, s.HoverMs));
            s.FocusRounds = Math.Max(1, Math.Min(12, s.FocusRounds));
            s.HiddenTabs = (s.HiddenTabs ?? new List<string>()).Where(t => Enum.TryParse(t, out Section x) && CanHide(x)).Distinct().ToList();
            s.TimerMinutes = Limit(s.TimerMinutes); s.FocusMinutes = Limit(s.FocusMinutes); s.BreakMinutes = Limit(s.BreakMinutes);
            s.Tray = (s.Tray ?? new List<string>()).Where(p => !string.IsNullOrWhiteSpace(p) && p.IndexOfAny(Path.GetInvalidPathChars()) < 0).Take(TrayService.MaxItems).ToList();
            return s;
        }

        /// <summary>The first option is the normal one and replaces unknown values.</summary>
        private static string OneOf(string value, params string[] options) => options.Contains(value) ? value : options[0];
        private static int Limit(int minutes) => Math.Max(1, Math.Min(180, minutes));

        /// <summary>Raised after a choice on the settings page.</summary>
        public event Action Applied;
        public void Apply() { Save(); Applied?.Invoke(); }

        /// <summary>Back to the first values. Home widgets and the file tray are the user's content, so they stay.</summary>
        public void Reset()
        {
            var fresh = new Settings();
            foreach (var p in typeof(Settings).GetProperties())
                if (p.GetSetMethod() != null && !p.GetGetMethod().IsStatic && p.Name != nameof(Widgets) && p.Name != nameof(Tray)) p.SetValue(this, p.GetValue(fresh));
        }

        public static bool CanHide(Section s) => s != Section.Home && s != Section.Settings;
        public bool Shows(Section s) => !HiddenTabs.Contains(s.ToString());
        [ScriptIgnore] public double Scale => Size == "small" ? .85 : Size == "large" ? 1.2 : 1;
        /// <summary>The screen edge the notch hangs from: top, bottom, left or right.</summary>
        [ScriptIgnore] public string Edge => Position.Split('-')[0];
        [ScriptIgnore] public bool OnSide => Position == "left" || Position == "right";
        [ScriptIgnore] public double Round => Rounding == "none" ? 0 : Rounding == "small" ? .5 : Rounding == "large" ? 1.4 : 1;
        /// <summary>In a screen corner one side lies on the screen edge. It stays square and the free side is round.</summary>
        public (bool Start, bool End) RoundedSides() =>
            Position.EndsWith("-left") ? (false, true) : Position.EndsWith("-right") ? (true, false) : (Corners != "end", Corners != "start");
        [ScriptIgnore] public double Opacity => Transparency == "slight" ? .88 : Transparency == "more" ? .75 : 1;

        public double AlertMilliseconds(Alert a) => a.Milliseconds * (AlertTime == "short" ? .6 : AlertTime == "long" ? 2 : 1);

        /// <summary>The date needs the room of the timer, so it shows only when no timer does.</summary>
        public string ClockText(DateTime now, bool timerShown)
        {
            var invariant = System.Globalization.CultureInfo.InvariantCulture;
            var time = Clock == "12" ? now.ToString("h:mm tt", invariant) : Clock == "24" ? now.ToString("HH:mm", invariant) : now.ToShortTimeString();
            return ShowDate && !timerShown ? now.ToString("d MMM") + "  " + time : time;
        }

        public void Save()
        {
            try { File.WriteAllText(FilePath, new JavaScriptSerializer().Serialize(this)); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Log.Error("Settings", ex); }
        }

        public bool Allows(AlertKind kind)
        {
            switch (kind)
            {
                case AlertKind.AiNeedsYou:
                case AlertKind.AiFinished: return AlertAi;
                case AlertKind.TimerFinished: return AlertTimer;
                case AlertKind.CallStarted: return AlertCall;
                case AlertKind.SongChanged: return PreviewSong;
                default: return PreviewCopy;
            }
        }
    }
}
