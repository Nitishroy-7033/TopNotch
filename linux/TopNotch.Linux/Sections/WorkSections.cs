using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using TopNotch.Services;
using TopNotch.Shell;

namespace TopNotch.Sections
{
    public class GitSection : ListSection
    {
        private readonly GitService _git;
        public GitSection(GitService git) : base("None of your recent AI sessions is in a Git repository.") { _git = git; }

        protected override string Signature() => _git.Missing + string.Join("|", _git.Repos.Select(r => r.Folder + r.Branch + r.Summary));

        protected override IEnumerable<UIElement> Rows()
        {
            if (_git.Missing) yield return new Border { Padding = new Thickness(10, 7, 10, 7), Child = Ui.Text("Git is not installed.", true) };
            foreach (var r in _git.Repos)
            {
                var repo = r;
                var icon = Ui.Icon(Glyph.Git);
                if (repo.Changed > 0) icon.Colored("Need");
                yield return Ui.Button("Row", Ui.RowContent(icon, Ui.TwoLines(repo.Name, repo.Branch, repo.Summary), Ui.Icon(Glyph.Folder)), "Open folder of " + repo.Name,
                    () => { if (Directory.Exists(repo.Folder)) Desktop.Open(repo.Folder); });
            }
        }
    }

    public class ServersSection : ListSection
    {
        private readonly ServerService _servers;
        private readonly DispatcherTimer _forget = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        private int _asked;

        public ServersSection(ServerService servers) : base("No development servers are running.")
        {
            _servers = servers;
            _forget.Tick += (s, e) => { _forget.Stop(); _asked = 0; Refresh(); };
        }

        protected override string Signature() => _asked + string.Join("|", _servers.Servers.Select(s => s.Pid + s.Name + string.Join(",", s.Ports)));

        protected override IEnumerable<UIElement> Rows()
        {
            foreach (var x in _servers.Servers)
            {
                var s = x;
                var buttons = new StackPanel { Orientation = Orientation.Horizontal };
                buttons.Children.Add(Ui.Button("Pill", "Open", "Open " + s.Name + " in the browser", () => _servers.Open(s)));
                if (s.CanStop)
                {
                    var sure = _asked == s.Pid;
                    var stop = Ui.Button("Pill", sure ? "Stop now?" : "Stop", (sure ? "Confirm stop " : "Stop ") + s.Name, () => Stop(s));
                    stop.Margin = new Thickness(6, 0, 0, 0);
                    if (sure) { stop.SetResourceReference(BackgroundProperty, "Need"); stop.SetResourceReference(ForegroundProperty, "On"); }
                    buttons.Children.Add(stop);
                }
                var icon = Ui.Icon(Glyph.Server);
                icon.Colored("Done");
                yield return new Border { Padding = new Thickness(10, 6, 10, 6), Child = Ui.RowContent(icon, Ui.TwoLines(s.Name, s.Program, "localhost:" + string.Join(", ", s.Ports)), buttons) };
            }
        }

        /// <summary>The first click asks, the second one stops. Stopping can lose unsaved work in that program.</summary>
        private void Stop(DevServer s)
        {
            _forget.Stop();
            if (_asked != s.Pid) { _asked = s.Pid; _forget.Start(); Refresh(); return; }
            _asked = 0;
            _servers.Stop(s);
            Refresh();
            _servers.Poll();
        }
    }

    public class TraySection : ListSection
    {
        private readonly TrayService _tray;
        public TraySection(TrayService tray) : base("Drop files here, then drag them into another app.") { _tray = tray; }

        /// <summary>True while the user drags something out, so the notch stays open and ignores its own files.</summary>
        public bool Dragging { get; private set; }

        protected override string Signature() => string.Join("|", _tray.Items.Select(p => p + TrayService.Exists(p)));

        protected override IEnumerable<UIElement> Rows()
        {
            foreach (var p in _tray.Items)
            {
                var path = p;
                var there = TrayService.Exists(path);
                var remove = Ui.Button("Ctl", Glyph.Close, "Remove " + Path.GetFileName(path) + " from the tray", () => _tray.Remove(path));
                remove.Width = remove.Height = 26; remove.FontSize = 10;
                var row = Ui.Button("Row", Ui.RowContent(Ui.Icon(Directory.Exists(path) ? Glyph.Folder : Glyph.Text), Ui.TwoLines(Path.GetFileName(path.TrimEnd('/')), "", there ? Path.GetDirectoryName(path) ?? path : "File not found"), new Border()), "Show " + Path.GetFileName(path) + " in its folder",
                    () => { if (TrayService.Exists(path)) Desktop.ShowInFolder(path); });
                if (there) MakeDragSource(row, () => new[] { path }); else row.Opacity = .5;
                var line = new DockPanel();
                DockPanel.SetDock(remove, Dock.Right);
                line.Children.Add(remove);
                line.Children.Add(row);
                yield return line;
            }
            if (_tray.Items.Count == 0) yield break;
            var foot = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 4) };
            if (_tray.Items.Count > 1)
            {
                var all = Ui.Button("Pill", "Drag all from here", "Drag all files", () => { });
                MakeDragSource(all, () => _tray.Items.Where(TrayService.Exists).ToArray());
                all.Margin = new Thickness(0, 0, 6, 0);
                foot.Children.Add(all);
            }
            foot.Children.Add(Ui.Button("Pill", "Clear all", "Clear the tray. Your files are not deleted", _tray.Clear));
            yield return foot;
        }

        private void MakeDragSource(Button b, Func<string[]> files)
        {
            PointerPressedEventArgs from = null;
            b.AddHandler(PointerPressedEvent, (s, e) => from = e.GetCurrentPoint(this).Properties.IsLeftButtonPressed ? e : null, RoutingStrategies.Tunnel);
            b.AddHandler(PointerReleasedEvent, (s, e) => from = null, RoutingStrategies.Tunnel);
            b.AddHandler(PointerMovedEvent, async (s, e) =>
            {
                if (from == null) return;
                var d = e.GetPosition(this) - from.GetPosition(this);
                if (Math.Abs(d.X) < 5 && Math.Abs(d.Y) < 5) return;
                var press = from;
                from = null;
                Dragging = true;
                try
                {
                    var data = new DataTransfer();
                    var disk = TopLevel.GetTopLevel(this).StorageProvider;
                    foreach (var path in files())
                    {
                        IStorageItem item = Directory.Exists(path) ? await disk.TryGetFolderFromPathAsync(path) : await disk.TryGetFileFromPathAsync(path);
                        if (item != null) data.Add(DataTransferItem.CreateFile(item));
                    }
                    // Copy or link only. "Move" would let the other app take the original file away.
                    if (data.Items.Count > 0) await DragDrop.DoDragDropAsync(press, data, DragDropEffects.Copy | DragDropEffects.Link);
                }
                catch (Exception ex) { Log.Error("Tray", ex); }
                finally { Dragging = false; }
            }, RoutingStrategies.Tunnel);
        }
    }
}
