using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;

namespace TopNotch.Services
{
    public class ClipItem
    {
        public string Text;
        public Bitmap Image;
        public DateTime At;
        public bool IsLink => Text != null && Uri.TryCreate(Text.Trim(), UriKind.Absolute, out var u) && (u.Scheme == "http" || u.Scheme == "https");
        /// <summary>First part of the text on one line, for lists.</summary>
        public string Preview => Text == null
            ? $"Image, {Image.PixelSize.Width} x {Image.PixelSize.Height}"
            : string.Join(" ", Text[..Math.Min(Text.Length, 300)].Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>The last 50 items, in memory only. Nothing here may ever be written to disk or logged.</summary>
    public class ClipHistory
    {
        public const int MaxItems = 50;
        public const int MaxImages = 5; // a full-screen image is about 8 MB
        public const int MaxTextLength = 1000000;
        private readonly List<ClipItem> _items = new();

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
        /// <summary>Password managers add this format to secrets. Such content is not even read.</summary>
        private const string SecretFormat = "x-kde-passwordManagerHint";
        private ClipItem _justCopied;
        private bool _reading, _again;

        /// <summary>Set by the window, which owns the connection to the clipboard.</summary>
        public IClipboard Board { get; set; }
        public ClipHistory History { get; } = new();
        public event Action Changed;
        public event Action<ClipItem> Copied;

        public async void OnClipboardChanged()
        {
            if (Board == null) return;
            if (_reading) { _again = true; return; }
            _reading = true;
            try
            {
                do { _again = false; await Task.Delay(60); await Read(); } while (_again); // one copy can raise several events
            }
            catch (Exception ex) { Log.Error("Clipboard", ex); }
            finally { _reading = false; }
        }

        private async Task Read()
        {
            var formats = await Board.GetDataFormatsAsync();
            if (formats.Any(f => f.Identifier.Contains(SecretFormat, StringComparison.OrdinalIgnoreCase))) return;
            if (_justCopied != null) { History.MoveToTop(_justCopied, DateTime.Now); _justCopied = null; Changed?.Invoke(); return; }

            var item = new ClipItem { At = DateTime.Now };
            if (formats.Contains(DataFormat.Text)) item.Text = await Board.TryGetTextAsync();
            else if (formats.Contains(DataFormat.Bitmap)) item.Image = await Board.TryGetBitmapAsync();
            if (item.Text == null && item.Image == null) return;
            if (item.Text != null && History.Items.Count > 0 && History.Items[0].Text == item.Text) return; // the same copy, reported again
            if (!History.Add(item)) return;
            Changed?.Invoke();
            Copied?.Invoke(item);
        }

        public bool CopyBack(ClipItem item)
        {
            if (Board == null) return false;
            _justCopied = item;
            Write(item);
            return true;
        }

        private async void Write(ClipItem item)
        {
            try { if (item.Text != null) await Board.SetTextAsync(item.Text); else await Board.SetBitmapAsync(item.Image); }
            catch (Exception ex) { _justCopied = null; Log.Error("Clipboard", ex); }
        }

        public void Clear() { History.Clear(); Changed?.Invoke(); }
    }
}
