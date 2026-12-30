using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ScTools.Core;

namespace ScTools.App;

public sealed class BlueprintsTab : Panel
{
	private sealed class DetailEntry
	{
		public string Text = "";

		public string Kind = "info";

		public string ItemName = "";

		public string ContractName = "";

		/// <summary>Recipe and mission index for an amber contract row, used to find the linked Rep contract.</summary>
		public Recipe Recipe;

		public int MissionIndex = -1;
	}

	private readonly string root;

	private readonly UiTheme ui;

	private readonly GameData game;

	private readonly LauncherSettings settings;

	private readonly Action<string, string, string> log;

	private readonly Action saveSettings;

	/// <summary>Set by MainForm: open Rep -> Missions and select this contract id. Returns false when not found.</summary>
	public Func<string, bool> OpenRepContract;

	private Recipe shownRecipe;

	private BlueprintData data;

	private RecipeIndex recipes;

	private readonly Dictionary<string, Button> subBtns = new Dictionary<string, Button>();

	private readonly Dictionary<string, Panel> subPanels = new Dictionary<string, Panel>();

	private TextBox wishInput;

	private ListBox wishDetailList;

	private readonly List<DetailEntry> wishDetailEntries = new List<DetailEntry>();

	private TextBox wishNoteBox;

	private Label recFooterLabel;

	private AutocompletePopup acWish;

	private AutocompletePopup acRec;

	private AutocompletePopup acWk;

	private ListBox wishList;

	private Label wishSummary;

	private TextBox recSearch;

	private TextBox recNoteBox;

	private ListBox recList;

	private ListBox recDetailList;

	private Label recOwnedBanner;

	private List<Recipe> recView = new List<Recipe>();

	private List<DetailEntry> recDetailEntries = new List<DetailEntry>();

	private TextBox wkSearch;

	private TextBox wkNoteBox;

	private ListBox wkList;

	private ListBox wkDetailList;

	private List<Recipe> wkView = new List<Recipe>();

	private List<DetailEntry> wkDetailEntries = new List<DetailEntry>();

	private FlowLayoutPanel pinFlow;

	private ListBox ownList;

	private Label ownSummary;

	public BlueprintsTab(string root, UiTheme ui, GameData game, LauncherSettings settings, Action<string, string, string> log, Action saveSettings = null)
	{
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Expected O, but got Unknown
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Expected O, but got Unknown
		//IL_036a: Unknown result type (might be due to invalid IL or missing references)
		this.root = root;
		this.ui = ui;
		this.game = game;
		this.settings = settings;
		this.log = log;
		this.saveSettings = saveSettings;
		recipes = game.Recipes ?? Blueprints.LoadRecipes(root);
		data = Blueprints.ReadData(SettingsStore.SettingsFile(root, "blueprints.json"));
		AutoClearWishlist("startup");
		Dock = (DockStyle)5;
		BackColor = UiTheme.Bg;
		Padding = new Padding(12);
		FlowLayoutPanel val = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			Height = 40,
			BackColor = UiTheme.Bg
		};
		Panel val2 = new Panel
		{
			Dock = (DockStyle)5,
			BackColor = UiTheme.Bg
		};
		(string, string)[] array = new(string, string)[5]
		{
			("wish", "Wishlist"),
			("recipes", "Recipes"),
			("wikelo", "Wikelo"),
			("pinned", "Pinned"),
			("owned", "Owned")
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string) tuple = array[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			Button val3 = ui.MakeButton(item2, primary: false, 110);
			string key = item;
			((Control)val3).Click += delegate
			{
				ShowSub(key);
			};
			subBtns[item] = val3;
			((Control)val).Controls.Add((Control)(object)val3);
		}
		subPanels["wish"] = BuildWishlist();
		subPanels["recipes"] = BuildRecipes();
		subPanels["wikelo"] = BuildWikelo();
		subPanels["pinned"] = BuildPinned();
		subPanels["owned"] = BuildOwned();
		foreach (Panel value in subPanels.Values)
		{
			((Control)value).Dock = (DockStyle)5;
			((Control)value).Visible = false;
			((Control)val2).Controls.Add((Control)(object)value);
		}
		Label val4 = ui.MakeLabel("", muted: true, ui.Small);
		recFooterLabel = val4;
		UpdateFooterLabel();
		((Control)val4).Dock = (DockStyle)2;
		((Control)val4).Padding = new Padding(0, 6, 0, 0);
		Controls.Add((Control)(object)val2);
		Controls.Add((Control)(object)val);
		Controls.Add((Control)(object)val4);
		ShowSub("wish");
	}

	private void AutoClearWishlist(string reason)
	{
		List<string> list = Blueprints.ClearOwnedFromWishlist(data);
		if (list.Count > 0)
		{
			try
			{
				SaveBp();
			}
			catch (Exception ex)
			{
				log?.Invoke("Blueprints", "warn", "Could not save blueprints.json after clearing the Wishlist: " + ex.Message);
			}
			log?.Invoke("Blueprints", "info", "Cleared " + list.Count + " already-owned item(s) from Wishlist (" + reason + "): " + string.Join(", ", list));
		}
	}

	private void SaveBp()
	{
		Blueprints.SaveData(SettingsStore.SettingsFile(root, "blueprints.json"), data);
	}

	private void UpdateFooterLabel()
	{
		if (recFooterLabel == null || recipes == null) return;
		((Control)recFooterLabel).Text = "Recipes: " + recipes.Crafting.Count + " crafting, " + recipes.Wikelo.Count + " Wikelo trades" + ((recipes.GameVersion != "") ? (" (Star Citizen Wiki API, " + recipes.GameVersion + ")") : "");
	}

	private void ReloadRecipes()
	{
		recipes = Blueprints.LoadRecipes(root);
		game.Recipes = recipes;
		UpdateFooterLabel();
		RefreshRecipes();
		RefreshWish();
		RefreshPinned();
	}

	public void ShowSub(string id)
	{
		foreach (KeyValuePair<string, Panel> subPanel in subPanels)
		{
			((Control)subPanel.Value).Visible = subPanel.Key == id;
		}
		foreach (KeyValuePair<string, Button> subBtn in subBtns)
		{
			ui.SetTabActive(subBtn.Value, subBtn.Key == id);
		}
		switch (id)
		{
		case "wish":
			RefreshWish();
			break;
		case "recipes":
			RefreshRecipes();
			break;
		case "wikelo":
			RefreshWikelo();
			break;
		case "pinned":
			RefreshPinned();
			break;
		case "owned":
			RefreshOwned();
			break;
		}
	}

	private List<string> SuggestionNames(bool includeIngredients)
	{
		SortedSet<string> sortedSet = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
		RecipeIndex recipeIndex = game?.Recipes;
		if (recipeIndex != null)
		{
			foreach (Recipe item in recipeIndex.All)
			{
				if (!string.IsNullOrWhiteSpace(item.Name))
				{
					sortedSet.Add(item.Name.Trim());
				}
				if (!includeIngredients || item.Ing == null)
				{
					continue;
				}
				foreach (RecipeIng item2 in item.Ing)
				{
					if (!string.IsNullOrWhiteSpace(item2.Name))
					{
						sortedSet.Add(item2.Name.Trim());
					}
				}
			}
		}
		return sortedSet.ToList();
	}

	private List<string> WikeloSuggestionNames()
	{
		SortedSet<string> sortedSet = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
		RecipeIndex recipeIndex = game?.Recipes;
		if (recipeIndex != null)
		{
			foreach (Recipe item in recipeIndex.Wikelo)
			{
				if (!string.IsNullOrWhiteSpace(item.Name))
				{
					sortedSet.Add(item.Name.Trim());
				}
				if (item.Ing == null)
				{
					continue;
				}
				foreach (RecipeIng item2 in item.Ing)
				{
					if (!string.IsNullOrWhiteSpace(item2.Name))
					{
						sortedSet.Add(item2.Name.Trim());
					}
				}
			}
		}
		if (sortedSet.Count == 0)
		{
			return SuggestionNames(includeIngredients: true);
		}
		return sortedSet.ToList();
	}

	private Panel BuildWishlist()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Expected O, but got Unknown
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Expected O, but got Unknown
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f8: Expected O, but got Unknown
		Panel val = new Panel
		{
			BackColor = UiTheme.Bg
		};
		FlowLayoutPanel val2 = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			Height = 38,
			BackColor = UiTheme.Bg
		};
		wishInput = ui.MakeTextBox();
		((Control)wishInput).Width = 340;
		acWish = new AutocompletePopup(wishInput, ui, () => SuggestionNames(includeIngredients: true));
		Button val3 = ui.MakeButton("Add", primary: true, 88, 30);
		((Control)val3).Click += delegate
		{
			if (Blueprints.AddWish(data, ((Control)wishInput).Text))
			{
				((Control)wishInput).Text = "";
				SaveBp();
				RefreshWish();
			}
		};
		wishSummary = ui.MakeLabel("", muted: true, ui.Small);
		((Control)wishSummary).Margin = new Padding(12, 8, 0, 0);
		((Control)val2).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)wishInput,
			(Control)val3,
			(Control)wishSummary
		});
		SplitContainer val4 = new SplitContainer
		{
			Dock = (DockStyle)5,
			Orientation = (Orientation)1,
			BackColor = UiTheme.Bg
		};
		UiTheme.BindSplitter(val4, settings, "blueprints-wish", saveSettings);
		wishList = ui.MakeListBox();
		((Control)wishList).Dock = (DockStyle)5;
		wishList.SelectedIndexChanged += delegate
		{
			UpdateWishDetail();
		};
		Panel wishDetailPanel = new Panel
		{
			Dock = (DockStyle)5,
			BackColor = UiTheme.Bg
		};
		wishDetailList = MakeDetailListBox();
		wishDetailList.DrawItem += (DrawItemEventHandler)delegate(object? s, DrawItemEventArgs e)
		{
			DrawDetailItem(wishDetailList, wishDetailEntries, e);
		};
		wishDetailList.SelectedIndexChanged += delegate
		{
			OnWishDetailClick();
		};
		wishNoteBox = ui.MakeTextBox(multiline: true, readOnly: true);
		((Control)wishNoteBox).Dock = (DockStyle)2;
		((Control)wishNoteBox).Height = 108;
		((Control)wishNoteBox).Text = "Pick an item on your wishlist, or type one above and click Add.";
		((Control)wishDetailPanel).Controls.Add((Control)(object)wishDetailList);
		((Control)wishDetailPanel).Controls.Add((Control)(object)wishNoteBox);
		((Control)val4.Panel1).Controls.Add((Control)(object)wishList);
		((Control)val4.Panel2).Controls.Add((Control)(object)wishDetailPanel);
		FlowLayoutPanel val5 = new FlowLayoutPanel
		{
			Dock = (DockStyle)2,
			Height = 40,
			BackColor = UiTheme.Bg,
			Padding = new Padding(0, 6, 0, 0)
		};
		Button val6 = ui.MakeButton("Mark found", primary: false, 115, 30);
		((Control)val6).Click += delegate
		{
			WishItem wishItem4 = SelectedWish();
			if (wishItem4 != null)
			{
				wishItem4.Found = !wishItem4.Found;
				wishItem4.FoundOn = (wishItem4.Found ? DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "");
				SaveBp();
				RefreshWish();
			}
		};
		Button val7 = ui.MakeButton("Edit note", primary: false, 100, 30);
		((Control)val7).Click += delegate
		{
			WishItem wishItem3 = SelectedWish();
			if (wishItem3 != null)
			{
				string text = ui.Prompt((IWin32Window)(object)this, "Wishlist note", "Note for " + wishItem3.Name + ":", wishItem3.Note);
				if (text != null)
				{
					wishItem3.Note = text.Trim();
					SaveBp();
					RefreshWish();
				}
			}
		};
		Button val8 = ui.MakeButton("Pin recipe", primary: false, 105, 30);
		((Control)val8).Click += delegate
		{
			//IL_0052: Unknown result type (might be due to invalid IL or missing references)
			//IL_0040: Unknown result type (might be due to invalid IL or missing references)
			WishItem wishItem2 = SelectedWish();
			if (wishItem2 != null)
			{
				if (Blueprints.AddPin(data, wishItem2.Name))
				{
					SaveBp();
					MessageBox.Show((IWin32Window)(object)this, "Pinned " + wishItem2.Name + ".", "SC Tools");
				}
				else
				{
					MessageBox.Show((IWin32Window)(object)this, "Already pinned or at the 5-pin limit.", "SC Tools");
				}
			}
		};
		Button val9 = ui.MakeButton("Remove", primary: false, 90, 30);
		((Control)val9).Click += delegate
		{
			WishItem wishItem = SelectedWish();
			if (wishItem != null)
			{
				Blueprints.RemoveWish(data, wishItem.Name);
				SaveBp();
				RefreshWish();
			}
		};
		((Control)val5).Controls.AddRange((Control[])(object)new Control[4]
		{
			(Control)val6,
			(Control)val7,
			(Control)val8,
			(Control)val9
		});
		((Control)val).Controls.Add((Control)(object)val4);
		((Control)val).Controls.Add((Control)(object)val2);
		((Control)val).Controls.Add((Control)(object)val5);
		return val;
	}

	private WishItem SelectedWish()
	{
		int selectedIndex = ((ListControl)wishList).SelectedIndex;
		if (selectedIndex < 0 || selectedIndex >= data.Wishlist.Count)
		{
			return null;
		}
		return data.Wishlist[selectedIndex];
	}

	private void RefreshWish()
	{
		int selectedIndex = ((ListControl)wishList).SelectedIndex;
		wishList.BeginUpdate();
		wishList.Items.Clear();
		foreach (WishItem item in data.Wishlist)
		{
			wishList.Items.Add((object)((item.Found ? "[Found] " : "[Hunt]  ") + item.Name + ((item.Note != "") ? ("  - " + item.Note) : "")));
		}
		wishList.EndUpdate();
		if (selectedIndex >= 0 && selectedIndex < wishList.Items.Count)
		{
			((ListControl)wishList).SelectedIndex = selectedIndex;
		}
		int num = data.Wishlist.Count((WishItem w) => w.Found);
		((Control)wishSummary).Text = data.Wishlist.Count + " on wishlist (" + num + " found)";
		UpdateWishDetail();
	}

	private void UpdateWishDetail()
	{
		wishDetailEntries.Clear();
		wishDetailList.Items.Clear();
		WishItem wishItem = SelectedWish();
		if (wishItem == null)
		{
			((Control)wishNoteBox).Text = "Pick an item on your wishlist, or type one above and click Add.";
			return;
		}
		wishDetailEntries.Add(new DetailEntry
		{
			Text = wishItem.Name,
			Kind = "title"
		});
		wishDetailEntries.Add(new DetailEntry
		{
			Text = "Status: " + (wishItem.Found ? ("Found" + ((wishItem.FoundOn != "") ? (" (" + wishItem.FoundOn + ")") : "")) : "Hunting"),
			Kind = wishItem.Found ? "owned" : "muted"
		});
		if (wishItem.Note != "")
		{
			wishDetailEntries.Add(new DetailEntry
			{
				Text = "Note: " + wishItem.Note,
				Kind = "muted"
			});
		}
		Recipe recipe = recipes.Find(wishItem.Name);
		if (recipe != null)
		{
			List<string> meta = new List<string>();
			if (recipe.Type != "") meta.Add(recipe.Type);
			if (recipe.Time > 0) meta.Add("craft time " + Blueprints.FormatCraftTime(recipe.Time));
			if (recipe.Rep > 0) meta.Add("+" + recipe.Rep + " rep");
			if (meta.Count > 0)
			{
				wishDetailEntries.Add(new DetailEntry { Text = string.Join("  -  ", meta), Kind = "muted" });
			}
			List<RecipeNeed> needs = Blueprints.Needs(recipe);
			if (needs.Count > 0)
			{
				wishDetailEntries.Add(new DetailEntry { Text = "Ingredients (click an item for where to find it):", Kind = "info" });
				foreach (RecipeNeed item in needs)
				{
					string text = "  • " + Blueprints.FormatAmount(item.Need, item.Unit) + "  " + item.Name;
					if (item.MinQ > 0) text = text + "  (Q" + item.MinQ + "+)";
					if (item.Slots != "") text = text + "  - " + item.Slots;
					wishDetailEntries.Add(new DetailEntry { Text = text, Kind = "ing", ItemName = item.Name });
				}
			}
			if (recipe.IsDefault)
			{
				wishDetailEntries.Add(new DetailEntry { Text = "Everyone has this blueprint from the start.", Kind = "owned" });
			}
			if (recipe.Missions.Count > 0)
			{
				wishDetailEntries.Add(new DetailEntry
				{
					Text = "Contracts that can drop this blueprint (click to open it in Rep > Missions):",
					Kind = "info"
				});
				for (int mi = 0; mi < recipe.Missions.Count; mi++)
				{
					string mission = recipe.Missions[mi];
					wishDetailEntries.Add(new DetailEntry
					{
						Text = "  ★ " + mission,
						Kind = "contract",
						ContractName = mission,
						Recipe = recipe,
						MissionIndex = mi
					});
				}
				if (recipe.MoreMissions > 0)
				{
					wishDetailEntries.Add(new DetailEntry { Text = "  and " + recipe.MoreMissions + " more", Kind = "muted" });
				}
			}
			else if (recipe.Origin == "bundled" && !recipe.IsWikelo)
			{
				wishDetailEntries.Add(new DetailEntry { Text = "No contract drop listed for this blueprint.", Kind = "muted" });
			}
			if (recipe.Note != "")
			{
				wishDetailEntries.Add(new DetailEntry { Text = "Note: " + recipe.Note, Kind = "muted" });
			}
		}
		wishDetailList.BeginUpdate();
		foreach (DetailEntry e in wishDetailEntries)
		{
			wishDetailList.Items.Add((object)e.Text);
		}
		wishDetailList.EndUpdate();
		((Control)wishNoteBox).Text = "Click any blue ingredient above for where to find it, or any amber contract to open it in Rep > Missions.";
	}

	private void OnWishDetailClick()
	{
		int selectedIndex = ((ListControl)wishDetailList).SelectedIndex;
		if (selectedIndex < 0 || selectedIndex >= wishDetailEntries.Count)
		{
			return;
		}
		DetailEntry detailEntry = wishDetailEntries[selectedIndex];
		if (detailEntry.Kind == "ing" && detailEntry.ItemName != "")
		{
			List<string> list = new List<string> { "Where to find: " + detailEntry.ItemName };
			if (game.WikeloSources != null && game.WikeloSources.Ok)
			{
				list.AddRange(game.WikeloSources.LinesFor(detailEntry.ItemName, recipes));
			}
			Recipe recipe = recipes.Find(detailEntry.ItemName);
			if (recipe != null && !recipe.IsWikelo)
			{
				list.Add("  Craftable blueprint: " + recipe.Name + (Blueprints.IsOwned(data, recipe.Name) ? " [Owned]" : ""));
			}
			if (list.Count == 1)
			{
				list.Add("  No additional source note in local data.");
			}
			((Control)wishNoteBox).Text = string.Join(Environment.NewLine, list);
		}
		else if (detailEntry.Kind == "contract" && detailEntry.ContractName != "" && detailEntry.Recipe != null && OpenRepContract != null)
		{
			JumpToRepContract(detailEntry, wishNoteBox);
		}
		else if (detailEntry.Kind == "contract" && detailEntry.ContractName != "")
		{
			ShowContractDrops(detailEntry, new List<string>(), wishNoteBox);
		}
	}

	private Panel BuildRecipes()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Expected O, but got Unknown
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Expected O, but got Unknown
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Expected O, but got Unknown
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_018f: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Expected O, but got Unknown
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_01eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0207: Expected O, but got Unknown
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Expected O, but got Unknown
		//IL_02da: Unknown result type (might be due to invalid IL or missing references)
		//IL_02df: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_030a: Expected O, but got Unknown
		Panel val = new Panel
		{
			BackColor = UiTheme.Bg
		};
		FlowLayoutPanel val2 = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			Height = 38,
			BackColor = UiTheme.Bg
		};
		((Control)val2).Controls.Add((Control)(object)ui.MakeLabel("Search:", muted: true));
		recSearch = ui.MakeTextBox();
		((Control)recSearch).Width = 340;
		acRec = new AutocompletePopup(recSearch, ui, () => SuggestionNames(includeIngredients: false));
		((Control)recSearch).TextChanged += delegate
		{
			RefreshRecipes();
		};
		((Control)val2).Controls.Add((Control)(object)recSearch);
		SplitContainer val3 = new SplitContainer
		{
			Dock = (DockStyle)5,
			Orientation = (Orientation)1,
			BackColor = UiTheme.Bg
		};
		UiTheme.BindSplitter(val3, settings, "blueprints-recipes", saveSettings, 0.55, 180, 220);
		recList = ui.MakeListBox();
		((Control)recList).Dock = (DockStyle)5;
		recList.DrawMode = (DrawMode)1;
		recList.ItemHeight = Math.Max(22, ui.Body.Height + 6);
		recList.DrawItem += new DrawItemEventHandler(DrawRecipeListItem);
		recList.SelectedIndexChanged += delegate
		{
			UpdateRecDetail();
		};
		Panel val4 = new Panel
		{
			Dock = (DockStyle)5,
			BackColor = UiTheme.Bg
		};
		recOwnedBanner = new Label
		{
			Dock = (DockStyle)1,
			Height = 26,
			Visible = false,
			UseMnemonic = false,
			BackColor = Color.FromArgb(20, 62, 42),
			ForeColor = UiTheme.Green,
			Font = ui.Bold,
			TextAlign = (ContentAlignment)16,
			Padding = new Padding(8, 0, 0, 0)
		};
		recDetailList = MakeDetailListBox();
		recDetailList.DrawItem += (DrawItemEventHandler)delegate(object? s, DrawItemEventArgs e)
		{
			DrawDetailItem(recDetailList, recDetailEntries, e);
		};
		recDetailList.SelectedIndexChanged += delegate
		{
			OnRecDetailClick();
		};
		recNoteBox = ui.MakeTextBox(multiline: true, readOnly: true);
		((Control)recNoteBox).Dock = (DockStyle)2;
		((Control)recNoteBox).Height = 132;
		((Control)recNoteBox).Text = "Click an ingredient to see where to find it, or click a contract to see what blueprints it drops.";
		((Control)val4).Controls.Add((Control)(object)recDetailList);
		((Control)val4).Controls.Add((Control)(object)recOwnedBanner);
		((Control)val4).Controls.Add((Control)(object)recNoteBox);
		((Control)val3.Panel1).Controls.Add((Control)(object)recList);
		((Control)val3.Panel2).Controls.Add((Control)(object)val4);
		FlowLayoutPanel val5 = new FlowLayoutPanel
		{
			Dock = (DockStyle)2,
			Height = 40,
			BackColor = UiTheme.Bg,
			Padding = new Padding(0, 6, 0, 0)
		};
		Button val6 = ui.MakeButton("Add to wishlist", primary: false, 130, 30);
		((Control)val6).Click += delegate
		{
			Recipe recipe4 = SelectedRec();
			if (recipe4 != null && Blueprints.AddWish(data, recipe4.Name))
			{
				SaveBp();
				log("Blueprints", "info", "Added to wishlist: " + recipe4.Name);
			}
		};
		Button val7 = ui.MakeButton("Pin", primary: false, 70, 30);
		((Control)val7).Click += delegate
		{
			//IL_0052: Unknown result type (might be due to invalid IL or missing references)
			//IL_0040: Unknown result type (might be due to invalid IL or missing references)
			Recipe recipe3 = SelectedRec();
			if (recipe3 != null)
			{
				if (Blueprints.AddPin(data, recipe3.Name))
				{
					SaveBp();
					MessageBox.Show((IWin32Window)(object)this, "Pinned " + recipe3.Name + ".", "SC Tools");
				}
				else
				{
					MessageBox.Show((IWin32Window)(object)this, "Already pinned or at the 5-pin limit.", "SC Tools");
				}
			}
		};
		Button val8 = ui.MakeButton("Mark as owned", primary: false, 130, 30);
		((Control)val8).Click += delegate
		{
			Recipe recipe2 = SelectedRec();
			if (recipe2 != null && Blueprints.AddOwnedManual(data, recipe2.Name))
			{
				AutoClearWishlist("marked owned");
				SaveBp();
				log("Blueprints", "info", "Marked owned: " + recipe2.Name);
				RefreshRecipes();
				RefreshWish();
			}
		};
		Button val9 = ui.MakeButton("New recipe...", primary: false, 115, 30);
		((Control)val9).Click += delegate
		{
			OpenRecipeEditor(null);
		};
		Button val10 = ui.MakeButton("Edit recipe...", primary: false, 115, 30);
		((Control)val10).Click += delegate
		{
			Recipe recipe = SelectedRec();
			if (recipe != null)
			{
				OpenRecipeEditor(recipe);
			}
		};
		Button val11 = ui.MakeButton("Delete mine", primary: false, 105, 30);
		((Control)val11).Click += delegate
		{
			//IL_003c: Unknown result type (might be due to invalid IL or missing references)
			Recipe r = SelectedRec();
			if (r == null || r.Origin == "bundled")
			{
				MessageBox.Show((IWin32Window)(object)this, "Only your own or edited recipes can be deleted.", "SC Tools");
			}
			else
			{
				recipes.Custom.RemoveAll((Recipe c) => NameFold.Fold(c.Name) == NameFold.Fold(r.Name));
				Blueprints.SaveCustomRecipes(SettingsStore.SettingsFile(root, "custom-recipes.json"), recipes.Custom);
				ReloadRecipes();
			}
		};
		((Control)val5).Controls.AddRange((Control[])(object)new Control[6]
		{
			(Control)val6,
			(Control)val7,
			(Control)val8,
			(Control)val9,
			(Control)val10,
			(Control)val11
		});
		((Control)val).Controls.Add((Control)(object)val3);
		((Control)val).Controls.Add((Control)(object)val2);
		((Control)val).Controls.Add((Control)(object)val5);
		return val;
	}

	private void DrawRecipeListItem(object sender, DrawItemEventArgs e)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Invalid comparison between Unknown and I4
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Expected O, but got Unknown
		if (e.Index >= 0 && e.Index < recView.Count)
		{
			Recipe recipe = recView[e.Index];
			bool flag = Blueprints.IsOwned(data, recipe.Name);
			bool num = ((int)e.State & 1) > 0;
			Color color = (num ? UiTheme.Accent : (flag ? Color.FromArgb(16, 46, 32) : UiTheme.Panel));
			Color color2 = (num ? UiTheme.AccentDark : (flag ? UiTheme.Green : UiTheme.Text));
			SolidBrush val = new SolidBrush(color);
			try
			{
				e.Graphics.FillRectangle((Brush)(object)val, e.Bounds);
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
			string text = string.Concat(flag ? "[Owned] " : "", str2: (recipe.Type != "") ? ("  (" + recipe.Type + ")") : "", str1: recipe.Name);
			TextRenderer.DrawText((IDeviceContext)(object)e.Graphics, text, flag ? ui.Bold : ui.Body, new Rectangle(e.Bounds.X + 4, e.Bounds.Y + 2, e.Bounds.Width - 8, e.Bounds.Height - 2), color2, (TextFormatFlags)34820);
		}
	}

	private ListBox MakeDetailListBox()
	{
		ListBox obj = ui.MakeListBox();
		((Control)obj).Dock = (DockStyle)5;
		obj.DrawMode = (DrawMode)1;
		obj.ItemHeight = Math.Max(22, ui.Body.Height + 5);
		return obj;
	}

	private void DrawDetailItem(ListBox lb, List<DetailEntry> entries, DrawItemEventArgs e)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Invalid comparison between Unknown and I4
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Expected O, but got Unknown
		if (e.Index >= 0 && e.Index < entries.Count)
		{
			DetailEntry detailEntry = entries[e.Index];
			bool flag = ((int)e.State & 1) > 0;
			bool flag2 = detailEntry.Kind == "ing" || detailEntry.Kind == "contract";
			Color obj = ((flag && flag2) ? Color.FromArgb(24, 68, 80) : (flag ? UiTheme.PanelHi : UiTheme.Panel));
			Color color = ((detailEntry.Kind == "title") ? UiTheme.Text : ((detailEntry.Kind == "owned") ? UiTheme.Green : ((detailEntry.Kind == "ing") ? UiTheme.Accent : ((detailEntry.Kind == "contract") ? UiTheme.Amber : ((detailEntry.Kind == "muted") ? UiTheme.Muted : UiTheme.Text)))));
			SolidBrush val = new SolidBrush(obj);
			try
			{
				e.Graphics.FillRectangle((Brush)(object)val, e.Bounds);
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
			Font val2 = ((detailEntry.Kind == "title" || detailEntry.Kind == "owned") ? ui.Bold : ui.Body);
			TextRenderer.DrawText((IDeviceContext)(object)e.Graphics, detailEntry.Text, val2, new Rectangle(e.Bounds.X + 6, e.Bounds.Y + 2, e.Bounds.Width - 10, e.Bounds.Height - 2), color, (TextFormatFlags)34820);
		}
	}

	private Recipe SelectedRec()
	{
		int selectedIndex = ((ListControl)recList).SelectedIndex;
		if (selectedIndex < 0 || selectedIndex >= recView.Count)
		{
			return null;
		}
		return recView[selectedIndex];
	}

	private void RefreshRecipes()
	{
		int selectedIndex = ((ListControl)recList).SelectedIndex;
		TextBox obj = recSearch;
		string q = NameFold.Fold(((obj != null) ? ((Control)obj).Text : null) ?? "");
		recView = recipes.Crafting.Where((Recipe r) => q == "" || NameFold.Fold(r.Name + " " + r.Type).Contains(q)).OrderBy<Recipe, string>((Recipe r) => r.Name, StringComparer.OrdinalIgnoreCase).ToList();
		recList.BeginUpdate();
		recList.Items.Clear();
		foreach (Recipe item in recView)
		{
			recList.Items.Add((object)item.Name);
		}
		recList.EndUpdate();
		if (selectedIndex >= 0 && selectedIndex < recView.Count)
		{
			((ListControl)recList).SelectedIndex = selectedIndex;
		}
		UpdateRecDetail();
	}

	private void UpdateRecDetail()
	{
		recDetailEntries.Clear();
		recDetailList.Items.Clear();
		Recipe recipe = SelectedRec();
		if (recipe == null)
		{
			((Control)recOwnedBanner).Visible = false;
			((Control)recNoteBox).Text = "Pick a crafting recipe to see its materials, contracts, and click any ingredient or contract for details.";
			return;
		}
		bool flag = Blueprints.IsOwned(data, recipe.Name);
		((Control)recOwnedBanner).Visible = flag;
		if (flag)
		{
			((Control)recOwnedBanner).Text = "[Owned] You already have this blueprint.";
		}
		recDetailEntries.Add(new DetailEntry
		{
			Text = recipe.Name,
			Kind = "title"
		});
		List<string> list = new List<string>();
		if (recipe.Type != "")
		{
			list.Add(recipe.Type);
		}
		if (recipe.Time > 0)
		{
			list.Add("craft time " + Blueprints.FormatCraftTime(recipe.Time));
		}
		if (recipe.Origin == "yours")
		{
			list.Add("your recipe");
		}
		else if (recipe.Origin == "edited")
		{
			list.Add("your edited copy");
		}
		if (list.Count > 0)
		{
			recDetailEntries.Add(new DetailEntry
			{
				Text = string.Join("  -  ", list),
				Kind = "muted"
			});
		}
		recDetailEntries.Add(new DetailEntry
		{
			Text = "Ingredients (click an item for where to find it):",
			Kind = "info"
		});
		foreach (RecipeNeed item in Blueprints.Needs(recipe))
		{
			string text = "  • " + Blueprints.FormatAmount(item.Need, item.Unit) + "  " + item.Name;
			if (item.MinQ > 0)
			{
				text = text + "  (Q" + item.MinQ + "+)";
			}
			if (item.Slots != "")
			{
				text = text + "  - " + item.Slots;
			}
			recDetailEntries.Add(new DetailEntry
			{
				Text = text,
				Kind = "ing",
				ItemName = item.Name
			});
		}
		if (recipe.IsDefault)
		{
			recDetailEntries.Add(new DetailEntry
			{
				Text = "Everyone has this blueprint from the start.",
				Kind = "owned"
			});
		}
		if (recipe.Missions.Count > 0)
		{
			recDetailEntries.Add(new DetailEntry
			{
				Text = "Contracts that can drop this blueprint (click to open it in Rep > Missions):",
				Kind = "info"
			});
			for (int mi = 0; mi < recipe.Missions.Count; mi++)
			{
				string mission = recipe.Missions[mi];
				recDetailEntries.Add(new DetailEntry
				{
					Text = "  ★ " + mission,
					Kind = "contract",
					ContractName = mission,
					Recipe = recipe,
					MissionIndex = mi
				});
			}
			if (recipe.MoreMissions > 0)
			{
				recDetailEntries.Add(new DetailEntry
				{
					Text = "  and " + recipe.MoreMissions + " more",
					Kind = "muted"
				});
			}
		}
		else if (recipe.Origin == "bundled")
		{
			recDetailEntries.Add(new DetailEntry
			{
				Text = "No contract drop listed for this blueprint.",
				Kind = "muted"
			});
		}
		if (recipe.Note != "")
		{
			recDetailEntries.Add(new DetailEntry
			{
				Text = "Note: " + recipe.Note,
				Kind = "muted"
			});
		}
		recDetailList.BeginUpdate();
		foreach (DetailEntry recDetailEntry in recDetailEntries)
		{
			recDetailList.Items.Add((object)recDetailEntry.Text);
		}
		recDetailList.EndUpdate();
		((Control)recNoteBox).Text = "Click any blue ingredient above for where to find it, or any amber contract to open it in Rep > Missions.";
	}

	private void OnRecDetailClick()
	{
		int selectedIndex = ((ListControl)recDetailList).SelectedIndex;
		if (selectedIndex < 0 || selectedIndex >= recDetailEntries.Count)
		{
			return;
		}
		DetailEntry detailEntry = recDetailEntries[selectedIndex];
		if (detailEntry.Kind == "ing" && detailEntry.ItemName != "")
		{
			List<string> list = new List<string> { "Where to find: " + detailEntry.ItemName };
			if (game.WikeloSources != null && game.WikeloSources.Ok)
			{
				list.AddRange(game.WikeloSources.LinesFor(detailEntry.ItemName, recipes));
			}
			Recipe recipe = recipes.Find(detailEntry.ItemName);
			if (recipe != null && !recipe.IsWikelo)
			{
				list.Add("  Craftable blueprint: " + recipe.Name + (Blueprints.IsOwned(data, recipe.Name) ? " [Owned]" : ""));
			}
			if (list.Count == 1)
			{
				list.Add("  No additional source note in local data.");
			}
			((Control)recNoteBox).Text = string.Join(Environment.NewLine, list);
		}
		else
		{
			if (detailEntry.Kind == "contract" && detailEntry.ContractName != "" && detailEntry.Recipe != null && OpenRepContract != null)
			{
				JumpToRepContract(detailEntry);
				return;
			}
			if (!(detailEntry.Kind == "contract") || !(detailEntry.ContractName != ""))
			{
				return;
			}
			string ck = NameFold.Fold(detailEntry.ContractName);
			List<Recipe> list2 = recipes.Crafting.Where((Recipe rc) => rc.Missions.Any((string m) => NameFold.Fold(m) == ck)).OrderBy<Recipe, string>((Recipe rc) => rc.Name, StringComparer.OrdinalIgnoreCase).ToList();
			List<string> list3 = new List<string>();
			list3.Add("Contract drops for: " + detailEntry.ContractName + " (" + list2.Count + " blueprint(s))");
			List<string> list4 = list3;
			foreach (Recipe item in list2.Take(20))
			{
				list4.Add("  • " + item.Name + (Blueprints.IsOwned(data, item.Name) ? " [Owned]" : ""));
			}
			if (list2.Count > 20)
			{
				list4.Add("  ... and " + (list2.Count - 20) + " more");
			}
			((Control)recNoteBox).Text = string.Join(Environment.NewLine, list4);
		}
	}

	private void JumpToRepContract(DetailEntry entry, TextBox targetNoteBox = null)
	{
		TextBox noteBox = targetNoteBox ?? recNoteBox;
		var db = game?.RepContracts;
		int idx = entry.MissionIndex >= 0 ? entry.MissionIndex : MissionLinks.IndexOfMission(entry.Recipe, entry.ContractName);
		var link = MissionLinks.FindContracts(db, entry.Recipe, idx);
		var lines = new List<string>();
		if (link.Best == null)
		{
			lines.Add("No contract named \"" + entry.ContractName + "\" is in the Rep tracker Missions list.");
			lines.Add("It may be a mission the Rep catalog does not track (for example a Wikelo trade or an unreleased mission).");
			ShowContractDrops(entry, lines, noteBox);
			return;
		}
		bool opened = OpenRepContract(link.Best.Id);
		if (!opened)
		{
			lines.Add("Could not open \"" + link.Best.Name + "\" in Rep > Missions.");
			ShowContractDrops(entry, lines, noteBox);
		}
	}

	/// <summary>Old behaviour, kept as the fallback when a contract cannot be linked: list the blueprints it drops.</summary>
	private void ShowContractDrops(DetailEntry detailEntry, List<string> prefix, TextBox targetNoteBox = null)
	{
		string ck = NameFold.Fold(detailEntry.ContractName);
		List<Recipe> list2 = recipes.Crafting.Where((Recipe rc) => rc.Missions.Any((string m) => NameFold.Fold(m) == ck)).OrderBy<Recipe, string>((Recipe rc) => rc.Name, StringComparer.OrdinalIgnoreCase).ToList();
		List<string> list3 = new List<string>(prefix);
		list3.Add("Contract drops for: " + detailEntry.ContractName + " (" + list2.Count + " blueprint(s))");
		foreach (Recipe item in list2.Take(20))
		{
			list3.Add("  • " + item.Name + (Blueprints.IsOwned(data, item.Name) ? " [Owned]" : ""));
		}
		if (list2.Count > 20)
		{
			list3.Add("  ... and " + (list2.Count - 20) + " more");
		}
		((Control)(targetNoteBox ?? recNoteBox)).Text = string.Join(Environment.NewLine, list3);
	}

	private void OpenRecipeEditor(Recipe existing)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Expected O, but got Unknown
		//IL_037e: Unknown result type (might be due to invalid IL or missing references)
		Form f = new Form
		{
			Text = ((existing == null) ? "New custom recipe" : ("Edit recipe: " + existing.Name)),
			StartPosition = (FormStartPosition)4,
			FormBorderStyle = (FormBorderStyle)3,
			ClientSize = new Size(500, 390),
			BackColor = UiTheme.Bg,
			ForeColor = UiTheme.Text,
			Font = ui.Body,
			MaximizeBox = false,
			MinimizeBox = false
		};
		try
		{
			Label val = ui.MakeLabel("Recipe name:");
			((Control)val).Location = new Point(14, 14);
			TextBox tName = ui.MakeTextBox();
			((Control)tName).Location = new Point(14, 34);
			((Control)tName).Width = 468;
			((Control)tName).Text = existing?.Name ?? "";
			Label val2 = ui.MakeLabel("Category / type:");
			((Control)val2).Location = new Point(14, 66);
			TextBox tType = ui.MakeTextBox();
			((Control)tType).Location = new Point(14, 86);
			((Control)tType).Width = 240;
			((Control)tType).Text = existing?.Type ?? "";
			Label val3 = ui.MakeLabel("Note (optional):");
			((Control)val3).Location = new Point(264, 66);
			TextBox tNote = ui.MakeTextBox();
			((Control)tNote).Location = new Point(264, 86);
			((Control)tNote).Width = 218;
			((Control)tNote).Text = existing?.Note ?? "";
			Label val4 = ui.MakeLabel("Ingredients (one per line, e.g.  2 cSCU  Hephaestanite  or  1  Steel):");
			((Control)val4).Location = new Point(14, 120);
			TextBox tIng = ui.MakeTextBox(multiline: true);
			((Control)tIng).Location = new Point(14, 142);
			((Control)tIng).Size = new Size(468, 188);
			if (existing != null)
			{
				((Control)tIng).Text = string.Join(Environment.NewLine, from n in Blueprints.Needs(existing)
					select Blueprints.FormatAmount(n.Need, n.Unit) + "  " + n.Name);
			}
			Button val5 = ui.MakeButton("Save recipe", primary: true, 110);
			((Control)val5).Location = new Point(266, 344);
			Button val6 = ui.MakeButton("Cancel", primary: false, 96);
			((Control)val6).Location = new Point(386, 344);
			val6.DialogResult = (DialogResult)2;
			((Control)val5).Click += delegate
			{
				//IL_019f: Unknown result type (might be due to invalid IL or missing references)
				//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
				List<RecipeIng> list = new List<RecipeIng>();
				string[] array = ((Control)tIng).Text.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
				for (int i = 0; i < array.Length; i++)
				{
					string text = array[i].Trim();
					if (!(text == ""))
					{
						string[] array2 = text.Split(new char[2] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
						double amount = 1.0;
						string unit = "x";
						string text2 = text;
						if (array2.Length >= 2 && double.TryParse(array2[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && result > 0.0)
						{
							amount = result;
							if (array2.Length >= 3 && (array2[1].Equals("cSCU", StringComparison.OrdinalIgnoreCase) || array2[1].Equals("SCU", StringComparison.OrdinalIgnoreCase) || array2[1].Equals("x", StringComparison.OrdinalIgnoreCase)))
							{
								unit = array2[1];
								text2 = string.Join(" ", array2.Skip(2));
							}
							else
							{
								text2 = string.Join(" ", array2.Skip(1));
							}
						}
						if (text2.Trim() != "")
						{
							list.Add(new RecipeIng
							{
								Name = text2.Trim(),
								Amount = amount,
								Unit = unit
							});
						}
					}
				}
				string nm = ((Control)tName).Text.Trim();
				if (nm == "")
				{
					MessageBox.Show((IWin32Window)(object)f, "Give the recipe a name.", "SC Tools", (MessageBoxButtons)0, (MessageBoxIcon)48);
				}
				else if (list.Count == 0)
				{
					MessageBox.Show((IWin32Window)(object)f, "Add at least one ingredient.", "SC Tools", (MessageBoxButtons)0, (MessageBoxIcon)48);
				}
				else
				{
					recipes.Custom.RemoveAll((Recipe c) => NameFold.Fold(c.Name) == NameFold.Fold(nm));
					recipes.Custom.Add(new Recipe
					{
						Name = nm,
						Type = ((Control)tType).Text.Trim(),
						Note = ((Control)tNote).Text.Trim(),
						Ing = list,
						Origin = "yours"
					});
					Blueprints.SaveCustomRecipes(SettingsStore.SettingsFile(root, "custom-recipes.json"), recipes.Custom);
					ReloadRecipes();
					f.DialogResult = (DialogResult)1;
					f.Close();
				}
			};
			((Control)f).Controls.AddRange((Control[])(object)new Control[10]
			{
				(Control)val,
				(Control)tName,
				(Control)val2,
				(Control)tType,
				(Control)val3,
				(Control)tNote,
				(Control)val4,
				(Control)tIng,
				(Control)val5,
				(Control)val6
			});
			f.ShowDialog((IWin32Window)(object)this);
		}
		finally
		{
			if (f != null)
			{
				((IDisposable)f).Dispose();
			}
		}
	}

	private Panel BuildWikelo()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Expected O, but got Unknown
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Expected O, but got Unknown
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_018f: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Expected O, but got Unknown
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Expected O, but got Unknown
		//IL_025d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0262: Unknown result type (might be due to invalid IL or missing references)
		//IL_0269: Unknown result type (might be due to invalid IL or missing references)
		//IL_0271: Unknown result type (might be due to invalid IL or missing references)
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0281: Unknown result type (might be due to invalid IL or missing references)
		//IL_028d: Expected O, but got Unknown
		//IL_02c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02eb: Expected O, but got Unknown
		Panel val = new Panel
		{
			BackColor = UiTheme.Bg
		};
		FlowLayoutPanel val2 = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			AutoSize = true,
			AutoSizeMode = (AutoSizeMode)0,
			WrapContents = true,
			BackColor = UiTheme.Bg,
			Padding = new Padding(0, 2, 0, 6)
		};
		Label val3 = ui.MakeLabel("Search Wikelo (contracts, rewards, or ingredients):", muted: true);
		((Control)val3).Margin = new Padding(0, 5, 8, 2);
		((Control)val2).Controls.Add((Control)(object)val3);
		wkSearch = ui.MakeTextBox();
		((Control)wkSearch).Width = ui.S(340);
		acWk = new AutocompletePopup(wkSearch, ui, WikeloSuggestionNames);
		wkSearch.PlaceholderText = "e.g. pristine gold ingot";
		((Control)wkSearch).TextChanged += delegate
		{
			RefreshWikelo();
		};
		((Control)val2).Controls.Add((Control)(object)wkSearch);
		SplitContainer val4 = new SplitContainer
		{
			Dock = (DockStyle)5,
			Orientation = (Orientation)1,
			BackColor = UiTheme.Bg
		};
		UiTheme.BindSplitter(val4, settings, "blueprints-wikelo", saveSettings, 0.55, 180, 220);
		wkList = ui.MakeListBox();
		((Control)wkList).Dock = (DockStyle)5;
		wkList.SelectedIndexChanged += delegate
		{
			UpdateWkDetail();
		};
		Panel val5 = new Panel
		{
			Dock = (DockStyle)5,
			BackColor = UiTheme.Bg
		};
		wkDetailList = MakeDetailListBox();
		wkDetailList.DrawItem += (DrawItemEventHandler)delegate(object? s, DrawItemEventArgs e)
		{
			DrawDetailItem(wkDetailList, wkDetailEntries, e);
		};
		wkDetailList.SelectedIndexChanged += delegate
		{
			OnWkDetailClick();
		};
		wkNoteBox = ui.MakeTextBox(multiline: true, readOnly: true);
		((Control)wkNoteBox).Dock = (DockStyle)2;
		((Control)wkNoteBox).Height = 148;
		((Control)wkNoteBox).Text = "Click any required item above to see where to find it.";
		((Control)val5).Controls.Add((Control)(object)wkDetailList);
		((Control)val5).Controls.Add((Control)(object)wkNoteBox);
		((Control)val4.Panel1).Controls.Add((Control)(object)wkList);
		((Control)val4.Panel2).Controls.Add((Control)(object)val5);
		FlowLayoutPanel val6 = new FlowLayoutPanel
		{
			Dock = (DockStyle)2,
			Height = 40,
			BackColor = UiTheme.Bg,
			Padding = new Padding(0, 6, 0, 0)
		};
		Button val7 = ui.MakeButton("Pin trade", primary: true, 115, 30);
		((Control)val7).Click += delegate
		{
			//IL_004d: Unknown result type (might be due to invalid IL or missing references)
			//IL_003b: Unknown result type (might be due to invalid IL or missing references)
			Recipe recipe = SelectedWk();
			if (recipe != null)
			{
				if (Blueprints.AddPin(data, recipe.Name, wikelo: true))
				{
					SaveBp();
					MessageBox.Show((IWin32Window)(object)this, "Pinned Wikelo trade: " + recipe.Name, "SC Tools");
				}
				else
				{
					MessageBox.Show((IWin32Window)(object)this, "Already pinned or at the 5-pin limit.", "SC Tools");
				}
			}
		};
		((Control)val6).Controls.Add((Control)(object)val7);
		((Control)val).Controls.Add((Control)(object)val4);
		((Control)val).Controls.Add((Control)(object)val2);
		((Control)val).Controls.Add((Control)(object)val6);
		return val;
	}

	private Recipe SelectedWk()
	{
		int selectedIndex = ((ListControl)wkList).SelectedIndex;
		if (selectedIndex < 0 || selectedIndex >= wkView.Count)
		{
			return null;
		}
		return wkView[selectedIndex];
	}

	public void ReloadData()
	{
		recipes = game?.Recipes ?? Blueprints.LoadRecipes(root);
		UpdateFooterLabel();
		RefreshRecipes();
		RefreshWikelo();
		RefreshWish();
		RefreshPinned();
		RefreshOwned();
	}

	private void RefreshWikelo()
	{
		TextBox obj = wkSearch;
		string query = ((obj != null) ? ((Control)obj).Text : null) ?? "";
		wkView = Blueprints.FilterWikelo(recipes, query);
		wkList.BeginUpdate();
		wkList.Items.Clear();
		foreach (Recipe item in wkView)
		{
			string text = item.Name + ((item.Rep > 0) ? ("  (+" + item.Rep + " rep)") : "");
			List<string> list = Blueprints.MatchingWikeloIngredients(item, query);
			if (list.Count > 0)
			{
				text = text + "  [uses: " + string.Join(", ", list.Take(2)) + ((list.Count > 2) ? (" +" + (list.Count - 2)) : "") + "]";
			}
			wkList.Items.Add((object)text);
		}
		wkList.EndUpdate();
		UpdateWkDetail();
	}

	private void UpdateWkDetail()
	{
		wkDetailEntries.Clear();
		wkDetailList.Items.Clear();
		Recipe recipe = SelectedWk();
		if (recipe == null)
		{
			((Control)wkNoteBox).Text = "Pick a Wikelo trade to see what to hand in and click any item to see where to find it.";
			return;
		}
		wkDetailEntries.Add(new DetailEntry
		{
			Text = recipe.Name,
			Kind = "title"
		});
		List<string> list = new List<string> { "Wikelo trade" };
		if (recipe.Contract != "")
		{
			list.Add("contract \"" + recipe.Contract + "\"");
		}
		if (recipe.Rep > 0)
		{
			list.Add("+" + recipe.Rep + " reputation");
		}
		wkDetailEntries.Add(new DetailEntry
		{
			Text = string.Join("  -  ", list),
			Kind = "muted"
		});
		wkDetailEntries.Add(new DetailEntry
		{
			Text = "You hand in (click an item for where to find it):",
			Kind = "info"
		});
		foreach (RecipeNeed item in Blueprints.Needs(recipe))
		{
			wkDetailEntries.Add(new DetailEntry
			{
				Text = "  • " + Blueprints.FormatAmount(item.Need, item.Unit) + "  " + item.Name,
				Kind = "ing",
				ItemName = item.Name
			});
		}
		if (recipe.Gives.Count > 0)
		{
			wkDetailEntries.Add(new DetailEntry
			{
				Text = "You get:",
				Kind = "info"
			});
			foreach (string gife in recipe.Gives)
			{
				wkDetailEntries.Add(new DetailEntry
				{
					Text = "  " + gife,
					Kind = "owned"
				});
			}
		}
		if (recipe.Req != "")
		{
			wkDetailEntries.Add(new DetailEntry
			{
				Text = recipe.Req,
				Kind = "info"
			});
		}
		if (recipe.Once)
		{
			wkDetailEntries.Add(new DetailEntry
			{
				Text = "You can only do this trade once.",
				Kind = "info"
			});
		}
		if (recipe.Bp.Count > 0)
		{
			wkDetailEntries.Add(new DetailEntry
			{
				Text = "Also gives blueprint: " + string.Join(", ", recipe.Bp),
				Kind = "muted"
			});
		}
		if (recipe.Note != "")
		{
			wkDetailEntries.Add(new DetailEntry
			{
				Text = "Note: " + recipe.Note,
				Kind = "muted"
			});
		}
		wkDetailList.BeginUpdate();
		foreach (DetailEntry wkDetailEntry in wkDetailEntries)
		{
			wkDetailList.Items.Add((object)wkDetailEntry.Text);
		}
		wkDetailList.EndUpdate();
		int num = wkDetailEntries.FindIndex((DetailEntry e) => e.Kind == "ing");
		if (num >= 0)
		{
			((ListControl)wkDetailList).SelectedIndex = num;
		}
		else
		{
			((Control)wkNoteBox).Text = "Click any required item above to see where to find it.";
		}
	}

	private void OnWkDetailClick()
	{
		int selectedIndex = ((ListControl)wkDetailList).SelectedIndex;
		if (selectedIndex < 0 || selectedIndex >= wkDetailEntries.Count)
		{
			return;
		}
		DetailEntry detailEntry = wkDetailEntries[selectedIndex];
		if (detailEntry.Kind == "ing" && detailEntry.ItemName != "")
		{
			List<string> list = new List<string> { "Where to find: " + detailEntry.ItemName };
			if (game.WikeloSources != null && game.WikeloSources.Ok)
			{
				list.AddRange(game.WikeloSources.LinesFor(detailEntry.ItemName, recipes));
			}
			else
			{
				list.Add("  No Wikelo item source database loaded.");
			}
			((Control)wkNoteBox).Text = string.Join(Environment.NewLine, list);
		}
	}

	private Panel BuildPinned()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Expected O, but got Unknown
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Expected O, but got Unknown
		Panel val = new Panel
		{
			BackColor = UiTheme.Bg
		};
		pinFlow = new FlowLayoutPanel
		{
			Dock = (DockStyle)5,
			AutoScroll = true,
			FlowDirection = (FlowDirection)1,
			WrapContents = false,
			BackColor = UiTheme.Bg
		};
		((Control)val).Controls.Add((Control)(object)pinFlow);
		return val;
	}

	private void RefreshPinned()
	{
		((Control)pinFlow).SuspendLayout();
		((Control)pinFlow).Controls.Clear();
		if (data.Pins.Count == 0 && data.WikeloPins.Count == 0)
		{
			((Control)pinFlow).Controls.Add((Control)(object)ui.MakeLabel("Nothing pinned yet. Pin a recipe or Wikelo trade from the Recipes or Wikelo sub-tab to track your gathered items.", muted: true));
			((Control)pinFlow).ResumeLayout();
			return;
		}
		foreach (PinItem item in data.Pins.ToList())
		{
			((Control)pinFlow).Controls.Add((Control)(object)BuildPinCard(item, isWikelo: false));
		}
		foreach (PinItem item2 in data.WikeloPins.ToList())
		{
			((Control)pinFlow).Controls.Add((Control)(object)BuildPinCard(item2, isWikelo: true));
		}
		((Control)pinFlow).ResumeLayout();
	}

	private Panel BuildPinCard(PinItem pin, bool isWikelo)
	{
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Expected O, but got Unknown
		Recipe recipe = recipes.Find(pin.Recipe);
		List<RecipeNeed> list = ((recipe != null) ? Blueprints.Needs(recipe) : new List<RecipeNeed>());
		Tuple<int, int> tuple = ((recipe != null) ? Blueprints.PinProgress(pin, recipe) : Tuple.Create(0, 0));
		Panel val = new Panel
		{
			Width = 830,
			Height = Math.Max(92, 54 + list.Count * 32),
			BackColor = UiTheme.Panel,
			Margin = new Padding(0, 0, 0, 10),
			Padding = new Padding(12)
		};
		Label val2 = ui.MakeLabel((isWikelo ? "[Wikelo] " : "") + pin.Recipe + "   (" + tuple.Item1 + "/" + tuple.Item2 + " ready)", muted: false, ui.Name12);
		((Control)val2).Location = new Point(12, 12);
		Button val3 = ui.MakeButton("Reset", primary: false, 72, 26);
		((Control)val3).Location = new Point(662, 8);
		((Control)val3).Click += delegate
		{
			pin.Have.Clear();
			SaveBp();
			RefreshPinned();
		};
		Button val4 = ui.MakeButton("Unpin", primary: false, 76, 26);
		((Control)val4).Location = new Point(740, 8);
		((Control)val4).Click += delegate
		{
			Blueprints.RemovePin(data, pin.Recipe, isWikelo);
			SaveBp();
			RefreshPinned();
		};
		((Control)val).Controls.AddRange((Control[])(object)new Control[3]
		{
			(Control)val2,
			(Control)val3,
			(Control)val4
		});
		int num = 46;
		foreach (RecipeNeed item in list)
		{
			double value;
			double have = (pin.Have.TryGetValue(item.Name, out value) ? value : 0.0);
			Label val5 = ui.MakeLabel(item.Name + ": " + Blueprints.FormatAmount(have, item.Unit) + " / " + Blueprints.FormatAmount(item.Need, item.Unit), have + 0.0001 >= item.Need);
			if (have + 0.0001 >= item.Need)
			{
				((Control)val5).ForeColor = UiTheme.Green;
			}
			((Control)val5).Location = new Point(16, num + 4);
			Button val6 = ui.MakeButton("Set", primary: false, 58, 24);
			((Control)val6).Location = new Point(680, num);
			RecipeNeed cap = item;
			((Control)val6).Click += delegate
			{
				string text = ui.Prompt((IWin32Window)(object)this, "Set gathered amount", cap.Name + " (" + cap.Unit + "):", have.ToString(CultureInfo.InvariantCulture));
				if (text != null && double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
				{
					Blueprints.SetPinHave(pin, cap.Name, result);
					SaveBp();
					RefreshPinned();
				}
			};
			Button val7 = ui.MakeButton("All", primary: false, 58, 24);
			((Control)val7).Location = new Point(744, num);
			((Control)val7).Click += delegate
			{
				Blueprints.SetPinHave(pin, cap.Name, cap.Need);
				SaveBp();
				RefreshPinned();
			};
			((Control)val).Controls.AddRange((Control[])(object)new Control[3]
			{
				(Control)val5,
				(Control)val6,
				(Control)val7
			});
			num += 32;
		}
		return val;
	}

	private Panel BuildOwned()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Expected O, but got Unknown
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		Panel val = new Panel
		{
			BackColor = UiTheme.Bg
		};
		FlowLayoutPanel val2 = new FlowLayoutPanel
		{
			Dock = (DockStyle)1,
			Height = 40,
			BackColor = UiTheme.Bg
		};
		Button val3 = ui.MakeButton("Scan game logs", primary: true, 140, 30);
		((Control)val3).Click += delegate
		{
			RunLogScan(full: false);
		};
		Button val4 = ui.MakeButton("Full rescan", primary: false, 110, 30);
		((Control)val4).Click += delegate
		{
			RunLogScan(full: true);
		};
		Button val5 = ui.MakeButton("Add manually...", primary: false, 130, 30);
		((Control)val5).Click += delegate
		{
			string text = ui.Prompt((IWin32Window)(object)this, "Add owned blueprint", "Blueprint name:");
			if (text != null && Blueprints.AddOwnedManual(data, text))
			{
				AutoClearWishlist("manual owned");
				SaveBp();
				RefreshOwned();
				RefreshWish();
				RefreshRecipes();
			}
		};
		Button val6 = ui.MakeButton("Remove", primary: false, 88, 30);
		((Control)val6).Click += delegate
		{
			int selectedIndex = ((ListControl)ownList).SelectedIndex;
			if (selectedIndex >= 0 && selectedIndex < data.Owned.Count)
			{
				Blueprints.RemoveOwned(data, data.Owned[selectedIndex].Name);
				SaveBp();
				RefreshOwned();
				RefreshRecipes();
			}
		};
		ownSummary = ui.MakeLabel("", muted: true, ui.Small);
		((Control)ownSummary).Margin = new Padding(10, 8, 0, 0);
		((Control)val2).Controls.AddRange((Control[])(object)new Control[5]
		{
			(Control)val3,
			(Control)val4,
			(Control)val5,
			(Control)val6,
			(Control)ownSummary
		});
		ownList = ui.MakeListBox();
		((Control)ownList).Dock = (DockStyle)5;
		((Control)val).Controls.Add((Control)(object)ownList);
		((Control)val).Controls.Add((Control)(object)val2);
		return val;
	}

	private void RefreshOwned()
	{
		ownList.BeginUpdate();
		ownList.Items.Clear();
		foreach (OwnedItem item in data.Owned)
		{
			ownList.Items.Add((object)(item.Name + "  (" + item.Source + ((item.First != "") ? (", " + item.First.Substring(0, Math.Min(10, item.First.Length))) : "") + ")"));
		}
		ownList.EndUpdate();
		((Control)ownSummary).Text = data.Owned.Count + " owned" + ((data.LastScan != "") ? ("  |  last scan " + data.LastScan) : "");
	}

	public void RunLogScan(bool full)
	{
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		string text = settings.GameFolder;
		if (string.IsNullOrWhiteSpace(text) || !Directory.Exists(text))
		{
			string[] array = new string[4] { "C", "D", "E", "F" };
			for (int i = 0; i < array.Length; i++)
			{
				string text2 = array[i] + ":\\Program Files\\Roberts Space Industries\\StarCitizen\\LIVE";
				if (Directory.Exists(text2))
				{
					text = text2;
					break;
				}
			}
		}
		LogScanResult logScanResult = Blueprints.ScanGameLogs(text, data.LogFiles, full, settings.LogHandle);
		if (!logScanResult.Ok)
		{
			MessageBox.Show((IWin32Window)(object)this, logScanResult.Error + "\n\nSet your Star Citizen LIVE folder on the Settings tab.", "SC Tools", (MessageBoxButtons)0, (MessageBoxIcon)48);
			return;
		}
		int num = Blueprints.AddOwnedFromEvents(data, logScanResult.Events, recipes);
		foreach (LogFileResult file in logScanResult.Files)
		{
			if (file.Status == "read" && !file.Live)
			{
				data.LogFiles[file.Name] = file.Stamp;
			}
		}
		data.LastScan = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
		AutoClearWishlist("log scan");
		SaveBp();
		RefreshOwned();
		RefreshWish();
		RefreshRecipes();
		log("Blueprints", "info", "Log scan read " + logScanResult.Files.Count + " file(s), found " + logScanResult.Events.Count + " event(s), added " + num + " new owned blueprint(s).");
	}
}
