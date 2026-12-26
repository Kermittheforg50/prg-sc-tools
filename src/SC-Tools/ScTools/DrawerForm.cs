using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ScTools;

public class DrawerForm : Form
{
	private struct CursorPoint
	{
		public int X;

		public int Y;
	}

	private struct CursorInfo
	{
		public int Size;

		public int Flags;

		public nint Cursor;

		public CursorPoint Position;
	}

	private const int WS_EX_TOPMOST = 8;

	private const int WS_EX_TOOLWINDOW = 128;

	private const int WS_EX_NOACTIVATE = 134217728;

	private const int GWL_EXSTYLE = -20;

	private const int WM_MOUSEACTIVATE = 33;

	private const int MA_NOACTIVATE = 3;

	private const int WM_HOTKEY = 786;

	private const int WS_EX_TRANSPARENT = 32;

	private const int WS_EX_LAYERED = 524288;

	private const uint LWA_ALPHA = 2u;

	private const int CURSOR_SHOWING = 1;

	private bool clickThrough;

	private static nint lastForeground = IntPtr.Zero;

	private static string lastForegroundName = "";

	private readonly List<int> hotkeyIds = new List<int>();

	private bool typing;

	private nint previousForeground = IntPtr.Zero;

	public int LastHotkey;

	public bool Typing => typing;

	protected override bool ShowWithoutActivation => true;

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ExStyle |= 0x8000088;
			if (clickThrough)
			{
				createParams.ExStyle |= 0x80020;
			}
			return createParams;
		}
	}

	public bool ClickThrough => clickThrough;

	public int HotkeyCount => hotkeyIds.Count;

	public event EventHandler HotkeyPressed;

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

	[DllImport("user32.dll")]
	private static extern bool UnregisterHotKey(nint hWnd, int id);

	[DllImport("user32.dll")]
	private static extern nint GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(nint hWnd);

	[DllImport("user32.dll")]
	private static extern bool IsWindow(nint hWnd);

	[DllImport("user32.dll")]
	private static extern int GetWindowLong(nint hWnd, int nIndex);

	[DllImport("user32.dll")]
	private static extern int SetWindowLong(nint hWnd, int nIndex, int dwNewLong);

	[DllImport("user32.dll")]
	private static extern bool SetWindowDisplayAffinity(nint hWnd, uint dwAffinity);

	[DllImport("user32.dll")]
	private static extern bool GetCursorInfo(ref CursorInfo info);

	[DllImport("user32.dll")]
	private static extern bool SetLayeredWindowAttributes(nint hWnd, uint colorKey, byte alpha, uint flags);

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(nint hWnd, out uint processId);

	public DrawerForm()
	{
		FormBorderStyle = (FormBorderStyle)0;
		ShowInTaskbar = false;
		StartPosition = (FormStartPosition)0;
		TopMost = true;
		SetStyle((ControlStyles)139282, true);
	}

	public void SetClickThrough(bool on)
	{
		clickThrough = on;
		if (!OnWindows() || !IsHandleCreated)
		{
			return;
		}
		try
		{
			int num = GetWindowLong(Handle, -20);
			if (on)
			{
				if ((num & 0x80000) == 0)
				{
					num |= 0x80000;
					SetWindowLong(Handle, -20, num);
					int num2 = (int)Math.Round(Opacity * 255.0);
					if (num2 < 1)
					{
						num2 = 1;
					}
					if (num2 > 255)
					{
						num2 = 255;
					}
					SetLayeredWindowAttributes(Handle, 0u, (byte)num2, 2u);
				}
				num |= 0x20;
			}
			else
			{
				num &= -33;
			}
			SetWindowLong(Handle, -20, num);
		}
		catch (Exception)
		{
		}
	}

	public static bool CursorShowing()
	{
		if (!OnWindows())
		{
			return true;
		}
		try
		{
			CursorInfo info = default(CursorInfo);
			info.Size = Marshal.SizeOf(typeof(CursorInfo));
			if (!GetCursorInfo(ref info))
			{
				return true;
			}
			return (info.Flags & 1) != 0;
		}
		catch (Exception)
		{
			return true;
		}
	}

	public static string ForegroundProcessName()
	{
		if (!OnWindows())
		{
			return "";
		}
		try
		{
			nint foregroundWindow = GetForegroundWindow();
			if (foregroundWindow == IntPtr.Zero)
			{
				return "";
			}
			if (foregroundWindow == lastForeground)
			{
				return lastForegroundName;
			}
			GetWindowThreadProcessId(foregroundWindow, out var processId);
			string result = "";
			try
			{
				using Process process = Process.GetProcessById((int)processId);
				result = process.ProcessName;
			}
			catch (Exception)
			{
				result = "";
			}
			lastForeground = foregroundWindow;
			lastForegroundName = result;
			return result;
		}
		catch (Exception)
		{
			return "";
		}
	}

	private static bool OnWindows()
	{
		return Environment.OSVersion.Platform == PlatformID.Win32NT;
	}

	protected override void WndProc(ref Message m)
	{
		if (m.Msg == 33 && !typing)
		{
			m.Result = new IntPtr(3);
		}
		else if (m.Msg == 786)
		{
			LastHotkey = ((IntPtr)(nint)m.WParam).ToInt32();
			EventHandler hotkeyPressed = this.HotkeyPressed;
			if (hotkeyPressed != null)
			{
				try
				{
					hotkeyPressed(this, EventArgs.Empty);
				}
				catch (Exception)
				{
				}
			}
		}
		else
		{
			base.WndProc(ref m);
		}
	}

	public bool RegisterHotkey(int id, int modifiers, int virtualKey)
	{
		try
		{
			if (!OnWindows())
			{
				return false;
			}
			if (hotkeyIds.Contains(id))
			{
				UnregisterHotKey(Handle, id);
				hotkeyIds.Remove(id);
			}
			if (RegisterHotKey(Handle, id, (uint)modifiers, (uint)virtualKey))
			{
				hotkeyIds.Add(id);
				return true;
			}
		}
		catch (Exception)
		{
		}
		return false;
	}

	public void UnregisterHotkeys()
	{
		try
		{
			if (OnWindows() && IsHandleCreated)
			{
				foreach (int hotkeyId in hotkeyIds)
				{
					UnregisterHotKey(Handle, hotkeyId);
				}
			}
		}
		catch (Exception)
		{
		}
		hotkeyIds.Clear();
	}

	private void SetNoActivate(bool on)
	{
		try
		{
			if (OnWindows() && IsHandleCreated)
			{
				int windowLong = GetWindowLong(Handle, -20);
				windowLong = ((!on) ? (windowLong & -134217729) : (windowLong | 0x8000000));
				SetWindowLong(Handle, -20, windowLong);
			}
		}
		catch (Exception)
		{
		}
	}

	public void BeginTyping()
	{
		if (typing)
		{
			return;
		}
		try
		{
			nint num = (OnWindows() ? GetForegroundWindow() : IntPtr.Zero);
			if (num != (nint)Handle)
			{
				previousForeground = num;
			}
			typing = true;
			SetNoActivate(on: false);
			if (OnWindows())
			{
				SetForegroundWindow(Handle);
			}
			Activate();
		}
		catch (Exception)
		{
		}
	}

	public void EndTyping(bool giveBack)
	{
		if (!typing)
		{
			return;
		}
		typing = false;
		SetNoActivate(on: true);
		try
		{
			nint num = previousForeground;
			previousForeground = IntPtr.Zero;
			if (giveBack && OnWindows() && num != IntPtr.Zero && IsWindow(num))
			{
				SetForegroundWindow(num);
			}
		}
		catch (Exception)
		{
		}
	}

	protected override void OnDeactivate(EventArgs e)
	{
		base.OnDeactivate(e);
		if (typing)
		{
			typing = false;
			previousForeground = IntPtr.Zero;
			SetNoActivate(on: true);
		}
	}

	public void SetCaptureExcluded(bool excluded)
	{
		try
		{
			if (OnWindows() && IsHandleCreated)
			{
				SetWindowDisplayAffinity(Handle, excluded ? 17u : 0u);
			}
		}
		catch (Exception)
		{
		}
	}

	public static nint CurrentForeground()
	{
		try
		{
			if (OnWindows())
			{
				return GetForegroundWindow();
			}
		}
		catch (Exception)
		{
		}
		return IntPtr.Zero;
	}

	public static void GiveFocusTo(nint window)
	{
		try
		{
			if (OnWindows() && window != IntPtr.Zero && IsWindow(window))
			{
				SetForegroundWindow(window);
			}
		}
		catch (Exception)
		{
		}
	}

	protected override void Dispose(bool disposing)
	{
		UnregisterHotkeys();
		base.Dispose(disposing);
	}
}
