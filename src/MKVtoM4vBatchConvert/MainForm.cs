using MKVtoM4vBatchConvert.Models;
using MKVtoM4vBatchConvert.Services;
using System.Windows.Forms.VisualStyles;

namespace MKVtoM4vBatchConvert;

public partial class MainForm : Form
{
    private readonly List<ConversionJob> _jobs = new();
    private CancellationTokenSource? _cts;
    private bool _isBusy;
    private string? _hardwareDetectedFor;

    public MainForm()
    {
        InitializeComponent();
        try
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch
        {
            // Fall back to the default icon if extraction fails.
        }
    }

    private void MainForm_Load(object? sender, EventArgs e)
    {
        cmbMode.Items.Add(new ModeItem("Smart (copy if compatible, else re-encode)", ConversionMode.Smart));
        cmbMode.Items.Add(new ModeItem("Always re-encode (H.264 + AAC)", ConversionMode.AlwaysReencode));
        cmbMode.Items.Add(new ModeItem("Copy streams only (no re-encode)", ConversionMode.CopyOnly));
        cmbMode.SelectedIndex = 0;

        cmbHardware.Items.Add(new HardwareItem(HardwareAccel.None));
        cmbHardware.SelectedIndex = 0;

        for (var n = 1; n <= 8; n++)
        {
            cmbConcurrency.Items.Add(n);
        }
        cmbConcurrency.SelectedIndex = 0;

        cmbThreads.Items.Add("Auto");
        for (var n = 1; n <= 16; n++)
        {
            cmbThreads.Items.Add(n.ToString());
        }
        cmbThreads.SelectedIndex = 0;

        var ffmpeg = FfmpegLocator.FindFfmpeg();
        if (ffmpeg != null)
        {
            txtFfmpeg.Text = ffmpeg;
        }
        else
        {
            SetFfmpegStatus("FFmpeg not found. Install it or browse to ffmpeg.exe.", false);
        }
    }

    private ConversionMode SelectedMode =>
        (cmbMode.SelectedItem as ModeItem)?.Mode ?? ConversionMode.Smart;

    private HardwareAccel SelectedHardware =>
        (cmbHardware.SelectedItem as HardwareItem)?.Accel ?? HardwareAccel.None;

    private int SelectedConcurrency =>
        cmbConcurrency.SelectedItem is int n ? n : 1;

    private int SelectedThreads =>
        cmbThreads.SelectedItem is string s && int.TryParse(s, out var t) ? t : 0;

    private void txtFfmpeg_TextChanged(object? sender, EventArgs e)
    {
        ValidateFfmpeg();
    }

    private bool ValidateFfmpeg()
    {
        var ffmpeg = txtFfmpeg.Text.Trim();
        if (string.IsNullOrWhiteSpace(ffmpeg))
        {
            SetFfmpegStatus("FFmpeg path is empty.", false);
            return false;
        }

        if (!FfmpegLocator.IsValidExecutable(ffmpeg))
        {
            SetFfmpegStatus("Not a valid ffmpeg.exe.", false);
            return false;
        }

        var ffprobe = FfmpegLocator.FindFfprobe(ffmpeg);
        if (ffprobe == null || !FfmpegLocator.IsValidExecutable(ffprobe))
        {
            SetFfmpegStatus("Found ffmpeg but ffprobe.exe is missing in the same folder.", false);
            return false;
        }

        SetFfmpegStatus($"FFmpeg ready (ffprobe: {Path.GetFileName(ffprobe)}).", true);
        _ = DetectHardwareAsync(ffmpeg);
        return true;
    }

    /// <summary>
    /// Probes ffmpeg for usable GPU encoders and populates the Hardware combo.
    /// Runs at most once per ffmpeg path.
    /// </summary>
    private async Task DetectHardwareAsync(string ffmpegPath)
    {
        if (_isBusy || string.Equals(_hardwareDetectedFor, ffmpegPath, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _hardwareDetectedFor = ffmpegPath;
        var previous = SelectedHardware;

        List<HardwareAccel> available;
        try
        {
            available = await Task.Run(() => HardwareDetector.Detect(ffmpegPath)).ConfigureAwait(true);
        }
        catch
        {
            return;
        }

        cmbHardware.BeginUpdate();
        cmbHardware.Items.Clear();
        foreach (var accel in available)
        {
            cmbHardware.Items.Add(new HardwareItem(accel));
        }
        cmbHardware.EndUpdate();

        // Restore the prior selection if still available; otherwise prefer the
        // fastest detected GPU (NVIDIA, then Intel), falling back to CPU.
        var preferred = available.Contains(previous) ? previous
            : available.Contains(HardwareAccel.Nvidia) ? HardwareAccel.Nvidia
            : available.Contains(HardwareAccel.IntelQsv) ? HardwareAccel.IntelQsv
            : HardwareAccel.None;

        for (var i = 0; i < cmbHardware.Items.Count; i++)
        {
            if (((HardwareItem)cmbHardware.Items[i]!).Accel == preferred)
            {
                cmbHardware.SelectedIndex = i;
                break;
            }
        }

        var gpuNames = available.Where(a => a != HardwareAccel.None)
            .Select(HardwareDetector.DisplayName).ToList();
        Log(gpuNames.Count > 0
            ? $"Hardware acceleration available: {string.Join(", ", gpuNames)}."
            : "No GPU encoder detected; using CPU (libx264).");
    }

    private void SetFfmpegStatus(string message, bool ok)
    {
        lblFfmpegStatus.Text = message;
        lblFfmpegStatus.ForeColor = ok ? Color.Green : Color.Firebrick;
    }

    private void btnBrowseSource_Click(object? sender, EventArgs e)
    {
        var path = BrowseFolder("Select the source folder containing .mkv files", txtSource.Text);
        if (path != null)
        {
            txtSource.Text = path;
        }
    }

    private void btnBrowseDest_Click(object? sender, EventArgs e)
    {
        var path = BrowseFolder("Select the destination folder for .m4v files", txtDest.Text);
        if (path != null)
        {
            txtDest.Text = path;
        }
    }

    private static string? BrowseFolder(string description, string current)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = description,
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true,
            AutoUpgradeEnabled = true,
        };

        if (!string.IsNullOrWhiteSpace(current) && Directory.Exists(current))
        {
            dialog.SelectedPath = current;
        }

        return dialog.ShowDialog() == DialogResult.OK ? dialog.SelectedPath : null;
    }

    private void btnOpenSource_Click(object? sender, EventArgs e)
    {
        OpenFolder(txtSource.Text.Trim(), "source");
    }

    private void btnOpenDest_Click(object? sender, EventArgs e)
    {
        OpenFolder(txtDest.Text.Trim(), "destination");
    }

    private void OpenFolder(string path, string label)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            MessageBox.Show(this, $"No {label} folder is set.", "Open folder",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!Directory.Exists(path))
        {
            MessageBox.Show(this, $"The {label} folder does not exist:\n{path}", "Open folder",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not open the folder:\n{ex.Message}", "Open folder",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void btnBrowseFfmpeg_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Locate ffmpeg.exe",
            Filter = "ffmpeg executable|ffmpeg.exe|Executables (*.exe)|*.exe|All files (*.*)|*.*",
        };

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            txtFfmpeg.Text = dialog.FileName;
        }
    }

    private void btnScan_Click(object? sender, EventArgs e)
    {
        if (_isBusy)
        {
            return;
        }

        var source = txtSource.Text.Trim();
        if (!Directory.Exists(source))
        {
            MessageBox.Show(this, "Please select a valid source folder.", "Source folder",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var dest = txtDest.Text.Trim();
        if (string.IsNullOrWhiteSpace(dest))
        {
            MessageBox.Show(this, "Please select a destination folder.", "Destination folder",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _jobs.Clear();
        lvFiles.Items.Clear();
        progressOverall.Value = 0;

        var found = MkvScanner.Scan(source, dest);
        _jobs.AddRange(found);

        foreach (var job in _jobs)
        {
            var item = new ListViewItem(job.RelativePath)
            {
                Checked = true,
                Tag = job,
            };
            item.SubItems.Add("-");
            item.SubItems.Add("-");
            item.SubItems.Add(FormatSize(job.SizeBytes));
            item.SubItems.Add(job.Status.ToString());
            item.SubItems.Add(string.Empty);
            item.SubItems.Add(string.Empty);
            lvFiles.Items.Add(item);
        }

        Log($"Scanned '{source}'. Found {_jobs.Count} .mkv file(s).");

        if (_jobs.Count == 0)
        {
            MessageBox.Show(this, "No .mkv files were found in the source folder.", "Scan",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private async void btnConvert_Click(object? sender, EventArgs e)
    {
        if (_isBusy)
        {
            return;
        }

        if (!ValidateFfmpeg())
        {
            MessageBox.Show(this, "FFmpeg is not configured correctly. Please check the FFmpeg path.",
                "FFmpeg", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var selected = lvFiles.Items.Cast<ListViewItem>()
            .Where(i => i.Checked && i.Tag is ConversionJob)
            .ToList();

        if (selected.Count == 0)
        {
            MessageBox.Show(this, "No files are selected (checked) for conversion.", "Convert",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var ffmpeg = txtFfmpeg.Text.Trim();
        var ffprobe = FfmpegLocator.FindFfprobe(ffmpeg)!;
        var converter = new Converter(ffmpeg, ffprobe);
        var mode = SelectedMode;
        var accel = SelectedHardware;
        var overwrite = chkOverwrite.Checked;
        var threads = SelectedThreads;

        _cts = new CancellationTokenSource();
        SetBusy(true);

        var token = _cts.Token;
        var total = selected.Count;
        var concurrency = Math.Clamp(SelectedConcurrency, 1, 8);

        int completed = 0, failed = 0, skipped = 0, finished = 0;
        var perJobPct = new int[total];
        var inFlight = new HashSet<int>();

        progressOverall.Maximum = total * 100;
        progressOverall.Value = 0;

        // Recomputes the overall progress bar (the sum of every file's
        // percentage) and the status caption. Always called on the UI thread.
        void Recalc()
        {
            long sum = 0;
            foreach (var p in perJobPct)
            {
                sum += p;
            }

            progressOverall.Value = (int)Math.Min(sum, progressOverall.Maximum);

            var pct = total > 0 ? (int)(sum / total) : 0;
            lblOverall.Text = $"Overall: {finished}/{total} done" +
                (inFlight.Count > 0 ? $", {inFlight.Count} running" : string.Empty) +
                $" \u2014 {pct}%";
        }

        // Processes a single file. All awaits resume on the UI thread, so the
        // parallelism comes from the concurrent ffmpeg child processes, while
        // every UI/counter update stays single-threaded and lock-free.
        async Task RunJobAsync(int index)
        {
            var item = selected[index];
            var job = (ConversionJob)item.Tag!;
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                inFlight.Add(index);
                job.Progress = 0;
                item.SubItems[5].Text = DateTime.Now.ToString("HH:mm:ss");
                EnsureVisible(item);
                UpdateItemStatus(item, JobStatus.Probing, string.Empty);
                lvFiles.Invalidate(item.Bounds);
                Recalc();

                await converter.ProbeAsync(job, token).ConfigureAwait(true);
                item.SubItems[1].Text = job.VideoCodec ?? "?";
                item.SubItems[2].Text = job.AudioCodec ?? "?";

                UpdateItemStatus(item, JobStatus.Converting, string.Empty);

                var progress = new Progress<int>(p =>
                {
                    var pct = Math.Clamp(p, 0, 100);
                    perJobPct[index] = pct;
                    job.Progress = pct;
                    lvFiles.Invalidate(item.Bounds);
                    Recalc();
                });

                var ok = await converter.ConvertAsync(
                    job, mode, accel, overwrite, progress, Log, token, threads).ConfigureAwait(true);
                stopwatch.Stop();

                var detail = job.Message ?? string.Empty;
                if (job.Status is JobStatus.Completed or JobStatus.Failed)
                {
                    var elapsed = FormatElapsed(stopwatch.Elapsed);
                    detail = string.IsNullOrEmpty(detail) ? elapsed : $"{detail} ({elapsed})";
                }

                UpdateItemStatus(item, job.Status, detail);

                if (job.Status == JobStatus.Completed)
                {
                    completed++;
                    Log($"OK: {job.RelativePath} -> {job.DestinationPath} [{FormatElapsed(stopwatch.Elapsed)}]");
                }
                else if (job.Status == JobStatus.Skipped)
                {
                    skipped++;
                }
                else if (!ok)
                {
                    failed++;
                }
            }
            catch (OperationCanceledException)
            {
                stopwatch.Stop();
                job.Status = JobStatus.Cancelled;
                UpdateItemStatus(item, JobStatus.Cancelled, "Cancelled.");
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                job.Status = JobStatus.Failed;
                failed++;
                UpdateItemStatus(item, JobStatus.Failed, ex.Message);
                Log($"ERROR: {job.RelativePath} - {ex.Message}");
            }
            finally
            {
                // Count the file as fully accounted for so the overall bar can
                // reach 100% regardless of the outcome.
                perJobPct[index] = 100;
                inFlight.Remove(index);
                finished++;
                lvFiles.Invalidate(item.Bounds);
                Recalc();
            }
        }

        var sem = new SemaphoreSlim(concurrency);
        var tasks = new List<Task>(total);

        async Task RunGuardedAsync(int index)
        {
            try
            {
                await RunJobAsync(index).ConfigureAwait(true);
            }
            finally
            {
                sem.Release();
            }
        }

        try
        {
            if (concurrency > 1)
            {
                Log($"Starting conversion of {total} file(s), up to {concurrency} in parallel.");
            }

            for (var index = 0; index < total; index++)
            {
                token.ThrowIfCancellationRequested();
                await sem.WaitAsync(token).ConfigureAwait(true);
                tasks.Add(RunGuardedAsync(index));
            }

            await Task.WhenAll(tasks).ConfigureAwait(true);

            lblOverall.Text = "Overall: done.";
            Log($"Finished. Completed: {completed}, Skipped: {skipped}, Failed: {failed}.");
            MessageBox.Show(this,
                $"Conversion finished.\n\nCompleted: {completed}\nSkipped: {skipped}\nFailed: {failed}",
                "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (OperationCanceledException)
        {
            try
            {
                await Task.WhenAll(tasks).ConfigureAwait(true);
            }
            catch
            {
                // Individual jobs already record their own cancelled/failed state.
            }

            lblOverall.Text = "Overall: cancelled.";
            Log($"Conversion cancelled. Completed: {completed}, Skipped: {skipped}, Failed: {failed}.");
        }
        finally
        {
            sem.Dispose();
            SetBusy(false);
            _cts.Dispose();
            _cts = null;
        }
    }

    private void btnCancel_Click(object? sender, EventArgs e)
    {
        _cts?.Cancel();
        btnCancel.Enabled = false;
        Log("Cancellation requested...");
    }

    private void EnsureVisible(ListViewItem item)
    {
        item.Selected = true;
        item.EnsureVisible();
    }

    private void lvFiles_DrawColumnHeader(object? sender, DrawListViewColumnHeaderEventArgs e)
        => e.DrawDefault = true;

    private void lvFiles_DrawItem(object? sender, DrawListViewItemEventArgs e)
    {
        // Each cell is rendered individually in DrawSubItem.
    }

    private void lvFiles_DrawSubItem(object? sender, DrawListViewSubItemEventArgs e)
    {
        var item = e.Item!;
        var selected = item.Selected && lvFiles.Focused;
        var backColor = selected ? SystemColors.Highlight : item.BackColor;
        var foreColor = selected ? SystemColors.HighlightText : item.ForeColor;

        if (e.ColumnIndex == 0)
        {
            using (var bg = new SolidBrush(backColor))
            {
                e.Graphics.FillRectangle(bg, e.Bounds);
            }

            var state = item.Checked ? CheckBoxState.CheckedNormal : CheckBoxState.UncheckedNormal;
            var glyph = CheckBoxRenderer.GetGlyphSize(e.Graphics, state);
            var cbX = e.Bounds.Left + 4;
            var cbY = e.Bounds.Top + (e.Bounds.Height - glyph.Height) / 2;
            CheckBoxRenderer.DrawCheckBox(e.Graphics, new Point(cbX, cbY), state);

            var textLeft = cbX + glyph.Width + 4;
            var textRect = new Rectangle(textLeft, e.Bounds.Top, e.Bounds.Right - textLeft, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, item.Text, item.Font, textRect, foreColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            return;
        }

        var job = item.Tag as ConversionJob;
        var showBar = e.ColumnIndex == colDetail.Index && job is not null
            && job.Status is JobStatus.Converting or JobStatus.Probing;

        if (showBar)
        {
            DrawProgressCell(e.Graphics, e.Bounds, job!.Progress, item.BackColor);
            return;
        }

        e.DrawDefault = true;
    }

    private static void DrawProgressCell(Graphics g, Rectangle bounds, int percent, Color back)
    {
        percent = Math.Clamp(percent, 0, 100);

        using (var bg = new SolidBrush(back))
        {
            g.FillRectangle(bg, bounds);
        }

        var bar = Rectangle.Inflate(bounds, -3, -3);
        if (bar.Width <= 0 || bar.Height <= 0)
        {
            return;
        }

        using (var track = new SolidBrush(Color.FromArgb(230, 230, 230)))
        {
            g.FillRectangle(track, bar);
        }

        var fill = bar;
        fill.Width = (int)(bar.Width * (percent / 100.0));
        if (fill.Width > 0)
        {
            using var fb = new SolidBrush(Color.FromArgb(79, 168, 92));
            g.FillRectangle(fb, fill);
        }

        using (var pen = new Pen(Color.FromArgb(170, 170, 170)))
        {
            g.DrawRectangle(pen, bar.X, bar.Y, bar.Width - 1, bar.Height - 1);
        }

        TextRenderer.DrawText(g, percent + "%", SystemFonts.DefaultFont, bar, Color.Black,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private void UpdateItemStatus(ListViewItem item, JobStatus status, string detail)
    {
        if (item.Tag is ConversionJob job)
        {
            job.Status = status;
        }

        item.SubItems[4].Text = status.ToString();
        item.SubItems[6].Text = detail;
        item.BackColor = status switch
        {
            JobStatus.Completed => Color.FromArgb(223, 240, 216),
            JobStatus.Failed => Color.FromArgb(242, 222, 222),
            JobStatus.Skipped => Color.FromArgb(252, 248, 227),
            JobStatus.Cancelled => Color.FromArgb(238, 238, 238),
            _ => Color.White,
        };
    }

    private void SetBusy(bool busy)
    {
        _isBusy = busy;
        btnScan.Enabled = !busy;
        btnConvert.Enabled = !busy;
        btnBrowseSource.Enabled = !busy;
        btnBrowseDest.Enabled = !busy;
        btnBrowseFfmpeg.Enabled = !busy;
        txtSource.Enabled = !busy;
        txtDest.Enabled = !busy;
        txtFfmpeg.Enabled = !busy;
        cmbMode.Enabled = !busy;
        cmbHardware.Enabled = !busy;
        cmbConcurrency.Enabled = !busy;
        cmbThreads.Enabled = !busy;
        chkOverwrite.Enabled = !busy;
        btnCancel.Enabled = busy;
        UseWaitCursor = busy;
    }

    private void Log(string message)
    {
        if (txtLog.InvokeRequired)
        {
            txtLog.BeginInvoke(() => Log(message));
            return;
        }

        txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
    }

    private static string FormatElapsed(TimeSpan elapsed)
    {
        if (elapsed.TotalHours >= 1)
        {
            return $"{(int)elapsed.TotalHours}h {elapsed.Minutes}m {elapsed.Seconds}s";
        }

        if (elapsed.TotalMinutes >= 1)
        {
            return $"{elapsed.Minutes}m {elapsed.Seconds}s";
        }

        return $"{elapsed.TotalSeconds:0.0}s";
    }

    private static string FormatSize(long bytes)
    {
        if (bytes <= 0)
        {
            return "-";
        }

        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double size = bytes;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return $"{size:0.##} {units[unit]}";
    }

    private sealed class ModeItem
    {
        public ModeItem(string text, ConversionMode mode)
        {
            Text = text;
            Mode = mode;
        }

        public string Text { get; }

        public ConversionMode Mode { get; }

        public override string ToString() => Text;
    }

    private sealed class HardwareItem
    {
        public HardwareItem(HardwareAccel accel)
        {
            Accel = accel;
        }

        public HardwareAccel Accel { get; }

        public override string ToString() => HardwareDetector.DisplayName(Accel);
    }
}
