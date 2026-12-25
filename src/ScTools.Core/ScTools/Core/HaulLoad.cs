namespace ScTools.Core;

public sealed class HaulLoad
{
	public string Id = "";

	public string Commodity = "";

	public int Scu;

	public string Destination = "";

	public bool Delivered;

	public double? Paid;

	public double? SellPrice;

	public string Origin = "";

	public double? AutoLoadCost;

	public double? AutoUnloadCost;
}
