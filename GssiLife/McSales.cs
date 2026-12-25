using System;
using System.Collections.Generic;
using System.Globalization;

namespace GssiLife;

internal static class McSales
{
	internal sealed class Job
	{
		internal string BusinessId;

		internal int Kind;

		internal int FactoryType;

		internal int Location;

		internal int Variant;

		internal int Units;

		internal int Payout;

		internal int RemainingMs;

		internal bool Distant;

		internal int Vehicles;

		internal int DeliveredMask;

		internal int LostMask;

		internal int DropsPacked;

		internal int Earned;

		internal int Stage;

		internal int Seed;

		internal bool IsResupply => Kind == 1;

		internal bool AllResolved
		{
			get
			{
				for (int i = 0; i < Vehicles; i++)
				{
					if (!Resolved(i))
					{
						return false;
					}
				}
				return true;
			}
		}

		internal int Drops(int vehicle)
		{
			return (DropsPacked >> vehicle * 3) & 7;
		}

		internal bool Resolved(int vehicle)
		{
			return ((DeliveredMask | LostMask) & (1 << vehicle)) != 0;
		}

		internal string Encode()
		{
			return string.Join(":", BusinessId, F(Kind), F(FactoryType), F(Location), F(Variant), F(Units), F(Payout), F(RemainingMs), Distant ? "1" : "0", F(Vehicles), F(DeliveredMask), F(LostMask), F(DropsPacked), F(Earned), F(Stage), F(Seed));
		}
	}

	internal enum Outcome
	{
		Completed,
		Failed,
		CanceledBeforeSpawn
	}

	internal const int SellTimeMs = 1800000;

	internal const int StealTimeMs = 1200000;

	internal const int TrashDrops = 5;

	internal const int SellConvoy = 0;

	internal const int SellDodo = 1;

	internal const int SellTrash = 3;

	internal const int SellSting = 6;

	internal const int SellProven = 7;

	internal const int SellBenson = 8;

	internal const int SellBorder = 9;

	internal const int SellSingle = 0;

	internal const int StealVehicle = 20;

	internal const int StealCrates = 4;

	private const string StateKey = "mc.mission";

	private const string LegacyKey = "mc.activeSale";

	internal const int SetupTimeMs = 1200000;

	internal const string SetupJobKey = "mc.setupjob";

	private static readonly int[] StealIds = new int[15]
	{
		0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
		10, 11, 12, 14, 20
	};

	private static readonly int[] StealFirstLoc = new int[15]
	{
		65, 71, 77, 101, 83, 95, 89, 125, 119, 112,
		105, 145, 150, 0, 171
	};

	private static readonly int[] StealLocCount = new int[15]
	{
		6, 6, 6, 4, 6, 6, 6, 10, 6, 6,
		6, 5, 10, 0, 4
	};

	internal static Func<int, int> BonusPercent;

	internal static bool IsSaleVariant(int v)
	{
		return v == 0 || v == 1 || v == 3 || v == 6 || v == 7 || v == 8 || v == 9;
	}

	internal static int PickSaleVariant(int factoryType, string history, Random r)
	{
		List<int> list = new List<int>();
		list.Add(0);
		list.Add(1);
		list.Add(3);
		list.Add(8);
		list.Add(9);
		List<int> list2 = list;
		if (factoryType == 1)
		{
			list2.Add(6);
		}
		if (factoryType == 2)
		{
			list2.Add(7);
		}
		if (!string.IsNullOrEmpty(history))
		{
			string[] array = history.Split(',');
			foreach (string s in array)
			{
				if (int.TryParse(s, out var result) && list2.Count > 1)
				{
					list2.Remove(result);
				}
			}
		}
		return list2[r.Next(list2.Count)];
	}

	internal static string PushHistory(string history, int variant)
	{
		List<string> list = new List<string>();
		list.Add(variant.ToString(CultureInfo.InvariantCulture));
		List<string> list2 = list;
		if (!string.IsNullOrEmpty(history))
		{
			string[] array = history.Split(',');
			foreach (string text in array)
			{
				if (list2.Count < 4 && text.Length > 0)
				{
					list2.Add(text);
				}
			}
		}
		return string.Join(",", list2.ToArray());
	}

	internal static int SaleSize(int units, int capacity)
	{
		if (capacity <= 0)
		{
			return 0;
		}
		int num = units * 100 / capacity;
		return (num >= 25) ? ((num < 50) ? 1 : 2) : 0;
	}

	internal static bool IsStealVariant(int v)
	{
		return Array.IndexOf(StealIds, v) >= 0;
	}

	internal static bool StealByVehicle(int v)
	{
		return v == 1 || v == 3 || v == 9 || v == 20;
	}

	private static int StealOwner(int v)
	{
		return v switch
		{
			10 => 3,
			5 => 4,
			3 => 1,
			2 => 0,
			0 => 2,
			_ => -1,
		};
	}

	internal static int PickStealVariant(int factoryType, Random r)
	{
		List<int> list = new List<int>();
		int[] stealIds = StealIds;
		foreach (int num in stealIds)
		{
			if (StealOwner(num) < 0 || StealOwner(num) == factoryType)
			{
				int num2 = ((num == 20) ? 1 : 4);
				for (int j = 0; j < num2; j++)
				{
					list.Add(num);
				}
			}
		}
		return list[r.Next(list.Count)];
	}

	internal static int StealLocation(int variant, int seed)
	{
		if (variant == 20 || variant < 0 || variant >= StealFirstLoc.Length || StealLocCount[variant] == 0)
		{
			return -1;
		}
		return StealFirstLoc[variant] + Math.Abs(seed) % StealLocCount[variant];
	}

	private static string F(int value)
	{
		return value.ToString(CultureInfo.InvariantCulture);
	}

	internal static int Quote(int type, BusinessState business, bool distant)
	{
		McProduction.Rules rules = McProduction.Table[type];
		int num = Math.Max(0, Math.Min(rules.Capacity, business.Stock)) * rules.Value(business);
		if (BonusPercent != null)
		{
			num = (int)((long)num * (long)(100 + BonusPercent(type)) / 100);
		}
		return distant ? (num * 3 / 2) : num;
	}

	internal static int VehicleCount(int variant, int units, int capacity)
	{
		if (variant == 0 || variant == 7 || variant == 8 || units <= 0 || capacity <= 0)
		{
			return 1;
		}
		return SaleSize(units, capacity) + 1;
	}

	internal static int Share(Job job, int vehicle)
	{
		int num = job.Payout / job.Vehicles;
		return (vehicle == 0) ? (num + job.Payout % job.Vehicles) : num;
	}

	internal static int DropPay(Job job, int vehicle, int dropIndex)
	{
		int num = Share(job, vehicle);
		int num2 = DropsNeeded(job);
		if (num2 <= 1 || job.IsResupply)
		{
			return num;
		}
		if (job.Variant == 6)
		{
			return (dropIndex == num2 - 1) ? num : 0;
		}
		int num3 = num / num2;
		return (dropIndex == num2 - 1) ? (num - num3 * (num2 - 1)) : num3;
	}

	internal static int DropsNeeded(Job job)
	{
		if (job.IsResupply)
		{
			return 1;
		}
		if (job.Variant == 3 || job.Variant == 1 || job.Variant == 9)
		{
			return 5;
		}
		return (job.Variant != 6) ? 1 : 2;
	}

	internal static Job Read(PlayerState state)
	{
		if (!state.Data.TryGetValue("mc.mission", out var value))
		{
			return null;
		}
		string[] array = value.Split(':');
		if (array.Length != 16 || array[0].Length == 0)
		{
			return null;
		}
		int[] array2 = new int[15];
		for (int i = 0; i < 15; i++)
		{
			if (!int.TryParse(array[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out array2[i]))
			{
				return null;
			}
		}
		Job job = new Job();
		job.BusinessId = array[0];
		job.Kind = array2[0];
		job.FactoryType = array2[1];
		job.Location = array2[2];
		job.Variant = array2[3];
		job.Units = array2[4];
		job.Payout = array2[5];
		job.RemainingMs = array2[6];
		job.Distant = array2[7] == 1;
		job.Vehicles = array2[8];
		job.DeliveredMask = array2[9];
		job.LostMask = array2[10];
		job.DropsPacked = array2[11];
		job.Earned = array2[12];
		job.Stage = array2[13];
		job.Seed = array2[14];
		Job job2 = job;
		if (job2.Kind < 0 || job2.Kind > 1 || job2.FactoryType < 0 || job2.FactoryType >= McFactoryCatalog.Factories.Length || job2.Location < 0 || job2.Location >= McFactoryCatalog.Factories[job2.FactoryType].Sites.Length || job2.Vehicles < 1 || job2.Vehicles > 4 || job2.Units < 0 || job2.Payout < 0 || job2.Earned < 0)
		{
			return null;
		}
		if (job2.Kind == 0 && job2.Variant == 2)
		{
			job2.Variant = 3;
		}
		if (job2.Kind == 0 && !IsSaleVariant(job2.Variant))
		{
			return null;
		}
		if (job2.Kind == 1 && (!IsStealVariant(job2.Variant) || job2.Vehicles != 1))
		{
			return null;
		}
		job2.RemainingMs = Math.Max(0, Math.Min((job2.Kind == 0) ? 1800000 : 1200000, job2.RemainingMs));
		return job2;
	}

	internal static void DropLegacy(PlayerState state)
	{
		state.Data.Remove("mc.activeSale");
	}

	internal static string SetupKey(BusinessState b)
	{
		return "mc.setup." + b.Id;
	}

	internal static string ShutKey(BusinessState b)
	{
		return "mc.shut." + b.Id;
	}

	internal static bool SetUp(PlayerState s, BusinessState b)
	{
		return b != null && (b.Active || s.Data.ContainsKey(SetupKey(b)) || IslandBiz.IsIsland(b));
	}

	internal static bool Shut(PlayerState s, BusinessState b)
	{
		return b != null && s.Data.ContainsKey(ShutKey(b));
	}

	internal static int Status(PlayerState s, int type, BusinessState b)
	{
		if (!SetUp(s, b))
		{
			return 4;
		}
		if (Shut(s, b) || !b.Active)
		{
			return 2;
		}
		return McWorkers.IsWorking(type, b) ? 1 : 3;
	}

	internal static bool TryStartSetup(PlayerState state, int type, BusinessState business, int variant, int seed, Action save)
	{
		McFactoryCatalog.Factory factory = McFactoryCatalog.Factories[type];
		if (state.Data.ContainsKey("mc.mission") || business == null || !business.Owned || IslandBiz.IsIsland(business) || SetUp(state, business) || (business.Category != factory.Category || !McPurchases.Mine(state, business)) || !IsStealVariant(variant))
		{
			return false;
		}
		Job job = new Job();
		job.BusinessId = business.Id;
		job.Kind = 1;
		job.FactoryType = type;
		job.Location = business.Location;
		job.Variant = variant;
		job.Units = (StealByVehicle(variant) ? 40 : 20);
		job.RemainingMs = 1200000;
		job.Vehicles = 1;
		job.Seed = seed;
		Job job2 = job;
		state.Data["mc.mission"] = job2.Encode();
		state.Data["mc.setupjob"] = business.Id;
		try
		{
			save();
		}
		catch
		{
			state.Data.Remove("mc.mission");
			state.Data.Remove("mc.setupjob");
			throw;
		}
		return true;
	}

	private static bool CanStart(PlayerState state, int type, BusinessState business)
	{
		McFactoryCatalog.Factory factory = McFactoryCatalog.Factories[type];
		return !state.Data.ContainsKey("mc.mission") && business != null && business.Active && business.Owned && business.Category == factory.Category && McPurchases.Mine(state, business) && business.Location >= 0 && business.Location < factory.Sites.Length && !IslandBiz.IsIsland(business) && !McRaids.Active(state, business.Id);
	}

	internal static bool TryStartSale(PlayerState state, int type, BusinessState business, bool distant, int variant, int seed, Action save)
	{
		if (!CanStart(state, type, business) || !IsSaleVariant(variant))
		{
			return false;
		}
		McProduction.Rules rules = McProduction.Table[type];
		int num = Math.Min(rules.Capacity, business.Stock);
		int num2 = Quote(type, business, distant);
		if (num <= 0 || num2 <= 0)
		{
			return false;
		}
		Job job = new Job();
		job.BusinessId = business.Id;
		job.Kind = 0;
		job.FactoryType = type;
		job.Location = business.Location;
		job.Variant = variant;
		job.Units = num;
		job.Payout = num2;
		job.RemainingMs = 1800000;
		job.Distant = distant;
		job.Vehicles = VehicleCount(variant, num, rules.Capacity);
		job.Seed = seed;
		Job job2 = job;
		int stock = business.Stock;
		business.Stock -= num;
		state.Data["mc.mission"] = job2.Encode();
		try
		{
			save();
		}
		catch
		{
			business.Stock = stock;
			state.Data.Remove("mc.mission");
			throw;
		}
		return true;
	}

	internal static bool TryStartSteal(PlayerState state, int type, BusinessState business, int variant, int seed, Action save)
	{
		if (!CanStart(state, type, business) || !IsStealVariant(variant) || business.Supplies >= 100 || McSupplies.Remaining(state, business) > 0)
		{
			return false;
		}
		Job job = new Job();
		job.BusinessId = business.Id;
		job.Kind = 1;
		job.FactoryType = type;
		job.Location = business.Location;
		job.Variant = variant;
		job.Units = (StealByVehicle(variant) ? 40 : 20);
		job.RemainingMs = 1200000;
		job.Vehicles = 1;
		job.Seed = seed;
		Job job2 = job;
		state.Data["mc.mission"] = job2.Encode();
		try
		{
			save();
		}
		catch
		{
			state.Data.Remove("mc.mission");
			throw;
		}
		return true;
	}

	private static bool Matches(PlayerState state, Job job)
	{
		string value;
		return job != null && state.Data.TryGetValue("mc.mission", out value) && value.Split(':')[0] == job.BusinessId;
	}

	internal static void SetRemaining(PlayerState state, Job job, int remainingMs)
	{
		if (Matches(state, job))
		{
			job.RemainingMs = Math.Max(0, Math.Min((job.Kind == 0) ? 1800000 : 1200000, remainingMs));
			state.Data["mc.mission"] = job.Encode();
		}
	}

	internal static void SetStage(PlayerState state, Job job, int stage, Action save)
	{
		if (!Matches(state, job))
		{
			return;
		}
		int stage2 = job.Stage;
		job.Stage = stage;
		state.Data["mc.mission"] = job.Encode();
		try
		{
			save();
		}
		catch
		{
			job.Stage = stage2;
			state.Data["mc.mission"] = job.Encode();
			throw;
		}
	}

	internal static int RecordDrop(PlayerState state, Job job, int vehicle, Action save)
	{
		if (!Matches(state, job) || job.Kind != 0 || vehicle < 0 || vehicle >= job.Vehicles || job.Resolved(vehicle))
		{
			return 0;
		}
		int num = job.Drops(vehicle);
		int num2 = DropPay(job, vehicle, num);
		int dropsPacked = job.DropsPacked;
		int deliveredMask = job.DeliveredMask;
		int earned = job.Earned;
		num++;
		job.DropsPacked = (job.DropsPacked & ~(7 << vehicle * 3)) | (num << vehicle * 3);
		if (num >= DropsNeeded(job))
		{
			job.DeliveredMask |= 1 << vehicle;
		}
		job.Earned += num2;
		state.Data["mc.mission"] = job.Encode();
		try
		{
			save();
		}
		catch
		{
			job.DropsPacked = dropsPacked;
			job.DeliveredMask = deliveredMask;
			job.Earned = earned;
			state.Data["mc.mission"] = job.Encode();
			throw;
		}
		return num2;
	}

	internal static void RecordLost(PlayerState state, Job job, int vehicle, Action save)
	{
		if (!Matches(state, job) || vehicle < 0 || vehicle >= job.Vehicles || job.Resolved(vehicle))
		{
			return;
		}
		int lostMask = job.LostMask;
		job.LostMask |= 1 << vehicle;
		state.Data["mc.mission"] = job.Encode();
		try
		{
			save();
		}
		catch
		{
			job.LostMask = lostMask;
			state.Data["mc.mission"] = job.Encode();
			throw;
		}
	}

	internal static bool TryFinish(PlayerState state, Job job, Outcome outcome, Action save)
	{
		if (!Matches(state, job) || !state.Data.TryGetValue("mc.mission", out var value))
		{
			return false;
		}
		state.Businesses.TryGetValue(job.BusinessId, out var value2);
		long bank = state.Bank;
		int stock = value2?.Stock ?? 0;
		int supplies = value2?.Supplies ?? 0;
		if (job.Kind == 0)
		{
			if (outcome == Outcome.CanceledBeforeSpawn && job.Earned == 0 && job.LostMask == 0)
			{
				if (value2 != null && value2.Owned)
				{
					value2.Stock = Math.Min(McProduction.Table[job.FactoryType].Capacity, value2.Stock + job.Units);
				}
			}
			else
			{
				job.Earned = (int)Math.Min(int.MaxValue, job.Earned * McExtras.PriceMul(state, value2));
				GssiLedger.IncomeById(job.BusinessId, job.Earned, "Продажа товара цеха");
			}
		}
		else if (outcome == Outcome.Completed && value2 != null && value2.Owned && value2.Location == job.Location)
		{
			value2.Supplies = Math.Min(100, Math.Max(0, value2.Supplies) + job.Units);
			if (state.Data.TryGetValue("mc.setupjob", out var value3) && value3 == value2.Id)
			{
				value2.Active = true;
				state.Data[SetupKey(value2)] = "1";
			}
		}
		state.Data.Remove("mc.setupjob");
		state.Data.Remove("mc.mission");
		try
		{
			save();
		}
		catch
		{
			state.Bank = bank;
			if (value2 != null)
			{
				value2.Stock = stock;
				value2.Supplies = supplies;
			}
			state.Data["mc.mission"] = value;
			throw;
		}
		return true;
	}
}
