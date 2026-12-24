using System;

namespace ScTools.Core;

public sealed class SessionProfitSnapshot
{
	public bool HasBaseline;

	public long StartingAuec;

	public long CurrentAuec;

	public long NetDelta;

	public TimeSpan Elapsed;

	public double AuecPerHour;
}
