// Licensed under the MIT License.
// SkiaSharp-backed System.Drawing.Drawing2D.Matrix.

using System;
using SkiaSharp;

namespace System.Drawing.Drawing2D
{
    public sealed class Matrix : MarshalByRefObject, IDisposable
    {
        internal SKMatrix _matrix;

        public Matrix()
        {
            _matrix = SKMatrix.CreateIdentity();
        }

        public Matrix(float m11, float m12, float m21, float m22, float dx, float dy)
        {
            // GDI+ row-vector matrix:
            // [ m11  m12  0 ]
            // [ m21  m22  0 ]
            // [ dx   dy   1 ]
            // Skia column-vector matrix:
            // [ ScaleX  SkewX   TransX ] = [ m11  m21  dx ]
            // [ SkewY   ScaleY  TransY ] = [ m12  m22  dy ]
            // [ Persp0  Persp1  Persp2 ] = [ 0    0    1  ]
            _matrix = new SKMatrix
            {
                ScaleX = m11,
                SkewY = m12,
                SkewX = m21,
                ScaleY = m22,
                TransX = dx,
                TransY = dy,
                Persp0 = 0,
                Persp1 = 0,
                Persp2 = 1
            };
        }

        public Matrix(Rectangle rect, Point[] plgpts)
            : this((RectangleF)rect, plgpts == null ? null : Array.ConvertAll(plgpts, p => (PointF)p))
        {
        }

        public Matrix(RectangleF rect, PointF[] plgpts)
        {
            if (plgpts == null || plgpts.Length != 3)
                throw new ArgumentException("plgpts must contain 3 points.", nameof(plgpts));

            PointF p0 = plgpts[0];
            PointF p1 = plgpts[1];
            PointF p2 = plgpts[2];

            float m11 = (p1.X - p0.X) / rect.Width;
            float m12 = (p1.Y - p0.Y) / rect.Width;
            float m21 = (p2.X - p0.X) / rect.Height;
            float m22 = (p2.Y - p0.Y) / rect.Height;
            float dx = p0.X - rect.X * m11 - rect.Y * m21;
            float dy = p0.Y - rect.X * m12 - rect.Y * m22;

            _matrix = new SKMatrix
            {
                ScaleX = m11,
                SkewY = m12,
                SkewX = m21,
                ScaleY = m22,
                TransX = dx,
                TransY = dy,
                Persp0 = 0,
                Persp1 = 0,
                Persp2 = 1
            };
        }

        internal Matrix(SKMatrix matrix)
        {
            _matrix = matrix;
        }

        public float[] Elements => new[]
        {
            _matrix.ScaleX,
            _matrix.SkewY,
            _matrix.SkewX,
            _matrix.ScaleY,
            _matrix.TransX,
            _matrix.TransY
        };

        public float OffsetX => _matrix.TransX;
        public float OffsetY => _matrix.TransY;
        public bool IsIdentity => _matrix.IsIdentity;
        public bool IsInvertible => _matrix.TryInvert(out _);

        public Matrix Clone() => new Matrix(_matrix);

        public void Reset() => _matrix = SKMatrix.CreateIdentity();

        public void Invert()
        {
            if (_matrix.TryInvert(out SKMatrix inv))
                _matrix = inv;
            else
                throw new ArgumentException("Matrix is not invertible.");
        }

        public void Multiply(Matrix matrix) => Multiply(matrix, MatrixOrder.Prepend);

        public void Multiply(Matrix matrix, MatrixOrder order)
        {
            if (matrix == null) throw new ArgumentNullException(nameof(matrix));
            // In Skia column-vector notation:
            // Prepend (new applied first): current * m
            // Append (new applied after): m * current
            _matrix = order == MatrixOrder.Prepend
                ? SKMatrix.Concat(_matrix, matrix._matrix)
                : SKMatrix.Concat(matrix._matrix, _matrix);
        }

        public void Translate(float offsetX, float offsetY) => Translate(offsetX, offsetY, MatrixOrder.Prepend);

        public void Translate(float offsetX, float offsetY, MatrixOrder order)
        {
            var t = SKMatrix.CreateTranslation(offsetX, offsetY);
            _matrix = order == MatrixOrder.Prepend
                ? SKMatrix.Concat(_matrix, t)
                : SKMatrix.Concat(t, _matrix);
        }

        public void Scale(float scaleX, float scaleY) => Scale(scaleX, scaleY, MatrixOrder.Prepend);

        public void Scale(float scaleX, float scaleY, MatrixOrder order)
        {
            var s = SKMatrix.CreateScale(scaleX, scaleY);
            _matrix = order == MatrixOrder.Prepend
                ? SKMatrix.Concat(_matrix, s)
                : SKMatrix.Concat(s, _matrix);
        }

        public void Rotate(float angle) => Rotate(angle, MatrixOrder.Prepend);

        public void Rotate(float angle, MatrixOrder order)
        {
            var r = SKMatrix.CreateRotationDegrees(angle);
            _matrix = order == MatrixOrder.Prepend
                ? SKMatrix.Concat(_matrix, r)
                : SKMatrix.Concat(r, _matrix);
        }

        public void RotateAt(float angle, PointF point) => RotateAt(angle, point, MatrixOrder.Prepend);

        public void RotateAt(float angle, PointF point, MatrixOrder order)
        {
            var r = SKMatrix.CreateRotationDegrees(angle, point.X, point.Y);
            _matrix = order == MatrixOrder.Prepend
                ? SKMatrix.Concat(_matrix, r)
                : SKMatrix.Concat(r, _matrix);
        }

        public void Shear(float shearX, float shearY) => Shear(shearX, shearY, MatrixOrder.Prepend);

        public void Shear(float shearX, float shearY, MatrixOrder order)
        {
            var sh = SKMatrix.CreateSkew(shearX, shearY);
            _matrix = order == MatrixOrder.Prepend
                ? SKMatrix.Concat(_matrix, sh)
                : SKMatrix.Concat(sh, _matrix);
        }

        public void TransformPoints(PointF[] pts)
        {
            if (pts == null) throw new ArgumentNullException(nameof(pts));
            for (int i = 0; i < pts.Length; i++)
            {
                var p = _matrix.MapPoint(pts[i].X, pts[i].Y);
                pts[i] = new PointF(p.X, p.Y);
            }
        }

        public void TransformPoints(Point[] pts)
        {
            if (pts == null) throw new ArgumentNullException(nameof(pts));
            for (int i = 0; i < pts.Length; i++)
            {
                var p = _matrix.MapPoint(pts[i].X, pts[i].Y);
                pts[i] = new Point((int)Math.Round(p.X), (int)Math.Round(p.Y));
            }
        }

        public void TransformVectors(PointF[] pts)
        {
            if (pts == null) throw new ArgumentNullException(nameof(pts));
            for (int i = 0; i < pts.Length; i++)
            {
                var v = _matrix.MapVector(pts[i].X, pts[i].Y);
                pts[i] = new PointF(v.X, v.Y);
            }
        }

        public void TransformVectors(Point[] pts)
        {
            if (pts == null) throw new ArgumentNullException(nameof(pts));
            for (int i = 0; i < pts.Length; i++)
            {
                var v = _matrix.MapVector(pts[i].X, pts[i].Y);
                pts[i] = new Point((int)Math.Round(v.X), (int)Math.Round(v.Y));
            }
        }

        public void VectorTransformPoints(Point[] pts) => TransformVectors(pts);

        public override bool Equals(object obj)
        {
            if (obj is Matrix other)
                return _matrix.Equals(other._matrix);
            return false;
        }

        public override int GetHashCode() => _matrix.GetHashCode();

        public void Dispose() { }
    }
}
