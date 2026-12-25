using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal static class YachtWorld
{
	private static int builtLoc = -1;
	private static int builtVersion = -1;
	private static readonly List<Prop> props = new List<Prop>();
	private static bool propsUp;
	private static int hullHandle;
	private static int hullCheckAt;
	private static int interiorId;
	private static bool interiorReady;
	private static Ped captain;
	private static readonly Vehicle[] vehs = new Vehicle[YachtData.VehModels.Length];
	private static Blip blip;
	private static int menu = -1, row;
	private static int seat = -1;
	private static int bridgeCooldown;
	private static int logAt;
	private static readonly bool[] vehFail = new bool[YachtData.VehModels.Length];
	private static readonly Dictionary<int, Vector3[]> roleCache = new Dictionary<int, Vector3[]>();
	private static int roleLoc = -1;
	private static readonly List<Vehicle> called = new List<Vehicle>();
	private static readonly List<Blip> calledBlips = new List<Blip>();
	private static int radarHash;

	internal static bool OnBoard(PlayerState s)
	{
		if (!YachtCore.Owned(s)) return false;
		return Game.Player.Character.Position.DistanceTo(YachtData.FramePos(YachtCore.Location(s))) < 75f;
	}

	internal static void Tick(PlayerState s, bool busy, Action save)
	{
		try
		{
			TickInner(s, busy, save);
		}
		catch (Exception ex)
		{
			GssiLog.Write("yacht world: " + ex.Message);
		}
	}

	private static void TickInner(PlayerState s, bool busy, Action save)
	{
		if (!YachtCore.Owned(s))
		{
			if (builtLoc >= 0) Unload();
			return;
		}
		YachtInterior.HomeTick(s);
		CalledTick();
		int loc = YachtCore.Location(s);
		if (loc != builtLoc || YachtCore.Version != builtVersion)
		{
			Unload();
			Load(s, loc);
		}
		Ped me = Game.Player.Character;
		Vector3 cam = GameplayCamera.Position;
		float dist = cam.DistanceTo(YachtData.HullPos(loc));
		BusinessKit.NearIpls("yacht", Ipls(loc), YachtData.HullPos(loc), dist);
		if (!propsUp && dist < YachtData.CreateDistance) BuildProps(s, loc);
		else if (propsUp && dist > YachtData.CreateDistance + 100f) DropProps();

		if (dist < 400f) TintHull(s, loc);

		if (dist < 300f) EnableInterior(loc);
		if (dist < 200f) YachtInterior.LifeTick(loc, HullLoaded(loc)); else if (dist > 260f) YachtInterior.LifeStop();
		if (dist < 120f) Vehicles(loc, true); else if (dist > 600f) Vehicles(loc, false);
		if (dist < 80f) Captain(loc); else DropCaptain();
		if (me.Position.DistanceTo(YachtData.FramePos(loc)) < 300f) Radar(loc);
		else if (YachtInterior.Party && dist > 300f) YachtInterior.PartyStop(true);

		if (menu >= 0) { MenuTick(s, save); return; }
		if (seat >= 0) { SeatTick(loc); return; }
		if (dist < 90f && YachtInterior.Tick(s, loc, interiorId, interiorReady, busy || me.IsDead || me.IsInVehicle(), save)) return;
		if (busy || me.IsDead || me.IsInVehicle()) return;

		if (dist < 90f)
		{
			Bridge(loc);
			CaptainTalk(loc);
			Jacuzzi(s, loc);
			if (Game.GameTime > logAt && OnBoard(s))
			{
				logAt = Game.GameTime + 3000;
				Vector3 p = me.Position;
				GssiLog.Write("yacht: on board loc " + loc + " pos " + p.X.ToString("0.00") + " " + p.Y.ToString("0.00") + " " + p.Z.ToString("0.00") + " int=" + Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me) + " room=" + Function.Call<int>(Hash.GET_ROOM_KEY_FROM_ENTITY, me));
			}
		}

		Vector3 shore = YachtData.ShorePos(loc);
		if (me.Position.DistanceTo(shore) < 2.5f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ — катер до яхты «" + YachtCore.Config(s).Name + "»");
			if (Game.IsControlJustPressed(Control.Context)) GoAboard(s);
		}
		else if (me.Position.DistanceTo(shore) < 40f)
		{
			World.DrawMarker(MarkerType.Cylinder, shore - new Vector3(0f, 0f, 1f), Vector3.Zero, Vector3.Zero, new Vector3(1.2f, 1.2f, 0.6f), System.Drawing.Color.FromArgb(150, 93, 182, 229));
		}
	}

	private static void Load(PlayerState s, int loc)
	{
		builtLoc = loc;
		builtVersion = YachtCore.Version;

		BusinessKit.NearIpls("yacht", Ipls(loc), YachtData.HullPos(loc));
		new Model(YachtData.HullModel).Request(2000);

		new Model(YachtData.WindowModel).Request(2000);
		blip = BlipReg.Make(YachtData.AnchorPos(loc));
		blip.Sprite = (BlipSprite)455;
		OwnBlip.Style(blip);
		blip.IsShortRange = false;
		blip.Name = "Яхта «" + YachtCore.Config(s).Name + "»";
		hullHandle = 0;
		interiorId = 0;
		interiorReady = false;
		GssiLog.Write("yacht world: load loc " + loc + " ipl " + Ipls(loc)[0] + " " + YachtCore.Config(s));
	}

	private static string[] Ipls(int loc)
	{
		string b = "apa_yacht_grp" + (loc / 3 + 1).ToString("00") + "_" + (loc % 3 + 1);
		return new[] { b, b + "_int" };
	}

	private static void Unload()
	{
		YachtInterior.Drop();
		DropProps();
		new Model(YachtData.WindowModel).MarkAsNoLongerNeeded();
		new Model(YachtData.HullModel).MarkAsNoLongerNeeded();
		DropCaptain();
		Vehicles(builtLoc, false);
		if (interiorId != 0 && interiorReady) BusinessKit.Unpin(interiorId);
		if (builtLoc >= 0)
		{
			foreach (string ipl in Ipls(builtLoc))
			{
				if (Function.Call<bool>(Hash.IS_IPL_ACTIVE, ipl)) Function.Call(Hash.REMOVE_IPL, ipl);
			}
			BusinessKit.ForgetIpls("yacht", false);
			GssiLog.Write("yacht world: unload loc " + builtLoc);
		}
		blip?.Delete();
		blip = null;
		builtLoc = -1;
		interiorId = 0;
		interiorReady = false;
		hullHandle = 0;
	}

	private static void BuildProps(PlayerState s, int loc)
	{
		propsUp = true;
		YachtConfig c = YachtCore.Config(s);
		Vector3 hull = YachtData.HullPos(loc);
		float hh = YachtData.HullHeading(loc);
		Vector3 top = new Vector3(hull.X, hull.Y, 20f);
		string[] opts = YachtData.OptionModels(c.Model);
		for (int i = 0; i < opts.Length; i++)
		{
			Prop p = Obj(opts[i], top, hh);
			if (p != null && i == 0) Tint(p, c.Colour);
		}
		if (c.Model > 0)
		{
			Tint(Obj(YachtData.JacuzziModel, YachtData.FromHull(loc, YachtData.JacuzziOffset), hh), c.Colour);
		}
		for (int i = 0; i < 3; i++)
		{
			YachtData.Radar(c.Model, i, out Vector3 off, out float h);
			Tint(Obj(YachtData.RadarModel, YachtData.FromHull(loc, off), Heading360(h + hh)), c.Colour);
		}
		Prop light = Obj(YachtData.LightModel(c.Model, c.Light), new Vector3(hull.X, hull.Y, 20.005f), hh);
		if (light != null) Function.Call(Hash.SET_ENTITY_WATER_REFLECTION_FLAG, light, false);
		Obj(YachtData.RailModel(c.Model, c.Fitting), top, hh);

		string flag = YachtData.FlagModel(c.Flag);
		if (flag != null)
		{
			Vector3 fp = YachtData.FromFrame(loc, YachtData.FlagOffset);
			Prop ball = Obj(YachtData.FlagBase, fp, 0f);
			if (ball != null)
			{
				Function.Call(Hash.SET_ENTITY_ROTATION, ball, YachtData.FlagRotation.X, YachtData.FlagRotation.Y, Heading360(YachtData.FrameHeading(loc)), 2, true);
				ball.IsVisible = false;
				Prop f = Obj(flag, fp, 0f);
				if (f != null) Function.Call(Hash.ATTACH_ENTITY_TO_ENTITY, f, ball, 0, 0f, 0f, 0f, 0f, 0f, 0f, false, false, false, false, 2, true, 0);
			}
		}

		if (Role(loc, YachtData.RoleDoor, out Vector3 dp, out Vector3 dr))
		{
			string dm = YachtData.DoorModel(c.Fitting);
			Prop d0 = ObjRot(dm, dp, dr);
			if (d0 != null)
			{
				Tint(d0, c.Colour);
				Function.Call(Hash.SET_IS_EXTERIOR_ONLY, d0, true);
				OutputArgument mn = new OutputArgument(), mx = new OutputArgument();
				Function.Call(Hash.GET_MODEL_DIMENSIONS, Game.GenerateHash(dm), mn, mx);
				float w = mx.GetResult<Vector3>().X - mn.GetResult<Vector3>().X;
				Prop d1 = ObjRot(dm, d0.GetOffsetPosition(new Vector3(w * 2f, 0f, 0f)), new Vector3(dr.X - 180f, dr.Y, dr.Z));
				if (d1 != null) { Tint(d1, c.Colour); Function.Call(Hash.SET_IS_EXTERIOR_ONLY, d1, true); }
			}
		}
		GssiLog.Write("yacht world: props " + props.Count + " at loc " + loc);
	}

	private static void DropProps()
	{
		foreach (Prop p in props)
		{
			if (p != null && p.Exists()) p.Delete();
		}
		props.Clear();
		propsUp = false;
	}

	private static Prop Obj(string name, Vector3 pos, float heading)
	{
		Model m = new Model(name);
		if (!m.IsInCdImage)
		{
			GssiLog.Write("yacht world: no model " + name);
			return null;
		}
		if (!m.Request(3000))
		{
			GssiLog.Write("yacht world: model timeout " + name);
			return null;
		}
		int h = Function.Call<int>(Hash.CREATE_OBJECT_NO_OFFSET, m.Hash, pos.X, pos.Y, pos.Z, false, false, false);
		m.MarkAsNoLongerNeeded();
		if (h == 0) return null;
		Prop p = Entity.FromHandle(h) as Prop;
		if (p == null) return null;
		Function.Call(Hash.SET_ENTITY_HEADING, p, heading);
		Static(p);
		props.Add(p);
		return p;
	}

	private static Prop ObjRot(string name, Vector3 pos, Vector3 rot)
	{
		Prop p = Obj(name, pos, rot.Z);
		if (p != null)
		{
			Function.Call(Hash.SET_ENTITY_ROTATION, p, rot.X, rot.Y, rot.Z, 2, true);
			Function.Call(Hash.SET_ENTITY_PROOFS, p, true, true, true, true, true, true, false, false);
			Function.Call(Hash.SET_ENTITY_INVINCIBLE, p, true);
		}
		return p;
	}

	private static void Static(Entity e)
	{
		if (!Function.Call<bool>(Hash.IS_ENTITY_ATTACHED, e)) Function.Call(Hash.FREEZE_ENTITY_POSITION, e, true);
		Function.Call(Hash.SET_ENTITY_DYNAMIC, e, false);
		Function.Call(Hash.SET_ENTITY_VISIBLE, e, true, false);
		Function.Call(Hash.CLEAR_ROOM_FOR_ENTITY, e);
	}

	private static void Tint(Prop p, int colour)
	{
		if (p != null && p.Exists()) Function.Call(Hash.SET_OBJECT_TINT_INDEX, p, colour);
	}

	private static void TintHull(PlayerState s, int loc)
	{
		if (Game.GameTime < hullCheckAt) return;
		hullCheckAt = Game.GameTime + 2000;
		Vector3 c = YachtData.HullPos(loc);
		int h = Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, c.X, c.Y, c.Z, 100f, Game.GenerateHash(YachtData.HullModel), false, false, false);
		if (h == 0 || h == hullHandle) return;
		if (Function.Call<int>(Hash.GET_ENTITY_ALPHA, h) != 255) return;
		Function.Call(Hash.SET_OBJECT_TINT_INDEX, h, YachtCore.Config(s).Colour);
		hullHandle = h;
		GssiLog.Write("yacht world: hull " + h + " tint " + YachtCore.Config(s).Colour);
	}

	internal static bool HullLoaded(int loc)
	{
		Vector3 c = YachtData.HullPos(loc);
		return Function.Call<int>(Hash.GET_CLOSEST_OBJECT_OF_TYPE, c.X, c.Y, c.Z, 100f, Game.GenerateHash(YachtData.HullModel), false, false, false) != 0;
	}

	private static void EnableInterior(int loc)
	{
		if (interiorReady && BusinessKit.IsPinned(interiorId)) return;
		if (!Role(loc, YachtData.RoleCaptain, out Vector3 p, out _)) p = YachtData.FramePos(loc);
		int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, p.X, p.Y, p.Z, YachtData.InteriorType);
		if (id == 0) id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, p.X, p.Y, p.Z);
		if (id == 0) return;
		interiorId = id;
		bool disabled = Function.Call<bool>(Hash.IS_INTERIOR_DISABLED, id);
		if (disabled) Function.Call(Hash.DISABLE_INTERIOR, id, false);
		Function.Call(Hash.CAP_INTERIOR, id, false);
		bool again = interiorReady;
		BusinessKit.Pin(id, p, "yacht");
		interiorReady = true;
		if (again) return;
		GssiLog.Write("yacht world: interior " + id + " enabled once (was disabled " + disabled + ")");
	}

	internal static bool Role(int loc, int role, out Vector3 pos, out Vector3 rot)
	{
		pos = Vector3.Zero;
		rot = Vector3.Zero;
		if (roleLoc != loc) { roleCache.Clear(); roleLoc = loc; }
		if (roleCache.TryGetValue(role, out Vector3[] c))
		{
			if (c == null) return false;
			pos = c[0]; rot = c[1];
			return true;
		}
		if (!RoleRead(loc, role, out pos, out rot))
		{
			roleCache[role] = null;
			GssiLog.Write("yacht world: no metadata point " + role);
			return false;
		}
		roleCache[role] = new[] { pos, rot };
		return true;
	}

	private static bool RoleRead(int loc, int role, out Vector3 pos, out Vector3 rot)
	{
		pos = Vector3.Zero;
		rot = Vector3.Zero;
		OutputArgument a = new OutputArgument(), b = new OutputArgument();
		if (!Function.Call<bool>(Hash.GET_BASE_ELEMENT_LOCATION_FROM_METADATA_BLOCK, a, b, role, YachtData.MetaBlock)) return false;
		Vector3 p = a.GetResult<Vector3>();
		Vector3 r = b.GetResult<Vector3>();
		if (float.IsNaN(p.X) || p == Vector3.Zero) return false;
		int re = YachtData.RefIndex;
		float dh = YachtData.AnchorHeading(loc) - YachtData.AnchorHeading(re);
		Vector3 d = YachtData.RotZ(p - YachtData.AnchorPos(re), -YachtData.AnchorHeading(re));
		d = YachtData.RotZ(d, YachtData.AnchorHeading(loc));
		pos = YachtData.AnchorPos(loc) + d;
		rot = new Vector3(r.X, r.Y, YachtData.Wrap(r.Z + dh));
		return true;
	}

	private static float Heading360(float h)
	{
		while (h < 0f) h += 360f;
		while (h >= 360f) h -= 360f;
		return h;
	}

	internal static bool GoAboard(PlayerState s)
	{
		if (!YachtCore.Owned(s)) { Notification.PostTicker("Яхты нет. Купить — Docktease.", isImportant: false); return false; }
		int loc = YachtCore.Location(s);
		if (builtLoc != loc) { Unload(); Load(s, loc); }
		Spawn(3, loc, out Vector3 p, out float h);
		return Travel(p, h, 0, true, loc);
	}

	private static void Spawn(int i, int loc, out Vector3 p, out float h)
	{
		float[] t = YachtData.DeckSpawn;
		p = YachtData.FromFrame(loc, new Vector3(t[i * 4], t[i * 4 + 1], t[i * 4 + 2]));
		h = Heading360(t[i * 4 + 3] + YachtData.FrameHeading(loc));
	}

	internal static bool Travel(Vector3 pos, float heading, int interior, bool needHull, int loc)
	{
		Ped me = Game.Player.Character;
		if (needHull && loc >= 0) BusinessKit.NearIpls("yacht", Ipls(loc), YachtData.HullPos(loc), 0f);
		Vector3 back = me.Position;
		float backH = me.Heading;
		Screen.FadeOut(500);
		int until = Game.GameTime + 1500;
		while (!Screen.IsFadedOut && Game.GameTime < until) Script.Wait(0);
		me.IsPositionFrozen = true;
		bool ok = true;
		if (interior != 0)
		{

			until = Game.GameTime + 8000;
			while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, interior) && Game.GameTime < until) Script.Wait(0);
			ok = Function.Call<bool>(Hash.IS_INTERIOR_READY, interior);
		}
		if (ok)
		{
			Function.Call(Hash.SET_ENTITY_COORDS, me, pos.X, pos.Y, pos.Z, false, false, false, true);
			Function.Call(Hash.NEW_LOAD_SCENE_START_SPHERE, pos.X, pos.Y, pos.Z, 40f, 0);
			until = Game.GameTime + 12000;
			while (Game.GameTime < until)
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, pos.X, pos.Y, pos.Z);
				bool col = Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me);
				if (col && (!needHull || HullLoaded(loc))) break;
				Script.Wait(0);
			}
			Function.Call(Hash.NEW_LOAD_SCENE_STOP);
			ok = Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me) && (!needHull || HullLoaded(loc));
			if (!ok)
			{
				Function.Call(Hash.SET_ENTITY_COORDS, me, back.X, back.Y, back.Z, false, false, false, true);
				me.Heading = backH;
				GssiLog.Write("yacht world: travel failed to " + pos + " -> back " + back);
			}
			else
			{
				me.Heading = heading;

				GssiLog.Write("yacht world: travel to " + pos + " ok");
			}
		}
		else
		{
			GssiLog.Write("yacht world: interior " + interior + " not ready, stay");
		}
		me.IsPositionFrozen = false;
		Screen.FadeIn(800);
		if (!ok) Notification.PostTicker("~r~Яхта ещё не загрузилась.~s~ Попробуйте ещё раз.", isImportant: false);
		return ok;
	}

	private static void Bridge(int loc)
	{
		if (Game.GameTime < bridgeCooldown || !interiorReady) return;
		Ped me = Game.Player.Character;
		if (Function.Call<int>(Hash.GET_ROOM_KEY_FROM_ENTITY, me) != Game.GenerateHash("YACHTRM_BRIDGE"))
		{
			if (In(me, loc, YachtData.RoleEnterA1, YachtData.RoleEnterA2, 0.9375f) || In(me, loc, YachtData.RoleEnterB1, YachtData.RoleEnterB2, 1.5f))
			{
				bridgeCooldown = Game.GameTime + 3000;
				if (Role(loc, YachtData.RoleBridgeIn, out Vector3 p, out Vector3 r))
				{
					Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "PUSH", "DLC_APT_YACHT_DOOR_SOUNDS", true);
					Travel(p, r.Z, interiorId, false, loc);
				}
			}
		}
		else if (In(me, loc, YachtData.RoleExit1, YachtData.RoleExit2, 1.0625f))
		{
			bridgeCooldown = Game.GameTime + 3000;
			if (Role(loc, YachtData.RoleBridgeOut, out Vector3 p, out Vector3 r))
			{
				Travel(p, r.Z, 0, false, loc);
				Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "CLOSED", "DLC_APT_YACHT_DOOR_SOUNDS", true);
			}
		}
	}

	private static bool In(Ped me, int loc, int r1, int r2, float width)
	{
		if (!Role(loc, r1, out Vector3 a, out _) || !Role(loc, r2, out Vector3 b, out _)) return false;
		return Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, me, a.X, a.Y, a.Z, b.X, b.Y, b.Z, width, false, true, 0);
	}

	private static void Captain(int loc)
	{
		if (captain != null && captain.Exists()) return;
		if (!interiorReady || !Role(loc, YachtData.RoleCaptain, out Vector3 p, out Vector3 r)) return;
		Model m = new Model(YachtData.CaptainModel);
		if (!m.Request(2000)) return;
		captain = World.CreatePed(m, p, r.Z);
		m.MarkAsNoLongerNeeded();
		if (captain == null) return;
		captain.IsPersistent = true;
		captain.IsInvincible = true;
		captain.BlockPermanentEvents = true;
		captain.CanRagdoll = false;
		Function.Call(Hash.SET_PED_DEFAULT_COMPONENT_VARIATION, captain);
		Function.Call(Hash.SET_ENTITY_SHOULD_FREEZE_WAITING_ON_COLLISION, captain, true);
		captain.IsPositionFrozen = true;
		Function.Call(Hash.REQUEST_ANIM_DICT, YachtData.CaptainDict);
		int until = Game.GameTime + 1500;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, YachtData.CaptainDict) && Game.GameTime < until) Script.Wait(0);
		Function.Call(Hash.TASK_PLAY_ANIM, captain, YachtData.CaptainDict, "idle", 1000f, -2f, -1, 1, 0f, false, false, false);
		GssiLog.Write("yacht world: captain at " + p);
	}

	private static void DropCaptain()
	{
		if (captain != null && captain.Exists()) captain.Delete();
		captain = null;
	}

	private static void CaptainTalk(int loc)
	{
		if (captain == null || !captain.Exists()) return;
		Ped me = Game.Player.Character;
		if (me.Position.DistanceTo(captain.Position) > 2.2f) return;
		GssiHint.Frame("~INPUT_CONTEXT~ — поговорить с капитаном");
		if (Game.IsControlJustPressed(Control.Context)) { menu = 0; row = 0; }
	}

	private static void MenuTick(PlayerState s, Action save)
	{
		Game.DisableControlThisFrame(Control.Phone);
		Game.DisableControlThisFrame(Control.Attack);
		Game.DisableControlThisFrame(Control.Aim);
		int loc = YachtCore.Location(s);
		string[] items;
		string title;
		if (menu == 0)
		{
			title = "КАПИТАН · «" + YachtCore.Config(s).Name + "»~n~Сейчас: " + YachtData.ZoneNames[YachtData.ZoneOf(loc)];
			items = new[]
			{
				"Перегнать яхту ($" + YachtData.MovePrice.ToString("N0") + ")",
				"Сойти на берег (катер)",
				"Вернуть лодки и вертолёт к яхте",
				YachtInterior.Party ? "Закончить вечеринку" : "Устроить вечеринку на палубе",
				YachtInterior.Party ? "Сменить музыку" : "~c~Сменить музыку (нет вечеринки)~s~",
				"Транспорт яхты — ко мне",
				"Жильё: возрождаться на яхте — " + (YachtInterior.Home(s) ? "~g~да~s~" : "нет")
			};
		}
		else if (menu == 2)
		{
			title = "ТРАНСПОРТ ЯХТЫ — КО МНЕ";
			items = new[] { "Вертолёт Supervolito", "Катер Dinghy", "Катер Toro", "Гидроцикл Seashark" };
		}
		else
		{
			title = "КУДА ПЕРЕГНАТЬ ЯХТУ — $" + YachtData.MovePrice.ToString("N0");
			items = new string[12];
			for (int z = 0; z < 12; z++) items[z] = YachtData.ZoneNames[z] + (YachtData.ZoneOf(loc) == z ? " ~c~(здесь)~s~" : "");
		}
		int count = items.Length;
		string rows = "";
		for (int i = 0; i < count; i++) rows += (i == row ? "~y~> " : "   ") + items[i] + (i == row ? "~s~" : "") + "~n~";
		GssiHint.Menu(title + "~n~" + rows + "Enter — выбрать, Backspace — " + (menu == 0 ? "выйти" : "назад"));
		if (Game.IsControlJustPressed(Control.FrontendUp)) row = (row + count - 1) % count;
		else if (Game.IsControlJustPressed(Control.FrontendDown)) row = (row + 1) % count;
		else if (Game.IsControlJustPressed(Control.FrontendCancel) || Game.IsControlJustPressed(Control.FrontendPause))
		{
			if (menu == 0) menu = -1; else { menu = 0; row = 0; }
		}
		else if (Game.IsControlJustPressed(Control.FrontendAccept))
		{
			if (menu == 0)
			{
				if (row == 0) { menu = 1; row = YachtData.ZoneOf(loc); }
				else if (row == 1) { menu = -1; GoAshore(loc); }
				else if (row == 2) { menu = -1; Vehicles(loc, false); Notification.PostTicker("Капитан: лодки и вертолёт снова у яхты.", isImportant: false); }
				else if (row == 3) { menu = -1; if (YachtInterior.Party) YachtInterior.PartyStop(false); else YachtInterior.PartyStart(loc); }
				else if (row == 4) { if (YachtInterior.Party) YachtInterior.NextStation(); }
				else if (row == 5) { menu = 2; row = 0; }
				else
				{
					bool on = !YachtInterior.Home(s);
					YachtCore.Set(s, "yacht.home", on ? 1 : 0);
					try { save?.Invoke(); } catch (Exception ex) { GssiLog.Write("yacht: save " + ex.Message); }
					Notification.PostTicker(on ? "~b~Капитан:~s~ теперь после больницы вас привезут на яхту." : "~b~Капитан:~s~ возрождение на яхте выключено.", isImportant: false);
					GssiLog.Write("yacht: home respawn " + on);
				}
			}
			else if (menu == 2)
			{
				int[] kinds = { 0, 1, 3, 2 };
				int k = kinds[row];
				menu = -1;
				string err = Deliver(s, k);
				if (err != null) Notification.PostTicker("~b~Капитан:~s~ " + err, isImportant: false);
			}
			else
			{
				int zone = row;
				menu = -1;
				MoveTo(s, zone, save);
			}
		}
	}

	private static void GoAshore(int loc)
	{
		Travel(YachtData.ShorePos(loc), YachtData.ShoreHeading(loc), 0, false, loc);
	}

	private static void MoveTo(PlayerState s, int zone, Action save)
	{
		int old = YachtCore.Location(s);
		int[] spots = YachtData.ZoneLocations(zone);
		int loc = spots[0] == old ? spots[1] : spots[0];
		if (YachtData.ZoneOf(old) == zone)
		{
			Notification.PostTicker("Капитан: мы уже здесь.", isImportant: false);
			return;
		}
		bool aboard = OnBoard(s);
		Screen.FadeOut(800);
		int until = Game.GameTime + 2000;
		while (!Screen.IsFadedOut && Game.GameTime < until) Script.Wait(0);
		string err = YachtCore.Move(s, loc, save);
		if (err != null)
		{
			Screen.FadeIn(500);
			Notification.PostTicker("~r~Капитан:~s~ " + err, isImportant: true);
			return;
		}
		Function.Call(Hash.PLAY_SOUND_FRONTEND, -1, "Leave_Horn", "DLC_Apartment_Yacht_Streams_Soundset", true);
		Unload();
		Load(s, loc);
		if (aboard)
		{
			Spawn(3, loc, out Vector3 p, out float h);
			if (!Travel(p, h, 0, true, loc)) GoAshore(loc);
		}
		else
		{
			Screen.FadeIn(800);
		}
		Notification.PostTicker("~b~Капитан:~s~ яхта на новом месте — " + YachtData.ZoneNames[zone] + ".", isImportant: true);
	}

	private static void Vehicles(int loc, bool create)
	{
		for (int i = 0; i < vehs.Length; i++)
		{
			Vehicle v = vehs[i];
			if (!create)
			{
				if (v != null && v.Exists() && !Game.Player.Character.IsInVehicle(v)) v.Delete();
				if (v == null || !v.Exists() || !Game.Player.Character.IsInVehicle(v)) vehs[i] = null;
				continue;
			}
			if (loc < 0 || vehFail[i] || (v != null && v.Exists())) continue;
			float[] t = YachtData.VehSpots;
			Vector3 p = YachtData.FromFrame(loc, new Vector3(t[i * 4], t[i * 4 + 1], t[i * 4 + 2]));
			float h = Heading360(t[i * 4 + 3] + YachtData.FrameHeading(loc));
			Model m = new Model(YachtData.VehModels[i]);
			if (!m.IsInCdImage || !m.Request(2000)) { GssiLog.Write("yacht world: no vehicle " + YachtData.VehModels[i]); vehs[i] = null; vehFail[i] = true; continue; }
			if (m.IsBoat)
			{
				OutputArgument wh = new OutputArgument();
				if (Function.Call<bool>(Hash.GET_WATER_HEIGHT, p.X, p.Y, p.Z + 5f, wh)) p.Z = wh.GetResult<float>() + 0.3f;
			}
			else if (!HullLoaded(loc))
			{
				continue;
			}
			Vehicle nv = World.CreateVehicle(m, p, h);
			m.MarkAsNoLongerNeeded();
			if (nv == null) continue;
			nv.IsPersistent = true;
			if (m.IsBoat) Function.Call(Hash.SET_BOAT_ANCHOR, nv, true);
			else Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, nv, 5f);
			vehs[i] = nv;
		}
	}

	private static void Radar(int loc)
	{
		if (loc < 0 || loc >= YachtData.Count) return;
		if (radarHash == 0) radarHash = Game.GenerateHash(YachtData.RadarName);
		float[] t = YachtData.RadarMap;
		Function.Call(Hash.SET_RADAR_AS_INTERIOR_THIS_FRAME, radarHash, t[loc * 3], t[loc * 3 + 1], (int)Math.Round(t[loc * 3 + 2]), 0);
	}

	internal static string Deliver(PlayerState s, int kind)
	{
		if (!YachtCore.Owned(s)) return "яхты нет.";
		Ped me = Game.Player.Character;
		string name = kind == 0 ? "SUPERVOLITO2" : kind == 1 ? "DINGHY4" : kind == 2 ? "SEASHARK3" : "TORO2";
		Vector3 at;
		if (kind == 0) { if (!LandSpot(me.Position, out at)) return "рядом нет ровной площадки для вертолёта."; }
		else if (!WaterSpot(me.Position, out at)) return "рядом нет воды — подойдите к берегу.";
		Model m = new Model(name);
		if (!m.IsInCdImage || !m.Request(3000)) return "транспорт сейчас недоступен.";
		for (int i = called.Count - 1; i >= 0; i--)
		{
			Vehicle o = called[i];
			if (o != null && o.Exists() && o.Model.Hash == m.Hash && !me.IsInVehicle(o)) { o.Delete(); called.RemoveAt(i); }
		}
		float h = (float)(Math.Atan2(me.Position.Y - at.Y, me.Position.X - at.X) * 180.0 / Math.PI) - 90f;
		Vehicle v = World.CreateVehicle(m, at, h);
		m.MarkAsNoLongerNeeded();
		if (v == null) return "не получилось подогнать транспорт.";
		v.IsPersistent = true;
		if (kind == 0) Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v, 5f);
		else Function.Call(Hash.SET_BOAT_ANCHOR, v, false);
		called.Add(v);
		Blip b = v.AddBlip();
		if (b != null) { b.Name = "Транспорт яхты"; b.Color = BlipColor.Blue; calledBlips.Add(b); }
		Notification.PostTicker("~b~Капитан:~s~ " + (kind == 0 ? "вертолёт" : kind == 2 ? "гидроцикл" : "катер") + " уже рядом с вами.", isImportant: false);
		GssiLog.Write("yacht world: delivered " + name + " to " + at);
		return null;
	}

	private static bool LandSpot(Vector3 p, out Vector3 at)
	{
		for (float r = 14f; r <= 34f; r += 10f)
		{
			for (int a = 0; a < 8; a++)
			{
				double ang = a * Math.PI / 4.0;
				float x = p.X + (float)Math.Cos(ang) * r, y = p.Y + (float)Math.Sin(ang) * r;
				OutputArgument g = new OutputArgument();
				if (!Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, p.Z + 40f, g, false, false)) continue;
				float z = g.GetResult<float>();
				if (Math.Abs(z - p.Z) > 4f) continue;
				OutputArgument w = new OutputArgument();
				if (Function.Call<bool>(Hash.GET_WATER_HEIGHT_NO_WAVES, x, y, z + 2f, w) && w.GetResult<float>() > z - 0.5f) continue;
				if (Function.Call<bool>(Hash.IS_POSITION_OCCUPIED, x, y, z + 1f, 6f, false, true, true, false, false, 0, false)) continue;
				at = new Vector3(x, y, z + 0.5f);
				return true;
			}
		}
		at = Vector3.Zero;
		return false;
	}

	private static bool WaterSpot(Vector3 p, out Vector3 at)
	{
		for (float r = 8f; r <= 68f; r += 12f)
		{
			for (int a = 0; a < 12; a++)
			{
				double ang = a * Math.PI / 6.0;
				float x = p.X + (float)Math.Cos(ang) * r, y = p.Y + (float)Math.Sin(ang) * r;
				OutputArgument w = new OutputArgument();
				if (!Function.Call<bool>(Hash.GET_WATER_HEIGHT_NO_WAVES, x, y, p.Z + 20f, w)) continue;
				float wz = w.GetResult<float>();
				OutputArgument g = new OutputArgument();
				if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, x, y, wz + 1f, g, false, false) && g.GetResult<float>() > wz - 1.5f) continue;
				if (Function.Call<bool>(Hash.IS_POSITION_OCCUPIED, x, y, wz + 0.5f, 4f, false, true, true, false, false, 0, false)) continue;
				at = new Vector3(x, y, wz + 0.3f);
				return true;
			}
		}
		at = Vector3.Zero;
		return false;
	}

	private static void CalledTick()
	{
		if (called.Count == 0) return;
		Ped me = Game.Player.Character;
		for (int i = called.Count - 1; i >= 0; i--)
		{
			Vehicle v = called[i];
			if (v == null || !v.Exists()) { called.RemoveAt(i); continue; }
			if (!me.IsInVehicle(v) && v.Position.DistanceTo(me.Position) > 400f) { v.Delete(); called.RemoveAt(i); }
		}
		if (called.Count == 0) DropCalledBlips();
	}

	private static void DropCalledBlips()
	{
		foreach (Blip b in calledBlips) if (b != null && b.Exists()) b.Delete();
		calledBlips.Clear();
	}

	private static void Jacuzzi(PlayerState s, int loc)
	{
		Ped me = Game.Player.Character;
		for (int i = 0; i < 6; i++)
		{
			if (!Role(loc, YachtData.RoleJacuzziSeat + i, out Vector3 p, out _)) return;
			if (me.Position.DistanceTo(p) > 1.4f) continue;
			GssiHint.Frame("~INPUT_CONTEXT~ — сесть в джакузи");
			if (Game.IsControlJustPressed(Control.Context)) Sit(loc, i);
			return;
		}
	}

	private static void Sit(int loc, int i)
	{
		if (!Role(loc, YachtData.RoleJacuzziSeat + i, out Vector3 p, out Vector3 r)) return;
		string dict = YachtData.JacuzziDict(i);
		Function.Call(Hash.REQUEST_ANIM_DICT, dict);
		int until = Game.GameTime + 2000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict) && Game.GameTime < until) Script.Wait(0);
		if (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, dict)) { GssiLog.Write("yacht world: no anim " + dict); return; }
		Ped me = Game.Player.Character;
		Function.Call(Hash.TASK_PLAY_ANIM_ADVANCED, me, dict, "base", p.X, p.Y, p.Z, r.X, r.Y, r.Z, 4f, -4f, -1, 1, 0f, 2, 0);
		seat = i;
		GssiLog.Write("yacht world: jacuzzi seat " + i);
	}

	private static void SeatTick(int loc)
	{
		Ped me = Game.Player.Character;
		GssiHint.Frame("~INPUT_CONTEXT~ — встать");
		if (Game.IsControlJustPressed(Control.Context) || me.IsDead)
		{
			me.Task.ClearAll();
			seat = -1;
		}
	}

	internal static void Cleanup()
	{
		try
		{
			if (seat >= 0) Game.Player.Character.Task.ClearAll();
			seat = -1;
			menu = -1;
			Unload();
			foreach (Vehicle v in called) if (v != null && v.Exists() && !Game.Player.Character.IsInVehicle(v)) v.Delete();
			called.Clear();
			DropCalledBlips();
		}
		catch (Exception ex)
		{
			GssiLog.Write("yacht world cleanup: " + ex.Message);
		}
	}
}
