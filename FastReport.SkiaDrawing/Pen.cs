// Licensed under the MIT License.
// SkiaSharp-backed System.Drawing.Pen, Pens, and SystemPens.

using System;
using System.Drawing.Drawing2D;
using FastReport.SkiaDrawing;
using SkiaSharp;

namespace System.Drawing
{
    public sealed class Pen : MarshalByRefObject, ICloneable, IDisposable
    {
        private Color _color;
        private Brush _brush;
        private float _width;
        private DashStyle _dashStyle = DashStyle.Solid;
        private float[] _dashPattern;
        private Matrix _transform = new Matrix();

        public Pen(Color color) : this(color, 1.0f) { }

        public Pen(Color color, float width)
        {
            _color = color;
            _width = width;
        }

        public Pen(Brush brush) : this(brush, 1.0f) { }

        public Pen(Brush brush, float width)
        {
            _brush = brush?.Clone() as Brush ?? throw new ArgumentNullException(nameof(brush));
            _color = brush is SolidBrush sb ? sb.Color : Color.Black;
            _width = width;
        }

        public Color Color
        {
            get => _color;
            set
            {
                _color = value;
                _brush = null;
            }
        }

        public Brush Brush
        {
            get => _brush ?? new SolidBrush(_color);
            set
            {
                _brush = value?.Clone() as Brush;
                if (value is SolidBrush sb)
                    _color = sb.Color;
            }
        }

        public float Width
        {
            get => _width;
            set => _width = value;
        }

        public DashStyle DashStyle
        {
            get => _dashStyle;
            set => _dashStyle = value;
        }

        public float[] DashPattern
        {
            get => _dashPattern;
            set
            {
                _dashPattern = value != null ? (float[])value.Clone() : null;
                if (_dashPattern != null)
                    _dashStyle = DashStyle.Custom;
            }
        }

        public float DashOffset { get; set; }
        public DashCap DashCap { get; set; } = DashCap.Flat;
        public LineCap StartCap { get; set; } = LineCap.Flat;
        public LineCap EndCap { get; set; } = LineCap.Flat;
        public CustomLineCap CustomStartCap { get; set; }
        public CustomLineCap CustomEndCap { get; set; }
        public LineJoin LineJoin { get; set; } = LineJoin.Miter;
        public float MiterLimit { get; set; } = 10.0f;
        public PenAlignment Alignment { get; set; } = PenAlignment.Center;
        public float[] CompoundArray { get; set; } = Array.Empty<float>();

        public PenType PenType
        {
            get
            {
                return _brush switch
                {
                    HatchBrush => PenType.HatchFill,
                    TextureBrush => PenType.TextureFill,
                    LinearGradientBrush => PenType.LinearGradient,
                    PathGradientBrush => PenType.PathGradient,
                    _ => PenType.SolidColor
                };
            }
        }

        public Matrix Transform
        {
            get => _transform.Clone();
            set => _transform = value?.Clone() ?? new Matrix();
        }

        public void SetLineCap(LineCap startCap, LineCap endCap, DashCap dashCap)
        {
            StartCap = startCap;
            EndCap = endCap;
            DashCap = dashCap;
        }

        public void ResetTransform() => _transform.Reset();
        public void MultiplyTransform(Matrix matrix, MatrixOrder order = MatrixOrder.Prepend) => _transform.Multiply(matrix, order);
        public void TranslateTransform(float dx, float dy, MatrixOrder order = MatrixOrder.Prepend) => _transform.Translate(dx, dy, order);
        public void ScaleTransform(float sx, float sy, MatrixOrder order = MatrixOrder.Prepend) => _transform.Scale(sx, sy, order);
        public void RotateTransform(float angle, MatrixOrder order = MatrixOrder.Prepend) => _transform.Rotate(angle, order);

        internal void ApplyToPaint(SKPaint paint, SKRect? bounds = null)
        {
            paint.Style = SKPaintStyle.Stroke;
            paint.StrokeWidth = _width > 0 ? _width : 1f;
            paint.StrokeCap = SkiaConvert.ToSKStrokeCap(StartCap);
            paint.StrokeJoin = SkiaConvert.ToSKStrokeJoin(LineJoin);
            paint.StrokeMiter = MiterLimit;

            if (_brush != null)
                _brush.ApplyToPaint(paint, bounds);
            else
            {
                paint.Shader = null;
                paint.Color = SkiaConvert.ToSKColor(_color);
            }

            float w = Math.Max(_width, 1f);
            float[] intervals = _dashStyle switch
            {
                DashStyle.Dash => new[] { 3f * w, 1f * w },
                DashStyle.Dot => new[] { 1f * w, 1f * w },
                DashStyle.DashDot => new[] { 3f * w, 1f * w, 1f * w, 1f * w },
                DashStyle.DashDotDot => new[] { 3f * w, 1f * w, 1f * w, 1f * w, 1f * w, 1f * w },
                DashStyle.Custom when _dashPattern != null && _dashPattern.Length >= 2 =>
                    ScaleIntervals(_dashPattern, w),
                _ => null
            };

            if (intervals != null)
                paint.PathEffect = SKPathEffect.CreateDash(intervals, DashOffset * w);
            else
                paint.PathEffect = null;
        }

        private static float[] ScaleIntervals(float[] pattern, float width)
        {
            int len = pattern.Length % 2 == 0 ? pattern.Length : pattern.Length * 2;
            var res = new float[len];
            for (int i = 0; i < len; i++)
                res[i] = Math.Max(pattern[i % pattern.Length] * width, 0.1f);
            return res;
        }

        public object Clone()
        {
            var pen = _brush != null ? new Pen(_brush, _width) : new Pen(_color, _width);
            pen._dashStyle = _dashStyle;
            pen._dashPattern = _dashPattern != null ? (float[])_dashPattern.Clone() : null;
            pen.DashOffset = DashOffset;
            pen.DashCap = DashCap;
            pen.StartCap = StartCap;
            pen.EndCap = EndCap;
            pen.CustomStartCap = CustomStartCap?.Clone() as CustomLineCap;
            pen.CustomEndCap = CustomEndCap?.Clone() as CustomLineCap;
            pen.LineJoin = LineJoin;
            pen.MiterLimit = MiterLimit;
            pen.Alignment = Alignment;
            pen.CompoundArray = (float[])CompoundArray.Clone();
            pen.Transform = _transform;
            return pen;
        }

        public void Dispose()
        {
            _brush?.Dispose();
            _brush = null;
        }
    }

    public static class Pens
    {
        public static Pen Transparent => new Pen(Color.Transparent);
        public static Pen Black => new Pen(Color.Black);
        public static Pen White => new Pen(Color.White);
        public static Pen Red => new Pen(Color.Red);
        public static Pen Green => new Pen(Color.Green);
        public static Pen Blue => new Pen(Color.Blue);
        public static Pen Yellow => new Pen(Color.Yellow);
        public static Pen Cyan => new Pen(Color.Cyan);
        public static Pen Magenta => new Pen(Color.Magenta);
        public static Pen Gray => new Pen(Color.Gray);
        public static Pen DarkGray => new Pen(Color.DarkGray);
        public static Pen LightGray => new Pen(Color.LightGray);
        public static Pen Silver => new Pen(Color.Silver);
        public static Pen Orange => new Pen(Color.Orange);
        public static Pen Purple => new Pen(Color.Purple);
        public static Pen Brown => new Pen(Color.Brown);
        public static Pen Navy => new Pen(Color.Navy);
        public static Pen Teal => new Pen(Color.Teal);
        public static Pen Maroon => new Pen(Color.Maroon);
        public static Pen Olive => new Pen(Color.Olive);
        public static Pen Lime => new Pen(Color.Lime);
        public static Pen Aqua => new Pen(Color.Aqua);
        public static Pen Fuchsia => new Pen(Color.Fuchsia);
        public static Pen Gold => new Pen(Color.Gold);
        public static Pen Pink => new Pen(Color.Pink);
        public static Pen DarkRed => new Pen(Color.DarkRed);
        public static Pen DarkGreen => new Pen(Color.DarkGreen);
        public static Pen DarkBlue => new Pen(Color.DarkBlue);
        public static Pen DimGray => new Pen(Color.DimGray);
        public static Pen Gainsboro => new Pen(Color.Gainsboro);
        public static Pen WhiteSmoke => new Pen(Color.WhiteSmoke);
        public static Pen SteelBlue => new Pen(Color.SteelBlue);
        public static Pen CornflowerBlue => new Pen(Color.CornflowerBlue);
        public static Pen DodgerBlue => new Pen(Color.DodgerBlue);
        public static Pen DeepSkyBlue => new Pen(Color.DeepSkyBlue);
        public static Pen SkyBlue => new Pen(Color.SkyBlue);
        public static Pen LightBlue => new Pen(Color.LightBlue);
        public static Pen RoyalBlue => new Pen(Color.RoyalBlue);
        public static Pen SlateGray => new Pen(Color.SlateGray);
        public static Pen LightSlateGray => new Pen(Color.LightSlateGray);
        public static Pen DarkSlateGray => new Pen(Color.DarkSlateGray);
        public static Pen Crimson => new Pen(Color.Crimson);
        public static Pen Coral => new Pen(Color.Coral);
        public static Pen Tomato => new Pen(Color.Tomato);
        public static Pen OrangeRed => new Pen(Color.OrangeRed);
        public static Pen DarkOrange => new Pen(Color.DarkOrange);
        public static Pen Chocolate => new Pen(Color.Chocolate);
        public static Pen Sienna => new Pen(Color.Sienna);
        public static Pen SaddleBrown => new Pen(Color.SaddleBrown);
        public static Pen ForestGreen => new Pen(Color.ForestGreen);
        public static Pen SeaGreen => new Pen(Color.SeaGreen);
        public static Pen LimeGreen => new Pen(Color.LimeGreen);
        public static Pen LightGreen => new Pen(Color.LightGreen);
        public static Pen PaleGreen => new Pen(Color.PaleGreen);
        public static Pen Indigo => new Pen(Color.Indigo);
        public static Pen Violet => new Pen(Color.Violet);
        public static Pen Plum => new Pen(Color.Plum);
        public static Pen Orchid => new Pen(Color.Orchid);
        public static Pen Khaki => new Pen(Color.Khaki);
        public static Pen Beige => new Pen(Color.Beige);
        public static Pen Ivory => new Pen(Color.Ivory);
        public static Pen Wheat => new Pen(Color.Wheat);
        public static Pen Tan => new Pen(Color.Tan);
    }

    public static class SystemPens
    {
        public static Pen Control => new Pen(SystemColors.Control);
        public static Pen ControlDark => new Pen(SystemColors.ControlDark);
        public static Pen ControlDarkDark => new Pen(SystemColors.ControlDarkDark);
        public static Pen ControlLight => new Pen(SystemColors.ControlLight);
        public static Pen ControlLightLight => new Pen(SystemColors.ControlLightLight);
        public static Pen ControlText => new Pen(SystemColors.ControlText);
        public static Pen Highlight => new Pen(SystemColors.Highlight);
        public static Pen HighlightText => new Pen(SystemColors.HighlightText);
        public static Pen Window => new Pen(SystemColors.Window);
        public static Pen WindowFrame => new Pen(SystemColors.WindowFrame);
        public static Pen WindowText => new Pen(SystemColors.WindowText);
        public static Pen GrayText => new Pen(SystemColors.GrayText);
        public static Pen ButtonFace => new Pen(SystemColors.ButtonFace);
        public static Pen ButtonHighlight => new Pen(SystemColors.ButtonHighlight);
        public static Pen ButtonShadow => new Pen(SystemColors.ButtonShadow);
        public static Pen FromSystemColor(Color c) => new Pen(c);
    }
}
