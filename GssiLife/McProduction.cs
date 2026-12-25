using System;
using System.Globalization;

namespace GssiLife;

internal static class McProduction
{
	internal sealed class Rules
	{
		public readonly int Capacity;

		public readonly int BaseMs;

		public readonly int EquipmentTimeReduction;

		public readonly int StaffTimeReduction;

		public readonly int SupplyCost;

		public readonly int EquipmentSupplyReduction;

		public readonly int BaseValue;

		public readonly int EquipmentValue;

		public readonly int StaffValue;

		internal Rules(int capacity, int baseMs, int equipmentTimeReduction, int staffTimeReduction, int supplyCost, int equipmentSupplyReduction, int baseValue, int equipmentValue, int staffValue)
		{
			Capacity = capacity;
			BaseMs = baseMs;
			EquipmentTimeReduction = equipmentTimeReduction;
			StaffTimeReduction = staffTimeReduction;
			SupplyCost = supplyCost;
			EquipmentSupplyReduction = equipmentSupplyReduction;
			BaseValue = baseValue;
			EquipmentValue = equipmentValue;
			StaffValue = staffValue;
		}

		internal int Interval(BusinessState business)
		{

			return Math.Max(1000, (BaseMs - ((business.EquipmentLevel > 0) ? EquipmentTimeReduction : 0) - ((business.Staff > 0) ? StaffTimeReduction : 0)) / NightclubCatalog.ProductionSpeedUp);
		}

		internal int Cost(BusinessState business)
		{
			return SupplyCost - ((business.EquipmentLevel > 0) ? EquipmentSupplyReduction : 0);
		}

		internal int Value(BusinessState business)
		{
			return BaseValue + ((business.EquipmentLevel > 0) ? EquipmentValue : 0) + ((business.Staff > 0) ? StaffValue : 0);
		}
	}

	internal static readonly Rules[] Table = new Rules[5]
	{
		new Rules(20, 1800000, 360000, 360000, 24, 12, 11475, 1700, 1700),
		new Rules(10, 3000000, 600000, 600000, 50, 25, 27000, 4000, 4000),
		new Rules(80, 360000, 60000, 60000, 4, 2, 2025, 300, 300),
		new Rules(40, 720000, 120000, 120000, 10, 5, 4725, 700, 700),
		new Rules(60, 300000, 60000, 60000, 4, 2, 1350, 200, 200)
	};

	private static string Key(BusinessState business)
	{
		return business.Id + ".productionMs";
	}

	internal static int Progress(PlayerState state, BusinessState business)
	{
		string value;
		int result;
		return (state.Data.TryGetValue(Key(business), out value) && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result)) ? result : 0;
	}

	internal static string ProgressKey(BusinessState business)
	{
		return Key(business);
	}

	internal static int Advance(PlayerState state, BusinessState business, Rules rules, int elapsed, Action save)
	{
		if (!business.Owned || !business.Active || elapsed <= 0 || business.Stock >= rules.Capacity || business.Supplies < rules.Cost(business))
		{
			return 0;
		}
		int num = rules.Interval(business);
		int num2 = rules.Cost(business);
		string key = Key(business);
		state.Data.TryGetValue(key, out var value);
		long num3 = (long)Math.Min(num, Progress(state, business)) + (long)elapsed;
		int num4 = (int)Math.Min(num3 / num, Math.Min(rules.Capacity - business.Stock, business.Supplies / num2));
		int stock = business.Stock;
		int supplies = business.Supplies;
		business.Stock += num4;
		business.Supplies -= num4 * num2;
		long num5 = num3 - (long)num4 * (long)num;
		if (business.Stock >= rules.Capacity || business.Supplies < num2 || num5 <= 0)
		{
			state.Data.Remove(key);
		}
		else
		{
			state.Data[key] = num5.ToString(CultureInfo.InvariantCulture);
		}
		if (num4 == 0)
		{
			return 0;
		}
		try
		{
			save();
		}
		catch
		{
			business.Stock = stock;
			business.Supplies = supplies;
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
		return num4;
	}
}
