using System;
using System.Collections.Generic;
using System.Linq;

namespace GSSI.Gangs;

public static class Traits
{
	public const string Hothead = "hothead";

	public const string Greedy = "greedy";

	public const string Coward = "coward";

	public const string Paranoid = "paranoid";

	public const string Ambitious = "ambitious";

	public const string Schemer = "schemer";

	public const string Vengeful = "vengeful";

	public const string Honest = "honest";

	public const string Liar = "liar";

	public const string Generous = "generous";

	public const string Mad = "mad";

	public const string Charismatic = "charismatic";

	public const string Lazy = "lazy";

	public const string Diligent = "diligent";

	public const string Sadist = "sadist";

	public const string Merciful = "merciful";

	public const string Addict = "addict";

	public const string Calculating = "calculating";

	public const string Proud = "proud";

	public const string Drunk = "drunk";

	public const string OldSchool = "oldschool";

	public const string Bold = "bold";

	public const string Diplomat = "diplomat";

	public const string Pious = "pious";

	public static readonly string[] All = new string[24]
	{
		"hothead", "greedy", "coward", "paranoid", "ambitious", "schemer", "vengeful", "honest", "liar", "generous",
		"mad", "charismatic", "lazy", "diligent", "sadist", "merciful", "addict", "calculating", "proud", "drunk",
		"oldschool", "bold", "diplomat", "pious"
	};

	public static readonly string[] CouncilTraits = new string[10] { "greedy", "honest", "liar", "diligent", "lazy", "ambitious", "paranoid", "drunk", "diplomat", "generous" };

	private static readonly (string a, string b)[] Opposites = new(string, string)[11]
	{
		("hothead", "coward"),
		("hothead", "diplomat"),
		("honest", "liar"),
		("lazy", "diligent"),
		("sadist", "merciful"),
		("greedy", "generous"),
		("calculating", "mad"),
		("proud", "coward"),
		("oldschool", "schemer"),
		("bold", "coward"),
		("hothead", "calculating")
	};

	private static readonly string[] BlackFirst = new string[12]
	{
		"Darnell", "Tyrone", "Marcus", "Andre", "DeShawn", "Jamal", "Lamar", "Terrell", "Curtis", "Reggie",
		"Malik", "Dwayne"
	};

	private static readonly string[] BlackLast = new string[10] { "Jackson", "Washington", "Brooks", "Harris", "Coleman", "Pierce", "Bell", "Simmons", "Jenkins", "Grant" };

	private static readonly string[] LatinoFirst = new string[12]
	{
		"Hector", "Ramon", "Luis", "Esteban", "Javier", "Raul", "Mateo", "Diego", "Carlos", "Ernesto",
		"Joaquin", "Rafael"
	};

	private static readonly string[] LatinoLast = new string[10] { "Ortega", "Ramirez", "Fuentes", "Delgado", "Castillo", "Morales", "Navarro", "Reyes", "Salazar", "Vega" };

	private static readonly string[] WhiteFirst = new string[12]
	{
		"Billy", "Earl", "Dale", "Wade", "Cletus", "Randy", "Buck", "Travis", "Hank", "Floyd",
		"Jimmy", "Cody"
	};

	private static readonly string[] WhiteLast = new string[10] { "Hollis", "Tucker", "McCoy", "Boone", "Pruitt", "Dawson", "Hatcher", "Riggs", "Beaumont", "Colter" };

	private static readonly string[] KoreanFirst = new string[8] { "Min-ho", "Jae-won", "Sung-min", "Dong-hyun", "Tae-yang", "Hyun-woo", "Ji-hoon", "Seung-ho" };

	private static readonly string[] KoreanLast = new string[8] { "Park", "Kim", "Lee", "Choi", "Jung", "Kang", "Yoon", "Han" };

	private static readonly string[] Nicks = new string[24]
	{
		"Smokey", "Big", "Lil", "Ghost", "Ice", "Loco", "Shadow", "Snake", "Tank", "Doc",
		"Preacher", "Spider", "Bones", "Chains", "Razor", "Diesel", "Spooky", "Flaco", "Gordo", "Puppet",
		"Saint", "Viper", "Mad Dog", "Blade"
	};

	public static bool Clashes(string a, string b)
	{
		if (!(a == b))
		{
			return Opposites.Any(((string a, string b) o) => (o.a == a && o.b == b) || (o.a == b && o.b == a));
		}
		return true;
	}

	public static List<string> Roll(Random rnd, int count, string[] pool = null, string forced = null)
	{
		pool = pool ?? All;
		List<string> list = new List<string>();
		if (forced != null)
		{
			list.Add(forced);
		}
		int num = 0;
		while (list.Count < count && num++ < 100)
		{
			string t = pool[rnd.Next(pool.Length)];
			if (!list.Any((string x) => Clashes(x, t)))
			{
				list.Add(t);
			}
		}
		return list;
	}

	private static string[][] PoolFor(string gangId)
	{
		switch (gangId)
		{
		case "families":
		case "ballas":
			return new string[2][] { BlackFirst, BlackLast };
		case "vagos":
		case "aztecas":
		case "madrazo":
		case "marabunta":
		case "elrubio":
		case "kayo_smug":
		case "kayo_port":
			return new string[2][] { LatinoFirst, LatinoLast };
		case "oneil":
		case "cult":
		case "lost":
			return new string[2][] { WhiteFirst, WhiteLast };
		case "kkangpae":
			return new string[2][] { KoreanFirst, KoreanLast };
		default:
		{
			string[][] array = new string[4][] { BlackFirst, LatinoFirst, WhiteFirst, KoreanFirst };
			string[][] array2 = new string[4][] { BlackLast, LatinoLast, WhiteLast, KoreanLast };
			int num = Math.Abs(gangId.GetHashCode()) % array.Length;
			return new string[2][]
			{
				array[num],
				array2[num]
			};
		}
		}
	}

	public static string Name(Random rnd, string gangId)
	{
		string[][] array = PoolFor(gangId);
		string text = array[0][rnd.Next(array[0].Length)];
		string text2 = array[1][rnd.Next(array[1].Length)];
		if (!(rnd.NextDouble() < 0.6))
		{
			return text + " " + text2;
		}
		return text + " \"" + Nicks[rnd.Next(Nicks.Length)] + "\" " + text2;
	}

	public static string LeaderModel(Gang g, Random rnd)
	{
		List<string> list = g.Skins.Where((string s) => s.Contains("boss") || s.Contains("og") || s.Contains("lieut") || s.Contains("speak") || s == "ig_clay" || s == "ig_terry" || s.StartsWith("a_m_o_")).ToList();
		if (list.Count > 0)
		{
			return list[rnd.Next(list.Count)];
		}
		List<string> list2 = g.Skins.Where((string s) => !s.StartsWith("g_f_") && !s.StartsWith("a_f_")).ToList();
		if (list2.Count > 0)
		{
			return list2[rnd.Next(list2.Count)];
		}
		if (g.Skins.Count <= 0)
		{
			return "g_m_m_chiboss_01";
		}
		return g.Skins[0];
	}
}
