using System;
using System.Globalization;
using GTA.Native;

namespace GssiLife;

internal static class NightclubTrophies
{
	private static readonly string[] GoodSets = new string[7] { "Int01_ba_trophy04", "Int01_ba_trophy05", "Int01_ba_trophy10", "Int01_ba_trophy07", "Int01_ba_trophy09", "Int01_ba_trophy08", "Int01_ba_trophy11" };

	private static readonly int[] GoodNeed = new int[7] { 50, 100, 10, 20, 80, 60, 40 };

	private const string DanceSet = "Int01_ba_trophy03";

	private const string BouncerSet = "Int01_ba_trophy02";

	private const string HotspotSet = "Int01_ba_trophy01";

	private const long DayMs = 48L * 60000L;

	private static string K(BusinessState b, string s)
	{
		return b.Id + ".tr." + s;
	}

	private static long L(PlayerState s, string k)
	{
		return (s != null && s.Data.TryGetValue(k, out var v) && long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var r)) ? r : 0;
	}

	private static void Set(PlayerState s, string k, long v)
	{
		s.Data[k] = v.ToString(CultureInfo.InvariantCulture);
	}

	private static int[] Sold(PlayerState s, BusinessState b)
	{
		int[] a = new int[7];
		if (s.Data.TryGetValue(K(b, "sold"), out var v))
		{
			string[] p = v.Split(',');
			for (int i = 0; i < 7 && i < p.Length; i++)
			{
				int.TryParse(p[i], out a[i]);
			}
		}
		return a;
	}

	internal static void AddSold(PlayerState s, string businessId, string soldCsv)
	{
		if (s == null || string.IsNullOrEmpty(businessId) || string.IsNullOrEmpty(soldCsv) || !s.Businesses.TryGetValue(businessId, out var b) || b == null)
		{
			return;
		}
		int[] a = Sold(s, b);
		string[] p = soldCsv.Split(',');
		for (int i = 0; i < 7 && i < p.Length; i++)
		{
			if (int.TryParse(p[i], out var n) && n > 0)
			{
				a[i] = (int)Math.Min(1000000L, (long)a[i] + n);
			}
		}
		s.Data[K(b, "sold")] = string.Join(",", Array.ConvertAll(a, (int x) => x.ToString(CultureInfo.InvariantCulture)));
		GssiLog.Write("club trophy: sold " + string.Join(",", Array.ConvertAll(a, (int x) => x.ToString(CultureInfo.InvariantCulture))) + " (" + b.Id + ")");
	}

	internal static void AddDance(PlayerState s, BusinessState b, int ms)
	{
		if (s != null && b != null && ms > 0)
		{
			Set(s, K(b, "danceMs"), Math.Min(long.MaxValue / 2, L(s, K(b, "danceMs")) + ms));
		}
	}

	internal static void AddTrouble(PlayerState s, BusinessState b)
	{
		if (s != null && b != null)
		{
			Set(s, K(b, "trouble"), L(s, K(b, "trouble")) + 1);
			GssiLog.Write("club trophy: troublemakers " + L(s, K(b, "trouble")) + " (" + b.Id + ")");
		}
	}

	internal static void TickHotspot(PlayerState s, BusinessState b, int popTenths, int ms)
	{
		if (s == null || b == null || ms <= 0)
		{
			return;
		}
		if (popTenths < 900)
		{
			if (L(s, K(b, "hotMs")) != 0)
			{
				Set(s, K(b, "hotMs"), 0);
			}
			return;
		}
		long run = L(s, K(b, "hotMs")) + ms;
		Set(s, K(b, "hotMs"), run);
		int level = (run >= 14 * DayMs) ? 3 : ((run >= 7 * DayMs) ? 2 : ((run >= 3 * DayMs) ? 1 : 0));
		if (level > L(s, K(b, "hot")))
		{
			Set(s, K(b, "hot"), level);
			GssiLog.Write("club trophy: hotspot level " + level + " (" + b.Id + ")");
		}
	}

	private static int DanceLevel(PlayerState s, BusinessState b)
	{
		long min = L(s, K(b, "danceMs")) / 60000L;
		return (min >= 360) ? 3 : ((min >= 180) ? 2 : ((min >= 60) ? 1 : 0));
	}

	private static int BouncerLevel(PlayerState s, BusinessState b)
	{
		long n = L(s, K(b, "trouble"));
		return (n >= 20) ? 3 : ((n >= 10) ? 2 : ((n >= 3) ? 1 : 0));
	}

	private static int HotLevel(PlayerState s, BusinessState b)
	{
		return (int)Math.Max(0L, Math.Min(3L, L(s, K(b, "hot"))));
	}

	internal static void Apply(Action<string, bool> action, PlayerState s, BusinessState b)
	{
		int[] sold = Sold(s, b);
		for (int i = 0; i < 7; i++)
		{
			action(GoodSets[i], sold[i] >= GoodNeed[i]);
		}
		action(DanceSet, DanceLevel(s, b) > 0);
		action(BouncerSet, BouncerLevel(s, b) > 0);
		action(HotspotSet, HotLevel(s, b) > 0);
		action("Int01_ba_deliverytruck", arg2: true);
	}

	internal static void Tint(int interior, PlayerState s, BusinessState b)
	{
		if (interior == 0)
		{
			return;
		}
		TintOne(interior, DanceSet, DanceLevel(s, b));
		TintOne(interior, BouncerSet, BouncerLevel(s, b));
		TintOne(interior, HotspotSet, HotLevel(s, b));
	}

	private static void TintOne(int interior, string set, int level)
	{
		if (level > 0 && Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, interior, set))
		{
			Function.Call(Hash.SET_INTERIOR_ENTITY_SET_TINT_INDEX, interior, set, level - 1);
		}
	}

	internal static string Sig(PlayerState s, BusinessState b)
	{
		int[] sold = Sold(s, b);
		int mask = 0;
		for (int i = 0; i < 7; i++)
		{
			if (sold[i] >= GoodNeed[i])
			{
				mask |= 1 << i;
			}
		}
		return mask + "/" + DanceLevel(s, b) + "/" + BouncerLevel(s, b) + "/" + HotLevel(s, b);
	}

	internal static string Summary(PlayerState s, BusinessState b)
	{
		string[] lvl = new string[4] { "нет", "бронза", "серебро", "золото" };
		int[] sold = Sold(s, b);
		int goods = 0;
		for (int i = 0; i < 7; i++)
		{
			if (sold[i] >= GoodNeed[i])
			{
				goods++;
			}
		}
		return "Трофеи товаров: " + goods + "/7; танцор: " + lvl[DanceLevel(s, b)] + " (" + L(s, K(b, "danceMs")) / 60000L + " мин); вышибала: " + lvl[BouncerLevel(s, b)] + " (" + L(s, K(b, "trouble")) + "); горячая точка: " + lvl[HotLevel(s, b)];
	}
}
