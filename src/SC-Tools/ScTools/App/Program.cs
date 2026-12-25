using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

internal static class Program
{
	private static string appRoot;

	[STAThread]
	private static void Main(string[] args)
	{
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Application.SetUnhandledExceptionMode((UnhandledExceptionMode)2);
		}
		catch
		{
		}
		Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
		{
			ReportCrash(e.Exception, "UI thread", fatal: false);
		};
		AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
		{
			ReportCrash((e.ExceptionObject as Exception) ?? new Exception(Convert.ToString(e.ExceptionObject)), "background thread", fatal: true);
		};
		try
		{
			Application.SetHighDpiMode((HighDpiMode)4);
			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(false);
			bool createdNew;
			using (new Mutex(initiallyOwned: true, "Local\\ScToolsLauncherSingleInstance", out createdNew))
			{
				if (!createdNew)
				{
					MessageBox.Show("SC Tools is already open. Look for it in the taskbar or the system tray.", "SC Tools", (MessageBoxButtons)0, (MessageBoxIcon)64);
					return;
				}
				appRoot = SettingsStore.FindRoot();
				Application.Run((Form)(object)new MainForm(appRoot));
			}
		}
		catch (Exception ex)
		{
			ReportCrash(ex, "startup", fatal: true);
		}
	}

	private static void ReportCrash(Exception ex, string where, bool fatal)
	{
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		string text = null;
		try
		{
			string text2 = appRoot;
			if (string.IsNullOrEmpty(text2))
			{
				try
				{
					text2 = SettingsStore.FindRoot();
				}
				catch
				{
					text2 = null;
				}
			}
			if (string.IsNullOrEmpty(text2))
			{
				try
				{
					text2 = Path.GetDirectoryName(Environment.ProcessPath);
				}
				catch
				{
				}
			}
			if (string.IsNullOrEmpty(text2))
			{
				text2 = AppContext.BaseDirectory;
			}
			string text3 = Path.Combine(text2, "my-settings");
			Directory.CreateDirectory(text3);
			text = Path.Combine(text3, "crash.log");
			string contents = "==== " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + where + (fatal ? ", fatal" : "") + "] SC Tools 3.0.3 ====" + Environment.NewLine + ((ex == null) ? "(no exception details)" : ex.ToString()) + Environment.NewLine + Environment.NewLine;
			File.AppendAllText(text, contents);
		}
		catch
		{
		}
		try
		{
			string text4 = ((ex == null) ? "(unknown error)" : (ex.GetType().Name + ": " + ex.Message));
			MessageBox.Show((fatal ? "SC Tools ran into an error and has to close." : "SC Tools ran into an error. It will try to keep running.") + "\n\n" + text4 + "\n\nThe full details were saved to:\n" + (text ?? "my-settings\\crash.log") + "\n\nIf you report this, please include that crash.log file.", "SC Tools - error", (MessageBoxButtons)0, (MessageBoxIcon)16);
		}
		catch
		{
		}
	}
}
