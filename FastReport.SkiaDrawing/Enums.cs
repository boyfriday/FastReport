// Licensed under the MIT License.
// SkiaSharp-backed System.Drawing enums for FastReport OpenSource.

using System;

namespace System.Drawing
{
    public enum GraphicsUnit
    {
        World = 0,
        Display = 1,
        Pixel = 2,
        Point = 3,
        Inch = 4,
        Document = 5,
        Millimeter = 6
    }

    [Flags]
    public enum FontStyle
    {
        Regular = 0,
        Bold = 1,
        Italic = 2,
        Underline = 4,
        Strikeout = 8
    }

    public enum StringAlignment
    {
        Near = 0,
        Center = 1,
        Far = 2
    }

    [Flags]
    public enum StringFormatFlags
    {
        DirectionRightToLeft = 0x00000001,
        DirectionVertical = 0x00000002,
        FitBlackBox = 0x00000004,
        DisplayFormatControl = 0x00000020,
        NoFontFallback = 0x00000400,
        MeasureTrailingSpaces = 0x00000800,
        NoWrap = 0x00001000,
        LineLimit = 0x00002000,
        NoClip = 0x00004000
    }

    public enum StringTrimming
    {
        None = 0,
        Character = 1,
        Word = 2,
        EllipsisCharacter = 3,
        EllipsisWord = 4,
        EllipsisPath = 5
    }

    public enum StringDigitSubstitute
    {
        User = 0,
        None = 1,
        National = 2,
        Traditional = 3
    }

    public enum RotateFlipType
    {
        RotateNoneFlipNone = 0,
        Rotate90FlipNone = 1,
        Rotate180FlipNone = 2,
        Rotate270FlipNone = 3,
        RotateNoneFlipX = 4,
        Rotate90FlipX = 5,
        Rotate180FlipX = 6,
        Rotate270FlipX = 7,
        Rotate180FlipXY = RotateNoneFlipNone,
        Rotate270FlipXY = Rotate90FlipNone,
        RotateNoneFlipXY = Rotate180FlipNone,
        Rotate90FlipXY = Rotate270FlipNone,
        Rotate180FlipY = RotateNoneFlipX,
        Rotate270FlipY = Rotate90FlipX,
        RotateNoneFlipY = Rotate180FlipX,
        Rotate90FlipY = Rotate270FlipX
    }

    public enum ContentAlignment
    {
        TopLeft = 0x001,
        TopCenter = 0x002,
        TopRight = 0x004,
        MiddleLeft = 0x010,
        MiddleCenter = 0x020,
        MiddleRight = 0x040,
        BottomLeft = 0x100,
        BottomCenter = 0x200,
        BottomRight = 0x400
    }

    public enum CopyPixelOperation
    {
        Blackness = 0x00000042,
        CaptureBlt = 0x40000000,
        DestinationInvert = 0x00550009,
        MergeCopy = 0x00C000CA,
        MergePaint = 0x00BB0226,
        NoMirrorBitmap = unchecked((int)0x80000000),
        NotSourceCopy = 0x00330008,
        NotSourceErase = 0x001100A6,
        PatCopy = 0x00F00021,
        PatInvert = 0x005A0049,
        PatPaint = 0x00FB0A09,
        SourceAnd = 0x008800C6,
        SourceCopy = 0x00CC0020,
        SourceErase = 0x00440328,
        SourceInvert = 0x00660046,
        SourcePaint = 0x00EE0086,
        Whiteness = 0x00FF0062
    }
}

namespace System.Drawing.Drawing2D
{
    public enum MatrixOrder
    {
        Prepend = 0,
        Append = 1
    }

    public enum SmoothingMode
    {
        Invalid = -1,
        Default = 0,
        HighSpeed = 1,
        HighQuality = 2,
        None = 3,
        AntiAlias = 4
    }

    public enum InterpolationMode
    {
        Invalid = -1,
        Default = 0,
        Low = 1,
        High = 2,
        Bilinear = 3,
        Bicubic = 4,
        NearestNeighbor = 5,
        HighQualityBilinear = 6,
        HighQualityBicubic = 7
    }

    public enum CompositingQuality
    {
        Invalid = -1,
        Default = 0,
        HighSpeed = 1,
        HighQuality = 2,
        GammaCorrected = 3,
        AssumeLinear = 4
    }

    public enum CompositingMode
    {
        SourceOver = 0,
        SourceCopy = 1
    }

    public enum PixelOffsetMode
    {
        Invalid = -1,
        Default = 0,
        HighSpeed = 1,
        HighQuality = 2,
        None = 3,
        Half = 4
    }

    public enum FillMode
    {
        Alternate = 0,
        Winding = 1
    }

    public enum WrapMode
    {
        Tile = 0,
        TileFlipX = 1,
        TileFlipY = 2,
        TileFlipXY = 3,
        Clamp = 4
    }

    public enum LinearGradientMode
    {
        Horizontal = 0,
        Vertical = 1,
        ForwardDiagonal = 2,
        BackwardDiagonal = 3
    }

    public enum DashStyle
    {
        Solid = 0,
        Dash = 1,
        Dot = 2,
        DashDot = 3,
        DashDotDot = 4,
        Custom = 5
    }

    public enum DashCap
    {
        Flat = 0,
        Round = 2,
        Triangle = 3
    }

    public enum LineCap
    {
        Flat = 0,
        Square = 1,
        Round = 2,
        Triangle = 3,
        NoAnchor = 0x10,
        SquareAnchor = 0x11,
        RoundAnchor = 0x12,
        DiamondAnchor = 0x13,
        ArrowAnchor = 0x14,
        Custom = 0xff,
        AnchorMask = 0xf0
    }

    public enum LineJoin
    {
        Miter = 0,
        Bevel = 1,
        Round = 2,
        MiterClipped = 3
    }

    public enum PenAlignment
    {
        Center = 0,
        Inset = 1,
        Outset = 2,
        Left = 3,
        Right = 4
    }

    public enum PenType
    {
        SolidColor = 0,
        HatchFill = 1,
        TextureFill = 2,
        PathGradient = 3,
        LinearGradient = 4
    }

    public enum CombineMode
    {
        Replace = 0,
        Intersect = 1,
        Union = 2,
        Xor = 3,
        Exclude = 4,
        Complement = 5
    }

    public enum CoordinateSpace
    {
        World = 0,
        Page = 1,
        Device = 2
    }

    public enum FlushIntention
    {
        Flush = 0,
        Sync = 1
    }

    public enum PathPointType : byte
    {
        Start = 0,
        Line = 1,
        Bezier = 3,
        Bezier3 = 3,
        PathTypeMask = 0x07,
        DashMode = 0x10,
        PathMarker = 0x20,
        CloseSubpath = 0x80
    }

    public enum HatchStyle
    {
        Horizontal = 0,
        Vertical = 1,
        ForwardDiagonal = 2,
        BackwardDiagonal = 3,
        Cross = 4,
        DiagonalCross = 5,
        Percent05 = 6,
        Percent10 = 7,
        Percent20 = 8,
        Percent25 = 9,
        Percent30 = 10,
        Percent40 = 11,
        Percent50 = 12,
        Percent60 = 13,
        Percent70 = 14,
        Percent75 = 15,
        Percent80 = 16,
        Percent90 = 17,
        LightDownwardDiagonal = 18,
        LightUpwardDiagonal = 19,
        DarkDownwardDiagonal = 20,
        DarkUpwardDiagonal = 21,
        WideDownwardDiagonal = 22,
        WideUpwardDiagonal = 23,
        LightVertical = 24,
        LightHorizontal = 25,
        NarrowVertical = 26,
        NarrowHorizontal = 27,
        DarkVertical = 28,
        DarkHorizontal = 29,
        DashedDownwardDiagonal = 30,
        DashedUpwardDiagonal = 31,
        DashedHorizontal = 32,
        DashedVertical = 33,
        SmallConfetti = 34,
        LargeConfetti = 35,
        ZigZag = 36,
        Wave = 37,
        DiagonalBrick = 38,
        HorizontalBrick = 39,
        Weave = 40,
        Plaid = 41,
        Divot = 42,
        DottedGrid = 43,
        DottedDiamond = 44,
        Shingle = 45,
        Trellis = 46,
        Sphere = 47,
        SmallGrid = 48,
        SmallCheckerBoard = 49,
        LargeCheckerBoard = 50,
        OutlinedDiamond = 51,
        SolidDiamond = 52,
        LargeGrid = Cross,
        Min = Horizontal,
        Max = LargeGrid
    }
}

namespace System.Drawing.Imaging
{
    public enum PixelFormat
    {
        Indexed = 0x00010000,
        Gdi = 0x00020000,
        Alpha = 0x00040000,
        PAlpha = 0x00080000,
        Extended = 0x00100000,
        Canonical = 0x00200000,
        Undefined = 0,
        DontCare = 0,
        Format1bppIndexed = 1 | (1 << 8) | Indexed | Gdi,
        Format4bppIndexed = 2 | (4 << 8) | Indexed | Gdi,
        Format8bppIndexed = 3 | (8 << 8) | Indexed | Gdi,
        Format16bppGrayScale = 4 | (16 << 8) | Extended,
        Format16bppRgb555 = 5 | (16 << 8) | Gdi,
        Format16bppRgb565 = 6 | (16 << 8) | Gdi,
        Format16bppArgb1555 = 7 | (16 << 8) | Alpha | Gdi,
        Format24bppRgb = 8 | (24 << 8) | Gdi,
        Format32bppRgb = 9 | (32 << 8) | Gdi,
        Format32bppArgb = 10 | (32 << 8) | Alpha | Gdi | Canonical,
        Format32bppPArgb = 11 | (32 << 8) | Alpha | PAlpha | Gdi,
        Format48bppRgb = 12 | (48 << 8) | Extended,
        Format64bppArgb = 13 | (64 << 8) | Alpha | Canonical | Extended,
        Format64bppPArgb = 14 | (64 << 8) | Alpha | PAlpha | Extended,
        Max = 15
    }

    public enum ImageLockMode
    {
        ReadOnly = 1,
        WriteOnly = 2,
        ReadWrite = ReadOnly | WriteOnly,
        UserInputBuffer = 4
    }

    public enum ColorAdjustType
    {
        Default = 0,
        Bitmap = 1,
        Brush = 2,
        Pen = 3,
        Text = 4,
        Count = 5,
        Any = 6
    }

    public enum ColorMatrixFlag
    {
        Default = 0,
        SkipGrays = 1,
        AltGrays = 2
    }

    public enum EncoderParameterValueType
    {
        ValueTypeByte = 1,
        ValueTypeAscii = 2,
        ValueTypeShort = 3,
        ValueTypeLong = 4,
        ValueTypeRational = 5,
        ValueTypeLongRange = 6,
        ValueTypeUndefined = 7,
        ValueTypeRationalRange = 8,
        ValueTypePointer = 9
    }

    public enum EncoderValue
    {
        ColorTypeCMYK = 0,
        ColorTypeYCCK = 1,
        CompressionLZW = 2,
        CompressionCCITT3 = 3,
        CompressionCCITT4 = 4,
        CompressionRle = 5,
        CompressionNone = 6,
        ScanMethodInterlaced = 7,
        ScanMethodNonInterlaced = 8,
        VersionGif87 = 9,
        VersionGif89 = 10,
        RenderProgressive = 11,
        RenderNonProgressive = 12,
        TransformRotate90 = 13,
        TransformRotate180 = 14,
        TransformRotate270 = 15,
        TransformFlipHorizontal = 16,
        TransformFlipVertical = 17,
        MultiFrame = 18,
        LastFrame = 19,
        Flush = 20,
        FrameDimensionTime = 21,
        FrameDimensionResolution = 22,
        FrameDimensionPage = 23
    }

    [Flags]
    public enum ImageFlags
    {
        None = 0,
        Scalable = 0x0001,
        HasAlpha = 0x0002,
        HasTranslucent = 0x0004,
        PartiallyScalable = 0x0008,
        ColorSpaceRgb = 0x0010,
        ColorSpaceCmyk = 0x0020,
        ColorSpaceGray = 0x0040,
        ColorSpaceYcbcr = 0x0080,
        ColorSpaceYcck = 0x0100,
        HasRealDpi = 0x1000,
        HasRealPixelSize = 0x2000,
        ReadOnly = 0x00010000,
        Caching = 0x00020000
    }

    [Flags]
    public enum PaletteFlags
    {
        HasAlpha = 0x0001,
        GrayScale = 0x0002,
        Halftone = 0x0004
    }

    public enum EmfType
    {
        EmfOnly = 3,
        EmfPlusOnly = 4,
        EmfPlusDual = 5
    }

    public enum MetafileFrameUnit
    {
        Pixel = 2,
        Point = 3,
        Inch = 4,
        Document = 5,
        Millimeter = 6,
        GdiCompatible = 7
    }
}

namespace System.Drawing.Text
{
    public enum GenericFontFamilies
    {
        Serif = 0,
        SansSerif = 1,
        Monospace = 2
    }

    public enum TextRenderingHint
    {
        SystemDefault = 0,
        SingleBitPerPixelGridFit = 1,
        SingleBitPerPixel = 2,
        AntiAliasGridFit = 3,
        AntiAlias = 4,
        ClearTypeGridFit = 5
    }

    public enum HotkeyPrefix
    {
        None = 0,
        Show = 1,
        Hide = 2
    }
}
