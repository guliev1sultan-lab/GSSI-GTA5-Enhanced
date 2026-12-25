using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal static class FacilityGarage
{
	internal const int Slots = 10;

	private const string KeyPrefix = "facility.garage.";

	private static readonly Vector3[] GateA =
	{
		new Vector3(1269.9204f, 2838.8105f, 47.932823f),
		new Vector3(37.443077f, 2617.0786f, 84.48035f),
		new Vector3(2752.0452f, 3910.4583f, 44.231087f),
		new Vector3(3390.898f, 5513.591f, 24.631634f),
		new Vector3(18.174688f, 6820.5527f, 14.349977f),
		new Vector3(-2234.361f, 2397.968f, 10.94035f),
		new Vector3(1.770509f, 3343.9802f, 39.84259f),
		new Vector3(2089.4424f, 1758.1127f, 102.98442f),
		new Vector3(1862.7549f, 271.46805f, 163.06104f)
	};

	private static readonly Vector3[] GateB =
	{
		new Vector3(1275.9943f, 2831.1091f, 55.3369f),
		new Vector3(32.24118f, 2625.1572f, 91.64202f),
		new Vector3(2758.6816f, 3903.411f, 51.613075f),
		new Vector3(3388.8047f, 5504.9336f, 32.13319f),
		new Vector3(21.718948f, 6829.47f, 21.49675f),
		new Vector3(-2224.618f, 2398.9312f, 18.389597f),
		new Vector3(-7.42424f, 3346.101f, 47.453766f),
		new Vector3(2082.894f, 1764.7306f, 109.85092f),
		new Vector3(1867.8094f, 268.3492f, 170.00294f)
	};

	private static readonly float[] GateW = { 7.5f, 7.5f, 7.5f, 7.5f, 7.5f, 7.5f, 7.5f, 6f, 6f };

	private static readonly float[] GateH = { 317.9513f, 310.9312f, 319.471f, 252.9161f, 75.021f, 360f, 162.2776f, 129.4351f, 232.9515f };

	private static readonly Vector3[] OutCar =
	{
		new Vector3(1265.1229f, 2836.949f, 47.1021f),
		new Vector3(50.6405f, 2633.902f, 79.4503f),
		new Vector3(2730.174f, 3890.294f, 42.435f),
		new Vector3(3372.053f, 5506.134f, 20.8174f),
		new Vector3(35.591f, 6836.608f, 13.288f),
		new Vector3(-2239.671f, 2390.2925f, 10.756f),
		new Vector3(25.9869f, 3349.7063f, 36.0366f),
		new Vector3(2073.0442f, 1725.9348f, 102.5096f),
		new Vector3(1856.3777f, 255.9146f, 162.7158f)
	};

	private static readonly float[] OutCarH = { 119.9996f, 305.1998f, 54.6f, 99.5999f, 274.4f, 189.2002f, 273.9994f, 225.2f, 147.6202f };

	internal static readonly Vector3 Lift = new Vector3(482.435f, 4812.798f, -59.383f);

	internal const float LiftHeading = 14f;

	internal static readonly Vector3 WorkshopCar = new Vector3(479.457f, 4816.46f, -56.4018f);

	private static readonly Vector3[] Spot =
	{
		new Vector3(501.7897f, 4766.7583f, -54.9925f),
		new Vector3(495.4695f, 4763.9717f, -54.9925f),
		new Vector3(488.6381f, 4763.1533f, -54.9925f),
		new Vector3(487.0779f, 4844.697f, -54.9927f),
		new Vector3(480.5577f, 4845.692f, -54.9924f),
		new Vector3(467.2904f, 4842.2373f, -54.9924f),
		new Vector3(462.2951f, 4837.969f, -54.9927f),
		new Vector3(467.9658f, 4774.106f, -54.9936f),
		new Vector3(512.3159f, 4784.7417f, -54.9936f),
		new Vector3(473.6382f, 4843.6323f, -54.9926f)
	};

	private static readonly float[] SpotH = { 30f, 15f, 0f, 160f, 180f, 210f, 230f, 29f, 177f, 195f };

	internal static readonly Vector3 AvengerSpot = new Vector3(471.1648f, 4800.919f, -54.304f);

	internal const float AvengerHeading = 105f;

	internal static readonly Vector3 AvengerBoardWest = new Vector3(482.2783f, 4787.4927f, -59.3939f);

	internal static readonly Vector3 AvengerBoardEast = new Vector3(494.8312f, 4791.169f, -59.393f);

	internal static readonly Vector3 AvengerHangar = new Vector3(487.6422f, 4792.5854f, -59.3939f);

	private static readonly Vector3 BoundsMin = new Vector3(275f, 4700f, -72f);

	private static readonly Vector3 BoundsMax = new Vector3(550f, 4945f, -32f);

	private static readonly string[] DoomsdayModels = { "DELUXO", "STROMBERG", "RIOT2", "CHERNOBOG", "BARRAGE", "KHANJALI", "THRUSTER" };

	internal static Action<Vehicle, Func<Vehicle, bool>> OpenWorkshop;

	internal static Func<Vehicle, bool> CanStore;

	private static readonly Vehicle[] cars = new Vehicle[Slots];

	private static bool spawned;

	private static int nextPrompt;

	private static bool liftArmed = true;

	private static ObjectPool poolField;

	private static NativeMenu liftMenu;

	private static ObjectPool pool => poolField ?? (poolField = new ObjectPool());

	internal static bool PlayerInside
	{
		get
		{
			Ped me = Game.Player.Character;
			return me != null && me.Exists() && InBounds(me.Position);
		}
	}

	internal static bool ManagesVehicle(Vehicle v)
	{
		if (v == null) return false;
		foreach (Vehicle c in cars)
		{
			if (c != null && c == v) return true;
		}
		return false;
	}

	private static string Key(int i) => KeyPrefix + i;

	internal static int Count(PlayerState s)
	{
		int n = 0;
		for (int i = 0; i < Slots; i++)
		{
			if (s.Data.ContainsKey(Key(i))) n++;
		}
		return n;
	}

	private static bool InBounds(Vector3 p)
	{
		return p.X > BoundsMin.X && p.X < BoundsMax.X && p.Y > BoundsMin.Y && p.Y < BoundsMax.Y && p.Z > BoundsMin.Z && p.Z < BoundsMax.Z;
	}

	private static Vector3 Entrance(int loc)
	{
		MazeBankData.Listing[] l = MazeBankData.Facilities;
		return (loc >= 0 && loc < l.Length) ? new Vector3(l[loc].X, l[loc].Y, l[loc].Z) : Vector3.Zero;
	}

	private static BusinessState Facility(PlayerState s)
	{
		return BusinessKit.Owned(s, FacilityCatalog.Category, GateA.Length, Entrance);
	}

	internal static bool IsDoomsday(Vehicle v)
	{
		if (v == null || !v.Exists()) return false;
		int h = v.Model.Hash;
		foreach (string m in DoomsdayModels)
		{
			if (Game.GenerateHash(m) == h) return true;
		}
		return false;
	}

	private static bool Storable(Vehicle v)
	{
		if (v == null || !v.Exists() || v.IsDead) return false;
		if (IsDoomsday(v)) return true;
		Model m = v.Model;
		if (m.Hash == Game.GenerateHash("AVENGER")) return false;
		return m.IsCar || m.IsBike || m.IsQuadBike;
	}

	private static float AngleDiff(float a, float b)
	{
		float d = Math.Abs((a - b) % 360f);
		return d > 180f ? 360f - d : d;
	}

	private static bool InGate(Vehicle v, int loc)
	{
		Vector3 a = GateA[loc], b = GateB[loc];
		float w = GateW[loc];
		bool inside = Function.Call<bool>(Hash.IS_ENTITY_IN_ANGLED_AREA, v.Handle, a.X, a.Y, a.Z, b.X, b.Y, b.Z, w, false, true, 0);
		if (!inside)
		{

			Vector3 front = v.Position + v.ForwardVector * 2f;
			inside = Function.Call<bool>(Hash.IS_POINT_IN_ANGLED_AREA, front.X, front.Y, front.Z, a.X, a.Y, a.Z, b.X, b.Y, b.Z, w, false, true);
		}
		return inside && AngleDiff(v.Heading, GateH[loc]) <= 75f;
	}

	internal static void Tick(PlayerState s, bool menuOpen, Action save)
	{
		if (VehicleWorkshop.Visible) menuOpen = true;
		if (liftMenu != null && liftMenu.Visible)
		{
			pool.Process();
			MenuWheel.Tick(pool);
			Ped who = Game.Player.Character;
			if (who == null || !who.Exists() || !who.IsInVehicle() || who.Position.DistanceTo(Lift) > 8f)
			{
				liftMenu.Visible = false;
			}
			return;
		}
		Ped me = Game.Player.Character;
		if (me == null || !me.Exists() || s == null) return;
		BusinessState b = Facility(s);
		bool inBounds = InBounds(me.Position);
		if (spawned && (!inBounds || me.IsDead || b == null))
		{
			Clear();
			return;
		}
		if (b == null || b.Location < 0 || b.Location >= GateA.Length) return;
		if (inBounds)
		{
			if (!spawned) TrySpawnAll(s, me);
			if (spawned) TickInside(s, b, me, menuOpen, save);
			return;
		}
		TickOutside(s, b, me, menuOpen, save);
	}

	private static void TickOutside(PlayerState s, BusinessState b, Ped me, bool menuOpen, Action save)
	{
		if (menuOpen || Game.GameTime < nextPrompt || !me.IsInVehicle()) return;
		Vehicle v = me.CurrentVehicle;
		if (v == null || v.Driver != me) return;
		int loc = b.Location;
		if (me.Position.DistanceTo(Entrance(loc)) > 40f || !InGate(v, loc)) return;
		if (!Storable(v) || (CanStore != null && !CanStore(v)))
		{
			GssiHint.Frame("Эту машину нельзя поставить в объект.");
			return;
		}
		int slot = -1;
		for (int i = 0; i < Slots; i++)
		{
			if (!s.Data.ContainsKey(Key(i))) { slot = i; break; }
		}
		if (slot < 0)
		{
			GssiHint.Frame("Ангар объекта заполнен (" + Slots + "/" + Slots + ").");
			return;
		}
		GssiHint.Frame("~INPUT_CONTEXT~ Въехать в объект на этой машине");
		if (!Game.IsControlJustPressed(Control.Context)) return;
		nextPrompt = Game.GameTime + 2500;
		DriveIn(s, b, me, v, slot, save);
	}

	private static void DriveIn(PlayerState s, BusinessState b, Ped me, Vehicle drove, int slot, Action save)
	{
		string snap = VehicleSnapshot.Capture(drove).Serialize();
		s.Data[Key(slot)] = snap;
		try
		{
			save();
		}
		catch (Exception ex)
		{
			s.Data.Remove(Key(slot));
			GssiLog.Write("facility garage: save failed - " + ex.Message);
			return;
		}
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(550);
		bool ok = false;
		Vector3 outside = me.Position;
		try
		{
			int id = LoadInterior(s, b);
			if (id == 0)
			{
				Notification.PostTicker("~r~Объект ещё не загрузился.~s~ Попробуйте чуть позже.", isImportant: true);
				return;
			}
			if (!BusinessKit.ReadyAt(Lift + new Vector3(0f, 0f, 1f), 8000))
			{
				Notification.PostTicker("~r~Ангар объекта не прогрузился.~s~ Попробуйте чуть позже.", isImportant: true);
				return;
			}

			Vehicle car = Spawn(snap, Lift + new Vector3(0f, 0f, 1.5f), LiftHeading);
			if (car == null)
			{
				Notification.PostTicker("~r~Не удалось поставить машину в ангар.", isImportant: true);
				GssiLog.Write("facility garage: spawn on lift failed, slot " + slot);
				return;
			}
			if (me.IsInVehicle(drove)) me.Task.WarpOutOfVehicle(drove);
			drove.Delete();
			cars[slot] = car;
			me.SetIntoVehicle(car, VehicleSeat.Driver);
			car.IsPositionFrozen = true;
			int until = Game.GameTime + 5000;
			while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, car))
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, Lift.X, Lift.Y, Lift.Z);
				Script.Wait(50);
			}
			car.IsPositionFrozen = false;
			car.PlaceOnGround();
			spawned = true;
			liftArmed = false;
			SpawnOthers(s, slot);
			InteriorMapFix.Resume(Entrance(b.Location));
			Script.Wait(800);
			if (car.Exists() && car.Position.Z < Lift.Z - 5f)
			{

				GssiLog.Write("facility garage: car fell through the hangar floor - returned outside");
				Clear();
				BusinessKit.MoveSafe(me, outside, -1f, fade: false);
				Notification.PostTicker("~r~Ангар не прогрузился, вы возвращены наружу.~s~ Машина стоит в ангаре.", isImportant: true);
				return;
			}
			ok = true;
			GssiLog.Write("facility garage: drove in " + b.Location + ", slot " + slot + ", cars " + Count(s));
		}
		finally
		{
			if (!ok && s.Data.ContainsKey(Key(slot)) && drove != null && drove.Exists())
			{

				s.Data.Remove(Key(slot));
				try { save(); } catch { }
			}
			GTA.UI.Screen.FadeIn(700);
			nextPrompt = Game.GameTime + 2500;
		}
	}

	private static int LoadInterior(PlayerState s, BusinessState b)
	{
		Vector3 p = FacilityCatalog.OnlineProbe;
		int id = Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS_WITH_TYPE, p.X, p.Y, p.Z, "xm_x17dlc_int_02");
		if (id == 0) id = Interiors.Wait(p);
		if (id == 0)
		{
			GssiLog.Write("facility garage: interior xm_x17dlc_int_02 not found");
			return 0;
		}
		BusinessKit.EnableOnce(id);
		int until = Game.GameTime + 6000;
		while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id) && Game.GameTime < until) Script.Wait(50);
		if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id))
		{
			GssiLog.Write("facility garage: interior " + id + " not ready");
			return 0;
		}
		PropertyDef def = PropertyRegistry.Find(FacilityCatalog.Category);
		if (def != null && def.Sets != null)
		{
			Dictionary<string, bool> want = new Dictionary<string, bool>();
			def.Sets(b, (string n, bool on) => want[n] = on, (int i) => def.Choice(b, i));
			bool changed = false;
			foreach (KeyValuePair<string, bool> kv in want)
			{
				if (Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, id, kv.Key) != kv.Value)
				{
					Function.Call(kv.Value ? Hash.ACTIVATE_INTERIOR_ENTITY_SET : Hash.DEACTIVATE_INTERIOR_ENTITY_SET, id, kv.Key);
					changed = true;
				}
			}
			def.Tints?.Invoke(id, b);
			if (changed)
			{
				BusinessKit.RefreshIfLoaded(id, "facility garage");
				GssiLog.Write("facility garage: sets changed - refresh");
				until = Game.GameTime + 6000;
				while (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id) && Game.GameTime < until) Script.Wait(50);
			}
		}
		return id;
	}

	private static Vehicle Spawn(string snap, Vector3 at, float heading)
	{
		try
		{
			Vehicle v = VehicleSnapshot.Deserialize(snap)?.Spawn(at, heading);
			if (v != null)
			{
				v.IsPersistent = true;
				Function.Call(Hash.SET_VEHICLE_HAS_BEEN_OWNED_BY_PLAYER, v.Handle, true);
			}
			return v;
		}
		catch (Exception ex)
		{
			GssiLog.Write("facility garage spawn: " + ex.Message);
			return null;
		}
	}

	private static void TrySpawnAll(PlayerState s, Ped me)
	{

		int id = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle);
		if (id == 0 || !Function.Call<bool>(Hash.IS_INTERIOR_READY, id)) return;
		spawned = true;
		liftArmed = true;
		SpawnOthers(s, -1);
		GssiLog.Write("facility garage: inside on foot, cars " + Count(s));
	}

	private static void SpawnOthers(PlayerState s, int skip)
	{
		for (int i = 0; i < Slots; i++)
		{
			if (i == skip || (cars[i] != null && cars[i].Exists())) continue;
			if (!s.Data.TryGetValue(Key(i), out string snap) || string.IsNullOrEmpty(snap)) continue;
			cars[i] = Spawn(snap, Spot[i], SpotH[i]);
			if (cars[i] != null)
			{
				cars[i].PlaceOnGround();
			}
			else
			{
				GssiLog.Write("facility garage: slot " + i + " not spawned");
			}
		}
	}

	private static void TickInside(PlayerState s, BusinessState b, Ped me, bool menuOpen, Action save)
	{
		if (!me.IsInVehicle()) return;
		Vehicle v = me.CurrentVehicle;
		int slot = Array.IndexOf(cars, v);
		if (slot < 0 || v.Driver != me) return;
		VehicleWorkshop.EnsureDrivable(v, "facility garage");
		Vector3 p = v.Position;
		float d = new Vector2(p.X - Lift.X, p.Y - Lift.Y).Length();
		if (!liftArmed)
		{
			if (d > 7f) liftArmed = true;
			return;
		}
		if (menuOpen || Game.GameTime < nextPrompt || d > 4.5f || Math.Abs(p.Z - Lift.Z) > 4f) return;
		GssiHint.Frame("~INPUT_CONTEXT~ Лифт ангара: выехать или мастерская");
		if (!Game.IsControlJustPressed(Control.Context)) return;
		nextPrompt = Game.GameTime + 800;
		OpenLiftMenu(s, b, me, v, slot, save);
	}

	private static void OpenLiftMenu(PlayerState s, BusinessState b, Ped me, Vehicle v, int slot, Action save)
	{
		if (liftMenu == null)
		{
			liftMenu = new NativeMenu("", "ЛИФТ АНГАРА");
			pool.Add(liftMenu);
		}
		liftMenu.Clear();
		NativeItem exit = new NativeItem("Выехать из объекта", "Машина поднимется на лифте и выедет на улицу.");
		exit.Activated += delegate
		{
			liftMenu.Visible = false;
			DriveOut(s, b, me, v, slot, save);
		};
		liftMenu.Add(exit);
		bool dd = IsDoomsday(v);
		NativeItem shop = new NativeItem("Мастерская объекта", dd ? "Тюнинг спецмашин Судного дня (как в онлайне)." : "Здесь тюнингуют только спецмашины Судного дня: Deluxo, Stromberg, RCV, Chernobog, Barrage, Khanjali, Thruster.")
		{
			Enabled = dd
		};
		shop.Activated += delegate
		{
			liftMenu.Visible = false;
			Workshop(s, v, slot, save);
		};
		liftMenu.Add(shop);
		liftMenu.Visible = true;
	}

	private static void Workshop(PlayerState s, Vehicle v, int slot, Action save)
	{
		if (v == null || !v.Exists()) return;
		GssiLog.Write("facility garage: workshop open " + v.Model.Hash + " slot " + slot);

		VehicleWorkshop.Open(v, "Мастерская объекта", delegate(Vehicle car)
		{
			bool had = s.Data.TryGetValue(Key(slot), out string old);
			s.Data[Key(slot)] = VehicleSnapshot.Capture(car).Serialize();
			try
			{
				save();
			}
			catch (Exception ex)
			{
				if (had) s.Data[Key(slot)] = old; else s.Data.Remove(Key(slot));
				GssiLog.Write("facility workshop save: " + ex.Message);
				return false;
			}
			GssiLog.Write("facility garage: workshop saved slot " + slot);
			return true;
		});
	}

	private static void DriveOut(PlayerState s, BusinessState b, Ped me, Vehicle v, int slot, Action save)
	{
		if (v == null || !v.Exists()) return;
		int loc = b.Location;
		string snap = VehicleSnapshot.Capture(v).Serialize();
		s.Data[Key(slot)] = snap;
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(550);
		try
		{
			if (!BusinessKit.ReadyAt(OutCar[loc], 8000))
			{
				Notification.PostTicker("~r~Улица у объекта ещё не прогрузилась.", isImportant: true);
				return;
			}
			Clear();
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, OutCar[loc].X, OutCar[loc].Y, OutCar[loc].Z);
			Vehicle car = Spawn(snap, OutCar[loc], OutCarH[loc]);
			if (car == null)
			{
				GssiLog.Write("facility garage: drive out spawn failed, slot " + slot + " kept");
				BusinessKit.MoveSafe(me, Entrance(loc), -1f, fade: false);
				Notification.PostTicker("~r~Машина не выехала.~s~ Она осталась в ангаре.", isImportant: true);
				return;
			}
			car.IsPersistent = false;
			s.Data.Remove(Key(slot));
			try
			{
				save();
			}
			catch
			{
				s.Data[Key(slot)] = snap;
				car.Delete();
				throw;
			}
			me.SetIntoVehicle(car, VehicleSeat.Driver);
			int until = Game.GameTime + 5000;
			while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, car)) Script.Wait(50);
			car.PlaceOnGround();
			GssiLog.Write("facility garage: drove out " + loc + ", slot " + slot + ", cars left " + Count(s));
		}
		finally
		{
			GTA.UI.Screen.FadeIn(700);
			nextPrompt = Game.GameTime + 3000;
		}
	}

	internal static void Clear()
	{
		Ped me = Game.Player.Character;
		for (int i = 0; i < Slots; i++)
		{
			if (cars[i] != null && cars[i].Exists())
			{
				if (me != null && me.Exists() && me.IsInVehicle(cars[i])) me.Task.WarpOutOfVehicle(cars[i]);
				cars[i].Delete();
			}
			cars[i] = null;
		}
		spawned = false;
		liftArmed = true;
		if (liftMenu != null) liftMenu.Visible = false;
	}
}
