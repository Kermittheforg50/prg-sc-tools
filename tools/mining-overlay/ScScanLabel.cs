// ScScanLabel.cs - v1.3.0 scan label for the SC Tools mining overlay (C# 5, .NET Framework 4.x).
// Compiled at run time by Windows PowerShell 5.1 (Add-Type), by sc-mining-overlay.ps1 and by SC Tools itself (for the
// alert previews). Our own code: the look (dark boxes with a thin gold outline, one box per match, stacked under the
// game's scan readout) follows what the game's HUD and other overlays look like, but no code or art is copied.
//
// SAFETY RULES (same as ScOverlayNative.cs):
//  * The window is WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST, answers
//    WM_NCHITTEST with HTTRANSPARENT and WM_MOUSEACTIVATE with MA_NOACTIVATE, and is only shown with SW_SHOWNOACTIVATE:
//    clicks go through it to the game and it never takes the focus.
//  * Nothing here sends keyboard or mouse input.
//  * WavVolume only reads a .wav file and plays a copy of it (made quieter) with System.Media.SoundPlayer.
// Define SC_NO_GDI to compile only WavVolume (the tests on systems without WinForms do that).
using System;
using System.Collections.Generic;
using System.IO;
#if !SC_NO_GDI
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;
#endif

namespace ScScan
{
    // Makes a .wav quieter: 8-bit and 16-bit PCM samples are scaled by the volume (0..1). Anything else (compressed,
    // 24/32-bit, broken) comes back unchanged, so it still plays at full volume rather than not at all.
    public static class WavVolume
    {
        public static byte[] Scale(byte[] wav, double volume)
        {
            if (wav == null) return null;
            if (volume >= 0.999) return wav;
            if (volume < 0) volume = 0;
            if (wav.Length < 44 || wav[0] != 'R' || wav[1] != 'I' || wav[2] != 'F' || wav[3] != 'F' || wav[8] != 'W' || wav[9] != 'A' || wav[10] != 'V' || wav[11] != 'E') return wav;
            int pos = 12, format = 0, bits = 0, dataStart = -1, dataLen = 0;
            while (pos + 8 <= wav.Length)
            {
                string id = new string(new char[] { (char)wav[pos], (char)wav[pos + 1], (char)wav[pos + 2], (char)wav[pos + 3] });
                int len = BitConverter.ToInt32(wav, pos + 4);
                if (len < 0) return wav;
                int body = pos + 8;
                if (id == "fmt " && body + 16 <= wav.Length) { format = BitConverter.ToInt16(wav, body); bits = BitConverter.ToInt16(wav, body + 14); }
                else if (id == "data") { dataStart = body; dataLen = Math.Min(len, wav.Length - body); break; }
                pos = body + len + (len % 2);
            }
            if (format != 1 || dataStart < 0 || (bits != 8 && bits != 16)) return wav;
            byte[] o = (byte[])wav.Clone();
            if (bits == 16)
            {
                for (int i = dataStart; i + 1 < dataStart + dataLen; i += 2)
                {
                    int v = (int)Math.Round(BitConverter.ToInt16(o, i) * volume);
                    if (v > short.MaxValue) v = short.MaxValue;
                    if (v < short.MinValue) v = short.MinValue;
                    o[i] = (byte)(v & 0xFF); o[i + 1] = (byte)((v >> 8) & 0xFF);
                }
            }
            else
            {
                for (int i = dataStart; i < dataStart + dataLen; i++)
                {
                    int v = 128 + (int)Math.Round((o[i] - 128) * volume);
                    if (v < 0) v = 0;
                    if (v > 255) v = 255;
                    o[i] = (byte)v;
                }
            }
            return o;
        }
    }

#if !SC_NO_GDI
    public static class AlertSound
    {
        static SoundPlayer player;
        static MemoryStream stream;

        // Plays a .wav at a volume (0..1) without waiting. False when the file is missing or cannot be played.
        public static bool Play(string path, double volume)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
                byte[] data = WavVolume.Scale(File.ReadAllBytes(path), volume);
                Stop();
                stream = new MemoryStream(data);
                player = new SoundPlayer(stream);
                player.Play();
                return true;
            }
            catch (Exception) { return false; }
        }

        public static void Stop()
        {
            try { if (player != null) { player.Stop(); player.Dispose(); } } catch (Exception) { }
            try { if (stream != null) stream.Dispose(); } catch (Exception) { }
            player = null; stream = null;
        }
    }

    public class LabelStyle
    {
        public string FontFamily = "Segoe UI";
        public float FontPx = 16f;                                  // text height in pixels
        public Color Box = Color.FromArgb(16, 20, 24);              // box fill
        public int BoxAlpha = 205;                                  // 0..255: semi-transparent
        public Color Outline = Color.FromArgb(0xD9, 0xB4, 0x4A);    // thin gold outline
        public Color Text = Color.White;
        public float Radius = 4f;                                   // small rounded corners
        // alerts for a tagged match (each one on its own)
        public bool Glow = false;
        public bool Flash = false;
        public bool ColorText = false;
        public bool Bigger = false;
        public Color AlertColor = Color.FromArgb(0x7C, 0xFC, 0x9A);
        public float BiggerScale = 1.4f;
    }

    public class LabelEntry
    {
        public string Text;
        public bool Tagged;
        public LabelEntry(string text, bool tagged) { Text = text ?? ""; Tagged = tagged; }
    }

    // Lays out and draws the stacked boxes. Pure drawing (no window), so the previews use it too.
    public static class LabelRenderer
    {
        public static int Margin(LabelStyle s, IList<LabelEntry> entries)
        {
            bool anyGlow = false;
            if (s.Glow) foreach (LabelEntry e in entries) if (e.Tagged) anyGlow = true;
            return anyGlow ? (int)Math.Ceiling(Math.Max(8f, s.FontPx * 0.7f)) : 2;
        }

        static float Px(LabelStyle s, LabelEntry e)
        {
            float px = Math.Max(6f, s.FontPx);
            if (e.Tagged && s.Bigger) px *= Math.Max(1f, Math.Min(3f, s.BiggerScale));
            return px;
        }

        static Font MakeFont(LabelStyle s, float px)
        {
            try { return new Font(s.FontFamily, px, FontStyle.Bold, GraphicsUnit.Pixel); }
            catch (Exception) { return new Font(FontFamily.GenericSansSerif, px, FontStyle.Bold, GraphicsUnit.Pixel); }
        }

        // The boxes (inside the bitmap, margin included) and the bitmap size.
        public static Rectangle[] Layout(LabelStyle s, IList<LabelEntry> entries, out Size size)
        {
            int m = Margin(s, entries);
            int gap = Math.Max(3, (int)Math.Round(s.FontPx * 0.25f));
            Rectangle[] boxes = new Rectangle[entries.Count];
            int maxW = 0, y = m;
            using (Bitmap b = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(b))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                for (int i = 0; i < entries.Count; i++)
                {
                    float px = Px(s, entries[i]);
                    SizeF t;
                    using (Font f = MakeFont(s, px)) t = g.MeasureString(entries[i].Text.Length > 0 ? entries[i].Text : " ", f, 4000, StringFormat.GenericTypographic);
                    int padX = (int)Math.Round(px * 0.75f), padY = (int)Math.Round(px * 0.3f);
                    int w = (int)Math.Ceiling(t.Width) + 2 * padX, h = (int)Math.Ceiling(Math.Max(t.Height, px * 1.15f)) + 2 * padY;
                    boxes[i] = new Rectangle(0, y, w, h);
                    if (w > maxW) maxW = w;
                    y += h + gap;
                }
            }
            if (entries.Count > 0) y -= gap;
            for (int i = 0; i < boxes.Length; i++) boxes[i].X = m + (maxW - boxes[i].Width) / 2;
            size = new Size(Math.Max(1, maxW + 2 * m), Math.Max(1, y + m));
            return boxes;
        }

        static GraphicsPath Rounded(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Max(0.5f, Math.Min(rad * 2, Math.Min(r.Width, r.Height)));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // flashOn: the flash is in its bright half (tagged boxes filled with the alert colour).
        public static Bitmap Render(LabelStyle s, IList<LabelEntry> entries, bool flashOn)
        {
            Size size;
            Rectangle[] boxes = Layout(s, entries, out size);
            Bitmap bmp = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                for (int i = 0; i < entries.Count; i++)
                {
                    LabelEntry e = entries[i];
                    RectangleF r = new RectangleF(boxes[i].X + 0.5f, boxes[i].Y + 0.5f, boxes[i].Width - 1f, boxes[i].Height - 1f);
                    bool alert = e.Tagged;
                    if (alert && s.Glow)
                    {
                        int rings = Math.Max(4, (int)Math.Round(s.FontPx * 0.45f));
                        for (int k = rings; k >= 1; k--)
                        {
                            int a = (int)Math.Round(90.0 * (1.0 - (k - 1) / (double)rings) * (1.0 - (k - 1) / (double)rings)) + 8;
                            RectangleF gr = RectangleF.Inflate(r, k, k);
                            using (GraphicsPath gp = Rounded(gr, s.Radius + k))
                            using (Pen gpen = new Pen(Color.FromArgb(Math.Min(255, a), s.AlertColor), 2f))
                                g.DrawPath(gpen, gp);
                        }
                    }
                    using (GraphicsPath path = Rounded(r, s.Radius))
                    {
                        Color fill = Color.FromArgb(Math.Max(0, Math.Min(255, s.BoxAlpha)), s.Box);
                        if (alert && s.Flash && flashOn) fill = Color.FromArgb(225, s.AlertColor);
                        using (SolidBrush fb = new SolidBrush(fill)) g.FillPath(fb, path);
                        Color oc = s.Outline;
                        float ow = 1.2f;
                        if (alert && (s.Glow || s.Flash || s.ColorText)) { oc = s.AlertColor; ow = 1.6f; }
                        using (Pen op = new Pen(Color.FromArgb(235, oc), ow)) g.DrawPath(op, path);
                    }
                    Color tc = s.Text;
                    if (alert && s.ColorText) tc = s.AlertColor;
                    if (alert && s.Flash && flashOn) tc = Color.FromArgb(16, 20, 24);
                    using (Font f = MakeFont(s, Px(s, e)))
                    using (SolidBrush tb = new SolidBrush(tc))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        sf.FormatFlags = StringFormatFlags.NoWrap;
                        g.DrawString(e.Text, f, tb, r, sf);
                    }
                }
            }
            return bmp;
        }
    }

    // The click-through label window (per-pixel alpha, so the rounded boxes and the glow sit cleanly over the game).
    public class LabelWindow : Form
    {
        const int WS_EX_LAYERED = 0x80000, WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_TOPMOST = 0x8, WS_EX_NOACTIVATE = 0x08000000;
        const int WM_NCHITTEST = 0x84, HTTRANSPARENT = -1, WM_MOUSEACTIVATE = 0x21, MA_NOACTIVATE = 3;
        const int ULW_ALPHA = 2; const byte AC_SRC_OVER = 0, AC_SRC_ALPHA = 1;
        const int SW_HIDE = 0, SW_SHOWNOACTIVATE = 4;
        const uint SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOACTIVATE = 0x10;

        [StructLayout(LayoutKind.Sequential)] struct PT { public int x, y; public PT(int a, int b) { x = a; y = b; } }
        [StructLayout(LayoutKind.Sequential)] struct SZ { public int cx, cy; public SZ(int a, int b) { cx = a; cy = b; } }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }

        [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref PT pptDst, ref SZ psize, IntPtr hdcSrc, ref PT pprSrc, int crKey, ref BLEND pblend, int dwFlags);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hDC);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr hObject);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);

        LabelStyle style = new LabelStyle();
        List<LabelEntry> entries = new List<LabelEntry>();
        Point topLeft = Point.Empty;
        byte alpha = 255;
        bool flashOn = false;
        int flashTicksLeft = 0;
        readonly Timer flashTimer = new Timer();
        bool shown = false;

        public LabelWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            Bounds = new Rectangle(-32000, -32000, 1, 1);
            flashTimer.Interval = 170;
            flashTimer.Tick += delegate(object sender, EventArgs e) { FlashTick(); };
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_TOPMOST | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_NCHITTEST) { m.Result = new IntPtr(HTTRANSPARENT); return; }
            if (m.Msg == WM_MOUSEACTIVATE) { m.Result = new IntPtr(MA_NOACTIVATE); return; }
            base.WndProc(ref m);
        }

        public bool IsShown { get { return shown; } }

        // Keep the label out of screenshots and screen capture (Windows 10 2004+), so the reader never reads it.
        public void SetCaptureExcluded(bool excluded)
        {
            try { SetWindowDisplayAffinity(Handle, excluded ? 0x11u : 0u); } catch (Exception) { }
        }

        public Size Measure(LabelStyle s, List<LabelEntry> list)
        {
            Size size; LabelRenderer.Layout(s, list, out size); return size;
        }

        // The margin (glow room) around the boxes, so callers can line up the boxes themselves.
        public int MarginFor(LabelStyle s, List<LabelEntry> list) { return LabelRenderer.Margin(s, list); }

        // Shows the boxes with their top centre at (centerX, top), kept inside the screen.
        public void ShowCentered(LabelStyle s, List<LabelEntry> list, int centerX, int top, Rectangle screen, double opacity)
        {
            Size size = Measure(s, list);
            int m = LabelRenderer.Margin(s, list);
            int x = centerX - size.Width / 2, y = top - m;
            ShowAt(s, list, Clamp(new Rectangle(x, y, size.Width, size.Height), screen).Location, opacity);
        }

        // Shows the boxes at a fixed spot (anchor + offsets, like the other overlays).
        public void ShowAnchored(LabelStyle s, List<LabelEntry> list, Rectangle screen, string anchor, int offsetX, int offsetY, double opacity)
        {
            Size size = Measure(s, list);
            string a = (anchor ?? "top-right").ToLowerInvariant();
            int x, y;
            if (a.EndsWith("left")) x = screen.X + offsetX;
            else if (a.EndsWith("right")) x = screen.Right - size.Width - offsetX;
            else x = screen.X + (screen.Width - size.Width) / 2 + offsetX;
            if (a.StartsWith("top")) y = screen.Y + offsetY;
            else if (a.StartsWith("bottom")) y = screen.Bottom - size.Height - offsetY;
            else y = screen.Y + (screen.Height - size.Height) / 2 + offsetY;
            ShowAt(s, list, Clamp(new Rectangle(x, y, size.Width, size.Height), screen).Location, opacity);
        }

        static Rectangle Clamp(Rectangle r, Rectangle screen)
        {
            int x = Math.Max(screen.X, Math.Min(r.X, screen.Right - r.Width));
            int y = Math.Max(screen.Y, Math.Min(r.Y, screen.Bottom - r.Height));
            return new Rectangle(x, y, r.Width, r.Height);
        }

        void ShowAt(LabelStyle s, List<LabelEntry> list, Point p, double opacity)
        {
            style = s; entries = new List<LabelEntry>(list); topLeft = p;
            alpha = (byte)Math.Max(25, Math.Min(255, (int)Math.Round(opacity * 255)));
            Redraw();
            if (!shown) { ShowWindow(Handle, SW_SHOWNOACTIVATE); shown = true; }
        }

        public void HideLabel()
        {
            flashTimer.Stop(); flashTicksLeft = 0; flashOn = false;
            if (shown) { ShowWindow(Handle, SW_HIDE); shown = false; }
        }

        // Flashes the tagged boxes 'times' times (bright, normal, bright...), then stays normal.
        public void StartFlash(int times)
        {
            if (!style.Flash) return;
            flashTicksLeft = Math.Max(1, times) * 2;
            flashOn = true;
            Redraw();
            flashTimer.Stop(); flashTimer.Start();
        }

        void FlashTick()
        {
            flashTicksLeft--;
            if (flashTicksLeft <= 0) { flashTimer.Stop(); flashOn = false; }
            else flashOn = !flashOn;
            if (shown) Redraw();
        }

        public void ReassertTopmost()
        {
            try { if (shown) SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE); } catch (Exception) { }
        }

        void Redraw()
        {
            if (entries.Count == 0) return;
            using (Bitmap bmp = LabelRenderer.Render(style, entries, flashOn)) SetBitmap(bmp);
        }

        void SetBitmap(Bitmap bmp)
        {
            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memDc = CreateCompatibleDC(screenDc);
            IntPtr hBmp = IntPtr.Zero, old = IntPtr.Zero;
            try
            {
                hBmp = bmp.GetHbitmap(Color.FromArgb(0));
                old = SelectObject(memDc, hBmp);
                SZ size = new SZ(bmp.Width, bmp.Height);
                PT src = new PT(0, 0);
                PT dst = new PT(topLeft.X, topLeft.Y);
                BLEND bl = new BLEND();
                bl.Op = AC_SRC_OVER; bl.Flags = 0; bl.Alpha = alpha; bl.Format = AC_SRC_ALPHA;
                UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref bl, ULW_ALPHA);
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, screenDc);
                if (hBmp != IntPtr.Zero) { SelectObject(memDc, old); DeleteObject(hBmp); }
                DeleteDC(memDc);
            }
        }

        protected override void Dispose(bool disposing)
        {
            try { flashTimer.Stop(); flashTimer.Dispose(); } catch (Exception) { }
            base.Dispose(disposing);
        }
    }
#endif
}
