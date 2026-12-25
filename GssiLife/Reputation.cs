using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Native;
using GTA.UI;
using GSSI.Gangs;
using GSSI.Ui;

namespace GssiLife;

public static class Reputation
{
	public static readonly string[] Names = { "Новичок", "Делец", "Авторитет", "Босс", "Дон", "Крёстный отец" };
	public static readonly int[] Thresholds = { 0, 100, 300, 700, 1500, 3000 };
	public const int MafiaLevel = 3;
	public const int MaxPoints = 5000;
	public const int MafiaColor = 0x6B0F1A;

	public static readonly string[] MafiaSkins = { "g_m_m_armlieut_01", "g_m_m_armboss_01", "s_m_m_highsec_01", "s_m_m_highsec_02", "a_m_m_business_01", "a_m_y_business_01", "a_m_y_business_02", "a_m_y_business_03" };
	public static readonly string[] MafiaCars = { "schafter2", "cognoscenti", "cog55", "superd", "baller2", "oracle2" };

	private static readonly string[] FamilyRanks = { "Молодая семья", "Семья с улиц", "Растущая семья", "Хозяева квартала", "Уважаемая семья", "Синдикат семьи", "Теневая власть", "Коза ностра", "Великая семья", "Комиссия Лос-Сантоса" };

	private static readonly Random rnd = new Random();
	private static bool dirty;
	private static int nextSlow, nextSave, nextClub, nextRacket, nextGuards, wantedSince, nextBribe;
	private static bool wantedMulSet;
	private static string lastMine;
	private static HashSet<string> knownGangs;
	private static readonly HashSet<int> armed = new HashSet<int>();

	private static PlayerState S => GssiLedger.State;
	public static bool Ready => S != null;

	public static int Points => (int)L("rep.points");

	public static int Level => LevelOf(Points);

	public static int LevelOf(int p)
	{
		for (int i = Thresholds.Length - 1; i > 0; i--) if (p >= Thresholds[i]) return i;
		return 0;
	}

	public static string LevelName(int l) => Names[Math.Max(0, Math.Min(Names.Length - 1, l))];

	public static string NextName => Level + 1 < Names.Length ? Names[Level + 1] : null;

	public static int ToNext => Level + 1 < Thresholds.Length ? Thresholds[Level + 1] - Points : 0;

	public static float Progress
	{
		get
		{
			int l = Level;
			if (l + 1 >= Thresholds.Length) return 1f;
			return Math.Max(0f, Math.Min(1f, (Points - Thresholds[l]) / (float)(Thresholds[l + 1] - Thresholds[l])));
		}
	}

	public static void Add(int n, string why)
	{
		PlayerState s = S;
		if (s == null || n == 0) return;
		try
		{
			int before = Points;
			int after = Math.Max(0, Math.Min(MaxPoints, before + n));
			if (after == before) return;
			Set("rep.points", after);
			string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "|" + (n > 0 ? "+" : "") + n + "|" + (why ?? "").Replace("|", "/").Replace("\n", " ");
			s.Data.TryGetValue("rep.log", out string log);
			List<string> lines = string.IsNullOrEmpty(log) ? new List<string>() : log.Split('\n').ToList();
			lines.Add(line);
			if (lines.Count > 60) lines.RemoveRange(0, lines.Count - 60);
			s.Data["rep.log"] = string.Join("\n", lines);
			dirty = true;
			GssiLog.Write("rep: " + (n > 0 ? "+" : "") + n + " за " + why + " (итого " + after + ", " + LevelName(LevelOf(after)) + ")");
			int lb = LevelOf(before), la = LevelOf(after);
			if (la > lb)
			{
				Toast.Show("Репутация", "Новый уровень: " + LevelName(la), new Col(201, 162, 39), Perks(la));
				Gfx.Sound("Mission_Pass_Notify", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
				if (la >= MafiaLevel && lb < MafiaLevel)
				{
					if (HasGang() && !IsMafiaMine())
						Notification.PostTicker("~y~Репутация «" + LevelName(la) + "»:~s~ ваша банда может стать мафиозной Семьёй — F3 → Война банд → «Стать мафией».", isImportant: true);
					else if (!HasGang())
						Notification.PostTicker("~y~Репутация «" + LevelName(la) + "»:~s~ если создадите банду, это будет мафиозная Семья.", isImportant: true);
				}
			}
			else if (la < lb)
			{
				Notification.PostTicker("~r~Репутация упала:~s~ теперь вы «" + LevelName(la) + "».", isImportant: false);
			}
		}
		catch (Exception ex) { GssiLog.Write("rep add: " + ex.Message); }
	}

	public static List<string> Journal(int max)
	{
		var r = new List<string>();
		if (S == null || !S.Data.TryGetValue("rep.log", out string log) || string.IsNullOrEmpty(log)) return r;
		string[] a = log.Split('\n');
		for (int i = a.Length - 1; i >= 0 && r.Count < max; i--) r.Add(a[i]);
		return r;
	}

	public static string Perks(int l)
	{
		switch (l)
		{
			case 0: return "Вас не знают: банды проверяют на прочность, чаще задирают и нападают на бизнесы.";
			case 1: return "Вас начинают знать: банды ведут себя как обычно.";
			case 2: return "Уважают: нападения на бизнесы реже, банды охотнее идут на мир, +1 боец в отряде.";
			case 3: return "Босс: войны с вами реже, мир и дань — охотнее, бойцы идут сами, обучение дешевле. Банда может стать мафией.";
			case 4: return "Дон: банды боятся нападать, почти всегда соглашаются на мир и дань, +2 бойца.";
			default: return "Крёстный отец: весь город платит уважение — нападения редки, бойцов много, всё дешевле.";
		}
	}

	private static int Lv => S == null ? 1 : Level;

	public static float WarFactorVsMe() => new[] { 1.4f, 1.15f, 1f, 0.75f, 0.55f, 0.4f }[Lv] * (IsMafiaMine() ? 0.85f : 1f);

	public static float NoticeFactor() => new[] { 0.8f, 1f, 1.2f, 1.6f, 2.2f, 3f }[Lv];

	public static int DiploBonus(string action)
	{
		switch (action)
		{
			case "truce": case "nap": case "alliance": case "demand": case "liege": case "business": case "borrow": case "joint":
				return new[] { -10, -4, 0, 8, 15, 22 }[Lv] + (IsMafiaMine() && (action == "demand" || action == "liege") ? 5 : 0);
			default: return 0;
		}
	}

	public static int RaidSlowPct() => new[] { 0, 0, 10, 25, 40, 55 }[Lv] + (IsMafiaMine() ? 10 : 0);

	public static bool SlowsRaids() => S != null && rnd.Next(100) < RaidSlowPct();

	public static int ExtraCompanions() => new[] { 0, 0, 1, 1, 2, 3 }[Lv];

	public static int RecruitBonus() => Lv >= 5 ? 2 : (Lv >= MafiaLevel ? 1 : 0);

	public static float PriceFactor() => new[] { 1.15f, 1f, 0.95f, 0.85f, 0.75f, 0.65f }[Lv];

	public static void OnHeist(bool ok, bool prep, string name)
	{
		if (ok) Add(prep ? 10 : 60, (prep ? "подготовка ограбления: " : "ограбление: ") + name);
		else Add(-20, "провал ограбления: " + name);
	}

	public static void OnRaid(bool defended, string what) => Add(defended ? 15 : -15, (defended ? "отбит рейд: " : "рейд не отбит: ") + what);

	public static void OnBusinessDefended(string id) => Add(12, "отбито нападение у бизнеса " + id);

	public static void OnBusinessLost(string name) => Add(-30, "потерян бизнес: " + name);

	public static void OnGangWar(bool involved, bool won, bool defending)
	{
		if (!involved) return;
		if (won) Add(defending ? 30 : 40, defending ? "отбита война банд" : "победа в войне банд");
		else Add(-25, defending ? "район потерян в войне банд" : "поражение в войне банд");
	}

	private static GangWar Gw
	{
		get { try { GangWar g = GangWar.Current; return g != null && g.S != null ? g : null; } catch { return null; } }
	}

	public static bool HasGang()
	{
		GangWar g = Gw;
		return g != null && !string.IsNullOrEmpty(g.S.MyGangId) && g.S.Find(g.S.MyGangId) != null;
	}

	public static bool IsMafia(string gangId)
	{
		PlayerState s = S;
		GangWar g = Gw;
		if (s == null || g == null || string.IsNullOrEmpty(gangId) || gangId != g.S.MyGangId) return false;
		return s.Data.TryGetValue("rep.mafia." + gangId, out string v) && v == "1";
	}

	public static bool IsMafiaMine()
	{
		GangWar g = Gw;
		return g != null && IsMafia(g.S.MyGangId);
	}

	public static bool IsMafiaOrDon() => S != null && HasGang() && (IsMafiaMine() || Level >= 4);

	public static bool IsAnyMafia(string gangId) => IsMafia(gangId) || AiMafia.Is(gangId);

	public static bool CanBecomeMafia() => S != null && HasGang() && !IsMafiaMine() && Level >= MafiaLevel;

	public static string BecomeMafia(bool created = false)
	{
		PlayerState s = S;
		GangWar g = Gw;
		if (s == null || g == null) return "Война банд выключена";
		Gang gang = g.S.Find(g.S.MyGangId);
		if (gang == null) return "Сначала создайте или выберите свою банду";
		if (Level < MafiaLevel) return "Нужна репутация «" + LevelName(MafiaLevel) + "»";
		s.Data["rep.mafia." + gang.Id] = "1";
		ApplyLook(gang);
		dirty = true;
		GssiLog.Write("rep: gang " + gang.Id + " is now mafia family" + (created ? " (created)" : ""));
		Toast.Show(created ? "Вы создали не банду, а Семью" : "Банда стала Семьёй", gang.Name, Col.Rgb(MafiaColor), "Костюмы, чёрные машины, крышевание районов, подкуп полиции, надёжные бойцы.");
		Gfx.Sound("Mission_Pass_Notify", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
		return null;
	}

	public static string DropMafia()
	{
		PlayerState s = S;
		GangWar g = Gw;
		if (s == null || g == null) return "Война банд выключена";
		Gang gang = g.S.Find(g.S.MyGangId);
		if (gang == null) return "Нет банды";
		s.Data.Remove("rep.mafia." + gang.Id);
		RevertLook(gang);
		dirty = true;
		GssiLog.Write("rep: gang " + gang.Id + " is ordinary gang again");
		return null;
	}

	private static void ApplyLook(Gang gang)
	{
		PlayerState s = S;
		GangWar g = Gw;
		if (s == null || g == null) return;
		string key = "rep.mafia.orig." + gang.Id;
		if (!s.Data.ContainsKey(key))
		{
			s.Data[key] = string.Join("\u0001", new[] { gang.Name ?? "", gang.Color.ToString(CultureInfo.InvariantCulture), string.Join(",", gang.Skins), string.Join(",", gang.Vehicles) });
			try { GssiLifeScript.Instance?.SaveNow(); } catch { }
		}
		if (gang.Name == null || !gang.Name.StartsWith("Семья")) gang.Name = "Семья " + (gang.Name ?? "");
		gang.Color = MafiaColor;
		gang.Skins = MafiaSkins.ToList();
		gang.Vehicles = MafiaCars.ToList();
		g.MarkDirty();
		dirty = true;
	}

	private static void RevertLook(Gang gang)
	{
		PlayerState s = S;
		GangWar g = Gw;
		if (s == null || g == null) return;
		string key = "rep.mafia.orig." + gang.Id;
		if (!s.Data.TryGetValue(key, out string v)) return;
		string[] a = v.Split('\u0001');
		if (a.Length == 4)
		{
			gang.Name = a[0];
			if (int.TryParse(a[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int c)) gang.Color = c;
			List<string> skins = a[2].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
			List<string> cars = a[3].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
			if (skins.Count > 0) gang.Skins = skins;
			gang.Vehicles = cars;
		}
		s.Data.Remove(key);
		g.MarkDirty();
		dirty = true;
		GssiLog.Write("rep: gang " + gang.Id + " look restored (not player's family)");
	}

	public static void PaintCar(Vehicle v, string gangId)
	{
		try
		{
			if (v == null || !v.Exists() || !IsAnyMafia(gangId)) return;
			Function.Call(Hash.SET_VEHICLE_CUSTOM_PRIMARY_COLOUR, v, 8, 8, 10);
			Function.Call(Hash.SET_VEHICLE_CUSTOM_SECONDARY_COLOUR, v, 8, 8, 10);
			Function.Call(Hash.SET_VEHICLE_WINDOW_TINT, v, 1);
		}
		catch { }
	}

	public static string MafiaRankName(int r)
	{
		try { return IsMafiaMine() ? FamilyRanks[Math.Max(0, Math.Min(9, r))] : null; }
		catch { return null; }
	}

	public static string MemberTitleSuffix(int level)
	{
		try
		{
			if (!IsMafiaMine()) return "";
			string t = level >= 10 ? "Правая рука дона" : level >= 8 ? "Консильери" : level >= 6 ? "Капо" : level >= 3 ? "Солдат" : "Пиччотто";
			return "  —  " + t;
		}
		catch { return ""; }
	}

	private static void MafiaTick(PlayerState s)
	{
		GangWar g = Gw;
		if (g == null) return;
		string mine = g.S.MyGangId ?? "";
		if (knownGangs == null) knownGangs = new HashSet<string>(g.S.Gangs.Select(x => x.Id));

		foreach (string key in s.Data.Keys.Where(k => k.StartsWith("rep.mafia.orig.")).ToList())
		{
			string id = key.Substring("rep.mafia.orig.".Length);
			Gang gg = g.S.Find(id);
			if (gg == null) { s.Data.Remove(key); dirty = true; continue; }
			if (id != mine || !IsMafia(id)) RevertLook(gg);
		}
		Gang gang = string.IsNullOrEmpty(mine) ? null : g.S.Find(mine);
		if (gang != null && IsMafia(mine) && !s.Data.ContainsKey("rep.mafia.orig." + mine)) ApplyLook(gang);
		if (lastMine == null) { lastMine = mine; return; }
		if (mine == lastMine) return;
		lastMine = mine;
		if (gang == null || IsMafia(mine)) return;
		bool created = gang.Custom && !knownGangs.Contains(gang.Id);
		if (Level >= MafiaLevel && created)
		{
			BecomeMafia(created: true);
		}
		else if (Level >= MafiaLevel)
		{
			Notification.PostTicker("~y~Репутация «" + LevelName(Level) + "»:~s~ эту банду можно сделать мафиозной Семьёй — F3 → Война банд → «Стать мафией».", isImportant: true);
		}
		else
		{
			Notification.PostTicker("~y~Обычная банда.~s~ Наберите репутацию «" + LevelName(MafiaLevel) + "» — и банду можно будет перерастить в мафию.", isImportant: false);
		}
		foreach (Gang x in g.S.Gangs) knownGangs.Add(x.Id);
	}

	public static void Tick(PlayerState s)
	{
		if (s == null) return;
		int now = Game.GameTime;
		try
		{
			bool mafia = IsMafiaMine();

			if (mafia) { Function.Call(Hash.SET_WANTED_LEVEL_MULTIPLIER, 0.5f); wantedMulSet = true; }
			else if (wantedMulSet) { Function.Call(Hash.SET_WANTED_LEVEL_MULTIPLIER, 1f); wantedMulSet = false; }

			if (now < nextSlow) return;
			nextSlow = now + 2000;
			if (!s.Data.ContainsKey("rep.points")) Seed(s);
			MafiaTick(s);
			PollIncome(s);
			PollBusinesses(s);
			if (nextClub == 0) nextClub = now + 600000;
			if (now >= nextClub) { nextClub = now + 600000; Club(s); }
			if (mafia)
			{
				Bribe(now);
				if (now >= nextGuards) { nextGuards = now + 3000; ReliableCrew(); }
				if (nextRacket == 0) nextRacket = now + 600000;
				if (now >= nextRacket) { nextRacket = now + 600000; Racket(); }
			}
			else { nextRacket = 0; }
			if (dirty && now >= nextSave)
			{
				dirty = false;
				nextSave = now + 5000;
				GssiLifeScript.Instance?.SaveNow();
			}
		}
		catch (Exception ex) { GssiLog.Write("rep tick: " + ex.Message); nextSlow = now + 10000; }
	}

	private static void Seed(PlayerState s)
	{
		int biz = GssiEconomy.Owned(s).Count();
		long inc = IncomeTotal(s);
		int p = biz * 15 + (int)Math.Min(150, inc / 20000);
		Set("rep.points", Math.Min(MaxPoints, p));
		Set("rep.inc.seen", inc);
		s.Data["rep.biz.seen"] = string.Join(",", GssiEconomy.Owned(s).Select(b => b.Id));
		s.Data["rep.log"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "|+" + p + "|начало: " + biz + " бизнесов, доход $" + inc.ToString("N0");
		dirty = true;
		GssiLog.Write("rep: seed " + p + " (businesses " + biz + ", income " + inc + ") — " + LevelName(LevelOf(p)));
	}

	private static long IncomeTotal(PlayerState s)
	{
		long t = 0;
		foreach (KeyValuePair<string, string> kv in s.Data)
		{
			if (!kv.Key.StartsWith("ledger.in.") || kv.Key == "ledger.in.mafia") continue;
			if (long.TryParse(kv.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long v)) t += v;
		}
		return t;
	}

	private static void PollIncome(PlayerState s)
	{
		long total = IncomeTotal(s);
		long seen = L("rep.inc.seen");
		if (total < seen) { Set("rep.inc.seen", total); return; }
		long diff = total - seen;
		if (diff < 10000) return;
		Set("rep.inc.seen", total - diff % 10000);
		Add((int)Math.Min(40, diff / 10000), "доход $" + diff.ToString("N0"));
	}

	private static void PollBusinesses(PlayerState s)
	{
		s.Data.TryGetValue("rep.biz.seen", out string seen);
		HashSet<string> set = new HashSet<string>((seen ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
		bool changed = false;
		foreach (BusinessState b in GssiEconomy.Owned(s))
		{
			if (set.Add(b.Id))
			{
				changed = true;
				string name;
				try { name = GSSI.Ui.Menu.BizName(b.Category); } catch { name = b.Category; }
				Add(15, "новый бизнес: " + name);
			}
		}
		if (changed) s.Data["rep.biz.seen"] = string.Join(",", set);
	}

	private static void Club(PlayerState s)
	{
		BusinessState b = NightclubCore.Owned(s);
		if (b == null) return;
		int pop = NightclubCore.Popularity(s, b);
		if (pop >= 900) Add(4, "клуб на пике популярности");
		else if (pop >= 600) Add(2, "клуб популярен");
		else if (pop < 200) Add(-2, "клуб пустеет");
	}

	private static void Bribe(int now)
	{
		int w = Game.Player.WantedLevel;
		if (w < 4) { wantedSince = 0; return; }
		if (wantedSince == 0) wantedSince = now;
		if (now - wantedSince > 45000 && now >= nextBribe)
		{
			nextBribe = now + 90000;
			wantedSince = 0;
			Game.Player.WantedLevel = 3;
			Notification.PostTicker("~y~Семья:~s~ подкупленные копы отстали — розыск ниже.", isImportant: false);
			GssiLog.Write("rep: mafia bribe, wanted " + w + " -> 3");
		}
	}

	private static void ReliableCrew()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		PedGroup grp = me.PedGroup;
		if (grp == null) return;
		int n = grp.MemberCount;
		for (int i = 0; i < n; i++)
		{
			Ped p = grp.GetMember(i);
			if (p == null || !p.Exists() || p.IsDead || armed.Contains(p.Handle)) continue;
			armed.Add(p.Handle);
			p.Armor = 100;
			p.Accuracy = Math.Max(p.Accuracy, 60);
		}
		if (armed.Count > 200) armed.Clear();
	}

	private static void Racket()
	{
		GangWar g = Gw;
		if (g == null || !g.Map.Loaded) return;
		int d = g.Map.DistrictsOf(g.S.MyGangId, g.S).Count;
		if (d <= 0) return;
		int per = Level >= 5 ? 1300 : Level >= 4 ? 900 : 600;
		long sum = Math.Min(40000L, (long)d * per);
		GssiLedger.Income("mafia", sum, "Крышевание районов Семьи");
		GssiNotify.Auto("Семья: дань с " + d + " районов +$" + sum.ToString("N0"));
		GssiLog.Write("rep: racket " + d + " districts +" + sum);
	}

	private static long L(string k)
	{
		PlayerState s = S;
		if (s == null || !s.Data.TryGetValue(k, out string v)) return 0;
		long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out long r);
		return r;
	}

	private static void Set(string k, long v)
	{
		if (S != null) S.Data[k] = v.ToString(CultureInfo.InvariantCulture);
	}
}
