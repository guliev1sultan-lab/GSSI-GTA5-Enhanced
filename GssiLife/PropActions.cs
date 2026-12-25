using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Control = GTA.Control;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class PropActions
{
	internal static int BizAt;

	private enum K { Bed, Wardrobe, Shower, Tv, Drink, Bong, Cigar, Safe, Locker }

	private sealed class Def { public K Kind; public string Name; public int Hash; public string Screen; public string Rt; public float Radius = 1.6f; }

	private sealed class Item { public Def Def; public Vector3 Pos; public float Dist; }

	private sealed class Act { public string Label; public Action Run; public Act(string l, Action r) { Label = l; Run = r; } }

	private static readonly List<Def> defs = new List<Def>();
	private static bool built;
	private static readonly List<Item> near = new List<Item>();
	private static int curInterior, nextNear, nextFull, fullScans, lastFullCount = -1, nextTv, nextErr;
	private static readonly PropertyTv tv = new PropertyTv();
	private static bool tvOn;
	private static Wardrobe ward;
	private static int lockerNext;

	private static List<Act> menuActs;
	private static string menuTitle;
	private static Vector3 menuPos;
	private static int menuAt;
	private static readonly bool[] keyPrev = new bool[10];
	private static bool cancelPrev;
	private static int closedAt;

	private static int fadeStage, fadeUntil, holdMs;
	private static Action fadeAct;
	private static string fadeToast;

	private static int scenUntil, scenMinAt, drunkAddMs;
	private static string scenName;

	private static int drunkUntil;
	private static bool drunkApplied;
	private const string DrunkSet = "move_m@drunk@slightlydrunk";

	internal static bool Busy => fadeStage != 0 || scenName != null || menuActs != null || (ward != null && ward.Visible);

	private static string[] Beds = { "apa_mp_h_bed_double_08", "apa_mp_h_bed_double_09", "apa_mp_h_bed_wide_05", "apa_mp_h_bed_with_table_02", "apa_mp_h_bed_chestdrawer_02",
		"apa_mp_h_yacht_bed_01", "apa_mp_h_yacht_bed_02", "v_res_mbbed", "v_res_msonbed", "v_res_tre_bed1", "v_res_tre_bed2",
		"v_res_fh_bed", "v_res_fa_bed" };
	private static string[] Wardrobes = { "prop_wardrobe_door_01", "v_res_tre_wardrobe", "v_res_mbdresser", "v_res_fh_wardrobe", "v_res_fa_wardrobe" };

	private static string[] Showers = { "ex_p_mp_h_showerdoor_s", "apa_p_mp_h_showerdoor_s", "p_mp_showerdoor_s", "xs_prop_arena_showerdoor_s" };
	private static string[] Drinks = { "ba_prop_battle_decanter_01_s", "ba_prop_battle_decanter_02_s", "ba_prop_battle_decanter_03_s", "ex_p_ex_tumbler_01_s", "ex_p_ex_tumbler_02_s",
		"ex_p_ex_tumbler_03_s", "prop_whiskey_bottle", "prop_tequila_bottle", "prop_vodka_bottle", "prop_bottle_cognac", "prop_wine_red", "prop_wine_white", "prop_wine_rose", "prop_champ_closed" };
	private static string[] Cigars = { "prop_cigar_01", "prop_cigar_02", "prop_cigar_03", "prop_cigar_box_01" };
	private static string[] Lockers = { "prop_box_ammo04a", "prop_box_ammo03a_set", "prop_box_ammo03a", "prop_box_ammo02a", "prop_box_ammo01a", "prop_box_ammo07a", "ex_prop_crate_ammo_bc", "ex_prop_crate_ammo_sc" };

	private static readonly string[][] Tvs =
	{
		new[] { "prop_tv_flat_01", "prop_tv_flat_01_screen", "tvscreen" },
		new[] { "prop_tv_flat_michael", "prop_tv_flat_01_screen", "tvscreen" },
		new[] { "ex_prop_ex_tv_flat_01", "prop_tv_flat_01_screen", "tvscreen" },
		new[] { "prop_tv_flat_02", "prop_tv_flat_02", "tvscreen" },
		new[] { "prop_tv_flat_02b", "prop_tv_flat_02b", "tvscreen" },
		new[] { "prop_tv_06", "prop_tv_06", "tvscreen" },
		new[] { "prop_tv_03", "prop_tv_03_overlay", "tvscreen" },
		new[] { "sm_prop_smug_tv_flat_01", "sm_prop_smug_tv_flat_01", "tvscreen" },
		new[] { "xm_prop_x17_tv_flat_01", "xm_prop_x17_tv_flat_01", "tv_flat_01" },
		new[] { "sf_prop_sf_tv_flat_scr_01a", "sf_prop_sf_tv_flat_scr_01a", "tv_flat_scr_01a" },
		new[] { "ch_prop_ch_tv_rt_01a", "ch_prop_ch_tv_rt_01a", "ch_TV_RT_01a" },
		new[] { "vw_prop_vw_tv_rt_01a", "vw_prop_vw_tv_rt_01a", "TV_RT_01a" },
	};

	private static void Build()
	{
		built = true;
		int total = 0, ok = 0;
		void Add(K kind, string name, string screen = null, string rt = null, float radius = 1.6f)
		{
			total++;
			Model m = new Model(name);
			if (!m.IsInCdImage) return;
			ok++;
			defs.Add(new Def { Kind = kind, Name = name, Hash = Game.GenerateHash(name), Screen = screen, Rt = rt, Radius = radius });
		}
		foreach (string s in Beds) Add(K.Bed, s);
		foreach (string s in Wardrobes) Add(K.Wardrobe, s);
		foreach (string s in Showers) Add(K.Shower, s);
		foreach (string[] t in Tvs) Add(K.Tv, t[0], t[1], t[2], 3f);
		foreach (string s in Drinks) Add(K.Drink, s);
		Add(K.Bong, "prop_bong_01");
		foreach (string s in Cigars) Add(K.Cigar, s);
		foreach (string s in InteriorProps.Safes) Add(K.Safe, s);
		foreach (string s in Lockers) Add(K.Locker, s);
		GssiLog.Write("props: model table " + ok + " of " + total + " models exist in this game");
	}

	internal static void Fail(Exception ex)
	{
		if (Game.GameTime < nextErr) return;
		nextErr = Game.GameTime + 10000;
		GssiLog.Write("props: error " + ex.GetType().Name + ": " + ex.Message);
	}

	internal static void SleepCore(Ped player)
	{
		int h = Function.Call<int>(Hash.GET_CLOCK_HOURS);
		int m = Function.Call<int>(Hash.GET_CLOCK_MINUTES);
		Function.Call(Hash.SET_CLOCK_TIME, (h + 8) % 24, m, 0);
		player.Health = player.MaxHealth;
		Clean(player);
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
		GssiLog.Write("props: sleep +8h at " + ((h + 8) % 24) + ":" + m.ToString("00"));
	}

	private static void Clean(Ped p)
	{
		Function.Call(Hash.CLEAR_PED_BLOOD_DAMAGE, p.Handle);
		Function.Call(Hash.RESET_PED_VISIBLE_DAMAGE, p.Handle);
		Function.Call(Hash.CLEAR_PED_ENV_DIRT, p.Handle);
	}

	private static void Refill(Ped me)
	{
		int n = 0;
		foreach (WeaponHash h in Enum.GetValues(typeof(WeaponHash)))
		{
			if (h == WeaponHash.Unarmed || !me.Weapons.HasWeapon(h)) continue;
			Weapon w = me.Weapons[h];
			if (w.MaxAmmo > 0 && w.Ammo < w.MaxAmmo) { w.Ammo = w.MaxAmmo; n++; }
		}
		me.Armor = 100;
		Notification.PostTicker("~g~Оружейный ящик:~s~ патроны пополнены" + (n > 0 ? " (" + n + ")" : "") + ", броня полная", isImportant: false);
	}

	internal static void Tick()
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || me.IsDead) { if (curInterior != 0 || fadeStage != 0 || scenName != null) Leave(); EndDrunk(); return; }
		TickDrunk(me);
		if (TickBusy(me)) return;
		int interior = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle);
		if (interior == 0) { if (curInterior != 0) Leave(); return; }
		if (interior != curInterior) { Leave(); curInterior = interior; fullScans = 0; lastFullCount = -1; nextFull = 0; }
		PlayerState st = GssiLifeScript.Instance == null ? null : GssiLifeScript.Instance.StateForMenu;
		if (st == null) return;
		if (!built) Build();
		int now = Game.GameTime;
		if (fullScans < 2 && now >= nextFull) FullScan(me, interior);
		if (menuActs != null) { TickMenu(me); return; }
		bool blocked = me.IsInVehicle() || GssiHint.ModWindowOpen || InteriorProps.pool.AreAnyVisible || Game.IsCutsceneActive || now - closedAt < 600
			|| !Function.Call<bool>(Hash.IS_SCREEN_FADED_IN);
		if (now >= nextNear)
		{
			nextNear = now + 700;
			ScanNear(me, interior, st);
		}
		bool others = now - GssiHint.OtherAt < 400;
		bool nearItem = near.Count > 0 && !blocked && !others;
		if (tvOn)
		{
			GssiHint.Mine = true;
			try { tv.Tick(me, blocked || nearItem || others); } finally { GssiHint.Mine = false; }
		}
		if (!nearItem) return;
		Item it = near[0];
		if (it.Pos.DistanceTo(me.Position) > it.Def.Radius + 0.4f) return;
		List<Act> acts = ActionsOf(it, st, me);
		if (acts.Count == 0) return;
		GssiHint.Mine = true;
		try
		{
			if (acts.Count == 1) GssiHint.Frame("~INPUT_CONTEXT~ " + acts[0].Label);
			else GssiHint.Frame("~INPUT_CONTEXT~ " + Title(it, st));
		}
		finally { GssiHint.Mine = false; }
		if (!Game.IsControlJustPressed(Control.Context)) return;
		if (acts.Count == 1) { Log(acts[0].Label, it.Def.Name); acts[0].Run(); return; }
		menuActs = acts; menuTitle = Title(it, st); menuPos = it.Pos; menuAt = now;
		for (int i = 0; i < keyPrev.Length; i++) keyPrev[i] = true;
		cancelPrev = true;
		GssiLog.Write("props: menu " + it.Def.Name);
	}

	private static void Log(string action, string model) { GssiLog.Write("props: " + action + " " + model); }

	private static string WorldTag(int interior)
	{
		try
		{
			if (InteriorLife.PlayerIn("office")) return "office";
			if (InteriorLife.PlayerIn("agency")) return "agency";
			if (IsAt(interior, ClubhouseCatalog.InteriorProbes[0]) || IsAt(interior, ClubhouseCatalog.InteriorProbes[1])) return "clubhouse";
			if (IsAt(interior, HangarCatalog.Probe)) return "hangar";
			if (IsAt(interior, BunkerCatalog.Probe)) return "bunker";
		}
		catch { }
		return "int=" + interior;
	}

	private static bool IsAt(int interior, Vector3 p) { return interior != 0 && Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, p.X, p.Y, p.Z) == interior; }

	private static bool Served(K kind, int interior)
	{
		if (kind == K.Safe && Game.GameTime - BizAt < 400) return true;
		string w = WorldTag(interior);
		if (w == "office") return kind == K.Bed || kind == K.Shower || kind == K.Wardrobe || kind == K.Drink || kind == K.Tv || kind == K.Safe || kind == K.Locker;
		if (w == "clubhouse" || w == "hangar") return kind == K.Tv || kind == K.Locker;
		if (w == "bunker") return kind == K.Locker;
		return false;
	}

	private static void FullScan(Ped me, int interior)
	{
		fullScans++;
		nextFull = Game.GameTime + 6000;
		Vector3 p = me.Position;
		var found = new List<string>();
		var seen = new List<Vector3>();
		foreach (Def d in defs)
		{
			int h = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, p.X, p.Y, p.Z, 45f, d.Hash, false, false, false);
			if (h == 0) continue;
			Vector3 at = Function.Call<Vector3>(Hash.GET_ENTITY_COORDS, h, false);
			bool dup = false;
			foreach (Vector3 s in seen) if (s.DistanceTo(at) < 0.8f) { dup = true; break; }
			if (dup) continue;
			seen.Add(at);
			found.Add(d.Kind + ":" + d.Name + (Served(d.Kind, interior) ? "(свой)" : ""));
		}
		if (found.Count != lastFullCount)
		{
			lastFullCount = found.Count;
			GssiLog.Write("props: " + WorldTag(interior) + " found " + found.Count + " items" + (found.Count > 0 ? ": " + string.Join("; ", found) : ""));
		}
	}

	private static void ScanNear(Ped me, int interior, PlayerState st)
	{
		near.Clear();
		Vector3 p = me.Position;
		bool tvScan = !tvOn && Game.GameTime >= nextTv;
		foreach (Def d in defs)
		{
			if (d.Kind == K.Tv && !tvScan) continue;
			int h = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, p.X, p.Y, p.Z, d.Radius, d.Hash, false, false, false);
			if (h == 0) continue;
			Vector3 at = Function.Call<Vector3>(Hash.GET_ENTITY_COORDS, h, false);
			if (Served(d.Kind, interior)) continue;
			if (d.Kind == K.Tv) { StartTv(d, at, interior, st); continue; }
			near.Add(new Item { Def = d, Pos = at, Dist = at.DistanceTo(p) });
		}
		near.Sort((a, b) => a.Dist.CompareTo(b.Dist));
	}

	private static void StartTv(Def d, Vector3 at, int interior, PlayerState st)
	{
		nextTv = Game.GameTime + 20000;
		int overlay = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, at.X, at.Y, at.Z, 0.7f, Game.GenerateHash(d.Screen), false, false, false);
		if (overlay != 0 && d.Screen != d.Name) { GssiLog.Write("props: tv " + d.Name + " уже обслуживается (экран есть)"); return; }
		string key = "props.tv." + (int)at.X + "." + (int)at.Y + "." + (int)at.Z;
		bool ok = tv.Start(at, 2f, d.Name, d.Screen, d.Rt, st, () => { try { GssiLifeScript.Instance?.SaveNow(); } catch { } }, key);
		tvOn = ok;
		Log(ok ? "tv started" : "tv failed", d.Name);
	}

	private static string Title(Item it, PlayerState st)
	{
		if (it.Def.Kind == K.Safe) return "Сейф: $" + SafeBalance(st, it).ToString("N0");
		return Label(it.Def.Kind);
	}

	private static string Label(K k)
	{
		switch (k)
		{
			case K.Bed: return "Спать (+8 ч, сохранение)";
			case K.Wardrobe: return "Гардероб";
			case K.Shower: return "Принять душ";
			case K.Drink: return "Выпить";
			case K.Bong: return "Курить бонг";
			case K.Cigar: return "Выкурить сигару";
			case K.Safe: return "Сейф";
			case K.Locker: return "Оружейный ящик: патроны и броня";
		}
		return k.ToString();
	}

	private static List<Act> ActionsOf(Item it, PlayerState st, Ped me)
	{
		var l = new List<Act>();
		string model = it.Def.Name;
		switch (it.Def.Kind)
		{
			case K.Bed: l.Add(new Act(Label(K.Bed), () => StartFade(me, () => SleepCore(me), "~g~Выспались:~s~ прошло 8 часов, здоровье полное, мод сохранён", 1500))); break;
			case K.Shower: l.Add(new Act(Label(K.Shower), () => StartFade(me, () => Clean(me), "~b~Душ:~s~ кровь и грязь смыты", 2500))); break;
			case K.Wardrobe:
				l.Add(new Act(Label(K.Wardrobe), () =>
				{
					if (ward == null) ward = new Wardrobe(InteriorProps.pool);
					ward.Open(st, () => { try { GssiLifeScript.Instance?.SaveNow(); } catch { } });
				}));
				break;
			case K.Drink: l.Add(new Act(Label(K.Drink), () => StartScenario(me, "WORLD_HUMAN_DRINKING", 9000, 30000))); break;
			case K.Bong: l.Add(new Act(Label(K.Bong), () => StartScenario(me, "WORLD_HUMAN_SMOKING_POT", 12000, 60000))); break;
			case K.Cigar: l.Add(new Act(Label(K.Cigar), () => StartScenario(me, "WORLD_HUMAN_SMOKING", 10000, 15000))); break;
			case K.Locker:
				if (Game.GameTime < lockerNext) l.Add(new Act("Оружейный ящик: заправка будет через " + ((lockerNext - Game.GameTime) / 60000 + 1) + " мин", () => { }));
				else l.Add(new Act(Label(K.Locker) + " (бесплатно)", () => { lockerNext = Game.GameTime + 600000; Refill(me); }));
				break;
			case K.Safe:
				long bal = SafeBalance(st, it);
				long cash = GssiEconomy.Money;
				if (cash >= 10000) l.Add(new Act("Положить $10 000", () => SafeMove(st, it, 10000)));
				if (cash >= 100000) l.Add(new Act("Положить $100 000", () => SafeMove(st, it, 100000)));
				if (bal >= 10000) l.Add(new Act("Снять $10 000", () => SafeMove(st, it, -10000)));
				if (bal > 0) l.Add(new Act("Снять всё $" + bal.ToString("N0"), () => SafeMove(st, it, -bal)));
				if (l.Count == 0) l.Add(new Act("Сейф пуст", () => { }));
				break;
		}
		return l;
	}

	private static string SafeKey(Item it) { return "props.safe." + (int)it.Pos.X + "." + (int)it.Pos.Y + "." + (int)it.Pos.Z; }

	private static long SafeBalance(PlayerState st, Item it)
	{
		long v;
		return st.Data.TryGetValue(SafeKey(it), out string s) && long.TryParse(s, out v) ? v : 0;
	}

	private static void SafeMove(PlayerState st, Item it, long delta)
	{
		long bal = SafeBalance(st, it);
		if (delta > 0 && GssiEconomy.Money < delta) return;
		if (delta < 0 && bal < -delta) return;
		GssiEconomy.Money -= delta;
		st.Data[SafeKey(it)] = (bal + delta).ToString();
		try { GssiLifeScript.Instance?.SaveNow(); } catch { }
		Notification.PostTicker((delta > 0 ? "~g~В сейф:~s~ $" : "~g~Из сейфа:~s~ $") + Math.Abs(delta).ToString("N0") + ", в сейфе $" + (bal + delta).ToString("N0"), isImportant: false);
		Log(delta > 0 ? "safe put" : "safe take", it.Def.Name);
	}

	private static void CloseMenu()
	{
		menuActs = null;
		closedAt = Game.GameTime;
	}

	private static bool Edge(Keys k, int i)
	{
		bool d = Game.IsKeyPressed(k);
		bool r = d && !keyPrev[i];
		keyPrev[i] = d;
		return r;
	}

	private static void TickMenu(Ped me)
	{
		Game.DisableControlThisFrame(Control.FrontendPause);
		Game.DisableControlThisFrame(Control.FrontendPauseAlternate);
		if (me.IsInVehicle() || me.IsDead || me.Position.DistanceTo(menuPos) > 3f || Game.GameTime - menuAt > 60000) { CloseMenu(); return; }
		var sb = new System.Text.StringBuilder(menuTitle);
		for (int i = 0; i < menuActs.Count; i++) sb.Append("~n~").Append(i + 1).Append(" — ").Append(menuActs[i].Label);
		sb.Append("~n~~c~ПКМ / Backspace — закрыть");
		GssiHint.Mine = true;
		try { GssiHint.Menu(sb.ToString()); } finally { GssiHint.Mine = false; }
		bool cancel = Game.IsKeyPressed(Keys.RButton) || Game.IsKeyPressed(Keys.Back);
		bool cancelNow = cancel && !cancelPrev;
		cancelPrev = cancel;
		if (cancelNow) { CloseMenu(); return; }
		for (int n = 1; n <= 4 && n <= menuActs.Count; n++)
		{
			if (Edge((Keys)((int)Keys.D1 + n - 1), n) || Edge((Keys)((int)Keys.NumPad1 + n - 1), n + 4))
			{
				Act a = menuActs[n - 1];
				Log(a.Label, "menu");
				a.Run();
				CloseMenu();
				return;
			}
		}
	}

	private static bool Ready(Ped me)
	{
		return !me.IsInVehicle() && !me.IsInAir && !me.IsRagdoll && !me.IsSwimming && Function.Call<bool>(Hash.IS_SCREEN_FADED_IN) && Game.Player.CanControlCharacter;
	}

	private static void StartFade(Ped me, Action act, string toast, int hold)
	{
		if (!Ready(me)) return;
		fadeStage = 1; fadeAct = act; fadeToast = toast; holdMs = hold;
		fadeUntil = Game.GameTime + 3000;
		Game.Player.CanControlCharacter = false;
		Function.Call(Hash.DO_SCREEN_FADE_OUT, 800);
	}

	private static bool TickBusy(Ped me)
	{
		int now = Game.GameTime;
		if (fadeStage != 0)
		{
			if (fadeStage == 1 && (Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) || now > fadeUntil))
			{
				try { fadeAct(); } catch (Exception ex) { Fail(ex); }
				fadeStage = 2; fadeUntil = now + holdMs;
			}
			else if (fadeStage == 2 && now > fadeUntil)
			{
				Function.Call(Hash.DO_SCREEN_FADE_IN, 800);
				fadeStage = 3; fadeUntil = now + 3000;
			}
			else if (fadeStage == 3 && (Function.Call<bool>(Hash.IS_SCREEN_FADED_IN) || now > fadeUntil))
			{
				fadeStage = 0;
				Game.Player.CanControlCharacter = true;
				Notification.PostTicker(fadeToast, isImportant: false);
			}
			return true;
		}
		if (scenName != null)
		{
			bool move = Math.Abs(Game.GetControlValueNormalized(Control.MoveLeftRight)) > 0.4f || Math.Abs(Game.GetControlValueNormalized(Control.MoveUpDown)) > 0.4f;
			if (now > scenUntil || (now > scenMinAt && (move || me.IsInVehicle())))
			{
				me.Task.ClearAll();
				if (scenName != "WORLD_HUMAN_SMOKING") BeginDrunk(drunkAddMs);
				scenName = null;
			}
			return true;
		}
		return false;
	}

	private static void StartScenario(Ped me, string name, int ms, int drunkMs)
	{
		if (!Ready(me)) return;
		scenName = name;
		scenUntil = Game.GameTime + ms;
		scenMinAt = Game.GameTime + 2500;
		drunkAddMs = drunkMs;
		Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, me.Handle, name, 0, true);
	}

	private static void BeginDrunk(int addMs)
	{
		int now = Game.GameTime;
		drunkUntil = Math.Min(Math.Max(drunkUntil, now) + addMs, now + 120000);
		Function.Call(Hash.REQUEST_ANIM_SET, DrunkSet);
	}

	private static void TickDrunk(Ped me)
	{
		if (drunkUntil == 0) return;
		if (Game.GameTime > drunkUntil) { EndDrunk(); return; }
		if (!drunkApplied && Function.Call<bool>(Hash.HAS_ANIM_SET_LOADED, DrunkSet))
		{
			drunkApplied = true;
			Function.Call(Hash.SET_PED_MOVEMENT_CLIPSET, me.Handle, DrunkSet, 0.5f);
			Function.Call(Hash.SET_TIMECYCLE_MODIFIER, "Drunk");
			Function.Call(Hash.SET_TIMECYCLE_MODIFIER_STRENGTH, 0.6f);
			Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "DRUNK_SHAKE", 0.5f);
		}
	}

	private static void EndDrunk()
	{
		if (drunkUntil == 0 && !drunkApplied) return;
		drunkUntil = 0;
		if (!drunkApplied) return;
		drunkApplied = false;
		try
		{
			Ped me = Game.Player.Character;
			if (me != null && me.Exists()) Function.Call(Hash.RESET_PED_MOVEMENT_CLIPSET, me.Handle, 0.25f);
			Function.Call(Hash.CLEAR_TIMECYCLE_MODIFIER);
			Function.Call(Hash.STOP_GAMEPLAY_CAM_SHAKING, true);
		}
		catch { }
	}

	internal static void Leave()
	{
		near.Clear();
		curInterior = 0;
		menuActs = null;
		if (tvOn || fadeStage != 0 || scenName != null)
		{
			try { tv.Stop(); } catch { }
			tvOn = false;
			if (fadeStage == 1 || fadeStage == 2) Function.Call(Hash.DO_SCREEN_FADE_IN, 500);
			if (fadeStage != 0) { fadeStage = 0; Game.Player.CanControlCharacter = true; }
			if (scenName != null) { try { Game.Player.Character.Task.ClearAll(); } catch { } scenName = null; }
		}
		nextTv = 0;
	}
}
