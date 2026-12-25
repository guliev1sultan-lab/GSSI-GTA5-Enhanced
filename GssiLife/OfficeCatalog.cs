using System;

namespace GssiLife;

public static class OfficeCatalog
{
	internal const string GarageBuyKey = "office.buy.garages";

	internal const string WorkshopBuyKey = "office.buy.workshop";

	public const long FontPrice = 50000L;

	public const long SafePrice = 335000L;

	public const long GunLockerPrice = 520000L;

	public const long AccommodationPrice = 795000L;

	public const long AssistantChangePrice = 150000L;

	public const long DailyFee = 800L;

	public static readonly string[] Names = new string[4] { "Maze Bank West", "Arcadius Business Center", "Lombank West", "Maze Bank Tower" };

	public static readonly string[] Areas = new string[4] { "Del Perro", "Pillbox Hill", "Del Perro", "Pillbox Hill" };

	public static readonly long[] Prices = new long[4] { 1000000L, 2250000L, 3100000L, 4000000L };

	public static readonly string[] IplPrefix = new string[4] { "ex_sm_15_office_", "ex_dt1_02_office_", "ex_sm_13_office_", "ex_dt1_11_office_" };

	public static readonly string[] Decors = new string[9] { "Executive Rich", "Executive Cool", "Executive Contrast", "Old Spice Classical", "Old Spice Vintage", "Old Spice Warms", "Power Broker Conservative", "Power Broker Polished", "Power Broker Ice" };

	public static readonly long[] DecorPrices = new long[9] { 0L, 415000L, 500000L, 685000L, 760000L, 950000L, 835000L, 910000L, 1000000L };

	internal static readonly long[] GarageDecorPrices = new long[4] { 150000L, 285000L, 415000L, 500000L };

	internal static readonly long[] GarageLightingPrices = new long[9] { 75000L, 81500L, 85000L, 87500L, 92500L, 99500L, 105000L, 127500L, 150000L };

	internal static readonly long[] GarageNumberingPrices = new long[9] { 50000L, 62500L, 75000L, 87500L, 100000L, 132500L, 165000L, 197500L, 250000L };

	internal static readonly PropertyPurchaseOption[] PurchaseOptionsList;

	public static readonly string[] DecorSuffix;

	internal static PropertyOffer Offer(int location)
	{
		PropertyOffer propertyOffer = new PropertyOffer();
		propertyOffer.Id = "office_" + location;
		propertyOffer.Category = "ceo_office";
		propertyOffer.Name = Names[location];
		propertyOffer.Location = location;
		propertyOffer.BasePrice = Prices[location];
		return propertyOffer;
	}

	private static string[] Variants(int n)
	{
		string[] array = new string[n];
		for (int i = 0; i < n; i++)
		{
			array[i] = "Вариант " + (i + 1);
		}
		return array;
	}

	private static long[] GarageFloorPrices()
	{
		long[] array = new long[4];
		for (int i = 1; i < array.Length; i++)
		{
			array[i] = array[i - 1] + OfficeGarageCatalog.ModulePrice(i - 1);
		}
		return array;
	}

	private static int DataInt(PurchaseOptions o, string key)
	{
		string value;
		int result;
		return (o.Data.TryGetValue(key, out value) && int.TryParse(value, out result)) ? result : 0;
	}

	internal static void ApplyGarageChoices(PlayerState state, int location)
	{
		if (state.Data.TryGetValue("office.buy.garages", out var value) && int.TryParse(value, out var result))
		{
			OfficeGarageState officeGarageState = new OfficeGarageState(state, location);
			for (int i = 0; i < Math.Min(result, 3); i++)
			{
				officeGarageState.MarkPurchased(i);
			}
			if (state.Data.ContainsKey("office.buy.workshop"))
			{
				officeGarageState.TryPurchaseWorkshop();
			}
		}
		state.Data.Remove("office.buy.garages");
		state.Data.Remove("office.buy.workshop");
	}

	private static long[] FontPrices()
	{
		long[] array = new long[OfficeWorld.SignFonts.Length];
		for (int i = 1; i < array.Length; i++)
		{
			array[i] = 50000L;
		}
		return array;
	}

	public static long OptionsPrice(PurchaseOptions o)
	{
		long num = DecorPrices[Math.Max(0, Math.Min(8, o.InteriorStyle))];
		if (((uint)o.SecurityLevel & (true ? 1u : 0u)) != 0)
		{
			num += 335000;
		}
		if (((uint)o.SecurityLevel & 2u) != 0)
		{
			num += 520000;
		}
		if (o.PersonalQuarters)
		{
			num += 795000;
		}
		if (o.Data.TryGetValue("office.orgfont", out var value) && value != "0")
		{
			num += 50000;
		}
		int num2 = Math.Max(0, Math.Min(3, DataInt(o, "office.buy.garages")));
		if (num2 > 0)
		{
			num += GarageFloorPrices()[num2];
			int num3 = DataInt(o, "office.garage.decor");
			int num4 = DataInt(o, "office.garage.lighting");
			int num5 = DataInt(o, "office.garage.numbering");
			if (num3 > 1 && num3 <= 4)
			{
				num += GarageDecorPrices[num3 - 1];
			}
			if (num4 > 1 && num4 <= 9)
			{
				num += GarageLightingPrices[num4 - 1];
			}
			if (num5 > 1 && num5 <= 9)
			{
				num += GarageNumberingPrices[num5 - 1];
			}
			if (o.Data.ContainsKey("office.buy.workshop"))
			{
				num += 900000;
			}
		}
		return num;
	}

	static OfficeCatalog()
	{
		PropertyPurchaseOption[] array = new PropertyPurchaseOption[12]
		{
			new PropertyPurchaseOption("Интерьер", "9 вариантов оформления офиса", Decors, DecorPrices, delegate(PurchaseOptions o, int i)
			{
				o.InteriorStyle = i;
			}),
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null,
			null
		};
		string[] names = new string[2] { "Женщина", "Мужчина" };
		long[] prices = new long[2];
		array[1] = new PropertyPurchaseOption("Помощник", "Бесплатно при покупке", names, prices, delegate(PurchaseOptions o, int i)
		{
			o.Staff = i;
		});
		array[2] = new PropertyPurchaseOption("Сейф с деньгами", "", new string[2] { "Нет", "Да" }, new long[2] { 0L, 335000L }, delegate(PurchaseOptions o, int i)
		{
			o.SecurityLevel = (o.SecurityLevel & -2) | i;
		});
		array[3] = new PropertyPurchaseOption("Шкафчик для оружия", "", new string[2] { "Нет", "Да" }, new long[2] { 0L, 520000L }, delegate(PurchaseOptions o, int i)
		{
			o.SecurityLevel = (o.SecurityLevel & -3) | (i << 1);
		});
		array[4] = new PropertyPurchaseOption("Жилое помещение", "Кровать, гардероб, душ", new string[2] { "Нет", "Да" }, new long[2] { 0L, 795000L }, delegate(PurchaseOptions o, int i)
		{
			o.PersonalQuarters = i == 1;
		});
		array[5] = new PropertyPurchaseOption("Шрифт вывески", "Название организации над входом", OfficeWorld.SignFonts, FontPrices(), delegate(PurchaseOptions o, int i)
		{
			o.Data["office.orgfont"] = i.ToString();
		});
		array[6] = new PropertyPurchaseOption("Цвет вывески", "", OfficeWorld.SignColors, new long[OfficeWorld.SignColors.Length], delegate(PurchaseOptions o, int i)
		{
			o.Data["office.orgcolor"] = i.ToString();
		});
		array[7] = new PropertyPurchaseOption("Гараж CEO", "20 машин на каждом этаже", new string[4] { "Нет", "1 этаж", "2 этажа", "3 этажа" }, GarageFloorPrices(), delegate(PurchaseOptions o, int i)
		{
			if (i > 0)
			{
				o.Data["office.buy.garages"] = i.ToString();
			}
			else
			{
				o.Data.Remove("office.buy.garages");
			}
		});
		array[8] = new PropertyPurchaseOption("Гараж: оформление", "Если куплен гараж", new string[4] { "Декор 1", "Декор 2", "Декор 3", "Декор 4" }, AutoShopCatalog.FreeDefault(GarageDecorPrices), delegate(PurchaseOptions o, int i)
		{
			o.Data["office.garage.decor"] = (i + 1).ToString();
		});
		array[9] = new PropertyPurchaseOption("Гараж: освещение", "Если куплен гараж", Variants(9), AutoShopCatalog.FreeDefault(GarageLightingPrices), delegate(PurchaseOptions o, int i)
		{
			o.Data["office.garage.lighting"] = (i + 1).ToString();
		});
		array[10] = new PropertyPurchaseOption("Гараж: нумерация этажей", "Если куплен гараж", Variants(9), AutoShopCatalog.FreeDefault(GarageNumberingPrices), delegate(PurchaseOptions o, int i)
		{
			o.Data["office.garage.numbering"] = (i + 1).ToString();
		});
		array[11] = new PropertyPurchaseOption("Мастерская CEO", "Тюнинг машин в гараже; нужен гараж", new string[2] { "Нет", "Да" }, new long[2] { 0L, 900000L }, delegate(PurchaseOptions o, int i)
		{
			if (i == 1)
			{
				o.Data["office.buy.workshop"] = "1";
			}
			else
			{
				o.Data.Remove("office.buy.workshop");
			}
		});
		PurchaseOptionsList = array;
		DecorSuffix = new string[9] { "02b", "02c", "02a", "01b", "01c", "01a", "03b", "03c", "03a" };
	}
}
