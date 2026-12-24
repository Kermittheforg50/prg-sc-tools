using System;
using System.Collections.Generic;

namespace ScTools.Core;

public sealed class UexSellDb
{
	public bool Ok;

	public string Error = "";

	public string Date = "";

	public Dictionary<string, string> CommodityByKey = new Dictionary<string, string>();

	public Dictionary<string, string> CommodityName = new Dictionary<string, string>();

	public List<Tuple<int, string, string, string>> Terminals = new List<Tuple<int, string, string, string>>();

	public Dictionary<string, List<Tuple<int, double, double>>> Prices = new Dictionary<string, List<Tuple<int, double, double>>>();
}
