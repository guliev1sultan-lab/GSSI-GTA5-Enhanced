using System;
using System.Collections.Generic;
using System.Globalization;
using GTA;
using GTA.Math;

namespace GssiLife;

internal static class StoryBiz
{
	internal const bool Enabled = true;

	internal const bool TakeOverFromGssiBiz = false;

	internal const int MaxLevel = 3;

	internal sealed class Item
	{
		public string Cat, Name, District;
		public long Price, Weekly;
		public Vector3 Pos;
		public int Blip;
		public string GssiBiz;
		public string Buyer;
		public string Note;

		public string[] Homes;
		public bool House => Homes != null;
	}

	internal static readonly Item[] Items =
	{
		new Item { Cat = "story_towing", Name = "Los Santos Towing Impound", District = "Дэвис", Price = 150000, Weekly = 3500, Pos = new Vector3(405.8286f, -1627.996f, 29.2928f), Blip = 68, GssiBiz = null, Buyer = "Франклин",
			Note = "в сюжете платят $500 за каждую отбуксированную машину; недельная сумма — оценка 7 машин" },
		new Item { Cat = "story_cab", Name = "Downtown Cab Co.", District = "Восточный Вайнвуд", Price = 200000, Weekly = 2000, Pos = new Vector3(898.3718f, -177.0764f, 72.68348f), Blip = 198, GssiBiz = "east_vinewood_downtown_cab", Buyer = "Франклин" },

		new Item { Cat = "story_doppler", Name = "Cinema Doppler", District = "Даунтаун Вайнвуд", Price = 10000000, Weekly = 132200, Pos = new Vector3(336.207f, 172.4251f, 102.2055f), Blip = 135, GssiBiz = "downtown_vinewood_doppler", Buyer = "Майкл" },
		new Item { Cat = "story_tencent", Name = "Ten Cent Theater", District = "Текстайл-Сити", Price = 20000000, Weekly = 264000, Pos = new Vector3(394.5495f, -703.3795f, 28.27281f), Blip = 135, GssiBiz = "textile_city_ten_cent", Buyer = "Майкл" },
		new Item { Cat = "story_tivoli", Name = "Tivoli Cinema", District = "Морнингвуд", Price = 30000000, Weekly = 142300, Pos = new Vector3(-1413.184f, -206.0555f, 46.29474f), Blip = 135, GssiBiz = "morningwood_tivoli", Buyer = "Майкл" },
		new Item { Cat = "story_golf", Name = "Los Santos Golf Club", District = "Ричман", Price = 150000000, Weekly = 264500, Pos = new Vector3(-1339.489f, -21.19435f, 50.34566f), Blip = 109, GssiBiz = "richman_golf_club", Buyer = "любой" },
		new Item { Cat = "story_scrapyard", Name = "Car Scrapyard", District = "Эль-Бурро-Хайтс", Price = 275000, Weekly = 5000, Pos = new Vector3(1524.329f, -2108.269f, 75.7248f), Blip = 380, GssiBiz = "el_burro_scrapyard", Buyer = "любой",
			Note = "в сюжете $150 за разбитую машину; недельная сумма — оценка (окупаемость 55 недель)" },
		new Item { Cat = "story_smoke", Name = "Smoke on the Water (сюжетный)", District = "Веспуччи", Price = 204000, Weekly = 9300, Pos = new Vector3(-1172.195f, -1577.427f, 3.38152f), Blip = 140, GssiBiz = "vespucci_smoke_on_water", Buyer = "Франклин" },
		new Item { Cat = "story_tequilala", Name = "Tequi-la-la", District = "Западный Вайнвуд", Price = 2000000, Weekly = 16500, Pos = new Vector3(-560.3809f, 274.5476f, 82.02014f), Blip = 93, GssiBiz = "west_vinewood_tequila", Buyer = "любой" },
		new Item { Cat = "story_henhouse", Name = "The Hen House", District = "Палето-Бэй", Price = 80000, Weekly = 920, Pos = new Vector3(-296.7154f, 6259.732f, 30.49339f), Blip = 93, GssiBiz = "paleto_hen_house", Buyer = "любой" },
		new Item { Cat = "story_hookies", Name = "Hookies", District = "Северный Чумаш", Price = 600000, Weekly = 4700, Pos = new Vector3(-2201.402f, 4291f, 47.32429f), Blip = 93, GssiBiz = "north_chumash_hookies", Buyer = "Франклин или Майкл" },
		new Item { Cat = "story_pitchers", Name = "Pitchers", District = "Даунтаун Вайнвуд", Price = 750000, Weekly = 7100, Pos = new Vector3(221.0845f, 340.7849f, 104.5884f), Blip = 93, GssiBiz = null, Buyer = "любой" },
		new Item { Cat = "story_sonar", Name = "Sonar Collections Dock", District = "Палето-Ков", Price = 250000, Weekly = 23000, Pos = new Vector3(-1584.333f, 5193.487f, 2.95912f), Blip = 427, GssiBiz = null, Buyer = "любой",
			Note = "в сюжете недельного дохода нет: $23 000 за каждый контейнер ядерных отходов и $250 000 за все; координаты — main.c игры, свойство 3" },

		new Item { Cat = "home_michael", Name = "Особняк Майкла", District = "Рокфорд-Хиллз", Price = 3000000, Weekly = 0, Pos = new Vector3(-817f, 179f, 73f), Blip = 40, GssiBiz = null, Buyer = "любой", Homes = new[] { "michael" },
			Note = "дом героя: покупка даёт метку «Дом», предметы внутри и возрождение дома" },
		new Item { Cat = "home_franklin_hills", Name = "Дом Франклина (Вайнвуд-Хиллз)", District = "Вайнвуд-Хиллз", Price = 1200000, Weekly = 0, Pos = new Vector3(7.52f, 539.53f, 176.18f), Blip = 40, GssiBiz = null, Buyer = "любой", Homes = new[] { "franklin" } },
		new Item { Cat = "home_franklin_forum", Name = "Дом Франклина (Форум-драйв)", District = "Чамберлин-Хиллз", Price = 220000, Weekly = 0, Pos = new Vector3(-14f, -1441f, 31f), Blip = 40, GssiBiz = null, Buyer = "любой", Homes = new[] { "franklin" } },
		new Item { Cat = "home_trevor_trailer", Name = "Трейлер Тревора", District = "Сэнди-Шорс", Price = 40000, Weekly = 0, Pos = new Vector3(1973f, 3815f, 34f), Blip = 40, GssiBiz = null, Buyer = "любой", Homes = new[] { "trevor" } },
		new Item { Cat = "home_floyd_vespucci", Name = "Квартира Флойда / Тревора (Веспуччи)", District = "Веспуччи", Price = 150000, Weekly = 0, Pos = new Vector3(-1150f, -1521f, 11f), Blip = 40, GssiBiz = null, Buyer = "любой", Homes = new[] { "trevor" } },
		new Item { Cat = "home_lester", Name = "Дом Лестера", District = "Эль-Бурро-Хайтс", Price = 350000, Weekly = 0, Pos = new Vector3(1274f, -1721f, 55f), Blip = 40, GssiBiz = null, Buyer = "любой", Homes = new string[0] },
	};

	internal static bool IsHouse(string category) => Find(category)?.House == true;

	internal static bool StoryOwned(string category)
	{
		Item it = Find(category);
		if (it == null || it.Homes == null || it.Homes.Length == 0) return false;
		try
		{
			string hero = GSSI.Property.RealEstate.Character();
			foreach (string h in it.Homes) if (h == hero) return true;
		}
		catch { }
		return false;
	}

	private static readonly HashSet<string> Registered = new HashSet<string>();

	internal static bool Is(string category) => Enabled && category != null && Registered.Contains(category);

	internal static Item Find(string category)
	{
		foreach (Item it in Items) if (it.Cat == category) return it;
		return null;
	}

	internal static string Name(string category) => Find(category)?.Name ?? category;

	internal static void Register()
	{
		if (!Enabled) return;
		foreach (Item it in Items)
		{
			if (it.GssiBiz != null && !TakeOverFromGssiBiz) continue;
			if (PropertyRegistry.Find(it.Cat) != null) continue;
			PropertyRegistry.All.Add(Def(it));
			Registered.Add(it.Cat);
			GssiLog.Write("story biz: registered " + it.Cat + " $" + it.Price.ToString(CultureInfo.InvariantCulture) + " weekly $" + it.Weekly.ToString(CultureInfo.InvariantCulture));
		}
		foreach (Item it in Items)
		{
			if (!Registered.Contains(it.Cat)) GssiLog.Write("story biz: " + it.Cat + " left to GSSI (" + it.GssiBiz + ")");
		}
	}

	private static PropertyDef Def(Item it)
	{
		return new PropertyDef
		{
			Category = it.Cat,
			Title = it.Name,
			Brand = it.Name,
			Blip = it.Blip,
			SafeCap = 0,
			Probe = it.Pos,
			Sites = new PropertyDef.Site[1]
			{
				new PropertyDef.Site { Name = it.District, Price = it.Price, Entrance = it.Pos }
			},
			DailyIncome = (PlayerState s, BusinessState b) => (int)Daily(b),
			Tick = it.House ? null : AutoUpgrades
		};
	}

	internal static long Daily(BusinessState b)
	{
		Item it = Find(b.Category);
		if (it == null) return 0;
		double mul = 1.0 + 0.10 * Lv(b.Staff) + 0.05 * Lv(b.SecurityLevel) + 0.15 * Lv(b.EquipmentLevel);
		return (long)Math.Round(it.Weekly / 7.0 * mul);
	}

	private static int Lv(int v) => Math.Max(0, Math.Min(MaxLevel, v));

	private static int LevelOf(BusinessState b, int kind) => IsHouse(b.Category) ? MaxLevel : Lv(kind == KStaff ? b.Staff : kind == KSecurity ? b.SecurityLevel : b.EquipmentLevel);

	internal const int KStaff = 0, KSecurity = 1, KIncome = 2;
	private static readonly string[] KindName = { "Персонал", "Охрана", "Повышение дохода" };
	private static readonly string[] KindGain = { "+10% дохода", "+5% дохода", "+15% дохода" };

	internal static string KindTitle(int kind) => KindName[kind];

	internal static int Level(BusinessState b, int kind) => LevelOf(b, kind);

	internal static long Cost(BusinessState b, int kind)
	{
		Item it = Find(b.Category);
		if (it == null) return 0;
		int next = Level(b, kind) + 1;
		long unit = Math.Max(kind == KIncome ? 30000L : 20000L, it.Price * (kind == KIncome ? 5 : 3) / 100);
		return unit * next;
	}

	internal static string Label(BusinessState b, int kind)
	{
		if (IsHouse(b.Category)) return kind == KStaff ? "Дом героя: дохода и улучшений нет" : "—";
		int lv = Level(b, kind);
		if (lv >= MaxLevel) return KindName[kind] + ": максимум (" + lv + "/" + MaxLevel + ")";
		return KindName[kind] + " " + lv + "/" + MaxLevel + " → " + (lv + 1) + " (" + KindGain[kind] + ") — $" + Cost(b, kind).ToString("N0", CultureInfo.InvariantCulture);
	}

	internal static string Upgrade(PlayerState s, BusinessState b, int kind, string who)
	{
		if (b == null || !b.Owned || Find(b.Category) == null) return "Это не сюжетный бизнес";
		if (IsHouse(b.Category)) return "У дома героя нет улучшений";
		if (Level(b, kind) >= MaxLevel) return KindName[kind] + ": уже максимум";
		long cost = Cost(b, kind);
		if (!BusinessBank.Need(b.Category, cost)) return "Нужно $" + cost.ToString("N0", CultureInfo.InvariantCulture) + " на счёте бизнесов";
		GssiLedger.Expense(b.Category, cost, "Улучшение: " + KindName[kind]);
		int lv = Level(b, kind) + 1;
		if (kind == KStaff) b.Staff = lv; else if (kind == KSecurity) b.SecurityLevel = lv; else b.EquipmentLevel = lv;
		GssiLog.Write("story biz: " + b.Id + " upgrade " + KindName[kind] + " -> " + lv + " $" + cost.ToString(CultureInfo.InvariantCulture) + (who != null ? " (" + who + ")" : "") + ", income/day $" + Daily(b).ToString(CultureInfo.InvariantCulture));
		return null;
	}

	private static readonly Dictionary<string, int> nextAuto = new Dictionary<string, int>();

	private static void AutoUpgrades(PlayerState s, BusinessState b, Action save)
	{
		try
		{
			int now = Game.GameTime;
			if (nextAuto.TryGetValue(b.Id, out int due) && now < due) return;
			nextAuto[b.Id] = now + 60000;
			Assistants.Helper denis = Assistants.H[Assistants.Wh];
			if (!denis.Hired || denis.Paused) return;
			int best = -1;
			long bestCost = long.MaxValue;
			for (int k = 0; k < 3; k++)
			{
				if (Level(b, k) >= MaxLevel) continue;
				long c = Cost(b, k);
				if (c < bestCost) { best = k; bestCost = c; }
			}
			if (best < 0 || BusinessBank.Balance < bestCost * 2) return;
			string err = Upgrade(s, b, best, denis.Name);
			if (err == null)
			{
				GssiNotify.Auto(denis.Name + ": " + Name(b.Category) + " — " + KindName[best] + " до " + Level(b, best) + "/" + MaxLevel);
				save();
			}
		}
		catch (Exception ex) { GssiLog.Write("story biz: auto upgrade " + b.Id + ": " + ex.Message); }
	}
}
