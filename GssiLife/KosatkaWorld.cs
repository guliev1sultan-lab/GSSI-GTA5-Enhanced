using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using Screen = GTA.UI.Screen;
using GssiMenus;

namespace GssiLife;

internal static class KosatkaWorld
{
	internal const string InteriorName = "h4_int_sub_h4";
	internal static readonly Vector3 InteriorOrigin = new Vector3(1560f, 400f, -50f);

	private static readonly Vector3 Arrival = new Vector3(1561.5f, 392.9f, -50.7f);
	private const float ArrivalHeading = 356.262f;
	private static readonly Vector3 PoolArrival = new Vector3(1561.5f, 409.5f, -55.45f);

	private static readonly Vector3 Hatch = new Vector3(1561.502f, 392.491f, -50.679f);
	private static readonly Vector3 Helm = new Vector3(1559.3745f, 381.369f, -50.1731f);
	private static readonly Vector3 MissileSeat = new Vector3(1558.855f, 387.935f, -50.6854f);
	private static readonly Vector3 Periscope = new Vector3(1561.4917f, 389.0668f, -50.3969f);
	private static readonly Vector3 ScubaUpper = new Vector3(1564.6342f, 401.1383f, -50.6546f);
	private static readonly Vector3 ScubaLower = new Vector3(1565.4054f, 416.8785f, -55.1762f);
	private static readonly Vector3 Planning = new Vector3(1561.2672f, 384.6043f, -49.4596f);
	private static readonly Vector3 Workshop = new Vector3(1562.1172f, 380.9212f, -57.0879f);
	private static readonly Vector3 SparrowPad = new Vector3(1561.5623f, 410.852f, -49.045f);
	private static readonly Vector3 AvisaPool = new Vector3(1561.487f, 410.623f, -54.275f);

	private static readonly Vector3[] DeckDoors = new Vector3[3] { new Vector3(0f, -54.8f, 3.9f), new Vector3(0f, 37.8f, 2.8f), new Vector3(0f, 30.6f, 2.8f) };
	private static readonly float[] DeckDoorRadius = new float[3] { 2.8f, 2.8f, 2.4f };
	private static readonly Vector3 DeckExit = new Vector3(0.0046461f, -53.8242f, 3.92784f);
	private static readonly Vector3 HeliPad = new Vector3(0f, -1.2164f, 7.7879f);
	private static readonly Vector3 MoonPool = new Vector3(0f, -0.1323f, -8.5728f);

	internal static readonly string[] PlaceLabels = new string[12] { "SUB_FT_0", "SUB_FT_1", "SUB_FT_2", "SUB_FT_3", "SUB_FT_4", "SUB_FT_5", "SUB_FT_6", "SUB_FT_7", "SUB_FT_8", "SUB_FT_9", "SUB_FT_10", "SUB_FT_11" };
	internal static readonly string[] PlaceNames = new string[12] { "Веспуччи-Бич", "Юг Паломино-Хайлендс", "Север Паломино-Хайлендс", "Дэвис-Кварц", "Чумаш", "Пасифик-Блаффс", "Прокопио-Бич", "Сан-Шиански", "Гора Гордо", "Лес Палето", "Северный Чумаш", "Элизиан-Айленд" };
	private static readonly float[,] Places = new float[36, 3]
	{
		{ -1981.393f, -1839.12f, 291.8999f }, { -2165.1636f, -1966.1792f, 282.17f }, { -2217.1646f, -1724.369f, 320.6996f },
		{ 2599.8186f, -3120.8503f, 61.1994f }, { 2814.5383f, -3182.5845f, 51.4695f }, { 2660.3506f, -3375.9814f, 89.9991f },
		{ 3413.21f, -736.0323f, 34.3992f }, { 3577.0308f, -887.9484f, 24.6693f }, { 3352.206f, -991.051f, 63.1989f },
		{ 3893.486f, 2075.098f, 58.1986f }, { 4104.6797f, 2002.2076f, 48.4687f }, { 3940.5789f, 1817.1477f, 86.9983f },
		{ -3816.207f, 864.407f, 335.7982f }, { -3860.5269f, 645.4286f, 326.0683f }, { -4065.6636f, 783.6141f, 364.5979f },
		{ -2717.2136f, -919.63f, 8.3975f }, { -2636.5742f, -1127.9879f, -1.3324f }, { -2883.8423f, -1122.092f, 37.1972f },
		{ 985.9937f, 7557.8413f, 120.7998f }, { 1147.8948f, 7711.802f, 111.0699f }, { 1236.6794f, 7480.9478f, 149.5995f },
		{ 4112.6763f, 4907.881f, 129.3493f }, { 4249.89f, 5084.199f, 119.6194f }, { 4372.008f, 4869.1094f, 158.149f },
		{ 3238.6433f, 6784.666f, 189.5486f }, { 3153.8345f, 6991.362f, 179.8187f }, { 3401.1711f, 6990.4346f, 218.3483f },
		{ -1431.6f, 6657.23f, 183.5477f }, { -1494.3352f, 6871.6597f, 173.8178f }, { -1248.4508f, 6844.88f, 212.3474f },
		{ -2975.068f, 4607.1504f, 275.5482f }, { -3187.177f, 4536.9683f, 265.8183f }, { -3168.9968f, 4783.6377f, 304.3479f },
		{ -199.2308f, -3749.152f, 360f }, { -149.8846f, -3967.0527f, 350.2701f }, { -393.6405f, -3925.1091f, 388.7997f }
	};

	internal const long FastTravelPrice = 10000L;

	internal static Action OpenPlanning;

	private static Vehicle sub;
	private static Vehicle sparrow;
	private static Vehicle avisa;
	private static bool inside;
	private static int interiorId;
	private static int nextAction;
	private static bool hatchArmed;
	private static int settleLogAt;
	private static int sonarAt;
	private static bool wasDriving;
	private static readonly ObjectPool pool = new ObjectPool();
	private static MocWeaponWorkshop weapons;
	private static TerrorbyteDrone missile;

	internal static bool Inside => inside;

	internal static Vehicle Sub => sub;

	internal static bool Busy => inside || (missile != null && missile.Active) || (weapons != null && weapons.Visible);

	private static string L(string label, string fallback)
	{
		string s = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(s) || s == "NULL") ? fallback : s;
	}

	internal static string PlaceName(int i)
	{
		return L(PlaceLabels[i], PlaceNames[i]);
	}

	private static Vehicle Spawn(PlayerState s, Vector3 at, float heading)
	{
		Model model = new Model("kosatka");
		if (!model.IsInCdImage || !model.IsVehicle || !model.Request(8000))
		{
			Notification.PostTicker("~r~Модель Kosatka не загрузилась.", isImportant: true);
			GssiLog.Write("kosatka: model not loaded");
			return null;
		}
		Function.Call(Hash.CLEAR_AREA_OF_VEHICLES, at.X, at.Y, at.Z, 60f, false, false, false, false, false, false, 0);
		Vehicle v = World.CreateVehicle(model, at, heading);
		model.MarkAsNoLongerNeeded();
		if (v == null || !v.Exists())
		{
			GssiLog.Write("kosatka: create failed at " + at);
			return null;
		}
		v.IsPersistent = true;

		if (Function.Call<int>(Hash.GET_NUM_MOD_KITS, v.Handle) > 0) Function.Call(Hash.SET_VEHICLE_MOD_KIT, v.Handle, 0);
		Function.Call(Hash.SET_VEHICLE_STRONG, v.Handle, true);
		Function.Call(Hash.SET_VEHICLE_EXPLODES_ON_HIGH_EXPLOSION_DAMAGE, v.Handle, false);
		Function.Call(Hash.SET_ENTITY_HEALTH, v.Handle, 1000, 0, 0);
		ApplyLook(s, v);
		Blip b = v.AddBlip();
		b.Sprite = (BlipSprite)760;
		OwnBlip.Style(b);
		b.Name = "Kosatka";
		settleLogAt = Game.GameTime + 4000;
		GssiLog.Write("kosatka: spawned at " + at + " h " + heading.ToString("0"));
		return v;
	}

	internal static void ApplyLook(PlayerState s, Vehicle v)
	{
		if (v == null || !v.Exists()) return;
		int c = KosatkaCore.Color(s);
		Function.Call(Hash.SET_VEHICLE_COLOURS, v.Handle, KosatkaCore.Paint[c, 0], KosatkaCore.Paint[c, 1]);
		Function.Call(Hash.SET_VEHICLE_EXTRA_COLOURS, v.Handle, 3, 0);
		Function.Call(Hash.SET_VEHICLE_EXTRA_COLOUR_5, v.Handle, 1);
		Function.Call(Hash.SET_VEHICLE_EXTRA_COLOUR_6, v.Handle, 132);
		int flag = KosatkaCore.Flag(s);
		if (flag < Function.Call<int>(Hash.GET_NUM_VEHICLE_MODS, v.Handle, 48)) Function.Call(Hash.SET_VEHICLE_MOD, v.Handle, 48, flag, false);
		else if (flag < Function.Call<int>(Hash.GET_VEHICLE_LIVERY_COUNT, v.Handle)) Function.Call(Hash.SET_VEHICLE_LIVERY, v.Handle, flag);
	}

	private static void Settle(Vehicle v)
	{
		if (v == null || !v.Exists()) return;
		Ped me = Game.Player.Character;
		if (me != null && me.IsInVehicle(v)) return;
		Vector3 door = v.GetOffsetPosition(DeckDoors[0]);
		float water = 0f;
		using (OutputArgument h = new OutputArgument())
		{
			if (Function.Call<bool>(Hash.GET_WATER_HEIGHT_NO_WAVES, door.X, door.Y, door.Z + 20f, h)) water = h.GetResult<float>();
		}
		float lift = water + 1f - door.Z;
		if (lift > 0.3f)
		{
			Vector3 p = v.Position;
			v.PositionNoOffset = new Vector3(p.X, p.Y, p.Z + lift);
		}
		v.IsPositionFrozen = true;
		Anchor(v, true);
		GssiLog.Write("kosatka: settled at " + v.Position + " water " + water.ToString("0.0") + " door z before " + door.Z.ToString("0.0") + (lift > 0.3f ? " lifted " + lift.ToString("0.0") : "") + ", frozen");
	}

	private static void Anchor(Vehicle v, bool on)
	{
		if (v == null || !v.Exists()) return;
		if (!on || Function.Call<bool>(Hash.CAN_ANCHOR_BOAT_HERE, v.Handle)) Function.Call(Hash.SET_BOAT_ANCHOR, v.Handle, on);
	}

	internal static int NearestPlace(Vector3 to)
	{
		int best = 0;
		float bestD = float.MaxValue;
		for (int i = 0; i < 12; i++)
		{
			float d = new Vector2(Places[i * 3, 0] - to.X, Places[i * 3, 1] - to.Y).Length();
			if (d < bestD) { bestD = d; best = i; }
		}
		return best;
	}

	internal static bool Request(PlayerState s, Action save)
	{
		Ped me = Game.Player.Character;
		return me != null && SendTo(s, NearestPlace(me.Position), save, false);
	}

	internal static bool SendTo(PlayerState s, int place, Action save, bool paid)
	{
		if (!KosatkaCore.Owned(s)) { Notification.PostTicker("~r~У вас нет Kosatka.", isImportant: true); return false; }
		if (inside) { Notification.PostTicker("~y~Сначала выйдите из лодки.", isImportant: true); return false; }
		if (place < 0 || place > 11) return false;
		Ped me = Game.Player.Character;
		if (sub != null && sub.Exists() && me != null && me.IsInVehicle(sub)) { Notification.PostTicker("~y~Вы за штурвалом — плывите сами.", isImportant: true); return false; }
		if (paid)
		{
			s.Bank = Game.Player.Money;
			if (s.Bank < FastTravelPrice) { Notification.PostTicker("~r~Не хватает денег: перегон стоит $" + FastTravelPrice.ToString("N0") + ".", isImportant: true); return false; }
		}
		Vehicle old = sub;
		Vehicle made = null;
		for (int k = 0; k < 3 && made == null; k++)
		{
			int row = place * 3 + k;
			Vector3 at = new Vector3(Places[row, 0], Places[row, 1], 0f);

			if (k < 2 && Function.Call<bool>(Hash.IS_ANY_VEHICLE_NEAR_POINT, at.X, at.Y, 0f, 40f) && (old == null || !old.Exists() || old.Position.DistanceTo(at) > 40f)) continue;
			if (old != null && old.Exists()) { old.Delete(); old = null; }
			made = Spawn(s, new Vector3(at.X, at.Y, -8f), Places[row, 2]);
		}
		if (made == null) return false;
		sub = made;
		if (paid)
		{
			s.Bank -= FastTravelPrice;
			Game.Player.Money = (int)Math.Min(int.MaxValue, Math.Max(0L, s.Bank));
		}
		KosatkaCore.SetOut(s, true, new Vector3(sub.Position.X, sub.Position.Y, sub.Position.Z), sub.Heading);
		try { save?.Invoke(); } catch (Exception ex) { GssiLog.Write("kosatka save: " + ex.Message); }
		Notification.PostTicker("~g~Kosatka~s~ ждёт у места «" + PlaceName(place) + "» (метка на карте).", isImportant: true);
		GssiLog.Write("kosatka: requested to place " + place + (paid ? " (paid)" : ""));
		return true;
	}

	internal static void Return(PlayerState s, Action save)
	{
		if (inside) { Notification.PostTicker("~y~Сначала выйдите из лодки.", isImportant: true); return; }
		DeleteSub();
		KosatkaCore.SetOut(s, false, Vector3.Zero, 0f);
		try { save?.Invoke(); } catch (Exception ex) { GssiLog.Write("kosatka save: " + ex.Message); }
		Notification.PostTicker("Kosatka ушла на базу. Вызовите её снова в меню.", isImportant: true);
		GssiLog.Write("kosatka: returned");
	}

	private static void DeleteSub()
	{
		Ped me = Game.Player.Character;
		if (sub != null && sub.Exists())
		{
			if (me != null && me.IsInVehicle(sub)) me.Task.LeaveVehicle(LeaveVehicleFlags.WarpOut);
			sub.Delete();
		}
		sub = null;
		DeleteHelpers();
	}

	private static void DeleteHelpers()
	{
		Ped me = Game.Player.Character;
		foreach (Vehicle v in new[] { sparrow, avisa })
		{
			if (v != null && v.Exists() && (me == null || !me.IsInVehicle(v))) v.Delete();
		}
		if (sparrow != null && !sparrow.Exists()) sparrow = null;
		if (avisa != null && !avisa.Exists()) avisa = null;
	}

	internal static void Refresh(PlayerState s)
	{
		ApplyLook(s, sub);
	}

	internal static void Tick(PlayerState s, bool menuOpen, Action save)
	{
		KosatkaShop.Tick();
		if (s == null) return;
		if (!KosatkaCore.Owned(s))
		{
			if (sub != null) DeleteSub();
			return;
		}
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists()) return;
		if (missile != null && missile.Active) { missile.Tick(); return; }
		if (weapons != null && weapons.Visible) { pool.Process(); MenuWheel.Tick(pool); return; }

		if (!inside && ReloadResume.Pending("kosatka"))
		{
			int cur = ReloadResume.PlayerInterior();
			if (cur != 0 && cur == FindInterior() && ReloadResume.Claim("kosatka"))
			{
				interiorId = cur;
				inside = true;
				hatchArmed = false;
				nextAction = Game.GameTime + 1200;
				Vector3 boat = KosatkaCore.Position(s);
				if (boat != Vector3.Zero) InteriorMapFix.Resume(boat);
				ReloadResume.Log("kosatka", "interior " + cur);
			}
		}
		if (inside)
		{
			TickInside(s, me, menuOpen || KosatkaShop.Visible, save);
			return;
		}

		if (KosatkaCore.Out(s) && (sub == null || !sub.Exists()))
		{
			Vector3 at = KosatkaCore.Position(s);
			if (at != Vector3.Zero && me.Position.DistanceTo2D(at) < 500f)
			{
				sub = Spawn(s, at, KosatkaCore.Heading(s));
			}
		}
		if (sub == null || !sub.Exists()) return;
		if (sub.IsDead)
		{
			Notification.PostTicker("Kosatka повреждена и ушла на ремонт. Её можно вызвать снова.", isImportant: true);
			sub.MarkAsNoLongerNeeded();
			sub = null;
			KosatkaCore.SetOut(s, false, Vector3.Zero, 0f);
			try { save?.Invoke(); } catch { }
			return;
		}
		if (settleLogAt > 0 && Game.GameTime > settleLogAt)
		{
			settleLogAt = 0;
			Settle(sub);
		}
		if (Game.GameTime % 3000 < 20)
		{
			KosatkaCore.SetOut(s, true, sub.Position, sub.Heading);
		}
		TickSonar(s, me);
		TickHelpers(s, me, save);
		if (menuOpen || KosatkaShop.Visible || Game.GameTime < nextAction) return;

		bool driving = me.IsInVehicle(sub) && sub.Driver == me;
		if (driving && sub.IsPositionFrozen) { sub.IsPositionFrozen = false; Anchor(sub, false); }
		if (wasDriving && !driving) settleLogAt = Game.GameTime + 3000;
		wasDriving = driving;

		if (me.IsInVehicle(sub))
		{
			if (sub.Speed < 2f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Спуститься внутрь Kosatka");
				if (Game.IsControlJustPressed(Control.Context)) { Anchor(sub, true); Enter(s, me, false); }
			}
			return;
		}
		if (me.IsInVehicle()) return;
		for (int i = 0; i < DeckDoors.Length; i++)
		{
			if (me.Position.DistanceTo(sub.GetOffsetPosition(DeckDoors[i])) < DeckDoorRadius[i])
			{
				GssiHint.Frame(L("MP_SUB_ENTER", "~INPUT_CONTEXT~ Войти в Kosatka"));
				if (Game.IsControlJustPressed(Control.Context)) Enter(s, me, false);
				return;
			}
		}
	}

	private static void TickSonar(PlayerState s, Ped me)
	{
		if (!KosatkaCore.Has(s, KosatkaCore.AddSonar) || !me.IsInVehicle(sub) || Game.GameTime < sonarAt) return;
		sonarAt = Game.GameTime + 20000;
		Audio.PlaySoundFrontendAndForget("Beep_Green", "DLC_HEIST_HACKING_SNAKE_SOUNDS");
	}

	private static void TickHelpers(PlayerState s, Ped me, Action save)
	{
		if (sparrow != null && sparrow.Exists() && me.IsInVehicle(sparrow) && sparrow.IsStopped && !sparrow.IsInAir && me.Position.DistanceTo(sub.GetOffsetPosition(HeliPad)) < 22f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Оставить Sparrow на Kosatka");
			if (Game.IsControlJustPressed(Control.Context))
			{
				me.Task.LeaveVehicle(LeaveVehicleFlags.WarpOut);
				sparrow.Delete();
				sparrow = null;
				BusinessKit.MoveSafe(me, sub.GetOffsetPosition(DeckExit), sub.Heading);
				nextAction = Game.GameTime + 1500;
			}
			return;
		}
		if (avisa != null && avisa.Exists() && me.IsInVehicle(avisa) && me.Position.DistanceTo(sub.GetOffsetPosition(MoonPool)) < 16f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Завести Avisa в Moon Pool");
			if (Game.IsControlJustPressed(Control.Context))
			{
				me.Task.LeaveVehicle(LeaveVehicleFlags.WarpOut);

				if (Enter(s, me, true))
				{
					avisa.Delete();
					avisa = null;
				}
			}
		}
	}

	private static int FindInterior()
	{
		Function.Call(Hash.REQUEST_COLLISION_AT_COORD, InteriorOrigin.X, InteriorOrigin.Y, InteriorOrigin.Z);
		int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, InteriorOrigin.X, InteriorOrigin.Y, InteriorOrigin.Z, InteriorName);
		if (id == 0) id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, Arrival.X, Arrival.Y, Arrival.Z);
		return id;
	}

	private static bool ApplySets(PlayerState s, int id)
	{
		bool changed = false;
		Action<string, bool> set = delegate(string name, bool on)
		{
			bool active = Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, id, name);
			if (on && !active) { Function.Call(Hash.ACTIVATE_INTERIOR_ENTITY_SET, id, name); changed = true; }
			else if (!on && active) { Function.Call(Hash.DEACTIVATE_INTERIOR_ENTITY_SET, id, name); changed = true; }
		};
		bool workshop = KosatkaCore.Has(s, KosatkaCore.AddWorkshop);
		set("entity_set_brig", !workshop);
		set("entity_set_weapons", workshop);
		set("entity_set_hatch_lights_off", true);
		set("entity_set_hatch_lights_on", true);
		return changed;
	}

	private static bool Enter(PlayerState s, Ped me, bool viaPool)
	{
		nextAction = Game.GameTime + 1500;
		bool faded = Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT);
		if (!faded) { Screen.FadeOut(400); Script.Wait(450); }
		try
		{
			int id = 0;
			int until = Game.GameTime + 6000;
			while (Game.GameTime < until)
			{
				id = FindInterior();
				if (id != 0)
				{
					BusinessKit.EnableOnce(id);
					if (Function.Call<bool>(Hash.IS_INTERIOR_READY, id)) break;
				}
				Script.Wait(50);
			}
			if (id == 0 || !Function.Call<bool>(Hash.IS_INTERIOR_READY, id))
			{
				GssiLog.Write("kosatka: interior " + InteriorName + " not ready (id " + id + ") - player not moved");
				Notification.PostTicker("~r~Интерьер Kosatka не загрузился.~s~ Попробуйте ещё раз.", isImportant: true);
				return false;
			}
			interiorId = id;
			if (ApplySets(s, id)) BusinessKit.RefreshIfLoaded(id, "kosatka");
			Vector3 outside = (sub != null && sub.Exists()) ? sub.Position : me.Position;
			if (me.IsInVehicle()) { me.Task.LeaveVehicle(LeaveVehicleFlags.WarpOut); Script.Wait(100); }
			wasDriving = false;
			Settle(sub);
			if (!BusinessKit.MoveSafe(me, viaPool ? PoolArrival : Arrival, viaPool ? 0f : ArrivalHeading, fade: false))
			{
				Notification.PostTicker("~r~Интерьер Kosatka не загрузился.", isImportant: true);
				return false;
			}
			InteriorMapFix.Resume(outside);
			inside = true;
			hatchArmed = false;
			nextAction = Game.GameTime + 1200;
			GssiLog.Write("kosatka: entered (interior " + id + (viaPool ? ", moon pool" : "") + ")");
			return true;
		}
		finally
		{
			if (!faded) { Script.Wait(250); Screen.FadeIn(600); }
		}
	}

	private static void CloseInside()
	{
		if (weapons != null && weapons.Visible) pool.HideAll();
		inside = false;
	}

	private static void Leave(PlayerState s, Ped me, int how)
	{
		nextAction = Game.GameTime + 1500;
		if (sub == null || !sub.Exists())
		{

			Vector3 at = KosatkaCore.Position(s);
			int place = at != Vector3.Zero ? NearestPlace(at) : 0;
			int row = place * 3;
			sub = Spawn(s, at != Vector3.Zero ? new Vector3(at.X, at.Y, -8f) : new Vector3(Places[row, 0], Places[row, 1], -8f), at != Vector3.Zero ? KosatkaCore.Heading(s) : Places[row, 2]);
			if (sub == null) return;
			Script.Wait(500);
		}
		Screen.FadeOut(400);
		Script.Wait(450);
		try
		{
			CloseInside();
			Vector3 to;
			float heading = sub.Heading;
			if (how == 1)
			{
				to = sub.GetOffsetPosition(new Vector3(9f, -20f, -4f));
				Function.Call(Hash.SET_ENABLE_SCUBA, me.Handle, true);
				Function.Call(Hash.SET_PED_MAX_TIME_UNDERWATER, me.Handle, 600f);
			}
			else
			{
				to = sub.GetOffsetPosition(DeckExit);
			}
			if (!BusinessKit.MoveSafe(me, to, heading, fade: false))
			{

				GssiLog.Write("kosatka: leave failed");
				return;
			}
			if (how == 2)
			{
				sub.IsPositionFrozen = false;
				Anchor(sub, false);
				me.SetIntoVehicle(sub, VehicleSeat.Driver);
			}
			GssiLog.Write("kosatka: left " + (how == 0 ? "to deck" : how == 1 ? "to water" : "to helm"));
		}
		finally
		{
			Script.Wait(250);
			Screen.FadeIn(600);
		}
	}

	private static bool Near(Ped me, Vector3 at, float r)
	{
		return me.Position.DistanceTo(at) < r;
	}

	private static bool Prompt(Ped me, Vector3 at, float r, string text)
	{
		if (!Near(me, at, r)) return false;
		GssiHint.Frame(text);
		return Game.IsControlJustPressed(Control.Context);
	}

	private static void TickInside(PlayerState s, Ped me, bool menuOpen, Action save)
	{
		if (me.IsDead || me.Position.DistanceTo(InteriorOrigin) > 120f)
		{

			GssiLog.Write("kosatka: left interior without the hatch");
			CloseInside();
			return;
		}
		if (!hatchArmed && !Near(me, Hatch, 2.2f)) hatchArmed = true;
		if (menuOpen || Game.GameTime < nextAction) return;
		if (hatchArmed && Prompt(me, Hatch, 1.3f, "~INPUT_CONTEXT~ Выйти на палубу Kosatka"))
		{
			Leave(s, me, 0);
			return;
		}
		if (Prompt(me, ScubaUpper, 1.3f, "~INPUT_CONTEXT~ Надеть акваланг и выйти в воду") || Prompt(me, ScubaLower, 1.3f, "~INPUT_CONTEXT~ Надеть акваланг и выйти в воду"))
		{
			Leave(s, me, 1);
			return;
		}
		if (Prompt(me, Helm, 1.4f, "~INPUT_CONTEXT~ " + L("SUB_BLIP_H", "Штурвал") + " — вести лодку"))
		{
			Leave(s, me, 2);
			return;
		}
		if (Prompt(me, Planning, 1.8f, "~INPUT_CONTEXT~ Стол планирования: Кайо-Перико"))
		{
			nextAction = Game.GameTime + 800;
			try
			{
				if (OpenPlanning != null) OpenPlanning();
				else Heists.HeistMenu.Open();
			}
			catch (Exception ex) { GssiLog.Write("kosatka planning: " + ex.Message); }
			return;
		}
		if (Near(me, Periscope, 1.2f))
		{
			GssiHint.Frame(L("SUB_BLIP_P", "Перископ") + ": скоро");
			return;
		}
		if (Near(me, MissileSeat, 1.4f))
		{
			if (!KosatkaCore.Has(s, KosatkaCore.AddMissiles))
			{
				GssiHint.Frame("Управляемые ракеты не установлены (меню Kosatka → улучшения).");
				return;
			}
			GssiHint.Frame("~INPUT_CONTEXT~ " + L("SUB_BLIP_RM", "Управляемые ракеты"));
			if (Game.IsControlJustPressed(Control.Context) && sub != null && sub.Exists())
			{
				if (missile == null) missile = new TerrorbyteDrone();
				missile.StartMissile(sub.GetOffsetPosition(new Vector3(0f, 10f, 20f)));
				nextAction = Game.GameTime + 1000;
			}
			return;
		}
		if (KosatkaCore.Has(s, KosatkaCore.AddWorkshop) && Prompt(me, Workshop, 1.6f, "~INPUT_CONTEXT~ " + L("BLIP_567", "Мастерская оружия")))
		{
			if (weapons == null) weapons = new MocWeaponWorkshop(pool);
			weapons.Open(s, save);
			return;
		}
		if (KosatkaCore.Has(s, KosatkaCore.AddSparrow) && Prompt(me, SparrowPad, 1.6f, "~INPUT_CONTEXT~ Вылететь на Sparrow"))
		{
			LaunchHelper(s, me, true);
			return;
		}
		if (KosatkaCore.Has(s, KosatkaCore.AddAvisa) && Prompt(me, AvisaPool, 1.6f, "~INPUT_CONTEXT~ Выйти на Avisa через Moon Pool"))
		{
			LaunchHelper(s, me, false);
		}
	}

	private static void LaunchHelper(PlayerState s, Ped me, bool heli)
	{
		nextAction = Game.GameTime + 1500;
		if (sub == null || !sub.Exists()) { Notification.PostTicker("~y~Лодки нет рядом — выйдите через люк.", isImportant: true); return; }
		Model model = new Model(heli ? "seasparrow2" : "avisa");
		if (!model.IsInCdImage || !model.Request(5000)) { Notification.PostTicker("~r~Модель не загрузилась.", isImportant: true); return; }
		Screen.FadeOut(400);
		Script.Wait(450);
		try
		{
			CloseInside();
			Vehicle old = heli ? sparrow : avisa;
			if (old != null && old.Exists()) old.Delete();
			Vector3 at = sub.GetOffsetPosition(heli ? HeliPad + new Vector3(0f, 0f, 1.2f) : MoonPool);
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
			Vehicle v = World.CreateVehicle(model, at, sub.Heading);
			model.MarkAsNoLongerNeeded();
			if (v == null) { GssiLog.Write("kosatka: helper create failed"); return; }
			v.IsPersistent = true;
			if (heli) sparrow = v; else avisa = v;
			me.SetIntoVehicle(v, VehicleSeat.Driver);
			if (heli) v.IsEngineRunning = true;
			GssiLog.Write("kosatka: launched " + (heli ? "sparrow" : "avisa"));
		}
		finally
		{
			Script.Wait(250);
			Screen.FadeIn(600);
		}
	}

	internal static void Cleanup()
	{
		try { KosatkaShop.Cleanup(); } catch { }
		try { missile?.Stop(); } catch { }
		try { pool.HideAll(); } catch { }
		inside = false;

		Ped me = Game.Player.Character;
		foreach (Vehicle v in new[] { sub, sparrow, avisa })
		{
			try
			{
				if (v == null || !v.Exists()) continue;
				if (me != null && me.Exists() && me.IsInVehicle(v))
				{
					if (v.AttachedBlip != null && v.AttachedBlip.Exists()) v.AttachedBlip.Delete();
					v.IsPersistent = false;
					v.MarkAsNoLongerNeeded();
				}
				else
				{
					v.Delete();
				}
			}
			catch { }
		}
		sub = null;
		sparrow = null;
		avisa = null;
	}
}
