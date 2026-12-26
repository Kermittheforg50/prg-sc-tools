using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class AutocompletePopup : IDisposable
{
	private readonly TextBox box;

	private readonly Func<IEnumerable<string>> getItems;

	private readonly Action<string> onPick;

	private readonly ListBox list;

	private readonly int maxResults;

	private bool suppress;

	private Control host;

	public AutocompletePopup(TextBox box, UiTheme ui, Func<IEnumerable<string>> getItems, Action<string> onPick = null, int maxResults = 14)
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Expected O, but got Unknown
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Expected O, but got Unknown
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Expected O, but got Unknown
		AutocompletePopup autocompletePopup = this;
		this.box = box;
		this.getItems = getItems;
		this.onPick = onPick;
		this.maxResults = maxResults;
		list = new ListBox
		{
			Visible = false,
			BackColor = UiTheme.PanelHi,
			ForeColor = UiTheme.Text,
			BorderStyle = (BorderStyle)1,
			Font = ui.Body,
			IntegralHeight = false,
			TabStop = false
		};
		((Control)list).MouseDown += (MouseEventHandler)delegate(object? s, MouseEventArgs e)
		{
			int num = autocompletePopup.list.IndexFromPoint(e.Location);
			if (num >= 0 && num < autocompletePopup.list.Items.Count)
			{
				autocompletePopup.Accept(autocompletePopup.list.Items[num].ToString());
			}
		};
		((Control)box).TextChanged += delegate
		{
			if (!autocompletePopup.suppress && ((Control)box).Focused)
			{
				autocompletePopup.Refresh();
			}
		};
		((Control)box).Enter += delegate
		{
			if (!autocompletePopup.suppress)
			{
				autocompletePopup.Refresh();
			}
		};
		((Control)box).Leave += delegate
		{
			if (((Control)box).IsDisposed || !((Control)box).IsHandleCreated)
			{
				autocompletePopup.Hide();
				return;
			}
			try
			{
				((Control)box).BeginInvoke((Action)delegate
				{
					if (!((Control)autocompletePopup.list).IsDisposed && !((Control)autocompletePopup.list).Focused && !((Control)box).Focused)
					{
						autocompletePopup.Hide();
					}
				});
			}
			catch
			{
				autocompletePopup.Hide();
			}
		};
		((Control)box).KeyDown += (KeyEventHandler)delegate(object? s, KeyEventArgs e)
		{
			//IL_0030: Unknown result type (might be due to invalid IL or missing references)
			//IL_0037: Invalid comparison between Unknown and I4
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Invalid comparison between Unknown and I4
			//IL_0098: Unknown result type (might be due to invalid IL or missing references)
			//IL_009f: Invalid comparison between Unknown and I4
			//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f1: Invalid comparison between Unknown and I4
			//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fb: Invalid comparison between Unknown and I4
			//IL_018e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0195: Invalid comparison between Unknown and I4
			//IL_0170: Unknown result type (might be due to invalid IL or missing references)
			//IL_0177: Invalid comparison between Unknown and I4
			if (!((Control)autocompletePopup.list).Visible)
			{
				if ((int)e.KeyCode == 40)
				{
					autocompletePopup.Refresh();
					e.Handled = true;
				}
			}
			else if ((int)e.KeyCode == 40)
			{
				if (autocompletePopup.list.Items.Count > 0)
				{
					((ListControl)autocompletePopup.list).SelectedIndex = Math.Min(autocompletePopup.list.Items.Count - 1, ((ListControl)autocompletePopup.list).SelectedIndex + 1);
				}
				e.Handled = true;
			}
			else if ((int)e.KeyCode == 38)
			{
				if (autocompletePopup.list.Items.Count > 0)
				{
					((ListControl)autocompletePopup.list).SelectedIndex = Math.Max(0, ((ListControl)autocompletePopup.list).SelectedIndex - 1);
				}
				e.Handled = true;
			}
			else if ((int)e.KeyCode == 13 || (int)e.KeyCode == 9)
			{
				if (((ListControl)autocompletePopup.list).SelectedIndex >= 0 && ((ListControl)autocompletePopup.list).SelectedIndex < autocompletePopup.list.Items.Count)
				{
					autocompletePopup.Accept(autocompletePopup.list.Items[((ListControl)autocompletePopup.list).SelectedIndex].ToString());
					if ((int)e.KeyCode == 13)
					{
						e.SuppressKeyPress = true;
					}
				}
				else
				{
					autocompletePopup.Hide();
				}
			}
			else if ((int)e.KeyCode == 27)
			{
				autocompletePopup.Hide();
				e.SuppressKeyPress = true;
			}
		};
		((Component)(object)box).Disposed += delegate
		{
			autocompletePopup.Dispose();
		};
	}

	public void SetTextSilently(string text)
	{
		suppress = true;
		try
		{
			((Control)box).Text = text ?? "";
		}
		finally
		{
			suppress = false;
		}
		Hide();
	}

	private void EnsureHost()
	{
		Form val = ((Control)box).FindForm();
		if (val != null && val != host)
		{
			host = (Control)(object)val;
			if (!host.Controls.Contains((Control)(object)list))
			{
				host.Controls.Add((Control)(object)list);
			}
		}
	}

	private void Refresh()
	{
		EnsureHost();
		if (host == null || ((Control)box).IsDisposed)
		{
			return;
		}
		List<string> list = FuzzySearch.Match(((Control)box).Text, getItems(), maxResults);
		if (HiddenHangarShip.IsUnlockQuery(((Control)box).Text) && !list.Exists((string s) => string.Equals(s, HiddenHangarShip.Name, StringComparison.OrdinalIgnoreCase)))
		{
			list.Insert(0, HiddenHangarShip.Name);
		}
		if (list.Count == 0)
		{
			Hide();
			return;
		}
		if (list.Count == 1 && string.Equals(list[0], ((Control)box).Text.Trim(), StringComparison.OrdinalIgnoreCase))
		{
			Hide();
			return;
		}
		this.list.BeginUpdate();
		this.list.Items.Clear();
		foreach (string item in list)
		{
			this.list.Items.Add((object)item);
		}
		((ListControl)this.list).SelectedIndex = 0;
		this.list.EndUpdate();
		Point point = host.PointToClient(((Control)box).PointToScreen(new Point(0, ((Control)box).Height)));
		int num = Math.Max(20, this.list.ItemHeight);
		int num2 = Math.Min(Math.Max(list.Count, 1) * num + 6, 220);
		int num3 = Math.Max(((Control)box).Width, 240);
		if (point.X + num3 > host.ClientSize.Width - 8)
		{
			point.X = Math.Max(8, host.ClientSize.Width - num3 - 8);
		}
		if (point.Y + num2 > host.ClientSize.Height - 8)
		{
			point.Y = Math.Max(8, point.Y - ((Control)box).Height - num2);
		}
		((Control)this.list).Bounds = new Rectangle(point.X, point.Y, num3, num2);
		((Control)this.list).Visible = true;
		((Control)this.list).BringToFront();
	}

	private void Accept(string val)
	{
		suppress = true;
		try
		{
			((Control)box).Text = val;
			((TextBoxBase)box).SelectionStart = ((TextBoxBase)box).TextLength;
		}
		finally
		{
			suppress = false;
		}
		Hide();
		onPick?.Invoke(val);
	}

	public void Hide()
	{
		if (!((Control)list).IsDisposed)
		{
			((Control)list).Visible = false;
		}
	}

	public void Dispose()
	{
		try
		{
			if (host != null && !host.IsDisposed)
			{
				host.Controls.Remove((Control)(object)list);
			}
		}
		catch
		{
		}
		if (!((Control)list).IsDisposed)
		{
			((Component)(object)list).Dispose();
		}
	}
}
