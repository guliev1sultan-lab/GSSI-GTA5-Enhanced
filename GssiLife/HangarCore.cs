using System;
using System.Collections.Generic;
using System.Globalization;

namespace GssiLife;

internal static class HangarCore
{
	internal sealed class Job
	{
		internal string BusinessId;

		internal int Kind;

		internal int Location;

		internal int Type;

		internal int Crates;

		internal int Variant;

		internal int Stage;

		internal int Seed;

		internal int RemainingMs;

		internal int Drops;

		internal long Payout;

		internal string Sold = "";

		internal string Encode()
		{
			return string.Join(":", BusinessId, F(Kind), F(Location), F(Type), F(Crates), F(Variant), F(Stage), F(Seed), F(RemainingMs), F(Drops), F(Payout), (Sold.Length == 0) ? "-" : Sold);
		}
	}

	private const string JobKey = "hangar.mission";

	private const string RoosterKey = "hangar.rooster";

	internal const int SourceTimeMs = 1800000;

	internal const int LandSaleMs = 1200000;

	internal const int AirSaleMs = 1800000;

	internal const int AirDrops = 5;

	internal static Func<int> FrontBonus;

	private static string F(long v)
	{
		return v.ToString(CultureInfo.InvariantCulture);
	}

	internal static BusinessState Owned(PlayerState s)
	{
		return BusinessKit.Owned(s, "hangar", HangarCatalog.Sites.Length, (int i) => HangarCatalog.Sites[i].Entrance);
	}

	private static string CargoKey(BusinessState b)
	{
		return b.Id + ".cargo";
	}

	internal static int[] Cargo(PlayerState s, BusinessState b)
	{
		int[] array = new int[8];
		if (b != null && s.Data.TryGetValue(CargoKey(b), out var value))
		{
			string[] array2 = value.Split(',');
			for (int i = 0; i < 8 && i < array2.Length; i++)
			{
				int.TryParse(array2[i], out array[i]);
			}
		}
		return array;
	}

	internal static int RemoveShare(PlayerState s, BusinessState b, float share)
	{
		int[] c = Cargo(s, b);
		int lost = 0;
		for (int i = 0; i < c.Length; i++)
		{
			int k = (int)Math.Ceiling(c[i] * share);
			k = Math.Min(k, c[i]);
			c[i] -= k;
			lost += k;
		}
		SetCargo(s, b, c);
		return lost;
	}

	private static void SetCargo(PlayerState s, BusinessState b, int[] c)
	{
		string[] array = new string[8];
		int num = 0;
		for (int i = 0; i < 8; i++)
		{
			c[i] = Math.Max(0, c[i]);
			array[i] = F(c[i]);
			num += c[i];
		}
		s.Data[CargoKey(b)] = string.Join(",", array);
		b.Stock = num;
	}

	internal static int Total(int[] c)
	{
		int num = 0;
		foreach (int num2 in c)
		{
			num += num2;
		}
		return num;
	}

	internal static int BonusPercent(int type, int count)
	{
		return HangarCatalog.Group(type) switch
		{
			0 => count / 25 * 35,
			1 => count / 10 * 12,
			_ => count / 5 * 5,
		};
	}

	internal static long Value(int type, int count)
	{
		return (long)count * 30000L * (100 + BonusPercent(type, count)) / 100;
	}

	internal static long SaleValue(int[] c, int type)
	{
		long num = 0L;
		for (int i = 0; i < 8; i++)
		{
			if (type < 0 || type == i)
			{
				num += Value(i, c[i]);
			}
		}
		return num;
	}

	internal static int AddCrates(PlayerState s, BusinessState b, int type, int crates)
	{
		int[] array = Cargo(s, b);
		int val = 50 - Total(array);
		int num = Math.Max(0, Math.Min(val, crates));
		array[type] += num;
		SetCargo(s, b, array);
		return num;
	}

	internal static int CooldownMs(int type, int crates)
	{
		return (4 - HangarCatalog.Group(type) + Math.Max(0, crates - 1)) * 60000;
	}

	private static string CdKey(int type)
	{
		return "hangar.cd." + type;
	}

	internal static int Cooldown(PlayerState s, int type)
	{
		string value;
		int result;
		return (s.Data.TryGetValue(CdKey(type), out value) && int.TryParse(value, out result)) ? Math.Max(0, result) : 0;
	}

	internal static void TickCooldowns(PlayerState s, int elapsed)
	{
		for (int i = 0; i < 8; i++)
		{
			int num = Cooldown(s, i);
			if (num > 0)
			{
				num = Math.Max(0, num - elapsed);
				if (num == 0)
				{
					s.Data.Remove(CdKey(i));
				}
				else
				{
					s.Data[CdKey(i)] = F(num);
				}
			}
		}
	}

	internal static bool RoosterBusy(PlayerState s)
	{
		return s.Data.ContainsKey("hangar.rooster");
	}

	internal static bool TryHireRooster(PlayerState s, BusinessState b, Random rng, Action save)
	{
		if (b == null || RoosterBusy(s) || !BusinessBank.CanSpend(GssiLedger.KeyOf(b), 25000) || Total(Cargo(s, b)) >= 50)
		{
			return false;
		}
		s.Data["hangar.rooster"] = F(2880000L) + ":" + F(rng.Next(8)) + ":" + F(1 + rng.Next(2));
		try
		{
			save();
		}
		catch
		{
			s.Data.Remove("hangar.rooster");
			throw;
		}
		GssiLedger.Expense(b, 25000, "Закупка груза (Рустер)");
		return true;
	}

	internal static int TickRooster(PlayerState s, BusinessState b, int elapsed, Action save, out int type)
	{
		type = -1;
		if (b == null || !s.Data.TryGetValue("hangar.rooster", out var value))
		{
			return 0;
		}
		string[] array = value.Split(':');
		if (array.Length != 3 || !int.TryParse(array[0], out var result) || !int.TryParse(array[1], out var result2) || !int.TryParse(array[2], out var result3) || result2 < 0 || result2 >= 8 || result3 < 1 || result3 > 2)
		{
			s.Data.Remove("hangar.rooster");
			return 0;
		}
		result -= elapsed;
		if (result > 0)
		{
			s.Data["hangar.rooster"] = F(result) + ":" + F(result2) + ":" + F(result3);
			return 0;
		}
		string key = CargoKey(b);
		int stock = b.Stock;
		string value2;
		bool flag = s.Data.TryGetValue(key, out value2);
		s.Data["hangar.rooster"] = "0:" + F(result2) + ":" + F(result3);
		if (Total(Cargo(s, b)) + result3 > 50)
		{
			return 0;
		}
		try
		{
			AddCrates(s, b, result2, result3);
			s.Data.Remove("hangar.rooster");
			save();
		}
		catch
		{
			s.Data["hangar.rooster"] = "0:" + F(result2) + ":" + F(result3);
			if (flag)
			{
				s.Data[key] = value2;
			}
			else
			{
				s.Data.Remove(key);
			}
			b.Stock = stock;
			throw;
		}
		type = result2;
		return result3;
	}

	internal static int RoosterLeftMs(PlayerState s)
	{
		string value;
		int result;
		return (s.Data.TryGetValue("hangar.rooster", out value) && int.TryParse(value.Split(':')[0], out result)) ? Math.Max(0, result) : 0;
	}

	internal static Job ReadJob(PlayerState s)
	{
		if (!s.Data.TryGetValue("hangar.mission", out var value))
		{
			return null;
		}
		string[] array = value.Split(':');
		if (array.Length != 12)
		{
			return null;
		}
		long[] array2 = new long[10];
		for (int i = 0; i < 10; i++)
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
		job.Type = (int)array2[2];
		job.Crates = (int)array2[3];
		job.Variant = (int)array2[4];
		job.Stage = (int)array2[5];
		job.Seed = (int)array2[6];
		job.RemainingMs = (int)array2[7];
		job.Drops = (int)array2[8];
		job.Payout = array2[9];
		job.Sold = ((array[11] == "-") ? "" : array[11]);
		Job job2 = job;
		if (job2.Location < 0 || job2.Location >= HangarCatalog.Sites.Length || job2.Kind < 0 || job2.Kind > 2)
		{
			return null;
		}
		return job2;
	}

	internal static void Update(PlayerState s, Job j)
	{
		if (s.Data.ContainsKey("hangar.mission"))
		{
			s.Data["hangar.mission"] = j.Encode();
		}
	}

	internal static bool TryStartSource(PlayerState s, BusinessState b, int type, int variant, int seed, Action save)
	{
		if (b == null || ReadJob(s) != null || type < 0 || type > 7 || Cooldown(s, type) > 0 || Total(Cargo(s, b)) >= 50)
		{
			return false;
		}
		s.Data["hangar.mission"] = new Job
		{
			BusinessId = b.Id,
			Kind = 0,
			Location = b.Location,
			Type = type,
			Crates = 1,
			Variant = variant,
			Seed = seed,
			RemainingMs = 1800000
		}.Encode();
		try
		{
			save();
		}
		catch
		{
			s.Data.Remove("hangar.mission");
			throw;
		}
		return true;
	}

	internal static bool TryStartSale(PlayerState s, BusinessState b, int type, bool air, int seed, Action save)
	{
		if (b == null || ReadJob(s) != null)
		{
			return false;
		}
		int[] array = Cargo(s, b);
		int[] array2 = new int[8];
		int num = 0;
		for (int i = 0; i < 8; i++)
		{
			if (type < 0 || type == i)
			{
				array2[i] = array[i];
				num += array[i];
			}
		}
		if (num == 0)
		{
			return false;
		}
		long num2 = SaleValue(array, type);
		if (FrontBonus != null)
		{
			num2 = num2 * (100 + FrontBonus()) / 100;
		}
		int[] c = (int[])array.Clone();
		for (int i = 0; i < 8; i++)
		{
			array[i] -= array2[i];
		}
		SetCargo(s, b, array);
		string[] array3 = new string[8];
		for (int i = 0; i < 8; i++)
		{
			array3[i] = F(array2[i]);
		}
		s.Data["hangar.mission"] = new Job
		{
			BusinessId = b.Id,
			Kind = ((!air) ? 1 : 2),
			Location = b.Location,
			Type = type,
			Crates = num,
			Seed = seed,
			RemainingMs = (air ? 1800000 : 1200000),
			Payout = num2,
			Sold = string.Join(",", array3)
		}.Encode();
		try
		{
			save();
		}
		catch
		{
			SetCargo(s, b, c);
			s.Data.Remove("hangar.mission");
			throw;
		}
		return true;
	}

	internal static bool Finish(PlayerState s, Job j, bool success, bool canceled, Action save)
	{
		if (!s.Data.TryGetValue("hangar.mission", out var value))
		{
			return false;
		}
		s.Businesses.TryGetValue(j.BusinessId, out var value2);
		long bank = s.Bank;
		int[] array = ((value2 != null) ? Cargo(s, value2) : null);
		int num = Cooldown(s, Math.Max(0, j.Type));
		if (j.Kind == 0)
		{
			if (success && value2 != null && value2.Owned)
			{
				AddCrates(s, value2, j.Type, j.Crates);
				s.Data[CdKey(j.Type)] = F(CooldownMs(j.Type, j.Crates));
			}
		}
		else if (canceled && j.Drops == 0)
		{
			if (value2 != null && value2.Owned)
			{
				int[] array2 = Cargo(s, value2);
				string[] array3 = j.Sold.Split(',');
				for (int i = 0; i < 8 && i < array3.Length; i++)
				{
					if (int.TryParse(array3[i], out var result))
					{
						array2[i] += result;
					}
				}
				SetCargo(s, value2, array2);
			}
		}
		else
		{
			long num2 = ((j.Kind == 2) ? (j.Payout * Math.Min(5, j.Drops) / 5) : (success ? j.Payout : 0));
			num2 = (long)(num2 * WarehouseHeat.Market(s, "hangar", "hangar"));
			GssiLedger.Income("hangar", num2, "Продажа груза ангара");
			j.Payout = num2;
		}
		s.Data.Remove("hangar.mission");
		try
		{
			save();
		}
		catch
		{
			s.Bank = bank;
			if (value2 != null && array != null)
			{
				SetCargo(s, value2, array);
			}
			if (num > 0)
			{
				s.Data[CdKey(Math.Max(0, j.Type))] = F(num);
			}
			else
			{
				s.Data.Remove(CdKey(Math.Max(0, j.Type)));
			}
			s.Data["hangar.mission"] = value;
			throw;
		}
		return true;
	}

	internal static void Relocate(PlayerState s, BusinessState from, BusinessState to)
	{
		if (from != null && to != null && from != to)
		{
			SetCargo(s, to, Cargo(s, from));
			s.Data.Remove(CargoKey(from));
			from.Stock = 0;
		}
	}

	internal static bool TryPurchase(PlayerState state, PropertyOffer offer, PurchaseOptions options, Action save)
	{

		if (offer.Category != "hangar" || (state.Businesses.TryGetValue(offer.Id, out BusinessState same) && same.Owned))
		{
			return false;
		}
		BusinessState businessState = PropertyRegistry.SingleOwner("hangar") ? Owned(state) : null;
		if (businessState != null && (businessState.Location == offer.Location || ReadJob(state) != null))
		{
			return false;
		}
		Dictionary<string, long> dictionary = new Dictionary<string, long>();
		if (businessState != null)
		{
			dictionary.Add(businessState.Id, HangarCatalog.Sites[businessState.Location].Price);
		}
		if (!GangLink.CanBuy(offer.Category, offer.Location))
		{
			return false;
		}
		PurchaseQuote purchaseQuote = Market.Quote(state, offer, options, dictionary);
		if (state.Bank < purchaseQuote.Total)
		{
			return false;
		}
		state.Businesses.TryGetValue(offer.Id, out var value);
		BusinessState businessState2 = value?.Copy();
		BusinessState businessState3 = businessState?.Copy();
		Dictionary<string, string> dictionary2 = new Dictionary<string, string>(state.Data);
		long bank = state.Bank;
		try
		{
			BusinessState businessState4 = Market.Buy(state, offer, options, purchaseQuote);
			businessState4.PaidPrice = offer.BasePrice;
			Relocate(state, businessState, businessState4);
			save();
			return true;
		}
		catch
		{
			state.Bank = bank;
			if (businessState3 != null)
			{
				state.Businesses[businessState3.Id] = businessState3;
			}
			if (businessState2 == null)
			{
				state.Businesses.Remove(offer.Id);
			}
			else
			{
				state.Businesses[offer.Id] = businessState2;
			}
			state.Data.Clear();
			foreach (KeyValuePair<string, string> item in dictionary2)
			{
				state.Data.Add(item.Key, item.Value);
			}
			throw;
		}
	}
}
