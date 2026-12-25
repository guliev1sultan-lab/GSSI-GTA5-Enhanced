using System;
using System.Collections.Generic;
using System.Linq;
using GssiLife;
using GTA;
using GTA.Math;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public static class IslandGangs
{
	public const string CartelId = "elrubio";
	public const string SmugglersId = "kayo_smug";
	public const string PortId = "kayo_port";
	public const int FirstDistrict = 9001;
	public const int FirstZone = 90001;

	public sealed class Def
	{
		public int Id;
		public string Name;
		public float X1, Y1, X2, Y2;
		public int Nx, Ny;
		public string Owner;
	}

	public static readonly Def[] Districts =
	{
		new Def { Id = FirstDistrict,     Name = "Кайо: Аэродром и бункер",    X1 = 3800f, Y1 = -4850f, X2 = 4800f, Y2 = -4150f, Nx = 2, Ny = 2, Owner = SmugglersId },
		new Def { Id = FirstDistrict + 1, Name = "Кайо: Северный док",         X1 = 4800f, Y1 = -4850f, X2 = 5750f, Y2 = -4150f, Nx = 2, Ny = 2, Owner = PortId },
		new Def { Id = FirstDistrict + 2, Name = "Кайо: Западный берег",       X1 = 3800f, Y1 = -5400f, X2 = 4700f, Y2 = -4850f, Nx = 2, Ny = 2, Owner = SmugglersId },
		new Def { Id = FirstDistrict + 3, Name = "Кайо: Пляж и клуб",          X1 = 4700f, Y1 = -5100f, X2 = 5300f, Y2 = -4850f, Nx = 2, Ny = 1, Owner = PortId },
		new Def { Id = FirstDistrict + 4, Name = "Кайо: Главный док",          X1 = 4700f, Y1 = -5400f, X2 = 5300f, Y2 = -5100f, Nx = 2, Ny = 1, Owner = CartelId },
		new Def { Id = FirstDistrict + 5, Name = "Кайо: Казармы и склады",     X1 = 5300f, Y1 = -5400f, X2 = 5750f, Y2 = -4850f, Nx = 1, Ny = 2, Owner = CartelId },
		new Def { Id = FirstDistrict + 6, Name = "Кайо: Плантация",            X1 = 5100f, Y1 = -6100f, X2 = 5750f, Y2 = -5400f, Nx = 2, Ny = 2, Owner = SmugglersId },
		new Def { Id = FirstDistrict + 7, Name = "Кайо: Усадьба Эль Рубио",    X1 = 3800f, Y1 = -6100f, X2 = 5100f, Y2 = -5400f, Nx = 3, Ny = 2, Owner = CartelId },
	};

	private const int MansionDistrict = FirstDistrict + 7;
	private const int StartResources = 70;

	private static int nextTick;

	public static bool IsIslandGang(string id) => id == CartelId || id == SmugglersId || id == PortId;

	public static bool IsIslandDistrict(int d) => d >= FirstDistrict && d < FirstDistrict + 100;

	public static Gang CartelDefault() => new Gang
	{
		Id = CartelId,
		Name = "Картель Эль Рубио",
		Color = 11546730,
		Vehicles = { "mesa3", "winky", "kamacho" },
		Skins = { "g_m_m_cartelguards_01", "g_m_m_cartelguards_02" }
	};

	public static Gang SmugglersDefault() => new Gang
	{
		Id = SmugglersId,
		Name = "Контрабандисты Кайо",
		Color = 13218904,
		Vehicles = { "sandking", "bodhi2", "kamacho" },
		Skins = { "g_m_y_pologoon_01", "g_m_y_pologoon_02" }
	};

	public static Gang PortDefault() => new Gang
	{
		Id = PortId,
		Name = "Портовая братва Кайо",
		Color = 2142890,
		Vehicles = { "bifta", "blazer", "manchez" },
		Skins = { "a_m_y_beach_01", "a_m_m_beach_01", "s_m_y_dockwork_01" }
	};

	internal static List<Zone> MakeZones(Settings settings)
	{
		var list = new List<Zone>();
		int zid = FirstZone;
		foreach (Def d in Districts)
		{
			float w = (d.X2 - d.X1) / d.Nx, h = (d.Y2 - d.Y1) / d.Ny;
			for (int i = 0; i < d.Nx; i++)
			for (int j = 0; j < d.Ny; j++)
			{
				list.Add(new Zone
				{
					Id = zid++,
					X1 = i == 0 ? d.X1 : d.X1 + w * i,
					Y1 = j == 0 ? d.Y1 : d.Y1 + h * j,
					X2 = i == d.Nx - 1 ? d.X2 : d.X1 + w * (i + 1),
					Y2 = j == d.Ny - 1 ? d.Y2 : d.Y1 + h * (j + 1),
					Gang = settings.Find(d.Owner) != null ? d.Owner : "",
					World = false,
					District = d.Id,
					Code = d.Name
				});
			}
		}
		return list;
	}

	private static GangWar Gw
	{
		get { try { GangWar g = GangWar.Current; return g != null && g.S != null && g.Map.Loaded ? g : null; } catch { return null; } }
	}

	public static bool OwnedByPlayer(Vector3 p)
	{
		GangWar g = Gw;
		if (g == null || !g.S.GangWarEnabled || string.IsNullOrEmpty(g.S.MyGangId)) return false;
		Zone z = g.Map.ZoneAt(p, g.S);
		return z != null && IsIslandDistrict(z.District) && z.Gang == g.S.MyGangId;
	}

	public static string OwnerAt(Vector3 p)
	{
		GangWar g = Gw;
		if (g == null) return null;
		Zone z = g.Map.ZoneAt(p, g.S);
		return z != null && IsIslandDistrict(z.District) && z.Gang != "" ? z.Gang : null;
	}

	public static string OwnerName(Vector3 p)
	{
		GangWar g = Gw;
		string id = OwnerAt(p);
		if (g == null || id == null) return null;
		Gang gg = g.S.Find(id);
		return gg == null ? null : gg.Name;
	}

	public static void Tick(GangWar gw)
	{
		if (gw == null || gw.S == null || !gw.Map.Loaded || !gw.S.GangWarEnabled) return;
		int now = Game.GameTime;
		if (now < nextTick) return;
		nextTick = now + 5000;
		try { Rivalries(gw); MansionRule(gw); }
		catch (Exception ex) { GssiLog.Write("island gangs: ошибка " + ex.Message); nextTick = now + 30000; }
	}

	private static void Rivalries(GangWar gw)
	{
		PlayerState st = GssiLedger.State;
		if (st == null || st.Data.ContainsKey("island.gangs.rivals")) return;
		string[] ids = { CartelId, SmugglersId, PortId };
		foreach (string a in ids)
			foreach (string b in ids)
				if (a != b && gw.S.Find(a) != null && gw.S.Find(b) != null) gw.Politics.AddOpinion(a, b, "Спор за остров", -30f, 0f);
		st.Data["island.gangs.rivals"] = "1";
		GssiLog.Write("island gangs: острoвные банды — взаимная неприязнь (войны за остров)");
	}

	private static void MansionRule(GangWar gw)
	{
		PlayerState st = GssiLedger.State;
		if (st == null || !IslandMansion.Owned) return;
		if (st.Data.ContainsKey("island.gangs.mansion") && st.Data["island.gangs.mansion"] == "1") return;
		if (gw.Map.DistrictZones(MansionDistrict).Count == 0) return;
		string mine = gw.S.MyGangId;
		bool hasGang = !string.IsNullOrEmpty(mine) && gw.S.Find(mine) != null;
		string owner = gw.Map.DistrictOwner(MansionDistrict);
		string to = hasGang ? mine : "";
		if (owner != to)
		{
			if (gw.Wars.WarIn(MansionDistrict) != null) gw.Wars.Cancel(MansionDistrict);
			gw.Ai.ReleaseDistrict(MansionDistrict);
			gw.Map.SetDistrictOwner(MansionDistrict, to);
			if (hasGang) gw.Map.AdjustResources(MansionDistrict, 50 - gw.Map.Resources(MansionDistrict));
			gw.OnTerritoryChanged();
			GssiLog.Write("island gangs: усадьба куплена — район " + (hasGang ? "за бандой владельца " + mine : "стал ничьим (банды нет)"));
			if (hasGang) Toast.Show("Кайо-Перико", "Усадьба — ваш район", Col.Rgb(gw.S.Find(mine).Color), "Особняк куплен: район «Усадьба Эль Рубио» теперь за вашей бандой.");
		}
		if (hasGang || owner == "") { st.Data["island.gangs.mansion"] = hasGang ? "1" : "0"; }
		if (hasGang) { try { GssiLifeScript.Instance?.SaveNow(); } catch { } }
	}
}

public partial class Territory
{

	internal void EnsureIsland(Settings settings)
	{
		List<Zone> have = zones.Where(z => IslandGangs.IsIslandDistrict(z.District)).ToList();
		int expect = IslandGangs.Districts.Sum(d => d.Nx * d.Ny);
		if (have.Count > 0)
		{
			bool same = have.Count == expect && IslandGangs.Districts.All(d => have.Any(z => z.District == d.Id && z.Code == d.Name));
			if (same) return;

			var oldIds = have.Select(z => z.District).Distinct().ToList();
			zones.RemoveAll(z => IslandGangs.IsIslandDistrict(z.District));
			Wars.RemoveAll(w => IslandGangs.IsIslandDistrict(w.District));
			foreach (int id in oldIds) { resources.Remove(id); buildings.Remove(id); stashRes.Remove(id); stashMoney.Remove(id); stashCarry.Remove(id); }
			GssiLog.Write("island gangs: нарезка острова обновлена (было районов " + oldIds.Count + ")");
		}
		zones.AddRange(IslandGangs.MakeZones(settings));
		IndexDistricts();
		foreach (IslandGangs.Def d in IslandGangs.Districts) resources[d.Id] = DistrictOwner(d.Id) == "" ? 0 : 70;
		Revision++;
		GssiLog.Write("island gangs: вписано " + IslandGangs.Districts.Length + " районов острова (" + string.Join(", ", IslandGangs.Districts.Select(d => d.Id + "=" + (DistrictOwner(d.Id) == "" ? "-" : DistrictOwner(d.Id)))) + ")");
		Save();
	}

	internal int GrantIsland(string gangId)
	{
		int n = 0;
		foreach (IslandGangs.Def d in IslandGangs.Districts)
		{
			if (d.Owner != gangId || DistrictZones(d.Id).Count == 0 || DistrictOwner(d.Id) != "") continue;
			SetOwnerNoSave(d.Id, gangId, 60);
			n++;
		}
		if (n > 0) { Save(); GssiLog.Write("island gangs: банде острова возвращено районов: " + n); }
		return n;
	}

	internal int IslandNeutral(Random rnd)
	{
		List<int> list = districts.Where(kv => IslandGangs.IsIslandDistrict(kv.Key) && kv.Value[0].Gang == "").Select(kv => kv.Key).ToList();
		return list.Count == 0 ? 0 : list[rnd.Next(list.Count)];
	}

	public static bool SameRegion(int a, int b) => IslandGangs.IsIslandDistrict(a) == IslandGangs.IsIslandDistrict(b);
}
