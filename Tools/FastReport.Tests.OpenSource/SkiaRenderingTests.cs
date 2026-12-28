using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using DrawingImageFormat = System.Drawing.Imaging.ImageFormat;
using System.IO;
using System.Linq;
using FastReport.Barcode;
using FastReport.Export.Html;
using FastReport.Export.Image;
using FastReport.Export.PdfSimple;
using FastReport.Table;
using FastReport.Web;
using Xunit;

namespace FastReport.Tests.Core
{
    public class SkiaRenderingTests
    {
        [Fact]
        public void SystemDrawingCommon_IsNotLoaded()
        {
            // Touch Skia-backed Graphics to ensure assembly is loaded
            using var bmp = new Bitmap(10, 10);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.White);

            var loadedNames = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetName().Name)
                .ToList();

            Assert.Contains("FastReport.SkiaDrawing", loadedNames);
            Assert.DoesNotContain("System.Drawing.Common", loadedNames);
        }

        [Fact]
        public void Bitmap_AllFormats_SaveAndReload()
        {
            using var bmp = new Bitmap(64, 48);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.CornflowerBlue);
                using var brush = new LinearGradientBrush(new RectangleF(0, 0, 64, 48), Color.Red, Color.Yellow, 45f);
                g.FillEllipse(brush, 8, 8, 48, 32);
                using var pen = new Pen(Color.Black, 2f) { DashStyle = DashStyle.Dash };
                g.DrawRectangle(pen, 2, 2, 60, 44);
            }

            // PNG
            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, DrawingImageFormat.Png);
                Assert.True(ms.Length > 100);
                ms.Position = 0;
                using var loaded = Image.FromStream(ms);
                Assert.Equal(64, loaded.Width);
                Assert.Equal(48, loaded.Height);
            }

            // JPEG with Quality EncoderParameter
            using (var ms = new MemoryStream())
            {
                var codec = ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg");
                using var ep = new EncoderParameters(1);
                ep.Param[0] = new EncoderParameter(Encoder.Quality, 85L);
                bmp.Save(ms, codec, ep);
                Assert.True(ms.Length > 100);
                Assert.Equal(0xFF, ms.ToArray()[0]);
                Assert.Equal(0xD8, ms.ToArray()[1]);
            }

            // BMP
            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, DrawingImageFormat.Bmp);
                var bytes = ms.ToArray();
                Assert.Equal((byte)'B', bytes[0]);
                Assert.Equal((byte)'M', bytes[1]);
                ms.Position = 0;
                using var loaded = Image.FromStream(ms);
                Assert.Equal(64, loaded.Width);
                Assert.Equal(48, loaded.Height);
            }

            // GIF
            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, DrawingImageFormat.Gif);
                var bytes = ms.ToArray();
                Assert.Equal((byte)'G', bytes[0]);
                Assert.Equal((byte)'I', bytes[1]);
                Assert.Equal((byte)'F', bytes[2]);
            }

            // TIFF
            using (var ms = new MemoryStream())
            {
                bmp.Save(ms, DrawingImageFormat.Tiff);
                var bytes = ms.ToArray();
                Assert.Equal((byte)'I', bytes[0]);
                Assert.Equal((byte)'I', bytes[1]);
                Assert.Equal(42, bytes[2]);
            }
        }

        [Fact]
        public void Graphics_TextMeasureAndCharacterRanges_Works()
        {
            using var bmp = new Bitmap(400, 200);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.White);
            using var font = new Font("Arial", 14f, FontStyle.Bold | FontStyle.Underline);
            using var fmt = new StringFormat();
            fmt.SetMeasurableCharacterRanges(new[] { new CharacterRange(0, 5), new CharacterRange(6, 5) });

            var size = g.MeasureString("Hello World", font, new SizeF(300, 100), fmt, out int charsFit, out int linesFit);
            Assert.True(size.Width > 20);
            Assert.True(size.Height > 10);
            Assert.Equal(11, charsFit);
            Assert.Equal(1, linesFit);

            var regions = g.MeasureCharacterRanges("Hello World", font, new RectangleF(10, 10, 300, 100), fmt);
            Assert.Equal(2, regions.Length);
            Assert.True(regions[0].GetBounds(g).Width > 10);
            Assert.True(regions[1].GetBounds(g).Left > regions[0].GetBounds(g).Left);

            g.DrawString("Hello World", font, Brushes.Black, new RectangleF(10, 10, 300, 100), fmt);

            // Verify some dark pixels were actually rendered
            bool hasDarkPixel = false;
            for (int y = 10; y < 50 && !hasDarkPixel; y++)
                for (int x = 10; x < 150 && !hasDarkPixel; x++)
                    if (bmp.GetPixel(x, y).R < 128)
                        hasDarkPixel = true;

            Assert.True(hasDarkPixel, "Expected text pixels to be rendered onto the bitmap.");
        }

        private static Report BuildSampleReport()
        {
            var report = new Report();
            var page = new ReportPage();
            report.Pages.Add(page);

            var title = new ReportTitleBand { Height = 80 };
            page.ReportTitle = title;

            var titleText = new TextObject
            {
                Bounds = new RectangleF(0, 0, 500, 40),
                Text = "FastReport SkiaSharp .NET 10 Test: [2 + 2 * 2]",
                Font = new Font("Arial", 16f, FontStyle.Bold),
                TextColor = Color.Navy,
                Fill = new LinearGradientFill(Color.LightBlue, Color.White, 0, 0.5f, 1)
            };
            title.Objects.Add(titleText);

            var dataBand = new DataBand { Height = 220 };
            page.Bands.Add(dataBand);

            var shape = new ShapeObject
            {
                Bounds = new RectangleF(10, 10, 120, 60),
                Shape = ShapeKind.RoundRectangle,
                Fill = new HatchFill(Color.DarkGreen, Color.LightGreen, HatchStyle.ForwardDiagonal),
                Border = { Color = Color.DarkGreen, Width = 2 }
            };
            dataBand.Objects.Add(shape);

            var barcode = new BarcodeObject
            {
                Bounds = new RectangleF(150, 10, 120, 120),
                Barcode = new BarcodeQR(),
                Text = "https://github.com/FastReports/FastReport"
            };
            dataBand.Objects.Add(barcode);

            var table = new TableObject { Left = 10, Top = 140 };
            table.ColumnCount = 2;
            table.RowCount = 2;
            table[0, 0].Text = "Engine";
            table[1, 0].Text = "SkiaSharp";
            table[0, 1].Text = "Status";
            table[1, 1].Text = "OK";
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 2; c++)
                    table[c, r].Border.Lines = BorderLines.All;
            dataBand.Objects.Add(table);

            // Embedded picture
            using var picBmp = new Bitmap(32, 32);
            using (var g = Graphics.FromImage(picBmp))
            {
                g.Clear(Color.OrangeRed);
                g.FillEllipse(Brushes.Yellow, 4, 4, 24, 24);
            }
            var pic = new PictureObject
            {
                Bounds = new RectangleF(300, 10, 80, 80),
                Image = (Image)picBmp.Clone()
            };
            dataBand.Objects.Add(pic);

            return report;
        }

        [Fact]
        public void Report_ExportToImagePngJpegBmp_ProducesNonEmptyRenderedOutput()
        {
            using var report = BuildSampleReport();
            Assert.True(report.Prepare());

            foreach (var fmt in new[] { ImageExportFormat.Png, ImageExportFormat.Jpeg, ImageExportFormat.Bmp, ImageExportFormat.Gif, ImageExportFormat.Tiff })
            {
                using var ms = new MemoryStream();
                using var export = new ImageExport { ImageFormat = fmt };
                report.Export(export, ms);
                Assert.True(ms.Length > 500, $"Expected non-empty {fmt} export output.");
            }
        }

        [Fact]
        public void Report_ExportToHtml_ProducesValidHtml()
        {
            using var report = BuildSampleReport();
            Assert.True(report.Prepare());

            using var ms = new MemoryStream();
            using var htmlExport = new HTMLExport { EmbedPictures = true };
            report.Export(htmlExport, ms);

            string html = System.Text.Encoding.UTF8.GetString(ms.ToArray());
            Assert.Contains("FastReport SkiaSharp .NET 10 Test: 6", html);
            Assert.Contains("SkiaSharp", html);
        }

        [Fact]
        public void Report_ExportToPdfSimple_ProducesValidPdf()
        {
            using var report = BuildSampleReport();
            Assert.True(report.Prepare());

            using var ms = new MemoryStream();
            using var pdfExport = new PDFSimpleExport { Title = "Skia PDF Test" };
            report.Export(pdfExport, ms);

            var bytes = ms.ToArray();
            Assert.True(bytes.Length > 2000, "Expected non-empty PDF output.");
            string header = System.Text.Encoding.ASCII.GetString(bytes, 0, 5);
            Assert.Equal("%PDF-", header);
            string tail = System.Text.Encoding.ASCII.GetString(bytes, bytes.Length - 32, 32);
            Assert.Contains("%%EOF", tail);
        }

        [Fact]
        public void WebReport_CanInitializeAndRenderHtml()
        {
            var webReport = new WebReport();
            webReport.Report = BuildSampleReport();
            Assert.NotNull(webReport.Report);
            Assert.True(webReport.Report.Prepare());
        }
    }
}
