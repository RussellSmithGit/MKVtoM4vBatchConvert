namespace MKVtoM4vBatchConvert;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        pnlTop = new Panel();
        pnlActions = new Panel();
        flowOptions = new FlowLayoutPanel();
        lblMode = new Label();
        cmbMode = new ComboBox();
        lblHardware = new Label();
        cmbHardware = new ComboBox();
        lblConcurrency = new Label();
        cmbConcurrency = new ComboBox();
        lblThreads = new Label();
        cmbThreads = new ComboBox();
        chkOverwrite = new CheckBox();
        flowButtons = new FlowLayoutPanel();
        btnScan = new Button();
        btnConvert = new Button();
        btnCancel = new Button();
        tlpInputs = new TableLayoutPanel();
        lblSource = new Label();
        txtSource = new TextBox();
        btnBrowseSource = new Button();
        btnOpenSource = new Button();
        lblDest = new Label();
        txtDest = new TextBox();
        btnBrowseDest = new Button();
        btnOpenDest = new Button();
        lblFfmpeg = new Label();
        txtFfmpeg = new TextBox();
        btnBrowseFfmpeg = new Button();
        lblFfmpegStatus = new Label();

        pnlCenter = new Panel();
        lvFiles = new ListView();
        colFile = new ColumnHeader();
        colVideo = new ColumnHeader();
        colAudio = new ColumnHeader();
        colSize = new ColumnHeader();
        colStatus = new ColumnHeader();
        colStart = new ColumnHeader();
        colDetail = new ColumnHeader();

        pnlBottom = new Panel();
        tlpBottom = new TableLayoutPanel();
        lblOverall = new Label();
        progressOverall = new ProgressBar();
        lblLog = new Label();
        txtLog = new TextBox();

        pnlTop.SuspendLayout();
        pnlActions.SuspendLayout();
        flowOptions.SuspendLayout();
        flowButtons.SuspendLayout();
        tlpInputs.SuspendLayout();
        pnlCenter.SuspendLayout();
        pnlBottom.SuspendLayout();
        tlpBottom.SuspendLayout();
        SuspendLayout();

        // pnlTop (holds the input table on top and the action row below)
        pnlTop.Dock = DockStyle.Top;
        pnlTop.Height = 168;
        pnlTop.Padding = new Padding(12, 8, 12, 8);
        pnlTop.Controls.Add(pnlActions);
        pnlTop.Controls.Add(tlpInputs);

        // tlpInputs
        tlpInputs.Dock = DockStyle.Top;
        tlpInputs.Height = 116;
        tlpInputs.ColumnCount = 4;
        tlpInputs.RowCount = 4;
        tlpInputs.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tlpInputs.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpInputs.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
        tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));

        lblSource.Text = "Source:";
        lblSource.AutoSize = true;
        lblSource.Anchor = AnchorStyles.Left;
        lblSource.Margin = new Padding(3, 6, 6, 0);
        txtSource.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        btnBrowseSource.Text = "Browse...";
        btnBrowseSource.Size = new Size(80, 24);
        btnBrowseSource.Margin = new Padding(3, 2, 3, 2);
        btnBrowseSource.Click += btnBrowseSource_Click;
        btnOpenSource.Text = "Open";
        btnOpenSource.Size = new Size(64, 24);
        btnOpenSource.Margin = new Padding(0, 2, 3, 2);
        btnOpenSource.Click += btnOpenSource_Click;

        lblDest.Text = "Destination:";
        lblDest.AutoSize = true;
        lblDest.Anchor = AnchorStyles.Left;
        lblDest.Margin = new Padding(3, 6, 6, 0);
        txtDest.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        btnBrowseDest.Text = "Browse...";
        btnBrowseDest.Size = new Size(80, 24);
        btnBrowseDest.Margin = new Padding(3, 2, 3, 2);
        btnBrowseDest.Click += btnBrowseDest_Click;
        btnOpenDest.Text = "Open";
        btnOpenDest.Size = new Size(64, 24);
        btnOpenDest.Margin = new Padding(0, 2, 3, 2);
        btnOpenDest.Click += btnOpenDest_Click;

        lblFfmpeg.Text = "FFmpeg:";
        lblFfmpeg.AutoSize = true;
        lblFfmpeg.Anchor = AnchorStyles.Left;
        lblFfmpeg.Margin = new Padding(3, 6, 6, 0);
        txtFfmpeg.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        txtFfmpeg.TextChanged += txtFfmpeg_TextChanged;
        btnBrowseFfmpeg.Text = "Browse...";
        btnBrowseFfmpeg.Size = new Size(80, 24);
        btnBrowseFfmpeg.Margin = new Padding(3, 2, 3, 2);
        btnBrowseFfmpeg.Click += btnBrowseFfmpeg_Click;

        lblFfmpegStatus.AutoSize = false;
        lblFfmpegStatus.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        lblFfmpegStatus.TextAlign = ContentAlignment.MiddleLeft;
        lblFfmpegStatus.ForeColor = Color.DimGray;
        lblFfmpegStatus.Margin = new Padding(3, 0, 3, 0);

        tlpInputs.Controls.Add(lblSource, 0, 0);
        tlpInputs.Controls.Add(txtSource, 1, 0);
        tlpInputs.Controls.Add(btnBrowseSource, 2, 0);
        tlpInputs.Controls.Add(btnOpenSource, 3, 0);
        tlpInputs.Controls.Add(lblDest, 0, 1);
        tlpInputs.Controls.Add(txtDest, 1, 1);
        tlpInputs.Controls.Add(btnBrowseDest, 2, 1);
        tlpInputs.Controls.Add(btnOpenDest, 3, 1);
        tlpInputs.Controls.Add(lblFfmpeg, 0, 2);
        tlpInputs.Controls.Add(txtFfmpeg, 1, 2);
        tlpInputs.Controls.Add(btnBrowseFfmpeg, 2, 2);
        tlpInputs.Controls.Add(lblFfmpegStatus, 1, 3);
        tlpInputs.SetColumnSpan(lblFfmpegStatus, 3);

        // pnlActions (docked below the table) - left options + right buttons
        pnlActions.Dock = DockStyle.Top;
        pnlActions.Height = 44;
        pnlActions.Controls.Add(flowOptions);
        pnlActions.Controls.Add(flowButtons);

        // Right-aligned action buttons. FlowDirection RightToLeft means the
        // first control added sits at the far right.
        flowButtons.Dock = DockStyle.Right;
        flowButtons.AutoSize = true;
        flowButtons.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flowButtons.FlowDirection = FlowDirection.RightToLeft;
        flowButtons.WrapContents = false;
        flowButtons.Padding = new Padding(0, 6, 0, 0);

        btnScan.Text = "Scan";
        btnScan.Size = new Size(90, 30);
        btnScan.Margin = new Padding(6, 0, 0, 0);
        btnScan.Click += btnScan_Click;

        btnConvert.Text = "Convert";
        btnConvert.Size = new Size(100, 30);
        btnConvert.Margin = new Padding(6, 0, 0, 0);
        btnConvert.Font = new Font(btnConvert.Font, FontStyle.Bold);
        btnConvert.Click += btnConvert_Click;

        btnCancel.Text = "Cancel";
        btnCancel.Size = new Size(94, 30);
        btnCancel.Margin = new Padding(0, 0, 0, 0);
        btnCancel.Enabled = false;
        btnCancel.Click += btnCancel_Click;

        flowButtons.Controls.Add(btnCancel);
        flowButtons.Controls.Add(btnConvert);
        flowButtons.Controls.Add(btnScan);

        // Left-aligned options (mode + overwrite).
        flowOptions.Dock = DockStyle.Fill;
        flowOptions.FlowDirection = FlowDirection.LeftToRight;
        flowOptions.WrapContents = false;
        flowOptions.Padding = new Padding(3, 9, 0, 0);

        lblMode.Text = "Mode:";
        lblMode.AutoSize = true;
        lblMode.Margin = new Padding(0, 4, 6, 0);
        cmbMode.Size = new Size(280, 23);
        cmbMode.Margin = new Padding(0, 0, 16, 0);
        cmbMode.DropDownStyle = ComboBoxStyle.DropDownList;

        lblHardware.Text = "Hardware:";
        lblHardware.AutoSize = true;
        lblHardware.Margin = new Padding(0, 4, 6, 0);
        cmbHardware.Size = new Size(190, 23);
        cmbHardware.Margin = new Padding(0, 0, 16, 0);
        cmbHardware.DropDownStyle = ComboBoxStyle.DropDownList;

        lblConcurrency.Text = "Parallel:";
        lblConcurrency.AutoSize = true;
        lblConcurrency.Margin = new Padding(0, 4, 6, 0);
        cmbConcurrency.Size = new Size(60, 23);
        cmbConcurrency.Margin = new Padding(0, 0, 16, 0);
        cmbConcurrency.DropDownStyle = ComboBoxStyle.DropDownList;

        lblThreads.Text = "Threads/file:";
        lblThreads.AutoSize = true;
        lblThreads.Margin = new Padding(0, 4, 6, 0);
        cmbThreads.Size = new Size(70, 23);
        cmbThreads.Margin = new Padding(0, 0, 16, 0);
        cmbThreads.DropDownStyle = ComboBoxStyle.DropDownList;

        chkOverwrite.Text = "Overwrite existing";
        chkOverwrite.AutoSize = true;
        chkOverwrite.Margin = new Padding(0, 2, 0, 0);

        flowOptions.Controls.Add(lblMode);
        flowOptions.Controls.Add(cmbMode);
        flowOptions.Controls.Add(lblHardware);
        flowOptions.Controls.Add(cmbHardware);
        flowOptions.Controls.Add(lblConcurrency);
        flowOptions.Controls.Add(cmbConcurrency);
        flowOptions.Controls.Add(lblThreads);
        flowOptions.Controls.Add(cmbThreads);
        flowOptions.Controls.Add(chkOverwrite);

        // pnlBottom
        pnlBottom.Dock = DockStyle.Bottom;
        pnlBottom.Height = 210;
        pnlBottom.Padding = new Padding(12, 4, 12, 8);
        pnlBottom.Controls.Add(tlpBottom);

        // tlpBottom - single column so every row fills the panel width exactly.
        tlpBottom.Dock = DockStyle.Fill;
        tlpBottom.ColumnCount = 1;
        tlpBottom.RowCount = 4;
        tlpBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        tlpBottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
        tlpBottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
        tlpBottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 20F));
        tlpBottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        tlpBottom.Controls.Add(lblOverall, 0, 0);
        tlpBottom.Controls.Add(progressOverall, 0, 1);
        tlpBottom.Controls.Add(lblLog, 0, 2);
        tlpBottom.Controls.Add(txtLog, 0, 3);

        lblOverall.Text = "Overall:";
        lblOverall.AutoSize = false;
        lblOverall.Dock = DockStyle.Fill;
        lblOverall.Margin = new Padding(0);
        lblOverall.TextAlign = ContentAlignment.MiddleLeft;
        progressOverall.Dock = DockStyle.Fill;
        progressOverall.Margin = new Padding(0, 0, 0, 4);

        lblLog.Text = "Log:";
        lblLog.AutoSize = false;
        lblLog.Dock = DockStyle.Fill;
        lblLog.Margin = new Padding(0);
        lblLog.TextAlign = ContentAlignment.MiddleLeft;
        txtLog.Dock = DockStyle.Fill;
        txtLog.Margin = new Padding(0);
        txtLog.Multiline = true;
        txtLog.ReadOnly = true;
        txtLog.ScrollBars = ScrollBars.Vertical;
        txtLog.Font = new Font("Consolas", 8.5f);

        // pnlCenter
        pnlCenter.Dock = DockStyle.Fill;
        pnlCenter.Padding = new Padding(12, 6, 12, 6);
        pnlCenter.Controls.Add(lvFiles);

        lvFiles.Dock = DockStyle.Fill;
        lvFiles.View = View.Details;
        lvFiles.FullRowSelect = true;
        lvFiles.GridLines = true;
        lvFiles.CheckBoxes = true;
        lvFiles.OwnerDraw = true;
        lvFiles.DrawColumnHeader += lvFiles_DrawColumnHeader;
        lvFiles.DrawItem += lvFiles_DrawItem;
        lvFiles.DrawSubItem += lvFiles_DrawSubItem;
        lvFiles.Columns.Add(colFile);
        lvFiles.Columns.Add(colVideo);
        lvFiles.Columns.Add(colAudio);
        lvFiles.Columns.Add(colSize);
        lvFiles.Columns.Add(colStatus);
        lvFiles.Columns.Add(colStart);
        lvFiles.Columns.Add(colDetail);
        colFile.Text = "File";
        colFile.Width = 340;
        colVideo.Text = "Video";
        colVideo.Width = 70;
        colAudio.Text = "Audio";
        colAudio.Width = 70;
        colSize.Text = "Size";
        colSize.Width = 80;
        colStatus.Text = "Status";
        colStatus.Width = 90;
        colStart.Text = "Start";
        colStart.Width = 90;
        colDetail.Text = "Detail";
        colDetail.Width = 200;

        // MainForm
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(896, 660);
        Controls.Add(pnlCenter);
        Controls.Add(pnlTop);
        Controls.Add(pnlBottom);
        MinimumSize = new Size(720, 520);
        Text = "MKV to M4V Batch Converter";
        Load += MainForm_Load;

        pnlTop.ResumeLayout(false);
        pnlActions.ResumeLayout(false);
        pnlActions.PerformLayout();
        flowOptions.ResumeLayout(false);
        flowOptions.PerformLayout();
        flowButtons.ResumeLayout(false);
        tlpInputs.ResumeLayout(false);
        tlpInputs.PerformLayout();
        pnlCenter.ResumeLayout(false);
        pnlBottom.ResumeLayout(false);
        tlpBottom.ResumeLayout(false);
        tlpBottom.PerformLayout();
        ResumeLayout(false);
    }

    private Panel pnlTop;
    private Panel pnlActions;
    private FlowLayoutPanel flowOptions;
    private FlowLayoutPanel flowButtons;
    private TableLayoutPanel tlpInputs;
    private Label lblSource;
    private TextBox txtSource;
    private Button btnBrowseSource;
    private Button btnOpenSource;
    private Label lblDest;
    private TextBox txtDest;
    private Button btnBrowseDest;
    private Button btnOpenDest;
    private Label lblFfmpeg;
    private TextBox txtFfmpeg;
    private Button btnBrowseFfmpeg;
    private Label lblFfmpegStatus;
    private Label lblMode;
    private ComboBox cmbMode;
    private Label lblHardware;
    private ComboBox cmbHardware;
    private Label lblConcurrency;
    private ComboBox cmbConcurrency;
    private Label lblThreads;
    private ComboBox cmbThreads;
    private CheckBox chkOverwrite;
    private Button btnScan;
    private Button btnConvert;
    private Button btnCancel;

    private Panel pnlCenter;
    private ListView lvFiles;
    private ColumnHeader colFile;
    private ColumnHeader colVideo;
    private ColumnHeader colAudio;
    private ColumnHeader colSize;
    private ColumnHeader colStatus;
    private ColumnHeader colStart;
    private ColumnHeader colDetail;

    private Panel pnlBottom;
    private TableLayoutPanel tlpBottom;
    private Label lblOverall;
    private ProgressBar progressOverall;
    private Label lblLog;
    private TextBox txtLog;
}
