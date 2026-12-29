namespace TopNotch.Shell
{
    /// <summary>One icon of Glyph, in the text color.</summary>
    public class IconView : Control
    {
        public static readonly StyledProperty<string> DataProperty = AvaloniaProperty.Register<IconView, string>(nameof(Data));
        public static readonly StyledProperty<double> SizeProperty = AvaloniaProperty.Register<IconView, double>(nameof(Size), 16);
        public static readonly StyledProperty<IBrush> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<IconView>();
        static IconView() { AffectsRender<IconView>(DataProperty, ForegroundProperty); AffectsMeasure<IconView>(SizeProperty); }

        public string Data { get => GetValue(DataProperty); set => SetValue(DataProperty, value); }
        public double Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
        public IBrush Foreground { get => GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

        protected override Size MeasureOverride(Size available) => new(Size, Size);

        public override void Render(DrawingContext context)
        {
            if (string.IsNullOrEmpty(Data) || Foreground == null) return;
            var solid = Data is Glyph.Play or Glyph.Pause or Glyph.Next or Glyph.Previous;
            using var _ = context.PushTransform(Matrix.CreateScale(Size / 24, Size / 24) * Matrix.CreateTranslation((Bounds.Width - Size) / 2, (Bounds.Height - Size) / 2));
            context.DrawGeometry(solid ? Foreground : null, new Pen(Foreground, 1.8, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), Geometry.Parse(Data));
        }
    }

    /// <summary>The body of the notch with the small curves that join it to the screen edge.</summary>
    public class Backdrop : Control
    {
        private const double Ear = 12;
        public static readonly StyledProperty<IBrush> FillProperty = AvaloniaProperty.Register<Backdrop, IBrush>(nameof(Fill));
        static Backdrop() => AffectsRender<Backdrop>(FillProperty);
        private string _edge = "top";
        private double _left, _right;
        private bool _ears;

        public IBrush Fill { get => GetValue(FillProperty); set => SetValue(FillProperty, value); }

        /// <summary>Left and right are the corners as seen when the notch hangs from the top. 0 is square.</summary>
        public void Shape(string edge, double left, double right, bool ears) { _edge = edge; _left = left; _right = right; _ears = ears; InvalidateVisual(); }

        public override void Render(DrawingContext context)
        {
            double w = Bounds.Width, h = Bounds.Height;
            // Drawn as if it hangs from the top, then turned to its own edge.
            var turn = _edge switch
            {
                "bottom" => new Matrix(-1, 0, 0, -1, w, h),
                "left" => new Matrix(0, -1, 1, 0, 0, h),
                "right" => new Matrix(0, 1, -1, 0, w, 0),
                _ => Matrix.Identity
            };
            if (_edge is "left" or "right") (w, h) = (h, w);
            double left = Math.Min(_left, Math.Min(h, w / 2)), right = Math.Min(_right, Math.Min(h, w / 2));
            double earL = _ears && left > 0 ? Math.Min(Ear, h - left) : 0, earR = _ears && right > 0 ? Math.Min(Ear, h - right) : 0;
            var shape = new StreamGeometry();
            using (var g = shape.Open())
            {
                void Arc(double x, double y, double r, SweepDirection way) { if (r > 0) g.ArcTo(new Point(x, y), new Size(r, r), 0, false, way); }
                g.BeginFigure(new Point(-earL, 0), true);
                g.LineTo(new Point(w + earR, 0));
                Arc(w, earR, earR, SweepDirection.CounterClockwise);
                g.LineTo(new Point(w, h - right));
                Arc(w - right, h, right, SweepDirection.Clockwise);
                g.LineTo(new Point(left, h));
                Arc(0, h - left, left, SweepDirection.Clockwise);
                g.LineTo(new Point(0, earL));
                Arc(-earL, 0, earL, SweepDirection.CounterClockwise);
                g.EndFigure(true);
            }
            using var _ = context.PushTransform(turn);
            context.DrawGeometry(Fill, null, shape);
        }
    }

    /// <summary>A bar from 0 to 100. The whole bar can be dragged, not only the knob.</summary>
    public class LevelBar : Control
    {
        private const double Knob = 7;
        public static readonly StyledProperty<IBrush> FillProperty = AvaloniaProperty.Register<LevelBar, IBrush>(nameof(Fill));
        public static readonly StyledProperty<IBrush> LineProperty = AvaloniaProperty.Register<LevelBar, IBrush>(nameof(Line));
        static LevelBar() => AffectsRender<LevelBar>(FillProperty, LineProperty, IsEnabledProperty);
        private int _value;
        private bool _dragging;

        public LevelBar()
        {
            Height = 24;
            Cursor = new Cursor(StandardCursorType.Hand);
            this.SetResourceReference(FillProperty, "Main");
            this.SetResourceReference(LineProperty, "Line");
        }

        public IBrush Fill { get => GetValue(FillProperty); set => SetValue(FillProperty, value); }
        public IBrush Line { get => GetValue(LineProperty); set => SetValue(LineProperty, value); }
        public event Action<int> Dragged;

        /// <summary>The value from the computer. It must not move the knob under the user's hand.</summary>
        public void Show(int value) { if (_dragging || value == _value) return; _value = value; InvalidateVisual(); }

        protected override void OnPointerPressed(PointerPressedEventArgs e) { _dragging = true; e.Pointer.Capture(this); Move(e); e.Handled = true; }
        protected override void OnPointerMoved(PointerEventArgs e) { if (_dragging) Move(e); }
        protected override void OnPointerReleased(PointerReleasedEventArgs e) { _dragging = false; e.Handled = true; }
        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) => _dragging = false;

        private void Move(PointerEventArgs e)
        {
            var to = (int)Math.Round(100 * Math.Clamp((e.GetPosition(this).X - Knob) / Math.Max(1, Bounds.Width - 2 * Knob), 0, 1));
            if (to == _value) return;
            _value = to;
            InvalidateVisual();
            Dragged?.Invoke(to);
        }

        public override void Render(DrawingContext context)
        {
            var y = Bounds.Height / 2;
            var x = Knob + (Bounds.Width - 2 * Knob) * _value / 100;
            using var _ = context.PushOpacity(IsEnabled ? 1 : .4);
            context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
            context.DrawRectangle(Line, null, new RoundedRect(new Rect(0, y - 2, Bounds.Width, 4), 2));
            context.DrawRectangle(Fill, null, new RoundedRect(new Rect(0, y - 2, x, 4), 2));
            context.DrawEllipse(Fill, null, new Point(x, y), Knob, Knob);
        }
    }
}
