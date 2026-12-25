using System;
using System.Globalization;
using GTA.Math;

namespace GssiLife;

internal static class HangarCatalog
{
	internal sealed class Site
	{
		public readonly string Name;

		public readonly long Price;

		public readonly Vector3 Entrance;

		public readonly Vector3 Outside;

		public readonly float OutsideHeading;

		public Site(string n, long p, Vector3 e, Vector3 o, float h)
		{
			Name = n;
			Price = p;
			Entrance = e;
			Outside = o;
			OutsideHeading = h;
		}
	}

	internal const string Category = "hangar";

	internal const int Capacity = 50;

	internal const int CratePrice = 30000;

	internal const string InteriorIpl = "sm_smugdlc_interior_placement_interior_0_smugdlc_int_01_milo_";

	internal const float ChairPlayerHeading = 175f;

	internal const long WorkshopPrice = 1150000L;

	internal const long RoosterPrice = 25000L;

	internal const int RoosterMs = 2880000;

	internal static readonly Vector3 Probe = new Vector3(-1267f, -3013.135f, -49.5f);

	internal static readonly Vector3 InteriorDoor = new Vector3(-1266.63f, -2965.281f, -49.5f);

	internal static readonly Vector3 DeskMarker = new Vector3(-1240.082f, -3001.823f, -44.3f);

	internal static readonly Vector3 ChairPos = new Vector3(-1239.825f, -3001.835f, -43.8f);

	internal static readonly string[] CargoNames = new string[8] { "Наркотики", "Химикаты", "Медикаменты", "Материалы животных", "Антиквариат", "Драгоценности", "Табак и алкоголь", "Подделки" };

	internal static readonly string[] CrateModels = new string[8] { "sm_prop_smug_crate_l_narc", "sm_prop_smug_crate_l_hazard", "sm_prop_smug_crate_l_medical", "sm_prop_smug_crate_l_bones", "sm_prop_smug_crate_l_antiques", "sm_prop_smug_crate_l_jewellery", "sm_prop_smug_crate_l_tobacco", "sm_prop_smug_crate_l_fake" };

	internal static readonly long[] StylePrices = new long[9] { 0L, 100000L, 133500L, 167000L, 200500L, 234000L, 267500L, 301000L, 320000L };

	internal static readonly long[] LightingPrices = new long[4] { 0L, 60000L, 80000L, 95000L };

	internal static readonly long[] FloorPrices = new long[9] { 0L, 95000L, 110000L, 125000L, 140000L, 155000L, 170000L, 185000L, 200000L };

	internal static readonly long[] OfficePrices = new long[3] { 0L, 195000L, 280000L };

	internal static readonly long[] QuartersPrices = new long[3] { 0L, 235000L, 375000L };

	internal static readonly PropertyPurchaseOption[] PurchaseOptionsList = new PropertyPurchaseOption[6]
	{
		new PropertyPurchaseOption("Стиль", "Цвет стен ангара", Numbered("Стиль", 9), StylePrices, delegate(PurchaseOptions o, int i)
		{
			o.InteriorStyle = i;
		}),
		new PropertyPurchaseOption("Освещение", "4 варианта", Numbered("Свет", 4), LightingPrices, delegate(PurchaseOptions o, int i)
		{
			o.Decor = (o.Decor & -4) | i;
		}),
		new PropertyPurchaseOption("Рисунок на полу", "9 вариантов", Numbered("Рисунок", 9), FloorPrices, delegate(PurchaseOptions o, int i)
		{
			o.Decor = (o.Decor & 3) | (i << 2);
		}),
		new PropertyPurchaseOption("Офис", "Кабинет с компьютером", new string[3] { "Стандарт", "Традиционный", "Современный" }, OfficePrices, delegate(PurchaseOptions o, int i)
		{
			o.GarageLevel = (o.GarageLevel & -4) | i;
		}),
		new PropertyPurchaseOption("Жилые комнаты", "Спальня", new string[3] { "Нет", "Традиционные", "Современные" }, QuartersPrices, delegate(PurchaseOptions o, int i)
		{
			o.GarageLevel = (o.GarageLevel & 3) | (i << 2);
			o.PersonalQuarters = i > 0;
		}),
		new PropertyPurchaseOption("Мастерская самолётов", "", new string[2] { "Нет", "Да" }, new long[2] { 0L, 1150000L }, delegate(PurchaseOptions o, int i)
		{
			o.EquipmentLevel = i;
		})
	};

	internal static readonly Site[] Sites = new Site[5]
	{
		new Site("LSIA Hangar A17", 1200000L, new Vector3(-1146.24f, -3409.77f, 13f), new Vector3(-1153.115f, -3412.288f, 12.9f), 150f),
		new Site("LSIA Hangar 1", 1525000L, new Vector3(-1418f, -3252f, 13f), new Vector3(-1396.44f, -3268.324f, 12.94f), 150f),
		new Site("Fort Zancudo Hangar 3497", 2085000L, new Vector3(-2472f, 3266f, 31.5f), new Vector3(-2468.65f, 3277.56f, 31.83f), -30f),
		new Site("Fort Zancudo Hangar 3499", 2650000L, new Vector3(-2021f, 3158f, 31.5f), new Vector3(-2020.225f, 3159.32f, 31.81f), -30f),
		new Site("Fort Zancudo Hangar A2", 3250000L, new Vector3(-1923f, 3129f, 31.5f), new Vector3(-1919.98f, 3135.64f, 31.81f), -30f)
	};

	internal static readonly Vector3[] CrateSlots = new Vector3[50]
	{
		new Vector3(-1240.37f, -3017.98f, -49.49f),
		new Vector3(-1237.79f, -3017.98f, -49.49f),
		new Vector3(-1240.37f, -3017.98f, -47.27f),
		new Vector3(-1237.79f, -3017.98f, -47.27f),
		new Vector3(-1242.96f, -3012.01f, -49.49f),
		new Vector3(-1242.96f, -3009.45f, -49.49f),
		new Vector3(-1242.96f, -3006.9f, -49.49f),
		new Vector3(-1242.96f, -3012.01f, -47.27f),
		new Vector3(-1242.96f, -3009.45f, -47.27f),
		new Vector3(-1242.96f, -3006.9f, -47.27f),
		new Vector3(-1236.85f, -3012.01f, -49.49f),
		new Vector3(-1236.85f, -3009.45f, -49.49f),
		new Vector3(-1236.85f, -3006.9f, -49.49f),
		new Vector3(-1236.85f, -3012.01f, -47.27f),
		new Vector3(-1236.85f, -3009.45f, -47.27f),
		new Vector3(-1236.85f, -3006.9f, -47.27f),
		new Vector3(-1239.62f, -3000.96f, -49.49f),
		new Vector3(-1237.06f, -3000.96f, -49.49f),
		new Vector3(-1234.47f, -3000.96f, -49.49f),
		new Vector3(-1239.62f, -3000.96f, -47.27f),
		new Vector3(-1237.06f, -3000.96f, -47.27f),
		new Vector3(-1234.47f, -3000.96f, -47.27f),
		new Vector3(-1239.57f, -2998.09f, -49.49f),
		new Vector3(-1237f, -2998.09f, -49.49f),
		new Vector3(-1239.57f, -2998.09f, -47.27f),
		new Vector3(-1237f, -2998.09f, -47.27f),
		new Vector3(-1229.68f, -3016f, -49.49f),
		new Vector3(-1229.68f, -3013.45f, -49.49f),
		new Vector3(-1229.68f, -3016f, -47.27f),
		new Vector3(-1229.68f, -3013.45f, -47.27f),
		new Vector3(-1230.33f, -3007.78f, -49.49f),
		new Vector3(-1230.33f, -3005.2f, -49.49f),
		new Vector3(-1230.33f, -3007.78f, -47.27f),
		new Vector3(-1230.33f, -3005.2f, -47.27f),
		new Vector3(-1230.39f, -2997.92f, -49.49f),
		new Vector3(-1230.39f, -2995.37f, -49.49f),
		new Vector3(-1230.39f, -2997.92f, -47.27f),
		new Vector3(-1230.39f, -2995.37f, -47.27f),
		new Vector3(-1224.86f, -3016.58f, -49.49f),
		new Vector3(-1224.86f, -3014.03f, -49.49f),
		new Vector3(-1224.86f, -3016.58f, -47.27f),
		new Vector3(-1224.86f, -3014.03f, -47.27f),
		new Vector3(-1222.12f, -3016.58f, -49.49f),
		new Vector3(-1222.12f, -3014.03f, -49.49f),
		new Vector3(-1222.12f, -3016.58f, -47.27f),
		new Vector3(-1222.12f, -3014.03f, -47.27f),
		new Vector3(-1222.12f, -2997.92f, -49.49f),
		new Vector3(-1222.12f, -2995.37f, -49.49f),
		new Vector3(-1222.12f, -2997.92f, -47.27f),
		new Vector3(-1222.12f, -2995.37f, -47.27f)
	};

	internal static readonly float[] CrateRot = new float[50]
	{
		168f, 175f, 176f, 194f, -85f, -78f, -95f, -106f, -94f, -86f,
		-102f, -75f, -98f, -107f, -86f, -75f, 8f, 3f, -8f, 11f,
		8f, -13f, -183f, -187f, -165f, -172f, -82f, -93f, -105f, -83f,
		-87f, -95f, -80f, -85f, -99f, -95f, -77f, -86f, -90f, -101f,
		-97f, -102f, 80f, 90f, 106f, 94f, -93f, -99f, -85f, -95f
	};

	internal static readonly Vector3[] AirDrops = new Vector3[107]
	{
		new Vector3(142.9343f, 6914.887f, 19.29789f),
		new Vector3(291.3384f, 6499.594f, 28.78313f),
		new Vector3(757.7981f, 6452.818f, 30.86196f),
		new Vector3(2256.923f, 5614.318f, 53.31849f),
		new Vector3(2379.987f, 5053.654f, 45.44461f),
		new Vector3(2072.918f, 5084.007f, 42.33178f),
		new Vector3(1730.037f, 4860.375f, 39.50177f),
		new Vector3(1377.788f, 4358.424f, 42.43552f),
		new Vector3(890.6893f, 3579.15f, 32.36761f),
		new Vector3(869.2792f, 2863.958f, 56.00978f),
		new Vector3(527.7366f, 3092.536f, 39.46517f),
		new Vector3(392.4561f, 2973.885f, 40.018f),
		new Vector3(212.2625f, 3030.897f, 41.46631f),
		new Vector3(217.7538f, 2460.63f, 55.17255f),
		new Vector3(180.3113f, 2249.292f, 89.51086f),
		new Vector3(-258.0314f, 1026.052f, 233.1569f),
		new Vector3(-815.6135f, 863.9863f, 202.044f),
		new Vector3(-1560.356f, 846.2502f, 182.2905f),
		new Vector3(-522.7313f, 211.7888f, 93.40929f),
		new Vector3(-253.5001f, -187.6828f, 77.33955f),
		new Vector3(39.57681f, -387.5955f, 72.94682f),
		new Vector3(-162.263f, -1072.698f, 41.13926f),
		new Vector3(-448.5564f, -1589.815f, -0.7476568f),
		new Vector3(-203.1636f, -1810.336f, -0.1749601f),
		new Vector3(527.9789f, -2395.045f, 4.866005f),
		new Vector3(673.2985f, -1735.707f, 8.156456f),
		new Vector3(585.2514f, -1032.77f, 8.873472f),
		new Vector3(763.2703f, -285.6783f, 58.89305f),
		new Vector3(393.7914f, 808.2f, 188.6591f),
		new Vector3(-2547.925f, 3882.809f, 2.265001f),
		new Vector3(-2206.595f, 5109.48f, 10.2239f),
		new Vector3(-1808.578f, 5500.877f, 9.868484f),
		new Vector3(-1274.257f, 5357.082f, 2.61005f),
		new Vector3(-894.6169f, 6039.076f, 41.42483f),
		new Vector3(-641.7639f, 6300.4f, 2.548452f),
		new Vector3(101.7068f, 6720.847f, 40.32216f),
		new Vector3(85.64242f, 7019.84f, 10.33254f),
		new Vector3(91.11735f, 7119.979f, 25.57077f),
		new Vector3(-118.0909f, 7274.998f, 15.71198f),
		new Vector3(212.161f, 7401.202f, 15.63491f),
		new Vector3(1601.31f, 6624.853f, 14.7691f),
		new Vector3(3457.082f, 5869.54f, 0.5336733f),
		new Vector3(3629.815f, 5676.708f, 7.189864f),
		new Vector3(3257.696f, 5181.274f, 18.71513f),
		new Vector3(3670.324f, 4957.411f, 15.70396f),
		new Vector3(4122.448f, 4503.318f, 16.15442f),
		new Vector3(3929.639f, 4391.797f, 15.64299f),
		new Vector3(3811.919f, 4463.106f, 3.14999f),
		new Vector3(4061.834f, 4220.689f, 9.964996f),
		new Vector3(3938.668f, 4030.557f, 3.773781f),
		new Vector3(3941.106f, 3704.395f, 20.78075f),
		new Vector3(3708.714f, 3096.141f, 9.729301f),
		new Vector3(3477.062f, 2796.258f, 11.38898f),
		new Vector3(3458.979f, 2585.261f, 15.70652f),
		new Vector3(3285.49f, 2200.374f, 1.187321f),
		new Vector3(3135.44f, 2005.745f, 9.799809f),
		new Vector3(2977.936f, 1859.366f, 12.29116f),
		new Vector3(3107.809f, 1156.429f, 17.08418f),
		new Vector3(2995.529f, 868.1177f, 10.58837f),
		new Vector3(2935.602f, 708.0146f, 0.8921661f),
		new Vector3(3107.87f, 624.568f, 10.37827f),
		new Vector3(2924.56f, 378.6835f, 1.738621f),
		new Vector3(3258.943f, -143.0432f, 15.82851f),
		new Vector3(2829.321f, -628.1918f, 0.9898243f),
		new Vector3(2851.669f, -1335.525f, 13.45509f),
		new Vector3(2824.25f, -1483.526f, 11.20686f),
		new Vector3(2617.836f, -1676.538f, 19.4633f),
		new Vector3(2450.235f, -1953.551f, 60.66158f),
		new Vector3(2316.828f, -2124.865f, 1.076571f),
		new Vector3(1807.449f, -2708.403f, 1.074924f),
		new Vector3(1417.394f, -2750.26f, 2.793983f),
		new Vector3(1169.412f, -2674.187f, 3.598064f),
		new Vector3(968.1642f, -2626.891f, 4.435923f),
		new Vector3(1287.15f, -3069.081f, 4.906601f),
		new Vector3(1288.359f, -3331.024f, 4.903426f),
		new Vector3(508.2104f, -3366.036f, 5.069911f),
		new Vector3(117.208f, -3333.155f, 5.016824f),
		new Vector3(-759.6255f, -3243.744f, 13.14648f),
		new Vector3(-1044.988f, -3501.196f, 13.14841f),
		new Vector3(-1320.263f, -3200.409f, 13.1467f),
		new Vector3(-1454.023f, -2929.56f, 13.31358f),
		new Vector3(-1507.422f, -2584.384f, 13.75464f),
		new Vector3(-1370.566f, -2191.398f, 13.93104f),
		new Vector3(-1241.077f, -1856.326f, 0.6324749f),
		new Vector3(-1469.659f, -1481.27f, 1.152094f),
		new Vector3(-1532.163f, -1264.186f, 1.099478f),
		new Vector3(-1785.938f, -999.5118f, 1.474227f),
		new Vector3(-1928.561f, -771.367f, 1.793015f),
		new Vector3(-1702.465f, -201.0395f, 55.70387f),
		new Vector3(-1550.158f, -266.4189f, 47.26624f),
		new Vector3(-1054.454f, -681.3167f, 21.69321f),
		new Vector3(-930.5082f, -725.9016f, 18.91875f),
		new Vector3(-1091.46f, -974.295f, 2.95294f),
		new Vector3(-1526.987f, -990.1545f, 12.01739f),
		new Vector3(-1819.574f, -1249.881f, 12.01735f),
		new Vector3(-2109.117f, -1013.269f, 7.970045f),
		new Vector3(-2178.404f, -413.3558f, 12.19503f),
		new Vector3(-2224.494f, 191.7505f, 193.6117f),
		new Vector3(-2644.671f, 1444.412f, 128.0838f),
		new Vector3(-2823.629f, 1424.163f, 99.8154f),
		new Vector3(-2307.263f, 2481.316f, 2.257484f),
		new Vector3(-2422.007f, 2527.542f, 1.727083f),
		new Vector3(-2704.059f, 2654.977f, 1.203823f),
		new Vector3(-2762.171f, 2715.103f, 1.216527f),
		new Vector3(-2900.167f, 3095.061f, 1.596127f),
		new Vector3(-3099.238f, 1744.895f, 34.21094f),
		new Vector3(-3245.414f, 1302.68f, 2.242867f)
	};

	internal static int Group(int type)
	{
		return (type >= 3) ? ((type < 6) ? 1 : 2) : 0;
	}

	private static string[] Numbered(string name, int count)
	{
		string[] array = new string[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = name + " " + (i + 1);
		}
		return array;
	}

	internal static long LightingPrice(int style, int variant)
	{
		if (variant <= 0)
		{
			return 0L;
		}
		if (style < 6)
		{
			return 50000L;
		}
		return LightingPrices[Math.Min(3, variant)];
	}

	internal static long OptionsPrice(PurchaseOptions o)
	{
		long num = StylePrices[Math.Max(0, Math.Min(8, o.InteriorStyle))];
		num += LightingPrice(o.InteriorStyle, o.Decor & 3) + FloorPrices[Math.Min(8, o.Decor >> 2)];
		num += OfficePrices[Math.Min(2, o.GarageLevel & 3)] + QuartersPrices[Math.Min(2, o.GarageLevel >> 2)];
		if (o.EquipmentLevel > 0)
		{
			num += 1150000;
		}
		return num;
	}

	internal static PropertyOffer Offer(int location)
	{
		if (location < 0 || location >= Sites.Length)
		{
			throw new ArgumentOutOfRangeException("location");
		}
		PropertyOffer propertyOffer = new PropertyOffer();
		propertyOffer.Id = "hangar_" + location.ToString(CultureInfo.InvariantCulture);
		propertyOffer.Category = "hangar";
		propertyOffer.Name = Sites[location].Name;
		propertyOffer.Location = location;
		propertyOffer.BasePrice = Sites[location].Price;
		return propertyOffer;
	}
}
