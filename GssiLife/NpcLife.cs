using System;

namespace GssiLife;

internal static class NpcLife
{
	internal sealed class BunkerPlan
	{
		internal int Manufacturing;

		internal int Research;

		internal int Idle;

		internal int Total => Manufacturing + Research + Idle;

		internal int Signature => Manufacturing | (Research << 8) | (Idle << 16);
	}

	internal sealed class NightclubTechPlan
	{
		internal readonly NightclubTechMode[] Modes = new NightclubTechMode[5];

		internal int Hired;

		internal int Working;

		internal int Idle;

		internal int MissingSource;

		internal int Full;

		internal int Signature
		{
			get
			{
				int num = 0;
				for (int i = 0; i < Modes.Length; i++)
				{
					num |= (int)(Modes[i] & (NightclubTechMode)7) << i * 3;
				}
				return num;
			}
		}
	}

	internal static NpcBusinessMode ProductionMode(bool active, int supplies, int stock, int capacity, int supplyCost)
	{
		if (!active)
		{
			return NpcBusinessMode.Shutdown;
		}
		if (stock >= capacity)
		{
			return NpcBusinessMode.Full;
		}
		if (supplies < Math.Max(1, supplyCost))
		{
			return NpcBusinessMode.NoSupplies;
		}
		return NpcBusinessMode.Working;
	}

	internal static int ActiveWorkers(NpcBusinessMode mode, int baseWorkers, int upgradedWorkers)
	{
		return mode switch
		{
			NpcBusinessMode.Shutdown => 0,
			NpcBusinessMode.Working => Math.Max(0, upgradedWorkers),
			_ => Math.Min(Math.Max(0, baseWorkers), 2),
		};
	}

	internal static int NextWorkBreakMs(int workerIndex)
	{
		return 35000 + Math.Abs(workerIndex % 7) * 7000;
	}

	internal static int BreakLengthMs(int workerIndex)
	{
		return 9000 + Math.Abs(workerIndex % 4) * 3000;
	}

	internal static BunkerPlan PlanBunker(bool active, int assignment, bool staffUpgrade, bool hasSupplies, bool stockHasRoom, bool researchComplete)
	{
		BunkerPlan bunkerPlan = new BunkerPlan();
		if (!active)
		{
			return bunkerPlan;
		}
		int num = (staffUpgrade ? 10 : 5);
		int num2 = assignment switch
		{
			2 => (num + 1) / 2,
			0 => num,
			_ => 0,
		};
		int research = assignment switch
		{
			2 => num - num2,
			1 => num,
			_ => 0,
		};
		if (hasSupplies && stockHasRoom)
		{
			bunkerPlan.Manufacturing = num2;
		}
		if (hasSupplies && !researchComplete)
		{
			bunkerPlan.Research = research;
		}
		int num3 = num - bunkerPlan.Manufacturing - bunkerPlan.Research;
		if (num3 > 0)
		{
			bunkerPlan.Idle = Math.Min(2, num3);
		}
		return bunkerPlan;
	}

	internal static NightclubTechPlan PlanNightclub(int[] technicians, int[] stock, int[] capacity, bool[] sourceOwned)
	{
		NightclubTechPlan nightclubTechPlan = new NightclubTechPlan();
		for (int i = 0; i < nightclubTechPlan.Modes.Length; i++)
		{
			int num = ((technicians != null && i < technicians.Length) ? technicians[i] : (-2));
			NightclubTechMode nightclubTechMode;
			if (num == -2)
			{
				nightclubTechMode = NightclubTechMode.NotHired;
			}
			else if (num < 0)
			{
				nightclubTechMode = NightclubTechMode.Idle;
				nightclubTechPlan.Hired++;
				nightclubTechPlan.Idle++;
			}
			else
			{
				nightclubTechPlan.Hired++;
				bool flag = sourceOwned != null && num < sourceOwned.Length && sourceOwned[num];
				int num2 = ((stock != null && num < stock.Length) ? stock[num] : 0);
				int num3 = ((capacity != null && num < capacity.Length) ? capacity[num] : 0);
				if (!flag)
				{
					nightclubTechMode = NightclubTechMode.BlockedMissingSource;
					nightclubTechPlan.MissingSource++;
				}
				else if (num3 <= 0 || num2 >= num3)
				{
					nightclubTechMode = NightclubTechMode.BlockedFull;
					nightclubTechPlan.Full++;
				}
				else
				{
					nightclubTechMode = NightclubTechMode.Working;
					nightclubTechPlan.Working++;
				}
			}
			nightclubTechPlan.Modes[i] = nightclubTechMode;
		}
		return nightclubTechPlan;
	}
}
