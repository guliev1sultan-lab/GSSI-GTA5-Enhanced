using System;

namespace GssiLife;

public static class AutoShopCatalog
{
	public const long TintPrice = 187500L;

	public const long StaffPrice = 385000L;

	public const long QuartersPrice = 340000L;

	public const long CarLiftPrice = 650000L;

	public const long DailyFee = 250L;

	internal static readonly PropertyOffer[] Offers = new PropertyOffer[5]
	{
		Offer("mission_row", "Mission Row", 0, 1670000L),
		Offer("strawberry", "Strawberry", 1, 1705000L),
		Offer("rancho", "Rancho", 2, 1750000L),
		Offer("burton", "Burton", 3, 1830000L),
		Offer("la_mesa", "La Mesa", 4, 1920000L)
	};

	public static readonly string[] Styles = new string[9] { "Undressed", "Flawless", "Polished", "Concrete Chic", "Nostalgia Trip", "Route 68", "Super Chibi", "Wildstyle", "Race and Chase" };

	public static readonly long[] StylePrices = new long[9] { 250000L, 265000L, 275000L, 285000L, 325000L, 340000L, 360000L, 425000L, 450000L };

	public static readonly string[] Tints = new string[9] { "Жёлтый", "Белый", "Чёрный", "Зелёный", "Оранжевый", "Красный", "Розовый", "Синий", "Фиолетовый" };

	public static readonly string[] Emblems = new string[7] { "Hot Rod", "Americana", "Euro", "Modern", "JPN", "Wildstyle", "Joystick" };

	public static readonly long[] EmblemPrices = new long[7] { 25000L, 62000L, 68500L, 75500L, 85000L, 94500L, 104500L };

	internal static readonly PropertyPurchaseOption[] PurchaseOptionsList = new PropertyPurchaseOption[7]
	{
		new PropertyPurchaseOption("Стиль", "9 стилей интерьера", Styles, FreeDefault(StylePrices), delegate(PurchaseOptions o, int i)
		{
			o.InteriorStyle = i;
		}),
		new PropertyPurchaseOption("Оттенок", "9 цветов", Tints, new long[9] { 0L, 187500L, 187500L, 187500L, 187500L, 187500L, 187500L, 187500L, 187500L }, delegate(PurchaseOptions o, int i)
		{
			o.Decor = i;
		}),
		new PropertyPurchaseOption("Эмблема", "", Emblems, FreeDefault(EmblemPrices), delegate(PurchaseOptions o, int i)
		{
			o.GarageLevel = i;
		}),
		new PropertyPurchaseOption("Сотрудник 1", "Доставляет машины клиентов", new string[2] { "Нет", "Нанять" }, new long[2] { 0L, 385000L }, delegate(PurchaseOptions o, int i)
		{
			o.Staff = (o.Staff & -2) | i;
		}),
		new PropertyPurchaseOption("Сотрудник 2", "Доставляет машины клиентов", new string[2] { "Нет", "Нанять" }, new long[2] { 0L, 385000L }, delegate(PurchaseOptions o, int i)
		{
			o.Staff = (o.Staff & -3) | (i << 1);
		}),
		new PropertyPurchaseOption("Жилое помещение", "Гардероб, оружейный шкаф, кровать", new string[2] { "Нет", "Да" }, new long[2] { 0L, 340000L }, delegate(PurchaseOptions o, int i)
		{
			o.PersonalQuarters = i == 1;
		}),
		new PropertyPurchaseOption("Второй подъёмник", "Две машины клиентов одновременно", new string[2] { "Нет", "Да" }, new long[2] { 0L, 650000L }, delegate(PurchaseOptions o, int i)
		{
			o.EquipmentLevel = i;
		})
	};

	private static PropertyOffer Offer(string id, string name, int location, long price)
	{
		PropertyOffer propertyOffer = new PropertyOffer();
		propertyOffer.Id = "autoshop_" + id;
		propertyOffer.Category = "auto_shop";
		propertyOffer.Name = name;
		propertyOffer.Location = location;
		propertyOffer.BasePrice = price;
		return propertyOffer;
	}

	internal static long[] FreeDefault(long[] prices)
	{
		long[] array = (long[])prices.Clone();
		array[0] = 0L;
		return array;
	}

	public static long OptionsPrice(PurchaseOptions o)
	{
		long num = 0L;
		if (o.InteriorStyle > 0)
		{
			num += StylePrices[Math.Min(8, o.InteriorStyle)];
		}
		if (o.Decor > 0)
		{
			num += 187500;
		}
		if (o.GarageLevel > 0)
		{
			num += EmblemPrices[Math.Min(6, o.GarageLevel)];
		}
		if (((uint)o.Staff & (true ? 1u : 0u)) != 0)
		{
			num += 385000;
		}
		if (((uint)o.Staff & 2u) != 0)
		{
			num += 385000;
		}
		if (o.PersonalQuarters)
		{
			num += 340000;
		}
		if (o.EquipmentLevel > 0)
		{
			num += 650000;
		}
		return num;
	}

	public static int StaffCount(int mask)
	{
		return ((((uint)mask & (true ? 1u : 0u)) != 0) ? 1 : 0) + ((((uint)mask & 2u) != 0) ? 1 : 0);
	}
}
