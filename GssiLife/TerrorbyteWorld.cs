using System;
using System.Globalization;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;

namespace GssiLife;

internal sealed class TerrorbyteWorld
{
	private static readonly Vector3 Probe = new Vector3(-1421.0149f, -3012.5867f, -80f);

	private static readonly Vector3 Arrival = new Vector3(-1419.8589f, -3012.3894f, -80f);

	private static readonly Vector3 NervePoint = new Vector3(-1421.199f, -3012.91f, -79f);

	private static readonly Vector3 DroneSeat = new Vector3(-1421.9f, -3011.691f, -79.397f);

	private static readonly Vector3 MissileSeat = new Vector3(-1420.23f, -3010.14f, -79.397f);

	private static readonly Vector3 WeaponPoint = new Vector3(-1423.21f, -3015.9548f, -78.5961f);

	private readonly OfficeGarageInterior interior = new OfficeGarageInterior();

	private readonly ObjectPool pool = new ObjectPool();

	private readonly MocWeaponWorkshop weapons;

	private readonly TerrorbyteDrone drone = new TerrorbyteDrone();

	private Vehicle truck;

	private static readonly Vector3 ParkSpot = new Vector3(-1511.6625f, -2993.642f, -83.2073f);

	private const float ParkHeading = 90f;

	private Vehicle parked;

	private int nextParkCheck;

	private int nextOrderCheck;

	private Prop screenProp;

	private Scaleform movie;

	private bool inside;

	private int nextDoor;

	private int eventResult = -1;

	private int resultExpires;

	private int screenId;

	internal Func<int, int> StartJob;

	internal Action<Vehicle> OpenVehicleWorkshop;

	private bool overlay;

	private int pendingJob = -1;

	private static readonly string[] JobNames = new string[4] { "Robbery in Progress", "Data Sweep", "Targeted Data", "Diamond Shopping" };

	internal bool Inside => inside;

	internal static TerrorbyteWorld Instance;

	internal TerrorbyteWorld()
	{
		Instance = this;
		weapons = new MocWeaponWorkshop(pool);
	}

	internal bool ManagesVehicle(Vehicle v)
	{
		return v != null && (v == truck || v == parked);
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static Vector3 SavedPos(PlayerState s)
	{
		string value;
		float result;
		Func<string, float> func = (string k) => (s.Data.TryGetValue(k, out value) && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result)) ? result : 0f;
		return new Vector3(func("tb.x"), func("tb.y"), func("tb.z"));
	}

	private static Vector3 lastTruckPos = Vector3.Zero;
	private static void SavePos(PlayerState s, Vehicle v)
	{
		lastTruckPos = v.Position;
		s.Data["tb.x"] = v.Position.X.ToString(CultureInfo.InvariantCulture);
		s.Data["tb.y"] = v.Position.Y.ToString(CultureInfo.InvariantCulture);
		s.Data["tb.z"] = v.Position.Z.ToString(CultureInfo.InvariantCulture);
		s.Data["tb.h"] = v.Heading.ToString(CultureInfo.InvariantCulture);
	}

	private Vehicle Spawn(PlayerState s, Vector3 at, float heading)
	{
		Model model = new Model("terbyte");
		if (!model.IsInCdImage || !model.Request(5000))
		{
			Notification.PostTicker("~r~Модель Терробайт не загрузилась.", isImportant: true);
			return null;
		}
		Vehicle vehicle = World.CreateVehicle(model, at, heading);
		MissionCar.Mark(vehicle);
		model.MarkAsNoLongerNeeded();
		if (vehicle == null)
		{
			return null;
		}
		vehicle.IsPersistent = true;
		ApplyLook(vehicle, TerrorbyteCore.Livery(s));
		Blip blip = vehicle.AddBlip();
		blip.Sprite = BlipSprite.Terrorbyte;
		OwnBlip.Style(blip);
		blip.Name = "Терробайт";
		return vehicle;
	}

	internal void Deliver(PlayerState state, Vector3 near, Action save)
	{
		if (!TerrorbyteCore.Owned(state))
		{
			return;
		}
		Ped character = Game.Player.Character;
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(450);
		try
		{
			DropParked();
			if (truck != null && truck.Exists())
			{
				truck.Delete();
			}
			float heading;
			Vector3 at = SpawnSpots.Car(near, out heading);
			truck = Spawn(state, at, heading);
			if (truck != null)
			{
				character.SetIntoVehicle(truck, VehicleSeat.Driver);
				TerrorbyteCore.SetOut(state, v: true);
				SavePos(state, truck);
				try
				{
					save();
					return;
				}
				catch
				{
					return;
				}
			}
		}
		finally
		{
			GTA.UI.Screen.FadeIn(600);
		}
	}

	internal void Store(PlayerState state, Action save)
	{
		if (truck != null && truck.Exists())
		{
			if (Game.Player.Character.IsInVehicle(truck))
			{
				Game.Player.Character.Task.LeaveVehicle(LeaveVehicleFlags.WarpOut);
			}
			truck.Delete();
		}
		truck = null;
		TerrorbyteCore.SetOut(state, v: false);
		try
		{
			save();
		}
		catch
		{
		}
	}

	internal static void ApplyLook(Vehicle v, int livery)
	{
		if (v == null || !v.Exists()) return;
		Function.Call(Hash.SET_VEHICLE_MOD_KIT, v.Handle, 0);
		Function.Call(Hash.SET_VEHICLE_COLOUR_COMBINATION, v.Handle, 0);
		int count = Function.Call<int>(Hash.GET_NUM_VEHICLE_MODS, v.Handle, 48);
		if (livery >= 0 && livery < count)
		{
			Function.Call(Hash.SET_VEHICLE_MOD, v.Handle, 48, livery, false);
		}
		else
		{
			Function.Call(Hash.REMOVE_VEHICLE_MOD, v.Handle, 48);
		}
	}

	internal void ShowLook(int livery)
	{
		ApplyLook(truck, livery);
		ApplyLook(parked, livery);
	}

	internal bool Visible
	{
		get
		{
			Vector3 me = Game.Player.Character.Position;
			return (truck != null && truck.Exists() && truck.Position.DistanceTo(me) < 150f) || (parked != null && parked.Exists());
		}
	}

	internal void Tick(PlayerState state, bool menuOpen, Action save, Vector3 clubGarage)
	{
		TerrorbyteShop.Tick();
		if (Game.GameTime >= nextOrderCheck)
		{
			nextOrderCheck = Game.GameTime + 1000;
			TerrorbyteCore.ClubId(state);
		}
		if (!TerrorbyteCore.Owned(state))
		{
			if (truck != null && truck.Exists())
			{
				truck.Delete();
			}
			truck = null;
			DropParked();
			return;
		}
		Ped character = Game.Player.Character;
		if (character == null || !character.Exists())
		{
			return;
		}
		TickParked(state, character);
		if (inside)
		{
			TickInside(state, character, menuOpen, save);
			return;
		}
		if (TerrorbyteCore.Out(state) && (truck == null || !truck.Exists()))
		{
			Vector3 vector = SavedPos(state);
			if (vector != Vector3.Zero && character.Position.DistanceTo(vector) < 300f)
			{
				float result = 0f;
				if (state.Data.TryGetValue("tb.h", out var value))
				{
					float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result);
				}
				truck = Spawn(state, vector, result);
			}
		}
		if (truck == null || !truck.Exists())
		{
			return;
		}
		if (truck.IsDead)
		{
			Notification.PostTicker("Терробайт уничтожен. Его можно вызвать снова.", isImportant: true);
			truck.MarkAsNoLongerNeeded();
			truck = null;
			TerrorbyteCore.SetOut(state, v: false);
			try
			{
				save();
				return;
			}
			catch
			{
				return;
			}
		}
		if (Game.GameTime % 3000 < 20)
		{
			SavePos(state, truck);
		}
		if (menuOpen || Game.GameTime < nextDoor)
		{
			return;
		}
		if (character.IsInVehicle(truck) && clubGarage != Vector3.Zero && truck.Position.DistanceTo(clubGarage) < 10f && truck.Speed < 2f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ Поставить Терробайт в гараж клуба");
			if (Game.IsControlJustPressed(Control.Context))
			{
				GTA.UI.Screen.FadeOut(400);
				Script.Wait(450);
				Store(state, save);
				GTA.UI.Screen.FadeIn(500);
			}
			return;
		}
		Vector3 offsetPosition = truck.GetOffsetPosition(new Vector3(0f, -6f, 0f));
		if (!character.IsInVehicle() && character.Position.DistanceTo(offsetPosition) < 2.5f)
		{
			GssiHint.Frame("~INPUT_CONTEXT~ " + L("HACKER_ENTER0", "Войти в Nerve Center").Replace("Press ~INPUT_CONTEXT~ to e", "E"));
			if (Game.IsControlJustPressed(Control.Context))
			{
				Enter(state, character, null);
			}
		}
		else if (character.IsInVehicle() && character.CurrentVehicle.Model == new Model("oppressor2") && TerrorbyteCore.Has(state, 3) && character.Position.DistanceTo(offsetPosition) < 4f)
		{
			GssiHint.Frame(L("HACKER_ENTER0", "~INPUT_CONTEXT~ Заехать в Nerve Center"));
			if (Game.IsControlJustPressed(Control.Context) && !VehicleWorkshop.Visible)
			{

				VehicleWorkshop.Open(character.CurrentVehicle, "Мастерская Терробайта");
			}
		}
	}

	private void TickParked(PlayerState state, Ped me)
	{
		if (Game.GameTime < nextParkCheck)
		{
			return;
		}
		nextParkCheck = Game.GameTime + 500;
		bool want = !TerrorbyteCore.Out(state) && !inside && me.Position.DistanceTo(ParkSpot) < 60f && B5Ready();
		if (want && (parked == null || !parked.Exists()))
		{
			parked = SpawnParked(state);
		}
		else if (!want && parked != null)
		{
			DropParked();
		}
	}

	private static bool B5Ready()
	{
		int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, ParkSpot.X, ParkSpot.Y, ParkSpot.Z);
		return id != 0 && Function.Call<bool>(Hash.IS_INTERIOR_READY, id) && Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, id, "Int02_ba_floor05") && Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, id, "Int02_ba_truckmod");
	}

	private static Vehicle SpawnParked(PlayerState s)
	{
		Model model = new Model("terbyte");
		if (!model.IsInCdImage || !model.Request(3000))
		{
			GssiLog.Write("terrorbyte: B5 model not loaded");
			return null;
		}
		Vehicle v = World.CreateVehicle(model, ParkSpot, ParkHeading);
		MissionCar.Mark(v);
		model.MarkAsNoLongerNeeded();
		if (v == null || !v.Exists())
		{
			GssiLog.Write("terrorbyte: B5 spawn failed");
			return null;
		}
		v.IsPersistent = true;
		v.IsPositionFrozen = true;
		v.PositionNoOffset = ParkSpot;
		v.Heading = ParkHeading;
		v.IsInvincible = true;
		ApplyLook(v, TerrorbyteCore.Livery(s));
		Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, false, true, false);
		Function.Call(Hash.SET_VEHICLE_DOORS_LOCKED, v.Handle, 2);
		Function.Call(Hash.SET_VEHICLE_DIRT_LEVEL, v.Handle, 0f);
		GssiLog.Write("terrorbyte: parked on B5");
		return v;
	}

	private void DropParked()
	{
		if (parked != null && parked.Exists())
		{
			parked.Delete();
			GssiLog.Write("terrorbyte: B5 truck removed");
		}
		parked = null;
	}

	private void Enter(PlayerState state, Ped me, Vehicle with)
	{
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(450);
		if (!interior.Load("ba_int_placement_ba_interior_2_dlc_int_03_ba_milo_", Probe))
		{
			GTA.UI.Screen.FadeIn(300);
			Notification.PostTicker("~r~Интерьер Терробайт не загрузился.", isImportant: true);
			return;
		}
		ApplySets(state);

		bool moved;
		try
		{
			moved = BusinessKit.MoveSafe(me, Arrival, 91.44f, false);
		}
		finally
		{
			GTA.UI.Screen.FadeIn(600);
		}
		if (!moved)
		{
			interior.Dispose();
			Notification.PostTicker("~r~Интерьер Терробайт не прогрузился, попробуйте ещё раз.", isImportant: true);
			GssiLog.Write("terrorbyte: enter failed - player not moved");
			return;
		}
		Model model = new Model("ba_prop_battle_hacker_screen");
		if (model.Request(2000))
		{
			screenProp = World.CreateProp(model, new Vector3(-1421.435f, -3013.8008f, -79.055f), dynamic: false, placeOnGround: false);
			if (screenProp != null)
			{
				Function.Call(Hash.SET_ENTITY_ROTATION, screenProp.Handle, -20f, 0f, -20f, 2, true);
				screenProp.IsPositionFrozen = true;
			}
			model.MarkAsNoLongerNeeded();
		}
		inside = true;
		nextDoor = Game.GameTime + 1200;
		GssiLog.Write("terrorbyte: entered");
	}

	private void ApplySets(PlayerState state)
	{
		int id = interior.InteriorId;
		if (id == 0)
		{
			return;
		}
		int tint = TerrorbyteCore.Tint(state) + 1;
		int num = TerrorbyteCore.Decal(state) + 1;
		Action<string, bool> action = delegate(string nm, bool on)
		{
			Function.Call(on ? Hash.ACTIVATE_INTERIOR_ENTITY_SET : Hash.DEACTIVATE_INTERIOR_ENTITY_SET, id, nm);
			if (on)
			{
				Function.Call(Hash.SET_INTERIOR_ENTITY_SET_TINT_INDEX, id, nm, tint);
			}
		};
		action("Int_03_ba_Tint", arg2: true);
		for (int i = 1; i <= 9; i++)
		{
			action("Int_03_ba_Light_Rig" + i, i == tint);
		}
		for (int i = 1; i <= 25; i++)
		{
			action("Int_03_ba_Design_" + i.ToString("00"), i == num);
		}
		action("Int_03_ba_weapons_mod", TerrorbyteCore.Has(state, 2));
		action("Int_03_ba_drone", TerrorbyteCore.Has(state, 1));
		action("Int_03_ba_bikemod", TerrorbyteCore.Has(state, 3));

		if (BusinessKit.SetsChanged(id, "tb|" + tint + "|" + num + "|" + TerrorbyteCore.Has(state, 1) + TerrorbyteCore.Has(state, 2) + TerrorbyteCore.Has(state, 3)))
		{
			BusinessKit.RefreshIfLoaded(id, "terrorbyte");
			GssiLog.Write("terrorbyte: sets changed - refresh");
		}
	}

	private void Leave(Ped me)
	{
		CloseScreen();
		drone.Stop();
		if (screenProp != null && screenProp.Exists())
		{
			screenProp.Delete();
		}
		screenProp = null;
		if (me != null && me.Exists() && !me.IsDead)
		{

			Vector3 to = Vector3.Zero;
			float heading = 0f;
			if (truck != null && truck.Exists())
			{
				to = truck.GetOffsetPosition(new Vector3(0f, -7f, 0f));
				heading = truck.Heading + 180f;
			}
			else if (lastTruckPos != Vector3.Zero)
			{
				to = lastTruckPos + new Vector3(0f, 0f, 1f);
			}
			if (to == Vector3.Zero || !BusinessKit.MoveSafe(me, to, heading))
			{
				Notification.PostTicker("~r~GssiLife:~s~ не удалось выйти из Терробайт, попробуйте ещё раз", isImportant: true);
				GssiLog.Write("terrorbyte: leave failed - stay inside");
				nextDoor = Game.GameTime + 1200;
				return;
			}
		}
		interior.Dispose();
		inside = false;
		nextDoor = Game.GameTime + 1200;
	}

	private bool Prompt(Ped me, Vector3 at, float r, string text)
	{
		if (me.Position.DistanceTo(at) > r)
		{
			return false;
		}
		GssiHint.Frame(text);
		return Game.IsControlJustPressed(Control.Context);
	}

	private void TickInside(PlayerState state, Ped me, bool menuOpen, Action save)
	{
		if (movie != null)
		{
			TickScreen();
		}
		else if (drone.Active)
		{
			drone.Tick();
		}
		else if (weapons.Visible)
		{
			pool.Process();
			MenuWheel.Tick(pool);
		}
		else if (me.IsDead || me.Position.DistanceTo(Probe) > 40f)
		{
			Leave(null);
		}
		else if (!menuOpen && Game.GameTime >= nextDoor)
		{
			if (Prompt(me, Arrival, 1.2f, "~INPUT_CONTEXT~ Выйти из Терробайт"))
			{
				Leave(me);
			}
			else if (Prompt(me, NervePoint, 1f, "~INPUT_CONTEXT~ Nerve Center"))
			{
				OpenScreen(state);
			}
			else if (TerrorbyteCore.Has(state, 1) && Prompt(me, DroneSeat, 1f, L("MP_HTRUCK_T_1", "~INPUT_CONTEXT~ Управлять дроном")))
			{
				drone.Start((truck != null && truck.Exists()) ? truck.GetOffsetPosition(new Vector3(0f, 0f, 4f)) : (me.Position + new Vector3(0f, 0f, 3f)));
			}
			else if (TerrorbyteCore.Has(state, 0) && Prompt(me, MissileSeat, 1f, L("MP_SUBSEAT_2", "~INPUT_CONTEXT~ Управляемая ракета")))
			{
				drone.StartMissile((truck != null && truck.Exists()) ? truck.GetOffsetPosition(new Vector3(0f, 0f, 5f)) : (me.Position + new Vector3(0f, 0f, 3f)));
			}
			else if (TerrorbyteCore.Has(state, 2) && Prompt(me, WeaponPoint, 1.5f, "~INPUT_CONTEXT~ " + L("BLIP_567", "Мастерская оружия")))
			{
				weapons.Open(state, save);
			}
		}
	}

	private void OpenScreen(PlayerState state)
	{
		movie = new Scaleform("hacker_truck_desktop");
		int num = Game.GameTime + 3000;
		while (!movie.IsLoaded && Game.GameTime < num)
		{
			Script.Yield();
		}
		if (!movie.IsLoaded)
		{
			movie.Dispose();
			movie = null;
			Notification.PostTicker("~r~Nerve Center не загрузился.", isImportant: true);
		}
		else
		{
			screenId = 0;
			movie.CallFunction("SHOW_SCREEN", 0);
		}
	}

	private void CloseScreen()
	{
		if (movie != null)
		{
			movie.Dispose();
		}
		movie = null;
		eventResult = -1;
	}

	private static bool Pressed(int c)
	{
		return Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 2, c) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, c);
	}

	private void TickScreen()
	{

		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_RELEASED, 2, 237) || Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_RELEASED, 2, 201))
		{
			movie?.CallFunction("SET_INPUT_RELEASE_EVENT", 201f, -1f, -1f, -1f, -1f);
		}
		Game.DisableAllControlsThisFrame();

		Function.Call(Hash.HIDE_HUD_AND_RADAR_THIS_FRAME);
		float num = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 239);
		float num2 = Function.Call<float>(Hash.GET_DISABLED_CONTROL_NORMAL, 0, 240);
		movie.CallFunction("SET_MOUSE_INPUT", num, num2);
		movie.Render2D();
		if (Pressed(200) || Pressed(202) || Pressed(177))
		{
			if (overlay)
			{
				overlay = false;
				movie.CallFunction("HIDE_OVERLAY");
				movie.CallFunction("HIDE_JOB_OVERLAY");
			}
			else if (screenId != 0)
			{
				screenId = 0;
				movie.CallFunction("SHOW_SCREEN", 0);
			}
			else
			{
				CloseScreen();
			}
			return;
		}
		if (eventResult < 0 && (Pressed(237) || Pressed(201)))
		{
			movie.CallFunction("SET_INPUT_EVENT", 201f, -1f, -1f, -1f, -1f);
			if (Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, "GET_CURRENT_SELECTION"))
			{
				eventResult = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
				resultExpires = Game.GameTime + 800;
			}
		}
		if (eventResult >= 0 && Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, eventResult))
		{
			int sel = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, eventResult);
			eventResult = -1;
			Handle(sel);
		}
		else if (eventResult >= 0 && Game.GameTime >= resultExpires)
		{
			eventResult = -1;
		}
	}

	private void Overlay(string title, string text, bool confirm)
	{
		overlay = true;
		Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, "SHOW_OVERLAY");
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, title);
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
		Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_PLAYER_NAME_STRING, text);
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, confirm ? "WHOUSE_CONF" : "OR_OVRLY_OK");
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
		Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, confirm ? "WHOUSE_CANC" : "");
		Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
		Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
	}

	private void Handle(int sel)
	{
		if (overlay)
		{
			overlay = false;
			movie.CallFunction("HIDE_OVERLAY");
			if (sel == 1 && pendingJob >= 0)
			{
				Launch(pendingJob);
			}
			pendingJob = -1;
		}
		else if (sel == 3)
		{
			screenId = 1;
			movie.CallFunction("CLEAR_JOBS");
			for (int i = 0; i < 4; i++)
			{
				Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie.Handle, "ADD_JOB");
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, i);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_PLAYER_NAME_STRING, JobNames[i]);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, -1);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 0);
				Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_PLAYER_NAME_STRING, "");
				Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
			}
			movie.CallFunction("SHOW_SCREEN", 1);
		}
		else if (sel >= 4 && sel <= 8)
		{
			pendingJob = sel;
			Overlay("HT_BW_LT", L("HT_BW_L0", "Начать?").Replace("~a~", "задание"), confirm: true);
		}
		else if (sel >= 9 && sel <= 12)
		{
			pendingJob = sel;
			Overlay("HT_BW_LT", L("HT_BW_L0", "Начать ~a~?").Replace("~a~", JobNames[sel - 9]), confirm: true);
		}
		else if (sel >= 0)
		{
			GssiLog.Write("terrorbyte screen: selection " + sel);
		}
	}

	private void Launch(int code)
	{
		int num = ((StartJob == null) ? 1 : StartJob(code));
		if (num == 0)
		{
			CloseScreen();
			Leave(Game.Player.Character);
		}
		else
		{
			Overlay("HT_BW_LT", L((num == 2) ? "HT_JOB_CD_1" : "HT_BW_L1", "Задание сейчас недоступно."), confirm: false);
		}
	}

	internal void Cleanup()
	{
		try { TerrorbyteShop.Cleanup(); } catch { }
		DropParked();
		CloseScreen();
		drone.Stop();
		if (screenProp != null && screenProp.Exists())
		{
			screenProp.Delete();
		}
		if (inside)
		{
			interior.Dispose();
		}
		if (truck != null && truck.Exists())
		{
			truck.IsPersistent = false;
			truck.MarkAsNoLongerNeeded();
		}
	}
}
