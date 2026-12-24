namespace ScTools.Core;

public sealed class HaulEstimate
{
	public bool Known;

	public double PerScu;

	public string From = "";

	public double Payout;

	public double? Paid;

	public double? Profit;

	public string Note = "";

	public string Terminal = "";

	public double AutoFees;
}
