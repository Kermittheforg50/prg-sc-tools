namespace ScTools.Core;

public sealed class PinProgressItem
{
	public string Name = "";

	public string Unit = "scu";

	public double Need;

	public double Have;

	public int MinQ;

	public int TargetQ;

	public bool Done;
}
