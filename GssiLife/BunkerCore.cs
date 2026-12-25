using System;
using System.Collections.Generic;
using System.Globalization;

namespace GssiLife;

internal static class BunkerCore
{
	internal sealed class Job
	{
		internal string BusinessId;

		internal int Kind;

		internal int Location;

		internal int Variant;

		internal int Units;

		internal int Vehicles;

		internal int DeliveredMask;

		internal int LostMask;

		internal int Stage;

		internal int Seed;

		internal long Payout;

		internal long Earned;

		internal int RemainingMs;

		internal bool LosSantos;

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

		internal bool Resolved(int v)
		{
			return ((DeliveredMask | LostMask) & (1 << v)) != 0;
		}

		internal string Encode()
		{
			return string.Join(":", BusinessId, F(Kind), F(Location), F(Variant), F(Units), F(Payout), F(RemainingMs), LosSantos ? "1" : "0", F(Vehicles), F(DeliveredMask), F(LostMask), F(Earned), F(Stage), F(Seed));
		}
	}

	internal const int Capacity = 100;

	internal static int SupplyPerUnit(BusinessState b)
	{
		return (b.EquipmentLevel > 0) ? 5 : 10;
	}

	internal static int ResearchSupplyPerUnit(BusinessState b)
	{
		return (b.EquipmentLevel > 0) ? 1 : 2;
	}

	internal static int ResearchUnitMs(BusinessState b)
	{
		return Math.Max(1000, (300000 - ((b.EquipmentLevel > 0) ? 45000 : 0) - ((b.Staff > 0) ? 45000 : 0)) / NightclubCatalog.ProductionSpeedUp);
	}

	internal const int AssignManufacturing = 0;

	internal const int AssignResearch = 1;

	internal const int AssignBoth = 2;

	internal const int SellPhantom = 0;

	internal const int SellInsurgent = 1;

	internal const int SellDune = 2;

	internal const int SellMarshall = 3;

	internal const int SellAmbush = 4;

	internal const int SellMoveWeapons = 5;

	internal const int StealTimeMs = 1200000;

	internal const int RaidTimeMs = 1800000;

	private const string MissionKey = "bunker.mission";

	private const string RaidKey = "bunker.raid";

	private const string UnlockKey = "bunker.unlocked";

	internal const int AmmuPay = 50000;

	internal const int AmmuTimeMs = 900000;

	internal const int AmmuCooldownMs = 2880000;

	private const string AmmuKey = "bunker.ammu.wait";

	private static string K(BusinessState b, string s)
	{
		return b.Id + "." + s;
	}

	private static string F(long v)
	{
		return v.ToString(CultureInfo.InvariantCulture);
	}

	private static long ReadLong(PlayerState st, string key)
	{
		string value;
		long result;
		return (st.Data.TryGetValue(key, out value) && long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result)) ? result : 0;
	}

	internal static BusinessState Owned(PlayerState state)
	{
		return BusinessKit.Owned(state, "bunker", BunkerCatalog.Sites.Length, (int i) => BunkerCatalog.Sites[i].Entrance);
	}

	internal static int Assignment(PlayerState s, BusinessState b)
	{
		int num = (int)ReadLong(s, K(b, "assign"));
		if (num != 0 && AllUnlocked(s))
		{
			return 0;
		}
		return (num >= 0 && num <= 2) ? num : 0;
	}

	internal static void SetAssignment(PlayerState s, BusinessState b, int a)
	{
		s.Data[K(b, "assign")] = F(Math.Max(0, Math.Min(2, a)));
	}

	internal static void SaveAssignment(PlayerState state, BusinessState bunker, int assignment, Action save)
	{
		string key = K(bunker, "assign");
		string value;
		bool flag = state.Data.TryGetValue(key, out value);
		SetAssignment(state, bunker, assignment);
		try
		{
			save();
		}
		catch
		{
			if (flag)
			{
				state.Data[key] = value;
			}
			else
			{
				state.Data.Remove(key);
			}
			throw;
		}
	}

	internal static int UnitMs(BusinessState b)
	{
		return Math.Max(1000, (600000 - ((b.EquipmentLevel > 0) ? 90000 : 0) - ((b.Staff > 0) ? 90000 : 0)) / NightclubCatalog.ProductionSpeedUp);
	}

	internal static int UnitValue(BusinessState b)
	{
		return 5000 + ((b.EquipmentLevel > 0) ? 1000 : 0) + ((b.Staff > 0) ? 1000 : 0);
	}

	internal static long SalePrice(BusinessState b, bool losSantos)
	{
		long num = (long)b.Stock * (long)UnitValue(b);
		return losSantos ? (num * 3 / 2) : num;
	}

	internal static long ProjectMs(BusinessState b)
	{
		return 60L * ResearchUnitMs(b);
	}

	internal static ulong Unlocked(PlayerState s)
	{
		return (ulong)ReadLong(s, "bunker.unlocked");
	}

	internal static bool IsUnlocked(PlayerState s, int project)
	{
		return project >= 0 && project < BunkerCatalog.Research.Length && (Unlocked(s) & (ulong)(1L << project)) != 0;
	}

	internal static bool AllUnlocked(PlayerState s)
	{
		return Unlocked(s) == (ulong)((1L << BunkerCatalog.Research.Length) - 1);
	}

	internal static int UnlockedCount(PlayerState s)
	{
		ulong num = Unlocked(s);
		int num2 = 0;
		while (num != 0)
		{
			num2 += (int)(num & 1);
			num >>= 1;
		}
		return num2;
	}

	internal static int CurrentProject(PlayerState s, BusinessState b, Random rng)
	{
		ulong num = Unlocked(s);
		if (s.Data.TryGetValue(K(b, "resCur"), out var value) && int.TryParse(value, out var result) && result >= 0 && result < BunkerCatalog.Research.Length && (num & (ulong)(1L << result)) == 0)
		{
			return result;
		}
		List<int> list = new List<int>();
		for (int i = 0; i < BunkerCatalog.Research.Length; i++)
		{
			if ((num & (ulong)(1L << i)) == 0)
			{
				list.Add(i);
			}
		}
		if (list.Count == 0)
		{
			return -1;
		}
		result = list[rng.Next(list.Count)];
		s.Data[K(b, "resCur")] = F(result);
		s.Data.Remove(K(b, "resMs"));
		return result;
	}

	internal static int ResearchPercent(PlayerState s, BusinessState b)
	{
		return (int)Math.Min(100L, ReadLong(s, K(b, "resMs")) * 100 / Math.Max(1L, ProjectMs(b)));
	}

	internal static long FastTrackPrice(int percent)
	{
		int num = (int)Math.Ceiling((double)(100 - Math.Max(0, Math.Min(100, percent))) / 20.0);
		return 45000L * num;
	}

	internal static bool Producing(PlayerState s, BusinessState b, Random rng)
	{
		if (!b.Owned || !b.Active || RaidActive(s, b.Id))
		{
			return false;
		}
		int num = Assignment(s, b);
		bool flag = num != 1 && b.Stock < 100 && b.Supplies >= SupplyPerUnit(b);
		bool flag2 = num != 0 && b.Supplies >= ResearchSupplyPerUnit(b) && CurrentProject(s, b, rng) >= 0;
		return flag || flag2;
	}

	internal static void Shutdown(PlayerState s, BusinessState b, Action save)
	{
		bool active = b.Active;
		int stock = b.Stock;
		string[] array = new string[3] { "prodMs", "resMs", "resBurn" };
		string[] array2 = new string[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			s.Data.TryGetValue(K(b, array[i]), out array2[i]);
		}
		b.Active = false;
		b.Stock = 0;
		for (int j = 0; j < array.Length; j++)
		{
			s.Data.Remove(K(b, array[j]));
		}
		Commit(s, save, delegate
		{
			b.Active = active;
			b.Stock = stock;
			for (int k = 0; k < array.Length; k++)
			{
				if (array2[k] != null)
				{
					s.Data[K(b, array[k])] = array2[k];
				}
			}
		});
	}

	internal static void Restart(PlayerState s, BusinessState b, Action save)
	{
		bool active = b.Active;
		b.Active = true;
		Commit(s, save, delegate
		{
			b.Active = active;
		});
	}

	private static void Unlock(PlayerState s, BusinessState b, int project)
	{
		s.Data["bunker.unlocked"] = F((long)Unlocked(s) | (1L << project));
		s.Data.Remove(K(b, "resCur"));
		s.Data.Remove(K(b, "resMs"));
	}

	internal static int Advance(PlayerState s, BusinessState b, int elapsed, Random rng, out int finishedProject)
	{
		finishedProject = -1;
		if (!b.Owned || !b.Active || elapsed <= 0 || RaidActive(s, b.Id))
		{
			return 0;
		}
		int num = Assignment(s, b);
		long num2 = ((num == 2) ? (elapsed / 2) : elapsed);
		int result = 0;
		int cost = SupplyPerUnit(b);
		if (num != 1 && b.Stock < 100 && b.Supplies >= cost)
		{
			long num3 = ReadLong(s, K(b, "prodMs")) + num2;
			int num4 = UnitMs(b);
			int num5 = (int)Math.Min(num3 / num4, Math.Min(100 - b.Stock, b.Supplies / cost));
			b.Stock += num5;
			b.Supplies -= num5 * cost;
			result = num5;
			num3 -= (long)num5 * (long)num4;
			if (b.Stock >= 100 || b.Supplies < cost)
			{
				num3 = 0L;
			}
			s.Data[K(b, "prodMs")] = F(num3);
		}
		int rcost = ResearchSupplyPerUnit(b);
		if (num != 0 && b.Supplies >= rcost)
		{
			int num6 = CurrentProject(s, b, rng);
			if (num6 >= 0)
			{

				long num7 = ReadLong(s, K(b, "resBurn")) + num2;
				int num4 = ResearchUnitMs(b);
				int num8 = (int)Math.Min(b.Supplies / rcost, num7 / num4);
				b.Supplies -= num8 * rcost;
				num7 -= (long)num8 * (long)num4;
				if (b.Supplies < rcost)
				{
					num7 = 0L;
				}
				s.Data[K(b, "resBurn")] = F(num7);
				long num9 = ReadLong(s, K(b, "resMs")) + num2;
				if (num9 >= ProjectMs(b))
				{
					Unlock(s, b, num6);
					finishedProject = num6;
				}
				else
				{
					s.Data[K(b, "resMs")] = F(num9);
				}
			}
		}
		return result;
	}

	internal static bool TryFastTrack(PlayerState s, BusinessState b, Random rng, out int project, Action save)
	{
		project = CurrentProject(s, b, rng);
		if (project < 0)
		{
			return false;
		}
		long num = FastTrackPrice(ResearchPercent(s, b));
		if (!BusinessBank.CanSpend(GssiLedger.KeyOf(b), num))
		{
			return false;
		}
		s.Data.TryGetValue(K(b, "resMs"), out var value);
		s.Data.TryGetValue("bunker.unlocked", out var value2);
		Unlock(s, b, project);
		try
		{
			save();
		}
		catch
		{
			if (value2 == null)
			{
				s.Data.Remove("bunker.unlocked");
			}
			else
			{
				s.Data["bunker.unlocked"] = value2;
			}
			s.Data[K(b, "resCur")] = F(project);
			if (value != null)
			{
				s.Data[K(b, "resMs")] = value;
			}
			throw;
		}
		GssiLedger.Expense(b, num, "Улучшение: ускорение исследования");
		return true;
	}

	internal static bool TryUpgrade(PlayerState s, BusinessState b, int which, Action save)
	{
		long num = which switch
		{
			1 => 598500L,
			0 => 1155000L,
			_ => 351000L,
		};
		if (which switch
		{
			1 => b.Staff,
			0 => b.EquipmentLevel,
			_ => b.SecurityLevel,
		} > 0 || !BusinessBank.CanSpend(GssiLedger.KeyOf(b), num))
		{
			return false;
		}
		switch (which)
		{
		case 0:
			b.EquipmentLevel = 1;
			break;
		case 1:
			b.Staff = 1;
			break;
		default:
			b.SecurityLevel = 1;
			break;
		}
		try
		{
			save();
		}
		catch
		{
			switch (which)
			{
			case 0:
				b.EquipmentLevel = 0;
				break;
			case 1:
				b.Staff = 0;
				break;
			default:
				b.SecurityLevel = 0;
				break;
			}
			throw;
		}
		GssiLedger.Expense(b, num, "Улучшение бункера");
		return true;
	}

	internal static void Relocate(PlayerState s, BusinessState from, BusinessState to)
	{
		if (from != null && to != null && from != to)
		{
			to.Stock = Math.Min(100, from.Stock);
			from.Stock = 0;
			from.Supplies = 0;
			string[] array = new string[7] { "assign", "prodMs", "resMs", "resCur", "resBurn", "raidMs", "supplyPending" };
			foreach (string s2 in array)
			{
				s.Data.Remove(K(from, s2));
			}
		}
	}

	internal static int SaleVehicles(int variant, int units)
	{
		return (variant == 0) ? 1 : ((units <= 25) ? 1 : ((units <= 50) ? 2 : 3));
	}

	internal static int SaleTimeMs(int vehicles)
	{
		return 900000 + (vehicles - 1) * 600000;
	}

	internal static long Share(Job j, int v)
	{
		long num = j.Payout / j.Vehicles;
		return (v == 0) ? (num + j.Payout % j.Vehicles) : num;
	}

	internal static Job ReadJob(PlayerState s)
	{
		if (!s.Data.TryGetValue("bunker.mission", out var value))
		{
			return null;
		}
		string[] array = value.Split(':');
		if (array.Length != 14)
		{
			return null;
		}
		long[] array2 = new long[13];
		for (int i = 0; i < 13; i++)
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
		job.Units = (int)array2[3];
		job.Payout = array2[4];
		job.RemainingMs = (int)array2[5];
		job.LosSantos = array2[6] == 1;
		job.Vehicles = (int)array2[7];
		job.DeliveredMask = (int)array2[8];
		job.LostMask = (int)array2[9];
		job.Earned = array2[10];
		job.Stage = (int)array2[11];
		job.Seed = (int)array2[12];
		Job job2 = job;
		if (job2.Location < 0 || job2.Location >= BunkerCatalog.Sites.Length || job2.Vehicles < 1 || job2.Vehicles > 3)
		{
			return null;
		}
		return job2;
	}

	private static void Store(PlayerState s, Job j)
	{
		s.Data["bunker.mission"] = j.Encode();
	}

	private static bool Commit(PlayerState s, Action save, Action undo)
	{
		try
		{
			save();
			return true;
		}
		catch
		{
			undo();
			throw;
		}
	}

	internal static bool TryStartSale(PlayerState s, BusinessState b, bool losSantos, int variant, int seed, Action save)
	{
		if (IslandBiz.IsIsland(b)) return false;
		if (ReadJob(s) != null || RaidActive(s, null) || b == null || !b.Owned || b.Stock <= 0 || variant < 0 || variant > 5)
		{
			return false;
		}
		int num = Math.Min(100, b.Stock);
		int vehicles = SaleVehicles(variant, num);
		Job job = new Job();
		job.BusinessId = b.Id;
		job.Kind = 0;
		job.Location = b.Location;
		job.Variant = variant;
		job.Units = num;
		job.Payout = SalePrice(b, losSantos);
		job.RemainingMs = SaleTimeMs(vehicles);
		job.LosSantos = losSantos;
		job.Vehicles = vehicles;
		job.Seed = seed;
		Job j = job;
		int old = b.Stock;
		b.Stock -= num;
		Store(s, j);
		return Commit(s, save, delegate
		{
			b.Stock = old;
			s.Data.Remove("bunker.mission");
		});
	}

	internal static bool TryStartSteal(PlayerState s, BusinessState b, int variant, int seed, Action save)
	{
		if (IslandBiz.IsIsland(b)) return false;
		if (ReadJob(s) != null || RaidActive(s, null) || b == null || !b.Owned || b.Supplies >= 100 || McSupplies.Remaining(s, b) > 0 || variant < 0 || (variant > 1 && variant < 100))
		{
			return false;
		}
		int units = ((variant >= 100000) ? 20 : ((variant >= 100) ? GunrunSteal.Units(GunrunSteal.VariantOf(variant)) : ((variant == 0) ? 40 : 20)));
		Store(s, new Job
		{
			BusinessId = b.Id,
			Kind = 1,
			Location = b.Location,
			Variant = variant,
			Units = units,
			RemainingMs = 1200000,
			Vehicles = 1,
			Seed = seed
		});
		return Commit(s, save, delegate
		{
			s.Data.Remove("bunker.mission");
		});
	}

	internal static void Update(PlayerState s, Job j)
	{
		Job job = ReadJob(s);
		if (job != null && job.BusinessId == j.BusinessId)
		{
			Store(s, j);
		}
	}

	internal static long Deliver(PlayerState s, Job j, int v, Action save)
	{
		if (j.Kind != 0 || v < 0 || v >= j.Vehicles || j.Resolved(v))
		{
			return 0L;
		}
		long pay = Share(j, v);
		j.DeliveredMask |= 1 << v;
		j.Earned += pay;
		Store(s, j);
		Commit(s, save, delegate
		{
			j.DeliveredMask &= ~(1 << v);
			j.Earned -= pay;
			Store(s, j);
		});
		return pay;
	}

	internal static void Lose(PlayerState s, Job j, int v, Action save)
	{
		if (v >= 0 && v < j.Vehicles && !j.Resolved(v))
		{
			j.LostMask |= 1 << v;
			Store(s, j);
			Commit(s, save, delegate
			{
				j.LostMask &= ~(1 << v);
				Store(s, j);
			});
		}
	}

	internal static bool Finish(PlayerState s, Job j, bool success, bool canceledBeforeSpawn, Action save)
	{
		if (!s.Data.TryGetValue("bunker.mission", out var enc) || enc.Split(':')[0] != j.BusinessId)
		{
			return false;
		}
		s.Businesses.TryGetValue(j.BusinessId, out var b);
		long bank = s.Bank;
		int stock = ((b != null) ? b.Stock : 0);
		int sup = ((b != null) ? b.Supplies : 0);
		if (j.Kind == 0)
		{
			if (canceledBeforeSpawn && j.Earned == 0 && j.LostMask == 0)
			{
				if (b != null && b.Owned)
				{
					b.Stock = Math.Min(100, b.Stock + j.Units);
				}
			}
			else
			{
				j.Earned = (long)(j.Earned * WarehouseHeat.Market(s, "bunker", "bunker"));
				GssiLedger.Income("bunker", j.Earned, "Продажа оружия");
			}
		}
		else if (success && b != null && b.Owned && b.Location == j.Location)
		{
			b.Supplies = Math.Min(100, b.Supplies + j.Units);
		}
		s.Data.Remove("bunker.mission");
		return Commit(s, save, delegate
		{
			s.Bank = bank;
			if (b != null)
			{
				b.Stock = stock;
				b.Supplies = sup;
			}
			s.Data["bunker.mission"] = enc;
		});
	}

	internal static int AmmuWait(PlayerState s)
	{
		if (!s.Data.TryGetValue("bunker.ammu.wait", out var value))
		{
			return 2880000;
		}
		int result;
		return int.TryParse(value, out result) ? Math.Max(0, result) : 2880000;
	}

	internal static bool AmmuReady(PlayerState s)
	{
		return AmmuWait(s) == 0;
	}

	internal static bool TickAmmu(PlayerState s, int elapsed)
	{
		int num = AmmuWait(s);
		if (num == 0)
		{
			return false;
		}
		num = Math.Max(0, num - elapsed);
		s.Data["bunker.ammu.wait"] = F(num);
		return num == 0;
	}

	internal static bool AmmuDelivered(PlayerState s, Action save)
	{
		if (!AmmuReady(s))
		{
			return false;
		}
		long bank = s.Bank;
		GssiLedger.Income("bunker", 50000, "Заказ Ammu-Nation");
		s.Data["bunker.ammu.wait"] = F(2880000L);
		return Commit(s, save, delegate
		{
			s.Bank = bank;
			s.Data["bunker.ammu.wait"] = "0";
		});
	}

	internal static long RaidThresholdMs(BusinessState b)
	{
		return (long)((b.SecurityLevel > 0) ? 10 : 5) * 3600000L;
	}

	internal static bool RaidActive(PlayerState s, string id)
	{
		string value;
		return s.Data.TryGetValue("bunker.raid", out value) && (id == null || value.Split(':')[0] == id);
	}

	internal static int RaidRemaining(PlayerState s)
	{
		if (!s.Data.TryGetValue("bunker.raid", out var value))
		{
			return 0;
		}
		string[] array = value.Split(':');
		int result;
		return (array.Length >= 2 && int.TryParse(array[1], out result)) ? Math.Max(0, result) : 0;
	}

	internal static int RaidStage(PlayerState s)
	{
		if (!s.Data.TryGetValue("bunker.raid", out var value))
		{
			return 0;
		}
		string[] array = value.Split(':');
		int result;
		return (array.Length >= 3 && int.TryParse(array[2], out result)) ? result : 0;
	}

	internal static void SetRaid(PlayerState s, string id, int remaining, int stage)
	{
		s.Data["bunker.raid"] = id + ":" + F(remaining) + ":" + F(stage);
	}

	internal static bool TickRaidTimer(PlayerState s, BusinessState b, int elapsed)
	{
		if (b.Stock * 2 < 100 || RaidActive(s, null) || ReadJob(s) != null)
		{
			return false;
		}
		long num = ReadLong(s, K(b, "raidMs")) + elapsed;
		if (num < RaidThresholdMs(b))
		{
			s.Data[K(b, "raidMs")] = F(num);
			return false;
		}
		s.Data.Remove(K(b, "raidMs"));
		SetRaid(s, b.Id, 1800000, 0);
		return true;
	}

	internal static void FinishRaid(PlayerState s, bool defended, Action save)
	{
		if (!s.Data.TryGetValue("bunker.raid", out var v))
		{
			return;
		}
		s.Businesses.TryGetValue(v.Split(':')[0], out var b);
		int stock = ((b != null) ? b.Stock : 0);
		int sup = ((b != null) ? b.Supplies : 0);
		if (!defended && b != null)
		{
			b.Stock = 0;
			b.Supplies = 0;
		}
		Reputation.OnRaid(defended, "бункер");
		s.Data.Remove("bunker.raid");
		Commit(s, save, delegate
		{
			if (b != null)
			{
				b.Stock = stock;
				b.Supplies = sup;
			}
			s.Data["bunker.raid"] = v;
		});
	}
}
