namespace GssiLife;

internal static class MazeBankData
{
	internal sealed class Listing
	{
		public readonly string Type;
		public readonly int OnlineId;
		public readonly int SiteSlot;
		public readonly string NameLabel;
		public readonly string NameEn;
		public readonly string DescLabel;
		public readonly string Picture;
		public readonly int Price;
		public readonly string PriceTunable;
		public readonly float X, Y, Z;
		public readonly float MapX, MapY;

		public Listing(string type, int onlineId, int siteSlot, string nameLabel, string nameEn, string descLabel, string picture,
			int price, string priceTunable, float x, float y, float z, float mapX = 0f, float mapY = 0f)
		{
			Type = type; OnlineId = onlineId; SiteSlot = siteSlot; NameLabel = nameLabel; NameEn = nameEn; DescLabel = descLabel;
			Picture = picture; Price = price; PriceTunable = priceTunable; X = x; Y = y; Z = z; MapX = mapX; MapY = mapY;
		}
	}

	internal sealed class Option
	{
		public readonly string Type;
		public readonly string Group;
		public readonly int Index;
		public readonly string Tunable;
		public readonly int Price;
		public readonly bool OnSite;

		public Option(string type, string group, int index, string tunable, int price, bool onSite = true)
		{
			Type = type; Group = group; Index = index; Tunable = tunable; Price = price; OnSite = onSite;
		}
	}

	internal static readonly Listing[] Clubhouses =
	{
		new Listing("clubhouse", 91, 91, "MP_PROP_CLUBH1", "Rancho Clubhouse", "MP_CLUBH1ADD", "MP_CLUBH2", 420000, "BIKER_CLUBHOUSE1_RANCHO_1334_ROY_LOWENSTEIN_BLVD", 254.1892f, -1809.1831f, 26.1805f),
		new Listing("clubhouse", 92, 92, "MP_PROP_CLUBH2", "Del Perro Beach Clubhouse", "MP_CLUBH2ADD", "MP_CLUBH1", 365000, "BIKER_CLUBHOUSE2_DEL_PERRO_BEACH_7_DEL_PERRO_BEACH", -1472.2778f, -920.0677f, 8.9683f),
		new Listing("clubhouse", 93, 93, "MP_PROP_CLUBH3", "Pillbox Hill Clubhouse", "MP_CLUBH3ADD", "MP_CLUBH3", 455000, "BIKER_CLUBHOUSE3_PILLBOX_HILL_75_ELGIN_AVENUE", 38.9478f, -1026.6288f, 28.6354f),
		new Listing("clubhouse", 94, 94, "MP_PROP_CLUBH4", "Great Chaparral Clubhouse", "MP_CLUBH4ADD", "MP_CLUBH4", 200000, "BIKER_CLUBHOUSE4_GREAT_CHAPARRAL101_ROUTE_68", 46.903f, 2789.8247f, 57.1124f, 55.4027f, 2760.846f),
		new Listing("clubhouse", 95, 95, "MP_PROP_CLUBH5", "Paleto Bay Clubhouse", "MP_CLUBH5ADD", "MP_CLUBH5", 242000, "BIKER_CLUBHOUSE5_PALETO_BAY_1_PALETO_BLVD", -342.3246f, 6065.3164f, 30.4895f),
		new Listing("clubhouse", 96, 96, "MP_PROP_CLUBH6", "Sandy Shores Clubhouse", "MP_CLUBH6ADD", "MP_CLUBH6", 210000, "BIKER_CLUBHOUSE6_SANDY_SHORES_47_ALGONQUIN_BLVD", 1737.8784f, 3709.0876f, 33.1348f),
		new Listing("clubhouse", 97, 97, "MP_PROP_CLUBH7", "La Mesa Clubhouse", "MP_CLUBH7ADD", "MP_CLUBH7", 449000, "BIKER_CLUBHOUSE7_LA_MESA_137_CAPITAL_BLVD", 939.7161f, -1459.2039f, 30.467f),
		new Listing("clubhouse", 98, 98, "MP_PROP_CLUBH8", "Downtown Vinewood Clubhouse", "MP_CLUBH8ADD", "MP_CLUBH8", 472000, "BIKER_CLUBHOUSE8_DOWNTOWN_VINEWOOD_2214_CLINTON_AVENUE", 189.7624f, 309.7488f, 104.4714f),
		new Listing("clubhouse", 99, 99, "MP_PROP_CLUBH9", "Hawick Clubhouse", "MP_CLUBH9ADD", "MP_CLUBH9", 495000, "BIKER_CLUBHOUSE9_HAWICK_CLUBHOUSE1778_HAWICK_AVENUE", -21.9593f, -191.3618f, 51.5599f),
		new Listing("clubhouse", 100, 100, "MP_PROP_CLUBH10", "Grapeseed Clubhouse", "MP_CLUBH10ADD", "MP_CLUBH11", 225000, "BIKER_CLUBHOUSE10_GRAPESEED_2111_EAST_JOSHUA_ROAD", 2472.2197f, 4110.4927f, 36.9629f),
		new Listing("clubhouse", 101, 101, "MP_PROP_CLUBH11", "Paleto Bay Clubhouse (68 Paleto Blvd)", "MP_CLUBH11ADD", "MP_CLUBH12", 250000, "BIKER_CLUBHOUSE11_PALETO_BAY68_PALETO_BLVD", -39.3286f, 6420.6025f, 30.7017f),
		new Listing("clubhouse", 102, 102, "MP_PROP_CLUBH12", "Vespucci Beach Clubhouse", "MP_CLUBH12ADD", "MP_CLUBH10", 395000, "BIKER_CLUBHOUSE12_VESPUCCI_BEACH_4_GOMA_STREET", -1134.762f, -1568.848f, 3.4077f),
	};

	internal static readonly Option[] ClubhouseOptions =
	{
		new Option("clubhouse", "Стены (wall style)", 0, "BIKER_CLUBHOUSE_STYLE_WALL_STYLE_A", 74000),
		new Option("clubhouse", "Стены (wall style)", 1, "BIKER_CLUBHOUSE_STYLE_WALL_STYLE_B", 138000),
		new Option("clubhouse", "Оформление стен (hanging)", 0, "BIKER_CLUBHOUSE_STYLE_WALL_HANGING_A", 45000),
		new Option("clubhouse", "Оформление стен (hanging)", 1, "BIKER_CLUBHOUSE_STYLE_WALL_HANGING_B", 98000),
		new Option("clubhouse", "Мебель", 0, "BIKER_CLUBHOUSE_STYLE_FURNITURE_OPTION_A", 81000),
		new Option("clubhouse", "Мебель", 1, "BIKER_CLUBHOUSE_STYLE_FURNITURE_OPTION_B", 164000),
		new Option("clubhouse", "Роспись (mural)", 0, "BIKER_CLUBHOUSE_MURAL_1", 80000),
		new Option("clubhouse", "Роспись (mural)", 1, "BIKER_CLUBHOUSE_MURAL_2", 86500),
		new Option("clubhouse", "Роспись (mural)", 2, "BIKER_CLUBHOUSE_MURAL_3", 93000),
		new Option("clubhouse", "Роспись (mural)", 3, "BIKER_CLUBHOUSE_MURAL_4", 99500),
		new Option("clubhouse", "Роспись (mural)", 4, "BIKER_CLUBHOUSE_MURAL_5", 106000),
		new Option("clubhouse", "Роспись (mural)", 5, "BIKER_CLUBHOUSE_MURAL_6", 112500),
		new Option("clubhouse", "Роспись (mural)", 6, "BIKER_CLUBHOUSE_MURAL_7", 119000),
		new Option("clubhouse", "Роспись (mural)", 7, "BIKER_CLUBHOUSE_MURAL_8", 132000),
		new Option("clubhouse", "Роспись (mural)", 8, "BIKER_CLUBHOUSE_MURAL_9", 150000),
		new Option("clubhouse", "Шрифт названия", 0, "BIKER_CLUBHOUSE_CLUB_NAME_FONT", 50000),
		new Option("clubhouse", "Название клуба", 0, "BIKER_CLUBHOUSE_CLUB_NAME", 50000),
		new Option("clubhouse", "Эмблема (signage)", 0, "BIKER_CLUBHOUSE_CLUB_SIGNAGE_CREW", 100000),
		new Option("clubhouse", "Эмблема (signage)", 1, "BIKER_CLUBHOUSE_CLUB_SIGNAGE_1", 50000),
		new Option("clubhouse", "Эмблема (signage)", 2, "BIKER_CLUBHOUSE_CLUB_SIGNAGE_2", 51500),
		new Option("clubhouse", "Эмблема (signage)", 3, "BIKER_CLUBHOUSE_CLUB_SIGNAGE_3", 53000),
		new Option("clubhouse", "Эмблема (signage)", 4, "BIKER_CLUBHOUSE_CLUB_SIGNAGE_4", 54500),
		new Option("clubhouse", "Эмблема (signage)", 5, "BIKER_CLUBHOUSE_CLUB_SIGNAGE_5", 56000),
		new Option("clubhouse", "Эмблема (signage)", 6, "BIKER_CLUBHOUSE_CLUB_SIGNAGE_6", 57500),
		new Option("clubhouse", "Эмблема (signage)", 7, "BIKER_CLUBHOUSE_CLUB_SIGNAGE_7", 59000),
		new Option("clubhouse", "Эмблема (signage)", 8, "BIKER_CLUBHOUSE_CLUB_SIGNAGE_8", 60500),
		new Option("clubhouse", "Эмблема (signage)", 9, "BIKER_CLUBHOUSE_CLUB_SIGNAGE_9", 62000),
		new Option("clubhouse", "Шкаф для оружия", 0, "BIKER_CLUBHOUSE_GUN_LOCKER", 320000),
		new Option("clubhouse", "Мастерская мотоциклов", 0, "BIKER_CLUBHOUSE_CUSTOM_BIKE_SHOP", 530000),
	};

	internal static readonly Listing[] Bunkers =
	{
		new Listing("bunker", 21, 21, "MP_BUNKER_1", "Grand Senora Oilfields Bunker", "MP_BWH_WEA_0D", "MP_BNKR1", 2035000, "GR_BUNKER_PROPERTY_GRAND_SENORA_OILFIELDS_BUNKER", 492.8395f, 3014.057f, 39.9793f),
		new Listing("bunker", 22, 22, "MP_BUNKER_2", "Grand Senora Desert Bunker", "MP_BWH_WEA_1D", "MP_BNKR2", 2120000, "GR_BUNKER_PROPERTY_GRAND_SENORA_DESERT_BUNKER", 849.603f, 3021.697f, 40.3076f),
		new Listing("bunker", 23, 23, "MP_BUNKER_3", "Route 68 Bunker", "MP_BWH_WEA_2D", "MP_BNKR3", 1950000, "GR_BUNKER_PROPERTY_ROUTE_68_BUNKER", 39.5967f, 2930.5063f, 54.8034f, 19.5202f, 2968.9736f),
		new Listing("bunker", 24, 24, "MP_BUNKER_4", "Farmhouse Bunker", "MP_BWH_WEA_3D", "MP_BNKR4", 2375000, "GR_BUNKER_PROPERTY_FARMHOUSE_BUNKER", 1572.0778f, 2226.001f, 77.2829f),
		new Listing("bunker", 25, 25, "MP_BUNKER_5", "Smoke Tree Road Bunker", "MP_BWH_WEA_4D", "MP_BNKR5", 2205000, "GR_BUNKER_PROPERTY_SMOKE_TREE_ROAD_BUNKER", 2110.019f, 3326.12f, 44.3526f),
		new Listing("bunker", 26, 26, "MP_BUNKER_6", "Thomson Scrapyard Bunker", "MP_BWH_WEA_5D", "MP_BNKR6", 2290000, "GR_BUNKER_PROPERTY_THOMSON_SCRAPYARD_BUNKER", 2489.36f, 3162.1199f, 48.0015f),
		new Listing("bunker", 27, 27, "MP_BUNKER_7", "Grapeseed Bunker", "MP_BWH_WEA_6D", "MP_BNKR7", 1750000, "GR_BUNKER_PROPERTY_GRAPESEED_BUNKER", 1801.273f, 4705.483f, 38.8253f),
		new Listing("bunker", 28, 28, "MP_BUNKER_9", "Paleto Forest Bunker", "MP_BWH_WEA_7D", "MP_BNKR9", 1165000, "GR_BUNKER_PROPERTY_PALETO_FOREST_BUNKER", -763.3162f, 5941.4116f, 19.2857f),
		new Listing("bunker", 29, 29, "MP_BUNKER_10", "Raton Canyon Bunker", "MP_BWH_WEA_8D", "MP_BNKR10", 1450000, "GR_BUNKER_PROPERTY_RATON_CANYON_BUNKER", -387.287f, 4334.919f, 54.7422f),
		new Listing("bunker", 30, 30, "MP_BUNKER_11", "Lago Zancudo Bunker", "MP_BWH_WEA_9D", "MP_BNKR11", 1550000, "GR_BUNKER_PROPERTY_LAGO_ZANCUDO_BUNKER", -3032.7036f, 3334.6924f, 9.2599f),
		new Listing("bunker", 31, 31, "MP_BUNKER_12", "Chumash Bunker", "MP_BWH_WEA_10D", "MP_BNKR8", 1650000, "GR_BUNKER_PROPERTY_CHUMASH_BUNKER", -3157.5989f, 1376.6952f, 15.866f),
	};

	internal static readonly Option[] BunkerOptions =
	{
		new Option("bunker", "Стиль", 3, "GR_BUNKER_STYLE_1", 175000),
		new Option("bunker", "Стиль", 4, "GR_BUNKER_STYLE_2", 215000),
		new Option("bunker", "Стиль", 5, "GR_BUNKER_STYLE_3", 290000),
		new Option("bunker", "Личные комнаты", 6, "GR_BUNKER_ADD_ONS_PERSONAL_QUARTERS", 265000),
		new Option("bunker", "Тир (чёрные мишени)", 7, "GR_BUNKER_ADD_ONS_FIRING_RANGE", 740000),
		new Option("bunker", "Тир: апгрейд чёрных мишеней, если тир уже есть", 7, "GR_BUNKER_ADD_ONS_FIRING_RANGE_BLACK_TARGETS", 50000),
		new Option("bunker", "Тир (белые мишени) = тир + белые", 8, "GR_BUNKER_ADD_ONS_FIRING_RANGE+WHITE_TARGETS", 845000),
		new Option("bunker", "Тир: белые мишени, если тир уже есть", 8, "GR_BUNKER_ADD_ONS_FIRING_RANGE_WHITE_TARGETS", 105000),
		new Option("bunker", "Шкаф для оружия", 9, "GR_BUNKER_ADD_ONS_GUN_LOCKER", 175000),
		new Option("bunker", "Транспорт (кадди)", 10, "GR_BUNKER_ADD_ONS_TRANSPORTATION_CADDY", 85000),
		new Option("bunker", "Транспорт (новый кадди)", 11, "GR_BUNKER_ADD_ONS_TRANSPORTATION_UPDATED_CADDY", 120000),

		new Option("bunker", "Апгрейд: оборудование", 0, "GR_BUNKER_GUNRUNNING_BUSINESS_UPGRADES_EQUIPMENT_UPGRADE", 1155000, false),
		new Option("bunker", "Апгрейд: персонал", 1, "GR_BUNKER_GUNRUNNING_BUSINESS_UPGRADES_STAFF_UPGRADE", 598500, false),
		new Option("bunker", "Апгрейд: охрана", 2, "GR_BUNKER_GUNRUNNING_BUSINESS_UPGRADES_SECURITY_UPGRADE", 351000, false),
	};

	internal static readonly Listing[] Hangars =
	{
		new Listing("hangar", 1, 1, "MP_HANGAR_1", "LSIA Hangar 1", "MP_HANDES_1", "MP_HNGR1", 1525000, "SMUG_HANGAR_LSIA_HANGAR_1", -1153.0896f, -3411.8274f, 12.945f),
		new Listing("hangar", 2, 2, "MP_HANGAR_2", "LSIA Hangar A17", "MP_HANDES_2", "MP_HNGR2", 1200000, "SMUG_HANGAR_LSIA_HANGAR_A17", -1396.2682f, -3268.0266f, 12.9448f),
		new Listing("hangar", 3, 3, "MP_HANGAR_3", "Fort Zancudo Hangar A2", "MP_HANDES_3", "MP_HNGR3", 3250000, "SMUG_HANGAR_FORT_ZANCUDO_HANGAR_A2", -2020.328f, 3158.7747f, 31.8103f, -2055.4353f, 3179.971f),
		new Listing("hangar", 4, 4, "MP_HANGAR_4", "Fort Zancudo Hangar 3497", "MP_HANDES_4", "MP_HNGR4", 2085000, "SMUG_HANGAR_FORT_ZANCUDO_HANGAR_3497", -1877.0913f, 3110.341f, 31.8103f, -1857.9939f, 3106.2363f),
		new Listing("hangar", 5, 5, "MP_HANGAR_5", "Fort Zancudo Hangar 3499", "MP_HANDES_5", "MP_HNGR5", 2650000, "SMUG_HANGAR_FORT_ZANCUDO_HANGAR_3499", -2469.0989f, 3276.5771f, 31.8302f),
	};

	internal static readonly Option[] HangarOptions =
	{
		new Option("hangar", "Стиль", 0, "SMUG_HANGAR_STYLE_1_RENOVATION_PRICE", 90000),
		new Option("hangar", "Стиль", 1, "SMUG_HANGAR_STYLE_2", 100000),
		new Option("hangar", "Стиль", 2, "SMUG_HANGAR_STYLE_3", 133500),
		new Option("hangar", "Стиль", 3, "SMUG_HANGAR_STYLE_4", 167000),
		new Option("hangar", "Стиль", 4, "SMUG_HANGAR_STYLE_5", 200500),
		new Option("hangar", "Стиль", 5, "SMUG_HANGAR_STYLE_6", 234000),
		new Option("hangar", "Стиль", 6, "SMUG_HANGAR_STYLE_7", 267500),
		new Option("hangar", "Стиль", 7, "SMUG_HANGAR_STYLE_8", 301000),
		new Option("hangar", "Стиль", 8, "SMUG_HANGAR_STYLE_9", 320000),
		new Option("hangar", "Освещение", 0, "SMUG_HANGAR_LIGHTING_STYLE_1_STANDARD_RENOVATION_PRICE", 50000),
		new Option("hangar", "Освещение", 1, "SMUG_HANGAR_LIGHTING_STYLE_1_VIBRANT_LIGHTING", 50000),
		new Option("hangar", "Освещение", 2, "SMUG_HANGAR_LIGHTING_STYLE_2_STANDARD_RENOVATION_PRICE", 50000),
		new Option("hangar", "Освещение", 3, "SMUG_HANGAR_LIGHTING_STYLE_2_VIBRANT_LIGHTING", 50000),
		new Option("hangar", "Освещение", 4, "SMUG_HANGAR_LIGHTING_STYLE_3_STANDARD_RENOVATION_PRICE", 50000),
		new Option("hangar", "Освещение", 5, "SMUG_HANGAR_LIGHTING_STYLE_3_VIBRANT_LIGHTING", 50000),
		new Option("hangar", "Освещение", 6, "SMUG_HANGAR_LIGHTING_STYLE_4_STANDARD_RENOVATION_PRICE", 50000),
		new Option("hangar", "Освещение", 7, "SMUG_HANGAR_LIGHTING_STYLE_4_VIBRANT_LIGHTING", 50000),
		new Option("hangar", "Освещение", 8, "SMUG_HANGAR_LIGHTING_STYLE_5_STANDARD_RENOVATION_PRICE", 50000),
		new Option("hangar", "Освещение", 9, "SMUG_HANGAR_LIGHTING_STYLE_5_VIBRANT_LIGHTING", 50000),
		new Option("hangar", "Освещение", 10, "SMUG_HANGAR_LIGHTING_STYLE_6_STANDARD_RENOVATION_PRICE", 50000),
		new Option("hangar", "Освещение", 11, "SMUG_HANGAR_LIGHTING_STYLE_6_VIBRANT_LIGHTING", 50000),
		new Option("hangar", "Освещение", 12, "SMUG_HANGAR_LIGHTING_STYLE_7_STANDARD_RENOVATION_PRICE", 50000),
		new Option("hangar", "Освещение", 13, "SMUG_HANGAR_LIGHTING_STYLE_7_VIBRANT_LIGHTING_1", 60000),
		new Option("hangar", "Освещение", 14, "SMUG_HANGAR_LIGHTING_STYLE_7_VIBRANT_LIGHTING_2", 80000),
		new Option("hangar", "Освещение", 15, "SMUG_HANGAR_LIGHTING_STYLE_7_VIBRANT_LIGHTING_3", 95000),
		new Option("hangar", "Освещение", 16, "SMUG_HANGAR_LIGHTING_STYLE_8_STANDARD_RENOVATION_PRICE", 50000),
		new Option("hangar", "Освещение", 17, "SMUG_HANGAR_LIGHTING_STYLE_8_VIBRANT_LIGHTING_1", 60000),
		new Option("hangar", "Освещение", 18, "SMUG_HANGAR_LIGHTING_STYLE_8_VIBRANT_LIGHTING_2", 80000),
		new Option("hangar", "Освещение", 19, "SMUG_HANGAR_LIGHTING_STYLE_8_VIBRANT_LIGHTING_3", 95000),
		new Option("hangar", "Освещение", 20, "SMUG_HANGAR_LIGHTING_STYLE_9_STANDARD_RENOVATION_PRICE", 50000),
		new Option("hangar", "Освещение", 21, "SMUG_HANGAR_LIGHTING_STYLE_9_VIBRANT_LIGHTING_1", 60000),
		new Option("hangar", "Освещение", 22, "SMUG_HANGAR_LIGHTING_STYLE_9_VIBRANT_LIGHTING_2", 80000),
		new Option("hangar", "Освещение", 23, "SMUG_HANGAR_LIGHTING_STYLE_9_VIBRANT_LIGHTING_3", 95000),
		new Option("hangar", "Пол (рисунок)", 0, "SMUG_HANGAR_FLOOR_GRAPHICS_7", 170000),
		new Option("hangar", "Пол (рисунок)", 1, "SMUG_HANGAR_FLOOR_GRAPHICS_2", 95000),
		new Option("hangar", "Пол (рисунок)", 2, "SMUG_HANGAR_FLOOR_GRAPHICS_8", 185000),
		new Option("hangar", "Пол (рисунок)", 3, "SMUG_HANGAR_FLOOR_GRAPHICS_9", 200000),
		new Option("hangar", "Пол (рисунок)", 4, "SMUG_HANGAR_FLOOR_GRAPHICS_1_RENOVATION_PRICE", 50000),
		new Option("hangar", "Пол (рисунок)", 5, "SMUG_HANGAR_FLOOR_GRAPHICS_6", 155000),
		new Option("hangar", "Пол (рисунок)", 6, "SMUG_HANGAR_FLOOR_GRAPHICS_4", 125000),
		new Option("hangar", "Пол (рисунок)", 7, "SMUG_HANGAR_FLOOR_GRAPHICS_3", 110000),
		new Option("hangar", "Пол (рисунок)", 8, "SMUG_HANGAR_FLOOR_GRAPHICS_5", 140000),
		new Option("hangar", "Мебель (офис)", 0, "SMUG_HANGAR_OFFICE_STANDARD_RENOVATION_PRICE", 100000),
		new Option("hangar", "Мебель (офис)", 1, "SMUG_HANGAR_OFFICE_TRADITIONAL", 195000),
		new Option("hangar", "Мебель (офис)", 2, "SMUG_HANGAR_OFFICE_MODERN", 280000),
		new Option("hangar", "Жилые комнаты", 1, "SMUG_HANGAR_LIVING_QUARTERS", 235000),
		new Option("hangar", "Жилые комнаты: традиционные, если уже есть", 1, "SMUG_HANGAR_LIVING_QUARTERS_TRADITIONAL_INTERIOR_RENOVATION_PRICE", 95000),
		new Option("hangar", "Жилые комнаты: современные = комнаты + модерн", 2, "SMUG_HANGAR_LIVING_QUARTERS+MODERN_INTERIOR", 375000),
		new Option("hangar", "Жилые комнаты: современные, если уже есть", 2, "SMUG_HANGAR_LIVING_QUARTERS_MODERN_INTERIOR", 140000),
		new Option("hangar", "Мастерская самолётов", 0, "SMUG_HANGAR_AIRCRAFT_WORKSHOP", 1150000),
	};

	internal static readonly Listing[] Facilities =
	{
		new Listing("facility", 1, 41, "MP_DBASE_1", "Grand Senora Desert Facility", "MP_DBADES_1", "MP_BASE1", 2525000, "H2_FACILITY_GRAND_SENORA_DESERT", 1273.1376f, 2835.0068f, 48.0734f),
		new Listing("facility", 2, 42, "MP_DBASE_2", "Route 68 Facility", "MP_DBADES_2", "MP_BASE2", 2312500, "H2_FACILITY_ROUTE_68", 34.4699f, 2620.9768f, 84.6202f),
		new Listing("facility", 3, 43, "MP_DBASE_3", "Sandy Shores Facility", "MP_DBADES_3", "MP_BASE3", 2740000, "H2_FACILITY_SANDY_SHORES", 2755.9807f, 3907.2722f, 44.3148f),
		new Listing("facility", 4, 44, "MP_DBASE_4", "Mount Gordo Facility", "MP_DBADES_4", "MP_BASE4", 1465000, "H2_FACILITY_MOUNT_GORDO", 3389.6028f, 5508.971f, 24.875f),
		new Listing("facility", 5, 45, "MP_DBASE_6", "Paleto Bay Facility", "MP_DBADES_6", "MP_BASE6", 1250000, "H2_FACILITY_PALETO_BAY", 19.4492f, 6825.3613f, 14.4952f),
		new Listing("facility", 6, 46, "MP_DBASE_7", "Lago Zancudo Facility", "MP_DBADES_7", "MP_BASE7", 1670000, "H2_FACILITY_LAGO_ZANCUDO", -2229.408f, 2399.4102f, 11.0106f),
		new Listing("facility", 7, 47, "MP_DBASE_8", "Zancudo River Facility", "MP_DBADES_8", "MP_BASE8", 2100000, "H2_FACILITY_ZANCUDO_RIVER", -3.0095f, 3344.4888f, 40.2769f),
		new Listing("facility", 8, 48, "MP_DBASE_9", "Ron Alternates Wind Farm Facility", "MP_DBADES_9", "MP_BASE9", 1855000, "H2_FACILITY_WIND_FARM", 2086.0674f, 1761.3461f, 103.043f),
		new Listing("facility", 9, 49, "MP_DBASE_10", "Land Act Reservoir Facility", "MP_DBADES_10", "MP_BASE10", 2950000, "H2_FACILITY_LAND_ACT_RESERVOIR", 1864.8027f, 269.0474f, 163.0169f),
	};

	internal static readonly Option[] FacilityOptions =
	{
		new Option("facility", "Стиль", 0, "H2_FACILITY_STYLE_STYLE_1", 150000),
		new Option("facility", "Стиль", 1, "H2_FACILITY_STYLE_STYLE_2", 187500),
		new Option("facility", "Стиль", 2, "H2_FACILITY_STYLE_STYLE_3", 225000),
		new Option("facility", "Стиль", 3, "H2_FACILITY_STYLE_STYLE_4", 262500),
		new Option("facility", "Стиль", 4, "H2_FACILITY_STYLE_STYLE_5", 300000),
		new Option("facility", "Стиль", 5, "H2_FACILITY_STYLE_STYLE_6", 337500),
		new Option("facility", "Стиль", 6, "H2_FACILITY_STYLE_STYLE_7", 375000),
		new Option("facility", "Стиль", 7, "H2_FACILITY_STYLE_STYLE_8", 412500),
		new Option("facility", "Стиль", 8, "H2_FACILITY_STYLE_STYLE_9", 450000),
		new Option("facility", "Рисунок", 0, "H2_FACILITY_GRAPHICS_GRAPHIC_1", 65000),
		new Option("facility", "Рисунок", 1, "H2_FACILITY_GRAPHICS_GRAPHIC_2", 77000),
		new Option("facility", "Рисунок", 2, "H2_FACILITY_GRAPHICS_GRAPHIC_3", 90500),
		new Option("facility", "Рисунок", 3, "H2_FACILITY_GRAPHICS_GRAPHIC_4", 106500),
		new Option("facility", "Рисунок", 4, "H2_FACILITY_GRAPHICS_GRAPHIC_5", 124000),
		new Option("facility", "Рисунок", 5, "H2_FACILITY_GRAPHICS_GRAPHIC_6", 134000),
		new Option("facility", "Рисунок", 6, "H2_FACILITY_GRAPHICS_GRAPHIC_7", 145500),
		new Option("facility", "Рисунок", 7, "H2_FACILITY_GRAPHICS_GRAPHIC_8", 159500),
		new Option("facility", "Рисунок", 8, "H2_FACILITY_GRAPHICS_GRAPHIC_9", 175000),
		new Option("facility", "Спальные комнаты", 1, "H2_FACILITY_ADD_ON_SLEEPING_QUARTERS_1", 150000),
		new Option("facility", "Спальные комнаты", 2, "H2_FACILITY_ADD_ON_SLEEPING_QUARTERS_2", 235000),
		new Option("facility", "Спальные комнаты", 3, "H2_FACILITY_ADD_ON_SLEEPING_QUARTERS_3", 290000),
		new Option("facility", "Орбитальная пушка", 0, "H2_FACILITY_ADD_ON_ORBITAL_WEAPON", 900000),
		new Option("facility", "Комната охраны", 0, "H2_FACILITY_ADD_ON_SECURITY_ROOM", 775000),
		new Option("facility", "Лаунж", 0, "H2_FACILITY_ADD_ON_LOUNGE_1", 50000),
		new Option("facility", "Лаунж", 1, "H2_FACILITY_ADD_ON_LOUNGE_2", 185500),
		new Option("facility", "Лаунж", 2, "H2_FACILITY_ADD_ON_LOUNGE_3", 245000),
		new Option("facility", "Тонировка стёкол", 0, "H2_FACILITY_ADD_ON_PRIVACY_GLASS", 95000),
	};

	internal static readonly Listing[] Nightclubs =
	{
		new Listing("nightclub", 1, 11, "MP_NCLU_1", "La Mesa Nightclub", "MP_NCLUDES_1", "MP_CLUB0", 1500000, "BB_NIGHTCLUB_PROPERTY_LA_MESA_WAREHOUSE", 756.989f, -1332.463f, 26.2802f),
		new Listing("nightclub", 2, 12, "MP_NCLU_2", "Mission Row Nightclub", "MP_NCLUDES_2", "MP_CLUB1", 1440000, "BB_NIGHTCLUB_PROPERTY_MISSION_ROW_BUILDING", 345.2846f, -977.7734f, 29.4634f),
		new Listing("nightclub", 3, 13, "MP_NCLU_3", "Strawberry Nightclub", "MP_NCLUDES_3", "MP_CLUB2", 1525000, "BB_NIGHTCLUB_PROPERTY_STRAWBERRY_WAREHOUSE", -120.798f, -1260.488f, 28.3088f),
		new Listing("nightclub", 4, 14, "MP_NCLU_4", "West Vinewood Nightclub", "MP_NCLUDES_4", "MP_CLUB3", 1700000, "BB_NIGHTCLUB_PROPERTY_WEST_VINEWOOD_BUILDING", 5.667f, 221.309f, 106.7566f),
		new Listing("nightclub", 5, 15, "MP_NCLU_5", "Cypress Flats Nightclub", "MP_NCLUDES_5", "MP_CLUB4", 1370000, "BB_NIGHTCLUB_PROPERTY_CYPRESS_FLATS_WAREHOUSE", 871.312f, -2099.551f, 29.4768f),
		new Listing("nightclub", 6, 16, "MP_NCLU_6", "LSIA Nightclub", "MP_NCLUDES_6", "MP_CLUB5", 1135000, "BB_NIGHTCLUB_PROPERTY_LSIA_WAREHOUSE", -676.6141f, -2458.2104f, 12.9444f),
		new Listing("nightclub", 7, 17, "MP_NCLU_7", "Elysian Island Nightclub", "MP_NCLUDES_7", "MP_CLUB6", 1080000, "BB_NIGHTCLUB_PROPERTY_ELYSIAN_ISLAND_WAREHOUSE", 195.416f, -3167.381f, 4.7903f),
		new Listing("nightclub", 8, 18, "MP_NCLU_8", "Downtown Vinewood Nightclub", "MP_NCLUDES_8", "MP_CLUB7", 1670000, "BB_NIGHTCLUB_PROPERTY_DOWNTOWN_VINEWOOD", 371.0099f, 252.2451f, 103.0081f),
		new Listing("nightclub", 9, 19, "MP_NCLU_9", "Del Perro Nightclub", "MP_NCLUDES_9", "MP_CLUB8", 1645000, "BB_NIGHTCLUB_PROPERTY_DEL_PERRO_BUILDING", -1285.0198f, -652.3701f, 25.6332f),
		new Listing("nightclub", 10, 20, "MP_NCLU_10", "Vespucci Canals Nightclub", "MP_NCLUDES_10", "MP_CLUB9", 1320000, "BB_NIGHTCLUB_PROPERTY_VESPUCCI_CANALS_BUILDING", -1174.5742f, -1153.4714f, 4.6582f),
	};

	internal static readonly Option[] NightclubOptions =
	{
		new Option("nightclub", "Стиль", 0, "BB_NIGHTCLUB_PROPERTY_STYLE_1_RENOVATION_ONLY", 175000),
		new Option("nightclub", "Стиль", 1, "BB_NIGHTCLUB_PROPERTY_STYLE_2", 225000),
		new Option("nightclub", "Стиль", 2, "BB_NIGHTCLUB_PROPERTY_STYLE_3", 300000),
		new Option("nightclub", "Освещение", 0, "BB_NIGHTCLUB_PROPERTY_LIGHTING_DEFAULT_RENOVATION_ONLY", 35000),
		new Option("nightclub", "Освещение", 1, "BB_NIGHTCLUB_PROPERTY_LIGHTING_LED_TUBES", 88000),
		new Option("nightclub", "Освещение", 2, "BB_NIGHTCLUB_PROPERTY_LIGHTING_GEOMETRIC", 140000),
		new Option("nightclub", "Освещение", 3, "BB_NIGHTCLUB_PROPERTY_LIGHTING_RIBBON", 217500),
		new Option("nightclub", "Освещение", 4, "BB_NIGHTCLUB_PROPERTY_LIGHTING_LASER_SHOW", 295000),
		new Option("nightclub", "Сухой лёд", 1, "BB_NIGHTCLUB_PROPERTY_DRY_ICE", 345000),
		new Option("nightclub", "Танцоры", 1, "DANCERS_STYLE_1+FEMALE", 213500),
		new Option("nightclub", "Танцоры", 2, "DANCERS_STYLE_1+MALE", 213500),
		new Option("nightclub", "Танцоры", 3, "DANCERS_STYLE_1+MIXED", 233500),
		new Option("nightclub", "Танцоры", 4, "DANCERS_STYLE_2+FEMALE", 220000),
		new Option("nightclub", "Танцоры", 5, "DANCERS_STYLE_2+MALE", 220000),
		new Option("nightclub", "Танцоры", 6, "DANCERS_STYLE_2+MIXED", 240000),
		new Option("nightclub", "Танцоры", 7, "DANCERS_STYLE_3+FEMALE", 235000),
		new Option("nightclub", "Танцоры", 8, "DANCERS_STYLE_3+MALE", 235000),
		new Option("nightclub", "Танцоры", 9, "DANCERS_STYLE_3+MIXED", 255000),
		new Option("nightclub", "Этаж склада", 1, "BB_NIGHTCLUB_PROPERTY_WAREHOUSE_B2", 395000),
		new Option("nightclub", "Этаж склада", 2, "BB_NIGHTCLUB_PROPERTY_WAREHOUSE_B3", 414750),
		new Option("nightclub", "Этаж склада", 3, "BB_NIGHTCLUB_PROPERTY_WAREHOUSE_B4", 435500),
		new Option("nightclub", "Этаж склада", 4, "BB_NIGHTCLUB_PROPERTY_WAREHOUSE_B5", 457300),
		new Option("nightclub", "Этаж гаража", 1, "BB_NIGHTCLUB_PROPERTY_GARAGE_B2", 140000),
		new Option("nightclub", "Этаж гаража", 2, "BB_NIGHTCLUB_PROPERTY_GARAGE_B3", 147000),
		new Option("nightclub", "Этаж гаража", 3, "BB_NIGHTCLUB_PROPERTY_GARAGE_B4", 154350),
		new Option("nightclub", "Название клуба", 0, "BB_NIGHTCLUB_PROPERTY_NAME_OMEGA_RENOVATION_PRICE", 33500),
		new Option("nightclub", "Название клуба", 1, "BB_NIGHTCLUB_PROPERTY_NAME_GEFANGIS_RENOVATION_PRICE", 33500),
		new Option("nightclub", "Название клуба", 2, "BB_NIGHTCLUB_PROPERTY_NAME_PARADISE_RENOVATION_PRICE", 33500),
		new Option("nightclub", "Название клуба", 3, "BB_NIGHTCLUB_PROPERTY_NAME_STUDIO_LOS_SANTOS_RENOVATION_PRICE", 33500),
		new Option("nightclub", "Название клуба", 4, "BB_NIGHTCLUB_PROPERTY_NAME_MAISONETTE_LOS_SANTOS_RENOVATION_PRICE", 33500),
		new Option("nightclub", "Название клуба", 5, "BB_NIGHTCLUB_PROPERTY_NAME_THE_PALACE_RENOVATION_PRICE", 33500),
		new Option("nightclub", "Название клуба", 6, "BB_NIGHTCLUB_PROPERTY_NAME_GALAXY_RENOVATION_PRICE", 33500),
		new Option("nightclub", "Название клуба", 7, "BB_NIGHTCLUB_PROPERTY_NAME_TECHNOLOGIE_RENOVATION_PRICE", 33500),
		new Option("nightclub", "Название клуба", 8, "BB_NIGHTCLUB_PROPERTY_NAME_TONYS_FUN_HOUSE_RENOVATION_PRICE", 33500),

		new Option("nightclub", "DJ (Dixon / Tale Of Us / Black Madonna)", 0, "BB_NIGHTCLUB_APP_INITIAL_DJ_COST_*", 100000, false),
		new Option("nightclub", "Апгрейд: персонал", 0, "BB_NIGHTCLUB_APP_STAFF_UPGRADE_COST", 475000, false),
		new Option("nightclub", "Апгрейд: охрана", 0, "BB_NIGHTCLUB_APP_SECURITY_UPGRADE_COST", 695000, false),
		new Option("nightclub", "Апгрейд: оборудование", 0, "BB_NIGHTCLUB_APP_EQUIPMENT_UPGRADE_COST", 1425000, false),
		new Option("nightclub", "Техник склада", 1, "BB_NIGHTCLUB_APP_WAREHOUSE_TECH_2_COST", 141000, false),
		new Option("nightclub", "Техник склада", 2, "BB_NIGHTCLUB_APP_WAREHOUSE_TECH_3_COST", 184500, false),
		new Option("nightclub", "Техник склада", 3, "BB_NIGHTCLUB_APP_WAREHOUSE_TECH_4_COST", 240500, false),
		new Option("nightclub", "Техник склада", 4, "BB_NIGHTCLUB_APP_WAREHOUSE_TECH_5_COST", 312000, false),
	};

	internal static readonly Listing[] Arcades =
	{
		new Listing("arcade", 1, 61, "MP_ARC_1", "Pixel Pete's - Paleto Bay", "MP_ARC_1S", "MP_ARC0", 1235000, "CH_ARCADE_PALETOBAY_SALE_PRICE", -247.6898f, 6212.915f, 30.944f),
		new Listing("arcade", 2, 62, "MP_ARC_2", "Wonderama - Grapeseed", "MP_ARC_2S", "MP_ARC1", 1565000, "CH_ARCADE_GRAPESEED_SALE_PRICE", 1695.1714f, 4785.1177f, 40.9847f),
		new Listing("arcade", 3, 63, "MP_ARC_3", "Warehouse - Davis", "MP_ARC_3S", "MP_ARC2", 2135000, "CH_ARCADE_DAVIS_SALE_PRICE", -116.3816f, -1772.1368f, 28.8592f),
		new Listing("arcade", 4, 64, "MP_ARC_4", "Eight-Bit - Vinewood", "MP_ARC_4S", "MP_ARC3", 2530000, "CH_ARCADE_WESTVINEWOOD_SALE_PRICE", -599.5152f, 279.6308f, 81.074f),
		new Listing("arcade", 5, 65, "MP_ARC_5", "Insert Coin - Rockford Hills", "MP_ARC_5S", "MP_ARC4", 2345000, "CH_ARCADE_ROCKFORDHILLS_SALE_PRICE", -1273.2231f, -304.1054f, 37.2289f),
		new Listing("arcade", 6, 66, "MP_ARC_6", "Videogeddon - La Mesa", "MP_ARC_6S", "MP_ARC5", 1875000, "CH_ARCADE_LAMESA_SALE_PRICE", 758.3455f, -815.9312f, 25.2905f),
	};

	internal static readonly Option[] ArcadeOptions =
	{
		new Option("arcade", "Пол", 0, "CH_ARCADE_FLOOR_NONE_RENOVATION_SALE_PRICE", 50000),
		new Option("arcade", "Пол", 1, "CH_ARCADE_FLOOR_1_SALE_PRICE", 78000),
		new Option("arcade", "Пол", 2, "CH_ARCADE_FLOOR_2_SALE_PRICE", 86000),
		new Option("arcade", "Пол", 3, "CH_ARCADE_FLOOR_3_SALE_PRICE", 94500),
		new Option("arcade", "Пол", 4, "CH_ARCADE_FLOOR_4_SALE_PRICE", 104500),
		new Option("arcade", "Пол", 5, "CH_ARCADE_FLOOR_5_SALE_PRICE", 117000),
		new Option("arcade", "Пол", 6, "CH_ARCADE_FLOOR_6_SALE_PRICE", 132000),
		new Option("arcade", "Пол", 7, "CH_ARCADE_FLOOR_7_SALE_PRICE", 148000),
		new Option("arcade", "Пол", 8, "CH_ARCADE_FLOOR_8_SALE_PRICE", 165000),
		new Option("arcade", "Стиль", 0, "CH_ARCADE_STYLE_RETRO_RENOVATION_SALE_PRICE", 175000),
		new Option("arcade", "Стиль", 1, "CH_ARCADE_STYLE_MIRRORED_SALE_PRICE", 290000),
		new Option("arcade", "Стиль", 2, "CH_ARCADE_STYLE_HIPSTER_SALE_PRICE", 470000),
		new Option("arcade", "Роспись", 0, "CH_ARCADE_MURAL_NONE_RENOVATION_SALE_PRICE", 25000),
		new Option("arcade", "Роспись", 1, "CH_ARCADE_MURAL_1_SALE_PRICE", 50500),
		new Option("arcade", "Роспись", 2, "CH_ARCADE_MURAL_2_SALE_PRICE", 56000),
		new Option("arcade", "Роспись", 3, "CH_ARCADE_MURAL_3_SALE_PRICE", 61500),
		new Option("arcade", "Роспись", 4, "CH_ARCADE_MURAL_4_SALE_PRICE", 68000),
		new Option("arcade", "Роспись", 5, "CH_ARCADE_MURAL_5_SALE_PRICE", 76000),
		new Option("arcade", "Роспись", 6, "CH_ARCADE_MURAL_6_SALE_PRICE", 86000),
		new Option("arcade", "Роспись", 7, "CH_ARCADE_MURAL_7_SALE_PRICE", 96000),
		new Option("arcade", "Роспись", 8, "CH_ARCADE_MURAL_8_SALE_PRICE", 107500),
		new Option("arcade", "Личные комнаты", 1, "CH_ARCADE_QUARTERS_SALE_PRICE", 150000),
		new Option("arcade", "Гараж", 1, "CH_ARCADE_GARAGE_SALE_PRICE", 215000),
		new Option("arcade", "Неон", 0, "CH_ARCADE_NEON_NONE_RENOVATION_SALE_PRICE", 50000),
		new Option("arcade", "Неон", 1, "CH_ARCADE_NEON_1_SALE_PRICE", 107500),
		new Option("arcade", "Неон", 2, "CH_ARCADE_NEON_2_SALE_PRICE", 128000),
		new Option("arcade", "Неон", 3, "CH_ARCADE_NEON_3_SALE_PRICE", 149000),
		new Option("arcade", "Неон", 4, "CH_ARCADE_NEON_4_SALE_PRICE", 171000),
		new Option("arcade", "Неон", 5, "CH_ARCADE_NEON_5_SALE_PRICE", 201000),
		new Option("arcade", "Неон", 6, "CH_ARCADE_NEON_6_SALE_PRICE", 240500),
		new Option("arcade", "Неон", 7, "CH_ARCADE_NEON_7_SALE_PRICE", 280000),
		new Option("arcade", "Неон", 8, "CH_ARCADE_NEON_8_SALE_PRICE", 320000),
		new Option("arcade", "Табло рекордов", 1, "CH_ARCADE_HIGHSCORE_SALE_PRICE", 295000),
		new Option("arcade", "Master Control Terminal", 0, "CH_ARCADE_UPGRADE_CONTROL_SALE_PRICE", 1740000, false),
		new Option("arcade", "Master Control Terminal (при особом условии func_7108)", 0, "266848040 (хэш)", 500000, false),
		new Option("arcade", "Дрон-станция", 0, "CH_ARCADE_UPGRADE_DRONE_SALE_PRICE", 1460000, false),
	};

	internal static readonly Listing[] AutoShops =
	{
		new Listing("auto_shop", 1, 71, "AUT_SHP_NME_1", "La Mesa", "MP_AUT_1S", "MP_AUTOSHOP0", 1920000, "TUNER_AUTOSHOP_SALE_LA_MESA", 759.8774f, -677.6455f, 27.8356f),
		new Listing("auto_shop", 2, 72, "AUT_SHP_NME_2", "Strawberry", "MP_AUT_2S", "MP_AUTOSHOP1", 1705000, "TUNER_AUTOSHOP_SALE_STRAWBERRY", -147.1386f, -1341.7018f, 28.9145f),
		new Listing("auto_shop", 3, 73, "AUT_SHP_NME_3", "Burton", "MP_AUT_3S", "MP_AUTOSHOP2", 1830000, "TUNER_AUTOSHOP_SALE_BURTON", -171.7504f, -33.8705f, 51.256f),
		new Listing("auto_shop", 4, 74, "AUT_SHP_NME_4", "Rancho", "MP_AUT_4S", "MP_AUTOSHOP3", 1750000, "TUNER_AUTOSHOP_SALE_RANCHO", 233.9541f, -1873.8497f, 25.5283f),
		new Listing("auto_shop", 5, 75, "AUT_SHP_NME_5", "Mission Row", "MP_AUT_5S", "MP_AUTOSHOP4", 1670000, "TUNER_AUTOSHOP_SALE_MISSION_ROW", 489.2497f, -894.8347f, 24.7408f),
	};

	internal static readonly Option[] AutoShopOptions =
	{
		new Option("auto_shop", "Стиль", 0, "TUNER_AUTOSHOP_SALE_STYLE_NAKED", 250000),
		new Option("auto_shop", "Стиль", 1, "TUNER_AUTOSHOP_SALE_STYLE_CLEAN_LIGHT", 265000),
		new Option("auto_shop", "Стиль", 2, "TUNER_AUTOSHOP_SALE_STYLE_CLEAN_DARK", 275000),
		new Option("auto_shop", "Стиль", 3, "TUNER_AUTOSHOP_SALE_STYLE_CLEAN_MID", 285000),
		new Option("auto_shop", "Стиль", 4, "TUNER_AUTOSHOP_SALE_STYLE_NOSTALGIA", 325000),
		new Option("auto_shop", "Стиль", 5, "TUNER_AUTOSHOP_SALE_STYLE_AMERICANA", 340000),
		new Option("auto_shop", "Стиль", 6, "TUNER_AUTOSHOP_SALE_STYLE_SUPER_CARS", 360000),
		new Option("auto_shop", "Стиль", 7, "TUNER_AUTOSHOP_SALE_STYLE_WILDSTYLE", 425000),
		new Option("auto_shop", "Стиль", 8, "TUNER_AUTOSHOP_SALE_STYLE_GAMING", 450000),
		new Option("auto_shop", "Оттенок", 0, "TUNER_AUTOSHOP_SALE_TINT_1", 187500),
		new Option("auto_shop", "Оттенок", 1, "TUNER_AUTOSHOP_SALE_TINT_2", 187500),
		new Option("auto_shop", "Оттенок", 2, "TUNER_AUTOSHOP_SALE_TINT_3", 187500),
		new Option("auto_shop", "Оттенок", 3, "TUNER_AUTOSHOP_SALE_TINT_4", 187500),
		new Option("auto_shop", "Оттенок", 4, "TUNER_AUTOSHOP_SALE_TINT_5", 187500),
		new Option("auto_shop", "Оттенок", 5, "TUNER_AUTOSHOP_SALE_TINT_6", 187500),
		new Option("auto_shop", "Оттенок", 6, "TUNER_AUTOSHOP_SALE_TINT_7", 187500),
		new Option("auto_shop", "Оттенок", 7, "TUNER_AUTOSHOP_SALE_TINT_8", 187500),
		new Option("auto_shop", "Оттенок", 8, "TUNER_AUTOSHOP_SALE_TINT_9", 187500),
		new Option("auto_shop", "Эмблема", 0, "TUNER_AUTOSHOP_SALE_EMBLEM_CREW", 115000),
		new Option("auto_shop", "Эмблема", 1, "TUNER_AUTOSHOP_SALE_EMBLEM_HOT_ROD", 25000),
		new Option("auto_shop", "Эмблема", 2, "TUNER_AUTOSHOP_SALE_EMBLEM_AMERICANA", 62000),
		new Option("auto_shop", "Эмблема", 3, "TUNER_AUTOSHOP_SALE_EMBLEM_EURO", 68500),
		new Option("auto_shop", "Эмблема", 4, "TUNER_AUTOSHOP_SALE_EMBLEM_MODERN", 75500),
		new Option("auto_shop", "Эмблема", 5, "TUNER_AUTOSHOP_SALE_EMBLEM_JPN", 85000),
		new Option("auto_shop", "Эмблема", 6, "TUNER_AUTOSHOP_SALE_EMBLEM_WILDSTYLE", 94500),
		new Option("auto_shop", "Эмблема", 7, "TUNER_AUTOSHOP_SALE_EMBLEM_JOYSTICK", 104500),
		new Option("auto_shop", "Название команды", 1, "TUNER_AUTOSHOP_SALE_CREW_NAME", 50000),
		new Option("auto_shop", "Сотрудник 1", 1, "TUNER_AUTOSHOP_SALE_STAFF_MEMBER1", 385000),
		new Option("auto_shop", "Сотрудник 2", 1, "TUNER_AUTOSHOP_SALE_STAFF_MEMBER2", 385000),
		new Option("auto_shop", "Второй подъёмник", 1, "TUNER_AUTOSHOP_SALE_ADDON_CARLIFT", 650000),
		new Option("auto_shop", "Жилые комнаты", 1, "TUNER_AUTOSHOP_SALE_ADDON_QUARTERS", 340000),
	};

	internal static readonly Listing[] SalvageYards =
	{
		new Listing("salvage_yard", 1, 103, "SVG_NME_1", "Paleto Bay", "MP_SVG_1S", "MP_SALVAGEYARD0", 1620000, "XM23_SALVAGE_SALE_PALETO_BAY", -193.2813f, 6267.329f, 30.4893f),
		new Listing("salvage_yard", 2, 104, "SVG_NME_2", "Sandy Shores", "MP_SVG_2S", "MP_SALVAGEYARD1", 2030000, "XM23_SALVAGE_SALE_SANDY_SHORES", 2512.0012f, 4109.33f, 37.5838f),
		new Listing("salvage_yard", 3, 105, "SVG_NME_3", "La Puerta", "MP_SVG_3S", "MP_SALVAGEYARD2", 2690000, "XM23_SALVAGE_SALE_LA_PUERTA", -511.7725f, -1737.2125f, 18.0437f),
		new Listing("salvage_yard", 4, 106, "SVG_NME_4", "Strawberry", "MP_SVG_4S", "MP_SALVAGEYARD3", 2570000, "XM23_SALVAGE_SALE_STRAWBERRY", -15.444f, -1308.7445f, 28.2586f),
		new Listing("salvage_yard", 5, 107, "SVG_NME_5", "Murrieta Heights", "MP_SVG_5S", "MP_SALVAGEYARD4", 2420000, "XM23_SALVAGE_SALE_MURIETTA_HEIGHTS", 1192.984f, -1261.5209f, 34.191f),
	};

	internal static readonly Option[] SalvageOptions =
	{
		new Option("salvage_yard", "Оттенок", 0, "XM23_SALVAGE_SALE_TINT_1", 75000),
		new Option("salvage_yard", "Оттенок", 1, "XM23_SALVAGE_SALE_TINT_2", 75000),
		new Option("salvage_yard", "Оттенок", 2, "XM23_SALVAGE_SALE_TINT_3", 75000),
		new Option("salvage_yard", "Оттенок", 3, "XM23_SALVAGE_SALE_TINT_4", 75000),
		new Option("salvage_yard", "Оттенок", 4, "XM23_SALVAGE_SALE_TINT_5", 75000),
		new Option("salvage_yard", "Оттенок", 5, "XM23_SALVAGE_SALE_TINT_6", 75000),
		new Option("salvage_yard", "Оттенок", 6, "XM23_SALVAGE_SALE_TINT_7", 75000),
		new Option("salvage_yard", "Оттенок", 7, "XM23_SALVAGE_SALE_TINT_8", 75000),
		new Option("salvage_yard", "Оттенок", 8, "XM23_SALVAGE_SALE_TINT_9", 75000),
		new Option("salvage_yard", "Торговые скидки", 1, "XM23_SALVAGE_SALE_UPGRADE_TRADE_RATES", 450000),
		new Option("salvage_yard", "Эвакуатор (новый)", 1, "XM23_SALVAGE_SALE_UPGRADE_TOW_TRUCK", 1100000),
		new Option("salvage_yard", "Эвакуатор (старый)", 2, "XM23_SALVAGE_SALE_UPGRADE_TOW_TRUCK_BEATER", 650000),
		new Option("salvage_yard", "Сейф в стене", 1, "XM23_SALVAGE_SALE_UPGRADE_WALL_SAFE", 750000),
		new Option("salvage_yard", "Доп. персонал", 1, "XM23_SALVAGE_SALE_UPGRADE_EXTRA_STAFF", 625000),
	};

	internal static readonly Listing[] BailOffices =
	{
		new Listing("bail_office", 1, 111, "BAOF_NME_1", "Mission Row", "MP_BAOF_1S", "MP_BAILOFFICE0", 2390000, "573921165 (хэш)", 485.851f, -940.951f, 26.065f),
		new Listing("bail_office", 2, 112, "BAOF_NME_2", "Downtown Vinewood", "MP_BAOF_2S", "MP_BAILOFFICE1", 2620000, "-924711470 (хэш)", 121.771f, 13.084f, 67.377f),
		new Listing("bail_office", 3, 113, "BAOF_NME_3", "Del Perro", "MP_BAOF_3S", "MP_BAILOFFICE2", 2350000, "1347709476 (хэш)", -1412.628f, -655.598f, 27.673f),
		new Listing("bail_office", 4, 114, "BAOF_NME_4", "Davis", "MP_BAOF_4S", "MP_BAILOFFICE3", 2000000, "2136633168 (хэш)", 128.04f, -1709.464f, 28.292f),
		new Listing("bail_office", 5, 115, "BAOF_NME_5", "Paleto Bay", "MP_BAOF_5S", "MP_BAILOFFICE4", 1650000, "546349826 (хэш)", -65.687f, 6506.795f, 30.621f),
	};

	internal static readonly Option[] BailOfficeOptions =
	{
		new Option("bail_office", "Стиль", 0, "-2128080428 (хэш)", 75000),
		new Option("bail_office", "Стиль", 1, "1914205105 (хэш)", 125000),
		new Option("bail_office", "Стиль", 2, "1675155250 (хэш)", 145000),
		new Option("bail_office", "Опция 0 (агент 1?)", 1, "-1914695487 (хэш)", 750000),
		new Option("bail_office", "Опция 1 (агент 2?)", 1, "-1086721164 (хэш)", 750000),
		new Option("bail_office", "Опция 2 (личные комнаты?)", 1, "-1259278154 (хэш)", 295000),
		new Option("bail_office", "Опция 3 (оружейный шкаф?)", 1, "-163840778 (хэш)", 175000),
		new Option("bail_office", "Опция 4 (фургон?)", 1, "556965664 (хэш)", 125000),
	};

	internal static readonly Listing GarmentFactory =
		new Listing("garment_factory", 1, 121, "HACKDEN_NME_1", "Garment Factory", "MP_HDEN_1", "MP_GARMENTFAC", 2350000, "HACKER24_HACKER_DEN_PROPERTY_SALE_GARMENT_FACTORY", 718.12f, -975.91f, 23.91f);

	internal static readonly Listing McKenzieHangar =
		new Listing("field_hangar", 1, 122, "FHAN_NME_1", "McKenzie Field Hangar", "MP_FHAN_1", "MP_MCKENZIE", 1475000, "HACKER24_FIELD_HANGAR_PROPERTY_SALE_MCKENZIE", 2150.57f, 4790.3f, 39.99f);

	internal static readonly Listing[] MoneyFronts =
	{
		new Listing("carwash", 1, 131, "CWAS_NME_1", "HANDS ON CAR WASH", "MP_HOCW_1", "MP_CARWASH", 1000000, "TYCOON25_CARWASH_SALE_PROPERTY", 26.3949f, -1409.8928f, 28.3349f),
		new Listing("helitours", 2, 132, "HELIT_NME_1", "HIGGINS HELITOURS", "MP_HH_1", "MP_HELITOURS", 900000, "TYCOON25_HELITOURS_SALE_PROPERTY", -753.86f, -1508.73f, 4.0207f),
		new Listing("smoke_shop", 3, 133, "WSHOP_NME_1", "SMOKE ON THE WATER", "MP_SOTW_1", "MP_WEEDSHOP", 850000, "TYCOON25_SMOKESHOP_SALE_PROPERTY", -1163.5983f, -1565.6835f, 3.4221f),
	};

	internal static readonly Option[] MoneyFrontOptions =
	{
		new Option("carwash", "Оттенок", 0, "TYCOON25_CARWASH_SALE_TINT_1", 1000),
		new Option("carwash", "Оттенок", 1, "TYCOON25_CARWASH_SALE_TINT_2..9", 10000),
		new Option("helitours", "Оттенок", 0, "TYCOON25_HELITOURS_SALE_TINT_1", 1000),
		new Option("helitours", "Оттенок", 1, "TYCOON25_HELITOURS_SALE_TINT_2..9", 10000),
		new Option("smoke_shop", "Оттенок", 0, "TYCOON25_SMOKESHOP_SALE_TINT_1", 1000),
		new Option("smoke_shop", "Оттенок", 1, "TYCOON25_SMOKESHOP_SALE_TINT_2..9", 10000),
	};

	internal static readonly Listing[] McFactories =
	{
		new Listing("mc_factory", 1, -1, "MP_BWH_METH_1", "Paleto Bay Meth Lab", "", "", 1024800, "BIKER_BUSINESS_PALETO_BAY_METH_LAB", 0f, 0f, 0f),
		new Listing("mc_factory", 2, -1, "MP_BWH_WEED_1", "Mount Chiliad Weed Farm", "", "", 805200, "BIKER_BUSINESS_PALETO_BAY_WEED_FARM", 0f, 0f, 0f),
		new Listing("mc_factory", 3, -1, "MP_BWH_CRACK_1", "Paleto Bay Cocaine Lockup", "", "", 1098000, "BIKER_BUSINESS_PALETO_BAY_COCAINE_LOCKUP", 0f, 0f, 0f),
		new Listing("mc_factory", 4, -1, "MP_BWH_CASH_1", "Paleto Bay Counterfeit Cash Factory", "", "", 951600, "BIKER_BUSINESS_PALETO_BAY_COUNTERFEIT_CASH_FACTOY", 0f, 0f, 0f),
		new Listing("mc_factory", 5, -1, "MP_BWH_FAKEID_1", "Paleto Bay Forgery Office", "", "", 732000, "BIKER_BUSINESS_PALETO_BAY_DOCUMENT_FORGERY_OFFICE", 0f, 0f, 0f),
		new Listing("mc_factory", 6, -1, "MP_BWH_METH_2", "El Burro Heights Meth Lab", "", "", 1729000, "BIKER_BUSINESS_CITY_METH_LAB", 0f, 0f, 0f),
		new Listing("mc_factory", 7, -1, "MP_BWH_WEED_2", "Downtown Vinewood Weed Farm", "", "", 1358500, "BIKER_BUSINESS_CITY_WEED_FARM", 0f, 0f, 0f),
		new Listing("mc_factory", 8, -1, "MP_BWH_CRACK_2", "Morningwood Cocaine Lockup", "", "", 1852500, "BIKER_BUSINESS_CITY_COCAINE_LOCKUP", 0f, 0f, 0f),
		new Listing("mc_factory", 9, -1, "MP_BWH_CASH_2", "Vespucci Canals Counterfeit Cash Factory", "", "", 1605500, "BIKER_BUSINESS_CITY_COUNTERFEIT_CASH_FACTOY", 0f, 0f, 0f),
		new Listing("mc_factory", 10, -1, "MP_BWH_FAKEID_2", "Textile City Forgery Office", "", "", 1235000, "BIKER_BUSINESS_CITY_DOCUMENT_FORGERY_OFFICE", 0f, 0f, 0f),
		new Listing("mc_factory", 11, -1, "MP_BWH_METH_3", "Senora Desert Meth Lab", "", "", 910000, "BIKER_BUSINESS_COUNTRYSIDE_METH_LAB", 0f, 0f, 0f),
		new Listing("mc_factory", 12, -1, "MP_BWH_WEED_3", "San Chianski Weed Farm", "", "", 715000, "BIKER_BUSINESS_COUNTRYSIDE_WEED_FARM", 0f, 0f, 0f),
		new Listing("mc_factory", 13, -1, "MP_BWH_CRACK_3", "Zancudo River Cocaine Lockup", "", "", 975000, "BIKER_BUSINESS_COUNTRYSIDE_COCAINE_LOCKUP", 0f, 0f, 0f),
		new Listing("mc_factory", 14, -1, "MP_BWH_CASH_3", "Senora Desert Counterfeit Cash Factory", "", "", 845000, "BIKER_BUSINESS_COUNTRYSIDE_COUNTERFEIT_CASH_FACTOY", 0f, 0f, 0f),
		new Listing("mc_factory", 15, -1, "MP_BWH_FAKEID_3", "Grapeseed Forgery Office", "", "", 650000, "BIKER_BUSINESS_COUNTRYSIDE_DOCUMENT_FORGERY_OFFICE", 0f, 0f, 0f),
		new Listing("mc_factory", 16, -1, "MP_BWH_METH_4", "Terminal Meth Lab", "", "", 1365000, "BIKER_BUSINESS_ELYSIAN_METH_LAB", 0f, 0f, 0f),
		new Listing("mc_factory", 17, -1, "MP_BWH_WEED_4", "Elysian Island Weed Farm", "", "", 1072500, "BIKER_BUSINESS_ELYSIAN_WEED_FARM", 0f, 0f, 0f),
		new Listing("mc_factory", 18, -1, "MP_BWH_CRACK_4", "Elysian Island Cocaine Lockup", "", "", 1462500, "BIKER_BUSINESS_ELYSIAN_COCAINE_LOCKUP", 0f, 0f, 0f),
		new Listing("mc_factory", 19, -1, "MP_BWH_CASH_4", "Cypress Flats Counterfeit Cash Factory", "", "", 1267500, "BIKER_BUSINESS_ELYSIAN_COUNTERFEIT_CASH_FACTOY", 0f, 0f, 0f),
		new Listing("mc_factory", 20, -1, "MP_BWH_FAKEID_4", "Elysian Island Forgery Office", "", "", 975000, "BIKER_BUSINESS_ELYSIAN_DOCUMENT_FORGERY_OFFICE", 0f, 0f, 0f),
	};

	internal static readonly Option[] McFactoryOptions =
	{
		new Option("mc_factory", "documents: оборудование", 0, "BIKER_FORGERY_BUSINESS_EQUIPMENT_UPGRADE", 550000, false),
		new Option("mc_factory", "documents: персонал", 1, "BIKER_FORGERY_BUSINESS_STAFF_UPGRADE", 195000, false),
		new Option("mc_factory", "documents: охрана", 2, "BIKER_FORGERY_BUSINESS_SECURITY_UPGRADE", 285000, false),
		new Option("mc_factory", "cash: оборудование", 0, "BIKER_COUNTERFEITBUSINESS_EQUIPMENT_UPGRADE", 880000, false),
		new Option("mc_factory", "cash: персонал", 1, "BIKER_COUNTERFEITBUSINESS_STAFF_UPGRADE", 273000, false),
		new Option("mc_factory", "cash: охрана", 2, "BIKER_COUNTERFEITBUSINESS_SECURITY_UPGRADE", 456000, false),
		new Option("mc_factory", "coke: оборудование", 0, "BIKER_COCAINE_BUSINESS_EQUIPMENT_UPGRADE", 935000, false),
		new Option("mc_factory", "coke: персонал", 1, "BIKER_COCAINE_BUSINESS_STAFF_UPGRADE", 390000, false),
		new Option("mc_factory", "coke: охрана", 2, "BIKER_COCAINE_BUSINESS_SECURITY_UPGRADE", 570000, false),
		new Option("mc_factory", "meth: оборудование", 0, "BIKER_METH_BUSINESS_EQUIPMENT_UPGRADE", 1100000, false),
		new Option("mc_factory", "meth: персонал", 1, "BIKER_METH_BUSINESS_STAFF_UPGRADE", 331500, false),
		new Option("mc_factory", "meth: охрана", 2, "BIKER_METH_BUSINESS_SECURITY_UPGRADE", 513000, false),
		new Option("mc_factory", "weed: оборудование", 0, "BIKER_WEED_BUSINESS_EQUIPMENT_UPGRADE", 990000, false),
		new Option("mc_factory", "weed: персонал", 1, "BIKER_WEED_BUSINESS_STAFF_UPGRADE", 273000, false),
		new Option("mc_factory", "weed: охрана", 2, "BIKER_WEED_BUSINESS_SECURITY_UPGRADE", 313500, false),
	};
}
