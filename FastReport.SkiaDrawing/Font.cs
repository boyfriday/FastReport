// Licensed under the MIT License.
// SkiaSharp-backed System.Drawing.Font, FontFamily, SystemFonts, and FontCollection classes.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using FastReport.SkiaDrawing;
using SkiaSharp;

namespace System.Drawing
{
    public sealed class FontFamily : MarshalByRefObject, IDisposable
    {
        private static readonly ConcurrentDictionary<string, SKTypeface> _typefaceCache =
            new ConcurrentDictionary<string, SKTypeface>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, string[]> _crossPlatformFallbacks =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["Arial"] = new[] { "Arial", "Liberation Sans", "DejaVu Sans", "Noto Sans", "FreeSans", "Helvetica" },
                ["Tahoma"] = new[] { "Tahoma", "DejaVu Sans", "Liberation Sans", "Noto Sans", "Arial" },
                ["Verdana"] = new[] { "Verdana", "DejaVu Sans", "Liberation Sans", "Noto Sans" },
                ["Segoe UI"] = new[] { "Segoe UI", "Liberation Sans", "DejaVu Sans", "Noto Sans", "Ubuntu" },
                ["Microsoft Sans Serif"] = new[] { "Microsoft Sans Serif", "Liberation Sans", "DejaVu Sans", "Noto Sans" },
                ["Times New Roman"] = new[] { "Times New Roman", "Liberation Serif", "DejaVu Serif", "Noto Serif", "FreeSerif" },
                ["Georgia"] = new[] { "Georgia", "Liberation Serif", "DejaVu Serif", "Noto Serif" },
                ["Courier New"] = new[] { "Courier New", "Liberation Mono", "DejaVu Sans Mono", "Noto Sans Mono", "FreeMono" },
                ["Consolas"] = new[] { "Consolas", "Liberation Mono", "DejaVu Sans Mono", "Noto Sans Mono" },
                ["Calibri"] = new[] { "Calibri", "Carlito", "Liberation Sans", "DejaVu Sans", "Noto Sans" },
                ["Cambria"] = new[] { "Cambria", "Caladea", "Liberation Serif", "DejaVu Serif" },
                ["SimSun"] = new[] { "SimSun", "Noto Serif CJK SC", "Noto Sans CJK SC", "WenQuanYi Zen Hei" },
                ["MS UI Gothic"] = new[] { "MS UI Gothic", "Noto Sans CJK JP", "IPAGothic" }
            };

        private readonly string _name;
        private readonly SKTypeface _explicitTypeface;
        private readonly FontCollection _fontCollection;

        public FontFamily(string name) : this(name, (FontCollection)null) { }

        public FontFamily(string name, FontCollection fontCollection)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("Font family name cannot be null or empty.", nameof(name));
            _name = name;
            _fontCollection = fontCollection;
            if (fontCollection != null)
            {
                _explicitTypeface = fontCollection.FindTypeface(name, FontStyle.Regular);
            }
        }

        public FontFamily(GenericFontFamilies genericFamily)
        {
            _name = genericFamily switch
            {
                GenericFontFamilies.Serif => ResolveFirstAvailable("Times New Roman", "Liberation Serif", "DejaVu Serif", "Noto Serif", "serif"),
                GenericFontFamilies.Monospace => ResolveFirstAvailable("Courier New", "Liberation Mono", "DejaVu Sans Mono", "Noto Sans Mono", "monospace"),
                _ => ResolveFirstAvailable("Arial", "Liberation Sans", "DejaVu Sans", "Noto Sans", "sans-serif")
            };
        }

        internal FontFamily(string name, SKTypeface typeface)
        {
            _name = string.IsNullOrEmpty(name) ? (typeface?.FamilyName ?? "Arial") : name;
            _explicitTypeface = typeface;
        }

        public string Name => _name;

        public string GetName(int language) => _name;

        public static FontFamily GenericSansSerif => new FontFamily(GenericFontFamilies.SansSerif);
        public static FontFamily GenericSerif => new FontFamily(GenericFontFamilies.Serif);
        public static FontFamily GenericMonospace => new FontFamily(GenericFontFamilies.Monospace);

        public static FontFamily[] Families => new InstalledFontCollection().Families;

        public static FontFamily[] GetFamilies(Graphics graphics) => Families;

        public bool IsStyleAvailable(FontStyle style) => true;

        public int GetEmHeight(FontStyle style)
        {
            var tf = GetTypeface(style);
            return tf?.UnitsPerEm > 0 ? tf.UnitsPerEm : 2048;
        }

        public int GetCellAscent(FontStyle style)
        {
            var tf = GetTypeface(style);
            int em = tf?.UnitsPerEm > 0 ? tf.UnitsPerEm : 2048;
            using var skFont = new SKFont(tf, em);
            return (int)Math.Round(-skFont.Metrics.Ascent);
        }

        public int GetCellDescent(FontStyle style)
        {
            var tf = GetTypeface(style);
            int em = tf?.UnitsPerEm > 0 ? tf.UnitsPerEm : 2048;
            using var skFont = new SKFont(tf, em);
            return (int)Math.Round(skFont.Metrics.Descent);
        }

        public int GetLineSpacing(FontStyle style)
        {
            var tf = GetTypeface(style);
            int em = tf?.UnitsPerEm > 0 ? tf.UnitsPerEm : 2048;
            using var skFont = new SKFont(tf, em);
            var m = skFont.Metrics;
            return (int)Math.Round(-m.Ascent + m.Descent + m.Leading);
        }

        internal SKTypeface GetTypeface(FontStyle style)
        {
            if (_fontCollection != null)
            {
                var found = _fontCollection.FindTypeface(_name, style);
                if (found != null) return found;
            }
            if (_explicitTypeface != null)
            {
                // Check if requested style matches explicit typeface or if we have a better match
                return _explicitTypeface;
            }

            // Also check globally registered PrivateFontCollections
            var priv = PrivateFontCollection.FindGlobalTypeface(_name, style);
            if (priv != null) return priv;

            string key = $"{_name}|{(int)(style & (FontStyle.Bold | FontStyle.Italic))}";
            return _typefaceCache.GetOrAdd(key, _ => ResolveTypeface(_name, style));
        }

        internal static SKFontStyle ToSKFontStyle(FontStyle style)
        {
            var weight = (style & FontStyle.Bold) != 0 ? SKFontStyleWeight.Bold : SKFontStyleWeight.Normal;
            var slant = (style & FontStyle.Italic) != 0 ? SKFontStyleSlant.Italic : SKFontStyleSlant.Upright;
            return new SKFontStyle(weight, SKFontStyleWidth.Normal, slant);
        }

        private static SKTypeface ResolveTypeface(string familyName, FontStyle style)
        {
            var skStyle = ToSKFontStyle(style);
            var fm = SKFontManager.Default;

            var tf = fm.MatchFamily(familyName, skStyle);
            if (tf != null && string.Equals(tf.FamilyName, familyName, StringComparison.OrdinalIgnoreCase))
                return tf;

            // Try known cross-platform fallbacks (e.g., Windows fonts on Linux)
            if (_crossPlatformFallbacks.TryGetValue(familyName, out var candidates))
            {
                foreach (var candidate in candidates)
                {
                    var fallback = fm.MatchFamily(candidate, skStyle);
                    if (fallback != null && string.Equals(fallback.FamilyName, candidate, StringComparison.OrdinalIgnoreCase))
                    {
                        tf?.Dispose();
                        return fallback;
                    }
                    fallback?.Dispose();
                }
            }

            if (tf != null)
                return tf;

            return SKTypeface.FromFamilyName(familyName, skStyle) ?? SKTypeface.Default;
        }

        private static string ResolveFirstAvailable(params string[] names)
        {
            var fm = SKFontManager.Default;
            foreach (var n in names)
            {
                using var tf = fm.MatchFamily(n);
                if (tf != null && string.Equals(tf.FamilyName, n, StringComparison.OrdinalIgnoreCase))
                    return tf.FamilyName;
            }
            return SKTypeface.Default?.FamilyName ?? names[0];
        }

        public override bool Equals(object obj)
            => obj is FontFamily other && string.Equals(_name, other._name, StringComparison.OrdinalIgnoreCase);

        public override int GetHashCode()
            => StringComparer.OrdinalIgnoreCase.GetHashCode(_name);

        public override string ToString() => $"[FontFamily: Name={_name}]";

        public void Dispose() { }
    }

    public sealed class Font : MarshalByRefObject, ICloneable, IDisposable
    {
        private readonly FontFamily _fontFamily;
        private readonly float _size;
        private readonly FontStyle _style;
        private readonly GraphicsUnit _unit;
        private readonly byte _gdiCharSet;
        private readonly bool _gdiVerticalFont;
        private readonly string _originalFontName;

        public Font(Font prototype, FontStyle newStyle)
            : this(prototype?.FontFamily ?? FontFamily.GenericSansSerif, prototype?.Size ?? 8.25f, newStyle, prototype?.Unit ?? GraphicsUnit.Point, prototype?.GdiCharSet ?? 1, prototype?.GdiVerticalFont ?? false)
        {
        }

        public Font(FontFamily family, float emSize, FontStyle style, GraphicsUnit unit, byte gdiCharSet, bool gdiVerticalFont)
        {
            _fontFamily = family ?? FontFamily.GenericSansSerif;
            _size = emSize > 0 ? emSize : 8.25f;
            _style = style;
            _unit = unit;
            _gdiCharSet = gdiCharSet;
            _gdiVerticalFont = gdiVerticalFont;
            _originalFontName = _fontFamily.Name;
        }

        public Font(FontFamily family, float emSize, FontStyle style, GraphicsUnit unit, byte gdiCharSet)
            : this(family, emSize, style, unit, gdiCharSet, false) { }

        public Font(FontFamily family, float emSize, FontStyle style, GraphicsUnit unit)
            : this(family, emSize, style, unit, 1, false) { }

        public Font(FontFamily family, float emSize, FontStyle style)
            : this(family, emSize, style, GraphicsUnit.Point, 1, false) { }

        public Font(FontFamily family, float emSize, GraphicsUnit unit)
            : this(family, emSize, FontStyle.Regular, unit, 1, false) { }

        public Font(FontFamily family, float emSize)
            : this(family, emSize, FontStyle.Regular, GraphicsUnit.Point, 1, false) { }

        public Font(string familyName, float emSize, FontStyle style, GraphicsUnit unit, byte gdiCharSet, bool gdiVerticalFont)
            : this(new FontFamily(string.IsNullOrEmpty(familyName) ? FontFamily.GenericSansSerif.Name : familyName), emSize, style, unit, gdiCharSet, gdiVerticalFont)
        {
            _originalFontName = familyName;
        }

        public Font(string familyName, float emSize, FontStyle style, GraphicsUnit unit, byte gdiCharSet)
            : this(familyName, emSize, style, unit, gdiCharSet, false) { }

        public Font(string familyName, float emSize, FontStyle style, GraphicsUnit unit)
            : this(familyName, emSize, style, unit, 1, false) { }

        public Font(string familyName, float emSize, FontStyle style)
            : this(familyName, emSize, style, GraphicsUnit.Point, 1, false) { }

        public Font(string familyName, float emSize, GraphicsUnit unit)
            : this(familyName, emSize, FontStyle.Regular, unit, 1, false) { }

        public Font(string familyName, float emSize)
            : this(familyName, emSize, FontStyle.Regular, GraphicsUnit.Point, 1, false) { }

        public FontFamily FontFamily => _fontFamily;
        public string Name => _fontFamily.Name;
        public string OriginalFontName => _originalFontName ?? _fontFamily.Name;
        public string SystemFontName => string.Empty;
        public bool IsSystemFont => false;
        public float Size => _size;
        public FontStyle Style => _style;
        public GraphicsUnit Unit => _unit;
        public byte GdiCharSet => _gdiCharSet;
        public bool GdiVerticalFont => _gdiVerticalFont;
        public bool Bold => (_style & FontStyle.Bold) != 0;
        public bool Italic => (_style & FontStyle.Italic) != 0;
        public bool Underline => (_style & FontStyle.Underline) != 0;
        public bool Strikeout => (_style & FontStyle.Strikeout) != 0;

        public float SizeInPoints
        {
            get
            {
                if (_unit == GraphicsUnit.Point) return _size;
                float px = SkiaConvert.ConvertToPixels(_size, _unit, 96f);
                return px * 72f / 96f;
            }
        }

        public int Height => (int)Math.Ceiling(GetHeight(96f));

        public float GetHeight() => GetHeight(96f);

        public float GetHeight(Graphics graphics)
            => GetHeight(graphics?.DpiY ?? 96f);

        public float GetHeight(float dpi)
        {
            float pxSize = GetPixelSize(dpi);
            int em = _fontFamily.GetEmHeight(_style);
            int lineSpacing = _fontFamily.GetLineSpacing(_style);
            if (em > 0 && lineSpacing > 0)
                return pxSize * lineSpacing / em;
            return pxSize * 1.15f;
        }

        internal float GetPixelSize(float dpi = 96f)
            => SkiaConvert.ConvertToPixels(_size, _unit, dpi);

        internal SKTypeface GetTypeface() => _fontFamily.GetTypeface(_style);

        internal SKFont CreateSKFont(float dpi = 96f)
        {
            var tf = GetTypeface();
            float pxSize = GetPixelSize(dpi);
            var font = new SKFont(tf, pxSize)
            {
                Subpixel = true,
                Edging = SKFontEdging.Antialias
            };
            // Synthetic bold / oblique if typeface doesn't natively carry it
            if (Bold && tf != null && !tf.IsBold)
                font.Embolden = true;
            if (Italic && tf != null && !tf.IsItalic)
                font.SkewX = -0.25f;
            return font;
        }

        public object Clone() => new Font(_fontFamily, _size, _style, _unit, _gdiCharSet, _gdiVerticalFont);

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(this, obj)) return true;
            if (obj is Font other)
            {
                return _fontFamily.Equals(other._fontFamily) &&
                       Math.Abs(_size - other._size) < 1e-4f &&
                       _style == other._style &&
                       _unit == other._unit &&
                       _gdiCharSet == other._gdiCharSet &&
                       _gdiVerticalFont == other._gdiVerticalFont;
            }
            return false;
        }

        public override int GetHashCode()
            => HashCode.Combine(_fontFamily, _size, _style, _unit);

        public override string ToString()
            => $"[Font: Name={Name}, Size={Size}, Units={(int)Unit}, GdiCharSet={GdiCharSet}, GdiVerticalFont={GdiVerticalFont}]";

        public void Dispose() { }
    }

    public static class SystemFonts
    {
        public static Font DefaultFont => new Font(FontFamily.GenericSansSerif, 8.25f);
        public static Font CaptionFont => DefaultFont;
        public static Font DialogFont => DefaultFont;
        public static Font IconTitleFont => DefaultFont;
        public static Font MenuFont => DefaultFont;
        public static Font MessageBoxFont => DefaultFont;
        public static Font SmallCaptionFont => DefaultFont;
        public static Font StatusFont => DefaultFont;

        public static Font GetFontByName(string systemFontName) => DefaultFont;
    }
}

namespace System.Drawing.Text
{
    public abstract class FontCollection : IDisposable
    {
        protected readonly List<SKTypeface> _typefaces = new List<SKTypeface>();
        protected readonly object _sync = new object();

        public virtual FontFamily[] Families
        {
            get
            {
                lock (_sync)
                {
                    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var list = new List<FontFamily>();
                    foreach (var tf in _typefaces)
                    {
                        if (!string.IsNullOrEmpty(tf.FamilyName) && seen.Add(tf.FamilyName))
                            list.Add(new FontFamily(tf.FamilyName, this));
                    }
                    return list.ToArray();
                }
            }
        }

        internal virtual SKTypeface FindTypeface(string familyName, FontStyle style)
        {
            lock (_sync)
            {
                SKTypeface best = null;
                int bestScore = -1;
                bool wantBold = (style & FontStyle.Bold) != 0;
                bool wantItalic = (style & FontStyle.Italic) != 0;
                foreach (var tf in _typefaces)
                {
                    if (!string.Equals(tf.FamilyName, familyName, StringComparison.OrdinalIgnoreCase))
                        continue;
                    int score = 1;
                    if (tf.IsBold == wantBold) score += 2;
                    if (tf.IsItalic == wantItalic) score += 2;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = tf;
                    }
                }
                return best;
            }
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
                lock (_sync)
                {
                    foreach (var tf in _typefaces)
                        tf?.Dispose();
                    _typefaces.Clear();
                }
            }
        }
    }

    public sealed class InstalledFontCollection : FontCollection
    {
        public override FontFamily[] Families
        {
            get
            {
                var fm = SKFontManager.Default;
                return fm.FontFamilies.Select(n => new FontFamily(n)).ToArray();
            }
        }
    }

    public sealed class PrivateFontCollection : FontCollection
    {
        private static readonly List<WeakReference<PrivateFontCollection>> _instances =
            new List<WeakReference<PrivateFontCollection>>();
        private static readonly object _instancesLock = new object();

        public PrivateFontCollection()
        {
            lock (_instancesLock)
            {
                _instances.Add(new WeakReference<PrivateFontCollection>(this));
            }
        }

        public void AddFontFile(string filename)
        {
            if (string.IsNullOrEmpty(filename) || !File.Exists(filename))
                throw new FileNotFoundException("Font file not found.", filename);

            var tf = SKTypeface.FromFile(filename);
            if (tf == null)
                throw new ArgumentException($"Could not load font from '{filename}'.", nameof(filename));

            lock (_sync)
            {
                _typefaces.Add(tf);
            }
        }

        public void AddMemoryFont(IntPtr memory, int length)
        {
            if (memory == IntPtr.Zero || length <= 0)
                throw new ArgumentException("Invalid font memory buffer.");

            byte[] buffer = new byte[length];
            Marshal.Copy(memory, buffer, 0, length);
            var data = SKData.CreateCopy(buffer);
            var tf = SKTypeface.FromData(data);
            if (tf == null)
            {
                data.Dispose();
                throw new ArgumentException("Could not load font from memory.");
            }

            lock (_sync)
            {
                _typefaces.Add(tf);
            }
        }

        internal static SKTypeface FindGlobalTypeface(string familyName, FontStyle style)
        {
            lock (_instancesLock)
            {
                for (int i = _instances.Count - 1; i >= 0; i--)
                {
                    if (_instances[i].TryGetTarget(out var pfc))
                    {
                        var tf = pfc.FindTypeface(familyName, style);
                        if (tf != null) return tf;
                    }
                    else
                    {
                        _instances.RemoveAt(i);
                    }
                }
            }
            return null;
        }
    }
}
