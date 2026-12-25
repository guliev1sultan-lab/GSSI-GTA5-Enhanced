using System;
using System.Collections.Generic;
using System.Globalization;
using GTA;

namespace GssiLife;

internal static class NightclubCore
{
	internal sealed class Buyer
	{
		internal int Id;

		internal int Tier;

		internal int[] Type = new int[3];

		internal int[] Amount = new int[3];
	}

	internal sealed class Job
	{
		internal string BusinessId;

		internal int Kind;

		internal int Location;

		internal int Variant;

		internal int Stage;

		internal int Seed;

		internal int RemainingMs;

		internal int Crates;

		internal long Payout;

		internal string Sold = "-";

		internal string Encode()
		{
			return string.Join(":", BusinessId, F(Kind), F(Location), F(Variant), F(Stage), F(Seed), F(RemainingMs), F(Crates), F(Payout), Sold);
		}
	}

	internal const int Goods = 7;

	internal const int Techs = 5;

	private const string JobKey = "club.mission";

	private const string RaidKey = "club.raid";

	internal const int BuyerRefreshMs = 2880000;

	internal const int SellCooldownMs = 300000;

	internal const int ManagementCooldownMs = 300000;

	internal const int RaidTimeMs = 1800000;

	internal const int RaidWarehouse = 0;

	internal const int RaidGang = 1;

	private static readonly int[,] BuyerMin = new int[7, 3]
	{
		{ 1, 11, 41 },
		{ 1, 21, 81 },
		{ 1, 3, 9 },
		{ 1, 5, 17 },
		{ 1, 17, 65 },
		{ 1, 13, 49 },
		{ 1, 9, 33 }
	};

	private static readonly int[,] BuyerMax = new int[7, 3]
	{
		{ 10, 50, 50 },
		{ 20, 100, 100 },
		{ 2, 10, 10 },
		{ 4, 20, 20 },
		{ 16, 80, 80 },
		{ 12, 60, 60 },
		{ 8, 40, 40 }
	};

	private static readonly float[] BuyerBonus = new float[3] { 0.05f, 0.1f, 0.2f };

	private static string K(BusinessState b, string s)
	{
		return b.Id + "." + s;
	}

	private static string F(long v)
	{
		return v.ToString(CultureInfo.InvariantCulture);
	}

	internal static void Bump(PlayerState s, BusinessState b, string k, long add)
	{
		s.Data[K(b, k)] = F(L(s, K(b, k)) + add);
	}

	internal static long Stat(PlayerState s, BusinessState b, string k)
	{
		return L(s, K(b, k));
	}

	private static long L(PlayerState s, string k)
	{
		string value;
		long result;
		return (s.Data.TryGetValue(k, out value) && long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result)) ? result : 0;
	}

	internal static BusinessState Owned(PlayerState s)
	{
		return BusinessKit.Owned(s, "nightclub", NightclubCatalog.Sites.Length, (int i) => NightclubCatalog.Sites[i].Entrance);
	}

	private static int[] Csv(PlayerState s, string key, int n, int def)
	{
		int[] array = new int[n];
		for (int i = 0; i < n; i++)
		{
			array[i] = def;
		}
		if (s.Data.TryGetValue(key, out var value))
		{
			string[] array2 = value.Split(',');
			for (int i = 0; i < n && i < array2.Length; i++)
			{
				int.TryParse(array2[i], out array[i]);
			}
		}
		return array;
	}

	private static void SetCsv(PlayerState s, string key, int[] a)
	{
		string[] array = new string[a.Length];
		for (int i = 0; i < a.Length; i++)
		{
			array[i] = F(a[i]);
		}
		s.Data[key] = string.Join(",", array);
	}

	internal static void Setup(PlayerState s, BusinessState b)
	{
		if (!s.Data.ContainsKey(K(b, "setup")))
		{
			s.Data[K(b, "setup")] = "1";
			SetPopularity(s, b, 1000);
			SetCsv(s, K(b, "tech"), new int[5] { -1, -2, -2, -2, -2 });
			s.Data[K(b, "dj")] = "0";
			s.Data[K(b, "djBooked")] = "1";
		}
	}

	internal static int Popularity(PlayerState s, BusinessState b)
	{
		return (int)Math.Max(0L, Math.Min(1000L, L(s, K(b, "pop"))));
	}

	internal static void SetPopularity(PlayerState s, BusinessState b, int tenths)
	{
		s.Data[K(b, "pop")] = F(Math.Max(0, Math.Min(1000, tenths)));
	}

	internal static int DailyIncome(int popTenths)
	{
		int val = 20 - Math.Max(0, Math.Min(1000, popTenths)) / 50;
		return NightclubCatalog.DailyIncome[Math.Min(20, val)];
	}

	internal static int DecayPerDay(BusinessState b)
	{
		return (b.Staff > 0) ? 50 : 100;
	}

	internal static readonly int[] Fees = new int[5] { 0, 20, 50, 100, 200 };

	internal static readonly float[] GuestMul = new float[5] { 1f, 1f, 1f, 0.85f, 0.7f };

	internal static readonly float[] DecayMul = new float[5] { 1.5f, 1.2f, 1f, 0.8f, 0.6f };

	internal static readonly int[] Prestige = new int[5] { 0, 0, 0, 10, 20 };

	internal static int FeeLevel(PlayerState s, BusinessState b)
	{
		return (int)Math.Max(0L, Math.Min(Fees.Length - 1, s.Data.ContainsKey(K(b, "fee")) ? L(s, K(b, "fee")) : 2L));
	}

	internal static void SetFeeLevel(PlayerState s, BusinessState b, int level)
	{
		s.Data[K(b, "fee")] = F(Math.Max(0, Math.Min(Fees.Length - 1, level)));
	}

	internal static int GuestsPerDay(PlayerState s, BusinessState b)
	{
		return (int)Math.Round(100.0 * Popularity(s, b) / 1000.0 * GuestMul[FeeLevel(s, b)]);
	}

	internal static int FeeIncomePerDay(PlayerState s, BusinessState b)
	{
		return GuestsPerDay(s, b) * Fees[FeeLevel(s, b)];
	}

	internal static int[] Celebs(PlayerState s, BusinessState b)
	{
		if (!s.Data.TryGetValue(K(b, "celebs"), out var v) || string.IsNullOrEmpty(v)) return new int[0];
		long now = NowMs();
		List<int> list = new List<int>();
		foreach (string part in v.Split(';'))
		{
			string[] kv = part.Split(':');
			if (kv.Length == 2 && int.TryParse(kv[0], out int id) && long.TryParse(kv[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long end) && end > now && id >= 1 && id <= 6) list.Add(id);
		}
		return list.ToArray();
	}

	internal static int AddCeleb(PlayerState s, BusinessState b)
	{
		long now = NowMs();
		List<string> keep = new List<string>();
		List<int> have = new List<int>();
		if (s.Data.TryGetValue(K(b, "celebs"), out var v) && !string.IsNullOrEmpty(v))
		{
			foreach (string part in v.Split(';'))
			{
				string[] kv = part.Split(':');
				if (kv.Length == 2 && int.TryParse(kv[0], out int id) && long.TryParse(kv[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long end) && end > now)
				{
					keep.Add(part);
					have.Add(id);
				}
			}
		}
		while (keep.Count >= 3)
		{
			keep.RemoveAt(0);
			have.RemoveAt(0);
		}
		int next = (int)(L(s, K(b, "celebNext")) % 6) + 1;
		for (int i = 0; i < 6 && have.Contains(next); i++) next = next % 6 + 1;
		s.Data[K(b, "celebNext")] = F(next);
		keep.Add(next + ":" + F(now + 7200000L));
		s.Data[K(b, "celebs")] = string.Join(";", keep);
		return next;
	}

	internal static int TickClub(PlayerState s, BusinessState b, int elapsed)
	{
		long num = L(s, K(b, "dayMs")) + elapsed;
		long num2 = L(s, K(b, "decayMs")) + (long)((double)elapsed * DecayPerDay(b) * DecayMul[FeeLevel(s, b)]);
		int num3 = (int)(num2 / 2880000);
		if (num3 > 0)
		{
			SetPopularity(s, b, Popularity(s, b) - num3);
			num2 -= (long)num3 * 2880000L;
		}
		s.Data[K(b, "decayMs")] = F(num2);

		int prestige = Prestige[FeeLevel(s, b)];
		if (prestige > 0)
		{
			long pm = L(s, K(b, "prestigeMs")) + (long)elapsed * prestige;
			int up = (int)(pm / 2880000);
			if (up > 0)
			{
				SetPopularity(s, b, Popularity(s, b) + up);
				pm -= (long)up * 2880000L;
			}
			s.Data[K(b, "prestigeMs")] = F(pm);
		}
		int num4 = 0;
		while (num >= 2880000)
		{
			num -= 2880000;
			int fee = FeeIncomePerDay(s, b);
			if (fee > 0) Bump(s, b, "feeEarned", Math.Min(fee, Math.Max(0, 250000 - b.Safe - DailyIncome(Popularity(s, b)))));
			int num5 = (int)Math.Min(DailyIncome(Popularity(s, b)) + fee, 250000 - b.Safe);
			if (num5 > 0)
			{
				b.Safe += num5;
				num4 += num5;
			}
		}
		s.Data[K(b, "dayMs")] = F(num);
		return num4;
	}

	internal static int Dj(PlayerState s, BusinessState b)
	{
		return (int)Math.Max(0L, Math.Min(3L, L(s, K(b, "dj"))));
	}

	internal static bool DjBooked(PlayerState s, BusinessState b, int dj)
	{
		return (L(s, K(b, "djBooked")) & (1 << dj)) != 0;
	}

	internal static long DjPrice(PlayerState s, BusinessState b, int dj)
	{
		return (Dj(s, b) == dj) ? 0 : (DjBooked(s, b, dj) ? 10000 : 100000);
	}

	internal static bool TrySetDj(PlayerState s, BusinessState b, int dj, Action save)
	{
		if (dj < 0 || dj > 3 || Dj(s, b) == dj)
		{
			return false;
		}
		long num = DjPrice(s, b, dj);
		if (!BusinessBank.CanSpend(GssiLedger.KeyOf(b), num))
		{
			return false;
		}
		bool flag = !DjBooked(s, b, dj);
		long bank = s.Bank;
		s.Data.TryGetValue(K(b, "dj"), out var value);
		s.Data.TryGetValue(K(b, "djBooked"), out var value2);
		s.Data.TryGetValue(K(b, "pop"), out var value3);
		s.Data[K(b, "dj")] = F(dj);
		s.Data[K(b, "djBooked")] = F(L(s, K(b, "djBooked")) | (1L << dj));
		SetPopularity(s, b, flag ? 1000 : (Popularity(s, b) + 100));
		try
		{
			save();
		}
		catch
		{
			s.Bank = bank;
			s.Data[K(b, "dj")] = value ?? "0";
			s.Data[K(b, "djBooked")] = value2 ?? "1";
			if (value3 != null)
			{
				s.Data[K(b, "pop")] = value3;
			}
			throw;
		}
		GssiLedger.Expense(b, num, "Диджей клуба");
		return true;
	}

	internal static int[] Technicians(PlayerState s, BusinessState b)
	{
		return Csv(s, K(b, "tech"), 5, -2);
	}

	internal static int[] Stock(PlayerState s, BusinessState b)
	{
		return Csv(s, K(b, "goods"), 7, 0);
	}

	internal static int Capacity(BusinessState b, int g)
	{
		return NightclubCatalog.GoodsPerFloor[g] * NightclubCatalog.StorageFloors(b);
	}

	internal static int TotalCapacity(BusinessState b)
	{
		int num = 0;
		for (int i = 0; i < 7; i++)
		{
			num += Capacity(b, i);
		}
		return num;
	}

	internal static int ProductionMs(BusinessState b, int g)
	{
		int ms = NightclubCatalog.GoodsMs[g] / NightclubCatalog.ProductionSpeedUp;
		return Math.Max(1000, (b.EquipmentLevel > 0) ? (ms / 2) : ms);
	}

	internal static double UnitsPerHour(BusinessState b, int g)
	{
		return 120000.0 / ProductionMs(b, g);
	}

	private static void AutoAssign(PlayerState s, BusinessState b)
	{
		int[] t = Technicians(s, b);
		int[] st = Stock(s, b);
		long done = L(s, K(b, "autoTech"));
		long was = done;
		bool changed = false;
		for (int i = 0; i < 5; i++)
		{
			if (t[i] == -2) continue;
			if (t[i] >= 0) { done |= 1L << i; continue; }
			if ((done & (1L << i)) != 0) continue;
			int pick = -1;
			for (int g = 0; g < 7 && pick < 0; g++)
			{
				if (!SourceOwned(s, g) || Array.IndexOf(t, g) >= 0 || st[g] >= Capacity(b, g)) continue;
				pick = g;
			}
			if (pick < 0) continue;
			t[i] = pick;
			done |= 1L << i;
			changed = true;
			GssiLog.Write("club stock: техник " + (i + 1) + " назначен сам на «" + NightclubCatalog.GoodsRu[pick] + "»");
		}
		if (changed) SetCsv(s, K(b, "tech"), t);
		if (done != was) s.Data[K(b, "autoTech")] = F(done);
	}

	internal static int FetchGood(PlayerState s, BusinessState b, int good, out int n)
	{
		n = 0;
		int[] st = Stock(s, b);
		int best = -1;
		double bestFill = 2.0;
		for (int g = 0; g < 7; g++)
		{
			if (good >= 0 && g != good) continue;
			if (!SourceOwned(s, g)) continue;
			int cap = Capacity(b, g);
			if (cap <= 0 || st[g] >= cap) continue;
			double fill = (double)st[g] / cap;
			if (fill < bestFill) { bestFill = fill; best = g; }
		}
		if (best >= 0) n = Math.Min(NightclubCatalog.SourceUnits(best), Capacity(b, best) - st[best]);
		return n > 0 ? best : -1;
	}

	internal static int AddGoods(PlayerState s, BusinessState b, int g, int n)
	{
		if (g < 0 || g >= 7 || n <= 0) return 0;
		int[] st = Stock(s, b);
		int add = Math.Max(0, Math.Min(n, Capacity(b, g) - st[g]));
		if (add > 0)
		{
			st[g] += add;
			SetCsv(s, K(b, "goods"), st);
			b.Stock = 0;
			foreach (int x in st) b.Stock += x;
		}
		GssiLog.Write("club stock: " + NightclubCatalog.GoodsRu[g] + " " + st[g] + "/" + Capacity(b, g) + ", привезли +" + add + " (груз)");
		return add;
	}

	private static readonly System.Collections.Generic.Dictionary<string, int> logMs = new System.Collections.Generic.Dictionary<string, int>();
	private static readonly System.Collections.Generic.Dictionary<string, int[]> madeHour = new System.Collections.Generic.Dictionary<string, int[]>();

	private static void LogHour(PlayerState s, BusinessState b, int elapsed, int[] made, int[] st, int[] tech)
	{
		if (!madeHour.TryGetValue(b.Id, out int[] acc)) { acc = new int[7]; madeHour[b.Id] = acc; logMs[b.Id] = 0; }
		for (int i = 0; i < 7; i++) acc[i] += made[i];
		logMs[b.Id] += elapsed;
		if (logMs[b.Id] < 120000) return;
		logMs[b.Id] = 0;
		for (int g = 0; g < 7; g++)
		{
			if (!SourceOwned(s, g) && st[g] == 0 && acc[g] == 0) continue;
			int idx = Array.IndexOf(tech, g);
			GssiLog.Write("club stock: " + NightclubCatalog.GoodsRu[g] + " " + st[g] + "/" + Capacity(b, g) + ", +" + acc[g] + " за час, техник " + (idx >= 0 ? (idx + 1).ToString() : "нет") + (SourceOwned(s, g) ? "" : " (нет бизнеса-источника)"));
			acc[g] = 0;
		}
	}

	internal static bool SourceOwned(PlayerState s, int g)
	{
		return g switch
		{
			0 => OwnsCategory(s, "cargo_wh") || OwnsCategory(s, "hangar"),
			1 => OwnsCategory(s, "bunker"),
			2 => OwnsCategory(s, "mc_cocaine"),
			3 => OwnsCategory(s, "mc_meth"),
			4 => OwnsCategory(s, "mc_weed"),
			5 => OwnsCategory(s, "mc_documents"),
			_ => OwnsCategory(s, "mc_cash"),
		};
	}

	private static bool OwnsCategory(PlayerState s, string c)
	{
		foreach (BusinessState value in s.Businesses.Values)
		{
			if (value.Owned && value.Category == c)
			{
				return true;
			}
		}
		return false;
	}

	internal static bool TryHireTech(PlayerState s, BusinessState b, int slot, Action save)
	{
		int[] array = Technicians(s, b);
		if (slot <= 0 || slot >= 5 || array[slot] != -2 || array[slot - 1] == -2)
		{
			return false;
		}
		long num = NightclubCatalog.TechPrices[slot];
		if (!BusinessBank.CanSpend(GssiLedger.KeyOf(b), num))
		{
			return false;
		}
		array[slot] = -1;
		SetCsv(s, K(b, "tech"), array);
		try
		{
			save();
		}
		catch
		{
			array[slot] = -2;
			SetCsv(s, K(b, "tech"), array);
			throw;
		}
		GssiLedger.Expense(b, num, "Найм техника клуба");
		return true;
	}

	internal static bool Assign(PlayerState s, BusinessState b, int slot, int g, Action save = null)
	{
		int[] array = Technicians(s, b);
		if (slot < 0 || slot >= 5 || array[slot] == -2 || g < -1 || g >= 7)
		{
			return false;
		}
		if (g >= 0 && !SourceOwned(s, g))
		{
			return false;
		}
		for (int i = 0; i < 5; i++)
		{
			if (i != slot && array[i] == g && g >= 0)
			{
				array[i] = array[slot];
			}
		}
		array[slot] = g;
		string key = K(b, "tech");
		string value;
		bool flag = s.Data.TryGetValue(key, out value);
		SetCsv(s, key, array);
		try
		{
			save?.Invoke();
		}
		catch
		{
			if (flag)
			{
				s.Data[key] = value;
			}
			else
			{
				s.Data.Remove(key);
			}
			throw;
		}
		return true;
	}

	internal static bool TryUpgrade(PlayerState state, BusinessState club, int option, Action save)
	{
		if (option < 0 || option > 2)
		{
			return false;
		}
		int equipmentLevel = club.EquipmentLevel;
		int staff = club.Staff;
		int securityLevel = club.SecurityLevel;
		int num = option switch
		{
			1 => staff,
			0 => equipmentLevel,
			_ => securityLevel,
		};
		long num2 = option switch
		{
			1 => 475000L,
			0 => 1425000L,
			_ => 695000L,
		};
		if (num != 0 || !BusinessBank.CanSpend(GssiLedger.KeyOf(club), num2))
		{
			return false;
		}
		long bank = state.Bank;
		switch (option)
		{
		case 0:
			club.EquipmentLevel = 1;
			break;
		case 1:
			club.Staff = 1;
			break;
		default:
			club.SecurityLevel = 1;
			break;
		}
		try
		{
			save();
		}
		catch
		{
			state.Bank = bank;
			club.EquipmentLevel = equipmentLevel;
			club.Staff = staff;
			club.SecurityLevel = securityLevel;
			throw;
		}
		GssiLedger.Expense(club, num2, "Улучшение клуба");
		return true;
	}

	internal static int TickGoods(PlayerState s, BusinessState b, int elapsed)
	{
		AutoAssign(s, b);
		int[] madeNow = new int[7];
		int[] array = Technicians(s, b);
		int[] array2 = Stock(s, b);
		int[] array3 = Csv(s, K(b, "goodsMs"), 7, 0);
		int num = 0;
		for (int i = 0; i < 5; i++)
		{
			int num2 = array[i];
			if (num2 >= 0 && SourceOwned(s, num2))
			{
				if (array2[num2] >= Capacity(b, num2))
				{
					array3[num2] = 0;
					continue;
				}
				long num3 = (long)array3[num2] + (long)elapsed;
				int num4 = ProductionMs(b, num2);
				int num5 = (int)Math.Min(num3 / num4, Capacity(b, num2) - array2[num2]);
				array2[num2] += num5;
				madeNow[num2] += num5;
				num += num5;
				num3 -= (long)num5 * (long)num4;
				array3[num2] = (int)((array2[num2] < Capacity(b, num2)) ? Math.Min(2147483647L, num3) : 0);
			}
		}
		SetCsv(s, K(b, "goods"), array2);
		SetCsv(s, K(b, "goodsMs"), array3);
		b.Stock = 0;
		int[] array4 = array2;
		foreach (int num6 in array4)
		{
			b.Stock += num6;
		}
		LogHour(s, b, elapsed, madeNow, array2, array);
		return num;
	}

	internal static void ClearGoods(PlayerState s, BusinessState b)
	{
		SetCsv(s, K(b, "goods"), new int[7]);
		b.Stock = 0;
	}

	internal static long GoodsValue(int[] st, int g)
	{
		long num = 0L;
		for (int i = 0; i < 7; i++)
		{
			if (g < 0 || g == i)
			{
				num += (long)st[i] * (long)NightclubCatalog.GoodsValue[i];
			}
		}
		return num;
	}

	internal static long TonyCut(long gross)
	{
		return Math.Min(100000L, gross / 10);
	}

	internal static string SaleVehicle(int crates)
	{
		return (crates <= 89) ? "speedo4" : ((crates <= 179) ? "mule4" : "pounder2");
	}

	internal static Buyer[] Buyers(PlayerState s, BusinessState b)
	{
		long num = L(s, K(b, "buyersAt"));
		long num2 = DateTime.UtcNow.Ticks / 10000;
		if (!s.Data.TryGetValue(K(b, "buyers"), out var value) || num2 - num >= 2880000)
		{
			DrawBuyers(s, b, new Random());
			s.Data.TryGetValue(K(b, "buyers"), out value);
		}
		Buyer[] array = new Buyer[3];
		string[] array2 = (value ?? "").Split(',');
		for (int i = 0; i < 3; i++)
		{
			array[i] = new Buyer();
			int num3 = i * 8;
			if (array2.Length >= num3 + 8)
			{
				int.TryParse(array2[num3], out array[i].Id);
				int.TryParse(array2[num3 + 1], out array[i].Tier);
				for (int j = 0; j < 3; j++)
				{
					int.TryParse(array2[num3 + 2 + j], out array[i].Type[j]);
					int.TryParse(array2[num3 + 5 + j], out array[i].Amount[j]);
				}
			}
		}
		return array;
	}

	internal static void DrawBuyers(PlayerState s, BusinessState b, Random rng)
	{
		List<int> list = new List<int>();
		for (int i = 0; i < 20; i++)
		{
			list.Add(i);
		}
		Buyer[] array = new Buyer[3];
		for (int i = 0; i < 3; i++)
		{
			Buyer buyer = new Buyer();
			if (i == 0 && rng.Next(0, 100) <= 4)
			{
				buyer.Id = rng.Next(21, 27);
				buyer.Tier = 2;
			}
			else
			{
				int index = rng.Next(1, 20 - i);
				buyer.Id = list[index];
				list.RemoveAt(index);
				buyer.Tier = ((i != 0) ? 1 : 0);
			}
			List<int> list2 = new List<int>();
			list2.Add(0);
			list2.Add(1);
			list2.Add(2);
			list2.Add(3);
			list2.Add(4);
			list2.Add(5);
			list2.Add(6);
			List<int> list3 = list2;
			int num = i;
			while (num > 0)
			{
				int item = array[num - 1].Type[rng.Next(0, 3)];
				if (list3.Remove(item))
				{
					num--;
				}
			}
			for (int j = 0; j < 3; j++)
			{
				int index2 = rng.Next(0, list3.Count);
				buyer.Type[j] = list3[index2];
				list3.RemoveAt(index2);
			}
			int num2 = ((i > 0) ? 1 : ((buyer.Id > 20) ? 2 : 0));
			bool flag = false;
			for (int j = 0; j < 3; j++)
			{
				int num3 = buyer.Type[j];
				buyer.Amount[j] = rng.Next(BuyerMin[num3, num2], BuyerMax[num3, num2] + 1);
				int num4 = NightclubCatalog.GoodsPerFloor[num3];
				if (i > 0 && buyer.Amount[j] > num4 * 4)
				{
					if (flag)
					{
						buyer.Amount[j] -= num4;
					}
					flag = true;
				}
			}
			array[i] = buyer;
		}
		List<string> list4 = new List<string>();
		Buyer[] array2 = array;
		foreach (Buyer buyer in array2)
		{
			list4.Add(F(buyer.Id));
			list4.Add(F(buyer.Tier));
			for (int j = 0; j < 3; j++)
			{
				list4.Add(F(buyer.Type[j]));
			}
			for (int j = 0; j < 3; j++)
			{
				list4.Add(F(buyer.Amount[j]));
			}
		}
		s.Data[K(b, "buyers")] = string.Join(",", list4);
		s.Data[K(b, "buyersAt")] = F(DateTime.UtcNow.Ticks / 10000);
	}

	internal static long BuyerValue(Buyer by)
	{
		long num = 0L;
		for (int i = 0; i < 3; i++)
		{
			num += (long)NightclubCatalog.GoodsValue[by.Type[i]] * (long)by.Amount[i];
		}
		return num + (long)Math.Round((float)num * BuyerBonus[Math.Max(0, Math.Min(2, by.Tier))]);
	}

	internal static bool BuyerHasGoods(PlayerState s, BusinessState b, Buyer by)
	{
		int[] array = Stock(s, b);
		for (int i = 0; i < 3; i++)
		{
			if (array[by.Type[i]] < by.Amount[i])
			{
				return false;
			}
		}
		return true;
	}

	internal static bool TryStartBuyerSale(PlayerState s, BusinessState b, int buyer, int variant, int seed, Action save)
	{
		if (b == null || ReadJob(s) != null || RaidActive(s) || buyer < 0 || buyer > 2)
		{
			return false;
		}
		Buyer buyer2 = Buyers(s, b)[buyer];
		if (!BuyerHasGoods(s, b, buyer2))
		{
			return false;
		}
		int[] array = Stock(s, b);
		int[] a = (int[])array.Clone();
		int[] array2 = new int[7];
		int num = 0;
		for (int i = 0; i < 3; i++)
		{
			array2[buyer2.Type[i]] += buyer2.Amount[i];
			array[buyer2.Type[i]] -= buyer2.Amount[i];
			num += buyer2.Amount[i];
		}
		long num2 = BuyerValue(buyer2);
		s.Data.TryGetValue(K(b, "buyers"), out var value);
		SetCsv(s, K(b, "goods"), array);
		b.Stock = 0;
		int[] array3 = array;
		foreach (int num3 in array3)
		{
			b.Stock += num3;
		}
		string[] array4 = new string[7];
		for (int k = 0; k < 7; k++)
		{
			array4[k] = F(array2[k]);
		}
		s.Data["club.mission"] = new Job
		{
			BusinessId = b.Id,
			Kind = 1,
			Location = b.Location,
			Variant = variant,
			Seed = seed,
			RemainingMs = 1800000,
			Crates = num,
			Payout = num2 - TonyCut(num2),
			Sold = string.Join(",", array4)
		}.Encode();
		DrawBuyers(s, b, new Random(seed));
		try
		{
			save();
		}
		catch
		{
			SetCsv(s, K(b, "goods"), a);
			s.Data.Remove("club.mission");
			if (value != null)
			{
				s.Data[K(b, "buyers")] = value;
			}
			throw;
		}
		return true;
	}

	private static long NowMs()
	{
		return DateTime.UtcNow.Ticks / 10000;
	}

	internal static int SellCooldownLeft(PlayerState s, BusinessState b)
	{
		return (int)Math.Max(0L, Math.Min(300000L, L(s, K(b, "sellEnd")) + 300000 - NowMs()));
	}

	internal static int ManagementCooldownLeft(PlayerState s, BusinessState b)
	{
		return (int)Math.Max(0L, Math.Min(300000L, L(s, K(b, "manageEnd")) + 300000 - NowMs()));
	}

	internal static Job ReadJob(PlayerState s)
	{
		if (!s.Data.TryGetValue("club.mission", out var value))
		{
			return null;
		}
		string[] array = value.Split(':');
		if (array.Length != 10)
		{
			return null;
		}
		long[] array2 = new long[8];
		for (int i = 0; i < 8; i++)
		{
			if (!long.TryParse(array[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out array2[i]))
			{
				return null;
			}
		}
		Job job = new Job();
		job.BusinessId = array[0];
		job.Kind = (int)array2[0];
		job.Location = (int)array2[1];
		job.Variant = (int)array2[2];
		job.Stage = (int)array2[3];
		job.Seed = (int)array2[4];
		job.RemainingMs = (int)array2[5];
		job.Crates = (int)array2[6];
		job.Payout = array2[7];
		job.Sold = array[9];
		Job job2 = job;
		return (job2.Location >= 0 && job2.Location < NightclubCatalog.Sites.Length) ? job2 : null;
	}

	internal static void Update(PlayerState s, Job j)
	{
		if (s.Data.ContainsKey("club.mission"))
		{
			s.Data["club.mission"] = j.Encode();
		}
	}

	internal static bool TryStartPromotion(PlayerState s, BusinessState b, int variant, int seed, Action save)
	{
		if (b == null || ReadJob(s) != null)
		{
			return false;
		}
		s.Data["club.mission"] = new Job
		{
			BusinessId = b.Id,
			Kind = 0,
			Location = b.Location,
			Variant = variant,
			Seed = seed,
			RemainingMs = 900000
		}.Encode();
		try
		{
			save();
		}
		catch
		{
			s.Data.Remove("club.mission");
			throw;
		}
		return true;
	}

	internal static bool TryStartSale(PlayerState s, BusinessState b, int g, int variant, int seed, Action save)
	{
		if (b == null || ReadJob(s) != null || RaidActive(s))
		{
			return false;
		}
		int[] array = Stock(s, b);
		int[] array2 = (int[])array.Clone();
		int[] array3 = new int[7];
		int num = 0;
		for (int i = 0; i < 7; i++)
		{
			if (g < 0 || g == i)
			{
				array3[i] = array[i];
				num += array[i];
				array[i] = 0;
			}
		}
		if (num == 0)
		{
			return false;
		}
		long num2 = GoodsValue(array2, g);
		SetCsv(s, K(b, "goods"), array);
		b.Stock = 0;
		int[] array4 = array;
		foreach (int num3 in array4)
		{
			b.Stock += num3;
		}
		string[] array5 = new string[7];
		for (int i = 0; i < 7; i++)
		{
			array5[i] = F(array3[i]);
		}
		s.Data["club.mission"] = new Job
		{
			BusinessId = b.Id,
			Kind = 1,
			Location = b.Location,
			Variant = variant,
			Seed = seed,
			RemainingMs = 1800000,
			Crates = num,
			Payout = num2 - TonyCut(num2),
			Sold = string.Join(",", array5)
		}.Encode();
		try
		{
			save();
		}
		catch
		{
			SetCsv(s, K(b, "goods"), array2);
			s.Data.Remove("club.mission");
			throw;
		}
		return true;
	}

	internal static bool Finish(PlayerState s, Job j, bool success, bool canceled, Action save)
	{
		if (!s.Data.TryGetValue("club.mission", out var value))
		{
			return false;
		}
		s.Businesses.TryGetValue(j.BusinessId, out var value2);
		long bank = s.Bank;
		string value3 = null;
		string value4 = null;
		if (value2 != null)
		{
			s.Data.TryGetValue(K(value2, "goods"), out value3);
			s.Data.TryGetValue(K(value2, "pop"), out value4);
		}
		if (value2 != null)
		{
			s.Data[K(value2, (j.Kind == 0) ? "manageEnd" : "sellEnd")] = F(NowMs());
		}
		if (j.Kind == 0)
		{
			if (success && value2 != null)
			{
				SetPopularity(s, value2, 1000);
				if (j.Variant == 2)
				{
					int celeb = AddCeleb(s, value2);
					GssiLog.Write("club: celebrity " + celeb + " will visit " + value2.Id);
				}
			}
		}
		else if (canceled && value2 != null)
		{
			int[] array = Stock(s, value2);
			string[] array2 = j.Sold.Split(',');
			for (int i = 0; i < 7 && i < array2.Length; i++)
			{
				if (int.TryParse(array2[i], out var result))
				{
					array[i] += result;
				}
			}
			SetCsv(s, K(value2, "goods"), array);
		}
		else if (success)
		{
			GssiLedger.Income("nightclub", j.Payout, "Продажа товара клуба");
			NightclubTrophies.AddSold(s, j.BusinessId, j.Sold);
		}
		s.Data.Remove("club.mission");
		try
		{
			save();
		}
		catch
		{
			s.Bank = bank;
			if (value2 != null)
			{
				if (value3 != null)
				{
					s.Data[K(value2, "goods")] = value3;
				}
				if (value4 != null)
				{
					s.Data[K(value2, "pop")] = value4;
				}
			}
			s.Data["club.mission"] = value;
			throw;
		}
		return true;
	}

	internal static bool RaidActive(PlayerState s)
	{
		return s.Data.ContainsKey("club.raid");
	}

	internal static int RaidKind(PlayerState s)
	{
		string value;
		int result;
		return (s.Data.TryGetValue("club.raid", out value) && int.TryParse(value.Split(':')[0], out result)) ? result : (-1);
	}

	internal static int RaidRemaining(PlayerState s)
	{
		string value;
		int result;
		return (s.Data.TryGetValue("club.raid", out value) && value.Split(':').Length > 1 && int.TryParse(value.Split(':')[1], out result)) ? result : 0;
	}

	internal static void SetRaid(PlayerState s, int kind, int remaining)
	{
		s.Data["club.raid"] = F(kind) + ":" + F(Math.Max(0, remaining));
	}

	internal static int TickRaids(PlayerState s, BusinessState b, int elapsed)
	{
		if (RaidActive(s) || ReadJob(s) != null)
		{
			return -1;
		}
		int num = ((b.SecurityLevel <= 0) ? 1 : 2);
		int[] array = Stock(s, b);
		int num2 = 0;
		int[] array2 = array;
		foreach (int num3 in array2)
		{
			num2 += num3;
		}
		if (num2 * 5 >= TotalCapacity(b))
		{
			long num4 = L(s, K(b, "raidW")) + elapsed;
			if (num4 >= 21600000L * (long)num)
			{
				s.Data.Remove(K(b, "raidW"));
				SetRaid(s, 0, 1800000);
				return 0;
			}
			s.Data[K(b, "raidW")] = F(num4);
		}
		long num5 = L(s, K(b, "raidG")) + elapsed;
		if (num5 >= 14400000L * (long)num)
		{
			s.Data.Remove(K(b, "raidG"));
			SetRaid(s, 1, 1800000);
			return 1;
		}
		s.Data[K(b, "raidG")] = F(num5);
		return -1;
	}

	internal static void FinishRaid(PlayerState s, BusinessState b, bool defended, Action save)
	{
		if (!s.Data.TryGetValue("club.raid", out var value))
		{
			return;
		}
		int num = RaidKind(s);
		string value2 = null;
		string value3 = null;
		if (b != null)
		{
			s.Data.TryGetValue(K(b, "goods"), out value2);
			s.Data.TryGetValue(K(b, "pop"), out value3);
		}
		if (!defended && b != null)
		{
			if (num == 0)
			{
				SetCsv(s, K(b, "goods"), new int[7]);
				b.Stock = 0;
			}
			else
			{
				SetPopularity(s, b, Popularity(s, b) - 250);
			}
		}
		s.Data.Remove("club.raid");
		try
		{
			save();
		}
		catch
		{
			if (b != null)
			{
				if (value2 != null)
				{
					s.Data[K(b, "goods")] = value2;
				}
				if (value3 != null)
				{
					s.Data[K(b, "pop")] = value3;
				}
			}
			s.Data["club.raid"] = value;
			throw;
		}
	}

	internal static readonly string[] DeliveryModels = new string[3] { "speedo4", "mule4", "pounder2" };

	internal static string DeliveryKey(BusinessState b, int i)
	{
		return b.Id + ".dv." + DeliveryModels[i];
	}

	internal static VehicleSnapshot Delivery(PlayerState s, BusinessState b, int i)
	{
		if (s == null || b == null || i < 0 || i >= DeliveryModels.Length || !s.Data.TryGetValue(DeliveryKey(b, i), out var text))
		{
			return null;
		}
		try
		{
			return VehicleSnapshot.Deserialize(text);
		}
		catch (Exception ex)
		{
			GssiLog.Write("club delivery vehicle " + DeliveryKey(b, i) + ": " + ex.Message);
			return null;
		}
	}

	internal static void SaveDelivery(PlayerState s, BusinessState b, int i, Vehicle v)
	{
		if (s == null || b == null || v == null || !v.Exists() || i < 0 || i >= DeliveryModels.Length)
		{
			return;
		}
		s.Data[DeliveryKey(b, i)] = VehicleSnapshot.Capture(v).Serialize();
		GssiLog.Write("club: delivery vehicle " + DeliveryModels[i] + " saved for " + b.Id);
	}

	internal static void ApplyDelivery(PlayerState s, string businessId, Vehicle v)
	{
		if (s == null || v == null || !v.Exists() || businessId == null || !s.Businesses.TryGetValue(businessId, out var b))
		{
			return;
		}
		for (int i = 0; i < DeliveryModels.Length; i++)
		{
			if (v.Model == new Model(DeliveryModels[i]))
			{
				VehicleSnapshot snap = Delivery(s, b, i);
				if (snap != null)
				{
					snap.Apply(v);
					GssiLog.Write("club: delivery vehicle " + DeliveryModels[i] + " tuned from " + b.Id);
				}
				return;
			}
		}
	}

	internal static bool TerrorbyteHere(PlayerState s, BusinessState b)
	{
		return s != null && b != null && TerrorbyteCore.ClubId(s) == b.Id;
	}
}
