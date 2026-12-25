using System;
using System.Globalization;
using GTA.Math;

namespace GssiLife;

internal static class AcidCore
{
	internal const string Category = "acid_lab";

	internal const long Price = 750000L;

	internal const long EquipmentPrice = 250000L;

	internal const long NamePrice = 0L;

	internal const int SupplyCap = 100;

	internal const int ProductCap = 160;

	internal const int SupplyUnitPrice = 600;

	internal const int BoostUnits = 80;

	internal const int SaleDrops = 5;

	internal static readonly Vector3 FreakshopProbe = new Vector3(570.9713f, -420.0727f, -70f);

	internal static readonly Vector3 LabProbe = new Vector3(483.4252f, -2625.071f, -50f);

	internal static PropertyOffer Offer()
	{
		PropertyOffer propertyOffer = new PropertyOffer();
		propertyOffer.Id = "acid_lab_0";
		propertyOffer.Category = "acid_lab";
		propertyOffer.Name = "Кислотная лаборатория";
		propertyOffer.Location = 0;
		propertyOffer.BasePrice = 750000L;
		return propertyOffer;
	}

	private static string K(BusinessState b, string k)
	{
		return b.Id + "." + k;
	}

	private static long L(PlayerState s, string k)
	{
		string value;
		long result;
		return (s.Data.TryGetValue(k, out value) && long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result)) ? result : 0;
	}

	private static void Set(PlayerState s, string k, long v)
	{
		s.Data[k] = v.ToString(CultureInfo.InvariantCulture);
	}

	internal static BusinessState Owned(PlayerState s)
	{
		foreach (BusinessState value in s.Businesses.Values)
		{
			if (value.Owned && value.Category == "acid_lab")
			{
				return value;
			}
		}
		return null;
	}

	internal static int UnitMs(BusinessState b)
	{
		return Math.Max(1000, ((b.EquipmentLevel > 0) ? 90000 : 135000) / NightclubCatalog.ProductionSpeedUp);
	}

	internal static int SupplyPerUnit(BusinessState b)
	{
		return (b.EquipmentLevel > 0) ? 1 : 2;
	}

	internal static int UnitValue(BusinessState b)
	{
		int num = ((b.EquipmentLevel > 0) ? 2095 : 1485);
		return (b.Decor > 0) ? (num * 105 / 100) : num;
	}

	internal static long SaleValue(BusinessState b)
	{
		return (long)b.Stock * (long)UnitValue(b);
	}

	internal static bool ReserveSale(BusinessState lab, int units, Action save)
	{
		if (!lab.Owned || units <= 0 || lab.Stock != units)
		{
			return false;
		}
		lab.Stock = 0;
		try
		{
			save();
		}
		catch
		{
			lab.Stock = units;
			throw;
		}
		return true;
	}

	internal static int SupplyPrice(int units)
	{
		return Math.Max(20, units) * 600;
	}

	internal static bool TryBuySupplies(PlayerState s, BusinessState b, Action save)
	{
		int num = 100 - b.Supplies;
		if (num < 20)
		{
			return false;
		}
		int num2 = SupplyPrice(num);
		if (!BusinessBank.CanSpend(GssiLedger.KeyOf(b), num2))
		{
			return false;
		}
		b.Supplies = 100;
		try
		{
			save();
		}
		catch
		{
			b.Supplies = 100 - num;
			throw;
		}
		GssiLedger.Expense(b, num2, "Закупка сырья");
		return true;
	}

	internal static bool TryUpgrade(PlayerState state, BusinessState lab, Action save)
	{
		if (!lab.Owned || lab.EquipmentLevel != 0 || !BusinessBank.CanSpend(GssiLedger.KeyOf(lab), 250000))
		{
			return false;
		}
		long bank = state.Bank;
		lab.EquipmentLevel = 1;
		try
		{
			save();
		}
		catch
		{
			state.Bank = bank;
			lab.EquipmentLevel = 0;
			throw;
		}
		GssiLedger.Expense(lab, 250000, "Улучшение: оборудование лаборатории");
		return true;
	}

	internal static bool BoostReady(PlayerState s, BusinessState b, DateTime now)
	{
		return L(s, K(b, "boostLeft")) == 0 && now.Ticks >= L(s, K(b, "boostNext"));
	}

	internal static void StartBoost(PlayerState s, BusinessState b, DateTime now)
	{
		Set(s, K(b, "boostLeft"), 80L);
		Set(s, K(b, "boostNext"), now.AddHours(24.0).Ticks);
	}

	internal static int Advance(PlayerState s, BusinessState b, int elapsed, int extraFactor)
	{
		if (!b.Owned || elapsed <= 0 || b.Stock >= 160 || b.Supplies < SupplyPerUnit(b))
		{
			return 0;
		}
		long num = L(s, K(b, "boostLeft"));
		long num2 = L(s, K(b, "prodMs")) + (long)elapsed * (long)extraFactor * ((num <= 0) ? 1 : 2);
		int num3 = (int)Math.Min(num2 / UnitMs(b), Math.Min(160 - b.Stock, b.Supplies / SupplyPerUnit(b)));
		b.Stock += num3;
		b.Supplies -= num3 * SupplyPerUnit(b);
		num2 -= (long)num3 * (long)UnitMs(b);
		if (b.Stock >= 160 || b.Supplies < SupplyPerUnit(b))
		{
			num2 = 0L;
		}
		Set(s, K(b, "prodMs"), num2);
		if (num > 0)
		{
			Set(s, K(b, "boostLeft"), Math.Max(0L, num - num3));
		}
		return num3;
	}
}
