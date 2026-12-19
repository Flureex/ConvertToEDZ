using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;

namespace ConvertToEDZO.Models
{
    public enum MediaTaskStatus
    {
        Pending,
        Processing,
        Completed,
        Failed
    }

    public class MediaTaskItem : INotifyPropertyChanged
    {
        private int _index;
        private string _displayTitle;
        private string _targetFormat = "MP3";
        private string _quality = "En İyi (Best)";
        private string _durationDisplay = "—";
        private int _durationSeconds = 0;
        private string _startTime = "00:00";
        private string _endTime = "";
        private double _progressPercent;
        private MediaTaskStatus _status = MediaTaskStatus.Pending;
        private string _statusText = "Hazır";
        private string _outputPath;

        public string SourceInput { get; private set; }
        public bool IsLocalFile { get; private set; }
        public string PlatformTag { get; private set; }
        public List<string> AvailableFormats { get; private set; }
        public List<string> AvailableQualities { get; private set; }

        public int Index { get { return _index; } set { _index = value; OnPropertyChanged(); } }
        public string DisplayTitle { get { return _displayTitle; } set { _displayTitle = value; OnPropertyChanged(); } }

        public string TargetFormat
        {
            get { return _targetFormat; }
            set
            {
                if (_targetFormat != value && !string.IsNullOrWhiteSpace(value))
                {
                    _targetFormat = value;
                    OnPropertyChanged();
                    if (Status == MediaTaskStatus.Completed || Status == MediaTaskStatus.Failed)
                    {
                        Status = MediaTaskStatus.Pending;
                        StatusText = "Hazır";
                        ProgressPercent = 0;
                    }
                }
            }
        }

        public string Quality { get { return _quality; } set { _quality = value; OnPropertyChanged(); } }
        public string DurationDisplay { get { return _durationDisplay; } set { _durationDisplay = value; OnPropertyChanged(); } }
        public int DurationSeconds { get { return _durationSeconds; } set { _durationSeconds = value; OnPropertyChanged(); } }
        public string StartTime { get { return _startTime; } set { _startTime = value; OnPropertyChanged(); } }
        public string EndTime { get { return _endTime; } set { _endTime = value; OnPropertyChanged(); } }
        public double ProgressPercent { get { return _progressPercent; } set { _progressPercent = value; OnPropertyChanged(); } }

        public MediaTaskStatus Status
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

        public string StatusText { get { return _statusText; } set { _statusText = value; OnPropertyChanged(); } }
        public string OutputPath { get { return _outputPath; } set { _outputPath = value; OnPropertyChanged(); OnPropertyChanged("CanOpenOutput"); } }
        public bool CanOpenOutput { get { return Status == MediaTaskStatus.Completed && !string.IsNullOrEmpty(OutputPath) && File.Exists(OutputPath); } }

        public string BadgeBgColor
        {
            get
            {
                if (IsLocalFile) return "#475569";
                switch (PlatformTag)
                {
                    case "YOUTUBE": return "#DC2626";
                    case "INSTAGRAM": return "#C026D3";
                    case "TIKTOK": return "#0EA5E9";
                    case "X / TW": return "#334155";
                    default: return "#4F46E5";
                }
            }
        }

        public string StatusBgColor
        {
            get
            {
                switch (Status)
                {
                    case MediaTaskStatus.Processing: return "#1E3A8A";
                    case MediaTaskStatus.Completed: return "#064E3B";
                    case MediaTaskStatus.Failed: return "#7F1D1D";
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
                    case MediaTaskStatus.Processing: return "#60A5FA";
                    case MediaTaskStatus.Completed: return "#34D399";
                    case MediaTaskStatus.Failed: return "#F87171";
                    default: return "#94A3B8";
                }
            }
        }

        public MediaTaskItem(string source, int index)
        {
            SourceInput = source.Trim();
            _index = index;
            IsLocalFile = File.Exists(SourceInput);
            PlatformTag = DetectPlatform(SourceInput, IsLocalFile);
            _displayTitle = IsLocalFile ? Path.GetFileName(SourceInput) : SourceInput;
            AvailableFormats = new List<string> { "MP3", "MP4", "M4A", "WAV", "WEBM" };
            AvailableQualities = new List<string> { "En İyi (Best)", "1080p HD", "720p HD", "480p" };
        }

        public bool HasCustomRange()
        {
            string s = (_startTime ?? "").Trim();
            string e = (_endTime ?? "").Trim();
            if (string.IsNullOrEmpty(s) && string.IsNullOrEmpty(e)) return false;
            int sSec = ParseTimeToSeconds(s);
            int eSec = ParseTimeToSeconds(e);
            if (sSec > 0) return true;
            if (eSec > 0 && (_durationSeconds <= 0 || eSec < _durationSeconds)) return true;
            return false;
        }

        public static int ParseTimeToSeconds(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            string[] parts = text.Trim().Split(':');
            try
            {
                if (parts.Length == 1) return int.Parse(parts[0]);
                if (parts.Length == 2) return int.Parse(parts[0]) * 60 + int.Parse(parts[1]);
                if (parts.Length == 3) return int.Parse(parts[0]) * 3600 + int.Parse(parts[1]) * 60 + int.Parse(parts[2]);
            }
            catch { }
            return 0;
        }

        public static string FormatSeconds(int totalSeconds)
        {
            if (totalSeconds <= 0) return "00:00";
            int h = totalSeconds / 3600;
            int m = (totalSeconds % 3600) / 60;
            int s = totalSeconds % 60;
            return h > 0 ? string.Format("{0:D2}:{1:D2}:{2:D2}", h, m, s) : string.Format("{0:D2}:{1:D2}", m, s);
        }

        private static string DetectPlatform(string src, bool isLocal)
        {
            if (isLocal) return "DOSYA";
            string lower = src.ToLowerInvariant();
            if (lower.Contains("youtube.com") || lower.Contains("youtu.be")) return "YOUTUBE";
            if (lower.Contains("instagram.com")) return "INSTAGRAM";
            if (lower.Contains("tiktok.com")) return "TIKTOK";
            if (lower.Contains("twitter.com") || lower.Contains("x.com")) return "X / TW";
            return "WEB";
        }

        public static bool IsSupportedLocalFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return false;
            string ext = Path.GetExtension(path).ToLowerInvariant();
            return ext == ".mp4" || ext == ".mkv" || ext == ".webm" || ext == ".avi" ||
                   ext == ".mov" || ext == ".flv" || ext == ".mp3" || ext == ".wav" ||
                   ext == ".m4a" || ext == ".ogg" || ext == ".flac";
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            var h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }
    }
}
