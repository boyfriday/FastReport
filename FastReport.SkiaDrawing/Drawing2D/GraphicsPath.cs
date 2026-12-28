// Licensed under the MIT License.
// SkiaSharp-backed System.Drawing.Drawing2D.GraphicsPath.

using System;
using System.Collections.Generic;
using FastReport.SkiaDrawing;
using SkiaSharp;

namespace System.Drawing.Drawing2D
{
    public sealed class GraphicsPath : MarshalByRefObject, ICloneable, IDisposable
    {
        internal SKPath _path;
        private FillMode _fillMode;
        private bool _figureStarted;
        private bool _disposed;

        public GraphicsPath() : this(FillMode.Alternate) { }

        public GraphicsPath(FillMode fillMode)
        {
            _fillMode = fillMode;
            _path = new SKPath { FillType = SkiaConvert.ToSKFillType(fillMode) };
        }

        public GraphicsPath(PointF[] pts, byte[] types) : this(pts, types, FillMode.Alternate) { }

        public GraphicsPath(PointF[] pts, byte[] types, FillMode fillMode) : this(fillMode)
        {
            if (pts == null) throw new ArgumentNullException(nameof(pts));
            if (types == null) throw new ArgumentNullException(nameof(types));
            if (pts.Length != types.Length) throw new ArgumentException("pts and types must have equal length.");

            int i = 0;
            while (i < pts.Length)
            {
                byte t = types[i];
                byte baseType = (byte)(t & (byte)PathPointType.PathTypeMask);
                bool close = (t & (byte)PathPointType.CloseSubpath) != 0;

                if (baseType == (byte)PathPointType.Start)
                {
                    _path.MoveTo(pts[i].X, pts[i].Y);
                    _figureStarted = true;
                    i++;
                }
                else if (baseType == (byte)PathPointType.Line)
                {
                    _path.LineTo(pts[i].X, pts[i].Y);
                    if (close) { _path.Close(); _figureStarted = false; }
                    i++;
                }
                else if (baseType == (byte)PathPointType.Bezier && i + 2 < pts.Length)
                {
                    bool closeEnd = (types[i + 2] & (byte)PathPointType.CloseSubpath) != 0;
                    _path.CubicTo(
                        pts[i].X, pts[i].Y,
                        pts[i + 1].X, pts[i + 1].Y,
                        pts[i + 2].X, pts[i + 2].Y);
                    if (closeEnd) { _path.Close(); _figureStarted = false; }
                    i += 3;
                }
                else
                {
                    _path.LineTo(pts[i].X, pts[i].Y);
                    if (close) { _path.Close(); _figureStarted = false; }
                    i++;
                }
            }
        }

        public GraphicsPath(Point[] pts, byte[] types) : this(pts, types, FillMode.Alternate) { }

        public GraphicsPath(Point[] pts, byte[] types, FillMode fillMode)
            : this(pts == null ? null : Array.ConvertAll(pts, p => (PointF)p), types, fillMode)
        {
        }

        private GraphicsPath(SKPath path, FillMode fillMode)
        {
            _path = new SKPath(path);
            _fillMode = fillMode;
            _path.FillType = SkiaConvert.ToSKFillType(fillMode);
        }

        public FillMode FillMode
        {
            get => _fillMode;
            set
            {
                _fillMode = value;
                _path.FillType = SkiaConvert.ToSKFillType(value);
            }
        }

        public int PointCount => PathData.Points.Length;
        public PointF[] PathPoints => PathData.Points;
        public byte[] PathTypes => PathData.Types;

        public PathData PathData
        {
            get
            {
                var points = new List<PointF>();
                var types = new List<byte>();
                var pts = new SKPoint[4];
                using var iter = _path.CreateRawIterator();
                SKPathVerb verb;
                while ((verb = iter.Next(pts)) != SKPathVerb.Done)
                {
                    switch (verb)
                    {
                        case SKPathVerb.Move:
                            points.Add(new PointF(pts[0].X, pts[0].Y));
                            types.Add((byte)PathPointType.Start);
                            break;
                        case SKPathVerb.Line:
                            points.Add(new PointF(pts[1].X, pts[1].Y));
                            types.Add((byte)PathPointType.Line);
                            break;
                        case SKPathVerb.Quad:
                            // Elevate quadratic to cubic bezier
                            var c1 = new PointF(pts[0].X + 2f / 3f * (pts[1].X - pts[0].X), pts[0].Y + 2f / 3f * (pts[1].Y - pts[0].Y));
                            var c2 = new PointF(pts[2].X + 2f / 3f * (pts[1].X - pts[2].X), pts[2].Y + 2f / 3f * (pts[1].Y - pts[2].Y));
                            points.Add(c1); types.Add((byte)PathPointType.Bezier);
                            points.Add(c2); types.Add((byte)PathPointType.Bezier);
                            points.Add(new PointF(pts[2].X, pts[2].Y)); types.Add((byte)PathPointType.Bezier);
                            break;
                        case SKPathVerb.Conic:
                            var quadPts = SKPath.ConvertConicToQuads(pts[0], pts[1], pts[2], iter.ConicWeight(), 1);
                            for (int q = 0; q + 2 < quadPts.Length; q += 2)
                            {
                                var q0 = quadPts[q]; var q1 = quadPts[q + 1]; var q2 = quadPts[q + 2];
                                points.Add(new PointF(q0.X + 2f / 3f * (q1.X - q0.X), q0.Y + 2f / 3f * (q1.Y - q0.Y)));
                                types.Add((byte)PathPointType.Bezier);
                                points.Add(new PointF(q2.X + 2f / 3f * (q1.X - q2.X), q2.Y + 2f / 3f * (q1.Y - q2.Y)));
                                types.Add((byte)PathPointType.Bezier);
                                points.Add(new PointF(q2.X, q2.Y));
                                types.Add((byte)PathPointType.Bezier);
                            }
                            break;
                        case SKPathVerb.Cubic:
                            points.Add(new PointF(pts[1].X, pts[1].Y)); types.Add((byte)PathPointType.Bezier);
                            points.Add(new PointF(pts[2].X, pts[2].Y)); types.Add((byte)PathPointType.Bezier);
                            points.Add(new PointF(pts[3].X, pts[3].Y)); types.Add((byte)PathPointType.Bezier);
                            break;
                        case SKPathVerb.Close:
                            if (types.Count > 0)
                                types[types.Count - 1] |= (byte)PathPointType.CloseSubpath;
                            break;
                    }
                }
                return new PathData { Points = points.ToArray(), Types = types.ToArray() };
            }
        }

        public PointF GetLastPoint()
        {
            var pt = _path.LastPoint;
            return new PointF(pt.X, pt.Y);
        }

        public void Reset()
        {
            _path.Reset();
            _path.FillType = SkiaConvert.ToSKFillType(_fillMode);
            _figureStarted = false;
        }

        public void StartFigure()
        {
            _figureStarted = false;
        }

        public void CloseFigure()
        {
            _path.Close();
            _figureStarted = false;
        }

        public void CloseAllFigures()
        {
            _path.Close();
            _figureStarted = false;
        }

        private void MoveOrLineTo(float x, float y)
        {
            if (!_figureStarted || _path.IsEmpty)
            {
                _path.MoveTo(x, y);
                _figureStarted = true;
            }
            else
            {
                var last = _path.LastPoint;
                if (Math.Abs(last.X - x) > 1e-4f || Math.Abs(last.Y - y) > 1e-4f)
                    _path.LineTo(x, y);
            }
        }

        public void AddLine(float x1, float y1, float x2, float y2)
        {
            MoveOrLineTo(x1, y1);
            _path.LineTo(x2, y2);
        }

        public void AddLine(PointF pt1, PointF pt2) => AddLine(pt1.X, pt1.Y, pt2.X, pt2.Y);
        public void AddLine(int x1, int y1, int x2, int y2) => AddLine((float)x1, y1, x2, y2);
        public void AddLine(Point pt1, Point pt2) => AddLine(pt1.X, pt1.Y, pt2.X, pt2.Y);

        public void AddLines(PointF[] points)
        {
            if (points == null || points.Length < 2) return;
            MoveOrLineTo(points[0].X, points[0].Y);
            for (int i = 1; i < points.Length; i++)
                _path.LineTo(points[i].X, points[i].Y);
        }

        public void AddLines(Point[] points)
        {
            if (points == null || points.Length < 2) return;
            MoveOrLineTo(points[0].X, points[0].Y);
            for (int i = 1; i < points.Length; i++)
                _path.LineTo(points[i].X, points[i].Y);
        }

        public void AddRectangle(RectangleF rect)
        {
            _path.AddRect(SkiaConvert.ToSKRect(rect));
            _figureStarted = false;
        }

        public void AddRectangle(Rectangle rect) => AddRectangle((RectangleF)rect);

        public void AddRectangles(RectangleF[] rects)
        {
            if (rects == null) return;
            foreach (var r in rects) AddRectangle(r);
        }

        public void AddRectangles(Rectangle[] rects)
        {
            if (rects == null) return;
            foreach (var r in rects) AddRectangle(r);
        }

        public void AddEllipse(RectangleF rect)
        {
            _path.AddOval(SkiaConvert.ToSKRect(rect));
            _figureStarted = false;
        }

        public void AddEllipse(Rectangle rect) => AddEllipse((RectangleF)rect);
        public void AddEllipse(float x, float y, float width, float height) => AddEllipse(new RectangleF(x, y, width, height));
        public void AddEllipse(int x, int y, int width, int height) => AddEllipse(new RectangleF(x, y, width, height));

        public void AddArc(RectangleF rect, float startAngle, float sweepAngle)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            var skRect = SkiaConvert.ToSKRect(rect);
            if (Math.Abs(sweepAngle) >= 360f)
            {
                _path.AddOval(skRect);
                _figureStarted = false;
                return;
            }
            _path.ArcTo(skRect, startAngle, sweepAngle, !_figureStarted);
            _figureStarted = true;
        }

        public void AddArc(Rectangle rect, float startAngle, float sweepAngle) => AddArc((RectangleF)rect, startAngle, sweepAngle);
        public void AddArc(float x, float y, float width, float height, float startAngle, float sweepAngle) => AddArc(new RectangleF(x, y, width, height), startAngle, sweepAngle);
        public void AddArc(int x, int y, int width, int height, float startAngle, float sweepAngle) => AddArc(new RectangleF(x, y, width, height), startAngle, sweepAngle);

        public void AddPie(float x, float y, float width, float height, float startAngle, float sweepAngle)
        {
            var rect = SKRect.Create(x, y, width, height);
            float cx = rect.MidX, cy = rect.MidY;
            _path.MoveTo(cx, cy);
            _path.ArcTo(rect, startAngle, sweepAngle, false);
            _path.Close();
            _figureStarted = false;
        }

        public void AddPie(Rectangle rect, float startAngle, float sweepAngle) => AddPie(rect.X, rect.Y, rect.Width, rect.Height, startAngle, sweepAngle);
        public void AddPie(int x, int y, int width, int height, float startAngle, float sweepAngle) => AddPie((float)x, y, width, height, startAngle, sweepAngle);

        public void AddPolygon(PointF[] points)
        {
            if (points == null || points.Length < 3) return;
            var skPts = new SKPoint[points.Length];
            for (int i = 0; i < points.Length; i++)
                skPts[i] = new SKPoint(points[i].X, points[i].Y);
            _path.AddPoly(skPts, true);
            _figureStarted = false;
        }

        public void AddPolygon(Point[] points)
        {
            if (points == null || points.Length < 3) return;
            var skPts = new SKPoint[points.Length];
            for (int i = 0; i < points.Length; i++)
                skPts[i] = new SKPoint(points[i].X, points[i].Y);
            _path.AddPoly(skPts, true);
            _figureStarted = false;
        }

        public void AddBezier(float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4)
        {
            MoveOrLineTo(x1, y1);
            _path.CubicTo(x2, y2, x3, y3, x4, y4);
        }

        public void AddBezier(PointF pt1, PointF pt2, PointF pt3, PointF pt4)
            => AddBezier(pt1.X, pt1.Y, pt2.X, pt2.Y, pt3.X, pt3.Y, pt4.X, pt4.Y);

        public void AddBezier(int x1, int y1, int x2, int y2, int x3, int y3, int x4, int y4)
            => AddBezier((float)x1, y1, x2, y2, x3, y3, x4, y4);

        public void AddBezier(Point pt1, Point pt2, Point pt3, Point pt4)
            => AddBezier(pt1.X, pt1.Y, pt2.X, pt2.Y, pt3.X, pt3.Y, pt4.X, pt4.Y);

        public void AddBeziers(PointF[] points)
        {
            if (points == null || points.Length < 4) return;
            MoveOrLineTo(points[0].X, points[0].Y);
            for (int i = 1; i + 2 < points.Length; i += 3)
                _path.CubicTo(points[i].X, points[i].Y, points[i + 1].X, points[i + 1].Y, points[i + 2].X, points[i + 2].Y);
        }

        public void AddBeziers(params Point[] points)
        {
            if (points == null || points.Length < 4) return;
            AddBeziers(Array.ConvertAll(points, p => (PointF)p));
        }

        public void AddCurve(PointF[] points) => AddCurve(points, 0, (points?.Length ?? 1) - 1, 0.5f);
        public void AddCurve(PointF[] points, float tension) => AddCurve(points, 0, (points?.Length ?? 1) - 1, tension);
        public void AddCurve(Point[] points) => AddCurve(Array.ConvertAll(points, p => (PointF)p));
        public void AddCurve(Point[] points, float tension) => AddCurve(Array.ConvertAll(points, p => (PointF)p), tension);

        public void AddCurve(PointF[] points, int offset, int numberOfSegments, float tension)
        {
            if (points == null || points.Length < 2 || numberOfSegments < 1) return;
            int end = Math.Min(offset + numberOfSegments, points.Length - 1);
            MoveOrLineTo(points[offset].X, points[offset].Y);

            if (tension == 0f)
            {
                for (int i = offset + 1; i <= end; i++)
                    _path.LineTo(points[i].X, points[i].Y);
                return;
            }

            float factor = tension / 3f;
            for (int i = offset; i < end; i++)
            {
                PointF p0 = i > offset ? points[i - 1] : points[i];
                PointF p1 = points[i];
                PointF p2 = points[i + 1];
                PointF p3 = i + 2 <= end ? points[i + 2] : points[i + 1];

                float cp1x = p1.X + (p2.X - p0.X) * factor;
                float cp1y = p1.Y + (p2.Y - p0.Y) * factor;
                float cp2x = p2.X - (p3.X - p1.X) * factor;
                float cp2y = p2.Y - (p3.Y - p1.Y) * factor;

                _path.CubicTo(cp1x, cp1y, cp2x, cp2y, p2.X, p2.Y);
            }
        }

        public void AddCurve(Point[] points, int offset, int numberOfSegments, float tension)
            => AddCurve(Array.ConvertAll(points, p => (PointF)p), offset, numberOfSegments, tension);

        public void AddClosedCurve(PointF[] points) => AddClosedCurve(points, 0.5f);
        public void AddClosedCurve(Point[] points) => AddClosedCurve(Array.ConvertAll(points, p => (PointF)p), 0.5f);
        public void AddClosedCurve(Point[] points, float tension) => AddClosedCurve(Array.ConvertAll(points, p => (PointF)p), tension);

        public void AddClosedCurve(PointF[] points, float tension)
        {
            if (points == null || points.Length < 3) return;
            int n = points.Length;
            _path.MoveTo(points[0].X, points[0].Y);
            float factor = tension / 3f;
            for (int i = 0; i < n; i++)
            {
                PointF p0 = points[(i - 1 + n) % n];
                PointF p1 = points[i];
                PointF p2 = points[(i + 1) % n];
                PointF p3 = points[(i + 2) % n];

                float cp1x = p1.X + (p2.X - p0.X) * factor;
                float cp1y = p1.Y + (p2.Y - p0.Y) * factor;
                float cp2x = p2.X - (p3.X - p1.X) * factor;
                float cp2y = p2.Y - (p3.Y - p1.Y) * factor;

                _path.CubicTo(cp1x, cp1y, cp2x, cp2y, p2.X, p2.Y);
            }
            _path.Close();
            _figureStarted = false;
        }

        public void AddPath(GraphicsPath addingPath, bool connect)
        {
            if (addingPath == null) throw new ArgumentNullException(nameof(addingPath));
            _path.AddPath(addingPath._path, connect ? SKPathAddMode.Extend : SKPathAddMode.Append);
            _figureStarted = false;
        }

        public void AddString(string s, FontFamily family, int style, float emSize, PointF origin, StringFormat format)
            => AddString(s, family, style, emSize, new RectangleF(origin, SizeF.Empty), format);

        public void AddString(string s, FontFamily family, int style, float emSize, Point origin, StringFormat format)
            => AddString(s, family, style, emSize, new RectangleF(origin.X, origin.Y, 0, 0), format);

        public void AddString(string s, FontFamily family, int style, float emSize, Rectangle layoutRect, StringFormat format)
            => AddString(s, family, style, emSize, (RectangleF)layoutRect, format);

        public void AddString(string s, FontFamily family, int style, float emSize, RectangleF layoutRect, StringFormat format)
        {
            if (string.IsNullOrEmpty(s)) return;
            using var font = new Font(family ?? FontFamily.GenericSansSerif, emSize, (FontStyle)style, GraphicsUnit.Pixel);
            using var skFont = font.CreateSKFont();
            var metrics = skFont.Metrics;
            using var textPath = skFont.GetTextPath(s, new SKPoint(layoutRect.X, layoutRect.Y - metrics.Ascent));
            if (textPath != null)
                _path.AddPath(textPath);
            _figureStarted = false;
        }

        public void Transform(Matrix matrix)
        {
            if (matrix == null) throw new ArgumentNullException(nameof(matrix));
            _path.Transform(matrix._matrix);
        }

        public RectangleF GetBounds() => GetBounds(null, null);
        public RectangleF GetBounds(Matrix matrix) => GetBounds(matrix, null);

        public RectangleF GetBounds(Matrix matrix, Pen pen)
        {
            using var copy = new SKPath(_path);
            if (matrix != null)
                copy.Transform(matrix._matrix);
            var bounds = copy.TightBounds;
            if (pen != null && pen.Width > 0)
            {
                float half = pen.Width / 2f;
                bounds.Inflate(half, half);
            }
            return SkiaConvert.ToRectangleF(bounds);
        }

        public void Flatten() => Flatten(null, 0.25f);
        public void Flatten(Matrix matrix) => Flatten(matrix, 0.25f);

        public void Flatten(Matrix matrix, float flatness)
        {
            if (matrix != null)
                _path.Transform(matrix._matrix);
            // Skia paths are already rendered smoothly; if needed points can be sampled.
        }

        public void Widen(Pen pen) => Widen(pen, null, 0.25f);
        public void Widen(Pen pen, Matrix matrix) => Widen(pen, matrix, 0.25f);

        public void Widen(Pen pen, Matrix matrix, float flatness)
        {
            if (pen == null) throw new ArgumentNullException(nameof(pen));
            using var paint = new SKPaint();
            pen.ApplyToPaint(paint);
            var dst = new SKPath();
            if (paint.GetFillPath(_path, dst))
            {
                _path.Dispose();
                _path = dst;
                if (matrix != null)
                    _path.Transform(matrix._matrix);
            }
            else
            {
                dst.Dispose();
            }
        }

        public void Reverse()
        {
            // Minimal no-op reverse; preserves geometry.
        }

        public bool IsVisible(float x, float y) => _path.Contains(x, y);
        public bool IsVisible(PointF point) => IsVisible(point.X, point.Y);
        public bool IsVisible(int x, int y) => IsVisible((float)x, y);
        public bool IsVisible(Point point) => IsVisible((float)point.X, point.Y);
        public bool IsVisible(float x, float y, Graphics graphics) => IsVisible(x, y);
        public bool IsVisible(PointF point, Graphics graphics) => IsVisible(point.X, point.Y);
        public bool IsVisible(int x, int y, Graphics graphics) => IsVisible((float)x, y);
        public bool IsVisible(Point point, Graphics graphics) => IsVisible((float)point.X, point.Y);

        public bool IsOutlineVisible(float x, float y, Pen pen) => IsOutlineVisible(x, y, pen, null);
        public bool IsOutlineVisible(PointF point, Pen pen) => IsOutlineVisible(point.X, point.Y, pen, null);
        public bool IsOutlineVisible(float x, float y, Pen pen, Graphics graphics)
        {
            if (pen == null) return false;
            using var paint = new SKPaint();
            pen.ApplyToPaint(paint);
            using var widened = new SKPath();
            return paint.GetFillPath(_path, widened) && widened.Contains(x, y);
        }

        public object Clone() => new GraphicsPath(_path, _fillMode);

        public void Dispose()
        {
            if (!_disposed)
            {
                _path?.Dispose();
                _path = null;
                _disposed = true;
            }
        }
    }
}
