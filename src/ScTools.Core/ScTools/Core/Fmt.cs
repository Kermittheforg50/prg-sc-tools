using System;
using System.Globalization;

namespace ScTools.Core;

public static class Fmt
{
	private static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

	public static string Auec(double v, bool sign = false)
	{
		string text = Math.Round(v, 0, MidpointRounding.AwayFromZero).ToString("#,##0", Ci);
		if (sign && v > 0.0)
		{
			text = "+" + text;
		}
		return text;
	}

	public static string Pips(double v)
	{
		return Math.Round(v, 1, MidpointRounding.AwayFromZero).ToString("0.#", Ci);
	}

	public static string Mult(double v)
	{
		return v.ToString("0.###", Ci);
	}

	public static string Signed(double v)
	{
		string text = Math.Round(v, 2, MidpointRounding.AwayFromZero).ToString("0.##", Ci);
		if (!(v > 0.0))
		{
			return text;
		}
		return "+" + text;
	}

	public static string TradeDay(long ts)
	{
		if (ts <= 0)
		{
			return "unknown";
		}
		return DateTimeOffset.FromUnixTimeSeconds(ts).UtcDateTime.ToString("yyyy-MM-dd", Ci);
	}
}
