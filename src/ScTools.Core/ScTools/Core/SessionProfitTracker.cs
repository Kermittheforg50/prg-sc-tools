using System;
using System.Globalization;

namespace ScTools.Core;

public sealed class SessionProfitTracker
{
	private readonly object gate = new object();

	private bool hasBaseline;

	private long startingAuec;

	private long currentAuec;

	private DateTime sessionStartUtc = DateTime.UtcNow;

	public void Update(long uecBalance, DateTime? nowUtc = null)
	{
		if (uecBalance < 0)
		{
			return;
		}
		DateTime dateTime = nowUtc ?? DateTime.UtcNow;
		lock (gate)
		{
			if (!hasBaseline)
			{
				if (uecBalance != 0L)
				{
					hasBaseline = true;
					startingAuec = uecBalance;
					currentAuec = uecBalance;
					sessionStartUtc = dateTime;
				}
			}
			else
			{
				currentAuec = uecBalance;
			}
		}
	}

	public void Reset(long? newBaseline = null, DateTime? nowUtc = null)
	{
		DateTime dateTime = nowUtc ?? DateTime.UtcNow;
		lock (gate)
		{
			sessionStartUtc = dateTime;
			if (newBaseline.HasValue && newBaseline.Value > 0)
			{
				hasBaseline = true;
				startingAuec = newBaseline.Value;
				currentAuec = newBaseline.Value;
			}
			else if (hasBaseline && currentAuec > 0)
			{
				startingAuec = currentAuec;
			}
			else
			{
				hasBaseline = false;
				startingAuec = 0L;
				currentAuec = 0L;
			}
		}
	}

	public SessionProfitSnapshot Snapshot(DateTime? nowUtc = null)
	{
		DateTime dateTime = nowUtc ?? DateTime.UtcNow;
		lock (gate)
		{
			TimeSpan elapsed = ((hasBaseline && dateTime > sessionStartUtc) ? (dateTime - sessionStartUtc) : TimeSpan.Zero);
			long num = (hasBaseline ? (currentAuec - startingAuec) : 0);
			double auecPerHour = 0.0;
			if (hasBaseline && elapsed.TotalSeconds >= 1.0)
			{
				auecPerHour = (double)num / (elapsed.TotalSeconds / 3600.0);
			}
			return new SessionProfitSnapshot
			{
				HasBaseline = hasBaseline,
				StartingAuec = startingAuec,
				CurrentAuec = currentAuec,
				NetDelta = num,
				Elapsed = elapsed,
				AuecPerHour = auecPerHour
			};
		}
	}

	public static string FormatSignedAuec(long amount)
	{
		return ((amount >= 0) ? "+" : "-") + ((amount == long.MinValue) ? long.MaxValue : Math.Abs(amount)).ToString("N0", CultureInfo.InvariantCulture) + " aUEC";
	}

	public static string FormatRate(double perHour)
	{
		double num = Math.Abs(perHour);
		string text = ((perHour >= 0.0) ? "+" : "-");
		if (num >= 1000000.0)
		{
			return text + (num / 1000000.0).ToString("0.0", CultureInfo.InvariantCulture) + "M/hr";
		}
		if (num >= 1000.0)
		{
			return text + (num / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + "k/hr";
		}
		return text + Math.Round(num).ToString("0", CultureInfo.InvariantCulture) + "/hr";
	}
}
