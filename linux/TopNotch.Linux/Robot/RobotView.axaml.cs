using TopNotch.Shell;
using System;

namespace TopNotch.Robot
{
    public enum Mood { Calm, Walk, Wave, Throw, Dance, Jump, Nap, Call, Happy }

    public partial class RobotView : UserControl
    {
        private readonly RotateTransform LegL = new(), LegR = new(), ArmL = new(), ArmR = new(), AllTilt = new(), HeadTilt = new();
        private readonly TranslateTransform AllMove = new(), HeadMove = new(), BallMove = new(), ZzMove = new(), Look = new();
        private readonly ScaleTransform AllScale = new(), Lids = new();

        public RobotView() {
            InitializeComponent();
            LegLShape.RenderTransform = LegL; LegRShape.RenderTransform = LegR;
            ArmLShape.RenderTransform = ArmL; ArmRShape.RenderTransform = ArmR;
            All.RenderTransform = new TransformGroup { Children = { AllScale, AllTilt, AllMove } };
            Head.RenderTransform = new TransformGroup { Children = { HeadTilt, HeadMove } };
            Face.RenderTransform = Look; Eyes.RenderTransform = Lids;
            Ball.RenderTransform = BallMove; Zz.RenderTransform = ZzMove;
        }

        public Mood Mood { get; private set; }

        /// <summary>False leaves only the eyes, as in the resting small notch.</summary>
        public void ShowBody(bool show, bool animate)
        {
            var to = show ? 1.0 : 0.0;
            // On its own dark face the eyes are white. Without the face they stand on the notch, which can be light.
            foreach (var (part, p) in new (Shape, StyledProperty<IBrush>)[] { (EyeL, Shape.FillProperty), (EyeR, Shape.FillProperty), (Smile, Shape.StrokeProperty) })
                part.SetResourceReference(p, show ? "Eyes" : "Text");
            foreach (var part in new UIElement[] { Body, Shell })
            {
                Motion.To(part, OpacityProperty, to, animate ? 300 : 0);
            }
        }

        public void SetHeadphones(bool on) => Phones.IsVisible = on;

        public void LookAt(double x, double y)
        {
            Motion.To(Look, TranslateTransform.XProperty, x, 180);
            Motion.To(Look, TranslateTransform.YProperty, y, 180);
        }

        public void Blink()
        {
            if (Mood == Mood.Nap) return;
            if (IsEffectivelyVisible) Motion.Once(Lids, ScaleTransform.ScaleYProperty, 180, (0, 1), (.5, .08), (1, 1));
        }

        public void Play(Mood mood, bool smile = false)
        {
            StopAll();
            Mood = mood;
            smile |= mood == Mood.Happy;
            Smile.IsVisible = smile;
            Eyes.IsVisible = !smile;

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
                    Ball.IsVisible = true;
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
                    Zz.IsVisible = true;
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
            foreach (var r in new[] { LegL, LegR, ArmL, ArmR, AllTilt, HeadTilt }) Motion.Set(r, RotateTransform.AngleProperty, 0);
            foreach (var t in new[] { AllMove, HeadMove, BallMove, ZzMove })
            {
                Motion.Set(t, TranslateTransform.XProperty, 0);
                Motion.Set(t, TranslateTransform.YProperty, 0);
            }
            foreach (var s in new[] { AllScale, Lids }) Motion.Set(s, ScaleTransform.ScaleYProperty, 1);
            Motion.Set(Zz, OpacityProperty, 1);
            Ball.IsVisible = Zz.IsVisible = false;
        }

        private static void Swing(AvaloniaObject target, AvaloniaProperty<double> p, double from, double to, double ms) => Motion.Loop(target, p, ms * 2, (0, from), (.5, to), (1, from));
        private static void Loop(AvaloniaObject target, AvaloniaProperty<double> p, double ms, params (double, double)[] frames) => Motion.Loop(target, p, ms, frames);
    }
}
