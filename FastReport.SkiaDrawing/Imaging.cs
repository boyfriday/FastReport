// Licensed under the MIT License.
// SkiaSharp-backed System.Drawing.Imaging types.

using System;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using SkiaSharp;

namespace System.Drawing.Imaging
{
    public sealed class ImageFormat
    {
        public Guid Guid { get; }

        public ImageFormat(Guid guid)
        {
            Guid = guid;
        }

        public static ImageFormat MemoryBmp { get; } = new ImageFormat(new Guid("{b96b3caa-0728-11d3-9d7b-0000f81ef32e}"));
        public static ImageFormat Bmp { get; } = new ImageFormat(new Guid("{b96b3cab-0728-11d3-9d7b-0000f81ef32e}"));
        public static ImageFormat Emf { get; } = new ImageFormat(new Guid("{b96b3cac-0728-11d3-9d7b-0000f81ef32e}"));
        public static ImageFormat Wmf { get; } = new ImageFormat(new Guid("{b96b3cad-0728-11d3-9d7b-0000f81ef32e}"));
        public static ImageFormat Jpeg { get; } = new ImageFormat(new Guid("{b96b3cae-0728-11d3-9d7b-0000f81ef32e}"));
        public static ImageFormat Png { get; } = new ImageFormat(new Guid("{b96b3caf-0728-11d3-9d7b-0000f81ef32e}"));
        public static ImageFormat Gif { get; } = new ImageFormat(new Guid("{b96b3cb0-0728-11d3-9d7b-0000f81ef32e}"));
        public static ImageFormat Tiff { get; } = new ImageFormat(new Guid("{b96b3cb1-0728-11d3-9d7b-0000f81ef32e}"));
        public static ImageFormat Exif { get; } = new ImageFormat(new Guid("{b96b3cb2-0728-11d3-9d7b-0000f81ef32e}"));
        public static ImageFormat Icon { get; } = new ImageFormat(new Guid("{b96b3cb5-0728-11d3-9d7b-0000f81ef32e}"));
        public static ImageFormat Webp { get; } = new ImageFormat(new Guid("{b96b3cb8-0728-11d3-9d7b-0000f81ef32e}"));

        public override bool Equals(object o) => o is ImageFormat other && Guid == other.Guid;
        public override int GetHashCode() => Guid.GetHashCode();

        public override string ToString()
        {
            if (Equals(Bmp)) return "Bmp";
            if (Equals(MemoryBmp)) return "MemoryBMP";
            if (Equals(Emf)) return "Emf";
            if (Equals(Wmf)) return "Wmf";
            if (Equals(Jpeg)) return "Jpeg";
            if (Equals(Png)) return "Png";
            if (Equals(Gif)) return "Gif";
            if (Equals(Tiff)) return "Tiff";
            if (Equals(Exif)) return "Exif";
            if (Equals(Icon)) return "Icon";
            if (Equals(Webp)) return "Webp";
            return $"[ImageFormat: {Guid}]";
        }
    }

    public sealed class FrameDimension
    {
        public Guid Guid { get; }
        public FrameDimension(Guid guid) => Guid = guid;

        public static FrameDimension Time { get; } = new FrameDimension(new Guid("{6aedbd6d-3fb5-418a-83a6-7f45229dc872}"));
        public static FrameDimension Resolution { get; } = new FrameDimension(new Guid("{84236f7b-3bd3-428f-8dab-4ea1439ca315}"));
        public static FrameDimension Page { get; } = new FrameDimension(new Guid("{7462dc86-6180-4c7e-8e3f-ee7333a7a483}"));

        public override bool Equals(object o) => o is FrameDimension other && Guid == other.Guid;
        public override int GetHashCode() => Guid.GetHashCode();
    }

    public sealed class ColorMatrix
    {
        private readonly float[][] _m;

        public ColorMatrix()
        {
            _m = new float[5][];
            for (int i = 0; i < 5; i++)
            {
                _m[i] = new float[5];
                _m[i][i] = 1.0f;
            }
        }

        public ColorMatrix(float[][] newColorMatrix) : this()
        {
            if (newColorMatrix == null) throw new ArgumentNullException(nameof(newColorMatrix));
            for (int r = 0; r < Math.Min(5, newColorMatrix.Length); r++)
                for (int c = 0; c < Math.Min(5, newColorMatrix[r].Length); c++)
                    _m[r][c] = newColorMatrix[r][c];
        }

        public float this[int row, int column]
        {
            get => _m[row][column];
            set => _m[row][column] = value;
        }

        public float Matrix00 { get => _m[0][0]; set => _m[0][0] = value; }
        public float Matrix01 { get => _m[0][1]; set => _m[0][1] = value; }
        public float Matrix02 { get => _m[0][2]; set => _m[0][2] = value; }
        public float Matrix03 { get => _m[0][3]; set => _m[0][3] = value; }
        public float Matrix04 { get => _m[0][4]; set => _m[0][4] = value; }
        public float Matrix10 { get => _m[1][0]; set => _m[1][0] = value; }
        public float Matrix11 { get => _m[1][1]; set => _m[1][1] = value; }
        public float Matrix12 { get => _m[1][2]; set => _m[1][2] = value; }
        public float Matrix13 { get => _m[1][3]; set => _m[1][3] = value; }
        public float Matrix14 { get => _m[1][4]; set => _m[1][4] = value; }
        public float Matrix20 { get => _m[2][0]; set => _m[2][0] = value; }
        public float Matrix21 { get => _m[2][1]; set => _m[2][1] = value; }
        public float Matrix22 { get => _m[2][2]; set => _m[2][2] = value; }
        public float Matrix23 { get => _m[2][3]; set => _m[2][3] = value; }
        public float Matrix24 { get => _m[2][4]; set => _m[2][4] = value; }
        public float Matrix30 { get => _m[3][0]; set => _m[3][0] = value; }
        public float Matrix31 { get => _m[3][1]; set => _m[3][1] = value; }
        public float Matrix32 { get => _m[3][2]; set => _m[3][2] = value; }
        public float Matrix33 { get => _m[3][3]; set => _m[3][3] = value; }
        public float Matrix34 { get => _m[3][4]; set => _m[3][4] = value; }
        public float Matrix40 { get => _m[4][0]; set => _m[4][0] = value; }
        public float Matrix41 { get => _m[4][1]; set => _m[4][1] = value; }
        public float Matrix42 { get => _m[4][2]; set => _m[4][2] = value; }
        public float Matrix43 { get => _m[4][3]; set => _m[4][3] = value; }
        public float Matrix44 { get => _m[4][4]; set => _m[4][4] = value; }

        /// <summary>
        /// Converts GDI+ 5x5 row-vector ColorMatrix to Skia 4x5 column-vector color filter matrix.
        /// </summary>
        internal float[] ToSkiaColorMatrix()
        {
            // GDI+: out_c = in_r * m[0,c] + in_g * m[1,c] + in_b * m[2,c] + in_a * m[3,c] + m[4,c]
            // Skia: row-major 4x5: [R_r, R_g, R_b, R_a, R_t,  G_r, ...,  B_r, ...,  A_r, ...]
            return new float[20]
            {
                _m[0][0], _m[1][0], _m[2][0], _m[3][0], _m[4][0],
                _m[0][1], _m[1][1], _m[2][1], _m[3][1], _m[4][1],
                _m[0][2], _m[1][2], _m[2][2], _m[3][2], _m[4][2],
                _m[0][3], _m[1][3], _m[2][3], _m[3][3], _m[4][3]
            };
        }
    }

    public sealed class ColorMap
    {
        public Color OldColor { get; set; }
        public Color NewColor { get; set; }
    }

    public sealed class ImageAttributes : ICloneable, IDisposable
    {
        internal ColorMatrix _colorMatrix;
        internal ColorMap[] _remapTable;
        internal Color? _colorKeyLow;
        internal Color? _colorKeyHigh;
        internal float? _gamma;
        internal WrapMode _wrapMode = WrapMode.Clamp;

        public void SetColorMatrix(ColorMatrix newColorMatrix) => SetColorMatrix(newColorMatrix, ColorMatrixFlag.Default, ColorAdjustType.Default);

        public void SetColorMatrix(ColorMatrix newColorMatrix, ColorMatrixFlag flags) => SetColorMatrix(newColorMatrix, flags, ColorAdjustType.Default);

        public void SetColorMatrix(ColorMatrix newColorMatrix, ColorMatrixFlag mode, ColorAdjustType type)
        {
            _colorMatrix = newColorMatrix;
        }

        public void ClearColorMatrix(ColorAdjustType type = ColorAdjustType.Default) => _colorMatrix = null;

        public void SetRemapTable(ColorMap[] map, ColorAdjustType type = ColorAdjustType.Default)
        {
            _remapTable = map != null ? (ColorMap[])map.Clone() : null;
        }

        public void ClearRemapTable(ColorAdjustType type = ColorAdjustType.Default) => _remapTable = null;

        public void SetColorKey(Color colorLow, Color colorHigh, ColorAdjustType type = ColorAdjustType.Default)
        {
            _colorKeyLow = colorLow;
            _colorKeyHigh = colorHigh;
        }

        public void ClearColorKey(ColorAdjustType type = ColorAdjustType.Default)
        {
            _colorKeyLow = null;
            _colorKeyHigh = null;
        }

        public void SetGamma(float gamma, ColorAdjustType type = ColorAdjustType.Default) => _gamma = gamma;
        public void ClearGamma(ColorAdjustType type = ColorAdjustType.Default) => _gamma = null;
        public void SetWrapMode(WrapMode mode) => _wrapMode = mode;
        public void SetWrapMode(WrapMode mode, Color color) => _wrapMode = mode;
        public void SetWrapMode(WrapMode mode, Color color, bool clamp) => _wrapMode = mode;

        internal SKColorFilter CreateColorFilter()
        {
            if (_colorMatrix != null)
                return SKColorFilter.CreateColorMatrix(_colorMatrix.ToSkiaColorMatrix());
            return null;
        }

        public object Clone()
        {
            return new ImageAttributes
            {
                _colorMatrix = _colorMatrix,
                _remapTable = _remapTable != null ? (ColorMap[])_remapTable.Clone() : null,
                _colorKeyLow = _colorKeyLow,
                _colorKeyHigh = _colorKeyHigh,
                _gamma = _gamma,
                _wrapMode = _wrapMode
            };
        }

        public void Dispose() { }
    }

    public sealed class BitmapData
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public int Stride { get; set; }
        public PixelFormat PixelFormat { get; set; }
        public IntPtr Scan0 { get; set; }
        public int Reserved { get; set; }

        internal Rectangle LockRect { get; set; }
        internal ImageLockMode LockMode { get; set; }
        internal IntPtr AllocatedBuffer { get; set; }
    }

    public sealed class Encoder
    {
        public Guid Guid { get; }
        public Encoder(Guid guid) => Guid = guid;

        public static readonly Encoder Compression = new Encoder(new Guid("{e09d739d-ccd4-44ee-8eba-3fbf8be4fc58}"));
        public static readonly Encoder ColorDepth = new Encoder(new Guid("{66087055-ad66-4c7c-9a18-38a2310b8337}"));
        public static readonly Encoder ScanMethod = new Encoder(new Guid("{3a4e2661-3109-4e56-8536-42c156e7dcfa}"));
        public static readonly Encoder Version = new Encoder(new Guid("{24d18c76-814a-41a4-bf53-1c219cccf797}"));
        public static readonly Encoder RenderMethod = new Encoder(new Guid("{6d42c53a-229a-4825-8bb7-5c99e2b9a8b8}"));
        public static readonly Encoder Quality = new Encoder(new Guid("{1d5be4b5-fa4a-452d-9cdd-5db35105e7eb}"));
        public static readonly Encoder Transformation = new Encoder(new Guid("{8d0eb2d1-a58e-4ea8-aa14-108074b7b6f9}"));
        public static readonly Encoder LuminanceTable = new Encoder(new Guid("{edb33bce-0266-4a77-b904-27216099e717}"));
        public static readonly Encoder ChrominanceTable = new Encoder(new Guid("{f2e455dc-09b3-4316-8260-676ada32481c}"));
        public static readonly Encoder SaveFlag = new Encoder(new Guid("{292266fc-ac40-47bf-8cfc-a85b89a655de}"));
    }

    public sealed class EncoderParameter : IDisposable
    {
        public Encoder Encoder { get; set; }
        public EncoderParameterValueType Type { get; }
        public EncoderParameterValueType ValueType => Type;
        public int NumberOfValues { get; }
        internal long LongValue { get; }

        public EncoderParameter(Encoder encoder, long value)
        {
            Encoder = encoder;
            LongValue = value;
            Type = EncoderParameterValueType.ValueTypeLong;
            NumberOfValues = 1;
        }

        public EncoderParameter(Encoder encoder, byte value) : this(encoder, (long)value) { }
        public EncoderParameter(Encoder encoder, short value) : this(encoder, (long)value) { }
        public EncoderParameter(Encoder encoder, string value)
        {
            Encoder = encoder;
            Type = EncoderParameterValueType.ValueTypeAscii;
            NumberOfValues = value?.Length ?? 0;
        }

        public void Dispose() { }
    }

    public sealed class EncoderParameters : IDisposable
    {
        public EncoderParameter[] Param { get; set; }

        public EncoderParameters() : this(1) { }
        public EncoderParameters(int count) => Param = new EncoderParameter[count];

        public void Dispose()
        {
            if (Param != null)
            {
                foreach (var p in Param)
                    p?.Dispose();
            }
        }
    }

    public sealed class ImageCodecInfo
    {
        public Guid Clsid { get; set; }
        public Guid FormatID { get; set; }
        public string CodecName { get; set; }
        public string DllName { get; set; }
        public string FormatDescription { get; set; }
        public string FilenameExtension { get; set; }
        public string MimeType { get; set; }
        public int Version { get; set; }

        private static readonly ImageCodecInfo[] _codecs = new[]
        {
            new ImageCodecInfo { FormatID = ImageFormat.Bmp.Guid, CodecName = "Skia BMP", FormatDescription = "BMP", FilenameExtension = "*.BMP;*.DIB;*.RLE", MimeType = "image/bmp" },
            new ImageCodecInfo { FormatID = ImageFormat.Jpeg.Guid, CodecName = "Skia JPEG", FormatDescription = "JPEG", FilenameExtension = "*.JPG;*.JPEG;*.JPE;*.JFIF", MimeType = "image/jpeg" },
            new ImageCodecInfo { FormatID = ImageFormat.Gif.Guid, CodecName = "Skia GIF", FormatDescription = "GIF", FilenameExtension = "*.GIF", MimeType = "image/gif" },
            new ImageCodecInfo { FormatID = ImageFormat.Tiff.Guid, CodecName = "Skia TIFF", FormatDescription = "TIFF", FilenameExtension = "*.TIF;*.TIFF", MimeType = "image/tiff" },
            new ImageCodecInfo { FormatID = ImageFormat.Png.Guid, CodecName = "Skia PNG", FormatDescription = "PNG", FilenameExtension = "*.PNG", MimeType = "image/png" },
            new ImageCodecInfo { FormatID = ImageFormat.Webp.Guid, CodecName = "Skia WEBP", FormatDescription = "WEBP", FilenameExtension = "*.WEBP", MimeType = "image/webp" }
        };

        public static ImageCodecInfo[] GetImageEncoders() => (ImageCodecInfo[])_codecs.Clone();
        public static ImageCodecInfo[] GetImageDecoders() => (ImageCodecInfo[])_codecs.Clone();
    }

    public sealed class PropertyItem
    {
        public int Id { get; set; }
        public int Len { get; set; }
        public short Type { get; set; }
        public byte[] Value { get; set; }
    }

    public sealed class ColorPalette
    {
        public int Flags { get; internal set; }
        public Color[] Entries { get; internal set; } = Array.Empty<Color>();
        internal ColorPalette(int count = 0) => Entries = new Color[count];
    }

    public sealed class MetafileHeader
    {
        public Rectangle Bounds { get; internal set; }
        public float DpiX { get; internal set; } = 96f;
        public float DpiY { get; internal set; } = 96f;
        public int MetafileSize { get; internal set; }
    }
}
