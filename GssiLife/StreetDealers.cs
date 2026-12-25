using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

public class StreetDealersScript : Script
{

	private const float NearDist = 150f, FarDist = 200f;
	private const int SaleMinMs = 60000, SaleMaxMs = 120000;
	private const int IncMinMs = 15 * 60000, IncMaxMs = 30 * 60000;
	private const int BeatenIdleMs = 5 * 60000;
	private const int FightMaxMs = 60000;
	private const long HireCost = 2000L;
	private const long PayoutLimit = 100000L;
	private const double Markup = 1.5, DealerShare = 0.75;
	private const int PedCap = 150;
	private const string P = "dealers.";

	private sealed class Spot
	{
		public readonly string Area; public readonly Vector3 Pos; public readonly string Src;
		public Spot(string area, float x, float y, float z, string src) { Area = area; Pos = new Vector3(x, y, z); Src = src; }
	}

	private static readonly Spot[] Spots =
	{
		new Spot("Карсон / Чемберлен-Хиллс", -134.609f, -1730.354f, 29.474f, "hoodrich: src\\Hoodrich\\Locations\\Takeover.cs, Spot зоны Carson"),
		new Spot("Чемберлен-Хиллс, юг", -157.613f, -1744.205f, 29.328f, "hoodrich: Takeover.cs, Spot зоны Carson"),
		new Spot("Дэвис-авеню / Строберри", 68.282f, -1508.017f, 28.667f, "hoodrich: Takeover.cs, Spot зоны Davis"),
		new Spot("Дэвис-авеню / Строберри, запад", 39.048f, -1510.165f, 28.515f, "hoodrich: Takeover.cs, Spot зоны Davis"),
		new Spot("Строберри, бордюр", 42.812f, -1445.898f, 29.312f, "hoodrich: Missions\\Deal.cs, Kerb"),
		new Spot("Строберри, у клуба", 106.24f, -1280.32f, 29.24f, "qb-drugs: config.lua DeliveryLocations[1] Stripclub"),
		new Spot("Вайнвуд, у кинотеатра", 223.98f, 121.53f, 102.76f, "qb-drugs: config.lua DeliveryLocations[2] Vinewood Video"),
		new Spot("Ист-Вайнвуд / Миррор-парк", 882.67f, -160.26f, 77.11f, "qb-drugs: config.lua DeliveryLocations[3] Taxi"),
		new Spot("Дель-Перро / Веспуччи, бар", -1383.1f, -639.99f, 28.67f, "qb-drugs: config.lua DeliveryLocations[5] Bahama Mamas")
	};

	private static readonly string[] DealerModels = { "a_m_y_stwhi_01", "a_m_y_soucent_02", "a_m_m_soucent_03", "a_m_y_downtown_01", "g_m_y_strpunk_01", "g_m_y_strpunk_02" };
	private static readonly string[] AttackModels = { "a_m_y_methhead_01", "a_m_y_skater_01", "a_m_y_stbla_01", "g_m_y_strpunk_02", "a_m_y_soucent_01", "a_m_m_tramp_01" };

	private sealed class Dealer
	{
		public int K; public string Key, Cat, Name; public int Portion;
		public int SaleIn;
		public Ped Ped; public Blip Blip; public int SpawnedSpot = -1; public float Gz; public bool GzOk; public int GroundNext, ModelIdx, ScenNext, ScenFail, VisSince;
		public bool Works; public int Mission;

		public Ped Cust; public int CustStep, CustAt;

		public int IncPhase, IncAt; public readonly List<Ped> Atk = new List<Ped>(); public int AtkNext, HintUntil; public bool OwnTurf;

		public int Sales5; public long Rev5; public long Units5;
	}

	private readonly Dealer[] ds =
	{
		new Dealer { K = 0, Key = "meth", Cat = "mc_meth", Name = "мет", Portion = 250 },
		new Dealer { K = 1, Key = "weed", Cat = "mc_weed", Name = "трава", Portion = 500 },
		new Dealer { K = 2, Key = "coke", Cat = "mc_cocaine", Name = "кокс", Portion = 100 }
	};

	private readonly Random rnd = new Random();
	private int nextSlow, lastSlow, errAt, pedCountAt, pedCount, saveAt, summaryAt, hintFrame;
	private bool dirty, started;
	private Dealer live;
	private RelationshipGroup gDealer, gAttack;
	private bool groupsOk;
	private readonly Dictionary<string, int> mdlSince = new Dictionary<string, int>();
	private readonly Dictionary<string, int> mdlBad = new Dictionary<string, int>();
	private readonly Dictionary<int, float> spotZ = new Dictionary<int, float>();
	private int animSince;

	private static StreetDealersScript inst;

	internal static bool ThiefBegin(Vector3 from, out int k, out Ped dealer, out string name, out long lost)
	{
		k = -1; dealer = null; name = ""; lost = 0;
		StreetDealersScript s = inst;
		PlayerState st = GssiLifeScript.Instance?.StateForMenu;
		if (s == null || st == null) return false;
		foreach (Dealer d in s.ds)
		{
			if (d.Ped == null || !d.Ped.Exists() || d.Ped.IsDead || d.IncPhase != 0 || !d.Works) continue;
			if (d.Ped.Position.DistanceTo(from) > NearDist) continue;
			BusinessState b = FindBiz(st, d.Cat);
			if (b == null || st.Data.ContainsKey("mc.mission") || McRaids.Active(st, b.Id)) continue;
			long want = d.Portion * s.rnd.Next(2, 5);
			long frac = GetL(st, K(d, "frac"));
			long taken;
			if (frac >= want) { s.SetL(st, K(d, "frac"), frac - want); taken = want; }
			else
			{
				long need = want - frac;
				int units = (int)Math.Min(b.Stock, (need + 999) / 1000);
				b.Stock -= units;
				long avail = frac + units * 1000L;
				taken = Math.Min(avail, want);
				s.SetL(st, K(d, "frac"), avail - taken);
			}
			if (taken <= 0) continue;
			s.FlushSave(Game.GameTime, true);
			k = d.K; dealer = d.Ped; name = d.Name; lost = taken;
			return true;
		}
		return false;
	}

	internal static void ThiefReturn(int k, long thousandths, long bonusCash)
	{
		StreetDealersScript s = inst;
		PlayerState st = GssiLifeScript.Instance?.StateForMenu;
		if (s == null || st == null || k < 0 || k >= s.ds.Length) return;
		Dealer d = s.ds[k];
		s.SetL(st, K(d, "frac"), GetL(st, K(d, "frac")) + thousandths);
		if (bonusCash > 0) s.SetL(st, K(d, "cash"), GetL(st, K(d, "cash")) + bonusCash);
		s.FlushSave(Game.GameTime, true);
	}

	public StreetDealersScript()
	{
		inst = this;
		Interval = 0;
		Tick += OnTick;
		Aborted += (o, e) => Cleanup();
	}

	private void Err(string where, Exception ex)
	{
		int now = Game.GameTime;
		if (now - errAt < 30000 && errAt != 0) return;
		errAt = now;
		GssiLog.Write("street dealers: " + where + " " + ex.GetType().Name + ": " + ex.Message);
	}

	private void OnTick(object sender, EventArgs e)
	{
		try
		{
			if (Game.IsLoading) return;
			int now = Game.GameTime;
			for (int i = 0; i < ds.Length; i++)
				if (ds[i].HintUntil > now) GssiHint.Frame("На вашего барыгу напали (" + ds[i].Name + ")");
			if (now < nextSlow) return;
			nextSlow = now + 300;
			Slow(now);
		}
		catch (Exception ex) { Err("tick", ex); }
	}

	private static long GetL(PlayerState s, string key) { return s.Data.TryGetValue(key, out string v) && long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out long r) ? r : 0L; }
	private void SetL(PlayerState s, string key, long v) { s.Data[key] = v.ToString(CultureInfo.InvariantCulture); dirty = true; }
	private static string K(Dealer d, string f) { return P + d.Key + "." + f; }
	private static string Money(long v) { return "$" + v.ToString("N0", CultureInfo.InvariantCulture); }

	private static BusinessState FindBiz(PlayerState st, string cat)
	{
		BusinessState best = null;
		foreach (BusinessState b in st.Businesses.Values)
		{
			if (!b.Owned || !b.Active || b.Category != cat) continue;
			if (!McPurchases.Mine(st, b)) continue;
			if (best == null || b.Stock > best.Stock) best = b;
		}
		return best;
	}

	private void FlushSave(int now, bool force)
	{
		if (!dirty) return;
		if (!force && now - saveAt < 5000) return;
		saveAt = now;
		dirty = false;
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
	}

	private void Slow(int now)
	{
		PlayerState st = GssiLifeScript.Instance?.StateForMenu;
		if (st == null) return;
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		int dt = now - lastSlow;
		lastSlow = now;
		if (dt < 0 || dt > 20000) dt = 0;
		if (!started) { started = true; summaryAt = now + 300000; GssiLog.Write("street dealers: старт, точек " + Spots.Length); }

		bool paused = me.IsDead || Function.Call<bool>(Hash.GET_MISSION_FLAG) || Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS) || Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT);
		if (paused) return;

		if (now >= pedCountAt) { pedCountAt = now + 2000; try { pedCount = World.GetAllPeds().Length; } catch { pedCount = 0; } }
		if (!groupsOk) MakeGroups();

		DayRoll(st);
		foreach (Dealer d in ds)
		{
			try { Step(d, st, me, now, dt); }
			catch (Exception ex) { Err("step " + d.Key, ex); }
		}

		long total = 0;
		foreach (Dealer d in ds) total += GetL(st, K(d, "cash"));
		if (total >= PayoutLimit) Payout(st, "порог");

		if (now >= summaryAt) { summaryAt = now + 300000; Summary(); }
		FlushSave(now, false);
	}

	private void MakeGroups()
	{
		try
		{
			gDealer = World.AddRelationshipGroup("GSSI_STREET_DLR");
			gAttack = World.AddRelationshipGroup("GSSI_STREET_ATK");
			gDealer.SetRelationshipBetweenGroups(gAttack, Relationship.Hate, true);
			RelationshipGroup pg = Game.Player.Character.RelationshipGroup;
			gDealer.SetRelationshipBetweenGroups(pg, Relationship.Respect, true);
			gAttack.SetRelationshipBetweenGroups(pg, Relationship.Neutral, true);
			groupsOk = true;
		}
		catch (Exception ex) { Err("groups", ex); }
	}

	private void DayRoll(PlayerState st)
	{
		int day = BusinessBank.DayNo;
		long stored = GetL(st, P + "day");
		if (stored <= 0) { SetL(st, P + "day", day); return; }
		if (stored == day) return;
		SetL(st, P + "day", day);
		foreach (Dealer d in ds)
		{
			long dead = GetL(st, K(d, "dead"));
			if (dead > 0 && dead < day)
			{
				SetL(st, K(d, "dead"), 0);
				BusinessState b = FindBiz(st, d.Cat);
				if (b != null)
				{
					try { GssiLedger.Expense(b, HireCost, "Найм нового барыги (" + d.Name + ")"); } catch (Exception ex) { Err("hire", ex); }
					GssiNotify.Ask("Барыги", "Вышел новый барыга (" + d.Name + "), найм " + Money(HireCost));
				}
				GssiLog.Write("street dealers: " + d.Key + " новый барыга вышел (день " + day + ")");
			}
			if (GetL(st, K(d, "spot")) >= 0 && st.Data.ContainsKey(K(d, "spot"))) SetL(st, K(d, "spot"), PickSpot(st, d));
		}
		Payout(st, "новый день");
		FlushSave(Game.GameTime, true);
	}

	private int PickSpot(PlayerState st, Dealer self)
	{
		var used = new HashSet<int>();
		foreach (Dealer o in ds)
			if (o != self && st.Data.ContainsKey(K(o, "spot"))) used.Add((int)GetL(st, K(o, "spot")));
		int cur = st.Data.ContainsKey(K(self, "spot")) ? (int)GetL(st, K(self, "spot")) : -1;
		var free = new List<int>();
		for (int i = 0; i < Spots.Length; i++) if (!used.Contains(i) && i != cur) free.Add(i);
		if (free.Count == 0) return cur >= 0 ? cur : 0;
		int pick = free[rnd.Next(free.Count)];
		GssiLog.Write("street dealers: " + self.Key + " точка дня → " + Spots[pick].Area);
		return pick;
	}

	private void Payout(PlayerState st, string why)
	{
		long sum = 0;
		var parts = new List<string>();
		foreach (Dealer d in ds)
		{
			long c = GetL(st, K(d, "cash"));
			if (c <= 0) continue;
			BusinessState b = FindBiz(st, d.Cat);
			try
			{
				if (b != null) GssiLedger.Income(b, c, "Уличные барыги: " + d.Name);
				else GssiLedger.Income(d.Cat, c, "Уличные барыги: " + d.Name);
			}
			catch (Exception ex) { Err("payout", ex); continue; }
			SetL(st, K(d, "cash"), 0);
			sum += c;
			parts.Add(d.Name + " " + Money(c));
		}
		if (sum <= 0) return;
		GssiNotify.Ask("Барыги", "принесли " + Money(sum) + ": " + string.Join(", ", parts));
		GssiLog.Write("street dealers: сдана выручка " + Money(sum) + " (" + why + "): " + string.Join(", ", parts));
		FlushSave(Game.GameTime, true);
	}

	private void Summary()
	{
		foreach (Dealer d in ds)
		{
			if (d.Sales5 == 0) continue;
			GssiLog.Write("street dealers: за 5 мин " + d.Key + " — продаж " + d.Sales5 + ", единиц " + (d.Units5 / 1000.0).ToString("0.00", CultureInfo.InvariantCulture) + ", выручка " + Money(d.Rev5));
			d.Sales5 = 0; d.Rev5 = 0; d.Units5 = 0;
		}
	}

	private void Step(Dealer d, PlayerState st, Ped me, int now, int dt)
	{
		BusinessState b = FindBiz(st, d.Cat);
		long frac = GetL(st, K(d, "frac"));
		int day = BusinessBank.DayNo;
		long dead = GetL(st, K(d, "dead"));
		long idle = GetL(st, K(d, "idle"));
		if (idle > 0) { idle = Math.Max(0, idle - dt); SetL(st, K(d, "idle"), idle); }
		bool deadNow = dead > 0 && dead >= day;
		bool goods = b != null && (b.Stock > 0 || frac > 0);
		d.Works = goods && !deadNow && idle <= 0;
		bool lockStock = st.Data.ContainsKey("mc.mission") || (b != null && McRaids.Active(st, b.Id));

		if (b != null && !st.Data.ContainsKey(K(d, "spot"))) SetL(st, K(d, "spot"), PickSpot(st, d));
		int spot = st.Data.ContainsKey(K(d, "spot")) ? (int)GetL(st, K(d, "spot")) : -1;
		if (spot >= Spots.Length) spot = -1;

		if (d.Works)
		{
			if (d.SaleIn <= 0) d.SaleIn = rnd.Next(20000, 60000);
			d.SaleIn -= dt;
			if (d.SaleIn <= 0 && !lockStock)
			{
				d.SaleIn = rnd.Next(SaleMinMs, SaleMaxMs + 1);
				Sell(d, st, b);
			}

			long inc = GetL(st, K(d, "inc"));
			if (inc <= 0) inc = rnd.Next(IncMinMs, IncMaxMs + 1);
			inc -= dt;
			if (inc <= 0 && d.IncPhase == 0)
			{
				inc = rnd.Next(IncMinMs, IncMaxMs + 1);
				SetL(st, K(d, "inc"), inc);
				StartIncident(d, st, b, me, now, spot, lockStock);
			}
			else SetL(st, K(d, "inc"), inc);
		}

		float dist = spot >= 0 ? me.Position.DistanceTo2D(Spots[spot].Pos) : 99999f;
		if (d.Ped != null)
		{
			if (!d.Ped.Exists()) { DropHuman(d, true); }
			else if (d.Ped.IsDead && d.IncPhase == 0)
			{

				GssiLog.Write("street dealers: " + d.Key + " убит на улице вне происшествия");
				Outcome(d, st, b, 3, false);
				return;
			}
		}
		if (d.Ped != null && d.IncPhase == 0)
		{
			if (!d.Works || dist > FarDist || d.SpawnedSpot != spot)
			{
				GssiLog.Write("street dealers: " + d.Key + " человек убран (" + (!d.Works ? "не работает" : dist > FarDist ? "игрок далеко " + (int)dist + " м" : "новая точка") + ")");
				bool hard = dist > FarDist;
				DropHuman(d, hard);
			}
		}
		if (d.Ped == null && d.Works && spot >= 0 && dist < NearDist && d.IncPhase == 0)
		{
			int myInt = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle);
			if (myInt == 0 && pedCount < PedCap) TrySpawn(d, me, spot, now);
		}
		if (d.Ped != null && d.Ped.Exists())
		{
			if (d.IncPhase != 0) IncidentTick(d, st, b, me, now, spot);
			else HumanTick(d, now);
		}
		else if (d.IncPhase != 0) { d.IncPhase = 0; if (live == d) live = null; }
		if (d.Blip != null && d.Ped == null) { try { if (d.Blip.Exists()) d.Blip.Delete(); } catch { } d.Blip = null; }
	}

	private bool TakeThousandths(PlayerState st, Dealer d, BusinessState b, long t, out long taken)
	{
		taken = 0;
		long frac = GetL(st, K(d, "frac"));
		if (frac >= t) { SetL(st, K(d, "frac"), frac - t); taken = t; return true; }
		long need = t - frac;
		int units = (int)((need + 999) / 1000);
		if (b == null || b.Stock < units) return false;
		b.Stock -= units;
		long avail = units * 1000L;
		SetL(st, K(d, "frac"), frac + avail - t);
		taken = t;
		return true;
	}

	private void Sell(Dealer d, PlayerState st, BusinessState b)
	{
		if (b == null) return;
		long p = d.Portion;
		if (!TakeThousandths(st, d, b, p, out long taken)) return;
		int type = McExtras.TypeOf(b.Category);
		if (type < 0) return;
		double unit = McProduction.Table[type].Value(b);
		long price = (long)Math.Round(unit * (p / 1000.0) * Markup * DealerShare);
		if (price < 1) price = 1;
		SetL(st, K(d, "cash"), GetL(st, K(d, "cash")) + price);
		d.Sales5++; d.Rev5 += price; d.Units5 += taken;
		FlushSave(Game.GameTime, true);
		if (d.Ped != null && d.Ped.Exists() && d.IncPhase == 0 && d.CustStep == 0) d.CustStep = -1;
	}

	private int ModelState(string name)
	{
		int now = Game.GameTime;
		if (mdlBad.TryGetValue(name, out int until) && now < until) return -1;
		Model m = new Model(name);
		if (!m.IsInCdImage) { mdlBad[name] = now + 600000; return -1; }
		if (m.IsLoaded) { mdlSince.Remove(name); return 1; }
		m.Request();
		if (!mdlSince.TryGetValue(name, out int since)) { mdlSince[name] = now; return 0; }
		if (now - since > 4000) { mdlSince.Remove(name); mdlBad[name] = now + 60000; return -1; }
		return 0;
	}

	private static bool Ground(float x, float y, float z, out float gz)
	{
		gz = 0f;
		OutputArgument o = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, z + 1.5f, o, false, false)) return false;
		float g = o.GetResult<float>();
		if (Math.Abs(g - z) > 4f) return false;
		gz = g;
		return true;
	}

	private void TrySpawn(Dealer d, Ped me, int spot, int now)
	{
		Spot sp = Spots[spot];
		if (!spotZ.TryGetValue(spot, out float gz))
		{
			if (now < d.GroundNext) return;
			d.GroundNext = now + 2500;
			if (!Ground(sp.Pos.X, sp.Pos.Y, sp.Pos.Z, out gz)) return;
			spotZ[spot] = gz;
		}

		float dist = me.Position.DistanceTo(new Vector3(sp.Pos.X, sp.Pos.Y, gz));
		bool seen = Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, sp.Pos.X, sp.Pos.Y, gz + 1f, 1.5f);
		if (dist < 40f && seen)
		{
			if (d.VisSince == 0) d.VisSince = now;
			if (now - d.VisSince < 20000) return;
		}
		d.VisSince = 0;
		string model = DealerModels[(d.ModelIdx + d.K * 2) % DealerModels.Length];
		int ms = ModelState(model);
		if (ms == 0) return;
		if (ms < 0) { d.ModelIdx++; return; }
		Model m = new Model(model);
		Ped ped = World.CreatePed(m, new Vector3(sp.Pos.X, sp.Pos.Y, gz + 0.4f), (spot * 47 % 360));
		m.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists()) return;
		ped.IsPersistent = true;
		try { if (groupsOk) ped.RelationshipGroup = gDealer; } catch { }
		ped.Weapons.Give(WeaponHash.Pistol, 60, false, false);
		Function.Call(Hash.SET_CURRENT_PED_WEAPON, ped.Handle, unchecked((int)0xA2719263u), true);
		Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, ped.Handle, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped.Handle, 46, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped.Handle, 5, true);
		d.Ped = ped;
		d.SpawnedSpot = spot;
		d.Gz = gz;
		d.ScenFail = 0;
		d.ScenNext = now + 800;
		d.OwnTurf = IsOwnTurf(sp.Pos);
		if (d.OwnTurf) { ped.Armor = 60; }
		try
		{
			Blip b = ped.AddBlip();
			b.Sprite = BlipSprite.Standard;
			b.Scale = 0.8f;
			b.IsShortRange = true;
			b.Name = "Барыга: " + d.Name;
			OwnBlip.People(b);
			BlipReg.Add(b.Handle);
			d.Blip = b;
		}
		catch { }
		GssiLog.Write("street dealers: " + d.Key + " появился у «" + sp.Area + "» (" + (int)dist + " м от игрока)");
		StartScenario(d, "WORLD_HUMAN_DRUG_DEALER");
	}

	private static void StartScenario(Dealer d, string name)
	{
		if (d.Ped == null || !d.Ped.Exists()) return;
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, d.Ped.Handle, name, 0, true);
	}

	private bool IsOwnTurf(Vector3 pos)
	{
		try
		{
			if (!GangLink.Active()) return false;
			string mine = GangLink.MyGang();
			if (string.IsNullOrEmpty(mine)) return false;
			return (GangLink.OwnerAt(pos) ?? "") == mine;
		}
		catch { return false; }
	}

	private void DropHuman(Dealer d, bool hard)
	{
		try { if (d.Blip != null && d.Blip.Exists()) d.Blip.Delete(); } catch { }
		d.Blip = null;
		Release(d.Ped, hard);
		d.Ped = null;
		d.SpawnedSpot = -1;
		ReleaseCustomer(d, true);
		foreach (Ped a in d.Atk) Release(a, hard);
		d.Atk.Clear();
		d.HintUntil = 0;
		if (live == d) live = null;
		d.IncPhase = 0;
	}

	private static void Release(Ped p, bool hard)
	{
		try
		{
			if (p == null || !p.Exists()) return;
			p.IsPersistent = false;
			if (hard) { p.Delete(); return; }
			if (!p.IsDead)
			{
				Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, p.Handle, false);
				Function.Call(Hash.TASK_WANDER_STANDARD, p.Handle, 10f, 10);
			}
			p.MarkAsNoLongerNeeded();
		}
		catch { }
	}

	private void HumanTick(Dealer d, int now)
	{
		Ped p = d.Ped;

		if (d.CustStep == 0 && now >= d.ScenNext)
		{
			d.ScenNext = now + 4000;
			if (!Function.Call<bool>(Hash.IS_PED_USING_ANY_SCENARIO, p.Handle) && !p.IsInCombat)
			{
				d.ScenFail++;
				StartScenario(d, d.ScenFail > 2 ? "WORLD_HUMAN_SMOKING" : "WORLD_HUMAN_DRUG_DEALER");
			}
		}
		CustomerTick(d, now);
	}

	private void ReleaseCustomer(Dealer d, bool hard)
	{
		if (d.Cust != null) Release(d.Cust, hard);
		d.Cust = null;
		d.CustStep = 0;
	}

	private Ped FindCustomer(Dealer d)
	{
		Ped me = Game.Player.Character;
		Ped best = null; float bd = 26f;
		foreach (Ped p in World.GetNearbyPeds(d.Ped.Position, 25f))
		{
			try
			{
				if (p == null || !p.Exists() || p == me || p == d.Ped || p.IsPlayer || p.IsDead || p.IsPersistent) continue;
				if (p.IsInVehicle() || p.IsInCombat || p.IsRagdoll || !p.IsHuman) continue;
				int t = Function.Call<int>(Hash.GET_PED_TYPE, p.Handle);
				if (t == 6 || t == 27 || t == 28 || t == 29) continue;
				float dd = p.Position.DistanceTo(d.Ped.Position);
				if (dd < 3f || dd >= bd) continue;
				best = p; bd = dd;
			}
			catch { }
		}
		return best;
	}

	private void CustomerTick(Dealer d, int now)
	{
		if (d.CustStep == 0) return;
		Ped dp = d.Ped;
		if (d.CustStep == -1)
		{
			Ped c = FindCustomer(d);
			if (c == null) { d.CustStep = 0; return; }
			d.Cust = c;
			c.IsPersistent = true;
			Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, c.Handle, true);
			Vector3 at = dp.Position + dp.ForwardVector * 1.1f;
			Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, c.Handle, at.X, at.Y, at.Z, 1.0f, 9000, 0.6f, 0, 0f);
			d.CustStep = 1; d.CustAt = now;
			return;
		}
		Ped cu = d.Cust;
		if (cu == null || !cu.Exists() || cu.IsDead || dp.IsDead || d.IncPhase != 0 || cu.Position.DistanceTo(dp.Position) > 45f)
		{
			EndScene(d, true);
			return;
		}
		if (d.CustStep == 1)
		{
			float dd = cu.Position.DistanceTo(dp.Position);
			if (dd < 2.3f)
			{
				Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, cu.Handle, dp.Handle, 1500);
				Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, dp.Handle, cu.Handle, 1500);
				d.CustStep = 2; d.CustAt = now; animSince = 0;
			}
			else if (now - d.CustAt > 10000) EndScene(d, true);
		}
		else if (d.CustStep == 2 && now - d.CustAt > 1200)
		{
			Function.Call(Hash.REQUEST_ANIM_DICT, "mp_common");
			if (animSince == 0) animSince = now;
			bool ok = Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "mp_common");
			if (ok)
			{
				Function.Call(Hash.TASK_PLAY_ANIM, dp.Handle, "mp_common", "givetake1_a", 8f, -8f, 2000, 0, 0f, false, false, false);
				Function.Call(Hash.TASK_PLAY_ANIM, cu.Handle, "mp_common", "givetake1_b", 8f, -8f, 2000, 0, 0f, false, false, false);
				d.CustStep = 3; d.CustAt = now;
			}
			else if (now - animSince > 2500) { d.CustStep = 3; d.CustAt = now - 1500; }
		}
		else if (d.CustStep == 3 && now - d.CustAt > 2500) EndScene(d, false);
	}

	private void EndScene(Dealer d, bool aborted)
	{
		ReleaseCustomer(d, false);
		d.ScenNext = Game.GameTime + 500;
		if (d.Ped != null && d.Ped.Exists() && d.IncPhase == 0) { StartScenario(d, "WORLD_HUMAN_DRUG_DEALER"); }
	}

	private void StartIncident(Dealer d, PlayerState st, BusinessState b, Ped me, int now, int spot, bool lockStock)
	{
		bool canLive = live == null && d.Ped != null && d.Ped.Exists() && !d.Ped.IsDead && spot >= 0
			&& me.Position.DistanceTo2D(Spots[spot].Pos) < NearDist && pedCount < PedCap - 8 && groupsOk && d.CustStep == 0
			&& Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) == 0;
		if (canLive)
		{
			d.IncPhase = 1; d.IncAt = now; d.AtkNext = 0;
			live = d;
			GssiLog.Write("street dealers: происшествие (" + d.Key + ") — вживую, игрок в " + (int)me.Position.DistanceTo2D(Spots[spot].Pos) + " м");
			return;
		}
		int type = RollType(d, spot, lockStock);
		GssiLog.Write("street dealers: происшествие (" + d.Key + ") — броском → " + TypeName(type));
		Outcome(d, st, b, type, false);
	}

	private int RollType(Dealer d, int spot, bool lockStock)
	{
		bool own = spot >= 0 && IsOwnTurf(Spots[spot].Pos);
		double r = rnd.NextDouble();
		double pFight = own ? 0.55 : 0.30;
		if (r < pFight) return 4;
		r = (r - pFight) / (1.0 - pFight);
		int t = r < 0.35 ? 0 : r < 0.60 ? 1 : r < 0.85 ? 2 : 3;
		if (t == 1 && lockStock) t = 2;
		return t;
	}

	private static string TypeName(int t)
	{
		switch (t) { case 0: return "побили"; case 1: return "забрали товар"; case 2: return "забрали деньги"; case 3: return "убили"; default: return "отбился"; }
	}

	private void Outcome(Dealer d, PlayerState st, BusinessState b, int type, bool live_)
	{
		string who = "Барыга: " + d.Name;
		long cash = GetL(st, K(d, "cash"));
		int day = BusinessBank.DayNo;
		switch (type)
		{
			case 0:
				SetL(st, K(d, "idle"), BeatenIdleMs);
				GssiNotify.Ask(who, "барыгу побили, 5 минут не работает");
				break;
			case 1:
			{
				int mult = rnd.Next(2, 5);
				long want = d.Portion * mult;
				long frac = GetL(st, K(d, "frac"));
				long lost;
				if (frac >= want) { SetL(st, K(d, "frac"), frac - want); lost = want; }
				else
				{
					long need = want - frac;
					int units = (int)Math.Min(b != null ? b.Stock : 0, (need + 999) / 1000);
					if (b != null) b.Stock -= units;
					long avail = frac + units * 1000L;
					lost = Math.Min(avail, want);
					SetL(st, K(d, "frac"), avail - lost);
				}
				GssiNotify.Ask(who, "у барыги отобрали товар: " + (lost / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " ед.");
				GssiLog.Write("street dealers: " + d.Key + " потеряно товара " + lost + "/1000 ед.");
				break;
			}
			case 2:
				SetL(st, K(d, "cash"), 0);
				GssiNotify.Ask(who, "у барыги отобрали деньги: " + Money(cash));
				GssiLog.Write("street dealers: " + d.Key + " потеряны деньги на руках " + Money(cash));
				break;
			case 3:
				SetL(st, K(d, "cash"), 0);
				SetL(st, K(d, "dead"), day);
				GssiNotify.Ask(who, "барыгу убили" + (cash > 0 ? " (деньги на руках " + Money(cash) + " пропали)" : "") + ". Новый выйдет завтра, найм " + Money(HireCost));
				break;
			default:
				GssiNotify.Ask(who, "барыга отбился, ничего не потеряно");
				break;
		}
		GssiLog.Write("street dealers: исход " + d.Key + " — " + TypeName(type) + (live_ ? " (вживую)" : ""));

		if (d.IncPhase != 0 || live == d)
		{
			foreach (Ped a in d.Atk) { try { if (a != null && a.Exists() && !a.IsDead) Function.Call(Hash.TASK_SMART_FLEE_PED, a.Handle, Game.Player.Character.Handle, 120f, -1, false, false); Release(a, false); } catch { } }
			d.Atk.Clear();
			d.IncPhase = 0; d.HintUntil = 0;
			if (live == d) live = null;
			try { if (d.Blip != null && d.Blip.Exists()) { Function.Call(Hash.SET_BLIP_FLASHES, d.Blip.Handle, false); OwnBlip.People(d.Blip); } } catch { }
			if (d.Ped != null && d.Ped.Exists() && !d.Ped.IsDead && type == 4)
			{
				d.Ped.Task.ClearAll();
				Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, d.Ped.Handle, true);
				d.ScenNext = Game.GameTime + 500;
			}
		}

		if (type == 0 || type == 3)
		{
			try { if (d.Blip != null && d.Blip.Exists()) d.Blip.Delete(); } catch { }
			d.Blip = null;
			Release(d.Ped, false);
			d.Ped = null; d.SpawnedSpot = -1;
			ReleaseCustomer(d, false);
		}
		FlushSave(Game.GameTime, true);
	}

	private void IncidentTick(Dealer d, PlayerState st, BusinessState b, Ped me, int now, int spot)
	{
		Ped dp = d.Ped;
		if (d.IncPhase == 1)
		{

			if (now - d.IncAt > 7000) { GssiLog.Write("street dealers: нападающие не появились — исход броском"); int t0 = RollType(d, spot, false); d.IncPhase = 0; if (live == d) live = null; Outcome(d, st, b, t0, false); return; }
			if (now < d.AtkNext) return;
			d.AtkNext = now + 400;
			string model = AttackModels[(d.K + rnd.Next(AttackModels.Length)) % AttackModels.Length];
			int ms = ModelState(model);
			if (ms <= 0) return;
			int n = rnd.Next(1, 3);
			Model m = new Model(model);
			for (int i = 0; i < n; i++)
			{
				float x = 0f, y = 0f, gz = 0f;
				bool found = false;
				for (int tries = 0; tries < 5 && !found; tries++)
				{
					float ang = (float)(rnd.NextDouble() * Math.PI * 2);
					float r = 15f + (float)rnd.NextDouble() * 6f;
					x = dp.Position.X + (float)Math.Cos(ang) * r; y = dp.Position.Y + (float)Math.Sin(ang) * r;
					found = Ground(x, y, d.Gz, out gz);
				}
				if (!found) continue;
				Ped a = World.CreatePed(m, new Vector3(x, y, gz + 0.4f), 0f);
				if (a == null || !a.Exists()) continue;
				a.IsPersistent = true;
				a.RelationshipGroup = gAttack;
				WeaponHash w = i == 0 ? (new[] { WeaponHash.Bat, WeaponHash.Knife, WeaponHash.Pistol })[rnd.Next(3)] : WeaponHash.Bat;
				if (i == 1 && rnd.Next(2) == 0) w = WeaponHash.Unarmed;
				if (w != WeaponHash.Unarmed) a.Weapons.Give(w, 60, true, true);
				Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, a.Handle, 46, true);
				Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, a.Handle, 5, true);
				Function.Call(Hash.SET_PED_COMBAT_ABILITY, a.Handle, 1);
				d.Atk.Add(a);
			}
			m.MarkAsNoLongerNeeded();
			if (d.Atk.Count == 0) return;

			Function.Call(Hash.SET_BLOCKING_OF_NON_TEMPORARY_EVENTS, dp.Handle, false);
			Function.Call(Hash.TASK_COMBAT_PED, dp.Handle, d.Atk[0].Handle, 0, 16);
			foreach (Ped a in d.Atk) Function.Call(Hash.TASK_COMBAT_PED, a.Handle, dp.Handle, 0, 16);
			EndSceneIfAny(d);
			try { if (d.Blip != null && d.Blip.Exists()) { Function.Call(Hash.SET_BLIP_COLOUR, d.Blip.Handle, 1); Function.Call(Hash.SET_BLIP_FLASHES, d.Blip.Handle, true); } } catch { }
			d.HintUntil = now + 6000;
			GssiNotify.Job("Барыга: " + d.Name, "на вашего барыгу напали");
			d.IncPhase = 2; d.IncAt = now; d.AtkNext = now + 3000;
			GssiLog.Write("street dealers: " + d.Key + " — напали " + d.Atk.Count + " чел.");
			return;
		}

		if (dp.IsDead) { Outcome(d, st, b, 3, true); return; }
		int alive = 0;
		foreach (Ped a in d.Atk)
		{
			try { if (a != null && a.Exists() && !a.IsDead && a.Position.DistanceTo(dp.Position) < 70f) alive++; } catch { }
		}
		if (alive == 0) { Outcome(d, st, b, 4, true); return; }
		if (me.Position.DistanceTo2D(dp.Position) > FarDist)
		{
			int t1 = RollType(d, spot, false);
			GssiLog.Write("street dealers: игрок ушёл во время нападения — исход броском");
			Outcome(d, st, b, t1, false);
			return;
		}
		if (now - d.IncAt > FightMaxMs)
		{
			Outcome(d, st, b, 0, true);
			return;
		}
		if (now >= d.AtkNext)
		{
			d.AtkNext = now + 3000;
			Ped target = null;
			foreach (Ped a in d.Atk) { if (a != null && a.Exists() && !a.IsDead) { target = a; break; } }
			if (!dp.IsInCombat && target != null) Function.Call(Hash.TASK_COMBAT_PED, dp.Handle, target.Handle, 0, 16);
			foreach (Ped a in d.Atk) { try { if (a != null && a.Exists() && !a.IsDead && !a.IsInCombat) Function.Call(Hash.TASK_COMBAT_PED, a.Handle, dp.Handle, 0, 16); } catch { } }
		}
	}

	private void EndSceneIfAny(Dealer d)
	{
		if (d.CustStep != 0) ReleaseCustomer(d, false);
	}

	private void Cleanup()
	{
		try
		{
			foreach (Dealer d in ds)
			{
				try { if (d.Blip != null && d.Blip.Exists()) d.Blip.Delete(); } catch { }
				d.Blip = null;
				Release(d.Ped, true); d.Ped = null;
				if (d.Cust != null) Release(d.Cust, true); d.Cust = null;
				foreach (Ped a in d.Atk) Release(a, true);
				d.Atk.Clear();
			}
			FlushSave(Game.GameTime, true);
		}
		catch { }
		GssiLog.Write("street dealers: остановлен, всё убрано");
	}
}
