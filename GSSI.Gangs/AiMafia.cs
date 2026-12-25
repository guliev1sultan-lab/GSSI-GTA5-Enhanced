using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GssiLife;
using GTA;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public static class AiMafia
{
	public const int MinDistricts = 10;
	public const int KeepDistricts = 7;
	public const int MinAvgResources = 35;
	public const float HoldSeconds = 1200f;
	public const float FallSeconds = 900f;
	public const int SmallMax = 5;

	private static readonly Random rnd = new Random();
	private static int nextTick;
	private static readonly Dictionary<string, float> nextOffer = new Dictionary<string, float>();
	private static float nextSmall, nextSqueeze;

	public static bool Is(string gangId)
	{
		try
		{
			GangWar gw = GangWar.Current;
			if (gw == null || gw.S == null || string.IsNullOrEmpty(gangId)) return false;
			Gang g = gw.S.Find(gangId);
			return g != null && g.Mafia;
		}
		catch { return false; }
	}

	public static bool IsSmall(string gangId)
	{
		try
		{
			GangWar gw = GangWar.Current;
			if (gw == null || gw.S == null || !gw.Map.Loaded || string.IsNullOrEmpty(gangId)) return false;
			if (Is(gangId)) return false;
			int n = gw.Map.DistrictsOf(gangId, gw.S).Count;
			return n > 0 && n <= SmallMax;
		}
		catch { return false; }
	}

	public static float WarMul(string a, string d)
	{
		try
		{
			GangWar gw = GangWar.Current;
			if (gw == null || gw.S == null) return 1f;
			string mine = gw.S.MyGangId ?? "";
			Gang ga = gw.S.Find(a), gd = gw.S.Find(d);
			if (ga == null || gd == null) return 1f;
			float m = 1f;
			if (ga.Mafia && gd.Mafia) m *= 1.5f;
			else if (!ga.Mafia && gd.Mafia) m *= IsSmall(a) ? 0.2f : 0.5f;
			if (ga.Mafia && d == mine && mine != "" && Reputation.IsMafiaMine()) m *= 1.3f;
			if (mine != "" && d != mine && a != mine && Reputation.IsMafiaOrDon() && PaysTo(gw, d, mine)) m *= 0.4f;
			return m;
		}
		catch { return 1f; }
	}

	private static bool PaysTo(GangWar gw, string d, string bossId)
	{
		return gw.Politics.D.Pacts.Any(p => p.Kind == "tribute" && p.A == d && p.B == bossId);
	}

	public static void Tick(GangWar gw)
	{
		if (gw == null || gw.S == null || !gw.Map.Loaded || !gw.S.GangWarEnabled) return;
		int now = Game.GameTime;
		if (now < nextTick) return;
		nextTick = now + 4000;
		try
		{
			Check(gw);
			Offers(gw);
		}
		catch (Exception ex) { GssiLog.Write("ai mafia: ошибка " + ex.Message); nextTick = now + 30000; }
	}

	private static void Check(GangWar gw)
	{
		Settings S = gw.S;
		string mine = S.MyGangId ?? "";
		float t = S.PlayTime;
		foreach (Gang g in S.Gangs.ToList())
		{
			if (g.Id == mine || g.Eliminated)
			{
				if (g.Mafia) Revert(gw, g, g.Id == mine ? "стала бандой владельца" : "банда уничтожена");
				continue;
			}
			int n = gw.Map.DistrictsOf(g.Id, S).Count;
			if (!g.Mafia)
			{
				bool ok = n >= MinDistricts && gw.Map.TotalResources(g.Id, S) >= n * MinAvgResources && !IslandGangs.IsIslandGang(g.Id);
				if (!ok)
				{
					if (g.MafiaSince != 0f) { g.MafiaSince = 0f; gw.MarkDirty(); }
					continue;
				}
				if (g.MafiaSince <= 0f || t < g.MafiaSince)
				{
					g.MafiaSince = t;
					gw.MarkDirty();
					GssiLog.Write("ai mafia: " + g.Id + " — кандидат (" + n + " районов), ждём " + (int)(HoldSeconds / 60f) + " мин");
				}
				else if (t - g.MafiaSince >= HoldSeconds) Become(gw, g, n);
			}
			else
			{
				if (n < KeepDistricts)
				{
					if (g.MafiaLow <= 0f || t < g.MafiaLow) { g.MafiaLow = t; gw.MarkDirty(); }
					else if (t - g.MafiaLow >= FallSeconds) Fall(gw, g, n);
				}
				else if (g.MafiaLow != 0f) { g.MafiaLow = 0f; gw.MarkDirty(); }
			}
		}
	}

	private static int Dark(int color)
	{
		int r = (int)(((color >> 16) & 0xFF) * 0.55f), gg = (int)(((color >> 8) & 0xFF) * 0.55f), b = (int)((color & 0xFF) * 0.55f);
		return (r << 16) | (gg << 8) | b;
	}

	private static void Become(GangWar gw, Gang g, int districts)
	{
		g.MafiaOrig = string.Join("\u0001", new[] { g.Name ?? "", g.Color.ToString(CultureInfo.InvariantCulture), string.Join(",", g.Skins), string.Join(",", g.Vehicles) });
		g.Mafia = true;
		g.MafiaSince = 0f;
		g.MafiaLow = 0f;
		string baseName = g.Name ?? g.Id;
		if (!baseName.StartsWith("Семья")) g.Name = "Семья " + baseName;
		g.Color = Dark(g.Color);
		g.Skins = Reputation.MafiaSkins.ToList();
		g.Vehicles = Reputation.MafiaCars.ToList();
		Leader l = gw.Politics.LeaderOf(g.Id);
		if (l != null) l.Model = "g_m_m_armboss_01";
		gw.MarkDirty();
		int squeezed = Squeeze(gw, g, 3);
		string don = l != null ? l.Name : "главарь";
		gw.Politics.Chronicle("Банда выросла в мафию: " + g.Name + " — Дон " + don + ", " + districts + " районов" + (squeezed > 0 ? ", мелкие банды платят дань" : ""), g.Color);
		if (!string.IsNullOrEmpty(gw.S.MyGangId))
			Toast.Show("Новая мафия", g.Name, Col.Rgb(g.Color), "Банда с " + districts + " районами выросла в Семью. Мелкие банды её боятся.");
		GssiLog.Write("ai mafia: " + g.Id + " стала мафией (" + districts + " районов, дань мелких банд: " + squeezed + ")");
		gw.OnTerritoryChanged();
	}

	private static void Fall(GangWar gw, Gang g, int districts)
	{
		Revert(gw, g, "потеряла силу: районов " + districts);
		gw.Politics.Chronicle("Семья пала: " + g.Name + " снова обычная банда", g.Color);
		if (!string.IsNullOrEmpty(gw.S.MyGangId)) Toast.Show("Семья пала", g.Name, Col.Rgb(g.Color), "Осталось " + districts + " районов — мафии больше нет.");
	}

	private static void Revert(GangWar gw, Gang g, string why)
	{
		if (!string.IsNullOrEmpty(g.MafiaOrig))
		{
			string[] a = g.MafiaOrig.Split('\u0001');
			if (a.Length == 4)
			{
				g.Name = a[0];
				if (int.TryParse(a[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int c)) g.Color = c;
				List<string> skins = a[2].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
				List<string> cars = a[3].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
				if (skins.Count > 0) g.Skins = skins;
				g.Vehicles = cars;
			}
		}
		g.Mafia = false;
		g.MafiaOrig = null;
		g.MafiaSince = 0f;
		g.MafiaLow = 0f;
		Leader l = gw.Politics.LeaderOf(g.Id);
		if (l != null) l.Model = Traits.LeaderModel(g, rnd);
		gw.MarkDirty();
		GssiLog.Write("ai mafia: " + g.Id + " больше не мафия (" + why + ")");
		gw.OnTerritoryChanged();
	}

	private static int Squeeze(GangWar gw, Gang m, int max)
	{
		Politics pol = gw.Politics;
		string mine = gw.S.MyGangId ?? "";
		int n = 0;
		foreach (Gang s in gw.S.Gangs.Where(x => x.Id != m.Id && x.Id != mine && !x.Eliminated && !x.Mafia).OrderBy(x => rnd.Next()).ToList())
		{
			if (n >= max) break;
			if (!IsSmall(s.Id) || !pol.Borders(m.Id, s.Id)) continue;
			if (pol.AtPeace(m.Id, s.Id) || pol.AtPeace(s.Id, m.Id) || pol.PactOf(m.Id, s.Id, "vendetta") != null) continue;
			if (rnd.Next(100) >= 65) continue;
			pol.AddPact("tribute", s.Id, m.Id, 0f, Math.Max(2, gw.S.TributeAmount));
			pol.Chronicle(s.Name + " платит дань Семье «" + m.Name + "»", m.Color);
			GssiLog.Write("ai mafia: " + s.Id + " платит дань " + m.Id);
			n++;
		}
		return n;
	}

	private static bool PlayerHasGang(GangWar gw) => !string.IsNullOrEmpty(gw.S.MyGangId) && gw.S.Find(gw.S.MyGangId) != null;

	private static void Offers(GangWar gw)
	{
		Settings S = gw.S;
		float t = S.PlayTime;
		string mine = S.MyGangId ?? "";
		Politics pol = gw.Politics;

		if (nextSqueeze <= 0f || t < nextSqueeze - 3600f) nextSqueeze = t + 900f;
		if (t >= nextSqueeze)
		{
			nextSqueeze = t + 1500f;
			List<Gang> mafias = S.Gangs.Where(x => x.Mafia && x.Id != mine && !x.Eliminated).ToList();
			if (mafias.Count > 0) Squeeze(gw, mafias[rnd.Next(mafias.Count)], 1);
		}
		if (!PlayerHasGang(gw) || pol.D.Pending.Count >= 3) return;
		Gang me = S.Find(mine);
		foreach (Gang m in S.Gangs.Where(x => x.Mafia && x.Id != mine && !x.Eliminated).ToList())
		{
			if (!nextOffer.TryGetValue(m.Id, out float at) || t < at - 7200f)
			{
				nextOffer[m.Id] = t + 600f + rnd.Next(600);
				continue;
			}
			if (t < at) continue;
			nextOffer[m.Id] = t + 1500f + rnd.Next(1200);
			if (gw.Map.DistrictsOf(m.Id, S).Count == 0) continue;
			bool peace = pol.AtPeace(mine, m.Id) || pol.AtPeace(m.Id, mine);
			bool borders = pol.Borders(m.Id, mine);
			bool stronger = gw.Map.TotalResources(m.Id, S) > gw.Map.TotalResources(mine, S) * 1.2f;
			var ids = new List<string>();
			if (peace) { if (Reputation.IsMafiaOrDon() && pol.PactOf(mine, m.Id, "alliance") == null) ids.Add("aimafia_alliance"); }
			else if (stronger && borders) { ids.Add(rnd.Next(100) < 55 ? "aimafia_threat" : "aimafia_truce"); ids.Add("aimafia_truce"); }
			else { ids.Add("aimafia_truce"); if (borders) ids.Add("aimafia_split"); if (Reputation.IsMafiaOrDon()) ids.Add("aimafia_alliance"); }
			foreach (string id in ids.Distinct())
			{
				if (pol.FireEventFor(id, m.Id)) { GssiLog.Write("ai mafia: " + m.Id + " выходит на связь (" + id + ")"); break; }
			}
			if (pol.D.Pending.Count >= 3) return;
		}
		if (Reputation.IsMafiaOrDon())
		{
			if (nextSmall <= 0f || t < nextSmall - 7200f) nextSmall = t + 600f + rnd.Next(300);
			if (t >= nextSmall)
			{
				nextSmall = t + 1200f + rnd.Next(900);
				var smalls = S.Gangs.Where(x => x.Id != mine && !x.Eliminated && IsSmall(x.Id)).OrderBy(x => rnd.Next()).ToList();
				string[] kinds = { "small_protect", "small_ally", "small_work", "small_tribute" };
				foreach (Gang s in smalls.Take(3))
				{
					bool fired = false;
					foreach (string id in kinds.OrderBy(x => rnd.Next()))
						if (pol.FireEventFor(id, s.Id)) { fired = true; GssiLog.Write("ai mafia: мелкая банда " + s.Id + " выходит на Дона (" + id + ")"); break; }
					if (fired) break;
				}
			}
		}
	}
}
