using System;
using System.Collections.Generic;
using System.Globalization;
using GTA;
using GTA.Math;

namespace GssiLife;

internal static class ClubhouseCatalog
{
	internal sealed class Address
	{
		public readonly string Area;

		public readonly string Street;

		public readonly int Price;

		public readonly int Layout;

		public readonly Vector3 Entrance;

		public Address(string area, string street, int price, int layout, float x, float y, float z)
		{
			Area = area;
			Street = street;
			Price = price;
			Layout = layout;
			Entrance = new Vector3(x, y, z);
		}
	}

	internal const string Category = "mc_clubhouse";

	internal const int MotorcycleSlots = 10;

	internal const int GunLockerPrice = 320000;

	internal const int BikeShopPrice = 530000;

	internal const long FontPrice = 50000L;

	internal const long NamePrice = 50000L;

	internal static readonly Address[] Addresses = new Address[14]
	{
		new Address("Great Chaparral", "101 Route 68", 200000, 0, 45.9f, 2788.5f, 56.5f),
		new Address("Sandy Shores", "47 Algonquin Blvd", 210000, 0, 1737f, 3710f, 33f),
		new Address("Paleto Bay Southwest", "1 Paleto Blvd", 242000, 0, -359f, 6062f, 30f),
		new Address("Del Perro Beach", "7 Del Perro Beach", 365000, 0, -1471f, -921f, 9f),
		new Address("Rancho", "1334 Roy Lowenstein Blvd", 420000, 0, 252f, -1808f, 26f),
		new Address("Pillbox Hill", "75 Elgin Ave", 455000, 0, 36f, -1027f, 28f),
		new Address("Grapeseed", "2111 East Joshua Rd", 225000, 1, 2479.4f, 4086.53f, 37f),
		new Address("Paleto Bay Northeast", "68 Paleto Blvd", 250000, 1, -37.8f, 6419.2f, 30.5f),
		new Address("Vespucci Beach", "4 Goma St", 395000, 1, -1156f, -1575f, 7.5f),
		new Address("La Mesa", "137 Capital Blvd", 449000, 1, 939.7f, -1457.07f, 30.5f),
		new Address("Downtown Vinewood", "2214 Clinton Ave", 472000, 1, 190f, 307.7f, 104f),
		new Address("Hawick", "1778 Hawick Ave", 495000, 1, -22.3f, -192.7f, 51.5f),
		new Address("Cayo Perico", "Playa de la Isla", 560000, 0, IslandBiz.ClubDoor.X, IslandBiz.ClubDoor.Y, IslandBiz.ClubDoor.Z),
		new Address("Harmony — The Lost (шоссе 68)", "Route 68, Harmony", 800000, 0, ClubhouseHarmony.Door.X, ClubhouseHarmony.Door.Y, ClubhouseHarmony.Door.Z)

	};

	internal static readonly string[] Ipls = new string[2] { "bkr_biker_interior_placement_interior_0_biker_dlc_int_01_milo", "bkr_biker_interior_placement_interior_1_biker_dlc_int_02_milo" };

	internal static readonly Vector3[] InteriorProbes = new Vector3[2]
	{
		new Vector3(1107.04f, -3157.399f, -37.51859f),
		new Vector3(998.4809f, -3164.711f, -38.90733f)
	};

	internal static readonly Vector3[] InteriorDoors = new Vector3[2]
	{
		new Vector3(1111.8f, -3166.66f, -38.5f),
		new Vector3(997.26f, -3158.092f, -40f)
	};

	internal static readonly Vector3[] OpenRoadDesk = new Vector3[2]
	{
		new Vector3(1116.2f, -3161f, -37.8f),
		new Vector3(1008.1f, -3170.258f, -39.93f)
	};

	internal static readonly long[] WallPrices = new long[2] { 74000L, 138000L };

	internal static readonly long[] FurniturePrices = new long[2] { 81000L, 164000L };

	internal static readonly long[] HangingPrices = new long[2] { 45000L, 98000L };

	internal static readonly long[] MuralPrices = new long[9] { 80000L, 86500L, 93000L, 99500L, 106000L, 112500L, 119000L, 132000L, 150000L };

	internal static readonly long[] EmblemPrices = new long[9] { 50000L, 51500L, 53000L, 54500L, 56000L, 57500L, 59000L, 60500L, 62000L };

	internal static readonly int[][] MuralOfSlot = new int[2][]
	{
		new int[9] { 0, 8, 2, 7, 3, 4, 6, 5, 1 },
		new int[9] { 0, 1, 2, 3, 4, 5, 6, 7, 8 }
	};

	private static PropertyPurchaseOption[] options;

	internal static PropertyPurchaseOption[] PurchaseOptionsList
	{
		get
		{
			if (options != null)
			{
				return options;
			}
			string[] array = Labels("PM_BFONT_", 0, 16, "Шрифт", 6);
			string[] array2 = Labels("PM_BFCOLOUR_", 0, 16, "Цвет", 8);
			List<string> list = new List<string>();
			list.Add("Нет");
			List<string> list2 = list;
			list2.AddRange(Labels("PM_BEMBLEM_", 1, 10, "Эмблема", 9));
			string[] array3 = list2.ToArray();
			long[] array4 = new long[array3.Length];
			for (int j = 1; j < array4.Length && j <= EmblemPrices.Length; j++)
			{
				array4[j] = EmblemPrices[j - 1];
			}
			string[] array5 = new string[9];
			for (int j = 0; j < 9; j++)
			{
				array5[j] = "Роспись " + (j + 1);
			}
			options = new PropertyPurchaseOption[11]
			{
				new PropertyPurchaseOption(T("PM_BWALL", "Стены"), "", new string[2]
				{
					T("PM_BWALL_0", "Стиль A"),
					T("PM_BWALL_1", "Стиль B")
				}, Free(WallPrices), delegate(PurchaseOptions o, int i)
				{
					o.Data["clubhouse.walls"] = i.ToString();
				}),
				new PropertyPurchaseOption(T("PM_BHANGING", "Оформление стен"), "", new string[2]
				{
					T("PM_BHANGING_0", "Вариант A"),
					T("PM_BHANGING_1", "Вариант B")
				}, Free(HangingPrices), delegate(PurchaseOptions o, int i)
				{
					o.Data["clubhouse.hanging"] = i.ToString();
				}),
				new PropertyPurchaseOption("Мебель", "", new string[2]
				{
					T("PM_BFURNITURE_0", "Вариант A"),
					T("PM_BFURNITURE_1", "Вариант B")
				}, Free(FurniturePrices), delegate(PurchaseOptions o, int i)
				{
					o.Data["clubhouse.furniture"] = i.ToString();
				}),
				new PropertyPurchaseOption("Роспись", "", array5, Free(MuralPrices), delegate(PurchaseOptions o, int i)
				{
					o.Data["clubhouse.mural"] = i.ToString();
				}),
				new PropertyPurchaseOption("Шрифт названия", "", array, Flat(array.Length, 50000L), delegate(PurchaseOptions o, int i)
				{
					o.Data["clubhouse.font"] = i.ToString();
				}),
				new PropertyPurchaseOption("Цвет названия", "", array2, new long[array2.Length], delegate(PurchaseOptions o, int i)
				{
					o.Data["clubhouse.colour"] = i.ToString();
				}),
				new PropertyPurchaseOption("Эмблема клуба", "Эмблема команды недоступна: нужна команда Online", array3, array4, delegate(PurchaseOptions o, int i)
				{
					o.Data["clubhouse.emblem"] = i.ToString();
				}),
				new PropertyPurchaseOption("Показывать название", "", new string[2] { "Да", "Нет" }, new long[2], delegate(PurchaseOptions o, int i)
				{
					o.Data["clubhouse.hidename"] = i.ToString();
				}),
				new PropertyPurchaseOption("Своё название клуба", "Ввод после покупки", new string[2] { "Franklin's MC", "Задать" }, new long[2] { 0L, 50000L }, delegate(PurchaseOptions o, int i)
				{
					if (i == 1)
					{
						o.Data["clubhouse.namepending"] = "1";
					}
					else
					{
						o.Data.Remove("clubhouse.namepending");
					}
				}),
				new PropertyPurchaseOption("Шкафчик для оружия", "", new string[2] { "Нет", "Да" }, new long[2] { 0L, 320000L }, delegate(PurchaseOptions o, int i)
				{
					if (i == 1)
					{
						o.Data["clubhouse.gunlocker"] = "1";
					}
					else
					{
						o.Data.Remove("clubhouse.gunlocker");
					}
				}),
				new PropertyPurchaseOption("Мастерская мотоциклов", "Тюнинг своих мотоциклов и мотоциклы клиентов", new string[2] { "Нет", "Да" }, new long[2] { 0L, 530000L }, delegate(PurchaseOptions o, int i)
				{
					if (i == 1)
					{
						o.Data["clubhouse.bikeshop"] = "1";
					}
					else
					{
						o.Data.Remove("clubhouse.bikeshop");
					}
				})
			};
			return options;
		}
	}

	private static string T(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static string[] Labels(string prefix, int from, int max, string fallback, int fallbackCount)
	{
		List<string> list = new List<string>();
		for (int i = from; i < max; i++)
		{
			string text = Game.GetLocalizedString(prefix + i);
			if (string.IsNullOrEmpty(text) || text == "NULL")
			{
				if (i - from >= fallbackCount)
				{
					break;
				}
				text = fallback + " " + (i - from + 1);
			}
			list.Add(text);
		}
		return list.ToArray();
	}

	private static long[] Free(long[] prices)
	{
		long[] array = (long[])prices.Clone();
		array[0] = 0L;
		return array;
	}

	private static long[] Flat(int n, long price)
	{
		long[] array = new long[n];
		for (int i = 1; i < n; i++)
		{
			array[i] = price;
		}
		return array;
	}

	private static int Choice(PurchaseOptions o, string key)
	{
		string value;
		int result;
		return (o.Data.TryGetValue(key, out value) && int.TryParse(value, out result)) ? result : 0;
	}

	internal static long OptionsPrice(PurchaseOptions o)
	{
		long num = 0L;
		int num2 = Choice(o, "clubhouse.walls");
		int num3 = Choice(o, "clubhouse.hanging");
		int num4 = Choice(o, "clubhouse.mural");
		int num5 = Choice(o, "clubhouse.emblem");
		int furniture = Choice(o, "clubhouse.furniture");
		if (furniture > 0 && furniture < FurniturePrices.Length)
		{
			num += FurniturePrices[furniture];
		}
		if (num2 > 0 && num2 < WallPrices.Length)
		{
			num += WallPrices[num2];
		}
		if (num3 > 0 && num3 < HangingPrices.Length)
		{
			num += HangingPrices[num3];
		}
		if (num4 > 0 && num4 < MuralPrices.Length)
		{
			num += MuralPrices[num4];
		}
		if (num5 > 0 && num5 <= EmblemPrices.Length)
		{
			num += EmblemPrices[num5 - 1];
		}
		if (Choice(o, "clubhouse.font") > 0)
		{
			num += 50000;
		}
		if (o.Data.ContainsKey("clubhouse.namepending"))
		{
			num += 50000;
		}
		if (o.Data.ContainsKey("clubhouse.gunlocker"))
		{
			num += 320000;
		}
		if (o.Data.ContainsKey("clubhouse.bikeshop"))
		{
			num += 530000;
		}
		return num;
	}

	internal static PropertyOffer Offer(int location)
	{
		if (location < 0 || location >= Addresses.Length)
		{
			throw new ArgumentOutOfRangeException("location");
		}
		Address address = Addresses[location];
		PropertyOffer propertyOffer = new PropertyOffer();
		propertyOffer.Id = "mc_clubhouse_" + location.ToString(CultureInfo.InvariantCulture);
		propertyOffer.Category = "mc_clubhouse";
		propertyOffer.Location = location;
		propertyOffer.Name = address.Area;
		propertyOffer.BasePrice = address.Price;
		return propertyOffer;
	}
}
