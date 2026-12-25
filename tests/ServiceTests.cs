using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TopNotch.Services;

namespace TopNotch.Tests
{
    public static class ServiceTests
    {
        private static ClipItem Clip(string t) => new ClipItem { Text = t, At = DateTime.Now };
        private static ClipItem Picture() => new ClipItem { Image = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, new byte[4], 4) };

        [Test] public static void Timer_counts_down_and_finishes_once()
        {
            var now = new DateTime(2026, 1, 1); var done = 0;
            var t = new TimerService(5, () => now);
            t.Finished += () => done++;
            t.Toggle(); now = now.AddMinutes(1); t.Tick();
            Check.Equal("04:00", t.Text);
            now = now.AddHours(2); t.Tick(); t.Tick(); // for example after sleep
            Check.Equal(1, done); Check.Equal("00:00", t.Text); Check.True(!t.Running, "should stop");
        }
        [Test] public static void Timer_pause_keeps_time_left()
        {
            var now = new DateTime(2026, 1, 1); var t = new TimerService(5, () => now);
            t.Toggle(); now = now.AddMinutes(2); t.Toggle(); now = now.AddMinutes(30);
            Check.Equal("03:00", t.Text); Check.True(t.Started, "paused timer is still started");
            t.Toggle(); now = now.AddMinutes(1); Check.Equal("02:00", t.Text);
            t.Reset(); Check.Equal("05:00", t.Text); Check.True(!t.Started, "reset timer is not started");
        }
        [Test] public static void Clipboard_keeps_50_newest_first()
        {
            var h = new ClipHistory();
            for (var i = 0; i < 60; i++) h.Add(Clip("t" + i));
            Check.Equal(50, h.Items.Count); Check.Equal("t59", h.Items[0].Text);
        }
        [Test] public static void Clipboard_repeat_moves_to_top()
        {
            var h = new ClipHistory(); h.Add(Clip("a")); h.Add(Clip("b")); h.Add(Clip("a"));
            Check.Equal("a,b", string.Join(",", h.Items.Select(i => i.Text)));
        }
        [Test] public static void Clipboard_limits_images_and_ignores_blank()
        {
            var h = new ClipHistory(); h.Add(Clip("keep"));
            for (var i = 0; i < 9; i++) h.Add(Picture());
            Check.Equal(ClipHistory.MaxImages + 1, h.Items.Count); Check.True(!h.Add(Clip("  \n")), "blank text");
        }
        [Test] public static void Clipboard_skips_private_content()
        {
            var plain = new DataObject(DataFormats.UnicodeText, "x");
            Check.True(!ClipboardService.IsPrivate(plain), "plain text is allowed");
            foreach (var f in new[] { "ExcludeClipboardContentFromMonitorProcessing", "Clipboard Viewer Ignore" })
            { var d = new DataObject(DataFormats.UnicodeText, "x"); d.SetData(f, "1"); Check.True(ClipboardService.IsPrivate(d), f); }
            foreach (var allowed in new[] { 0, 1 })
            {
                var d = new DataObject(DataFormats.UnicodeText, "x"); d.SetData("CanIncludeInClipboardHistory", new MemoryStream(BitConverter.GetBytes(allowed)));
                Check.Equal(allowed == 0, ClipboardService.IsPrivate(d), "history flag " + allowed);
            }
        }
        [Test] public static void Clipboard_finds_links() { Check.True(Clip("https://example.com/a").IsLink, "link"); Check.True(!Clip("C:\\a").IsLink, "path is not a link"); }

        [Test] public static void Alerts_open_their_own_section()
        {
            var want = new Dictionary<AlertKind, Section> { [AlertKind.AiNeedsYou] = Section.Ai, [AlertKind.AiFinished] = Section.Ai, [AlertKind.TimerFinished] = Section.Timer, [AlertKind.CallStarted] = Section.Calls, [AlertKind.SongChanged] = Section.Music, [AlertKind.TextCopied] = Section.Clipboard };
            foreach (AlertKind k in Enum.GetValues(typeof(AlertKind))) Check.Equal(want[k], new Alert(k, "", "").Target, k.ToString());
        }
        [Test] public static void Alerts_wait_while_blocked_but_previews_do_not()
        {
            var q = new AlertQueue();
            Check.True(!q.Push(new Alert(AlertKind.TextCopied, "c", ""), true), "blocked"); Check.True(!q.Push(new Alert(AlertKind.TimerFinished, "t", ""), true), "blocked");
            Check.Equal("t", q.Next(false)?.Title); Check.True(q.Next(false) == null, "preview was dropped");
        }
        [Test] public static void Alerts_preview_never_replaces_important()
        {
            var q = new AlertQueue();
            Check.True(q.Push(new Alert(AlertKind.SongChanged, "s", ""), false), "shown"); Check.True(q.Push(new Alert(AlertKind.AiNeedsYou, "a", ""), false), "replaces preview");
            Check.True(!q.Push(new Alert(AlertKind.TextCopied, "c", ""), false), "must not replace"); Check.Equal("a", q.Current.Title);
        }
        [Test] public static void Alerts_seen_section_is_not_repeated()
        {
            var q = new AlertQueue(); q.Push(new Alert(AlertKind.AiFinished, "a", ""), true); q.Push(new Alert(AlertKind.TimerFinished, "t", ""), true);
            q.Seen(Section.Ai); Check.Equal("t", q.Next(false).Title);
        }
        [Test] public static void Settings_survive_a_restart_and_bad_files()
        {
            var f = Path.Combine(Program.TempDir(), "settings.json");
            var s = Settings.Load(f); s.Widgets = new List<string> { "timer", "nonsense", "timer", "clip" }; s.PreviewSong = false; s.Save();
            var again = Settings.Load(f);
            Check.Equal("timer,clip", string.Join(",", again.Widgets)); Check.True(!again.Allows(AlertKind.SongChanged) && again.Allows(AlertKind.AiFinished), "switches");
            File.WriteAllText(f, "{broken"); Check.Equal(3, Settings.Load(f).Widgets.Count);
        }
        [Test] public static void Calls_alert_only_for_new_use()
        {
            var c = new CallService(); var started = new List<string>(); c.Started += d => started.Add(d.App);
            DeviceUse Use(string id) => new DeviceUse { Id = id, App = id, Mic = true };
            c.Apply(new List<DeviceUse> { Use("old") }); c.Apply(new List<DeviceUse> { Use("old"), Use("new") }); c.Apply(new List<DeviceUse> { Use("new") });
            Check.Equal("new", string.Join(",", started)); Check.Equal("Microsoft Teams", CallService.FriendlyName("MSTeams_8wekyb3d8bbwe", false));
        }
    }
}
