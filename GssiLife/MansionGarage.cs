using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal sealed class MansionGarage
{

	internal static readonly Vector3[] Origin = new Vector3[3]
	{
		new Vector3(-2568.9338f, 1920.2028f, 155.51825f),
		new Vector3(548.6964f, 766.88684f, 190.50447f),
		new Vector3(-1679.8766f, 493.596f, 117.36438f)
	};

	internal static readonly float[] Heading = new float[3] { -84.083f, -51.69f, 17.77f };

	private static readonly Vector3[] DriveIn = new Vector3[3]
	{
		new Vector3(-2555.218f, 1912.459f, 169.01f),
		new Vector3(541.585f, 777.226f, 202.05f),
		new Vector3(-1691.859f, 488.613f, 128.55f)
	};

	internal static readonly Vector3[] ExitPos = new Vector3[3]
	{
		new Vector3(-2550.1328f, 1897.2106f, 167.0398f),
		new Vector3(556.3078f, 790.7995f, 200.6033f),
		new Vector3(-1707.0724f, 498.5938f, 128.3475f)
	};

	internal static readonly float[] ExitHeading = new float[3] { 178.5022f, 324.2188f, 106.5233f };

	private static readonly Vector3[] SlotOff = new Vector3[20]
	{
		new Vector3(-4.5875f, -24.8865f, 0.6376f), new Vector3(-4.5862f, -20.7417f, 0.6376f),
		new Vector3(-4.5742f, -14.3925f, 0.6376f), new Vector3(-4.5709f, -10.1505f, 0.6376f),
		new Vector3(-4.5509f, 6.8381f, 0.6376f), new Vector3(-4.5467f, 11.1438f, 0.6376f),
		new Vector3(-4.5387f, 17.3683f, 0.6376f), new Vector3(-4.5339f, 21.7255f, 0.6376f),
		new Vector3(2.9498f, 29.4998f, 0.6376f), new Vector3(8.9362f, 18.0617f, 0.6376f),
		new Vector3(-4.5867f, -24.8895f, -4.0288f), new Vector3(-4.5825f, -20.746f, -4.0288f),
		new Vector3(-4.5744f, -14.3966f, -4.0288f), new Vector3(-4.5712f, -10.1492f, -4.0288f),
		new Vector3(-4.5506f, 6.8371f, -4.0288f), new Vector3(-4.5453f, 11.1429f, -4.0288f),
		new Vector3(-4.5384f, 17.37f, -4.0288f), new Vector3(-4.5335f, 21.7262f, -4.0288f),
		new Vector3(2.9489f, 29.4989f, -4.0288f), new Vector3(8.9359f, 18.0618f, -4.0288f)
	};

	private static readonly float[] SlotHeading = new float[20]
	{
		270.0977f, 269.9389f, 269.9331f, 269.9795f, 269.9351f, 269.9319f, 269.9535f, 269.9371f, 176.6309f, 123.9779f,
		269.9379f, 269.9826f, 269.9833f, 269.933f, 269.9367f, 269.9321f, 269.9366f, 269.9326f, 176.6309f, 123.9805f
	};

	private static readonly Vector3[] LiftOff = new Vector3[2]
	{
		new Vector3(-10.584f, -1.641f, 0f),
		new Vector3(-10.584f, -1.641f, -4.4283f)
	};

	private static readonly Vector3[] DoorOff = new Vector3[2]
	{
		new Vector3(14.5102f, -20.7639f, 0.0001f),
		new Vector3(14.7196f, -22.923f, -4.4283f)
	};

	private const float DoorHeading = 264.083f;

	internal static readonly string[] LevelNames = new string[2] { "Гараж B1", "Гараж B2" };

	private readonly MansionWorld owner;

	private readonly NativeMenu lift = new NativeMenu("Лифт", "Особняк и гараж");

	private readonly Dictionary<int, Vehicle> cars = new Dictionary<int, Vehicle>();

	private readonly int[] appliedSig = new int[3];

	private int activeSite = -1;

	private int outsideSince;

	private int nextPrompt;

	private int nextSets;

	internal MansionGarage(ObjectPool pool, MansionWorld owner)
	{
		this.owner = owner;
		pool.Add(lift);
	}

	internal static Vector3 World(int loc, Vector3 off)
	{
		Vector3 o = Origin[loc];
		double r = Heading[loc] * Math.PI / 180.0;
		float c = (float)Math.Cos(r);
		float s = (float)Math.Sin(r);
		return new Vector3(o.X + off.X * c - off.Y * s, o.Y + off.X * s + off.Y * c, o.Z + off.Z);
	}

	private static float Wrap(float h)
	{
		while (h < 0f)
		{
			h += 360f;
		}
		while (h >= 360f)
		{
			h -= 360f;
		}
		return h;
	}

	internal static Vector3 LevelSpot(int loc, int level)
	{
		return World(loc, DoorOff[Math.Max(0, Math.Min(1, level))]) + new Vector3(0f, 0f, 0.5f);
	}

	internal bool Manages(Vehicle v)
	{
		if (v == null)
		{
			return false;
		}
		foreach (Vehicle value in cars.Values)
		{
			if (value != null && value == v)
			{
				return true;
			}
		}
		return false;
	}

	internal bool Inside => activeSite >= 0;

	private static int GarageInterior(int loc)
	{
		Vector3 o = Origin[loc];
		return Function.Call<int>(Hash.GET_INTERIOR_AT_COORDS, o.X, o.Y, o.Z);
	}

	private static int Signature(BusinessState m, PlayerState s)
	{
		return 1 + (m.GarageLevel & 15) + 16 * MansionCore.Persona(s);
	}

	private bool ApplySets(int loc, BusinessState m, PlayerState s, bool playerInside)
	{
		int id = GarageInterior(loc);
		if (id == 0)
		{
			return false;
		}
		BusinessKit.EnableOnce(id);
		if (!Function.Call<bool>(Hash.IS_INTERIOR_READY, id))
		{
			return false;
		}
		int sig = Signature(m, s);
		if (appliedSig[loc] == sig || playerInside)
		{
			return true;
		}
		Action<string, bool> set = delegate(string nm, bool on)
		{
			bool active = Function.Call<bool>(Hash.IS_INTERIOR_ENTITY_SET_ACTIVE, id, nm);
			if (on && !active)
			{
				Function.Call(Hash.ACTIVATE_INTERIOR_ENTITY_SET, id, nm);
			}
			else if (!on && active)
			{
				Function.Call(Hash.DEACTIVATE_INTERIOR_ENTITY_SET, id, nm);
			}
		};

		int tablet = 3 - MansionCore.Persona(s);
		set("SET_GAR_AI_TABLETS", true);
		for (int i = 1; i <= 3; i++)
		{
			set("SET_GAR_AI_TABLETS_0" + i, i == tablet);
		}
		set("SET_GAR_MOD_BLOCKER", (m.GarageLevel & 8) == 0);
		set("SET_GAR_PODIUM_BLOCKER", (m.GarageLevel & 4) == 0);
		appliedSig[loc] = sig;

		BusinessKit.RefreshIfLoaded(id, "mansion garage");
		GssiLog.Write("mansion garage: sets applied site " + loc + " interior " + id + " rooms " + m.GarageLevel + " persona " + MansionCore.Persona(s));
		return true;
	}

	private bool PrepareGarage(int loc, BusinessState m, PlayerState s)
	{
		int until = Game.GameTime + 8000;
		while (Game.GameTime < until)
		{
			Vector3 o = Origin[loc];
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, o.X, o.Y, o.Z);
			if (ApplySets(loc, m, s, playerInside: false))
			{
				int id = GarageInterior(loc);
				if (id != 0 && Function.Call<bool>(Hash.IS_INTERIOR_READY, id))
				{
					return true;
				}
			}
			Script.Wait(100);
		}
		GssiLog.Write("mansion garage: interior not ready at " + Origin[loc]);
		return false;
	}

	internal void Tick(PlayerState s, BusinessState m, int loc, Ped me, bool menuOpen, Action save)
	{
		float dist = me.Position.DistanceTo(Origin[loc]);
		if (dist > 200f)
		{
			if (activeSite == loc)
			{
				Despawn();
			}
			appliedSig[loc] = 0;
			return;
		}
		int myInterior = Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me);
		int garageId = GarageInterior(loc);
		bool inGarage = garageId != 0 && myInterior == garageId;
		if (dist < 120f && activeSite != loc && Game.GameTime >= nextSets)
		{
			nextSets = Game.GameTime + 1000;
			ApplySets(loc, m, s, inGarage);
		}
		if (activeSite == loc)
		{
			if (inGarage || dist < 45f && me.IsInVehicle() && Manages(me.CurrentVehicle))
			{
				outsideSince = 0;
			}
			else if (outsideSince == 0)
			{
				outsideSince = Game.GameTime;
			}
			else if (Game.GameTime - outsideSince > 3000 || me.IsDead)
			{
				GssiLog.Write("mansion garage: player left garage, cars removed");
				Despawn();
				return;
			}
			InsideTick(s, m, loc, me, menuOpen, save);
			return;
		}
		if (inGarage && activeSite < 0)
		{

			activeSite = loc;
			SpawnCars(s, m, loc);
			GssiLog.Write("mansion garage: walked in, cars spawned");
			return;
		}
		if (menuOpen || Game.GameTime < nextPrompt || !me.IsInVehicle())
		{
			return;
		}
		Vehicle car = me.CurrentVehicle;
		Vector3 gate = DriveIn[loc];
		Vector3 p = me.Position;
		if (car.Driver != me || new Vector2(p.X - gate.X, p.Y - gate.Y).Length() > 5f || Math.Abs(p.Z - gate.Z) > 4f || car.Speed > 9f)
		{
			return;
		}
		GssiHint.Frame("~INPUT_CONTEXT~ Заехать в гараж особняка");
		if (Game.IsControlJustPressed(Control.Context))
		{
			nextPrompt = Game.GameTime + 1500;
			DriveInto(s, m, loc, me, car, save);
		}
	}

	private void InsideTick(PlayerState s, BusinessState m, int loc, Ped me, bool menuOpen, Action save)
	{
		if (menuOpen || Game.GameTime < nextPrompt)
		{
			return;
		}
		Vector3 p = me.Position;
		if (me.IsInVehicle())
		{
			Vehicle car = me.CurrentVehicle;
			if (car.Driver != me)
			{
				return;
			}
			if (SlotOf(car) >= 0)
			{
				VehicleWorkshop.EnsureDrivable(car, "mansion garage");
			}
			for (int i = 0; i < 2; i++)
			{
				Vector3 at = World(loc, LiftOff[i]);
				if (new Vector2(p.X - at.X, p.Y - at.Y).Length() < 5.5f && Math.Abs(p.Z - at.Z) < 2.5f)
				{
					GssiHint.Frame("~INPUT_CONTEXT~ Автолифт: на улицу или на другой уровень");
					if (Game.IsControlJustPressed(Control.Context))
					{
						nextPrompt = Game.GameTime + 1500;
						OpenCarLift(s, m, loc, i, car, save);
					}
					return;
				}
			}
			return;
		}
		for (int i = 0; i < 2; i++)
		{
			Vector3 at = World(loc, DoorOff[i]);
			if (p.DistanceTo(at + new Vector3(0f, 0f, 1f)) < 2f)
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Лифт");
				if (Game.IsControlJustPressed(Control.Context))
				{
					nextPrompt = Game.GameTime + 800;
					OpenLift(s, m, loc);
				}
				return;
			}
		}
	}

	private void OpenCarLift(PlayerState s, BusinessState m, int loc, int level, Vehicle car, Action save)
	{
		lift.Clear();
		NativeItem street = new NativeItem("Выехать на улицу", "Автолифт поднимет машину к воротам особняка.");
		street.Activated += delegate
		{
			lift.Visible = false;
			Ped me = Game.Player.Character;
			if (car != null && car.Exists() && me.IsInVehicle(car) && car.Driver == me)
			{
				DriveOut(s, m, loc, me, car, save);
			}
		};
		lift.Add(street);
		for (int lv = 0; lv < 2; lv++)
		{
			int target = lv;
			int free = FreeSlotOnLevel(s, m, target);
			bool here = target == level;
			NativeItem item = new NativeItem(LevelNames[lv], here ? "Вы уже на этом уровне." : ((free < 0) ? "Нет свободных мест." : ("Машина встанет на место " + (free + 1) + ".")))
			{
				Enabled = !here && free >= 0 && SlotOf(car) >= 0
			};
			item.Activated += delegate
			{
				lift.Visible = false;
				MoveCarLevel(s, m, loc, car, target, save);
			};
			lift.Add(item);
		}
		lift.Visible = true;
	}

	private static int FreeSlotOnLevel(PlayerState s, BusinessState m, int level)
	{
		for (int i = level * 10; i < level * 10 + 10; i++)
		{
			if (!s.Data.ContainsKey(MansionCore.GarageKey(m, i)))
			{
				return i;
			}
		}
		return -1;
	}

	private void MoveCarLevel(PlayerState s, BusinessState m, int loc, Vehicle car, int level, Action save)
	{
		Ped me = Game.Player.Character;
		int from = SlotOf(car);
		int to = FreeSlotOnLevel(s, m, level);
		if (from < 0 || to < 0 || car == null || !car.Exists() || !me.IsInVehicle(car) || car.Driver != me)
		{
			return;
		}
		string oldKey = MansionCore.GarageKey(m, from);
		string newKey = MansionCore.GarageKey(m, to);
		s.Data.TryGetValue(oldKey, out var old);
		s.Data[newKey] = VehicleSnapshot.Capture(car).Serialize();
		s.Data.Remove(oldKey);
		try
		{
			save();
		}
		catch (Exception ex)
		{
			s.Data.Remove(newKey);
			if (old != null)
			{
				s.Data[oldKey] = old;
			}
			GssiLog.Write("mansion garage level move save: " + ex.Message);
			Notification.PostTicker("~r~Не удалось переставить машину.", isImportant: true);
			return;
		}
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(450);
		try
		{
			Vector3 at = World(loc, SlotOff[to]);
			car.Velocity = Vector3.Zero;
			Function.Call(Hash.SET_ENTITY_COORDS, car.Handle, at.X, at.Y, at.Z + 0.3f, false, false, false, true);
			car.Heading = Wrap(SlotHeading[to] + Heading[loc]);
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, car.Handle, 5f);
			cars.Remove(from);
			cars[to] = car;
			outsideSince = 0;
			nextPrompt = Game.GameTime + 2000;
			GssiLog.Write("mansion garage: car moved slot " + from + " -> " + to + " (" + LevelNames[level] + ") site " + loc);
			Notification.PostTicker("Машина переставлена: " + LevelNames[level] + ", место " + (to + 1) + ".", isImportant: true);
		}
		finally
		{
			GTA.UI.Screen.FadeIn(500);
		}
	}

	private void OpenLift(PlayerState s, BusinessState m, int loc)
	{
		MansionCatalog.Site site = MansionCatalog.Sites[loc];
		lift.Clear();
		for (int i = 0; i < site.Elevator.Length; i++)
		{
			Vector3 to = site.Elevator[i];
			NativeItem item = new NativeItem(MansionCatalog.FloorNames[i], "");
			item.Activated += delegate
			{
				lift.Visible = false;
				LeaveOnFoot(to);
			};
			lift.Add(item);
		}
		for (int lv = 0; lv < 2; lv++)
		{
			int level = lv;
			NativeItem item = new NativeItem(LevelNames[lv], "");
			item.Activated += delegate
			{
				lift.Visible = false;
				Ped me = Game.Player.Character;
				BusinessKit.MoveSafe(me, LevelSpot(loc, level), Wrap(DoorHeading + Heading[loc]));
			};
			lift.Add(item);
		}
		NativeItem street = new NativeItem("На улицу", "К воротам особняка");
		street.Activated += delegate
		{
			lift.Visible = false;
			LeaveOnFoot(McMissionKit.Foot(site.Sign));
		};
		lift.Add(street);
		lift.Visible = true;
	}

	private void LeaveOnFoot(Vector3 to)
	{
		Ped me = Game.Player.Character;
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(450);
		try
		{
			if (BusinessKit.MoveSafe(me, to, -1f, fade: false))
			{
				Despawn();
				GssiLog.Write("mansion garage: left on foot to " + to);
			}
			else
			{
				Notification.PostTicker("~r~Этаж ещё не загрузился.", isImportant: true);
			}
		}
		finally
		{
			GTA.UI.Screen.FadeIn(600);
		}
	}

	internal void EnterOnFoot(PlayerState s, BusinessState m, int loc, int level)
	{
		Ped me = Game.Player.Character;
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(450);
		try
		{
			if (!PrepareGarage(loc, m, s))
			{
				Notification.PostTicker("~r~Гараж особняка не загрузился.", isImportant: true);
				return;
			}
			if (activeSite != loc)
			{
				Despawn();
				activeSite = loc;
					SpawnCars(s, m, loc);
			}
			if (!BusinessKit.MoveSafe(me, LevelSpot(loc, level), Wrap(DoorHeading + Heading[loc]), fade: false))
			{
				Despawn();
				Notification.PostTicker("~r~Гараж ещё не загрузился.", isImportant: true);
				return;
			}
			outsideSince = 0;
			nextPrompt = Game.GameTime + 1500;
			InteriorMapFix.Resume(MansionCatalog.Sites[loc].Sign);
			GssiLog.Write("mansion garage: enter on foot " + LevelNames[level] + " site " + loc);
		}
		finally
		{
			GTA.UI.Screen.FadeIn(600);
		}
	}

	private void SpawnCars(PlayerState s, BusinessState m, int loc)
	{
		for (int i = 0; i < 20; i++)
		{
			if (cars.TryGetValue(i, out var have) && have != null && have.Exists())
			{
				continue;
			}
			if (!s.Data.TryGetValue(MansionCore.GarageKey(m, i), out var text))
			{
				continue;
			}
			VehicleSnapshot snap;
			try
			{
				snap = VehicleSnapshot.Deserialize(text);
			}
			catch
			{
				continue;
			}
			Vehicle v = snap.Spawn(World(loc, SlotOff[i]), Wrap(SlotHeading[i] + Heading[loc]));
			if (v == null)
			{
				continue;
			}
			v.IsPersistent = true;
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v, 5f);
			Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v, false, true, false);
			cars[i] = v;
		}
	}

	private void Despawn()
	{
		Ped me = Game.Player.Character;
		foreach (Vehicle v in cars.Values)
		{
			if (v == null || !v.Exists())
			{
				continue;
			}
			if (me != null && me.Exists() && me.IsInVehicle(v))
			{
				me.Task.WarpOutOfVehicle(v);
			}
			v.Delete();
		}
		cars.Clear();
		activeSite = -1;
		outsideSince = 0;
	}

	private static bool CanStore(Vehicle car)
	{
		Model model = car.Model;
		return model.IsCar || model.IsBike || model.IsQuadBike;
	}

	private void DriveInto(PlayerState s, BusinessState m, int loc, Ped me, Vehicle car, Action save)
	{
		if (owner.ManagesVehicle(car) || !CanStore(car))
		{
			Notification.PostTicker("Эту машину нельзя поставить в гараж особняка.", isImportant: true);
			return;
		}
		int slot = MansionCore.FreeSlot(s, m);
		if (slot < 0)
		{
			Notification.PostTicker("~r~Гараж особняка полон (20).", isImportant: true);
			return;
		}
		ExteriorScenes.CarIn(ExteriorData2.MansionSite(loc), car);
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(550);
		try
		{
			if (!PrepareGarage(loc, m, s))
			{
				Notification.PostTicker("~r~Гараж особняка ещё не загрузился — попробуйте снова.", isImportant: true);
				GssiLog.Write("mansion garage: interior not ready, drive-in cancelled");
				return;
			}
			string key = MansionCore.GarageKey(m, slot);
			s.Data[key] = VehicleSnapshot.Capture(car).Serialize();
			try
			{
				save();
			}
			catch (Exception ex)
			{
				s.Data.Remove(key);
				GssiLog.Write("mansion garage drive-in save: " + ex.Message);
				Notification.PostTicker("~r~Не удалось поставить машину в гараж.", isImportant: true);
				return;
			}
			me.Task.WarpOutOfVehicle(car);
			car.Delete();
			Despawn();
			activeSite = loc;
			Vector3 spot = World(loc, SlotOff[slot]);
			if (!BusinessKit.MoveSafe(me, spot + new Vector3(0f, 0f, 1.5f), -1f, fade: false))
			{
				activeSite = -1;
				me.Position = McMissionKit.Foot(MansionCatalog.Sites[loc].Sign);
				Notification.PostTicker("Машина в гараже особняка (место " + (slot + 1) + "). Гараж ещё загружается.", isImportant: true);
				return;
			}
			SpawnCars(s, m, loc);
			if (cars.TryGetValue(slot, out var mine) && mine != null && mine.Exists())
			{
				me.SetIntoVehicle(mine, VehicleSeat.Driver);
			}
			outsideSince = 0;
			nextPrompt = Game.GameTime + 2000;
			InteriorMapFix.Resume(MansionCatalog.Sites[loc].Sign);
			owner.Say("XM25_GENERIC_HI");
			GssiLog.Write("mansion garage: drove in, slot " + slot + ", site " + loc);
			Notification.PostTicker("Гараж особняка: машина на месте " + (slot + 1) + (slot >= 10 ? " (B2)" : " (B1)") + ". Выезд — автолифт.", isImportant: true);
		}
		finally
		{
			GTA.UI.Screen.FadeIn(700);
		}
	}

	private int SlotOf(Vehicle car)
	{
		foreach (KeyValuePair<int, Vehicle> kv in cars)
		{
			if (kv.Value != null && kv.Value == car)
			{
				return kv.Key;
			}
		}
		return -1;
	}

	private void DriveOut(PlayerState s, BusinessState m, int loc, Ped me, Vehicle car, Action save)
	{
		int slot = SlotOf(car);
		VehicleSnapshot snap = VehicleSnapshot.Capture(car);
		string key = (slot >= 0) ? MansionCore.GarageKey(m, slot) : null;
		string old = null;
		if (key != null && s.Data.TryGetValue(key, out old))
		{
			s.Data.Remove(key);
			try
			{
				save();
			}
			catch (Exception ex)
			{
				s.Data[key] = old;
				GssiLog.Write("mansion garage drive-out save: " + ex.Message);
				Notification.PostTicker("~r~Не удалось выехать из гаража.", isImportant: true);
				return;
			}
		}
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(550);
		try
		{
			Despawn();
			if (slot < 0 && car.Exists())
			{

				me.Task.WarpOutOfVehicle(car);
				car.Delete();
			}
			Vehicle outCar = SpawnOutside(loc, snap, me);
			if (outCar == null)
			{
				if (key != null && old != null)
				{
					s.Data[key] = old;
					try
					{
						save();
					}
					catch
					{
					}
				}
				me.Position = McMissionKit.Foot(MansionCatalog.Sites[loc].Sign);
				Notification.PostTicker("~r~Машина не загрузилась — она осталась в гараже.", isImportant: true);
				return;
			}
			ExteriorScenes.CarOut(ExteriorData2.MansionSite(loc), outCar);
			owner.Say("XM25_GENERIC_POSITIVE");
			GssiLog.Write("mansion garage: drove out slot " + slot + ", site " + loc);
		}
		finally
		{
			GTA.UI.Screen.FadeIn(700);
		}
	}

	private static Vehicle SpawnOutside(int loc, VehicleSnapshot snap, Ped me)
	{
		Vector3 at = ExitPos[loc];
		me.IsPositionFrozen = true;
		try
		{
			me.PositionNoOffset = at + new Vector3(0f, 0f, 1f);
			int until = Game.GameTime + 5000;
			while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, me))
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, at.X, at.Y, at.Z);
				Script.Wait(50);
			}
		}
		finally
		{
			me.IsPositionFrozen = false;
		}
		Function.Call(Hash.CLEAR_AREA_OF_VEHICLES, at.X, at.Y, at.Z, 5f, false, false, false, false, false, false, 0);
		Vehicle v = snap.Spawn(at, ExitHeading[loc]);
		if (v == null)
		{
			return null;
		}
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v, 5f);
		me.SetIntoVehicle(v, VehicleSeat.Driver);
		Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v, true, true, false);
		v.IsPersistent = false;
		return v;
	}

	internal bool ExitWithCar(PlayerState s, BusinessState m, int loc, int slot, Action save)
	{
		string key = MansionCore.GarageKey(m, slot);
		if (!s.Data.TryGetValue(key, out var text))
		{
			return false;
		}
		VehicleSnapshot snap;
		try
		{
			snap = VehicleSnapshot.Deserialize(text);
		}
		catch
		{
			return false;
		}
		Ped me = Game.Player.Character;
		GTA.UI.Screen.FadeOut(500);
		Script.Wait(550);
		try
		{
			if (activeSite >= 0)
			{
				Despawn();
			}
			if (me.IsInVehicle())
			{
				me.Task.WarpOutOfVehicle(me.CurrentVehicle);
			}
			s.Data.Remove(key);
			try
			{
				save();
			}
			catch (Exception ex)
			{
				s.Data[key] = text;
				GssiLog.Write("mansion pv exit save: " + ex.Message);
				return false;
			}
			if (SpawnOutside(loc, snap, me) == null)
			{
				s.Data[key] = text;
				try
				{
					save();
				}
				catch
				{
				}
				me.Position = McMissionKit.Foot(MansionCatalog.Sites[loc].Sign);
				return false;
			}
			GssiLog.Write("mansion: exit via personal vehicle slot " + slot + " site " + loc);
			return true;
		}
		finally
		{
			GTA.UI.Screen.FadeIn(700);
		}
	}

	internal void Cleanup()
	{
		Despawn();
	}
}
