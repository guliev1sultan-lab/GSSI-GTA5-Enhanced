using System;
using System.Collections.Generic;
using System.Globalization;

namespace GssiLife;

public static class CargoCore
{
	public const string JobsKey = "ceo.stat.jobs";

	public const float ArmorDamageScale = 0.08f;

	public const float PlainDamageScale = 0.2f;

	public const float TugUpgradeSpeed = 150f;

	public const int MaxWarehouses = 5;

	public const long StaffSourceCost = 7500L;

	public const int StaffSourceMs = 2880000;

	public const int BuyVariants = 20;

	public const int SaleVariants = 14;

	public const float RaidStockShare = 0.7f;

	public const float RaidLossShare = 0.25f;

	public const int SpecialSourcesNeeded = 20;

	public const int GoodsTypes = 11;

	public static readonly string[] Names = new string[22]
	{
		"Convenience Store Lockup", "Celltowa Unit", "White Widow Garage", "Pacific Bait Storage", "Pier 400 Utility Building", "Foreclosed Garage", "GEE Warehouse", "Derriere Lingerie Backlot", "Fridgit Annexe", "Discount Retail Unit",
		"Disused Factory Outlet", "LS Marine Building 3", "Old Power Station", "Railyard Warehouse", "Wholesale Furniture", "West Vinewood Backlot", "Xero Gas Factory", "Logistics Depot", "Bilgeco Warehouse", "Walker & Sons Warehouse",
		"Cypress Warehouses", "Darnell Bros Warehouse"
	};

	public static readonly string[] Areas = new string[22]
	{
		"Rancho", "La Mesa", "La Puerta", "Elysian Island", "Elysian Island", "West Vinewood", "El Burro Heights", "Del Perro", "La Puerta", "Downtown Vinewood",
		"Strawberry", "Elysian Island", "Rancho", "La Mesa", "Cypress Flats", "West Vinewood", "LSIA", "La Mesa", "LSIA", "Banning",
		"Cypress Flats", "La Mesa"
	};

	public static readonly long[] Prices = new long[22]
	{
		250000L, 318000L, 360000L, 376000L, 392000L, 400000L, 880000L, 902000L, 925000L, 948000L,
		971000L, 994000L, 1000000L, 1017000L, 1900000L, 2135000L, 2365000L, 2600000L, 2825000L, 3040000L,
		3265000L, 3500000L
	};

	public static readonly int[] GameId = new int[22]
	{
		4, 3, 2, 1, 9, 5, 10, 7, 13, 15,
		14, 11, 21, 12, 18, 20, 6, 16, 8, 22,
		19, 17
	};

	private static readonly string[] MarkerArea = new string[22]
	{
		"elysian_island_2", "la_puerta_1", "la_mesa_1", "rancho_1", "west_vinewood_1", "lsia_1", "del_perro_1", "lsia_2", "elysian_island_1", "elburroheight_1",
		"elysian_island_3", "la_mesa_2", "maze_bank_arena_1", "strawberry_1", "downtn_vine_1", "la_mesa_3", "la_mesa_4", "cypress_flats_2", "cypress_flats_3", "vinewood_1",
		"rancho_2", "banning_1"
	};

	public static readonly string[] VehicleMapMarker = new string[9] { "imp_mapmarker_lamesa", "imp_mapmarker_elburroheights", "imp_mapmarker_elysianisland", "imp_mapmarker_lsia_01", "imp_mapmarker_lsia_02", "imp_mapmarker_davis", "imp_mapmarker_cypressflats", "imp_mapmarker_lapuerta", "imp_mapmarker_murrietaheights" };

	public static readonly long[][] UpgradePrice = new long[3][]
	{
		new long[2] { 230000L, 95000L },
		new long[2] { 190000L, 300000L },
		new long[2] { 265000L, 170000L }
	};

	public static readonly string[] UpgradeCategoryLabel = new string[3] { "WAR_VEH_MENUI2", "WAR_VEH_MENUI3", "WAR_VEH_MENUI1" };

	public static readonly string[] UpgradeCategoryName = new string[3] { "Грузовик доставки", "Самолёты доставки", "Катер доставки" };

	public static readonly string[][] UpgradeLabel = new string[3][]
	{
		new string[2] { "WAR_BOAT_UP_1", "WAR_TRUCK_UP_2" },
		new string[2] { "WAR_BOAT_UP_1", "WAR_PLANE_UP_2" },
		new string[2] { "WAR_BOAT_UP_1", "WAR_BOAT_UP_2" }
	};

	public static readonly string[][] UpgradeName = new string[3][]
	{
		new string[2] { "Броня", "Пулестойкие шины" },
		new string[2] { "Броня", "Улучшенная глушилка" },
		new string[2] { "Броня", "Увеличение скорости" }
	};

	public static readonly string[][] UpgradeHelpLabel = new string[3][]
	{
		new string[2] { "WAR_VEH_DES_I1", "WAR_VEH_DES_I2" },
		new string[2] { "WAR_VEH_DES_I3", "WAR_VEH_DES_I4" },
		new string[2] { "WAR_VEH_DES_I5", "WAR_VEH_DES_I6" }
	};

	public static readonly float[][] WorkbenchProp = new float[3][]
	{
		new float[4] { 1100.6f, -3102.135f, -40.0007f, -180f },
		new float[4] { 1050.281f, -3094.157f, -40.0207f, 0f },
		new float[4] { 996.5728f, -3099.166f, -40.0206f, 90f }
	};

	public static readonly float[][] WorkbenchSpot = new float[3][]
	{
		new float[3] { 1100.1531f, -3101.792f, -39.99993f },
		new float[3] { 1049.8516f, -3094.4429f, -39.999935f },
		new float[3] { 997.0019f, -3099.545f, -39.999886f }
	};

	public static readonly int[] Capacity = new int[3] { 16, 42, 111 };

	public static readonly string[] SizeNames = new string[3] { "малый", "средний", "большой" };

	public static readonly long[] SourceCost = new long[3] { 2000L, 8000L, 18000L };

	private static readonly int[] BuyGlobalLocs = new int[20]
	{
		0, 1, 2, 3, 4, 5, 11, 12, 18, 19,
		20, 21, 22, 23, 24, 45, 46, 47, 48, 49
	};

	private static readonly int[] BuyFixedBase = new int[20]
	{
		-1, -1, -1, -1, 6, -1, 25, -1, 13, 30,
		-1, -1, 35, -1, 40, 50, -1, 55, 60, -1
	};

	private static readonly string[] SpecialCall = new string[6] { "EXCAL_EGG", "EXCAL_GOLD", "EXCAL_DIAM", "EXCAL_SASQ", "EXCAL_REEL", "EXCAL_WATCH" };

	public static readonly string[] SpecialNames = new string[6] { "Ornamental Egg", "Golden Minigun", "Large Diamond", "Rare Hide", "Film Reel", "Rare Pocket Watch" };

	public static readonly string[] SpecialLabels = new string[6] { "BYCB_EGG", "BYCB_MGUN", "BYCB_DMND", "BYCB_SASHDE", "BYCB_FREEL", "BYCB_WATCH" };

	public static readonly long[] SpecialValues = new long[6] { 125000L, 115000L, 135000L, 105000L, 95000L, 150000L };

	public static readonly long[] SpecialCosts = new long[6] { 25000L, 23000L, 27000L, 21000L, 19000L, 30000L };

	public static readonly string[] GoodsNames = new string[11]
	{
		"Медикаменты", "Алкоголь и табак", "Предметы искусства", "Электроника", "Оружие и боеприпасы", "Наркотики", "Драгоценные камни", "Материалы животных", "Контрафакт", "Ювелирные изделия",
		"Слитки"
	};

	private static readonly string[] SwagGroups = new string[14]
	{
		"Swag_Silver", "Swag_Pills", "Swag_Med", "Swag_JewelWatch", "Swag_Ivory", "Swag_Guns", "Swag_Gems", "Swag_Furcoats", "Swag_electronic", "Swag_DrugStatue",
		"Swag_DrugBags", "Swag_Counterfeit", "Swag_Booze_cigs", "Swag_Art"
	};

	private static readonly int[][] TypeGroups;

	internal static int CommitStockChange(BusinessState warehouse, int change, Action save)
	{
		int stock = warehouse.Stock;
		int num = (warehouse.Stock = Math.Max(0, Math.Min(Capacity[SizeOf(warehouse.Location)], stock + change)));
		try
		{
			save();
		}
		catch
		{
			warehouse.Stock = stock;
			throw;
		}
		return num - stock;
	}

	internal static bool TryOrderStaff(PlayerState state, BusinessState warehouse, Action save)
	{
		if (warehouse == null || !warehouse.Owned || warehouse.Location < 0 || warehouse.Location >= Prices.Length || warehouse.Stock >= Capacity[SizeOf(warehouse.Location)] || !BusinessBank.Need("ceo_office", 7500) || state.Bank < 7500)
		{
			return false;
		}
		string key = "cargo.staff." + warehouse.Location;
		if (state.Data.ContainsKey(key))
		{
			return false;
		}
		state.Data.Add(key, 2880000.ToString(CultureInfo.InvariantCulture));
		try
		{
			save();
		}
		catch
		{
			state.Data.Remove(key);
			throw;
		}
		GssiLedger.Expense("ceo_office", 7500L, "Закупка: сотрудники за спецгрузом");
		return true;
	}

	internal static int DeliverStaffOrder(PlayerState state, BusinessState warehouse, int crates, Action save)
	{
		string key = "cargo.staff." + warehouse.Location;
		if (!state.Data.TryGetValue(key, out var value))
		{
			return 0;
		}
		string value2;
		bool flag = state.Data.TryGetValue("cargo.mixed.unlocked", out value2);
		int stock = warehouse.Stock;
		warehouse.Stock = AddCrates(stock, crates, SizeOf(warehouse.Location));
		state.Data.Remove(key);
		state.Data["cargo.mixed.unlocked"] = "1";
		try
		{
			save();
		}
		catch
		{
			state.Data[key] = value;
			if (flag)
			{
				state.Data["cargo.mixed.unlocked"] = value2;
			}
			else
			{
				state.Data.Remove("cargo.mixed.unlocked");
			}
			warehouse.Stock = stock;
			throw;
		}
		return warehouse.Stock - stock;
	}

	internal static bool TryPurchase(PlayerState state, int location, Action save)
	{
		if (location < 0 || location >= Prices.Length || state.Bank < Prices[location])
		{
			return false;
		}
		int num = 0;
		foreach (BusinessState value in state.Businesses.Values)
		{
			if (value.Owned && value.Category == "cargo_wh")
			{
				num++;
			}
		}
		if (num >= 5)
		{
			return false;
		}
		PropertyOffer propertyOffer = new PropertyOffer();
		propertyOffer.Id = "cargo_" + location;
		propertyOffer.Category = "cargo_wh";
		propertyOffer.Location = location;
		propertyOffer.BasePrice = Prices[location];
		propertyOffer.Exclusive = false;
		PropertyOffer offer = propertyOffer;
		PurchaseOptions options = new PurchaseOptions();
		return Market.CommitPurchase(state, offer, options, Market.Quote(state, offer, options, null), delegate(BusinessState b)
		{
			b.Stock = 0;
		}, save) != null;
	}

	public static int SizeOf(int index)
	{
		return (index >= 6) ? ((index < 14) ? 1 : 2) : 0;
	}

	public static string MapMarker(int warehouse)
	{
		int num = GameId[warehouse];
		return "ex_mapmarker_" + num + "_" + MarkerArea[num - 1];
	}

	public static List<string> MapMarkers(PlayerState s)
	{
		List<string> list = new List<string>();
		list.Add("imp_mapmarker_warehouses");
		if (s == null)
		{
			return list;
		}
		for (int i = 0; i < 22; i++)
		{
			if (s.Businesses.TryGetValue("cargo_" + i, out var value) && value.Owned)
			{
				list.Add(MapMarker(i));
			}
		}
		foreach (BusinessState value2 in s.Businesses.Values)
		{
			if (value2.Owned && value2.Category == "vehicle_wh" && value2.Location >= 0 && value2.Location < 9)
			{
				list.Add(VehicleMapMarker[value2.Location]);
				break;
			}
		}
		return list;
	}

	public static int Jobs(PlayerState s)
	{
		string value;
		int result;
		return (s != null && s.Data.TryGetValue("ceo.stat.jobs", out value) && int.TryParse(value, out result)) ? result : 0;
	}

	public static void JobDone(PlayerState s)
	{
		if (s != null)
		{
			s.Data["ceo.stat.jobs"] = (Jobs(s) + 1).ToString();
		}
	}

	public static string DeskTrophy(int jobs)
	{
		if (jobs >= 1000)
		{
			return "ex_prop_exec_award_gold";
		}
		if (jobs >= 500)
		{
			return "ex_prop_exec_award_silver";
		}
		if (jobs >= 250)
		{
			return "ex_prop_exec_award_bronze";
		}
		if (jobs >= 100)
		{
			return "ex_prop_exec_award_diamond";
		}
		return (jobs >= 50) ? "ex_prop_exec_award_plastic" : null;
	}

	public static string UpgradeKey(int category, int upgrade)
	{
		return "cargo.upgrade." + category + "." + upgrade;
	}

	public static bool HasUpgrade(PlayerState s, int category, int upgrade)
	{
		return s?.Data.ContainsKey(UpgradeKey(category, upgrade)) ?? false;
	}

	public static long PricePerCrate(int n)
	{
		if (n <= 0)
		{
			return 0L;
		}
		if (n == 1)
		{
			return 10000L;
		}
		if (n == 2)
		{
			return 11000L;
		}
		if (n == 3)
		{
			return 12000L;
		}
		if (n <= 5)
		{
			return 13000L;
		}
		if (n <= 7)
		{
			return 13500L;
		}
		if (n <= 9)
		{
			return 14000L;
		}
		if (n <= 14)
		{
			return 14500L;
		}
		if (n <= 19)
		{
			return 15000L;
		}
		if (n <= 24)
		{
			return 15500L;
		}
		if (n <= 29)
		{
			return 16000L;
		}
		if (n <= 34)
		{
			return 16500L;
		}
		if (n <= 39)
		{
			return 17000L;
		}
		if (n <= 44)
		{
			return 17500L;
		}
		if (n <= 49)
		{
			return 17750L;
		}
		if (n <= 59)
		{
			return 18000L;
		}
		if (n <= 69)
		{
			return 18250L;
		}
		if (n <= 79)
		{
			return 18500L;
		}
		if (n <= 89)
		{
			return 18750L;
		}
		if (n <= 99)
		{
			return 19000L;
		}
		if (n <= 110)
		{
			return 19500L;
		}
		return 20000L;
	}

	public static long SellTotal(int n)
	{
		return PricePerCrate(n) * n;
	}

	public static int PickBuyVariant(string history, Random r)
	{
		List<int> list = new List<int>();
		if (!string.IsNullOrEmpty(history))
		{
			string[] array = history.Split(',');
			foreach (string s in array)
			{
				if (int.TryParse(s, out var result))
				{
					list.Add(result);
				}
			}
		}
		for (int j = 0; j < 500; j++)
		{
			int result = r.Next(20);
			if (!list.Contains(result))
			{
				return result;
			}
		}
		return 0;
	}

	public static int PickBuyLocation(int variant, Random r)
	{
		int num = BuyFixedBase[variant];
		if (num < 0)
		{
			return BuyGlobalLocs[r.Next(BuyGlobalLocs.Length)];
		}
		return num + r.Next((variant == 8) ? 4 : 5);
	}

	public static int SaleCategory(int variant)
	{
		return (variant >= 12) ? 2 : ((variant >= 7) ? 1 : 0);
	}

	private static string Pick3(bool female, int r, string f1, string f2, string f3, string m1, string m2, string m3)
	{
		r = (r % 3 + 3) % 3;
		return (!female) ? (r switch
		{
			1 => m2,
			0 => m1,
			_ => m3,
		}) : (r switch
		{
			1 => f2,
			0 => f1,
			_ => f3,
		});
	}

	public static string SourceCall(int variant, int special, bool female, int r)
	{
		if (special >= 0 && special < SpecialCall.Length)
		{
			return SpecialCall[special] + (female ? "F" : "M");
		}
		switch (variant)
		{
		case 0:
			return Pick3(female, r, "EXCAL_BTRUCF", "EXCAL_BTRUF2", "EXCAL_BTRUF3", "EXCAL_BTRUCM", "EXCAL_BTRUM2", "EXCAL_BTRUM3");
		case 2:
			return Pick3(female, r, "EXCAL_BCRATF", "EXCAL_BCRAT2", "EXCAL_BCRAT3", "EXCAL_BCRATM", "EXCAL_BCRTM2", "EXCAL_BCRTM3");
		case 18:
			return Pick3(female, r, "EXCAL_BBOATF", "EXCAL_BBOAF2", "EXCAL_BBOAF3", "EXCAL_BBOATM", "EXCAL_BBOAM2", "EXCAL_BBOAM3");
		case 12:
			return Pick3(female, r, "EXCAL_BCRASF", "EXCAL_BCRAF2", "EXCAL_BCRAF3", "EXCAL_BCRASM", "EXCAL_BCRAS2", "EXCAL_BCRAS3");
		case 9:
			return ((r % 2 + 2) % 2 != 0) ? (female ? "EXCAL_GGANF2" : "EXCAL_GGANM2") : (female ? "EXCAL_GGANGF" : "EXCAL_GGANGM");
		case 17:
			return Pick3(female, r, "EXCAL_ASSF", "EXCAL_ASSF2", "EXCAL_ASSF3", "EXCAL_ASSM", "EXCAL_ASSM2", "EXCAL_ASSM3");
		default:
		{
			int num = (r % 6 + 6) % 6;
			string[] array = new string[6] { "EXCAL_BGENF", "EXCAL_BGENF2", "EXCAL_BGENF3", "EXCAL_BVAGF", "EXCAL_BVAGF2", "EXCAL_BVAGF3" };
			string[] array2 = new string[6] { "EXCAL_BGENM", "EXCAL_BGENM2", "EXCAL_BGENM3", "EXCAL_BVAGM", "EXCAL_BVAGM2", "EXCAL_BVAGM3" };
			return female ? array[num] : array2[num];
		}
		}
	}

	public static string SaleCall(int variant, bool female, int r)
	{
		return SaleCall(variant, female, r, 0);
	}

	public static string SaleCall(int variant, bool female, int r, int crates)
	{
		return SaleCategory(variant) switch
		{
			0 => (variant == 1 || variant == 2) ? Pick3(female, r, "EXCAL_TRU2F", "EXCAL_TRU2F2", "EXCAL_TRU2F3", "EXCAL_TRU2M", "EXCAL_TRU2M2", "EXCAL_TRU2M3") : ((crates >= 10) ? Pick3(female, r, "EXCAL_SGENF", "EXCAL_SGENF2", "EXCAL_SGENF3", "EXCAL_SGENM", "EXCAL_SGENM2", "EXCAL_SGENM3") : Pick3(female, r, "EXCAL_TRU1F", "EXCAL_TRU1F2", "EXCAL_TRU1F3", "EXCAL_TRU1M", "EXCAL_TRU1M2", "EXCAL_TRU1M3")),
			1 => (variant != 9) ? Pick3(female, r, "EXCAL_PLAN3F", "EXCAL_PLA3F2", "EXCAL_PLA3F3", "EXCAL_PLAN3M", "EXCAL_PLA3M2", "EXCAL_PLA3M3") : ((crates >= 30) ? Pick3(female, r, "EXCAL_VAGUF", "EXCAL_VAGUF2", "EXCAL_VAGUF3", "EXCAL_VAGUM", "EXCAL_VAGUM2", "EXCAL_VAGUM3") : Pick3(female, r, "EXCAL_PLAN1F", "EXCAL_PLA1F2", "EXCAL_PLA1F3", "EXCAL_PLAN1M", "EXCAL_PLA1M2", "EXCAL_PLA1M3")),
			_ => Pick3(female, r, "EXCAL_BOATF", "EXCAL_BOATF2", "EXCAL_BOATF3", "EXCAL_BOATM", "EXCAL_BOATM2", "EXCAL_BOATM3"),
		};
	}

	public static string RaidCall(bool female, int r)
	{
		return Pick3(female, r, "EXCAL_ATTAF", "EXCAL_ATTAF2", "EXCAL_ATTAF3", "EXCAL_ATTAM", "EXCAL_ATTAM2", "EXCAL_ATTAM3");
	}

	public static int PickSaleVariant(string history, int crates, Random r)
	{
		List<int> list = new List<int>();
		if (!string.IsNullOrEmpty(history))
		{
			string[] array = history.Split(',');
			foreach (string s in array)
			{
				if (int.TryParse(s, out var result) && result >= 0 && result < 14)
				{
					list.Add(result);
				}
			}
		}
		int num = ((list.Count > 0) ? SaleCategory(list[0]) : (-1));
		for (int j = 0; j < 500; j++)
		{
			int result = r.Next(14);
			if (!list.Contains(result) && ((result != 1 && result != 2 && result != 10) || crates >= 5) && SaleCategory(result) != num)
			{
				return result;
			}
		}
		return (num == 0) ? 8 : 0;
	}

	public static string PushSaleHistory(string history, int variant)
	{
		List<string> list = new List<string>();
		list.Add(variant.ToString());
		List<string> list2 = list;
		if (!string.IsNullOrEmpty(history))
		{
			string[] array = history.Split(',');
			foreach (string text in array)
			{
				if (list2.Count < 5 && text.Length > 0)
				{
					list2.Add(text);
				}
			}
		}
		return string.Join(",", list2.ToArray());
	}

	public static int SaleVehicles(int variant, int n)
	{
		return SaleCategory(variant) switch
		{
			2 => 1,
			1 => (n >= 30) ? 1 : ((n < 10) ? 1 : 2),
			_ => (n >= 30) ? 3 : ((n < 10) ? 1 : 2),
		};
	}

	public static int SaleVehicles(int n)
	{
		return SaleVehicles(0, n);
	}

	public static int AirDrops(int crates)
	{
		return (crates <= 4) ? 3 : ((crates <= 9) ? 6 : 10);
	}

	public static int StaffCrates(int roll)
	{
		return (roll < 65) ? 1 : ((roll < 90) ? 2 : 3);
	}

	public static bool RaidEligible(int stock, int size)
	{
		return stock > 0 && stock >= (int)Math.Ceiling((float)Capacity[size] * 0.7f);
	}

	public static int RaidLoss(int stock)
	{
		return Math.Max(1, (int)Math.Ceiling((float)stock * 0.25f));
	}

	public static int AddCrates(int stock, int add, int size)
	{
		return Math.Min(Capacity[size], stock + Math.Max(0, add));
	}

	private static string SpecialKey(int wh)
	{
		return "cargo.special." + wh;
	}

	public static List<int> SpecialItems(PlayerState s, int wh)
	{
		List<int> list = new List<int>();
		if (s == null || !s.Data.TryGetValue(SpecialKey(wh), out var value) || string.IsNullOrEmpty(value))
		{
			return list;
		}
		string[] array = value.Split(',');
		foreach (string s2 in array)
		{
			if (int.TryParse(s2, out var result) && result >= 0 && result < SpecialNames.Length)
			{
				list.Add(result);
			}
		}
		return list;
	}

	public static void SetSpecialItems(PlayerState s, int wh, List<int> items)
	{
		if (items.Count == 0)
		{
			s.Data.Remove(SpecialKey(wh));
			return;
		}
		string[] array = new string[items.Count];
		for (int i = 0; i < items.Count; i++)
		{
			array[i] = items[i].ToString();
		}
		s.Data[SpecialKey(wh)] = string.Join(",", array);
	}

	public static long SpecialValue(List<int> items)
	{
		long num = 0L;
		foreach (int item in items)
		{
			num += SpecialValues[item];
		}
		return num;
	}

	private static string LevelKey(int type)
	{
		return "cargo.goods.level." + type;
	}

	public static int GoodsLevel(PlayerState s, int type)
	{
		if (s == null || type < 0 || type >= 11 || !s.Data.TryGetValue(LevelKey(type), out var value) || !int.TryParse(value, out var result))
		{
			return 0;
		}
		return Math.Max(0, Math.Min(3, result));
	}

	public static int RecordSourcedGoods(PlayerState s, int type)
	{
		if (s == null || type < 0 || type >= 11)
		{
			return 0;
		}
		int result = Math.Min(3, GoodsLevel(s, type) + 1);
		s.Data[LevelKey(type)] = result.ToString();
		return result;
	}

	public static List<KeyValuePair<string, bool>> SwagSets(PlayerState s)
	{
		int[] array = new int[SwagGroups.Length];
		for (int i = 0; i < 11; i++)
		{
			int val = GoodsLevel(s, i);
			int[] array2 = TypeGroups[i];
			for (int j = 0; j < array2.Length; j++)
			{
				int num = array2[j];
				array[num] = Math.Max(array[num], val);
			}
		}
		List<KeyValuePair<string, bool>> list = new List<KeyValuePair<string, bool>>();
		for (int num = 0; num < SwagGroups.Length; num++)
		{
			for (int k = 1; k <= 3; k++)
			{
				int num2 = num * 3 + k - 1;
				bool value = k <= array[num] && num2 != 19;
				list.Add(new KeyValuePair<string, bool>(SwagGroups[num] + ((k == 1) ? "" : k.ToString()), value));
			}
		}
		return list;
	}

	static CargoCore()
	{
		int[][] array = new int[11][]
		{
			new int[2] { 2, 1 },
			new int[1] { 12 },
			new int[1] { 13 },
			new int[1] { 8 },
			new int[1] { 5 },
			new int[2] { 10, 9 },
			new int[1] { 6 },
			new int[2] { 7, 4 },
			new int[1] { 11 },
			new int[1] { 3 },
			null
		};
		int[] array2 = new int[1];
		array[10] = array2;
		TypeGroups = array;
	}
}
