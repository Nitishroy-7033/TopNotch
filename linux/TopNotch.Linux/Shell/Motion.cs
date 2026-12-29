namespace TopNotch.Shell
{
    /// <summary>
    /// Changes one number of a control over time. One clock drives everything and stops when nothing moves,
    /// so a resting notch costs nothing.
    /// </summary>
    public static class Motion
    {
        private sealed record Track(double Ms, bool Repeat, (double At, double Value)[] Frames, Func<double, double> Ease) { public long Start = Environment.TickCount64; }

        private static readonly Dictionary<(AvaloniaObject, AvaloniaProperty<double>), Track> Running = new();
        // 30 frames per second looks smooth at this size and halves the drawing work.
        private static readonly DispatcherTimer Clock = new(TimeSpan.FromMilliseconds(33), DispatcherPriority.Render, (_, _) => Step());

        public static void To(AvaloniaObject o, AvaloniaProperty<double> p, double to, double ms, bool outOnly = false)
        {
            var from = (double)o.GetValue(p);
            if (ms <= 0 || double.IsNaN(from) || Math.Abs(from - to) < .001) { Set(o, p, to); return; }
            Add(o, p, new Track(ms, false, [(0, from), (1, to)], outOnly ? t => 1 - Math.Pow(1 - t, 3) : t => t < .5 ? 4 * t * t * t : 1 - Math.Pow(2 - 2 * t, 3) / 2));
        }

        public static void Once(AvaloniaObject o, AvaloniaProperty<double> p, double ms, params (double, double)[] frames) => Add(o, p, new Track(ms, false, frames, Smooth));
        public static void Loop(AvaloniaObject o, AvaloniaProperty<double> p, double ms, params (double, double)[] frames) => Add(o, p, new Track(ms, true, frames, Smooth));
        public static void Set(AvaloniaObject o, AvaloniaProperty<double> p, double value) { Running.Remove((o, p)); o.SetValue(p, value); }

        private static double Smooth(double t) => (1 - Math.Cos(Math.PI * t)) / 2;

        private static void Add(AvaloniaObject o, AvaloniaProperty<double> p, Track track)
        {
            Running[(o, p)] = track;
            o.SetValue(p, track.Frames[0].Value);
            if (!Clock.IsEnabled) Clock.Start();
        }

        private static void Step()
        {
            var now = Environment.TickCount64;
            foreach (var (key, track) in Running.ToArray())
            {
                var at = (now - track.Start) / track.Ms;
                if (at >= 1 && !track.Repeat) { Set(key.Item1, key.Item2, track.Frames[^1].Value); continue; }
                key.Item1.SetValue(key.Item2, Value(track, at % 1));
            }
            if (Running.Count == 0) Clock.Stop();
        }

        private static double Value(Track track, double at)
        {
            var f = track.Frames;
            var i = 1;
            while (i < f.Length - 1 && f[i].At < at) i++;
            var part = Math.Clamp((at - f[i - 1].At) / (f[i].At - f[i - 1].At), 0, 1);
            return f[i - 1].Value + (f[i].Value - f[i - 1].Value) * track.Ease(part);
        }
    }
}
