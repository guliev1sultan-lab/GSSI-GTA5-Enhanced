using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife.Heists;

internal static class HeistRun
{
	private sealed class Item
	{
		public Entity E;
		public string Name;
		public char Kind;
		public string Group;
	}

	private sealed class LootPt
	{
		public Vector3 Pos;
		public Prop Prop;
		public string Model;
		public bool Taken;
		public int Ms;
	}

	private sealed class BreachPt
	{
		public HeistBreach Def;
		public Vector3 Pos;
		public bool Done;
	}

	private enum St { Travel, Work, Deliver }

	internal static bool Active => heist != null;
	internal static Heist Current => heist;
	internal static int PrepIndex => prepIdx;
	internal static string Title => heist == null ? "" : (prepIdx >= 0 ? heist.Name + ": " + heist.Preps[prepIdx].Name : heist.Name + ": финал");

	private static readonly Random rnd = new Random();
	private static Heist heist;
	private static HeistVariant variant;
	private static int prepIdx = -1;
	private static Action<bool, long> finished;
	private static float payMul = 1f;
	private static St st;
	private static Vector3 site;
	private static Blip blip;
	private static readonly Queue<string[]> spawnQueue = new Queue<string[]>();
	private static readonly List<Item> items = new List<Item>();
	private static readonly List<Ped> guards = new List<Ped>();
	private static readonly List<Ped> civs = new List<Ped>();
	private static readonly List<LootPt> loot = new List<LootPt>();
	private static readonly List<BreachPt> breaches = new List<BreachPt>();
	private static readonly List<(Vector3 pos, float r, int hash)> hidden = new List<(Vector3, float, int)>();
	private static readonly List<string> addedIpls = new List<string>();

	private static readonly List<string> offIpls = new List<string>();
	private static readonly HashSet<int> enabledInteriors = new HashSet<int>();
	private static readonly Dictionary<string, List<Vector3>> patrols = new Dictionary<string, List<Vector3>>();

	private static readonly List<Entity> held = new List<Entity>();
	private static int heldCheckAt;
	private static bool spawnStarted, spawnDone, alarm, inside, islandOn;

	private static HeistFloor floor;
	private static bool floorReady;
	private static int floorGuardAt;
	private static int alarmAt, hintAt, startedAt;
	private static long total, take;
	private static int lootTaken;

	private static int actUntil, actStart;
	private static Vector3 actPos;
	private static Action actDone;
	private static string actText;

	private static Vehicle prepVeh;
	private static Prop prepProp;
	private static bool prepGot;

	private static Ped escort;
	private static Vehicle escapeVeh;
	private static bool escortFreed;
	private static RelationshipGroup guardRel;
	private static bool relMade;

	internal static readonly Dictionary<string, int> LootMs = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
	{
		["m23_2_prop_m32_prtmachine_dryer_op"] = 6000,
		["hei_prop_hei_cash_trolly_01"] = 6000, ["ch_prop_ch_cash_trolly_01a"] = 6000, ["ch_prop_ch_cash_trolly_01b"] = 6000, ["ch_prop_ch_cash_trolly_01c"] = 6000,
		["ch_prop_cash_low_trolly_01a"] = 6000, ["ch_prop_cash_low_trolly_01b"] = 6000, ["ch_prop_cash_low_trolly_01c"] = 6000,
		["ch_prop_gold_trolly_01a"] = 7000, ["ch_prop_gold_trolly_01b"] = 7000, ["ch_prop_gold_trolly_01c"] = 7000,
		["ch_prop_diamond_trolly_01a"] = 7000, ["ch_prop_diamond_trolly_01b"] = 7000, ["ch_prop_diamond_trolly_01c"] = 7000,
		["imp_prop_impexp_coke_trolly"] = 6000,
		["h4_prop_h4_cash_stack_01a"] = 4000, ["h4_prop_h4_coke_stack_01a"] = 4000, ["h4_prop_h4_weed_stack_01a"] = 4000, ["h4_prop_h4_gold_stack_01a"] = 5000,
		["xm_prop_vancrate_01a"] = 4000, ["xm3_prop_xm3_crate_01a"] = 4000, ["tr_prop_tr_ser_storage_01a"] = 5000, ["tr_prop_tr_adv_case_01a"] = 4000,
		["h4_prop_h4_safe_01a"] = 8000, ["m23_2_prop_m32_safe_01a"] = 8000,
		["des_jewel_cab_start"] = 3000, ["des_jewel_cab2_start"] = 3000, ["des_jewel_cab3_start"] = 3000, ["des_jewel_cab4_start"] = 3000,
		["ch_prop_ch_sec_cabinet_01a"] = 5000, ["ch_prop_ch_sec_cabinet_01b"] = 5000, ["ch_prop_ch_sec_cabinet_01c"] = 5000, ["ch_prop_ch_sec_cabinet_01d"] = 5000,
		["ch_prop_ch_sec_cabinet_01e"] = 5000, ["ch_prop_ch_sec_cabinet_01f"] = 5000, ["ch_prop_ch_sec_cabinet_01g"] = 5000, ["ch_prop_ch_sec_cabinet_01h"] = 5000, ["ch_prop_ch_sec_cabinet_01i"] = 5000,
		["h4_prop_h4_glass_disp_01a"] = 6000,
		["ch_prop_vault_painting_01a"] = 7000, ["ch_prop_vault_painting_01b"] = 7000, ["ch_prop_vault_painting_01c"] = 7000, ["ch_prop_vault_painting_01d"] = 7000,
		["ch_prop_vault_painting_01e"] = 7000, ["ch_prop_vault_painting_01f"] = 7000, ["ch_prop_vault_painting_01g"] = 7000, ["ch_prop_vault_painting_01h"] = 7000,
		["ch_prop_vault_painting_01i"] = 7000, ["ch_prop_vault_painting_01j"] = 7000,
		["h4_prop_h4_painting_01a"] = 7000, ["h4_prop_h4_painting_01b"] = 7000, ["h4_prop_h4_painting_01c"] = 7000, ["h4_prop_h4_painting_01d"] = 7000,
		["h4_prop_h4_painting_01e"] = 7000, ["h4_prop_h4_painting_01f"] = 7000, ["h4_prop_h4_painting_01g"] = 7000, ["h4_prop_h4_painting_01h"] = 7000,
		["m24_1_prop_m41_painting_01a"] = 7000, ["m24_1_prop_m41_painting_01b"] = 7000, ["m24_1_prop_m41_painting_01c"] = 7000, ["m24_1_prop_m41_painting_01d"] = 7000,
		["bkr_prop_bkr_cashpile_01"] = 4000, ["bkr_prop_bkr_cashpile_04"] = 4000, ["prop_ld_case_01"] = 3000,
	};

	internal static bool Start(Heist h, int prep, float mul, Action<bool, long> done)
	{
		if (Active) { Notification.PostTicker("~r~Сначала закончите или отмените:~s~ " + Title, true); return false; }
		Reset();
		heist = h;
		prepIdx = prep;
		payMul = mul;
		finished = done;
		startedAt = Game.GameTime;
		Ped me = Game.Player.Character;
		if (prep >= 0)
		{
			HeistPrep p = h.Preps[prep];
			site = p.At;
			RequestIpls(p.Ipls);
			Subtitle(p.Kind == PrepKind.Steal ? "Угоните ~b~" + p.Name + "~s~ — метка на карте." : p.Kind == PrepKind.Collect ? "Заберите ~g~" + p.Name + "~s~ — метка на карте." : "Проведите ~y~разведку~s~ — метка на карте.");
		}
		else
		{
			variant = h.Special == FinaleSpecial.Atm ? AtmVariant(me.Position) : PickVariant(h, me.Position);
			if (variant == null)
			{
				Reset();
				Notification.PostTicker("~r~Рядом нет банкомата.~s~ Подойдите к банкомату на улице (до " + (int)AtmRadius + " м) и попробуйте снова.", true);
				return false;
			}
			site = variant.Site;
			RequestIpls(h.Ipls);
			total = (long)(rnd.Next((int)Math.Min(int.MaxValue, h.MinPay), (int)Math.Min(int.MaxValue, h.MaxPay) + 1) * mul);
			Subtitle("~y~" + h.Name + "~s~ (" + variant.Name + "): метка на карте. Возьмите добычу и уйдите от погони.");
			if (h.Special == FinaleSpecial.Island) StartIsland();
		}
		MakeBlip(site, prep >= 0 ? BlipColor.Yellow : BlipColor.Red, Title);
		st = St.Travel;
		GssiLog.Write("heist start: " + Title + " site " + site + " total " + total + " mul " + mul.ToString("0.00", CultureInfo.InvariantCulture));
		return true;
	}

	internal const float AtmRadius = 40f;
	private static readonly int[] AtmModels = { -1126237515, -1364697528, -870868698, 506770882 };
	private static Prop atmProp;

	private static HeistVariant AtmVariant(Vector3 me)
	{
		Prop best = null;
		float bd = AtmRadius;
		foreach (Prop p in World.GetNearbyProps(me, AtmRadius, AtmModels.Select(x => new Model(x)).ToArray()))
		{
			if (p == null || !p.Exists()) continue;
			float d = p.Position.DistanceTo(me);
			if (d < bd) { bd = d; best = p; }
		}
		if (best == null) return null;
		atmProp = best;
		Vector3 front = best.GetOffsetPosition(new Vector3(0f, -1f, 0f)) + new Vector3(0f, 0f, 1f);
		return new HeistVariant
		{
			Name = "Банкомат", Site = best.Position,
			Breaches = new[] { new HeistBreach { At = front, Label = "распилить банкомат болгаркой", Ms = 9000 } }
		};
	}

	private static void AtmCash()
	{
		Vector3 at = atmProp != null && atmProp.Exists() ? atmProp.GetOffsetPosition(new Vector3(0f, -0.7f, 0f)) : site;
		float gz = World.GetGroundHeight(at + new Vector3(0f, 0f, 2f));
		if (gz > 0f) at.Z = gz;
		Model m = new Model("ch_prop_20dollar_pile_01a");
		if (!m.IsInCdImage) m = new Model("prop_cash_pile_01");
		Prop o = null;
		if (m.Request(3000))
		{
			o = World.CreatePropNoOffset(m, at, Vector3.Zero, false);
			m.MarkAsNoLongerNeeded();
			if (o != null) { o.IsPositionFrozen = true; items.Add(new Item { E = o, Name = "atm_cash", Kind = 'O', Group = "loot" }); }
		}
		loot.Add(new LootPt { Pos = at + new Vector3(0f, 0f, 1f), Prop = o, Model = "ch_prop_20dollar_pile_01a", Ms = 5000 });
		Subtitle("Банкомат вскрыт — ~g~соберите деньги~s~.");
	}

	private static HeistVariant PickVariant(Heist h, Vector3 me)
	{
		if (h.Variants.Length == 1) return h.Variants[0];
		if (h.Id == "silthouse") return h.Variants[rnd.Next(h.Variants.Length)];
		return h.Variants.OrderBy(v => v.Site.DistanceTo(me)).First();
	}

	internal static void Shutdown()
	{
		if (!Active) return;
		GssiLog.Write("heist shutdown: " + Title);
		Cleanup();
	}

	internal static bool FreeMode;

	internal static void Abort(string why)
	{
		if (!Active) return;
		GssiLog.Write("heist abort: " + Title + " — " + why);
		if (!FreeMode) Notification.PostTicker("~r~Ограбление отменено:~s~ " + why, true);
		Finish(false);
	}

	internal static void Tick()
	{
		if (!Active) return;
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		try
		{
			if (me.IsDead) { Abort("вы погибли — добыча потеряна"); return; }
			if (Function.Call<bool>(Hash.IS_PLAYER_BEING_ARRESTED, Game.Player, true)) { Abort("вас арестовали"); return; }
			Vector3 pos = me.Position;
			if (!spawnStarted && (pos.DistanceTo(site) < 300f || inside)) BeginSpawn();
			if (spawnStarted && !spawnDone) SpawnSome(12);
			TickHeld(pos);
			if (prepIdx >= 0) TickPrep(me, pos);
			else TickFinale(me, pos);
			TickAction(me);
		}
		catch (Exception ex)
		{
			GssiLog.Write("heist tick: " + ex.Message);
		}
	}

	private static void TickPrep(Ped me, Vector3 pos)
	{
		HeistPrep p = heist.Preps[prepIdx];
		if (!spawnDone) return;
		CheckAlarm(me, pos);
		if (p.Kind == PrepKind.Scope)
		{
			if (pos.DistanceTo(p.At) < 25f && actDone == null)
			{
				Marker(p.At);
				GssiHint.Frame("~INPUT_CONTEXT~ — осмотреть и сфотографировать вход");
				if (Game.IsControlJustPressed(GTA.Control.Context))
					StartAction(p.At, 5000, "Разведка", "WORLD_HUMAN_PAPARAZZI", () => Finish(true));
			}
			return;
		}
		if (p.Kind == PrepKind.Steal)
		{
			if (prepVeh == null || !prepVeh.Exists()) return;
			if (prepVeh.IsDead) { Abort("цель уничтожена"); return; }
			if (st == St.Travel && me.IsInVehicle(prepVeh))
			{
				st = St.Deliver;
				if (heist.Diff >= 4 && Game.Player.WantedLevel < 2) Game.Player.WantedLevel = 2;
				RaiseAlarm();
				MakeBlip(Drop(p), BlipColor.Yellow, "Доставка: " + p.Name);
				Subtitle("Доставьте ~b~" + p.Name + "~s~ к ~y~метке~s~. Сначала оторвитесь от полиции.");
			}
			if (st == St.Deliver)
			{
				Vector3 d = Drop(p);
				Marker(d);
				if (prepVeh.Position.DistanceTo(d) < 10f && Game.Player.WantedLevel == 0)
				{
					if (me.IsInVehicle(prepVeh)) me.Task.LeaveVehicle();
					Finish(true);
				}
				else if (prepVeh.Position.DistanceTo(d) < 10f && Game.GameTime > hintAt)
				{
					hintAt = Game.GameTime + 4000;
					Subtitle("Сначала сбросьте ~r~розыск~s~.");
				}
			}
			return;
		}

		if (!prepGot)
		{
			if (prepProp != null && prepProp.Exists() && pos.DistanceTo(prepProp.Position) < 1.8f && actDone == null)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ — забрать: " + p.Name);
				if (Game.IsControlJustPressed(GTA.Control.Context))
					StartAction(prepProp.Position, 3000, "Забираем", null, () =>
					{
						prepGot = true;
						if (prepProp != null && prepProp.Exists()) prepProp.Delete();
						RaiseAlarm();
						if (heist.Diff >= 4 && Game.Player.WantedLevel < 1) Game.Player.WantedLevel = 1;
						st = St.Deliver;
						MakeBlip(Drop(p), BlipColor.Yellow, "Доставка: " + p.Name);
						Subtitle("Отвезите ~g~" + p.Name + "~s~ к ~y~метке~s~.");
					});
			}
		}
		else
		{
			Vector3 d = Drop(p);
			Marker(d);
			if (pos.DistanceTo(d) < 8f && Game.Player.WantedLevel == 0) Finish(true);
		}
	}

	private static Vector3 Drop(HeistPrep p) => p.Drop != Vector3.Zero ? p.Drop : heist.Starts.OrderBy(s => s.DistanceTo(p.At)).First();

	private static void TickFinale(Ped me, Vector3 pos)
	{
		if (!spawnDone) return;
		CheckAlarm(me, pos);

		if (variant.EnterFrom != Vector3.Zero && variant.EnterTo != Vector3.Zero && !inside && pos.DistanceTo(variant.EnterFrom) < 1.6f && actDone == null)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ — войти");
			if (Game.IsControlJustPressed(GTA.Control.Context) && SafeTeleport(variant.EnterTo, variant.EnterFrom, floor != null ? floor.EnterHeading : -1f)) inside = true;
		}
		if (variant.EnterFrom != Vector3.Zero && variant.EnterTo != Vector3.Zero && !inside && pos.DistanceTo(variant.EnterFrom) < 40f) Marker(variant.EnterFrom);
		TickFloorGuard(pos);
		if (inside && variant.ExitFrom != Vector3.Zero)
		{
			if (pos.DistanceTo(variant.ExitFrom) < 40f) Marker(variant.ExitFrom);
			if (pos.DistanceTo(variant.ExitFrom) < 1.6f && actDone == null)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ — выйти на улицу");
				if (Game.IsControlJustPressed(GTA.Control.Context) && SafeTeleport(variant.ExitTo, Vector3.Zero))
				{
					inside = false;
					InteriorMapFix.Cleanup();
					if (lootTaken > 0) RaiseAlarm();
				}
			}
		}
		if (variant.AutoEnter && !inside && loot.Count > 0)
		{
			Vector3 door = World.GetNextPositionOnStreet(site);
			if (pos.DistanceTo(door) < 40f) Marker(door);
			if (pos.DistanceTo(door) < 1.6f && actDone == null)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ — взломать дверь и войти");
				if (Game.IsControlJustPressed(GTA.Control.Context))
				{
					Vector3 to = loot[0].Pos + new Vector3(0.8f, 0.8f, 0.2f);
					StartAction(door, 5000, "Взлом двери", "WORLD_HUMAN_WELDING", () => { if (SafeTeleport(to, door)) { inside = true; variant.ExitFrom = to; variant.ExitTo = door; } });
				}
			}
		}
		if (heist.Special == FinaleSpecial.Escort) { TickEscort(me, pos); return; }

		foreach (BreachPt b in breaches)
		{
			if (b.Done) continue;
			float d = pos.DistanceTo(b.Pos);
			if (d < 25f) Marker(b.Pos, 0.4f);
			if (d < 1.6f && actDone == null)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ — " + b.Def.Label);
				if (Game.IsControlJustPressed(GTA.Control.Context))
				{
					BreachPt bb = b;
					if (alarmAt == 0) alarmAt = Game.GameTime + rnd.Next(25000, 50000) / Math.Max(1, heist.Diff - 1);
					StartAction(b.Pos, b.Def.Ms, "Взлом", "WORLD_HUMAN_WELDING", () => OpenBreach(bb));
				}
			}
		}

		foreach (LootPt l in loot)
		{
			if (l.Taken) continue;
			float d = pos.DistanceTo(l.Pos);
			if (d < 1.7f && actDone == null)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ — забрать добычу");
				if (Game.IsControlJustPressed(GTA.Control.Context))
				{
					LootPt ll = l;
					if (alarmAt == 0) alarmAt = Game.GameTime + rnd.Next(20000, 45000) / Math.Max(1, heist.Diff - 1);
					StartAction(l.Pos, l.Ms, "Добыча", null, () => TakeLoot(ll));
				}
			}
		}

		if (lootTaken > 0 && !inside)
		{
			float far = pos.DistanceTo(site);
			if (far > heist.EscapeDist && Game.Player.WantedLevel == 0) { Finish(true); return; }
			if (Game.GameTime > hintAt)
			{
				hintAt = Game.GameTime + 8000;
				Subtitle("Добыча: ~g~$" + take.ToString("N0") + "~s~. Уходите: дальше " + (int)heist.EscapeDist + " м от места" + (Game.Player.WantedLevel > 0 ? " и оторвитесь от ~r~полиции~s~." : "."));
			}
		}
	}

	private static void TickEscort(Ped me, Vector3 pos)
	{
		if (escort == null || !escort.Exists()) { Abort("Рашковский не появился"); return; }
		if (escort.IsDead) { Abort("Рашковский погиб"); return; }
		if (!escortFreed)
		{
			if (pos.DistanceTo(escort.Position) < 2f && actDone == null)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ — освободить Рашковского");
				if (Game.IsControlJustPressed(GTA.Control.Context))
					StartAction(escort.Position, 3000, "Освобождаем", null, () =>
					{
						escortFreed = true;
						int grp = Function.Call<int>(Hash.GET_PLAYER_GROUP, Game.Player);
						Function.Call(Hash.SET_PED_AS_GROUP_MEMBER, escort, grp);
						escort.BlockPermanentEvents = false;
						RaiseAlarm();
						MakeBlip(escapeVeh != null && escapeVeh.Exists() ? escapeVeh.Position : variant.ExitTo, BlipColor.Blue, "Velum");
						Subtitle("Доведите ~y~Рашковского~s~ до ~b~«Велума»~s~.");
					});
			}
			return;
		}
		Vector3 v = escapeVeh != null && escapeVeh.Exists() ? escapeVeh.Position : variant.ExitTo;
		if (escort.Position.DistanceTo(v) < 15f && pos.DistanceTo(v) < 15f)
		{
			take = total;
			lootTaken = 1;
			Finish(true);
		}
	}

	private static void StartIsland()
	{
		try
		{
			Screen.FadeOut(600);
			Script.Wait(700);
			SetIsland(true);
			Ped me = Game.Player.Character;
			Vector3 at = variant.EnterFrom;
			Model m = new Model("longfin");
			if (m.Request(5000))
			{
				Vehicle boat = World.CreateVehicle(m, at, 110f);
				m.MarkAsNoLongerNeeded();
				if (boat != null)
				{
					MissionCar.Mark(boat); items.Add(new Item { E = boat, Name = "longfin", Kind = 'V', Group = "island" });
					me.SetIntoVehicle(boat, VehicleSeat.Driver);
				}
			}
			Script.Wait(500);
			Screen.FadeIn(800);
			Subtitle("Плывите к острову: ~y~комплекс Эль Рубио~s~. Сейф — в кабинете.");
		}
		catch (Exception ex) { GssiLog.Write("heist island: " + ex.Message); Screen.FadeIn(300); }
	}

	private static void SetIsland(bool on)
	{
		if (islandOn == on) return;
		islandOn = on;
		IslandLink.Heist(on);
		GssiLog.Write("heist: island " + on);
	}

	private static void BeginSpawn()
	{
		spawnStarted = true;
		floor = prepIdx < 0 ? HeistData.FloorOf(heist, variant) : null;
		if (floor != null) BuildFloor();
		string[] groups = prepIdx >= 0 ? heist.Preps[prepIdx].Groups : variant.Groups;
		if (groups != null)
			foreach (string g in groups)
			{
				if (!HeistMaps.Maps.TryGetValue(g, out string data)) { GssiLog.Write("heist: no map " + g); continue; }
				foreach (string e in data.Split(';'))
				{
					string[] f = e.Split(',');
					if (f.Length < 6) continue;
					if (f[0] == "W")
					{
						if (!patrols.TryGetValue(g, out var list)) patrols[g] = list = new List<Vector3>();
						list.Add(new Vector3(P(f[2]), P(f[3]), P(f[4])));
						continue;
					}
					spawnQueue.Enqueue(new[] { g }.Concat(f).ToArray());
				}
			}
		GssiLog.Write("heist spawn: " + spawnQueue.Count + " items");
	}

	private static void SpawnSome(int n)
	{
		for (int i = 0; i < n && spawnQueue.Count > 0; i++)
		{
			string[] f = spawnQueue.Dequeue();
			try { SpawnOne(f); } catch (Exception ex) { GssiLog.Write("heist spawn " + f[2] + ": " + ex.Message); }
		}
		if (spawnQueue.Count == 0) AfterSpawn();
	}

	private static Model ModelOf(string s)
	{
		if (uint.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint h)) return new Model(unchecked((int)h));
		return new Model(s);
	}

	private static void SpawnOne(string[] f)
	{
		string g = f[0];
		char kind = f[1][0];
		string name = f[2];
		Vector3 p = new Vector3(P(f[3]), P(f[4]), P(f[5]));
		Model m = ModelOf(name);
		if (!m.IsInCdImage || !m.Request(2000)) { GssiLog.Write("heist: model missing " + name); return; }
		Entity e = null;
		if (kind == 'O')
		{
			Vector3 r = new Vector3(P(f[6]), P(f[7]), P(f[8]));
			Prop o = World.CreatePropNoOffset(m, p, r, false);
			if (o != null)
			{
				o.IsPositionFrozen = true;
				o.LodDistance = 3000;
				e = o;
				if (LootMs.TryGetValue(name, out int ms)) loot.Add(new LootPt { Pos = p, Prop = o, Model = name, Ms = ms });
			}
		}
		else if (kind == 'V')
		{
			Vehicle v = World.CreateVehicle(m, p, P(f[6]));
			if (v != null) { v.IsPersistent = true; e = v; MissionCar.Mark(v); }
		}
		else if (kind == 'G' || kind == 'C')
		{
			Ped ped = World.CreatePed(m, p, P(f[6]));
			if (ped != null)
			{
				ped.IsPersistent = true;
				e = ped;
				if (kind == 'G') SetupGuard(ped, g); else { ped.BlockPermanentEvents = false; civs.Add(ped); }
			}
		}
		m.MarkAsNoLongerNeeded();
		if (e != null)
		{
			items.Add(new Item { E = e, Name = name, Kind = kind, Group = g });
			if (kind != 'O') Hold(e);
		}
	}

	private static void Hold(Entity e)
	{
		if (e == null || !e.Exists()) return;
		if (e.Position.DistanceTo(Game.Player.Character.Position) < 80f) return;
		e.IsPositionFrozen = true;
		held.Add(e);
	}

	private static void TickHeld(Vector3 pos)
	{
		if (held.Count == 0 || Game.GameTime < heldCheckAt) return;
		heldCheckAt = Game.GameTime + 500;
		foreach (Entity e in held.ToList())
		{
			if (e == null || !e.Exists()) { held.Remove(e); continue; }
			if (e.Position.DistanceTo(pos) > 60f) continue;
			if (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, e)) { Function.Call(Hash.REQUEST_COLLISION_AT_COORD, e.Position.X, e.Position.Y, e.Position.Z); continue; }
			e.IsPositionFrozen = false;
			held.Remove(e);
		}
	}

	private static void SetupGuard(Ped ped, string group)
	{
		MakeRel();
		ped.RelationshipGroup = guardRel;
		ped.Armor = 50 + 10 * heist.Diff;
		ped.Accuracy = 20 + 8 * heist.Diff;
		ped.Weapons.Give(heist.Diff >= 4 ? WeaponHash.CarbineRifle : WeaponHash.Pistol, 999, true, true);
		Function.Call(Hash.SET_PED_COMBAT_ABILITY, ped, Math.Min(2, heist.Diff / 2));
		guards.Add(ped);
		if (group != null && patrols.TryGetValue(group, out var pts) && pts.Count > 1)
		{
			TaskSequence seq = new TaskSequence();
			foreach (Vector3 w in pts) seq.AddTask.GoTo(w);
			seq.Close(true);
			ped.Task.PerformSequence(seq);
			seq.Dispose();
		}
		else Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, ped, "WORLD_HUMAN_GUARD_STAND", 0, true);
	}

	private static void MakeRel()
	{
		if (relMade) return;
		relMade = true;
		guardRel = World.AddRelationshipGroup("GSSI_HEIST_GUARDS");
		guardRel.SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Neutral, true);
	}

	private static void AfterSpawn()
	{
		if (spawnDone) return;
		spawnDone = true;
		Ped me = Game.Player.Character;
		if (prepIdx >= 0)
		{
			HeistPrep p = heist.Preps[prepIdx];
			if (p.Kind == PrepKind.Steal)
			{
				Model m = new Model(p.Model);
				if (m.Request(5000))
				{
					prepVeh = World.CreateVehicle(m, p.At, p.Heading);
					m.MarkAsNoLongerNeeded();
					if (prepVeh != null) { prepVeh.IsPersistent = true; prepVeh.LockStatus = VehicleLockStatus.Unlocked; MissionCar.Mark(prepVeh); }
				}
				if (prepVeh == null) { Abort("машина не появилась (" + p.Model + ")"); return; }
				MakeBlip(p.At, BlipColor.Blue, p.Name);
			}
			else if (p.Kind == PrepKind.Collect)
			{
				Model m = new Model(p.Model);
				if (!m.IsInCdImage) m = new Model("prop_ld_case_01");
				if (m.Request(3000))
				{
					prepProp = World.CreateProp(m, p.At, false, true);
					m.MarkAsNoLongerNeeded();
					if (prepProp != null) prepProp.IsPositionFrozen = true;
				}
				if (prepProp == null) { Abort("предмет не появился (" + p.Model + ")"); return; }
				MakeBlip(prepProp.Position, BlipColor.Green, p.Name);
			}
			ExtraGuards(p.At, guards.Count == 0 ? p.Guards : 0, p.GuardModel, 12f, true);
			GssiLog.Write("heist prep ready: " + p.Name + " guards " + guards.Count);
			return;
		}
		foreach (HeistLoot l in variant.Loot)
		{
			Prop o = null;
			if (l.Model != null)
			{
				Model m = new Model(l.Model);
				if (m.Request(3000))
				{
					o = World.CreatePropNoOffset(m, l.At, new Vector3(0f, 0f, l.Heading), false);
					m.MarkAsNoLongerNeeded();
					if (o != null) { o.IsPositionFrozen = true; items.Add(new Item { E = o, Name = l.Model, Kind = 'O', Group = "loot" }); }
				}
			}
			loot.Add(new LootPt { Pos = l.At, Prop = o, Model = l.Model ?? "", Ms = l.Model != null && LootMs.TryGetValue(l.Model, out int ms) ? ms : 3500 });
		}
		if (heist.Id == "train") TrainLoot();
		foreach (HeistBreach b in variant.Breaches)
		{
			Vector3 at = b.At;
			if (b.DeleteSpawned != null)
			{
				Item it = items.FirstOrDefault(x => b.DeleteSpawned.Contains(x.Name));
				if (it != null && it.E != null && it.E.Exists()) at = it.E.Position;
			}
			breaches.Add(new BreachPt { Def = b, Pos = at });
		}
		Vector3 gc = loot.Count > 0 ? Center(loot.Select(x => x.Pos)) : breaches.Count > 0 ? breaches[0].Pos : site;
		bool indoor = variant.EnterTo != Vector3.Zero || variant.AutoEnter;
		if (heist.Special == FinaleSpecial.Escort) SpawnEscort();
		ExtraGuards(heist.Special == FinaleSpecial.Escort ? site : gc, heist.ExtraGuards, heist.GuardModel, indoor ? 4f : 16f, !indoor);
		if (total <= 0) total = heist.MinPay;
		GssiLog.Write("heist ready: " + Title + " loot " + loot.Count + " breaches " + breaches.Count + " guards " + guards.Count + " items " + items.Count);
		if (loot.Count == 0 && heist.Special != FinaleSpecial.Escort && heist.Special != FinaleSpecial.Atm) GssiLog.Write("heist: WARNING no loot spawned");
	}

	private static void TrainLoot()
	{
		string[] models = { "ch_prop_ch_cash_trolly_01c", "ch_prop_gold_trolly_01c", "ch_prop_diamond_trolly_01c", "h4_prop_h4_gold_stack_01a" };
		int k = 0;
		foreach (Item it in items.Where(x => x.Name == "m23_1_prop_m31_container_02a").ToList())
		{
			if (it.E == null || !it.E.Exists()) continue;
			Vector3 at = it.E.GetOffsetPosition(new Vector3(0f, -4.2f, 0f));
			at.Z = World.GetGroundHeight(at + new Vector3(0, 0, 3f));
			Model m = new Model(models[k++ % models.Length]);
			if (!m.Request(3000)) continue;
			Prop o = World.CreatePropNoOffset(m, at, new Vector3(0f, 0f, it.E.Heading), false);
			m.MarkAsNoLongerNeeded();
			if (o == null) continue;
			o.IsPositionFrozen = true;
			items.Add(new Item { E = o, Name = m.ToString(), Kind = 'O', Group = "loot" });
			loot.Add(new LootPt { Pos = at, Prop = o, Model = "", Ms = 6000 });
		}
	}

	private static void ExtraGuards(Vector3 at, int count, string model, float spread, bool outdoor)
	{
		if (count <= 0) return;
		Model m = new Model(model);
		if (!m.IsInCdImage) m = new Model("s_m_m_security_01");
		if (!m.Request(4000)) return;
		for (int i = 0; i < count; i++)
		{
			float a = (float)(rnd.NextDouble() * Math.PI * 2);
			float r = spread * (0.4f + (float)rnd.NextDouble() * 0.6f);
			Vector3 p = at + new Vector3((float)Math.Cos(a) * r, (float)Math.Sin(a) * r, 0f);
			if (outdoor)
			{
				float z = World.GetGroundHeight(p + new Vector3(0, 0, 5f));
				if (z > 0f) p.Z = z;
			}
			Ped ped = World.CreatePed(m, p, (float)(a * 180 / Math.PI));
			if (ped == null) continue;
			ped.IsPersistent = true;
			items.Add(new Item { E = ped, Name = model, Kind = 'G', Group = "extra" });
			SetupGuard(ped, null);
			Hold(ped);
		}
		m.MarkAsNoLongerNeeded();
	}

	private static void SpawnEscort()
	{
		Model m = new Model(940330470);
		if (m.Request(4000))
		{
			escort = World.CreatePed(m, site, 200f);
			m.MarkAsNoLongerNeeded();
			if (escort != null)
			{
				escort.IsPersistent = true;
				escort.BlockPermanentEvents = true;
				escort.Armor = 100;
				items.Add(new Item { E = escort, Name = "ig_rashcosvki", Kind = 'C', Group = "escort" });
				Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, escort, "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
			}
		}
		Model v = new Model("velum2");
		if (v.Request(5000))
		{
			escapeVeh = World.CreateVehicle(v, variant.ExitTo, 0f);
			v.MarkAsNoLongerNeeded();
			if (escapeVeh != null) { escapeVeh.IsPersistent = true; MissionCar.Mark(escapeVeh); items.Add(new Item { E = escapeVeh, Name = "velum2", Kind = 'V', Group = "escape" }); }
		}
		total = Math.Max(total, heist.MinPay);
		MakeBlip(site, BlipColor.Yellow, "Рашковский");
		Subtitle("Проберитесь к ~y~Рашковскому~s~ (тюремный двор). Охрана откроет огонь по тревоге.");
	}

	private static void StartAction(Vector3 at, int ms, string text, string scenario, Action done)
	{
		Ped me = Game.Player.Character;
		actPos = me.Position;
		actStart = Game.GameTime;
		actUntil = Game.GameTime + ms;
		actDone = done;
		actText = text;
		if (scenario != null) Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, me, scenario, 0, true);
		else
		{
			me.Task.TurnTo(at, 600);
			if (RequestDict("anim@heists@ornate_bank@grab_cash")) me.Task.PlayAnimation("anim@heists@ornate_bank@grab_cash", "grab", 4f, -4f, ms, AnimationFlags.Loop, 0f);
		}
	}

	private static void TickAction(Ped me)
	{
		if (actDone == null) return;
		if (me.Position.DistanceTo(actPos) > 2.5f || me.IsRagdoll || me.IsInVehicle())
		{
			actDone = null;
			me.Task.ClearAll();
			Subtitle("Прервано — подойдите ещё раз.");
			return;
		}
		int left = actUntil - Game.GameTime;
		int pct = Math.Min(100, Math.Max(0, 100 - left * 100 / Math.Max(1, actUntil - actStart)));
		Screen.ShowSubtitle(actText + "… " + pct + "%", 100);
		if (left > 0) return;
		Action a = actDone;
		actDone = null;
		me.Task.ClearAll();
		try { a(); } catch (Exception ex) { GssiLog.Write("heist action: " + ex.Message); }
	}

	private static bool RequestDict(string d)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, d);
		int until = Game.GameTime + 1500;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, d) && Game.GameTime < until) Script.Yield();
		return Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, d);
	}

	private static void OpenBreach(BreachPt b)
	{
		b.Done = true;
		if (b.Def.Hide != null)
			foreach (string mdl in b.Def.Hide)
			{
				int h = Game.GenerateHash(mdl);
				Function.Call(Hash.CREATE_MODEL_HIDE, b.Pos.X, b.Pos.Y, b.Pos.Z, b.Def.HideRadius, h, true);
				hidden.Add((b.Pos, b.Def.HideRadius, h));
			}
		if (b.Def.DeleteSpawned != null)
			foreach (Item it in items.Where(x => b.Def.DeleteSpawned.Contains(x.Name)).ToList())
			{
				if (it.E != null && it.E.Exists() && it.E.Position.DistanceTo(b.Pos) < 30f) it.E.Delete();
				items.Remove(it);
			}
		Audio.PlaySoundFrontend("Hack_Success", "DLC_HEIST_BIOLAB_PREP_HACKING_SOUNDS");
		Subtitle("Открыто: " + b.Def.Label + ".");
		GssiLog.Write("heist breach: " + b.Def.Label);
		if (heist.Special == FinaleSpecial.Atm) AtmCash();
	}

	private static void TakeLoot(LootPt l)
	{
		l.Taken = true;
		lootTaken++;
		int n = Math.Max(1, loot.Count);
		long share = total / n;
		if (heist.Special == FinaleSpecial.Island && lootTaken == 1) share = total * 7 / 10;
		take += share;
		try
		{
			if (l.Prop != null && l.Prop.Exists())
			{
				Item it = items.FirstOrDefault(x => x.E == l.Prop);
				if (it != null) items.Remove(it);
				l.Prop.Delete();
			}
		}
		catch (Exception ex) { GssiLog.Write("heist: убрать добычу " + ex.Message); }
		l.Prop = null;
		Audio.PlaySoundFrontend("PICKUP_DEFAULT", "HUD_FRONTEND_STANDARD_PICKUPS_SOUNDSET");
		GssiNotify.Job("Ограбление", "добыча +$" + share.ToString("N0") + " (всего $" + take.ToString("N0") + ")");
		if (heist.Special == FinaleSpecial.Atm) RaiseAlarm();
	}

	private static void CheckAlarm(Ped me, Vector3 pos)
	{
		if (alarm) return;
		bool near = pos.DistanceTo(site) < 150f || inside;
		if (near && me.IsShooting) { RaiseAlarm(); return; }
		foreach (Ped g in guards)
			if (g.Exists() && (g.IsDead || g.HasBeenDamagedBy(me))) { RaiseAlarm(); return; }
		if (alarmAt > 0 && Game.GameTime > alarmAt) RaiseAlarm();
	}

	private static void RaiseAlarm()
	{
		if (alarm) return;
		alarm = true;
		MakeRel();
		guardRel.SetRelationshipBetweenGroups(Game.Player.Character.RelationshipGroup, Relationship.Hate, true);
		foreach (Ped g in guards)
			if (g.Exists() && !g.IsDead)
			{
				g.Task.ClearAll();
				Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, g, 80f, 0);
			}
		foreach (Ped c in civs)
			if (c.Exists() && !c.IsDead) c.Task.ReactAndFlee(Game.Player.Character);
		if (prepIdx < 0 && heist.Wanted > 0 && Game.Player.WantedLevel < heist.Wanted) Game.Player.WantedLevel = heist.Wanted;
		Audio.PlaySoundFrontend("Beep_Red", "DLC_HEIST_HACKING_SNAKE_SOUNDS");
		Notification.PostTicker("~r~Тревога!~s~ Охрана подняла шум" + (prepIdx < 0 && heist.Wanted > 0 ? ", едет полиция." : "."), true);
		GssiLog.Write("heist alarm: " + Title);
	}

	private static bool SafeTeleport(Vector3 to, Vector3 streetEntrance, float heading = -1f)
	{
		Ped me = Game.Player.Character;

		if (floor != null && !floorReady && to.DistanceTo(variant.EnterTo) < 1f)
		{
			Notification.PostTicker("~r~Пол хранилища не загрузился~s~ — подождите и попробуйте ещё раз.", true);
			GssiLog.Write("maze floor: пол не готов, перенос отменён");
			return false;
		}
		Vector3 from = me.Position;
		Screen.FadeOut(500);
		Script.Wait(550);
		me.IsPositionFrozen = true;
		int id = 0;
		int until = Game.GameTime + 4000;
		while (Game.GameTime < until)
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
			id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, to.X, to.Y, to.Z);
			if (id != 0) break;
			Script.Wait(100);
		}
		if (id != 0) BusinessKit.EnableOnce(id, to);
		if (id != 0 && !enabledInteriors.Contains(id))
		{
			enabledInteriors.Add(id);
			GssiLog.Write("heist: interior " + id + " enabled once");
		}
		if (id != 0)
		{
			until = Game.GameTime + 8000;
			while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id) && Game.GameTime < until) Script.Wait(100);
			if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id))
			{
				me.IsPositionFrozen = false;
				Screen.FadeIn(400);
				Notification.PostTicker("~r~Помещение не загрузилось~s~ — попробуйте ещё раз.", true);
				GssiLog.Write("heist: interior " + id + " not ready, no teleport");
				return false;
			}
		}

		if (!BusinessKit.HoldUntilFloor(to, "heist", true))
		{
			me.IsPositionFrozen = false;
			Screen.FadeIn(400);
			Notification.PostTicker("~r~Место не загрузилось~s~ — попробуйте ещё раз.", true);
			GssiLog.Write("heist: floor/interior not loaded at " + to + ", no teleport");
			return false;
		}
		Function.Call(Hash.SET_ENTITY_COORDS, me, to.X, to.Y, to.Z, false, false, false, false);
		if (heading >= 0f) me.Heading = heading;
		until = Game.GameTime + 5000;
		while (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me) && Game.GameTime < until)
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
			Script.Wait(100);
		}
		bool collOk = Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me);
		if (!collOk)
		{

			Function.Call(Hash.SET_ENTITY_COORDS, me, from.X, from.Y, from.Z, false, false, false, false);
			me.IsPositionFrozen = false;
			Screen.FadeIn(400);
			GssiLog.Write("heist: collision not loaded at " + to + " - returned to " + from);
			Notification.PostTicker("~r~Помещение не прогрузилось~s~ — попробуйте ещё раз.", true);
			return false;
		}
		me.IsPositionFrozen = false;
		if (id != 0 && streetEntrance != Vector3.Zero) InteriorMapFix.Resume(streetEntrance);
		Screen.FadeIn(500);

		Script.Wait(1200);
		if (me.Position.Z < to.Z - 8f && Game.GameTime >= global::TeleGuard.Until)
		{
			Function.Call(Hash.SET_ENTITY_COORDS, me, from.X, from.Y, from.Z, false, false, false, false);
			GssiLog.Write("heist: fell after teleport, returned to " + from);
			return false;
		}
		GssiLog.Write("heist teleport to " + to + " interior " + id);
		return true;
	}

	private static float[] TileCenters(float lo, float hi, float len, float ov)
	{
		float span = hi - lo;
		if (span <= len) return new[] { (lo + hi) / 2f };
		int n = Math.Max(2, (int)Math.Ceiling((span - ov) / (len - ov)));
		float[] r = new float[n];
		float step = (span - len) / (n - 1);
		for (int i = 0; i < n; i++) r[i] = lo + len / 2f + i * step;
		return r;
	}

	private static void BuildFloor()
	{
		HeistFloor f = floor;
		floorReady = false;
		Model use = default(Model), fallback = default(Model);
		bool haveUse = false, haveFallback = false, modelColl = false;
		Vector3 dmin = Vector3.Zero, dmax = Vector3.Zero, fmin = Vector3.Zero, fmax = Vector3.Zero;
		foreach (string nm in f.Models)
		{
			Model m = new Model(nm);
			if (!m.IsInCdImage) { GssiLog.Write("maze floor: модели нет в игре " + nm); continue; }
			if (!m.Request(3000)) { GssiLog.Write("maze floor: модель не загрузилась " + nm); continue; }
			OutputArgument mn = new OutputArgument(), mx = new OutputArgument();
			Function.Call(Hash.GET_MODEL_DIMENSIONS, m.Hash, mn, mx);
			Vector3 a = mn.GetResult<Vector3>(), b = mx.GetResult<Vector3>();
			float ww = b.X - a.X, ll = b.Y - a.Y, hh = b.Z - a.Z;
			GssiLog.Write("maze floor: " + nm + " размеры " + ww.ToString("0.00", CultureInfo.InvariantCulture) + " x " + ll.ToString("0.00", CultureInfo.InvariantCulture) + " x " + hh.ToString("0.00", CultureInfo.InvariantCulture)
				+ " (min " + a + ", max " + b + ")");
			if (ww < 1.5f || ll < 4f || hh < 1.8f || ww > ll) { m.MarkAsNoLongerNeeded(); continue; }
			Function.Call(Hash.REQUEST_COLLISION_FOR_MODEL, m.Hash);
			int until = Game.GameTime + 2500;
			while (!Function.Call<bool>(Hash.HAS_COLLISION_FOR_MODEL_LOADED, m.Hash) && Game.GameTime < until) Script.Wait(50);
			bool cl = Function.Call<bool>(Hash.HAS_COLLISION_FOR_MODEL_LOADED, m.Hash);
			if (!haveFallback) { fallback = m; fmin = a; fmax = b; haveFallback = true; }
			if (cl) { use = m; dmin = a; dmax = b; haveUse = true; modelColl = true; break; }
			GssiLog.Write("maze floor: коллизия модели " + nm + " не загрузилась, пробую следующую");
		}
		if (!haveUse && haveFallback) { use = fallback; dmin = fmin; dmax = fmax; haveUse = true; }
		if (!haveUse) { GssiLog.Write("maze floor: ни одна модель не подошла — пола нет"); return; }

		float w = dmax.X - dmin.X, l = dmax.Y - dmin.Y, hgt = dmax.Z - dmin.Z;
		float cx = (dmin.X + dmax.X) / 2f, cy = (dmin.Y + dmax.Y) / 2f;
		int plates = 0, walls = 0;

		Func<float, float, float, float, bool, bool> put = (u, v, yawDeg, bottomZ, invisible) =>
		{
			Vector3 wc = f.ToWorld(u, v);
			double r = yawDeg * Math.PI / 180.0;
			float ox = (float)(cx * Math.Cos(r) - cy * Math.Sin(r)), oy = (float)(cx * Math.Sin(r) + cy * Math.Cos(r));
			Vector3 pos = new Vector3(wc.X - ox, wc.Y - oy, bottomZ - dmin.Z);
			Prop o = World.CreatePropNoOffset(use, pos, new Vector3(0f, 0f, yawDeg), false);
			if (o == null) return false;
			o.IsPositionFrozen = true;
			o.LodDistance = 3000;
			Function.Call(Hash.SET_ENTITY_COLLISION, o, true, true);
			if (invisible) Function.Call(Hash.SET_ENTITY_VISIBLE, o, false, false);
			items.Add(new Item { E = o, Name = use.ToString(), Kind = 'O', Group = invisible ? "mazewall" : "mazefloor" });
			return true;
		};
		float yawLong = f.Yaw - 90f;
		float yawSide = f.Yaw;
		float[] us = TileCenters(f.U0, f.U1, l, 0.4f), vs = TileCenters(f.V0, f.V1, w, 0.3f);

		for (int layer = 0; layer < 2; layer++)
		{
			float top = f.Z - layer * 1f;
			foreach (float v in vs) foreach (float u in us) if (put(u, v, yawLong, top - hgt, false)) plates++;
		}

		for (int tier = 0; tier < 2; tier++)
		{
			float bz = f.Z + tier * hgt;
			foreach (float u in us)
			{
				if (put(u, f.V0 + w / 2f, yawLong, bz, true)) walls++;
				if (put(u, f.V1 - w / 2f, yawLong, bz, true)) walls++;
			}
			foreach (float v in TileCenters(f.V0 + w, f.V1 - w, l, 0.4f))
			{
				if (put(f.U0 + w / 2f, v, yawSide, bz, true)) walls++;
				if (put(f.U1 - w / 2f, v, yawSide, bz, true)) walls++;
			}
		}
		use.MarkAsNoLongerNeeded();

		Vector3 en = variant.EnterTo;
		float gz = float.NaN;
		bool groundOk = false;
		int limit = Game.GameTime + 5000;
		while (Game.GameTime < limit)
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, en.X, en.Y, en.Z);
			OutputArgument ga = new OutputArgument();
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, en.X, en.Y, en.Z + 1.5f, ga, false, false)) { gz = ga.GetResult<float>(); groundOk = gz >= en.Z - 3f; }
			if (groundOk && Function.Call<bool>(Hash.HAS_COLLISION_FOR_MODEL_LOADED, use.Hash)) break;
			Script.Wait(100);
		}
		modelColl = Function.Call<bool>(Hash.HAS_COLLISION_FOR_MODEL_LOADED, use.Hash);
		floorReady = plates > 0 && groundOk;
		GssiLog.Write("maze floor: плит " + plates + ", стен " + walls + ", модель " + use + " (" + w.ToString("0.0", CultureInfo.InvariantCulture) + "x" + l.ToString("0.0", CultureInfo.InvariantCulture) + "x" + hgt.ToString("0.0", CultureInfo.InvariantCulture)
			+ "), пол z=" + f.Z.ToString("0.00", CultureInfo.InvariantCulture) + ", коллизия " + (modelColl && groundOk ? "да" : "нет") + ", вход на z=" + en.Z.ToString("0.00", CultureInfo.InvariantCulture)
			+ ", земля под входом z=" + (float.IsNaN(gz) ? "нет" : gz.ToString("0.00", CultureInfo.InvariantCulture)) + (floorReady ? "" : " — ПОЛ НЕ ГОТОВ"));
	}

	private static void TickFloorGuard(Vector3 pos)
	{
		if (!inside || floor == null || !floorReady || Game.GameTime < floorGuardAt) return;
		floor.ToUV(pos, out float u, out float v);
		bool low = pos.Z < floor.Z - 3f;
		bool outside = u < floor.U0 - 0.5f || u > floor.U1 + 0.5f || v < floor.V0 - 0.5f || v > floor.V1 + 0.5f;
		if (!low && !outside) return;
		floorGuardAt = Game.GameTime + 2000;
		Ped me = Game.Player.Character;
		Vector3 en = variant.EnterTo;
		Function.Call(Hash.SET_ENTITY_COORDS, me, en.X, en.Y, en.Z, false, false, false, false);
		Function.Call(Hash.SET_ENTITY_VELOCITY, me, 0f, 0f, 0f);
		me.Heading = floor.EnterHeading;
		GssiLog.Write("maze floor: игрок " + (low ? "провалился" : "вышел за край") + " на " + pos + " — возвращён на вход " + en);
	}

	private static void RequestIpls(string[] ipls)
	{
		if (ipls == null) return;
		foreach (string i in ipls)
		{
			if (i.StartsWith("apa_v_mp_h_0") && i.Length == 15)
			{
				for (int st = 1; st <= 8; st++)
				{
					string o = "apa_v_mp_h_0" + st + i.Substring(13);
					if (o == i || offIpls.Contains(o) || !Function.Call<bool>(Hash.IS_IPL_ACTIVE, o)) continue;
					Function.Call(Hash.REMOVE_IPL, o);
					offIpls.Add(o);
				}
			}
			if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, i)) continue;
			Function.Call(Hash.REQUEST_IPL, i);
			addedIpls.Add(i);
		}
	}

	private static void MakeBlip(Vector3 at, BlipColor c, string name)
	{
		if (blip != null && blip.Exists()) blip.Delete();
		blip = BlipReg.Make(at);
		blip.Color = c;
		blip.Name = name;
		blip.ShowRoute = true;
	}

	private static void Marker(Vector3 at, float size = 0.8f)
	{
		if (FreeMode) return;
		World.DrawMarker(MarkerType.VerticalCylinder, at - new Vector3(0, 0, 0.95f), Vector3.Zero, Vector3.Zero, new Vector3(size, size, 0.5f), System.Drawing.Color.FromArgb(150, 242, 179, 76));
	}

	private static void Subtitle(string s) => Screen.ShowSubtitle(s, 6000);

	private static Vector3 Center(IEnumerable<Vector3> pts)
	{
		Vector3 s = Vector3.Zero;
		int n = 0;
		foreach (Vector3 p in pts) { s += p; n++; }
		return n == 0 ? site : s / n;
	}

	private static float P(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

	private static void Finish(bool ok)
	{
		Heist h = heist;
		int pi = prepIdx;
		long got = ok ? (pi >= 0 ? 0 : take) : 0;
		Action<bool, long> cb = finished;
		Cleanup();
		GssiLog.Write("heist finish: " + h?.Name + " prep " + pi + " ok " + ok + " $" + got);
		if (!FreeMode) try { Reputation.OnHeist(ok, pi >= 0, h?.Name ?? ""); } catch { }
		try { cb?.Invoke(ok, got); } catch (Exception ex) { GssiLog.Write("heist finish cb: " + ex.Message); }
	}

	private static void Cleanup()
	{
		Ped me = Game.Player.Character;
		if (actDone != null) { actDone = null; me.Task.ClearAll(); }
		if (blip != null && blip.Exists()) blip.Delete();
		blip = null;
		foreach (Item it in items)
		{
			try
			{
				if (it.E == null || !it.E.Exists()) continue;
				if (it.E is Ped p && p.IsInVehicle() && p == me) continue;
				if (it.E is Vehicle v && me.IsInVehicle(v)) { v.MarkAsNoLongerNeeded(); continue; }
				it.E.Delete();
			}
			catch { }
		}
		if (prepVeh != null && prepVeh.Exists()) { prepVeh.IsPersistent = false; prepVeh.MarkAsNoLongerNeeded(); }
		if (prepProp != null && prepProp.Exists()) prepProp.Delete();
		foreach (var hd in hidden) Function.Call(Hash.REMOVE_MODEL_HIDE, hd.pos.X, hd.pos.Y, hd.pos.Z, hd.r, hd.hash, false);
		foreach (string i in addedIpls) Function.Call(Hash.REMOVE_IPL, i);
		foreach (string i in offIpls) Function.Call(Hash.REQUEST_IPL, i);

		if (islandOn) SetIsland(false);
		if (inside) InteriorMapFix.Cleanup();
		if (relMade && guardRel != null) guardRel.SetRelationshipBetweenGroups(me.RelationshipGroup, Relationship.Neutral, true);
		Reset();
	}

	private static void Reset()
	{
		heist = null;
		variant = null;
		prepIdx = -1;
		finished = null;
		spawnQueue.Clear();
		items.Clear();
		guards.Clear();
		civs.Clear();
		loot.Clear();
		breaches.Clear();
		hidden.Clear();
		addedIpls.Clear();
		offIpls.Clear();
		patrols.Clear();
		held.Clear();
		atmProp = null;
		spawnStarted = spawnDone = alarm = inside = false;
		floor = null;
		floorReady = false;
		floorGuardAt = 0;
		alarmAt = hintAt = 0;
		total = take = 0;
		lootTaken = 0;
		actDone = null;
		prepVeh = null;
		prepProp = null;
		prepGot = false;
		escort = null;
		escapeVeh = null;
		escortFreed = false;
		st = St.Travel;
	}
}
