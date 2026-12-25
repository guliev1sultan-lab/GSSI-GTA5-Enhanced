using System;
using System.Globalization;
using GTA;
using GTA.UI;

namespace GssiLife;

internal static class SalvageTow
{
	internal static int Reputation(PlayerState s, BusinessState b)
	{
		int result = 0;
		if (s.Data.TryGetValue(b.Id + ".rep", out var value))
		{
			int.TryParse(value, out result);
		}
		return Math.Max(0, Math.Min(6, result));
	}

	internal static void SetReputation(PlayerState s, BusinessState b, int n)
	{
		s.Data[b.Id + ".rep"] = Math.Max(0, Math.Min(6, n)).ToString(CultureInfo.InvariantCulture);
	}

	private static string LiftKey(BusinessState b, int i)
	{
		return b.Id + ".lift" + i;
	}

	internal static bool LiftOccupied(PlayerState s, BusinessState b, int lift)
	{
		return s.Data.ContainsKey(LiftKey(b, lift));
	}

	internal static int FreeLift(PlayerState s, BusinessState b)
	{
		for (int i = 0; i < 2; i++)
		{
			if (!s.Data.ContainsKey(LiftKey(b, i)))
			{
				return i;
			}
		}
		return -1;
	}

	internal static bool StartLift(PlayerState s, BusinessState b, int lift, int payout, bool staff, Action save = null)
	{
		string key = LiftKey(b, lift);
		if (lift < 0 || lift >= 2 || payout <= 0 || s.Data.ContainsKey(key))
		{
			return false;
		}
		string key2 = b.Id + ".rep";
		string value;
		bool flag = s.Data.TryGetValue(key2, out value);
		s.Data.Remove(key + ".done");
		s.Data[key] = (staff ? 1440000 : 2880000).ToString(CultureInfo.InvariantCulture) + ":" + payout.ToString(CultureInfo.InvariantCulture);
		SetReputation(s, b, Reputation(s, b) + 1);
		try
		{
			save?.Invoke();
		}
		catch
		{
			s.Data.Remove(key);
			if (flag)
			{
				s.Data[key2] = value;
			}
			else
			{
				s.Data.Remove(key2);
			}
			throw;
		}
		return true;
	}

	internal static bool PayLift(PlayerState state, BusinessState business, int lift, int payout, int playerMoney, Action save)
	{
		string key = LiftKey(business, lift);
		if (!state.Data.TryGetValue(key, out var value) || payout <= 0 || (long)playerMoney + (long)payout > int.MaxValue)
		{
			return false;
		}
		long bank = state.Bank;
		GssiLedger.Income("salvage_yard", payout, "Свалка: машина разобрана");
		state.Data.Remove(key);
		state.Data[key + ".done"] = "1";
		try
		{
			save();
		}
		catch
		{
			state.Bank = bank;
			state.Data[key] = value;
			throw;
		}
		return true;
	}

	internal static void TickLifts(PlayerState s, BusinessState b, Action save)
	{
		for (int i = 0; i < 2; i++)
		{
			if (!s.Data.TryGetValue(LiftKey(b, i), out var value))
			{
				continue;
			}
			string[] array = value.Split(':');
			if (array.Length != 2 || !int.TryParse(array[0], out var result) || !int.TryParse(array[1], out var result2))
			{
				s.Data.Remove(LiftKey(b, i));
				continue;
			}
			result -= 1000;
			if (result > 0)
			{
				s.Data[LiftKey(b, i)] = result + ":" + result2;
			}
			else if (result2 <= 0)
			{
				s.Data.Remove(LiftKey(b, i));
			}
			else if (PayLift(s, b, i, result2, Game.Player.Money, save))
			{
				Game.Player.Money = (int)s.Bank;
				Notification.PostTicker("~g~Свалка~s~: машина разобрана, выручка $" + result2.ToString("N0") + ". Остов стоит на подъёмнике " + (i + 1) + " до следующей машины.", isImportant: true);
			}
		}
	}
}
