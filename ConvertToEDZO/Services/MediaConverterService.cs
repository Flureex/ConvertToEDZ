using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using ConvertToEDZO.Models;

namespace ConvertToEDZO.Services
{
    public class MediaConverterService
    {
        private static readonly string SharedToolsDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ConvertToEDZO",
            "tools");

        static MediaConverterService()
        {
            TryMigrateLocalToolsToShared();
        }

        private static void TryMigrateLocalToolsToShared()
        {
            try
            {
                string localTools = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools");
                if (!Directory.Exists(localTools)) return;
                if (!Directory.Exists(SharedToolsDir)) Directory.CreateDirectory(SharedToolsDir);
                foreach (string name in new[] { "yt-dlp.exe", "ffmpeg.exe", "ffprobe.exe" })
                {
                    string src = Path.Combine(localTools, name);
                    string dst = Path.Combine(SharedToolsDir, name);
                    if (File.Exists(src) && !File.Exists(dst)) File.Copy(src, dst, false);
                }
            }
            catch { }
        }

        public static string FindYtDlpPath() { return FindTool("yt-dlp.exe"); }
        public static string FindFfmpegPath() { return FindTool("ffmpeg.exe"); }
        public static bool AreEnginesReady() { return FindYtDlpPath() != null && FindFfmpegPath() != null; }

        private static string FindTool(string exeName)
        {
            string inShared = Path.Combine(SharedToolsDir, exeName);
            if (File.Exists(inShared)) return inShared;
            string inLocalTools = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tools", exeName);
            if (File.Exists(inLocalTools)) return inLocalTools;
            string alongside = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, exeName);
            if (File.Exists(alongside)) return alongside;
            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string dir in pathEnv.Split(';'))
            {
                if (string.IsNullOrWhiteSpace(dir)) continue;
                try { string c = Path.Combine(dir.Trim(), exeName); if (File.Exists(c)) return c; } catch { }
            }
            return null;
        }

        public async Task DownloadOrUpdateEnginesAsync(IProgress<string> status, CancellationToken ct)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            if (!Directory.Exists(SharedToolsDir)) Directory.CreateDirectory(SharedToolsDir);

            using (var wc = new WebClient())
            {
                wc.Headers.Add("User-Agent", "ConvertToEDZO/1.0");
                string ytDlpPath = Path.Combine(SharedToolsDir, "yt-dlp.exe");
                if (status != null) status.Report("yt-dlp.exe indiriliyor (GitHub)...");
                await DownloadFileAsync(wc, "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe", ytDlpPath + ".tmp", ct);
                if (File.Exists(ytDlpPath)) File.Delete(ytDlpPath);
                File.Move(ytDlpPath + ".tmp", ytDlpPath);

                if (FindFfmpegPath() == null)
                {
                    if (status != null) status.Report("ffmpeg indiriliyor (ses/video dönüştürme motoru)...");
                    string ffZip = Path.Combine(SharedToolsDir, "ffmpeg.zip");
                    await DownloadFileAsync(wc, "https://github.com/BtbN/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl.zip", ffZip, ct);
                    if (status != null) status.Report("ffmpeg ayıklanıyor...");
                    await Task.Run(() =>
                    {
                        using (var archive = ZipFile.OpenRead(ffZip))
                        {
                            foreach (var entry in archive.Entries)
                            {
                                string name = Path.GetFileName(entry.FullName);
                                if (name.Equals("ffmpeg.exe", StringComparison.OrdinalIgnoreCase) ||
                                    name.Equals("ffprobe.exe", StringComparison.OrdinalIgnoreCase))
                                {
                                    string dest = Path.Combine(SharedToolsDir, name);
                                    if (File.Exists(dest)) File.Delete(dest);
                                    entry.ExtractToFile(dest, true);
                                }
                            }
                        }
                        if (File.Exists(ffZip)) File.Delete(ffZip);
                    }, ct);
                }
            }
        }

        private static async Task DownloadFileAsync(WebClient wc, string url, string destPath, CancellationToken ct)
        {
            using (ct.Register(() => wc.CancelAsync())) await wc.DownloadFileTaskAsync(new Uri(url), destPath);
        }

        public Task FetchVideoInfoAsync(MediaTaskItem item)
        {
            return Task.Run(() =>
            {
                if (item == null || item.IsLocalFile) return;
                string ytDlp = FindYtDlpPath();
                if (ytDlp == null) { item.DurationDisplay = "Motor yok"; return; }

                item.DurationDisplay = "Süre alınıyor...";
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = ytDlp,
                        Arguments = string.Format("--no-playlist --skip-download --encoding utf-8 --print \"%(duration)s|%(title)s\" \"{0}\"", item.SourceInput),
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        StandardOutputEncoding = Encoding.UTF8
                    };
                    using (var proc = Process.Start(psi))
                    {
                        if (proc == null) return;
                        string output = proc.StandardOutput.ReadToEnd();
                        proc.WaitForExit(20000);
                        if (!string.IsNullOrWhiteSpace(output))
                        {
                            string firstLine = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0];
                            int sep = firstLine.IndexOf('|');
                            if (sep > 0)
                            {
                                string durRaw = firstLine.Substring(0, sep).Trim();
                                string title = firstLine.Substring(sep + 1).Trim();
                                if (!string.IsNullOrWhiteSpace(title) && title != "NA") item.DisplayTitle = title;
                                double durDouble;
                                if (double.TryParse(durRaw, NumberStyles.Any, CultureInfo.InvariantCulture, out durDouble) && durDouble > 0)
                                {
                                    int secs = (int)Math.Round(durDouble);
                                    string fmt = MediaTaskItem.FormatSeconds(secs);
                                    item.DurationSeconds = secs;
                                    item.DurationDisplay = "⏱ " + fmt;
                                    if (string.IsNullOrWhiteSpace(item.EndTime)) item.EndTime = fmt;
                                    return;
                                }
                            }
                        }
                    }
                    item.DurationDisplay = "Tamamı";
                }
                catch { item.DurationDisplay = "Tamamı"; }
            });
        }

        public async Task ProcessBatchAsync(IList<MediaTaskItem> items, string outputDirectory, int maxConcurrency, Action onItemUpdated, CancellationToken ct)
        {
            if (!Directory.Exists(outputDirectory)) Directory.CreateDirectory(outputDirectory);
            string ytDlp = FindYtDlpPath();
            string ffmpeg = FindFfmpegPath();

            var sem = new SemaphoreSlim(Math.Max(1, Math.Min(maxConcurrency, 5)));
            var tasks = new List<Task>();

            foreach (var item in items)
            {
                tasks.Add(Task.Run(async () =>
                {
                    await sem.WaitAsync(ct);
                    try
                    {
                        ct.ThrowIfCancellationRequested();
                        item.Status = MediaTaskStatus.Processing;
                        item.ProgressPercent = 0;
                        item.StatusText = "Başlatılıyor...";
                        if (onItemUpdated != null) onItemUpdated();

                        if (item.IsLocalFile)
                        {
                            if (ffmpeg == null) throw new InvalidOperationException("ffmpeg.exe bulunamadı.");
                            ConvertLocalFile(ffmpeg, item, outputDirectory, onItemUpdated, ct);
                        }
                        else
                        {
                            if (ytDlp == null || ffmpeg == null)
                                throw new InvalidOperationException("Motorlar eksik! Üstten 'Motorları İndir' butonuna tıklayın.");
                            DownloadAndConvertUrl(ytDlp, ffmpeg, item, outputDirectory, onItemUpdated, ct);
                        }

                        item.ProgressPercent = 100;
                        item.Status = MediaTaskStatus.Completed;
                        item.StatusText = string.Format("Tamamlandı ({0}) ✓", item.TargetFormat);
                    }
                    catch (OperationCanceledException) { item.Status = MediaTaskStatus.Failed; item.StatusText = "İptal edildi"; }
                    catch (Exception ex) { item.Status = MediaTaskStatus.Failed; item.StatusText = "Hata: " + CleanError(ex.Message); }
                    finally { sem.Release(); if (onItemUpdated != null) onItemUpdated(); }
                }, ct));
            }
            await Task.WhenAll(tasks);
        }

        private static void DownloadAndConvertUrl(string ytDlp, string ffmpeg, MediaTaskItem item, string outputDir, Action onItemUpdated, CancellationToken ct)
        {
            string ffmpegDir = Path.GetDirectoryName(ffmpeg);
            string fmt = item.TargetFormat.ToUpperInvariant();
            string argsFormat;

            if (fmt == "MP3" || fmt == "M4A" || fmt == "WAV")
                argsFormat = string.Format("-x --audio-format {0} --audio-quality 0", fmt.ToLowerInvariant());
            else if (fmt == "WEBM")
                argsFormat = "-f \"bestvideo+bestaudio/best\" --merge-output-format webm";
            else
            {
                string maxH = "";
                if (item.Quality.Contains("1080p")) maxH = "[height<=1080]";
                else if (item.Quality.Contains("720p")) maxH = "[height<=720]";
                else if (item.Quality.Contains("480p")) maxH = "[height<=480]";
                argsFormat = string.Format("-f \"bestvideo{0}[ext=mp4]+bestaudio[ext=m4a]/bestvideo{0}+bestaudio/best\" --merge-output-format mp4", maxH);
            }

            bool hasTrim = item.HasCustomRange();
            string tempDir = null;
            string downloadTargetDir = outputDir;
            string suffix = "";

            if (hasTrim)
            {
                tempDir = Path.Combine(Path.GetTempPath(), "edzo_trim_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tempDir);
                downloadTargetDir = tempDir;

                int sSec = MediaTaskItem.ParseTimeToSeconds(item.StartTime);
                int eSec = MediaTaskItem.ParseTimeToSeconds(item.EndTime);
                string startStr = MediaTaskItem.FormatSeconds(sSec);
                string endStr = eSec > sSec ? MediaTaskItem.FormatSeconds(eSec) : "son";
                suffix = "_" + startStr.Replace(':', '-') + "_" + endStr.Replace(':', '-');
            }

            string outTemplate = Path.Combine(downloadTargetDir, "%(title).100s.%(ext)s");
            string fullArgs = string.Format(
                "--no-playlist --newline --encoding utf-8 --ffmpeg-location \"{0}\" {1} -o \"{2}\" --print \"after_move:EDZ_OUT:%(filepath)s\" \"{3}\"",
                ffmpegDir, argsFormat, outTemplate, item.SourceInput);

            var psi = new ProcessStartInfo
            {
                FileName = ytDlp,
                Arguments = fullArgs,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            string lastError = "";
            string finalFile = null;
            Regex pctRegex = new Regex(@"\[download\]\s+(\d+(?:\.\d+)?)%", RegexOptions.Compiled);

            try
            {
                using (var proc = Process.Start(psi))
                {
                    if (proc == null) throw new InvalidOperationException("yt-dlp başlatılamadı.");
                    using (ct.Register(() => { try { if (!proc.HasExited) proc.Kill(); } catch { } }))
                    {
                        proc.ErrorDataReceived += (s, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) lastError = e.Data; };
                        proc.BeginErrorReadLine();

                        string line;
                        while ((line = proc.StandardOutput.ReadLine()) != null)
                        {
                            if (line.StartsWith("EDZ_OUT:"))
                            {
                                finalFile = line.Substring("EDZ_OUT:".Length).Trim();
                                if (File.Exists(finalFile)) item.DisplayTitle = Path.GetFileNameWithoutExtension(finalFile);
                            }
                            else if (line.Contains("[ExtractAudio]") || line.Contains("[Merger]") || line.Contains("[Fixup"))
                            {
                                item.StatusText = fmt + " hazırlanıyor...";
                                if (onItemUpdated != null) onItemUpdated();
                            }
                            else
                            {
                                Match m = pctRegex.Match(line);
                                if (m.Success)
                                {
                                    double pct;
                                    if (double.TryParse(m.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out pct))
                                    {
                                        item.ProgressPercent = hasTrim ? pct * 0.85 : pct;
                                        item.StatusText = string.Format("İndiriliyor %{0:0}", pct);
                                        if (onItemUpdated != null) onItemUpdated();
                                    }
                                }
                            }
                        }

                        proc.WaitForExit();
                        if (proc.ExitCode != 0)
                            throw new InvalidOperationException(string.IsNullOrWhiteSpace(lastError) ? "İndirme başarısız (kod " + proc.ExitCode + ")" : lastError);
                    }
                }

                if (hasTrim && !string.IsNullOrEmpty(finalFile) && File.Exists(finalFile))
                {
                    item.StatusText = "Aralık kesiliyor...";
                    item.ProgressPercent = 92;
                    if (onItemUpdated != null) onItemUpdated();

                    string ext = Path.GetExtension(finalFile);
                    string baseName = Path.GetFileNameWithoutExtension(finalFile);
                    string trimmedDest = Path.Combine(outputDir, baseName + suffix + ext);
                    if (File.Exists(trimmedDest))
                    {
                        int n = 1;
                        while (File.Exists(Path.Combine(outputDir, string.Format("{0}{1} ({2}){3}", baseName, suffix, n, ext)))) n++;
                        trimmedDest = Path.Combine(outputDir, string.Format("{0}{1} ({2}){3}", baseName, suffix, n, ext));
                    }

                    int sSec = MediaTaskItem.ParseTimeToSeconds(item.StartTime);
                    int eSec = MediaTaskItem.ParseTimeToSeconds(item.EndTime);
                    string ssArg = sSec > 0 ? ("-ss " + MediaTaskItem.FormatSeconds(sSec) + " ") : "";
                    string durArg = (eSec > sSec) ? (" -t " + MediaTaskItem.FormatSeconds(eSec - sSec)) : "";
                    string codecArgs = (fmt == "MP3")
                        ? "-vn -c:a libmp3lame -b:a 320k"
                        : (fmt == "MP4" ? "-c copy -movflags +faststart" : "-c copy");

                    string ffArgs = string.Format("-y {0}-i \"{1}\"{2} {3} \"{4}\"", ssArg, finalFile, durArg, codecArgs, trimmedDest);

                    var ffPsi = new ProcessStartInfo { FileName = ffmpeg, Arguments = ffArgs, UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
                    using (var ffProc = Process.Start(ffPsi))
                    {
                        if (ffProc == null) throw new InvalidOperationException("ffmpeg kesme başlatılamadı.");
                        using (ct.Register(() => { try { if (!ffProc.HasExited) ffProc.Kill(); } catch { } }))
                        {
                            ffProc.ErrorDataReceived += (s, e) => { };
                            ffProc.BeginErrorReadLine();
                            ffProc.WaitForExit();
                            if (ffProc.ExitCode != 0) throw new InvalidOperationException("ffmpeg kesme hatası (kod " + ffProc.ExitCode + ")");
                        }
                    }

                    finalFile = trimmedDest;
                }

                if (!string.IsNullOrEmpty(finalFile) && File.Exists(finalFile)) item.OutputPath = finalFile;
            }
            finally
            {
                if (!string.IsNullOrEmpty(tempDir) && Directory.Exists(tempDir))
                    try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        private static void ConvertLocalFile(string ffmpeg, MediaTaskItem item, string outputDir, Action onItemUpdated, CancellationToken ct)
        {
            string ext = item.TargetFormat.ToLowerInvariant();
            string baseName = Path.GetFileNameWithoutExtension(item.SourceInput);
            string outFile = Path.Combine(outputDir, baseName + "." + ext);
            if (File.Exists(outFile))
            {
                int i = 1;
                while (File.Exists(Path.Combine(outputDir, string.Format("{0} ({1}).{2}", baseName, i, ext)))) i++;
                outFile = Path.Combine(outputDir, string.Format("{0} ({1}).{2}", baseName, i, ext));
            }

            string ssArg = "", durArg = "";
            if (item.HasCustomRange())
            {
                int sSec = MediaTaskItem.ParseTimeToSeconds(item.StartTime);
                int eSec = MediaTaskItem.ParseTimeToSeconds(item.EndTime);
                if (sSec > 0) ssArg = "-ss " + MediaTaskItem.FormatSeconds(sSec) + " ";
                if (eSec > sSec) durArg = " -t " + MediaTaskItem.FormatSeconds(eSec - sSec);
            }

            string extra = ext == "mp3" ? "-vn -ab 320k" : (ext == "wav" || ext == "m4a" ? "-vn" : "");
            string args = string.Format("-y {0}-i \"{1}\"{2} {3} \"{4}\"", ssArg, item.SourceInput, durArg, extra, outFile);

            item.StatusText = "Dönüştürülüyor...";
            if (onItemUpdated != null) onItemUpdated();

            var psi = new ProcessStartInfo { FileName = ffmpeg, Arguments = args, UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
            using (var proc = Process.Start(psi))
            {
                if (proc == null) throw new InvalidOperationException("ffmpeg başlatılamadı.");
                using (ct.Register(() => { try { if (!proc.HasExited) proc.Kill(); } catch { } }))
                {
                    proc.ErrorDataReceived += (s, e) => { };
                    proc.BeginErrorReadLine();
                    proc.WaitForExit();
                    if (proc.ExitCode != 0) throw new InvalidOperationException("ffmpeg dönüştürme hatası.");
                }
            }
            item.OutputPath = outFile;
        }

        private static string CleanError(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "Bilinmeyen hata";
            raw = raw.Replace("ERROR:", "").Trim();
            int idx = raw.IndexOfAny(new[] { '\r', '\n' });
            if (idx > 0) raw = raw.Substring(0, idx);
            return raw.Length > 75 ? raw.Substring(0, 75) + "..." : raw;
        }
    }
}
