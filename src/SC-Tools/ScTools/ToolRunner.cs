using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;

namespace ScTools;

public class ToolRunner : IDisposable
{
	public ConcurrentQueue<string> Lines = new ConcurrentQueue<string>();

	public bool StopRequested;

	public int MaxQueued = 5000;

	private Process proc;

	private int pid;

	public int Pid
	{
		get
		{
			if (proc != null)
			{
				return pid;
			}
			return 0;
		}
	}

	public bool HasProcess => proc != null;

	public bool IsRunning
	{
		get
		{
			if (proc == null)
			{
				return false;
			}
			try
			{
				return !proc.HasExited;
			}
			catch (Exception)
			{
				return false;
			}
		}
	}

	public int ExitCode
	{
		get
		{
			if (proc == null)
			{
				return 0;
			}
			try
			{
				return proc.HasExited ? proc.ExitCode : 0;
			}
			catch (Exception)
			{
				return -1;
			}
		}
	}

	private void Enqueue(string kind, string data)
	{
		if (data != null && Lines.Count < MaxQueued)
		{
			Lines.Enqueue(kind + "|" + data);
		}
	}

	public bool Start(string exe, string args, string workDir, out string error)
	{
		error = "";
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(exe, args);
			processStartInfo.WorkingDirectory = workDir;
			processStartInfo.UseShellExecute = false;
			processStartInfo.CreateNoWindow = true;
			processStartInfo.RedirectStandardOutput = true;
			processStartInfo.RedirectStandardError = true;
			processStartInfo.StandardOutputEncoding = Encoding.UTF8;
			processStartInfo.StandardErrorEncoding = Encoding.UTF8;
			processStartInfo.EnvironmentVariables["SC_TOOLS_LAUNCHED"] = "1";
			Process process = new Process();
			process.StartInfo = processStartInfo;
			process.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
			{
				Enqueue("O", e.Data);
			};
			process.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
			{
				Enqueue("E", e.Data);
			};
			process.Start();
			proc = process;
			pid = process.Id;
			NativeUtil.AddToKillOnCloseJob(process);
			process.BeginOutputReadLine();
			process.BeginErrorReadLine();
			return true;
		}
		catch (Exception ex)
		{
			error = ex.Message;
			proc = null;
			return false;
		}
	}

	public void Kill()
	{
		StopRequested = true;
		if (proc == null)
		{
			return;
		}
		try
		{
			if (proc.HasExited)
			{
				return;
			}
			if (NativeUtil.IsWindows())
			{
				Process process = Process.Start(new ProcessStartInfo("taskkill.exe", "/PID " + pid + " /T /F")
				{
					UseShellExecute = false,
					CreateNoWindow = true
				});
				if (process != null)
				{
					process.WaitForExit(5000);
					process.Dispose();
				}
			}
			if (!proc.HasExited)
			{
				proc.Kill();
			}
			proc.WaitForExit(3000);
		}
		catch (Exception)
		{
		}
	}

	public bool WaitForExit(int ms)
	{
		if (proc == null)
		{
			return true;
		}
		try
		{
			return proc.WaitForExit(ms);
		}
		catch (Exception)
		{
			return true;
		}
	}

	public void Dispose()
	{
		if (proc != null)
		{
			try
			{
				proc.Dispose();
			}
			catch (Exception)
			{
			}
			proc = null;
		}
	}
}
