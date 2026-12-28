// Licensed under the MIT License.
// SkiaSharp-backed System.Drawing.StringFormat and CharacterRange.

using System;
using System.Drawing.Text;

namespace System.Drawing
{
    public struct CharacterRange : IEquatable<CharacterRange>
    {
        public int First { get; set; }
        public int Length { get; set; }

        public CharacterRange(int First, int Length)
        {
            this.First = First;
            this.Length = Length;
        }

        public bool Equals(CharacterRange other) => First == other.First && Length == other.Length;
        public override bool Equals(object obj) => obj is CharacterRange other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(First, Length);
        public static bool operator ==(CharacterRange cr1, CharacterRange cr2) => cr1.Equals(cr2);
        public static bool operator !=(CharacterRange cr1, CharacterRange cr2) => !cr1.Equals(cr2);
    }

    public sealed class StringFormat : MarshalByRefObject, ICloneable, IDisposable
    {
        private float _firstTabOffset;
        private float[] _tabStops = Array.Empty<float>();
        internal CharacterRange[] _measurableRanges = Array.Empty<CharacterRange>();

        public StringFormat() : this((StringFormatFlags)0, 0) { }

        public StringFormat(StringFormatFlags options) : this(options, 0) { }

        public StringFormat(StringFormatFlags options, int language)
        {
            FormatFlags = options;
            DigitSubstitutionLanguage = language;
            Alignment = StringAlignment.Near;
            LineAlignment = StringAlignment.Near;
            Trimming = StringTrimming.Character;
            HotkeyPrefix = HotkeyPrefix.None;
            DigitSubstitutionMethod = StringDigitSubstitute.User;
        }

        public StringFormat(StringFormat format)
        {
            if (format == null) throw new ArgumentNullException(nameof(format));
            Alignment = format.Alignment;
            LineAlignment = format.LineAlignment;
            Trimming = format.Trimming;
            FormatFlags = format.FormatFlags;
            HotkeyPrefix = format.HotkeyPrefix;
            DigitSubstitutionLanguage = format.DigitSubstitutionLanguage;
            DigitSubstitutionMethod = format.DigitSubstitutionMethod;
            _firstTabOffset = format._firstTabOffset;
            _tabStops = (float[])format._tabStops.Clone();
            _measurableRanges = (CharacterRange[])format._measurableRanges.Clone();
        }

        public StringAlignment Alignment { get; set; }
        public StringAlignment LineAlignment { get; set; }
        public StringTrimming Trimming { get; set; }
        public StringFormatFlags FormatFlags { get; set; }
        public HotkeyPrefix HotkeyPrefix { get; set; }
        public int DigitSubstitutionLanguage { get; private set; }
        public StringDigitSubstitute DigitSubstitutionMethod { get; private set; }

        public static StringFormat GenericDefault => new StringFormat();

        public static StringFormat GenericTypographic => new StringFormat(
            StringFormatFlags.FitBlackBox | StringFormatFlags.LineLimit | StringFormatFlags.NoClip)
        {
            Trimming = StringTrimming.None
        };

        public void SetDigitSubstitution(int language, StringDigitSubstitute substitute)
        {
            DigitSubstitutionLanguage = language;
            DigitSubstitutionMethod = substitute;
        }

        public void SetTabStops(float firstTabOffset, float[] tabStops)
        {
            _firstTabOffset = firstTabOffset;
            _tabStops = tabStops != null ? (float[])tabStops.Clone() : Array.Empty<float>();
        }

        public float[] GetTabStops(out float firstTabOffset)
        {
            firstTabOffset = _firstTabOffset;
            return (float[])_tabStops.Clone();
        }

        public void SetMeasurableCharacterRanges(CharacterRange[] ranges)
        {
            _measurableRanges = ranges != null ? (CharacterRange[])ranges.Clone() : Array.Empty<CharacterRange>();
        }

        public object Clone() => new StringFormat(this);

        public void Dispose() { }
    }
}
