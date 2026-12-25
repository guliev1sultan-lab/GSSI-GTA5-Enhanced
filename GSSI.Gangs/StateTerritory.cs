using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GssiLife;
using GTA;
using GTA.Native;
using GSSI.Core;
using GSSI.Ui;

namespace GSSI.Gangs;

public static class StateTerritory
{
	public static bool Enabled = false;

	public const int MaxLevel = 4;

	public const long BribePrice = 1000000L;

	private const int MaxAlive = 16;

	private const float StartDelay = 8f;

	private const float ForkSeconds = 30f;

	private const float AloneSeconds = 25f;

	private const float TruceMinutes = 10f;

	private const float DefeatMinutes = 15f;

	public static readonly string[] LevelNames = { "", "Полиция LSPD", "Спецназ NOOSE", "FIB", "Армия" };

	private static readonly Gang[] Forces =
	{
		null,
		new Gang { Id = "state1", Name = "Полиция LSPD", Color = 0x2F5FD0, Skins = new List<string> { "s_m_y_cop_01", "s_m_y_sheriff_01", "s_f_y_cop_01" }, Vehicles = new List<string> { "police", "police2", "police3" } },
		new Gang { Id = "state2", Name = "Спецназ NOOSE", Color = 0x404850, Skins = new List<string> { "s_m_y_swat_01" }, Vehicles = new List<string> { "riot", "fbi2", "police4" } },
		new Gang { Id = "state3", Name = "FIB", Color = 0x1A2A50, Skins = new List<string> { "s_m_m_fibsec_01", "s_m_m_ciasec_01" }, Vehicles = new List<string> { "fbi", "fbi2" } },
		new Gang { Id = "state4", Name = "Армия", Color = 0x4B5320, Skins = new List<string> { "s_m_y_marine_01", "s_m_y_marine_03", "s_m_m_marine_01" }, Vehicles = new List<string> { "crusader", "mesa3" } }
	};

	private class War
	{
		public int District;
		public string GangId;
		public int Level = 1;
		public int Threshold;
		public int DeadCounted;
		public float StartAt;
		public readonly List<Squad> Waves = new List<Squad>();
		public bool Fork;
		public float ForkUntil;
		public int Row;
		public float AwaySince = -1f;
		public float AloneSince = -1f;
		public int Blip;
	}

	private class Siege
	{
		public int District;
		public string Gang;
		public int Level = 1;
		public float NextRound;
	}

	private static readonly Random rnd = new Random();

	private static War war;

	private static readonly List<Siege> sieges = new List<Siege>();

	private static readonly List<int> blips = new List<int>();

	private static string blipSig;

	private static float nextBlipCheck, nextSiegeCheck, nextWantedClear;

	private static int hintedDistrict = -1;

	private static float nextCompanions;

	private static int companions;

	private static int cdHintDistrict = -1;

	public static string Objective { get; private set; }

	public static string Note { get; private set; }

	public static bool IsState(string id) => id != null && id.Length == 6 && id.StartsWith("state", StringComparison.Ordinal);

	public static Gang GangFor(string id)
	{
		for (int i = 1; i <= MaxLevel; i++) if (Forces[i].Id == id) return Forces[i];
		return null;
	}

	public static void Arm(Ped ped, string id, Random r)
	{
		int lvl = id[5] - '0';
		bool mafia = MafiaMine();
		switch (lvl)
		{
			case 1:
				ped.Weapons.Give(r.Next(3) == 0 ? WeaponHash.PumpShotgun : WeaponHash.CombatPistol, 250, equipNow: true, isAmmoLoaded: true);
				ped.Armor = 25;
				ped.Accuracy = r.Next(20, 35);
				break;
			case 2:
				ped.Weapons.Give(r.Next(2) == 0 ? WeaponHash.CarbineRifle : WeaponHash.SMG, 400, equipNow: true, isAmmoLoaded: true);
				ped.Armor = 100;
				ped.Accuracy = r.Next(30, 45);
				break;
			case 3:
				ped.Weapons.Give(r.Next(2) == 0 ? WeaponHash.SpecialCarbine : WeaponHash.CarbineRifle, 400, equipNow: true, isAmmoLoaded: true);
				ped.Armor = 100;
				ped.Accuracy = r.Next(35, 55);
				break;
			default:
				ped.Weapons.Give(r.Next(4) == 0 ? WeaponHash.CombatMG : WeaponHash.CarbineRifle, 500, equipNow: true, isAmmoLoaded: true);
				ped.Armor = 100;
				ped.Accuracy = r.Next(40, 60);
				break;
		}
		ped.Weapons.Give(WeaponHash.Pistol, 100, equipNow: false, isAmmoLoaded: false);
		if (mafia) ped.Accuracy = Math.Max(10, ped.Accuracy - 10);
	}

	public static void Tick(GangWar gw, Ped player, Zone zone)
	{
		Objective = null;
		Note = null;
		if (!Enabled || gw == null || !gw.Map.Loaded) return;
		try
		{
			string mine = gw.S.MyGangId;
			bool hasGang = !string.IsNullOrEmpty(mine) && gw.S.Find(mine) != null;
			Blips(gw, hasGang);
			Sieges(gw, hasGang);
			if (!hasGang || player == null || !player.Exists())
			{
				if (war != null) EndWar(gw, "нет банды");
				return;
			}
			float t = GSSI.Ui.Ui.Time;
			if (t >= nextCompanions)
			{
				nextCompanions = t + 0.5f;
				companions = gw.Ai.CompanionsNear(player);
				if (war == null) { Watch(gw, player, zone); return; }
			}
			if (war != null)
				TickWar(gw, player, zone);
		}
		catch (Exception ex)
		{
			GssiLog.Write("state: tick " + ex.Message);
		}
	}

	public static void Off(GangWar gw)
	{
		if (war != null) EndWar(gw, "война банд выключена");
		HideBlips();
	}

	public static void Shutdown(GangWar gw)
	{
		try
		{
			if (war != null) EndWar(gw, "выход");
			HideBlips();
			sieges.Clear();
		}
		catch { }
	}

	private static bool Neutral(GangWar gw, int d) => gw.Map.DistrictOwner(d) == "" && gw.Map.DistrictActive(d, gw.S) && !gw.Feds.IsFed(d);

	private static void Watch(GangWar gw, Ped player, Zone zone)
	{
		if (player.IsDead || zone == null || !Neutral(gw, zone.District))
		{
			hintedDistrict = -1;
			cdHintDistrict = -1;
			return;
		}
		int d = zone.District;
		if (gw.Wars.WarIn(d) != null || gw.Possession.Active) return;
		Siege sg = sieges.FirstOrDefault(x => x.District == d);
		if (sg != null)
		{
			if (hintedDistrict != d)
			{
				hintedDistrict = d;
				Gang g = gw.S.Find(sg.Gang);
				Toast.Show("Земля государства", gw.Map.AreaName(d), new Col(150, 150, 150), "Здесь сейчас воюет с властями банда «" + (g?.Name ?? sg.Gang) + "»");
			}
			return;
		}
		float cd = CooldownLeft(gw, d);
		if (cd > 0f)
		{
			if (cdHintDistrict != d)
			{
				cdHintDistrict = d;
				Toast.Show("Перемирие с государством", gw.Map.AreaName(d), new Col(150, 150, 150), "Новый захват можно начать через " + Clock(cd));
			}
			return;
		}
		int need = Math.Max(1, gw.S.NeutralMinCompanions);
		int n = companions;
		if (n < need)
		{
			if (hintedDistrict != d)
			{
				hintedDistrict = d;
				Toast.Show("Земля государства", gw.Map.AreaName(d), new Col(150, 150, 150), "Захват = война с полицией. Приведите " + need + " бойцов банды.");
			}
			return;
		}
		StartWar(gw, d);
	}

	private static void StartWar(GangWar gw, int d)
	{
		war = new War
		{
			District = d,
			GangId = gw.S.MyGangId,
			Threshold = Threshold(gw, d, 1),
			StartAt = GSSI.Ui.Ui.Time + StartDelay
		};
		war.Blip = Skull(gw, d);
		Toast.Show("Война с государством", gw.Map.AreaName(d), new Col(150, 150, 150), "Полиция выехала. Перебейте " + war.Threshold + " сил государства.");
		Gfx.Sound("Mission_Failed", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
		GssiLog.Write("state: war start district " + d + " (" + gw.Map.AreaName(d) + ") gang " + war.GangId + " need " + war.Threshold + (MafiaMine() ? " mafia" : ""));
	}

	private static void TickWar(GangWar gw, Ped player, Zone zone)
	{
		War w = war;
		float now = GSSI.Ui.Ui.Time;
		if (gw.S.MyGangId != w.GangId) { EndWar(gw, "банда сменилась"); return; }
		if (gw.Map.DistrictOwner(w.District) != "") { EndWar(gw, "район сменил хозяина"); return; }
		if (player.IsDead) { Defeat(gw, "вы погибли"); return; }
		if (zone == null || zone.District != w.District)
		{
			if (w.AwaySince < 0f) w.AwaySince = now;
			float left = gw.S.ReturnSeconds - (now - w.AwaySince);
			if (left <= 0f) { Defeat(gw, "вы ушли из района"); return; }
			Objective = "Вернитесь в район: " + Math.Ceiling(left) + " с";
			Note = gw.Map.AreaName(w.District);
			return;
		}
		w.AwaySince = -1f;
		if (now >= nextWantedClear)
		{
			nextWantedClear = now + 0.5f;

			if (Function.Call<int>(Hash.GET_PLAYER_WANTED_LEVEL, Game.Player) > 0)
			{
				Function.Call(Hash.SET_PLAYER_WANTED_LEVEL, Game.Player, 0, false);
				Function.Call(Hash.SET_PLAYER_WANTED_LEVEL_NOW, Game.Player, false);
			}
		}
		if (w.Fork) { ForkTick(gw); return; }
		if (now < w.StartAt)
		{
			Objective = LevelNames[w.Level] + " едет: " + Math.Ceiling(w.StartAt - now) + " с";
			Note = gw.Map.AreaName(w.District);
			return;
		}
		if (companions <= 0)
		{
			if (w.AloneSince < 0f) w.AloneSince = now;
			if (now - w.AloneSince > AloneSeconds) { Defeat(gw, "ваших бойцов перебили"); return; }
		}
		else w.AloneSince = -1f;

		foreach (Squad q in w.Waves.ToList())
		{
			if (!gw.Ai.IsSquadActive(q) || q.Wiped)
			{
				w.DeadCounted += q.Members.Count(m => m.Dead);
				gw.Ai.EndSquad(q);
				w.Waves.Remove(q);
			}
		}
		int kills = Kills(w);
		int alive = w.Waves.Sum(q => q.Alive + q.ToSpawn);
		if (kills >= w.Threshold)
		{
			if (w.Level >= MaxLevel) { Win(gw, false); return; }
			OpenFork(gw);
			return;
		}
		int remaining = w.Threshold - kills - alive;
		if (remaining > 0 && w.Waves.Count < 2 && alive <= 3 && w.Waves.All(q => q.ToSpawn == 0))
		{
			int count = Math.Min(WaveSize(w.Level), MaxAlive - alive);
			if (count >= 2)
			{
				Squad q = gw.Ai.StartSquad(Forces[w.Level].Id, gw.Map.DistrictZones(w.District), count, hostileToPlayer: true, w.GangId);
				w.Waves.Add(q);
				GssiLog.Write("state: wave " + Forces[w.Level].Id + " x" + count + " district " + w.District + " kills " + kills + "/" + w.Threshold);
			}
		}
		Objective = LevelNames[w.Level] + " (ур. " + w.Level + "/" + MaxLevel + "): сбито " + kills + "/" + w.Threshold;
		Note = gw.Map.AreaName(w.District);
	}

	private static int Kills(War w) => w.DeadCounted + w.Waves.Sum(q => q.Members.Count(m => m.Dead));

	private static int WaveSize(int level)
	{
		int n = new[] { 0, 6, 8, 10, 12 }[Math.Max(1, Math.Min(MaxLevel, level))];
		if (MafiaMine()) n -= 2;
		return Math.Max(4, n);
	}

	private static int Threshold(GangWar gw, int d, int level)
	{
		int zones = gw.Map.DistrictZones(d).Count;
		int t = Math.Max(6, Math.Min(12, 4 + zones / 2)) + (level - 1) * 4;
		if (MafiaMine()) t = (int)Math.Ceiling(t * 0.8f);
		return t;
	}

	public static long BribeCost(bool mafia) => mafia ? BribePrice * 7 / 10 : BribePrice;

	private static void OpenFork(GangWar gw)
	{
		War w = war;
		w.DeadCounted = Kills(w);
		foreach (Squad q in w.Waves) gw.Ai.EndSquad(q);
		w.Waves.Clear();
		w.Fork = true;
		w.Row = 0;
		w.ForkUntil = GSSI.Ui.Ui.Time + ForkSeconds;
		Gfx.Sound("Mission_Pass_Notify", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
		GssiLog.Write("state: fork district " + w.District + " level " + w.Level + " kills " + w.DeadCounted);
	}

	private static void ForkTick(GangWar gw)
	{
		War w = war;
		float left = w.ForkUntil - GSSI.Ui.Ui.Time;
		if (left <= 0f) { Truce(gw, "время на решение вышло"); return; }
		bool mafia = MafiaMine();
		long cost = BribeCost(mafia);
		bool rich = GssiLife.BusinessBank.CanSpend("gang", cost);
		string[] items =
		{
			"Перемирие — район остаётся государству (перерыв " + TruceMinutes + " мин)",
			"Воевать дальше — приедет " + LevelNames[Math.Min(MaxLevel, w.Level + 1)] + (w.Level + 1 >= MaxLevel ? " (последний бой)" : ""),
			"Подкупить власти — $" + cost.ToString("N0", CultureInfo.GetCultureInfo("ru-RU")) + (mafia ? " (скидка Семьи −30%)" : "") + (rich ? "" : " ~r~(не хватает)~s~")
		};
		string rows = string.Join("~n~", items.Select((s, i) => (i == w.Row ? "~y~> " : "   ") + s + (i == w.Row ? "~s~" : "")));
		GssiHint.Menu("ГОСУДАРСТВО: " + gw.Map.AreaName(w.District).ToUpperInvariant() + "~n~Перебито сил государства: " + w.DeadCounted + ". Что дальше?~n~" + rows
			+ "~n~Стрелки — выбор, Enter — решить. Без решения через " + Math.Ceiling(left) + " с — перемирие");
		Objective = "Переговоры с властями: " + Math.Ceiling(left) + " с";
		Note = gw.Map.AreaName(w.District);
		Game.DisableControlThisFrame(Control.Phone);
		Game.DisableControlThisFrame(Control.Attack);
		if (Game.IsControlJustPressed(Control.FrontendUp)) w.Row = (w.Row + 2) % 3;
		else if (Game.IsControlJustPressed(Control.FrontendDown)) w.Row = (w.Row + 1) % 3;
		else if (Game.IsControlJustPressed(Control.FrontendAccept))
		{
			if (w.Row == 0) Truce(gw, "выбор владельца");
			else if (w.Row == 1) Escalate(gw);
			else if (!rich) GTA.UI.Notification.PostTicker("~r~Не хватает денег~s~ на подкуп властей: нужно $" + cost.ToString("N0"), isImportant: false);
			else
			{
				try { GssiLedger.Expense("gang", cost, "Подкуп властей: " + gw.Map.AreaName(w.District)); } catch { }
				GssiLog.Write("state: bribe $" + cost + " district " + w.District);
				Win(gw, true);
			}
		}
	}

	private static void Escalate(GangWar gw)
	{
		War w = war;
		w.Fork = false;
		w.Level = Math.Min(MaxLevel, w.Level + 1);
		w.DeadCounted = 0;
		w.Threshold = Threshold(gw, w.District, w.Level);
		w.StartAt = GSSI.Ui.Ui.Time + StartDelay;
		Toast.Show("Эскалация", LevelNames[w.Level], new Col(150, 150, 150), "Перебейте " + w.Threshold + (w.Level >= MaxLevel ? " — и район ваш" : ""));
		GssiLog.Write("state: escalate district " + w.District + " to level " + w.Level + " need " + w.Threshold);
	}

	private static void Win(GangWar gw, bool bribe)
	{
		War w = war;
		int d = w.District;
		Gang gang = gw.S.Find(w.GangId);
		EndWar(gw, null);
		if (gang == null) return;
		TakeDistrict(gw, d, gang.Id);
		Stats.Add("neutral", 1L);
		Reputation.Add(bribe ? 10 : 25, (bribe ? "подкуп властей: " : "район отбит у государства: ") + gw.Map.AreaName(d));
		Toast.Show(bribe ? "Власти подкуплены" : "Государство отступило", gang.Name, Col.Rgb(gang.Color), gw.Map.AreaName(d) + " — теперь ваш район");
		Gfx.Sound("Mission_Pass_Notify", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
		GssiLog.Write("state: WIN district " + d + " by " + gang.Id + (bribe ? " (bribe)" : " (force)"));
	}

	private static void Truce(GangWar gw, string why)
	{
		int d = war.District;
		EndWar(gw, null);
		SetCooldown(gw, d, TruceMinutes);
		Toast.Show("Перемирие с государством", gw.Map.AreaName(d), new Col(150, 150, 150), "Район остаётся нейтральным. Новый захват через " + TruceMinutes + " мин");
		GssiLog.Write("state: truce district " + d + " (" + why + ")");
	}

	private static void Defeat(GangWar gw, string why)
	{
		int d = war.District;
		EndWar(gw, null);
		SetCooldown(gw, d, DefeatMinutes);
		Reputation.Add(-10, "поражение в войне с государством: " + gw.Map.AreaName(d));
		Toast.Show("Поражение", gw.Map.AreaName(d), Theme.Accent, "Район остался государству: " + why);
		Gfx.Sound("Mission_Failed", "DLC_HEISTS_GENERAL_FRONTEND_SOUNDS");
		GssiLog.Write("state: DEFEAT district " + d + " (" + why + ")");
	}

	private static void EndWar(GangWar gw, string why)
	{
		War w = war;
		war = null;
		if (w == null) return;
		foreach (Squad q in w.Waves) { try { gw.Ai.EndSquad(q); } catch { } }
		w.Waves.Clear();
		if (w.Blip != 0) { try { new Blip(w.Blip).Delete(); } catch { } }
		if (why != null) GssiLog.Write("state: war ended district " + w.District + " (" + why + ")");
	}

	private static void TakeDistrict(GangWar gw, int d, string gangId)
	{
		gw.Map.SetDistrictOwner(d, gangId);
		gw.Map.AdjustResources(d, gw.S.NeutralCost - gw.Map.Resources(d));
		gw.OnTerritoryChanged();
		blipSig = null;
	}

	public static bool AiBegin(GangWar gw, Gang gang, int d)
	{
		if (!Enabled || gang == null || sieges.Count >= 3 || sieges.Any(x => x.District == d || x.Gang == gang.Id)) return false;
		if ((war != null && war.District == d) || CooldownLeft(gw, d) > 0f || !Neutral(gw, d)) return false;
		sieges.Add(new Siege { District = d, Gang = gang.Id, NextRound = gw.S.PlayTime + 60f + (float)rnd.NextDouble() * 60f });
		if (HasGang(gw)) Toast.Show("Банда воюет с государством", gang.Name, Col.Rgb(gang.Color), gw.Map.AreaName(d));
		GssiLog.Write("state: AI " + gang.Id + " attacks state district " + d);
		return true;
	}

	private static void Sieges(GangWar gw, bool hasGang)
	{
		float now = GSSI.Ui.Ui.Time;
		if (now < nextSiegeCheck || sieges.Count == 0) return;
		nextSiegeCheck = now + 1f;
		Settings S = gw.S;
		foreach (Siege sg in sieges.ToList())
		{
			Gang g = S.Find(sg.Gang);
			if (g == null || g.Eliminated || !Neutral(gw, sg.District)) { sieges.Remove(sg); continue; }
			if (S.PlayTime < sg.NextRound) continue;
			int strength = gw.Map.DistrictsOf(g.Id, S).Count;
			int res = gw.Map.TotalResources(g.Id, S);
			double p = Math.Max(0.15, Math.Min(0.85, 0.35 + 0.03 * strength - 0.08 * (sg.Level - 1)));
			string area = gw.Map.AreaName(sg.District);
			if (rnd.NextDouble() >= p)
			{
				gw.Map.SpendResources(g.Id, Math.Min(res, S.NeutralCost / 2), S);
				SetCooldown(gw, sg.District, 20f);
				sieges.Remove(sg);
				if (hasGang) Toast.Show("Государство отбилось", g.Name, Col.Rgb(g.Color), area + " остаётся нейтральным");
				GssiLog.Write("state: AI " + g.Id + " defeated at district " + sg.District + " level " + sg.Level);
				continue;
			}
			int bribe = S.NeutralCost * 3;
			string how = null;
			if (sg.Level >= MaxLevel)
			{
				gw.Map.SpendResources(g.Id, Math.Min(res, S.NeutralCost), S);
				how = "силой";
			}
			else if (res >= bribe && rnd.NextDouble() < 0.65)
			{
				gw.Map.SpendResources(g.Id, bribe, S);
				how = "подкупом властей";
			}
			else if (strength >= 3 + sg.Level * 2 && res >= S.NeutralCost && rnd.NextDouble() < 0.55)
			{
				sg.Level++;
				sg.NextRound = S.PlayTime + 60f + (float)rnd.NextDouble() * 60f;
				GssiLog.Write("state: AI " + g.Id + " escalates at district " + sg.District + " to level " + sg.Level);
				continue;
			}
			else
			{
				SetCooldown(gw, sg.District, TruceMinutes);
				sieges.Remove(sg);
				GssiLog.Write("state: AI " + g.Id + " truce at district " + sg.District + " level " + sg.Level);
				continue;
			}
			sieges.Remove(sg);
			TakeDistrict(gw, sg.District, g.Id);
			if (hasGang) Toast.Show(Loc.T("exp.taken"), g.Name, Col.Rgb(g.Color), area + " — " + how);
			GssiLog.Write("state: AI " + g.Id + " took district " + sg.District + " " + how + " (level " + sg.Level + ")");
		}
	}

	private static float CooldownLeft(GangWar gw, int d)
	{
		PlayerState s = GssiLedger.State;
		if (s == null || !s.Data.TryGetValue("state.cd." + d, out string v)) return 0f;
		if (!float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float until)) return 0f;
		return Math.Max(0f, until - gw.S.PlayTime);
	}

	private static void SetCooldown(GangWar gw, int d, float minutes)
	{
		PlayerState s = GssiLedger.State;
		if (s == null) return;
		s.Data["state.cd." + d] = (gw.S.PlayTime + minutes * 60f).ToString(CultureInfo.InvariantCulture);
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
	}

	private static void Blips(GangWar gw, bool hasGang)
	{
		float now = GSSI.Ui.Ui.Time;
		if (now < nextBlipCheck) return;
		nextBlipCheck = now + 3f;
		if (!hasGang)
		{
			if (blips.Count > 0) HideBlips();
			blipSig = "";
			return;
		}
		List<int> list = gw.Map.DistrictIds.Where(d => Neutral(gw, d)).OrderBy(d => d).ToList();
		string sig = string.Join(",", list);
		if (sig == blipSig) return;
		blipSig = sig;
		HideBlips();
		List<Zone> zones = list.SelectMany(d => gw.Map.DistrictZones(d)).ToList();
		foreach (var r in Territory.MergedRects(zones, gw.S.MapBlipMax))
		{
			float w = r.x2 - r.x1, h = r.y2 - r.y1;
			int b = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_AREA, r.x1 + w / 2f, r.y1 + h / 2f, 0f, w, h));
			Function.Call(Hash.SET_BLIP_COLOUR, b, unchecked((int)0x8C8C8CFF));
			Function.Call(Hash.SET_BLIP_ALPHA, b, Math.Max(40, gw.S.MapAlpha - 30));
			Function.Call(Hash.SET_BLIP_ROTATION, b, 0);
			Function.Call(Hash.SET_BLIP_DISPLAY, b, 3);
			Function.Call(Hash.SET_BLIP_AS_SHORT_RANGE, b, true);
			Function.Call(Hash.SET_BLIP_HIDDEN_ON_LEGEND, b, true);
			Function.Call(Hash.SET_BLIP_PRIORITY, b, 0);
			blips.Add(b);
		}
	}

	private static void HideBlips()
	{
		foreach (int b in blips) { try { new Blip(b).Delete(); } catch { } }
		blips.Clear();
		blipSig = null;
	}

	private static int Skull(GangWar gw, int d)
	{
		GTA.Math.Vector2 c = gw.Map.DistrictCenter(d);
		int b = BlipReg.Add(Function.Call<int>(Hash.ADD_BLIP_FOR_COORD, c.X, c.Y, 0f));
		Function.Call(Hash.SET_BLIP_SPRITE, b, 303);
		Function.Call(Hash.SET_BLIP_COLOUR, b, 4);
		Function.Call(Hash.SET_BLIP_AS_SHORT_RANGE, b, false);
		new Blip(b).Name = "Война с государством";
		return b;
	}

	private static bool HasGang(GangWar gw) => !string.IsNullOrEmpty(gw.S.MyGangId) && gw.S.Find(gw.S.MyGangId) != null;

	private static bool MafiaMine()
	{
		try { return Reputation.IsMafiaMine(); } catch { return false; }
	}

	private static string Clock(float seconds)
	{
		int n = Math.Max(0, (int)Math.Ceiling(seconds));
		return $"{n / 60}:{n % 60:00}";
	}
}
