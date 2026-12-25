using System;
using System.Collections.Generic;
using System.Globalization;

namespace GssiLife;

internal static class PropertyRegistry
{
	internal static readonly List<PropertyDef> All = new List<PropertyDef>();

	internal static PropertyDef Find(string category)
	{
		foreach (PropertyDef item in All)
		{
			if (item.Category == category)
			{
				return item;
			}
		}
		return null;
	}

	private static readonly HashSet<string> OnlyOne = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ceo_office", "mc_clubhouse", "agency", "mansion", "yacht", "kosatka" };

	internal static readonly HashSet<string> WaitingWorldFix = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { };

	internal static bool SingleOwner(string category)
	{
		return category != null && (OnlyOne.Contains(category) || WaitingWorldFix.Contains(category));
	}

	internal static long OptionsPrice(string category, PurchaseOptions o)
	{
		return Find(category)?.OptionsPrice(o) ?? (-1);
	}

	internal static int TickSafe(PlayerState s, BusinessState b, PropertyDef d, int elapsed)
	{
		if (d.DailyIncome == null)
		{
			return 0;
		}
		string key = b.Id + ".dayMs";
		long result = 0L;
		if (s.Data.TryGetValue(key, out var value))
		{
			long.TryParse(value, out result);
		}
		result += elapsed;
		int num = 0;
		while (result >= 2880000)
		{
			result -= 2880000;
			int num2 = ((d.Category == "salvage_yard") ? SmallBusinesses.SalvageSafeCap(b) : d.SafeCap);
			int num3 = (int)Math.Min(d.DailyIncome(s, b), num2 - b.Safe);
			if (num3 > 0)
			{
				b.Safe += num3;
				num += num3;
			}
		}
		s.Data[key] = result.ToString(CultureInfo.InvariantCulture);
		return num;
	}
}
