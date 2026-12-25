using System;
using System.Drawing;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class GarageDriveOut
{
	internal sealed class Street
	{
		public readonly Vector3 Door;
		public readonly float DoorHeading;
		public readonly Vector3 Car;
		public readonly float CarHeading;
		public readonly Vector3 BigCar;
		public readonly float BigCarHeading;
		public readonly ExteriorScenes.GarageSite Scene;

		public Street(Vector3 door, float doorHeading, Vector3 car, float carHeading, Vector3 bigCar, float bigCarHeading, ExteriorScenes.GarageSite scene = null)
		{
			Door = door;
			DoorHeading = doorHeading;
			Car = car;
			CarHeading = carHeading;
			BigCar = bigCar;
			BigCarHeading = bigCarHeading;
			Scene = scene;
		}
	}

	private readonly string tag;
	private readonly Vector3 zoneMin, zoneMax;
	private readonly string driveInText;

	private Vehicle car;
	private Blip blip;
	private string owner;
	private int slot = -1;
	private int nextAt;

	internal GarageDriveOut(string tag, Vector3 cornerA, Vector3 cornerB, string driveInText)
	{
		this.tag = tag;
		zoneMin = new Vector3(Math.Min(cornerA.X, cornerB.X), Math.Min(cornerA.Y, cornerB.Y), Math.Min(cornerA.Z, cornerB.Z));
		zoneMax = new Vector3(Math.Max(cornerA.X, cornerB.X), Math.Max(cornerA.Y, cornerB.Y), Math.Max(cornerA.Z, cornerB.Z));
		this.driveInText = driveInText;
	}

	internal bool AdoptOnExit = true;

	internal bool HasCar => car != null && car.Exists();

	internal Vehicle StreetCar => HasCar ? car : null;

	internal string Owner => HasCar ? owner : null;

	internal int Slot => HasCar ? slot : -1;

	internal bool Manages(Vehicle v)
	{
		return v != null && HasCar && v == car;
	}

	internal bool IsOut(string ownerId, int s)
	{
		return HasCar && owner == ownerId && slot == s;
	}

	internal bool InZone(Vector3 p)
	{
		return p.X >= zoneMin.X && p.X <= zoneMax.X && p.Y >= zoneMin.Y && p.Y <= zoneMax.Y && p.Z >= zoneMin.Z - 2f && p.Z <= zoneMax.Z + 2f;
	}

	internal void DrawZone()
	{
		Vector3 c = new Vector3((zoneMin.X + zoneMax.X) * 0.5f, (zoneMin.Y + zoneMax.Y) * 0.5f, zoneMin.Z + 0.05f);
		World.DrawMarker(MarkerType.VerticalCylinder, c, Vector3.Zero, Vector3.Zero, new Vector3(zoneMax.X - zoneMin.X, zoneMax.Y - zoneMin.Y, 0.6f), Color.FromArgb(90, 240, 200, 80));
	}

	private Vehicle restCar;
	private Vector3 restPos;

	internal static Vector3 Front(Vehicle v)
	{
		try
		{
			(Vector3 rearBottomLeft, Vector3 frontTopRight) d = v.Model.Dimensions;
			return v.GetOffsetPosition(new Vector3(0f, d.frontTopRight.Y, 0f));
		}
		catch
		{
			return v.Position;
		}
	}

	internal bool VehicleInZone(Vehicle v)
	{
		return v != null && v.Exists() && InZone(Front(v));
	}

	private static bool IsBig(Vehicle v)
	{
		try
		{
			(Vector3 rearBottomLeft, Vector3 frontTopRight) d = v.Model.Dimensions;

			return d.frontTopRight.Y - d.rearBottomLeft.Y >= 7f || Function.Call<int>(Hash.GET_VEHICLE_CLASS, v.Handle) == 20;
		}
		catch
		{
			return false;
		}
	}

	internal bool TickInside(Ped me, Street street, string ownerId, Func<Vehicle, int> slotOf, Action<Vehicle, int> save, Action<Vehicle, int> leave)
	{
		if (me == null || !me.Exists() || me.IsDead || street == null)
		{
			return false;
		}
		DrawZone();
		if (!me.IsInVehicle() || VehicleWorkshop.Visible || Game.GameTime < nextAt)
		{
			return false;
		}
		Vehicle v = me.CurrentVehicle;
		if (v == null || !v.Exists() || v.IsDead || v.Driver != me)
		{
			restCar = null;
			return false;
		}

		if (restCar != v)
		{
			restCar = v;
			restPos = v.Position;
		}
		if (!InZone(Front(v)) || Vector3.Dot(v.Position - restPos, v.ForwardVector) < 0.6f)
		{
			return false;
		}
		int s = slotOf != null ? slotOf(v) : -1;
		if (s < 0)
		{
			return false;
		}
		nextAt = Game.GameTime + 3000;
		return DriveOut(me, v, street, ownerId, s, save, leave);
	}

	private bool DriveOut(Ped me, Vehicle v, Street street, string ownerId, int s, Action<Vehicle, int> save, Action<Vehicle, int> leave)
	{
		Vector3 back = v.Position;
		float backHeading = v.Heading;
		bool big = IsBig(v) && street.BigCar != Vector3.Zero;
		Vector3 to = big ? street.BigCar : street.Car;
		float heading = big ? street.BigCarHeading : street.CarHeading;
		GssiLog.Write(tag + ": drive out slot " + s + " of " + ownerId + (big ? " (big)" : "") + " -> " + to);
		Screen.FadeOut(500);
		Script.Wait(550);
		try
		{
			save?.Invoke(v, s);
		}
		catch (Exception ex)
		{
			GssiLog.Write(tag + ": drive out save " + ex.Message);
		}
		bool ok = false;
		try
		{
			v.Velocity = Vector3.Zero;
			v.IsPositionFrozen = true;
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
			Function.Call(Hash.SET_ENTITY_COORDS, v.Handle, to.X, to.Y, to.Z + 0.6f, false, false, false, true);
			v.Heading = heading;
			int until = Game.GameTime + 6000;
			while (Game.GameTime < until && !Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, v.Handle))
			{
				Function.Call(Hash.REQUEST_COLLISION_AT_COORD, to.X, to.Y, to.Z);
				Script.Wait(50);
			}
			ok = Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, v.Handle) && v.Position.DistanceTo(to) < 8f && me.IsInVehicle(v);
		}
		catch (Exception ex)
		{
			GssiLog.Write(tag + ": drive out move " + ex.Message);
		}
		if (!ok)
		{

			try
			{
				Function.Call(Hash.SET_ENTITY_COORDS, v.Handle, back.X, back.Y, back.Z, false, false, false, true);
				v.Heading = backHeading;
				v.IsPositionFrozen = false;
			}
			catch
			{
			}
			Screen.FadeIn(500);
			Notification.PostTicker("~r~Улица ещё не загрузилась — выезд не удался. Заезжайте в жёлтую зону ещё раз.", isImportant: true);
			GssiLog.Write(tag + ": drive out failed (street not loaded) - car back in garage");
			return false;
		}
		v.IsPositionFrozen = false;
		Function.Call(Hash.SET_VEHICLE_ON_GROUND_PROPERLY, v.Handle, 5f);
		try
		{
			leave?.Invoke(v, s);
		}
		catch (Exception ex)
		{
			GssiLog.Write(tag + ": drive out leave " + ex.Message);
		}
		if (AdoptOnExit)
		{
			Adopt(v, ownerId, s);
		}
		bool scene = false;
		if (street.Scene != null)
		{
			scene = ExteriorScenes.CarOut(street.Scene, v);
		}
		if (!scene)
		{
			v.IsEngineRunning = true;
			Script.Wait(300);
		}
		if (Function.Call<bool>(Hash.IS_SCREEN_FADED_OUT) || Function.Call<bool>(Hash.IS_SCREEN_FADING_OUT))
		{
			Screen.FadeIn(700);
		}
		GssiLog.Write(tag + ": drive out ok at " + v.Position + (scene ? " (scene)" : " (fade)"));
		return true;
	}

	private void Adopt(Vehicle v, string ownerId, int s)
	{
		Forget(delete: false);
		car = v;
		owner = ownerId;
		slot = s;
		v.IsPersistent = true;
		try
		{
			Function.Call(Hash.SET_VEHICLE_HAS_BEEN_OWNED_BY_PLAYER, v.Handle, true);
			blip = v.AddBlip();
			blip.Sprite = BlipSprite.PersonalVehicleCar;
			blip.Color = BlipColor.Yellow;
			blip.Name = "Машина бизнеса";
		}
		catch (Exception ex)
		{
			GssiLog.Write(tag + ": blip " + ex.Message);
		}
	}

	internal void Forget(bool delete)
	{
		try
		{
			if (blip != null && blip.Exists())
			{
				blip.Delete();
			}
		}
		catch
		{
		}
		blip = null;
		if (car != null && car.Exists())
		{
			if (delete)
			{
				Ped me = Game.Player.Character;
				if (me != null && me.Exists() && me.IsInVehicle(car))
				{
					me.Task.ClearAllImmediately();
				}
				car.Delete();
			}
			else
			{
				car.IsPersistent = false;
				car.MarkAsNoLongerNeeded();
			}
		}
		car = null;
		owner = null;
		slot = -1;
	}

	internal void TickOutside(Ped me, Street street, string ownerId, bool menuOpen, Func<Vehicle, int, bool> driveIn)
	{
		if (car == null)
		{
			return;
		}
		if (!car.Exists() || car.IsDead)
		{
			GssiLog.Write(tag + ": street car of " + owner + " slot " + slot + (car.Exists() ? " destroyed" : " gone") + " - forget (snapshot stays)");
			if (car.Exists() && car.IsDead)
			{
				Notification.PostTicker("Машина бизнеса уничтожена — новая будет стоять на своём месте в гараже.", isImportant: true);
			}
			Forget(delete: false);
			return;
		}

		if (me != null && me.Exists() && !me.IsInVehicle(car) && car.Position.DistanceTo(me.Position) > 1500f)
		{
			GssiLog.Write(tag + ": street car of " + owner + " slot " + slot + " left far away - removed, back in garage (memory)");
			Forget(delete: true);
			return;
		}
		if (street == null || owner != ownerId || me == null || !me.Exists() || me.IsDead || !me.IsInVehicle(car) || car.Driver != me)
		{
			return;
		}
		float d = car.Position.DistanceTo(street.Door);
		if (d < 60f)
		{
			World.DrawMarker(MarkerType.VerticalCylinder, street.Door - new Vector3(0f, 0f, 0.95f), Vector3.Zero, Vector3.Zero, new Vector3(5f, 5f, 0.8f), Color.FromArgb(90, 240, 200, 80));
		}
		if (menuOpen || d > 6.5f || Math.Abs(car.Position.Z - street.Door.Z) > 4f || car.Speed > 4f)
		{
			return;
		}
		GssiHint.Frame("~INPUT_CONTEXT~ " + driveInText);
		if (Game.IsControlJustPressed(Control.Context) && ClickGuard.Allow(tag + "|drivein", 2000))
		{
			int s = slot;
			bool ok = false;
			try
			{
				ok = driveIn != null && driveIn(car, s);
			}
			catch (Exception ex)
			{
				GssiLog.Write(tag + ": drive in " + ex.Message);
			}
			GssiLog.Write(tag + ": drive in slot " + s + (ok ? " ok" : " failed - car stays outside"));
		}
	}
}
