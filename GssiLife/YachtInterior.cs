using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;

namespace GssiLife;

internal static class YachtInterior
{
	private const int RoleExitA = 1, RoleExitB = 2, RoleCentre = 3, RoleWalkIn = 6, RoleWardrobe = 40, RoleDoor = 93;
	private const int RoleEnterA = 388, RoleEnterB = 389, RoleInside = 397;
	private const int RoleBar = 130, RoleBarA = 133, RoleBarB = 134, RoleBartender = 440, RoleBarSpeaker = 421;

	private static readonly int[][] BedRoles =
	{
		new[] { 47, 50, 51 }, new[] { 612, 615, 616 },
		new[] { 343, 346, 347 }, new[] { 618, 621, 622 },
		new[] { 349, 352, 353 }, new[] { 624, 627, 628 }
	};
	private static readonly int[] ShowerTrigger = { 357, 358, 359 };
	private static readonly int[] ShowerWater = { 64, 362, 372 };
	private static readonly int[] ShowerSteam = { 65, 363, 373 };
	private static readonly int[] ShowerExit = { 110, 369, 379 };
	private static readonly int[] PartyRoles = { 550, 551, 552, 553 };

	private const string DoorModel = "APA_P_MP_YACHT_DOOR";
	private const string BartenderModel = "MP_F_BOATSTAFF_01";
	private const string BartenderDict = "anim@mini@yacht@bar@drink@IDLE_A";
	private const string WhiskyDict = "anim@safehouse@whisky";
	private const string ShowerDict = "mp_safehouseshower@male@";

	private static int loc = -1;
	private static bool dumped;
	private static Prop door;
	private static bool doorTried, barmanTried;
	private static Ped bartender;
	private static int doorCooldown;
	private static readonly PropertyTv tv = new PropertyTv();
	private static bool tvSearched;
	private static int tvTries, tvNextTry;
	private static ObjectPool poolField;
	private static ObjectPool Pool => poolField ?? (poolField = new ObjectPool());
	private static Wardrobe wardrobeField;
	private static Wardrobe WardrobeMenu => wardrobeField ?? (wardrobeField = new Wardrobe(Pool));

	internal static bool Busy => bedState != 0 || drinkScene >= 0 || showerState != 0 || (wardrobeField != null && wardrobeField.Visible);

	internal static bool Tick(PlayerState s, int l, int interiorId, bool interiorReady, bool busy, Action save)
	{
		Ped me = Game.Player.Character;
		if (l != loc) { if (loc >= 0) Drop(); loc = l; dumped = false; }
		if (!dumped && interiorReady) Dump();
		if (wardrobeField != null && wardrobeField.Visible)
		{
			Pool.Process();
			Game.DisableControlThisFrame(Control.Attack);
			return true;
		}
		if (bedState != 0) { BedRun(me, save); return true; }
		if (drinkScene >= 0) { DrinkRun(me); return true; }
		if (showerState != 0) { ShowerRun(me); return true; }
		if (!interiorReady) return false;

		int inside = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me);
		bool inYacht = inside != 0 && inside == interiorId;
		if (inYacht || me.Position.DistanceTo(Centre()) < 35f)
		{
			DoorProp();
			Bartender();
		}
		if (inYacht) TvTick(s, me, busy, save);
		if (busy || me.IsDead || me.IsInVehicle()) return false;

		if (Doors(me, inYacht, interiorId)) return true;
		if (!inYacht) return false;
		if (Wardrobe(me, s, save)) return true;
		if (Bar(me)) return true;
		if (Beds(me)) return true;
		if (Shower(me)) return true;
		return false;
	}

	private static Vector3 Centre()
	{
		return YachtWorld.Role(loc, RoleCentre, out Vector3 c, out _) ? c : YachtData.FramePos(loc);
	}

	private static void Dump()
	{
		dumped = true;
		int[] roles = { RoleExitA, RoleExitB, RoleCentre, RoleWalkIn, RoleWardrobe, RoleDoor, RoleEnterA, RoleEnterB, RoleInside, RoleBar, RoleBartender, 9, 47, 612, 343, 349, 357, 358, 359, 550 };
		string line = "";
		foreach (int r in roles)
		{
			line += YachtWorld.Role(loc, r, out Vector3 p, out Vector3 rot) ? " " + r + "=(" + p.X.ToString("0.00") + " " + p.Y.ToString("0.00") + " " + p.Z.ToString("0.00") + " h" + rot.Z.ToString("0") + ")" : " " + r + "=none";
		}
		GssiLog.Write("yacht int: loc " + loc + " roles" + line);

		if (Mid(RoleEnterA, RoleEnterB, out Vector3 e) && Mid(YachtData.RoleEnterB1, YachtData.RoleEnterB2, out Vector3 b))
		{
			GssiLog.Write("yacht int: cabin entry vs bridge entry distance " + e.DistanceTo(b).ToString("0.0") + " m");
		}
	}

	private static bool Mid(int r1, int r2, out Vector3 m)
	{
		m = Vector3.Zero;
		if (!YachtWorld.Role(loc, r1, out Vector3 a, out _) || !YachtWorld.Role(loc, r2, out Vector3 b, out _)) return false;
		m = (a + b) * 0.5f;
		return true;
	}

	private static bool InArea(Ped me, int r1, int r2, float w)
	{
		if (!YachtWorld.Role(loc, r1, out Vector3 a, out _) || !YachtWorld.Role(loc, r2, out Vector3 b, out _)) return false;
		return Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, me, a.X, a.Y, a.Z, b.X, b.Y, b.Z, w, false, true, 0);
	}

	private static string Text(string label, string fallback)
	{
		string t = Game.GetLocalizedString(label);
		return string.IsNullOrEmpty(t) || t == "NULL" ? fallback : t;
	}

	private static bool Doors(Ped me, bool inYacht, int interiorId)
	{
		if (Game.GameTime < doorCooldown) return false;
		if (!inYacht)
		{
			if (!Mid(RoleEnterA, RoleEnterB, out Vector3 m)) return false;
			float d = me.Position.DistanceTo(m);
			if (d < 20f) World.DrawMarker(MarkerType.Cylinder, m - new Vector3(0f, 0f, 0.95f), Vector3.Zero, Vector3.Zero, new Vector3(1.0f, 1.0f, 0.4f), System.Drawing.Color.FromArgb(140, 93, 182, 229));
			if (!InArea(me, RoleEnterA, RoleEnterB, 2f)) return false;
			GssiHint.Frame("~INPUT_CONTEXT~ — войти в каюты");
			if (Game.IsControlJustPressed(Control.Context)) Enter(interiorId);
			return true;
		}
		if (!Mid(RoleExitA, RoleExitB, out Vector3 x)) return false;
		if (me.Position.DistanceTo(x) < 15f) World.DrawMarker(MarkerType.Cylinder, x - new Vector3(0f, 0f, 0.95f), Vector3.Zero, Vector3.Zero, new Vector3(1.0f, 1.0f, 0.4f), System.Drawing.Color.FromArgb(150, 240, 200, 80));
		if (!InArea(me, RoleExitA, RoleExitB, 1.5f)) return false;
		GssiHint.Frame("~INPUT_CONTEXT~ — выйти на палубу");
		if (Game.IsControlJustPressed(Control.Context)) Exit();
		return true;
	}

	internal static bool Enter(int interiorId)
	{
		if (!InsidePoint(interiorId, out Vector3 p, out float h))
		{
			Notification.PostTicker("~r~Каюты яхты ещё не загрузились.~s~ Попробуйте ещё раз.", isImportant: false);
			return false;
		}
		Vector3 r = new Vector3(0f, 0f, h);
		doorCooldown = Game.GameTime + 2500;
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "PUSH", "DLC_APT_YACHT_DOOR_SOUNDS", true);
		bool ok = YachtWorld.Travel(p, r.Z, interiorId, false, loc);
		GssiLog.Write("yacht int: enter " + (ok ? "ok" : "failed") + " -> " + p);
		return ok;
	}

	private static void Exit()
	{
		doorCooldown = Game.GameTime + 2500;
		if (!YachtWorld.Role(loc, RoleInside, out Vector3 p, out Vector3 r))
		{
			Notification.PostTicker("~r~Выход на палубу не нашёлся.~s~", isImportant: false);
			return;
		}
		bool ok = YachtWorld.Travel(p, r.Z, 0, false, loc);
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "CLOSED", "DLC_APT_YACHT_DOOR_SOUNDS", true);
		GssiLog.Write("yacht int: exit " + (ok ? "ok" : "failed") + " -> " + p);
	}

	private static bool InsidePoint(int interiorId, out Vector3 at, out float heading)
	{
		at = Vector3.Zero;
		heading = 0f;
		if (!YachtWorld.Role(loc, RoleWalkIn, out Vector3 p, out Vector3 r)) return false;
		heading = r.Z;
		double rad = r.Z * Math.PI / 180.0;
		Vector3 fwd = new Vector3((float)-Math.Sin(rad), (float)Math.Cos(rad), 0f);
		Vector3[] tries = { p + fwd * 1.3f, p + fwd * 0.7f, p };
		foreach (Vector3 t in tries)
		{
			Vector3 c = t + new Vector3(0f, 0f, 1f);
			int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, c.X, c.Y, c.Z);
			GssiLog.Write("yacht int: inside try " + t + " interior " + id + " (yacht " + interiorId + ")");
			if (id != 0 && (interiorId == 0 || id == interiorId)) { at = t; return true; }
		}
		return false;
	}

	private static void DoorProp()
	{
		if (doorTried) return;
		doorTried = true;
		if (!YachtWorld.Role(loc, RoleDoor, out Vector3 p, out Vector3 r)) return;
		int h = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, p.X, p.Y, p.Z, 2f, Game.GenerateHash(DoorModel), false, false, false);
		if (h != 0) { GssiLog.Write("yacht int: door already in map"); return; }
		Model m = new Model(DoorModel);
		if (!m.IsInCdImage || !m.Request(2000)) { GssiLog.Write("yacht int: no door model"); return; }
		int d = Function.Call<int>(Hash.CREATE_OBJECT_NO_OFFSET, m.Hash, p.X, p.Y, p.Z, false, false, false);
		m.MarkAsNoLongerNeeded();
		if (d == 0) return;
		door = Entity.FromHandle(d) as Prop;
		Function.Call(Hash.SET_ENTITY_ROTATION, d, r.X, r.Y, r.Z, 2, true);
		Function.Call(Hash.FREEZE_ENTITY_POSITION, d, true);
		Function.Call(Hash.SET_ENTITY_INVINCIBLE, d, true);
		GssiLog.Write("yacht int: door placed at " + p);
	}

	private static void Bartender()
	{
		if (barmanTried) return;
		barmanTried = true;
		if (!YachtWorld.Role(loc, RoleBartender, out Vector3 p, out Vector3 r)) return;
		Model m = new Model(BartenderModel);
		if (!m.IsInCdImage || !m.Request(2000)) { GssiLog.Write("yacht int: no bartender model"); return; }
		Ped b = World.CreatePed(m, p, r.Z);
		m.MarkAsNoLongerNeeded();
		if (b == null) return;
		bartender = b;
		b.IsPersistent = true;
		b.IsInvincible = true;
		b.BlockPermanentEvents = true;
		b.CanRagdoll = false;
		Function.Call(Hash.SET_PED_DEFAULT_COMPONENT_VARIATION, b);
		Function.Call(Hash.SET_ENTITY_COORDS_NO_OFFSET, b, p.X, p.Y, p.Z, false, false, false);
		b.Heading = r.Z;
		b.IsPositionFrozen = true;
		Function.Call(Hash.REQUEST_ANIM_DICT, BartenderDict);
		int until = Game.GameTime + 1500;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, BartenderDict) && Game.GameTime < until) Script.Wait(0);
		if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, BartenderDict))
		{
			Function.Call(Hash.TASK_PLAY_ANIM, b, BartenderDict, "IDLE_A_BARTENDER", 1000f, -2f, -1, 1, 0f, false, false, false);
		}
		GssiLog.Write("yacht int: bartender at " + p);
	}

	private static bool Wardrobe(Ped me, PlayerState s, Action save)
	{
		if (!YachtWorld.Role(loc, RoleWardrobe, out Vector3 p, out _)) return false;
		if (me.Position.DistanceTo(p) > 1.3f || me.IsRunning) return false;
		GssiHint.Frame("~INPUT_CONTEXT~ Переодеться (гардероб)");
		if (Game.IsControlJustPressed(Control.Context))
		{
			WardrobeMenu.Open(s, save);
			GssiLog.Write("yacht int: wardrobe");
		}
		return true;
	}

	private static void TvTick(PlayerState s, Ped me, bool busy, Action save)
	{
		if (!tvSearched && Game.GameTime >= tvNextTry)
		{
			tvNextTry = Game.GameTime + 1000;
			tvTries++;
			bool ok = tv.Start(Centre(), 40f, "prop_tv_flat_michael", "prop_tv_flat_01_screen", "tvscreen", s, save, "yacht.tv");
			if (ok || tvTries >= 15) tvSearched = true;
		}
		tv.Tick(me, busy);
	}

	private static int drinkScene = -1;
	private static Prop bottle, tumbler;
	private static int drinks;
	private static int lastDrinkAt;

	private static bool Bar(Ped me)
	{
		if (!InArea(me, RoleBarA, RoleBarB, 1.2f) || me.IsRunning) return false;
		if (Game.GameTime - lastDrinkAt > 600000) drinks = 0;
		if (drinks >= 6)
		{
			GssiHint.Frame("Бармен: на сегодня хватит.");
			return true;
		}
		GssiHint.Frame(Text("SA_WHSKY", "~INPUT_CONTEXT~ Выпить виски"));
		if (Game.IsControlJustPressed(Control.Context)) StartDrink(me);
		return true;
	}

	private static void StartDrink(Ped me)
	{
		if (!YachtWorld.Role(loc, RoleBar, out Vector3 o, out Vector3 r)) return;
		Function.Call(Hash.REQUEST_ANIM_DICT, WhiskyDict);
		Model mb = new Model(OfficeAmenities.Decanter(0));
		Model mg = new Model(OfficeAmenities.Glass(0, true));
		int until = Game.GameTime + 3000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, WhiskyDict) && Game.GameTime < until) Script.Wait(0);
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, WhiskyDict) || !mb.Request(3000) || !mg.Request(3000))
		{
			GssiLog.Write("yacht int: bar assets not loaded");
			return;
		}
		bottle = World.CreateProp(mb, o, false, false);
		tumbler = World.CreateProp(mg, o, false, false);
		mb.MarkAsNoLongerNeeded();
		mg.MarkAsNoLongerNeeded();
		string clip = "drink_whisky_stage" + (Math.Min(drinks, 3) + 1);
		drinkScene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, o.X, o.Y, o.Z, 0f, 0f, r.Z, 2);
		Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, me, drinkScene, WhiskyDict, clip, 4f, -4f, 0, 0, 1148846080, 0);
		if (bottle != null) Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, bottle, drinkScene, clip + "_bottle", WhiskyDict, 4f, -4f, 0, 1148846080);
		if (tumbler != null) Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, tumbler, drinkScene, clip + "_tumbler", WhiskyDict, 4f, -4f, 0, 1148846080);
		GssiLog.Write("yacht int: bar " + clip);
	}

	private static void DrinkRun(Ped me)
	{
		Game.DisableControlThisFrame(Control.Attack);
		float ph = Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING, drinkScene) ? Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, drinkScene) : 1f;
		if (ph < 0.99f && !me.IsDead) return;
		me.Task.ClearAll();
		if (bottle != null && bottle.Exists()) bottle.Delete();
		if (tumbler != null && tumbler.Exists()) tumbler.Delete();
		bottle = tumbler = null;
		drinkScene = -1;
		drinks++;
		lastDrinkAt = Game.GameTime;
		if (drinks >= 3) Function.Call(Hash.SHAKE_GAMEPLAY_CAM, "DRUNK_SHAKE", 0.4f + 0.2f * (drinks - 3));
	}

	private sealed class BedSide
	{
		public Vector3 Origin, Rot;
		public string Dict, GetIn, Loop, GetOut;
		public int Bed;
	}

	private static int bedState;
	private static BedSide bedCur;
	private static int bedScene = -1, bedTimer;
	private static bool slept, bedControlOff;

	private static bool Beds(Ped me)
	{
		if (me.IsRunning || me.IsSprinting || Game.Player.WantedLevel != 0) return false;
		for (int i = 0; i < BedRoles.Length; i++)
		{
			if (!InArea(me, BedRoles[i][1], BedRoles[i][2], 2f)) continue;
			if (!YachtWorld.Role(loc, BedRoles[i][0], out Vector3 o, out Vector3 r)) continue;
			bool left = i % 2 == 0;
			GssiHint.Frame(Text("SA_BED_IN", "~INPUT_CONTEXT~ Лечь в кровать") + (i < 2 ? "~n~(спальня владельца — сон и сохранение)" : ""));
			if (Game.IsControlJustPressed(Control.Context))
			{
				BedStart(me, new BedSide
				{
					Origin = o,
					Rot = r,
					Bed = i / 2,
					Dict = left ? "anim@mp_bedmid@left_var_01" : "anim@mp_bedmid@right_var_01",
					GetIn = left ? "f_getin_l_bighouse" : "f_getin_r_bighouse",
					Loop = left ? "f_sleep_l_loop_bighouse" : "f_sleep_r_loop_bighouse",
					GetOut = left ? "f_getout_l_bighouse" : "f_getout_r_bighouse"
				});
			}
			return true;
		}
		return false;
	}

	private static void BedStart(Ped me, BedSide s)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, s.Dict);
		int until = Game.GameTime + 3000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, s.Dict) && Game.GameTime < until) Script.Wait(0);
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, s.Dict)) { GssiLog.Write("yacht int: bed dict not loaded " + s.Dict); return; }
		bedCur = s;
		slept = false;
		Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, false, 256);
		bedControlOff = true;
		Function.Call(Hash.SET_CURRENT_PED_WEAPON, me, (uint)WeaponHash.Unarmed, true);
		Function.Call((Hash)0x3D42B92563939375UL, "SAFEHOUSE ACTIVITY");
		Vector3 p = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_POSITION, s.Dict, s.GetIn, s.Origin.X, s.Origin.Y, s.Origin.Z, s.Rot.X, s.Rot.Y, s.Rot.Z, 0f, 2);
		Vector3 r = Function.Call<Vector3>(Hash.GET_ANIM_INITIAL_OFFSET_ROTATION, s.Dict, s.GetIn, s.Origin.X, s.Origin.Y, s.Origin.Z, s.Rot.X, s.Rot.Y, s.Rot.Z, 0f, 2);
		Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, me, p.X, p.Y, p.Z, 1f, 5000, r.Z, 0.05f);
		bedTimer = Game.GameTime + 5500;
		bedState = 2;
		GssiLog.Write("yacht int: bed " + s.Bed + " get in (" + s.Dict + ")");
	}

	private static int BedSceneStart(Ped me, string clip, float blendIn)
	{
		int sc = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, bedCur.Origin.X, bedCur.Origin.Y, bedCur.Origin.Z, bedCur.Rot.X, bedCur.Rot.Y, bedCur.Rot.Z, 2);
		Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, me, sc, bedCur.Dict, clip, blendIn, -2f, 261, 0, 1000f, 0);
		return sc;
	}

	private static void BedRun(Ped me, Action save)
	{
		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		Game.DisableControlThisFrame(Control.Attack);
		if (me.IsDead) { BedStop("dead"); return; }
		bool running = bedScene >= 0 && Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING, bedScene);
		float ph = running ? Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, bedScene) : 1f;
		switch (bedState)
		{
			case 2:
				if (Function.Call<int>(Hash.GET_SCRIPT_TASK_STATUS, me, 2106541073) == 7 || Game.GameTime > bedTimer)
				{
					bedScene = BedSceneStart(me, bedCur.GetIn, 4f);
					bedState = 4;
				}
				break;
			case 4:
				if (ph > 0.9f)
				{
					bedScene = BedSceneStart(me, bedCur.Loop, 8f);
					Function.Call(Hash.SET_SYNCHRONIZED_SCENE_LOOPED, bedScene, true);
					bedTimer = Game.GameTime;
					bedState = 6;
				}
				break;
			case 6:
				GssiHint.Frame(Text("SA_BED_OUT", "~INPUT_SCRIPT_RUP~ Встать с кровати"));
				if (!slept && Game.GameTime - bedTimer > 4000) Sleep(me, save);
				if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 222))
				{
					bedScene = BedSceneStart(me, bedCur.GetOut, 2f);
					bedState = 9;
				}
				break;
			case 9:
				if (!running || ph >= 0.99f || Function.Call<bool>(Hash.HAS_ANIM_EVENT_FIRED, me, Game.GenerateHash("BREAK_OUT"))) BedStop("done");
				break;
		}
	}

	private static void Sleep(Ped me, Action save)
	{
		slept = true;
		GTA.UI.Screen.FadeOut(800);
		Script.Wait(900);
		World.CurrentTimeOfDay = World.CurrentTimeOfDay.Add(TimeSpan.FromHours(6.0));
		me.Health = me.MaxHealth;
		bool master = bedCur != null && bedCur.Bed == 0;
		if (master)
		{
			try { save?.Invoke(); } catch (Exception ex) { GssiLog.Write("yacht int: save " + ex.Message); }
			Function.Call(Hash.DO_AUTO_SAVE);
		}
		Script.Wait(500);
		GTA.UI.Screen.FadeIn(800);
		Notification.PostTicker(master ? "Вы отдохнули. ~g~Игра сохранена.~s~" : "Вы отдохнули.", isImportant: true);
		GssiLog.Write("yacht int: slept +6h" + (master ? ", saved" : ""));
	}

	private static void BedStop(string why)
	{
		Ped me = Game.Player.Character;
		if (me != null && me.Exists()) Function.Call(Hash.CLEAR_PED_TASKS, me.Handle);
		if (bedControlOff) { Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0); bedControlOff = false; }
		Function.Call((Hash)0x643ED62D5EA3BEBDUL);
		bedScene = -1;
		bedState = 0;
		GssiLog.Write("yacht int: bed end (" + why + ")");
	}

	private static int showerState, showerIdx, showerTimer, showerStart;
	private static int fxWater, fxSteam, showerSound = -1;
	private static bool showerControlOff;
	private static readonly int[] propIdx = new int[8], propTex = new int[8];

	private static bool Shower(Ped me)
	{
		Vector3 pos = me.Position;
		for (int i = 0; i < 3; i++)
		{
			if (!YachtWorld.Role(loc, ShowerTrigger[i], out Vector3 t, out _)) continue;
			if (new Vector2(pos.X - t.X, pos.Y - t.Y).Length() > 0.8f || Math.Abs(pos.Z - t.Z) > 1.6f) continue;
			GssiHint.Frame(Text("SA_SHWR_IN", "~INPUT_CONTEXT~ Принять душ"));
			if (Game.IsControlJustPressed(Control.Context)) ShowerStart(me, i);
			return true;
		}
		return false;
	}

	private static void ShowerStart(Ped me, int i)
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, ShowerDict);
		int until = Game.GameTime + 3000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, ShowerDict) && Game.GameTime < until) Script.Wait(0);
		showerIdx = i;
		Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, false, 256);
		showerControlOff = true;
		Function.Call(Hash.SET_CURRENT_PED_WEAPON, me, (uint)WeaponHash.Unarmed, true);
		Function.Call((Hash)0x3D42B92563939375UL, "SAFEHOUSE ACTIVITY");
		for (int k = 0; k < 8; k++)
		{
			propIdx[k] = Function.Call<int>(Hash.GET_PED_PROP_INDEX, me, k);
			propTex[k] = Function.Call<int>(Hash.GET_PED_PROP_TEXTURE_INDEX, me, k);
		}
		Function.Call(Hash.CLEAR_ALL_PED_PROPS, me);
		Function.Call(Hash.REQUEST_NAMED_PTFX_ASSET, "core");
		until = Game.GameTime + 2000;
		while (!Function.Call<bool>(Hash.HAS_NAMED_PTFX_ASSET_LOADED, "core") && Game.GameTime < until) Script.Wait(0);
		if (YachtWorld.Role(loc, ShowerWater[i], out Vector3 w, out Vector3 wr))
		{
			Function.Call(Hash.USE_PARTICLE_FX_ASSET, "core");
			fxWater = Function.Call<int>(Hash.START_PARTICLE_FX_LOOPED_AT_COORD, "ent_amb_shower", w.X, w.Y, w.Z, wr.X, wr.Y, wr.Z, 1f, false, false, false, true);
		}
		if (YachtWorld.Role(loc, ShowerSteam[i], out Vector3 st, out Vector3 sr))
		{
			Function.Call(Hash.USE_PARTICLE_FX_ASSET, "core");
			fxSteam = Function.Call<int>(Hash.START_PARTICLE_FX_LOOPED_AT_COORD, "ent_amb_shower_steam", st.X, st.Y, st.Z, sr.X, sr.Y, sr.Z, 1f, false, false, false, true);
		}
		showerSound = Function.Call<int>(Hash.GET_SOUND_ID);
		Function.Call(Hash.PLAY_SOUND_FROM_ENTITY, showerSound, "MP_APARTMENT_SHOWER_MASTER", me, 0, false, 0);
		if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, ShowerDict))
		{
			Function.Call(Hash.TASK_PLAY_ANIM, me, ShowerDict, "male_shower_idle_a", 4f, -4f, -1, 1, 0f, false, false, false);
		}
		showerStart = showerTimer = Game.GameTime;
		showerState = 1;
		GssiLog.Write("yacht int: shower " + i + " start (water " + fxWater + ")");
	}

	private static void ShowerRun(Ped me)
	{
		Game.DisableControlThisFrame(Control.Attack);
		if (me.IsDead) { ShowerEnd(me, false); return; }
		GssiHint.Frame(Text("SA_SHWR_OUT", "~INPUT_SCRIPT_RUP~ Выйти из душа"));
		if (Game.GameTime - showerTimer > 1500)
		{
			showerTimer = Game.GameTime;
			Function.Call(Hash.CLEAR_PED_BLOOD_DAMAGE, me);
			Function.Call(Hash.SET_PED_WETNESS_HEIGHT, me, 2f);
		}
		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, 222) || Game.GameTime - showerStart > 120000) ShowerEnd(me, true);
	}

	private static void ShowerEnd(Ped me, bool move)
	{
		if (fxWater != 0) Function.Call(Hash.STOP_PARTICLE_FX_LOOPED, fxWater, false);
		if (fxSteam != 0) Function.Call(Hash.STOP_PARTICLE_FX_LOOPED, fxSteam, false);
		fxWater = fxSteam = 0;
		if (showerSound >= 0) { Function.Call(Hash.STOP_SOUND, showerSound); Function.Call(Hash.RELEASE_SOUND_ID, showerSound); showerSound = -1; }
		if (me != null && me.Exists())
		{
			Function.Call(Hash.CLEAR_PED_TASKS, me.Handle);
			for (int k = 0; k < 8; k++)
			{
				if (propIdx[k] >= 0) Function.Call(Hash.SET_PED_PROP_INDEX, me, k, propIdx[k], Math.Max(0, propTex[k]), true);
			}
			Function.Call(Hash.CLEAR_PED_BLOOD_DAMAGE, me);
			Function.Call(Hash.CLEAR_PED_WETNESS, me);

			if (move && YachtWorld.Role(loc, ShowerExit[showerIdx], out Vector3 x, out Vector3 xr) && x.DistanceTo(me.Position) < 3f)
			{
				Function.Call(Hash.SET_ENTITY_COORDS, me, x.X, x.Y, x.Z, true, false, false, true);
				me.Heading = xr.Z;
			}
		}
		if (showerControlOff) { Function.Call(Hash.SET_PLAYER_CONTROL, Game.Player.Handle, true, 0); showerControlOff = false; }
		Function.Call((Hash)0x643ED62D5EA3BEBDUL);
		showerState = 0;
		GssiLog.Write("yacht int: shower end");
	}

	private static readonly string[] GuestModels = { "a_f_y_bevhills_04", "a_f_y_genhot_01", "a_f_y_scdressy_01", "a_f_y_bevhills_01", "a_m_y_bevhills_02", "a_m_y_vinewood_01", "a_m_y_hipster_01", "a_m_y_business_02" };
	private static readonly string[] GuestScenarios = { "WORLD_HUMAN_PARTYING", "WORLD_HUMAN_DRINKING", "WORLD_HUMAN_PARTYING", "WORLD_HUMAN_HANG_OUT_STREET" };

	private static readonly string[] Girls = { "a_f_y_beach_01", "a_f_m_beach_01", "a_f_y_bevhills_01", "a_f_y_genhot_01" };
	private static readonly string[] Guys = { "a_m_y_beach_01", "a_m_y_beach_02", "a_m_y_musclbeac_01" };

	private static readonly int[][] LifeSpots = { new[] { 5, 0 }, new[] { 16, 0 }, new[] { 8, 1 }, new[] { 9, 1 }, new[] { 10, 1 }, new[] { 11, 1 }, new[] { 2, 1 }, new[] { 0, 2 }, new[] { 1, 2 }, new[] { 17, 2 } };
	private const string DanceDict = "anim@amb@nightclub@dancers@crowddance_facedj@med_intensity";
	private static readonly List<Ped> life = new List<Ped>();
	private static bool lifeUp;
	private static int lifeLoc = -1, lifeTryAt;
	private static readonly List<Ped> guests = new List<Ped>();
	private static readonly List<Prop> speakers = new List<Prop>();
	private static Prop barSpeaker;
	private static int station = -1;
	private static readonly Random rng = new Random();

	internal static bool Party => station >= 0;

	internal static void LifeTick(int l, bool hullLoaded)
	{
		if (lifeUp && lifeLoc != l) LifeStop();
		if (lifeUp || !hullLoaded || Game.GameTime < lifeTryAt) return;
		lifeTryAt = Game.GameTime + 5000;
		Ped me = Game.Player.Character;
		if (me.IsDead || me.Position.DistanceTo(YachtData.FramePos(l)) > 150f) return;
		Vector3 probe = YachtData.FromFrame(l, new Vector3(0f, -30f, -2.4f));
		Function.Call(Hash.REQUEST_COLLISION_AT_COORD, probe.X, probe.Y, probe.Z);
		if (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me)) return;
		Function.Call(Hash.REQUEST_ANIM_DICT, DanceDict);
		int until = Game.GameTime + 1500;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, DanceDict) && Game.GameTime < until) Script.Wait(0);
		lifeLoc = l;
		lifeUp = true;
		float fh = YachtData.FrameHeading(l);
		foreach (int[] s in LifeSpots)
		{
			if (life.Count >= 12) break;
			if (s[1] == 0)
			{

				for (int k = 0; k < 2 && life.Count < 12; k++)
				{
					Ped p = SpawnDeck(l, s[0], new Vector3(k == 0 ? -0.55f : 0.55f, 0f, 0f), k == 0 ? Girls[rng.Next(Girls.Length)] : Guys[rng.Next(Guys.Length)], life);
					if (p != null) Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p, k == 0 ? "WORLD_HUMAN_SUNBATHE_BACK" : "WORLD_HUMAN_SUNBATHE", 0, true);
				}
			}
			else if (s[1] == 1)
			{
				Ped p = SpawnDeck(l, s[0], Vector3.Zero, Girls[rng.Next(Girls.Length)], life);
				if (p != null) Dance(p, fh);
			}
			else
			{
				Ped p = SpawnDeck(l, s[0], Vector3.Zero, rng.Next(2) == 0 ? Girls[rng.Next(Girls.Length)] : Guys[rng.Next(Guys.Length)], life);
				if (p != null) Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p, rng.Next(2) == 0 ? "WORLD_HUMAN_DRINKING" : "WORLD_HUMAN_HANG_OUT_STREET", 0, true);
			}
		}
		EnsureSpeakers(l);
		MusicOn(MansionParty.Stations[0], 2);
		GssiLog.Write("yacht int: life on loc " + l + ", people " + life.Count + ", speakers " + speakers.Count);
	}

	private static void Dance(Ped p, float heading)
	{
		string clip = "mi_dance_facedj_" + new[] { 9, 11, 13, 15, 17 }[rng.Next(5)].ToString("00") + "_v" + (1 + rng.Next(2)) + "_female^" + (1 + rng.Next(6));
		if (Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, DanceDict) && Function.Call<float>(Hash.GET_ANIM_DURATION, DanceDict, clip) > 0f)
		{
			p.Heading = heading + rng.Next(-60, 60);
			Function.Call(Hash.TASK_PLAY_ANIM, p, DanceDict, clip, 8f, -8f, -1, 1, 0f, false, false, false);
		}
		else
		{
			Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p, "WORLD_HUMAN_PARTYING", 0, true);
		}
	}

	private static Ped SpawnDeck(int l, int i, Vector3 shift, string model, List<Ped> into)
	{
		float[] t = YachtData.DeckSpawn;
		if (i < 0 || i * 4 + 3 >= t.Length) return null;
		Vector3 a = YachtData.FromFrame(l, new Vector3(t[i * 4], t[i * 4 + 1], t[i * 4 + 2]) + shift);
		OutputArgument g = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, a.X, a.Y, a.Z + 1.2f, g, false, false)) return null;
		float z = g.GetResult<float>();
		if (Math.Abs(z - a.Z) > 1.0f) return null;
		Model m = new Model(model);
		if (!m.IsInCdImage || !m.Request(3000)) return null;
		Ped p = World.CreatePed(m, new Vector3(a.X, a.Y, z + 1.0f), t[i * 4 + 3] + YachtData.FrameHeading(l));
		m.MarkAsNoLongerNeeded();
		if (p == null) return null;
		p.IsPersistent = true;
		p.BlockPermanentEvents = true;
		p.RelationshipGroup = Game.Player.Character.RelationshipGroup;
		Function.Call(Hash.SET_PED_CAN_BE_TARGETTED, p, false);
		Function.Call(Hash.SET_PED_RANDOM_COMPONENT_VARIATION, p, 0);
		into.Add(p);
		return p;
	}

	internal static void LifeStop()
	{
		if (!lifeUp && life.Count == 0) return;
		foreach (Ped p in life) if (p != null && p.Exists()) p.Delete();
		life.Clear();
		lifeUp = false;
		lifeLoc = -1;
		if (station < 0) MusicOff();
		GssiLog.Write("yacht int: life off");
	}

	internal static void PartyStart(int l)
	{
		if (station >= 0) PartyStop(true);
		if (!YachtWorld.HullLoaded(l)) { Notification.PostTicker("Капитан: яхта ещё не готова, попробуйте позже.", isImportant: false); return; }
		station = 0;
		float fh = YachtData.FrameHeading(l);
		int made = 0;
		int points = YachtData.DeckSpawn.Length / 4;
		for (int i = 0; i < 16; i++)
		{
			int k = (i * 7 + 3) % points;
			Vector3 shift = new Vector3((float)(rng.NextDouble() - 0.5) * 1.6f, (float)(rng.NextDouble() - 0.5) * 1.6f, 0f);
			bool girl = rng.Next(3) != 0;
			Ped p = SpawnDeck(l, k, shift, girl ? Girls[rng.Next(Girls.Length)] : GuestModels[rng.Next(GuestModels.Length)], guests);
			if (p == null) continue;
			if (girl) Dance(p, fh); else Function.Call(Hash.TASK_START_SCENARIO_IN_PLACE, p, GuestScenarios[rng.Next(GuestScenarios.Length)], 0, true);
			made++;
		}
		EnsureSpeakers(l);
		MusicOn(MansionParty.Stations[station], 4);
		GssiLog.Write("yacht int: party start loc " + l + ", guests " + made + ", speakers " + speakers.Count);
		Notification.PostTicker("~b~Капитан:~s~ вечеринка на палубе — ещё " + made + " гостей, музыка громче: " + MansionParty.StationNames[station] + ".", isImportant: true);
	}

	internal static void NextStation()
	{
		if (station < 0) return;
		station = (station + 1) % MansionParty.Stations.Length;
		MusicOn(MansionParty.Stations[station], 4);
		Notification.PostTicker("Музыка: " + MansionParty.StationNames[station], isImportant: false);
	}

	private static void EnsureSpeakers(int l)
	{
		if (speakers.Count > 0) return;
		Model m = new Model("PROP_BOOMBOX_01");
		if (!m.Request(2000)) return;
		for (int i = 0; i < PartyRoles.Length; i++)
		{
			if (!YachtWorld.Role(l, PartyRoles[i], out Vector3 p, out _)) continue;
			Prop b = Speaker(m, p);
			if (b == null) continue;
			Function.Call(Hash.LINK_STATIC_EMITTER_TO_ENTITY, "SE_DLC_APT_Yacht_Exterior_0" + (i + 1), b.Handle);
			speakers.Add(b);
		}
		if (barSpeaker == null && YachtWorld.Role(l, RoleBarSpeaker, out Vector3 bp, out _))
		{
			barSpeaker = Speaker(m, bp);
			if (barSpeaker != null) Function.Call(Hash.LINK_STATIC_EMITTER_TO_ENTITY, "SE_DLC_APT_Yacht_Bar", barSpeaker.Handle);
		}
		m.MarkAsNoLongerNeeded();
	}

	private static Prop Speaker(Model m, Vector3 p)
	{
		int h = Function.Call<int>(Hash.CREATE_OBJECT_NO_OFFSET, m.Hash, p.X, p.Y, p.Z, false, false, false);
		if (h == 0) return null;
		Prop b = Entity.FromHandle(h) as Prop;
		if (b == null) return null;
		b.IsVisible = false;
		Function.Call(Hash.SET_ENTITY_COLLISION, h, false, false);
		b.IsPositionFrozen = true;
		return b;
	}

	private static void MusicOn(string radio, int count)
	{
		for (int i = 0; i < 4; i++)
		{
			string e = "SE_DLC_APT_Yacht_Exterior_0" + (i + 1);
			bool on = i < count;
			if (on) Function.Call(Hash.SET_EMITTER_RADIO_STATION, e, radio);
			Function.Call(Hash.SET_STATIC_EMITTER_ENABLED, e, on);
		}
		if (count >= 4) Function.Call(Hash.SET_EMITTER_RADIO_STATION, "SE_DLC_APT_Yacht_Bar", radio);
		Function.Call(Hash.SET_STATIC_EMITTER_ENABLED, "SE_DLC_APT_Yacht_Bar", count >= 4);
	}

	private static void MusicOff()
	{
		for (int i = 0; i < 4; i++) Function.Call(Hash.SET_STATIC_EMITTER_ENABLED, "SE_DLC_APT_Yacht_Exterior_0" + (i + 1), false);
		Function.Call(Hash.SET_STATIC_EMITTER_ENABLED, "SE_DLC_APT_Yacht_Bar", false);
		foreach (Prop b in speakers) if (b != null && b.Exists()) b.Delete();
		speakers.Clear();
		if (barSpeaker != null && barSpeaker.Exists()) barSpeaker.Delete();
		barSpeaker = null;
	}

	internal static void PartyStop(bool quiet)
	{
		if (station < 0) return;
		foreach (Ped p in guests) if (p != null && p.Exists()) p.Delete();
		guests.Clear();
		station = -1;
		if (lifeUp) MusicOn(MansionParty.Stations[0], 2); else MusicOff();
		GssiLog.Write("yacht int: party stop");
		if (!quiet) Notification.PostTicker("~b~Капитан:~s~ вечеринка окончена, гостей отвезли на берег.", isImportant: true);
	}

	private static bool wasDead;
	private static int respawnAt;

	internal static bool Home(PlayerState s) => YachtCore.Get(s, "yacht.home", 0) == 1;

	internal static void HomeTick(PlayerState s)
	{
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		if (me.IsDead) { wasDead = true; respawnAt = 0; return; }
		if (!wasDead) return;
		if (Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) || Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS) || !Game.Player.CanControlCharacter) return;
		if (respawnAt == 0) { respawnAt = Game.GameTime + 2000; return; }
		if (Game.GameTime < respawnAt) return;
		wasDead = false;
		respawnAt = 0;
		if (!Home(s) || Function.Call<bool>(Hash.GET_MISSION_FLAG)) return;
		if (me.Position.DistanceTo(YachtData.FramePos(YachtCore.Location(s))) < 200f) return;
		GssiLog.Write("yacht int: respawn at home yacht");
		YachtWorld.GoAboard(s);
	}

	internal static void Drop()
	{
		if (bedState != 0) BedStop("drop");
		if (showerState != 0) ShowerEnd(Game.Player.Character, false);
		if (drinkScene >= 0)
		{
			Game.Player.Character.Task.ClearAll();
			if (bottle != null && bottle.Exists()) bottle.Delete();
			if (tumbler != null && tumbler.Exists()) tumbler.Delete();
			bottle = tumbler = null;
			drinkScene = -1;
		}
		if (wardrobeField != null && wardrobeField.Visible) wardrobeField.Close();
		PartyStop(true);
		LifeStop();
		MusicOff();
		tv.Stop();
		tvSearched = false;
		tvTries = 0;
		if (door != null && door.Exists()) door.Delete();
		door = null;
		doorTried = false;
		if (bartender != null && bartender.Exists()) bartender.Delete();
		bartender = null;
		barmanTried = false;
		loc = -1;
	}
}
