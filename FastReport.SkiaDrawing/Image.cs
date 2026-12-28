// Licensed under the MIT License.
// SkiaSharp-backed Image, Bitmap, Metafile, and Icon.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using FastReport.SkiaDrawing;
using SkiaSharp;

namespace System.Drawing
{
    public abstract class Image : MarshalByRefObject, ICloneable, IDisposable
    {
        public delegate bool GetThumbnailImageAbort();

        protected SKBitmap _bitmap;
        protected ImageFormat _rawFormat = ImageFormat.MemoryBmp;
        protected PixelFormat _pixelFormat = PixelFormat.Format32bppArgb;
        protected float _dpiX = 96f;
        protected float _dpiY = 96f;
        protected readonly Dictionary<int, PropertyItem> _properties = new Dictionary<int, PropertyItem>();
        protected bool _disposed;

        public object Tag { get; set; }

        public virtual int Width => _bitmap?.Width ?? 0;
        public virtual int Height => _bitmap?.Height ?? 0;
        public Size Size => new Size(Width, Height);
        public SizeF PhysicalDimension => new SizeF(Width, Height);
        public float HorizontalResolution => _dpiX;
        public float VerticalResolution => _dpiY;
        public ImageFormat RawFormat => _rawFormat;
        public PixelFormat PixelFormat => _pixelFormat;
        public int Flags => (int)(ImageFlags.HasAlpha | ImageFlags.ColorSpaceRgb);
        public Guid[] FrameDimensionsList => new[] { FrameDimension.Page.Guid };
        public ColorPalette Palette { get; set; } = new ColorPalette(0);

        public int[] PropertyIdList
        {
            get
            {
                var ids = new int[_properties.Count];
                _properties.Keys.CopyTo(ids, 0);
                return ids;
            }
        }

        public PropertyItem[] PropertyItems
        {
            get
            {
                var items = new PropertyItem[_properties.Count];
                _properties.Values.CopyTo(items, 0);
                return items;
            }
        }

        public PropertyItem GetPropertyItem(int propid)
        {
            if (_properties.TryGetValue(propid, out var item))
                return item;
            throw new ArgumentException($"Property {propid} not found.");
        }

        public void SetPropertyItem(PropertyItem propitem)
        {
            if (propitem != null)
                _properties[propitem.Id] = propitem;
        }

        public void RemovePropertyItem(int propid) => _properties.Remove(propid);

        internal SKBitmap GetSKBitmap() => _bitmap;

        public RectangleF GetBounds(ref GraphicsUnit pageUnit)
        {
            pageUnit = GraphicsUnit.Pixel;
            return new RectangleF(0, 0, Width, Height);
        }

        public int GetFrameCount(FrameDimension dimension) => 1;
        public int SelectActiveFrame(FrameDimension dimension, int frameIndex) => 0;

        public static int GetPixelFormatSize(PixelFormat pixfmt) => ((int)pixfmt >> 8) & 0xFF;
        public static bool IsAlphaPixelFormat(PixelFormat pixfmt) => (pixfmt & PixelFormat.Alpha) != 0;
        public static bool IsCanonicalPixelFormat(PixelFormat pixfmt) => (pixfmt & PixelFormat.Canonical) != 0;
        public static bool IsExtendedPixelFormat(PixelFormat pixfmt) => (pixfmt & PixelFormat.Extended) != 0;

        public static Image FromFile(string filename) => FromFile(filename, false);

        public static Image FromFile(string filename, bool useEmbeddedColorManagement)
        {
            if (string.IsNullOrEmpty(filename)) throw new ArgumentNullException(nameof(filename));
            if (!File.Exists(filename)) throw new FileNotFoundException("Image file not found.", filename);
            byte[] bytes = File.ReadAllBytes(filename);
            using var ms = new MemoryStream(bytes);
            return FromStream(ms, useEmbeddedColorManagement, true);
        }

        public static Image FromStream(Stream stream) => FromStream(stream, false, true);
        public static Image FromStream(Stream stream, bool useEmbeddedColorManagement) => FromStream(stream, useEmbeddedColorManagement, true);

        public static Image FromStream(Stream stream, bool useEmbeddedColorManagement, bool validateImageData)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            using var ms = new MemoryStream();
            if (stream.CanSeek)
                stream.Position = 0;
            stream.CopyTo(ms);
            byte[] data = ms.ToArray();
            if (data.Length == 0)
                throw new ArgumentException("Stream contains no image data.");

            var rawFormat = DetectImageFormat(data);
            using var codec = SKCodec.Create(new MemoryStream(data));
            SKBitmap decoded;
            if (codec != null)
            {
                var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
                decoded = new SKBitmap(info);
                var result = codec.GetPixels(info, decoded.GetPixels());
                if (result != SKCodecResult.Success && result != SKCodecResult.IncompleteInput)
                {
                    decoded.Dispose();
                    decoded = DecodeFallback(data);
                }
            }
            else
            {
                decoded = DecodeFallback(data);
            }

            if (decoded == null)
                throw new ArgumentException("Unable to decode image stream.");

            return new Bitmap(decoded, rawFormat);
        }

        private static SKBitmap DecodeFallback(byte[] data)
        {
            var bmp = SKBitmap.Decode(data);
            if (bmp == null) return null;
            if (bmp.ColorType == SKColorType.Bgra8888 && bmp.AlphaType == SKAlphaType.Unpremul)
                return bmp;

            var converted = new SKBitmap(new SKImageInfo(bmp.Width, bmp.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul));
            using var canvas = new SKCanvas(converted);
            canvas.DrawBitmap(bmp, 0, 0);
            bmp.Dispose();
            return converted;
        }

        internal static ImageFormat DetectImageFormat(byte[] data)
        {
            if (data.Length >= 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47)
                return ImageFormat.Png;
            if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
                return ImageFormat.Jpeg;
            if (data.Length >= 6 && data[0] == 0x47 && data[1] == 0x49 && data[2] == 0x46)
                return ImageFormat.Gif;
            if (data.Length >= 2 && data[0] == 0x42 && data[1] == 0x4D)
                return ImageFormat.Bmp;
            if (data.Length >= 4 && ((data[0] == 0x49 && data[1] == 0x49 && data[2] == 0x2A && data[3] == 0x00) ||
                                     (data[0] == 0x4D && data[1] == 0x4D && data[2] == 0x00 && data[3] == 0x2A)))
                return ImageFormat.Tiff;
            if (data.Length >= 12 && data[0] == 0x52 && data[1] == 0x49 && data[2] == 0x46 && data[3] == 0x46 &&
                data[8] == 0x57 && data[9] == 0x45 && data[10] == 0x42 && data[11] == 0x50)
                return ImageFormat.Webp;
            if (data.Length >= 4 && data[0] == 0x00 && data[1] == 0x00 && data[2] == 0x01 && data[3] == 0x00)
                return ImageFormat.Icon;
            return ImageFormat.Png;
        }

        public void RotateFlip(RotateFlipType rotateFlipType)
        {
            if (_bitmap == null || rotateFlipType == RotateFlipType.RotateNoneFlipNone)
                return;

            int rot = ((int)rotateFlipType) & 3; // 0=0, 1=90, 2=180, 3=270
            bool flipX = (((int)rotateFlipType) & 4) != 0;

            int srcW = _bitmap.Width;
            int srcH = _bitmap.Height;
            int dstW = (rot == 1 || rot == 3) ? srcH : srcW;
            int dstH = (rot == 1 || rot == 3) ? srcW : srcH;

            var dest = new SKBitmap(new SKImageInfo(dstW, dstH, _bitmap.ColorType, _bitmap.AlphaType));
            using (var canvas = new SKCanvas(dest))
            {
                canvas.Clear(SKColors.Transparent);
                canvas.Translate(dstW / 2f, dstH / 2f);
                if (flipX)
                    canvas.Scale(-1f, 1f);
                if (rot != 0)
                    canvas.RotateDegrees(rot * 90f);
                canvas.Translate(-srcW / 2f, -srcH / 2f);
                canvas.DrawBitmap(_bitmap, 0, 0);
            }

            _bitmap.Dispose();
            _bitmap = dest;
        }

        public Image GetThumbnailImage(int thumbWidth, int thumbHeight, GetThumbnailImageAbort callback, IntPtr callbackData)
        {
            if (thumbWidth <= 0) thumbWidth = 1;
            if (thumbHeight <= 0) thumbHeight = 1;
            var bmp = new Bitmap(thumbWidth, thumbHeight);
            using var g = Graphics.FromImage(bmp);
            g.DrawImage(this, new Rectangle(0, 0, thumbWidth, thumbHeight));
            return bmp;
        }

        public void Save(string filename) => Save(filename, ImageFormat.Png);

        public void Save(string filename, ImageFormat format)
        {
            using var fs = new FileStream(filename, FileMode.Create, FileAccess.Write);
            Save(fs, format);
        }

        public void Save(string filename, ImageCodecInfo encoder, EncoderParameters encoderParams)
        {
            using var fs = new FileStream(filename, FileMode.Create, FileAccess.Write);
            Save(fs, encoder, encoderParams);
        }

        public void Save(Stream stream, ImageFormat format)
        {
            SaveCore(stream, format ?? ImageFormat.Png, 90);
        }

        public void Save(Stream stream, ImageCodecInfo encoder, EncoderParameters encoderParams)
        {
            int quality = 90;
            if (encoderParams?.Param != null)
            {
                foreach (var p in encoderParams.Param)
                {
                    if (p?.Encoder != null && p.Encoder.Guid == Encoder.Quality.Guid)
                    {
                        quality = (int)Math.Clamp(p.LongValue, 1, 100);
                    }
                }
            }

            ImageFormat fmt = ImageFormat.Png;
            if (encoder != null)
            {
                if (encoder.FormatID == ImageFormat.Jpeg.Guid || encoder.MimeType == "image/jpeg") fmt = ImageFormat.Jpeg;
                else if (encoder.FormatID == ImageFormat.Bmp.Guid || encoder.MimeType == "image/bmp") fmt = ImageFormat.Bmp;
                else if (encoder.FormatID == ImageFormat.Gif.Guid || encoder.MimeType == "image/gif") fmt = ImageFormat.Gif;
                else if (encoder.FormatID == ImageFormat.Tiff.Guid || encoder.MimeType == "image/tiff") fmt = ImageFormat.Tiff;
                else if (encoder.FormatID == ImageFormat.Webp.Guid || encoder.MimeType == "image/webp") fmt = ImageFormat.Webp;
                else fmt = ImageFormat.Png;
            }

            SaveCore(stream, fmt, quality);
        }

        public void SaveAdd(EncoderParameters encoderParams) { }
        public void SaveAdd(Image image, EncoderParameters encoderParams) { }

        private void SaveCore(Stream stream, ImageFormat format, int quality)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            if (_bitmap == null) throw new ObjectDisposedException(nameof(Image));

            if (format.Equals(ImageFormat.Bmp) || format.Equals(ImageFormat.MemoryBmp))
            {
                EncodeBmp(_bitmap, stream);
                return;
            }
            if (format.Equals(ImageFormat.Tiff))
            {
                EncodeTiff(_bitmap, stream, _dpiX, _dpiY);
                return;
            }

            SKEncodedImageFormat skFmt;
            if (format.Equals(ImageFormat.Jpeg)) skFmt = SKEncodedImageFormat.Jpeg;
            else if (format.Equals(ImageFormat.Webp)) skFmt = SKEncodedImageFormat.Webp;
            else if (format.Equals(ImageFormat.Gif)) skFmt = SKEncodedImageFormat.Gif;
            else skFmt = SKEncodedImageFormat.Png;

            // For JPEG, flatten onto white background if bitmap has alpha to match GDI+ behavior
            SKBitmap source = _bitmap;
            SKBitmap flattened = null;
            if (skFmt == SKEncodedImageFormat.Jpeg && _bitmap.AlphaType != SKAlphaType.Opaque)
            {
                flattened = new SKBitmap(new SKImageInfo(_bitmap.Width, _bitmap.Height, SKColorType.Bgra8888, SKAlphaType.Opaque));
                using var c = new SKCanvas(flattened);
                c.Clear(SKColors.White);
                c.DrawBitmap(_bitmap, 0, 0);
                source = flattened;
            }

            try
            {
                using var image = SKImage.FromBitmap(source);
                using var encoded = image.Encode(skFmt, quality);
                if (encoded != null)
                {
                    encoded.SaveTo(stream);
                    return;
                }

                // Fallback if Skia build lacks GIF encoder: encode as PNG (or minimal GIF)
                if (skFmt == SKEncodedImageFormat.Gif)
                {
                    EncodeGif(_bitmap, stream);
                    return;
                }

                using var pngFallback = image.Encode(SKEncodedImageFormat.Png, 100);
                pngFallback?.SaveTo(stream);
            }
            finally
            {
                flattened?.Dispose();
            }
        }

        private static void EncodeBmp(SKBitmap bitmap, Stream stream)
        {
            int w = bitmap.Width;
            int h = bitmap.Height;
            int rowSize = w * 4;
            int imageSize = rowSize * h;
            int fileSize = 54 + imageSize;

            using var bw = new BinaryWriter(stream, System.Text.Encoding.ASCII, leaveOpen: true);
            // BITMAPFILEHEADER (14 bytes)
            bw.Write((byte)'B');
            bw.Write((byte)'M');
            bw.Write(fileSize);
            bw.Write((short)0);
            bw.Write((short)0);
            bw.Write(54);
            // BITMAPINFOHEADER (40 bytes)
            bw.Write(40);
            bw.Write(w);
            bw.Write(-h); // top-down DIB
            bw.Write((short)1);
            bw.Write((short)32);
            bw.Write(0); // BI_RGB
            bw.Write(imageSize);
            bw.Write(3780); // ~96 DPI
            bw.Write(3780);
            bw.Write(0);
            bw.Write(0);

            byte[] row = new byte[rowSize];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var c = bitmap.GetPixel(x, y);
                    int idx = x * 4;
                    row[idx] = c.Blue;
                    row[idx + 1] = c.Green;
                    row[idx + 2] = c.Red;
                    row[idx + 3] = c.Alpha;
                }
                bw.Write(row);
            }
        }

        private static void EncodeTiff(SKBitmap bitmap, Stream stream, float dpiX, float dpiY)
        {
            // Clean uncompressed RGB Baseline TIFF writer (universally readable)
            int w = bitmap.Width;
            int h = bitmap.Height;
            byte[] rgb = new byte[w * h * 3];
            int pos = 0;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var c = bitmap.GetPixel(x, y);
                    rgb[pos++] = c.Red;
                    rgb[pos++] = c.Green;
                    rgb[pos++] = c.Blue;
                }
            }

            const ushort numEntries = 11;
            int ifdOffset = 8;
            int extraOffset = ifdOffset + 2 + numEntries * 12 + 4;
            int bpsOffset = extraOffset;            // 6 bytes (3 x ushort)
            int xResOffset = bpsOffset + 6;         // 8 bytes (rational)
            int yResOffset = xResOffset + 8;        // 8 bytes (rational)
            int stripOffset = yResOffset + 8;

            using var bw = new BinaryWriter(stream, System.Text.Encoding.ASCII, leaveOpen: true);
            // Header: II, 42, IFD offset
            bw.Write((byte)'I'); bw.Write((byte)'I');
            bw.Write((ushort)42);
            bw.Write(ifdOffset);

            // IFD entries (must be sorted by tag ID)
            bw.Write(numEntries);
            WriteTag(bw, 256, 4, 1, (uint)w);               // ImageWidth
            WriteTag(bw, 257, 4, 1, (uint)h);               // ImageLength
            WriteTag(bw, 258, 3, 3, (uint)bpsOffset);       // BitsPerSample (8,8,8)
            WriteTag(bw, 259, 3, 1, 1);                     // Compression = None
            WriteTag(bw, 262, 3, 1, 2);                     // PhotometricInterpretation = RGB
            WriteTag(bw, 273, 4, 1, (uint)stripOffset);     // StripOffsets
            WriteTag(bw, 277, 3, 1, 3);                     // SamplesPerPixel = 3
            WriteTag(bw, 278, 4, 1, (uint)h);               // RowsPerStrip
            WriteTag(bw, 279, 4, 1, (uint)rgb.Length);      // StripByteCounts
            WriteTag(bw, 282, 5, 1, (uint)xResOffset);      // XResolution
            WriteTag(bw, 283, 5, 1, (uint)yResOffset);      // YResolution
            bw.Write(0u); // Next IFD = 0

            // BitsPerSample values
            bw.Write((ushort)8); bw.Write((ushort)8); bw.Write((ushort)8);
            // XResolution / YResolution rationals
            bw.Write((uint)Math.Max(1, Math.Round(dpiX))); bw.Write(1u);
            bw.Write((uint)Math.Max(1, Math.Round(dpiY))); bw.Write(1u);
            // Strip pixel data
            bw.Write(rgb);

            static void WriteTag(BinaryWriter w2, ushort tag, ushort type, uint count, uint value)
            {
                w2.Write(tag);
                w2.Write(type);
                w2.Write(count);
                w2.Write(value);
            }
        }

        private static void EncodeGif(SKBitmap bitmap, Stream stream)
        {
            // Minimal valid GIF89a encoder with 6x6x6 web-safe 216-color palette + uncompressed LZW blocks
            int w = Math.Min(bitmap.Width, 65535);
            int h = Math.Min(bitmap.Height, 65535);
            using var bw = new BinaryWriter(stream, System.Text.Encoding.ASCII, leaveOpen: true);

            bw.Write("GIF89a".ToCharArray());
            bw.Write((ushort)w);
            bw.Write((ushort)h);
            bw.Write((byte)0xF7); // Global Color Table flag (1), color res (7), 256 entries (7)
            bw.Write((byte)0);    // Background color index
            bw.Write((byte)0);    // Pixel aspect ratio

            // 256-entry palette: 6x6x6 RGB cube (216 colors) + 40 grayscale/padding
            for (int r = 0; r < 6; r++)
                for (int g = 0; g < 6; g++)
                    for (int b = 0; b < 6; b++)
                    {
                        bw.Write((byte)(r * 51));
                        bw.Write((byte)(g * 51));
                        bw.Write((byte)(b * 51));
                    }
            for (int i = 216; i < 256; i++)
            {
                bw.Write((byte)255); bw.Write((byte)255); bw.Write((byte)255);
            }

            // Image descriptor
            bw.Write((byte)0x2C);
            bw.Write((ushort)0); bw.Write((ushort)0);
            bw.Write((ushort)w); bw.Write((ushort)h);
            bw.Write((byte)0);

            // LZW minimum code size = 8 (uncompressed clear-code chunked stream)
            bw.Write((byte)8);
            const int clearCode = 256;
            const int eoiCode = 257;
            var subBlock = new List<byte>(255);
            int bitBuf = 0;
            int bitCount = 0;

            void WriteCode(int code)
            {
                bitBuf |= (code << bitCount);
                bitCount += 9; // Always 9 bits because we emit Clear before table overflows 511
                while (bitCount >= 8)
                {
                    subBlock.Add((byte)(bitBuf & 0xFF));
                    bitBuf >>= 8;
                    bitCount -= 8;
                    if (subBlock.Count == 255)
                    {
                        bw.Write((byte)255);
                        bw.Write(subBlock.ToArray());
                        subBlock.Clear();
                    }
                }
            }

            WriteCode(clearCode);
            int emittedSinceClear = 0;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var c = bitmap.GetPixel(x, y);
                    int ri = (c.Red * 5 + 127) / 255;
                    int gi = (c.Green * 5 + 127) / 255;
                    int bi = (c.Blue * 5 + 127) / 255;
                    int idx = ri * 36 + gi * 6 + bi;
                    WriteCode(idx);
                    emittedSinceClear++;
                    if (emittedSinceClear >= 250)
                    {
                        WriteCode(clearCode);
                        emittedSinceClear = 0;
                    }
                }
            }
            WriteCode(eoiCode);
            if (bitCount > 0)
                subBlock.Add((byte)(bitBuf & 0xFF));
            if (subBlock.Count > 0)
            {
                bw.Write((byte)subBlock.Count);
                bw.Write(subBlock.ToArray());
            }
            bw.Write((byte)0);    // Block terminator
            bw.Write((byte)0x3B); // GIF Trailer
        }

        public abstract object Clone();

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    _bitmap?.Dispose();
                    _bitmap = null;
                }
                _disposed = true;
            }
        }
    }

    public sealed class Bitmap : Image
    {
        public Bitmap(int width, int height) : this(width, height, PixelFormat.Format32bppArgb) { }

        public Bitmap(int width, int height, PixelFormat format)
        {
            if (width <= 0) width = 1;
            if (height <= 0) height = 1;
            _pixelFormat = format;
            _rawFormat = ImageFormat.MemoryBmp;
            var info = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
            _bitmap = new SKBitmap(info);
            _bitmap.Erase(SKColors.Transparent);
        }

        public Bitmap(int width, int height, Graphics g) : this(width, height)
        {
            if (g != null)
            {
                _dpiX = g.DpiX;
                _dpiY = g.DpiY;
            }
        }

        public Bitmap(int width, int height, int stride, PixelFormat format, IntPtr scan0)
            : this(width, height, format)
        {
            if (scan0 != IntPtr.Zero)
            {
                CopyFromScan0(scan0, stride, format, width, height);
            }
        }

        public Bitmap(Image original) : this(original, original?.Width ?? 1, original?.Height ?? 1) { }

        public Bitmap(Image original, Size newSize) : this(original, newSize.Width, newSize.Height) { }

        public Bitmap(Image original, int width, int height)
        {
            if (original == null) throw new ArgumentNullException(nameof(original));
            if (width <= 0) width = 1;
            if (height <= 0) height = 1;
            _pixelFormat = PixelFormat.Format32bppArgb;
            _rawFormat = ImageFormat.MemoryBmp;
            _dpiX = original.HorizontalResolution;
            _dpiY = original.VerticalResolution;

            var info = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
            _bitmap = new SKBitmap(info);
            using var canvas = new SKCanvas(_bitmap);
            canvas.Clear(SKColors.Transparent);
            var src = original.GetSKBitmap();
            if (src != null)
            {
                canvas.DrawBitmap(src, new SKRect(0, 0, src.Width, src.Height), new SKRect(0, 0, width, height),
                    new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
            }
        }

        public Bitmap(Stream stream) : this(stream, false) { }

        public Bitmap(Stream stream, bool useIcm)
        {
            using var img = FromStream(stream, useIcm, true);
            var src = img.GetSKBitmap();
            _bitmap = src.Copy();
            _rawFormat = img.RawFormat;
            _pixelFormat = PixelFormat.Format32bppArgb;
            _dpiX = img.HorizontalResolution;
            _dpiY = img.VerticalResolution;
        }

        public Bitmap(string filename) : this(filename, false) { }

        public Bitmap(string filename, bool useIcm)
        {
            using var img = FromFile(filename, useIcm);
            var src = img.GetSKBitmap();
            _bitmap = src.Copy();
            _rawFormat = img.RawFormat;
            _pixelFormat = PixelFormat.Format32bppArgb;
            _dpiX = img.HorizontalResolution;
            _dpiY = img.VerticalResolution;
        }

        internal Bitmap(SKBitmap skBitmap, ImageFormat rawFormat)
        {
            _bitmap = skBitmap ?? throw new ArgumentNullException(nameof(skBitmap));
            _rawFormat = rawFormat ?? ImageFormat.MemoryBmp;
            _pixelFormat = PixelFormat.Format32bppArgb;
        }

        public void SetResolution(float xDpi, float yDpi)
        {
            if (xDpi > 0) _dpiX = xDpi;
            if (yDpi > 0) _dpiY = yDpi;
        }

        public Color GetPixel(int x, int y)
        {
            var c = _bitmap.GetPixel(x, y);
            return Color.FromArgb(c.Alpha, c.Red, c.Green, c.Blue);
        }

        public void SetPixel(int x, int y, Color color)
        {
            _bitmap.SetPixel(x, y, SkiaConvert.ToSKColor(color));
        }

        public void MakeTransparent()
        {
            if (Width > 0 && Height > 0)
                MakeTransparent(GetPixel(0, Height - 1));
        }

        public void MakeTransparent(Color transparentColor)
        {
            int w = _bitmap.Width;
            int h = _bitmap.Height;
            var target = SkiaConvert.ToSKColor(transparentColor);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var px = _bitmap.GetPixel(x, y);
                    if (px.Red == target.Red && px.Green == target.Green && px.Blue == target.Blue)
                        _bitmap.SetPixel(x, y, new SKColor(px.Red, px.Green, px.Blue, 0));
                }
            }
        }

        public BitmapData LockBits(Rectangle rect, ImageLockMode flags, PixelFormat format)
            => LockBits(rect, flags, format, new BitmapData());

        public unsafe BitmapData LockBits(Rectangle rect, ImageLockMode flags, PixelFormat format, BitmapData bitmapData)
        {
            if (bitmapData == null) bitmapData = new BitmapData();
            rect.Intersect(new Rectangle(0, 0, Width, Height));
            bitmapData.Width = rect.Width;
            bitmapData.Height = rect.Height;
            bitmapData.PixelFormat = format;
            bitmapData.LockRect = rect;
            bitmapData.LockMode = flags;

            // Fast path: full-width 32bpp BGRA directly over SKBitmap memory!
            if (rect.X == 0 && rect.Y == 0 && rect.Width == Width && rect.Height == Height &&
                (format == PixelFormat.Format32bppArgb || format == PixelFormat.Format32bppPArgb || format == PixelFormat.Format32bppRgb) &&
                _bitmap.ColorType == SKColorType.Bgra8888)
            {
                bitmapData.Stride = _bitmap.RowBytes;
                bitmapData.Scan0 = _bitmap.GetPixels();
                bitmapData.AllocatedBuffer = IntPtr.Zero;
                return bitmapData;
            }

            int bpp = Math.Max(1, GetPixelFormatSize(format) / 8);
            int stride = ((rect.Width * bpp + 3) / 4) * 4;
            int totalBytes = stride * rect.Height;
            IntPtr buffer = Marshal.AllocHGlobal(Math.Max(1, totalBytes));
            bitmapData.Stride = stride;
            bitmapData.Scan0 = buffer;
            bitmapData.AllocatedBuffer = buffer;

            if ((flags & ImageLockMode.ReadOnly) != 0)
            {
                byte* dst = (byte*)buffer;
                for (int y = 0; y < rect.Height; y++)
                {
                    byte* row = dst + y * stride;
                    for (int x = 0; x < rect.Width; x++)
                    {
                        var c = _bitmap.GetPixel(rect.X + x, rect.Y + y);
                        if (bpp == 4)
                        {
                            row[x * 4 + 0] = c.Blue;
                            row[x * 4 + 1] = c.Green;
                            row[x * 4 + 2] = c.Red;
                            row[x * 4 + 3] = c.Alpha;
                        }
                        else if (bpp == 3)
                        {
                            row[x * 3 + 0] = c.Blue;
                            row[x * 3 + 1] = c.Green;
                            row[x * 3 + 2] = c.Red;
                        }
                        else if (bpp == 1)
                        {
                            row[x] = (byte)(0.299 * c.Red + 0.587 * c.Green + 0.114 * c.Blue);
                        }
                    }
                }
            }

            return bitmapData;
        }

        public unsafe void UnlockBits(BitmapData bitmapdata)
        {
            if (bitmapdata == null) return;
            if (bitmapdata.AllocatedBuffer != IntPtr.Zero)
            {
                try
                {
                    if ((bitmapdata.LockMode & ImageLockMode.WriteOnly) != 0)
                    {
                        int bpp = Math.Max(1, GetPixelFormatSize(bitmapdata.PixelFormat) / 8);
                        byte* src = (byte*)bitmapdata.AllocatedBuffer;
                        var rect = bitmapdata.LockRect;
                        for (int y = 0; y < rect.Height; y++)
                        {
                            byte* row = src + y * bitmapdata.Stride;
                            for (int x = 0; x < rect.Width; x++)
                            {
                                if (bpp == 4)
                                    _bitmap.SetPixel(rect.X + x, rect.Y + y, new SKColor(row[x * 4 + 2], row[x * 4 + 1], row[x * 4 + 0], row[x * 4 + 3]));
                                else if (bpp == 3)
                                    _bitmap.SetPixel(rect.X + x, rect.Y + y, new SKColor(row[x * 3 + 2], row[x * 3 + 1], row[x * 3 + 0], 255));
                                else if (bpp == 1)
                                {
                                    byte v = row[x];
                                    _bitmap.SetPixel(rect.X + x, rect.Y + y, new SKColor(v, v, v, 255));
                                }
                            }
                        }
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(bitmapdata.AllocatedBuffer);
                    bitmapdata.AllocatedBuffer = IntPtr.Zero;
                    bitmapdata.Scan0 = IntPtr.Zero;
                }
            }
            _bitmap.NotifyPixelsChanged();
        }

        private unsafe void CopyFromScan0(IntPtr scan0, int stride, PixelFormat format, int width, int height)
        {
            int bpp = Math.Max(1, GetPixelFormatSize(format) / 8);
            byte* src = (byte*)scan0;
            for (int y = 0; y < height; y++)
            {
                byte* row = src + y * stride;
                for (int x = 0; x < width; x++)
                {
                    if (bpp == 4)
                        _bitmap.SetPixel(x, y, new SKColor(row[x * 4 + 2], row[x * 4 + 1], row[x * 4 + 0], row[x * 4 + 3]));
                    else if (bpp == 3)
                        _bitmap.SetPixel(x, y, new SKColor(row[x * 3 + 2], row[x * 3 + 1], row[x * 3 + 0], 255));
                    else if (bpp == 1)
                    {
                        byte v = row[x];
                        _bitmap.SetPixel(x, y, new SKColor(v, v, v, 255));
                    }
                }
            }
        }

        public Bitmap Clone(Rectangle rect, PixelFormat format)
            => Clone((RectangleF)rect, format);

        public Bitmap Clone(RectangleF rect, PixelFormat format)
        {
            int w = Math.Max(1, (int)Math.Ceiling(rect.Width));
            int h = Math.Max(1, (int)Math.Ceiling(rect.Height));
            var clone = new Bitmap(w, h, format);
            clone.SetResolution(_dpiX, _dpiY);
            using var g = Graphics.FromImage(clone);
            g.DrawImage(this, new RectangleF(0, 0, w, h), rect, GraphicsUnit.Pixel);
            return clone;
        }

        public override object Clone()
        {
            var copy = new Bitmap(_bitmap.Copy(), _rawFormat);
            copy.SetResolution(_dpiX, _dpiY);
            return copy;
        }
    }

    public sealed class Icon : MarshalByRefObject, ICloneable, IDisposable
    {
        private Bitmap _bitmap;

        public int Width => _bitmap?.Width ?? 0;
        public int Height => _bitmap?.Height ?? 0;
        public Size Size => new Size(Width, Height);

        public Icon(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            using var img = Image.FromStream(stream);
            _bitmap = new Bitmap(img);
        }

        public Icon(string fileName)
        {
            using var img = Image.FromFile(fileName);
            _bitmap = new Bitmap(img);
        }

        public Icon(Icon original, Size size) : this(original, size.Width, size.Height) { }
        public Icon(Icon original, int width, int height)
        {
            _bitmap = new Bitmap(original._bitmap, width, height);
        }

        internal Icon(Bitmap bmp) => _bitmap = bmp;

        public Bitmap ToBitmap() => (Bitmap)_bitmap.Clone();

        public void Save(Stream outputStream) => _bitmap?.Save(outputStream, ImageFormat.Png);

        public object Clone() => new Icon((Bitmap)_bitmap.Clone());

        public void Dispose()
        {
            _bitmap?.Dispose();
            _bitmap = null;
        }
    }
}

namespace System.Drawing.Imaging
{
    public sealed class Metafile : Image
    {
        public Metafile(Stream stream)
        {
            _rawFormat = ImageFormat.Emf;
            _bitmap = new SKBitmap(1, 1, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        }

        public Metafile(string filename)
        {
            _rawFormat = ImageFormat.Emf;
            _bitmap = new SKBitmap(1, 1, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        }

        public Metafile(Stream stream, IntPtr referenceHdc) : this(stream) { }
        public Metafile(Stream stream, IntPtr referenceHdc, EmfType type) : this(stream) { }
        public Metafile(Stream stream, IntPtr referenceHdc, Rectangle frameRect, MetafileFrameUnit frameUnit, EmfType type)
        {
            _rawFormat = ImageFormat.Emf;
            int w = Math.Max(1, frameRect.Width);
            int h = Math.Max(1, frameRect.Height);
            _bitmap = new SKBitmap(w, h, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        }

        public Metafile(Stream stream, IntPtr referenceHdc, RectangleF frameRect, MetafileFrameUnit frameUnit, EmfType type)
            : this(stream, referenceHdc, Rectangle.Ceiling(frameRect), frameUnit, type) { }

        public Metafile(string fileName, IntPtr referenceHdc) : this(fileName) { }

        public MetafileHeader GetMetafileHeader() => new MetafileHeader
        {
            Bounds = new Rectangle(0, 0, Width, Height),
            DpiX = _dpiX,
            DpiY = _dpiY
        };

        public override object Clone()
        {
            var copy = new Metafile(Stream.Null);
            copy._bitmap?.Dispose();
            copy._bitmap = _bitmap?.Copy();
            return copy;
        }
    }
}
