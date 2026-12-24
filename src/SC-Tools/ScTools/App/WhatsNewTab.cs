using System;
using System.IO;
using System.Windows.Forms;

namespace ScTools.App;

public sealed class WhatsNewTab : Panel
{
	public WhatsNewTab(string root, UiTheme ui)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		Dock = (DockStyle)5;
		BackColor = UiTheme.Bg;
		Padding = new Padding(14);
		Label val = ui.MakeLabel("What's New in SC Tools 3.0.3", muted: false, ui.Name12);
		((Control)val).Dock = (DockStyle)1;
		((Control)val).Padding = new Padding(0, 0, 0, 8);
		TextBox val2 = ui.MakeTextBox(multiline: true, readOnly: true);
		((Control)val2).Dock = (DockStyle)5;
		((Control)val2).Font = ui.Body;
		((Control)val2).Text = ReadNotes(root);
		Controls.Add((Control)(object)val2);
		Controls.Add((Control)(object)val);
	}

	public static string ReadNotes(string root)
	{
		string path = Path.Combine(root, "CHANGELOG.md");
		if (File.Exists(path))
		{
			try
			{
				return File.ReadAllText(path).Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
			}
			catch (Exception ex)
			{
				return "Could not read CHANGELOG.md: " + ex.Message;
			}
		}
		return "CHANGELOG.md was not found next to SC-Tools.exe.";
	}
}
