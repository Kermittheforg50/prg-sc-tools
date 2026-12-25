// ScRefineryNative.cs - Win32 / WinForms helpers for sc-refinery-timer.ps1
// Compiled at run time by PowerShell 5.1 (Add-Type), so this file sticks to C# 5 syntax
// (no string interpolation, no ?. operator, no nameof, no expression-bodied members).
//
// SAFETY RULES (by design, same as the mining overlay):
//  * The corner panel is created with WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_LAYERED |
//    WS_EX_TOOLWINDOW | WS_EX_TOPMOST, is only shown with SW_SHOWNOACTIVATE and moved with
//    SWP_NOACTIVATE, answers WM_MOUSEACTIVATE with MA_NOACTIVATE and WM_NCHITTEST with HTTRANSPARENT.
//  * Hotkeys use RegisterHotKey: Windows tells us when the combo is pressed. Nothing here sends
//    keyboard or mouse input (no SendInput / mouse_event / keybd_event / SetCursorPos) and there are no hooks.
//  * Screen access is read-only (Graphics.CopyFromScreen).
//  * Only the manual-entry and job-manager windows take focus, and only after you press their hotkey.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ScRefinery
{
    public static class Native
    {
        public const int SW_HIDE = 0;
        public const int SW_SHOWNOACTIVATE = 4;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint LWA_ALPHA = 0x2;
        public const uint WDA_EXCLUDEFROMCAPTURE = 0x11;
        public const uint MONITOR_DEFAULTTONEAREST = 2;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);
        [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);
        [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        // Full bounds (in real pixels, the process is DPI aware) of the monitor a window is on.
        // Returns Rectangle.Empty if the window handle is not usable.
        public static Rectangle MonitorBoundsForWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return Rectangle.Empty;
            IntPtr mon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            if (mon == IntPtr.Zero) return Rectangle.Empty;
            MONITORINFO mi = new MONITORINFO();
            mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            if (!GetMonitorInfo(mon, ref mi)) return Rectangle.Empty;
            return new Rectangle(mi.rcMonitor.Left, mi.rcMonitor.Top,
                mi.rcMonitor.Right - mi.rcMonitor.Left, mi.rcMonitor.Bottom - mi.rcMonitor.Top);
        }
    }

    // Receives WM_HOTKEY for combos registered with RegisterHotKey. The window is never shown.
    // PowerShell polls Next() from its loop (Application.DoEvents() pumps the messages).
    public class HotkeyListener : NativeWindow, IDisposable
    {
        const int WM_HOTKEY = 0x0312;
        Queue<int> pending = new Queue<int>();
        List<int> ids = new List<int>();

        public HotkeyListener()
        {
            CreateHandle(new CreateParams());
        }

        // Returns 0 on success, otherwise the Win32 error code (1409 = combo already taken by another program).
        public int Register(int id, uint modifiers, uint vk)
        {
            if (Native.RegisterHotKey(Handle, id, modifiers, vk)) { ids.Add(id); return 0; }
            int err = Marshal.GetLastWin32Error();
            return err == 0 ? -1 : err;
        }

        public int Next()
        {
            if (pending.Count == 0) return -1;
            return pending.Dequeue();
        }

        public void ClearPending() { pending.Clear(); }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY) { pending.Enqueue(m.WParam.ToInt32()); }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            foreach (int id in ids) Native.UnregisterHotKey(Handle, id);
            ids.Clear();
            if (Handle != IntPtr.Zero) DestroyHandle();
        }
    }

    public class OverlayLine
    {
        public string Text;
        public Color Color;
        public float Scale;   // 1.0 = base font size
        public bool Bold;
        public OverlayLine(string text, Color color, float scale, bool bold)
        {
            Text = text; Color = color; Scale = scale; Bold = bold;
        }
    }

    // Click-through, focus-less, always-on-top text box (same window as the mining overlay).
    public class OverlayWindow : Form
    {
        const int WS_EX_TOPMOST = 0x00000008;
        const int WS_EX_TRANSPARENT = 0x00000020;
        const int WS_EX_TOOLWINDOW = 0x00000080;
        const int WS_EX_LAYERED = 0x00080000;
        const int WS_EX_NOACTIVATE = 0x08000000;
        const int WM_MOUSEACTIVATE = 0x0021;
        const int WM_NCHITTEST = 0x0084;
        const int MA_NOACTIVATE = 3;
        const int HTTRANSPARENT = -1;

        List<OverlayLine> lines = new List<OverlayLine>();
        List<Font> fonts = new List<Font>();
        string fontFamily;
        float baseSize;
        Color bgColor;
        Color borderColor;
        int pad;
        byte alpha;
        int boxW = 10, boxH = 10;
        int posX = 0, posY = 0;

        public OverlayWindow(string fontFamily, float fontPixels, Color background, Color border, int padding, double opacity)
        {
            this.fontFamily = fontFamily;
            this.baseSize = fontPixels;
            this.bgColor = background;
            this.borderColor = border;
            this.pad = padding;
            this.alpha = ToAlpha(opacity);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = background;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            Size = new Size(boxW, boxH);
        }

        static byte ToAlpha(double opacity)
        {
            if (opacity < 0.0) opacity = 0.0;
            if (opacity > 1.0) opacity = 1.0;
            return (byte)Math.Round(opacity * 255.0);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_TOPMOST;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.SetLayeredWindowAttributes(Handle, 0, alpha, Native.LWA_ALPHA);
            try { Native.SetWindowDisplayAffinity(Handle, Native.WDA_EXCLUDEFROMCAPTURE); } catch (Exception) { }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_MOUSEACTIVATE) { m.Result = (IntPtr)MA_NOACTIVATE; return; }
            if (m.Msg == WM_NCHITTEST) { m.Result = (IntPtr)HTTRANSPARENT; return; }
            base.WndProc(ref m);
        }

        public void Prepare()
        {
            Show();   // ShowWithoutActivation == true, so this is SW_SHOWNOACTIVATE
            Native.ShowWindow(Handle, Native.SW_HIDE);
        }

        public void SetOpacity(double opacity)
        {
            alpha = ToAlpha(opacity);
            if (IsHandleCreated) Native.SetLayeredWindowAttributes(Handle, 0, alpha, Native.LWA_ALPHA);
        }

        public void SetLines(List<OverlayLine> newLines)
        {
            lines = newLines;
            foreach (Font f in fonts) f.Dispose();
            fonts.Clear();
            using (Bitmap tmp = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(tmp))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                float w = 0, h = 0;
                StringFormat sf = StringFormat.GenericTypographic;
                foreach (OverlayLine l in lines)
                {
                    FontStyle st = l.Bold ? FontStyle.Bold : FontStyle.Regular;
                    Font f = new Font(fontFamily, Math.Max(6f, baseSize * l.Scale), st, GraphicsUnit.Pixel);
                    fonts.Add(f);
                    SizeF s = g.MeasureString(l.Text, f, 10000, sf);
                    if (s.Width > w) w = s.Width;
                    h += s.Height + 2;
                }
                boxW = (int)Math.Ceiling(w) + pad * 2;
                boxH = (int)Math.Ceiling(h) + pad * 2 - 2;
            }
            Invalidate();
        }

        // anchor: top-left, top-center, top-right, bottom-left, bottom-center, bottom-right, center.
        public void Place(Rectangle screen, string anchor, int offsetX, int offsetY)
        {
            string a = (anchor == null ? "top-center" : anchor).ToLowerInvariant();
            int x, y;
            if (a.EndsWith("left")) x = screen.Left + offsetX;
            else if (a.EndsWith("right")) x = screen.Right - boxW - offsetX;
            else x = screen.Left + (screen.Width - boxW) / 2 + offsetX;
            if (a.StartsWith("bottom")) y = screen.Bottom - boxH - offsetY;
            else if (a.StartsWith("center")) y = screen.Top + (screen.Height - boxH) / 2 + offsetY;
            else y = screen.Top + offsetY;
            posX = x; posY = y;
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, posX, posY, boxW, boxH, Native.SWP_NOACTIVATE);
        }

        public void ShowNoActivate()
        {
            Native.ShowWindow(Handle, Native.SW_SHOWNOACTIVATE);
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, posX, posY, boxW, boxH, Native.SWP_NOACTIVATE);
            Invalidate();
        }

        public void HideNoActivate()
        {
            Native.ShowWindow(Handle, Native.SW_HIDE);
        }

        public void ReassertTopmost()
        {
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0,
                Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(bgColor);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            using (Pen p = new Pen(borderColor, 2))
            {
                g.DrawRectangle(p, 1, 1, boxW - 3, boxH - 3);
            }
            StringFormat sf = StringFormat.GenericTypographic;
            float y = pad;
            for (int i = 0; i < lines.Count && i < fonts.Count; i++)
            {
                using (SolidBrush b = new SolidBrush(lines[i].Color))
                {
                    g.DrawString(lines[i].Text, fonts[i], b, pad, y, sf);
                }
                y += fonts[i].GetHeight(g) + 2;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { foreach (Font f in fonts) f.Dispose(); fonts.Clear(); }
            base.Dispose(disposing);
        }
    }

    // ------------------------------------------------------------------ manual entry (takes focus)
    public class ManualEntryForm : Form
    {
        TextBox stationBox;
        NumericUpDown hoursBox;
        NumericUpDown minutesBox;
        public bool Accepted = false;
        public string Station = "";
        public int Hours = 0;
        public int Minutes = 0;

        public ManualEntryForm(string fontName, string stationPrefill, string message)
        {
            Text = "Refinery timer - add a job";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            ShowInTaskbar = true;
            Font = new Font(fontName, 16f, FontStyle.Regular, GraphicsUnit.Pixel);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(12);

            FlowLayoutPanel root = new FlowLayoutPanel();
            root.FlowDirection = FlowDirection.TopDown;
            root.WrapContents = false;
            root.AutoSize = true;
            root.AutoSizeMode = AutoSizeMode.GrowAndShrink;

            Label info = new Label();
            info.Text = message;
            info.AutoSize = true;
            info.MaximumSize = new Size(520, 0);
            info.Margin = new Padding(3, 3, 3, 12);
            root.Controls.Add(info);

            Label sLabel = new Label();
            sLabel.Text = "Station:";
            sLabel.AutoSize = true;
            root.Controls.Add(sLabel);

            stationBox = new TextBox();
            stationBox.Width = 500;
            stationBox.Text = stationPrefill == null ? "" : stationPrefill;
            root.Controls.Add(stationBox);

            FlowLayoutPanel timeRow = new FlowLayoutPanel();
            timeRow.FlowDirection = FlowDirection.LeftToRight;
            timeRow.AutoSize = true;
            timeRow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            timeRow.Margin = new Padding(0, 12, 0, 12);

            Label tLabel = new Label();
            tLabel.Text = "Processing time:";
            tLabel.AutoSize = true;
            tLabel.Margin = new Padding(3, 8, 12, 3);
            timeRow.Controls.Add(tLabel);

            hoursBox = new NumericUpDown();
            hoursBox.Minimum = 0; hoursBox.Maximum = 999; hoursBox.Width = 80;
            timeRow.Controls.Add(hoursBox);
            Label hL = new Label(); hL.Text = "h"; hL.AutoSize = true; hL.Margin = new Padding(3, 8, 12, 3);
            timeRow.Controls.Add(hL);

            minutesBox = new NumericUpDown();
            minutesBox.Minimum = 0; minutesBox.Maximum = 59; minutesBox.Width = 80;
            timeRow.Controls.Add(minutesBox);
            Label mL = new Label(); mL.Text = "m"; mL.AutoSize = true; mL.Margin = new Padding(3, 8, 3, 3);
            timeRow.Controls.Add(mL);
            root.Controls.Add(timeRow);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.FlowDirection = FlowDirection.LeftToRight;
            buttons.AutoSize = true;
            buttons.AutoSizeMode = AutoSizeMode.GrowAndShrink;

            Button ok = new Button();
            ok.Text = "Add job";
            ok.AutoSize = true;
            ok.Click += new EventHandler(OnOk);
            buttons.Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Cancel";
            cancel.AutoSize = true;
            cancel.DialogResult = DialogResult.Cancel;
            buttons.Controls.Add(cancel);
            root.Controls.Add(buttons);

            Controls.Add(root);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        void OnOk(object sender, EventArgs e)
        {
            Station = stationBox.Text == null ? "" : stationBox.Text.Trim();
            Hours = (int)hoursBox.Value;
            Minutes = (int)minutesBox.Value;
            if (Hours == 0 && Minutes == 0)
            {
                MessageBox.Show(this, "Type the processing time (hours and/or minutes) first.", "Refinery timer");
                return;
            }
            Accepted = true;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            if (stationBox.Text.Length > 0) hoursBox.Select(); else stationBox.Select();
        }
    }

    // ------------------------------------------------------------------ job manager (takes focus)
    public class JobRow
    {
        public string Id = "";
        public string Station = "";
        public string Short = "";
        public string Key = "";
        public long FinishUnix = 0;
        public bool Ready = false;
        public bool Removed = false;
        public bool TimeChanged = false;
        public int NewSeconds = 0;
        public string NewStation = "";
        public string Name = "";        // v1.2.5: your own name for the job
        public string NewName = "";
        public bool NameChanged = false;
        public TextBox NameBox;
        // UI parts (filled by the form)
        public TextBox StationBox;
        public NumericUpDown HoursBox;
        public NumericUpDown MinutesBox;
        public int OrigHours = 0;
        public int OrigMinutes = 0;
        public Control RowPanel;
    }

    public class JobManagerForm : Form
    {
        List<JobRow> rows;
        FlowLayoutPanel list;
        Color readyColor;
        long nowUnix;
        // Result: "save", "cancel", "undo", "clearall", "clearstation"
        public string Action = "cancel";
        public string ClearKey = "";

        public JobManagerForm(string fontName, List<JobRow> jobRows, bool finishedOnly, bool canUndo, long now, Color ready)
        {
            rows = jobRows;
            nowUnix = now;
            readyColor = ready;
            Text = finishedOnly ? "Refinery timer - which station are you at?" : "Refinery timer - jobs";
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            ShowInTaskbar = true;
            MinimizeBox = false;
            Font = new Font(fontName, 15f, FontStyle.Regular, GraphicsUnit.Pixel);
            Size = new Size(1180, 640);
            Padding = new Padding(8);

            Label info = new Label();
            info.Dock = DockStyle.Top;
            info.Height = 56;
            info.Text = finishedOnly
                ? "I couldn't tell which station you're at, so I'm not guessing. Click 'Clear finished here' next to the station you're picking up from."
                : "Name a job, fix its station, or change the time left (hours / minutes from now; the end time is shown). Add a job by hand or remove one. Then click Save.";
            Controls.Add(info);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Bottom;
            buttons.Height = 52;
            buttons.FlowDirection = FlowDirection.RightToLeft;

            Button save = new Button(); save.Text = "Save and close"; save.AutoSize = true;
            save.Click += new EventHandler(OnSave);
            Button cancel = new Button(); cancel.Text = "Cancel"; cancel.AutoSize = true;
            cancel.Click += new EventHandler(OnCancel);
            Button undo = new Button(); undo.Text = "Undo last clear"; undo.AutoSize = true; undo.Enabled = canUndo;
            undo.Click += new EventHandler(OnUndo);
            Button clearAll = new Button(); clearAll.Text = "Clear ALL finished"; clearAll.AutoSize = true;
            clearAll.Click += new EventHandler(OnClearAll);
            buttons.Controls.Add(save);
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(undo);
            buttons.Controls.Add(clearAll);
            Button add = new Button(); add.Text = "Add a job"; add.AutoSize = true;
            add.Click += new EventHandler(OnAdd);
            buttons.Controls.Add(add);
            Controls.Add(buttons);

            list = new FlowLayoutPanel();
            list.Dock = DockStyle.Fill;
            list.FlowDirection = FlowDirection.TopDown;
            list.WrapContents = false;
            list.AutoScroll = true;
            Controls.Add(list);
            list.BringToFront();

            if (rows.Count == 0)
            {
                Label none = new Label();
                none.Text = finishedOnly ? "No finished jobs." : "No jobs saved.";
                none.AutoSize = true;
                list.Controls.Add(none);
            }

            if (finishedOnly)
            {
                List<string> keys = new List<string>();
                foreach (JobRow r in rows) if (!keys.Contains(r.Key)) keys.Add(r.Key);
                foreach (string k in keys)
                {
                    string label = k;
                    int count = 0;
                    foreach (JobRow r in rows) if (r.Key == k) { label = r.Station; count++; }
                    FlowLayoutPanel head = new FlowLayoutPanel();
                    head.AutoSize = true;
                    head.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                    head.Margin = new Padding(0, 10, 0, 2);
                    Label hl = new Label();
                    hl.Text = label + "  (" + count + " finished)";
                    hl.AutoSize = true;
                    hl.Font = new Font(Font, FontStyle.Bold);
                    hl.Margin = new Padding(3, 8, 12, 3);
                    head.Controls.Add(hl);
                    Button cb = new Button();
                    cb.Text = "Clear finished here";
                    cb.AutoSize = true;
                    cb.Tag = k;
                    cb.Click += new EventHandler(OnClearStation);
                    head.Controls.Add(cb);
                    list.Controls.Add(head);
                    foreach (JobRow r in rows) if (r.Key == k) AddRow(r);
                }
            }
            else
            {
                foreach (JobRow r in rows) AddRow(r);
            }
        }

        void AddRow(JobRow r)
        {
            FlowLayoutPanel row = new FlowLayoutPanel();
            row.AutoSize = true;
            row.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            row.WrapContents = false;
            row.Margin = new Padding(0, 2, 0, 2);

            TextBox nb = new TextBox();
            nb.Width = 200;
            nb.Text = r.Name;
            row.Controls.Add(nb);
            r.NameBox = nb;

            TextBox sb = new TextBox();
            sb.Width = 330;
            sb.Text = r.Station;
            row.Controls.Add(sb);
            r.StationBox = sb;

            long left = r.FinishUnix - nowUnix;
            if (left < 0) left = 0;
            long totalMin = (left + 59) / 60;
            int h = (int)Math.Min(999, totalMin / 60);
            int m = (int)(totalMin % 60);

            Label status = new Label();
            status.AutoSize = false;
            status.Width = 90;
            status.Height = 28;
            status.TextAlign = ContentAlignment.MiddleLeft;
            status.Text = r.Ready ? "ready" : "left:";
            if (r.Ready) { status.ForeColor = readyColor; status.Font = new Font(Font, FontStyle.Bold); }
            status.Margin = new Padding(10, 2, 2, 2);
            row.Controls.Add(status);

            NumericUpDown hb = new NumericUpDown();
            hb.Minimum = 0; hb.Maximum = 999; hb.Width = 70; hb.Value = h;
            row.Controls.Add(hb);
            Label hl = new Label(); hl.Text = "h"; hl.AutoSize = true; hl.Margin = new Padding(2, 6, 8, 2);
            row.Controls.Add(hl);
            NumericUpDown mb = new NumericUpDown();
            mb.Minimum = 0; mb.Maximum = 59; mb.Width = 70; mb.Value = m;
            row.Controls.Add(mb);
            Label ml = new Label(); ml.Text = "m"; ml.AutoSize = true; ml.Margin = new Padding(2, 6, 14, 2);
            row.Controls.Add(ml);
            r.HoursBox = hb; r.MinutesBox = mb; r.OrigHours = h; r.OrigMinutes = m;
            Label endL = new Label(); endL.AutoSize = true; endL.Margin = new Padding(2, 6, 10, 2);
            endL.Text = "ends " + DateTimeOffset.FromUnixTimeSeconds(r.FinishUnix).LocalDateTime.ToString("ddd HH:mm");
            row.Controls.Add(endL);

            Button rm = new Button();
            rm.Text = "Remove";
            rm.AutoSize = true;
            rm.Tag = r;
            rm.Click += new EventHandler(OnRemove);
            row.Controls.Add(rm);

            r.RowPanel = row;
            list.Controls.Add(row);
        }

        void OnRemove(object sender, EventArgs e)
        {
            Button b = sender as Button;
            if (b == null) return;
            JobRow r = b.Tag as JobRow;
            if (r == null) return;
            r.Removed = true;
            if (r.RowPanel != null) { list.Controls.Remove(r.RowPanel); }
        }

        void Collect()
        {
            foreach (JobRow r in rows)
            {
                if (r.StationBox != null) r.NewStation = r.StationBox.Text == null ? "" : r.StationBox.Text.Trim();
                if (r.NameBox != null)
                {
                    string nn = r.NameBox.Text == null ? "" : r.NameBox.Text.Trim();
                    if (nn.Length > 60) nn = nn.Substring(0, 60);
                    if (nn != (r.Name ?? "")) { r.NameChanged = true; r.NewName = nn; }
                }
                if (r.HoursBox != null && r.MinutesBox != null)
                {
                    int h = (int)r.HoursBox.Value;
                    int m = (int)r.MinutesBox.Value;
                    if (h != r.OrigHours || m != r.OrigMinutes)
                    {
                        r.TimeChanged = true;
                        r.NewSeconds = h * 3600 + m * 60;
                    }
                }
            }
        }

        void OnSave(object sender, EventArgs e) { Collect(); Action = "save"; Close(); }
        void OnCancel(object sender, EventArgs e) { Action = "cancel"; Close(); }
        void OnUndo(object sender, EventArgs e) { Action = "undo"; Close(); }
        void OnAdd(object sender, EventArgs e) { Collect(); Action = "add"; Close(); }
        void OnClearAll(object sender, EventArgs e) { Action = "clearall"; Close(); }
        void OnClearStation(object sender, EventArgs e)
        {
            Button b = sender as Button;
            if (b == null) return;
            ClearKey = b.Tag as string;
            if (ClearKey == null) ClearKey = "";
            Action = "clearstation";
            Close();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
        }
    }

    public static class ImageUtil
    {
        // Read-only screen grab. CopyPixelOperation.SourceCopy (no CAPTUREBLT) -> never includes layered windows.
        public static Bitmap Capture(int x, int y, int w, int h)
        {
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(x, y, 0, 0, new Size(w, h), CopyPixelOperation.SourceCopy);
            }
            return bmp;
        }

        public static Bitmap Crop(Bitmap src, Rectangle r)
        {
            Bitmap bmp = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.DrawImage(src, new Rectangle(0, 0, r.Width, r.Height), r, GraphicsUnit.Pixel);
            }
            return bmp;
        }

        // Resize (scale can be below 1 to shrink a very large screen to the OCR size limit).
        public static Bitmap Scale(Bitmap src, double scale)
        {
            if (scale <= 0) scale = 1;
            int w = Math.Max(1, (int)Math.Round(src.Width * scale));
            int h = Math.Max(1, (int)Math.Round(src.Height * scale));
            Bitmap big = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(big))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(src, new Rectangle(0, 0, w, h));
            }
            return big;
        }

        static int Otsu(int[] hist, int total)
        {
            double sum = 0;
            for (int t = 0; t < 256; t++) sum += t * (double)hist[t];
            double sumB = 0, wB = 0, best = -1; int thr = 128;
            for (int t = 0; t < 256; t++)
            {
                wB += hist[t];
                if (wB == 0) continue;
                double wF = total - wB;
                if (wF == 0) break;
                sumB += t * (double)hist[t];
                double mB = sumB / wB, mF = (sum - sumB) / wF;
                double between = wB * wF * (mB - mF) * (mB - mF);
                if (between > best) { best = between; thr = t; }
            }
            return thr;
        }

        // Scale, grayscale, threshold, and output black text on a white background with a white margin.
        // threshold = 0 means automatic (Otsu). brightText = true when the text is lighter than its background.
        public static Bitmap Preprocess(Bitmap src, double scale, int threshold, bool brightText, int margin)
        {
            Bitmap big = Scale(src, scale);
            int w = big.Width, h = big.Height;
            Rectangle full = new Rectangle(0, 0, w, h);
            BitmapData bd = big.LockBits(full, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int stride = bd.Stride;
            byte[] buf = new byte[Math.Abs(stride) * h];
            Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
            int[] hist = new int[256];
            byte[] gray = new byte[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * stride + x * 4;
                    byte lum = (byte)((buf[i + 2] * 299 + buf[i + 1] * 587 + buf[i] * 114) / 1000);
                    gray[y * w + x] = lum;
                    hist[lum]++;
                }
            }
            int t = threshold > 0 ? threshold : Otsu(hist, w * h);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int i = y * stride + x * 4;
                    bool isBright = gray[y * w + x] > t;
                    bool isText = brightText ? isBright : !isBright;
                    byte v = isText ? (byte)0 : (byte)255;
                    buf[i] = v; buf[i + 1] = v; buf[i + 2] = v; buf[i + 3] = 255;
                }
            }
            Marshal.Copy(buf, 0, bd.Scan0, buf.Length);
            big.UnlockBits(bd);

            Bitmap outBmp = new Bitmap(w + margin * 2, h + margin * 2, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(outBmp))
            {
                g.Clear(Color.White);
                g.DrawImageUnscaled(big, margin, margin);
            }
            big.Dispose();
            return outBmp;
        }
    }
}
