namespace ScTools.Core;

public static class TelemetryOperatorModeFormatter
{
	public static string SubModeTag(int operatorMode)
	{
		return (ScOperatorMode)operatorMode switch
		{
			ScOperatorMode.Combat => "GUN", 
			ScOperatorMode.Turret => "TUR", 
			ScOperatorMode.Missile => "MSL", 
			ScOperatorMode.Scanning => "SCN", 
			ScOperatorMode.Mining => "MIN", 
			ScOperatorMode.QuantumNav => "QT", 
			ScOperatorMode.Refuel => "RFL", 
			ScOperatorMode.Salvage => "SAL", 
			_ => "", 
		};
	}

	public static string FormatMasterAndSubMode(ScMasterMode master, int operatorMode)
	{
		object obj;
		switch (master)
		{
		case ScMasterMode.Unspecified:
			return "";
		default:
			obj = "SCM";
			break;
		case ScMasterMode.Stealth:
			obj = "STL";
			break;
		case ScMasterMode.Navigation:
			obj = "NAV";
			break;
		}
		string text = (string)obj;
		string text2 = SubModeTag(operatorMode);
		if (!(text2 == ""))
		{
			return text + "·" + text2;
		}
		return text;
	}
}
