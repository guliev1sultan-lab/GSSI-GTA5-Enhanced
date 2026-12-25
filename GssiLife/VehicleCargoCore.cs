using System;
using System.Collections.Generic;

namespace GssiLife;

internal static class VehicleCargoCore
{
	public const int Capacity = 40;

	public const long MaxRepair = 34000L;

	public const int SourceCooldownMs = 180000;

	public const int SellLimitMs = 900000;

	public const int Top = 0;

	public const int Mid = 1;

	public const int Standard = 2;

	public const int UncoveredCars = 10;

	private static readonly string[] StealCallBase = new string[18]
	{
		"IMPA_PARK", "IMPA_MOVE", "IMPA_CARGO", "IMPA_DRUNK", "IMPA_PHOTO", "IMPA_PIC", "IMPA_CRIME", "IMPA_PARK", "IMPA_EGEN", "IMPA_PARTY",
		"IMPA_MEET", "IMPA_PARK", "IMPA_EYE", "IMPA_PARK", "IMPA_LAP", "IMPA_STUNT", "IMPA_RACE", "IMPA_TAIL"
	};

	public static readonly string[] WarehouseNames = new string[9] { "La Mesa", "El Burro Heights", "Elysian Island", "LSIA", "LSIA 2", "Davis", "Cypress Flats", "La Puerta", "Murrieta Heights" };

	public static readonly long[] WarehousePrices = new long[9] { 1500000L, 1635000L, 1950000L, 2170000L, 2300000L, 2495000L, 2675000L, 2735000L, 2850000L };

	public static readonly string[] Styles = new string[3] { "Basic", "Urban", "Branded" };

	public static readonly long[] StylePrices = new long[3] { 0L, 230000L, 295000L };

	public static readonly string[] StyleSets = new string[3] { "basic_style_set", "urban_style_set", "branded_style_set" };

	public static readonly string[] RangeNames = new string[3] { "Top", "Mid", "Standard" };

	public static readonly string[] Models = new string[32]
	{
		"ztype", "sheava", "pfister811", "osiris", "reaper", "mamba", "fmj", "feltzer3", "prototipo", "tyrus",
		"t20", "btype3", "coquette2", "verlierer2", "zentorno", "tropos", "sultanrs", "cheetah", "seven70", "omnis",
		"entityxf", "coquette3", "turismor", "tampa", "sabregt2", "nightshade", "massacro", "jester", "feltzer2", "bestiagts",
		"alpha", "banshee2"
	};

	public static readonly string[] Labels = new string[32]
	{
		"Z-Type", "ETR1", "811", "Osiris", "Reaper", "Mamba", "FMJ", "Stirling GT", "X80 Proto", "Tyrus",
		"T20", "Roosevelt Valor", "Coquette Classic", "Verlierer", "Zentorno", "Tropos Rallye", "Sultan RS", "Cheetah", "Seven-70", "Omnis",
		"Entity XF", "Coquette BlackFin", "Turismo R", "Tampa", "Sabre Turbo Custom", "Nightshade", "Massacro", "Jester", "Feltzer", "Bestia GTS",
		"Alpha", "Banshee 900R"
	};

	public static readonly long[] MarketValue = new long[32]
	{
		950000L, 1995000L, 1135000L, 1950000L, 1595000L, 995000L, 1750000L, 975000L, 2700000L, 2550000L,
		2200000L, 982000L, 665000L, 695000L, 725000L, 816000L, 807000L, 650000L, 695000L, 701000L,
		795000L, 695000L, 500000L, 375000L, 505000L, 585000L, 275000L, 240000L, 145000L, 610000L,
		150000L, 670000L
	};

	public static long KeepPrice(int model) => MarketValue[model] / 2;

	public static readonly string[][] Plates = new string[32][]
	{
		new string[3] { "B1GMON3Y", "K1NGP1N", "CE0" },
		new string[3] { "B1GB0Y", "M0N4RCH", "PR3TTY" },
		new string[3] { "M1DL1F3", "R3G4L", "SL1CK" },
		new string[3] { "OH3LL0", "PH4R40H", "SL33K" },
		new string[3] { "2FA5T4U", "D34TH4U", "GR1M" },
		new string[3] { "0LDBLU3", "BLKM4MB4", "V1P" },
		new string[3] { "C4TCHM3", "J0K3R", "H0T4U" },
		new string[3] { "M4J3ST1C", "T0UR3R", "R4LLY" },
		new string[3] { "FUTUR3", "M4K3B4NK", "TURB0" },
		new string[3] { "C1TRUS", "B35TL4P", "TR3X" },
		new string[3] { "CAR4M3L", "T0PSP33D", "D3V1L" },
		new string[3] { "L4WLE55", "0LDT1M3R", "V4L0R" },
		new string[3] { "T0PL3SS", "T0FF33", "CL45SY" },
		new string[3] { "PR3C1OUS", "0UTFR0NT", "CURV35" },
		new string[3] { "W1NN1NG", "0LDN3W5", "H3R0" },
		new string[3] { "1MS0RAD", "31GHT135", "1985" },
		new string[3] { "SN0WFLK3", "F1D3L1TY", "5H0W0FF" },
		new string[3] { "BUZZ3D", "M1DN1GHT", "B1GC4T" },
		new string[3] { "FRU1TY", "4LL0Y5", "SP33DY" },
		new string[3] { "0BEYM3", "W1D3B0D", "D1RTY" },
		new string[3] { "IML4TE", "0V3RFL0D", "W1DEB0Y" },
		new string[3] { "V1NT4G3", "W1P3OUT", "BLKF1N" },
		new string[3] { "IN4H4ZE", "M1LKYW4Y", "TPD4WG" },
		new string[3] { "CH4RG3D", "CRU151N", "MU5CL3" },
		new string[3] { "GUNZ0UT", "0R1G1N4L", "B0UNC3" },
		new string[3] { "DE4DLY", "TH37OS", "E4TM3" },
		new string[3] { "TR0P1CAL", "B4N4N4", "B055" },
		new string[3] { "H0TP1NK", "T0PCL0WN", "NOF00L" },
		new string[3] { "P0W3RFUL", "K3YL1M3", "R4C3R" },
		new string[3] { "BE4STY", "5T34LTH", "5M00TH" },
		new string[3] { "V1S10NRY", "L0NG80Y", "R31GN" },
		new string[3] { "DR1FT3R", "D0M1N0", "H0WL3R" }
	};

	public static readonly string[] BuyerNames = new string[3] { "Частный покупатель", "Автосалон", "Специалист" };

	public static readonly long[,] Gross = new long[3, 3]
	{
		{ 40000L, 70000L, 100000L },
		{ 25000L, 43750L, 62500L },
		{ 15000L, 26250L, 37500L }
	};

	public static readonly long[,] Commission = new long[3, 3]
	{
		{ 0L, 10000L, 20000L },
		{ 0L, 6250L, 12500L },
		{ 0L, 3750L, 7500L }
	};

	public static readonly int[] RacerPairs = new int[3] { 2, 3, 4 };

	private static readonly int[] StealReduction = new int[3] { 49, 30, 18 };

	private static readonly long[] StealCap = new long[3] { 34000L, 21250L, 12750L };

	private static readonly int[,] SellReduction = new int[3, 3]
	{
		{ 28, 45, 62 },
		{ 18, 28, 39 },
		{ 11, 17, 23 }
	};

	private static readonly int[] StealIds = new int[17]
	{
		0, 1, 2, 3, 4, 5, 6, 7, 9, 10,
		11, 12, 13, 14, 15, 16, 17
	};

	private static readonly int[] StealFirstLoc = new int[18]
	{
		-1, -1, 121, 109, 86, 89, 103, -1, -1, 106,
		112, 115, 127, -1, 118, 130, 133, 124
	};

	private static readonly int[] StealLocCount = new int[18]
	{
		21, 21, 3, 3, 3, 14, 3, 21, 0, 3,
		3, 3, 3, 21, 3, 3, 3, 3
	};

	internal static string StealCall(int variant, int r1, int r2, bool male)
	{
		string text = ((variant >= 0 && variant < StealCallBase.Length) ? StealCallBase[variant] : "IMPA_SGEN");
		int num = 1 + r2 % 2;
		if (text == "IMPA_PARK" && r1 < 50)
		{
			text = "IMPA_SGEN";
			num = 1 + r2 % 3;
		}
		return text + num + (male ? "M" : "F");
	}

	internal static bool TryReserveExport(PlayerState state, int index, string expectedCar, long fee, Action save)
	{
		if (fee < 0 || state.Bank < fee || !state.Data.TryGetValue("vcargo.cars", out var value))
		{
			return false;
		}
		List<string> list = new List<string>(value.Split(','));
		if (index < 0 || index >= list.Count || list[index] != expectedCar)
		{
			return false;
		}
		list.RemoveAt(index);
		long bank = state.Bank;
		state.Bank -= fee;
		if (list.Count == 0)
		{
			state.Data.Remove("vcargo.cars");
		}
		else
		{
			state.Data["vcargo.cars"] = string.Join(",", list.ToArray());
		}
		try
		{
			save();
		}
		catch
		{
			state.Bank = bank;
			state.Data["vcargo.cars"] = value;
			throw;
		}
		return true;
	}

	internal static bool TryPurchase(PlayerState state, int location, int style, Action save)
	{
		if (location < 0 || location >= WarehousePrices.Length || style < 0 || style >= StylePrices.Length)
		{
			return false;
		}
		PropertyOffer propertyOffer = new PropertyOffer();
		propertyOffer.Id = "vehicle_wh_" + location;
		propertyOffer.Category = "vehicle_wh";
		propertyOffer.Location = location;
		propertyOffer.BasePrice = WarehousePrices[location] + StylePrices[style];
		PropertyOffer propertyOffer2 = propertyOffer;
		PurchaseOptions purchaseOptions = new PurchaseOptions();
		purchaseOptions.InteriorStyle = style;
		PurchaseOptions options = purchaseOptions;
		PurchaseQuote purchaseQuote = Market.Quote(state, propertyOffer2, options, null);
		purchaseQuote.OptionsPrice = 0L;
		purchaseQuote.Total = Math.Max(0L, propertyOffer2.BasePrice - purchaseQuote.TradeInCredit);
		return state.Bank >= purchaseQuote.Total && Market.CommitPurchase(state, propertyOffer2, options, purchaseQuote, null, save) != null;
	}

	public static int SellCooldownMs(int sold)
	{
		return sold switch
		{
			0 => 180000,
			1 => 1200000,
			2 => 1680000,
			3 => 2340000,
			_ => 2880000,
		};
	}

	public static bool Covered(int slot, int carCount)
	{
		return slot < carCount - 10;
	}

	public static string CoverModel(string car)
	{
		switch (car)
		{
		case "bestiagts":
		case "feltzer2":
		case "omnis":
		case "sultanrs":
		case "verlierer2":
			return "imp_prop_covered_vehicle_02a";
		case "nightshade":
		case "sabregt2":
		case "tampa":
			return "imp_prop_covered_vehicle_03a";
		case "banshee2":
		case "coquette2":
		case "coquette3":
		case "feltzer3":
		case "mamba":
		case "tropos":
			return "imp_prop_covered_vehicle_04a";
		case "btype3":
			return "imp_prop_covered_vehicle_05a";
		case "alpha":
		case "ztype":
			return "imp_prop_covered_vehicle_06a";
		default:
			return "imp_prop_covered_vehicle_01a";
		}
	}

	public static int RangeOf(int model)
	{
		return (model >= 12) ? ((model < 22) ? 1 : 2) : 0;
	}

	public static long Net(int range, int buyer)
	{
		return Gross[range, buyer] - Commission[range, buyer];
	}

	public static long RepairCost(int range, float healthPct, int doors)
	{
		float num = 100f - Math.Max(0f, Math.Min(100f, healthPct));
		long val = (long)Math.Floor(num / 0.1f + 0.0001f) * StealReduction[range] + (long)Math.Floor((float)doors * 50f * (float)StealReduction[range]);
		return Math.Min(StealCap[range], val);
	}

	public static long DamagedPayout(int range, int buyer, float healthPct, int doors)
	{
		float num = 100f - Math.Max(0f, Math.Min(100f, healthPct));
		int num2 = SellReduction[range, buyer];
		long num3 = (long)Math.Round(num / 0.1f) * num2 + (long)Math.Floor((float)doors * 50f * (float)num2);
		return Math.Max(0L, Gross[range, buyer] - num3);
	}

	public static int PickStealVariant(string history, Random r)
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
			int result = StealIds[r.Next(StealIds.Length)];
			if (!list.Contains(result))
			{
				return result;
			}
		}
		return 0;
	}

	public static int PickStealLocation(int variant, Random r)
	{
		int num = StealFirstLoc[variant];
		return ((num < 0) ? 65 : num) + r.Next(StealLocCount[variant]);
	}

	public static int PickSellDrop(int buyer, Func<int, bool> farEnough, Random r)
	{
		int num = buyer switch
		{
			1 => 11,
			0 => 19,
			_ => 0,
		};
		int maxValue = buyer switch
		{
			1 => 8,
			0 => 8,
			_ => 11,
		};
		for (int i = 0; i < 80; i++)
		{
			int num2 = num + r.Next(maxValue);
			if (farEnough == null || farEnough(num2))
			{
				return num2;
			}
		}
		return num + r.Next(maxValue);
	}

	public static int PickModel(ICollection<int> storedModels, Random r)
	{
		List<int> list = new List<int>();
		for (int i = 0; i < Models.Length; i++)
		{
			if (!storedModels.Contains(i))
			{
				list.Add(i);
			}
		}
		if (list.Count == 0)
		{
			return r.Next(Models.Length);
		}
		return list[r.Next(list.Count)];
	}

	public static string Encode(int model, int plate)
	{
		return model + ":" + plate;
	}

	public static void Decode(string s, out int model, out int plate)
	{
		string[] array = s.Split(':');
		model = int.Parse(array[0]);
		plate = int.Parse(array[1]);
	}
}
