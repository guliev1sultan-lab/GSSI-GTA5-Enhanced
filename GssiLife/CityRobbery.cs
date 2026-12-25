using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using GSSI.Property;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiLife.Heists;

namespace GssiLife;

internal static class CityRobbery
{
	private const long DayMs = 2880000L;
	private static readonly Vector3 IslandCenter = new Vector3(4950f, -5150f, 0f);

	private static bool missionsOff = true;
	public static bool MissionsOff => missionsOff;

	public const string MissionsOffText = "Ограбления теперь свободные: приезжайте и берите.";

	private static readonly HashSet<string> Excluded = new HashSet<string> { "lafuente", "biker", "cargoship", "humane", "billionaires", "lexington", "yacht", "gefangnis", "silthouse" };
	private static readonly HashSet<string> Skip = new HashSet<string> { "cayo", "prison" };

	private static float Days(string id)
	{
		switch (id)
		{
			case "pacific": return 6f;
			case "union": return 7f;
			case "casino": return 7f;
			case "humane": return 5f;
			case "lexington": return 5f;
			case "cargoship": return 5f;
			case "jewel": return 2.5f;
			case "job247": return 2f;
			case "atm": return 2f;
			default: return 3f;
		}
	}

	private static int Stars(string id, int dflt)
	{
		switch (id)
		{
			case "fleeca": return 3;
			case "paleto": return 3;
			case "pacific": return 4;
			default: return dflt;
		}
	}

	private static float Radius(Heist h)
	{
		if (h.Kind == HeistKind.Freeform) return 80f;
		if (h.Id == "humane") return 40f;
		if (h.Id == "fleeca") return 32f; if (h.Id == "casino") return 200f;
		return 40f;
	}

	private static PlayerState st;
	private static Action saveFn;
	private static long clock, lastSavedClock;
	private static int lastNow, clockSaveAt, saveAt, thinkAt, hintAt, blipFixUntil;
	private static bool loaded, dirty, wasDown;
	private static bool mineRun;
	private static string mineKey;
	private static float mineEscape;
	private static Vector3[] mineNear;
	private static bool downFlag;

	private static Prop tillProp;
	private static Vector3 tillPos;
	private static int tillStart, tillUntil, tillAlarmAt, tillStars;
	private static bool tillAct, tillSilent;
	private static Vector3 tillAlarmFrom;
	private static long bagV;
	private static int seenSurrender;
	private static Vector3 bagFrom;
	private static readonly Random rnd = new Random();
	private static Model[] tillModels;
	private static int tillScanAt;

	private static readonly int[] AtmModels = { -1126237515, -1364697528, -870868698, 506770882 };

	internal static void Tick(PlayerState state, Action save)
	{
		try { Run(state, save); }
		catch (Exception ex) { GssiLog.Write("city robbery: ошибка " + ex.Message); }
	}

	internal static void Cleanup()
	{
		try
		{
			SaveClock(true);
			if (mineRun && HeistRun.Active) HeistRun.Shutdown();
			mineRun = false;
			EndTill();
		}
		catch { }
	}

	private static string D(string k) => st.Data.TryGetValue(k, out string v) ? v : null;
	private static long L(string k) { long.TryParse(D(k), NumberStyles.Integer, CultureInfo.InvariantCulture, out long r); return r; }
	private static void SetL(string k, long v) => st.Data[k] = v.ToString(CultureInfo.InvariantCulture);

	private static void Run(PlayerState state, Action save)
	{
		if (state == null) return;
		st = state;
		saveFn = save;
		Load();
		int now = Game.GameTime;
		Advance(now);
		if (!missionsOff) { if (mineRun) { Cleanup(); } return; }
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;

		int sur = JailScript.LastSurrenderAt;
		if (sur != 0 && sur != seenSurrender)
		{
			seenSurrender = sur;
			if (bagV > 0) { GssiLog.Write("city robbery: сдача полиции — сумка сгорела ($" + bagV + ")"); Notification.PostTicker("~r~Сумка потеряна:~s~ вы сдались полиции вместе с добычей.", true); bagV = 0; Changed(); }
			EndTill();
		}
		if (JailScript.Active) return;

		bool down = me.IsDead || Function.Call<bool>(Hash.IS_PLAYER_BEING_ARRESTED, Game.Player, true);
		if (down)
		{
			if (!wasDown)
			{
				wasDown = true;
				downFlag = true;
				if (bagV > 0) { GssiLog.Write("city robbery: игрок выведен из строя — сумка потеряна ($" + bagV + ")"); Notification.PostTicker("~r~Сумка потеряна:~s~ вас вывели из строя вместе с добычей.", true); bagV = 0; Changed(); }
				EndTill();
			}
			if (mineRun && HeistRun.Active) HeistRun.Tick();
			else if (mineRun) { mineRun = false; ReleaseScene(); }
			return;
		}
		wasDown = false;

		Vector3 pos = me.Position;
		bool offIsland = !(IslandLink.IsOn && Flat(pos, IslandCenter) < 3700f);

		if (mineRun)
		{
			if (!HeistRun.Active) { mineRun = false; ReleaseScene(); }
			else
			{
				if (now < blipFixUntil) RemoveHeistBlips(pos);
				HeistRun.Tick();
				if (mineRun && HeistRun.Active)
				{
					CheckWalkAway(pos); TickPortals(me, pos, now); TickPath(pos, now); TickPreload(pos, now);
					TickScene(me, pos, now);
					if (now >= guardTick) { guardTick = now + 250; TickGuards(me, pos, now); }
				}
			}
		}

		TickMarks(now);
		CashOut(pos);
		if (!offIsland) { EndTill(); return; }
		if (Function.Call<bool>(Hash.GET_MISSION_FLAG)) { EndTill(); return; }
		if (HeistRun.Active) { EndTill(); return; }

		TickTill(me, pos, now);
		if (now >= thinkAt)
		{
			thinkAt = now + 400;
			TryLaunch(me, pos);
		}
	}

	private static void Load()
	{
		if (loaded) return;
		loaded = true;
		clock = L("city.rob.clock");
		lastSavedClock = clock;
		bagV = L("city.rob.bagv");
		bagFrom = new Vector3(L("city.rob.bagx"), L("city.rob.bagy"), 0f);
		string mo = D("city.rob.missions_off");
		missionsOff = mo == null || mo != "0";
		GssiLog.Write("city robbery: загружено, часы " + clock / 60000 + " мин, касса в сумке $" + bagV + ", миссии " + (missionsOff ? "выключены" : "включены"));
	}

	private static void Advance(int now)
	{
		int dt = lastNow == 0 ? 0 : now - lastNow;
		lastNow = now;
		if (dt < 0 || dt > 1000) dt = dt < 0 ? 0 : 1000;
		clock += dt;
		SaveClock(false);
		if (dirty && now >= saveAt) { dirty = false; Persist(); }
	}

	private static void SaveClock(bool force)
	{
		if (st == null || !loaded) return;
		int now = Game.GameTime;
		if (!force && now < clockSaveAt) return;
		clockSaveAt = now + 5000;
		if (clock == lastSavedClock) return;
		lastSavedClock = clock;
		SetL("city.rob.clock", clock);
	}

	private static void Persist()
	{
		try { saveFn?.Invoke(); } catch (Exception ex) { GssiLog.Write("city robbery: save " + ex.Message); }
		try { BusinessBank.RequestGameSave(); } catch { }
	}

	private static void Changed()
	{
		SetL("city.rob.clock", clock);
		lastSavedClock = clock;
		SetL("city.rob.bagv", bagV);
		SetL("city.rob.bagx", (long)bagFrom.X);
		SetL("city.rob.bagy", (long)bagFrom.Y);
		dirty = true;
		saveAt = Game.GameTime + 300;
	}

	private static long Until(string key) => L("city.rob.t." + key);

	private static void SetUntil(string key, float days)
	{
		SetL("city.rob.t." + key, clock + (long)(days * DayMs));
		Changed();
	}

	private static float Flat(Vector3 a, Vector3 b)
	{
		float dx = a.X - b.X, dy = a.Y - b.Y;
		return (float)Math.Sqrt(dx * dx + dy * dy);
	}

	private static int launchBlockUntil;
	private static int graceUntil;
	private static void TryLaunch(Ped me, Vector3 pos)
	{
		if (Game.GameTime < launchBlockUntil) return;
		if (HeistRun.Active || Game.Player.WantedLevel > 0 || me.IsInVehicle() || me.IsRagdoll) return;

		foreach (Heist h in HeistData.All)
		{
			if (Skip.Contains(h.Id) || Excluded.Contains(h.Id) || h.Special == FinaleSpecial.Atm) continue;
			float r = Radius(h);
			HeistVariant best = null;
			int bi = -1;
			float bd = r;
			for (int i = 0; i < h.Variants.Length; i++)
			{
				HeistVariant v = h.Variants[i];
				if (v.Site == Vector3.Zero) continue;
				if (h.Id == "silthouse" && SilOwned(i)) continue;
				Vector3 sv = SiteOf(h, v);
				float d = Flat(pos, sv);
				if (d < bd && Math.Abs(pos.Z - sv.Z) < 35f) { bd = d; best = v; bi = i; }
			}
			if (best == null) continue;
			string key = h.Id + "." + bi;
			long until = Until(key);
			if (clock < until)
			{
				if (bd < 10f && Game.GameTime >= hintAt)
				{
					hintAt = Game.GameTime + 2500;
					GssiHint.Frame("Пусто: " + h.Name + " недавно обчистили. Вернётся через ~" + Math.Max(1, (until - clock) / 60000) + " мин игры.");
				}
				continue;
			}
			Launch(h, best, key, pos);
			return;
		}

		if (me.Weapons.Current != null && me.Weapons.Current.Hash != WeaponHash.Unarmed && !me.IsClimbing)
		{
			Prop atm = null;
			float ad = 2.2f;
			foreach (Prop p in World.GetNearbyProps(pos, 3f, AtmModels.Select(x => new Model(x)).ToArray()))
			{
				if (p == null || !p.Exists()) continue;
				float d = p.Position.DistanceTo(pos);
				if (d < ad) { ad = d; atm = p; }
			}
			if (atm != null)
			{
				string key = "atm." + (int)atm.Position.X + "." + (int)atm.Position.Y;
				if (clock < Until(key)) return;
				Heist h = HeistData.ById("atm");
				if (h != null) Launch(h, h.Variants[0], key, pos);
			}
		}
	}

	private static Heist CloneFor(Heist h, HeistVariant v)
	{
		int extra = h.ExtraGuards;
		if (extra == 0)
		{
			if (h.Id == "fleeca" || h.Id == "paleto" || h.Id == "jewel") extra = 1;
			else if (h.Id == "pacific") extra = 3;
			else if (h.Id == "casino") extra = 6;
			else if (h.Id == "silthouse") extra = rnd.Next(0, 3);
		}
		if (h.Id == "pacific" || h.Id == "union" || h.Id == "casino") extra = 0;
		return new Heist
		{
			Id = h.Id, Name = h.Name, Desc = h.Desc, Kind = h.Kind, Starts = h.Starts, MinPay = h.MinPay, MaxPay = h.MaxPay, Diff = h.Diff,
			Wanted = Stars(h.Id, h.Wanted), EscapeDist = Math.Max(300f, h.EscapeDist), Ipls = h.Ipls, GuardModel = h.GuardModel,
			ExtraGuards = extra, Special = h.Special, Variants = new[] { Adjust(h, v) }, Preps = h.Preps
		};
	}

	private static void Launch(Heist h, HeistVariant v, string key, Vector3 pos)
	{
		Heist one = CloneFor(h, v);
		string title = h.Name + (h.Variants.Length > 1 ? " (" + v.Name + ")" : "");
		downFlag = false;
		int vi = Array.IndexOf(h.Variants, v);
		PrepScene(h.Id, vi);
		portals.Clear();
		graceUntil = Game.GameTime + 15000;
		portals.AddRange(portalTmp);
		HeistRun.FreeMode = true;
		bool ok = HeistRun.Start(one, -1, 1f, (good, take) => Done(one, key, good, take));
		if (!ok) { ReleaseScene(); return; }
		mineRun = true;
		StartGuards(h.Id);
		mineKey = key;
		mineEscape = one.EscapeDist;
		var near = new List<Vector3> { SiteOf(h, v) };
		if (v.EnterFrom != Vector3.Zero) near.Add(v.EnterFrom);
		if (v.EnterTo != Vector3.Zero) near.Add(v.EnterTo);
		if (v.ExitFrom != Vector3.Zero) near.Add(v.ExitFrom);
		foreach (Portal pt in portals) { near.Add(pt.From); near.Add(pt.To); }
		if (h.Id == "silthouse") near.Add(v.Site);
		mineNear = near.ToArray();
		if (h.Id == "casino" && fInside != null) { try { fInside.SetValue(null, true); } catch { } }
		portalCool = Game.GameTime + 1500;
		SceneBegin(one);
		BuildPath(one, one.Variants[0]);
		blipFixUntil = Game.GameTime + 3000;
		RemoveHeistBlips(pos);
		Screen.ShowSubtitle("~y~" + title + "~s~: можно брать. Тревога — когда заметят (до " + one.Wanted + " ★).", 5000);
		GssiLog.Write("city robbery: сцена начата — " + title + " (" + key + "), звёзд " + one.Wanted + ", выход на " + (int)mineEscape + " м");
	}

	internal static void EnteredVault()
	{
		try { if (mineRun && sceneId == "casino" && fInside != null) fInside.SetValue(null, true); } catch { }
	}

	private static readonly Dictionary<string, Vector3[]> PreloadPts = new Dictionary<string, Vector3[]>
	{
		{ "union", new[] { new Vector3(23.9f, -669.8f, 31.5f), new Vector3(23.7f, -647.2f, 30.4f), new Vector3(23.4f, -637.1f, 30.5f), new Vector3(22.5f, -637.8f, 28.9f), new Vector3(28.6f, -634.1f, 11.9f), new Vector3(0f, -660f, 15.1f), new Vector3(-3.6f, -687.7f, 15.1f), new Vector3(10f, -670f, 15.1f) } },
		{ "pacific", new[] { new Vector3(256.3f, 220.7f, 106.4f), new Vector3(255.2f, 223.9f, 101.6f), new Vector3(257f, 216f, 100.7f), new Vector3(253.8f, 228.2f, 100.7f) } },
	};
	private static int preAt;
	private static readonly HashSet<int> preSeen = new HashSet<int>();
	private static void TickPreload(Vector3 pos, int now)
	{
		if (now < preAt || sceneId == null || !PreloadPts.TryGetValue(sceneId, out Vector3[] pts)) return;
		preAt = now + 800;
		if (Flat(pos, pts[0]) > 140f) return;
		foreach (Vector3 q in pts)
		{
			if (Flat(pos, q) < 45f) Function.Call(Hash.REQUEST_COLLISION_AT_COORD, q.X, q.Y, q.Z);
			int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, q.X, q.Y, q.Z);
			if (id == 0) continue;
			BusinessKit.EnableOnce(id, q);
			if (preSeen.Add(id)) GssiLog.Write("city robbery: помещение " + id + " (" + sceneId + ", " + q + ") включено и закреплено заранее, готово " + Function.Call<bool>(Hash.IS_INTERIOR_READY, id));
		}
	}

	internal static void LeftVault()
	{
		try
		{
			if (!mineRun || sceneId != "casino") return;
			if (fInside != null) fInside.SetValue(null, false);
			InteriorMapFix.Cleanup();
			if (fLoot != null && (int)fLoot.GetValue(null) > 0 && mAlarm != null) mAlarm.Invoke(null, null);
			else
			{

				GssiLog.Write("city robbery: вышли из казино без добычи — ограбление отменено");
				HeistRun.Abort("вы вышли");
				try { Game.Player.WantedLevel = 0; } catch { }
			}
		}
		catch { }
	}

	private static void RemoveHeistBlips(Vector3 pos)
	{
		try
		{
			foreach (Blip b in World.GetAllBlips())
			{
				if (b == null || !b.Exists()) continue;
				if (b.Color == BlipColor.Red && b.Position.DistanceTo(pos) < 3000f && (HeistRun.Current != null && b.Name == HeistRun.Title)) b.Delete();
			}
		}
		catch { }
	}

	private static void CheckWalkAway(Vector3 pos)
	{
		if (mineNear == null) return;
		float md = float.MaxValue;
		foreach (Vector3 p in mineNear) md = Math.Min(md, Flat(pos, p));

		if (sceneId != "casino" && sceneHeist != null && LootTaken() == 0 && md > Radius(sceneHeist) + 60f && md < 5000f)
		{
			bool wasAlarm = alarmed;
			GssiLog.Write("city robbery: ушли от места без добычи (" + (int)md + " м) — ограбление отменено" + (wasAlarm ? ", розыск снят" : ""));
			HeistRun.Abort("вы ушли от места");
			if (wasAlarm) { try { Game.Player.WantedLevel = 0; } catch { } }
			return;
		}
		if (Game.Player.WantedLevel > 0) return;

		if (md > mineEscape + 400f)
		{
			GssiLog.Write("city robbery: ушли от места без добычи — сцена снята");
			HeistRun.Abort("вы ушли от места");
		}
	}

	private static void Done(Heist h, string key, bool ok, long take)
	{
		try
		{
			mineRun = false;
			ReleaseScene();
			if (st == null) return;
			if (ok)
			{
				if (take > 0)
				{
					GssiEconomy.Money += take;
					SetL("city.rob.total", L("city.rob.total") + take);
					GssiNotify.Job("Ограбление", h.Name + " удалось +$" + take.ToString("N0", CultureInfo.InvariantCulture));
				}
				SetUntil(key, Days(h.Id));
				GssiLog.Write("city robbery: удалось " + key + " $" + take + ", цель закрыта на " + Days(h.Id) + " игр. дней");
			}
			else if (downFlag)
			{
				SetUntil(key, Days(h.Id) / 3f);
				GssiLog.Write("city robbery: провал (погиб/арестован) " + key + ", цель закрыта на треть срока");
			}
			else GssiLog.Write("city robbery: сцена снята без добычи " + key);
			Persist();
		}
		catch (Exception ex) { GssiLog.Write("city robbery: done " + ex.Message); }
	}

	private static readonly Vector3 UnionGarage = new Vector3(23.9f, -669.8f, 31.5f);
	private static readonly string[] EntranceDoors = { "apa_prop_hei_bankdoor_new", "prop_bh1_44_door_01l", "prop_bh1_44_door_01r" };

	private static readonly int[] SilTypes = { 79, 81, 74, 73, 77 };

	private static Vector3 SiteOf(Heist h, HeistVariant v)
	{
		if (h.Id == "union") return UnionGarage;
		if (h.Id == "casino" && v.EnterTo != Vector3.Zero) return v.EnterTo;
		if (h.Id == "silthouse")
		{
			int i = Array.IndexOf(h.Variants, v);
			GSSI.Property.PropertyDef pd = i >= 0 && i < SilTypes.Length ? Catalog.Get(SilTypes[i]) : null;
			if (pd != null) return pd.Door;
		}
		return v.Site;
	}

	private static bool SilOwned(int i)
	{
		try { return i >= 0 && i < SilTypes.Length && RealEstate.Current != null && RealEstate.Current.Owns(SilTypes[i]); }
		catch { return false; }
	}

	private static readonly Dictionary<int, string[]> SilIpls = new Dictionary<int, string[]>
	{
		{ 73, new[] { "apa_stilt_ch2_05e_ext1" } }, { 74, new[] { "apa_stilt_ch2_04_ext1" } }, { 77, new[] { "apa_stilt_ch2_05c_ext1" } },
		{ 79, new[] { "apa_stilt_ch2_09c_ext1", "apa_stilt_ch2_09c_int" } }, { 81, new[] { "apa_stilt_ch2_12b_ext1" } },
	};

	private sealed class Portal { public Vector3 From, To; public bool In, Armed = true; }
	private static readonly List<Portal> portals = new List<Portal>();
	private static List<Portal> portalTmp = new List<Portal>();
	private static int portalCool;
	private static readonly FieldInfo fInside = typeof(HeistRun).GetField("inside", BindingFlags.NonPublic | BindingFlags.Static);
	private static readonly FieldInfo fLoot = typeof(HeistRun).GetField("lootTaken", BindingFlags.NonPublic | BindingFlags.Static);
	private static readonly MethodInfo mAlarm = typeof(HeistRun).GetMethod("RaiseAlarm", BindingFlags.NonPublic | BindingFlags.Static);

	private static readonly Vector3[] trail = new Vector3[5];
	private static int trailAt, trailN;
	private static Vector3 entryBack;
	private static bool entryBackSet;
	private static int watchUntil;
	private static float watchZ;
	private static Vector3 watchBack;
	private static string watchWhat;

	private static Vector3 Ground(Vector3 at, float fallback)
	{
		for (float up = 4f; up <= 60f; up += 28f)
		{
			var gz = new OutputArgument();
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
			if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, at.X, at.Y, at.Z + up, gz, false))
			{
				float z = gz.GetResult<float>();
				if (Math.Abs(z - fallback) < 40f) return new Vector3(at.X, at.Y, z + 0.4f);
			}
		}
		return new Vector3(at.X, at.Y, fallback);
	}

	private static bool MoveOutside(Ped me, Vector3 to)
	{
		Function.Call(Hash.NEW_LOAD_SCENE_START_SPHERE, to.X, to.Y, to.Z, 80f, 0);
		int until = Game.GameTime + 3000;
		while (Game.GameTime < until)
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
			if (Function.Call<bool>(Hash.IS_NEW_LOAD_SCENE_LOADED)) break;
			Script.Wait(50);
		}
		Function.Call(Hash.NEW_LOAD_SCENE_STOP);
		return BusinessKit.MoveSafe(me, Ground(to, to.Z));
	}

	private static void TickPortals(Ped me, Vector3 pos, int now)
	{
		if (portals.Count == 0) return;
		if (now >= trailAt && !me.IsInAir && !me.IsFalling && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) == 0)
		{
			trailAt = now + 300;
			for (int k = 0; k < trail.Length - 1; k++) trail[k] = trail[k + 1];
			trail[trail.Length - 1] = pos;
			trailN = Math.Min(trail.Length, trailN + 1);
		}
		if (now < watchUntil && pos.Z < watchZ - 4f && !me.IsInVehicle() && now >= global::TeleGuard.Until)
		{
			watchUntil = 0;
			GssiLog.Write("city robbery: провал после " + watchWhat + " — возвращён");
			me.Velocity = Vector3.Zero;
			MoveOutside(me, watchBack);
			portalCool = Game.GameTime + 3000;
			return;
		}
		foreach (Portal p in portals)
		{
			float d = Flat(pos, p.From);
			bool sameLevel = Math.Abs(pos.Z - p.From.Z) < 3f;
			if (d > 2.5f || !sameLevel) p.Armed = true;
		}
		if (now < portalCool) return;
		foreach (Portal p in portals)
		{
			if (!p.Armed || Flat(pos, p.From) > 1.5f || Math.Abs(pos.Z - p.From.Z) > 2.5f) continue;
			foreach (Portal q in portals) q.Armed = false;
			Vector3 street = trailN > 0 ? trail[Math.Max(0, trail.Length - Math.Min(trailN, 4))] : p.From;
			bool ok;
			if (p.In)
			{
				entryBack = Flat(street, p.From) < 8f ? street : p.From;
				entryBackSet = true;
				ok = BusinessKit.MoveSafe(me, p.To);
				if (ok) { watchUntil = Game.GameTime + 4000; watchZ = p.To.Z; watchBack = entryBack; watchWhat = "входа"; }
			}
			else
			{

				Vector3 outTo = entryBackSet ? entryBack : p.To;
				ok = MoveOutside(me, outTo);
				if (ok) { Vector3 np = me.Position; watchUntil = Game.GameTime + 4000; watchZ = np.Z; watchBack = outTo; watchWhat = "выхода"; }
			}
			if (!ok) { GssiHint.Frame("Помещение ещё не загрузилось — отойдите и подойдите снова."); return; }
			portalCool = Game.GameTime + 3000;
			try
			{
				if (fInside != null) fInside.SetValue(null, p.In);
				if (!p.In)
				{
					InteriorMapFix.Cleanup();
					if (fLoot != null && (int)fLoot.GetValue(null) > 0 && mAlarm != null) mAlarm.Invoke(null, null);
				}
			}
			catch (Exception ex) { GssiLog.Write("city robbery: вход/выход " + ex.Message); }
			GssiLog.Write("city robbery: " + (p.In ? "вход" : "выход") + " через дверь, перенос на " + p.To);

			if (!p.In && LootTaken() == 0)
			{
				bool wasAlarm = alarmed;
				GssiLog.Write("city robbery: вышли без добычи — ограбление отменено" + (wasAlarm ? ", розыск снят" : ""));
				HeistRun.Abort("вы вышли");
				if (wasAlarm) { try { Game.Player.WantedLevel = 0; } catch { } }
			}
			return;
		}
	}

	private static readonly List<Vector3> pathPts = new List<Vector3>();
	private static Blip pathBlip;
	private static string pathHint;
	private static int pathHintAt;

	private static void BuildPath(Heist one, HeistVariant v)
	{
		ClearPath();
		Vector3 target = Vector3.Zero;
		if (one.Id == "pacific")
		{
			pathPts.Add(new Vector3(256.3f, 220.7f, 106.4f)); pathPts.Add(new Vector3(255.2f, 223.9f, 101.6f));
			pathHint = "Хранилище: за стойкой, вниз по лестнице"; target = pathPts[1];
		}
		else if (one.Id == "union")
		{
			pathPts.Add(UnionGarage); pathPts.Add(new Vector3(-1.7f, -686.5f, 15.8f));
			pathHint = "Хранилище: через гараж и тоннель вниз"; target = pathPts[1];
		}
		else if (v.Loot != null && v.Loot.Length > 0)
		{
			target = new Vector3(v.Loot.Average(x => x.At.X), v.Loot.Average(x => x.At.Y), v.Loot.Average(x => x.At.Z));
			if (portals.Count > 0) pathPts.Add(portals[0].From);
			pathPts.Add(target);
			pathHint = "Добыча: " + (portals.Count > 0 ? "войдите в дверь и идите к жёлтой метке" : "жёлтая метка на карте");
		}
		if (target != Vector3.Zero)
		{
			pathBlip = BlipReg.Make(target);
			pathBlip.Color = BlipColor.Yellow;
			pathBlip.Scale = 0.8f;
			pathBlip.IsShortRange = true;
			pathBlip.Name = one.Id == "pacific" || one.Id == "union" || one.Id == "casino" || one.Id == "humane" ? "Хранилище" : "Добыча";
		}
	}

	private static void ClearPath()
	{
		pathPts.Clear();
		pathHint = null;
		try { if (pathBlip != null && pathBlip.Exists()) pathBlip.Delete(); } catch { }
		pathBlip = null;
	}

	private static void TickPath(Vector3 pos, int now)
	{

		bool robbing = alarmed || armedSince > 0;
		try { if (pathBlip != null && pathBlip.Exists()) { int a = robbing ? 255 : 0; if (pathBlip.Alpha != a) pathBlip.Alpha = a; } } catch { }
		if (pathPts.Count == 0) return;
		Vector3 nxt = pathPts[0];
		if (Flat(pos, nxt) < 2f && Math.Abs(pos.Z - nxt.Z) < 3f && pathPts.Count > 1) { pathPts.RemoveAt(0); return; }
		if (robbing && pathHint != null && pathPts.Count > 1 && now >= pathHintAt && Flat(pos, nxt) < 40f) { pathHintAt = now + 25000; Screen.ShowSubtitle("~y~" + pathHint, 4500); }
	}

	private static HeistVariant Adjust(Heist h, HeistVariant v)
	{
		var br = v.Breaches.Where(x => !(x.DeleteSpawned != null && x.DeleteSpawned.Any(m => EntranceDoors.Contains(m)))).ToList();
		Vector3 site = v.Site, ef = v.EnterFrom, et = v.EnterTo, xf = v.ExitFrom, xt = v.ExitTo;
		if (h.Id == "pacific")
		{
			ef = et = xf = xt = Vector3.Zero;
			br = br.Where(x => !(x.Hide != null && x.Hide.Contains("hei_v_ilev_bk_safegate_pris"))).ToList();
		}
		else if (h.Id == "union")
		{
			site = UnionGarage;
			ef = et = xf = xt = Vector3.Zero;
			HeistBreach b0 = v.Breaches.Length > 0 ? v.Breaches[0] : null;
			br = new List<HeistBreach>();
			if (b0 != null) br.Add(new HeistBreach { At = b0.At, Label = b0.Label, Hide = new[] { "v_ilev_fin_vaultdoor" }, HideRadius = 8f, Ms = b0.Ms });
		}
		bool autoEnter = v.AutoEnter;
		if (h.Id == "silthouse")
		{
			int hi = Array.IndexOf(h.Variants, v);
			GSSI.Property.PropertyDef pd = hi >= 0 && hi < SilTypes.Length ? Catalog.Get(SilTypes[hi]) : null;
			if (pd != null && Catalog.ApartmentPoints(pd, out Vector3 sp, out float shd, out Vector3 sx))
			{
				ef = pd.Door; et = sp; xf = sx; xt = pd.Door; autoEnter = false;
			}
		}

		portalTmp = new List<Portal>();
		entryBackSet = false; trailN = 0; watchUntil = 0;
		if (ef != Vector3.Zero && et != Vector3.Zero) portalTmp.Add(new Portal { From = ef, To = et, In = true });
		if (xf != Vector3.Zero && xt != Vector3.Zero) portalTmp.Add(new Portal { From = xf, To = xt, In = false });
		if (h.Id == "casino")
		{

			portalTmp = new List<Portal>();

		}
		ef = et = xf = xt = Vector3.Zero;
		HeistLoot[] loot = v.Loot;
		if (h.Id == "jewel") loot = JewelCases();
		return new HeistVariant { Name = v.Name, Site = site, EnterFrom = ef, EnterTo = et, ExitFrom = xf, ExitTo = xt, Groups = h.Id == "casino" ? new string[0] : v.Groups, Breaches = br.ToArray(), Loot = loot, AutoEnter = autoEnter };
	}

	private static HeistLoot[] JewelCases()
	{
		float[,] c =
		{
			{ -628.187f, -233.538f }, { -627.136f, -232.775f }, { -626.62f, -235.725f }, { -625.57f, -234.962f }, { -626.894f, -238.2f }, { -625.867f, -237.458f },
			{ -624.738f, -228.2f }, { -623.688f, -227.437f }, { -624.293f, -227.831f }, { -624.939f, -231.247f }, { -620.864f, -228.481f }, { -623.3596f, -233.2296f },
			{ -619.408f, -230.1969f }, { -620.184f, -233.729f }, { -620.44f, -234.084f }, { -619.39f, -233.32f }, { -620.797f, -226.79f }, { -620.055f, -227.817f },
			{ -618.679f, -229.704f }, { -617.937f, -230.731f },
		};
		var r = new HeistLoot[c.GetLength(0)];
		for (int i = 0; i < r.Length; i++) r[i] = new HeistLoot(c[i, 0], c[i, 1], 37.2f, 0f, null);
		return r;
	}

	private static readonly List<(Vector3 p, float r, int h)> myHides = new List<(Vector3, float, int)>();
	private static readonly List<string> iplBack = new List<string>();
	private static readonly List<string> iplAdded = new List<string>();
	private static string sceneId;
	private static int sweepAt;
	private static Model[] doorModels;

	private static void HideModel(string model, Vector3 p, float r)
	{
		int hs = Game.GenerateHash(model);
		Function.Call(Hash.CREATE_MODEL_HIDE, p.X, p.Y, p.Z, r, hs, true);
		myHides.Add((p, r, hs));
	}

	private static void PrepScene(string id, int vi = -1)
	{
		ReleaseScene();
		sceneId = id;
		try
		{
			if (id == "union")
			{
				foreach (string ipl in new[] { "DT1_03_Shutter", "DT1_03_Gr_Closed" })
					if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, ipl)) { Function.Call(Hash.REMOVE_IPL, ipl); iplBack.Add(ipl); }

				if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, "v_tunnel_hole_swap")) { Function.Call(Hash.REMOVE_IPL, "v_tunnel_hole_swap"); iplBack.Add("v_tunnel_hole_swap"); }
				if (!Function.Call<bool>(Hash.IS_IPL_ACTIVE, "v_tunnel_hole")) { Function.Call(Hash.REQUEST_IPL, "v_tunnel_hole"); iplAdded.Add("v_tunnel_hole"); }
				HideModel("prop_gold_vault_gate_01", new Vector3(3f, -660.1f, 16.4f), 3f);
				HideModel("prop_gold_vault_gate_01", new Vector3(7.8f, -663.5f, 16.4f), 3f);
			}
			else if (id == "silthouse" && vi >= 0 && vi < SilTypes.Length)
			{

				if (SilIpls.TryGetValue(SilTypes[vi], out string[] ips))
					foreach (string ipl in ips)
						if (!Function.Call<bool>(Hash.IS_IPL_ACTIVE, ipl)) { Function.Call(Hash.REQUEST_IPL, ipl); iplAdded.Add(ipl); }
			}
			else if (id == "paleto")
			{

				HideModel("v_ilev_cbankvaulgate01", new Vector3(-104.81f, 6473.65f, 31.95f), 4f);
				HideModel("v_ilev_cbankvaulgate02", new Vector3(-106.47f, 6476.16f, 31.95f), 3f);
			}
			else if (id == "pacific")
			{
				HideModel("hei_v_ilev_bk_gate2_pris", new Vector3(257.4f, 220.2f, 106.45f), 6f);
				HideModel("hei_v_ilev_bk_gate_pris", new Vector3(257.4f, 220.2f, 106.45f), 6f);
				HideModel("hei_v_ilev_bk_safegate_pris", new Vector3(253.1f, 221.6f, 101.6f), 3f);
				HideModel("hei_v_ilev_bk_safegate_pris", new Vector3(260.9f, 216f, 101.6f), 3f);
			}
			else if (id == "humane")
			{
				HideModel("v_ilev_bl_shutter2", new Vector3(3628f, 3747f, 28f), 5f);
				HideModel("v_ilev_bl_shutter2", new Vector3(3621f, 3752f, 28f), 5f);
				Vector3 lab = new Vector3(3522.85f, 3707.97f, 19.99f);
				int ip = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, lab.X, lab.Y, lab.Z);
				if (ip != 0) BusinessKit.EnableOnce(ip, lab);
			}
			GssiLog.Write("city robbery: сцена подготовлена (" + id + "), скрыто моделей " + myHides.Count + ", IPL снято " + iplBack.Count);
		}
		catch (Exception ex) { GssiLog.Write("city robbery: подготовка сцены " + ex.Message); }
	}

	private static void ReleaseScene()
	{
		SceneEnd();
		foreach (var h in myHides) { try { Function.Call(Hash.REMOVE_MODEL_HIDE, h.p.X, h.p.Y, h.p.Z, h.r, h.h, false); } catch { } }
		myHides.Clear();
		foreach (string ipl in iplBack) { try { Function.Call(Hash.REQUEST_IPL, ipl); } catch { } }
		iplBack.Clear();
		foreach (string ipl in iplAdded) { try { Function.Call(Hash.REMOVE_IPL, ipl); } catch { } }
		iplAdded.Clear();
		foreach (Ped g in myGuards) { try { if (g != null && g.Exists()) g.Delete(); } catch { } }
		myGuards.Clear();
		guardSpawns = null;
		portals.Clear();
		ClearPath();
		StopAnim(true);
		HeistRun.FreeMode = false;
		sceneId = null;
		preSeen.Clear();
		launchBlockUntil = Game.GameTime + 6000;
	}

	private static void SweepDoors(int now)
	{
		if (now < sweepAt || HeistRun.Current == null) return;
		string id = HeistRun.Current.Id;
		if (id != "diamondjewel" && id != "gefangnis") return;
		sweepAt = now + 600;
		if (doorModels == null) doorModels = EntranceDoors.Select(n => new Model(n)).Where(m => m.IsInCdImage).ToArray();
		if (doorModels.Length == 0) return;
		Vector3 c = HeistRun.Current.Variants[0].Site;
		foreach (Prop p in World.GetNearbyProps(c, 28f, doorModels))
			if (p != null && p.Exists() && p.Position.DistanceTo(c) < 28f) { try { p.Delete(); } catch { } }
	}

	private static readonly List<Ped> myGuards = new List<Ped>();
	private static Vector3[] guardSpawns;
	private static bool[] guardMade;
	private static RelationshipGroup guardRel;
	private static bool guardRelMade;

	private static void StartGuards(string id)
	{
		guardSpawns = null;
		if (id == "pacific")
			guardSpawns = new[] { new Vector3(258f, 217.5f, 100.65f), new Vector3(252f, 220.5f, 100.65f), new Vector3(262f, 214.5f, 100.65f), new Vector3(241.5f, 214.5f, 106.45f), new Vector3(250f, 211.5f, 106.45f) };
		else if (id == "union")
			guardSpawns = new[] { new Vector3(4f, -662f, 15.15f), new Vector3(-3f, -665f, 15.15f), new Vector3(9f, -672f, 15.15f), new Vector3(-6f, -672f, 15.15f), new Vector3(12f, -665f, 15.15f), new Vector3(0f, -675f, 15.15f) };
		guardMade = guardSpawns == null ? null : new bool[guardSpawns.Length];
	}

	private static void TickGuards(Ped me, Vector3 pos, int now)
	{
		if (guardSpawns == null) return;
		if (!guardRelMade)
		{
			guardRelMade = true;
			guardRel = World.AddRelationshipGroup("GSSI_CITYROB_GUARDS");
			guardRel.SetRelationshipBetweenGroups(me.RelationshipGroup, Relationship.Neutral, true);
		}
		for (int i = 0; i < guardSpawns.Length; i++)
		{
			if (guardMade[i] || pos.DistanceTo(guardSpawns[i]) > 45f) continue;
			if (Math.Abs(pos.Z - guardSpawns[i].Z) > 12f) continue;

			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, guardSpawns[i].X, guardSpawns[i].Y, guardSpawns[i].Z);
			Model m = new Model("s_m_m_security_01");
			if (!m.IsLoaded) { Function.Call(Hash.REQUEST_MODEL, m.Hash); return; }
			Ped g = World.CreatePed(m, guardSpawns[i], rnd.Next(360));
			m.MarkAsNoLongerNeeded();
			guardMade[i] = true;
			if (g == null || !g.Exists()) { GssiLog.Write("city robbery: охрана " + sceneId + ": охранник " + (i + 1) + " не создан"); continue; }
			g.IsPersistent = true;
			g.RelationshipGroup = guardRel;
			g.Armor = 60;
			g.Accuracy = 35;
			g.Weapons.Give(sceneId == "union" ? WeaponHash.CarbineRifle : WeaponHash.Pistol, 500, true, true);
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, g, "WORLD_HUMAN_GUARD_STAND", 0, true);
			myGuards.Add(g);
			GssiLog.Write("city robbery: охрана " + sceneId + ": создано " + myGuards.Count + " из " + guardSpawns.Length);
			return;
		}
		bool alarm = Game.Player.WantedLevel > 0 || me.IsShooting;
		if (alarm) guardRel.SetRelationshipBetweenGroups(me.RelationshipGroup, Relationship.Hate, true);
		if (alarm && now >= guardThink)
		{
			guardThink = now + 2000;
			foreach (Ped g in myGuards)
				if (g != null && g.Exists() && !g.IsDead && !g.IsInCombat) Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, g, 60f, 0);
		}
	}

	private static int guardThink;

	private sealed class Mark { public Blip B; public string Key, Name; public bool Gray; }
	private static readonly List<Mark> marks = new List<Mark>();
	private static bool marksMade;
	private static int marksAt;

	private static void TickMarks(int now)
	{
		if (now < marksAt) return;
		marksAt = now + 10000;
		if (!marksMade)
		{
			marksMade = true;
			foreach (Heist h in HeistData.All)
			{
				if (Skip.Contains(h.Id) || Excluded.Contains(h.Id) || h.Special == FinaleSpecial.Atm) continue;
				for (int i = 0; i < h.Variants.Length; i++)
				{
					HeistVariant v = h.Variants[i];
					Vector3 at = h.Id == "casino" ? v.Site : SiteOf(h, v);
					if (at == Vector3.Zero) continue;
					Blip b = BlipReg.Make(at);
					b.Sprite = (BlipSprite)362;
					b.Scale = 0.65f;
					b.IsShortRange = true;
					b.Color = BlipColor.White;
					string nm = "Ограбление: " + h.Name + (h.Variants.Length > 1 ? " (" + v.Name + ")" : "");
					b.Name = nm;

					try { Function.Call(Hash.SET_BLIP_AS_MISSION_CREATOR_BLIP, b.Handle, true); } catch { }
					marks.Add(new Mark { B = b, Key = h.Id + "." + i, Name = nm });
				}
			}
			GssiLog.Write("city robbery: значков-масок " + marks.Count);
		}
		foreach (Mark m in marks)
		{
			if (m.B == null || !m.B.Exists()) continue;
			if (m.Key.StartsWith("silthouse.") && int.TryParse(m.Key.Substring(10), out int hi2)) { try { m.B.Alpha = SilOwned(hi2) ? 0 : 255; } catch { } }
			long until = Until(m.Key);
			bool gray = clock < until;
			if (gray == m.Gray && !gray) continue;
			m.Gray = gray;
			m.B.Color = gray ? BlipColor.Grey : BlipColor.White;
			m.B.Name = gray ? m.Name + " — пусто, вернётся через ~" + Math.Max(1, (until - clock) / 60000) + " мин" : m.Name;
		}
	}

	private static void ClearMarks()
	{
		foreach (Mark m in marks) { try { if (m.B != null && m.B.Exists()) m.B.Delete(); } catch { } }
		marks.Clear();
		marksMade = false;
	}

	private static Heist sceneHeist;
	private static HeistVariant sceneVar;
	private static bool sceneOn;
	private static int guardTick;
	private static bool[] doneB, doneL;
	private static string actLabel;
	private static int actFrom, actMs;
	private static Vector3 actAt;
	private static int actKind;
	private static int actIdx = -1;
	private static Action actCb;
	private static int actLast;
	private static bool alarmed, panicked;
	private static int alarmTime, armedSince, sceneThink, wantFixUntil, wantFixAt, wantLogAt;
	private static int alarmStars;
	private static string alarmName;
	private static int alarmStopAt;
	private static readonly List<Ped> civs = new List<Ped>();
	private static readonly List<(Vector3 pos, string kind, bool done)> civPts = new List<(Vector3, string, bool)>();
	private static readonly List<Ped> storeClerks = new List<Ped>();

	private static void SceneBegin(Heist one)
	{
		sceneHeist = one;
		sceneVar = one.Variants[0];
		sceneOn = true;
		doneB = new bool[sceneVar.Breaches.Length];
		doneL = new bool[sceneVar.Loot.Length];
		actKind = 0; actIdx = -1; alarmed = false; panicked = false; alarmTime = 0; armedSince = 0; wantFixUntil = 0; wantLogAt = 0;
		alarmName = null;
		alarmStars = one.Wanted;

		try
		{
			if (Game.MaxWantedLevel < 5) { GssiLog.Write("city robbery: MaxWantedLevel был " + Game.MaxWantedLevel + " — возвращаю 5"); Game.MaxWantedLevel = 5; }
			Function.Call(Hash.SET_CREATE_RANDOM_COPS, true);
			for (int d = 1; d <= 15; d++) Function.Call(Hash.ENABLE_DISPATCH_SERVICE, d, true);
		}
		catch { }
		BuildCivPoints(one, sceneVar);
		GssiLog.Write("city robbery: живая сцена — точек людей " + civPts.Count + ", звёзд при тревоге " + alarmStars);
	}

	private static void SceneEnd()
	{
		sceneOn = false;
		foreach (Ped p in civs) { try { if (p != null && p.Exists()) p.Delete(); } catch { } }
		civs.Clear();
		foreach (Ped p in storeClerks) { try { if (p != null && p.Exists()) p.Delete(); } catch { } }
		storeClerks.Clear();
		civPts.Clear();
		if (alarmName != null) { try { Function.Call(Hash.STOP_ALARM, alarmName, true); } catch { } alarmName = null; }
		actKind = 0;
		alarmed = false;
	}

	private static Vector3 Lerp(Vector3 a, Vector3 b, float t) => new Vector3(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);

	private static void BuildCivPoints(Heist one, HeistVariant v)
	{
		civPts.Clear();
		string id = one.Id;
		if (id == "fleeca" || id == "paleto" || id == "pacific")
		{
			Vector3 door = v.Site;
			float best = 60f;
			foreach (CityInteriors.Place pl in CityInteriors.Places)
			{
				if (pl.Kind != CityInteriors.PlaceKind.Bank) continue;
				float d = Flat(pl.Entrance, v.Site);
				if (d < best) { best = d; door = pl.Entrance; }
			}
			Vector3 vault = v.Breaches.Length > 0 ? v.Breaches[0].At : (v.Loot.Length > 0 ? v.Loot[0].At : v.Site);
			float z = id == "pacific" ? 106.7f : (v.Loot.Length > 0 ? v.Loot[0].At.Z + 0.7f : door.Z);
			if (id == "pacific") { door = new Vector3(231.6f, 216.2f, z); vault = new Vector3(257.4f, 220.2f, z); }
			Vector3 dir = new Vector3(vault.X - door.X, vault.Y - door.Y, 0f);
			float len = dir.Length();
			if (len < 3f) return;
			dir = dir / len;
			Vector3 side = new Vector3(-dir.Y, dir.X, 0f);
			Func<float, float, Vector3> at = (f, lat) => new Vector3(door.X + dir.X * len * f + side.X * lat, door.Y + dir.Y * len * f + side.Y * lat, z);
			civPts.Add((at(0.30f, -1.6f), "C", false));
			civPts.Add((at(0.38f, 1.4f), "C", false));
			civPts.Add((at(0.22f, 0.4f), "C", false));
			if (id == "pacific") civPts.Add((at(0.45f, -2.2f), "C", false));
			civPts.Add((at(0.62f, -0.8f), "T", false));
			civPts.Add((at(0.62f, 1.4f), "T", false));
		}
		else if (id == "jewel" && v.Loot.Length >= 15)
		{
			Vector3 c = Vector3.Zero;
			foreach (HeistLoot l in v.Loot) c += l.At;
			c = c / v.Loot.Length;
			c.Z = 37.4f;
			civPts.Add((new Vector3(v.Loot[1].At.X, v.Loot[1].At.Y, 37.4f) + (c - new Vector3(v.Loot[1].At.X, v.Loot[1].At.Y, 37.4f)) * 0.25f, "S", false));
			civPts.Add((new Vector3(v.Loot[12].At.X, v.Loot[12].At.Y, 37.4f) + (c - new Vector3(v.Loot[12].At.X, v.Loot[12].At.Y, 37.4f)) * 0.25f, "S", false));
			foreach (int i in new[] { 3, 8, 15 })
			{
				Vector3 q = new Vector3(v.Loot[i].At.X, v.Loot[i].At.Y, 37.4f);
				civPts.Add((q + (c - q) * 0.45f, "B", false));
			}
		}
		else if (id == "job247")
		{
			civPts.Add((v.Site, "K", false));
		}
	}

	private static string PickModel(params string[] names)
	{
		foreach (string n in names) { Model m = new Model(n); if (m.IsInCdImage) return n; }
		return "a_m_m_business_01";
	}

	private static void TickCivs(Ped me, Vector3 pos, int now)
	{
		for (int i = 0; i < civPts.Count; i++)
		{
			var cp = civPts[i];
			if (cp.done) continue;
			Vector3 at = cp.pos;
			if (pos.DistanceTo(at) > 28f && cp.kind != "K") continue;
			if (cp.kind == "K" && pos.DistanceTo(at) > 40f) continue;
			if (cp.kind != "K" && Math.Abs(pos.Z - at.Z) > 6f) continue;
			string model = cp.kind == "T" ? PickModel("u_m_m_bankman", "a_f_y_business_01") :
				cp.kind == "S" ? PickModel("s_f_y_shop_high", "s_f_m_shop_high", "a_f_y_business_01") :
				cp.kind == "K" ? PickModel("mp_m_shopkeep_01", "s_m_y_shop_mask") :
				PickModel("a_m_y_business_01", "a_f_y_business_02", "a_m_m_business_01", "a_f_m_business_02");
			Model m = new Model(model);
			if (!m.IsLoaded) { Function.Call(Hash.REQUEST_MODEL, m.Hash); return; }
			Vector3 spot = at;
			if (cp.kind == "K")
			{

				foreach (Ped q in World.GetNearbyPeds(at, 18f)) if (q != null && q.Exists() && !q.IsDead && q.IsHuman && !q.IsPlayer && q.Position.DistanceTo(at) < 14f && q.IsPersistent == false) { civPts[i] = (at, cp.kind, true); m.MarkAsNoLongerNeeded(); return; }
				Prop till = null;
				float bd = 20f;
				foreach (Model tm in new[] { new Model("prop_till_01"), new Model("prop_till_02"), new Model("prop_till_03") })
				{
					if (!tm.IsInCdImage) continue;
					foreach (Prop t in World.GetNearbyProps(at, 20f, tm)) { float d = t.Position.DistanceTo(at); if (d < bd) { bd = d; till = t; } }
				}
				if (till == null) { civPts[i] = (at, cp.kind, true); m.MarkAsNoLongerNeeded(); return; }
				Vector3 a = till.GetOffsetPosition(new Vector3(0f, 0.9f, 0f)), b = till.GetOffsetPosition(new Vector3(0f, -0.9f, 0f));
				spot = a.DistanceTo(pos) > b.DistanceTo(pos) ? a : b;
				spot.Z = till.Position.Z;
			}
			else
			{
				Vector3 safe;
				if (World.GetSafePositionForPed(at, out safe, GetSafePositionFlags.Default) && safe != Vector3.Zero && safe.DistanceTo(at) < 3f) spot = safe;
			}
			Ped ped = World.CreatePed(m, spot + new Vector3(0f, 0f, 0.3f), rnd.Next(360));
			m.MarkAsNoLongerNeeded();
			civPts[i] = (cp.pos, cp.kind, true);
			if (ped == null || !ped.Exists()) return;
			ped.IsPersistent = true;
			ped.BlockPermanentEvents = true;
			if (cp.kind == "T" || cp.kind == "S") Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, ped, "WORLD_HUMAN_CLIPBOARD", 0, true);
			else Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, ped, "WORLD_HUMAN_STAND_IMPATIENT", 0, true);
			if (cp.kind == "K") storeClerks.Add(ped); else civs.Add(ped);
			if (panicked) Panic(ped, me, i);
			return;
		}
	}

	private static void Panic(Ped p, Ped me, int i)
	{
		try
		{
			if (p == null || !p.Exists() || p.IsDead) return;
			p.BlockPermanentEvents = false;
			p.Task.ClearAll();
			if (i % 3 == 0) Function.Call(Hash.TASK_HANDS_UP, p, 15000, me, -1, false);
			else if (i % 3 == 1) Function.Call(Hash.TASK_COWER, p, 15000);
			else p.Task.ReactAndFlee(me);
		}
		catch { }
	}

	private static void PanicAll(Ped me)
	{
		if (panicked) return;
		panicked = true;
		int i = 0;
		foreach (Ped p in civs.Concat(storeClerks).ToList()) Panic(p, me, i++);
		int n = 0;
		foreach (Ped q in World.GetNearbyPeds(me.Position, 25f))
		{
			if (q == null || !q.Exists() || q == me || q.IsDead || q.IsPlayer || !q.IsHuman || civs.Contains(q) || storeClerks.Contains(q)) continue;
			if (n++ < 8) q.Task.ReactAndFlee(me);
		}
	}

	private static string AlarmFor(string id) => id == "jewel" || id == "diamondjewel" ? "JEWEL_STORE_HEIST_ALARMS" : "PALETO_BAY_SCORE_ALARM";

	private static void RaiseAlarmNow(string why, Ped me)
	{
		if (alarmed || sceneHeist == null) return;
		alarmed = true;
		alarmTime = Game.GameTime;
		PanicAll(me);
		int stars = sceneHeist.Wanted;
		if (stars > 0)
		{
			if (Game.MaxWantedLevel < stars) Game.MaxWantedLevel = 5;
			Game.Player.WantedLevel = stars;
			Function.Call(Hash.SET_PLAYER_WANTED_LEVEL_NOW, Game.Player, false);
		}
		wantFixUntil = Game.GameTime + 10000;
		wantFixAt = Game.GameTime + 1500;
		wantLogAt = Game.GameTime + 700;
		alarmStars = stars;
		alarmName = AlarmFor(sceneHeist.Id);
		alarmStopAt = Game.GameTime + 45000;
		Function.Call(Hash.PREPARE_ALARM, alarmName);

		try
		{
			RelationshipGroup g = World.AddRelationshipGroup("GSSI_HEIST_GUARDS");
			g.SetRelationshipBetweenGroups(me.RelationshipGroup, Relationship.Hate, true);
			foreach (Ped q in World.GetNearbyPeds(me.Position, 80f))
				if (q != null && q.Exists() && !q.IsDead && !q.IsPlayer && q.RelationshipGroup == g) Function.Call(Hash.TASK_COMBAT_HATED_TARGETS_AROUND_PED, q, 80f, 0);
		}
		catch { }
		Audio.PlaySoundFrontend("Beep_Red", "DLC_HEIST_HACKING_SNAKE_SOUNDS");
		Notification.PostTicker("~r~Сработала сигнализация~s~ — полиция едет.", true);
		GssiLog.Write("city robbery: тревога: " + why + ", звёзд поставлено " + stars);
	}

	private static bool Witness(Ped me, Vector3 pos)
	{
		foreach (Ped q in civs.Concat(storeClerks))
			if (q != null && q.Exists() && !q.IsDead && q.Position.DistanceTo(pos) < 30f && Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, q, me, 17)) return true;
		foreach (Ped q in World.GetNearbyPeds(pos, 22f))
			if (q != null && q.Exists() && !q.IsDead && !q.IsPlayer && q != me && q.IsHuman && !q.IsInVehicle() && Function.Call<bool>(Hash.HAS_ENTITY_CLEAR_LOS_TO_ENTITY, q, me, 17)) return true;
		return false;
	}

	private static void TickScene(Ped me, Vector3 pos, int now)
	{
		if (!sceneOn || sceneHeist == null) return;
		Vector3 site = SiteOf(sceneHeist, sceneVar);
		TickCivs(me, pos, now);
		TickActionBar(me, pos, now);

		if (alarmName != null)
		{
			if (now >= alarmStopAt) { Function.Call(Hash.STOP_ALARM, alarmName, true); alarmName = null; }
			else if (alarmed && Function.Call<bool>(Hash.PREPARE_ALARM, alarmName) && !Function.Call<bool>(Hash.IS_ALARM_PLAYING, alarmName)) Function.Call(Hash.START_ALARM, alarmName, true);
		}

		if (alarmed)
		{
			if (wantLogAt > 0 && now >= wantLogAt)
			{
				wantLogAt = 0;
				GssiLog.Write("city robbery: тревога: звёзд поставлено " + alarmStars + ", фактически " + Game.Player.WantedLevel + " (максимум " + Game.MaxWantedLevel + ")");
			}
			if (now < wantFixUntil && now >= wantFixAt && Game.Player.WantedLevel < alarmStars)
			{
				wantFixAt = now + 1500;
				GssiLog.Write("city robbery: розыск сброшен другим модулем (" + Game.Player.WantedLevel + " из " + alarmStars + "), ставлю снова");
				if (Game.MaxWantedLevel < alarmStars) Game.MaxWantedLevel = 5;
				Game.Player.WantedLevel = alarmStars;
			}
		}
		if (alarmed || now < sceneThink) return;
		sceneThink = now + 300;
		if (Flat(pos, site) > 60f && !sceneNear(pos)) return;

		if (Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) == 0) { armedSince = 0; return; }

		if (me.IsShooting) { RaiseAlarmNow("выстрел", me); return; }

		bool armed = me.Weapons.Current != null && me.Weapons.Current.Hash != WeaponHash.Unarmed && Function.Call<bool>(Hash.IS_PED_ARMED, me, 4);
		if (armed && now < graceUntil) { armedSince = 0; }
		else if (armed && Witness(me, pos))
		{
			if (armedSince == 0) { armedSince = now; PanicAll(me); }
			else if (now - armedSince >= 2500) RaiseAlarmNow("оружие на виду", me);
		}
		else if (!armed) armedSince = 0;
	}

	private static bool sceneNear(Vector3 pos)
	{
		if (mineNear == null) return false;
		foreach (Vector3 p in mineNear) if (Flat(pos, p) < 60f) return true;
		return false;
	}

	internal static void CustomAction(string label, int ms, Vector3 at, Action done)
	{
		if (actKind != 0) return;
		Ped me = Game.Player.Character;
		BeginBar(3, -1, label, ms, me.Position, Game.GameTime);
		actAt = at; actCb = done;
		StartAnim(me, 1, "пульт", null, at, ms);
		RaiseAlarmNow("начало вскрытия", me);
	}
	internal static bool CasinoBreachDone() { try { return doneB != null && doneB.Length > 0 && doneB[0]; } catch { return false; } }
	internal static void AlarmNow(string why) { try { if (sceneHeist != null) RaiseAlarmNow(why, Game.Player.Character); } catch { } }
	internal static void RescueToStreet(Vector3 to)
	{
		try { Ped me = Game.Player.Character; me.Velocity = Vector3.Zero; bool ok = MoveOutside(me, to); GssiLog.Write("city robbery: спасение на улицу " + to + " — " + (ok ? "готово" : "не вышло")); } catch (Exception ex) { GssiLog.Write("city robbery: спасение " + ex.Message); }
	}
	internal static int LootTaken() { try { return fLoot != null ? (int)fLoot.GetValue(null) : 0; } catch { return 0; } }
	internal static bool CasinoSceneOn() { return mineRun && sceneId == "casino" && sceneOn; }
	private static void TickActionBar(Ped me, Vector3 pos, int now)
	{
		if (actKind != 0)
		{
			int el = now - actFrom;
			if (me.IsDead || me.IsRagdoll || me.Position.DistanceTo(actAt) > 2.8f) { actKind = 0; StopAnim(true); return; }
			TickAnim(me, now);
			if (el >= actMs)
			{
				if (actKind == 1 && actIdx >= 0 && actIdx < doneB.Length) doneB[actIdx] = true;
				if (actKind == 2 && actIdx >= 0 && actIdx < doneL.Length) doneL[actIdx] = true;
				if (actKind == 3 && actCb != null) { try { actCb(); } catch { } actCb = null; }
				Notification.PostTicker("~g~Готово:~s~ " + actLabel + (actKind == 2 ? ". Деньги — когда уйдёте от места без розыска." : ""), false);
				actKind = 0;
				StopAnim(false);
				return;
			}
			int pct = Math.Min(100, el * 100 / Math.Max(1, actMs));
			DrawBar(actLabel + " " + pct + "%", pct / 100f);
			return;
		}
		if (!Game.IsControlJustPressed(GTA.Control.Context) || me.IsInVehicle()) return;
		for (int i = 0; i < sceneVar.Breaches.Length; i++)
		{
			HeistBreach b = sceneVar.Breaches[i];
			if (doneB[i] || pos.DistanceTo(b.At) > 1.8f) continue;
			BeginBar(1, i, "Взлом: " + b.Label, b.Ms, pos, now);
			StartAnim(me, 1, b.Label, null, b.At, b.Ms);
			RaiseAlarmNow("начало вскрытия", me);
			return;
		}
		for (int i = 0; i < sceneVar.Loot.Length; i++)
		{
			HeistLoot l = sceneVar.Loot[i];
			if (doneL[i] || pos.DistanceTo(l.At) > 1.9f) continue;
			int ms = l.Model != null && HeistRun.LootMs.TryGetValue(l.Model, out int mm) ? mm : 3500;
			BeginBar(2, i, "Берём добычу", ms, pos, now);
			StartAnim(me, 2, "", l.Model == null ? "case" : l.Model, l.At, ms);
			return;
		}

		var models = HeistRun.LootMs.Keys.Select(k => new Model(k)).Where(m => m.IsInCdImage).ToArray();
		if (models.Length == 0) return;
		foreach (Prop p in World.GetNearbyProps(pos, 1.9f, models))
		{
			if (p == null || !p.Exists()) continue;
			string nm = HeistRun.LootMs.Keys.FirstOrDefault(k => Game.GenerateHash(k) == p.Model.Hash);
			int ms = nm != null ? HeistRun.LootMs[nm] : 4000;
			BeginBar(2, -1, "Берём добычу", ms, pos, now);
			StartAnim(me, 2, "", nm, p.Position, ms);
			return;
		}
	}

	private static string animDict, animLoop, animExit;
	private static int animLoopAt;
	private static bool animLooped;
	private static Prop animLaptop;

	private static bool Dict(string d)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, d);
		int until = Game.GameTime + 1200;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, d) && Game.GameTime < until) Script.Yield();
		return Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, d);
	}

	private static void Face(Ped me, Vector3 at)
	{
		float h = (float)(Math.Atan2(-(at.X - me.Position.X), at.Y - me.Position.Y) * 180.0 / Math.PI);
		me.Heading = h;
	}

	private static void StartAnim(Ped me, int kind, string label, string lootModel, Vector3 at, int ms)
	{
		try
		{
			StopAnim(true);
			Face(me, at);
			string l = (label ?? "").ToLowerInvariant();
			animLoopAt = Game.GameTime;
			animLooped = false;
			string dict, first, loop = null, exit = null;
			if (kind == 1)
			{
				bool hack = l.Contains("пульт") || l.Contains("сканер") || l.Contains("панел") || l.Contains("терминал");
				if (hack) { dict = "anim@heists@ornate_bank@hack"; first = "hack_enter"; loop = "hack_loop"; exit = "hack_exit"; }
				else { dict = "anim@heists@ornate_bank@thermal_charge"; first = "thermal_charge"; }
			}
			else if (lootModel == "case") { dict = "missheist_jewel"; first = "smash_case_e"; }
			else { dict = "anim@heists@ornate_bank@grab_cash"; first = "intro"; loop = "grab"; exit = "exit"; }
			if (!Dict(dict)) { GssiLog.Write("city robbery: анимация " + dict + " не загрузилась — без неё"); return; }
			animDict = dict; animLoop = loop; animExit = exit;
			Function.Call(Hash.TASK_PLAY_ANIM, me.Handle, dict, first, 8f, -8f, loop != null ? Math.Max(1500, (int)(Function.Call<float>(Hash.GET_ANIM_DURATION, dict, first) * 1000f)) : ms, 0, 0f, false, false, false);
			if (first == "hack_enter")
			{
				Model lm = new Model("hei_prop_hst_laptop");
				if (lm.IsInCdImage && lm.Request(1500))
				{
					animLaptop = World.CreateProp(lm, me.Position + me.ForwardVector * 0.5f, false, false);
					if (animLaptop != null && animLaptop.Exists())
					{
						animLaptop.IsCollisionEnabled = false;
						Function.Call(Hash.PLAY_ENTITY_ANIM, animLaptop.Handle, "hack_enter_laptop", dict, 1000f, false, true, false, 0f, 0);
					}
				}
			}
		}
		catch (Exception ex) { GssiLog.Write("city robbery: анимация " + ex.Message); }
	}

	private static void TickAnim(Ped me, int now)
	{
		if (animDict == null || animLoop == null || animLooped) return;
		if (!Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, me.Handle, animDict, animLoop == "grab" ? "intro" : "hack_enter", 3))
		{
			animLooped = true;
			Function.Call(Hash.TASK_PLAY_ANIM, me.Handle, animDict, animLoop, 4f, -4f, -1, 1, 0f, false, false, false);
			if (animLaptop != null && animLaptop.Exists())
				Function.Call(Hash.PLAY_ENTITY_ANIM, animLaptop.Handle, "hack_loop_laptop", animDict, 1000f, true, false, false, 0f, 0);
		}
	}

	private static void StopAnim(bool hard)
	{
		try
		{
			Ped me = Game.Player.Character;
			if (animDict != null && me != null && me.Exists())
			{
				if (!hard && animExit != null && Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, animDict))
					Function.Call(Hash.TASK_PLAY_ANIM, me.Handle, animDict, animExit, 4f, -4f, 1200, 0, 0f, false, false, false);
				else me.Task.ClearAll();
			}
			if (animLaptop != null && animLaptop.Exists()) animLaptop.Delete();
		}
		catch { }
		animLaptop = null;
		animDict = animLoop = animExit = null;
	}

	private static void BeginBar(int kind, int idx, string label, int ms, Vector3 pos, int now)
	{
		actKind = kind; actIdx = idx; actLabel = label; actMs = ms; actFrom = now; actAt = pos;
	}

	private static void DrawBar(string text, float frac)
	{
		Function.Call(Hash.DRAW_RECT, 0.5f, 0.915f, 0.26f, 0.034f, 0, 0, 0, 170);
		Function.Call(Hash.DRAW_RECT, 0.5f - 0.125f + 0.125f * frac, 0.915f, 0.25f * frac, 0.022f, 242, 179, 76, 235);
		Function.Call(Hash.SET_TEXT_FONT, 4);
		Function.Call(Hash.SET_TEXT_SCALE, 0.0f, 0.36f);
		Function.Call(Hash.SET_TEXT_COLOUR, 255, 255, 255, 255);
		Function.Call(Hash.SET_TEXT_OUTLINE);
		Function.Call(Hash.SET_TEXT_CENTRE, true);
		Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "STRING");
		Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, text);
		Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, 0.5f, 0.878f, 0);
	}

	private static void TickTill(Ped me, Vector3 pos, int now)
	{
		if (tillAct)
		{
			if (me.Position.DistanceTo(tillPos) > 2.6f || me.IsRagdoll || me.IsInVehicle()) { Screen.ShowSubtitle("Прервано — подойдите ещё раз.", 2000); me.Task.ClearAll(); tillAct = false; }
			else
			{
				int left = tillUntil - now;
				int pct = Math.Min(100, Math.Max(0, 100 - left * 100 / Math.Max(1, tillUntil - tillStart)));
				Screen.ShowSubtitle("Касса… " + pct + "%", 100);
				if (left <= 0) FinishTill(me);
			}
		}
		else if (now >= tillScanAt)
		{
			tillScanAt = now + 250;
			ScanTill(me, pos);
		}

		if (tillAlarmAt > 0 && now >= tillAlarmAt)
		{
			tillAlarmAt = 0;
			if (tillSilent && Flat(pos, tillAlarmFrom) > 120f) GssiLog.Write("city robbery: касса — ушли тихо, тревоги нет");
			else
			{
				if (Game.Player.WantedLevel < tillStars) Game.Player.WantedLevel = tillStars;
				Notification.PostTicker("~r~Тревога!~s~ Из магазина вызвали полицию.", false);
				GssiLog.Write("city robbery: касса — тревога, розыск " + tillStars);
			}
		}
	}

	private static void ScanTill(Ped me, Vector3 pos)
	{
		if (me.IsInVehicle() || me.IsRagdoll) return;
		if (tillModels == null)
			tillModels = new[] { "prop_till_01", "prop_till_02", "prop_till_03" }.Select(n => new Model(n)).Where(m => m.IsInCdImage).ToArray();
		if (tillModels.Length == 0) return;
		Prop best = null;
		float bd = 1.7f;
		foreach (Prop p in World.GetNearbyProps(pos, 2.5f, tillModels))
		{
			if (p == null || !p.Exists()) continue;
			float d = Flat(p.Position, pos);
			if (d < bd && Math.Abs(p.Position.Z - pos.Z) < 2.2f) { bd = d; best = p; }
		}
		tillProp = best;
		if (best == null) return;
		string key = "till." + (int)best.Position.X + "." + (int)best.Position.Y;
		if (clock < Until(key)) { GssiHint.Frame("Касса пуста — недавно обчищена."); return; }
		GssiHint.Frame("~INPUT_CONTEXT~ — взять деньги из кассы");
		if (Game.IsControlJustPressed(GTA.Control.Context)) StartTill(me, best, key);
	}

	private static void StartTill(Ped me, Prop till, string key)
	{
		tillAct = true;
		tillPos = me.Position;
		tillStart = Game.GameTime;
		tillUntil = tillStart + 3500;
		me.Task.TurnTo(till.Position, 500);
		Face(me, till.Position);

		if (Dict("oddjobs@shop_robbery@rob_till")) Function.Call(Hash.TASK_PLAY_ANIM, me.Handle, "oddjobs@shop_robbery@rob_till", "loop", 4f, -4f, 3500, 1, 0f, false, false, false);
		else if (Dict("anim@heists@ornate_bank@grab_cash")) Function.Call(Hash.TASK_PLAY_ANIM, me.Handle, "anim@heists@ornate_bank@grab_cash", "grab", 4f, -4f, 3500, 1, 0f, false, false, false);

		int witnesses = 0;
		foreach (Ped p in World.GetNearbyPeds(me.Position, 22f))
		{
			if (p == null || !p.Exists() || p == me || p.IsDead || p.IsInVehicle() || !p.IsHuman || p.IsPlayer) continue;
			witnesses++;
			if (witnesses <= 8) p.Task.ReactAndFlee(me);
		}
		tillSilent = witnesses == 0;
		tillStars = witnesses > 0 ? 2 : 1;
		tillAlarmFrom = me.Position;
		tillAlarmAt = Game.GameTime + (tillSilent ? 30000 : 5000);
		tillKey = key;
		GssiLog.Write("city robbery: касса начата (" + key + "), свидетелей " + witnesses);
	}

	private static string tillKey;

	private static void FinishTill(Ped me)
	{
		tillAct = false;
		me.Task.ClearAll();
		long v = rnd.Next(800, 3600);
		bagV += v;
		bagFrom = me.Position;
		if (tillKey != null) { SetUntil(tillKey, 2f); tillKey = null; }
		Changed();
		Audio.PlaySoundFrontend("PICKUP_DEFAULT", "HUD_FRONTEND_STANDARD_PICKUPS_SOUNDSET");
		GssiNotify.Job("Ограбление", "в сумке касса +$" + v.ToString("N0", CultureInfo.InvariantCulture) + " (всего $" + bagV.ToString("N0", CultureInfo.InvariantCulture) + "). Деньги — когда уйдёте на 300 м без розыска");
		GssiLog.Write("city robbery: касса взята $" + v + ", сумка $" + bagV);
	}

	private static void EndTill()
	{
		tillAct = false;
		tillProp = null;
	}

	private static void CashOut(Vector3 pos)
	{
		if (bagV <= 0 || Game.Player.WantedLevel > 0 || tillAct || tillAlarmAt > 0) return;
		if (Flat(pos, bagFrom) < 300f) return;
		long v = bagV;
		bagV = 0;
		GssiEconomy.Money += v;
		SetL("city.rob.total", L("city.rob.total") + v);
		Changed();
		GssiLog.Write("city robbery: сумка вывезена, $" + v + " на личный счёт");
		GssiNotify.Job("Ограбление", "добыча из касс продана +$" + v.ToString("N0", CultureInfo.InvariantCulture));
		Audio.PlaySoundFrontend("PICKUP_DEFAULT", "HUD_FRONTEND_STANDARD_PICKUPS_SOUNDSET");
	}
}
