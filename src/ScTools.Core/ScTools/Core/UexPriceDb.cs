using System.Collections.Generic;

namespace ScTools.Core;

public sealed class UexPriceDb
{
	public bool Ok;

	public string Error = "";

	public string Date = "";

	public string Credit = "";

	public List<UexCommodity> Commodities = new List<UexCommodity>();

	public List<UexTerminal> Terminals = new List<UexTerminal>();

	public Dictionary<string, double[]> Prices = new Dictionary<string, double[]>();

	public Dictionary<string, UexCommodity> ComByKey = new Dictionary<string, UexCommodity>();

	public Dictionary<string, UexTerminal> TermByKey = new Dictionary<string, UexTerminal>();

	public HashSet<string> TermAmbiguous = new HashSet<string>();
}
