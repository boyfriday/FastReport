// Licensed under the MIT License.
// SkiaSharp-backed System.Drawing.Region.

using System;
using System.Drawing.Drawing2D;
using FastReport.SkiaDrawing;
using SkiaSharp;

namespace System.Drawing
{
    public sealed class Region : MarshalByRefObject, IDisposable
    {
        private bool _isInfinite;
        private bool _isEmpty;
        private RectangleF _bounds;
        internal SKPath _path;
        private bool _disposed;

        public Region()
        {
            _isInfinite = true;
            _isEmpty = false;
            _bounds = new RectangleF(-4194304f, -4194304f, 8388608f, 8388608f);
        }

        public Region(RectangleF rect)
        {
            if (rect.Width <= 0 || rect.Height <= 0)
            {
                _isEmpty = true;
                _bounds = RectangleF.Empty;
            }
            else
            {
                _bounds = rect;
                _path = new SKPath();
                _path.AddRect(SkiaConvert.ToSKRect(rect));
            }
        }

        public Region(Rectangle rect) : this((RectangleF)rect) { }

        public Region(GraphicsPath path)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            _path = new SKPath(path._path);
            var b = _path.TightBounds;
            _bounds = SkiaConvert.ToRectangleF(b);
            _isEmpty = b.IsEmpty;
        }

        private Region(bool isInfinite, bool isEmpty, RectangleF bounds, SKPath path)
        {
            _isInfinite = isInfinite;
            _isEmpty = isEmpty;
            _bounds = bounds;
            _path = path != null ? new SKPath(path) : null;
        }

        public Region Clone() => new Region(_isInfinite, _isEmpty, _bounds, _path);

        public void MakeEmpty()
        {
            _isInfinite = false;
            _isEmpty = true;
            _bounds = RectangleF.Empty;
            _path?.Dispose();
            _path = null;
        }

        public void MakeInfinite()
        {
            _isInfinite = true;
            _isEmpty = false;
            _bounds = new RectangleF(-4194304f, -4194304f, 8388608f, 8388608f);
            _path?.Dispose();
            _path = null;
        }

        public bool IsEmpty(Graphics g) => _isEmpty;
        public bool IsInfinite(Graphics g) => _isInfinite;

        internal bool IsEmptyInternal => _isEmpty;
        internal bool IsInfiniteInternal => _isInfinite;

        public RectangleF GetBounds(Graphics g) => _bounds;

        public RectangleF[] GetRegionScans(Matrix matrix)
        {
            if (_isEmpty) return Array.Empty<RectangleF>();
            if (matrix == null || matrix.IsIdentity)
                return new[] { _bounds };

            var pts = new[]
            {
                new PointF(_bounds.Left, _bounds.Top),
                new PointF(_bounds.Right, _bounds.Bottom)
            };
            matrix.TransformPoints(pts);
            float minX = Math.Min(pts[0].X, pts[1].X);
            float minY = Math.Min(pts[0].Y, pts[1].Y);
            return new[] { new RectangleF(minX, minY, Math.Abs(pts[1].X - pts[0].X), Math.Abs(pts[1].Y - pts[0].Y)) };
        }

        public void Intersect(RectangleF rect)
        {
            if (_isEmpty) return;
            if (_isInfinite)
            {
                _isInfinite = false;
                _bounds = rect;
                _isEmpty = rect.Width <= 0 || rect.Height <= 0;
                _path?.Dispose();
                _path = null;
                if (!_isEmpty)
                {
                    _path = new SKPath();
                    _path.AddRect(SkiaConvert.ToSKRect(rect));
                }
                return;
            }
            var inter = RectangleF.Intersect(_bounds, rect);
            if (inter.Width <= 0 || inter.Height <= 0)
            {
                MakeEmpty();
                return;
            }
            using var other = new SKPath();
            other.AddRect(SkiaConvert.ToSKRect(rect));
            CombinePath(other, SKPathOp.Intersect);
        }

        public void Intersect(Rectangle rect) => Intersect((RectangleF)rect);

        public void Intersect(GraphicsPath path)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (_isEmpty) return;
            if (_isInfinite)
            {
                _isInfinite = false;
                _path = new SKPath(path._path);
                UpdateBoundsFromPath();
                return;
            }
            CombinePath(path._path, SKPathOp.Intersect);
        }

        public void Intersect(Region region)
        {
            if (region == null) throw new ArgumentNullException(nameof(region));
            if (_isEmpty || region._isInfinite) return;
            if (region._isEmpty) { MakeEmpty(); return; }
            if (region._path != null)
            {
                if (_isInfinite)
                {
                    _isInfinite = false;
                    _path = new SKPath(region._path);
                    UpdateBoundsFromPath();
                }
                else
                {
                    CombinePath(region._path, SKPathOp.Intersect);
                }
            }
            else
            {
                Intersect(region._bounds);
            }
        }

        public void Union(RectangleF rect)
        {
            if (_isInfinite || rect.Width <= 0 || rect.Height <= 0) return;
            using var other = new SKPath();
            other.AddRect(SkiaConvert.ToSKRect(rect));
            if (_isEmpty)
            {
                _isEmpty = false;
                _path = new SKPath(other);
                UpdateBoundsFromPath();
                return;
            }
            CombinePath(other, SKPathOp.Union);
        }

        public void Union(Rectangle rect) => Union((RectangleF)rect);
        public void Union(GraphicsPath path)
        {
            if (path == null || _isInfinite) return;
            if (_isEmpty)
            {
                _isEmpty = false;
                _path = new SKPath(path._path);
                UpdateBoundsFromPath();
                return;
            }
            CombinePath(path._path, SKPathOp.Union);
        }

        public void Union(Region region)
        {
            if (region == null || region._isEmpty || _isInfinite) return;
            if (region._isInfinite) { MakeInfinite(); return; }
            if (region._path != null)
            {
                if (_isEmpty)
                {
                    _isEmpty = false;
                    _path = new SKPath(region._path);
                    UpdateBoundsFromPath();
                }
                else
                {
                    CombinePath(region._path, SKPathOp.Union);
                }
            }
            else
            {
                Union(region._bounds);
            }
        }

        public void Exclude(RectangleF rect)
        {
            if (_isEmpty || rect.Width <= 0 || rect.Height <= 0) return;
            EnsurePath();
            using var other = new SKPath();
            other.AddRect(SkiaConvert.ToSKRect(rect));
            CombinePath(other, SKPathOp.Difference);
        }

        public void Exclude(Rectangle rect) => Exclude((RectangleF)rect);
        public void Exclude(GraphicsPath path)
        {
            if (path == null || _isEmpty) return;
            EnsurePath();
            CombinePath(path._path, SKPathOp.Difference);
        }

        public void Exclude(Region region)
        {
            if (region == null || region._isEmpty || _isEmpty) return;
            if (region._isInfinite) { MakeEmpty(); return; }
            EnsurePath();
            if (region._path != null)
                CombinePath(region._path, SKPathOp.Difference);
            else
                Exclude(region._bounds);
        }

        public void Xor(RectangleF rect)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            EnsurePath();
            using var other = new SKPath();
            other.AddRect(SkiaConvert.ToSKRect(rect));
            CombinePath(other, SKPathOp.Xor);
        }

        public void Xor(Rectangle rect) => Xor((RectangleF)rect);
        public void Xor(GraphicsPath path)
        {
            if (path == null) return;
            EnsurePath();
            CombinePath(path._path, SKPathOp.Xor);
        }

        public void Xor(Region region)
        {
            if (region == null || region._isEmpty) return;
            EnsurePath();
            if (region._path != null)
                CombinePath(region._path, SKPathOp.Xor);
            else
                Xor(region._bounds);
        }

        public void Complement(RectangleF rect)
        {
            if (_isInfinite) { MakeEmpty(); return; }
            EnsurePath();
            using var other = new SKPath();
            other.AddRect(SkiaConvert.ToSKRect(rect));
            CombinePath(other, SKPathOp.ReverseDifference);
        }

        public void Complement(Rectangle rect) => Complement((RectangleF)rect);
        public void Complement(GraphicsPath path)
        {
            if (path == null) return;
            if (_isInfinite) { MakeEmpty(); return; }
            EnsurePath();
            CombinePath(path._path, SKPathOp.ReverseDifference);
        }

        public void Complement(Region region)
        {
            if (region == null) return;
            if (_isInfinite) { MakeEmpty(); return; }
            EnsurePath();
            if (region._path != null)
                CombinePath(region._path, SKPathOp.ReverseDifference);
            else
                Complement(region._bounds);
        }

        public void Translate(float dx, float dy)
        {
            if (_isEmpty || _isInfinite) return;
            _bounds.Offset(dx, dy);
            _path?.Transform(SKMatrix.CreateTranslation(dx, dy));
        }

        public void Translate(int dx, int dy) => Translate((float)dx, dy);

        public void Transform(Matrix matrix)
        {
            if (matrix == null || _isEmpty || _isInfinite) return;
            EnsurePath();
            _path.Transform(matrix._matrix);
            UpdateBoundsFromPath();
        }

        public bool IsVisible(float x, float y)
        {
            if (_isEmpty) return false;
            if (_isInfinite) return true;
            return _path != null ? _path.Contains(x, y) : _bounds.Contains(x, y);
        }

        public bool IsVisible(PointF point) => IsVisible(point.X, point.Y);
        public bool IsVisible(int x, int y) => IsVisible((float)x, y);
        public bool IsVisible(Point point) => IsVisible((float)point.X, point.Y);
        public bool IsVisible(float x, float y, Graphics g) => IsVisible(x, y);
        public bool IsVisible(PointF point, Graphics g) => IsVisible(point.X, point.Y);
        public bool IsVisible(RectangleF rect)
        {
            if (_isEmpty) return false;
            if (_isInfinite) return true;
            return _bounds.IntersectsWith(rect);
        }
        public bool IsVisible(Rectangle rect) => IsVisible((RectangleF)rect);
        public bool IsVisible(RectangleF rect, Graphics g) => IsVisible(rect);
        public bool IsVisible(Rectangle rect, Graphics g) => IsVisible((RectangleF)rect);
        public bool IsVisible(float x, float y, float width, float height) => IsVisible(new RectangleF(x, y, width, height));
        public bool IsVisible(float x, float y, float width, float height, Graphics g) => IsVisible(new RectangleF(x, y, width, height));

        private void EnsurePath()
        {
            if (_path == null)
            {
                _path = new SKPath();
                if (!_isEmpty)
                    _path.AddRect(SkiaConvert.ToSKRect(_bounds));
                _isInfinite = false;
            }
        }

        private void CombinePath(SKPath other, SKPathOp op)
        {
            if (_path == null)
            {
                _path = new SKPath();
                if (!_isEmpty)
                    _path.AddRect(SkiaConvert.ToSKRect(_bounds));
            }
            var result = _path.Op(other, op);
            if (result != null)
            {
                _path.Dispose();
                _path = result;
                _isInfinite = false;
                UpdateBoundsFromPath();
            }
        }

        private void UpdateBoundsFromPath()
        {
            if (_path == null || _path.IsEmpty)
            {
                _isEmpty = true;
                _bounds = RectangleF.Empty;
            }
            else
            {
                var b = _path.TightBounds;
                _bounds = SkiaConvert.ToRectangleF(b);
                _isEmpty = b.IsEmpty;
            }
        }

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
