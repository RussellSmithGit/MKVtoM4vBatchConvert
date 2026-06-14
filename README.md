# MKVtoM4vBatchConvert

A Windows desktop app (WinForms, .NET 10) that batch-converts `.mkv` files to
`.m4v`. Point it at a source folder (local **or** network/UNC path) and a
destination folder; it recursively finds every `.mkv`, converts them, and writes
the results to the destination while **preserving the sub-folder structure and
file names**.

> ℹ️ **About this project:** This application was written **100% using
> [GitHub Copilot CLI](https://github.com/github/copilot-cli)**, primarily driven
> by the **Claude Opus** model. Every line of code, the project layout, and this
> documentation were produced through Copilot CLI.

---

## 1. Getting started

This section is for someone who just wants to grab the project and run it.

### 1.1 Get the code

Clone the repository to a local drive:

```powershell
git clone https://github.com/RussellSmithGit/MKVtoM4vBatchConvert.git
cd MKVtoM4vBatchConvert
```

### 1.2 Install dependencies

You need two things installed before running:

1. **.NET 10 SDK** (to build/run) or the **.NET 10 Desktop Runtime** (to run a
   published build). Download from <https://dotnet.microsoft.com/download>.

   ```powershell
   # verify it is installed
   dotnet --version
   ```

2. **FFmpeg** — both `ffmpeg.exe` and `ffprobe.exe`. The app auto-detects FFmpeg
   on your `PATH`, in common install folders, or next to the app's executable.
   You can also browse to `ffmpeg.exe` from the UI. `ffprobe.exe` must live in
   the **same folder** as `ffmpeg.exe`.

   The easiest way to install it on Windows:

   ```powershell
   winget install Gyan.FFmpeg
   ```

### 1.3 Run it

```powershell
dotnet run --project src\MKVtoM4vBatchConvert
```

Then in the app:

1. Confirm the **FFmpeg** path shows a green "ready" status (or browse to
   `ffmpeg.exe`).
2. Choose the **Source** and **Destination** folders (local or network/UNC).
3. Click **Scan** to list every `.mkv` found (sub-folders included).
4. (Optional) Uncheck any files you don't want and adjust the options below.
5. Click **Convert**. Watch the per-file progress in the grid and the overall
   progress bar. Use **Cancel** to stop safely (partial files are removed).

### 1.4 Hardware acceleration (faster encoding)

When a file needs to be **re-encoded** (see Smart/Always-re-encode modes below),
the app can use your GPU's dedicated video encoder instead of the CPU. On launch
it auto-detects what works on your machine and fills the **Hardware** dropdown:

- **NVIDIA NVENC** — for NVIDIA GPUs (e.g. an RTX-series card).
- **Intel Quick Sync (QSV)** — for Intel integrated graphics (e.g. Intel UHD).
- **CPU (libx264)** — always available; highest quality-per-bit but slowest.

The app picks the fastest available option by default. A few notes:

- It runs a tiny **functional test** on each encoder at startup, so an encoder
  only appears if it actually initializes on your system. If a GPU option is
  missing, your driver is usually the cause.
- **NVENC requires a recent NVIDIA driver** (driver **570+** for the FFmpeg 8.x
  builds). If your card isn't listed, update your GPU driver and relaunch.
- Hardware encoding only matters for **re-encodes**. Stream-copy (the fast path
  in Smart mode) doesn't touch the encoder at all.

### 1.5 Parallel processing & threads per file

Two independent knobs control throughput. They work best in different
situations, so it helps to understand both:

- **Parallel** (1–8): how many files are converted **at the same time**. This is
  the biggest win when the bottleneck is the **network/disk copy** or when a
  single encode doesn't fully use your hardware. With GPU encoding, 2–3 parallel
  sessions usually saturate the encoder; pushing higher mainly helps stream-copy
  jobs (which are near-instant) or network-bound batches.

- **Threads/file** (Auto, 1–16): how many CPU threads FFmpeg uses for **one**
  file. This applies to **CPU (libx264)** encoding only — GPU encoders ignore it.
  - **Auto** (default) lets libx264 use all available cores for each file.
  - When running several CPU encodes in parallel, the files will otherwise fight
    over the CPU. Set a limit so they share it fairly:

    ```
    Threads/file ≈ logical CPU cores ÷ Parallel
    ```

    Example: 16 logical cores with **Parallel = 4** → set **Threads/file = 4**.

  - When encoding on the **GPU**, just use **Parallel** and leave
    **Threads/file** on **Auto**.

---

## 2. Reference & features

### 2.1 Features

- Select **source** and **destination** folders (local drives or network/UNC paths).
- Recursively scans the source for `*.mkv`, including all sub-folders.
- Preserves the relative folder structure and file name in the destination
  (e.g. `Source\Show\S01\ep01.mkv` → `Dest\Show\S01\ep01.m4v`).
- Per-file checkboxes so you can include/exclude individual files before converting.
- Three conversion modes:
  - **Smart** (default): copies the video/audio streams when they are already
    MP4-compatible (fast, lossless), otherwise re-encodes to H.264 + AAC.
  - **Always re-encode**: forces H.264 video + AAC audio.
  - **Copy streams only**: never re-encodes (fails files that aren't compatible).
- **Hardware-accelerated** encoding (NVIDIA NVENC / Intel QSV) with auto-detection.
- **Parallel** conversion of up to 8 files at once.
- **Threads/file** control for CPU (libx264) encoding.
- Overwrite-existing toggle (otherwise existing destination files are skipped).
- File grid showing each file's video/audio codecs, size, status, **start time**,
  and a **live in-grid progress bar** (with percent) that becomes the result
  detail — including **conversion duration** — when the file completes.
- Overall progress bar with smooth, intra-file movement, plus a log.
- Cancel button to stop a running batch safely (partial files are removed).

### 2.2 Conversion modes in detail

| Mode | Video | Audio | When to use |
|------|-------|-------|-------------|
| **Smart** | Copy if MP4-compatible, else re-encode (H.264) | Copy if compatible, else AAC | Default; fastest while still guaranteeing playable output |
| **Always re-encode** | H.264 | AAC 192k | Force a uniform output codec |
| **Copy streams only** | Copy | Copy | Fastest; fails files whose streams aren't MP4-compatible |

MP4-compatible video codecs: `h264`, `hevc`, `mpeg4` (HEVC is tagged `hvc1` for
Apple/QuickTime playback). MP4-compatible audio: `aac`, `ac3`, `eac3`, `mp3`,
`alac`.

### 2.3 Build & publish

```powershell
# build
dotnet build

# run
dotnet run --project src\MKVtoM4vBatchConvert

# publish a self-contained executable
dotnet publish src\MKVtoM4vBatchConvert -c Release -r win-x64 --self-contained
```

### 2.4 Project structure

```
src/MKVtoM4vBatchConvert/
  Program.cs                 App entry point
  MainForm.cs                UI logic
  MainForm.Designer.cs       UI layout
  appicon.ico                Application/taskbar icon (clapperboard)
  Models/ConversionJob.cs    Per-file job model
  Services/FfmpegLocator.cs  Finds/validates ffmpeg & ffprobe
  Services/MkvScanner.cs     Recursive .mkv discovery + destination mapping
  Services/ConversionMode.cs Conversion strategy enum
  Services/Converter.cs      ffprobe probing + ffmpeg conversion
  Services/HardwareAccel.cs  GPU encoder detection (NVENC / QSV)
tools/
  make_icon.ps1              Regenerates appicon.ico
```

### 2.5 Credits

Built entirely with **GitHub Copilot CLI**, primarily using the **Claude Opus**
model.
