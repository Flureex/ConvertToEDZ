using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using Windows.Data.Pdf;
using Windows.Foundation;
using Windows.Storage.Streams;

namespace ConvertToEDZ.Services
{
    public static class PdfRenderer
    {
        private static T Wait<T>(IAsyncOperation<T> op)
        {
            while (op.Status == AsyncStatus.Started) Thread.Sleep(5);
            if (op.Status != AsyncStatus.Completed)
                throw new InvalidOperationException("PDF okunamadı: " + (op.ErrorCode != null ? op.ErrorCode.Message : "bilinmeyen hata"));
            return op.GetResults();
        }

        private static void Wait(IAsyncAction op)
        {
            while (op.Status == AsyncStatus.Started) Thread.Sleep(5);
            if (op.Status != AsyncStatus.Completed)
                throw new InvalidOperationException("PDF sayfası işlenemedi: " + (op.ErrorCode != null ? op.ErrorCode.Message : "bilinmeyen hata"));
        }

        public static List<string> RenderPagesToPng(string pdfPath, string outputDir, uint pixelWidth, CancellationToken ct)
        {
            Directory.CreateDirectory(outputDir);
            var result = new List<string>();

            byte[] pdfBytes = File.ReadAllBytes(pdfPath);
            var input = new InMemoryRandomAccessStream();
            var writer = new DataWriter(input);
            writer.WriteBytes(pdfBytes);
            Wait(writer.StoreAsync());
            Wait(writer.FlushAsync());
            writer.DetachStream();
            input.Seek(0);

            PdfDocument doc = Wait(PdfDocument.LoadFromStreamAsync(input));
            if (doc.IsPasswordProtected)
                throw new InvalidOperationException("PDF şifre korumalı.");

            uint count = doc.PageCount;
            for (uint i = 0; i < count; i++)
            {
                ct.ThrowIfCancellationRequested();
                using (PdfPage page = doc.GetPage(i))
                using (var output = new InMemoryRandomAccessStream())
                {
                    var opts = new PdfPageRenderOptions();
                    opts.DestinationWidth = pixelWidth;
                    Wait(page.RenderToStreamAsync(output, opts));

                    output.Seek(0);
                    uint size = (uint)output.Size;
                    var reader = new DataReader(output);
                    Wait(reader.LoadAsync(size));
                    byte[] png = new byte[size];
                    reader.ReadBytes(png);

                    string file = Path.Combine(outputDir, string.Format("Sayfa_{0:D3}.png", i + 1));
                    File.WriteAllBytes(file, png);
                    result.Add(file);
                }
            }

            input.Dispose();
            return result;
        }

        public static void ConvertPngToJpg(string pngPath, string jpgPath)
        {
            using (var src = new Bitmap(pngPath))
            using (var rgb = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(rgb))
                {
                    g.Clear(Color.White);
                    g.DrawImage(src, 0, 0, src.Width, src.Height);
                }

                ImageCodecInfo jpegCodec = null;
                foreach (var c in ImageCodecInfo.GetImageEncoders())
                    if (c.FormatID == ImageFormat.Jpeg.Guid) jpegCodec = c;

                using (var ep = new EncoderParameters(1))
                {
                    ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 92L);
                    rgb.Save(jpgPath, jpegCodec, ep);
                }
            }
        }
    }
}
