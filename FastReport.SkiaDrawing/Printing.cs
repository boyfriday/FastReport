// Licensed under the MIT License.
// Cross-platform System.Drawing.Printing types for FastReport OpenSource.

using System;
using System.Collections;
using System.ComponentModel;

namespace System.Drawing.Printing
{
    public enum Duplex
    {
        Default = -1,
        Simplex = 1,
        Vertical = 2,
        Horizontal = 3
    }

    public enum PrintRange
    {
        AllPages = 0,
        Selection = 1,
        SomePages = 2,
        CurrentPage = 0x00400000
    }

    public enum PaperSourceKind
    {
        Upper = 1,
        Lower = 2,
        Middle = 3,
        Manual = 4,
        Envelope = 5,
        ManualFeed = 6,
        AutomaticFeed = 7,
        TractorFeed = 8,
        SmallFormat = 9,
        LargeFormat = 10,
        LargeCapacity = 11,
        Cassette = 14,
        FormSource = 15,
        Custom = 257
    }

    public enum PrinterResolutionKind
    {
        High = -4,
        Medium = -3,
        Low = -2,
        Draft = -1,
        Custom = 0
    }

    public enum PaperKind
    {
        Custom = 0,
        Letter = 1,
        LetterSmall = 2,
        Tabloid = 3,
        Ledger = 4,
        Legal = 5,
        Statement = 6,
        Executive = 7,
        A3 = 8,
        A4 = 9,
        A4Small = 10,
        A5 = 11,
        B4 = 12,
        B5 = 13,
        Folio = 14,
        Quarto = 15,
        Standard10x14 = 16,
        Standard11x17 = 17,
        Note = 18,
        Number9Envelope = 19,
        Number10Envelope = 20,
        Number11Envelope = 21,
        Number12Envelope = 22,
        Number14Envelope = 23,
        CSheet = 24,
        DSheet = 25,
        ESheet = 26,
        DLEnvelope = 27,
        C5Envelope = 28,
        C3Envelope = 29,
        C4Envelope = 30,
        C6Envelope = 31,
        C65Envelope = 32,
        B4Envelope = 33,
        B5Envelope = 34,
        B6Envelope = 35,
        ItalyEnvelope = 36,
        MonarchEnvelope = 37,
        PersonalEnvelope = 38,
        USStandardFanfold = 39,
        GermanStandardFanfold = 40,
        GermanLegalFanfold = 41,
        IsoB4 = 42,
        JapanesePostcard = 43,
        Standard9x11 = 44,
        Standard10x11 = 45,
        Standard15x11 = 46,
        InviteEnvelope = 47,
        LetterExtra = 50,
        LegalExtra = 51,
        TabloidExtra = 52,
        A4Extra = 53,
        LetterTransverse = 54,
        A4Transverse = 55,
        LetterExtraTransverse = 56,
        APlus = 57,
        BPlus = 58,
        LetterPlus = 59,
        A4Plus = 60,
        A5Transverse = 61,
        B5Transverse = 62,
        A3Extra = 63,
        A5Extra = 64,
        B5Extra = 65,
        A2 = 66,
        A3Transverse = 67,
        A3ExtraTransverse = 68,
        JapaneseDoublePostcard = 69,
        A6 = 70,
        JapaneseEnvelopeKakuNumber2 = 71,
        JapaneseEnvelopeKakuNumber3 = 72,
        JapaneseEnvelopeChouNumber3 = 73,
        JapaneseEnvelopeChouNumber4 = 74,
        LetterRotated = 75,
        A3Rotated = 76,
        A4Rotated = 77,
        A5Rotated = 78,
        B4JisRotated = 79,
        B5JisRotated = 80,
        JapanesePostcardRotated = 81,
        JapaneseDoublePostcardRotated = 82,
        A6Rotated = 83,
        B6Jis = 88,
        B6JisRotated = 89,
        Prc16K = 93,
        Prc32K = 94,
        Prc32KBig = 95,
        PrcEnvelopeNumber1 = 96,
        PrcEnvelopeNumber2 = 97,
        PrcEnvelopeNumber3 = 98,
        PrcEnvelopeNumber4 = 99,
        PrcEnvelopeNumber5 = 100,
        PrcEnvelopeNumber6 = 101,
        PrcEnvelopeNumber7 = 102,
        PrcEnvelopeNumber8 = 103,
        PrcEnvelopeNumber9 = 104,
        PrcEnvelopeNumber10 = 105
    }

    public class Margins : ICloneable
    {
        public int Left { get; set; }
        public int Right { get; set; }
        public int Top { get; set; }
        public int Bottom { get; set; }

        public Margins() : this(100, 100, 100, 100) { }

        public Margins(int left, int right, int top, int bottom)
        {
            Left = left; Right = right; Top = top; Bottom = bottom;
        }

        public object Clone() => new Margins(Left, Right, Top, Bottom);

        public override bool Equals(object obj)
            => obj is Margins m && Left == m.Left && Right == m.Right && Top == m.Top && Bottom == m.Bottom;

        public override int GetHashCode() => HashCode.Combine(Left, Right, Top, Bottom);
    }

    public class PaperSize
    {
        public int Height { get; set; }
        public int Width { get; set; }
        public string PaperName { get; set; }
        public int RawKind { get; set; }
        public PaperKind Kind => Enum.IsDefined(typeof(PaperKind), RawKind) ? (PaperKind)RawKind : PaperKind.Custom;

        public PaperSize() { PaperName = string.Empty; }

        public PaperSize(string name, int width, int height)
        {
            PaperName = name;
            Width = width;
            Height = height;
            RawKind = (int)PaperKind.Custom;
        }
    }

    public class PaperSource
    {
        public string SourceName { get; set; }
        public int RawKind { get; set; }
        public PaperSourceKind Kind => Enum.IsDefined(typeof(PaperSourceKind), RawKind) ? (PaperSourceKind)RawKind : PaperSourceKind.Custom;

        public PaperSource() { SourceName = string.Empty; }
    }

    public class PrinterResolution
    {
        public PrinterResolutionKind Kind { get; set; } = PrinterResolutionKind.Custom;
        public int X { get; set; } = 300;
        public int Y { get; set; } = 300;
    }

    public class PageSettings : ICloneable
    {
        public bool Color { get; set; } = true;
        public bool Landscape { get; set; }
        public Margins Margins { get; set; } = new Margins();
        public PaperSize PaperSize { get; set; } = new PaperSize("A4", 827, 1169) { RawKind = (int)PaperKind.A4 };
        public PaperSource PaperSource { get; set; } = new PaperSource();
        public PrinterResolution PrinterResolution { get; set; } = new PrinterResolution();
        public PrinterSettings PrinterSettings { get; set; }
        public float HardMarginX => 0f;
        public float HardMarginY => 0f;
        public Rectangle Bounds => Landscape
            ? new Rectangle(0, 0, PaperSize.Height, PaperSize.Width)
            : new Rectangle(0, 0, PaperSize.Width, PaperSize.Height);
        public RectangleF PrintableArea => Bounds;

        public PageSettings() : this(new PrinterSettings()) { }
        public PageSettings(PrinterSettings printerSettings) => PrinterSettings = printerSettings;

        public object Clone() => MemberwiseClone();
    }

    public class PrinterSettings : ICloneable
    {
        public class StringCollection : ICollection
        {
            private readonly string[] _items;
            public StringCollection(string[] array) => _items = array ?? Array.Empty<string>();
            public int Count => _items.Length;
            public string this[int index] => _items[index];
            public bool IsSynchronized => false;
            public object SyncRoot => this;
            public void CopyTo(Array array, int index) => _items.CopyTo(array, index);
            public IEnumerator GetEnumerator() => _items.GetEnumerator();
        }

        public class PaperSizeCollection : ICollection
        {
            private readonly PaperSize[] _items;
            public PaperSizeCollection(PaperSize[] array) => _items = array ?? Array.Empty<PaperSize>();
            public int Count => _items.Length;
            public PaperSize this[int index] => _items[index];
            public bool IsSynchronized => false;
            public object SyncRoot => this;
            public void CopyTo(Array array, int index) => _items.CopyTo(array, index);
            public IEnumerator GetEnumerator() => _items.GetEnumerator();
        }

        public class PaperSourceCollection : ICollection
        {
            private readonly PaperSource[] _items;
            public PaperSourceCollection(PaperSource[] array) => _items = array ?? Array.Empty<PaperSource>();
            public int Count => _items.Length;
            public PaperSource this[int index] => _items[index];
            public bool IsSynchronized => false;
            public object SyncRoot => this;
            public void CopyTo(Array array, int index) => _items.CopyTo(array, index);
            public IEnumerator GetEnumerator() => _items.GetEnumerator();
        }

        public static StringCollection InstalledPrinters => new StringCollection(Array.Empty<string>());
        public string PrinterName { get; set; } = string.Empty;
        public bool IsValid => false;
        public bool IsDefaultPrinter => false;
        public bool CanDuplex => false;
        public bool Collate { get; set; } = true;
        public short Copies { get; set; } = 1;
        public Duplex Duplex { get; set; } = Duplex.Default;
        public int FromPage { get; set; }
        public int ToPage { get; set; }
        public int MinimumPage { get; set; }
        public int MaximumPage { get; set; } = 9999;
        public short MaximumCopies => 999;
        public PrintRange PrintRange { get; set; } = PrintRange.AllPages;
        public bool PrintToFile { get; set; }
        public string PrintFileName { get; set; } = string.Empty;
        public bool SupportsColor => true;
        public PageSettings DefaultPageSettings { get; }
        public PaperSizeCollection PaperSizes { get; } = new PaperSizeCollection(new[] { new PaperSize("A4", 827, 1169) { RawKind = (int)PaperKind.A4 } });
        public PaperSourceCollection PaperSources { get; } = new PaperSourceCollection(new[] { new PaperSource { SourceName = "Auto", RawKind = (int)PaperSourceKind.AutomaticFeed } });

        public PrinterSettings()
        {
            DefaultPageSettings = new PageSettings(this);
        }

        public object Clone() => MemberwiseClone();
    }

    public class PrintEventArgs : CancelEventArgs { }

    public class QueryPageSettingsEventArgs : PrintEventArgs
    {
        public PageSettings PageSettings { get; set; }
        public QueryPageSettingsEventArgs(PageSettings pageSettings) => PageSettings = pageSettings;
    }

    public class PrintPageEventArgs : EventArgs
    {
        public Graphics Graphics { get; }
        public Rectangle MarginBounds { get; }
        public Rectangle PageBounds { get; }
        public PageSettings PageSettings { get; }
        public bool HasMorePages { get; set; }
        public bool Cancel { get; set; }

        public PrintPageEventArgs(Graphics graphics, Rectangle marginBounds, Rectangle pageBounds, PageSettings pageSettings)
        {
            Graphics = graphics;
            MarginBounds = marginBounds;
            PageBounds = pageBounds;
            PageSettings = pageSettings;
        }
    }

    public delegate void PrintEventHandler(object sender, PrintEventArgs e);
    public delegate void PrintPageEventHandler(object sender, PrintPageEventArgs e);
    public delegate void QueryPageSettingsEventHandler(object sender, QueryPageSettingsEventArgs e);

    public abstract class PrintController
    {
        public virtual bool IsPreview => false;
    }

    public class StandardPrintController : PrintController { }

    public class PrintDocument : Component
    {
        public string DocumentName { get; set; } = "document";
        public PageSettings DefaultPageSettings { get; set; } = new PageSettings();
        public PrinterSettings PrinterSettings { get; set; } = new PrinterSettings();
        public PrintController PrintController { get; set; } = new StandardPrintController();
        public bool OriginAtMargins { get; set; }

#pragma warning disable CS0067
        public event PrintEventHandler BeginPrint;
        public event PrintEventHandler EndPrint;
        public event PrintPageEventHandler PrintPage;
        public event QueryPageSettingsEventHandler QueryPageSettings;
#pragma warning restore CS0067

        public void Print()
        {
            throw new PlatformNotSupportedException("Direct printing via PrintDocument is not supported in cross-platform Skia mode. Export to PDF or Image instead.");
        }
    }

    public class InvalidPrinterException : SystemException
    {
        public InvalidPrinterException(PrinterSettings settings) : base("Invalid printer settings.") { }
    }
}
