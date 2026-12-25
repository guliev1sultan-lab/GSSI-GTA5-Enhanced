using System;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class HeliTaxi
{
	internal const string HeliModel = "supervolito";

	internal const string PilotModel = "MP_F_HeliStaff_01";

	private const string Voice = "EXEC_PILOT";

	private const string Block = "EXHELAU";

	private const float FlySpeed = 30f;

	private const float Radius = 7.5f;

	private const int FlightHeight = 40;

	internal readonly Vehicle Heli;

	internal readonly Ped Pilot;

	private readonly Func<Vector3?> officePad;

	private readonly Random rng = new Random();

	private int state = 4;

	private Vector3 dest;

	private bool greeted;

	private bool arriveSaid;

	private bool jumpSaid;

	private bool parachuteGiven;

	private bool damagedSaid;

	private int chatAt;

	private int idleAt;

	internal bool Leaving => state == 8;

	private HeliTaxi(Vehicle heli, Ped pilot, Func<Vector3?> office)
	{
		Heli = heli;
		Pilot = pilot;
		officePad = office;
	}

	internal static HeliTaxi Create(Vector3 at, float heading, Func<Vector3?> office)
	{
		Model model = new Model("supervolito");
		Model model2 = new Model("MP_F_HeliStaff_01");
		if (!model.Request(5000) || !model2.Request(5000))
		{
			return null;
		}
		Vehicle vehicle = World.CreateVehicle(model, at, heading);
		model.MarkAsNoLongerNeeded();
		if (vehicle == null || !vehicle.Exists())
		{
			model2.MarkAsNoLongerNeeded();
			return null;
		}
		vehicle.IsPersistent = true;
		Function.Call(Hash.SET_VEHICLE_ENGINE_ON, vehicle, true, true, false);
		Function.Call(Hash.SET_HELI_BLADES_FULL_SPEED, vehicle);
		Function.Call(Hash.SET_VEHICLE_ENGINE_CAN_DEGRADE, vehicle, false);
		Function.Call(Hash.SET_HELI_TURBULENCE_SCALAR, vehicle, 0f);
		Ped ped = vehicle.CreatePedOnSeat(VehicleSeat.Driver, model2);
		model2.MarkAsNoLongerNeeded();
		if (ped == null || !ped.Exists())
		{
			vehicle.Delete();
			return null;
		}
		ped.IsPersistent = true;
		ped.BlockPermanentEvents = true;
		Function.Call(Hash.SET_PED_RANDOM_COMPONENT_VARIATION, ped, 0);
		Function.Call(Hash.SET_PED_KEEP_TASK, ped, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 17, true);
		Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 46, false);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 2, true);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 1024, true);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 2048, true);
		Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 32768, false);
		Function.Call(Hash.SET_PED_CONFIG_FLAG, ped, 251, true);
		ped.CanBeDraggedOutOfVehicle = false;
		ped.MaxHealth = 200;
		ped.Health = 200;
		Dialogue.Preload("EXHELAU");
		return new HeliTaxi(vehicle, ped, office);
	}

	private static string L(string label, string fallback)
	{
		string localizedString = Game.GetLocalizedString(label);
		return (string.IsNullOrEmpty(localizedString) || localizedString == "NULL") ? fallback : localizedString;
	}

	private void Say(string root)
	{
		Dialogue.Say(Pilot, 2, "EXEC_PILOT", "EXHELAU", root);
	}

	private static Vector3 Destination(Vector3 wp)
	{
		float num = Function.Call<float>(Hash.GET_APPROX_HEIGHT_FOR_AREA, wp.X - 25f, wp.Y - 25f, wp.X + 25f, wp.Y + 25f);
		float num2 = Function.Call<float>(Hash.GET_APPROX_FLOOR_FOR_AREA, wp.X - 25f, wp.Y - 25f, wp.X + 25f, wp.Y + 25f);
		float z = num;
		if (num - num2 < 20f)
		{
			z = num + 10f;
		}
		else if (num - num2 > 30f && num - num2 < 70f)
		{
			z = num + 40f;
		}
		return new Vector3(wp.X, wp.Y, z);
	}

	private void GoTo(Vector3 p, int height)
	{
		Function.Call(Hash.TASK_HELI_MISSION, Pilot, Heli, 0, 0, p.X, p.Y, p.Z, 4, 30f, 7.5f, -1f, height, height, -1f, 0);
	}

	private void Start()
	{
		if (!Game.IsWaypointActive)
		{
			Say("EXHEL_WHERE");
			Screen.ShowSubtitle(L("HTX_HELPN", "Поставьте метку на карте — вертолёт отвезёт туда."), 5000);
			return;
		}
		dest = Destination(World.WaypointPosition);
		state = 2;
		arriveSaid = false;
		GoTo(dest, 40);
		Say("EXHEL_GENPOS");
		chatAt = Game.GameTime + rng.Next(15000, 30000);
		GssiLog.Write("heli taxi: to " + dest);
	}

	private void Hold()
	{
		state = 4;
		Vector3 position = Heli.Position;
		if (Heli.HeightAboveGround > 3f)
		{
			GoTo(position, 40);
		}
		idleAt = Game.GameTime + rng.Next(20000, 40000);
	}

	private void Leave(bool bail)
	{
		if (state != 8)
		{
			state = 8;
			if (bail)
			{
				Say("EXHEL_FORCED");
			}
			Vector3 vector = Heli.Position + Heli.ForwardVector * 800f;
			vector.Z = Heli.Position.Z + 20f;
			Function.Call(Hash.TASK_HELI_MISSION, Pilot, Heli, 0, 0, vector.X, vector.Y, vector.Z, 4, 30f, 0f, -1f, 20, 20, -1f, 0);
			GssiLog.Write("heli taxi: leaving" + (bail ? " (damaged)" : ""));
		}
	}

	private void QuickTravel(Ped me)
	{
		Vector3? vector = ((officePad != null) ? officePad() : null);
		if (!vector.HasValue)
		{
			return;
		}
		if (vector.Value.DistanceTo2D(Heli.Position) < 300f)
		{
			Screen.ShowSubtitle(L("PAH_QUICK_D1", "Ваш офис слишком близко для быстрого перелёта."), 4000);
			return;
		}
		Say("EXHEL_OFFICE");
		Screen.FadeOut(800);
		Script.Wait(900);
		try
		{
			Function.Call(Hash.REQUEST_COLLISION_AT_COORD, vector.Value.X, vector.Value.Y, vector.Value.Z);
			Heli.Position = vector.Value + new Vector3(0f, 0f, 0.5f);
			Heli.PlaceOnGround();
			Function.Call(Hash.SET_HELI_BLADES_FULL_SPEED, Heli);
			Script.Wait(500);
		}
		finally
		{
			Screen.FadeIn(800);
		}
		state = 4;
		Function.Call(Hash.CLEAR_PED_TASKS, Pilot);
		GssiLog.Write("heli taxi: quick travel to office");
	}

	internal bool Tick(Ped me)
	{
		if (Heli == null || !Heli.Exists() || Pilot == null || !Pilot.Exists())
		{
			return false;
		}
		bool flag = me.IsInVehicle(Heli);
		if (state != 8)
		{
			if (Pilot.IsDead || Heli.IsDead)
			{
				return false;
			}
			if (Heli.Health <= 500 || Pilot.Health <= 150 || Function.Call<bool>(Hash.IS_HELI_PART_BROKEN, Heli, true, true, true))
			{
				if (!damagedSaid)
				{
					Say("EXHEL_DAMAGE");
					damagedSaid = true;
				}
				Leave(bail: true);
				return true;
			}
		}
		if (state == 8)
		{
			return Heli.Position.DistanceTo(me.Position) < 400f || flag;
		}
		if (flag && !parachuteGiven)
		{
			Function.Call(Hash.GIVE_DELAYED_WEAPON_TO_PED, me, Game.GenerateHash("GADGET_PARACHUTE"), 1, false);
			parachuteGiven = true;
		}
		if (flag && !greeted)
		{
			Say("EXHEL_GREET");
			greeted = true;
			idleAt = Game.GameTime + 30000;
		}
		if (!flag)
		{
			if (greeted)
			{
				Say((Heli.HeightAboveGround > 10f) ? "EXHEL_JUMP" : "EXHEL_GENBYE");
				Leave(bail: false);
			}
			return true;
		}
		string text = "~INPUT_SPRINT~ " + L("HTX_START", "Лететь") + "  ~INPUT_DUCK~ " + L("HTX_STOP", "Стоп") + "  ~INPUT_FRONTEND_PAUSE~ " + L("HTX_WAYP", "Метка");
		if (officePad != null)
		{
			text = text + "  ~INPUT_VEH_ROOF~ " + L("HTX_OFF_WARP", "В офис");
		}
		GssiHint.Frame(text, beep: false);
		Game.DisableControlThisFrame(Control.VehicleRoof);
		if (Game.IsControlJustPressed(Control.Sprint) && state != 2)
		{
			Start();
			return true;
		}
		if (Game.IsControlJustPressed(Control.Duck) && state == 2)
		{
			Hold();
			return true;
		}
		if (officePad != null && Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 101))
		{
			QuickTravel(me);
			return true;
		}
		switch (state)
		{
		case 2:
		{
			if (!Game.IsWaypointActive)
			{
				Say("EXHEL_CHANGE");
				Hold();
				break;
			}
			Vector3 waypointPosition = World.WaypointPosition;
			if (waypointPosition.DistanceTo2D(dest) > 5f)
			{
				dest = Destination(waypointPosition);
				GoTo(dest, 40);
			}
			if (Heli.Position.DistanceTo2D(dest) < 7.5f)
			{
				Function.Call(Hash.SET_WAYPOINT_OFF);
				state = 3;
				GoTo(dest, 10);
				Say("EXHEL_ARRIVE");
				arriveSaid = true;
				jumpSaid = false;
			}
			else if (Game.Player.WantedLevel <= 0 && Game.GameTime > chatAt)
			{
				Say("EXHEL_CHAT");
				chatAt = Game.GameTime + rng.Next(15000, 30000);
			}
			break;
		}
		case 3:
			if (!jumpSaid && Heli.HeightAboveGround > 10f && !Function.Call<bool>(Hash.IS_SCRIPTED_CONVERSATION_ONGOING))
			{
				Say("EXHEL_CANJUM");
				jumpSaid = true;
			}
			if (Game.IsWaypointActive)
			{
				state = 4;
			}
			break;
		case 4:
			if (Game.GameTime > idleAt)
			{
				Say("EXHEL_IDLE");
				idleAt = Game.GameTime + rng.Next(30000, 60000);
			}
			break;
		}
		return true;
	}

	internal void Delete()
	{
		if (Pilot != null && Pilot.Exists())
		{
			Pilot.Delete();
		}
		if (Heli != null && Heli.Exists())
		{
			Heli.Delete();
		}
	}
}
