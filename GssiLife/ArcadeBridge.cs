using System;
using GTA;
using GTA.Math;
using GTA.Native;

namespace GssiLife;

internal static class ArcadeBridge
{
	private static readonly Vector3 BasementHub = new Vector3(2715f, -365f, -55f);

	private static readonly Vector3 FloorReturn = new Vector3(2723.4f, -386.0f, -49f);
	private static readonly Vector3 BasementDoor = new Vector3(2723.4f, -386.0f, -49f);
	private static readonly Vector3 BasementArrive = new Vector3(2712.2998f, -367.3469f, -55.7809f);
	private static readonly Vector3 DoorStep = new Vector3(2727.1f, -370.8f, -48.5f);
	private static readonly Vector3 HallSpot = new Vector3(2727.25f, -375.4f, -47.39f);
	private static readonly Vector3 BasementStairs = new Vector3(2723.3f, -369.5f, -55f);
	private static readonly string[] FortuneModels = { "ch_prop_arcade_fortune_01a", "ch_prop_arcade_fortune_door_01a", "ch_prop_arcade_fortune_coin_01a", "ch_prop_arcade_fortune_card_01a", "ch_prop_arcade_fortune_01b" };
	private static PropertyDef lastDef;
	private static BusinessState lastBiz;
	private static bool loggedProps;
	private static bool fortuneLogged;
	private static int safeLogAt;
	private static bool doorOpen;
	private static int pinnedId;
	private static int mapLoc = -1;

	internal static bool Active => active;

	internal static void GoBasement()
	{
		if (!active || lastDef == null || lastBiz == null) return;
		Ped me = Game.Player.Character;
		if (InBasement(me)) return;
		SmallBusinesses.ArcadeBasement(lastDef, lastBiz);
		Move(me, BasementSpot(), 0f);
	}
	private static bool active;
	private static Vector3 basementArrive;
	private static bool arriveKnown;
	private static int nextFortuneScan;
	private static Vector3? fortune;
	private static int busyUntil;

	internal static bool InBasement(Ped me) => me.Position.Z < -51.5f && me.Position.DistanceTo(BasementHub) < 35f;

	internal static void Tick(PropertyDef def, BusinessState b, PlayerState state, Ped me, bool menuOpen, Action save)
	{

		if (lastDef != null && me.Position.Z < -70f && me.Position.Z > -150f && me.Position.DistanceTo2D(BasementHub) < 40f && Game.GameTime > busyUntil)
		{
			bool ready = PinBasement();
			GssiLog.Write("arcade: fell below basement at " + me.Position + " ready=" + ready + " — back to hall");

			Move(me, HallSpot, 180f);
			busyUntil = Game.GameTime + 5000;
			if (!ready) GTA.UI.Notification.PostTicker("~y~Подвал ещё загружается~s~ — попробуйте спуститься через пару секунд.", isImportant: true);
			return;
		}

		bool hq = HasBasement(state, b);

		if (hq && lastDef != null && me.Position.DistanceTo2D(BasementHub) < 40f && me.Position.Z < -40f) PinBasement();
		bool near = me.Position.DistanceTo(def.Probe) < 60f && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) != 0;
		if (!near)
		{
			if (active) Leave();
			return;
		}
		if (!active || mapLoc != b.Location)
		{
			mapLoc = b.Location;
			if (b.Location >= 0 && b.Location < def.Sites.Length) { InteriorMapFix.Resume(def.Sites[b.Location].Entrance); InteriorMapFix.PauseMapOnly = true; }
		}
		if (!active && hq) EnableBasementOnce();
		if (!active) GssiLog.Write("arcade: hall " + b.Location + (hq ? " (with basement)" : " (hall only, basement in another arcade)"));
		active = true;
		lastDef = def;
		lastBiz = b;
		SmallBusinesses.SkipArcadeFloor = true;
		if (Game.GameTime < busyUntil || menuOpen) return;
		if (!hq)
		{

			CloseBasement(me);
			HallSafe(def, b, state, me, save);
			return;
		}
		if (InBasement(me))
		{
			SmallBusinesses.ArcadeBasement(def, b);
		}
		else
		{

			PinBasement();
			SmallBusinesses.ArcadeBasement(def, b);
			if (Game.GameTime > nextFortuneScan)
			{
				nextFortuneScan = Game.GameTime + 1000;
				OpenBasement(me);
			}

			if (!basementOn && !me.IsInVehicle() && me.Position.Z > -51f && me.Position.DistanceTo2D(DoorStep) < 1.0f)
			{
				GssiLog.Write("arcade: door step -> basement");
				SmallBusinesses.ArcadeBasement(def, b);
				Move(me, BasementArrive, 0f);
				return;
			}

			if (def.SafeDoor != Vector3.Zero && me.Position.DistanceTo(def.SafeDoor) < 2f && Game.GameTime > safeLogAt)
			{
				safeLogAt = Game.GameTime + 3000;
				GssiLog.Write("arcade safe: dist " + me.Position.DistanceTo2D(def.SafeDoor).ToString("0.00") + " at=" + AtSafe(me, def.SafeDoor) + " money $" + BusinessBank.SafeOf(b.Id));
			}
			if (def.SafeDoor != Vector3.Zero && AtSafe(me, def.SafeDoor) && BusinessBank.SafeOf(b.Id) <= 0)
			{
				GssiHint.Frame("Сейф аркады пуст");
			}
			if (BusinessBank.SafeOf(b.Id) > 0 && def.SafeDoor != Vector3.Zero && AtSafe(me, def.SafeDoor))
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Забрать из сейфа $" + BusinessBank.SafeOf(b.Id).ToString("N0"));
				if (Game.IsControlJustPressed(Control.Context)) TakeSafe(state, b, save);
				return;
			}
		}

		try
		{
			def.Inside?.Invoke(state, b, me, save);
		}
		catch (Exception ex)
		{
			GssiLog.Write("arcade bridge: " + ex.Message);
		}
	}

	private static Vector3 closedRot;

	private static bool closedKnown;

	private static bool closedDone;

	private static void CloseBasement(Ped me)
	{
		if (!closedKnown || closedDone)
		{
			return;
		}
		closedDone = true;
		foreach (string name in FortuneModels)
		{
			int obj = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, me.Position.X, me.Position.Y, me.Position.Z, 60f, Game.GenerateHash(name), false, false, false);
			if (obj == 0) continue;
			if (name == "ch_prop_arcade_fortune_door_01a")
			{
				if (closedKnown) Function.Call(Hash.SET_ENTITY_ROTATION, obj, closedRot.X, closedRot.Y, closedRot.Z, 2, true);
			}
			else
			{
				Function.Call(Hash.SET_ENTITY_VISIBLE, obj, true, false);
			}
			Function.Call(Hash.SET_ENTITY_COLLISION, obj, true, true);
		}
		fortuneLogged = false;
		GssiLog.Write("arcade: hall-only arcade - basement door closed, fortune teller back");
	}

	internal static bool HasBasement(PlayerState s, BusinessState b)
	{
		if (s == null || b == null)
		{
			return false;
		}
		if (s.Data.TryGetValue("arcade.basement", out var id) && !string.IsNullOrEmpty(id) && s.Businesses.TryGetValue(id, out var c) && c.Owned)
		{
			return id == b.Id;
		}
		BusinessState first = null;
		foreach (BusinessState v in s.Businesses.Values)
		{
			if (v.Owned && v.Category == "arcade" && v.Location >= 0 && (first == null || string.CompareOrdinal(v.Id, first.Id) < 0))
			{
				first = v;
			}
		}
		if (first == null)
		{
			return false;
		}
		s.Data["arcade.basement"] = first.Id;
		return first.Id == b.Id;
	}

	private static void HallSafe(PropertyDef def, BusinessState b, PlayerState state, Ped me, Action save)
	{
		if (InBasement(me) || def.SafeDoor == Vector3.Zero || !AtSafe(me, def.SafeDoor))
		{
			return;
		}
		if (BusinessBank.SafeOf(b.Id) <= 0)
		{
			GssiHint.Frame("Сейф аркады пуст");
			return;
		}
		GssiHint.Frame("~INPUT_CONTEXT~ Забрать из сейфа $" + BusinessBank.SafeOf(b.Id).ToString("N0"));
		if (Game.IsControlJustPressed(Control.Context)) TakeSafe(state, b, save);
	}

	private static void OpenBasement(Ped me)
	{
		foreach (string name in FortuneModels)
		{
			int obj = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, me.Position.X, me.Position.Y, me.Position.Z, 60f, Game.GenerateHash(name), false, false, false);
			if (obj == 0) continue;
			Vector3 at = Function.Call<Vector3>(Hash.GET_ENTITY_COORDS, obj, false);
			if (name == "ch_prop_arcade_fortune_door_01a")
			{

				if (!closedKnown)
				{
					closedRot = Function.Call<Vector3>(Hash.GET_ENTITY_ROTATION, obj, 2);
					closedKnown = true;
				}
				Function.Call(Hash.SET_ENTITY_ROTATION, obj, 0f, 0f, 90f, 2, true);
				Function.Call(Hash.SET_ENTITY_COLLISION, obj, false, false);
				if (!doorOpen) { doorOpen = true; GssiLog.Write("arcade: basement door opened at " + at); }
			}
			else
			{
				Function.Call(Hash.SET_ENTITY_VISIBLE, obj, false, false);
				Function.Call(Hash.SET_ENTITY_COLLISION, obj, false, false);
				if (!fortuneLogged) GssiLog.Write("arcade: fortune hidden (" + name + ") at " + at);
			}
		}
		if (!fortuneLogged) GssiLog.Write("arcade bridge: active, safe $" + (lastBiz != null ? lastBiz.Safe : -1));
		fortuneLogged = true;
	}

	private static bool AtSafe(Ped me, Vector3 safe)
	{
		Vector3 d = safe - me.Position;
		if (Math.Abs(d.Z) > 1.6f) return false;
		d.Z = 0f;
		if (d.Length() > 1.2f) return false;
		if (d.Length() < 0.2f) return true;
		Vector3 f = me.ForwardVector; f.Z = 0f;
		return Vector3.Dot(f.Normalized, d.Normalized) > 0.3f;
	}

	private static int basementLogged;

	private static bool basementOn;
	private static void EnableBasementOnce()
	{
		int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, 2697.615f, -376.38916f, -56.461926f, "ch_dlc_plan");
		if (id == 0) return;
		bool was = Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id);
		if (was) Function.Call(Hash.DISABLE_INTERIOR, id, false);
		Function.Call(Hash.CAP_INTERIOR, id, false);
		BusinessKit.Pin(id, BasementHub, "arcade basement");
		if (was) Function.Call(Hash.REFRESH_INTERIOR, id);
		pinnedId = id;
		basementOn = true;
		GssiLog.Write("arcade: basement " + id + " switched on at entry (was disabled=" + was + ")");
	}

	private static bool PinBasement()
	{
		int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, 2697.615f, -376.38916f, -56.461926f, "ch_dlc_plan");
		if (id == 0) id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, BasementArrive.X, BasementArrive.Y, BasementArrive.Z);
		if (id == 0) id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, 2710f, -360.78f, -56f);
		if (id == 0) return false;
		bool disabled = Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id);
		bool capped = Function.Call<bool>(Hash.IS_INTERIOR_CAPPED, id);
		pinnedId = id; BusinessKit.Pin(id, BasementHub, "arcade basement");
		bool ready = Function.Call<bool>(Hash.IS_INTERIOR_READY, id);
		if (disabled || !ready) basementOn = false; else basementOn = true;
		int key = id * 8 + (ready ? 1 : 0) + (disabled ? 2 : 0) + (capped ? 4 : 0);
		if (key != basementLogged) { basementLogged = key; GssiLog.Write("arcade: basement id=" + id + " ready=" + ready + " disabled=" + disabled + " capped=" + capped); }
		return ready;
	}

	private static void TakeSafe(PlayerState state, BusinessState b, Action save)
	{
		VaultMenu.Open(b.Id, "Сейф аркады", save);
	}

	private static Vector3 BasementSpot()
	{
		return BasementArrive;
	}

	private static Vector3 OldBasementSpot()
	{
		Vector3 c = SmallBusinesses.MctChair;
		OutputArgument o = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_SAFE_COORD_FOR_PED, c.X, c.Y, c.Z + 0.5f, false, o, 16))
		{
			Vector3 v = o.GetResult<Vector3>();
			if (v.DistanceTo(c) < 8f) return v;
		}
		return c + new Vector3(0f, -1.6f, 0.4f);
	}

	private static void Move(Ped me, Vector3 to, float heading)
	{
		busyUntil = Game.GameTime + 1500;
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(450);
		bool toBasement = to.Z < -51f;
		int interior = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, to.X, to.Y, to.Z);
		if (toBasement)
		{

			int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, 2697.615f, -376.38916f, -56.461926f, "ch_dlc_plan");
			if (id != 0) interior = id;
			if (interior != 0)
			{
				bool was = Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, interior);
				if (was) Function.Call(Hash.DISABLE_INTERIOR, interior, false);
				Function.Call(Hash.CAP_INTERIOR, interior, false);
				BusinessKit.Pin(interior, to, "arcade basement");
				if (was) Function.Call(Hash.REFRESH_INTERIOR, interior);
				GssiLog.Write("arcade: basement " + interior + " enable (was disabled=" + was + ")");
			}
		}
		else if (interior != 0)
		{
			BusinessKit.Pin(interior, to, "arcade");
		}
		if (interior != 0)
		{
			int until = Game.GameTime + 10000;
			while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, interior) && Game.GameTime < until) Script.Wait(50);
		}
		bool ready = interior != 0 && Function.Call<bool>(Hash.IS_INTERIOR_READY, interior);
		if (toBasement && !ready)
		{

			GTA.UI.Screen.FadeIn(400);
			busyUntil = Game.GameTime + 4000;
			GssiLog.Write("arcade: basement not ready (disabled=" + Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, interior) + "), stay in hall");
			GTA.UI.Notification.PostTicker("~y~Подвал не загрузился~s~ — мод не стал вас переносить.", isImportant: true);
			return;
		}
		Function.Call(Hash.FREEZE_ENTITY_POSITION, me, true);
		me.PositionNoOffset = to;
		me.Heading = heading;
		int col = Game.GameTime + 4000;
		while (!Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me) && Game.GameTime < col) Script.Wait(50);
		Script.Wait(200);
		Function.Call(Hash.FREEZE_ENTITY_POSITION, me, false);
		busyUntil = Game.GameTime + 1500;
		GTA.UI.Screen.FadeIn(400);
		GssiLog.Write("arcade: moved to " + to + " interior=" + interior + " ready=" + ready);
	}

	private static void Leave()
	{
		active = false;
		basementOn = false;
		SmallBusinesses.SkipArcadeFloor = false;
		fortune = null;
		loggedProps = false;
		fortuneLogged = false;
		doorOpen = false;
		closedDone = false;
		mapLoc = -1;
		InteriorMapFix.Cleanup();
		InteriorMapFix.PauseMapOnly = false;
		try { SmallBusinesses.ArcadeLeft(); } catch { }
	}
}
