using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ScTools;

public static class NativeUtil
{
	private struct BASIC_LIMIT
	{
		public long PerProcessUserTimeLimit;

		public long PerJobUserTimeLimit;

		public uint LimitFlags;

		public nuint MinimumWorkingSetSize;

		public nuint MaximumWorkingSetSize;

		public uint ActiveProcessLimit;

		public nuint Affinity;

		public uint PriorityClass;

		public uint SchedulingClass;
	}

	private struct IO_COUNTERS
	{
		public ulong ReadOperationCount;

		public ulong WriteOperationCount;

		public ulong OtherOperationCount;

		public ulong ReadTransferCount;

		public ulong WriteTransferCount;

		public ulong OtherTransferCount;
	}

	private struct EXTENDED_LIMIT
	{
		public BASIC_LIMIT Basic;

		public IO_COUNTERS Io;

		public nuint ProcessMemoryLimit;

		public nuint JobMemoryLimit;

		public nuint PeakProcessMemoryUsed;

		public nuint PeakJobMemoryUsed;
	}

	private struct RECT
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct MONITORINFOEX
	{
		public int cbSize;

		public RECT rcMonitor;

		public RECT rcWork;

		public uint dwFlags;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string szDevice;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct DISPLAY_DEVICE
	{
		public int cb;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string DeviceName;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string DeviceString;

		public int StateFlags;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string DeviceID;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string DeviceKey;
	}

	private delegate bool MonitorEnumProc(nint hMon, nint hdc, ref RECT r, nint data);

	private static nint job = IntPtr.Zero;

	private static bool jobTried = false;

	[DllImport("user32.dll")]
	private static extern bool SetProcessDPIAware();

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern nint CreateJobObject(nint attrs, string name);

	[DllImport("kernel32.dll")]
	private static extern bool SetInformationJobObject(nint job, int infoClass, nint info, uint size);

	[DllImport("kernel32.dll")]
	private static extern bool AssignProcessToJobObject(nint job, nint process);

	[DllImport("user32.dll")]
	private static extern short GetAsyncKeyState(int vKey);

	[DllImport("user32.dll")]
	private static extern int GetWindowLong(nint hWnd, int nIndex);

	[DllImport("user32.dll")]
	private static extern int SetWindowLong(nint hWnd, int nIndex, int dwNewLong);

	public static bool IsKeyDown(int virtualKey)
	{
		try
		{
			if (!IsWindows())
			{
				return false;
			}
			return (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
		}
		catch (Exception)
		{
			return false;
		}
	}

	public static void MakeClickThrough(nint handle)
	{
		try
		{
			if (IsWindows())
			{
				int windowLong = GetWindowLong(handle, -20);
				SetWindowLong(handle, -20, windowLong | 0x20 | 0x80 | 0x80000 | 0x8000000);
			}
		}
		catch (Exception)
		{
		}
	}

	[DllImport("user32.dll")]
	private static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

	[DllImport("user32.dll")]
	private static extern bool ShowWindow(nint hWnd, int nCmdShow);

	[DllImport("user32.dll")]
	private static extern bool SetWindowDisplayAffinity(nint hWnd, uint dwAffinity);

	public static void ExcludeFromCapture(nint handle)
	{
		try
		{
			if (IsWindows())
			{
				SetWindowDisplayAffinity(handle, 17u);
			}
		}
		catch (Exception)
		{
		}
	}

	public static void ShowNoActivate(nint handle, int x, int y, int width, int height)
	{
		try
		{
			if (IsWindows())
			{
				ShowWindow(handle, 4);
				SetWindowPos(handle, new IntPtr(-1), x, y, width, height, 80u);
			}
		}
		catch (Exception)
		{
		}
	}

	public static void HideWindow(nint handle)
	{
		try
		{
			if (IsWindows())
			{
				ShowWindow(handle, 0);
			}
		}
		catch (Exception)
		{
		}
	}

	public static void KeepOnTop(nint handle)
	{
		try
		{
			if (IsWindows())
			{
				SetWindowPos(handle, new IntPtr(-1), 0, 0, 0, 0, 19u);
			}
		}
		catch (Exception)
		{
		}
	}

	[DllImport("user32.dll")]
	private static extern bool EnumDisplayMonitors(nint hdc, nint clip, MonitorEnumProc proc, nint data);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern bool GetMonitorInfo(nint hMon, ref MONITORINFOEX info);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern bool EnumDisplayDevices(string device, uint devNum, ref DISPLAY_DEVICE dd, uint flags);

	public static string[] MonitorLabels()
	{
		List<string> list = new List<string>();
		if (!IsWindows())
		{
			return list.ToArray();
		}
		try
		{
			EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(nint h, nint dc, ref RECT rc, nint d)
			{
				MONITORINFOEX info = default(MONITORINFOEX);
				info.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
				string text = "";
				bool flag = false;
				int num = rc.Right - rc.Left;
				int num2 = rc.Bottom - rc.Top;
				if (GetMonitorInfo(h, ref info))
				{
					text = info.szDevice ?? "";
					flag = (info.dwFlags & 1) != 0;
				}
				string text2 = "";
				try
				{
					DISPLAY_DEVICE dd = default(DISPLAY_DEVICE);
					dd.cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
					if (text.Length > 0 && EnumDisplayDevices(text, 0u, ref dd, 0u))
					{
						text2 = (dd.DeviceString ?? "").Trim();
					}
				}
				catch (Exception)
				{
				}
				if (text2.Length == 0)
				{
					text2 = ((text.Length > 0) ? text : "Monitor");
				}
				string item = list.Count + 1 + ": " + text2 + " (" + num + "x" + num2 + (flag ? ", primary" : "") + ")";
				list.Add(item);
				return true;
			}, IntPtr.Zero);
		}
		catch (Exception)
		{
		}
		return list.ToArray();
	}

	public static bool IsWindows()
	{
		return Environment.OSVersion.Platform == PlatformID.Win32NT;
	}

	public static void MakeDpiAware()
	{
		try
		{
			if (IsWindows())
			{
				SetProcessDPIAware();
			}
		}
		catch (Exception)
		{
		}
	}

	public static bool AddToKillOnCloseJob(Process p)
	{
		if (!IsWindows())
		{
			return false;
		}
		try
		{
			if (!jobTried)
			{
				jobTried = true;
				job = CreateJobObject(IntPtr.Zero, null);
				if (job != IntPtr.Zero)
				{
					EXTENDED_LIMIT structure = default(EXTENDED_LIMIT);
					structure.Basic.LimitFlags = 8192u;
					int num = Marshal.SizeOf(typeof(EXTENDED_LIMIT));
					nint num2 = Marshal.AllocHGlobal(num);
					try
					{
						Marshal.StructureToPtr(structure, num2, fDeleteOld: false);
						if (!SetInformationJobObject(job, 9, num2, (uint)num))
						{
							job = IntPtr.Zero;
						}
					}
					finally
					{
						Marshal.FreeHGlobal(num2);
					}
				}
			}
			if (job == IntPtr.Zero)
			{
				return false;
			}
			return AssignProcessToJobObject(job, p.Handle);
		}
		catch (Exception)
		{
			return false;
		}
	}
}
