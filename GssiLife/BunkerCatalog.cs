using System;
using System.Globalization;
using GTA.Math;

namespace GssiLife;

internal static class BunkerCatalog
{
	internal sealed class Site
	{
		public readonly string Name;

		public readonly long Price;

		public readonly Vector3 Entrance;

		public readonly Vector3 CarSpawn;

		public readonly float CarHeading;

		public readonly int Image;

		public Site(string name, long price, Vector3 entrance, Vector3 car, float heading, int image)
		{
			Name = name;
			Price = price;
			Entrance = entrance;
			CarSpawn = car;
			CarHeading = heading;
			Image = image;
		}
	}

	internal const string Category = "bunker";

	internal const string InteriorIpl = "gr_grdlc_interior_placement_interior_1_grdlc_int_02_milo_";

	internal const float ChairPlayerHeading = 135f;

	internal const int OriginalChairHash = 1840382115;

	internal const long EquipmentPrice = 1155000L;

	internal const long StaffPrice = 598500L;

	internal const long SecurityPrice = 351000L;

	internal const long QuartersPrice = 265000L;

	internal const long GunLockerPrice = 175000L;

	internal static readonly Vector3 Probe = new Vector3(899.5518f, -3246.038f, -98.04907f);

	internal static readonly Vector3 InteriorDoor = new Vector3(891.8754f, -3246.281f, -99.5f);

	internal static readonly Vector3 DeskMarker = new Vector3(908.62f, -3207.389f, -98.5f);

	internal static readonly Vector3 ChairPos = new Vector3(909.03f, -3206.8f, -98.1f);

	internal static readonly long[] StylePrices = new long[3] { 0L, 215000L, 290000L };

	internal static readonly long[] RangePrices = new long[3] { 0L, 740000L, 845000L };

	internal static readonly long[] CaddyPrices = new long[3] { 0L, 85000L, 120000L };

	internal static readonly string[] StyleSets = new string[3] { "Bunker_Style_A", "Bunker_Style_B", "Bunker_Style_C" };

	internal static readonly PropertyPurchaseOption[] PurchaseOptionsList = new PropertyPurchaseOption[5]
	{
		new PropertyPurchaseOption("Стиль", "Три варианта оформления", new string[3] { "Вариант 1", "Вариант 2", "Вариант 3" }, StylePrices, delegate(PurchaseOptions o, int i)
		{
			o.InteriorStyle = i;
		}),
		new PropertyPurchaseOption("Личные комнаты", "Спальня", new string[2] { "Нет", "Да" }, new long[2] { 0L, 265000L }, delegate(PurchaseOptions o, int i)
		{
			o.PersonalQuarters = i == 1;
		}),
		new PropertyPurchaseOption("Тир", "Стрельбище", new string[3] { "Нет", "Чёрный", "Белый" }, RangePrices, delegate(PurchaseOptions o, int i)
		{
			o.Decor = (o.Decor & -4) | i;
		}),
		new PropertyPurchaseOption("Оружейный шкаф", "", new string[2] { "Нет", "Да" }, new long[2] { 0L, 175000L }, delegate(PurchaseOptions o, int i)
		{
			o.Decor = (o.Decor & -5) | ((i == 1) ? 4 : 0);
		}),
		new PropertyPurchaseOption("Транспорт", "Кадди внутри бункера", new string[3] { "Нет", "Кадди 1", "Кадди 2" }, CaddyPrices, delegate(PurchaseOptions o, int i)
		{
			o.GarageLevel = i;
		})
	};

	internal static readonly Site[] Sites = new Site[12]
	{
		new Site("Paleto Forest", 1165000L, new Vector3(-763.3162f, 5941.4116f, 19.2857f), new Vector3(-752.755f, 5944f, 19f), -71f, 7),
		new Site("Raton Canyon", 1450000L, new Vector3(-387.287f, 4334.919f, 54.7422f), new Vector3(-387f, 4337f, 55f), -173f, 8),
		new Site("Lago Zancudo", 1550000L, new Vector3(-3032.7036f, 3334.6924f, 9.2599f), new Vector3(-3022f, 3336f, 11f), -77f, 9),
		new Site("Chumash", 1650000L, new Vector3(-3157.5989f, 1376.6952f, 15.866f), new Vector3(-3156f, 1377f, 16f), -80f, 10),
		new Site("Grapeseed", 1750000L, new Vector3(1801.273f, 4705.483f, 38.8253f), new Vector3(1800.755f, 4705f, 39f), 90f, 6),
		new Site("Route 68", 1950000L, new Vector3(39.5967f, 2930.5063f, 54.8034f), new Vector3(40.7f, 2927f, 54f), -161f, 2),
		new Site("Grand Senora Oilfields", 2035000L, new Vector3(492.8395f, 3014.057f, 39.9793f), new Vector3(494f, 3015f, 40f), -35f, 0),
		new Site("Grand Senora Desert", 2120000L, new Vector3(849.603f, 3021.697f, 40.3076f), new Vector3(850.755f, 3026f, 41f), 0f, 1),
		new Site("Smoke Tree Road", 2205000L, new Vector3(2110.019f, 3326.12f, 44.3526f), new Vector3(2103.755f, 3322f, 44f), 119f, 4),
		new Site("Thomson Scrapyard", 2290000L, new Vector3(2489.36f, 3162.1199f, 48.0015f), new Vector3(2488f, 3167f, 48f), 14f, 5),
		new Site("Farmhouse", 2375000L, new Vector3(1572.0778f, 2226.001f, 77.2829f), new Vector3(1570f, 2224f, 77f), -176f, 3),
		new Site("Cayo Perico", 2500000L, IslandBiz.BunkerDoor, IslandBiz.BunkerCar, IslandBiz.BunkerCarHeading, 7)
	};

	internal static readonly Vector3[] MachinePos = new Vector3[10]
	{
		new Vector3(902.4192f, -3213.753f, -99.30193f),
		new Vector3(893.432f, -3227.026f, -99.2501f),
		new Vector3(901.7711f, -3228.326f, -99.28338f),
		new Vector3(905.7312f, -3226.933f, -99.28416f),
		new Vector3(909.9189f, -3226.936f, -99.28465f),
		new Vector3(891.7285f, -3196.032f, -99.17258f),
		new Vector3(888.4329f, -3206.185f, -99.1861f),
		new Vector3(888.0508f, -3210.816f, -99.21804f),
		new Vector3(890.3634f, -3225.182f, -99.2288f),
		new Vector3(902.2666f, -3220.243f, -99.30193f)
	};

	internal static readonly int[] MachineType = new int[10] { 0, 1, 2, 2, 1, 2, 1, 0, 2, 1 };

	internal static readonly Vector3[] BlaineDrops = new Vector3[41]
	{
		new Vector3(338.4105f, 3564.933f, 33.46082f),
		new Vector3(90.74469f, 3734.106f, 40.01419f),
		new Vector3(360.1537f, 4443.778f, 62.92328f),
		new Vector3(1316.729f, 4328.159f, 38.12376f),
		new Vector3(1838.777f, 4822.32f, 44.27086f),
		new Vector3(2043.971f, 4984.791f, 40.8699f),
		new Vector3(2436.609f, 4990.096f, 46.02332f),
		new Vector3(2591.881f, 4649.492f, 33.62912f),
		new Vector3(2718.125f, 4274.942f, 47.24967f),
		new Vector3(2488.223f, 3734.939f, 42.97411f),
		new Vector3(2176.326f, 3507.188f, 45.4706f),
		new Vector3(2396.697f, 3323.55f, 47.6274f),
		new Vector3(2635.238f, 3267.645f, 55.22104f),
		new Vector3(1987.776f, 3029.115f, 47.04488f),
		new Vector3(1741.064f, 3043.006f, 61.3792f),
		new Vector3(1577.296f, 2906.428f, 56.80774f),
		new Vector3(1123.176f, 2660.472f, 37.99625f),
		new Vector3(750.7753f, 2565.746f, 75.84059f),
		new Vector3(393.6532f, 2582.341f, 43.51351f),
		new Vector3(410.9716f, 2980.257f, 40.81686f),
		new Vector3(264.5997f, 3179.692f, 42.51227f),
		new Vector3(-234.4132f, 3087.198f, 38.14804f),
		new Vector3(-629.2133f, 2918.847f, 14.99539f),
		new Vector3(-1024.824f, 2776.701f, 24.42429f),
		new Vector3(-1493.264f, 2779.57f, 19.52092f),
		new Vector3(-1622.469f, 3200.645f, 30.25848f),
		new Vector3(-1721.159f, 2636.903f, 0.9020873f),
		new Vector3(-2772.632f, 2710.068f, 2.152616f),
		new Vector3(-1911.859f, 2047.034f, 140.7344f),
		new Vector3(-264.4362f, 2189.669f, 129.7881f),
		new Vector3(-287.0154f, 2558.63f, 73.35431f),
		new Vector3(-109.3444f, 2802.475f, 53.58705f),
		new Vector3(178.8037f, 2239.836f, 90.10175f),
		new Vector3(814.9496f, 2184.514f, 52.28234f),
		new Vector3(1238.013f, 1852.569f, 79.6578f),
		new Vector3(1528.807f, 1719.899f, 110.1068f),
		new Vector3(2323.921f, 2538.036f, 46.66751f),
		new Vector3(2981.492f, 3487.853f, 71.25694f),
		new Vector3(2893.471f, 4469.159f, 48.09846f),
		new Vector3(3321.512f, 5149.677f, 18.70039f),
		new Vector3(2206.274f, 5596.936f, 53.60205f)
	};

	internal static readonly Vector3[] CityDrops = new Vector3[35]
	{
		new Vector3(-262.0311f, 195.8023f, 85.16026f),
		new Vector3(-1487.499f, -201.5679f, 50.39709f),
		new Vector3(-1422.425f, -240.4453f, 46.37913f),
		new Vector3(-1318.59f, -232.9813f, 43.02388f),
		new Vector3(-1169.022f, -751.374f, 19.22467f),
		new Vector3(-1207.11f, -1074.41f, 8.312729f),
		new Vector3(-754.6543f, -1038.178f, 12.79302f),
		new Vector3(-452.0849f, -940.5854f, 23.66427f),
		new Vector3(-331.9252f, -757.4856f, 53.35413f),
		new Vector3(36.6026f, -411.8505f, 40.0701f),
		new Vector3(334.5783f, -213.6587f, 54.08014f),
		new Vector3(579.2178f, 130.9492f, 98.041f),
		new Vector3(137.2357f, -242.9576f, 51.5365f),
		new Vector3(477.3281f, -581.4378f, 28.6183f),
		new Vector3(500.6329f, -506.8322f, 25.34557f),
		new Vector3(474.9978f, -1281.376f, 29.59866f),
		new Vector3(490.2281f, -1335.528f, 29.32614f),
		new Vector3(488.9641f, -1507.831f, 29.28663f),
		new Vector3(552.4913f, -1826.242f, 25.17233f),
		new Vector3(545.2916f, -1941.088f, 24.98512f),
		new Vector3(412.9511f, -2066.52f, 21.47118f),
		new Vector3(90.98637f, -2233.042f, 6.03968f),
		new Vector3(-253.1606f, -2254f, 7.900317f),
		new Vector3(-339.4914f, -2436.446f, 5.940394f),
		new Vector3(271.5289f, -3011.571f, 5.794857f),
		new Vector3(507.9313f, -2118.953f, 5.923953f),
		new Vector3(377.3893f, -1830.509f, 28.76753f),
		new Vector3(459.7094f, -1360.975f, 43.4966f),
		new Vector3(700.5648f, -1106.737f, 22.46314f),
		new Vector3(653.9521f, -442.3446f, 24.71997f),
		new Vector3(-728.8388f, -760.2722f, 35.585f),
		new Vector3(-916.3595f, -781.7725f, 15.87423f),
		new Vector3(-1249.986f, -631.8416f, 40.35752f),
		new Vector3(-1481.926f, -660.1251f, 28.94311f),
		new Vector3(-1574.033f, 408.5303f, 107.2125f)
	};

	internal static readonly Vector3[] SupplyPoints = new Vector3[32]
	{
		new Vector3(966f, -126f, 74f),
		new Vector3(200f, 383f, 107f),
		new Vector3(-606f, 338f, 84f),
		new Vector3(-606f, 338f, 84f),
		new Vector3(-1539f, -76f, 53f),
		new Vector3(-2077f, -313f, 12f),
		new Vector3(-1451f, -364f, 43f),
		new Vector3(-587f, -1112f, 22f),
		new Vector3(102.6f, 6634.6f, 30f),
		new Vector3(-172.8f, 6452.8f, 29f),
		new Vector3(-265.1f, 6335.5f, 30f),
		new Vector3(-697.3f, 5772.9f, 15f),
		new Vector3(-575.2f, 5335.6f, 68f),
		new Vector3(35.9f, 6284.5f, 29f),
		new Vector3(1724f, 6399.4f, 31f),
		new Vector3(2467.7f, 4961.9f, 43f),
		new Vector3(2104.9f, 4767.5f, 39f),
		new Vector3(1501.6f, 3763.7f, 31f),
		new Vector3(1374.5f, 3602.9f, 33f),
		new Vector3(1689.4f, 3310.9f, 39f),
		new Vector3(1989f, 3032f, 46f),
		new Vector3(2320.1f, 2499.5f, 45f),
		new Vector3(2365.2f, 2644.9f, 45f),
		new Vector3(2411.1f, 3058.2f, 46f),
		new Vector3(2812.8f, 1589.4f, 22f),
		new Vector3(-1567.1f, 2770.7f, 15f),
		new Vector3(-1911.4f, 2061f, 138f),
		new Vector3(-310.8f, 2739.6f, 65f),
		new Vector3(-288.5f, 2568.7f, 70f),
		new Vector3(-85.6f, 2805.1f, 51f),
		new Vector3(42.2f, 2786f, 56f),
		new Vector3(216.7f, 2462.3f, 54f)
	};

	internal static readonly string[] Research = new string[51]
	{
		"APC SAM Battery", "Ballistic Equipment", "Half-track 20mm Quad Autocannon", "Weaponized Tampa Dual Remote Minigun", "Weaponized Tampa Rear-Firing Mortar", "Weaponized Tampa Front Missile Launchers", "Dune FAV 40mm Grenade Launcher", "Dune FAV 7.62mm Minigun", "Insurgent Pick-Up Custom .50 Cal Minigun", "Insurgent Pick-Up Custom Heavy Armor Plating",
		"Technical Custom 7.62mm Minigun", "Technical Custom Ram-bar", "Technical Custom Brute-bar", "Technical Custom Heavy Chassis Armor", "Oppressor Missiles", "Anti-Aircraft Trailer Dual 20mm Flak", "Anti-Aircraft Trailer Homing Missile Battery", "MOC Rear Turrets", "Proximity Mines", "Weaponized Tampa Heavy Chassis Armor",
		"Fractal Livery Set", "Digital Livery Set", "Geometric Livery Set", "Nature Reserve Livery", "Naval Battle Livery", "Incendiary Rounds", "Hollow Point Rounds", "Armor Piercing Rounds", "Full Metal Jacket Rounds", "Explosive Rounds",
		"Pistol Mk II Mounted Scope", "Pistol Mk II Compensator", "SMG Mk II Holographic Sight", "SMG Mk II Heavy Barrel", "Heavy Sniper Mk II Night Vision Scope", "Heavy Sniper Mk II Thermal Scope", "Heavy Sniper Mk II Heavy Barrel", "Combat MG Mk II Holographic Sight", "Combat MG Mk II Heavy Barrel", "Assault Rifle Mk II Holographic Sight",
		"Assault Rifle Mk II Heavy Barrel", "Carbine Rifle Mk II Holographic Sight", "Carbine Rifle Mk II Heavy Barrel", "Brushstroke Camo", "Skull Livery", "Sessanta Nove Livery", "Perseus Livery", "Leopard Livery", "Zebra Livery", "Geometric Weapon Livery",
		"Boom! Livery"
	};

	internal static long OptionsPrice(PurchaseOptions o)
	{
		long num = StylePrices[Math.Max(0, Math.Min(2, o.InteriorStyle))];
		if (o.PersonalQuarters)
		{
			num += 265000;
		}
		num += RangePrices[Math.Max(0, Math.Min(2, o.Decor & 3))];
		if (((uint)o.Decor & 4u) != 0)
		{
			num += 175000;
		}
		return num + CaddyPrices[Math.Max(0, Math.Min(2, o.GarageLevel))];
	}

	internal static PropertyOffer Offer(int location)
	{
		if (location < 0 || location >= Sites.Length)
		{
			throw new ArgumentOutOfRangeException("location");
		}
		PropertyOffer propertyOffer = new PropertyOffer();
		propertyOffer.Id = "bunker_" + location.ToString(CultureInfo.InvariantCulture);
		propertyOffer.Category = "bunker";
		propertyOffer.Name = Sites[location].Name + " Bunker";
		propertyOffer.Location = location;
		propertyOffer.BasePrice = Sites[location].Price;
		return propertyOffer;
	}
}
