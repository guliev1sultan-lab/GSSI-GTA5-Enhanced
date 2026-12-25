using System;
using GTA;
using GTA.Native;

namespace GssiLife;

public static class SpecialVehicleCatalog
{

	public static readonly string[] Models = new string[8] { "dune5", "wastelander", "blazer5", "phantom2", "voltic2", "technical2", "boxville5", "ruiner2" };

	public static readonly string[] Names = new string[8] { "Ramp Buggy", "Wastelander", "Blazer Aqua", "Phantom Wedge", "Rocket Voltic", "Technical Aqua", "Armored Boxville", "Ruiner 2000" };

	public static readonly long[] Price = new long[8] { 3192000L, 658350L, 1755600L, 2553600L, 3830400L, 1489600L, 1300000L, 3750000L };

	public static readonly long[] TradePrice = new long[8] { 2400000L, 495000L, 1320000L, 1920000L, 2880000L, 1120000L, 975000L, 2812500L };

	public static readonly int[] UnlockSteals = new int[8] { 4, 8, 12, 16, 20, 24, 28, 32 };

	public static readonly int[] BasementSlot = new int[8] { 5, 2, 7, 3, 4, 0, 1, 6 };

	public static readonly long[] MissionPay = new long[8] { 35000L, 20000L, 35000L, 25000L, 30000L, 20000L, 30000L, 20000L };

	public static readonly int[] LimitMin = new int[8] { 20, 15, 10, 15, 10, 15, 10, 20 };

	public static readonly int[] CooldownMin = new int[8] { 60, 30, 30, 60, 30, 30, 30, 60 };

	public static bool Owned(PlayerState s, int i)
	{
		return s.Data.ContainsKey("svw.owned." + i);
	}

	public static bool Done(PlayerState s, int i)
	{
		return s.Data.ContainsKey("svw.done." + i);
	}

	public static int Steals(PlayerState s)
	{
		string value;
		int result;
		return (s.Data.TryGetValue("vcargo.stat.steals", out value) && int.TryParse(value, out result)) ? result : 0;
	}

	public static long PriceFor(PlayerState s, int i)
	{
		return Done(s, i) ? TradePrice[i] : Price[i];
	}

	public static bool Unlocked(PlayerState s, int i)
	{
		return Steals(s) >= UnlockSteals[i];
	}

	public static int IndexOf(Vehicle v)
	{
		if (v == null || !v.Exists())
		{
			return -1;
		}
		int hash = v.Model.Hash;
		for (int i = 0; i < Models.Length; i++)
		{
			if (Game.GenerateHash(Models[i]) == hash)
			{
				return i;
			}
		}
		return -1;
	}

	public static void Setup(Vehicle v)
	{
		int i = IndexOf(v);
		if (i < 0)
		{
			return;
		}
		switch (Models[i])
		{
		case "ruiner2":

			Function.Call(Hash.SET_VEHICLE_WEAPON_RESTRICTED_AMMO, v.Handle, 1, 8);
			Function.Call(Hash.SET_VEHICLE_WEAPON_RESTRICTED_AMMO, v.Handle, 0, -1);
			break;
		case "blazer5":

			Function.Call(Hash.SET_VEHICLE_WEAPON_RESTRICTED_AMMO, v.Handle, 0, -1);
			break;
		case "voltic2":

			Function.Call(Hash.SET_SCRIPT_ROCKET_BOOST_RECHARGE_TIME, v.Handle, 10f);
			Function.Call(Hash.SET_VEHICLE_KERS_ALLOWED, v.Handle, true);
			break;
		case "boxville5":
			Function.Call(Hash.VEHICLE_SET_RAMP_AND_RAMMING_CARS_TAKE_DAMAGE, v.Handle, false);
			break;
		}
	}

	public static long PayFor(int mission, int count)
	{
		return mission switch
		{
			0 => (long)Math.Min(15, count) * 1800L + ((count >= 15) ? 8000 : 0),
			2 => (long)Math.Min(30, count) * 1000L + ((count >= 15) ? 5000 : 0),
			_ => MissionPay[mission],
		};
	}
}
