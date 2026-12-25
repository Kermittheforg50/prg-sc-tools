using System;
using System.Collections.Generic;

namespace ScTools.Core;

public sealed class BlueprintData
{
	public bool ShowPinned = true;

	public bool ShowWishPin;

	public bool ShowWikeloPin = true;

	public List<WishItem> Wishlist = new List<WishItem>();

	public List<PinItem> Pins = new List<PinItem>();

	public List<PinItem> WikeloPins = new List<PinItem>();

	public List<OwnedItem> Owned = new List<OwnedItem>();

	public string LastScan = "";

	public Dictionary<string, string> LogFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}
