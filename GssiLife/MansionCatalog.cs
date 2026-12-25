using System;
using System.Globalization;
using GTA.Math;

namespace GssiLife;

internal static class MansionCatalog
{
	internal sealed class Site
	{
		public string Name;

		public string Area;

		public long Price;

		public Vector3 Probe;

		public Vector3 Sign;

		public Vector3 Wardrobe;

		public Vector3 Garage;

		public Vector3 Bed;

		public Vector3 Podium;

		public Vector3 Workshop;

		public Vector3 Helipad;

		public Vector3 Gym;

		public Vector3 Armory;

		public Vector3 Vault;

		public Vector3 Bar;

		public float GarageHeading;

		public Vector3[] Elevator;

		public Vector3[] Panels;

		public string[] Ipls;

		public string[] StoryIpls;

		public int[] GateHashes;

		public Vector3[] Gates;
	}

	internal const string Category = "mansion";

	internal const long ArmoryPrice = 720000L;

	internal const long ArcadePrice = 950000L;

	internal const long PodiumPrice = 650000L;

	internal const long WorkshopPrice = 880000L;

	internal const long SecurityTeamPrice = 1750000L;

	internal static readonly string[] Themes = new string[3] { "Los Santos Loft", "San Andreas Coastal", "Vinewood Regency" };

	internal static readonly long[] ThemePrices = new long[3] { 0L, 497500L, 612500L };

	internal static readonly string[] ThemeSets = new string[3] { "set_style_loft", "set_style_cali", "set_style_holly" };

	internal static readonly string[] StyleTintSets = new string[3] { "SET_STYLE_LOFT_TINT", "SET_STYLE_CALI_TINT", "SET_STYLE_REG_TINT" };

	internal static readonly string[] ShelvingSets = new string[3] { "SET_LOFT_SHELVING_PLANTER", "SET_SHELVING_PLANTER", "SET_REG_SHELVING_PLANTER" };

	internal static readonly string[] TrophySets = new string[3] { "SET_LOFT_TROPHY_PLANTER", "SET_TROPHY_PLANTER", "SET_REG_TROPHY_PLANTER" };

	internal static readonly string[] ArcadeBlockers = new string[3] { "SET_LOFT_ARCADE_BLOCKER", "SET_ARCADE_BLOCKER", "SET_REG_ARCADE_BLOCKER" };

	internal static readonly string[] PodiumBlockers = new string[3] { "SET_LOFT_PODIUM_BLOCKER", "SET_PODIUM_BLOCKER", "SET_REG_PODIUM_BLOCKER" };

	internal static readonly string[] ElevSets = new string[4] { "SET_ELEV_CALI", "SET_ELEV_HOLLY", "SET_ELEV_LOFT", "SET_ELEV_STD" };

	internal static readonly string[] AlwaysOff = new string[9] { "SET_ART_PROXY", "SET_ART_PROXY002", "SET_ART_PROXY003", "SET_PET_DOG", "SET_PET_CAT", "SET_XMAS", "SET_LUNAR", "SET_HALLOWEEN", "SET_BIRTHDAY" };

	internal static readonly long[] ThemeRenovationPrices = new long[3] { 399500L, 497500L, 612500L };

	internal static readonly long[] TintRenovationPrices = new long[4] { 100000L, 100000L, 100000L, 100000L };

	internal static readonly long[] PatternRenovationPrices = new long[6] { 245000L, 245000L, 245000L, 245000L, 245000L, 245000L };

	internal static readonly int[] OnlineSlot = new int[3] { 0, 2, 1 };

	internal static readonly int[] SiteOfSlot = new int[3] { 0, 2, 1 };

	internal static readonly string[] NameLabels = new string[3] { "MP_TH_WN", "MP_MD_WN", "MP_AJ_WN" };

	internal static readonly string[] AreaLabels = new string[3] { "MP_TH_WL", "MP_MD_WL", "MP_AJ_WL" };

	internal static readonly string[] DescLabels = new string[3] { "MP_MANS_1S", "MP_MANS_3S", "MP_MANS_2S" };

	internal static readonly string[] Pictures = new string[3] { "MANSION0", "MANSION2", "MANSION1" };

	internal static readonly string[] ResultPrefix = new string[3] { "MP_TH", "MP_MD", "MP_AJ" };

	internal static readonly string[] Tints = new string[4] { "Cream", "Mint", "Lavender", "Salmon" };

	internal static readonly long[] TintPrices = new long[4] { 0L, 100000L, 100000L, 100000L };

	internal static readonly string[] Patterns = new string[6] { "Palms", "Floral", "Lipstick", "Tiles", "Zebras", "Pebbles" };

	internal static readonly long[] PatternPrices = new long[6] { 0L, 245000L, 245000L, 245000L, 245000L, 245000L };

	internal static readonly string[] PatternSets = new string[6] { "set_wallpaper_coastal", "set_wallpaper_deco", "set_wallpaper_popart", "set_wallpaper_rustic", "set_wallpaper_safari", "set_wallpaper_subtle" };

	internal static readonly string[] Personas = new string[3] { "Angel", "Haviland", "OG" };

	internal static readonly PropertyPurchaseOption[] PurchaseOptionsList;

	internal static readonly string[] PersonaVoices;

	internal static readonly string[] LuxuryCars;

	internal static readonly string[] LuxuryNames;

	internal static readonly Site[] Sites;

	internal static readonly string[] FloorNames;

	private static PropertyPurchaseOption AddOn(string name, long price, int bit)
	{
		return new PropertyPurchaseOption(name, "", new string[2] { "Нет", "Да" }, new long[2] { 0L, price }, delegate(PurchaseOptions o, int i)
		{
			o.GarageLevel = ((i == 1) ? (o.GarageLevel | bit) : (o.GarageLevel & ~bit));
		});
	}

	private static Vector3 V(float x, float y, float z)
	{
		return new Vector3(x, y, z);
	}

	internal static long OptionsPrice(PurchaseOptions o)
	{
		long num = ThemePrices[Math.Max(0, Math.Min(2, o.InteriorStyle))] + TintPrices[o.Decor & 3] + PatternPrices[Math.Min(5, o.Decor >> 2)];
		if (((uint)o.GarageLevel & (true ? 1u : 0u)) != 0)
		{
			num += 720000;
		}
		if (((uint)o.GarageLevel & 2u) != 0)
		{
			num += 950000;
		}
		if (((uint)o.GarageLevel & 4u) != 0)
		{
			num += 650000;
		}
		if (((uint)o.GarageLevel & 8u) != 0)
		{
			num += 880000;
		}
		return num;
	}

	internal static long RenovationPrice(BusinessState cur, PurchaseOptions next)
	{
		long sum = 0L;
		int style = Math.Max(0, Math.Min(2, next.InteriorStyle));
		if (style != Math.Max(0, Math.Min(2, cur.InteriorStyle)))
		{
			sum += ThemeRenovationPrices[style];
		}
		if ((next.Decor & 3) != (cur.Decor & 3))
		{
			sum += TintRenovationPrices[next.Decor & 3];
		}
		int pat = Math.Min(5, next.Decor >> 2);
		if (pat != Math.Min(5, cur.Decor >> 2))
		{
			sum += PatternRenovationPrices[pat];
		}
		int added = next.GarageLevel & ~cur.GarageLevel;
		if ((added & 1) != 0)
		{
			sum += 720000L;
		}
		if ((added & 2) != 0)
		{
			sum += 950000L;
		}
		if ((added & 4) != 0)
		{
			sum += 650000L;
		}
		if ((added & 8) != 0)
		{
			sum += 880000L;
		}
		return sum;
	}

	internal static PropertyOffer Offer(int location)
	{
		if (location < 0 || location >= Sites.Length)
		{
			throw new ArgumentOutOfRangeException("location");
		}
		PropertyOffer propertyOffer = new PropertyOffer();
		propertyOffer.Id = "mansion_" + location.ToString(CultureInfo.InvariantCulture);
		propertyOffer.Category = "mansion";
		propertyOffer.Name = Sites[location].Name;
		propertyOffer.Location = location;
		propertyOffer.BasePrice = Sites[location].Price;

		propertyOffer.Exclusive = true;
		return propertyOffer;
	}

	static MansionCatalog()
	{
		PropertyPurchaseOption[] array = new PropertyPurchaseOption[8]
		{
			new PropertyPurchaseOption("Оформление", "Три стиля Прикс Люкс", Themes, ThemePrices, delegate(PurchaseOptions o, int i)
			{
				o.InteriorStyle = i;
			}),
			new PropertyPurchaseOption("Цвет", "", Tints, TintPrices, delegate(PurchaseOptions o, int i)
			{
				o.Decor = (o.Decor & -4) | i;
			}),
			new PropertyPurchaseOption("Узор", "", Patterns, PatternPrices, delegate(PurchaseOptions o, int i)
			{
				o.Decor = (o.Decor & 3) | (i << 2);
			}),
			AddOn("Оружейная", 720000L, 1),
			AddOn("Аркада", 950000L, 2),
			AddOn("Подиум для машины", 650000L, 4),
			AddOn("Мастерская", 880000L, 8),
			null
		};
		string[] personas = Personas;
		long[] prices = new long[3];
		array[7] = new PropertyPurchaseOption("AI-консьерж", "Бесплатно", personas, prices, delegate(PurchaseOptions o, int i)
		{
			o.Staff = i;
		});
		PurchaseOptionsList = array;
		PersonaVoices = new string[3] { "XM25_AISECRETARY", "XM25_AIBUTLER", "XM25_AIGANG" };
		LuxuryCars = new string[6] { "baller8", "cinquemila", "comet7", "niobe", "shinobi", "viseris" };
		LuxuryNames = new string[6] { "Baller ST-D", "Cinquemila", "Comet S2 Cabrio", "Niobe", "Shinobi", "Viseris" };
		Sites = new Site[3]
		{
			new Site
			{
				Name = "The Tongva Estate",
				Area = "Tongva Hills",
				Price = 11500000L,
				Probe = V(-2586.065f, 1909.995f, 166.3754f),
				Sign = V(-2550.365f, 1912.886f, 169.2083f),
				Wardrobe = V(-2576.583f, 1879.015f, 163.7215f),
				Garage = V(-2588.244f, 1931.075f, 166.6738f),
				GarageHeading = 94.7f,
				Bed = V(-2583.888f, 1873.181f, 163.7854f),
				Podium = V(-2581.093f, 1904.394f, 163.0392f),
				Workshop = V(-2581.73f, 1877.298f, 151.2572f),
				Helipad = V(-2584.302f, 1885.633f, 172.1182f),
				Gym = V(-2606.263f, 1889.754f, 166.4591f),
				Armory = V(-2574.41f, 1900.069f, 155.5184f),
				Vault = V(-2573.305f, 1892.226f, 151.0904f),
				Bar = V(-2596.495f, 1880.443f, 166.3754f),
				Elevator = new Vector3[4]
				{
					V(-2582.827f, 1890.645f, 166.8754f),
					V(-2582.827f, 1890.645f, 162.7214f),
					V(-2587.453f, 1888.958f, 155.5184f),
					V(-2587.453f, 1888.958f, 151.5904f)
				},
				Panels = new Vector3[13]
				{
					V(-2590.893f, 1906.337f, 166.3754f),
					V(-2598.064f, 1906.136f, 166.3754f),
					V(-2578.897f, 1874.188f, 164.2504f),
					V(-2590.691f, 1885.803f, 166.3754f),
					V(-2575.883f, 1887.964f, 166.3754f),
					V(-2584.227f, 1896.569f, 164.7104f),
					V(-2594.018f, 1891.068f, 162.7214f),
					V(-2577.468f, 1911.621f, 162.3214f),
					V(-2583.958f, 1892.952f, 155.5944f),
					V(-2591.025f, 1879.261f, 151.0904f),
					V(-2583.958f, 1892.952f, 151.0934f),
					V(-2592.357f, 1879.22f, 167.8384f),
					V(-2578.28f, 1909.566f, 162.3214f)
				},
				Ipls = new string[14]
				{
					"hei_ch1_09_mansion_generic", "hei_ch1_09_mansion_shared", "m25_2_ch1_09_mansion_interior_a", "m25_2_ch1_09_mansion_interior_b", "m25_2_ch1_09_mansion_interior_c", "hei_ch1_09_mansion_private", "hei_ch1_09_mansion_furniture", "hei_ch1_09_mansion_firepit", "hei_ch1_09_mansion_railings_p", "m25_2_tongva_mansion_gym",
					"m25_2_mansion_props", "hei_ch1_roads_mansion", "hei_ch1_09_mansion_shared_distantlights", "hei_ch1_09_mansion_shared_lodlights"
				},
				StoryIpls = new string[8]
				{
					"hei_ch1_09_mansion_original", "hei_ch1_09_props_original", "hei_ch1_09_mansion_original_lodlights", "hei_ch1_09_mansion_original_distantlights",
					"hei_ch1_09_props_original_lodlights", "hei_ch1_09_props_original_distantlights", "hei_ch1_09_mansion_railings_m", "hei_ch1_roads_original"
				},
				GateHashes = new int[2] { -1249591818, 546378757 },
				Gates = new Vector3[2]
				{
					V(-2556.632f, 1915.706f, 169.0264f),
					V(-2559.125f, 1910.828f, 169.0264f)
				}
			},
			new Site
			{
				Name = "Vinewood Residence",
				Area = "East Vinewood Hills",
				Price = 12200000L,
				Probe = V(539.7012f, 749.0894f, 201.3617f),
				Sign = V(555.7825f, 800.2668f, 201.0036f),
				Wardrobe = V(563.6439f, 728.189f, 198.7078f),
				Garage = V(521.6802f, 761.3641f, 202.0141f),
				GarageHeading = 169f,
				Bed = V(560.4256f, 719.0443f, 198.7076f),
				Podium = V(546.8984f, 747.0242f, 198.0255f),
				Workshop = V(560.8767f, 723.8031f, 186.2435f),
				Helipad = V(554.2413f, 729.463f, 207.1044f),
				Gym = V(533.4902f, 721.1773f, 201.4453f),
				Armory = V(554.8607f, 746.9517f, 190.5047f),
				Vault = V(559.9947f, 740.9209f, 186.0766f),
				Bar = V(546.7255f, 718.5485f, 201.3616f),
				Elevator = new Vector3[4]
				{
					V(552.8018f, 734.4848f, 201.8616f),
					V(552.8018f, 734.4848f, 197.7076f),
					V(549.7995f, 730.5823f, 190.5047f),
					V(549.7995f, 730.5823f, 186.5766f)
				},
				Panels = new Vector3[13]
				{
					V(537.5845f, 743.414f, 201.3616f),
					V(531.6365f, 739.4031f, 201.3616f),
					V(564.9359f, 722.694f, 199.2366f),
					V(548.7552f, 726.1833f, 201.3616f),
					V(560.101f, 735.9412f, 201.3616f),
					V(548.4457f, 738.7371f, 199.6967f),
					V(543.125f, 728.847f, 197.7076f),
					V(546.0895f, 755.068f, 197.3076f),
					V(550.6105f, 735.8275f, 190.5806f),
					V(551.9778f, 720.4805f, 186.0766f),
					V(550.6105f, 735.8275f, 186.0797f),
					V(550.8749f, 719.7327f, 202.8246f),
					V(546.5042f, 752.8977f, 197.3076f)
				},
				Ipls = new string[14]
				{
					"apa_ch2_04_mansion_generic", "m25_2_ch2_04_mansion_interior_a", "m25_2_ch2_04_mansion_interior_b", "m25_2_ch2_04_mansion_interior_c", "apa_ch2_04_mansion_shared", "apa_ch2_04_mansion_private", "apa_ch2_04_mansion_furniture", "apa_ch2_04_mansion_firepit", "apa_ch2_04_mansion_railings_p", "m25_2_east_mansion_gym",
					"m25_2_mansion_props", "hei_ch1_roads_mansion", "apa_ch2_04_mansion_shared_distantlights", "apa_ch2_04_mansion_shared_lodlights"
				},

				StoryIpls = new string[5] { "apa_ch2_04_mansion_original", "apa_ch2_04_props_original", "apa_ch2_04_mansion_railings_m", "m25_1_ch2_04_construction", "hei_ch1_roads_original" },
				GateHashes = new int[2] { -1249591818, 546378757 },
				Gates = new Vector3[2]
				{
					V(537.0177f, 777.0928f, 202.3633f),
					V(540.4052f, 772.7877f, 202.3633f)
				}
			},
			new Site
			{
				Name = "Richman Villa",
				Area = "West Vinewood Hills",
				Price = 12800000L,
				Probe = V(-1666.368f, 478.9271f, 128.2216f),
				Sign = V(-1694.186f, 491.8099f, 128.9693f),
				Wardrobe = V(-1638.324f, 494.5627f, 125.5676f),
				Garage = V(-1686.551f, 472.464f, 128.52f),
				GarageHeading = 196.6f,
				Bed = V(-1630.786f, 488.6189f, 125.6316f),
				Podium = V(-1661.907f, 484.9433f, 124.8854f),
				Workshop = V(-1635.258f, 489.8856f, 113.1034f),
				Helipad = V(-1642.888f, 485.6568f, 133.9644f),
				Gym = V(-1642.409f, 463.3177f, 128.3053f),
				Armory = V(-1659.047f, 492.3728f, 117.3646f),
				Vault = V(-1651.598f, 495.0645f, 112.9366f),
				Bar = V(-1635.304f, 474.7893f, 128.2216f),
				Elevator = new Vector3[4]
				{
					V(-1648.095f, 486.0706f, 128.7216f),
					V(-1648.095f, 486.0706f, 124.5676f),
					V(-1645.494f, 481.89f, 117.3646f),
					V(-1645.494f, 481.89f, 113.4366f)
				},
				Panels = new Vector3[13]
				{
					V(-1661.796f, 474.9537f, 128.2216f),
					V(-1660.127f, 467.9766f, 128.2216f),
					V(-1632.797f, 493.2965f, 126.0966f),
					V(-1641.741f, 479.3687f, 128.2216f),
					V(-1646.898f, 493.4169f, 128.2216f),
					V(-1653.605f, 483.4835f, 126.5566f),
					V(-1646.211f, 475.031f, 124.5676f),
					V(-1669.725f, 487.007f, 124.1676f),
					V(-1650.121f, 484.4898f, 117.4406f),
					V(-1635.27f, 480.3856f, 112.9366f),
					V(-1650.121f, 484.4898f, 112.9396f),
					V(-1634.957f, 479.0904f, 129.6846f),
					V(-1667.547f, 486.6339f, 124.1676f)
				},
				Ipls = new string[15]
				{
					"hei_ch1_06e_mansion_generic", "hei_ch1_06e_mansion_shared", "hei_ch1_06f_mansion_shared", "m25_2_ch1_06e_mansion_interior_a", "m25_2_ch1_06e_mansion_interior_b", "m25_2_ch1_06e_mansion_interior_c", "hei_ch1_06e_mansion_private", "hei_ch1_06e_mansion_furniture", "hei_ch1_06e_mansion_firepit", "hei_ch1_06e_mansion_railings_p",
					"m25_2_mansion_gym", "m25_2_mansion_props", "hei_ch1_roads_mansion", "hei_ch1_06e_mansion_shared_distantlights", "hei_ch1_06e_mansion_shared_lodlights"
				},
				StoryIpls = new string[5] { "hei_ch1_06e_mansion_original", "hei_ch1_06f_mansion_Original", "hei_ch1_06e_props_original", "hei_ch1_06e_mansion_railings_m", "hei_ch1_roads_original" },
				GateHashes = new int[2] { -1249591818, 546378757 },
				Gates = new Vector3[2]
				{
					V(-1693.499f, 486.2354f, 129.2232f),
					V(-1688.234f, 487.7502f, 129.2232f)
				}
			}
		};
		FloorNames = new string[4] { "Главный этаж", "Нижний этаж", "Подвал B1", "Подвал B2" };
	}
}
