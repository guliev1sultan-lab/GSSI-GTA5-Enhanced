using System;

namespace GssiLife;

internal sealed class PropertyPurchaseOption
{
	internal readonly string Title;

	internal readonly string Description;

	internal readonly string[] Names;

	internal readonly long[] Prices;

	internal readonly Action<PurchaseOptions, int> Apply;

	internal bool Hidden;

	internal PropertyPurchaseOption(string title, string description, string[] names, long[] prices, Action<PurchaseOptions, int> apply)
	{
		Title = title;
		Description = description;
		Names = names;
		Prices = prices;
		Apply = apply;
	}
}
