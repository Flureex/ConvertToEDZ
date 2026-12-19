using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;

namespace ConvertToEDZ.Models
{
    public enum FileCategory
    {
        Presentation,
        Document,
        Spreadsheet,
        Image,
        Pdf,
        Unknown
    }

    public enum ConversionStatus
    {
        Pending,
        Converting,
        Completed,
        Failed
    }

    public class FileItem : INotifyPropertyChanged
    {
        public const string PngPages = "PNG (Sayfalar)";
        public const string JpgPages = "JPG (Sayfalar)";

        private string _targetExtension = "PDF";
        private ConversionStatus _status = ConversionStatus.Pending;
        private string _statusText = "Hazır";
        private string _outputPath;
        private int _index;

        public string FilePath { get; private set; }
        public string FileName { get; private set; }
        public string SourceExtension { get; private set; }
        public FileCategory Category { get; private set; }
        public long FileSizeBytes { get; private set; }
        public string FileSizeFormatted { get; private set; }
        public List<string> AvailableTargetFormats { get; private set; }

        public int Index
        {
            get { return _index; }
            set { _index = value; OnPropertyChanged(); }
        }

        public string TargetExtension
        {
            get { return _targetExtension; }
            set
            {
                if (_targetExtension != value && !string.IsNullOrWhiteSpace(value))
                {
                    _targetExtension = value;
                    OnPropertyChanged();
                    if (Status == ConversionStatus.Completed || Status == ConversionStatus.Failed)
                    {
                        Status = ConversionStatus.Pending;
                        StatusText = "Hazır";
                    }
                }
            }
        }

        public ConversionStatus Status
        {
            get { return _status; }
            set
            {
                _status = value;
                OnPropertyChanged();
                OnPropertyChanged("StatusBgColor");
                OnPropertyChanged("StatusFgColor");
                OnPropertyChanged("CanOpenOutput");
            }
        }

        public string StatusText
        {
            get { return _statusText; }
            set { _statusText = value; OnPropertyChanged(); }
        }

        public string OutputPath
        {
            get { return _outputPath; }
            set { _outputPath = value; OnPropertyChanged(); OnPropertyChanged("CanOpenOutput"); }
        }

        public bool CanOpenOutput
        {
            get
            {
                return Status == ConversionStatus.Completed && !string.IsNullOrEmpty(OutputPath) &&
                       (File.Exists(OutputPath) || Directory.Exists(OutputPath));
            }
        }

        public string BadgeBgColor
        {
            get
            {
                switch (Category)
                {
                    case FileCategory.Presentation: return "#D24726";
                    case FileCategory.Document: return "#2B579A";
                    case FileCategory.Spreadsheet: return "#217346";
                    case FileCategory.Image: return "#7C3AED";
                    case FileCategory.Pdf: return "#B91C1C";
                    default: return "#475569";
                }
            }
        }

        public string StatusBgColor
        {
            get
            {
                switch (Status)
                {
                    case ConversionStatus.Converting: return "#1E3A8A";
                    case ConversionStatus.Completed: return "#064E3B";
                    case ConversionStatus.Failed: return "#7F1D1D";
                    default: return "#1E293B";
                }
            }
        }

        public string StatusFgColor
        {
            get
            {
                switch (Status)
                {
                    case ConversionStatus.Converting: return "#60A5FA";
                    case ConversionStatus.Completed: return "#34D399";
                    case ConversionStatus.Failed: return "#F87171";
                    default: return "#94A3B8";
                }
            }
        }

        public FileItem(string filePath, int index)
        {
            FilePath = filePath;
            FileName = Path.GetFileName(filePath);
            SourceExtension = Path.GetExtension(filePath).TrimStart('.').ToUpperInvariant();
            _index = index;

            var info = new FileInfo(filePath);
            FileSizeBytes = info.Exists ? info.Length : 0;
            FileSizeFormatted = FormatBytes(FileSizeBytes);

            Category = GetCategory(SourceExtension);
            AvailableTargetFormats = GetSupportedTargets(Category);
            _targetExtension = AvailableTargetFormats[0];
        }

        public static FileCategory GetCategory(string ext)
        {
            string u = (ext ?? "").ToUpperInvariant();
            if (u == "PPTX" || u == "PPT" || u == "PPSX" || u == "PPS" || u == "ODP" || u == "POTX")
                return FileCategory.Presentation;
            if (u == "DOCX" || u == "DOC" || u == "RTF" || u == "TXT" || u == "ODT" || u == "HTML" || u == "HTM")
                return FileCategory.Document;
            if (u == "XLSX" || u == "XLS" || u == "XLSM" || u == "CSV" || u == "ODS")
                return FileCategory.Spreadsheet;
            if (u == "PNG" || u == "JPG" || u == "JPEG" || u == "BMP" || u == "GIF" || u == "TIFF" || u == "TIF")
                return FileCategory.Image;
            if (u == "PDF")
                return FileCategory.Pdf;
            return FileCategory.Unknown;
        }

        public static bool IsSupportedFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath)) return false;
            string ext = Path.GetExtension(filePath).TrimStart('.');
            if (string.IsNullOrEmpty(ext)) return false;
            string name = Path.GetFileName(filePath);
            if (name != null && name.StartsWith("~$")) return false;
            return GetCategory(ext) != FileCategory.Unknown;
        }

        public static List<string> GetSupportedTargets(FileCategory category)
        {
            switch (category)
            {
                case FileCategory.Presentation:
                    return new List<string> { "PDF", "PPTX", "PPT", "PPSX", PngPages, JpgPages, "MP4" };
                case FileCategory.Document:
                    return new List<string> { "PDF", "DOCX", "DOC", "RTF", "TXT", "HTML" };
                case FileCategory.Spreadsheet:
                    return new List<string> { "PDF", "XLSX", "XLS", "CSV", "HTML" };
                case FileCategory.Image:
                    return new List<string> { "PDF", "PNG", "JPG", "BMP" };
                case FileCategory.Pdf:
                    return new List<string> { "DOCX", "PPTX", PngPages, JpgPages, "DOC", "RTF", "TXT", "HTML" };
                default:
                    return new List<string> { "PDF" };
            }
        }

        public static string FormatBytes(long bytes)
        {
            string[] suffixes = { "B", "KB", "MB", "GB" };
            int counter = 0;
            decimal number = bytes;
            while (Math.Round(number / 1024) >= 1 && counter < suffixes.Length - 1)
            {
                number /= 1024;
                counter++;
            }
            return string.Format("{0:n1} {1}", number, suffixes[counter]);
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            var handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(name));
        }
    }
}
