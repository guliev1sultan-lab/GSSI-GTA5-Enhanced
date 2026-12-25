using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace GssiLife;

internal sealed class MocCommandCenter
{
	private const string Dict = "anim@amb@trailer@turret_controls@";

	private static readonly Vector3[] ChairsStandard = new Vector3[3]
	{
		new Vector3(1102.1112f, -3008.9385f, -39.199093f),
		new Vector3(1102.1112f, -3005.438f, -39.199093f),
		new Vector3(1104.8113f, -3005.6382f, -39.199093f)
	};

	private static readonly float[] HeadingsStandard = new float[3] { 176f, -1f, 175f };

	private static readonly Vector3[] ConsolesStandard = new Vector3[3]
	{
		new Vector3(1101.788f, -3008.17f, -39.139f),
		new Vector3(1101.897f, -3006.265f, -39.139f),
		new Vector3(1105.054f, -3005.122f, -39.139f)
	};

	private static readonly Vector3[] ChairsCombined = new Vector3[3]
	{
		new Vector3(1102.1514f, -3009.1377f, -39.199093f),
		new Vector3(1104.6508f, -3008.9375f, -39.199093f),
		new Vector3(1102.4513f, -3011.8403f, -39.199093f)
	};

	private static readonly float[] HeadingsCombined = new float[3] { -6f, 168f, 175f };

	private static readonly Vector3[] ConsolesCombined = new Vector3[3]
	{
		new Vector3(1101.978f, -3011.249f, -39.139f),
		new Vector3(1101.857f, -3009.587f, -39.139f),
		new Vector3(1105.033f, -3008.45f, -39.139f)
	};

	private static readonly string[] TurretNames = new string[3] { "передняя турель", "задняя левая турель", "задняя правая турель" };

	private readonly List<Prop> props = new List<Prop>();

	private readonly Prop[] chairs = new Prop[3];

	private readonly Prop[] consoles = new Prop[3];

	private readonly Random rng = new Random();

	private int seat = -1;

	private int scene = -1;

	private int nextIdle;

	private bool inTurret;

	private Vehicle turretVehicle;

	internal bool Busy => seat >= 0 || inTurret;

	internal bool InTurret => inTurret;

	internal void Place(PlayerState state)
	{
		Remove();
		if (MocCore.Bay1(state) == 1)
		{
			bool flag = MocCore.Bay2(state) == 4;
			Vector3[] array = (flag ? ChairsCombined : ChairsStandard);
			float[] array2 = (flag ? HeadingsCombined : HeadingsStandard);
			Vector3[] array3 = (flag ? ConsolesCombined : ConsolesStandard);
			for (int i = 0; i < 3; i++)
			{
				chairs[i] = Spawn("gr_prop_highendchair_gr_01a", array[i], array2[i], collision: false);
				consoles[i] = Spawn("gr_prop_gr_console_01", array3[i], 0f, collision: true);
			}
			Function.Call(Hash.REQUEST_ANIM_DICT, "anim@amb@trailer@turret_controls@");
		}
	}

	private Prop Spawn(string name, Vector3 at, float heading, bool collision)
	{
		Model model = new Model(name);
		if (!model.IsInCdImage || !model.Request(3000))
		{
			GssiLog.Write("moc command: model unavailable " + name);
			return null;
		}
		Prop prop = Function.Call<Prop>(Hash.CREATE_OBJECT_NO_OFFSET, model.Hash, at.X, at.Y, at.Z, false, true, false);
		model.MarkAsNoLongerNeeded();
		if (prop == null || !prop.Exists())
		{
			return null;
		}
		prop.Rotation = new Vector3(0f, 0f, heading);
		prop.IsPersistent = true;
		prop.IsPositionFrozen = true;
		Function.Call(Hash.SET_ENTITY_COLLISION, prop, collision, true);
		props.Add(prop);
		return prop;
	}

	private bool LoadDict()
	{
		Function.Call(Hash.REQUEST_ANIM_DICT, "anim@amb@trailer@turret_controls@");
		int num = Game.GameTime + 2000;
		while (!Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "anim@amb@trailer@turret_controls@") && Game.GameTime < num)
		{
			Script.Wait(0);
		}
		return Function.Call<bool>(Hash.HAS_ANIM_DICT_LOADED, "anim@amb@trailer@turret_controls@");
	}

	private void Play(Ped me, int i, string clip, bool withConsole)
	{
		Prop prop = chairs[i];
		if (!(prop == null) && prop.Exists())
		{
			scene = Function.Call<int>(Hash.CREATE_SYNCHRONIZED_SCENE, prop.Position.X, prop.Position.Y, prop.Position.Z, 0f, 0f, prop.Rotation.Z, 2);
			Function.Call(Hash.SET_SYNCHRONIZED_SCENE_HOLD_LAST_FRAME, scene, true);
			Function.Call(Hash.TASK_SYNCHRONIZED_SCENE, me, scene, "anim@amb@trailer@turret_controls@", clip, 16f, -16f, 0, 0, 1000f, 0);
			Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, prop, scene, clip + "_chair", "anim@amb@trailer@turret_controls@", 16f, -16f, 0, 1000f);
			if (withConsole && consoles[i] != null && consoles[i].Exists())
			{
				Function.Call(Hash.PLAY_SYNCHRONIZED_ENTITY_ANIM, consoles[i], scene, clip + "_control", "anim@amb@trailer@turret_controls@", 16f, -16f, 0, 1000f);
			}
		}
	}

	private bool SceneDone()
	{
		return scene < 0 || !Function.Call<bool>(Hash.IS_SYNCHRONIZED_SCENE_RUNNING, scene) || Function.Call<float>(Hash.GET_SYNCHRONIZED_SCENE_PHASE, scene) >= 0.99f;
	}

	private void WaitScene(int maxMs)
	{
		int num = Game.GameTime + maxMs;
		while (!SceneDone() && Game.GameTime < num)
		{
			Script.Wait(0);
		}
	}

	internal bool Tick(PlayerState state, Ped me, bool menuOpen, Func<Vehicle> ensureTrailer, Action releaseTrailer)
	{
		if (inTurret)
		{
			TickTurret(me, releaseTrailer);
			return true;
		}
		if (seat >= 0)
		{
			TickSeated(state, me, ensureTrailer);
			return true;
		}
		if (menuOpen || me.IsInVehicle() || me.IsDead)
		{
			return false;
		}
		for (int i = 0; i < 3; i++)
		{
			Prop prop = chairs[i];
			if (!(prop == null) && prop.Exists() && !(me.Position.DistanceTo(prop.Position) > 1.35f))
			{
				GssiHint.Frame("~INPUT_CONTEXT~ Сесть за пульт турели (" + TurretNames[i] + ")");
				if (Game.IsControlJustPressed(Control.Context) && LoadDict())
				{
					seat = i;
					Play(me, i, (i == 2) ? "enter" : "enter_left", withConsole: false);
					nextIdle = Game.GameTime + 3000;
				}
				return true;
			}
		}
		return false;
	}

	private void TickSeated(PlayerState state, Ped me, Func<Vehicle> ensureTrailer)
	{
		if (me.IsDead)
		{
			seat = -1;
			return;
		}
		GssiHint.Frame("~INPUT_CONTEXT~ Управлять: " + TurretNames[seat] + "  ~INPUT_FRONTEND_CANCEL~ Встать");
		if (Game.GameTime > nextIdle && SceneDone())
		{
			string[] array = new string[3] { "idle_a", "idle_b", "idle_c" };
			Play(me, seat, array[rng.Next(array.Length)], withConsole: false);
			nextIdle = Game.GameTime + 500;
		}
		if (Game.IsControlJustPressed(Control.FrontendCancel))
		{
			Play(me, seat, (seat == 2) ? "exit" : "exit_left", withConsole: false);
			WaitScene(3500);
			me.Task.ClearAll();
			seat = -1;
		}
		else
		{
			if (!Game.IsControlJustPressed(Control.Context))
			{
				return;
			}
			int num = MocCore.TrailerRoofMod(state);
			if (num < 0 || (seat > 0 && num < 1))
			{
				Notification.PostTicker((seat == 0) ? "~r~Передняя турель входит в командный центр." : "~r~Задние турели не куплены~s~ (меню MOC, $210,000).", isImportant: true);
				return;
			}
			if (!MocCore.Deployed(state))
			{
				Notification.PostTicker("Турели работают, когда MOC выведен из бункера.", isImportant: true);
				return;
			}
			Play(me, seat, "computer_enter", withConsole: true);
			WaitScene(3000);
			Screen.FadeOut(300);
			Script.Wait(350);
			Vehicle vehicle = null;
			try
			{
				vehicle = ensureTrailer();
			}
			catch (Exception ex)
			{
				GssiLog.Write("moc turret: " + ex.Message);
			}
			int num2 = ((vehicle != null && vehicle.Exists()) ? TurretSeat(vehicle, seat) : (-99));
			if (num2 == -99)
			{
				Screen.FadeIn(300);
				Notification.PostTicker("~r~Прицеп MOC недоступен.", isImportant: true);
				Play(me, seat, "idle_a", withConsole: false);
				return;
			}
			Function.Call(Hash.SET_VEHICLE_MOD_KIT, vehicle, 0);
			Function.Call(Hash.SET_VEHICLE_MOD, vehicle, 10, num, false);
			turretVehicle = vehicle;
			me.IsVisible = false;
			me.IsInvincible = true;
			Function.Call(Hash.SET_PED_INTO_VEHICLE, me, vehicle, num2);
			inTurret = true;
			Script.Wait(200);
			Screen.FadeIn(400);
			GssiLog.Write("moc turret: seat " + num2 + " (station " + seat + ")");
		}
	}

	private static int TurretSeat(Vehicle v, int station)
	{
		int num = Function.Call<int>(Hash.GET_VEHICLE_MODEL_NUMBER_OF_SEATS, v.Model.Hash);
		List<int> list = new List<int>();
		for (int i = -1; i < num - 1; i++)
		{
			if (Function.Call<bool>(Hash.IS_TURRET_SEAT, v, i))
			{
				list.Add(i);
			}
		}
		if (list.Count == 0)
		{
			return -99;
		}
		return list[Math.Min(station, list.Count - 1)];
	}

	private void TickTurret(Ped me, Action releaseTrailer)
	{
		Game.DisableControlThisFrame(Control.VehicleExit);
		GssiHint.Frame("~INPUT_VEH_EXIT~ Вернуться к пульту");
		if (!me.IsDead && !(turretVehicle == null) && turretVehicle.Exists() && me.IsInVehicle(turretVehicle) && !Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, 0, 75))
		{
			return;
		}
		Screen.FadeOut(300);
		Script.Wait(350);
		int num = seat;
		try
		{
			if (me.IsInVehicle())
			{
				me.Task.WarpOutOfVehicle(me.CurrentVehicle);
			}
			Script.Wait(0);
			me.IsVisible = true;
			me.IsInvincible = false;
			if (!me.IsDead && num >= 0 && chairs[num] != null && chairs[num].Exists())
			{
				me.Position = chairs[num].Position + new Vector3(0f, 0f, 0.5f);
				Play(me, num, "computer_exit", withConsole: true);
				nextIdle = Game.GameTime + 2500;
			}
			else
			{
				seat = -1;
			}
			releaseTrailer?.Invoke();
		}
		finally
		{
			inTurret = false;
			turretVehicle = null;
			Screen.FadeIn(400);
		}
	}

	internal void Remove()
	{
		Ped character = Game.Player.Character;
		if (inTurret && character != null && character.Exists())
		{
			character.IsVisible = true;
			character.IsInvincible = false;
		}
		inTurret = false;
		turretVehicle = null;
		seat = -1;
		scene = -1;
		foreach (Prop prop in props)
		{
			if (prop != null && prop.Exists())
			{
				prop.Delete();
			}
		}
		props.Clear();
		for (int i = 0; i < 3; i++)
		{
			chairs[i] = null;
			consoles[i] = null;
		}
	}
}
