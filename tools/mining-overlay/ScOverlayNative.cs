// ScOverlayNative.cs - Win32 / WinForms helpers for sc-mining-overlay.ps1
// Compiled at run time by PowerShell 5.1 (Add-Type), so this file sticks to C# 5 syntax.
//
// SAFETY RULES (by design):
//  * The overlay window is created with WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_LAYERED |
//    WS_EX_TOOLWINDOW | WS_EX_TOPMOST, is only ever shown with SW_SHOWNOACTIVATE and moved with
//    SWP_NOACTIVATE, answers WM_MOUSEACTIVATE with MA_NOACTIVATE and WM_NCHITTEST with HTTRANSPARENT.
//  * Nothing in here sends keyboard or mouse input (no SendInput / mouse_event / keybd_event / SetCursorPos).
//  * Screen access is read-only (Graphics.CopyFromScreen).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ScMining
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

        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);
        [DllImport("user32.dll")] public static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);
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

    // Click-through, focus-less, always-on-top text box.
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

        // Create the native window without activating it, then hide it until there is something to show.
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

        // Position relative to a screen: anchor is top-left, top-center, top-right, bottom-left, bottom-center, bottom-right, center.
        public void Place(Rectangle screen, string anchor, int offsetX, int offsetY)
        {
            string a = (anchor ?? "top-right").ToLowerInvariant();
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

    // Full-screen frozen screenshot; drag a rectangle with the mouse. Used by -Setup only (before the game is running).
    public class RegionPicker : Form
    {
        Bitmap shot;
        Point screenOrigin;
        Point dragStart;
        Rectangle rect = Rectangle.Empty;
        bool dragging = false;
        public Rectangle Result = Rectangle.Empty;   // in screen coordinates
        public bool Accepted = false;

        public RegionPicker(Bitmap screenshot, Rectangle screenBounds)
        {
            shot = screenshot;
            screenOrigin = screenBounds.Location;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = screenBounds;
            TopMost = true;
            ShowInTaskbar = false;
            Cursor = Cursors.Cross;
            KeyPreview = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            dragging = true;
            dragStart = e.Location;
            rect = new Rectangle(e.Location, new Size(0, 0));
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!dragging) return;
            int x = Math.Min(dragStart.X, e.X), y = Math.Min(dragStart.Y, e.Y);
            rect = new Rectangle(x, y, Math.Abs(e.X - dragStart.X), Math.Abs(e.Y - dragStart.Y));
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false;
            Invalidate();
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            Accept();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { Accepted = false; Close(); }
            else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Return) { Accept(); }
        }

        void Accept()
        {
            if (rect.Width >= 8 && rect.Height >= 8)
            {
                Result = new Rectangle(rect.X + screenOrigin.X, rect.Y + screenOrigin.Y, rect.Width, rect.Height);
                Accepted = true;
                Close();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.DrawImageUnscaled(shot, 0, 0);
            using (SolidBrush dim = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
            {
                g.FillRectangle(dim, 0, 0, Width, Height);
            }
            if (rect.Width > 0 && rect.Height > 0)
            {
                g.DrawImage(shot, rect, rect, GraphicsUnit.Pixel);
                using (Pen p = new Pen(Color.Red, 2)) { g.DrawRectangle(p, rect); }
                string size = rect.Width + " x " + rect.Height + "  at " + (rect.X + screenOrigin.X) + "," + (rect.Y + screenOrigin.Y);
                using (Font f = new Font("Verdana", 14f, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    g.DrawString(size, f, Brushes.Yellow, rect.X, Math.Max(0, rect.Y - 22));
                }
            }
            string help = "Drag a box tightly around the scan signature number.  Enter or double-click = save    Esc = cancel    drag again to redo";
            using (Font f = new Font("Verdana", 20f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                g.FillRectangle(Brushes.Black, 0, 0, Width, 40);
                g.DrawString(help, f, Brushes.White, 12, 8);
            }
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

        static byte[] ReadBytes(Bitmap bmp, out int stride)
        {
            Rectangle r = new Rectangle(0, 0, bmp.Width, bmp.Height);
            BitmapData bd = bmp.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            stride = bd.Stride;
            byte[] buf = new byte[Math.Abs(bd.Stride) * bmp.Height];
            Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
            bmp.UnlockBits(bd);
            return buf;
        }

        // Cheap fingerprint so identical frames skip OCR.
        public static long Hash(Bitmap bmp)
        {
            int stride;
            byte[] buf = ReadBytes(bmp, out stride);
            unchecked
            {
                long h = 1469598103934665603L;
                for (int i = 0; i < buf.Length; i += 3)
                {
                    h = (h ^ buf[i]) * 1099511628211L;
                }
                return h;
            }
        }

        // Difference between the bright (99th) and dark (1st) luminance percentile; ~0 means an empty/flat region.
        public static int Contrast(Bitmap bmp)
        {
            int stride;
            byte[] buf = ReadBytes(bmp, out stride);
            int[] hist = new int[256];
            int total = 0;
            for (int y = 0; y < bmp.Height; y++)
            {
                for (int x = 0; x < bmp.Width; x++)
                {
                    int i = y * stride + x * 4;
                    int lum = (buf[i + 2] * 299 + buf[i + 1] * 587 + buf[i] * 114) / 1000;
                    hist[lum]++;
                    total++;
                }
            }
            if (total == 0) return 0;
            int lowCut = total / 100, highCut = total / 100;
            int acc = 0, lo = 0, hi = 255;
            for (int v = 0; v < 256; v++) { acc += hist[v]; if (acc > lowCut) { lo = v; break; } }
            acc = 0;
            for (int v = 255; v >= 0; v--) { acc += hist[v]; if (acc > highCut) { hi = v; break; } }
            return hi - lo;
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

        // Scale up, grayscale, threshold, and output black text on a white background with a white margin.
        // threshold = 0 means automatic (Otsu). brightText = true when the HUD digits are lighter than their background.
        public static Bitmap Preprocess(Bitmap src, int scale, int threshold, bool brightText, int margin)
        {
            if (scale < 1) scale = 1;
            int w = src.Width * scale, h = src.Height * scale;
            Bitmap big = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(big))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(src, new Rectangle(0, 0, w, h));
            }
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
