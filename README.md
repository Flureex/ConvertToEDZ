# ConvertToEDZ Suite (Windows)

> **[🇬🇧 English](#-english)** | **[🇹🇷 Türkçe](#-türkçe)** | **[📸 Screenshots](#-screenshots--ekran-görüntüleri)**

---

## 📸 Screenshots / Ekran Görüntüleri

| ConvertToEDZ (Home) | ConvertToEDZ (Batch Queue) |
| :---: | :---: |
| ![ConvertToEDZ Home](screenshots/edz_home.png) | ![ConvertToEDZ Queue](screenshots/edz_queue.png) |

| ConvertToEDZO (Home) | ConvertToEDZO (Duration & Trim) |
| :---: | :---: |
| ![ConvertToEDZO Home](screenshots/edzo_home.png) | ![ConvertToEDZO Queue](screenshots/edzo_queue.png) |

---

## 🇬🇧 English

**ConvertToEDZ Suite** is a free, open-source, unlimited, 100% local Windows desktop toolkit consisting of two lightweight single-file applications with zero subscriptions, zero file limits, and zero cloud uploads.

### 📦 Applications Included

#### 1. **ConvertToEDZ** — Unlimited Local Batch Document Converter
Stop hitting the 1–3 file limits and paywalls on online converter websites. Drop **10, 50, or 100+ files** at once and convert them locally in seconds.
- **Office ➔ PDF & Formats:** `PPTX / PPT / PPSX` ➔ `PDF`, `PNG/JPG (Slides)`, `MP4`, `PPTX` | `DOCX / DOC / RTF / TXT` ➔ `PDF`, `DOCX`, `RTF`, `TXT`, `HTML` | `XLSX / XLS / CSV` ➔ `PDF`, `XLSX`, `CSV`, `HTML`
- **PDF ➔ Editable & Images:** `PDF` ➔ `DOCX`, `PPTX`, `PNG/JPG (Pages via native Windows.Data.Pdf)`, `TXT`, `RTF`, `HTML`
- **Images ➔ PDF & Formats:** `PNG / JPG / BMP / GIF / TIFF` ➔ `PDF`, `PNG`, `JPG`, `BMP`
- **Drag & Drop + Folder Queue:** Drag individual files or entire folders, choose a target format globally or per file, and pick your save folder on each run.
- **Zero Extra Runtime Needed:** Built on Windows' built-in `.NET Framework 4.x` — double-click and run on any Windows 10/11 PC. Uses installed Microsoft Office (or LibreOffice fallback) for Office documents.

#### 2. **ConvertToEDZO** — Parallel Media Downloader & Trimmer
A fast, ad-free local desktop companion for downloading and converting media from **YouTube, Instagram Reels, TikTok, X (Twitter)**, and local video/audio files.
- **Batch Paste & Parallel Downloads:** Paste 10+ links line-by-line (or 1-click from clipboard) and process up to **5 downloads simultaneously**.
- **MP3 & MP4 + Quality Control:** Download high-bitrate `MP3 (320kbps)`, `M4A`, `WAV`, `MP4` (`Best`, `1080p`, `720p`, `480p`), or `WEBM`.
- **Auto Duration Detection & Time-Range Clipping:** Automatically detects video title & duration (`⏱ MM:SS`) and lets you download only the exact time slice (`Start - End`) with instant lossless `ffmpeg` stream-copy trimming.
- **One-Click Engine Setup:** Automatically downloads and stores official `yt-dlp` and `ffmpeg` binaries in `%LOCALAPPDATA%\ConvertToEDZO\tools` so the `.exe` works from anywhere on your PC.

### 🚀 Download & Run
1. Go to the **[Releases](../../releases)** page and download `ConvertToEDZ.exe` and/or `ConvertToEDZO.exe`.
2. Double-click to run — no installer required!

### 🛠️ Build from Source (Windows 10/11)
No Visual Studio or external SDK needed (uses Windows' built-in C# compiler `csc.exe`):
```powershell
# Build ConvertToEDZ.exe
powershell -ExecutionPolicy Bypass -File .\ConvertToEDZ\Build.ps1

# Build ConvertToEDZO.exe
powershell -ExecutionPolicy Bypass -File .\ConvertToEDZO\BuildEdzo.ps1
```

---

## 🇹🇷 Türkçe

**ConvertToEDZ Suite**, tarayıcı sitelerindeki 1–3 dosya sınırına, reklamlara ve premium üyelik engellerine takılmadan tamamen kendi bilgisayarınızda çalışan, ücretsiz ve sınırsız iki hafif Windows masaüstü uygulamasından oluşur.

### 📦 İçerdiği Uygulamalar

#### 1. **ConvertToEDZ** — Sınırsız Toplu Belge Dönüştürücü
Aynı anda **10, 50 veya 100+ dosyayı** sürükleyip bırakın, dosyalarınız hiçbir sunucuya yüklenmeden saniyeler içinde bilgisayarınızda dönüştürülsün.
- **Office ➔ PDF ve Diğer Uzantılar:** `PPTX / PPT / PPSX`, `DOCX / DOC / RTF / TXT`, `XLSX / XLS / CSV` ➔ `PDF`, `PNG/JPG (Sayfalar)`, `MP4`, `DOCX`, `XLSX`, `HTML` vb.
- **PDF Dönüştürme:** `PDF` ➔ `DOCX (Word)`, `PPTX (PowerPoint)`, `PNG/JPG (Sayfalar — yerleşik Windows.Data.Pdf motoru)`, `TXT`, `RTF`, `HTML`
- **Görsel Dönüştürme:** `PNG / JPG / BMP / GIF / TIFF` ➔ `PDF`, `PNG`, `JPG`, `BMP`
- **Tek Dosya `.exe`:** Ekstra `.NET` kurulumu gerektirmeden tüm Windows 10/11 bilgisayarlarda çift tıklayarak açılır.

#### 2. **ConvertToEDZO** — Toplu Video/Ses İndirici ve Aralık Kesici
**YouTube, Instagram Reels, TikTok, X (Twitter)** linklerini ve yerel video/ses dosyalarını reklamsız ve paralel olarak **MP3 / MP4** formatına dönüştürür.
- **Toplu Link & Paralel İşlem:** 10+ linki alt alta yapıştırıp (veya panodan tek tıkla ekleyip) aynı anda **5 adede kadar paralel** indirme yapın.
- **Otomatik Süre Tespiti & Aralık Kesme:** Linki eklediğinizde videonun başlığını ve süresini (`⏱ 04:32`) otomatik algılar; dilediğiniz başlangıç-bitiş aralığını (`01:15 - 02:40`) kayıpsız ve anında kesip indirir.
- **Tek Tıkla Motor Kurulumu:** `yt-dlp` ve `ffmpeg` motorlarını ilk kullanımda otomatik indirip ortak klasöre (`%LOCALAPPDATA%\ConvertToEDZO\tools`) kurar; `.exe` dosyasını bilgisayarın neresine kopyalarsanız kopyalayın doğrudan çalışır.

### 🚀 İndirme ve Kullanım
1. Sağdaki **[Releases](../../releases)** bölümünden `ConvertToEDZ.exe` ve/veya `ConvertToEDZO.exe` dosyalarını indirin.
2. Kurulum gerekmeden çift tıklayıp kullanın!

### 🛠️ Kaynak Koddan Derleme (Windows 10/11)
Visual Studio veya ek SDK gerekmez (Windows'un yerleşik `csc.exe` derleyicisini kullanır):
```powershell
# ConvertToEDZ.exe derle
powershell -ExecutionPolicy Bypass -File .\ConvertToEDZ\Build.ps1

# ConvertToEDZO.exe derle
powershell -ExecutionPolicy Bypass -File .\ConvertToEDZO\BuildEdzo.ps1
```

---

## 📄 License / Lisans
MIT License — Copyright (c) 2026 [Mert Ediz (Flureex)](https://github.com/Flureex)
