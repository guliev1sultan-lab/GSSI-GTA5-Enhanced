using System;
using System.Collections.Generic;

namespace GssiLife;

public static class ExportsCore
{
	public const long PayPerCar = 20000L;

	public const long DailyBonus = 100000L;

	public const int NextSpawnMs = 60000;

	public const int ListSize = 10;

	public static readonly string[] Models = new string[100]
	{
		"alpha", "buccaneer2", "cavalcade", "vstr", "elegy", "s80", "savestra", "dubsta2", "krieger", "schwarzer",
		"surano", "banshee2", "buffalo2", "gauntlet4", "verlierer2", "kamacho", "taipan", "brawler", "raiden", "tampa2",
		"yosemite2", "mamba", "sabregt2", "tornado5", "tulip", "vamos", "exemplar", "massacro", "seven70", "specter",
		"kanjo", "huntley", "paragon", "stafford", "superd", "windsor", "baller4", "bestiagts", "brioso", "carbonizzare",
		"cheetah2", "furia", "italigto", "stingergt", "turismor", "visione", "ruston", "nightshade", "phoenix", "ruiner",
		"coquette3", "coquette", "z190", "kuruma", "sultan2", "komoda", "novak", "tigon", "tropos", "viseris",
		"asbo", "vagrant", "rocoto", "f620", "jackal", "jugular", "locust", "penetrator", "swinger", "xa21",
		"autarch", "entityxf", "tyrant", "infernus2", "infernus", "monroe", "reaper", "tempesta", "torero", "pfister811",
		"comet5", "comet2", "neon", "deveste", "emerus", "t20", "cheburek", "adder", "nero", "ztype",
		"sc1", "sentinel3", "bullet", "chino2", "dominator3", "flashgt", "peyote3", "retinue", "neo", "issi3"
	};

	public static readonly string[] Labels = new string[100]
	{
		"Albany Alpha", "Albany Buccaneer Custom", "Albany Cavalcade", "Albany V-STR", "Annis Elegy Retro Custom", "Annis S80RR", "Annis Savestra", "Benefactor Dubsta", "Benefactor Krieger", "Benefactor Schwartzer",
		"Benefactor Surano", "Bravado Banshee 900R", "Bravado Buffalo S", "Bravado Gauntlet Hellfire", "Bravado Verlierer", "Canis Kamacho", "Cheval Taipan", "Coil Brawler", "Coil Raiden", "Declasse Drift Tampa",
		"Declasse Drift Yosemite", "Declasse Mamba", "Declasse Sabre Turbo Custom", "Declasse Tornado Custom", "Declasse Tulip", "Declasse Vamos", "Dewbauchee Exemplar", "Dewbauchee Massacro", "Dewbauchee Seven-70", "Dewbauchee Specter",
		"Dinka Blista Kanjo", "Enus Huntley S", "Enus Paragon R", "Enus Stafford", "Enus Super Diamond", "Enus Windsor", "Gallivanter Baller LE LWB", "Grotti Bestia GTS", "Grotti Brioso R/A", "Grotti Carbonizzare",
		"Grotti Cheetah Classic", "Grotti Furia", "Grotti Itali GTO", "Grotti Stinger GT", "Grotti Turismo R", "Grotti Visione", "Hijak Ruston", "Imponte Nightshade", "Imponte Phoenix", "Imponte Ruiner",
		"Invetero Coquette BlackFin", "Invetero Coquette", "Karin 190z", "Karin Kuruma", "Karin Sultan Classic", "Lampadati Komoda", "Lampadati Novak", "Lampadati Tigon", "Lampadati Tropos Rallye", "Lampadati Viseris",
		"Maxwell Asbo", "Maxwell Vagrant", "Obey Rocoto", "Ocelot F620", "Ocelot Jackal", "Ocelot Jugular", "Ocelot Locust", "Ocelot Penetrator", "Ocelot Swinger", "Ocelot XA-21",
		"Överflöd Autarch", "Överflöd Entity XF", "Överflöd Tyrant", "Pegassi Infernus Classic", "Pegassi Infernus", "Pegassi Monroe", "Pegassi Reaper", "Pegassi Tempesta", "Pegassi Torero", "Pfister 811",
		"Pfister Comet SR", "Pfister Comet", "Pfister Neon", "Principe Deveste Eight", "Progen Emerus", "Progen T20", "RUNE Cheburek", "Truffade Adder", "Truffade Nero", "Truffade Z-Type",
		"Übermacht SC1", "Übermacht Sentinel Classic", "Vapid Bullet", "Vapid Chino Custom", "Vapid Dominator GTX", "Vapid Flash GT", "Vapid Peyote Custom", "Vapid Retinue", "Vysser Neo", "Weeny Issi Classic"
	};

	public static int DayNumber(DateTime utc)
	{
		return (int)Math.Floor((utc - new DateTime(2000, 1, 1, 6, 0, 0, DateTimeKind.Utc)).TotalDays);
	}

	public static int[] ListForDay(int day)
	{
		Random random = new Random(day * 7919 + 17);
		List<int> list = new List<int>();
		for (int i = 0; i < Models.Length; i++)
		{
			list.Add(i);
		}
		int[] array = new int[10];
		for (int i = 0; i < 10; i++)
		{
			int index = random.Next(list.Count);
			array[i] = list[index];
			list.RemoveAt(index);
		}
		return array;
	}

	public static long Pay(int deliveredMask, int slot)
	{
		int num = deliveredMask | (1 << slot);
		long num2 = 20000L;
		if (num == 1023 && deliveredMask != num)
		{
			num2 += 100000;
		}
		return num2;
	}

	public static int NextSlot(int deliveredMask)
	{
		for (int i = 0; i < 10; i++)
		{
			if ((deliveredMask & (1 << i)) == 0)
			{
				return i;
			}
		}
		return -1;
	}
}
