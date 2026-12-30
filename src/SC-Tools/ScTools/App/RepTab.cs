using System.Text;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class RepTab : Panel
{
    private readonly string root;
    private readonly UiTheme ui;
    private readonly GameData game;
    private readonly LauncherSettings settings;
    private readonly Action<string, string, string> log;
    private readonly Action saveSettings;

    private RepContractsDb db;
    private RepStandingStore store;
    private readonly RepLogWatcher logWatcher = new RepLogWatcher();
    private readonly Timer logPollTimer;

    private readonly Dictionary<string, Button> subBtns = new Dictionary<string, Button>();
    private readonly Dictionary<string, Panel> subPages = new Dictionary<string, Panel>();

    // Subtab 1: Standing (Input)
    private ListBox lstFactions;
    private Label lblScanStatus;
    private CheckBox chkLiveLog;
    private string lastLoggedWatcherError = "";
    private CheckBox chkSaveOcrCrops;
    private Label lblLiveLogStatus;
    private Label lblEditTitle;
    private Label lblEditNote;
    private ComboBox cmbEditRank;
    private TrackBar trkEditPct;
    private Label lblEditPct;
    private Label lblEditRep;
    private TextBox txtScanLog;
    private bool suppressEditEvents;

    // Subtab 2: Missions
    private TextBox txtMissionSearch;
    private ComboBox cmbMissionFaction;
    private ComboBox cmbMissionBoard;
    private ComboBox cmbMissionShip;
    private CheckBox chkMissionUnlocked;
    private CheckBox chkMissionDualRep;
    private Label lblMissionCount;
    private MissionGrid gridMissions;
    private Button btnMissionLogRun;
    private Label lblMissionSelected;
    private Button btnDetailToggle;
    private Panel pnlMissionDetail;
    private Label lblDetailTitle;
    private Label lblDetailMeta;
    private Label lblDetailRepUnlock;
    private Label lblDetailLocation;
    private Label lblDetailNotes;
    private TextBox txtDetailDesc;
    private Button btnDetailScmdb;
    private bool missionDetailOpen;
    private readonly List<RepContract> missionRows = new List<RepContract>();
    private MissionSortColumn missionSortColumn = MissionSortColumn.None;
    private bool missionSortDescending;
    private readonly string[] missionHeaderTexts = { "Contract", "Faction / Guild", "Rep Gain", "Unlock", "Board / Type", "aUEC Payout" };

    // Subtab 3: Planner
    private RadioButton radPreset;
    private RadioButton radCustom;
    private ComboBox cmbPreset;
    private ComboBox cmbRoute;
    private ComboBox cmbCustomFaction;
    private ComboBox cmbCustomRank;
    private Panel pnlPresetControls;
    private Panel pnlCustomControls;
    private Label lblPlanSummary;
    private Panel pnlPlanContent;

    private static readonly Color MintGreen = Color.FromArgb(90, 232, 170);

    public RepTab(string root, UiTheme ui, GameData game, LauncherSettings settings, Action<string, string, string> log, Action saveSettings)
    {
        this.root = root;
        this.ui = ui;
        this.game = game;
        this.settings = settings;
        this.log = log;
        this.saveSettings = saveSettings;
        WindowsOcrHelper.SaveDebugCrops = settings?.RepSaveOcrDebugCrops == true;
        WindowsOcrHelper.DebugCropFolder = Path.Combine(root, "logs", "ocr-debug");

        db = game?.RepContracts ?? RepDb.Load(root);
        store = RepDb.LoadStandings(root);

        Dock = DockStyle.Fill;
        BackColor = UiTheme.Bg;
        AllowDrop = true;
        DragEnter += OnDragEnterFiles;
        DragDrop += OnDragDropFiles;

        var subBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(0, Math.Max(40, ui.S(40))),
            BackColor = UiTheme.Panel,
            Padding = new Padding(12, 6, 12, 6),
            WrapContents = true
        };

        var subHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.Bg
        };

        var standingPage = BuildStandingPage();
        var missionsPage = BuildMissionsPage();
        var plannerPage = BuildPlannerPage();

        (string key, string label, int w, Panel page)[] subs =
        {
            ("standing", "Standing (Input)", 148, standingPage),
            ("missions", "Missions", 104, missionsPage),
            ("planner", "Planner", 104, plannerPage)
        };

        foreach (var (key, label, w, page) in subs)
        {
            var btn = ui.MakeButton(label, primary: false, w, 30);
            btn.Font = ui.Tab;
            var sz = TextRenderer.MeasureText(label, ui.Tab, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.SingleLine);
            btn.Width = Math.Max(ui.S(w), sz.Width + ui.S(24));
            btn.Height = Math.Max(ui.S(30), sz.Height + ui.S(10));
            btn.Margin = new Padding(0, 0, 6, 0);
            string k = key;
            btn.Click += (_, _) => ShowSubTab(k);
            subBtns[k] = btn;
            subPages[k] = page;
            page.Dock = DockStyle.Fill;
            page.Visible = false;
            subBar.Controls.Add(btn);
            subHost.Controls.Add(page);
        }

        Controls.Add(subHost);
        Controls.Add(subBar);

        logPollTimer = new Timer { Interval = 4000 };
        logPollTimer.Tick += (_, _) => PollGameLog();
        if (settings.RepLiveLogTracking)
        {
            chkLiveLog.Checked = true;
            logPollTimer.Start();
        }

        RefreshAll();
        ShowSubTab("standing");
    }

    public void OnDataReloaded()
    {
        db = game?.RepContracts ?? RepDb.Load(root);
        PopulateFilterDropdowns();
        RefreshAll();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            logPollTimer?.Stop();
            logPollTimer?.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.V))
        {
            if (Clipboard.ContainsImage())
            {
                _ = PasteClipboardScreenshotAsync();
                return true;
            }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void ShowSubTab(string key)
    {
        foreach (var kv in subBtns)
            ui.SetTabActive(kv.Value, kv.Key == key);
        foreach (var kv in subPages)
            kv.Value.Visible = (kv.Key == key);

        if (key == "missions") RefreshMissionsList();
        if (key == "planner") RefreshPlanner();
    }

    // ==================== SUBTAB 1: STANDING ====================

    private Panel BuildStandingPage()
    {
        var page = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, Padding = new Padding(12) };

        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = UiTheme.Panel,
            Padding = new Padding(8, 8, 8, 8),
            WrapContents = true
        };

        var btnScanFolder = ui.MakeButton("Scan Folder", primary: true, 124, 32);
        btnScanFolder.Margin = new Padding(0, 0, 6, 4);
        btnScanFolder.Click += async (_, _) => await ScanFolderAsync();

        var btnScanFiles = ui.MakeButton("Scan File(s)", primary: false, 114, 32);
        btnScanFiles.Margin = new Padding(0, 0, 6, 4);
        btnScanFiles.Click += async (_, _) => await ScanFilesDialogAsync();

        var btnPaste = ui.MakeButton("Paste (Ctrl+V)", primary: false, 126, 32);
        btnPaste.Margin = new Padding(0, 0, 10, 4);
        btnPaste.Click += async (_, _) => await PasteClipboardScreenshotAsync();

        chkLiveLog = ui.MakeCheck("Live Game.log Tracking", settings.RepLiveLogTracking);
        chkLiveLog.Margin = new Padding(4, 6, 8, 4);

        chkSaveOcrCrops = ui.MakeCheck("Save OCR debug crops", settings.RepSaveOcrDebugCrops);
        chkSaveOcrCrops.Margin = new Padding(4, 6, 8, 4);
        chkSaveOcrCrops.CheckedChanged += (_, _) =>
        {
            settings.RepSaveOcrDebugCrops = chkSaveOcrCrops.Checked;
            WindowsOcrHelper.SaveDebugCrops = chkSaveOcrCrops.Checked;
            WindowsOcrHelper.DebugCropFolder = Path.Combine(root, "logs", "ocr-debug");
            saveSettings?.Invoke();
            if (chkSaveOcrCrops.Checked)
                AppendScanLog("OCR debug crops will be saved to " + WindowsOcrHelper.DebugCropFolder);
        };
        chkLiveLog.CheckedChanged += (_, _) =>
        {
            settings.RepLiveLogTracking = chkLiveLog.Checked;
            saveSettings?.Invoke();
            if (chkLiveLog.Checked)
            {
                logWatcher.Reset();
                PollGameLog();
                logPollTimer.Start();
                UpdateLiveLogStatus();
            }
            else
            {
                logPollTimer.Stop();
                lblLiveLogStatus.Text = "Live log tracking off";
                lblLiveLogStatus.ForeColor = UiTheme.Muted;
            }
        };

        var btnReset = ui.MakeButton("Reset All", primary: false, 94, 32);
        btnReset.Margin = new Padding(8, 0, 0, 4);
        btnReset.Click += (_, _) =>
        {
            var confirm = MessageBox.Show(this,
                "Clear all saved reputation standings back to base zero?",
                "Reset All Standing",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirm == DialogResult.Yes)
            {
                store = new RepStandingStore();
                RepDb.SaveStandings(root, store);
                txtScanLog.Text = "Cleared all standings back to base zero.";
                RefreshAll();
            }
        };

        bar.Controls.AddRange(new Control[] { btnScanFolder, btnScanFiles, btnPaste, chkLiveLog, chkSaveOcrCrops, btnReset });

        var statusStrip = new Panel
        {
            Dock = DockStyle.Top,
            Height = Math.Max(26, ui.S(26)),
            BackColor = UiTheme.Bg,
            Padding = new Padding(2, 4, 2, 2)
        };
        lblScanStatus = ui.MakeLabel("Tip: Press PrintScreen on each Delphi faction in-game, then click Scan Folder (or drag-and-drop / Ctrl+V).", muted: true, ui.Small);
        lblScanStatus.Dock = DockStyle.Left;
        lblLiveLogStatus = ui.MakeLabel("", muted: true, ui.Small);
        lblLiveLogStatus.Dock = DockStyle.Right;
        statusStrip.Controls.Add(lblScanStatus);
        statusStrip.Controls.Add(lblLiveLogStatus);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            BackColor = UiTheme.Border,
            SplitterWidth = 4
        };
        split.Panel1.BackColor = UiTheme.Bg;
        split.Panel2.BackColor = UiTheme.Panel;
        split.Panel2.Padding = new Padding(12);

        lstFactions = ui.MakeListBox();
        lstFactions.Dock = DockStyle.Fill;
        lstFactions.DrawMode = DrawMode.OwnerDrawFixed;
        lstFactions.ItemHeight = Math.Max(54, ui.S(54));
        lstFactions.DrawItem += DrawFactionItem;
        lstFactions.SelectedIndexChanged += (_, _) => LoadSelectedFactionIntoEditor();
        split.Panel1.Controls.Add(lstFactions);

        var editStack = new Panel { Dock = DockStyle.Top, Height = Math.Max(245, ui.S(245)), BackColor = UiTheme.Panel };

        lblEditTitle = ui.MakeLabel("Select a faction", muted: false, ui.Name12);
        lblEditTitle.Location = new Point(0, 0);

        lblEditNote = ui.MakeLabel("", muted: true, ui.Small);
        lblEditNote.Location = new Point(0, ui.S(26));

        var lblRankCap = ui.MakeLabel("Current Rank:", muted: true, ui.Small);
        lblRankCap.Location = new Point(0, ui.S(54));

        cmbEditRank = ui.MakeComboBox();
        cmbEditRank.Location = new Point(0, ui.S(74));
        cmbEditRank.Width = Math.Max(240, ui.S(260));
        cmbEditRank.SelectedIndexChanged += (_, _) => OnEditorValueChanged();

        var lblPctCap = ui.MakeLabel("Bar Progress (%):", muted: true, ui.Small);
        lblPctCap.Location = new Point(0, ui.S(110));

        lblEditPct = ui.MakeLabel("0%", muted: false, ui.Body);
        lblEditPct.ForeColor = MintGreen;
        lblEditPct.Location = new Point(ui.S(140), ui.S(108));

        trkEditPct = new TrackBar
        {
            Minimum = 0,
            Maximum = 100,
            TickFrequency = 10,
            SmallChange = 1,
            LargeChange = 5,
            BackColor = UiTheme.Panel,
            Location = new Point(0, ui.S(130)),
            Width = Math.Max(240, ui.S(260)),
            Height = Math.Max(34, ui.S(34))
        };
        trkEditPct.ValueChanged += (_, _) => OnEditorValueChanged();

        lblEditRep = ui.MakeLabel("Estimated Rep: 0", muted: false, ui.Body);
        lblEditRep.Location = new Point(0, ui.S(172));

        var btnApply = ui.MakeButton("Save Standing", primary: true, 128, 30);
        btnApply.Location = new Point(0, ui.S(202));
        btnApply.Click += (_, _) => SaveCurrentEditorFaction();

        var btnClearOne = ui.MakeButton("Clear Faction", primary: false, 114, 30);
        btnClearOne.Location = new Point(ui.S(136), ui.S(202));
        btnClearOne.Click += (_, _) => ClearCurrentEditorFaction();

        editStack.Controls.AddRange(new Control[]
        {
            lblEditTitle, lblEditNote, lblRankCap, cmbEditRank,
            lblPctCap, lblEditPct, trkEditPct, lblEditRep, btnApply, btnClearOne
        });

        var lblScanHdr = ui.MakeLabel("Scan & Activity Log:", muted: true, ui.Small);
        lblScanHdr.Dock = DockStyle.Top;
        lblScanHdr.Padding = new Padding(0, 8, 0, 4);

        txtScanLog = ui.MakeTextBox(multiline: true, readOnly: true);
        txtScanLog.Dock = DockStyle.Fill;
        txtScanLog.Font = ui.Mono;
        txtScanLog.BackColor = UiTheme.LogBg;
        txtScanLog.Text = "Ready. Base-zero state — scan your Delphi screenshots or adjust ranks manually.";

        split.Panel2.Controls.Add(txtScanLog);
        split.Panel2.Controls.Add(lblScanHdr);
        split.Panel2.Controls.Add(editStack);

        UiTheme.BindSplitter(split, settings, "rep.standing", saveSettings, 0.58, 280, 260);

        page.Controls.Add(split);
        page.Controls.Add(statusStrip);
        page.Controls.Add(bar);
        UpdateLiveLogStatus();
        return page;
    }

    private void DrawFactionItem(object sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= lstFactions.Items.Count) return;
        var faction = lstFactions.Items[e.Index] as RepFaction;
        if (faction == null) return;

        var st = RepDb.GetStanding(db, store, faction.Id);
        string rankName = db.GetRankName(faction, st.RankIndex);
        bool selected = (e.State & DrawItemState.Selected) != 0;

        using var bgBrush = new SolidBrush(selected ? UiTheme.PanelHi : UiTheme.Panel);
        e.Graphics.FillRectangle(bgBrush, e.Bounds);

        using var borderPen = new Pen(selected ? UiTheme.Accent : UiTheme.Border, selected ? 2 : 1);
        e.Graphics.DrawRectangle(borderPen, e.Bounds.X + 1, e.Bounds.Y + 1, e.Bounds.Width - 3, e.Bounds.Height - 3);

        int padX = e.Bounds.X + ui.S(10);
        int topY = e.Bounds.Y + ui.S(5);

        TextRenderer.DrawText(e.Graphics, faction.Name, ui.Body, new Point(padX, topY), UiTheme.Text);

        string rightText = $"{rankName}  •  {st.ProgressPct:F0}%  ({st.EstimatedRep:N0} rep)";
        var rightSz = TextRenderer.MeasureText(rightText, ui.Small);
        TextRenderer.DrawText(e.Graphics, rightText, ui.Small,
            new Point(Math.Max(padX + 140, e.Bounds.Right - rightSz.Width - ui.S(10)), topY + ui.S(2)),
            st.EstimatedRep > 0 || st.ProgressPct > 0 ? MintGreen : UiTheme.Muted);

        int barX = padX;
        int barY = e.Bounds.Bottom - ui.S(15);
        int barW = Math.Max(40, e.Bounds.Width - ui.S(20));
        int barH = Math.Max(7, ui.S(7));

        using var trackBrush = new SolidBrush(Color.FromArgb(46, 54, 66));
        e.Graphics.FillRectangle(trackBrush, barX, barY, barW, barH);

        int fillW = (int)Math.Round(barW * (Math.Max(0.0, Math.Min(100.0, st.ProgressPct)) / 100.0));
        if (fillW > 0)
        {
            using var fillBrush = new SolidBrush(MintGreen);
            e.Graphics.FillRectangle(fillBrush, barX, barY, fillW, barH);
        }
    }

    private void LoadSelectedFactionIntoEditor()
    {
        var faction = lstFactions.SelectedItem as RepFaction;
        if (faction == null) return;

        suppressEditEvents = true;
        try
        {
            lblEditTitle.Text = faction.Name;
            lblEditNote.Text = faction.Category + " • " + (faction.ThresholdsVerified ? "Verified 5.0 thresholds" : faction.ThresholdNote);
            cmbEditRank.Items.Clear();
            var ranks = db.GetRanks(faction);
            for (int i = 0; i < ranks.Count; i++)
            {
                int thr = db.GetThreshold(faction, i);
                cmbEditRank.Items.Add($"{i}: {ranks[i]} ({thr:N0})");
            }
            var st = RepDb.GetStanding(db, store, faction.Id);
            if (cmbEditRank.Items.Count > 0)
                cmbEditRank.SelectedIndex = Math.Max(0, Math.Min(cmbEditRank.Items.Count - 1, st.RankIndex));
            trkEditPct.Value = Math.Max(0, Math.Min(100, (int)Math.Round(st.ProgressPct)));
            lblEditPct.Text = trkEditPct.Value + "%";
            lblEditRep.Text = $"Estimated Rep: {st.EstimatedRep:N0}   (source: {st.Source})";
        }
        finally
        {
            suppressEditEvents = false;
        }
    }

    private void OnEditorValueChanged()
    {
        if (suppressEditEvents) return;
        var faction = lstFactions.SelectedItem as RepFaction;
        if (faction == null) return;
        int rankIdx = Math.Max(0, cmbEditRank.SelectedIndex);
        int pct = trkEditPct.Value;
        lblEditPct.Text = pct + "%";
        int est = RepDb.ComputeRepFromRankAndPct(db, faction, rankIdx, pct);
        lblEditRep.Text = $"Estimated Rep: {est:N0}   (unsaved)";
    }

    private void SaveCurrentEditorFaction()
    {
        var faction = lstFactions.SelectedItem as RepFaction;
        if (faction == null) return;
        int rankIdx = Math.Max(0, cmbEditRank.SelectedIndex);
        double pct = trkEditPct.Value;
        var st = RepDb.SetFromRankAndPct(db, store, faction.Id, rankIdx, pct, "manual");
        RepDb.SaveStandings(root, store);
        AppendScanLog($"Manual update: {faction.Name} -> {db.GetRankName(faction, st.RankIndex)} ({st.ProgressPct:F0}%, ~{st.EstimatedRep:N0} rep)");
        RefreshAll();
    }

    private void ClearCurrentEditorFaction()
    {
        var faction = lstFactions.SelectedItem as RepFaction;
        if (faction == null) return;
        store.Standings.Remove(faction.Id);
        RepDb.SaveStandings(root, store);
        AppendScanLog($"Cleared: {faction.Name}");
        RefreshAll();
    }

    // ==================== SCREENSHOT SCANNING ====================

    private async Task ScanFolderAsync()
    {
        using var dlg = new FolderBrowserDialog
        {
            Description = "Select folder containing mobiGlas Delphi REP screenshots (e.g. StarCitizen\\LIVE\\ScreenShots)"
        };
        string detected = RepDb.DetectScreenshotsFolder(settings.GameFolder);
        if (!string.IsNullOrEmpty(detected))
            dlg.SelectedPath = detected;

        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var files = Directory.GetFiles(dlg.SelectedPath)
            .Where(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                        f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                        f.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => File.GetLastWriteTimeUtc(f))
            .ToList();

        if (files.Count == 0)
        {
            lblScanStatus.Text = "No .jpg or .png images found in that folder.";
            return;
        }

        await RunBatchScanAsync(files);
    }

    private async Task ScanFilesDialogAsync()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Select Delphi REP Screenshot(s)",
            Filter = "Image Files (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png|All Files (*.*)|*.*",
            Multiselect = true
        };
        string detected = RepDb.DetectScreenshotsFolder(settings.GameFolder);
        if (!string.IsNullOrEmpty(detected))
            dlg.InitialDirectory = detected;

        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        await RunBatchScanAsync(dlg.FileNames);
    }

    private async Task PasteClipboardScreenshotAsync()
    {
        if (!Clipboard.ContainsImage())
        {
            lblScanStatus.Text = "Clipboard does not contain an image. Copy a Delphi screenshot first, then press Ctrl+V.";
            return;
        }
        lblScanStatus.Text = "Scanning clipboard screenshot...";
        using var img = Clipboard.GetImage();
        var scan = await WindowsOcrHelper.ScanImageAsync(img, "Clipboard", db);
        ApplyScanResults(new List<DelphiScanResult> { scan });
    }

    private void OnDragEnterFiles(object sender, DragEventArgs e)
    {
        if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            e.Effect = DragDropEffects.Copy;
    }

    private async void OnDragDropFiles(object sender, DragEventArgs e)
    {
        if (e.Data == null || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
        var dropped = e.Data.GetData(DataFormats.FileDrop) as string[];
        if (dropped == null || dropped.Length == 0) return;

        var files = new List<string>();
        foreach (string p in dropped)
        {
            if (Directory.Exists(p))
            {
                files.AddRange(Directory.GetFiles(p)
                    .Where(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                                f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                                f.EndsWith(".png", StringComparison.OrdinalIgnoreCase)));
            }
            else if (File.Exists(p))
            {
                files.Add(p);
            }
        }
        if (files.Count > 0)
            await RunBatchScanAsync(files);
    }

    private async Task RunBatchScanAsync(IEnumerable<string> files)
    {
        var list = files.ToList();
        lblScanStatus.Text = $"Scanning {list.Count} screenshot(s)...";
        var results = await WindowsOcrHelper.ScanFilesAsync(list, db);
        ApplyScanResults(results);
    }

    private void ApplyScanResults(List<DelphiScanResult> results)
    {
        int updated = 0;
        int skipped = 0;
        var lines = new List<string>();

        // Detect batch-level OCR engine/script errors and warn once instead of repeating per screenshot.
        var ocrErrors = results
            .Where(r => !string.IsNullOrWhiteSpace(r.OcrError))
            .Select(r => r.OcrError.Trim())
            .Distinct()
            .ToList();
        if (ocrErrors.Count > 0)
        {
            lines.Add("[OCR error] " + string.Join(" | ", ocrErrors));
            ShowBatchOcrWarning(ocrErrors, results.Count);
        }

        foreach (var r in results)
        {
            if (!r.Success)
            {
                skipped++;
                lines.Add($"[Skipped] {r.SourceFile}: {(string.IsNullOrWhiteSpace(r.Error) ? "not a Delphi REP screenshot" : r.Error)}");
                continue;
            }

            string factionId = r.MatchedFactionId;
            if (string.IsNullOrEmpty(factionId))
                factionId = PromptAssignFaction(r, batchOcrErrorAlreadyShown: ocrErrors.Count > 0);

            if (string.IsNullOrEmpty(factionId))
            {
                lines.Add($"[Unmatched] {r.SourceFile}: {r.ScanState} tile #{r.ActiveTileIndex}, bar {r.ProgressPct:F1}% (OCR: '{r.RawOcrHeader}' / '{r.RawOcrSubHeader}')");
                if (!string.IsNullOrWhiteSpace(r.OcrVariants))
                    lines.Add("    Header OCR tries: " + r.OcrVariants);
                skipped++;
                continue;
            }

            var st = RepDb.SetFromRankAndPct(db, store, factionId, r.ActiveTileIndex, r.ProgressPct, "scan");
            var f = db.FindFaction(factionId);
            string rankName = db.GetRankName(f, st.RankIndex);
            string tag = string.Equals(r.ScanState, "Maxed", StringComparison.OrdinalIgnoreCase)
                ? "[Maxed]"
                : (string.Equals(r.ScanState, "Unstarted", StringComparison.OrdinalIgnoreCase) ? "[Unstarted]" : "[OK]");
            lines.Add($"{tag} {f?.Name ?? factionId}: {rankName} ({st.ProgressPct:F1}% • ~{st.EstimatedRep:N0} rep) [{r.SourceFile}]");
            lines.Add($"    OCR: '{r.RawOcrHeader}' / '{r.RawOcrSubHeader}'" + (string.IsNullOrWhiteSpace(r.OcrVariantUsed) ? "" : "  matched via " + r.OcrVariantUsed));
            updated++;
        }

        if (updated > 0)
            RepDb.SaveStandings(root, store);

        if (WindowsOcrHelper.SaveDebugCrops)
            lines.Add("OCR debug crops: " + WindowsOcrHelper.DebugCropFolder);

        lblScanStatus.Text = $"Scan complete: {updated} faction(s) updated, {skipped} skipped." + (ocrErrors.Count > 0 ? " OCR error (see scan log)." : "");
        if (lines.Count == 0)
            lines.Add("No Delphi REP screenshots detected in selection.");
        txtScanLog.Text = string.Join(Environment.NewLine, lines);
        log?.Invoke("Rep", ocrErrors.Count > 0 ? "warn" : "info", lblScanStatus.Text);
        RefreshAll();
    }

    private void ShowBatchOcrWarning(List<string> ocrErrors, int totalFiles)
    {
        int w = ui.S(540);
        int collapsedH = ui.S(165);
        int detailsH = ui.S(145);
        int expandedH = collapsedH + detailsH + ui.S(12);

        using var form = new Form
        {
            Text = "Windows OCR Error",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(w, collapsedH),
            BackColor = UiTheme.Panel,
            ForeColor = UiTheme.Text,
            Font = ui.Body
        };

        var lbl = ui.MakeLabel(
            $"Windows OCR failed for this scan batch ({totalFiles} image{(totalFiles == 1 ? "" : "s")})." +
            Environment.NewLine +
            "You can still assign each faction manually next. Full error was also written to the scan log.",
            muted: false,
            ui.Small);
        lbl.Location = new Point(14, 14);
        lbl.Size = new Size(w - 28, ui.S(54));
        lbl.AutoSize = false;

        var btnDetails = ui.MakeButton("Show Details ▸", primary: false, 130, 28);
        btnDetails.Location = new Point(14, ui.S(76));

        var txtDetails = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            WordWrap = true,
            ScrollBars = ScrollBars.Vertical,
            Location = new Point(14, ui.S(112)),
            Size = new Size(w - 28, detailsH),
            BackColor = UiTheme.Bg,
            ForeColor = UiTheme.Text,
            Font = ui.Small,
            BorderStyle = BorderStyle.FixedSingle,
            Visible = false,
            Text = string.Join(Environment.NewLine + Environment.NewLine, ocrErrors)
        };

        var ok = ui.MakeButton("Continue", primary: true, 108, 30);
        ok.Location = new Point(w - ui.S(122), collapsedH - ui.S(42));
        ok.DialogResult = DialogResult.OK;

        bool expanded = false;
        btnDetails.Click += (_, _) =>
        {
            expanded = !expanded;
            txtDetails.Visible = expanded;
            btnDetails.Text = expanded ? "Hide Details ▾" : "Show Details ▸";
            int newH = expanded ? expandedH : collapsedH;
            form.ClientSize = new Size(w, newH);
            ok.Location = new Point(w - ui.S(122), newH - ui.S(42));
        };

        form.Controls.AddRange(new Control[] { lbl, btnDetails, txtDetails, ok });
        form.AcceptButton = ok;
        form.CancelButton = ok;
        form.ShowDialog(this);
    }

    private string PromptAssignFaction(DelphiScanResult scan, bool batchOcrErrorAlreadyShown = false)
    {
        int w = ui.S(560);
        int collapsedH = ui.S(215);
        int detailsH = ui.S(145);
        int expandedH = collapsedH + detailsH + ui.S(12);

        using var form = new Form
        {
            Text = "Assign Faction for Scanned Screenshot",
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(w, collapsedH),
            BackColor = UiTheme.Panel,
            ForeColor = UiTheme.Text,
            Font = ui.Body
        };

        string summaryLine = !string.IsNullOrWhiteSpace(scan.OcrError)
            ? (batchOcrErrorAlreadyShown
                ? "Pick the faction for this screenshot (OCR failed for this batch — see Details)."
                : "Couldn't read the faction name automatically (OCR error — see Details).")
            : "Couldn't match the faction name automatically (see Details). Pick the faction:";

        var lbl = ui.MakeLabel(
            $"File: {scan.SourceFile}  •  Active tile #{scan.ActiveTileIndex} ({scan.ProgressPct:F1}% fill)" +
            Environment.NewLine + summaryLine,
            muted: false,
            ui.Small);
        lbl.Location = new Point(14, 14);
        lbl.Size = new Size(w - 28, ui.S(48));
        lbl.AutoSize = false;

        var cmb = ui.MakeComboBox();
        cmb.Location = new Point(14, ui.S(68));
        cmb.Width = w - 28;
        foreach (var f in db.Factions)
            cmb.Items.Add(f);
        cmb.DisplayMember = "Name";
        if (cmb.Items.Count > 0) cmb.SelectedIndex = 0;

        var details = new StringBuilder();
        details.AppendLine($"Header OCR: '{scan.RawOcrHeader}'");
        details.AppendLine($"Sub-header OCR: '{scan.RawOcrSubHeader}'");
        if (!string.IsNullOrWhiteSpace(scan.OcrVariants))
            details.AppendLine("Header tries: " + scan.OcrVariants);
        if (!string.IsNullOrWhiteSpace(scan.OcrError))
            details.AppendLine("OCR error: " + scan.OcrError);

        var btnDetails = ui.MakeButton("Show Details ▸", primary: false, 130, 28);
        btnDetails.Location = new Point(14, ui.S(112));

        var txtDetails = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            WordWrap = true,
            ScrollBars = ScrollBars.Vertical,
            Location = new Point(14, ui.S(148)),
            Size = new Size(w - 28, detailsH),
            BackColor = UiTheme.Bg,
            ForeColor = UiTheme.Text,
            Font = ui.Small,
            BorderStyle = BorderStyle.FixedSingle,
            Visible = false,
            Text = details.ToString().TrimEnd()
        };

        var ok = ui.MakeButton("Assign", primary: true, 100, 30);
        ok.Location = new Point(w - ui.S(222), collapsedH - ui.S(44));
        ok.DialogResult = DialogResult.OK;

        var cancel = ui.MakeButton("Skip", primary: false, 96, 30);
        cancel.Location = new Point(w - ui.S(114), collapsedH - ui.S(44));
        cancel.DialogResult = DialogResult.Cancel;

        bool expanded = false;
        btnDetails.Click += (_, _) =>
        {
            expanded = !expanded;
            txtDetails.Visible = expanded;
            btnDetails.Text = expanded ? "Hide Details ▾" : "Show Details ▸";
            int newH = expanded ? expandedH : collapsedH;
            form.ClientSize = new Size(w, newH);
            ok.Location = new Point(w - ui.S(222), newH - ui.S(44));
            cancel.Location = new Point(w - ui.S(114), newH - ui.S(44));
        };

        form.Controls.AddRange(new Control[] { lbl, cmb, btnDetails, txtDetails, ok, cancel });
        form.AcceptButton = ok;
        form.CancelButton = cancel;

        if (form.ShowDialog(this) == DialogResult.OK && cmb.SelectedItem is RepFaction chosen)
            return chosen.Id;
        return "";
    }

    private void PollGameLog()
    {
        if (!settings.RepLiveLogTracking) return;
        var matches = logWatcher.PollNewCompletions(settings.GameFolder, db);
        UpdateLiveLogStatus();
        string err = logWatcher.LastError ?? "";
        if (err != lastLoggedWatcherError)
        {
            if (err.Length > 0)
            {
                AppendScanLog("[Game.log] " + err);
                log?.Invoke("Rep", "warn", "Game.log tracker: " + err);
            }
            else if (lastLoggedWatcherError.Length > 0)
            {
                AppendScanLog("[Game.log] " + logWatcher.StatusText);
            }
            lastLoggedWatcherError = err;
        }
        if (matches.Count == 0) return;

        foreach (var m in matches)
            ApplyContractCompleted(m.Contract, "game-log");
    }

    private void UpdateLiveLogStatus()
    {
        if (lblLiveLogStatus == null) return;
        if (!settings.RepLiveLogTracking)
        {
            lblLiveLogStatus.Text = "Live log tracking off";
            lblLiveLogStatus.ForeColor = UiTheme.Muted;
            return;
        }
        string live = RepDb.DetectStarCitizenLiveFolder(settings.GameFolder);
        if (string.IsNullOrEmpty(live))
        {
            lblLiveLogStatus.Text = "Game.log not found (set Game Folder in Settings)";
            lblLiveLogStatus.ForeColor = UiTheme.Amber;
        }
        else
        {
            string path = string.IsNullOrEmpty(logWatcher.CurrentLogPath) ? Path.Combine(live, "Game.log") : logWatcher.CurrentLogPath;
            string last = string.IsNullOrWhiteSpace(logWatcher.LastLineRead) ? "(no new lines yet)" : logWatcher.LastLineRead;
            if (last.Length > 110) last = last.Substring(0, 110) + "…";
            lblLiveLogStatus.Text = "Watching " + path + "   |   Last line: " + last + "   |   Completions: " + logWatcher.CompletionsDetected;
            lblLiveLogStatus.ForeColor = UiTheme.Green;
        }
        if (!string.IsNullOrEmpty(logWatcher.LastError) && settings.RepLiveLogTracking)
        {
            lblLiveLogStatus.Text = logWatcher.StatusText + (string.IsNullOrEmpty(logWatcher.CurrentLogPath) ? "" : "   |   " + logWatcher.CurrentLogPath);
            lblLiveLogStatus.ForeColor = UiTheme.Amber;
        }
    }

    private void ApplyContractCompleted(RepContract contract, string source)
    {
        if (contract == null || contract.Rewards == null) return;
        var parts = new List<string>();
        foreach (var rw in contract.Rewards)
        {
            var st = RepDb.AddRep(db, store, rw.FactionId, rw.Rep, source);
            var f = db.FindFaction(rw.FactionId);
            parts.Add($"+{rw.Rep} {f?.Name ?? rw.FactionId} ({st.EstimatedRep:N0})");
        }
        if (source == "game-log") store.AutoLogRunsLogged++;
        else store.ManualRunsLogged++;

        RepDb.SaveStandings(root, store);
        string msg = $"[{source}] Completed '{contract.Name}': " + string.Join(", ", parts);
        AppendScanLog(msg);
        log?.Invoke("Rep", "info", msg);
        RefreshAll();
    }

    private void AppendScanLog(string line)
    {
        if (txtScanLog == null) return;
        string stamp = DateTime.Now.ToString("HH:mm:ss");
        string entry = $"[{stamp}] {line}";
        txtScanLog.Text = string.IsNullOrEmpty(txtScanLog.Text)
            ? entry
            : entry + Environment.NewLine + txtScanLog.Text;
    }

    // ==================== SUBTAB 2: MISSIONS ====================

    private Panel BuildMissionsPage()
    {
        var page = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, Padding = new Padding(12) };

        var filterBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = UiTheme.Panel,
            Padding = new Padding(8, 8, 8, 8),
            WrapContents = true
        };

        txtMissionSearch = ui.MakeTextBox();
        txtMissionSearch.Width = ui.S(170);
        txtMissionSearch.PlaceholderText = "Search missions...";
        txtMissionSearch.Margin = new Padding(0, 2, 8, 4);
        txtMissionSearch.TextChanged += (_, _) => RefreshMissionsList();

        cmbMissionFaction = ui.MakeComboBox();
        cmbMissionFaction.Width = ui.S(180);
        cmbMissionFaction.Margin = new Padding(0, 2, 8, 4);
        cmbMissionFaction.SelectedIndexChanged += (_, _) => RefreshMissionsList();

        cmbMissionBoard = ui.MakeComboBox();
        cmbMissionBoard.Width = ui.S(120);
        cmbMissionBoard.Margin = new Padding(0, 2, 8, 4);
        cmbMissionBoard.Items.AddRange(new object[] { "All Tabs", "Local", "Regional", "Global", "Intra-System" });
        cmbMissionBoard.SelectedIndex = 0;
        cmbMissionBoard.SelectedIndexChanged += (_, _) => RefreshMissionsList();

        cmbMissionShip = ui.MakeComboBox();
        cmbMissionShip.Width = ui.S(110);
        cmbMissionShip.Margin = new Padding(0, 2, 8, 4);
        cmbMissionShip.Items.AddRange(new object[] { "All Ships", "Small", "Medium", "Large" });
        cmbMissionShip.SelectedIndex = 0;
        cmbMissionShip.SelectedIndexChanged += (_, _) => RefreshMissionsList();

        chkMissionUnlocked = ui.MakeCheck("Unlocked for me", false);
        chkMissionUnlocked.Margin = new Padding(4, 5, 8, 4);
        chkMissionUnlocked.CheckedChanged += (_, _) => RefreshMissionsList();

        chkMissionDualRep = ui.MakeCheck("Dual-Rep only", false);
        chkMissionDualRep.Margin = new Padding(4, 5, 8, 4);
        chkMissionDualRep.CheckedChanged += (_, _) => RefreshMissionsList();

        filterBar.Controls.AddRange(new Control[]
        {
            txtMissionSearch, cmbMissionFaction, cmbMissionBoard, cmbMissionShip,
            chkMissionUnlocked, chkMissionDualRep
        });

        lblMissionCount = ui.MakeLabel("", muted: true, ui.Small);
        lblMissionCount.Dock = DockStyle.Top;
        lblMissionCount.Padding = new Padding(2, 6, 2, 6);

        txtMissionSearch.PlaceholderText = "Search title, faction, guild...";
        txtMissionSearch.Width = ui.S(210);

        gridMissions = new MissionGrid
        {
            Dock = DockStyle.Fill,
            VirtualMode = true,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AllowUserToOrderColumns = false,
            RowHeadersVisible = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoGenerateColumns = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = UiTheme.Bg,
            BorderStyle = BorderStyle.None,
            GridColor = UiTheme.Border,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            EnableHeadersVisualStyles = false,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = Math.Max(30, ui.S(30)),
            ScrollBars = ScrollBars.Vertical,
            ShowCellToolTips = true,
            Font = ui.Small
        };
        gridMissions.ColumnHeadersDefaultCellStyle.BackColor = UiTheme.PanelHi;
        gridMissions.ColumnHeadersDefaultCellStyle.ForeColor = UiTheme.Accent;
        gridMissions.ColumnHeadersDefaultCellStyle.SelectionBackColor = UiTheme.PanelHi;
        gridMissions.ColumnHeadersDefaultCellStyle.SelectionForeColor = UiTheme.Accent;
        gridMissions.ColumnHeadersDefaultCellStyle.Font = ui.Bold;
        gridMissions.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 4, 0);
        gridMissions.DefaultCellStyle.BackColor = UiTheme.Panel;
        gridMissions.DefaultCellStyle.ForeColor = UiTheme.Text;
        gridMissions.DefaultCellStyle.SelectionBackColor = UiTheme.PanelHi;
        gridMissions.DefaultCellStyle.SelectionForeColor = UiTheme.Text;
        gridMissions.DefaultCellStyle.Padding = new Padding(6, 0, 4, 0);
        gridMissions.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(18, 21, 26);
        gridMissions.AlternatingRowsDefaultCellStyle.SelectionBackColor = UiTheme.PanelHi;
        gridMissions.RowTemplate.Height = Math.Max(28, ui.S(28));

        gridMissions.Columns.Add(MakeMissionColumn("Contract", 250));
        gridMissions.Columns.Add(MakeMissionColumn("Faction / Guild", 140));
        gridMissions.Columns.Add(MakeMissionColumn("Rep Gain", 170));
        gridMissions.Columns.Add(MakeMissionColumn("Unlock", 170));
        gridMissions.Columns.Add(MakeMissionColumn("Board / Type", 120));
        gridMissions.Columns.Add(MakeMissionColumn("aUEC Payout", 130));
        var runCol = new DataGridViewButtonColumn
        {
            HeaderText = "",
            Name = "run",
            Text = "+1 Run",
            UseColumnTextForButtonValue = true,
            FlatStyle = FlatStyle.Flat,
            FillWeight = 70,
            MinimumWidth = 70,
            SortMode = DataGridViewColumnSortMode.NotSortable
        };
        runCol.DefaultCellStyle.BackColor = UiTheme.PanelHi;
        runCol.DefaultCellStyle.ForeColor = UiTheme.Accent;
        runCol.DefaultCellStyle.SelectionBackColor = UiTheme.PanelHi;
        runCol.DefaultCellStyle.SelectionForeColor = UiTheme.Accent;
        runCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        gridMissions.Columns.Add(runCol);

        gridMissions.CellValueNeeded += OnMissionCellValueNeeded;
        gridMissions.CellFormatting += OnMissionCellFormatting;
        gridMissions.CellToolTipTextNeeded += OnMissionCellToolTip;
        gridMissions.CellContentClick += OnMissionCellContentClick;
        gridMissions.CellClick += OnMissionCellClick;
        gridMissions.ColumnHeaderMouseClick += OnMissionColumnHeaderClick;
        gridMissions.SelectionChanged += (_, _) => { UpdateMissionSelectionLabel(); UpdateMissionDetailPanel(); };
        gridMissions.DataError += (_, e) => { e.ThrowException = false; };

        var actionBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = UiTheme.Panel,
            Padding = new Padding(8, 6, 8, 6),
            WrapContents = true
        };
        btnMissionLogRun = ui.MakeButton("+1 Run (selected)", primary: true, 150, 30);
        btnMissionLogRun.Margin = new Padding(0, 0, 8, 0);
        btnMissionLogRun.Click += (_, _) => LogSelectedMissionRun();
        btnDetailToggle = ui.MakeButton("Show Details", primary: false, 118, 30);
        btnDetailToggle.Margin = new Padding(0, 0, 10, 0);
        btnDetailToggle.Click += (_, _) => ToggleMissionDetailPanel(!missionDetailOpen);
        lblMissionSelected = ui.MakeLabel("Click a contract row for full details & SCMDB link, or click +1 Run.", muted: true, ui.Small);
        lblMissionSelected.Margin = new Padding(0, 7, 0, 0);
        actionBar.Controls.Add(btnMissionLogRun);
        actionBar.Controls.Add(btnDetailToggle);
        actionBar.Controls.Add(lblMissionSelected);

        pnlMissionDetail = BuildMissionDetailPanel();

        page.Controls.Add(gridMissions);
        page.Controls.Add(pnlMissionDetail);
        page.Controls.Add(actionBar);
        page.Controls.Add(lblMissionCount);
        page.Controls.Add(filterBar);
        PopulateFilterDropdowns();
        return page;
    }

    private void PopulateFilterDropdowns()
    {
        if (cmbMissionFaction != null)
        {
            cmbMissionFaction.Items.Clear();
            cmbMissionFaction.Items.Add("All Factions");
            foreach (var f in db.Factions)
                cmbMissionFaction.Items.Add(f);
            cmbMissionFaction.DisplayMember = "Name";
            cmbMissionFaction.SelectedIndex = 0;
        }

        if (cmbPreset != null)
        {
            cmbPreset.Items.Clear();
            foreach (var p in db.GoalPresets)
                cmbPreset.Items.Add(p);
            cmbPreset.DisplayMember = "Name";
            if (cmbPreset.Items.Count > 0) cmbPreset.SelectedIndex = 0;
            PopulateRoutesForSelectedPreset();
        }

        if (cmbCustomFaction != null)
        {
            cmbCustomFaction.Items.Clear();
            foreach (var f in db.Factions)
                cmbCustomFaction.Items.Add(f);
            cmbCustomFaction.DisplayMember = "Name";
            if (cmbCustomFaction.Items.Count > 0) cmbCustomFaction.SelectedIndex = 0;
            PopulateCustomRanks();
        }
    }

    private DataGridViewTextBoxColumn MakeMissionColumn(string header, int weight)
    {
        return new DataGridViewTextBoxColumn
        {
            HeaderText = header,
            FillWeight = weight,
            SortMode = DataGridViewColumnSortMode.NotSortable,
            ReadOnly = true
        };
    }

    private bool FactionTextMatches(string factionId, string q)
    {
        if (string.IsNullOrEmpty(factionId)) return false;
        if (factionId.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        var f = db.FindFaction(factionId);
        if (f == null) return false;
        if (!string.IsNullOrEmpty(f.Name) && f.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (!string.IsNullOrEmpty(f.Category) && f.Category.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    private string FactionName(string factionId)
    {
        var f = db.FindFaction(factionId);
        return f?.Name ?? factionId ?? "";
    }

    private string RewardsText(RepContract c)
    {
        if (c?.Rewards == null || c.Rewards.Count == 0) return "+0 rep";
        return string.Join("   •   ", c.Rewards.Select(rw => $"+{rw.Rep:N0} {FactionName(rw.FactionId)}"));
    }

    private void RefreshMissionsList()
    {
        RefreshMissionsList(scrollToTop: false);
    }

    private void RefreshMissionsList(bool scrollToTop)
    {
        if (gridMissions == null) return;
        string q = (txtMissionSearch?.Text ?? "").Trim();
        var selectedFaction = cmbMissionFaction?.SelectedItem as RepFaction;
        string board = cmbMissionBoard?.SelectedIndex > 0 ? cmbMissionBoard.SelectedItem.ToString() : "";
        string ship = cmbMissionShip?.SelectedIndex > 0 ? cmbMissionShip.SelectedItem.ToString() : "";
        bool onlyUnlocked = chkMissionUnlocked?.Checked == true;
        bool onlyDual = chkMissionDualRep?.Checked == true;

        string keepId = SelectedMissionContract()?.Id;

        var filtered = db.Contracts.Where(c =>
        {
            if (c == null) return false;
            if (!string.IsNullOrEmpty(q))
            {
                bool hit = (c.Name ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                           (c.Location ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                           (c.CargoNote ?? "").IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                           FactionTextMatches(c.BoardFactionId, q) ||
                           FactionTextMatches(c.UnlockFactionId, q);
                if (!hit && c.Rewards != null)
                {
                    foreach (var rw in c.Rewards)
                    {
                        if (FactionTextMatches(rw.FactionId, q)) { hit = true; break; }
                    }
                }
                if (!hit) return false;
            }
            if (selectedFaction != null)
            {
                bool matchesFaction = string.Equals(c.BoardFactionId, selectedFaction.Id, StringComparison.OrdinalIgnoreCase) ||
                                      c.RepFor(selectedFaction.Id) > 0 ||
                                      (c.Rewards != null && c.Rewards.Any(rw => string.Equals(rw.FactionId, selectedFaction.Id, StringComparison.OrdinalIgnoreCase)));
                if (!matchesFaction) return false;
            }
            if (!string.IsNullOrEmpty(board) && !string.Equals(c.BoardTab, board, StringComparison.OrdinalIgnoreCase))
                return false;
            if (!string.IsNullOrEmpty(ship) &&
                !string.Equals(c.ShipClass, ship, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(c.ShipClass, "Any", StringComparison.OrdinalIgnoreCase))
                return false;
            if (onlyDual && !c.IsDualRep)
                return false;
            if (onlyUnlocked && !IsContractUnlocked(c))
                return false;
            return true;
        }).ToList();

        lblMissionCount.Text = $"Showing {filtered.Count} of {db.Contracts.Count} contracts  (use the row's '+1 Run' button, or select a row and click '+1 Run (selected)')";

        // Virtual grid: rows are data only, so the handle count stays constant no matter how many contracts match.
        gridMissions.RowCount = 0;
        missionRows.Clear();
        missionRows.AddRange(MissionSort.Sort(filtered, missionSortColumn, missionSortDescending, FactionName));
        gridMissions.RowCount = missionRows.Count;

        if (missionRows.Count > 0)
        {
            int idx = 0;
            if (!scrollToTop && keepId != null)
            {
                int found = missionRows.FindIndex(c => string.Equals(c.Id, keepId, StringComparison.OrdinalIgnoreCase));
                if (found >= 0) idx = found;
            }
            gridMissions.ClearSelection();
            gridMissions.Rows[idx].Selected = true;
            try { gridMissions.CurrentCell = gridMissions.Rows[idx].Cells[0]; } catch { }
            if (scrollToTop)
            {
                // Header sort reorders the rows, so snap the view back to the first row
                // instead of following the previously selected contract down the list.
                try
                {
                    if (gridMissions.IsHandleCreated && gridMissions.DisplayedRowCount(false) >= 0)
                        gridMissions.FirstDisplayedScrollingRowIndex = 0;
                }
                catch { }
            }
        }
        gridMissions.Invalidate();
        UpdateMissionSelectionLabel();
    }

    private void OnMissionColumnHeaderClick(object sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.ColumnIndex < 0 || e.ColumnIndex >= MissionSort.SortableColumnCount) return;
        (missionSortColumn, missionSortDescending) = MissionSort.NextState(missionSortColumn, missionSortDescending, e.ColumnIndex);
        UpdateMissionHeaderArrows();
        RefreshMissionsList(scrollToTop: true);
    }

    private void UpdateMissionHeaderArrows()
    {
        if (gridMissions == null) return;
        for (int i = 0; i < missionHeaderTexts.Length && i < gridMissions.Columns.Count; i++)
        {
            bool active = (int)missionSortColumn == i;
            gridMissions.Columns[i].HeaderText = missionHeaderTexts[i] + (active ? " " + MissionSort.Arrow(missionSortDescending) : "");
        }
    }

    private RepContract SelectedMissionContract()
    {
        if (gridMissions == null) return null;
        int idx = -1;
        if (gridMissions.SelectedRows.Count > 0) idx = gridMissions.SelectedRows[0].Index;
        else if (gridMissions.CurrentCell != null) idx = gridMissions.CurrentCell.RowIndex;
        if (idx < 0 || idx >= missionRows.Count) return null;
        return missionRows[idx];
    }

    private void UpdateMissionSelectionLabel()
    {
        if (lblMissionSelected == null) return;
        var c = SelectedMissionContract();
        if (c == null)
        {
            lblMissionSelected.Text = "Select a contract row, then click +1 Run (or use the +1 Run button on the row).";
            lblMissionSelected.ForeColor = UiTheme.Muted;
            return;
        }
        lblMissionSelected.Text = $"Selected: {c.Name}   —   {RewardsText(c)}";
        lblMissionSelected.ForeColor = UiTheme.Text;
    }

    private void LogSelectedMissionRun()
    {
        var c = SelectedMissionContract();
        if (c == null) return;
        ApplyContractCompleted(c, "manual-run");
    }

    private void OnMissionCellValueNeeded(object sender, DataGridViewCellValueEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= missionRows.Count) return;
        var c = missionRows[e.RowIndex];
        switch (e.ColumnIndex)
        {
            case 0:
                e.Value = c.Name;
                break;
            case 1:
                e.Value = FactionName(c.BoardFactionId);
                break;
            case 2:
                e.Value = RewardsText(c);
                break;
            case 3:
                e.Value = IsContractUnlocked(c)
                    ? $"Unlocked ({c.UnlockRankName})"
                    : $"Locked — {c.UnlockMinRep:N0} rep ({c.UnlockRankName})";
                break;
            case 4:
                e.Value = $"[{c.BoardTab}] [{c.ShipClass}]" + (c.IsDualRep ? " [DUAL-REP]" : "");
                break;
            case 5:
                e.Value = MissionLinks.PayoutRangeText(c);
                break;
            case 6:
                e.Value = "+1 Run";
                break;
        }
    }

    private void OnMissionCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= missionRows.Count) return;
        var c = missionRows[e.RowIndex];
        if (e.ColumnIndex == 2)
            e.CellStyle.ForeColor = MintGreen;
        else if (e.ColumnIndex == 3 && !IsContractUnlocked(c))
            e.CellStyle.ForeColor = UiTheme.Amber;
        else if (e.ColumnIndex == 4 && c.IsDualRep)
            e.CellStyle.ForeColor = UiTheme.Accent;
        else if (e.ColumnIndex == 5)
            e.CellStyle.ForeColor = MissionLinks.PayoutSortKey(c) < 0 ? UiTheme.Muted : UiTheme.Text;
    }

    private void OnMissionCellToolTip(object sender, DataGridViewCellToolTipTextNeededEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= missionRows.Count) return;
        var c = missionRows[e.RowIndex];
        string unlockText = IsContractUnlocked(c)
            ? $"Unlocked ({c.UnlockRankName})"
            : $"Locked — {c.UnlockMinRep:N0} rep ({c.UnlockRankName})";
        var parts = new List<string> { c.Name, FactionName(c.BoardFactionId) + "   —   " + RewardsText(c), "Unlock: " + unlockText, "Board / Type: " + MissionSort.BoardTypeText(c), "aUEC payout: " + MissionLinks.PayoutRangeText(c) };
        if (!string.IsNullOrWhiteSpace(c.Location)) parts.Add(c.Location);
        if (!string.IsNullOrWhiteSpace(c.CargoNote)) parts.Add(c.CargoNote);
        if (!string.IsNullOrWhiteSpace(c.Warning)) parts.Add("Note: " + c.Warning);
        e.ToolTipText = string.Join(Environment.NewLine, parts);
    }

    private Panel BuildMissionDetailPanel()
    {
        var pnl = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = Math.Max(235, ui.S(235)),
            BackColor = UiTheme.Panel,
            Padding = new Padding(12, 8, 12, 8),
            Visible = false
        };

        var headerRow = new Panel
        {
            Dock = DockStyle.Top,
            Height = Math.Max(32, ui.S(32)),
            BackColor = UiTheme.Panel
        };

        var btnHide = ui.MakeButton("Hide", primary: false, 68, 26);
        btnHide.Dock = DockStyle.Right;
        btnHide.Click += (_, _) => ToggleMissionDetailPanel(false);

        var spacer = new Panel { Dock = DockStyle.Right, Width = 6, BackColor = UiTheme.Panel };

        btnDetailScmdb = ui.MakeButton("Open on SCMDB", primary: true, 134, 26);
        btnDetailScmdb.Dock = DockStyle.Right;
        btnDetailScmdb.Click += (_, _) => OpenSelectedOnScmdb();

        lblDetailTitle = ui.MakeLabel("", muted: false, ui.Name12);
        lblDetailTitle.Dock = DockStyle.Fill;
        lblDetailTitle.AutoEllipsis = true;
        lblDetailTitle.TextAlign = ContentAlignment.MiddleLeft;

        headerRow.Controls.Add(lblDetailTitle);
        headerRow.Controls.Add(btnDetailScmdb);
        headerRow.Controls.Add(spacer);
        headerRow.Controls.Add(btnHide);

        lblDetailMeta = ui.MakeLabel("", muted: true, ui.Small);
        lblDetailMeta.Dock = DockStyle.Top;
        lblDetailMeta.AutoSize = false;
        lblDetailMeta.Height = Math.Max(20, ui.S(20));
        lblDetailMeta.AutoEllipsis = true;

        lblDetailRepUnlock = ui.MakeLabel("", muted: false, ui.Small);
        lblDetailRepUnlock.Dock = DockStyle.Top;
        lblDetailRepUnlock.AutoSize = false;
        lblDetailRepUnlock.Height = Math.Max(20, ui.S(20));
        lblDetailRepUnlock.ForeColor = MintGreen;
        lblDetailRepUnlock.AutoEllipsis = true;

        lblDetailLocation = ui.MakeLabel("", muted: true, ui.Small);
        lblDetailLocation.Dock = DockStyle.Top;
        lblDetailLocation.AutoSize = false;
        lblDetailLocation.Height = Math.Max(20, ui.S(20));
        lblDetailLocation.AutoEllipsis = true;

        lblDetailNotes = ui.MakeLabel("", muted: true, ui.Small);
        lblDetailNotes.Dock = DockStyle.Top;
        lblDetailNotes.AutoSize = false;
        lblDetailNotes.Height = Math.Max(20, ui.S(20));
        lblDetailNotes.AutoEllipsis = true;

        txtDetailDesc = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = UiTheme.Bg,
            ForeColor = UiTheme.Text,
            Font = ui.Small
        };

        pnl.Controls.Add(txtDetailDesc);
        pnl.Controls.Add(lblDetailNotes);
        pnl.Controls.Add(lblDetailLocation);
        pnl.Controls.Add(lblDetailRepUnlock);
        pnl.Controls.Add(lblDetailMeta);
        pnl.Controls.Add(headerRow);
        return pnl;
    }

    private void ToggleMissionDetailPanel(bool open)
    {
        missionDetailOpen = open;
        if (pnlMissionDetail != null)
            pnlMissionDetail.Visible = open && SelectedMissionContract() != null;
        if (btnDetailToggle != null)
            btnDetailToggle.Text = missionDetailOpen ? "Hide Details" : "Show Details";
        if (open)
            UpdateMissionDetailPanel();
    }

    private void OnMissionCellClick(object sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= missionRows.Count) return;
        if (e.ColumnIndex == 6) return; // +1 Run button handles itself
        if (!missionDetailOpen)
            ToggleMissionDetailPanel(true);
        else
            UpdateMissionDetailPanel();
    }

    private void UpdateMissionDetailPanel()
    {
        if (pnlMissionDetail == null) return;
        var c = SelectedMissionContract();
        if (c == null)
        {
            pnlMissionDetail.Visible = false;
            return;
        }
        pnlMissionDetail.Visible = missionDetailOpen;
        if (!missionDetailOpen) return;

        var badges = new List<string>();
        if (!string.IsNullOrWhiteSpace(c.Legality)) badges.Add(c.Legality);
        if (c.HasCombat) badges.Add("Combat");
        if (!c.Shareable) badges.Add("Solo");
        if (!c.Repeatable) badges.Add("One-Time");
        string badgeStr = badges.Count > 0 ? "  [" + string.Join(" • ", badges) + "]" : "";
        lblDetailTitle.Text = (c.Name ?? "") + badgeStr;

        var meta = new List<string>();
        string fac = FactionName(c.BoardFactionId);
        if (!string.IsNullOrWhiteSpace(fac)) meta.Add("Faction: " + fac);
        if (!string.IsNullOrWhiteSpace(c.MissionGiver) && !string.Equals(c.MissionGiver, fac, StringComparison.OrdinalIgnoreCase))
            meta.Add("Giver: " + c.MissionGiver);
        if (!string.IsNullOrWhiteSpace(c.MissionType)) meta.Add("Type: " + c.MissionType);
        if (!string.IsNullOrWhiteSpace(c.BoardTab)) meta.Add("Board: " + c.BoardTab);
        if (!string.IsNullOrWhiteSpace(c.ShipClass)) meta.Add("Ship: " + c.ShipClass);
        string pay = c.GetPayText();
        if (!string.IsNullOrWhiteSpace(pay)) meta.Add("Pay: " + pay);
        if (c.TimeLimitMinutes > 0) meta.Add($"Time: {c.TimeLimitMinutes}m");
        if (!string.IsNullOrWhiteSpace(c.Cooldown)) meta.Add("Cooldown: " + c.Cooldown);
        lblDetailMeta.Text = string.Join("   |   ", meta);

        string unlockText = IsContractUnlocked(c)
            ? (string.IsNullOrWhiteSpace(c.UnlockRankName) ? "Unlocked" : $"Unlocked ({c.UnlockRankName})")
            : $"Locked — requires {c.UnlockMinRep:N0} rep" + (string.IsNullOrWhiteSpace(c.UnlockRankName) ? "" : $" ({c.UnlockRankName})");
        lblDetailRepUnlock.Text = "Rep: " + RewardsText(c) + "   |   " + unlockText;

        lblDetailLocation.Text = string.IsNullOrWhiteSpace(c.Location) ? "Location: —" : "Location: " + c.Location;

        var noteBits = new List<string>();
        if (!string.IsNullOrWhiteSpace(c.ChainInfo)) noteBits.Add(c.ChainInfo);
        if (!string.IsNullOrWhiteSpace(c.CargoNote)) noteBits.Add(c.CargoNote);
        if (!string.IsNullOrWhiteSpace(c.Warning)) noteBits.Add("Note: " + c.Warning);
        lblDetailNotes.Text = noteBits.Count > 0 ? string.Join("   •   ", noteBits) : "";
        lblDetailNotes.Visible = noteBits.Count > 0;

        string desc = string.IsNullOrWhiteSpace(c.Description)
            ? "(No mission briefing text listed in the Wiki API for this contract.)"
            : c.Description.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
        var pool = MissionLinks.BlueprintPoolFor(c, game?.Recipes?.All);
        var poolLines = new List<string>();
        if (pool.Count == 0)
        {
            poolLines.Add("Blueprint pool: none listed for this contract.");
        }
        else
        {
            poolLines.Add($"Blueprint pool ({pool.Count} blueprint{(pool.Count == 1 ? "" : "s")} this contract can drop):");
            foreach (string bp in pool)
            {
                string chance = MissionLinks.PoolChanceText(c, bp);
                poolLines.Add("  • " + bp + (chance == "" ? "" : "  (" + chance + ")"));
            }
        }
        txtDetailDesc.Text = "aUEC payout: " + MissionLinks.PayoutRangeText(c) + Environment.NewLine
            + string.Join(Environment.NewLine, poolLines) + Environment.NewLine + Environment.NewLine + desc;
    }

    /// <summary>
    /// Opens Rep -> Missions and selects one contract (used by the Blueprints tab contract links).
    /// Filters that would hide the contract are cleared so the row is always visible.
    /// </summary>
    public bool ShowMissionContract(string contractId)
    {
        if (string.IsNullOrWhiteSpace(contractId)) return false;
        var target = db.Contracts.FirstOrDefault(c => c != null && string.Equals(c.Id, contractId, StringComparison.OrdinalIgnoreCase));
        if (target == null) return false;
        ShowSubTab("missions");
        bool visible = missionRows.Any(c => string.Equals(c.Id, target.Id, StringComparison.OrdinalIgnoreCase));
        if (!visible)
        {
            if (txtMissionSearch != null) txtMissionSearch.Text = "";
            if (cmbMissionFaction != null && cmbMissionFaction.Items.Count > 0) cmbMissionFaction.SelectedIndex = 0;
            if (cmbMissionBoard != null) cmbMissionBoard.SelectedIndex = 0;
            if (cmbMissionShip != null) cmbMissionShip.SelectedIndex = 0;
            if (chkMissionUnlocked != null) chkMissionUnlocked.Checked = false;
            if (chkMissionDualRep != null) chkMissionDualRep.Checked = false;
            RefreshMissionsList();
        }
        int idx = missionRows.FindIndex(c => string.Equals(c.Id, target.Id, StringComparison.OrdinalIgnoreCase));
        if (idx < 0) return false;
        gridMissions.ClearSelection();
        gridMissions.Rows[idx].Selected = true;
        try { gridMissions.CurrentCell = gridMissions.Rows[idx].Cells[0]; } catch { }
        try { gridMissions.FirstDisplayedScrollingRowIndex = Math.Max(0, idx - 3); } catch { }
        ToggleMissionDetailPanel(true);
        gridMissions.Focus();
        return true;
    }

    private void OpenSelectedOnScmdb()
    {
        var c = SelectedMissionContract();
        if (c == null) return;
        string url = c.GetScmdbUrl();
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            log?.Invoke("Rep", "warn", "Could not open SCMDB link: " + ex.Message);
        }
    }

    private void OnMissionCellContentClick(object sender, DataGridViewCellEventArgs e)
    {
        if (e.ColumnIndex != 6 || e.RowIndex < 0 || e.RowIndex >= missionRows.Count) return;
        var c = missionRows[e.RowIndex];
        ApplyContractCompleted(c, "manual-run");
    }

    private bool IsContractUnlocked(RepContract c)
    {
        if (string.IsNullOrEmpty(c.UnlockFactionId) || c.UnlockMinRep <= 0)
            return true;
        var st = RepDb.GetStanding(db, store, c.UnlockFactionId);
        return st.EstimatedRep >= c.UnlockMinRep;
    }

    // ==================== SUBTAB 3: PLANNER ====================

    private Panel BuildPlannerPage()
    {
        var page = new Panel { Dock = DockStyle.Fill, BackColor = UiTheme.Bg, Padding = new Padding(12) };

        var top = new Panel
        {
            Dock = DockStyle.Top,
            Height = Math.Max(92, ui.S(92)),
            BackColor = UiTheme.Panel,
            Padding = new Padding(10, 8, 10, 8)
        };

        radPreset = new RadioButton
        {
            Text = "Goal Preset",
            Checked = true,
            AutoSize = true,
            ForeColor = UiTheme.Text,
            BackColor = UiTheme.Panel,
            Location = new Point(10, 8)
        };
        radCustom = new RadioButton
        {
            Text = "Custom Faction Target",
            AutoSize = true,
            ForeColor = UiTheme.Text,
            BackColor = UiTheme.Panel,
            Location = new Point(ui.S(130), 8)
        };

        pnlPresetControls = new Panel
        {
            Location = new Point(10, ui.S(36)),
            Size = new Size(ui.S(820), ui.S(46)),
            BackColor = UiTheme.Panel
        };
        var lblP = ui.MakeLabel("Preset:", muted: true, ui.Small);
        lblP.Location = new Point(0, 6);
        cmbPreset = ui.MakeComboBox();
        cmbPreset.Location = new Point(ui.S(54), 2);
        cmbPreset.Width = ui.S(330);
        cmbPreset.SelectedIndexChanged += (_, _) =>
        {
            PopulateRoutesForSelectedPreset();
            RefreshPlanner();
        };

        var lblR = ui.MakeLabel("Route:", muted: true, ui.Small);
        lblR.Location = new Point(ui.S(400), 6);
        cmbRoute = ui.MakeComboBox();
        cmbRoute.Location = new Point(ui.S(452), 2);
        cmbRoute.Width = ui.S(340);
        cmbRoute.SelectedIndexChanged += (_, _) => RefreshPlanner();
        pnlPresetControls.Controls.AddRange(new Control[] { lblP, cmbPreset, lblR, cmbRoute });

        pnlCustomControls = new Panel
        {
            Location = new Point(10, ui.S(36)),
            Size = new Size(ui.S(820), ui.S(46)),
            BackColor = UiTheme.Panel,
            Visible = false
        };
        var lblCf = ui.MakeLabel("Faction:", muted: true, ui.Small);
        lblCf.Location = new Point(0, 6);
        cmbCustomFaction = ui.MakeComboBox();
        cmbCustomFaction.Location = new Point(ui.S(60), 2);
        cmbCustomFaction.Width = ui.S(260);
        cmbCustomFaction.SelectedIndexChanged += (_, _) =>
        {
            PopulateCustomRanks();
            RefreshPlanner();
        };

        var lblCr = ui.MakeLabel("Target Rank:", muted: true, ui.Small);
        lblCr.Location = new Point(ui.S(336), 6);
        cmbCustomRank = ui.MakeComboBox();
        cmbCustomRank.Location = new Point(ui.S(430), 2);
        cmbCustomRank.Width = ui.S(260);
        cmbCustomRank.SelectedIndexChanged += (_, _) => RefreshPlanner();
        pnlCustomControls.Controls.AddRange(new Control[] { lblCf, cmbCustomFaction, lblCr, cmbCustomRank });

        radPreset.CheckedChanged += (_, _) =>
        {
            pnlPresetControls.Visible = radPreset.Checked;
            pnlCustomControls.Visible = !radPreset.Checked;
            RefreshPlanner();
        };

        top.Controls.AddRange(new Control[] { radPreset, radCustom, pnlPresetControls, pnlCustomControls });

        lblPlanSummary = ui.MakeLabel("", muted: false, ui.Body);
        lblPlanSummary.Dock = DockStyle.Top;
        lblPlanSummary.Padding = new Padding(2, 8, 2, 6);

        pnlPlanContent = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = UiTheme.Bg
        };

        page.Controls.Add(pnlPlanContent);
        page.Controls.Add(lblPlanSummary);
        page.Controls.Add(top);

        PopulateFilterDropdowns();
        return page;
    }

    private void PopulateRoutesForSelectedPreset()
    {
        if (cmbRoute == null) return;
        cmbRoute.Items.Clear();
        if (cmbPreset?.SelectedItem is RepGoalPreset preset)
        {
            foreach (var r in preset.Routes)
                cmbRoute.Items.Add(r);
            cmbRoute.DisplayMember = "Name";
            if (cmbRoute.Items.Count > 0) cmbRoute.SelectedIndex = 0;
        }
    }

    private void PopulateCustomRanks()
    {
        if (cmbCustomRank == null) return;
        cmbCustomRank.Items.Clear();
        if (cmbCustomFaction?.SelectedItem is RepFaction f)
        {
            var ranks = db.GetRanks(f);
            for (int i = 0; i < ranks.Count; i++)
                cmbCustomRank.Items.Add($"{i}: {ranks[i]} ({db.GetThreshold(f, i):N0} rep)");
            if (cmbCustomRank.Items.Count > 1)
                cmbCustomRank.SelectedIndex = Math.Min(4, cmbCustomRank.Items.Count - 1);
            else if (cmbCustomRank.Items.Count > 0)
                cmbCustomRank.SelectedIndex = 0;
        }
    }

    private void RefreshPlanner()
    {
        if (pnlPlanContent == null) return;

        RepPlanResult plan;
        if (radPreset.Checked && cmbPreset.SelectedItem is RepGoalPreset preset)
        {
            string routeId = (cmbRoute.SelectedItem as RepGoalRoute)?.Id ?? "";
            plan = RepPlanner.PlanPreset(db, store, preset.Id, routeId);
        }
        else if (cmbCustomFaction.SelectedItem is RepFaction f)
        {
            int targetIdx = Math.Max(0, cmbCustomRank.SelectedIndex);
            plan = RepPlanner.PlanCustomTarget(db, store, f.Id, targetIdx);
        }
        else
        {
            return;
        }

        lblPlanSummary.Text = plan.AllMet
            ? $"{plan.Title}  —  ALL REQUIREMENTS MET! Ready to accept the unlock contract."
            : $"{plan.Title}  —  {plan.TotalRuns} run(s) remaining from your current standing";
        lblPlanSummary.ForeColor = plan.AllMet ? MintGreen : UiTheme.Accent;

        pnlPlanContent.SuspendLayout();
        ClearAndDispose(pnlPlanContent.Controls);
        int y = 4;
        int w = Math.Max(520, pnlPlanContent.ClientSize.Width - 26);

        if (!string.IsNullOrWhiteSpace(plan.Description))
        {
            var lblDesc = ui.MakeLabel(plan.Description, muted: true, ui.Small);
            lblDesc.Location = new Point(4, y);
            lblDesc.MaximumSize = new Size(w - 10, 0);
            pnlPlanContent.Controls.Add(lblDesc);
            y += lblDesc.PreferredHeight + 8;
        }

        if (!string.IsNullOrWhiteSpace(plan.Note))
        {
            var lblNote = ui.MakeLabel(plan.Note, muted: false, ui.Small);
            lblNote.ForeColor = UiTheme.Text;
            lblNote.Location = new Point(4, y);
            lblNote.MaximumSize = new Size(w - 10, 0);
            pnlPlanContent.Controls.Add(lblNote);
            y += lblNote.PreferredHeight + 10;
        }

        var lblReqHdr = ui.MakeLabel("TARGET RANKS", muted: true, ui.Small);
        lblReqHdr.Location = new Point(4, y);
        pnlPlanContent.Controls.Add(lblReqHdr);
        y += ui.S(22);

        foreach (var req in plan.Requirements)
        {
            int cardH = ui.S(54);
            var card = new Panel
            {
                Location = new Point(2, y),
                Size = new Size(w, cardH),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = UiTheme.Panel
            };
            var reqCopy = req;
            card.Paint += (_, pe) =>
            {
                using var pen = new Pen(reqCopy.IsMet ? MintGreen : UiTheme.Border, 1);
                pe.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);

                string left = $"{reqCopy.Label}   ({reqCopy.CurrentRankName} → {reqCopy.TargetRankName})";
                TextRenderer.DrawText(pe.Graphics, left, ui.Body, new Point(10, 6), UiTheme.Text);

                string right = reqCopy.IsMet
                    ? $"MET ({reqCopy.CurrentRep:N0} / {reqCopy.TargetRep:N0})"
                    : $"{reqCopy.CurrentRep:N0} / {reqCopy.TargetRep:N0} rep ({reqCopy.CompletionPct:F0}%)";
                var rsz = TextRenderer.MeasureText(right, ui.Small);
                TextRenderer.DrawText(pe.Graphics, right, ui.Small,
                    new Point(Math.Max(220, card.Width - rsz.Width - 10), 8),
                    reqCopy.IsMet ? MintGreen : UiTheme.Accent);

                int bx = 10, by = card.Height - ui.S(16), bw = Math.Max(40, card.Width - 20), bh = Math.Max(8, ui.S(8));
                using var tb = new SolidBrush(Color.FromArgb(46, 54, 66));
                pe.Graphics.FillRectangle(tb, bx, by, bw, bh);
                int fw = (int)Math.Round(bw * (reqCopy.CompletionPct / 100.0));
                if (fw > 0)
                {
                    using var fb = new SolidBrush(MintGreen);
                    pe.Graphics.FillRectangle(fb, bx, by, fw, bh);
                }
            };
            pnlPlanContent.Controls.Add(card);
            y += cardH + 6;
        }

        y += 8;
        var lblStepHdr = ui.MakeLabel("STEP-BY-STEP CONTRACT PLAN", muted: true, ui.Small);
        lblStepHdr.Location = new Point(4, y);
        pnlPlanContent.Controls.Add(lblStepHdr);
        y += ui.S(22);

        if (plan.Steps.Count == 0)
        {
            string emptyMsg = plan.AllMet
                ? "All target ranks are already reached!"
                : "No repeatable contracts in the current database match this faction yet. You can still track standing via Delphi scans or manual slider.";
            var lblEmpty = ui.MakeLabel(emptyMsg, muted: false, ui.Body);
            lblEmpty.ForeColor = plan.AllMet ? MintGreen : UiTheme.Muted;
            lblEmpty.Location = new Point(6, y);
            pnlPlanContent.Controls.Add(lblEmpty);
        }
        else
        {
            int stepNum = 1;
            foreach (var step in plan.Steps)
            {
                int cardH = ui.S(74);
                var card = new Panel
                {
                    Location = new Point(2, y),
                    Size = new Size(w, cardH),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                    BackColor = UiTheme.Panel
                };

                var lblStepTitle = ui.MakeLabel($"{stepNum}.  {step.Runs}×  {step.Contract.Name}   [{step.Contract.BoardTab}]", muted: false, ui.Body);
                lblStepTitle.Location = new Point(10, 6);

                string gained = string.Join("  •  ", step.RepGained.Select(kv =>
                {
                    var f = db.FindFaction(kv.Key);
                    return $"+{kv.Value:N0} {f?.Name ?? kv.Key}";
                }));
                var lblStepSub = ui.MakeLabel($"{step.Reason}   |   Total gain: {gained}", muted: false, ui.Small);
                lblStepSub.ForeColor = MintGreen;
                lblStepSub.Location = new Point(10, ui.S(28));

                var lblStepNote = ui.MakeLabel(step.Contract.Location + (string.IsNullOrEmpty(step.Contract.CargoNote) ? "" : "  •  " + step.Contract.CargoNote), muted: true, ui.Small);
                lblStepNote.Location = new Point(10, ui.S(48));

                var btnDone = ui.MakeButton("+1 Done", primary: true, 92, 28);
                btnDone.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnDone.Location = new Point(w - btnDone.Width - 12, ui.S(12));
                var contractRef = step.Contract;
                btnDone.Click += (_, _) => ApplyContractCompleted(contractRef, "planner-run");

                card.Controls.AddRange(new Control[] { lblStepTitle, lblStepSub, lblStepNote, btnDone });
                pnlPlanContent.Controls.Add(card);
                y += cardH + 6;
                stepNum++;
            }
        }

        pnlPlanContent.ResumeLayout();
    }

    // ==================== REFRESH ====================

    private void RefreshAll()
    {
        if (lstFactions != null)
        {
            int prevIdx = lstFactions.SelectedIndex;
            lstFactions.BeginUpdate();
            lstFactions.Items.Clear();
            foreach (var f in db.Factions)
                lstFactions.Items.Add(f);
            lstFactions.EndUpdate();

            if (lstFactions.Items.Count > 0)
                lstFactions.SelectedIndex = (prevIdx >= 0 && prevIdx < lstFactions.Items.Count) ? prevIdx : 0;
        }
        LoadSelectedFactionIntoEditor();
        RefreshMissionsList();
        RefreshPlanner();
    }

    private static void ClearAndDispose(Control.ControlCollection controls)
    {
        if (controls == null || controls.Count == 0) return;
        var old = new Control[controls.Count];
        controls.CopyTo(old, 0);
        controls.Clear();
        foreach (var c in old)
        {
            if (c != null && !c.IsDisposed)
                c.Dispose();
        }
    }

    /// <summary>Double-buffered virtual grid so the Missions list paints quickly without per-row controls.</summary>
    private sealed class MissionGrid : DataGridView
    {
        public MissionGrid()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }
    }
}
