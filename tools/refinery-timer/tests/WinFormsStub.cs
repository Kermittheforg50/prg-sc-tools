// Minimal stand-ins for System.Windows.Forms so the real file can be type-checked on Linux.
using System;
using System.Drawing;
using System.Collections.Generic;
namespace System.Windows.Forms
{
    public interface IWin32Window { IntPtr Handle { get; } }
    public struct Message { public int Msg; public IntPtr WParam; public IntPtr LParam; public IntPtr Result; }
    public class CreateParams { public int ExStyle; public int Style; public IntPtr Parent; }
    public class NativeWindow { public IntPtr Handle { get { return IntPtr.Zero; } } public virtual void CreateHandle(CreateParams cp) { } public virtual void DestroyHandle() { } protected virtual void WndProc(ref Message m) { } }
    public enum FormBorderStyle { None, FixedDialog }
    public enum FormStartPosition { Manual, CenterScreen }
    [Flags] public enum ControlStyles { OptimizedDoubleBuffer = 1, AllPaintingInWmPaint = 2, UserPaint = 4 }
    public enum AutoSizeMode { GrowAndShrink }
    public enum FlowDirection { TopDown, LeftToRight, RightToLeft }
    public enum DockStyle { Top, Bottom, Fill }
    public enum DialogResult { None, OK, Cancel }
    public struct Padding { public Padding(int all) { } public Padding(int l, int t, int r, int b) { } }
    public class PaintEventArgs : EventArgs { public Graphics Graphics { get { return null; } } }
    public class ControlCollection { public void Add(Control c) { } public void Remove(Control c) { } }
    public class Control : IWin32Window
    {
        public IntPtr Handle { get { return IntPtr.Zero; } }
        public bool IsHandleCreated { get { return true; } }
        public string Text { get; set; }
        public bool AutoSize { get; set; }
        public Size MaximumSize { get; set; }
        public Padding Margin { get; set; }
        public Padding Padding { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public Size Size { get; set; }
        public DockStyle Dock { get; set; }
        public Font Font { get; set; }
        public Color ForeColor { get; set; }
        public Color BackColor { get; set; }
        public object Tag { get; set; }
        public bool Enabled { get; set; }
        public ControlCollection Controls { get { return new ControlCollection(); } }
        public void Select() { }
        public void Invalidate() { }
        public void BringToFront() { }
        public void Show() { }
        protected void SetStyle(ControlStyles s, bool v) { }
        protected virtual CreateParams CreateParams { get { return new CreateParams(); } }
        protected virtual void OnHandleCreated(EventArgs e) { }
        protected virtual void OnPaint(PaintEventArgs e) { }
        protected virtual void WndProc(ref Message m) { }
        protected virtual void Dispose(bool disposing) { }
        public event EventHandler Click;
        protected void RaiseClick() { if (Click != null) Click(this, EventArgs.Empty); }
    }
    public class Label : Control { public ContentAlignment TextAlign { get; set; } }
    public class TextBox : Control { }
    public class Button : Control { public DialogResult DialogResult { get; set; } }
    public class NumericUpDown : Control { public decimal Minimum { get; set; } public decimal Maximum { get; set; } public decimal Value { get; set; } }
    public class FlowLayoutPanel : Control { public FlowDirection FlowDirection { get; set; } public bool WrapContents { get; set; } public bool AutoScroll { get; set; } public AutoSizeMode AutoSizeMode { get; set; } }
    public class Form : Control
    {
        public FormBorderStyle FormBorderStyle { get; set; }
        public bool ShowInTaskbar { get; set; }
        public FormStartPosition StartPosition { get; set; }
        public bool TopMost { get; set; }
        public bool MaximizeBox { get; set; }
        public bool MinimizeBox { get; set; }
        public AutoSizeMode AutoSizeMode { get; set; }
        public Button AcceptButton { get; set; }
        public Button CancelButton { get; set; }
        public DialogResult DialogResult { get; set; }
        protected virtual bool ShowWithoutActivation { get { return false; } }
        protected virtual void OnShown(EventArgs e) { }
        public void Activate() { }
        public void Close() { }
    }
    public static class MessageBox { public static DialogResult Show(IWin32Window owner, string text, string caption) { return DialogResult.OK; } }
}
