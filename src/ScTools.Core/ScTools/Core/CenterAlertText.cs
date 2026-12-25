using System.Globalization;

namespace ScTools.Core;

public static class CenterAlertText
{
	public const string CleanHelmetOffSubtitle = "CHECK YOUR HELMET OR GET TO BREATHABLE AIR";

	public const string SpicyHelmetOffSubtitle = "CHECK YOUR HELMET OR GET TO BREATHABLE AIR, DUMBASS";

	public const string NoAirSubtitle = "CHECK YOUR HELMET";

	public const string HyperthermiaTitle = "HYPERTHERMIA IMMINENT";

	public const string HyperthermiaSubtitle = "GO FIND A POOL";

	public const string HypothermiaTitle = "HYPOTHERMIA IMMINENT";

	public const string HypothermiaSubtitle = "GO FIND A FIREPLACE";

	public static (string Title, string Subtitle) Format(CenterAlertKind kind, int oxygenPct, bool profanityFilter)
	{
		string text = oxygenPct.ToString(CultureInfo.InvariantCulture) + "%";
		switch (kind)
		{
		case CenterAlertKind.HelmetOff:
		{
			string item = "HELMET OFF — CHECK O2 (" + text + ")";
			string item2 = (profanityFilter ? CleanHelmetOffSubtitle : SpicyHelmetOffSubtitle);
			return (Title: item, Subtitle: item2);
		}
		case CenterAlertKind.NoAir:
			return (Title: "NO AIR", Subtitle: NoAirSubtitle);
		case CenterAlertKind.Hyperthermia:
			return (Title: HyperthermiaTitle, Subtitle: HyperthermiaSubtitle);
		case CenterAlertKind.Hypothermia:
			return (Title: HypothermiaTitle, Subtitle: HypothermiaSubtitle);
		default:
			return (Title: "", Subtitle: "");
		}
	}
}
