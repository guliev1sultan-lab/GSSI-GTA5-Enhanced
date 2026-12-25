using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class WarehouseHeat
{
	internal sealed class Site
	{
		public string Kind;
		public string Owner;
		public int Loc;
		public string Name;
		public Vector3 Entrance;
		public BusinessState B;
		public string Word;
	}

	internal const bool GuardsEnabled = false;
	internal const int GuardHire = 50000;
	internal const int GuardUpkeep = 5000;
	internal const string GuardKey = "cargo.guard.";

	private readonly Random rnd = new Random();
	private int nextAt;
	private Site raid;
	private int raidEnd;
	private bool arrived;
	private int arrivedAt;
	private bool guardRolled;
	private Blip area;

	private static string K(string kind, string what, int loc) => kind + "." + what + "." + loc;

	internal static List<Site> Sites(PlayerState s)
	{
		var list = new List<Site>();
		foreach (BusinessState b in s.Businesses.Values)
		{
			if (!b.Owned || b.Location < 0) continue;
			if (b.Category == "cargo_wh" && b.Location < CargoWorld.Entrances.Length)
				list.Add(new Site { Kind = "cargo", Owner = "ceo_office", Loc = b.Location, Name = CargoCore.Names[b.Location], Entrance = CargoWorld.Entrances[b.Location], B = b, Word = "склада" });
			else if (b.Category == "hangar" && b.Location < HangarCatalog.Sites.Length)
				list.Add(new Site { Kind = "hangar", Owner = "hangar", Loc = b.Location, Name = HangarCatalog.Sites[b.Location].Name, Entrance = HangarCatalog.Sites[b.Location].Entrance, B = b, Word = "ангара" });
			else if (b.Category == "acid_lab" && GangLink.PositionOf("acid_lab", b.Location, out Vector3 ap))
				list.Add(new Site { Kind = "acid", Owner = "acid_lab", Loc = b.Location, Name = "Кислотная лаборатория", Entrance = ap, B = b, Word = "лаборатории" });
		}
		return list;
	}

	internal static int Heat(PlayerState s, int loc) => Get(s, K("cargo", "heat", loc), 0);
	internal static int Heat(PlayerState s, string kind, int loc) => Get(s, K(kind, "heat", loc), 0);
	internal static bool Guarded(PlayerState s, int loc) => GuardsEnabled && s.Data.ContainsKey(K("cargo", "guard", loc));
	internal static bool Guarded(PlayerState s, string kind, int loc) => GuardsEnabled && s.Data.ContainsKey(K(kind, "guard", loc));
	internal static float Market(PlayerState s) => Market(s, "cargo", "ceo_office");

	internal static float Market(PlayerState s, string kind, string owner)
	{
		if (!OwnerPicks.Mech(owner, "buyers")) return 1f;
		long now = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMinute;
		long at = s.Data.TryGetValue(kind + ".market.at", out string a) && long.TryParse(a, out long x) ? x : 0;
		int pct = s.Data.TryGetValue(kind + ".market", out string m) && int.TryParse(m, out int y) ? y : 100;
		if (now - at >= 48)
		{
			pct = new Random().Next(85, 126);
			s.Data[kind + ".market"] = pct.ToString(CultureInfo.InvariantCulture);
			s.Data[kind + ".market.at"] = now.ToString(CultureInfo.InvariantCulture);
		}
		return pct / 100f;
	}

	internal static string ToggleGuard(PlayerState s, string kind, string owner, int loc, string name)
	{
		string key = K(kind, "guard", loc);
		if (!GuardsEnabled) return "Охрана складов убрана";
		if (s.Data.ContainsKey(key))
		{
			s.Data.Remove(key);
			return "Охрана уволена: " + name;
		}
		if (!BusinessBank.Need(owner, GuardHire)) return "Не хватает денег: нужно $" + GuardHire.ToString("N0");
		s.Bank = Game.Player.Money;
		s.Data[key] = "1";
		GssiLedger.Expense(owner, GuardHire, "Охрана: " + name);
		return "Охрана нанята: " + name;
	}

	internal void Tick(PlayerState state, Action save)
	{
		if (state == null || Game.GameTime < nextAt) return;
		nextAt = Game.GameTime + 1000;
		List<Site> sites = Sites(state).Where(x => OwnerPicks.Mech(x.Owner, "heat")).ToList();
		bool dirty = false;
		int tick = Get(state, "cargo.heattick", 0) + 1;
		state.Data["cargo.heattick"] = tick.ToString(CultureInfo.InvariantCulture);
		foreach (Site st in sites)
		{

			string hk = K(st.Kind, "heat", st.Loc), sk = K(st.Kind, "seen", st.Loc);
			int seen = Get(state, sk, st.B.Stock);
			if (!GuardsEnabled && state.Data.Remove(K(st.Kind, "guard", st.Loc))) dirty = true;
			bool guarded = Guarded(state, st.Kind, st.Loc);
			if (st.B.Stock > seen) { Add(state, hk, (st.B.Stock - seen) * (guarded ? 1 : 2)); dirty = true; }
			if (st.B.Stock != seen) { state.Data[sk] = st.B.Stock.ToString(CultureInfo.InvariantCulture); dirty = true; }
			if (tick % 120 == 0 && Get(state, hk, 0) > 0) { Add(state, hk, -1); dirty = true; }

			if (guarded && tick % 2880 == 0)
			{
				if (BusinessBank.Need(st.Owner, GuardUpkeep))
				{
					state.Bank = Game.Player.Money;
					GssiLedger.Expense(st.Owner, GuardUpkeep, "Охрана: " + st.Name);
				}
				else
				{
					state.Data.Remove(K(st.Kind, "guard", st.Loc));
					GssiNotify.Job("Охрана · " + st.Name, "ушла — нечем платить");
				}
				dirty = true;
			}
		}
		if (raid != null)
		{
			RaidTick(state, save);
		}
		else if (tick % 180 == 0)
		{
			Site hot = sites.Where(x => x.B.Stock > 0 && Heat(state, x.Kind, x.Loc) >= 60).OrderByDescending(x => Heat(state, x.Kind, x.Loc)).FirstOrDefault();
			if (hot != null && rnd.Next(100) < 35 * (100 - Reputation.RaidSlowPct()) / 100) StartRaid(hot);
		}
		if (dirty) { try { save(); } catch { } }
	}

	private void StartRaid(Site st)
	{
		raid = st;
		raidEnd = Game.GameTime + 240000;
		arrived = false;
		guardRolled = false;
		Vector3 off = new Vector3((float)(rnd.NextDouble() * 300 - 150), (float)(rnd.NextDouble() * 300 - 150), 0f);
		area = BlipReg.Make(st.Entrance + off, 320f);
		area.Color = BlipColor.Blue;
		area.Alpha = 90;
		area.IsFlashing = true;
		area.Name = "Облава";
		string what = st.Kind == "hangar" ? "ваш ангар" : (st.Kind == "acid" ? "вашу кислотную лабораторию" : "один из ваших складов");
		Notification.PostTicker("~b~Осведомитель:~s~ полиция готовит облаву на " + what + "! Точное место неизвестно — район отмечен на карте. У вас 4 минуты.", isImportant: true);
		GssiLog.Write("raid: " + st.Kind + " " + st.Name);
	}

	private void RaidTick(PlayerState state, Action save)
	{
		Site st = raid;
		if (!st.B.Owned) { EndRaid(); return; }
		string hk = K(st.Kind, "heat", st.Loc);
		Ped me = Game.Player.Character;
		if (!arrived && me.Position.DistanceTo(st.Entrance) < 45f)
		{
			arrived = true;
			arrivedAt = Game.GameTime;
			Game.Player.WantedLevel = Math.Max(Game.Player.WantedLevel, 2);
			Notification.PostTicker("~b~Облава:~s~ вы на месте — полиция уже здесь. Уйдите от розыска, чтобы спасти товар.", isImportant: true);
		}
		if (arrived && Game.Player.WantedLevel == 0 && Game.GameTime - arrivedAt > 5000)
		{
			Add(state, hk, -50);
			try { save(); } catch { }
			Notification.PostTicker("~g~Облава сорвана:~s~ товар " + st.Word + " " + st.Name + " цел.", isImportant: true);
			GssiLog.Write("raid: saved");
			EndRaid();
			return;
		}
		if (!arrived && Guarded(state, st.Kind, st.Loc) && Game.GameTime > raidEnd - 120000 && !guardRolled)
		{
			guardRolled = true;
			if (rnd.Next(100) < 65)
			{
				Add(state, hk, -40);
				try { save(); } catch { }
				GssiNotify.Job("Охрана · " + st.Name, "вывезла товар, облава ни с чем");
				GssiLog.Write("raid: guards saved");
				EndRaid();
				return;
			}
		}
		if (Game.GameTime > raidEnd + (arrived ? 120000 : 0))
		{
			float share = rnd.Next(30, 61) / 100f;
			int lost = 0;
			try
			{
				if (st.Kind == "hangar") lost = HangarCore.RemoveShare(state, st.B, share);
				else if (st.Kind == "acid")
				{
					lost = Math.Max(1, (int)(st.B.Stock * share));
					st.B.Stock = Math.Max(0, st.B.Stock - lost);
				}
				else
				{
					int lose = Math.Max(1, (int)(st.B.Stock * share));
					lost = -CargoCore.CommitStockChange(st.B, -lose, save);
				}
			}
			catch { }
			state.Data[K(st.Kind, "seen", st.Loc)] = st.B.Stock.ToString(CultureInfo.InvariantCulture);
			state.Data[hk] = "20";
			try { save(); } catch { }
			Notification.PostTicker("~r~Облава:~s~ полиция изъяла " + lost + " ед. товара — " + st.Name + ".", isImportant: true);
			GssiLog.Write("raid: lost " + lost);
			EndRaid();
		}
	}

	private void EndRaid()
	{
		if (area != null && area.Exists()) area.Delete();
		area = null;
		raid = null;
	}

	internal void Cleanup() => EndRaid();

	private static int Get(PlayerState s, string key, int def)
	{
		return s.Data.TryGetValue(key, out string v) && int.TryParse(v, out int n) ? n : def;
	}

	private static void Add(PlayerState s, string key, int delta)
	{
		s.Data[key] = Math.Max(0, Math.Min(100, Get(s, key, 0) + delta)).ToString(CultureInfo.InvariantCulture);
	}
}
