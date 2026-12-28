// Licensed under the MIT License.
// Supporting Drawing2D classes (CustomLineCap, AdjustableArrowCap, ColorBlend, Blend, GraphicsState, GraphicsContainer, PathData).

using System;
using SkiaSharp;

namespace System.Drawing.Drawing2D
{
    public class CustomLineCap : MarshalByRefObject, ICloneable, IDisposable
    {
        public GraphicsPath FillPath { get; }
        public GraphicsPath StrokePath { get; }
        public LineCap BaseCap { get; set; }
        public float BaseInset { get; set; }
        public LineJoin StrokeJoin { get; set; }
        public float WidthScale { get; set; } = 1f;
        internal LineCap StartCap { get; private set; }
        internal LineCap EndCap { get; private set; }

        public CustomLineCap(GraphicsPath fillPath, GraphicsPath strokePath)
            : this(fillPath, strokePath, LineCap.Flat, 0f)
        {
        }

        public CustomLineCap(GraphicsPath fillPath, GraphicsPath strokePath, LineCap baseCap)
            : this(fillPath, strokePath, baseCap, 0f)
        {
        }

        public CustomLineCap(GraphicsPath fillPath, GraphicsPath strokePath, LineCap baseCap, float baseInset)
        {
            FillPath = fillPath?.Clone() as GraphicsPath;
            StrokePath = strokePath?.Clone() as GraphicsPath;
            BaseCap = baseCap;
            BaseInset = baseInset;
        }

        public void SetStrokeCaps(LineCap startCap, LineCap endCap)
        {
            StartCap = startCap;
            EndCap = endCap;
        }

        public void GetStrokeCaps(out LineCap startCap, out LineCap endCap)
        {
            startCap = StartCap;
            endCap = EndCap;
        }

        public virtual object Clone()
        {
            var clone = new CustomLineCap(FillPath, StrokePath, BaseCap, BaseInset)
            {
                StrokeJoin = StrokeJoin,
                WidthScale = WidthScale
            };
            clone.SetStrokeCaps(StartCap, EndCap);
            return clone;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                FillPath?.Dispose();
                StrokePath?.Dispose();
            }
        }
    }

    public sealed class AdjustableArrowCap : CustomLineCap
    {
        public float Width { get; set; }
        public float Height { get; set; }
        public float MiddleInset { get; set; }
        public bool Filled { get; set; }

        public AdjustableArrowCap(float width, float height)
            : this(width, height, true)
        {
        }

        public AdjustableArrowCap(float width, float height, bool isFilled)
            : base(null, null, LineCap.Flat, 0f)
        {
            Width = width;
            Height = height;
            Filled = isFilled;
        }

        public override object Clone() => new AdjustableArrowCap(Width, Height, Filled) { MiddleInset = MiddleInset };
    }

    public sealed class ColorBlend
    {
        public Color[] Colors { get; set; }
        public float[] Positions { get; set; }

        public ColorBlend()
        {
            Colors = new Color[1];
            Positions = new float[1];
        }

        public ColorBlend(int count)
        {
            Colors = new Color[count];
            Positions = new float[count];
        }
    }

    public sealed class Blend
    {
        public float[] Factors { get; set; }
        public float[] Positions { get; set; }

        public Blend()
        {
            Factors = new float[1];
            Positions = new float[1];
        }

        public Blend(int count)
        {
            Factors = new float[count];
            Positions = new float[count];
        }
    }

    public sealed class PathData
    {
        public PointF[] Points { get; set; } = Array.Empty<PointF>();
        public byte[] Types { get; set; } = Array.Empty<byte>();
    }

    public sealed class GraphicsState : MarshalByRefObject
    {
        internal int SaveCount { get; }
        internal SKMatrix Transform { get; }
        internal Region Clip { get; }
        internal GraphicsUnit PageUnit { get; }
        internal float PageScale { get; }
        internal SmoothingMode SmoothingMode { get; }
        internal InterpolationMode InterpolationMode { get; }
        internal Text.TextRenderingHint TextRenderingHint { get; }
        internal CompositingQuality CompositingQuality { get; }
        internal CompositingMode CompositingMode { get; }
        internal PixelOffsetMode PixelOffsetMode { get; }

        internal GraphicsState(
            int saveCount,
            SKMatrix transform,
            Region clip,
            GraphicsUnit pageUnit,
            float pageScale,
            SmoothingMode smoothingMode,
            InterpolationMode interpolationMode,
            Text.TextRenderingHint textRenderingHint,
            CompositingQuality compositingQuality,
            CompositingMode compositingMode,
            PixelOffsetMode pixelOffsetMode)
        {
            SaveCount = saveCount;
            Transform = transform;
            Clip = clip?.Clone();
            PageUnit = pageUnit;
            PageScale = pageScale;
            SmoothingMode = smoothingMode;
            InterpolationMode = interpolationMode;
            TextRenderingHint = textRenderingHint;
            CompositingQuality = compositingQuality;
            CompositingMode = compositingMode;
            PixelOffsetMode = pixelOffsetMode;
        }
    }

    public sealed class GraphicsContainer : MarshalByRefObject
    {
        internal GraphicsState State { get; }
        internal GraphicsContainer(GraphicsState state) => State = state;
    }
}
