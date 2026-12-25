using System;
using System.Globalization;

namespace GssiLife;

internal static class AgencyCore
{
	internal struct Offer
	{
		internal int Type;

		internal int Difficulty;

		internal int Reward;
	}

	internal const long RefreshMs = 3600000L;

	internal const long CooldownMs = 300000L;

	private static readonly double[] TypeWeight = new double[6] { 0.5, 0.5, 0.5, 0.5, 0.5, 0.5 };

	private static readonly double[] DiffWeight = new double[3] { 0.6, 0.2, 0.2 };

	internal static readonly int[] MinReward = new int[3] { 31000, 44000, 60000 };

	internal static readonly int[] MaxReward = new int[3] { 42000, 56000, 70000 };

	internal static readonly string[][] Files = new string[6][]
	{
		new string[2] { "Fixer_Contract_Recovery_Package_1", "Fixer_Contract_Recovery_Package_2" },
		new string[3] { "Fixer_Contract_Recovery_Vehicle_1", "Fixer_Contract_Recovery_Vehicle_2", "Fixer_Contract_Recovery_Vehicle_3" },
		new string[5] { "Fixer_Contract_Assault_1", "Fixer_Contract_Assault_2", "Fixer_Contract_Assault_3", "Fixer_Contract_Assault_4", "Fixer_Contract_Assault_5" },
		new string[5] { "Fixer_Contract_Rescue_1", "Fixer_Contract_Rescue_2", "Fixer_Contract_Rescue_3", "Fixer_Contract_Rescue_4", "Fixer_Contract_Rescue_5" },
		new string[5] { "Fixer_Contract_Protect_1", "Fixer_Contract_Protect_2", "Fixer_Contract_Protect_3", "Fixer_Contract_Protect_4", "Fixer_Contract_Protect_5" },
		new string[5] { "Fixer_Contract_Tail_1", "Fixer_Contract_Tail_2", "Fixer_Contract_Tail_3", "Fixer_Contract_Tail_4", "Fixer_Contract_Tail_5" }
	};

	private static string K(BusinessState b, string k)
	{
		return b.Id + "." + k;
	}

	private static long Get(PlayerState s, string key)
	{
		string value;
		long result;
		return (s.Data.TryGetValue(key, out value) && long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result)) ? result : 0;
	}

	private static void Set(PlayerState s, string key, long v)
	{
		s.Data[key] = v.ToString(CultureInfo.InvariantCulture);
	}

	private static int Pick(Random r, double[] w)
	{
		double num = 0.0;
		foreach (double num2 in w)
		{
			num += num2;
		}
		double num3 = r.NextDouble() * num;
		double num4 = 0.0;
		for (int j = 0; j < w.Length; j++)
		{
			num4 += w[j];
			if (num3 < num4)
			{
				return j;
			}
		}
		return 0;
	}

	internal static Offer[] Generate(Random r)
	{
		Offer[] array = new Offer[3];
		for (int i = 0; i < 3; i++)
		{
			int num = 0;
			int num2;
			do
			{
				num2 = Pick(r, TypeWeight);
			}
			while (num++ < 100 && ((i > 0 && num2 == array[0].Type) || (i > 1 && num2 == array[1].Type)));
			double[] array2 = (double[])DiffWeight.Clone();
			if (num2 != 0 && num2 != 1)
			{
				array2[2] = 0.0;
			}
			int num3 = Pick(r, array2);
			int num4 = MinReward[num3] + r.Next(MaxReward[num3] - MinReward[num3]);
			num4 = (int)Math.Ceiling((double)num4 / 500.0) * 500;
			ref Offer reference = ref array[i];
			reference = new Offer
			{
				Type = num2,
				Difficulty = num3,
				Reward = Math.Min(MaxReward[num3], num4)
			};
		}
		return array;
	}

	internal static Offer[] Offers(PlayerState s, BusinessState b, Random r)
	{
		if (s.Data.TryGetValue(K(b, "secOffers"), out var value))
		{
			string[] array = value.Split(',');
			if (array.Length == 9)
			{
				Offer[] array2 = new Offer[3];
				for (int i = 0; i < 3; i++)
				{
					ref Offer reference = ref array2[i];
					reference = new Offer
					{
						Type = int.Parse(array[i * 3], CultureInfo.InvariantCulture),
						Difficulty = int.Parse(array[i * 3 + 1], CultureInfo.InvariantCulture),
						Reward = int.Parse(array[i * 3 + 2], CultureInfo.InvariantCulture)
					};
				}
				return array2;
			}
		}
		Offer[] array3 = Generate(r);
		Store(s, b, array3);
		return array3;
	}

	private static void Store(PlayerState s, BusinessState b, Offer[] o)
	{
		string[] array = new string[9];
		for (int i = 0; i < 3; i++)
		{
			array[i * 3] = o[i].Type.ToString(CultureInfo.InvariantCulture);
			array[i * 3 + 1] = o[i].Difficulty.ToString(CultureInfo.InvariantCulture);
			array[i * 3 + 2] = o[i].Reward.ToString(CultureInfo.InvariantCulture);
		}
		s.Data[K(b, "secOffers")] = string.Join(",", array);
		Set(s, K(b, "secRefreshMs"), 3600000L);
	}

	internal static bool Tick(PlayerState s, BusinessState b, long elapsedMs, Random r)
	{
		long num = Get(s, K(b, "secCooldownMs"));
		if (num > 0)
		{
			Set(s, K(b, "secCooldownMs"), Math.Max(0L, num - elapsedMs));
		}
		if (!s.Data.ContainsKey(K(b, "secOffers")))
		{
			return false;
		}
		long num2 = Get(s, K(b, "secRefreshMs")) - elapsedMs;
		if (num2 > 0)
		{
			Set(s, K(b, "secRefreshMs"), num2);
			return false;
		}
		Store(s, b, Generate(r));
		return true;
	}

	internal static long CooldownLeft(PlayerState s, BusinessState b)
	{
		return Get(s, K(b, "secCooldownMs"));
	}

	internal static int Completed(PlayerState s, BusinessState b)
	{
		return (int)Get(s, b.Id + ".contracts");
	}

	internal static int TypeCount(PlayerState s, BusinessState b, int type)
	{
		return (int)Get(s, K(b, "secType" + type));
	}

	internal static long Earnings(PlayerState s, BusinessState b)
	{
		return Get(s, K(b, "secEarned"));
	}

	internal static bool TryStart(PlayerState s, BusinessState b, int index, Random r, Action save)
	{
		if (b == null || index < 0 || index > 2 || s.Data.ContainsKey(K(b, "secActive")) || CooldownLeft(s, b) > 0)
		{
			return false;
		}
		Offer offer = Offers(s, b, r)[index];
		string[] array = Files[offer.Type];
		s.Data[K(b, "secActive")] = offer.Type + ":" + offer.Difficulty + ":" + offer.Reward + ":" + array[r.Next(array.Length)];
		try
		{
			save();
		}
		catch
		{
			s.Data.Remove(K(b, "secActive"));
			throw;
		}
		return true;
	}

	internal static bool Active(PlayerState s, BusinessState b, out int type, out int difficulty, out int reward, out string file)
	{
		type = (difficulty = (reward = 0));
		file = null;
		if (b == null || !s.Data.TryGetValue(K(b, "secActive"), out var value))
		{
			return false;
		}
		string[] array = value.Split(':');
		if (array.Length != 4)
		{
			s.Data.Remove(K(b, "secActive"));
			return false;
		}
		type = int.Parse(array[0], CultureInfo.InvariantCulture);
		difficulty = int.Parse(array[1], CultureInfo.InvariantCulture);
		reward = int.Parse(array[2], CultureInfo.InvariantCulture);
		file = array[3];
		return true;
	}

	internal static long Finish(PlayerState s, BusinessState b, bool success, Action save)
	{
		if (!Active(s, b, out var type, out var _, out var reward, out var _))
		{
			return 0L;
		}
		s.Data.Remove(K(b, "secActive"));
		Set(s, K(b, "secCooldownMs"), 300000L);
		long num = 0L;
		if (success)
		{
			num = reward;
			GssiLedger.Income("agency", num, "Контракт агентства");
			Set(s, b.Id + ".contracts", Completed(s, b) + 1);
			Set(s, K(b, "secType" + type), TypeCount(s, b, type) + 1);
			Set(s, K(b, "secEarned"), Earnings(s, b) + num);
		}
		save();
		return num;
	}
}
