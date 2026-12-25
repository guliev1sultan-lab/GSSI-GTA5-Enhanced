using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GssiLife;

public static class ClientJobs
{
	public sealed class Arrival
	{
		public int RollAt = -1;

		public int ArriveAt = -1;
	}

	public const long BonusSmall = 2500L;

	public const long BonusBig = 5000L;

	public const int DeliveryLimitMs = 1800000;

	public const int DeliveryTimerShowMs = 300000;

	public const int DayMs = 2880000;

	public const int StaffDeliveryMs = 720000;

	public const int StaffDamageChance = 25;

	public const int StaffDamagedHealth = 60;

	public static readonly long[] ServiceCost = new long[3] { 20000L, 35000L, 50000L };

	public static readonly long[] FinalPay = new long[3] { 40000L, 60000L, 80000L };

	public static readonly string[] ClassNames = new string[3] { "низкий", "средний", "высокий" };

	public static readonly string[][] Models = new string[3][]
	{
		new string[10] { "club", "weevil", "rhapsody", "brioso2", "futo", "asbo", "nebula", "fagaloa", "dynasty", "issi3" },
		new string[20]
		{
			"hermes", "primo2", "vstr", "glendale2", "schafter3", "surano", "seminole2", "raiden", "vamos", "coquette3",
			"everon", "penumbra2", "jugular", "swinger", "rebla", "sentinel2", "dominator3", "flashgt", "riata", "warrener"
		},
		new string[10] { "cheetah2", "paragon", "entity2", "tempesta", "toros", "comet2", "gp1", "thrax", "sc1", "neo" }
	};

	public static readonly string[][] Labels = new string[3][]
	{
		new string[10] { "BF Club", "BF Weevil", "Declasse Rhapsody", "Grotti Brioso 300", "Karin Futo", "Maxwell Asbo", "Vulcar Nebula Turbo", "Vulcar Fagaloa", "Weeny Dynasty", "Weeny Issi Classic" },
		new string[20]
		{
			"Albany Hermes", "Albany Primo Custom", "Albany V-STR", "Benefactor Glendale Custom", "Benefactor Schafter V12", "Benefactor Surano", "Canis Seminole Frontier", "Coil Raiden", "Declasse Vamos", "Invetero Coquette BlackFin",
			"Karin Everon", "Maibatsu Penumbra FF", "Ocelot Jugular", "Ocelot Swinger", "Übermacht Rebla GTS", "Übermacht Sentinel XS", "Vapid Dominator GTX", "Vapid Flash GT", "Vapid Riata", "Vulcar Warrener"
		},
		new string[10] { "Grotti Cheetah Classic", "Enus Paragon R", "Överflöd Entity XXR", "Pegassi Tempesta", "Pegassi Toros", "Pfister Comet", "Progen GP1", "Truffade Thrax", "Übermacht SC1", "Vysser Neo" }
	};

	private static readonly string[] ColorNames = new string[8] { "чёрный", "белый", "красный", "синий", "жёлтый", "зелёный", "оранжевый", "фиолетовый" };

	public static readonly int[] ColorIds = new int[8] { 0, 111, 27, 64, 88, 53, 38, 145 };

	public static readonly string[] ExtraKinds = new string[6] { "spoiler", "exhaust", "skirts", "tint", "neon", "horn" };

	public static readonly string[] ExtraTitles = new string[6] { "Спойлер", "Выхлоп", "Пороги", "Тонировка", "Неон", "Сигнал" };

	private static ClientTask Task(string kind, int level, string title)
	{
		ClientTask clientTask = new ClientTask();
		clientTask.Kind = kind;
		clientTask.Level = level;
		clientTask.Title = title;
		return clientTask;
	}

	public static ClientJob Create(Random r, int lift)
	{
		ClientJob clientJob = new ClientJob();
		int num = r.Next(40);
		clientJob.VehicleClass = ((num >= 10) ? ((num < 30) ? 1 : 2) : 0);
		int num2 = r.Next(Models[clientJob.VehicleClass].Length);
		clientJob.Model = Models[clientJob.VehicleClass][num2];
		clientJob.Label = Labels[clientJob.VehicleClass][num2];
		clientJob.Lift = lift;
		List<ClientTask> list = new List<ClientTask>();
		list.Add(Task("repair", 0, "Ремонт кузова"));
		int num3 = r.Next(1, 4);
		list.Add(Task("engine", num3, "Двигатель: уровень " + (num3 + 1)));
		int num4 = r.Next(1, 3);
		list.Add(Task("brakes", num4, "Тормоза: уровень " + (num4 + 1)));
		int num5 = r.Next(1, 3);
		list.Add(Task("transmission", num5, "Коробка передач: уровень " + (num5 + 1)));
		int num6 = r.Next(1, 4);
		list.Add(Task("suspension", num6, "Подвеска: уровень " + (num6 + 1)));
		int num7 = r.Next(1, 5);
		list.Add(Task("armor", num7, "Броня: " + num7 * 20 + "%"));
		list.Add(Task("turbo", 1, "Турбонаддув"));
		list.Add(Task("xenon", 1, "Ксеноновые фары"));
		int num8 = r.Next(ColorIds.Length);
		list.Add(Task("respray", num8, "Покраска: " + ColorNames[num8]));
		int num9 = r.Next(1, 12);
		list.Add(Task("wheels", num9, "Диски: вариант " + num9));
		clientJob.Tasks.Add(list[0]);
		list.RemoveAt(0);
		int num10 = r.Next(3, 6);
		for (int i = 0; i < num10; i++)
		{
			if (list.Count <= 0)
			{
				break;
			}
			int index = r.Next(list.Count);
			clientJob.Tasks.Add(list[index]);
			list.RemoveAt(index);
		}
		SplitCost(clientJob);
		int num11 = r.Next(ExtraKinds.Length);
		int num12 = (num11 + 1 + r.Next(ExtraKinds.Length - 1)) % ExtraKinds.Length;
		clientJob.LikedExtra = ExtraKinds[num11];
		clientJob.DislikedExtra = ExtraKinds[num12];
		return clientJob;
	}

	private static void SplitCost(ClientJob job)
	{
		long num = ServiceCost[job.VehicleClass];
		long num2 = num / job.Tasks.Count / 500 * 500;
		long num3 = 0L;
		for (int i = 0; i < job.Tasks.Count; i++)
		{
			job.Tasks[i].Cost = ((i == job.Tasks.Count - 1) ? (num - num3) : num2);
			num3 += job.Tasks[i].Cost;
		}
	}

	public static long PartsCost(ClientJob job)
	{
		long num = 0L;
		foreach (ClientTask task in job.Tasks)
		{
			num += task.Cost;
		}
		return num;
	}

	public static long ExtraBonus(ClientJob job)
	{
		if (string.IsNullOrEmpty(job.ExtraDone))
		{
			return 0L;
		}
		if (job.ExtraDone == job.LikedExtra)
		{
			return 5000L;
		}
		if (job.ExtraDone == job.DislikedExtra)
		{
			return -5000L;
		}
		return 2500L;
	}

	public static long Payout(ClientJob job, int healthPercent)
	{
		int num = Math.Max(0, Math.Min(100, healthPercent));
		long num2 = ServiceCost[job.VehicleClass];
		long num3 = FinalPay[job.VehicleClass] - num2;
		long num4 = num2 + num3 * num / 100;
		long num5 = ExtraBonus(job);
		if (num5 > 0 && num < 95)
		{
			num5 = 0L;
		}
		return Math.Max(0L, num4 + num5);
	}

	public static int TimerMs(int lifts)
	{
		return (lifts >= 2) ? 1440000 : 2880000;
	}

	public static bool ArrivalTick(Arrival a, int now, int lifts, bool freeLift, bool playerInShop, Random r)
	{
		if (!freeLift)
		{
			a.RollAt = -1;
			a.ArriveAt = -1;
			return false;
		}
		if (a.RollAt < 0 && a.ArriveAt < 0)
		{
			a.RollAt = now + TimerMs(lifts);
			return false;
		}
		if (a.ArriveAt >= 0)
		{
			if (now >= a.ArriveAt && !playerInShop)
			{
				a.ArriveAt = -1;
				a.RollAt = -1;
				return true;
			}
			return false;
		}
		if (now < a.RollAt)
		{
			return false;
		}
		if (r.Next(2) == 0)
		{
			a.ArriveAt = now + r.Next(0, 600001);
			a.RollAt = -1;
		}
		else
		{
			a.RollAt = now + TimerMs(lifts);
		}
		return false;
	}

	private static string B(string s)
	{
		return Convert.ToBase64String(Encoding.UTF8.GetBytes(s ?? ""));
	}

	private static string U(string s)
	{
		return Encoding.UTF8.GetString(Convert.FromBase64String(s));
	}

	public static string Serialize(ClientJob j)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append(j.Lift).Append(';').Append(j.VehicleClass)
			.Append(';')
			.Append(B(j.Model))
			.Append(';')
			.Append(B(j.Label))
			.Append(';')
			.Append(j.LikedExtra)
			.Append(';')
			.Append(j.DislikedExtra)
			.Append(';')
			.Append(j.ExtraDone);
		foreach (ClientTask task in j.Tasks)
		{
			stringBuilder.Append(';').Append(task.Kind).Append(',')
				.Append(task.Level.ToString(CultureInfo.InvariantCulture))
				.Append(',')
				.Append(task.Cost.ToString(CultureInfo.InvariantCulture))
				.Append(',')
				.Append(task.Done ? "1" : "0")
				.Append(',')
				.Append(B(task.Title));
		}
		return stringBuilder.ToString();
	}

	public static ClientJob Deserialize(string s)
	{
		string[] array = s.Split(';');
		if (array.Length < 7)
		{
			throw new FormatException("client job");
		}
		ClientJob clientJob = new ClientJob();
		clientJob.Lift = int.Parse(array[0], CultureInfo.InvariantCulture);
		clientJob.VehicleClass = Math.Max(0, Math.Min(2, int.Parse(array[1], CultureInfo.InvariantCulture)));
		clientJob.Model = U(array[2]);
		clientJob.Label = U(array[3]);
		clientJob.LikedExtra = array[4];
		clientJob.DislikedExtra = array[5];
		clientJob.ExtraDone = array[6];
		for (int i = 7; i < array.Length; i++)
		{
			string[] array2 = array[i].Split(',');
			if (array2.Length == 5)
			{
				ClientTask clientTask = new ClientTask();
				clientTask.Kind = array2[0];
				clientTask.Level = int.Parse(array2[1], CultureInfo.InvariantCulture);
				clientTask.Cost = long.Parse(array2[2], CultureInfo.InvariantCulture);
				clientTask.Done = array2[3] == "1";
				clientTask.Title = U(array2[4]);
				clientJob.Tasks.Add(clientTask);
			}
		}
		return clientJob;
	}
}
