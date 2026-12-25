namespace ScTools.Core;

public sealed class SavedHaulLeg
{
	public string Commodity = "";

	public int Scu;

	public string BuyAt = "";

	public string SellAt = "";

	public double BuyPrice;

	public double SellPrice;

	public double Cost;

	public double Sale;

	public double Profit;

	public bool Done;

	public double? AutoLoadCost;

	public double? AutoUnloadCost;
}
