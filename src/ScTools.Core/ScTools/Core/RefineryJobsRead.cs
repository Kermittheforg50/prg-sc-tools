using System.Collections.Generic;

namespace ScTools.Core;

public sealed class RefineryJobsRead
{
	public bool Ok = true;

	public bool Exists;

	public string Error = "";

	public List<RefineryJob> Jobs = new List<RefineryJob>();
}
