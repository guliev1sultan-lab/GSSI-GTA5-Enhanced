using System;
using System.Collections.Generic;
using GSSI.Ui;

namespace GSSI.Core;

public static class Stats
{
	private const string FileName = "stats.json";

	private static StatsFile data = new StatsFile();

	private static bool dirty;

	private static float nextSave;

	public const string Gangs = "gangs";

	public const string Items = "items";

	public const string Trade = "trade";

	public const string Jobs = "jobs";

	public const string Property = "property";

	public const string General = "general";

	public static readonly string[] Categories = new string[6] { "gangs", "items", "trade", "jobs", "property", "general" };

	public static readonly AchievementDef[] All = new AchievementDef[119]
	{
		A("firstblood", "kills", 1L, "gangs"),
		A("cleaner", "kills", 50L, "gangs"),
		A("butcher", "kills", 250L, "gangs"),
		A("deathangel", "kills", 1000L, "gangs"),
		A("corner", "captured", 1L, "gangs"),
		A("expansion", "captured", 10L, "gangs"),
		A("conqueror", "captured", 50L, "gangs"),
		A("colonist", "neutral", 5L, "gangs"),
		A("firstwar", "warswon", 1L, "gangs"),
		A("general", "warswon", 10L, "gangs"),
		A("warlord", "warswon", 30L, "gangs"),
		A("beaten", "districtslost", 5L, "gangs"),
		A("syndicate", "rank", 6L, "gangs"),
		A("kings", "rank", 10L, "gangs"),
		A("wholecity", "finale", 1L, "gangs"),
		A("respected", "authority", 50L, "gangs"),
		A("legend", "authority", 100L, "gangs"),
		A("beheading", "leaderskilled", 1L, "gangs"),
		A("headhunter", "leaderskilled", 5L, "gangs"),
		A("army", "armycalls", 1L, "gangs"),
		A("general", "armycalls", 10L, "gangs"),
		A("skyfire", "strikes", 5L, "gangs"),
		A("fromzero10", "fromzero", 10L, "gangs"),
		A("fromzero50", "fromzero", 50L, "gangs"),
		A("fixer", "events", 10L, "gangs"),
		A("sage", "events", 50L, "gangs"),
		A("puppeteer", "schemesok", 5L, "gangs"),
		A("clumsy", "schemesfound", 5L, "gangs"),
		A("diplomat", "pacts", 5L, "gangs"),
		A("shoulder", "alliances", 1L, "gangs"),
		A("judas", "betrayals", 1L, "gangs"),
		A("bloodfeud", "vendettas", 1L, "gangs"),
		A("council", "councillors", 7L, "gangs"),
		A("builder", "buildings", 1L, "gangs"),
		A("developer", "buildings", 10L, "gangs"),
		A("cleanmoney", "laundered", 100L, "gangs"),
		A("fullstash", "stashmoney", 1000000L, "gangs"),
		A("businessman", "actions", 10L, "gangs"),
		A("fistfighter", "brawls", 5L, "gangs"),
		A("raider", "raids", 5L, "gangs"),
		A("carthief", "bosscars", 5L, "gangs"),
		A("pusher", "deals", 5L, "gangs"),
		A("negotiator", "negotiations", 5L, "gangs"),
		A("bulletproof", "hitmen", 5L, "gangs"),
		A("bodysnatcher", "possessions", 10L, "gangs"),
		A("callafriend", "powers", 25L, "gangs"),
		A("motorcade", "motorcades", 1L, "gangs"),
		A("airborne", "aircraft", 5L, "gangs"),
		A("crew", "companions", 10L, "gangs"),
		A("veteran", "companionlevel", 10L, "gangs"),
		A("rip", "companionsdead", 1L, "gangs"),
		A("streetfriends", "uniquefriends", 3L, "gangs"),
		A("streetall", "sm.kinds", 7L, "gangs"),
		A("rapfan", "hang.battle", 3L, "gangs"),
		A("blockparty", "hang.any", 25L, "gangs"),
		A("raided", "raid.seen", 1L, "gangs"),
		A("bailout", "raid.rescue", 3L, "gangs"),
		A("fence", "market.buy", 5L, "gangs"),
		A("offtruck", "market.sell", 10L, "gangs"),
		A("artist", "graffiti", 10L, "gangs"),
		A("painter", "graffitiover", 25L, "gangs"),
		A("hardking", "finale.hard", 1L, "gangs"),
		A("neutralgone", "neutralgone", 1L, "gangs"),
		A("rentier", "cashearned", 100000L, "gangs"),
		A("tycoon", "cashearned", 1000000L, "gangs"),
		A("investor", "resbought", 100L, "gangs"),
		A("coach", "trainings", 10L, "gangs"),
		A("doublekill", "ks.double", 1L, "gangs"),
		A("monsterkill", "ks.monster", 1L, "gangs"),
		A("killingspree", "ks.spree", 1L, "gangs"),
		A("godlike", "ks.godlike", 1L, "gangs"),
		A("wickedsick", "ks.wickedsick", 1L, "gangs"),
		A("announcer", "streaks", 50L, "gangs"),
		A("fedwall", "fedsrepelled", 1L, "gangs"),
		A("fedfortress", "fedsrepelled", 10L, "gangs"),
		A("fedretake", "fedretaken", 1L, "gangs"),
		A("picker", "picked", 50L, "items"),
		A("hoarder", "picked", 500L, "items"),
		A("legendary", "legendary", 1L, "items"),
		A("roleplayer", "used", 25L, "items"),
		A("lostall", "inventorylost", 1L, "items"),
		A("musician", "chords", 100L, "items"),
		A("foodie", "eaten", 50L, "items"),
		A("trader", "trademoney", 100000L, "trade"),
		A("millionaire", "trademoney", 1000000L, "trade"),
		A("insider", "traderrep", 100L, "trade"),
		A("nodiscount", "tradersbeaten", 1L, "trade"),
		A("fleet", "vehiclesbought", 5L, "trade"),
		A("arsenal", "weaponsbought", 10L, "trade"),
		A("smuggler", "smuggled", 10L, "trade"),
		A("haggler", "haggled", 25L, "trade"),
		A("vigilante12", "job.vigilante", 12L, "jobs"),
		A("paramedic12", "job.paramedic", 12L, "jobs"),
		A("firefighter12", "job.firefighter", 12L, "jobs"),
		A("taxi50", "job.taxi", 50L, "jobs"),
		A("pimp10", "job.pimp", 10L, "jobs"),
		A("trucker25", "job.trucker", 25L, "jobs"),
		A("jobmoney", "jobmoney", 250000L, "jobs"),
		A("online1", "onlinecars", 1L, "jobs"),
		A("online25", "onlinecars", 25L, "jobs"),
		A("online100", "onlinecars", 100L, "jobs"),
		A("newhome", "props.owned", 1L, "property"),
		A("landlord", "props.owned", 5L, "property"),
		A("mogul", "props.owned", 20L, "property"),
		A("parked", "props.stored", 1L, "property"),
		A("carpark", "props.stored", 50L, "property"),
		A("fullgarage", "props.fullgarage", 1L, "property"),
		A("bigspender", "props.spent", 5000000L, "property"),
		A("sleeper", "props.rests", 10L, "property"),
		A("local", "hours", 10L, "general"),
		A("oldtimer", "hours", 50L, "general"),
		A("golive", "stream.started", 1L, "gangs"),
		A("streamer", "stream.viewers", 500L, "gangs"),
		A("bigdeal", "deals", 1L, "gangs"),
		A("kingpin", "deals", 10L, "gangs"),
		A("hijacker", "hijacks", 1L, "gangs"),
		A("highwayman", "hijacks", 10L, "gangs"),
		A("armored", "use.plate", 25L, "items"),
		A("safekeeping", "stash.in", 100L, "items")
	};

	private static float secondCarry;

	public static int EarnedCount => data.Earned.Count;

	private static AchievementDef A(string id, string stat, long goal, string cat)
	{
		return new AchievementDef
		{
			Id = id,
			Stat = stat,
			Goal = goal,
			Category = cat
		};
	}

	public static void Load()
	{
		data = Storage.Load<StatsFile>("stats.json") ?? new StatsFile();
		if (data.Counters == null)
		{
			data.Counters = new Dictionary<string, long>();
		}
		if (data.Earned == null)
		{
			data.Earned = new Dictionary<string, string>();
		}
	}

	public static void Save()
	{
		Storage.Save("stats.json", data);
		dirty = false;
	}

	public static void Reset()
	{
		data = new StatsFile();
		Storage.Delete("stats.json");
	}

	public static long Get(string key)
	{
		if (!data.Counters.TryGetValue(key, out var value))
		{
			return 0L;
		}
		return value;
	}

	public static void Add(string key, long n = 1L)
	{
		if (n != 0L)
		{
			data.Counters[key] = Get(key) + n;
			dirty = true;
			Check(key);
		}
	}

	public static void Max(string key, long value)
	{
		if (value > Get(key))
		{
			data.Counters[key] = value;
			dirty = true;
			Check(key);
		}
	}

	public static bool Earned(string id)
	{
		return data.Earned.ContainsKey(id);
	}

	public static string EarnedOn(string id)
	{
		if (!data.Earned.TryGetValue(id, out var value))
		{
			return null;
		}
		return value;
	}

	private static void Check(string key)
	{
		AchievementDef[] all = All;
		foreach (AchievementDef achievementDef in all)
		{
			if (!(achievementDef.Stat != key) && !Earned(achievementDef.Id) && Get(key) >= achievementDef.Goal)
			{
				data.Earned[achievementDef.Id] = DateTime.Now.ToString("yyyy-MM-dd");
				Toast.Show(Loc.T("ach.earned"), Loc.T("ach." + achievementDef.Id), new Col(242, 197, 17), Loc.T("ach." + achievementDef.Id + ".d"));
				Log.Write("Achievement: " + achievementDef.Id);
				Save();
			}
		}
	}

	public static void Tick(float dt)
	{
		secondCarry += dt;
		if (secondCarry >= 60f)
		{
			secondCarry -= 60f;
			Add("minutes", 1L);
			Max("hours", Get("minutes") / 60);
		}
		if (GSSI.Ui.Ui.Time >= nextSave)
		{
			nextSave = GSSI.Ui.Ui.Time + 30f;
			if (dirty)
			{
				Save();
			}
		}
	}
}
