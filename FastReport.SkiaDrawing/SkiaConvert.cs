// Licensed under the MIT License.
// Internal conversion utilities between System.Drawing primitives and SkiaSharp.

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using SkiaSharp;

namespace FastReport.SkiaDrawing
{
    internal static class SkiaConvert
    {
        public static SKColor ToSKColor(Color color)
            => new SKColor(color.R, color.G, color.B, color.A);

        public static Color ToColor(SKColor color)
            => Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue);

        public static SKPoint ToSKPoint(PointF pt) => new SKPoint(pt.X, pt.Y);
        public static SKPoint ToSKPoint(Point pt) => new SKPoint(pt.X, pt.Y);
        public static PointF ToPointF(SKPoint pt) => new PointF(pt.X, pt.Y);

        public static SKRect ToSKRect(RectangleF rect)
            => SKRect.Create(rect.X, rect.Y, rect.Width, rect.Height);

        public static SKRect ToSKRect(Rectangle rect)
            => SKRect.Create(rect.X, rect.Y, rect.Width, rect.Height);

        public static SKRectI ToSKRectI(Rectangle rect)
            => SKRectI.Create(rect.X, rect.Y, rect.Width, rect.Height);

        public static RectangleF ToRectangleF(SKRect rect)
            => new RectangleF(rect.Left, rect.Top, rect.Width, rect.Height);

        public static Rectangle ToRectangle(SKRectI rect)
            => new Rectangle(rect.Left, rect.Top, rect.Width, rect.Height);

        public static SKStrokeCap ToSKStrokeCap(LineCap cap)
        {
            return cap switch
            {
                LineCap.Round or LineCap.RoundAnchor => SKStrokeCap.Round,
                LineCap.Square or LineCap.SquareAnchor => SKStrokeCap.Square,
                _ => SKStrokeCap.Butt
            };
        }

        public static SKStrokeJoin ToSKStrokeJoin(LineJoin join)
        {
            return join switch
            {
                LineJoin.Bevel => SKStrokeJoin.Bevel,
                LineJoin.Round => SKStrokeJoin.Round,
                _ => SKStrokeJoin.Miter
            };
        }

        public static SKPathFillType ToSKFillType(FillMode mode)
            => mode == FillMode.Winding ? SKPathFillType.Winding : SKPathFillType.EvenOdd;

        public static SKShaderTileMode ToSKTileModeX(WrapMode mode)
        {
            return mode switch
            {
                WrapMode.Clamp => SKShaderTileMode.Clamp,
                WrapMode.TileFlipX or WrapMode.TileFlipXY => SKShaderTileMode.Mirror,
                _ => SKShaderTileMode.Repeat
            };
        }

        public static SKShaderTileMode ToSKTileModeY(WrapMode mode)
        {
            return mode switch
            {
                WrapMode.Clamp => SKShaderTileMode.Clamp,
                WrapMode.TileFlipY or WrapMode.TileFlipXY => SKShaderTileMode.Mirror,
                _ => SKShaderTileMode.Repeat
            };
        }

        public static SKSamplingOptions ToSKSamplingOptions(InterpolationMode mode)
        {
            return mode switch
            {
                InterpolationMode.NearestNeighbor => new SKSamplingOptions(SKFilterMode.Nearest, SKMipmapMode.None),
                InterpolationMode.Low or InterpolationMode.Bilinear => new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None),
                InterpolationMode.HighQualityBilinear => new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear),
                InterpolationMode.Bicubic or InterpolationMode.High or InterpolationMode.HighQualityBicubic => new SKSamplingOptions(SKCubicResampler.CatmullRom),
                _ => new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)
            };
        }

        public static SKClipOperation ToSKClipOperation(CombineMode mode)
        {
            return mode switch
            {
                CombineMode.Exclude => SKClipOperation.Difference,
                _ => SKClipOperation.Intersect
            };
        }

        public static SKRegionOperation ToSKRegionOperation(CombineMode mode)
        {
            return mode switch
            {
                CombineMode.Replace => SKRegionOperation.Replace,
                CombineMode.Intersect => SKRegionOperation.Intersect,
                CombineMode.Union => SKRegionOperation.Union,
                CombineMode.Xor => SKRegionOperation.XOR,
                CombineMode.Exclude => SKRegionOperation.Difference,
                CombineMode.Complement => SKRegionOperation.ReverseDifference,
                _ => SKRegionOperation.Replace
            };
        }

        public static float ConvertToPixels(float value, GraphicsUnit unit, float dpi = 96f)
        {
            return unit switch
            {
                GraphicsUnit.Point => value * dpi / 72f,
                GraphicsUnit.Inch => value * dpi,
                GraphicsUnit.Millimeter => value * dpi / 25.4f,
                GraphicsUnit.Document => value * dpi / 300f,
                GraphicsUnit.Display => value * dpi / 75f,
                _ => value
            };
        }

        public static float ConvertFromPixels(float pixels, GraphicsUnit unit, float dpi = 96f)
        {
            return unit switch
            {
                GraphicsUnit.Point => pixels * 72f / dpi,
                GraphicsUnit.Inch => pixels / dpi,
                GraphicsUnit.Millimeter => pixels * 25.4f / dpi,
                GraphicsUnit.Document => pixels * 300f / dpi,
                GraphicsUnit.Display => pixels * 75f / dpi,
                _ => pixels
            };
        }

        public static SKColorType ToSKColorType(PixelFormat format)
        {
            return format switch
            {
                PixelFormat.Format16bppRgb565 => SKColorType.Rgb565,
                PixelFormat.Format32bppRgb => SKColorType.Bgra8888,
                PixelFormat.Format32bppArgb or PixelFormat.Format32bppPArgb => SKColorType.Bgra8888,
                _ => SKColorType.Bgra8888
            };
        }

        public static SKAlphaType ToSKAlphaType(PixelFormat format)
        {
            return format switch
            {
                PixelFormat.Format32bppPArgb => SKAlphaType.Premul,
                PixelFormat.Format24bppRgb or PixelFormat.Format32bppRgb or PixelFormat.Format16bppRgb565 => SKAlphaType.Opaque,
                _ => SKAlphaType.Unpremul
            };
        }
    }
}
