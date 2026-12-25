using System.Text;

namespace ScTools.Core;

public static class Names
{
	public static string Key(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		bool flag = false;
		string text2 = text.ToLowerInvariant();
		foreach (char c in text2)
		{
			if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
			{
				if (flag && stringBuilder.Length > 0)
				{
					stringBuilder.Append(' ');
				}
				flag = false;
				stringBuilder.Append(c);
			}
			else
			{
				flag = true;
			}
		}
		return stringBuilder.ToString();
	}
}
