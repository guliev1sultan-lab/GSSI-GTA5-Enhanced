using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class Chauffeur
{
	internal const float Speed = 15f;

	internal const float HurrySpeed = 50f;

	internal const float StopRange = 45f;

	internal const int Style = 1076369579;

	internal const int HurryStyle = 1076631588;

	internal const string DriverModel = "S_M_Y_Waiter_01";

	internal readonly Vehicle Car;

	internal readonly Ped Driver;

	private readonly Func<Vector3> home;

	private int state;

	private bool hurry;

	private bool parking;

	private bool hinted;

	private Vector3 dest;

	private Vector3 target;

	private float destHeading;

	private int reissueAt;

	internal bool Suv;

	private int stillSince;

	internal bool Driving => state == 2;

	internal bool Fled => state == 6;

	private Chauffeur(Vehicle car, Ped driver, Func<Vector3> homeDestination)
	{
		Car = car;
		Driver = driver;
		home = homeDestination;
	}

	internal static Chauffeur Create(Vehicle car, bool visibleDriver, Func<Vector3> homeDestination)
	{
		return Create(car, visibleDriver, homeDestination, null);
	}

	internal static Chauffeur Create(Vehicle car, bool visibleDriver, Func<Vector3> homeDestination, string driverModel)
	{
		if (car == null || !car.Exists())
		{
			return null;
		}
		Model model = new Model(driverModel ?? "S_M_Y_Waiter_01");
		if (!model.Request(3000))
		{
			return null;
		}
		Ped ped = car.CreatePedOnSeat(VehicleSeat.Driver, model);
		model.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists())
		{
			return null;
		}
		if (driverModel == null)
		{
			Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, 0, 0, 1, 0);
			Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, 2, 0, 0, 0);
			Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, 3, 1, 0, 0);
			Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, 4, 0, 0, 0);
			Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, 8, 1, 0, 0);
		}
		ped.IsPersistent = true;
		ped.BlockPermanentEvents = true;
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 1, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 3, false);
		Function.Call(Hash.SET_PED_KEEP_TASK, ped, true);
		Function.Call(Hash.SET_PED_CONFIG_FLAG, ped, 251, true);
		Function.Call(Hash.SET_DRIVER_ABILITY, ped, 1f);
		ped.CanBeDraggedOutOfVehicle = false;
		if (!visibleDriver)
		{
			ped.IsVisible = false;
		}
		Chauffeur chauffeur = new Chauffeur(car, ped, homeDestination);
		chauffeur.Suv = driverModel != null;
		return chauffeur;
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private static Vector3 WaypointOrZero()
	{
		if (!Game.IsWaypointActive)
		{
			return Vector3.Zero;
		}
		return World.WaypointPosition;
	}

	private static Vector3 RoadNode(Vector3 p, out float heading)
	{
		heading = 0f;
		float groundHeight = World.GetGroundHeight(new Vector3(p.X, p.Y, 1000f));
		if (groundHeight > 0f)
		{
			p.Z = groundHeight;
		}
		OutputArgument outputArgument = new OutputArgument();
		OutputArgument outputArgument2 = new OutputArgument();
		OutputArgument outputArgument3 = new OutputArgument();
		if (Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE_WITH_HEADING, p.X, p.Y, p.Z, 1, outputArgument, outputArgument2, outputArgument3, 1, 3f, 2.5f))
		{
			heading = outputArgument2.GetResult<float>();
			return outputArgument.GetResult<Vector3>();
		}
		return World.GetNextPositionOnStreet(p);
	}

	private void Go()
	{
		Vector3 vector = WaypointOrZero();
		if (vector == Vector3.Zero && home != null)
		{
			vector = home();
		}
		if (!(vector == Vector3.Zero))
		{
			float heading;
			Vector3 vector2 = RoadNode(vector, out heading);
			if (vector2.DistanceTo2D(Car.Position) < 45f)
			{
				Screen.ShowSubtitle(L(Suv ? "AMASUV_HT_CLSE" : "AMLIMO_HLP_CLSE", "Цель слишком близко. Выберите другое место."), 4000);
				return;
			}
			target = vector;
			dest = vector2;
			destHeading = heading;
			state = 2;
			parking = false;
			Drive();
			GssiLog.Write(string.Concat("chauffeur: to ", dest, hurry ? " (hurry)" : ""));
		}
	}

	private void Drive()
	{
		Function.Call(Hash.TASK_VEHICLE_DRIVE_TO_COORD_LONGRANGE, Driver, Car, dest.X, dest.Y, dest.Z, hurry ? 50f : 15f, hurry ? 1076631588 : 1076369579, 45f);
		reissueAt = Game.GameTime + 1000;
	}

	private void Stop()
	{
		state = 4;
		parking = false;
		Function.Call(Hash.TASK_VEHICLE_MISSION, Driver, Car, Car, 22, hurry ? 50f : 15f, hurry ? 1076631588 : 1076369579, -1f, -1f, true);
	}

	private void Flee()
	{
		state = 6;
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, Driver, 3, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, Driver, 46, false);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, Driver, 17, true);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, Driver, 1024, true);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, Driver, 32768, false);
		Vector3 position = Driver.Position;
		Function.Call(Hash.TASK_SMART_FLEE_COORD, Driver, position.X, position.Y, position.Z, 10000f, -1, false, false);
		GssiLog.Write("chauffeur: driver flees");
	}

	internal bool Tick(Ped me)
	{
		if (Car == null || !Car.Exists() || Driver == null || !Driver.Exists())
		{
			return false;
		}
		if (state == 6)
		{
			return false;
		}
		if (Driver.IsDead || Car.IsDead || Driver.Health < Driver.MaxHealth / 2 || Car.EngineHealth < 200f)
		{
			Flee();
			return false;
		}
		if (!me.IsInVehicle(Car) || !(Car.GetPedOnSeat(VehicleSeat.Driver) != me))
		{
			return false;
		}
		if (!hinted)
		{
			Screen.ShowHelpText(L(Suv ? "AMASUV_HT_CTRL" : "AMLIMO_HLP_CTRL", "~INPUT_CELLPHONE_CANCEL~ — старт / стоп лимузина."), 6000);
			hinted = true;
		}
		Game.DisableControlThisFrame(Control.PhoneCancel);
		Game.DisableControlThisFrame(Control.PhoneSelect);
		string text = "~INPUT_CELLPHONE_CANCEL~ " + ((state == 2) ? L(Suv ? "AMASUV_IB_STOP" : "AMLIMO_INS_STOP", "Стоп") : L(Suv ? "AMASUV_IB_STRT" : "AMLIMO_INS_STRT", "Старт"));
		if (state == 2)
		{
			text = text + "  ~INPUT_CELLPHONE_SELECT~ " + L(Suv ? "AMASUV_IB_HRRY" : "AMLIMO_INS_HRRY", "Быстрее") + (hurry ? " ✓" : "");
		}
		if (!Function.Call<bool>(Hash.IS_HELP_MESSAGE_BEING_DISPLAYED) || hinted)
		{
			GssiHint.Frame(text, beep: false);
		}
		if (Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 177))
		{
			if (state == 2)
			{
				Stop();
			}
			else
			{
				Go();
			}
			return true;
		}
		if (state == 2 && Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 176))
		{
			hurry = !hurry;
			if (!parking)
			{
				Drive();
			}
			return true;
		}
		if (state == 2)
		{
			Vector3 vector = WaypointOrZero();
			if (vector != Vector3.Zero && vector.DistanceTo2D(target) > 5f)
			{
				Go();
				return true;
			}
			float num = Car.Position.DistanceTo2D(dest);
			if (!parking && num < 50f)
			{
				parking = true;
				Function.Call(Hash.TASK_VEHICLE_PARK, Driver, Car, dest.X, dest.Y, dest.Z, destHeading, 3, 60f, true);
			}
			if (Car.Speed > 1f)
			{
				stillSince = Game.GameTime;
			}
			else if (!parking && Game.GameTime > reissueAt && Game.GameTime - stillSince > 6000)
			{
				Drive();
				stillSince = Game.GameTime;
			}
			if (parking && num < 12f && Car.Speed < 0.5f)
			{
				state = 0;
				GssiLog.Write("chauffeur: arrived");
			}
		}
		return true;
	}

	internal void Release(bool deleteCar)
	{
		if (Driver != null && Driver.Exists())
		{
			if (deleteCar)
			{
				Driver.Delete();
				return;
			}
			Driver.IsPersistent = false;
			Driver.MarkAsNoLongerNeeded();
		}
	}

	internal void DriveAway()
	{
		if (!(Driver == null) && Driver.Exists() && !(Car == null) && Car.Exists())
		{
			Function.Call(Hash.TASK_VEHICLE_DRIVE_WANDER, Driver, Car, 15f, 1076369579);
		}
	}
}
