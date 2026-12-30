using System.Text.Json;

namespace ScTools.Core;

public sealed class GameData
{
	public string Root;

	public ShipDb Ships;

	public ShipPriceDb ShipPrices;

	public TradeDb Trade;

	public UexPriceDb UexPrices;

	public LoadoutPlanDb LoadoutPlan;

	public LoadoutQualityIndex Quality;

	public StockLoadoutDb StockLoadouts;

	public JsonDocument LoanerMatrix;

	public JsonDocument ComesWith;

	public RecipeIndex Recipes;

	public WikeloSourceDb WikeloSources;

	public RepContractsDb RepContracts;

	public static GameData Load(string root)
	{
		GameData gameData = new GameData();
		gameData.Root = root;
		gameData.Reload();
		return gameData;
	}

	public void Reload()
	{
		Ships = Hangar.ReadShipDb(SettingsStore.DataFile(Root, "ships-snapshot.json"));
		ShipPrices = ScTools.Core.ShipPrices.Read(SettingsStore.DataFile(Root, "uex-ship-prices.json"));
		Trade = ScTools.Core.Trade.ReadTradeDb(SettingsStore.DataFile(Root, "uex-trade-prices.json"));
		UexPrices = Hauling.ReadUexPrices(SettingsStore.DataFile(Root, "uex-prices.json"));
		LoadoutPlan = Loadout.ReadPlanDb(SettingsStore.DataFile(Root, "loadout-planner.json"));
		Quality = Loadout.ReadQualityIndex(Root);
		StockLoadouts = ScTools.Core.StockLoadouts.Read(SettingsStore.DataFile(Root, "ship-loadouts.json"));
		try
		{
			LoanerMatrix = J.ParseFile(SettingsStore.DataFile(Root, "loaner-matrix.json"));
		}
		catch
		{
		}
		try
		{
			ComesWith = J.ParseFile(SettingsStore.DataFile(Root, "hangar-comes-with.json"));
		}
		catch
		{
		}
		Recipes = Blueprints.LoadRecipes(Root);
		WikeloSources = Blueprints.LoadWikeloSources(Root);
		RepContracts = RepDb.Load(Root);
	}
}
