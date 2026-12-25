using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using TopNotch.Shell;

namespace TopNotch.Robot
{
    /// <summary>
    /// Gives the robot its habits: blinking, looking around, and coming out to play.
    /// It only moves inside the small notch. It must never change the notch's size.
    /// </summary>
    public class RobotLife
    {
        private static readonly Random Dice = new Random();
        private readonly RobotView _bot;
        private readonly TranslateTransform _move, _time;
        private readonly ScaleTransform _scale;
        private readonly UIElement _timerText;
        private readonly DispatcherTimer _blink = new DispatcherTimer(), _look = new DispatcherTimer(), _play = new DispatcherTimer(), _step = new DispatcherTimer();
        private readonly Queue<(double Ms, Action Do)> _script = new Queue<(double, Action)>();
        private Native.Point _cursor;
        private DateTime _cursorMoved, _glanced;
        private double _x, _y;
        private bool _paused;

        public RobotLife(RobotView bot, TranslateTransform move, ScaleTransform scale, TranslateTransform time, UIElement timerText)
        {
            _bot = bot; _move = move; _scale = scale; _time = time; _timerText = timerText;
            _blink.Tick += (s, e) => { foreach (var r in Robots()) r.Blink(); _blink.Interval = Seconds(2.2 + Dice.NextDouble() * 3); };
            _look.Interval = TimeSpan.FromMilliseconds(120);
            _look.Tick += (s, e) => Look();
            _play.Tick += (s, e) => { _play.Interval = NextPlay(); if (!IsPlaying && CanPlay() && SystemParameters.ClientAreaAnimation) Play(Pick()); };
            _step.Tick += (s, e) => NextStep();
        }

        public Func<bool> CanPlay { get; set; } = () => true;
        public Func<bool> HasMusic { get; set; } = () => false;
        /// <summary>Other robots on screen now. They share the blinks and glances.</summary>
        public RobotView[] Extra { get; set; } = new RobotView[0];
        public bool IsPlaying { get; private set; }

        public bool Paused
        {
            get => _paused;
            set { _paused = value; if (value) Stop(); else Start(); }
        }

        public void Start() { _blink.Interval = Seconds(2); _play.Interval = NextPlay(); _blink.Start(); _look.Start(); _play.Start(); }
        public void Stop() { _blink.Stop(); _look.Stop(); _play.Stop(); Rest(); }

        public void Play(Mood act)
        {
            Rest();
            IsPlaying = true;
            _bot.Play(Mood.Walk);
            _bot.ShowBody(true, true);
            To(_move, TranslateTransform.XProperty, 92, 800); To(_move, TranslateTransform.YProperty, -9, 800);
            Scale(.6, 800);
            To(_time, TranslateTransform.XProperty, 62, 500);
            _timerText.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, Ms(200)));
            _script.Enqueue((820, () =>
            {
                _bot.Play(act, act != Mood.Nap && act != Mood.Throw);
                if (act == Mood.Throw) Bump();
            }));
            _script.Enqueue((3800, () => { _bot.Play(Mood.Walk); GoHome(800); }));
            _script.Enqueue((800, Rest));
            NextStep();
        }

        /// <summary>Straight back to the resting eyes, for example when the notch opens.</summary>
        public void Rest()
        {
            _step.Stop();
            _script.Clear();
            _pending = null;
            IsPlaying = false;
            _bot.Play(Mood.Calm);
            GoHome(0);
            _bot.ShowBody(false, false);
        }

        /// <summary>The user clicked a robot in the open notch.</summary>
        public void Poke(RobotView robot)
        {
            robot.Play(new[] { Mood.Wave, Mood.Jump, Mood.Dance }[Dice.Next(3)], true);
            var end = new DispatcherTimer { Interval = Seconds(2.2) };
            end.Tick += (s, e) => { end.Stop(); robot.Play(Mood.Calm); };
            end.Start();
        }

        private void GoHome(double ms)
        {
            To(_move, TranslateTransform.XProperty, 4, ms); To(_move, TranslateTransform.YProperty, -8, ms);
            Scale(.82, ms);
            To(_time, TranslateTransform.XProperty, 0, ms * .6);
            _bot.ShowBody(false, true);
            _timerText.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, Ms(200)));
        }

        /// <summary>The clock moves a little each time the ball reaches it.</summary>
        private void Bump()
        {
            var a = new DoubleAnimationUsingKeyFrames { Duration = Ms(1100), RepeatBehavior = RepeatBehavior.Forever };
            foreach (var (at, x) in new[] { (0.0, 62.0), (.3, 62.0), (.4, 66.0), (.6, 62.0), (1.0, 62.0) }) a.KeyFrames.Add(new LinearDoubleKeyFrame(x, KeyTime.FromPercent(at)));
            _time.BeginAnimation(TranslateTransform.XProperty, a);
        }

        private void NextStep()
        {
            _step.Stop();
            if (_pending != null) { var run = _pending; _pending = null; run(); }
            if (_script.Count == 0) return;
            var next = _script.Dequeue();
            _pending = next.Do;
            _step.Interval = TimeSpan.FromMilliseconds(next.Ms);
            _step.Start();
        }
        private Action _pending;

        private void Look()
        {
            if (Native.GetCursorPos(out var c) && (c.X != _cursor.X || c.Y != _cursor.Y))
            {
                _cursor = c; _cursorMoved = DateTime.UtcNow;
                if (PresentationSource.FromVisual(_bot) == null || !_bot.IsVisible && Extra.All(r => r == null || !r.IsVisible)) return;
                var see = Robots().FirstOrDefault(r => r.IsVisible);
                if (see == null) return;
                var at = see.PointToScreen(new Point(32, 25));
                double dx = c.X - at.X, dy = c.Y - at.Y, d = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)), m = Math.Min(1, d / 120);
                LookAt(dx / d * 3.4 * m, dy / d * 2.6 * m);
            }
            else if (DateTime.UtcNow - _cursorMoved > Seconds(2.5) && DateTime.UtcNow - _glanced > Seconds(4))
            {
                _glanced = DateTime.UtcNow;
                LookAt(new[] { -3.4, 0, 0, 3.4 }[Dice.Next(4)], new[] { -1, 0, 1.5 }[Dice.Next(3)]);
            }
        }

        private void LookAt(double x, double y)
        {
            if (Math.Abs(x - _x) + Math.Abs(y - _y) < .3) return;
            _x = x; _y = y;
            foreach (var r in Robots()) r.LookAt(x, y);
        }

        private IEnumerable<RobotView> Robots() => new[] { _bot }.Concat(Extra.Where(r => r != null));
        private Mood Pick() { var acts = HasMusic() ? new[] { Mood.Dance, Mood.Wave, Mood.Throw, Mood.Jump } : new[] { Mood.Wave, Mood.Throw, Mood.Jump, Mood.Nap }; return acts[Dice.Next(acts.Length)]; }
        private static TimeSpan NextPlay() => Seconds(60 + Dice.NextDouble() * 120);
        private static TimeSpan Seconds(double s) => TimeSpan.FromSeconds(s);
        private static Duration Ms(double ms) => new Duration(TimeSpan.FromMilliseconds(ms));
        private static void To(IAnimatable t, DependencyProperty p, double to, double ms) => t.BeginAnimation(p, new DoubleAnimation(to, Ms(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } });
        private void Scale(double to, double ms) { To(_scale, ScaleTransform.ScaleXProperty, to, ms); To(_scale, ScaleTransform.ScaleYProperty, to, ms); }
    }
}
