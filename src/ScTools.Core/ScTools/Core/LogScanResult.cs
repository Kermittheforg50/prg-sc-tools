using System.Collections.Generic;

namespace ScTools.Core;

public sealed class LogScanResult
{
	public bool Ok;

	public string Error = "";

	public string Folder = "";

	public List<LogBlueprintEvent> Events = new List<LogBlueprintEvent>();

	public List<LogFileResult> Files = new List<LogFileResult>();

	public List<string> Templates = new List<string>();
}
