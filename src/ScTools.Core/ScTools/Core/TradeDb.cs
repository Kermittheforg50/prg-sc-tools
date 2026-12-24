using System.Collections.Generic;

namespace ScTools.Core;

public sealed class TradeDb
{
	public bool Ok;

	public string Error = "";

	public string Date = "";

	public string FetchedUtc = "";

	public string NewestUtc = "";

	public string Credit = "";

	public Dictionary<string, TradeCommodity> Commodities = new Dictionary<string, TradeCommodity>();

	public Dictionary<string, TradeTerminal> Terminals = new Dictionary<string, TradeTerminal>();

	public List<TradePair> Pairs = new List<TradePair>();

	public Dictionary<string, List<TradePair>> ByPlace = new Dictionary<string, List<TradePair>>();

	public List<TradeTerminal> BuyTerminals = new List<TradeTerminal>();

	public int Rows;
}
