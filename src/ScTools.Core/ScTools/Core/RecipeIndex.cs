using System;
using System.Collections.Generic;
using System.Linq;

namespace ScTools.Core;

public sealed class RecipeIndex
{
	public bool Ok;

	public string Error = "";

	public string GameVersion = "";

	public string Fetched = "";

	public string WikeloFetched = "";

	public List<Recipe> All = new List<Recipe>();

	public List<Recipe> Crafting = new List<Recipe>();

	public List<Recipe> Wikelo = new List<Recipe>();

	public Dictionary<string, Recipe> ByName = new Dictionary<string, Recipe>();

	public Dictionary<string, Recipe> ById = new Dictionary<string, Recipe>();

	public List<Recipe> Custom = new List<Recipe>();

	public OwnedMatcher Matcher;

	public Recipe Find(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return null;
		}
		if (!ByName.TryGetValue(NameFold.Fold(name), out var value))
		{
			return null;
		}
		return value;
	}

	public List<Recipe> Search(string query, bool wikeloOnly = false, bool craftingOnly = false)
	{
		List<Recipe> list = (wikeloOnly ? Wikelo : (craftingOnly ? Crafting : All));
		string text = NameFold.Fold(query);
		if (text == "")
		{
			return new List<Recipe>(list);
		}
		string[] words = text.Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		return list.Where((Recipe r) => words.All((string w) => r.SearchText.IndexOf(w, StringComparison.Ordinal) >= 0)).ToList();
	}
}
