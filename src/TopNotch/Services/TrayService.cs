using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TopNotch.Services
{
    /// <summary>A list of file paths. The files stay where they are and are never copied, moved or deleted.</summary>
    public class TrayService
    {
        public const int MaxItems = 30;
        private readonly Settings _settings;
        public TrayService(Settings settings) { _settings = settings; }

        public IReadOnlyList<string> Items => _settings.Tray;
        public event Action Changed;

        public static bool Exists(string path) => File.Exists(path) || Directory.Exists(path);

        public void Add(IEnumerable<string> paths)
        {
            var list = paths.Concat(_settings.Tray).Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxItems).ToList();
            Set(list);
        }
        public void Remove(string path) => Set(_settings.Tray.Where(p => p != path).ToList());
        public void Clear() => Set(new List<string>());

        private void Set(List<string> list) { _settings.Tray = list; _settings.Save(); Changed?.Invoke(); }
    }
}
