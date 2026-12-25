using System;
using System.Globalization;
using GTA.Math;

namespace GssiLife;

internal static class NightclubCatalog
{
	internal sealed class Site
	{
		public readonly string Name;

		public readonly string Image;

		public readonly long Price;

		public readonly int Case;

		public readonly Vector3 Entrance;

		public readonly Vector3 Garage;

		public readonly Vector3 CarSpawn;

		public readonly Vector3 Bouncer;

		public readonly float CarHeading;

		public readonly float BouncerHeading;

		public Site(string n, long p, int c, string img, Vector3 e, Vector3 g, Vector3 cs, float ch, Vector3 b, float bh)
		{
			Name = n;
			Price = p;
			Case = c;
			Image = img;
			Entrance = e;
			Garage = g;
			CarSpawn = cs;
			CarHeading = ch;
			Bouncer = b;
			BouncerHeading = bh;
		}
	}

	internal const string Category = "nightclub";

	internal const string InteriorIpl = "ba_int_placement_ba_interior_0_dlc_int_01_ba_milo_";

	internal const float ChairPlayerHeading = 340f;

	internal const long EquipmentPrice = 1425000L;

	internal const long StaffPrice = 475000L;

	internal const long SecurityPrice = 695000L;

	internal const long NamePrice = 33500L;

	internal const long DryIcePrice = 345000L;

	internal const long DjBookPrice = 100000L;

	internal const long DjSwitchPrice = 10000L;

	internal const int SafeCap = 250000;

	internal const int DayMs = 2880000;

	internal static readonly Vector3 Probe = new Vector3(-1604.664f, -3012.583f, -78f);

	internal static readonly Vector3 InteriorDoor = new Vector3(-1569.409f, -3017.231f, -75.3f);

	internal static readonly Vector3 DeskMarker = new Vector3(-1619.619f, -3011.295f, -76.7f);

	internal static readonly Vector3 ChairPos = new Vector3(-1619.764f, -3011.447f, -76.1f);

	internal static readonly Vector3 SafeMarker = new Vector3(-1621.34f, -3008.47f, -76.2f);

	internal static readonly Vector3 SafeSceneOrigin = new Vector3(-1621.9479f, -3008.5564f, -75.1547f);

	internal const float SafeSceneHeading = -142f;

	internal static readonly long[] TechPrices = new long[5] { 0L, 141000L, 184500L, 240500L, 312000L };

	internal static readonly long[] StylePrices = new long[3] { 0L, 225000L, 300000L };

	internal static readonly string[] StyleSets = new string[3] { "Int01_ba_Style01", "Int01_ba_Style02", "Int01_ba_Style03" };

	internal static readonly string[] PodiumSets = new string[3] { "Int01_ba_style01_podium", "Int01_ba_style02_podium", "Int01_ba_style03_podium" };

	internal static readonly string[] LightNames = new string[4] { "Cathedral", "Lightning Storm", "Surge", "Dazzle" };

	internal static readonly long[] LightPrices = new long[4] { 88000L, 140000L, 217500L, 295000L };

	internal static readonly string[] ClubNames = new string[9] { "Omega", "Gefängnis", "Paradise", "Studio Los Santos", "Maisonette Los Santos", "The Palace", "Galaxy", "Technologie", "Tony's Fun House" };

	internal static readonly string[] ClubNameSets = new string[9] { "Int01_ba_clubname_03", "Int01_ba_clubname_05", "Int01_ba_clubname_09", "Int01_ba_clubname_02", "Int01_ba_clubname_06", "Int01_ba_clubname_08", "Int01_ba_clubname_01", "Int01_ba_clubname_04", "Int01_ba_clubname_07" };

	internal static readonly long[] StorageFloorPrices = new long[5] { 0L, 395000L, 809750L, 1245250L, 1702550L };

	internal static readonly long[] GarageFloorPrices = new long[4] { 0L, 140000L, 287000L, 441350L };

	internal static readonly long[] DancerPrices = new long[10] { 0L, 213500L, 213500L, 233500L, 220000L, 220000L, 240000L, 235000L, 235000L, 255000L };

	internal static readonly PropertyPurchaseOption[] PurchaseOptionsList = new PropertyPurchaseOption[7]
	{
		new PropertyPurchaseOption("Стиль клуба", "", new string[3] { "Стиль 1", "Стиль 2", "Стиль 3" }, StylePrices, delegate(PurchaseOptions o, int i)
		{
			o.InteriorStyle = i;
		}),
		new PropertyPurchaseOption("Световая установка", "Обязательна", LightNames, LightPrices, delegate(PurchaseOptions o, int i)
		{
			o.Decor = (o.Decor & -4) | i;
		}),
		new PropertyPurchaseOption("Название клуба", "Omega по умолчанию", ClubNames, ClubNamePrices(), delegate(PurchaseOptions o, int i)
		{
			o.Decor = (o.Decor & -61) | (i << 2);
		}),
		new PropertyPurchaseOption("Этажи склада", "Увеличивают склад товара", new string[5] { "1 этаж", "2 этажа", "3 этажа", "4 этажа", "5 этажей" }, StorageFloorPrices, delegate(PurchaseOptions o, int i)
		{
			o.GarageLevel = (o.GarageLevel & -8) | i;
		}),
		new PropertyPurchaseOption("Этажи гаража", "По 10 машин на этаж", new string[4] { "Нет", "1 этаж", "2 этажа", "3 этажа" }, GarageFloorPrices, delegate(PurchaseOptions o, int i)
		{
			o.GarageLevel = (o.GarageLevel & 7) | (i << 3);
		}),
		new PropertyPurchaseOption("Танцоры", "На подиумах у DJ", new string[10] { "Нет", "Underground: 2 девушки", "Underground: 2 парня", "Underground: пара", "Transgressive: 2 девушки", "Transgressive: 2 парня", "Transgressive: пара", "Grandeur: 2 девушки", "Grandeur: 2 парня", "Grandeur: пара" }, DancerPrices, delegate(PurchaseOptions o, int i)
		{
			o.Decor = (o.Decor & 0x3F) | (i << 6);
		}),
		new PropertyPurchaseOption("Сухой лёд", "", new string[2] { "Нет", "Да" }, new long[2] { 0L, 345000L }, delegate(PurchaseOptions o, int i)
		{
			o.PersonalQuarters = i == 1;
		})
	};

	internal static readonly string[] DjNames = new string[4] { "Solomun", "Tale Of Us", "Dixon", "The Black Madonna" };

	internal static readonly string[] GoodsNames = new string[7] { "Cargo and Shipments", "Sporting Goods", "South American Imports", "Pharmaceutical Research", "Organic Produce", "Printing and Copying", "Cash Creation" };

	internal static readonly int[] GoodsValue = new int[7] { 10000, 5000, 27000, 11475, 2025, 1350, 4725 };

	internal static readonly int[] GoodsPerFloor = new int[7] { 10, 20, 2, 4, 16, 12, 8 };

	internal static readonly int[] GoodsMs = new int[7] { 8400000, 4800000, 14400000, 7200000, 2400000, 1800000, 3600000 };

	internal const int ProductionSpeedUp = 20;

	internal static readonly string[] GoodsRu = new string[7] { "груз и поставки", "спорттовары", "южноамериканский импорт", "фармацевтика", "органика", "печать и копирование", "фальшивые деньги" };

	internal static int SourceUnits(int g)
	{
		return Math.Max(1, GoodsPerFloor[g] / 2);
	}

	internal static readonly int[] DailyIncome = new int[21]
	{
		50000, 50000, 45000, 25000, 24000, 23000, 22000, 21000, 20000, 10000,
		9500, 9000, 8500, 8000, 2500, 2200, 2000, 1800, 1600, 1500,
		1500
	};

	internal static readonly Site[] Sites = new Site[10]
	{
		new Site("Elysian Island", 1080000L, 7, "CLUB_ELYSIAN", new Vector3(194.3f, -3276.033f, 4.5f), new Vector3(247.68f, -3315.9f, 5f), new Vector3(235.005f, -3324.4f, 4.5f), 175f, new Vector3(195.3195f, -3277.091f, 6f), 93f),
		new Site("LSIA", 1135000L, 6, "CLUB_LSIA", new Vector3(-659.2f, -2369.3f, 13f), new Vector3(-706.9f, -2448.6f, 13f), new Vector3(-693.5f, -2465.3f, 13f), 153f, new Vector3(-659.63f, -2370.951f, 14f), 51f),
		new Site("Vespucci Canals", 1320000L, 9, "CLUB_VESPUCCI", new Vector3(-1194.9f, -1189.2f, 6.5f), new Vector3(-1173.6f, -1152.9f, 4f), new Vector3(-1169.6f, -1145.9f, 4f), 18f, new Vector3(-1194.242f, -1191.15f, 7f), 100f),
		new Site("Cypress Flats", 1370000L, 4, "CLUB_CYPRESS", new Vector3(871.2f, -2100.5f, 29f), new Vector3(905.7f, -2135.6f, 29f), new Vector3(890.8f, -2088.6f, 29f), 264f, new Vector3(870.59f, -2102.868f, 30f), 78f),
		new Site("Mission Row", 1440000L, 1, "CLUB_MISSIONROW", new Vector3(364.9f, -966.1f, 28f), new Vector3(349.7f, -995.4f, 28f), new Vector3(323.8f, -999.2f, 28.6f), 90f, new Vector3(366.12f, -965.8f, 29f), 14f),
		new Site("La Mesa", 1500000L, 0, "CLUB_LAMESA", new Vector3(766.9f, -1317.4f, 26f), new Vector3(758.009f, -1332.4f, 26f), new Vector3(747.4f, -1342.3f, 25f), 270f, new Vector3(768.5544f, -1317.266f, 27f), -176f),
		new Site("Strawberry", 1525000L, 2, "CLUB_STRAWBERRY", new Vector3(-120.8f, -1258.5f, 28f), new Vector3(-175.2f, -1289.9f, 30f), new Vector3(-163.9f, -1297.5f, 30f), 90f, new Vector3(-120.7f, -1256.7f, 29f), -110f),
		new Site("Del Perro", 1645000L, 5, "CLUB_DELPERRO", new Vector3(-1285.281f, -651.9348f, 25.5f), new Vector3(-1181.11f, -752.158f, 18.2f), new Vector3(-1197.383f, -729.1903f, 20f), 305f, new Vector3(-1287.114f, -652.6f, 26f), -1.4f),
		new Site("Downtown Vinewood", 1670000L, 8, "CLUB_VINEWOOD", new Vector3(375.9f, 219.7f, 102f), new Vector3(372.1f, 253.2f, 102f), new Vector3(384.3f, 226.3f, 102f), 248f, new Vector3(376.24f, 222.35f, 103f), -101f),
		new Site("West Vinewood", 1700000L, 3, "CLUB_WESTVINEWOOD", new Vector3(-15.7f, 216.5f, 105f), new Vector3(-41.5f, 227.9f, 106f), new Vector3(-22.9f, 212.4f, 105f), 257f, new Vector3(-15.4f, 218.09f, 106f), 113f)
	};

	internal static readonly Vector3[] CrowdSpots = new Vector3[124]
	{
		new Vector3(-1599.286f, -3014.479f, -79.00606f),
		new Vector3(-1599.256f, -3012.859f, -79.00606f),
		new Vector3(-1599.485f, -3011.013f, -79.00606f),
		new Vector3(-1599.478f, -3009.316f, -79.00606f),
		new Vector3(-1598.276f, -3010.419f, -79.00606f),
		new Vector3(-1598.178f, -3012.107f, -79.00606f),
		new Vector3(-1597.81f, -3013.999f, -79.00606f),
		new Vector3(-1596.136f, -3014.376f, -79.00606f),
		new Vector3(-1596.532f, -3012.257f, -79.00606f),
		new Vector3(-1597.38f, -3009.078f, -79.00606f),
		new Vector3(-1596.245f, -3010.349f, -79.00606f),
		new Vector3(-1594.98f, -3011.497f, -79.00606f),
		new Vector3(-1594.685f, -3013.496f, -79.00606f),
		new Vector3(-1594.415f, -3009.547f, -79.00606f),
		new Vector3(-1593.241f, -3011.182f, -79.00606f),
		new Vector3(-1593.164f, -3013.143f, -79.00606f),
		new Vector3(-1593.243f, -3014.435f, -79.00606f),
		new Vector3(-1593.338f, -3009.497f, -79.00606f),
		new Vector3(-1597.302f, -3013.429f, -79.00606f),
		new Vector3(-1597.293f, -3011.11f, -79.00606f),
		new Vector3(-1595.858f, -3012.948f, -79.00606f),
		new Vector3(-1594.718f, -3012.382f, -79.00606f),
		new Vector3(-1592.485f, -3011.958f, -79.00606f),
		new Vector3(-1592.1f, -3009.135f, -79.00606f),
		new Vector3(-1594.456f, -3010.849f, -79.00606f),
		new Vector3(-1594.935f, -3014.76f, -79.00606f),
		new Vector3(-1593.958f, -3012.06f, -79.00606f),
		new Vector3(-1592.025f, -3014.925f, -79.00606f),
		new Vector3(-1592.057f, -3013.273f, -79.00606f),
		new Vector3(-1597.023f, -3015.123f, -79.00606f),
		new Vector3(-1596.166f, -3011.476f, -79.00606f),
		new Vector3(-1595.68f, -3009.549f, -79.00606f),
		new Vector3(-1592.181f, -3010.726f, -79.00606f),
		new Vector3(-1598.637f, -3008.974f, -79.00606f),
		new Vector3(-1589.201f, -3013.824f, -79.00606f),
		new Vector3(-1588.086f, -3012.85f, -79.00606f),
		new Vector3(-1589.525f, -3011.373f, -79.00606f),
		new Vector3(-1589.588f, -3009.793f, -79.00606f),
		new Vector3(-1590.238f, -3016.211f, -79.00606f),
		new Vector3(-1612.493f, -3008.006f, -79.00598f),
		new Vector3(-1612.234f, -3007.077f, -79.00598f),
		new Vector3(-1603.387f, -3004.944f, -79.00606f),
		new Vector3(-1601.498f, -3005.343f, -79.00606f),
		new Vector3(-1601.012f, -3006.264f, -79.00606f),
		new Vector3(-1597.325f, -3017.721f, -79.00606f),
		new Vector3(-1598.735f, -3018.321f, -79.00606f),
		new Vector3(-1599.519f, -3017.069f, -79.00606f),
		new Vector3(-1598.335f, -3016.935f, -79.00606f),
		new Vector3(-1600.323f, -3017.858f, -79.00606f),
		new Vector3(-1588.297f, -3017.595f, -79.00606f),
		new Vector3(-1589.377f, -3017.98f, -79.00606f),
		new Vector3(-1586.512f, -3013.608f, -79.00606f),
		new Vector3(-1586.575f, -3014.707f, -79.00606f),
		new Vector3(-1591.812f, -3016.253f, -79.00606f),
		new Vector3(-1597.269f, -3009.916f, -79.00606f),
		new Vector3(-1595.497f, -3010.56f, -79.00606f),
		new Vector3(-1594.243f, -3014.202f, -79.00606f),
		new Vector3(-1592.819f, -3014.009f, -79.00606f),
		new Vector3(-1593.165f, -3012.437f, -79.00606f),
		new Vector3(-1593.301f, -3010.349f, -79.00606f),
		new Vector3(-1597.35f, -3011.214f, -79.00606f),
		new Vector3(-1598.791f, -3013.354f, -79.00606f),
		new Vector3(-1598.803f, -3011.52f, -79.00606f),
		new Vector3(-1599.409f, -3010.063f, -79.00606f),
		new Vector3(-1594.033f, -3010.641f, -79.00606f),
		new Vector3(-1586.844f, -3007.437f, -76.005f),
		new Vector3(-1588.096f, -3007.108f, -76.005f),
		new Vector3(-1587.767f, -3008.194f, -76.005f),
		new Vector3(-1591.617f, -3005.606f, -76.005f),
		new Vector3(-1590.441f, -3005.738f, -76.005f),
		new Vector3(-1590.943f, -3013.203f, -76.005f),
		new Vector3(-1588.974f, -3009.629f, -76.005f),
		new Vector3(-1589.04f, -3010.499f, -76.005f),
		new Vector3(-1589.088f, -3011.289f, -76.005f),
		new Vector3(-1589.014f, -3014.441f, -76.005f),
		new Vector3(-1589.096f, -3015.45f, -76.005f),
		new Vector3(-1598.902f, -3002.512f, -75.80515f),
		new Vector3(-1596.829f, -3002.128f, -75.80515f),
		new Vector3(-1595.684f, -3002.082f, -75.80515f),
		new Vector3(-1594.913f, -3002.999f, -75.80515f),
		new Vector3(-1570.322f, -3010.008f, -74.40612f),
		new Vector3(-1570.246f, -3008.846f, -74.40612f),
		new Vector3(-1577.993f, -3003.408f, -79.006f),
		new Vector3(-1577.993f, -3004.384f, -79.00592f),
		new Vector3(-1576.395f, -3002.714f, -79.006f),
		new Vector3(-1575.477f, -3002.813f, -79.006f),
		new Vector3(-1576.352f, -3008.952f, -79.00592f),
		new Vector3(-1576.787f, -3009.808f, -79.00592f),
		new Vector3(-1578.559f, -3013.081f, -79.00592f),
		new Vector3(-1579.377f, -3013.815f, -79.00592f),
		new Vector3(-1575.995f, -3012.552f, -79.00592f),
		new Vector3(-1584.026f, -3012.306f, -79.00606f),
		new Vector3(-1584.957f, -3012.322f, -79.00606f),
		new Vector3(-1586.489f, -3015.89f, -79.00606f),
		new Vector3(-1586.564f, -3017.121f, -79.00606f),
		new Vector3(-1587.175f, -3005.756f, -79.00606f),
		new Vector3(-1587.464f, -3006.929f, -79.00606f),
		new Vector3(-1580.195f, -3014.741f, -79.00592f),
		new Vector3(-1575.791f, -3014.468f, -79.00592f),
		new Vector3(-1576.229f, -3011.572f, -79.00592f),
		new Vector3(-1610.928f, -3014.574f, -79.00598f),
		new Vector3(-1610.87f, -3015.806f, -79.00598f),
		new Vector3(-1608.783f, -3010.835f, -79.00598f),
		new Vector3(-1568.304f, -3003.584f, -76.20597f),
		new Vector3(-1611.871f, -3011.186f, -79.00598f),
		new Vector3(-1601.101f, -3007.519f, -76.005f),
		new Vector3(-1598.456f, -3007.338f, -76.005f),
		new Vector3(-1599.195f, -3007.438f, -76.005f),
		new Vector3(-1593.753f, -3007.614f, -76.005f),
		new Vector3(-1587.037f, -3013.597f, -76.005f),
		new Vector3(-1590.921f, -3009.216f, -76.005f),
		new Vector3(-1590.932f, -3014.61f, -76.005f),
		new Vector3(-1588.272f, -3018.683f, -76.005f),
		new Vector3(-1590.673f, -3018.393f, -76.005f),
		new Vector3(-1585.887f, -3016.833f, -76.005f),
		new Vector3(-1586.915f, -3009.674f, -76.005f),
		new Vector3(-1600.778f, -3002.237f, -75.80515f),
		new Vector3(-1593.891f, -3001.232f, -75.80515f),
		new Vector3(-1570.153f, -3002.578f, -76.20597f),
		new Vector3(-1612.796f, -3005.434f, -79.00598f),
		new Vector3(-1605.323f, -3017.834f, -78.40482f),
		new Vector3(-1590.468f, -3010.858f, -79.00606f),
		new Vector3(-1594.557f, -3004.772f, -76.005f),
		new Vector3(-1605.868f, -3007.602f, -76.005f)
	};

	internal static readonly float[] CrowdHeadings = new float[124]
	{
		74.99979f, 89.9997f, 99.99955f, 109.9995f, 89.99937f, 94.99931f, 64.99922f, 64.99922f, 84.99911f, 84.99911f,
		94.99898f, 74.99896f, 89.99895f, 4.99889f, 94.99889f, 69.99878f, 69.99878f, 99.99875f, 89.99841f, 89.99841f,
		89.99841f, 84.99833f, 104.9983f, 104.9983f, 74.99818f, 79.99802f, 79.99802f, 74.99796f, 74.99796f, 84.99932f,
		119.999f, 119.999f, 119.999f, 129.9987f, 349.998f, 139.9975f, 104.9997f, 134.9996f, 64.99924f, 0f,
		184.9996f, 199.9994f, 164.9993f, 159.9992f, 59.99892f, 34.99891f, 34.99886f, 34.99886f, 24.99882f, 49.99993f,
		9.999737f, 109.9994f, 84.99927f, 79.9994f, 139.9992f, 89.99896f, 89.99896f, 89.99896f, 89.99896f, 89.99896f,
		89.99896f, 89.99896f, 89.99896f, 89.99896f, 89.99896f, 119.9996f, 219.9995f, 69.99921f, 184.9989f, 149.9988f,
		69.99854f, 104.9985f, 89.99847f, 59.99844f, 84.9984f, 84.9984f, 169.9981f, 179.9978f, 179.9978f, 129.9978f,
		359.9995f, 184.9993f, 189.9993f, 9.998798f, 279.9984f, 94.99823f, 144.998f, 339.9975f, 129.9973f, 339.997f,
		104.9966f, 14.99531f, 359.9953f, 84.99461f, 84.99461f, 199.9944f, 24.99405f, 204.9996f, 119.9995f, 134.9993f,
		219.9994f, 19.99897f, 279.9986f, 139.9997f, 74.99944f, 204.9998f, 189.9997f, 194.9995f, 169.9995f, 294.9988f,
		119.9984f, 79.99821f, 24.99807f, 339.998f, 309.9998f, 249.9992f, 279.9997f, 109.9995f, 184.9996f, 239.9995f,
		309.9991f, 94.99987f, 139.9995f, 319.9996f
	};

	private static long[] ClubNamePrices()
	{
		long[] array = new long[ClubNames.Length];
		for (int i = 1; i < array.Length; i++)
		{
			array[i] = 33500L;
		}
		return array;
	}

	internal static int Light(BusinessState b)
	{
		return b.Decor & 3;
	}

	internal static int Name(BusinessState b)
	{
		return Math.Min(8, (b.Decor >> 2) & 0xF);
	}

	internal static int Dancers(BusinessState b)
	{
		return Math.Min(9, b.Decor >> 6);
	}

	internal static int StorageFloors(BusinessState b)
	{
		return 1 + Math.Min(4, b.GarageLevel & 7);
	}

	internal static int GarageFloors(BusinessState b)
	{
		return Math.Min(3, b.GarageLevel >> 3);
	}

	internal static long OptionsPrice(PurchaseOptions o)
	{
		long num = StylePrices[Math.Max(0, Math.Min(2, o.InteriorStyle))];
		num += LightPrices[o.Decor & 3];
		if (((o.Decor >> 2) & 0xF) > 0)
		{
			num += 33500;
		}
		num += DancerPrices[Math.Min(9, o.Decor >> 6)];
		num += StorageFloorPrices[Math.Min(4, o.GarageLevel & 7)] + GarageFloorPrices[Math.Min(3, o.GarageLevel >> 3)];
		if (o.PersonalQuarters)
		{
			num += 345000;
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
		propertyOffer.Id = "nightclub_" + location.ToString(CultureInfo.InvariantCulture);
		propertyOffer.Category = "nightclub";
		propertyOffer.Name = "Ночной клуб " + Sites[location].Name;
		propertyOffer.Location = location;
		propertyOffer.BasePrice = Sites[location].Price;
		return propertyOffer;
	}
}
