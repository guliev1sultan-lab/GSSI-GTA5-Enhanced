using System;
using System.Globalization;

namespace GssiLife;

internal static class McSupplies
{
	internal const int Capacity = 100;

	internal const int DeliveryMs = 600000;

	private static string OrderKey(BusinessState business)
	{
		return business.Id + ".supplyPending";
	}

	internal static int Remaining(PlayerState state, BusinessState business)
	{
		int units;
		return Read(state, business, out units);
	}

	private static int Read(PlayerState state, BusinessState business, out int units)
	{
		units = 0;
		if (!state.Data.TryGetValue(OrderKey(business), out var value))
		{
			return 0;
		}
		string[] array = value.Split(':');
		if (array.Length != 2 || !int.TryParse(array[0], NumberStyles.None, CultureInfo.InvariantCulture, out var result) || !int.TryParse(array[1], NumberStyles.None, CultureInfo.InvariantCulture, out units) || units < 20 || units > 100 || units % 20 != 0)
		{
			return 0;
		}
		return Math.Max(0, Math.Min(600000, result));
	}

	private static string Encode(int ms, int units)
	{
		return ms.ToString(CultureInfo.InvariantCulture) + ":" + units.ToString(CultureInfo.InvariantCulture);
	}

	internal static int Price(BusinessState business)
	{
		int num = 100 - Math.Max(0, Math.Min(100, business.Supplies));
		return (num + 19) / 20 * 15000;
	}

	internal static bool TryOrder(PlayerState state, BusinessState business, int quotedPrice, Action save)
	{
		McSales.Job job = McSales.Read(state);
		if (business == null || !business.Active || !McPurchases.Mine(state, business) || Remaining(state, business) > 0 || quotedPrice <= 0 || quotedPrice != Price(business) || (job != null && job.IsResupply && job.BusinessId == business.Id) || !BusinessBank.CanSpend(GssiLedger.KeyOf(business), quotedPrice))
		{
			return false;
		}
		if (business.Category == "bunker")
		{
			BunkerCore.Job job2 = BunkerCore.ReadJob(state);
			if (BunkerCore.RaidActive(state, business.Id) || (job2 != null && job2.Kind == 1 && job2.BusinessId == business.Id))
			{
				return false;
			}
		}
		string key = OrderKey(business);
		state.Data.TryGetValue(key, out var value);
		state.Data[key] = Encode(600000, quotedPrice / 15000 * 20);
		try
		{
			save();
		}
		catch
		{
			if (value == null)
			{
				state.Data.Remove(key);
			}
			else
			{
				state.Data[key] = value;
			}
			throw;
		}
		GssiLedger.Expense(business, quotedPrice, "Закупка сырья");
		return true;
	}

	internal static bool Advance(PlayerState state, BusinessState business, int elapsedMs, Action save)
	{
		int units;
		int num = Read(state, business, out units);
		if (!business.Owned || !business.Active || num <= 0 || elapsedMs <= 0)
		{
			return false;
		}
		string key = OrderKey(business);
		if (elapsedMs < num)
		{
			state.Data[key] = Encode(num - elapsedMs, units);
			return false;
		}
		int supplies = business.Supplies;
		business.Supplies = Math.Min(100, Math.Max(0, Math.Min(100, supplies)) + units);
		state.Data.Remove(key);
		try
		{
			save();
		}
		catch
		{
			business.Supplies = supplies;
			state.Data[key] = Encode(num, units);
			throw;
		}
		return true;
	}
}
