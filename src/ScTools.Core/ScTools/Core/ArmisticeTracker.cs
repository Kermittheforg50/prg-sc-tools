namespace ScTools.Core;

public sealed class ArmisticeTracker
{
	private bool? last;

	public bool? InArmistice => last;

	public void Reset()
	{
		last = null;
	}

	public ArmisticeTransition Update(TelemetryActor a)
	{
		if (a == null || !a.HasLocation)
		{
			return ArmisticeTransition.None;
		}
		bool armisticeZone = a.ArmisticeZone;
		ArmisticeTransition result = ArmisticeTransition.None;
		if (last.HasValue && last.Value != armisticeZone)
		{
			result = (armisticeZone ? ArmisticeTransition.Entered : ArmisticeTransition.Left);
		}
		last = armisticeZone;
		return result;
	}
}
