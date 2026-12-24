using System.Collections.Generic;

namespace ScTools.Core;

public sealed class DataUpdateResult
{
	public UpdateCheckStatus Status;

	public List<string> UpdatedFiles = new List<string>();

	public string Message = "";
}
