using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace TopNotch.Services
{
    public class ClipItem
    {
        public string Text;
        public BitmapSource Image;
        public DateTime At;
        public bool IsLink => Text != null && Uri.TryCreate(Text.Trim(), UriKind.Absolute, out var u) && (u.Scheme == "http" || u.Scheme == "https");
        /// <summary>First part of the text on one line, for lists.</summary>
        public string Preview => Text == null
            ? $"Image, {Image.PixelWidth} x {Image.PixelHeight}"
            : string.Join(" ", Text.Substring(0, Math.Min(Text.Length, 300)).Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>The last 50 items, in memory only. Nothing here may ever be written to disk or logged.</summary>
    public class ClipHistory
    {
        public const int MaxItems = 50;
        public const int MaxImages = 5; // a full-screen image is about 8 MB
        public const int MaxTextLength = 1000000;
        private readonly List<ClipItem> _items = new List<ClipItem>();

        public IReadOnlyList<ClipItem> Items => _items;

        public bool Add(ClipItem item)
        {
            if (item.Text != null)
            {
                if (item.Text.Length > MaxTextLength || string.IsNullOrWhiteSpace(item.Text)) return false;
                _items.RemoveAll(i => i.Text == item.Text);
            }
            _items.Insert(0, item);
            foreach (var old in _items.Where(i => i.Image != null).Skip(MaxImages).ToList()) _items.Remove(old);
            if (_items.Count > MaxItems) _items.RemoveRange(MaxItems, _items.Count - MaxItems);
            return true;
        }

        public void MoveToTop(ClipItem item, DateTime now) { if (_items.Remove(item)) { item.At = now; _items.Insert(0, item); } }
        public void Clear() => _items.Clear();
    }

    public class ClipboardService
    {
        private readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
        private ClipItem _justCopied;
        private bool _reading;

        public ClipHistory History { get; } = new ClipHistory();
        public event Action Changed;
        public event Action<ClipItem> Copied;

        /// <summary>Password managers mark secrets with these formats. Such content is not even read.</summary>
        public static bool IsPrivate(IDataObject data)
        {
            if (data.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing", false) || data.GetDataPresent("Clipboard Viewer Ignore", false)) return true;
            if (!data.GetDataPresent("CanIncludeInClipboardHistory", false)) return false;
            // The value is a number where 0 means "keep out". If it cannot be read, keep the item out.
            return !(data.GetData("CanIncludeInClipboardHistory", false) is MemoryStream m) || m.ReadByte() <= 0;
        }

        public async void OnClipboardChanged()
        {
            if (_reading) return; // one copy can raise several messages
            _reading = true;
            try
            {
                await System.Threading.Tasks.Task.Delay(60);
                for (var attempt = 0; attempt < 5; attempt++)
                {
                    try { Read(); return; }
                    catch (ExternalException) { await System.Threading.Tasks.Task.Delay(80); } // another app holds the clipboard
                    catch (OutOfMemoryException) { return; } // WPF reports a broken bitmap this way
                }
            }
            catch (Exception ex) { Log.Error("Clipboard", ex); }
            finally { _reading = false; }
        }

        private void Read()
        {
            var data = Clipboard.GetDataObject();
            if (data == null || IsPrivate(data)) return;
            if (_justCopied != null) { History.MoveToTop(_justCopied, DateTime.Now); _justCopied = null; Changed?.Invoke(); return; }

            var item = new ClipItem { At = DateTime.Now };
            if (Clipboard.ContainsText()) item.Text = Clipboard.GetText();
            else if (Clipboard.ContainsImage())
            {
                item.Image = Clipboard.GetImage();
                if (item.Image == null) return;
                if (item.Image.CanFreeze) item.Image.Freeze();
            }
            else return;
            if (!History.Add(item)) return;
            Changed?.Invoke();
            Copied?.Invoke(item);
        }

        public bool CopyBack(ClipItem item)
        {
            _justCopied = item;
            try
            {
                if (item.Text != null) Clipboard.SetDataObject(item.Text, true); else Clipboard.SetImage(item.Image);
                return true;
            }
            catch (ExternalException) { _justCopied = null; return false; }
        }

        public void Clear() { History.Clear(); Changed?.Invoke(); }
    }
}
