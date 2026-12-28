// Licensed under the MIT License.
// SkiaSharp-backed Brush, SolidBrush, Brushes, SystemBrushes, TextureBrush, LinearGradientBrush, PathGradientBrush, HatchBrush.

using System;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using FastReport.SkiaDrawing;
using SkiaSharp;

namespace System.Drawing
{
    public abstract class Brush : MarshalByRefObject, ICloneable, IDisposable
    {
        public abstract object Clone();

        internal abstract void ApplyToPaint(SKPaint paint, SKRect? bounds = null);

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing) { }
    }

    public sealed class SolidBrush : Brush
    {
        public Color Color { get; set; }

        public SolidBrush(Color color)
        {
            Color = color;
        }

        internal override void ApplyToPaint(SKPaint paint, SKRect? bounds = null)
        {
            paint.Shader = null;
            paint.Color = SkiaConvert.ToSKColor(Color);
        }

        public override object Clone() => new SolidBrush(Color);
    }

    public sealed class TextureBrush : Brush
    {
        private readonly Image _image;
        private readonly RectangleF _dstRect;
        private Matrix _transform = new Matrix();

        public WrapMode WrapMode { get; set; } = WrapMode.Tile;
        public Image Image => _image;

        public Matrix Transform
        {
            get => _transform.Clone();
            set => _transform = value?.Clone() ?? new Matrix();
        }

        public TextureBrush(Image bitmap) : this(bitmap, WrapMode.Tile) { }

        public TextureBrush(Image image, WrapMode wrapMode)
        {
            _image = image ?? throw new ArgumentNullException(nameof(image));
            WrapMode = wrapMode;
            _dstRect = new RectangleF(0, 0, image.Width, image.Height);
        }

        public TextureBrush(Image image, RectangleF dstRect) : this(image, dstRect, null) { }

        public TextureBrush(Image image, Rectangle dstRect) : this(image, (RectangleF)dstRect, null) { }

        public TextureBrush(Image image, WrapMode wrapMode, RectangleF dstRect) : this(image, wrapMode)
        {
            _dstRect = dstRect;
        }

        public TextureBrush(Image image, WrapMode wrapMode, Rectangle dstRect) : this(image, wrapMode, (RectangleF)dstRect) { }

        public TextureBrush(Image image, RectangleF dstRect, ImageAttributes imageAttr)
        {
            _image = image ?? throw new ArgumentNullException(nameof(image));
            _dstRect = dstRect;
        }

        public TextureBrush(Image image, Rectangle dstRect, ImageAttributes imageAttr)
            : this(image, (RectangleF)dstRect, imageAttr) { }

        public void ResetTransform() => _transform.Reset();
        public void MultiplyTransform(Matrix matrix, MatrixOrder order = MatrixOrder.Prepend) => _transform.Multiply(matrix, order);
        public void TranslateTransform(float dx, float dy, MatrixOrder order = MatrixOrder.Prepend) => _transform.Translate(dx, dy, order);
        public void ScaleTransform(float sx, float sy, MatrixOrder order = MatrixOrder.Prepend) => _transform.Scale(sx, sy, order);
        public void RotateTransform(float angle, MatrixOrder order = MatrixOrder.Prepend) => _transform.Rotate(angle, order);

        internal override void ApplyToPaint(SKPaint paint, SKRect? bounds = null)
        {
            var bmp = _image.GetSKBitmap();
            if (bmp == null)
            {
                paint.Color = SKColors.Transparent;
                return;
            }
            var tmx = SkiaConvert.ToSKTileModeX(WrapMode);
            var tmy = SkiaConvert.ToSKTileModeY(WrapMode);
            paint.Color = SKColors.White;
            paint.Shader = SKShader.CreateBitmap(bmp, tmx, tmy, _transform._matrix);
        }

        public override object Clone()
        {
            var clone = new TextureBrush(_image, WrapMode, _dstRect);
            clone.Transform = _transform;
            return clone;
        }
    }

    public static class Brushes
    {
        public static Brush Transparent => new SolidBrush(Color.Transparent);
        public static Brush AliceBlue => new SolidBrush(Color.AliceBlue);
        public static Brush AntiqueWhite => new SolidBrush(Color.AntiqueWhite);
        public static Brush Aqua => new SolidBrush(Color.Aqua);
        public static Brush Aquamarine => new SolidBrush(Color.Aquamarine);
        public static Brush Azure => new SolidBrush(Color.Azure);
        public static Brush Beige => new SolidBrush(Color.Beige);
        public static Brush Bisque => new SolidBrush(Color.Bisque);
        public static Brush Black => new SolidBrush(Color.Black);
        public static Brush BlanchedAlmond => new SolidBrush(Color.BlanchedAlmond);
        public static Brush Blue => new SolidBrush(Color.Blue);
        public static Brush BlueViolet => new SolidBrush(Color.BlueViolet);
        public static Brush Brown => new SolidBrush(Color.Brown);
        public static Brush BurlyWood => new SolidBrush(Color.BurlyWood);
        public static Brush CadetBlue => new SolidBrush(Color.CadetBlue);
        public static Brush Chartreuse => new SolidBrush(Color.Chartreuse);
        public static Brush Chocolate => new SolidBrush(Color.Chocolate);
        public static Brush Coral => new SolidBrush(Color.Coral);
        public static Brush CornflowerBlue => new SolidBrush(Color.CornflowerBlue);
        public static Brush Cornsilk => new SolidBrush(Color.Cornsilk);
        public static Brush Crimson => new SolidBrush(Color.Crimson);
        public static Brush Cyan => new SolidBrush(Color.Cyan);
        public static Brush DarkBlue => new SolidBrush(Color.DarkBlue);
        public static Brush DarkCyan => new SolidBrush(Color.DarkCyan);
        public static Brush DarkGoldenrod => new SolidBrush(Color.DarkGoldenrod);
        public static Brush DarkGray => new SolidBrush(Color.DarkGray);
        public static Brush DarkGreen => new SolidBrush(Color.DarkGreen);
        public static Brush DarkKhaki => new SolidBrush(Color.DarkKhaki);
        public static Brush DarkMagenta => new SolidBrush(Color.DarkMagenta);
        public static Brush DarkOliveGreen => new SolidBrush(Color.DarkOliveGreen);
        public static Brush DarkOrange => new SolidBrush(Color.DarkOrange);
        public static Brush DarkOrchid => new SolidBrush(Color.DarkOrchid);
        public static Brush DarkRed => new SolidBrush(Color.DarkRed);
        public static Brush DarkSalmon => new SolidBrush(Color.DarkSalmon);
        public static Brush DarkSeaGreen => new SolidBrush(Color.DarkSeaGreen);
        public static Brush DarkSlateBlue => new SolidBrush(Color.DarkSlateBlue);
        public static Brush DarkSlateGray => new SolidBrush(Color.DarkSlateGray);
        public static Brush DarkTurquoise => new SolidBrush(Color.DarkTurquoise);
        public static Brush DarkViolet => new SolidBrush(Color.DarkViolet);
        public static Brush DeepPink => new SolidBrush(Color.DeepPink);
        public static Brush DeepSkyBlue => new SolidBrush(Color.DeepSkyBlue);
        public static Brush DimGray => new SolidBrush(Color.DimGray);
        public static Brush DodgerBlue => new SolidBrush(Color.DodgerBlue);
        public static Brush Firebrick => new SolidBrush(Color.Firebrick);
        public static Brush FloralWhite => new SolidBrush(Color.FloralWhite);
        public static Brush ForestGreen => new SolidBrush(Color.ForestGreen);
        public static Brush Fuchsia => new SolidBrush(Color.Fuchsia);
        public static Brush Gainsboro => new SolidBrush(Color.Gainsboro);
        public static Brush GhostWhite => new SolidBrush(Color.GhostWhite);
        public static Brush Gold => new SolidBrush(Color.Gold);
        public static Brush Goldenrod => new SolidBrush(Color.Goldenrod);
        public static Brush Gray => new SolidBrush(Color.Gray);
        public static Brush Green => new SolidBrush(Color.Green);
        public static Brush GreenYellow => new SolidBrush(Color.GreenYellow);
        public static Brush Honeydew => new SolidBrush(Color.Honeydew);
        public static Brush HotPink => new SolidBrush(Color.HotPink);
        public static Brush IndianRed => new SolidBrush(Color.IndianRed);
        public static Brush Indigo => new SolidBrush(Color.Indigo);
        public static Brush Ivory => new SolidBrush(Color.Ivory);
        public static Brush Khaki => new SolidBrush(Color.Khaki);
        public static Brush Lavender => new SolidBrush(Color.Lavender);
        public static Brush LavenderBlush => new SolidBrush(Color.LavenderBlush);
        public static Brush LawnGreen => new SolidBrush(Color.LawnGreen);
        public static Brush LemonChiffon => new SolidBrush(Color.LemonChiffon);
        public static Brush LightBlue => new SolidBrush(Color.LightBlue);
        public static Brush LightCoral => new SolidBrush(Color.LightCoral);
        public static Brush LightCyan => new SolidBrush(Color.LightCyan);
        public static Brush LightGoldenrodYellow => new SolidBrush(Color.LightGoldenrodYellow);
        public static Brush LightGreen => new SolidBrush(Color.LightGreen);
        public static Brush LightGray => new SolidBrush(Color.LightGray);
        public static Brush LightPink => new SolidBrush(Color.LightPink);
        public static Brush LightSalmon => new SolidBrush(Color.LightSalmon);
        public static Brush LightSeaGreen => new SolidBrush(Color.LightSeaGreen);
        public static Brush LightSkyBlue => new SolidBrush(Color.LightSkyBlue);
        public static Brush LightSlateGray => new SolidBrush(Color.LightSlateGray);
        public static Brush LightSteelBlue => new SolidBrush(Color.LightSteelBlue);
        public static Brush LightYellow => new SolidBrush(Color.LightYellow);
        public static Brush Lime => new SolidBrush(Color.Lime);
        public static Brush LimeGreen => new SolidBrush(Color.LimeGreen);
        public static Brush Linen => new SolidBrush(Color.Linen);
        public static Brush Magenta => new SolidBrush(Color.Magenta);
        public static Brush Maroon => new SolidBrush(Color.Maroon);
        public static Brush MediumAquamarine => new SolidBrush(Color.MediumAquamarine);
        public static Brush MediumBlue => new SolidBrush(Color.MediumBlue);
        public static Brush MediumOrchid => new SolidBrush(Color.MediumOrchid);
        public static Brush MediumPurple => new SolidBrush(Color.MediumPurple);
        public static Brush MediumSeaGreen => new SolidBrush(Color.MediumSeaGreen);
        public static Brush MediumSlateBlue => new SolidBrush(Color.MediumSlateBlue);
        public static Brush MediumSpringGreen => new SolidBrush(Color.MediumSpringGreen);
        public static Brush MediumTurquoise => new SolidBrush(Color.MediumTurquoise);
        public static Brush MediumVioletRed => new SolidBrush(Color.MediumVioletRed);
        public static Brush MidnightBlue => new SolidBrush(Color.MidnightBlue);
        public static Brush MintCream => new SolidBrush(Color.MintCream);
        public static Brush MistyRose => new SolidBrush(Color.MistyRose);
        public static Brush Moccasin => new SolidBrush(Color.Moccasin);
        public static Brush NavajoWhite => new SolidBrush(Color.NavajoWhite);
        public static Brush Navy => new SolidBrush(Color.Navy);
        public static Brush OldLace => new SolidBrush(Color.OldLace);
        public static Brush Olive => new SolidBrush(Color.Olive);
        public static Brush OliveDrab => new SolidBrush(Color.OliveDrab);
        public static Brush Orange => new SolidBrush(Color.Orange);
        public static Brush OrangeRed => new SolidBrush(Color.OrangeRed);
        public static Brush Orchid => new SolidBrush(Color.Orchid);
        public static Brush PaleGoldenrod => new SolidBrush(Color.PaleGoldenrod);
        public static Brush PaleGreen => new SolidBrush(Color.PaleGreen);
        public static Brush PaleTurquoise => new SolidBrush(Color.PaleTurquoise);
        public static Brush PaleVioletRed => new SolidBrush(Color.PaleVioletRed);
        public static Brush PapayaWhip => new SolidBrush(Color.PapayaWhip);
        public static Brush PeachPuff => new SolidBrush(Color.PeachPuff);
        public static Brush Peru => new SolidBrush(Color.Peru);
        public static Brush Pink => new SolidBrush(Color.Pink);
        public static Brush Plum => new SolidBrush(Color.Plum);
        public static Brush PowderBlue => new SolidBrush(Color.PowderBlue);
        public static Brush Purple => new SolidBrush(Color.Purple);
        public static Brush Red => new SolidBrush(Color.Red);
        public static Brush RosyBrown => new SolidBrush(Color.RosyBrown);
        public static Brush RoyalBlue => new SolidBrush(Color.RoyalBlue);
        public static Brush SaddleBrown => new SolidBrush(Color.SaddleBrown);
        public static Brush Salmon => new SolidBrush(Color.Salmon);
        public static Brush SandyBrown => new SolidBrush(Color.SandyBrown);
        public static Brush SeaGreen => new SolidBrush(Color.SeaGreen);
        public static Brush SeaShell => new SolidBrush(Color.SeaShell);
        public static Brush Sienna => new SolidBrush(Color.Sienna);
        public static Brush Silver => new SolidBrush(Color.Silver);
        public static Brush SkyBlue => new SolidBrush(Color.SkyBlue);
        public static Brush SlateBlue => new SolidBrush(Color.SlateBlue);
        public static Brush SlateGray => new SolidBrush(Color.SlateGray);
        public static Brush Snow => new SolidBrush(Color.Snow);
        public static Brush SpringGreen => new SolidBrush(Color.SpringGreen);
        public static Brush SteelBlue => new SolidBrush(Color.SteelBlue);
        public static Brush Tan => new SolidBrush(Color.Tan);
        public static Brush Teal => new SolidBrush(Color.Teal);
        public static Brush Thistle => new SolidBrush(Color.Thistle);
        public static Brush Tomato => new SolidBrush(Color.Tomato);
        public static Brush Turquoise => new SolidBrush(Color.Turquoise);
        public static Brush Violet => new SolidBrush(Color.Violet);
        public static Brush Wheat => new SolidBrush(Color.Wheat);
        public static Brush White => new SolidBrush(Color.White);
        public static Brush WhiteSmoke => new SolidBrush(Color.WhiteSmoke);
        public static Brush Yellow => new SolidBrush(Color.Yellow);
        public static Brush YellowGreen => new SolidBrush(Color.YellowGreen);
    }

    public static class SystemBrushes
    {
        public static Brush Control => new SolidBrush(SystemColors.Control);
        public static Brush ControlDark => new SolidBrush(SystemColors.ControlDark);
        public static Brush ControlDarkDark => new SolidBrush(SystemColors.ControlDarkDark);
        public static Brush ControlLight => new SolidBrush(SystemColors.ControlLight);
        public static Brush ControlLightLight => new SolidBrush(SystemColors.ControlLightLight);
        public static Brush ControlText => new SolidBrush(SystemColors.ControlText);
        public static Brush Highlight => new SolidBrush(SystemColors.Highlight);
        public static Brush HighlightText => new SolidBrush(SystemColors.HighlightText);
        public static Brush Window => new SolidBrush(SystemColors.Window);
        public static Brush WindowText => new SolidBrush(SystemColors.WindowText);
        public static Brush GrayText => new SolidBrush(SystemColors.GrayText);
        public static Brush Info => new SolidBrush(SystemColors.Info);
        public static Brush InfoText => new SolidBrush(SystemColors.InfoText);
        public static Brush ActiveCaption => new SolidBrush(SystemColors.ActiveCaption);
        public static Brush ActiveCaptionText => new SolidBrush(SystemColors.ActiveCaptionText);
        public static Brush InactiveCaption => new SolidBrush(SystemColors.InactiveCaption);
        public static Brush InactiveCaptionText => new SolidBrush(SystemColors.InactiveCaptionText);
        public static Brush ButtonFace => new SolidBrush(SystemColors.ButtonFace);
        public static Brush ButtonHighlight => new SolidBrush(SystemColors.ButtonHighlight);
        public static Brush ButtonShadow => new SolidBrush(SystemColors.ButtonShadow);
        public static Brush FromSystemColor(Color c) => new SolidBrush(c);
    }
}

namespace System.Drawing.Drawing2D
{
    public sealed class LinearGradientBrush : Brush
    {
        private PointF _point1;
        private PointF _point2;
        private Color[] _colors;
        private RectangleF _rect;
        private Matrix _transform = new Matrix();

        public Color[] LinearColors
        {
            get => _colors;
            set => _colors = value ?? throw new ArgumentNullException(nameof(value));
        }

        public RectangleF Rectangle => _rect;
        public WrapMode WrapMode { get; set; } = WrapMode.Tile;
        public ColorBlend InterpolationColors { get; set; }
        public Blend Blend { get; set; }
        public bool GammaCorrection { get; set; }

        public Matrix Transform
        {
            get => _transform.Clone();
            set => _transform = value?.Clone() ?? new Matrix();
        }

        public LinearGradientBrush(PointF point1, PointF point2, Color color1, Color color2)
        {
            _point1 = point1;
            _point2 = point2;
            _colors = new[] { color1, color2 };
            _rect = RectangleF.FromLTRB(
                Math.Min(point1.X, point2.X), Math.Min(point1.Y, point2.Y),
                Math.Max(point1.X, point2.X), Math.Max(point1.Y, point2.Y));
        }

        public LinearGradientBrush(Point point1, Point point2, Color color1, Color color2)
            : this((PointF)point1, (PointF)point2, color1, color2) { }

        public LinearGradientBrush(RectangleF rect, Color color1, Color color2, LinearGradientMode linearGradientMode)
            : this(rect, color1, color2, linearGradientMode switch
            {
                LinearGradientMode.Horizontal => 0f,
                LinearGradientMode.Vertical => 90f,
                LinearGradientMode.ForwardDiagonal => 45f,
                LinearGradientMode.BackwardDiagonal => 135f,
                _ => 0f
            }, false)
        { }

        public LinearGradientBrush(Rectangle rect, Color color1, Color color2, LinearGradientMode linearGradientMode)
            : this((RectangleF)rect, color1, color2, linearGradientMode) { }

        public LinearGradientBrush(Rectangle rect, Color color1, Color color2, float angle)
            : this((RectangleF)rect, color1, color2, angle, false) { }

        public LinearGradientBrush(Rectangle rect, Color color1, Color color2, float angle, bool isAngleScaleable)
            : this((RectangleF)rect, color1, color2, angle, isAngleScaleable) { }

        public LinearGradientBrush(RectangleF rect, Color color1, Color color2, float angle)
            : this(rect, color1, color2, angle, false) { }

        public LinearGradientBrush(RectangleF rect, Color color1, Color color2, float angle, bool isAngleScaleable)
        {
            _rect = rect;
            _colors = new[] { color1, color2 };
            ComputeEndpoints(rect, angle);
        }

        private void ComputeEndpoints(RectangleF rect, float angle)
        {
            double rad = angle * Math.PI / 180.0;
            float cos = (float)Math.Cos(rad);
            float sin = (float)Math.Sin(rad);
            float cx = rect.X + rect.Width / 2f;
            float cy = rect.Y + rect.Height / 2f;
            float halfLen = (Math.Abs(rect.Width * cos) + Math.Abs(rect.Height * sin)) / 2f;
            if (halfLen < 0.001f) halfLen = 0.5f;
            _point1 = new PointF(cx - cos * halfLen, cy - sin * halfLen);
            _point2 = new PointF(cx + cos * halfLen, cy + sin * halfLen);
        }

        public void SetSigmaBellShape(float focus, float scale = 1.0f)
        {
            Blend = new Blend(3)
            {
                Positions = new[] { 0f, Math.Clamp(focus, 0f, 1f), 1f },
                Factors = new[] { 0f, Math.Clamp(scale, 0f, 1f), 0f }
            };
        }

        public void SetBlendTriangularShape(float focus, float scale = 1.0f)
        {
            SetSigmaBellShape(focus, scale);
        }

        public void ResetTransform() => _transform.Reset();
        public void MultiplyTransform(Matrix matrix, MatrixOrder order = MatrixOrder.Prepend) => _transform.Multiply(matrix, order);
        public void TranslateTransform(float dx, float dy, MatrixOrder order = MatrixOrder.Prepend) => _transform.Translate(dx, dy, order);
        public void ScaleTransform(float sx, float sy, MatrixOrder order = MatrixOrder.Prepend) => _transform.Scale(sx, sy, order);
        public void RotateTransform(float angle, MatrixOrder order = MatrixOrder.Prepend) => _transform.Rotate(angle, order);

        internal override void ApplyToPaint(SKPaint paint, SKRect? bounds = null)
        {
            SKColor[] skColors;
            float[] positions = null;

            if (InterpolationColors != null && InterpolationColors.Colors != null && InterpolationColors.Colors.Length >= 2)
            {
                skColors = Array.ConvertAll(InterpolationColors.Colors, SkiaConvert.ToSKColor);
                positions = InterpolationColors.Positions;
            }
            else if (Blend != null && Blend.Factors != null && Blend.Positions != null && Blend.Factors.Length >= 2 && _colors.Length >= 2)
            {
                skColors = new SKColor[Blend.Factors.Length];
                positions = Blend.Positions;
                var c0 = _colors[0];
                var c1 = _colors[1];
                for (int i = 0; i < Blend.Factors.Length; i++)
                {
                    float f = Math.Clamp(Blend.Factors[i], 0f, 1f);
                    skColors[i] = new SKColor(
                        (byte)(c0.R + (c1.R - c0.R) * f),
                        (byte)(c0.G + (c1.G - c0.G) * f),
                        (byte)(c0.B + (c1.B - c0.B) * f),
                        (byte)(c0.A + (c1.A - c0.A) * f));
                }
            }
            else
            {
                skColors = Array.ConvertAll(_colors, SkiaConvert.ToSKColor);
            }

            var tileMode = WrapMode == WrapMode.Clamp ? SKShaderTileMode.Clamp :
                           WrapMode == WrapMode.TileFlipX || WrapMode == WrapMode.TileFlipXY ? SKShaderTileMode.Mirror :
                           SKShaderTileMode.Clamp;

            paint.Color = SKColors.White;
            paint.Shader = SKShader.CreateLinearGradient(
                SkiaConvert.ToSKPoint(_point1),
                SkiaConvert.ToSKPoint(_point2),
                skColors,
                positions,
                tileMode,
                _transform._matrix);
        }

        public override object Clone()
        {
            var clone = new LinearGradientBrush(_point1, _point2, _colors[0], _colors[^1])
            {
                _rect = _rect,
                WrapMode = WrapMode,
                InterpolationColors = InterpolationColors,
                Blend = Blend,
                GammaCorrection = GammaCorrection,
                Transform = _transform
            };
            return clone;
        }
    }

    public sealed class PathGradientBrush : Brush
    {
        private readonly RectangleF _bounds;
        private Matrix _transform = new Matrix();

        public Color CenterColor { get; set; } = Color.Black;
        public Color[] SurroundColors { get; set; } = new[] { Color.White };
        public PointF CenterPoint { get; set; }
        public PointF FocusScales { get; set; }
        public WrapMode WrapMode { get; set; } = WrapMode.Clamp;
        public ColorBlend InterpolationColors { get; set; }
        public Blend Blend { get; set; }
        public RectangleF Rectangle => _bounds;

        public Matrix Transform
        {
            get => _transform.Clone();
            set => _transform = value?.Clone() ?? new Matrix();
        }

        public PathGradientBrush(GraphicsPath path)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            _bounds = path.GetBounds();
            CenterPoint = new PointF(_bounds.X + _bounds.Width / 2f, _bounds.Y + _bounds.Height / 2f);
        }

        public PathGradientBrush(PointF[] points, WrapMode wrapMode = WrapMode.Clamp)
        {
            if (points == null || points.Length == 0) throw new ArgumentException(nameof(points));
            WrapMode = wrapMode;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var p in points)
            {
                if (p.X < minX) minX = p.X;
                if (p.Y < minY) minY = p.Y;
                if (p.X > maxX) maxX = p.X;
                if (p.Y > maxY) maxY = p.Y;
            }
            _bounds = RectangleF.FromLTRB(minX, minY, maxX, maxY);
            CenterPoint = new PointF(_bounds.X + _bounds.Width / 2f, _bounds.Y + _bounds.Height / 2f);
        }

        public PathGradientBrush(Point[] points, WrapMode wrapMode = WrapMode.Clamp)
            : this(Array.ConvertAll(points, p => (PointF)p), wrapMode) { }

        internal override void ApplyToPaint(SKPaint paint, SKRect? bounds = null)
        {
            float radius = Math.Max(_bounds.Width, _bounds.Height) / 2f;
            if (radius <= 0.001f) radius = 1f;

            SKColor[] colors;
            float[] positions = null;
            if (InterpolationColors != null && InterpolationColors.Colors != null && InterpolationColors.Colors.Length >= 2)
            {
                // GDI+ PathGradientBrush InterpolationColors runs from surround (0) to center (1), reverse for radial
                colors = new SKColor[InterpolationColors.Colors.Length];
                positions = new float[InterpolationColors.Positions.Length];
                for (int i = 0; i < colors.Length; i++)
                {
                    colors[i] = SkiaConvert.ToSKColor(InterpolationColors.Colors[colors.Length - 1 - i]);
                    positions[i] = 1f - InterpolationColors.Positions[colors.Length - 1 - i];
                }
            }
            else
            {
                Color surround = SurroundColors != null && SurroundColors.Length > 0 ? SurroundColors[0] : Color.Transparent;
                colors = new[] { SkiaConvert.ToSKColor(CenterColor), SkiaConvert.ToSKColor(surround) };
            }

            paint.Color = SKColors.White;
            paint.Shader = SKShader.CreateRadialGradient(
                SkiaConvert.ToSKPoint(CenterPoint),
                radius,
                colors,
                positions,
                SKShaderTileMode.Clamp,
                _transform._matrix);
        }

        public override object Clone()
        {
            using var p = new GraphicsPath();
            p.AddRectangle(_bounds);
            return new PathGradientBrush(p)
            {
                CenterColor = CenterColor,
                SurroundColors = (Color[])SurroundColors.Clone(),
                CenterPoint = CenterPoint,
                FocusScales = FocusScales,
                WrapMode = WrapMode,
                InterpolationColors = InterpolationColors,
                Blend = Blend,
                Transform = _transform
            };
        }
    }

    public sealed class HatchBrush : Brush
    {
        public HatchStyle HatchStyle { get; }
        public Color ForegroundColor { get; }
        public Color BackgroundColor { get; }

        public HatchBrush(HatchStyle hatchstyle, Color foreColor)
            : this(hatchstyle, foreColor, Color.Black) { }

        public HatchBrush(HatchStyle hatchstyle, Color foreColor, Color backColor)
        {
            HatchStyle = hatchstyle;
            ForegroundColor = foreColor;
            BackgroundColor = backColor;
        }

        internal override void ApplyToPaint(SKPaint paint, SKRect? bounds = null)
        {
            const int size = 8;
            using var tile = new SKBitmap(size, size, SKColorType.Bgra8888, SKAlphaType.Unpremul);
            using var canvas = new SKCanvas(tile);
            canvas.Clear(SkiaConvert.ToSKColor(BackgroundColor));

            using var fg = new SKPaint
            {
                Color = SkiaConvert.ToSKColor(ForegroundColor),
                StrokeWidth = 1f,
                IsAntialias = false,
                Style = SKPaintStyle.Stroke
            };

            switch (HatchStyle)
            {
                case HatchStyle.Horizontal:
                case HatchStyle.LightHorizontal:
                case HatchStyle.NarrowHorizontal:
                case HatchStyle.DashedHorizontal:
                    canvas.DrawLine(0, 4, size, 4, fg);
                    break;
                case HatchStyle.DarkHorizontal:
                    canvas.DrawLine(0, 2, size, 2, fg);
                    canvas.DrawLine(0, 6, size, 6, fg);
                    break;
                case HatchStyle.Vertical:
                case HatchStyle.LightVertical:
                case HatchStyle.NarrowVertical:
                case HatchStyle.DashedVertical:
                    canvas.DrawLine(4, 0, 4, size, fg);
                    break;
                case HatchStyle.DarkVertical:
                    canvas.DrawLine(2, 0, 2, size, fg);
                    canvas.DrawLine(6, 0, 6, size, fg);
                    break;
                case HatchStyle.ForwardDiagonal:
                case HatchStyle.LightDownwardDiagonal:
                case HatchStyle.DarkDownwardDiagonal:
                case HatchStyle.WideDownwardDiagonal:
                case HatchStyle.DashedDownwardDiagonal:
                    canvas.DrawLine(0, 0, size, size, fg);
                    break;
                case HatchStyle.BackwardDiagonal:
                case HatchStyle.LightUpwardDiagonal:
                case HatchStyle.DarkUpwardDiagonal:
                case HatchStyle.WideUpwardDiagonal:
                case HatchStyle.DashedUpwardDiagonal:
                    canvas.DrawLine(0, size, size, 0, fg);
                    break;
                case HatchStyle.Cross:
                case HatchStyle.SmallGrid:
                case HatchStyle.DottedGrid:
                    canvas.DrawLine(0, 4, size, 4, fg);
                    canvas.DrawLine(4, 0, 4, size, fg);
                    break;
                case HatchStyle.DiagonalCross:
                case HatchStyle.OutlinedDiamond:
                case HatchStyle.DottedDiamond:
                    canvas.DrawLine(0, 0, size, size, fg);
                    canvas.DrawLine(0, size, size, 0, fg);
                    break;
                case HatchStyle.SmallCheckerBoard:
                case HatchStyle.LargeCheckerBoard:
                    fg.Style = SKPaintStyle.Fill;
                    canvas.DrawRect(0, 0, 4, 4, fg);
                    canvas.DrawRect(4, 4, 4, 4, fg);
                    break;
                default:
                    // Subtle dotted pattern for percent/specialty hatches
                    fg.Style = SKPaintStyle.Fill;
                    canvas.DrawRect(1, 1, 2, 2, fg);
                    canvas.DrawRect(5, 5, 2, 2, fg);
                    break;
            }

            paint.Color = SKColors.White;
            paint.Shader = SKShader.CreateBitmap(tile, SKShaderTileMode.Repeat, SKShaderTileMode.Repeat);
        }

        public override object Clone() => new HatchBrush(HatchStyle, ForegroundColor, BackgroundColor);
    }
}
