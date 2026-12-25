using System;
using System.Globalization;

namespace GssiLife;

internal static class McRaids
{
	internal sealed class Raid
	{
		internal string BusinessId;

		internal int FactoryType;

		internal int Location;

		internal int Variant;

		internal int RemainingMs;

		internal int Stage;

		internal int StartUnits;

		internal bool Drains => Variant == 1 && (FactoryType == 0 || FactoryType == 2 || FactoryType == 3);

		internal bool SeizesSupplies => Variant == 0 || FactoryType == 1;

		internal string Encode()
		{
			return string.Join(":", BusinessId, F(FactoryType), F(Location), F(Variant), F(RemainingMs), F(Stage), F(StartUnits));
		}
	}

	internal const int TimeLimitMs = 1800000;

	internal const int CopRaid = 0;

	internal const int SpecialRaid = 1;

	private const string StateKey = "mc.raid";

	private static readonly int[] Hours = new int[5] { 4, 3, 6, 5, 7 };

	private static string F(int v)
	{
		return v.ToString(CultureInfo.InvariantCulture);
	}

	private static string TimerKey(BusinessState b)
	{
		return b.Id + ".raidMs";
	}

	internal static long ThresholdMs(int type, BusinessState business)
	{
		return (long)Hours[type] * 3600000L * ((business.SecurityLevel <= 0) ? 1 : 2);
	}

	internal static long Timer(PlayerState state, BusinessState business)
	{
		string value;
		long result;
		return (state.Data.TryGetValue(TimerKey(business), out value) && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result)) ? result : 0;
	}

	internal static bool HasRaidableStock(int type, BusinessState business)
	{
		return business.Owned && business.Active && business.Stock * 5 >= McProduction.Table[type].Capacity;
	}

	internal static bool Accumulate(PlayerState state, int type, BusinessState business, int elapsedMs)
	{
		if (elapsedMs <= 0 || !HasRaidableStock(type, business))
		{
			return false;
		}
		long num = Timer(state, business) + elapsedMs;
		state.Data[TimerKey(business)] = num.ToString(CultureInfo.InvariantCulture);
		return num >= ThresholdMs(type, business);
	}

	internal static Raid Read(PlayerState state)
	{
		if (!state.Data.TryGetValue("mc.raid", out var value))
		{
			return null;
		}
		string[] array = value.Split(':');
		if (array.Length != 7)
		{
			return null;
		}
		int[] array2 = new int[6];
		for (int i = 0; i < 6; i++)
		{
			if (!int.TryParse(array[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out array2[i]))
			{
				return null;
			}
		}
		if (array2[0] < 0 || array2[0] >= McFactoryCatalog.Factories.Length || array2[1] < 0 || array2[1] >= McFactoryCatalog.Factories[array2[0]].Sites.Length || array2[2] < 0 || array2[2] > 1)
		{
			return null;
		}
		Raid raid = new Raid();
		raid.BusinessId = array[0];
		raid.FactoryType = array2[0];
		raid.Location = array2[1];
		raid.Variant = array2[2];
		raid.RemainingMs = Math.Max(0, Math.Min(1800000, array2[3]));
		raid.Stage = array2[4];
		raid.StartUnits = Math.Max(0, array2[5]);
		return raid;
	}

	internal static bool Active(PlayerState state, string businessId)
	{
		Raid raid = Read(state);
		return raid != null && (businessId == null || raid.BusinessId == businessId);
	}

	internal static bool TryStart(PlayerState state, int type, BusinessState business, int variant, Action save)
	{
		if (Read(state) != null || variant < 0 || variant > 1 || IslandBiz.IsIsland(business) || !HasRaidableStock(type, business))
		{
			return false;
		}
		McSales.Job job = McSales.Read(state);
		if (job != null && job.BusinessId == business.Id)
		{
			return false;
		}
		state.Data.TryGetValue(TimerKey(business), out var value);
		Raid raid = new Raid();
		raid.BusinessId = business.Id;
		raid.FactoryType = type;
		raid.Location = business.Location;
		raid.Variant = variant;
		raid.RemainingMs = 1800000;
		raid.StartUnits = business.Stock;
		Raid raid2 = raid;
		state.Data.Remove(TimerKey(business));
		state.Data["mc.raid"] = raid2.Encode();
		try
		{
			save();
		}
		catch
		{
			state.Data.Remove("mc.raid");
			if (value != null)
			{
				state.Data[TimerKey(business)] = value;
			}
			throw;
		}
		return true;
	}

	internal static void Update(PlayerState state, Raid raid)
	{
		if (state.Data.TryGetValue("mc.raid", out var value) && value.Split(':')[0] == raid.BusinessId)
		{
			state.Data["mc.raid"] = raid.Encode();
		}
	}

	internal static int DrainedStock(Raid raid, int stock)
	{
		if (!raid.Drains || raid.Stage > 0)
		{
			return stock;
		}
		long val = ((long)raid.StartUnits * (long)raid.RemainingMs + 1800000 - 1) / 1800000;
		return (int)Math.Min(stock, val);
	}

	internal static bool TryFinish(PlayerState state, Raid raid, bool defended, Action save)
	{
		if (!state.Data.TryGetValue("mc.raid", out var value) || value.Split(':')[0] != raid.BusinessId)
		{
			return false;
		}
		state.Businesses.TryGetValue(raid.BusinessId, out var value2);
		int stock = value2?.Stock ?? 0;
		int supplies = value2?.Supplies ?? 0;
		if (!defended && value2 != null)
		{
			value2.Stock = 0;
			if (raid.SeizesSupplies)
			{
				value2.Supplies = 0;
			}
		}
		Reputation.OnRaid(defended, "цех байкеров");
		state.Data.Remove("mc.raid");
		try
		{
			save();
		}
		catch
		{
			if (value2 != null)
			{
				value2.Stock = stock;
				value2.Supplies = supplies;
			}
			state.Data["mc.raid"] = value;
			throw;
		}
		return true;
	}
}
