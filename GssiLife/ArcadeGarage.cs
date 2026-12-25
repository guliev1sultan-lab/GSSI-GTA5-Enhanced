using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using GssiMenus;
using GssiMenus.Menus;

namespace GssiLife;

internal sealed class ArcadeGarage
{
	internal const int Slots = 10;

	internal static readonly Vector3 GarageSpot = new Vector3(2723.0068f, -368.7443f, -56.3809f);

	private readonly ObjectPool pool = new ObjectPool();

	private readonly NativeMenu menu = new NativeMenu("Гараж аркады", "10 мест");

	private int nextPrompt;

	internal bool Visible => menu.Visible;

	private static readonly Vector3[] SlotPos = new Vector3[10]
	{
		new Vector3(2704.6296f, -381.9536f, -56.3048f),
		new Vector3(2712.4326f, -381.9536f, -56.3048f),
		new Vector3(2718.482f, -389.135f, -56.3809f),
		new Vector3(2720.1865f, -395.3704f, -56.2066f),
		new Vector3(2712.375f, -395.3704f, -56.2066f),
		new Vector3(2704.5637f, -395.3704f, -56.2066f),
		new Vector3(2688.9075f, -395.3704f, -56.2066f),
		new Vector3(2681.1301f, -395.3704f, -56.2066f),
		new Vector3(2681.7642f, -388.592f, -56.381f),
		new Vector3(2688.9844f, -381.9536f, -56.3048f)
	};

	private static readonly float[] SlotHeading = new float[10] { 180f, 180f, 90f, 0f, 0f, 0f, 0f, 0f, 270f, 180f };

	private static readonly Vector3 SlotsCentre = new Vector3(2700.5f, -388.6f, -56.3f);

	private readonly Vehicle[] shown = new Vehicle[10];

	private int nextSpawn;

	private void DespawnCars()
	{
		Ped me = Game.Player.Character;
		for (int i = 0; i < shown.Length; i++)
		{
			if (shown[i] != null && shown[i].Exists() && !(me != null && me.Exists() && me.IsInVehicle(shown[i])))
			{
				shown[i].Delete();
			}
			shown[i] = null;
		}
	}

	private bool AnyShown()
	{
		for (int i = 0; i < shown.Length; i++)
		{
			if (shown[i] != null && shown[i].Exists()) return true;
		}
		return false;
	}

	private bool TickCars(PlayerState s, BusinessState b, Ped me, Action save)
	{
		bool inBasement = ArcadeBridge.InBasement(me) || me.Position.DistanceTo(SlotsCentre) < 25f;
		if (!inBasement)
		{
			if (AnyShown() && me.Position.DistanceTo(SlotsCentre) > 60f) DespawnCars();
			return false;
		}
		if (Game.GameTime >= nextSpawn && Function.Call<int>(Hash.GET_INTERIOR_FROM_ENTITY, me.Handle) != 0)
		{
			nextSpawn = Game.GameTime + 2000;
			for (int i = 0; i < 10; i++)
			{
				if ((shown[i] != null && shown[i].Exists()) || !s.Data.TryGetValue(Key(b, i), out var value)) continue;
				try
				{
					Vehicle v = VehicleSnapshot.Deserialize(value).Spawn(SlotPos[i], SlotHeading[i]);
					if (v != null)
					{
						v.IsPersistent = true;
						Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5f);
						Function.Call(Hash.SET_VEHICLE_ENGINE_ON, v.Handle, false, true, false);
						shown[i] = v;
					}
				}
				catch (Exception ex)
				{
					GssiLog.Write("arcade garage slot " + i + ": " + ex.Message);
				}
			}
		}
		if (!me.IsInVehicle()) return false;
		Vehicle cur = me.CurrentVehicle;
		int slot = Array.IndexOf(shown, cur);
		if (slot < 0 || cur.Driver != me || Game.GameTime < nextPrompt) return slot >= 0;
		VehicleWorkshop.EnsureDrivable(cur, "arcade garage");
		GssiHint.Frame("~INPUT_CONTEXT~ Выехать на улицу");
		if (Game.IsControlJustPressed(Control.Context))
		{
			nextPrompt = Game.GameTime + 2000;
			DriveOutShown(s, b, me, cur, slot, Def().Sites[b.Location].Entrance, save);
		}
		return true;
	}

	private void DriveOutShown(PlayerState s, BusinessState b, Ped me, Vehicle v, int slot, Vector3 door, Action save)
	{
		if (!s.Data.TryGetValue(Key(b, slot), out var old)) return;
		string snap = VehicleSnapshot.Capture(v).Serialize();
		Vector3 back = v.Position;
		float backH = v.Heading;
		GTA.UI.Screen.FadeOut(450);
		Script.Wait(500);
		try
		{
			float heading;
			Vector3 to = SpawnSpots.Car(door, out heading);
			v.Velocity = Vector3.Zero;
			v.IsPositionFrozen = true;
			Function.Call(Hash.SET_ENTITY_COORDS, v.Handle, to.X, to.Y, to.Z + 0.6f, false, false, false, true);
			v.Heading = heading;
			int until = Game.GameTime + 6000;
			while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, v.Handle))
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
				Script.Wait(50);
			}
			bool ok = Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, v.Handle) && me.IsInVehicle(v);
			if (ok)
			{
				s.Data.Remove(Key(b, slot));
				try
				{
					save();
				}
				catch (Exception ex)
				{
					s.Data[Key(b, slot)] = old;
					GssiLog.Write("arcade garage drive out save: " + ex.Message);
					ok = false;
				}
			}
			if (!ok)
			{

				Function.Call(Hash.SET_ENTITY_COORDS, v.Handle, back.X, back.Y, back.Z, false, false, false, true);
				v.Heading = backH;
				v.IsPositionFrozen = false;
				Notification.PostTicker("~r~Улица ещё не загрузилась — выезд не удался.", isImportant: true);
				GssiLog.Write("arcade garage: drive out slot " + slot + " failed - car back");
				return;
			}
			v.IsPositionFrozen = false;
			Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5f);
			v.IsEngineRunning = true;
			v.IsPersistent = false;
			shown[slot] = null;
			DespawnCars();
			GssiLog.Write("arcade garage: drove out slot " + slot + " -> " + to);
		}
		finally
		{
			GTA.UI.Screen.FadeIn(600);
		}
	}

	private static ArcadeGarage Instance;

	internal ArcadeGarage()
	{
		Instance = this;
		pool.Add(menu);
	}

	private static string Key(BusinessState b, int i)
	{
		return b.Id + ".garage" + i;
	}

	private static PropertyDef Def()
	{
		return PropertyRegistry.Find("arcade");
	}

	private static BusinessState Owned(PlayerState s)
	{
		PropertyDef propertyDef = Def();
		if (propertyDef == null)
		{
			return null;
		}
		foreach (BusinessState value in s.Businesses.Values)
		{

			if (value.Owned && value.Category == "arcade" && value.Location >= 0 && value.Location < propertyDef.Sites.Length && propertyDef.Choice(value, 6) == 1 && ArcadeBridge.HasBasement(s, value))
			{
				return value;
			}
		}
		return null;
	}

	internal void TickOutside(PlayerState s, Action save)
	{
		if (menu.Visible)
		{
			pool.Process();
			MenuWheel.Tick(pool);
			return;
		}
		BusinessState businessState = Owned(s);
		Ped character = Game.Player.Character;
		if (character != null && character.Exists() && AnyShown() && character.Position.DistanceTo(SlotsCentre) > 60f)
		{
			DespawnCars();
		}
		if (businessState == null || character == null || !character.IsInVehicle() || Game.GameTime < nextPrompt)
		{
			return;
		}
		Vehicle currentVehicle = character.CurrentVehicle;
		Vector3 entrance = Def().Sites[businessState.Location].Entrance;
		if (currentVehicle == null || currentVehicle.Driver != character || new Vector2(currentVehicle.Position.X - entrance.X, currentVehicle.Position.Y - entrance.Y).Length() > 8f || (!currentVehicle.Model.IsCar && !currentVehicle.Model.IsBike && !currentVehicle.Model.IsQuadBike))
		{
			return;
		}
		int num = -1;
		for (int i = 0; i < 10; i++)
		{
			if (!s.Data.ContainsKey(Key(businessState, i)))
			{
				num = i;
				break;
			}
		}
		GssiHint.Frame((num < 0) ? "Гараж аркады заполнен (10/10)." : "~INPUT_CONTEXT~ Поставить машину в гараж аркады");
		if (num < 0 || !Game.IsControlJustPressed(Control.Context))
		{
			return;
		}
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(450);
		try
		{
			s.Data[Key(businessState, num)] = VehicleSnapshot.Capture(currentVehicle).Serialize();
			try
			{
				save();
			}
			catch
			{
				s.Data.Remove(Key(businessState, num));
				throw;
			}
			character.Task.LeaveVehicle(LeaveVehicleFlags.WarpOut);
			currentVehicle.Delete();
			character.Position = McMissionKit.Foot(new Vector3(entrance.X, entrance.Y, character.Position.Z));
		}
		finally
		{
			GTA.UI.Screen.FadeIn(600);
			nextPrompt = Game.GameTime + 1500;
		}
	}

	internal bool TickInside(PlayerState s, BusinessState b, Ped me, Action save)
	{
		if (menu.Visible)
		{
			pool.Process();
			MenuWheel.Tick(pool);
			return true;
		}
		PropertyDef d = Def();
		if (d != null && d.Choice(b, 6) == 1 && ArcadeBridge.HasBasement(s, b) && TickCars(s, b, me, save))
		{
			return true;
		}
		if (d == null || d.Choice(b, 6) != 1 || me.IsInVehicle() || me.Position.DistanceTo(GarageSpot) > 3f)
		{
			return false;
		}
		GssiHint.Frame("~INPUT_CONTEXT~ Гараж аркады");
		if (!Game.IsControlJustPressed(Control.Context))
		{
			return true;
		}
		menu.Clear();
		int num = 0;
		for (int i = 0; i < 10; i++)
		{
			if (s.Data.TryGetValue(Key(b, i), out var value))
			{
				VehicleSnapshot vehicleSnapshot;
				try
				{
					vehicleSnapshot = VehicleSnapshot.Deserialize(value);
				}
				catch
				{
					continue;
				}
				num++;
				string text = Function.Call<string>(Hash.GET_FILENAME_FOR_AUDIO_CONVERSATION, Function.Call<string>(Hash.GET_DISPLAY_NAME_FROM_VEHICLE_MODEL, vehicleSnapshot.ModelHash));
				NativeItem nativeItem = new NativeItem(i + 1 + ". " + text, "Выехать на этой машине");
				int slot = i;
				nativeItem.Activated += delegate
				{
					menu.Visible = false;
					TakeOut(s, b, slot, d.Sites[b.Location].Entrance, save);
				};
				menu.Add(nativeItem);
			}
		}
		if (num == 0)
		{
			menu.Add(new NativeItem("Гараж пуст", "Подъезжайте на машине ко входу в аркаду")
			{
				Enabled = false
			});
		}
		menu.Visible = true;
		return true;
	}

	private static void TakeOut(PlayerState s, BusinessState b, int slot, Vector3 door, Action save)
	{
		if (!s.Data.TryGetValue(Key(b, slot), out var value))
		{
			return;
		}
		Ped character = Game.Player.Character;
		GTA.UI.Screen.FadeOut(400);
		Script.Wait(450);
		try
		{
			Vehicle twin = Instance != null ? Instance.shown[slot] : null;
			if (twin != null && twin.Exists() && !character.IsInVehicle(twin))
			{
				twin.Delete();
			}
			if (Instance != null) Instance.shown[slot] = null;
			float heading;
			Vector3 pos = SpawnSpots.Car(door, out heading);
			Vehicle vehicle = VehicleSnapshot.Deserialize(value).Spawn(pos, heading);
			if (!(vehicle == null))
			{
				s.Data.Remove(Key(b, slot));
				try
				{
					save();
				}
				catch
				{
					s.Data[Key(b, slot)] = value;
					vehicle.Delete();
					throw;
				}
				character.SetIntoVehicle(vehicle, VehicleSeat.Driver);
			}
		}
		finally
		{
			GTA.UI.Screen.FadeIn(600);
		}
	}
}
