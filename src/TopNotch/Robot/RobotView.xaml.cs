using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace TopNotch.Robot
{
    public enum Mood { Calm, Walk, Wave, Throw, Dance, Jump, Nap, Call, Happy }

    public partial class RobotView : UserControl
    {
        private static readonly IEasingFunction Smooth = new SineEase { EasingMode = EasingMode.EaseInOut };

        public RobotView() { InitializeComponent(); }

        public Mood Mood { get; private set; }

        /// <summary>False leaves only the eyes, as in the resting small notch.</summary>
        public void ShowBody(bool show, bool animate)
        {
            var to = show ? 1.0 : 0.0;
            // On its own dark face the eyes are white. Without the face they stand on the notch, which can be light.
            foreach (var (part, p) in new (FrameworkElement, DependencyProperty)[] { (EyeL, System.Windows.Shapes.Shape.FillProperty), (EyeR, System.Windows.Shapes.Shape.FillProperty), (Smile, System.Windows.Shapes.Shape.StrokeProperty) })
                if (show) part.SetValue(p, Brushes.White); else part.SetResourceReference(p, "Text");
            foreach (var part in new UIElement[] { Body, Shell })
            {
                if (animate) part.BeginAnimation(OpacityProperty, new DoubleAnimation(to, Ms(300)));
                else { part.BeginAnimation(OpacityProperty, null); part.Opacity = to; }
            }
        }

        public void SetHeadphones(bool on) => Phones.Visibility = on ? Visibility.Visible : Visibility.Collapsed;

        public void LookAt(double x, double y)
        {
            Look.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(x, Ms(180)));
            Look.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(y, Ms(180)));
        }

        public void Blink()
        {
            if (Mood == Mood.Nap) return;
            Lids.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, 0.08, Ms(90)) { AutoReverse = true, FillBehavior = FillBehavior.Stop });
        }

        public void Play(Mood mood, bool smile = false)
        {
            StopAll();
            Mood = mood;
            smile |= mood == Mood.Happy;
            Smile.Visibility = smile ? Visibility.Visible : Visibility.Collapsed;
            Eyes.Visibility = smile ? Visibility.Collapsed : Visibility.Visible;

            switch (mood)
            {
                case Mood.Walk:
                    Swing(LegL, RotateTransform.AngleProperty, -22, 22, 200);
                    Swing(LegR, RotateTransform.AngleProperty, 22, -22, 200);
                    Swing(AllMove, TranslateTransform.YProperty, 0, -1.5, 200);
                    break;
                case Mood.Wave:
                    Swing(ArmR, RotateTransform.AngleProperty, -105, -155, 320);
                    break;
                case Mood.Throw:
                    Ball.Visibility = Visibility.Visible;
                    Loop(ArmR, RotateTransform.AngleProperty, 1100, (0, -100), (.2, -50), (.7, -50), (1, -100));
                    Loop(BallMove, TranslateTransform.XProperty, 1100, (0, 0), (.35, 9), (.7, 3), (1, 0));
                    Loop(BallMove, TranslateTransform.YProperty, 1100, (0, 0), (.35, -20), (.7, -6), (1, 0));
                    break;
                case Mood.Dance:
                    Swing(AllTilt, RotateTransform.AngleProperty, -8, 8, 420);
                    Swing(AllMove, TranslateTransform.XProperty, -3, 3, 420);
                    Swing(ArmL, RotateTransform.AngleProperty, 155, 105, 420);
                    Swing(ArmR, RotateTransform.AngleProperty, -105, -155, 420);
                    break;
                case Mood.Jump:
                    ArmL.Angle = 130; ArmR.Angle = -130;
                    Loop(AllMove, TranslateTransform.YProperty, 750, (0, 2), (.5, -9), (1, 2));
                    Loop(AllScale, ScaleTransform.ScaleYProperty, 750, (0, .92), (.5, 1.04), (1, .92));
                    break;
                case Mood.Nap:
                    Lids.ScaleY = .1;
                    Zz.Visibility = Visibility.Visible;
                    Swing(HeadMove, TranslateTransform.YProperty, 0, 2.5, 1600);
                    Swing(HeadTilt, RotateTransform.AngleProperty, 0, 5, 1600);
                    Loop(ZzMove, TranslateTransform.YProperty, 1600, (0, 4), (1, -8));
                    Loop(ZzMove, TranslateTransform.XProperty, 1600, (0, 0), (1, 7));
                    Loop(Zz, OpacityProperty, 1600, (0, 0), (.3, 1), (1, 0));
                    break;
                case Mood.Call:
                    ArmR.Angle = -140;
                    break;
            }
        }

        private void StopAll()
        {
            foreach (var r in new[] { LegL, LegR, ArmL, ArmR, AllTilt, HeadTilt }) { r.BeginAnimation(RotateTransform.AngleProperty, null); r.Angle = 0; }
            foreach (var t in new[] { AllMove, HeadMove, BallMove, ZzMove })
            {
                t.BeginAnimation(TranslateTransform.XProperty, null);
                t.BeginAnimation(TranslateTransform.YProperty, null);
            }
            foreach (var s in new[] { AllScale, Lids }) { s.BeginAnimation(ScaleTransform.ScaleYProperty, null); s.ScaleY = 1; }
            Zz.BeginAnimation(OpacityProperty, null);
            Ball.Visibility = Zz.Visibility = Visibility.Collapsed;
        }

        private static Duration Ms(double ms) => new Duration(TimeSpan.FromMilliseconds(ms));

        private static void Swing(IAnimatable target, DependencyProperty p, double from, double to, double ms) =>
            target.BeginAnimation(p, new DoubleAnimation(from, to, Ms(ms)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = Smooth });

        private static void Loop(IAnimatable target, DependencyProperty p, double ms, params (double At, double Value)[] frames)
        {
            var a = new DoubleAnimationUsingKeyFrames { Duration = Ms(ms), RepeatBehavior = RepeatBehavior.Forever };
            foreach (var f in frames) a.KeyFrames.Add(new EasingDoubleKeyFrame(f.Value, KeyTime.FromPercent(f.At), Smooth));
            target.BeginAnimation(p, a);
        }
    }
}
