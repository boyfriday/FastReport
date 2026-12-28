// Licensed under the MIT License.
// SkiaSharp-backed System.Drawing.Graphics implementation.

using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using FastReport.SkiaDrawing;
using SkiaSharp;

namespace System.Drawing
{
    public sealed class Graphics : MarshalByRefObject, IDisposable
    {
        private SKCanvas _canvas;
        private readonly bool _ownsCanvas;
        private SKMatrix _transform = SKMatrix.CreateIdentity();
        private Region _clip = new Region();
        private float _dpiX = 96f;
        private float _dpiY = 96f;
        private GraphicsUnit _pageUnit = GraphicsUnit.Display;
        private float _pageScale = 1f;
        private bool _disposed;

        public SmoothingMode SmoothingMode { get; set; } = SmoothingMode.Default;
        public InterpolationMode InterpolationMode { get; set; } = InterpolationMode.Default;
        public TextRenderingHint TextRenderingHint { get; set; } = TextRenderingHint.SystemDefault;
        public CompositingQuality CompositingQuality { get; set; } = CompositingQuality.Default;
        public CompositingMode CompositingMode { get; set; } = CompositingMode.SourceOver;
        public PixelOffsetMode PixelOffsetMode { get; set; } = PixelOffsetMode.Default;

        public float DpiX => _dpiX;
        public float DpiY => _dpiY;

        public GraphicsUnit PageUnit
        {
            get => _pageUnit;
            set => _pageUnit = value;
        }

        public float PageScale
        {
            get => _pageScale;
            set => _pageScale = value > 0 ? value : 1f;
        }

        public Matrix Transform
        {
            get => new Matrix(_transform);
            set
            {
                _transform = value != null ? value._matrix : SKMatrix.CreateIdentity();
                _canvas.SetMatrix(_transform);
            }
        }

        public Region Clip
        {
            get => _clip.Clone();
            set
            {
                _clip.Dispose();
                _clip = value?.Clone() ?? new Region();
                ApplyClipToCanvas();
            }
        }

        public bool IsClipEmpty => _clip.IsEmptyInternal;
        public bool IsVisibleClipEmpty => _clip.IsEmptyInternal;
        public RectangleF ClipBounds => _clip.GetBounds(this);
        public RectangleF VisibleClipBounds => _clip.GetBounds(this);

        internal Graphics(SKCanvas canvas, bool ownsCanvas, float dpiX = 96f, float dpiY = 96f)
        {
            _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
            _ownsCanvas = ownsCanvas;
            _dpiX = dpiX > 0 ? dpiX : 96f;
            _dpiY = dpiY > 0 ? dpiY : 96f;
            _canvas.Save(); // Baseline save for clip resets
        }

        public static Graphics FromImage(Image image)
        {
            if (image == null) throw new ArgumentNullException(nameof(image));
            var bmp = image.GetSKBitmap();
            if (bmp == null) throw new ArgumentException("Image has no backing Skia bitmap.", nameof(image));
            var canvas = new SKCanvas(bmp);
            return new Graphics(canvas, true, image.HorizontalResolution, image.VerticalResolution);
        }

        public static Graphics FromHwnd(IntPtr hwnd)
        {
            var bmp = new SKBitmap(1, 1, SKColorType.Bgra8888, SKAlphaType.Unpremul);
            return new Graphics(new SKCanvas(bmp), true, 96f, 96f);
        }

        public static Graphics FromHdc(IntPtr hdc) => FromHwnd(hdc);

        public IntPtr GetHdc() => IntPtr.Zero;
        public void ReleaseHdc() { }
        public void ReleaseHdc(IntPtr hdc) { }

        public void Flush() => _canvas?.Flush();
        public void Flush(FlushIntention intention) => _canvas?.Flush();

        #region State & Transforms

        public GraphicsState Save()
        {
            int count = _canvas.Save();
            return new GraphicsState(
                count, _transform, _clip, _pageUnit, _pageScale,
                SmoothingMode, InterpolationMode, TextRenderingHint,
                CompositingQuality, CompositingMode, PixelOffsetMode);
        }

        public void Restore(GraphicsState gstate)
        {
            if (gstate == null) return;
            _canvas.RestoreToCount(gstate.SaveCount);
            _transform = gstate.Transform;
            _clip.Dispose();
            _clip = gstate.Clip?.Clone() ?? new Region();
            _pageUnit = gstate.PageUnit;
            _pageScale = gstate.PageScale;
            SmoothingMode = gstate.SmoothingMode;
            InterpolationMode = gstate.InterpolationMode;
            TextRenderingHint = gstate.TextRenderingHint;
            CompositingQuality = gstate.CompositingQuality;
            CompositingMode = gstate.CompositingMode;
            PixelOffsetMode = gstate.PixelOffsetMode;
        }

        public GraphicsContainer BeginContainer() => new GraphicsContainer(Save());
        public GraphicsContainer BeginContainer(RectangleF dstrect, RectangleF srcrect, GraphicsUnit unit) => new GraphicsContainer(Save());
        public GraphicsContainer BeginContainer(Rectangle dstrect, Rectangle srcrect, GraphicsUnit unit) => new GraphicsContainer(Save());
        public void EndContainer(GraphicsContainer container)
        {
            if (container != null) Restore(container.State);
        }

        public void ResetTransform()
        {
            _transform = SKMatrix.CreateIdentity();
            _canvas.SetMatrix(_transform);
        }

        public void MultiplyTransform(Matrix matrix) => MultiplyTransform(matrix, MatrixOrder.Prepend);

        public void MultiplyTransform(Matrix matrix, MatrixOrder order)
        {
            if (matrix == null) throw new ArgumentNullException(nameof(matrix));
            _transform = order == MatrixOrder.Prepend
                ? SKMatrix.Concat(_transform, matrix._matrix)
                : SKMatrix.Concat(matrix._matrix, _transform);
            _canvas.SetMatrix(_transform);
        }

        public void TranslateTransform(float dx, float dy) => TranslateTransform(dx, dy, MatrixOrder.Prepend);

        public void TranslateTransform(float dx, float dy, MatrixOrder order)
        {
            var t = SKMatrix.CreateTranslation(dx, dy);
            _transform = order == MatrixOrder.Prepend
                ? SKMatrix.Concat(_transform, t)
                : SKMatrix.Concat(t, _transform);
            _canvas.SetMatrix(_transform);
        }

        public void ScaleTransform(float sx, float sy) => ScaleTransform(sx, sy, MatrixOrder.Prepend);

        public void ScaleTransform(float sx, float sy, MatrixOrder order)
        {
            var s = SKMatrix.CreateScale(sx, sy);
            _transform = order == MatrixOrder.Prepend
                ? SKMatrix.Concat(_transform, s)
                : SKMatrix.Concat(s, _transform);
            _canvas.SetMatrix(_transform);
        }

        public void RotateTransform(float angle) => RotateTransform(angle, MatrixOrder.Prepend);

        public void RotateTransform(float angle, MatrixOrder order)
        {
            var r = SKMatrix.CreateRotationDegrees(angle);
            _transform = order == MatrixOrder.Prepend
                ? SKMatrix.Concat(_transform, r)
                : SKMatrix.Concat(r, _transform);
            _canvas.SetMatrix(_transform);
        }

        #endregion

        #region Clipping

        private void ApplyClipToCanvas()
        {
            // Restore to baseline and re-apply clip & transform
            _canvas.RestoreToCount(1);
            _canvas.Save();
            if (!_clip.IsInfiniteInternal)
            {
                if (_clip.IsEmptyInternal)
                    _canvas.ClipRect(SKRect.Empty);
                else if (_clip._path != null)
                    _canvas.ClipPath(_clip._path, SKClipOperation.Intersect, IsAntiAlias);
                else
                    _canvas.ClipRect(SkiaConvert.ToSKRect(_clip.GetBounds(this)));
            }
            _canvas.SetMatrix(_transform);
        }

        public void ResetClip()
        {
            _clip.MakeInfinite();
            ApplyClipToCanvas();
        }

        public void SetClip(RectangleF rect) => SetClip(rect, CombineMode.Replace);
        public void SetClip(Rectangle rect) => SetClip((RectangleF)rect, CombineMode.Replace);
        public void SetClip(Rectangle rect, CombineMode combineMode) => SetClip((RectangleF)rect, combineMode);

        public void SetClip(RectangleF rect, CombineMode combineMode)
        {
            // Transform rect by current transform into device space for clip tracking
            using var path = new GraphicsPath();
            path.AddRectangle(rect);
            SetClip(path, combineMode);
        }

        public void SetClip(GraphicsPath path) => SetClip(path, CombineMode.Replace);

        public void SetClip(GraphicsPath path, CombineMode combineMode)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            using var transformed = (GraphicsPath)path.Clone();
            transformed._path.Transform(_transform);

            switch (combineMode)
            {
                case CombineMode.Replace:
                    _clip.Dispose();
                    _clip = new Region(transformed);
                    break;
                case CombineMode.Intersect:
                    _clip.Intersect(transformed);
                    break;
                case CombineMode.Union:
                    _clip.Union(transformed);
                    break;
                case CombineMode.Xor:
                    _clip.Xor(transformed);
                    break;
                case CombineMode.Exclude:
                    _clip.Exclude(transformed);
                    break;
                case CombineMode.Complement:
                    _clip.Complement(transformed);
                    break;
            }
            ApplyClipToCanvas();
        }

        public void SetClip(Region region, CombineMode combineMode)
        {
            if (region == null) throw new ArgumentNullException(nameof(region));
            switch (combineMode)
            {
                case CombineMode.Replace:
                    _clip.Dispose();
                    _clip = region.Clone();
                    break;
                case CombineMode.Intersect: _clip.Intersect(region); break;
                case CombineMode.Union: _clip.Union(region); break;
                case CombineMode.Xor: _clip.Xor(region); break;
                case CombineMode.Exclude: _clip.Exclude(region); break;
                case CombineMode.Complement: _clip.Complement(region); break;
            }
            ApplyClipToCanvas();
        }

        public void SetClip(Graphics g, CombineMode combineMode = CombineMode.Replace)
        {
            if (g != null) SetClip(g._clip, combineMode);
        }

        public void IntersectClip(RectangleF rect) => SetClip(rect, CombineMode.Intersect);
        public void IntersectClip(Rectangle rect) => SetClip((RectangleF)rect, CombineMode.Intersect);
        public void IntersectClip(Region region) => SetClip(region, CombineMode.Intersect);
        public void ExcludeClip(Rectangle rect) => SetClip((RectangleF)rect, CombineMode.Exclude);
        public void ExcludeClip(Region region) => SetClip(region, CombineMode.Exclude);
        public void TranslateClip(float dx, float dy) { _clip.Translate(dx, dy); ApplyClipToCanvas(); }
        public void TranslateClip(int dx, int dy) => TranslateClip((float)dx, dy);

        public bool IsVisible(RectangleF rect) => _clip.IsVisible(rect);
        public bool IsVisible(Rectangle rect) => _clip.IsVisible(rect);
        public bool IsVisible(float x, float y, float width, float height) => _clip.IsVisible(x, y, width, height);
        public bool IsVisible(int x, int y, int width, int height) => _clip.IsVisible(x, y, width, height);
        public bool IsVisible(float x, float y) => _clip.IsVisible(x, y);
        public bool IsVisible(PointF point) => _clip.IsVisible(point);
        public bool IsVisible(int x, int y) => _clip.IsVisible(x, y);
        public bool IsVisible(Point point) => _clip.IsVisible(point);

        #endregion

        #region Paint Helpers

        private bool IsAntiAlias =>
            SmoothingMode == SmoothingMode.AntiAlias || SmoothingMode == SmoothingMode.HighQuality;

        private SKPaint CreateStrokePaint(Pen pen, SKRect? bounds = null)
        {
            var paint = new SKPaint
            {
                IsAntialias = IsAntiAlias,
                BlendMode = CompositingMode == CompositingMode.SourceCopy ? SKBlendMode.Src : SKBlendMode.SrcOver
            };
            pen.ApplyToPaint(paint, bounds);
            return paint;
        }

        private SKPaint CreateFillPaint(Brush brush, SKRect? bounds = null)
        {
            var paint = new SKPaint
            {
                Style = SKPaintStyle.Fill,
                IsAntialias = IsAntiAlias,
                BlendMode = CompositingMode == CompositingMode.SourceCopy ? SKBlendMode.Src : SKBlendMode.SrcOver
            };
            brush.ApplyToPaint(paint, bounds);
            return paint;
        }

        #endregion

        #region Clear & Geometry Drawing

        public void Clear(Color color)
        {
            _canvas.Clear(SkiaConvert.ToSKColor(color));
        }

        public void DrawLine(Pen pen, float x1, float y1, float x2, float y2)
        {
            if (pen == null) throw new ArgumentNullException(nameof(pen));
            using var paint = CreateStrokePaint(pen);
            _canvas.DrawLine(x1, y1, x2, y2, paint);
            DrawLineCaps(pen, x1, y1, x2, y2);
        }

        public void DrawLine(Pen pen, PointF pt1, PointF pt2) => DrawLine(pen, pt1.X, pt1.Y, pt2.X, pt2.Y);
        public void DrawLine(Pen pen, int x1, int y1, int x2, int y2) => DrawLine(pen, (float)x1, y1, x2, y2);
        public void DrawLine(Pen pen, Point pt1, Point pt2) => DrawLine(pen, pt1.X, pt1.Y, pt2.X, pt2.Y);

        private void DrawLineCaps(Pen pen, float x1, float y1, float x2, float y2)
        {
            if (pen.StartCap == LineCap.ArrowAnchor || pen.CustomStartCap is AdjustableArrowCap)
                DrawArrowCap(pen, x2, y2, x1, y1, pen.CustomStartCap as AdjustableArrowCap);
            if (pen.EndCap == LineCap.ArrowAnchor || pen.CustomEndCap is AdjustableArrowCap)
                DrawArrowCap(pen, x1, y1, x2, y2, pen.CustomEndCap as AdjustableArrowCap);
        }

        private void DrawArrowCap(Pen pen, float fromX, float fromY, float tipX, float tipY, AdjustableArrowCap custom)
        {
            float dx = tipX - fromX;
            float dy = tipY - fromY;
            float len = MathF.Sqrt(dx * dx + dy * dy);
            if (len < 1e-4f) return;

            float ux = dx / len;
            float uy = dy / len;
            float px = -uy;
            float py = ux;

            float w = (custom != null ? custom.Width : 3f) * Math.Max(pen.Width, 1f);
            float h = (custom != null ? custom.Height : 4f) * Math.Max(pen.Width, 1f);

            using var path = new SKPath();
            path.MoveTo(tipX, tipY);
            path.LineTo(tipX - ux * h + px * (w / 2f), tipY - uy * h + py * (w / 2f));
            path.LineTo(tipX - ux * h - px * (w / 2f), tipY - uy * h - py * (w / 2f));
            path.Close();

            using var paint = new SKPaint
            {
                Color = SkiaConvert.ToSKColor(pen.Color),
                Style = (custom == null || custom.Filled) ? SKPaintStyle.Fill : SKPaintStyle.Stroke,
                StrokeWidth = Math.Max(pen.Width, 1f),
                IsAntialias = IsAntiAlias
            };
            _canvas.DrawPath(path, paint);
        }

        public void DrawLines(Pen pen, PointF[] points)
        {
            if (pen == null) throw new ArgumentNullException(nameof(pen));
            if (points == null || points.Length < 2) return;
            using var path = new SKPath();
            path.MoveTo(points[0].X, points[0].Y);
            for (int i = 1; i < points.Length; i++)
                path.LineTo(points[i].X, points[i].Y);
            using var paint = CreateStrokePaint(pen);
            _canvas.DrawPath(path, paint);
        }

        public void DrawLines(Pen pen, Point[] points)
        {
            if (points == null || points.Length < 2) return;
            DrawLines(pen, Array.ConvertAll(points, p => (PointF)p));
        }

        public void DrawRectangle(Pen pen, float x, float y, float width, float height)
        {
            if (pen == null) throw new ArgumentNullException(nameof(pen));
            var r = SKRect.Create(x, y, width, height);
            using var paint = CreateStrokePaint(pen, r);
            _canvas.DrawRect(r, paint);
        }

        public void DrawRectangle(Pen pen, Rectangle rect) => DrawRectangle(pen, (float)rect.X, rect.Y, rect.Width, rect.Height);
        public void DrawRectangle(Pen pen, int x, int y, int width, int height) => DrawRectangle(pen, (float)x, y, width, height);

        public void DrawRectangles(Pen pen, RectangleF[] rects)
        {
            if (rects == null) return;
            foreach (var r in rects) DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
        }

        public void DrawRectangles(Pen pen, Rectangle[] rects)
        {
            if (rects == null) return;
            foreach (var r in rects) DrawRectangle(pen, r);
        }

        public void FillRectangle(Brush brush, float x, float y, float width, float height)
        {
            if (brush == null) throw new ArgumentNullException(nameof(brush));
            var r = SKRect.Create(x, y, width, height);
            using var paint = CreateFillPaint(brush, r);
            _canvas.DrawRect(r, paint);
        }

        public void FillRectangle(Brush brush, RectangleF rect) => FillRectangle(brush, rect.X, rect.Y, rect.Width, rect.Height);
        public void FillRectangle(Brush brush, Rectangle rect) => FillRectangle(brush, (float)rect.X, rect.Y, rect.Width, rect.Height);
        public void FillRectangle(Brush brush, int x, int y, int width, int height) => FillRectangle(brush, (float)x, y, width, height);

        public void FillRectangles(Brush brush, RectangleF[] rects)
        {
            if (rects == null) return;
            foreach (var r in rects) FillRectangle(brush, r);
        }

        public void FillRectangles(Brush brush, Rectangle[] rects)
        {
            if (rects == null) return;
            foreach (var r in rects) FillRectangle(brush, r);
        }

        public void DrawEllipse(Pen pen, float x, float y, float width, float height)
        {
            if (pen == null) throw new ArgumentNullException(nameof(pen));
            var r = SKRect.Create(x, y, width, height);
            using var paint = CreateStrokePaint(pen, r);
            _canvas.DrawOval(r, paint);
        }

        public void DrawEllipse(Pen pen, RectangleF rect) => DrawEllipse(pen, rect.X, rect.Y, rect.Width, rect.Height);
        public void DrawEllipse(Pen pen, Rectangle rect) => DrawEllipse(pen, (float)rect.X, rect.Y, rect.Width, rect.Height);
        public void DrawEllipse(Pen pen, int x, int y, int width, int height) => DrawEllipse(pen, (float)x, y, width, height);

        public void FillEllipse(Brush brush, float x, float y, float width, float height)
        {
            if (brush == null) throw new ArgumentNullException(nameof(brush));
            var r = SKRect.Create(x, y, width, height);
            using var paint = CreateFillPaint(brush, r);
            _canvas.DrawOval(r, paint);
        }

        public void FillEllipse(Brush brush, RectangleF rect) => FillEllipse(brush, rect.X, rect.Y, rect.Width, rect.Height);
        public void FillEllipse(Brush brush, Rectangle rect) => FillEllipse(brush, (float)rect.X, rect.Y, rect.Width, rect.Height);
        public void FillEllipse(Brush brush, int x, int y, int width, int height) => FillEllipse(brush, (float)x, y, width, height);

        public void DrawArc(Pen pen, float x, float y, float width, float height, float startAngle, float sweepAngle)
        {
            if (pen == null) throw new ArgumentNullException(nameof(pen));
            var r = SKRect.Create(x, y, width, height);
            using var paint = CreateStrokePaint(pen, r);
            _canvas.DrawArc(r, startAngle, sweepAngle, false, paint);
        }

        public void DrawArc(Pen pen, RectangleF rect, float startAngle, float sweepAngle)
            => DrawArc(pen, rect.X, rect.Y, rect.Width, rect.Height, startAngle, sweepAngle);
        public void DrawArc(Pen pen, Rectangle rect, float startAngle, float sweepAngle)
            => DrawArc(pen, (float)rect.X, rect.Y, rect.Width, rect.Height, startAngle, sweepAngle);
        public void DrawArc(Pen pen, int x, int y, int width, int height, int startAngle, int sweepAngle)
            => DrawArc(pen, (float)x, y, width, height, startAngle, sweepAngle);

        public void DrawPie(Pen pen, float x, float y, float width, float height, float startAngle, float sweepAngle)
        {
            if (pen == null) throw new ArgumentNullException(nameof(pen));
            var r = SKRect.Create(x, y, width, height);
            using var paint = CreateStrokePaint(pen, r);
            _canvas.DrawArc(r, startAngle, sweepAngle, true, paint);
        }

        public void DrawPie(Pen pen, RectangleF rect, float startAngle, float sweepAngle)
            => DrawPie(pen, rect.X, rect.Y, rect.Width, rect.Height, startAngle, sweepAngle);
        public void DrawPie(Pen pen, Rectangle rect, float startAngle, float sweepAngle)
            => DrawPie(pen, (float)rect.X, rect.Y, rect.Width, rect.Height, startAngle, sweepAngle);
        public void DrawPie(Pen pen, int x, int y, int width, int height, int startAngle, int sweepAngle)
            => DrawPie(pen, (float)x, y, width, height, startAngle, sweepAngle);

        public void FillPie(Brush brush, float x, float y, float width, float height, float startAngle, float sweepAngle)
        {
            if (brush == null) throw new ArgumentNullException(nameof(brush));
            var r = SKRect.Create(x, y, width, height);
            using var paint = CreateFillPaint(brush, r);
            _canvas.DrawArc(r, startAngle, sweepAngle, true, paint);
        }

        public void FillPie(Brush brush, Rectangle rect, float startAngle, float sweepAngle)
            => FillPie(brush, (float)rect.X, rect.Y, rect.Width, rect.Height, startAngle, sweepAngle);
        public void FillPie(Brush brush, int x, int y, int width, int height, int startAngle, int sweepAngle)
            => FillPie(brush, (float)x, y, width, height, startAngle, sweepAngle);

        public void DrawPolygon(Pen pen, PointF[] points)
        {
            if (pen == null) throw new ArgumentNullException(nameof(pen));
            if (points == null || points.Length < 2) return;
            using var path = new GraphicsPath();
            path.AddPolygon(points);
            DrawPath(pen, path);
        }

        public void DrawPolygon(Pen pen, Point[] points)
            => DrawPolygon(pen, points == null ? null : Array.ConvertAll(points, p => (PointF)p));

        public void FillPolygon(Brush brush, PointF[] points) => FillPolygon(brush, points, FillMode.Alternate);
        public void FillPolygon(Brush brush, Point[] points) => FillPolygon(brush, points, FillMode.Alternate);
        public void FillPolygon(Brush brush, Point[] points, FillMode fillMode)
            => FillPolygon(brush, points == null ? null : Array.ConvertAll(points, p => (PointF)p), fillMode);

        public void FillPolygon(Brush brush, PointF[] points, FillMode fillMode)
        {
            if (brush == null) throw new ArgumentNullException(nameof(brush));
            if (points == null || points.Length < 3) return;
            using var path = new GraphicsPath(fillMode);
            path.AddPolygon(points);
            FillPath(brush, path);
        }

        public void DrawPath(Pen pen, GraphicsPath path)
        {
            if (pen == null) throw new ArgumentNullException(nameof(pen));
            if (path == null) throw new ArgumentNullException(nameof(path));
            using var paint = CreateStrokePaint(pen, path._path.Bounds);
            _canvas.DrawPath(path._path, paint);
        }

        public void FillPath(Brush brush, GraphicsPath path)
        {
            if (brush == null) throw new ArgumentNullException(nameof(brush));
            if (path == null) throw new ArgumentNullException(nameof(path));
            using var paint = CreateFillPaint(brush, path._path.Bounds);
            _canvas.DrawPath(path._path, paint);
        }

        public void FillRegion(Brush brush, Region region)
        {
            if (brush == null) throw new ArgumentNullException(nameof(brush));
            if (region == null || region.IsEmptyInternal) return;
            using var paint = CreateFillPaint(brush);
            if (region._path != null)
                _canvas.DrawPath(region._path, paint);
            else
                _canvas.DrawRect(SkiaConvert.ToSKRect(region.GetBounds(this)), paint);
        }

        public void DrawBezier(Pen pen, float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4)
        {
            using var path = new GraphicsPath();
            path.AddBezier(x1, y1, x2, y2, x3, y3, x4, y4);
            DrawPath(pen, path);
        }

        public void DrawBezier(Pen pen, PointF pt1, PointF pt2, PointF pt3, PointF pt4)
            => DrawBezier(pen, pt1.X, pt1.Y, pt2.X, pt2.Y, pt3.X, pt3.Y, pt4.X, pt4.Y);
        public void DrawBezier(Pen pen, Point pt1, Point pt2, Point pt3, Point pt4)
            => DrawBezier(pen, pt1.X, pt1.Y, pt2.X, pt2.Y, pt3.X, pt3.Y, pt4.X, pt4.Y);

        public void DrawBeziers(Pen pen, PointF[] points)
        {
            using var path = new GraphicsPath();
            path.AddBeziers(points);
            DrawPath(pen, path);
        }

        public void DrawBeziers(Pen pen, Point[] points)
        {
            using var path = new GraphicsPath();
            path.AddBeziers(points);
            DrawPath(pen, path);
        }

        public void DrawCurve(Pen pen, PointF[] points) => DrawCurve(pen, points, 0, (points?.Length ?? 1) - 1, 0.5f);
        public void DrawCurve(Pen pen, PointF[] points, float tension) => DrawCurve(pen, points, 0, (points?.Length ?? 1) - 1, tension);
        public void DrawCurve(Pen pen, Point[] points) => DrawCurve(pen, Array.ConvertAll(points, p => (PointF)p));
        public void DrawCurve(Pen pen, Point[] points, float tension) => DrawCurve(pen, Array.ConvertAll(points, p => (PointF)p), tension);
        public void DrawCurve(Pen pen, Point[] points, int offset, int numberOfSegments, float tension)
            => DrawCurve(pen, Array.ConvertAll(points, p => (PointF)p), offset, numberOfSegments, tension);

        public void DrawCurve(Pen pen, PointF[] points, int offset, int numberOfSegments, float tension)
        {
            using var path = new GraphicsPath();
            path.AddCurve(points, offset, numberOfSegments, tension);
            DrawPath(pen, path);
        }

        public void DrawClosedCurve(Pen pen, PointF[] points, float tension = 0.5f, FillMode fillmode = FillMode.Alternate)
        {
            using var path = new GraphicsPath(fillmode);
            path.AddClosedCurve(points, tension);
            DrawPath(pen, path);
        }

        public void DrawClosedCurve(Pen pen, Point[] points, float tension = 0.5f, FillMode fillmode = FillMode.Alternate)
            => DrawClosedCurve(pen, Array.ConvertAll(points, p => (PointF)p), tension, fillmode);

        public void FillClosedCurve(Brush brush, PointF[] points, FillMode fillmode = FillMode.Alternate, float tension = 0.5f)
        {
            using var path = new GraphicsPath(fillmode);
            path.AddClosedCurve(points, tension);
            FillPath(brush, path);
        }

        public void FillClosedCurve(Brush brush, Point[] points, FillMode fillmode = FillMode.Alternate, float tension = 0.5f)
            => FillClosedCurve(brush, Array.ConvertAll(points, p => (PointF)p), fillmode, tension);

        #endregion

        #region Image Drawing

        private void DrawSKBitmapCore(SKBitmap bmp, SKRect srcRect, SKRect destRect, ImageAttributes imageAttr = null)
        {
            if (bmp == null) return;

            SKBitmap working = bmp;
            SKBitmap temp = null;

            // Handle ColorMap or ColorKey if specified in ImageAttributes
            if (imageAttr != null && (imageAttr._remapTable != null || imageAttr._colorKeyLow.HasValue))
            {
                temp = bmp.Copy();
                int w = temp.Width, h = temp.Height;
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        var px = temp.GetPixel(x, y);
                        if (imageAttr._colorKeyLow.HasValue && imageAttr._colorKeyHigh.HasValue)
                        {
                            var lo = imageAttr._colorKeyLow.Value;
                            var hi = imageAttr._colorKeyHigh.Value;
                            if (px.Red >= lo.R && px.Red <= hi.R &&
                                px.Green >= lo.G && px.Green <= hi.G &&
                                px.Blue >= lo.B && px.Blue <= hi.B)
                            {
                                temp.SetPixel(x, y, new SKColor(px.Red, px.Green, px.Blue, 0));
                                continue;
                            }
                        }
                        if (imageAttr._remapTable != null)
                        {
                            foreach (var map in imageAttr._remapTable)
                            {
                                if (px.Red == map.OldColor.R && px.Green == map.OldColor.G && px.Blue == map.OldColor.B)
                                {
                                    temp.SetPixel(x, y, SkiaConvert.ToSKColor(map.NewColor));
                                    break;
                                }
                            }
                        }
                    }
                }
                working = temp;
            }

            try
            {
                using var paint = new SKPaint
                {
                    IsAntialias = IsAntiAlias,
                    BlendMode = CompositingMode == CompositingMode.SourceCopy ? SKBlendMode.Src : SKBlendMode.SrcOver
                };
                if (imageAttr != null)
                {
                    paint.ColorFilter = imageAttr.CreateColorFilter();
                }

                var sampling = SkiaConvert.ToSKSamplingOptions(InterpolationMode);
                _canvas.DrawBitmap(working, srcRect, destRect, sampling, paint);
            }
            finally
            {
                temp?.Dispose();
            }
        }

        public void DrawImage(Image image, float x, float y)
        {
            if (image == null) throw new ArgumentNullException(nameof(image));
            DrawImage(image, x, y, image.Width, image.Height);
        }

        public void DrawImage(Image image, PointF point) => DrawImage(image, point.X, point.Y);
        public void DrawImage(Image image, Point point) => DrawImage(image, (float)point.X, point.Y);
        public void DrawImage(Image image, int x, int y) => DrawImage(image, (float)x, y);

        public void DrawImage(Image image, float x, float y, float width, float height)
        {
            if (image == null) throw new ArgumentNullException(nameof(image));
            var bmp = image.GetSKBitmap();
            if (bmp == null) return;
            DrawSKBitmapCore(bmp, new SKRect(0, 0, bmp.Width, bmp.Height), SKRect.Create(x, y, width, height));
        }

        public void DrawImage(Image image, int x, int y, int width, int height)
            => DrawImage(image, (float)x, y, width, height);

        public void DrawImage(Image image, RectangleF rect)
            => DrawImage(image, rect.X, rect.Y, rect.Width, rect.Height);

        public void DrawImage(Image image, Rectangle rect)
            => DrawImage(image, (float)rect.X, rect.Y, rect.Width, rect.Height);

        public void DrawImage(Image image, RectangleF destRect, RectangleF srcRect, GraphicsUnit srcUnit)
        {
            if (image == null) throw new ArgumentNullException(nameof(image));
            var bmp = image.GetSKBitmap();
            if (bmp == null) return;
            DrawSKBitmapCore(bmp, SkiaConvert.ToSKRect(srcRect), SkiaConvert.ToSKRect(destRect));
        }

        public void DrawImage(Image image, Rectangle destRect, Rectangle srcRect, GraphicsUnit srcUnit)
            => DrawImage(image, (RectangleF)destRect, (RectangleF)srcRect, srcUnit);

        public void DrawImage(Image image, Rectangle destRect, int srcX, int srcY, int srcWidth, int srcHeight, GraphicsUnit srcUnit, ImageAttributes imageAttr = null)
            => DrawImage(image, destRect, (float)srcX, srcY, srcWidth, srcHeight, srcUnit, imageAttr);

        public void DrawImage(Image image, Rectangle destRect, float srcX, float srcY, float srcWidth, float srcHeight, GraphicsUnit srcUnit, ImageAttributes imageAttrs = null)
        {
            if (image == null) throw new ArgumentNullException(nameof(image));
            var bmp = image.GetSKBitmap();
            if (bmp == null) return;
            DrawSKBitmapCore(bmp, SKRect.Create(srcX, srcY, srcWidth, srcHeight), SkiaConvert.ToSKRect(destRect), imageAttrs);
        }

        public void DrawImage(Image image, PointF[] destPoints)
        {
            if (image == null) throw new ArgumentNullException(nameof(image));
            if (destPoints == null || destPoints.Length < 3) return;
            DrawImage(image, destPoints, new RectangleF(0, 0, image.Width, image.Height), GraphicsUnit.Pixel, null);
        }

        public void DrawImage(Image image, Point[] destPoints)
            => DrawImage(image, destPoints == null ? null : Array.ConvertAll(destPoints, p => (PointF)p));

        public void DrawImage(Image image, PointF[] destPoints, RectangleF srcRect, GraphicsUnit srcUnit, ImageAttributes imageAttr = null)
        {
            if (image == null) throw new ArgumentNullException(nameof(image));
            if (destPoints == null || destPoints.Length < 3) return;
            var bmp = image.GetSKBitmap();
            if (bmp == null) return;

            // Compute affine transform mapping srcRect -> parallelogram (destPoints[0], destPoints[1], destPoints[2])
            using var mat = new Matrix(new RectangleF(0, 0, srcRect.Width, srcRect.Height), destPoints);
            var saved = _canvas.Save();
            try
            {
                var combined = SKMatrix.Concat(_transform, mat._matrix);
                _canvas.SetMatrix(combined);
                DrawSKBitmapCore(bmp, SkiaConvert.ToSKRect(srcRect), SKRect.Create(0, 0, srcRect.Width, srcRect.Height), imageAttr);
            }
            finally
            {
                _canvas.RestoreToCount(saved);
                _canvas.SetMatrix(_transform);
            }
        }

        public void DrawImageUnscaled(Image image, int x, int y)
        {
            if (image == null) throw new ArgumentNullException(nameof(image));
            DrawImage(image, x, y, image.Width, image.Height);
        }

        public void DrawImageUnscaled(Image image, Point point) => DrawImageUnscaled(image, point.X, point.Y);
        public void DrawImageUnscaled(Image image, Rectangle rect) => DrawImageUnscaled(image, rect.X, rect.Y);
        public void DrawImageUnscaled(Image image, int x, int y, int width, int height) => DrawImageUnscaled(image, x, y);

        public void DrawIcon(Icon icon, int x, int y)
        {
            if (icon == null) return;
            using var bmp = icon.ToBitmap();
            DrawImage(bmp, x, y);
        }

        public void DrawIcon(Icon icon, Rectangle targetRect)
        {
            if (icon == null) return;
            using var bmp = icon.ToBitmap();
            DrawImage(bmp, targetRect);
        }

        #endregion

        #region Text Rendering & Measurement

        private struct LayoutLine
        {
            public string Text;
            public int StartIndex;
            public int Length;
            public float Width;
        }

        private List<LayoutLine> LayoutText(string text, SKFont skFont, float maxWidth, StringFormat format)
        {
            var lines = new List<LayoutLine>();
            if (string.IsNullOrEmpty(text))
                return lines;

            bool noWrap = format != null && (format.FormatFlags & StringFormatFlags.NoWrap) != 0;
            bool measureTrailing = format != null && (format.FormatFlags & StringFormatFlags.MeasureTrailingSpaces) != 0;
            bool hasLimit = !noWrap && maxWidth > 0 && !float.IsInfinity(maxWidth) && maxWidth < 1e7f;

            int pos = 0;
            int len = text.Length;
            while (pos <= len)
            {
                int nlIdx = text.IndexOf('\n', pos);
                int segEnd = nlIdx >= 0 ? nlIdx : len;
                int segLen = segEnd - pos;
                if (segLen > 0 && text[segEnd - 1] == '\r')
                    segLen--;

                string paragraph = text.Substring(pos, segLen);
                if (paragraph.Length == 0)
                {
                    lines.Add(new LayoutLine { Text = string.Empty, StartIndex = pos, Length = 0, Width = 0 });
                }
                else if (!hasLimit)
                {
                    float w = MeasureLineWidth(paragraph, skFont, format, measureTrailing);
                    lines.Add(new LayoutLine { Text = paragraph, StartIndex = pos, Length = segLen, Width = w });
                }
                else
                {
                    WrapParagraph(paragraph, pos, skFont, maxWidth, format, measureTrailing, lines);
                }

                if (nlIdx < 0) break;
                pos = nlIdx + 1;
            }

            return lines;
        }

        private static void WrapParagraph(
            string paragraph,
            int baseIndex,
            SKFont skFont,
            float maxWidth,
            StringFormat format,
            bool measureTrailing,
            List<LayoutLine> lines)
        {
            int idx = 0;
            int total = paragraph.Length;
            while (idx < total)
            {
                string remaining = paragraph.Substring(idx);
                float remWidth = MeasureLineWidth(remaining, skFont, format, measureTrailing);
                if (remWidth <= maxWidth)
                {
                    lines.Add(new LayoutLine
                    {
                        Text = remaining,
                        StartIndex = baseIndex + idx,
                        Length = remaining.Length,
                        Width = remWidth
                    });
                    break;
                }

                // Binary search max characters fitting in maxWidth
                int lo = 1, hi = remaining.Length;
                while (lo < hi)
                {
                    int mid = (lo + hi + 1) / 2;
                    float w = MeasureLineWidth(remaining.Substring(0, mid), skFont, format, false);
                    if (w <= maxWidth) lo = mid;
                    else hi = mid - 1;
                }

                int take = lo;
                // Try breaking on whitespace
                if (take < remaining.Length && !char.IsWhiteSpace(remaining[take]))
                {
                    int lastSpace = remaining.LastIndexOf(' ', take - 1);
                    if (lastSpace > 0)
                        take = lastSpace + 1;
                }

                string slice = remaining.Substring(0, take);
                string trimmed = measureTrailing ? slice : slice.TrimEnd(' ');
                float sliceWidth = MeasureLineWidth(trimmed, skFont, format, measureTrailing);
                lines.Add(new LayoutLine
                {
                    Text = trimmed,
                    StartIndex = baseIndex + idx,
                    Length = take,
                    Width = sliceWidth
                });
                idx += take;
            }
        }

        private static float MeasureLineWidth(string line, SKFont skFont, StringFormat format, bool includeTrailingSpaces)
        {
            if (string.IsNullOrEmpty(line)) return 0f;

            string text = includeTrailingSpaces ? line : line.TrimEnd(' ');
            if (text.Length == 0)
            {
                return includeTrailingSpaces ? skFont.MeasureText(line) : 0f;
            }

            if (text.IndexOf('\t') < 0)
                return skFont.MeasureText(text);

            // Handle tab stops
            float firstTab = 0f;
            float[] stops = format != null ? format.GetTabStops(out firstTab) : Array.Empty<float>();
            float defaultTab = skFont.MeasureText("    ");
            float x = 0f;
            int tabIdx = 0;
            string[] parts = text.Split('\t');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length > 0)
                    x += skFont.MeasureText(parts[i]);
                if (i < parts.Length - 1)
                {
                    float nextStop = GetNextTabStop(x, firstTab, stops, defaultTab, ref tabIdx);
                    x = Math.Max(x + skFont.MeasureText(" "), nextStop);
                }
            }
            return x;
        }

        private static float GetNextTabStop(float currentX, float firstTab, float[] stops, float defaultTab, ref int stopIdx)
        {
            if (stops != null && stops.Length > 0)
            {
                float acc = firstTab;
                for (int i = 0; i < stops.Length; i++)
                {
                    acc += stops[i];
                    if (acc > currentX + 0.5f)
                        return acc;
                }
                float last = stops[^1] > 0 ? stops[^1] : defaultTab;
                return acc + last;
            }
            return ((int)(currentX / defaultTab) + 1) * defaultTab;
        }

        private static float GetLineHeight(Font font, SKFont skFont, float dpi)
        {
            var m = skFont.Metrics;
            float h = -m.Ascent + m.Descent + m.Leading;
            return h > 0 ? h : font.GetHeight(dpi);
        }

        public void DrawString(string s, Font font, Brush brush, float x, float y)
            => DrawString(s, font, brush, new RectangleF(x, y, 0, 0), null);

        public void DrawString(string s, Font font, Brush brush, PointF point)
            => DrawString(s, font, brush, new RectangleF(point.X, point.Y, 0, 0), null);

        public void DrawString(string s, Font font, Brush brush, float x, float y, StringFormat format)
            => DrawString(s, font, brush, new RectangleF(x, y, 0, 0), format);

        public void DrawString(string s, Font font, Brush brush, PointF point, StringFormat format)
            => DrawString(s, font, brush, new RectangleF(point.X, point.Y, 0, 0), format);

        public void DrawString(string s, Font font, Brush brush, RectangleF layoutRectangle)
            => DrawString(s, font, brush, layoutRectangle, null);

        public void DrawString(string s, Font font, Brush brush, RectangleF layoutRectangle, StringFormat format)
        {
            if (string.IsNullOrEmpty(s) || font == null || brush == null) return;

            using var skFont = font.CreateSKFont(_dpiY);
            using var paint = CreateFillPaint(brush, SkiaConvert.ToSKRect(layoutRectangle));
            paint.IsAntialias = TextRenderingHint != TextRenderingHint.SingleBitPerPixel &&
                                TextRenderingHint != TextRenderingHint.SingleBitPerPixelGridFit;

            bool vertical = format != null && (format.FormatFlags & StringFormatFlags.DirectionVertical) != 0;
            bool noClip = format != null && (format.FormatFlags & StringFormatFlags.NoClip) != 0;
            bool hasRect = layoutRectangle.Width > 0 && layoutRectangle.Height > 0;

            int saved = _canvas.Save();
            try
            {
                if (hasRect && !noClip)
                    _canvas.ClipRect(SkiaConvert.ToSKRect(layoutRectangle));

                float boxWidth = layoutRectangle.Width;
                float boxHeight = layoutRectangle.Height;
                float originX = layoutRectangle.X;
                float originY = layoutRectangle.Y;

                if (vertical)
                {
                    _canvas.Translate(layoutRectangle.Right, layoutRectangle.Top);
                    _canvas.RotateDegrees(90f);
                    originX = 0;
                    originY = 0;
                    boxWidth = layoutRectangle.Height;
                    boxHeight = layoutRectangle.Width;
                }

                var lines = LayoutText(s, skFont, boxWidth, format);
                if (lines.Count == 0) return;

                float lineHeight = GetLineHeight(font, skFont, _dpiY);
                float totalHeight = lines.Count * lineHeight;
                var metrics = skFont.Metrics;

                float startY = originY;
                if (boxHeight > 0 && format != null)
                {
                    if (format.LineAlignment == StringAlignment.Center)
                        startY = originY + (boxHeight - totalHeight) / 2f;
                    else if (format.LineAlignment == StringAlignment.Far)
                        startY = originY + boxHeight - totalHeight;
                }

                for (int i = 0; i < lines.Count; i++)
                {
                    var line = lines[i];
                    float lineY = startY + i * lineHeight;
                    float baselineY = lineY - metrics.Ascent;

                    float lineX = originX;
                    if (format != null)
                    {
                        if (format.Alignment == StringAlignment.Center)
                            lineX = boxWidth > 0 ? originX + (boxWidth - line.Width) / 2f : originX - line.Width / 2f;
                        else if (format.Alignment == StringAlignment.Far)
                            lineX = boxWidth > 0 ? originX + boxWidth - line.Width : originX - line.Width;
                    }

                    if (!string.IsNullOrEmpty(line.Text))
                    {
                        DrawLineWithTabs(line.Text, lineX, baselineY, skFont, paint, format);

                        if (font.Underline)
                        {
                            float uy = baselineY + (metrics.UnderlinePosition ?? Math.Max(1f, metrics.Descent * 0.4f));
                            float uw = Math.Max(1f, metrics.UnderlineThickness ?? font.GetPixelSize(_dpiY) / 14f);
                            using var linePaint = new SKPaint { Color = paint.Color, StrokeWidth = uw, IsAntialias = true };
                            _canvas.DrawLine(lineX, uy, lineX + line.Width, uy, linePaint);
                        }
                        if (font.Strikeout)
                        {
                            float sy = baselineY + (metrics.StrikeoutPosition ?? metrics.Ascent * 0.35f);
                            float sw = Math.Max(1f, metrics.StrikeoutThickness ?? font.GetPixelSize(_dpiY) / 14f);
                            using var linePaint = new SKPaint { Color = paint.Color, StrokeWidth = sw, IsAntialias = true };
                            _canvas.DrawLine(lineX, sy, lineX + line.Width, sy, linePaint);
                        }
                    }
                }
            }
            finally
            {
                _canvas.RestoreToCount(saved);
            }
        }

        private void DrawLineWithTabs(string line, float startX, float baselineY, SKFont skFont, SKPaint paint, StringFormat format)
        {
            if (line.IndexOf('\t') < 0)
            {
                _canvas.DrawText(line, startX, baselineY, SKTextAlign.Left, skFont, paint);
                return;
            }

            float firstTab = 0f;
            float[] stops = format != null ? format.GetTabStops(out firstTab) : Array.Empty<float>();
            float defaultTab = skFont.MeasureText("    ");
            float relX = 0f;
            int tabIdx = 0;
            string[] parts = line.Split('\t');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length > 0)
                {
                    _canvas.DrawText(parts[i], startX + relX, baselineY, SKTextAlign.Left, skFont, paint);
                    relX += skFont.MeasureText(parts[i]);
                }
                if (i < parts.Length - 1)
                {
                    float nextStop = GetNextTabStop(relX, firstTab, stops, defaultTab, ref tabIdx);
                    relX = Math.Max(relX + skFont.MeasureText(" "), nextStop);
                }
            }
        }

        public SizeF MeasureString(string text, Font font)
            => MeasureString(text, font, new SizeF(float.PositiveInfinity, float.PositiveInfinity), null, out _, out _);

        public SizeF MeasureString(string text, Font font, int width)
            => MeasureString(text, font, new SizeF(width, float.PositiveInfinity), null, out _, out _);

        public SizeF MeasureString(string text, Font font, SizeF layoutArea)
            => MeasureString(text, font, layoutArea, null, out _, out _);

        public SizeF MeasureString(string text, Font font, int width, StringFormat format)
            => MeasureString(text, font, new SizeF(width, float.PositiveInfinity), format, out _, out _);

        public SizeF MeasureString(string text, Font font, PointF origin, StringFormat stringFormat)
            => MeasureString(text, font, new SizeF(float.PositiveInfinity, float.PositiveInfinity), stringFormat, out _, out _);

        public SizeF MeasureString(string text, Font font, SizeF layoutArea, StringFormat stringFormat)
            => MeasureString(text, font, layoutArea, stringFormat, out _, out _);

        public SizeF MeasureString(string text, Font font, SizeF layoutArea, StringFormat stringFormat, out int charactersFitted, out int linesFilled)
        {
            charactersFitted = 0;
            linesFilled = 0;
            if (string.IsNullOrEmpty(text) || font == null)
                return SizeF.Empty;

            using var skFont = font.CreateSKFont(_dpiY);
            bool vertical = stringFormat != null && (stringFormat.FormatFlags & StringFormatFlags.DirectionVertical) != 0;
            float maxWidth = vertical ? layoutArea.Height : layoutArea.Width;
            float maxHeight = vertical ? layoutArea.Width : layoutArea.Height;

            var lines = LayoutText(text, skFont, maxWidth, stringFormat);
            float lineHeight = GetLineHeight(font, skFont, _dpiY);

            float maxLineW = 0f;
            int fitLines = 0;
            int fitChars = 0;
            bool hasHeightLimit = maxHeight > 0 && !float.IsInfinity(maxHeight) && maxHeight < 1e7f;

            for (int i = 0; i < lines.Count; i++)
            {
                if (hasHeightLimit && (i + 1) * lineHeight > maxHeight && i > 0)
                    break;
                fitLines++;
                if (lines[i].Width > maxLineW)
                    maxLineW = lines[i].Width;
                fitChars = lines[i].StartIndex + lines[i].Length;
            }

            linesFilled = fitLines;
            charactersFitted = Math.Min(text.Length, fitChars);
            float totalH = fitLines * lineHeight;

            // Add small GDI+ padding unless GenericTypographic (FitBlackBox)
            bool typographic = stringFormat != null && (stringFormat.FormatFlags & StringFormatFlags.FitBlackBox) != 0;
            float extraW = typographic ? 0f : skFont.Size * 0.12f;

            return vertical
                ? new SizeF(totalH, maxLineW + extraW)
                : new SizeF(maxLineW + extraW, totalH);
        }

        public Region[] MeasureCharacterRanges(string text, Font font, RectangleF layoutRect, StringFormat stringFormat)
        {
            if (stringFormat == null || stringFormat._measurableRanges == null || stringFormat._measurableRanges.Length == 0)
                return Array.Empty<Region>();

            var ranges = stringFormat._measurableRanges;
            var result = new Region[ranges.Length];
            if (string.IsNullOrEmpty(text) || font == null)
            {
                for (int i = 0; i < ranges.Length; i++)
                {
                    var r = new Region();
                    r.MakeEmpty();
                    result[i] = r;
                }
                return result;
            }

            using var skFont = font.CreateSKFont(_dpiY);
            var lines = LayoutText(text, skFont, layoutRect.Width, stringFormat);
            float lineHeight = GetLineHeight(font, skFont, _dpiY);
            float totalHeight = lines.Count * lineHeight;

            float startY = layoutRect.Y;
            if (layoutRect.Height > 0)
            {
                if (stringFormat.LineAlignment == StringAlignment.Center)
                    startY = layoutRect.Y + (layoutRect.Height - totalHeight) / 2f;
                else if (stringFormat.LineAlignment == StringAlignment.Far)
                    startY = layoutRect.Y + layoutRect.Height - totalHeight;
            }

            for (int rIdx = 0; rIdx < ranges.Length; rIdx++)
            {
                var range = ranges[rIdx];
                int rStart = range.First;
                int rEnd = range.First + range.Length;
                Region reg = null;

                for (int lIdx = 0; lIdx < lines.Count; lIdx++)
                {
                    var line = lines[lIdx];
                    int lStart = line.StartIndex;
                    int lEnd = lStart + line.Text.Length;

                    int oStart = Math.Max(rStart, lStart);
                    int oEnd = Math.Min(rEnd, lEnd);
                    if (oEnd <= oStart) continue;

                    float lineX = layoutRect.X;
                    if (stringFormat.Alignment == StringAlignment.Center && layoutRect.Width > 0)
                        lineX = layoutRect.X + (layoutRect.Width - line.Width) / 2f;
                    else if (stringFormat.Alignment == StringAlignment.Far && layoutRect.Width > 0)
                        lineX = layoutRect.X + layoutRect.Width - line.Width;

                    string prefix = line.Text.Substring(0, oStart - lStart);
                    string slice = line.Text.Substring(oStart - lStart, oEnd - oStart);

                    float xOffset = prefix.Length > 0 ? skFont.MeasureText(prefix) : 0f;
                    float sliceW = slice.Length > 0 ? skFont.MeasureText(slice) : 0f;
                    var charRect = new RectangleF(lineX + xOffset, startY + lIdx * lineHeight, sliceW, lineHeight);

                    if (reg == null) reg = new Region(charRect);
                    else reg.Union(charRect);
                }

                if (reg == null)
                {
                    reg = new Region();
                    reg.MakeEmpty();
                }
                result[rIdx] = reg;
            }

            return result;
        }

        #endregion

        public void Dispose()
        {
            if (!_disposed)
            {
                _clip?.Dispose();
                if (_ownsCanvas)
                    _canvas?.Dispose();
                _canvas = null;
                _disposed = true;
            }
        }
    }
}
