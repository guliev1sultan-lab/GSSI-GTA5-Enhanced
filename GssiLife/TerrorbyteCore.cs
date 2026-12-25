using System;
using System.Collections.Generic;
using System.Globalization;

namespace GssiLife;

internal static class TerrorbyteCore
{
	internal const long Price = 1375000L;

	internal const int AddMissile = 0;

	internal const int AddDrone = 1;

	internal const int AddWeapon = 2;

	internal const int AddVehicle = 3;

	internal const string Model = "terbyte";

	internal static readonly long[] TintPrices = new long[9] { 0L, 105000L, 105000L, 105000L, 105000L, 105000L, 105000L, 105000L, 105000L };

	internal static readonly long[] DecalPrices = new long[25]
	{
		0L, 41400L, 42900L, 44300L, 45800L, 47200L, 48600L, 50100L, 51500L, 53600L,
		55500L, 57200L, 58900L, 60300L, 61600L, 62800L, 63800L, 64700L, 65400L, 65900L,
		116400L, 118800L, 121100L, 123300L, 127500L
	};

	internal static readonly long[] AddOnPrices = new long[4] { 297000L, 815000L, 245000L, 495000L };

	internal static readonly string[] AddOnNames = new string[4] { "Ракетная установка", "Станция дрона", "Мастерская оружия", "Мастерская техники" };

	private static int I(PlayerState s, string k, int d)
	{
		string value;
		int result;
		return (s != null && s.Data.TryGetValue(k, out value) && int.TryParse(value, out result)) ? result : d;
	}

	private static void Set(PlayerState s, string k, int v)
	{
		s.Data[k] = v.ToString(CultureInfo.InvariantCulture);
	}

	internal static bool Owned(PlayerState s)
	{
		return I(s, "tb.owned", 0) != 0;
	}

	internal static int Tint(PlayerState s)
	{
		return Math.Max(0, Math.Min(8, I(s, "tb.tint", 0)));
	}

	internal static int Decal(PlayerState s)
	{
		return Math.Max(0, Math.Min(24, I(s, "tb.decal", 0)));
	}

	internal static bool Has(PlayerState s, int addOn)
	{
		return (I(s, "tb.addons", 0) & (1 << addOn)) != 0;
	}

	internal static bool Out(PlayerState s)
	{
		return I(s, "tb.out", 0) != 0;
	}

	internal static void SetOut(PlayerState s, bool v)
	{
		Set(s, "tb.out", v ? 1 : 0);
	}

	private static void Pay(PlayerState s, long price, Action change, Action save)
	{
		if (s.Bank < price)
		{
			throw new InvalidOperationException("Не хватает денег.");
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>(s.Data);
		long bank = s.Bank;
		s.Bank -= price;
		change();
		try
		{
			save();
		}
		catch
		{
			s.Bank = bank;
			s.Data.Clear();
			foreach (KeyValuePair<string, string> item in dictionary)
			{
				s.Data[item.Key] = item.Value;
			}
			throw;
		}
	}

	internal static void Buy(PlayerState s, int tint, int decal, Action save)
	{
		if (Owned(s))
		{
			throw new InvalidOperationException("Терробайт уже куплен.");
		}
		if (NightclubCore.Owned(s) == null)
		{
			throw new InvalidOperationException("Сначала купите ночной клуб.");
		}
		Pay(s, 1375000 + TintPrices[tint] + DecalPrices[decal], delegate
		{
			Set(s, "tb.owned", 1);
			Set(s, "tb.tint", tint);
			Set(s, "tb.decal", decal);
		}, save);
	}

	internal const long TintRenovationPrice = 105000L;

	internal const long DecalRenovationPrice = 40000L;

	internal static int AddOns(PlayerState s)
	{
		return I(s, "tb.addons", 0) & 15;
	}

	private static long TintCost(int tint, bool owned)
	{
		return (tint == 0) ? (owned ? TintRenovationPrice : 0L) : TintPrices[tint];
	}

	private static long DecalCost(int decal, bool owned)
	{
		return (decal == 0) ? (owned ? DecalRenovationPrice : 0L) : DecalPrices[decal];
	}

	internal static readonly string[] TintNames = new string[9] { "Utility", "Fresh Pastel", "Olive", "Neon", "Brash", "Vibrant", "Monochrome", "Urbane", "Old School" };

	internal static readonly string[] DecalNames = new string[25]
	{
		"Классика: Blank Slate", "Классика: Crosshatch", "Классика: Diamond", "Классика: Chevron", "Классика: Checkered",
		"Геометрия: Tripping", "Геометрия: Isometric", "Геометрия: Houndstooth", "Геометрия: Nailhead", "Геометрия: Maze",
		"Сафари: Organic Zebra Print", "Сафари: Snakeskin Walls", "Сафари: Snakeskin Floor", "Сафари: Authentic Giraffe Hide", "Сафари: Ethical Leopard Skin",
		"Природа: Butterfly Effect", "Природа: Homely Floral", "Природа: Classic Floral", "Природа: Mad Skulls", "Природа: Trad Damask",
		"Дизайнер: Sessanta Nove", "Дизайнер: Le Chien", "Дизайнер: Sebastian Dix", "Дизайнер: Santo Capra", "Дизайнер: Perseus"
	};

	internal static readonly string[] LiveryNames = new string[2] { "Нет (как с завода)", "Federal Investigation Bureau" };

	internal const long LiveryNonePrice = 11400L;

	internal static int Livery(PlayerState s)
	{
		int v = I(s, "tb.livery", -1);
		return (v < -1 || v > 0) ? -1 : v;
	}

	internal static long LiveryCost(PlayerState s, int livery)
	{
		if (livery == Livery(s)) return 0L;
		return livery < 0 ? LiveryNonePrice : 0L;
	}

	internal static long TintShown(PlayerState s, int tint)
	{
		bool owned = Owned(s);
		return (owned && tint == Tint(s)) ? 0L : TintCost(tint, owned);
	}

	internal static long DecalShown(PlayerState s, int decal)
	{
		bool owned = Owned(s);
		return (owned && decal == Decal(s)) ? 0L : DecalCost(decal, owned);
	}

	internal static long QuoteAll(PlayerState s, int tint, int decal, int addOns, int livery)
	{
		return Quote(s, tint, decal, addOns) + LiveryCost(s, livery);
	}

	internal static string ConfigureAll(PlayerState s, int tint, int decal, int addOns, int livery, Action save)
	{
		if (s == null) return "Нет данных игры.";
		tint = Math.Max(0, Math.Min(8, tint));
		decal = Math.Max(0, Math.Min(24, decal));
		addOns &= 15;
		livery = (livery < 0) ? -1 : 0;
		bool owned = Owned(s);
		if (!owned && ClubId(s) == null) return "Нужен ночной клуб: Терробайт стоит в его гараже (этаж B5).";
		if (owned && tint == Tint(s) && decal == Decal(s) && addOns == AddOns(s) && livery == Livery(s)) return "Ничего не изменено.";
		long price = QuoteAll(s, tint, decal, addOns, livery);
		try
		{
			Pay(s, price, delegate
			{
				if (!owned)
				{
					Set(s, "tb.owned", 1);
					Set(s, "tb.out", 0);
				}
				Set(s, "tb.tint", tint);
				Set(s, "tb.decal", decal);
				Set(s, "tb.addons", addOns);
				Set(s, "tb.livery", livery);
			}, save);
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
		GssiLog.Write("terrorbyte shop: " + (owned ? "renovated" : "bought") + " tint " + tint + " decal " + decal + " addons " + addOns + " livery " + livery + " for " + price + " club " + ClubId(s));
		return null;
	}

	internal static long Quote(PlayerState s, int tint, int decal, int addOns)
	{
		bool owned = Owned(s);
		long sum = owned ? 0L : Price;
		if (!owned || tint != Tint(s)) sum += TintCost(tint, owned);
		if (!owned || decal != Decal(s)) sum += DecalCost(decal, owned);
		for (int i = 0; i < 4; i++)
		{
			bool want = (addOns & (1 << i)) != 0;
			if (want && (!owned || !Has(s, i))) sum += AddOnPrices[i];
		}
		return sum;
	}

	internal static string Configure(PlayerState s, int tint, int decal, int addOns, Action save)
	{
		if (s == null) return "Нет данных игры.";
		tint = Math.Max(0, Math.Min(8, tint));
		decal = Math.Max(0, Math.Min(24, decal));
		addOns &= 15;
		bool owned = Owned(s);
		if (!owned && ClubId(s) == null) return "Нужен ночной клуб: Терробайт стоит в его гараже (этаж B5).";
		if (owned && tint == Tint(s) && decal == Decal(s) && addOns == AddOns(s)) return "Ничего не изменено.";
		long price = Quote(s, tint, decal, addOns);
		try
		{
			Pay(s, price, delegate
			{
				if (!owned)
				{
					Set(s, "tb.owned", 1);
					Set(s, "tb.out", 0);
				}
				Set(s, "tb.tint", tint);
				Set(s, "tb.decal", decal);
				Set(s, "tb.addons", addOns);
			}, save);
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
		GssiLog.Write("terrorbyte: " + (owned ? "renovated" : "bought") + " tint " + tint + " decal " + decal + " addons " + addOns + " for " + price + " club " + ClubId(s));
		return null;
	}

	internal static string ClubId(PlayerState s)
	{
		if (s == null) return null;
		List<BusinessState> owned = BusinessKit.All(s, "nightclub", NightclubCatalog.Sites.Length);
		HashSet<string> ids = new HashSet<string>();
		foreach (BusinessState b in owned) ids.Add(b.Id);
		List<string> order = new List<string>();
		string was = null;
		if (s.Data.TryGetValue("terrorbyte.clubOrder", out string csv) && !string.IsNullOrEmpty(csv))
		{
			foreach (string id in csv.Split(','))
			{
				if (ids.Contains(id) && !order.Contains(id)) order.Add(id);
			}
		}
		else if (s.Data.TryGetValue("terrorbyte.club", out was) && !string.IsNullOrEmpty(was) && ids.Contains(was))
		{
			order.Add(was);
		}
		foreach (BusinessState b in owned)
		{
			if (!order.Contains(b.Id)) order.Add(b.Id);
		}
		string joined = string.Join(",", order);
		if (csv != joined)
		{
			s.Data["terrorbyte.clubOrder"] = joined;
		}
		string first = order.Count > 0 ? order[0] : null;
		s.Data.TryGetValue("terrorbyte.club", out was);
		if (first != null && was != first)
		{
			s.Data["terrorbyte.club"] = first;
			GssiLog.Write("terrorbyte: home club " + first + " (order " + joined + ")");
		}
		return first;
	}

	internal static BusinessState Club(PlayerState s)
	{
		string id = ClubId(s);
		return (id != null && s.Businesses.TryGetValue(id, out BusinessState b)) ? b : null;
	}

	internal static void BuyTint(PlayerState s, int tint, Action save)
	{
		Pay(s, TintPrices[tint], delegate
		{
			Set(s, "tb.tint", tint);
		}, save);
	}

	internal static void BuyDecal(PlayerState s, int decal, Action save)
	{
		Pay(s, DecalPrices[decal], delegate
		{
			Set(s, "tb.decal", decal);
		}, save);
	}

	internal static void BuyAddOn(PlayerState s, int addOn, Action save)
	{
		if (Has(s, addOn))
		{
			throw new InvalidOperationException("Уже установлено.");
		}
		Pay(s, AddOnPrices[addOn], delegate
		{
			Set(s, "tb.addons", I(s, "tb.addons", 0) | (1 << addOn));
		}, save);
	}
}
