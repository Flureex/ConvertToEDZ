using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ConvertToEDZ.Models;

namespace ConvertToEDZ.Services
{
    public class ConversionProgressReport
    {
        public int Current { get; set; }
        public int Total { get; set; }
        public FileItem Item { get; set; }
    }

    public class DocumentConverterService
    {
        private const uint RenderWidth = 2000;

        private static bool IsPagesTarget(string targetFormat)
        {
            return targetFormat.IndexOf("(Sayfalar)", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static string GetCleanExtension(string targetFormat)
        {
            if (targetFormat.StartsWith("PNG", StringComparison.OrdinalIgnoreCase)) return "png";
            if (targetFormat.StartsWith("JPG", StringComparison.OrdinalIgnoreCase)) return "jpg";
            return targetFormat.Trim().ToLowerInvariant();
        }

        public static string ResolveOutputPath(string outputDirectory, string sourceFilePath, string targetFormat, bool overwrite)
        {
            string baseName = Path.GetFileNameWithoutExtension(sourceFilePath);

            if (IsPagesTarget(targetFormat))
            {
                string extTag = GetCleanExtension(targetFormat).ToUpperInvariant();
                string folderName = string.Format("{0}_{1}_Sayfalar", baseName, extTag);
                string folderPath = Path.Combine(outputDirectory, folderName);
                if (!overwrite && Directory.Exists(folderPath))
                {
                    int counter = 1;
                    while (Directory.Exists(Path.Combine(outputDirectory, string.Format("{0} ({1})", folderName, counter))))
                        counter++;
                    folderPath = Path.Combine(outputDirectory, string.Format("{0} ({1})", folderName, counter));
                }
                return folderPath;
            }

            string ext = GetCleanExtension(targetFormat);
            string candidate = Path.Combine(outputDirectory, string.Format("{0}.{1}", baseName, ext));

            if (string.Equals(Path.GetFullPath(candidate), Path.GetFullPath(sourceFilePath), StringComparison.OrdinalIgnoreCase))
                overwrite = false;

            if (!overwrite && File.Exists(candidate))
            {
                int counter = 1;
                while (File.Exists(Path.Combine(outputDirectory, string.Format("{0} ({1}).{2}", baseName, counter, ext))))
                    counter++;
                candidate = Path.Combine(outputDirectory, string.Format("{0} ({1}).{2}", baseName, counter, ext));
            }
            return candidate;
        }

        private static string CreateCleanTempInputCopy(string sourceFilePath)
        {
            string ext = Path.GetExtension(sourceFilePath);
            if (string.IsNullOrEmpty(ext)) ext = ".tmp";
            string tempFile = Path.Combine(Path.GetTempPath(), "edz_in_" + Guid.NewGuid().ToString("N") + ext);

            using (var src = new FileStream(sourceFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var dst = new FileStream(tempFile, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                src.CopyTo(dst);
            }
            return tempFile;
        }

        private static string NewTempPath(string ext)
        {
            return Path.Combine(Path.GetTempPath(), "edz_out_" + Guid.NewGuid().ToString("N") + "." + ext);
        }

        private static string NewTempDir(string tag)
        {
            string dir = Path.Combine(Path.GetTempPath(), "edz_" + tag + "_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void SafeDeleteFile(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try { File.Delete(path); } catch { }
            }
        }

        private static void SafeDeleteDirectory(string path)
        {
            if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
            {
                try { Directory.Delete(path, true); } catch { }
            }
        }

        private static void CopyFolderFiles(string fromDir, string toDir)
        {
            Directory.CreateDirectory(toDir);
            foreach (var file in Directory.GetFiles(fromDir, "*.*", SearchOption.AllDirectories))
                File.Copy(file, Path.Combine(toDir, Path.GetFileName(file)), true);
        }

        private class OfficeSession
        {
            public dynamic Ppt;
            public bool PptCreatedByUs;
            public dynamic Word;
            public dynamic Excel;
        }

        public Task ConvertBatchAsync(
            IList<FileItem> items,
            string outputDirectory,
            bool overwrite,
            IProgress<ConversionProgressReport> progress,
            CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                if (!Directory.Exists(outputDirectory))
                    Directory.CreateDirectory(outputDirectory);

                var office = new OfficeSession();
                int total = items.Count;
                int current = 0;

                try
                {
                    foreach (var item in items)
                    {
                        if (cancellationToken.IsCancellationRequested) break;

                        current++;
                        item.Status = ConversionStatus.Converting;
                        item.StatusText = "Dönüştürülüyor...";
                        if (progress != null)
                            progress.Report(new ConversionProgressReport { Current = current, Total = total, Item = item });

                        try
                        {
                            if (!File.Exists(item.FilePath))
                                throw new FileNotFoundException("Kaynak dosya bulunamadı.", item.FilePath);

                            string targetFormat = item.TargetExtension;
                            string outputPath = ResolveOutputPath(outputDirectory, item.FilePath, targetFormat, overwrite);

                            if (overwrite && File.Exists(outputPath))
                                SafeDeleteFile(outputPath);

                            switch (item.Category)
                            {
                                case FileCategory.Presentation:
                                    ConvertPresentation(office, item.FilePath, outputPath, targetFormat, cancellationToken);
                                    break;
                                case FileCategory.Document:
                                    ConvertDocument(office, item.FilePath, outputPath, targetFormat);
                                    break;
                                case FileCategory.Spreadsheet:
                                    ConvertSpreadsheet(office, item.FilePath, outputPath, targetFormat);
                                    break;
                                case FileCategory.Image:
                                    ConvertImage(item.FilePath, outputPath, targetFormat);
                                    break;
                                case FileCategory.Pdf:
                                    ConvertPdf(office, item.FilePath, outputPath, targetFormat, cancellationToken);
                                    break;
                                default:
                                    throw new NotSupportedException("Desteklenmeyen dosya türü: " + item.SourceExtension);
                            }

                            item.OutputPath = outputPath;
                            item.Status = ConversionStatus.Completed;
                            item.StatusText = string.Format("Tamamlandı ({0}) ✓", targetFormat);
                        }
                        catch (OperationCanceledException)
                        {
                            item.Status = ConversionStatus.Failed;
                            item.StatusText = "İptal edildi";
                        }
                        catch (Exception ex)
                        {
                            item.Status = ConversionStatus.Failed;
                            item.StatusText = "Hata: " + CleanErrorMessage(ex.Message);
                        }

                        if (progress != null)
                            progress.Report(new ConversionProgressReport { Current = current, Total = total, Item = item });
                    }
                }
                finally
                {
                    if (office.Ppt != null)
                    {
                        try
                        {
                            if (office.PptCreatedByUs && office.Ppt.Presentations.Count == 0)
                                office.Ppt.Quit();
                        }
                        catch { }
                        ReleaseCom(office.Ppt);
                    }
                    if (office.Word != null)
                    {
                        try { office.Word.Quit(false); } catch { }
                        ReleaseCom(office.Word);
                    }
                    if (office.Excel != null)
                    {
                        try { office.Excel.Quit(); } catch { }
                        ReleaseCom(office.Excel);
                    }
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                }
            }, cancellationToken);
        }

        private static dynamic EnsurePowerPoint(OfficeSession s)
        {
            if (s.Ppt != null) return s.Ppt;
            Type t = Type.GetTypeFromProgID("PowerPoint.Application");
            if (t == null) return null;
            s.Ppt = Activator.CreateInstance(t);
            try { s.PptCreatedByUs = s.Ppt.Presentations.Count == 0; } catch { }
            try { s.Ppt.DisplayAlerts = 1; } catch { }
            return s.Ppt;
        }

        private static dynamic EnsureWord(OfficeSession s)
        {
            if (s.Word != null) return s.Word;
            Type t = Type.GetTypeFromProgID("Word.Application");
            if (t == null) return null;
            s.Word = Activator.CreateInstance(t);
            try { s.Word.Visible = false; s.Word.DisplayAlerts = 0; } catch { }
            return s.Word;
        }

        private static dynamic EnsureExcel(OfficeSession s)
        {
            if (s.Excel != null) return s.Excel;
            Type t = Type.GetTypeFromProgID("Excel.Application");
            if (t == null) return null;
            s.Excel = Activator.CreateInstance(t);
            try { s.Excel.Visible = false; s.Excel.DisplayAlerts = false; } catch { }
            return s.Excel;
        }

        private static void ShowPowerPointMinimized(dynamic ppt)
        {
            try { ppt.Visible = -1; ppt.WindowState = 2; } catch { }
        }

        private void ConvertPdf(OfficeSession office, string inputPath, string outputPath, string targetFormat, CancellationToken ct)
        {
            string upper = targetFormat.ToUpperInvariant();

            if (IsPagesTarget(targetFormat))
            {
                bool jpg = upper.StartsWith("JPG");
                string tempDir = NewTempDir("pdfpages");
                try
                {
                    var pngs = PdfRenderer.RenderPagesToPng(inputPath, tempDir, RenderWidth, ct);
                    Directory.CreateDirectory(outputPath);
                    foreach (var png in pngs)
                    {
                        ct.ThrowIfCancellationRequested();
                        string name = Path.GetFileNameWithoutExtension(png);
                        if (jpg) PdfRenderer.ConvertPngToJpg(png, Path.Combine(outputPath, name + ".jpg"));
                        else File.Copy(png, Path.Combine(outputPath, name + ".png"), true);
                    }
                }
                finally { SafeDeleteDirectory(tempDir); }
                return;
            }

            if (upper == "PPTX")
            {
                ConvertPdfToPptx(office, inputPath, outputPath, ct);
                return;
            }

            dynamic word = EnsureWord(office);
            if (word == null)
            {
                if (TryConvertWithLibreOffice(inputPath, outputPath, targetFormat, "--infilter=\"writer_pdf_import\""))
                    return;
                throw new InvalidOperationException("PDF ➔ Word için Microsoft Word gerekli.");
            }

            string tempInput = CreateCleanTempInputCopy(inputPath);
            string tempOut = NewTempPath(GetCleanExtension(targetFormat));
            dynamic docs = null, doc = null;
            try
            {
                docs = word.Documents;
                doc = docs.Open(tempInput, false, false, false, Type.Missing, Type.Missing, false,
                                Type.Missing, Type.Missing, Type.Missing, Type.Missing, false);

                int wdFormat = 16;
                if (upper == "DOC") wdFormat = 0;
                else if (upper == "RTF") wdFormat = 6;
                else if (upper == "TXT") wdFormat = 7;
                else if (upper == "HTML") wdFormat = 10;

                doc.SaveAs2(tempOut, wdFormat);
                try { doc.Close(false); } catch { }
                ReleaseCom(doc);
                doc = null;
                File.Copy(tempOut, outputPath, true);
            }
            finally
            {
                if (doc != null) { try { doc.Close(false); } catch { } ReleaseCom(doc); }
                ReleaseCom(docs);
                SafeDeleteFile(tempInput);
                SafeDeleteFile(tempOut);
            }
        }

        private void ConvertPdfToPptx(OfficeSession office, string inputPath, string outputPath, CancellationToken ct)
        {
            dynamic ppt = EnsurePowerPoint(office);
            if (ppt == null) throw new InvalidOperationException("PDF ➔ PPTX için Microsoft PowerPoint gerekli.");

            string tempDir = NewTempDir("pdf2ppt");
            string tempOut = NewTempPath("pptx");
            try
            {
                var pngs = PdfRenderer.RenderPagesToPng(inputPath, tempDir, RenderWidth, ct);
                if (pngs.Count == 0) throw new InvalidOperationException("PDF içinde sayfa bulunamadı.");

                try { BuildPresentationFromImages(ppt, pngs, tempOut, 0, ct); }
                catch (OperationCanceledException) { throw; }
                catch
                {
                    ShowPowerPointMinimized(ppt);
                    BuildPresentationFromImages(ppt, pngs, tempOut, -1, ct);
                }

                File.Copy(tempOut, outputPath, true);
            }
            finally
            {
                SafeDeleteDirectory(tempDir);
                SafeDeleteFile(tempOut);
            }
        }

        private static void BuildPresentationFromImages(dynamic ppt, List<string> pngs, string savePath, int withWindow, CancellationToken ct)
        {
            float imgW, imgH;
            using (var first = Image.FromFile(pngs[0])) { imgW = first.Width; imgH = first.Height; }

            float slideW, slideH;
            if (imgW >= imgH) { slideW = 960f; slideH = 960f * imgH / imgW; }
            else { slideH = 960f; slideW = 960f * imgW / imgH; }

            dynamic pres = null;
            try
            {
                pres = ppt.Presentations.Add(withWindow);
                pres.PageSetup.SlideWidth = slideW;
                pres.PageSetup.SlideHeight = slideH;

                for (int i = 0; i < pngs.Count; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    dynamic slide = pres.Slides.Add(i + 1, 12);
                    float w, h;
                    using (var img = Image.FromFile(pngs[i])) { w = img.Width; h = img.Height; }
                    float scale = Math.Min(slideW / w, slideH / h);
                    float dw = w * scale, dh = h * scale;
                    dynamic shape = slide.Shapes.AddPicture(pngs[i], 0, -1, (slideW - dw) / 2f, (slideH - dh) / 2f, dw, dh);
                    ReleaseCom(shape);
                    ReleaseCom(slide);
                }

                pres.SaveAs(savePath, 24);
            }
            finally
            {
                if (pres != null) { try { pres.Close(); } catch { } ReleaseCom(pres); }
            }
        }

        private void ConvertPresentation(OfficeSession office, string inputPath, string outputPath, string targetFormat, CancellationToken ct)
        {
            dynamic ppt = EnsurePowerPoint(office);
            if (ppt == null)
            {
                if (TryConvertWithLibreOffice(inputPath, outputPath, targetFormat, null)) return;
                throw new InvalidOperationException("Bilgisayarda Microsoft PowerPoint veya LibreOffice bulunamadı.");
            }

            string tempInput = CreateCleanTempInputCopy(inputPath);
            try
            {
                try { ExportPresentationCore(ppt, tempInput, outputPath, targetFormat, 0, ct); }
                catch (OperationCanceledException) { throw; }
                catch
                {
                    ShowPowerPointMinimized(ppt);
                    ExportPresentationCore(ppt, tempInput, outputPath, targetFormat, -1, ct);
                }
            }
            finally { SafeDeleteFile(tempInput); }
        }

        private void ExportPresentationCore(dynamic ppt, string cleanInputPath, string finalOutputPath, string targetFormat, int withWindow, CancellationToken ct)
        {
            dynamic presentations = null, pres = null;
            try
            {
                presentations = ppt.Presentations;
                pres = presentations.Open(cleanInputPath, -1, 0, withWindow);
                string upper = targetFormat.ToUpperInvariant();

                if (IsPagesTarget(targetFormat))
                {
                    string slideExt = upper.StartsWith("PNG") ? "PNG" : "JPG";
                    string tempSlideDir = NewTempDir("slides");
                    try
                    {
                        dynamic slides = pres.Slides;
                        int count = slides.Count;
                        for (int i = 1; i <= count; i++)
                        {
                            ct.ThrowIfCancellationRequested();
                            dynamic slide = slides[i];
                            slide.Export(Path.Combine(tempSlideDir, string.Format("Sayfa_{0:D3}.{1}", i, slideExt.ToLowerInvariant())), slideExt);
                            ReleaseCom(slide);
                        }
                        ReleaseCom(slides);
                        CopyFolderFiles(tempSlideDir, finalOutputPath);
                    }
                    finally { SafeDeleteDirectory(tempSlideDir); }
                    return;
                }

                string tempOut = NewTempPath(GetCleanExtension(targetFormat));
                try
                {
                    int fmt = 32;
                    if (upper == "PPTX") fmt = 24;
                    else if (upper == "PPT") fmt = 1;
                    else if (upper == "PPSX") fmt = 28;
                    else if (upper == "MP4") fmt = 39;

                    if (fmt == 32)
                    {
                        try { pres.ExportAsFixedFormat(tempOut, 2, 2); }
                        catch { pres.SaveAs(tempOut, 32); }
                    }
                    else pres.SaveAs(tempOut, fmt);

                    if (fmt == 39)
                    {
                        while (true)
                        {
                            ct.ThrowIfCancellationRequested();
                            int status = 0;
                            try { status = (int)pres.CreateVideoStatus; } catch { break; }
                            if (status != 1 && status != 2) break;
                            Thread.Sleep(500);
                        }
                    }

                    if (!File.Exists(tempOut)) throw new IOException("Dönüştürülen dosya oluşturulamadı.");
                    File.Copy(tempOut, finalOutputPath, true);
                }
                finally { SafeDeleteFile(tempOut); }
            }
            finally
            {
                if (pres != null) { try { pres.Close(); } catch { } ReleaseCom(pres); }
                ReleaseCom(presentations);
            }
        }

        private void ConvertDocument(OfficeSession office, string inputPath, string outputPath, string targetFormat)
        {
            dynamic word = EnsureWord(office);
            if (word == null)
            {
                if (TryConvertWithLibreOffice(inputPath, outputPath, targetFormat, null)) return;
                throw new InvalidOperationException("Bilgisayarda Microsoft Word veya LibreOffice bulunamadı.");
            }

            string tempInput = CreateCleanTempInputCopy(inputPath);
            string tempOut = NewTempPath(GetCleanExtension(targetFormat));
            dynamic docs = null, doc = null;
            try
            {
                docs = word.Documents;
                doc = docs.Open(tempInput, false, true, false, Type.Missing, Type.Missing, false,
                                Type.Missing, Type.Missing, Type.Missing, Type.Missing, false);

                string upper = targetFormat.ToUpperInvariant();
                if (upper == "PDF") doc.ExportAsFixedFormat(tempOut, 17);
                else
                {
                    int fmt = 16;
                    if (upper == "DOC") fmt = 0;
                    else if (upper == "RTF") fmt = 6;
                    else if (upper == "TXT") fmt = 7;
                    else if (upper == "HTML") fmt = 10;
                    doc.SaveAs2(tempOut, fmt);
                }

                try { doc.Close(false); } catch { }
                ReleaseCom(doc);
                doc = null;
                File.Copy(tempOut, outputPath, true);
            }
            finally
            {
                if (doc != null) { try { doc.Close(false); } catch { } ReleaseCom(doc); }
                ReleaseCom(docs);
                SafeDeleteFile(tempInput);
                SafeDeleteFile(tempOut);
            }
        }

        private void ConvertSpreadsheet(OfficeSession office, string inputPath, string outputPath, string targetFormat)
        {
            dynamic excel = EnsureExcel(office);
            if (excel == null)
            {
                if (TryConvertWithLibreOffice(inputPath, outputPath, targetFormat, null)) return;
                throw new InvalidOperationException("Bilgisayarda Microsoft Excel veya LibreOffice bulunamadı.");
            }

            string tempInput = CreateCleanTempInputCopy(inputPath);
            string tempOut = NewTempPath(GetCleanExtension(targetFormat));
            dynamic workbooks = null, wb = null;
            try
            {
                workbooks = excel.Workbooks;
                wb = workbooks.Open(tempInput, 0, true);

                string upper = targetFormat.ToUpperInvariant();
                if (upper == "PDF") wb.ExportAsFixedFormat(0, tempOut);
                else
                {
                    int fmt = 51;
                    if (upper == "XLS") fmt = 56;
                    else if (upper == "CSV") fmt = 62;
                    else if (upper == "HTML") fmt = 44;
                    wb.SaveAs(tempOut, fmt);
                }

                try { wb.Close(false); } catch { }
                ReleaseCom(wb);
                wb = null;
                File.Copy(tempOut, outputPath, true);
            }
            finally
            {
                if (wb != null) { try { wb.Close(false); } catch { } ReleaseCom(wb); }
                ReleaseCom(workbooks);
                SafeDeleteFile(tempInput);
                SafeDeleteFile(tempOut);
            }
        }

        private void ConvertImage(string inputPath, string outputPath, string targetFormat)
        {
            string upper = targetFormat.ToUpperInvariant();
            using (var bitmap = new Bitmap(inputPath))
            {
                if (upper == "PDF") { SaveBitmapAsPdf(bitmap, outputPath); return; }

                if (upper == "JPG" || upper == "JPEG")
                {
                    using (var rgb = new Bitmap(bitmap.Width, bitmap.Height, PixelFormat.Format24bppRgb))
                    {
                        using (var g = Graphics.FromImage(rgb)) { g.Clear(Color.White); g.DrawImage(bitmap, 0, 0, bitmap.Width, bitmap.Height); }
                        rgb.Save(outputPath, ImageFormat.Jpeg);
                    }
                }
                else if (upper == "BMP") bitmap.Save(outputPath, ImageFormat.Bmp);
                else bitmap.Save(outputPath, ImageFormat.Png);
            }
        }

        private static void SaveBitmapAsPdf(Bitmap bitmap, string outputPath)
        {
            byte[] jpgBytes;
            using (var jpgStream = new MemoryStream())
            {
                using (var rgb = new Bitmap(bitmap.Width, bitmap.Height, PixelFormat.Format24bppRgb))
                {
                    using (var g = Graphics.FromImage(rgb)) { g.Clear(Color.White); g.DrawImage(bitmap, 0, 0, bitmap.Width, bitmap.Height); }
                    rgb.Save(jpgStream, ImageFormat.Jpeg);
                }
                jpgBytes = jpgStream.ToArray();
            }

            int width = bitmap.Width, height = bitmap.Height;
            double pageWidth = width * 72.0 / Math.Max(bitmap.HorizontalResolution, 72.0f);
            double pageHeight = height * 72.0 / Math.Max(bitmap.VerticalResolution, 72.0f);
            if (pageWidth < 100) { pageWidth = width; pageHeight = height; }

            string wStr = pageWidth.ToString("0.##", CultureInfo.InvariantCulture);
            string hStr = pageHeight.ToString("0.##", CultureInfo.InvariantCulture);

            using (var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write))
            {
                var offsets = new List<long>();
                Action<string> w = delegate(string text) { byte[] b = Encoding.ASCII.GetBytes(text); fs.Write(b, 0, b.Length); };
                w("%PDF-1.4\n");
                offsets.Add(fs.Position); w("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
                offsets.Add(fs.Position); w("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");
                offsets.Add(fs.Position); w(string.Format("3 0 obj\n<< /Type /Page /Parent 2 0 R /Resources << /XObject << /Im0 4 0 R >> >> /MediaBox [0 0 {0} {1}] /Contents 5 0 R >>\nendobj\n", wStr, hStr));
                offsets.Add(fs.Position); w(string.Format("4 0 obj\n<< /Type /XObject /Subtype /Image /Width {0} /Height {1} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {2} >>\nstream\n", width, height, jpgBytes.Length));
                fs.Write(jpgBytes, 0, jpgBytes.Length);
                w("\nendstream\nendobj\n");

                string content = string.Format("q\n{0} 0 0 {1} 0 0 cm\n/Im0 Do\nQ\n", wStr, hStr);
                offsets.Add(fs.Position); w(string.Format("5 0 obj\n<< /Length {0} >>\nstream\n{1}endstream\nendobj\n", Encoding.ASCII.GetByteCount(content), content));

                long xrefPos = fs.Position;
                w(string.Format("xref\n0 {0}\n0000000000 65535 f \n", offsets.Count + 1));
                foreach (long offset in offsets) w(string.Format("{0:D10} 00000 n \n", offset));
                w(string.Format("trailer\n<< /Size {0} /Root 1 0 R >>\nstartxref\n{1}\n%%EOF\n", offsets.Count + 1, xrefPos));
            }
        }

        private static bool TryConvertWithLibreOffice(string inputPath, string outputPath, string targetFormat, string extraArgs)
        {
            string soffice = FindLibreOfficePath();
            if (soffice == null) return false;
            string outDir = NewTempDir("lo");
            try
            {
                string cleanExt = GetCleanExtension(targetFormat);
                var psi = new ProcessStartInfo
                {
                    FileName = soffice,
                    Arguments = string.Format("--headless {0} --convert-to {1} --outdir \"{2}\" \"{3}\"", extraArgs ?? "", cleanExt, outDir, inputPath),
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                using (var proc = Process.Start(psi)) { if (proc == null) return false; proc.WaitForExit(180000); }
                string produced = Path.Combine(outDir, Path.GetFileNameWithoutExtension(inputPath) + "." + cleanExt);
                if (!File.Exists(produced)) return false;
                File.Copy(produced, outputPath, true);
                return true;
            }
            finally { SafeDeleteDirectory(outDir); }
        }

        private static string FindLibreOfficePath()
        {
            string[] candidates = { @"C:\Program Files\LibreOffice\program\soffice.exe", @"C:\Program Files (x86)\LibreOffice\program\soffice.exe" };
            foreach (var c in candidates) if (File.Exists(c)) return c;
            return null;
        }

        private static void ReleaseCom(object comObj)
        {
            if (comObj != null && Marshal.IsComObject(comObj)) { try { Marshal.FinalReleaseComObject(comObj); } catch { } }
        }

        private static string CleanErrorMessage(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "Bilinmeyen hata";
            int idx = raw.IndexOfAny(new[] { '\r', '\n' });
            if (idx > 0) raw = raw.Substring(0, idx);
            return raw.Length > 85 ? raw.Substring(0, 85) + "..." : raw;
        }
    }
}
